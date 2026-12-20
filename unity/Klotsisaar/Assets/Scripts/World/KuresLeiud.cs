// Peidetud asjad (O-299): igal hommikul peidetakse linna 3–5 asja (lohemunad ja kaardikillud) majaseinte äärde 15–130 m raekoja platsist.
// Peidukoht tuleb majade servadest (sadu kohti), päeva järgi juhuslik. Klotsu korjab asja, kui kõnnib selle juurde (1,4 m).
// Muna läheb pessa ja koorub järgmisel hommikul väikeseks elukaks, kes jääb raekoja platsi ümber elama (kollektsioon kasvab).
// 4 kaardikillust tuleb aardekaart → aardekirst (kuldmuna + 10 münti). Nina-nupp: lohepoeg nuusutab ja helendavad jäljed näitavad suunda.
// Laused: Resources/Kures/lugu_leiud.json, hääled Voice/index_leiud. Robot: -seq kuresleiud (peidab, leiab kõik, aare, järgmine hommik koorumine).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        class Peidus { public string K; public Vector3 P; public GameObject G; }
        class Elukas { public int C; public GameObject G; public Vector3 Kodu, Siht; public float Oota; }
        readonly List<Peidus> peidus = new List<Peidus>(); readonly List<Elukas> elukad = new List<Elukas>(); readonly List<GameObject> ninaJaljed = new List<GameObject>();
        Dictionary<string, object> leiuRead; bool leiab, nuusib; float viimaneLeid; Plaat ninaPl; public bool LeidRobot;
        static readonly KC[] MUNA_V = { KC.KlotsPun, KC.KlotsSin, KC.KlotsRoh, KC.KlotsKol, KC.LehtRoosa, KC.LimusSin, KC.Pilv, KC.Kuld };

        static int Hash(string s) { int h = 17; unchecked { foreach (char c in s) h = h * 31 + c; } return h & 0x7fffffff; }
        string LR(string k, int i = -1)
        {
            if (leiuRead == null) { var ta = Resources.Load<TextAsset>("Kures/lugu_leiud"); leiuRead = ta != null ? OJson.O(OJson.Parse(ta.text), "read") : null; if (leiuRead == null) leiuRead = new Dictionary<string, object>(); }
            object v; if (!leiuRead.TryGetValue(k, out v)) return k; var l = v as List<object>; if (l != null) return l.Count == 0 ? k : l[Mathf.Clamp(i, 0, l.Count - 1)] as string; return v as string;
        }

        /// peidukohad: majaseina äärde, kõndimiskõlblik, mitte autoteel, üksteisest ≥ 20 m
        List<Vector3> Peidukohad(System.Random r, int n, Vector3 eemal, float kaugus = .9f)
        {
            var res = new List<Vector3>(); var c = new Vector2(tahvelP.x, tahvelP.z);
            var hl = S.Hooned.Where(h => h.p != null && h.p.Length >= 3 && (h.bb.center - c).magnitude < 130 && (h.bb.center - c).magnitude > 15).ToList(); if (hl.Count == 0) return res;
            for (int tr = 0; tr < 600 && res.Count < n; tr++)
            {
                var h = hl[r.Next(hl.Count)]; int i = r.Next(h.p.Length); var a = h.p[i]; var b = h.p[(i + 1) % h.p.Length]; var e = b - a; if (e.magnitude < 2.5f) continue;
                var m = Vector2.Lerp(a, b, .2f + (float)r.NextDouble() * .6f); var nr = new Vector2(e.y, -e.x).normalized; bool ok = false; Vector3 p = Vector3.zero;
                foreach (var sg in new[] { 1f, -1f }) { var q = m + nr * sg * kaugus; var p3 = new Vector3(q.x, 0, q.y); var p4 = p3 + new Vector3(nr.x, 0, nr.y) * sg * 1.3f; if (S.Walk(p3) && S.Walk(p4) && S.Walk(p3 + new Vector3(e.x, 0, e.y).normalized * .6f) && S.Walk(p3 - new Vector3(e.x, 0, e.y).normalized * .6f)) { p = p3; ok = true; break; } }
                if (!ok || res.Any(x => U.Flat(x - p).sqrMagnitude < 400) || U.Flat(p - tahvelP).sqrMagnitude < 100 || U.Flat(p - eemal).sqrMagnitude < 64) continue;
                res.Add(On(p));
            }
            return res;
        }

        GameObject TeePeidus(Peidus x)
        {
            float yaw = Hash(x.K + x.P.x) % 360; GameObject g;
            if (Sisu(x.K)[0] == 'm') { int c = int.Parse(Sisu(x.K).Substring(1)); g = Part("leid_muna", x.P, yaw, b => { b.Ball(new Vector3(0, .05f, 0), new Vector3(.26f, .07f, .26f), 9, KC.Poosas); b.Ball(new Vector3(0, .24f, 0), new Vector3(.15f, .2f, .15f), 10, MUNA_V[c]); }); }
            else g = Part("leid_kild", x.P, yaw, b => { b.Box(new Vector3(-.22f, .02f, -.16f), new Vector3(.22f, .05f, .16f), KC.Liiv, KC.Liiv, false, true); b.Box(new Vector3(-.06f, .05f, -.06f), new Vector3(.06f, .056f, .06f), KC.KlotsPun, KC.KlotsPun, false, true); });
            var mb = new MeshB(); mb.Sphere(Vector3.zero, new Vector3(.08f, .08f, .08f), 6, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); var s = mb.Go("sade", g.transform, Mats.Emit(Texture2D.whiteTexture, new Color(1, .9f, .5f), new Color(2.6f, 2.1f, 1)));
            s.transform.localPosition = new Vector3(0, .75f, 0); return g;
        }
        void SalvestaPeidus() { PSet("peidus", string.Join("|", peidus.Select(x => x.K + ":" + x.P.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ":" + x.P.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ":" + x.P.y.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).ToArray())); }
        void PuhastaPeidus() { foreach (var x in peidus) if (x.G != null) Destroy(x.G); peidus.Clear(); }

        /// mängu algus: tänased peidetud asjad ja elukad tagasi
        void LaeLeiud()
        {
            PuhastaPeidus(); if (PS("peid_paev") == Tana()) foreach (var s in PS("peidus").Split('|')) { var a = s.Split(':'); if (a.Length < 3) continue; float x, z; if (!float.TryParse(a[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x) || !float.TryParse(a[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out z)) continue; var pd = new Peidus { K = a[0], P = On(new Vector3(x, 0, z)) }; float y; if (a.Length > 3 && float.TryParse(a[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y)) pd.P.y = y; pd.G = TeePeidus(pd); LisaJaa(pd); peidus.Add(pd); }
            foreach (var e in elukad) Destroy(e.G); elukad.Clear(); var l = Hulk("elukad"); for (int i = Mathf.Max(0, l.Count - 16); i < l.Count; i++) { int c; if (int.TryParse(l[i], out c)) TeeElukas(c, i, null); }
            viimaneLeid = Time.time;
        }

        IEnumerator PeidaPaev()
        {
            var r = new System.Random(Hash(Tana() + "peida")); int n = 3 + r.Next(3); var kohad = Peidukohad(r, n, K.transform.position); PuhastaPeidus();
            var uued = new List<Peidus>(); for (int i = 0; i < kohad.Count; i++) { string k = i == 1 ? "k" : i == 0 || r.Next(2) == 0 ? "m" + r.Next(7) : "k"; uued.Add(new Peidus { K = k, P = kohad[i] }); }
            LisaEri(r, uued); foreach (var pd in uued) { pd.G = TeePeidus(pd); LisaJaa(pd); peidus.Add(pd); } // O-301 oskuste asjad
            SalvestaPeidus(); PSet("peid_paev", Tana()); viimaneLeid = Time.time; Debug.Log("[K] leiud peidetud " + peidus.Count + ": " + string.Join(" ", peidus.Select(x => x.K).ToArray()));
            if (peidus.Count == 0) yield break; yield return Talk(LR("peitu")); if (G("nina_opp") == 0) { P("nina_opp", 1); yield return Talk(LR("nina")); }
        }

        void LeidKaader(Vector3 kp)
        {
            float t = Time.time;
            foreach (var x in peidus) if (x.G != null) { bool v = U.Flat(x.P - kp).sqrMagnitude < 3600; if (x.G.activeSelf != v) x.G.SetActive(v); if (v) { var s = x.G.transform.Find("sade"); if (s != null) { s.localScale = Vector3.one * (.6f + .6f * Mathf.Abs(Mathf.Sin(t * 2.6f + x.P.x))); s.localPosition = new Vector3(0, .75f + Mathf.Sin(t * 1.7f + x.P.z) * .12f, 0); } } }
            foreach (var e in elukad) ElukaSamm(e, kp);
            bool film = CamRig.I != null && CamRig.I.Film; bool naha = PaevOn && peidus.Count > 0 && G("ohtu") > 0 && !film && lehtJutt == null && !nuusib;
            if (ninaPl == null && naha) { ninaPl = OppeUi.TeePlaat(hud.Play, "nina", OppeUi.KuldHele, OppeUi.Kuld, OppeUi.KuldTume, 8, false, () => { if (!nuusib && !raagib) StartCoroutine(Nuusuta()); }); OppeUi.At(ninaPl.Root, new Vector2(0, 1), new Vector2(92, -430), new Vector2(118, 118)); var tx = OppeUi.Emoji("👃") ?? OppeUi.Emoji("🐉"); if (tx != null) { var im = OppeUi.Raw(ninaPl.Sisu, tx, new Vector2(84, 84)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(84, 84)); } }
            if (ninaPl != null) { if (ninaPl.Root.gameObject.activeSelf != naha) ninaPl.Root.gameObject.SetActive(naha); Kuma(ninaPl, naha && t - viimaneLeid > 90 && Mathf.Sin(t * 4) > 0); }
            for (int i = ninaJaljed.Count - 1; i >= 0; i--) if (ninaJaljed[i] == null) ninaJaljed.RemoveAt(i);
            OskusKaader(kp, film);
            if (leiab || raagib || lehtJutt != null || film || peidus.Count == 0) return;
            foreach (var x in peidus) if (!Eri(x.K) && U.Flat(x.P - kp).sqrMagnitude < 1.96f && Mathf.Abs(x.P.y - kp.y) < 2.5f) { StartCoroutine(Leiti(x)); break; }
        }

        IEnumerator Leiti(Peidus x)
        {
            leiab = true; peidus.Remove(x); SalvestaPeidus(); viimaneLeid = Time.time; Sfx.I.Play("chime", .8f); StartCoroutine(Konfetid(x.P + Vector3.up * .3f));
            var g = x.G; float t0 = Time.time; var a = g.transform.position; while (Time.time - t0 < .6f) { g.transform.position = Vector3.Lerp(a, K.transform.position + Vector3.up * (K.Height + .4f), (Time.time - t0) / .6f); yield return null; } Destroy(g);
            if (x.K[0] == 'm') { var l = Hulk("pesas"); l.Add(x.K.Substring(1)); HulgaPane("pesas", l); yield return Talk(LR("muna")); }
            else { P("killud", G("killud") + 1); int k = G("killud"); yield return Talk(LR("kild")); if (k < 4) yield return Talk(LR("kild_n", k - 1)); else yield return Talk(LR("kaart")); }
            if (peidus.Count == 0) { StartCoroutine(Konfetid(K.transform.position + Vector3.up)); yield return Talk(LR("koik")); }
            Debug.Log("[K] leid " + x.K + ", alles " + peidus.Count + ", killud " + G("killud") + ", pesas " + Hulk("pesas").Count); leiab = false;
        }

        /// lohepoeg nuusutab: läheb lähima asja poole ja helendavad jäljed näitavad teed (25 m)
        IEnumerator Nuusuta()
        {
            if (nuusib || peidus.Count == 0) yield break; nuusib = true; var kp = K.transform.position; var x = peidus.OrderBy(q => U.Flat(q.P - kp).sqrMagnitude).First(); Sfx.I.Play("tip", .5f);
            LoheViil.Hahm lo; if (hahmud.TryGetValue("lohe", out lo) && lo.gameObject.activeInHierarchy) { var d = U.Flat(x.P - kp).normalized; var to = On(kp + d * 2.2f); if (S.Walk(to)) lo.GoTo(to, 3); }
            List<Vector3> r = null; yield return tee.Otsi(kp, x.P, q => r = q); if (r == null) r = new List<Vector3> { x.P }; var pts = new List<Vector3> { kp }; pts.AddRange(r);
            var mat = Mats.Emit(Texture2D.whiteTexture, new Color(1, .85f, .4f), new Color(2.2f, 1.7f, .6f)); float L = 0; int nn = 0;
            for (int i = 0; i + 1 < pts.Count && L < 25; i++) { var a = pts[i]; var b = pts[i + 1]; float sl = (b - a).magnitude; for (float s = 1.2f - (L % 1.2f); s < sl && L + s < 25; s += 1.2f) { var p = On(Vector3.Lerp(a, b, s / sl)); var mb = new MeshB(); mb.Sphere(Vector3.zero, new Vector3(.13f, .06f, .13f), 6, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); var g = mb.Go("ninajalg", transform, mat); g.transform.position = p + Vector3.up * .1f; g.transform.localScale = Vector3.one * 1.5f; ninaJaljed.Add(g); Destroy(g, 9 + nn * .08f); nn++; } L += sl; }
            Debug.Log("[K] nuusk → " + x.K + " " + U.Flat(x.P - kp).magnitude.ToString("0") + " m, jälgi " + nn); yield return Talk(LR("nuusk")); nuusib = false;
        }

        // ---------- aare ----------
        bool AareValmis() { return PaevOn && G("killud") >= 4 && !leiab && G("ohtu") > 0; }
        IEnumerator Aare()
        {
            var kohad = Peidukohad(new System.Random(Hash("aare" + G("aare_n") + Tana())), 1, K.transform.position); if (kohad.Count == 0) { Vigu.Add("aare: kohta pole"); P("killud", G("killud") - 4); yield break; } var ap = kohad[0];
            GameObject g; var l = Leht("AARDEKAART", out g); bool ok = false; var kb = new Plaat[4];
            for (int i = 0; i < 4; i++) { kb[i] = Kaart(l, "", "🧩", new Vector2((i % 2 - .5f) * 520 + (i % 2 == 0 ? -160 : 160), 120 - i / 2 * 230 + (i < 2 ? 40 : -40)), new Vector2(200, 200), () => { }); }
            yield return Talk(LR("kaart")); float t0 = Time.time; var p0 = kb.Select(k => k.Root.anchoredPosition).ToArray();
            while (Time.time - t0 < .9f) { float u = U.Smooth((Time.time - t0) / .9f); for (int i = 0; i < 4; i++) kb[i].Root.anchoredPosition = Vector2.Lerp(p0[i], new Vector2((i % 2 - .5f) * 200, 60 - (i / 2 - .5f) * 200), u); yield return null; }
            foreach (var k in kb) Destroy(k.Root.gameObject); var tx = OppeUi.Emoji("🗺️") ?? OppeUi.Emoji("🗺"); if (tx != null) { var im = OppeUi.Raw(l, tx, new Vector2(330, 330)); OppeUi.At(im.rectTransform, MID, new Vector2(0, 60), new Vector2(330, 330)); }
            Sfx.I.Play("chime", .7f); var nupp = Suur(l, "OTSIME!", new Vector2(0, -300), new Vector2(460, 140), () => ok = true); yield return Pilt("p_aardekaart"); yield return Talk(LR("kaart2")); Kuma(nupp, true); yield return Oota(() => ok, .5f, () => ok = true); Sulge(g);
            float yaw = Hash("kirst" + ap.x) % 360; var kirst = Part("aardekirst", ap, yaw, b => { b.Box(new Vector3(-.45f, 0, -.3f), new Vector3(.45f, .45f, .3f), KC.PuitTume, KC.Puit, true, false); b.Box(new Vector3(-.47f, .18f, -.32f), new Vector3(.47f, .24f, .32f), KC.Kuld, KC.Kuld, false, false); });
            var kaas = Part("kirstu_kaas", ap, yaw, b => { b.Box(new Vector3(-.46f, 0, -.6f), new Vector3(.46f, .14f, 0), KC.PuitTume, KC.Puit, false, true); b.Box(new Vector3(-.06f, -.08f, -.62f), new Vector3(.06f, .06f, -.58f), KC.Kuld, KC.Kuld, false, false); });
            var piv = new GameObject("kaas_piv"); piv.transform.SetParent(kirst.transform, false); piv.transform.localPosition = new Vector3(0, .45f, .3f); kaas.transform.SetParent(piv.transform, true);
            var rist = Part("aarderist", ap + new Vector3(0, .02f, 0), 45, b => { b.Box(new Vector3(-.9f, 0, -.12f), new Vector3(.9f, .03f, .12f), KC.KlotsPun, KC.KlotsPun, false, false); b.Box(new Vector3(-.12f, 0, -.9f), new Vector3(.12f, .03f, .9f), KC.KlotsPun, KC.KlotsPun, false, false); }); rist.transform.position = ap + U.Flat(Quaternion.Euler(0, yaw, 0) * Vector3.forward) * 1.3f;
            yield return Mine(ap, 2.4f, "LEIA AARE", LR("otsi"));
            var kp = K.transform.position; var dv = U.Flat(ap - kp).normalized; var sv = Vector3.Cross(Vector3.up, dv); if (!S.Walk(ap + sv * 2.6f)) sv = -sv; var cpos = Vector3.Lerp(kp, ap, .55f) + sv * 3.2f + Vector3.up * 1.9f; CamRig.I.Shot(q => cpos, q => Vector3.Lerp(kp, ap, .6f) + Vector3.up * .5f, 50); yield return Talk(LR("aare"));
            t0 = Time.time; while (Time.time - t0 < 1f) { piv.transform.localRotation = Quaternion.Euler(-105 * U.Smooth(Time.time - t0), 0, 0); yield return null; }
            Sfx.I.Play("chime", .9f); StartCoroutine(Konfetid(ap + Vector3.up * .6f)); var mu = Part("kuldmuna", ap + Vector3.up * .45f, 0, b => b.Ball(new Vector3(0, .2f, 0), new Vector3(.15f, .2f, .15f), 10, KC.Kuld)); yield return Pilt("p_aare");
            P("mundid", G("mundid") + 10); var pl = Hulk("pesas"); pl.Add("7"); HulgaPane("pesas", pl); P("killud", G("killud") - 4); P("aare_n", G("aare_n") + 1); yield return Talk(LR("aare2"));
            yield return new WaitForSeconds(Auto ? .3f : 1); Destroy(kirst); Destroy(rist); Destroy(mu); Tagasi(); Mark("aare"); Debug.Log("[K] aare leitud, mundid " + G("mundid"));
        }

        // ---------- elukad ----------
        IEnumerator Kooru()
        {
            var l = Hulk("pesas"); if (l.Count == 0) yield break; HulgaPane("pesas", new List<string>()); var el = Hulk("elukad"); yield return Talk(LR("kooris")); int naidatud = 0;
            foreach (var s in l)
            {
                int c; if (!int.TryParse(s, out c)) continue; el.Add(s); HulgaPane("elukad", el); var kf = U.Flat(K.transform.forward).normalized; var sp = K.transform.position + kf * 1.7f + Vector3.Cross(Vector3.up, kf) * ((naidatud % 3) - 1) * .9f; if (!S.Walk(sp)) sp = K.transform.position + Vector3.Cross(Vector3.up, kf) * 1.2f; var e = TeeElukas(c, el.Count - 1, On(sp)); e.G.transform.rotation = Quaternion.LookRotation(kf); e.Oota = 4;
                if (naidatud++ < 3) { var ep = e.G.transform.position; CamRig.I.Shot(q => ep + kf * 2.3f + Vector3.up * 1.1f, q => ep + Vector3.up * .35f, 46); StartCoroutine(Konfetid(ep + Vector3.up * .4f)); Sfx.I.Play("chime", .6f); yield return Pilt("p_kooris"); yield return Talk(LR("elukas", c)); }
            }
            Tagasi(); Debug.Log("[K] kooris " + l.Count + ", elukaid kokku " + el.Count); Mark("kooris");
        }
        /// väike elukas: värviline kerakeha, silmad, tiivakesed; elab raekoja platsi ümber (iga elukas oma kodukohaga)
        Elukas TeeElukas(int c, int nr, Vector3? algus)
        {
            var r = new System.Random(nr * 7919 + 3); float ang = (float)r.NextDouble() * 360, rad = 7 + (float)r.NextDouble() * 9; var kd = S.Vaba(new Vector2(tahvelP.x, tahvelP.z) + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * rad, .5f);
            var col = MUNA_V[Mathf.Clamp(c, 0, MUNA_V.Length - 1)]; float sz = c == 7 ? 1.25f : 1;
            var g = Part("elukas_" + nr, algus ?? kd, 0, b => { b.Ball(new Vector3(0, .26f, 0) * sz, new Vector3(.22f, .24f, .2f) * sz, 10, col); b.Ball(new Vector3(0, .5f, .05f) * sz, new Vector3(.17f, .16f, .16f) * sz, 10, col);
                foreach (var x in new[] { -1f, 1f }) { b.Ball(new Vector3(x * .06f, .53f, .19f) * sz, new Vector3(.045f, .055f, .02f) * sz, 6, KC.Vaht); b.Ball(new Vector3(x * .06f, .52f, .205f) * sz, new Vector3(.025f, .03f, .012f) * sz, 5, KC.Must); b.Ball(new Vector3(x * .24f, .34f, -.04f) * sz, new Vector3(.12f, .04f, .09f) * sz, 6, col); b.Ball(new Vector3(x * .09f, .03f, .04f) * sz, new Vector3(.06f, .03f, .08f) * sz, 5, KC.Kuld); } });
            var e = new Elukas { C = c, G = g, Kodu = kd, Siht = algus ?? kd, Oota = (float)r.NextDouble() * 3 }; elukad.Add(e); if (elukad.Count > 16) { Destroy(elukad[0].G); elukad.RemoveAt(0); } return e;
        }
        void ElukaSamm(Elukas e, Vector3 kp)
        {
            if (e.G == null) return; var p = e.G.transform.position; bool v = U.Flat(p - kp).sqrMagnitude < 3600; if (e.G.activeSelf != v) e.G.SetActive(v); if (!v) return; float dt = Time.deltaTime;
            var d = U.Flat(e.Siht - p); if (d.magnitude < .3f) { e.Oota -= dt; if (e.Oota <= 0) { var q = e.Kodu + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)); if (S.Walk(q)) { e.Siht = q; e.Oota = Random.Range(1.5f, 5f); } } }
            else { var st = d.normalized * Mathf.Min(d.magnitude, 1.1f * dt); var np = p + st; np.y = On(np).y + Mathf.Abs(Mathf.Sin(Time.time * 9 + e.Kodu.x)) * .08f; e.G.transform.position = np; e.G.transform.rotation = Quaternion.Slerp(e.G.transform.rotation, Quaternion.LookRotation(d), 6 * dt); }
        }

        // ---------- robot ----------
        IEnumerator LeidRobotKaik()
        {
            P("killud", 3); paevNihe = 0; yield return Hommik(); if (peidus.Count < 3) Vigu.Add("leiud: peidetud ainult " + peidus.Count);
            while (peidus.Count > 0)
            {
                var x = peidus.OrderBy(q => U.Flat(q.P - K.transform.position).sqrMagnitude).First(); yield return Nuusuta(); yield return Pilt("p_nuusk"); yield return Mine(x.P, .9f, "OTSI", null);
                float w = 0; while (peidus.Contains(x) && w < 8) { w += Time.deltaTime; yield return null; } if (peidus.Contains(x)) { Vigu.Add("leid kinni " + x.K + " " + x.P.ToString("F0")); peidus.Remove(x); if (x.G != null) Destroy(x.G); }
                while (leiab) yield return null;
            }
            if (AareValmis()) yield return Aare(); else Vigu.Add("aare ei avanenud, killud " + G("killud"));
            paevNihe = 1; yield return Hommik(); if (elukad.Count == 0) Vigu.Add("ükski muna ei koorunud");
            yield return new WaitForSeconds(2); yield return Pilt("p_elukad"); Debug.Log("[K] leiud robot: elukaid " + elukad.Count + ", vigu " + Vigu.Count);
        }
    }
}
