using UnityEngine;

namespace IBOfTwo
{
    /// Hebrew combat chatter for צל (subtitles only), plus automatic callouts driven by game events.
    public static class Callouts
    {
        public static readonly string[] Regroup = { "בדרך אליך!", "אני מגיע, תחזיק מעמד.", "רץ אליך." };
        public static readonly string[] Hold = { "מחזיק עמדה.", "לא זז מפה.", "קיבלתי, נשאר כאן." };
        public static readonly string[] Advance = { "מתקדם!", "זז קדימה, תחפה עליי!", "יוצא קדימה." };
        public static readonly string[] Aggressive = { "מצב אגרסיבי. בוא נעשה רעש!", "הולכים חזק!" };
        public static readonly string[] Passive = { "מצב פסיבי. שומר על פרופיל נמוך.", "בסדר, אני בשקט." };
        public static readonly string[] Flank = { "אתה מושך אותם, אני מאגף!", "הם לא רואים אותי. עוקף משמאל!", "איגוף! תמשיך לירות!" };
        public static readonly string[] Grenade = { "רימון!", "זורק רימון!", "תתכופף, רימון יוצא!" };
        public static readonly string[] Reloading = { "טוען!", "מחליף מחסנית!", "תחפה עליי, טוען!" };
        public static readonly string[] HaveAggro = { "כל האש עליי! תאגף אותם!", "אני מושך את כולם, זוז!", "הם מתרכזים בי!" };
        public static readonly string[] Downed = { "נפגעתי! תגרור אותי!", "אני למטה! צריך אותך!", "פצוע! בוא תעזור!" };
        public static readonly string[] Reviving = { "מחזיק אותך, תישאר איתי!", "אני כאן, קום!", "בוא, מוציא אותך מפה!" };
        public static readonly string[] Thanks = { "תודה, אחי.", "חייב לך אחת.", "כמעט הלכתי." };
        public static readonly string[] Kill = { "הורדתי אחד!", "נקי!", "עוד אחד נפל.", "טופל." };
        public static readonly string[] Overkill = { "אוברקיל! תן להם בראש!", "עכשיו! ביחד!", "הם לא יודעים מה פגע בהם!" };
        public static readonly string[] Heavy = { "כבד! תפגע לו בגב!", "השריון שלו מקדימה, תאגף אותו!" };
        public static readonly string[] Incoming = { "רימון! תזוז!", "רימון נכנס!" };
        public static readonly string[] Spotted = { "מגע! אויבים לפנים!", "יש לנו חברה!", "הם כאן!" };
        public static readonly string[] Clear = { "האזור נקי.", "נקי. ממשיכים.", "זה היה האחרון." };
        public static readonly string[] Feign = { "חכם! תשכב עד שיעבור!", "הם קנו את זה!" };
        public static readonly string[] B2B = { "גב אל גב! אל תפספס!", "מכסה את הגב שלך!" };

        static float next;
        static bool hooked;

        public static void Hook()
        {
            if (hooked) return;
            hooked = true;
            GameEvents.On += e =>
            {
                if (Mission.Current == null || Soldier.Players[1] == null || Soldier.Players[1].IsHumanControlled) return;
                switch (e)
                {
                    case "kill_tsel": if (Random.value < 0.35f) Say(Kill, 5f); break;
                    case "ib_revived": Say(Thanks, 0f); break;
                    case "tsel_revived": Say(Thanks, 0f); break;
                    case "overkill": Say(Overkill, 0f); break;
                    case "grenade_incoming": if (Random.value < 0.5f) Say(Incoming, 6f); break;
                    case "enemy_alert": Say(Spotted, 20f); break;
                    case "feign": Say(Feign, 5f); break;
                    case "wave_clear": Say(Clear, 3f); break;
                    case "heavy_spawn": Say(Heavy, 4f); break;
                }
            };
        }

        public static void Say(string[] lines, float cooldown)
        {
            if (Time.time < next) return;
            next = Time.time + Mathf.Max(cooldown, 2f);
            Subtitles.Say("צל", lines[Random.Range(0, lines.Length)]);
        }
    }
}
