using UnityEngine;

namespace IBOfTwo
{
    /// A weapon instance carried by a soldier: model, ammo and hitscan firing.
    public class Weapon
    {
        public WeaponData data;
        public WeaponStats st;
        public WeaponState upgrades;
        public int ammo, reserve;
        public Transform model, muzzle, grip, handle;
        float nextShot;
        public float kick;
        static readonly RaycastHit[] hits = new RaycastHit[16];
        public static int HitMask = ~0;

        public Weapon(WeaponData d, WeaponState s)
        {
            data = d; upgrades = s;
            st = WeaponStats.From(d, s);
            ammo = st.mag; reserve = d.reserve;
        }

        public void CreateModel(Transform parent)
        {
            var go = Res.Spawn("Gen/Weapons/" + data.model, parent.position, parent.rotation, parent);
            if (go == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                go.transform.localScale = new Vector3(0.06f, 0.12f, data.TwoHanded ? 0.8f : 0.25f);
            }
            model = go.transform;
            muzzle = Find(model, "Muzzle"); grip = Find(model, "Grip"); handle = Find(model, "Handle");
            if (muzzle == null) { muzzle = new GameObject("Muzzle").transform; muzzle.SetParent(model, false); muzzle.localPosition = new Vector3(0, 0.05f, data.TwoHanded ? 0.6f : 0.18f); }
            if (handle == null) { handle = new GameObject("Handle").transform; handle.SetParent(model, false); }
            if (grip == null) { grip = new GameObject("Grip").transform; grip.SetParent(model, false); grip.localPosition = new Vector3(0, -0.02f, data.TwoHanded ? 0.3f : 0.02f); }
            ApplyLooks();
        }

        public void ApplyLooks()
        {
            if (model == null) return;
            // Attachments are child objects created by the editor step.
            SetActive("Silencer", st.silenced); SetActive("Scope", upgrades != null && upgrades.scope); SetActive("FrontShield", upgrades != null && upgrades.shield);
            if (st.gold)
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = GoldMat;
                    r.sharedMaterials = mats;
                }
        }

        static Material gold;
        public static Material GoldMat => gold != null ? gold : (gold = Res.Lit(new Color(1f, 0.78f, 0.3f), 0.85f, 1f));

        void SetActive(string n, bool on) { var t = Find(model, n); if (t) t.gameObject.SetActive(on); }

        static Transform Find(Transform root, string n)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        public float Interval => 60f / st.rpm;
        public bool Ready => Time.time >= nextShot;
        public bool Empty => ammo <= 0;
        public bool CanReload => ammo < st.mag && (reserve > 0 || data.slot == WeaponSlot.Secondary && data.kind == WeaponKind.Pistol);

        public void FinishReload(bool infinite)
        {
            int need = st.mag - ammo;
            if (infinite || data.kind == WeaponKind.Pistol) { ammo = st.mag; return; }
            int take = Mathf.Min(need, reserve);
            ammo += take; reserve -= take;
        }

        /// Fires toward target. Returns true when a shot was fired.
        public bool Fire(Soldier owner, Vector3 target, float spreadDeg, float damageMul, bool infiniteAmmo)
        {
            if (!Ready || (ammo <= 0 && !infiniteAmmo)) return false;
            nextShot = Time.time + Interval;
            if (!infiniteAmmo) ammo--;
            Vector3 origin = muzzle.position;
            Vector3 eye = owner.EyePos;
            // Start the ray from inside the body so a muzzle poking through a wall cannot shoot through it.
            Vector3 dir0 = (target - origin).normalized;
            for (int p = 0; p < data.pellets; p++)
            {
                Vector3 dir = Quaternion.AngleAxis(Random.Range(0f, 360f), dir0) * Quaternion.AngleAxis(Random.Range(0f, spreadDeg), Vector3.Cross(dir0, Vector3.up).normalized) * dir0;
                Vector3 start = Vector3.Lerp(eye, origin, 0.6f);
                ShootRay(owner, start, dir, st.range, st.damage * damageMul, out Vector3 end);
                if (p == 0 || p % 3 == 0) Fx.Tracer(origin, end, owner.team == Team.Players ? new Color(1f, 0.85f, 0.5f) : new Color(1f, 0.6f, 0.4f));
            }
            Fx.Muzzle(origin, dir0, st.silenced);
            Sfx.At(st.silenced ? "silenced" : data.sound, origin, st.silenced ? 0.5f : 1f, 0.06f, st.silenced ? 25f : 110f);
            kick = Mathf.Min(1f, kick + (data.kind == WeaponKind.Sniper || data.kind == WeaponKind.Shotgun ? 1f : 0.35f));
            if (owner.playerIndex >= 0) Aggro.Add(owner, st.aggro);
            GameEvents.Raise(owner.team == Team.Players ? "player_shot" : "enemy_shot");
            Noise.Make(owner, origin, st.silenced ? 8f : 45f);
            return true;
        }

        public static void ShootRay(Soldier owner, Vector3 start, Vector3 dir, float range, float damage, out Vector3 end)
        {
            int n = Physics.RaycastNonAlloc(start, dir, hits, range, HitMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, 0, n, HitComparer.I);
            end = start + dir * range;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                var s = h.collider.GetComponentInParent<Soldier>();
                if (s == owner) continue;
                end = h.point;
                var shield = h.collider.GetComponentInParent<ShieldItem>();
                if (shield != null && shield.Blocks(dir))
                {
                    Fx.Impact(h.point, h.normal, false, true);
                    if (Random.value < 0.35f) Sfx.At("shield_hit", h.point, 0.6f);
                    shield.Hit(damage);
                    return;
                }
                if (s != null)
                {
                    if (s.IsDead) continue;
                    if (s.team == owner.team && s.team == Team.Players) continue; // shoot past your partner
                    bool head = h.point.y > s.HeadHeight - 0.14f;
                    s.TakeDamage(damage * (head ? 2.2f : 1f), owner, h.point, dir, head, false);
                    Fx.Impact(h.point, -dir, !s.Armored(dir), s.Armored(dir));
                    return;
                }
                var ex = h.collider.GetComponentInParent<Explosive>();
                if (ex != null) ex.Hit(damage, owner);
                Fx.Impact(h.point, h.normal, false, h.collider.sharedMaterial != null && h.collider.sharedMaterial.name.Contains("metal"));
                if (Random.value < 0.25f) Sfx.At("impact", h.point, 0.5f, 0.1f, 30f);
                return;
            }
        }

        class HitComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitComparer I = new HitComparer();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }

    /// Gunfire noise that alerts nearby enemies (used for stealth in the harbor mission).
    public static class Noise
    {
        public static event System.Action<Soldier, Vector3, float> OnNoise;
        public static void Make(Soldier s, Vector3 p, float radius) => OnNoise?.Invoke(s, p, radius);
    }
}
