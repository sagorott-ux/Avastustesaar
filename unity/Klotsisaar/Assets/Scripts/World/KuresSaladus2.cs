// Kuressaare linnuse saladus, 2. peatükk „Vana kaart“ (O-294): keldri uks, hirm ja käest kinni, taskulambiga 3–6 kaarditükki, pusle linnuse ees. Laused: lugu_saladus.json (peatykk2).
// Kelder on väike kinnine ruum kõrgel linnuse kohal (muu linn jääb alles, midagi ei laeta); pimedus = ümbrusvalgus ja päike maha, valgus = kohtvalgus sõrme suunas.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        public bool Salad; System.Threading.Tasks.Task<Color[]> kaart2, kaart3; GameObject keldriUks, kelder; Light taskulamp; Vector3 keldriP;
        void KeldriUks()
        {
            keldriP = muurP + muurN * .12f; if (keldriUks != null) return;
            keldriUks = Part("keldriuks", keldriP, U.Yaw(muurN), b =>
            {
                b.Box(new Vector3(-1.05f, -.3f, -.2f), new Vector3(-.75f, 2.2f, .16f), KC.Kai, KC.Kai, false); b.Box(new Vector3(.75f, -.3f, -.2f), new Vector3(1.05f, 2.2f, .16f), KC.Kai, KC.Kai, false); b.Box(new Vector3(-1.12f, 2.1f, -.2f), new Vector3(1.12f, 2.45f, .2f), KC.Kai, KC.Kai, false, true);
                for (int i = 0; i < 5; i++) b.Box(new Vector3(-.75f + i * .3f, -.3f, -.1f), new Vector3(-.465f + i * .3f, 2.1f, .04f + (i % 2) * .012f), KC.PuitTume, KC.PuitTume, false, true);
                foreach (var y in new[] { .35f, 1.65f }) b.Box(new Vector3(-.74f, y, .03f), new Vector3(.6f, y + .1f, .075f), KC.Must, KC.Must, false, true); b.Cyl(new Vector3(.52f, .95f, .1f), .075f, .05f, 10, KC.Must, KC.Must); b.Box(new Vector3(-1, -.3f, .1f), new Vector3(1, .08f, .62f), KC.Kai, KC.Kai, false);
            });
        }
        IEnumerator Saladus2()
        {
            KeldriUks(); var ku = hahmud["kustav"]; var ru = hahmud["ruudi"]; var R1 = read["S2a"]; float t0 = Time.time; kokku = oige = pausid = 0; kaart2 = KaartTaustal(2, 2); kaart3 = KaartTaustal(3, 2); palveKaib = true; naita = "ruudi"; var kk = On(keldriP + muurN * 2 + muurE * 1.9f); ku.Teleport(kk, U.Yaw(muurN)); ru.Teleport(On(keldriP + muurN * 3.2f - muurE * 2.4f), U.Yaw(muurN));
            yield return Mine(keldriP + muurN * 3.4f, 2.6f, "MINE LINNUSE KELDRI UKSE JUURDE", R1[0]); yield return Kohtu("kustav", "s2_kustav"); yield return Talk(R1[0]);
            var rp = K.transform.position - U.Flat(ku.Pos - K.transform.position).normalized * 1.15f; if (S.Walk(rp)) ru.Teleport(On(rp), U.Yaw(U.Flat(K.transform.position - rp))); K.Face(ru.Pos); Kaks(K.transform.position, ru.Pos, 4.6f, 1.2f); yield return new WaitForSeconds(.4f); ShotReq = "s2_ruudi"; yield return Talk(R1[1], R1[2], R1[3]); yield return Kuldne("HOIAME KÄEST KINNI"); ru.Anim("Happy"); yield return Kohtu("kustav"); yield return Talk(R1[4]); yield return Kuldne("VÕTA TASKULAMP"); Sfx.I.Play("tip", .8f, .7f);
            int n = Fookus.Pikkus(3, 6); hud.FadeTo = 1; yield return new WaitForSeconds(.7f); yield return Kelder(n); yield return Kaart2(n); Fookus.Lopp("saladus2", n, kokku, oige, pausid, Time.time - t0, 3, 6); palveKaib = false; P("saladus", 2); P("sal_t", G("tahti")); ku.Teleport(kustavP, U.Yaw(muurN)); naita = null; Tagasi();
        }
        // ---------- kelder ja taskulamp ----------
        class Ese { public GameObject G; public Vector3 P; public string L; public bool V; }
        static void KeldriRuum(KB b)
        {
            b.Box(new Vector3(-5.4f, -.4f, -.4f), new Vector3(5.4f, 0, 8), KC.Kai, KC.Kai, false, true); b.Box(new Vector3(-5.4f, 0, -.4f), new Vector3(5.4f, 3.6f, 0), KC.Kivisein, KC.Kivisein, false, true); b.Box(new Vector3(-5.4f, 0, 0), new Vector3(-5, 3.6f, 8), KC.Kivisein, KC.Kivisein, false, true); b.Box(new Vector3(5, 0, 0), new Vector3(5.4f, 3.6f, 8), KC.Kivisein, KC.Kivisein, false, true); b.Box(new Vector3(-5.4f, 0, 8), new Vector3(5.4f, 3.6f, 8.4f), KC.Kivisein, KC.Kivisein, false, true); b.Box(new Vector3(-5.4f, 3.5f, -.4f), new Vector3(5.4f, 3.9f, 8.4f), KC.Kivisein, KC.Kivisein, false, true);
            foreach (var z in new[] { .25f, 3.6f }) for (int i = 0; i < 12; i++) { float a = i * 15 * Mathf.Deg2Rad, c = (i + 1) * 15 * Mathf.Deg2Rad; Lohesaar.Beam(b, new Vector3(Mathf.Cos(a) * 4.9f, 1.3f + Mathf.Sin(a) * 2.1f, z), new Vector3(Mathf.Cos(c) * 4.9f, 1.3f + Mathf.Sin(c) * 2.1f, z), .17f, KC.Kai); } // võlvikaared
            foreach (var s in new[] { -4.9f, 4.9f }) foreach (var z in new[] { .25f, 3.6f }) b.Box(new Vector3(s - .2f, 0, z - .2f), new Vector3(s + .2f, 1.35f, z + .2f), KC.Kai, KC.Kai, false);
            System.Action<Vector3, float> tynn = (p, h) => { b.Cyl(p, .4f, h, 14, KC.Puit, KC.PuitTume); foreach (var y in new[] { .16f, h - .24f }) b.Cyl(p + Vector3.up * y, .43f, .07f, 14, KC.Must, KC.Must); }; tynn(new Vector3(-3.9f, 0, .75f), 1); tynn(new Vector3(-2.95f, 0, .7f), .92f); tynn(new Vector3(-4.3f, 0, 1.7f), .92f);
            System.Action<Vector3, float> kast = (p, w) => { b.Box(p - new Vector3(w, 0, w), p + new Vector3(w, w * 2, w), KC.Puit, KC.Puit, false); foreach (var s in new[] { -1f, 1f }) { b.Box(p + new Vector3(s * w - .05f, 0, w - .02f), p + new Vector3(s * w + .05f, w * 2, w + .03f), KC.PuitTume, KC.PuitTume, false, true); b.Box(p + new Vector3(-w, s > 0 ? w * 2 - .1f : 0, w - .02f), p + new Vector3(w, s > 0 ? w * 2 : .1f, w + .03f), KC.PuitTume, KC.PuitTume, false, true); } }; kast(new Vector3(2.5f, 0, .75f), .42f); kast(new Vector3(3.5f, 0, .8f), .45f); kast(new Vector3(3, .86f, .75f), .36f);
            foreach (var y in new[] { 1.15f, 1.95f }) { b.Box(new Vector3(-1.5f, y, 0), new Vector3(1.4f, y + .07f, .5f), KC.Puit, KC.PuitTume, false, true); foreach (var x in new[] { -1.3f, 1.2f }) b.Box(new Vector3(x - .04f, y - .3f, 0), new Vector3(x + .04f, y, .35f), KC.PuitTume, KC.PuitTume, false, true); }
            b.Cyl(new Vector3(1.1f, 1.22f, .25f), .11f, .3f, 10, KC.KlotsSin, KC.Must); b.Cyl(new Vector3(.8f, 1.22f, .22f), .08f, .22f, 10, KC.KlotsRoh, KC.Must); b.Cyl(new Vector3(-1.2f, 2.02f, .25f), .13f, .26f, 10, KC.KlotsPun, KC.Must); for (int i = 0; i < 4; i++) b.Box(new Vector3(.2f + i * .12f, 2.02f, .06f), new Vector3(.3f + i * .12f, 2.36f + (i % 2) * .05f, .34f), i % 2 == 0 ? KC.KlotsPun : KC.KlotsRoh, KC.Aar, false);
            for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; Lohesaar.Beam(b, new Vector3(4.25f, 2.45f, .06f), new Vector3(4.25f + Mathf.Cos(a) * .62f, 2.45f + Mathf.Sin(a) * .62f, .06f), .009f, KC.Aar); for (int k = 1; k < 4; k++) { float r = k * .18f, c = a + 60 * Mathf.Deg2Rad; Lohesaar.Beam(b, new Vector3(4.25f + Mathf.Cos(a) * r, 2.45f + Mathf.Sin(a) * r, .06f), new Vector3(4.25f + Mathf.Cos(c) * r, 2.45f + Mathf.Sin(c) * r, .06f), .006f, KC.Aar); } }
        }
        GameObject Kott(Vector3 p) { return Part("kott", p, 0, b => { b.Ball(new Vector3(0, .3f, 0), new Vector3(.36f, .33f, .3f), 10, KC.Karv); b.Cyl(new Vector3(0, .56f, 0), .1f, .16f, 8, KC.Karv, KC.Karv); b.Cyl(new Vector3(0, .58f, 0), .12f, .05f, 8, KC.PuitTume, KC.PuitTume); }); }
        GameObject Amblik(Vector3 p) { return Part("amblik", p, 0, b => { b.Ball(Vector3.zero, new Vector3(.13f, .12f, .12f), 10, KC.Must); b.Ball(new Vector3(0, -.13f, .04f), Vector3.one * .085f, 10, KC.Must); foreach (var s in new[] { -1f, 1f }) { b.Ball(new Vector3(s * .035f, -.14f, .115f), Vector3.one * .032f, 8, KC.Aar); b.Ball(new Vector3(s * .035f, -.145f, .14f), Vector3.one * .014f, 6, KC.Must); for (int i = 0; i < 4; i++) { float y = .07f - i * .06f; Lohesaar.Beam(b, new Vector3(s * .08f, y, .02f), new Vector3(s * .24f, y + .08f, .1f), .012f, KC.Must); Lohesaar.Beam(b, new Vector3(s * .24f, y + .08f, .1f), new Vector3(s * .33f, y - .08f, .02f), .01f, KC.Must); } } }); }
        GameObject Paber(Vector3 p, int nr)
        {
            var m = new MeshB(); var a = new Vector3(-.24f, 0, .05f); var b = new Vector3(.22f, .01f, .06f); var c = new Vector3(.25f, .36f, -.1f); var d = new Vector3(-.2f, .34f, -.09f); var nn = new Vector3(0, .4f, .92f); m.Quad(a, b, c, d, nn, Pal.Uv(U.Hex("#e9d6a6")), 0, true); System.Func<float, float, Vector3> P = (u, v) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), v) + nn * .006f;
            for (int i = 0; i < 3; i++) { float v = .22f + i * .24f, w = .7f - .18f * ((i + nr) % 3); m.Quad(P(.14f, v), P(.14f + w, v + .05f), P(.14f + w, v + .1f), P(.14f, v + .05f), nn, Pal.Uv(U.Hex(i == nr % 3 ? "#b5402e" : "#6d4a2a")), 0, true); } var g = m.Go("kaarditykk", transform, Pal.Mat); g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, (U.Hash(nr, 1, 91) - .5f) * 40, 0); return g;
        }
        IEnumerator Kelder(int n)
        {
            var R1 = read["S2b"]; var o = new Vector3(muurP.x, 320, muurP.z); var kp0 = K.transform.position; float ky0 = K.Yaw; kelder = Part("kelder", o, 0, KeldriRuum); bool sab = loheSabas; loheSabas = false; var lo = hahmud["lohe"].gameObject; var ru = hahmud["ruudi"]; K.enabled = false; K.transform.position = o + new Vector3(-2.95f, 0, 4); K.transform.rotation = Quaternion.Euler(0, 165, 0); System.Action<bool> ruT = on => { if (ru.C != null) ru.C.enabled = on; else ru.L.enabled = on; }; ruT(false); ru.gameObject.transform.position = o + new Vector3(-3.95f, 0, 4.1f); ru.gameObject.transform.rotation = Quaternion.Euler(0, 160, 0); if (Ber != null) Ber.gameObject.SetActive(false); var lp0 = lo.transform.position; hahmud["lohe"].Teleport(lp0 + Vector3.down * 300, 0);
            taskulamp = new GameObject("taskulamp").AddComponent<Light>(); taskulamp.transform.SetParent(kelder.transform, false); taskulamp.type = LightType.Spot; taskulamp.range = 16; taskulamp.spotAngle = 27; taskulamp.innerSpotAngle = 15; taskulamp.intensity = 95; taskulamp.color = new Color(1, .93f, .76f); taskulamp.shadows = LightShadows.None; var tl = new GameObject("kuma").AddComponent<Light>(); tl.transform.SetParent(kelder.transform, false); tl.transform.localPosition = new Vector3(-2.6f, 2.2f, 5.2f); tl.range = 5; tl.intensity = 2.2f; tl.color = new Color(.7f, .8f, 1);
            var cp = o + new Vector3(0, 1.95f, 7.3f); var lk = o + new Vector3(0, 1.35f, 0); CamRig.I.Shot(q => cp, q => lk, 58); var juur = (RectTransform)hud.Play; var kohad = new List<Vector3> { new Vector3(-2.95f, .95f, .75f), new Vector3(-.5f, 1.24f, .3f), new Vector3(3, 1.6f, .85f), new Vector3(-1.75f, .02f, 1.2f), new Vector3(-.55f, 2.04f, .3f), new Vector3(1.75f, .02f, 1.7f), new Vector3(4.2f, .02f, 1.9f), new Vector3(.1f, .02f, .7f) }.OrderBy(x => Random.value).ToList(); if (Auto) kohad = kohad.OrderBy(x => x.x).ToList();
            var es = new List<Ese>(); for (int i = 0; i < n; i++) { var p = o + kohad[i]; es.Add(new Ese { G = Paber(p, i), P = p + Vector3.up * .18f, L = "tykk" }); } foreach (var p in new[] { new Vector3(1.05f, 0, .65f), new Vector3(-1, 0, .6f), new Vector3(4.35f, 0, 1.05f) }) es.Add(new Ese { G = Kott(o + p), P = o + p + Vector3.up * .3f, L = "kott" }); var ap = o + new Vector3(4.25f, 2.45f, .15f); es.Add(new Ese { G = Amblik(ap), P = ap, L = "amblik" });
            keldris = true; yield return new WaitForSeconds(.3f); hud.FadeTo = 0; var siht2 = o + new Vector3(-1, 1.2f, .2f); var ring = OppeUi.Ring(juur, "valgusring", new Color(1, .95f, .75f, .02f)); ring.raycastTarget = false; OppeUi.At(ring.rectTransform, MID, Vector2.zero, new Vector2(300, 300)); int leitud = 0; float kestab = 0, aeg = 0, valeT = 0; Ese ees = null; int robotI = 0; bool esimene = true; StartCoroutine(KeldriJutt(R1[0], R1[1])); hud.Hint("OTSI KAARDI TÜKKE: 0 / " + n); ShotReq = "s2_kelder"; var robJrk = new List<Ese> { es[n], es[es.Count - 1] }; robJrk.AddRange(es.Take(n));
            var tas = new Plane(Vector3.forward, o + new Vector3(0, 0, .5f)); while (leitud < n)
            {
                float dt = Time.deltaTime; aeg += dt; valeT -= dt; if (Auto) { while (robotI < robJrk.Count && robJrk[robotI].V) robotI++; if (robotI < robJrk.Count) siht2 = Vector3.MoveTowards(siht2, robJrk[robotI].P, dt * 7); }
                else if (Input.GetMouseButton(0) || Input.touchCount > 0) { var m = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition; var r = CamRig.I.Cam.ScreenPointToRay(m); float t; if (tas.Raycast(r, out t)) { var q = r.GetPoint(t); if (q.y < o.y) q = r.GetPoint((o.y - r.origin.y) / r.direction.y); siht2 = q; } }
                var lpz = cp + new Vector3(-.5f, -.35f, -.2f); taskulamp.transform.position = lpz; taskulamp.transform.rotation = Quaternion.LookRotation(siht2 - lpz); var sp = Ekraanil(juur, siht2); ring.rectTransform.localPosition = new Vector3(sp.x, sp.y, 0); Ese l = null; float bd = 120; foreach (var e in es) if (!e.V) { float d = (Ekraanil(juur, e.P) - sp).magnitude; if (d < bd) { bd = d; l = e; } }
                if (l != ees) { ees = l; kestab = 0; } if (l != null && !raagib) { kestab += dt; ring.color = new Color(1, .95f, .75f, .08f * Mathf.Clamp01(kestab / .6f)); ring.rectTransform.localScale = Vector3.one * (1 - .25f * Mathf.Clamp01(kestab / .6f)); } else { ring.color = new Color(1, .95f, .75f, 0); ring.rectTransform.localScale = Vector3.one; }
                if (l != null && kestab > .6f && !raagib)
                {
                    kestab = 0; if (l.L == "tykk") { l.V = true; leitud++; Sfx.I.Play("chime", .8f, 1 + leitud * .06f); hud.Hint("OTSI KAARDI TÜKKE: " + leitud + " / " + n); StartCoroutine(Kotti(l.G, cp)); if (leitud == 1) ShotReq = "s2_tykk"; if (leitud < n) { if (esimene) { esimene = false; yield return Talk(R1[2]); } else Arv(leitud); } }
                    else if (l.L == "amblik") { l.V = true; ru.Anim("Happy"); ShotReq = "s2_amblik"; yield return Talk(R1[4], R1[5]); } else if (valeT <= 0) { l.V = Auto; valeT = 8; yield return Talk(R1[3]); }
                }
                foreach (var e in es) if (e.L == "amblik") e.G.transform.position = e.P + Vector3.up * Mathf.Sin(aeg * 1.8f) * .07f; yield return null;
            }
            while (raagib) yield return null; hud.Hint(""); yield return Talk(R1[6]); Destroy(ring.gameObject); hud.FadeTo = 1; yield return new WaitForSeconds(.7f); keldris = false; foreach (var e in es) if (e.G != null) Destroy(e.G); Destroy(kelder); kelder = null; K.enabled = true; K.Teleport(kp0, ky0); ruT(true); ru.Teleport(On(keldriP + muurN * 2.6f - muurE * 1.7f), U.Yaw(muurN)); if (Ber != null) { Ber.gameObject.SetActive(true); Ber.Teleport(On(kp0 - K.transform.forward * 1.6f)); } loheSabas = sab; hahmud["lohe"].Teleport(lp0, 0); Tagasi(); yield return Laeb(); hud.FadeTo = 0;
        }
        IEnumerator KeldriJutt(params string[] l) { yield return Talk(l); }
        IEnumerator Kotti(GameObject g, Vector3 c) { float t = 0; var a = g.transform.position; while (t < .7f && g != null) { t += Time.deltaTime; float k = U.Smooth(t / .7f); g.transform.position = Vector3.Lerp(a, c + new Vector3(0, -.75f, -1.2f), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .3f; yield return null; } if (g != null) Destroy(g); }
        bool keldris;
        void KeldriKaader()
        {
            if (!keldris) return; Env.I.Sun.intensity = 0; RenderSettings.ambientSkyColor = new Color(.27f, .3f, .43f); RenderSettings.ambientEquatorColor = new Color(.21f, .23f, .32f); RenderSettings.ambientGroundColor = new Color(.15f, .15f, .2f); RenderSettings.fogColor = new Color(.02f, .02f, .04f);
        }

        // ---------- pusle: vana kaart ----------
        public class KaardiTykk : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public System.Action<bool, Vector2> Lahti; public bool Lukus; Vector2 nihe, algus; RectTransform r, v; void Awake() { r = (RectTransform)transform; v = (RectTransform)r.parent; }
            bool Pt(PointerEventData e, out Vector2 q) { return RectTransformUtility.ScreenPointToLocalPointInRectangle(v, e.position, e.pressEventCamera, out q); }
            public void OnPointerDown(PointerEventData e) { Vector2 q; if (Lukus || !Pt(e, out q)) return; algus = q; nihe = (Vector2)r.localPosition - q; r.SetAsLastSibling(); }
            public void OnDrag(PointerEventData e) { Vector2 q; if (!Lukus && Pt(e, out q)) r.localPosition = q + nihe; }
            public void OnPointerUp(PointerEventData e) { Vector2 q; if (Lukus || !Pt(e, out q)) return; Lahti((q - algus).magnitude < 26, r.localPosition); }
        }
        /// vana kaart: pärgament, vallikraav, linnus, torn tiivulise varjuga, punane rist kraavi ääres
        static System.Threading.Tasks.Task<Color[]> KaartTaustal(int vw, int vh) { var v = new[] { "#ead7a8", "#5b3b20", "#7fb0bd", "#b9c489", "#cdbd95", "#b5573c", "#c4261d", "#2b2238" }.Select(U.Hex).ToArray(); return System.Threading.Tasks.Task.Run(() => VanaKaart(vw, vh, v)); }
        static Texture2D KaartTex(Color[] px, int vw, int vh) { var t = new Texture2D(vw * 256, vh * 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixels(px); t.Apply(false); return t; }
        static Color[] VanaKaart(int vw, int vh, Color[] v)
        {
            int W = vw * 256, Hh = vh * 256; var px = new Color[W * Hh]; float asp = (float)vw / vh; Color per = v[0], tint = v[1], vesi = v[2], muru = v[3], kivi = v[4], kat = v[5], pun = v[6], must = v[7];
            System.Func<Vector2, Vector2, Vector2, float> sd = (p, a, b) => { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }; System.Func<Vector2, Vector2, Vector2, float> kast = (p, c, h) => { var d = new Vector2(Mathf.Abs(p.x - c.x) - h.x, Mathf.Abs(p.y - c.y) - h.y); return Mathf.Max(d.x, d.y); };
            var T = new Vector2(-.15f, .1f); // torni alus; kaardi ühik: kõrgus −1 … 1
            for (int y = 0; y < Hh; y++) for (int x = 0; x < W; x++)
                {
                    var p = new Vector2(((x + .5f) / W * 2 - 1) * asp, (y + .5f) / Hh * 2 - 1); float n = U.Noise(p.x * 5 + 9, p.y * 5 + 4, 33), n2 = U.Noise(p.x * 22, p.y * 22, 34); var c = per * (.9f + n * .14f + (n2 - .5f) * .06f); float w = (n - .5f) * .05f;
                    System.Action<float, Color> ala = (d, k) => { if (d < 0) c = Color.Lerp(c, k * (.92f + n2 * .14f), .85f); if (Mathf.Abs(d) < .012f) c = tint; };
                    float kr = kast(p, new Vector2(0, -.02f), new Vector2(.82f, .72f)) + w; ala(kr, vesi); if (kr < -.05f && Mathf.Sin(p.y * 60 + Mathf.Sin(p.x * 14) * 1.6f) > .93f) c = Color.Lerp(c, Color.white, .35f); ala(kast(p, new Vector2(0, -.02f), new Vector2(.62f, .52f)) + w, muru); ala(kast(p, new Vector2(.02f, -.14f), new Vector2(.4f, .26f)), kivi); ala(kast(p, new Vector2(.02f, -.14f), new Vector2(.2f, .1f)), per); // kraav, vall, linnus, sisehoov
                    ala(kast(p, T + new Vector2(0, .12f), new Vector2(.17f, .3f)), kivi); { float ty = p.y - (T.y + .42f); float d = Mathf.Max(-ty, Mathf.Abs(p.x - T.x) - (.22f - ty * .75f)); ala(d, kat); } ala(kast(p, new Vector2(.36f, .02f), new Vector2(.11f, .14f)), kivi); { float ty = p.y - .16f; ala(Mathf.Max(-ty, Mathf.Abs(p.x - .36f) - (.15f - ty * .8f)), kat); }
                    {   // tiivuline vari tornis: keha, kael, saba, kaks tiiba
                        var q = p - (T + new Vector2(0, .14f)); float d = Mathf.Min((new Vector2(q.x / .05f, q.y / .09f).magnitude - 1) * .05f, sd(q, new Vector2(0, .06f), new Vector2(.05f, .15f)) - .022f); d = Mathf.Min(d, (q - new Vector2(.07f, .165f)).magnitude - .032f); d = Mathf.Min(d, sd(q, new Vector2(0, -.07f), new Vector2(-.09f, -.13f)) - .014f); float ax = Mathf.Abs(q.x); if (ax > .02f && ax < .15f) { float yl = .13f - Mathf.Abs(ax - .1f) * .9f, al = .02f + .035f * Mathf.Abs(Mathf.Sin(ax * 62)); d = Mathf.Min(d, Mathf.Max(q.y - yl, al - q.y)); } if (d < 0) c = must;
                    }
                    { var q = p - new Vector2(.72f, -.5f); float d = Mathf.Min(sd(q, new Vector2(-.085f, -.085f), new Vector2(.085f, .085f)), sd(q, new Vector2(-.085f, .085f), new Vector2(.085f, -.085f))); if (d < .026f) c = pun; } // rist vallikraavi müüri ääres
                    { var q = p - new Vector2(-.72f * Mathf.Max(1, asp * .86f), .8f); if (asp > 1.2f) { float r = q.magnitude; if (Mathf.Abs(r - .12f) < .008f || sd(q, new Vector2(0, -.15f), new Vector2(0, .15f)) < .008f || sd(q, new Vector2(-.15f, 0), new Vector2(.15f, 0)) < .008f) c = tint; if (Mathf.Abs(q.x) < (.15f - q.y) * .35f && q.y > .02f && q.y < .15f) c = pun; } }
                    { float yy = p.y + .02f, xr = p.x; if (xr > .62f && Mathf.Abs(yy) < .07f) { c = Color.Lerp(per, kivi, .5f); if (Mathf.Abs(Mathf.Abs(yy) - .07f) < .012f) c = tint; } } float aar = Mathf.Min(asp - Mathf.Abs(p.x), 1 - Mathf.Abs(p.y)); c *= Mathf.Lerp(.72f, 1, Mathf.Clamp01(aar * 8)); c.a = 1; px[y * W + x] = c;
                }
            return px;
        }
        IEnumerator Kaart2(int n)
        {
            var R1 = read["S2c"]; yield return Kohtu("kustav"); GameObject g; var l = Leht("VANA KAART", out g); int vw = n > 4 ? 3 : 2, vh = 2; float s = 268; while (!kaart3.IsCompleted || !kaart2.IsCompleted) yield return null; var suurT = KaartTex(kaart3.Result, 3, 2); var tx = vw == 3 ? suurT : KaartTex(kaart2.Result, 2, 2); var c0 = new Vector2(vw == 3 ? -330 : -420, -85); System.Func<int, Vector2> pesa = i => c0 + new Vector2((i % vw - (vw - 1) * .5f) * s, (i / vw - .5f) * s); var alus = OppeUi.Box(l, "alus", OppeUi.PargTume, false); alus.raycastTarget = false; OppeUi.At(alus.rectTransform, MID, c0, new Vector2(vw * s + 22, vh * s + 22)); var sees = OppeUi.Box(l, "sees", OppeUi.Parg, false); sees.raycastTarget = false; OppeUi.At(sees.rectTransform, MID, c0, new Vector2(vw * s, vh * s));
            int N = vw * vh, paigas = 0, vale = 0; var tk = new List<KaardiTykk>(); var poore = new int[N]; var koht = new bool[N]; var servad = new Image[N]; for (int i = 0; i < N; i++) { var b = OppeUi.Box(l, "pesa" + i, new Color(.42f, .28f, .15f, .13f), false); b.raycastTarget = false; OppeUi.At(b.rectTransform, MID, pesa(i), new Vector2(s - 8, s - 8)); servad[i] = b; } var jrk = Enumerable.Range(0, N).OrderBy(i => U.Hash(i, n, 63)).ToList(); var kaes = jrk.Take(n).ToList();
            System.Func<int, Vector2> kandik = i => { int k = kaes.IndexOf(i); float x0 = vw == 3 ? 300 : 130; return new Vector2(x0 + k % 2 * 290 + (n <= 4 ? 60 : 0), (n > 4 ? 145 : 45) - k / 2 * (n > 4 ? 225 : 285)); }; float vs = n > 4 ? .76f : .92f;
            for (int i = 0; i < N; i++)
            {
                int q = i; var r = OppeUi.Raw(l, tx, new Vector2(s, s)); r.uvRect = new Rect((float)(i % vw) / vw, (float)(i / vw) / vh, 1f / vw, 1f / vh); r.raycastTarget = true; var t = r.gameObject.AddComponent<KaardiTykk>(); tk.Add(t); bool k = kaes.Contains(i); if (!k) { OppeUi.At(r.rectTransform, MID, pesa(i), new Vector2(s, s)); t.Lukus = true; paigas++; continue; }
                OppeUi.At(r.rectTransform, MID, kandik(i), new Vector2(s, s)); r.rectTransform.localScale = Vector3.one * vs; poore[i] = Fookus.Kergem ? 0 : Mathf.Max(0, (kaes.IndexOf(i) * 7 + n) % 4 - (Fookus.Span < 5 ? 1 : 0)); r.rectTransform.localRotation = Quaternion.Euler(0, 0, poore[i] * 90);
                t.Lahti = (tapp, p) =>
                {
                    if (t.Lukus) return; var rt = (RectTransform)t.transform; if (tapp) { poore[q] = (poore[q] + 3) % 4; Sfx.I.Play("tip", .5f, 1.2f); rt.localRotation = Quaternion.Euler(0, 0, poore[q] * 90); if (koht[q]) p = pesa(q); else { rt.localPosition = new Vector3(kandik(q).x, kandik(q).y, 0); return; } }
                    int lah = -1; float bd = s * .62f; for (int j = 0; j < N; j++) { float d = (pesa(j) - p).magnitude; if (d < bd && !tk[j].Lukus) { bd = d; lah = j; } } if (lah == q) { koht[q] = true; rt.localPosition = new Vector3(pesa(q).x, pesa(q).y, 0); rt.localScale = Vector3.one; if (poore[q] == 0) { t.Lukus = true; servad[q].color = Color.clear; paigas++; kokku++; oige++; Sfx.I.Play("chime", .8f, 1 + paigas * .05f); } else { rt.localScale = Vector3.one * .93f; servad[q].color = new Color(1, .78f, .2f, .9f); if (!raagib) StartCoroutine(Talk(R1[1])); } }
                    else { koht[q] = false; if (lah >= 0) { vale++; kokku++; Sfx.I.Play("tip", .5f, .7f); if (vale % 3 == 0) servad[q].color = new Color(1, .78f, .2f, .9f); } rt.localScale = Vector3.one * vs; StartCoroutine(Lenda(rt, kandik(q))); }
                };
            }
            yield return Talk(R1[0]); yield return Pilt("s2_pusle"); int ri = 0; yield return Oota(() => paigas >= N, .25f, () => { var i = kaes[ri % n]; if (tk[i].Lukus) { ri++; return; } if (poore[i] != 0) tk[i].Lahti(true, tk[i].transform.localPosition); else tk[i].Lahti(false, pesa(i) + Vector2.one * 20); if (tk[i].Lukus) ri++; }); Vastus(vale <= 1);
            // terve kaart suureks, siis tornivari ja rist
            while (raagib) yield return null; foreach (var t in tk) Destroy(t.gameObject); foreach (var b in servad) Destroy(b.gameObject); Destroy(alus.gameObject); Destroy(sees.gameObject); var suur = OppeUi.Raw(l, suurT, new Vector2(900, 600)); OppeUi.At(suur.rectTransform, MID, new Vector2(0, -75), new Vector2(900, 600)); float a = 0; while (a < .5f) { a += Time.deltaTime; suur.rectTransform.localScale = Vector3.one * Mathf.Lerp(.7f, 1, U.EaseOutBack(Mathf.Clamp01(a / .5f))); yield return null; } Sfx.I.Play("chime", 1); yield return Pilt("s2_kaart"); yield return Talk(R1[2]);
            System.Func<Vector2, float, Image> rong = (p, d) => { var r = OppeUi.Ring(suur.transform, "ring", new Color(1, .82f, .2f, .38f)); r.raycastTarget = false; OppeUi.At(r.rectTransform, MID, p * 300, new Vector2(d, d)); return r; }; var r1 = rong(new Vector2(-.15f, .24f), 200); ShotReq = "s2_vari"; yield return Talk(R1[3]); Destroy(r1.gameObject); r1 = rong(new Vector2(.72f, -.5f), 150); yield return Talk(R1[4], R1[5]); Destroy(r1.gameObject); Sulge(g); Destroy(tx); Destroy(suurT); kaart2 = kaart3 = null; yield return Kohtu("kustav"); yield return Talk(R1[6]); StartCoroutine(Konfetid(K.transform.position + Vector3.up * 2)); yield return Talk(R1[7]);
        }
    }
}
