// 02.12 mängu kodumaja (Ott 02.12: laps elab rohelises majas; muna koorub siin õues): mõõdud Maa-ameti LOD2-st, aknad, katuseplekk, kuur ja õu
// sirgestatud kaldfotodelt (kaldsein.py, kaldorto.py). Aadressi ega majanumbrit mängus ei näidata.
using UnityEngine;

namespace Klotsi
{
    public partial class Kures
    {
        const long KODUMAJA = 228769097, KODUKUUR = 213130415;
        static readonly Color32 KO_ROH = new Color32(50, 124, 94, 255), KO_VALGE = new Color32(224, 220, 210, 255), KO_ROOST = new Color32(150, 92, 76, 255), KO_HELE = new Color32(176, 136, 120, 255), KO_UUS = new Color32(188, 196, 206, 255), KO_HALL = new Color32(132, 118, 104, 255);
        static Raam Sein(float x0, float z0, float x1, float z1, float g) { var d = new Vector3(x1 - x0, 0, z1 - z0).normalized; return new Raam(new Vector3(x0, 0, z0), d, g); }
        void KoSein(MB mb, Raam r, float L, float h, Color32 c, bool far) { RQ(mb, r, 0, far ? -.6f : .38f, L, h, 0, KC.LaudValge, c, far ? 6 : 2.2f); if (far) return; mb.OBox(r.X(L * .5f, .02f), r.d, L * .5f + .03f, .05f, r.g - .7f, r.g + .38f, KC.Krohv6, new Color32(176, 172, 162, 255)); foreach (var u in new[] { .06f, L - .06f }) mb.OBox(r.X(u, 0), r.d, .07f, .03f, r.g + .38f, r.g + h, KC.Krohv6, Korda(c, .86f)); }
        static Color32 Korda(Color32 c, float k) { return new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), 255); }
        void Kodumaja(MB mb, Hoone h, float baseY, bool far)
        {
            var r = Sein(273, -248, 279.2f, -240, baseY + .15f); const float L = 10.12f, W = 6.2f, E = 2.65f, H = 5.2f; h.eave = baseY + E; h.top = baseY + 6.2f; var gr = Lin(KO_ROH); Color32 va = KO_VALGE;
            var sw = r.Kylg(0, W, 1); var ne = r.Kylg(L, 0, 3); var nw = r.Kylg(L + 2.1f, W, 2); KoSein(mb, r, L, E, gr, far); KoSein(mb, sw, W, E, gr, far); KoSein(mb, ne, W, E, gr, far); KoSein(mb, nw, L + 2.1f, E, gr, far); foreach (var s in new[] { sw, ne }) mb.Tri(s.P(0, E, 0), s.P(W, E, 0), s.P(W * .5f, H, 0), s.n, KC.LaudValge, gr);
            // katus: tänava pool roostes plekk, õue pool osa uut halli plekki
            float o = .38f, ek = E - (H - E) / (W * .5f) * o, m = W * .5f, t = H + .05f; Plekk(mb, r.P(-.3f, ek, -o), r.P(L + .3f, ek, -o), r.P(L + .3f, t, m), r.P(-.3f, t, m), .34f, 101, far, KO_ROOST, KO_HELE); Plekk(mb, r.P(3.4f, ek, W + o), r.P(-.3f, ek, W + o), r.P(-.3f, t, m), r.P(3.4f, t, m), 0, 3, far, KO_UUS, KO_HELE); Plekk(mb, r.P(L + .3f, ek, W + o), r.P(3.4f, ek, W + o), r.P(3.4f, t, m), r.P(L + .3f, t, m), .4f, 131, far, new Color32(172, 124, 106, 255), new Color32(206, 182, 168, 255));
            if (!far) foreach (var s in new[] { sw, ne }) foreach (var q in new[] { -o, W + o }) { var a = s.P(q, ek, -.3f); var b = s.P(m, t, -.3f); var up = Vector3.up * .17f; mb.Quad(a - up, b - up, b, a, s.n, KC.Krohv6, new Color32(196, 188, 174, 255)); mb.Quad(a - up, b - up, b - up - s.n * .3f, a - up - s.n * .3f, Vector3.down, KC.Krohv6, new Color32(120, 112, 102, 255)); }
            // kirdeotsa juurdeehitus kelpkatusega
            { float v0 = 2.4f, u1 = L + 2.1f; var e = r.Kylg(u1, v0, 3); KoSein(mb, e, W - v0, E, gr, far); KoSein(mb, new Raam(r.X(L, v0), r.d, r.g), 2.1f, E, gr, far); var ap = r.P(L, 4.45f, 4.3f); var p0 = r.P(L, E - .1f, v0 - .25f); var p1 = r.P(u1 + .3f, E - .1f, v0 - .25f); var p2 = r.P(u1 + .3f, E - .1f, W + .3f); var p3 = r.P(L, E - .1f, W + .3f); var kc = Lin(new Color32(146, 100, 86, 255)); mb.Tri(p0, p1, ap, (r.n + Vector3.up).normalized, KC.Krohv6, kc); mb.Tri(p1, p2, ap, (r.d + Vector3.up).normalized, KC.Krohv6, kc); mb.Tri(p2, p3, ap, (Vector3.up - r.n).normalized, KC.Krohv6, kc); }
            // eeskoda õue poole: viil, varikatus, pruun uks
            {
                float u0 = 5.1f, u1 = 8.6f, v1 = 8.15f, um = 6.85f, rh = 3.85f; var f = r.Kylg(u1, v1, 2); float Lf = u1 - u0; KoSein(mb, f, Lf, E, gr, far); KoSein(mb, r.Kylg(u0, v1, 1), v1 - W, E, gr, far); KoSein(mb, r.Kylg(u1, W, 3), v1 - W, E, gr, far); mb.Tri(f.P(0, E, 0), f.P(Lf, E, 0), f.P(Lf * .5f, rh, 0), f.n, KC.LaudValge, gr); Plekk(mb, r.P(u1 + .3f, E - .2f, v1 + .3f), r.P(u1 + .3f, E - .2f, W - .1f), r.P(um, rh + .05f, 4.7f), r.P(um, rh + .05f, v1 + .3f), .2f, 151, far, KO_ROOST, KO_HELE); Plekk(mb, r.P(u0 - .3f, E - .2f, W - .1f), r.P(u0 - .3f, E - .2f, v1 + .3f), r.P(um, rh + .05f, v1 + .3f), r.P(um, rh + .05f, 4.7f), .3f, 161, far, new Color32(186, 142, 124, 255), KO_HELE);
                if (!far)
                {
                    foreach (var q in new[] { -.3f, Lf + .3f }) { var a = f.P(q, E - .2f, -.3f); var b = f.P(Lf * .5f, rh + .05f, -.3f); mb.Quad(a - Vector3.up * .14f, b - Vector3.up * .14f, b, a, f.n, KC.Krohv6, new Color32(196, 188, 174, 255)); }
                    Plekk(mb, f.P(.5f, 2.12f, -.85f), f.P(3.1f, 2.12f, -.85f), f.P(3.1f, 2.5f, 0), f.P(.5f, 2.5f, 0), .3f, 171, false, new Color32(206, 196, 188, 255), KO_ROOST); foreach (var q in new[] { .65f, 2.95f }) mb.OBox(f.X(q, -.75f), f.d, .045f, .045f, f.g - .3f, f.g + 2.15f, KC.Krohv6, va); mb.OBox(f.X(1.95f, -.4f), f.d, .8f, .5f, f.g - .3f, f.g + .16f, KC.Krohv6, new Color32(176, 170, 158, 255));
                    mb.OBox(f.X(1.95f, -.02f), f.d, .48f, .05f, f.g + .16f, f.g + 2.15f, KC.Krohv6, va); mb.OBox(f.X(1.95f, -.05f), f.d, .4f, .05f, f.g + .16f, f.g + 2.06f, KC.LaudValge, new Color32(104, 58, 44, 255), 1); RQ(mb, f, 1.72f, 1.35f, 2.18f, 1.85f, .11f, KC.Krohv6, new Color32(46, 52, 60, 255)); mb.OBox(f.X(2.26f, -.12f), f.d, .05f, .02f, f.g + 1.02f, f.g + 1.05f, KC.Krohv6, new Color32(190, 176, 120, 255));
                }
            }
            mb.OBox(r.X(6.2f, m + .35f), r.d, .27f, .27f, r.g + 4.2f, r.g + 6.0f, KC.Krohv6, new Color32(206, 200, 190, 255)); mb.OBox(r.X(6.2f, m + .35f), r.d, .33f, .33f, r.g + 5.95f, r.g + 6.08f, KC.Krohv6, new Color32(84, 78, 74, 255)); if (far) return;
            KuAken(mb, r, 1.95f, 1.2f, .8f, 1.15f, 2, 2, false, va, va); KuAken(mb, r, 5.3f, 1.25f, .72f, 1.05f, 2, 2, false, va, va); KuAken(mb, r, 8.25f, 1.2f, .8f, 1.15f, 2, 2, false, va, va); KuAken(mb, sw, 3.8f, 1.15f, .78f, 1.2f, 2, 2, false, va, va); KuAken(mb, nw, L + 2.1f - 1.55f, 1.15f, .6f, 1.2f, 2, 2, false, va, va);
            mb.OBox(r.X(L * .5f, -o), r.d, L * .5f + .3f, .06f, r.g + ek - .12f, r.g + ek - .02f, KC.Krohv6, new Color32(150, 146, 140, 255)); mb.Cyl(r.P(.1f, .1f, -.1f), .045f, ek - .1f, 5, KC.Krohv6, new Color32(160, 156, 150, 255)); // vihmarenn ja toru
        }
        void Kodukuur(MB mb, Hoone h, float baseY, bool far)
        {
            var r = Sein(260.8f, -225.1f, 269.5f, -234.5f, baseY + .12f); const float L = 12.8f, W = 5.1f, E = 2.4f, E2 = 2.1f, H = 4.7f, m = 2.6f; h.eave = baseY + E; h.top = baseY + H; var hl = Lin(KO_HALL); var ot = r.Kylg(L, 0, 3); var ov = r.Kylg(0, W, 1); var tg = r.Kylg(L, W, 2);
            RQ(mb, r, 0, -.6f, L, E, 0, KC.LaudValge, hl, 2.6f); RQ(mb, ot, 0, -.6f, W, E2, 0, KC.LaudValge, hl, 2.6f); RQ(mb, ov, 0, -.6f, W, E2, 0, KC.LaudValge, hl, 2.6f); RQ(mb, tg, 0, -.6f, L, E2, 0, KC.LaudValge, hl, 2.6f); mb.Tri(ot.P(0, E2, 0), ot.P(W, E2, 0), ot.P(m, H, 0), ot.n, KC.LaudValge, hl); mb.Tri(ov.P(0, E2, 0), ov.P(W, E2, 0), ov.P(W - m, H, 0), ov.n, KC.LaudValge, hl);
            var pr = new Color32(142, 84, 74, 255); Plekk(mb, r.P(-.3f, E - .3f, -.35f), r.P(L + .3f, E - .3f, -.35f), r.P(L + .3f, H + .05f, m), r.P(-.3f, H + .05f, m), .04f, 201, far, pr, KO_ROOST); Plekk(mb, r.P(L + .3f, E2 - .3f, W + .35f), r.P(-.3f, E2 - .3f, W + .35f), r.P(-.3f, H + .05f, m), r.P(L + .3f, H + .05f, m), .04f, 231, far, pr, KO_ROOST); mb.OBox(r.X(6.4f, m + .4f), r.d, .25f, .25f, r.g + 4, r.g + 5.6f, KC.Krohv6, new Color32(214, 208, 198, 255)); if (far) return;
            for (float u = .2f; u < L; u += 1.6f) { mb.OBox(r.X(u, 0), r.d, .05f, .03f, r.g - .4f, r.g + E, KC.LaudValge, new Color32(96, 82, 70, 255)); mb.OBox(tg.X(u, 0), r.d, .05f, .03f, r.g - .4f, r.g + E2, KC.LaudValge, new Color32(96, 82, 70, 255)); } // püstliistud
            var kr = Lin(KO_ROH); mb.OBox(r.X(11.75f, -.03f), r.d, .42f, .04f, r.g, r.g + 1.95f, KC.LaudValge, kr, 1); mb.OBox(r.X(11.75f, -.06f), r.d, .46f, .02f, r.g + 1.95f, r.g + 2.05f, KC.Krohv6, KO_VALGE); foreach (var q in new[] { .4f, 1.5f }) RQ(mb, r, 11.36f, q, 12.14f, q + .12f, .085f, KC.Krohv6, Korda(kr, .7f)); mb.OBox(r.X(3.9f, -.03f), r.d, .55f, .04f, r.g, r.g + 1.9f, KC.LaudValge, new Color32(112, 66, 52, 255)); KuAken(mb, r, 6.1f, 1.1f, .8f, .7f, 2, 1, false, KO_VALGE, KO_VALGE);
            // küttepuuriit seina ääres
            {
                float a = 7.5f, b = 10.9f; mb.OBox(r.X((a + b) * .5f, -.32f), r.d, (b - a) * .5f, .28f, r.g - .1f, r.g + 1.35f, KC.Krohv6, Lin(new Color32(74, 56, 42, 255)));
                for (int j = 0; j < 8; j++) for (float u = a + .1f; u < b; u += .16f) { float w = .062f + .03f * Hs(j, (int)(u * 50)), y = .05f + j * .165f, x = u + (j & 1) * .09f; byte q = (byte)(150 + 56 * Hs(j + 3, (int)(u * 31))); mb.Quad(r.P(x - w, y + w, -.61f), r.P(x, y - w * .2f, -.61f), r.P(x + w, y + w, -.61f), r.P(x, y + w * 2, -.61f), r.n, KC.Krohv6, Lin(new Color32(q, (byte)(q * .82f), (byte)(q * .6f), 255))); }
            }
            // tagumised madalad kuurid ja lapiline onn
            void Onn(float x, float z, float hl2, float hw, float hh, Color32 c, Color32 kat) { var p = new Vector3(x, 0, z); float y = GY(new Vector2(x, z)); mb.OBox(p, r.d, hl2, hw, y - .5f, y + hh, KC.LaudValge, c, 2); mb.OBox(p, r.d, hl2 + .18f, hw + .18f, y + hh, y + hh + .09f, KC.Krohv6, kat); }
            Onn(269.4f, -222.8f, 2.1f, 1.5f, 2.1f, Korda(KO_HALL, .8f), new Color32(104, 98, 96, 255)); Onn(266.6f, -219.9f, 1.5f, 1, 1.9f, KO_HALL, new Color32(214, 210, 202, 255)); Onn(258.6f, -226.8f, 1.4f, 1.3f, 1.9f, new Color32(128, 150, 166, 255), new Color32(178, 112, 84, 255)); { float y = GY(new Vector2(258.6f, -226.8f)) + 2.0f; mb.OBox(new Vector3(258.9f, 0, -226.6f), r.d, .8f, 1.4f, y, y + .03f, KC.Krohv6, new Color32(206, 190, 174, 255)); }
        }
        /// õu: hekk, aiad, valge müür, koerakuut, lõkkekoht, peenar, laud, post
        void KoduOu(MB mb, Raam r)
        {
            float G(float x, float z) { return GY(new Vector2(x, z)); }
            void Aed(float h, KC k, Color32 c, float paks, params float[] q) { for (int i = 0; i + 3 < q.Length; i += 2) { var a = new Vector3(q[i], 0, q[i + 1]); var b = new Vector3(q[i + 2], 0, q[i + 3]); float L = (b - a).magnitude; int n = Mathf.CeilToInt(L / 2.5f); for (int j = 0; j < n; j++) { var p = Vector3.Lerp(a, b, (j + .5f) / n); float y = G(p.x, p.z); mb.OBox(p, (b - a) / L, L / n * .5f + .02f, paks, y - .4f, y + h, k, c, 1.6f); } } }
            Aed(1.15f, KC.Krohv6, new Color32(216, 212, 204, 255), .12f, 244.2f, -238.8f, 255, -249, 266, -259.6f); Aed(1.45f, KC.LaudValge, new Color32(214, 208, 198, 255), .05f, 253.1f, -238, 253.5f, -241, 254.8f, -243.6f, 256.9f, -246.1f); Aed(1.35f, KC.LaudValge, new Color32(150, 138, 122, 255), .04f, 260.4f, -221.8f, 257.2f, -225.4f, 256, -229, 255.2f, -232.5f, 253.2f, -237.4f);
            // tänavaaed: postid ja kaks latti
            {
                var a = new Vector3(283.4f, 0, -239.4f); var b = new Vector3(290.6f, 0, -230.2f); var d = (b - a).normalized; float L = (b - a).magnitude; int n = 6;
                for (int i = 0; i <= n; i++) { var p = a + d * (L * i / n); float y = G(p.x, p.z); mb.OBox(p, d, .06f, .06f, y - .3f, y + 1.15f, KC.LaudValge, new Color32(116, 92, 70, 255)); if (i == n) break; var c = p + d * (L / n * .5f); foreach (var q in new[] { .45f, .9f }) mb.OBox(c, d, L / n * .5f, .02f, y + q, y + q + .12f, KC.LaudValge, new Color32(134, 108, 82, 255)); }
            }
            // kollakasroheline hekk maja ja tänava vahel
            for (int i = 0; i < 11; i++) { var p = r.X(.8f + i * 1.12f, -2.5f - .3f * Hs(i, 5)); p.y = G(p.x, p.z); float hh = 1.15f + .6f * Hs(i, 8), cr = .75f + .25f * Hs(i, 9); var c = p + Vector3.up * hh * .5f; var rr = new Vector3(cr, hh * .55f, cr); mb.Lump(c, rr * .8f, 5, KC.LehtTume, new Color32(84, 92, 40, 255), i); if (lehtMB != null) lehtMB.Lehed(c, rr, 12, i % 3 == 0 ? new Color32(214, 206, 96, 255) : new Color32(168, 180, 84, 255), i * 7 + 3, .6f); }
            // roheline koerakuut
            {
                var p = new Vector3(261.4f, 0, -246.2f); float y = G(p.x, p.z); var d = new Vector3(.85f, 0, .53f); var n = new Vector3(d.z, 0, -d.x); var gr = Lin(new Color32(48, 136, 94, 255)); mb.OBox(p, d, .6f, .45f, y, y + .75f, KC.LaudValge, gr, 1.4f); Vector3 K(float u, float h, float v) { return p + d * u + n * v + Vector3.up * (y + h); }
                mb.Quad(K(-.2f, .05f, .46f), K(.2f, .05f, .46f), K(.2f, .55f, .46f), K(-.2f, .55f, .46f), n, KC.Krohv6, new Color32(26, 24, 22, 255)); foreach (var s in new[] { -1f, 1f }) { mb.Quad(K(-.72f, .66f, s * .6f), K(.72f, .66f, s * .6f), K(.72f, 1.12f, 0), K(-.72f, 1.12f, 0), (n * s + Vector3.up * 1.2f).normalized, KC.LaudValge, gr, 1.4f); mb.Tri(K(s * .6f, .75f, -.45f), K(s * .6f, .75f, .45f), K(s * .6f, 1.1f, 0), d * s, KC.LaudValge, gr); }
            }
            // lõkkekoht: plaatidest ruut, kivid ja halud; pingid ümber
            {
                var p = new Vector3(260.2f, 0, -235.2f); float y = G(p.x, p.z); var d = new Vector3(.8f, 0, .6f); var n = new Vector3(d.z, 0, -d.x); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) mb.OBox(p + d * (i * .96f) + n * (j * .96f), d, .46f, .46f, y - .2f, y + .05f, KC.Krohv6, Korda(new Color32(186, 178, 166, 255), .9f + .12f * Hs(i + 5, j + 5)));
                for (int i = 0; i < 9; i++) { float a = i * .698f; mb.Lump(p + new Vector3(Mathf.Cos(a) * .55f, y + .1f, Mathf.Sin(a) * .55f), new Vector3(.17f, .13f, .17f), 4, KC.Krohv6, new Color32(140, 134, 126, 255), i); }
                for (int i = 0; i < 4; i++) { float a = i * 1.57f + .3f; var q = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Haru(mb, p + q * .4f + Vector3.up * (y + .08f), p + Vector3.up * (y + .5f), .06f, .05f, new Color32(84, 62, 48, 255)); }
                foreach (var s in new[] { -1f, 1f }) { var q = p + n * (s * 2f); float yy = G(q.x, q.z); mb.OBox(q, d, .8f, .17f, yy + .36f, yy + .44f, KC.LaudValge, new Color32(150, 112, 78, 255)); foreach (var t in new[] { -.6f, .6f }) mb.OBox(q + d * t, d, .12f, .14f, yy - .1f, yy + .36f, KC.LaudValge, new Color32(112, 84, 60, 255)); }
            }
            // palkidega peenar, valge laud, palgijupp
            {
                var p = new Vector3(257.2f, 0, -241.2f); float y = G(p.x, p.z); var d = new Vector3(.64f, 0, -.77f); var n = new Vector3(d.z, 0, -d.x); mb.OBox(p, d, 1.9f, .85f, y - .2f, y + .12f, KC.Krohv6, new Color32(96, 78, 62, 255)); foreach (var s in new[] { -1f, 1f }) { mb.OBox(p + n * (s * .9f), d, 2, .1f, y - .1f, y + .24f, KC.LaudValge, new Color32(104, 84, 66, 255)); mb.OBox(p + d * (s * 1.95f), d, .1f, .9f, y - .1f, y + .24f, KC.LaudValge, new Color32(104, 84, 66, 255)); }
                for (int i = 0; i < 6; i++) { var q = p + d * (-1.5f + i * .6f) + n * ((i & 1) * .6f - .3f); mb.Lump(q + Vector3.up * (y + .25f), new Vector3(.2f, .18f, .2f), 4, KC.LehtKevad, new Color32(120, 160, 80, 255), i); mb.Lump(q + Vector3.up * (y + .45f), new Vector3(.09f, .07f, .09f), 4, KC.Krohv6, i % 3 == 0 ? new Color32(226, 70, 60, 255) : i % 3 == 1 ? new Color32(244, 204, 70, 255) : new Color32(236, 226, 234, 255), i); }
            }
            {
                var p = new Vector3(260, 0, -241.2f); float y = G(p.x, p.z); var d = new Vector3(.77f, 0, .64f); mb.OBox(p, d, .75f, .42f, y + .66f, y + .72f, KC.LaudValge, new Color32(214, 206, 192, 255)); foreach (var s in new[] { -1f, 1f }) foreach (var t in new[] { -1f, 1f }) mb.OBox(p + d * (s * .65f) + new Vector3(d.z, 0, -d.x) * (t * .33f), d, .04f, .04f, y - .1f, y + .66f, KC.LaudValge, new Color32(160, 148, 132, 255));
                var q2 = new Vector3(264.2f, 0, -249.2f); float y2 = G(q2.x, q2.z); mb.OBox(q2, new Vector3(.8f, 0, -.6f), .8f, .18f, y2, y2 + .36f, KC.LaudValge, new Color32(92, 70, 54, 255));
            }
            // vaadid maja ja kuuri vahel, elektripost
            mb.Cyl(new Vector3(271.4f, G(271.4f, -233.4f), -233.4f), .29f, .88f, 8, KC.Krohv6, new Color32(52, 92, 150, 255)); mb.Cyl(new Vector3(272.3f, G(272.3f, -233), -233), .29f, .88f, 8, KC.Krohv6, new Color32(168, 48, 48, 255));
            { var p = new Vector3(287, G(287, -234.6f), -234.6f); mb.Cyl(p, .12f, 8, 6, KC.LaudValge, new Color32(120, 102, 84, 255)); mb.OBox(p, new Vector3(.79f, 0, -.61f), .6f, .05f, p.y + 7.4f, p.y + 7.52f, KC.LaudValge, new Color32(110, 94, 78, 255)); }
        }
    }
}
