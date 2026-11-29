using UnityEngine;
using static IBOfTwo.MK;

namespace IBOfTwo
{
    /// Mission 1 – training camp. A combined tutorial for every mechanic, ending in a live-fire exercise.
    public class M1Camp : Mission
    {
        protected override void Build()
        {
            title = "מחנה אימונים";
            place = "בסיס \"צוק אדום\" · מדבר הנגב הבדיוני";
            briefing = "ברוכים הבאים לחברת \"שכירי הצל\". לפני שמקבלים חוזה אמיתי, עוברים את המסלול של הסמל קרמר.\n\n" +
                       "• תנועה, מחסה וירי\n• אגרו: מי שיורה יותר מושך את האש\n• קפיצת מדרגה, גב אל גב, צליפה משותפת ומגן\n• גרירה והחייאה של השותף\n\nבסוף: תרגיל אש חיה מול הצוות האדום.";
            music = "combat_3"; calmMusic = "tension"; ambient = "camp";
            grunts = new[] { "Enemy_Security" };
            startPos = V(0, 2); startPos2 = V(2, 0); startYaw = 0;
            briefCamPos = V(18, 60, 8); briefCamLook = V(0, 120, 0);
            Seed(11); Kit.Signs = new[] { "מפקדה", "שק\"ם", "נשקייה", "חדר אוכל", "מרפאה" };
            Kit.Ground(V(0, 230), new Vector2(110, 520), "dry_ground_01", 0.18f);
            Bounds(V(-45, -20), V(45, 480), 4f, "concrete_block_wall");
            Kit.Sky("kloofendal_38d_partly_cloudy", 0.8f, 80, new Color(0.75f, 0.72f, 0.65f), 0.0025f, 1.1f);
            Kit.Sun(new Vector3(48, 130, 0), new Color(1f, 0.95f, 0.85f), 1.35f);
            Outskirts(0, 470, 33, 43, "military");
            Outskirts(10, 125, 16, 26, "military");
            // A: barracks
            for (int i = 0; i < 3; i++)
            {
                Kit.Building(V(-25, 8 + i * 16), 12, 9, 3.4f, "concrete_wall_008", "corrugated_iron_02", "concrete_floor_worn_001", new Kit.Door(1, 0.5f));
                Kit.Building(V(25, 8 + i * 16), 12, 9, 3.4f, "concrete_wall_008", "corrugated_iron_02", "concrete_floor_worn_001", new Kit.Door(3, 0.5f));
            }
            Kit.Prop("flood_lights", V(-12, 20), 40); Kit.Prop("flood_lights", V(12, 30), -40);
            Kit.Prop("covered_car", V(-14, 6), 80); Kit.Prop("old_tyre", V(10, 12), 0); Kit.Prop("old_tyre", V(10.8f, 12.4f), 30);
            // B: obstacle course with sandbags
            Kit.Sandbags(V(0, 55), 0, 4f); Kit.Sandbags(V(-6, 62), 0, 3f); Kit.Sandbags(V(6, 62), 0, 3f);
            Kit.CrateStack(V(-10, 70), 10); Kit.CrateStack(V(10, 72), -10); Kit.Barrier(V(0, 75), 0);
            // C: shooting range
            Kit.Sandbags(V(-4, 95), 0, 3f); Kit.Sandbags(V(4, 95), 0, 3f);
            Kit.LowWall(V(-8, 124), 0, 3f, "concrete_wall_008"); Kit.LowWall(V(0, 128), 0, 3f, "concrete_wall_008"); Kit.LowWall(V(8, 124), 0, 3f, "concrete_wall_008");
            Kit.Box(V(0, 134), new Vector3(40, 4, 1), "concrete_block_wall", 0, CoverKind.High, 0.4f, null, "berm");
            Kit.Box(V(-20, 134), new Vector3(1, 4, 1), "concrete_block_wall", 0, CoverKind.High);
            // D: grenade pit and melee dummies
            Kit.Sandbags(V(0, 148), 0, 4f);
            for (int i = 0; i < 3; i++) Kit.Crate(V(-3 + i * 3, 162), i * 20, 1f);
            Kit.Box(V(0, 170), new Vector3(30, 0.3f, 0.3f), "brown_planks_05", 0, CoverKind.None);
            // E: container maze for the live-fire / aggro drill
            Kit.Container(V(-12, 190), 0); Kit.Container(V(12, 194), 10); Kit.Container(V(-4, 205), 90); Kit.Container(V(8, 214), 0, "green_metal_rust");
            Kit.Container(V(-14, 218), 75, "green_metal_rust"); Kit.Container(V(18, 224), 90);
            CoverField(V(0, 205), new Vector2(60, 30), 7f, "military");
            // F: training wall + platform for the step jump
            Kit.Box(V(0, 238), new Vector3(88, 3.4f, 12), "concrete_wall_008", 0, CoverKind.None, 0.4f, null, "platform");
            Kit.Ramp(V(0, 262, 0), V(0, 244.5f, 3.4f), 8, "concrete_floor_worn_001");
            Kit.Box(V(-25, 244.2f, 3.4f), new Vector3(0.4f, 1f, 0.4f), "metal_plate", 0);
            // G: back-to-back ring
            for (int i = 0; i < 8; i++) { float a = i * 45f; Kit.Sandbags(V(0, 285) + Quaternion.Euler(0, a, 0) * Vector3.forward * 11f, a, 3f); }
            CoverField(V(0, 285), new Vector2(70, 34), 9f, "military");
            // H: feign / revive / shield lane
            Kit.LowWall(V(-6, 305), 0, 4f, "concrete_wall_008"); Kit.LowWall(V(6, 305), 0, 4f, "concrete_wall_008");
            Kit.Box(V(-12, 318), new Vector3(1, 3.2f, 30), "concrete_block_wall", 0, CoverKind.High); Kit.Box(V(12, 318), new Vector3(1, 3.2f, 30), "concrete_block_wall", 0, CoverKind.High);
            Kit.CrateStack(V(-6, 336), 0); Kit.CrateStack(V(6, 338), 0);
            // I: sniper nest
            Kit.Sandbags(V(-2.5f, 352), 0, 3f); Kit.Sandbags(V(2.5f, 352), 0, 3f);
            CoverField(V(0, 430), new Vector2(60, 30), 8f, "military");
            Kit.Container(V(-18, 440), 0); Kit.Container(V(18, 445), 0);
            // J: helipad
            Kit.Box(V(0, 466), new Vector3(14, 0.15f, 14), "concrete_floor_painted", 0, CoverKind.None);
            Kit.Lamp(V(-7, 466, 0.5f), new Color(1f, 0.3f, 0.2f), 6, 2f); Kit.Lamp(V(7, 466, 0.5f), new Color(1f, 0.3f, 0.2f), 6, 2f);
        }

        int Before(string e) => GameEvents.Count(e);

        protected override void Script()
        {
            int c0 = 0;
            beats.Add(new Talk(("הסמל קרמר", "בוקר טוב, שכירי חרב. היום אני מחליט אם אתם שווים את הכסף."), ("צל", "הוא תמיד כזה נחמד?"), ("הסמל קרמר", "לך אל הסימון הראשון. עכשיו.")));
            beats.Add(new GoTo(V(0, 30), 3f, "לך אל הסימון"));
            beats.Add(new Act(m => { c0 = Before("sprint"); }, false));
            beats.Add(new Teach("רוץ אל המחסום", "החזק כדי לרוץ", "Sprint", () => FlatD(V(0, 48)) < 4f, V(0, 48)));
            beats.Add(new Act(m => c0 = Before("player_cover"), false));
            beats.Add(new Teach("היכנס למחסה מאחורי שקי החול", "התקרב לשקי החול ולחץ", "Cover", () => Before("player_cover") > c0, V(0, 53.5f),
                b => b.task = new BotTask { pos = V(0, 53.3f), tol = 0.5f, coverDir = Vector3.forward }));
            beats.Add(new Act(m => c0 = Before("crouch"), false));
            beats.Add(new Teach("כרע", "לחץ כדי לכרוע", "Crouch", () => Before("crouch") > c0, null, b => { b.task = null; b.soldier.crouched = true; GameEvents.Raise("crouch"); }));
            beats.Add(new Act(m => c0 = Before("roll"), false));
            beats.Add(new Teach("התגלגל קדימה", "זוז ולחץ בשטח פתוח כדי להתגלגל", "Cover", () => Before("roll") > c0, V(0, 80), b => { b.task = null; GameEvents.Raise("roll"); }));
            beats.Add(new GoTo(V(0, 93.5f), 3f, "גש לקו הירי").CP(V(-2, 90), V(2, 89), 0));
            beats.Add(new Talk(("הסמל קרמר", "המטרות הן בובות אימון. כוונו וירו. ראש שווה יותר.")));
            beats.Add(new Fight("פגעו בכל המטרות", V(0, 100), new Wave(0, Dummy(-8, 125), Dummy(0, 129), Dummy(8, 125), Dummy(-14, 128), Dummy(14, 128))) { music = false });
            beats.Add(new Act(m => c0 = Before("blindfire"), false));
            beats.Add(new Teach("ירי עיוור מהמחסה", "במחסה, ירה בלי לכוון", "Fire", () => Before("blindfire") > c0, V(-4, 93.6f), b => { if (b.task == null) b.task = new BotTask { pos = V(-4, 93.6f), tol = 0.5f, coverDir = Vector3.forward }; if (b.soldier.InCover) GameEvents.Raise("blindfire"); }));
            beats.Add(new Act(m => c0 = Before("player_reload"), false));
            beats.Add(new Teach("טען מחדש", "לחץ כדי לטעון", "Reload", () => Before("player_reload") > c0, null, b => { b.task = null; GameEvents.Raise("player_reload"); }));
            beats.Add(new Act(m => c0 = Before("player_grenade"), false));
            beats.Add(new GoTo(V(0, 146), 3f, "גש לבור הרימונים").CP(V(-2, 142), V(2, 141), 0));
            beats.Add(new Teach("זרוק רימון אל הארגזים", "כוון וזרוק רימון", "Grenade", () => Before("player_grenade") > c0, null, b => { b.task = null; GameEvents.Raise("player_grenade"); }));
            beats.Add(new Fight("חסל את הבובה במכת קת", V(0, 169), new Wave(0, Dummy(0, 168))) { music = false });
            beats.Add(new Talk(("הסמל קרמר", "עכשיו פקודות לשותף. תגיד לו להתקדם, להחזיק עמדה ולחזור אליך.")));
            beats.Add(new Act(m => c0 = Before("cmd_advance"), false));
            beats.Add(new Teach("פקודה: התקדם", "תן לצל פקודה להתקדם", "Advance", () => Before("cmd_advance") > c0, null, b => (Soldier.Players[1].brain as PartnerBrain).Command(PartnerBrain.Order.Advance)));
            beats.Add(new Act(m => c0 = Before("cmd_hold"), false));
            beats.Add(new Teach("פקודה: החזק עמדה", "תן לצל פקודה להחזיק עמדה", "Hold", () => Before("cmd_hold") > c0, null, b => (Soldier.Players[1].brain as PartnerBrain).Command(PartnerBrain.Order.Hold)));
            beats.Add(new Act(m => c0 = Before("cmd_regroup"), false));
            beats.Add(new Teach("פקודה: בוא אליי", "קרא לצל לחזור אליך", "Regroup", () => Before("cmd_regroup") > c0, null, b => (Soldier.Players[1].brain as PartnerBrain).Command(PartnerBrain.Order.Regroup)));
            beats.Add(new Talk(("הסמל קרמר", "תסתכלו על מד האגרו למעלה. מי שעושה יותר רעש מושך את האויבים."), ("הסמל קרמר", "כשאחד מושך את כל האש, השני כמעט שקוף להם. ככה מאגפים.")));
            beats.Add(new GoTo(V(0, 182), 4f, "היכנסו למבוך המכולות").CP(V(-2, 178), V(2, 177), 0));
            beats.Add(new Fight("תרגיל אגרו: חסלו את הצוות האדום", V(0, 220),
                new Wave(0, S(EnemyKind.Rifleman, -10, 225), S(EnemyKind.Rifleman, 6, 228), S(EnemyKind.Rifleman, 14, 222)),
                new Wave(1, S(EnemyKind.Rusher, -16, 230), S(EnemyKind.Rifleman, 0, 231), S(EnemyKind.Grenadier, 10, 231))));
            beats.Add(new GoTo(V(0, 230), 4f, "גשו לקיר האימונים").CP(V(-2, 226), V(2, 225), 0));
            beats.Add(new StepJump(V(0, 231.6f), V(0, 233.6f, 3.4f), V(3, 232.6f, 3.4f), 0));
            beats.Add(new GoTo(V(0, 268), 4f, "רדו בצד השני"));
            beats.Add(new Talk(("הסמל קרמר", "גב אל גב! כשמקיפים אתכם, אתם הופכים לצריח אחד."), ("צל", "אני על הגב שלך.")));
            beats.Add(new BackToBack(V(0, 285), 0,
                new Wave(0, Ring(V(0, 285), 24, 6, EnemyKind.Rifleman, 15)),
                new Wave(2, Ring(V(0, 285), 26, 5, EnemyKind.Rusher, 50))).CP(V(0, 284.5f), V(0, 285.5f), 0));
            beats.Add(new GoTo(V(0, 302), 4f, "גשו לשטח הפציעות").CP(V(-2, 298), V(2, 297), 0));
            beats.Add(new Act(m => c0 = Before("feign"), false));
            beats.Add(new Teach("שחק מת", "החזק כדי לשחק מת ולהעלים את האגרו", "Reload", () => Before("feign") > c0, null, b => { b.task = null; b.soldier.input.feign = true; GameEvents.Raise("feign"); }));
            beats.Add(new Act(m => { Soldier.Players[1].ForceDown(); c0 = Before("tsel_revived"); Subtitles.Say("צל", "אאוץ'! הסמל ירה בי ברובה צבע! גרור אותי למחסה!"); }, false));
            beats.Add(new Teach("גרור את צל והחייה אותו", "לחץ ליד צל כדי לגרור, ושוב כדי להחיות", "Interact", () => Before("tsel_revived") > c0, null, b => b.task = new BotTask { pos = Soldier.Players[1].transform.position, tol = 1f, interact = true }));
            beats.Add(new ShieldPush(V(0, 309), V(0, 338), false, new Wave(0, S(EnemyKind.Rifleman, -5, 345), S(EnemyKind.Rifleman, 5, 346), S(EnemyKind.Rifleman, 0, 349))).CP(V(-2, 306), V(2, 305), 0));
            beats.Add(new GoTo(V(0, 350), 4f, "גשו לעמדת הצליפה"));
            beats.Add(new CoopSnipe(V(-2.5f, 351), V(2.5f, 351), 0,
                Patrol(EnemyKind.Rifleman, V(-10, 430), V(-4, 430)), Patrol(EnemyKind.Rifleman, V(8, 436), V(14, 434)), Patrol(EnemyKind.Rifleman, V(0, 444), V(4, 448))).CP(V(-2.5f, 349), V(2.5f, 349), 0));
            beats.Add(new Talk(("הסמל קרמר", "אחרון: אוברקיל. כששני המדדים מלאים, אתם בלתי ניתנים לעצירה.")));
            beats.Add(new OverkillLesson());
            beats.Add(new Fight("נקו את השטח עד למנחת", V(0, 450),
                new Wave(0, S(EnemyKind.Rifleman, -12, 440), S(EnemyKind.Rifleman, 12, 444), S(EnemyKind.Rusher, 0, 452), S(EnemyKind.Rifleman, -20, 455)),
                new Wave(1, S(EnemyKind.Shotgunner, -6, 458), S(EnemyKind.Rifleman, 6, 458), S(EnemyKind.Rifleman, 16, 460))));
            beats.Add(new GoTo(V(0, 466), 5f, "עלו למנחת המסוק").CP(V(-2, 420), V(2, 419), 0));
            beats.Add(new Talk(("הסמל קרמר", "לא רע. בכלל לא רע. יש לכם חוזה ראשון."), ("צל", "סוף סוף. אמרתי לך שאנחנו טובים.")));
        }

        float FlatD(Vector3 p) { var a = Soldier.Players[0].transform.position; a.y = p.y = 0; return Vector3.Distance(a, p); }

        static Spawn Dummy(float x, float z) => new Spawn(EnemyKind.Rifleman, V(x, z), 180, true) { mode = EnemyBrain.Mode.Idle, variant = -2 };
        static Spawn Patrol(EnemyKind k, Vector3 a, Vector3 b) => new Spawn(k, a, 180, true) { patrol = new[] { a, b } };

        public override void Grade(PostFx fx) => fx?.Grade(-8, 20, 8, 0.1f, 0.25f, new Color(1f, 0.97f, 0.9f));
    }
}
