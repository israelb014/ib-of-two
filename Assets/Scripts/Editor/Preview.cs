using System.IO;
using UnityEditor;
using UnityEngine;

namespace IBOfTwo.EditorTools
{
    /// Renders contact sheets of generated prefabs (for checking orientation/materials without opening the editor).
    public static class Preview
    {
        public static void Guns()
        {
            Directory.CreateDirectory("verification");
            Setup.WeaponsOnly();
            var files = Directory.GetFiles("Assets/Resources/Gen/Weapons", "*.prefab");
            System.Array.Sort(files);
            int cell = 300, cols = 6, rows = Mathf.CeilToInt(files.Length / (float)cols);
            var sheet = new Texture2D(cell * cols, cell * rows, TextureFormat.RGB24, false);
            var rt = new RenderTexture(cell, cell, 24);
            var cam = new GameObject("cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.57f, 0.6f); cam.targetTexture = rt; cam.orthographic = true;
            var l = new GameObject("light").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.4f; l.transform.rotation = Quaternion.Euler(30, 60, 0);
            RenderSettings.ambientLight = new Color(0.6f, 0.6f, 0.62f);
            for (int i = 0; i < files.Length; i++)
            {
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(files[i]), new Vector3(i * 50, 0, 0), Quaternion.identity);
                var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                // side view: look along the smallest horizontal axis
                Vector3 dir = Vector3.right;
                cam.transform.position = b.center - dir * 10f; cam.transform.LookAt(b.center);
                cam.orthographicSize = Mathf.Max(b.size.x, b.size.y, b.size.z) * 0.55f;
                cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(cell, cell, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, cell, cell), 0, 0); tex.Apply();
                sheet.SetPixels((i % cols) * cell, (rows - 1 - i / cols) * cell, cell, cell, tex.GetPixels());
                Object.DestroyImmediate(go);
                Debug.Log($"PROBE gun #{i} {Path.GetFileNameWithoutExtension(files[i])}");
            }
            File.WriteAllBytes("verification/guns_all.png", sheet.EncodeToPNG());
        }

        public static void Run()
        {
            Directory.CreateDirectory("verification");
            Sheet("Gen/Weapons", "verification/weapons.png", new Vector3(1.4f, 0.2f, 0), 4, 0.7f);
            Sheet("Gen/Characters", "verification/characters.png", new Vector3(0, 1.2f, 3.6f), 4, 1.1f);
            Sheet("Gen/Props", "verification/props.png", new Vector3(2.5f, 1.8f, 2.5f), 6, 0f);
        }

        static void Sheet(string res, string outPath, Vector3 camOffset, int cols, float frameSize)
        {
            var prefabs = Resources.LoadAll<GameObject>(res);
            if (prefabs.Length == 0) { Debug.Log("PROBE no prefabs in " + res); return; }
            int cell = 384, rows = Mathf.CeilToInt(prefabs.Length / (float)cols);
            var sheet = new Texture2D(cell * cols, cell * rows, TextureFormat.RGB24, false);
            var rt = new RenderTexture(cell, cell, 24);
            var camGo = new GameObject("cam"); var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.37f, 0.4f);
            cam.targetTexture = rt; cam.fieldOfView = 30;
            var lg = new GameObject("light"); var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.6f; lg.transform.rotation = Quaternion.Euler(40, 140, 0);
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);
            for (int i = 0; i < prefabs.Length; i++)
            {
                var go = Object.Instantiate(prefabs[i], new Vector3(i * 100, 0, 0), Quaternion.identity);
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) { Object.DestroyImmediate(go); continue; }
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
                Vector3 off = camOffset.normalized * (frameSize > 0 ? frameSize : size) * 3.2f;
                if (frameSize > 0 && res.Contains("Characters")) off = camOffset;
                cam.transform.position = b.center + off;
                cam.transform.LookAt(b.center);
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(cell, cell, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, cell, cell), 0, 0); tex.Apply();
                int cx = i % cols, cy = rows - 1 - i / cols;
                sheet.SetPixels(cx * cell, cy * cell, cell, cell, tex.GetPixels());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(go);
                Debug.Log($"PROBE sheet {res} #{i} {prefabs[i].name}");
            }
            RenderTexture.active = null;
            File.WriteAllBytes(outPath, sheet.EncodeToPNG());
            Object.DestroyImmediate(camGo); Object.DestroyImmediate(lg);
        }
    }
}
