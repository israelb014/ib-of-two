using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace IBOfTwo
{
    public enum Difficulty { Easy = 0, Normal = 1, Hard = 2 }

    [Serializable]
    public class WeaponState
    {
        public string id;
        public int barrel, mag; // 0..2
        public bool silencer, scope, shield, pimp;
    }

    [Serializable]
    public class MaskState
    {
        public int design;          // 0..9
        public Color primary = new Color(0.9f, 0.9f, 0.88f);
        public Color secondary = new Color(0.1f, 0.1f, 0.1f);
        public int pattern;         // 0..5 overlay pattern
    }

    [Serializable]
    public class Settings
    {
        public int quality = -1;    // -1 = platform default, 0 = mobile, 1 = PC high
        public float master = 0.9f, music = 0.6f, sfx = 0.9f;
        public float mouseSens = 1f, padSens = 1f;
        public bool invertY;
        public bool subtitles = true;
        public int subtitleSize = 1; // 0 small 1 normal 2 large
        public bool rumble = true;
        public bool touchAimAssist = true;
        public string bindings = "";
        public bool partnerAggressive = true;
        public bool checkUpdates = true;
    }

    [Serializable]
    public class CheckpointState
    {
        public int mission = -1;
        public int beat;
        public int moneyEarned;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int money = 2500;
        public int unlocked = 1;        // missions unlocked (1..5)
        public bool campaignDone;
        public Difficulty difficulty = Difficulty.Normal;
        public List<WeaponState> owned = new List<WeaponState>();
        public string[] loadoutIB = { "m4", "pistol9", "m24" };
        public string[] loadoutTsel = { "ak", "pistol9", "m24" };
        public MaskState maskIB = new MaskState { design = 0 };
        public MaskState maskTsel = new MaskState { design = 1, primary = new Color(0.15f, 0.15f, 0.15f), secondary = new Color(0.85f, 0.1f, 0.1f) };
        public Settings settings = new Settings();
        public CheckpointState checkpoint = new CheckpointState();
        public int[] bestTimes = new int[5];
        public int[] missionCash = new int[5];

        static string PathFor => System.IO.Path.Combine(Application.persistentDataPath, "save.json");
        public static SaveData Current { get; private set; }

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(PathFor)) Current = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFor));
            }
            catch (Exception e) { Debug.LogWarning("Save load failed: " + e.Message); }
            if (Current == null) Current = new SaveData();
            Current.EnsureDefaults();
            return Current;
        }

        public static void ResetForTests()
        {
            Current = new SaveData();
            Current.EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            foreach (var id in new[] { "pistol9", "m4", "ak", "m24" })
                if (Get(id) == null) owned.Add(new WeaponState { id = id });
            if (bestTimes == null || bestTimes.Length < 5) bestTimes = new int[5];
            if (missionCash == null || missionCash.Length < 5) missionCash = new int[5];
            if (settings == null) settings = new Settings();
            if (checkpoint == null) checkpoint = new CheckpointState();
        }

        public WeaponState Get(string id) => owned.Find(w => w.id == id);
        public bool Owns(string id) => Get(id) != null;

        public void Save()
        {
            if (App.NoSave) return;
            try { File.WriteAllText(PathFor, JsonUtility.ToJson(this, true)); }
            catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
        }
    }
}
