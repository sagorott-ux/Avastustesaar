// Kuressaare teised palved (O-289): Vaekoja kaal, tornikell, Kilpkonna lett, linnuse tähed, tüli kiige pärast, pargi oravad, katusekivid. Laused ja andmed: Resources/Kures/lugu_palved.json.
// Iga palve pikkus tuleb Fookus.Pikkus-est; vale vastus = sõbralik vihje ja uus proov, mitte kaotus. Pärast kõigi palvete tegemist tulevad vanad tagasi (pikemad, uute arvudega).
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
        static readonly string[] PALVED2 = { "kaal", "tornikell", "turg_myyk", "peidetud_tahed", "kiik", "oravad", "katus" };
        Vector3 vaeP, vaeN, kenP, kustavP, kiikP, salmeP; Transform kiigeIste;
        void Palved2Algus()
        {
            var j = OJson.Parse(Resources.Load<TextAsset>("Kures/lugu_palved").text); foreach (var p in OJson.L(j, "palved")) { var q = Loe(p); if (System.Array.IndexOf(PALVED2, q.Id) < 0) continue; foreach (var r in OJson.L(p, "read")) q.Read.Add(OJson.S(r, "voti")); palved.Add(q); }
            foreach (var kv in new[] { "kaal ⚖️", "tornikell 🔔", "turg_myyk 🪙", "peidetud_tahed 🏰", "kiik 🤝", "oravad 🐿️", "katus 🧱" }) { var a = kv.Split(' '); PILT[a[0]] = a[1]; }
            foreach (var kv in new[] { "hoiu 🐹", "ken 🐯", "kustav 🐶", "mari 🐱", "rasmus 🐶", "salme 🐰", "tonu 🦫" }) { var a = kv.Split(' '); LOOM[a[0]] = a[1]; }
            if (!S.UksKoht(80339880, out vaeP, out vaeN)) { vaeP = new Vector3(20, 0, 10); vaeN = Vector3.left; } var ve = Vector3.Cross(Vector3.up, vaeN); var hp = S.Vaba(new Vector2(vaeP.x + vaeN.x, vaeP.z + vaeN.z), .8f); var tp = S.Vaba(new Vector2(vaeP.x + ve.x * 7 + vaeN.x * 2, vaeP.z + ve.z * 7 + vaeN.z * 2), .8f); vaeP = hp;
            kenP = S.Vaba(new Vector2(UKS_C.x + UKS_N.x * 4.2f - UKS_E.x * 5.5f, UKS_C.z + UKS_N.z * 4.2f - UKS_E.z * 5.5f), .8f); kustavP = S.Vaba(S.LinnuseVarav(7), .9f); kiikP = S.Lage(new Vector2(tammP.x + 18, tammP.z + 6), 3.6f); salmeP = S.Vaba(new Vector2(tammP.x - 12, tammP.z + 9), 1.2f, true);
            Tegelane("hoiu", hp, vaeN); Tegelane("tonu2", tp, vaeN); Tegelane("ken", kenP, UKS_N); Tegelane("kustav", kustavP, U.Flat(S.LinnuseVaravaSuund()).normalized); Tegelane("salme", salmeP, Vector3.back); Tegelane("mari", On(kiikP + new Vector3(1.9f, 0, 1.4f)), Vector3.left); Tegelane("rasmus", On(kiikP + new Vector3(-1.9f, 0, 1.4f)), Vector3.right); KiikEhita(); KaalEhita(hp, vaeN);
        }
        /// suur kaupmehe kaal Vaekoja ees (kaunistus, kausid kõiguvad palves)
        Transform kaaluOks; void KaalEhita(Vector3 p, Vector3 n)
        {
            var e = Vector3.Cross(Vector3.up, n); var q = p + e * 3.4f; if (!S.Walk(q)) q = p - e * 3.4f; // Tripo Hoiu on lai q = On(q); Part("kaal", q, U.Yaw(n), b => { b.Cyl(Vector3.zero, .5f, .12f, 12, KC.PuitTume, KC.Puit); b.Box(new Vector3(-.07f, .1f, -.07f), new Vector3(.07f, 2.3f, .07f), KC.PuitTume, KC.PuitTume, false); b.Ball(new Vector3(0, 2.36f, 0), Vector3.one * .12f, 8, KC.Kuld); });
            kaaluOks = Part("kaaluoks", q + Vector3.up * 2.15f, U.Yaw(n), b => { b.Box(new Vector3(-1.1f, -.04f, -.04f), new Vector3(1.1f, .04f, .04f), KC.Kuld, KC.Kuld, false, true); foreach (var x in new[] { -1.05f, 1.05f }) { foreach (var z in new[] { -.3f, .3f }) Lohesaar.Beam(b, new Vector3(x, 0, 0), new Vector3(x + z, -1f, 0), .02f, KC.Must); b.Cyl(new Vector3(x, -1.08f, 0), .36f, .08f, 12, KC.Kuld, KC.Kuld); } }).transform;
        }
        void KiikEhita()
        {
            Part("kiik", kiikP, 0, b => { foreach (var x in new[] { -1.3f, 1.3f }) { Lohesaar.Beam(b, new Vector3(x, 0, -.8f), new Vector3(x, 2.9f, 0), .1f, KC.KlotsPun); Lohesaar.Beam(b, new Vector3(x, 0, .8f), new Vector3(x, 2.9f, 0), .1f, KC.KlotsPun); } Lohesaar.Beam(b, new Vector3(-1.4f, 2.9f, 0), new Vector3(1.4f, 2.9f, 0), .1f, KC.KlotsKol); });
            kiigeIste = Part("kiigeiste", kiikP + Vector3.up * 2.85f, 0, b => { foreach (var x in new[] { -.4f, .4f }) Lohesaar.Beam(b, new Vector3(x, 0, 0), new Vector3(x, -2.2f, 0), .025f, KC.Must); b.Box(new Vector3(-.5f, -2.26f, -.22f), new Vector3(.5f, -2.18f, .22f), KC.KlotsSin, KC.KlotsSin, false, true); }).transform;
        }
        void Palved2Kaader() { if (kiigeIste != null && (kiigeIste.position - K.transform.position).sqrMagnitude < 2500) kiigeIste.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f) * kiigeHoog, 0, 0); }
        float kiigeHoog = 4;

        IEnumerator Palve2(Palve p, int n)
        {
            switch (p.Id)
            {
                case "kaal": yield return Kaal(p, n); break;
                case "tornikell": yield return Tornikell(p, n); break;
                case "turg_myyk": yield return Lett(p, n); break;
                case "peidetud_tahed": yield return LinnuseTahed(p, n); break;
                case "kiik": yield return KiigeTuli(p); break;
                case "oravad": yield return Oravad(p, n); break;
                case "katus": yield return Katus(p, n); break;
            }
        }
        IEnumerator Juurde(string id, string ekraan, Palve p, int read0)
        {
            yield return Mine(hahmud[id].Pos, 3.4f, ekraan, p.Kuula); yield return Kohtu(id, "q_" + p.Id); yield return Talk(p.Read.Take(read0).ToArray());
        }
        /// kaardid reas, vale vastus → vihje; õige → kiitus. Loeb vastuse keskendumise jaoks
        IEnumerator ValiKaart(RectTransform l, IList<string> silt, IList<string> emo, int oige, float y, Vector2 size, System.Func<int, IEnumerator> vale, string pilt = null, int fs = 60, System.Action<int> kuula = null)
        {
            int pick = -1, proov = 0; var kb = new Plaat[silt.Count]; float sam = Mathf.Min(size.x + 44, 1480f / silt.Count); for (int i = 0; i < silt.Count; i++) { int k = i; kb[i] = Kaart(l, silt[i], emo != null ? emo[i] : null, new Vector2((i - (silt.Count - 1) * .5f) * sam, y), size, () => { pick = k; if (kuula != null) kuula(k); }, fs); }
            if (pilt != null) yield return Pilt(pilt); while (true)
            {
                pick = -1; yield return Oota(() => pick >= 0 && !raagib, .45f, () => pick = proov == 0 && robotVale2 ? (oige + 1) % silt.Count : oige); if (pick == oige) break; robotVale2 = false; proov++; Sfx.I.Play("tip", .6f); StartCoroutine(Raputa(kb[pick].Root)); yield return vale(pick); if (proov >= 2) Kuma(kb[oige], true);
            }
            Vastus(proov == 0); Kuma(kb[pick], true); Sfx.I.Play("chime", .8f); for (int i = 0; i < kb.Length; i++) kb[i].B.interactable = false;
        }
        bool robotVale2 = true;
        void Arv(int i) { if (i >= 0 && i < ARV.Length) Ytle(ARV[i]); }

        // ---------- Vaekoja kaal: raskem pool alla, siis tasakaal ----------
        class KaalUi { public RectTransform Oks, V, P; public float A, AT; public void Samm() { A = Mathf.Lerp(A, AT, Time.deltaTime * 5); if (Oks == null) return; Oks.localRotation = Quaternion.Euler(0, 0, A); float r = 520 * .5f; foreach (var s in new[] { -1, 1 }) { var k = s < 0 ? V : P; k.anchoredPosition = new Vector2(s * r * Mathf.Cos(A * Mathf.Deg2Rad) * 1.15f, 170 + s * r * 1.15f * Mathf.Sin(A * Mathf.Deg2Rad) - 150); } } }
        KaalUi TeeKaal(RectTransform l)
        {
            var k = new KaalUi(); var post = OppeUi.Box(l, "post", OppeUi.PuitTume); OppeUi.At(post.rectTransform, MID, new Vector2(0, 10), new Vector2(34, 400)); var alus = OppeUi.Box(l, "alus", OppeUi.PuitTume); OppeUi.At(alus.rectTransform, MID, new Vector2(0, -190), new Vector2(340, 40)); var oks = OppeUi.Box(l, "oks", OppeUi.KuldTume); OppeUi.At(oks.rectTransform, MID, new Vector2(0, 190), new Vector2(640, 26)); k.Oks = oks.rectTransform; var np = OppeUi.Ring(l, "nupp", OppeUi.Kuld); OppeUi.At(np.rectTransform, MID, new Vector2(0, 190), new Vector2(60, 60));
            foreach (var s in new[] { -1, 1 }) { var r = OppeUi.Rt(l, "kauss"); OppeUi.At(r, MID, new Vector2(s * 300, 20), new Vector2(330, 240)); var kt = OppeUi.Box(r, "vars", OppeUi.KuldTume); OppeUi.At(kt.rectTransform, MID, new Vector2(0, 80), new Vector2(8, 190)); var ka = OppeUi.Box(r, "pann", OppeUi.Kuld); OppeUi.At(ka.rectTransform, MID, new Vector2(0, -105), new Vector2(330, 34)); if (s < 0) k.V = r; else k.P = r; } k.Samm(); return k;
        }
        void Kotid(RectTransform kauss, int n, string e)
        {
            for (int i = kauss.childCount - 1; i >= 0; i--) if (kauss.GetChild(i).name == "kott") { var g = kauss.GetChild(i); g.SetParent(null); Destroy(g.gameObject); } float s = n > 6 ? 62 : n > 3 ? 78 : 96; int rida = n > 6 ? 5 : 3; for (int i = 0; i < n; i++) { var r = OppeUi.Raw(kauss, OppeUi.Emoji(e), new Vector2(s, s)); r.name = "kott"; int rw = i / rida, m = Mathf.Min(rida, n - rw * rida); OppeUi.At(r.rectTransform, MID, new Vector2((i % rida - (m - 1) * .5f) * (s + 4), -84 + s * .45f + rw * s * .9f), new Vector2(s, s)); }
        }
        IEnumerator KaalKaib(KaalUi k, GameObject g) { while (g != null) { k.Samm(); if (kaaluOks != null) kaaluOks.localRotation = Quaternion.Euler(0, kaaluOks.localEulerAngles.y, k.A); yield return null; } }
        IEnumerator Kaal(Palve p, int n)
        {
            yield return Juurde("hoiu", "MINE VAEKOJA JUURDE", p, 2); var ese = new[] { "🌾", "🥔", "🍎", "🥕" }; int max = Fookus.Span > 6 ? 9 : 5;
            for (int i = 0; i < n; i++)
            {
                bool tasa = i % 2 == 1; GameObject g; var l = Leht(tasa ? "PANE KAAL TASAKAALU" : "KUMB ON RASKEM?", out g); var k = TeeKaal(l); StartCoroutine(KaalKaib(k, g)); string e = ese[(i + Random.Range(0, 4)) % 4]; int a = Random.Range(2, max + 1), b = Random.Range(1, a); if (!tasa && Random.value < .5f) { int t = a; a = b; b = t; } Kotid(k.V, a, e); Kotid(k.P, b, e); k.AT = Mathf.Clamp((a - b) * 5f, -15, 15) * 1f;
                if (!tasa) { yield return Talk(p.Read[2]); int oige = a > b ? 0 : 1; yield return ValiKaart(l, new[] { "VASAK", "PAREM" }, null, oige, -315, new Vector2(420, 130), x => Vihje(p.Read[3], k), i == 0 ? "q_kaal_leht" : null, 54); }
                else
                {
                    int lisatud = 0; bool valmis = false; yield return Talk(p.Read[4]); System.Action<int> muuda = d => { if (valmis || raagib) return; int b2 = b + lisatud + d; if (b2 < b || b2 > 10) return; lisatud += d; Kotid(k.P, b2, e); k.AT = Mathf.Clamp((a - b2) * 5f, -15, 15); Arv(b2); if (a == b2) valmis = true; }; var pl = Suur(l, "+ 1", new Vector2(330, -315), new Vector2(260, 130), () => muuda(1)); Kaart(l, "– 1", null, new Vector2(30, -315), new Vector2(220, 130), () => muuda(-1), 64); if (i == 1) yield return Pilt("q_kaal_tasa"); yield return Oota(() => valmis, .3f, () => muuda(1)); Vastus(true); yield return new WaitForSeconds(Auto ? .2f : .9f); Sfx.I.Play("chime", .8f); yield return Talk(p.Read[5]);
                }
                yield return Talk(Kiida()); Sulge(g);
            }
            yield return Talk(p.Read[6]); Tagasi();
        }
        IEnumerator Vihje(string rida, KaalUi k = null) { if (k != null) StartCoroutine(Kiiguta(k)); yield return Talk(rida); }
        IEnumerator Kiiguta(KaalUi k) { float t = 0, a = k.AT; while (t < 1.6f) { t += Time.deltaTime; k.AT = a + Mathf.Sin(t * 6) * 5 * (1 - t / 1.6f); yield return null; } k.AT = a; }

        // ---------- tornikell: keera osutit ----------
        public class Osuti : MonoBehaviour, IDragHandler, IPointerDownHandler { public System.Action<float> Nurk; public void OnPointerDown(PointerEventData e) { Anna(e); } public void OnDrag(PointerEventData e) { Anna(e); } void Anna(PointerEventData e) { Vector2 q; if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out q) && q.magnitude > 30) Nurk(Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg); } }
        static readonly string[] TUNNID = { "KAKSTEIST", "ÜKS", "KAKS", "KOLM", "NELI", "VIIS", "KUUS", "SEITSE", "KAHEKSA", "ÜHEKSA", "KÜMME", "ÜKSTEIST" };
        IEnumerator Tornikell(Palve p, int n, bool sees = false)
        {
            if (!sees) yield return Juurde("ken", "MINE KELLALÖÖJA KENI JUURDE", p, 2); bool pool = Fookus.Span > 5; GameObject g; RectTransform l; int eelmine = -1; if (!sees) { l = Leht("TORNIKELL", out g);
            // kella sisemus: kaks hammasratast, üks keerab teist
            var r1 = Ratas(l, new Vector2(-190, -70), 300, 12, OppeUi.Kuld); var r2 = Ratas(l, new Vector2(112, -70), 300, 12, OppeUi.KuldTume); float t = 0; StartCoroutine(Keeruta(r1, r2)); yield return Pilt("q_kell_rattad"); yield return Talk(p.Read[2]); while (t < (Auto ? .2f : 1.5f)) { t += Time.deltaTime; yield return null; } Sulge(g); }
            for (int i = 0; i < n; i++)
            {
                int h2; do h2 = pool && i % 2 == 1 ? Random.Range(1, 12) * 2 + 1 : Random.Range(1, 13) * 2 % 24; while (h2 == eelmine); eelmine = h2; // pooltundides
                string nimi = h2 % 2 == 0 ? "KELL " + TUNNID[h2 / 2] : "POOL " + TUNNID[(h2 / 2 + 1) % 12]; l = Leht(nimi, out g); var ke = OppeUi.Ring(l, "kell", OppeUi.PuitSygav); OppeUi.At(ke.rectTransform, MID, new Vector2(-230, -90), new Vector2(620, 620)); var si = OppeUi.Ring(ke.transform, "sihver", OppeUi.Kivi); OppeUi.Place(si.rectTransform, .04f, .04f, .96f, .96f);
                for (int k = 1; k <= 12; k++) { float a = k * 30 * Mathf.Deg2Rad; var tx = OppeUi.Txt(si.transform, k.ToString(), 56, OppeUi.Tint); OppeUi.At(tx.rectTransform, MID, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 232, new Vector2(90, 70)); }
                var pk = OppeUi.Box(si.transform, "pikk", OppeUi.Tint); OppeUi.At(pk.rectTransform, MID, Vector2.zero, new Vector2(14, 200)); pk.rectTransform.pivot = new Vector2(.5f, .08f); var ly = OppeUi.Box(si.transform, "lühike", U.Hex("#c0392b")); OppeUi.At(ly.rectTransform, MID, Vector2.zero, new Vector2(24, 140)); ly.rectTransform.pivot = new Vector2(.5f, .1f); var na = OppeUi.Ring(si.transform, "naba", OppeUi.Kuld); OppeUi.At(na.rectTransform, MID, Vector2.zero, new Vector2(44, 44)); pk.raycastTarget = ly.raycastTarget = na.raycastTarget = false;
                int aeg = (h2 + 7 + i * 4) % 24; if (!pool) aeg = aeg / 2 * 2; System.Action naita2 = () => { ly.rectTransform.localRotation = Quaternion.Euler(0, 0, -aeg * 15); pk.rectTransform.localRotation = Quaternion.Euler(0, 0, aeg % 2 == 0 ? 0 : 180); }; naita2(); ke.gameObject.AddComponent<Osuti>().Nurk = a => { if (raagib) return; int u = pool ? Mathf.RoundToInt(a / 15) : Mathf.RoundToInt(a / 30) * 2; u = ((u % 24) + 24) % 24; if (u != aeg) { aeg = u; Sfx.I.Play("tip", .35f); naita2(); } };
                var sild = OppeUi.Txt(l, nimi, 78, OppeUi.Tint); OppeUi.At(sild.rectTransform, MID, new Vector2(400, 90), new Vector2(660, 130)); bool vajutas = false; Suur(l, "VALMIS", new Vector2(400, -140), new Vector2(420, 140), () => vajutas = true); yield return Talk(p.Read[3]); if (h2 % 2 == 0) Arv(h2 / 2); if (i == 0) yield return Pilt("q_kell"); int proov = 0;
                while (true) { vajutas = false; yield return Oota(() => vajutas && !raagib, .4f, () => { if (proov == 0 && i == 0) vajutas = true; else { aeg = h2; naita2(); vajutas = true; } }); if (aeg == h2) break; proov++; StartCoroutine(Raputa(ke.rectTransform)); yield return Talk(p.Read[4]); if (proov >= 2) sild.text = nimi + "\n" + (h2 % 2 == 0 ? (h2 == 0 ? 12 : h2 / 2) + ":00" : (h2 / 2 == 0 ? 12 : h2 / 2) + ":30"); }
                Vastus(proov == 0); Sfx.I.Play("chime", 1); yield return Talk(p.Read[5]); int loob = h2 % 2 == 0 ? (h2 == 0 ? 12 : h2 / 2) : 1; for (int k = 0; k < loob; k++) { Sfx.I.Play("chime", .9f, .55f); if (h2 % 2 == 0) Arv(k + 1); float q = 0; while (q < (Auto ? .04f : .95f)) { q += Time.deltaTime; ke.rectTransform.localScale = Vector3.one * (1 + .03f * Mathf.Exp(-q * 5)); yield return null; } } Sulge(g);
            }
            yield return Talk(p.Read[6]); Tagasi();
        }
        RectTransform Ratas(RectTransform l, Vector2 pos, float d, int hambaid, Color c)
        {
            var r = OppeUi.Rt(l, "ratas"); OppeUi.At(r, MID, pos, new Vector2(d, d)); for (int i = 0; i < hambaid; i++) { var h = OppeUi.Box(r, "hammas", c); float a = i * 360f / hambaid; OppeUi.At(h.rectTransform, MID, new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * d * .46f, new Vector2(38, 54)); h.rectTransform.localRotation = Quaternion.Euler(0, 0, -a); } var k = OppeUi.Ring(r, "ketas", c); OppeUi.Place(k.rectTransform, .06f, .06f, .94f, .94f); var s = OppeUi.Ring(r, "auk", OppeUi.Parg); OppeUi.Place(s.rectTransform, .38f, .38f, .62f, .62f); return r;
        }
        IEnumerator Keeruta(RectTransform a, RectTransform b) { while (a != null) { a.localRotation = Quaternion.Euler(0, 0, -Time.time * 40); b.localRotation = Quaternion.Euler(0, 0, 15 + Time.time * 40); yield return null; } }

        // ---------- Kilpkonna lett: hind, maksmine, tagasi andmine ----------
        IEnumerator Lett(Palve p, int n)
        {
            yield return Mine(turgP + turgN * 1.9f, 2.6f, "MINE KILPKONNA TURULE", p.Kuula); yield return Kohtu("kilpkonn", "q_turg_myyk"); yield return Talk(p.Read[0]); var kaup = OJson.L(p.A, "kaubad"); var em = new Dictionary<string, string> { { "õun", "🍎" }, { "kala", "🐟" }, { "sai", "🍞" }, { "lill", "🌷" } }; var ostjad = new[] { "🐰", "🦒", "🐻", "🐱", "🐹", "🐯" }; int e0 = Random.Range(0, 4), o0 = Random.Range(0, 6);
            for (int i = 0; i < n; i++)
            {
                var kp = (List<object>)kaup[(i + e0) % kaup.Count]; string nm = (string)kp[0]; int hind = (int)(double)kp[1] + (Fookus.Span > 7 ? 2 : 0); bool tagasi = i % 2 == 1; int andis = hind + Random.Range(1, Fookus.Span > 6 ? 5 : 3); GameObject g; var l = Leht(tagasi ? "KUI PALJU TAGASI?" : "KUI PALJU MAKSAB?", out g);
                var os = OppeUi.Raw(l, OppeUi.Emoji(ostjad[(i + o0) % 6]), new Vector2(230, 230)); OppeUi.At(os.rectTransform, MID, new Vector2(-560, 60), new Vector2(230, 230)); var ka = OppeUi.Raw(l, OppeUi.Emoji(em[nm]), new Vector2(210, 210)); OppeUi.At(ka.rectTransform, MID, new Vector2(-180, 90), new Vector2(210, 210)); var si = OppeUi.Box(l, "hind", OppeUi.Kivi); OppeUi.At(si.rectTransform, MID, new Vector2(-180, -70), new Vector2(Mathf.Max(220, hind * 72 + 110), 90)); var ht = OppeUi.Txt(si.transform, hind.ToString(), 64, OppeUi.Tint); OppeUi.At(ht.rectTransform, new Vector2(0, .5f), new Vector2(52, 0), new Vector2(90, 80)); for (int k = 0; k < hind; k++) { var m = OppeUi.Raw(si.transform, OppeUi.Emoji("🪙"), new Vector2(62, 62)); OppeUi.At(m.rectTransform, new Vector2(0, .5f), new Vector2(125 + k * 70, 0), new Vector2(62, 62)); }
                var mun = new List<RawImage>(); if (tagasi) for (int k = 0; k < andis; k++) { var m = OppeUi.Raw(l, OppeUi.Emoji("🪙"), new Vector2(96, 96)); OppeUi.At(m.rectTransform, MID, new Vector2(270 + (k % 4) * 108, 120 - k / 4 * 104), new Vector2(96, 96)); mun.Add(m); } yield return Talk(tagasi ? p.Read[2] : p.Read[1]); int oige = tagasi ? andis - hind : hind; var v = new List<int> { oige }; for (int d = 1; v.Count < (Fookus.Kergem ? 2 : 3); d++) { if (oige - d > 0) v.Add(oige - d); if (v.Count < 3) v.Add(oige + d); } v = v.Take(Fookus.Kergem ? 2 : 3).OrderBy(x => x).ToList();
                yield return ValiKaart(l, v.Select(x => x.ToString()).ToList(), null, v.IndexOf(oige), -280, new Vector2(250, 190), x => LoeMynte(p.Read[3], mun, hind, tagasi), i < 2 ? "q_lett_" + i : null, 110, x => Arv(v[x])); if (tagasi) for (int k = 0; k < mun.Count; k++) mun[k].color = new Color(1, 1, 1, k < hind ? .3f : 1); yield return Talk(p.Read[4]); Sulge(g);
            }
            yield return Talk(p.Read[5]); Tagasi();
        }
        IEnumerator LoeMynte(string rida, List<RawImage> mun, int hind, bool tagasi) { yield return Talk(rida); int nr = 0; for (int k = tagasi ? hind : 0; k < mun.Count; k++) { mun[k].rectTransform.localScale = Vector3.one * 1.3f; Arv(++nr); yield return new WaitForSeconds(Auto ? .05f : .85f); mun[k].rectTransform.localScale = Vector3.one; } if (!tagasi) for (int k = 1; k <= hind; k++) { Arv(k); yield return new WaitForSeconds(Auto ? .05f : .85f); } }

        // ---------- linnuse tähed: otsi rohust, tähestiku järjekorras, siis sõna ----------
        const string ABC = "ABDEFGHIJKLMNOPRSŠZŽTUVÕÄÖÜ";
        IEnumerator LinnuseTahed(Palve p, int n)
        {
            yield return Juurde("kustav", "MINE LINNUSE VÄRAVA JUURDE", p, 2); Tagasi(); var sonad = OJson.Ls(p.A, "sonad"); int voor = Mathf.Max(1, Mathf.RoundToInt(n / 4f)), s0 = Random.Range(0, sonad.Count); yield return Talk(p.Read[2]);
            for (int v = 0; v < voor; v++)
            {
                string sona = sonad[(s0 + v) % sonad.Count]; var jrk = sona.OrderBy(c => ABC.IndexOf(c)).ToList(); var as3 = new List<GameObject>(); var pos = new List<Vector3>(); var kes = new List<char>(); var seg = jrk.Select((c, i) => i).OrderBy(i => U.Hash(i, v + 3, 77)).ToList();
                for (int i = 0; i < jrk.Count; i++) { float a = (i + .3f) / jrk.Count * Mathf.PI * 2, d = 9 + 5 * U.Hash(i, v, 78); var q = S.Vaba(new Vector2(kustavP.x + Mathf.Cos(a) * d, kustavP.z + Mathf.Sin(a) * d), .6f, true); char c = jrk[seg[i]]; as3.Add(Taht3(c, q)); pos.Add(q); kes.Add(c); }
                var rb = OppeUi.Rt(hud.Play, "täherida"); OppeUi.At(rb, new Vector2(.5f, 1), new Vector2(0, -358), new Vector2(800, 130)); var ruut = new List<Text>(); for (int i = 0; i < jrk.Count; i++) { var b = OppeUi.Box(rb, "ruut", OppeUi.Kivi); OppeUi.At(b.rectTransform, MID, new Vector2((i - (jrk.Count - 1) * .5f) * 134, 0), new Vector2(120, 120)); var t = OppeUi.Txt(b.transform, jrk[i].ToString(), 84, new Color(.29f, .17f, .09f, .25f)); OppeUi.Place(t.rectTransform, 0, 0, 1, 1); ruut.Add(t); }
                int leitud = 0, vigu = 0; float vait = 0; int viimane = -1; hud.Hint("KORJA TÄHED TÄHESTIKU JÄRJEKORRAS"); ShotReq = "q_tahed_otsi";
                while (leitud < jrk.Count)
                {
                    var kp = K.transform.position; vait -= Time.deltaTime; ruut[leitud].transform.parent.localScale = Vector3.one * (1 + .07f * Mathf.Sin(Time.time * 6)); int lah = -1; for (int i = 0; i < pos.Count; i++) if (as3[i] != null) { as3[i].transform.Rotate(0, Time.deltaTime * 60, 0); if (U.Flat(pos[i] - kp).sqrMagnitude < 1.7f * 1.7f) lah = i; } if (lah < 0) viimane = -1;
                    if (lah >= 0 && kes[lah] == jrk[leitud]) { Destroy(as3[lah]); as3[lah] = null; ruut[leitud].color = OppeUi.Tint; ruut[leitud].transform.parent.localScale = Vector3.one; Sfx.I.Play("chime", .7f, 1 + leitud * .08f); Haalik(jrk[leitud]); leitud++; }
                    else if (lah >= 0 && lah != viimane && vait <= 0) { viimane = lah; vigu++; vait = 5; StartCoroutine(Talk(p.Read[3])); }
                    if (Auto && !K.Moving && leitud < jrk.Count) { int ix = kes.Select((c, i) => i).First(i => as3[i] != null && kes[i] == jrk[leitud]); K.GoTo(pos[ix], 6); yield return new WaitForSeconds(.35f); if (!K.Moving) K.Teleport(pos[ix], 0); } yield return null;
                }
                Vastus(vigu <= 1); hud.Hint(""); Destroy(rb.gameObject); GameObject g; var l = Leht("MIS SÕNA NEIST TULEB?", out g); var im = OppeUi.Raw(l, OppeUi.Emoji(sona == "VALL" ? "🌱" : sona == "MÜÜR" ? "🧱" : "🏰"), new Vector2(170, 170)); OppeUi.At(im.rectTransform, MID, new Vector2(0, 185), new Vector2(170, 170)); var pesad = new List<Text>(); for (int i = 0; i < sona.Length; i++) { var b = OppeUi.Box(l, "pesa", OppeUi.PargTume); OppeUi.At(b.rectTransform, MID, new Vector2((i - (sona.Length - 1) * .5f) * 170, 0), new Vector2(150, 170)); var t = OppeUi.Txt(b.transform, "", 110, OppeUi.Tint); OppeUi.Place(t.rectTransform, 0, 0, 1, 1); pesad.Add(t); }
                int koht = 0, vale = 0; var kb = new Plaat[jrk.Count]; for (int i = 0; i < jrk.Count; i++) { int k = i; kb[i] = Kaart(l, jrk[i].ToString(), null, new Vector2((i - (jrk.Count - 1) * .5f) * 200, -250), new Vector2(170, 180), () => { if (raagib || koht >= sona.Length) return; Haalik(jrk[k]); if (jrk[k] == sona[koht]) { pesad[koht++].text = jrk[k].ToString(); kb[k].Root.gameObject.SetActive(false); } else { vale++; StartCoroutine(Raputa(kb[k].Root)); if (vale >= 2) { pesad[koht].text = sona[koht].ToString(); pesad[koht].color = new Color(.29f, .17f, .09f, .3f); } } }, 110); }
                yield return Talk(p.Read[4]); yield return Pilt("q_tahed_sona"); yield return Oota(() => koht >= sona.Length, .25f, () => { for (int i = 0; i < jrk.Count; i++) if (kb[i].Root.gameObject.activeSelf && jrk[i] == sona[koht]) { kb[i].B.onClick.Invoke(); break; } }); foreach (var t in pesad) t.color = OppeUi.Tint; Vastus(vale == 0); yield return Talk(p.Read[5]);
                for (int i = 0; i < sona.Length; i++) { pesad[i].color = OppeUi.KuldTume; Haalik(sona[i]); yield return new WaitForSeconds(Auto ? .05f : .95f); pesad[i].color = OppeUi.Tint; } Ytle(sona.ToLowerInvariant()); yield return new WaitForSeconds(Auto ? .1f : 1.2f); Sfx.I.Play("chime", .8f); yield return Talk(Kiida()); Sulge(g);
            }
            yield return Mine(kustavP, 3.4f, "TAGASI KUSTAVI JUURDE", p.Read[6]); yield return Kohtu("kustav"); yield return Talk(p.Read[6]); Tagasi();
        }
        GameObject Taht3(char c, Vector3 p)
        {
            var g = new GameObject("täht_" + c); g.transform.SetParent(transform, false); g.transform.position = p + Vector3.up * 1.1f; var kb = new KB { Solid = false }; kb.Cyl(new Vector3(0, -.02f, 0), .5f, .04f, 14, KC.Kuld, KC.Kuld); var k = kb.Go("ketas", g.transform); k.transform.localPosition = Vector3.zero; k.transform.localRotation = Quaternion.Euler(90, 0, 0); k.transform.localScale = Vector3.one * 1.15f;
            foreach (var s in new[] { 1f, -1f }) { var t = Kures.LooSilt(g.transform, c.ToString(), g.transform.position, Vector3.forward * s, .075f, new Color(.35f, .16f, .04f)); t.transform.localPosition = new Vector3(0, 0, s * .04f); } var l = g.AddComponent<Light>(); l.range = 4; l.intensity = 2.5f; l.color = new Color(1, .85f, .4f); return g;
        }

        // ---------- tüli kiige pärast ----------
        IEnumerator KiigeTuli(Palve p)
        {
            var ma = hahmud["mari"]; var ra = hahmud["rasmus"]; yield return Mine(kiikP + new Vector3(0, 0, 3.4f), 3f, "MINE PARKI KIIGE JUURDE", p.Kuula); ma.Face(ra.Pos); Kaks(ra.Pos, ma.Pos, 6.5f, 1.4f); yield return new WaitForSeconds(.4f); ShotReq = "q_kiik"; yield return Talk(p.Read[0], p.Read[1]); var tu = Stopptuli(0); yield return Talk(p.Read[2]);
            var ring = HingaRing(); for (int b = 0; b < 3; b++) { yield return Talk(p.Read[3]); yield return Ring(ring, .5f, 1.4f, Auto ? .3f : 2.2f); yield return Talk(p.Read[4]); yield return Ring(ring, 1.4f, .5f, Auto ? .3f : 2.6f); } Destroy(ring.gameObject); Destroy(tu); tu = Stopptuli(1); yield return Talk(p.Read[5], p.Read[6]);
            GameObject g; var l = Leht("MIS AITAB?", out g); yield return Talk(p.Read[7]); yield return ValiKaart(l, new[] { "KORDAMÖÖDA", "KOOS KORRAGA", "JOOKSEN ÄRA" }, new[] { "🔁", "👫", "💨" }, 0, -70, new Vector2(430, 420), x => Talk(p.Read[8]), "q_kiik_valik", 46); Sulge(g); Destroy(tu); tu = Stopptuli(2);
            kiigeHoog = 24; yield return Talk(p.Read[9]); ShotReq = "q_kiik_rahu"; yield return Talk(p.Read[10]); kiigeHoog = 7; Destroy(tu); Tagasi();
        }
        GameObject Stopptuli(int k)
        {
            var b = OppeUi.Box(hud.Play, "stopptuli", new Color(.16f, .14f, .13f, .95f)); OppeUi.At(b.rectTransform, new Vector2(0, .5f), new Vector2(150, 60), new Vector2(150, 420)); var c = new[] { U.Hex("#e5342b"), U.Hex("#ffc928"), U.Hex("#3bb54a") }; for (int i = 0; i < 3; i++) { var r = OppeUi.Ring(b.transform, "tuli", i == k ? c[i] : Color.Lerp(c[i], Color.black, .75f)); OppeUi.At(r.rectTransform, MID, new Vector2(0, 130 - i * 130), new Vector2(112, 112)); } b.raycastTarget = false; return b.gameObject;
        }

        // ---------- pargi oravad: loenda, aastaaeg päris kalendrist ----------
        IEnumerator Oravad(Palve p, int n)
        {
            yield return Juurde("salme", "MINE PARKI SALME JUURDE", p, 1); int voor = n > 3 ? 2 : 1; int vn = n;
            for (int v = 0; v < voor; v++)
            {
                if (v == 1) n = Mathf.Max(2, vn + (Random.value < .5f ? -1 : 1) * Random.Range(1, 3)); if (Fookus.Span > 8 && v == 1) n = Mathf.Min(10, n + 3); GameObject g; var l = Leht("MITU ORAVAT SA NÄED?", out g); var tyvi = OppeUi.Box(l, "tüvi", OppeUi.PuitTume); OppeUi.At(tyvi.rectTransform, MID, new Vector2(0, -60), new Vector2(80, 420)); foreach (var q in new[] { new Vector3(-250, 120, 360), new Vector3(0, 170, 460), new Vector3(250, 120, 360), new Vector3(-130, 30, 300), new Vector3(140, 30, 300) }) { var r = OppeUi.Ring(l, "võra", Color.Lerp(OppeUi.Muru, OppeUi.Mets, (q.x + 300) / 900f)); OppeUi.At(r.rectTransform, MID, new Vector2(q.x, q.y - 62), new Vector2(q.z, q.z * .58f)); }
                var or = new List<RawImage>(); bool vaiki = false; for (int i = 0; i < n; i++) { var r = OppeUi.Raw(l, OppeUi.Emoji("🐿️"), new Vector2(104, 104)); float x = (i - (n - 1) * .5f) * Mathf.Min(150, 760f / n); OppeUi.At(r.rectTransform, MID, new Vector2(x, 48 + (i % 2) * 104), new Vector2(104, 104)); or.Add(r); } StartCoroutine(Hyppa(or, () => vaiki)); yield return Talk(p.Read[1]); var val = new List<int> { n }; if (n > 1) val.Add(n - 1); val.Add(n + 1); if (Fookus.Kergem) val.RemoveAt(val.Count - 1); val.Sort();
                yield return ValiKaart(l, val.Select(x => x.ToString()).ToList(), null, val.IndexOf(n), -295, new Vector2(240, 170), x => { vaiki = true; return LoeOravad(p.Read[2], or); }, v == 0 ? "q_oravad" : null, 104, x => Arv(val[x])); yield return Talk(Kiida()); Sulge(g);
            }
            yield return Talk(p.Read[3]); GameObject g2; var l2 = Leht("MIS AASTAAEG ON?", out g2); int kuu = System.DateTime.Now.Month, aa = kuu < 3 || kuu == 12 ? 3 : kuu < 6 ? 0 : kuu < 9 ? 1 : 2; yield return Talk(p.Read[4]); yield return ValiKaart(l2, new[] { "KEVAD", "SUVI", "SÜGIS", "TALV" }, new[] { "🌸", "☀️", "🍂", "❄️" }, aa, -80, new Vector2(330, 400), x => Talk(kiitus[3]), "q_aastaaeg", 54); yield return Talk(Kiida()); Sulge(g2); yield return Talk(p.Read[5]); Tagasi();
        }
        IEnumerator Hyppa(List<RawImage> or, System.Func<bool> vaiki) { var p0 = or.Select(r => r.rectTransform.anchoredPosition).ToList(); while (or[0] != null) { for (int i = 0; i < or.Count; i++) or[i].rectTransform.anchoredPosition = p0[i] + (vaiki() ? Vector2.zero : Vector2.up * Mathf.Abs(Mathf.Sin(Time.time * 3.2f + i * 1.7f)) * 34); yield return null; } }
        IEnumerator LoeOravad(string rida, List<RawImage> or) { yield return Talk(rida); for (int i = 0; i < or.Count; i++) { or[i].rectTransform.localScale = Vector3.one * 1.35f; Arv(i + 1); yield return new WaitForSeconds(Auto ? .05f : .9f); or[i].rectTransform.localScale = Vector3.one; } }

        // ---------- katusekivid: jätka mustrit ----------
        IEnumerator Katus(Palve p, int n)
        {
            yield return Juurde("tonu2", "MINE TÕNU JUURDE", p, 1); var vv = new[] { U.Hex("#c8452f"), U.Hex("#8c8f96"), U.Hex("#e0a13a") }; var ms = OJson.Ls(p.A, "mustrid"); int tehtud = 0, nr = 0;
            while (tehtud < n)
            {
                string m = ms[Mathf.Clamp((Fookus.Span > 5 ? 1 : 0) + nr % (Fookus.Span > 5 ? 3 : 2), 0, ms.Count - 1)]; int nih = Random.Range(0, 3), varve = m.Distinct().Count(), kokkuK = 10, lahti = Mathf.Min(n - tehtud, Mathf.Max(3, kokkuK - m.Length * 2 - 1)); if (n - tehtud - lahti == 1) lahti++; lahti = Mathf.Min(lahti, kokkuK - m.Length - 2); GameObject g; var l = Leht("MIS KIVI TULEB JÄRGMISEKS?", out g); var kiv = new List<Image>(); for (int i = 0; i < kokkuK; i++) { var b = OppeUi.Box(l, "kivi", i < kokkuK - lahti ? vv[(m[i % m.Length] - 'A' + nih) % 3] : OppeUi.Hall); OppeUi.At(b.rectTransform, MID, new Vector2((i - (kokkuK - 1) * .5f) * 148, 60 + (i % 2) * 14), new Vector2(138, 200)); kiv.Add(b); }
                var kk = Enumerable.Range(0, varve).Select(x => (x + nih) % 3).ToList(); int koht = kokkuK - lahti, pick = -1, vale = 0, valeK = 0; var kb = new Plaat[varve]; for (int i = 0; i < varve; i++) { int k = i; kb[i] = Kaart(l, "", null, new Vector2((i - (varve - 1) * .5f) * 300, -250), new Vector2(240, 210), () => pick = k); var c = OppeUi.Box(kb[i].Sisu, "värv", vv[kk[i]]); OppeUi.At(c.rectTransform, MID, Vector2.zero, new Vector2(130, 160)); c.raycastTarget = false; } yield return Talk(p.Read[1]); if (nr == 0) yield return Pilt("q_katus");
                while (koht < kokkuK)
                {
                    int oige = kk.IndexOf((m[koht % m.Length] - 'A' + nih) % 3); kiv[koht].color = Color.Lerp(OppeUi.Hall, OppeUi.KuldHele, .5f); pick = -1; yield return Oota(() => pick >= 0 && !raagib, .25f, () => pick = valeK == 0 && nr == 0 && vale == 0 ? (oige + 1) % varve : oige); if (pick == oige) { kiv[koht].color = vv[kk[pick]]; Sfx.I.Play("plumps", .6f, 1 + (koht % 4) * .08f); koht++; Vastus(vale == 0); vale = 0; continue; }
                    vale++; valeK++; StartCoroutine(Raputa(kb[pick].Root)); yield return Talk(p.Read[2]); for (int i = 0; i + m.Length <= koht; i += m.Length) { for (int k = 0; k < m.Length; k++) kiv[i + k].rectTransform.localScale = Vector3.one * 1.12f; yield return new WaitForSeconds(Auto ? .05f : .55f); for (int k = 0; k < m.Length; k++) kiv[i + k].rectTransform.localScale = Vector3.one; yield return new WaitForSeconds(Auto ? .02f : .15f); } if (vale >= 2) Kuma(kb[oige], true);
                }
                tehtud += lahti; nr++; Sfx.I.Play("chime", .8f); yield return Talk(p.Read[3]); Sulge(g);
            }
            Env.I.RainTarget = .8f; yield return new WaitForSeconds(Auto ? .6f : 1.5f); yield return Talk(p.Read[4]); ShotReq = "q_katus_vihm"; yield return new WaitForSeconds(Auto ? .3f : 2); Env.I.RainTarget = 0; Tagasi();
        }
    }
}
