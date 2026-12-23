// Kuressaare lugu (O-288, kinnitatud plaan 02.12 „Kuressaare mängu esimene päev“): plats → raekoja tahvel → 3 palvet → muna → kodu hoov → koorumine → Beriti → tuli tornis.
// Laused ja palvete andmed: Resources/Kures/lugu_*.json (tools/saar/kuressaare/lugu). Iga juhis häälega, SUURED TÄHED, kella ja kaotust pole, aadressi ekraanil pole.
// Keskendumine (O-280): Fookus.Pikkus = min + round((max − min) × k), k = clamp((span − 3) / 9); 2 head palvet järjest → 1 ühik pikem; vead → kergem samm, mitte lühem.
// Robot: -kseq kureslugu (Auto): käib teeotsijaga sihtideni, vajutab nupud, vastab (iga palve esimene vastus valesti, et ka abi saaks läbi mängitud).
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Klotsi.Oppe;

namespace Klotsi
{
    /// lapse keskendumise mõõt: kui pikki palveid ta hea tulemusega lõpuni teeb
    public static class Fookus
    {
        public static string Ees = ""; // robotil oma võtmed
        public static float Span { get { return PlayerPrefs.GetFloat(Ees + "kures_fookus", 3); } set { PlayerPrefs.SetFloat(Ees + "kures_fookus", value); } }
        public static int Head { get { return PlayerPrefs.GetInt(Ees + "kures_fookus_head", 0); } set { PlayerPrefs.SetInt(Ees + "kures_fookus_head", value); } }
        /// viimane palve läks raskelt → järgmises vähem valikuid ja abi kohe
        public static bool Kergem { get { return PlayerPrefs.GetInt(Ees + "kures_fookus_kergem", 0) > 0; } set { PlayerPrefs.SetInt(Ees + "kures_fookus_kergem", value ? 1 : 0); } }
        public static int Pikkus(int min, int max) { float k = Mathf.Clamp01((Span - 3) / 9f); return min + Mathf.RoundToInt((max - min) * k); }
        /// palve lõpp: hea = ≥ 70 % vastustest esimesel korral õiged ja kuni 1 pikk paus (> 25 s)
        public static bool Lopp(string id, int n, int kokku, int oige, int pausid, float aeg, int min, int max)
        {
            bool hea = (kokku == 0 || oige >= kokku * .7f - .001f) && pausid <= 1;
            if (hea) { Kergem = false; Head++; if (Head >= 2) { Head = 0; Span = Mathf.Min(12, Span + 9f / Mathf.Max(1, max - min) + .01f); } } else { Head = 0; Kergem = kokku > 0 && oige < kokku * .7f - .001f; }
            var c = CultureInfo.InvariantCulture; var l = PlayerPrefs.GetString(Ees + "kures_fookus_logi", "").Split('\n').Where(s => s != "").ToList();
            l.Add(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm", c) + "|" + id + "|" + n + "|" + oige + "/" + kokku + "|" + pausid + "|" + aeg.ToString("0", c) + "|" + Span.ToString("0.0", c) + (hea ? "|hea" : "|raske")); while (l.Count > 60) l.RemoveAt(0);
            PlayerPrefs.SetString(Ees + "kures_fookus_logi", string.Join("\n", l.ToArray())); PlayerPrefs.Save(); return hea;
        }
    }

    public partial class KuresLugu : MonoBehaviour
    {
        public static KuresLugu I;
        public Kures S; public Klotsu K; Hud hud; public Beriti Ber;
        public bool Auto, Done, Kaua; public string Samm = "algus", ShotReq; public float T0; public int Kinni, TeePuudu; public float MaxOtsing;
        public readonly List<string> Log = new List<string>(), Vigu = new List<string>(); public readonly Dictionary<string, float> Times = new Dictionary<string, float>();

        // ---------- andmed ----------
        public class Palve { public string Id, Kes, Tahvel, Kuula, Stseen, Yhik, Ese; public int Min, Max, Mundid; public object A; public Dictionary<string, int> Klotsid = new Dictionary<string, int>(); public List<string> Read = new List<string>(); }
        readonly Dictionary<string, List<string>> read = new Dictionary<string, List<string>>(); readonly List<Palve> palved = new List<Palve>(); readonly List<string> kiitus = new List<string>();
        static readonly Dictionary<string, string> PILT = new Dictionary<string, string> { { "tuuli_kiri", "📮" }, { "muhv_saiad", "🥚" }, { "leeni_raamat", "📕" } };
        static readonly Dictionary<string, string> LOOM = new Dictionary<string, string> { { "tuuli", "🐰" }, { "muhv", "🐻" }, { "leeni", "🦒" }, { "leopold", "👑" }, { "kilpkonn", "🐢" } };
        void Lae()
        {
            var j = OJson.Parse(Resources.Load<TextAsset>("Kures/lugu_kord1").text);
            foreach (var s in OJson.L(j, "stseenid")) read[OJson.S(s, "id")] = OJson.L(s, "read").Select(r => OJson.S(r, "voti")).ToList();
            foreach (var k in OJson.L(j, "kiitus")) kiitus.Add(OJson.S(k, "voti")); foreach (var p in OJson.L(j, "palved")) palved.Add(Loe(p));
        }
        static Palve Loe(object o)
        {
            var p = new Palve { Id = OJson.S(o, "id"), Kes = OJson.S(o, "kes"), Tahvel = OJson.S(o, "tahvel"), Stseen = OJson.S(o, "stseen"), A = OJson.O(o, "andmed"), Kuula = OJson.S(OJson.O(o, "kuula"), "voti") };
            var l = OJson.L(o, "pikkus"); p.Min = (int)(double)l[0]; p.Max = (int)(double)l[1]; p.Yhik = l[2] as string; var t = OJson.O(o, "tasu"); p.Mundid = OJson.I(t, "mundid"); p.Ese = OJson.S(t, "ese"); var kl = OJson.O(t, "klotsid"); if (kl != null) foreach (var kv in kl) p.Klotsid[kv.Key] = (int)(double)kv.Value;
            return p;
        }
        string[] R(string st, params int[] i) { var l = read[st]; return i.Length == 0 ? l.ToArray() : i.Select(k => l[k]).ToArray(); }

        // ---------- salvestus ----------
        static string V(string k) { return Fookus.Ees + "kures_" + k; }
        static int G(string k, int d = 0) { return PlayerPrefs.GetInt(V(k), d); }
        static void P(string k, int v) { PlayerPrefs.SetInt(V(k), v); PlayerPrefs.Save(); }
        static List<string> Hulk(string k) { return PlayerPrefs.GetString(V(k), "").Split(',').Where(s => s != "").ToList(); }
        static void HulgaLisa(string k, string v) { var l = Hulk(k); if (!l.Contains(v)) l.Add(v); PlayerPrefs.SetString(V(k), string.Join(",", l.ToArray())); PlayerPrefs.Save(); }
        static void HulgaPane(string k, List<string> l) { PlayerPrefs.SetString(V(k), string.Join(",", l.ToArray())); PlayerPrefs.Save(); }
        public static void Nulli() { foreach (var k in new[] { "samm", "tehtud", "taht", "muna", "ohtu", "tahti", "mundid", "puit", "kivi", "klaas", "katusekivi", "sai", "fookus", "fookus_head", "fookus_kergem", "fookus_logi", "jarg", "saladus", "sal_t", "tund_paev", "tunde", "retked", "retk_t", "retked_tehtud", "retk_kleebised", "kroon", "paev", "uudis", "homme", "uud_aj", "tana", "tana_vihje", "uudis_tehtud", "peidus", "peid_paev", "pesas", "elukad", "killud", "aare_n", "nina_opp", "paevi", "seikl", "seikl_pt", "seikl_paev", "seikl_algus", "seikl_kleebised", "varjud_ara", "oskus", "j_muhv", "j_leeni", "j_tuuli", "j_muhv_p", "j_leeni_p", "j_tuuli_p", "j_ehitised", "muhv_nimi", "avastused", "ehitised", "ehitus", "kiht", "raamatuid", "vaba", "paat", "aed", "puha_paev", "lipp_kuusk", "lipp_jaanituli" }) PlayerPrefs.DeleteKey(V(k)); foreach (var pid in new[] { "joulud", "vabariik", "vastlad", "lihavotted", "jaanid", "mardid", "kadrid" }) for (int y = 2024; y <= 2032; y++) PlayerPrefs.DeleteKey(V("puha_" + pid + "_" + y)); /* O-308 */ PlayerPrefs.Save(); }

        // ---------- algus ----------
        static readonly Vector3 UKS_C = new Vector3(-5.24f, 0, 6.1f), UKS_N = new Vector3(-.7979f, 0, .6028f), UKS_E = new Vector3(.6028f, 0, .7979f);
        Vector3 uksP, tahvelP, turgP, turgN, pagarP, raamP, postP, tammP, koduP, pesaP; GameObject tahvelGo, sihik, muna, pesa, rattaKorv; readonly List<GameObject> jaljed = new List<GameObject>(); Mesh jalgParem, jalgVasak;
        Kures.Teeleidja tee; readonly Dictionary<string, LoheViil.Hahm> hahmud = new Dictionary<string, LoheViil.Hahm>(); OppeHeli heli;
        public static KuresLugu Begin(Transform parent, Kures s, Klotsu k, Hud h, bool auto)
        {
            var go = new GameObject("kureslugu"); go.transform.SetParent(parent, false); var v = go.AddComponent<KuresLugu>(); I = v; v.S = s; v.K = k; v.hud = h; v.Auto = auto; Fookus.Ees = auto ? "robot_" : ""; if (auto) Nulli(); v.Kaua = Capture.Seq() == "kurespalved"; if (v.Kaua) { P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 3); HulgaPane("tehtud", new List<string> { "tuuli_kiri", "muhv_saiad", "leeni_raamat" }); HulgaPane("jarg", Hulk("tehtud")); Fookus.Span = 6; } v.Vabas = Capture.Seq() == "kuresvaba"; if (v.Vabas) HulgaPane("ehitised", new List<string> { "paadisild", "manguvaljak", "raamatukapp", "laternad", "tuuleveski", "lohetorn" }); v.Linnas = Capture.Seq() == "kureslinn" || v.Vabas; if (v.Linnas) { P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 8); P("saladus", 1); HulgaPane("tehtud", new List<string> { "tuuli_kiri", "muhv_saiad", "leeni_raamat" }); HulgaPane("jarg", Hulk("tehtud")); Fookus.Span = 6; foreach (var m in KL_E.Keys) P(m, m == "puit" ? 5 : 40); } v.Salad = Capture.Seq() == "kuressaladus"; if (v.Salad) { P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 12); P("saladus", 1); P("sal_t", 6); HulgaPane("tehtud", new List<string> { "tuuli_kiri", "muhv_saiad", "leeni_raamat" }); HulgaPane("jarg", Hulk("tehtud")); Fookus.Span = 9; } v.RetkRobot = Capture.Seq() == "kuresretked"; if (v.RetkRobot) { P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 30); P("saladus", 5); P("sal_t", 30); P("retked", 1); P("raamatuid", 8); HulgaPane("tehtud", new List<string> { "tuuli_kiri", "muhv_saiad", "leeni_raamat" }); HulgaPane("jarg", Hulk("tehtud")); Fookus.Span = 6; } v.JatkuRobot = Capture.Seq() == "kuresjatku" || Capture.Seq() == "kuresjatku2" || Capture.Seq() == "kuresjatku3"; if (Capture.Seq() == "kuresjatku3") { P("j_tuuli", 6); P("j_muhv", 6); P("j_leeni", 3); HulgaPane("j_ehitised", new List<string> { "kohvik_silt", "kohvik_lauad" }); PSet("muhv_nimi", "MESIKÄPP"); } if (Capture.Seq() == "kuresjatku2") { P("j_tuuli", 6); P("j_muhv", 3); HulgaPane("j_ehitised", new List<string> { "kohvik_silt", "kohvik_lauad" }); PSet("muhv_nimi", "KARU KOOK"); } if (v.JatkuRobot) { P("seikl", 99); P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 3); P("saladus", 5); P("sal_t", 999); P("retked", 8); HulgaPane("tehtud", new List<string> { "tuuli_kiri", "muhv_saiad", "leeni_raamat" }); HulgaPane("jarg", Hulk("tehtud")); Fookus.Span = 6; } v.OskusRobot = Capture.Seq() == "kuresoskus"; if (v.OskusRobot) { P("seikl", 99); P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 3); P("saladus", 5); P("sal_t", 999); P("retked", 8); HulgaPane("tehtud", new List<string> { "tuuli_kiri", "muhv_saiad", "leeni_raamat" }); HulgaPane("jarg", Hulk("tehtud")); Fookus.Span = 6; } v.SeiklRobot = Capture.Seq() == "kuresseiklus" || Capture.Seq() == "kuresseiklus2" || Capture.Seq() == "kuresseiklus3"; if (v.SeiklRobot) { P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 3); P("saladus", 5); P("sal_t", 999); P("retked", 8); HulgaPane("tehtud", new List<string> { "tuuli_kiri", "muhv_saiad", "leeni_raamat" }); HulgaPane("jarg", Hulk("tehtud")); Fookus.Span = 6; } v.SoitRobot = Capture.Seq() == "kuressoit"; v.AegRobot = Capture.Seq() == "kuresoo"; v.HooaegRobot = Capture.Seq() == "kureshooaeg"; v.PuhadRobot = Capture.Seq() == "kurespuhad"; v.MeriRobot = Capture.Seq() == "kuresmeri"; v.RahvasRobot = Capture.Seq() == "kuresrahvas"; v.IluRobot = Capture.Seq() == "kuresilu" || Capture.Seq() == "kuresilutalv" || v.SoitRobot || v.AegRobot || v.HooaegRobot || v.PuhadRobot || v.MeriRobot || v.RahvasRobot; if (v.IluRobot) { P("seikl", 99); P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 3); P("saladus", 5); P("sal_t", 999); P("retked", 8); } v.LeidRobot = Capture.Seq() == "kuresleiud"; if (v.LeidRobot) { P("seikl", 99); P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 3); P("saladus", 5); P("sal_t", 999); P("retked", 8); HulgaPane("tehtud", new List<string> { "tuuli_kiri", "muhv_saiad", "leeni_raamat" }); HulgaPane("jarg", Hulk("tehtud")); Fookus.Span = 6; } v.PaevRobot = Capture.Seq() == "kurespaev"; if (v.PaevRobot) { P("seikl", 99); P("samm", 2); P("muna", 4); P("ohtu", 1); P("tahti", 3); P("saladus", 5); P("sal_t", 999); P("retked", 8); HulgaPane("tehtud", new List<string> { "tuuli_kiri", "muhv_saiad", "leeni_raamat" }); HulgaPane("jarg", Hulk("tehtud")); Fookus.Span = 6; } v.Setup(); return v;
        }
        float H(Vector3 p) { return S.Ground(p); }
        Vector3 On(Vector3 p) { p.y = H(p); return p; }
        GameObject Part(string nm, Vector3 at, float yaw, System.Action<KB> make) { var kb = new KB { Solid = false }; make(kb); var g = kb.Go(nm, transform); g.transform.position = at; g.transform.rotation = Quaternion.Euler(0, yaw, 0); return g; }
        void Setup()
        {
            T0 = Time.time; KuresElanik.Sees = true; Lae(); tee = new Kures.Teeleidja(S); if (Env.On("teeproov")) StartCoroutine(TeeProov()); heli = new OppeHeli(gameObject); K.RunSpeed = 6.2f; // linn on suur: jooksuga 60 % kiirem
            uksP = S.Vaba(new Vector2(UKS_C.x + UKS_N.x * 5.2f, UKS_C.z + UKS_N.z * 5.2f), .9f); var tb = UKS_C + UKS_E * 5.6f + UKS_N * 1.7f; tb.y = H(tb); tahvelP = S.Vaba(new Vector2(tb.x + UKS_N.x * 2.6f, tb.z + UKS_N.z * 2.6f), .9f);
            turgP = S.Vaba(new Vector2(-24, 20), 2.6f); turgN = U.Flat(UKS_C - turgP).normalized;
            pagarP = S.Vaba(new Vector2(-105.3f + .464f * 3.2f, 58.2f - .886f * 3.2f)); raamP = S.Vaba(new Vector2(64.86f + .65f * 3.2f, 35.24f - .76f * 3.2f));
            Vector3 pn; if (!S.UksKoht(54510524, out postP, out pn)) { postP = new Vector3(-9, 0, 146); pn = Vector3.back; } postP = S.Vaba(new Vector2(postP.x + pn.x, postP.z + pn.z));
            tammP = VanaTamm(); koduP = S.Vaba(new Vector2(263.5f, -240.5f), 1.4f); pesaP = S.Vaba(new Vector2(260.5f, -239.5f), .6f, true);
            TahvelEhita(tb); TurgEhita(); Majasilt("MUHV", pagarP, new Vector3(.464f, 0, -.886f), KC.LillKollane); Majasilt("LEENI", raamP, new Vector3(.65f, 0, -.76f), KC.KlotsSin); Majasilt("TUULI", postP, pn, KC.KlotsPun);
            var kb = new KB { Solid = false }; kb.Glass(new Vector3(-.3f, 0, -.3f), new Vector3(.3f, 16, .3f)); sihik = kb.Go("sihik", transform); sihik.SetActive(false);
            var jm = Mats.Emit(Texture2D.whiteTexture, new Color(1f, .82f, .25f), new Color(1.9f, 1.25f, .25f)); var mb = JalaKuju(1); jalgVasak = JalaKuju(-1).Mesh("jalg_vasak"); var j0 = mb.Go("jalg", transform, jm); jalgParem = j0.GetComponent<MeshFilter>().sharedMesh; foreach (var r in j0.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; for (int i = 0; i < 24; i++) { var g = i == 0 ? j0 : Instantiate(j0, transform); g.SetActive(false); jaljed.Add(g); }
            muna = MunaEhita(); muna.SetActive(false);
            pesa = Part("pesa", pesaP, 0, b => { for (int i = 0; i < 12; i++) { float a = i * .5236f; b.Ball(new Vector3(Mathf.Cos(a) * .55f, .12f + (i % 3) * .05f, Mathf.Sin(a) * .55f), new Vector3(.24f, .13f, .24f), 6, i % 2 == 0 ? KC.Puit : KC.PuitTume); } b.Cyl(Vector3.zero, .5f, .1f, 10, KC.LillKollane, KC.LillKollane); });
            // elanikud kohe valmis, peidus kuni laps on lähedal (telefoni kolmnurgad)
            Tegelane("leopold", On(UKS_C + UKS_N * 4.3f + UKS_E * 1.3f), UKS_N); Tegelane("muhv", pagarP, new Vector3(.464f, 0, -.886f)); Tegelane("leeni", raamP, new Vector3(.65f, 0, -.76f)); Tegelane("tuuli", postP, pn); Tegelane("kilpkonn", On(turgP - turgN * 1.7f), turgN);
            Palved2Algus(); JatkuAlgus(); /* O-302 */ Kaardid(); Tegelane("ruudi", kustavP, Vector3.back); hahmud["ruudi"].gameObject.SetActive(false); SaladusAlgus(); LinnAlgus(); IluAlgus(); /* O-304 */ HooaegVali(Hooaeg(Kuu())); /* O-307 */ PuhadUuenda(); /* O-308 */ VabaAlgus(); RahvasAlgus(); /* O-310 */
            var w0 = K.Walkable; K.Walkable = p => w0(p) && !TegelaneEes(p) && !EhitisEes(p); SeisuRiba(); StartCoroutine(Kulg());
        }
        Vector3 VanaTamm()
        {   // suurim lehtpuu lossipargi linnapoolses osas, mille ümber on ruumi
            Vector3 best = new Vector3(-280.5f, 0, -348.5f); return On(best);
        }
        LoheViil.Hahm Tegelane(string id, Vector3 p, Vector3 n)
        {
            var h = new LoheViil.Hahm { Id = id }; float yaw = U.Yaw(n); float hh = id == "kilpkonn" ? 2.6f : id == "muhv" ? 3.75f : id == "tuuli" ? 3.3f : id == "leeni" ? 3.8f : id == "lohe" ? 1f : 0;
            var glb = hh > 0 ? (Glb.Load(Loomake.TripoNimi(id), true) ?? Glb.Load(id + "_ajutine")) : null; /* O-310: Tripo mudel enne ajutist */ RahvasPeida(id);
            if (glb != null && hh > 0) { h.C = Critter.Make(glb, transform, id, hh, null, p, yaw, false); h.C.Ground = q => H(q); } else { h.L = Loomake.Make(id, transform, p, yaw); h.L.Ground = q => H(q); h.L.Look = K.transform; }
            hahmud[id] = h; return h;
        }
        bool TegelaneEes(Vector3 p)
        {
            var k = K.transform.position; if (Auto) return false;
            foreach (var h in hahmud.Values) { if (!h.gameObject.activeInHierarchy) continue; var c = h.Pos; float r = h.Id == "lohe" ? .6f : 1.05f, d1 = (new Vector2(p.x - c.x, p.z - c.z)).sqrMagnitude, d0 = (new Vector2(k.x - c.x, k.z - c.z)).sqrMagnitude; if (d1 < r * r && d1 < d0) return true; }
            return RahvasEes(p, k);
        }
        // ---------- esemed ----------
        void TahvelEhita(Vector3 tb)
        {
            tahvelGo = Part("palvetahvel", tb, U.Yaw(UKS_N), b =>
            {
                foreach (var x in new[] { -1.45f, 1.45f }) b.Box(new Vector3(x - .08f, -.1f, -.08f), new Vector3(x + .08f, 2.55f, .08f), KC.PuitTume, KC.PuitTume, false);
                b.Box(new Vector3(-1.4f, .85f, -.05f), new Vector3(1.4f, 2.35f, .05f), KC.Puit, KC.Puit, false, true); b.Box(new Vector3(-1.5f, 2.33f, -.12f), new Vector3(1.5f, 2.45f, .12f), KC.PuitTume, KC.PuitTume, false, true);
                b.Quad(new Vector3(-1.7f, 2.45f, .35f), new Vector3(1.7f, 2.45f, .35f), new Vector3(1.7f, 2.8f, 0), new Vector3(-1.7f, 2.8f, 0), KC.Katus0); b.Quad(new Vector3(1.7f, 2.45f, -.35f), new Vector3(-1.7f, 2.45f, -.35f), new Vector3(-1.7f, 2.8f, 0), new Vector3(1.7f, 2.8f, 0), KC.Katus0);
                for (int i = 0; i < 3; i++) b.Box(new Vector3(-1.22f + i * .85f, 1.0f, .05f), new Vector3(-1.22f + i * .85f + .74f, 1.95f, .07f), KC.Aar, KC.Aar, false, true);
            });
            Kures.LooSilt(tahvelGo.transform, "PALVED", tb + UKS_N * .09f + Vector3.up * 2.15f, UKS_N, .022f, new Color(1, .97f, .88f)); Kaardid();
        }
        readonly List<GameObject> tKaart = new List<GameObject>();
        void Kaardid()
        {   // tahvli kolm paberit: pildid samad, mis lehel
            foreach (var g in tKaart) Destroy(g); tKaart.Clear(); var P3 = Pakkumine(); var tb = tahvelGo.transform.position; var r = Vector3.Cross(Vector3.up, UKS_N);
            for (int i = 0; i < P3.Count; i++)
            {
                string e; if (!PILT.TryGetValue(P3[i].Id, out e)) continue; var t = OppeUi.Emoji(e); if (t == null) continue; var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(tahvelGo.transform, false);
                q.transform.position = tb + r * (-.85f + i * .85f) + UKS_N * .085f + Vector3.up * 1.47f; q.transform.rotation = Quaternion.LookRotation(-UKS_N, Vector3.up); q.transform.localScale = Vector3.one * .6f; var mr = q.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.sharedMaterial = PiltMat(t); tKaart.Add(q); if (OnJatku(P3[i])) tKaart.Add(Kures.LooSilt(tahvelGo.transform, JATKUB, q.transform.position - Vector3.up * .37f + UKS_N * .01f, UKS_N, .0055f, new Color(.4f, .2f, .05f))); // O-302
            }
        }
        static Material PiltMat(Texture2D t) { var m = Mats.ParticleAlpha(Color.white); m.mainTexture = t; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t); return m; }
        void TurgEhita()
        {
            var g = Part("kilpkonna_turg", turgP, U.Yaw(turgN), b =>
            {
                b.Box(new Vector3(-1.6f, .8f, -.5f), new Vector3(1.6f, .92f, .5f), KC.Puit, KC.PuitTume, false, true); foreach (var x in new[] { -1.5f, 1.4f }) foreach (var z in new[] { -.42f, .32f }) b.Box(new Vector3(x, 0, z), new Vector3(x + .1f, 2.9f, z + .1f), KC.PuitTume, KC.PuitTume, false);
                for (int i = 0; i < 7; i++) { float x0 = -1.85f + i * .53f; var k = i % 2 == 0 ? KC.KlotsPun : KC.Aar; b.Quad(new Vector3(x0, 2.75f, .95f), new Vector3(x0 + .53f, 2.75f, .95f), new Vector3(x0 + .53f, 3.35f, 0), new Vector3(x0, 3.35f, 0), k); b.Quad(new Vector3(x0 + .53f, 2.75f, -.95f), new Vector3(x0, 2.75f, -.95f), new Vector3(x0, 3.35f, 0), new Vector3(x0 + .53f, 3.35f, 0), k); b.Quad(new Vector3(x0, 3.36f, 0), new Vector3(x0 + .53f, 3.36f, 0), new Vector3(x0 + .53f, 2.76f, .95f), new Vector3(x0, 2.76f, .95f), k); b.Quad(new Vector3(x0 + .53f, 3.36f, 0), new Vector3(x0, 3.36f, 0), new Vector3(x0, 2.76f, -.95f), new Vector3(x0 + .53f, 2.76f, -.95f), k); b.Box(new Vector3(x0, 2.55f, -.97f), new Vector3(x0 + .53f, 2.77f, -.93f), k, k, false, true); b.Box(new Vector3(x0, 2.55f, .93f), new Vector3(x0 + .53f, 2.77f, .97f), k, k, false, true); }
                b.Cyl(new Vector3(-.95f, .92f, .05f), .42f, .16f, 10, KC.PuitTume, KC.Puit); for (int i = 0; i < 7; i++) { float a = i * .9f; b.Ball(new Vector3(-.95f + Mathf.Cos(a) * (i == 0 ? 0 : .24f), 1.16f, .05f + Mathf.Sin(a) * (i == 0 ? 0 : .24f)), new Vector3(.1f, .13f, .1f), 7, KC.Aar); }
                for (int i = 0; i < 6; i++) b.Ball(new Vector3(.05f + (i % 3) * .24f, 1.03f, -.1f + (i / 3) * .25f), Vector3.one * .12f, 7, i % 2 == 0 ? KC.KlotsPun : KC.KlotsRoh); for (int i = 0; i < 4; i++) b.Ball(new Vector3(.95f + (i % 2) * .3f, 1.02f, -.1f + (i / 2) * .25f), new Vector3(.2f, .1f, .12f), 7, KC.LillKollane);
            });
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        /// sama nimi, mis ümbrikul: jalgsilt elaniku ukse kõrval
        void Majasilt(string nimi, Vector3 p, Vector3 n, KC c)
        {
            var e = Vector3.Cross(Vector3.up, n); var q = On(p + e * 2.1f); if (!S.Walk(q)) q = On(p - e * 2.1f);
            Part("nimesilt", q, U.Yaw(n), b => { b.Box(new Vector3(-.05f, 0, -.05f), new Vector3(.05f, 1.5f, .05f), KC.PuitTume, KC.PuitTume, false); b.Box(new Vector3(-.85f, 1.3f, -.04f), new Vector3(.85f, 1.95f, .05f), c, c, false, true); b.Box(new Vector3(-.77f, 1.38f, .05f), new Vector3(.77f, 1.87f, .07f), KC.Aar, KC.Aar, false, true); });
            Kures.LooSilt(transform, nimi, q + n * .09f + Vector3.up * 1.62f, n, .03f, new Color(.2f, .12f, .06f));
        }
        GameObject MunaEhita()
        {
            return Part("lohemuna", Vector3.zero, 0, b =>
            {
                b.Ball(new Vector3(0, .55f, 0), new Vector3(.42f, .55f, .42f), 14, KC.Aar);
                for (int i = 0; i < 9; i++) { float a = i * 2.4f, h = .25f + (i % 4) * .18f, rr = .42f * Mathf.Sin(Mathf.Acos(Mathf.Clamp((h - .55f) / .55f, -1, 1))); var n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); b.Ball(new Vector3(0, h, 0) + n * (rr - .01f), new Vector3(.09f - Mathf.Abs(n.x) * .06f, .1f, .09f - Mathf.Abs(n.z) * .06f), 6, KC.LehtRoosa); }
                b.Glass(new Vector3(-.12f, .05f, -.12f), new Vector3(.12f, .1f, .12f));
            });
        }

        // ---------- siht, jäljed, kaamera, jutt ----------
        Vector3 siht; float sihtR; bool onSiht, otsib; List<Vector3> rada; float jalgT, tyhiT, korduT; string vihje; bool raagib, kannab; Button kuld; Text lehtJutt; int pausid; bool pausLoetud; float seisT; Vector3 seisP; int seisN;
        IEnumerator Mine(Vector3 p, float r, string ekraan, string haal)
        {
            siht = On(p); sihtR = r; onSiht = true; rada = null; sihik.transform.position = siht; sihik.SetActive(true); vihje = haal; hud.Hint(ekraan); if (haal != null && !Auto) Sfx.I.Say(haal); korduT = 0; tyhiT = 0; seisN = 0; seisT = 0; StartCoroutine(Otsi());
            while (true) { var d = K.transform.position - siht; d.y = 0; if (d.magnitude < r) break; if (Time.frameCount % 40 == 0) hud.Hint(ekraan); yield return null; }
            onSiht = false; sihik.SetActive(false); foreach (var g in jaljed) g.SetActive(false); hud.Hint(""); if (Auto) K.GoPath(new List<Vector3>(), 0);
        }
        IEnumerator Otsi()
        {
            if (otsib) yield break; otsib = true; var s = siht; List<Vector3> r = null; yield return tee.Otsi(K.transform.position, s, x => r = x); otsib = false; MaxOtsing = Mathf.Max(MaxOtsing, tee.Aeg); if (!onSiht) yield break; if (s != siht) { StartCoroutine(Otsi()); yield break; }
            if (r == null) { TeePuudu++; Vigu.Add("tee puudub → " + siht.ToString("F0") + " (" + tee.Miks + ", algus " + K.transform.position.ToString("F0") + ")"); r = new List<Vector3> { siht }; }
            rada = new List<Vector3> { K.transform.position }; rada.AddRange(r); if (Auto) K.GoPath(r, 9);
        }
        /// robot -kluba teeproov: 200 juhuslikust kohast ja loo sihtidest tee raekoja ukseni
        IEnumerator TeeProov()
        {
            yield return new WaitForSeconds(3); var t = new Kures.Teeleidja(S); var lp = On(UKS_C + UKS_N * 4.3f + UKS_E * 1.3f); var rnd = new System.Random(5); int n = 0, vigu = 0; var algused = new List<Vector3>();
            foreach (var h in hahmud.Values) algused.Add(h.gameObject.transform.position);
            while (algused.Count < 200) { var p = new Vector3(lp.x + rnd.Next(-400, 400), 0, lp.z + rnd.Next(-400, 400)); if (S.Walk(p)) algused.Add(p); }
            foreach (var p in algused)
            {
                foreach (var (a, b) in new[] { (p, lp), (lp, p) })
                {
                    List<Vector3> r = null; var e = t.Otsi(a, b, x => r = x); while (e.MoveNext()) { } n++;
                    if (r == null) { vigu++; Debug.Log("[K] teeproov viga " + a.ToString("F0") + " → " + b.ToString("F0") + ": " + t.Miks); }
                }
                yield return null;
            }
            Debug.Log("[K] teeproov " + n + " otsingut, vigu " + vigu); Application.Quit();
        }
        IEnumerator Talk(params string[] lines)
        {
            raagib = true; foreach (var l in lines)
            {
                string shown = l; LoheViil.Hahm sp = null; if (l.StartsWith("@")) { int ci = l.IndexOf(':'); if (ci > 0) { shown = l.Substring(ci + 1); if (hahmud.TryGetValue(l.Substring(1, ci - 1), out sp) && sp.gameObject.activeInHierarchy) { sp.Face(K.transform.position); sp.Anim(Env.Hide("tunne318") ? "Talk" : Loomake.Tunne(shown)); } } }
                if (lehtJutt != null) lehtJutt.text = shown.ToUpperInvariant(); else hud.Sub(shown.ToUpperInvariant()); Log.Add((Time.time - T0).ToString("0.0", CultureInfo.InvariantCulture) + " " + l); float d = Sfx.I.Say(l); yield return new WaitForSeconds(Auto ? Mathf.Min(.7f, d) : d + .35f);
            }
            if (lehtJutt == null) hud.Sub(""); raagib = false;
        }
        IEnumerator Kuldne(string label)
        {
            bool pressed = false; kuld = hud.Btn(hud.Play, label, new Vector2(.5f, 0), new Vector2(0, 170), new Vector2(560, 170), U.Hex("#ffcf48"), () => pressed = true, 54); float t = 0; var rt = (RectTransform)kuld.transform;
            while (!pressed) { t += Time.deltaTime; rt.localScale = Vector3.one * (1 + Mathf.Sin(t * 5) * .04f); if (Auto && t > .6f) pressed = true; yield return null; }
            Destroy(kuld.gameObject); kuld = null; Sfx.I.Play("tip", .5f);
        }
        /// vaba vaade kahele (seinad, puud ja võrad ei jää ette): proovib ringi ümber paari, eelistab külgvaadet
        void Kaks(Vector3 a, Vector3 b, float kaugus = 6, float silm = 1.5f, float korgus = .9f, float fov = 50) { Vector3 cp, mid; if (KaksVaade(a, b, kaugus, silm, korgus, out cp, out mid) < -1e8f) Vigu.Add("kaamerale pole vaba kohta " + mid.ToString("F0")); var c = cp; var m = mid; CamRig.I.Shot(q => c, q => m, fov); }
        /// kahe tegelase vaate parim koht; tulemus > 2 = mõlemad on kõrvuti näha, väike = üks jääb teise taha
        float KaksVaade(Vector3 a, Vector3 b, float kaugus, float silm, float korgus, out Vector3 cp, out Vector3 mid)
        {
            mid = (a + b) * .5f + Vector3.up * silm * .9f; var d = U.Flat(b - a); if (d.sqrMagnitude < .01f) d = K.transform.forward; d.Normalize(); cp = mid + Vector3.up * 3; float best = -1e9f; var A = a + Vector3.up * silm; var B = b + Vector3.up * silm;
            for (int an = 0; an < 360; an += 15) for (int ri = 0; ri < 4; ri++) for (int hi = 0; hi < 2; hi++)
                    {
                        float R0 = kaugus * (1.1f - ri * .2f); var dir = Quaternion.Euler(0, an, 0) * d; var c = mid + dir * R0 + Vector3.up * (korgus + hi * 1.3f); float side = Mathf.Abs(Vector3.Dot(Vector3.Cross(Vector3.up, d), dir)), ette = Vector3.Dot(dir, d), sc = side * 2.4f - ri * .55f - hi * .5f + (ette < 0 ? .25f : 0); if (sc <= best) continue;
                        if (Kolmas(a, b, mid, c)) continue; if (S.VabaJoon(mid, c) < (c - mid).magnitude - .01f || S.VabaJoon(A, c, .15f) < (c - A).magnitude - .01f || S.VabaJoon(B, c, .15f) < (c - B).magnitude - .01f) continue; best = sc; cp = c;
                    }
            return best;
        }
        /// kolmas tegelane (mitte paari liige) kaamera ees
        bool Kolmas(Vector3 a, Vector3 b, Vector3 mid, Vector3 c)
        {
            foreach (var h in hahmud.Values) { if (!h.gameObject.activeInHierarchy) continue; var q = h.Pos; if (U.Flat(q - a).magnitude < .8f || U.Flat(q - b).magnitude < .8f) { if (U.Flat(q - c).magnitude < 1.8f) return true; continue; } var d = U.Flat(c - mid); float t = Mathf.Clamp01(Vector3.Dot(U.Flat(q - mid), d) / Mathf.Max(.01f, d.sqrMagnitude)); if (t > .15f && U.Flat(mid + d * t - q).magnitude < 1.2f || U.Flat(q - c).magnitude < 2) return true; } return false;
        }
        // ---------- nupud jutu ajal peidus, jutt all vabas kohas ----------
        static readonly string[] JUHT = { "juhtkang", "nupp_HÜPPA", "nupp_KÕNNI", "nupp_JOOKSE", "nupp_LIIGUTUSED", "nupp_VAADE", "nupp_MENÜÜ" }; int juhtOlek = -1;
        void Nupud()
        {
            int o = CamRig.I != null && CamRig.I.Film ? 1 : 2; if (o == juhtOlek && Time.frameCount % 30 != 0) return; juhtOlek = o; hud.SubKoht(o);
            foreach (Transform t in hud.Play) { bool j = false; foreach (var n in JUHT) if (t.name.StartsWith(n)) j = true; if (!j) continue; var g = t.GetComponent<CanvasGroup>(); if (g == null) g = t.gameObject.AddComponent<CanvasGroup>(); bool naha = o == 2; g.alpha = naha ? 1 : 0; g.blocksRaycasts = naha; }
        }
        void Tagasi() { if (CamRig.I != null) CamRig.I.Follow(K.transform); }
        IEnumerator Kohtu(string id, string pilt = null) { var h = hahmud[id]; var v = U.Flat(K.transform.position - h.Pos); if (v.magnitude < 2.1f) { v = v.sqrMagnitude > .01f ? v.normalized : h.gameObject.transform.forward; for (int i = 0; i < 12; i++) { var t = h.Pos + Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 28, 0) * v * 2.4f; if (S.Walk(t)) { K.Teleport(On(t), K.Yaw); break; } } } 
            {   // Klotsu astub kõrvale, kui praegu jääks üks teise taha (sein või puu piirab kaamerat)
                Vector3 c_, m_; float bs = KaksVaade(K.transform.position, h.Pos, 6, 1.5f, .9f, out c_, out m_); if (bs < 1.4f) { var v0 = U.Flat(K.transform.position - h.Pos).normalized; if (v0.sqrMagnitude < .5f) v0 = Vector3.back; var bp = K.transform.position; for (int i = 1; i < 12; i++) { var t = On(h.Pos + Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 30, 0) * v0 * 2.5f); if (!S.Walk(t) || Mathf.Abs(t.y - h.Pos.y) > .6f || Vector3.Dot(U.Flat(t - h.Pos).normalized, h.gameObject.transform.forward) < -.3f) continue; float q = KaksVaade(t, h.Pos, 6, 1.5f, .9f, out c_, out m_) - i * .03f; if (q > bs + .3f) { bs = q; bp = t; } } K.Teleport(bp, K.Yaw); }
                if (bs < 1.4f)
                {   // ikka kitsas (sein ja puu): mõlemad astuvad paar sammu lagedamale
                    var hp = h.Pos; var ap = hp; var kp = K.transform.position; int nr = 0; for (float r = 1.6f; r < 5 && bs < 1.9f; r += 1.6f) for (int i = 0; i < 8 && bs < 1.9f; i++) { var a = On(hp + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * r); if (!S.Walk(a) || Mathf.Abs(a.y - hp.y) > .6f) continue; for (int j = 0; j < 4; j++) { var t = On(a + Quaternion.Euler(0, j * 90 + 45, 0) * Vector3.forward * 2.5f); if (!S.Walk(t) || Mathf.Abs(t.y - a.y) > .6f) continue; float q = KaksVaade(t, a, 6, 1.5f, .9f, out c_, out m_); if (q > bs + .3f) { bs = q; ap = a; kp = t; } if (++nr % 4 == 0) yield return null; } }
                    if (ap != hp) { h.Teleport(ap, U.Yaw(U.Flat(kp - ap))); K.Teleport(kp, U.Yaw(U.Flat(ap - kp))); }
                }
            }
            h.Face(K.transform.position); K.Face(h.Pos); Kaks(K.transform.position, h.Pos); yield return new WaitForSeconds(.4f); if (pilt != null) { ShotReq = pilt; yield return new WaitForSeconds(Auto ? .3f : 0); } }
        /// O-314 (Ott 11.12: õppimine Kuressaarde esmaspäevaks): igal päeval enne esimest palvet päeva tund (Klotsi.Oppe.OppeAken – sama tund mis Lohesaares:
        /// uus asi, harjutan, kordan; hääl ja seletused tunni sees). Tasu: täht + 2 puitu + 1 kivi ehitamiseks. Robotis ainult -kluba tund (lühike tund).
        bool TundVaja() { return !Env.Hide("tund314") && (!Auto || Env.On("tund")) && PS("tund_paev") != System.DateTime.Today.ToString("yyyy-MM-dd"); }
        bool tundKaib;
        IEnumerator KuresTund()
        {
            if (tundKaib) yield break; tundKaib = true; bool done = false; var cam = CamRig.I; hud.Hint("ÕPIME KOOS"); Sfx.I.Play("chime", .6f);
            OppeAken.KohtAlal = null; OppeAken.LavaMaailmas = null; OppeAken.MaailmPaus = null; Mark("tund_algus");
            OppeAken.Ava(() => done = true, Auto, Auto);
            float t = 0; while (!done && t < 900) { t += Time.unscaledDeltaTime; yield return null; }
            if (cam != null) cam.Follow(K.transform); hud.Hint(""); tundKaib = false;
            if (!done) { Mark("tund_aeg_otsas"); yield break; }
            PSet("tund_paev", System.DateTime.Today.ToString("yyyy-MM-dd")); P("tunde", G("tunde") + 1); P("tahti", G("tahti") + 1); P("puit", G("puit") + 2); P("kivi", G("kivi") + 1);
            Sfx.I.Play("chime", .9f); Kaardid(); Mark("tund_lopp");
        }
        void Mark(string k) { Samm = k; Times[k] = Time.time - T0; Debug.Log("[K] kureslugu " + k + " " + Times[k].ToString("0.0", CultureInfo.InvariantCulture) + " s, fookus " + Fookus.Span.ToString("0.0", CultureInfo.InvariantCulture)); }
        string Kiida() { return kiitus[Random.Range(0, 2)]; }

        // ---------- kulg ----------
        IEnumerator Kulg()
        {
            yield return null; LaeLeiud(); VarjuSeis(); if (G("muna") == 1) Kanna(true); if (G("muna") >= 2) { muna.SetActive(G("muna") == 2); muna.transform.position = pesaP + Vector3.up * .12f; } if (G("muna") >= 3) LoheKaasa(false);
            if (G("samm") < 1) { yield return K1(); P("samm", 1); Mark("k1"); }
            if (G("samm") < 2) { yield return K2(); P("samm", 2); Mark("k2"); }
            if (LeidRobot) { yield return LeidRobotKaik(); Done = true; yield break; } // O-299
            if (PuhadRobot) { yield return PuhadRobotKaik(); Done = true; yield break; } // O-308
            if (MeriRobot) { yield return MeriRobotKaik(); Done = true; yield break; } // O-309
            if (RahvasRobot) { yield return RahvasRobotKaik(); Done = true; yield break; } // O-310
            if (HooaegRobot) { yield return HooaegRobotKaik(); Done = true; yield break; } // O-307
            if (AegRobot) { yield return AegRobotKaik(); Done = true; yield break; } // O-306
            if (SoitRobot) { yield return SoitRobotKaik(); Done = true; yield break; } // O-305
            if (IluRobot) { yield return IluRobotKaik(); Done = true; yield break; } // O-304
            if (SeiklRobot) { yield return SeiklRobotKaik(); Done = true; yield break; } // O-300
            if (OskusRobot) { yield return OskusRobotKaik(); Done = true; yield break; } // O-301
            if (JatkuRobot) { yield return JatkuRobotKaik(); Done = true; yield break; } // O-302
            if (RetkRobot) { while (RetkValmis()) yield return Retk(G("retked") - 1); Done = true; yield break; } // O-297
            if (Salad) { yield return Saladus2(); Mark("saladus2"); yield return Saladus3(); Mark("saladus3"); yield return Saladus4(); Mark("saladus4"); yield return Saladus5(); Mark("saladus5"); Done = true; yield break; }
            while (true)
            {
                if (G("muna") == 1) { yield return KoduHoov(); Mark("kodu"); }
                if (G("muna") == 2) { yield return Koorumine(); Mark("koorumine"); }
                if (G("muna") == 3) { yield return BeritiStseen(); P("muna", 4); Mark("beriti"); }
                if (UusPaev()) yield return Hommik(); // O-298
                if (PuhaTana()) yield return PuhaPeatykk(); /* O-308 */ else if (SeiklusTana()) yield return SeiklusPeatykk(); // O-300
                if (TundVaja()) yield return KuresTund(); // O-314: õpin → teenin → ehitan
                yield return TahvliJuures(); if (Hulk("tehtud").Count >= 3 && G("ohtu") == 0) { yield return Ohtu(); P("ohtu", 1); Mark("ohtu"); if (Auto && !Kaua && !PaevRobot) Done = true; } if (Kaua && Hulk("tehtud").Count >= palved.Count(x => !OnJatku(x)) && G("saladus") > 0) { Done = true; yield break; }
                if (G("tahti") >= 2) yield return Avastus("kivilovid"); if (G("tahti") >= 6 && G("saladus") == 0 && G("ohtu") > 0) { yield return Saladus1(); Mark("saladus1"); yield return Mine(tahvelP, 3f, "TULE TAHVLI JUURDE", "Vajuta palvele. Siis kuuled, mida vaja on."); }
                if (!Kaua && G("saladus") == 1 && G("tahti") >= G("sal_t", 6) + 6 && !Vabas && !Linnas) { yield return Saladus2(); Mark("saladus2"); yield return Mine(tahvelP, 3f, "TULE TAHVLI JUURDE", "Vajuta palvele. Siis kuuled, mida vaja on."); }
                if (!Kaua && !Vabas && !Linnas && G("saladus") >= 2 && G("saladus") < 5 && G("tahti") >= G("sal_t", 6) + 6) { int sp = G("saladus"); if (sp == 2) yield return Saladus3(); else if (sp == 3) yield return Saladus4(); else yield return Saladus5(); Mark("saladus" + (sp + 1)); yield return Mine(tahvelP, 3f, "TULE TAHVLI JUURDE", "Vajuta palvele. Siis kuuled, mida vaja on."); } // O-296
                if (!Kaua && !Vabas && !Linnas && RetkValmis()) { yield return Retk(G("retked") - 1); yield return Mine(tahvelP, 3f, "TULE TAHVLI JUURDE", "Vajuta palvele. Siis kuuled, mida vaja on."); } // O-297
                if (AareValmis()) { yield return Aare(); yield return Mine(tahvelP, 3f, "TULE TAHVLI JUURDE", "Vajuta palvele. Siis kuuled, mida vaja on."); } // O-299
                if (Pakkumine().Count == 0) { hud.Hint(""); while (Pakkumine().Count == 0) yield return null; }
                if (G("ohtu") > 0 && (Vabas || !Auto && G("tahti") >= G("vaba", 3))) { yield return VabaAeg(); if (Vabas) { Done = true; yield break; } yield return Mine(tahvelP, 3f, "TULE TAHVLI JUURDE", "Vajuta palvele. Siis kuuled, mida vaja on."); } if (Linnas && Hulk("ehitised").Count >= ehitised.Count) { Done = true; yield break; } Palve p = null; yield return Vali(x => p = x); if (p == null) { var je = JargmineEhitis(); yield return Ehita(je); if (Linnas) P("puit", Mathf.Max(G("puit"), 40)); Mark("ehitus_" + je.Id); continue; } yield return Aita(p); Mark(p.Id); yield return AvastusPalvest(p.Id); yield return PaevPalveTehtud(p.Id); if (Done && PaevRobot) yield break; // O-298
            }
        }
        /// tahvlil on alati kuni 3 tegemata palvet
        List<Palve> Pakkumine()
        {   // O-298: tänase uudise palve on esimene, kuni see on tehtud
            var l = PakkumineAlus(); var jt = JatkuTana(); for (int i = jt.Count - 1; i >= 0; i--) l.Insert(0, jt[i]); // O-302: jätkulood enne
            var u = TanaUudis(); var p = u == null ? null : palved.Find(x => x.Id == u.Palve); if (p != null) { l.Remove(p); l.Insert(0, p); } while (l.Count > 3) l.RemoveAt(l.Count - 1); return l;
        }
        List<Palve> PakkumineAlus()
        {   // enne tegemata, siis kõige ammu tehtud (uuesti, pikemalt); esimesel päeval ainult esimesed kolm
            var t = Hulk("tehtud"); var l = palved.Where(p => !OnJatku(p) && !t.Contains(p.Id)).Take(3).ToList(); if (t.Count < 3 || l.Count >= 3) return l;
            foreach (var id in Hulk("jarg")) { if (l.Count >= 3) break; var p = palved.Find(x => x.Id == id); if (p != null && !OnJatku(p) && !l.Contains(p)) l.Add(p); } return l;
        }
        IEnumerator K1()
        {
            var cam = CamRig.I; var kp = K.transform.position; var ud = U.Flat(kp - UKS_C).normalized; Vector3 c0 = kp + new Vector3(0, 12, 0), c1 = c0; float bs = -1e9f; for (int an = 0; an < 360; an += 15) for (int ri = 0; ri < 3; ri++) { var dr = Quaternion.Euler(0, an, 0) * ud; float R0 = 17 - ri * 4; var c = kp + dr * R0 + Vector3.up * (R0 * .32f); float sc = Vector3.Dot(dr, ud) * 3 - ri; if (sc > bs && S.VabaJoon(kp + Vector3.up * 1.6f, c) > (c - kp).magnitude - 2.2f) { bs = sc; c0 = c; c1 = kp + dr * 6.5f + Vector3.up * 2.4f; } } float t0 = Time.time; float dur = Auto ? 2 : 5.5f; cam.Shot(q => Vector3.Lerp(c0, c1, U.Smooth((Time.time - t0) / dur)), q => kp + Vector3.up * 1.6f, 52);
            yield return Talk(R("K1", 0)); ShotReq = "k1_plats"; if (Auto) yield return new WaitForSeconds(.3f); yield return new WaitForSeconds(Auto ? 0 : 1.6f); Tagasi();
            yield return Talk(R("K1", 1)); var a = K.transform.position; float w = 0; while (!Auto && (K.transform.position - a).magnitude < 2.5f && w < 20) { w += Time.deltaTime; yield return null; }
            var tu = hahmud["tuuli"]; var koht = tu.Pos; var kk = K.transform.position; var to = S.Vaba(new Vector2(kk.x, kk.z) + new Vector2(K.transform.forward.x, K.transform.forward.z) * 2.6f, .5f, true); var fr = S.Vaba(new Vector2(to.x - 9, to.z + 9), .5f, true); tu.Teleport(fr, U.Yaw(to - fr)); tu.gameObject.SetActive(true); naita = "tuuli"; tu.GoTo(to, 4.5f); w = 0; while (tu.Busy && w < 6) { w += Time.deltaTime; yield return null; }
            yield return Kohtu("tuuli", "k1_tuuli"); tu.Anim("Wave"); yield return Talk(R("K1", 2, 3)); Sfx.I.Play("chime", .7f); yield return Kiri1(); Tagasi();
            yield return Talk(R("K1", 5)); naita = null; tu.Teleport(postP, 0); yield return Mine(uksP, 3.2f, "LEIA RAEKOJA UKS", "Järgi helendavaid jälgi.");
        }
        string naita; // see tegelane on nähtav ka kaugelt (stseenis)
        IEnumerator K2()
        {
            var le = hahmud["leopold"]; if ((K.transform.position - uksP).magnitude > 12) yield return Mine(uksP, 3.2f, "LEIA RAEKOJA UKS", "Järgi helendavaid jälgi.");
            yield return Kohtu("leopold", "k2_leopold"); yield return Talk(R("K2", 0, 1)); yield return Kuldne("JAH!"); Sfx.I.Play("chime", .8f); le.Anim("Happy");
            var tb = tahvelGo.transform.position; CamRig.I.Shot(q => tb + UKS_N * 4.4f + Vector3.up * 2.1f - UKS_E * .6f, q => tb + Vector3.up * 1.55f, 48); yield return new WaitForSeconds(.4f); ShotReq = "k2_tahvel"; if (Auto) yield return new WaitForSeconds(.3f);
            yield return Talk(R("K2", 2, 3, 5)); Tagasi();
        }
        /// tahvli juurde: kui eelmine palve on tehtud, saab tähe ja tasu
        IEnumerator TahvliJuures()
        {
            if ((K.transform.position - tahvelP).magnitude > 4.5f || Hulk("taht").Count > 0) yield return Mine(tahvelP, 3f, "TULE TAHVLI JUURDE", Hulk("taht").Count > 0 ? R("K2", 5)[0] : "Vajuta palvele. Siis kuuled, mida vaja on.");
            var l = Hulk("taht"); if (l.Count == 0) yield break; var tb = tahvelGo.transform.position; CamRig.I.Shot(q => tb + UKS_N * 4.4f + Vector3.up * 2.1f - UKS_E * .6f, q => tb + Vector3.up * 1.55f, 48);
            foreach (var id in l) { var p = palved.First(x => x.Id == id); yield return Taht(p); } HulgaPane("taht", new List<string>()); Kaardid(); Tagasi();
        }
        IEnumerator Aita(Palve p)
        {
            kokku = oige = pausid = 0; float t = Time.time; palveKaib = true; int n = Fookus.Pikkus(p.Min, p.Max); Debug.Log("[K] kureslugu palve " + p.Id + " pikkus " + n + " " + p.Yhik);
            if (p.Id == "tuuli_kiri") yield return TuuliKiri(p, n); else if (p.Id == "muhv_saiad") yield return MuhvSaiad(p, n); else if (p.Id == "leeni_raamat") yield return LeeniRaamat(p, n); else if (OnJatku(p)) yield return Jatku(p, n); else yield return Palve2(p, n);
            palveKaib = false; bool hea = Fookus.Lopp(p.Id, n, kokku, oige, pausid, Time.time - t, p.Min, p.Max); Log.Add("palve " + p.Id + " n " + n + " " + oige + "/" + kokku + (hea ? " hea" : " raske") + " span " + Fookus.Span.ToString("0.0", CultureInfo.InvariantCulture));
            HulgaLisa("tehtud", p.Id); HulgaLisa("taht", p.Id); var jr = Hulk("jarg"); jr.Remove(p.Id); jr.Add(p.Id); HulgaPane("jarg", jr); P("tahti", G("tahti") + 1); P("mundid", G("mundid") + p.Mundid); foreach (var kv in p.Klotsid) P(kv.Key, G(kv.Key) + kv.Value);
        }
        int kokku, oige; bool palveKaib;
        void Vastus(bool esimene) { kokku++; if (esimene) oige++; }

        // ---------- palve 1: Tuuli kirjad ----------
        IEnumerator TuuliKiri(Palve p, int n)
        {
            yield return Mine(hahmud["tuuli"].Pos, 3.4f, "MINE POSTKONTORISSE TUULI JUURDE", p.Kuula); yield return Kohtu("tuuli", "p1_tuuli"); yield return Talk(R("K3", 0)); Tagasi();
            var kl = OJson.L(p.A, "kirjad"); var kes = kl.Select(x => OJson.S(x, "nimi")).ToList(); var ids = new List<string> { "MUHV", "LEENI", "LEOPOLD" };
            for (int i = 0; i < n; i++)
            {
                string nimi = kes[i % kes.Count], id = nimi.ToLowerInvariant(); yield return Umbrik(nimi, kes, i == 0); yield return Talk(R("K3", 3));
                yield return Mine(id == "leopold" ? uksP : hahmud[id].Pos, 3.4f, "KIRI: " + nimi, "Leia maja, millel on sama nimi."); yield return Kohtu(id, "p1_kiri_" + id); yield return Kuldne("ANNA KIRI"); Sfx.I.Play("chime", .7f); hahmud[id].Anim("Happy"); yield return Talk(R("K3", 4 + ids.IndexOf(nimi))); Tagasi();
            }
            var tu = hahmud["tuuli"]; var k = K.transform.position; var to = S.Vaba(new Vector2(k.x, k.z) + new Vector2(K.transform.right.x, K.transform.right.z) * 2.4f, .5f, true); var old = tu.Pos; tu.Teleport(to, U.Yaw(k - to)); naita = "tuuli"; yield return Kohtu("tuuli"); tu.Anim("Happy"); yield return Talk(R("K3", 7)); naita = null; tu.Teleport(postP, 0); Tagasi();
        }
        // ---------- palve 2: Muhvi saiad ----------
        IEnumerator MuhvSaiad(Palve p, int n)
        {
            yield return Mine(hahmud["muhv"].Pos, 3.4f, "MINE PAGAR MUHVI JUURDE", p.Kuula); yield return Kohtu("muhv", "p2_muhv"); yield return Talk(R("K4", 0, 1, 2)); Tagasi();
            yield return Mine(turgP + turgN * 1.9f, 2.6f, "MINE KILPKONNA TURULE", R("K4", 2)[0]); yield return Kohtu("kilpkonn", "p2_turg"); yield return Talk(R("K4", 3, 4)); Tagasi(); yield return MundidJaMunad(n, OJson.I(p.A, "valikud", 3));
            yield return Mine(hahmud["muhv"].Pos, 3.4f, "VII MUNAD MUHVILE", "@muhv:Mul on vaja mune!"); yield return Kohtu("muhv"); hahmud["muhv"].Anim("Happy"); yield return Talk(R("K4", 10)); yield return Tainas(); yield return Talk(R("K4", 13)); P("sai", G("sai") + 1); Tagasi();
        }
        // ---------- palve 3: Leeni raamat ja lohemuna ----------
        IEnumerator LeeniRaamat(Palve p, int n)
        {
            var le = hahmud["leeni"]; yield return Mine(le.Pos, 3.4f, "MINE LEENI JUURDE", p.Kuula); yield return Kohtu("leeni", "p3_leeni"); yield return Talk(R("K5", 0, 1, 2)); Tagasi(); yield return Talk(R("K5", 3));
            var c = S.Vaba(new Vector2(tammP.x + 5, tammP.z + 5), 1.2f, true); var asjad = AsjadPargis(n, OJson.Ls(p.A, "segajad")); yield return Mine(c, 4f, "LÄHME PARKI VANA TAMME JUURDE", "Lähme parki. Järgi jälgi!");
            yield return Talk(R("K5", 4)); ShotReq = "p3_park"; yield return OtsiRaamat(asjad);
            var k = K.transform.position; var to = S.Vaba(new Vector2(k.x, k.z) + new Vector2(K.transform.right.x, K.transform.right.z) * 3, .5f, true); le.Teleport(to, U.Yaw(k - to)); naita = "leeni"; yield return Kohtu("leeni", "p3_leitud"); le.Anim("Happy"); yield return Talk(R("K5", 6)); Tagasi();
            if (G("muna") > 0) yield break; // korduspalve: muna on juba leitud
            // lohemuna tamme juurte vahel
            var mp = S.Vaba(new Vector2(tammP.x, tammP.z), .4f, true); muna.transform.position = mp; muna.SetActive(true); var valgus = new GameObject("muna_valgus").AddComponent<Light>(); valgus.transform.SetParent(muna.transform, false); valgus.transform.localPosition = Vector3.up * 1.2f; valgus.range = 7; valgus.intensity = 3; valgus.color = new Color(1, .85f, .5f);
            yield return Talk(R("K5", 7)); yield return Mine(mp, 2.6f, "VAATA PUU ALLA", R("K5", 7)[0]); var lp = S.Vaba(new Vector2(mp.x + 1.8f, mp.z + 1.2f), .4f, true); le.Teleport(lp, U.Yaw(mp - lp)); Kaks(K.transform.position, mp); yield return new WaitForSeconds(.4f); ShotReq = "p3_muna"; yield return Talk(R("K5", 8, 9, 10));
            yield return Kuldne("PANE KÄSI MUNALE"); Sfx.I.Play("chime", .8f); yield return Koigu(muna.transform, 1.2f); yield return Talk(R("K5", 11, 12, 13)); Destroy(valgus.gameObject); P("muna", 1); Kanna(true); naita = null; Tagasi(); yield return Talk(R("K5", 14));
        }
        void Kanna(bool on) { kannab = on; muna.SetActive(on || muna.activeSelf); muna.transform.localScale = Vector3.one * (on ? .62f : 1); muna.transform.rotation = Quaternion.identity; }
        // ---------- kodu hoov, koorumine, Beriti, õhtu ----------
        IEnumerator KoduHoov()
        {
            if (!kannab) Kanna(true); yield return Mine(koduP, 4f, "VII MUNA KOJU", "Muna! Lohemuna! Viime selle koju."); CamRig.I.Shot(q => new Vector3(252, 7, -252), q => new Vector3(271, 3, -238), 55); yield return new WaitForSeconds(.5f); ShotReq = "k6_kodu"; yield return Talk(R("K6", 0)); yield return new WaitForSeconds(Auto ? .2f : 1.2f); Tagasi();
            yield return Talk(R("K6", 1)); yield return Mine(pesaP, 2.2f, "MINE PESA JUURDE", R("K6", 1)[0]); yield return Kuldne("PANE MUNA PESSA"); Kanna(false); muna.SetActive(true); muna.transform.position = pesaP + Vector3.up * .12f; P("muna", 2); MunaKaamera(); yield return new WaitForSeconds(.4f); ShotReq = "k6_pesa"; Sfx.I.Play("plumps", .8f); yield return Koigu(muna.transform, 1.2f); yield return Talk(R("K6", 2, 3)); Tagasi();
        }
        void MunaKaamera() { var kp = K.transform.position; var d = U.Flat(kp - pesaP); if (d.magnitude < 1.5f) { d = d.sqrMagnitude > .01f ? d.normalized : Vector3.back; var t = pesaP + d * 1.7f; if (S.Walk(t)) K.Teleport(On(t), U.Yaw(-d)); } K.Face(pesaP); Kaks(K.transform.position, pesaP, 4.6f, .9f, .9f, 46); }
        IEnumerator Koorumine()
        {
            if ((K.transform.position - pesaP).magnitude > 6) yield return Mine(pesaP, 2.4f, "MINE KOJU, MUNA OOTAB", "Muna tahab lugu kuulda. Istume ja loeme raamatu!"); if (!muna.activeSelf) muna.SetActive(true); yield return Raamat(0); MunaKaamera(); yield return new WaitForSeconds(.3f); yield return Talk(R("K7", 0));
            for (int i = 0; i < 3; i++) { yield return Kuldne("PUUDUTA MUNA"); Sfx.I.Play("plumps", .7f + i * .12f); yield return Koigu(muna.transform, .7f); } yield return Talk(R("K7", 1));
            var ep = muna.transform.position; muna.SetActive(false); var l = LoheKaasa(true); l.Teleport(ep, U.Yaw(K.transform.position - ep)); Sfx.I.Play("chime", 1); StartCoroutine(Konfetid(ep + Vector3.up * .6f)); yield return new WaitForSeconds(.3f); ShotReq = "k7_lohe"; l.Anim("Happy"); yield return Talk(R("K7", 2, 3, 4, 5));
            string nimi = null; yield return Tahepank(x => nimi = x); PlayerPrefs.SetString(V("lohenimi"), nimi); StartCoroutine(Konfetid(l.Pos + Vector3.up * .8f)); hud.Hint("LOHE NIMI: " + nimi); ShotReq = "k7_nimi"; yield return Talk(R("K7", 7, 8)); hud.Hint(""); P("muna", 3); Tagasi();
        }
        LoheViil.Hahm LoheKaasa(bool stseenis) { LoheViil.Hahm l; if (!hahmud.TryGetValue("lohe", out l)) l = Tegelane("lohe", S.Vaba(new Vector2(K.transform.position.x + 2, K.transform.position.z), .4f, true), Vector3.back); loheSabas = !stseenis && G("muna") >= 4; return l; }
        bool loheSabas;
        IEnumerator BeritiStseen()
        {
            var l = LoheKaasa(true); var kp = K.transform.position; var bp = S.Vaba(new Vector2(kp.x + 5, kp.z + 1), .5f, true); if (Ber == null) { Ber = Beriti.Make(transform, bp); Ber.Ground = p => H(p); Ber.Walkable = S.Walk; } Ber.Follow = null; Ber.Teleport(bp); Ber.Face(kp); Ber.Giggle(); if ((l.Pos - kp).magnitude > 8) l.Teleport(S.Vaba(new Vector2(kp.x + 2, kp.z), .4f, true), 0);
            Kaks(l.Pos, bp, 5, 1f, .7f, 48); Ber.Face(CamRig.I.Cam.transform.position); l.Face(bp); K.Face(bp); yield return new WaitForSeconds(.4f); yield return Talk(R("K8", 0, 1)); if (!Ber.Pahur(true)) StartCoroutine(Venita(Ber.transform, 1.9f, .7f)); yield return new WaitForSeconds(.8f); ShotReq = "k8_pahane"; yield return Talk(R("K8", 2, 3, 4, 5));
            var ring = HingaRing(); for (int b = 0; b < 3; b++) { yield return Talk(R("K8", 6)); yield return Ring(ring, .5f, 1.4f, Auto ? .3f : 2.2f); yield return Talk(R("K8", 7)); yield return Ring(ring, 1.4f, .5f, Auto ? .3f : 2.6f); } Destroy(ring.gameObject);
            if (!Ber.Pahur(false)) yield return Venita(Ber.transform, 1, .7f); Ber.Giggle(); ShotReq = "k8_rahu"; yield return Talk(R("K8", 8, 9, 10, 11)); Ber.Follow = K.transform; Ber.Dist = 2.2f; loheSabas = true; Tagasi();
        }
        IEnumerator Ohtu()
        {
            var le = hahmud["leopold"]; naita = "leopold"; yield return Kohtu("leopold", "k9_leopold"); yield return Talk(R("K9", 0, 1)); Env.I.HourTarget = 17.3f; Env.I.HourSpeed = Auto ? 4 : 2f; ohtuS = 1; yield return new WaitForSeconds(Auto ? 1.6f : 3); S.Laternad(true); var tl = tahvelGo.transform.position; S.LisaLatern(tl + UKS_N * .9f + Vector3.up * 2.75f); S.LisaLatern(UKS_C + UKS_N * .8f + Vector3.up * (On(UKS_C).y + 3.3f - UKS_C.y)); Sfx.I.Play("chime", .5f); yield return new WaitForSeconds(Auto ? .8f : 1.2f); ShotReq = "k9_ohtu"; yield return new WaitForSeconds(Auto ? .4f : 1.2f); { var ks = K.transform.position + Vector3.up * 2.2f; var la = S.LahimLatern(ks); var dl = U.Flat(la - ks).normalized; var cl = ks + dl * 1.3f; var lk = Vector3.Lerp(ks, la, .8f); CamRig.I.Shot(q => cl, q => lk, 58); } yield return new WaitForSeconds(.3f); ShotReq = "k9_laternad"; yield return Talk(R("K9", 2));
            var tp = S.TorniTuli; var tuli = new GameObject("tornituli"); tuli.transform.SetParent(transform, false); tuli.transform.position = tp; var mb = new MeshB(); mb.Sphere(Vector3.zero, new Vector3(.75f, 1f, .75f), 10, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); mb.Go("leek", tuli.transform, Mats.Emit(Texture2D.whiteTexture, new Color(.9f, .3f, .03f), new Color(1.25f, .3f, .01f))); tornituli = tuli;
            hud.FadeTo = 1; yield return new WaitForSeconds(.7f); ohtuYaw = 225; var cp = tp + new Vector3(46, -14, 30); CamRig.I.Shot(q => cp, q => tp - Vector3.up * 4, 42); S.Laternad(false); S.Laternad(true); yield return Laeb(); hud.FadeTo = 0; yield return new WaitForSeconds(Auto ? 1.2f : 1.5f); ShotReq = "k9_torn"; yield return Talk(R("K9", 3, 4, 5));
            hud.FadeTo = 1; yield return new WaitForSeconds(.7f); Destroy(tuli); tornituli = null; Env.I.Preset("päev", true); Env.I.HourSpeed = 0; ohtuS = ohtuK = 0; ohtuYaw = 60; S.Laternad(false); Tagasi(); naita = null; yield return Laeb(); hud.FadeTo = 0; yield return Avastus("tahed_taevas");
        }
        GameObject tornituli; float ohtuK, ohtuS, ohtuYaw = 60;
        IEnumerator Laeb() { float t = 0; yield return new WaitForSeconds(.4f); while (t < 6 && S.Queue > 0) { t += Time.deltaTime; yield return null; } }
        /// sinine tund: hämar, aga kõik on näha (Env õhtu üksi tegi linna punakaspruuniks ja liiga pimedaks)
        void Hamar()
        {
            ohtuK = Mathf.MoveTowards(ohtuK, ohtuS, Time.deltaTime * .45f); if (ohtuK <= 0) return; float k = U.Smooth(ohtuK); var sun = Env.I.Sun; sun.color = Color.Lerp(sun.color, new Color(.62f, .66f, 1f), k); sun.intensity = Mathf.Lerp(sun.intensity, .8f, k); sun.shadowStrength = Mathf.Lerp(sun.shadowStrength, .45f, k); sun.transform.rotation = Quaternion.Slerp(sun.transform.rotation, Quaternion.Euler(38, ohtuYaw, 0), k);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(.52f, .58f, .86f), k); RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(.52f, .5f, .64f), k); RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, new Color(.36f, .33f, .4f), k); RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(.34f, .36f, .56f), k);
            var sk = RenderSettings.skybox; if (sk != null && sk.HasProperty("_Exposure")) { sk.SetFloat("_Exposure", Mathf.Lerp(sk.GetFloat("_Exposure"), .55f, k)); sk.SetColor("_GroundColor", Color.Lerp(sk.GetColor("_GroundColor"), new Color(.34f, .36f, .56f), k)); } S.LaternaKoht();
        }

        // ---------- iga kaader ----------
        void LateUpdate()
        {
            if (K == null) return; Nupud(); Hamar(); AegKaader(); /* O-306 */ KeldriKaader(); RetkKaader(); Palved2Kaader(); var kp = K.transform.position; SoiduKaader(kp); S.LiiklusMangija = kp; LeidKaader(kp); IluKaader(kp); HooaegKaader(); PuhadKaader(); MeriKaader(kp); RahvasKaader(kp); KamKaader(); /* O-311 */ SoitKaader(); if (tiivikuHoog > 0) foreach (var e in ehitised) if (e.Tiivik != null && (e.P - kp).sqrMagnitude < 160000) e.Tiivik.localRotation = Quaternion.Euler(0, 0, -Time.time * tiivikuHoog); float dt = Time.deltaTime; if (kannab) muna.transform.position = kp + Vector3.up * (K.Height + .2f); if (tornituli != null) tornituli.transform.localScale = Vector3.one * (.75f + .35f * Mathf.PerlinNoise(Time.time * 7, 0));
            var cp = CamRig.I != null ? CamRig.I.Cam.transform.position : kp; foreach (var h in hahmud.Values) { bool v = h.Id == naita || h.Id == "lohe" || (h.Id != "ruudi" || G("saladus") > 0) && U.Flat(h.Pos - cp).sqrMagnitude < 46 * 46; if (h.gameObject.activeSelf != v) h.gameObject.SetActive(v); }
            if (loheSabas) { var l = hahmud["lohe"]; var d = U.Flat(l.Pos - kp); float L = d.magnitude; if (L > 26) { l.Teleport(On(kp - K.transform.forward * 2.5f), K.Yaw); } else if (L > 3.4f && !l.Busy) { var to = On(kp + d / L * 2.2f); if (S.Walk(to)) l.GoTo(to, Mathf.Clamp(L * 1.3f, 3, 8)); } }
            // keskendumine: pikk tegevusetus palve ajal
            bool teeb = K.Moving || Input.touchCount > 0 || Input.GetMouseButton(0) || raagib || heliKaib || Auto; tyhiT = teeb ? 0 : tyhiT + Time.unscaledDeltaTime; if (tyhiT <= 0) pausLoetud = false; if (palveKaib && tyhiT > 25 && !pausLoetud) { pausLoetud = true; pausid++; }
            if (!onSiht) return; sihik.transform.localScale = new Vector3(1 + Mathf.Sin(Time.time * 3) * .15f, 1, 1 + Mathf.Sin(Time.time * 3) * .15f);
            if (!raagib && tyhiT > 10) { korduT += dt; if (korduT > 14) { korduT = 0; if (vihje != null) Sfx.I.Say(vihje); } } // laps seisab 10 s: kordame juhist, jäljed eredamaks
            if (Auto) { seisT += dt; if ((kp - seisP).sqrMagnitude > 1) { seisP = kp; seisT = 0; seisN = 0; } else if (seisT > 3 && !otsib && !raagib) { seisT = 0; if (seisN == 0) Debug.Log("[K] kureslugu seisab " + K.Dbg()); tee.Keela(kp + K.transform.forward * 1.1f); tee.Keela(kp + K.transform.forward * 2); if (++seisN >= 4) { Kinni++; Vigu.Add("kinni " + kp.ToString("F0") + " → " + siht.ToString("F0")); K.Teleport(siht, K.Yaw); seisN = 0; } else StartCoroutine(Otsi()); } }
            jalgT -= dt; if (jalgT > 0 || rada == null) return; jalgT = .08f; Jaljed(kp);
        }
        /// jalajälg (O-327, Ott: „jalajäljed on valet pidi“): kand taga (väike), päkk ees (lai) ja neli varvast ees; m = 1 parem, -1 vasak
        static MeshB JalaKuju(float m)
        {
            var mb = new MeshB();
            System.Action<float, float, float, float> ovaal = (x, z, rx, rz) =>
            {
                var c = new Vector3(x * m, .035f, z);
                for (int i = 0; i < 14; i++) { float u = i * Mathf.PI / 7, w = (i + 1) * Mathf.PI / 7; var p = c + new Vector3(Mathf.Sin(u) * rx, 0, Mathf.Cos(u) * rz); var p2 = c + new Vector3(Mathf.Sin(w) * rx, 0, Mathf.Cos(w) * rz); mb.Quad(c, p, p2, p2, Vector3.up, new Rect(.5f, .5f, 0, 0), 0, true); }
            };
            ovaal(.012f, -.22f, .085f, .1f); ovaal(0, .1f, .13f, .17f);                                   // kand, päkk
            ovaal(-.07f, .345f, .05f, .058f); ovaal(.012f, .355f, .036f, .043f); ovaal(.075f, .325f, .032f, .037f); ovaal(.12f, .28f, .027f, .031f);   // suur varvas sissepoole
            return mb;
        }
        void Jaljed(Vector3 kp)
        {
            int bi = 0; float bd = 1e9f, bu = 0; for (int i = 0; i + 1 < rada.Count; i++) { var a = rada[i]; var ab = U.Flat(rada[i + 1] - a); float L2 = ab.sqrMagnitude, u = L2 < 1e-4f ? 0 : Mathf.Clamp01(Vector3.Dot(U.Flat(kp - a), ab) / L2); float d = U.Flat(a + ab * u - kp).sqrMagnitude; if (d < bd) { bd = d; bi = i; bu = u; } }
            if (bd > 11 * 11 && !otsib && !Auto) { StartCoroutine(Otsi()); } 
            // jäljed on teel kindlates kohtades (iga 1,5 m), mitte Klotsu järgi nihkuvad: vasak ja parem vaheldumisi, varbad liikumise suunas
            float kaar = 0; for (int i = 0; i < bi; i++) kaar += U.Flat(rada[i + 1] - rada[i]).magnitude; kaar += U.Flat(rada[bi + 1] - rada[bi]).magnitude * bu;
            int k = Mathf.CeilToInt((kaar + 2.2f) / 1.5f), n = 0, seg = 0; float algus = 0, ere = tyhiT > 10 ? 1.6f : 1.15f;
            while (seg + 1 < rada.Count && n < jaljed.Count)
            {
                var v = U.Flat(rada[seg + 1] - rada[seg]); float L = v.magnitude, s = k * 1.5f; if (s > algus + L || L < 1e-4f) { algus += L; seg++; continue; }
                var dir = v / L; bool parem = k % 2 == 0; var q = Vector3.Lerp(rada[seg], rada[seg + 1], (s - algus) / L) + Vector3.Cross(Vector3.up, dir) * (parem ? .26f : -.26f); q.y = H(q) + .05f;
                var g = jaljed[n]; g.SetActive(true); g.GetComponent<MeshFilter>().sharedMesh = parem ? jalgParem : jalgVasak; g.transform.position = q; g.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, parem ? 7 : -7, 0); g.transform.localScale = Vector3.one * ere * (1 + .18f * Mathf.Sin(Time.time * 5 - k * .6f)) * (n > 17 ? (jaljed.Count - n) / 7f : 1); n++; k++;
            }
            for (; n < jaljed.Count; n++) jaljed[n].SetActive(false);
        }
        void OnDestroy() { Shader.SetGlobalVector("_KHooaeg", Vector4.zero); KuresElanik.Sees = false; if (hud != null) { hud.SubKoht(0); hud.Sub(""); hud.Hint(""); } if (raamatPl != null) Destroy(raamatPl.Root.gameObject); if (soiduNupp != null) Destroy(soiduNupp.Root.gameObject); if (ninaPl != null) Destroy(ninaPl.Root.gameObject); if (oskusPl != null) Destroy(oskusPl.Root.gameObject); if (riba != null) Destroy(riba.gameObject); if (kuld != null) Destroy(kuld.gameObject); if (I == this) { I = null; } }
    }
}
