using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace IBOfTwo
{
    /// Checks GitHub Releases on start. If a newer version exists, offers to update:
    /// Android downloads and installs the APK; PC downloads the package and swaps files after the game exits.
    public class Updater : MonoBehaviour
    {
        public const string Repo = "israelb014/ib-of-two";
        public const string ApkName = "ib-of-two.apk", WinName = "ib-of-two-windows.zip", LinuxName = "ib-of-two-linux.tar.gz";
        static Updater I;
        [Serializable] class Asset { public string name; public string browser_download_url; public long size; }
        [Serializable] class Release { public string tag_name; public string body; public Asset[] assets; }

        public static void CheckOnStart()
        {
            if (I != null || App.Headless) return;
            var go = new GameObject("Updater"); DontDestroyOnLoad(go);
            I = go.AddComponent<Updater>();
            I.StartCoroutine(I.Check());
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

        IEnumerator Check()
        {
            yield return new WaitForSecondsRealtime(2f);
            using (var req = UnityWebRequest.Get($"https://api.github.com/repos/{Repo}/releases/latest"))
            {
                req.SetRequestHeader("User-Agent", "IBofTwo-Updater");
                req.timeout = 10;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) yield break;
                Release r = null;
                try { r = JsonUtility.FromJson<Release>(req.downloadHandler.text); } catch { }
                if (r == null || string.IsNullOrEmpty(r.tag_name) || !Newer(r.tag_name, App.Version)) yield break;
                string want = Application.platform == RuntimePlatform.Android ? ApkName : Application.platform == RuntimePlatform.WindowsPlayer ? WinName : LinuxName;
                Asset asset = null;
                foreach (var a in r.assets ?? new Asset[0]) if (a.name == want) asset = a;
                if (asset == null) yield break;
                string notes = r.body ?? "";
                if (notes.Length > 220) notes = notes.Substring(0, 220) + "...";
                Menus.ShowUpdate(r.tag_name, notes, () => StartCoroutine(Download(asset)));
            }
        }

        IEnumerator Download(Asset a)
        {
            string dir = Path.Combine(Application.temporaryCachePath, "update");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, a.name);
            Hud.Toast("מוריד עדכון...");
            using (var req = new UnityWebRequest(a.browser_download_url, UnityWebRequest.kHttpVerbGET))
            {
                req.downloadHandler = new DownloadHandlerFile(file) { removeFileOnAbort = true };
                req.SetRequestHeader("User-Agent", "IBofTwo-Updater");
                var op = req.SendWebRequest();
                while (!op.isDone) { Hud.Toast($"מוריד עדכון... {Mathf.RoundToInt(req.downloadProgress * 100)}%"); yield return null; }
                if (req.result != UnityWebRequest.Result.Success) { Menus.ShowMessage("העדכון נכשל", "לא הצלחנו להוריד את העדכון. נסו שוב מאוחר יותר."); yield break; }
            }
            if (Application.platform == RuntimePlatform.Android) InstallApk(file);
            else ApplyDesktop(file, dir);
        }

        static void InstallApk(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var inst = new AndroidJavaClass("com.israelb014.iboftwo.Installer"))
                    inst.CallStatic("install", act, path);
            }
            catch (Exception e) { Menus.ShowMessage("העדכון נכשל", e.Message); }
#endif
        }

        static void ApplyDesktop(string archive, string dir)
        {
            try
            {
                string stage = Path.Combine(dir, "stage");
                if (Directory.Exists(stage)) Directory.Delete(stage, true);
                Directory.CreateDirectory(stage);
                string gameDir = Path.GetDirectoryName(Application.dataPath);
                if (archive.EndsWith(".zip")) System.IO.Compression.ZipFile.ExtractToDirectory(archive, stage);
                else Process.Start(new ProcessStartInfo("tar", $"-xzf \"{archive}\" -C \"{stage}\"") { UseShellExecute = false })?.WaitForExit();
                // The package contains a single top folder.
                var tops = Directory.GetDirectories(stage);
                string src = tops.Length == 1 && Directory.GetFiles(stage).Length == 0 ? tops[0] : stage;
                int pid = Process.GetCurrentProcess().Id;
                if (Application.platform == RuntimePlatform.WindowsPlayer)
                {
                    string exe = Path.Combine(gameDir, "IB of Two.exe");
                    string bat = Path.Combine(dir, "update.bat");
                    File.WriteAllText(bat, $"@echo off\r\n:wait\r\ntasklist /FI \"PID eq {pid}\" | find \"{pid}\" >nul && (timeout /t 1 >nul & goto wait)\r\nxcopy /E /Y /Q \"{src}\\*\" \"{gameDir}\\\"\r\nstart \"\" \"{exe}\"\r\n");
                    Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"{bat}\"") { CreateNoWindow = true, UseShellExecute = false });
                }
                else
                {
                    string exe = Path.Combine(gameDir, "IBofTwo.x86_64");
                    string sh = Path.Combine(dir, "update.sh");
                    File.WriteAllText(sh, $"#!/bin/sh\nwhile kill -0 {pid} 2>/dev/null; do sleep 1; done\ncp -rf \"{src}/.\" \"{gameDir}/\"\nchmod +x \"{exe}\"\n\"{exe}\" &\n");
                    Process.Start(new ProcessStartInfo("/bin/sh", $"\"{sh}\"") { UseShellExecute = false });
                }
                Application.Quit();
            }
            catch (Exception e) { Menus.ShowMessage("העדכון נכשל", e.Message); }
        }
    }
}
