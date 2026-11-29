using System.Text;
using System.Text.RegularExpressions;
using RTLTMPro;

namespace IBOfTwo
{
    /// RTLTMPro text with fixes for what its converter gets wrong in Hebrew UI strings:
    /// square/curly brackets next to Hebrew are not mirrored (only parentheses are), and list numbering
    /// "1. text" comes out as ".1". Every Hebrew label in the game goes through this.
    public class HebText : RTLTextMeshPro
    {
        public override string text
        {
            get => base.text;
            set => base.text = Prep(value);
        }

        static readonly Regex Numbering = new Regex(@"(^|\n)(\d{1,3})\.(\s)", RegexOptions.Compiled);

        static bool Heb(char c) => c >= 0x0590 && c <= 0x05FF;

        public static string Prep(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = Numbering.Replace(s, m => m.Groups[1].Value + "." + m.Groups[2].Value + m.Groups[3].Value);
            if (s.IndexOfAny(new[] { '[', ']', '{', '}' }) < 0) return s;
            var sb = new StringBuilder(s);
            for (int i = 0; i < sb.Length; i++)
            {
                char c = sb[i];
                if (c != '[' && c != ']' && c != '{' && c != '}') continue;
                bool near = (i > 0 && Heb(sb[i - 1])) || (i + 1 < sb.Length && Heb(sb[i + 1]));
                if (!near) continue;
                sb[i] = c == '[' ? ']' : c == ']' ? '[' : c == '{' ? '}' : '{';
            }
            return sb.ToString();
        }
    }
}
