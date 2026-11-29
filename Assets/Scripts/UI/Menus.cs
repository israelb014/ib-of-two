using System;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace IBOfTwo
{
    /// All menu screens, built in code on one canvas. Hebrew, right-aligned, gamepad/keyboard/touch navigable.
    public class Menus : MonoBehaviour
    {
        static Menus I;
        Canvas canvas;
        RectTransform screen, loading;
        Action back;
        MenuScene scene;
        RenderTexture briefRT;
        public static readonly string[] MissionNames = { "מחנה אימונים", "כפר מדברי", "נמל בלילה", "מתחם הררי", "גורד שחקים" };

        public static void Ensure()
        {
            if (I != null) return;
            var go = new GameObject("Menus"); DontDestroyOnLoad(go);
            I = go.AddComponent<Menus>();
            I.canvas = Ui.Canvas("MenuCanvas", 20);
            I.loading = Ui.Fill(I.canvas.transform, "loading");
            Ui.Image(I.loading, new Color(0, 0, 0, 0.92f));
            Ui.Text(Ui.Rect(I.loading, "t", new Vector2(0, 0.4f), new Vector2(1, 0.6f), Vector2.zero, Vector2.zero), "טוען משימה...", 48, Ui.Sand, TextAlignmentOptions.Center, true);
            I.loading.gameObject.SetActive(false);
        }

        public static void Loading(bool on) { Ensure(); I.loading.gameObject.SetActive(on); I.loading.SetAsLastSibling(); }

        RectTransform NewScreen(Action onBack, float dim = 0.0f)
        {
            if (screen != null) Destroy(screen.gameObject);
            screen = Ui.Fill(canvas.transform, "screen");
            if (dim > 0) Ui.Image(screen, new Color(0, 0, 0, dim));
            back = onBack;
            loading.SetAsLastSibling();
            return screen;
        }

        public static bool IsOpen => I != null && I.screen != null;
        public static void HideAll() { Ensure(); if (I.screen != null) Destroy(I.screen.gameObject); I.screen = null; I.back = null; }

        void Update()
        {
            if (screen != null && back != null && GameInput.I != null && GameInput.I.uiCancel.WasPressedThisFrame()) { Sfx.UI("back"); var b = back; b(); }
            if (screen != null && UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == null && GameInput.scheme != Scheme.Touch)
            {
                var first = screen.GetComponentInChildren<Selectable>();
                if (first != null && GameInput.I.uiNav.ReadValue<Vector2>().sqrMagnitude > 0.2f) Ui.Select(first.gameObject);
            }
        }

        // ------------------------------------------------------------------ helpers
        static RectTransform Header(RectTransform s, string title)
        {
            var r = Ui.Rect(s, "header", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -120), Vector2.zero);
            Ui.Image(r, new Color(0, 0, 0, 0.6f));
            var t = Ui.Text(Ui.Rect(r, "t", Vector2.zero, Vector2.one, new Vector2(60, 0), new Vector2(-80, 0)), title, 60, Ui.Accent, TextAlignmentOptions.Right, true);
            var line = Ui.Rect(r, "line", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 4));
            line.gameObject.AddComponent<Image>().color = Ui.Accent;
            return r;
        }

        static RectTransform ColumnArea(RectTransform s, Vector2 min, Vector2 max)
        {
            var r = Ui.Rect(s, "col", min, max, Vector2.zero, Vector2.zero);
            var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 12; v.childControlHeight = false; v.childControlWidth = true; v.childForceExpandHeight = false; v.childForceExpandWidth = true; v.childAlignment = TextAnchor.UpperRight;
            return r;
        }

        static Button AddButton(RectTransform col, string label, Action a, float h = 78)
        {
            var b = Ui.Button(col, label, a);
            ((RectTransform)b.transform).sizeDelta = new Vector2(0, h);
            return b;
        }

        static RTLTextMeshPro AddLabel(RectTransform col, string text, float size, Color c, float h)
        {
            var holder = Ui.Rect(col, "lbl", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            holder.sizeDelta = new Vector2(0, h);
            return Ui.Text(holder, text, size, c, TextAlignmentOptions.TopRight);
        }

        /// A row "label ...  value" whose click cycles through values.
        static Button Option(RectTransform col, string label, Func<string> value, Action onClick)
        {
            RTLTextMeshPro val = null;
            var b = AddButton(col, label, () => { onClick(); if (val != null) val.text = value(); }, 70);
            var vr = Ui.Rect(b.transform, "val", new Vector2(0, 0), new Vector2(0.45f, 1), new Vector2(24, 0), Vector2.zero);
            val = Ui.Text(vr, value(), 32, Color.white, TextAlignmentOptions.Left, true);
            return b;
        }

        /// A numeric row with - / + (left/right also change it when selected).
        static void Slider(RectTransform col, string label, Func<float> get, Action<float> set, float min, float max, float step, Func<float, string> fmt = null)
        {
            fmt = fmt ?? (v => Mathf.RoundToInt(v * 100) + "%");
            RTLTextMeshPro val = null;
            var row = AddButton(col, label, () => { float v = get() + step; if (v > max + 0.001f) v = min; set(v); val.text = fmt(get()); }, 70);
            var vr = Ui.Rect(row.transform, "val", new Vector2(0, 0), new Vector2(0.45f, 1), new Vector2(24, 0), Vector2.zero);
            val = Ui.Text(vr, fmt(get()), 32, Color.white, TextAlignmentOptions.Left, true);
            var lr = row.gameObject.AddComponent<LeftRight>();
            lr.onChange = d => { set(Mathf.Clamp(get() + d * step, min, max)); val.text = fmt(get()); };
        }

        // ------------------------------------------------------------------ main menu
        public static void ShowMain()
        {
            Ensure();
            Hud.Show(false);
            App.Paused = false; AudioListener.pause = false;
            if (I.scene == null) I.scene = MenuScene.Build();
            I.scene.Focus(0);
            Sfx.Music("menu"); Sfx.Ambient("wind_2");
            var s = I.NewScreen(null);
            // Gradient on the right for readability.
            var grad = Ui.Rect(s, "grad", new Vector2(0.3f, 0), Vector2.one, Vector2.zero, Vector2.zero);
            var gi = grad.gameObject.AddComponent<Image>(); gi.sprite = Ui.FadeLeft; gi.color = new Color(0, 0, 0, 0.62f); gi.raycastTarget = false;
            var logo = Ui.Rect(s, "logo", new Vector2(0.56f, 0.72f), new Vector2(0.98f, 0.95f), Vector2.zero, Vector2.zero);
            var lt = Ui.Latin(logo, "IB of Two", 120, Ui.Accent, TextAlignmentOptions.Right);
            lt.outlineWidth = 0.15f; lt.outlineColor = new Color32(0, 0, 0, 255);
            Ui.Text(Ui.Rect(s, "tag", new Vector2(0.56f, 0.66f), new Vector2(0.98f, 0.72f), Vector2.zero, Vector2.zero), "שני שכירי חרב. אף אחד לא נשאר מאחור.", 32, Ui.Sand, TextAlignmentOptions.Right);
            var col = ColumnArea(s, new Vector2(0.66f, 0.12f), new Vector2(0.97f, 0.62f));
            var save = SaveData.Current;
            Button first = null;
            if (save.checkpoint.mission >= 0)
                first = AddButton(col, "המשך: " + MissionNames[save.checkpoint.mission], () => App.LoadMission(save.checkpoint.mission, save.checkpoint.beat, save.checkpoint.moneyEarned, false));
            var camp = AddButton(col, "קמפיין", ShowCampaign);
            first = first ?? camp;
            AddButton(col, "חנות נשקים", () => ShowShop(ShowMain));
            AddButton(col, "עורך מסכות", () => ShowMasks(ShowMain));
            AddButton(col, "הגדרות", () => ShowSettings(ShowMain));
            if (!Application.isMobilePlatform) AddButton(col, "יציאה", Application.Quit);
            Ui.Text(Ui.Rect(s, "ver", new Vector2(0.6f, 0.02f), new Vector2(0.98f, 0.07f), Vector2.zero, Vector2.zero), $"גרסה {App.Version} · ${save.money:N0}", 24, Ui.Dim, TextAlignmentOptions.Right);
            Ui.Select(first.gameObject);
        }

        public static void ClearBackground() { if (I != null && I.scene != null) { Destroy(I.scene.gameObject); I.scene = null; } }

        // ------------------------------------------------------------------ campaign
        static void ShowCampaign()
        {
            var s = I.NewScreen(ShowMain, 0.35f);
            Header(s, "קמפיין");
            var col = ColumnArea(s, new Vector2(0.45f, 0.1f), new Vector2(0.95f, 0.85f));
            var save = SaveData.Current;
            Button first = null;
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                bool open = i < save.unlocked;
                string best = save.bestTimes[i] > 0 ? $"  ·  שיא {save.bestTimes[i] / 60}:{save.bestTimes[i] % 60:00}" : "";
                var b = AddButton(col, (open ? "" : "[נעול] ") + $"משימה {i + 1}: {MissionNames[i]}{best}", () => { if (open) App.LoadMission(k, 0, 0, true); else { Sfx.UI("error"); Hud.Toast("המשימה עדיין נעולה"); } });
                if (!open) b.GetComponentInChildren<RTLTextMeshPro>().color = Ui.Dim;
                if (first == null) first = b;
            }
            Option(col, "רמת קושי", () => DiffName(save.difficulty), () => { save.difficulty = (Difficulty)(((int)save.difficulty + 1) % 3); save.Save(); });
            AddButton(col, "חזרה", ShowMain);
            Ui.Select(first.gameObject);
        }

        public static string DiffName(Difficulty d) => d == Difficulty.Easy ? "קל" : d == Difficulty.Normal ? "רגיל" : "קשה";

        // ------------------------------------------------------------------ briefing
        public static void ShowBriefing(Mission m, Action start)
        {
            Ensure();
            var s = I.NewScreen(() => { App.UnloadMission(); ShowCampaign(); I.scene = I.scene ?? MenuScene.Build(); }, 0.0f);
            Ui.Image(s, new Color(0.03f, 0.04f, 0.03f, 1f));
            Sfx.Music("briefing");
            Header(s, $"תדריך · משימה {m.index + 1}");
            // Image rendered live from inside the mission.
            if (I.briefRT == null) I.briefRT = new RenderTexture(1280, 720, 24);
            var camGo = new GameObject("briefCam"); var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.transform.position = m.briefCamPos; cam.transform.LookAt(m.briefCamLook); cam.fieldOfView = 55;
            cam.targetTexture = I.briefRT; cam.Render(); cam.targetTexture = null;
            Destroy(camGo);
            var imgR = Ui.Rect(s, "img", new Vector2(0.04f, 0.2f), new Vector2(0.5f, 0.82f), Vector2.zero, Vector2.zero);
            Ui.Image(imgR, Color.black);
            var raw = Ui.Rect(imgR, "raw", Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6)).gameObject.AddComponent<RawImage>();
            raw.texture = I.briefRT;
            var text = Ui.Rect(s, "text", new Vector2(0.53f, 0.3f), new Vector2(0.96f, 0.84f), Vector2.zero, Vector2.zero);
            Ui.Text(Ui.Rect(text, "title", new Vector2(0, 0.86f), Vector2.one, Vector2.zero, Vector2.zero), m.title, 52, Ui.Accent, TextAlignmentOptions.TopRight, true);
            Ui.Text(Ui.Rect(text, "place", new Vector2(0, 0.76f), new Vector2(1, 0.86f), Vector2.zero, Vector2.zero), m.place, 30, Ui.Sand, TextAlignmentOptions.TopRight);
            Ui.Text(Ui.Rect(text, "body", Vector2.zero, new Vector2(1, 0.74f), Vector2.zero, Vector2.zero), m.briefing, 30, Color.white, TextAlignmentOptions.TopRight);
            var col = ColumnArea(s, new Vector2(0.6f, 0.06f), new Vector2(0.96f, 0.27f));
            var go = AddButton(col, "התחל משימה", () => start());
            AddButton(col, "חנות נשקים", () => ShowShop(() => ShowBriefing(m, start)));
            Ui.Select(go.gameObject);
        }

        // ------------------------------------------------------------------ results
        public static void ShowResults(Mission m)
        {
            Ensure();
            var s = I.NewScreen(null, 0.75f);
            Sfx.Music("victory");
            Header(s, "המשימה הושלמה");
            int t = Mathf.RoundToInt(m.Elapsed);
            var col = ColumnArea(s, new Vector2(0.3f, 0.12f), new Vector2(0.9f, 0.85f));
            AddLabel(col, m.title, 48, Ui.Accent, 70);
            AddLabel(col, $"זמן: {t / 60}:{t % 60:00}", 36, Ui.Sand, 54);
            AddLabel(col, $"אויבים שחוסלו: {m.kills}", 36, Ui.Sand, 54);
            AddLabel(col, $"תשלום על המשימה: ${m.cash:N0}", 36, new Color(0.5f, 0.9f, 0.4f), 54);
            AddLabel(col, $"בחשבון: ${SaveData.Current.money:N0}", 36, Ui.Sand, 70);
            Button first;
            if (m.index < 4)
            {
                int next = m.index + 1;
                first = AddButton(col, "חנות נשקים", () => ShowShop(() => { App.LoadMission(next, 0, 0, true); }));
                AddButton(col, $"המשימה הבאה: {MissionNames[next]}", () => App.LoadMission(next, 0, 0, true));
            }
            else
            {
                AddLabel(col, "סיימתם את הקמפיין! IB וצל יוצאים לפנסיה... עד החוזה הבא.", 34, Color.white, 90);
                first = AddButton(col, "תפריט ראשי", () => { App.UnloadMission(); ShowMain(); });
            }
            AddButton(col, "תפריט ראשי", () => { App.UnloadMission(); ShowMain(); });
            Ui.Select(first.gameObject);
        }

        // ------------------------------------------------------------------ shop
        static int shopChar; static WeaponSlot shopSlot; static string shopSel;

        public static void ShowShop(Action onBack)
        {
            Ensure();
            var s = I.NewScreen(onBack, 0.0f);
            Ui.Image(s, new Color(0.04f, 0.05f, 0.04f, 0.97f));
            Sfx.Music("briefing");
            var save = SaveData.Current;
            Header(s, $"חנות נשקים · ${save.money:N0}");
            var tabs = Ui.Rect(s, "tabs", new Vector2(0.04f, 0.8f), new Vector2(0.96f, 0.87f), Vector2.zero, Vector2.zero);
            var h = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 12; h.childForceExpandWidth = true; h.childControlWidth = true; h.reverseArrangement = true;
            Ui.Button(tabs, shopChar == 0 ? "• IB" : "IB", () => { shopChar = 0; ShowShop(onBack); });
            Ui.Button(tabs, shopChar == 1 ? "• צל" : "צל", () => { shopChar = 1; ShowShop(onBack); });
            foreach (WeaponSlot sl in Enum.GetValues(typeof(WeaponSlot)))
            {
                var slot = sl;
                string n = sl == WeaponSlot.Primary ? "ראשי" : sl == WeaponSlot.Secondary ? "משני" : "מיוחד";
                Ui.Button(tabs, (shopSlot == sl ? "• " : "") + n, () => { shopSlot = slot; shopSel = null; ShowShop(onBack); });
            }
            var load = shopChar == 0 ? save.loadoutIB : save.loadoutTsel;
            var list = ColumnArea(s, new Vector2(0.52f, 0.08f), new Vector2(0.96f, 0.78f));
            Button first = null;
            foreach (var w in WeaponData.All)
            {
                if (w.slot != shopSlot) continue;
                var wd = w;
                bool owned = save.Owns(w.id), equipped = load[(int)w.slot] == w.id;
                string tag = equipped ? "  [מצויד]" : owned ? "" : $" · ${w.price:N0}";
                var b = AddButton(list, w.name + tag, () => { shopSel = wd.id; ShowShop(onBack); }, 66);
                if (shopSel == null) shopSel = load[(int)shopSlot];
                if (w.id == shopSel || first == null) first = b;
            }
            AddButton(list, "חזרה", onBack, 66);
            // Details + upgrades
            var d = WeaponData.Get(shopSel);
            var det = ColumnArea(s, new Vector2(0.04f, 0.08f), new Vector2(0.49f, 0.78f));
            AddLabel(det, d.name, 42, Ui.Accent, 56);
            AddLabel(det, d.desc, 26, Ui.Sand, 70);
            var st = save.Get(d.id);
            var stats = WeaponStats.From(d, st);
            AddLabel(det, $"נזק {stats.damage:0} · קצב {d.rpm:0} · מחסנית {stats.mag} · טווח {stats.range:0} · אגרו {stats.aggro:0.0}", 24, Color.white, 40);
            if (st == null)
            {
                AddButton(det, $"קנה ב-${d.price:N0}", () =>
                {
                    if (save.money < d.price) { Sfx.UI("error"); Hud.Toast("אין מספיק כסף"); return; }
                    save.money -= d.price; save.owned.Add(new WeaponState { id = d.id }); load[(int)d.slot] = d.id; save.Save(); Sfx.UI("buy"); ShowShop(onBack);
                }, 64);
            }
            else
            {
                if (load[(int)d.slot] != d.id) AddButton(det, "צייד", () => { load[(int)d.slot] = d.id; save.Save(); Sfx.UI("confirm"); ShowShop(onBack); }, 60);
                Upgrade(det, $"קנה ארוך {st.barrel}/2", st.barrel < 2 ? WeaponData.BarrelPrice[Mathf.Min(st.barrel, 1)] : -1, () => st.barrel++, onBack);
                Upgrade(det, $"מחסנית מורחבת {st.mag}/2", st.mag < 2 ? WeaponData.MagPrice[Mathf.Min(st.mag, 1)] : -1, () => st.mag++, onBack);
                if (d.kind != WeaponKind.Shotgun) Upgrade(det, "משתיק (פחות אגרו)", st.silencer ? -1 : WeaponData.SilencerPrice, () => st.silencer = true, onBack);
                Upgrade(det, "כוונת אופטית", st.scope ? -1 : WeaponData.ScopePrice, () => st.scope = true, onBack);
                Upgrade(det, "מגן קדמי (יותר אגרו)", st.shield ? -1 : WeaponData.ShieldPrice, () => st.shield = true, onBack);
                Upgrade(det, "ציפוי זהב \"פימפ\" (המון אגרו)", st.pimp ? -1 : WeaponData.PimpPrice, () => st.pimp = true, onBack);
            }
            if (first != null) Ui.Select(first.gameObject);
        }

        static void Upgrade(RectTransform col, string label, int price, Action apply, Action onBack)
        {
            var save = SaveData.Current;
            var b = AddButton(col, price < 0 ? label + "  (נקנה)" : $"{label} · ${price:N0}", () =>
            {
                if (price < 0) return;
                if (save.money < price) { Sfx.UI("error"); Hud.Toast("אין מספיק כסף"); return; }
                save.money -= price; apply(); save.Save(); Sfx.UI("buy"); ShowShop(onBack);
            }, 56);
            if (price < 0) b.GetComponentInChildren<RTLTextMeshPro>().color = Ui.Green;
        }

        // ------------------------------------------------------------------ masks
        static int maskChar;

        public static void ShowMasks(Action onBack)
        {
            Ensure();
            if (I.scene == null) I.scene = MenuScene.Build();
            I.scene.Focus(maskChar == 0 ? 1 : 2);
            var s = I.NewScreen(() => { I.scene?.Focus(0); onBack(); });
            var grad = Ui.Rect(s, "grad", new Vector2(0.28f, 0), Vector2.one, Vector2.zero, Vector2.zero);
            var gim = grad.gameObject.AddComponent<Image>(); gim.sprite = Ui.FadeLeft; gim.color = new Color(0, 0, 0, 0.66f); gim.raycastTarget = false;
            Header(s, "עורך מסכות");
            var save = SaveData.Current;
            var st = maskChar == 0 ? save.maskIB : save.maskTsel;
            var col = ColumnArea(s, new Vector2(0.55f, 0.08f), new Vector2(0.96f, 0.85f));
            var first = Option(col, "דמות", () => maskChar == 0 ? "IB" : "צל", () => { maskChar = 1 - maskChar; ShowMasks(onBack); });
            Action apply = () => { I.scene?.ApplyMasks(); save.Save(); };
            Option(col, "עיצוב", () => $"{st.design + 1}. {Mask.Designs[st.design]}", () => { st.design = (st.design + 1) % Mask.Designs.Length; apply(); });
            Option(col, "צבע ראשי", () => ColorName(st.primary), () => { st.primary = NextColor(st.primary); apply(); });
            Option(col, "צבע משני", () => ColorName(st.secondary), () => { st.secondary = NextColor(st.secondary); apply(); });
            Option(col, "דפוס", () => Mask.Patterns[st.pattern], () => { st.pattern = (st.pattern + 1) % Mask.Patterns.Length; apply(); });
            AddButton(col, "אקראי", () => { st.design = UnityEngine.Random.Range(0, 10); st.primary = Mask.Palette[UnityEngine.Random.Range(0, Mask.Palette.Length)]; st.secondary = Mask.Palette[UnityEngine.Random.Range(0, Mask.Palette.Length)]; st.pattern = UnityEngine.Random.Range(0, 6); apply(); ShowMasks(onBack); });
            AddButton(col, "סיום", () => { I.scene?.Focus(0); onBack(); });
            Ui.Select(first.gameObject);
        }

        static readonly string[] ColorNames = { "לבן", "שחור", "אדום", "כתום", "כחול", "ירוק זית", "חום", "צהוב", "סגול", "טורקיז", "אפור", "ורוד" };
        static int ColorIdx(Color c) { int best = 0; float bd = 9; for (int i = 0; i < Mask.Palette.Length; i++) { float d = Mathf.Abs(c.r - Mask.Palette[i].r) + Mathf.Abs(c.g - Mask.Palette[i].g) + Mathf.Abs(c.b - Mask.Palette[i].b); if (d < bd) { bd = d; best = i; } } return best; }
        static string ColorName(Color c) => ColorNames[ColorIdx(c)];
        static Color NextColor(Color c) => Mask.Palette[(ColorIdx(c) + 1) % Mask.Palette.Length];

        // ------------------------------------------------------------------ settings
        static int settingsTab;

        public static void ShowSettings(Action onBack)
        {
            Ensure();
            var s = I.NewScreen(() => { SaveData.Current.Save(); onBack(); }, 0.8f);
            Header(s, "הגדרות");
            var st = SaveData.Current.settings;
            string[] tabsN = { "גרפיקה", "סאונד", "שליטה", "קושי", "כתוביות" };
            var tabs = Ui.Rect(s, "tabs", new Vector2(0.04f, 0.8f), new Vector2(0.96f, 0.87f), Vector2.zero, Vector2.zero);
            var h = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 10; h.childForceExpandWidth = true; h.childControlWidth = true; h.reverseArrangement = true;
            for (int i = 0; i < tabsN.Length; i++) { int k = i; Ui.Button(tabs, (settingsTab == i ? "• " : "") + tabsN[i], () => { settingsTab = k; ShowSettings(onBack); }, 30); }
            var col = ColumnArea(s, new Vector2(0.25f, 0.06f), new Vector2(0.96f, 0.78f));
            Button first = null;
            switch (settingsTab)
            {
                case 0:
                    first = Option(col, "איכות", () => QualitySettings.GetQualityLevel() == 0 ? "נייד (מהיר)" : "מחשב (גבוהה)", () => { int q = 1 - QualitySettings.GetQualityLevel(); st.quality = q; App.ApplyQuality(q); });
                    if (!Application.isMobilePlatform) Option(col, "מסך מלא", () => Screen.fullScreen ? "כן" : "לא", () => Screen.fullScreen = !Screen.fullScreen);
                    Option(col, "בדיקת עדכונים בהפעלה", () => st.checkUpdates ? "כן" : "לא", () => st.checkUpdates = !st.checkUpdates);
                    break;
                case 1:
                    Slider(col, "עוצמה כללית", () => st.master, v => st.master = v, 0, 1, 0.1f);
                    Slider(col, "מוזיקה", () => st.music, v => st.music = v, 0, 1, 0.1f);
                    Slider(col, "אפקטים", () => st.sfx, v => st.sfx = v, 0, 1, 0.1f);
                    break;
                case 2:
                    Slider(col, "רגישות עכבר", () => st.mouseSens, v => st.mouseSens = v, 0.2f, 3f, 0.1f, v => v.ToString("0.0"));
                    Slider(col, "רגישות שלט", () => st.padSens, v => st.padSens = v, 0.2f, 3f, 0.1f, v => v.ToString("0.0"));
                    Option(col, "היפוך ציר אנכי", () => st.invertY ? "כן" : "לא", () => st.invertY = !st.invertY);
                    Option(col, "רטט", () => st.rumble ? "כן" : "לא", () => st.rumble = !st.rumble);
                    Option(col, "סיוע כוונון במגע", () => st.touchAimAssist ? "כן" : "לא", () => st.touchAimAssist = !st.touchAimAssist);
                    AddButton(col, "מיפוי כפתורים: שלט", () => ShowRemap(Scheme.Pad, () => ShowSettings(onBack)), 70);
                    AddButton(col, "מיפוי כפתורים: מקלדת ועכבר", () => ShowRemap(Scheme.KBM, () => ShowSettings(onBack)), 70);
                    AddButton(col, "בדיקת שלט", () => ShowControllerTest(() => ShowSettings(onBack)), 70);
                    break;
                case 3:
                    first = Option(col, "רמת קושי", () => DiffName(SaveData.Current.difficulty), () => SaveData.Current.difficulty = (Difficulty)(((int)SaveData.Current.difficulty + 1) % 3));
                    AddLabel(col, "רגיל: קל יותר מהמקור. קל: לשחקנים חדשים. קשה: אתגר אמיתי.", 28, Ui.Sand, 90);
                    break;
                case 4:
                    first = Option(col, "כתוביות", () => st.subtitles ? "פעיל" : "כבוי", () => st.subtitles = !st.subtitles);
                    Option(col, "גודל כתוביות", () => st.subtitleSize == 0 ? "קטן" : st.subtitleSize == 1 ? "רגיל" : "גדול", () => st.subtitleSize = (st.subtitleSize + 1) % 3);
                    break;
            }
            var back = AddButton(col, "חזרה", () => { SaveData.Current.Save(); onBack(); }, 70);
            Ui.Select((first ?? back).gameObject);
        }

        static void ShowRemap(Scheme scheme, Action onBack)
        {
            var s = I.NewScreen(onBack, 0.85f);
            Header(s, scheme == Scheme.Pad ? "מיפוי כפתורים: שלט" : "מיפוי כפתורים: מקלדת ועכבר");
            var scroll = Ui.Rect(s, "list", new Vector2(0.15f, 0.06f), new Vector2(0.96f, 0.86f), Vector2.zero, Vector2.zero);
            var grid = scroll.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(760, 62); grid.spacing = new Vector2(16, 8); grid.startCorner = GridLayoutGroup.Corner.UpperRight; grid.childAlignment = TextAnchor.UpperRight;
            Button first = null;
            foreach (var a in GameInput.Rebindable)
            {
                string act = a;
                string label = GameInput.HebrewName.TryGetValue(a, out var hn) ? hn : a;
                var b = Ui.Button(scroll, $"{label}: {GameInput.Word(GameInput.I.BindingText(act, scheme))}", null, 28);
                b.onClick.AddListener(() => Rebind(act, scheme, () => ShowRemap(scheme, onBack)));
                if (first == null) first = b;
            }
            Ui.Button(scroll, "איפוס לברירת מחדל", () => { GameInput.I.ResetBindings(); ShowRemap(scheme, onBack); }, 28);
            Ui.Button(scroll, "חזרה", onBack, 28);
            Ui.Select(first.gameObject);
        }

        static void Rebind(string action, Scheme scheme, Action done)
        {
            var a = GameInput.I.Action(action);
            int idx = -1;
            for (int i = 0; i < a.bindings.Count; i++)
            {
                var p = a.bindings[i].effectivePath ?? "";
                bool pad = p.StartsWith("<Gamepad>") || p.StartsWith("<DualShock");
                if (pad == (scheme == Scheme.Pad) && !a.bindings[i].isComposite) { idx = i; break; }
            }
            if (idx < 0) return;
            Hud.Toast("לחץ על הכפתור החדש...");
            GameInput.I.asset.Disable();
            var op = a.PerformInteractiveRebinding(idx).WithCancelingThrough("<Keyboard>/escape");
            op = scheme == Scheme.Pad ? op.WithControlsExcluding("<Keyboard>").WithControlsExcluding("<Mouse>") : op.WithControlsExcluding("<Gamepad>");
            op.OnComplete(o => { o.Dispose(); GameInput.I.asset.Enable(); GameInput.I.SaveBindings(); Sfx.UI("confirm"); done(); })
              .OnCancel(o => { o.Dispose(); GameInput.I.asset.Enable(); done(); })
              .Start();
        }

        // ------------------------------------------------------------------ controller test
        static void ShowControllerTest(Action onBack)
        {
            var s = I.NewScreen(null, 0.9f);
            Header(s, "בדיקת שלט");
            var tester = s.gameObject.AddComponent<ControllerTester>();
            tester.Build(s, onBack);
        }

        // ------------------------------------------------------------------ pause / help
        public static void ShowPause()
        {
            Ensure();
            var s = I.NewScreen(() => App.TogglePause(), 0.7f);
            Header(s, "עצירה");
            var col = ColumnArea(s, new Vector2(0.6f, 0.2f), new Vector2(0.95f, 0.8f));
            var first = AddButton(col, "המשך", App.TogglePause);
            AddButton(col, "חזרה לנקודת השמירה", () => { App.TogglePause(); Mission.Current?.RestartFromCheckpoint(); });
            AddButton(col, "הגדרות", () => ShowSettings(ShowPause));
            AddButton(col, "מקשים", () => ShowControlsOverlay());
            AddButton(col, "יציאה לתפריט", () => { App.Paused = false; AudioListener.pause = false; App.UnloadMission(); ShowMain(); });
            Ui.Select(first.gameObject);
        }

        public static void ShowControlsOverlay()
        {
            Ensure();
            bool wasPaused = App.Paused;
            if (!wasPaused) { App.Paused = true; }
            var s = I.NewScreen(() => { if (!wasPaused) App.Paused = false; HideAll(); if (wasPaused) ShowPause(); }, 0.85f);
            Header(s, "מקשים");
            var grid = Ui.Rect(s, "grid", new Vector2(0.08f, 0.12f), new Vector2(0.95f, 0.85f), Vector2.zero, Vector2.zero);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>(); g.cellSize = new Vector2(780, 58); g.spacing = new Vector2(20, 6); g.startCorner = GridLayoutGroup.Corner.UpperRight;
            foreach (var a in GameInput.Rebindable)
            {
                var cell = Ui.Rect(grid, a, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Ui.Text(cell, GameInput.HebrewName[a], 30, Ui.Sand, TextAlignmentOptions.Right);
                var badge = Ui.Badge(cell, a, 48);
                var br = (RectTransform)badge.transform; br.anchorMin = br.anchorMax = new Vector2(0, 0.5f); br.anchoredPosition = new Vector2(60, 0);
            }
            var col = ColumnArea(s, new Vector2(0.7f, 0.02f), new Vector2(0.95f, 0.1f));
            var b = AddButton(col, "סגור", () => I.back?.Invoke(), 60);
            Ui.Select(b.gameObject);
        }

        // ------------------------------------------------------------------ update dialog
        public static void ShowUpdate(string version, string[] notes, Action update)
        {
            Ensure();
            var panel = Ui.Rect(I.canvas.transform, "update", new Vector2(0.22f, 0.18f), new Vector2(0.78f, 0.82f), Vector2.zero, Vector2.zero);
            Ui.Image(panel, new Color(0.06f, 0.07f, 0.05f, 0.98f));
            var col = ColumnArea(panel, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
            AddLabel(col, $"גרסה חדשה זמינה: {version}", 44, Ui.Accent, 66);
            if (notes == null || notes.Length == 0) AddLabel(col, "יש עדכון למשחק.", 28, Ui.Sand, 44);
            else foreach (var line in notes)
                {
                    var t = AddLabel(col, line, 26, Ui.Sand, 40);
                    t.textWrappingMode = TMPro.TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 26;
                }
            var b = AddButton(col, "עדכן", () => { Destroy(panel.gameObject); update(); }, 68);
            AddButton(col, "לא עכשיו", () => Destroy(panel.gameObject), 68);
            Ui.Select(b.gameObject);
        }

        public static void ShowMessage(string title, string body, string linkLabel = null, Action link = null)
        {
            Ensure();
            var panel = Ui.Rect(I.canvas.transform, "msg", new Vector2(0.22f, 0.26f), new Vector2(0.78f, 0.74f), Vector2.zero, Vector2.zero);
            Ui.Image(panel, new Color(0.06f, 0.07f, 0.05f, 0.98f));
            var col = ColumnArea(panel, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
            AddLabel(col, title, 40, Ui.Accent, 60);
            foreach (var line in (body ?? "").Split('\n')) AddLabel(col, line, 27, Ui.Sand, 40).enableAutoSizing = true;
            Button first = null;
            if (link != null) first = AddButton(col, linkLabel ?? "פתח", () => link(), 64);
            var ok = AddButton(col, "אישור", () => Destroy(panel.gameObject), 64);
            Ui.Select((first ?? ok).gameObject);
        }
    }

    /// Left/right on a selected row changes its value.
    public class LeftRight : MonoBehaviour
    {
        public Action<int> onChange; float next;
        void Update()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null || UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != gameObject) return;
            float x = GameInput.I.uiNav.ReadValue<Vector2>().x;
            if (Mathf.Abs(x) < 0.5f) { next = 0; return; }
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.22f;
            // RTL: right decreases, left increases visually; keep logical: right = more.
            onChange(x > 0 ? 1 : -1);
            Sfx.UI("move", 0.3f);
        }
    }

    /// Live display of every gamepad control, so the player can verify mapping (DualSense etc.).
    public class ControllerTester : MonoBehaviour
    {
        RTLTextMeshPro info; readonly List<(string, Func<Gamepad, bool>, Image)> buttons = new List<(string, Func<Gamepad, bool>, Image)>();
        RectTransform ls, rs; Image l2, r2;
        Action onBack;
        float holdExit;

        public void Build(RectTransform s, Action back)
        {
            onBack = back;
            info = Ui.Text(Ui.Rect(s, "info", new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.86f), Vector2.zero, Vector2.zero), "", 26, Ui.Sand, TextAlignmentOptions.TopRight);
            var grid = Ui.Rect(s, "grid", new Vector2(0.35f, 0.1f), new Vector2(0.95f, 0.76f), Vector2.zero, Vector2.zero);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>(); g.cellSize = new Vector2(250, 70); g.spacing = new Vector2(12, 10); g.startCorner = GridLayoutGroup.Corner.UpperRight;
            Add(grid, "CROSS", p => p.buttonSouth.isPressed); Add(grid, "CIRCLE", p => p.buttonEast.isPressed);
            Add(grid, "SQUARE", p => p.buttonWest.isPressed); Add(grid, "TRIANGLE", p => p.buttonNorth.isPressed);
            Add(grid, "L1", p => p.leftShoulder.isPressed); Add(grid, "R1", p => p.rightShoulder.isPressed);
            Add(grid, "L2", p => p.leftTrigger.isPressed); Add(grid, "R2", p => p.rightTrigger.isPressed);
            Add(grid, "L3", p => p.leftStickButton.isPressed); Add(grid, "R3", p => p.rightStickButton.isPressed);
            Add(grid, "CREATE", p => p.selectButton.isPressed); Add(grid, "OPTIONS", p => p.startButton.isPressed);
            Add(grid, "D-UP", p => p.dpad.up.isPressed); Add(grid, "D-DOWN", p => p.dpad.down.isPressed);
            Add(grid, "D-LEFT", p => p.dpad.left.isPressed); Add(grid, "D-RIGHT", p => p.dpad.right.isPressed);
            Add(grid, "PS", p => p.TryGetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("systemButton") is var c && c != null && c.isPressed);
            Add(grid, "TOUCHPAD", p => p is UnityEngine.InputSystem.DualShock.DualShockGamepad ds && ds.touchpadButton != null && ds.touchpadButton.isPressed);
            // Sticks and triggers (left side)
            ls = Stick(s, new Vector2(0.06f, 0.4f), "סטיק שמאלי");
            rs = Stick(s, new Vector2(0.2f, 0.4f), "סטיק ימני");
            l2 = TriggerBar(s, new Vector2(0.06f, 0.18f), "L2"); r2 = TriggerBar(s, new Vector2(0.2f, 0.18f), "R2");
            Ui.Text(Ui.Rect(s, "exit", new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.08f), Vector2.zero, Vector2.zero), "יציאה: החזק OPTIONS או ESC", 26, Ui.Dim, TextAlignmentOptions.Center);
        }

        void Add(RectTransform grid, string label, Func<Gamepad, bool> f)
        {
            var cell = Ui.Rect(grid, label, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = Ui.Image(cell, new Color(0.15f, 0.15f, 0.15f, 0.9f));
            var t = Ui.Text(cell, label, 28, Color.white, TextAlignmentOptions.Center, true);
            buttons.Add((label, f, img));
        }

        RectTransform Stick(RectTransform s, Vector2 at, string label)
        {
            var r = Ui.Rect(s, label, at, at, new Vector2(0, 0), new Vector2(200, 200));
            Ui.Image(r, new Color(0.15f, 0.15f, 0.15f, 0.9f), Ui.Round);
            Ui.Text(Ui.Rect(r, "l", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 4), new Vector2(0, 44)), label, 24, Ui.Sand, TextAlignmentOptions.Center);
            var dot = Ui.Rect(r, "dot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18, -18), new Vector2(18, 18));
            dot.gameObject.AddComponent<Image>().color = Ui.Accent;
            return dot;
        }

        Image TriggerBar(RectTransform s, Vector2 at, string label)
        {
            var r = Ui.Rect(s, label, at, at, new Vector2(0, 0), new Vector2(200, 36));
            Ui.Image(r, new Color(0.15f, 0.15f, 0.15f, 0.9f));
            var f = Ui.Image(Ui.Rect(r, "f", Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2)), Ui.Accent);
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal;
            Ui.Latin(Ui.Rect(r, "l", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), label, 24, Color.white);
            return f;
        }

        void Update()
        {
            var p = Gamepad.current;
            var devs = new System.Text.StringBuilder();
            foreach (var d in InputSystem.devices) if (d is Gamepad || d is Joystick) devs.Append($"{d.displayName} [{d.layout}] ");
            info.text = p == null ? "לא זוהה שלט. חבר שלט בכבל או בבלוטות'. " + devs : $"שלט פעיל: {p.displayName} · {p.layout} · {devs} {DualSenseSupport.Log}";
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { onBack(); return; }
            if (p == null) return;
            foreach (var (l, f, img) in buttons)
            {
                bool on = false; try { on = f(p); } catch { }
                img.color = on ? Ui.Accent : new Color(0.15f, 0.15f, 0.15f, 0.9f);
            }
            ls.anchoredPosition = p.leftStick.ReadValue() * 80f;
            rs.anchoredPosition = p.rightStick.ReadValue() * 80f;
            l2.fillAmount = p.leftTrigger.ReadValue(); r2.fillAmount = p.rightTrigger.ReadValue();
            if (p.startButton.isPressed) { holdExit += Time.unscaledDeltaTime; if (holdExit > 1f) onBack(); } else holdExit = 0;
        }
    }
}
