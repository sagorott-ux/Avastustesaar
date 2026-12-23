using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    /// 02.12 (Ott: „autod peaksid olema realistlikumad, mitte kandiliste ratastega“): parkivad autod ristlõigetest venitatud sujuva kerega –
    /// rattakoopad, ümarad viie kodaraga rattad, kaldus klaasid, piidad, tuled, peeglid, uksevahed. Üks mall tüübi ja astme kohta, tükis kõik autod ühes võrgus.
    public static class KuresAuto
    {
        public struct Koht { public Vector3 p; public float a; public int liik; public Color32 col; public Color32 raw; public bool glb; /* glb: lähedal asendatakse valmismudeliga (KuresLiiklus.ParkKaader), raw = kerevärv enne varjutust */ }
        class Mall { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Color> c = new List<Color>(); public List<float> g = new List<float>(); public List<int> t = new List<int>(); }
        class Tyyp
        {
            public float L, W, S, R, kT, kE, A0, A1, B0, B1, C0; // pool-pikkus, poollaius, lävi, ratta r, teljed taga/ees; tagaklaas x = A0..A1, esiklaas B0..B1, C0 = küljeakende tagaserv
            public float[] T; public float bt, be; public bool van, plast;
        }
        // T: x, kõrgus mööda katusejoont tagant ette
        static readonly Tyyp[] TY = {
            new Tyyp { L = 2.1f, W = .89f, S = .2f, R = .315f, kT = -1.3f, kE = 1.32f, A0 = -2.0f, A1 = -1.6f, B0 = .34f, B1 = 1.02f, C0 = -1.5f, bt = .97f, be = .9f,
                T = new[] { -2.1f, .74f, -2.09f, .92f, -2f, 1.04f, -1.78f, 1.28f, -1.6f, 1.4f, -1.2f, 1.45f, -.6f, 1.47f, -.1f, 1.46f, .34f, 1.4f, .68f, 1.2f, 1.02f, .98f, 1.12f, .95f, 1.5f, .89f, 1.8f, .8f, 1.98f, .7f, 2.07f, .6f, 2.1f, .52f } }, // luukpära
            new Tyyp { L = 2.32f, W = .9f, S = .2f, R = .32f, kT = -1.38f, kE = 1.45f, A0 = -1.62f, A1 = -.98f, B0 = .42f, B1 = 1.14f, C0 = -1.12f, bt = .98f, be = .9f,
                T = new[] { -2.32f, .72f, -2.31f, .92f, -2.24f, 1f, -1.95f, 1.02f, -1.62f, 1.05f, -1.3f, 1.23f, -.98f, 1.39f, -.6f, 1.44f, -.1f, 1.45f, .42f, 1.38f, .78f, 1.18f, 1.14f, .97f, 1.24f, .94f, 1.68f, .88f, 2f, .79f, 2.2f, .69f, 2.29f, .59f, 2.32f, .5f } }, // sedaan
            new Tyyp { L = 2.3f, W = .9f, S = .2f, R = .325f, kT = -1.36f, kE = 1.42f, A0 = -2.22f, A1 = -1.9f, B0 = .42f, B1 = 1.12f, C0 = -1.82f, bt = 1f, be = .91f,
                T = new[] { -2.3f, .74f, -2.29f, .94f, -2.22f, 1.06f, -2.06f, 1.28f, -1.9f, 1.42f, -1.5f, 1.47f, -.7f, 1.49f, -.1f, 1.48f, .42f, 1.41f, .77f, 1.21f, 1.12f, .99f, 1.22f, .96f, 1.64f, .9f, 1.96f, .81f, 2.17f, .7f, 2.27f, .6f, 2.3f, .5f } }, // universaal
            new Tyyp { L = 2.24f, W = .93f, S = .29f, R = .36f, kT = -1.32f, kE = 1.36f, A0 = -2.14f, A1 = -1.8f, B0 = .36f, B1 = 1.06f, C0 = -1.7f, bt = 1.1f, be = 1.03f, plast = true,
                T = new[] { -2.24f, .84f, -2.23f, 1.05f, -2.14f, 1.17f, -1.96f, 1.42f, -1.8f, 1.57f, -1.4f, 1.63f, -.7f, 1.66f, -.1f, 1.65f, .36f, 1.58f, .71f, 1.35f, 1.06f, 1.12f, 1.18f, 1.08f, 1.58f, 1.03f, 1.9f, .95f, 2.1f, .83f, 2.2f, .7f, 2.24f, .58f } }, // linnamaastur
            new Tyyp { L = 2.48f, W = .96f, S = .24f, R = .345f, kT = -1.5f, kE = 1.55f, A0 = -2.46f, A1 = -2.4f, B0 = 1.06f, B1 = 1.76f, C0 = .1f, bt = 1.22f, be = 1.16f, van = true,
                T = new[] { -2.48f, .9f, -2.47f, 1.3f, -2.42f, 1.82f, -2.36f, 1.92f, -2.2f, 1.97f, -1f, 1.99f, .2f, 1.98f, .86f, 1.95f, 1.06f, 1.87f, 1.4f, 1.52f, 1.76f, 1.18f, 1.9f, 1.12f, 2.16f, 1.04f, 2.34f, .92f, 2.44f, .76f, 2.48f, .6f } } }; // kaubik
        public const int TYYPE = 5;
        // r = -1: auto värv; -0,28: auto värv tumedam (uksevahe)
        static readonly Color VARV = new Color(-1, 0, 0), VAHE = new Color(-.28f, 0, 0), KL = new Color(.012f, .016f, .02f), MUST = new Color(.011f, .011f, .012f), PLAST = new Color(.022f, .022f, .024f), TULI = new Color(.62f, .66f, .7f), PUNA = new Color(.30f, .008f, .008f), NR = new Color(.6f, .6f, .58f), VELG = new Color(.36f, .37f, .39f), VELG2 = new Color(.2f, .205f, .21f);
        static readonly Mall[] mallid = new Mall[TYYPE * 3];
        static float Jv(float[] f, float x) { if (x <= f[0]) return f[1]; for (int i = 2; i < f.Length; i += 2) if (x <= f[i]) return Mathf.Lerp(f[i - 1], f[i + 1], Mathf.InverseLerp(f[i - 2], f[i], x)); return f[f.Length - 1]; }
        static void Nelik(Mall m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Color col, float g)
        {
            int o = m.v.Count; m.v.Add(a); m.v.Add(b); m.v.Add(c); m.v.Add(d); m.n.Add(na); m.n.Add(nb); m.n.Add(nc); m.n.Add(nd); for (int i = 0; i < 4; i++) { m.c.Add(col); m.g.Add(g); }
            Kolm(m, o, o + 1, o + 2); Kolm(m, o, o + 2, o + 3);
        }
        static void Kolm(Mall m, int a, int b, int c) { if (Vector3.Cross(m.v[b] - m.v[a], m.v[c] - m.v[a]).sqrMagnitude < 1e-10f) return; m.t.Add(a); m.t.Add(b); m.t.Add(c); }
        static void Lapp(Mall m, Vector3 c, Vector3 u, Vector3 w, Vector3 n, Color col, float g) { Nelik(m, c - u - w, c + u - w, c + u + w, c - u + w, n, n, n, n, col, g); }
        static void Kast(Mall m, Vector3 lo, Vector3 hi, Color col, float g)
        {
            var c = (lo + hi) * .5f; var e = (hi - lo) * .5f; Vector3 x = new Vector3(e.x, 0, 0), y = new Vector3(0, e.y, 0), z = new Vector3(0, 0, e.z);
            Lapp(m, c + x, z, y, Vector3.right, col, g); Lapp(m, c - x, z, y, Vector3.left, col, g); Lapp(m, c + z, x, y, Vector3.forward, col, g); Lapp(m, c - z, x, y, Vector3.back, col, g); Lapp(m, c + y, x, z, Vector3.up, col, g);
        }
        static float Tj(Tyyp q, float x) { return Jv(q.T, x) + .1f * Mathf.SmoothStep(0, 1, (x - q.L + .95f) / .6f); } // 02.12 nina kõrgemaks, ei vaju alla
        static Vector3 Mi(Vector3 a, float s) { return new Vector3(a.x, a.y, a.z * s); }
        static bool Sama(float a, float b) { return Mathf.Abs(a - b) < .01f; }
        /// kohalik ruum: x = ette, y = üles, z = külg
        /// aste 0 = peen (< 30 m), 1 = keskmine, 2 = kauge (> 100 m: rattakoobasteta, ~110 kolmnurka)
        static Mall Ehita(int ti, int aste)
        {
            bool peen = aste == 0, vk = aste == 2; var q = TY[ti]; var m = new Mall(); float Ra = q.R + .055f; const int NP = 8; var teljed = new[] { q.kT, q.kE };
            // ristlõigete asukohad: profiili punktid, rattakoopad, akende ja piitade piirid
            var X = new List<float>(); int nT = q.T.Length / 2;
            for (int i = 0; i < nT; i++) { float x = q.T[2 * i]; if (peen || i == 0 || i == nT - 1 || Sama(x, q.B0) || Sama(x, q.B1) || Sama(x, q.A0) || Sama(x, q.A1)) X.Add(x); }
            float bp = q.van ? .2f : -.1f, sab = -q.L + .2f, esi = q.L - .34f; if (!vk) { X.Add(q.C0); X.Add(sab); X.Add(esi); } if (peen) { X.Add(bp - .045f); X.Add(bp + .045f); if (!q.van) { X.Add(q.C0 + .34f); X.Add(q.C0 + .39f); } }
            if (!vk) foreach (float k in teljed) foreach (float f in peen ? new[] { -1f, -.94f, -.75f, -.4f, 0, .4f, .75f, .94f, 1f } : new[] { -1f, 1f }) X.Add(k + f * Ra);
            X.Sort(); for (int i = X.Count - 2; i > 0; i--) if (X[i + 1] - X[i] < .009f) X.RemoveAt(i);
            int N = X.Count; var P = new Vector3[N, NP]; var R = new Vector3[N, NP];
            for (int i = 0; i < N; i++)
            {
                float x = X[i], T = Tj(q, x), e = Mathf.Clamp01((Mathf.Abs(x) - (q.L - .75f)) / .75f), W = q.W * (1 - (x > 0 ? .3f : .2f) * e * e * e) * (1 - .02f * Mathf.Abs(x) / q.L);
                float B = Mathf.Min(Mathf.Lerp(q.bt, q.be, (x + q.L) / (2 * q.L)), T - .035f), S = q.S + .1f * Mathf.SmoothStep(0, 1, (q.kT - Ra - x) / (q.L + q.kT - Ra)) + .05f * Mathf.SmoothStep(0, 1, (x - q.kE - Ra) / (q.L - q.kE - Ra)), k = Mathf.Clamp01((T - B) / .42f), wr = W * Mathf.Lerp(.9f, q.van ? .84f : .69f, k), ar = 0, h = .3f + .7f * k;
                if (!vk) foreach (float kk in teljed) { float d = Mathf.Abs(x - kk); if (d <= Ra + .001f) ar = Mathf.Max(ar, q.R + Mathf.Sqrt(Mathf.Max(0, Ra * Ra - d * d))); }
                P[i, 0] = new Vector3(x, S, W * .95f); P[i, 1] = new Vector3(x, S + (B - S) * .34f, W * .995f); P[i, 2] = new Vector3(x, S + (B - S) * .74f, W); P[i, 3] = new Vector3(x, B, W * .955f);
                P[i, 4] = new Vector3(x, T - .06f * h, wr); P[i, 5] = new Vector3(x, T - .03f * h, wr * .93f); P[i, 6] = new Vector3(x, T - .006f, wr * .55f); P[i, 7] = new Vector3(x, T, 0);
                if (ar > 0) for (int j = 0; j < 3; j++) if (P[i, j].y < ar + j * .012f) P[i, j] = new Vector3(x, Mathf.Min(ar + j * .012f, B - .02f), P[i, j].z);
            }
            for (int i = 0; i < N; i++) for (int j = 0; j < NP; j++)
                {
                    int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(N - 1, i + 1), j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(NP - 1, j + 1); var du = P[i1, j] - P[i0, j]; var dv = P[i, j1] - P[i, j0];
                    if (j < 3) { du = new Vector3(1, 0, (P[i1, 2].z - P[i0, 2].z) / Mathf.Max(.02f, X[i1] - X[i0])); dv = new Vector3(0, 1, j == 0 ? .22f : j == 1 ? .07f : -.12f); } // rattakoopa serv ei tohi külge lohku varjutada
                    var n = Vector3.Cross(du, dv).normalized; if (j == 7) { n.z = 0; n.Normalize(); } if (n.sqrMagnitude < .5f) n = Vector3.up; if (j < 4 ? n.z < 0 : n.y < 0) n = -n; R[i, j] = n;
                }
            int[] jr = peen ? new[] { 0, 1, 2, 3, 4, 5, 6, 7 } : vk ? new[] { 0, 3, 4, 7 } : new[] { 0, 2, 3, 4, 7 };
            foreach (float s in new[] { 1f, -1f })
                for (int i = 0; i + 1 < N; i++) for (int jj = 0; jj + 1 < jr.Length; jj++)
                    {
                        int j = jr[jj], l = jr[jj + 1]; float x = (X[i] + X[i + 1]) * .5f, kb = (P[i, 4].y - P[i, 3].y + P[i + 1, 4].y - P[i + 1, 3].y) * .5f, g = .9f; var col = VARV;
                        if (j == 0 && q.plast) { col = PLAST; g = .15f; }
                        else if (j == 3)
                        {
                            bool aken = kb > .1f && x < q.B1 - .1f && x > q.C0;
                            if (aken && peen && (Mathf.Abs(x - bp) < .045f || !q.van && x > q.C0 + .34f && x < q.C0 + .39f)) { col = MUST; g = .5f; } else if (aken) { col = KL; g = 1; } else if (x > q.B0 && x < q.B1 && kb > .03f) { col = MUST; g = .4f; }
                        }
                        else if (j >= (peen ? 5 : 4) && (x > q.B0 && x < q.B1 || x > q.A0 && x < q.A1 && !q.van)) { col = KL; g = 1; }
                        else if (j == 2 && x > esi && x < q.L - .02f) { col = TULI; g = 1; }
                        else if (j == 2 && x < sab) { col = PUNA; g = 1; }
                        Nelik(m, Mi(P[i, j], s), Mi(P[i + 1, j], s), Mi(P[i + 1, l], s), Mi(P[i, l], s), Mi(R[i, j], s), Mi(R[i + 1, j], s), Mi(R[i + 1, l], s), Mi(R[i, l], s), col, g);
                    }
            foreach (int i in new[] { 0, N - 1 }) { var n = new Vector3(i == 0 ? -1 : 1, 0, 0); for (int jj = 0; jj + 1 < jr.Length; jj++) { int j = jr[jj], l = jr[jj + 1]; Nelik(m, Mi(P[i, j], -1), P[i, j], P[i, l], Mi(P[i, l], -1), n, n, n, n, VARV, .9f); } } // otsad
            if (!vk) Kast(m, new Vector3(-q.L + .4f, q.S - .02f, -q.W * .73f), new Vector3(q.L - .5f, Mathf.Min(q.R + Ra + .03f, q.be - .08f), q.W * .73f), MUST, 0); // põhi ja koobaste sisemus
            // rattad
            int SG = peen ? 20 : 8; float wo = q.W * .965f, rv = q.R * .7f;
            foreach (float s in new[] { 1f, -1f }) foreach (float k in teljed)
                {
                    var n = new Vector3(0, 0, s); float sk = s, kx = k; System.Func<float, float, float, Vector3> C = (a, r, o) => new Vector3(kx + Mathf.Cos(a) * r, q.R + Mathf.Sin(a) * r, sk * (wo - o));
                    if (vk) { Nelik(m, C(1.0472f, q.R, -.02f), C(2.0944f, q.R, -.02f), C(3.14159f, q.R, -.02f), C(0, q.R, -.02f), n, n, n, n, MUST, .05f); Nelik(m, C(0, q.R, -.02f), C(3.14159f, q.R, -.02f), C(4.18879f, q.R, -.02f), C(5.23599f, q.R, -.02f), n, n, n, n, MUST, .05f); continue; }
                    if (!peen)
                    {   // kaugel: kaheksanurkne rehv ja velg (4 nelinurka kumbki)
                        for (int i = 0; i < 4; i++) { float a0 = i * 1.5708f, am = a0 + .7854f, a1 = a0 + 1.5708f; Nelik(m, C(0, 0, 0), C(a0, q.R, .01f), C(am, q.R, .01f), C(a1, q.R, .01f), n, n, n, n, MUST, .05f); Nelik(m, C(0, 0, -.012f), C(a0, rv, -.012f), C(am, rv, -.012f), C(a1, rv, -.012f), n, n, n, n, VELG2, .5f); }
                        continue;
                    }
                    for (int i = 0; i < SG; i++)
                    {
                        float a0 = i * 6.28319f / SG, a1 = (i + 1) * 6.28319f / SG, am = (a0 + a1) * .5f; var d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0); var d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                        Nelik(m, C(a0, rv, 0), C(a1, rv, 0), C(a1, q.R, .03f), C(a0, q.R, .03f), n, n, (n + d1 * .8f).normalized, (n + d0 * .8f).normalized, MUST, .06f); // rehvi külg
                        Nelik(m, C(a0, q.R, .03f), C(a1, q.R, .03f), C(a1, q.R, .21f), C(a0, q.R, .21f), d0, d1, d1, d0, MUST, 0); // turvis
                        Nelik(m, C(a0, rv * .9f, .012f), C(a1, rv * .9f, .012f), C(a1, rv, .002f), C(a0, rv, .002f), n, n, n, n, VELG, .7f); // velje äär, viis kodarat, vahel tume süvend
                        bool kod = i % 4 == 0 || i % 4 == 3; float o2 = kod ? .014f : .07f; Nelik(m, C(0, 0, .03f), C(a1, rv * .9f, o2), C(am, rv * .9f, o2), C(a0, rv * .9f, o2), n, n, n, n, kod ? VELG : MUST, kod ? .7f : 0);
                    }
                }
            if (vk) { Debug.Log("[K] auto " + ti + " vaga kauge " + m.t.Count / 3); return m; }
            // numbrimärgid, pamperi alaosa
            float xf = q.L + .006f, xr = -q.L - .006f, yn = Mathf.Min(.5f, q.T[q.T.Length - 1] - .02f) + (q.plast || q.van ? .05f : 0);
            Lapp(m, new Vector3(xf + .006f, yn, 0), new Vector3(0, 0, .26f), new Vector3(0, .055f, 0), Vector3.right, NR, .3f); Lapp(m, new Vector3(xf, q.S + .12f, 0), new Vector3(0, 0, q.W * .56f), new Vector3(0, .06f, 0), Vector3.right, PLAST, .1f);
            Lapp(m, new Vector3(xr - .004f, q.T[1] - .1f, 0), new Vector3(0, 0, .26f), new Vector3(0, .055f, 0), Vector3.left, NR, .3f); Lapp(m, new Vector3(xr, q.S + .16f, 0), new Vector3(0, 0, q.W * .66f), new Vector3(0, .07f, 0), Vector3.left, PLAST, .1f);
            if (!peen) { Debug.Log("[K] auto " + ti + " kauge " + m.t.Count / 3); return m; }
            {   // iluvõre esituled vahel (järgib kaldu nina)
                float x0 = q.L - .12f, x1 = q.L - .012f; var a = new Vector3(x0, Tj(q, x0), 0); var b = new Vector3(x1, Tj(q, x1), 0); var n = new Vector3(-(b - a).y, (b - a).x, 0).normalized; var z = new Vector3(0, 0, q.W * .36f); a += n * .008f; b += n * .008f; Nelik(m, a - z, a + z, b + z, b - z, n, n, n, n, PLAST, .5f);
            }
            foreach (float s in new[] { 1f, -1f })
            {
                foreach (float ux in q.van ? new[] { .18f, 1.12f } : new[] { q.kT + Ra + .04f, -.1f, q.kE - Ra - .1f })
                {   // uksevahed
                    int i = 0; while (i + 2 < N && X[i + 1] < ux) i++; float f = Mathf.InverseLerp(X[i], X[i + 1], ux);
                    for (int j = 0; j < 3; j++) { var a = Vector3.Lerp(P[i, j], P[i + 1, j], f); var b = Vector3.Lerp(P[i, j + 1], P[i + 1, j + 1], f); a.x = b.x = ux; a.z += .004f; b.z += .004f; var w = new Vector3(.006f, 0, 0); var n = new Vector3(0, 0, s); Nelik(m, Mi(a - w, s), Mi(a + w, s), Mi(b + w, s), Mi(b - w, s), n, n, n, n, VAHE, .1f); }
                }
                foreach (float hx in q.van ? new[] { .34f } : new[] { -.28f, q.kT + Ra + .16f }) Kast(m, new Vector3(hx - .09f, q.be - .12f, s > 0 ? q.W - .01f : -q.W - .02f), new Vector3(hx + .09f, q.be - .09f, s > 0 ? q.W + .02f : -q.W + .01f), q.plast ? PLAST : VARV, .8f); // käepidemed
                float mx = q.B1 - .3f, my = q.be + .06f; Kast(m, new Vector3(mx - .05f, my, s > 0 ? q.W * .9f : -q.W - .17f), new Vector3(mx + .06f, my + .13f, s > 0 ? q.W + .17f : -q.W * .9f), VARV, .8f); Lapp(m, new Vector3(mx - .053f, my + .065f, s * (q.W + .07f)), new Vector3(0, 0, .085f), new Vector3(0, .05f, 0), Vector3.left, KL, 1); // peegel
                Lapp(m, new Vector3(xf + .002f, q.S + .12f, s * q.W * .6f), new Vector3(0, 0, .05f), new Vector3(0, .04f, 0), Vector3.right, TULI, 1); // udutuli
                if (q.van) Lapp(m, new Vector3(-q.L + .022f, 1.5f, s * .38f), new Vector3(0, 0, .3f), new Vector3(.015f, .2f, 0), new Vector3(-1, .05f, 0), KL, 1); // kaubiku tagaaknad
            }
            Debug.Log("[K] auto " + ti + " peen " + m.t.Count / 3); return m;
        }
        static Material mat; static bool otsitud;
        public static Material Mat() { if (otsitud) return mat; otsitud = true; var sh = Resources.Load<Shader>("K/KuresAuto"); if (sh == null || !sh.isSupported) { Debug.Log("[K] autovarjutaja puudu"); return null; } mat = new Material(sh) { name = "kures_auto" }; return mat; }
        public static GameObject Vork(string nm, Transform parent, List<Koht> L, int aste, out int tris)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var u = new List<Vector2>(); var t = new List<int>();
            foreach (var k in L)
            {
                int mi = k.liik * 3 + aste; if (mallid[mi] == null) mallid[mi] = Ehita(k.liik, aste); var m = mallid[mi]; int o = v.Count; var f = new Vector3(Mathf.Cos(k.a), 0, Mathf.Sin(k.a)); var w = new Vector3(-f.z, 0, f.x);
                for (int i = 0; i < m.v.Count; i++)
                {
                    var a = m.v[i]; v.Add(k.p + f * a.x + Vector3.up * a.y + w * a.z); a = m.n[i]; n.Add(f * a.x + Vector3.up * a.y + w * a.z); var q = m.c[i]; u.Add(new Vector2(m.g[i], 0));
                    c.Add(q.r < -.9f ? k.col : q.r < 0 ? new Color32((byte)(k.col.r * -q.r), (byte)(k.col.g * -q.r), (byte)(k.col.b * -q.r), 255) : (Color32)q);
                }
                for (int i = 0; i < m.t.Count; i += 3)
                {   // pöörd normaali järgi
                    int a = o + m.t[i], b = o + m.t[i + 1], d = o + m.t[i + 2]; bool ok = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]), n[a] + n[b] + n[d]) >= 0; t.Add(a); t.Add(ok ? b : d); t.Add(ok ? d : b);
                }
            }
            tris = t.Count / 3; var go = new GameObject(nm); go.transform.SetParent(parent, false); var me = new Mesh { name = nm, indexFormat = IndexFormat.UInt32 }; me.SetVertices(v); me.SetNormals(n); me.SetColors(c); me.SetUVs(0, u); me.SetTriangles(t, 0); me.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = me; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = aste == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On; mr.receiveShadows = true; return go;
        }
    }
}
