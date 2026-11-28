using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace IBOfTwo
{
    public enum Scheme { KBM, Pad, Touch }

    /// All player input: rebindable actions for keyboard/mouse and gamepad, merged with on-screen touch controls.
    /// Produces one Frame snapshot per Update with held / pressed / tap / hold semantics.
    public class GameInput : MonoBehaviour
    {
        public static GameInput I;
        public InputActionAsset asset;
        public InputActionMap game, ui;
        public static Scheme scheme = Scheme.KBM;
        public static event Action OnScheme;
        public static bool PlayStationPad;

        public struct Frame
        {
            public Vector2 move, look;          // look already scaled (degrees)
            public bool aim, fire, firePressed, sprint, crouchPressed, coverPressed, interactPressed, reloadTap, feignHeld;
            public bool switchTap, specialHold, grenadePressed, meleePressed, shoulderPressed, overkillPressed;
            public bool cmdAdvance, cmdHold, cmdRegroup, cmdMode, pausePressed, helpPressed;
            public bool markPressed;
        }
        public static Frame F;

        // Touch overrides (written by TouchControls)
        public static Vector2 touchMove, touchLook;
        public static bool tFire, tAim, tSprint, tCover, tInteract, tReload, tSwitch, tGrenade, tMelee, tCrouch, tOverkill, tFeign, tCmd;
        static bool prevTFire, prevTCover, prevTInteract, prevTReload, prevTSwitch, prevTGrenade, prevTMelee, prevTCrouch, prevTOverkill, prevTCmd;

        public static readonly string[] Rebindable = { "Fire", "Aim", "Sprint", "Crouch", "Cover", "Interact", "Reload", "Switch", "Grenade", "Melee", "Shoulder", "Overkill", "Advance", "Hold", "Regroup", "Mode" };
        public static readonly Dictionary<string, string> HebrewName = new Dictionary<string, string>
        {
            {"Fire","ירי"}, {"Aim","כיוון"}, {"Sprint","ריצה"}, {"Crouch","כריעה"}, {"Cover","מחסה / גלגול"}, {"Interact","פעולה"}, {"Reload","טעינה (החזק: משחק מת)"},
            {"Switch","החלפת נשק (החזק: צלפים)"}, {"Grenade","רימון"}, {"Melee","מכת קת"}, {"Shoulder","החלפת כתף"}, {"Overkill","אוברקיל"},
            {"Advance","פקודה: התקדם"}, {"Hold","פקודה: החזק עמדה"}, {"Regroup","פקודה: בוא אליי"}, {"Mode","שותף: אגרסיבי/פסיבי"}
        };

        InputAction move, lookPad, lookMouse, aim, fire, sprint, crouch, cover, interact, reload, switchW, grenade, melee, shoulder, overkill, advance, hold, regroup, mode, pause, help, mark;
        public InputAction uiNav, uiSubmit, uiCancel, uiTabL, uiTabR;
        float reloadDown = -1, switchDown = -1;
        bool feignFired, specialFired;

        public static void Ensure()
        {
            if (I != null) return;
            var go = new GameObject("GameInput");
            DontDestroyOnLoad(go);
            I = go.AddComponent<GameInput>();
            I.Build();
        }

        void Build()
        {
            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            game = asset.AddActionMap("Game");
            ui = asset.AddActionMap("UI");
            move = game.AddAction("Move", InputActionType.Value);
            move.AddBinding("<Gamepad>/leftStick").WithGroup("Pad");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            lookPad = game.AddAction("LookPad", InputActionType.Value); lookPad.AddBinding("<Gamepad>/rightStick");
            lookMouse = game.AddAction("LookMouse", InputActionType.Value); lookMouse.AddBinding("<Mouse>/delta");
            aim = Btn("Aim", "<Gamepad>/leftTrigger", "<Mouse>/rightButton");
            fire = Btn("Fire", "<Gamepad>/rightTrigger", "<Mouse>/leftButton");
            sprint = Btn("Sprint", "<Gamepad>/leftStickPress", "<Keyboard>/leftShift");
            crouch = Btn("Crouch", "<Gamepad>/rightStickPress", "<Keyboard>/c");
            cover = Btn("Cover", "<Gamepad>/buttonEast", "<Keyboard>/space");
            interact = Btn("Interact", "<Gamepad>/buttonSouth", "<Keyboard>/e");
            reload = Btn("Reload", "<Gamepad>/buttonWest", "<Keyboard>/r");
            switchW = Btn("Switch", "<Gamepad>/buttonNorth", "<Keyboard>/q");
            grenade = Btn("Grenade", "<Gamepad>/leftShoulder", "<Keyboard>/g");
            melee = Btn("Melee", "<Gamepad>/rightShoulder", "<Keyboard>/v");
            shoulder = Btn("Shoulder", "<Gamepad>/select", "<Keyboard>/tab");
            overkill = Btn("Overkill", "<Gamepad>/systemButton", "<Keyboard>/x");
            overkill.AddBinding("<DualShockGamepad>/touchpadButton").WithGroup("Pad");
            advance = Btn("Advance", "<Gamepad>/dpad/up", "<Keyboard>/1");
            hold = Btn("Hold", "<Gamepad>/dpad/down", "<Keyboard>/2");
            regroup = Btn("Regroup", "<Gamepad>/dpad/left", "<Keyboard>/3");
            mode = Btn("Mode", "<Gamepad>/dpad/right", "<Keyboard>/4");
            pause = Btn("Pause", "<Gamepad>/start", "<Keyboard>/escape");
            help = Btn("Help", null, "<Keyboard>/f1");
            mark = Btn("Mark", "<Gamepad>/rightShoulder", "<Keyboard>/f");
            uiNav = ui.AddAction("Navigate", InputActionType.Value);
            uiNav.AddBinding("<Gamepad>/leftStick"); uiNav.AddBinding("<Gamepad>/dpad");
            uiNav.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            uiSubmit = ui.AddAction("Submit", InputActionType.Button); uiSubmit.AddBinding("<Gamepad>/buttonSouth"); uiSubmit.AddBinding("<Keyboard>/enter"); uiSubmit.AddBinding("<Keyboard>/numpadEnter");
            uiCancel = ui.AddAction("Cancel", InputActionType.Button); uiCancel.AddBinding("<Gamepad>/buttonEast"); uiCancel.AddBinding("<Keyboard>/escape"); uiCancel.AddBinding("<Keyboard>/backspace");
            uiTabL = ui.AddAction("TabL", InputActionType.Button); uiTabL.AddBinding("<Gamepad>/leftShoulder"); uiTabL.AddBinding("<Keyboard>/pageUp");
            uiTabR = ui.AddAction("TabR", InputActionType.Button); uiTabR.AddBinding("<Gamepad>/rightShoulder"); uiTabR.AddBinding("<Keyboard>/pageDown");
            LoadBindings();
            asset.Enable();
            InputSystem.onActionChange += OnActionChange;
            if (Touchscreen.current != null && Application.isMobilePlatform) SetScheme(Scheme.Touch);
            else if (Gamepad.current != null) SetScheme(Scheme.Pad);
        }

        InputAction Btn(string name, string pad, string kbm)
        {
            var a = game.AddAction(name, InputActionType.Button);
            if (pad != null) a.AddBinding(pad).WithGroup("Pad");
            if (kbm != null) a.AddBinding(kbm).WithGroup("KBM");
            return a;
        }

        public InputAction Action(string name) => game.FindAction(name);

        public void LoadBindings()
        {
            var json = SaveData.Current?.settings.bindings;
            if (!string.IsNullOrEmpty(json)) { try { asset.LoadBindingOverridesFromJson(json); } catch { } }
        }

        public void SaveBindings()
        {
            SaveData.Current.settings.bindings = asset.SaveBindingOverridesAsJson();
            SaveData.Current.Save();
        }

        public void ResetBindings()
        {
            asset.RemoveAllBindingOverrides();
            SaveBindings();
        }

        void OnActionChange(object o, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || !(o is InputAction a)) return;
            var dev = a.activeControl?.device;
            if (dev is Gamepad || dev is Joystick) SetScheme(Scheme.Pad, dev);
            else if (dev is Keyboard || dev is Mouse) { if (!(dev is Mouse) || a.name != "LookMouse" || a.ReadValue<Vector2>().sqrMagnitude > 4f) SetScheme(Scheme.KBM); }
        }

        public static void SetScheme(Scheme s, InputDevice dev = null)
        {
            bool ps = dev != null ? DualSenseSupport.IsPlayStation(dev) : PlayStationPad || Gamepad.current != null && DualSenseSupport.IsPlayStation(Gamepad.current);
            if (s == scheme && ps == PlayStationPad) return;
            scheme = s; if (s == Scheme.Pad) PlayStationPad = ps;
            OnScheme?.Invoke();
        }

        void Update()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) SetScheme(Scheme.Touch);
            if (System.Array.IndexOf(App.Args, "-touch") >= 0 && scheme != Scheme.Touch) SetScheme(Scheme.Touch);
            var st = SaveData.Current?.settings ?? new Settings();
            var f = new Frame();
            f.move = move.ReadValue<Vector2>();
            Vector2 lp = lookPad.ReadValue<Vector2>();
            lp = new Vector2(Curve(lp.x), Curve(lp.y));
            Vector2 lm = lookMouse.ReadValue<Vector2>();
            float dt = Time.unscaledDeltaTime;
            f.look = lp * 170f * st.padSens * dt + lm * 0.09f * st.mouseSens;
            f.aim = aim.IsPressed(); f.fire = fire.IsPressed(); f.firePressed = fire.WasPressedThisFrame();
            f.sprint = sprint.IsPressed(); f.crouchPressed = crouch.WasPressedThisFrame(); f.coverPressed = cover.WasPressedThisFrame();
            f.interactPressed = interact.WasPressedThisFrame(); f.grenadePressed = grenade.WasPressedThisFrame(); f.meleePressed = melee.WasPressedThisFrame();
            f.shoulderPressed = shoulder.WasPressedThisFrame(); f.overkillPressed = overkill.WasPressedThisFrame();
            f.cmdAdvance = advance.WasPressedThisFrame(); f.cmdHold = hold.WasPressedThisFrame(); f.cmdRegroup = regroup.WasPressedThisFrame(); f.cmdMode = mode.WasPressedThisFrame();
            f.pausePressed = pause.WasPressedThisFrame(); f.helpPressed = help.WasPressedThisFrame(); f.markPressed = mark.WasPressedThisFrame();
            // L3 + R3 together also triggers Overkill (classic).
            var gp = Gamepad.current;
            if (gp != null && (gp.leftStickButton.wasPressedThisFrame && gp.rightStickButton.isPressed || gp.rightStickButton.wasPressedThisFrame && gp.leftStickButton.isPressed)) { f.overkillPressed = true; f.crouchPressed = false; }
            // Tap vs hold buttons.
            HoldButton(reload.IsPressed() || tReload, ref reloadDown, ref feignFired, 0.6f, out f.reloadTap, out bool feignStart);
            f.feignHeld = feignFired && (reload.IsPressed() || tReload);
            HoldButton(switchW.IsPressed() || tSwitch, ref switchDown, ref specialFired, 0.45f, out f.switchTap, out f.specialHold);
#if UNITY_ANDROID || UNITY_EDITOR
            if (gp is DualSenseGamepadAndroid dsa)
            {
                if (!f.aim) f.aim = dsa.leftTriggerAlt.ReadValue() > 0.4f;
                if (!f.fire) { f.fire = dsa.rightTriggerAlt.ReadValue() > 0.4f; }
            }
#endif
            // Touch merge
            if (touchMove.sqrMagnitude > 0.0001f) f.move = touchMove;
            f.look += touchLook * st.padSens; touchLook = Vector2.zero;
            f.fire |= tFire; f.firePressed |= tFire && !prevTFire; f.aim |= tAim; f.sprint |= tSprint;
            f.coverPressed |= tCover && !prevTCover; f.interactPressed |= tInteract && !prevTInteract;
            f.grenadePressed |= tGrenade && !prevTGrenade; f.meleePressed |= tMelee && !prevTMelee; f.crouchPressed |= tCrouch && !prevTCrouch;
            f.overkillPressed |= tOverkill && !prevTOverkill; f.feignHeld |= tFeign; f.markPressed |= tCmd && !prevTCmd && false;
            prevTFire = tFire; prevTCover = tCover; prevTInteract = tInteract; prevTReload = tReload; prevTSwitch = tSwitch; prevTGrenade = tGrenade; prevTMelee = tMelee; prevTCrouch = tCrouch; prevTOverkill = tOverkill; prevTCmd = tCmd;
            if (st.invertY) f.look.y = -f.look.y;
            F = f;
            UpdateFeedback();
        }

        static float Curve(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Clamp01((Mathf.Abs(v) - 0.12f) / 0.88f), 1.6f);

        static void HoldButton(bool down, ref float downTime, ref bool holdFired, float holdTime, out bool tap, out bool holdStart)
        {
            tap = false; holdStart = false;
            if (down)
            {
                if (downTime < 0) { downTime = Time.unscaledTime; holdFired = false; }
                else if (!holdFired && Time.unscaledTime - downTime >= holdTime) { holdFired = true; holdStart = true; }
            }
            else if (downTime >= 0)
            {
                if (!holdFired) tap = true;
                downTime = -1; holdFired = false;
            }
        }

        // ------------------------------------------------------------------ rumble / light bar
        static float rumbleUntil, rumbleStrength;
        public static void Rumble(float strength, float seconds)
        {
            if (SaveData.Current != null && !SaveData.Current.settings.rumble) return;
            rumbleStrength = Mathf.Max(rumbleStrength, strength);
            rumbleUntil = Mathf.Max(rumbleUntil, Time.unscaledTime + seconds);
        }

        Color lastBar = Color.clear; float barTimer;
        void UpdateFeedback()
        {
            var gp = Gamepad.current;
            if (gp == null) return;
            if (Time.unscaledTime < rumbleUntil && Time.timeScale > 0) gp.SetMotorSpeeds(rumbleStrength * 0.6f, rumbleStrength);
            else if (rumbleStrength > 0) { gp.SetMotorSpeeds(0, 0); rumbleStrength = 0; }
            barTimer -= Time.unscaledDeltaTime;
            if (barTimer > 0) return;
            barTimer = 0.1f;
            Color c = new Color(0.1f, 0.35f, 1f);
            var p = Soldier.Players[0];
            if (p != null && Mission.Current != null)
            {
                if (Aggro.OverkillActive) c = new Color(1f, 0.5f, 0f);
                else if (p.IsDowned) c = Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f ? Color.red : new Color(0.2f, 0, 0);
                else c = Color.Lerp(new Color(1f, 0.05f, 0.02f), new Color(0.05f, 1f, 0.15f), p.Health01);
            }
            if (c != lastBar) { DualSenseSupport.SetLightBar(gp, c); lastBar = c; }
        }

        void OnDisable() { var gp = Gamepad.current; if (gp != null) gp.SetMotorSpeeds(0, 0); }

        /// Human readable binding (for prompts and the remap screen).
        public string BindingText(string action, Scheme s)
        {
            var a = game.FindAction(action);
            if (a == null) return "";
            for (int i = 0; i < a.bindings.Count; i++)
            {
                var b = a.bindings[i];
                if (b.isComposite || b.isPartOfComposite) continue;
                bool isPad = (b.effectivePath ?? "").StartsWith("<Gamepad>") || (b.effectivePath ?? "").StartsWith("<DualShock") || (b.effectivePath ?? "").StartsWith("<Joystick>");
                if (s == Scheme.Pad && isPad) return PadName(b.effectivePath);
                if (s != Scheme.Pad && !isPad) return KeyName(b.effectivePath);
            }
            return "";
        }

        public string BindingPath(string action, Scheme s)
        {
            var a = game.FindAction(action);
            if (a == null) return "";
            foreach (var b in a.bindings)
            {
                if (b.isComposite || b.isPartOfComposite) continue;
                bool isPad = (b.effectivePath ?? "").StartsWith("<Gamepad>") || (b.effectivePath ?? "").StartsWith("<DualShock");
                if (s == Scheme.Pad == isPad) return b.effectivePath;
            }
            return "";
        }

        public static string PadName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            string c = path.Substring(path.LastIndexOf('>') + 2);
            bool ps = PlayStationPad || scheme != Scheme.Pad;
            switch (c)
            {
                case "buttonSouth": return ps ? "✕" : "A";
                case "buttonEast": return ps ? "○" : "B";
                case "buttonWest": return ps ? "□" : "X";
                case "buttonNorth": return ps ? "△" : "Y";
                case "leftShoulder": return ps ? "L1" : "LB";
                case "rightShoulder": return ps ? "R1" : "RB";
                case "leftTrigger": return ps ? "L2" : "LT";
                case "rightTrigger": return ps ? "R2" : "RT";
                case "leftStickPress": return ps ? "L3" : "LS";
                case "rightStickPress": return ps ? "R3" : "RS";
                case "start": return ps ? "OPTIONS" : "START";
                case "select": return ps ? "CREATE" : "BACK";
                case "systemButton": return "PS";
                case "touchpadButton": return "TOUCHPAD";
                case "dpad/up": return "D-UP";
                case "dpad/down": return "D-DOWN";
                case "dpad/left": return "D-LEFT";
                case "dpad/right": return "D-RIGHT";
            }
            return c;
        }

        /// Face-button symbols as words, for plain text (the font has no PlayStation glyphs; badges draw them as sprites).
        public static string Word(string s) => s == "✕" ? "CROSS" : s == "○" ? "CIRCLE" : s == "□" ? "SQUARE" : s == "△" ? "TRIANGLE" : s;

        public static string KeyName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            string c = path.Substring(path.LastIndexOf('/') + 1);
            switch (c)
            {
                case "leftButton": return "LMB";
                case "rightButton": return "RMB";
                case "middleButton": return "MMB";
                case "leftShift": return "SHIFT";
                case "space": return "SPACE";
                case "escape": return "ESC";
                case "tab": return "TAB";
                case "enter": return "ENTER";
            }
            return c.ToUpperInvariant();
        }
    }
}
