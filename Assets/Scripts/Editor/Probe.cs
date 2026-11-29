using UnityEditor;
using UnityEngine;

namespace IBOfTwo.EditorTools
{
    public static class Probe
    {
        public static void Run()
        {
            var go = new GameObject("t"); var t = go.AddComponent<HebText>();
            t.PreserveNumbers = true; t.Farsi = false; t.FixTags = true;
            foreach (var s in new[] { "רובה סער M4  [מצויד]", "אקדח 9 מ\"מ  [מצויד]", "עיצוב: 1. הוקי", "1. הוקי", "10. שריון", "קנה ארוך 0/2 · $1,500", "גרסה 1.0.0 · $2,500", "מחסנית 30. ירי" })
            {
                t.text = s;
                string vis = t.text;
                var sb = new System.Text.StringBuilder();
                foreach (char ch in vis) sb.Append(ch >= 0x590 && ch <= 0x5FF ? "ה" : ch.ToString());
                Debug.Log($"PROBE [{s}] -> visual LTR: [{sb}]  raw:[{vis}]");
            }
        }
    }
}
