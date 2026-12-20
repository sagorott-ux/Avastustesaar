// Linna ilu (O-304, Oti 7. soov): lillepeenrad parkides ja murul, lillekorvid vanalinna laternatel, tuvid raekoja platsil ja pagarikoja ees
// (lendavad Klotsu eest ära ja maanduvad tagasi), kajakad linnuse kohal, liblikad rohelistes kohtades. Kõik arvestab aastaajaga (Hooaeg(): päris kuupäev,
// robotis -kkuu N): kevadel tulbid, suvel kirjud lilled, sügisel soojad toonid, talvel lilli ega liblikaid pole (korvides kuuseoksad).
// Peenrad ja korvid on 128 m ruutude kaupa ühes võrgus (vähe joonistuskutseid), kaugemad kui 170 m peidetakse.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Klotsi
{
    public partial class KuresLugu
    {
        /// 0 talv, 1 kevad, 2 suvi, 3 sügis
        public static int Hooaeg(int kuu) { return kuu == 12 || kuu <= 2 ? 0 : kuu <= 5 ? 1 : kuu <= 8 ? 2 : 3; }
        public static int KuuArg() { var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-kkuu") { int k; if (int.TryParse(a[i + 1], out k)) return k; } return 0; }
        int Kuu() { int k = KuuArg(); if (Capture.Seq() == "kuresilu") k = 7; if (Capture.Seq() == "kuresilutalv") k = 1; return k > 0 ? k : System.DateTime.Today.AddDays(paevNihe).Month; }
        public bool IluRobot;
        /// robot: tuvid (ja nende lend), peenar liblikatega, laternakorv, kajakad linnuse kohal, pagarikoja tuvid
        IEnumerator IluRobotKaik()
        {
            yield return new WaitForSeconds(7); /* autoriõiguse rida kaob */ var t0 = tuvid.Count > 0 ? tuvid[0].Kodu : tahvelP; var kp = K.transform.position; var dv = U.Flat(t0 - kp).normalized; if (dv.sqrMagnitude < .1f) dv = Vector3.forward;
            yield return Mine(t0 - dv * 7, 1.5f, null, null); kp = K.transform.position; Vaade(kp - dv * 1.5f + Vector3.up * 2.2f, t0 + Vector3.up * .3f, 46); yield return new WaitForSeconds(1); yield return Pilt("ilu_tuvid");
            Tagasi(); yield return Mine(t0, .6f, null, null); kp = K.transform.position; Vaade(kp - dv * 6 + Vector3.up * 3, kp + Vector3.up * 3, 55); yield return new WaitForSeconds(.8f); yield return Pilt("ilu_tuvid_lend"); yield return new WaitForSeconds(.5f); Tagasi();
            if (peenrad.Count > 0)
            {
                var pe = peenrad.OrderBy(q => (q - kp).sqrMagnitude).First(); yield return Mine(pe, 2.5f, null, null); kp = K.transform.position; var d2 = U.Flat(pe - kp).normalized; Vaade(kp - d2 * 1.2f + Vector3.up * 1.6f, pe + Vector3.up * .3f, 50); yield return new WaitForSeconds(1.2f); yield return Pilt("ilu_peenar");
                Vaade(kp + Vector3.Cross(Vector3.up, d2) * 3 + Vector3.up * 1.4f, kp + Vector3.up * 1, 60); yield return new WaitForSeconds(.8f); yield return Pilt("ilu_liblikad"); Tagasi();
            }
            Kures.Det la = null; float bd = 1e9f; foreach (var d in S.Detailid) if (d.line == null && (d.k == 0 && d.a < .5f || d.k == 8)) { float q = (new Vector2(kp.x, kp.z) - d.p).sqrMagnitude; if (q < bd) { bd = q; la = d; } }
            if (la != null) { var lp = On(new Vector3(la.p.x, 0, la.p.y)); yield return Mine(lp, 3f, null, null); kp = K.transform.position; var d3 = U.Flat(lp - kp).normalized; Vaade(kp - d3 * .5f + Vector3.up * 2.2f, lp + Vector3.up * 3, 45); yield return new WaitForSeconds(.8f); yield return Pilt("ilu_korv"); Tagasi(); }
            if (kajakad.Count > 0) { var c = kajakad[0].C; Vaade(c + new Vector3(0, 8, -90), c + Vector3.up * 24, 60); yield return new WaitForSeconds(1.5f); yield return Pilt("ilu_kajakad"); Tagasi(); }
            if (tuvid.Count > 9) { var t9 = tuvid[9].Kodu; Vaade(t9 + MUHV_N * 4 + Vector3.up * 2.2f, t9 + Vector3.up * .2f, 50); yield return new WaitForSeconds(1); yield return Pilt("ilu_pagar_tuvid"); Tagasi(); }
            if (peenrad.Count == 0 && iluHooaeg > 0) Vigu.Add("lillepeenraid pole"); if (tuvid.Count == 0) Vigu.Add("tuvisid pole"); Debug.Log("[K] ilu robot: hooaeg " + iluHooaeg);
        }

        class Tuvi { public Transform T, TV, TP; public Vector3 P, Siht, Kodu; public float Ooteg, Lend, Nokk; public int Olek; } // olek 0 maas, 1 lendab ära, 2 tuleb tagasi
        class Lind { public Transform T, TV, TP; public Vector3 C; public float R, H, A, Kiirus; }
        class Liblikas { public Transform T, TV, TP; public Vector3 P, V; public float F; }
        readonly List<GameObject> iluTykid = new List<GameObject>(); readonly List<Tuvi> tuvid = new List<Tuvi>(); readonly List<Lind> kajakad = new List<Lind>(); readonly List<Liblikas> liblikad = new List<Liblikas>();
        readonly List<Vector3> peenrad = new List<Vector3>(); GameObject tuviJuur; int iluHooaeg = -1; float iluT;

        static readonly KC[][] LILLED = { new KC[0], new[] { KC.KlotsPun, KC.LillKollane, KC.Vaht, KC.LehtRoosa }, new[] { KC.Lill, KC.LillKollane, KC.LehtRoosa, KC.KlotsSin, KC.Vaht, KC.KlotsPun }, new[] { KC.KlotsPun, KC.LillKollane, KC.KlotsKol, KC.LehtRoosa } };

        void IluAlgus()
        {
            if (Env.Hide("ilu")) return; iluHooaeg = Hooaeg(Kuu()); var c0 = new Vector2(tahvelP.x, tahvelP.z); var tyk = new Dictionary<Vector2Int, KB>();
            System.Func<Vector3, KB> kb = p => { var key = new Vector2Int(Mathf.FloorToInt(p.x / 128), Mathf.FloorToInt(p.z / 128)); KB b; if (!tyk.TryGetValue(key, out b)) { b = new KB { Solid = false }; tyk[key] = b; } return b; };
            // lillepeenrad: muru ja park kuni 420 m keskusest, tee lähedal, mitte maja ega vee peal
            if (iluHooaeg > 0)
                for (float z = c0.y - 420; z < c0.y + 420; z += 6.5f) for (float x = c0.x - 420; x < c0.x + 420; x += 6.5f)
                    {
                        int ix = Mathf.RoundToInt(x * 3), iz = Mathf.RoundToInt(z * 3); if (U.Hash(ix, iz, 301) > .11f || peenrad.Count >= 260) continue; float jx = x + (U.Hash(ix, iz, 302) - .5f) * 4, jz = z + (U.Hash(ix, iz, 303) - .5f) * 4;
                        if ((new Vector2(jx, jz) - c0).sqrMagnitude > 420 * 420) continue; int cl = S.Cls(jx, jz); if (cl != Kures.PARK && cl != Kures.MURU) continue;
                        var p = new Vector3(jx, 0, jz); if (!S.Walk(p) || S.HouseAt(jx, jz, 2.5f) != null || S.OnVesi(p) || !S.Walk(p + Vector3.right * 1.5f) || !S.Walk(p - Vector3.right * 1.5f)) continue; p = On(p); peenrad.Add(p); Peenar(kb(p), p, (int)(ix * 7 + iz));
                    }
            // elanike juures ja tahvli kõrval peenar (sinna laps ikka läheb), keskväljaku valgetes kastides suvel lilled
            if (iluHooaeg > 0)
            {
                var kohad = new List<Vector3> { tahvelP }; foreach (var kv in hahmud) if (kv.Key != "lohe" && kv.Value.gameObject.activeSelf) kohad.Add(kv.Value.Pos);
                foreach (var h in kohad) for (int s = 0; s < 2; s++)
                    {
                        int sd = Mathf.RoundToInt(h.x * 5 + h.z * 3) + s; float a = U.Hash(sd, s, 305) * 6.28f; var q2 = S.Vaba(new Vector2(h.x + Mathf.Cos(a) * 4.5f, h.z + Mathf.Sin(a) * 4.5f), 1.6f); var p = new Vector3(q2.x, 0, q2.z);
                        if (S.HouseAt(p.x, p.z, 1.2f) != null || S.OnVesi(p) || peenrad.Any(x => (x - p).sqrMagnitude < 9)) continue; p = On(p); peenrad.Add(p); Peenar(kb(p), p, sd);
                    }
                if (iluHooaeg < 3) foreach (var d in S.Detailid) if (d.k == 9 && d.line == null) { var c = On(new Vector3(d.p.x, 0, d.p.y)) + Vector3.up * .86f; var b = kb(c); var r = new System.Random((int)(d.p.x * 31)); var L = LILLED[iluHooaeg]; for (int i = 0; i < 9; i++) { float t = i * .7f; b.Ball(c + new Vector3(Mathf.Cos(t) * .28f * (i % 3) / 2f, .38f + (i % 2) * .08f, Mathf.Sin(t) * .28f * (i % 3) / 2f), new Vector3(.12f, .08f, .12f), 5, L[r.Next(L.Length)]); } }
            }
            // lillekorvid (talvel kuuseoksad) vanalinna mustadel laternatel ja platsi kaarlampidel
            foreach (var d in S.Detailid)
            {
                if (d.line != null || !(d.k == 0 && d.a < .5f || d.k == 8) || (d.p - c0).sqrMagnitude > 420 * 420) continue; var p = On(new Vector3(d.p.x, 0, d.p.y)); Korv(kb(p), p, d.k == 8 ? 3.0f : 2.9f, (int)(d.p.x * 13 + d.p.y * 7));
            }
            foreach (var kv in tyk) { var g = kv.Value.Go("ilu_" + kv.Key.x + "_" + kv.Key.y, transform); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; iluTykid.Add(g); }
            tuviJuur = new GameObject("tuvid"); tuviJuur.transform.SetParent(transform, false);
            TuviParv(S.Vaba(new Vector2(-24, -6), 1.2f), 9); TuviParv(S.Vaba(new Vector2(pagarP.x + MUHV_N.x * 4.5f, pagarP.z + MUHV_N.z * 4.5f), 1f), 5);
            var lc = S.LinnuseVarav(-30); for (int i = 0; i < 3; i++) kajakad.Add(TeeKajakas(new Vector3(lc.x, 0, lc.y), 26 + i * 9, 13 + i * 3, i * 2.1f, .16f + i * .02f)); for (int i = 0; i < 2; i++) kajakad.Add(TeeKajakas(new Vector3(-24, 0, -6), 30 + i * 8, 18 + i * 3, i * 3f, -.13f)); /* linnuse ja raekoja platsi kohal */
            if (iluHooaeg == 1 || iluHooaeg == 2) for (int i = 0; i < 7; i++) liblikad.Add(TeeLiblikas(LILLED[2][i % LILLED[2].Length]));
            Debug.Log("[K] ilu: hooaeg " + iluHooaeg + ", peenraid " + peenrad.Count + ", tükke " + tyk.Count + ", tuvisid " + tuvid.Count);
        }

        void Peenar(KB b, Vector3 c, int seed)
        {
            var r = new System.Random(seed); float a = (float)r.NextDouble() * 6.28f; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var w = Vector3.Cross(Vector3.up, u); var L = LILLED[iluHooaeg];
            b.Ball(c + Vector3.up * .02f, new Vector3(1.5f, .12f, 1f), 8, KC.PuitTume); b.Ball(c + Vector3.up * .14f, new Vector3(1.3f, .17f, .82f), 7, KC.Leht);
            int n = 15 + r.Next(6); var k1 = L[r.Next(L.Length)]; var k2 = L[r.Next(L.Length)];
            for (int i = 0; i < n; i++)
            {
                float t = (float)r.NextDouble() * 6.28f, m = (float)System.Math.Sqrt(r.NextDouble()); var q = c + u * Mathf.Cos(t) * 1.2f * m + w * Mathf.Sin(t) * .72f * m + Vector3.up * (.36f + (float)r.NextDouble() * .14f);
                var kk = i % 3 == 2 ? k2 : k1; if (iluHooaeg == 1) { b.Ball(q, new Vector3(.1f, .15f, .1f), 5, kk); b.Ball(q - Vector3.up * .18f, new Vector3(.03f, .12f, .03f), 4, KC.LehtKevad); } /* tulp */ else b.Ball(q, new Vector3(.16f, .1f, .16f), 5, kk);
            }
        }
        void Korv(KB b, Vector3 c, float h, int seed)
        {
            var r = new System.Random(seed); var y = c + Vector3.up * h; b.Cyl(y - Vector3.up * .05f, .24f, .22f, 7, KC.PuitTume, KC.PuitTume); b.Cyl(y - Vector3.up * .42f, .012f, .4f, 3, KC.Must, KC.Must);
            if (iluHooaeg == 0)
            {   // O-331: kuuseoksad eri suunas, lumemüts ja punased marjad (üks roheline kuul nägi postil välja nagu kast)
                for (int i = 0; i < 4; i++) { var s = i < 2 ? Vector3.right : Vector3.forward; if (i % 2 == 1) s = -s; var q = y + s * .24f + Vector3.up * (.09f + .03f * (i % 2)); b.Ball(q, new Vector3(.05f + Mathf.Abs(s.x) * .23f, .045f, .05f + Mathf.Abs(s.z) * .23f), 4, KC.LehtTume); }
                b.Ball(y + Vector3.up * .2f, new Vector3(.08f, .2f, .08f), 5, KC.LehtTume); b.Ball(y + Vector3.up * .15f, new Vector3(.19f, .07f, .19f), 6, KC.Vaht);
                for (int i = 0; i < 3; i++) { float t = i * 2.1f + seed; b.Ball(y + new Vector3(Mathf.Cos(t) * .17f, .2f, Mathf.Sin(t) * .17f), new Vector3(.045f, .045f, .045f), 4, KC.KlotsPun); }
                return;
            }
            var L = LILLED[iluHooaeg]; b.Ball(y + Vector3.up * .2f, new Vector3(.3f, .16f, .3f), 6, KC.Leht);
            for (int i = 0; i < 8; i++) { float t = i * .785f; var q = y + new Vector3(Mathf.Cos(t) * .27f, .16f + (i % 2) * .1f - (i % 3 == 0 ? .25f : 0), Mathf.Sin(t) * .27f); b.Ball(q, new Vector3(.09f, .07f, .09f), 4, L[(i + r.Next(2)) % L.Length]); }
        }

        // ---------- tuvid ----------
        void TuviParv(Vector3 c, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, r = .8f + (i % 3) * .9f; var p = On(c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); if (!S.Walk(p)) p = c;
                var g = Part("tuvi" + tuvid.Count, p, i * 47, b => { b.Ball(new Vector3(0, .18f, 0), new Vector3(.11f, .1f, .16f), 7, KC.Kalju); b.Ball(new Vector3(0, .3f, .12f), new Vector3(.065f, .065f, .07f), 6, KC.Kalju); b.Ball(new Vector3(0, .26f, .1f), new Vector3(.07f, .05f, .05f), 5, KC.LimusSin); b.Ball(new Vector3(0, .29f, .19f), new Vector3(.018f, .015f, .035f), 4, KC.Must); b.Ball(new Vector3(0, .17f, -.19f), new Vector3(.06f, .02f, .09f), 5, KC.Kalju); foreach (var x in new[] { -.04f, .04f }) b.Ball(new Vector3(x, .05f, .02f), new Vector3(.012f, .05f, .012f), 3, KC.KlotsPun); });
                g.transform.SetParent(tuviJuur.transform, true); g.transform.localScale = Vector3.one * 1.4f; var t = new Tuvi { T = g.transform, P = p, Kodu = p, Siht = p, Ooteg = Random.value * 3 };
                t.TV = Tiib("tuvi_tv", g.transform, new Vector3(-.09f, .2f, 0), -1, new Vector3(.16f, .015f, .09f), KC.Kalju); t.TP = Tiib("tuvi_tp", g.transform, new Vector3(.09f, .2f, 0), 1, new Vector3(.16f, .015f, .09f), KC.Kalju); t.TV.gameObject.SetActive(false); t.TP.gameObject.SetActive(false); tuvid.Add(t);
            }
        }
        /// tiib: eraldi tükk, pöördub ümber keha telje (z); kuju x-suunas välja
        Transform Tiib(string nm, Transform keha, Vector3 kinn, float sg, Vector3 r, KC v)
        {
            var g = Part(nm, keha.position, 0, b => b.Ball(new Vector3(sg * r.x * .9f, 0, 0), r, 6, v)); g.transform.SetParent(keha, false); g.transform.localPosition = kinn; g.transform.localRotation = Quaternion.identity; return g.transform;
        }
        void TuviKaader(Vector3 kp, float dt)
        {
            bool lahedal = tuvid.Count > 0 && tuvid.Any(t => (t.Kodu - kp).sqrMagnitude < 90 * 90) && (Env.I == null || Env.I.NightK < .6f); /* O-306: öösel tuvid magavad */ if (tuviJuur.activeSelf != lahedal) tuviJuur.SetActive(lahedal); if (!lahedal) return; float tt = Time.time;
            foreach (var t in tuvid)
            {
                if (t.Olek == 0)
                {
                    var d = U.Flat(t.P - kp); if (d.magnitude < 3.2f && K.enabled) { t.Olek = 1; t.Lend = 0; var ara = d.sqrMagnitude > .01f ? d.normalized : Vector3.forward; t.Siht = t.P + ara * 9 + Vector3.Cross(Vector3.up, ara) * (Random.value - .5f) * 8 + Vector3.up * 7; t.TV.gameObject.SetActive(true); t.TP.gameObject.SetActive(true); if (Sfx.I != null) Sfx.I.Play("tip", .25f, 1.6f); continue; }
                    t.Ooteg -= dt; if (t.Ooteg < 0) { t.Ooteg = 1.5f + Random.value * 3; var q = On(t.Kodu + new Vector3(Random.value - .5f, 0, Random.value - .5f) * 4); if (S.Walk(q)) { t.Siht = q; } }
                    var v = U.Flat(t.Siht - t.P); if (v.magnitude > .05f && t.Siht.y < t.P.y + 2) { t.P += v.normalized * Mathf.Min(v.magnitude, .5f * dt); t.T.rotation = Quaternion.Slerp(t.T.rotation, Quaternion.LookRotation(v), dt * 6); t.P.y = H(t.P); }
                    t.T.position = t.P + Vector3.up * Mathf.Abs(Mathf.Sin(tt * 9 + t.Kodu.x)) * (v.magnitude > .05f ? .02f : 0); t.Nokk = Mathf.Max(0, Mathf.Sin(tt * 2.3f + t.Kodu.z * 3));
                    t.T.rotation = Quaternion.Euler(t.Nokk > .9f ? 25 : 0, t.T.eulerAngles.y, 0); // nokib
                }
                else
                {
                    t.Lend += dt; float flap = Mathf.Sin(tt * 26) * 55; t.TV.localRotation = Quaternion.Euler(0, 0, -flap); t.TP.localRotation = Quaternion.Euler(0, 0, flap);
                    if (t.Olek == 1) { t.P = Vector3.MoveTowards(t.P, t.Siht, 6 * dt); if (t.Lend > 5 && (U.Flat(t.Kodu - kp).magnitude > 6 || t.Lend > 14)) { t.Olek = 2; t.Siht = On(t.Kodu + new Vector3(Random.value - .5f, 0, Random.value - .5f) * 3); if (!S.Walk(t.Siht)) t.Siht = t.Kodu; } }
                    else { t.P = Vector3.MoveTowards(t.P, t.Siht, 5 * dt); if ((t.P - t.Siht).sqrMagnitude < .01f) { t.Olek = 0; t.TV.gameObject.SetActive(false); t.TP.gameObject.SetActive(false); t.Ooteg = 1; t.T.localRotation = Quaternion.Euler(0, t.T.eulerAngles.y, 0); } }
                    var v = t.Siht - t.P; if (U.Flat(v).sqrMagnitude > .01f) t.T.rotation = Quaternion.LookRotation(U.Flat(v)); t.T.position = t.P;
                }
            }
        }

        // ---------- kajakad ja liblikad ----------
        Lind TeeKajakas(Vector3 c, float R, float h, float a0, float kiirus)
        {
            var g = Part("kajakas", c, 0, b => { b.Ball(new Vector3(0, 0, 0), new Vector3(.14f, .13f, .34f), 7, KC.Vaht); b.Ball(new Vector3(0, .06f, .3f), new Vector3(.09f, .09f, .1f), 6, KC.Vaht); b.Ball(new Vector3(0, .04f, .42f), new Vector3(.025f, .025f, .07f), 4, KC.LillKollane); b.Ball(new Vector3(0, .02f, -.36f), new Vector3(.08f, .02f, .12f), 4, KC.Kalju); });
            g.transform.SetParent(transform, true); var l = new Lind { T = g.transform, C = c, R = R, H = h, A = a0, Kiirus = kiirus };
            l.TV = Tiib("kajakas_tv", g.transform, new Vector3(-.1f, .03f, 0), -1, new Vector3(.62f, .02f, .16f), KC.Vaht); l.TP = Tiib("kajakas_tp", g.transform, new Vector3(.1f, .03f, 0), 1, new Vector3(.62f, .02f, .16f), KC.Vaht);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return l;
        }
        Liblikas TeeLiblikas(KC v)
        {
            var g = Part("liblikas", Vector3.zero, 0, b => b.Ball(Vector3.zero, new Vector3(.015f, .015f, .06f), 4, KC.Must)); g.transform.SetParent(transform, true); var l = new Liblikas { T = g.transform, F = Random.value * 10 };
            l.TV = Tiib("liblikas_tv", g.transform, Vector3.zero, -1, new Vector3(.13f, .006f, .11f), v); l.TP = Tiib("liblikas_tp", g.transform, Vector3.zero, 1, new Vector3(.13f, .006f, .11f), v);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.SetActive(false); return l;
        }
        void LindKaader(float dt)
        {
            float tt = Time.time;
            foreach (var l in kajakad)
            {
                l.A += l.Kiirus * dt; var p = l.C + new Vector3(Mathf.Cos(l.A) * l.R, l.H + Mathf.Sin(tt * .4f + l.R) * 3, Mathf.Sin(l.A) * l.R); var v = new Vector3(-Mathf.Sin(l.A), 0, Mathf.Cos(l.A)) * Mathf.Sign(l.Kiirus);
                l.T.position = p; l.T.rotation = Quaternion.LookRotation(v) * Quaternion.Euler(0, 0, 14); float lp = Mathf.Sin(tt * .5f + l.R) > .3f ? Mathf.Sin(tt * 7 + l.R) * 28 : 6; l.TV.localRotation = Quaternion.Euler(0, 0, -lp); l.TP.localRotation = Quaternion.Euler(0, 0, lp); // vahel liugleb
            }
        }
        void LiblikaKaader(Vector3 kp, float dt)
        {
            if (liblikad.Count == 0) return; float tt = Time.time; int cl = S.Cls(kp.x, kp.z); bool roheline = (cl == Kures.PARK || cl == Kures.MURU || cl == Kures.AED || cl == Kures.NIIT || peenrad.Any(q => (q - kp).sqrMagnitude < 15 * 15)) && (Env.I == null || Env.I.NightK < .4f) && K.Mastaap > .9f;
            foreach (var l in liblikad)
            {
                if (!roheline) { if (l.T.gameObject.activeSelf && (l.P - kp).sqrMagnitude > 18 * 18) l.T.gameObject.SetActive(false); }
                if (!l.T.gameObject.activeSelf) { if (!roheline) continue; float a = Random.value * 6.28f, r = 3 + Random.value * 7; l.P = kp + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); l.P.y = H(l.P) + 1; l.V = Random.onUnitSphere; l.T.gameObject.SetActive(true); }
                float n1 = Mathf.PerlinNoise(l.F * 7.3f, tt * .35f) - .5f, n2 = Mathf.PerlinNoise(tt * .35f, l.F * 3.1f) - .5f; var v = l.V + new Vector3(n1, 0, n2) * 3 * dt * 10; v.y = 0; if (v.sqrMagnitude < .01f) v = Vector3.forward; v.Normalize();
                if ((l.P - kp).sqrMagnitude > 14 * 14) v = U.Flat(kp - l.P).normalized; l.V = v; l.P += v * 1.2f * dt; l.P.y = Mathf.Lerp(l.P.y, H(l.P) + 1.1f + Mathf.Sin(tt * 1.7f + l.F) * .5f, dt * 3);
                l.T.position = l.P; l.T.rotation = Quaternion.LookRotation(v); float f = 10 + Mathf.Abs(Mathf.Sin(tt * 11 + l.F)) * 70; l.TV.localRotation = Quaternion.Euler(0, 0, -f); l.TP.localRotation = Quaternion.Euler(0, 0, f);
            }
        }

        void IluKaader(Vector3 kp)
        {
            if (iluHooaeg < 0) return; float dt = Mathf.Min(Time.deltaTime, .05f); TuviKaader(kp, dt); LindKaader(dt); LiblikaKaader(kp, dt);
            if (Time.time > iluT) { iluT = Time.time + .5f; foreach (var g in iluTykid) { var b = g.GetComponent<Renderer>(); bool on = b == null || b.bounds.SqrDistance(kp) < 170 * 170; if (g.activeSelf != on) g.SetActive(on); } }
        }
    }
}
