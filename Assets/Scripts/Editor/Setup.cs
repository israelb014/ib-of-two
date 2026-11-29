using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IBOfTwo.EditorTools
{
    /// One-shot project setup: settings, URP quality tiers, materials, character / weapon / prop prefabs and the animator.
    /// Everything it writes under Assets/Resources/Gen is regenerated, so it is git-ignored.
    public static class Setup
    {
        public const string Gen = "Assets/Resources/Gen";
        const string Mixamo = "Assets/ThirdParty/Mixamo";

        [MenuItem("IB of Two/Run Setup")]
        public static void Run()
        {
            TmpEssentials();
            Dirs();
            ProjectConfig.Apply();
            AssetDatabase.SaveAssets();
            Materials();
            AnimatorBuilder.Build();
            MaskBuilder.Build();
            Characters();
            Weapons();
            Props();
            ProjectConfig.Scene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("SETUP OK");
        }

        static void TmpEssentials()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) return;
            var pkg = Directory.GetFiles("Library/PackageCache", "TMP Essential Resources.unitypackage", SearchOption.AllDirectories).FirstOrDefault();
            if (pkg != null) { AssetDatabase.ImportPackage(pkg, false); AssetDatabase.Refresh(); Debug.Log("SETUP TMP essentials imported"); }
            else Debug.LogWarning("SETUP TMP essentials not found");
        }

        static void Dirs()
        {
            AssetDatabase.DeleteAsset(Gen + "/Characters");
            AssetDatabase.DeleteAsset(Gen + "/CharMat");
            AssetDatabase.DeleteAsset(Gen + "/CharMesh");
            foreach (var d in new[] { Gen, Gen + "/Mat", Gen + "/CharMesh", Gen + "/Masks", Gen + "/Characters", Gen + "/Weapons", Gen + "/Props", Gen + "/CharMat", "Assets/Settings", "Assets/Scenes" })
                if (!AssetDatabase.IsValidFolder(d)) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
        }

        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

        // ------------------------------------------------------------------ world materials
        static void Materials()
        {
            foreach (var dir in Directory.GetDirectories("Assets/ThirdParty/PolyHaven/Textures"))
            {
                string id = Path.GetFileName(dir);
                var m = MakeMat(Gen + "/Mat/" + id + ".mat");
                var diff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{id}_diff.jpg");
                var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{id}_nor_gl.jpg");
                var ao = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{id}_ao.jpg");
                var rough = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{id}_rough.jpg");
                m.SetTexture("_BaseMap", diff); m.mainTexture = diff;
                if (nor) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
                if (ao) { m.SetTexture("_OcclusionMap", ao); m.EnableKeyword("_OCCLUSIONMAP"); }
                float smooth = 1f - AverageGray(rough, 0.75f);
                bool metal = id.Contains("metal") || id.Contains("corrugated") || id.Contains("container") || id.Contains("grate");
                m.SetFloat("_Smoothness", Mathf.Clamp(smooth, 0.05f, 0.7f));
                m.SetFloat("_Metallic", metal ? 0.55f : 0f);
                EditorUtility.SetDirty(m);
            }
            Grime();
            Decals();
            AcousticCeiling();
            // Gun metals and helpers.
            Solid("gunmetal", new Color(0.2f, 0.2f, 0.21f), 0.6f, 0.85f);
            Solid("gunblack", new Color(0.09f, 0.09f, 0.095f), 0.4f, 0.4f);
            Solid("polymer", new Color(0.13f, 0.13f, 0.12f), 0.3f, 0f);
            Solid("tan", new Color(0.48f, 0.4f, 0.28f), 0.25f, 0f);
            Solid("gunwood", new Color(0.32f, 0.19f, 0.1f), 0.35f, 0f);
            Solid("glass", new Color(0.3f, 0.45f, 0.5f), 0.95f, 0.2f);
            Solid("rope", new Color(0.55f, 0.45f, 0.3f), 0.1f, 0f);
            Solid("hostage", new Color(0.7f, 0.68f, 0.6f), 0.2f, 0f);
            Solid("steel", new Color(0.55f, 0.56f, 0.58f), 0.6f, 0.9f);
            Solid("red", new Color(0.6f, 0.08f, 0.06f), 0.4f, 0f);
            var glass = Solid("darkglass", new Color(0.32f, 0.4f, 0.45f, 0.38f), 0.96f, 0.1f);
            glass.SetFloat("_Surface", 1); glass.SetFloat("_Blend", 0); glass.SetOverrideTag("RenderType", "Transparent");
            glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); glass.SetInt("_ZWrite", 0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); glass.renderQueue = 3000; EditorUtility.SetDirty(glass);
            Solid("water", new Color(0.04f, 0.07f, 0.08f), 0.93f, 0.2f);
            Solid("glassfacade", new Color(0.22f, 0.3f, 0.36f), 0.93f, 0.55f);
            Solid("lamp", new Color(1f, 0.9f, 0.7f), 0.5f, 0f, true);
            // Runtime templates (keep shaders + variants in the build).
            var lit = MakeMat(Gen + "/Mat/lit.mat"); lit.SetFloat("_Smoothness", 0.3f); EditorUtility.SetDirty(lit);
            var mask = MakeMat(Gen + "/Mat/mask.mat");
            mask.SetFloat("_AlphaClip", 1); mask.EnableKeyword("_ALPHATEST_ON"); mask.SetFloat("_Cutoff", 0.5f); mask.SetFloat("_Cull", 0);
            mask.EnableKeyword("_NORMALMAP");
            mask.EnableKeyword("_EMISSION"); mask.SetColor("_EmissionColor", Color.black); mask.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; EditorUtility.SetDirty(mask);
            FxMat("fx_add", "Universal Render Pipeline/Particles/Unlit", true);
            FxMat("fx_alpha", "Universal Render Pipeline/Particles/Unlit", false);
            var ul = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/unlit.mat");
            if (ul == null) { ul = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(ul, Gen + "/Mat/unlit.mat"); }
            // Skyboxes from Poly Haven HDRIs (rebuilt each run so retired skies don't ship).
            AssetDatabase.DeleteAsset(Gen + "/Sky");
            if (!AssetDatabase.IsValidFolder(Gen + "/Sky")) Directory.CreateDirectory(Gen + "/Sky");
            AssetDatabase.Refresh();
            foreach (var f in Directory.GetFiles("Assets/ThirdParty/PolyHaven/HDRI", "*_4k.hdr"))
            {
                var pano = AssetDatabase.LoadAssetAtPath<Texture2D>(f);
                if (pano == null) continue;
                string pid = Path.GetFileNameWithoutExtension(f).Replace("_4k", "");
                string ppath = Gen + "/Sky/" + pid + ".mat";
                var pm = AssetDatabase.LoadAssetAtPath<Material>(ppath);
                var psh = Shader.Find("Skybox/Panoramic");
                if (pm == null) { pm = new Material(psh); AssetDatabase.CreateAsset(pm, ppath); }
                pm.shader = psh;
                pm.SetTexture("_MainTex", pano); pm.SetFloat("_Mapping", 1); pm.SetFloat("_ImageType", 0); pm.SetFloat("_Exposure", 1f);
                EditorUtility.SetDirty(pm);
            }
            foreach (var f in Directory.GetFiles("Assets/ThirdParty/PolyHaven/HDRI", "*_2k.hdr"))
            {
                var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(f);
                if (cube == null) continue;
                string id = Path.GetFileNameWithoutExtension(f).Replace("_2k", "");
                string path = Gen + "/Sky/" + id + ".mat";
                var sm = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (sm == null) { sm = new Material(Shader.Find("Skybox/Cubemap")); AssetDatabase.CreateAsset(sm, path); }
                sm.SetTexture("_Tex", cube); sm.SetFloat("_Exposure", 1f);
                EditorUtility.SetDirty(sm);
            }
        }

        // ------------------------------------------------------------------ grime + decals (procedural textures)
        static Texture2D SaveTex(string name, Texture2D t, bool clamp, bool linear = false)
        {
            string dir = Gen + "/Tex"; if (!AssetDatabase.IsValidFolder(dir)) { Directory.CreateDirectory(dir); AssetDatabase.Refresh(); }
            string path = $"{dir}/{name}.png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; ti.sRGBTexture = !linear; ti.alphaIsTransparency = clamp;
            ti.maxTextureSize = 512; ti.mipmapEnabled = true;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// Tileable value noise (lattice wraps at 'cells').
        static float TileNoise(float x, float y, int cells, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi;
            float H(int a, int b) { a = ((a % cells) + cells) % cells; b = ((b % cells) + cells) % cells; return Mathf.Repeat(Mathf.Sin(a * 127.1f + b * 311.7f + seed * 74.7f) * 43758.5453f, 1f); }
            float u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(H(xi, yi), H(xi + 1, yi), u), Mathf.Lerp(H(xi, yi + 1), H(xi + 1, yi + 1), u), v);
        }

        static float Fbm(float u, float v, int baseCells, int oct, int seed)
        {
            float s = 0, a = 0.5f, norm = 0; int c = baseCells;
            for (int o = 0; o < oct; o++) { s += a * TileNoise(u * c, v * c, c, seed + o); norm += a; a *= 0.5f; c *= 2; }
            return s / norm;
        }

        static void Grime()
        {
            int n = 512; var t = new Texture2D(n, n, TextureFormat.RGBA32, true);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float f = Fbm(u, v, 4, 5, 3), spots = Fbm(u, v, 8, 3, 9);
                float g = 0.5f + (f - 0.5f) * 0.55f;
                if (spots > 0.62f) g -= (spots - 0.62f) * 0.9f;
                px[y * n + x] = new Color(g, g * 0.985f, g * 0.96f, 1);
            }
            t.SetPixels(px); t.Apply();
            var grunge = SaveTex("grunge", t, false);
            foreach (var dir in Directory.GetDirectories("Assets/ThirdParty/PolyHaven/Textures"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/" + Path.GetFileName(dir) + ".mat");
                if (m == null) continue;
                m.SetTexture("_DetailAlbedoMap", grunge);
                m.SetTextureScale("_DetailAlbedoMap", new Vector2(0.21f, 0.21f));
                m.SetFloat("_DetailAlbedoMapScale", 1f);
                m.EnableKeyword("_DETAIL_MULX2");
                EditorUtility.SetDirty(m);
            }
        }

        /// Suspended acoustic ceiling: 60 cm mineral tiles (fine fissured texture) in a dark T-bar grid; the texture spans 2x2 tiles.
        static void AcousticCeiling()
        {
            int n = 512; var c = new Texture2D(n, n, TextureFormat.RGBA32, true); var nm = new Texture2D(n, n, TextureFormat.RGBA32, true);
            var px = new Color[n * n]; var h = new float[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float tu = Mathf.Repeat(u * 2f, 1f), tv = Mathf.Repeat(v * 2f, 1f);
                float edge = Mathf.Min(Mathf.Min(tu, 1 - tu), Mathf.Min(tv, 1 - tv));
                bool bar = edge < 0.018f;
                float fis = Fbm(u * 2f, v * 2f, 32, 3, 77), pin = Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5f, 1f);
                float g = 0.86f + (fis - 0.5f) * 0.12f - (pin > 0.93f ? 0.12f : 0f);
                float stain = Fbm(u, v, 3, 3, 12); if (stain > 0.66f) g -= (stain - 0.66f) * 0.5f;
                Color col = bar ? new Color(0.78f, 0.78f, 0.76f) : new Color(g, g * 0.99f, g * 0.96f);
                px[y * n + x] = col; h[y * n + x] = bar ? 0f : (edge < 0.04f ? Mathf.InverseLerp(0.018f, 0.04f, edge) : 1f) - (pin > 0.93f ? 0.25f : 0f);
            }
            c.SetPixels(px); c.Apply();
            var np = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float l = h[y * n + (x + n - 1) % n], r = h[y * n + (x + 1) % n], d = h[((y + n - 1) % n) * n + x], uu = h[((y + 1) % n) * n + x];
                var v3 = new Vector3((l - r) * 3f, (d - uu) * 3f, 1f).normalized;
                np[y * n + x] = new Color(v3.x * 0.5f + 0.5f, v3.y * 0.5f + 0.5f, v3.z * 0.5f + 0.5f, 1);
            }
            nm.SetPixels(np); nm.Apply();
            var diff = SaveTex("acoustic_diff", c, false);
            var nor = SaveTex("acoustic_nor", nm, false, true);
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(nor)); ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport();
            var m = MakeMat(Gen + "/Mat/acoustic_ceiling.mat");
            m.SetTexture("_BaseMap", diff); m.mainTexture = diff; m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(nor))); m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", 0.12f); m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
        }

        static void Decals()
        {
            var shader = Shader.Find("Shader Graphs/Decal");
            if (shader == null) { Debug.LogWarning("SETUP decal shader missing"); return; }
            string dir = Gen + "/Decals"; if (!AssetDatabase.IsValidFolder(dir)) { Directory.CreateDirectory(dir); AssetDatabase.Refresh(); }
            int n = 256;
            void Make(string id, System.Func<float, float, Color> f)
            {
                var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var px = new Color[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = f(x / (float)(n - 1), y / (float)(n - 1));
                t.SetPixels(px); t.Apply();
                var tex = SaveTex("decal_" + id, t, true);
                string path = $"{dir}/{id}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                m.SetTexture("Base_Map", tex);
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
            }
            Color dirt = new Color(0.16f, 0.12f, 0.08f);
            Make("grime", (u, v) => { float edge = Mathf.SmoothStep(0, 1, Mathf.Min(u, 1 - u) * 6f); float a = Mathf.Pow(1f - v, 1.6f) * (0.45f + 0.55f * Fbm(u, v, 6, 4, 21)) * edge; return new Color(dirt.r, dirt.g, dirt.b, Mathf.Clamp01(a * 1.1f)); });
            Make("leak", (u, v) => { float col = Fbm(u, 0.3f, 10, 3, 5); float streak = Mathf.Clamp01((col - 0.45f) * 4f); float a = streak * v * v * Mathf.SmoothStep(0, 1, Mathf.Min(u, 1 - u) * 5f); return new Color(0.12f, 0.1f, 0.08f, a * 0.8f); });
            Make("stain", (u, v) => { float dx = u - 0.5f, dy = v - 0.5f; float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f + (Fbm(u, v, 5, 4, 33) - 0.5f) * 0.7f; float a = Mathf.Clamp01((1f - r) * 2.2f) * 0.8f; return new Color(0.08f, 0.07f, 0.06f, a); });
            Make("scorch", (u, v) => { float dx = u - 0.5f, dy = v - 0.5f; float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f + (Fbm(u, v, 6, 4, 44) - 0.5f) * 0.5f; float a = Mathf.Clamp01((1f - r) * 1.6f); return new Color(0.03f, 0.03f, 0.03f, a * 0.92f); });
            for (int k = 2; k <= 4; k++)
            {
                int sd = k * 17;
                float sx = 0.7f + k * 0.12f;
                Make("stain" + k, (u, v) => { float dx = (u - 0.5f) * sx, dy = (v - 0.5f) / sx; float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f + (Fbm(u, v, 4 + k, 4, 33 + sd) - 0.5f) * (0.6f + k * 0.12f); float a = Mathf.Clamp01((1f - r) * 2.4f) * (0.55f + 0.1f * k) * (0.7f + 0.3f * Fbm(u, v, 12, 2, sd)); return new Color(0.07f + 0.02f * k, 0.06f + 0.012f * k, 0.05f, a); });
            }
            Make("oil", (u, v) => { float dx = u - 0.5f, dy = v - 0.5f; float r = Mathf.Sqrt(dx * dx + dy * dy) * 2.2f + (Fbm(u, v, 3, 4, 91) - 0.5f) * 0.9f; float a = Mathf.Clamp01((1f - r) * 3f) * 0.85f; return new Color(0.02f, 0.02f, 0.025f, a); });
            Make("rust", (u, v) => { float col = Fbm(u, 0.2f, 14, 3, 66); float streak = Mathf.Clamp01((col - 0.5f) * 5f); float a = streak * Mathf.Pow(v, 1.5f) * Mathf.SmoothStep(0, 1, Mathf.Min(u, 1 - u) * 5f) * 0.75f; return new Color(0.42f, 0.2f, 0.08f, a); });
            Make("dirt", (u, v) => { float f = Fbm(u, v, 6, 5, 120); float dx = u - 0.5f, dy = v - 0.5f; float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f; float a = Mathf.Clamp01((f - 0.45f) * 3f) * Mathf.Clamp01((1f - r) * 2f) * 0.7f; return new Color(0.3f, 0.24f, 0.16f, a); });
            Make("crack2", (u, v) =>
            {
                float best = 1f;
                for (int k = 0; k < 9; k++)
                {
                    float ang = k * 0.7f + 1.1f;
                    Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), p = new Vector2(u - 0.5f, v - 0.5f) + new Vector2(Mathf.Sin(k * 3.1f), Mathf.Cos(k * 2.3f)) * 0.08f;
                    float along = Vector2.Dot(p, d); if (along < 0) continue;
                    float wob = (Fbm(along * 3f, k * 0.21f, 8, 3, 70 + k) - 0.5f) * 0.1f;
                    float dist = Mathf.Abs(p.x * d.y - p.y * d.x + wob), w = 0.008f * (1f - along * 1.9f);
                    if (w > 0) best = Mathf.Min(best, dist / w);
                }
                return new Color(0.04f, 0.04f, 0.035f, Mathf.Clamp01(1f - best) * 0.9f);
            });
            Make("crack", (u, v) =>
            {
                float best = 1f;
                for (int k = 0; k < 6; k++)
                {
                    float ang = k * 1.047f + 0.3f;
                    Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    Vector2 p = new Vector2(u - 0.5f, v - 0.5f);
                    float along = Vector2.Dot(p, d); if (along < 0) continue;
                    float wob = (Fbm(along * 2f, k * 0.17f, 6, 3, 50 + k) - 0.5f) * 0.12f;
                    float dist = Mathf.Abs(p.x * d.y - p.y * d.x + wob);
                    float w = 0.012f * (1f - along * 1.6f);
                    if (w > 0) best = Mathf.Min(best, dist / w);
                }
                float a = Mathf.Clamp01(1f - best) * Mathf.Clamp01(1f - Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f);
                return new Color(0.05f, 0.045f, 0.04f, a);
            });
        }

        static void FxMat(string id, string shader, bool additive)
        {
            string path = Gen + "/Mat/" + id + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find(shader);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
        }

        static Material Solid(string id, Color c, float smooth, float metal, bool emissive = false)
        {
            var m = MakeMat(Gen + "/Mat/" + id + ".mat");
            m.SetColor("_BaseColor", c); m.color = c;
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 3f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MakeMat(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = Lit;
            m.enableInstancing = true;
            return m;
        }

        static float AverageGray(Texture2D t, float fallback)
        {
            if (t == null) return fallback;
            var path = AssetDatabase.GetAssetPath(t);
            var bytes = File.ReadAllBytes(path);
            var tmp = new Texture2D(2, 2);
            if (!tmp.LoadImage(bytes)) return fallback;
            var px = tmp.GetPixels32(4 < tmp.mipmapCount ? 4 : 0);
            double sum = 0; int step = Mathf.Max(1, px.Length / 4096), n = 0;
            for (int i = 0; i < px.Length; i += step) { sum += px[i].r; n++; }
            Object.DestroyImmediate(tmp);
            return (float)(sum / n / 255.0);
        }

        // ------------------------------------------------------------------ characters
        static readonly string[] CharNames = { "IB", "Tsel", "Enemy_GasMask", "Enemy_Militia", "Enemy_Security", "Enemy_Thug", "Enemy_Suit", "Enemy_Heavy" };

        static void Characters()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorBuilder.Path);
            foreach (var n in CharNames)
            {
                string fbx = $"{Mixamo}/Characters/{n}.fbx";
                var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
                if (mi == null) { Debug.LogWarning("SETUP missing " + fbx); continue; }
                string texDir = $"{Mixamo}/Textures/{n}";
                if (!AssetDatabase.IsValidFolder(texDir))
                {
                    Directory.CreateDirectory(texDir); AssetDatabase.Refresh();
                    mi.ExtractTextures(texDir); AssetDatabase.Refresh();
                    AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
                }
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                var texs = Directory.GetFiles(texDir).Where(f => !f.EndsWith(".meta")).ToArray();
                // Mixamo "Ch_NN_body1/2" style materials map in sorted order onto texture tiles 1001, 1002...
                tileOf.Clear();
                AssignTiles(go, texs);
                if (n == "Enemy_Militia" && tileOf.ContainsKey("Ch_49_body1")) { tileOf["Ch_49_body1"] = 1002; tileOf["Ch_49_body2"] = 1001; }
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        mats[i] = CharMaterial(n, mats[i], texs);
                    r.sharedMaterials = mats;
                    r.updateWhenOffscreen = false;
                    r.skinnedMotionVectors = false;
                }
                if (n == "IB" || n == "Tsel") MaskBuilder.StripHead(go, Gen + "/CharMesh", n);
                var anim = go.GetComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                PrefabUtility.SaveAsPrefabAsset(go, $"{Gen}/Characters/{n}.prefab");
                Object.DestroyImmediate(go);
                Debug.Log("SETUP character " + n);
            }
        }

        /// Picks, for every "body" material, the texture tile whose pixels are actually covered by that submesh's UVs.
        static void AssignTiles(GameObject go, string[] texs)
        {
            var tiles = texs.Where(f => f.ToLowerInvariant().EndsWith("_diffuse.png")).OrderBy(f => f).ToList();
            var imgs = new List<Texture2D>();
            foreach (var f in tiles) { var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(f)); imgs.Add(t); }
            var used = new HashSet<int>();
            var subs = new List<(string mat, List<Vector2> uvs)>();
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = r.sharedMesh; var uv = mesh.uv;
                for (int sIdx = 0; sIdx < mesh.subMeshCount && sIdx < r.sharedMaterials.Length; sIdx++)
                {
                    var m = r.sharedMaterials[sIdx];
                    if (m == null || !BodyRx.IsMatch(m.name)) continue;
                    var tri = mesh.GetTriangles(sIdx); var pts = new List<Vector2>();
                    for (int i = 0; i + 2 < tri.Length; i += Mathf.Max(3, tri.Length / 600 * 3)) pts.Add((uv[tri[i]] + uv[tri[i + 1]] + uv[tri[i + 2]]) / 3f);
                    subs.Add((m.name, pts));
                }
            }
            foreach (var (mat, pts) in subs.OrderByDescending(x => x.uvs.Count))
            {
                if (tileOf.ContainsKey(mat)) continue;
                int best = -1; float bestScore = float.MaxValue;
                for (int k = 0; k < imgs.Count; k++)
                {
                    if (used.Contains(k)) continue;
                    int empty = 0;
                    foreach (var p in pts)
                    {
                        var c = imgs[k].GetPixelBilinear(p.x, p.y);
                        if (c.a < 0.5f || c.r + c.g + c.b < 0.03f) empty++;
                    }
                    float score = empty / (float)Mathf.Max(1, pts.Count);
                    if (score < bestScore) { bestScore = score; best = k; }
                }
                if (best < 0) continue;
                used.Add(best);
                var tm = System.Text.RegularExpressions.Regex.Match(Path.GetFileName(tiles[best]), @"_(\d{4})_");
                tileOf[mat] = tm.Success ? int.Parse(tm.Groups[1].Value) : 1001;
                Debug.Log($"SETUP tile {mat} -> {tileOf[mat]} (empty {bestScore:P0})");
            }
            foreach (var t in imgs) Object.DestroyImmediate(t);
        }

        static readonly System.Text.RegularExpressions.Regex BodyRx = new System.Text.RegularExpressions.Regex(@"^Ch_?(\d+)_body(\d*)$");
        static readonly Dictionary<string, int> tileOf = new Dictionary<string, int>();

        static Material CharMaterial(string charName, Material src, string[] texs)
        {
            string mname = src != null ? src.name : "mat";
            string path = $"{Gen}/CharMat/{charName}_{mname.Replace(':', '_').Replace('/', '_')}.mat";
            var m = MakeMat(path);
            // Mixamo exports name textures after the material (e.g. VanguardBodyMat -> vanguard_diffuse.png).
            string Find(params string[] keys)
            {
                string baseKey = mname.ToLowerInvariant().Replace("_mat", "").Replace("mat", "").Replace("_", "");
                foreach (var f in texs)
                {
                    string fn = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                    string flat = fn.Replace("_", "");
                    if (!keys.Any(k => fn.Contains(k))) continue;
                    if (flat.Contains(baseKey) || baseKey.Contains(flat.Split(new[] { "diffuse", "normal", "specular", "gloss", "albedo", "basecolor", "color" }, System.StringSplitOptions.None)[0]) ) return f;
                }
                // Fallback: single-material characters.
                var any = texs.Where(f => keys.Any(k => Path.GetFileNameWithoutExtension(f).ToLowerInvariant().Contains(k))).ToArray();
                return any.Length == 1 ? any[0] : null;
            }
            Texture2D T(string f) => f == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(f);
            Texture2D diff = null, nor = null;
            if (src != null)
            {
                foreach (var prop in new[] { "_MainTex", "_BaseMap", "_BaseColorMap" }) if (diff == null && src.HasProperty(prop)) diff = src.GetTexture(prop) as Texture2D;
                foreach (var prop in new[] { "_BumpMap", "_NormalMap" }) if (nor == null && src.HasProperty(prop)) nor = src.GetTexture(prop) as Texture2D;
            }
            // Mixamo "ChNN_body", "ChNN_body1"... use UDIM-style tiles ChNN_1001, ChNN_1002...
            var mm = BodyRx.Match(mname);
            if (mm.Success && tileOf.TryGetValue(mname, out int tile))
            {
                string pre = $"ch{mm.Groups[1].Value}_{tile}_";
                string F(string suf) => texs.FirstOrDefault(f => Path.GetFileName(f).ToLowerInvariant().StartsWith(pre) && Path.GetFileNameWithoutExtension(f).ToLowerInvariant().EndsWith(suf));
                if (diff == null) diff = T(F("diffuse"));
                if (nor == null) nor = T(F("normal"));
            }
            if (diff == null) diff = T(Find("diffuse", "albedo", "basecolor", "_color"));
            if (nor == null) nor = T(Find("normal"));
            if (nor != null)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(nor));
                if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            }
            if (diff == null && src != null && src.mainTexture is Texture2D mt) diff = mt;
            if (diff) { m.SetTexture("_BaseMap", diff); m.mainTexture = diff; }
            m.SetColor("_BaseColor", diff ? Color.white : (src != null ? src.color : Color.gray));
            if (nor) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
            bool visor = mname.ToLowerInvariant().Contains("visor") || mname.ToLowerInvariant().Contains("glass") || mname.ToLowerInvariant().Contains("spec");
            m.SetFloat("_Smoothness", visor ? 0.85f : 0.32f);
            m.SetFloat("_Metallic", visor ? 0.4f : 0f);
            bool transparentish = mname.ToLowerInvariant().Contains("lash") || mname.ToLowerInvariant().Contains("brow") || mname.ToLowerInvariant().Contains("hair");
            if (transparentish)
            {
                m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.4f);
            }
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ weapons
        class GunSpec { public string model, src; public float length; public bool twoHanded; public bool polyhaven; }

        public static void WeaponsOnly() { Weapons(); AssetDatabase.SaveAssets(); }

        static void Weapons()
        {
            var specs = new List<GunSpec>();
            // model, length (m), two-handed — mirrors WeaponData.All
            var table = new (string, float, bool)[] { ("Pistol_5", 0.21f, false), ("Pistol_4", 0.27f, false), ("SubmachineGun_5", 0.62f, true), ("SubmachineGun_3", 0.58f, true),
                ("AssaultRifle2_1", 0.86f, true), ("AssaultRifle_2", 0.88f, true), ("Bullpup_1", 0.72f, true), ("Shotgun_2", 1.0f, true), ("Shotgun_1", 0.98f, true),
                ("AssaultRifle2_4", 1.02f, true), ("SniperRifle_1", 1.15f, true), ("SniperRifle_4", 1.12f, true) };
            foreach (var (m, len, two) in table)
                specs.Add(new GunSpec { model = m, src = $"Assets/ThirdParty/Weapons/Quaternius/{m}.fbx", length = len, twoHanded = two });
            if (System.Environment.GetCommandLineArgs().Contains("-allguns"))
                foreach (var f in Directory.GetFiles("Assets/ThirdParty/Weapons/Quaternius", "*.fbx"))
                {
                    string m = Path.GetFileNameWithoutExtension(f);
                    bool pistol = m.StartsWith("Pistol") || m.StartsWith("Revolver");
                    specs.Add(new GunSpec { model = m, src = f, length = pistol ? 0.25f : m.StartsWith("Sub") ? 0.6f : m.StartsWith("Sniper") ? 1.15f : 0.95f, twoHanded = !pistol });
                }
            var silencer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Weapons/Quaternius/Accessories/Silencer_1.fbx");
            var scope = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Weapons/Quaternius/Accessories/Scope_2.fbx");
            foreach (var s in specs.GroupBy(x => x.model).Select(g => g.First()))
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(s.src);
                if (model == null) { Debug.LogWarning("SETUP missing gun " + s.src); continue; }
                var root = new GameObject(s.model);
                var inst = (GameObject)Object.Instantiate(model);
                inst.name = "Mesh";
                ReMaterial(inst);
                // Find barrel axis from mesh vertices in root space.
                var verts = new List<Vector3>();
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                    foreach (var v in mf.sharedMesh.vertices) verts.Add(mf.transform.TransformPoint(v));
                var b = new Bounds(verts[0], Vector3.zero); foreach (var v in verts) b.Encapsulate(v);
                int axis = b.size.x >= b.size.y && b.size.x >= b.size.z ? 0 : b.size.z >= b.size.y ? 2 : 1;
                int upAxis = axis == 1 ? 2 : (b.size.y >= (axis == 0 ? b.size.z : b.size.x) ? 1 : (axis == 0 ? 2 : 0));
                // Muzzle end: the end whose last 8% slice has the smaller cross-section height.
                float min = b.min[axis], max = b.max[axis], len = max - min;
                float hMin = Spread(verts, axis, upAxis, min, min + len * 0.08f), hMax = Spread(verts, axis, upAxis, max - len * 0.08f, max);
                float dirSign = hMax < hMin ? 1 : -1; // +axis is forward when the max end is thinner
                // Up direction: grip hangs down -> more vertex mass far from the barrel line on the "down" side.
                Vector3 fwd = Vector3.zero; fwd[axis] = dirSign;
                Vector3 up = Vector3.zero; up[upAxis] = 1;
                float barrelLine = Median(verts.Select(v => v[upAxis]).ToList());
                float above = verts.Count(v => v[upAxis] > barrelLine + b.size[upAxis] * 0.25f), below = verts.Count(v => v[upAxis] < barrelLine - b.size[upAxis] * 0.25f);
                if (above > below) up = -up;
                var rot = Quaternion.Inverse(Quaternion.LookRotation(fwd, up));
                inst.transform.SetParent(root.transform, false);
                inst.transform.localRotation = rot * inst.transform.localRotation;
                inst.transform.localPosition = rot * inst.transform.localPosition;
                float scale = s.length / len;
                inst.transform.localScale *= scale;
                inst.transform.localPosition *= scale;
                // Recompute bounds in root space (forward = +Z, up = +Y).
                var rb = new Bounds(); bool first = true;
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) { if (first) { rb = r.bounds; first = false; } else rb.Encapsulate(r.bounds); }
                // Handle (right hand) at 30% from the rear for long guns, 25% for pistols, slightly below the barrel line.
                float rear = rb.min.z, front = rb.max.z, L = front - rear;
                Vector3 handle = new Vector3(0, rb.center.y - rb.size.y * 0.12f, rear + L * (s.twoHanded ? 0.3f : 0.3f));
                inst.transform.localPosition -= handle; // origin at the handle
                rb.center -= handle;
                AddPoint(root, "Handle", Vector3.zero);
                AddPoint(root, "Muzzle", new Vector3(0, rb.max.y - rb.size.y * (s.twoHanded ? 0.3f : 0.2f), rb.max.z));
                AddPoint(root, "Grip", s.twoHanded ? GripPoint(inst, s.model, rb) : new Vector3(-0.03f, -0.03f, 0.02f));
                if (silencer && !s.model.StartsWith("Shotgun"))
                {
                    var sil = Object.Instantiate(silencer); sil.name = "Silencer"; ReMaterial(sil);
                    FitAttachment(sil, root.transform, new Vector3(0, rb.max.y - rb.size.y * (s.twoHanded ? 0.3f : 0.2f), rb.max.z), s.twoHanded ? 0.22f : 0.14f, true);
                    sil.SetActive(false);
                }
                if (scope && s.twoHanded)
                {
                    var sc = Object.Instantiate(scope); sc.name = "Scope"; ReMaterial(sc);
                    FitAttachment(sc, root.transform, new Vector3(0, rb.max.y + 0.03f, rb.min.z + L * 0.42f), 0.22f, false);
                    sc.SetActive(false);
                }
                if (s.model == "AssaultRifle2_4")
                {
                    var poly = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/polymer.mat"); var gmet = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/gunmetal.mat");
                    Part(root.transform, "BoxMag", new Vector3(-0.025f, -0.08f, 0.06f), new Vector3(0.09f, 0.11f, 0.13f), poly);
                    Part(root.transform, "Belt", new Vector3(0.02f, -0.015f, 0.06f), new Vector3(0.05f, 0.02f, 0.08f), gmet);
                    Part(root.transform, "BipodL", new Vector3(-0.02f, -0.035f, rb.min.z + L * 0.74f), new Vector3(0.012f, 0.012f, 0.2f), gmet).transform.localRotation = Quaternion.Euler(-8f, -4f, 0);
                    Part(root.transform, "BipodR", new Vector3(0.02f, -0.035f, rb.min.z + L * 0.74f), new Vector3(0.012f, 0.012f, 0.2f), gmet).transform.localRotation = Quaternion.Euler(-8f, 4f, 0);
                }
                var fs = GameObject.CreatePrimitive(PrimitiveType.Cube); fs.name = "FrontShield";
                Object.DestroyImmediate(fs.GetComponent<Collider>());
                fs.transform.SetParent(root.transform, false);
                fs.transform.localPosition = new Vector3(0, 0.02f, s.twoHanded ? L * 0.45f : 0.12f);
                fs.transform.localScale = s.twoHanded ? new Vector3(0.32f, 0.26f, 0.012f) : new Vector3(0.18f, 0.16f, 0.01f);
                fs.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/steel.mat");
                fs.SetActive(false);
                foreach (var c in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
                PrefabUtility.SaveAsPrefabAsset(root, $"{Gen}/Weapons/{s.model}.prefab");
                Object.DestroyImmediate(root);
            }
            Debug.Log("SETUP weapons " + specs.Count);
        }

        /// Support-hand point per model: on the underside of the handguard / pump / foregrip at a model-specific length.
        static readonly Dictionary<string, float> GripFrac = new Dictionary<string, float>
        {
            { "AssaultRifle2_1", 0.63f }, { "AssaultRifle_2", 0.6f }, { "SubmachineGun_5", 0.63f }, { "SubmachineGun_3", 0.66f }, { "Bullpup_1", 0.8f },
            { "Shotgun_2", 0.62f }, { "Shotgun_1", 0.63f }, { "AssaultRifle2_4", 0.62f }, { "SniperRifle_1", 0.56f }, { "SniperRifle_4", 0.58f },
        };

        static Vector3 GripPoint(GameObject inst, string model, Bounds rb)
        {
            float f = GripFrac.TryGetValue(model, out var v) ? v : 0.64f;
            float z = rb.min.z + rb.size.z * f;
            float minY = float.MaxValue, maxY = float.MinValue;
            var root = inst.transform.parent;
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                foreach (var vert in mf.sharedMesh.vertices)
                {
                    var p = root.InverseTransformPoint(mf.transform.TransformPoint(vert));
                    if (Mathf.Abs(p.z - z) > 0.03f) continue;
                    minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                }
            if (minY == float.MaxValue) return new Vector3(0, -0.02f, z);
            // Don't grab the bottom of a long magazine or vertical grip: stay within 7 cm under the top of the slice.
            float y = Mathf.Max(minY, maxY - 0.075f);
            return new Vector3(0, y, z);
        }

        static GameObject Part(Transform parent, string n, Vector3 pos, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static void FitAttachment(GameObject att, Transform parent, Vector3 at, float length, bool alongFront)
        {
            att.transform.SetParent(parent, false);
            var verts = new List<Vector3>();
            foreach (var mf in att.GetComponentsInChildren<MeshFilter>()) foreach (var v in mf.sharedMesh.vertices) verts.Add(att.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
            if (verts.Count == 0) return;
            var b = new Bounds(verts[0], Vector3.zero); foreach (var v in verts) b.Encapsulate(v);
            int axis = b.size.x >= b.size.y && b.size.x >= b.size.z ? 0 : b.size.z >= b.size.y ? 2 : 1;
            Vector3 f = Vector3.zero; f[axis] = 1;
            att.transform.localRotation = Quaternion.FromToRotation(f, Vector3.forward);
            float scale = length / b.size[axis];
            att.transform.localScale = Vector3.one * scale;
            Vector3 c = att.transform.localRotation * (b.center * scale);
            att.transform.localPosition = at - c + (alongFront ? Vector3.forward * length * 0.5f : Vector3.zero);
        }

        static float Spread(List<Vector3> v, int axis, int up, float a, float b)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var p in v) if (p[axis] >= a && p[axis] <= b) { lo = Mathf.Min(lo, p[up]); hi = Mathf.Max(hi, p[up]); }
            return hi > lo ? hi - lo : 0f;
        }

        static float Median(List<float> l) { l.Sort(); return l.Count == 0 ? 0 : l[l.Count / 2]; }

        static void AddPoint(GameObject root, string n, Vector3 p) { var t = new GameObject(n).transform; t.SetParent(root.transform, false); t.localPosition = p; }

        static void ReMaterial(GameObject go)
        {
            var gm = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/gunmetal.mat");
            var gb = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/gunblack.mat");
            var poly = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/polymer.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/gunwood.mat");
            var glass = AssetDatabase.LoadAssetAtPath<Material>(Gen + "/Mat/darkglass.mat");
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] ? mats[i].name.ToLowerInvariant() : "";
                    mats[i] = n.Contains("wood") ? wood : n.Contains("glass") || n.Contains("lens") ? glass : n.Contains("black2") ? poly : n.Contains("black") ? gb : gm;
                }
                r.sharedMaterials = mats;
            }
        }

        // ------------------------------------------------------------------ props
        static void Props()
        {
            foreach (var f in Directory.GetFiles("Assets/ThirdParty/PolyHaven/Models", "*.fbx", SearchOption.AllDirectories))
                if (AssetImporter.GetAtPath(f) is ModelImporter pm && !pm.bakeAxisConversion) { pm.bakeAxisConversion = true; pm.SaveAndReimport(); }
            foreach (var dir in Directory.GetDirectories("Assets/ThirdParty/PolyHaven/Models"))
            {
                string id = Path.GetFileName(dir);
                var fbx = Directory.GetFiles(dir, "*.fbx").FirstOrDefault();
                if (fbx == null) continue;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (model == null) continue;
                var inner = (GameObject)Object.Instantiate(model);
                inner.name = "mesh";
                // Wrap: the FBX root carries the axis rotation, and Instantiate(prefab, pos, rot) would overwrite it.
                var go = new GameObject(id);
                inner.transform.SetParent(go.transform, true);
                var texs = Directory.Exists(dir + "/textures") ? Directory.GetFiles(dir + "/textures").Where(f => !f.EndsWith(".meta")).ToArray() : new string[0];
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = PropMaterial(id, mats[i], texs);
                    r.sharedMaterials = mats;
                }
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = go.transform.InverseTransformPoint(b.center);
                    var sz = go.transform.InverseTransformVector(b.size);
                    bc.size = new Vector3(Mathf.Abs(sz.x), Mathf.Abs(sz.y), Mathf.Abs(sz.z));
                }
                PrefabUtility.SaveAsPrefabAsset(go, $"{Gen}/Props/{id}.prefab");
                Object.DestroyImmediate(go);
            }
            Debug.Log("SETUP props done");
        }

        static Material PropMaterial(string id, Material src, string[] texs)
        {
            string mname = src ? src.name : id;
            string path = $"{Gen}/Props/{id}_{mname.Replace(':', '_').Replace('/', '_').Replace(' ', '_')}.mat";
            var m = MakeMat(path);
            string key = mname.ToLowerInvariant();
            string Pick(params string[] suffix)
            {
                // Prefer textures that share the material's name, otherwise any with the suffix.
                var cands = texs.Where(f => suffix.Any(s => Path.GetFileName(f).ToLowerInvariant().Contains(s))).ToList();
                var named = cands.FirstOrDefault(f => Path.GetFileName(f).ToLowerInvariant().StartsWith(key));
                return named ?? cands.OrderBy(f => f.Length).FirstOrDefault();
            }
            Texture2D T(string f) => f == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(f);
            var diff = T(Pick("_diff")); var nor = T(Pick("_nor_gl")); var rough = T(Pick("_rough"));
            var metal = T(Pick("_metal"));
            if (diff) { m.SetTexture("_BaseMap", diff); m.mainTexture = diff; m.SetColor("_BaseColor", Color.white); }
            else if (src) m.SetColor("_BaseColor", src.color);
            if (nor) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Smoothness", rough != null && rough.name.EndsWith("jpg") ? 1f - AverageGray(rough, 0.6f) : 0.3f);
            m.SetFloat("_Metallic", metal ? 0.6f : 0f);
            var alpha = T(Pick("_alpha", "_opacity"));
            if (alpha != null || key.Contains("leaf") || key.Contains("leaves") || key.Contains("fence"))
            {
                m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.45f);
                m.SetFloat("_Cull", 0);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
