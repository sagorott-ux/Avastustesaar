// Lapse õppeseis Unitys (sama loogika nagu veebimängu tund.js: S.osk, oskSettle, tnArea, tnFront, tnEasy, tnDue).
// Edusamme ei nullita kunagi automaatselt; ainult vanema nupp (Nulli) – lapse reegel.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Klotsi.Oppe
{
    /// ühe oskuse seis: S 0 uus, 1 harjutan, 2 kindel, 3 püsiv; D = päev → [ülesandeid, esimesel katsel õigesti]
    public class OskSeis
    {
        public int S, N, F, G, Iv; public string Due, Last, Gd;
        public SortedDictionary<string, int[]> D = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
    }

    public class OppeSeis
    {
        public static readonly int[] OSK_INT = { 3, 7, 30 };
        public static readonly int[] OSK_INT_LUGEMINE = { 1, 3, 7, 30 };
        public Dictionary<string, OskSeis> Osk = new Dictionary<string, OskSeis>();
        public Dictionary<string, string> Nd = new Dictionary<string, string>();
        /// Klotsu kooli peatükid: oskus → mitu peatükki õpitud; päev, millal viimati
        public Dictionary<string, int> Kool = new Dictionary<string, int>();
        public Dictionary<string, string> KoolPaev = new Dictionary<string, string>();
        public string LastNew, TunniPaev; public int TunnePaeval, Tahed;
        public Func<DateTime> Kell = () => DateTime.Now;

        public string Tana { get { return Paev(0); } }
        /// päev n päeva pärast (veebis dayStr(-n))
        public string Paev(int n) { return Kell().Date.AddDays(n).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        static int Vahe(string a, string b) { return (int)Math.Round((DateTime.Parse(b, CultureInfo.InvariantCulture) - DateTime.Parse(a, CultureInfo.InvariantCulture)).TotalDays); }

        public OskSeis St(string id) { OskSeis s; if (!Osk.TryGetValue(id, out s)) Osk[id] = s = new OskSeis(); return s; }
        public bool Ok(string id) { OskSeis s; return Osk.TryGetValue(id, out s) && s.S >= 2; }
        static int[] Iv(string id) { return id.StartsWith("read:") ? OSK_INT_LUGEMINE : OSK_INT; }

        /// ala esimene oskus raja järjekorras, mis pole kindel ja mille eeldused on kindlad
        public string Front(OppeSisu c, string ala)
        {
            foreach (var o in c.AlaOskused(ala)) if (!Ok(o.Id)) return o.Eeldus.All(Ok) ? o.Id : null;
            return null;
        }
        double Acc(OppeSisu c, string ala, int days)
        {
            int n = 0, f = 0;
            foreach (var o in c.AlaOskused(ala))
            {
                OskSeis s; if (!Osk.TryGetValue(o.Id, out s)) continue;
                for (int i = 0; i < days; i++) { int[] t; if (s.D.TryGetValue(Paev(-i), out t)) { n += t[0]; f += t[1]; } }
            }
            return n > 0 ? (double)f / n : -1;
        }
        /// mäng valib ise: rohkem aega alale, kus on rohkem lahtisi samme ja väiksem täpsus (tund.js tnArea)
        public string Area(OppeSisu c, IList<string> alad, string not, Func<string, bool> sobib)
        {
            string best = null; double bs = double.MinValue;
            foreach (var sk in alad)
            {
                if (sk == not) continue;
                var fr = Front(c, sk); if (fr == null || !sobib(fr)) continue;
                var L = c.AlaOskused(sk); double pos = L.Count == 0 ? 0 : (double)L.Count(o => Ok(o.Id)) / L.Count, a = Acc(c, sk, 7);
                string nd; int since = Nd.TryGetValue(sk, out nd) ? Vahe(nd, Tana) : 5;
                double sc = (sk == "read" || sk == "math" ? 1.3 : 1) * (1 + (1 - pos) + 1.5 * (1 - (a < 0 ? .8 : a))) + .3 * Math.Min(5, since) - (LastNew == sk ? .6 : 0) - (nd != null && since <= 1 ? 1.2 : 0);
                if (sc > bs) { bs = sc; best = sk; }
            }
            return best;
        }
        /// kerge ülesanne: kindel oskus otse eesliini all (tnEasy)
        public string Easy(OppeSisu c, IList<string> alad, string not, Random rnd, Func<string, bool> sobib)
        {
            var cand = new List<string>();
            foreach (var sk in alad)
            {
                var L = c.AlaOskused(sk); int i = L.FindIndex(o => !Ok(o.Id)); int j = (i < 0 ? L.Count : i) - 1;
                for (; j >= 0; j--) if (sobib(L[j].Id)) break;
                if (j >= 0 && L[j].Id != not && Ok(L[j].Id)) cand.Add(L[j].Id);
            }
            if (cand.Count > 0) return cand[rnd.Next(cand.Count)];
            foreach (var sk in alad) { var f = Front(c, sk); if (f != null && f != not && sobib(f)) return f; }
            return null;
        }
        public List<string> Due()
        {
            var t = Tana;
            return Osk.Where(kv => kv.Value.S >= 2 && kv.Value.Due != null && string.CompareOrdinal(kv.Value.Due, t) <= 0)
                      .OrderBy(kv => kv.Value.Due, StringComparer.Ordinal).Select(kv => kv.Key).ToList();
        }
        public string Vanim()
        {
            return Osk.Where(kv => kv.Value.S >= 2).OrderBy(kv => kv.Value.Last ?? "", StringComparer.Ordinal).Select(kv => kv.Key).FirstOrDefault();
        }

        /// iga vastus (oskAns): päevaarv ja esimese katse õigsus; koos Klotsuga tehtud ülesanne ei loe
        public void Vastus(string id, bool esimene)
        {
            var s = St(id); var d = Tana; int[] t;
            if (!s.D.TryGetValue(d, out t)) s.D[d] = t = new int[2];
            t[0]++; if (esimene) t[1]++; s.N++; if (esimene) s.F++; s.Last = d; if (s.S == 0) s.S = 1;
            while (s.D.Count > 10) s.D.Remove(s.D.Keys.First());
        }

        /// tunni lõpus (oskSettle): kindel = 2 eri päeval ≥ 3 ülesannet ja ≥ 85 %; kordamine 3 p → 1 näd → 1 kuu → püsiv
        public List<string> Settle(IEnumerable<string> ids)
        {
            var d = Tana; var won = new List<string>();
            foreach (var id in ids.Distinct())
            {
                OskSeis s; int[] t; if (!Osk.TryGetValue(id, out s) || !s.D.TryGetValue(d, out t) || t[0] == 0) continue;
                double a = (double)t[1] / t[0];
                if (s.S <= 1)
                {
                    if (t[0] >= 3 && a >= .85 && s.Gd != d) { s.G++; s.Gd = d; }
                    if (s.G >= 2) { s.S = 2; s.Iv = 0; s.Due = Paev(Iv(id)[0]); won.Add(id); }
                }
                else if (s.Due != null && string.CompareOrdinal(s.Due, d) <= 0 && t[0] >= 2)
                {
                    if (a >= .8)
                    {
                        if (s.S == 3) s.Due = Paev(60);
                        else { s.Iv++; var I = Iv(id); if (s.Iv >= I.Length) { s.S = 3; s.Due = Paev(60); won.Add(id); } else s.Due = Paev(I[s.Iv]); }
                    }
                    else if (a < .6) { s.S = 1; s.G = 1; s.Iv = 0; s.Due = null; s.Gd = d; }
                    else s.Due = Paev(1);
                }
            }
            Tahed += 3 * won.Count;
            return won;
        }

        // ---------- salvestus (PlayerPrefs / fail) ----------
        public string ToJson()
        {
            var o = new Dictionary<string, object>();
            var os = new Dictionary<string, object>();
            foreach (var kv in Osk)
            {
                var s = kv.Value; var dd = new Dictionary<string, object>();
                foreach (var d in s.D) dd[d.Key] = new List<object> { d.Value[0], d.Value[1] };
                os[kv.Key] = new Dictionary<string, object> { { "s", s.S }, { "n", s.N }, { "f", s.F }, { "g", s.G }, { "iv", s.Iv }, { "due", s.Due }, { "last", s.Last }, { "gd", s.Gd }, { "d", dd } };
            }
            o["v"] = 1; o["osk"] = os;
            o["nd"] = Nd.ToDictionary(kv => kv.Key, kv => (object)kv.Value);
            o["kool"] = Kool.ToDictionary(kv => kv.Key, kv => (object)kv.Value);
            o["koolPaev"] = KoolPaev.ToDictionary(kv => kv.Key, kv => (object)kv.Value);
            o["lastNew"] = LastNew; o["tunniPaev"] = TunniPaev; o["tunnePaeval"] = TunnePaeval; o["tahed"] = Tahed;
            return OJson.Write(o);
        }
        public static OppeSeis FromJson(string j)
        {
            var r = new OppeSeis();
            if (string.IsNullOrEmpty(j)) return r;
            object o;
            try { o = OJson.Parse(j); } catch { return r; }
            var os = OJson.O(o, "osk");
            if (os != null) foreach (var kv in os)
                {
                    var x = kv.Value; if (!(x is Dictionary<string, object>)) continue;
                    var s = new OskSeis { S = OJson.I(x, "s"), N = OJson.I(x, "n"), F = OJson.I(x, "f"), G = OJson.I(x, "g"), Iv = OJson.I(x, "iv"), Due = OJson.S(x, "due"), Last = OJson.S(x, "last"), Gd = OJson.S(x, "gd") };
                    var dd = OJson.O(x, "d");
                    if (dd != null) foreach (var d in dd) { var l = d.Value as List<object>; if (l != null && l.Count == 2) s.D[d.Key] = new[] { (int)(double)l[0], (int)(double)l[1] }; }
                    r.Osk[kv.Key] = s;
                }
            var nd = OJson.O(o, "nd"); if (nd != null) foreach (var kv in nd) if (kv.Value is string) r.Nd[kv.Key] = (string)kv.Value;
            var ko = OJson.O(o, "kool"); if (ko != null) foreach (var kv in ko) if (kv.Value is double) r.Kool[kv.Key] = (int)(double)kv.Value;
            var kp = OJson.O(o, "koolPaev"); if (kp != null) foreach (var kv in kp) if (kv.Value is string) r.KoolPaev[kv.Key] = (string)kv.Value;
            r.LastNew = OJson.S(o, "lastNew"); r.TunniPaev = OJson.S(o, "tunniPaev"); r.TunnePaeval = OJson.I(o, "tunnePaeval"); r.Tahed = OJson.I(o, "tahed");
            return r;
        }
    }
}
