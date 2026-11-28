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
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        public static readonly List<GameObject> statics = new List<GameObject>();

        public static void Begin(Transform r) { root = r; statics.Clear(); }

        public static Material M(string id)
        {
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
            return g;
        }

        /// Straight wall from a to b (ground level), optional gap (door) at fraction t with width w.
        public static void Wall(Vector3 a, Vector3 b, float h, float thick, string mat, float gapAt = -1, float gapW = 1.6f, float gapH = 2.3f, CoverKind cover = CoverKind.High)
        {
            Vector3 d = b - a; d.y = 0; float len = d.magnitude;
            float rot = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f;
            Vector3 dir = d / len;
            if (gapAt < 0) { Box((a + b) * 0.5f, new Vector3(len, h, thick), mat, rot, cover); return; }
            float g0 = Mathf.Clamp(len * gapAt - gapW * 0.5f, 0, len), g1 = Mathf.Clamp(len * gapAt + gapW * 0.5f, 0, len);
            if (g0 > 0.05f) Box(a + dir * g0 * 0.5f, new Vector3(g0, h, thick), mat, rot, cover);
            if (len - g1 > 0.05f) Box(a + dir * (g1 + (len - g1) * 0.5f), new Vector3(len - g1, h, thick), mat, rot, cover);
            if (h > gapH) Box(a + dir * (g0 + g1) * 0.5f + Vector3.up * gapH, new Vector3(g1 - g0, h - gapH, thick), mat, rot, CoverKind.None);
        }

        public class Door { public int side; public float at = 0.5f, width = 1.8f; public Door(int s, float a = 0.5f, float w = 1.8f) { side = s; at = a; width = w; } }

        /// Rectangular building with doors (side 0=+z, 1=+x, 2=-z, 3=-x), flat roof and optional extra floors.
        public static Transform Building(Vector3 center, float w, float d, float h, string wallMat, string roofMat, string floorMat, params Door[] doors)
        {
            float t = 0.3f;
            Vector3 c = center;
            Vector3 p0 = c + new Vector3(-w / 2, 0, d / 2), p1 = c + new Vector3(w / 2, 0, d / 2), p2 = c + new Vector3(w / 2, 0, -d / 2), p3 = c + new Vector3(-w / 2, 0, -d / 2);
            Vector3[][] sides = { new[] { p0, p1 }, new[] { p1, p2 }, new[] { p2, p3 }, new[] { p3, p0 } };
            for (int s = 0; s < 4; s++)
            {
                Door door = null; foreach (var dd in doors) if (dd.side == s) door = dd;
                Wall(sides[s][0], sides[s][1], h, t, wallMat, door != null ? door.at : -1, door != null ? door.width : 0);
            }
            if (roofMat != null) Box(c + Vector3.up * h, new Vector3(w + 0.4f, 0.25f, d + 0.4f), roofMat, 0, CoverKind.None, 0.5f, null, "roof").layer = Layers.NoNav;
            if (floorMat != null) Box(c + Vector3.up * 0.0f, new Vector3(w - 0.1f, 0.06f, d - 0.1f), floorMat, 0, CoverKind.None, 0.5f, null, "floor");
            return root;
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
            return go;
        }

        public static GameObject Prop(string id, Vector3 pos, float rotY = 0, float scale = 1, CoverKind cover = CoverKind.None)
        {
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
        public static void Crate(Vector3 pos, float rotY, float s = 1.1f) { if (PropFit(crates[Random.Range(0, crates.Length)], pos, rotY, s * 1.15f, CoverKind.Low) == null) Box(pos, Vector3.one * s, "brown_planks_05", rotY, CoverKind.Low, 1f, null, "crate"); }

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
            mesh.vertices = v; mesh.uv = uvs; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = M(mat);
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
            return l;
        }

        public static Light Lamp(Vector3 pos, Color c, float range, float intensity, bool spot = false, bool shadows = false, bool bulb = true)
        {
            var go = new GameObject("lamp"); go.transform.SetParent(root, false); go.transform.position = pos;
            var l = go.AddComponent<Light>(); l.type = spot ? LightType.Spot : LightType.Point; l.color = c; l.range = range; l.intensity = intensity;
            if (spot) { go.transform.rotation = Quaternion.Euler(90, 0, 0); l.spotAngle = 75; }
            l.shadows = shadows && !Fx.Low ? LightShadows.Hard : LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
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
            var sky = Res.Load<Material>("Gen/Sky/" + hdri);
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
            DynamicGI.UpdateEnvironment();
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
