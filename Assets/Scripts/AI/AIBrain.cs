using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace IBOfTwo
{
    /// Path following on the runtime NavMesh with repath, separation and stuck recovery.
    public class Nav
    {
        readonly Soldier s;
        readonly NavMeshPath path = new NavMeshPath();
        Vector3[] corners = new Vector3[0];
        int idx;
        public Vector3 dest;
        public bool hasDest;
        float nextRepath, progressCheck;
        Vector3 lastPos;
        public float stuckTime;
        public bool pathValid;
        public string Info => $"path={(pathValid ? path.status.ToString() : "invalid")} corners={corners.Length} idx={idx} dest={dest} stuck={stuckTime:0.0}";

        public Nav(Soldier s) { this.s = s; }

        public void Clear() { hasDest = false; corners = new Vector3[0]; }

        public void SetDest(Vector3 d, bool force = false)
        {
            if (hasDest && !force && (d - dest).sqrMagnitude < 0.6f && Time.time < nextRepath) return;
            dest = d; hasDest = true;
            Repath();
        }

        void Repath()
        {
            nextRepath = Time.time + 0.7f + Random.value * 0.3f;
            Vector3 from = s.transform.position;
            if (NavMesh.SamplePosition(from, out var a, 2f, NavMesh.AllAreas)) from = a.position;
            Vector3 to = dest;
            if (NavMesh.SamplePosition(to, out var b, 3f, NavMesh.AllAreas)) to = b.position;
            bool any = NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) && path.status != NavMeshPathStatus.PathInvalid;
            pathValid = any && path.status == NavMeshPathStatus.PathComplete;
            corners = any && path.corners.Length > 0 ? path.corners : new[] { from, dest };
            idx = corners.Length > 1 ? 1 : 0;
        }

        public float Remaining
        {
            get
            {
                if (!hasDest) return 0;
                float d = 0; Vector3 p = s.transform.position;
                for (int i = idx; i < corners.Length; i++) { d += Vector3.Distance(Flat(p), Flat(corners[i])); p = corners[i]; }
                return d;
            }
        }

        public bool Arrived(float tol = 0.6f) => !hasDest || Vector3.Distance(Flat(s.transform.position), Flat(dest)) < tol;

        /// Desired world move direction (magnitude 0..1).
        public Vector3 Steer(float arriveTol = 0.5f)
        {
            if (!hasDest) return Vector3.zero;
            if (Time.time > nextRepath) Repath();
            Vector3 pos = s.transform.position;
            if (Arrived(arriveTol)) return Vector3.zero;
            while (idx < corners.Length - 1 && Vector3.Distance(Flat(pos), Flat(corners[idx])) < 0.45f) idx++;
            Vector3 target = idx < corners.Length ? corners[idx] : dest;
            Vector3 dir = Flat(target - pos);
            float dist = Flat(dest - pos).magnitude;
            dir = dir.normalized * Mathf.Clamp01(dist / 1.2f + 0.35f);
            // Separation from other soldiers.
            Vector3 sep = Vector3.zero;
            foreach (var o in Soldier.All)
            {
                if (o == s || o.IsDead) continue;
                Vector3 d = Flat(pos - o.transform.position);
                float m = d.magnitude;
                if (m < 1.1f && m > 0.01f) sep += d / m * (1.1f - m);
            }
            dir += sep * 0.9f;
            // Stuck detection
            if (Time.time > progressCheck)
            {
                float moved = Flat(pos - lastPos).magnitude;
                if (moved < 0.25f && dir.sqrMagnitude > 0.1f) stuckTime += 0.5f; else stuckTime = 0;
                lastPos = pos; progressCheck = Time.time + 0.5f;
                if (stuckTime >= 1.5f) { Repath(); dir += Quaternion.Euler(0, Random.value < 0.5f ? 90 : -90, 0) * dir.normalized * 0.8f; }
            }
            return Vector3.ClampMagnitude(dir, 1f);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }

    /// Shared AI helpers: perception, target choice, cover search and burst fire.
    public abstract class AIBrain : Brain
    {
        protected Nav nav;
        public string NavInfo => nav != null ? nav.Info : "-";
        protected Soldier target;
        protected float burstUntil, pauseUntil, nextThink, nextGrenade;
        protected Vector3 aimNoise;
        protected float reactionReady;
        public CoverPoint cover;
        protected float coverSince;
        protected readonly List<Soldier> visible = new List<Soldier>();

        protected virtual void Awake() { }

        protected void EnsureNav() { if (nav == null) nav = new Nav(soldier); }

        public static bool LineOfSight(Vector3 from, Soldier t)
        {
            Vector3 to = t.Center;
            int mask = ~((1 << Layers.Character) | (1 << 2));
            return !Physics.Linecast(from, to, mask, QueryTriggerInteraction.Ignore);
        }

        public static bool LOSPoint(Vector3 from, Vector3 to)
        {
            int mask = ~((1 << Layers.Character) | (1 << 2));
            return !Physics.Linecast(from, to, mask, QueryTriggerInteraction.Ignore);
        }

        protected IEnumerable<Soldier> Opponents()
        {
            foreach (var o in Soldier.All)
                if (o != null && o.team != soldier.team && !o.IsDead) yield return o;
        }

        /// Nearest cover point that protects from threat, within range of anchor.
        protected CoverPoint FindCover(Vector3 threat, Vector3 anchor, float maxFromAnchor, float minThreat, float maxThreat, bool flank, Vector3 flankRef)
        {
            CoverPoint best = null; float bestScore = float.MinValue;
            Vector3 me = soldier.transform.position;
            foreach (var cp in CoverPoint.All)
            {
                if (!cp.Free(soldier)) continue;
                float da = Vector3.Distance(cp.pos, anchor);
                if (da > maxFromAnchor) continue;
                float dt = Vector3.Distance(cp.pos, threat);
                if (dt < minThreat || dt > maxThreat) continue;
                if (!cp.Protects(threat)) continue;
                if (Mathf.Abs(cp.pos.y - me.y) > 3f) continue;
                float score = -Vector3.Distance(me, cp.pos) * 0.6f - da * 0.3f;
                if (flank)
                {
                    Vector3 a = (flankRef - threat).normalized, b = (cp.pos - threat).normalized;
                    score += (1f - Vector3.Dot(a, b)) * 14f;
                }
                // Avoid stacking next to others.
                foreach (var o in Soldier.All) if (o != soldier && !o.IsDead && Vector3.Distance(o.transform.position, cp.pos) < 1.6f) score -= 6f;
                if (cp.low) score += 1f;
                if (score > bestScore) { bestScore = score; best = cp; }
            }
            return best;
        }

        protected void Reserve(CoverPoint cp)
        {
            if (cover != null && cover != cp && cover.occupant == soldier) cover.occupant = null;
            cover = cp;
            if (cp != null) { cp.occupant = soldier; cp.reservedUntil = Time.time + 8f; coverSince = Time.time; }
        }

        protected void ReleaseCover()
        {
            if (cover != null && cover.occupant == soldier) cover.occupant = null;
            cover = null;
        }

        /// Moves toward the reserved cover and enters it on arrival.
        protected void GoToCover(ref SoldierInput inp, bool sprint = false)
        {
            if (cover == null) return;
            if (soldier.InCover && soldier.aiCover == cover) return;
            nav.SetDest(cover.pos);
            inp.move = nav.Steer(0.3f);
            inp.sprint = sprint && inp.move.sqrMagnitude > 0.3f;
            if (Vector3.Distance(Flat(soldier.transform.position), Flat(cover.pos)) < 0.9f) inp.takeCover = cover;
        }

        protected void AimAndFire(ref SoldierInput inp, Soldier t, float accuracy, bool allowFire)
        {
            if (t == null) return;
            Vector3 tp = t.Center + (t.IsDowned ? Vector3.zero : Vector3.up * 0.1f);
            aimNoise = Vector3.Lerp(aimNoise, Random.insideUnitSphere * (1.2f - accuracy), Time.deltaTime * 2f);
            inp.aimPoint = tp + aimNoise * Mathf.Clamp(Vector3.Distance(soldier.transform.position, tp) * 0.04f, 0.2f, 1.5f);
            inp.faceAim = true;
            if (!allowFire || Time.time < reactionReady) return;
            bool los = LineOfSight(soldier.EyePos, t);
            if (!los && !soldier.InCover) return;
            if (Time.time < burstUntil) { inp.fire = true; inp.firePressed = true; inp.aim = true; }
            else if (Time.time > pauseUntil)
            {
                bool sniper = soldier.Current.data.kind == WeaponKind.Sniper;
                burstUntil = Time.time + (sniper ? 0.1f : Random.Range(0.35f, 1.1f));
                pauseUntil = burstUntil + (sniper ? Random.Range(2.2f, 3.5f) : Random.Range(0.6f, 1.6f));
            }
            else if (soldier.InCover) inp.aim = Time.time > pauseUntil - 0.4f;
            if (soldier.InCover && !soldier.coverLow) inp.leanSide = cover != null && cover.edgeSide != 0 ? cover.edgeSide : 1f;
        }

        protected static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        protected virtual void OnDestroy() { ReleaseCover(); }
    }
}
