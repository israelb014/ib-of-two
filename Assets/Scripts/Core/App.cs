using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace IBOfTwo
{
    /// Boot component placed in the only scene.
    public class Boot : MonoBehaviour
    {
        void Awake() { App.Ensure(); }
    }

    /// Game orchestrator: settings, camera, scene flow (menu -> briefing -> mission -> results -> shop), pause, slow motion, tests.
    public class App : MonoBehaviour
    {
        public static App I;
        public static ShoulderCam Cam;
        public static bool Headless, AutoPlay, NoSave, Paused;
        public static float BaseTimeScale = 1f, SlowMo = 1f;
        public const string Version = "1.2.0";
        public static string[] Args = new string[0];
        public Camera mainCam;
        public Mission mission;
        public int pendingMission = -1;
        bool testMode;

        public static void Ensure()
        {
            if (I != null) return;
            var go = new GameObject("App"); DontDestroyOnLoad(go);
            I = go.AddComponent<App>();
            I.Init();
        }

        static bool Has(string a) => System.Array.IndexOf(Args, a) >= 0;
        static string Arg(string a, string def = null) { int i = System.Array.IndexOf(Args, a); return i >= 0 && i + 1 < Args.Length ? Args[i + 1] : def; }

        void Init()
        {
            Args = System.Environment.GetCommandLineArgs();
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = act.Call<AndroidJavaObject>("getIntent"))
                {
                    string extra = intent.Call<string>("getStringExtra", "args");
                    if (!string.IsNullOrEmpty(extra)) { var l = new System.Collections.Generic.List<string>(Args); l.AddRange(extra.Split(' ')); Args = l.ToArray(); }
                }
            }
            catch { }
#endif
            Headless = Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
            NoSave = Has("-nosave") || Has("-autotest");
            Application.targetFrameRate = Application.isMobilePlatform ? 60 : -1;
            if (Has("-autotest") || Has("-perf") || Has("-shots") || Has("-lookdev")) SaveData.ResetForTests(); else SaveData.Load();
            var st = SaveData.Current.settings;
            int q = st.quality >= 0 ? st.quality : (Application.isMobilePlatform ? 0 : 1);
            if (Arg("-quality") != null) q = int.Parse(Arg("-quality"));
            QualitySettings.SetQualityLevel(Mathf.Clamp(q, 0, 1), true);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Sfx.Ensure(); Fx.Ensure(); GameInput.Ensure(); PostFx.Ensure(); Hud.Ensure(); Callouts.Hook();
            CreateCamera();
            testMode = Has("-autotest") || Has("-perf") || Has("-shots") || Has("-lookdev");
            if (Has("-touch")) GameInput.SetScheme(Scheme.Touch);
            if (testMode) { StartCoroutine(Tests.Run(this)); return; }
            Menus.Ensure();
            Menus.ShowMain();
            if (Has("-snap")) StartCoroutine(Snap(float.Parse(Arg("-snap", "5"), System.Globalization.CultureInfo.InvariantCulture), Arg("-snapfile", "snap.png")));
            if (st.checkUpdates) Updater.CheckOnStart();
        }

        IEnumerator Snap(float delay, string file)
        {
            yield return new WaitForSecondsRealtime(delay);
            ScreenCapture.CaptureScreenshot(file);
            yield return new WaitForSecondsRealtime(1f);
            if (Has("-snapquit")) Application.Quit(0);
        }

        void CreateCamera()
        {
            var go = new GameObject("MainCamera"); DontDestroyOnLoad(go);
            go.tag = "MainCamera";
            mainCam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = QualitySettings.GetQualityLevel() >= 1 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            data.renderShadows = true;
            Cam = go.AddComponent<ShoulderCam>();
            Cam.Init();
        }

        public static void ApplyQuality(int q)
        {
            QualitySettings.SetQualityLevel(q, true);
            if (I != null && I.mainCam != null)
            {
                var data = I.mainCam.GetComponent<UniversalAdditionalCameraData>();
                data.antialiasing = q >= 1 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            }
            PostFx.I?.ApplyQuality();
        }

        // ------------------------------------------------------------------ mission flow
        public static void LoadMission(int index, int fromBeat, int cash, bool briefing)
        {
            I.StartCoroutine(I.LoadRoutine(index, fromBeat, cash, briefing));
        }

        IEnumerator LoadRoutine(int index, int fromBeat, int cash, bool briefing)
        {
            Menus.Loading(true);
            yield return null; yield return null;
            Menus.ClearBackground();
            UnloadMission();
            Hud.Prompt(null, null); Hud.Objective("");
            mission = Mission.Create(index);
            mission.Grade(PostFx.I);
            mission.onComplete = m => StartCoroutine(Finished(m));
            yield return null;
            Menus.Loading(false);
            if (briefing && !Headless)
            {
                bool go = false;
                Menus.ShowBriefing(mission, () => go = true);
                while (!go) yield return null;
            }
            Menus.HideAll();
            mission.Begin(fromBeat, cash);
            Hud.Show(true);
            Hud.Banner(mission.title, mission.place, 3.5f);
        }

        IEnumerator Finished(Mission m)
        {
            yield return new WaitForSecondsRealtime(Headless ? 0.1f : 2.5f);
            if (testMode) yield break;
            Hud.Show(false);
            SetSlowMo(1f);
            Menus.ShowResults(m);
        }

        public static void UnloadMission()
        {
            if (I.mission != null)
            {
                foreach (var s in Soldier.All.ToArray()) if (s != null) Destroy(s.gameObject);
                Destroy(I.mission.gameObject);
                I.mission = null;
                Mission.Current = null;
            }
            CoverPoint.All.Clear(); CoverSurface.All.Clear(); Interactable.All.Clear();
            UnityEngine.AI.NavMesh.RemoveAllNavMeshData();
            Aggro.Reset();
            SetSlowMo(1f);
            Hud.Show(false);
        }

        public static void SpawnPlayers(Vector3 p1, Vector3 p2, float yaw)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            var ib = Soldier.Spawn(Profile.IB, Team.Players, p1, rot, 0);
            var ts = Soldier.Spawn(Profile.Tsel, Team.Players, p2, rot, 1);
            if (AutoPlay)
            {
                var b = ib.gameObject.AddComponent<PartnerBrain>(); b.soldier = ib; b.lead = true; ib.brain = b;
            }
            else
            {
                var b = ib.gameObject.AddComponent<PlayerBrain>(); b.soldier = ib; b.cam = Cam; ib.brain = b;
            }
            var tb = ts.gameObject.AddComponent<PartnerBrain>(); tb.soldier = ts; ts.brain = tb;
            foreach (var s in new[] { ib, ts })
            {
                var me = s;
                var it = s.gameObject.AddComponent<Interactable>();
                it.prompt = "גרור (לחיצה נוספת: החייאה)"; it.radius = 1.8f;
                it.canUse = u => me.IsDowned && u != me && u.IsUp && u.state == SoldierState.Normal;
                it.onUse = u => u.StartDragging(me);
            }
            Mask.Attach(ib, SaveData.Current.maskIB);
            Mask.Attach(ts, SaveData.Current.maskTsel);
            Cam.cinematic = false;
            Cam.autoFollow = AutoPlay;
            Cam.SnapBehind(ib);
        }

        // ------------------------------------------------------------------ time & pause
        public static void SetSlowMo(float f) { SlowMo = f; }

        void Update()
        {
            if (!Paused) Time.timeScale = BaseTimeScale * SlowMo * (Aggro.OverkillActive ? 0.72f : 1f);
            else Time.timeScale = 0;
            if (GameInput.F.pausePressed && Mission.Current != null && !Mission.Current.complete && !testMode) TogglePause();
            if (Headless) return;
            UpdateCursor();
            if (GameInput.F.helpPressed && Mission.Current != null) Menus.ShowControlsOverlay();
        }

        /// The mouse cursor is hidden and locked while playing, and only shows in menus (and never with touch).
        void UpdateCursor()
        {
            bool playing = Mission.Current != null && !Mission.Current.complete && !Paused && !Menus.IsOpen && !testMode;
            bool touch = GameInput.scheme == Scheme.Touch;
            var want = playing && !touch ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != want) Cursor.lockState = want;
            bool vis = !playing && !touch && GameInput.scheme != Scheme.Pad;
            if (Cursor.visible != vis) Cursor.visible = vis;
        }

        public static void TogglePause()
        {
            Paused = !Paused;
            if (Paused) Menus.ShowPause(); else Menus.HideAll();
            AudioListener.pause = Paused;
        }

        void OnApplicationPause(bool p) { if (p && Mission.Current != null && !Paused && !testMode) TogglePause(); }

        // ------------------------------------------------------------------ feedback
        public static void Rumble(float s, float t) => GameInput.Rumble(s, t);
        public static void Hurt(float dmg) { Hud.Hurt(dmg); Cam?.Shake(Mathf.Clamp01(dmg / 60f)); }
        public static void Toast(string s) => Hud.Toast(s);
    }
}
