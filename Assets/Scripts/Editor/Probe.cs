using System.Linq;
using UnityEditor;
using UnityEngine;

namespace IBOfTwo.EditorTools
{
    public static class Probe
    {
        public static void Run()
        {
            foreach (var n in new[] { "IB", "Tsel", "Enemy_Suit", "Enemy_Thug", "Enemy_Militia", "Enemy_Security", "Enemy_GasMask", "Enemy_Heavy" })
            {
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/ThirdParty/Mixamo/Characters/{n}.fbx"));
                var anim = go.GetComponent<Animator>();
                var head = anim.GetBoneTransform(HumanBodyBones.Head);
                var top = head.Cast<Transform>().FirstOrDefault(c => c.name.Contains("HeadTop"));
                Debug.Log($"PROBE {n} head={head.position} lossy={head.lossyScale} top={(top ? (top.position - head.position).magnitude : -1):F3} rot={head.rotation.eulerAngles}");
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = r.sharedMesh; var bw = m.boneWeights; var bones = r.bones;
                    var headIdx = Enumerable.Range(0, bones.Length).Where(i => bones[i] != null && (bones[i] == head || bones[i].IsChildOf(head))).ToHashSet();
                    var baked = new Mesh(); r.BakeMesh(baked, true);
                    var v = baked.vertices;
                    for (int s = 0; s < m.subMeshCount; s++)
                    {
                        var tri = m.GetTriangles(s); var verts = tri.Distinct().ToArray();
                        int hv = 0; var b = new Bounds(); bool f = true;
                        foreach (var i in verts)
                        {
                            var w = bw[i]; float hw = (headIdx.Contains(w.boneIndex0) ? w.weight0 : 0) + (headIdx.Contains(w.boneIndex1) ? w.weight1 : 0) + (headIdx.Contains(w.boneIndex2) ? w.weight2 : 0) + (headIdx.Contains(w.boneIndex3) ? w.weight3 : 0);
                            if (hw > 0.5f) { hv++; var p = r.transform.TransformPoint(v[i]) - head.position; if (f) { b = new Bounds(p, Vector3.zero); f = false; } else b.Encapsulate(p); }
                        }
                        Debug.Log($"PROBE   {r.name} sub{s} mat={(s < r.sharedMaterials.Length && r.sharedMaterials[s] ? r.sharedMaterials[s].name : "-")} verts={verts.Length} headVerts={hv} headBounds c={b.center:F3} s={b.size:F3}");
                    }
                }
                Object.DestroyImmediate(go);
            }
        }
    }
}
