// Lohepoja oskused 2–4 (O-301): iga lõpetatud suurseiklus õpetab lohepojale uue oskuse (1 nuusutab on algusest).
// 2 = puhub tuld: osa peidetud asju on jäässe külmunud → PUHU TULD sulatab. 3 = hüppab-lendab: asi madalal katusel → KATUSELE.
// 4 = ujub: asi vallikraavis/meres → UJU. Iga oskus lisab hommikul peidetavate hulka oma liiki asja (võti algab j / r / w).
// Laused: Resources/Kures/lugu_leiud.json (oskus_*, jaas, sulas, katusel, vees), hääled index_leiud. Robot: -seq kuresoskus (kõik 3 oskust).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        static readonly string[] OSKUS_E = { "", "👃", "🔥", "🏠", "🌊" }; static readonly string[] OSKUS_NIMI = { "", "NUUSUTAB", "PUHUB TULD", "HÜPPAB KATUSELE", "UJUB" };
        Plaat oskusPl; Peidus oskusX; bool oskusKaib; public bool OskusRobot;
        static string Sisu(string k) { return k.Length > 1 && (k[0] == 'j' || k[0] == 'r' || k[0] == 'w') ? k.Substring(1) : k; }
        static bool Eri(string k) { return k.Length > 1 && (k[0] == 'j' || k[0] == 'r' || k[0] == 'w'); }

        /// suurseikluse lõpus: lohepoeg õpib uue oskuse
        IEnumerator OskusOpib()
        {
            int o = G("oskus", 1); if (o >= 4) yield break; o++; P("oskus", o); GameObject g; var l = Leht("LOHEPOJA UUS OSKUS", out g);
            var tx = OppeUi.Emoji(OSKUS_E[o]); if (tx != null) { var im = OppeUi.Raw(l, tx, new Vector2(260, 260)); OppeUi.At(im.rectTransform, MID, new Vector2(0, 100), new Vector2(260, 260)); }
            var t = OppeUi.Txt(l, OSKUS_NIMI[o], 80, OppeUi.Tint); OppeUi.At(t.rectTransform, MID, new Vector2(0, -110), new Vector2(1400, 120)); Sfx.I.Play("chime", 1); StartCoroutine(Konfetid(K.transform.position + Vector3.up * 1.5f));
            yield return Pilt("o_oskus" + o); yield return Talk(LR(o == 2 ? "oskus_tuli" : o == 3 ? "oskus_katus" : "oskus_ujub")); bool ok = false; var n = Suur(l, "VÄGEV!", new Vector2(0, -300), new Vector2(420, 130), () => ok = true); Kuma(n, true); yield return Oota(() => ok, .4f, () => ok = true); Sulge(g);
            Debug.Log("[K] oskus " + o + " " + OSKUS_NIMI[o]);
        }

        // ---------- erilised peidukohad ----------
        Vector3? KatuseKoht(System.Random r)
        {
            var c = new Vector2(tahvelP.x, tahvelP.z); var hl = S.Hooned.Where(h => h.p != null && h.p.Length >= 3 && h.h > 2 && h.h <= 6.5f && (h.bb.center - c).magnitude < 150 && (h.bb.center - c).magnitude > 15 && h.bb.width > 3 && h.bb.height > 3).ToList(); if (hl.Count == 0) return null;
            for (int tr = 0; tr < 30; tr++) { var h = hl[r.Next(hl.Count)]; var cc = h.bb.center; var g = On(new Vector3(cc.x, 0, cc.y)); var vb = S.Vaba(cc, .5f); if (U.Flat(vb - g).magnitude > 9) continue; return new Vector3(cc.x, g.y + (h.katus == "lame" ? h.h : Mathf.Max(h.top, h.h)) + .05f, cc.y); }
            return null;
        }
        Vector3? VeeKoht(System.Random r)
        {   // kalda koht (S.VeeServ: ees vähemalt 6 m vett), asi 4 m kaldast vees
            for (int tr = 0; tr < 6; tr++) { float a = (float)r.NextDouble() * Mathf.PI * 2, d = (float)r.NextDouble() * 40; var lv = S.LinnuseVarav(8 + (float)r.NextDouble() * 20); var c = new Vector3(lv.x, 0, lv.y) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d; Vector3 n; /* vallikraav linnuse ümber */ var s = S.VeeServ(c, out n); var p = s + n * 4f; if (!S.OnVesi(p) || !S.OnVesi(p + n * 2)) continue; p.y = .05f; return p; }
            return null;
        }
        /// kalda/maja kõrval koht, kuhu Klotsu peab minema
        Vector3 Ligi(Peidus x) { return x.K[0] == 'j' ? x.P : S.Vaba(new Vector2(x.P.x, x.P.z), .5f); }
        void LisaEri(System.Random r, List<Peidus> uued)
        {
            int o = G("oskus", 1); if (o >= 2 && uued.Count > 2) uued[2].K = "j" + uued[2].K;
            if (o >= 3) { var p = KatuseKoht(r); if (p != null) uued.Add(new Peidus { K = "r" + (r.Next(2) == 0 ? "m" + r.Next(7) : "k"), P = p.Value }); }
            if (o >= 4) { var p = VeeKoht(r); if (p != null) uued.Add(new Peidus { K = "w" + (r.Next(2) == 0 ? "m" + r.Next(7) : "k"), P = p.Value }); }
        }
        void LisaJaa(Peidus x) { if (x.K[0] != 'j' || x.G == null) return; var j = Part("jaa", x.P, 0, b => b.Box(new Vector3(-.36f, 0, -.36f), new Vector3(.36f, .62f, .36f), KC.Pilv, KC.LimusSin, false, true)); j.transform.SetParent(x.G.transform, true); }

        /// oskuse nupp: kui Klotsu on erilise asja juures ja lohepoeg oskab
        void OskusKaader(Vector3 kp, bool film)
        {
            Peidus lah = null; float bd = 1e9f; if (!film && !raagib && lehtJutt == null && !oskusKaib) foreach (var x in peidus) { if (!Eri(x.K)) continue; float d = U.Flat(x.P - kp).magnitude, lim = x.K[0] == 'j' ? 2.6f : x.K[0] == 'r' ? 8 : 14; if (d < lim && d < bd) { bd = d; lah = x; } }
            oskusX = lah; bool naha = lah != null;
            if (oskusPl == null && naha) { oskusPl = OppeUi.TeePlaat(hud.Play, "oskus", OppeUi.Kuld, OppeUi.KuldHele, OppeUi.KuldTume, 14, false, () => { if (oskusX != null && !oskusKaib && !raagib) StartCoroutine(Oskus(oskusX)); }); OppeUi.At(oskusPl.Root, new Vector2(.5f, 0), new Vector2(0, 190), new Vector2(560, 150)); var t = OppeUi.Txt(oskusPl.Sisu, "", 54, OppeUi.Tint); t.name = "silt"; OppeUi.Place(t.rectTransform, 0, 0, 1, 1); }
            if (oskusPl != null) { if (oskusPl.Root.gameObject.activeSelf != naha) oskusPl.Root.gameObject.SetActive(naha); if (naha) { var t = oskusPl.Sisu.Find("silt").GetComponent<UnityEngine.UI.Text>(); var s = lah.K[0] == 'j' ? "PUHU TULD" : lah.K[0] == 'r' ? "KATUSELE!" : "UJU!"; if (t.text != s) t.text = s; Kuma(oskusPl, Mathf.Sin(Time.time * 4) > 0); } }
        }
        IEnumerator Oskus(Peidus x)
        {
            oskusKaib = true; var kp = K.transform.position;
            if (x.K[0] == 'j')
            {
                yield return Talk(LR("jaas")); var lo = hahmud["lohe"]; var lp = lo.Pos; var d = U.Flat(x.P - lp).normalized; var suu = lp + d * .6f + Vector3.up * .6f; var mat = Mats.Emit(Texture2D.whiteTexture, new Color(1, .5f, .1f), new Color(2.6f, .9f, .1f)); lo.Face(x.P);
                for (int i = 0; i < 10; i++) { var mb = new MeshB(); mb.Sphere(Vector3.zero, Vector3.one * (.12f + i % 3 * .04f), 6, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); var f = mb.Go("tulepall", transform, mat); StartCoroutine(Lenda3(f.transform, suu, x.P + Vector3.up * .3f, .4f)); yield return new WaitForSeconds(.05f); }
                var j = x.G != null ? x.G.transform.Find("jaa") : null; float t = 0; while (t < 1 && j != null) { t += Time.deltaTime; j.localScale = Vector3.one * (1 - t); yield return null; } if (j != null) Destroy(j.gameObject);
                x.K = x.K.Substring(1); SalvestaPeidus(); yield return Talk(LR("sulas")); Debug.Log("[K] oskus tuli: jää sulas");
            }
            else
            {
                yield return Talk(LR(x.K[0] == 'r' ? "katusel" : "vees")); bool vesi = x.K[0] == 'w'; var siht = x.P + (vesi ? Vector3.down * 1.6f : Vector3.up * .2f); var a = K.transform.position;
                yield return LoheKannab(a, siht, vesi ? .6f : 4, vesi, () => { peidus.Remove(x); SalvestaPeidus(); });
                x.K = Sisu(x.K); x.P = K.transform.position; leiab = false; StartCoroutine(Leiti(x)); Debug.Log("[K] oskus " + (vesi ? "ujub" : "katus") + ": kätte saadud");
            }
            oskusKaib = false;
        }
        /// lohepoeg (suureks) kannab Klotsu sihini ja tagasi; kohal kutsub kohal()
        IEnumerator LoheKannab(Vector3 a, Vector3 b, float kaar, bool vesi, System.Action kohal)
        {
            var lo = hahmud["lohe"]; var lt = lo.gameObject.transform; var ls0 = lt.localScale; var ky = K.Yaw; bool sab = loheSabas; loheSabas = false; if (lo.C != null) lo.C.enabled = false; else lo.L.enabled = false; K.enabled = false; lt.localScale = ls0 * 6;
            if (!vesi && lo.C != null && lo.C.A != null && lo.C.A.Len("Fly") > 0) lo.C.A.Play("Fly", .2f, true, .8f);
            for (int leg = 0; leg < 2; leg++)
            {
                var A = leg == 0 ? a : b; var B = leg == 0 ? b : a; float T = Auto ? 1.5f : 3.5f, t = 0; var d = U.Flat(B - A).normalized;
                while (t < T) { t += Time.deltaTime; float k = U.Smooth(Mathf.Clamp01(t / T)); var p = Vector3.Lerp(A, B, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * kaar; if (vesi) p.y = Mathf.Max(p.y, -1.6f); lt.position = p + Vector3.up * Mathf.Sin(Time.time * (vesi ? 2 : 5)) * .12f; lt.rotation = Quaternion.LookRotation(d); K.transform.position = lt.position + lt.rotation * new Vector3(0, 3.2f, -.4f); K.transform.rotation = lt.rotation; Vaade(lt.position - d * 10 + Vector3.Cross(Vector3.up, d) * 5 + Vector3.up * 4, lt.position + Vector3.up * 2, 55); yield return null; }
                if (leg == 0) { if (kohal != null) kohal(); Sfx.I.Play("chime", .8f); StartCoroutine(Konfetid(lt.position + Vector3.up * 3)); yield return Pilt(vesi ? "o_ujub" : "o_katusel"); yield return new WaitForSeconds(Auto ? .2f : .6f); }
            }
            lt.localScale = ls0; if (lo.C != null) { lo.C.enabled = true; lo.C.Ground = q => H(q); } else lo.L.enabled = true; lo.Teleport(On(a - K.transform.forward * 2), ky); K.enabled = true; K.Teleport(On(a), ky); loheSabas = sab; Tagasi();
        }

        // ---------- robot ----------
        IEnumerator OskusRobotKaik()
        {
            P("oskus", 1);
            for (int o = 2; o <= 4; o++) { yield return OskusOpib(); if (G("oskus", 1) != o) Vigu.Add("oskus " + o + " ei õppinud"); }
            paevNihe = 0; yield return Hommik(); foreach (var c in "jrw") if (!peidus.Any(x => x.K[0] == c)) Vigu.Add("eriline asi puudu: " + c);
            foreach (var x in peidus.Where(q => Eri(q.K)).ToList())
            {
                yield return Mine(Ligi(x), x.K[0] == 'j' ? 1.6f : x.K[0] == 'r' ? 5 : 9, "OTSI", null); float w = 0; while (oskusX != x && w < 4) { w += Time.deltaTime; yield return null; }
                if (oskusX != x) { Vigu.Add("oskuse nupp ei tulnud: " + x.K + " " + U.Flat(x.P - K.transform.position).magnitude.ToString("0") + " m"); continue; } yield return Pilt("o_nupp_" + x.K[0]); yield return Oskus(x); while (leiab || oskusKaib) yield return null;
                if (x.K.Length > 0 && x.K[0] != 'j' && peidus.Contains(x)) yield return Mine(x.P, .9f, "OTSI", null); w = 0; while (peidus.Contains(x) && w < 6) { w += Time.deltaTime; yield return null; } while (leiab) yield return null;
                if (peidus.Contains(x)) Vigu.Add("eriline asi jäi kätte saamata: " + x.K);
            }
            Debug.Log("[K] oskus robot: alles " + peidus.Count + ", vigu " + Vigu.Count);
        }
    }
}
