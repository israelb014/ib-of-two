using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IBOfTwo.EditorTools
{
    /// Player settings, layers, URP quality tiers (Mobile / PC) and the single boot scene.
    public static class ProjectConfig
    {
        public const string Version = "1.2.0";
        public const int AndroidCode = 3;
        public const string Bundle = "com.israelb014.iboftwo";

        public static void Apply()
        {
            PlayerSettings.companyName = "israelb014";
            PlayerSettings.productName = "IB of Two";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Bundle);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, Bundle);
            PlayerSettings.Android.bundleVersionCode = AndroidCode;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = false;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
            // New input system only.
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps != null)
            {
                var so = new SerializedObject(ps);
                var p = so.FindProperty("activeInputHandler");
                if (p != null) { p.intValue = 1; so.ApplyModifiedProperties(); }
            }
            Layers();
            Pipelines();
            Physics.gravity = new Vector3(0, -20f, 0);
            Time.fixedDeltaTime = 1f / 50f;
        }

        static void Layers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            void Set(int i, string n) { layers.GetArrayElementAtIndex(i).stringValue = n; }
            Set(8, "Character"); Set(9, "Shield"); Set(10, "NoNav");
            tm.ApplyModifiedProperties();
        }

        static void Pipelines()
        {
            var mobile = MakePipeline("Assets/Settings/URP_Mobile", false);
            var pc = MakePipeline("Assets/Settings/URP_PC", true);
            GraphicsSettings.defaultRenderPipeline = pc;

            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = qs.FindProperty("m_QualitySettings");
            while (levels.arraySize < 2) levels.InsertArrayElementAtIndex(0);
            while (levels.arraySize > 2) levels.DeleteArrayElementAtIndex(levels.arraySize - 1);
            void Level(int i, string name, RenderPipelineAsset rp, int shadowDist, bool soft, int aa, int vsync, float lod)
            {
                var l = levels.GetArrayElementAtIndex(i);
                l.FindPropertyRelative("name").stringValue = name;
                l.FindPropertyRelative("customRenderPipeline").objectReferenceValue = rp;
                l.FindPropertyRelative("shadowDistance").floatValue = shadowDist;
                l.FindPropertyRelative("vSyncCount").intValue = vsync;
                l.FindPropertyRelative("lodBias").floatValue = lod;
                l.FindPropertyRelative("antiAliasing").intValue = aa;
                l.FindPropertyRelative("skinWeights").intValue = i == 0 ? 2 : 4;
                l.FindPropertyRelative("anisotropicTextures").intValue = i == 0 ? 0 : 2;
                l.FindPropertyRelative("globalTextureMipmapLimit").intValue = 0;
            }
            Level(0, "Mobile", mobile, 35, false, 0, 0, 0.6f);
            Level(1, "PC", pc, 80, true, 0, 1, 1.5f);
            var perPlatform = qs.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < perPlatform.arraySize; i++)
            {
                var e = perPlatform.GetArrayElementAtIndex(i);
                string key = e.FindPropertyRelative("first").stringValue;
                e.FindPropertyRelative("second").intValue = key == "Android" || key == "iPhone" ? 0 : 1;
            }
            qs.FindProperty("m_CurrentQuality").intValue = 1;
            qs.ApplyModifiedProperties();
        }

        static void AddFeature(UniversalRendererData rd, string typeName, string name, System.Action<ScriptableRendererFeature> config)
        {
            if (rd.rendererFeatures.Any(f => f != null && f.GetType().Name == typeName)) return;
            var t = typeof(UniversalRendererData).Assembly.GetTypes().FirstOrDefault(x => x.Name == typeName);
            if (t == null) { Debug.LogWarning("SETUP no feature " + typeName); return; }
            var feat = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t);
            feat.name = name;
            AssetDatabase.AddObjectToAsset(feat, rd);
            rd.rendererFeatures.Add(feat);
            var so = new SerializedObject(rd);
            var map = so.FindProperty("m_RendererFeatureMap");
            if (map != null)
            {
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out _, out long id);
                map.InsertArrayElementAtIndex(map.arraySize);
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            config?.Invoke(feat);
            Debug.Log("SETUP feature " + name);
        }

        static UniversalRenderPipelineAsset MakePipeline(string path, bool high)
        {
            var rdPath = path + "_Renderer.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdPath);
            if (rd == null)
            {
                rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rd, rdPath);
                // Hook up default post-process resources.
                ResourceReloader.TryReloadAllNullIn(rd, UniversalRenderPipelineAsset.packagePath);
            }
            rd.renderingMode = RenderingMode.Forward;
            rd.depthPrimingMode = high ? DepthPrimingMode.Auto : DepthPrimingMode.Disabled;
            if (high) AddFeature(rd, "DecalRendererFeature", "Decals", feat =>
            {
                // Screen-space technique: works without the DBuffer and stays cheap.
                var so = new SerializedObject(feat);
                var tech = so.FindProperty("m_Settings.technique"); if (tech != null) tech.intValue = 2; // ScreenSpace
                var nb = so.FindProperty("m_Settings.screenSpaceSettings.normalBlend"); if (nb != null) nb.intValue = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
            });
            if (high && !rd.rendererFeatures.Any(f => f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion"))
            {
                var t = typeof(UniversalRendererData).Assembly.GetTypes().FirstOrDefault(x => x.Name == "ScreenSpaceAmbientOcclusion");
                if (t != null)
                {
                    var feat = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t);
                    feat.name = "SSAO";
                    AssetDatabase.AddObjectToAsset(feat, rd);
                    rd.rendererFeatures.Add(feat);
                    var so = new SerializedObject(rd);
                    var map = so.FindProperty("m_RendererFeatureMap");
                    if (map != null)
                    {
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out _, out long id);
                        map.InsertArrayElementAtIndex(map.arraySize);
                        map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                        so.ApplyModifiedProperties();
                    }
                }
            }
            EditorUtility.SetDirty(rd);

            var aPath = path + ".asset";
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(aPath);
            if (a == null) { a = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(a, aPath); }
            a.supportsHDR = high;
            a.msaaSampleCount = high ? 4 : 1;
            a.renderScale = high ? 1f : 0.8f;
            a.shadowDistance = high ? 80f : 35f;
            a.shadowCascadeCount = high ? 4 : 1;
            a.supportsCameraDepthTexture = high;
            a.supportsCameraOpaqueTexture = false;
            a.useSRPBatcher = true;
            var so2 = new SerializedObject(a);
            void SetInt(string n, int v) { var p = so2.FindProperty(n); if (p != null) p.intValue = v; }
            void SetBool(string n, bool v) { var p = so2.FindProperty(n); if (p != null) p.boolValue = v; }
            void SetFloat(string n, float v) { var p = so2.FindProperty(n); if (p != null) p.floatValue = v; }
            SetInt("m_MainLightShadowmapResolution", high ? 4096 : 1024);
            SetBool("m_MainLightShadowsSupported", true);
            SetBool("m_AdditionalLightShadowsSupported", high);
            SetInt("m_AdditionalLightsRenderingMode", high ? 1 : 1);
            SetInt("m_AdditionalLightsPerObjectLimit", high ? 8 : 2);
            SetBool("m_SoftShadowsSupported", high);
            SetInt("m_ColorGradingMode", high ? 1 : 0);
            SetInt("m_ColorGradingLutSize", high ? 32 : 16);
            SetFloat("m_ShadowDepthBias", 1f); SetFloat("m_ShadowNormalBias", 1f);
            SetInt("m_UpscalingFilter", 0);
            so2.ApplyModifiedProperties();
            EditorUtility.SetDirty(a);
            return a;
        }

        public static void Scene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boot = new GameObject("Boot");
            var t = Type.GetType("IBOfTwo.Boot, Assembly-CSharp");
            if (t != null) boot.AddComponent(t);
            // All lighting is real-time and levels are built at runtime: no baked/realtime GI and no auto-generate,
            // otherwise the editor runs Enlighten on every runtime-static object and stalls.
            const string lsPath = "Assets/Settings/Lighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (ls == null) { ls = new LightingSettings(); AssetDatabase.CreateAsset(ls, lsPath); }
            ls.bakedGI = false; ls.realtimeGI = false; ls.autoGenerate = false;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        }
    }
}
