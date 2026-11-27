using UnityEngine;

namespace IBOfTwo
{
    /// Aggro between the two mercenaries (index 0 = IB, 1 = צל) and the Overkill meters.
    public static class Aggro
    {
        public static readonly float[] value = new float[2];
        public static readonly float[] overkill = new float[2];
        public static readonly float[] feignUntil = new float[2];
        public static float overkillUntil;
        public static bool OverkillActive => Time.time < overkillUntil;
        public static bool OverkillReady => overkill[0] >= 100f && overkill[1] >= 100f && !OverkillActive;
        public const float OverkillDuration = 9f;

        public static void Reset()
        {
            for (int i = 0; i < 2; i++) { value[i] = 0; overkill[i] = 0; feignUntil[i] = 0; }
            overkillUntil = 0;
        }

        /// -1 .. +1 ; positive means IB holds the aggro.
        public static float Balance => (value[0] - value[1]) / (value[0] + value[1] + 8f);

        public static void Add(Soldier s, float amount)
        {
            if (s == null || s.playerIndex < 0) return;
            int i = s.playerIndex;
            if (Time.time < feignUntil[i]) return;
            value[i] = Mathf.Min(100f, value[i] + amount);
        }

        public static float ShareOf(int i) => (value[i] + 2f) / (value[0] + value[1] + 4f);
        public static bool IsPeak(int i) => (i == 0 ? Balance : -Balance) > 0.55f && value[i] > 25f;
        public static bool IsGhost(int i) => IsPeak(1 - i) || Time.time < feignUntil[i];

        public static void Feign(int i, float seconds)
        {
            value[i] = 0;
            feignUntil[i] = Time.time + seconds;
        }

        public static void Tick(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                value[i] = Mathf.Max(0, value[i] - (value[i] * 0.045f + 1.2f) * dt);
                if (OverkillActive) continue;
                // Both the aggro holder and the flanker charge their meters, the original way.
                float rate = IsPeak(i) ? 6.5f : IsGhost(i) ? 6.5f : 0.6f;
                overkill[i] = Mathf.Min(100f, overkill[i] + rate * dt);
            }
            if (OverkillActive)
                for (int i = 0; i < 2; i++) overkill[i] = Mathf.Max(0, 100f * (overkillUntil - Time.time) / OverkillDuration);
        }

        public static void ActivateOverkill()
        {
            if (!OverkillReady) return;
            overkillUntil = Time.time + OverkillDuration;
            GameEvents.Raise("overkill");
        }
    }

    /// Tiny global event channel used for callouts, tutorial checks and tests.
    public static class GameEvents
    {
        public static event System.Action<string> On;
        public static readonly System.Collections.Generic.Dictionary<string, int> Counts = new System.Collections.Generic.Dictionary<string, int>();
        public static void Raise(string e)
        {
            Counts.TryGetValue(e, out var c); Counts[e] = c + 1;
            On?.Invoke(e);
        }
        public static int Count(string e) => Counts.TryGetValue(e, out var c) ? c : 0;
    }
}
