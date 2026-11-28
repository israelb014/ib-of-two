using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IBOfTwo
{
    /// Android touch layout: floating move stick (left), look pad (right), action buttons. Shown only in the Touch scheme.
    public class TouchControls : MonoBehaviour
    {
        static TouchControls I;
        RectTransform root;

        public static void Ensure(Transform canvas)
        {
            if (I != null) return;
            // The controller lives on an always-active holder; only the child 'root' is shown/hidden.
            var holder = Ui.Fill(canvas, "TouchHolder");
            holder.SetAsFirstSibling();
            var r = Ui.Fill(holder, "Touch");
            I = holder.gameObject.AddComponent<TouchControls>();
            I.root = r;
            I.Build();
        }

        void Build()
        {
            // Look pad covers the right half (behind buttons).
            var look = Ui.Rect(root, "look", new Vector2(0.45f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            var li = look.gameObject.AddComponent<Image>(); li.color = new Color(0, 0, 0, 0.001f);
            look.gameObject.AddComponent<LookPad>();
            // Move stick (left)
            var stickArea = Ui.Rect(root, "stickArea", new Vector2(0, 0), new Vector2(0.4f, 0.75f), Vector2.zero, Vector2.zero);
            var sa = stickArea.gameObject.AddComponent<Image>(); sa.color = new Color(0, 0, 0, 0.001f);
            var stick = stickArea.gameObject.AddComponent<VirtualStick>();
            stick.Build();
            // Buttons (right side)
            Btn("Fire", "ירי", new Vector2(-170, 360), 150, v => GameInput.tFire = v, true);
            Btn("Aim", "כוונת", new Vector2(-370, 300), 100, v => GameInput.tAim = v, false, true);
            Btn("Cover", "מחסה", new Vector2(-150, 550), 100, v => GameInput.tCover = v);
            Btn("Interact", "פעולה", new Vector2(-330, 480), 96, v => GameInput.tInteract = v);
            Btn("Reload", "טען", new Vector2(-480, 410), 86, v => GameInput.tReload = v);
            Btn("Switch", "נשק", new Vector2(-120, 710), 84, v => GameInput.tSwitch = v);
            Btn("Grenade", "רימון", new Vector2(-280, 650), 84, v => GameInput.tGrenade = v);
            Btn("Melee", "קת", new Vector2(-430, 580), 84, v => GameInput.tMelee = v);
            Btn("Crouch", "כריעה", new Vector2(-560, 290), 80, v => GameInput.tCrouch = v);
            Btn("Overkill", "OK", new Vector2(-560, 710), 80, v => GameInput.tOverkill = v);
            Btn("Sprint", "ריצה", new Vector2(330, 120), 90, v => GameInput.tSprint = v, false, false, true);
            Btn("Feign", "מת", new Vector2(-700, 290), 74, v => GameInput.tFeign = v);
            // Commands + pause (top)
            Cmd("התקדם", new Vector2(-560, -60), () => Cmd(PartnerBrain.Order.Advance));
            Cmd("החזק", new Vector2(-400, -60), () => Cmd(PartnerBrain.Order.Hold));
            Cmd("אליי", new Vector2(-240, -60), () => Cmd(PartnerBrain.Order.Regroup));
            Cmd("מצב", new Vector2(-80, -60), () => (Soldier.Players[1]?.brain as PartnerBrain)?.ToggleMode());
            Cmd("עצור", new Vector2(80, -60), () => App.TogglePause(), true);
        }

        static void Cmd(PartnerBrain.Order o) => (Soldier.Players[1]?.brain as PartnerBrain)?.Command(o);

        void Btn(string action, string label, Vector2 pos, float size, System.Action<bool> set, bool big = false, bool toggle = false, bool left = false)
        {
            Vector2 anchor = left ? new Vector2(0, 0) : new Vector2(1, 0);
            var r = Ui.Rect(root, "tb:" + action, anchor, anchor, pos - Vector2.one * size / 2, pos + Vector2.one * size / 2);
            var img = r.gameObject.AddComponent<Image>(); img.sprite = Ui.Round; img.type = Image.Type.Sliced;
            img.color = big ? new Color(0.75f, 0.2f, 0.12f, 0.55f) : new Color(0.1f, 0.1f, 0.1f, 0.5f);
            var t = Ui.Text(r, label, big ? 36 : 26, Color.white, TMPro.TextAlignmentOptions.Center, true);
            var b = r.gameObject.AddComponent<TouchButton>(); b.set = set; b.toggle = toggle; b.img = img;
        }

        void Cmd(string label, Vector2 pos, System.Action a, bool rightAnchor = false)
        {
            var anchor = new Vector2(0, 1);
            pos = new Vector2(-pos.x + 160, pos.y);
            var r = Ui.Rect(root, "cmd:" + label, anchor, anchor, pos - new Vector2(70, 28), pos + new Vector2(70, 28));
            var bt = Ui.Button(r, label, a, 24);
            ((RectTransform)bt.transform).anchorMin = Vector2.zero; ((RectTransform)bt.transform).anchorMax = Vector2.one;
        }

        void Update()
        {
            bool show = GameInput.scheme == Scheme.Touch && Mission.Current != null && Hud.Visible && !App.Paused;
            if (root.gameObject.activeSelf != show)
            {
                root.gameObject.SetActive(show);
                if (!show) { GameInput.touchMove = Vector2.zero; GameInput.tFire = GameInput.tAim = GameInput.tSprint = false; }
            }
        }
    }

    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action<bool> set; public bool toggle; public Image img; bool on;
        public void OnPointerDown(PointerEventData e)
        {
            if (toggle) { on = !on; set(on); img.color = on ? new Color(0.9f, 0.6f, 0.2f, 0.6f) : new Color(0.1f, 0.1f, 0.1f, 0.5f); }
            else set(true);
        }
        public void OnPointerUp(PointerEventData e) { if (!toggle) set(false); }
        void OnDisable() { if (!toggle) set?.Invoke(false); }
    }

    public class VirtualStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        RectTransform baseR, knob; Vector2 origin; float radius = 110;
        public void Build()
        {
            baseR = Ui.Rect(transform, "base", Vector2.zero, Vector2.zero, new Vector2(140, 140), new Vector2(360, 360));
            var bi = baseR.gameObject.AddComponent<Image>(); bi.sprite = Ui.Round; bi.type = Image.Type.Sliced; bi.color = new Color(1, 1, 1, 0.12f); bi.raycastTarget = false;
            knob = Ui.Rect(baseR, "knob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-50, -50), new Vector2(50, 50));
            var ki = knob.gameObject.AddComponent<Image>(); ki.sprite = Ui.Round; ki.type = Image.Type.Sliced; ki.color = new Color(1, 1, 1, 0.35f); ki.raycastTarget = false;
        }
        public void OnPointerDown(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out origin);
            baseR.anchoredPosition = origin + ((RectTransform)transform).rect.size * 0f - baseR.rect.size * 0f;
            baseR.localPosition = origin;
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p);
            Vector2 d = Vector2.ClampMagnitude(p - origin, radius);
            knob.anchoredPosition = d;
            GameInput.touchMove = d / radius;
            GameInput.tSprint = d.magnitude >= radius * 0.98f && GameInput.touchMove.y > 0.7f;
        }
        public void OnPointerUp(PointerEventData e) { knob.anchoredPosition = Vector2.zero; GameInput.touchMove = Vector2.zero; GameInput.tSprint = false; }
    }

    public class LookPad : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData e) { GameInput.touchLook += e.delta * 0.16f; }
    }
}
