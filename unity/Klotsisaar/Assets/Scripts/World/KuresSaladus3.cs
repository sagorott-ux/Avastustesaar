// Kuressaare linnuse saladus, peatükid 3–5 (O-296): 3 paadiga ristini, mustriga uks ja koobas (munakoor, kuldne sulg); 4 pahane kellalööja Ken (loeme viieni),
// kella sees sulg ja hammasrattad, kell lööb ja lohe-ema vari lendab tornist välja; 5 lohega torni tippu, pesa ja lohe-ema kiri (puuduvad sõnad), igatsus ja kallistus → retked.
// Laused: Resources/Kures/lugu_saladus.json (peatykk3…5). Iga juhis häälega, kella ega kaotust pole, vale vastus = sõbralik vihje. Robot: -kseq kuressaladus (kõik peatükid järjest).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class Kures
    {
        /// maja katuseharja keskkoht (raekoja kellatorn, vari lendab sealt välja)
        public Vector3 MajaTipp(long id) { foreach (var h in Hooned) if (h.id == id) { var c = Vector2.zero; foreach (var q in h.p) c += q; c /= h.p.Length; return new Vector3(c.x, h.top, c.y); } return new Vector3(-12, 14, 4); }
    }

    public partial class KuresLugu
    {
        // ---------- peatükk 3: paadiga ristini ----------
        IEnumerator Saladus3()
        {
            var R1 = read["S3a"]; var ru = hahmud["ruudi"]; var e = E("paadisild"); float t0 = Time.time; kokku = oige = pausid = 0; palveKaib = true; naita = "ruudi";
            var n0 = Quaternion.Euler(0, e.Yaw, 0) * Vector3.forward; var kp = Ymber(e, 180, 2.2f); var rp = S.Vaba(new Vector2(kp.x - n0.x * 1.4f + n0.z * 1.6f, kp.z - n0.z * 1.4f - n0.x * 1.6f), .5f, true); ru.Teleport(rp, e.Yaw);
            yield return Mine(kp, 3.4f, "MINE PAADISILLA JUURDE", R1[0]); yield return Kohtu("ruudi", "s3_ruudi"); yield return Talk(R1[0]);
            var tee1 = S.VeeTee(e.P + n0 * 8.5f, 170); float pikk = 0; for (int i = 0; i + 1 < tee1.Count; i++) pikk += (tee1[i + 1] - tee1[i]).magnitude;
            Vector3 uks = e.P + n0 * 12, un = -n0; if (tee1.Count >= 4 && pikk > 30) uks = Kallas(tee1[tee1.Count - 1], out un); else { Vigu.Add("saladuse paaditee puudub"); tee1 = new List<Vector3> { e.P + n0 * 8.5f, e.P + n0 * 9 }; pikk = .5f; }
            var salauks = SalaUks(uks, un); var lopp = uks - un * 2.7f; lopp.y = 0; tee1.Add(lopp); pikk += (lopp - tee1[tee1.Count - 2]).magnitude;
            // paat: Klotsu taga, Ruudi ees; kaart ekraani nurgas pöörleb paadiga kaasa
            var pa = PaatEhita(tee1[0]).transform; var av = Aer(pa, -1); var ap = Aer(pa, 1); K.enabled = false; System.Action<bool> ruT = on => { if (ru.C != null) ru.C.enabled = on; else ru.L.enabled = on; }; ruT(false); bool sab = loheSabas; loheSabas = false; var lo = hahmud["lohe"]; var lp0 = lo.Pos; lo.Teleport(lp0 + Vector3.down * 300, 0); if (Ber != null) Ber.gameObject.SetActive(false);
            float s = 0, v = 0, aeg = 0, vt = 0, pt = 0; int viim = 0; Vector3 dir; Rajal(tee1, .1f, out dir); var dS = dir; System.Action<int> soua = q => { v = Mathf.Min(6.5f, v + (q != viim ? 2.4f : 1.2f)); viim = q; if (q < 0) vt = 1; else pt = 1; Sfx.I.Play("plumps", .35f, 1.2f); };
            var juur = (RectTransform)hud.Play; var bv = OppeUi.TeePlaat(hud.Play, "aer_v", OppeUi.Kuld, OppeUi.KuldHele, OppeUi.KuldTume, 14, false, () => soua(-1)); OppeUi.At(bv.Root, new Vector2(0, 0), new Vector2(230, 190), new Vector2(330, 230)); var tv = OppeUi.Txt(bv.Sisu, "VASAK\nAER", 54, OppeUi.Tint); OppeUi.Place(tv.rectTransform, 0, 0, 1, 1); var bp = OppeUi.TeePlaat(hud.Play, "aer_p", OppeUi.Kuld, OppeUi.KuldHele, OppeUi.KuldTume, 14, false, () => soua(1)); OppeUi.At(bp.Root, new Vector2(1, 0), new Vector2(-230, 190), new Vector2(330, 230)); var tp = OppeUi.Txt(bp.Sisu, "PAREM\nAER", 54, OppeUi.Tint); OppeUi.Place(tp.rectTransform, 0, 0, 1, 1);
            Vector3 kc; float kr; var kt = VeeKaart(tee1, uks, out kc, out kr); var kaartR = OppeUi.Rt(juur, "minikaart"); OppeUi.At(kaartR, new Vector2(1, 1), new Vector2(-250, -260), new Vector2(400, 400)); var raam = OppeUi.Ring(kaartR, "raam", OppeUi.PuitTume); OppeUi.Place(raam.rectTransform, -.03f, -.03f, 1.03f, 1.03f); raam.raycastTarget = false; var kpilt = OppeUi.Raw(kaartR, kt, new Vector2(400, 400)); OppeUi.Place(kpilt.rectTransform, 0, 0, 1, 1); kpilt.raycastTarget = false; var tapp = OppeUi.Ring(kpilt.transform, "klotsu", U.Hex("#ffcf48")); tapp.raycastTarget = false; var tapp2 = OppeUi.Ring(tapp.transform, "sees", U.Hex("#4a2c17")); OppeUi.Place(tapp2.rectTransform, .3f, .3f, .7f, .7f); tapp2.raycastTarget = false;
            System.Func<Vector3, Vector2> kxy = w => new Vector2((w.x - kc.x) / kr, (w.z - kc.z) / kr) * 200;
            CamRig.I.Shot(q => pa.position - dS * 7.5f + Vector3.up * 3.6f, q => pa.position + dS * 4 + Vector3.up * .9f, 55); StartCoroutine(Talk(R1[1]));
            // otsustuskohad: kaardilt vaadates vasakule, otse või paremale
            int no = Mathf.Clamp(Fookus.Pikkus(2, 4), 2, 4); var ots = new List<float>(); for (int k = 0; k < no; k++) ots.Add(pikk * (k + 1) / (no + 1)); int oi = 0; bool rob1 = true;
            while (s < pikk - .3f)
            {
                float dt = Time.deltaTime; aeg += dt; if (Auto && Time.frameCount % 8 == 0) soua(viim < 0 ? 1 : -1); v = Mathf.MoveTowards(v, 0, dt * .9f); if (Auto && aeg > 80) v = 12; s += v * dt; var p = Rajal(tee1, s, out dir); dS = Vector3.Slerp(dS, dir, dt * 1.6f).normalized; pa.position = p + Vector3.up * (.06f + Mathf.Sin(aeg * 1.7f) * .03f); pa.rotation = Quaternion.LookRotation(dS) * Quaternion.Euler(Mathf.Sin(aeg * 1.3f) * 1.2f, 0, Mathf.Sin(aeg * 1.9f) * 1.8f);
                K.transform.position = pa.position + pa.rotation * new Vector3(0, -.02f, -.5f); K.transform.rotation = pa.rotation; ru.gameObject.transform.position = pa.position + pa.rotation * new Vector3(0, -.02f, .85f); ru.gameObject.transform.rotation = pa.rotation;
                vt = Mathf.MoveTowards(vt, 0, dt * 1.6f); pt = Mathf.MoveTowards(pt, 0, dt * 1.6f); av.localRotation = Quaternion.Euler(0, Mathf.Sin(vt * Mathf.PI * 2) * 34, -Mathf.Sin(vt * Mathf.PI) * 9); ap.localRotation = Quaternion.Euler(0, -Mathf.Sin(pt * Mathf.PI * 2) * 34, Mathf.Sin(pt * Mathf.PI) * 9);
                tapp.rectTransform.anchoredPosition = kxy(pa.position); OppeUi.At(tapp.rectTransform, MID, kxy(pa.position), new Vector2(34, 34)); kaartR.localRotation = Quaternion.Euler(0, 0, U.Yaw(dS));
                if (oi < ots.Count && s >= ots[oi])
                {   // paat jääb seisma: kuhu edasi?
                    v = 0; bv.Root.gameObject.SetActive(false); bp.Root.gameObject.SetActive(false); Vector3 d0, d1; Rajal(tee1, s, out d0); Rajal(tee1, Mathf.Min(pikk - .1f, s + 14), out d1); float nurk = Vector3.SignedAngle(U.Flat(d0), U.Flat(d1), Vector3.up); int oige2 = nurk < -20 ? 0 : nurk > 20 ? 2 : 1;
                    if (oi == 1) yield return Talk(R1[2]); while (raagib) yield return null; var silt = new[] { "VASAKULE", "OTSE", "PAREMALE" }; var emo = new[] { "⬅️", "⬆️", "➡️" }; int pick = -1, proov = 0; var kb = new Plaat[3]; for (int i = 0; i < 3; i++) { int q = i; kb[i] = Kaart(juur, silt[i], emo[i], new Vector2((i - 1) * 340, -300), new Vector2(310, 250), () => pick = q, 40); }
                    if (oi == 0) ShotReq = "s3_kaart"; while (true) { pick = -1; yield return Oota(() => pick >= 0, .4f, () => pick = rob1 ? (oige2 + 1) % 3 : oige2); rob1 = false; if (pick == oige2) break; proov++; StartCoroutine(Raputa(kb[pick].Root)); StartCoroutine(Vilgu(kaartR)); yield return Talk(R1[1]); if (proov >= 2) Kuma(kb[oige2], true); }
                    Vastus(proov == 0); Sfx.I.Play("chime", .7f, 1 + oi * .08f); foreach (var b in kb) Destroy(b.Root.gameObject); bv.Root.gameObject.SetActive(true); bp.Root.gameObject.SetActive(true); oi++; v = 3;
                }
                yield return null;
            }
            Destroy(bv.Root.gameObject); Destroy(bp.Root.gameObject); Destroy(kaartR.gameObject); Destroy(kt); var uc = uks + Vector3.up * 1.1f; CamRig.I.Shot(q => pa.position - un * 3.2f + Vector3.Cross(Vector3.up, un) * 2.2f + Vector3.up * 2.2f, q => uc, 50); yield return new WaitForSeconds(.4f); ShotReq = "s3_uks"; yield return Talk(R1[3]);
            // mustriga uks
            yield return Muster(salauks); var R2 = read["S3b"]; Sfx.I.Play("chime", 1, .8f); var lu = salauks.transform.Find("leng"); float a = 0; while (a < 1.2f) { a += Time.deltaTime; if (lu != null) lu.localRotation = Quaternion.Euler(0, -100 * U.Smooth(a / 1.2f), 0); yield return null; } ShotReq = "s3_lahti"; yield return Talk(R2[2]); yield return Talk(R2[3], R2[4]);
            // koobas: munakoor ja kuldne sulg
            yield return Koobas(); Fookus.Lopp("saladus3", no, kokku, oige, pausid, Time.time - t0, 2, 4); palveKaib = false;
            hud.FadeTo = 1; yield return new WaitForSeconds(.7f); Destroy(pa.gameObject); Destroy(salauks); K.enabled = true; K.Teleport(kp, e.Yaw + 180); ruT(true); ru.Teleport(S.Vaba(new Vector2(kp.x + 1.6f, kp.z), .4f, true), e.Yaw + 180); loheSabas = sab; lo.Teleport(On(kp - n0 * 1.8f), 0); if (Ber != null) { Ber.gameObject.SetActive(true); Ber.Teleport(On(kp + n0 * -2.6f)); }
            P("saladus", 3); P("sal_t", G("tahti")); naita = null; Tagasi(); yield return Laeb(); hud.FadeTo = 0;
        }
        IEnumerator Vilgu(RectTransform r) { float t = 0; while (t < .8f && r != null) { t += Time.deltaTime; r.localScale = Vector3.one * (1 + .1f * Mathf.Sin(t * 24) * (1 - t / .8f)); yield return null; } if (r != null) r.localScale = Vector3.one; }
        /// lähim kallas vee punktist: kuiv punkt ja suund vee poolt maa poole
        Vector3 Kallas(Vector3 w, out Vector3 n)
        {
            float bd = 1e9f; var best = w; n = Vector3.forward; for (int a = 0; a < 36; a++) { var u = new Vector3(Mathf.Cos(a * .1745f), 0, Mathf.Sin(a * .1745f)); for (float d = 1; d < 16; d += .5f) { var q = w + u * d; if (S.OnVesi(q)) continue; if (d < bd) { bd = d; best = q; n = u; } break; } }
            best.y = 0; return best;
        }
        /// samblane müüritükk veepiiril väikese ukse ja mustrikividega (kivid süttivad ükshaaval)
        GameObject SalaUks(Vector3 p, Vector3 n)
        {
            float g = Mathf.Max(H(p + n * 1.5f), .6f); var go = Part("salauks", p + n * .3f, U.Yaw(-n), b =>
            {
                b.Box(new Vector3(-2.4f, -.8f, -.2f), new Vector3(2.4f, g + .9f, 1.8f), KC.Kivisein, KC.Kivisein, false, true); for (int i = 0; i < 16; i++) b.Ball(new Vector3(-2.2f + i * .29f, g + .9f + .05f * (i % 3), -.1f + (i % 4) * .4f), new Vector3(.32f, .14f, .3f), 6, i % 2 == 0 ? KC.LehtTume : KC.KlotsRoh);
                for (int i = 0; i < 7; i++) b.Ball(new Vector3(-2.3f + (i % 2) * 4.55f, -.2f + i * .3f, -.24f), new Vector3(.16f, .28f, .1f), 6, KC.LehtTume);
                b.Box(new Vector3(-.75f, -.1f, -.26f), new Vector3(.75f, 1.75f, -.2f), KC.Kai, KC.Kai, false, true); b.Box(new Vector3(-.95f, 1.75f, -.3f), new Vector3(.95f, 2.0f, -.18f), KC.Kai, KC.Kai, false, true);
                for (int i = 0; i < 5; i++) b.Box(new Vector3(-1.85f + (i % 5) * .2f, 1.15f, -.26f), new Vector3(-1.7f + (i % 5) * .2f, 1.3f, -.21f), KC.Aar, KC.Aar, false, true);
            });
            var leng = Part("leng", Vector3.zero, 0, b => { b.Box(new Vector3(0, 0, -.06f), new Vector3(1.4f, 1.7f, .06f), KC.PuitTume, KC.PuitTume, false, true); foreach (var y in new[] { .3f, 1.35f }) b.Box(new Vector3(.02f, y, -.1f), new Vector3(1.3f, y + .09f, -.05f), KC.Must, KC.Must, false, true); b.Cyl(new Vector3(1.15f, .85f, -.1f), .07f, .05f, 8, KC.Must, KC.Must); });
            leng.name = "leng"; leng.transform.SetParent(go.transform, false); leng.transform.localPosition = new Vector3(-.7f, -.05f, -.27f); return go;
        }
        /// ülaltvaate kaart: vesi, kallas, rada täppidena ja punane rist ukse juures
        Texture2D VeeKaart(List<Vector3> tee, Vector3 rist, out Vector3 c, out float r)
        {
            var lo = new Vector2(1e9f, 1e9f); var hi = -lo; foreach (var q in tee) { lo = Vector2.Min(lo, new Vector2(q.x, q.z)); hi = Vector2.Max(hi, new Vector2(q.x, q.z)); } c = new Vector3((lo.x + hi.x) * .5f, 0, (lo.y + hi.y) * .5f); r = Mathf.Max(hi.x - lo.x, hi.y - lo.y) * .5f + 18;
            const int N = 160; var px = new Color[N * N]; var vesi = U.Hex("#7fb0bd"); var maa = U.Hex("#b9c489"); var per = U.Hex("#ead7a8");
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N * 2 - 1, d = Mathf.Sqrt(u * u + v * v); var w = new Vector3(c.x + u * r, 0, c.z + v * r); var col = S.OnVesi(w) ? vesi : maa; col = Color.Lerp(col, per, .25f); if (d > .94f) col = U.Hex("#5b3b20"); col.a = d > 1 ? 0 : 1; px[y * N + x] = col; }
            var C0 = c; float R0 = r; System.Action<Vector3, float, Color> tapp = (w, rr, col) => { float cx = ((w.x - C0.x) / R0 + 1) * .5f * N, cy = ((w.z - C0.z) / R0 + 1) * .5f * N; for (int y = (int)(cy - rr); y <= cy + rr; y++) for (int x = (int)(cx - rr); x <= cx + rr; x++) if (x >= 0 && y >= 0 && x < N && y < N && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= rr * rr) px[y * N + x] = col; };
            float L = 0; for (int i = 0; i + 1 < tee.Count; i++) { var a = tee[i]; var b = tee[i + 1]; float l = (b - a).magnitude; for (float t = 0; t < l; t += 1) { if ((int)((L + t) / 4) % 2 == 0) tapp(Vector3.Lerp(a, b, t / l), 1.3f, U.Hex("#5b3b20")); } L += l; }
            for (int k = -6; k <= 6; k++) { tapp(rist + new Vector3(k, 0, k) * r / 60, 1.8f, U.Hex("#c4261d")); tapp(rist + new Vector3(k, 0, -k) * r / 60, 1.8f, U.Hex("#c4261d")); }
            var t2 = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t2.SetPixels(px); t2.Apply(false); return t2;
        }
        /// mustriga uks: mitu rida kive, üks on puudu; vale kivi → muster vilgub ja kõlab juhis uuesti
        static readonly string[] MUSTER_E = { "🔴", "🔵", "🟡", "🟢", "⭐", "🔺" };
        IEnumerator Muster(GameObject uksGo)
        {
            var R2 = read["S3b"]; int m = Mathf.Clamp(Fookus.Pikkus(2, 4), 2, 4); var tyyp = Fookus.Span < 5 ? new[] { "AB", "AAB", "AB" } : new[] { "AAB", "ABC", "ABB", "AABB" }; GameObject g; var l = Leht("MUSTRIGA UKS", out g); yield return Talk(R2[0]); bool rob = true;
            for (int r = 0; r < m; r++)
            {
                var u = tyyp[(r + Random.Range(0, 2)) % tyyp.Length]; var sym = MUSTER_E.OrderBy(x => Random.value).Take(3).ToList(); int len = u.Length * 2 + (u.Length <= 2 ? 2 : 0); len = Mathf.Min(len, 8); var rida = new List<string>(); for (int i = 0; i < len; i++) rida.Add(sym[u[i % u.Length] - 'A']);
                int puudu = Fookus.Span < 6 ? len - 1 : Random.Range(u.Length, len); var olemas = new List<Image>(); float w = Mathf.Min(170, 1420f / len);
                for (int i = 0; i < len; i++) { var k = OppeUi.Box(l, "kivi" + i, U.Hex("#cfc8b2")); OppeUi.At(k.rectTransform, MID, new Vector2((i - (len - 1) * .5f) * w, 70), new Vector2(w - 14, w - 14)); k.raycastTarget = false; olemas.Add(k); if (i == puudu) { var q = OppeUi.Txt(k.transform, "?", 90, OppeUi.Tint); OppeUi.Place(q.rectTransform, 0, 0, 1, 1); continue; } var im = OppeUi.Raw(k.transform, OppeUi.Emoji(rida[i]), new Vector2(w * .66f, w * .66f)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(w * .66f, w * .66f)); im.raycastTarget = false; }
                var val = new List<string> { rida[puudu] }; foreach (var x in sym.Concat(MUSTER_E)) if (!val.Contains(x) && val.Count < (Fookus.Kergem ? 2 : 3)) val.Add(x); val = val.OrderBy(x => Random.value).ToList(); int pick = -1, proov = 0; var kb = new Plaat[val.Count];
                for (int i = 0; i < val.Count; i++) { int q = i; kb[i] = Kaart(l, "", val[i], new Vector2((i - (val.Count - 1) * .5f) * 260, -230), new Vector2(220, 220), () => pick = q); }
                if (r == 0) yield return Pilt("s3_muster");
                while (true) { pick = -1; yield return Oota(() => pick >= 0, .4f, () => pick = rob ? val.FindIndex(x => x != rida[puudu]) : val.IndexOf(rida[puudu])); rob = false; if (val[pick] == rida[puudu]) break; proov++; StartCoroutine(Raputa(kb[pick].Root)); for (int i = 0; i < len; i++) if (i != puudu) { olemas[i].color = U.Hex("#ffe9a8"); yield return new WaitForSeconds(Auto ? .02f : .3f); olemas[i].color = U.Hex("#cfc8b2"); } yield return Talk(R2[1]); if (proov >= 2) Kuma(kb[val.IndexOf(rida[puudu])], true); }
                Vastus(proov == 0); Sfx.I.Play("chime", .8f, 1 + r * .1f); var uim = OppeUi.Raw(olemas[puudu].transform, OppeUi.Emoji(rida[puudu]), new Vector2(w * .66f, w * .66f)); OppeUi.At(uim.rectTransform, MID, Vector2.zero, new Vector2(w * .66f, w * .66f)); foreach (Transform t in olemas[puudu].transform) if (t.GetComponent<Text>() != null) Destroy(t.gameObject);
                if (uksGo != null) { var kv = Part("tuli", uksGo.transform.position, 0, b => b.Box(new Vector3(-.07f, -.07f, -.04f), new Vector3(.07f, .07f, .04f), KC.Kuld, KC.Kuld, false, true)); kv.transform.position = uksGo.transform.TransformPoint(new Vector3(-1.77f + r * .2f, 1.22f, -.3f)); kv.transform.SetParent(uksGo.transform, true); }
                yield return Talk(Kiida()); yield return new WaitForSeconds(Auto ? .1f : .5f); foreach (var b in kb) Destroy(b.Root.gameObject); foreach (var o in olemas) Destroy(o.gameObject);
            }
            Sulge(g);
        }
        /// väike koobas salaukse taga (nagu kelder: eraldi ruum kõrgel, linn jääb alles)
        IEnumerator Koobas()
        {
            var R3 = read["S3c"]; var ru = hahmud["ruudi"]; hud.FadeTo = 1; yield return new WaitForSeconds(.7f); var o = new Vector3(muurP.x + 30, 320, muurP.z); var kb0 = K.transform.position; var kr0 = K.transform.rotation; var rb0 = ru.gameObject.transform.position;
            var koobas = Part("koobas", o, 0, b =>
            {
                b.Box(new Vector3(-5, -.4f, -1), new Vector3(5, 0, 8), KC.Kai, KC.Kai, false, true); for (int i = 0; i < 40; i++) { float a = i * .37f, z = (i % 7) * .95f; b.Ball(new Vector3(Mathf.Cos(a % 3.1416f) * 4.4f, 3.1f + Mathf.Sin(a % 3.1416f) * .5f - Mathf.Abs(Mathf.Cos(a % 3.1416f)) * 1.6f, z), new Vector3(1.4f, 1.1f, 1.2f), 7, i % 3 == 0 ? KC.Kai : KC.Kivisein); }
                b.Box(new Vector3(-5, 0, 7.8f), new Vector3(5, 4, 8.4f), KC.Kivisein, KC.Kivisein, false, true); b.Box(new Vector3(-5, 3.4f, -1), new Vector3(5, 3.9f, 8.4f), KC.Kivisein, KC.Kivisein, false, true);
                foreach (var x in new[] { -4.6f, 4.6f }) b.Box(new Vector3(x - .4f, 0, -1), new Vector3(x + .4f, 3.6f, 8.4f), KC.Kivisein, KC.Kivisein, false, true);
                for (int i = 0; i < 9; i++) { float a = i * .7f; var c = new Vector3(.4f + Mathf.Cos(a) * 1.1f, .1f, 2.2f + Mathf.Sin(a) * .9f); b.Ball(c, new Vector3(.45f, .12f, .4f), 7, i % 2 == 0 ? KC.Puit : KC.PuitTume); } // pesa jäänused
            });
            var koor = Part("munakoor", o + new Vector3(.4f, .15f, 2.2f), 20, b => { for (int i = 0; i < 7; i++) { float a = i * .9f; var p = new Vector3(Mathf.Cos(a) * .55f, .18f + (i % 2) * .12f, Mathf.Sin(a) * .45f); b.Ball(p, new Vector3(.36f, .22f, .08f), 7, KC.Aar); b.Ball(p + new Vector3(0, .05f, 0), new Vector3(.12f, .07f, .085f), 5, KC.LehtRoosa); } b.Ball(new Vector3(.8f, .35f, -.3f), new Vector3(.6f, .5f, .12f), 8, KC.Aar); });
            var sulg = Part("kuldne_sulg", o + new Vector3(-1.2f, .9f, 2.6f), 0, b => { Lohesaar.Beam(b, new Vector3(0, 0, -.45f), new Vector3(0, 0, .55f), .015f, KC.Kuld); for (int i = 0; i < 9; i++) { float z = -.3f + i * .095f, w = .16f * Mathf.Sin((i + 1) / 10f * Mathf.PI); foreach (var sg in new[] { -1f, 1f }) { b.Tri(new Vector3(0, 0, z), new Vector3(sg * w, 0, z + .14f), new Vector3(0, 0, z + .12f), KC.Kuld); b.Tri(new Vector3(0, 0, z + .12f), new Vector3(sg * w, 0, z + .14f), new Vector3(0, 0, z), KC.Kuld); } } });
            var valgus = new GameObject("sule_valgus").AddComponent<Light>(); valgus.transform.SetParent(sulg.transform, false); valgus.transform.localPosition = Vector3.up * .5f; valgus.range = 7; valgus.intensity = 4; valgus.color = new Color(1, .85f, .45f); valgus.shadows = LightShadows.None;
            var kuma = new GameObject("koopa_kuma").AddComponent<Light>(); kuma.transform.SetParent(koobas.transform, false); kuma.transform.localPosition = new Vector3(0, 2.6f, 5.4f); kuma.range = 9; kuma.intensity = 3; kuma.color = new Color(.75f, .82f, 1);
            K.transform.position = o + new Vector3(-.9f, 0, 5.2f); K.transform.rotation = Quaternion.Euler(0, 170, 0); ru.gameObject.transform.position = o + new Vector3(1.6f, 0, 4.9f); ru.gameObject.transform.rotation = Quaternion.Euler(0, 200, 0); keldris = true;
            var cp = o + new Vector3(.3f, 1.75f, 7.1f); CamRig.I.Shot(q => cp, q => o + new Vector3(-.2f, .55f, 2.4f), 58); yield return new WaitForSeconds(.3f); hud.FadeTo = 0; yield return new WaitForSeconds(.5f); ShotReq = "s3_koobas"; yield return Talk(R3[0]); ru.Anim("Happy"); yield return Talk(R3[1], R3[2]);
            yield return Kuldne("VÕTA SULG"); Sfx.I.Play("chime", 1); var sp = sulg.transform.position; float t = 0; var siht = o + new Vector3(-.4f, 1.6f, 4.6f); while (t < .8f) { t += Time.deltaTime; sulg.transform.position = Vector3.Lerp(sp, siht, U.Smooth(t / .8f)); yield return null; }
            // sulg pöörab end nagu kompassinõel raekoja torni poole
            var rae = S.MajaTipp(50773812); float yaw = U.Yaw(U.Flat(rae - muurP)); t = 0; while (t < (Auto ? .6f : 2.6f)) { t += Time.deltaTime; float k = Mathf.Clamp01(t / 2.2f); sulg.transform.rotation = Quaternion.Euler(0, yaw + Mathf.Sin(t * 7) * 70 * (1 - k), 0); yield return null; } ShotReq = "s3_sulg"; yield return Talk(R3[3], R3[4]);
            hud.FadeTo = 1; yield return new WaitForSeconds(.7f); keldris = false; Destroy(koobas); Destroy(koor); Destroy(sulg); K.transform.position = kb0; K.transform.rotation = kr0; ru.gameObject.transform.position = rb0;
        }

        // ---------- peatükk 4: kellalööja Ken ja tornikell ----------
        IEnumerator Saladus4()
        {
            var R1 = read["S4a"]; var ken = hahmud["ken"]; var ru = hahmud["ruudi"]; float t0 = Time.time; kokku = oige = pausid = 0; palveKaib = true; naita = "ken";
            yield return Mine(kenP, 3.4f, "MINE KELLALÖÖJA KENI JUURDE", R1[0]); yield return Kohtu("ken", "s4_ken"); yield return Talk(R1[0], R1[1], R1[2]);
            // uus rahunemisviis: loeme koos viieni, iga numbriga hingame
            GameObject g; var l = Leht("LOEME VIIENI", out g); var ring = OppeUi.Rt(l, "ring"); OppeUi.At(ring, MID, new Vector2(0, 70), new Vector2(330, 330)); var ra = OppeUi.Ring(ring, "äär", new Color(.47f, .78f, .94f, .9f)); OppeUi.Place(ra.rectTransform, 0, 0, 1, 1); var rs = OppeUi.Ring(ring, "sisu", new Color(.82f, .93f, 1, .85f)); OppeUi.Place(rs.rectTransform, .09f, .09f, .91f, .91f); ra.raycastTarget = rs.raycastTarget = false; ring.localScale = Vector3.one * .5f;
            var nr = new Plaat[5]; int jarg = 0; for (int i = 0; i < 5; i++) { int q = i; nr[i] = Kaart(l, (i + 1).ToString(), null, new Vector2((i - 2) * 250, -270), new Vector2(210, 190), () => { if (q == jarg && !raagib) jarg++; else if (q != jarg) StartCoroutine(Raputa(nr[q].Root)); }, 110); nr[i].Root.gameObject.SetActive(false); }
            yield return Talk(R1[3]); StartCoroutine(Talk(R1[4])); for (int i = 0; i < 5; i++) { nr[i].Root.gameObject.SetActive(true); Sfx.I.Play("tip", .4f, 1 + i * .1f); yield return new WaitForSeconds(Auto ? .1f : .75f); } while (raagib) yield return null; ShotReq = "s4_loe";
            for (int i = 0; i < 5; i++) { Kuma(nr[i], true); yield return Oota(() => jarg > i, .4f, () => jarg = i + 1); Kuma(nr[i], false); Arv(i + 1); var lo = nr[i].Root.GetComponentInChildren<Text>(); if (lo != null) lo.color = OppeUi.KuldTume; yield return Ring(ring, .5f + i * .2f, .7f + i * .2f, Auto ? .15f : 1.1f); }
            yield return Ring(ring, 1.5f, .6f, Auto ? .2f : 2.2f); Sulge(g); ken.Anim("Happy"); yield return Talk(R1[5]);
            // kella sees: sulg hammasrataste vahel, rattad õigetesse kohtadesse
            var R2 = read["S4b"]; yield return KellaSees(R2); var p = palved.Find(x => x.Id == "tornikell"); if (p != null) yield return Tornikell(p, 1, true);
            // kell lööb, vari lendab välja
            var R3 = read["S4c"]; ru.Teleport(S.Vaba(new Vector2(K.transform.position.x + 2, K.transform.position.z + 1), .5f, true), K.Yaw); naita = "ruudi"; var rae = S.MajaTipp(50773812); var kp = K.transform.position; var cp = kp + U.Flat(kp - rae).normalized * 4 + Vector3.up * 1.4f; CamRig.I.Shot(q => cp, q => rae, 52); yield return Talk(R3[0]);
            for (int i = 0; i < 3; i++) { Sfx.I.Play("chime", 1, .5f); yield return new WaitForSeconds(Auto ? .1f : .9f); } yield return Lohe2Varjuga(rae, R3); Fookus.Lopp("saladus4", 5, kokku, oige, pausid, Time.time - t0, 2, 4); palveKaib = false; P("saladus", 4); P("sal_t", G("tahti")); naita = null; Tagasi();
        }
        IEnumerator KellaSees(List<string> R2)
        {
            var ken = hahmud["ken"]; GameObject g; var l = Leht("KELLA SEES", out g); yield return Talk(R2[0]); var r1 = Ratas(l, new Vector2(-470, 40), 280, 12, OppeUi.Kuld); var r2 = Ratas(l, new Vector2(-230, 40), 210, 9, OppeUi.KuldTume);
            var su = OppeUi.Raw(l, OppeUi.Emoji("🪶"), new Vector2(200, 200)); OppeUi.At(su.rectTransform, MID, new Vector2(-350, 40), new Vector2(200, 200)); su.rectTransform.localRotation = Quaternion.Euler(0, 0, 30); su.raycastTarget = true; var st = su.gameObject.AddComponent<KaardiTykk>(); bool sulgAra = false;
            st.Lahti = (tap, p2) => { if ((p2 - new Vector2(-350, 40)).magnitude > 160 || tap) { sulgAra = true; st.Lukus = true; StartCoroutine(Lenda(su.rectTransform, new Vector2(-700, 330))); Sfx.I.Play("chime", .8f); } else su.rectTransform.anchoredPosition = new Vector2(-350, 40); };
            yield return Talk(R2[1]); yield return Talk(R2[2]); yield return Pilt("s4_sulg"); yield return Oota(() => sulgAra, .4f, () => st.Lahti(true, Vector2.zero)); StartCoroutine(Keeruta(r1, r2));
            // lahtised rattad: suur, keskmine, väike → pesa sama suurusega
            int m = Mathf.Clamp(Fookus.Pikkus(2, 3), 2, 3); var mo = new[] { 250f, 190f, 140f }; var pesad = new[] { new Vector2(10, 40), new Vector2(210, 40), new Vector2(360, 150) }; var poolt = new List<KaardiTykk>(); int paigas = 0, vale = 0;
            for (int i = 0; i < m; i++) { var pe = OppeUi.Ring(l, "pesa" + i, new Color(.42f, .28f, .15f, .22f)); pe.raycastTarget = false; OppeUi.At(pe.rectTransform, MID, pesad[i], new Vector2(mo[i], mo[i])); }
            var kohad = Enumerable.Range(0, m).OrderBy(x => Random.value).ToList(); for (int i = 0; i < m; i++)
            {
                int q = i; var ra = Ratas(l, new Vector2(-300 + kohad[i] * 300, -270), mo[i], 12 - i * 2, i == 1 ? OppeUi.KuldTume : OppeUi.Kuld); var t = ra.gameObject.AddComponent<KaardiTykk>(); var alg = ra.anchoredPosition; poolt.Add(t);
                t.Lahti = (tap, p2) => { if (t.Lukus) return; int j = -1; float bd = 120; for (int k = 0; k < m; k++) { float d = (pesad[k] - p2).magnitude; if (d < bd) { bd = d; j = k; } } if (j == q) { t.Lukus = true; ra.anchoredPosition = pesad[q]; paigas++; kokku++; oige++; Sfx.I.Play("chime", .8f, 1 + paigas * .06f); StartCoroutine(Pooralda(ra, q % 2 == 0 ? -40 : 40)); } else { if (j >= 0) { vale++; kokku++; Sfx.I.Play("tip", .5f, .7f); if (!raagib) StartCoroutine(Talk(R2[2])); } StartCoroutine(Lenda(ra, alg)); } };
            }
            int ri = 0; yield return Oota(() => paigas >= m, .4f, () => { while (ri < m && poolt[ri].Lukus) ri++; if (ri < m) poolt[ri].Lahti(false, ri == 0 && vale == 0 && m > 1 ? pesad[1] : pesad[ri]); }); ShotReq = "s4_rattad"; yield return new WaitForSeconds(Auto ? .2f : .8f); Sulge(g); ken.Anim("Happy"); yield return Talk(R2[3]);
        }
        IEnumerator Pooralda(RectTransform r, float kiirus) { while (r != null) { r.localRotation = Quaternion.Euler(0, 0, Time.time * kiirus); yield return null; } }
        /// suur kuldne lohe-ema lendab raekoja katuselt välja ja linnuse torni poole (aeglane ja ilus)
        IEnumerator Lohe2Varjuga(Vector3 rae, List<string> R3)
        {
            var glb = Glb.Load("lohe_ajutine"); var ema = glb != null ? Critter.Make(glb, transform, "lohe_ema", 10f, null, rae, 0) : null; Transform et = ema != null ? ema.transform : Part("lohe_ema", rae, 0, b => b.Ball(Vector3.zero, new Vector3(1.6f, 1.2f, 3), 10, KC.Kuld)).transform; if (ema != null) { ema.enabled = false; if (ema.A != null && ema.A.Len("Fly") > 0) ema.A.Play("Fly", .2f, true, .6f); }
            var torn = S.TorniTuli + Vector3.up * 8; var kp = K.transform.position; var a = rae + Vector3.up * 1.5f; var b2 = rae + Vector3.up * 11 + U.Flat(torn - rae).normalized * 16; var c = torn + Vector3.up * 6; float t = 0, T = Auto ? 4 : 11; var lo = hahmud["lohe"]; lo.Face(rae); lo.Anim("Happy"); Sfx.I.Play("plumps", .9f, .5f);
            StartCoroutine(Talk(R3[1])); bool ru1 = false, k1 = false; while (t < T)
            {
                t += Time.deltaTime; float k = t / T; var p = k < .3f ? Vector3.Lerp(a, b2, U.Smooth(k / .3f)) : Vector3.Lerp(b2, c, U.Smooth((k - .3f) / .7f)); var d = k < .3f ? (b2 - a) : (c - b2); et.position = p + Vector3.up * Mathf.Sin(t * 2.2f) * .6f; et.rotation = Quaternion.LookRotation(U.Flat(d).normalized) * Quaternion.Euler(-8, 0, Mathf.Sin(t * 1.1f) * 8);
                var cp = kp + U.Flat(kp - p).normalized * 3f + Vector3.up * 2.6f; CamRig.I.Shot(q => cp, q => et.position, 44); if (k > .18f && !ru1 && !raagib) { ru1 = true; ShotReq = "s4_vari"; StartCoroutine(Talk(R3[2])); } if (k > .5f && ru1 && !k1 && !raagib) { k1 = true; StartCoroutine(Talk(R3[3])); } yield return null;
            }
            while (raagib) yield return null; Destroy(et.gameObject); yield return Kohtu("ken"); yield return Talk(R3[4], R3[5]);
        }

        // ---------- peatükk 5: lohega torni tippu, lohe-ema kiri, igatsus ----------
        IEnumerator Saladus5()
        {
            var R1 = read["S5a"]; var ku = hahmud["kustav"]; var lo = hahmud["lohe"]; float t0 = Time.time; kokku = oige = pausid = 0; palveKaib = true;
            yield return Mine(kustavP, 3.4f, "MINE LINNUSE JUURDE", R1[0]); yield return Kohtu("kustav", "s5_kustav"); yield return Talk(R1[0]); yield return Talk(R1[1]); yield return Kuldne("HOIA KÕVASTI");
            // pesa torni akna ees: puitrõdu, pesa okstest ja sulgedest
            var tl = S.TorniTuli; var valja = U.Flat(Vector3.Cross(Vector3.up, new Vector3(-.525f, 0, -.8511f))).normalized; if (Vector3.Dot(valja, U.Flat(tl - kustavP)) < 0) valja = -valja; var pp = tl + valja * 2.4f + Vector3.down * 1.3f;
            var rodu = Part("lohepesa", pp, U.Yaw(valja), b =>
            {
                b.Box(new Vector3(-2.4f, -.25f, -2.2f), new Vector3(2.4f, 0, 2.4f), KC.Puit, KC.PuitTume, false, true); foreach (var x in new[] { -2.3f, 2.3f }) Lohesaar.Beam(b, new Vector3(x, -.2f, -2.1f), new Vector3(x, -2.6f, -2.3f), .1f, KC.PuitTume);
                for (int i = 0; i < 26; i++) { float a = i * .2417f; b.Ball(new Vector3(Mathf.Cos(a) * 1.15f, .2f + (i % 3) * .07f, .4f + Mathf.Sin(a) * 1.05f), new Vector3(.38f, .16f, .34f), 6, i % 2 == 0 ? KC.Puit : KC.PuitTume); } b.Cyl(new Vector3(0, .05f, .4f), 1, .12f, 14, KC.LillKollane, KC.LillKollane);
                for (int i = 0; i < 6; i++) b.Ball(new Vector3(-.7f + i * .28f, .3f, -.2f + (i % 2) * 1.2f), new Vector3(.22f, .04f, .08f), 5, KC.Kuld); b.Box(new Vector3(.25f, .2f, .2f), new Vector3(.75f, .23f, .6f), KC.Aar, KC.Aar, false, true);
            });
            bool sab = loheSabas; loheSabas = false; var lt = lo.gameObject.transform; var ls0 = lt.localScale; if (lo.C != null) lo.C.enabled = false; else lo.L.enabled = false; K.enabled = false; if (Ber != null) Ber.gameObject.SetActive(false);
            var a0 = On(kustavP + U.Flat(tl - kustavP).normalized * 4); var ylal = pp + Vector3.up * .2f; lt.localScale = ls0 * 6f; lt.position = a0; yield return Talk(R1[2]);
            int vaja = Mathf.Clamp(Fookus.Pikkus(3, 6), 3, 6), lehv = 0; float korgus = 0, aeg = 0; bool vaj = false; var nupp = Suur((RectTransform)hud.Play, "LEHVITA TIIBU", Vector2.zero, new Vector2(560, 170), () => vaj = true); OppeUi.At(nupp.Root, new Vector2(.5f, 0), new Vector2(0, 170), new Vector2(560, 170)); ShotReq = "s5_lend";
            while (korgus < .999f)
            {
                float dt = Time.deltaTime; aeg += dt; if (vaj || Auto && aeg > .35f) { vaj = false; aeg = 0; lehv++; Arv(lehv); Sfx.I.Play("plumps", .6f, .8f + lehv * .05f); } float siht = Mathf.Clamp01(lehv / (float)vaja); korgus = Mathf.MoveTowards(korgus, siht, dt * .35f);
                var p = Vector3.Lerp(a0, ylal, U.Smooth(korgus)) + Vector3.up * (Mathf.Sin(korgus * Mathf.PI) * 4); lt.position = p + Vector3.up * Mathf.Sin(Time.time * 6) * .12f; lt.rotation = Quaternion.LookRotation(U.Flat(ylal - a0).normalized) * Quaternion.Euler(-12 * (1 - korgus), 0, 0); K.transform.position = lt.position + lt.rotation * new Vector3(0, 3.2f, -.4f); K.transform.rotation = lt.rotation;
                var cp = p - U.Flat(ylal - a0).normalized * 9 + Vector3.Cross(Vector3.up, U.Flat(ylal - a0).normalized) * 5 + Vector3.up * 2.5f; CamRig.I.Shot(q => cp, q => lt.position + Vector3.up * 1.5f, 58); yield return null;
            }
            Destroy(nupp.Root.gameObject); lt.localScale = ls0; K.Teleport(ylal + valja * -.6f, U.Yaw(valja)); lo.Teleport(ylal + valja * 1.2f + Vector3.Cross(Vector3.up, valja) * 1.2f, U.Yaw(valja)); lt.position = ylal + valja * 1.2f + Vector3.Cross(Vector3.up, valja) * 1.2f;
            var R2 = read["S5b"]; var vaade = ylal + valja * 5.2f + Vector3.Cross(Vector3.up, valja) * 2.6f + Vector3.up * 1.5f; CamRig.I.Shot(q => vaade, q => ylal + valja * .3f + Vector3.up * .9f, 54); yield return new WaitForSeconds(.4f); ShotReq = "s5_pesa"; yield return Talk(R2[0], R2[1]); yield return EmaKiri(R2);
            // igatsus: lohe vaatab merele, laps kallistab
            var R3 = read["S5c"]; lo.Face(ylal + valja * 30); yield return Talk(R3[0]); yield return Talk(R3[1]); yield return Kuldne("KALLISTA LOHET"); Sfx.I.Play("chime", .8f, .9f); StartCoroutine(Sydamed()); lo.Anim("Happy"); ShotReq = "s5_kallistus"; yield return Talk(R3[2]);
            hud.FadeTo = 1; yield return new WaitForSeconds(.7f); Destroy(rodu); if (lo.C != null) lo.C.enabled = true; else lo.L.enabled = true; K.enabled = true; var kk = S.Vaba(new Vector2(kustavP.x + 2.6f, kustavP.z + 1.5f), .5f, true); K.Teleport(kk, U.Yaw(kustavP - kk)); lo.Teleport(On(kk + Vector3.left * 1.6f), 0); if (Ber != null) { Ber.gameObject.SetActive(true); Ber.Teleport(On(kk + Vector3.right * 1.8f)); } loheSabas = sab; Tagasi(); yield return Laeb(); hud.FadeTo = 0;
            yield return Kohtu("kustav"); ku.Anim("Wave"); yield return Talk(R3[3]); StartCoroutine(Konfetid(K.transform.position + Vector3.up * 2)); yield return Talk(R3[4]); Fookus.Lopp("saladus5", 3, kokku, oige, pausid, Time.time - t0, 2, 5); palveKaib = false; P("saladus", 5); P("retked", 1); P("sal_t", G("tahti")); Tagasi();
        }
        IEnumerator Sydamed() { var r = (RectTransform)hud.Play; for (int i = 0; i < 7; i++) { var h = OppeUi.Raw(r, OppeUi.Emoji("❤️"), new Vector2(110, 110)); h.raycastTarget = false; StartCoroutine(Hoju(h.rectTransform, new Vector2((i - 3) * 120 + Random.Range(-30, 30), -120))); yield return new WaitForSeconds(.15f); } }
        IEnumerator Hoju(RectTransform r, Vector2 p) { float t = 0; while (t < 1.8f && r != null) { t += Time.deltaTime; OppeUi.At(r, MID, p + new Vector2(Mathf.Sin(t * 4) * 20, t * 220), Vector2.one * (110 * (1 - t / 3))); yield return null; } if (r != null) Destroy(r.gameObject); }
        /// lohe-ema kiri: rida loetakse ette, puuduva sõna leiab laps ise (sõnu keskendumise järgi 2–5)
        static readonly string[] KIRI_SONAD = { "POEG", "MUNA", "EMA", "ABRUKA", "KÜLLA", "ÖÖL" }; static readonly string[] KIRI_SEGA = { "KASS", "PÄIKE", "LAEV", "PUU", "KOER", "SAI", "TORN", "KALA" };
        IEnumerator EmaKiri(List<string> R2)
        {
            var read3 = new[] { R2[2], R2[3], R2[4] }; int nb = Mathf.Clamp(Fookus.Pikkus(2, 5), 2, 5); var lynk = new HashSet<string>(KIRI_SONAD.Take(nb)); GameObject g; var l = Leht("LOHE-EMA KIRI", out g); var kiri = OppeUi.Box(l, "kiri", U.Hex("#fff7e4")); OppeUi.At(kiri.rectTransform, MID, new Vector2(0, 60), new Vector2(1380, 400)); kiri.raycastTarget = false; var rid = new Text[3]; bool rob = true;
            for (int i = 0; i < 3; i++) { rid[i] = OppeUi.Txt(kiri.transform, "", 50, OppeUi.Tint); OppeUi.At(rid[i].rectTransform, MID, new Vector2(0, 120 - i * 120), new Vector2(1340, 110)); }
            System.Func<string, List<string>, string> naita2 = (s, puudu) => string.Join(" ", s.ToUpperInvariant().Split(' ').Select(w => { var puhas = w.Trim('.', ',', '!', '?'); return puudu.Contains(puhas) ? w.Replace(puhas, new string('_', Mathf.Max(3, puhas.Length))) : w; }).ToArray());
            for (int i = 0; i < 3; i++)
            {
                var sonad = read3[i].ToUpperInvariant().Split(' ').Select(w => w.Trim('.', ',', '!', '?')).ToList(); var puudu = sonad.Where(w => lynk.Contains(w)).ToList(); rid[i].text = naita2(read3[i], puudu); if (i == 0) yield return Pilt("s5_kiri"); yield return Talk(read3[i]);
                while (puudu.Count > 0)
                {
                    var oige3 = puudu[0]; var val = new List<string> { oige3 }; foreach (var x in KIRI_SEGA.OrderBy(x => Random.value)) if (val.Count < (Fookus.Kergem ? 2 : 3)) val.Add(x); val = val.OrderBy(x => Random.value).ToList(); int pick = -1, proov = 0; var kb = new Plaat[val.Count];
                    for (int k = 0; k < val.Count; k++) { int q = k; kb[k] = Kaart(l, val[k], null, new Vector2((k - (val.Count - 1) * .5f) * 380, -300), new Vector2(340, 150), () => pick = q, 64); }
                    while (true) { pick = -1; yield return Oota(() => pick >= 0, .4f, () => pick = rob ? val.FindIndex(x => x != oige3) : val.IndexOf(oige3)); rob = false; if (val[pick] == oige3) break; proov++; StartCoroutine(Raputa(kb[pick].Root)); yield return Talk(read3[i]); if (proov >= 2) Kuma(kb[val.IndexOf(oige3)], true); }
                    Vastus(proov == 0); Sfx.I.Play("chime", .8f); puudu.RemoveAt(0); rid[i].text = naita2(read3[i], puudu); foreach (var b in kb) Destroy(b.Root.gameObject); yield return new WaitForSeconds(Auto ? .05f : .3f);
                }
            }
            yield return Talk(Kiida()); bool ok = false; Suur(l, "EDASI", new Vector2(0, -320), new Vector2(420, 130), () => ok = true); yield return Oota(() => ok, .4f, () => ok = true); Sulge(g);
        }
    }
}
