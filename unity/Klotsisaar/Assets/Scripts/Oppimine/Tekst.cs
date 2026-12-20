// Tekst lapse vaatesse: emoji eraldi pildiks (Unity font emojit ei joonista), ülejäänu SUURTE TÄHTEDEGA.
// Emoji pildi nimi = koodipunktid kuueteistkümnendina, '-' vahel, ilma FE0F-ta (sama mis tools/unity/oppe_eksport.py emoji_name).
using System.Collections.Generic;
using System.Text;

namespace Klotsi.Oppe
{
    public struct Tykk { public string S; public bool Emoji; }

    public static class Tekst
    {
        static bool Emo(int c)
        {
            return (c >= 0x1F000 && c <= 0x1FAFF) || (c >= 0x2600 && c <= 0x27BF) || (c >= 0x2B00 && c <= 0x2BFF) || (c >= 0x2300 && c <= 0x23FF)
                || (c >= 0x2190 && c <= 0x21FF) || c == 0x3297 || c == 0x3299 || c == 0xA9 || c == 0xAE || c == 0x203C || c == 0x2049 || c == 0x2122
                || c == 0x2139 || c == 0x24C2 || (c >= 0x25AA && c <= 0x25FE) || c == 0x2934 || c == 0x2935 || c == 0x3030 || c == 0x303D;
        }
        static bool Flag(int c) { return c >= 0x1F1E6 && c <= 0x1F1FF; }
        static bool Mod(int c) { return c == 0xFE0F || c == 0x200D || c == 0x20E3 || (c >= 0x1F3FB && c <= 0x1F3FF) || (c >= 0xE0020 && c <= 0xE007F); }

        static List<int> Cps(string s)
        {
            var r = new List<int>();
            for (int i = 0; i < s.Length; i++) { if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length) { r.Add(char.ConvertToUtf32(s[i], s[i + 1])); i++; } else r.Add(s[i]); }
            return r;
        }
        static string Str(List<int> c, int a, int b) { var sb = new StringBuilder(); for (int i = a; i < b; i++) sb.Append(char.ConvertFromUtf32(c[i])); return sb.ToString(); }

        /// tekst tükkideks: emoji (koos ZWJ, nahatooni ja lipupaaridega) ja tavaline tekst
        public static List<Tykk> Tykid(string s)
        {
            var r = new List<Tykk>(); if (string.IsNullOrEmpty(s)) return r;
            var c = Cps(s); int i = 0, t0 = 0;
            while (i < c.Count)
            {
                int j = -1;
                if (Emo(c[i]) || Flag(c[i]))
                {
                    j = i + 1;
                    while (j < c.Count && (Mod(c[j]) || c[j - 1] == 0x200D || (j == i + 1 && Flag(c[i]) && Flag(c[j])))) j++;
                }
                else if ("0123456789#*".IndexOf((char)c[i]) >= 0 && i + 1 < c.Count && (c[i + 1] == 0x20E3 || (c[i + 1] == 0xFE0F && i + 2 < c.Count && c[i + 2] == 0x20E3)))
                {
                    j = i + 1; while (j < c.Count && (c[j] == 0xFE0F || c[j] == 0x20E3)) j++;
                }
                if (j > 0)
                {
                    if (i > t0) r.Add(new Tykk { S = Str(c, t0, i) });
                    r.Add(new Tykk { S = Str(c, i, j), Emoji = true }); i = t0 = j;
                }
                else i++;
            }
            if (t0 < c.Count) r.Add(new Tykk { S = Str(c, t0, c.Count) });
            return r;
        }
        public static string EmojiNimi(string e)
        {
            var sb = new StringBuilder();
            foreach (var c in Cps(e)) { if (c == 0xFE0F) continue; if (sb.Length > 0) sb.Append('-'); sb.Append(c.ToString("x")); }
            return sb.ToString();
        }
        /// lapse vaates suured trükitähed (eesti täpitähed korras)
        public static string Suur(string s) { return string.IsNullOrEmpty(s) ? "" : s.ToUpperInvariant(); }
        public static string IlmaEmojita(string s)
        {
            var sb = new StringBuilder(); foreach (var t in Tykid(s)) sb.Append(t.Emoji ? " " : t.S);
            return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "\\s+", " ").Trim();
        }
        /// eemaldab emojid, millel on pilt (on(e) != null); ülejäänud jäävad tekstiks
        public static string IlmaEmojitaVoiTekst(string s, System.Func<string, object> on)
        {
            var sb = new StringBuilder(); foreach (var t in Tykid(s)) sb.Append(t.Emoji && on(t.S) != null ? " " : t.S);
            return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "\\s+", " ").Trim();
        }
        public static bool AinultEmoji(string s)
        {
            bool any = false; foreach (var t in Tykid(s)) { if (t.Emoji) any = true; else if (t.S.Trim().Length > 0) return false; }
            return any;
        }
    }
}
