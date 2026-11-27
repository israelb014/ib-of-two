using System.Collections.Generic;
using UnityEngine;

namespace IBOfTwo
{
    public enum WeaponSlot { Primary = 0, Secondary = 1, Special = 2 }
    public enum WeaponKind { Pistol, SMG, Rifle, Shotgun, Sniper, LMG }

    public class WeaponData
    {
        public string id, name, model, sound, reloadSound;
        public WeaponSlot slot;
        public WeaponKind kind;
        public float damage, rpm, reload, spreadHip, spreadAds, range, aggro, zoom = 1.4f;
        public int mag, reserve, pellets = 1, price;
        public bool auto;
        public string desc;
        public bool TwoHanded => kind != WeaponKind.Pistol;

        public static readonly List<WeaponData> All = new List<WeaponData>
        {
            new WeaponData { id = "pistol9", name = "אקדח 9 מ\"מ", model = "Pistol_1", sound = "pistol", reloadSound = "reload_pistol", slot = WeaponSlot.Secondary, kind = WeaponKind.Pistol,
                damage = 22, rpm = 360, reload = 1.3f, spreadHip = 2.2f, spreadAds = 0.8f, range = 45, aggro = 2.5f, mag = 15, reserve = 90, price = 0, desc = "אמין ומדויק. תחמושת אינסופית במצב פצוע." },
            new WeaponData { id = "deagle", name = "אקדח כבד .50", model = "Pistol_4", sound = "pistol", reloadSound = "reload_pistol", slot = WeaponSlot.Secondary, kind = WeaponKind.Pistol,
                damage = 55, rpm = 160, reload = 1.6f, spreadHip = 3f, spreadAds = 0.7f, range = 55, aggro = 5f, mag = 7, reserve = 49, price = 4500, desc = "כוח עצירה אדיר במחיר של קצב אש איטי." },
            new WeaponData { id = "mp5", name = "תת-מקלע MP", model = "SubmachineGun_1", sound = "smg", reloadSound = "reload_smg", slot = WeaponSlot.Secondary, kind = WeaponKind.SMG,
                damage = 15, rpm = 800, reload = 1.8f, spreadHip = 3.2f, spreadAds = 1.6f, range = 40, aggro = 2.2f, mag = 30, reserve = 180, auto = true, price = 3500, desc = "קצב אש גבוה לטווח קצר." },
            new WeaponData { id = "p90", name = "תת-מקלע מהיר", model = "SubmachineGun_3", sound = "smg", reloadSound = "reload_smg", slot = WeaponSlot.Secondary, kind = WeaponKind.SMG,
                damage = 14, rpm = 950, reload = 2.0f, spreadHip = 3f, spreadAds = 1.4f, range = 40, aggro = 2.3f, mag = 50, reserve = 250, auto = true, price = 7000, desc = "מחסנית ענקית, מושלם לאיגוף." },
            new WeaponData { id = "m4", name = "רובה סער M4", model = "AssaultRifle_1", sound = "rifle", reloadSound = "reload_rifle", slot = WeaponSlot.Primary, kind = WeaponKind.Rifle,
                damage = 24, rpm = 720, reload = 2.1f, spreadHip = 2.6f, spreadAds = 0.9f, range = 70, aggro = 3.2f, mag = 30, reserve = 240, auto = true, price = 0, desc = "רובה הסער של הצוות. מאוזן בכל טווח." },
            new WeaponData { id = "ak", name = "רובה סער AK", model = "AssaultRifle2_1", sound = "rifle", reloadSound = "reload_rifle", slot = WeaponSlot.Primary, kind = WeaponKind.Rifle,
                damage = 30, rpm = 600, reload = 2.3f, spreadHip = 3.2f, spreadAds = 1.2f, range = 65, aggro = 3.8f, mag = 30, reserve = 210, auto = true, price = 0, desc = "חזק ורועש. מושך הרבה תשומת לב." },
            new WeaponData { id = "bullpup", name = "רובה בולפאפ", model = "Bullpup_1", sound = "rifle", reloadSound = "reload_rifle", slot = WeaponSlot.Primary, kind = WeaponKind.Rifle,
                damage = 28, rpm = 780, reload = 2.0f, spreadHip = 2.4f, spreadAds = 0.7f, range = 75, aggro = 3.5f, mag = 35, reserve = 280, auto = true, price = 11000, desc = "מדויק במיוחד עם כוונת אופטית." },
            new WeaponData { id = "pump", name = "רובה ציד", model = "Shotgun_1", sound = "shotgun", reloadSound = "reload_shotgun", slot = WeaponSlot.Primary, kind = WeaponKind.Shotgun,
                damage = 16, rpm = 75, reload = 2.6f, spreadHip = 6f, spreadAds = 4.5f, range = 22, aggro = 6f, mag = 7, reserve = 56, pellets = 9, price = 5000, desc = "הרסני מקרוב. מושלם לפריצת חדרים." },
            new WeaponData { id = "autoshot", name = "רובה ציד אוטומטי", model = "Shotgun_3", sound = "shotgun", reloadSound = "reload_shotgun", slot = WeaponSlot.Primary, kind = WeaponKind.Shotgun,
                damage = 13, rpm = 240, reload = 2.8f, spreadHip = 6.5f, spreadAds = 5f, range = 20, aggro = 7f, mag = 10, reserve = 80, pellets = 8, auto = true, price = 13000, desc = "קיר של עופרת." },
            new WeaponData { id = "m249", name = "מקלע M249", model = "AssaultRifle2_3", sound = "lmg", reloadSound = "reload_lmg", slot = WeaponSlot.Primary, kind = WeaponKind.LMG,
                damage = 26, rpm = 780, reload = 3.8f, spreadHip = 3.6f, spreadAds = 1.8f, range = 70, aggro = 4.5f, mag = 100, reserve = 400, auto = true, price = 16000, desc = "מקלע כבד. מלך האגרו." },
            new WeaponData { id = "m24", name = "רובה צלפים M24", model = "SniperRifle_1", sound = "sniper", reloadSound = "reload_sniper", slot = WeaponSlot.Special, kind = WeaponKind.Sniper,
                damage = 160, rpm = 50, reload = 2.6f, spreadHip = 5f, spreadAds = 0.05f, range = 200, aggro = 9f, mag = 5, reserve = 35, zoom = 5f, price = 0, desc = "ירייה אחת, הרוג אחד." },
            new WeaponData { id = "dmr", name = "רובה צלפים חצי-אוטומטי", model = "SniperRifle_3", sound = "sniper", reloadSound = "reload_sniper", slot = WeaponSlot.Special, kind = WeaponKind.Sniper,
                damage = 110, rpm = 150, reload = 2.8f, spreadHip = 4.5f, spreadAds = 0.1f, range = 180, aggro = 7f, mag = 10, reserve = 60, zoom = 4f, price = 9500, desc = "קצב אש מהיר לצלף חצי-אוטומטי." },
        };

        // Enemy-only weapons reuse the same table.
        public static WeaponData Get(string id) => All.Find(w => w.id == id) ?? All[0];

        public static readonly int[] BarrelPrice = { 1500, 3500 }, MagPrice = { 1000, 2500 };
        public const int SilencerPrice = 2000, ScopePrice = 1800, ShieldPrice = 2500, PimpPrice = 10000;
    }

    /// Runtime stats after upgrades.
    public struct WeaponStats
    {
        public float damage, rpm, spreadHip, spreadAds, range, aggro, zoom, frontalBlock;
        public int mag;
        public bool silenced, gold;

        public static WeaponStats From(WeaponData d, WeaponState s)
        {
            var st = new WeaponStats { damage = d.damage, rpm = d.rpm, spreadHip = d.spreadHip, spreadAds = d.spreadAds, range = d.range, aggro = d.aggro, zoom = d.zoom, mag = d.mag };
            if (s == null) return st;
            st.damage *= 1f + 0.15f * s.barrel; st.range *= 1f + 0.12f * s.barrel;
            st.mag = Mathf.RoundToInt(d.mag * (1f + 0.35f * s.mag));
            if (s.silencer) { st.aggro *= 0.35f; st.damage *= 0.95f; st.silenced = true; }
            if (s.scope) { st.spreadAds *= 0.55f; st.zoom = Mathf.Max(st.zoom, d.kind == WeaponKind.Sniper ? d.zoom * 1.4f : 2.4f); }
            if (s.shield) { st.aggro *= 1.4f; st.frontalBlock = 0.35f; }
            if (s.pimp) { st.aggro *= 1.6f; st.gold = true; }
            return st;
        }
    }
}
