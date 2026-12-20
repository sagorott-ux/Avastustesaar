// Suurseiklused (O-300): seiklusmootor – iga seiklus on 2–3 peatükki, üks peatükk päevas. Peatükk algab hommikuuudisega (lehes on seikluse uudis).
// Esimene seiklus algab 2. hommikul (3. mängupäeval), järgmine 4 päeva pärast eelmise lõppu (~1 nädalas). Saaremaa retked (O-297) on välja lülitatud (Ott 05.12), raamistik jääb.
// 1. PÕGENENUD VARJUD: linnas pole varje (päike ilma varjudeta, kuni seiklus läbi) → Varjuke (Klotsu vari) on hirmul, hingame, arva varju järgi elanik
// → teised varjud peidus, loendame → püänt: varjud polnud pahad, kartsid pimedust; laternad suuruse järgi, kõige väiksem vari (hiir) näitab teed, lohepoeg puhub torni tule.
// Laused: Resources/Kures/lugu_seiklused.json, hääled Voice/index_seiklused (täht c). Robot: -seq kuresseiklus (seiklused 1–2).
// O-303: seiklused 3–7 (Raamatust välja, Tagurpidi päev, Sipelgasuurune, Pudelipost, Lohepoja õudusunenägu) on andmetes ("sammud"): KuresSeiklusSkript.cs. Robotid kuresseiklus2 (3–4), kuresseiklus3 (5–7).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        class SPt { public string E, Pealkiri, Lause; public bool Vari, Vaikne; public List<string> R; }
        class SeiklA { public string Id, Nimi, Kleebis; public List<SPt> Pt = new List<SPt>(); }
        readonly List<SeiklA> seiklused = new List<SeiklA>(); public bool SeiklRobot; LightShadows varjud0 = LightShadows.Soft; bool varjud0On;

        List<SeiklA> Seiklused()
        {
            if (seiklused.Count > 0) return seiklused; var ta = Resources.Load<TextAsset>("Kures/lugu_seiklused"); if (ta == null) return seiklused; var j = OJson.Parse(ta.text);
            foreach (var s in OJson.L(j, "seiklused")) { var a = new SeiklA { Id = OJson.S(s, "id"), Nimi = OJson.S(s, "nimi"), Kleebis = OJson.S(s, "kleebis") }; foreach (var p in OJson.L(s, "peatykid")) { var u = OJson.O(p, "uudis"); a.Pt.Add(new SPt { E = OJson.S(u, "e"), Pealkiri = OJson.S(u, "pealkiri"), Lause = OJson.S(u, "lause"), Vari = OJson.B(u, "vari"), Vaikne = OJson.B(u, "vaikne"), R = OJson.Ls(p, "read") }); } seiklused.Add(a); }
            return seiklused;
        }
        /// täna on (järgmine) seikluse peatükk: üks peatükk päevas; pooleli seiklus jätkub järgmisel päeval
        bool SeiklusTana()
        {
            if (!PaevOn && !SeiklRobot || G("ohtu") == 0 || Done) return false; int s = G("seikl"); if (s >= Seiklused().Count || PS("seikl_paev") == Tana() || PS("puha_paev") == Tana() || PuhaTana()) return false; /* O-308: tähtpäeva päeval suurseiklus ei alga */
            return G("seikl_pt") > 0 || G("paevi") >= G("seikl_algus", 2);
        }
        SPt SeiklPt() { var s = Seiklused()[G("seikl")]; return s.Pt[Mathf.Clamp(G("seikl_pt"), 0, s.Pt.Count - 1)]; }

        /// varjud on ära seikluse 1. peatükist kuni tule süütamiseni
        void VarjuSeis()
        {
            if (Env.I == null || Env.I.Sun == null) return; if (!varjud0On) { varjud0 = Env.I.Sun.shadows; varjud0On = true; }
            bool ara = G("varjud_ara") > 0; var v = ara ? LightShadows.None : varjud0; if (Env.I.Sun.shadows != v) Env.I.Sun.shadows = v;
        }

        IEnumerator SeiklusPeatykk()
        {
            var s = Seiklused()[G("seikl")]; int pt = Mathf.Clamp(G("seikl_pt"), 0, s.Pt.Count - 1); var R = s.Pt[pt].R; float t0 = Time.time; kokku = oige = pausid = 0; palveKaib = true; retkUl = 0; hud.Hint("");
            retkJuur = new GameObject("seikl_" + s.Id); retkJuur.transform.SetParent(transform, false); bool sab = loheSabas;
            if (s.Id == "varjud") { if (pt == 0) yield return Varjud1(R); else if (pt == 1) yield return Varjud2(R); else yield return Varjud3(R); }
            else if (s.Id == "haaletu") { if (pt == 0) yield return Haaletu1(R); else if (pt == 1) yield return Haaletu2(R); else yield return Haaletu3(R); }
            else { var sk = SkPt(s.Id, pt); if (sk != null) yield return SeiklSkript(s, pt, sk); else Vigu.Add("seiklusel pole sammusid: " + s.Id + pt); } // O-303
            Destroy(retkJuur); retkJuur = null; loheSabas = sab; palveKaib = false; K.enabled = true; Tagasi(); Fookus.Lopp("seikl_" + s.Id + pt, retkUl, kokku, oige, pausid, Time.time - t0, 2, 5);
            PSet("seikl_paev", Tana()); Mark("seikl_" + s.Id + "_" + pt); Debug.Log("[K] seiklus " + s.Id + " peatükk " + (pt + 1) + "/" + s.Pt.Count + " läbi, " + (Time.time - t0).ToString("0") + " s");
            if (pt + 1 >= s.Pt.Count) { yield return SeiklKleebis(s); yield return OskusOpib(); // O-301
                P("seikl", G("seikl") + 1); P("seikl_pt", 0); P("seikl_algus", G("paevi") + 4); } else P("seikl_pt", pt + 1);
            SeisuRiba(); if (!Auto) yield return Mine(tahvelP, 3f, "TULE TAHVLI JUURDE", "Vajuta palvele. Siis kuuled, mida vaja on.");
        }
        IEnumerator SeiklKleebis(SeiklA s)
        {
            HulgaLisa("seikl_kleebised", s.Id); GameObject g; var l = Leht(s.Nimi, out g); var ring = OppeUi.Ring(l, "kleebis", OppeUi.KuldHele); OppeUi.At(ring.rectTransform, MID, new Vector2(0, 30), new Vector2(390, 390)); var r2 = OppeUi.Ring(ring.transform, "sees", OppeUi.Kivi); OppeUi.Place(r2.rectTransform, .05f, .05f, .95f, .95f);
            var tx = OppeUi.Emoji(s.Kleebis); if (tx != null) { var im = OppeUi.Raw(r2.transform, tx, new Vector2(250, 250)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(250, 250)); } Sfx.I.Play("chime", 1); StartCoroutine(Konfetid(K.transform.position + Vector3.up * 1.5f));
            float t = 0; while (t < .5f) { t += Time.deltaTime; ring.rectTransform.localScale = Vector3.one * U.EaseOutBack(Mathf.Clamp01(t / .5f)); yield return null; } yield return Talk(Kiida()); bool ok = false; Suur(l, "EDASI", new Vector2(0, -320), new Vector2(420, 130), () => ok = true); yield return Pilt("s_kleebis_" + s.Id); yield return Oota(() => ok, .4f, () => ok = true); Sulge(g);
        }

        // ---------- varjude kuju ----------
        Olend TeeVari(string id, Vector3 p, float yaw, float s, int kuju)
        {   // kuju 0 = Klotsu (kandiline pea), 1 = hiir (suured kõrvad), 2 = ümar
            var o = TeeOlend(id, p, yaw, s, kuju == 0 ? new Vector3(0, 1.32f, .3f) : kuju == 1 ? new Vector3(0, .42f, .26f) : new Vector3(0, .62f, .36f), b =>
            {
                if (kuju == 0) { b.Box(new Vector3(-.32f, 1.02f, -.27f), new Vector3(.32f, 1.62f, .27f), KC.Must, KC.Must, false, true); b.Ball(new Vector3(0, .66f, 0), new Vector3(.3f, .36f, .22f), 9, KC.Must); b.Ball(new Vector3(-.13f, .16f, 0), new Vector3(.1f, .2f, .1f), 6, KC.Must); b.Ball(new Vector3(.13f, .16f, 0), new Vector3(.1f, .2f, .1f), 6, KC.Must); Lohesaar.Beam(b, new Vector3(0, 1.62f, 0), new Vector3(.08f, 1.82f, 0), .03f, KC.Must); }
                else if (kuju == 1) { b.Ball(new Vector3(0, .24f, 0), new Vector3(.26f, .24f, .3f), 9, KC.Must); b.Ball(new Vector3(0, .42f, .16f), new Vector3(.17f, .16f, .17f), 9, KC.Must); b.Ball(new Vector3(-.15f, .6f, .1f), new Vector3(.1f, .1f, .03f), 8, KC.Must); b.Ball(new Vector3(.15f, .6f, .1f), new Vector3(.1f, .1f, .03f), 8, KC.Must); Lohesaar.Beam(b, new Vector3(0, .12f, -.28f), new Vector3(0, .22f, -.6f), .025f, KC.Must); }
                else { b.Ball(new Vector3(0, .5f, 0), new Vector3(.42f, .5f, .4f), 10, KC.Must); b.Ball(new Vector3(-.2f, .05f, 0), new Vector3(.11f, .08f, .14f), 6, KC.Must); b.Ball(new Vector3(.2f, .05f, 0), new Vector3(.11f, .08f, .14f), 6, KC.Must); }
            });
            o.Varis = true; return o;
        }
        static readonly string[] VARJU_E = { "🐰", "🐻", "🦒", "🐢", "🐉", "🐭" };

        // ---------- 1. peatükk: Varjuke ----------
        IEnumerator Varjud1(List<string> R)
        {
            P("varjud_ara", 1); VarjuSeis(); var kp = K.transform.position; var kf = U.Flat(K.transform.forward).normalized;
            Vaade(kp + kf * 2.6f + Vector3.up * 1.5f, kp + Vector3.up * .4f, 48); yield return Talk(R[0]); yield return Pilt("s_varjud_maha"); yield return new WaitForSeconds(Auto ? .2f : .8f); Tagasi();
            var kohad = Peidukohad(new System.Random(Hash("varjuke" + Tana())), 1, kp, 2.2f); var vp = kohad.Count > 0 ? kohad[0] : On(kp + kf * 14);
            var vk = TeeVari("varjuke", vp, 0, .8f, 0); Tuju(vk, -1); yield return Nuusuta2(vp); yield return Mine(vp, 2.6f, "OTSI VARJU", R[1]);
            kp = K.transform.position; var dv = U.Flat(vp - kp).normalized; vk.G.transform.rotation = Quaternion.LookRotation(-dv); var sv = Vector3.Cross(Vector3.up, dv);
            Vaade(kp - dv * 1.4f + Kylg(kp, sv) * 2.4f + Vector3.up * 2.1f, vp + Vector3.up * .8f, 50); yield return Pilt("s_varjuke"); yield return OTalk(vk, R[2]); yield return Talk(R[3]);
            yield return Talk(R[4]); yield return Hingame(2); Tuju(vk, 0); yield return OTalk(vk, R[5]); vk.Varis = false;
            // arva ära, kelle vari
            yield return OTalk(vk, R[6]); int n = Mathf.Clamp(Fookus.Pikkus(2, 4), 2, 4); var jrk = Enumerable.Range(0, 5).OrderBy(x => Hash(Tana() + x)).ToList();
            for (int r = 0; r < n; r++)
            {
                int oi = jrk[r % jrk.Count]; var val = new List<int> { oi }; foreach (var x in jrk) if (val.Count < (Fookus.Kergem ? 2 : 3) && x != oi) val.Add(x); val = val.OrderBy(x => Hash(Tana() + r + x)).ToList();
                GameObject g; var l = Leht("KELLE VARI?", out g); var vi = OppeUi.Raw(l, OppeUi.Emoji(VARJU_E[oi]), new Vector2(300, 300)); OppeUi.At(vi.rectTransform, MID, new Vector2(0, 120), new Vector2(300, 300)); vi.color = new Color(.08f, .07f, .1f, 1);
                yield return Talk(R[7]); kokku++; bool esim = true;
                yield return ValiKaart(l, val.Select(x => "").ToList(), val.Select(x => VARJU_E[x]).ToList(), val.IndexOf(oi), -250, new Vector2(230, 200), k => { esim = false; return Talk(R[8]); }, r == 0 ? "s_kellevari" : null);
                if (esim) oige++; retkUl++; vi.color = Color.white; Sfx.I.Play("chime", .8f); yield return Talk(Kiida()); yield return new WaitForSeconds(Auto ? .2f : .6f); Sulge(g);
            }
            Vaade(kp - dv * 1.4f + Kylg(kp, sv) * 2.4f + Vector3.up * 2.1f, vp + Vector3.up * .8f, 50); Tuju(vk, 1); yield return OTalk(vk, R[9]); yield return new WaitForSeconds(Auto ? .2f : .6f);
        }
        /// lohepoja nuusutamine kindla koha poole (jäljed 25 m)
        IEnumerator Nuusuta2(Vector3 siht) { var x = new Peidus { K = "vari", P = siht }; peidus.Add(x); yield return Nuusuta(); peidus.Remove(x); }

        // ---------- 2. peatükk: varjude peidupaik ----------
        IEnumerator Varjud2(List<string> R)
        {
            VarjuSeis(); var kp = K.transform.position; var kohad = Peidukohad(new System.Random(Hash("varjud2" + Tana())), 1, kp, 2.2f); var c = kohad.Count > 0 ? kohad[0] : On(kp + K.transform.forward * 18);
            var vk = TeeVari("varjuke", On(kp + K.transform.right * 1.4f), K.Yaw, .8f, 0); Tuju(vk, 0); yield return OTalk(vk, R[0]); yield return Nuusuta2(c); yield return Mine(c, 2.2f, "OTSI VARJE", R[1]);
            kp = K.transform.position; vk.G.transform.position = On(kp + K.transform.right * 1.3f);
            int n = Mathf.Clamp(Fookus.Pikkus(3, 6), 3, 6); var varjud = new List<Olend>(); var pp = new List<Vector3>(); var dv = U.Flat(c - kp).normalized; if (dv.sqrMagnitude < .1f) dv = K.transform.forward; var sv = Vector3.Cross(Vector3.up, dv);
            for (int i = 0; i < n; i++) { float a = (-60 + i * 120f / Mathf.Max(1, n - 1)) * Mathf.Deg2Rad; var q = kp + (dv * Mathf.Cos(a) + sv * Mathf.Sin(a)) * (4.5f + (i % 2) * 1.8f); if (!S.Walk(q)) q = kp + (dv * Mathf.Cos(a) + sv * Mathf.Sin(a)) * 3; q = On(q); int kuju = i == n - 1 ? 1 : 2; var o = TeeVari("vari" + i, q, U.Yaw(kp - q), kuju == 1 ? .7f : .55f + (i % 3) * .12f, kuju); Tuju(o, -1); varjud.Add(o); pp.Add(q + Vector3.up * (kuju == 1 ? .5f : .8f)); }
            Vaade(kp - dv * 3.2f + Vector3.up * 3.6f, kp + dv * 4 + Vector3.up * .6f, 58);
            yield return Puuduta(pp, "👀", (q, k) => Leitud(varjud[q], k == 1 ? R[2] : null), false, "s_varjud_peidus");
            yield return MituOn(n, R[3], "s_mitu_varju"); oige++; kokku++;
            Vaade(kp - dv * 2.6f + Vector3.up * 2.2f + sv * 1.6f, vk.G.transform.position + Vector3.up * .9f, 50); yield return OTalk(vk, R[4], R[5], R[6]); foreach (var o in varjud) Tuju(o, 0); yield return Pilt("s_varjud_saladus"); yield return Talk(R[7]); Tuju(vk, 1); yield return OTalk(vk, R[8]);
        }
        IEnumerator Leitud(Olend o, string jutt) { Tuju(o, 1); o.Varis = false; StartCoroutine(Hyppa(o.G.transform)); if (jutt != null) yield return OTalk(o, jutt); else yield return new WaitForSeconds(Auto ? .1f : .4f); }
        IEnumerator Hyppa(Transform t) { var a = t.position; float u = 0; while (u < 1 && t != null) { u += Time.deltaTime * 2.5f; t.position = a + Vector3.up * Mathf.Sin(u * Mathf.PI) * .6f; yield return null; } if (t != null) t.position = a; }

        // ---------- 3. peatükk: tuli torni ----------
        IEnumerator Varjud3(List<string> R)
        {
            VarjuSeis(); var kp = K.transform.position; var vk = TeeVari("varjuke", On(kp + K.transform.right * 1.4f), K.Yaw, .8f, 0); Tuju(vk, 0); yield return OTalk(vk, R[0]);
            // laternad suuruse järgi
            int n = Mathf.Clamp(Fookus.Pikkus(3, 5), 3, 5); var suurus = Enumerable.Range(0, n).ToList(); var koht = suurus.OrderBy(x => Hash(Tana() + "lat" + x)).ToList(); GameObject g; var l = Leht("LATERNAD", out g); var kb = new Plaat[n]; int jarg = 0, pick = -1;
            for (int i = 0; i < n; i++) { int k = koht[i]; float sz = 120 + k * 45; kb[k] = Kaart(l, "", "🏮", new Vector2((i - (n - 1) * .5f) * 300, 40), new Vector2(sz, sz * 1.1f), () => { if (pick < 0) pick = k; }); kb[k].Root.anchoredPosition = new Vector2((i - (n - 1) * .5f) * 300, 40 - (220 - sz) * .3f); }
            yield return Talk(R[1]); yield return Pilt("s_laternad"); float tt = 0;
            while (jarg < n)
            {
                tt += Time.deltaTime; if (Auto && tt > .5f && pick < 0) { pick = jarg; tt = 0; }
                if (pick >= 0) { kokku++; if (pick == jarg) { Kuma(kb[pick], true); Sfx.I.Play("chime", .6f, 1 + jarg * .08f); var rt = kb[pick].Root; rt.anchoredPosition = new Vector2((jarg - (n - 1) * .5f) * 300, -250); jarg++; oige++; } else { yield return Talk(R[2]); } pick = -1; }
                yield return null;
            }
            retkUl++; yield return Talk(Kiida()); yield return new WaitForSeconds(Auto ? .2f : .6f); Sulge(g);
            var torn = S.TorniTuli; var tv = U.Flat(kp - torn).normalized; if (tv.sqrMagnitude < .1f) tv = Vector3.back; Vaade(torn + tv * 42 + Vector3.up * 4, torn + Vector3.up * 8, 42); yield return Talk(R[3]); yield return Pilt("s_torn_pime");
            Tagasi(); var hv = TeeVari("hiirevari", On(kp + K.transform.forward * 1.6f), K.Yaw + 180, .8f, 1); Tuju(hv, 1); var hp = hv.G.transform.position; Vaade(hp + U.Flat(K.transform.forward) * 2f + Vector3.up * .9f, hp + Vector3.up * .4f, 48); yield return OTalk(hv, R[4]); yield return Pilt("s_hiirevari");
            yield return Talk(R[5]); hv.G.SetActive(false); torn += Vector3.up * 8.5f; yield return TorniLend(K.transform.position, torn + tv * 9 + Vector3.up * .5f, torn, R[6]);
            P("varjud_ara", 0); VarjuSeis(); Sfx.I.Play("chime", 1); var kp2 = K.transform.position; Vaade(kp2 + U.Flat(K.transform.forward) * 3 + Vector3.up * 1.6f, kp2 + Vector3.up * .4f, 50); yield return Talk(R[7], R[8]); yield return Pilt("s_vari_tagasi");
            Tuju(vk, 1); vk.G.transform.position = On(kp2 + K.transform.right * 1.4f); yield return OTalk(vk, R[9]); yield return Talk(R[10]);
        }
        /// lohepoeg kannab Klotsu torni juurde, puhub tule põlema ja toob tagasi
        IEnumerator TorniLend(Vector3 a, Vector3 b, Vector3 torn, string tuliJutt)
        {
            var lo = hahmud["lohe"]; var lt = lo.gameObject.transform; var ls0 = lt.localScale; var ky = K.Yaw; if (lo.C != null) lo.C.enabled = false; else lo.L.enabled = false; K.enabled = false; lt.localScale = ls0 * 6; if (lo.C != null && lo.C.A != null && lo.C.A.Len("Fly") > 0) lo.C.A.Play("Fly", .2f, true, .8f);
            for (int leg = 0; leg < 2; leg++)
            {
                var A = leg == 0 ? a : b; var B = leg == 0 ? b : a + Vector3.up * .2f; float T = Auto ? 2f : 5, t = 0; var d = U.Flat(B - A).normalized;
                while (t < T) { t += Time.deltaTime; float k = U.Smooth(Mathf.Clamp01(t / T)); var p = Vector3.Lerp(A, B, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 6; lt.position = p + Vector3.up * Mathf.Sin(Time.time * 5) * .15f; lt.rotation = Quaternion.LookRotation(d); K.transform.position = lt.position + lt.rotation * new Vector3(0, 3.2f, -.4f); K.transform.rotation = lt.rotation; Vaade(lt.position - d * 12 + Vector3.Cross(Vector3.up, d) * 6 + Vector3.up * 4, lt.position + Vector3.up * 2, 55); yield return null; }
                if (leg == 1) break;
                var dt = U.Flat(torn - b).normalized; lt.rotation = Quaternion.LookRotation(dt); K.transform.position = lt.position + lt.rotation * new Vector3(0, 3.2f, -.4f); K.transform.rotation = lt.rotation; var sv = Vector3.Cross(Vector3.up, dt);
                var tv2 = U.Flat(b - torn).normalized; Vaade(torn + tv2 * 30 + sv * 8 + Vector3.up * 9, torn + Vector3.up * .5f, 45); yield return Talk(tuliJutt);
                var mat = Mats.Emit(Texture2D.whiteTexture, new Color(1, .5f, .1f), new Color(2.6f, .9f, .1f)); var suu = lt.position + dt * 2.6f + Vector3.up * 2.2f;
                for (int i = 0; i < 14; i++) { var mb = new MeshB(); mb.Sphere(Vector3.zero, Vector3.one * (.25f + i % 3 * .08f), 6, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); var f = mb.Go("tulepall", retkJuur.transform, mat); StartCoroutine(Lenda3(f.transform, suu, torn, .55f)); yield return new WaitForSeconds(.06f); }
                yield return new WaitForSeconds(.5f); var tuli = new GameObject("torni_tuli2"); tuli.transform.SetParent(retkJuur.transform, false); tuli.transform.position = torn; var mb2 = new MeshB(); mb2.Sphere(Vector3.zero, new Vector3(.75f, 1f, .75f), 10, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); mb2.Go("leek", tuli.transform, mat); var L = tuli.AddComponent<Light>(); L.type = LightType.Point; L.color = new Color(1, .6f, .25f); L.range = 30; L.intensity = 3; L.shadows = LightShadows.None;
                StartCoroutine(Konfetid(torn)); yield return Pilt("s_torni_tuli"); yield return new WaitForSeconds(Auto ? .4f : 1.6f);
            }
            lt.localScale = ls0; if (lo.C != null) { lo.C.enabled = true; lo.C.Ground = q => H(q); } else lo.L.enabled = true; lo.Teleport(On(a - K.transform.forward * 2), ky); K.enabled = true; K.Teleport(On(a), ky); Tagasi();
        }
        /// külg, kus on vaba ruumi (kaamera ei lähe seina sisse)
        Vector3 Kylg(Vector3 p, Vector3 sv) { return S.Walk(p + sv * 2.4f) ? sv : -sv; }
        IEnumerator Lenda3(Transform f, Vector3 a, Vector3 b, float T) { float t = 0; while (t < T && f != null) { t += Time.deltaTime; f.position = Vector3.Lerp(a, b, t / T) + Vector3.up * Mathf.Sin(t / T * Mathf.PI) * 1.5f; yield return null; } if (f != null) Destroy(f.gameObject); }

        // ---------- robot ----------
        IEnumerator SeiklRobotKaik()
        {
            P("paevi", 3); var ss = Seiklused(); if (ss.Count == 0) { Vigu.Add("seiklused puudu"); yield break; } int d = 0;
            int a0 = 0, b0 = ss.Count; var sq = Capture.Seq(); if (sq == "kuresseiklus") b0 = Mathf.Min(2, b0); else if (sq == "kuresseiklus2") { a0 = 2; b0 = Mathf.Min(4, b0); } else if (sq == "kuresseiklus3") a0 = 4; /* O-303: 900 s piir */
            if (a0 > 0) { P("seikl", a0); P("seikl_pt", 0); }
            for (int si = a0; si < b0; si++)
            {
                if (G("paevi") < G("seikl_algus", 2)) P("paevi", G("seikl_algus", 2));
                for (int p = 0; p < ss[si].Pt.Count; p++, d++) { paevNihe = d; if (!SeiklusTana()) { Vigu.Add("seiklus " + ss[si].Id + " ei alanud päeval " + d); yield break; } yield return Hommik(); yield return SeiklusPeatykk(); if (ss[si].Id == "varjud" && (Env.I.Sun.shadows == LightShadows.None) != (p < ss[si].Pt.Count - 1)) Vigu.Add("varjud vales seisus pärast peatükki " + (p + 1)); }
            }
            if (G("seikl") != b0 || Hulk("seikl_kleebised").Count != b0 - a0) Vigu.Add("seiklused ei lõppenud"); Debug.Log("[K] seiklus robot: seikl " + G("seikl") + ", vigu " + Vigu.Count);
        }
    }
}
