using System.Linq;
using UnityEditor;
using UnityEngine;

namespace IBOfTwo.EditorTools
{
    public static class Probe
    {
        public static void Run()
        {
            foreach (var path in new[] { "Assets/ThirdParty/Mixamo/Characters/IB.fbx", "Assets/ThirdParty/Mixamo/Characters/Boss.fbx" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) { Debug.Log("PROBE missing " + path); continue; }
                var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>();
                Debug.Log($"PROBE {path} renderers={smr.Length} " + string.Join(" | ", smr.Select(r => r.name + ":" + string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "(" + m.shader.name + "," + (m.mainTexture ? m.mainTexture.name : "-") + ")" : "null")))));
                var anim = go.GetComponent<Animator>();
                Debug.Log($"PROBE avatar={(anim && anim.avatar ? anim.avatar.isHuman.ToString() : "none")} bounds={smr.Select(r => r.bounds.size.ToString()).FirstOrDefault()}");
                var t = go.transform.GetComponentsInChildren<Transform>().Take(12).Select(x => x.name);
                Debug.Log("PROBE bones " + string.Join(",", t));
            }
            foreach (var path in new[] { "Assets/ThirdParty/Weapons/Quaternius/AssaultRifle_1.fbx", "Assets/ThirdParty/Weapons/Quaternius/Pistol_1.fbx" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) { Debug.Log("PROBE missing " + path); continue; }
                var rs = go.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                Debug.Log($"PROBE {path} children={string.Join(",", go.GetComponentsInChildren<Transform>().Select(x => x.name))} bounds c={b.center} s={b.size} mats={string.Join(",", rs.SelectMany(r => r.sharedMaterials).Select(m => m ? m.name + ":" + m.color : "null"))} rot={go.transform.localEulerAngles} scale={go.transform.localScale}");
            }
            var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Mixamo/Animations/Rifle_Run_Forward.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
            Debug.Log("PROBE clip " + (clip ? clip.name + " len=" + clip.length + " loop=" + clip.isLooping + " human=" + clip.humanMotion : "none"));
        }
    }
}
