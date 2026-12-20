// Õppesisu Unitys (U2, O-189): loeb veebimängu ekspordi Resources/Oppe/sisu.json (tools/unity/oppe_eksport.py).
// Puhas C# (ilma UnityEngine'ita), et konteineris saaks kompileerida ja testida (tools/unity/oppe_test.sh).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Klotsi.Oppe
{
    /// Väike JSON: lugemine (Dictionary/List/double/string/bool/null) ja kirjutamine (salvestus)
    public static class OJson
    {
        public static object Parse(string s) { int i = 0; var v = Val(s, ref i); return v; }
        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Val(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i); i++;
                    d[k] = Val(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return d;
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Val(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return l;
                }
            }
            if (c == '"') return Str(s, ref i);
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }
        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder(); i++;
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++; char e = s[i];
                    if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                    else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == 'r' ? '\r' : e == 'b' ? '\b' : e == 'f' ? '\f' : e);
                }
                else sb.Append(s[i]);
                i++;
            }
            i++; return sb.ToString();
        }

        public static string Write(object o) { var sb = new StringBuilder(); W(sb, o); return sb.ToString(); }
        static void W(StringBuilder sb, object o)
        {
            if (o == null) { sb.Append("null"); return; }
            if (o is string) { Q(sb, (string)o); return; }
            if (o is bool) { sb.Append((bool)o ? "true" : "false"); return; }
            if (o is int || o is long || o is double || o is float) { sb.Append(Convert.ToDouble(o).ToString("R", CultureInfo.InvariantCulture)); return; }
            var d = o as IDictionary<string, object>;
            if (d != null)
            {
                sb.Append('{'); bool f = true;
                foreach (var kv in d) { if (!f) sb.Append(','); f = false; Q(sb, kv.Key); sb.Append(':'); W(sb, kv.Value); }
                sb.Append('}'); return;
            }
            var l = o as System.Collections.IEnumerable;
            if (l != null)
            {
                sb.Append('['); bool f = true;
                foreach (var x in l) { if (!f) sb.Append(','); f = false; W(sb, x); }
                sb.Append(']'); return;
            }
            Q(sb, o.ToString());
        }
        static void Q(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var ch in s)
            {
                if (ch == '"' || ch == '\\') { sb.Append('\\').Append(ch); }
                else if (ch == '\n') sb.Append("\\n");
                else if (ch < ' ') sb.Append("\\u").Append(((int)ch).ToString("x4"));
                else sb.Append(ch);
            }
            sb.Append('"');
        }

        // mugavad lugejad
        public static Dictionary<string, object> O(object o, string k) { object v; var d = o as Dictionary<string, object>; return d != null && d.TryGetValue(k, out v) ? v as Dictionary<string, object> : null; }
        public static List<object> L(object o, string k) { object v; var d = o as Dictionary<string, object>; return d != null && d.TryGetValue(k, out v) ? v as List<object> : null; }
        public static string S(object o, string k) { object v; var d = o as Dictionary<string, object>; return d != null && d.TryGetValue(k, out v) ? v as string : null; }
        public static int I(object o, string k, int def = 0) { object v; var d = o as Dictionary<string, object>; return d != null && d.TryGetValue(k, out v) && v is double ? (int)(double)v : def; }
        public static bool B(object o, string k) { object v; var d = o as Dictionary<string, object>; return d != null && d.TryGetValue(k, out v) && v is bool && (bool)v; }
        /// string või stringide list → list (eksport annab vahel ühe, vahel mitu)
        public static List<string> Ls(object o, string k)
        {
            object v; var d = o as Dictionary<string, object>; var r = new List<string>();
            if (d == null || !d.TryGetValue(k, out v) || v == null) return r;
            if (v is string) { r.Add((string)v); return r; }
            var l = v as List<object>; if (l != null) foreach (var x in l) if (x != null) r.Add(x is double ? ((double)x).ToString(CultureInfo.InvariantCulture) : x.ToString());
            return r;
        }
        public static Dictionary<string, string> Ds(object o, string k)
        {
            var r = new Dictionary<string, string>(); var d = O(o, k); if (d == null) return r;
            foreach (var kv in d) if (kv.Value is string) r[kv.Key] = (string)kv.Value;
            return r;
        }
    }

    public class Ala { public string Id, Nimi; public List<int> Rada = new List<int>(); }

    public class Oskus
    {
        public string Id, Ala, Nimi, Kirjeldus; public int Tase; public bool Kool;
        public List<string> Eeldus = new List<string>();
    }

    public class Valik { public string V, Tekst, Pilt; }

    public class Ylesanne
    {
        public string Oskus, Tyyp, Tekst, Pilt, Juhis, Item;
        public bool PiltVeebis, Veeb;
        public List<string> Kuula = new List<string>(), Oige = new List<string>();
        public List<Valik> Valikud = new List<Valik>();
        public Dictionary<string, string> Miks = new Dictionary<string, string>();
        /// Unity leht oskab praegu valikuülesannet (tekst/emoji/pilt); oma joonistusega (klotsid, helmed, kirjutamine) tuleb hiljem
        public bool Kasutatav
        {
            get
            {
                if (Tyyp != "valik" || Veeb || PiltVeebis || Valikud.Count < 2 || Oige.Count == 0) return false;
                foreach (var v in Valikud) if (string.IsNullOrEmpty(v.Pilt) && string.IsNullOrEmpty(v.Tekst)) return false;
                if (string.IsNullOrEmpty(Pilt) && string.IsNullOrEmpty(Tekst) && Kuula.Count == 0 && string.IsNullOrEmpty(Juhis)) return false;
                return true;
            }
        }
        public bool OnOige(string v) { return Oige.Contains(v); }
    }

    /// Klotsu kooli tunni samm: t = räägib, tap = puuduta n asja, q = küsimus valikutega
    public class KoolSamm
    {
        public string K, Tekst, Kiitus; public int N;
        public List<string> Valikud = new List<string>(), Oige = new List<string>(), Kuula = new List<string>();
        public Dictionary<string, string> Miks = new Dictionary<string, string>();
        public Dictionary<string, List<string>> MiksKuula = new Dictionary<string, List<string>>();
        /// tahvli joonistus veebimängust: board({t,big,row,...}) ja put([...]) argumendid
        public string TahvelTekst, TahvelSuur, TahvelRead; public List<string> TahvelRida = new List<string>(), Laud = new List<string>();
        public bool TahvelTyhi { get { return string.IsNullOrEmpty(TahvelTekst) && string.IsNullOrEmpty(TahvelSuur) && string.IsNullOrEmpty(TahvelRead) && TahvelRida.Count == 0 && Laud.Count == 0; } }
    }

    /// veebimängu kooli tahvli (kool2.js board/put/take/clear) seis sammude kaupa
    public class Tahvel
    {
        string t, big, read; List<string> rida = new List<string>(), laud = new List<string>();
        static string Str(object o)
        {
            if (o == null) return null;
            if (o is double) return ((double)o).ToString(CultureInfo.InvariantCulture);
            var l = o as List<object>; if (l != null) return string.Join("\n", l.Where(x => x != null).Select(Str));
            return o.ToString();
        }
        static List<string> Emo(object o) { var r = new List<string>(); var l = o as List<object>; if (l != null) foreach (var x in l) if (x is string) r.Add((string)x); return r; }
        static List<string> Kord(string e, int n) { var r = new List<string>(); for (int i = 0; i < Mathf0(n); i++) r.Add(e); return r; }
        static int Mathf0(int n) { return n < 0 ? 0 : n > 20 ? 20 : n; }
        static int Num(object o) { return o is double ? (int)(double)o : 0; }
        public void Tee(string m, List<object> a)
        {
            if (m == "clear") { t = big = read = null; rida = new List<string>(); laud = new List<string>(); return; }
            if (a == null || a.Count == 0) return;
            if (m == "put" && a[0] is List<object>) { laud = Emo(a[0]); return; }
            if (m == "take") { int n = Num(a[0]); if (n > 0 && laud.Count > 0) laud = laud.Take(Math.Max(0, laud.Count - n)).ToList(); return; }
            // tunnete tunnis sõbra ja Klotsu mõttemullid (bubble(emoji,'f'|'k')) → emojid tahvlile
            if (m == "bubble") { var e = a[0] as string; if (!string.IsNullOrEmpty(e)) { if (rida.Count >= 2) rida.RemoveAt(0); rida.Add(e); } return; }
            if (m != "board") return;
            var b = a[0] as Dictionary<string, object>; if (b == null) return;
            object v; t = big = read = null; rida = new List<string>();
            if (b.TryGetValue("t", out v)) t = Str(v);
            if (b.TryGetValue("big", out v)) big = Str(v);
            var R = new List<string>();
            foreach (var k in new[] { "txt", "eq" }) if (b.TryGetValue(k, out v) && v != null) R.Add(Str(v));
            if (b.TryGetValue("syl", out v)) { var l = v as List<object>; if (l != null) R.Add(string.Join("-", l.Select(Str))); }
            if (b.TryGetValue("house", out v)) { var l = v as List<object>; if (l != null && l.Count == 3) R.Add((Str(l[0]) ?? "?") + " = " + (Str(l[1]) ?? "?") + " + " + (Str(l[2]) ?? "?")); }
            if (b.TryGetValue("line", out v)) { var d = v as Dictionary<string, object>; object n; if (d != null && d.TryGetValue("n", out n)) R.Add(string.Join(" ", Enumerable.Range(0, Num(n) + 1))); }
            if (R.Count > 0) read = string.Join("\n", R);
            if (b.TryGetValue("row", out v)) rida.AddRange(Emo(v));
            if (b.TryGetValue("emo", out v)) rida.AddRange(Emo(v));
            if (b.TryGetValue("dots", out v))
            {
                // dots: arv → täpid; massiiv [1,2,3] → täpirühmad (muster)
                var dl = v as List<object>;
                if (dl == null) rida.AddRange(Kord("🔴", Num(v)));
                else read = (read == null ? "" : read + "\n") + string.Join("    ", dl.Select(x => new string('●', Mathf0(Num(x)))));
            }
            if (b.TryGetValue("frame", out v)) { int n = Num(v); rida.AddRange(Kord("🔵", n)); if (n <= 10) rida.AddRange(Kord("⚪", 10 - n)); }
            if (b.TryGetValue("frame2", out v)) rida.AddRange(Kord("🟠", Num(v)));
            if (b.TryGetValue("rek", out v)) { var l = v as List<object>; if (l != null && l.Count > 0) { int n = Num(l[0]); rida.AddRange(Kord("🔴", Math.Min(n, 5))); rida.AddRange(Kord("⚪", Math.Max(0, n - 5))); } }
        }
        public void Kirjuta(KoolSamm k)
        {
            k.TahvelTekst = t; k.TahvelSuur = big; k.TahvelRead = read; k.TahvelRida = new List<string>(rida); k.Laud = new List<string>(laud);
        }
    }

    public class KoolTund { public string Oskus; public List<string> Pealkirjad = new List<string>(); public List<List<KoolSamm>> Peatykid = new List<List<KoolSamm>>(); }

    public class Raamat { public string Id, Pealkiri, Emoji; public List<string> LeheEmoji = new List<string>(); public List<List<string>> Laused = new List<List<string>>(); }

    public class OppeSisu
    {
        public List<Ala> Alad = new List<Ala>();
        public List<Oskus> Oskused = new List<Oskus>();
        public Dictionary<string, Oskus> OskusId = new Dictionary<string, Oskus>();
        public Dictionary<string, List<Ylesanne>> Ylesanded = new Dictionary<string, List<Ylesanne>>();
        public Dictionary<string, KoolTund> Kool = new Dictionary<string, KoolTund>();
        public List<Raamat> Raamatud = new List<Raamat>();
        public Dictionary<string, List<string>> Laused = new Dictionary<string, List<string>>();
        public List<string> Kiitus = new List<string>();
        public HashSet<string> Haaled = new HashSet<string>();
        public Dictionary<string, int[]> Pildid = new Dictionary<string, int[]>();

        public static OppeSisu Lae(string json)
        {
            var r = OJson.Parse(json); var s = new OppeSisu();
            foreach (var a in OJson.L(r, "alad") ?? new List<object>())
            {
                var al = new Ala { Id = OJson.S(a, "id"), Nimi = OJson.S(a, "nimi") };
                foreach (var x in OJson.L(a, "rada") ?? new List<object>()) al.Rada.Add((int)(double)x);
                s.Alad.Add(al);
            }
            foreach (var o in OJson.L(r, "oskused") ?? new List<object>())
            {
                var k = new Oskus { Id = OJson.S(o, "id"), Ala = OJson.S(o, "ala"), Tase = OJson.I(o, "tase"), Nimi = OJson.S(o, "nimi"), Kirjeldus = OJson.S(o, "kirjeldus"), Kool = OJson.B(o, "kool"), Eeldus = OJson.Ls(o, "eeldus") };
                s.Oskused.Add(k); s.OskusId[k.Id] = k;
            }
            var yl = OJson.O(r, "ylesanded");
            if (yl != null) foreach (var kv in yl)
                {
                    var L = new List<Ylesanne>();
                    foreach (var q in (List<object>)kv.Value)
                    {
                        var y = new Ylesanne { Oskus = kv.Key, Tyyp = OJson.S(q, "tyyp"), Tekst = OJson.S(q, "tekst") ?? "", Juhis = OJson.S(q, "juhis") ?? "", Item = OJson.S(q, "item") ?? "", Veeb = OJson.B(q, "veeb"), Kuula = OJson.Ls(q, "kuula"), Oige = OJson.Ls(q, "oige"), Miks = OJson.Ds(q, "miks") };
                        object p; var qd = (Dictionary<string, object>)q;
                        if (qd.TryGetValue("pilt", out p)) { if (p is string) y.Pilt = (string)p; else if (p is bool && (bool)p) y.PiltVeebis = true; }
                        foreach (var v in OJson.L(q, "valikud") ?? new List<object>())
                        {
                            var vd = (Dictionary<string, object>)v; object vp;
                            var va = new Valik { V = OJson.S(v, "v"), Tekst = OJson.S(v, "tekst") ?? "" };
                            if (vd.TryGetValue("pilt", out vp)) { if (vp is string) va.Pilt = (string)vp; else if (vp is bool && (bool)vp) y.PiltVeebis = true; }
                            y.Valikud.Add(va);
                        }
                        L.Add(y);
                    }
                    s.Ylesanded[kv.Key] = L;
                }
            var ko = OJson.O(r, "kool");
            if (ko != null) foreach (var kv in ko)
                {
                    var t = new KoolTund { Oskus = kv.Key, Pealkirjad = OJson.Ls(kv.Value, "pealkirjad") };
                    foreach (var ch in OJson.L(kv.Value, "peatykid") ?? new List<object>())
                    {
                        var P = new List<KoolSamm>(); var tv = new Tahvel();
                        foreach (var st in (List<object>)ch)
                        {
                            var ks = new KoolSamm { K = OJson.S(st, "k"), Tekst = OJson.S(st, "tekst") ?? "", Kiitus = OJson.S(st, "kiitus"), N = OJson.I(st, "n"), Valikud = OJson.Ls(st, "valikud"), Oige = OJson.Ls(st, "oige"), Miks = OJson.Ds(st, "miks"), Kuula = OJson.Ls(st, "kuula") };
                            var mk = OJson.O(st, "miksKuula"); if (mk != null) foreach (var m in mk) ks.MiksKuula[m.Key] = OJson.Ls(mk, m.Key);
                            // tahvli seis kandub sammust sammu (nagu veebis): samm ilma joonistuseta näitab eelmist tahvlit ja lauda
                            foreach (var c in OJson.L(st, "tahvel") ?? new List<object>()) tv.Tee(OJson.S(c, "m"), OJson.L(c, "a"));
                            tv.Kirjuta(ks);
                            P.Add(ks);
                        }
                        t.Peatykid.Add(P);
                    }
                    s.Kool[kv.Key] = t;
                }
            foreach (var b in OJson.L(r, "raamatud") ?? new List<object>())
            {
                var rb = new Raamat { Id = OJson.S(b, "id"), Pealkiri = OJson.S(b, "pealkiri"), Emoji = OJson.S(b, "emoji") };
                foreach (var l in OJson.L(b, "lehed") ?? new List<object>()) { rb.LeheEmoji.Add(OJson.S(l, "emoji") ?? ""); rb.Laused.Add(OJson.Ls(l, "laused")); }
                s.Raamatud.Add(rb);
            }
            var la = OJson.O(r, "laused");
            if (la != null) foreach (var kv in la) s.Laused[kv.Key] = OJson.Ls(la, kv.Key);
            s.Kiitus = OJson.Ls(r, "kiitus");
            foreach (var h in OJson.Ls(r, "haaled")) s.Haaled.Add(h);
            var pi = OJson.O(r, "pildid");
            if (pi != null) foreach (var kv in pi) { var l = kv.Value as List<object>; if (l != null && l.Count == 2) s.Pildid[kv.Key] = new[] { (int)(double)l[0], (int)(double)l[1] }; }
            return s;
        }

        /// lause võtme järgi (T.tuIntro jne); mitme variandi korral juhuslik
        public string Lause(string k, Random rnd = null)
        {
            List<string> l;
            if (!Laused.TryGetValue(k, out l) || l.Count == 0) return "";
            return l.Count == 1 || rnd == null ? l[0] : l[rnd.Next(l.Count)];
        }
        public List<Oskus> AlaOskused(string ala)
        {
            var A = Alad.Find(a => a.Id == ala); var r = new List<Oskus>();
            if (A == null) return r;
            foreach (var i in A.Rada) { Oskus o; if (OskusId.TryGetValue(ala + ":" + i, out o)) r.Add(o); }
            return r;
        }
        public List<Ylesanne> Kasutatavad(string id)
        {
            List<Ylesanne> L; var r = new List<Ylesanne>();
            if (Ylesanded.TryGetValue(id, out L)) foreach (var y in L) if (y.Kasutatav) r.Add(y);
            return r;
        }
    }
}
