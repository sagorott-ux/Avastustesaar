// Retked Saaremaale (O-297): pärast linnuse saladust 7 retke järjest – Loode tammik, Angla, Kaali, Panga, Sõrve, Vilsandi, Abruka.
// Iga retk: Saaremaa kaart (OSM saarte piirjooned) → sõit (jalgsi, rattaga, lohega, paadiga) → väike eraldi stseen kõrgel (nagu kelder, linn jääb alles)
// → olend on tundes, uus rahunemisviis, ülesandeid keskendumise järgi (Fookus.Pikkus) → leid (materjal ehitamiseks) ja kleebis.
// Laused ja hääled: Resources/Kures/lugu_retked.json, Voice/index_retked. Kella ega kaotust pole, vale vastus = sõbralik vihje. Robot: -seq kuresretked (kõik 7 järjest).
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
        class RetkA { public string Id, Koht, Soiduk; public List<string> R; }
        readonly List<RetkA> retked = new List<RetkA>(); public bool RetkRobot; GameObject retkJuur; bool retkOhtu;
        static readonly Dictionary<string, Vector2> RETK_LL = new Dictionary<string, Vector2> { { "kodu", new Vector2(22.485f, 58.252f) }, { "tammik", new Vector2(22.43f, 58.266f) }, { "angla", new Vector2(22.704f, 58.526f) }, { "kaali", new Vector2(22.669f, 58.373f) }, { "panga", new Vector2(22.287f, 58.567f) }, { "sorve", new Vector2(22.058f, 57.914f) }, { "vilsandi", new Vector2(21.84f, 58.383f) }, { "abruka", new Vector2(22.52f, 58.15f) } };
        static readonly Dictionary<string, string> RETK_E = new Dictionary<string, string> { { "tammik", "🌳" }, { "angla", "🌬️" }, { "kaali", "☄️" }, { "panga", "🪨" }, { "sorve", "💡" }, { "vilsandi", "🦭" }, { "abruka", "🐉" } };
        static readonly Dictionary<string, string> SOIT_E = new Dictionary<string, string> { { "jalgsi", "🚶" }, { "rattaga", "🚲" }, { "lohega", "🐉" }, { "paadiga", "🛶" } };
        // leid: materjal, kogus, pilt
        static readonly Dictionary<string, string[]> RETK_LEID = new Dictionary<string, string[]> { { "tammik", new[] { "puit", "4", "🌰" } }, { "angla", new[] { "puit", "6", "🌾" } }, { "kaali", new[] { "klaas", "3", "☄️" } }, { "panga", new[] { "kivi", "6", "🐚" } }, { "sorve", new[] { "klaas", "4", "💎" } }, { "vilsandi", new[] { "katusekivi", "4", "🐚" } }, { "abruka", new[] { "", "0", "🪶" } } };

        List<RetkA> Retked()
        {
            if (retked.Count > 0) return retked; var ta = Resources.Load<TextAsset>("Kures/lugu_retked"); if (ta == null) return retked; var j = OJson.Parse(ta.text);
            foreach (var r in OJson.L(j, "retked")) retked.Add(new RetkA { Id = OJson.S(r, "id"), Koht = OJson.S(r, "koht"), Soiduk = OJson.S(r, "soiduk"), R = OJson.L(r, "read").Select(x => OJson.S(x, "voti")).ToList() }); return retked;
        }
        /// järgmine retk on lahti: saladus läbi, 4 uut tähte eelmisest; Abruka alles 8 loetud raamatu järel (lohe järk 4)
        bool RetkValmis()
        {
            if (!RetkRobot) return false; // O-300: Saaremaa retked välja (Ott 05.12), robot kuresretked jääb raamistiku kontrolliks
            int n = G("retked"); if (G("saladus") < 5 || n < 1 || n > Retked().Count) return false; if (RetkRobot) return true;
            return G("tahti") >= G("retk_t", G("sal_t")) + 4 && (Retked()[n - 1].Id != "abruka" || G("raamatuid") >= 8);
        }

        IEnumerator Retk(int i)
        {
            var r = Retked()[i]; float t0 = Time.time; kokku = oige = pausid = 0; palveKaib = true; retkUl = 0; yield return RetkeKaart(i);
            hud.FadeTo = 1; yield return new WaitForSeconds(.7f);
            var kp0 = K.transform.position; float ky0 = K.Yaw; var g0 = K.Ground; var w0 = K.Walkable; var f0 = K.Fence; bool sab = loheSabas; loheSabas = false; var lo = hahmud["lohe"]; var lp0 = lo.Pos; if (Ber != null) Ber.gameObject.SetActive(false);
            var o = new Vector3(Mathf.Round(kp0.x), 330, Mathf.Round(kp0.z)); K.Ground = q => o.y; K.Walkable = q => U.Flat(q - o).magnitude < 40; K.Fence = null; 
            retkJuur = new GameObject("retk_" + r.Id); retkJuur.transform.SetParent(transform, false); retkOhtu = r.Id == "sorve";
            if (r.Id == "tammik") yield return Tammik(o, r.R); else if (r.Id == "angla") yield return Angla(o, r.R); else if (r.Id == "kaali") yield return Kaali(o, r.R); else if (r.Id == "panga") yield return Panga(o, r.R); else if (r.Id == "sorve") yield return Sorve(o, r.R); else if (r.Id == "vilsandi") yield return Vilsandi(o, r.R); else yield return Abruka(o, r.R);
            yield return RetkeLeid(r); Mark("retk_" + r.Id);
            hud.FadeTo = 1; yield return new WaitForSeconds(.7f); retkOhtu = false; Destroy(retkJuur); retkJuur = null; K.enabled = true; K.Ground = g0; K.Walkable = w0; K.Fence = f0; K.Teleport(kp0, ky0);
            if (lo.C != null) { lo.C.enabled = true; lo.C.Ground = q => H(q); } else lo.L.enabled = true; lo.Teleport(lp0, 0); if (Ber != null) { Ber.gameObject.SetActive(true); Ber.Teleport(On(kp0 - K.transform.forward * 1.6f)); } loheSabas = sab; Tagasi(); yield return Laeb(); hud.FadeTo = 0;
            yield return RetkeKleebis(r); Fookus.Lopp("retk_" + r.Id, retkUl, kokku, oige, pausid, Time.time - t0, 3, 6); palveKaib = false; HulgaLisa("retked_tehtud", r.Id); P("retked", i + 2); P("retk_t", G("tahti")); SeisuRiba();
        }
        int retkUl;

        // ---------- Saaremaa kaart ja sõit ----------
        static Texture2D saarKaart;
        Vector2 KaardiXY(string id, Vector2 suur) { var ll = RETK_LL[id]; float u = (ll.x - 21.72f) / 1.70f, v = (58.68f - ll.y) / .80f; return new Vector2((u - .5f) * suur.x, (.5f - v) * suur.y); }
        IEnumerator RetkeKaart(int i)
        {
            var r = Retked()[i]; GameObject g; var l = Leht(r.Koht, out g); if (saarKaart == null) saarKaart = Resources.Load<Texture2D>("Kures/saaremaa"); var suur = new Vector2(740, 662); var kr = OppeUi.Rt(l, "saaremaa"); OppeUi.At(kr, MID, new Vector2(-150, -95), suur);
            if (saarKaart != null) { var im = OppeUi.Raw(kr, saarKaart, suur); OppeUi.Place(im.rectTransform, 0, 0, 1, 1); }
            var tehtud = Hulk("retked_tehtud"); RectTransform siht = null;
            for (int j = 0; j < Retked().Count; j++)
            {
                var q = Retked()[j]; var p = KaardiXY(q.Id, suur); string e; RETK_E.TryGetValue(q.Id, out e);
                if (j == i) { var ring = OppeUi.Ring(kr, "siht", OppeUi.KuldHele); OppeUi.At(ring.rectTransform, MID, p, new Vector2(124, 124)); ring.raycastTarget = false; var im = OppeUi.Raw(ring.transform, OppeUi.Emoji(e), new Vector2(92, 92)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(92, 92)); siht = ring.rectTransform; }
                else if (tehtud.Contains(q.Id)) { var im = OppeUi.Raw(kr, OppeUi.Emoji("⭐"), new Vector2(58, 58)); OppeUi.At(im.rectTransform, MID, p, new Vector2(58, 58)); }
                else { var d = OppeUi.Ring(kr, "lukus", new Color(.36f, .27f, .18f, .55f)); OppeUi.At(d.rectTransform, MID, p, new Vector2(30, 30)); d.raycastTarget = false; }
            }
            var kodu = OppeUi.Raw(kr, OppeUi.Emoji("🏠"), new Vector2(64, 64)); OppeUi.At(kodu.rectTransform, MID, KaardiXY("kodu", suur), new Vector2(64, 64));
            string se; SOIT_E.TryGetValue(r.Soiduk ?? "", out se); var sE = OppeUi.Raw(l, OppeUi.Emoji(se ?? "🚶"), new Vector2(170, 170)); OppeUi.At(sE.rectTransform, MID, new Vector2(530, 40), new Vector2(170, 170));
            bool ok = false; var nupp = Suur(l, "LÄHME!", new Vector2(530, -190), new Vector2(400, 150), () => ok = true); yield return Pilt("r_kaart_" + r.Id); float t = 0;
            while (!ok) { t += Time.deltaTime; if (siht != null) siht.localScale = Vector3.one * (1 + Mathf.Sin(t * 4) * .12f); nupp.Root.localScale = Vector3.one * (1 + Mathf.Sin(t * 5) * .04f); if (Auto && t > .5f) ok = true; yield return null; }
            Destroy(nupp.Root.gameObject); Sfx.I.Play("tip", .5f);
            // sõit: sõiduk liigub kodust sihini kaarega
            var sv = OppeUi.Raw(kr, OppeUi.Emoji(se ?? "🚶"), new Vector2(96, 96)); var a = KaardiXY("kodu", suur); var b = KaardiXY(r.Id, suur); var c = (a + b) * .5f + new Vector2(-(b - a).y, (b - a).x).normalized * Mathf.Min(120, (b - a).magnitude * .35f); float T = Auto ? .4f : 2.6f; t = 0; int samm = 0;
            while (t < T) { t += Time.deltaTime; float k = U.Smooth(Mathf.Clamp01(t / T)); var p = Vector2.Lerp(Vector2.Lerp(a, c, k), Vector2.Lerp(c, b, k), k); OppeUi.At(sv.rectTransform, MID, p + Vector2.up * Mathf.Abs(Mathf.Sin(t * 9)) * 10, new Vector2(96, 96)); if ((int)(t * 3) > samm) { samm++; Sfx.I.Play("plumps", .3f, 1.3f); } yield return null; }
            yield return new WaitForSeconds(Auto ? .1f : .4f); Sulge(g);
        }

        // ---------- olend: keha, silmad, suu ja kulmud (tuju: -1 pahane, 0 kurb/hirmul, 1 rõõmus) ----------
        class Olend { public GameObject G; public Transform Anim; public GameObject Naer, Mure; public Transform KV, KP; public int Tuju; public bool Rak, Holjub, Varis; public float S; public Light Kuma; }
        Olend TeeOlend(string id, Vector3 p, float yaw, float s, Vector3 nagu, System.Action<KB> keha)
        {
            var o = new Olend { S = s }; o.G = new GameObject("olend_" + id); o.G.transform.SetParent(retkJuur.transform, false); o.G.transform.position = p; o.G.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var an = new GameObject("anim"); an.transform.SetParent(o.G.transform, false); o.Anim = an.transform; System.Action<GameObject> sisse = x => { x.transform.SetParent(an.transform, false); x.transform.localPosition = Vector3.zero; x.transform.localRotation = Quaternion.identity; };
            sisse(Part(id + "_keha", p, 0, keha));
            sisse(Part(id + "_silmad", p, 0, b => { foreach (var x in new[] { -1f, 1f }) { b.Ball(nagu + new Vector3(x * .2f, .06f, 0) * s, new Vector3(.14f, .16f, .07f) * s, 8, KC.Vaht); b.Ball(nagu + new Vector3(x * .19f, .05f, .055f) * s, new Vector3(.075f, .09f, .035f) * s, 7, KC.Must); b.Ball(nagu + new Vector3(x * .17f, .09f, .085f) * s, new Vector3(.025f, .025f, .012f) * s, 5, KC.Vaht); } }));
            System.Func<float, System.Action<KB>> suu = kaar => b => { for (int k = 0; k < 6; k++) { float x = -.15f + k * .06f; b.Ball(nagu + new Vector3(x, -.17f + kaar * (x * x * 6 - .045f), .03f) * s, new Vector3(.035f, .03f, .02f) * s, 5, KC.Must); } };
            o.Naer = Part(id + "_naer", p, 0, suu(1)); sisse(o.Naer); o.Mure = Part(id + "_mure", p, 0, suu(-1)); sisse(o.Mure);
            System.Func<float, Transform> kulm = x => { var k = Part(id + "_kulm", p, 0, b => Lohesaar.Beam(b, new Vector3(-.09f, 0, 0) * s, new Vector3(.09f, 0, 0) * s, .022f * s, KC.Must)); sisse(k); k.transform.localPosition = nagu + new Vector3(x * .2f, .26f, .02f) * s; return k.transform; };
            o.KV = kulm(-1); o.KP = kulm(1); Tuju(o, 0); StartCoroutine(OlendElu(o)); return o;
        }
        void Tuju(Olend o, int t)
        {
            o.Tuju = t; o.Naer.SetActive(t > 0); o.Mure.SetActive(t <= 0); float a = t < 0 ? -22 : t == 0 ? 18 : 0; o.KV.localRotation = Quaternion.Euler(0, 0, a); o.KP.localRotation = Quaternion.Euler(0, 0, -a);
            kulmY[o] = t > 0 ? .3f : .26f; // kulmude kõrgus: OlendElu
        }
        readonly Dictionary<Olend, float> kulmY = new Dictionary<Olend, float>();
        IEnumerator OlendElu(Olend o)
        {
            float t = Random.value * 5; var kv0 = o.KV.localPosition; var kp0 = o.KP.localPosition; float ny = kv0.y - .26f * o.S;
            while (o.G != null)
            {
                t += Time.deltaTime; float sq = o.Rak ? 1 + Mathf.Sin(t * 15) * .05f : 1 + Mathf.Sin(t * 2.2f) * .025f; if (o.Tuju > 0) sq += Mathf.Max(0, Mathf.Sin(t * 5)) * .05f; o.Anim.localScale = new Vector3(1 / Mathf.Sqrt(sq), sq, 1 / Mathf.Sqrt(sq));
                var p = Vector3.zero; if (o.Holjub) p.y = .35f + Mathf.Sin(t * 1.6f) * .15f; if (o.Varis && o.Tuju <= 0) p.x = Mathf.Sin(t * 40) * .02f; if (o.Tuju < 0) p.y += Mathf.Abs(Mathf.Sin(t * 7)) * .06f; o.Anim.localPosition = p;
                float ky; if (!kulmY.TryGetValue(o, out ky)) ky = .26f; o.KV.localPosition = new Vector3(kv0.x, ny + ky * o.S, kv0.z); o.KP.localPosition = new Vector3(kp0.x, ny + ky * o.S, kp0.z);
                if (o.Kuma != null) o.Kuma.intensity = Mathf.MoveTowards(o.Kuma.intensity, o.Tuju > 0 ? 3.5f : 0, Time.deltaTime * 2); yield return null;
            }
            kulmY.Remove(o);
        }
        IEnumerator OTalk(Olend o, params string[] l) { if (o != null) { o.G.transform.rotation = Quaternion.Euler(0, U.Yaw(U.Flat(K.transform.position - o.G.transform.position)), 0); o.Rak = true; } yield return Talk(l); if (o != null) o.Rak = false; }

        // ---------- stseeni abid ----------
        GameObject RPart(string nm, Vector3 at, float yaw, System.Action<KB> make) { var g = Part(nm, at, yaw, make); g.transform.SetParent(retkJuur.transform, true); return g; }
        void Maa(Vector3 o, KC kc, KC kauge)
        {
            RPart("maa", o, 0, b => { b.Quad(new Vector3(-45, 0, -45), new Vector3(-45, 0, 45), new Vector3(45, 0, 45), new Vector3(45, 0, -45), kc, 3); });
            RPart("maa_kauge", o, 0, b => { foreach (var q in new[] { new Vector4(-400, -400, 400, -45), new Vector4(-400, 45, 400, 400), new Vector4(-400, -45, -45, 45), new Vector4(45, -45, 400, 45) }) b.Quad(new Vector3(q.x, -.04f, q.y), new Vector3(q.x, -.04f, q.w), new Vector3(q.z, -.04f, q.w), new Vector3(q.z, -.04f, q.y), kauge, 25); });
        }
        void Meri(Vector3 c, float r)
        {
            var m = new Mesh { name = "retk_meri" }; int N = 8; var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++) { var q = new Vector3(-r + 2 * r * x / N, 0, -r + 2 * r * y / N); v.Add(q); uv.Add(new Vector2((c.x + q.x) / 8, (c.z + q.z) / 8)); }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { int k = y * (N + 1) + x; t.Add(k); t.Add(k + N + 1); t.Add(k + 1); t.Add(k + 1); t.Add(k + N + 1); t.Add(k + N + 2); }
            m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, uv); m.RecalculateNormals(); m.RecalculateBounds(); var g = new GameObject("meri"); g.transform.SetParent(retkJuur.transform, false); g.transform.position = c; g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>();
            if (meriM == null) { meriM = Mats.Water(new Color(.2f, .5f, .64f, .93f)); meriM.name = "retk_meri"; } mr.sharedMaterial = meriM; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static Material meriM, uduM;
        IEnumerator Kaamerasse(List<GameObject> l) { while (retkJuur != null) { var c = CamRig.I.Cam.transform.position; foreach (var g in l) if (g != null) g.transform.rotation = Quaternion.LookRotation(g.transform.position - c); yield return null; } }
        void Puud(Vector3 o, int n, float r0, float r1, int kind, float s0, float s1, int seed, System.Func<Vector3, bool> keeld = null, System.Func<Vector3, float> yy = null)
        {
            RPart("puud", o, 0, b => { for (int i = 0; i < n; i++) { float a = U.Hash(i, seed, 1) * Mathf.PI * 2, r = Mathf.Lerp(r0, r1, U.Hash(i, seed, 2)); var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); if (keeld != null && keeld(p)) continue; if (yy != null) p.y = yy(p); Klotsid.Puu(b, p, kind, Mathf.Lerp(s0, s1, U.Hash(i, seed, 3))); } });
        }
        /// ellipsoidi pind (saar, säär): kõrgus punktis p (c ja r ellipsoidi kese ja raadiused, kõik o suhtes)
        static float Ell(Vector3 p, Vector3 c, Vector3 r) { float dx = (p.x - c.x) / r.x, dz = (p.z - c.z) / r.z, k = 1 - dx * dx - dz * dz; return k <= 0 ? -99 : c.y + r.y * Mathf.Sqrt(k); }
        void Vaade(Vector3 kaamera, Vector3 siht, float fov = 52) { var c = kaamera; var s = siht; CamRig.I.Shot(q => c, q => s, fov); }
        void Seisa(Vector3 p, Vector3 vaata) { K.enabled = true; K.Teleport(p, U.Yaw(U.Flat(vaata - p))); }
        IEnumerator Kohale(Vector3 p, Vector3 vaata) { bool kohal = false; K.GoTo(p, 2.2f, () => kohal = true); float t = 0; while (!kohal && t < 6) { t += Time.deltaTime; yield return null; } K.Teleport(p, U.Yaw(U.Flat(vaata - p))); }
        IEnumerator Avane(string pilt) { yield return new WaitForSeconds(.3f); hud.FadeTo = 0; yield return new WaitForSeconds(.5f); if (pilt != null) yield return Pilt(pilt); }
        IEnumerator Hingame(int n) { var ring = HingaRing(); var R8 = read["K8"]; for (int b = 0; b < n; b++) { yield return Talk(R8[6]); yield return Ring(ring, .5f, 1.4f, Auto ? .3f : 2.2f); yield return Talk(R8[7]); yield return Ring(ring, 1.4f, .5f, Auto ? .3f : 2.6f); } Destroy(ring.gameObject); }
        RectTransform Riba(string nm) { var r = OppeUi.Rt(hud.Play, nm); OppeUi.At(r, new Vector2(.5f, 0), new Vector2(0, 200), new Vector2(1500, 300)); return r; }

        /// puuduta kõiki 3D-kohti (kuldsed ringid kohtade kohal); peidus = nähtamatu, kuni 9 s pole leitud – siis üks hakkab helendama
        IEnumerator Puuduta(IList<Vector3> w, string emo, System.Func<int, int, IEnumerator> tehtud, bool peidus = false, string pilt = null)
        {
            var juur = (RectTransform)hud.Play; var ms = new Plaat[w.Count]; var cg = new CanvasGroup[w.Count]; int jarg = -1, n = 0; var v = new bool[w.Count];
            for (int i = 0; i < w.Count; i++) { int q = i; ms[i] = OppeUi.TeePlaat(juur, "koht" + i, OppeUi.Kuld, OppeUi.KuldHele, OppeUi.KuldTume, 10, true, () => { if (!v[q] && !raagib && jarg < 0) { v[q] = true; jarg = q; } }); OppeUi.At(ms[i].Root, MID, Vector2.zero, new Vector2(150, 150)); if (emo != null) { var im = OppeUi.Raw(ms[i].Sisu, OppeUi.Emoji(emo), new Vector2(96, 96)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(96, 96)); } cg[i] = ms[i].Root.gameObject.AddComponent<CanvasGroup>(); cg[i].alpha = peidus ? .02f : 1; }
            float t = 0, tyhi = 0; bool pildil = pilt == null;
            while (n < w.Count)
            {
                float dt = Time.deltaTime; t += dt; tyhi += dt; for (int i = 0; i < w.Count; i++) if (ms[i] != null) { var sp = Ekraanil(juur, w[i]); ms[i].Root.localPosition = new Vector3(sp.x, sp.y, 0); if (!peidus) ms[i].Root.localScale = Vector3.one * (1 + Mathf.Sin(t * 4 + i) * .07f); }
                if (peidus && tyhi > 9) { int k = System.Array.IndexOf(v, false); if (k >= 0) cg[k].alpha = Mathf.Min(.85f, cg[k].alpha + dt * .6f); }
                if (!pildil && t > .3f) { pildil = true; yield return Pilt(pilt); }
                if (Auto && t > .45f && jarg < 0 && !raagib) { t = 0; int k = System.Array.IndexOf(v, false); if (k >= 0) { v[k] = true; jarg = k; } }
                if (jarg >= 0) { int q = jarg; n++; tyhi = 0; Sfx.I.Play("chime", .7f, 1 + n * .06f); Destroy(ms[q].Root.gameObject); ms[q] = null; if (tehtud != null) yield return tehtud(q, n); jarg = -1; }
                yield return null;
            }
        }
        /// mitu? – numbrikaardid all ribal
        IEnumerator MituOn(int n, string kysimus, string pilt)
        {
            var rb = Riba("mitu"); var val = Valikud(n, Fookus.Kergem ? 2 : 3).OrderBy(x => x).ToList(); if (kysimus != null) yield return Talk(kysimus); yield return ValiKaart(rb, val.Select(x => x.ToString()).ToList(), null, val.IndexOf(n), 0, new Vector2(220, 180), x => Talk(kysimus ?? Kiida()), pilt, 110, k => Arv(val[k])); retkUl++; yield return Talk(Kiida()); Destroy(rb.gameObject);
        }
        IEnumerator LoeViieni()
        {
            GameObject g; var l = Leht("LOEME VIIENI", out g); var ring = OppeUi.Rt(l, "ring"); OppeUi.At(ring, MID, new Vector2(0, 70), new Vector2(330, 330)); var ra = OppeUi.Ring(ring, "äär", new Color(.47f, .78f, .94f, .9f)); OppeUi.Place(ra.rectTransform, 0, 0, 1, 1); var rs = OppeUi.Ring(ring, "sisu", new Color(.82f, .93f, 1, .85f)); OppeUi.Place(rs.rectTransform, .09f, .09f, .91f, .91f); ra.raycastTarget = rs.raycastTarget = false; ring.localScale = Vector3.one * .5f;
            var nr = new Plaat[5]; int jarg = 0; for (int i = 0; i < 5; i++) { int q = i; nr[i] = Kaart(l, (i + 1).ToString(), null, new Vector2((i - 2) * 250, -270), new Vector2(210, 190), () => { if (q == jarg && !raagib) jarg++; else if (q != jarg) StartCoroutine(Raputa(nr[q].Root)); }, 110); }
            for (int i = 0; i < 5; i++) { Kuma(nr[i], true); yield return Oota(() => jarg > i, .4f, () => jarg = i + 1); Kuma(nr[i], false); Arv(i + 1); var lo = nr[i].Root.GetComponentInChildren<Text>(); if (lo != null) lo.color = OppeUi.KuldTume; yield return Ring(ring, .5f + i * .2f, .7f + i * .2f, Auto ? .15f : 1.1f); }
            yield return Ring(ring, 1.5f, .6f, Auto ? .2f : 2.2f); Sulge(g); retkUl++;
        }
        /// lohe selga ja lend punktist a punkti b (Klotsu istub seljas, kaamera kõrval)
        IEnumerator LoheLend(Vector3 a, Vector3 b, float kaar, float T, string jutt, string pilt)
        {
            var lo = hahmud["lohe"]; var lt = lo.gameObject.transform; var ls0 = lt.localScale; if (lo.C != null) lo.C.enabled = false; else lo.L.enabled = false; K.enabled = false; lt.localScale = ls0 * 6; if (lo.C != null && lo.C.A != null && lo.C.A.Len("Fly") > 0) lo.C.A.Play("Fly", .2f, true, .8f);
            if (jutt != null) StartCoroutine(Talk(jutt)); float t = 0; bool pt = false; T = Auto ? Mathf.Min(T, 2.5f) : T;
            while (t < T || raagib && t < T + 8)
            {
                t += Time.deltaTime; float k = U.Smooth(Mathf.Clamp01(t / T)); var p = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * kaar; var d = U.Flat(b - a).normalized; lt.position = p + Vector3.up * Mathf.Sin(Time.time * 5) * .15f; lt.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(-6 * Mathf.Cos(k * Mathf.PI), 0, Mathf.Sin(t * 1.3f) * 6);
                K.transform.position = lt.position + lt.rotation * new Vector3(0, 3.2f, -.4f); K.transform.rotation = lt.rotation; var cp = lt.position - d * 12 + Vector3.Cross(Vector3.up, d) * 6 + Vector3.up * 4; Vaade(cp, lt.position + Vector3.up * 2, 55); if (!pt && t > T * .4f && pilt != null) { pt = true; ShotReq = pilt; } yield return null;
            }
            lt.localScale = ls0; if (lo.C != null) { lo.C.enabled = true; lo.C.Ground = K.Ground; lo.Teleport(b, U.Yaw(U.Flat(b - a))); } else { lo.L.enabled = true; lo.Teleport(b, 0); }
        }

        // ---------- 1. Loode tammik: jäljed, Sammalmõmm, hingamine, sammal siledaks ----------
        static readonly string[] JALG_E = { "🦊", "🦔", "🦌" };
        IEnumerator Tammik(Vector3 o, List<string> R)
        {
            Maa(o, KC.Muru, KC.MuruTume); Puud(o, 26, 9, 34, 3, 1.4f, 2.1f, 11); Puud(o, 18, 36, 70, 3, 1.8f, 2.6f, 12); Puud(o, 10, 12, 30, 0, 1.2f, 1.7f, 13);
            RPart("lilled", o, 0, b => { for (int i = 0; i < 70; i++) { float x = (U.Hash(i, 4, 1) - .5f) * 24, z = (U.Hash(i, 4, 2) - .3f) * 20; if (Mathf.Abs(x) < 2.5f && z > -2 && z < 9) continue; b.Ball(new Vector3(x, .12f, z), new Vector3(.25f, .14f, .25f), 5, i % 3 == 0 ? KC.Leht : KC.LehtTume); } for (int i = 0; i < 14; i++) b.Ball(new Vector3((U.Hash(i, 5, 1) - .5f) * 16, .05f, (U.Hash(i, 5, 2) - .2f) * 14), new Vector3(.32f, .12f, .26f), 6, KC.Kivisein); });
            var kodu = o + new Vector3(.8f, 0, 6.5f); RPart("samblakodu", kodu, 0, b => { b.Ball(Vector3.zero, new Vector3(2.4f, .45f, 1.9f), 12, KC.MuruTume); b.Ball(new Vector3(-1.3f, .1f, 1), new Vector3(.9f, .7f, .8f), 8, KC.Kivisein); });
            int nt = Mathf.Clamp(Fookus.Pikkus(3, 6), 3, 6); var tutid = new List<GameObject>(); var tk = new List<Vector3>();
            for (int i = 0; i < nt; i++) { float a = -1.2f + i * 2.4f / Mathf.Max(1, nt - 1); var p = kodu + new Vector3(Mathf.Sin(a) * 1.6f, .32f, -Mathf.Cos(a) * 1.15f + .2f); tk.Add(p + Vector3.up * .25f); tutid.Add(RPart("tutt", p, i * 47, b => { for (int k = 0; k < 6; k++) Lohesaar.Beam(b, Vector3.zero, new Vector3(Mathf.Cos(k) * .3f, .35f + (k % 3) * .1f, Mathf.Sin(k * 1.7f) * .3f), .06f, k % 2 == 0 ? KC.KlotsRoh : KC.LehtTume); })); }
            var sm = TeeOlend("sammal", kodu + new Vector3(-.6f, .2f, .9f), 180, 1, new Vector3(0, .55f, .5f), b => { b.Ball(new Vector3(0, .5f, 0), new Vector3(.55f, .52f, .52f), 12, KC.KlotsRoh); for (int i = 0; i < 14; i++) { float a = i * 2.4f; b.Ball(new Vector3(Mathf.Cos(a) * .45f, .35f + (i % 5) * .13f, Mathf.Sin(a) * .42f), new Vector3(.16f, .12f, .16f), 6, i % 2 == 0 ? KC.LehtTume : KC.MuruTume); } b.Ball(new Vector3(0, 1.02f, 0), new Vector3(.4f, .17f, .4f), 10, KC.PuitTume); b.Cyl(new Vector3(0, 1.12f, 0), .04f, .14f, 6, KC.Koor, KC.Koor); });
            sm.G.SetActive(false); Seisa(o + new Vector3(0, 0, 1.5f), kodu); Vaade(o + new Vector3(3.5f, 2.4f, -4.5f), o + new Vector3(0, 1.4f, 4)); yield return Avane("r_tammik"); yield return Talk(R[0]);
            // jäljed: kelle omad?
            int nj = Mathf.Clamp(Fookus.Pikkus(1, 3), 1, 3); var jrk = new[] { 0, 1, 2 }.OrderBy(x => Random.value).ToList(); bool esim = true;
            for (int r = 0; r < nj; r++)
            {
                int loom = jrk[r]; var j0 = o + new Vector3(-2.2f + r * .3f, .02f, 2.6f + r * 1.2f); var jl = RPart("jaljed", j0, 70 + r * 25, b => Jaljed(b, loom)); Vaade(j0 + new Vector3(1.2f, 2.6f, -2.4f), j0 + new Vector3(.8f, 0, .3f), 48);
                var rb = Riba("jaljed"); var val = new List<int> { 0, 1, 2 }; if (Fookus.Kergem) val = new List<int> { loom, (loom + 1) % 3 }.OrderBy(x => x).ToList();
                if (esim) yield return Talk(R[1]); esim = false; yield return ValiKaart(rb, val.Select(x => "").ToList(), val.Select(x => JALG_E[x]).ToList(), val.IndexOf(loom), 0, new Vector2(230, 230), x => Talk(R[1]), r == 0 ? "r_jaljed" : null); retkUl++;
                var em = OppeUi.Raw(hud.Play, OppeUi.Emoji(JALG_E[loom]), new Vector2(260, 260)); OppeUi.At(em.rectTransform, MID, new Vector2(0, 120), new Vector2(260, 260)); yield return Talk(Kiida()); yield return new WaitForSeconds(Auto ? .1f : .6f); Destroy(em.gameObject); Destroy(rb.gameObject);
            }
            // Sammalmõmm on pahane – nimetame tunde ja hingame
            sm.G.SetActive(true); Tuju(sm, -1); Sfx.I.Play("plumps", .8f, .7f); Vaade(o + new Vector3(-2.6f, 1.9f, 1.2f), kodu + new Vector3(-.3f, .7f, .4f), 50); yield return new WaitForSeconds(.4f); ShotReq = "r_sammal"; yield return OTalk(sm, R[2]); yield return Talk(R[3]); yield return Talk(R[4]); yield return Hingame(2); Tuju(sm, 0); retkUl++;
            yield return OTalk(sm, R[5]); yield return Kohale(o + new Vector3(.4f, 0, 4.4f), kodu); Vaade(o + new Vector3(1.6f, 3.4f, 1.6f), kodu + Vector3.up * .3f, 52);
            yield return Puuduta(tk, "✋", (q, n) => Silu(tutid[q], n), false, "r_silu"); retkUl++;
            Tuju(sm, 1); Sfx.I.Play("chime", .9f, 1.1f); StartCoroutine(Konfetid(sm.G.transform.position + Vector3.up * 1.5f)); yield return OTalk(sm, R[6]);
        }
        IEnumerator Silu(GameObject t, int n) { Arv(n); float a = 0; var s0 = t.transform.localScale; while (a < 1) { a += Time.deltaTime * (Auto ? 6 : 2.5f); t.transform.localScale = new Vector3(s0.x * (1 + a * .5f), s0.y * (1 - a * .78f), s0.z * (1 + a * .5f)); yield return null; } }
        /// jäljed: 0 rebane (käpad ühes reas), 1 siil (väikesed näpujäljed), 2 metskits (kaheosaline sõrg)
        static void Jaljed(KB b, int loom)
        {
            for (int i = 0; i < 7; i++)
            {
                float z = i * (loom == 1 ? .32f : .62f), x = loom == 0 ? 0 : (i % 2 == 0 ? -.12f : .12f) * (loom == 1 ? .8f : 1.4f); var c = new Vector3(x, 0, z);
                if (loom == 0) { b.Ball(c, new Vector3(.08f, .012f, .1f), 6, KC.Must); for (int k = 0; k < 4; k++) b.Ball(c + new Vector3((k - 1.5f) * .045f, 0, .1f + (k == 1 || k == 2 ? .03f : 0)), new Vector3(.025f, .012f, .03f), 5, KC.Must); }
                else if (loom == 1) { b.Ball(c, new Vector3(.04f, .01f, .045f), 5, KC.Must); for (int k = 0; k < 5; k++) b.Ball(c + new Vector3((k - 2) * .022f, 0, .055f), new Vector3(.011f, .01f, .016f), 4, KC.Must); }
                else foreach (var s in new[] { -1f, 1f }) b.Ball(c + new Vector3(s * .035f, 0, 0), new Vector3(.03f, .012f, .085f), 6, KC.Must);
            }
        }

        // ---------- 2. Angla tuuleveskid: loendamine, loeme viieni, veski tuule poole ----------
        IEnumerator Angla(Vector3 o, List<string> R)
        {
            Maa(o, KC.MuruSoe, KC.MuruSoe); Puud(o, 12, 30, 70, 0, 1.3f, 2, 21); RPart("kiviaed", o, 0, b => { for (int i = 0; i < 60; i++) { float x = -30 + i, z = -6 + Mathf.Sin(i * .3f) * .4f; b.Ball(new Vector3(x, .25f, z), new Vector3(.55f, .45f, .5f), 6, i % 3 == 0 ? KC.Kai : KC.Kivisein); } });
            var vX = new[] { -12f, -6f, 0f, 6f, 12f }; var tiivad = new List<Transform>(); var korpus = new List<Transform>(); var tipp = new List<Vector3>();
            for (int i = 0; i < 5; i++) { var p = o + new Vector3(vX[i], 0, 9 + (i % 2) * 2.5f); bool hollandi = i == 4; Transform tv, kp; Veski(p, hollandi, out kp, out tv); korpus.Add(kp); tiivad.Add(tv); tipp.Add(p + Vector3.up * (hollandi ? 8.5f : 7.5f)); }
            var lipp = RPart("tuulelipp", o + new Vector3(3, 0, 4), 0, b => { b.Cyl(Vector3.zero, .05f, 3.4f, 6, KC.Puit, KC.Puit); }); var lipuR = RPart("lipp", o + new Vector3(3, 3.2f, 4), 0, b => { b.Tri(Vector3.zero, new Vector3(0, -.25f, .9f), new Vector3(0, -.5f, 0), KC.KlotsPun); b.Tri(new Vector3(0, -.5f, 0), new Vector3(0, -.25f, .9f), Vector3.zero, KC.KlotsPun); }).transform;
            float tuul = 30; bool[] kaib = { true, true, false, true, true }; // tuul puhub suunas „tuul“, tiivad (kere -z) vaatavad tuule poole
            for (int i = 0; i < 5; i++) korpus[i].rotation = Quaternion.Euler(0, i != 2 ? tuul : tuul + 90, 0);
            StartCoroutine(VeskidKaivad(tiivad, kaib, lipuR, () => tuul));
            var tk = TeeOlend("tuuleke", o + new Vector3(-1.6f, .6f, 6), 180, .8f, new Vector3(0, .5f, .42f), b => { b.Ball(new Vector3(0, .5f, 0), new Vector3(.45f, .45f, .42f), 12, KC.Pilv); b.Ball(new Vector3(-.3f, .75f, -.1f), new Vector3(.25f, .22f, .22f), 8, KC.Pilv); b.Ball(new Vector3(.32f, .7f, -.05f), new Vector3(.22f, .2f, .2f), 8, KC.Pilv); for (int i = 0; i < 6; i++) Lohesaar.Beam(b, new Vector3(Mathf.Sin(i * .9f) * .15f, .25f - i * .05f, -.3f - i * .22f), new Vector3(Mathf.Sin((i + 1) * .9f) * .15f, .2f - (i + 1) * .05f, -.3f - (i + 1) * .22f), .05f, i % 2 == 0 ? KC.KlotsSin : KC.KlotsPun); });
            tk.Holjub = true; tk.G.SetActive(false); Seisa(o + new Vector3(0, 0, -1), o + new Vector3(0, 0, 10)); Vaade(o + new Vector3(0, 3.2f, -9), o + new Vector3(0, 4, 10), 62); yield return Avane("r_angla"); yield return Talk(R[0]);
            yield return Puuduta(tipp, null, (q, n) => VeskiNr(tipp[q], n), false, "r_loe"); yield return MituOn(5, null, "r_mitu");
            tk.G.SetActive(true); Tuju(tk, -1); Vaade(o + new Vector3(1.8f, 2, 1.5f), tk.G.transform.position + Vector3.up * .6f, 50); ShotReq = "r_tuuleke"; yield return OTalk(tk, R[1]); yield return Talk(R[2]); yield return LoeViieni(); Tuju(tk, 0);
            // veski tuule poole: tuul keerab, laps keerab veskit nuppudega
            yield return Talk(R[3]); int nr = Mathf.Clamp(Fookus.Pikkus(1, 3), 1, 3); var kesk = korpus[2]; Vaade(o + new Vector3(4.5f, 3.4f, 1), kesk.position + Vector3.up * 3, 56);
            for (int r = 0; r < nr; r++)
            {
                if (r > 0) { kaib[2] = false; float uus = tuul + (r % 2 == 0 ? 90 : -90); float a = 0, t0 = tuul; while (a < 1) { a += Time.deltaTime * (Auto ? 4 : 1); tuul = Mathf.LerpAngle(t0, uus, U.Smooth(a)); for (int i = 0; i < 5; i++) if (i != 2) korpus[i].rotation = Quaternion.Euler(0, tuul, 0); yield return null; } }
                float y0 = kesk.eulerAngles.y; int samm = 0; bool val = false; var rb = Riba("keera"); var vas = Kaart(rb, "", "⬅️", new Vector2(-300, 0), new Vector2(240, 220), () => { if (!val) samm--; }); var par = Kaart(rb, "", "➡️", new Vector2(300, 0), new Vector2(240, 220), () => { if (!val) samm++; }); if (r == 0) yield return Pilt("r_keera"); float aeg = 0; int proov = 0;
                while (!val)
                {
                    aeg += Time.deltaTime; float siht = y0 + samm * 45; var y = Mathf.MoveTowardsAngle(kesk.eulerAngles.y, siht, Time.deltaTime * 140); kesk.rotation = Quaternion.Euler(0, y, 0);
                    float vahe = Mathf.Abs(Mathf.DeltaAngle(siht, tuul)); if (vahe < 5 && Mathf.Abs(Mathf.DeltaAngle(y, siht)) < 1) val = true;
                    if (Auto && aeg > .4f) { aeg = 0; float d = Mathf.DeltaAngle(siht, tuul); if (d > 1) samm++; else if (d < -1) samm--; proov++; }
                    yield return null;
                }
                kaib[2] = true; Vastus(true); Sfx.I.Play("chime", .9f); Destroy(rb.gameObject); retkUl++; yield return Talk(Kiida());
            }
            Tuju(tk, 1); StartCoroutine(Konfetid(tk.G.transform.position + Vector3.up)); Vaade(o + new Vector3(2.5f, 2.1f, 1.8f), tk.G.transform.position + Vector3.up * .6f, 52); yield return OTalk(tk, R[4], R[5]);
        }
        IEnumerator VeskiNr(Vector3 p, int n) { Arv(n); var t = OppeUi.Txt(hud.Play, n.ToString(), 120, OppeUi.Kuld); t.raycastTarget = false; var juur = (RectTransform)hud.Play; float a = 0; while (a < (Auto ? .2f : .9f)) { a += Time.deltaTime; var sp = Ekraanil(juur, p); OppeUi.At(t.rectTransform, MID, Vector2.zero, new Vector2(200, 160)); t.rectTransform.localPosition = new Vector3(sp.x, sp.y + 60 + a * 40, 0); yield return null; } StartCoroutine(Kao(t, 1.6f, p)); }
        IEnumerator Kao(Text t, float d, Vector3 p) { var juur = (RectTransform)hud.Play; float a = 0; while (a < d && t != null) { a += Time.deltaTime; var sp = Ekraanil(juur, p); t.rectTransform.localPosition = new Vector3(sp.x, sp.y + 96, 0); yield return null; } if (t != null) Destroy(t.gameObject); }
        IEnumerator VeskidKaivad(List<Transform> tiivad, bool[] kaib, Transform lipp, System.Func<float> tuul)
        {
            var kiirus = new float[tiivad.Count]; while (retkJuur != null) { for (int i = 0; i < tiivad.Count; i++) { if (tiivad[i] == null) continue; kiirus[i] = Mathf.MoveTowards(kiirus[i], kaib[i] ? 70 : 0, Time.deltaTime * 60); tiivad[i].Rotate(0, 0, -kiirus[i] * Time.deltaTime, Space.Self); } if (lipp != null) lipp.rotation = Quaternion.Euler(0, tuul() + Mathf.Sin(Time.time * 3) * 4, 0); yield return null; }
        }
        /// pukktuulik (laudkere postil, viilkatus) või hollandi veski (kivitorn, pöörlev müts); tiivad pöörlevad oma teljel
        void Veski(Vector3 p, bool hollandi, out Transform kere, out Transform tiivad)
        {
            if (hollandi) { RPart("veskitorn", p, 0, b => { for (int i = 0; i < 6; i++) b.Cyl(new Vector3(0, i * 1.1f, 0), 2.2f - i * .15f, 1.12f, 14, KC.Kivisein, KC.Kivisein); b.Box(new Vector3(-.5f, 0, -2.25f), new Vector3(.5f, 1.8f, -2.05f), KC.PuitTume, KC.PuitTume, false); }); }
            else RPart("veskijalg", p, 0, b => { b.Cyl(Vector3.zero, .35f, 3, 8, KC.PuitTume, KC.PuitTume); foreach (var a in new[] { 0, 90, 180, 270 }) { var d = Quaternion.Euler(0, a + 45, 0) * Vector3.forward; Lohesaar.Beam(b, d * 1.8f, Vector3.up * 2.2f, .1f, KC.PuitTume); b.Box(d * 1.8f + new Vector3(-.3f, 0, -.3f), d * 1.8f + new Vector3(.3f, .4f, .3f), KC.Kivisein, KC.Kivisein, false); } });
            float yk = hollandi ? 6.6f : 3; var k = RPart("veskikere", p + Vector3.up * yk, 0, b =>
            {
                if (hollandi) { b.Ball(new Vector3(0, .3f, 0), new Vector3(1.6f, 1.1f, 1.8f), 10, KC.Katus0); b.Box(new Vector3(-.15f, -.2f, -2.6f), new Vector3(.15f, .1f, 1), KC.PuitTume, KC.PuitTume, false); }
                else { b.Box(new Vector3(-1.4f, 0, -1.8f), new Vector3(1.4f, 3.2f, 1.8f), KC.PuitTume, KC.Puit, false, true); b.Quad(new Vector3(-1.6f, 3.2f, -2), new Vector3(-1.6f, 3.2f, 2), new Vector3(0, 4.3f, 2), new Vector3(0, 4.3f, -2), KC.Oled, 2); b.Quad(new Vector3(0, 4.3f, -2), new Vector3(0, 4.3f, 2), new Vector3(1.6f, 3.2f, 2), new Vector3(1.6f, 3.2f, -2), KC.Oled, 2); foreach (var z in new[] { -1.8f, 1.8f }) { b.Tri(new Vector3(-1.4f, 3.2f, z), new Vector3(0, 4.2f, z), new Vector3(1.4f, 3.2f, z), KC.PuitTume); b.Tri(new Vector3(1.4f, 3.2f, z), new Vector3(0, 4.2f, z), new Vector3(-1.4f, 3.2f, z), KC.PuitTume); } Lohesaar.Beam(b, new Vector3(0, .4f, -1.8f), new Vector3(0, -2.6f, -4.6f), .08f, KC.PuitTume); b.Box(new Vector3(-.4f, 1, -1.85f), new Vector3(.4f, 2.1f, -1.8f), KC.Uks, KC.Uks, false); }
            });
            var tv = RPart("tiivad", Vector3.zero, 0, b => { b.Cyl(new Vector3(0, 0, -.15f), .22f, .3f, 8, KC.PuitTume, KC.PuitTume); for (int i = 0; i < 4; i++) { var r = Quaternion.Euler(0, 0, i * 90); Lohesaar.Beam(b, Vector3.zero, r * new Vector3(0, 5.4f, 0), .09f, KC.PuitTume); var a0 = r * new Vector3(.12f, .9f, 0); var a1 = r * new Vector3(.12f, 5.3f, 0); var c0 = r * new Vector3(1.05f, .9f, 0); var c1 = r * new Vector3(1.05f, 5.3f, 0); b.Quad(a0, a1, c1, c0, KC.Aar, 0); b.Quad(c0, c1, a1, a0, KC.Aar, 0); for (int s = 0; s < 6; s++) Lohesaar.Beam(b, r * new Vector3(.1f, 1 + s * .85f, .05f), r * new Vector3(1.07f, 1 + s * .85f, .05f), .03f, KC.PuitTume); } });
            tv.transform.SetParent(k.transform, false); tv.transform.localPosition = hollandi ? new Vector3(0, .1f, -2.75f) : new Vector3(0, 2.6f, -2.05f); tv.transform.localRotation = Quaternion.identity; kere = k.transform; tiivad = tv.transform;
        }

        // ---------- 3. Kaali kraater: üksildane Taevakivi, turvaline koht lilledest ----------
        static readonly KC[] LILL = { KC.KlotsPun, KC.LillKollane, KC.LehtRoosa, KC.KlotsSin, KC.Vaht };
        IEnumerator Kaali(Vector3 o, List<string> R)
        {
            var kc = o + new Vector3(0, 0, 17);
            RPart("kraater", kc, 0, b => { int S = 40; for (int i = 0; i < S; i++) { float a0 = i * Mathf.PI * 2 / S, a1 = (i + 1) * Mathf.PI * 2 / S; System.Func<float, float, float, Vector3> P2 = (a, r, y) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); b.Quad(P2(a0, 7.5f, -6), P2(a1, 7.5f, -6), P2(a1, 13, 0), P2(a0, 13, 0), KC.MuruTume, 3); b.Quad(P2(a0, 13, 0), P2(a1, 13, 0), P2(a1, 34, 0), P2(a0, 34, 0), KC.Muru, 3); b.Quad(P2(a0, 34, -.03f), P2(a1, 34, -.03f), P2(a1, 420, -.03f), P2(a0, 420, -.03f), KC.Muru, 30); b.Quad(P2(a0, 0, -6.2f), P2(a1, 0, -6.2f), P2(a1, 7.6f, -6.2f), P2(a0, 7.6f, -6.2f), KC.Kalju, 4); } for (int i = 0; i < 30; i++) { float a = i * .21f; b.Ball(new Vector3(Mathf.Cos(a) * (9.5f + (i % 3)), -3.6f + (i % 3) * 1.6f, Mathf.Sin(a) * (9.5f + (i % 3))), new Vector3(.6f, .35f, .5f), 6, KC.Kalju); } });
            Meri(kc + Vector3.down * 5.1f, 10); System.Func<Vector3, bool> ees = p => p.z < -6; Puud(kc, 30, 18, 30, 0, 1.3f, 1.9f, 31, ees); Puud(kc, 10, 18, 28, 2, 1, 1.3f, 32, ees);
            var kv = TeeOlend("taevakivi", o + new Vector3(1.4f, 0, 2.6f), 200, 1.1f, new Vector3(0, .55f, .62f), b => { b.Ball(new Vector3(0, .55f, 0), new Vector3(.75f, .58f, .65f), 12, KC.Kalju); b.Ball(new Vector3(-.3f, .3f, .2f), new Vector3(.4f, .3f, .4f), 8, KC.Kivisein); for (int i = 0; i < 9; i++) { float a = i * 2.3f; b.Ball(new Vector3(Mathf.Cos(a) * .6f, .55f + Mathf.Sin(i * 1.3f) * .35f, Mathf.Sin(a) * .5f - .1f), new Vector3(.07f, .07f, .03f), 5, KC.Kuld); } });
            kv.Kuma = new GameObject("tähetäpid").AddComponent<Light>(); kv.Kuma.transform.SetParent(kv.G.transform, false); kv.Kuma.transform.localPosition = new Vector3(0, 1.4f, 0); kv.Kuma.range = 6; kv.Kuma.intensity = 0; kv.Kuma.color = new Color(1, .86f, .5f); kv.Kuma.shadows = LightShadows.None;
            Seisa(o + new Vector3(-1.2f, 0, 1.4f), kv.G.transform.position); Vaade(o + new Vector3(-3.5f, 3.4f, -3.2f), kc + new Vector3(0, -2, 0), 60); yield return Avane("r_kaali"); yield return Talk(R[0]);
            Tuju(kv, 0); Vaade(o + new Vector3(-1.6f, 1.6f, -1.4f), kv.G.transform.position + Vector3.up * .7f, 50); yield return new WaitForSeconds(.3f); ShotReq = "r_taevakivi"; yield return OTalk(kv, R[1]); yield return Talk(R[2]);
            int nl = Mathf.Clamp(Fookus.Pikkus(3, 6), 3, 6); var kohad = new List<Vector3>(); var c0 = kv.G.transform.position; for (int i = 0; i < nl; i++) { float a = (-70 + i * 140f / Mathf.Max(1, nl - 1)) * Mathf.Deg2Rad; var d = Quaternion.Euler(0, U.Yaw(U.Flat(K.transform.position - c0)), 0) * new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); kohad.Add(c0 + d * 1.35f); }
            Vaade(o + new Vector3(-.6f, 3.2f, -1.6f), c0 + Vector3.up * .2f, 52);
            yield return Puuduta(kohad, "🌸", (q, n) => { Arv(n); var p = kohad[q]; var k = LILL[(q + Random.Range(0, 5)) % LILL.Length]; RPart("lill", p, Random.value * 360, b => { b.Cyl(Vector3.zero, .02f, .32f, 5, KC.KlotsRoh, KC.KlotsRoh); for (int j = 0; j < 5; j++) { float a = j * 1.2566f; b.Ball(new Vector3(Mathf.Cos(a) * .08f, .34f, Mathf.Sin(a) * .08f), new Vector3(.07f, .025f, .07f), 5, k); } b.Ball(new Vector3(0, .35f, 0), new Vector3(.045f, .035f, .045f), 5, KC.LillKollane); b.Ball(new Vector3(.08f, .08f, 0), new Vector3(.08f, .02f, .04f), 4, KC.Leht); }); return Kasva(null); }, false, "r_lilled"); retkUl++;
            yield return OTalk(kv, R[3]); Tuju(kv, 1); yield return Talk(R[4]); Sfx.I.Play("chime", .9f, 1.2f); ShotReq = "r_tahed"; yield return OTalk(kv, R[5]);
        }
        IEnumerator Kasva(GameObject g) { yield return new WaitForSeconds(Auto ? .05f : .25f); }

        // ---------- 4. Panga pank: lend panga kohal, tige Karbik, küsime, kivistised ----------
        IEnumerator Panga(Vector3 o, List<string> R)
        {
            // pank: kihiline paekivisein selja taga (z < 0), all kaldariba ja meri
            Meri(o + new Vector3(0, -.45f, 120), 260); RPart("kald", o, 0, b => { b.Quad(new Vector3(-40, 0, -2), new Vector3(-40, 0, 5), new Vector3(40, 0, 5), new Vector3(40, 0, -2), KC.Kai, 3); for (int i = 0; i < 50; i++) b.Ball(new Vector3(-30 + (i * 1.27f) % 60, .1f, 3.5f + (i % 5) * .6f), new Vector3(.5f + (i % 3) * .2f, .3f, .45f), 6, i % 2 == 0 ? KC.Kalju : KC.Kivisein); });
            RPart("pank", o, 0, b => { for (int k = 0; k < 14; k++) { float y0 = k * 1.45f, z = -2 - k * .18f - (k % 3) * .12f; for (int s = -8; s < 8; s++) { float x0 = s * 5, w = U.Hash(s, k, 7) * .5f; b.Box(new Vector3(x0, y0, z - 6), new Vector3(x0 + 5.02f, y0 + 1.47f, z + w * .5f), KC.Kalju, k % 3 == 0 ? KC.Kalju2 : k % 3 == 1 ? KC.Kalju3 : KC.Kalju, false); } } b.Quad(new Vector3(-45, 20.3f, -60), new Vector3(-45, 20.3f, -4.5f), new Vector3(45, 20.3f, -4.5f), new Vector3(45, 20.3f, -60), KC.Muru, 4); });
            Puud(o + new Vector3(0, 20.3f, -14), 26, 3, 34, 2, .5f, .8f, 41, p => p.z > 7.5f);
            var fossiilid = new List<GameObject>(); int nf = Mathf.Clamp(Fookus.Pikkus(3, 6), 3, 6); var fk = new List<Vector3>();
            for (int i = 0; i < nf; i++) { float fx = -5.5f + i * 11f / Mathf.Max(1, nf - 1) + (U.Hash(i, 3, 3) - .5f), fy = .7f + (i % 3) * .85f; int kk = (int)(fy / 1.45f), ss = Mathf.FloorToInt(fx / 5); float fz = -2 - kk * .18f - (kk % 3) * .12f + U.Hash(ss, kk, 7) * .25f + .01f; var p = o + new Vector3(fx, fy, fz); fk.Add(p + new Vector3(0, 0, .12f)); fossiilid.Add(RPart("kivistis", p, 0, b => { for (int k = 0; k < 14; k++) { float a = k * .55f, r = .04f + k * .011f; b.Ball(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, .03f), new Vector3(.035f + k * .003f, .035f + k * .003f, .025f), 5, KC.Liiv); } })); }
            var kb = TeeOlend("karbik", o + new Vector3(1.2f, 0, 2.6f), 200, 1.3f, new Vector3(0, .38f, .5f), b => { b.Ball(new Vector3(0, .35f, 0), new Vector3(.6f, .38f, .52f), 12, KC.Liiv); for (int i = 0; i < 7; i++) { float a = -1.2f + i * .4f; Lohesaar.Beam(b, new Vector3(0, .72f, -.1f), new Vector3(Mathf.Sin(a) * .6f, .45f, Mathf.Cos(a) * .2f - .4f), .03f, KC.Kalju3); } b.Ball(new Vector3(0, .62f, -.15f), new Vector3(.55f, .2f, .45f), 10, KC.Kalju2); });
            // lend
            var lo = hahmud["lohe"]; var a0 = o + new Vector3(-34, 26, 22); var b0 = o + new Vector3(-2.5f, 0, 1.2f); hud.FadeTo = 0; yield return LoheLend(a0, b0, 6, 7, R[0], "r_panga");
            K.enabled = true; K.Teleport(o + new Vector3(-.6f, 0, 1.4f), U.Yaw(kb.G.transform.position - o)); Tuju(kb, -1); Vaade(o + new Vector3(-2.6f, 1.8f, 6.5f), o + new Vector3(.3f, .9f, 1.8f), 54); yield return new WaitForSeconds(.3f); ShotReq = "r_karbik"; yield return OTalk(kb, R[1]); yield return Talk(R[2]);
            // rääkimine: laps valib, mida küsida
            var rb = Riba("kysi"); var silt = new List<string> { "MIS JUHTUS?", "MINE ÄRA!", "OLE VAIKI!" }; var emo = new List<string> { "🤔", "😠", "🤐" }; if (Fookus.Kergem) { silt.RemoveAt(2); emo.RemoveAt(2); } var jrk = Enumerable.Range(0, silt.Count).OrderBy(x => Random.value).ToList();
            yield return ValiKaart(rb, jrk.Select(x => silt[x]).ToList(), jrk.Select(x => emo[x]).ToList(), jrk.IndexOf(0), 0, new Vector2(400, 230), x => Talk(R[2]), "r_kysi", 44); Destroy(rb.gameObject); retkUl++;
            Tuju(kb, 0); yield return OTalk(kb, R[3]); yield return Talk(R[4]);
            // kivistised panga seinas
            Vaade(o + new Vector3(0, 2.6f, 8.5f), o + new Vector3(0, 1.6f, -2), 58); yield return Puuduta(fk, "🔍", (q, n) => { Arv(n); return Kotti2(fossiilid[q]); }, true, "r_kivistis"); retkUl++;
            Tuju(kb, 1); Sfx.I.Play("chime", .9f); Vaade(o + new Vector3(-2.2f, 1.6f, 6), kb.G.transform.position + Vector3.up * .4f, 50); yield return OTalk(kb, R[5]);
        }
        IEnumerator Kotti2(GameObject g) { float t = 0; var a = g.transform.position; var c = K.transform.position + Vector3.up * 1.2f; while (t < .6f && g != null) { t += Time.deltaTime; float k = U.Smooth(t / .6f); g.transform.position = Vector3.Lerp(a, c, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .8f; yield return null; } if (g != null) Destroy(g); }

        // ---------- 5. Sõrve tuletorn: õhtu ja udu, Udutuk kardab, lähedus, tule muster ----------
        IEnumerator Sorve(Vector3 o, List<string> R)
        {
            Meri(o + new Vector3(0, -.4f, 0), 300); RPart("sääre_ots", o, 0, b => { b.Ball(new Vector3(0, -.7f, 4), new Vector3(16, .7f, 13), 16, KC.Liiv); for (int i = 0; i < 40; i++) { float a = i * .157f; b.Ball(new Vector3(Mathf.Cos(a) * (13 + (i % 3)), 0, 4 + Mathf.Sin(a) * (10 + (i % 4))), new Vector3(.5f, .3f, .45f), 6, i % 2 == 0 ? KC.Kivisein : KC.Kalju); } for (int i = 0; i < 26; i++) b.Ball(new Vector3((U.Hash(i, 6, 1) - .5f) * 18, -.05f, (U.Hash(i, 6, 2) - .4f) * 14), new Vector3(.45f, .18f, .4f), 7, KC.Leht); });
            var torn = o + new Vector3(4, -.3f, 10); RPart("tuletorn", torn, 0, b => { for (int i = 0; i < 10; i++) b.Cyl(new Vector3(0, i * 2.2f, 0), 1.9f - i * .07f, 2.22f, 16, KC.Vaht, KC.Vaht); b.Cyl(new Vector3(0, 22, 0), 1.7f, .3f, 16, KC.Must, KC.Must); b.Cyl(new Vector3(0, 22.3f, 0), 1.2f, 1.6f, 12, KC.Must, KC.Must); b.Cyl(new Vector3(0, 23.9f, 0), 1.35f, .35f, 12, KC.KlotsPun, KC.KlotsPun); b.Box(new Vector3(-.5f, 0, -1.95f), new Vector3(.5f, 2, -1.7f), KC.Uks, KC.Uks, false); for (int i = 1; i < 9; i++) b.Box(new Vector3(-.25f, i * 2.4f, -1.95f + i * .065f), new Vector3(.25f, i * 2.4f + .7f, -1.8f + i * .065f), KC.Aken, KC.Aken, false); });
            var tuli = new GameObject("torni_tuli").AddComponent<Light>(); tuli.transform.SetParent(retkJuur.transform, false); tuli.transform.position = torn + Vector3.up * 23; tuli.range = 40; tuli.intensity = 0; tuli.color = new Color(1, .9f, .6f); tuli.shadows = LightShadows.None;
            var lamp = RPart("lamp", torn + Vector3.up * 23.1f, 0, b => b.Ball(Vector3.zero, new Vector3(.9f, .7f, .9f), 10, KC.LillKollane)); lamp.SetActive(false);
            var udu = new List<GameObject>(); if (uduM == null) uduM = Mats.ParticleAlpha(new Color(.86f, .88f, .96f, .55f)); for (int i = 0; i < 22; i++) { float a = i * .29f, r = 5 + (i % 4) * 3.5f; var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "udu"; q.transform.SetParent(retkJuur.transform, false); q.transform.position = o + new Vector3(Mathf.Cos(a) * r, 1 + (i % 3) * .7f, 5 + Mathf.Sin(a) * r); q.transform.localScale = new Vector3(9, 4.5f, 1); var mr = q.GetComponent<MeshRenderer>(); mr.sharedMaterial = uduM; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; udu.Add(q); } StartCoroutine(Kaamerasse(udu));
            var ut = TeeOlend("udutuk", o + new Vector3(1.8f, .4f, 3.4f), 200, .9f, new Vector3(0, .5f, .5f), b => { b.Ball(new Vector3(0, .5f, 0), new Vector3(.55f, .42f, .48f), 12, KC.Pilv); for (int i = 0; i < 6; i++) { float a = i * 1.05f; b.Ball(new Vector3(Mathf.Cos(a) * .45f, .45f + (i % 2) * .15f, Mathf.Sin(a) * .35f - .1f), new Vector3(.28f, .24f, .26f), 8, KC.Pilv); } });
            ut.Holjub = true; ut.Varis = true; Seisa(o + new Vector3(-.8f, 0, 1.6f), ut.G.transform.position); Vaade(o + new Vector3(-10, 2.4f, -11), torn + Vector3.up * 8, 58); yield return Avane("r_sorve"); yield return Talk(R[0]);
            Tuju(ut, 0); Vaade(o + new Vector3(-1.2f, 1.7f, -1), ut.G.transform.position + Vector3.up * .7f, 50); ShotReq = "r_udutuk"; yield return OTalk(ut, R[1]); yield return Talk(R[2]);
            yield return Kohale(ut.G.transform.position + new Vector3(-1, -.4f, -.3f), ut.G.transform.position); int nk = Mathf.Clamp(Fookus.Pikkus(2, 4), 2, 4), kk = 0; var rb = Riba("kalli"); bool vaj = false; var hoia = Suur(rb, "OLE KÕRVAL", Vector2.zero, new Vector2(520, 170), () => vaj = true); float aeg = 0;
            while (kk < nk) { aeg += Time.deltaTime; if (vaj || Auto && aeg > .4f) { vaj = false; aeg = 0; kk++; Arv(kk); Sfx.I.Play("plumps", .6f, 1.2f); StartCoroutine(Sydamed()); if (kk == 1) ShotReq = "r_korval"; } yield return null; }
            Destroy(rb.gameObject); ut.Varis = false; retkUl++; yield return Talk(Kiida());
            // tuletorni muster: pikk, lühike, lühike (ja keskendumise järgi pikemad)
            Vaade(o + new Vector3(-6, 2.5f, -3), torn + Vector3.up * 14, 56); yield return Talk(R[3]); int nm = Mathf.Clamp(Fookus.Pikkus(1, 3), 1, 3);
            for (int r = 0; r < nm; r++)
            {
                var mus = r == 0 ? "PLL" : Fookus.Span < 6 ? (r % 2 == 0 ? "LPL" : "PPL") : (r % 2 == 0 ? "LPLP" : "PLLP"); var gr = Riba("muster"); var ikoon = new List<Image>(); for (int i = 0; i < mus.Length; i++) { var bx = OppeUi.Box(gr, "m" + i, mus[i] == 'P' ? OppeUi.Kuld : OppeUi.KuldHele); OppeUi.At(bx.rectTransform, MID, new Vector2((i - (mus.Length - 1) * .5f) * 170, 110), mus[i] == 'P' ? new Vector2(140, 50) : new Vector2(50, 50)); bx.raycastTarget = false; ikoon.Add(bx); }
                yield return Vilguta(tuli, lamp, mus); int k = 0, proov = 0; char vaj2 = ' '; var pn = Kaart(gr, "PIKK", null, new Vector2(-230, -40), new Vector2(330, 150), () => vaj2 = 'P', 60); var ln = Kaart(gr, "LÜHIKE", null, new Vector2(230, -40), new Vector2(330, 150), () => vaj2 = 'L', 60); if (r == 0) yield return Pilt("r_muster"); aeg = 0;
                while (k < mus.Length)
                {
                    aeg += Time.deltaTime; if (Auto && aeg > .35f) { aeg = 0; vaj2 = proov == 0 && r == 0 && k == 1 ? 'P' : mus[k]; }
                    if (vaj2 != ' ') { var v = vaj2; vaj2 = ' '; if (v == mus[k]) { ikoon[k].color = OppeUi.KuldTume; StartCoroutine(Vilguta(tuli, lamp, v.ToString())); k++; } else { proov++; StartCoroutine(Raputa(v == 'P' ? pn.Root : ln.Root)); for (int i = 0; i < k; i++) ikoon[i].color = mus[i] == 'P' ? OppeUi.Kuld : OppeUi.KuldHele; k = 0; yield return Vilguta(tuli, lamp, mus); } }
                    yield return null;
                }
                Vastus(proov == 0); retkUl++; Sfx.I.Play("chime", .9f, 1 + r * .1f); yield return Talk(Kiida()); Destroy(gr.gameObject);
            }
            // udu hajub, tuli põleb
            lamp.SetActive(true); tuli.intensity = 6; float t = 0; var s0 = udu.Select(u => u.transform.localScale).ToList(); while (t < 1) { t += Time.deltaTime * (Auto ? 3 : .6f); for (int i = 0; i < udu.Count; i++) udu[i].transform.localScale = s0[i] * (1 - t); yield return null; } foreach (var u in udu) Destroy(u);
            RPart("tähed", o, 0, b => { for (int i = 0; i < 60; i++) { float a = U.Hash(i, 9, 1) * Mathf.PI * 2, e = .25f + U.Hash(i, 9, 2) * .9f; b.Ball(new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)) * 160, Vector3.one * (.5f + U.Hash(i, 9, 3)), 4, KC.LillKollane); } });
            Tuju(ut, 1); Vaade(o + new Vector3(-2.4f, 1.6f, .2f), ut.G.transform.position + Vector3.up * .8f, 54); ShotReq = "r_tahed2"; yield return OTalk(ut, R[4], R[5]);
        }
        IEnumerator Vilguta(Light tuli, GameObject lamp, string mus)
        {
            foreach (var c in mus) { lamp.SetActive(true); tuli.intensity = 7; Sfx.I.Play("tip", .45f, c == 'P' ? .8f : 1.3f); yield return new WaitForSeconds(Auto ? .05f : c == 'P' ? .9f : .3f); lamp.SetActive(false); tuli.intensity = 0; yield return new WaitForSeconds(Auto ? .05f : .35f); }
        }
        void RetkKaader()
        {
            if (!retkOhtu) return; Env.I.Sun.intensity = .25f; RenderSettings.ambientSkyColor = new Color(.32f, .36f, .58f); RenderSettings.ambientEquatorColor = new Color(.42f, .36f, .46f); RenderSettings.ambientGroundColor = new Color(.18f, .18f, .24f); RenderSettings.fogColor = new Color(.36f, .38f, .52f);
        }

        // ---------- 6. Vilsandi: paadiga hüljeste juurde, loendamine, hingamine, ema tunnuste järgi ----------
        IEnumerator Vilsandi(Vector3 o, List<string> R)
        {
            Meri(o + new Vector3(0, -.4f, 0), 300); var kivid = new List<Vector3>(); RPart("laiud", o, 0, b => { b.Ball(new Vector3(0, -.6f, 0), new Vector3(4.5f, .6f, 3.5f), 12, KC.Kivisein); for (int i = 0; i < 9; i++) { float a = i * .7f + .3f, r = 7 + (i % 3) * 3.5f; var c = new Vector3(Mathf.Cos(a) * r, -.2f, 9 + Mathf.Sin(a) * r * .6f); b.Ball(c, new Vector3(1.8f + (i % 2), .55f, 1.4f + (i % 3) * .4f), 9, i % 2 == 0 ? KC.Kivisein : KC.Kalju); } b.Ball(new Vector3(-26, -2, 40), new Vector3(30, 4, 10), 14, KC.MuruTume); });
            Puud(o + new Vector3(-26, 0, 40), 16, 0, 22, 2, .7f, 1, 61, p => Ell(p, new Vector3(0, -2, 0), new Vector3(30, 4, 10)) < .6f, p => Ell(p, new Vector3(0, -2, 0), new Vector3(30, 4, 10)) - .1f);
            int ny = Mathf.Clamp(Fookus.Pikkus(3, 6), 3, 6); var hylged = new List<Vector3>(); for (int i = 0; i < ny; i++) { float a = i * .7f + .3f, r = 7 + (i % 3) * 3.5f; var c = o + new Vector3(Mathf.Cos(a) * r, .25f, 9 + Mathf.Sin(a) * r * .6f); hylged.Add(c + Vector3.up * .5f); Hylge(c, 1, KC.Kivisein, i % 2 == 0, U.Yaw(new Vector3(1, 0, i - 2))); }
            var hb = TeeOlend("hyljes", o + new Vector3(1.4f, -.02f, .6f), 200, .7f, new Vector3(0, .55f, .62f), b => { b.Ball(new Vector3(0, .32f, -.2f), new Vector3(.45f, .36f, .75f), 12, KC.Vaht); b.Ball(new Vector3(0, .55f, .35f), new Vector3(.36f, .34f, .34f), 12, KC.Vaht); foreach (var s in new[] { -1f, 1f }) b.Ball(new Vector3(s * .38f, .15f, .15f), new Vector3(.18f, .06f, .12f), 6, KC.Pilv); b.Ball(new Vector3(0, .2f, -.9f), new Vector3(.25f, .08f, .15f), 6, KC.Pilv); b.Ball(new Vector3(0, .5f, .66f), new Vector3(.07f, .05f, .04f), 5, KC.Must); });
            hb.G.SetActive(false); var pa = PaatEhita(o + new Vector3(-14, -.35f, -10)).transform; pa.SetParent(retkJuur.transform, true); K.enabled = false; var pp0 = pa.position; var pp1 = o + new Vector3(-3.4f, -.35f, -1.2f); hud.FadeTo = 0; StartCoroutine(Talk(R[0])); float t = 0, T = Auto ? 1.5f : 5;
            while (t < T || raagib) { t += Time.deltaTime; float k = U.Smooth(Mathf.Clamp01(t / T)); pa.position = Vector3.Lerp(pp0, pp1, k) + Vector3.up * Mathf.Sin(Time.time * 2) * .04f; pa.rotation = Quaternion.LookRotation(U.Flat(pp1 - pp0)) * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.5f) * 2); K.transform.position = pa.position + pa.rotation * new Vector3(0, .25f, -.4f); K.transform.rotation = pa.rotation; var cp = pa.position - U.Flat(pp1 - pp0).normalized * 7 + Vector3.up * 3 + Vector3.Cross(Vector3.up, U.Flat(pp1 - pp0).normalized) * 3; Vaade(cp, o + new Vector3(0, 1, 8), 58); if (t > T * .5f && t - Time.deltaTime <= T * .5f) ShotReq = "r_vilsandi"; yield return null; }
            Seisa(o + new Vector3(-1.2f, 0, -.4f), o + new Vector3(0, 0, 8)); Vaade(o + new Vector3(-2, 3.6f, -6), o + new Vector3(0, .8f, 9), 60);
            yield return Puuduta(hylged, null, (q, n) => VeskiNr(hylged[q], n), false, "r_hylged"); yield return MituOn(ny, null, null);
            hb.G.SetActive(true); Tuju(hb, 0); hb.Varis = true; Vaade(o + new Vector3(-1.4f, 1.4f, -1.4f), hb.G.transform.position + Vector3.up * .5f, 48); ShotReq = "r_hobe"; yield return OTalk(hb, R[1]); yield return Talk(R[2]); yield return Hingame(1); hb.Varis = false; retkUl++;
            // leia ema: suur, hall, täpid seljal
            yield return Talk(R[3]); var tun = new List<int[]> { new[] { 1, 0, 1 }, new[] { 1, 0, 0 }, new[] { 0, 0, 1 }, new[] { 1, 1, 1 } }; if (Fookus.Kergem) tun = tun.Take(2).ToList(); tun = tun.OrderBy(x => Random.value).ToList(); var kand = new List<Vector3>(); var hg = new List<GameObject>();
            for (int i = 0; i < tun.Count; i++) { var c = o + new Vector3(-3.6f + i * 7.2f / Mathf.Max(1, tun.Count - 1), -.2f, 4.5f); kand.Add(c + Vector3.up * (tun[i][0] == 1 ? 1.2f : .8f)); hg.Add(Hylge(c, tun[i][0] == 1 ? 1.45f : .8f, tun[i][1] == 1 ? KC.PuitTume : KC.Kivisein, tun[i][2] == 1, 180)); }
            Vaade(o + new Vector3(0, 3, -4.5f), o + new Vector3(0, .6f, 4.5f), 60); int oige2 = tun.FindIndex(x => x[0] == 1 && x[1] == 0 && x[2] == 1), proov = 0; bool leitud = false; var juur = (RectTransform)hud.Play; var mk = new List<Plaat>();
            for (int i = 0; i < kand.Count; i++) { int q = i; var m = OppeUi.TeePlaat(juur, "kand" + i, OppeUi.Kuld, OppeUi.KuldHele, OppeUi.KuldTume, 10, true, () => { if (raagib || leitud) return; if (q == oige2) leitud = true; else { proov++; StartCoroutine(Raputa(mk[q].Root)); StartCoroutine(Talk(R[3])); if (proov >= 2) Kuma(mk[oige2], true); } }); OppeUi.At(m.Root, MID, Vector2.zero, new Vector2(140, 140)); var im = OppeUi.Raw(m.Sisu, OppeUi.Emoji("❓"), new Vector2(80, 80)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(80, 80)); mk.Add(m); }
            yield return Pilt("r_ema"); float at = 0; bool rv = true; while (!leitud) { at += Time.deltaTime; for (int i = 0; i < kand.Count; i++) { var sp = Ekraanil(juur, kand[i] + Vector3.up * .6f); mk[i].Root.localPosition = new Vector3(sp.x, sp.y, 0); } if (Auto && at > .5f && !raagib) { at = 0; if (rv) { rv = false; proov++; StartCoroutine(Talk(R[3])); } else leitud = true; } yield return null; }
            foreach (var m in mk) Destroy(m.Root.gameObject); Vastus(proov == 0); retkUl++; Sfx.I.Play("chime", .9f);
            // ema ujub poja juurde
            var ema = hg[oige2]; var e0 = ema.transform.position; var e1 = hb.G.transform.position + new Vector3(1.3f, -.4f, .6f); t = 0; while (t < 1) { t += Time.deltaTime * (Auto ? 3 : .5f); ema.transform.position = Vector3.Lerp(e0, e1, U.Smooth(t)) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 9)) * .15f; ema.transform.rotation = Quaternion.LookRotation(U.Flat(e1 - e0)); yield return null; }
            Tuju(hb, 1); StartCoroutine(Sydamed()); Vaade(o + new Vector3(-1.4f, 1.8f, -1.6f), hb.G.transform.position + new Vector3(.6f, .4f, .3f), 52); ShotReq = "r_emme"; yield return OTalk(hb, R[4], R[5]);
        }
        /// hüljes: kere, pea, lestad; täpid seljal
        GameObject Hylge(Vector3 c, float s, KC kc, bool tapid, float yaw)
        {
            return RPart("hyljes", c, yaw, b => { b.Ball(new Vector3(0, .38f, -.15f) * s, new Vector3(.55f, .4f, 1.05f) * s, 12, kc); b.Ball(new Vector3(0, .6f, .75f) * s, new Vector3(.36f, .34f, .38f) * s, 10, kc); foreach (var x in new[] { -1f, 1f }) { b.Ball(new Vector3(x * .14f, .7f, 1.05f) * s, new Vector3(.06f, .07f, .03f) * s, 5, KC.Must); b.Ball(new Vector3(x * .5f, .12f, .25f) * s, new Vector3(.22f, .06f, .14f) * s, 6, kc); } b.Ball(new Vector3(0, .58f, 1.12f) * s, new Vector3(.08f, .06f, .04f) * s, 5, KC.Must); b.Ball(new Vector3(0, .2f, -1.15f) * s, new Vector3(.32f, .08f, .2f) * s, 6, kc); if (tapid) for (int i = 0; i < 9; i++) b.Ball(new Vector3((i % 3 - 1) * .2f, .76f - Mathf.Abs(i % 3 - 1) * .06f, -.6f + (i / 3) * .35f) * s, new Vector3(.08f, .03f, .08f) * s, 5, KC.Must); });
        }

        // ---------- 7. Abruka: lend lohe-ema juurde, rõõm ja tänu ----------
        IEnumerator Abruka(Vector3 o, List<string> R)
        {
            Meri(o + new Vector3(0, -.45f, 0), 320); RPart("abruka", o, 0, b => { b.Ball(new Vector3(0, -2.2f, 8), new Vector3(34, 2.3f, 26), 18, KC.Muru); b.Ball(new Vector3(0, -.3f, -6), new Vector3(14, .45f, 5), 12, KC.Liiv); for (int i = 0; i < 40; i++) b.Ball(new Vector3((U.Hash(i, 8, 1) - .5f) * 26, .05f, (U.Hash(i, 8, 2) - .3f) * 18), new Vector3(.3f, .15f, .3f), 5, i % 3 == 0 ? KC.MuruLill : KC.MuruTume); });
            System.Func<Vector3, float> ah = p => Ell(p, new Vector3(0, -2.2f, -2), new Vector3(34, 2.3f, 26)) - .05f; System.Func<Vector3, bool> ak = p => p.z < -3 || ah(p) < -.3f; Puud(o + new Vector3(0, 0, 10), 40, 8, 28, 0, 1.4f, 2.2f, 71, ak, ah); Puud(o + new Vector3(0, 0, 10), 14, 10, 26, 3, 1.6f, 2.2f, 72, ak, ah);
            GameObject ema = null; var glb = Glb.Load("lohe_ajutine"); Critter ec = null; var ep = o + new Vector3(2.5f, 0, 7);
            if (glb != null) { ec = Critter.Make(glb, retkJuur.transform, "lohe_ema", 7.5f, null, ep + Vector3.up * 14, 200, false); ec.Ground = q => o.y; ec.enabled = false; ema = ec.gameObject; if (ec.A != null && ec.A.Len("Fly") > 0) ec.A.Play("Fly", .2f, true, .6f); } else ema = RPart("lohe_ema", ep, 200, b => b.Ball(new Vector3(0, 2, 0), new Vector3(2, 1.8f, 3), 10, KC.Kuld));
            var a0 = o + new Vector3(30, 24, -40); var b0 = o + new Vector3(-2, 0, -.5f); hud.FadeTo = 0; yield return LoheLend(a0, b0, 8, 7, R[0], "r_abruka");
            K.enabled = true; K.Teleport(o + new Vector3(-.6f, 0, -1.6f), U.Yaw(ep - o)); var lo = hahmud["lohe"]; lo.Teleport(o + new Vector3(-2.2f, 0, -.8f), U.Yaw(ep - o));
            // lohe-ema laskub
            float t = 0; var e0 = ema.transform.position; Vaade(o + new Vector3(-6, 2.5f, -6), ep + Vector3.up * 3.5f, 58); while (t < 1) { t += Time.deltaTime * (Auto ? 2 : .4f); ema.transform.position = Vector3.Lerp(e0, ep, U.Smooth(t)); yield return null; }
            if (ec != null) { ec.enabled = true; ec.Teleport(ep, U.Yaw(o - ep)); if (ec.A != null && ec.A.Len("Idle") > 0) ec.A.Play("Idle", .3f, true); }
            ShotReq = "r_loheema"; System.Action emaR = () => { if (ec != null && ec.A != null && ec.A.Len("Talk") > 0) ec.Do("Talk"); }; emaR(); yield return Talk(R[1]); lo.GoTo(ep + new Vector3(-2, 0, -1.6f), 3); lo.Anim("Happy"); yield return new WaitForSeconds(Auto ? .2f : 1.5f);
            Vaade(o + new Vector3(-2.5f, 1.8f, -4.5f), ep + new Vector3(-1, 2.2f, -1), 54); emaR(); yield return Talk(R[2]); yield return Talk(R[3]);
            // rõõmu jagamine: kalli lohele ja lohe-emale
            int nk = Mathf.Clamp(Fookus.Pikkus(2, 4), 2, 4), kk = 0; var rb = Riba("kalli"); bool vaj = false; Suur(rb, "KALLISTA", Vector2.zero, new Vector2(500, 170), () => vaj = true); float aeg = 0;
            while (kk < nk) { aeg += Time.deltaTime; if (vaj || Auto && aeg > .4f) { vaj = false; aeg = 0; kk++; Arv(kk); Sfx.I.Play("chime", .6f, 1 + kk * .08f); StartCoroutine(Sydamed()); lo.Anim("Happy"); if (kk == 1) ShotReq = "r_kalli"; } yield return null; }
            Destroy(rb.gameObject); retkUl++; StartCoroutine(Konfetid(K.transform.position + Vector3.up * 2)); emaR(); yield return Talk(R[4]); emaR(); yield return Talk(R[5]);
        }

        // ---------- leid ja kleebis ----------
        IEnumerator RetkeLeid(RetkA r)
        {
            string[] ld; if (!RETK_LEID.TryGetValue(r.Id, out ld)) yield break; GameObject g; var l = Leht("LEID", out g); var im = OppeUi.Raw(l, OppeUi.Emoji(ld[2]), new Vector2(240, 240)); OppeUi.At(im.rectTransform, MID, new Vector2(0, 110), new Vector2(240, 240)); int n = int.Parse(ld[1]);
            if (ld[0] != "" && n > 0) { var e = KL_E[ld[0]]; for (int i = 0; i < n; i++) { var m = OppeUi.Raw(l, OppeUi.Emoji(e), new Vector2(90, 90)); OppeUi.At(m.rectTransform, MID, new Vector2((i - (n - 1) * .5f) * 104, -110), new Vector2(90, 90)); } }
            bool ok = false; Suur(l, "VÕTA", new Vector2(0, -300), new Vector2(400, 140), () => ok = true); yield return Pilt("r_leid_" + r.Id); yield return Oota(() => ok, .4f, () => ok = true); Sfx.I.Play("chime", 1);
            if (ld[0] != "" && n > 0) P(ld[0], G(ld[0]) + n); else P("kroon", 1); Sulge(g); SeisuRiba();
        }
        IEnumerator RetkeKleebis(RetkA r)
        {
            string e; if (!RETK_E.TryGetValue(r.Id, out e)) yield break; HulgaLisa("retk_kleebised", r.Id); GameObject g; var l = Leht(r.Koht, out g); var ring = OppeUi.Ring(l, "kleebis", OppeUi.KuldHele); OppeUi.At(ring.rectTransform, MID, new Vector2(0, 30), new Vector2(390, 390)); var r2 = OppeUi.Ring(ring.transform, "sees", OppeUi.Kivi); OppeUi.Place(r2.rectTransform, .05f, .05f, .95f, .95f); var im = OppeUi.Raw(r2.transform, OppeUi.Emoji(e), new Vector2(250, 250)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(250, 250)); Sfx.I.Play("chime", 1);
            float t = 0; while (t < .5f) { t += Time.deltaTime; ring.rectTransform.localScale = Vector3.one * U.EaseOutBack(Mathf.Clamp01(t / .5f)); yield return null; } yield return Talk(Kiida()); bool ok = false; Suur(l, "EDASI", new Vector2(0, -320), new Vector2(420, 130), () => ok = true); yield return Pilt("r_kleebis_" + r.Id); yield return Oota(() => ok, .4f, () => ok = true); Sulge(g);
        }
    }
}
