using UnityEngine;
namespace IBOfTwo
{
    public class M4Mountain : Mission
    {
        protected override void Build() { title = "M4Mountain"; place = ""; briefing = ""; startPos = V(0, 0); startPos2 = V(2, 0); Kit.Ground(V(0, 0), new Vector2(100, 100), "dry_ground_01"); Kit.Sun(new Vector3(50, 30, 0), Color.white, 1f); }
        protected override void Script() { beats.Add(new GoTo(V(0, 20), 3f, "go")); }
    }
}
