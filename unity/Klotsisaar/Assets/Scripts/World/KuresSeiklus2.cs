// Suurseiklus 2 (O-300): HÄÄLETU LINN – linnast on kadunud kõik hääled. Muhv räägib piltidega, maas on noodid → Kaja (kaja-olend) hoiab purgis linna hääli.
// 2. päev: Kaja vallikraavi ääres, hingame, kellade järjekorra mäng (kuula ja korda) → püänt: Kajal pole oma häält ja homme on tema sünnipäev, ta oli üksik.
// 3. päev: kutsume elanikud sünnipäevale (loeme), Kaja avab purgi, hääled lendavad koju, Kaja saab kingiks kella hääle. Kõige parem kingitus on sõber.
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
        Olend TeeKaja(Vector3 p, float yaw)
        {
            var o = TeeOlend("kaja", p, yaw, .8f, new Vector3(0, 1f, .36f), b => { b.Ball(new Vector3(0, .72f, 0), new Vector3(.4f, .66f, .36f), 12, KC.LimusSin); b.Ball(new Vector3(0, 1.42f, 0), new Vector3(.1f, .1f, .1f), 8, KC.Pilv); foreach (var x in new[] { -1f, 1f }) { b.Ball(new Vector3(x * .4f, 1.1f, 0), new Vector3(.08f, .24f, .14f), 8, KC.LimusSin); b.Ball(new Vector3(x * .17f, .06f, .05f), new Vector3(.12f, .06f, .16f), 6, KC.Pilv); } });
            var purk = Part("haalepurk", p, yaw, b => { b.Ball(new Vector3(.42f, .55f, .22f), new Vector3(.17f, .2f, .17f), 10, KC.Kuld); b.Cyl(new Vector3(.42f, .72f, .22f), .12f, .06f, 8, KC.Puit, KC.Puit); }); purk.transform.SetParent(o.Anim, true); o.Varis = true; return o;
        }
        GameObject Noot(Vector3 p, float yaw) { var g = Part("noot", p, yaw, b => { b.Ball(new Vector3(0, .25f, 0), new Vector3(.13f, .1f, .1f), 8, KC.Kuld); Lohesaar.Beam(b, new Vector3(.11f, .26f, 0), new Vector3(.11f, .72f, 0), .025f, KC.Kuld); Lohesaar.Beam(b, new Vector3(.11f, .72f, 0), new Vector3(.27f, .6f, 0), .025f, KC.Kuld); }); g.transform.SetParent(retkJuur.transform, true); return g; }
        IEnumerator Jookse(Transform t, Vector3 siht, float T) { var a = t.position; float u = 0; t.rotation = Quaternion.LookRotation(U.Flat(siht - a)); while (u < T && t != null) { u += Time.deltaTime; var p = Vector3.Lerp(a, siht, u / T); p.y = On(p).y + Mathf.Abs(Mathf.Sin(u * 14)) * .15f; t.position = p; yield return null; } if (t != null) t.gameObject.SetActive(false); }
        IEnumerator Lenda4(Transform f, Vector3 a, Vector3 b, float T) { float t = 0; while (t < T && f != null) { t += Time.deltaTime; f.position = Vector3.Lerp(a, b, t / T) + Vector3.up * Mathf.Sin(t / T * Mathf.PI) * 2.5f; f.Rotate(0, 360 * Time.deltaTime, 0); yield return null; } if (f != null) Destroy(f.gameObject); }
        void Tooni(Plaat p, Color c) { var r = p.Sisu.GetComponentInChildren<RawImage>(); if (r != null) r.color = c; }
        static readonly float[] KELL_H = { .8f, 1f, 1.25f, 1.55f };
        static readonly Color[] KELL_V = { new Color(1, .45f, .4f), new Color(.45f, .7f, 1), new Color(.5f, .9f, .45f), new Color(1, .85f, .3f) };

        // ---------- 1. peatükk: vaikne linn, noodid, Kaja ----------
        IEnumerator Haaletu1(List<string> R)
        {
            var kp = K.transform.position; yield return Talk(R[0], R[1]);
            GameObject g; var l = Leht("MIDA MUHV TAHAB?", out g); var mu = OppeUi.Raw(l, OppeUi.Emoji("🐻"), new Vector2(220, 220)); OppeUi.At(mu.rectTransform, MID, new Vector2(-150, 120), new Vector2(220, 220)); var ky = OppeUi.Raw(l, OppeUi.Emoji("❓"), new Vector2(150, 150)); OppeUi.At(ky.rectTransform, MID, new Vector2(110, 160), new Vector2(150, 150));
            var val = new List<string> { "🍞", "🎈", "🐟" }.OrderBy(x => Hash(Tana() + x)).ToList(); yield return Talk(R[2]); kokku++;
            yield return ValiKaart(l, val.Select(x => "").ToList(), val, val.IndexOf("🍞"), -250, new Vector2(230, 200), k => Talk(R[2]), "s_muhv_pildid"); oige++; Sfx.I.Play("chime", .7f); yield return Talk(R[3]); Sulge(g);
            int n = Mathf.Clamp(Fookus.Pikkus(3, 6), 3, 6); var kf = U.Flat(K.transform.forward).normalized; var sv = Vector3.Cross(Vector3.up, kf); var noodid = new List<GameObject>(); var pp = new List<Vector3>();
            for (int i = 0; i < n; i++) { float a = (-70 + i * 140f / Mathf.Max(1, n - 1)) * Mathf.Deg2Rad; var q = kp + (kf * Mathf.Cos(a) + sv * Mathf.Sin(a)) * (3.2f + (i % 2) * 1.6f); if (!S.Walk(q)) q = kp + (kf * Mathf.Cos(a) + sv * Mathf.Sin(a)) * 2.4f; q = On(q); noodid.Add(Noot(q, i * 40)); pp.Add(q + Vector3.up * .5f); }
            Vaade(kp - kf * 2.6f + Vector3.up * 3.4f, kp + kf * 3 + Vector3.up * .4f, 58); yield return Talk(R[4]); yield return Talk(R[5]);
            yield return Puuduta(pp, "🎵", (q, k) => NootKorja(noodid[q], k), false, "s_noodid"); retkUl++; Tagasi();
            var kohad = Peidukohad(new System.Random(Hash("kaja1" + Tana())), 1, kp, 2.2f); var kj = kohad.Count > 0 ? kohad[0] : On(kp + kf * 15); var kaja = TeeKaja(kj, 0); Tuju(kaja, -1);
            yield return Nuusuta2(kj); yield return Mine(kj, 2.6f, "OTSI, KUST NOODID TULID", R[6]); kp = K.transform.position; var dv = U.Flat(kj - kp).normalized; kaja.G.transform.rotation = Quaternion.LookRotation(-dv); var s2 = Vector3.Cross(Vector3.up, dv);
            Vaade(kp - dv * 1.4f + Kylg(kp, s2) * 2.4f + Vector3.up * 2.1f, kj + Vector3.up * .9f, 50); yield return Pilt("s_kaja"); yield return OTalk(kaja, R[7]); yield return Talk(R[8], R[9]);
            var ara = kj + dv * 14; if (!S.Walk(ara)) ara = kj - s2 * 12; StartCoroutine(Jookse(kaja.G.transform, ara, Auto ? .6f : 1.6f)); yield return Talk(R[10]); yield return new WaitForSeconds(Auto ? .2f : .8f);
        }
        IEnumerator NootKorja(GameObject n, int k) { Sfx.I.Play("chime", .7f, .8f + k * .12f); StartCoroutine(Lenda4(n.transform, n.transform.position, n.transform.position + Vector3.up * 3, .8f)); yield return new WaitForSeconds(Auto ? .1f : .3f); }

        // ---------- 2. peatükk: Kaja ja kellade mäng ----------
        IEnumerator Haaletu2(List<string> R)
        {
            var kp = K.transform.position; var kohad = Peidukohad(new System.Random(Hash("kaja2" + Tana())), 1, kp, 2.2f); var kj = kohad.Count > 0 ? kohad[0] : On(kp + K.transform.forward * 18); var kaja = TeeKaja(kj, 0); Tuju(kaja, -1);
            yield return Nuusuta2(kj); yield return Mine(kj, 2.6f, "OTSI KAJA", R[0]); kp = K.transform.position; var dv = U.Flat(kj - kp).normalized; kaja.G.transform.rotation = Quaternion.LookRotation(-dv); var s2 = Vector3.Cross(Vector3.up, dv);
            Vaade(kp - dv * 1.4f + Kylg(kp, s2) * 2.4f + Vector3.up * 2.1f, kj + Vector3.up * .9f, 50); yield return OTalk(kaja, R[1]); yield return Talk(R[2]); yield return Hingame(2); Tuju(kaja, 0); kaja.Varis = false; yield return OTalk(kaja, R[3]);
            int nk = Fookus.Kergem ? 3 : 4; GameObject g; var l = Leht("KUULA JA KORDA", out g); var kb = new Plaat[nk]; int pick = -1;
            for (int i = 0; i < nk; i++) { int k = i; kb[i] = Kaart(l, "", "🔔", new Vector2((i - (nk - 1) * .5f) * 300, -40), new Vector2(250, 250), () => { pick = k; Sfx.I.Play("chime", .8f, KELL_H[k]); }); Tooni(kb[i], KELL_V[i]); }
            yield return Talk(R[4]); yield return Pilt("s_kellad"); int voore = Mathf.Clamp(Fookus.Pikkus(2, 4), 2, 4); var rnd = new System.Random(Hash(Tana() + "kellad"));
            for (int v = 0; v < voore; v++)
            {
                var jrk = new List<int>(); for (int i = 0; i < 2 + v; i++) jrk.Add(rnd.Next(nk)); bool ok = false; kokku++;
                while (!ok)
                {
                    yield return new WaitForSeconds(Auto ? .2f : .6f); foreach (var i in jrk) { Kuma(kb[i], true); Sfx.I.Play("chime", .8f, KELL_H[i]); yield return new WaitForSeconds(Auto ? .25f : .6f); Kuma(kb[i], false); yield return new WaitForSeconds(Auto ? .05f : .2f); }
                    int s = 0; pick = -1; float tt = 0; ok = true;
                    while (s < jrk.Count) { tt += Time.deltaTime; if (Auto && tt > .3f && pick < 0) { pick = jrk[s]; Sfx.I.Play("chime", .8f, KELL_H[pick]); tt = 0; } if (pick >= 0) { if (pick != jrk[s]) { ok = false; pick = -1; break; } Kuma(kb[pick], true); var pk = pick; pick = -1; s++; yield return new WaitForSeconds(.25f); Kuma(kb[pk], false); } yield return null; }
                    if (!ok) yield return Talk(R[5]); else oige++;
                }
                yield return Talk(Kiida());
            }
            retkUl++; Sulge(g); Tuju(kaja, 1); Vaade(kp - dv * 1.4f + Kylg(kp, s2) * 2.4f + Vector3.up * 2.1f, kj + Vector3.up * .9f, 50); yield return OTalk(kaja, R[6], R[7], R[8]); yield return Pilt("s_kaja_saladus"); yield return Talk(R[9], R[10]);
        }

        // ---------- 3. peatükk: sünnipäev ----------
        IEnumerator Haaletu3(List<string> R)
        {
            var kp = K.transform.position; var kf = U.Flat(K.transform.forward).normalized; var sv = Vector3.Cross(Vector3.up, kf); var ids = new[] { "tuuli", "muhv", "leeni", "kilpkonn", "leopold" }.Where(x => hahmud.ContainsKey(x)).ToList();
            int n = Mathf.Clamp(Fookus.Pikkus(3, 5), 3, Mathf.Max(3, ids.Count)); n = Mathf.Min(n, ids.Count); var kys = new List<LoheViil.Hahm>(); var vanad = new List<Vector3>(); var olid = new List<bool>(); var pp = new List<Vector3>();
            for (int i = 0; i < n; i++) { var h = hahmud[ids[i]]; kys.Add(h); vanad.Add(h.Pos); olid.Add(h.gameObject.activeSelf); float a = (-75 + i * 150f / Mathf.Max(1, n - 1)) * Mathf.Deg2Rad; var q = kp + (kf * Mathf.Cos(a) + sv * Mathf.Sin(a)) * 9; q = S.Vaba(new Vector2(q.x, q.z), .5f, true); h.Teleport(q, U.Yaw(kp - q)); h.gameObject.SetActive(true); pp.Add(q + Vector3.up * 2.6f); }
            Vaade(kp - kf * 4 + Vector3.up * 4.5f, kp + kf * 5 + Vector3.up * 1, 60); yield return Talk(R[0]);
            yield return Puuduta(pp, "✉️", (q, k) => Kutsu(kys[q], kp, k, n), false, "s_kutsed"); yield return MituOn(n, R[1], "s_kylalised"); kokku++; oige++;
            var kj = On(kp + kf * 3.2f); var kaja = TeeKaja(kj, U.Yaw(kp - kj)); Tuju(kaja, 0); kaja.Varis = false; Vaade(kp - kf * 2.5f + sv * 2.5f + Vector3.up * 2.4f, kj + Vector3.up * .9f, 54); yield return Talk(R[2]); yield return OTalk(kaja, R[3]);
            yield return Talk(R[4]); for (int i = 0; i < 14; i++) { var nt = Noot(kj + Vector3.up * .6f, i * 25); var ang = i * 2.4f; StartCoroutine(Lenda4(nt.transform, kj + Vector3.up * .6f, kj + new Vector3(Mathf.Cos(ang) * 12, 6, Mathf.Sin(ang) * 12), 1.4f)); Sfx.I.Play("chime", .5f, .7f + (i % 7) * .12f); yield return new WaitForSeconds(Auto ? .03f : .12f); }
            yield return Pilt("s_haaled_koju"); foreach (var h in kys) h.Anim("Wave"); yield return Talk(R[5]);
            GameObject g; var l = Leht("KAJA KINGITUS", out g); var em = new List<string> { "🐦", "🥁", "🎺", "🔔" }.OrderBy(x => Hash(Tana() + "k" + x)).ToList(); yield return Talk(R[6]); kokku++;
            yield return ValiKaart(l, em.Select(x => "").ToList(), em, em.IndexOf("🔔"), -150, new Vector2(250, 230), k => Talk(R[6]), "s_kingitus", 60, k => Sfx.I.Play(em[k] == "🔔" ? "chime" : "tip", .8f)); oige++; retkUl++; Sulge(g);
            Tuju(kaja, 1); Sfx.I.Play("chime", 1, 1.25f); StartCoroutine(Konfetid(kj + Vector3.up * 1.2f)); Vaade(kp - kf * 2.5f + sv * 2.5f + Vector3.up * 2.4f, kj + Vector3.up * .9f, 54); yield return OTalk(kaja, R[7]); yield return Pilt("s_kaja_room"); yield return Talk(R[8], R[9]);
            for (int i = 0; i < kys.Count; i++) { kys[i].Teleport(vanad[i], 0); kys[i].gameObject.SetActive(olid[i]); }        }
        IEnumerator Kutsu(LoheViil.Hahm h, Vector3 kp, int k, int n) { h.Anim("Wave"); var to = On(kp + Quaternion.Euler(0, (k - (n + 1) * .5f) * 32, 0) * U.Flat(h.Pos - kp).normalized * 4.2f); if (S.Walk(to)) h.GoTo(to, 4); yield return new WaitForSeconds(Auto ? .1f : .4f); }
    }
}
