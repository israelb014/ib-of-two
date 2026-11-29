using UnityEngine;

namespace IBOfTwo
{
    /// Reusable arena dressing used by all missions.
    public static class MK
    {
        static System.Random rng = new System.Random(1);
        static System.Random deco = new System.Random(7);   // scenery only, so gameplay layouts stay identical
        public static void Seed(int s) { rng = new System.Random(s); deco = new System.Random(s * 31 + 5); }
        static float D(float a, float b) => a + (float)deco.NextDouble() * (b - a);
        public static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        public static int RI(int a, int b) => rng.Next(a, b);

        /// Scatter low cover in a rectangle (center, size) on a jittered grid.
        public static void CoverField(Vector3 c, Vector2 size, float spacing, string style, float yaw = 0)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            for (float x = -size.x / 2 + spacing / 2; x < size.x / 2; x += spacing)
                for (float z = -size.y / 2 + spacing / 2; z < size.y / 2; z += spacing)
                {
                    if (rng.NextDouble() < 0.3) continue;
                    Vector3 p = c + rot * new Vector3(x + R(-1.2f, 1.2f), 0, z + R(-1.2f, 1.2f));
                    float y = yaw + (rng.NextDouble() < 0.5 ? 0 : 90) + R(-15, 15);
                    Piece(p, y, style);
                    if (deco.NextDouble() < 0.3) Dress.GroundDecal(p + rot * new Vector3(D(-2.5f, 2.5f), 0, D(-2.5f, 2.5f)), deco);
                }
        }

        public static void Piece(Vector3 p, float y, string style)
        {
            int k = RI(0, 4);
            switch (style)
            {
                case "military":
                    if (k == 0) Kit.Sandbags(p, y, R(2.4f, 3.6f)); else if (k == 1) Kit.Barrier(p, y); else if (k == 2) Kit.CrateStack(p, y); else Kit.Crate(p, y, 1.2f);
                    break;
                case "desert":
                    if (k == 0) Kit.LowWall(p, y, R(2.5f, 4f), "clay_plaster"); else if (k == 1) Kit.Crate(p, y, 1.1f); else if (k == 2) Kit.Sandbags(p, y, 3f); else Kit.Box(p, new Vector3(2.2f, 1.0f, 1.0f), "brown_planks_05", y, CoverKind.Low, 1f, null, "stall");
                    break;
                case "harbor":
                    if (k == 0) Kit.CrateStack(p, y); else if (k == 1) Kit.Box(p, new Vector3(1.2f, 1.1f, 1.2f), "blue_painted_planks", y, CoverKind.Low, 1f); else if (k == 2) Kit.Barrier(p, y); else Kit.Crate(p, y, 1.25f);
                    break;
                case "mountain":
                    if (k == 0) Kit.Sandbags(p, y, 3.2f); else if (k == 1) Kit.Box(p, new Vector3(R(1.6f, 2.6f), R(1.0f, 1.3f), R(1.2f, 1.8f)), "dark_rock_02", y, CoverKind.Low, 0.6f, null, "rock"); else if (k == 2) Kit.Barrier(p, y); else Kit.CrateStack(p, y);
                    break;
                case "office":
                    if (k == 0) Kit.Box(p, new Vector3(1.8f, 1.05f, 0.9f), "brown_planks_05", y, CoverKind.Low, 1f, null, "desk"); else if (k == 1) Kit.Box(p, new Vector3(2.4f, 1.2f, 0.12f), "beige_wall_001", y, CoverKind.Low, 1f, null, "partition"); else if (k == 2) Kit.Box(p, new Vector3(0.9f, 1.15f, 0.6f), "metal_plate", y, CoverKind.Low, 1f, null, "cabinet"); else Kit.Box(p, new Vector3(1.6f, 1.0f, 0.8f), "marble_01", y, CoverKind.Low, 1f, null, "counter");
                    break;
            }
        }

        /// Populates the strips between the playable lane and the boundary walls (both sides) with set dressing,
        /// and sprinkles ground decals over the lane. Purely scenic: nothing here is placed inside |x| < xIn.
        public static void Outskirts(float z0, float z1, float xIn, float xOut, string style, float y = 0)
        {
            if (App.Headless) return;
            // Mobile tier: only the light pieces (containers, crates, sandbags, small houses); no high-poly props.
            GameObject P(string id, Vector3 pos, float yaw = 0, float sc = 1) => Fx.Low ? null : Kit.Prop(id, pos, yaw, sc);
            for (float z = z0; z < z1; z += D(7f, 11f))
                foreach (float side in new[] { -1f, 1f })
                {
                    if (deco.NextDouble() < (Fx.Low ? 0.55 : 0.2)) continue;
                    float x = side * D(xIn + 1.5f, xOut - 1.5f);
                    var p = new Vector3(x, y, z); float yaw = (side < 0 ? 90 : -90) + D(-12, 12);
                    int k = deco.Next(0, 6);
                    switch (style)
                    {
                        case "military":
                            if (k == 0) Kit.Container(p, yaw + 90, deco.NextDouble() < 0.5 ? "green_metal_rust" : "container_side");
                            else if (k == 1) { Kit.CrateStack(p, yaw); P("wooden_military_crate", p + new Vector3(0, 0, 1.8f), D(0, 360)); }
                            else if (k == 2) { Kit.Sandbags(p, yaw, 3f); P("ammo_box", p + new Vector3(side * 0.9f, 0, 0), D(0, 360)); }
                            else if (k == 3) { P("covered_car", p, yaw + 90); }
                            else if (k == 4) { P("portable_generator", p, yaw); Kit.Barrel(p + new Vector3(0, 0, 1.4f), false); Kit.Barrel(p + new Vector3(0.7f, 0, 2f), false); }
                            else { P("flood_lights", p, yaw); P("old_military_compressor", p + new Vector3(0, 0, 2.5f), yaw); }
                            break;
                        case "desert":
                            if (k <= 1) Kit.Building(p + new Vector3(side * 1.5f, 0, 0), D(5, 7), D(5, 7), D(2.9f, 3.6f), deco.NextDouble() < 0.5 ? "clay_plaster" : "beige_wall_001", "mud_cracked_dry_03", null);
                            else if (k == 2) P("dead_quiver_trunk", p, D(0, 360), D(0.9f, 1.4f));
                            else if (k == 3) { Kit.Barrel(p, false); P("metal_jerrycan", p + new Vector3(0.8f, 0, 0.4f), D(0, 360)); P("old_tyre", p + new Vector3(-0.6f, 0, 1f), D(0, 360)); }
                            else if (k == 4) P("covered_car", p, yaw + 90);
                            else Kit.Sandbags(p, yaw, 2.6f);
                            break;
                        case "harbor":
                            if (k <= 1) { Kit.Container(p, yaw + 90, "container_side"); if (deco.NextDouble() < 0.5) Kit.Container(p + Vector3.up * 2.6f, yaw + 90 + D(-4, 4), "corrugated_iron_02"); }
                            else if (k == 2) { P("industrial_pastic_container", p, yaw); P("industrial_pastic_container", p + new Vector3(0, 0, 1.3f), yaw); }
                            else if (k == 3) { Kit.CrateStack(p, yaw); P("plastic_crate_02", p + new Vector3(0.9f, 0, 1.3f), D(0, 360)); }
                            else if (k == 4) { Kit.Barrel(p, false); Kit.Barrel(p + new Vector3(0.7f, 0, 0.3f), false); P("lifebuoy", p + new Vector3(0, 0, 1.2f), D(0, 360)); }
                            else P("hand_truck", p, yaw);
                            break;
                    }
                }
            for (float z = z0; z < z1; z += D(5f, 9f)) Dress.GroundDecal(new Vector3(D(-xIn, xIn), y, z), deco);
        }

        /// Ring of spawn points around a center (for waves).
        public static Spawn[] Ring(Vector3 c, float radius, int n, EnemyKind kind, float startDeg = 0)
        {
            var s = new Spawn[n];
            for (int i = 0; i < n; i++)
            {
                float a = startDeg + i * 360f / n;
                Vector3 p = c + Quaternion.Euler(0, a, 0) * Vector3.forward * radius;
                s[i] = new Spawn(kind, p, a + 180);
            }
            return s;
        }

        public static Spawn[] Line(Vector3 a, Vector3 b, int n, EnemyKind kind, float yaw)
        {
            var s = new Spawn[n];
            for (int i = 0; i < n; i++) s[i] = new Spawn(kind, Vector3.Lerp(a, b, n == 1 ? 0.5f : i / (float)(n - 1)), yaw);
            return s;
        }

        public static Spawn S(EnemyKind k, float x, float z, float yaw = 180, float y = 0) => new Spawn(k, new Vector3(x, y, z), yaw);

        public static void Fence(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; float len = d.magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 3f));
            for (int i = 0; i <= n; i++) Kit.Box(Vector3.Lerp(a, b, i / (float)n), new Vector3(0.12f, 2.4f, 0.12f), "metal_plate", 0, CoverKind.None, 1f, null, "post");
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f;
            var mesh = Kit.Box((a + b) / 2 + Vector3.up * 0.1f, new Vector3(len, 2.2f, 0.04f), "metal_grate_rusty", yaw, CoverKind.None, 0.6f, null, "fence");
        }

        /// Big boundary walls so players stay in the playable lane.
        public static void Bounds(Vector3 min, Vector3 max, float h, string mat)
        {
            Kit.Box(new Vector3((min.x + max.x) / 2, 0, min.z), new Vector3(max.x - min.x, h, 1f), mat, 0, CoverKind.None, 0.25f, null, "bound");
            Kit.Box(new Vector3((min.x + max.x) / 2, 0, max.z), new Vector3(max.x - min.x, h, 1f), mat, 0, CoverKind.None, 0.25f, null, "bound");
            Kit.Box(new Vector3(min.x, 0, (min.z + max.z) / 2), new Vector3(1f, h, max.z - min.z), mat, 0, CoverKind.None, 0.25f, null, "bound");
            Kit.Box(new Vector3(max.x, 0, (min.z + max.z) / 2), new Vector3(1f, h, max.z - min.z), mat, 0, CoverKind.None, 0.25f, null, "bound");
        }

        public static float Dunes(float x, float z) => Mathf.PerlinNoise(x * 0.012f + 10, z * 0.012f + 5) * 7f + Mathf.PerlinNoise(x * 0.05f, z * 0.05f) * 1.2f;
    }
}
