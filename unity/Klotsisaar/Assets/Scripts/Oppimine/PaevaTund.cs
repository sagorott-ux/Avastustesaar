// Päeva tund Unitys (veebimängu tund.js tnPlan/tnStart järgi) + kujunduse reegel O-208:
//   põhiülesanne = B „Muinasjuturaamat“ (uus asi, harjutamine, kordamine, seletus) ≈ 80 %;
//   vaheülesanne = C „Lava“ ainult soojenduses/lõpus ja juba osatud oskusel, ≤ 1 C 5 ülesande kohta;
//   vale vastuse seletus alati B-s; kaks viga järjest → kuni tunni lõpuni ainult B (ja järgmine samm kergem, koos Klotsuga);
//   kolm viga järjest → hingame koos. Ajasurvet ega kaotust pole; uuesti proovimist kiidetakse.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klotsi.Oppe
{
    public enum Plokk { Soojendus, Uus, Harjutan, Kordamine, Tunded, Lopp }
    public enum Kujundus { B, C }

    public class Pesa { public Plokk K; public string Id; public bool Koos, Kergem, LavaLubatud; }

    /// mida leht järgmisena näitab
    public class Samm
    {
        public Pesa Pesa; public Ylesanne Y; public Kujundus Kuju = Kujundus.B;
        /// ploki silt (näidatakse ploki esimese ülesande ees): emoji, pealkiri, häälelause
        public string PlokiEmoji, PlokiNimi, PlokiLause;
        /// enne ülesannet Klotsu kooli peatükid (uus oskus) – alati B
        public KoolTund Kool; public List<int> KoolPeatykid = new List<int>();
        public bool Koos, Hinga, Lopp; public string Lause;
        public int Nr, Kokku;
    }

    public class Vastus
    {
        public bool Oige, Esimene, Naita;
        public string Seletus;
        public Kujundus Kuju;
    }

    public class PaevaTund
    {
        public static readonly string[] Alad = { "read", "math", "logic", "world" };
        static readonly Dictionary<Plokk, string[]> BAN = new Dictionary<Plokk, string[]>
        {
            { Plokk.Soojendus, new[] { "🔥", "Soojendus", "tuWarm" } }, { Plokk.Uus, new[] { "✨", "Uus asi", "tuNew" } },
            { Plokk.Harjutan, new[] { "💪", "Harjutan", "tuPrac" } }, { Plokk.Kordamine, new[] { "🔁", "Kordamine", "tuRev" } },
            { Plokk.Tunded, new[] { "💛", "Tunded ja sõbrad", "feBan" } }, { Plokk.Lopp, new[] { "⭐", "Viimane", "tuEnd" } },
        };

        public readonly OppeSisu C; public readonly OppeSeis S; readonly Random rnd;
        public readonly List<Pesa> Kava; int p; public int Miss, Naidatud, CArv, BArv, KoosArv, Vigu, Oigeid;
        public bool NoLava; Samm cur; int tries; Plokk? lastK; readonly HashSet<Plokk> silt = new HashSet<Plokk>();
        readonly HashSet<string> puudutatud = new HashSet<string>(); readonly Queue<string> recent = new Queue<string>();
        readonly HashSet<string> uusNahtud = new HashSet<string>(); public bool Lopetatud; public List<string> Voidetud = new List<string>();
        /// ülesandeid tunnis kokku (C piir = Kokku / 5)
        public int Kokku { get { return Kava.Count; } }

        public PaevaTund(OppeSisu c, OppeSeis s, int seeme, bool lyhike = false)
        {
            C = c; S = s; rnd = new Random(seeme); Kava = Plan(lyhike);
        }

        bool Sobib(string id) { return C.Kasutatavad(id).Count > 0; }
        string Feel()
        {
            var L = C.AlaOskused("feel").Where(o => Sobib(o.Id)).ToList(); if (L.Count == 0) return null;
            var due = S.Due().Where(x => x.StartsWith("feel:")).ToList();
            if (due.Count > 0 && rnd.NextDouble() < .5) return due[0];
            var f = L.FirstOrDefault(o => !S.Ok(o.Id) && o.Eeldus.All(S.Ok)); if (f != null) return f.Id;
            var ok = L.Where(o => S.Ok(o.Id)).ToList(); return ok.Count > 0 ? ok[rnd.Next(ok.Count)].Id : L[0].Id;
        }

        /// tunni kava (tnPlan): soojendus 2, uus 3–5, tunded 2, harjutan 3, kordamine ≤ 2×2, lõpp 1
        List<Pesa> Plan(bool lyhike)
        {
            var P = new List<Pesa>(); int k = 4;
            Func<string, bool> sob = Sobib;
            if (!lyhike) { var w = S.Easy(C, Alad, null, rnd, sob); if (w != null) { P.Add(new Pesa { K = Plokk.Soojendus, Id = w }); P.Add(new Pesa { K = Plokk.Soojendus, Id = S.Easy(C, Alad, w, rnd, sob) ?? w }); } }
            var a = S.Area(C, Alad, null, sob);
            if (a != null) { var id = S.Front(C, a); for (int i = 0; i < (lyhike ? 3 : k); i++) P.Add(new Pesa { K = Plokk.Uus, Id = id }); S.LastNew = a; S.Nd[a] = S.Tana; }
            for (int i = 0; i < (lyhike ? 1 : 2); i++) { var f = Feel(); if (f != null) P.Add(new Pesa { K = Plokk.Tunded, Id = f }); }
            if (!lyhike)
            {
                var b = S.Area(C, Alad, a, sob); var id = b != null ? S.Front(C, b) : null;
                if (id != null && S.St(id).S == 1) for (int i = 0; i < 3; i++) P.Add(new Pesa { K = Plokk.Harjutan, Id = id });
            }
            var due = S.Due().Where(Sobib).Take(lyhike ? 1 : 2).ToList();
            foreach (var id in due) { P.Add(new Pesa { K = Plokk.Kordamine, Id = id }); P.Add(new Pesa { K = Plokk.Kordamine, Id = id }); }
            if (due.Count == 0 && !lyhike) { var old = S.Vanim(); if (old != null && Sobib(old)) { P.Add(new Pesa { K = Plokk.Kordamine, Id = old }); P.Add(new Pesa { K = Plokk.Kordamine, Id = old }); } }
            if (!P.Any(x => x.K != Plokk.Soojendus)) { var f = S.Easy(C, Alad, null, rnd, sob); if (f != null) for (int i = 0; i < 3; i++) P.Add(new Pesa { K = Plokk.Harjutan, Id = f }); }
            if (!lyhike) { var e = S.Easy(C, Alad, null, rnd, sob); if (e != null) P.Add(new Pesa { K = Plokk.Lopp, Id = e }); }
            // O-208: C on lubatud ainult soojenduses ja lõpus, kokku kuni 1 iga 5 ülesande kohta (eelistus: lõpp, siis 1. soojendus)
            int cMax = P.Count / 5;
            foreach (var x in P.Where(x => x.K == Plokk.Lopp).Concat(P.Where(x => x.K == Plokk.Soojendus)))
            { if (cMax <= 0) break; x.LavaLubatud = true; cMax--; }
            return P;
        }

        Ylesanne Vali(string id)
        {
            var L = C.Kasutatavad(id); if (L.Count == 0) return null;
            var fresh = L.Where(y => !recent.Contains(y.Item)).ToList(); if (fresh.Count == 0) fresh = L;
            var y0 = fresh[rnd.Next(fresh.Count)];
            recent.Enqueue(y0.Item); while (recent.Count > 4) recent.Dequeue();
            return y0;
        }

        /// järgmine samm; Lopp = true, kui tund on läbi
        public Samm Jargmine()
        {
            if (Miss >= 3)
            {
                Miss = 0; Kergemaks();
                return cur = new Samm { Hinga = true, Lause = C.Lause("tuBreath"), Nr = Naidatud, Kokku = Kokku };
            }
            while (p < Kava.Count)
            {
                var pe = Kava[p++]; var y = Vali(pe.Id);
                if (y == null) continue;
                var s = new Samm { Pesa = pe, Y = y, Nr = Naidatud + 1, Kokku = Kokku };
                bool first = pe.K == Plokk.Uus && uusNahtud.Add(pe.Id);
                s.Koos = pe.Koos || (first && S.St(pe.Id).N == 0);
                // Klotsu kooli tund enne uut oskust (1. päeval 2 peatükki, siis 1 päevas), alati B
                KoolTund kt;
                if (first && C.Kool.TryGetValue(pe.Id, out kt) && kt.Peatykid.Count > 0)
                {
                    int done; S.Kool.TryGetValue(pe.Id, out done); string kp; S.KoolPaev.TryGetValue(pe.Id, out kp);
                    if (done < kt.Peatykid.Count && kp != S.Tana)
                    {
                        int n = done == 0 ? 2 : 1;
                        for (int i = done; i < Math.Min(kt.Peatykid.Count, done + n); i++) s.KoolPeatykid.Add(i);
                        s.Kool = kt; s.Koos = true;
                    }
                }
                s.Kuju = !NoLava && !s.Koos && pe.LavaLubatud && (pe.K == Plokk.Soojendus || pe.K == Plokk.Lopp) && S.Ok(pe.Id) ? Kujundus.C : Kujundus.B;
                if (pe.Kergem) s.Lause = C.Lause("tuEasy");
                if (lastK != pe.K && silt.Add(pe.K)) { var B = BAN[pe.K]; s.PlokiEmoji = B[0]; s.PlokiNimi = B[1]; s.PlokiLause = pe.Kergem ? C.Lause("tuEasy") : C.Lause(B[2]); }
                lastK = pe.K; tries = 0; Naidatud++;
                if (s.Kuju == Kujundus.C) CArv++; else BArv++;
                if (s.Koos) KoosArv++;
                return cur = s;
            }
            return cur = new Samm { Lopp = true, Nr = Naidatud, Kokku = Kokku };
        }

        /// Klotsu kooli peatükid tehtud (leht kutsub pärast kooli osa)
        public void KoolTehtud(Samm s)
        {
            if (s.Kool == null || s.KoolPeatykid.Count == 0) return;
            S.Kool[s.Kool.Oskus] = s.KoolPeatykid.Max() + 1; S.KoolPaev[s.Kool.Oskus] = S.Tana;
        }

        /// lapse valik; vale vastuse korral seletus (O-208: alati B), õige korral edasi
        public Vastus Vasta(string v)
        {
            var s = cur; if (s == null || s.Y == null) return null;
            tries++;
            bool ok = s.Y.OnOige(v), first = ok && tries == 1;
            var r = new Vastus { Oige = ok, Esimene = first, Kuju = s.Kuju };
            if (!ok)
            {
                string w; r.Seletus = s.Y.Miks.TryGetValue(v, out w) ? w : null;
                // seletus ja teine katse B-lehel
                if (s.Kuju == Kujundus.C) { s.Kuju = Kujundus.B; CArv--; BArv++; }
                r.Kuju = Kujundus.B;
                // 2. viga samas ülesandes: Klotsu näitab õiget (vaatame koos), lapse jaoks pole kaotust
                r.Naita = tries >= 2 || s.Y.Valikud.Count <= 2;
                return r;
            }
            Oigeid++; if (!first) Vigu++;
            if (!s.Koos) { S.Vastus(s.Pesa.Id, first); puudutatud.Add(s.Pesa.Id); }
            if (!s.Koos)
            {
                if (first) Miss = 0;
                else { Miss++; if (Miss == 2) { Kergemaks(); NoLava = true; } }
            }
            return r;
        }

        /// kaks viga järjest: järgmine ülesanne kergemast sammust ja koos Klotsuga (tnEasier)
        void Kergemaks()
        {
            if (p >= Kava.Count) return;
            var nx = Kava[p]; if (nx.Id == null) return;
            Oskus o; string e = nx.Id;
            if (C.OskusId.TryGetValue(nx.Id, out o)) { var pre = o.Eeldus.FirstOrDefault(x => S.Ok(x) && Sobib(x)); if (pre != null) e = pre; }
            Kava[p] = new Pesa { K = nx.K, Id = e, Koos = true, Kergem = true, LavaLubatud = false };
        }

        /// tunni lõpp: oskuste seis (kindel/kordamine/püsiv) ja päeva märge
        public List<string> Lopeta()
        {
            if (Lopetatud) return Voidetud;
            Lopetatud = true; Voidetud = S.Settle(puudutatud);
            if (S.TunniPaev != S.Tana) { S.TunniPaev = S.Tana; S.TunnePaeval = 0; }
            S.TunnePaeval++;
            return Voidetud;
        }
    }
}
