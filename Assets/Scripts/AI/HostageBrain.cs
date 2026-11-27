using UnityEngine;

namespace IBOfTwo
{
    /// Freed hostage: follows IB, crouches in fights.
    public class HostageBrain : Brain
    {
        Nav nav;
        public override void Think(ref SoldierInput inp)
        {
            if (nav == null) nav = new Nav(soldier);
            var lead = Soldier.Players[0];
            if (lead == null) return;
            Vector3 want = lead.transform.position - lead.transform.forward * 2.2f;
            if (Vector3.Distance(transform.position, want) > 1.5f) { nav.SetDest(want); inp.move = nav.Steer(1f); inp.sprint = Vector3.Distance(transform.position, want) > 6f; }
            bool danger = false;
            foreach (var s in Soldier.All) if (s.team == Team.Enemies && !s.IsDead && Vector3.Distance(s.transform.position, transform.position) < 25f) { danger = true; break; }
            if (danger != soldier.crouched) inp.crouch = true;
            inp.aimPoint = transform.position + transform.forward * 5f + Vector3.up * 1.5f;
            if (Vector3.Distance(transform.position, lead.transform.position) > 30f)
            {
                if (UnityEngine.AI.NavMesh.SamplePosition(lead.transform.position - lead.transform.forward * 2f, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
                    soldier.Teleport(hit.position, lead.transform.rotation);
            }
        }
    }

    /// Objective marker: a soft pulsing beam over a point.
    public class Marker : MonoBehaviour
    {
        Transform beam; Material mat;
        public static Marker Create(Transform parent, Vector3 pos)
        {
            var go = new GameObject("marker"); go.transform.SetParent(parent, true); go.transform.position = pos;
            var m = go.AddComponent<Marker>();
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(go.transform, false); b.transform.localScale = new Vector3(0.6f, 2.5f, 0.6f); b.transform.localPosition = Vector3.up * 2.5f;
            m.mat = Res.Unlit(new Color(1f, 0.75f, 0.2f, 0.25f), true);
            b.GetComponent<Renderer>().sharedMaterial = m.mat;
            b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m.beam = b.transform;
            return m;
        }
        void Update() { if (beam) beam.localScale = new Vector3(0.6f + Mathf.Sin(Time.time * 3f) * 0.08f, 2.5f, 0.6f + Mathf.Sin(Time.time * 3f) * 0.08f); }
    }
}
