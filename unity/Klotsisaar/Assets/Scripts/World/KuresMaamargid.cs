// 03.12 O-295 maamärgid Wikimedia Commonsi fotode järgi (modelleeritud silma järgi, fotosid mängus pole): Laurentiuse kiriku torn, Veski, kõlakoda,
// metodisti kiriku kellatorn, Sadamaait, kindluse pukktuulik, Suur Tõll ja Piret (KuresToll.cs); lisaks üksikute majade värvid ja materjalid (ILME).
using UnityEngine;
using System.Collections.Generic;

namespace Klotsi
{
    public partial class Kures
    {
        const long LAUR = 50906028, VESKI = 216263618, KOLAKODA = 51493839, METO = 226944686, AIT = 50804096, GYM = 1073325544, BUSSIJ = 50806170, PUKK = 1222432706, SA39 = 1222432684;
        /// käsitsi välimus: k = stiil, sein = seina värv (sRGB fotolt), katus = katuse värv; kivi = katusekivi muster; tellis = peenikesed read
        class Ilme { public int k; public Color32 sein, katus; public bool kivi, tellis, katusV; }
        static Ilme IL(int k, int r, int g, int b, int kr = -1, int kg = 0, int kb = 0, bool kivi = false, bool tellis = false) { return new Ilme { k = k, sein = new Color32((byte)r, (byte)g, (byte)b, 255), katusV = kr >= 0, katus = new Color32((byte)Mathf.Max(0, kr), (byte)kg, (byte)kb, 255), kivi = kivi, tellis = tellis }; }
        static readonly Dictionary<long, Ilme> ILME = new Dictionary<long, Ilme> {
            { LAUR, IL(KROHV, 226, 224, 216, 206, 92, 52, true) },
            { VESKI, IL(KROHV, 226, 224, 216, 196, 200, 200) },
            { 228912013, IL(KROHV, 232, 232, 228, 60, 62, 66) },           // Veski väravamaja: valge, tume telkkatus
            { METO, IL(PUU, 208, 188, 128, 150, 154, 154) },
            { AIT, IL(PAAS, 176, 170, 152, 120, 96, 78) },
            { GYM, IL(PUU, 44, 46, 48, 70, 72, 74) },
            { BUSSIJ, IL(KROHV, 224, 148, 110, 132, 122, 112, false, true) },
            { PAASTE, IL(KROHV, 214, 128, 90, 92, 92, 90, false, true) }, // Transvaali pääste- ja politseimaja (foto 070)
            { 9007050569, IL(KROHV, 214, 217, 220, 92, 96, 100) },          // Vanalinna kool: helehall krohv (foto 041)
            { 15092191, IL(KROHV, 236, 238, 238, 176, 180, 180) },           // haigla: valge (foto 108)
            { VEETORN, IL(KROHV, 206, 200, 184, 150, 150, 146) }, { TAL19, IL(KROHV, 240, 230, 196, 176, 188, 194) }, { TENNISH, IL(KROHV, 98, 101, 106, 128, 130, 132) }, { TEATER, IL(KROHV, 234, 234, 232, 186, 74, 66) }, // fotod 046, 059, 072
            { PUKK, IL(PUU, 126, 112, 94, 96, 86, 74) },
            { 211205612, IL(PUU, 178, 116, 88, 124, 124, 118) },             // Lootsi 14: punakaspruun laudis, hall laudkatus
            { 213727432, IL(KROHV, 206, 202, 190, 108, 130, 136) },         // Suur-Sadama 23: hele krohv, hallikassinine plekk
            { 212783298, IL(KROHV, 236, 218, 180, 92, 134, 182) },          // Suur-Põllu 4: kreemikas, sinine plekk
            { 54856537, IL(PUU, 206, 192, 170, 150, 84, 74) },              // Aavikute maja: kreemikas laudis, punakaspruun plekk
            { 9008970316, IL(KROHV, 232, 233, 232, 196, 198, 196) },        // Garnisoni 16 kool: valge
            { 50779361, IL(PUU, 84, 88, 98, 92, 96, 102) }, { 226411404, IL(PUU, 84, 88, 98, 92, 96, 102) }, // jahisadama maja: tume laudis
            { 9004977430, IL(KROHV, 70, 64, 62, 120, 122, 124) },
            { 211205232, IL(PUU, 150, 62, 54) }, { 1222432684, IL(PUU, 148, 64, 56, 128, 120, 112) }, // Suur-Sadama 35/39: punane palkmaja
        };
        /// LOD2 pind, mille asemel on käsitsi tehtud torn
        static bool ValjaPind(long id, List<Vector3> p, float g, bool katus)
        {
            if (id == SA39 || id == PUKK) return true; if (id != LAUR && id != VESKI) return false;
            float mx = -1e9f, xm = -1e9f, xn = 1e9f, zm = -1e9f, zn = 1e9f, mn = 1e9f; foreach (var q in p) { mx = Mathf.Max(mx, q.y - g); mn = Mathf.Min(mn, q.y - g); xm = Mathf.Max(xm, q.x); xn = Mathf.Min(xn, q.x); zm = Mathf.Max(zm, q.z); zn = Mathf.Min(zn, q.z); }
            if (id == LAUR) return mx > 14 && xm < 59.8f && zn > 113 && zm < 121;
            float dx = (xm + xn) * .5f - 236, dz = (zm + zn) * .5f + 77.3f; return mx > 6.4f || katus && mn > 6 || mx > 5.9f && dx * dx + dz * dz < 81;
        }
        static void MKast(MB mb, Vector3 p, Vector3 d, Vector3 n, float w, float y0, float y1, float ette, Color32 c, KC k = KC.Krohv6) { mb.OBox(p + n * ette * .5f, d, w * .5f, ette * .5f, y0, y1, k, c, k == KC.LaudValge ? 1.2f : 0); }
        /// pikk kõrge kirikuaken / aida luuk või laudadest uks LOD2 seina peal (A = seina algus, d = suund, n = välja)
        bool ErilineAken(MB mb, Hoone h, Vector3 A, Vector3 d, Vector3 n, float L, float y0, float eave, int seed)
        {
            if (h.id == LAUR)
            {
                if (eave - y0 < 4 || L < 3) return true; int m = Mathf.Max(1, Mathf.RoundToInt(L / 5.2f)); float hh = Mathf.Min(3.4f, eave - y0 - 2.4f); var r = new Raam(new Vector3(A.x, 0, A.z), d, y0); if (Vector3.Dot(r.n, n) < 0) r = new Raam(new Vector3(A.x, 0, A.z) + d * L, -d, y0);
                for (int i = 0; i < m; i++) KuAken(mb, r, L * (i + .5f) / m, 1.6f, 1.35f, hh, 2, 4, false, PVALGE, new Color32(150, 150, 146, 255)); return true;
            }
            if (h.id == VEETORN || h.id == TENNISH) { SportSein(mb, h, A, d, n, L, y0, eave); return true; }
            if (h.id == RAAMAT && L > 25 && n.x < -.5f && n.z < -.3f) { RaamatuSein(mb, A, d, n, L, y0, eave); return true; }
            if (Moodne(h.id) && h.id != PAASTE) { MoodneSein(mb, h, A, d, n, L, y0, eave, seed); return true; }
            if (h.id == PAASTE) { PaasteSein(mb, A, d, n, L, y0, eave, seed); return true; }
            if (h.id != AIT) return false;
            var pr = Lin(new Color32(150, 92, 52, 255)); var hl = Lin(new Color32(112, 108, 100, 255)); var tu = new Color32(14, 12, 10, 255); if (L < 3) return true; int mm = Mathf.Max(1, Mathf.FloorToInt(L / 5.4f));
            for (int i = 0; i < mm; i++)
            {
                var p = A + d * (L * (i + .5f + (Hs(seed, i) - .5f) * .3f) / mm); p.y = 0; float v = Hs(seed, i + 40);
                if (v < .3f) { MKast(mb, p, d, n, 1.5f, y0, y0 + 2.25f, .07f, pr, KC.LaudValge); MKast(mb, p, d, n, 1.9f, y0 + 2.25f, y0 + 2.45f, .1f, hl); }
                else { MKast(mb, p, d, n, .85f, y0 + 1.3f, y0 + 2.05f, .05f, v < .72f ? pr : tu); MKast(mb, p, d, n, 1.15f, y0 + 2.05f, y0 + 2.2f, .09f, hl); }
                if (eave - y0 > 4.6f && v > .5f) { MKast(mb, p, d, n, .75f, y0 + 3.5f, y0 + 4.4f, .05f, tu); MKast(mb, p, d, n, 1f, y0 + 4.4f, y0 + 4.52f, .08f, hl); }
            }
            return true;
        }
        void MaamarkLisa(MB mb, Hoone h, float g, bool far)
        {
            if (h.id == LAUR) { LaurentiuseTorn(mb, g, far); h.top = Mathf.Max(h.top, g + 24); }
            else if (h.id == VESKI) { VeskiTorn(mb, g, far); h.top = Mathf.Max(h.top, g + 20); }
            else if (h.id == METO) { MetodistiTorn(mb, g, far); if (!far) MetodistiAed(mb, g); }
            else if (h.id == PUKK) { g = Mathf.Max(g, Hb(-476.7f, -677.6f)); Pukktuulik(mb, g, far); h.top = g + 8; }
            else if (h.id == TAL19) RaadioMast(mb, g, far);
            else if (h.id == SA39) PunanePalkmaja(mb, g, far);
            else if (h.id == BUSSIJ && !far) Bussijaam(mb, g);
        }
        void LaurentiuseTorn(MB mb, float g, bool far)
        {
            var c = new Vector3(56.65f, 0, 117f); var f = new Vector3(.988f, 0, .151f); var w = new Vector3(-f.z, 0, f.x); const float A = 2.3f, B = 2.7f; var va = new Color32(166, 163, 154, 255); var vh = new Color32(178, 176, 168, 255); var hall = new Color32(128, 124, 114, 255);
            var pu = Lin(new Color32(178, 62, 40, 255)); var kuld = new Color32(212, 175, 80, 255); var pruun = Lin(new Color32(128, 62, 44, 255)); var tume = new Color32(18, 18, 20, 255);
            if (far) mb.OBox(c, f, A, B, g, g + 22.3f, KC.Krohv6, va);
            else foreach (var (n, hl, dist) in new[] { (f, B, A), (-f, B, A), (w, A, B), (-w, A, B) })
                {   // ilmastikuplekid: all ja nurkades hallim
                    var d = Vector3.Cross(Vector3.up, n); var a = c + n * dist - d * hl; var b = c + n * dist + d * hl; a.y = b.y = g - .3f; var up = Vector3.up * 22.6f; float sd = n.x * 31 + n.z * 77 + 200;
                    mb.QuadF(a, b, b + up, a + up, n, KC.Krohv6, 1.35f, q => { float t = Mathf.PerlinNoise(q.x * .55f + q.z * .55f + sd, q.y * .3f) * .7f + Mathf.PerlinNoise(q.y * 1.1f + sd, q.x * 1.4f - q.z + 300) * .3f; return Mix(va, hall, Mathf.Clamp01((t - .42f) * 2.1f) * (q.y - g < 3 ? 1 : .75f)); });
                }
            foreach (var (y, r, hh) in new[] { (17.5f, .12f, .22f), (21.35f, .18f, .25f), (21.9f, .42f, .22f), (22.12f, .6f, .24f) }) mb.OBox(c, f, A + r, B + r, g + y, g + y + hh, KC.Krohv6, vh); // karniisid
            // kuppel, trummel, nõel (punane plekk), kuldne kera ja rist
            var t0 = c + Vector3.up * g; Pook(mb, t0, new[] { 2.55f, 22.3f, 2.5f, 22.6f, 2.1f, 23.3f, 1.5f, 23.8f, 1f, 24.05f }, far ? 8 : 14, 0, KC.Krohv6, pu);
            Pook(mb, t0, new[] { 1.02f, 24f, 1.02f, 24.2f, .86f, 24.3f, .82f, 26.3f, .95f, 26.45f, .95f, 26.6f, .6f, 26.8f }, far ? 6 : 12, 0, KC.Krohv6, pu); Pook(mb, t0, new[] { .55f, 26.7f, .42f, 29.5f, .24f, 32.6f, .1f, 34.4f }, far ? 5 : 10, 0, KC.Krohv6, pu);
            mb.Ball(t0 + Vector3.up * 34.6f, new Vector3(.3f, .3f, .3f), 8, KC.Krohv6, kuld); mb.OBox(c, w, .04f, .04f, g + 34.8f, g + 36.6f, KC.Krohv6, kuld); mb.OBox(c, w, .5f, .04f, g + 35.7f, g + 35.8f, KC.Krohv6, kuld); if (far) return;
            foreach (var (n, dist) in new[] { (f, A), (-f, A), (w, B), (-w, B) })
            {
                var d = Vector3.Cross(Vector3.up, n); var p = c + n * (dist + .02f); var cy = p + Vector3.up * (g + 19.35f); const int S = 20;
                for (int i = 0; i < S; i++)
                {   // kell: tume sihverplaat, kuldsed märgid, ümar raam ja kaarjas karniis peal
                    float a = i * 6.2832f / S, b = (i + 1) * 6.2832f / S; Vector3 P(float an, float r, float o) => cy + d * Mathf.Cos(an) * r + Vector3.up * Mathf.Sin(an) * r + n * o;
                    mb.Tri(P(a, 1.0f, .08f), P(b, 1.0f, .08f), cy + n * .08f, n, KC.Krohv6, new Color32(44, 44, 42, 255)); mb.Quad(P(a, 1.0f, .12f), P(b, 1.0f, .12f), P(b, 1.22f, .12f), P(a, 1.22f, .12f), n, KC.Krohv6, vh); mb.Quad(P(a, 1.22f, .0f), P(b, 1.22f, .0f), P(b, 1.22f, .12f), P(a, 1.22f, .12f), (P((a + b) / 2, 1, 0) - cy).normalized, KC.Krohv6, va);
                    if (i < S / 2) { mb.Quad(P(a, 1.35f, .34f), P(b, 1.35f, .34f), P(b, 1.6f, .34f), P(a, 1.6f, .34f), n, KC.Krohv6, vh); var o = (P((a + b) / 2, 1, 0) - cy).normalized; mb.Quad(P(a, 1.6f, 0), P(b, 1.6f, 0), P(b, 1.6f, .34f), P(a, 1.6f, .34f), o, KC.Krohv6, vh); mb.Quad(P(a, 1.35f, 0), P(b, 1.35f, 0), P(b, 1.35f, .34f), P(a, 1.35f, .34f), -o, KC.Krohv6, hall); }
                    if (i % 5 == 0 || i % 5 == 2) { var q = P(a, .82f, .1f); mb.Quad(q - d * .04f - Vector3.up * .1f, q + d * .04f - Vector3.up * .1f, q + d * .04f + Vector3.up * .1f, q - d * .04f + Vector3.up * .1f, n, KC.Krohv6, kuld); }
                }
                var m = cy + n * .1f; mb.Quad(m - d * .035f, m + d * .035f, m + d * .03f + Vector3.up * .72f, m - d * .03f + Vector3.up * .72f, n, KC.Krohv6, kuld); var hd = (d * .8f + Vector3.up * .35f).normalized; var hs = Vector3.Cross(n, hd); mb.Quad(m - hs * .045f, m + hs * .045f, m + hs * .035f + hd * .5f, m - hs * .035f + hd * .5f, n, KC.Krohv6, kuld);
                // ribadega luugid, väikesed aknad
                MKast(mb, p, d, n, 1.25f, g + 15.3f, g + 17.2f, .05f, vh); MKast(mb, p, d, n, 1.0f, g + 15.45f, g + 17.05f, .08f, pruun); for (int i = 0; i < 6; i++) MKast(mb, p, d, n, .9f, g + 15.55f + i * .25f, g + 15.6f + i * .25f, .1f, new Color32(20, 8, 6, 255));
                MKast(mb, p, d, n, .75f, g + 11.6f, g + 12.8f, .05f, tume); MKast(mb, p, d, n, .8f, g + 12.15f, g + 12.21f, .07f, vh); MKast(mb, p, d, n, .06f, g + 11.6f, g + 12.8f, .07f, vh); MKast(mb, p, d, n, .42f, g + 4.1f, g + 4.8f, .05f, tume);
            }
            { var n = -f; var d = Vector3.Cross(Vector3.up, n); var p = c + n * (A + .02f); MKast(mb, p, d, n, 1.7f, g, g + 2.3f, .06f, vh); MKast(mb, p, d, n, 1.35f, g + .1f, g + 2.2f, .1f, pruun, KC.LaudValge); MKast(mb, p, d, n, .05f, g + .1f, g + 2.2f, .13f, tume); MKast(mb, p, d, n, 1.9f, g - .2f, g + .12f, .7f, hall, KC.Kai); }
            // madal paekivimüür ja hekk lõunas ning läänes (fotod 145, 148); teele ega majale ei tule
            var ki = Lin(new Color32(170, 164, 148, 255));
            foreach (var (a, b) in new[] { (new Vector2(52, 108.5f), new Vector2(52, 112.5f)), (new Vector2(52, 108.5f), new Vector2(74, 104.6f)), (new Vector2(74, 104.6f), new Vector2(98, 108.2f)) })
            {
                var m = (a + b) * .5f; float L = (b - a).magnitude; var u = new Vector3(b.x - a.x, 0, b.y - a.y) / L; bool vaba = true; for (float q = 0; q <= L; q += 1) { var s = Vector2.Lerp(a, b, q / L); if (NearRoad(s.x, s.y, .4f) || HouseAt(s.x, s.y, .5f) != null) vaba = false; }
                if (!vaba) continue; float gy = GY(m); mb.OBox(new Vector3(m.x, 0, m.y), u, L * .5f, .22f, gy - .5f, gy + .62f, KC.Kai, ki, 2); mb.OBox(new Vector3(m.x, 0, m.y), u, L * .5f + .03f, .28f, gy + .62f, gy + .72f, KC.Krohv6, Lin(new Color32(150, 144, 130, 255)));
                if (lehtMB != null) for (float q = .5f; q < L; q += .9f) { var s = Vector2.Lerp(a, b, q / L); lehtMB.Lehed(new Vector3(s.x, gy + .75f, s.y) + new Vector3(-u.z, 0, u.x) * .75f, new Vector3(.6f, .5f, .5f), 7, new Color32(110, 136, 84, 255), (int)(q * 7), .4f); }
            }
        }
        static void Latt(MB mb, Vector3 a, Vector3 b, Vector3 f, float hw, Color32 c) { var x = Vector3.Cross(f, (b - a).normalized) * hw; mb.Quad(a - x, a + x, b + x, b - x, f, KC.Krohv6, c); mb.Quad(a + x, a - x, b - x, b + x, -f, KC.Krohv6, c); }
        void VeskiTorn(MB mb, float g, bool far)
        {
            var c = new Vector3(236f, 0, -77.3f); var t0 = c + Vector3.up * g; var f = new Vector3(-.96f, 0, .28f); var w = new Vector3(-f.z, 0, f.x); int N = far ? 8 : 18; var ki = new Color32(196, 190, 174, 255); var kt = new Color32(150, 144, 130, 255);
            var pu = Lin(new Color32(112, 76, 50, 255)); var kat = Lin(new Color32(124, 66, 54, 255)); var tp = Lin(new Color32(84, 60, 44, 255));
            void Kivi(float[] ry, int seed)
            {
                if (far) { Pook(mb, t0, ry, N, 0, KC.Kai, ki); return; }
                for (int q = 0; q + 3 < ry.Length; q += 2) for (int i = 0; i < N; i++)
                    {
                        float a = i * 6.2832f / N, b = (i + 1) * 6.2832f / N; Vector3 P(float t, int z) => t0 + new Vector3(Mathf.Cos(t) * ry[z], ry[z + 1], Mathf.Sin(t) * ry[z]); float m = (a + b) * .5f;
                        mb.QuadF(P(a, q), P(b, q), P(b, q + 2), P(a, q + 2), new Vector3(Mathf.Cos(m), .12f, Mathf.Sin(m)).normalized, KC.Kai, 1.7f, v => Mix(ki, kt, Mathf.Clamp01(Mathf.PerlinNoise(v.x * .9f + v.z * .9f + seed + 500, v.y * .5f) * 1.6f - .5f)));
                    }
            }
            Kivi(new[] { 4.9f, -.4f, 4.75f, 5.9f }, 3); Kivi(new[] { 4.35f, 5.9f, 3.75f, 10f, 2.95f, 15.4f }, 9);
            // pöörlev müts: pruunikaspunane laast
            Pook(mb, t0, new[] { 3.15f, 15.3f, 3.3f, 15.5f, 3.3f, 16f }, N, 0, KC.Krohv6, tp); Pook(mb, t0, new[] { 3.3f, 16f, 3.05f, 17.1f, 2.35f, 18.4f, 1.3f, 19.4f, .05f, 19.9f }, N, 0, KC.Krohv6, kat);
            float hy = g + 17f; mb.OBox(c + f * 1.9f, f, 1.6f, .95f, g + 16f, g + 18.3f, KC.LaudValge, kat, 1.4f); mb.OBox(c + f * 3.2f, f, .9f, .16f, hy - .16f, hy + .16f, KC.Krohv6, tp);
            var pc = new Vector3(c.x, hy, c.z) + f * 3.95f;
            for (int i = 0; i < 4; i++)
            {   // neli sõrestiktiiba, 10,2 m
                float a = i * Mathf.PI / 2 + .62f; var d = w * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a); var s = Vector3.Cross(f, d).normalized; const float R = 10.2f;
                Latt(mb, pc, pc + d * R, f, .16f, tp); Latt(mb, pc + d * 2.1f + s * 1.55f, pc + d * R + s * 1.55f, f, .05f, tp); if (far) continue;
                Latt(mb, pc + d * 2.1f + s * .8f, pc + d * R + s * .8f, f, .035f, tp); Latt(mb, pc + d * 2.1f - s * .45f, pc + d * R - s * .45f, f, .045f, tp); for (float r = 2.1f; r <= R + .01f; r += .54f) Latt(mb, pc + d * r - s * .45f, pc + d * r + s * 1.55f, f, .035f, tp);
            }
            if (far) return;
            foreach (var sg in new[] { -1f, 1f }) { var a = c - f * 2.4f + w * sg * 2.2f; Haru(mb, new Vector3(a.x, g + 16.2f, a.z), new Vector3(c.x, g + 9.8f, c.z) - f * 5.6f, .12f, .12f, tp); } // sabapuu
            var hr = Lin(new Color32(214, 208, 196, 255));
            foreach (var (an, y) in new[] { (.9f, 8.2f), (-.9f, 8.2f), (0f, 12.4f), (2.4f, 11f), (-2.2f, 13f) }) { var n = (f * Mathf.Cos(an) + w * Mathf.Sin(an)); float r = Mathf.Lerp(4.35f, 2.95f, (y - 5.9f) / 9.5f); var d = Vector3.Cross(Vector3.up, n); MKast(mb, c + n * (r - .12f), d, n, .95f, g + y - .1f, g + y + 1.35f, .2f, hr); MKast(mb, c + n * (r - .1f), d, n, .7f, g + y, g + y + 1.2f, .22f, new Color32(26, 30, 36, 255)); MKast(mb, c + n * (r - .08f), d, n, .05f, g + y, g + y + 1.2f, .22f, hr); }
            const int M = 12;
            for (int i = 0; i < M; i++)
            {   // ringrõdu 5,9 m kõrgusel: laudpõrand, postid, diagonaaltoed, käsipuu
                float a = i * 6.2832f / M + .1f, b = (i + 1) * 6.2832f / M + .1f; Vector3 P(float t, float r, float y) => t0 + new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); const float R = 7.3f;
                mb.Quad(P(a, 4.3f, 5.95f), P(b, 4.3f, 5.95f), P(b, R, 5.95f), P(a, R, 5.95f), Vector3.up, KC.LaudValge, pu, 1.5f); mb.Quad(P(a, 4.3f, 5.75f), P(b, 4.3f, 5.75f), P(b, R, 5.75f), P(a, R, 5.75f), Vector3.down, KC.Krohv6, tp); var o = (P((a + b) * .5f, 1, 0) - t0).normalized;
                mb.Quad(P(a, R, 5.72f), P(b, R, 5.72f), P(b, R, 5.98f), P(a, R, 5.98f), o, KC.Krohv6, pu); foreach (var y in new[] { 6.35f, 6.65f, 6.98f }) { mb.Quad(P(a, R, y), P(b, R, y), P(b, R, y + .08f), P(a, R, y + .08f), o, KC.Krohv6, pu); mb.Quad(P(b, R, y), P(a, R, y), P(a, R, y + .08f), P(b, R, y + .08f), -o, KC.Krohv6, pu); }
                mb.Cyl(P(a, R - .08f, 5.9f), .06f, 1.2f, 5, KC.Krohv6, pu); if (i % 2 == 0) mb.Cyl(P(a, 6.9f, -.3f), .13f, 6.05f, 6, KC.Krohv6, pu); Haru(mb, P(a, 4.8f, 3.6f), P(a, R - .2f, 5.8f), .08f, .08f, pu);
            }
            MKast(mb, c + f * 4.65f, w, f, 1.7f, g, g + 2.3f, .25f, pu, KC.LaudValge);
            var vk = new Vector3(204f, 0, -72f); if (!NearRoad(vk.x, vk.z, 1) && HouseAt(vk.x, vk.z, 1) == null) { float gy = GY(new Vector2(vk.x, vk.z)); foreach (var sg in new[] { -1f, 1f }) VeskiKivi(mb, vk + new Vector3(.2f, 0, .98f) * sg * 1.6f + Vector3.up * (gy + .6f), new Vector3(-.98f, 0, .2f), .62f, kt); }
        }
        static void VeskiKivi(MB mb, Vector3 c, Vector3 n, float r, Color32 col)
        {
            var d = Vector3.Cross(Vector3.up, n).normalized; const int S = 14; for (int i = 0; i < S; i++) { float a = i * 6.2832f / S, b = (i + 1) * 6.2832f / S; Vector3 P(float t, float q, float o) => c + (d * Mathf.Cos(t) + Vector3.up * Mathf.Sin(t)) * q + n * o; foreach (var sg in new[] { -1f, 1f }) mb.Quad(P(a, r * .18f, .13f * sg), P(b, r * .18f, .13f * sg), P(b, r, .13f * sg), P(a, r, .13f * sg), n * sg, KC.Kai, col); mb.Quad(P(a, r, -.13f), P(b, r, -.13f), P(b, r, .13f), P(a, r, .13f), (P((a + b) * .5f, 1, 0) - c).normalized, KC.Kai, col); }
        }
        /// kollane laudkirik: viilu otsas väike nelinurkne kellatorn terava kiivriga, sissepääsu eeskoda
        void MetodistiTorn(MB mb, float g, bool far)
        {
            var ko = Lin(new Color32(214, 182, 100, 255)); var va = Lin(new Color32(232, 222, 190, 255)); var pl = Lin(new Color32(168, 170, 168, 255)); var u = new Vector3(.933f, 0, .36f); var n = -u; var d = new Vector3(-.36f, 0, .933f); var gp = new Vector3(377.1f, 0, 201.9f); // lääneviilu keskkoht
            var c = new Vector3(378.6f, 0, 202.1f); mb.OBox(c, u, .75f, .75f, g + 8.6f, g + 11f, KC.LaudValge, ko, 1.6f); mb.OBox(c, u, .9f, .9f, g + 11f, g + 11.15f, KC.Krohv6, va);
            Pook(mb, c + Vector3.up * g, new[] { 1.45f, 11.1f, .85f, 11.75f, .35f, 13.3f, .03f, 15.2f }, 4, Mathf.PI / 4 + Mathf.Atan2(u.z, u.x), KC.Krohv6, pl); var ku = new Color32(60, 60, 60, 255); mb.OBox(c, d, .035f, .035f, g + 15.1f, g + 16.4f, KC.Krohv6, ku); mb.OBox(c, d, .3f, .035f, g + 15.8f, g + 15.87f, KC.Krohv6, ku); if (far) return;
            foreach (var q in new[] { u, -u, d, -d }) { var e = Vector3.Cross(Vector3.up, q); foreach (var sg in new[] { -1f, 1f }) { MKast(mb, c + q * .75f + e * sg * .32f, e, q, .42f, g + 9.9f, g + 10.75f, .05f, va); MKast(mb, c + q * .75f + e * sg * .32f, e, q, .3f, g + 9.96f, g + 10.68f, .07f, new Color32(20, 18, 16, 255)); } }
            var ec = gp + n * 1.05f; mb.OBox(ec, u, 1.1f, 1.15f, g - .2f, g + 2.9f, KC.LaudValge, ko, 1.8f); float ey = g + 2.9f; var A = ec + n * 1.3f; var Bq = ec - n * 1.1f; // eeskoda
            foreach (var sg in new[] { -1f, 1f }) { Vector3 a = A + d * sg * 1.4f, b = Bq + d * sg * 1.4f; a.y = b.y = ey - .05f; Vector3 t1 = A, t2 = Bq; t1.y = t2.y = ey + 1.15f; var nr = (d * sg + Vector3.up * 1.2f).normalized; mb.Quad(a, b, t2, t1, nr, KC.Krohv6, pl); mb.Quad(b, a, t1, t2, -nr, KC.Krohv6, va); }
            { var a = A - n * .2f - d * 1.15f; var b = A - n * .2f + d * 1.15f; var t = A - n * .2f; a.y = b.y = ey; t.y = ey + 1f; mb.Tri(a, b, t, n, KC.LaudValge, ko); }
            MKast(mb, ec + n * 1.1f, d, n, 1.45f, g, g + 2.35f, .05f, va); MKast(mb, ec + n * 1.1f, d, n, 1.2f, g, g + 2.2f, .08f, Lin(new Color32(206, 186, 140, 255)), KC.LaudValge); MKast(mb, ec + n * 1.1f, d, n, .05f, g, g + 2.2f, .1f, va); mb.OBox(ec + n * 1.5f, u, .5f, 1.2f, g - .3f, g + .1f, KC.Kai, Lin(new Color32(160, 154, 140, 255)));
        }
        /// kindluse bastioni väike pukktuulik: hall laudkast puujalal, neli tiiba
        void Pukktuulik(MB mb, float g, bool far)
        {
            var c = new Vector3(-476.7f, 0, -677.6f); var f = new Vector3(-.5f, 0, -.866f); var w = new Vector3(-f.z, 0, f.x); var pu = Lin(new Color32(138, 124, 106, 255)); var tp = Lin(new Color32(92, 80, 68, 255)); var ki = Lin(new Color32(150, 144, 132, 255));
            mb.OBox(c, f, 1.5f, 1.5f, g - .4f, g + .9f, KC.Kai, ki, 2); mb.Cyl(c + Vector3.up * g, .3f, 2.2f, 8, KC.Krohv6, tp); foreach (var q in new[] { f, -f, w, -w }) Haru(mb, c + q * 1.3f + Vector3.up * (g + .9f), c + Vector3.up * (g + 2.1f), .1f, .1f, tp);
            mb.OBox(c, f, 1.45f, 1.15f, g + 2f, g + 5.4f, KC.LaudValge, pu, 1.5f); Vector3 P(float a, float b, float y) => c + f * a + w * b + Vector3.up * (g + y);
            foreach (var sg in new[] { -1f, 1f }) { mb.Quad(P(-1.7f, sg * 1.35f, 5.3f), P(1.7f, sg * 1.35f, 5.3f), P(1.7f, 0, 6.7f), P(-1.7f, 0, 6.7f), (w * sg + Vector3.up).normalized, KC.LaudValge, tp, 1.5f); mb.Tri(P(1.45f * sg, -1.15f, 5.4f), P(1.45f * sg, 1.15f, 5.4f), P(1.45f * sg, 0, 6.6f), f * sg, KC.LaudValge, pu); }
            var pc = c + f * 1.9f + Vector3.up * (g + 4.9f);
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + .8f; var d = w * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a); var s = Vector3.Cross(f, d); Latt(mb, pc, pc + d * 4.1f, f, .08f, tp); Latt(mb, pc + d * 1f + s * .75f, pc + d * 4.1f + s * .75f, f, .03f, tp); if (!far) for (float r = 1f; r < 4.2f; r += .44f) Latt(mb, pc + d * r, pc + d * r + s * .75f, f, .025f, tp); }
        }
        /// Suur-Sadama: LOD2-s koonus; fotol punane madal palkmaja
        void PunanePalkmaja(MB mb, float g, bool far)
        {
            var r = new Raam(new Vector3(-756.2f, 0, -334.1f), new Vector3(.804f, 0, -.594f), g); var pu = Lin(new Color32(150, 62, 54, 255)); var ka = new Color32(132, 120, 116, 255); const float L = 5.3f, W = 5.3f, H = 2.5f, V = 2.2f;
            void Sein(Raam s, float l, bool viil) { RQ(mb, s, 0, -.3f, l, H, 0, KC.LaudValge, pu, 1.6f); if (viil) mb.Tri(s.P(0, H, 0), s.P(l, H, 0), s.P(l * .5f, H + V, 0), s.n, KC.LaudValge, pu); }
            Sein(r, L, true); Sein(r.Kylg(L, 0, 3), W, false); Sein(r.Kylg(L, W, 2), L, true); Sein(r.Kylg(0, W, 1), W, false);
            Plekk(mb, r.P(-.4f, H - .3f, W + .4f), r.P(-.4f, H - .3f, -.4f), r.P(L * .5f, H + V + .05f, -.4f), r.P(L * .5f, H + V + .05f, W + .4f), .3f, 7, far, ka); Plekk(mb, r.P(L + .4f, H - .3f, -.4f), r.P(L + .4f, H - .3f, W + .4f), r.P(L * .5f, H + V + .05f, W + .4f), r.P(L * .5f, H + V + .05f, -.4f), .3f, 9, far, ka);
            if (!far) { KuAken(mb, r, 1.6f, .9f, .8f, 1.1f, 2, 2, false, PVALGE, PVALGE); KuAken(mb, r, 3.8f, .9f, .8f, 1.1f, 2, 2, false, PVALGE, PVALGE); }
        }
        /// Saaremaa Gümnaasiumi õu (foto 063): must jooksuring ümber muruovaali, kollane korvpalliväljak valgete joontega, kaks korvi
        void GymOu(MB mb)
        {
            var mu = Lin(new Color32(66, 68, 72, 255)); var ko = Lin(new Color32(228, 188, 40, 255)); var va = Lin(new Color32(232, 230, 220, 255)); var ey = new Vector2(-.1716f, .985f); var ex = new Vector2(.985f, .1716f); var c = new Vector2(269.5f, 456f); const int S = 56; const float A = 16.5f, B = 21f;
            Vector2 Q(int i, float o) { float a = i * 6.2832f / S; return c + ex * Mathf.Cos(a) * (A + o) + ey * (Mathf.Sin(a) * (A + o) + Mathf.Sign(Mathf.Sin(a) + 1e-5f) * (B - 5) * Mathf.Min(1, Mathf.Abs(Mathf.Sin(a)) * 6)); }
            for (int i = 0; i < S; i++) { RibQuad(mb, Q(i, -1.6f), Q(i + 1, -1.6f), Q(i + 1, 1.6f), Q(i, 1.6f), .05f, -1, mu); foreach (var o in new[] { -1.5f, 0f, 1.5f }) RibQuad(mb, Q(i, o - .04f), Q(i + 1, o - .04f), Q(i + 1, o + .04f), Q(i, o + .04f), .065f, -1, va); }
            Vector2 a0 = new Vector2(268.1f, 385.4f), a1 = new Vector2(283.6f, 387.9f), a2 = new Vector2(279.3f, 415.2f), a3 = new Vector2(263.7f, 412.7f); RibQuad(mb, a0, a1, a2, a3, .05f, -1, ko);
            Vector2 K(float u, float v) => Vector2.Lerp(Vector2.Lerp(a0, a1, u), Vector2.Lerp(a3, a2, u), v);
            void Jo(Vector2 p, Vector2 q) { var d = (q - p).normalized; var w = new Vector2(-d.y, d.x) * .04f; RibQuad(mb, p - w, q - w, q + w, p + w, .07f, -1, va); }
            Jo(K(.05f, .03f), K(.95f, .03f)); Jo(K(.95f, .03f), K(.95f, .97f)); Jo(K(.95f, .97f), K(.05f, .97f)); Jo(K(.05f, .97f), K(.05f, .03f)); Jo(K(.05f, .5f), K(.95f, .5f)); for (int i = 0; i < 16; i++) { var m = K(.5f, .5f); Vector2 R(int t) => m + new Vector2(Mathf.Cos(t * .3927f), Mathf.Sin(t * .3927f)) * 1.8f; Jo(R(i), R(i + 1)); }
            foreach (var v in new[] { .04f, .96f })
            {
                float s = v < .5f ? 1 : -1; var q = K(.5f, v); float g = GY(q); var f = new Vector3(ey.x, 0, ey.y) * s; var u = new Vector3(ex.x, 0, ex.y); var p = new Vector3(q.x, g, q.y); mb.Cyl(p - f * .6f, .08f, 3.3f, 6, KC.Krohv6, mu); mb.OBox(p - f * .1f, f, .55f, .05f, g + 3.15f, g + 3.25f, KC.Krohv6, mu); mb.OBox(p + f * .45f, u, .9f, .03f, g + 2.9f, g + 3.95f, KC.Krohv6, va); Pook(mb, p + f * .75f + Vector3.up * 3.05f, new[] { .23f, 0f, .25f, .03f }, 10, 0, KC.Krohv6, Lin(new Color32(220, 90, 40, 255)));
                float la = v < .5f ? .03f : .97f, lb = v < .5f ? .24f : .76f; Jo(K(.34f, la), K(.34f, lb)); Jo(K(.66f, la), K(.66f, lb)); Jo(K(.34f, lb), K(.66f, lb));
            }
        }
        /// bussijaam: platvormide pikk lame varikatus valge servaga, tellispostid
        void Bussijaam(MB mb, float g)
        {
            var va = Lin(new Color32(226, 222, 212, 255)); var A = new Vector3(532.2f, 0, 211.9f); var B = new Vector3(512.6f, 0, 268.7f); var d = (B - A).normalized; var n = new Vector3(d.z, 0, -d.x); if (Vector3.Dot(n, new Vector3(520, 0, 235) - A) > 0) n = -n; float L = (B - A).magnitude; var m = (A + B) * .5f;
            mb.OBox(m + n * 1.1f, d, L * .5f, 1.15f, g + 4.7f, g + 5.25f, KC.Krohv6, va); for (float u = 2; u < L; u += 5.2f) mb.OBox(A + d * u + n * .5f, d, .22f, .55f, g - .2f, g + 4.7f, KC.LaudValge, Lin(new Color32(186, 100, 66, 255)), .9f);
        }
    }
}
