using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IBOfTwo.EditorTools
{
    /// Local builds only (Mixamo files must not leave this machine): Linux, Windows, Android (signed APK).
    public static class Build
    {
        static string[] Scenes => new[] { "Assets/Scenes/Main.unity" };
        static bool Dev => Environment.GetCommandLineArgs().Contains("-dev");

        static void Run(BuildTarget target, BuildTargetGroup group, string path)
        {
            ProjectConfig.Apply();
            EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
            var opts = new BuildPlayerOptions { scenes = Scenes, target = target, targetGroup = group, locationPathName = path, options = Dev ? BuildOptions.Development : BuildOptions.None };
            var r = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"BUILD {target} {r.summary.result} {r.summary.totalSize / 1048576} MB errors={r.summary.totalErrors} -> {path}");
            if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        public static void Linux() => Run(BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, "Builds/Linux/IBofTwo.x86_64");
        public static void Windows() => Run(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, "Builds/Windows/IB of Two.exe");

        public static void Android()
        {
            string ks = Environment.GetEnvironmentVariable("IBOT_KEYSTORE");
            string pass = Environment.GetEnvironmentVariable("IBOT_KEYSTORE_PASS");
            if (!string.IsNullOrEmpty(ks) && File.Exists(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ks;
                PlayerSettings.Android.keystorePass = pass;
                PlayerSettings.Android.keyaliasName = "iboftwo";
                PlayerSettings.Android.keyaliasPass = pass;
            }
            else Debug.LogWarning("BUILD no keystore: debug signed");
            EditorUserBuildSettings.buildAppBundle = false;
            Run(BuildTarget.Android, BuildTargetGroup.Android, "Builds/Android/ib-of-two.apk");
            PlayerSettings.Android.keystorePass = ""; PlayerSettings.Android.keyaliasPass = "";
        }
    }
}
