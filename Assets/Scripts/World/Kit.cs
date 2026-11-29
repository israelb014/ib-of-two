using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.Rendering;

namespace IBOfTwo
{
    public enum CoverKind { None, Auto, Low, High }

    /// Level construction helpers. Geometry is ProBuilder cubes with world-space UVs and Poly Haven materials.
    public static class Kit
    {
        public static Transform root;
        /// Words for shop / door signs in the current mission (set by the mission before building).
        public static string[] Signs;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        public static readonly List<GameObject> statics = new List<GameObject>();

        public static void Begin(Transform r) { root = r; statics.Clear(); Signs = null; }

        /// Textures that read badly (near-black facade, flat green) are swapped for better Poly Haven ones.
        static readonly Dictionary<string, string> alias = new Dictionary<string, string>
        {
            { "concrete_tile_facade", "precast_concrete_wall" }, { "container_side", "rusty_painted_metal" }, { "concrete_block_wall", "brushed_concrete" }, { "cliff_side", "rock_wall_08" },
        };

        /// Deterministic per-position variant of a wall material so streets don't repeat one texture.
        public static string Variant(string mat, Vector3 p)
        {
            string[] fam = null;
            if (mat == "clay_plaster" || mat == "beige_wall_001" || mat == "damaged_plaster") fam = new[] { mat, mat, "yellow_plaster", "patterned_clay_plaster", "sandstone_cracks", "red_plaster_weathered", "white_plaster_rough_01" };
            else if (mat == "concrete_wall_008" || mat == "concrete_block_wall") fam = new[] { mat, mat, "brushed_concrete", "dirty_concrete", "ribbed_concrete_wall", "grey_plaster" };
            else if (mat == "corrugated_iron_02") fam = new[] { mat, "rusty_corrugated_iron", "box_profile_metal_sheet" };
            if (fam == null) return mat;
            int h = Mathf.Abs(Mathf.RoundToInt(p.x * 7.3f + p.z * 3.1f + p.y * 1.7f)) % fam.Length;
            return fam[h];
        }

        static readonly Dictionary<string, Material> tpMats = new Dictionary<string, Material>();
        /// Triplanar version of a world material (PC tier): no stretching on slopes, two blended scales against repetition.
        public static Material TP(string id, float tiling)
        {
            var src = M(id);
            if (Fx.Low || App.Headless) return src;
            string key = id + "@" + tiling;
            if (tpMats.TryGetValue(key, out var m) && m) return m;
            var sh = Shader.Find("IBOfTwo/TriplanarLit");
            if (sh == null) return src;
            m = new Material(sh) { name = "tp_" + id };
            m.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
            if (src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap") != null) m.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
            m.SetTexture("_DetailMap", Res.Load<Texture2D>("Gen/Tex/grunge"));
            m.SetFloat("_Scale", tiling); m.SetFloat("_Smoothness", src.GetFloat("_Smoothness") * 0.8f);
            m.SetColor("_BaseColor", src.GetColor("_BaseColor"));
            tpMats[key] = m; return m;
        }

        public static Material M(string id)
        {
            if (alias.TryGetValue(id, out var al)) id = al;
            if (mats.TryGetValue(id, out var m) && m) return m;
            m = Res.Mat(id);
            mats[id] = m;
            return m;
        }

        /// A textured box. pos = center of the bottom face.
        public static GameObject Box(Vector3 pos, Vector3 size, string mat, float rotY = 0, CoverKind cover = CoverKind.None, float uvScale = 0.5f, Transform parent = null, string name = "box")
        {
            var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            var go = pb.gameObject;
            go.name = name;
            go.transform.SetParent(parent ? parent : root, false);
            go.transform.position = pos + Vector3.up * size.y * 0.5f;
            go.transform.rotation = Quaternion.Euler(0, rotY, 0);
            foreach (var f in pb.faces)
            {
                var uv = f.uv; uv.useWorldSpace = true; uv.scale = Vector2.one * uvScale; f.uv = uv;
            }
            pb.ToMesh(); pb.Refresh();
            var mf = go.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(mf.sharedMesh);
            Object.DestroyImmediate(pb);
            mf.sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = M(mat);
            mr.shadowCastingMode = size.y < 0.25f ? ShadowCastingMode.Off : ShadowCastingMode.On;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            if (cover != CoverKind.None) MakeCover(go);
            go.isStatic = true;
            statics.Add(go);
            if (!App.Headless) Dress.ByName(go, name, size, mat);
            return go;
        }

        public static void MakeCover(GameObject go)
        {
            if (go.GetComponent<BoxCollider>() == null) return;
            var cs = go.GetComponent<CoverSurface>(); if (cs == null) cs = go.AddComponent<CoverSurface>();
            pendingCover.Add(cs);
        }

        static readonly List<CoverSurface> pendingCover = new List<CoverSurface>();

        public static GameObject Ground(Vector3 center, Vector2 size, string mat, float uv = 0.25f)
        {
            var g = Box(center - Vector3.up * 0.5f, new Vector3(size.x, 0.5f, size.y), mat, 0, CoverKind.None, uv, null, "ground");
            g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            g.GetComponent<MeshRenderer>().sharedMaterial = TP(mat, uv * 1.6f);
            return g;
        }

        /// Straight wall from a to b (ground level), optional gap (door) at fraction t with width w.
        public static void Wall(Vector3 a, Vector3 b, float h, float thick, string mat, float gapAt = -1, float gapW = 1.6f, float gapH = 2.3f, CoverKind cover = CoverKind.High)
        {
            Vector3 d = b - a; d.y = 0; float len = d.magnitude;
            float rot = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f;
            Vector3 dir = d / len;
            string wn = h >= 2f ? "wall" : "lowwall";
            if (gapAt < 0) { Box((a + b) * 0.5f, new Vector3(len, h, thick), mat, rot, cover, 0.5f, null, wn); return; }
            float g0 = Mathf.Clamp(len * gapAt - gapW * 0.5f, 0, len), g1 = Mathf.Clamp(len * gapAt + gapW * 0.5f, 0, len);
            if (g0 > 0.05f) Box(a + dir * g0 * 0.5f, new Vector3(g0, h, thick), mat, rot, cover, 0.5f, null, wn);
            if (len - g1 > 0.05f) Box(a + dir * (g1 + (len - g1) * 0.5f), new Vector3(len - g1, h, thick), mat, rot, cover, 0.5f, null, wn);
            if (h > gapH) Box(a + dir * (g0 + g1) * 0.5f + Vector3.up * gapH, new Vector3(g1 - g0, h - gapH, thick), mat, rot, CoverKind.None);
        }

        public class Door { public int side; public float at = 0.5f, width = 1.8f; public Door(int s, float a = 0.5f, float w = 1.8f) { side = s; at = a; width = w; } }

        /// Rectangular building with doors (side 0=+z, 1=+x, 2=-z, 3=-x), flat roof with parapet, windows, door frames,
        /// plinth, cornice, shutters, wall grime and clutter outside.
        public static Transform Building(Vector3 center, float w, float d, float h, string wallMat, string roofMat, string floorMat, params Door[] doors)
        {
            float t = 0.3f;
            Vector3 c = center;
            wallMat = Variant(wallMat, c);
            string trim = Dress.Trim(wallMat);
            var rng = new System.Random(Mathf.RoundToInt(c.x * 97 + c.z * 13 + c.y * 5));
            bool windows = roofMat != null && h >= 2.8f;
            bool shutters = trim == "white_plaster_rough_01" && rng.NextDouble() < 0.7;
            Vector3 p0 = c + new Vector3(-w / 2, 0, d / 2), p1 = c + new Vector3(w / 2, 0, d / 2), p2 = c + new Vector3(w / 2, 0, -d / 2), p3 = c + new Vector3(-w / 2, 0, -d / 2);
            Vector3[][] sides = { new[] { p0, p1 }, new[] { p1, p2 }, new[] { p2, p3 }, new[] { p3, p0 } };
            Vector3[] outs = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            for (int s = 0; s < 4; s++)
            {
                Door door = null; foreach (var dd in doors) if (dd.side == s) door = dd;
                FacadeWall(sides[s][0], sides[s][1], outs[s], h, t, wallMat, trim, door, windows, shutters, roofMat != null, rng);
            }
            if (roofMat != null) Box(c + Vector3.up * h, new Vector3(w + 0.4f, 0.25f, d + 0.4f), roofMat, 0, CoverKind.None, 0.5f, null, "roof").layer = Layers.NoNav;
            if (floorMat != null) Box(c + Vector3.up * 0.0f, new Vector3(w - 0.1f, 0.06f, d - 0.1f), floorMat, 0, CoverKind.None, 0.5f, null, "floor");
            // Rooftop clutter (seen from the street and from other roofs).
            if (roofMat != null && !Fx.Low && !App.Headless && w > 7 && rng.NextDouble() < 0.6)
            {
                var rp = c + new Vector3((float)(rng.NextDouble() - 0.5) * (w - 3), h + 0.25f, (float)(rng.NextDouble() - 0.5) * (d - 3));
                var go = Prop(rng.NextDouble() < 0.5 ? "exterior_aircon_unit" : "industrial_pastic_container", rp, rng.Next(4) * 90f);
                if (go) foreach (var col in go.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            }
            return root;
        }

        static void FacadeWall(Vector3 a, Vector3 b, Vector3 outward, float h, float t, string mat, string trim, Door door, bool windows, bool shutters, bool roofed, System.Random rng)
        {
            Vector3 d = b - a; d.y = 0; float len = d.magnitude; Vector3 dir = d / len;
            float rot = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f;
            float gapH = 2.3f;
            float g0 = -1, g1 = -1;
            if (door != null) { g0 = Mathf.Clamp(len * door.at - door.width * 0.5f, 0, len); g1 = Mathf.Clamp(len * door.at + door.width * 0.5f, 0, len); gapH = Mathf.Min(h - 0.3f, Mathf.Max(2.3f, door.width > 3f ? 3.2f : 2.3f)); }
            // Visual detail is built in wall space: x along the wall from a, y up, z outward.
            var holder = new GameObject("facade").transform; holder.SetParent(root, false);
            holder.position = a; holder.rotation = Quaternion.LookRotation(outward, Vector3.up);
            float sx = Vector3.Dot(dir, holder.right) >= 0 ? 1f : -1f;
            var trimMB = new Dress.MB(); var woodMB = new Dress.MB(); var wallMB = new Dress.MB();
            Vector3 L(float u, float y, float z) => new Vector3(u * sx, y, z);

            void Solid(float s0, float s1)
            {
                float sl = s1 - s0; if (sl < 0.05f) return;
                if (!windows || sl < 2.6f) { Box(a + dir * (s0 + sl / 2), new Vector3(sl, h, t), mat, rot, CoverKind.High, 0.5f, null, "facade"); return; }
                int n = Mathf.Max(1, Mathf.FloorToInt((sl - 0.9f) / 3.1f));
                float ww = 1.05f, sill = 1.15f, wh = Mathf.Min(1.15f, h - sill - 0.55f);
                float pier = (sl - n * ww) / (n + 1);
                for (int i = 0; i <= n; i++)
                {
                    float px = s0 + i * (pier + ww);
                    Box(a + dir * (px + pier / 2), new Vector3(pier, h, t), mat, rot, CoverKind.High, 0.5f, null, "facade");
                    if (i == n) break;
                    float wx = px + pier;
                    Box(a + dir * (wx + ww / 2), new Vector3(ww, sill, t), mat, rot, CoverKind.Low, 0.5f, null, "facade");
                    Box(a + dir * (wx + ww / 2) + Vector3.up * (sill + wh), new Vector3(ww, h - sill - wh, t), mat, rot, CoverKind.None, 0.5f, null, "facade");
                    var wmb = new Dress.MB(); var wwood = new Dress.MB();
                    Dress.Window(wmb, wwood, 0, sill, ww, wh, t, shutters && rng.NextDouble() < 0.75);
                    float cx = (wx + ww / 2) * sx;
                    for (int k = 0; k < wmb.v.Count; k++) wmb.v[k] += new Vector3(cx, 0, 0);
                    for (int k = 0; k < wwood.v.Count; k++) wwood.v[k] += new Vector3(cx, 0, 0);
                    Merge(trimMB, wmb); Merge(woodMB, wwood);
                }
            }
            if (door == null) Solid(0, len);
            else
            {
                Solid(0, g0); Solid(g1, len);
                if (h > gapH) Box(a + dir * (g0 + g1) * 0.5f + Vector3.up * gapH, new Vector3(g1 - g0, h - gapH, t), mat, rot, CoverKind.None, 0.5f, null, "facade");
                // Door frame
                float fw = 0.13f;
                trimMB.Box(L(g0 - fw / 2 + 0.02f, gapH / 2, 0), new Vector3(fw, gapH, t + 0.1f));
                trimMB.Box(L(g1 + fw / 2 - 0.02f, gapH / 2, 0), new Vector3(fw, gapH, t + 0.1f));
                trimMB.Box(L((g0 + g1) / 2, gapH + 0.08f, 0), new Vector3(g1 - g0 + fw * 2, 0.16f, t + 0.12f));
            }
            // Plinth (skips the door), cornice and parapet.
            void Plinth(float s0, float s1) { if (s1 - s0 > 0.1f) trimMB.Box(L((s0 + s1) / 2, 0.18f, 0), new Vector3(s1 - s0, 0.36f, t + 0.08f)); }
            if (door == null) Plinth(0, len); else { Plinth(0, g0); Plinth(g1, len); }
            if (h >= 2.6f)
            {
                trimMB.Box(L(len / 2, h - 0.12f, 0.02f), new Vector3(len + 0.18f, 0.24f, t + 0.16f));
                if (roofed)
                {
                    wallMB.Box(L(len / 2, h + 0.5f, 0.12f), new Vector3(len + 0.4f, 0.5f, 0.18f));
                    trimMB.Box(L(len / 2, h + 0.78f, 0.12f), new Vector3(len + 0.46f, 0.07f, 0.26f));
                }
            }
            // Downpipe at the wall end, AC units and a sign over the door.
            if (roofed && h >= 2.6f && rng.NextDouble() < 0.55)
            {
                trimMB.Box(L(len - 0.14f, (h + 0.3f) / 2f, t / 2 + 0.08f), new Vector3(0.09f, h + 0.3f, 0.09f));
                trimMB.Box(L(len - 0.14f, 0.12f, t / 2 + 0.16f), new Vector3(0.09f, 0.09f, 0.22f));
            }
            if (!App.Headless && roofed && door != null && Signs != null && Signs.Length > 0 && rng.NextDouble() < 0.6)
                Dress.Sign(holder, L((g0 + g1) / 2, Mathf.Min(gapH + 0.4f, h - 0.45f), t / 2 + 0.03f), Mathf.Clamp(door.width + 0.7f, 1.4f, 3.2f), Signs[rng.Next(Signs.Length)], rng);
            if (!App.Headless && !Fx.Low && roofed && h >= 3f && len > 4f && rng.NextDouble() < 0.4)
            {
                float u = 1.2f + (float)rng.NextDouble() * (len - 2.4f);
                if (door == null || Mathf.Abs(u - (g0 + g1) / 2) > door.width)
                    Dress.VisualProp("exterior_aircon_unit", holder, L(u, h - 1.25f, t / 2 + 0.28f), sx > 0 ? 0 : 180, new Vector3(0.85f, 0.65f, 0.45f), true);
            }
            if (!App.Headless)
            {
                Dress.Emit(trimMB, holder, "trim", M(trim));
                Dress.Emit(woodMB, holder, "shutters", M("wood_shutter"));
                Dress.Emit(wallMB, holder, "parapet", M(mat));
                // Grime along the wall foot and the occasional leak streak under the cornice.
                Dress.Decal("grime", a + d * 0.5f + Vector3.up * 0.7f + outward * 0.2f, -outward, new Vector3(len, 1.6f, 0.8f));
                if (h > 3f && rng.NextDouble() < 0.6) Dress.Decal(rng.NextDouble() < 0.5 ? "leak" : "rust", a + d * (float)(0.2 + rng.NextDouble() * 0.6) + Vector3.up * (h - 1.1f) + outward * 0.2f, -outward, new Vector3(1.2f, 2f, 0.8f));
                Dress.Clutter(a, b, outward, rng, door != null ? door.at : -1, door != null ? door.width : 0);
            }
        }

        static void Merge(Dress.MB into, Dress.MB from)
        {
            int i0 = into.v.Count;
            into.v.AddRange(from.v); into.n.AddRange(from.n); into.uv.AddRange(from.uv);
            foreach (var t in from.tri[0]) into.tri[0].Add(i0 + t);
        }

        /// A walkable ramp/staircase from a (bottom) to b (top).
        public static GameObject Ramp(Vector3 a, Vector3 b, float width, string mat)
        {
            Vector3 d = b - a; float len = new Vector2(d.x, d.z).magnitude;
            float slope = Mathf.Atan2(d.y, len) * Mathf.Rad2Deg;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float hyp = Mathf.Sqrt(len * len + d.y * d.y) + 1.4f; // overlap both ends so the NavMesh connects
            var go = Box(Vector3.zero, new Vector3(width, 0.25f, hyp), mat, 0, CoverKind.None, 0.5f, null, "ramp");
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.Euler(-slope, yaw, 0);
            if (!App.Headless && d.y > 1f)
            {
                // Hand rails: vertical posts and a sloped top rail on both sides.
                var mb = new Dress.MB();
                Vector3 side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                var rr = Quaternion.LookRotation(d.normalized);
                foreach (float sgn in new[] { -1f, 1f })
                {
                    Vector3 o = side * sgn * (width / 2 - 0.06f) + Vector3.up * 0.12f;
                    int n = Mathf.Max(2, Mathf.RoundToInt(d.magnitude / 1.4f));
                    for (int i = 0; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n) + o; mb.Box(p + Vector3.up * 0.5f, new Vector3(0.05f, 1f, 0.05f)); }
                    mb.Box((a + b) * 0.5f + o + Vector3.up * 1.0f, new Vector3(0.06f, 0.06f, d.magnitude), 0, rr);
                    mb.Box((a + b) * 0.5f + o + Vector3.up * 0.55f, new Vector3(0.04f, 0.04f, d.magnitude), 0, rr);
                }
                Dress.Emit(mb, root, "ramprail", M("metal_plate"));
            }
            return go;
        }

        /// Decorative props too dense for the mobile tier (only skipped when they are not cover).
        static readonly HashSet<string> heavyDecor = new HashSet<string> { "dead_quiver_trunk", "cardboard_box_01", "metal_jerrycan", "wooden_crate_01", "Barrel_02", "old_tyre" };

        public static GameObject Prop(string id, Vector3 pos, float rotY = 0, float scale = 1, CoverKind cover = CoverKind.None)
        {
            if (Fx.Low && cover == CoverKind.None && heavyDecor.Contains(id)) return null;
            var go = Res.Spawn("Gen/Props/" + id, pos, Quaternion.Euler(0, rotY, 0), root);
            if (go == null) return null;
            go.transform.localScale *= scale;
            if (cover != CoverKind.None) MakeCover(go);
            go.isStatic = true;
            statics.Add(go);
            return go;
        }

        // ------------------------------------------------------------------ cover pieces
        public static void Sandbags(Vector3 pos, float rotY, float len = 3f, float h = 1.05f) => Box(pos, new Vector3(len, h, 0.75f), "hessian_230", rotY, CoverKind.Low, 1.5f, null, "sandbags");
        public static void Barrier(Vector3 pos, float rotY) { if (!Fx.Low && PropFit(Random.value < 0.5f ? "concrete_road_barrier" : "concrete_road_barrier_02", pos, rotY, 2.4f, CoverKind.Low) == null) Box(pos, new Vector3(2.4f, 1.0f, 0.6f), "concrete_floor_worn_001", rotY, CoverKind.Low, 0.6f, null, "barrier"); }
        static readonly string[] crates = { "wooden_crate_01", "wooden_military_crate", "wooden_crate_01", "cardboard_box_01" };
        public static void Crate(Vector3 pos, float rotY, float s = 1.1f) { if (Fx.Low) { Box(pos, Vector3.one * s, "brown_planks_05", rotY, CoverKind.Low, 1f, null, "crate"); return; } if (PropFit(crates[Random.Range(0, crates.Length)], pos, rotY, s * 1.15f, CoverKind.Low) == null) Box(pos, Vector3.one * s, "brown_planks_05", rotY, CoverKind.Low, 1f, null, "crate"); }

        /// A Poly Haven prop scaled so its largest horizontal size is 'size'.
        public static GameObject PropFit(string id, Vector3 pos, float rotY, float size, CoverKind cover)
        {
            var go = Res.Spawn("Gen/Props/" + id, pos, Quaternion.Euler(0, rotY, 0), root);
            if (go == null) return null;
            var bc = go.GetComponent<BoxCollider>();
            if (bc != null)
            {
                float m = Mathf.Max(bc.size.x, bc.size.z);
                if (m > 0.01f) go.transform.localScale = Vector3.one * (size / m);
                // Sit on the ground.
                var b = bc.bounds; go.transform.position += Vector3.up * (pos.y - b.min.y);
            }
            if (cover != CoverKind.None) MakeCover(go);
            go.isStatic = true;
            statics.Add(go);
            return go;
        }
        public static void CrateStack(Vector3 pos, float rotY) { Crate(pos, rotY, 1.3f); Crate(pos + Vector3.up * 1.3f, rotY + 12, 1.1f); }
        public static void Container(Vector3 pos, float rotY, string mat = "container_side") => Box(pos, new Vector3(6.1f, 2.6f, 2.45f), mat, rotY, CoverKind.High, 0.4f, null, "container");
        public static void Pillar(Vector3 pos, float h = 3.2f, string mat = "concrete_wall_008") => Box(pos, new Vector3(0.9f, h, 0.9f), mat, 0, CoverKind.High, 0.5f, null, "pillar");
        public static void LowWall(Vector3 pos, float rotY, float len, string mat) => Box(pos, new Vector3(len, 1.1f, 0.4f), mat, rotY, CoverKind.Low, 0.5f, null, "lowwall");

        public static void Barrel(Vector3 pos, bool explosive)
        {
            var go = Prop(explosive ? "Barrel_01" : "Barrel_02", pos, Random.Range(0, 360));
            if (go == null) return;
            if (explosive) { go.isStatic = false; statics.Remove(go); go.AddComponent<Explosive>(); }
        }

        public static GameObject Car(Vector3 pos, float rotY)
        {
            var go = Prop("covered_car", pos, rotY, 1f, CoverKind.Low);
            return go;
        }

        // ------------------------------------------------------------------ terrain
        public static GameObject Heightfield(Vector3 center, float size, int res, System.Func<float, float, float> height, string mat, float uv = 0.08f)
        {
            var go = new GameObject("terrain");
            go.transform.SetParent(root, false);
            go.transform.position = center;
            var mesh = new Mesh { indexFormat = res > 250 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            var v = new Vector3[(res + 1) * (res + 1)]; var uvs = new Vector2[v.Length];
            for (int z = 0; z <= res; z++) for (int x = 0; x <= res; x++)
            {
                float fx = (x / (float)res - 0.5f) * size, fz = (z / (float)res - 0.5f) * size;
                float y = height(center.x + fx, center.z + fz);
                v[z * (res + 1) + x] = new Vector3(fx, y, fz);
                uvs[z * (res + 1) + x] = new Vector2(center.x + fx, center.z + fz) * uv;
            }
            var tris = new int[res * res * 6]; int ti = 0;
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++)
            {
                int i = z * (res + 1) + x;
                tris[ti++] = i; tris[ti++] = i + res + 1; tris[ti++] = i + 1;
                tris[ti++] = i + 1; tris[ti++] = i + res + 1; tris[ti++] = i + res + 2;
            }
            mesh.vertices = v; mesh.triangles = tris;
            mesh.RecalculateNormals();
            // Steep slopes get side-projected UVs so cliffs don't smear.
            var nrm = mesh.normals;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 wp = center + v[i]; Vector3 n = nrm[i];
                float ny = Mathf.Abs(n.y);
                if (ny > 0.75f) continue;
                Vector2 side = Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(wp.z, wp.y) : new Vector2(wp.x, wp.y);
                float k = Mathf.InverseLerp(0.75f, 0.55f, ny);
                uvs[i] = Vector2.Lerp(uvs[i], side * uv, k);
            }
            mesh.uv = uvs;
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = TP(mat, Mathf.Max(0.06f, uv * 1.4f));
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;
            statics.Add(go);
            return go;
        }

        // ------------------------------------------------------------------ lights & sky
        public static Light Sun(Vector3 euler, Color c, float intensity)
        {
            var go = new GameObject("Sun"); go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = intensity;
            l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
            RenderSettings.sun = l;
            // Cheap bounce light from the opposite side (stands in for baked GI: warm light off the ground and walls).
            var fill = new GameObject("Bounce"); fill.transform.SetParent(root, false);
            fill.transform.rotation = Quaternion.Euler(-euler.x * 0.35f + 15f, euler.y + 180f, 0);
            var fl = fill.AddComponent<Light>(); fl.type = LightType.Directional; fl.shadows = LightShadows.None;
            fl.color = Color.Lerp(c, new Color(0.85f, 0.7f, 0.5f), 0.5f); fl.intensity = intensity * 0.22f;
            return l;
        }

        public static Light Lamp(Vector3 pos, Color c, float range, float intensity, bool spot = false, bool shadows = false, bool bulb = true)
        {
            var go = new GameObject("lamp"); go.transform.SetParent(root, false); go.transform.position = pos;
            var l = go.AddComponent<Light>(); l.type = spot ? LightType.Spot : LightType.Point; l.color = c; l.range = range; l.intensity = intensity;
            if (spot) { go.transform.rotation = Quaternion.Euler(90, 0, 0); l.spotAngle = 75; }
            l.shadows = shadows && !Fx.Low ? LightShadows.Hard : LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
            if (bulb && !spot && !Fx.Low) Physics.SyncTransforms();
            if (bulb && !spot && !Fx.Low && Physics.Raycast(pos, Vector3.up, out var ceil, 1.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                // Under a ceiling: a real fluorescent fixture instead of a floating bulb.
                var fx = Res.Spawn("Gen/Props/mounted_fluorescent_lights", ceil.point, Quaternion.identity, root);
                if (fx != null)
                {
                    foreach (var col in fx.GetComponentsInChildren<Collider>()) Object.Destroy(col);
                    var bb = fx.GetComponentInChildren<Renderer>().bounds;
                    fx.transform.position += Vector3.up * (ceil.point.y - bb.max.y);
                    bulb = false;
                }
            }
            if (bulb)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(go.transform, false); b.transform.localScale = Vector3.one * 0.18f;
                b.GetComponent<Renderer>().sharedMaterial = M("lamp");
            }
            return l;
        }

        public static void Sky(string hdri, float exposure, float rotation, Color fog, float fogDensity, float ambient = 1f)
        {
            // Headless tests skip the sky: convolving a 4K panorama on the CPU stalls a GPU-less editor.
            var sky = App.Headless ? null : Res.Load<Material>("Gen/Sky/" + hdri);
            if (sky != null)
            {
                var m = new Material(sky);
                m.SetFloat("_Exposure", exposure); m.SetFloat("_Rotation", rotation);
                RenderSettings.skybox = m;
            }
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = ambient;
            RenderSettings.reflectionIntensity = 0.8f;
            RenderSettings.fog = fogDensity > 0;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog; RenderSettings.fogDensity = fogDensity;
            if (!App.Headless) DynamicGI.UpdateEnvironment();
        }

        /// Finishes construction: cover points, static batching, reflection probe.
        public static void Finish()
        {
            Physics.SyncTransforms();
            foreach (var c in pendingCover) if (c != null) c.Init();
            pendingCover.Clear();
            var list = new List<GameObject>();
            foreach (var g in statics) if (g != null && g.GetComponent<Explosive>() == null) list.Add(g);
            if (list.Count > 0) StaticBatchingUtility.Combine(list.ToArray(), root.gameObject);
            if (!App.Headless && !Fx.Low)
            {
                var pgo = new GameObject("Reflections"); pgo.transform.SetParent(root, false);
                var probe = pgo.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                probe.size = new Vector3(600, 200, 600); probe.resolution = 128; probe.boxProjection = false;
                pgo.transform.position = Vector3.up * 3f;
                probe.RenderProbe();
            }
        }
    }
}
