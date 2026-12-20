// 02.12 Kuressaare piiskopilinnus Wikimedia Commonsi fotode (CC BY / CC BY-SA) ja Maa-ameti LOD2 järgi: mõõdud LOD2-st,
// akende kohad sirgestatud fotodelt (tools/kuressaare/rekt.py), müürikivi tekstuur KAtlas.Dolomiit (protseduuriline, fotot ega varje sisse ei joonistata).
using UnityEngine;
using System.Collections.Generic;

namespace Klotsi
{
    public partial class Kures
    {
        // kohalik raam: N-nurk, s = kirdeseina pidi ida poole (0..43,2), t = loodeseina pidi lääne poole (0..41,5)
        static readonly Vector3 LN = new Vector3(-372.1f, 0, -625.2f), LE = new Vector3(.8511f, 0, -.525f), LW = new Vector3(-.525f, 0, -.8511f);
        const float LS = 43.2f, LT = 41.5f;
        static readonly Color32 L_RAAM = new Color32(196, 189, 170, 255), L_TUME = new Color32(26, 28, 34, 255), L_KATUS = Lin(new Color32(196, 116, 86, 255)), L_PUIT = new Color32(74, 38, 28, 255), L_TINA = new Color32(24, 28, 34, 255);
        static Vector3 LP(float s, float t, float y) { return LN + LE * s + LW * t + Vector3.up * y; }
        /// akna kuju: 0 kitsas pilu, 1 kivi raamiga klaas, 2 ristpiit, 3 kaaravaga ehisraam, 4 õhuava, 5 uks, 6 kõrge gooti aken, 8 kahepoolne, 9 väike kaaraken
        static readonly float[][] L_SW = { // x vaataja vasakult, y keskkoht, laius, kõrgus, kuju (foto „Kuressaare Castle building 1“)
            new[] { 6f, 10.8f, .85f, 2.3f, 1 }, new[] { 18.3f, 10.8f, .75f, 2.2f, 1 }, new[] { 27f, 10.75f, .75f, 2.1f, 1 }, new[] { 8.4f, 6.7f, .9f, 2f, 8 }, new[] { 13.7f, 6.4f, 1.1f, 1.4f, 2 }, new[] { 18.6f, 6.4f, 1.1f, 1.4f, 3 }, new[] { 22.7f, 6.4f, 1.1f, 1.4f, 3 },
            new[] { 26.75f, 6.4f, 1.1f, 1.4f, 3 }, new[] { 30.75f, 6.4f, 1.1f, 1.4f, 2 }, new[] { 34.8f, 7.75f, 1.2f, 4.2f, 8 }, new[] { 8.5f, 2.85f, .5f, .3f, 4 }, new[] { 13.1f, 2.85f, .5f, .3f, 4 }, new[] { 23.25f, 2.85f, .5f, .3f, 4 }, new[] { 26.7f, 2.85f, .5f, .3f, 4 }, new[] { 35.2f, 2.9f, .5f, .3f, 4 } };
        static readonly float[][] L_SE = { // foto „Kuressaare Castle building 3“
            new[] { 7.75f, 7.4f, 1.15f, 4.3f, 6 }, new[] { 12.25f, 7.85f, .6f, 1.7f, 1 }, new[] { 17.2f, 8f, .4f, 1.2f, 0 }, new[] { 20.7f, 7.4f, .6f, 1.9f, 9 }, new[] { 26.25f, 7.5f, .6f, 1.9f, 9 }, new[] { 30.5f, 8.6f, .7f, 1.8f, 1 }, new[] { 22.6f, 14.1f, .7f, 1.2f, 1 }, new[] { 24f, 10.9f, .65f, 1f, 1 },
            new[] { 7.5f, 2.5f, .5f, .3f, 4 }, new[] { 12.5f, 2.4f, .5f, .3f, 4 }, new[] { 17.4f, 2.3f, .5f, .3f, 4 }, new[] { 20.6f, 2.3f, .5f, .3f, 4 }, new[] { 26.3f, 2.2f, .5f, .3f, 4 } };
        static readonly float[][] L_NW = { // foto „Kuressaare, Saare County, Estonia“
            new[] { 6.1f, 19f, .55f, .9f, 1 }, new[] { 9.3f, 14.8f, .6f, 1.7f, 1 }, new[] { 5.5f, 12f, .55f, 1.6f, 0 }, new[] { 5.9f, 7.1f, .55f, 1.9f, 0 }, new[] { 14.5f, 9.9f, .55f, 2.1f, 1 }, new[] { 14f, 5.6f, .45f, 2.1f, 0 }, new[] { 17.9f, 5.7f, .5f, 2.2f, 0 }, new[] { 25f, 10.2f, .65f, 2.3f, 1 },
            new[] { 25.7f, 6.3f, .85f, 2.1f, 8 }, new[] { 29.5f, 6.4f, .85f, 2.2f, 8 }, new[] { 33.3f, 6.4f, .85f, 2.2f, 8 }, new[] { 35.5f, 10.4f, .65f, 2.2f, 1 }, new[] { 33f, 1.05f, 1f, 2.1f, 5 }, new[] { 6.6f, 2.1f, .45f, .35f, 4 }, new[] { 13.9f, 2.1f, .45f, .35f, 4 }, new[] { 17.7f, 2.1f, .45f, .35f, 4 }, new[] { 25.7f, 2.2f, .5f, .35f, 4 },
            new[] { 3.6f, 23f, 1f, 1.3f, 8 }, new[] { 9.4f, 23f, 1f, 1.3f, 8 }, new[] { 3.6f, 25.9f, 1.25f, .95f, 2 }, new[] { 9.4f, 25.9f, 1.25f, .95f, 2 } };
        static readonly float[][] L_NE = { // foto „Kuressaare loss – Castle Kuressaare“ (x idanurgast)
            new[] { 13.3f, 10.8f, .6f, 1.1f, 1 }, new[] { 20.9f, 10.75f, .65f, 1.15f, 1 }, new[] { 26.8f, 10.8f, .45f, 1f, 1 }, new[] { 13.3f, 6.4f, .6f, 1.1f, 1 }, new[] { 17.1f, 6.35f, .6f, 1.1f, 1 }, new[] { 20.9f, 6.3f, .6f, 1.1f, 1 }, new[] { 31.7f, 5.3f, .3f, .75f, 0 }, new[] { 36.9f, 7.4f, .55f, 1.3f, 0 }, new[] { 33.6f, 19.1f, .6f, .9f, 1 }, new[] { 38.9f, 19f, .6f, .9f, 1 },
            new[] { 13.6f, 2.3f, .5f, .3f, 4 }, new[] { 17.2f, 2.3f, .5f, .3f, 4 }, new[] { 20.8f, 2.3f, .5f, .3f, 4 }, new[] { 33.6f, 23f, 1.05f, 1.3f, 8 }, new[] { 39.7f, 23f, 1.05f, 1.3f, 8 }, new[] { 33.6f, 25.9f, 1.3f, .95f, 2 }, new[] { 39.7f, 25.9f, 1.3f, .95f, 2 } };

        /// müüri ilmastikutoon: alt heledam (uus vuuk), pruunikad ja hallid laigud, räästa all tumedad nired
        static Color32 MyyrToon(Vector3 p, float g)
        {
            float u = p.x * .7f + p.z * .7f + (p.x - p.z) * .23f, y = p.y - g; float a = Mathf.PerlinNoise(u * .11f + 31, y * .13f + 7), b = Mathf.PerlinNoise(u * .37f + 3, y * .16f + 51), c = Mathf.PerlinNoise(u * 1.1f + 77, y * .05f + 13);
            float f = .8f + .26f * a - .1f * Mathf.Clamp01((b - .5f) * 3) - (y > 12 ? .12f * Mathf.Clamp01((c - .55f) * 4) : 0); if (y < 3) f += .08f * Mathf.Clamp01((b - .35f) * 3); if (y < .6f) f -= .12f; float s = Mathf.Clamp01((.5f - a) * 2.4f);
            f = Mathf.Clamp(f, .55f, 1); return new Color(f, f * (1 - .045f * s), f * (1 - .13f * s), 1);
        }
        void Myyr(MB mb, Vector3 a, Vector3 b, float y0, float y1, Vector3 n, float g, bool far) { var A = new Vector3(a.x, y0, a.z); var B = new Vector3(b.x, y0, b.z); var H = Vector3.up * (y1 - y0); mb.QuadF(A, B, B + H, A + H, n, KC.Kivisein, far ? 8 : 4, far ? (System.Func<Vector3, Color32>)null : q => MyyrToon(q, g)); }
        static void LAva(MB mb, Vector3 O, Vector3 d, Vector3 n, float[] w, float g)
        {
            float W = w[2] * .5f, y0 = g + w[1] - w[3] * .5f, y1 = g + w[1] + w[3] * .5f; int k = (int)w[4]; var c = O + d * w[0]; Vector3 P(float x, float y, float o) { return new Vector3(c.x, y, c.z) + d * x + n * o; }
            void R(float x0, float yy0, float x1, float yy1, float o, Color32 col) { mb.Quad(P(x0, yy0, o), P(x1, yy0, o), P(x1, yy1, o), P(x0, yy1, o), n, KC.Krohv6, col); }
            var kl = k == 0 || k == 4 ? L_TUME : L_TINA; float r = k == 0 ? 0 : k == 4 ? .14f : k == 5 ? .28f : .2f;
            if (k == 5) { mb.OBox(new Vector3(c.x, 0, c.z) + n * .03f, d, W + r, .04f, g - .3f, y1 + r, KC.Krohv6, L_RAAM); R(-W, g - .2f, W, y1, .08f, new Color32(48, 24, 22, 255)); for (int i = 1; i < 4; i++) R(-W + i * W * .5f - .012f, g - .2f, -W + i * W * .5f + .012f, y1, .085f, new Color32(24, 12, 12, 255)); return; }
            if (r > 0)
            {   // kiviraam paelaplaatidest: veidi eenduv, ebaühtlase äärega nagu päris
                float j = k == 4 ? .16f : .1f; mb.OBox(new Vector3(c.x, 0, c.z), d, W + r, .025f, y0 - r - .05f, y0, KC.Krohv6, L_RAAM); mb.OBox(new Vector3(c.x, 0, c.z), d, W + r + j, .02f, y1, y1 + r, KC.Krohv6, L_RAAM);
                foreach (var sg in new[] { -1f, 1f }) { mb.OBox(new Vector3(c.x, 0, c.z) + d * (sg * (W + r * .5f)), d, r * .5f, .025f, y0, y1, KC.Krohv6, L_RAAM); if (w[3] > 1.2f) mb.OBox(new Vector3(c.x, 0, c.z) + d * (sg * (W + r + .08f)), d, .1f, .018f, y0 + w[3] * .3f, y0 + w[3] * .55f, KC.Krohv6, new Color32(184, 178, 160, 255)); }
            }
            R(-W, y0, W, y1, .012f, kl); if (k == 0 || k == 4) return;
            var kr = new Color32(196, 192, 180, 255); var pl = new Color32(48, 54, 60, 255);
            for (float y = y0 + .28f; y < y1 - .05f; y += .28f) R(-W, y, W, y + .022f, .014f, pl); int vn = Mathf.Max(2, Mathf.RoundToInt(w[2] / .24f)); for (int i = 1; i < vn; i++) R(-W + i * w[2] / vn - .011f, y0, -W + i * w[2] / vn + .011f, y1, .014f, pl); // tinaraamistik
            if (k == 2 || k == 3 || k == 6 || k == 8) R(-.055f, y0, .055f, y1, .03f, kr); if (k == 2) R(-W, (y0 + y1) * .5f - .05f, W, (y0 + y1) * .5f + .05f, .03f, kr);
            if (k == 3 || k == 6 || k == 9)
            {   // teravkaar: nurgad kinni kivivärvi kolmnurkadega + ehisraam (neliksiir)
                float kh = k == 9 ? W * 1.1f : k == 6 ? .95f : .42f; int N = 5; var nk = k == 3 ? kr : L_RAAM;
                foreach (var sg in new[] { -1f, 1f }) for (int i = 0; i < N; i++) { float a0 = i / (float)N, a1 = (i + 1) / (float)N; float x0 = W * Mathf.Cos(a0 * 1.5708f), x1 = W * Mathf.Cos(a1 * 1.5708f), h0 = y1 - kh + kh * Mathf.Sin(a0 * 1.5708f), h1 = y1 - kh + kh * Mathf.Sin(a1 * 1.5708f); mb.Quad(P(sg * x0, h0, .034f), P(sg * (W + .01f), h0, .034f), P(sg * (W + .01f), h1 + .001f, .034f), P(sg * x1, h1, .034f), n, KC.Krohv6, nk); }
                if (k != 9) { float yb = y1 - kh; foreach (var sg in new[] { -1f, 1f }) { R(sg * W * .5f - .03f, yb - .05f, sg * W * .5f + .03f, yb + kh * .7f, .03f, kr); } R(-W, yb - .07f, W, yb + .02f, .03f, kr); }
            }
        }
        void LinnusFoto(MB mb, Hoone h, float baseY, bool far)
        {
            float g = baseY, g0 = g - 1.2f; h.eave = g + 20; h.top = g + 41; var SW = LW; var SE = LE; var NE = -LW; var NW = -LE; Vector3 W_ = LP(0, LT, 0), S_ = LP(LS, LT, 0), E_ = LP(LS, 0, 0), N_ = LP(0, 0, 0);
            const float TS = 13.2f, TT = 13.2f, KT = 7.6f; // suur torn (Kaitsetorn) põhjanurgas, sale torn (Pikk Hermann) idanurgas
            Myyr(mb, W_, S_, g0, g + 18.4f, SW, g, far); Myyr(mb, S_, E_, g0, g + 18.4f, SE, g, far); Myyr(mb, E_, N_, g0, g + 18.4f, NE, g, far); Myyr(mb, N_, W_, g0, g + 18.4f, NW, g, far);
            // suur torn 18,4 → 26,7 m, kõrge telkkatus 36,2 m
            { var a = LP(TS, 0, 0); var b = LP(TS, TT, 0); var c = LP(0, TT, 0); Myyr(mb, N_, a, g + 18.4f, g + 26.7f, NE, g, far); Myyr(mb, a, b, g + 16, g + 26.7f, SE, g, far); Myyr(mb, b, c, g + 16, g + 26.7f, SW, g, far); Myyr(mb, c, N_, g + 18.4f, g + 26.7f, NW, g, far); Telk(mb, LP(TS * .5f, TT * .5f, 0), TS * .5f + .35f, TT * .5f + .35f, g + 26.55f, g + 36.2f, far); }
            // katused: välisnõlv müürist harjani, sisenõlv harjast siseõue räästani
            float r0 = .75f, yv = g + 16.3f, r1 = 3.9f, yh = g + 19.75f, cs0 = 15.8f, cs1 = 26.8f, ct0 = 16.2f, ct1 = 26.8f, yo = g + 9.3f; var kc = L_KATUS; float kt = far ? 8 : 3;
            Vector3[] o = { LP(r0, r0, yv), LP(LS - r0, r0, yv), LP(LS - r0, LT - r0, yv), LP(r0, LT - r0, yv) }, m = { LP(r1, r1, yh), LP(LS - r1, r1, yh), LP(LS - r1, LT - r1, yh), LP(r1, LT - r1, yh) }, q = { LP(cs0, ct0, yo), LP(cs1, ct0, yo), LP(cs1, ct1, yo), LP(cs0, ct1, yo) }; Vector3[] vn = { NE, SE, SW, NW };
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; mb.Quad(o[i], o[j], m[j], m[i], (vn[i] + Vector3.up * .9f).normalized, KC.KatusValge, kc, kt); mb.Quad(q[i], q[j], m[j], m[i], (-vn[i] + Vector3.up * 1.1f).normalized, KC.KatusValge, kc, kt); var qa = new Vector3(q[i].x, 0, q[i].z); var qb = new Vector3(q[j].x, 0, q[j].z); Myyr(mb, qa, qb, g0, yo + .1f, -vn[i], g, true); }
            // rinnatis: karniis 18,4, äär 19,0, hambad 20,0 (samm 3,05 m)
            Rinnatis(mb, W_, SW, W_ + LE * 0, LE, LS, g, far); Rinnatis(mb, S_, SE, S_, -LW, LT - KT, g, far); Rinnatis(mb, E_, NE, E_ - LE * KT, -LE, LS - KT - TS, g, far); Rinnatis(mb, LP(0, TT, 0), NW, LP(0, TT, 0), LW, LT - TT, g, far);
            SaleTorn(mb, g, g0, far);
            if (far) return;
            foreach (var w in L_SW) LAva(mb, W_, LE, SW, w, g); foreach (var w in L_SE) LAva(mb, S_, -LW, SE, w, g); foreach (var w in L_NE) LAva(mb, E_, -LE, NE, w, g); foreach (var w in L_NW) LAva(mb, N_, LW, NW, w, g);
            // suure torni karniis 20,5 m kahel välisküljel ja veesülitid
            var ks = new Color32(150, 146, 132, 255); mb.OBox(LP(TS * .5f, -.06f, 0), LE, TS * .5f + .12f, .08f, g + 20.45f, g + 20.63f, KC.Krohv6, ks); mb.OBox(LP(-.06f, TT * .5f, 0), LW, TT * .5f + .12f, .08f, g + 20.45f, g + 20.63f, KC.Krohv6, ks);
            void Syliti(Vector3 p, Vector3 n) { mb.OBox(p + n * .55f, n, .65f, .13f, g + 18.6f, g + 18.82f, KC.Krohv6, new Color32(128, 124, 114, 255)); }
            Syliti(LP(5.6f, LT, 0), SW); Syliti(LP(38, LT, 0), SW); Syliti(LP(LS, LT - 3.4f, 0), SE); Syliti(LP(LS, LT - 19, 0), SE); Syliti(LP(0, 16.5f, 0), NW); Syliti(LP(0, 35.8f, 0), NW); Syliti(LP(6.6f, 0, 0) + Vector3.up * 1.8f, NE);
            VaravLinnus(mb, g); Arkel(mb, g);
            foreach (var c in new[] { new Vector2(34, 14), new Vector2(36, 27), new Vector2(20, 34.5f), new Vector2(4.6f, 25) }) mb.OBox(LP(c.x, c.y, 0), LE, .45f, .35f, g + 14, g + 20.6f, KC.Krohv6, new Color32(214, 206, 192, 255)); // korstnad
            mb.OBox(LP(TS * .72f, TT * .3f, 0), LE, .35f, .3f, g + 28, g + 32.2f, KC.Krohv6, new Color32(206, 198, 184, 255));
            // siseõue aknad: kaks rida pilusid igal küljel
            for (int i = 0; i < 4; i++) { var a = q[i]; var b = q[(i + 1) % 4]; var d = new Vector3(b.x - a.x, 0, b.z - a.z); float L = d.magnitude; d /= L; for (int f = 0; f < 2; f++) for (int x = 0; x < 3; x++) LAva(mb, new Vector3(a.x, 0, a.z), d, -vn[i], new[] { L * (x + 1) / 4f, 3.2f + f * 3.6f, .7f, 1.3f, 1 }, g); }
        }
        /// nelinurkne telkkatus, veidi nõgus räästas ja tipus kuul tuulelipuga
        void Telk(MB mb, Vector3 c, float a, float b, float y0, float y1, bool far)
        {
            var kc = L_KATUS; Vector3 K(float f, int i, float y) { float s = i == 0 || i == 3 ? -1 : 1, t = i < 2 ? -1 : 1; return new Vector3(c.x, y, c.z) + LE * (a * f * s) + LW * (b * f * t); } Vector3[] vn = { -LW, LE, LW, -LE }; float ym = Mathf.Lerp(y0, y1, .16f);
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; float k1 = (ym - y0) / (a * .22f), k2 = (y1 - ym) / (a * .78f); mb.Quad(K(1, i, y0), K(1, j, y0), K(.78f, j, ym), K(.78f, i, ym), (vn[i] * k1 + Vector3.up).normalized, KC.KatusValge, kc, far ? 8 : 3); mb.Quad(K(.78f, i, ym), K(.78f, j, ym), K(.02f, j, y1), K(.02f, i, y1), (vn[i] * k2 + Vector3.up).normalized, KC.KatusValge, kc, far ? 8 : 3); }
            var ro = new Color32(62, 92, 84, 255); mb.Cone(new Vector3(c.x, y1 - .5f, c.z), .5f, 1.6f, 6, KC.Krohv6, ro); if (far) return; mb.Cyl(new Vector3(c.x, y1 + .6f, c.z), .05f, 2.8f, 4, KC.Krohv6, new Color32(40, 44, 44, 255)); mb.Lump(new Vector3(c.x, y1 + 1.5f, c.z), Vector3.one * .28f, 5, KC.Krohv6, ro, 3); mb.OBox(new Vector3(c.x, 0, c.z) + LE * .35f, LE, .35f, .015f, y1 + 2.7f, y1 + 3.1f, KC.Krohv6, new Color32(40, 44, 44, 255));
            // räästaalune vari: tume laudis
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; mb.Quad(K(1, i, y0), K(1, j, y0), K(.93f, j, y0 + .02f), K(.93f, i, y0 + .02f), Vector3.down, KC.Krohv6, new Color32(70, 52, 40, 255)); }
        }
        void Rinnatis(MB mb, Vector3 nurk, Vector3 n, Vector3 a, Vector3 d, float L, float g, bool far)
        {
            var hk = new Color32(226, 224, 214, 255); var c = a + d * (L * .5f) - n * .28f; mb.OBox(c, d, L * .5f, .28f, g + 18.4f, g + 19.05f, KC.Kivisein, hk, far ? 0 : 4); if (!far) mb.OBox(a + d * (L * .5f) + n * .04f, d, L * .5f + .08f, .1f, g + 18.32f, g + 18.48f, KC.Krohv6, new Color32(146, 142, 130, 255));
            int m = Mathf.Max(2, Mathf.RoundToInt((L - 1.6f) / 3.05f)); float st = (L - 1.65f) / m;
            for (int i = 0; i <= m; i++) { var p = a + d * (.825f + st * i) - n * .28f; mb.OBox(p, d, .825f, .28f, g + 19.05f, g + 19.98f, KC.Kivisein, hk, far ? 0 : 4); if (!far) mb.OBox(p, d, .9f, .35f, g + 19.98f, g + 20.07f, KC.Krohv6, new Color32(156, 152, 140, 255)); }
        }
        void SaleTorn(MB mb, float g, float g0, bool far)
        {
            const float e = .45f; float s0 = LS - 7.6f, s1 = LS + e, t0 = -e * .3f, t1 = 7.6f; Vector3[] k = { LP(s0, t0, 0), LP(s1, t0, 0), LP(s1, t1, 0), LP(s0, t1, 0) }, vn = { -LW, LE, LW, -LE }; var cc = LP((s0 + s1) * .5f, (t0 + t1) * .5f, 0); float ha = (s1 - s0) * .5f, hb = (t1 - t0) * .5f;
            for (int i = 0; i < 4; i++) Myyr(mb, k[i], k[(i + 1) % 4], i == 0 || i == 1 ? g0 : g + 15, g + 28.2f, vn[i], g, far);
            float p = .42f; Vector3 K(int i) { float s = i == 0 || i == 3 ? -1 : 1, t = i < 2 ? -1 : 1; return new Vector3(cc.x, 0, cc.z) + LE * ((ha + p) * s) + LW * ((hb + p) * t); }
            for (int i = 0; i < 4; i++)
            {
                var a = K(i); var b = K((i + 1) % 4); Myyr(mb, a, b, g + 28.2f, g + 30.7f, vn[i], g, far); mb.Quad(new Vector3(a.x, g + 28.2f, a.z), new Vector3(b.x, g + 28.2f, b.z), new Vector3(b.x, g + 28.2f, b.z) - vn[i] * p, new Vector3(a.x, g + 28.2f, a.z) - vn[i] * p, Vector3.down, KC.Krohv6, new Color32(84, 78, 70, 255)); if (far) continue;
                var d = (b - a); float L = d.magnitude; d /= L; int m = Mathf.RoundToInt(L / 1.05f); // konsoolid ja laskeavad räästa all (foto: 8 ava küljel)
                for (int x = 0; x <= m; x++) { var q = a + d * (L * x / m) - vn[i] * (p * .5f); mb.OBox(q, d, .14f, p * .5f, g + 27.5f, g + 28.2f, KC.Krohv6, new Color32(206, 200, 186, 255)); if (x < m) { var w = a + d * (L * (x + .5f) / m) + vn[i] * .012f; mb.Quad(w - d * .26f + Vector3.up * (g + 29.75f), w + d * .26f + Vector3.up * (g + 29.75f), w + d * .26f + Vector3.up * (g + 30.65f), w - d * .26f + Vector3.up * (g + 30.65f), vn[i], KC.Krohv6, L_TUME); } }
                mb.OBox((a + b) * .5f - vn[i] * (p - .05f), d, L * .5f - p + .06f, .1f, g + 26.2f, g + 26.36f, KC.Krohv6, new Color32(150, 146, 132, 255));
            }
            Telk(mb, cc, ha + p + .2f, hb + p + .2f, g + 30.65f, g + 38.2f, far); if (far) return;
            foreach (var y in new[] { 10f, 18.8f, 24.2f }) { LAva(mb, LP(s1, 4, 0), -LW, LE, new[] { 0, y, .22f, .75f, 0 }, g); LAva(mb, LP(LS - 3.8f, t0, 0), -LE, -LW, new[] { 0, y, .22f, .75f, 0 }, g); }
        }
        /// kirdevärav: kaaruks, ülestõstetud võre kettidega, kaks laternat ja puidust kaitserõdu müüriharjal
        void VaravLinnus(MB mb, float g)
        {
            var n = -LW; var d = -LE; var c = LP(LS - 26.45f, 0, 0); Vector3 P(float x, float y, float o) { return new Vector3(c.x, g + y, c.z) + d * x + n * o; } var ra = new Color32(44, 30, 26, 255); var must = new Color32(30, 30, 32, 255);
            int N = 8; float R = 1.4f, hp = 1.25f; // teravkaarega uks
            mb.Quad(P(-R, -.5f, .02f), P(R, -.5f, .02f), P(R, hp, .02f), P(-R, hp, .02f), n, KC.Krohv6, ra); Vector2 A(float f) { float a = f * 3.14159f; return new Vector2(R * Mathf.Cos(a), hp + 1.8f * Mathf.Pow(Mathf.Sin(a), .85f)); }
            for (int i = 0; i < N; i++) { var p = A(i / (float)N); var q = A((i + 1) / (float)N); mb.Tri(P(0, hp, .02f), P(p.x, p.y, .02f), P(q.x, q.y, .02f), n, KC.Krohv6, ra); var pr = p - new Vector2(0, hp); var qr = q - new Vector2(0, hp); mb.Quad(P(p.x, p.y, .06f), P(q.x, q.y, .06f), P(qr.x * 1.2f, hp + qr.y * 1.16f, .06f), P(pr.x * 1.2f, hp + pr.y * 1.16f, .06f), n, KC.Krohv6, new Color32(206, 200, 184, 255)); }
            foreach (var s in new[] { -1f, 1f }) { mb.Quad(P(s * R, -.5f, .06f), P(s * R * 1.2f, -.5f, .06f), P(s * R * 1.2f, hp, .06f), P(s * R, hp, .06f), n, KC.Krohv6, new Color32(206, 200, 184, 255)); mb.OBox(c + d * (s * 2.05f) + n * .14f, d, .13f, .16f, g + 2.2f, g + 7.1f, KC.Krohv6, new Color32(196, 190, 174, 255)); } mb.Quad(P(.05f, -.5f, .03f), P(1f, -.5f, .03f), P(1f, 1.9f, .03f), P(.05f, 1.9f, .03f), n, KC.Krohv6, new Color32(14, 12, 12, 255));
            for (int i = 0; i <= 11; i++) mb.OBox(c + d * (-1.85f + i * 3.7f / 11) + n * .16f, d, .05f, .05f, g + 3.15f, g + 7.1f, KC.Krohv6, L_PUIT); for (int i = 0; i <= 10; i++) mb.OBox(c + n * .22f, d, 1.9f, .04f, g + 3.4f + i * .36f, g + 3.5f + i * .36f, KC.Krohv6, new Color32(88, 48, 34, 255));
            foreach (var s in new[] { -1f, 1f }) for (int i = 0; i < 6; i++) { float f = i / 6f; var q = c + d * (s * 1f * (1 - f - .08f)) + n * .2f; mb.OBox(q, d, .06f, .02f, g + 7.1f + f * 1.9f, g + 7.42f + f * 1.9f, KC.Krohv6, must); } mb.OBox(c + n * .2f, d, .03f, .03f, g + 8.9f, g + 18.3f, KC.Krohv6, must);
            foreach (var s in new[] { -3.2f, 3.25f }) { var q = c + d * s + n * .3f; mb.OBox(q - n * .15f, n, .16f, .02f, g + 2.5f, g + 2.55f, KC.Krohv6, must); mb.OBox(q + n * .02f, d, .12f, .12f, g + 2.6f, g + 2.95f, KC.Krohv6, new Color32(236, 220, 170, 255)); mb.Cone(new Vector3(q.x, g + 2.95f, q.z) + n * .02f, .2f, .2f, 4, KC.Krohv6, must); }
            // puidust kaitserõdu: alumine ja ülemine korrus, laskeavad, kivikatus; tagaosa ulatub tornini
            var h = LP(LS - 26.05f, 0, 0) + n * .55f; var pu = new Color32(78, 36, 28, 255); mb.OBox(h, d, 2.25f, 1.05f, g + 18.0f, g + 20.6f, KC.PuitTume, new Color32(150, 92, 76, 255), 2); mb.OBox(h, d, 2.15f, .95f, g + 20.6f, g + 23.9f, KC.PuitTume, new Color32(142, 86, 70, 255), 2); foreach (var y in new[] { 18f, 20.55f, 23.8f }) mb.OBox(h, d, 2.32f, 1.12f, g + y - .08f, g + y + .1f, KC.Krohv6, pu);
            for (int x = 0; x < 4; x++) { mb.OBox(h + d * (-1.95f + x * 1.3f), d, .1f, 1.05f, g + 17.2f, g + 18f, KC.Krohv6, pu); } for (int x = 0; x < 3; x++) foreach (var y in new[] { 19.3f, 22.1f }) { var q = h + d * (-1.3f + x * 1.3f) + n * 1.07f; mb.Quad(q - d * .1f + Vector3.up * (g + y), q + d * .1f + Vector3.up * (g + y), q + d * .1f + Vector3.up * (g + y + .55f), q - d * .1f + Vector3.up * (g + y + .55f), n, KC.Krohv6, new Color32(214, 208, 196, 255)); }
            var kc = L_KATUS; var u = new Vector3(h.x, g, h.z); mb.Quad(u - d * 2.5f + n * 1.35f + Vector3.up * 23.8f, u + d * 4.1f + n * 1.35f * .6f + Vector3.up * 23.8f, u + d * 4.1f - n * 1.4f + Vector3.up * 25.3f, u - d * 2.5f - n * 1.4f + Vector3.up * 25.3f, (n * .5f + Vector3.up).normalized, KC.KatusValge, kc, 3); mb.Quad(u - d * 2.5f - n * 1.4f + Vector3.up * 25.3f, u + d * 4.1f - n * 1.4f + Vector3.up * 25.3f, u + d * 4.1f - n * 4f + Vector3.up * 23.6f, u - d * 2.5f - n * 4f + Vector3.up * 23.6f, (-n * .6f + Vector3.up).normalized, KC.KatusValge, kc, 3);
            mb.OBox(h + d * 3.1f - n * 1.2f, d, 1.0f, .9f, g + 20, g + 24.2f, KC.PuitTume, new Color32(130, 78, 64, 255), 2); mb.OBox(h - n * 2.2f, d, 2.15f, 1.7f, g + 19, g + 24.0f, KC.PuitTume, new Color32(130, 78, 64, 255), 2);
        }
        /// loodeseina kivirõdu (danskeri ärkel) 5,0–8,3 m
        void Arkel(MB mb, float g)
        {
            var n = -LE; var d = LW; var c = LP(0, 35.75f, 0); var ki = new Color32(176, 170, 152, 255); foreach (var s in new[] { -.75f, .75f }) { mb.OBox(c + d * s + n * .35f, d, .14f, .38f, g + 5.35f, g + 8.1f, KC.Kivisein, ki, 4); mb.OBox(c + d * s + n * .3f, d, .14f, .3f, g + 4.95f, g + 5.35f, KC.Krohv6, ki); }
            mb.OBox(c + n * .36f, d, .9f, .42f, g + 5.35f, g + 5.55f, KC.Krohv6, ki); mb.OBox(c + n * .7f, d, .62f, .05f, g + 5.55f, g + 6.5f, KC.Krohv6, new Color32(214, 206, 184, 255)); for (int i = 0; i < 2; i++) mb.Lump(new Vector3(c.x, g + 6.03f, c.z) + d * (i == 0 ? -.3f : .3f) + n * .75f, new Vector3(.2f, .24f, .06f), 5, KC.Krohv6, new Color32(150, 142, 122, 255), 5 + i);
            mb.OBox(c + n * .42f, d, 1.0f, .55f, g + 8.1f, g + 8.32f, KC.Kivisein, new Color32(128, 122, 108, 255), 4); LAva(mb, LN, LW, n, new[] { 35.75f, 7.1f, .8f, 1.7f, 2 }, g);
        }
    }
}
