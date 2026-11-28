using UnityEngine;

namespace IBOfTwo
{
    public enum EnemyKind { Rifleman, Rusher, Shotgunner, Sniper, Grenadier, Heavy, Boss, Guard }

    public class Profile
    {
        public string model, name;
        public float health = 100, armorFront, run = 4.4f, accuracy = 1f, scale = 1f, reaction = 0.6f;
        public string primary = "m4", secondary = "pistol9";
        public int reward = 150, grenades = 0;
        public EnemyKind kind;
        public Color tint = Color.white;

        public static Profile IB => new Profile { model = "IB", name = "IB", health = 100, run = 4.6f };
        public static Profile Tsel => new Profile { model = "Tsel", name = "צל", health = 100, run = 4.6f };

        /// Enemy look set for the current mission (set by the mission).
        public static string[] Grunts = { "Enemy_Militia", "Enemy_Thug" };

        public static Profile Enemy(EnemyKind k, int variant = 0)
        {
            var grunts = Grunts;
            string m = grunts[Mathf.Abs(variant) % grunts.Length];
            switch (k)
            {
                case EnemyKind.Rusher: return new Profile { model = m, name = "תוקף", kind = k, health = 70, run = 4.9f, primary = "mp5", accuracy = 0.8f, reward = 150, reaction = 0.45f };
                case EnemyKind.Shotgunner: return new Profile { model = m, name = "ציידן", kind = k, health = 95, run = 4.5f, primary = "pump", accuracy = 0.9f, reward = 200 };
                case EnemyKind.Sniper: return new Profile { model = m, name = "צלף", kind = k, health = 70, run = 3.8f, primary = "m24", accuracy = 0.75f, reward = 300, reaction = 1.2f };
                case EnemyKind.Grenadier: return new Profile { model = m, name = "רימונאי", kind = k, health = 90, run = 4.2f, primary = "ak", accuracy = 0.8f, grenades = 4, reward = 220 };
                case EnemyKind.Heavy: return new Profile { model = "Enemy_Heavy", name = "כבד", kind = k, health = 330, armorFront = 0.8f, run = 2.6f, primary = "m249", accuracy = 0.55f, reward = 700, scale = 1.08f, reaction = 0.9f, tint = new Color(0.62f, 0.66f, 0.6f) };
                case EnemyKind.Boss: return new Profile { model = "Enemy_Heavy", name = "הקולונל", kind = k, health = 1500, armorFront = 0.82f, run = 2.4f, primary = "m249", accuracy = 0.42f, reward = 5000, scale = 1.28f, grenades = 99, reaction = 0.5f, tint = new Color(0.55f, 0.22f, 0.2f) };
                case EnemyKind.Guard: return new Profile { model = m, name = "שומר", kind = k, health = 80, run = 4.2f, primary = "ak", accuracy = 0.85f, reward = 160 };
                default: return new Profile { model = m, name = "חייל", kind = k, health = 85, run = 4.3f, primary = Random.value < 0.5f ? "ak" : "m4", accuracy = 0.85f, reward = 160, grenades = 1 };
            }
        }
    }

    public static class Diff
    {
        static Difficulty D => SaveData.Current != null ? SaveData.Current.difficulty : Difficulty.Normal;
        public static float EnemyDamage => D == Difficulty.Easy ? 0.26f : D == Difficulty.Normal ? 0.36f : 0.7f;
        public static float EnemyAccuracy => D == Difficulty.Easy ? 0.5f : D == Difficulty.Normal ? 0.65f : 0.92f;
        public static float EnemyHealth => D == Difficulty.Easy ? 0.8f : D == Difficulty.Normal ? 0.9f : 1.1f;
        public static float BleedOut => D == Difficulty.Easy ? 75f : D == Difficulty.Normal ? 55f : 35f;
        public static float Regen => D == Difficulty.Easy ? 30f : D == Difficulty.Normal ? 22f : 14f;
        public static float CashMul => D == Difficulty.Easy ? 0.8f : D == Difficulty.Normal ? 1f : 1.4f;
    }
}
