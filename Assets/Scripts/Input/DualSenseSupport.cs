using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace IBOfTwo
{
    /// PS5 DualSense support beyond what Unity maps out of the box:
    /// - Linux: Unity exposes SDL joysticks with a generic layout (triangle/square swapped, triggers as -1..1 axes).
    ///   We take over layout creation for Sony 054C:0CE6 (DualSense) and 054C:0DF2 (DualSense Edge) and build a real Gamepad layout.
    /// - Android: a DualShock-family layout for the same vendor/product ids, with trigger fallbacks.
    /// - Windows uses Unity's DualSenseGamepadHID (rumble + light bar).
    public static class DualSenseSupport
    {
        public const int Vendor = 0x054C, ProductDualSense = 0x0CE6, ProductEdge = 0x0DF2;
        public const string LinuxLayout = "DualSenseLinux";
        public static string Log = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            RegisterAndroid();
#endif
#if UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            HookLinux();
#endif
        }

        // ------------------------------------------------------------------ Android
        static void RegisterAndroid()
        {
#if UNITY_ANDROID || UNITY_EDITOR
            foreach (int pid in new[] { ProductDualSense, ProductEdge })
                InputSystem.RegisterLayout<DualSenseGamepadAndroid>(matches: new InputDeviceMatcher()
                    .WithInterface("Android").WithCapability("vendorId", Vendor).WithCapability("productId", pid));
#endif
        }

        // ------------------------------------------------------------------ Linux
        static InputDeviceFindControlLayoutDelegate original;

        static void HookLinux()
        {
            try
            {
                var t = typeof(InputSystem).Assembly.GetType("UnityEngine.InputSystem.Linux.SDLLayoutBuilder");
                var m = t?.GetMethod("OnFindLayoutForDevice", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (m != null)
                {
                    original = (InputDeviceFindControlLayoutDelegate)Delegate.CreateDelegate(typeof(InputDeviceFindControlLayoutDelegate), m);
                    InputSystem.onFindLayoutForDevice -= original;
                }
                InputSystem.onFindLayoutForDevice += OnFindLinux;
                Log += "hooked;";
                // Devices discovered before the hook: recreate them with the same native id so events keep flowing.
                foreach (var d in InputSystem.devices.ToArray())
                    if (d.description.interfaceName == "Linux" && IsDualSense(d.description) && d.layout != LinuxLayout + "_" + Sanitize(d.description.product))
                        Recreate(d);
            }
            catch (Exception e) { Log += "hook failed " + e.Message; Debug.LogWarning("DualSense hook: " + e); }
        }

        static void Recreate(InputDevice d)
        {
            try
            {
                var desc = d.description; int id = d.deviceId;
                var mgrField = typeof(InputSystem).GetField("s_Manager", BindingFlags.Static | BindingFlags.NonPublic);
                var mgr = mgrField?.GetValue(null);
                if (mgr == null) return;
                InputSystem.RemoveDevice(d);
                foreach (var m in mgr.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var ps = m.GetParameters();
                    if (m.Name != "AddDevice" || ps.Length != 5 || ps[0].ParameterType != typeof(InputDeviceDescription) || ps[1].ParameterType != typeof(bool)) continue;
                    m.Invoke(mgr, new object[] { desc, false, null, id, Enum.ToObject(ps[4].ParameterType, 0) });
                    break;
                }
                Log += "recreated " + id + ";";
            }
            catch (Exception e) { Log += "recreate failed " + e.Message; }
        }

        static string OnFindLinux(ref InputDeviceDescription desc, string matched, InputDeviceExecuteCommandDelegate exec)
        {
            if (desc.interfaceName == "Linux" && IsDualSense(desc) && !string.IsNullOrEmpty(desc.capabilities))
            {
                var name = BuildLinuxLayout(desc);
                if (name != null) return name;
            }
            return original != null ? original(ref desc, matched, exec) : null;
        }

        public static bool IsDualSense(InputDeviceDescription d)
        {
            string p = (d.manufacturer + " " + d.product).ToLowerInvariant();
            if (p.Contains("dualsense")) return true;
            if (d.capabilities != null && (d.capabilities.Contains("\"vendorId\":1356") || d.capabilities.Contains("\"vendorId\":\"0x054C\"")) &&
                (d.capabilities.Contains("3302") || d.capabilities.Contains("3570"))) return true;
            return SysfsMatch(d.product);
        }

        /// Looks up the kernel input device with this name and checks its vendor/product ids (Linux only).
        static bool SysfsMatch(string product)
        {
#if UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            try
            {
                if (string.IsNullOrEmpty(product) || !Directory.Exists("/sys/class/input")) return false;
                foreach (var dir in Directory.GetDirectories("/sys/class/input", "input*"))
                {
                    string nameFile = Path.Combine(dir, "name");
                    if (!File.Exists(nameFile)) continue;
                    string n = File.ReadAllText(nameFile).Trim();
                    if (!n.EndsWith(product.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                    int v = Convert.ToInt32(File.ReadAllText(Path.Combine(dir, "id/vendor")).Trim(), 16);
                    int pr = Convert.ToInt32(File.ReadAllText(Path.Combine(dir, "id/product")).Trim(), 16);
                    if (v == Vendor && (pr == ProductDualSense || pr == ProductEdge)) return true;
                }
            }
            catch { }
#endif
            return false;
        }

        // Mirrors the native SDL joystick descriptor JSON.
        [Serializable] class Feature { public int featureType, usageHint, featureSize, offset, bit, min, max; }
        [Serializable] class Descriptor { public Feature[] controls; }
        const int Axis = 1, Button = 3, Hat = 4;
        // SDL axis usages
        const int AX = 1, AY = 2, AZ = 3, ARX = 4, ARY = 5, ARZ = 6, Hat0X = 12, Hat0Y = 13;
        // SDL button usages (A=BTN_SOUTH, B=BTN_EAST, X=BTN_NORTH, Y=BTN_WEST under hid-playstation)
        const int BA = 14, BB = 15, BX = 16, BY = 17, BTL = 19, BTR = 20, BTL2 = 21, BTR2 = 22, BSelect = 23, BStart = 24, BMode = 25, BThumbL = 26, BThumbR = 27;

        static string Sanitize(string s) { var b = new System.Text.StringBuilder(); foreach (var c in s ?? "") if (char.IsLetterOrDigit(c)) b.Append(c); return b.ToString(); }

        static string BuildLinuxLayout(InputDeviceDescription desc)
        {
            Descriptor d;
            try { d = JsonUtility.FromJson<Descriptor>(desc.capabilities); } catch { return null; }
            if (d?.controls == null) return null;
            Feature F(int type, int usage) { foreach (var f in d.controls) if (f.featureType == type && f.usageHint == usage) return f; return null; }
            var lx = F(Axis, AX); var ly = F(Axis, AY); var rx = F(Axis, ARX); var ry = F(Axis, ARY);
            var l2 = F(Axis, AZ); var r2 = F(Axis, ARZ);
            var hx = F(Hat, Hat0X) ?? F(Axis, Hat0X); var hy = F(Hat, Hat0Y) ?? F(Axis, Hat0Y);
            if (lx == null || ly == null) return null;
            string name = LinuxLayout + "_" + Sanitize(desc.product);
            var b = new InputControlLayout.Builder { name = name, stateFormat = new FourCC('L', 'J', 'O', 'Y'), extendsLayout = "Gamepad" };
            const string axisP = "scale,scaleFactor=65538,clamp=1,clampMin=-1,clampMax=1";
            void Stick(string n, Feature x, Feature y)
            {
                if (x == null || y == null) return;
                int baseOff = Mathf.Min(x.offset, y.offset);
                b.AddControl(n).WithLayout("Stick").WithByteOffset((uint)baseOff).WithSizeInBits((uint)(Mathf.Abs(y.offset - x.offset) + 4) * 8);
                b.AddControl(n + "/x").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(x.offset - baseOff)).WithSizeInBits(32).WithParameters(axisP);
                b.AddControl(n + "/y").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(y.offset - baseOff)).WithSizeInBits(32).WithParameters(axisP + ",invert");
                b.AddControl(n + "/up").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(y.offset - baseOff)).WithSizeInBits(32).WithParameters("scale,scaleFactor=65538,clamp=1,clampMin=-1,clampMax=0,invert");
                b.AddControl(n + "/down").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(y.offset - baseOff)).WithSizeInBits(32).WithParameters("scale,scaleFactor=65538,clamp=1,clampMin=0,clampMax=1");
                b.AddControl(n + "/left").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(x.offset - baseOff)).WithSizeInBits(32).WithParameters("scale,scaleFactor=65538,clamp=1,clampMin=-1,clampMax=0,invert");
                b.AddControl(n + "/right").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(x.offset - baseOff)).WithSizeInBits(32).WithParameters("scale,scaleFactor=65538,clamp=1,clampMin=0,clampMax=1");
            }
            Stick("leftStick", lx, ly);
            Stick("rightStick", rx, ry);
            void Trigger(string n, Feature f, Feature digital)
            {
                if (f != null) b.AddControl(n).WithLayout("Button").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)f.offset).WithSizeInBits(32)
                        .WithParameters("scale,scaleFactor=65538,clamp=1,clampMin=-1,clampMax=1,normalize,normalizeMin=-1,normalizeMax=1,normalizeZero=-1");
                else if (digital != null) Btn(n, digital);
            }
            void Btn(string n, Feature f)
            {
                if (f == null) return;
                b.AddControl(n).WithLayout("Button").WithFormat(InputStateBlock.FormatBit).WithByteOffset((uint)f.offset).WithBitOffset((uint)f.bit).WithSizeInBits(1);
            }
            Trigger("leftTrigger", l2, F(Button, BTL2));
            Trigger("rightTrigger", r2, F(Button, BTR2));
            Btn("buttonSouth", F(Button, BA));   // Cross
            Btn("buttonEast", F(Button, BB));    // Circle
            Btn("buttonNorth", F(Button, BX));   // Triangle (BTN_NORTH)
            Btn("buttonWest", F(Button, BY));    // Square (BTN_WEST)
            Btn("leftShoulder", F(Button, BTL));
            Btn("rightShoulder", F(Button, BTR));
            Btn("select", F(Button, BSelect));   // Create
            Btn("start", F(Button, BStart));     // Options
            Btn("leftStickPress", F(Button, BThumbL));
            Btn("rightStickPress", F(Button, BThumbR));
            var ps = F(Button, BMode);
            if (ps != null) b.AddControl("systemButton").WithLayout("Button").WithFormat(InputStateBlock.FormatBit).WithByteOffset((uint)ps.offset).WithBitOffset((uint)ps.bit).WithSizeInBits(1);
            if (hx != null && hy != null)
            {
                int baseOff = Mathf.Min(hx.offset, hy.offset);
                b.AddControl("dpad").WithLayout("Dpad").WithByteOffset((uint)baseOff).WithSizeInBits((uint)(Mathf.Abs(hy.offset - hx.offset) + 4) * 8);
                const string hp = "scale,scaleFactor=2147483647,clamp=1";
                b.AddControl("dpad/up").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(hy.offset - baseOff)).WithSizeInBits(32).WithParameters(hp + ",clampMin=-1,clampMax=0,invert");
                b.AddControl("dpad/down").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(hy.offset - baseOff)).WithSizeInBits(32).WithParameters(hp + ",clampMin=0,clampMax=1");
                b.AddControl("dpad/left").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(hx.offset - baseOff)).WithSizeInBits(32).WithParameters(hp + ",clampMin=-1,clampMax=0,invert");
                b.AddControl("dpad/right").WithFormat(InputStateBlock.FormatInt).WithByteOffset((uint)(hx.offset - baseOff)).WithSizeInBits(32).WithParameters(hp + ",clampMin=0,clampMax=1");
            }
            var layout = b.Build();
            InputSystem.RegisterLayoutBuilder(() => layout, name, "Gamepad");
            Log += "layout " + name + ";";
            return name;
        }

        // ------------------------------------------------------------------ feedback
        public static bool IsPlayStation(InputDevice d)
        {
            if (d == null) return false;
            if (d is DualShockGamepad) return true;
            if (d.layout != null && d.layout.StartsWith(LinuxLayout)) return true;
            string p = (d.description.manufacturer + " " + d.description.product).ToLowerInvariant();
            return p.Contains("sony") || p.Contains("dualsense") || p.Contains("dualshock") || p.Contains("wireless controller") || p.Contains("playstation");
        }

        public static void SetLightBar(Gamepad g, Color c)
        {
            if (g is DualShockGamepad ds) { try { ds.SetLightBarColor(c); } catch { } }
        }
    }

#if UNITY_ANDROID || UNITY_EDITOR
    /// DualSense on Android: same state as Unity's Android gamepads, presented as a DualShock-family device.
    [InputControlLayout(stateType = typeof(UnityEngine.InputSystem.Android.LowLevel.AndroidGameControllerState), displayName = "DualSense (Android)",
        variants = "Gamepad;DpadAxes")]
    public class DualSenseGamepadAndroid : DualShockGamepad
    {
        // Triggers: some phones report AXIS_LTRIGGER/RTRIGGER instead of BRAKE/GAS.
        [InputControl(name = "leftTriggerAlt", layout = "Axis", offset = 28 + 17 * 4, format = "FLT", parameters = "clamp=1,clampMin=0,clampMax=1")]
        [InputControl(name = "rightTriggerAlt", layout = "Axis", offset = 28 + 18 * 4, format = "FLT", parameters = "clamp=1,clampMin=0,clampMax=1")]
        public UnityEngine.InputSystem.Controls.AxisControl leftTriggerAlt { get; private set; }
        public UnityEngine.InputSystem.Controls.AxisControl rightTriggerAlt { get; private set; }

        protected override void FinishSetup()
        {
            base.FinishSetup();
            leftTriggerAlt = GetChildControl<UnityEngine.InputSystem.Controls.AxisControl>("leftTriggerAlt");
            rightTriggerAlt = GetChildControl<UnityEngine.InputSystem.Controls.AxisControl>("rightTriggerAlt");
        }
    }
#endif
}
