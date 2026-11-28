using UnityEngine;

namespace IBOfTwo
{
    /// A scripted job the mission hands to a bot (go somewhere, wait, interact, aim at a mark...).
    public class BotTask
    {
        public Vector3 pos;
        public float tol = 0.7f;
        public bool interact;            // press interact on arrival
        public bool holdThere = true;    // stay after arriving
        public bool sprint, crouch, noFire, faceDir;
        public Vector3 face;
        public Soldier aimAt;
        public bool fireNow;
        public bool followBehind;        // stay behind the shield carrier
        public Soldier behind;
        public bool arrived;
        public Vector3 coverDir;          // on arrival, push into cover in this direction
        public float started = -1;
    }

    /// The partner bot (and, with lead = true, the autopilot that plays IB in automated tests).
    public class PartnerBrain : AIBrain
    {
        public enum Order { Follow, Advance, Hold, Regroup }
        public Order order = Order.Follow;
        public bool aggressive = true;
        public bool lead;                 // autopilot: drive toward the mission guide instead of following
        public BotTask task;
        Vector3 holdPos;
        float nextCallout, lastSeenEnemy, lastTeleportCheck, dragStart;
        Vector3 dragTarget;
        bool reviving;
        public float accuracy = 0.85f;
        float stuckTotal;

        void Start()
        {
            EnsureNav();
            aggressive = SaveData.Current?.settings.partnerAggressive ?? true;
            if (lead) accuracy = 0.95f;
        }

        Soldier Leader => lead ? null : soldier.Partner;

        public void Command(Order o)
        {
            if (o == Order.Regroup) { order = Order.Follow; Say(Callouts.Regroup); }
            else if (o == Order.Hold) { order = Order.Hold; holdPos = transform.position; Say(Callouts.Hold); }
            else if (o == Order.Advance) { order = Order.Advance; Say(Callouts.Advance); }
            ReleaseCover();
            GameEvents.Raise("cmd_" + o.ToString().ToLowerInvariant());
        }

        public void ToggleMode()
        {
            aggressive = !aggressive;
            SaveData.Current.settings.partnerAggressive = aggressive;
            Say(aggressive ? Callouts.Aggressive : Callouts.Passive);
            GameEvents.Raise("cmd_mode");
        }

        void Say(string[] lines, float cooldown = 0f)
        {
            if (lead) return;
            if (Time.time < nextCallout && cooldown > 0) return;
            nextCallout = Time.time + Mathf.Max(cooldown, 2.5f);
            Subtitles.Say("צל", lines[Random.Range(0, lines.Length)]);
        }

        public override void Think(ref SoldierInput inp)
        {
            EnsureNav();
            inp.aimPoint = soldier.aimPoint == Vector3.zero ? transform.position + transform.forward * 10f + Vector3.up * 1.4f : soldier.aimPoint;
            var buddy = soldier.Partner;

            // 1. Downed: crawl toward the buddy and keep shooting.
            if (soldier.IsDowned)
            {
                if (soldier.state == SoldierState.Downed && buddy != null && buddy.IsUp)
                {
                    nav.SetDest(buddy.transform.position);
                    inp.move = nav.Steer(2f) * 0.8f;
                }
                var t = NearestEnemy(25f, true);
                if (t != null) AimAndFire(ref inp, t, accuracy * 0.6f, true);
                if (Time.time > nextCallout) Say(Callouts.Downed, 6f);
                return;
            }

            // 2. Revive the buddy (drag to safety first when exposed).
            if (buddy != null && buddy.IsDowned && soldier.state != SoldierState.Scripted && (task == null || !task.noFire))
            {
                ReviveBuddy(ref inp, buddy);
                return;
            }
            reviving = false;

            // 3. Mission task
            if (task != null) { DoTask(ref inp); return; }

            // 4. Combat or movement
            var enemy = PickEnemy();
            bool otherFloor = enemy != null && Mathf.Abs(enemy.transform.position.y - transform.position.y) > 2.5f && !LineOfSight(soldier.EyePos, enemy);
            if (enemy != null && !otherFloor) { lastSeenEnemy = Time.time; Fight(ref inp, enemy); }
            else
            {
                if (otherFloor && soldier.InCover) soldier.LeaveCover();
                if (otherFloor) ReleaseCover();
                Move(ref inp);
            }

            AntiStuck(ref inp);
        }

        Soldier NearestEnemy(float range, bool needLos)
        {
            Soldier best = null; float bd = range;
            foreach (var o in Soldier.All)
            {
                if (o.team == soldier.team || o.IsDead) continue;
                float d = Vector3.Distance(o.transform.position, transform.position);
                if (d > bd) continue;
                if (needLos && !LineOfSight(soldier.EyePos, o)) continue;
                bd = d; best = o;
            }
            return best;
        }

        Soldier PickEnemy()
        {
            Soldier best = null; float bestScore = float.MinValue;
            Vector3 me = transform.position;
            foreach (var o in Soldier.All)
            {
                if (o.team == soldier.team || o.IsDead) continue;
                if (o.brain is EnemyBrain eb && eb.mode != EnemyBrain.Mode.Combat && !lead && !aggressive) continue;
                float d = Vector3.Distance(o.transform.position, me);
                if (d > 110f) continue;
                bool los = LineOfSight(soldier.EyePos, o);
                if (!los && d > 30f || los && d > 60f && soldier.Current.data.kind != WeaponKind.Sniper && !(o.brain is EnemyBrain eb3 && eb3.mode == EnemyBrain.Mode.Combat)) continue;
                float score = -d * 0.08f + (los ? 3f : 0f);
                // Protect the buddy: prefer enemies shooting at him.
                if (o.brain is EnemyBrain e2 && soldier.Partner != null && e2 != null && Vector3.Distance(o.aimPoint, soldier.Partner.Center) < 2f) score += 2f;
                if (o.profile.kind == EnemyKind.Heavy || o.profile.kind == EnemyKind.Boss)
                {
                    // Only worth shooting from the side or back.
                    Vector3 toMe = (me - o.transform.position).normalized;
                    if (Vector3.Dot(toMe, o.transform.forward) > 0.4f) score -= 2.5f;
                }
                if (score > bestScore) { bestScore = score; best = o; }
            }
            return best;
        }

        Vector3 Anchor()
        {
            if (lead) return Mission.Current != null ? Mission.Current.GuidePos : transform.position;
            var l = Leader;
            switch (order)
            {
                case Order.Hold: return holdPos;
                case Order.Advance:
                    if (Mission.Current != null && l != null)
                    {
                        Vector3 g = Mission.Current.GuidePos;
                        Vector3 d = g - l.transform.position;
                        return l.transform.position + Vector3.ClampMagnitude(d, 18f);
                    }
                    return l != null ? l.transform.position : transform.position;
                default: return l != null ? l.transform.position : transform.position;
            }
        }

        void Fight(ref SoldierInput inp, Soldier enemy)
        {
            target = enemy;
            if (soldier.lockMove)
            {
                // Back-to-back: rotate and shoot, nothing else. Prefer enemies in this soldier's half.
                Soldier best = enemy; float bs = float.MinValue;
                foreach (var o in Soldier.All)
                {
                    if (o.team == soldier.team || o.IsDead || !LineOfSight(soldier.EyePos, o)) continue;
                    float sc = -Vector3.Distance(o.transform.position, transform.position) * 0.05f;
                    if (soldier.Partner != null) sc += Vector3.Dot((o.transform.position - transform.position).normalized, (transform.position - soldier.Partner.transform.position).normalized) * 2f;
                    if (sc > bs) { bs = sc; best = o; }
                }
                AimAndFire(ref inp, best, accuracy, true);
                inp.aim = true;
                return;
            }
            Vector3 anchor = Anchor();
            if (lead && Mission.Current != null)
            {
                // Advance cover-to-cover toward the guide.
                Vector3 g = Mission.Current.GuidePos;
                Vector3 d = g - transform.position; d.y = 0;
                anchor = transform.position + Vector3.ClampMagnitude(d, 9f);
            }
            bool armored = enemy.profile.kind == EnemyKind.Heavy || enemy.profile.kind == EnemyKind.Boss;
            if (armored)
            {
                // Flank point: beside the armored enemy, away from its armored front, ~13 m out.
                Vector3 f = enemy.transform.forward; f.y = 0; f.Normalize();
                Vector3 sideA = enemy.transform.position + Quaternion.Euler(0, 110, 0) * f * 13f;
                Vector3 sideB = enemy.transform.position + Quaternion.Euler(0, -110, 0) * f * 13f;
                anchor = Vector3.Distance(transform.position, sideA) < Vector3.Distance(transform.position, sideB) ? sideA : sideB;
                if (soldier.playerIndex == 1 && Soldier.Players[0] != null) anchor = Vector3.Distance(Soldier.Players[0].transform.position, sideA) < Vector3.Distance(Soldier.Players[0].transform.position, sideB) ? sideB : sideA;
            }
            bool imGhost = soldier.playerIndex >= 0 && Aggro.IsGhost(soldier.playerIndex);
            bool flank = aggressive && imGhost && !lead;
            bool heavyFront = (enemy.profile.kind == EnemyKind.Heavy || enemy.profile.kind == EnemyKind.Boss) && Vector3.Dot(enemy.transform.forward, (transform.position - enemy.transform.position).normalized) > 0.35f;
            if (heavyFront)
            {
                flank = true;
                // Grenades ignore armor.
                if (soldier.grenades > 0 && Time.time > nextGrenade && Vector3.Distance(transform.position, enemy.transform.position) < 24f)
                { inp.aimPoint = enemy.transform.position; inp.grenade = true; nextGrenade = Time.time + 9f; Say(Callouts.Grenade, 4f); return; }
            }
            bool needCover = cover == null || !cover.Protects(enemy.transform.position) || Vector3.Distance(cover.pos, anchor) > (order == Order.Hold ? 4f : 12f);
            // Autopilot keeps pushing: leave a cover held too long while the objective is still far.
            if (lead && !armored && cover != null && Time.time - coverSince > 9f && Mission.Current != null && Vector3.Distance(cover.pos, Mission.Current.GuidePos) > 7f) needCover = true;
            if (armored && cover != null && Vector3.Distance(cover.pos, anchor) > 9f && Time.time - coverSince > 4f) needCover = true;
            if (needCover && Time.time > nextThink)
            {
                nextThink = Time.time + 1.2f;
                float range = order == Order.Hold ? 5f : flank ? 16f : lead ? 5.5f : 10f;
                Vector3 flankRef = heavyFront ? enemy.transform.position + enemy.transform.forward * 10f : (Leader != null ? Leader.transform.position : transform.position);
                var cp = FindCover(enemy.transform.position, anchor, armored ? 9f : heavyFront ? 16f : range, armored ? 8f : 5f, 40f, flank, flankRef);
                if (cp != null && lead && !armored && cp == cover) cp = null; // must move on
                if (cp != null) { Reserve(cp); if (flank) Say(Callouts.Flank, 12f); }
                else ReleaseCover();
            }
            if (cover != null && !(soldier.InCover && soldier.aiCover == cover))
            {
                GoToCover(ref inp, Vector3.Distance(transform.position, cover.pos) > 6f);
                AimAndFire(ref inp, enemy, accuracy * 0.7f, !inp.sprint);
                return;
            }
            if (cover == null)
            {
                nav.SetDest(anchor + (transform.position - anchor).normalized * 3f);
                inp.move = nav.Steer(1.5f) * 0.6f;
                if (Vector3.Distance(transform.position, enemy.transform.position) < 9f) inp.crouch = !soldier.crouched && Random.value < 0.01f;
            }
            bool fire = aggressive || lead || enemy.aimPoint != Vector3.zero && Vector3.Distance(enemy.aimPoint, soldier.Center) < 3f || Vector3.Distance(transform.position, enemy.transform.position) < 15f;
            AimAndFire(ref inp, enemy, accuracy, fire);
            // Grenades at clusters.
            if ((aggressive || lead) && soldier.grenades > 0 && Time.time > nextGrenade)
            {
                float d = Vector3.Distance(transform.position, enemy.transform.position);
                int near = 0; foreach (var o in Soldier.All) if (o.team != soldier.team && !o.IsDead && Vector3.Distance(o.transform.position, enemy.transform.position) < 4f) near++;
                if (d > 9f && d < 25f && (near >= 2 || enemy.InCover && Time.time - lastSeenEnemy < 1f && Random.value < 0.3f))
                {
                    inp.aimPoint = enemy.transform.position; inp.grenade = true; nextGrenade = Time.time + 20f;
                    Say(Callouts.Grenade, 4f);
                }
                else nextGrenade = Time.time + 3f;
            }
            if (soldier.Current != null && soldier.Current.ammo == 0 && Random.value < 0.3f) Say(Callouts.Reloading, 8f);
            if (soldier.Current != null && soldier.Current.data.kind == WeaponKind.Sniper && soldier.slot == 2 && !lead) soldier.SetSlot(0);
            if (!lead && Aggro.IsPeak(soldier.playerIndex)) Say(Callouts.HaveAggro, 15f);
        }

        void Move(ref SoldierInput inp)
        {
            ReleaseCoverIfFar();
            if (lead)
            {
                Vector3 g = Mission.Current != null ? Mission.Current.GuidePos : transform.position;
                nav.SetDest(g);
                inp.move = nav.Steer(0.8f);
                inp.sprint = nav.Remaining > 12f && Time.time - lastSeenEnemy > 6f;
                if (soldier.InCover && inp.move.sqrMagnitude > 0.05f) soldier.LeaveCover();
                inp.aimPoint = transform.position + (inp.move.sqrMagnitude > 0.01f ? inp.move.normalized : transform.forward) * 10f + Vector3.up * 1.5f;
                if (soldier.Current != null && soldier.Current.ammo < soldier.Current.st.mag * 0.5f) inp.reload = true;
                return;
            }
            var l = Leader;
            if (l == null) return;
            Vector3 want;
            if (order == Order.Hold) want = holdPos;
            else if (order == Order.Advance) want = Anchor();
            else
            {
                // Trail behind and to the side of the leader.
                Vector3 back = -l.transform.forward; back.y = 0;
                Vector3 side = Vector3.Cross(Vector3.up, back).normalized * (soldier.playerIndex == 1 ? 1.6f : -1.6f);
                want = l.transform.position + back.normalized * 2.8f + side;
            }
            float dist = Vector3.Distance(Flat(transform.position), Flat(want));
            if (dist > 1.6f || order != Order.Follow)
            {
                nav.SetDest(want);
                inp.move = nav.Steer(1.2f);
                inp.sprint = dist > 8f || l.sprinting;
                if (soldier.InCover && inp.move.sqrMagnitude > 0.05f) soldier.LeaveCover();
            }
            if (l.crouched && !soldier.crouched && order == Order.Follow || !l.crouched && soldier.crouched) inp.crouch = true;
            inp.aimPoint = transform.position + (inp.move.sqrMagnitude > 0.05f ? inp.move.normalized : l.transform.forward) * 10f + Vector3.up * 1.5f;
            if (soldier.Current != null && soldier.Current.ammo < soldier.Current.st.mag * 0.4f) inp.reload = true;
            if (order == Order.Advance && nav.Arrived(2f)) order = Order.Follow;
        }

        void ReleaseCoverIfFar() { if (cover != null && Vector3.Distance(cover.pos, Anchor()) > 10f) ReleaseCover(); }

        void ReviveBuddy(ref SoldierInput inp, Soldier buddy)
        {
            if (soldier.state == SoldierState.Reviving) return;
            var threat = NearestEnemy(30f, true);
            if (soldier.state == SoldierState.Dragging)
            {
                Vector3 d = dragTarget - transform.position; d.y = 0;
                if (d.magnitude < 0.8f || Time.time - dragStart > 4.5f) { inp.interact = true; return; } // interact while dragging = revive
                nav.SetDest(dragTarget); inp.move = nav.Steer(0.5f);
                if (threat != null) AimAndFire(ref inp, threat, accuracy * 0.5f, true);
                return;
            }
            if (!reviving) { reviving = true; Say(Callouts.Reviving); }
            float dist = Vector3.Distance(Flat(transform.position), Flat(buddy.transform.position));
            if (dist > 1.3f)
            {
                nav.SetDest(buddy.transform.position);
                inp.move = nav.Steer(1.0f);
                inp.sprint = dist > 4f;
                if (soldier.InCover && inp.move.sqrMagnitude > 0.05f) soldier.LeaveCover();
                return;
            }
            bool exposed = threat != null && Vector3.Distance(threat.transform.position, buddy.transform.position) < 22f && LineOfSight(threat.EyePos, buddy);
            if (exposed)
            {
                var cp = FindCover(threat.transform.position, buddy.transform.position, 7f, 4f, 50f, false, transform.position);
                if (cp != null)
                {
                    dragTarget = cp.pos; dragStart = Time.time;
                    soldier.StartDragging(buddy);
                    return;
                }
            }
            soldier.StartRevive(buddy);
        }

        void DoTask(ref SoldierInput inp)
        {
            var t = task;
            if (t.started < 0) t.started = Time.time;
            Vector3 dest = t.pos;
            if (t.followBehind && t.behind != null)
            {
                dest = t.behind.transform.position - t.behind.transform.forward * 1.3f + t.behind.transform.right * 0.3f;
                t.tol = 0.5f;
            }
            float d = Vector3.Distance(Flat(transform.position), Flat(dest));
            if (d > t.tol || t.followBehind)
            {
                nav.SetDest(dest);
                inp.move = nav.Steer(t.followBehind ? 0.3f : t.tol * 0.7f);
                inp.sprint = t.sprint && d > 4f;
                if (soldier.InCover && inp.move.sqrMagnitude > 0.05f) soldier.LeaveCover();
                if (d <= t.tol) inp.move = Vector3.zero;
            }
            if (d <= t.tol) t.arrived = true;
            if (t.arrived && t.interact) { inp.interact = true; t.interact = false; }
            if (t.arrived && t.coverDir != Vector3.zero && !soldier.InCover) { inp.move = t.coverDir; inp.cover = true; }
            if (t.crouch && !soldier.crouched) inp.crouch = true;
            if (t.aimAt != null && !t.aimAt.IsDead)
            {
                inp.aimPoint = t.aimAt.HeadHeight > 0 ? new Vector3(t.aimAt.transform.position.x, t.aimAt.HeadHeight - 0.05f, t.aimAt.transform.position.z) : t.aimAt.Center;
                inp.aim = true; inp.faceAim = true;
                if (t.fireNow) { inp.fire = true; inp.firePressed = true; t.fireNow = false; }
                return;
            }
            if (t.faceDir) { inp.aimPoint = transform.position + t.face * 10f + Vector3.up * 1.5f; inp.faceAim = true; }
            if (!t.noFire)
            {
                var enemy = PickEnemy();
                if (enemy != null && LineOfSight(soldier.EyePos, enemy)) AimAndFire(ref inp, enemy, accuracy, true);
            }
        }

        void AntiStuck(ref SoldierInput inp)
        {
            if (lead && nav != null && nav.stuckTime > 4f && Time.time > lastTeleportCheck)
            {
                // Test autopilot only: hop 1.5 m along the path so a scripted run can continue (reported as autopilot_warp).
                lastTeleportCheck = Time.time + 2f;
                Vector3 hop = nav.dest - transform.position; hop.y = 0;
                if (UnityEngine.AI.NavMesh.SamplePosition(transform.position + hop.normalized * 1.5f, out var h, 1.5f, UnityEngine.AI.NavMesh.AllAreas))
                { soldier.Teleport(h.position, transform.rotation); nav.stuckTime = 0; GameEvents.Raise("autopilot_warp"); }
                return;
            }
            if (lead || Time.time < lastTeleportCheck) return;
            lastTeleportCheck = Time.time + 1f;
            var l = Leader;
            if (l == null || l.IsDowned) return;
            float d = Vector3.Distance(transform.position, l.transform.position);
            if (nav.stuckTime > 1f) stuckTotal += 1f; else stuckTotal = 0;
            bool tooFar = d > 38f && order == Order.Follow;
            if (stuckTotal >= 5f && d > 8f || tooFar || transform.position.y < l.transform.position.y - 25f)
            {
                // Warp somewhere behind the leader, out of the camera's view.
                Vector3 back = -l.transform.forward;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = l.transform.position + Quaternion.Euler(0, i * 45f, 0) * back * 3f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas) && Mathf.Abs(hit.position.y - l.transform.position.y) < 1.5f)
                    {
                        bool seen = App.Cam != null && Vector3.Dot(App.Cam.transform.forward, (hit.position - App.Cam.transform.position).normalized) > 0.5f;
                        if (seen && i < 7) continue;
                        soldier.Teleport(hit.position, l.transform.rotation);
                        nav.Clear(); stuckTotal = 0;
                        GameEvents.Raise("partner_warp");
                        break;
                    }
                }
            }
        }
    }
}
