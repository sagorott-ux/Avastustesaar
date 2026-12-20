// Päeva rütm (O-298): iga uus kalendripäev algab hommikuuudisega – postiljon Tuuli toob KURESSAARE LEHE (Ott 05.12), pealkiri on seotud ühe palvega,
// see palve on tahvlil esimene. Pärast 3 palvet päevas haigutab lohe ja vihjab homsele uudisele (homme see ka tuleb).
// Uudis ei kordu 60 päeva jooksul (kui valikut on). Laused: Resources/Kures/lugu_paev.json, hääled Voice/index_paev (uudise lause loeb Tuuli: "@tuuli:" + lause).
// Robot: -seq kurespaev mängib 3 päeva (kuupäev nihkub) ja kontrollib, et uudise palve oli tahvlil esimene.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        class Uudis { public string Id, Palve, E, Pealkiri, Lause, Vihje; }
        readonly List<Uudis> uudised = new List<Uudis>(); List<string> paevHommik = new List<string>(), paevOhtu = new List<string>(); string paevLopp = "Lähme aitama!";
        public bool PaevRobot; int paevNihe;
        bool PaevOn { get { return !Kaua && !Vabas && !Linnas && !Salad && !RetkRobot; } }

        List<Uudis> Uudised()
        {
            if (uudised.Count > 0) return uudised; var ta = Resources.Load<TextAsset>("Kures/lugu_paev"); if (ta == null) return uudised; var j = OJson.Parse(ta.text);
            paevHommik = OJson.L(j, "hommik").Select(x => x as string).ToList(); paevOhtu = OJson.L(j, "ohtu").Select(x => x as string).ToList(); var lo = OJson.S(j, "lopp"); if (!string.IsNullOrEmpty(lo)) paevLopp = lo;
            foreach (var u in OJson.L(j, "uudised")) { var x = new Uudis { Id = OJson.S(u, "id"), Palve = OJson.S(u, "palve"), E = OJson.S(u, "e"), Pealkiri = OJson.S(u, "pealkiri"), Lause = OJson.S(u, "lause"), Vihje = OJson.S(u, "vihje") }; if (palved.Any(p => p.Id == x.Palve)) uudised.Add(x); }
            return uudised;
        }
        string Tana() { return System.DateTime.Today.AddDays(paevNihe).ToString("yyyy-MM-dd"); }
        static string PS(string k) { return PlayerPrefs.GetString(V(k), ""); }
        static void PSet(string k, string v) { PlayerPrefs.SetString(V(k), v); PlayerPrefs.Save(); }
        bool UusPaev() { return !Done && PaevOn && G("ohtu") > 0 && PS("paev") != Tana() && Uudised().Count > 0; }
        /// tänane uudis (ainult siis, kui see on tänasest päevast)
        Uudis TanaUudis() { if (!PaevOn || PS("paev") != Tana() || G("uudis_tehtud") > 0) return null; var id = PS("uudis"); return Uudised().Find(u => u.Id == id); }

        /// palved, mida uudis võib puudutada: tahvli praegune valik (ei riku palvete järjekorda) või juba tehtud (kordus)
        Uudis ValiUudis(string eelistus, string mitte)
        {
            var alus = PakkumineAlus().Select(p => p.Id).ToList(); var t = Hulk("tehtud"); System.Func<Uudis, bool> sobib = u => alus.Contains(u.Palve) || t.Contains(u.Palve);
            var e = Uudised().Find(u => u.Id == eelistus); if (e != null && sobib(e)) return e;
            var aj = Hulk("uud_aj"); var kand = Uudised().Where(u => sobib(u) && u.Id != mitte && u.Palve != (Uudised().Find(x => x.Id == mitte) ?? new Uudis()).Palve).ToList(); if (kand.Count == 0) kand = Uudised().Where(sobib).ToList(); if (kand.Count == 0) return null;
            // enne need, mida pole üldse olnud, siis kõige ammu olnud; tegemata palve eespool; sama päev = sama valik
            var r = new System.Random(Hash(Tana()));
            return kand.OrderBy(u => aj.IndexOf(u.Id) < 0 ? -1 : aj.IndexOf(u.Id)).ThenBy(u => t.Contains(u.Palve) ? 1 : 0).ThenBy(u => r.Next()).First();
        }

        IEnumerator Hommik()
        {
            P("paevi", G("paevi") + 1); var su = PuhaTana() ? PuhaPt() : SeiklusTana() ? SeiklPt() : null; /* O-308 tähtpäev */ // O-300: suurseikluse päeval on lehes seikluse uudis
            var u = su != null ? null : ValiUudis(PS("homme"), null); PSet("paev", Tana()); P("tana", 0); P("tana_vihje", 0); P("uudis_tehtud", 0); PSet("homme", ""); PSet("uudis", ""); if (u == null && su == null) yield break;
            if (u != null) { PSet("uudis", u.Id); var aj = Hulk("uud_aj"); aj.Remove(u.Id); aj.Add(u.Id); if (aj.Count > 60) aj.RemoveAt(0); HulgaPane("uud_aj", aj); }
            hud.Hint(""); Env.I.Preset("päev", true); LoheViil.Hahm tu; hahmud.TryGetValue("tuuli", out tu); Vector3 tuP = tu != null ? tu.Pos : Vector3.zero; bool tuOli = tu != null && tu.gameObject.activeSelf;
            if (tu != null) { var kk = K.transform.position; var to = S.Vaba(new Vector2(kk.x, kk.z) + new Vector2(K.transform.forward.x, K.transform.forward.z) * 2.6f, .5f, true); var fr = S.Vaba(new Vector2(to.x - 9, to.z + 9), .5f, true); tu.Teleport(fr, U.Yaw(to - fr)); tu.gameObject.SetActive(true); naita = "tuuli"; tu.GoTo(to, 4.5f); float w = 0; while (tu.Busy && w < 6) { w += Time.deltaTime; yield return null; } yield return Kohtu("tuuli", "p_tuuli"); tu.Anim("Wave"); }
            Sfx.I.Play("chime", .6f); bool vaikne = su != null && su.Vaikne; if (!vaikne) yield return Talk(paevHommik.Count > 0 ? paevHommik[0] : "@tuuli:Tere hommikust!"); // hääletus linnas Tuuli ei räägi
            GameObject g; var l = Leht("KURESSAARE LEHT", out g); bool ok = false;
            var tx = OppeUi.Emoji(su != null ? su.E : u.E); if (tx != null) { var im = OppeUi.Raw(l, tx, new Vector2(250, 250)); OppeUi.At(im.rectTransform, MID, new Vector2(0, 110), new Vector2(250, 250)); if (su != null && su.Vari) im.color = new Color(.08f, .07f, .1f, 1); }
            var pe = OppeUi.Txt(l, su != null ? su.Pealkiri : u.Pealkiri, 76, OppeUi.Tint); OppeUi.At(pe.rectTransform, MID, new Vector2(0, -105), new Vector2(1460, 130));
            var nupp = Suur(l, paevLopp.ToUpperInvariant(), new Vector2(0, -290), new Vector2(560, 140), () => ok = true); nupp.Root.gameObject.SetActive(false);
            yield return Pilt("p_hommik"); if (paevHommik.Count > 1 && !vaikne) yield return Talk(paevHommik[1]); yield return Talk(su != null ? su.Lause : "@tuuli:" + u.Lause); nupp.Root.gameObject.SetActive(true); Kuma(nupp, true);
            yield return Oota(() => ok, .5f, () => ok = true); Sulge(g); Kaardid(); if (tu != null) { tu.Teleport(tuP, 0); tu.gameObject.SetActive(tuOli); naita = null; Tagasi(); }
            yield return Kooru(); yield return PeidaPaev(); // O-299
            Debug.Log("[K] paev hommik " + Tana() + (u != null ? " uudis " + u.Id + " palve " + u.Palve : " seiklus " + su.Pealkiri)); Mark("hommik_" + paevNihe);
        }

        /// kutsutakse pärast iga lõpetatud palvet
        IEnumerator PaevPalveTehtud(string id)
        {
            if (!PaevOn || G("ohtu") == 0) yield break; if (PS("paev") == "") PSet("paev", Tana()); // esimene päev (K9 õhtu juba nähtud)
            var u = TanaUudis(); if (u != null && u.Palve == id) P("uudis_tehtud", 1); Debug.Log("[K] paev palve " + Tana() + " " + id + (u != null ? " uudis " + u.Palve + (u.Palve == id ? " OK" : " VALE") : ""));
            if (PaevRobot && paevNihe >= 2 && u != null && u.Palve == id) { Done = true; yield break; } // robot: 3. päeva uudise palve = piisav (aeg 900 s)
            P("tana", G("tana") + 1); if (G("tana") >= (PaevRobot ? 2 : 3) && G("tana_vihje") == 0) // robot: päev = uudis + 1 palve (900 s)
                yield return OhtuVihje();
        }

        IEnumerator OhtuVihje()
        {
            P("tana_vihje", 1); var tu = Uudised().Find(x => x.Id == PS("uudis")); var h = ValiUudis(null, tu != null ? tu.Id : null); if (h != null) PSet("homme", h.Id);
            GameObject g; var l = Leht("HOMME...", out g); bool ok = false; var tx = OppeUi.Emoji("🌙"); if (tx != null) { var im = OppeUi.Raw(l, tx, new Vector2(230, 230)); OppeUi.At(im.rectTransform, MID, new Vector2(0, 90), new Vector2(230, 230)); }
            var nupp = Suur(l, "HEAD ÖÖD!", new Vector2(0, -290), new Vector2(500, 140), () => ok = true); nupp.Root.gameObject.SetActive(false); yield return Pilt("p_ohtu");
            if (paevOhtu.Count > 0) yield return Talk(paevOhtu[0]); if (h != null) yield return Talk(h.Vihje); if (paevOhtu.Count > 1) yield return Talk(paevOhtu[1]);
            nupp.Root.gameObject.SetActive(true); Kuma(nupp, true); yield return Oota(() => ok, .5f, () => ok = true); Sulge(g); P("tana_vihje", 2); /* O-306: HEAD ÖÖD → öö */
            Debug.Log("[K] paev ohtu " + Tana() + " homme " + (h != null ? h.Id : "-")); Mark("ohtu_" + paevNihe);
            if (PaevRobot) paevNihe++; // robot: järgmine päev
        }
    }
}
