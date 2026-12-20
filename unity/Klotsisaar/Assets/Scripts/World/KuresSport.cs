// KuresSport.cs – 03.12 (O-295): spordiväljakud OSM-i kohtade järgi (punased tenniseväljakud, padel, jalgpall, rannavolle, linnastaadioni jooksurada),
// veetorn ja punavalge raadiomast fotode 046, 059 ja 072 järgi.
using UnityEngine;
using System.Collections.Generic;

namespace Klotsi
{
    public partial class Kures
    {
        const long VEETORN = 52065358, TAL19 = 52444642, TENNISH = 720386732, TEATER = 52444580;
        // liik (0 tennis, 1 padel, 2 jalgpall, 3 rannavolle, 4 staadioni ring), neli nurka
        static readonly float[][] VALJAKUD = {
            new float[]{0,-179.1f,-1132.1f,-167.9f,-1132.9f,-169.7f,-1156.6f,-180.9f,-1155.8f}, new float[]{0,-161f,-1133.4f,-149.8f,-1134.2f,-151.6f,-1157.9f,-162.8f,-1157f}, new float[]{0,-201.4f,-1128.7f,-190.2f,-1129.5f,-192f,-1153.2f,-203.2f,-1152.4f},
            new float[]{0,-219.1f,-1127.5f,-207.9f,-1128.4f,-209.7f,-1152f,-220.9f,-1151.2f}, new float[]{0,-237.1f,-1126.2f,-225.9f,-1127f,-227.7f,-1150.7f,-238.9f,-1149.9f}, new float[]{0,-206.7f,-1178.1f,-205.9f,-1166.9f,-229.7f,-1165.2f,-230.5f,-1176.4f},
            new float[]{0,-207.8f,-1195.8f,-207f,-1184.6f,-230.8f,-1182.9f,-231.6f,-1194.1f}, new float[]{0,-209.1f,-1213.4f,-208.3f,-1202.2f,-232.2f,-1200.5f,-233f,-1211.7f}, new float[]{0,-893.5f,-752f,-883.3f,-756.1f,-892.2f,-778f,-902.4f,-773.9f}, new float[]{0,-877.9f,-758.5f,-867.6f,-762.6f,-876.5f,-784.5f,-886.7f,-780.4f},
            new float[]{1,-138.7f,-1124.4f,-128.7f,-1125.1f,-130f,-1144.7f,-140f,-1144.1f}, new float[]{1,-140.1f,-1145.7f,-130.1f,-1146.4f,-131.4f,-1166f,-141.4f,-1165.3f}, new float[]{4,-355.8f,-1130f,-289.2f,-1135.5f,-297.8f,-1238.5f,-364.4f,-1233f},
            new float[]{3,-534.7f,-808.2f,-527.1f,-796.9f,-509.5f,-808.5f,-517.1f,-819.9f}, new float[]{3,-512.4f,-822.9f,-504.8f,-811.6f,-487.2f,-823.2f,-494.8f,-834.5f}, new float[]{3,-488.8f,-837.6f,-481.2f,-826.2f,-463.6f,-837.9f,-471.2f,-849.2f}, new float[]{3,-463.1f,-854.1f,-455.5f,-842.8f,-437.9f,-854.4f,-445.5f,-865.7f},
        };
        void ValjakudLisa() { Detailid.RemoveAll(d => { if (d.line != null) for (int i = 0; i + 1 < d.line.Length; i++) for (int j = 0; j <= 8; j++) { var q = Vector2.Lerp(d.line[i], d.line[i + 1], j / 8f); if (InPoly(PAASTE_ASF, q.x, q.y)) return true; } return false; }); for (int i = 0; i < VALJAKUD.Length; i++) { var q = VALJAKUD[i]; Detailid.Add(new Det { k = 21, a = i, p = new Vector2((q[1] + q[5]) * .5f, (q[2] + q[6]) * .5f) }); } }
        /// u = laius (0…1), v = pikkus (0…1)
        void Spordivaljak(MB mb, int ix)
        {
            var q = VALJAKUD[ix]; int liik = (int)q[0]; Vector2 a0 = new Vector2(q[1], q[2]), a1 = new Vector2(q[3], q[4]), a2 = new Vector2(q[5], q[6]), a3 = new Vector2(q[7], q[8]); float W = (a1 - a0).magnitude, L = (a3 - a0).magnitude; var va = new Color32(222, 220, 212, 255); var mu = Lin(new Color32(66, 70, 74, 255)); var mid = (a0 + a2) * .5f;
            Vector2 K(float u, float v) => Vector2.LerpUnclamped(Vector2.LerpUnclamped(a0, a1, u), Vector2.LerpUnclamped(a3, a2, u), v); Vector2 M(float x, float y) => K(x / W + .5f, y / L + .5f); // meetrid keskelt
            void Pind(float hx, float hy, Color32 c, float lift) { int nx = Mathf.Max(1, Mathf.RoundToInt(hx / 5)), ny = Mathf.Max(1, Mathf.RoundToInt(hy / 5)); for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { float x0 = -hx + 2 * hx * i / nx, x1 = -hx + 2 * hx * (i + 1) / nx, y0 = -hy + 2 * hy * j / ny, y1 = -hy + 2 * hy * (j + 1) / ny; RibQuad(mb, M(x0, y0), M(x1, y0), M(x1, y1), M(x0, y1), lift, -1, c); } }
            void Jo(float x0, float y0, float x1, float y1, float w = .035f, float lift = .07f) { var p = M(x0, y0); var r = M(x1, y1); var d = r - p; int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 3)); var o = new Vector2(-d.y, d.x).normalized * w; for (int i = 0; i < n; i++) { var s = p + d * (i / (float)n); var t = p + d * ((i + 1f) / n); RibQuad(mb, s - o, t - o, t + o, s + o, lift, -1, va); } }
            var eu = (a1 - a0) / W; var ev = (a3 - a0) / L; var U3 = new Vector3(eu.x, 0, eu.y); var V3 = new Vector3(ev.x, 0, ev.y); float g = GY(mid); Vector3 P3(float x, float y) { var p = M(x, y); return new Vector3(p.x, 0, p.y); }
            void Vork(float hx, float y0, float y1, float post) { foreach (var s in new[] { -1f, 1f }) { var p = P3(s * hx, 0); mb.Cyl(p + Vector3.up * g, .05f, post, 6, KC.Krohv6, mu); } var c = new Color32(64, 68, 70, 255); for (float y = y0; y <= y1 + .01f; y += .16f) mb.OBox(P3(0, 0), U3, hx, .008f, g + y, g + y + .012f, KC.Krohv6, c); for (float x = -hx; x < hx; x += .3f) mb.OBox(P3(x, 0), U3, .006f, .006f, g + y0, g + y1, KC.Krohv6, c); mb.OBox(P3(0, 0), U3, hx, .015f, g + y1, g + y1 + .06f, KC.Krohv6, va); }
            if (liik == 0)
            {
                Pind(W * .5f + 2.6f, L * .5f + 5.2f, Lin(new Color32(196, 104, 74, 255)), .045f); Pind(5.485f, 11.885f, Lin(new Color32(204, 112, 80, 255)), .055f);
                foreach (var s in new[] { -1f, 1f }) { Jo(s * 5.485f, -11.885f, s * 5.485f, 11.885f); Jo(s * 4.115f, -11.885f, s * 4.115f, 11.885f); Jo(-5.485f, s * 11.885f, 5.485f, s * 11.885f, .05f); Jo(-4.115f, s * 6.4f, 4.115f, s * 6.4f); } Jo(0, -6.4f, 0, 6.4f); Vork(6.2f, .05f, .86f, 1.07f);
                var ro = Lin(new Color32(48, 96, 72, 255)); foreach (var s in new[] { -1f, 1f }) { float y = s * (L * .5f + 5.2f); for (float x = -W * .5f - 2.6f; x <= W * .5f + 2.7f; x += 2.7f) mb.Cyl(P3(x, y) + Vector3.up * g, .035f, 3f, 4, KC.Krohv6, ro); foreach (var h in new[] { 1f, 2f, 2.96f }) mb.OBox(P3(0, y), U3, W * .5f + 2.6f, .015f, g + h, g + h + .04f, KC.Krohv6, ro); mb.OBox(P3(0, y), U3, W * .5f + 2.6f, .012f, g + .05f, g + 1.6f, KC.Krohv6, ro); }
            }
            else if (liik == 1)
            {
                Pind(W * .5f, L * .5f, Lin(new Color32(58, 108, 176, 255)), .05f); Jo(-W * .5f, -6.95f, W * .5f, -6.95f); Jo(-W * .5f, 6.95f, W * .5f, 6.95f); Jo(0, -6.95f, 0, 6.95f); Vork(W * .5f, .05f, .88f, 1.05f);
                foreach (var s in new[] { -1f, 1f }) { for (float x = -W * .5f; x <= W * .5f + .1f; x += W / 5) mb.Cyl(P3(x, s * L * .5f) + Vector3.up * g, .05f, 3f, 5, KC.Krohv6, mu); mb.OBox(P3(0, s * L * .5f), U3, W * .5f, .03f, g + 2.95f, g + 3.05f, KC.Krohv6, mu); mb.OBox(P3(s * W * .5f, 0), V3, L * .5f, .03f, g + 2.95f, g + 3.05f, KC.Krohv6, mu); for (float y = -L * .5f; y < L * .5f; y += 2) mb.Cyl(P3(s * W * .5f, y) + Vector3.up * g, .04f, 3f, 4, KC.Krohv6, mu); }
            }
            else if (liik == 3) { float hw = 4, hl = 8; foreach (var s in new[] { -1f, 1f }) { Jo(s * hw, -hl, s * hw, hl, .03f, .04f); Jo(-hw, s * hl, hw, s * hl, .03f, .04f); } Vork(4.9f, 1.4f, 2.3f, 2.5f); }
            else
            {   // linnastaadion: muruväljaku jooned, väravad, punane ring
                float hw = W * .5f - 1, hl = L * .5f - 1; const float J = .08f, T = .13f; foreach (var s in new[] { -1f, 1f }) { Jo(s * hw, -hl, s * hw, hl, J, T); Jo(-hw, s * hl, hw, s * hl, J, T); Jo(-20.1f, s * (hl - 16.5f), 20.1f, s * (hl - 16.5f), J, T); foreach (var t in new[] { -1f, 1f }) Jo(t * 20.1f, s * hl, t * 20.1f, s * (hl - 16.5f), J, T); foreach (var x in new[] { -3.66f, 3.66f }) mb.Cyl(P3(x, s * hl) + Vector3.up * g, .06f, 2.44f, 6, KC.Krohv6, va); mb.OBox(P3(0, s * hl), U3, 3.72f, .06f, g + 2.4f, g + 2.52f, KC.Krohv6, va); }
                Jo(-hw, 0, hw, 0, J, T); for (int i = 0; i < 24; i++) { float a = i * .2618f, b = a + .2618f; Jo(Mathf.Cos(a) * 9.15f, Mathf.Sin(a) * 9.15f, Mathf.Cos(b) * 9.15f, Mathf.Sin(b) * 9.15f, J, T); }
                const int S = 72; float R = W * .5f + 3, sl = L * .5f - R * .35f; var pu = Lin(new Color32(178, 84, 66, 255)); Vector2 Q(int i, float o) { float a = i * 6.2832f / S, c = Mathf.Cos(a), s = Mathf.Sin(a); return M(c * (R + o), s * (R * .72f + o) + Mathf.Sign(s + 1e-5f) * sl * Mathf.Min(1, Mathf.Abs(s) * 5)); }
                for (int i = 0; i < S; i++) { RibQuad(mb, Q(i, 0), Q(i + 1, 0), Q(i + 1, 4), Q(i, 4), .05f, -1, pu); RibQuad(mb, Q(i, 4), Q(i + 1, 4), Q(i + 1, 7.6f), Q(i, 7.6f), .05f, -1, pu); for (int k = 0; k <= 6; k++) { float o = .1f + k * 1.22f; RibQuad(mb, Q(i, o - .04f), Q(i + 1, o - .04f), Q(i + 1, o + .04f), Q(i, o + .04f), .07f, -1, va); } }
            }
        }
        /// oranži-valge sõrestikmast (foto 072): neli jalga, diagonaalid, antennid; paistab üle linna
        void RaadioMast(MB mb, float g, bool far)
        {
            var c = new Vector3(178, 0, 180); g = Mathf.Max(Hb(c.x, c.z), .3f); var u = new Vector3(.905f, 0, .425f); var w = new Vector3(-.425f, 0, .905f); var or = Lin(new Color32(222, 112, 44, 255)); var va = new Color32(212, 210, 204, 255); const float H = 72; float B(float y) => Mathf.Lerp(2.3f, .55f, Mathf.Min(1, y / 60f));
            void Va(Vector3 a, Vector3 b, float t, Color32 co) { var d = (b - a).normalized; var x = Vector3.Cross(d, Vector3.up).sqrMagnitude < .02f ? u : Vector3.Cross(d, Vector3.up).normalized; var y = Vector3.Cross(d, x).normalized; foreach (var o in new[] { x, y }) { var n = Vector3.Cross(d, o); mb.Quad(a - o * t, a + o * t, b + o * t, b - o * t, n, KC.Krohv6, co); mb.Quad(a + o * t, a - o * t, b - o * t, b + o * t, -n, KC.Krohv6, co); } }
            Vector3 J(int i, float y) { float b = B(y); return c + (i == 0 || i == 3 ? -u : u) * b + (i < 2 ? -w : w) * b + Vector3.up * (g + y); }
            int N = far ? 8 : 24; for (int s = 0; s < N; s++)
            {
                float y0 = H * s / N, y1 = H * (s + 1) / N; var co = (int)(y0 / 9) % 2 == 0 ? or : va; if (far) co = s % 2 == 0 ? or : va;
                for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Va(J(i, y0), J(i, y1), far ? .14f : .09f, co); if (far) { Va(J(i, y0), J(j, y1), .09f, co); continue; } Va(J(i, y0), J(j, y1), .04f, co); Va(J(j, y0), J(i, y1), .04f, co); Va(J(i, y1), J(j, y1), .035f, co); }
            }
            mb.Cyl(c + Vector3.up * (g + H), .06f, 4, 5, KC.Krohv6, va); if (far) return; mb.OBox(c, u, 2.6f, 2.6f, g - .4f, g + .25f, KC.Krohv6, new Color32(130, 130, 126, 255));
            foreach (var (y, a) in new[] { (52f, 0f), (54f, 2.1f), (58f, 4f), (62f, 1f), (64f, 3.1f), (67f, 5.2f) }) { var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); mb.Ball(c + d * 1.2f + Vector3.up * (g + y), new Vector3(.5f, .6f, .5f), 8, KC.Krohv6, va); }
            foreach (var y in new[] { 69f, 71f }) for (int i = 0; i < 3; i++) { float a = i * 2.094f + y; mb.OBox(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .95f, u, .14f, .1f, g + y - 1, g + y + 1, KC.Krohv6, va); }
        }
        /// veetorni küljed: keskel akende tulp, ülal rida väikseid aknaid, idaküljel oranž riba; tennisehalli nimi
        void SportSein(MB mb, Hoone h, Vector3 A, Vector3 d, Vector3 n, float L, float y0, float eave)
        {
            var A0 = new Vector3(A.x, 0, A.z); if (h.id == TENNISH) { if (L > 40 && n.z < 0) Kiri(mb, "KURESSAARE TENNISEHALL", A0 + d * L * .5f + n * .07f + Vector3.up * (y0 + 3.2f), n, 1f, new Color32(226, 228, 230, 255)); return; }
            if (L < 6) return; bool ida = Mathf.Abs(n.x) > Mathf.Abs(n.z); var ra = new Color32(196, 194, 188, 255); var hl = Lin(new Color32(176, 170, 156, 255)); float H = eave - y0;
            for (int k = 0; k < 10; k++) { float y = y0 + 2.2f + k * 3.35f; if (y + 1.6f > eave - 4.2f) break; Aknariba(mb, A0 + d * L * .5f, d, n, ida ? 2.3f : 1.1f, y, y + 1.5f, ida ? 2 : 1, ra); MKast(mb, A0 + d * L * .5f, d, n, L, y - .75f, y - .7f, .015f, hl); }
            for (int i = 0; i < 7; i++) MKast(mb, A0 + d * (L * (i + .5f) / 7), d, n, .55f, eave - 2.9f, eave - 1.7f, .03f, TKLAAS); if (H > 30 && ida) MKast(mb, A0 + d * (Vector3.Dot(d, Vector3.forward) > 0 ? L - .45f : .45f), d, n, .8f, y0 + 2, eave - 3, .12f, Lin(new Color32(214, 112, 52, 255)));
        }
    }
}
