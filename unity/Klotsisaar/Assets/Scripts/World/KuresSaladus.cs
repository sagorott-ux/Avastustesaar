// Kuressaare linnuse saladus, 1. peatükk „Pahane valvur“ (O-290) ja Avastuste raamat (O-291). Laused: Resources/Kures/lugu_saladus.json, lugu_avastused.json.
// Peatükk tuleb, kui 6 palvet on tehtud. Kleebised tulevad õigel kohal pärast palvet või peatükki (mitte keset tegevust); raamatu nupp on tähtede all.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        // ---------- saladus ----------
        Vector3 muurP, muurN, muurE, ruudiP; GameObject sodi, ruudiPilt;
        void SaladusAlgus()
        {
            var j = OJson.Parse(Resources.Load<TextAsset>("Kures/lugu_saladus").text); foreach (var s in OJson.L(j, "peatykk1")) read[OJson.S(s, "id")] = OJson.L(s, "read").Select(r => OJson.S(r, "voti")).ToList();
            muurN = U.Flat(S.LinnuseVaravaSuund()).normalized; muurE = Vector3.Cross(Vector3.up, muurN); var v = S.LinnuseVarav(0); muurP = new Vector3(v.x, 0, v.y) + muurE * 8.2f; muurP.y = H(muurP + muurN * 1.5f); var rq = S.LinnuseVarav(16); ruudiP = S.Vaba(rq + new Vector2(muurE.x, muurE.z) * 15, .8f, true); foreach (var pk in new[] { "peatykk2", "peatykk3", "peatykk4", "peatykk5" }) foreach (var s in OJson.L(j, pk)) read[OJson.S(s, "id")] = OJson.L(s, "read").Select(r => OJson.S(r, "voti")).ToList(); if (G("saladus") >= 1) { RuudiPilt(); KeldriUks(); } AvastusedAlgus();
        }
        /// värvi tükk müüril (kohalikus raamis: x paremale, y üles)
        GameObject Joonis(string nm, Vector3 p, float suurus, bool lind)
        {
            var m = new MeshB(); var r = Vector3.Cross(Vector3.up, muurN); System.Action<Vector2, Vector2, float, Color> j = (a, b, w, c) => { var d = (b - a).normalized; var q = new Vector2(-d.y, d.x) * w * .5f; System.Func<Vector2, Vector3> P = t => (-r * t.x + Vector3.up * t.y) * suurus; m.Quad(P(a - q), P(b - q), P(b + q), P(a + q), muurN, Pal.Uv(c), 0, true); };
            var pu = U.Hex("#d8302a"); var si = U.Hex("#2f63c8"); var ko = U.Hex("#f5c21b"); var ro = U.Hex("#2f9e4f"); var mu = U.Hex("#2a1f2e");
            System.Action<Vector2, float, float, float, Color> ket = (c, rx, ry, z, col) => { for (int i = 0; i < 18; i++) { float a = i * 20 * Mathf.Deg2Rad, b = a + 20 * Mathf.Deg2Rad; System.Func<Vector2, Vector3> P = t => (-r * t.x + Vector3.up * t.y) * suurus + muurN * z; m.Quad(P(c), P(c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry)), P(c + new Vector2(Mathf.Cos((a + b) * .5f) * rx, Mathf.Sin((a + b) * .5f) * ry)), P(c + new Vector2(Mathf.Cos(b) * rx, Mathf.Sin(b) * ry)), muurN, Pal.Uv(col), 0, true); } };
            if (lind)
            {   // lapse joonistatud lind: sinine keha, kirjud tiivad, kollane nokk ja päike nurgas
                foreach (var s in new[] { -1f, 1f }) { for (int i = 0; i < 4; i++) j(new Vector2(s * .4f, 1.05f + i * .08f), new Vector2(s * (1.45f - i * .12f), .85f + i * .34f), .17f, new[] { pu, ko, ro, si }[i]); j(new Vector2(s * .2f, .5f), new Vector2(s * .24f, .08f), .07f, mu); j(new Vector2(s * .24f, .1f), new Vector2(s * .44f, .06f), .07f, mu); }
                ket(new Vector2(0, 1), .56f, .62f, .004f, si); ket(new Vector2(0, .9f), .34f, .4f, .008f, U.Hex("#bfe0f7")); ket(new Vector2(.05f, 1.75f), .38f, .36f, .01f, si); foreach (var s in new[] { -.1f, .22f }) { ket(new Vector2(s, 1.82f), .1f, .11f, .014f, Color.white); ket(new Vector2(s + .02f, 1.8f), .05f, .06f, .018f, mu); } ket(new Vector2(.08f, 1.64f), .13f, .08f, .016f, ko);
                ket(new Vector2(-1.5f, 2.15f), .24f, .24f, .006f, ko); for (int i = 0; i < 8; i++) { float a = i * .785f; j(new Vector2(-1.5f, 2.15f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * .3f, new Vector2(-1.5f, 2.15f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * .46f, .06f, ko); } for (int i = 0; i < 12; i++) { float x = -1.8f + i * .33f; j(new Vector2(x, 0), new Vector2(x + .06f, .2f + .08f * (i % 3)), .07f, ro); }
            }
            else for (int i = 0; i < 9; i++) { float x = -1.9f + i * .46f; var c = new[] { pu, si, ko, ro }[i % 4]; j(new Vector2(x, .1f + U.Hash(i, 1, 5) * .5f), new Vector2(x + .5f * (U.Hash(i, 2, 5) - .3f), .6f + U.Hash(i, 3, 5) * 1.2f), .08f, c); }
            var g = m.Go(nm, transform, Pal.Mat); g.transform.position = p; g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
        }
        void RuudiPilt()
        {
            if (ruudiPilt != null) return; var p = muurP - muurE * 4.4f + muurN * .12f + Vector3.up * 1.2f; ruudiPilt = new GameObject("ruudi_pilt"); ruudiPilt.transform.SetParent(transform, false); var raam = Part("raam", p, U.Yaw(muurN), b => { b.Box(new Vector3(-.95f, -.1f, -.04f), new Vector3(.95f, 1.35f, .02f), KC.Puit, KC.Puit, false, true); b.Box(new Vector3(-.86f, 0, .02f), new Vector3(.86f, 1.26f, .03f), KC.Aar, KC.Aar, false, true); }); raam.transform.SetParent(ruudiPilt.transform, true); var g = Joonis("joonis", p + muurN * .045f, .46f, true); g.transform.SetParent(ruudiPilt.transform, true);
        }
        IEnumerator Saladus1()
        {
            var ku = hahmud["kustav"]; var R1 = read["S1a"]; sodi = Joonis("sodi", muurP + muurN * .14f + Vector3.up * .35f, 1.15f, true); yield return Talk(R1[0]); yield return Mine(kustavP, 3.4f, "MINE LINNUSE JUURDE", R1[0]);
            yield return Kohtu("kustav", "s1_kustav"); yield return Talk(R1[1], R1[2]); var mk = muurP + muurN * 6.5f + Vector3.up * 2; CamRig.I.Shot(q => mk, q => muurP + Vector3.up * 1.6f, 50); yield return new WaitForSeconds(.4f); ShotReq = "s1_sodi"; yield return new WaitForSeconds(Auto ? .3f : 1.6f); yield return Kohtu("kustav"); yield return Talk(R1[3], R1[4], R1[5]);
            var ring = HingaRing(); for (int b = 0; b < 3; b++) { yield return Talk(R1[6]); yield return Ring(ring, .5f, 1.4f, Auto ? .3f : 2.2f); yield return Talk(R1[7]); yield return Ring(ring, 1.4f, .5f, Auto ? .3f : 2.6f); } Destroy(ring.gameObject); yield return Talk(R1[8], R1[9]); Tagasi();
            // värvised sõrajäljed põõsa taha
            R1 = read["S1b"]; var ru = hahmud["ruudi"]; ru.Teleport(ruudiP, U.Yaw(muurP - ruudiP)); naita = "ruudi"; var jl = new GameObject("varvijaljed"); jl.transform.SetParent(transform, false); var a0 = On(muurP + muurN * 2); Vector3 vd = U.Flat(ruudiP - a0); int nj = Mathf.Max(6, (int)(vd.magnitude / 1.1f)); var mb = new MeshB(); for (int i = 0; i < nj; i++) { var q = On(a0 + vd * (i / (float)nj) + Vector3.Cross(Vector3.up, vd.normalized) * (i % 2 == 0 ? .2f : -.2f)) + Vector3.up * .05f; var c = i % 2 == 0 ? U.Hex("#d8302a") : U.Hex("#2f9e4f"); foreach (var s in new[] { -.07f, .07f }) mb.Cyl(q + Vector3.Cross(Vector3.up, vd.normalized) * s, .075f, .03f, 8, Quaternion.identity, Pal.Uv(c)); } mb.Go("jäljed", jl.transform, Pal.Mat);
            var pe = Part("peidupoosas", On(ruudiP + (muurP - ruudiP).normalized * 1.3f), 0, b => { for (int i = 0; i < 26; i++) { float t = i * 2.4f, h = (i + .5f) / 26, q = Mathf.Sqrt(1 - h * h); b.Ball(new Vector3(Mathf.Cos(t) * q * .85f, .22f + h * .75f, Mathf.Sin(t) * q * .55f), Vector3.one * (.3f + .09f * U.Hash(i, 5, 9)), 8, KC.LehtTume); } });
            yield return Talk(R1[0]); yield return Talk(R1[1]); StartCoroutine(Talk(R1[2])); yield return Mine(ruudiP, 3.2f, "JÄRGI VÄRVISEID JÄLGI", R1[2]); yield return Kohtu("ruudi", "s1_ruudi"); yield return Talk(R1[3], R1[4]);
            // tagasi müüri juurde: miks Ruudi joonistas, mida teha
            R1 = read["S1c"]; yield return Talk(R1[0], R1[1]); hud.FadeTo = 1; yield return new WaitForSeconds(.7f); var rk = S.Vaba(new Vector2(kustavP.x + muurE.x * 2.6f, kustavP.z + muurE.z * 2.6f), .4f, true); ru.Teleport(rk, U.Yaw(kustavP - rk)); var kk = S.Vaba(new Vector2(kustavP.x + muurE.x * 1.3f + muurN.x * 2.8f, kustavP.z + muurE.z * 1.3f + muurN.z * 2.8f), .4f, true); K.Teleport(kk, U.Yaw(kustavP - kk)); Destroy(pe); Destroy(jl); Kaks(ku.Pos, ru.Pos, 6.5f, 1.4f); yield return new WaitForSeconds(.3f); hud.FadeTo = 0; yield return new WaitForSeconds(.5f);
            yield return Talk(R1[2]); GameObject g; var l = Leht("MIDA RUUDI SAAKS TEHA?", out g); yield return Talk(R1[3]); yield return ValiKaart(l, new[] { "JOOKSEB ÄRA", "PALUB VABANDUST", "ON VAIT" }, new[] { "💨", "🤝", "🤐" }, 1, -70, new Vector2(430, 420), x => Talk(R1[4]), "s1_valik", 44); yield return Talk(Kiida()); Sulge(g); yield return Talk(R1[5], R1[6]);
            // müür puhtaks: hõõru
            R1 = read["S1d"]; int laike = Mathf.Clamp(Fookus.Pikkus(1, 3), 1, 3); l = Leht("PESE MÜÜR PUHTAKS", out g); var muur = OppeUi.Box(l, "müür", U.Hex("#b9b29c")); OppeUi.At(muur.rectTransform, MID, new Vector2(0, -70), new Vector2(1280, 560)); for (int y = 0; y < 5; y++) for (int x = 0; x < 9; x++) { var b = OppeUi.Box(muur.transform, "kivi", Color.Lerp(U.Hex("#cfc8b2"), U.Hex("#a39c86"), U.Hash(x, y, 3))); OppeUi.At(b.rectTransform, MID, new Vector2((x - 4) * 146 + (y % 2) * 40 - 20, (y - 2) * 108), new Vector2(138, 100)); b.raycastTarget = false; }
            var lv = new List<CanvasGroup>(); var vc = new[] { U.Hex("#d8302a"), U.Hex("#2f63c8"), U.Hex("#2f9e4f") }; for (int i = 0; i < laike; i++) { var r = OppeUi.Rt(muur.transform, "laik"); OppeUi.At(r, MID, new Vector2((i - (laike - 1) * .5f) * 400, 0), new Vector2(360, 420)); lv.Add(r.gameObject.AddComponent<CanvasGroup>()); for (int k = 0; k < 7; k++) { var s = OppeUi.Ring(r, "värv", vc[(i + k % 2) % 3]); OppeUi.At(s.rectTransform, MID, new Vector2((U.Hash(i, k, 7) - .5f) * 240, (U.Hash(i, k, 8) - .5f) * 300), Vector2.one * (90 + 90 * U.Hash(i, k, 9))); s.raycastTarget = false; } }
            var hr = muur.gameObject.AddComponent<Hooru>(); var ks = OppeUi.Box(l, "käsn", U.Hex("#ffd84a")); ks.raycastTarget = false; yield return Talk(R1[0]); float vaja = 2600; ShotReq = "s1_pesu"; while (hr.Kokku < vaja * laike) { if (Auto) hr.Lisa(new Vector2(60, 70)); int kohal = Mathf.Min(laike - 1, (int)(hr.Kokku / vaja)); for (int i = 0; i < laike; i++) lv[i].alpha = 1 - Mathf.Clamp01(hr.Kokku / vaja - i); OppeUi.At(ks.rectTransform, MID, new Vector2((kohal - (laike - 1) * .5f) * 400 + Mathf.Sin(hr.Kokku * .012f) * 130, -70 + Mathf.Cos(hr.Kokku * .007f) * 150), new Vector2(170, 120)); yield return null; } Destroy(sodi); Sfx.I.Play("chime", .9f); yield return new WaitForSeconds(.3f); Sulge(g);
            yield return Talk(R1[1], R1[2], R1[3]); RuudiPilt(); CamRig.I.Shot(q => ruudiPilt.transform.GetChild(0).position + muurN * 5 + Vector3.up * .9f, q => ruudiPilt.transform.GetChild(0).position + Vector3.up * .6f, 46); StartCoroutine(Konfetid(ruudiPilt.transform.GetChild(0).position + muurN * .8f + Vector3.up)); yield return new WaitForSeconds(.5f); ShotReq = "s1_pilt"; yield return new WaitForSeconds(Auto ? .3f : 2); yield return Kohtu("kustav"); yield return Talk(R1[4], R1[5], R1[6]); P("saladus", 1); P("sal_t", G("tahti")); KeldriUks(); naita = null; Tagasi();
            yield return Avastus("linnus");
        }

        // ---------- Avastuste raamat ----------
        class Ava { public string Id, Kleebis, E, Tegevus; public List<string> Fakt; } readonly List<Ava> avad = new List<Ava>(); string uusKleebis; RectTransform raamatNupp; Plaat raamatPl;
        static readonly Dictionary<string, string> AVA_E = new Dictionary<string, string> { { "linnus", "🏰" }, { "vallikraav", "🌊" }, { "kivilovid", "🦁" }, { "raekoja_kell", "🔔" }, { "vaekoda", "⚖️" }, { "muda", "🛁" }, { "oravad", "🐿️" }, { "kajakas", "🐦" }, { "tahed_taevas", "⭐" }, { "tamm", "🌳" }, { "tuuleveskid", "🌾" }, { "kraater", "☄️" }, { "pank", "🪨" }, { "tuletorn", "💡" }, { "hylged", "🦭" }, { "kadakas", "🌲" } };
        static readonly Dictionary<string, string> AVA_PALVE = new Dictionary<string, string> { { "tornikell", "raekoja_kell" }, { "kaal", "vaekoda" }, { "oravad", "oravad" }, { "peidetud_tahed", "vallikraav" }, { "kiik", "muda" }, { "turg_myyk", "kajakas" } };
        void AvastusedAlgus()
        {
            var j = OJson.Parse(Resources.Load<TextAsset>("Kures/lugu_avastused").text); uusKleebis = OJson.S(OJson.O(j, "uus_kleebis"), "voti"); foreach (var a in OJson.L(j, "avastused")) { var v = new Ava { Id = OJson.S(a, "id"), Kleebis = OJson.S(a, "kleebis"), Fakt = OJson.L(a, "fakt").Select(x => x is string ? (string)x : OJson.S(x, "voti")).ToList() }; var t = OJson.L(a, "tegevus"); v.Tegevus = t != null && t.Count > 0 ? (t[0] is string ? (string)t[0] : OJson.S(t[0], "voti")) : OJson.S(OJson.O(a, "tegevus"), "voti"); string e; AVA_E.TryGetValue(v.Id, out e); v.E = e ?? "🔍"; avad.Add(v); } RaamatuNupp();
        }
        void RaamatuNupp()
        {
            if (raamatPl == null) { raamatPl = OppeUi.TeePlaat(hud.Play, "avastuste_raamat", OppeUi.KuldHele, OppeUi.Kuld, OppeUi.KuldTume, 8, false, () => { if (!raamatLahti && lehtJutt == null && !raagib) StartCoroutine(AvaRaamat()); }); OppeUi.At(raamatPl.Root, new Vector2(0, 1), new Vector2(92, -296), new Vector2(118, 118)); var im = OppeUi.Raw(raamatPl.Sisu, OppeUi.Emoji("📖") ?? OppeUi.Emoji("🔍"), new Vector2(84, 84)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(84, 84)); }
            raamatPl.Root.gameObject.SetActive(Hulk("avastused").Count > 0);
        }
        bool raamatLahti;
        /// uus kleebis: pilt lendab sisse, kaks fakti, üks väike tegevus
        IEnumerator Avastus(string id)
        {
            var a = avad.Find(x => x.Id == id); if (a == null || Hulk("avastused").Contains(id)) yield break; HulgaLisa("avastused", id); GameObject g; var l = Leht(a.Kleebis, out g); var ring = OppeUi.Ring(l, "kleebis", OppeUi.KuldHele); OppeUi.At(ring.rectTransform, MID, new Vector2(0, 30), new Vector2(390, 390)); var r2 = OppeUi.Ring(ring.transform, "sees", OppeUi.Kivi); OppeUi.Place(r2.rectTransform, .05f, .05f, .95f, .95f); var im = OppeUi.Raw(r2.transform, OppeUi.Emoji(a.E), new Vector2(250, 250)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(250, 250)); Sfx.I.Play("chime", 1);
            float t = 0; while (t < .5f) { t += Time.deltaTime; ring.rectTransform.localScale = Vector3.one * U.EaseOutBack(Mathf.Clamp01(t / .5f)); yield return null; } yield return Talk(uusKleebis); yield return Pilt("ava_" + id); yield return Talk(a.Fakt.ToArray()); bool tehtud = false; if (!string.IsNullOrEmpty(a.Tegevus)) { var pl = Suur(l, "PROOVI!", new Vector2(0, -300), new Vector2(440, 130), () => tehtud = true); yield return Talk(a.Tegevus); yield return Oota(() => tehtud, .3f, () => tehtud = true); Destroy(pl.Root.gameObject); Sfx.I.Play("plumps", .8f); t = 0; while (t < 1) { t += Time.deltaTime; im.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 22) * 16 * (1 - t)); im.rectTransform.localScale = Vector3.one * (1 + .25f * Mathf.Sin(t * Mathf.PI)); yield return null; } }
            bool ok = false; Suur(l, "RAAMATUSSE", new Vector2(0, -300), new Vector2(500, 130), () => ok = true); yield return Oota(() => ok, .3f, () => ok = true); Sulge(g); RaamatuNupp();
        }
        IEnumerator AvaRaamat()
        {
            raamatLahti = true; GameObject g; var l = Leht("AVASTUSTE RAAMAT", out g); var on = Hulk("avastused"); bool kinni = false; for (int i = 0; i < avad.Count; i++) { var a = avad[i]; bool s = on.Contains(a.Id); var k = Kaart(l, s ? a.Kleebis : "", s ? a.E : null, new Vector2((i % 8 - 3.5f) * 184, 110 - i / 8 * 250), new Vector2(172, 232), () => { if (s && !raagib) StartCoroutine(Talk(a.Fakt.ToArray())); }, 25); if (!s) { var q = OppeUi.Txt(k.Sisu, "?", 110, new Color(.29f, .17f, .09f, .22f)); OppeUi.Place(q.rectTransform, 0, 0, 1, 1); } }
            Suur(l, "KINNI", new Vector2(0, -350), new Vector2(360, 110), () => kinni = true); while (!kinni) yield return null; Sulge(g); raamatLahti = false;
        }
        IEnumerator AvastusPalvest(string id) { string a; if (AVA_PALVE.TryGetValue(id, out a)) yield return Avastus(a); }
    }
}
