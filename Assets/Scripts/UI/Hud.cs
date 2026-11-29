using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IBOfTwo
{
    /// In-mission HUD: aggro meter, overkill meters, health, ammo, objective, prompts, subtitles, boss bar.
    public class Hud : MonoBehaviour
    {
        static Hud I;
        Canvas canvas;
        RectTransform aggroNeedle, aggroBar;
        Image okIB, okTsel, healthFill, hurtFlash, boss, crosshairImg, partnerFill;
        RTLTextMeshPro objective, toast, bannerTitle, bannerSub, prompt, subtitle, ammo, weapon, partner, interact, overkillReady, bossName, cashText;
        GlyphBadge promptGlyph, interactGlyph, overkillGlyph;
        RectTransform bannerRoot, promptRoot, interactRoot, bossRoot, crosshair, overkillRoot;
        float toastUntil, bannerUntil, subtitleUntil, hurt;
        RectTransform subRoot; Image subBg; Canvas subCanvas;
        readonly Queue<(string, string)> subtitleQueue = new Queue<(string, string)>();
        Soldier bossSoldier;
        public static bool Visible = true;

        public static void Ensure()
        {
            if (I != null) return;
            var go = new GameObject("Hud"); DontDestroyOnLoad(go);
            I = go.AddComponent<Hud>();
            I.Build();
            I.SetVisible(false);
        }

        public static void Show(bool on) { Ensure(); I.SetVisible(on); }
        void SetVisible(bool on) { Visible = on; canvas.enabled = on; if (subCanvas) subCanvas.enabled = on; }

        void Build()
        {
            canvas = Ui.Canvas("HUD", 10);
            var root = canvas.transform;
            // Aggro meter (top center): needle moves toward whoever holds the aggro. IB on the right (RTL), צל on the left.
            var ag = Ui.Rect(root, "aggro", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-260, -78), new Vector2(260, -40));
            aggroBar = ag;
            var bg = Ui.Image(ag, new Color(0, 0, 0, 0.55f));
            var grad = Ui.Rect(ag, "grad", Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            var gi = grad.gameObject.AddComponent<Image>(); gi.sprite = GradientSprite(); gi.raycastTarget = false;
            var mid = Ui.Rect(ag, "mid", new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-1.5f, -4), new Vector2(1.5f, 4));
            mid.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.6f);
            aggroNeedle = Ui.Rect(ag, "needle", new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-5, -10), new Vector2(5, 10));
            aggroNeedle.gameObject.AddComponent<Image>().color = Ui.Accent;
            var lIB = Ui.Rect(ag, "lib", new Vector2(1, 0), new Vector2(1, 1), new Vector2(8, 0), new Vector2(90, 0));
            Ui.Latin(lIB, "IB", 30, Ui.Sand, TextAlignmentOptions.Left);
            var lT = Ui.Rect(ag, "ltsel", new Vector2(0, 0), new Vector2(0, 1), new Vector2(-110, 0), new Vector2(-8, 0));
            Ui.Text(lT, "צל", 30, Ui.Sand, TextAlignmentOptions.Right, true);
            var agLabel = Ui.Rect(root, "aggroLabel", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-150, -40), new Vector2(150, -6));
            Ui.Text(agLabel, "אגרו", 24, Ui.Dim, TextAlignmentOptions.Center, true);
            // Overkill meters
            okIB = Bar(root, new Vector2(0.5f, 1), new Vector2(10, -98), new Vector2(250, -86), new Color(1f, 0.55f, 0.1f));
            okTsel = Bar(root, new Vector2(0.5f, 1), new Vector2(-250, -98), new Vector2(-10, -86), new Color(1f, 0.55f, 0.1f));
            overkillRoot = Ui.Rect(root, "okReady", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-260, -150), new Vector2(260, -104));
            overkillReady = Ui.Text(overkillRoot, "אוברקיל מוכן!", 30, new Color(1f, 0.6f, 0.15f), TextAlignmentOptions.Center, true);
            overkillGlyph = Ui.Badge(overkillRoot, "Overkill", 40); ((RectTransform)overkillGlyph.transform).anchoredPosition = new Vector2(170, 0);
            // Objective (top right)
            var obj = Ui.Rect(root, "objective", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-640, -120), new Vector2(-30, -30));
            objective = Ui.Text(obj, "", 30, Ui.Sand, TextAlignmentOptions.TopRight, true);
            var cash = Ui.Rect(root, "cash", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-400, -160), new Vector2(-30, -120));
            cashText = Ui.Text(cash, "", 26, new Color(0.5f, 0.9f, 0.4f), TextAlignmentOptions.TopRight, true);
            // Health + ammo (bottom right)
            var hb = Ui.Rect(root, "health", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-430, 40), new Vector2(-40, 56));
            Ui.Image(hb, new Color(0, 0, 0, 0.6f));
            healthFill = Ui.Image(Ui.Rect(hb, "f", Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2)), new Color(0.75f, 0.2f, 0.15f));
            healthFill.type = Image.Type.Filled; healthFill.fillMethod = Image.FillMethod.Horizontal; healthFill.fillOrigin = 1;
            var panel = Ui.Rect(root, "ammoBg", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-580, 24), new Vector2(-24, 178));
            Ui.Image(panel, new Color(0, 0, 0, 0.45f)).transform.SetAsFirstSibling();
            var ppanel = Ui.Rect(root, "partnerBg", new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 20), new Vector2(480, 108));
            Ui.Image(ppanel, new Color(0, 0, 0, 0.45f));
            var am = Ui.Rect(root, "ammo", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-430, 62), new Vector2(-40, 132));
            ammo = Ui.Text(am, "", 46, Ui.Sand, TextAlignmentOptions.BottomRight, true);
            var wp = Ui.Rect(root, "weapon", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-560, 128), new Vector2(-40, 170));
            weapon = Ui.Text(wp, "", 28, Ui.Sand, TextAlignmentOptions.BottomRight, true);
            // Partner (bottom left)
            var pr = Ui.Rect(root, "partner", new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 40), new Vector2(460, 100));
            partner = Ui.Text(pr, "", 28, Ui.Sand, TextAlignmentOptions.BottomLeft, true);
            var pb = Ui.Rect(root, "partnerBar", new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 30), new Vector2(300, 40));
            Ui.Image(pb, new Color(0, 0, 0, 0.6f));
            partnerFill = Ui.Image(Ui.Rect(pb, "f", Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2)), new Color(0.4f, 0.65f, 0.95f));
            partnerFill.type = Image.Type.Filled; partnerFill.fillMethod = Image.FillMethod.Horizontal;
            // Crosshair
            crosshair = Ui.Rect(root, "crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-14, -14), new Vector2(14, 14));
            crosshairImg = crosshair.gameObject.AddComponent<Image>(); crosshairImg.sprite = CrosshairSprite(); crosshairImg.raycastTarget = false;
            // Prompt + subtitles (bottom center)
            promptRoot = Ui.Rect(root, "prompt", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-520, 170), new Vector2(520, 220));
            prompt = Ui.Text(promptRoot, "", 32, Color.white, TextAlignmentOptions.Center, true);
            promptGlyph = Ui.Badge(promptRoot, "Interact", 46);
            promptGlyph.gameObject.SetActive(false);
            interactRoot = Ui.Rect(root, "interact", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -150), new Vector2(300, -100));
            interact = Ui.Text(interactRoot, "", 30, Ui.Sand, TextAlignmentOptions.Center, true);
            interactGlyph = Ui.Badge(interactRoot, "Interact", 44);
            // Subtitles live on their own top-most canvas with a dark backing plate, so they never sink into the scene.
            subCanvas = Ui.Canvas("Subtitles", 60);
            subRoot = Ui.Rect(subCanvas.transform, "subtitle", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-400, 236), new Vector2(400, 290));
            subBg = Ui.Image(subRoot, new Color(0, 0, 0, 0.62f), Ui.Round);
            subBg.pixelsPerUnitMultiplier = 3f;
            var st = Ui.Rect(subRoot, "txt", Vector2.zero, Vector2.one, new Vector2(22, 8), new Vector2(-22, -8));
            subtitle = Ui.Text(st, "", 34, Color.white, TextAlignmentOptions.Center, true);
            subtitle.outlineWidth = 0.12f; subtitle.outlineColor = new Color32(0, 0, 0, 200);
            subRoot.gameObject.SetActive(false);
            // Toast and banner (center)
            var tr = Ui.Rect(root, "toast", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-500, 120), new Vector2(500, 180));
            toast = Ui.Text(tr, "", 34, Ui.Accent, TextAlignmentOptions.Center, true);
            bannerRoot = Ui.Rect(root, "banner", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -90), new Vector2(0, 90));
            Ui.Image(bannerRoot, new Color(0, 0, 0, 0.7f));
            bannerTitle = Ui.Text(Ui.Rect(bannerRoot, "t", new Vector2(0, 0.45f), Vector2.one, Vector2.zero, Vector2.zero), "", 64, Ui.Accent, TextAlignmentOptions.Center, true);
            bannerSub = Ui.Text(Ui.Rect(bannerRoot, "s", Vector2.zero, new Vector2(1, 0.45f), Vector2.zero, Vector2.zero), "", 32, Ui.Sand, TextAlignmentOptions.Center);
            bannerRoot.gameObject.SetActive(false);
            // Boss bar
            bossRoot = Ui.Rect(root, "boss", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-420, -210), new Vector2(420, -180));
            Ui.Image(bossRoot, new Color(0, 0, 0, 0.7f));
            boss = Ui.Image(Ui.Rect(bossRoot, "f", Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3)), new Color(0.7f, 0.08f, 0.05f));
            boss.type = Image.Type.Filled; boss.fillMethod = Image.FillMethod.Horizontal; boss.fillOrigin = 1;
            bossName = Ui.Text(Ui.Rect(bossRoot, "n", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, 36)), "הקולונל", 26, Ui.Sand, TextAlignmentOptions.Center, true);
            bossRoot.gameObject.SetActive(false);
            // Damage flash
            hurtFlash = Ui.Image(Ui.Fill(root, "hurt"), new Color(0.6f, 0, 0, 0));
            hurtFlash.sprite = VignetteSprite(); hurtFlash.transform.SetAsFirstSibling();
            TouchControls.Ensure(root);
        }

        Image Bar(Transform root, Vector2 anchor, Vector2 min, Vector2 max, Color c)
        {
            var r = Ui.Rect(root, "bar", anchor, anchor, min, max);
            Ui.Image(r, new Color(0, 0, 0, 0.55f));
            var f = Ui.Image(Ui.Rect(r, "f", Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2)), c);
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal;
            return f;
        }

        static Sprite GradientSprite()
        {
            var t = new Texture2D(128, 1); t.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < 128; x++) { float u = x / 127f; t.SetPixel(x, 0, Color.Lerp(new Color(0.85f, 0.15f, 0.1f, 0.85f), new Color(0.2f, 0.2f, 0.2f, 0.6f), 1 - Mathf.Abs(u - 0.5f) * 2)); }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 128, 1), new Vector2(0.5f, 0.5f));
        }

        static Sprite CrosshairSprite()
        {
            int s = 64; var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                int dx = Mathf.Abs(x - 32), dy = Mathf.Abs(y - 32);
                bool on = (dx < 2 && dy > 8 && dy < 22) || (dy < 2 && dx > 8 && dx < 22) || (dx < 2 && dy < 2);
                t.SetPixel(x, y, on ? Color.white : Color.clear);
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        static Sprite VignetteSprite()
        {
            int s = 128; var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f)) / 90f;
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((d - 0.45f) * 2.2f)));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        // ------------------------------------------------------------------ static API
        public static void Objective(string s) { Ensure(); I.objective.text = string.IsNullOrEmpty(s) ? "" : "• " + s; if (!string.IsNullOrEmpty(s)) Toast(s); }
        public static void Toast(string s) { Ensure(); I.toast.text = s; I.toastUntil = Time.unscaledTime + 2.6f; }
        public static void Banner(string title, string sub, float seconds = 3f) { Ensure(); I.bannerTitle.text = title; I.bannerSub.text = sub; I.bannerRoot.gameObject.SetActive(true); I.bannerUntil = Time.unscaledTime + seconds; }
        public static void Prompt(string text, string action)
        {
            Ensure();
            I.prompt.text = text ?? "";
            I.promptGlyph.gameObject.SetActive(action != null && text != null);
            if (action != null) { I.promptGlyph.SetAction(action); ((RectTransform)I.promptGlyph.transform).anchoredPosition = new Vector2(Mathf.Min(480, (text ?? "").Length * 9 + 40), 0); }
        }
        public static void Boss(Soldier s) { Ensure(); I.bossSoldier = s; I.bossRoot.gameObject.SetActive(s != null); }
        public static void Hurt(float dmg) { if (I != null) I.hurt = Mathf.Min(1f, I.hurt + dmg / 30f); }
        public static void SubtitleLine(string who, string text) { Ensure(); I.subtitleQueue.Enqueue((who, text)); }

        void Update()
        {
            if (!Visible) return;
            float now = Time.unscaledTime;
            toast.gameObject.SetActive(now < toastUntil);
            if (bannerRoot.gameObject.activeSelf && now > bannerUntil) bannerRoot.gameObject.SetActive(false);
            // Subtitles
            bool subsOn = SaveData.Current == null || SaveData.Current.settings.subtitles;
            if (now > subtitleUntil)
            {
                if (subtitleQueue.Count > 0)
                {
                    var (who, text) = subtitleQueue.Dequeue();
                    subtitle.text = subsOn ? $"<color=#E8A33A>{who}:</color> {text}" : "";
                    subtitleUntil = now + Mathf.Clamp(text.Length * 0.07f, 2.2f, 5.5f);
                    float size = SaveData.Current == null ? 1 : SaveData.Current.settings.subtitleSize;
                    subtitle.fontSize = 28 + size * 6;
                    // Size the plate to the line (wraps at ~1300 px).
                    var pref = subtitle.GetPreferredValues(subtitle.text, 1300f, 400f);
                    float sw = Mathf.Min(pref.x, 1300f) + 48f, sh = subtitle.GetPreferredValues(subtitle.text, sw - 44f, 400f).y + 20f;
                    subRoot.offsetMin = new Vector2(-sw / 2, 236); subRoot.offsetMax = new Vector2(sw / 2, 236 + sh);
                    subRoot.gameObject.SetActive(subtitle.text.Length > 0);
                }
                else { subtitle.text = ""; subRoot.gameObject.SetActive(false); }
            }
            var p = Soldier.Players[0]; var t = Soldier.Players[1];
            if (p == null) return;
            // Aggro
            float bal = Aggro.Balance;
            aggroNeedle.anchoredPosition = new Vector2(bal * 250f, 0);
            okIB.fillAmount = Aggro.overkill[0] / 100f; okTsel.fillAmount = Aggro.overkill[1] / 100f;
            overkillRoot.gameObject.SetActive(Aggro.OverkillReady || Aggro.OverkillActive);
            overkillReady.text = Aggro.OverkillActive ? "אוברקיל!" : "אוברקיל מוכן!";
            overkillGlyph.gameObject.SetActive(!Aggro.OverkillActive);
            // Health / ammo
            healthFill.fillAmount = p.IsDowned ? p.bleed / Diff.BleedOut : p.Health01;
            healthFill.color = p.IsDowned ? new Color(1f, 0.1f, 0.1f) : new Color(0.75f, 0.2f, 0.15f);
            var w = p.Current;
            if (w != null)
            {
                bool inf = Aggro.OverkillActive || p.IsDowned;
                ammo.text = inf ? $"אינסוף   <size=60%>רימונים {p.grenades}</size>" : $"{w.ammo} <size=60%>/ {w.reserve}   רימונים {p.grenades}</size>";
                weapon.text = w.data.name;
            }
            cashText.text = Mission.Current != null ? $"${Mission.Current.cash:N0}" : "";
            if (t != null)
            {
                partnerFill.fillAmount = t.IsDowned ? t.bleed / Diff.BleedOut : t.Health01;
                partnerFill.color = t.IsDowned ? Ui.Red : new Color(0.4f, 0.65f, 0.95f);
                var pbrain = t.brain as PartnerBrain;
                string modeTxt = pbrain != null ? (pbrain.aggressive ? "אגרסיבי" : "פסיבי") : "";
                string order = pbrain == null ? "" : pbrain.order == PartnerBrain.Order.Hold ? " · מחזיק עמדה" : pbrain.order == PartnerBrain.Order.Advance ? " · מתקדם" : "";
                partner.text = t.IsDowned ? $"<color=#FF4030>צל פצוע! {Mathf.CeilToInt(t.bleed)} שניות</color>" : $"צל · {modeTxt}{order}";
            }
            // Crosshair
            var cam = App.Cam;
            crosshair.gameObject.SetActive(!p.IsDead && (cam == null || !cam.scope || true));
            crosshairImg.color = cam != null && cam.AimSoldier != null ? new Color(1f, 0.25f, 0.2f) : new Color(1, 1, 1, 0.85f);
            float spread = w != null ? (p.aiming ? w.st.spreadAds : w.st.spreadHip) : 2f;
            crosshair.sizeDelta = Vector2.one * Mathf.Lerp(crosshair.sizeDelta.x, 18f + spread * 9f + (w != null ? w.kick * 14f : 0), Time.unscaledDeltaTime * 12f);
            // Interact prompt
            var it = p.IsUp && p.IsHumanControlled ? Interactable.Nearest(p) : null;
            interactRoot.gameObject.SetActive(it != null);
            if (it != null) interact.text = it.prompt;
            // Hurt flash
            hurt = Mathf.MoveTowards(hurt, p.IsDowned ? 0.7f : (1f - p.Health01) * 0.5f, Time.unscaledDeltaTime * 1.5f);
            hurtFlash.color = new Color(0.55f, 0, 0, hurt);
            if (bossSoldier != null) boss.fillAmount = bossSoldier.Health01;
        }
    }

    public static class Subtitles
    {
        public static void Say(string who, string text) { Hud.SubtitleLine(who, text); }
    }
}
