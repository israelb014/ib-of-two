using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

namespace IBOfTwo
{
    /// Checks GitHub Releases on start. If a newer version exists, offers to update:
    /// Android downloads and installs the APK; Windows/Linux download the package, extract it, and a detached helper
    /// script swaps the files after the game exits and starts the new version. Every failure ends in a Hebrew message
    /// with a link to the download page — never silence.
    /// Test switches: -updatetest (use the "updater-test" pre-release instead of latest), -fakeversion X, -autoupdate.
    public class Updater : MonoBehaviour
    {
        public const string Repo = "israelb014/ib-of-two";
        public const string Page = "https://israelb014.github.io/ib-of-two/";
        public const string ApkName = "ib-of-two.apk", WinName = "ib-of-two-windows.zip", LinuxName = "ib-of-two-linux.tar.gz";
        const string TestTag = "updater-test";
        static Updater I;
        [Serializable] class Asset { public string name; public string browser_download_url; public long size; }
        [Serializable] class Release { public string tag_name; public string body; public Asset[] assets; }

        static bool Has(string a) => Array.IndexOf(App.Args, a) >= 0;
        static string Arg(string a) { int i = Array.IndexOf(App.Args, a); return i >= 0 && i + 1 < App.Args.Length ? App.Args[i + 1] : null; }
        static string CurrentVersion => Arg("-fakeversion") ?? App.Version;
        static string Persist => Application.persistentDataPath;
        static bool Desktop => Application.platform == RuntimePlatform.LinuxPlayer || Application.platform == RuntimePlatform.WindowsPlayer;

        public static void CheckOnStart()
        {
            if (I != null || App.Headless) return;
            var go = new GameObject("Updater"); DontDestroyOnLoad(go);
            I = go.AddComponent<Updater>();
            I.StartCoroutine(I.Startup());
        }

        public static bool Newer(string tag, string current)
        {
            tag = tag.TrimStart('v', 'V');
            var a = tag.Split('.'); var b = current.Split('.');
            for (int i = 0; i < Mathf.Max(a.Length, b.Length); i++)
            {
                int x = i < a.Length && int.TryParse(a[i], out var xa) ? xa : 0;
                int y = i < b.Length && int.TryParse(b[i], out var yb) ? yb : 0;
                if (x != y) return x > y;
            }
            return false;
        }

        /// Release notes as plain Hebrew lines: no Markdown markers, one short line per bullet.
        public static string[] CleanNotes(string body)
        {
            var lines = new System.Collections.Generic.List<string>();
            foreach (var raw in (body ?? "").Replace("\r", "").Split('\n'))
            {
                string l = raw.Trim();
                if (l.Length == 0) continue;
                l = Regex.Replace(l, @"^#+\s*", "");
                bool bullet = Regex.IsMatch(l, @"^[-*•]\s+");
                l = Regex.Replace(l, @"^[-*•]\s+", "");
                l = Regex.Replace(l, @"\*\*|__|`|~~", "");
                l = Regex.Replace(l, @"(?<!\w)[*_](\S[^*_]*?)[*_](?!\w)", "$1");
                l = Regex.Replace(l, @"\[([^\]]+)\]\([^)]+\)", "$1");
                if (l.Length > 90) l = l.Substring(0, 87).TrimEnd() + "...";
                lines.Add(bullet ? "• " + l : l);
                if (lines.Count >= 7) break;
            }
            return lines.ToArray();
        }

        IEnumerator Startup()
        {
            // Result of an update that ran while the game was closed.
            string err = Path.Combine(Persist, "update_error.txt"), pending = Path.Combine(Persist, "update_pending.txt");
            yield return new WaitForSecondsRealtime(1.5f);
            if (File.Exists(err))
            {
                string why = "";
                try { why = File.ReadAllText(err).Trim(); File.Delete(err); } catch { }
                Fail("העדכון לא הושלם. קבצי המשחק לא הוחלפו." + (why.Length > 0 ? "\n" + why : ""));
            }
            else if (File.Exists(pending))
            {
                string want = "";
                try { want = File.ReadAllText(pending).Trim(); File.Delete(pending); } catch { }
                if (!Newer(want, App.Version)) { Hud.Toast($"המשחק עודכן לגרסה {App.Version}"); UnityEngine.Debug.Log("UPDATE OK " + App.Version); }
                else Fail($"העדכון לגרסה {want} לא הושלם. הגרסה המותקנת עדיין {App.Version}.");
            }
            yield return Check();
        }

        IEnumerator Check()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            string url = Has("-updatetest") ? $"https://api.github.com/repos/{Repo}/releases/tags/{TestTag}" : $"https://api.github.com/repos/{Repo}/releases/latest";
            using (var req = UnityWebRequest.Get(url))
            {
                req.SetRequestHeader("User-Agent", "IBofTwo-Updater");
                req.timeout = 15;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { UnityEngine.Debug.Log("UPDATE check failed: " + req.error); yield break; }
                Release r = null;
                try { r = JsonUtility.FromJson<Release>(req.downloadHandler.text); } catch { }
                if (r == null || string.IsNullOrEmpty(r.tag_name)) yield break;
                string tag = Has("-updatetest") ? (Arg("-testversion") ?? "99.0.0") : r.tag_name;
                if (!Newer(tag, CurrentVersion)) { UnityEngine.Debug.Log($"UPDATE none ({r.tag_name} vs {CurrentVersion})"); yield break; }
                string want = Application.platform == RuntimePlatform.Android ? ApkName : Application.platform == RuntimePlatform.WindowsPlayer ? WinName : LinuxName;
                Asset asset = null;
                foreach (var a in r.assets ?? new Asset[0]) if (a.name == want) asset = a;
                if (asset == null) { UnityEngine.Debug.Log("UPDATE no asset " + want); yield break; }
                UnityEngine.Debug.Log("UPDATE available " + r.tag_name);
                if (Has("-autoupdate")) { StartCoroutine(Run(asset, tag)); yield break; }
                Menus.ShowUpdate(r.tag_name.TrimStart('v'), CleanNotes(r.body), () => StartCoroutine(Run(asset, tag)));
            }
        }

        static void Fail(string msg)
        {
            UnityEngine.Debug.Log("UPDATE FAILED " + msg.Replace('\n', ' '));
            UpdateUi.Close();
            Menus.ShowMessage("העדכון נכשל", msg + "\nאפשר להוריד את הגרסה החדשה ידנית מדף ההורדה.", "לדף ההורדה", () => Application.OpenURL(Page));
        }

        IEnumerator Run(Asset a, string version)
        {
            UpdateUi.Show($"מעדכן לגרסה {version.TrimStart('v')}");
            string gameDir = Path.GetDirectoryName(Application.dataPath);
            if (Desktop && !Writable(gameDir)) { Fail("אין הרשאת כתיבה לתיקייה שבה המשחק מותקן:\n" + gameDir); yield break; }
            string dir = Path.Combine(Application.temporaryCachePath, "update");
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir); }
            catch (Exception e) { Fail("לא הצלחנו להכין תיקייה זמנית: " + e.Message); yield break; }
            string file = Path.Combine(dir, a.name);
            string error = null;
            using (var req = new UnityWebRequest(a.browser_download_url, UnityWebRequest.kHttpVerbGET))
            {
                req.downloadHandler = new DownloadHandlerFile(file) { removeFileOnAbort = true };
                req.SetRequestHeader("User-Agent", "IBofTwo-Updater");
                var op = req.SendWebRequest();
                float total = a.size > 0 ? a.size / 1048576f : 0f;
                while (!op.isDone)
                {
                    float got = req.downloadedBytes / 1048576f;
                    UpdateUi.Set(req.downloadProgress, total > 0 ? $"מוריד... {got:0} מתוך {total:0} מ\"ב" : $"מוריד... {got:0} מ\"ב");
                    yield return null;
                }
                if (req.result != UnityWebRequest.Result.Success) error = "ההורדה נכשלה: " + req.error;
            }
            if (error != null) { Fail(error); yield break; }
            long len = File.Exists(file) ? new FileInfo(file).Length : 0;
            if (a.size > 0 && len != a.size) { Fail($"הקובץ שהורד חסר ({len / 1048576} מתוך {a.size / 1048576} מ\"ב)."); yield break; }
            UpdateUi.Set(1f, "ההורדה הושלמה.");
            if (Application.platform == RuntimePlatform.Android) { InstallApk(file); yield break; }
            if (!Desktop) { Fail("עדכון אוטומטי אינו נתמך בפלטפורמה הזו."); yield break; }

            // Extract off the main thread so the progress window keeps drawing.
            UpdateUi.Set(1f, "מחלץ קבצים...");
            string stage = Path.Combine(dir, "stage");
            bool done = false;
            var th = new Thread(() =>
            {
                try
                {
                    Directory.CreateDirectory(stage);
                    if (file.EndsWith(".zip")) System.IO.Compression.ZipFile.ExtractToDirectory(file, stage);
                    else
                    {
                        var p = Process.Start(new ProcessStartInfo("tar", $"-xzf \"{file}\" -C \"{stage}\"") { UseShellExecute = false, RedirectStandardError = true, CreateNoWindow = true });
                        string se = p.StandardError.ReadToEnd(); p.WaitForExit();
                        if (p.ExitCode != 0) error = "החילוץ נכשל: " + se.Trim();
                    }
                }
                catch (Exception e) { error = "החילוץ נכשל: " + e.Message; }
                done = true;
            });
            th.Start();
            while (!done) yield return null;
            if (error != null) { Fail(error); yield break; }
            var tops = Directory.GetDirectories(stage);
            string src = tops.Length == 1 && Directory.GetFiles(stage).Length == 0 ? tops[0] : stage;
            string exeName = Application.platform == RuntimePlatform.WindowsPlayer ? "IB of Two.exe" : "IBofTwo.x86_64";
            if (!File.Exists(Path.Combine(src, exeName))) { Fail("החבילה שהורדה לא מכילה את קובץ המשחק."); yield break; }
            try { File.Delete(file); } catch { }

            UpdateUi.Set(1f, "המשחק ייסגר ויופעל מחדש בגרסה החדשה...");
            try
            {
                File.WriteAllText(Path.Combine(Persist, "update_pending.txt"), version.TrimStart('v'));
                LaunchHelper(src, gameDir, Path.Combine(gameDir, exeName), stage);
            }
            catch (Exception e) { Fail("לא הצלחנו להפעיל את סקריפט העדכון: " + e.Message); yield break; }
            UnityEngine.Debug.Log("UPDATE helper started, quitting");
            yield return new WaitForSecondsRealtime(1.2f);
            Application.Quit();
        }

        static bool Writable(string dir)
        {
            try { string p = Path.Combine(dir, ".ib_write_test"); File.WriteAllText(p, "x"); File.Delete(p); return true; }
            catch { return false; }
        }

        static void LaunchHelper(string src, string gameDir, string exe, string stage)
        {
            int pid = Process.GetCurrentProcess().Id;
            string log = Path.Combine(Persist, "update.log"), err = Path.Combine(Persist, "update_error.txt");
            if (Application.platform == RuntimePlatform.WindowsPlayer)
            {
                string bat = Path.Combine(Path.GetDirectoryName(stage), "update.bat");
                File.WriteAllText(bat,
                    "@echo off\r\n" +
                    ":wait\r\n" +
                    $"tasklist /FI \"PID eq {pid}\" 2>nul | find \"{pid}\" >nul && (timeout /t 1 /nobreak >nul & goto wait)\r\n" +
                    "timeout /t 1 /nobreak >nul\r\n" +
                    $"robocopy \"{src}\" \"{gameDir}\" /E /R:5 /W:1 /NFL /NDL /NP >> \"{log}\"\r\n" +
                    $"if %ERRORLEVEL% GEQ 8 (echo robocopy failed with code %ERRORLEVEL% > \"{err}\")\r\n" +
                    $"rmdir /S /Q \"{stage}\"\r\n" +
                    $"start \"\" /D \"{gameDir}\" \"{exe}\"\r\n");
                Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"\"{bat}\"\"") { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
            }
            else
            {
                string sh = Path.Combine(Path.GetDirectoryName(stage), "update.sh");
                File.WriteAllText(sh,
                    "#!/bin/sh\n" +
                    $"exec >>\"{log}\" 2>&1\n" +
                    "echo \"update $(date)\"\n" +
                    $"while kill -0 {pid} 2>/dev/null; do sleep 0.5; done\n" +
                    "sleep 1\n" +
                    $"if cp -rf \"{src}/.\" \"{gameDir}/\"; then\n" +
                    $"  chmod +x \"{exe}\"\n" +
                    $"  rm -rf \"{stage}\"\n" +
                    "  echo copied\n" +
                    "else\n" +
                    $"  echo \"cp failed\" > \"{err}\"\n" +
                    "fi\n" +
                    $"cd \"{gameDir}\" && nohup \"{exe}\" >/dev/null 2>&1 &\n");
                // setsid: the helper must survive the game's exit.
                string runner = File.Exists("/usr/bin/setsid") || File.Exists("/bin/setsid") ? "setsid" : "/bin/sh";
                string args = runner == "setsid" ? $"/bin/sh \"{sh}\"" : $"\"{sh}\"";
                Process.Start(new ProcessStartInfo(runner, args) { UseShellExecute = false, CreateNoWindow = true });
            }
        }

        static string pendingApk;

        static void InstallApk(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                UpdateUi.Set(1f, "פותח את מסך ההתקנה של אנדרואיד...");
                bool opened;
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var inst = new AndroidJavaClass("com.israelb014.iboftwo.Installer"))
                    opened = inst.CallStatic<bool>("install", act, path);
                if (opened) { pendingApk = null; UnityEngine.Debug.Log("UPDATE installer launched"); I.StartCoroutine(CloseLater()); }
                else
                {
                    // Sent to "install unknown apps" settings; retry with the same file when the player comes back.
                    pendingApk = path;
                    UpdateUi.Set(1f, "אשרו \"התקנת אפליקציות לא מוכרות\" וחזרו למשחק.");
                    UnityEngine.Debug.Log("UPDATE waiting for install permission");
                }
            }
            catch (Exception e) { Fail("לא הצלחנו לפתוח את ההתקנה: " + e.Message); }
#else
            Fail("התקנת APK אפשרית רק באנדרואיד.");
#endif
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus && pendingApk != null && File.Exists(pendingApk)) InstallApk(pendingApk);
        }

        static IEnumerator CloseLater() { yield return new WaitForSecondsRealtime(3f); UpdateUi.Close(); }
    }

    /// Progress window for the updater, on its own top-most canvas (visible over menus and missions).
    public static class UpdateUi
    {
        static Canvas canvas; static UnityEngine.UI.Image fill; static RTLTMPro.RTLTextMeshPro status, pct;

        public static void Show(string title)
        {
            Close();
            canvas = Ui.Canvas("UpdateUI", 200);
            Ui.Image(Ui.Fill(canvas.transform), new Color(0, 0, 0, 0.6f));
            var p = Ui.Rect(canvas.transform, "panel", new Vector2(0.25f, 0.36f), new Vector2(0.75f, 0.64f), Vector2.zero, Vector2.zero);
            Ui.Image(p, new Color(0.06f, 0.07f, 0.05f, 0.98f));
            Ui.Text(Ui.Rect(p, "t", new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero), title, 42, Ui.Accent, TMPro.TextAlignmentOptions.Right, true);
            var bar = Ui.Rect(p, "bar", new Vector2(0.05f, 0.38f), new Vector2(0.95f, 0.52f), Vector2.zero, Vector2.zero);
            Ui.Image(bar, new Color(0.15f, 0.16f, 0.13f));
            var f = Ui.Rect(bar, "fill", Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
            fill = Ui.Image(f, Ui.Accent); fill.type = UnityEngine.UI.Image.Type.Filled; fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Right; fill.fillAmount = 0;
            status = Ui.Text(Ui.Rect(p, "s", new Vector2(0.05f, 0.08f), new Vector2(0.75f, 0.32f), Vector2.zero, Vector2.zero), "מתחבר...", 30, Ui.Sand, TMPro.TextAlignmentOptions.Right);
            pct = Ui.Text(Ui.Rect(p, "p", new Vector2(0.05f, 0.08f), new Vector2(0.3f, 0.32f), Vector2.zero, Vector2.zero), "0%", 30, Color.white, TMPro.TextAlignmentOptions.Left, true);
        }

        public static void Set(float progress, string text)
        {
            if (canvas == null) return;
            fill.fillAmount = Mathf.Clamp01(progress);
            pct.text = $"{Mathf.RoundToInt(Mathf.Clamp01(progress) * 100)}%";
            if (status.text != text) status.text = text;
        }

        public static void Close() { if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject); canvas = null; }
    }
}
