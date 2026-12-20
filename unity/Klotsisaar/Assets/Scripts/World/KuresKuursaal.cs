// 02.12 Kuressaare kuursaal Wikimedia Commonsi fotode järgi („Kuressaare Kuursaal front“, „… from the bridge“, „Kuressaare – panoramio (2)“); mõõdud Maa-ameti LOD2-st.
// Kollane rõhtlaudis, valged vööd, roosakashall sokkel, kaks viilu, veranda pitsiga, vaatetorn, terrassi päikesevarjud, kolmeharulised laternad.
using UnityEngine;
using System.Collections.Generic;

namespace Klotsi
{
    public partial class Kures
    {
        const long KUURSAAL = 50773604;
        /// kohalik raam: u = esikülge pidi (vaataja vasakult), v = maja sisse, y = kõrgus maapinnast
        struct Raam
        {
            public Vector3 o, d, n; public float g;
            public Raam(Vector3 o, Vector3 d, float g) { this.o = o; this.d = d; n = new Vector3(d.z, 0, -d.x); this.g = g; }
            public Vector3 P(float u, float y, float v) { return o + d * u - n * v + Vector3.up * (g + y); }
            public Vector3 X(float u, float v) { return o + d * u - n * v; }
            /// sama maja külgsein: algus (u, v), suund pööratud 90° kaupa (1 = vasak külg, 2 = taga, 3 = parem külg)
            public Raam Kylg(float u, float v, int k) { var q = X(u, v); return new Raam(q, k == 1 ? n : k == 2 ? -d : -n, g); }
        }
        static readonly Color32 KU_KOLL = new Color32(222, 180, 98, 255), KU_VALGE = new Color32(222, 216, 204, 255), KU_ROOSA = new Color32(158, 126, 114, 255), KU_PLEKK = new Color32(196, 202, 206, 255), KU_ROOST = new Color32(168, 96, 66, 255);
        static void RQ(MB mb, Raam r, float u0, float y0, float u1, float y1, float o, KC k, Color32 c, float tile = 0) { mb.Quad(r.P(u0, y0, -o), r.P(u1, y0, -o), r.P(u1, y1, -o), r.P(u0, y1, -o), r.n, k, c, tile); }
        /// püstlaudis (laudade muster pööratud)
        static void RPyst(MB mb, Raam r, float u0, float y0, float u1, float y1, float o, Color32 c) { mb.Quad(r.P(u1, y0, -o), r.P(u1, y1, -o), r.P(u0, y1, -o), r.P(u0, y0, -o), r.n, KC.LaudValge, c, 1.8f); }
        /// valgete raamidega aken: piirdelaud, ruudustik; yl = ülemine peenike osa (veranda-aeg), avatud = 0
        static void KuAken(MB mb, Raam r, float uc, float y0, float w, float h, int lai, int ridu, bool yl, Color32 piire, Color32 raam)
        {
            float a = uc - w * .5f, b = uc + w * .5f, t = .13f; mb.OBox(r.X(uc, -.02f), r.d, w * .5f + t, .045f, r.g + y0 - t, r.g + y0, KC.Krohv6, piire); mb.OBox(r.X(uc, -.03f), r.d, w * .5f + t + .05f, .07f, r.g + y0 + h, r.g + y0 + h + t, KC.Krohv6, piire); foreach (var s in new[] { -1f, 1f }) mb.OBox(r.X(uc + s * (w * .5f + t * .5f), -.02f), r.d, t * .5f, .045f, r.g + y0, r.g + y0 + h, KC.Krohv6, piire);
            RQ(mb, r, a, y0, b, y0 + h, .015f, KC.Krohv6, new Color32(40, 46, 54, 255)); float f = .05f, yo = yl ? y0 + h * .7f : y0 + h; RQ(mb, r, a, y0, a + f, y0 + h, .03f, KC.Krohv6, raam); RQ(mb, r, b - f, y0, b, y0 + h, .03f, KC.Krohv6, raam); RQ(mb, r, a, y0, b, y0 + f, .03f, KC.Krohv6, raam); RQ(mb, r, a, y0 + h - f, b, y0 + h, .03f, KC.Krohv6, raam);
            for (int i = 1; i < lai; i++) { float u = Mathf.Lerp(a, b, i / (float)lai), q = i * 2 == lai ? .035f : .016f; RQ(mb, r, u - q, y0, u + q, yo, .03f, KC.Krohv6, raam); } for (int j = 1; j < ridu; j++) { float y = Mathf.Lerp(y0, yo, j / (float)ridu); RQ(mb, r, a, y - .016f, b, y + .016f, .03f, KC.Krohv6, raam); }
            if (yl) { RQ(mb, r, a, yo - .04f, b, yo + .04f, .032f, KC.Krohv6, raam); int m = Mathf.RoundToInt(w / .17f); for (int i = 1; i < m; i++) { float u = Mathf.Lerp(a, b, i / (float)m); RQ(mb, r, u - .014f, yo, u + .014f, y0 + h, .03f, KC.Krohv6, raam); } RQ(mb, r, a, y0 + h * .85f - .014f, b, y0 + h * .85f + .014f, .03f, KC.Krohv6, raam); }
        }
        /// laudissein: sokkel püstlauast, kollane laudis, nurgalauad ja vööd; viil = harja lisakõrgus keskel
        void KuSein(MB mb, Raam r, float L, float h, float viil, bool ilus, bool far)
        {
            var kk = Lin(KU_KOLL); var va = KU_VALGE; RQ(mb, r, 0, far ? -.8f : .9f, L, h, 0, KC.LaudValge, kk, far ? 8 : 2.4f); if (viil > 0) { mb.Tri(r.P(0, h, 0), r.P(L, h, 0), r.P(L * .5f, h + viil, 0), r.n, KC.LaudValge, kk); }
            if (far) return; RPyst(mb, r, 0, -.8f, L, .9f, .01f, Lin(KU_ROOSA)); void Vo(float y, float q) { mb.OBox(r.X(L * .5f, -.02f), r.d, L * .5f + .05f, .05f, r.g + y, r.g + y + q, KC.Krohv6, va); } Vo(.88f, .1f); if (h > 6) { Vo(4.75f, .2f); Vo(h - .02f, .2f); } foreach (var u in new[] { .09f, L - .09f }) mb.OBox(r.X(u, -.02f), r.d, .1f, .055f, r.g + .9f, r.g + h, KC.Krohv6, va);
            if (viil > 0 && ilus)
            {   // fotol viilus roosakas püstlaudisega kolmnurk valges raamis, pilastrid ja kaks rida kolme aknaga
                float b = 1.75f, hv = viil - .75f; Vector3 A = r.P(b, h + .28f, -.03f), B = r.P(L - b, h + .28f, -.03f), C = r.P(L * .5f, h + hv, -.03f); mb.Tri(A, B, C, r.n, KC.Krohv6, Lin(KU_ROOSA)); void Li(Vector3 p, Vector3 q) { var up = Vector3.up * .16f; mb.Quad(p, q, q + up, p + up, r.n, KC.Krohv6, va); } Li(A + r.n * .03f, C + r.n * .03f); Li(C + r.n * .03f, B + r.n * .03f);
                for (float u = b + .5f; u < L - b - .3f; u += .3f) { float y = h + .28f + (hv - .28f) * (1 - Mathf.Abs(u - L * .5f) / (L * .5f - b)); mb.Quad(r.P(u, h + .3f, -.036f), r.P(u + .025f, h + .3f, -.036f), r.P(u + .025f, y, -.036f), r.P(u, y, -.036f), r.n, KC.Krohv6, new Color32(84, 62, 56, 255)); }
                foreach (var u in new[] { L * .135f, L * .855f }) mb.OBox(r.X(u, -.02f), r.d, .13f, .06f, r.g + .3f, r.g + h, KC.Krohv6, va); Vo(7.0f - (7.75f - h), .07f);
                for (int i = 0; i < 3; i++) { float u = L * (.295f + i * .2f); KuAken(mb, r, u, 1.15f, 1.45f, 3.0f, 4, 2, true, Lin(KU_ROOSA), va); KuAken(mb, r, u, 5.15f, 1.4f, 1.65f, 4, 3, false, Lin(KU_ROOSA), va); }
            }
        }
        /// plekk-katuse tahk valtsidega ja (fotol) roostelaikudega; a-b räästas, c-d hari (c on b kohal)
        static void Plekk(MB mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float rooste, int seed, bool far, Color32? pohi = null, Color32? laik = null)
        {
            var n = Vector3.Cross(b - a, d - a).normalized; if (n.y < 0) n = -n; var pk = pohi ?? KU_PLEKK; var lk = laik ?? KU_ROOST; mb.Quad(a, b, c, d, n, KC.Krohv6, Lin(pk), far ? 0 : 4); if (far) return; float L = (b - a).magnitude; int m = Mathf.Max(1, Mathf.RoundToInt(L / .62f)); var e = (b - a) / L;
            for (int i = 0; i <= m; i++) { float f = i / (float)m; var p = Vector3.Lerp(a, b, f); var q = Vector3.Lerp(d, c, f); var w = e * .022f; var o = n * .03f; mb.Quad(p - w + o, p + w + o, q + w + o, q - w + o, n, KC.Krohv6, Lin(new Color32((byte)(pk.r * .72f), (byte)(pk.g * .72f), (byte)(pk.b * .72f), 255))); }
            if (rooste > 0) for (int i = 0; i < m; i++) for (int j = 0; j < 5; j++) if (Hs(seed + i, j) < rooste) { float f0 = i / (float)m, f1 = (i + 1) / (float)m, t0 = j / 5f + Hs(seed + i, j + 9) * .06f, t1 = t0 + .1f + Hs(seed + i, j + 17) * .12f; Vector3 Q(float f, float t) { return Vector3.Lerp(Vector3.Lerp(a, b, f), Vector3.Lerp(d, c, f), Mathf.Min(1, t)) + n * .015f; } mb.Quad(Q(f0, t0), Q(f1, t0), Q(f1, t1), Q(f0, t1), n, KC.Krohv6, Lin(lk)); }
            var rs = new Color32(92, 98, 104, 255); mb.Quad(a, b, b - Vector3.up * .14f, a - Vector3.up * .14f, new Vector3(n.x, 0, n.z).normalized, KC.Krohv6, rs);
        }
        /// viilkatusega plokk: u0..u1 laius, v0..v1 sügavus, hari v-suunas (ees ja taga viil)
        void KuViil(MB mb, Raam r, float u0, float u1, float v0, float v1, float h, float viil, float rooste, int seed, bool far)
        {
            float um = (u0 + u1) * .5f, o = .45f, k = viil / (um - u0) * o; Plekk(mb, r.P(u0 - o, h - k, v1 + o), r.P(u0 - o, h - k, v0 - o), r.P(um, h + viil + .06f, v0 - o), r.P(um, h + viil + .06f, v1 + o), rooste, seed, far); Plekk(mb, r.P(u1 + o, h - k, v0 - o), r.P(u1 + o, h - k, v1 + o), r.P(um, h + viil + .06f, v1 + o), r.P(um, h + viil + .06f, v0 - o), rooste, seed + 50, far); if (far) return;
            foreach (var v in new[] { v0 - o, v1 + o }) foreach (var s in new[] { u0 - o, u1 + o }) { var a = r.P(s, h - k, v); var b = r.P(um, h + viil + .06f, v); var up = Vector3.up * .22f; mb.Quad(a - up, b - up, b, a, v < (v0 + v1) * .5f ? r.n : -r.n, KC.Krohv6, new Color32(150, 150, 144, 255)); } // viilulaud
        }
        void Kuursaal(MB mb, Hoone h, float baseY, bool far)
        {
            var r = new Raam(new Vector3(-372.3f, 0, -416f), new Vector3(-.996f, 0, -.089f), baseY + .15f); h.eave = baseY + 8; h.top = baseY + 17.5f;
            const float A0 = 3.6f, A1 = 14.85f, B0 = 28.4f, B1 = 39.3f, D = 25; Color32 va = KU_VALGE, ro = Lin(KU_ROOSA), kk = Lin(KU_KOLL);
            KuSein(mb, new Raam(r.X(A0, 0), r.d, r.g), A1 - A0, 7.7f, 2.6f, true, far); KuSein(mb, new Raam(r.X(B0, 0), r.d, r.g), B1 - B0, 7.85f, 2.6f, true, far); // viilud ees
            KuSein(mb, r.Kylg(A0, D, 1), D, 7.7f, 0, false, far); KuSein(mb, r.Kylg(A1, 0, 3), D, 7.7f, 0, false, far); KuSein(mb, r.Kylg(B0, D, 1), D, 7.85f, 0, false, far); KuSein(mb, r.Kylg(B1, 0, 3), D, 7.85f, 0, false, far);
            var ta = r.Kylg(A1, D, 2); var tb = r.Kylg(B1, D, 2); KuSein(mb, ta, A1 - A0, 7.7f, 2.6f, false, far); KuSein(mb, tb, B1 - B0, 7.85f, 2.6f, false, far); KuViil(mb, r, A0, A1, 0, D, 7.7f, 2.6f, .16f, 11, far); KuViil(mb, r, B0, B1, 0, D, 7.85f, 2.6f, .03f, 23, far);
            // keskosa: veranda ees (v 0..3,2), madal viilkatus harjaga u-suunas
            float ym = 6.9f, vm = 11.5f, vt = 22; Plekk(mb, r.P(A1, 4.75f, -.35f), r.P(B0, 4.75f, -.35f), r.P(B0, ym, vm), r.P(A1, ym, vm), .4f, 37, far); Plekk(mb, r.P(B0, 4.9f, vt + .35f), r.P(A1, 4.9f, vt + .35f), r.P(A1, ym, vm), r.P(B0, ym, vm), .36f, 61, far);
            var sv = new Raam(r.X(A1, 3.2f), r.d, r.g); float M = B0 - A1; RQ(mb, sv, 0, -.5f, M, 4.9f, 0, KC.LaudValge, kk, 2.4f); var tk = r.Kylg(B0, vt, 2); KuSein(mb, tk, M, 5, 0, false, far);
            // vaatetorn läänes
            { float t0 = 39.3f, t1 = 44.1f, w0 = 4.2f, w1 = 9.8f; var e1 = new Raam(r.X(t0, w0), r.d, r.g); var e2 = r.Kylg(t1, w0, 3); var e3 = r.Kylg(t1, w1, 2); var e4 = r.Kylg(t0, w1, 1); foreach (var e in new[] { e1, e2, e3, e4 }) { float L = e.d == r.d || e.d == -r.d ? t1 - t0 : w1 - w0; RQ(mb, e, 0, -.8f, L, 11.1f, 0, KC.LaudValge, kk, far ? 8 : 2.4f); if (far) continue; foreach (var u in new[] { .09f, L - .09f }) mb.OBox(e.X(u, -.02f), e.d, .1f, .055f, e.g + .9f, e.g + 11.1f, KC.Krohv6, va); mb.OBox(e.X(L * .5f, -.02f), e.d, L * .5f, .05f, e.g + 5, e.g + 5.2f, KC.Krohv6, va); RPyst(mb, e, 0, -.8f, L, .9f, .01f, ro); KuAken(mb, e, L * .5f, 6.2f, .75f, 1.3f, 2, 3, false, ro, va); }
              var c = r.X((t0 + t1) * .5f, (w0 + w1) * .5f); float a = (t1 - t0) * .5f, b = (w1 - w0) * .5f; mb.OBox(c, r.d, a + .55f, b + .55f, r.g + 11.0f, r.g + 11.35f, KC.Krohv6, va); foreach (var s in new[] { -1f, 1f }) { mb.OBox(c + r.d * (s * (a + .1f)), r.d, .06f, b + .16f, r.g + 11.35f, r.g + 12.4f, KC.LaudValge, ro, 1.2f); mb.OBox(c + r.n * (s * (b + .1f)), r.d, a + .16f, .06f, r.g + 11.35f, r.g + 12.4f, KC.LaudValge, ro, 1.2f); }
              for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Vector3 K(int q, float y, float o) { return c + r.d * ((q == 0 || q == 3 ? -1 : 1) * (a + o)) + r.n * ((q < 2 ? 1 : -1) * (b + o)) + Vector3.up * (r.g + y); } var p = K(i, 0, .1f); var q2 = K(j, 0, .1f); var d = (q2 - p); float L = d.magnitude; d /= L; int m = far ? 1 : 4; var n = Vector3.Cross(Vector3.up, d); if (Vector3.Dot(n, (p + q2) * .5f - c) < 0) n = -n; for (int x = 0; x < (far ? 1 : m); x++) { mb.OBox(p + d * (L * x / m), d, .07f, .07f, r.g + 11.3f, r.g + 14.9f, KC.Krohv6, va); if (far) continue; void Kald(float u0, float y0, float u1, float y1) { var A = new Vector3(p.x, r.g + y0, p.z) + d * u0; var B = new Vector3(p.x, r.g + y1, p.z) + d * u1; var w = Vector3.up * .05f; mb.Quad(A - w, B - w, B + w, A + w, n, KC.Krohv6, va); mb.Quad(A - w, B - w, B + w, A + w, -n, KC.Krohv6, va); } float s = L / m; Kald(s * x, 14.1f, s * (x + .5f), 14.85f); Kald(s * (x + 1), 14.1f, s * (x + .5f), 14.85f); } if (!far) foreach (var y in new[] { 12.4f, 12.95f, 14.8f }) mb.OBox((p + q2) * .5f, d, L * .5f, .05f, r.g + y, r.g + y + .09f, KC.Krohv6, va); var ap = c + Vector3.up * (r.g + 16.7f); var pa = K(i, 14.85f, .65f); var pb = K(j, 14.85f, .65f); mb.Tri(pa, pb, ap, (n * 1.8f + Vector3.up * 3).normalized, KC.Krohv6, Lin(new Color32(188, 176, 166, 255))); mb.Tri(pa, pb, ap - Vector3.up * .1f, Vector3.down, KC.Krohv6, new Color32(80, 74, 68, 255)); }
              mb.Cyl(c + Vector3.up * (r.g + 16.5f), .05f, .9f, 4, KC.Krohv6, new Color32(60, 64, 66, 255)); mb.Lump(c + Vector3.up * (r.g + 17.5f), Vector3.one * .2f, 5, KC.Krohv6, new Color32(60, 64, 66, 255), 1);
              var ma = new Raam(r.X(t0, w1), r.d, r.g); Plekk(mb, r.P(45.3f, 4.6f, w1), r.P(45.3f, 4.6f, 20.4f), r.P(39.3f, 6f, 20.4f), r.P(39.3f, 6f, w1), .1f, 5, far); KuSein(mb, r.Kylg(45, w1, 3), 20.2f - w1, 4.7f, 0, false, far); KuSein(mb, r.Kylg(45, 20.2f, 2), 5.7f, 4.7f, 0, false, far); KuSein(mb, new Raam(r.X(44.1f, w1), r.d, r.g), .9f, 4.7f, 0, false, true); }
            // idakülg: kaks madalat juurdeehitust viiluga itta ja kahekorruseline ristviil nende vahel (foto 13)
            void Ida(float v0, float v1, float u, float eh, float vh, int aknaid) { var e = r.Kylg(u, v1, 1); float L = v1 - v0; KuSein(mb, e, L, eh, vh, false, far); KuSein(mb, new Raam(r.X(u, v0), r.d, r.g), A0 - u, eh, 0, false, far); KuSein(mb, r.Kylg(A0, v1, 2), A0 - u, eh, 0, false, far); float vk = (v0 + v1) * .5f, o = .35f; Plekk(mb, r.P(u - o, eh, v0 - o), r.P(A0 + .4f, eh, v0 - o), r.P(A0 + .4f, eh + vh + .05f, vk), r.P(u - o, eh + vh + .05f, vk), .06f, 71, far); Plekk(mb, r.P(A0 + .4f, eh, v1 + o), r.P(u - o, eh, v1 + o), r.P(u - o, eh + vh + .05f, vk), r.P(A0 + .4f, eh + vh + .05f, vk), .06f, 73, far); if (far) return; if (v0 < 1) KuAken(mb, new Raam(r.X(u, v0), r.d, r.g), (A0 - u) * .5f, 1.4f, 1.3f, 1.9f, 3, 3, false, ro, va); for (int i = 0; i < aknaid; i++) { float x = L * (i + .5f) / aknaid; KuAken(mb, e, x, 1.4f, .95f, 1.9f, 2, 3, false, ro, va); if (eh > 6) KuAken(mb, e, x, 5.5f, .85f, 1.5f, 2, 4, false, ro, va); } }
            Ida(.2f, 7.2f, 0, 4.8f, 1.3f, 2); Ida(9, 16, 1.3f, 7.5f, 1.8f, 2); Ida(18, 24.8f, -.4f, 4.8f, 1.3f, 2);
            if (far) return;
            // veranda: postid, laineline pitslaud ja diagonaalid räästa all, madal piire, tagaseina uksed-aknad
            int np = 7; mb.OBox(r.X((A1 + B0) * .5f, 1.5f), r.d, M * .5f, 1.75f, r.g - .6f, r.g + .18f, KC.Krohv6, new Color32(168, 158, 142, 255)); mb.OBox(r.X((A1 + B0) * .5f, .05f), r.d, M * .5f, .07f, r.g + 4.35f, r.g + 4.72f, KC.LaudValge, ro, 1.4f);
            for (int i = 0; i <= np; i++) { float u = A1 + .1f + (M - .2f) * i / np; mb.OBox(r.X(u, .05f), r.d, .08f, .08f, r.g, r.g + 4.5f, KC.Krohv6, va); if (i == np) break; float s = (M - .2f) / np; void Kald(float x0, float y0, float x1, float y1, float w) { mb.Quad(r.P(x0, y0 - w, -.06f), r.P(x1, y1 - w, -.06f), r.P(x1, y1 + w, -.06f), r.P(x0, y0 + w, -.06f), r.n, KC.Krohv6, va); } Kald(u, 3.5f, u + s * .5f, 4.25f, .055f); Kald(u + s, 3.5f, u + s * .5f, 4.25f, .055f); Kald(u, 4.6f, u + s * .5f, 4.0f, .04f); Kald(u + s, 4.6f, u + s * .5f, 4.0f, .04f);
                for (int q = 0; q < 10; q++) { float f = (q + .5f) / 10, x = u + s * f, y = 3.42f + .75f * (1 - Mathf.Abs(f - .5f) * 2); mb.Tri(r.P(x - s * .05f, y, -.07f), r.P(x + s * .05f, y, -.07f), r.P(x, y - .16f, -.07f), r.n, KC.Krohv6, va); } if (i < 2 || i > 4) mb.OBox(r.X(u + s * .5f, .05f), r.d, s * .5f, .04f, r.g + .18f, r.g + .95f, KC.LaudValge, ro, 1.2f); }
            mb.Quad(r.P(A1, 4.7f, 3.25f), r.P(B0, 4.7f, 3.25f), r.P(B0, 4.68f, -.3f), r.P(A1, 4.68f, -.3f), Vector3.down, KC.LaudValge, KU_VALGE, 1.6f); // veranda lagi
            for (int i = 0; i < 5; i++) { float u = M * (i + .5f) / 5; if (i == 1 || i == 3) { mb.OBox(sv.X(u, -.03f), sv.d, .62f, .05f, sv.g + .18f, sv.g + 3.1f, KC.Krohv6, va); RQ(mb, sv, u - .45f, 1.3f, u + .45f, 2.9f, .09f, KC.Krohv6, new Color32(44, 48, 54, 255)); } else KuAken(mb, sv, u, 1.1f, 1.5f, 2.2f, 4, 3, false, ro, va); }
            // lõunakülg (terrass): aknad, valge uks, ärkel keskel
            float la = A1 - A0, lb = B1 - B0; foreach (var f in new[] { .2f, .52f, .74f }) KuAken(mb, ta, la * f, 5.3f, 1.05f, 1.75f, 2, 3, false, ro, va); KuAken(mb, ta, la * .36f, 1.2f, 1.1f, 2.0f, 2, 3, false, ro, va); KuAken(mb, ta, la * .76f, 1.2f, 1.1f, 2.0f, 2, 3, false, ro, va); mb.OBox(ta.X(la * .56f, -.04f), ta.d, .8f, .06f, ta.g - .3f, ta.g + 2.9f, KC.Krohv6, va); RQ(mb, ta, la * .56f - .6f, 2.2f, la * .56f + .6f, 2.7f, .11f, KC.Krohv6, new Color32(44, 48, 54, 255));
            foreach (var f in new[] { .3f, .68f }) { KuAken(mb, tb, lb * f, 5.4f, .95f, 1.7f, 2, 3, false, ro, va); KuAken(mb, tb, lb * f, 1.3f, .95f, 1.9f, 2, 3, false, ro, va); } foreach (var f in new[] { .14f, .3f, .7f, .86f }) KuAken(mb, tk, M * f, 1.1f, 1.0f, 2.2f, 2, 3, false, ro, va);
            { var c = tk.X(M * .5f, -.9f); mb.OBox(c, tk.d, 1.5f, 1f, tk.g - .5f, tk.g + 4.6f, KC.LaudValge, kk, 2.4f); var e = new Raam(tk.X(M * .5f - 1.5f, -1.9f), tk.d, tk.g); for (int i = 0; i < 3; i++) KuAken(mb, e, .55f + i * .95f, 1.1f, .7f, 2.4f, 2, 3, false, va, va); mb.Cone(new Vector3(c.x, tk.g + 4.6f, c.z), 2.2f, 1.1f, 8, KC.Krohv6, Lin(KU_PLEKK)); }
            foreach (var t in new[] { ta, tb }) { float L = t.o == ta.o ? la : lb, y = t.o == ta.o ? 9 : 9.1f; foreach (var s in new[] { -.45f, .45f }) { RQ(mb, t, L * .5f + s - .28f, y, L * .5f + s + .28f, y + .5f, .02f, KC.Krohv6, new Color32(150, 104, 44, 255)); for (int i = 0; i < 4; i++) RQ(mb, t, L * .5f + s - .28f, y + .06f + i * .12f, L * .5f + s + .28f, y + .1f + i * .12f, .03f, KC.Krohv6, new Color32(206, 162, 84, 255)); } }
            // terrassi valged päikesevarjud, lauad ja valged lillevaasid (ortofoto: kaks rida)
            for (int i = 0; i < 6; i++)
            {
                var p = r.X(13.2f + (i % 4) * 4.3f + (i > 3 ? 2 : 0), i < 4 ? 29.2f : 25.2f); p.y = GY(new Vector2(p.x, p.z)); mb.Cyl(p, .05f, 3.1f, 5, KC.Krohv6, new Color32(120, 120, 118, 255)); for (int q = 0; q < 4; q++) { Vector3 K(int k) { return p + r.d * ((k % 4 == 0 || k % 4 == 3 ? -1 : 1) * 2.05f) + r.n * ((k % 4 < 2 ? 1 : -1) * 2.05f) + Vector3.up * 2.45f; } var a = K(q); var b = K(q + 1); var n = ((a + b) * .5f - p); n.y = 0; n = n.normalized; mb.Tri(a, b, p + Vector3.up * 3.35f, (n * .4f + Vector3.up).normalized, KC.Krohv6, new Color32(236, 234, 228, 255)); mb.Tri(a, b, p + Vector3.up * 3.3f, (Vector3.down + n * .2f).normalized, KC.Krohv6, new Color32(206, 202, 194, 255)); mb.Quad(a, b, b - Vector3.up * .22f, a - Vector3.up * .22f, n, KC.Krohv6, new Color32(228, 226, 220, 255)); }
                foreach (var s in new[] { -1f, 1f }) { var t = p + r.d * (s * 1.1f); mb.Cyl(t, .05f, .7f, 4, KC.Krohv6, new Color32(40, 38, 36, 255)); mb.Cyl(t + Vector3.up * .7f, .42f, .04f, 8, KC.Puit, new Color32(170, 112, 70, 255)); for (int q = 0; q < 2; q++) { var s1 = t + r.n * (q == 0 ? .75f : -.75f); mb.OBox(s1, r.d, .2f, .2f, p.y + .4f, p.y + .46f, KC.Puit, new Color32(176, 116, 72, 255)); mb.OBox(s1 + r.n * (q == 0 ? .2f : -.2f), r.d, .2f, .02f, p.y + .4f, p.y + .88f, KC.Puit, new Color32(176, 116, 72, 255)); foreach (var x in new[] { -.17f, .17f }) mb.OBox(s1 + r.d * x, r.d, .02f, .17f, p.y, p.y + .4f, KC.Krohv6, new Color32(60, 44, 34, 255)); } }
            }
            for (int i = 0; i < 4; i++) { var p = r.X(11 + i * 6.2f, 32); p.y = GY(new Vector2(p.x, p.z)); mb.Cyl(p, .25f, .3f, 8, KC.Krohv6, KU_VALGE); mb.Cone(p + Vector3.up * .3f, .3f, .01f, 8, KC.Krohv6, KU_VALGE); mb.Lump(p + Vector3.up * .55f, new Vector3(.55f, .34f, .55f), 8, KC.Krohv6, new Color32(236, 234, 228, 255), 2); mb.Lump(p + Vector3.up * .95f, new Vector3(.42f, .25f, .42f), 5, KC.LehtTume, new Color32(120, 140, 76, 255), i); }
            // kolmeharulised mustad laternad väljakul (foto)
            foreach (var q in new[] { new Vector2(5.5f, -8), new Vector2(26, -5.5f), new Vector2(41, -5), new Vector2(-6, -14) })
            {
                var p = r.X(q.x, q.y); p.y = GY(new Vector2(p.x, p.z)); var m = new Color32(38, 40, 42, 255); mb.OBox(p, r.d, .55f, .55f, p.y - .1f, p.y + .2f, KC.Krohv6, new Color32(168, 152, 134, 255)); mb.OBox(p, r.d, .38f, .38f, p.y + .2f, p.y + .42f, KC.Krohv6, new Color32(176, 160, 142, 255)); mb.Cyl(p + Vector3.up * .4f, .12f, .7f, 8, KC.Krohv6, m); mb.Cyl(p + Vector3.up * 1.1f, .06f, 2.7f, 6, KC.Krohv6, m);
                for (int i = -1; i <= 1; i++) { var c = p + r.d * (i * .62f); float y = p.y + (i == 0 ? 3.85f : 3.55f); if (i != 0) { mb.OBox(p + r.d * (i * .31f), r.d, .31f, .025f, p.y + 3.4f, p.y + 3.46f, KC.Krohv6, m); } mb.Cyl(new Vector3(c.x, y - .12f, c.z), .03f, .14f, 4, KC.Krohv6, m); mb.OBox(c, r.d, .13f, .13f, y, y + .38f, KC.Krohv6, new Color32(226, 224, 206, 255)); foreach (var s in new[] { -1f, 1f }) foreach (var t in new[] { -1f, 1f }) mb.OBox(c + r.d * (s * .135f) + r.n * (t * .135f), r.d, .018f, .018f, y, y + .4f, KC.Krohv6, m); mb.Cone(new Vector3(c.x, y + .38f, c.z), .23f, .2f, 4, KC.Krohv6, m); }
            }
        }
    }
}
