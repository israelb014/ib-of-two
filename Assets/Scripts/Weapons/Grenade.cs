using UnityEngine;

namespace IBOfTwo
{
    public class Grenade : MonoBehaviour
    {
        public Soldier owner;
        public float fuse = 2.4f, radius = 6.5f, damage = 170f;
        Rigidbody rb;

        public static Grenade Throw(Soldier owner, Vector3 from, Vector3 target)
        {
            var go = Res.Spawn("Gen/Props/stick_grenade", from, Quaternion.identity);
            if (go == null) { go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.transform.position = from; go.transform.localScale = Vector3.one * 0.12f; go.GetComponent<Renderer>().sharedMaterial = Res.Lit(new Color(0.2f, 0.25f, 0.15f)); }
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            var sc = go.AddComponent<SphereCollider>(); sc.radius = 0.08f;
            var g = go.AddComponent<Grenade>(); g.owner = owner;
            if (owner.profile.kind == EnemyKind.Boss) { g.damage = 110f; g.radius = 5.5f; }
            g.rb = go.AddComponent<Rigidbody>(); g.rb.mass = 0.5f; g.rb.linearDamping = 0.2f; g.rb.angularDamping = 0.5f;
            g.rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            g.rb.linearVelocity = Ballistic(from, target, 38f);
            g.rb.angularVelocity = Random.insideUnitSphere * 8f;
            Physics.IgnoreCollision(sc, owner.Controller);
            GameEvents.Raise(owner.team == Team.Players ? "player_grenade" : "enemy_grenade");
            return g;
        }

        /// Launch velocity for a 38-degree arc that lands on target.
        public static Vector3 Ballistic(Vector3 from, Vector3 to, float angleDeg)
        {
            Vector3 d = to - from; float h = d.y; d.y = 0;
            float dist = Mathf.Max(1f, d.magnitude);
            float a = angleDeg * Mathf.Deg2Rad;
            float g = -Physics.gravity.y;
            float denom = 2 * Mathf.Cos(a) * Mathf.Cos(a) * (dist * Mathf.Tan(a) - h);
            float v = denom > 0.01f ? Mathf.Sqrt(g * dist * dist / denom) : 14f;
            v = Mathf.Min(v, 22f);
            return d.normalized * v * Mathf.Cos(a) + Vector3.up * v * Mathf.Sin(a);
        }

        void Update()
        {
            fuse -= Time.deltaTime;
            if (fuse <= 0) Explode();
        }

        void Explode()
        {
            Explosive.Blast(transform.position, radius, damage, owner);
            Destroy(gameObject);
        }
    }

    /// Explosive props (barrels, gas tanks) and the shared blast logic.
    public class Explosive : MonoBehaviour
    {
        public float health = 30f, radius = 7f, damage = 200f;
        bool done;

        public void Hit(float dmg, Soldier from)
        {
            if (done) return;
            health -= dmg;
            if (health <= 0) { done = true; Blast(transform.position + Vector3.up * 0.5f, radius, damage, from); Destroy(gameObject); }
        }

        public static void Blast(Vector3 p, float radius, float damage, Soldier from)
        {
            Fx.Explosion(p, radius);
            Sfx.At("explosion", p, 1f, 0.1f, 140f);
            Noise.Make(from, p, 60f);
            if (App.Cam != null) App.Cam.Shake(Mathf.Clamp01(1.2f - Vector3.Distance(App.Cam.transform.position, p) / 30f));
            foreach (var s in Soldier.All.ToArray())
            {
                if (s == null || s.IsDead) continue;
                float d = Vector3.Distance(s.Center, p);
                if (d > radius) continue;
                // Cover blocks blasts.
                if (Physics.Linecast(p + Vector3.up * 0.2f, s.Center, out var hit, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Soldier>() != s) continue;
                float f = 1f - d / radius;
                float dmg = damage * (0.25f + 0.75f * f * f);
                if (from != null && s.team == from.team && s.team == Team.Players) dmg *= 0.15f; // mild friendly blast on players
                s.TakeDamage(dmg, from, s.Center, (s.Center - p).normalized, false, true);
            }
            foreach (var ex in FindObjectsByType<Explosive>(FindObjectsSortMode.None))
                if (Vector3.Distance(ex.transform.position, p) < radius * 0.7f) ex.Hit(50f, from);
        }
    }

    /// A carriable shield (car door / steel shield). Blocks bullets from the front of the carrier.
    public class ShieldItem : MonoBehaviour
    {
        public Soldier carrier;
        public float durability = 2500f;
        Interactable pickup;
        public static readonly System.Collections.Generic.List<ShieldItem> All = new System.Collections.Generic.List<ShieldItem>();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init()
        {
            pickup = gameObject.AddComponent<Interactable>();
            pickup.prompt = "הרם מגן";
            pickup.radius = 1.8f;
            pickup.canUse = s => carrier == null && !s.IsDowned && s.state == SoldierState.Normal;
            pickup.onUse = s => s.PickShield(this);
        }

        public bool Blocks(Vector3 shotDir)
        {
            if (carrier == null) return true;
            return Vector3.Dot(-shotDir, carrier.transform.forward) > 0.25f;
        }

        public void Hit(float dmg)
        {
            durability -= dmg;
            if (durability <= 0 && carrier != null) { carrier.DropShield(); Destroy(gameObject, 0.1f); }
        }

        public void SetCarrier(Soldier s)
        {
            carrier = s;
            if (pickup) pickup.enabled = s == null;
            var rb = GetComponent<Rigidbody>();
            if (s != null)
            {
                if (rb) Destroy(rb);
                foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, s.Controller);
            }
            else
            {
                transform.SetParent(null);
                var p = transform.position; p.y = s == null && Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y + 0.6f : p.y;
                transform.position = p;
                transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            }
        }
    }
}
