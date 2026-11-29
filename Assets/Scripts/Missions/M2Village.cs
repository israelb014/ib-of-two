using UnityEngine;
using static IBOfTwo.MK;

namespace IBOfTwo
{
    /// Mission 2 – desert village: rescue a hostage. First step jump and first back-to-back.
    public class M2Village : Mission
    {
        protected override void Build()
        {
            title = "כפר מדברי";
            place = "כפר אל-רמאל · רכס המדבר הבדיוני";
            briefing = "מהנדס של חברת נפט נחטף ומוחזק בכפר אל-רמאל. מיליציית \"העקרב השחור\" שולטת בכפר.\n\n" +
                       "• היכנסו לכפר מכיוון הדיונות\n• שער הכפר חסום: עלו לגגות בקפיצת מדרגה\n• בכיכר צפוי מארב – גב אל גב\n• שחררו את בן הערובה ולוו אותו לנקודת החילוץ\n\nתשלום: 20,000$ ובונוס על כל ראש.";
            music = "combat_1"; calmMusic = "tension"; ambient = "wind_1";
            grunts = new[] { "Enemy_Militia", "Enemy_Thug" };
            startPos = V(0, -10); startPos2 = V(2, -12); startYaw = 0;
            briefCamPos = V(-30, 95, 14); briefCamLook = V(0, 140, 2);
            Seed(22); Kit.Signs = new[] { "מכולת", "קפה", "מאפייה", "מספרה", "חלפים", "ירקות" };
            Kit.Sky("wasteland_clouds", 0.55f, 120, new Color(0.85f, 0.75f, 0.6f), 0.004f, 1.15f);
            Kit.Sun(new Vector3(42, 60, 0), new Color(1f, 0.9f, 0.75f), 1.55f);
            // Dunes around a flat playable valley.
            Kit.Heightfield(V(0, 160), 420, 120, (x, z) => { float d = Mathf.Max(0, Mathf.Abs(x) - 34f); return Mathf.Min(d * 0.35f, 22f) * (0.6f + Dunes(x, z) / 10f) + Dunes(x, z) * Mathf.Clamp01(d / 20f) - 0.05f; }, "coast_sand_04", 0.06f);
            Kit.Ground(V(0, 160), new Vector2(70, 420), "gravelly_sand", 0.15f);
            Outskirts(-20, 330, 26, 34, "desert");
            Bounds(V(-36, -30), V(36, 340), 3.5f, "large_sandstone_blocks");
            // Outskirts (z 0-60): wrecked cars, low walls, palms
            Kit.Car(V(-8, 22), 30); Kit.Car(V(10, 34), -60);
            for (int i = 0; i < 6; i++) Kit.Prop("dead_quiver_trunk", V(R(-30, 30), R(0, 60)), R(0, 360), R(0.8f, 1.3f));
            CoverField(V(0, 40), new Vector2(56, 40), 8f, "desert");
            Kit.Building(V(-22, 55), 9, 8, 3.2f, "clay_plaster", "mud_cracked_dry_03", "mud_cracked_dry_03", new Kit.Door(1, 0.5f));
            Kit.Building(V(22, 50), 10, 8, 3.2f, "beige_wall_001", "mud_cracked_dry_03", "mud_cracked_dry_03", new Kit.Door(3, 0.4f));
            // Village alley (z 70-120): two rows of houses with a 14 m wide street
            for (int i = 0; i < 4; i++)
            {
                float z = 76 + i * 12;
                Kit.Building(V(-15, z), 12, 10, 3.6f + (i % 2) * 0.6f, i % 2 == 0 ? "clay_plaster" : "beige_wall_001", "mud_cracked_dry_03", "mud_cracked_dry_03", new Kit.Door(1, 0.5f, 1.6f));
                Kit.Building(V(15, z + 4), 12, 10, 3.4f + (i % 3) * 0.5f, i % 2 == 1 ? "clay_plaster" : "damaged_plaster", "mud_cracked_dry_03", "mud_cracked_dry_03", new Kit.Door(3, 0.5f, 1.6f));
            }
            for (int i = 0; i < 5; i++) MK.Piece(V(R(-6, 6), 74 + i * 10), R(0, 180), "desert");
            Kit.Prop("cardboard_box_01", V(5, 80), 20); Kit.Prop("metal_jerrycan", V(-5, 96), 0); Kit.Barrel(V(6, 104), true); Kit.Barrel(V(-6, 88), true);
            // Blocked gate (z 128) and the rooftop route: a long flat roof (y 3.6) from z 124 to 150 over the gate house.
            Kit.Box(V(0, 137), new Vector3(16, 3.6f, 20), "clay_plaster", 0, CoverKind.None, 0.4f, null, "gatehouse");
            Kit.Box(V(-22, 137), new Vector3(28, 4.5f, 20), "large_sandstone_blocks", 0, CoverKind.None, 0.4f, null, "gatewall");
            Kit.Box(V(22, 137), new Vector3(28, 4.5f, 20), "large_sandstone_blocks", 0, CoverKind.None, 0.4f, null, "gatewall");
            Kit.Box(V(0, 126.4f), new Vector3(4, 2.4f, 0.5f), "brown_planks_05", 0, CoverKind.None, 0.6f, null, "gate");
            Kit.LowWall(V(-4, 135, 3.6f), 0, 4f, "clay_plaster"); Kit.LowWall(V(4, 141, 3.6f), 0, 4f, "clay_plaster");
            Kit.Ramp(V(0, 160, 0), V(0, 147.2f, 3.6f), 6, "mud_cracked_dry_03");
            // Plaza (z 160-210): fountain ring for back-to-back
            Kit.Box(V(0, 185), new Vector3(5, 0.8f, 5), "large_sandstone_blocks", 45, CoverKind.Low, 0.5f, null, "fountain");
            for (int i = 0; i < 6; i++) { float a = i * 60 + 30; MK.Piece(V(0, 185) + Quaternion.Euler(0, a, 0) * Vector3.forward * 13f, a, "desert"); }
            Kit.Building(V(-26, 175), 14, 12, 4f, "clay_plaster", "mud_cracked_dry_03", null); Kit.Building(V(26, 195), 14, 12, 4f, "beige_wall_001", "mud_cracked_dry_03", null);
            Kit.Building(V(-26, 200), 12, 10, 3.6f, "damaged_plaster", "mud_cracked_dry_03", null); Kit.Building(V(26, 170), 12, 10, 3.6f, "clay_plaster", "mud_cracked_dry_03", null);
            // Compound (z 220-280): walled yard + hostage house
            Kit.Wall(V(-30, 225), V(30, 225), 3.2f, 0.6f, "large_sandstone_blocks", 0.5f, 6f, 3.2f);
            CoverField(V(0, 245), new Vector2(54, 26), 7f, "desert");
            Kit.Container(V(-16, 240), 80, "green_metal_rust"); Kit.Car(V(14, 246), 15);
            Kit.Building(V(0, 268), 16, 12, 4.2f, "beige_wall_001", "mud_cracked_dry_03", "mud_cracked_dry_03", new Kit.Door(2, 0.5f, 2.2f), new Kit.Door(0, 0.3f, 1.8f));
            Kit.Box(V(-4, 270), new Vector3(1.4f, 1f, 0.8f), "brown_planks_05", 0, CoverKind.Low, 1f, null, "table");
            // Extraction road (z 285-335)
            CoverField(V(0, 305), new Vector2(56, 30), 9f, "desert");
            Kit.Car(V(-10, 300), 80); Kit.Car(V(8, 318), 100);
            Kit.Box(V(0, 332), new Vector3(10, 0.12f, 6), "asphalt_02", 0, CoverKind.None);
        }

        protected override void Script()
        {
            beats.Add(new Talk(("צל", "אל-רמאל. מקום נחמד לחופשה."), ("IB", "רק אם אתה אוהב חול ועקרבים."), ("מפעיל", "בן הערובה בבית הגדול בקצה הכפר. תיזהרו, יש להם צלפים.")));
            beats.Add(new GoTo(V(0, 12), 4f, "התקרבו לכפר"));
            beats.Add(new Fight("פרצו את מבואות הכפר", V(0, 55),
                new Wave(0, S(EnemyKind.Rifleman, -10, 48), S(EnemyKind.Rifleman, 8, 52), S(EnemyKind.Rifleman, 18, 44), S(EnemyKind.Rusher, -18, 58)),
                new Wave(2, S(EnemyKind.Rifleman, -22, 64), S(EnemyKind.Grenadier, 0, 66), S(EnemyKind.Rifleman, 20, 62)),
                new Wave(1, S(EnemyKind.Shotgunner, -4, 70), S(EnemyKind.Rifleman, 8, 72))).CP(V(-2, 10), V(2, 9), 0));
            beats.Add(new GoTo(V(0, 72), 5f, "היכנסו לסמטה"));
            beats.Add(new Fight("נקו את הסמטה", V(0, 118),
                new Wave(0, S(EnemyKind.Rifleman, -4, 102), S(EnemyKind.Rifleman, 5, 108), S(EnemyKind.Sniper, 0, 124), S(EnemyKind.Rusher, -6, 112)),
                new Wave(2, S(EnemyKind.Rifleman, -5, 120), S(EnemyKind.Shotgunner, 4, 118), S(EnemyKind.Grenadier, 0, 122)),
                new Wave(1, S(EnemyKind.Rusher, 3, 122), S(EnemyKind.Rusher, -3, 123), S(EnemyKind.Rifleman, 0, 124))).CP(V(-2, 70), V(2, 69), 0));
            beats.Add(new Talk(("צל", "השער חסום. נעלה לגג ונעבור מעל."), ("IB", "תרים אותי, אני אוריד לך חבל.")));
            beats.Add(new StepJump(V(-3, 125.4f), V(-3, 128.6f, 3.6f), V(3, 127.8f, 3.6f), 0).CP(V(-2, 120), V(2, 119), 0));
            beats.Add(new Fight("חסלו את השומרים על הגג", V(0, 145),
                new Wave(0, S(EnemyKind.Rifleman, -3, 144, 180, 3.6f), S(EnemyKind.Rifleman, 4, 146, 180, 3.6f), S(EnemyKind.Rusher, 0, 150, 180, 3.6f))));
            beats.Add(new GoTo(V(0, 162), 4f, "רדו לכיכר"));
            beats.Add(new Talk(("צל", "שקט מדי פה..."), ("IB", "מארב! גב אל גב!")));
            beats.Add(new BackToBack(V(0, 180), 0,
                new Wave(0, Ring(V(0, 180), 22, 6, EnemyKind.Rifleman, 0)),
                new Wave(2, Ring(V(0, 180), 24, 6, EnemyKind.Rusher, 30)),
                new Wave(1, Ring(V(0, 180), 25, 4, EnemyKind.Shotgunner, 45))).CP(V(0, 179.5f), V(0, 180.5f), 0));
            beats.Add(new Fight("פרצו אל המתחם", V(0, 250),
                new Wave(0, S(EnemyKind.Rifleman, -10, 232), S(EnemyKind.Rifleman, 10, 234), S(EnemyKind.Sniper, 0, 262, 180, 0), S(EnemyKind.Grenadier, -18, 246)),
                new Wave(2, S(EnemyKind.Rifleman, -6, 255), S(EnemyKind.Rifleman, 6, 256), S(EnemyKind.Shotgunner, 15, 250), S(EnemyKind.Rusher, -15, 252)),
                new Wave(2, S(EnemyKind.Heavy, 0, 258))).CP(V(-2, 205), V(2, 204), 0));
            beats.Add(new GoTo(V(0, 262), 3f, "היכנסו לבית"));
            beats.Add(new Rescue(V(3, 268), V(0, 330),
                new Wave(0, S(EnemyKind.Rifleman, -14, 300), S(EnemyKind.Rifleman, 12, 306), S(EnemyKind.Rusher, 0, 312), S(EnemyKind.Grenadier, -6, 318)),
                new Wave(2, S(EnemyKind.Rifleman, -18, 325), S(EnemyKind.Shotgunner, 16, 322), S(EnemyKind.Rifleman, 0, 330), S(EnemyKind.Rusher, 6, 328))).CP(V(-2, 258), V(2, 257), 0));
            beats.Add(new GoTo(V(0, 330), 5f, "הגיעו לרכב החילוץ"));
            beats.Add(new Talk(("בן הערובה", "אני לא אשכח לכם את זה."), ("צל", "רק תדאג שהצ'ק לא יחזור.")));
        }

        public override void Grade(PostFx fx) => fx?.Grade(-12, 26, 22, 0.15f, 0.3f, new Color(1f, 0.93f, 0.8f));
    }
}
