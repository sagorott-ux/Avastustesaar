// 03.12 O-295 lossipargi kõlakoda ning Suure Tõllu ja Pireti skulptuur (Commonsi fotod „Kuressaare kõlakoda ja purskkaev“, „Kuressaare jahisadam“), modelleeritud silma järgi
using UnityEngine;

namespace Klotsi
{
    public partial class Kures
    {
        /// valge kaarjas kõla, hammaspitsiga serv, lüüra, lava X-piirdega, ovaalne paekivist lillebassein
        void Kolakoda(MB mb, Hoone h, float g, bool far)
        {
            var d = new Vector3(.9899f, 0, -.142f); var n = new Vector3(-.142f, 0, -.9899f); var o = new Vector3(-382.6f, 0, -371.6f); var va = new Color32(176, 175, 170, 255); var vv = new Color32(150, 150, 147, 255); var mu = Lin(new Color32(52, 54, 58, 255)); var pu = Lin(new Color32(128, 40, 42, 255)); const int S = 14; const float ST = 1.25f;
            Vector3 P(float u, float y, float v) => o + d * u - n * v + Vector3.up * (g + y); // v = sügavus taha
            Vector3 K(float a, float v, float lis) { float t = v / 5.2f, W = 5.5f * (1 - .38f * t) + lis, H = 5.3f * (1 - .42f * t) + lis; return P(-Mathf.Cos(a) * W, ST + Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), .82f) * H, v); }
            var ce = P(0, ST + 2, 2);
            for (int i = 0; i < S; i++)
            {
                float a = i * Mathf.PI / S, b = (i + 1) * Mathf.PI / S;
                for (int q = 0; q < 4; q++) { float v0 = q * 1.3f, v1 = v0 + 1.3f; var A = K(a, v0, 0); var B = K(b, v0, 0); var C = K(b, v1, 0); var D = K(a, v1, 0); var nr = Vector3.Cross(B - A, D - A).normalized; if (Vector3.Dot(nr, ce - A) < 0) nr = -nr; mb.Quad(A, D, C, B, nr, KC.LaudValge, q % 2 == 0 ? va : new Color32(170, 169, 164, 255), 1.6f); }
                { var A = K(a, -.5f, .35f); var B = K(b, -.5f, .35f); var C = K(b, 5.2f, .4f); var D = K(a, 5.2f, .4f); var nr = Vector3.Cross(B - A, D - A).normalized; if (Vector3.Dot(nr, A - ce) < 0) nr = -nr; mb.Quad(A, B, C, D, nr, KC.Krohv6, mu, 0); }
                mb.Tri(K(a, 5.2f, 0), K(b, 5.2f, 0), P(0, ST, 5.2f), n, KC.LaudValge, vv); mb.Tri(K(a, 5.2f, .4f), K(b, 5.2f, .4f), P(0, 0, 5.2f), -n, KC.LaudValge, pu);
                mb.Quad(K(a, -.5f, .0f), K(b, -.5f, 0), K(b, -.5f, .35f), K(a, -.5f, .35f), n, KC.Krohv6, mu); mb.Quad(K(a, 0, 0), K(b, 0, 0), K(b, -.5f, 0), K(a, -.5f, 0), (ce - K(a, 0, 0)).normalized, KC.Krohv6, va); if (far) continue;
                for (int q = 0; q < 5; q++) { float s0 = Mathf.Lerp(a, b, (q + .12f) / 5), s1 = Mathf.Lerp(a, b, (q + .78f) / 5); mb.Quad(K(s0, -.56f, .08f), K(s1, -.56f, .08f), K(s1, -.56f, .78f), K(s0, -.56f, .78f), n, KC.Krohv6, va); mb.Quad(K(s1, -.54f, .08f), K(s0, -.54f, .08f), K(s0, -.54f, .78f), K(s1, -.54f, .78f), -n, KC.Krohv6, vv); }
                mb.Quad(K(a, -.58f, .42f), K(b, -.58f, .42f), K(b, -.58f, .52f), K(a, -.58f, .52f), n, KC.Krohv6, va);
            }
            // lava
            mb.OBox(o - n * .9f, d, 6.4f, 3.4f, g - .3f, g + ST, KC.LaudValge, va, 1.4f); mb.OBox(o - n * .9f, d, 6.5f, 3.5f, g + ST - .02f, g + ST + .08f, KC.LaudValge, vv, 1.4f); mb.OBox(o - n * 4.2f, d, 5.6f, 1.2f, g - .3f, g + ST, KC.LaudValge, pu, 1.4f); h.top = h.eave = g + 7; if (far) return;
            void Li(Vector3 a, Vector3 b, float hw) { Latt(mb, a, b, n, hw, va); }
            const float ff = 2.45f;
            for (float u = -6.3f; u < 6.2f; u += 1.4f) { var q = P(u, 0, -ff); mb.OBox(new Vector3(q.x, 0, q.z), d, .06f, .06f, g + ST, g + ST + .95f, KC.Krohv6, va); if (u < 4.9f) { Li(P(u, ST + .12f, -ff), P(u + 1.4f, ST + .85f, -ff), .035f); Li(P(u + 1.4f, ST + .12f, -ff), P(u, ST + .85f, -ff), .035f); } }
            Li(P(-6.4f, ST + .92f, -ff), P(6.3f, ST + .92f, -ff), .05f); Li(P(-6.4f, ST + .12f, -ff), P(6.3f, ST + .12f, -ff), .035f);
            for (int i = 0; i < 6; i++) { var q = P(6.7f + i * .3f, 0, .2f); mb.OBox(new Vector3(q.x, 0, q.z), n, 1.1f, .17f, g - .3f, g + ST - i * .2f, KC.Krohv6, vv); }
            Li(P(6.5f, ST + .9f, -.95f), P(8.6f, .85f, -.95f), .05f); { var q = P(8.6f, 0, -.95f); mb.OBox(new Vector3(q.x, 0, q.z), d, .08f, .08f, g, g + 1, KC.Krohv6, va); }
            // lüüra harjal
            for (int i = 0; i < 8; i++) foreach (var sg in new[] { -1f, 1f }) { float a = i / 8f, b = (i + 1) / 8f; Vector3 Q(float t) => P(sg * (.16f + .42f * Mathf.Sin(t * 3.6f + .1f) + (t > .85f ? (t - .85f) * 1.3f : 0)), ST + 5.95f + t * 1.5f, -.4f); Li(Q(a), Q(b), .05f); }
            foreach (var u in new[] { -.15f, 0f, .15f }) Li(P(u, ST + 6f, -.4f), P(u, ST + 7.1f, -.4f), .018f); Li(P(-.45f, ST + 7.05f, -.4f), P(.45f, ST + 7.05f, -.4f), .04f); { var q = P(0, 0, -.4f); mb.OBox(new Vector3(q.x, 0, q.z), d, .6f, .15f, g + ST + 5.4f, g + ST + 5.98f, KC.Krohv6, va); }
            // ovaalne bassein lillede ja vaasiga
            var c = P(-1.2f, 0, -5.6f); c.y = 0; var ki = Lin(new Color32(150, 140, 120, 255)); const int M = 22;
            for (int i = 0; i < M; i++)
            {
                float a = i * 6.2832f / M, b = (i + 1) * 6.2832f / M; Vector3 E(float t, float m, float y) => new Vector3(c.x, g + y, c.z) + d * Mathf.Cos(t) * 4.1f * m + n * Mathf.Sin(t) * 1.9f * m; var on = (E((a + b) * .5f, 1, 0) - new Vector3(c.x, g, c.z)).normalized;
                mb.Quad(E(a, 1, -.2f), E(b, 1, -.2f), E(b, 1, .42f), E(a, 1, .42f), on, KC.Kai, ki); mb.Quad(E(a, .84f, .42f), E(b, .84f, .42f), E(b, 1.03f, .42f), E(a, 1.03f, .42f), Vector3.up, KC.Krohv6, ki); mb.Quad(E(a, .84f, .2f), E(b, .84f, .2f), E(b, .84f, .42f), E(a, .84f, .42f), -on, KC.Kai, ki); mb.Tri(E(a, .84f, .24f), E(b, .84f, .24f), new Vector3(c.x, g + .24f, c.z), Vector3.up, KC.Krohv6, new Color32(40, 32, 24, 255));
                if (i % 2 == 0 && lehtMB != null) lehtMB.Lehed(E(a, .6f, .3f), new Vector3(.6f, .35f, .5f), 7, new Color32(150, 190, 110, 255), i * 7, .42f);
            }
            Pook(mb, new Vector3(c.x, g, c.z), new[] { .5f, .2f, .42f, .5f, .18f, .62f, .2f, .85f, .62f, 1.15f, .72f, 1.3f, .55f, 1.3f }, 12, 0, KC.Krohv6, ki);
        }
        /// Suur Tõll ja Piret suure kalasaagiga (T. Kangro, 2002; OSM n4234626489)
        void TollPiret(MB mb)
        {
            var c2 = new Vector2(-726.6f, -626.4f); float g = GY(c2); var u = new Vector3(.957f, 0, -.29f); var f = new Vector3(.29f, 0, .957f); var c = new Vector3(c2.x, g, c2.y); var pr = new Color32(52, 49, 46, 255); var pt = new Color32(38, 36, 34, 255); var ki = Lin(new Color32(156, 118, 112, 255));
            for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9, b = (i + 1) * Mathf.PI / 9; Vector2 A = c2 + new Vector2(Mathf.Cos(a) * 4.6f, Mathf.Sin(a) * 3.6f), B = c2 + new Vector2(Mathf.Cos(b) * 4.6f, Mathf.Sin(b) * 3.6f); RibQuad(mb, c2, A, B, c2, .04f, 12, new Color32(212, 188, 180, 255)); }
            Vector3 P(float a, float y, float v) => c + u * a + Vector3.up * y + f * v;
            void Jase(Vector3 a, Vector3 b, float r0, float r1) { const int m = 7; for (int i = 0; i <= m; i++) { float t = i / (float)m, r = Mathf.Lerp(r0, r1, t) * (1 + .12f * Mathf.Sin(t * 3.1f)); mb.Ball(Vector3.Lerp(a, b, t), new Vector3(r, r * 1.15f, r), 8, KC.Krohv6, (i & 1) == 0 ? pr : new Color32(48, 45, 43, 255)); } }
            void Jalg(Vector3 puus, Vector3 polv, Vector3 kand, Vector3 ette) { Jase(puus, polv, .36f, .28f); Jase(polv, kand, .28f, .19f); mb.Ball(kand + ette * .28f - Vector3.up * .05f, new Vector3(.27f, .17f, .27f), 8, KC.Krohv6, pr); mb.Ball(kand + ette * .5f - Vector3.up * .1f, new Vector3(.25f, .12f, .25f), 8, KC.Krohv6, pr); for (int i = -2; i <= 2; i++) mb.Ball(kand + ette * .72f + Vector3.Cross(Vector3.up, ette) * i * .095f - Vector3.up * .12f, Vector3.one * .065f, 5, KC.Krohv6, pt); }
            {   // Tõll: lai kere, habe, müts; seisab kindlalt
                const float x = 1.75f; Jalg(P(x - .3f, 1.75f, 0), P(x - .42f, .95f, .12f), P(x - .45f, .18f, 0), f); Jalg(P(x + .3f, 1.75f, 0), P(x + .45f, .95f, .15f), P(x + .5f, .18f, .05f), f);
                mb.Ball(P(x, 2.35f, 0), new Vector3(.72f, .85f, .58f), 10, KC.Krohv6, pr); mb.Ball(P(x, 3.0f, 0), new Vector3(.78f, .5f, .5f), 10, KC.Krohv6, pr); mb.Ball(P(x, 3.72f, .05f), new Vector3(.36f, .42f, .38f), 10, KC.Krohv6, pr); mb.Ball(P(x, 3.42f, .3f), new Vector3(.3f, .36f, .2f), 8, KC.Krohv6, pt); mb.Ball(P(x, 3.72f, .42f), new Vector3(.08f, .1f, .1f), 6, KC.Krohv6, pr); mb.Ball(P(x, 3.98f, 0), new Vector3(.4f, .2f, .42f), 8, KC.Krohv6, pt);
                Jase(P(x - .65f, 3.1f, 0), P(x - .95f, 2.75f, .2f), .24f, .2f); Jase(P(x - .95f, 2.75f, .2f), P(x - 1.2f, 3.15f, .25f), .2f, .16f); Jase(P(x + .65f, 3.1f, 0), P(x + .6f, 2.6f, .5f), .24f, .2f); Jase(P(x + .6f, 2.6f, .5f), P(x - .55f, 2.9f, .6f), .2f, .15f);
            }
            {   // Piret: seelik, üks jalg tantsulises tõstes
                const float x = -1.85f; Jalg(P(x + .2f, 1.7f, 0), P(x + .22f, .95f, .1f), P(x + .2f, .18f, 0), f); Jalg(P(x - .25f, 1.7f, 0), P(x - .95f, 1.5f, .1f), P(x - 1.35f, .95f, .1f), (-u + Vector3.up * .25f).normalized); Pook(mb, P(x, 0, 0), new[] { .95f, 1.35f, .78f, 1.8f, .5f, 2.35f }, 12, 0, KC.Krohv6, pt);
                mb.Ball(P(x, 2.65f, 0), new Vector3(.56f, .62f, .46f), 10, KC.Krohv6, pr); mb.Ball(P(x, 2.85f, .3f), new Vector3(.42f, .24f, .22f), 8, KC.Krohv6, pr); mb.Ball(P(x, 3.55f, .05f), new Vector3(.31f, .37f, .33f), 10, KC.Krohv6, pr); mb.Ball(P(x, 3.65f, -.12f), new Vector3(.37f, .36f, .33f), 9, KC.Krohv6, pt); mb.Ball(P(x, 3.52f, .37f), new Vector3(.06f, .08f, .08f), 6, KC.Krohv6, pr);
                Jase(P(x + .5f, 2.95f, 0), P(x + .8f, 2.6f, .2f), .19f, .16f); Jase(P(x + .8f, 2.6f, .2f), P(x + 1.1f, 3.1f, .25f), .16f, .13f); Jase(P(x - .5f, 2.95f, 0), P(x - .95f, 2.7f, .25f), .19f, .15f); Jase(P(x - .95f, 2.7f, .25f), P(x - 1.2f, 3.2f, .3f), .15f, .12f);
            }
            // kalakast kahe vahel ja kalad servast väljas
            var kc = P(-.05f, 0, .2f); kc.y = 0; var pk = Lin(new Color32(104, 88, 70, 255)); mb.OBox(kc, u, 1.45f, .62f, g + 3.0f, g + 3.12f, KC.LaudValge, pk, 1); foreach (var sg in new[] { -1f, 1f }) { mb.OBox(kc + f * sg * .6f, u, 1.5f, .05f, g + 3.05f, g + 3.6f, KC.LaudValge, pk, .8f); mb.OBox(kc + u * sg * 1.45f, f, .62f, .05f, g + 3.05f, g + 3.6f, KC.LaudValge, pk, .8f); }
            var ka = new Color32(88, 90, 92, 255);
            void Kala(Vector3 p, Vector3 s, float L)
            {
                s.Normalize(); var w = Vector3.Cross(Vector3.up, s); for (int i = 0; i < 7; i++) { float t = i / 6f, r = Mathf.Sin(t * 2.7f + .35f) * .17f * L; mb.Ball(p + s * (t - .5f) * L, new Vector3(r * .75f + .02f, r, r * .75f + .02f), 7, KC.Krohv6, (i & 1) == 0 ? ka : new Color32(78, 80, 82, 255)); }
                var e = p - s * L * .5f; foreach (var sg in new[] { -1f, 1f }) foreach (var nr in new[] { Vector3.up, Vector3.down }) mb.Tri(e, e - s * .3f * L + (w * .18f + Vector3.up * .12f) * sg * L, e - s * .16f * L, nr, KC.Krohv6, ka);
            }
            for (int i = 0; i < 7; i++) { var q = new Vector3(kc.x, g + 3.5f, kc.z) + u * (i - 3) * .38f + f * (Hs(i, 4) - .5f) * .6f + Vector3.up * Hs(i, 8) * .18f; Kala(q, f * (Hs(i, 3) - .5f) * 2 + u * (Hs(i, 5) - .5f) + Vector3.up * .25f, .95f); }
            Kala(P(.4f, .22f, 2.1f), u + f * .4f, 1.5f); { var q = P(-2.9f, .25f, 1.6f); mb.Lump(q, new Vector3(.62f, .42f, .5f), 6, KC.Krohv6, ki, 5); Kala(q + Vector3.up * .55f, u * .7f + f * .5f + Vector3.up * .15f, .95f); }
            // sinised pingid betoonjalgadel promenaadil
            var si = Lin(new Color32(44, 88, 160, 255)); var be = Lin(new Color32(172, 160, 138, 255));
            foreach (var (a, v, an) in new[] { (-5.5f, 4.5f, .2f), (2.5f, 6.5f, .1f), (-9f, 8f, -.2f), (7f, 4.8f, .3f), (-13f, 4f, 0f) })
            {
                var q = c + u * a + f * v; q.y = 0; if (NearRoad(q.x, q.z, .8f) || HouseAt(q.x, q.z, 1) != null) continue; float gy = GY(new Vector2(q.x, q.z)); var e = (u + f * an).normalized; var w = new Vector3(-e.z, 0, e.x);
                mb.OBox(q, e, 1.05f, .34f, gy - .1f, gy + .38f, KC.Krohv6, be); for (int i = 0; i < 4; i++) mb.OBox(q + w * (i * .17f - .26f), e, 1.0f, .065f, gy + .42f, gy + .47f, KC.Krohv6, si); for (int i = 0; i < 3; i++) mb.OBox(q - w * .36f, e, 1.0f, .025f, gy + .56f + i * .16f, gy + .68f + i * .16f, KC.Krohv6, si);
            }
        }
    }
}
