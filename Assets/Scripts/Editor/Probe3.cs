using UnityEditor;
using UnityEngine;
namespace IBOfTwo.EditorTools
{
    public static class Probe3
    {
        public static void Run()
        {
            foreach (var p in Resources.LoadAll<GameObject>("Gen/Characters"))
            {
                var a = p.GetComponent<Animator>();
                Debug.Log($"PROBE {p.name} animator={(a != null)} avatar={(a && a.avatar ? a.avatar.name : "null")} valid={(a && a.avatar ? a.avatar.isValid : false)} human={(a && a.avatar ? a.avatar.isHuman : false)} ctrl={(a && a.runtimeAnimatorController ? a.runtimeAnimatorController.name : "null")}");
                var mi = (ModelImporter)AssetImporter.GetAtPath($"Assets/ThirdParty/Mixamo/Characters/{p.name}.fbx");
                if (mi != null) Debug.Log($"PROBE {p.name} importer type={mi.animationType} setup={mi.avatarSetup}");
            }
        }
    }
}
