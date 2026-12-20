// Kuressaare loo lehed (O-288): tahvel, ümbrik, mündid ja munad, tainas, raamat, tähepank, hingamisring. Kujundus B „Muinasjuturaamat“ (O-208): pärgament puitraamis, maailm taga.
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
        static readonly Vector2 MID = new Vector2(.5f, .5f);
        static readonly string[] ARV = { "null", "üks", "kaks", "kolm", "neli", "viis", "kuus", "seitse", "kaheksa", "üheksa", "kümme" };
        bool heliKaib;
        void Ytle(string s) { StartCoroutine(YtleC(s)); }
        IEnumerator YtleC(string s) { heliKaib = true; if (heli.Olemas(s)) yield return heli.Ytle(s); else Sfx.I.Say(s); heliKaib = false; }
        void Haalik(char c) { var t = "snd:" + char.ToLowerInvariant(c); Ytle(heli.Olemas(t) ? t : char.ToLowerInvariant(c).ToString()); }

        // ---------- leht ja kaardid ----------
        RectTransform Leht(string pealkiri, out GameObject root)
        {
            root = new GameObject("leht", typeof(RectTransform), typeof(Image)); root.transform.SetParent(hud.Play, false); OppeUi.Place((RectTransform)root.transform, 0, 0, 1, 1); root.GetComponent<Image>().color = new Color(.16f, .1f, .05f, .42f); root.transform.SetAsLastSibling();
            var fr = OppeUi.Box(root.transform, "raam", OppeUi.PuitTume); OppeUi.At(fr.rectTransform, MID, new Vector2(0, 0), new Vector2(1640, 930)); var fr2 = OppeUi.Box(fr.transform, "raam2", OppeUi.Puit); OppeUi.Place(fr2.rectTransform, 0, 0, 1, 1, 0, 14, 0, 0);
            var pg = OppeUi.Box(fr2.transform, "leht", OppeUi.Parg); OppeUi.Place(pg.rectTransform, 0, 0, 1, 1, 24, 24, 24, 24);
            var t = OppeUi.Txt(pg.transform, pealkiri, 60, OppeUi.Tint); OppeUi.At(t.rectTransform, new Vector2(.5f, 1), new Vector2(0, -62), new Vector2(1500, 90));
            lehtJutt = OppeUi.Txt(pg.transform, "", 40, OppeUi.PuitSygav); OppeUi.At(lehtJutt.rectTransform, new Vector2(.5f, 1), new Vector2(0, -142), new Vector2(1480, 80)); Alus.SetIdle(false); return pg.rectTransform;
        }
        void Sulge(GameObject root) { lehtJutt = null; if (root != null) Destroy(root); hud.Sub(""); }
        Plaat Kaart(RectTransform p, string label, string emoji, Vector2 pos, Vector2 size, System.Action click, int fs = 46)
        {
            var b = OppeUi.TeePlaat(p, "kaart_" + label, OppeUi.Kivi, OppeUi.KiviServ, OppeUi.KiviAlus, 12, false, () => { Sfx.I.Play("tip", .4f); click(); }); OppeUi.At(b.Root, MID, pos, size);
            var tx = emoji != null ? OppeUi.Emoji(emoji) : null; float eh = label == "" ? .8f : .56f;
            if (tx != null) { float s = Mathf.Min(size.x * .8f, size.y * eh); var r = OppeUi.Raw(b.Sisu, tx, new Vector2(s, s)); OppeUi.At(r.rectTransform, new Vector2(.5f, label == "" ? .5f : .64f), Vector2.zero, new Vector2(s, s)); }
            if (label != "") { var t = OppeUi.Txt(b.Sisu, label, fs, OppeUi.Tint); if (tx != null) OppeUi.Place(t.rectTransform, 0, 0, 1, .3f, 8, 4, 8, 0); else OppeUi.Place(t.rectTransform, 0, 0, 1, 1, 6, 4, 6, 4); }
            return b;
        }
        Plaat Suur(RectTransform p, string label, Vector2 pos, Vector2 size, System.Action click) { var b = OppeUi.TeePlaat(p, "nupp_" + label, OppeUi.Kuld, OppeUi.KuldHele, OppeUi.KuldTume, 14, false, () => { Sfx.I.Play("tip", .4f); click(); }); OppeUi.At(b.Root, MID, pos, size); var t = OppeUi.Txt(b.Sisu, label, 54, OppeUi.Tint); OppeUi.Place(t.rectTransform, 0, 0, 1, 1); return b; }
        static void Kuma(Plaat b, bool on) { if (b.Kuma != null) b.Kuma.color = new Color(OppeUi.Kuld.r, OppeUi.Kuld.g, OppeUi.Kuld.b, on ? .95f : 0); }
        IEnumerator Raputa(RectTransform r) { var p0 = r.anchoredPosition; float t = 0; while (t < .4f && r != null) { t += Time.unscaledDeltaTime; r.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 60) * 12 * (1 - t / .4f), 0); yield return null; } if (r != null) r.anchoredPosition = p0; }
        IEnumerator Oota(System.Func<bool> valmis, float robotS, System.Action robot) { float t = 0; while (!valmis()) { t += Time.unscaledDeltaTime; if (Auto && t > robotS) { t = 0; robot(); } yield return null; } }
        IEnumerator Pilt(string nm) { if (nm != null) { ShotReq = nm; if (Auto) yield return new WaitForSeconds(.35f); } }

        // ---------- tähed, mündid ja klotsid üleval ----------
        RectTransform riba; Text ribaT; static readonly string[][] RIBA = { new[] { "tahti", "🌟" }, new[] { "mundid", "🪙" }, new[] { "puit", "🪵" }, new[] { "kivi", "🪨" }, new[] { "klaas", "🪟" }, new[] { "katusekivi", "🧱" } };
        void SeisuRiba()
        {
            if (riba != null) Destroy(riba.gameObject); riba = OppeUi.Rt(hud.Play, "seisuriba"); riba.anchorMin = riba.anchorMax = riba.pivot = new Vector2(0, 1); riba.anchoredPosition = new Vector2(34, -150); float x = 0;
            foreach (var r in RIBA) { int n = G(r[0]); if (n == 0 && r[0] != "tahti") continue; var bx = OppeUi.Box(riba, r[0], new Color(.97f, .93f, .86f, .92f)); bx.rectTransform.anchorMin = bx.rectTransform.anchorMax = bx.rectTransform.pivot = new Vector2(0, 1); bx.rectTransform.anchoredPosition = new Vector2(x, 0); bx.rectTransform.sizeDelta = new Vector2(138, 72); bx.raycastTarget = false; var e = OppeUi.Emoji(r[1]); if (e != null) { var im = OppeUi.Raw(bx.transform, e, new Vector2(54, 54)); OppeUi.At(im.rectTransform, new Vector2(0, .5f), new Vector2(38, 0), new Vector2(54, 54)); } var t = OppeUi.Txt(bx.transform, n.ToString(), 44, OppeUi.Tint); OppeUi.Place(t.rectTransform, .46f, 0, 1, 1); x += 150; }
        }
        // ---------- Tuuli kiri ----------
        IEnumerator Kiri1()
        {
            GameObject g; var l = Leht("KIRI SULLE", out g); bool ok = false; var e = OppeUi.Emoji("✉️") ?? OppeUi.Emoji("📮"); if (e != null) { var im = OppeUi.Raw(l, e, new Vector2(230, 230)); OppeUi.At(im.rectTransform, MID, new Vector2(0, 90), new Vector2(230, 230)); }
            var t = OppeUi.Txt(l, "LEIA RAEKOJA UKS", 84, OppeUi.Tint); OppeUi.At(t.rectTransform, MID, new Vector2(0, -110), new Vector2(1400, 130)); Suur(l, "LÄHEME!", new Vector2(0, -290), new Vector2(460, 140), () => ok = true); yield return Pilt("k1_kiri"); yield return Talk(R("K1", 4)); yield return Oota(() => ok, .5f, () => ok = true); Sulge(g);
        }
        // ---------- palvetahvel ----------
        IEnumerator Vali(System.Action<Palve> done)
        {
            var L = Pakkumine(); GameObject g; var l = Leht("ELANIKE PALVED", out g); int valik = -1; bool aita = false; var kb = new Plaat[L.Count]; Plaat nupp = null;
            System.Action<int> vajuta = null; vajuta = i => { valik = i; for (int k = 0; k < kb.Length; k++) Kuma(kb[k], k == i); lehtJutt.text = Puhas(L[i].Kuula); Sfx.I.Say(L[i].Kuula); if (nupp == null) nupp = Suur(l, "AITAN!", new Vector2(0, -330), new Vector2(460, 130), () => aita = true); };
            for (int i = 0; i < L.Count; i++)
            {
                int k = i; string e; PILT.TryGetValue(L[i].Id, out e); kb[i] = Kaart(l, L[i].Tahvel, e, new Vector2((i - (L.Count - 1) * .5f) * 480, -30), new Vector2(440, 420), () => vajuta(k), 44); if (OnJatku(L[i])) { var jt = OppeUi.Txt(kb[i].Sisu, JATKUB, 34, OppeUi.KuldTume); OppeUi.At(jt.rectTransform, new Vector2(1, 1), new Vector2(-95, -40), new Vector2(180, 50)); } string lo; if (LOOM.TryGetValue(L[i].Kes, out lo) && OppeUi.Emoji(lo) != null) { var im = OppeUi.Raw(kb[i].Sisu, OppeUi.Emoji(lo), new Vector2(96, 96)); OppeUi.At(im.rectTransform, new Vector2(0, 1), new Vector2(62, -62), new Vector2(96, 96)); }
            }
            var je = JargmineEhitis(); ehitaValik = false; if (je != null) { var eb = Suur(l, "EHITA", new Vector2(-560, -330), new Vector2(400, 130), () => ehitaValik = true); var ei = OppeUi.Raw(eb.Sisu, OppeUi.Emoji("🔨"), new Vector2(76, 76)); OppeUi.At(ei.rectTransform, new Vector2(0, .5f), new Vector2(54, 0), new Vector2(76, 76)); }
            yield return Talk(R("K2", 4)); yield return Pilt("tahvel_" + Hulk("tehtud").Count); int r = 0; yield return Oota(() => aita || ehitaValik, .6f, () => { if (Linnas && je != null) ehitaValik = true; else if (r++ == 0) vajuta(L.Count - 1 >= robotValik ? robotValik : 0); else aita = true; });
            robotValik = 0; Sulge(g); done(ehitaValik ? null : L[valik]);
        }
        int robotValik = 0;
        static string Puhas(string v) { if (v.StartsWith("@")) v = v.Substring(v.IndexOf(':') + 1); return v.ToUpperInvariant(); }
        /// täht ja tasu: klotsid lendavad ükshaaval, loendatakse kaasa
        IEnumerator Taht(Palve p)
        {
            GameObject g; var l = Leht("PALVE ON TEHTUD!", out g); var e = OppeUi.Emoji("🌟"); var im = OppeUi.Raw(l, e, new Vector2(260, 260)); OppeUi.At(im.rectTransform, MID, new Vector2(0, 100), new Vector2(260, 260)); Sfx.I.Play("chime", 1); float t = 0; while (t < .6f) { t += Time.deltaTime; im.rectTransform.localScale = Vector3.one * U.EaseOutBack(Mathf.Clamp01(t / .6f)); yield return null; }
            var tasu = new List<string>(); for (int i = 0; i < p.Mundid; i++) tasu.Add("🪙"); foreach (var kv in p.Klotsid) { string em = RIBA.First(r => r[0] == kv.Key)[1]; for (int i = 0; i < kv.Value; i++) tasu.Add(em); } if (p.Id == "muhv_saiad") tasu.Add("🍞"); if (p.Id == "leeni_raamat") tasu.Add("📖");
            for (int i = 0; i < tasu.Count; i++) { var r = OppeUi.Raw(l, OppeUi.Emoji(tasu[i]), new Vector2(130, 130)); OppeUi.At(r.rectTransform, MID, new Vector2((i - (tasu.Count - 1) * .5f) * 170, -130), new Vector2(130, 130)); Sfx.I.Play("plumps", .5f, 1 + i * .08f); yield return new WaitForSeconds(Auto ? .1f : .45f); }
            lehtJutt.text = Puhas(Kiida()); yield return Talk(Kiida()); bool ok = false; Suur(l, "EDASI", new Vector2(0, -320), new Vector2(420, 130), () => ok = true); yield return Pilt("taht_" + p.Id); yield return Oota(() => ok, .4f, () => ok = true); Sulge(g); SeisuRiba();
        }
        // ---------- ümbrik: loe nimi häälik haaval, leia kellele ----------
        IEnumerator Umbrik(string nimi, List<string> kes, bool esimene)
        {
            GameObject g; var l = Leht("KELLELE SEE KIRI ON?", out g); if (esimene) yield return Talk(R("K3", 1)); var um = OppeUi.Box(l, "ümbrik", new Color(.99f, .97f, .9f)); OppeUi.At(um.rectTransform, MID, new Vector2(0, 85), new Vector2(Mathf.Max(760, nimi.Length * 132 + 90), 260)); OppeUi.Kriips(um.rectTransform, 24, 40, 700, OppeUi.PargTume); var te = new Plaat[nimi.Length];
            for (int i = 0; i < nimi.Length; i++) { int k = i; te[i] = Kaart(um.rectTransform, nimi[i].ToString(), null, new Vector2((i - (nimi.Length - 1) * .5f) * 128, 8), new Vector2(116, 150), () => Haalik(nimi[k]), 92); }
            yield return Talk(R("K3", 2)); for (int i = 0; i < nimi.Length; i++) { Kuma(te[i], true); Haalik(nimi[i]); yield return new WaitForSeconds(Auto ? .05f : .95f); Kuma(te[i], false); }
            var val = new List<string>(kes); if (Fookus.Kergem) val.Remove(val.First(x => x != nimi)); val = val.OrderBy(x => U.Hash(x.Length, nimi.Length, val.Count + x[1])).ToList(); int pick = -1, proov = 0; var kb = new Plaat[val.Count];
            for (int i = 0; i < val.Count; i++) { int k = i; string e; LOOM.TryGetValue(val[i].ToLowerInvariant(), out e); kb[i] = Kaart(l, val[i], e, new Vector2((i - (val.Count - 1) * .5f) * 400, -225), new Vector2(360, 270), () => pick = k, 54); }
            yield return Pilt("p1_umbrik_" + nimi.ToLowerInvariant());
            while (true)
            {
                pick = -1; int vale = val.FindIndex(x => x != nimi), hea = val.IndexOf(nimi); yield return Oota(() => pick >= 0, .5f, () => pick = proov == 0 && robotVale ? vale : hea); if (val[pick] == nimi) break; proov++; Sfx.I.Play("tip", .6f); StartCoroutine(Raputa(kb[pick].Root)); yield return Talk(kiitus[3]);
                for (int i = 0; i < nimi.Length; i++) { Kuma(te[i], true); Haalik(nimi[i]); yield return new WaitForSeconds(Auto ? .05f : .95f); Kuma(te[i], false); } if (proov >= 2) Kuma(kb[hea], true);
            }
            robotVale = false; Vastus(proov == 0); Kuma(kb[pick], true); Sfx.I.Play("chime", .8f); yield return Talk(proov == 0 ? Kiida() : kiitus[2]); Sulge(g);
        }
        bool robotVale = true;
        // ---------- mündid ja munad: K üks ühele → P korv → A number ----------
        IEnumerator MundidJaMunad(int n, int valikuid)
        {
            GameObject g; var l = Leht("ÜKS MUNA, ÜKS MÜNT", out g); var mu = new Plaat[n]; var mun = new RawImage[n]; var jaak = new List<RawImage>(); int pandud = 0; float sm = Mathf.Min(210, 1440f / n);
            for (int i = 0; i < n; i++) { var r = OppeUi.Raw(l, OppeUi.Emoji("🪙"), new Vector2(120, 120)); OppeUi.At(r.rectTransform, MID, new Vector2((i - (n - 1) * .5f) * 140, -270), new Vector2(120, 120)); jaak.Add(r); }
            for (int i = 0; i < n; i++) { int k = i; mu[i] = Kaart(l, "", "🥚", new Vector2((i - (n - 1) * .5f) * (sm + 16), 70), new Vector2(sm, sm * 1.15f), () => { if (mun[k] != null || jaak.Count == 0) return; mun[k] = jaak[jaak.Count - 1]; jaak.RemoveAt(jaak.Count - 1); pandud++; StartCoroutine(Lenda(mun[k].rectTransform, new Vector2((k - (n - 1) * .5f) * (sm + 16), 70 - sm * .58f - 70))); Ytle(ARV[Mathf.Min(10, pandud)]); }); }
            yield return Talk(R("K4", 5)); yield return Pilt("p2_mundid"); int ri = 0; yield return Oota(() => pandud >= n, .25f, () => { if (ri < n) mu[ri++].B.onClick.Invoke(); }); yield return new WaitForSeconds(.6f); yield return Talk(R("K4", 6)); Sulge(g);
            // korv: iga muna puudutusega korvi, hääl loeb kaasa; siis arv
            l = Leht("MITU MUNA ON KORVIS?", out g); var korv = OppeUi.Box(l, "korv", OppeUi.Puit); OppeUi.At(korv.rectTransform, MID, new Vector2(0, 10), new Vector2(Mathf.Max(520, n * 130 + 60), 190)); var kserv = OppeUi.Box(korv.transform, "serv", OppeUi.PuitTume); OppeUi.Place(kserv.rectTransform, 0, 0, 1, .42f); var lo = new Plaat[n]; int korvis = 0;
            for (int i = 0; i < n; i++) { int k = i; bool sees = false; lo[i] = Kaart(l, "", "🥚", new Vector2((i - (n - 1) * .5f) * 180, 205), new Vector2(150, 150), () => { if (sees) return; sees = true; int nr = korvis++; StartCoroutine(Lenda(lo[k].Root, new Vector2((nr - (n - 1) * .5f) * 122, 40))); lo[k].Root.SetAsLastSibling(); Ytle(ARV[Mathf.Min(10, korvis)]); }); }
            yield return Talk(R("K4", 7)); ri = 0; yield return Oota(() => korvis >= n, .25f, () => { if (ri < n) lo[ri++].B.onClick.Invoke(); }); yield return new WaitForSeconds(.6f); yield return Talk(R("K4", 8));
            if (Fookus.Kergem) valikuid = 2; var nr0 = new List<int> { n }; for (int d = 1; nr0.Count < valikuid; d++) { if (n - d > 0) nr0.Add(n - d); if (nr0.Count < valikuid) nr0.Add(n + d); } nr0.Sort(); int pick = -1, proov = 0; var kb = new Plaat[nr0.Count]; for (int i = 0; i < nr0.Count; i++) { int k = i; kb[i] = Kaart(l, nr0[i].ToString(), null, new Vector2((i - (nr0.Count - 1) * .5f) * 290, -255), new Vector2(250, 210), () => { pick = k; Ytle(ARV[Mathf.Min(10, nr0[k])]); }, 120); } yield return Pilt("p2_korv");
            while (true)
            {
                pick = -1; yield return Oota(() => pick >= 0, .5f, () => pick = proov == 0 ? nr0.FindIndex(x => x != n) : nr0.IndexOf(n)); if (nr0[pick] == n) break; proov++; StartCoroutine(Raputa(kb[pick].Root)); yield return Talk(R("K4", 9)); for (int i = 0; i < n; i++) { Kuma(lo[i], true); Ytle(ARV[i + 1]); yield return new WaitForSeconds(Auto ? .05f : .9f); Kuma(lo[i], false); }
            }
            Vastus(proov == 0); Kuma(kb[pick], true); Sfx.I.Play("chime", .8f); yield return Talk(proov == 0 ? Kiida() : kiitus[2]); Sulge(g);
        }
        IEnumerator Lenda(RectTransform r, Vector2 to) { var a = r.anchoredPosition; float t = 0; while (t < .35f && r != null) { t += Time.unscaledDeltaTime; float k = U.EaseOut(Mathf.Clamp01(t / .35f)); r.anchoredPosition = Vector2.Lerp(a, to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 60; yield return null; } if (r != null) r.anchoredPosition = to; }
        // ---------- tainas: sõtku sõrmega, siis ahi ----------
        IEnumerator Tainas()
        {
            GameObject g; var l = Leht("SÕTKU TAINAST", out g); var laud = OppeUi.Box(l, "laud", OppeUi.PargTume); OppeUi.At(laud.rectTransform, MID, new Vector2(0, -70), new Vector2(900, 520)); var ta = OppeUi.Ring(laud.transform, "tainas", new Color(.98f, .91f, .74f)); OppeUi.At(ta.rectTransform, MID, Vector2.zero, new Vector2(420, 330)); var v = OppeUi.Ring(ta.transform, "läige", new Color(1, .97f, .88f)); OppeUi.At(v.rectTransform, new Vector2(.4f, .64f), Vector2.zero, new Vector2(150, 80));
            var hr = laud.gameObject.AddComponent<Hooru>(); var rb = OppeUi.Box(l, "riba", OppeUi.Hall); OppeUi.At(rb.rectTransform, MID, new Vector2(0, -370), new Vector2(900, 40)); var tk = OppeUi.Box(rb.transform, "täide", OppeUi.Kuld); yield return Talk(R("K4", 11)); bool pilt = false;
            while (hr.Kokku < 4200) { if (Auto) hr.Lisa(new Vector2(Random.Range(-60, 60), 70)); float k = Mathf.Clamp01(hr.Kokku / 4200f); OppeUi.Place(tk.rectTransform, 0, 0, Mathf.Max(.04f, k), 1); ta.rectTransform.sizeDelta = new Vector2(420 + 90 * Mathf.Sin(hr.Kokku * .006f), 330 - 60 * Mathf.Sin(hr.Kokku * .006f)); if (k > .5f && !pilt) { pilt = true; ShotReq = "p2_tainas"; } yield return null; }
            Sfx.I.Play("chime", .7f); Sulge(g); l = Leht("SAI ON AHJUS", out g); var ahi = OppeUi.Box(l, "ahi", OppeUi.PuitSygav); OppeUi.At(ahi.rectTransform, MID, new Vector2(0, -70), new Vector2(700, 480)); var tuli = OppeUi.Box(ahi.transform, "tuli", new Color(1, .55f, .2f)); OppeUi.Place(tuli.rectTransform, .08f, .1f, .92f, .86f); var sai = OppeUi.Raw(tuli.transform, OppeUi.Emoji("🍞"), new Vector2(120, 120)); StartCoroutine(Kerki(sai.rectTransform, tuli)); yield return Talk(R("K4", 12)); yield return new WaitForSeconds(Auto ? .8f : 2.2f); Sulge(g);
        }
        IEnumerator Kerki(RectTransform r, Image tuli) { float t = 0; while (r != null) { t += Time.deltaTime; OppeUi.At(r, MID, Vector2.zero, Vector2.one * Mathf.Lerp(110, 300, U.Smooth(t / 2.5f))); tuli.color = new Color(1, .5f + .1f * Mathf.Sin(t * 9), .2f); yield return null; } }
        public class Hooru : MonoBehaviour, IDragHandler, IPointerDownHandler { public float Kokku; public void OnPointerDown(PointerEventData e) { } public void OnDrag(PointerEventData e) { Lisa(e.delta / Mathf.Max(.1f, e.enterEventCamera != null ? 1 : 1)); } public void Lisa(Vector2 d) { Kokku += Mathf.Min(120, d.magnitude * 1080f / Mathf.Max(400, Screen.height)); } }

        // ---------- park: punane raamat tähega L segajate vahel ----------
        class Asi { public GameObject G; public bool Oige; public Vector3 P; public bool Vaadatud; }
        List<Asi> AsjadPargis(int n, List<string> segajad)
        {
            var r = new List<Asi>(); int N = n + 1, oi = N * 2 / 3;
            for (int i = 0; i < N; i++)
            {
                float a = (i + .35f * U.Hash(i, 5, 61)) / N * Mathf.PI * 2, d = 5.5f + 3.5f * U.Hash(i, 6, 61); var p = S.Vaba(new Vector2(tammP.x + Mathf.Cos(a) * d, tammP.z + Mathf.Sin(a) * d), .5f, true); bool ok = i == oi; string s = ok ? "raamat" : segajad[(i > oi ? i - 1 : i) % segajad.Count]; var k = s.StartsWith("sinine") ? KC.KlotsSin : s.StartsWith("roheline") ? KC.KlotsRoh : KC.KlotsPun;
                var g = Part("park_" + s, p, U.Hash(i, 7, 61) * 360, b =>
                {
                    if (s.EndsWith("pall")) b.Ball(new Vector3(0, .4f, 0), Vector3.one * .4f, 10, k); else if (s.EndsWith("kast")) b.Box(new Vector3(-.4f, 0, -.4f), new Vector3(.4f, .7f, .4f), k, k, false); else if (s.EndsWith("müts")) { b.Cyl(Vector3.zero, .45f, .07f, 12, k, k); b.Cyl(new Vector3(0, .07f, 0), .28f, .34f, 12, k, k); } else if (s.EndsWith("kruus")) { b.Cyl(Vector3.zero, .24f, .5f, 12, k, KC.Koor); b.Box(new Vector3(.24f, .12f, -.04f), new Vector3(.4f, .38f, .04f), k, k, false, true); }
                    else { b.Box(new Vector3(-.36f, .35f, -.5f), new Vector3(.36f, .41f, .5f), k, k, false, true); b.Box(new Vector3(-.33f, .41f, -.46f), new Vector3(.33f, .53f, .46f), KC.Koor, KC.Koor, false, true); b.Box(new Vector3(-.36f, .53f, -.5f), new Vector3(.36f, .59f, .5f), k, k, false, true); b.Box(new Vector3(-.4f, 0, -.4f), new Vector3(.4f, .35f, .4f), KC.Puit, KC.PuitTume, false); }
                }); if (ok) { var t = Kures.LooSilt(g.transform, "L", p + Vector3.up * .605f, Vector3.up, .06f, new Color(1, .93f, .6f)); t.transform.localRotation = Quaternion.Euler(90, 0, 0); t.transform.localPosition = new Vector3(0, .605f, 0); }
                r.Add(new Asi { G = g, Oige = ok, P = p });
            }
            return r;
        }
        IEnumerator OtsiRaamat(List<Asi> asjad)
        {
            hud.Hint("OTSI PUNAST RAAMATUT, MILLEL ON TÄHT L"); var vih = OppeUi.TeePlaat(hud.Play, "vihje", OppeUi.KuldHele, OppeUi.Kuld, OppeUi.KuldTume, 10, false, () => Sfx.I.Say(R("K5", 4)[0])); OppeUi.At(vih.Root, new Vector2(0, 1), new Vector2(135, -350), new Vector2(190, 210)); var im = OppeUi.Raw(vih.Sisu, OppeUi.Emoji("📕"), new Vector2(130, 130)); OppeUi.At(im.rectTransform, MID, new Vector2(0, 8), new Vector2(130, 130)); var tl = OppeUi.Txt(vih.Sisu, "L", 70, OppeUi.KuldHele); OppeUi.At(tl.rectTransform, MID, new Vector2(4, 10), new Vector2(80, 90));
            int valed = 0; bool leitud = false; bool robotV = true; Plaat nupp = null; Asi ees = null; var koik = new List<Asi>(asjad);
            while (!leitud)
            {
                var kp = K.transform.position; Asi l = null; float bd = 2.3f * 2.3f; foreach (var a in asjad) { if (a.Vaadatud) continue; float d = U.Flat(a.P - kp).sqrMagnitude; if (d < bd) { bd = d; l = a; } a.G.transform.position = a.P; }
                if (Auto && l == null && !K.Moving) { var s = robotV ? koik.First(a => !a.Oige) : koik.First(a => a.Oige); K.GoTo(s.P, 5); yield return new WaitForSeconds(.3f); if (!K.Moving) K.Teleport(s.P, 0); }
                if (l != ees) { ees = l; if (nupp != null) Destroy(nupp.Root.gameObject); nupp = null; if (l != null) { var ll = l; bool sees = false; nupp = OppeUi.TeePlaat(hud.Play, "voti", OppeUi.Kuld, OppeUi.KuldHele, OppeUi.KuldTume, 14, false, () => { if (!sees) { sees = true; valitud = ll; } }); OppeUi.At(nupp.Root, new Vector2(.5f, 0), new Vector2(0, 170), new Vector2(560, 160)); var t = OppeUi.Txt(nupp.Sisu, "SEE ON RAAMAT!", 50, OppeUi.Tint); OppeUi.Place(t.rectTransform, 0, 0, 1, 1); } }
                if (Auto && l != null && (robotV != l.Oige)) { valitud = l; } else if (Auto && l != null) { var s = robotV ? koik.First(a => !a.Oige) : koik.First(a => a.Oige); if (!K.Moving) { K.Teleport(s.P, 0); } }
                if (valitud != null)
                {
                    var a = valitud; valitud = null; if (nupp != null) { Destroy(nupp.Root.gameObject); nupp = null; } ees = null; K.Face(a.P);
                    if (a.Oige) { leitud = true; Sfx.I.Play("chime", .9f); a.G.SetActive(false); } else { valed++; robotV = false; a.Vaadatud = true; Sfx.I.Play("tip", .6f); StartCoroutine(Koigu(a.G.transform, .6f)); if (a.G.name.Contains("punane")) yield return Talk(R("K5", 5)); else yield return Talk(kiitus[3]); if (Fookus.Kergem || valed >= 3) foreach (var b in asjad) if (b.Oige) b.P += Vector3.up * .25f; }
                }
                yield return null;
            }
            Vastus(valed == 0); Destroy(vih.Root.gameObject); hud.Hint(""); yield return Talk(valed == 0 ? Kiida() : kiitus[2]); foreach (var a in asjad) Destroy(a.G, a.Oige ? 0 : 60);
        }
        Asi valitud;

        // ---------- raamat munale ----------
        IEnumerator Raamat(int nr)
        {
            var s = OppeSisu.Lae(Resources.Load<TextAsset>("Oppe/sisu").text); var b = s.Raamatud[nr]; GameObject g; var l = Leht(b.Pealkiri.ToUpperInvariant(), out g); bool edasi = false;
            for (int i = 0; i < b.Laused.Count; i++)
            {
                var box = OppeUi.Rt(l, "lk"); OppeUi.Place(box, 0, 0, 1, 1); var er = OppeUi.Rt(box, "pilt"); OppeUi.At(er, MID, new Vector2(0, 110), new Vector2(460, 300)); var em = OppeUi.Emoji(b.LeheEmoji[i]); if (em != null) { var im = OppeUi.Raw(er, em, new Vector2(280, 280)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(280, 280)); }
                var tx = new List<Text>(); for (int k = 0; k < b.Laused[i].Count; k++) { int kk = k, ii = i; var pl = OppeUi.TeePlaat(box, "lause", OppeUi.Parg, OppeUi.PargTume, OppeUi.PargTume, 6, false, () => Ytle(b.Laused[ii][kk])); OppeUi.At(pl.Root, MID, new Vector2(0, -100 - k * 108), new Vector2(1320, 98)); var t = OppeUi.Txt(pl.Sisu, b.Laused[i][k].ToUpperInvariant(), 58, OppeUi.Tint); OppeUi.Place(t.rectTransform, 0, 0, 1, 1); tx.Add(t); }
                yield return new WaitForSeconds(Auto ? .1f : .5f); if (i == 0) yield return Pilt("k6_raamat"); for (int k = 0; k < tx.Count; k++) { tx[k].color = OppeUi.KuldTume; if (!Auto) yield return YtleC(b.Laused[i][k]); tx[k].color = OppeUi.Tint; }
                edasi = false; var nx = Suur(l, i == b.Laused.Count - 1 ? "LOETUD!" : "EDASI", new Vector2(0, -360), new Vector2(400, 110), () => edasi = true); yield return Oota(() => edasi, .2f, () => edasi = true); Destroy(nx.Root.gameObject); Destroy(box.gameObject);
            }
            Sulge(g); P("raamatuid", G("raamatuid") + 1);
        }
        // ---------- lohe nimi ----------
        const string TAHED = "ABDEFGHIJKLMNOPRSŠZŽTUVÕÄÖÜ";
        IEnumerator Tahepank(System.Action<string> done)
        {
            GameObject g; var l = Leht("PANE LOHELE NIMI", out g); string nm = ""; bool ok = false; var nt = OppeUi.Txt(l, "_", 92, OppeUi.Tint); OppeUi.At(nt.rectTransform, MID, new Vector2(0, 225), new Vector2(1200, 120));
            for (int i = 0; i < TAHED.Length; i++) { char c = TAHED[i]; Kaart(l, c.ToString(), null, new Vector2((i % 9 - 4) * 150, 100 - i / 9 * 132), new Vector2(136, 120), () => { if (nm.Length < 8) { nm += c; nt.text = nm; Haalik(c); } }, 62); }
            Kaart(l, "KUSTUTA", null, new Vector2(-330, -335), new Vector2(380, 116), () => { if (nm.Length > 0) nm = nm.Substring(0, nm.Length - 1); nt.text = nm == "" ? "_" : nm; }, 46); Suur(l, "VALMIS", new Vector2(330, -335), new Vector2(380, 116), () => { if (nm.Length >= 2) ok = true; });
            yield return Talk(R("K7", 6)); int ri = 0; yield return Oota(() => ok, .2f, () => { if (ri < 4) { nm += "TIPI"[ri++]; nt.text = nm; if (ri == 4) ShotReq = "k7_tahepank"; } else if (ri++ > 5) ok = true; }); Sulge(g); done(nm);
        }
        // ---------- Beriti rahunemine, muna, konfetid ----------
        IEnumerator Venita(Transform t, float y, float dur) { var s0 = t.localScale; var s1 = new Vector3(y > 1.2f ? .8f : 1, y, y > 1.2f ? .8f : 1); float a = 0; while (a < dur) { a += Time.deltaTime; t.localScale = Vector3.Lerp(s0, s1, Mathf.SmoothStep(0, 1, a / dur)); yield return null; } }
        RectTransform HingaRing() { var r = OppeUi.Rt(hud.Play, "hingamisring"); OppeUi.At(r, MID, new Vector2(0, 60), new Vector2(400, 400)); var a = OppeUi.Ring(r, "äär", new Color(.47f, .78f, .94f, .9f)); OppeUi.Place(a.rectTransform, 0, 0, 1, 1); var b = OppeUi.Ring(r, "sisu", new Color(.82f, .93f, 1, .85f)); OppeUi.Place(b.rectTransform, .09f, .09f, .91f, .91f); r.localScale = Vector3.one * .5f; return r; }
        IEnumerator Ring(RectTransform r, float a0, float a1, float dur) { float t = 0; while (t < dur) { t += Time.deltaTime; r.localScale = Vector3.one * Mathf.Lerp(a0, a1, Mathf.SmoothStep(0, 1, t / dur)); yield return null; } }
        IEnumerator Koigu(Transform t, float dur) { float a = 0; var r0 = t.rotation; while (a < dur) { a += Time.deltaTime; t.rotation = r0 * Quaternion.Euler(Mathf.Sin(a * 22) * 9 * (1 - a / dur), 0, Mathf.Cos(a * 19) * 7 * (1 - a / dur)); yield return null; } t.rotation = r0; }
        IEnumerator Konfetid(Vector3 at)
        {
            var cols = new[] { KC.KlotsPun, KC.KlotsKol, KC.KlotsSin, KC.KlotsRoh, KC.LehtRoosa, KC.Kuld }; var bits = new List<Transform>(); var v = new List<Vector3>();
            for (int i = 0; i < 6; i++) { var kb = new KB { Solid = false }; kb.Box(new Vector3(-.06f, -.01f, -.04f), new Vector3(.06f, .01f, .04f), cols[i], cols[i], false, true); var g = kb.Go("konfett", transform); for (int j = 0; j < 7; j++) { var b = j == 0 ? g.transform : Instantiate(g, transform).transform; b.position = at; bits.Add(b); v.Add(new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(3.5f, 6f), Random.Range(-2.2f, 2.2f))); } }
            float t = 0; while (t < 2.6f) { t += Time.deltaTime; for (int i = 0; i < bits.Count; i++) { var vv = v[i]; vv.y = Mathf.Max(vv.y - 7 * Time.deltaTime, -1.2f); vv.x *= .99f; vv.z *= .99f; v[i] = vv; bits[i].position += vv * Time.deltaTime; bits[i].rotation = Quaternion.Euler(t * 400 + i * 37, t * 300 + i * 11, 0); } yield return null; }
            foreach (var b in bits) if (b != null) Destroy(b.gameObject);
        }
    }
}
