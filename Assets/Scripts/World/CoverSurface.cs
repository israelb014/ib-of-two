using System.Collections.Generic;
using UnityEngine;

namespace IBOfTwo
{
    /// Marks a box collider as cover. Generates AI cover points along its sides.
    [RequireComponent(typeof(BoxCollider))]
    public class CoverSurface : MonoBehaviour
    {
        public static readonly List<CoverSurface> All = new List<CoverSurface>();
        public bool low;          // top below ~1.3 m -> crouch cover
        public float top;         // world height of the top
        public BoxCollider box;
        public readonly List<CoverPoint> points = new List<CoverPoint>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); foreach (var p in points) CoverPoint.All.Remove(p); points.Clear(); }

        public void Init()
        {
            box = GetComponent<BoxCollider>();
            var b = box.bounds;
            top = b.max.y;
            low = top - GroundY(b) < 1.35f;
            BuildPoints();
        }

        static float GroundY(Bounds b)
        {
            if (Physics.Raycast(new Vector3(b.center.x, b.min.y + 0.2f, b.center.z) + Vector3.up * 0.01f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return b.min.y;
        }

        void BuildPoints()
        {
            foreach (var p in points) CoverPoint.All.Remove(p);
            points.Clear();
            var t = transform;
            Vector3 size = Vector3.Scale(box.size, t.lossyScale);
            Vector3 c = t.TransformPoint(box.center);
            // Four faces in local XZ.
            for (int f = 0; f < 4; f++)
            {
                Vector3 n = f == 0 ? t.forward : f == 1 ? -t.forward : f == 2 ? t.right : -t.right;
                Vector3 along = Vector3.Cross(Vector3.up, n).normalized;
                float half = (f < 2 ? size.z : size.x) * 0.5f;
                float span = (f < 2 ? size.x : size.z);
                if (span < 0.8f) continue;
                int count = Mathf.Max(1, Mathf.FloorToInt(span / 1.4f));
                for (int i = 0; i < count; i++)
                {
                    float u = count == 1 ? 0 : Mathf.Lerp(-span * 0.5f + 0.5f, span * 0.5f - 0.5f, i / (float)(count - 1));
                    Vector3 pos = c + n * (half + 0.45f) + along * u;
                    pos.y = c.y;
                    if (!Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.point.y > top - 0.3f) continue;
                    pos = hit.point;
                    if (Physics.CheckCapsule(pos + Vector3.up * 0.5f, pos + Vector3.up * 1.4f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    float edge = span * 0.5f - Mathf.Abs(u);
                    var cp = new CoverPoint { pos = pos, normal = n, low = low, surface = this, edgeSide = edge < 1.0f ? Mathf.Sign(u) : 0f };
                    points.Add(cp); CoverPoint.All.Add(cp);
                }
            }
        }

        /// Closest point on this cover's face to p, and the outward face normal.
        public bool FaceAt(Vector3 p, out Vector3 point, out Vector3 normal, out float edgeDist, out float edgeSign)
        {
            var t = transform;
            Vector3 lp = t.InverseTransformPoint(p) - box.center;
            Vector3 h = box.size * 0.5f;
            float dx = Mathf.Abs(lp.x) - h.x, dz = Mathf.Abs(lp.z) - h.z;
            Vector3 ln; float along, span;
            if (dx > dz) { ln = new Vector3(Mathf.Sign(lp.x), 0, 0); along = lp.z; span = h.z; }
            else { ln = new Vector3(0, 0, Mathf.Sign(lp.z)); along = lp.x; span = h.x; }
            Vector3 lclamp = new Vector3(Mathf.Clamp(lp.x, -h.x, h.x), lp.y, Mathf.Clamp(lp.z, -h.z, h.z));
            point = t.TransformPoint(lclamp + box.center);
            normal = t.TransformDirection(ln).normalized; normal.y = 0; normal.Normalize();
            float sx = t.lossyScale.x, sz = t.lossyScale.z;
            float scale = dx > dz ? sz : sx;
            edgeDist = (span - Mathf.Abs(along)) * scale;
            // edge sign in world terms relative to normal: +1 means toward Cross(up, normal)
            Vector3 alongDir = Vector3.Cross(Vector3.up, normal).normalized;
            Vector3 toward = t.TransformDirection(dx > dz ? new Vector3(0, 0, Mathf.Sign(along)) : new Vector3(Mathf.Sign(along), 0, 0));
            edgeSign = Mathf.Sign(Vector3.Dot(toward, alongDir));
            return true;
        }
    }

    public class CoverPoint
    {
        public static readonly List<CoverPoint> All = new List<CoverPoint>();
        public Vector3 pos, normal;
        public bool low;
        public float edgeSide;
        public CoverSurface surface;
        public Soldier occupant;
        public float reservedUntil;

        public bool Free(Soldier s) => (occupant == null || occupant == s || occupant.IsDead) && (Time.time > reservedUntil || occupant == s);

        /// Does this point protect someone crouching here from a threat at 'from'?
        public bool Protects(Vector3 from)
        {
            Vector3 d = from - pos; d.y = 0;
            if (Vector3.Dot(d.normalized, -normal) < 0.35f) return false; // threat must be on the other side of the cover
            return true;
        }
    }
}
