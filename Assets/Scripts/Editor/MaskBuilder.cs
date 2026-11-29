using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace IBOfTwo.EditorTools
{
    /// Builds the masked-mercenary head: a fabric hood (balaclava) and a hockey-style mask shell, both shaped from a real
    /// Mixamo head (Enemy_Suit) sampled as a radial height field around the head bone. Masked characters (IB, Tsel) have
    /// their original head geometry (helmet, goggles, hood, face) removed, so nothing can poke through.
    public static class MaskBuilder
    {
        public const float SourceHeadTop = 0.237f;               // Head -> HeadTop_End of the source head
        static readonly Vector3 C = new Vector3(0, 0.095f, 0.025f); // sampling centre in head-bone space
        const float ElMin = -72f, ElMax = 90f;

        public static void Build()
        {
            string dir = Setup.Gen + "/Masks";
            if (!AssetDatabase.IsValidFolder(dir)) { Directory.CreateDirectory(dir); AssetDatabase.Refresh(); }
            var pts = SourcePoints(out Vector3 eye);
            // Radial field on a fine grid (az: -180..180 around +Z, el: ElMin..ElMax).
            int na = 144, ne = 108;
            var raw = new float[na + 1, ne + 1];
            var dirs = pts.Select(p => (p - C).normalized).ToArray();
            var rad = pts.Select(p => (p - C).magnitude).ToArray();
            for (int i = 0; i <= na; i++) for (int j = 0; j <= ne; j++)
            {
                var d = Dir(Az(i, na), El(j, ne));
                float best = 0f; float cosCone = Mathf.Cos(7f * Mathf.Deg2Rad);
                for (int k = 0; k < dirs.Length; k++)
                {
                    float c = Vector3.Dot(dirs[k], d);
                    if (c > cosCone) best = Mathf.Max(best, rad[k] * c);
                }
                raw[i, j] = best;
            }
            Fill(raw, na, ne);
            var hood = Smooth(raw, na, ne, 3, 0.0f);
            for (int i = 0; i <= na; i++) for (int j = 0; j <= ne; j++) hood[i, j] = Mathf.Max(hood[i, j], raw[i, j]) + 0.006f;
            var shell = Smooth(raw, na, ne, 6, 0f);
            for (int i = 0; i <= na; i++) for (int j = 0; j <= ne; j++) shell[i, j] = Mathf.Max(shell[i, j] + 0.009f, hood[i, j] + 0.004f);

            Save(HoodMesh(hood, na, ne, 2), dir + "/Balaclava.asset");
            Save(ShellMesh(shell, na, ne, eye, 1), dir + "/MaskShell.asset");
            Save(HoodMesh(hood, na, ne, 4), dir + "/Balaclava_low.asset");
            Save(ShellMesh(shell, na, ne, eye, 3), dir + "/MaskShell_low.asset");
            Debug.Log($"SETUP masks built from {pts.Count} head points, eye={eye:F3}");
        }

        static float Az(int i, int na) => -180f + 360f * i / na;
        static float El(int j, int ne) => ElMin + (ElMax - ElMin) * j / ne;
        static Vector3 Dir(float az, float el)
        {
            float a = az * Mathf.Deg2Rad, e = el * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
        }
        static void AzEl(Vector3 d, out float az, out float el)
        {
            az = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; el = Mathf.Asin(Mathf.Clamp(d.normalized.y, -1, 1)) * Mathf.Rad2Deg;
        }

        static List<Vector3> SourcePoints(out Vector3 eye)
        {
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Mixamo/Characters/Enemy_Suit.fbx"));
            var anim = go.GetComponent<Animator>();
            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            var pts = new List<Vector3>(); var eyes = new List<Vector3>();
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                bool body = r.name.EndsWith("_Body"), lashes = r.name.Contains("Eyelash");
                if (!body && !lashes) continue;
                var baked = new Mesh(); r.BakeMesh(baked, true);
                var v = baked.vertices; var bw = r.sharedMesh.boneWeights; var bones = r.bones;
                for (int i = 0; i < v.Length; i++)
                {
                    if (HeadWeight(bw[i], bones, head) < 0.5f) continue;
                    var p = head.InverseTransformPoint(r.transform.TransformPoint(v[i]));
                    (lashes ? eyes : pts).Add(p);
                }
            }
            Object.DestroyImmediate(go);
            var e = eyes.Where(p => p.x > 0).ToList();
            eye = e.Count > 0 ? new Vector3(e.Average(p => p.x), e.Average(p => p.y), e.Average(p => p.z)) : new Vector3(0.034f, 0.104f, 0.115f);
            return pts;
        }

        public static float HeadWeight(BoneWeight w, Transform[] bones, Transform head)
        {
            bool H(int i) => i >= 0 && i < bones.Length && bones[i] != null && (bones[i] == head || bones[i].IsChildOf(head));
            return (H(w.boneIndex0) ? w.weight0 : 0) + (H(w.boneIndex1) ? w.weight1 : 0) + (H(w.boneIndex2) ? w.weight2 : 0) + (H(w.boneIndex3) ? w.weight3 : 0);
        }

        static void Fill(float[,] r, int na, int ne)
        {
            for (int pass = 0; pass < 60; pass++)
            {
                bool any = false;
                for (int i = 0; i <= na; i++) for (int j = 0; j <= ne; j++)
                {
                    if (r[i, j] > 0) continue;
                    float s = 0; int n = 0;
                    for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++)
                    {
                        int ii = (i + di + na) % na, jj = j + dj; if (jj < 0 || jj > ne) continue;
                        if (r[ii, jj] > 0) { s += r[ii, jj]; n++; }
                    }
                    if (n > 0) { r[i, j] = s / n; any = true; }
                }
                if (!any) break;
            }
            for (int j = 0; j <= ne; j++) r[na, j] = r[0, j];
        }

        static float[,] Smooth(float[,] src, int na, int ne, int iters, float _)
        {
            var a = (float[,])src.Clone();
            for (int it = 0; it < iters; it++)
            {
                var b = (float[,])a.Clone();
                for (int i = 0; i < na; i++) for (int j = 0; j <= ne; j++)
                {
                    float s = a[i, j] * 2; int n = 2;
                    int il = (i - 1 + na) % na, ir = (i + 1) % na;
                    s += a[il, j] + a[ir, j]; n += 2;
                    if (j > 0) { s += a[i, j - 1]; n++; }
                    if (j < ne) { s += a[i, j + 1]; n++; }
                    b[i, j] = s / n;
                }
                for (int j = 0; j <= ne; j++) b[na, j] = b[0, j];
                a = b;
            }
            return a;
        }

        static Vector3 P(float[,] r, int i, int j, int na, int ne) => C + Dir(Az(i, na), El(j, ne)) * r[i, j];

        // ---------------------------------------------------------------- hood
        static Mesh HoodMesh(float[,] r, int na, int ne, int step)
        {
            int ca = na / step, ce = ne / step;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            // Collar rings below the lowest elevation: a neck tube down into the collar.
            float[] collarY = { -0.04f, -0.11f, -0.18f };
            float[] collarW = { 1.06f, 1.32f, 1.62f };
            int rows = ce + 1 + collarY.Length;
            for (int jr = 0; jr < rows; jr++)
                for (int ia = 0; ia <= ca; ia++)
                {
                    int i = ia * step;
                    Vector3 p;
                    if (jr < collarY.Length)
                    {
                        float a = Az(i, na) * Mathf.Deg2Rad;
                        float t = 1f - jr / (float)collarY.Length;
                        float wv = collarW[collarY.Length - 1 - jr];
                        p = new Vector3(Mathf.Sin(a) * 0.068f * wv, collarY[collarY.Length - 1 - jr], Mathf.Cos(a) * 0.078f * wv - 0.005f);
                    }
                    else p = P(r, i, (jr - collarY.Length) * step, na, ne);
                    v.Add(p);
                    uv.Add(new Vector2(ia / (float)ca * 3f, p.y * 6f));
                }
            int w = ca + 1;
            for (int jr = 0; jr < rows - 1; jr++) for (int ia = 0; ia < ca; ia++)
            {
                int k = jr * w + ia;
                tri.Add(k); tri.Add(k + w); tri.Add(k + 1);
                tri.Add(k + 1); tri.Add(k + w); tri.Add(k + w + 1);
            }
            var m = new Mesh { name = "Balaclava" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            FixSeam(m, w, rows);
            m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }

        static void FixSeam(Mesh m, int w, int rows)
        {
            var n = m.normals;
            for (int j = 0; j < rows; j++) { int a = j * w, b = j * w + w - 1; var avg = (n[a] + n[b]).normalized; n[a] = n[b] = avg; }
            // Top pole: every vertex of the last row is the same point.
            var top = Vector3.up; for (int i = 0; i < w; i++) n[(rows - 1) * w + i] = top;
            m.normals = n;
        }

        // ---------------------------------------------------------------- mask shell
        static Mesh ShellMesh(float[,] r, int na, int ne, Vector3 eye, int step)
        {
            AzEl(eye - C, out float azEye, out float elEye);
            // UV: eyes land on (0.36, 0.6) / (0.64, 0.6) like the painter expects; chin at v~0.
            float ku = 0.14f / azEye;
            float elChin = -58f, kv = 0.6f / (elEye - elChin);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            var index = new Dictionary<(int, int), int>();
            for (int i = 0; i <= na; i += step) for (int j = 0; j <= ne; j += step)
            {
                float u = 0.5f + Az(i, na) * ku, vv = 0.6f + (El(j, ne) - elEye) * kv;
                if (u < -0.08f || u > 1.08f || vv < -0.08f || vv > 1.08f) continue;
                index[(i, j)] = v.Count;
                v.Add(P(r, i, j, na, ne)); uv.Add(new Vector2(u, vv));
            }
            for (int i = 0; i < na; i += step) for (int j = 0; j < ne; j += step)
            {
                if (!index.TryGetValue((i, j), out int a) || !index.TryGetValue((i + step, j), out int b) || !index.TryGetValue((i, j + step), out int c) || !index.TryGetValue((i + step, j + step), out int d)) continue;
                // Drop quads entirely outside the mask outline (alpha clip handles the exact edge).
                if (Outline(uv[a]) > 1.15f && Outline(uv[b]) > 1.15f && Outline(uv[c]) > 1.15f && Outline(uv[d]) > 1.15f) continue;
                tri.Add(a); tri.Add(c); tri.Add(b);
                tri.Add(b); tri.Add(c); tri.Add(d);
            }
            var m = new Mesh { name = "MaskShell" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }

        /// Hockey-mask outline in UV space: < 1 inside. Mirrors Mask.Outline at runtime.
        public static float Outline(Vector2 p) => Mask.Outline(p.x, p.y);

        static void Save(Mesh m, string path)
        {
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(m, old); EditorUtility.SetDirty(old); }
            else AssetDatabase.CreateAsset(m, path);
        }

        // ---------------------------------------------------------------- head removal for masked characters
        /// Removes every triangle mostly skinned to the head (helmets, goggles, hoods, faces) from a character instance.
        public static void StripHead(GameObject go, string meshDir, string charName)
        {
            var anim = go.GetComponent<Animator>();
            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToArray())
            {
                var src = r.sharedMesh; var bw = src.boneWeights; var bones = r.bones;
                var hw = bw.Select(w => HeadWeight(w, bones, head)).ToArray();
                if (hw.All(x => x > 0.3f)) { Object.DestroyImmediate(r.gameObject); continue; }
                if (!hw.Any(x => x > 0.5f)) continue;
                var m = Object.Instantiate(src); m.name = src.name + "_nohead";
                int removed = 0;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s); var keep = new List<int>(t.Length);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        float avg = (hw[t[i]] + hw[t[i + 1]] + hw[t[i + 2]]) / 3f;
                        if (avg > 0.45f) { removed++; continue; }
                        keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]);
                    }
                    m.SetTriangles(keep, s);
                }
                string path = $"{meshDir}/{charName}_{r.name}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(m, path);
                r.sharedMesh = m;
                Debug.Log($"SETUP strip head {charName}/{r.name}: removed {removed} triangles");
            }
        }
    }
}
