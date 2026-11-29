using UnityEngine;
using static IBOfTwo.MK;

namespace IBOfTwo
{
    /// Mission 4 – mountain compound: long fights, armored heavies (flank them), snipers on the cliffs.
    public class M4Mountain : Mission
    {
        protected override void Build()
        {
            title = "מתחם הררי";
            place = "מתחם \"קן הנשר\" · הרי הצפון הבדיוניים";
            briefing = "\"העקרב השחור\" מחזיק מפקדה מבוצרת בהרים. מכאן הם מתאמים את כל המשלוחים.\n\n" +
                       "• פרצו את המחסום בכביש ההררי\n• חצו את הגשר מעל התהום\n• היזהרו מהכבדים: השריון שלהם בחזית בלבד – אגפו אותם\n• השמידו את אנטנת התקשורת והחזיקו מעמד עד לחילוץ\n\nתשלום: 40,000$.";
            music = "combat_4"; calmMusic = "tension"; ambient = "wind_2";
            grunts = new[] { "Enemy_Militia", "Enemy_GasMask" };
            startPos = V(0, -10); startPos2 = V(2, -12); startYaw = 0;
            briefCamPos = V(30, 120, 22); briefCamLook = V(0, 180, 4);
            Seed(44); Kit.Signs = new[] { "מפקדה", "קשר", "מחסן", "אזור צבאי" };
            Kit.Sky("table_mountain_2", 0.95f, 30, new Color(0.62f, 0.66f, 0.7f), 0.006f, 1.0f);
            Kit.Sun(new Vector3(38, 200, 0), new Color(0.9f, 0.92f, 1f), 1.0f);
            // Mountains around the valley.
            Kit.Heightfield(V(0, 170), 460, 150, (x, z) =>
            {
                float d = Mathf.Max(0, Mathf.Abs(x) - 30f);
                float gorge = z > 98 && z < 132 && Mathf.Abs(x) < 40 ? -16f : 0f;
                float ridge = Mathf.PerlinNoise(x * 0.018f + 3, z * 0.018f) * 26f + Mathf.PerlinNoise(x * 0.06f, z * 0.06f + 9) * 5f;
                return Mathf.Min(d * 0.55f, 34f) * (0.55f + ridge / 40f) + ridge * Mathf.Clamp01(d / 25f) - 0.1f + gorge;
            }, "rocky_terrain_02", 0.05f);
            if (!Fx.Low)
                for (int i = 0; i < 26; i++)
                {
                    float side = i % 2 == 0 ? -1 : 1, x = side * R(36, 70), z = R(-20, 360);
                    var rp = new Vector3(x, 0, z);
                    if (Physics.Raycast(rp + Vector3.up * 200, Vector3.down, out var hit, 400)) rp = hit.point - Vector3.up * 0.5f;
                    var b = Kit.Prop(i % 3 == 0 ? "namaqualand_boulders_01" : i % 3 == 1 ? "boulder_01" : "namaqualand_boulder_05", rp, R(0, 360), R(3f, 7f));
                    if (b) foreach (var c in b.GetComponentsInChildren<Collider>()) Object.Destroy(c);
                }
            Bounds(V(-31, -25), V(31, 360), 9f, "dark_rock_02");
            // Stage 1 (y 0): road checkpoint
            Kit.Ground(V(0, 37.5f), new Vector2(62, 125), "forest_ground_04", 0.15f);
            Kit.Box(V(0, 37.5f), new Vector3(8, 0.05f, 124), "asphalt_02", 0, CoverKind.None, 0.25f, null, "road");
            CoverField(V(0, 45), new Vector2(54, 40), 8f, "mountain");
            Kit.Building(V(-18, 58), 8, 6, 3f, "concrete_wall_008", "corrugated_iron_02", "concrete_floor_worn_001", new Kit.Door(1, 0.5f));
            Kit.Car(V(6, 52), 20); Kit.Barrier(V(-3, 60), 0); Kit.Barrier(V(3, 60), 0);
            for (int i = 0; i < 8; i++)
            {
                Vector3 bp = V(R(-28, 28), R(5, 100)); float br = R(0, 360), bs = R(1.2f, 2.4f);
                if (Fx.Low) Kit.Box(bp, new Vector3(bs * 1.6f, bs * 0.9f, bs * 1.3f), "dark_rock_02", br, CoverKind.Low, 0.5f, null, "rock");
                else Kit.Prop(i % 2 == 0 ? "boulder_01" : "namaqualand_boulder_02", bp, br, bs, CoverKind.None);
            }
            // Gorge + bridge (z 100-130): ground stops, bridge 10 m wide
            Kit.Box(V(0, 115, -1f), new Vector3(10, 1f, 32), "metal_plate", 0, CoverKind.None, 0.3f, null, "bridge");
            Kit.LowWall(V(-5.2f, 115), 90, 32, "metal_grate_rusty"); Kit.LowWall(V(5.2f, 115), 90, 32, "metal_grate_rusty");
            Kit.Crate(V(-2, 108), 10); Kit.Crate(V(2.5f, 120), -15); Kit.Barrier(V(0, 126), 0);
            // Stage 2 (z 131-200 at y 0) bunker line, then a ramp up to the compound plateau (y 4)
            Kit.Ground(V(0, 165.5f), new Vector2(62, 71), "forest_ground_04", 0.15f);
            for (int i = 0; i < 3; i++) Bunker(V(-18 + i * 18, 170 + (i % 2) * 8));
            CoverField(V(0, 160), new Vector2(54, 24), 7.5f, "mountain");
            Kit.Box(V(0, 215), new Vector3(62, 4, 30), "concrete_wall_008", 0, CoverKind.None, 0.3f, null, "plateau");
            Kit.Ramp(V(0, 189, 0), V(0, 200.3f, 4f), 8, "concrete_floor_worn_001");
            // Stage 3 (y 4): compound courtyard + inner yard
            Kit.Box(V(0, 287.5f, 0), new Vector3(62, 4, 115), "concrete_wall_008", 0, CoverKind.None, 0.3f, null, "plateau2");
            Kit.Box(V(0, 287.5f, 4f), new Vector3(60, 0.05f, 113), "concrete_floor_worn_001", 0, CoverKind.None, 0.25f, null, "yard2");
            Kit.Box(V(0, 215, 4f), new Vector3(60, 0.05f, 30), "concrete_floor_worn_001", 0, CoverKind.None, 0.25f, null, "yard");
            for (int i = 0; i < 6; i++) { float a = i * 60; MK.Piece(V(0, 215, 4f) + Quaternion.Euler(0, a, 0) * Vector3.forward * 12f, a, "mountain"); }
            Kit.Wall(V(-30, 232, 4f), V(30, 232, 4f), 3.4f, 0.6f, "concrete_block_wall", 0.5f, 7f, 3.4f);
            Kit.Sandbags(V(-6, 238, 4f), 0, 3f); Kit.Sandbags(V(6, 239, 4f), 0, 3f); Kit.Barrier(V(0, 244, 4f), 0);
            for (int i = 0; i < 4; i++) Watchtower(V(i < 2 ? -24 : 24, i % 2 == 0 ? 245 : 290, 4f));
            CoverField(V(0, 265, 4f), new Vector2(50, 50), 8f, "mountain");
            Kit.Building(V(-16, 262, 4f), 12, 10, 3.6f, "concrete_wall_008", "concrete_floor_worn_001", "concrete_floor_worn_001", new Kit.Door(1, 0.5f, 2f));
            Kit.Building(V(16, 278, 4f), 12, 10, 3.6f, "concrete_block_wall", "concrete_floor_worn_001", "concrete_floor_worn_001", new Kit.Door(3, 0.5f, 2f));
            Kit.Container(V(0, 250, 4f), 90, "green_metal_rust"); Kit.Container(V(-6, 290, 4f), 0, "container_side");
            // Radar / comms (z 305) and helipad (z 335)
            Kit.Box(V(0, 306, 4f), new Vector3(6, 2.4f, 6), "metal_plate", 45, CoverKind.Low, 0.4f, null, "radarBase");
            Kit.Box(V(0, 306, 6.4f), new Vector3(0.6f, 9f, 0.6f), "metal_plate", 0, CoverKind.None, 1f, null, "mast");
            Kit.Box(V(0, 336, 4f), new Vector3(14, 0.15f, 14), "concrete_floor_painted", 0, CoverKind.None, 0.3f, null, "helipad");
            Kit.Sandbags(V(-8, 326, 4f), 0, 4f); Kit.Sandbags(V(8, 326, 4f), 0, 4f); Kit.Sandbags(V(0, 322, 4f), 0, 4f);
        }

        void Bunker(Vector3 p)
        {
            Kit.Box(p, new Vector3(7, 1.2f, 4), "concrete_wall_008", 0, CoverKind.Low, 0.4f, null, "bunkerFront");
            Kit.Box(p + V(-3.3f, 2f), new Vector3(0.5f, 2.6f, 4), "concrete_wall_008", 0, CoverKind.High);
            Kit.Box(p + V(3.3f, 2f), new Vector3(0.5f, 2.6f, 4), "concrete_wall_008", 0, CoverKind.High);
            Kit.Box(p + V(0, 2f, 2.4f), new Vector3(7.4f, 0.3f, 4.4f), "concrete_floor_worn_001", 0, CoverKind.None).layer = Layers.NoNav;
        }

        void Watchtower(Vector3 p)
        {
            foreach (var o in new[] { V(-1.4f, -1.4f), V(1.4f, -1.4f), V(-1.4f, 1.4f), V(1.4f, 1.4f) }) Kit.Box(p + o, new Vector3(0.3f, 5f, 0.3f), "brown_planks_05", 0);
            Kit.Box(p + V(0, 0, 5f), new Vector3(3.6f, 0.25f, 3.6f), "brown_planks_05", 0).layer = Layers.NoNav;
            Kit.Box(p + V(0, -1.7f, 5.25f), new Vector3(3.6f, 1.0f, 0.15f), "brown_planks_05", 0);
        }

        protected override void Script()
        {
            beats.Add(new Talk(("מפעיל", "המתחם בראש ההר. יש להם כבדים – שריון קדמי מלא."), ("צל", "אז נדאג לבוא מאחור."), ("IB", "אתה מושך אותם, אני מאגף. כמו תמיד.")));
            beats.Add(new Fight("פרצו את המחסום בכביש", V(0, 62),
                new Wave(0, S(EnemyKind.Rifleman, -10, 45), S(EnemyKind.Rifleman, 10, 48), S(EnemyKind.Rifleman, 0, 55), S(EnemyKind.Grenadier, -18, 56), S(EnemyKind.Rusher, 16, 58)),
                new Wave(2, S(EnemyKind.Rifleman, -6, 68), S(EnemyKind.Shotgunner, 8, 70), S(EnemyKind.Rifleman, 18, 72), S(EnemyKind.Rifleman, -20, 74)),
                new Wave(1, S(EnemyKind.Heavy, 0, 80), S(EnemyKind.Rifleman, -10, 82), S(EnemyKind.Rifleman, 10, 84))).CP(V(-2, -8), V(2, -9), 0));
            beats.Add(new Talk(("צל", "זה היה הכבד הראשון. תאגף אותו – מקדימה הכדורים פשוט ניתזים.")));
            beats.Add(new GoTo(V(0, 98), 4f, "גשו אל הגשר"));
            beats.Add(new Fight("חצו את הגשר", V(0, 135),
                new Wave(0, S(EnemyKind.Rifleman, -4, 132), S(EnemyKind.Rifleman, 4, 134), S(EnemyKind.Sniper, -14, 168, 180), S(EnemyKind.Grenadier, 0, 138)),
                new Wave(1, S(EnemyKind.Rusher, -3, 140), S(EnemyKind.Rusher, 3, 140), S(EnemyKind.Rifleman, 0, 145))).CP(V(-2, 94), V(2, 93), 0));
            beats.Add(new Fight("כבשו את קו הבונקרים", V(0, 185),
                new Wave(0, S(EnemyKind.Rifleman, -18, 172), S(EnemyKind.Rifleman, 0, 180), S(EnemyKind.Rifleman, 18, 172), S(EnemyKind.Grenadier, -8, 184), S(EnemyKind.Sniper, 12, 186)),
                new Wave(2, S(EnemyKind.Heavy, -10, 188), S(EnemyKind.Rifleman, 6, 186), S(EnemyKind.Shotgunner, 14, 184)),
                new Wave(1, S(EnemyKind.Rusher, 10, 190), S(EnemyKind.Rusher, -14, 186), S(EnemyKind.Rifleman, -4, 190))).CP(V(-2, 132), V(2, 131), 0));
            beats.Add(new GoTo(V(0, 205, 4f), 5f, "עלו אל חצר המתחם"));
            beats.Add(new Talk(("צל", "החצר מוקפת. הם יבואו מכל הכיוונים!"), ("IB", "גב אל גב, אחי.")));
            beats.Add(new BackToBack(V(0, 215, 4f), 0,
                new Wave(0, Ring(V(0, 215, 4f), 20, 6, EnemyKind.Rifleman, 10)),
                new Wave(2, Ring(V(0, 215, 4f), 22, 6, EnemyKind.Rusher, 40)),
                new Wave(2, Ring(V(0, 215, 4f), 22, 3, EnemyKind.Heavy, 0))).CP(V(0, 214.5f, 4f), V(0, 215.5f, 4f), 0));
            beats.Add(new Fight("פרצו אל החצר הפנימית", V(0, 290, 4f),
                new Wave(0, S(EnemyKind.Rifleman, -10, 252, 180, 4f), S(EnemyKind.Rifleman, 10, 256, 180, 4f), S(EnemyKind.Sniper, 24, 290, 180, 9f), S(EnemyKind.Grenadier, 0, 264, 180, 4f)),
                new Wave(1, S(EnemyKind.Heavy, 0, 274, 180, 4f), S(EnemyKind.Rifleman, -16, 272, 180, 4f), S(EnemyKind.Shotgunner, 16, 270, 180, 4f)),
                new Wave(1, S(EnemyKind.Rifleman, -8, 294, 180, 4f), S(EnemyKind.Rusher, 8, 296, 180, 4f), S(EnemyKind.Grenadier, 0, 298, 180, 4f))).CP(V(-2, 236, 4f), V(2, 235, 4f), 0));
            beats.Add(new Charges(new[] { V(-3.8f, 306, 4f), V(3.8f, 306, 4f) }).CP(V(-2, 296, 4f), V(2, 295, 4f), 0));
            beats.Add(new Talk(("מפעיל", "האנטנה מושבתת. המסוק בדרך – שלוש דקות."), ("צל", "שלוש דקות? הם שולחים את כל מה שיש להם!")));
            beats.Add(new Act(m => { Explosive.Blast(V(0, 306, 9f), 8, 0, null); }, false));
            beats.Add(new Fight("החזיקו מעמד במנחת עד שהמסוק מגיע", V(0, 326, 4f),
                new Wave(0, S(EnemyKind.Rifleman, -20, 300, 0, 4f), S(EnemyKind.Rifleman, 20, 300, 0, 4f), S(EnemyKind.Rusher, -10, 296, 0, 4f), S(EnemyKind.Rusher, 10, 296, 0, 4f)),
                new Wave(2, S(EnemyKind.Heavy, 0, 290, 0, 4f), S(EnemyKind.Grenadier, -16, 292, 0, 4f), S(EnemyKind.Rifleman, 16, 292, 0, 4f)),
                new Wave(2, S(EnemyKind.Heavy, 14, 285, 0, 4f), S(EnemyKind.Rusher, -14, 285, 0, 4f), S(EnemyKind.Rusher, 0, 288, 0, 4f), S(EnemyKind.Shotgunner, 6, 290, 0, 4f))).CP(V(-2, 320, 4f), V(2, 319, 4f), 180));
            beats.Add(new GoTo(V(0, 336, 4f), 5f, "עלו למסוק"));
            beats.Add(new Talk(("צל", "תגיד לי שזה החוזה האחרון לשבוע הזה."), ("מפעיל", "נשאר אחד. הגדול מכולם.")));
        }

        public override void Grade(PostFx fx) => fx?.Grade(-28, 22, -10, 0.1f, 0.32f, new Color(0.92f, 0.96f, 1f));
    }
}
