using System;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace IBOfTwo
{
    /// Code-built uGUI kit: right-aligned Hebrew text (RTLTMPro + Heebo), buttons, panels, button glyphs.
    public static class Ui
    {
        public static readonly Color Bg = new Color(0.05f, 0.06f, 0.05f, 0.92f);
        public static readonly Color Panel = new Color(0.1f, 0.11f, 0.09f, 0.88f);
        public static readonly Color Accent = new Color(0.93f, 0.62f, 0.18f);
        public static readonly Color Sand = new Color(0.86f, 0.8f, 0.66f);
        public static readonly Color Dim = new Color(0.55f, 0.55f, 0.5f);
        public static readonly Color Red = new Color(0.85f, 0.15f, 0.1f);
        public static readonly Color Green = new Color(0.35f, 0.75f, 0.3f);
        static TMP_FontAsset heebo, heeboBold, stencil;
        static Sprite white, round;
        public static Canvas Root;

        public static TMP_FontAsset Font(bool bold = false)
        {
            if (heebo == null)
            {
                heebo = Make("Fonts/Heebo-Regular");
                heeboBold = Make("Fonts/Heebo-Bold") ?? heebo;
            }
            return bold ? heeboBold : heebo;
        }

        public static TMP_FontAsset Stencil => stencil != null ? stencil : (stencil = Make("Fonts/BlackOpsOne-Regular") ?? Font(true));

        static TMP_FontAsset Make(string path)
        {
            var f = Resources.Load<Font>(path);
            if (f == null) return null;
            var fa = TMP_FontAsset.CreateFontAsset(f, 72, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = f.name;
            return fa;
        }

        public static Sprite White
        {
            get
            {
                if (white == null) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                return white;
            }
        }

        static Sprite fadeL;
        /// Horizontal fade: transparent on the left, opaque on the right (smoothstep), for panel backdrops without a hard edge.
        public static Sprite FadeLeft
        {
            get
            {
                if (fadeL != null) return fadeL;
                int w = 256; var t = new Texture2D(w, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < w; x++) { float a = Mathf.SmoothStep(0f, 1f, x / (float)(w - 1)); t.SetPixel(x, 0, new Color(1, 1, 1, a)); }
                t.Apply();
                fadeL = Sprite.Create(t, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
                return fadeL;
            }
        }

        public static Sprite Round
        {
            get
            {
                if (round != null) return round;
                int s = 64; var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
                for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31.5f - d)));
                }
                t.Apply();
                round = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
                return round;
            }
        }

        public static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name);
            UnityEngine.Object.DontDestroyOnLoad(go);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var cs = go.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            UnityEngine.Object.DontDestroyOnLoad(es);
            es.AddComponent<EventSystem>();
            var m = es.AddComponent<InputSystemUIInputModule>();
            m.AssignDefaultActions();
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = anchorMin; r.anchorMax = anchorMax; r.offsetMin = offMin; r.offsetMax = offMax;
            return r;
        }

        public static RectTransform Fill(Transform parent, string name = "fill") => Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        public static Image Image(Transform parent, Color c, Sprite s = null)
        {
            var r = Fill(parent, "img");
            var im = r.gameObject.AddComponent<Image>(); im.sprite = s ?? White; im.color = c; im.raycastTarget = false;
            if (s == Round) im.type = UnityEngine.UI.Image.Type.Sliced;
            return im;
        }

        public static RTLTextMeshPro Text(Transform parent, string s, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.Right, bool bold = false)
        {
            var r = Fill(parent, "txt");
            var t = r.gameObject.AddComponent<HebText>();
            t.font = Font(bold); t.fontSize = size; t.color = c; t.alignment = align;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow;
            t.PreserveNumbers = true; t.Farsi = false; t.FixTags = true;
            t.text = s ?? "";
            return t;
        }

        public static TextMeshProUGUI Latin(Transform parent, string s, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var r = Fill(parent, "latin");
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Stencil; t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false; t.text = s;
            return t;
        }

        public static Button Button(Transform parent, string label, Action onClick, float fontSize = 34)
        {
            var r = Fill(parent, "btn:" + label);
            var bg = r.gameObject.AddComponent<Image>(); bg.sprite = White; bg.color = new Color(0.12f, 0.13f, 0.1f, 0.9f);
            var b = r.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1.4f, 1.1f, 0.7f); colors.selectedColor = new Color(1.5f, 1.15f, 0.7f);
            colors.pressedColor = new Color(0.8f, 0.6f, 0.3f); colors.colorMultiplier = 1.6f; colors.fadeDuration = 0.08f;
            b.colors = colors;
            var stripe = Rect(r, "stripe", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-8, 0), Vector2.zero);
            var si = stripe.gameObject.AddComponent<Image>(); si.sprite = White; si.color = Accent; si.raycastTarget = false;
            var t = Text(r, label, fontSize, Sand, TextAlignmentOptions.Right, true);
            t.rectTransform.offsetMin = new Vector2(20, 0); t.rectTransform.offsetMax = new Vector2(-28, 0);
            b.onClick.AddListener(() => { Sfx.UI("click"); onClick?.Invoke(); });
            r.gameObject.AddComponent<ButtonSound>();
            return b;
        }

        /// Stack children vertically (top to bottom) inside a parent rect.
        public static VerticalLayoutGroup Column(RectTransform r, float spacing, float childHeight)
        {
            var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childControlHeight = false; v.childControlWidth = true; v.childForceExpandHeight = false; v.childForceExpandWidth = true;
            v.childAlignment = TextAnchor.UpperRight;
            foreach (Transform c in r) ((RectTransform)c).sizeDelta = new Vector2(0, childHeight);
            return v;
        }

        public static void SizeChildren(RectTransform r, float h) { foreach (Transform c in r) { var rt = (RectTransform)c; rt.sizeDelta = new Vector2(rt.sizeDelta.x, h); } }

        public static void Select(GameObject go)
        {
            if (EventSystem.current == null || go == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(go);
        }

        // ------------------------------------------------------------------ button glyphs
        static readonly Dictionary<string, Sprite> glyphSprites = new Dictionary<string, Sprite>();

        /// PlayStation face-button symbols drawn procedurally.
        public static Sprite Glyph(string symbol)
        {
            if (glyphSprites.TryGetValue(symbol, out var sp)) return sp;
            int s = 96; var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color bg = new Color(0.08f, 0.08f, 0.09f, 0.95f);
            Color col = symbol == "✕" ? new Color(0.45f, 0.65f, 1f) : symbol == "○" ? new Color(1f, 0.35f, 0.4f) : symbol == "□" ? new Color(0.95f, 0.5f, 0.85f) : new Color(0.3f, 0.95f, 0.75f);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x - 47.5f, y - 47.5f);
                float r = p.magnitude;
                Color c = r < 46 ? bg : Color.clear;
                if (r >= 43 && r < 46.5f) c = new Color(0.6f, 0.6f, 0.6f, 1);
                float w = 4.2f; bool on = false;
                switch (symbol)
                {
                    case "✕": on = (Mathf.Abs(p.x - p.y) < w * 1.41f || Mathf.Abs(p.x + p.y) < w * 1.41f) && Mathf.Abs(p.x) < 22 && Mathf.Abs(p.y) < 22; break;
                    case "○": on = Mathf.Abs(r - 21) < w; break;
                    case "□": on = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) < 20 && Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > 20 - w * 2; break;
                    case "△":
                        {
                            Vector2 a = new Vector2(0, 22), b = new Vector2(-21, -14), cc = new Vector2(21, -14);
                            float d = Mathf.Min(SegDist(p, a, b), SegDist(p, b, cc), SegDist(p, cc, a));
                            on = d < w; break;
                        }
                }
                if (on) c = col;
                t.SetPixel(x, y, c);
            }
            t.Apply();
            sp = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            glyphSprites[symbol] = sp;
            return sp;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// A badge showing the current binding of an action for the active scheme (PS symbols, key caps or touch hint).
        public static GlyphBadge Badge(Transform parent, string action, float size = 52)
        {
            var r = Rect(parent, "glyph", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-size / 2, -size / 2), new Vector2(size / 2, size / 2));
            var g = r.gameObject.AddComponent<GlyphBadge>();
            g.Init(action, size);
            return g;
        }
    }

    public class ButtonSound : MonoBehaviour, ISelectHandler
    {
        public void OnSelect(BaseEventData e) { if (Time.unscaledTime > 0.5f) Sfx.UI("move", 0.35f); }
    }

    public class GlyphBadge : MonoBehaviour
    {
        string action; Image img; RTLTextMeshPro label; float size;

        public void Init(string a, float s)
        {
            action = a; size = s;
            img = gameObject.AddComponent<Image>(); img.raycastTarget = false;
            var lr = Ui.Fill(transform, "label");
            label = lr.gameObject.AddComponent<HebText>();
            label.font = Ui.Font(true); label.alignment = TextAlignmentOptions.Center; label.color = Color.white; label.raycastTarget = false;
            label.enableAutoSizing = true; label.fontSizeMin = 10; label.fontSizeMax = s * 0.5f;
            Refresh();
            GameInput.OnScheme += Refresh;
        }

        void OnDestroy() { GameInput.OnScheme -= Refresh; }

        public void SetAction(string a) { action = a; Refresh(); }

        public void Refresh()
        {
            if (img == null || GameInput.I == null) return;
            var scheme = GameInput.scheme;
            string text;
            if (scheme == Scheme.Touch) text = TouchHint(action);
            else text = GameInput.I.BindingText(action, scheme);
            bool face = text == "✕" || text == "○" || text == "□" || text == "△";
            if (face) { img.sprite = Ui.Glyph(text); img.color = Color.white; label.text = ""; img.type = Image.Type.Simple; }
            else
            {
                img.sprite = Ui.Round; img.type = Image.Type.Sliced; img.color = new Color(0.1f, 0.1f, 0.1f, 0.92f);
                label.text = text;
                var rt = (RectTransform)transform;
                float w = Mathf.Max(size, size * 0.42f * Mathf.Max(1, text.Length) + 16);
                rt.sizeDelta = new Vector2(w, size);
            }
        }

        static string TouchHint(string a)
        {
            switch (a)
            {
                case "Fire": return "ירי"; case "Aim": return "כוונת"; case "Interact": return "פעולה"; case "Cover": return "מחסה";
                case "Reload": return "טען"; case "Switch": return "נשק"; case "Grenade": return "רימון"; case "Melee": return "קת";
                case "Overkill": return "OK"; case "Mark": return "סמן"; case "Sprint": return "ריצה"; case "Crouch": return "כריעה";
            }
            return a;
        }
    }
}
