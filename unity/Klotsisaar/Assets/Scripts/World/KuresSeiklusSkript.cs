// Suurseiklused andmetest (O-303): peatükk = "sammud" lugu_seiklused.json-is, kood ei muutu uue seikluse lisamisel (plaan: üks uus seiklus kuus).
// Sammud: mine (elaniku/koha juurde), kohtu (elanik räägib), olend (tundega olend: keha andmetest), otsi (lohe nuusutab, mine olendi juurde), vaade, otalk, tuju,
// hinga, jookse, vali (pildid; o=-1 = lapse vaba valik), jarjesta (puuduta õiges järjekorras), puuduta (asjad Klotsu ümber + mitu?), loe_tagasi (5…1),
// kahanda/kasva (Klotsu sipelgasuuruseks), konfetid, talk. Vale vastus = vihje ja uus proov, kaotust ja kella pole. Laused on sammudes, hääled index_seiklused2 (täht h).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        object seiklJson;
        /// peatüki andmed, kui peatükk on sammudega (uued seiklused); vanad (varjud, haaletu) on koodis
        object SkPt(string id, int pt)
        {
            if (seiklJson == null) { var ta = Resources.Load<TextAsset>("Kures/lugu_seiklused"); if (ta == null) return null; seiklJson = OJson.Parse(ta.text); }
            foreach (var s in OJson.L(seiklJson, "seiklused")) if (OJson.S(s, "id") == id) { var l = OJson.L(s, "peatykid"); if (l != null && pt < l.Count && OJson.L(l[pt], "sammud") != null) return l[pt]; }
            return null;
        }
        class SkOlek { public Olend O; public Vector3 OP; public Vector3 K0 = Vector3.one, L0 = Vector3.one; public bool Vaike; public string Id; }

        IEnumerator SeiklSkript(SeiklA s, int pt, object skript)
        {
            var st = new SkOlek { Id = s.Id + pt, K0 = K.transform.localScale }; int i = 0;
            foreach (var x in OJson.L(skript, "sammud") ?? new List<object>()) { yield return SkSamm(x, st, st.Id + "_" + i); i++; }
            if (st.Vaike) SkKasva(st);
        }
        static string[] SkR(object x, string k = "r") { var l = OJson.Ls(x, k); return l.Where(v => !string.IsNullOrEmpty(v)).ToArray(); }

        IEnumerator SkSamm(object x, SkOlek st, string pilt)
        {
            var t = OJson.S(x, "t"); var kp = K.transform.position; var kf = U.Flat(K.transform.forward).normalized; if (kf.sqrMagnitude < .01f) kf = Vector3.forward; var sv = Vector3.Cross(Vector3.up, kf);
            switch (t)
            {
                case "talk": yield return Talk(SkR(x)); break;
                case "mine":
                    {
                        Vector3 n; var p = SkKoht(OJson.S(x, "kuhu"), out n); if (st.Vaike) SkKasva(st); yield return SkMine(p, 3.2f, OJson.S(x, "ekraan"), OJson.S(x, "haal")); break;
                    }
                case "kohtu":
                    {
                        var kes = OJson.S(x, "kes"); if (!hahmud.ContainsKey(kes)) { yield return Talk(SkR(x)); break; } var h = hahmud[kes]; if (!h.gameObject.activeSelf) h.gameObject.SetActive(true);
                        if ((h.Pos - kp).magnitude > 6) yield return SkMine(h.Pos, 3.4f, OJson.S(x, "ekraan"), OJson.S(x, "haal")); yield return Kohtu(kes, pilt); h.Anim("Talk"); yield return Talk(SkR(x)); Tagasi(); break;
                    }
                case "olend":
                    {
                        Vector3 n; var kus = OJson.S(x, "kus") ?? "peidus"; Vector3 p;
                        if (kus == "ees") { var kq = Kylg(kp, sv); p = st.Vaike ? On(kp + kf * 1.1f) : On(S.Vaba(new Vector2(kp.x + kq.x * 2.2f + kf.x * 1.2f, kp.z + kq.z * 2.2f + kf.z * 1.2f), .5f, true)); } /* kõrvale, mitte elaniku sisse */
                        else if (kus == "kallas") { p = SkKoht("kallas", out n) + n * 3.2f; p.y = -.12f; }
                        else p = SkPeidus(st.Id, kp, kf);
                        if (kuuskP != Vector3.zero && puhadGo != null && puhadGo.transform.Find("joulukuusk") != null) { var dk = U.Flat(p - kuuskP); if (dk.sqrMagnitude < 5.2f * 5.2f) p = On(kuuskP + (dk.sqrMagnitude > .01f ? dk.normalized : Vector3.forward) * 5.2f); } /* O-308: mitte jõulukuuse sisse */
                        if (st.O != null && st.O.G != null) Destroy(st.O.G); st.O = SkOlend(OJson.S(x, "id"), p, U.Yaw(kp - p)); st.OP = p; st.O.Holjub = OJson.B(x, "holjub"); Tuju(st.O, OJson.I(x, "tuju")); break;
                    }
                case "otsi": yield return Nuusuta2(st.OP); yield return Mine(st.OP, 2.6f, OJson.S(x, "ekraan"), OJson.S(x, "haal")); SkVaade(st); yield return Pilt(pilt); break;
                case "vaade": SkVaade(st); yield return Pilt(pilt); break;
                case "otalk": yield return OTalk(st.O, SkR(x)); break;
                case "tuju": if (st.O != null) { Tuju(st.O, OJson.I(x, "v")); if (OJson.I(x, "v") > 0) Sfx.I.Play("chime", .7f, 1.2f); } break;
                case "hinga": yield return Hingame(Mathf.Max(1, OJson.I(x, "n", 1))); retkUl++; break;
                case "jookse": if (st.O != null) { var dv = U.Flat(st.OP - kp).normalized; var ara = st.OP + dv * 14; if (!S.Walk(ara)) ara = st.OP + Vector3.Cross(Vector3.up, dv) * 12; StartCoroutine(Jookse(st.O.G.transform, ara, Auto ? .6f : 1.6f)); yield return new WaitForSeconds(Auto ? .3f : 1f); } break;
                case "pane": PuhaPane(OJson.S(x, "k")); yield return new WaitForSeconds(Auto ? .3f : 1.2f); yield return Pilt(pilt); break; // O-308
                case "konfetid": StartCoroutine(Konfetid((st.O != null ? st.OP : kp) + Vector3.up * 1.4f)); Sfx.I.Play("chime", 1, 1.25f); yield return new WaitForSeconds(Auto ? .2f : .8f); break;
                case "kahanda": SkKahanda(st, OJson.I(x, "s100", 30) / 100f); yield return new WaitForSeconds(Auto ? .2f : .9f); yield return Pilt(pilt); break;
                case "kasva": SkKasva(st); yield return new WaitForSeconds(Auto ? .2f : .6f); break;
                case "vali": yield return SkVali(x, pilt); break;
                case "jarjesta": yield return SkJarjesta(x, pilt); break;
                case "puuduta":
                    {
                        if (st.O != null) Tagasi(); int n = Mathf.Clamp(Fookus.Pikkus(OJson.I(x, "min", 3), OJson.I(x, "max", 5)), OJson.I(x, "min", 3), OJson.I(x, "max", 5)); var pp = new List<Vector3>(); float r0 = st.Vaike ? .9f : 3f;
                        for (int i = 0; i < n; i++) { float a = (-70 + i * 140f / Mathf.Max(1, n - 1)) * Mathf.Deg2Rad; var q = kp + (kf * Mathf.Cos(a) + sv * Mathf.Sin(a)) * (r0 + (i % 2) * r0 * .5f); if (!S.Walk(q)) q = kp + (kf * Mathf.Cos(a) + sv * Mathf.Sin(a)) * r0 * .8f; pp.Add(On(q) + Vector3.up * (st.Vaike ? .15f : .5f)); }
                        float h = st.Vaike ? 1.1f : 3.4f; Vaade(kp - kf * h * .8f + Vector3.up * h, kp + kf * h + Vector3.up * .3f, 58); var ri = SkR(x); if (ri.Length > 0) yield return Talk(ri);
                        yield return Puuduta(pp, OJson.S(x, "e"), (qq, kk) => SkKorja(kk), false, pilt); retkUl++; var m = OJson.S(x, "mitu"); if (m != null) { yield return MituOn(n, m, pilt + "_mitu"); } Tagasi(); break;
                    }
                case "loe_tagasi": yield return SkLoeTagasi(OJson.I(x, "n", 5), SkR(x), pilt); break;
                default: Vigu.Add("seikluse samm tundmatu: " + t); break;
            }
        }
        /// peidukoht lähedal (10–45 m), mitte üle linna
        Vector3 SkPeidus(string id, Vector3 kp, Vector3 kf)
        {
            var kk = Peidukohad(new System.Random(Hash(id + Tana())), 16, kp, 2.2f).Where(q => { float d = U.Flat(q - kp).magnitude; return d > 10 && d < 45; }).OrderBy(q => U.Flat(q - kp).magnitude).ToList();
            return kk.Count > 0 ? kk[kk.Count / 2] : On(S.Vaba(new Vector2(kp.x + kf.x * 14, kp.z + kf.z * 14), .8f));
        }
        /// kaugele (üle 90 m) lennutab lohepoeg, lähedale kõnnib Klotsu ise
        IEnumerator SkMine(Vector3 p, float r, string ekraan, string haal)
        {
            var kp = K.transform.position; var dv = U.Flat(p - kp); if (dv.magnitude < 90) { yield return Mine(p, r, ekraan, haal); yield break; }
            var b = On(S.Vaba(new Vector2(p.x - dv.normalized.x * r, p.z - dv.normalized.z * r), .8f)); float ky = U.Yaw(dv); hud.Hint(ekraan ?? "");
            yield return LoheLend(kp + Vector3.up * .2f, b, 12, Mathf.Clamp(dv.magnitude / 16, 4, 8), "Hoia kõvasti kinni! Lohe tõuseb lendu.", null); K.enabled = true; K.Teleport(b, ky); hud.Hint(""); Tagasi();
        }
        IEnumerator SkKorja(int k) { Sfx.I.Play("chime", .7f, .8f + k * .12f); yield return new WaitForSeconds(Auto ? .1f : .3f); }

        /// koht: "kallas" = vallikraavi kallas linnuse juures, "linnus", "tahvel"; muidu elaniku nimi
        Vector3 SkKoht(string kuhu, out Vector3 n)
        {
            n = Vector3.forward; if (kuhu == "kallas") { var lv = S.LinnuseVarav(12); return S.VeeServ(new Vector3(lv.x, 0, lv.y), out n); }
            if (kuhu == "kuusk") { var c = KuuskKoht(); var d = U.Flat(tahvelP - c).normalized; return On(S.Vaba(new Vector2(c.x + d.x * 5.6f, c.z + d.z * 5.6f), .8f, true)); } // O-308
            if (kuhu == "linnus") { var lv = S.LinnuseVarav(9); return On(S.Vaba(lv, 1.2f)); }
            LoheViil.Hahm h; if (kuhu != null && hahmud.TryGetValue(kuhu, out h)) return h.Pos; return tahvelP;
        }
        void SkVaade(SkOlek st)
        {
            if (st.O == null) return; var kp = K.transform.position; var dv = U.Flat(st.OP - kp); if (dv.sqrMagnitude < .01f) dv = K.transform.forward; dv.Normalize(); st.O.G.transform.rotation = Quaternion.LookRotation(-dv); var s2 = Vector3.Cross(Vector3.up, dv);
            if (st.Vaike) Vaade(kp - dv * .5f + Vector3.up * .45f + s2 * .4f, st.OP + Vector3.up * .25f, 56); else Kaks(kp, st.OP, 5.5f, 1.5f, .9f, 50); /* puud ja seinad ei jää ette */
        }
        void SkKahanda(SkOlek st, float s) { var kp = K.transform.position; var kf = U.Flat(K.transform.forward).normalized; var lt = hahmud["lohe"].gameObject.transform; if (!st.Vaike) st.L0 = lt.localScale; lt.localScale = st.L0 * s; hahmud["lohe"].Teleport(On(kp - kf * .9f + Vector3.Cross(Vector3.up, kf) * .5f), K.Yaw); /* lohepoeg kahaneb kaasa */ st.Vaike = true; K.Mastaap = s; Sfx.I.Play("chime", .8f, 1.6f); Vaade(kp + kf * 1.3f + Vector3.up * .5f, kp + Vector3.up * .3f, 60); }
        void SkKasva(SkOlek st) { if (!st.Vaike) return; st.Vaike = false; K.Mastaap = 1; hahmud["lohe"].gameObject.transform.localScale = st.L0; Sfx.I.Play("chime", .8f, .8f); }

        /// olendi keha andmetest: "keha": [{"b":[x,y,z,rx,ry,rz],"v":"KlotsPun"}, …], "nagu": [x,y,z], "s"
        Olend SkOlend(string id, Vector3 p, float yaw)
        {
            object d = null; Puhad(); foreach (var o in (OJson.L(seiklJson, "olendid") ?? new List<object>()).Concat(OJson.L(puhadJson, "olendid") ?? new List<object>())) if (OJson.S(o, "id") == id) d = o;
            var ng = OJson.L(d, "nagu"); var nagu = ng != null && ng.Count == 3 ? new Vector3((float)(double)ng[0], (float)(double)ng[1], (float)(double)ng[2]) : new Vector3(0, .8f, .3f); float sk = OJson.I(d, "s100", 100) / 100f;
            return TeeOlend(id, p, yaw, sk, nagu, b =>
            {
                foreach (var c in OJson.L(d, "keha") ?? new List<object>())
                {
                    KC v; if (!System.Enum.TryParse(OJson.S(c, "v") ?? "Must", out v)) v = KC.Must; var bl = OJson.L(c, "b"); var bx = OJson.L(c, "k");
                    if (bl != null && bl.Count == 6) b.Ball(new Vector3(F(bl[0]), F(bl[1]), F(bl[2])), new Vector3(F(bl[3]), F(bl[4]), F(bl[5])), 9, v);
                    else if (bx != null && bx.Count == 6) b.Box(new Vector3(F(bx[0]), F(bx[1]), F(bx[2])), new Vector3(F(bx[3]), F(bx[4]), F(bx[5])), v, v, false, true);
                }
            });
        }
        static float F(object o) { return o is double ? (float)(double)o : 0; }

        /// pildid kaartidel; "rida" = pildid üleval; o = õige (järjekord lehel), -1 = iga valik sobib
        IEnumerator SkVali(object x, string pilt)
        {
            GameObject g; var l = Leht(OJson.S(x, "leht") ?? "", out g); var v = OJson.Ls(x, "v"); int o = OJson.I(x, "o", 0); var oigeE = o >= 0 && o < v.Count ? v[o] : null; var rida = OJson.Ls(x, "rida");
            var val = o >= 0 ? v.OrderBy(e => Hash(Tana() + pilt + e)).ToList() : v; if (Fookus.Kergem && o >= 0 && val.Count > 2) val.Remove(val.Last(e => e != oigeE));
            if (rida.Count > 0) JRida(l, rida, rida.Count > 5 ? 120 : 150, 140); var k = OJson.S(x, "r"); var vih = OJson.S(x, "vihje") ?? k; var ok = OJson.S(x, "oige");
            System.Func<string, bool> arv = e => e.All(char.IsDigit); var silt = val.Select(e => arv(e) ? e : "").ToList(); var emo = val.Select(e => arv(e) ? null : e).ToList();
            if (k != null) { if (lehtJutt != null) lehtJutt.text = Puhas(k); yield return Talk(k); }
            if (o >= 0) yield return ValiKaart(l, silt, emo, val.IndexOf(oigeE), rida.Count > 0 ? -190 : -120, new Vector2(260, 240), q => Talk(vih), pilt, 90, q => { int a; if (int.TryParse(silt[q], out a)) Arv(a); });
            else
            {
                int pick = -1; var kb = new Plaat[val.Count]; for (int i = 0; i < val.Count; i++) { int q = i; kb[i] = Kaart(l, silt[i], emo[i], new Vector2((i - (val.Count - 1) * .5f) * 330, rida.Count > 0 ? -190 : -120), new Vector2(280, 260), () => pick = q, 90); }
                yield return Pilt(pilt); yield return Oota(() => pick >= 0 && !raagib, .45f, () => pick = Hash(pilt) % val.Count); Kuma(kb[pick], true); Sfx.I.Play("chime", .8f); Vastus(true); foreach (var b in kb) b.B.interactable = false; var sv = OJson.S(x, "salvesta"); if (sv != null) PSet(sv, val[pick]);
            }
            retkUl++; yield return Talk(ok ?? Kiida()); Sulge(g);
        }
        /// puuduta pilte õiges järjekorras (enne-pärast, väiksemast suuremani)
        IEnumerator SkJarjesta(object x, string pilt)
        {
            GameObject g; var l = Leht(OJson.S(x, "leht") ?? "", out g); var v = OJson.Ls(x, "v"); var val = v.OrderBy(e => Hash(Tana() + pilt + e)).ToList(); if (val.SequenceEqual(v) && v.Count > 1) { val.RemoveAt(0); val.Add(v[0]); }
            var k = OJson.S(x, "r"); var vih = OJson.S(x, "vihje") ?? k; int jarg = 0, pick = -1; bool viga = false; var kb = new Plaat[val.Count];
            for (int i = 0; i < val.Count; i++) { int q = i; kb[i] = Kaart(l, "", val[i], new Vector2((i - (val.Count - 1) * .5f) * 330, -100), new Vector2(280, 260), () => pick = q, 60); }
            if (k != null) { if (lehtJutt != null) lehtJutt.text = Puhas(k); yield return Talk(k); } yield return Pilt(pilt); kokku++;
            while (jarg < v.Count)
            {
                pick = -1; yield return Oota(() => pick >= 0 && !raagib, .45f, () => pick = val.IndexOf(v[jarg])); if (!kb[pick].B.interactable) continue;
                if (val[pick] == v[jarg]) { Kuma(kb[pick], true); kb[pick].B.interactable = false; Sfx.I.Play("chime", .8f, 1 + jarg * .15f); var nr = OppeUi.Txt(kb[pick].Sisu, (jarg + 1).ToString(), 56, OppeUi.KuldTume); OppeUi.At(nr.rectTransform, new Vector2(0, 1), new Vector2(40, -36), new Vector2(60, 60)); jarg++; }
                else { viga = true; Sfx.I.Play("tip", .6f); StartCoroutine(Raputa(kb[pick].Root)); yield return Talk(vih); }
            }
            if (!viga) oige++; retkUl++; yield return Talk(Kiida()); Sulge(g);
        }
        /// loenda tagurpidi: puuduta numbreid n … 1
        IEnumerator SkLoeTagasi(int n, string[] r, string pilt)
        {
            GameObject g; var l = Leht("LOEME TAGURPIDI", out g); var nr = new Plaat[n]; int jarg = n, pick = -1;
            for (int i = 0; i < n; i++) { int q = i + 1; nr[i] = Kaart(l, q.ToString(), null, new Vector2((i - (n - 1) * .5f) * 250, -120), new Vector2(210, 190), () => pick = q, 110); }
            if (r.Length > 0) yield return Talk(r); yield return Pilt(pilt); kokku++; bool viga = false;
            while (jarg >= 1)
            {
                Kuma(nr[jarg - 1], true); pick = -1; yield return Oota(() => pick > 0 && !raagib, .4f, () => pick = jarg);
                if (pick == jarg) { Kuma(nr[jarg - 1], false); Arv(jarg); nr[jarg - 1].B.interactable = false; jarg--; yield return new WaitForSeconds(Auto ? .1f : .6f); } else { viga = true; StartCoroutine(Raputa(nr[pick - 1].Root)); Sfx.I.Play("tip", .6f); }
            }
            if (!viga) oige++; retkUl++; yield return Talk(Kiida()); Sulge(g);
        }
    }
}
