using UnityEditor;
using UnityEngine;

namespace IBOfTwo.EditorTools
{
    /// Import rules: Mixamo FBX -> Humanoid (animations reuse the IB avatar), CC0 textures and audio.
    public class ImportRules : AssetPostprocessor
    {
        public const string MixamoRoot = "Assets/ThirdParty/Mixamo/";
        public const string AvatarSource = "Assets/ThirdParty/Mixamo/Characters/IB.fbx";

        static readonly string[] OneShot = { "death", "enter", "exit", "tocover", "jump_up", "jump_down", "turn_90", "throw", "reload",
            "roll", "hit", "climb", "celebrate", "melee", "getup", "standup", "fall_", "drag_start", "tostand", "to_stand", "to_crouch",
            "emerge", "peek", "duck", "pickup", "taunt", "roar", "booster", "toshoot", "kneeltostand", "blindfire", "fire", "shooting",
            "shoot", "revive_cpr", "jump" };
        public static bool IsLoop(string n)
        {
            n = n.ToLowerInvariant();
            if (n.Contains("jump_loop") || n.Contains("rope_pull") || n.Contains("revive_giver") || n.Contains("firecrouch")) return true;
            foreach (var k in OneShot) if (n.Contains(k)) return false;
            return true;
        }

        void OnPreprocessModel()
        {
            if (assetPath.StartsWith("Assets/ThirdParty/PolyHaven/Models/"))
            {
                var pm = (ModelImporter)assetImporter;
                pm.bakeAxisConversion = true;
                pm.importAnimation = false; pm.importCameras = false; pm.importLights = false;
                return;
            }
            if (!assetPath.StartsWith(MixamoRoot)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.importCameras = false; mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            if (assetPath.Contains("/Animations/"))
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                var src = AssetDatabase.LoadAssetAtPath<Avatar>(AvatarSource);
                if (src != null) { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = src; }
                else mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
            else
            {
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = false;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(MixamoRoot + "Animations/")) return;
            var mi = (ModelImporter)assetImporter;
            var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            bool loop = IsLoop(name);
            for (int i = 0; i < clips.Length; i++)
            {
                var c = clips[i];
                c.name = name;
                c.loopTime = loop; c.loopPose = loop;
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
                // Rifle cover idle = the held end pose of Mixamo's "Taking Cover Against A Wall With Rifle".
                if (name == "CoverRifle_Idle") { c.firstFrame = Mathf.Max(c.firstFrame, c.lastFrame - 14); c.loopTime = true; c.loopPose = true; }
                clips[i] = c;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            var ti = (TextureImporter)assetImporter;
            if (assetPath.StartsWith("Assets/ThirdParty/PolyHaven/") || assetPath.StartsWith("Assets/ThirdParty/Mixamo/"))
            {
                string l = assetPath.ToLowerInvariant();
                if (l.Contains("_nor_gl") || l.Contains("normal")) ti.textureType = TextureImporterType.NormalMap;
                if (l.Contains("_rough") || l.Contains("_metal") || l.Contains("_ao") || l.Contains("_arm") || l.Contains("specular"))
                    ti.sRGBTexture = false;
                ti.maxTextureSize = 2048;
                var a = ti.GetPlatformTextureSettings("Android");
                a.overridden = true; a.maxTextureSize = 1024; a.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(a);
            }
            if (assetPath.Contains("/HDRI/"))
            {
                if (assetPath.EndsWith("_4k.hdr"))
                {
                    // Panoramic sky: one 2D lat-long image, no mipmaps (no seam where the image wraps), clamped at the poles.
                    ti.textureShape = TextureImporterShape.Texture2D; ti.sRGBTexture = true; ti.mipmapEnabled = false;
                    ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.filterMode = FilterMode.Bilinear;
                    ti.maxTextureSize = 4096; ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    var an = ti.GetPlatformTextureSettings("Android"); an.overridden = true; an.maxTextureSize = 2048; an.format = TextureImporterFormat.ASTC_HDR_6x6; ti.SetPlatformTextureSettings(an);
                }
                else { ti.textureShape = TextureImporterShape.TextureCube; ti.sRGBTexture = true; ti.maxTextureSize = 2048; }
            }
        }

        void OnPreprocessAudio()
        {
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            bool music = assetPath.Contains("/music/") || assetPath.Contains("/amb/");
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.75f;
            ai.defaultSampleSettings = s;
            ai.forceToMono = !music;
            ai.loadInBackground = music;
        }
    }
}
