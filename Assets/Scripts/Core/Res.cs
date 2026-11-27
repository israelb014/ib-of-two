using System.Collections.Generic;
using UnityEngine;

namespace IBOfTwo
{
    /// Cached Resources access. Generated prefabs live in Resources/Gen (created by the editor setup step).
    public static class Res
    {
        static readonly Dictionary<string, Object> cache = new Dictionary<string, Object>();
        static readonly Dictionary<string, AudioClip[]> clipSets = new Dictionary<string, AudioClip[]>();

        public static T Load<T>(string path) where T : Object
        {
            if (cache.TryGetValue(path, out var o)) return o as T;
            var r = Resources.Load<T>(path);
            cache[path] = r;
            if (r == null) Debug.LogWarning("Missing resource: " + path);
            return r;
        }

        public static GameObject Spawn(string path, Vector3 pos, Quaternion rot, Transform parent = null)
        {
            var p = Load<GameObject>(path);
            if (p == null) return null;
            return Object.Instantiate(p, pos, rot, parent);
        }

        /// All clips whose name starts with prefix in Resources/Audio/<folder>.
        public static AudioClip[] Clips(string folder, string prefix)
        {
            string key = folder + "/" + prefix;
            if (clipSets.TryGetValue(key, out var set)) return set;
            var all = Resources.LoadAll<AudioClip>("Audio/" + folder);
            var list = new List<AudioClip>();
            foreach (var c in all) if (c.name.StartsWith(prefix)) list.Add(c);
            set = list.ToArray();
            clipSets[key] = set;
            return set;
        }

        public static AudioClip Clip(string folder, string prefix)
        {
            var s = Clips(folder, prefix);
            return s.Length == 0 ? null : s[Random.Range(0, s.Length)];
        }

        static Material litTemplate;
        public static Material Lit(Color c, float smooth = 0.3f, float metal = 0f)
        {
            if (litTemplate == null) litTemplate = Load<Material>("Gen/Mat/lit");
            var m = new Material(litTemplate) { color = c };
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            return m;
        }

        static readonly Dictionary<string, Material> unlitCache = new Dictionary<string, Material>();
        public static Material Unlit(Color c, bool additive = false)
        {
            string key = c.ToString() + additive;
            if (unlitCache.TryGetValue(key, out var m) && m) return m;
            m = new Material(Load<Material>(additive ? "Gen/Mat/fx_add" : "Gen/Mat/unlit")) { color = c };
            if (additive)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = 3100;
                m.SetColor("_BaseColor", c);
            }
            unlitCache[key] = m;
            return m;
        }

        /// Poly Haven based world material created by the editor step (Resources/Gen/Mat/<id>).
        public static Material Mat(string id)
        {
            var m = Load<Material>("Gen/Mat/" + id);
            return m != null ? m : Lit(Color.gray);
        }
    }
}
