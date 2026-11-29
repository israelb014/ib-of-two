using UnityEngine;
using static IBOfTwo.MK;

namespace IBOfTwo
{
    /// Mission 3 – harbor at night: stealth with aggro, co-op snipe, shield push along the pier, warehouse.
    public class M3Harbor : Mission
    {
        protected override void Build()
        {
            title = "נמל בלילה";
            place = "נמל פורט-קרוס · חוף הצפון הבדיוני";
            briefing = "משלוח נשק של \"העקרב השחור\" עוגן הלילה בנמל פורט-קרוס. הלקוח רוצה שהמשלוח לא יגיע ליעדו.\n\n" +
                       "• התגנבו דרך חצר המכולות (אגרו נמוך = שקט)\n• צליפה משותפת על השומרים במגדל\n• התקדמו לאורך המזח מאחורי המגן\n• השמידו את המשלוח במחסן ובצאו בסירה\n\nתשלום: 30,000$.";
            music = "combat_2"; calmMusic = "stealth"; ambient = "water";
            grunts = new[] { "Enemy_GasMask", "Enemy_Thug" };
            startPos = V(0, -8); startPos2 = V(2, -10); startYaw = 0;
            briefCamPos = V(26, 150, 10); briefCamLook = V(0, 200, 0);
            Seed(33); Kit.Signs = new[] { "מחסן 3", "מכס", "משרד הנמל", "מזח 7" };
            Kit.Sky("kloppenheim_02", 0.45f, 200, new Color(0.06f, 0.08f, 0.12f), 0.008f, 1.1f);
            Kit.Sun(new Vector3(32, 250, 0), new Color(0.6f, 0.7f, 1f), 0.6f);
            Kit.Ground(V(0, 80), new Vector2(80, 210), "concrete_floor_02", 0.2f);
            Kit.Ground(V(0, 285), new Vector2(80, 70), "concrete_floor_02", 0.2f);
            Kit.Box(V(0, 217.5f, -1f), new Vector3(16, 1f, 65), "concrete_floor_02", 0, CoverKind.None, 0.25f, null, "pier");
            Kit.LowWall(V(-8.2f, 205), 90, 40, "concrete_wall_008"); Kit.LowWall(V(8.2f, 205), 90, 40, "concrete_wall_008");
            Kit.LowWall(V(-8.2f, 240), 90, 20, "concrete_wall_008"); Kit.LowWall(V(8.2f, 240), 90, 20, "concrete_wall_008");
            // Water on both sides of the dock.
            var water = Kit.Box(V(0, 160, -2.4f), new Vector3(600, 0.2f, 700), "water", 0, CoverKind.None, 0.02f, null, "water");
            water.layer = Layers.NoNav;
            Bounds(V(-40, -25), V(40, 320), 3f, "concrete_wall_008");
            Outskirts(-15, 190, 31, 38, "harbor");
            // A: container yard (stealth)
            for (int i = 0; i < 10; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * R(8, 30), z = 8 + i * 5.5f;
                Kit.Container(V(x, z), R(0, 1) < 0.5f ? 0 : 90, i % 3 == 0 ? "green_metal_rust" : i % 3 == 1 ? "container_side" : "corrugated_iron_02");
                if (i % 3 == 0) Kit.Container(V(x, z, 2.6f), 0, "container_side");
            }
            CoverField(V(0, 30), new Vector2(60, 50), 9f, "harbor");
            Lamp(V(-12, 20)); Lamp(V(14, 40)); Lamp(V(-6, 55));
            // B: sniper nest + crane tower targets
            Kit.Sandbags(V(-3, 66), 0, 3f); Kit.Sandbags(V(3, 66), 0, 3f);
            Kit.Box(V(-14, 112), new Vector3(10, 5, 8), "metal_plate", 0, CoverKind.None, 0.3f, null, "tower");
            Kit.Ramp(V(-6, 124, 0), V(-11, 116.2f, 5f), 3, "metal_grate_rusty");
            Kit.LowWall(V(-14, 109, 5f), 0, 6f, "metal_plate");
            Kit.Box(V(14, 104), new Vector3(8, 4, 8), "metal_plate", 0, CoverKind.None, 0.3f, null, "tower2");
            Lamp(V(-14, 112, 6f)); Lamp(V(14, 104, 5f));
            // C: main yard fight
            for (int i = 0; i < 8; i++) Kit.Container(V((i % 2 == 0 ? -1 : 1) * R(10, 28), 125 + i * 7), R(0, 1) < 0.5f ? 0 : 90, i % 2 == 0 ? "container_side" : "green_metal_rust");
            CoverField(V(0, 150), new Vector2(60, 50), 8f, "harbor");
            Lamp(V(0, 140)); Lamp(V(-18, 165)); Lamp(V(18, 160));
            // D: the pier (narrower, 14 m wide) leading to the ship
            for (int i = 0; i < 6; i++) MK.Piece(V((i % 2 == 0 ? -4 : 4), 192 + i * 9), 0, "harbor");
            Lamp(V(-6, 200)); Lamp(V(6, 225));
            // Ship deck (raised) at the end of the pier
            Kit.Box(V(0, 262), new Vector3(30, 3f, 26), "metal_plate", 0, CoverKind.None, 0.3f, null, "deck");
            Kit.Ramp(V(0, 239.5f, 0), V(0, 249.3f, 3f), 7, "metal_grate_rusty");
            Kit.Box(V(0, 268, 3f), new Vector3(10, 4, 8), "blue_metal_plate", 0, CoverKind.High, 0.3f, null, "bridge");
            for (int i = 0; i < 4; i++) Kit.Crate(V(-9 + i * 6, 258, 3f), i * 15, 1.2f);
            Kit.Ramp(V(10, 274.7f, 3f), V(10, 284.5f, 0f), 5, "metal_grate_rusty");
            // E: warehouse
            Kit.Building(V(0, 296), 34, 22, 6f, "corrugated_iron_02", "corrugated_iron_02", "hangar_concrete_floor", new Kit.Door(2, 0.8f, 4f), new Kit.Door(0, 0.5f, 3f));
            CoverField(V(0, 296), new Vector2(28, 16), 6f, "harbor");
            Kit.Lamp(V(-8, 296, 5.5f), new Color(0.9f, 0.85f, 0.7f), 16, 2.5f, true); Kit.Lamp(V(8, 296, 5.5f), new Color(0.9f, 0.85f, 0.7f), 16, 2.5f, true);
            Kit.Box(V(0, 314), new Vector3(8, 0.3f, 4), "brown_planks_05", 0, CoverKind.None, 1f, null, "boatdock");
            Kit.Crate(V(-8, 300), 0, 1.3f); Kit.Crate(V(8, 294), 0, 1.3f);
        }

        void Lamp(Vector3 p)
        {
            Kit.Box(p, new Vector3(0.25f, 7, 0.25f), "metal_plate", 0, CoverKind.None, 1f, null, "pole");
            var l = Kit.Lamp(p + Vector3.up * 7.2f, new Color(1f, 0.8f, 0.5f), 26f, 6f, true, p.y < 1f);
            l.spotAngle = 95;
        }

        static Spawn Pat(EnemyKind k, float x1, float z1, float x2, float z2, float y = 0) => new Spawn(k, V(x1, z1, y), 0, false) { mode = EnemyBrain.Mode.Patrol, patrol = new[] { V(x1, z1, y), V(x2, z2, y) } };

        protected override void Script()
        {
            beats.Add(new Talk(("מפעיל", "השומרים לא יודעים שאתם כאן. שמרו על זה ככה."), ("צל", "מעבר לפסיבי. בלי רעש."), ("IB", "התכופף ותישאר צמוד אליי.")));
            beats.Add(new Act(m => { var p = Soldier.Players[1].brain as PartnerBrain; if (p != null && !App.AutoPlay) p.aggressive = false; }, false));
            beats.Add(new Sneak("התגנבו דרך חצר המכולות", V(0, 62),
                Pat(EnemyKind.Guard, -20, 14, -20, 40), Pat(EnemyKind.Guard, 18, 20, 4, 30), Pat(EnemyKind.Guard, -8, 45, 10, 50), Pat(EnemyKind.Guard, 22, 52, 22, 30)));
            beats.Add(new CoopSnipe(V(-3, 65), V(3, 65), 0,
                new Spawn(EnemyKind.Guard, V(-14, 111, 5f), 180, true) { patrol = new[] { V(-16, 111, 5f), V(-11, 111, 5f) } },
                new Spawn(EnemyKind.Guard, V(14, 104, 4f), 180, true) { patrol = new[] { V(12, 103, 4f), V(16, 105, 4f) } },
                new Spawn(EnemyKind.Guard, V(0, 118), 180, true) { patrol = new[] { V(-3, 118), V(4, 116) } }).CP(V(-3, 62), V(3, 62), 0));
            beats.Add(new Talk(("קול בקשר", "אזעקה! פורצים בנמל!"), ("צל", "נגמר השקט. חוזר לאגרסיבי!")));
            beats.Add(new Act(m => { var p = Soldier.Players[1].brain as PartnerBrain; if (p != null) p.aggressive = SaveData.Current.settings.partnerAggressive; }, false));
            beats.Add(new Fight("פרצו את חצר המכולות", V(0, 170),
                new Wave(0, S(EnemyKind.Rifleman, -12, 135), S(EnemyKind.Rifleman, 10, 140), S(EnemyKind.Grenadier, 0, 150), S(EnemyKind.Rusher, -20, 145), S(EnemyKind.Sniper, -14, 112, 180, 5f)),
                new Wave(2, S(EnemyKind.Rifleman, -8, 165), S(EnemyKind.Shotgunner, 12, 160), S(EnemyKind.Rifleman, 20, 170), S(EnemyKind.Rusher, 0, 172)),
                new Wave(1, S(EnemyKind.Heavy, 0, 178), S(EnemyKind.Rifleman, -16, 176), S(EnemyKind.Rifleman, 16, 176))).CP(V(-2, 100), V(2, 99), 0));
            beats.Add(new GoTo(V(0, 184), 4f, "התקדמו אל המזח"));
            beats.Add(new Talk(("צל", "יש פה דלת פלדה. אני מרים אותה כמגן, תישאר מאחוריי ותירה!")));
            beats.Add(new ShieldPush(V(0, 186), V(0, 240), true,
                new Wave(0, S(EnemyKind.Rifleman, -4, 236), S(EnemyKind.Rifleman, 4, 238), S(EnemyKind.Rifleman, 0, 255, 180, 3f), S(EnemyKind.Sniper, -10, 262, 180, 3f)),
                new Wave(2, S(EnemyKind.Rifleman, -8, 258, 180, 3f), S(EnemyKind.Grenadier, 8, 258, 180, 3f), S(EnemyKind.Rusher, 0, 242)),
                new Wave(1, S(EnemyKind.Shotgunner, -3, 246), S(EnemyKind.Rifleman, 3, 246))).CP(V(-2, 182), V(2, 181), 0));
            beats.Add(new Fight("השתלטו על סיפון האונייה", V(0, 268),
                new Wave(0, S(EnemyKind.Rifleman, -10, 266, 180, 3f), S(EnemyKind.Rifleman, 10, 266, 180, 3f), S(EnemyKind.Shotgunner, 0, 272, 180, 3f)),
                new Wave(1, S(EnemyKind.Rusher, 10, 278, 180, 0f), S(EnemyKind.Rifleman, 6, 272, 180, 3f))).CP(V(-2, 240), V(2, 239), 0));
            beats.Add(new Fight("נקו את המחסן", V(0, 300),
                new Wave(0, S(EnemyKind.Rifleman, -10, 292), S(EnemyKind.Rifleman, 8, 298), S(EnemyKind.Grenadier, 0, 304), S(EnemyKind.Rusher, -12, 302)),
                new Wave(2, S(EnemyKind.Heavy, 0, 305), S(EnemyKind.Shotgunner, 12, 300), S(EnemyKind.Rifleman, -6, 306))).CP(V(10, 280), V(12, 279), 0));
            beats.Add(new Charges(new[] { V(-8, 300), V(8, 294) }).CP(V(0, 288), V(2, 287), 0));
            beats.Add(new GoTo(V(0, 313), 4f, "צאו לסירה לפני הפיצוץ"));
            beats.Add(new Act(m => { Explosive.Blast(V(0, 296, 1), 14, 0, null); Hud.Banner("בום!", "המשלוח הושמד"); }, false));
            beats.Add(new Talk(("צל", "זה מה שאני קורא לזיקוקים."), ("מפעיל", "עבודה יפה. הלקוח מרוצה.")));
        }

        public override void Grade(PostFx fx) => fx?.Grade(-15, 22, -24, 0.6f, 0.34f, new Color(0.85f, 0.9f, 1f));
    }

    /// Stealth step: guards patrol; reach the target point. Raising the alarm turns it into a firefight but still completes on arrival.
    public class Sneak : Beat
    {
        readonly Vector3 target; readonly Spawn[] guards; readonly System.Collections.Generic.List<Soldier> alive = new System.Collections.Generic.List<Soldier>();
        bool alarm;
        public Sneak(string obj, Vector3 target, params Spawn[] g) { objective = obj; this.target = target; guards = g; }
        public override void Start(Mission m)
        {
            alive.Clear(); alarm = false;
            foreach (var g in guards) { var e = m.Enemy(g.kind, g.pos, g.yaw, EnemyBrain.Mode.Patrol, g.variant); (e.brain as EnemyBrain).patrol = g.patrol; alive.Add(e); }
        }
        public override bool Tick(Mission m)
        {
            alive.RemoveAll(s => s == null || s.IsDead);
            if (!alarm && alive.Exists(s => (s.brain as EnemyBrain).mode == EnemyBrain.Mode.Combat))
            {
                alarm = true; Hud.Toast("גילו אתכם!"); Sfx.Music(m.music);
                objective = "חסלו את השומרים"; Hud.Objective(objective);
            }
            if (alarm) return alive.Count == 0 || FlatDist(IB.transform.position, target) < 4f && alive.TrueForAll(s => Vector3.Distance(s.transform.position, IB.transform.position) > 25f);
            return FlatDist(IB.transform.position, target) < 4f;
        }
        public override Vector3? Guide(Mission m)
        {
            if (alarm && alive.Count > 0) { Soldier b = null; float bd = 1e9f; foreach (var s in alive) { float d = Vector3.Distance(s.transform.position, IB.transform.position); if (d < bd) { bd = d; b = s; } } return b.transform.position; }
            return target;
        }
    }

    /// Plant charges at several points (interact at each).
    public class Charges : Beat
    {
        readonly Vector3[] spots; int planted; readonly System.Collections.Generic.List<GameObject> objs = new System.Collections.Generic.List<GameObject>();
        public Charges(Vector3[] s) { spots = s; objective = "הניחו מטעני חבלה על המשלוח"; }
        public override void Start(Mission m)
        {
            planted = 0; objs.Clear();
            foreach (var p in spots)
            {
                var go = new GameObject("charge"); go.transform.SetParent(m.dyn, false); go.transform.position = p;
                var it = go.AddComponent<Interactable>(); it.prompt = "הנח מטען"; it.radius = 2.2f;
                it.canUse = s => s.playerIndex >= 0;
                it.onUse = s => { planted++; it.enabled = false; Sfx.At("switch", p, 0.8f); Hud.Toast($"מטען {planted}/{spots.Length}"); GameEvents.Raise("charge"); };
                Marker.Create(go.transform, p);
                objs.Add(go);
            }
        }
        public override bool Tick(Mission m)
        {
            if (App.AutoPlay)
            {
                var b = IB.brain as PartnerBrain;
                var next = objs.Find(o => o.GetComponent<Interactable>().enabled);
                if (next != null && (b.task == null || b.task.arrived && !b.task.interact)) b.task = new BotTask { pos = next.transform.position, tol = 1.6f, interact = true };
            }
            return planted >= spots.Length;
        }
        public override void End(Mission m) { if (App.AutoPlay) (IB.brain as PartnerBrain).task = null; }
        public override Vector3? Guide(Mission m) { var next = objs.Find(o => o != null && o.GetComponent<Interactable>().enabled); return next != null ? next.transform.position : (Vector3?)null; }
    }
}
