using UnityEngine;

namespace IBOfTwo
{
    /// Enemy behaviour: patrol/idle until alerted, then pick targets by aggro, fight from cover,
    /// flank, throw grenades at campers, rush (rushers) or push forward armored (heavies, boss).
    public class EnemyBrain : AIBrain
    {
        public enum Mode { Idle, Patrol, Combat, Search }
        public Mode mode = Mode.Combat;
        public Vector3[] patrol;
        int patrolIdx;
        public Vector3 lastKnown;
        public float alertRadius = 22f;
        public float sightRange = 45f;
        public bool holdPosition;        // snipers on perches, turret guys
        public Vector3 home;
        public float leash = 40f;
        float nextCoverChange, flankAt;
        bool flanking;
        public static int Alerts;
        public bool dummy;
        public bool rush;                 // walk at the targets and shoot (back-to-back, stalemate breaker)
        float lastSawTarget;
        public float unreachableSince = -1;

        LineRenderer laser;

        void LateUpdate()
        {
            if (soldier == null || App.Headless) return;
            bool on = soldier.profile.kind == EnemyKind.Sniper && !soldier.IsDead && mode == Mode.Combat && target != null && soldier.Current != null;
            if (on && laser == null)
            {
                laser = new GameObject("laser").AddComponent<LineRenderer>();
                laser.transform.SetParent(transform, false);
                laser.sharedMaterial = Res.Unlit(new Color(1f, 0.1f, 0.05f, 0.6f), true);
                laser.positionCount = 2; laser.startWidth = 0.015f; laser.endWidth = 0.01f;
                laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (laser != null)
            {
                laser.enabled = on;
                if (on)
                {
                    Vector3 a = soldier.Current.muzzle.position, b = soldier.aimPoint;
                    if (Physics.Linecast(a, b, out var hit, ~0, QueryTriggerInteraction.Ignore)) b = hit.point;
                    laser.SetPosition(0, a); laser.SetPosition(1, b);
                }
            }
        }

        void Start()
        {
            EnsureNav();
            home = transform.position;
            nextGrenade = Time.time + Random.Range(6f, 12f);
            flankAt = Time.time + Random.Range(8f, 16f);
            reactionReady = Time.time + soldier.profile.reaction;
            Noise.OnNoise += Heard;
        }

        protected override void OnDestroy() { base.OnDestroy(); Noise.OnNoise -= Heard; }

        void Heard(Soldier src, Vector3 p, float radius)
        {
            if (soldier == null || soldier.IsDead || src == null || src.team == soldier.team) return;
            if (mode == Mode.Combat || dummy) return;
            if (Vector3.Distance(p, transform.position) < radius) Alert(src.transform.position);
        }

        public void Alert(Vector3 at)
        {
            if (mode == Mode.Combat || dummy) return;
            mode = Mode.Combat; lastKnown = at;
            reactionReady = Time.time + soldier.profile.reaction + Random.value * 0.4f;
            Alerts++;
            GameEvents.Raise("enemy_alert");
            foreach (var o in Soldier.All)
                if (o != soldier && o.team == soldier.team && o.brain is EnemyBrain eb && eb.mode != Mode.Combat && Vector3.Distance(o.transform.position, transform.position) < alertRadius)
                    eb.Alert(at);
        }

        void OnDamaged(Soldier from) { if (from != null) Alert(from.transform.position); }

        public override void Think(ref SoldierInput inp)
        {
            EnsureNav();
            if (dummy) { inp.aimPoint = transform.position + transform.forward * 10f + Vector3.up * 1.4f; return; }
            inp.aimPoint = soldier.aimPoint == Vector3.zero ? transform.position + transform.forward * 10f : soldier.aimPoint;
            switch (mode)
            {
                case Mode.Idle: Idle(ref inp); break;
                case Mode.Patrol: Patrol(ref inp); break;
                default: Combat(ref inp); break;
            }
        }

        bool CanSee(Soldier p)
        {
            if (p.Feigning) return false;
            float d = Vector3.Distance(transform.position, p.transform.position);
            if (d > sightRange) return false;
            Vector3 to = (p.transform.position - transform.position).normalized;
            float fov = mode == Mode.Combat ? -1f : 0.35f;
            if (Vector3.Dot(transform.forward, to) < fov && d > 4f) return false;
            // Crouched players are harder to spot when unaware.
            if (mode != Mode.Combat && p.crouched && d > 14f) return false;
            return LineOfSight(soldier.EyePos, p);
        }

        void Idle(ref SoldierInput inp)
        {
            inp.aimPoint = transform.position + transform.forward * 10f + Vector3.up * 1.4f;
            foreach (var p in Opponents()) if (!p.ignoredByEnemies && CanSee(p) && !Aggro.IsGhost(p.playerIndex)) { Alert(p.transform.position); return; }
        }

        void Patrol(ref SoldierInput inp)
        {
            if (patrol == null || patrol.Length == 0) { Idle(ref inp); return; }
            nav.SetDest(patrol[patrolIdx]);
            inp.move = nav.Steer() * 0.45f;
            if (nav.Arrived(0.8f)) patrolIdx = (patrolIdx + 1) % patrol.Length;
            inp.aimPoint = transform.position + (inp.move.sqrMagnitude > 0.01f ? inp.move.normalized : transform.forward) * 10f + Vector3.up * 1.4f;
            foreach (var p in Opponents()) if (!p.ignoredByEnemies && CanSee(p) && !Aggro.IsGhost(p.playerIndex)) { Alert(p.transform.position); return; }
        }

        Soldier PickTarget()
        {
            Soldier best = null; float bestScore = float.MinValue;
            foreach (var p in Opponents())
            {
                if (p.ignoredByEnemies || p.state == SoldierState.Scripted && !p.lockMove) continue;
                float d = Vector3.Distance(transform.position, p.transform.position);
                float score = -d * 0.05f;
                if (p.playerIndex >= 0)
                {
                    score += Aggro.ShareOf(p.playerIndex) * 4f;
                    if (Aggro.IsGhost(p.playerIndex) && d > 6f) score -= 6f;
                    if (p.Feigning) score -= 20f;
                }
                if (p.IsDowned) score -= 3f;
                if (LineOfSight(soldier.EyePos, p)) score += 1.5f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        void Combat(ref SoldierInput inp)
        {
            if (Time.time > nextThink)
            {
                nextThink = Time.time + 0.4f + Random.value * 0.2f;
                var t = PickTarget();
                if (t != target) { target = t; reactionReady = Mathf.Max(reactionReady, Time.time + 0.25f); }
                if (target != null && LineOfSight(soldier.EyePos, target)) lastKnown = target.transform.position;
            }
            if (target == null) { inp.aimPoint = transform.position + transform.forward * 10f; return; }
            var kind = soldier.profile.kind;
            if (lastSawTarget == 0) lastSawTarget = Time.time;
            if (LineOfSight(soldier.EyePos, target)) lastSawTarget = Time.time;
            bool stale = Time.time - lastSawTarget > (holdPosition ? 45f : 22f);
            if (stale && nav.hasDest && !nav.pathValid) { if (unreachableSince < 0) unreachableSince = Time.time; }
            else if (!stale) unreachableSince = -1;
            if (rush || stale)
            {
                float d0 = Vector3.Distance(transform.position, target.transform.position);
                if (soldier.InCover) soldier.LeaveCover();
                if (d0 > 7f || !LineOfSight(soldier.EyePos, target)) { nav.SetDest(target.transform.position); inp.move = nav.Steer(4f) * (rush ? 0.75f : 1f); }
                AimAndFire(ref inp, target, soldier.profile.accuracy * Diff.EnemyAccuracy * (rush ? 0.6f : 0.9f), d0 < 30f);
                return;
            }
            float dist = Vector3.Distance(transform.position, target.transform.position);
            bool ghostTarget = target.playerIndex >= 0 && Aggro.IsGhost(target.playerIndex) && dist > 6f;
            float acc = soldier.profile.accuracy * Diff.EnemyAccuracy * (ghostTarget ? 0.4f : 1f);

            if (kind == EnemyKind.Heavy || kind == EnemyKind.Boss) { HeavyPush(ref inp, dist, acc); return; }
            if (kind == EnemyKind.Rusher && dist > 5f && Random.value < 0.995f)
            {
                nav.SetDest(target.transform.position);
                inp.move = nav.Steer(3f);
                inp.sprint = dist > 12f;
                AimAndFire(ref inp, target, acc * 0.8f, dist < 18f && !inp.sprint);
                return;
            }

            // Grenades at players who camp in cover.
            if (soldier.grenades > 0 && Time.time > nextGrenade && dist > 8f && dist < 26f && target.InCover && !ghostTarget)
            {
                nextGrenade = Time.time + Random.Range(10f, 18f);
                if (Random.value < 0.75f) { inp.aimPoint = target.transform.position + (target.transform.position - transform.position).normalized * 0.6f; inp.grenade = true; GameEvents.Raise("grenade_incoming"); return; }
            }

            // Cover management.
            bool needCover = cover == null || !cover.Protects(target.transform.position) || Time.time > nextCoverChange;
            if (!holdPosition && needCover)
            {
                bool doFlank = Time.time > flankAt && (kind == EnemyKind.Rifleman || kind == EnemyKind.Shotgunner || kind == EnemyKind.Guard) && Random.value < 0.5f;
                float maxAnchor = kind == EnemyKind.Shotgunner ? 22f : 18f;
                Vector3 anchor = Vector3.Distance(transform.position, home) > leash ? home : transform.position;
                float minT = kind == EnemyKind.Shotgunner ? 3f : kind == EnemyKind.Sniper ? 18f : 7f;
                float maxT = kind == EnemyKind.Shotgunner ? 14f : kind == EnemyKind.Sniper ? 80f : 34f;
                var cp = FindCover(target.transform.position, anchor, maxAnchor, minT, maxT, doFlank, transform.position);
                if (cp != null) { Reserve(cp); flanking = doFlank; if (doFlank) { flankAt = Time.time + Random.Range(14f, 24f); GameEvents.Raise("enemy_flank"); } }
                nextCoverChange = Time.time + Random.Range(9f, 16f);
            }
            if (cover != null && !holdPosition)
            {
                bool there = soldier.InCover && soldier.aiCover == cover;
                if (!there)
                {
                    GoToCover(ref inp, flanking || dist < 10f);
                    AimAndFire(ref inp, target, acc * 0.6f, !inp.sprint && Random.value < 0.6f);
                    return;
                }
            }
            else if (!holdPosition)
            {
                // No cover: keep a fighting distance.
                Vector3 want = target.transform.position + (transform.position - target.transform.position).normalized * 14f;
                nav.SetDest(want);
                inp.move = nav.Steer(2f) * 0.7f;
                inp.crouch = false;
            }
            AimAndFire(ref inp, target, acc, true);
        }

        void HeavyPush(ref SoldierInput inp, float dist, float acc)
        {
            // Heavies walk straight at their target, always facing it so the armored front takes the hits.
            if (dist > 7f && !holdPosition) { nav.SetDest(target.transform.position); inp.move = nav.Steer(5f) * 0.8f; }
            AimAndFire(ref inp, target, acc, dist < 40f);
            inp.faceAim = true;
            if (soldier.profile.kind == EnemyKind.Boss && soldier.grenades > 0 && Time.time > nextGrenade && dist > 6f && dist < 24f)
            {
                nextGrenade = Time.time + Random.Range(15f, 20f);
                inp.aimPoint = target.transform.position; inp.grenade = true; GameEvents.Raise("grenade_incoming");
            }
            if (dist < 2.2f && Random.value < 0.02f) inp.melee = true;
        }
    }
}
