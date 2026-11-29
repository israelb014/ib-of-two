using UnityEngine;
using static IBOfTwo.MK;

namespace IBOfTwo
{
    /// Mission 5 – city skyscraper: floor after floor up the tower, Overkill, and the boss on the roof.
    public class M5Tower : Mission
    {
        const float FH = 5f;          // floor height
        const float W = 44f, D = 44f; // floor footprint (x -22..22, z 0..44)

        protected override void Build()
        {
            title = "גורד שחקים";
            place = "מגדל \"אובסידיאן\" · מרכז העיר הבדיונית";
            briefing = "הקולונל, ראש \"העקרב השחור\", מסתתר בפנטהאוז של מגדל אובסידיאן. כל הכסף שלו עובר דרך הבניין הזה.\n\n" +
                       "• היכנסו דרך הלובי\n• עלו קומה אחרי קומה דרך חדר המדרגות\n• חדר השרתים: שני מדדי האוברקיל יתמלאו – נצלו את זה\n• על הגג: הקולונל בשריון כבד. אגפו אותו!\n\nתשלום: 60,000$ וסוף החוזה.";
            music = "combat_2"; calmMusic = "tension"; ambient = "city";
            grunts = new[] { "Enemy_Security", "Enemy_Suit", "Enemy_GasMask" };
            startPos = V(0, -18); startPos2 = V(2, -20); startYaw = 0;
            briefCamPos = V(-60, -40, 35); briefCamLook = V(0, 22, 14);
            Seed(55); Kit.Signs = new[] { "קבלה", "הנהלה", "חדר ישיבות" };
            Kit.Sky("sunset_jhbcentral", 0.8f, 250, new Color(0.7f, 0.55f, 0.45f), 0.0035f, 1.0f);
            Kit.Sun(new Vector3(18, 250, 0), new Color(1f, 0.72f, 0.5f), 1.25f);
            // Street + plaza in front of the tower
            Kit.Ground(V(0, 0), new Vector2(160, 160), "asphalt_02", 0.15f);
            Kit.Box(V(0, -16), new Vector3(60, 0.15f, 30), "concrete_floor_02", 0, CoverKind.None, 0.3f, null, "plaza");
            Bounds(V(-40, -40), V(40, 60), 6f, "concrete_tile_facade");
            for (int i = 0; i < 4; i++) Kit.Car(V(-24 + i * 16, -30), 90 + R(-10, 10));
            Kit.Barrier(V(-8, -8), 0); Kit.Barrier(V(8, -8), 0);
            Kit.Sandbags(V(-3, -12), 0, 3f); Kit.Sandbags(V(4, -13), 0, 3f); Kit.Sandbags(V(-12, -4), 0, 3f); Kit.Sandbags(V(12, -4), 0, 3f);
            Kit.Box(V(0, -5), new Vector3(3, 0.9f, 1.2f), "concrete_wall_008", 0, CoverKind.Low, 0.5f, null, "planter");
            Kit.Box(V(-6, -2.5f), new Vector3(2, 0.9f, 1.2f), "concrete_wall_008", 0, CoverKind.Low, 0.5f, null, "planter");
            Kit.Box(V(6, -2.5f), new Vector3(2, 0.9f, 1.2f), "concrete_wall_008", 0, CoverKind.Low, 0.5f, null, "planter"); Kit.Prop("street_lamp_01", V(-16, -10), 0); Kit.Prop("street_lamp_01", V(16, -10), 0);
            // Skyline backdrop
            for (int i = 0; i < 26; i++)
            {
                float a = i * (360f / 26), r = R(120, 220);
                Vector3 p = V(Mathf.Sin(a * Mathf.Deg2Rad) * r, 20 + Mathf.Cos(a * Mathf.Deg2Rad) * r);
                float h = R(40, 140);
                Kit.Box(p, new Vector3(R(18, 34), h, R(18, 34)), i % 3 == 0 ? "glassfacade" : "concrete_tile_facade", R(0, 90), CoverKind.None, 0.08f, null, "skyline").layer = Layers.NoNav;
            }
            // Tower floors 0..3 + roof (4)
            for (int f = 0; f <= 4; f++) Floor(f);
            // Ground floor entrance gap is in Floor(0).
        }

        void Floor(int f)
        {
            float y = f * FH;
            string floorMat = f == 0 ? "marble_01" : f == 2 ? "metal_plate" : f == 4 ? "concrete_floor_worn_001" : "floor_tiles_06";
            // Slab with an opening for the stairs going up (x 14..22, z 6..34) on floors 1..4 (the stair arrives from below).
            if (f == 0) Kit.Box(V(0, 22, y), new Vector3(W, 0.2f, D), floorMat, 0, CoverKind.None, 0.3f, null, "slab");
            else if (f == 4)
            {
                // Roof: solid except the maintenance hatch above the mezzanine (x -11..-5, z 34..42).
                Kit.Box(V(0, 17, y - 0.3f), new Vector3(W, 0.5f, 34), floorMat, 0, CoverKind.None, 0.3f, null, "slab");     // z 0..34
                Kit.Box(V(0, 43, y - 0.3f), new Vector3(W, 0.5f, 2), floorMat, 0, CoverKind.None, 0.3f, null, "slab");      // z 42..44
                Kit.Box(V(-16.5f, 38, y - 0.3f), new Vector3(11, 0.5f, 8), floorMat, 0, CoverKind.None, 0.3f, null, "slab"); // x -22..-11
                Kit.Box(V(8.5f, 38, y - 0.3f), new Vector3(27, 0.5f, 8), floorMat, 0, CoverKind.None, 0.3f, null, "slab");   // x -5..22
            }
            else
            {
                Kit.Box(V(-4, 22, y - 0.3f), new Vector3(36, 0.5f, D), floorMat, 0, CoverKind.None, 0.3f, null, "slab");     // x -22..14
                Kit.Box(V(18, 3, y - 0.3f), new Vector3(8, 0.5f, 6), floorMat, 0, CoverKind.None, 0.3f, null, "slab");        // x 14..22, z 0..6
                Kit.Box(V(18, 39, y - 0.3f), new Vector3(8, 0.5f, 10), floorMat, 0, CoverKind.None, 0.3f, null, "slab");      // x 14..22, z 34..44
            }
            if (f == 4) { RoofDress(y); return; }
            // Stair ramp from this floor up to the next (not from floor 3: the roof is reached through the hatch).
            if (f < 3) Kit.Ramp(V(18, 33.6f, y + 0.05f), V(18, 5.6f, y + FH), 5.5f, "concrete_floor_worn_001");
            if (f > 0 || f < 3) Kit.Box(V(14, 20, y), new Vector3(0.3f, FH, 28), "concrete_wall_008", 0, CoverKind.High, 0.4f, null, "stairwall");
            // Outer walls: glass curtain with a low solid band (cover from inside).
            float h = FH;
            Facade(V(-22, 0, y), V(22, 0, y), h, f == 0 ? 0.5f : -1f);
            Facade(V(22, 0, y), V(22, 44, y), h, -1);
            Facade(V(22, 44, y), V(-22, 44, y), h, -1);
            Facade(V(-22, 44, y), V(-22, 0, y), h, -1);
            // Interior per floor
            switch (f)
            {
                case 0: // lobby
                    Kit.Box(V(0, 26, y), new Vector3(12, 1.15f, 3), "marble_01", 0, CoverKind.Low, 0.5f, null, "reception");
                    for (int i = 0; i < 4; i++) { Kit.Pillar(V(-14, 10 + i * 9, y), FH, "marble_01"); Kit.Pillar(V(6, 10 + i * 9, y), FH, "marble_01"); }
                    CoverField(V(-4, 18, y), new Vector2(30, 24), 7f, "office");
                    Kit.Lamp(V(-6, 18, y + 4.6f), new Color(1f, 0.95f, 0.85f), 18, 2.2f); Kit.Lamp(V(-6, 34, y + 4.6f), new Color(1f, 0.95f, 0.85f), 18, 2.2f);
                    break;
                case 1: // offices
                    CoverField(V(-4, 22, y), new Vector2(34, 38), 5.5f, "office");
                    Kit.Building(V(-15, 37, y), 10, 10, 3.2f, "beige_wall_001", null, null, new Kit.Door(2, 0.5f, 1.6f));
                    Kit.Lamp(V(-4, 12, y + 4.6f), new Color(0.95f, 1f, 1f), 16, 1.8f); Kit.Lamp(V(-4, 32, y + 4.6f), new Color(0.95f, 1f, 1f), 16, 1.8f);
                    break;
                case 2: // server room
                    for (int r = 0; r < 4; r++) for (int c = 0; c < 2; c++)
                            Kit.Box(V(-16 + r * 8, 12 + c * 18, y), new Vector3(1.2f, 2.2f, 10), "metal_plate", 0, CoverKind.High, 0.6f, null, "rack");
                    Kit.Lamp(V(-6, 12, y + 4.4f), new Color(0.4f, 0.7f, 1f), 16, 2.5f); Kit.Lamp(V(-6, 32, y + 4.4f), new Color(0.4f, 0.7f, 1f), 16, 2.5f);
                    break;
                case 3: // executive floor with mezzanine for the step jump to the roof hatch
                    CoverField(V(-6, 14, y), new Vector2(30, 20), 6f, "office");
                    Kit.Box(V(-8, 38, y), new Vector3(20, 2.4f, 12), "concrete_wall_008", 0, CoverKind.None, 0.4f, null, "mezzanine");
                    Kit.Ramp(V(-8, 41.6f, y + 2.4f), V(-8, 34.3f, y + FH), 4f, "metal_grate_rusty");
                    Kit.Lamp(V(-6, 14, y + 4.6f), new Color(1f, 0.9f, 0.75f), 18, 2f);
                    break;
            }
        }

        void Facade(Vector3 a, Vector3 b, float h, float door)
        {
            Kit.Wall(a, b, 1.0f, 0.35f, "concrete_tile_facade", door, 4f, 1.0f, CoverKind.Low);
            Vector3 d = b - a; float len = new Vector2(d.x, d.z).magnitude; float rot = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f;
            Vector3 mid = (a + b) * 0.5f;
            if (door < 0) Kit.Box(mid + Vector3.up * 1.0f, new Vector3(len, h - 1.0f, 0.1f), "darkglass", rot, CoverKind.None, 0.2f, null, "glass").layer = 2;
            else
            {
                Vector3 dir = d / len;
                float g0 = len * door - 2f, g1 = len * door + 2f;
                Kit.Box(a + dir * g0 * 0.5f + Vector3.up, new Vector3(g0, h - 1f, 0.1f), "darkglass", rot, CoverKind.None, 0.2f, null, "glass").layer = 2;
                Kit.Box(a + dir * (g1 + (len - g1) * 0.5f) + Vector3.up, new Vector3(len - g1, h - 1f, 0.1f), "darkglass", rot, CoverKind.None, 0.2f, null, "glass").layer = 2;
                Kit.Box(a + dir * len * door + Vector3.up * 3.2f, new Vector3(4f, h - 3.2f, 0.1f), "darkglass", rot, CoverKind.None, 0.2f, null, "glass").layer = 2;
            }
        }

        void RoofDress(float y)
        {
            // Railing around the hatch (open on the north side where the ramp arrives).
            Kit.Box(V(-11.25f, 38, y), new Vector3(0.3f, 1.1f, 8.4f), "metal_grate_rusty", 0, CoverKind.Low, 0.6f, null, "rail");
            Kit.Box(V(-4.75f, 38, y), new Vector3(0.3f, 1.1f, 8.4f), "metal_grate_rusty", 0, CoverKind.Low, 0.6f, null, "rail");
            Kit.Box(V(-8, 42.15f, y), new Vector3(6.8f, 1.1f, 0.3f), "metal_grate_rusty", 0, CoverKind.Low, 0.6f, null, "rail");
            Kit.LowWall(V(0, 0.3f, y), 0, 44, "concrete_tile_facade"); Kit.LowWall(V(0, 43.7f, y), 0, 44, "concrete_tile_facade");
            Kit.LowWall(V(-21.7f, 22, y), 90, 44, "concrete_tile_facade"); Kit.LowWall(V(21.7f, 22, y), 90, 44, "concrete_tile_facade");
            Kit.Box(V(0, 22, y), new Vector3(16, 0.12f, 16), "concrete_floor_painted", 0, CoverKind.None, 0.3f, null, "helipad");
            for (int i = 0; i < 6; i++) { float a = i * 60 + 30; MK.Piece(V(0, 22, y) + Quaternion.Euler(0, a, 0) * Vector3.forward * 13f, a, "military"); }
            for (int i = 0; i < 8; i++) { float a = i * 45; Kit.Sandbags(V(0, 22, y) + Quaternion.Euler(0, a, 0) * Vector3.forward * 18.5f, a + 90, 2.6f); }
            Kit.Box(V(-14, 10, y), new Vector3(4, 2.6f, 3), "metal_plate", 0, CoverKind.High, 0.5f, null, "hvac"); Kit.Prop("exterior_aircon_unit", V(12, 36, y), 0);
            Kit.Box(V(14, 10, y), new Vector3(4, 2.6f, 3), "metal_plate", 0, CoverKind.High, 0.5f, null, "hvac2");
            Kit.Lamp(V(-8, 22, y + 0.5f), new Color(1f, 0.3f, 0.2f), 8, 2f); Kit.Lamp(V(8, 22, y + 0.5f), new Color(1f, 0.3f, 0.2f), 8, 2f);
        }

        protected override void Script()
        {
            float y1 = FH, y2 = FH * 2, y3 = FH * 3, y4 = FH * 4;
            beats.Add(new Talk(("מפעיל", "זה החוזה האחרון. הקולונל בפנטהאוז."), ("צל", "לובי, ארבע קומות, גג. בוא נעשה את זה."), ("IB", "ואחר כך – חופשה.")));
            beats.Add(new Fight("פרצו את הלובי", V(0, 30),
                new Wave(0, S(EnemyKind.Rifleman, -10, 10), S(EnemyKind.Guard, -16, -6), S(EnemyKind.Guard, 16, -6)),
                new Wave(1, S(EnemyKind.Rifleman, -12, 24), S(EnemyKind.Shotgunner, 0, 20), S(EnemyKind.Rusher, 4, 30)),
                new Wave(1, S(EnemyKind.Heavy, -4, 36), S(EnemyKind.Rifleman, 8, 36), S(EnemyKind.Grenadier, -16, 38))).CP(V(-2, -18), V(2, -20), 0));
            beats.Add(new GoTo(V(18, 31), 3f, "עלו במדרגות"));
            beats.Add(new Fight("נקו את קומת המשרדים", V(-6, 30, y1),
                new Wave(0, S(EnemyKind.Rifleman, -4, 12, 90, y1), S(EnemyKind.Rifleman, -14, 18, 90, y1), S(EnemyKind.Shotgunner, 4, 6, 90, y1), S(EnemyKind.Rusher, -6, 26, 90, y1)),
                new Wave(2, S(EnemyKind.Rifleman, -16, 32, 90, y1), S(EnemyKind.Grenadier, -4, 38, 90, y1), S(EnemyKind.Rifleman, 6, 36, 90, y1), S(EnemyKind.Rusher, -12, 6, 90, y1)),
                new Wave(1, S(EnemyKind.Shotgunner, -15, 37, 90, y1), S(EnemyKind.Rifleman, 2, 30, 90, y1))).CP(V(18, 8, y1), V(18, 11, y1), 270));
            beats.Add(new GoTo(V(18, 31, y1), 3f, "המשיכו למעלה"));
            beats.Add(new Talk(("צל", "חדר השרתים. אני מרגיש שזה הזמן לאוברקיל!")));
            beats.Add(new OverkillLesson().CP(V(18, 8, y2), V(18, 11, y2), 270));
            beats.Add(new Fight("פרצו את חדר השרתים", V(-10, 22, y2),
                new Wave(0, S(EnemyKind.Rifleman, -20, 22, 90, y2), S(EnemyKind.Rifleman, -12, 8, 90, y2), S(EnemyKind.Rifleman, -12, 36, 90, y2), S(EnemyKind.Rusher, -4, 22, 90, y2), S(EnemyKind.Rusher, -18, 40, 90, y2)),
                new Wave(3, S(EnemyKind.Heavy, -20, 30, 90, y2), S(EnemyKind.Rifleman, -20, 12, 90, y2), S(EnemyKind.Grenadier, -6, 40, 90, y2)),
                new Wave(1, S(EnemyKind.Shotgunner, -4, 6, 90, y2), S(EnemyKind.Rifleman, -16, 4, 90, y2), S(EnemyKind.Rusher, -8, 30, 90, y2))));
            beats.Add(new GoTo(V(18, 31, y2), 3f, "עלו לקומת ההנהלה"));
            beats.Add(new Fight("חסלו את שומרי הראש של הקולונל", V(-6, 26, y3),
                new Wave(0, S(EnemyKind.Guard, -10, 10, 90, y3), S(EnemyKind.Guard, -2, 18, 90, y3), S(EnemyKind.Rifleman, -16, 22, 90, y3), S(EnemyKind.Sniper, -14, 40, 180, y3 + 2.4f)),
                new Wave(2, S(EnemyKind.Shotgunner, -18, 12, 90, y3), S(EnemyKind.Rifleman, 4, 26, 90, y3), S(EnemyKind.Grenadier, -12, 28, 90, y3)),
                new Wave(1, S(EnemyKind.Heavy, -4, 28, 90, y3), S(EnemyKind.Rusher, -14, 6, 90, y3))).CP(V(18, 8, y3), V(18, 11, y3), 270));
            beats.Add(new Talk(("IB", "הפתח לגג מעל היציע. תרים אותי."), ("צל", "כמו בימים הטובים.")));
            beats.Add(new StepJump(V(-8, 30.6f, y3), V(-8, 33.6f, y3 + 2.4f), V(-4, 33.6f, y3 + 2.4f), 0).CP(V(-8, 26, y3), V(-6, 26, y3), 0));
            beats.Add(new GoTo(V(-8, 31, y4), 4f, "עלו לגג"));
            beats.Add(new BossFight(V(0, 6, y4), 0,
                new Wave(0, S(EnemyKind.Rifleman, -16, 6, 0, y4), S(EnemyKind.Rifleman, 16, 6, 0, y4)),
                new Wave(1, S(EnemyKind.Rusher, -12, 4, 0, y4), S(EnemyKind.Grenadier, 12, 4, 0, y4))).CP(V(-8, 31, y4), V(-5, 31, y4), 180));
            beats.Add(new Talk(("הקולונל", "זה... לא... נגמר..."), ("צל", "זה נגמר בשבילך."), ("מפעיל", "המסוק מעל הגג. עבודה מדהימה, שניכם.")));
            beats.Add(new GoTo(V(0, 22, y4), 4f, "עלו למסוק"));
            beats.Add(new Talk(("IB", "IB of Two. תמיד שניים."), ("צל", "חופשה. עכשיו.")));
        }

        public override void Grade(PostFx fx) => fx?.Grade(-6, 24, 16, 0.12f, 0.3f, new Color(1f, 0.92f, 0.85f));
    }
}
