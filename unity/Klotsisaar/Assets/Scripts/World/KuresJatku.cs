// Elanike jätkulood (O-302): Muhvi kohvik, Leeni lugemispidu, Tuuli postipäevad. Laused ja ülesanded: Resources/Kures/lugu_jatku.json.
// Iga elanik annab ühe osa päevas (üks mängupäev = üks kalendripäev); tahvlil ja lehel on märk „JÄTKUB“. Ülesanded: vali (pilt, muster, riim, võrdlus),
// loe (mitu on?) ja vii (vii asi elanikule ja kuula vastust). Vale vastus = vihje ja uus proov, mitte kaotus. Voorude arv tuleb Fookus.Pikkus-est.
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
        public bool JatkuRobot;
        class JLugu { public string Kes, Nimi, Ekraan, Tagasi, TagasiHaal; public readonly List<object> Osad = new List<object>(); }
        readonly List<JLugu> jlood = new List<JLugu>(); string jLopp = "Lugu sai läbi. Varsti algab uus lugu!"; const string JATKUB = "JÄTKUB";

        void JatkuAlgus()
        {
            var ta = Resources.Load<TextAsset>("Kures/lugu_jatku"); if (ta == null) return; var j = OJson.Parse(ta.text); var lo = OJson.S(j, "lopp"); if (!string.IsNullOrEmpty(lo)) jLopp = lo;
            foreach (var l in OJson.L(j, "lood"))
            {
                var jl = new JLugu { Kes = OJson.S(l, "kes"), Nimi = OJson.S(l, "nimi"), Ekraan = OJson.S(l, "ekraan"), Tagasi = OJson.S(l, "tagasi"), TagasiHaal = OJson.S(l, "tagasi_haal") }; if (!hahmud.ContainsKey(jl.Kes)) continue; int i = 0;
                foreach (var o in OJson.L(l, "osad"))
                {
                    var p = new Palve { Id = "j_" + jl.Kes + "_" + i, Kes = jl.Kes, Tahvel = OJson.S(o, "tahvel"), Kuula = OJson.S(o, "kuula"), A = o, Yhik = "voor", Mundid = OJson.I(o, "mundid", 1) };
                    int sm = 0, vo = 0; foreach (var s in OJson.L(o, "sammud")) { var v = OJson.L(s, "voorud"); if (v != null && v.Count > 0) { sm++; vo += v.Count; } } p.Min = Mathf.Max(1, sm); p.Max = Mathf.Max(p.Min, vo);
                    PILT[p.Id] = OJson.S(o, "pilt"); palved.Add(p); jl.Osad.Add(o); i++;
                }
                jlood.Add(jl);
            }
            JatkuEhita();
        }
        static bool OnJatku(Palve p) { return p.Id.StartsWith("j_"); }
        /// jätkulood algavad, kui kolm esimest palvet on tehtud; robotitel ainult kuresjatku
        bool JatkuLahti() { if (!PaevOn || Auto && !JatkuRobot) return false; var t = Hulk("tehtud"); return t.Contains("tuuli_kiri") && t.Contains("muhv_saiad") && t.Contains("leeni_raamat"); }
        Palve JatkuOsa(JLugu l)
        {
            int k = G("j_" + l.Kes); if (k >= l.Osad.Count) return null; if (k > 0 && !JatkuRobot && PS("j_" + l.Kes + "_p") == Tana()) return null; // üks osa päevas
            return palved.Find(x => x.Id == "j_" + l.Kes + "_" + k);
        }
        /// tänased jätkulood (kuni 2), elanike järjekord vahetub päeviti
        List<Palve> JatkuTana()
        {
            var r = new List<Palve>(); if (jlood.Count == 0 || !JatkuLahti()) return r; int s = Hash(Tana()) % jlood.Count;
            for (int i = 0; i < jlood.Count && r.Count < 2; i++) { var p = JatkuOsa(jlood[(s + i) % jlood.Count]); if (p != null) r.Add(p); }
            return r;
        }

        IEnumerator Jatku(Palve p, int n)
        {
            var o = p.A; var jl = jlood.Find(x => x.Kes == p.Kes); int k = int.Parse(p.Id.Substring(p.Id.LastIndexOf('_') + 1)); var h = hahmud[p.Kes]; string nm = "j_" + p.Kes + k;
            yield return Mine(h.Pos, 3.4f, jl.Ekraan, p.Kuula); yield return Kohtu(p.Kes, nm); h.Anim("Wave"); yield return Talk(Read(o, "algus")); Tagasi();
            var sammud = OJson.L(o, "sammud"); var mitu = new int[sammud.Count]; int jaak = n;   // iga voorudega samm vähemalt 1 voor, ülejäänud jagatakse järjest
            for (int i = 0; i < sammud.Count; i++) { var v = OJson.L(sammud[i], "voorud"); if (v != null && v.Count > 0) { mitu[i] = 1; jaak--; } }
            for (int pass = 0; jaak > 0 && pass < 12; pass++) for (int i = 0; i < sammud.Count && jaak > 0; i++) { var v = OJson.L(sammud[i], "voorud"); if (v != null && mitu[i] < v.Count) { mitu[i]++; jaak--; } }
            bool eemal = false;
            for (int i = 0; i < sammud.Count; i++)
            {
                var s = sammud[i]; var t = OJson.S(s, "t");
                if (t == "vii") { yield return JVii(s, nm + "_" + i); eemal = true; continue; }
                if (eemal) { yield return Mine(h.Pos, 3.4f, jl.Tagasi, jl.TagasiHaal); yield return Kohtu(p.Kes); Tagasi(); eemal = false; }
                yield return JVali(s, mitu[i], t == "loe", nm + "_" + i);
            }
            if (eemal) yield return Mine(h.Pos, 3.4f, jl.Tagasi, jl.TagasiHaal);
            yield return Kohtu(p.Kes, nm + "_lopp"); h.Anim("Happy"); yield return Talk(Read(o, "lopp"));
            var eh = OJson.S(o, "ehita"); if (!string.IsNullOrEmpty(eh)) { HulgaLisa("j_ehitised", eh); JatkuEhita(); yield return JEhitisPilt(eh, nm + "_ehitis"); }
            P("j_" + p.Kes, k + 1); PSet("j_" + p.Kes + "_p", Tana());
            if (k + 1 >= jl.Osad.Count) { StartCoroutine(Konfetid(h.Pos + Vector3.up * 2.4f)); yield return Talk(jLopp); } else { var ho = OJson.S(o, "homme"); if (!string.IsNullOrEmpty(ho)) yield return Talk(ho); }
            Tagasi(); if (JatkuRobot && jlood.All(x => G("j_" + x.Kes) >= x.Osad.Count)) Done = true;
        }
        static string[] Read(object o, string k) { var l = OJson.L(o, k); return l == null ? new string[0] : l.Select(x => x as string).Where(x => !string.IsNullOrEmpty(x)).ToArray(); }

        /// vii asi elanikele: mine, anna (ese), kuula vastust, saa (saad)
        IEnumerator JVii(object s, string pilt)
        {
            var ese = OJson.S(s, "ese"); int m = 0;
            foreach (var x in OJson.L(s, "kellele"))
            {
                var ke = OJson.S(x, "kes"); LoheViil.Hahm hh; if (!JHahm(ke, out hh)) continue;
                yield return Mine(hh.Pos, 3.4f, OJson.S(x, "ekraan"), OJson.S(x, "haal")); yield return Kohtu(ke, pilt + "_" + m); if (!string.IsNullOrEmpty(ese)) yield return JEse(ese);
                hh.Anim("Happy"); var v = OJson.S(x, "vastus"); if (v != null) yield return Talk(v); var sa = OJson.S(x, "saad"); if (!string.IsNullOrEmpty(sa)) yield return JEse(sa); Tagasi(); m++;
            }
        }
        bool JHahm(string id, out LoheViil.Hahm h) { h = null; if (!hahmud.ContainsKey(id)) return false; h = hahmud[id]; if (!h.gameObject.activeSelf) h.gameObject.SetActive(true); return true; }
        /// asi hüppab ekraani keskel üles ja kaob
        IEnumerator JEse(string e)
        {
            var tx = OppeUi.Emoji(e); if (tx == null) yield break; var r = OppeUi.Raw(hud.Play, tx, new Vector2(240, 240)); OppeUi.At(r.rectTransform, MID, new Vector2(0, 120), new Vector2(240, 240)); r.raycastTarget = false; Sfx.I.Play("chime", .6f);
            float t = 0, T = Auto ? .5f : 1.3f; while (t < T) { t += Time.deltaTime; float a = t / T; r.rectTransform.localScale = Vector3.one * U.EaseOutBack(Mathf.Clamp01(a * 2.5f)); r.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((a - .75f) * 4)); yield return null; } Destroy(r.gameObject);
        }

        /// vali/loe: rida üleval (muster, raamat, kiri), kaardid all. o = -1 → kõik vastused sobivad (lapse valik)
        IEnumerator JVali(object s, int mitu, bool loe, string pilt)
        {
            var voorud = OJson.L(s, "voorud"); var vihje = OJson.S(s, "vihje"); bool haal = OJson.B(s, "haal"); GameObject g; var l = Leht(OJson.S(s, "leht") ?? "", out g);
            for (int r = 0; r < mitu && r < voorud.Count; r++)
            {
                var v = voorud[r]; var sisu = OppeUi.Rt(l, "voor"); OppeUi.Place(sisu, 0, 0, 1, 1); var k = OJson.S(v, "k");
                var lab = new List<string>(); var emo = new List<string>(); var arv = new List<int>(); var mo = new List<float>(); int oige; var rida = OJson.Ls(v, "rida") ?? new List<string>();
                if (loe)
                {
                    int n = OJson.I(v, "n", 3); var e = OJson.S(v, "e"); rida = Enumerable.Repeat(e, n).ToList(); var nums = Valikud(n, Fookus.Kergem ? 2 : 3);
                    foreach (var x in nums) { lab.Add(x.ToString()); emo.Add(null); arv.Add(1); mo.Add(1); } oige = nums.IndexOf(n);
                }
                else
                {
                    foreach (var x in OJson.L(v, "v")) { var a = x as List<object>; lab.Add(a.Count > 0 ? a[0] as string ?? "" : ""); emo.Add(a.Count > 1 ? a[1] as string : null); arv.Add(a.Count > 2 && a[2] is double ? (int)(double)a[2] : 1); mo.Add(a.Count > 3 && a[3] is double ? (float)(double)a[3] : 1); }
                    oige = OJson.I(v, "o", 0); if (Fookus.Kergem && oige >= 0 && lab.Count > 2) { int ve = Enumerable.Range(0, lab.Count).Last(i => i != oige); lab.RemoveAt(ve); emo.RemoveAt(ve); arv.RemoveAt(ve); mo.RemoveAt(ve); if (oige > ve) oige--; }
                }
                if (rida.Count > 0) JRida(sisu, rida, rida.Count > 5 ? 120 : 150, 140);
                int N = lab.Count; bool suured = rida.Count == 0 && !loe; var size = loe ? new Vector2(220, 180) : suured ? new Vector2(400, 400) : new Vector2(330, 290); float y = loe ? -230 : suured ? -60 : -200, sam = Mathf.Min(size.x + 44, 1480f / N);
                int pick = -1, proov = 0; var kb = new Plaat[N];
                for (int i = 0; i < N; i++)
                {
                    int q = i; bool kuhi = emo[i] != null && (arv[i] > 1 || mo[i] < .99f); kb[i] = Kaart(sisu, lab[i], kuhi ? null : emo[i], new Vector2((i - (N - 1) * .5f) * sam, y), size, () => { pick = q; JKuula(lab[q], haal); }, loe ? 110 : 50);
                    if (kuhi) JKuhi(kb[i].Sisu, emo[i], arv[i], mo[i], size);
                }
                if (k != null && lehtJutt != null) lehtJutt.text = Puhas(k); if (k != null) yield return Talk(k); yield return Pilt(pilt + "_" + r);
                while (true)
                {
                    pick = -1; yield return Oota(() => pick >= 0 && !raagib, .45f, () => pick = oige < 0 ? r % N : proov == 0 && robotVale2 ? (oige + 1) % N : oige);
                    if (oige < 0 || pick == oige) break; robotVale2 = false; proov++; Sfx.I.Play("tip", .6f); StartCoroutine(Raputa(kb[pick].Root)); yield return Talk(vihje ?? k ?? Kiida()); if (proov >= 2) Kuma(kb[oige], true);
                }
                Vastus(proov == 0); Kuma(kb[pick], true); Sfx.I.Play("chime", .8f); for (int i = 0; i < N; i++) kb[i].B.interactable = false;
                var sv = OJson.S(v, "salvesta"); if (sv != null) PSet(sv, lab[pick] != "" ? lab[pick] : emo[pick] ?? "");
                yield return Talk(OJson.S(v, "oige") ?? (proov == 0 ? Kiida() : kiitus[2])); Destroy(sisu.gameObject);
            }
            Sulge(g);
        }
        void JKuula(string lab, bool haal)
        {
            int a; if (int.TryParse(lab, out a)) { Arv(a); return; } if (!haal || string.IsNullOrEmpty(lab)) return; Ytle(lab.Substring(0, 1) + lab.Substring(1).ToLowerInvariant());
        }
        void JRida(RectTransform p, IList<string> rida, float s, float y)
        {
            float sam = s + 22; for (int i = 0; i < rida.Count; i++) { var tx = OppeUi.Emoji(rida[i]); if (tx == null) continue; var im = OppeUi.Raw(p, tx, new Vector2(s, s)); OppeUi.At(im.rectTransform, MID, new Vector2((i - (rida.Count - 1) * .5f) * sam, y), new Vector2(s, s)); im.raycastTarget = false; }
        }
        /// mitu sama pilti kaardil (virn, tort) või üks pilt eri suuruses (pakid)
        static void JKuhi(RectTransform p, string e, int n, float mo, Vector2 size)
        {
            var tx = OppeUi.Emoji(e); if (tx == null) return; int cols = Mathf.Min(n, 3), rows = (n + cols - 1) / cols; float s = Mathf.Min((size.x - 40) / cols, (size.y - 40) / rows) * (n == 1 ? .85f * mo : .92f);
            for (int i = 0; i < n; i++) { int rw = i / cols, c = i % cols, m = Mathf.Min(cols, n - rw * cols); var im = OppeUi.Raw(p, tx, new Vector2(s, s)); OppeUi.At(im.rectTransform, MID, new Vector2((c - (m - 1) * .5f) * s, ((rows - 1) * .5f - rw) * s), new Vector2(s, s)); im.raycastTarget = false; }
        }

        // ---------- lugude jäljed linnas: kohviku silt ja lauad ----------
        readonly List<GameObject> jEhit = new List<GameObject>();
        static readonly Vector3 MUHV_N = new Vector3(.464f, 0, -.886f);
        void JatkuEhita()
        {
            foreach (var g in jEhit) if (g != null) Destroy(g); jEhit.Clear(); var e = Hulk("j_ehitised"); var n = MUHV_N; var sv = Vector3.Cross(Vector3.up, n);
            if (e.Contains("kohvik_silt"))
            {
                var q = On(pagarP - n * 2.6f + sv * 1.7f); // pagarikoja ukse kõrval seina ääres
                var go = Part("kohvikusilt", q, U.Yaw(n), b => { b.Box(new Vector3(-.06f, 0, -.06f), new Vector3(.06f, 1.5f, .06f), KC.PuitTume, KC.PuitTume, false); b.Box(new Vector3(-.85f, 1.45f, -.05f), new Vector3(.85f, 2.1f, .05f), KC.Puit, KC.Puit, false, true); b.Box(new Vector3(-.9f, 2.1f, -.07f), new Vector3(.9f, 2.18f, .07f), KC.PuitTume, KC.PuitTume, false, true); });
                jEhit.Add(go); var nimi = PS("muhv_nimi"); if (nimi == "") nimi = "KOHVIK";
                Kures.LooSilt(go.transform, nimi, q + Vector3.up * 1.78f + n * .07f, n, .0085f, new Color(.32f, .17f, .06f)); Kures.LooSilt(go.transform, nimi, q + Vector3.up * 1.78f - n * .07f, -n, .0085f, new Color(.32f, .17f, .06f));
            }
            if (e.Contains("kohvik_lauad"))
                for (int i = 0; i < 2; i++)
                {
                    float sx = i == 0 ? -3.3f : 3.6f; var q = On(S.Vaba(new Vector2(pagarP.x + n.x * 2.4f + sv.x * sx, pagarP.z + n.z * 2.4f + sv.z * sx), 1.1f)); var kv = i == 0 ? KC.KlotsPun : KC.KlotsSin;
                    var go = Part("kohvikulaud" + i, q, U.Yaw(n) + i * 35, b =>
                    {
                        b.Cyl(Vector3.zero, .07f, .74f, 8, KC.Must, KC.Must); b.Cyl(new Vector3(0, .72f, 0), .55f, .05f, 16, KC.Puit, KC.Aar); b.Cyl(new Vector3(0, .77f, 0), .035f, 1.5f, 6, KC.PuitTume, KC.PuitTume); b.Cyl(new Vector3(0, 2.2f, 0), 1.15f, .07f, 16, kv, kv);
                        foreach (var a in new[] { 0f, 180f })
                        {
                            var d = Quaternion.Euler(0, a, 0) * Vector3.right * .95f; var tv = Quaternion.Euler(0, a, 0) * Vector3.right;
                            foreach (var x in new[] { -.16f, .16f }) foreach (var z in new[] { -.16f, .16f }) b.Box(d + new Vector3(x - .025f, 0, z - .025f), d + new Vector3(x + .025f, .44f, z + .025f), KC.PuitTume, KC.PuitTume, false);
                            b.Box(d + new Vector3(-.2f, .42f, -.2f), d + new Vector3(.2f, .47f, .2f), KC.Puit, KC.PuitTume, false, true); var bc = d + tv * .2f; b.Box(bc + new Vector3(-.03f, .47f, -.2f), bc + new Vector3(.03f, .95f, .2f), KC.Puit, KC.PuitTume, false, true);
                        }
                    });
                    jEhit.Add(go);
                }
        }
        IEnumerator JEhitisPilt(string eh, string pilt)
        {
            var gl = jEhit.Where(x => x != null && x.name.StartsWith(eh == "kohvik_silt" ? "kohvikusilt" : "kohvikulaud")).ToList(); if (gl.Count == 0) yield break; var c = gl.Aggregate(Vector3.zero, (a, x) => a + x.transform.position) / gl.Count; var n = MUHV_N;
            bool silt = eh == "kohvik_silt"; var t0 = c + Vector3.up * (silt ? 1.7f : 1.2f); var cam = silt ? c + n * 4.2f + Vector3.up * 2.3f : c + n * 2.2f + Vector3.up * 7.5f; // silt eest, lauad // kõrgelt tänava kohalt: kitsas tänav, seinad ei jää ette
            CamRig.I.Shot(q => cam, q => t0, 50); Sfx.I.Play("chime", .7f); yield return new WaitForSeconds(Auto ? .4f : 2.2f); yield return Pilt(pilt); if (Auto) yield return new WaitForSeconds(.2f);
        }

        /// robot: kõik 18 osa tahvli kaudu järjest (päevapiirang maha)
        IEnumerator JatkuRobotKaik()
        {
            int g0 = 0, max = Capture.Seq() == "kuresjatku" ? 9 : Capture.Seq() == "kuresjatku2" ? 6 : 30; // 900 s: kuresjatku = Tuuli + Muhv 1–3, kuresjatku2 = Muhv 4–6 + Leeni 1–3, kuresjatku3 = Leeni 4–6
            while (!Done && g0++ < max)
            {
                var L = Pakkumine(); int ix = L.FindIndex(OnJatku); if (ix < 0) { Vigu.Add("jätkulugu puudub tahvlil"); break; }
                if (g0 == 1) { Kaardid(); var tb = tahvelGo.transform.position; CamRig.I.Shot(q => tb + UKS_N * 4.4f + Vector3.up * 2.1f - UKS_E * .6f, q => tb + Vector3.up * 1.55f, 48); yield return new WaitForSeconds(.5f); yield return Pilt("j_tahvel"); yield return new WaitForSeconds(.3f); Tagasi(); }
                robotValik = ix; Palve p = null; yield return Vali(x => p = x); if (p == null || !OnJatku(p)) { Vigu.Add("robot valis " + (p == null ? "ehituse" : p.Id)); break; }
                yield return Aita(p); Mark(p.Id); yield return TahvliJuures();
            }
            Debug.Log("[K] kuresjatku osi " + jlood.Sum(x => G("j_" + x.Kes)) + "/" + jlood.Sum(x => x.Osad.Count) + " sildil " + PS("muhv_nimi"));
        }
    }
}
