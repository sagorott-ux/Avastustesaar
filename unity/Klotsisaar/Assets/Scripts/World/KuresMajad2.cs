// KuresMajad2.cs – 03.12 (O-295): kaasaegsete majade fassaadid ja väikesed lisad Commonsi fotode järgi:
// Saaremaa Gümnaasium (063), jahisadama maja (018), bussijaam (023), Veski väravamaja (commons/img/049), metodisti kiriku aed sirelitega (038).
using UnityEngine;
using System.Collections.Generic;

namespace Klotsi
{
    public partial class Kures
    {
        const long SADAMAM = 50779361, SADAMAV = 226411404, VVARAV = 228912013;
        static readonly Color32 TKLAAS = new Color32(24, 30, 36, 255);
        static bool Moodne(long id) => id == GYM || id == SADAMAM || id == SADAMAV || id == PAASTE || id == BUSSIJ;
        /// koht, kuhu puu ei tohi tulla (kõlakoja lava ja esine, bussijaama õu)
        static readonly Vector2[] BUSS_ASF = VV(533, 211.5f, 549, 216.5f, 566, 222, 549, 280, 513, 269.5f);
        static readonly Vector2[] PAASTE_ASF = VV(575.5f, 239, 576.5f, 222, 575.5f, 207, 590, 204, 602, 208, 612, 215, 632, 217, 639, 223, 632, 226, 628, 237, 622, 243.5f, 611, 240.5f, 584.5f, 228.5f, 578, 243);
        static bool PuuKeeld(float x, float z)
        {
            if ((x + 16.5f) * (x + 16.5f) + (z + .5f) * (z + .5f) < 4) return true; // O-321: kõrgusmudeli „14 m kuusk“ jõulukuuse kõrval (webcamil ja suvefotodel seal kuuske pole)
            float dx = x + 382.6f, dz = z + 371.6f, u = dx * .9899f - dz * .142f, v = dx * .142f + dz * .9899f; if (u > -7.5f && u < 9.5f && v > -10 && v < 7) return true; // v = sügavus lava taha
            return x > 500 && x < 645 && (InPoly(BUSS_ASF, x, z) || InPoly(PAASTE_ASF, x, z));
        }
        /// seina värv ja materjal seina asukoha järgi
        void IlmeSein(Hoone h, List<Vector3> pts, Vector3 mid, float g, Stiil st, ref KC wk, ref Color32 wc)
        {
            float py = 1e9f, Lx = 0; foreach (var q in pts) { py = Mathf.Min(py, q.y); Lx = Mathf.Max(Lx, new Vector2(q.x - pts[0].x, q.z - pts[0].z).magnitude); }
            if (h.id == PAASTE) { wc = PaasteVarv(mid, py, g, st.sein); wk = mid.x > 624.5f || py > g + 4.6f ? KC.Krohv6 : KC.LaudValge; }
            else if (h.id == GYM) { wk = KC.Krohv6; wc = Lx > 22 ? Lin(new Color32(64, 48, 36, 255)) : new Color32(20, 21, 23, 255); }
            else if (h.id == BUSSIJ) { bool yl = py > g + 2.8f; wk = yl ? KC.Krohv6 : KC.LaudValge; wc = yl ? Lin(new Color32(232, 176, 148, 255)) : st.sein; }
        }
        static void Aknariba(MB mb, Vector3 p, Vector3 d, Vector3 n, float w, float y0, float y1, int osi, Color32 raam)
        {
            MKast(mb, p, d, n, w, y0, y1, .04f, raam); for (int i = 0; i < osi; i++) MKast(mb, p + d * ((i + .5f) / osi - .5f) * w, d, n, w / osi - .09f, y0 + .07f, y1 - .07f, .055f, TKLAAS);
        }
        void MoodneSein(MB mb, Hoone h, Vector3 A, Vector3 d, Vector3 n, float L, float y0, float eave, int seed)
        {
            var A0 = new Vector3(A.x, 0, A.z); float H = eave - y0; float gy = Mathf.Max(Hb(A.x + n.x, A.z + n.z), .3f); bool yl = y0 > gy + 2.8f; if (L < 1.6f) return;
            if (h.id == GYM)
            {
                if (L > 22)
                {   // pruunid püstised puitribid ebakorrapäraste tumedate akendega, korruste vahel must vöö
                    int kr = Mathf.Max(1, Mathf.RoundToInt(H / 3.9f)); float kh = H / kr; int m = Mathf.FloorToInt(L / .42f); var pa = Lin(new Color32(170, 134, 98, 255)); var pb = Lin(new Color32(144, 110, 78, 255));
                    for (int k = 0; k < kr; k++)
                    {
                        float a = y0 + k * kh + .35f, b = y0 + (k + 1) * kh - .2f; int i = 0;
                        while (i < m)
                        {
                            bool ak = Hs(seed + k * 91, i) < .4f; int w = ak ? 3 + (int)(Hs(seed + k * 37, i) * 3) : 2 + (int)(Hs(seed + k * 53, i) * 5); w = Mathf.Min(w, m - i); float u0 = (i + .5f) * L / m;
                            if (ak && w >= 2) { float uc = (i + w * .5f) * L / m, ww = w * L / m - .12f; MKast(mb, A0 + d * uc, d, n, ww, a, b, .02f, new Color32(40, 42, 44, 255)); int os = w > 3 ? 2 : 1; for (int q = 0; q < os; q++) MKast(mb, A0 + d * (uc + ((q + .5f) / os - .5f) * ww), d, n, ww / os - .1f, a + .08f, b - .08f, .05f, TKLAAS); }
                            else for (int q = 0; q < w; q++) { var p = A0 + d * (u0 + q * L / m) + n * .1f; var x = d * .1f; var c = Hs(seed + k, i + q) < .5f ? pa : pb; Vector3 Y3(float y) => Vector3.up * y; mb.Quad(p - x + Y3(a - .2f), p + x + Y3(a - .2f), p + x + Y3(b + .1f), p - x + Y3(b + .1f), n, KC.Krohv6, c); mb.Quad(p + x + Y3(a - .2f), p + x - n * .1f + Y3(a - .2f), p + x - n * .1f + Y3(b + .1f), p + x + Y3(b + .1f), d, KC.Krohv6, pb); mb.Quad(p - x - n * .1f + Y3(a - .2f), p - x + Y3(a - .2f), p - x + Y3(b + .1f), p - x - n * .1f + Y3(b + .1f), -d, KC.Krohv6, pb); }
                            i += w;
                        }
                        MKast(mb, A0 + d * L * .5f, d, n, L, y0 + (k + 1) * kh - .22f, y0 + (k + 1) * kh, .12f, new Color32(26, 27, 29, 255));
                    }
                    return;
                }
                if (L > 10 && A.z < 420)
                {   // otsasein: suur klaas ja kuldne nimi (foto 063)
                    var p = A0 + d * L * .68f; MKast(mb, p, d, n, 5.4f, y0 + .1f, y0 + Mathf.Min(6.8f, H - .5f), .03f, new Color32(52, 56, 60, 255)); for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) MKast(mb, p + d * (i - 1.5f) * 1.33f, d, n, 1.24f, y0 + .18f + j * 2.15f, y0 + 2.2f + j * 2.15f, .05f, TKLAAS);
                    Kiri(mb, "SAAREMAA GÜMNAASIUM", A0 + d * L * .27f + n * .08f + Vector3.up * (y0 + Mathf.Min(5.2f, H * .7f)), n, .6f, new Color32(214, 178, 70, 255)); return;
                }
                if (L > 5) { var p = A0 + d * L * .5f; MKast(mb, p, d, n, 1.6f, y0 + .1f, y0 + 2.5f, .05f, TKLAAS); } return;
            }
            if (h.id == SADAMAM || h.id == SADAMAV)
            {   // all lai klaasrida, üleval ruudukujulised tumedad aknad; punane vöö ja nimi mere pool
                var ra = new Color32(120, 124, 128, 255); if (L < 4) return; int m = Mathf.Max(1, Mathf.FloorToInt((L - 1) / 2.3f)); if (L > 10) Aknariba(mb, A0 + d * L * .5f, d, n, m * 2.3f - .2f, y0 + .55f, y0 + 2.6f, m, ra); else for (int i = 0; i < m; i++) if ((i & 1) == 0) Aknariba(mb, A0 + d * (L * .5f + (i - (m - 1) * .5f) * 2.3f), d, n, 1.5f, y0 + .8f, y0 + 2.4f, 1, ra);
                if (H > 5) { for (int i = 0; i < m; i += 2) Aknariba(mb, A0 + d * (L * .5f + (i - (m - 1) * .5f) * 2.3f), d, n, 1.2f, y0 + 3.9f, y0 + 5.2f, 1, ra); if (L > 15 && h.id == SADAMAM) { var p = A0 + d * L * .22f; MKast(mb, p, d, n, 6.2f, y0 + 2.75f, y0 + 3.6f, .12f, Lin(new Color32(160, 34, 32, 255))); Kiri(mb, "KURESSAARE SADAM", p + n * .16f + Vector3.up * (y0 + 5.45f), n, .5f, new Color32(232, 232, 230, 255)); } }
                return;
            }
            if (h.id == BUSSIJ)
            {
                var va = new Color32(206, 204, 198, 255); if (yl) { if (L > 7 && H > 1.8f) { int m = Mathf.FloorToInt(L / 3.1f); for (int i = 0; i < m; i++) { var p = A0 + d * (L * (i + .5f) / m); Aknariba(mb, p, d, n, 2.3f, y0 + .7f, Mathf.Min(y0 + 2.2f, eave - .3f), 2, va); } MKast(mb, A0 + d * L * .5f, d, n, L, eave - .18f, eave, .1f, va); } return; }
                if (L > 40 && n.x > .6f) { int m = Mathf.FloorToInt(L / 5.2f); for (int i = 0; i < m; i++) { var p = A0 + d * (L * (i + .5f) / m); if (i % 3 == 1) { MKast(mb, p, d, n, 1.9f, y0, y0 + 2.4f, .05f, va); MKast(mb, p, d, n, 1.7f, y0 + .08f, y0 + 2.3f, .07f, TKLAAS); } else Aknariba(mb, p, d, n, 3.3f, y0 + .8f, y0 + 2.5f, 3, va); } return; }
                if (L > 4) for (float u = 1.2f; u < L - .8f; u += 1.25f) { if (Hs(seed, (int)(u / 6)) < .55f) MKast(mb, A0 + d * u, d, n, .34f, y0 + 1.1f, y0 + 2.5f, .03f, TKLAAS); else if ((int)(u / 1.25f) % 3 == 1) Aknariba(mb, A0 + d * u, d, n, 1.9f, y0 + 1f, y0 + 2.5f, 2, va); }
                if (H < 9) MKast(mb, A0 + d * L * .5f, d, n, L + .3f, eave - .55f, eave, .16f, va);
            }
        }
        const long RAAMAT = 50779930;
        /// keskraamatukogu klaassein betoonribidega (Commonsi foto „Saare Maakonna Keskraamatukogu 2019“)
        static void RaamatuSein(MB mb, Vector3 A, Vector3 d, Vector3 n, float L, float y0, float eave)
        {
            var A0 = new Vector3(A.x, 0, A.z); int m = Mathf.Max(1, Mathf.RoundToInt(L / 3.1f)); float s = L / m, ym = y0 + (eave - y0) * .47f; var be = Lin(new Color32(176, 172, 164, 255)); var ra = new Color32(120, 122, 122, 255);
            MKast(mb, A0 + d * L * .5f, d, n, L, y0 + .05f, eave - .1f, .02f, new Color32(70, 74, 76, 255));
            for (int i = 0; i < m; i++)
            {
                var p = A0 + d * (i + .5f) * s; for (int q = 0; q < 3; q++) { var r = p + d * (q - 1) * (s - .4f) / 3; float w = (s - .4f) / 3 - .07f; MKast(mb, r, d, n, w, y0 + .12f, y0 + 2.7f, .05f, TKLAAS); MKast(mb, r, d, n, w, y0 + 2.76f, ym - .22f, .05f, TKLAAS); MKast(mb, r, d, n, w, ym + .24f, eave - .85f, .05f, TKLAAS); }
                MKast(mb, p, d, n, s - .3f, ym - .18f, ym + .2f, .1f, be);
            }
            for (int i = 0; i <= m; i++) MKast(mb, A0 + d * Mathf.Clamp(i * s, .18f, L - .18f), d, n, .34f, y0, eave, .55f, be); MKast(mb, A0 + d * L * .5f, d, n, L, y0, y0 + .1f, .12f, ra);
        }
        /// lai valge räästas raamatukogu nurgal, nurgapost
        static void RaamatuRaastas(MB mb, float g)
        {
            var u = new Vector3(.8059f, 0, .5921f); var v = new Vector3(u.z, 0, -u.x); var k = new Vector3(53.4f, 0, 9.42f); var va = Lin(new Color32(206, 203, 196, 255)); const float a = 46.2f, b = 31f, y = 8.15f, e = 1.5f;
            mb.OBox(k + u * (a * .5f - e * .5f) - v * e * .5f, u, (a + e) * .5f, e * .5f, g + y, g + y + .8f, KC.Krohv6, va); mb.OBox(k + v * b * .5f - u * e * .5f, v, b * .5f, e * .5f, g + y, g + y + .797f, KC.Krohv6, va);
            mb.OBox(k - u * (e - .25f) - v * (e - .25f), u, .17f, .17f, g, g + y, KC.Krohv6, va);
        }
        /// Suure Tõllu käsi (Thule koja hoov, 3,6 m): käsivars tuleb ülalt, peopesa on pikali ja ootab (Commonsi foto)
        void TolluKasi(MB mb, Vector3 c, float an)
        {
            float g = c.y; var f = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)); var s = Vector3.Cross(Vector3.up, f); var ih = Lin(new Color32(206, 168, 112, 255)); var tu = Lin(new Color32(176, 138, 88, 255)); var must = new Color32(20, 19, 18, 255);
            mb.OBox(c + f * .35f, f, 1.45f, .95f, g, g + .3f, KC.Krohv6, must); mb.OBox(c + f * .35f, f, 1.4f, .9f, g + .3f, g + .32f, KC.Puit, tu, 1.2f); Vector3 Y(float y) => Vector3.up * y;
            void Luli(Vector3 a, Vector3 b, float r0, float r1, int n, Color32 col) { for (int i = 0; i <= n; i++) { float t = i / (float)n, r = Mathf.Lerp(r0, r1, t); mb.Ball(Vector3.Lerp(a, b, t), new Vector3(r, r, r), 8, KC.Krohv6, col); } }
            Luli(c - f * 1.25f + Y(3.55f), c - f * .55f + Y(1.25f), .36f, .42f, 7, ih); Luli(c - f * .55f + Y(1.2f), c + f * .05f + Y(.72f), .42f, .4f, 3, ih); // käsivars tuleb ülevalt tagant viltu alla foreach (var q in new[] { -.3f, 0, .3f }) Luli(c + s * q + Y(.7f), c + f * .62f + s * q * 1.15f + Y(.6f), .34f, .28f, 2, ih);
            for (int i = 0; i < 4; i++) { var p = c + f * (.7f + (i == 0 || i == 3 ? 0 : .08f)) + s * (i - 1.5f) * .36f + Y(.6f); Luli(p, p + f * .5f + Y(-.08f), .2f, .18f, 3, ih); Luli(p + f * .5f + Y(-.06f), p + f * .82f + Y(.14f), .18f, .15f, 2, ih); mb.Ball(p + f * .9f + Y(.2f), new Vector3(.11f, .1f, .11f), 6, KC.Krohv6, tu); }
            var pk = c - f * .2f + s * .48f + Y(1f); Luli(pk, pk + f * .42f + s * .16f + Y(-.08f), .24f, .2f, 3, ih); Luli(pk + f * .42f + s * .16f + Y(-.08f), pk + f * .82f + s * .04f + Y(-.02f), .2f, .15f, 3, ih);
        }
        /// oranž postkast sinise kaanega sinisel jalal (Commonsi foto „Oranž kirjakast“)
        void Postkast(MB mb, Vector3 c, float an)
        {
            float g = c.y; var d = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)); var n = Vector3.Cross(Vector3.up, d); var or = Lin(new Color32(246, 120, 64, 255)); var si = Lin(new Color32(40, 62, 160, 255));
            mb.OBox(c, d, .05f, .05f, g, g + .75f, KC.Krohv6, si); mb.OBox(c, d, .24f, .2f, g + .72f, g + 1.36f, KC.Krohv6, or); mb.OBox(c, d, .26f, .22f, g + 1.36f, g + 1.47f, KC.Krohv6, si);
            MKast(mb, c + n * .2f, d, n, .3f, g + .8f, g + 1.24f, .015f, Lin(new Color32(232, 104, 52, 255))); MKast(mb, c + n * .2f, d, n, .34f, g + 1.27f, g + 1.3f, .02f, new Color32(30, 20, 16, 255)); MKast(mb, c + n * .2f, d, n, .12f, g + 1.02f, g + 1.12f, .025f, si);
        }
        /// Saaremaa Veski väravamaja: valge kahekorruseline, tume telkkatus, ees puitpostidel varikatus
        void VeskiVarav(MB mb, Hoone h, float g, bool far)
        {
            var u = new Vector3(.548f, 0, .837f); var w = new Vector3(.8375f, 0, -.546f); var n = -w; var c = new Vector3(208.18f, 0, -85.53f) + u * 3.63f + w * 2.75f; const float A = 3.63f, B = 2.75f, H = 4.9f; var va = new Color32(206, 206, 200, 255); var ka = Lin(new Color32(58, 60, 66, 255)); var mu = new Color32(26, 25, 24, 255);
            h.eave = g + H; h.top = g + 7.2f; mb.OBox(c, u, A, B, g - .4f, g + H, KC.Krohv6, va, far ? 0 : 3); Vector3 P(float a, float b, float y) => c + u * a + w * b + Vector3.up * (g + y); const float e = .5f, T = H + 2.1f, r = A - B;
            Plekk(mb, P(-A - e, -B - e, H - .1f), P(A + e, -B - e, H - .1f), P(r, 0, T), P(-r, 0, T), 0, 3, far, ka); Plekk(mb, P(A + e, B + e, H - .1f), P(-A - e, B + e, H - .1f), P(-r, 0, T), P(r, 0, T), 0, 4, far, ka); Plekk(mb, P(A + e, -B - e, H - .1f), P(A + e, B + e, H - .1f), P(r, 0, T), P(r, 0, T), 0, 5, far, ka); Plekk(mb, P(-A - e, B + e, H - .1f), P(-A - e, -B - e, H - .1f), P(-r, 0, T), P(-r, 0, T), 0, 6, far, ka);
            var c2 = new Vector3(217.6f, 0, -81.6f); mb.OBox(c2, u, 1.7f, 1.6f, g - .4f, g + 2.5f, KC.Krohv6, va); mb.OBox(c2, u, 1.95f, 1.85f, g + 2.5f, g + 2.68f, KC.Krohv6, ka); if (far) return;
            Plekk(mb, P(-A - .3f, -B - 1.75f, 2.35f), P(A + .3f, -B - 1.75f, 2.35f), P(A + .3f, -B, 3.1f), P(-A - .3f, -B, 3.1f), 0, 7, false, ka); { var a = P(-A - .3f, -B - 1.75f, 2.31f); var b = P(A + .3f, -B - 1.75f, 2.31f); mb.Quad(b, a, P(-A - .3f, -B, 3.06f), P(A + .3f, -B, 3.06f), Vector3.down, KC.LaudValge, Lin(new Color32(96, 84, 72, 255)), 1.6f); }
            for (int i = 0; i < 4; i++) { var q = P(-A + .2f + i * (2 * A - .4f) / 3, -B - 1.6f, 0); mb.OBox(q, u, .1f, .1f, g - .3f, g + 2.4f, KC.Krohv6, mu); } mb.OBox(P(0, -B - 1.6f, 0), u, A, .08f, g + 2.22f, g + 2.4f, KC.Krohv6, mu);
            var p0 = c + n * B; foreach (float x in new[] { -2.1f, 0f, 2.1f }) { MKast(mb, p0 + u * x, u, n, .75f, g + 3.55f, g + 4.2f, .05f, mu); MKast(mb, p0 + u * x, u, n, .6f, g + 3.62f, g + 4.13f, .065f, new Color32(84, 92, 98, 255)); MKast(mb, p0 + u * x, u, n, .04f, g + 3.6f, g + 4.15f, .08f, mu); MKast(mb, p0 + u * x, u, n, .62f, g + 3.86f, g + 3.9f, .08f, mu); }
            MKast(mb, p0 - u * 1.5f, u, n, 1.7f, g, g + 2.15f, .06f, Lin(new Color32(54, 50, 46, 255)), KC.LaudValge); MKast(mb, p0 + u * 1.9f, u, n, .9f, g, g + 2.05f, .06f, Lin(new Color32(54, 50, 46, 255)), KC.LaudValge); mb.OBox(c, u, A + .03f, B + .03f, g - .4f, g + .35f, KC.Krohv6, new Color32(120, 120, 118, 255));
        }
        /// metodisti kiriku nurgaaed: madal paekivimüür, hallikasroheline lippaed, sirelid; viilus kaks akent ja ümar tuulutus
        void MetodistiAed(MB mb, float g)
        {
            var u = new Vector3(.933f, 0, .36f); var d = new Vector3(-.36f, 0, .933f); var gp = new Vector3(377.1f, 0, 201.9f); var n = -u; var ra = Lin(new Color32(206, 204, 178, 255)); var li = Lin(new Color32(168, 168, 148, 255)); var ki = Lin(new Color32(160, 154, 140, 255));
            foreach (var sg in new[] { -1f, 1f }) { var p = gp + d * sg * 1.15f; MKast(mb, p, d, n, 1.15f, g + 5.1f, g + 6.9f, .05f, ra); foreach (var q in new[] { -.24f, .24f }) MKast(mb, p + d * q, d, n, .4f, g + 5.2f, g + 6.8f, .07f, TKLAAS); MKast(mb, p, d, n, .98f, g + 6.2f, g + 6.26f, .085f, ra); }
            Vector2 c = new Vector2(388.9f, 201.7f), eu = new Vector2(u.x, u.z), ev = new Vector2(d.x, d.z); Vector2 K(float a, float b) => c + eu * a + ev * b; const float A = 14.6f, B = 11.2f; var ring = new[] { K(-A, -B), K(A, -B), K(A, B), K(-A, B) };
            for (int s = 0; s < 4; s++)
            {
                Vector2 a = ring[s], b = ring[(s + 1) % 4]; float L = (b - a).magnitude; int m = Mathf.RoundToInt(L / 2.4f);
                for (int i = 0; i < m; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, i / (float)m), q = Vector2.Lerp(a, b, (i + 1f) / m), mi = (p + q) * .5f; bool ok = true; foreach (var t in new[] { p, mi, q }) if (NearRoad(t.x, t.y, 1.6f) || HouseAt(t.x, t.y, .5f) != null) ok = false; if (!ok || (mi - new Vector2(373.2f, 200.4f)).magnitude < 2.2f) continue;
                    float gy = GY(mi); var dd = new Vector3(q.x - p.x, 0, q.y - p.y).normalized; var nn = new Vector3(dd.z, 0, -dd.x); var m3 = new Vector3(mi.x, 0, mi.y); float l = (q - p).magnitude * .5f; mb.OBox(m3, dd, l, .2f, gy - .5f, gy + .5f, KC.Kai, ki, 2); mb.OBox(m3, dd, l, .03f, gy + .68f, gy + .74f, KC.Krohv6, li); mb.OBox(m3, dd, l, .03f, gy + 1.12f, gy + 1.18f, KC.Krohv6, li);
                    for (int k = 0; k < 13; k++) { var x = m3 + dd * ((k + .5f) / 13 - .5f) * 2 * l; foreach (var sg in new[] { -1f, 1f }) { var o = x + nn * .045f * sg; mb.Quad(o - dd * .045f + Vector3.up * (gy + .52f), o + dd * .045f + Vector3.up * (gy + .52f), o + dd * .045f + Vector3.up * (gy + 1.34f), o - dd * .045f + Vector3.up * (gy + 1.34f), nn * sg, KC.Krohv6, li); } }
                    if (lehtMB == null || s == 1 || s == 2 || (i & 1) == 0) continue;
                    var sc = new Vector3(mi.x, gy + 1.6f, mi.y) - nn * 1.5f * Mathf.Sign(Vector2.Dot(new Vector2(nn.x, nn.z), mi - c)); if (HouseAt(sc.x, sc.z, .6f) != null) continue; int sd = s * 40 + i; mb.Lump(sc, new Vector3(.9f, 1.1f, .9f), 5, KC.LehtTume, new Color32(110, 130, 96, 255), sd); lehtMB.Lehed(sc, new Vector3(1.4f, 1.6f, 1.4f), 20, new Color32(196, 206, 170, 255), sd, .9f);
                    for (int k = 0; k < 16; k++) { float t = Hs(sd, k) * 6.2832f, y = Hs(sd, k + 30) * 1.6f - .3f, r = 1.5f * Mathf.Sqrt(Mathf.Max(.15f, 1 - y * y / 3)); var q3 = sc + new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); mb.Ball(q3, new Vector3(.11f, .2f, .11f), 5, KC.Krohv6, Hs(sd, k + 60) < .6f ? new Color32(206, 160, 206, 255) : new Color32(170, 96, 160, 255)); }
                }
            }
        }
        /// bussijaama õu: valged kaldjooned platvormi ees
        void BussiOu(MB mb)
        {
            var A = new Vector2(532.6f, 212.2f); var d = new Vector2(-.3265f, .9452f); var n = new Vector2(.9452f, .3265f); var va = new Color32(196, 194, 186, 255);
            for (float u = 5; u < 56; u += 5.2f) { var p = A + d * u + n * 1.6f; var q = p + (n + d * .75f).normalized * 9; var w = new Vector2(-(q - p).y, (q - p).x).normalized * .06f; RibQuad(mb, p - w, q - w, q + w, p + w, .05f, -1, va); }
        }
    }
}
