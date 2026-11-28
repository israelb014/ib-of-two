using System;
using System.Collections.Generic;
using UnityEngine;

namespace IBOfTwo
{
    /// One step of a mission script.
    public abstract class Beat
    {
        public string objective = "";
        public bool checkpoint;
        public Vector3 cp1, cp2; public float cpYaw;

        public Beat CP(Vector3 a, Vector3 b, float yaw) { checkpoint = true; cp1 = a; cp2 = b; cpYaw = yaw; return this; }
        public virtual void Start(Mission m) { }
        public abstract bool Tick(Mission m);
        public virtual void End(Mission m) { }
        public virtual void Skip(Mission m) { }
        public virtual Vector3? Guide(Mission m) => null;
        public virtual void OnKill(Mission m, Soldier e) { }

        protected static Soldier IB => Soldier.Players[0];
        protected static Soldier Tsel => Soldier.Players[1];
        protected static PartnerBrain Bot(Soldier s) => s != null ? s.brain as PartnerBrain : null;
        protected static float FlatDist(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    }

    public class GoTo : Beat
    {
        public Vector3 pos; public float radius;
        public GoTo(Vector3 p, float r, string obj) { pos = p; radius = r; objective = obj; }
        public override Vector3? Guide(Mission m) => pos;
        public override bool Tick(Mission m) => IB != null && IB.IsUp && FlatDist(IB.transform.position, pos) < radius && Mathf.Abs(IB.transform.position.y - pos.y) < 4f;
    }

    public class Act : Beat
    {
        readonly Action<Mission> a; readonly bool persistent;
        public Act(Action<Mission> a, bool persistent = true) { this.a = a; this.persistent = persistent; }
        public override bool Tick(Mission m) { a(m); return true; }
        public override void Skip(Mission m) { if (persistent) a(m); }
    }

    public class Wait : Beat
    {
        readonly float t; float until;
        public Wait(float t) { this.t = t; }
        public override void Start(Mission m) { until = Time.time + t; }
        public override bool Tick(Mission m) => Time.time >= until;
    }

    /// Subtitled lines (speaker, text) with pacing; gameplay continues.
    public class Talk : Beat
    {
        readonly (string who, string text)[] lines; int i; float next;
        public Talk(params (string, string)[] l) { lines = l; }
        public override void Start(Mission m) { i = 0; next = 0; }
        public override bool Tick(Mission m)
        {
            if (Time.time < next) return false;
            if (i >= lines.Length) return true;
            Subtitles.Say(lines[i].who, lines[i].text);
            next = Time.time + (App.Headless ? 0.1f : Mathf.Clamp(lines[i].text.Length * 0.06f, 2f, 5f));
            i++;
            return false;
        }
    }

    /// Tutorial step: shows a prompt until a condition is met.
    public class Teach : Beat
    {
        readonly string prompt, action; readonly Func<bool> done; readonly Vector3? guide; readonly Action<PartnerBrain> bot;
        public Teach(string objective, string prompt, string action, Func<bool> done, Vector3? guide = null, Action<PartnerBrain> bot = null)
        { this.objective = objective; this.prompt = prompt; this.action = action; this.done = done; this.guide = guide; this.bot = bot; }
        public override void Start(Mission m) { Hud.Prompt(prompt, action); }
        public override bool Tick(Mission m)
        {
            if (App.AutoPlay && bot != null) bot(Bot(IB));
            return done();
        }
        public override void End(Mission m) { Hud.Prompt(null, null); if (Bot(IB) != null && App.AutoPlay) Bot(IB).task = null; }
        public override Vector3? Guide(Mission m) => guide;
    }

    public class Spawn
    {
        public EnemyKind kind; public Vector3 pos; public float yaw; public int variant = -1; public bool hold; public EnemyBrain.Mode mode = EnemyBrain.Mode.Combat;
        public Vector3[] patrol;
        public Spawn(EnemyKind k, Vector3 p, float y = 180, bool hold = false) { kind = k; pos = p; yaw = y; this.hold = hold; }
    }

    public class Wave
    {
        public List<Spawn> spawns = new List<Spawn>();
        public int whenAliveAtMost = 0;   // start when this many (or fewer) enemies of the fight remain
        public float delay;
        public Wave(int whenAliveAtMost, params Spawn[] s) { this.whenAliveAtMost = whenAliveAtMost; spawns.AddRange(s); }
    }

    /// An encounter: waves of enemies, done when all are dead.
    public class Fight : Beat
    {
        public readonly List<Wave> waves = new List<Wave>();
        public Vector3 advance;          // where the autopilot pushes toward
        readonly List<Soldier> alive = new List<Soldier>();
        int next; float waveTimer;
        public bool music = true;
        public System.Action<Soldier> onSpawn;
        public Fight(string obj, Vector3 advance, params Wave[] w) { objective = obj; this.advance = advance; waves.AddRange(w); }

        public override void Start(Mission m)
        {
            next = 0; alive.Clear(); waveTimer = 0;
            if (music) Sfx.Music(m.music);
        }

        public override bool Tick(Mission m)
        {
            alive.RemoveAll(s => s == null || s.IsDead);
            // Safety net: enemies stuck somewhere unreachable and unseen are quietly removed.
            for (int i = alive.Count - 1; i >= 0; i--)
                if (alive[i].brain is EnemyBrain eb && eb.unreachableSince > 0 && Time.time - eb.unreachableSince > 40f)
                { GameEvents.Raise("enemy_culled"); UnityEngine.Object.Destroy(alive[i].gameObject); alive.RemoveAt(i); }
            if (next < waves.Count && alive.Count <= waves[next].whenAliveAtMost)
            {
                waveTimer += Time.deltaTime;
                if (waveTimer >= waves[next].delay)
                {
                    foreach (var sp in waves[next].spawns)
                    {
                        var e = m.Enemy(sp.kind, sp.pos, sp.yaw, sp.mode, sp.variant, sp.hold);
                        if (sp.patrol != null) (e.brain as EnemyBrain).patrol = sp.patrol;
                        alive.Add(e);
                        onSpawn?.Invoke(e);
                    }
                    next++; waveTimer = 0;
                }
            }
            if (next >= waves.Count && alive.Count == 0)
            {
                GameEvents.Raise("wave_clear");
                if (music) Sfx.Music(m.calmMusic, 4f);
                return true;
            }
            return false;
        }

        public override Vector3? Guide(Mission m)
        {
            // Push toward the nearest living enemy, otherwise the advance point.
            Soldier best = null; float bd = float.MaxValue;
            var me = IB != null ? IB.transform.position : advance;
            foreach (var s in alive) if (s != null && !s.IsDead) { float d = Vector3.Distance(me, s.transform.position); if (d < bd) { bd = d; best = s; } }
            if (best == null) return advance;
            if (Mathf.Abs(best.transform.position.y - me.y) > 2.5f) return best.transform.position; // other floor: path there via stairs
            return Vector3.Distance(me, advance) > 25f && Mathf.Abs(advance.y - me.y) < 2.5f ? Vector3.Lerp(me, advance, 0.6f) : best.transform.position;
        }

        public override void End(Mission m) { }
        public int Alive => alive.Count;
    }

    /// Step jump: one boosts the other onto a ledge, who then drops a rope.
    public class StepJump : Beat
    {
        readonly Vector3 boost, top, rope; readonly float yaw;
        int phase; float timer;
        Interactable spot, ropeSpot; GameObject ropeObj;
        public StepJump(Vector3 boostPos, Vector3 topPos, Vector3 ropePos, float faceYaw, string obj = "קפיצת מדרגה: עלו למעלה בעזרת השותף")
        { boost = boostPos; top = topPos; rope = ropePos; yaw = faceYaw; objective = obj; }

        public override void Start(Mission m)
        {
            phase = 0;
            spot = MakeSpot(m, boost, "קפיצת מדרגה", s => s == IB && FlatDist(Tsel.transform.position, boost) < 3.5f && Tsel.IsUp, s => phase = 1);
            Bot(Tsel)?.Let(t => t.task = new BotTask { pos = boost + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.6f, tol = 0.6f, noFire = false, faceDir = true, face = Quaternion.Euler(0, yaw + 180, 0) * Vector3.forward });
            if (App.AutoPlay) Bot(IB)?.Let(t => t.task = new BotTask { pos = boost, tol = 0.9f });
            Hud.Prompt("עמדו ליד הקיר: השותף ירים אותך", "Interact");
        }

        Interactable MakeSpot(Mission m, Vector3 p, string prompt, Func<Soldier, bool> can, Action<Soldier> use)
        {
            var go = new GameObject("spot"); go.transform.SetParent(m.dyn, false); go.transform.position = p;
            var it = go.AddComponent<Interactable>(); it.prompt = prompt; it.radius = 1.8f; it.canUse = can; it.onUse = use;
            Marker.Create(go.transform, p);
            return it;
        }

        public override bool Tick(Mission m)
        {
            switch (phase)
            {
                case 0:
                    if (App.AutoPlay && Bot(IB)?.task != null && Bot(IB).task.arrived && FlatDist(Tsel.transform.position, boost) < 3.5f && spot.CanUse(IB)) spot.onUse(IB);
                    return false;
                case 1:
                    // Boost animation: Tsel boosts, IB climbs.
                    Hud.Prompt(null, null);
                    UnityEngine.Object.Destroy(spot.gameObject);
                    Tsel.Teleport(boost + Quaternion.Euler(0, yaw, 0) * Vector3.back * 0.5f, Quaternion.Euler(0, yaw, 0));
                    IB.Teleport(boost + Quaternion.Euler(0, yaw, 0) * Vector3.back * 1.2f, Quaternion.Euler(0, yaw, 0));
                    Tsel.SetScripted(true, 0);
                    IB.SetScripted(true, 1); IB.scriptedNoGravity = true;
                    timer = 0; phase = 2; GameEvents.Raise("stepjump");
                    Subtitles.Say("צל", "על הידיים שלי. שלוש, שתיים... עכשיו!");
                    return false;
                case 2:
                    timer += Time.deltaTime;
                    {
                        float t = Mathf.Clamp01(timer / 1.6f);
                        Vector3 start = boost + Quaternion.Euler(0, yaw, 0) * Vector3.back * 0.6f;
                        Vector3 p = Vector3.Lerp(start, top, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.6f;
                        IB.Teleport(p, Quaternion.Euler(0, yaw, 0));
                        if (t >= 1f)
                        {
                            IB.SetScripted(false); Tsel.SetScripted(false);
                            phase = 3;
                            ropeSpot = MakeSpot(m, rope, "הורד חבל", s => s == IB, s => phase = 4);
                            Hud.Prompt("הורד חבל לשותף", "Interact");
                            Bot(Tsel)?.Let(b => b.task = new BotTask { pos = boost, tol = 1.2f });
                            if (App.AutoPlay) Bot(IB)?.Let(b => b.task = new BotTask { pos = rope, tol = 0.9f });
                        }
                    }
                    return false;
                case 3:
                    if (App.AutoPlay && Bot(IB)?.task != null && Bot(IB).task.arrived) ropeSpot.onUse(IB);
                    return false;
                case 4:
                    Hud.Prompt(null, null);
                    UnityEngine.Object.Destroy(ropeSpot.gameObject);
                    ropeObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    UnityEngine.Object.Destroy(ropeObj.GetComponent<Collider>());
                    ropeObj.transform.SetParent(m.dyn, false);
                    float h = rope.y - boost.y;
                    Vector3 hang = Hang();
                    ropeObj.transform.position = new Vector3(hang.x, boost.y + h * 0.5f, hang.z);
                    ropeObj.transform.localScale = new Vector3(0.05f, h * 0.5f, 0.05f);
                    ropeObj.GetComponent<Renderer>().sharedMaterial = Kit.M("rope");
                    IB.SetScripted(true, 2);
                    Tsel.SetScripted(true, 3); Tsel.scriptedNoGravity = true;
                    timer = 0; phase = 5; GameEvents.Raise("rope");
                    return false;
                case 5:
                    timer += Time.deltaTime;
                    {
                        float t = Mathf.Clamp01(timer / 2.2f);
                        Vector3 bottom = Hang() + Quaternion.Euler(0, yaw, 0) * Vector3.back * 0.45f; bottom.y = boost.y;
                        Vector3 p = Vector3.Lerp(bottom, rope + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.8f, t);
                        Tsel.Teleport(p, Quaternion.Euler(0, yaw, 0));
                        if (t >= 1f) { IB.SetScripted(false); Tsel.SetScripted(false); Bot(Tsel)?.Let(b => b.task = null); if (App.AutoPlay) Bot(IB)?.Let(b => b.task = null); phase = 6; }
                    }
                    return false;
            }
            return true;
        }

        /// Point on the wall face below the rope spot (the wall is ~1.3 m in front of the boost spot).
        Vector3 Hang()
        {
            Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Vector3 face = boost + fwd * 1.25f;
            Vector3 p = new Vector3(rope.x, boost.y, rope.z);
            return p - fwd * Vector3.Dot(p - face, fwd);
        }

        public override void End(Mission m)
        {
            Hud.Prompt(null, null);
            if (IB != null && IB.state == SoldierState.Scripted) IB.SetScripted(false);
            if (Tsel != null && Tsel.state == SoldierState.Scripted) Tsel.SetScripted(false);
            Bot(Tsel)?.Let(b => b.task = null);
        }
        public override Vector3? Guide(Mission m) => phase < 3 ? boost : rope;
    }

    /// Scripted back-to-back: both locked in the middle, slow motion, 360° fire against waves.
    public class BackToBack : Beat
    {
        readonly Vector3 center; readonly float yaw; readonly Fight fight;
        float slowUntil; bool started;
        public BackToBack(Vector3 c, float yaw, params Wave[] waves)
        {
            center = c; this.yaw = yaw; objective = "גב אל גב! חסלו את כולם";
            fight = new Fight(objective, c, waves) { music = false, onSpawn = e => { if (e.brain is EnemyBrain eb) eb.rush = true; } };
        }

        public override void Start(Mission m)
        {
            started = true;
            IB.ResetForCheckpoint(center + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.45f, Quaternion.Euler(0, yaw, 0));
            Tsel.ResetForCheckpoint(center - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.45f, Quaternion.Euler(0, yaw + 180, 0));
            IB.lockMove = Tsel.lockMove = true;
            IB.damageTakenMul = Tsel.damageTakenMul = 0.35f;
            IB.minHealth = Tsel.minHealth = 5f;
            foreach (var w in IB.weapons) if (w != null) w.ammo = w.st.mag;
            if (App.Cam) { App.Cam.backToBack = true; App.Cam.SnapBehind(IB); }
            slowUntil = Time.unscaledTime + 9f;
            App.SetSlowMo(0.55f);
            fight.Start(m);
            Sfx.Music("combat_4", 0.5f);
            Subtitles.Say("צל", Callouts.B2B[UnityEngine.Random.Range(0, Callouts.B2B.Length)]);
            Bot(Tsel)?.Let(b => b.task = null);
            GameEvents.Raise("b2b_start");
        }

        public override bool Tick(Mission m)
        {
            if (Time.unscaledTime > slowUntil && App.SlowMo < 1f) App.SetSlowMo(1f);
            // Endless ammo during the event.
            foreach (var p in Soldier.Players) if (p != null && p.Current != null) { p.Current.ammo = Mathf.Max(p.Current.ammo, 1); }
            if (App.AutoPlay) Bot(IB)?.Let(b => b.task = null);
            return fight.Tick(m);
        }

        public override void End(Mission m)
        {
            if (!started) return;
            started = false;
            if (IB) { IB.lockMove = false; IB.damageTakenMul = 1f; IB.minHealth = 0; }
            if (Tsel) { Tsel.lockMove = false; Tsel.damageTakenMul = 1f; Tsel.minHealth = 0; }
            if (App.Cam) App.Cam.backToBack = false;
            App.SetSlowMo(1f);
            Sfx.Music(m.calmMusic, 3f);
            GameEvents.Raise("b2b_done");
        }
        public override Vector3? Guide(Mission m) => center;
    }

    /// Co-op snipe: both take sniper rifles; the player marks a target for the partner, then both fire together.
    public class CoopSnipe : Beat
    {
        readonly Vector3 spotIB, spotTsel; readonly float yaw; readonly Spawn[] targets;
        readonly List<Soldier> alive = new List<Soldier>();
        Soldier marked; int phase; Interactable startSpot; float lastShotCheck; bool alarm;
        public CoopSnipe(Vector3 a, Vector3 b, float yaw, params Spawn[] t) { spotIB = a; spotTsel = b; this.yaw = yaw; targets = t; objective = "צליפה משותפת: סמנו מטרה לשותף וירו יחד"; }

        public override void Start(Mission m)
        {
            phase = 0; alive.Clear(); marked = null; alarm = false;
            foreach (var t in targets)
            {
                var e = m.Enemy(t.kind, t.pos, t.yaw, EnemyBrain.Mode.Patrol, t.variant, true);
                (e.brain as EnemyBrain).patrol = t.patrol;
                alive.Add(e);
            }
            var go = new GameObject("snipe"); go.transform.SetParent(m.dyn, false); go.transform.position = spotIB;
            startSpot = go.AddComponent<Interactable>(); startSpot.prompt = "עמדת צליפה"; startSpot.radius = 2f; startSpot.canUse = s => s == IB; startSpot.onUse = s => Begin();
            Marker.Create(go.transform, spotIB);
            Bot(Tsel)?.Let(b => b.task = new BotTask { pos = spotTsel, tol = 0.8f, noFire = true, faceDir = true, face = Quaternion.Euler(0, yaw, 0) * Vector3.forward, crouch = true });
            if (App.AutoPlay) Bot(IB)?.Let(b => b.task = new BotTask { pos = spotIB, tol = 1f, noFire = true });
            Hud.Prompt("גשו לעמדת הצליפה", "Interact");
        }

        void Begin()
        {
            if (phase != 0) return;
            phase = 1;
            UnityEngine.Object.Destroy(startSpot.gameObject);
            IB.SetSlot(2); Tsel.SetSlot(2);
            IB.crouched = true;
            if (App.Cam) { App.Cam.scope = true; App.Cam.scopeZoom = 4.5f; }
            Hud.Prompt("כוונו לאויב וסמנו אותו לשותף, ואז כוונו לאחר וירו", "Mark");
            GameEvents.Raise("snipe_start");
        }

        public override bool Tick(Mission m)
        {
            alive.RemoveAll(s => s == null || s.IsDead);
            if (phase == 0)
            {
                if (App.AutoPlay && Bot(IB)?.task != null && Bot(IB).task.arrived) Begin();
                if (alive.Exists(s => (s.brain as EnemyBrain).mode == EnemyBrain.Mode.Combat))
                {
                    alarm = true; phase = 1;
                    foreach (var s in alive) if (s.brain is EnemyBrain eb) { eb.holdPosition = false; eb.Alert(IB.transform.position); }
                    Bot(Tsel)?.Let(b => b.task = null); if (App.AutoPlay) Bot(IB)?.Let(b => b.task = null);
                }
                return alive.Count == 0;
            }
            if (alive.Count == 0) return true;
            // Alarm: someone noticed -> normal firefight.
            if (!alarm && alive.Exists(s => (s.brain as EnemyBrain).mode == EnemyBrain.Mode.Combat))
            {
                alarm = true; Hud.Toast("הוזעקה תגבורת!"); Subtitles.Say("צל", "גילו אותנו! לפתוח באש!");
                foreach (var s in alive) if (s.brain is EnemyBrain eb) { eb.holdPosition = false; eb.Alert(IB.transform.position); }
                Bot(Tsel)?.Let(b => b.task = null);
                if (App.Cam) App.Cam.scope = false;
            }
            if (alarm) { if (App.AutoPlay) Bot(IB)?.Let(b => b.task = null); return false; }

            var pb = IB.brain as PlayerBrain;
            Soldier aimed = App.Cam != null ? App.Cam.AimSoldier : null;
            if (App.AutoPlay)
            {
                // Bot: mark the first target, aim at a second, fire.
                if (marked == null || marked.IsDead) marked = alive[0];
                var other = alive.Count > 1 ? alive[1] : alive[0];
                var bt = Bot(IB).task ?? (Bot(IB).task = new BotTask { pos = spotIB, tol = 1f, noFire = true });
                bt.aimAt = other;
                if (Time.time > lastShotCheck) { lastShotCheck = Time.time + 2.5f; bt.fireNow = true; }
            }
            else if (GameInput.F.markPressed && aimed != null && alive.Contains(aimed)) { marked = aimed; Hud.Toast("מטרה סומנה לצל"); GameEvents.Raise("snipe_mark"); }
            if (marked != null && !marked.IsDead) Bot(Tsel)?.Let(b => { if (b.task != null) b.task.aimAt = marked; });
            // Sync: when IB fires, Tsel fires at the mark at the same moment.
            if (IB.LastShotTime > Time.time - Time.deltaTime * 1.5f && marked != null && !marked.IsDead)
            {
                Bot(Tsel)?.Let(b => { if (b.task != null) b.task.fireNow = true; });
                GameEvents.Raise("snipe_sync");
            }
            return false;
        }

        public override void End(Mission m)
        {
            Hud.Prompt(null, null);
            if (App.Cam) App.Cam.scope = false;
            if (IB) IB.SetSlot(0); if (Tsel) Tsel.SetSlot(0);
            Bot(Tsel)?.Let(b => b.task = null);
            if (App.AutoPlay) Bot(IB)?.Let(b => b.task = null);
        }
        public override Vector3? Guide(Mission m)
        {
            if (!alarm || alive.Count == 0) return spotIB;
            Soldier b = null; float bd = 1e9f;
            foreach (var s in alive) if (s != null) { float d = Vector3.Distance(s.transform.position, IB.transform.position); if (d < bd) { bd = d; b = s; } }
            return b != null ? b.transform.position : spotIB;
        }
    }

    /// Shield escort: someone carries a shield along a path while the other shoots from behind.
    public class ShieldPush : Beat
    {
        readonly Vector3 shieldPos, end; readonly Fight fight; readonly bool partnerCarries;
        ShieldItem shield;
        public ShieldPush(Vector3 shieldAt, Vector3 endAt, bool partnerCarries, params Wave[] waves)
        {
            shieldPos = shieldAt; end = endAt; this.partnerCarries = partnerCarries;
            objective = partnerCarries ? "השותף נושא מגן: התקדמו מאחוריו וירו" : "הרם את המגן והתקדם. השותף יורה מאחוריך";
            fight = new Fight(objective, endAt, waves);
        }

        public override void Start(Mission m)
        {
            var go = Res.Spawn("Gen/Props/rollershutter_door", shieldPos, Quaternion.identity, m.dyn);
            if (go == null) { go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.transform.SetParent(m.dyn, false); go.transform.position = shieldPos + Vector3.up * 0.6f; }
            foreach (var c in go.GetComponentsInChildren<Collider>()) UnityEngine.Object.Destroy(c);
            go.transform.localScale = Vector3.one;
            // Normalize to a ~1.0 x 1.4 m slab.
            var holder = new GameObject("Shield"); holder.transform.SetParent(m.dyn, false); holder.transform.position = shieldPos + Vector3.up * 0.7f;
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube); slab.transform.SetParent(holder.transform, false);
            slab.transform.localScale = new Vector3(1.0f, 1.45f, 0.06f);
            slab.GetComponent<Renderer>().sharedMaterial = Kit.M("metal_plate");
            UnityEngine.Object.Destroy(go);
            var window = GameObject.CreatePrimitive(PrimitiveType.Cube); window.transform.SetParent(holder.transform, false);
            window.transform.localScale = new Vector3(0.5f, 0.12f, 0.07f); window.transform.localPosition = new Vector3(0, 0.45f, 0);
            window.GetComponent<Renderer>().sharedMaterial = Kit.M("darkglass");
            UnityEngine.Object.Destroy(window.GetComponent<Collider>());
            slab.layer = Layers.Shield;
            shield = holder.AddComponent<ShieldItem>(); shield.Init();
            Marker.Create(holder.transform, holder.transform.position);
            fight.Start(m);
            if (partnerCarries) Tsel.PickShield(shield);
            else Bot(Tsel)?.Let(b => b.task = null);
            if (App.AutoPlay && !partnerCarries) Bot(IB)?.Let(b => b.task = new BotTask { pos = shieldPos, tol = 1.2f, interact = true });
            Hud.Prompt(partnerCarries ? "הישארו מאחורי המגן" : "הרם את המגן", partnerCarries ? null : "Interact");
            GameEvents.Raise("shield_start");
        }

        public override bool Tick(Mission m)
        {
            bool done = fight.Tick(m);
            var carrier = shield != null ? shield.carrier : null;
            if (partnerCarries && shield != null)
            {
                if (carrier == null && Tsel.IsUp && Tsel.shield == null) Tsel.PickShield(shield);
                // Tsel advances only while IB stays close behind.
                bool ibClose = FlatDist(IB.transform.position, Tsel.transform.position) < 5f;
                Bot(Tsel)?.Let(b => b.task = new BotTask { pos = ibClose ? end : Tsel.transform.position, tol = 1.5f, noFire = false });
                if (App.AutoPlay) Bot(IB)?.Let(b => b.task = new BotTask { followBehind = true, behind = Tsel });
            }
            else if (carrier == IB)
            {
                Hud.Prompt(null, null);
                Bot(Tsel)?.Let(b => b.task = new BotTask { followBehind = true, behind = IB });
                if (App.AutoPlay) Bot(IB)?.Let(b => b.task = new BotTask { pos = end, tol = 1.5f });
            }
            if (App.AutoPlay && !partnerCarries && carrier == null && Bot(IB)?.task != null && Bot(IB).task.arrived && FlatDist(IB.transform.position, shield.transform.position) < 2f) IB.PickShield(shield);
            bool reached = carrier != null && FlatDist(carrier.transform.position, end) < 3f;
            return reached && (done || fight.Alive <= 2) || done && carrier == null;
        }

        public override void End(Mission m)
        {
            Hud.Prompt(null, null);
            if (IB && IB.shield) IB.DropShield();
            if (Tsel && Tsel.shield) Tsel.DropShield();
            Bot(Tsel)?.Let(b => b.task = null);
            if (App.AutoPlay) Bot(IB)?.Let(b => b.task = null);
        }
        public override Vector3? Guide(Mission m) => end;
    }

    /// Free a hostage who then follows the team to the extraction point.
    public class Rescue : Beat
    {
        readonly Vector3 hostagePos, extract; Soldier hostage; bool freed; Interactable it;
        readonly Fight escort;
        public Rescue(Vector3 h, Vector3 ex, params Wave[] waves) { hostagePos = h; extract = ex; objective = "שחררו את בן הערובה"; escort = waves.Length > 0 ? new Fight("לוו את בן הערובה", ex, waves) : null; }

        public override void Start(Mission m)
        {
            freed = false;
            var p = new Profile { model = "Enemy_Suit", name = "בן הערובה", health = 100, run = 4.2f, primary = "pistol9", tint = new Color(0.85f, 0.82f, 0.75f) };
            hostage = Soldier.Spawn(p, Team.Players, hostagePos, Quaternion.identity);
            hostage.transform.SetParent(m.dyn, true);
            hostage.invulnerable = true; hostage.ignoredByEnemies = true;
            foreach (var w in hostage.weapons) if (w != null && w.model) w.model.gameObject.SetActive(false);
            hostage.SetScripted(true, 21);
            it = hostage.gameObject.AddComponent<Interactable>();
            it.prompt = "שחרר"; it.radius = 1.8f; it.canUse = s => !freed && s.playerIndex >= 0; it.onUse = s => Free();
            if (App.AutoPlay) Bot(IB)?.Let(b => b.task = new BotTask { pos = hostagePos, tol = 1.2f, interact = true });
        }

        void Free()
        {
            freed = true; it.enabled = false;
            hostage.SetScripted(false);
            var hb = hostage.gameObject.AddComponent<HostageBrain>(); hb.soldier = hostage; hostage.brain = hb;
            objective = "לווּ את בן הערובה לנקודת החילוץ"; Hud.Objective(objective);
            Subtitles.Say("בן הערובה", "תודה לאל! תוציאו אותי מפה!");
            if (App.AutoPlay) Bot(IB)?.Let(b => b.task = null);
            GameEvents.Raise("hostage_freed");
            escort?.Start(Mission.Current);
        }

        public override bool Tick(Mission m)
        {
            if (!freed) return false;
            bool fightDone = escort == null || escort.Tick(m);
            return fightDone && FlatDist(hostage.transform.position, extract) < 6f && FlatDist(IB.transform.position, extract) < 7f;
        }

        public override Vector3? Guide(Mission m) => !freed ? hostagePos : escort != null && escort.Alive > 0 ? escort.Guide(m) : extract;
        public override void End(Mission m) { if (hostage) hostage.SetScripted(true, 4); }
    }

    /// Boss fight: heavy armored boss plus support waves; boss health bar on the HUD.
    public class BossFight : Beat
    {
        readonly Vector3 bossPos; readonly float yaw; readonly Fight adds; Soldier boss;
        float nextAdds; int phase;
        public BossFight(Vector3 p, float yaw, params Wave[] support) { bossPos = p; this.yaw = yaw; objective = "חסלו את הקולונל (פגעו בו מהצד ומאחור)"; adds = new Fight(objective, p, support) { music = false }; }

        public override void Start(Mission m)
        {
            boss = m.Enemy(EnemyKind.Boss, bossPos, yaw);
            Hud.Boss(boss);
            adds.Start(m);
            Sfx.Music("boss", 1f);
            Subtitles.Say("הקולונל", "חשבתם שתגיעו עד לפה? אתם תמותו כאן, שכירי חרב!");
            phase = 0;
        }

        public override bool Tick(Mission m)
        {
            adds.Tick(m);
            if (boss == null || boss.IsDead) { Hud.Boss(null); return adds.Alive == 0; }
            float h = boss.Health01;
            if (phase == 0 && h < 0.66f) { phase = 1; Subtitles.Say("הקולונל", "זה הכול? תגבורת, אליי!"); SpawnAdds(m, 2); }
            if (phase == 1 && h < 0.33f) { phase = 2; Subtitles.Say("צל", "הוא כמעט גמור! תמשוך אותו, אני מאגף!"); SpawnAdds(m, 2); boss.damageTakenMul = 1.25f; }
            return false;
        }

        void SpawnAdds(Mission m, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 p = bossPos + Quaternion.Euler(0, i * (360f / n), 0) * Vector3.forward * 14f;
                if (UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) m.Enemy(i % 2 == 0 ? EnemyKind.Rifleman : EnemyKind.Rusher, hit.position, yaw);
            }
        }

        public override Vector3? Guide(Mission m) => boss != null ? boss.transform.position : bossPos;
        public override void End(Mission m) { Hud.Boss(null); }
    }

    /// Overkill teaching / forcing beat: fills both meters and waits for activation.
    public class OverkillLesson : Beat
    {
        public OverkillLesson() { objective = "הפעילו אוברקיל!"; }
        public override void Start(Mission m) { Aggro.overkill[0] = Aggro.overkill[1] = 100f; Hud.Prompt("שני המדדים מלאים - הפעל אוברקיל", "Overkill"); }
        public override bool Tick(Mission m)
        {
            if (App.AutoPlay && Aggro.OverkillReady) Aggro.ActivateOverkill();
            if (!Aggro.OverkillActive && Aggro.overkill[0] < 100f && !Aggro.OverkillReady) Aggro.overkill[0] = Aggro.overkill[1] = 100f;
            return Aggro.OverkillActive;
        }
        public override void End(Mission m) => Hud.Prompt(null, null);
    }

    public static class Ext
    {
        public static void Let<T>(this T o, Action<T> a) where T : class { if (o != null) a(o); }
    }
}
