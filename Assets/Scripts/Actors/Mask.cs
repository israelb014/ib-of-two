using UnityEngine;

namespace IBOfTwo
{
    /// Procedural face mask: a curved shell on the head bone with a painted texture (10 designs, colours, overlay patterns).
    public static class Mask
    {
        public static readonly string[] Designs = { "הוקי", "גולגולת", "שד", "שבטי", "דגל", "הסוואה", "נמר", "חיוך", "דיגיטלי", "שריון" };
        public static readonly string[] Patterns = { "ללא", "שריטות", "פסים", "נקודות", "צלב", "התזה" };
        public static readonly Color[] Palette =
        {
            new Color(0.92f, 0.92f, 0.88f), new Color(0.12f, 0.12f, 0.12f), new Color(0.75f, 0.1f, 0.08f), new Color(0.85f, 0.6f, 0.15f),
            new Color(0.2f, 0.35f, 0.75f), new Color(0.3f, 0.42f, 0.22f), new Color(0.55f, 0.45f, 0.3f), new Color(0.9f, 0.85f, 0.2f),
            new Color(0.55f, 0.15f, 0.6f), new Color(0.15f, 0.6f, 0.6f), new Color(0.6f, 0.6f, 0.62f), new Color(0.95f, 0.45f, 0.6f)
        };
        static Mesh shell;

        public static GameObject Attach(Soldier s, MaskState st)
        {
            var head = s.rig != null ? s.rig.head : null;
            if (head == null) return null;
            if (s.rig.maskRoot != null) Object.Destroy(s.rig.maskRoot.gameObject);
            var go = new GameObject("Mask");
            var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = Shell();
            var mr = go.AddComponent<MeshRenderer>();
            var mat = new Material(Res.Load<Material>("Gen/Mat/mask"));
            var tex = Paint(st, 256);
            mat.SetTexture("_BaseMap", tex); mat.mainTexture = tex;
            mat.SetFloat("_AlphaClip", 1); mat.EnableKeyword("_ALPHATEST_ON"); mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_Smoothness", 0.45f); mat.SetFloat("_Cull", 0);
            mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", Color.black);
            mr.sharedMaterial = mat;
            // Place in front of the face in bind pose, then follow the head bone.
            float sc = s.profile.scale;
            var t = s.transform;
            go.transform.position = head.position + t.forward * 0.115f * sc + t.up * 0.075f * sc;
            go.transform.rotation = t.rotation;
            go.transform.localScale = Vector3.one * sc * 1.18f;
            go.transform.SetParent(head, true);
            s.rig.maskRoot = go.transform;
            return go;
        }

        public static Mesh Shell()
        {
            if (shell != null) return shell;
            int cols = 20, rows = 16;
            float w = 0.105f, h = 0.15f, d = 0.07f;
            var v = new Vector3[(cols + 1) * (rows + 1)]; var uv = new Vector2[v.Length];
            for (int y = 0; y <= rows; y++) for (int x = 0; x <= cols; x++)
            {
                float u = x / (float)cols, vv = y / (float)rows;
                float a = Mathf.Lerp(-1.25f, 1.25f, u);              // around the face
                float b = Mathf.Lerp(-1.0f, 1.05f, vv);              // chin to forehead
                float rx = w * Mathf.Cos(b * 0.75f) * (1f - 0.12f * Mathf.Max(0, -b));
                Vector3 p = new Vector3(Mathf.Sin(a) * rx, b * h * 0.95f, Mathf.Cos(a) * d * Mathf.Cos(b * 0.6f) - d * 0.55f);
                v[y * (cols + 1) + x] = p; uv[y * (cols + 1) + x] = new Vector2(u, vv);
            }
            var tri = new int[cols * rows * 6]; int k = 0;
            for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++)
            {
                int i = y * (cols + 1) + x;
                tri[k++] = i; tri[k++] = i + cols + 1; tri[k++] = i + 1;
                tri[k++] = i + 1; tri[k++] = i + cols + 1; tri[k++] = i + cols + 2;
            }
            shell = new Mesh { vertices = v, uv = uv, triangles = tri, name = "MaskShell" };
            shell.RecalculateNormals(); shell.RecalculateBounds();
            return shell;
        }

        public static Texture2D Paint(MaskState st, int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];
            Color a = st.primary, b = st.secondary;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                Color c = Design(st.design, u, v, a, b);
                c = Overlay(st.pattern, u, v, c, b);
                // Eye holes and breathing vents.
                float e1 = Ell(u, v, 0.36f, 0.6f, 0.075f, 0.05f), e2 = Ell(u, v, 0.64f, 0.6f, 0.075f, 0.05f);
                if (e1 < 1f || e2 < 1f) c.a = 0;
                else if (e1 < 1.35f || e2 < 1.35f) c = Color.Lerp(c, Color.black, 0.75f);
                // Fade the edge a little darker for depth.
                float edge = Mathf.Min(u, 1 - u, v, 1 - v);
                if (edge < 0.04f) c = Color.Lerp(c, c * 0.6f, 1 - edge / 0.04f);
                if (c.a > 0) c.a = 1;
                px[y * size + x] = c;
            }
            t.SetPixels(px); t.Apply(true);
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        static float Ell(float u, float v, float cx, float cy, float rx, float ry) { float dx = (u - cx) / rx, dy = (v - cy) / ry; return dx * dx + dy * dy; }

        static Color Design(int d, float u, float v, Color a, Color b)
        {
            float cx = u - 0.5f;
            switch (d)
            {
                case 1: // skull
                    {
                        if (Ell(u, v, 0.36f, 0.6f, 0.13f, 0.1f) < 1 || Ell(u, v, 0.64f, 0.6f, 0.13f, 0.1f) < 1) return b;
                        if (v > 0.38f && v < 0.48f && Mathf.Abs(cx) < (0.48f - v) * 0.6f) return b;
                        if (v > 0.14f && v < 0.3f && Mathf.Abs(cx) < 0.2f) return (Mathf.Repeat(u * 18f, 1f) < 0.12f || Mathf.Abs(v - 0.22f) < 0.008f) ? b : a;
                        return a;
                    }
                case 2: // demon
                    {
                        if (v > 0.66f && v < 0.74f && Mathf.Abs(Mathf.Abs(cx) - 0.12f - (v - 0.66f) * 1.5f) < 0.04f) return b;
                        if (v < 0.32f && v > 0.16f && Mathf.Abs(cx) < 0.18f && Mathf.Repeat(u * 9f, 1f) < 0.5f && v > 0.32f - (0.18f - Mathf.Abs(cx))) return Color.white;
                        if (v < 0.2f) return Color.Lerp(a, b, 0.5f);
                        return Mathf.Abs(cx) > 0.3f ? Color.Lerp(a, b, 0.3f) : a;
                    }
                case 3: // tribal
                    {
                        float s = Mathf.Sin(v * 22f + Mathf.Abs(cx) * 30f) + Mathf.Sin(Mathf.Abs(cx) * 14f - v * 6f);
                        return s > 1.0f ? b : a;
                    }
                case 4: // flag stripes
                    return v > 0.66f ? a : v > 0.33f ? Color.Lerp(a, Color.white, 0.75f) : b;
                case 5: // camo
                    {
                        float n = Mathf.PerlinNoise(u * 5f, v * 5f) + 0.5f * Mathf.PerlinNoise(u * 11f + 3, v * 11f + 7);
                        return n > 0.95f ? b : n > 0.7f ? Color.Lerp(a, b, 0.5f) : a;
                    }
                case 6: // tiger
                    {
                        float s = Mathf.Sin(v * 26f + Mathf.Sin(u * 8f) * 2f) * (1f - Mathf.Abs(cx) * 0.6f);
                        return s > 0.55f && Mathf.Abs(cx) > 0.05f ? b : a;
                    }
                case 7: // grin
                    {
                        float smile = 0.28f + cx * cx * 1.6f;
                        if (Mathf.Abs(v - smile) < 0.025f && Mathf.Abs(cx) < 0.3f) return b;
                        if (Mathf.Abs(v - smile) < 0.06f && Mathf.Abs(cx) < 0.3f && Mathf.Repeat(u * 22f, 1f) < 0.15f) return b;
                        if (Mathf.Abs(cx) < 0.012f && v > 0.7f) return b;
                        return a;
                    }
                case 8: // digital
                    {
                        int gx = Mathf.FloorToInt(u * 24), gy = Mathf.FloorToInt(v * 24);
                        float h = Mathf.Repeat(Mathf.Sin(gx * 12.9898f + gy * 78.233f) * 43758.5453f, 1f);
                        return h > 0.72f ? b : h > 0.5f ? Color.Lerp(a, b, 0.45f) : a;
                    }
                case 9: // armor split
                    {
                        if (Mathf.Abs(cx + (v - 0.5f) * 0.4f) < 0.02f) return Color.Lerp(b, Color.black, 0.4f);
                        bool left = cx + (v - 0.5f) * 0.4f < 0;
                        Color c = left ? a : b;
                        float rv = Mathf.Repeat(v * 8f, 1f), ru = Mathf.Repeat(u * 8f, 1f);
                        if (Mathf.Abs(rv - 0.5f) < 0.06f && Mathf.Abs(ru - 0.5f) < 0.06f && (Mathf.Abs(cx) > 0.3f)) return Color.gray;
                        return c;
                    }
                default: // hockey with vents
                    {
                        if (v < 0.4f && v > 0.18f && Mathf.Abs(cx) < 0.18f && Mathf.Repeat(u * 10f, 1f) < 0.25f && Mathf.Repeat(v * 12f, 1f) < 0.35f) return b;
                        if (Mathf.Abs(cx) < 0.015f && v > 0.72f) return b;
                        return a;
                    }
            }
        }

        static Color Overlay(int p, float u, float v, Color c, Color b)
        {
            switch (p)
            {
                case 1: { float s = Mathf.Abs(Mathf.Sin(u * 40f + v * 13f) * Mathf.Sin(v * 3f + u * 7f)); return s > 0.985f ? Color.Lerp(c, Color.white, 0.4f) : c; }
                case 2: return Mathf.Repeat(u * 6f + v * 6f, 1f) < 0.12f ? Color.Lerp(c, b, 0.8f) : c;
                case 3: return Ell(Mathf.Repeat(u * 10f, 1f), Mathf.Repeat(v * 10f, 1f), 0.5f, 0.5f, 0.18f, 0.18f) < 1 ? Color.Lerp(c, b, 0.7f) : c;
                case 4: return Mathf.Abs(u - 0.5f) < 0.025f || Mathf.Abs(v - 0.45f) < 0.025f ? Color.Lerp(c, b, 0.85f) : c;
                case 5: return Mathf.PerlinNoise(u * 18f, v * 18f) > 0.78f ? Color.Lerp(c, new Color(0.5f, 0.03f, 0.02f), 0.85f) : c;
            }
            return c;
        }
    }
}
