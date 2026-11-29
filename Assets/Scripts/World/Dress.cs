using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IBOfTwo
{
    /// Visual dressing on top of the gameplay boxes: real-looking cover (sandbags, shipping containers, capped walls,
    /// framed crates), building detail (window frames, shutters, plinths, cornices, parapets), decals and clutter.
    /// Everything here is visual only: no colliders, so cover, physics and the NavMesh are unchanged.
    public static class Dress
    {
        // ------------------------------------------------------------------ mesh builder
        public class MB
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int>[] tri;
            public float uvScale = 0.5f;
            public MB(int subs = 1) { tri = new List<int>[subs]; for (int i = 0; i < subs; i++) tri[i] = new List<int>(); }

            Vector2 UV(Vector3 p, Vector3 nrm)
            {
                Vector3 a = new Vector3(Mathf.Abs(nrm.x), Mathf.Abs(nrm.y), Mathf.Abs(nrm.z));
                if (a.y >= a.x && a.y >= a.z) return new Vector2(p.x, p.z) * uvScale;
                if (a.x >= a.z) return new Vector2(p.z, p.y) * uvScale;
                return new Vector2(p.x, p.y) * uvScale;
            }

            /// Quad a-b-c-d (counter-clockwise seen from the front).
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int sub = 0)
            {
                var nrm = Vector3.Cross(b - a, d - a).normalized;
                int i = v.Count;
                foreach (var p in new[] { a, b, c, d }) { v.Add(p); n.Add(nrm); uv.Add(UV(p, nrm)); }
                tri[sub].Add(i); tri[sub].Add(i + 3); tri[sub].Add(i + 1);
                tri[sub].Add(i + 1); tri[sub].Add(i + 3); tri[sub].Add(i + 2);
            }

            /// Axis-aligned box (in builder space) given center and size, optional yaw about its center.
            public void Box(Vector3 c, Vector3 s, int sub = 0, Quaternion? rot = null, bool bottom = false)
            {
                var r = rot ?? Quaternion.identity;
                Vector3 h = s * 0.5f;
                Vector3 P(float x, float y, float z) => c + r * new Vector3(x * h.x, y * h.y, z * h.z);
                Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), sub);     // +z
                Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), sub); // -z
                Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), sub);     // +x
                Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), sub); // -x
                Quad(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), sub);     // +y
                if (bottom) Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), sub);
            }

            public void Add(Mesh m, Matrix4x4 mtx, int sub = 0)
            {
                int i0 = v.Count;
                var mv = m.vertices; var mn = m.normals; var mu = m.uv;
                for (int i = 0; i < mv.Length; i++) { v.Add(mtx.MultiplyPoint3x4(mv[i])); n.Add(mtx.MultiplyVector(mn[i]).normalized); uv.Add(mu.Length > 0 ? mu[i] : Vector2.zero); }
                foreach (var t in m.triangles) tri[sub].Add(i0 + t);
            }

            public bool Empty => v.Count == 0;

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
                m.subMeshCount = tri.Length;
                for (int i = 0; i < tri.Length; i++) m.SetTriangles(tri[i], i);
                m.RecalculateTangents(); m.RecalculateBounds();
                return m;
            }
        }

        /// Creates a visual-only child with the builder's mesh, in the parent's local space.
        public static GameObject Emit(MB mb, Transform parent, string name, params Material[] mats)
        {
            if (mb.Empty) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            go.isStatic = true;
            Kit.statics.Add(go);
            return go;
        }

        static void HideBox(GameObject box) { var r = box.GetComponent<MeshRenderer>(); if (r) r.enabled = false; }

        // ------------------------------------------------------------------ sandbags
        static Mesh bag;
        static Mesh Bag()
        {
            if (bag != null) return bag;
            int nu = Fx.Low ? 6 : 10, nv = Fx.Low ? 4 : 6;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    float u = i / (float)nu * Mathf.PI * 2f, w = Mathf.Lerp(-Mathf.PI / 2, Mathf.PI / 2, j / (float)nv);
                    float cw = Mathf.Cos(w), sw = Mathf.Sin(w), cu = Mathf.Cos(u), su = Mathf.Sin(u);
                    float S(float x, float e) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), e);
                    var p = new Vector3(S(cw, 0.55f) * S(cu, 0.3f) * 0.5f, S(sw, 0.8f) * 0.5f, S(cw, 0.55f) * S(su, 0.45f) * 0.5f);
                    p.y *= 1f - 0.25f * Mathf.Abs(p.x) * 2f; // ends pinch flatter
                    v.Add(p); uv.Add(new Vector2(i / (float)nu * 2f, j / (float)nv));
                }
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
                {
                    int a = j * (nu + 1) + i;
                    t.Add(a); t.Add(a + nu + 1); t.Add(a + 1);
                    t.Add(a + 1); t.Add(a + nu + 1); t.Add(a + nu + 2);
                }
            bag = new Mesh { name = "bag" }; bag.SetVertices(v); bag.SetUVs(0, uv); bag.SetTriangles(t, 0); bag.RecalculateNormals();
            return bag;
        }

        static Material bagMat;
        public static void Sandbags(GameObject box, Vector3 size)
        {
            HideBox(box);
            if (bagMat == null) { bagMat = new Material(Kit.M("hessian_230")); bagMat.SetColor("_BaseColor", new Color(0.78f, 0.7f, 0.55f)); bagMat.SetFloat("_Smoothness", 0.05f); }
            var mb = new MB();
            var rng = new System.Random((int)(box.transform.position.x * 73 + box.transform.position.z * 191));
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float bh = 0.17f; int rows = Mathf.Max(2, Mathf.RoundToInt(size.y / bh)); bh = size.y / rows;
            int deep = size.z > 0.55f && !Fx.Low ? 2 : 1;
            for (int r = 0; r < rows; r++)
            {
                float inset = r == rows - 1 ? 0.12f : 0f;
                float len = size.x - inset * 2f;
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.56f)); float step = len / n;
                float off = (r % 2 == 1) ? step * 0.5f : 0f;
                for (int d = 0; d < deep; d++)
                    for (int i = 0; i < n + (r % 2 == 1 ? 1 : 0); i++)
                    {
                        float x = -len * 0.5f + step * 0.5f + i * step - off;
                        float bl = step * 1.08f;
                        if (r % 2 == 1 && (i == 0 || i == n)) { float x0 = Mathf.Max(x - bl / 2, -len / 2), x1 = Mathf.Min(x + bl / 2, len / 2); x = (x0 + x1) / 2; bl = (x1 - x0) * 1.05f; if (bl < 0.15f) continue; }
                        float z = deep == 1 ? 0 : (d == 0 ? -0.5f : 0.5f) * (size.z * 0.5f);
                        var p = new Vector3(x, -size.y * 0.5f + bh * (r + 0.5f) + R(-0.01f, 0.01f), z + R(-0.02f, 0.02f));
                        var q = Quaternion.Euler(R(-3, 3), R(-5, 5), R(-4, 4));
                        var s = new Vector3(bl, bh * 1.35f, size.z / deep * 1.08f);
                        mb.Add(Bag(), Matrix4x4.TRS(p, q, s));
                    }
            }
            Emit(mb, box.transform, "bags", bagMat);
        }

        // ------------------------------------------------------------------ shipping container
        static readonly Dictionary<string, Material> containerMats = new Dictionary<string, Material>();
        static Material ContainerMat(string key)
        {
            if (containerMats.TryGetValue(key, out var m) && m) return m;
            m = new Material(Kit.M(key == "green" ? "green_metal_rust" : key == "blue" ? "painted_metal_shutter" : key == "grey" ? "metal_plate" : "rusty_painted_metal"));
            if (key == "blue") m.SetColor("_BaseColor", new Color(0.45f, 0.6f, 0.85f));
            if (key == "orange") m.SetColor("_BaseColor", new Color(1.25f, 0.85f, 0.55f));
            if (key == "grey") m.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.78f));
            m.SetFloat("_Metallic", 0.35f); m.SetFloat("_Smoothness", 0.35f);
            containerMats[key] = m; return m;
        }

        public static void Container(GameObject box, Vector3 size, string mat)
        {
            HideBox(box);
            var pos = box.transform.position;
            int h = Mathf.Abs((int)(pos.x * 31 + pos.z * 17 + pos.y * 7));
            string key = mat == "green_metal_rust" ? "green" : mat == "corrugated_iron_02" ? (h % 2 == 0 ? "grey" : "blue") : new[] { "red", "blue", "orange", "red" }[h % 4];
            float L = size.x, H = size.y, W = size.z;
            var mb = new MB(2) { uvScale = 0.35f };
            float y0 = -H / 2, y1 = H / 2, x0 = -L / 2, x1 = L / 2, z0 = -W / 2, z1 = W / 2;
            float post = 0.16f, rail = 0.16f, dep = 0.045f;
            // Corrugated long walls (both sides).
            foreach (int side in new[] { 1, -1 })
            {
                float zf = side * W / 2;
                float period = 0.28f; int n = Mathf.FloorToInt((L - 2 * post) / period);
                float start = -n * period / 2;
                for (int i = 0; i < n; i++)
                {
                    float a = start + i * period;
                    float[] xs = { a, a + 0.09f, a + 0.13f, a + 0.23f, a + period };
                    float[] ds = { 0, 0, dep, dep, 0 };
                    for (int k = 0; k < 4; k++)
                    {
                        float xa = xs[k], xb = xs[k + 1];
                        float za = zf - side * ds[k], zb = zf - side * ds[k + 1];
                        Vector3 A = new Vector3(xa, y0 + rail, za), B = new Vector3(xb, y0 + rail, zb), C = new Vector3(xb, y1 - rail, zb), D = new Vector3(xa, y1 - rail, za);
                        if (side > 0) mb.Quad(A, B, C, D, 0); else mb.Quad(B, A, D, C, 0);
                    }
                }
            }
            // Back end corrugated (along z), door end flat with bars.
            {
                float period = 0.28f; int n = Mathf.FloorToInt((W - 2 * post) / period); float start = -n * period / 2;
                for (int i = 0; i < n; i++)
                {
                    float a = start + i * period;
                    float[] zs = { a, a + 0.09f, a + 0.13f, a + 0.23f, a + period }; float[] ds = { 0, 0, dep, dep, 0 };
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 A = new Vector3(x0 + ds[k], y0 + rail, zs[k]), B = new Vector3(x0 + ds[k + 1], y0 + rail, zs[k + 1]);
                        Vector3 C = new Vector3(x0 + ds[k + 1], y1 - rail, zs[k + 1]), D = new Vector3(x0 + ds[k], y1 - rail, zs[k]);
                        mb.Quad(B, A, D, C, 0);
                    }
                }
                mb.Box(new Vector3(x1 - 0.03f, 0, 0), new Vector3(0.05f, H - 2 * rail, W - 2 * post), 0);
                for (int b = 0; b < 4; b++)
                {
                    float z = Mathf.Lerp(z0 + 0.35f, z1 - 0.35f, b / 3f);
                    mb.Box(new Vector3(x1 + 0.02f, 0, z), new Vector3(0.035f, H - 0.2f, 0.035f), 1);
                    mb.Box(new Vector3(x1 + 0.03f, y0 + 0.9f + (b % 2) * 0.08f, z + 0.06f), new Vector3(0.03f, 0.05f, 0.14f), 1);
                }
                mb.Box(new Vector3(x1 + 0.01f, 0, 0), new Vector3(0.02f, H - 2 * rail, 0.03f), 1); // door seam
            }
            // Roof and floor.
            mb.Box(new Vector3(0, y1 - 0.03f, 0), new Vector3(L - 0.02f, 0.06f, W - 0.02f), 0);
            // Frame: posts and rails with corner castings.
            foreach (float x in new[] { x0 + post / 2, x1 - post / 2 })
                foreach (float z in new[] { z0 + post / 2, z1 - post / 2 })
                {
                    mb.Box(new Vector3(x, 0, z), new Vector3(post, H, post), 0, null, true);
                    mb.Box(new Vector3(x, y1 - 0.09f, z), new Vector3(post + 0.02f, 0.18f, post + 0.02f), 1);
                    mb.Box(new Vector3(x, y0 + 0.09f, z), new Vector3(post + 0.02f, 0.18f, post + 0.02f), 1);
                }
            foreach (float y in new[] { y0 + rail / 2, y1 - rail / 2 })
            {
                mb.Box(new Vector3(0, y, z1 - 0.06f), new Vector3(L, rail, 0.12f), 0, null, true);
                mb.Box(new Vector3(0, y, z0 + 0.06f), new Vector3(L, rail, 0.12f), 0, null, true);
                mb.Box(new Vector3(x0 + 0.06f, y, 0), new Vector3(0.12f, rail, W), 0, null, true);
                mb.Box(new Vector3(x1 - 0.06f, y, 0), new Vector3(0.12f, rail, W), 0, null, true);
            }
            Emit(mb, box.transform, "container", ContainerMat(key), Kit.M("metal_plate"));
        }

        // ------------------------------------------------------------------ generic pieces
        /// Frame beams along the 12 edges (wooden crates, partitions, cabinets).
        public static void Edges(GameObject box, Vector3 size, string mat, float th = 0.07f)
        {
            var mb = new MB();
            Vector3 h = size * 0.5f;
            foreach (float a in new[] { -1f, 1f })
                foreach (float b in new[] { -1f, 1f })
                {
                    mb.Box(new Vector3(0, a * (h.y - th / 2), b * (h.z - th / 2 + 0.012f)), new Vector3(size.x + 0.02f, th, th));
                    mb.Box(new Vector3(a * (h.x - th / 2 + 0.012f), 0, b * (h.z - th / 2 + 0.012f)), new Vector3(th, size.y + 0.02f, th));
                    mb.Box(new Vector3(a * (h.x - th / 2 + 0.012f), b * (h.y - th / 2), 0), new Vector3(th, th, size.z + 0.02f));
                }
            if (size.x > 1.6f) // middle braces
                foreach (float b in new[] { -1f, 1f }) mb.Box(new Vector3(0, 0, b * (h.z + 0.01f)), new Vector3(th, size.y, 0.03f));
            Emit(mb, box.transform, "edges", Kit.M(mat));
        }

        /// Coping on top of a wall plus a base plinth.
        public static void Cap(GameObject box, Vector3 size, string trim, float capH = 0.09f, float over = 0.05f, bool plinth = true)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, size.y / 2 + capH / 2 - 0.01f, 0), new Vector3(size.x + over * 2, capH, size.z + over * 2));
            if (plinth && size.y > 0.8f) mb.Box(new Vector3(0, -size.y / 2 + 0.14f, 0), new Vector3(size.x + 0.04f, 0.28f, size.z + 0.04f));
            Emit(mb, box.transform, "cap", Kit.M(trim));
        }

        /// A Poly Haven prop as a visual (colliders removed), fitted into 'fit' (local size), sitting on the box bottom.
        public static GameObject VisualProp(string id, Transform parent, Vector3 localBottom, float yaw, Vector3 fit, bool uniform)
        {
            var go = Res.Spawn("Gen/Props/" + id, Vector3.zero, Quaternion.identity);
            if (go == null) return null;
            var bc = go.GetComponent<BoxCollider>();
            Vector3 s = bc ? bc.size : Vector3.one; Vector3 c = bc ? bc.center : Vector3.zero;
            foreach (var col in go.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            bool swap = Mathf.Abs(Mathf.Repeat(yaw, 180f) - 90f) < 45f;
            Vector3 f = swap ? new Vector3(fit.z, fit.y, fit.x) : fit;
            Vector3 k = new Vector3(f.x / Mathf.Max(0.01f, s.x), f.y / Mathf.Max(0.01f, s.y), f.z / Mathf.Max(0.01f, s.z));
            if (uniform) k = Vector3.one * Mathf.Min(k.x, k.y, k.z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = k;
            // Bottom of the prop's bounds at localBottom.
            Vector3 cs = Vector3.Scale(c, go.transform.localScale), ss = Vector3.Scale(s, go.transform.localScale);
            go.transform.localPosition = localBottom - go.transform.localRotation * new Vector3(cs.x, cs.y - ss.y / 2, cs.z);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.gameObject.isStatic = true; Kit.statics.Add(r.gameObject); }
            return go;
        }

        /// Dresses a named gameplay box (keeps its collider / cover). Returns true when the box itself was hidden.
        public static void ByName(GameObject box, string name, Vector3 size, string mat)
        {
            switch (name)
            {
                case "sandbags": Sandbags(box, size); break;
                case "container": Container(box, size, mat); break;
                case "lowwall": Cap(box, size, Trim(mat)); break;
                case "berm": case "gatewall": case "bunkerFront": case "planter": Cap(box, size, Trim(mat), 0.12f, 0.06f); break;
                case "stall": case "crate": case "table": Edges(box, size, "wood_planks_dirt", 0.08f); break;
                case "desk":
                    if (!Fx.Low && VisualProp("metal_office_desk", box.transform, new Vector3(0, -size.y / 2, 0), 0, size, false) != null) HideBox(box);
                    break;
                case "cabinet":
                    if (!Fx.Low && VisualProp("drawer_cabinet", box.transform, new Vector3(0, -size.y / 2, 0), 0, size, false) != null) HideBox(box);
                    break;
                case "partition": case "rail": Edges(box, size, "metal_plate", 0.05f); break;
                case "counter": case "reception":
                    { var mb = new MB(); mb.Box(new Vector3(0, size.y / 2 + 0.03f, 0.04f), new Vector3(size.x + 0.1f, 0.06f, size.z + 0.12f)); mb.Box(new Vector3(0, -size.y / 2 + 0.06f, 0), new Vector3(size.x - 0.06f, 0.12f, size.z + 0.02f)); Emit(mb, box.transform, "top", Kit.M("brushed_concrete")); }
                    break;
                case "rock":
                    if (!Fx.Low && VisualProp(size.x > 2 ? "namaqualand_boulder_02" : "boulder_01", box.transform, new Vector3(0, -size.y / 2, 0), box.transform.position.x * 37 % 360, size * 1.08f, false) != null) HideBox(box);
                    break;
                case "hvac": case "hvac2":
                    if (VisualProp("exterior_aircon_unit", box.transform, new Vector3(0, -size.y / 2, 0), 0, size, false) != null) HideBox(box);
                    break;
                case "rack": Rack(box, size); break;
                case "pillar": Column(box, size, Trim(mat)); break;
                case "gatehouse": case "tower": case "tower2": case "platform": case "plateau": case "plateau2": case "bridge": case "radarBase": case "mezzanine":
                    Block(box, size, mat, name == "gatehouse" || name == "tower" || name == "tower2" || name == "bridge", name == "tower" || name == "tower2" || name == "bridge"); break;
                case "fountain":
                    { var mb = new MB(); mb.Box(new Vector3(0, size.y / 2 - 0.05f, 0), new Vector3(size.x - 0.5f, 0.05f, size.z - 0.5f)); Emit(mb, box.transform, "water", Kit.M("water")); Cap(box, size, "brushed_concrete", 0.12f, 0.08f, false); }
                    break;
                case "bound": Bound(box, size, mat); break;
                case "slab": { var mb = new MB(); mb.uvScale = 1f / 1.2f; mb.Box(new Vector3(0, -size.y / 2 - 0.012f, 0), new Vector3(size.x - 0.02f, 0.02f, size.z - 0.02f), 0, null, true); mb.uvScale = 1f / 1.2f; Emit(mb, box.transform, "ceiling", Kit.M("acoustic_ceiling")); } break;
                case "pole": break;
            }
        }

        /// Column with a stepped base and capital.
        static void Column(GameObject box, Vector3 size, string trim)
        {
            var mb = new MB(); float y0 = -size.y / 2, y1 = size.y / 2;
            mb.Box(new Vector3(0, y0 + 0.06f, 0), new Vector3(size.x + 0.26f, 0.12f, size.z + 0.26f), 0, null, true);
            mb.Box(new Vector3(0, y0 + 0.2f, 0), new Vector3(size.x + 0.14f, 0.16f, size.z + 0.14f));
            mb.Box(new Vector3(0, y1 - 0.24f, 0), new Vector3(size.x + 0.12f, 0.14f, size.z + 0.12f));
            mb.Box(new Vector3(0, y1 - 0.08f, 0), new Vector3(size.x + 0.28f, 0.16f, size.z + 0.28f), 0, null, true);
            Emit(mb, box.transform, "column", Kit.M(trim));
        }

        /// Big solid blocks read as architecture: cornice, base, pilasters, optional decorative windows and a roof railing.
        static void Block(GameObject box, Vector3 size, string mat, bool windows, bool rail)
        {
            string trim = Trim(mat);
            Cap(box, size, trim, 0.16f, 0.08f);
            var tmb = new MB(); var gmb = new MB(); var rmb = new MB();
            float y0 = -size.y / 2, y1 = size.y / 2;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2; float len = alongX ? size.x : size.z; float half = (alongX ? size.z : size.x) / 2f;
                float sgn = side % 2 == 0 ? 1 : -1;
                Vector3 P(float u, float y, float off) => alongX ? new Vector3(u, y, sgn * (half + off)) : new Vector3(sgn * (half + off), y, u);
                Vector3 S(float w, float h, float d) => alongX ? new Vector3(w, h, d) : new Vector3(d, h, w);
                int pil = Mathf.Max(1, Mathf.RoundToInt(len / 4f));
                for (int i = 0; i <= pil; i++) tmb.Box(P(-len / 2 + i * len / pil, 0, 0.04f), S(0.32f, size.y, 0.1f));
                if (windows && size.y >= 3f)
                    for (int i = 0; i < pil; i++)
                    {
                        float u = -len / 2 + (i + 0.5f) * len / pil, wy = y0 + Mathf.Min(1.4f, size.y * 0.35f) + 0.5f;
                        gmb.Box(P(u, wy, 0.02f), S(1.0f, 1.0f, 0.04f));
                        tmb.Box(P(u, wy + 0.55f, 0.05f), S(1.16f, 0.08f, 0.08f)); tmb.Box(P(u, wy - 0.55f, 0.06f), S(1.24f, 0.07f, 0.14f));
                        tmb.Box(P(u - 0.54f, wy, 0.05f), S(0.08f, 1.1f, 0.08f)); tmb.Box(P(u + 0.54f, wy, 0.05f), S(0.08f, 1.1f, 0.08f));
                    }
                if (rail)
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f));
                    for (int i = 0; i <= n; i++) rmb.Box(P(-len / 2 + i * len / n, y1 + 0.55f, -0.06f), S(0.05f, 1.0f, 0.05f));
                    rmb.Box(P(0, y1 + 1.03f, -0.06f), S(len, 0.05f, 0.06f)); rmb.Box(P(0, y1 + 0.6f, -0.06f), S(len, 0.04f, 0.04f));
                }
            }
            Emit(tmb, box.transform, "pilasters", Kit.M(trim));
            Emit(gmb, box.transform, "blindwin", Kit.M("glassfacade"));
            Emit(rmb, box.transform, "rail", Kit.M("metal_plate"));
        }

        // ------------------------------------------------------------------ signs
        static HebText conv;
        /// Converts Hebrew for a world-space TextMeshPro (same RTL fixes as the UI).
        public static string Rtl(string s)
        {
            if (conv == null)
            {
                var go = new GameObject("rtl-conv") { hideFlags = HideFlags.HideAndDontSave };
                Object.DontDestroyOnLoad(go);
                conv = go.AddComponent<HebText>(); conv.PreserveNumbers = true; conv.FixTags = true; conv.Farsi = false;
            }
            conv.text = s; return conv.text;
        }

        static readonly Dictionary<Color, Material> boardMats = new Dictionary<Color, Material>();
        /// A painted shop/door sign on a wall (wall space: z outward).
        public static void Sign(Transform holder, Vector3 local, float width, string text, System.Random rng)
        {
            if (App.Headless || string.IsNullOrEmpty(text)) return;
            Color[] boards = { new Color(0.16f, 0.32f, 0.5f), new Color(0.55f, 0.12f, 0.08f), new Color(0.12f, 0.34f, 0.18f), new Color(0.85f, 0.75f, 0.45f), new Color(0.15f, 0.15f, 0.15f) };
            var bc = boards[rng.Next(boards.Length)];
            if (!boardMats.TryGetValue(bc, out var bm) || bm == null) { bm = new Material(Kit.M("metal_plate")); bm.SetColor("_BaseColor", bc * 1.6f); bm.SetFloat("_Metallic", 0.1f); boardMats[bc] = bm; }
            var mb = new MB(); mb.Box(local, new Vector3(width, 0.46f, 0.05f));
            Emit(mb, holder, "sign", bm);
            var tgo = new GameObject("signtext");
            tgo.transform.SetParent(holder, false);
            tgo.transform.localPosition = local + new Vector3(0, 0, 0.03f);
            tgo.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var tmp = tgo.AddComponent<TMPro.TextMeshPro>();
            tmp.font = Ui.Font(true); tmp.isRightToLeftText = true; tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 0.5f; tmp.fontSizeMax = 3.2f;
            tmp.rectTransform.sizeDelta = new Vector2(width - 0.14f, 0.38f);
            tmp.color = bc.grayscale > 0.5f ? new Color(0.12f, 0.1f, 0.08f) : new Color(0.95f, 0.92f, 0.85f);
            tmp.text = Rtl(text);
        }

        public static string Trim(string wall)
        {
            if (wall.Contains("plaster") || wall.Contains("beige") || wall.Contains("sandstone") || wall.Contains("clay") || wall.Contains("mud")) return "white_plaster_rough_01";
            if (wall.Contains("metal") || wall.Contains("corrugated") || wall.Contains("grate") || wall.Contains("container")) return "metal_plate";
            if (wall.Contains("brick")) return "brushed_concrete";
            return "brushed_concrete";
        }

        static Material ledMat, ledMat2;
        static void Rack(GameObject box, Vector3 size)
        {
            if (ledMat == null)
            {
                ledMat = new Material(Kit.M("lamp")); ledMat.SetColor("_BaseColor", new Color(0.2f, 1f, 0.4f)); ledMat.SetColor("_EmissionColor", new Color(0.2f, 1.6f, 0.5f));
                ledMat2 = new Material(Kit.M("lamp")); ledMat2.SetColor("_BaseColor", new Color(0.3f, 0.6f, 1f)); ledMat2.SetColor("_EmissionColor", new Color(0.3f, 0.8f, 2f));
            }
            var frame = new MB(); var leds = new MB(2);
            var rng = new System.Random((int)(box.transform.position.x * 13 + box.transform.position.z * 7));
            int units = Mathf.Max(1, Mathf.RoundToInt(size.z / 0.65f)); float uw = size.z / units;
            for (int u = 0; u < units; u++)
            {
                float z = -size.z / 2 + uw * (u + 0.5f);
                foreach (int side in new[] { 1, -1 })
                {
                    frame.Box(new Vector3(side * (size.x / 2 + 0.005f), 0, z - uw / 2 + 0.02f), new Vector3(0.02f, size.y, 0.04f));
                    for (int k = 0; k < 7; k++)
                    {
                        if (rng.NextDouble() < 0.35) continue;
                        float y = -size.y / 2 + 0.3f + k * 0.26f;
                        leds.Box(new Vector3(side * (size.x / 2 + 0.01f), y, z + (float)(rng.NextDouble() - 0.5) * uw * 0.6f), new Vector3(0.01f, 0.02f, 0.05f), rng.NextDouble() < 0.6 ? 0 : 1);
                    }
                }
            }
            Emit(frame, box.transform, "rackframe", Kit.M("gunblack"));
            Emit(leds, box.transform, "leds", ledMat, ledMat2);
        }

        /// Boundary walls: pilasters, coping and clutter so they read as real perimeter walls.
        static void Bound(GameObject box, Vector3 size, string mat)
        {
            var mb = new MB();
            bool alongX = size.x > size.z; float len = alongX ? size.x : size.z;
            if (mat.Contains("rock"))
            {
                // Natural boundary: a line of boulders hides the blocking wall.
                HideBox(box);
                if (Fx.Low) { box.GetComponent<MeshRenderer>().enabled = true; return; }
                int k = Mathf.Max(1, Mathf.RoundToInt(len / 5.5f));
                for (int i = 0; i < k; i++)
                {
                    float t = -len / 2 + (i + 0.5f) * len / k;
                    Vector3 lp = alongX ? new Vector3(t, -size.y / 2 - 0.4f, 0) : new Vector3(0, -size.y / 2 - 0.4f, t);
                    float yaw = (i * 73) % 360;
                    float hgt = 2.6f + (i * 37 % 10) * 0.25f;
                    VisualProp(i % 3 == 0 ? "namaqualand_boulder_02" : i % 3 == 1 ? "boulder_01" : "namaqualand_boulder_05", box.transform, lp, yaw, new Vector3(len / k * 1.6f, hgt, len / k * 1.4f), false);
                }
                return;
            }
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 6f));
            for (int i = 0; i <= n; i++)
            {
                float t = -len / 2 + i * len / n;
                Vector3 c = alongX ? new Vector3(t, 0, 0) : new Vector3(0, 0, t);
                mb.Box(c + Vector3.up * 0.1f, alongX ? new Vector3(0.7f, size.y + 0.2f, size.z + 0.5f) : new Vector3(size.x + 0.5f, size.y + 0.2f, 0.7f));
            }
            mb.Box(new Vector3(0, size.y / 2 + 0.05f, 0), alongX ? new Vector3(size.x, 0.12f, size.z + 0.3f) : new Vector3(size.x + 0.3f, 0.12f, size.z));
            Emit(mb, box.transform, "pilasters", Kit.M(Trim(mat)));
        }

        // ------------------------------------------------------------------ building facades
        /// Window frame, sill and optional shutters for a window opening on a wall (wall-local space: x along, z out).
        public static void Window(MB trim, MB wood, float x, float sill, float ww, float wh, float t, bool shutters)
        {
            float f = 0.07f, zo = t / 2;
            // frame (both faces)
            foreach (int s in new[] { 1, -1 })
            {
                float z = s * (zo + 0.015f);
                trim.Box(new Vector3(x, sill + wh + f / 2, z), new Vector3(ww + f * 2, f, 0.05f));
                trim.Box(new Vector3(x - ww / 2 - f / 2, sill + wh / 2, z), new Vector3(f, wh, 0.05f));
                trim.Box(new Vector3(x + ww / 2 + f / 2, sill + wh / 2, z), new Vector3(f, wh, 0.05f));
            }
            trim.Box(new Vector3(x, sill - 0.03f, 0), new Vector3(ww + 0.24f, 0.07f, t + 0.16f));
            if (shutters)
                foreach (int s in new[] { -1, 1 })
                    wood.Box(new Vector3(x + s * (ww / 2 + f + ww * 0.25f + 0.02f), sill + wh / 2, zo + 0.035f), new Vector3(ww * 0.5f, wh + 0.04f, 0.035f));
        }

        // ------------------------------------------------------------------ decals
        static readonly Dictionary<string, Material> decalMats = new Dictionary<string, Material>();
        static Material DecalMat(string id)
        {
            if (decalMats.TryGetValue(id, out var m) && m) return m;
            m = Res.Load<Material>("Gen/Decals/" + id);
            decalMats[id] = m; return m;
        }

        public static bool DecalsOn => !Fx.Low && !App.Headless;

        /// Projects a decal: 'pos' center, 'forward' = projection direction, size (w, h, depth).
        public static void Decal(string id, Vector3 pos, Vector3 forward, Vector3 size, float rollDeg = 0f, float opacity = 1f)
        {
            if (!DecalsOn) return;
            var m = DecalMat(id); if (m == null) return;
            var go = new GameObject("decal_" + id);
            go.transform.SetParent(Kit.root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(forward, Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, rollDeg);
            var d = go.AddComponent<DecalProjector>();
            d.material = m; d.size = size; d.pivot = Vector3.zero; d.fadeFactor = opacity;
            d.drawDistance = 60f; d.startAngleFade = 60f; d.endAngleFade = 80f;
        }

        static readonly string[] groundDecals = { "stain", "stain2", "stain3", "stain4", "crack", "crack2", "oil", "dirt", "dirt", "scorch" };
        public static void GroundDecal(Vector3 p, System.Random rng)
        {
            string id = groundDecals[rng.Next(groundDecals.Length)];
            float s = 1.2f + (float)rng.NextDouble() * 2.2f;
            Decal(id, p + Vector3.up * 0.3f, Vector3.down, new Vector3(s, s, 1.2f), (float)rng.NextDouble() * 360f, 0.85f);
        }

        // ------------------------------------------------------------------ clutter
        static readonly string[] streetClutter = { "trashbag", "old_tyre", "metal_jerrycan", "Barrel_02", "wooden_crate_02", "plastic_crate_02", "cardboard_box_01", "cement_bag", "can_rusted", "metal_jerrycan_green", "rusted_wheel_rim_01", "compost_bags" };
        static readonly string[] heavyProps = { "compost_bags", "wooden_crate_02" };

        /// Small props along a wall exterior. 'a'..'b' along the wall foot, 'outward' normal; skips spans near doors.
        public static void Clutter(Vector3 a, Vector3 b, Vector3 outward, System.Random rng, float doorAt = -1, float doorW = 0)
        {
            Vector3 d = b - a; float len = d.magnitude; if (len < 2f) return;
            if (Fx.Low) { rng.Next(); return; }
            int n = Mathf.Clamp(Mathf.RoundToInt(len / 7f), 0, 3);
            for (int i = 0; i < n; i++)
            {
                if (rng.NextDouble() < 0.45) continue;
                float t = (float)rng.NextDouble();
                if (doorAt >= 0 && Mathf.Abs(t * len - doorAt * len) < doorW * 0.5f + 1.3f) continue;
                string id = streetClutter[rng.Next(streetClutter.Length)];
                if (Fx.Low && System.Array.IndexOf(heavyProps, id) >= 0) continue;
                Vector3 p = a + d * t + outward * (0.45f + (float)rng.NextDouble() * 0.2f);
                var go = Kit.Prop(id, p, (float)rng.NextDouble() * 360f, 1f);
                if (go != null) foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            }
        }
    }
}
