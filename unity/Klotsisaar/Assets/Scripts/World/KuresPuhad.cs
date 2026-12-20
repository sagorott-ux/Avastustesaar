// Tähtpäevad (O-308, Oti 11. soov): kuupäeva järgi linnas kaunistused ja tähtpäeva hommikul lehes tähtpäeva lugu (samm-mootor KuresSeiklusSkript).
// Jõulud 1.12–6.1: raekoja platsil jõulukuusk (lugu 1: ehime kuuse → ehted ja tuled), jõuluturg tuledega; lugu 2 piparkoogimees, lugu 3 jõuluvana kingid.
// Aastavahetus 31.12–1.1: öösel ilutulestik. Lipupäevad 23.–24.2, 23.6, 20.8: sinimustvalged lipud platsil. Jaanid: lõke linnuse juures (pärast lugu).
// Vastlad ja lihavõtted lihavõttepühade järgi (Gaussi/anonüümne Gregoriuse algoritm). Laused: Resources/Kures/lugu_puhad.json (seikl/puhad.py), hääled Voice/index_puhad.
// Iga tähtpäeva lugu on aastas üks kord (peatükk päevas); suurseiklus samal päeval ei alga. Robot: -seq kurespuhad.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        class Puha { public string Id, Nimi, Kleebis, Alg, Lopp; public List<object> Pt = new List<object>(); }
        readonly List<Puha> puhad = new List<Puha>(); object puhadJson; public bool PuhadRobot; System.DateTime? puhaKuup;
        GameObject puhadGo; Vector3 kuuskP; readonly List<Material> puhaTuled = new List<Material>(); bool ilutulestik, jaaniTuli, jaaniLoodud; ParticleSystem ilutuli; float ilutuliT, puhaT;

        List<Puha> Puhad()
        {
            if (puhad.Count > 0 || puhadJson != null) return puhad; var ta = Resources.Load<TextAsset>("Kures/lugu_puhad"); if (ta == null) return puhad; puhadJson = OJson.Parse(ta.text);
            foreach (var s in OJson.L(puhadJson, "puhad")) { var a = new Puha { Id = OJson.S(s, "id"), Nimi = OJson.S(s, "nimi"), Kleebis = OJson.S(s, "kleebis"), Alg = OJson.S(s, "alg"), Lopp = OJson.S(s, "lopp") }; a.Pt.AddRange(OJson.L(s, "peatykid") ?? new List<object>()); puhad.Add(a); }
            return puhad;
        }
        /// lihavõttepüha (anonüümne Gregoriuse algoritm)
        public static System.DateTime Lihav(int y)
        {
            int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
            return new System.DateTime(y, (h + l - 7 * m + 114) / 31, (h + l - 7 * m + 114) % 31 + 1);
        }
        static System.DateTime PuhaKp(string s, int y) { if (s.StartsWith("L")) return Lihav(y).AddDays(int.Parse(s.Substring(1))); var q = s.Split('-'); return new System.DateTime(y, int.Parse(q[0]), int.Parse(q[1])); }
        System.DateTime PuhaPaev() { return puhaKuup ?? System.DateTime.Today.AddDays(paevNihe); }
        /// tänane tähtpäev (võti = id_aasta, aasta = algusaasta, nt jõulud 2026 kestavad jaanuarini)
        Puha PuhaNyyd(out string voti)
        {
            voti = null; var d = PuhaPaev().Date;
            foreach (var p in Puhad()) for (int y = d.Year - 1; y <= d.Year; y++)
                {
                    var a = PuhaKp(p.Alg, y); var l = PuhaKp(p.Lopp, y); if (l < a) l = PuhaKp(p.Lopp, y + 1);
                    if (d >= a && d <= l) { voti = p.Id + "_" + y; return p; }
                }
            return null;
        }
        bool PuhaTana()
        {
            if ((!PaevOn && !PuhadRobot) || G("ohtu") == 0 || Done) return false; string k; var p = PuhaNyyd(out k); if (p == null || PS("puha_paev") == Tana()) return false;
            return G("puha_" + k) < p.Pt.Count;
        }
        SPt PuhaPt()
        {
            string k; var p = PuhaNyyd(out k); if (p == null) return null; var u = OJson.O(p.Pt[Mathf.Clamp(G("puha_" + k), 0, p.Pt.Count - 1)], "uudis");
            return new SPt { E = OJson.S(u, "e"), Pealkiri = OJson.S(u, "pealkiri"), Lause = OJson.S(u, "lause"), R = new List<string>() };
        }

        IEnumerator PuhaPeatykk()
        {
            string k; var p = PuhaNyyd(out k); if (p == null) yield break; int pt = Mathf.Clamp(G("puha_" + k), 0, p.Pt.Count - 1); float t0 = Time.time; kokku = oige = pausid = 0; palveKaib = true; retkUl = 0; hud.Hint("");
            retkJuur = new GameObject("puha_" + p.Id); retkJuur.transform.SetParent(transform, false); bool sab = loheSabas; SkPt("", 0); // laeb seikluste olendid
            var a = new SeiklA { Id = "puha_" + p.Id, Nimi = p.Nimi, Kleebis = p.Kleebis }; yield return SeiklSkript(a, pt, p.Pt[pt]);
            Destroy(retkJuur); retkJuur = null; loheSabas = sab; palveKaib = false; K.enabled = true; Tagasi(); Fookus.Lopp("puha_" + p.Id + pt, retkUl, kokku, oige, pausid, Time.time - t0, 2, 5);
            PSet("puha_paev", Tana()); P("puha_" + k, pt + 1); Mark("puha_" + p.Id + "_" + pt); Debug.Log("[K] tähtpäev " + p.Id + " peatükk " + (pt + 1) + "/" + p.Pt.Count + " läbi, " + (Time.time - t0).ToString("0") + " s");
            if (pt + 1 >= p.Pt.Count) yield return SeiklKleebis(a);
            SeisuRiba(); if (!Auto) yield return Mine(tahvelP, 3f, "TULE TAHVLI JUURDE", "Vajuta palvele. Siis kuuled, mida vaja on.");
        }

        /// loo samm "pane": tähtpäeva kaunistus sisse (kuusk ehitud, jaanituli põleb) sel tähtpäeval
        void PuhaPane(string k)
        {
            string v; PuhaNyyd(out v); PSet("lipp_" + k, v ?? "x"); Sfx.I.Play("chime", .8f, 1.15f);
            if (k == "kuusk" && puhadGo != null && puhadGo.transform.Find("joulukuusk") != null)
            {   // 05.12: ainult kuusk uuesti (kogu turg koos müüjatega andis 0,5 s jõnksu)
                foreach (Transform t in puhadGo.transform) if (t.name == "joulukuusk" || t.name == "taht" || t.name == "ehted" || t.name == "kuusetuled") Destroy(t.gameObject);
                JouluKuusk(KuuskKoht(), PuhaLipp("kuusk")); return;
            }
            PuhadUuenda();
        }
        bool PuhaLipp(string k) { string v; PuhaNyyd(out v); return v != null && PS("lipp_" + k) == v; }
        /* 05.12 Ott: kuusk on igal aastal Keskväljakul tiigi ja Tallinna tänava vahel (ERR foto 2024), 14–16 m */
        static readonly Vector2 KUUSK_XZ = new Vector2(-25.5f, 1.5f); // O-320 (Ott 12.12 Saarte Hääle veebikaamera): kuusk Lossi tn kurvi ääres väljaku idaservas, vaekojast ~40 m lõunas (enne −23,5; 13 – 12 m liiga põhjas)
        Vector3 KuuskKoht() { if (kuuskP == Vector3.zero) kuuskP = On(S.Vaba(KUUSK_XZ, 3f, true)); return kuuskP; }

        void PuhadUuenda()
        {
            S.TakistusedMaha(); if (puhadGo != null) Destroy(puhadGo); puhadGo = new GameObject("puhad"); puhadGo.transform.SetParent(transform, false); puhaTuled.Clear();
            var d = PuhaPaev().Date; string k; var p = PuhaNyyd(out k);
            if (p != null && p.Id == "joulud") { var kk = KuuskKoht(); JouluKuusk(kk, PuhaLipp("kuusk")); S.Takistus(kk.x, kk.z, 2.6f); JouluTurg(); } // 05.12: kuuse ja lettide sisse ei kõnni
            if ((d.Month == 2 && (d.Day == 23 || d.Day == 24)) || (d.Month == 6 && d.Day == 23) || (d.Month == 8 && d.Day == 20)) Lipud();
            ilutulestik = (d.Month == 12 && d.Day == 31) || (d.Month == 1 && d.Day == 1);
            bool jt = p != null && p.Id == "jaanid" && PuhaLipp("jaanituli"); if (jt) Jaanituli(); if (jaaniTuli && !jt && Env.I != null) Env.I.FireOn = false; jaaniTuli = jt;
            Debug.Log("[K] tähtpäev " + (p != null ? k : "-") + " " + d.ToString("dd.MM") + (ilutulestik ? " ilutulestik" : ""));
        }

        Material PuhaTuli(Color c)
        {
            var m = new Material(Mats.Emit(Texture2D.whiteTexture, c, c * 2)) { name = "puha_tuli" }; m.SetColor("_BaseColor", c); puhaTuled.Add(m); return m;
        }
        static void Koonus(KB kb, Vector3 b, float r, float h, int seg, KC k)
        {
            var tipp = b + Vector3.up * h;
            for (int i = 0; i < seg; i++) { float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; var p0 = b + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r); var p1 = b + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r); kb.Tri(p1, p0, tipp, k); kb.Tri(b, p0, p1, k); }
        }
        void JouluKuusk(Vector3 p, bool ehitud)
        {
            if (ehitud && TripoKuusk(p)) return; // O-310: ehitud kuusk Tripo mudelist
            var kb = new KB { Solid = false }; kb.Cyl(p, .38f, 1.2f, 8, KC.Koor, KC.Koor); float y = .8f, yv = 0; var tasand = new List<Vector4>();
            for (int i = 0; i < 9; i++) { float r = 3.6f * (1 - i / 9.5f) + .3f, h = 2.8f - i * .12f; Koonus(kb, p + Vector3.up * y, r, h, 14, KC.LehtTume); if (hooaeg == 0) Koonus(kb, p + Vector3.up * (y + h * .55f), r * .42f, h * .45f + .02f, 14, KC.Vaht); tasand.Add(new Vector4(y, r, h, 0)); yv = y + h; y += h * .55f; } // 9 korrust, ~14 m (hõbekuusk)
            var tipp = p + Vector3.up * (yv + .55f); var g = kb.Go("joulukuusk", puhadGo.transform); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            var kt = new KB { Solid = false }; kt.Ball(tipp, new Vector3(.62f, .62f, .2f), 6, KC.Kuld); kt.Ball(tipp, new Vector3(.2f, .62f, .2f), 6, KC.Kuld); kt.Go("taht", puhadGo.transform).GetComponent<Renderer>().sharedMaterial = PuhaTuli(new Color(1, .82f, .3f));
            var rnd = new System.Random(7); var tuled = new KB { Solid = false }; var ehted = new[] { new KB { Solid = false }, new KB { Solid = false } };
            foreach (var t in tasand)
            {
                int n = (int)(t.y * 6);
                for (int i = 0; i < n; i++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2, f = .15f + (float)rnd.NextDouble() * .7f; float rr = t.y * (1 - f) + .05f; var q = p + Vector3.up * (t.x + t.z * f) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rr;
                    if (ehitud && i % 2 == 0) { var e = ehted[(i / 2) % 2]; e.Ball(q - Vector3.up * .15f, Vector3.one * .2f, 6, (i / 2) % 3 == 0 ? KC.KlotsPun : (i / 2) % 3 == 1 ? KC.Kuld : KC.KlotsSin); }
                    else if (ehitud) tuled.Ball(q, Vector3.one * .12f, 4, KC.Vaht);
                }
            }
            if (ehitud) { foreach (var e in ehted) e.Go("ehted", puhadGo.transform); tuled.Go("kuusetuled", puhadGo.transform).GetComponent<Renderer>().sharedMaterial = PuhaTuli(new Color(1, .86f, .5f)); }
        }
        void JouluTurg()
        {
            var c = KuuskKoht(); var tuled = new KB { Solid = false }; turuKohad.Clear(); var myyjad = new[] { "roosi", "marta", "elli", "ats" };
            for (int i = 0; i < 5; i++)
            {   // 05.12 Ott: letid turuplatsil — Keskväljaku edelaosas (seal on päris turu telgid), rida loodest kagusse, ees kuusk
                var q2 = TURG_A + (TURG_B - TURG_A) * (i / 4f); var sv = S.Vaba(q2, 1.8f, true); var b = On(sv); if ((b - c).sqrMagnitude < 6.5f * 6.5f) continue; var f = U.Flat(c - b).normalized; var s = Vector3.Cross(Vector3.up, f); turuKohad.Add(b);
                var kb = new KB { Solid = false }; float yaw = U.Yaw(f); kb.M = Matrix4x4.TRS(b, Quaternion.Euler(0, yaw, 0), Vector3.one * LETT_K); /* täiskasvanud müüjad ~3,2 m → lett 1,35× */
                kb.Box(new Vector3(-1.4f, 0, -.5f), new Vector3(1.4f, 1f, .5f), KC.Puit, KC.PuitTume, false);
                foreach (var x in new[] { -1.35f, 1.35f }) foreach (var z in new[] { -.45f, .45f }) kb.Box(new Vector3(x - .06f, 1f, z - .06f), new Vector3(x + .06f, 2.4f, z + .06f), KC.PuitTume, KC.PuitTume, false);
                for (int j = 0; j < 6; j++) kb.Box(new Vector3(-1.6f + j * .54f, 2.4f, -.75f), new Vector3(-1.6f + (j + 1) * .54f, 2.58f, .75f), j % 2 == 0 ? KC.KlotsPun : KC.Vaht, j % 2 == 0 ? KC.KlotsPun : KC.Vaht, false);
                for (int j = 0; j < 5; j++) kb.Ball(new Vector3(-1f + j * .5f, 1.1f, 0), new Vector3(.16f, .1f, .16f), 6, j % 2 == 0 ? KC.Kuld : KC.KlotsPun); // piparkoogid, õunad
                kb.Go("turulett", puhadGo.transform); TurgEsemed(puhadGo.transform, b, f, turuKohad.Count - 1); for (int j = -1; j <= 1; j++) { var tq = b + s * (j * 1.3f); S.Takistus(tq.x, tq.z, .95f); }
                if (i % 2 == 0 || i == 3) { var my = Loomake.Make(myyjad[(i * 3 / 4) % myyjad.Length], puhadGo.transform, On(b - f * 1.4f), U.Yaw(f)); my.Ground = qq => H(qq); my.name = "turumyyja"; } // müüja leti taga
                for (int j = 0; j <= 10; j++) { var lp = b + (s * (-1.6f + j * .32f) + f * .78f + Vector3.up * (2.36f - Mathf.Sin(j / 10f * Mathf.PI) * .12f)) * LETT_K; tuled.Ball(lp, Vector3.one * .06f, 4, KC.Vaht); }
            }
            tuled.Go("turutuled", puhadGo.transform).GetComponent<Renderer>().sharedMaterial = PuhaTuli(new Color(1, .7f, .35f)); Lumememm(c);
        }
        const float LETT_K = 1.35f; static readonly Vector2 TURG_A = new Vector2(-48f, 19f), TURG_B = new Vector2(-35f, 8f); readonly List<Vector3> turuKohad = new List<Vector3>();
        void Lipud()
        {
            var dn = UKS_N; var de = Vector3.Cross(Vector3.up, dn); var kb = new KB { Solid = false };
            for (int i = 0; i < 6; i++)
            {
                var q = UKS_C + dn * (6 + (i / 2) * 7) + de * ((i % 2 == 0 ? -1 : 1) * 9); var b = On(S.Vaba(new Vector2(q.x, q.z), .6f, true)); kb.Cyl(b, .06f, 7, 6, KC.Metall, KC.Metall); kb.Ball(b + Vector3.up * 7.05f, Vector3.one * .1f, 5, KC.Kuld);
                var o = b + Vector3.up * 6.9f; var KCs = new[] { KC.KlotsSin, KC.Must, KC.Vaht }; for (int s = 0; s < 3; s++) kb.Box(o + new Vector3(.06f, -(s + 1) * .36f, -.02f), o + new Vector3(1.75f, -s * .36f, .02f), KCs[s], KCs[s], false, true);
            }
            kb.Go("lipud", puhadGo.transform);
        }
        void Jaanituli()
        {
            var lv = S.LinnuseVarav(9); var v = S.Vaba(lv + new Vector2(7, 4), 2.5f); var p = On(v); var kb = new KB { Solid = false };
            for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2 / 9; Lohesaar.Beam(kb, p + new Vector3(Mathf.Cos(a) * 1.1f, 0, Mathf.Sin(a) * 1.1f), p + Vector3.up * 2.2f, .09f, KC.PuitTume); }
            kb.Go("jaanilõke", puhadGo.transform);
            if (Env.I != null) { if (!jaaniLoodud) { Env.I.MakeFire(p + Vector3.up * .3f, 1.6f); jaaniLoodud = true; } Env.I.FireOn = true; }
        }

        void PuhadKaader()
        {
            if (puhaTuled.Count > 0 && Env.I != null)
            {   // tuled: päeval tagasihoidlikud, õhtul säravad ja vilguvad veidi
                float n = Env.I.NightK, tt = Time.time; for (int i = 0; i < puhaTuled.Count; i++) { var m = puhaTuled[i]; if (m == null) continue; var c = m.GetColor("_BaseColor"); float w = .25f + n * 1.1f * (.8f + .2f * Mathf.Sin(tt * 2.3f + i * 1.7f)); m.SetColor("_EmissionColor", c * w); }
            }
            if (Time.time > puhaT) { puhaT = Time.time + 30; if (puhadGo != null) { string k; var p = PuhaNyyd(out k); var d = PuhaPaev().Date; bool ilu = (d.Month == 12 && d.Day == 31) || (d.Month == 1 && d.Day == 1); if (ilu != ilutulestik || (p != null && p.Id == "joulud") != (puhadGo.transform.Find("joulukuusk") != null)) PuhadUuenda(); } }
            if (!ilutulestik || Env.I == null || Env.I.NightK < .55f) return;
            if (ilutuli == null)
            {
                var go = new GameObject("ilutulestik"); go.transform.SetParent(transform, false); ilutuli = go.AddComponent<ParticleSystem>(); ilutuli.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.ParticleAdd(Color.white);
                var m = ilutuli.main; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f); m.startSpeed = 0; m.gravityModifier = .25f; m.maxParticles = 1500; m.startSize = .55f;
                var em = ilutuli.emission; em.rateOverTime = 0; var col = ilutuli.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .6f), new GradientAlphaKey(0, 1) }); col.color = gr; ilutuli.Play();
            }
            if (Time.time < ilutuliT) return; ilutuliT = Time.time + Random.Range(.5f, 1.4f);
            var c0 = KuuskKoht(); var cen = c0 + new Vector3(Random.Range(-25f, 25f), Random.Range(34f, 50f), Random.Range(-25f, 25f)); var vv = new[] { new Color(1, .3f, .3f), new Color(.4f, .7f, 1), new Color(1, .85f, .3f), new Color(.5f, 1, .5f), new Color(1, .5f, 1) }; var cc = vv[Random.Range(0, vv.Length)];
            for (int i = 0; i < 140; i++) { var ep = new ParticleSystem.EmitParams { position = cen, velocity = Random.onUnitSphere * Random.Range(9f, 11f), startColor = cc * 1.6f, startLifetime = Random.Range(1.4f, 2.2f), startSize = 1.3f }; ilutuli.Emit(ep, 1); }
            if ((CamRig.I.Cam.transform.position - cen).sqrMagnitude < 160 * 160) Sfx.I.Play("pahh", .25f, Random.Range(.8f, 1.1f));
        }

        /// robot: jõulud (3 lugu, kuusk päeval ja öösel, turg), Eesti sünnipäev (lipud), jaanid (lõke), aastavahetus (ilutulestik), lihavõtete kuupäevad
        IEnumerator PuhadRobotKaik()
        {
            yield return new WaitForSeconds(7);
            foreach (var y in new[] { 2026, 2027, 2028 }) Debug.Log("[K] lihavõtted " + y + " " + Lihav(y).ToString("dd.MM.yyyy")); if (Lihav(2027) != new System.DateTime(2027, 3, 28)) Vigu.Add("lihavõtted 2027 vale");
            System.Action<int, int, int> kp = (yy, mm, dd) => { PSet("puha_paev", ""); puhaKuup = new System.DateTime(yy, mm, dd); HooaegVali(Hooaeg(mm)); PuhadUuenda(); };
            kp(2026, 12, 2); var c = KuuskKoht(); var dn = U.Flat(c - new Vector3(-24, 0, -22)).normalized; /* ERR foto suund: lõunast, taga vaekoda */
            Vaade(c - dn * 30 + Vector3.up * 9, c + Vector3.up * 6, 58); yield return new WaitForSeconds(1.2f); yield return Pilt("puha_kuusk_ehtimata"); Tagasi();
            for (int i = 0; i < 3; i++)
            {
                if (!PuhaTana()) { Vigu.Add("jõulud: lugu " + (i + 1) + " ei alga"); break; } var u = PuhaPt(); if (u == null || string.IsNullOrEmpty(u.Lause)) Vigu.Add("jõulud: lehe uudis puudu");
                yield return PuhaPeatykk(); PSet("puha_paev", ""); if (i == 0 && puhadGo.transform.Find("ehted") == null) Vigu.Add("kuusk jäi ehtimata");
            }
            if (PuhaTana()) Vigu.Add("jõulud: neljas lugu?");
            Debug.Log("[K] jõulukuusk " + c + " kõrgus " + (puhadGo.transform.Find("taht") != null ? puhadGo.transform.Find("taht").GetComponent<Renderer>().bounds.center.y - c.y : 0).ToString("0.0") + " m, letid " + turuKohad.Count + " müüjaid " + puhadGo.GetComponentsInChildren<Loomake>().Length);
            if (turuKohad.Count < 4) Vigu.Add("turulette vähe: " + turuKohad.Count); if (turuKohad.Count > 0 && turuKohad.Any(q => (q - c).sqrMagnitude > 30 * 30)) Vigu.Add("turulett kuusest kaugel");
            aegRobotFaas = 4; yield return new WaitForSeconds(4); Vaade(c - dn * 30 + Vector3.up * 9, c + Vector3.up * 6, 58); yield return new WaitForSeconds(1.2f); yield return Pilt("puha_kuusk_oo");
            var tk = turuKohad.Count > 0 ? turuKohad.Aggregate(Vector3.zero, (a2, b2) => a2 + b2) / turuKohad.Count : c; var tn = U.Flat(c - tk).normalized; Vaade(tk + tn * 11 + Vector3.Cross(Vector3.up, tn) * 4 + Vector3.up * 3.2f, tk + Vector3.up * 1.2f, 60); yield return new WaitForSeconds(1); yield return Pilt("puha_turg_oo"); Tagasi();
            kp(2026, 12, 31); yield return new WaitForSeconds(5); Vaade(c + dn * 30 + Vector3.up * 4, c + Vector3.up * 40, 75); yield return new WaitForSeconds(3.2f); yield return Pilt("puha_ilutulestik"); Tagasi(); if (ilutuli == null) Vigu.Add("ilutulestikku pole");
            aegRobotFaas = 1; kp(2027, 2, 24); yield return new WaitForSeconds(3);
            if (PuhaTana()) yield return PuhaPeatykk(); else Vigu.Add("Eesti sünnipäev ei alga"); Vaade(UKS_C + UKS_N * 30 + Vector3.up * 6, UKS_C + UKS_N * 8 + Vector3.up * 4, 60); yield return new WaitForSeconds(1); yield return Pilt("puha_lipud"); Tagasi();
            kp(2027, 6, 23); yield return new WaitForSeconds(2);
            if (PuhaTana()) yield return PuhaPeatykk(); else Vigu.Add("jaanid ei alga"); if (!jaaniTuli) Vigu.Add("jaanituli ei põle");
            if (Env.I != null) { var fp = Env.I.FirePos; Vaade(fp + new Vector3(7, 3, 7), fp + Vector3.up * 1.5f, 55); yield return new WaitForSeconds(1.5f); yield return Pilt("puha_jaanituli"); Tagasi(); }
            kp(2027, 3, 26); if (!PuhaTana()) Vigu.Add("lihavõtted ei alga 26.03.2027"); kp(2027, 2, 10); if (!PuhaTana()) Vigu.Add("vastlad ei alga 10.02.2027"); kp(2027, 11, 10); if (!PuhaTana()) Vigu.Add("mardipäev ei alga");
            puhaKuup = null; aegRobotFaas = -1; HooaegVali(Hooaeg(Kuu())); PuhadUuenda();
        }
    }
}
