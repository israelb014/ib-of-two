using System.Collections;
using System.IO;
using UnityEngine;

namespace IBOfTwo
{
    /// Screenshot capture for checks and the download page: -shots [-menu] -mission 0,1 -beat N -interval 5 -count 6 -outdir <dir>
    public static class Shots
    {
        static string Arg(string a, string def = null) { int i = System.Array.IndexOf(App.Args, a); return i >= 0 && i + 1 < App.Args.Length ? App.Args[i + 1] : def; }
        static bool Has(string a) => System.Array.IndexOf(App.Args, a) >= 0;
        static string dir;

        static IEnumerator Snap(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log("TEST SHOT " + name);
        }

        public static IEnumerator Run(App app)
        {
            dir = Arg("-outdir", Path.Combine(Application.persistentDataPath, "shots"));
            Directory.CreateDirectory(dir);
            App.BaseTimeScale = 1f;
            float interval = float.Parse(Arg("-interval", "6"), System.Globalization.CultureInfo.InvariantCulture);
            int count = int.Parse(Arg("-count", "5"));
            if (Has("-menu"))
            {
                App.AutoPlay = false;
                Menus.Ensure(); Menus.ShowMain();
                yield return new WaitForSecondsRealtime(5f); yield return Snap("menu_main");
                Menus.ShowMasks(Menus.ShowMain); yield return new WaitForSecondsRealtime(3f); yield return Snap("menu_masks");
                Menus.ShowShop(Menus.ShowMain); yield return new WaitForSecondsRealtime(1.5f); yield return Snap("menu_shop");
                Menus.ShowSettings(Menus.ShowMain); yield return new WaitForSecondsRealtime(1f); yield return Snap("menu_settings");
                App.AutoPlay = true;
            }
            foreach (var part in Arg("-mission", "0").Split(','))
            {
                int mi = int.Parse(part);
                bool brief = Has("-briefing");
                App.LoadMission(mi, int.Parse(Arg("-beat", "0")), 0, brief);
                if (brief)
                {
                    yield return new WaitForSecondsRealtime(8f);
                    yield return Snap($"m{mi + 1}_briefing");
                    var start = Object.FindAnyObjectByType<UnityEngine.UI.Button>();
                    foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>()) if (b.name.Contains("התחל")) start = b;
                    start?.onClick.Invoke();
                }
                yield return new WaitUntil(() => Mission.Current != null && Mission.Current.beat != null);
                for (int k = 0; k < count; k++)
                {
                    yield return new WaitForSecondsRealtime(interval);
                    yield return Snap($"m{mi + 1}_{k:00}");
                    if (Mission.Current == null || Mission.Current.complete) break;
                }
                App.UnloadMission();
                yield return null;
            }
            Tests.Quit(0);
        }
    }
}
