using System.Collections.Generic;
using UnityEngine;

namespace IBOfTwo
{
    /// One combatant (player, partner or enemy). Brains feed it SoldierInput; it handles movement,
    /// cover, weapons, damage, the downed / drag / revive cycle, feigning death, shield and scripted poses.
    [RequireComponent(typeof(CharacterController))]
    public class Soldier : MonoBehaviour
    {
        public static readonly List<Soldier> All = new List<Soldier>();
        public static readonly Soldier[] Players = new Soldier[2];

        public Team team;
        public int playerIndex = -1;     // 0 IB, 1 Tsel, -1 enemy
        public Profile profile;
        public float maxHealth, health;
        public SoldierState state;
        public Brain brain;
        public SoldierInput input;

        public CharacterController Controller { get; private set; }
        public SoldierRig rig;
        public Animator anim;
        public readonly Weapon[] weapons = new Weapon[3];
        public int slot;
        public int grenades = 3;
        public Weapon Current => weapons[slot] ?? weapons[1];

        // Movement
        Vector3 vel; float vy;
        public Vector3 Velocity => vel;
        public bool crouched;
        public bool lockMove;            // back-to-back
        public bool sprinting { get; private set; }
        public Vector3 aimPoint;
        public bool aiming;
        float lastShot = -10f, lastDamage = -10f;
        public float LastShotTime => lastShot;
        public float LastDamageTime => lastDamage;

        // Cover
        public CoverSurface coverSurface;
        public Vector3 coverNormal, coverPoint;
        public bool coverLow;
        public float coverLean;          // -1/0/1 while popping out
        float coverY;
        float coverPush, leaveTimer;
        public CoverPoint aiCover;

        // Actions
        float actionUntil; int actionId;
        float reloadUntil; bool reloading;
        float throwAt; Vector3 throwTarget; bool throwPending;
        float meleeAt; bool meleePending;
        float rollUntil; Vector3 rollDir;

        // Downed / drag / revive
        public float bleed;
        public Soldier dragging, draggedBy, reviving;
        float reviveUntil;
        float feignUntil, getUpUntil;
        public ShieldItem shield;
        public int scriptedPose;
        public int deathIdx;
        public bool invulnerable, ignoredByEnemies;
        public float damageTakenMul = 1f;
        public float minHealth;          // > 0: cannot go down (back-to-back)

        public float HeadHeight => rig != null && rig.head != null ? rig.head.position.y : transform.position.y + 1.65f * profile.scale;
        public Vector3 Center => transform.position + Vector3.up * (IsDowned ? 0.35f : crouched || (state == SoldierState.Cover && coverLow && coverLean == 0) ? 0.75f : 1.15f) * profile.scale;
        public Vector3 EyePos => transform.position + Vector3.up * (IsDowned ? 0.45f : crouched || (state == SoldierState.Cover && coverLow && coverLean == 0 && !aiming) ? 1.0f : 1.6f) * profile.scale;
        public bool IsDead => state == SoldierState.Dead;
        public bool IsDowned => state == SoldierState.Downed || state == SoldierState.Dragged;
        public bool IsUp => !IsDead && !IsDowned;
        public bool IsHumanControlled => brain != null && brain.IsHuman;
        public bool InCover => state == SoldierState.Cover;
        public bool Feigning => state == SoldierState.Feign;
        public float Health01 => Mathf.Clamp01(health / maxHealth);
        public Soldier Partner => playerIndex < 0 ? null : Players[1 - playerIndex];
        public bool Targetable => IsUp && !Feigning && state != SoldierState.Scripted || IsDowned;

        public static Soldier Spawn(Profile p, Team team, Vector3 pos, Quaternion rot, int playerIndex = -1)
        {
            GameObject go = Res.Spawn("Gen/Characters/" + p.model, pos, rot);
            if (go == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(go.GetComponent<Collider>());
                go.transform.position = pos + Vector3.up; go.transform.rotation = rot;
                var root = new GameObject(p.model); root.transform.position = pos; root.transform.rotation = rot;
                go.transform.SetParent(root.transform, true);
                go = root;
            }
            go.name = p.name;
            go.transform.localScale = Vector3.one * p.scale;
            go.layer = Layers.Character;
            var cc = go.GetComponent<CharacterController>(); if (cc == null) cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.32f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.55f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f;
            var s = go.AddComponent<Soldier>();
            s.profile = p; s.team = team; s.playerIndex = playerIndex;
            s.maxHealth = s.health = p.health * (team == Team.Enemies ? Diff.EnemyHealth : 1f);
            s.grenades = team == Team.Players ? 3 : p.grenades;
            s.Init();
            if (playerIndex >= 0) Players[playerIndex] = s;
            return s;
        }

        void Init()
        {
            Controller = GetComponent<CharacterController>();
            anim = GetComponentInChildren<Animator>();
            if (anim != null) { anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms; }
            rig = gameObject.AddComponent<SoldierRig>();
            rig.Setup(this);
            var save = SaveData.Current;
            if (team == Team.Players)
            {
                var load = playerIndex == 0 ? save.loadoutIB : save.loadoutTsel;
                for (int i = 0; i < 3; i++)
                {
                    var d = WeaponData.Get(load[i]);
                    weapons[i] = new Weapon(d, save.Get(d.id));
                }
            }
            else
            {
                weapons[0] = new Weapon(WeaponData.Get(profile.primary), null);
                weapons[1] = new Weapon(WeaponData.Get(profile.secondary), null);
                weapons[0].reserve = 9999;
            }
            for (int i = 0; i < 3; i++) if (weapons[i] != null) { weapons[i].CreateModel(transform); weapons[i].model.gameObject.SetActive(false); }
            slot = 0;
            ShowWeapon();
            if (rig != null) rig.ApplyTint(profile.tint);
            if (team == Team.Enemies && Fx.Low)
                foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); if (playerIndex >= 0 && Players[playerIndex] == this) Players[playerIndex] = null; }

        public void SetSlot(int s)
        {
            if (weapons[s] == null || s == slot) return;
            if (shield != null && weapons[s].data.TwoHanded) return;
            slot = s; reloading = false;
            ShowWeapon();
            Sfx.At("switch", transform.position, 0.5f);
        }

        public void ShowWeapon()
        {
            for (int i = 0; i < 3; i++) if (weapons[i] != null && weapons[i].model) weapons[i].model.gameObject.SetActive(i == slot && !IsDead);
            rig?.SetWeapon(Current);
            var back = weapons[0];
            if (back != null && back != Current && back.model && back.data.TwoHanded && !IsDead && rig != null)
            {
                back.model.gameObject.SetActive(true);
                rig.SetBack(back);
            }
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            if (IsDead) { rig?.Tick(this); return; }
            float dt = Time.deltaTime;
            if (brain != null && state != SoldierState.Scripted) { input = default; input.aimPoint = aimPoint; brain.Think(ref input); }
            else if (state == SoldierState.Scripted) { var keepAim = input.aimPoint; input = default; input.aimPoint = keepAim; }
            aimPoint = input.aimPoint;

            if (team == Team.Players && state != SoldierState.Downed && state != SoldierState.Dragged && Time.time - lastDamage > 4f && health < maxHealth)
                health = Mathf.Min(maxHealth, health + Diff.Regen * dt);

            switch (state)
            {
                case SoldierState.Normal: UpdateNormal(dt); break;
                case SoldierState.Cover: UpdateCover(dt); break;
                case SoldierState.Roll: UpdateRoll(dt); break;
                case SoldierState.Downed: UpdateDowned(dt); break;
                case SoldierState.Dragged: UpdateDragged(dt); break;
                case SoldierState.Dragging: UpdateDragging(dt); break;
                case SoldierState.Reviving: UpdateReviving(dt); break;
                case SoldierState.Feign: UpdateFeign(dt); break;
                case SoldierState.Scripted: ApplyGravityOnly(dt); break;
            }
            UpdateActions();
            GroundGuard();
            if (Current != null) Current.kick = Mathf.MoveTowards(Current.kick, 0, dt * 6f);
            rig?.Tick(this);
            if (playerIndex >= 0 && App.AutoPlay && Mathf.Abs(transform.position.y - lastY) > 2.5f && lastY > -999f)
                Debug.Log($"TEST JUMP {name} {lastY:0.0}->{transform.position.y:0.0} at {transform.position} state={state} prevState={prevState} cover={(coverSurface ? coverSurface.name + "@" + coverSurface.transform.position + " top=" + coverSurface.top : "-")} aiCover={(aiCover != null ? aiCover.pos.ToString() : "-")} vel={vel} vy={vy}");
            if (playerIndex >= 0 && App.AutoPlay && Mathf.Abs(transform.position.y - lastLoggedY) > 1.5f && System.Array.IndexOf(App.Args, "-tracey") >= 0)
            { Debug.Log($"TEST Y {name} {lastLoggedY:0.0}->{transform.position.y:0.0} at {transform.position} state={state} grounded={Controller.isGrounded} vel={vel}"); lastLoggedY = transform.position.y; }
            lastY = transform.position.y; prevState = state;
        }
        float lastY = -1000f, lastLoggedY; SoldierState prevState;

        void GroundGuard() { }

        bool CanAct => !reloading && Time.time > actionUntil && !throwPending && !meleePending;

        void UpdateNormal(float dt)
        {
            if (Time.time < getUpUntil) { Move(Vector3.zero, 0, dt); return; }
            bool canSprint = shield == null && !input.aim && !input.fire && input.move.magnitude > 0.5f;
            sprinting = input.sprint && canSprint && !crouched;
            if (input.sprint && crouched) crouched = false;
            if (input.crouch && shield == null) { crouched = !crouched; if (IsHumanControlled || playerIndex == 0) GameEvents.Raise("crouch"); }
            if (sprinting && playerIndex == 0) GameEvents.Raise("sprint");
            aiming = input.aim && shield == null || input.aim && Current != null && !Current.data.TwoHanded;

            float speed = profile.run;
            if (sprinting) speed *= 1.45f;
            else if (aiming) speed *= 0.5f;
            if (crouched) speed = profile.run * 0.45f;
            if (shield != null) speed = 2.3f;
            if (Aggro.OverkillActive && team == Team.Players) speed *= 1.3f;
            Vector3 mv = lockMove ? Vector3.zero : Vector3.ClampMagnitude(input.move, 1f);
            Move(mv, speed, dt);

            bool faceAim = aiming || input.fire || input.faceAim || lockMove || Time.time - lastShot < 0.8f || shield != null;
            Vector3 face = faceAim ? (aimPoint - transform.position) : vel;
            Face(face, faceAim ? 900f : 600f, dt);

            HandleWeapons(true);
            if (input.roll && shield == null && mv.sqrMagnitude > 0.1f && !lockMove && CanAct) StartRoll(mv);
            if (input.interact) TryInteract();
            if (input.feign && team == Team.Players && shield == null && !lockMove) StartFeign();
            if (state == SoldierState.Normal && !lockMove && shield == null) TryAutoCover(mv, dt);
        }

        void Move(Vector3 dir, float speed, float dt)
        {
            Vector3 target = dir * speed;
            vel = Vector3.MoveTowards(vel, target, (target.sqrMagnitude > vel.sqrMagnitude ? 22f : 30f) * dt);
            if (Controller.isGrounded) vy = -2f; else vy -= 22f * dt;
            if (Controller.enabled) Controller.Move((vel + Vector3.up * vy) * dt);
        }

        void ApplyGravityOnly(float dt)
        {
            vel = Vector3.zero;
            if (Controller.enabled && !scriptedNoGravity) { if (Controller.isGrounded) vy = -2f; else vy -= 22f * dt; Controller.Move(Vector3.up * vy * dt); }
        }
        [System.NonSerialized] public bool scriptedNoGravity;

        public void Face(Vector3 dir, float degPerSec, float dt)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) return;
            var target = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, degPerSec * dt);
        }

        // ------------------------------------------------------------------ weapons
        void HandleWeapons(bool allowFire)
        {
            var w = Current;
            if (w == null) return;
            if (input.switchWeapon && CanAct && shield == null) SetSlot(slot == 0 ? 1 : 0);
            if (input.special && CanAct && shield == null && weapons[2] != null) SetSlot(slot == 2 ? 0 : 2);
            bool infinite = Aggro.OverkillActive && team == Team.Players || team == Team.Enemies && w.reserve > 0 && false;
            if (input.reload && w.CanReload && CanAct) StartReload();
            if (w.Empty && !infinite && CanAct)
            {
                if (w.CanReload) StartReload();
                else if (slot == 0 && weapons[1] != null) SetSlot(1);
            }
            if (input.grenade && grenades > 0 && CanAct && shield == null && state != SoldierState.Downed) StartThrow(aimPoint);
            if (input.melee && CanAct && state != SoldierState.Downed) StartMelee();
            if (allowFire && (w.data.auto ? input.fire : input.firePressed || input.fire && team == Team.Enemies) && CanAct && !sprinting)
            {
                float spread = aiming ? w.st.spreadAds : w.st.spreadHip;
                if (crouched || state == SoldierState.Cover) spread *= 0.8f;
                if (vel.magnitude > 1f) spread *= 1.35f;
                if (team == Team.Enemies) spread = spread * 1.6f + (1f - profile.accuracy * Diff.EnemyAccuracy) * 6f;
                if (state == SoldierState.Cover && coverLean == 0 && !aiming) spread *= 3.2f; // blind fire
                float mul = Aggro.OverkillActive && team == Team.Players ? 2f : 1f;
                if (team == Team.Enemies && w.data.kind == WeaponKind.Sniper) mul *= 0.45f;
                if (team == Team.Enemies && w.data.kind == WeaponKind.Shotgun) mul *= 0.8f;
                if (team == Team.Enemies && w.data.kind == WeaponKind.LMG) mul *= profile.kind == EnemyKind.Boss ? 0.32f : 0.42f;
                if (team == Team.Players && playerIndex == 1 && !IsHumanControlled) mul *= 0.9f;
                if (w.Fire(this, aimPoint, spread, mul, infinite || team == Team.Enemies && w.data.slot == WeaponSlot.Primary && false))
                {
                    lastShot = Time.time;
                    if (state == SoldierState.Cover && coverLean == 0 && !aiming) GameEvents.Raise("blindfire");
                    if (IsHumanControlled) App.Rumble(w.data.kind == WeaponKind.Shotgun || w.data.kind == WeaponKind.Sniper ? 0.7f : 0.25f, 0.08f);
                }
            }
            if (team == Team.Enemies && w.Empty) { w.reserve = 999; }
        }

        void StartReload()
        {
            var w = Current;
            reloading = true;
            reloadUntil = Time.time + w.data.reload * (team == Team.Enemies ? 1.2f : 1f);
            Sfx.At(w.data.reloadSound, transform.position, 0.7f);
            rig?.PlayAction(w.data.TwoHanded ? 1 : 2, w.data.reload);
            GameEvents.Raise(team == Team.Players ? "player_reload" : "enemy_reload");
        }

        void StartThrow(Vector3 target)
        {
            throwPending = true; throwAt = Time.time + 0.55f; throwTarget = target;
            actionUntil = Time.time + 1.0f;
            rig?.PlayAction(3, 1.0f);
        }

        void StartMelee()
        {
            meleePending = true; meleeAt = Time.time + 0.3f; actionUntil = Time.time + 0.8f;
            rig?.PlayAction(4, 0.8f);
            GameEvents.Raise("melee");
        }

        void UpdateActions()
        {
            if (reloading && Time.time >= reloadUntil)
            {
                reloading = false;
                if (Current != null) Current.FinishReload(team == Team.Enemies || state == SoldierState.Downed);
            }
            if (throwPending && Time.time >= throwAt)
            {
                throwPending = false;
                if (grenades > 0 && !IsDead)
                {
                    if (!(Aggro.OverkillActive && team == Team.Players)) grenades--;
                    var from = transform.position + Vector3.up * 1.7f * profile.scale + transform.forward * 0.4f + transform.right * 0.2f;
                    Grenade.Throw(this, from, throwTarget);
                }
            }
            if (meleePending && Time.time >= meleeAt)
            {
                meleePending = false;
                foreach (var s in All)
                {
                    if (s == this || s.team == team || s.IsDead) continue;
                    Vector3 d = s.transform.position - transform.position; d.y = 0;
                    if (d.magnitude < 1.9f && Vector3.Dot(d.normalized, transform.forward) > 0.3f)
                    {
                        s.TakeDamage(s.profile.kind == EnemyKind.Boss ? 120f : s.profile.kind == EnemyKind.Heavy ? 140f : 150f, this, s.Center, transform.forward, false, true);
                        Sfx.At("punch", s.Center, 0.9f);
                        if (IsHumanControlled) App.Rumble(0.8f, 0.15f);
                        break;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ cover
        void TryAutoCover(Vector3 mv, float dt)
        {
            if (input.takeCover != null)
            {
                var cp = input.takeCover;
                if (Vector3.Distance(Flat(transform.position), Flat(cp.pos)) < 0.6f) EnterCover(cp.surface, cp.pos, cp.normal, cp);
                return;
            }
            bool pressed = input.cover;
            if (!pressed && !IsHumanControlled) return; // bots take cover deliberately (takeCover / cover)
            if (!pressed && mv.sqrMagnitude < 0.25f) { coverPush = 0; return; }
            Vector3 dir = pressed ? (mv.sqrMagnitude > 0.1f ? mv.normalized : transform.forward) : mv.normalized;
            float range = pressed ? 2.2f : 0.85f;
            if (Physics.SphereCast(transform.position + Vector3.up * 0.7f, 0.25f, dir, out var hit, range, ~0, QueryTriggerInteraction.Ignore))
            {
                var cs = hit.collider.GetComponent<CoverSurface>();
                if (cs != null && Vector3.Dot(hit.normal, -dir) > 0.55f)
                {
                    coverPush += dt;
                    if (pressed || coverPush > 0.12f)
                    {
                        cs.FaceAt(transform.position, out var p, out var n, out _, out _);
                        EnterCover(cs, p + n * 0.42f, n, null);
                    }
                    return;
                }
            }
            coverPush = 0;
        }

        public void EnterCover(CoverSurface cs, Vector3 pos, Vector3 normal, CoverPoint cp)
        {
            if (shield != null || cs == null) return;
            state = SoldierState.Cover;
            coverSurface = cs; coverNormal = normal; coverPoint = pos; coverLow = cs.low; coverY = transform.position.y;
            coverLean = 0; leaveTimer = 0; crouched = false; sprinting = false;
            if (aiCover != null && aiCover.occupant == this) aiCover.occupant = null;
            aiCover = cp; if (cp != null) cp.occupant = this;
            GameEvents.Raise(team == Team.Players ? "player_cover" : "enemy_cover");
            if (IsHumanControlled) Sfx.At("land", transform.position, 0.4f);
        }

        public void LeaveCover()
        {
            if (state != SoldierState.Cover) return;
            state = SoldierState.Normal; coverSurface = null; coverLean = 0;
            if (aiCover != null && aiCover.occupant == this) aiCover.occupant = null;
            aiCover = null;
        }

        void UpdateCover(float dt)
        {
            if (coverSurface == null) { LeaveCover(); return; }
            if (transform.position.y > coverY + 0.5f)
            {
                // PhysX CCT can climb a box edge while pressed against it; cover never changes height.
                LeaveCover();
                Teleport(new Vector3(transform.position.x, coverY, transform.position.z) + coverNormal * 0.3f, transform.rotation);
                GameEvents.Raise("ground_guard");
                return;
            }
            aiming = input.aim;
            Vector3 mv = Vector3.ClampMagnitude(input.move, 1f);
            Vector3 along = Vector3.Cross(Vector3.up, coverNormal).normalized;
            float side = Vector3.Dot(mv, along);
            float away = Vector3.Dot(mv, coverNormal);

            // Leave cover: move away from the wall, sprint or roll.
            if (away > 0.6f && !aiming) { leaveTimer += dt; if (leaveTimer > 0.18f) { LeaveCover(); return; } } else leaveTimer = 0;
            if (input.sprint && mv.sqrMagnitude > 0.3f && away > 0.2f) { LeaveCover(); return; }
            if (input.roll && mv.sqrMagnitude > 0.1f) { LeaveCover(); StartRoll(mv); return; }
            if (input.cover && IsHumanControlled) { if (!TryCoverSwap()) LeaveCover(); return; }
            if (input.interact) TryInteract();

            coverSurface.FaceAt(transform.position, out var fp, out var fn, out float edgeDist, out float edgeSign);
            if (Vector3.Dot(fn, coverNormal) > 0.7f) coverNormal = fn;
            along = Vector3.Cross(Vector3.up, coverNormal).normalized;

            // Lean/pop decision when aiming.
            if (aiming || input.fire && !IsHumanControlled && input.leanSide != 0)
            {
                if (coverLow) coverLean = 0.001f; // stand up over the top
                else
                {
                    float want = input.leanSide != 0 ? Mathf.Sign(input.leanSide) : edgeSign;
                    coverLean = edgeDist < 1.3f || input.leanSide != 0 ? want : (Vector3.Dot(aimPoint - transform.position, along) >= 0 ? 1 : -1);
                }
            }
            else coverLean = 0;

            float speed = coverLow ? 1.7f : 2.0f;
            Vector3 slide = coverLean == 0 ? along * side * speed : Vector3.zero;
            // Stop at edges.
            if (edgeDist < 0.35f && Mathf.Sign(side) == edgeSign) slide = Vector3.zero;
            Vector3 targetPos = fp + coverNormal * 0.42f;
            if (coverLean != 0 && !coverLow) targetPos += along * coverLean * (0.75f - Mathf.Min(0.4f, edgeDist * 0.3f)) + coverNormal * 0.25f;
            Vector3 toTarget = targetPos - transform.position; toTarget.y = 0;
            Vector3 corr = Vector3.ClampMagnitude(toTarget * 8f, 3f);
            if (coverLean == 0) corr -= along * Vector3.Dot(corr, along); // only pull toward the wall while sliding
            vel = slide + corr;
            if (Controller.isGrounded) vy = -2f; else vy -= 22f * dt;
            Controller.Move((vel + Vector3.up * vy) * dt);
            coverPoint = transform.position;

            if (aiming || input.fire) Face(aimPoint - transform.position, 900f, dt);
            else Face(coverNormal, 500f, dt);
            HandleWeapons(true);
        }

        bool TryCoverSwap()
        {
            Vector3 dir = App.Cam != null ? App.Cam.transform.forward : transform.forward; dir.y = 0; dir.Normalize();
            if (Vector3.Dot(dir, coverNormal) < 0.2f) return false;
            if (Physics.SphereCast(transform.position + Vector3.up * 0.7f, 0.3f, dir, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                var cs = hit.collider.GetComponent<CoverSurface>();
                if (cs != null && cs != coverSurface)
                {
                    cs.FaceAt(hit.point - dir * 0.5f, out var p, out var n, out _, out _);
                    LeaveCover();
                    if (brain is PlayerBrain pb) pb.RunToCover(cs, p + n * 0.42f, n);
                    GameEvents.Raise("cover_swap");
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ roll
        void StartRoll(Vector3 dir)
        {
            state = SoldierState.Roll; rollDir = dir.normalized; rollUntil = Time.time + 0.75f;
            crouched = false;
            transform.rotation = Quaternion.LookRotation(rollDir);
            rig?.Roll();
            GameEvents.Raise("roll");
        }

        void UpdateRoll(float dt)
        {
            vel = rollDir * 5.5f;
            if (Controller.isGrounded) vy = -2f; else vy -= 22f * dt;
            Controller.Move((vel + Vector3.up * vy) * dt);
            if (Time.time >= rollUntil) state = SoldierState.Normal;
        }

        // ------------------------------------------------------------------ interact
        void TryInteract()
        {
            var it = Interactable.Nearest(this);
            if (it != null) { it.onUse?.Invoke(this); GameEvents.Raise("interact"); }
        }

        // ------------------------------------------------------------------ damage
        public bool Armored(Vector3 shotDir) => profile.armorFront > 0 && Vector3.Dot(-shotDir, transform.forward) > 0.35f;

        public void TakeDamage(float dmg, Soldier from, Vector3 point, Vector3 dir, bool headshot, bool explosion)
        {
            if (IsDead || invulnerable) return;
            if (from != null && from.team == team && !explosion) return;
            if (team == Team.Players)
            {
                if (Aggro.OverkillActive) return;
                if (from != null && from.team == Team.Players) { dmg *= 0.2f; }
                else dmg *= Diff.EnemyDamage;
                if (Feigning && !explosion) dmg *= 0.2f;
                if (Current != null && Current.st.frontalBlock > 0 && aiming && Vector3.Dot(-dir, transform.forward) > 0.5f) dmg *= 1f - Current.st.frontalBlock;
                if (IsDowned) dmg *= 0.25f;
            }
            else
            {
                if (!explosion && Armored(dir)) { dmg *= 1f - profile.armorFront; headshot = false; }
                if (headshot && profile.kind != EnemyKind.Boss) dmg *= 1.2f;
                if (state == SoldierState.Normal && from != null && from.playerIndex >= 0 && Aggro.IsGhost(from.playerIndex)) dmg *= 1.25f; // flanking bonus
            }
            dmg *= damageTakenMul;
            lastDamage = Time.time;
            if (team == Team.Players && playerIndex >= 0 && App.AutoPlay)
            {
                string src = "dmgsrc_" + (from == null ? "none" : from.team == Team.Players ? "friendly" : from.profile.kind.ToString()) + (explosion ? "_blast" : "");
                GameEvents.Counts.TryGetValue(src, out var c); GameEvents.Counts[src] = c + Mathf.RoundToInt(dmg);
            }
            if (team == Team.Enemies && from != null && from.playerIndex >= 0) Aggro.Add(from, dmg * 0.04f);

            if (IsDowned) { bleed -= dmg * 0.05f; return; }
            health -= dmg;
            if (minHealth > 0 && health < minHealth) health = minHealth;
            if (IsHumanControlled) { App.Rumble(Mathf.Clamp01(dmg / 25f), 0.15f); App.Hurt(dmg); }
            brain?.SendMessage("OnDamaged", from, SendMessageOptions.DontRequireReceiver);
            if (health <= 0)
            {
                if (team == Team.Players) GoDown(); else Die(from, headshot, dir);
            }
            else if (team == Team.Enemies && dmg > 20f && Random.value < 0.35f) rig?.PlayAction(5, 0.4f);
        }

        public void ForceDown() { if (IsUp) { health = 0; lastDamage = Time.time; GoDown(); } }

        void GoDown()
        {
            if (shield) DropShield();
            if (dragging) StopDragging();
            LeaveCover();
            state = SoldierState.Downed; health = 0; bleed = Diff.BleedOut;
            reloading = false; throwPending = false; meleePending = false;
            crouched = false; lockMove = false;
            if (weapons[1] != null) { slot = 1; ShowWeapon(); }
            rig?.Downed(true);
            Aggro.value[playerIndex] *= 0.3f;
            GameEvents.Raise(playerIndex == 0 ? "ib_down" : "tsel_down");
            if (IsHumanControlled) App.Rumble(1f, 0.4f);
        }

        void UpdateDowned(float dt)
        {
            bleed -= dt;
            if (bleed <= 0) { Die(null, false, Vector3.forward); return; }
            aiming = input.aim || input.fire;
            Move(Vector3.ClampMagnitude(input.move, 1f), 0.75f, dt);
            Face(aiming || input.fire ? aimPoint - transform.position : vel, 300f, dt);
            if (Current != null && Current.data.TwoHanded && weapons[1] != null) { slot = 1; ShowWeapon(); }
            HandleWeapons(true);
        }

        void UpdateDragged(float dt)
        {
            bleed -= dt * 0.5f;
            if (draggedBy == null || draggedBy.state != SoldierState.Dragging) { state = SoldierState.Downed; draggedBy = null; return; }
            aiming = input.aim || input.fire;
            var d = draggedBy.transform;
            Vector3 target = d.position + d.forward * 0.95f;
            Controller.enabled = false;
            transform.position = Vector3.Lerp(transform.position, target, 12f * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.forward), 8f * dt);
            Controller.enabled = true;
            HandleWeapons(true);
        }

        public void StartDragging(Soldier downed)
        {
            if (downed == null || !downed.IsDowned || shield != null) return;
            LeaveCover();
            state = SoldierState.Dragging; dragging = downed;
            downed.state = SoldierState.Dragged; downed.draggedBy = this;
            if (Current != null && Current.data.TwoHanded && weapons[1] != null) { slot = 1; ShowWeapon(); }
            rig?.Dragging(true);
            GameEvents.Raise("drag");
        }

        public void StopDragging()
        {
            if (dragging != null && dragging.state == SoldierState.Dragged) { dragging.state = SoldierState.Downed; dragging.draggedBy = null; }
            dragging = null;
            if (state == SoldierState.Dragging) state = SoldierState.Normal;
            rig?.Dragging(false);
            if (slot == 1 && weapons[0] != null) { slot = 0; ShowWeapon(); }
        }

        void UpdateDragging(float dt)
        {
            if (dragging == null || !dragging.IsDowned) { StopDragging(); return; }
            Vector3 mv = Vector3.ClampMagnitude(input.move, 1f);
            Move(mv, 1.9f, dt);
            if (mv.sqrMagnitude > 0.05f) Face(-mv, 240f, dt);
            aiming = input.aim;
            HandleWeapons(true);
            if (input.interact) { var target = dragging; StopDragging(); StartRevive(target); }
        }

        public void StartRevive(Soldier target)
        {
            if (target == null || !target.IsDowned) return;
            if (state == SoldierState.Dragging) StopDragging();
            LeaveCover();
            if (target.draggedBy != null) target.draggedBy.StopDragging();
            state = SoldierState.Reviving; reviving = target; reviveUntil = Time.time + 2.2f;
            Vector3 d = target.transform.position - transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
            rig?.Reviving(true);
            GameEvents.Raise("revive_start");
        }

        void UpdateReviving(float dt)
        {
            Move(Vector3.zero, 0, dt);
            if (reviving == null || !reviving.IsDowned) { state = SoldierState.Normal; rig?.Reviving(false); reviving = null; return; }
            if (Time.time >= reviveUntil)
            {
                reviving.Revive();
                reviving = null; state = SoldierState.Normal; rig?.Reviving(false);
            }
        }

        public void Revive()
        {
            if (!IsDowned) return;
            if (draggedBy) draggedBy.StopDragging();
            state = SoldierState.Normal; health = maxHealth * 0.6f; bleed = 0;
            getUpUntil = Time.time + 1.1f;
            rig?.Downed(false);
            if (weapons[0] != null) { slot = 0; ShowWeapon(); }
            lastDamage = Time.time;
            GameEvents.Raise(playerIndex == 0 ? "ib_revived" : "tsel_revived");
        }

        // ------------------------------------------------------------------ feign death
        void StartFeign()
        {
            LeaveCover();
            state = SoldierState.Feign; feignUntil = Time.time + 7f;
            Aggro.Feign(playerIndex, 7f);
            rig?.Feign(true);
            GameEvents.Raise("feign");
        }

        void UpdateFeign(float dt)
        {
            Move(Vector3.zero, 0, dt);
            if (Time.time > feignUntil || !input.feign && Time.time > feignUntil - 6f)
            {
                state = SoldierState.Normal; getUpUntil = Time.time + 1.1f;
                Aggro.feignUntil[playerIndex] = Time.time + 1.2f;
                rig?.Feign(false);
            }
        }

        // ------------------------------------------------------------------ shield
        public void PickShield(ShieldItem s)
        {
            if (shield != null || s == null) return;
            LeaveCover();
            shield = s; s.SetCarrier(this);
            crouched = false;
            if (weapons[1] != null) { slot = 1; ShowWeapon(); }
            rig?.AttachShield(s);
            GameEvents.Raise("shield_pick");
        }

        public void DropShield()
        {
            if (shield == null) return;
            var s = shield; shield = null;
            rig?.AttachShield(null);
            s.SetCarrier(null);
            if (weapons[0] != null && IsUp) { slot = 0; ShowWeapon(); }
            GameEvents.Raise("shield_drop");
        }

        // ------------------------------------------------------------------ scripted
        public void SetScripted(bool on, int pose = 0)
        {
            if (on) { LeaveCover(); if (dragging) StopDragging(); state = SoldierState.Scripted; scriptedPose = pose; vel = Vector3.zero; }
            else if (state == SoldierState.Scripted) state = SoldierState.Normal;
            scriptedNoGravity = false;
            rig?.Pose(on ? pose : -1);
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            if (playerIndex >= 0 && App.AutoPlay && Mathf.Abs(pos.y - transform.position.y) > 2.5f) Debug.Log("TEST TELEPORT " + name + " " + transform.position + " -> " + pos + "\n" + StackTraceUtility.ExtractStackTrace());
            Controller.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            Controller.enabled = true;
            vel = Vector3.zero; vy = 0;
        }

        // ------------------------------------------------------------------ death
        public void Die(Soldier killer, bool headshot, Vector3 dir)
        {
            if (IsDead) return;
            if (shield) DropShield();
            if (dragging) StopDragging();
            LeaveCover();
            state = SoldierState.Dead; health = 0;
            deathIdx = Random.Range(0, 6);
            rig?.Die(deathIdx, dir);
            Controller.enabled = false;
            foreach (var w in weapons) if (w != null && w.model) { w.model.gameObject.SetActive(false); }
            if (Current != null && Current.model) DropWeaponProp(Current);
            if (team == Team.Enemies)
            {
                GameEvents.Raise(headshot ? "enemy_killed_head" : "enemy_killed");
                if (killer != null && killer.playerIndex >= 0) { GameEvents.Raise(killer.playerIndex == 0 ? "kill_ib" : "kill_tsel"); Aggro.Add(killer, 6f); }
                Mission.Current?.OnEnemyKilled(this, killer);
                Destroy(gameObject, 25f);
            }
            else GameEvents.Raise(playerIndex == 0 ? "ib_dead" : "tsel_dead");
        }

        void DropWeaponProp(Weapon w)
        {
            var go = Instantiate(w.model.gameObject, w.model.position, w.model.rotation);
            go.SetActive(true);
            var b = new Bounds(go.transform.position, Vector3.one * 0.1f);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            var bc = go.AddComponent<BoxCollider>(); bc.size = go.transform.InverseTransformVector(b.size); bc.center = go.transform.InverseTransformPoint(b.center);
            bc.size = new Vector3(Mathf.Abs(bc.size.x), Mathf.Abs(bc.size.y), Mathf.Abs(bc.size.z));
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 3f;
            rb.AddForce(transform.forward * 1.5f + Vector3.up, ForceMode.VelocityChange);
            Destroy(go, 15f);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        public void RefillAmmo()
        {
            foreach (var w in weapons) if (w != null) { w.ammo = w.st.mag; w.reserve = w.data.reserve; }
            if (team == Team.Players) grenades = Mathf.Max(grenades, 3);
        }

        public void ResetForCheckpoint(Vector3 pos, Quaternion rot)
        {
            if (dragging) StopDragging();
            LeaveCover();
            if (shield) DropShield();
            state = SoldierState.Normal; health = maxHealth; bleed = 0; draggedBy = null; reviving = null;
            crouched = false; lockMove = false; reloading = false; throwPending = false; meleePending = false;
            Controller.enabled = true;
            Teleport(pos, rot);
            rig?.ResetAll();
            if (weapons[0] != null) slot = 0;
            ShowWeapon();
            RefillAmmo();
        }
    }

    public static class Layers
    {
        public const int Character = 8, Shield = 9, NoNav = 10;
    }
}
