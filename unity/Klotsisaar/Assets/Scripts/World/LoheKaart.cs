// O-268 Lohesaare põhiplaan (tools/saar/lohesaar/pohiplaan/): teedevõrk (ringtee, peatelg, 4 haru), jõed (mägedest järve ja merre / laguuni),
// sillad (arvutatud: kus tee ületab jõe), Kristallirong lõunasse (Kristallimägi → Vanapuu → Klotsu küla → Sadamalinn) jaamadega.
// Kõik andmed siin; RoadDist (Free, teede värv), HRaw (jõesängid) ja robotiringtee (TOUR) loevad neid.
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Lohesaar
    {
        static Vector2 V(float x, float z) { return new Vector2(x, z); }
        // ---------- teed ----------
        static readonly Vector2[] RING0 = { V(0, -218), V(0, -150), V(60, -160), V(128, -96), V(165, -55), V(160, -10), V(158, 40), V(160, 90), V(125, 128), V(60, 135), V(20, 136), V(-14, 136), V(-40, 152), V(-90, 150), V(-130, 118), V(-138, 60), V(-145, -40), V(-120, -72), V(-112, -104), V(-118, -138), V(-60, -200), V(0, -218) };
        static readonly Vector2[][] ROADS0 = {
            RING0,
            new[] { V(60, -160), V(-60, -150), V(-118, -138) },                                   // Sadamalinna põhjaserv (vana)
            new[] { V(0, -150), V(0, -80) },                                                       // peatelg: linn → küla värav
            new[] { V(0, -80), V(-3, -62), V(1, -46), V(2, -38), V(3, -20), V(-6, 15), V(-9, 38) },           // peatelg läbi küla platsi Vanapuu poole
            new[] { V(-9, 38), V(-16, 60), V(-16, 90), V(-8, 115), V(6, 145) },                    // peatelg: Vanapuu → Kristallimäe jaam
            new[] { V(-16, 60), V(-80, 90), V(-130, 118), V(-150, 118) },                          // haru läände: Kosemets
            new[] { V(-9, 38), V(5, 20), V(60, 8), V(130, 4), V(172, 5) },                         // haru itta: Talud
            new[] { V(0, -80), V(-60, -90), V(-112, -104) },                                       // küla → laguun
            new[] { V(0, -80), V(40, -88), V(85, -100), V(128, -96) },                             // küla → Geisrite org
        };
        // ---------- jõed (allikast suudmeni) ----------
        static readonly Vector2[][] RIVERS0 = {
            new[] { V(54, 166), V(48, 145), V(42, 120), V(39, 98), V(37, 78), V(35, 64), V(44, 38), V(52, 26), V(61, 4), V(70, -20), V(76, -50), V(80, -80), V(83, -110), V(86, -140), V(90, -172), V(94, -205), V(98, -238), V(101, -268) },
            new[] { V(-143, 127), V(-147, 110), V(-152, 90), V(-158, 65), V(-162, 40), V(-165, 10), V(-168, -20), V(-171, -48), V(-173, -72), V(-175, -88) },
            new[] { V(170, 110), V(150, 100), V(130, 90), V(110, 80), V(90, 72), V(70, 62), V(54, 54) },
        };
        // ---------- looduslik kuju (Ott 25.11: „Looduses sirgeid jooni väga pole“): sile kõver + looklemine lõikude vahel, tipud (ristmikud) paigal ----------
        static Vector2[] Curvy(Vector2[] c, float step, float amp, int seed)
        {
            var o = new List<Vector2>();
            for (int i = 0; i + 1 < c.Length; i++)
            {
                var p0 = c[Mathf.Max(0, i - 1)]; var p1 = c[i]; var p2 = c[i + 1]; var p3 = c[Mathf.Min(c.Length - 1, i + 2)];
                float L = (p2 - p1).magnitude; int n = Mathf.Max(2, Mathf.CeilToInt(L / step)); var nr = new Vector2(-(p2 - p1).y, (p2 - p1).x) / Mathf.Max(.01f, L);
                float a = amp * Mathf.Clamp01((L - 10) / 40f) * TownFade((p1 + p2) * .5f);
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                    var q = .5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
                    float tf = Mathf.Min(TownFade(p1), TownFade(p2)); q = Vector2.Lerp(Vector2.Lerp(p1, p2, t), q, tf); // linnas/külas sirge (majad on paigas)
                    float w = Mathf.Sin(Mathf.PI * t), nz = (Mathf.PerlinNoise(seed * 3.1f + i * .7f, t * L * .045f) - .5f) * 2f + .5f * Mathf.Sin(t * L * .09f + seed + i);
                    o.Add(q + nr * (a * w * nz));
                }
            }
            o.Add(c[c.Length - 1]); return o.ToArray();
        }
        /// linnas ja külas kuju ei muudeta (majad on teede järgi paigas)
        static float TownFade(Vector2 p) { return Mathf.Min(Mathf.InverseLerp(70, 95, (p - new Vector2(0, -205)).magnitude), Mathf.InverseLerp(40, 60, (p - new Vector2(2, -40)).magnitude)); }
        static Vector2[] RING { get { return ROADS[0]; } } // robotiringtee = maalitud ringtee
        static readonly Vector2[][] ROADS = CurvyAll(ROADS0, 6f, 5f, 10);
        static readonly Vector2[][] RIVERS = CurvyAll(RIVERS0, 4f, 9f, 40);
        static Vector2[][] CurvyAll(Vector2[][] a, float step, float amp, int seed) { var r = new Vector2[a.Length][]; for (int i = 0; i < a.Length; i++) r[i] = Curvy(a[i], step, amp, seed + i); return r; }

        // ---------- Kristallirong lõunasse ----------
        static readonly Vector2[] RAIL = { V(-14, 142), V(-24, 126), V(-30, 110), V(-34, 90), V(-35, 70), V(-33, 52), V(-30, 38), V(-33, 18), V(-38, 0), V(-42, -15), V(-44, -30), V(-43, -46), V(-40, -62), V(-36, -82), V(-32, -100), V(-28, -120), V(-24, -138) };
        public static readonly Vector2[] JAAMAD = { V(-30, 38), V(-40, -62), V(-24, -138) };
        static readonly string[] JAAMA_NIMI = { "Vanapuu", "Klotsu küla", "Sadamalinn" };

        // ---------- kaugused ----------
        static float SegD2(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.01f, ab.sqrMagnitude)); return (a + ab * t - p).sqrMagnitude; }
        static float PolyD(Vector2[] pl, Vector2 p) { float best = 1e9f; for (int i = 0; i + 1 < pl.Length; i++) { var a = pl[i]; var b = pl[i + 1]; float dx = Mathf.Max(0, Mathf.Max(Mathf.Min(a.x, b.x) - p.x, p.x - Mathf.Max(a.x, b.x))), dz = Mathf.Max(0, Mathf.Max(Mathf.Min(a.y, b.y) - p.y, p.y - Mathf.Max(a.y, b.y))); if (dx * dx + dz * dz >= best) continue; best = Mathf.Min(best, SegD2(p, a, b)); } return Mathf.Sqrt(best); }
        static Rect[] roadBox, riverBox; static Rect railBox;
        static Rect BoxOf(Vector2[] pl, float pad) { float x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f; foreach (var p in pl) { x0 = Mathf.Min(x0, p.x); z0 = Mathf.Min(z0, p.y); x1 = Mathf.Max(x1, p.x); z1 = Mathf.Max(z1, p.y); } return new Rect(x0 - pad, z0 - pad, x1 - x0 + 2 * pad, z1 - z0 + 2 * pad); }
        static void Boxes()
        {
            if (roadBox != null) return;
            roadBox = new Rect[ROADS.Length]; for (int i = 0; i < ROADS.Length; i++) roadBox[i] = BoxOf(ROADS[i], 12);
            riverBox = new Rect[RIVERS.Length]; for (int i = 0; i < RIVERS.Length; i++) riverBox[i] = BoxOf(RIVERS[i], 24);
            railBox = BoxOf(RAIL, 12);
        }
        const int DG = 640; const float DS = 1f; static float[] roadGrid, riverGrid;
        static float[] MakeGrid(System.Func<float, float, float> f) { var g = new float[(DG + 1) * (DG + 1)]; for (int j = 0; j <= DG; j++) for (int i = 0; i <= DG; i++) g[j * (DG + 1) + i] = Mathf.Min(60f, f(-HALF + i * DS, -HALF + j * DS)); return g; }
        static float Samp(float[] g, float x, float z)
        {
            float fx = Mathf.Clamp((x + HALF) / DS, 0, DG - .001f), fz = Mathf.Clamp((z + HALF) / DS, 0, DG - .001f); int i = (int)fx, j = (int)fz; fx -= i; fz -= j; int k = j * (DG + 1) + i;
            return Mathf.Lerp(Mathf.Lerp(g[k], g[k + 1], fx), Mathf.Lerp(g[k + DG + 1], g[k + DG + 2], fx), fz);
        }
        /// kaugus lähima teeni või raudteeni (Free, majade paigutus, maapinna rada) – 1 m võrgust
        const float CAP = 30f;
        static float[] Stamp(Vector2[][] lines)
        {
            int N = DG + 1; var g = new float[N * N]; for (int i = 0; i < g.Length; i++) g[i] = CAP * CAP;
            foreach (var pl in lines) for (int s = 0; s + 1 < pl.Length; s++)
                {
                    var a = pl[s]; var b = pl[s + 1]; int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - CAP + HALF) / DS)), i1 = Mathf.Min(DG, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + CAP + HALF) / DS));
                    int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - CAP + HALF) / DS)), j1 = Mathf.Min(DG, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + CAP + HALF) / DS));
                    var ab = b - a; float l2 = Mathf.Max(.0001f, ab.sqrMagnitude);
                    for (int j = j0; j <= j1; j++) { float z = -HALF + j * DS; for (int i = i0; i <= i1; i++) { float x = -HALF + i * DS; float t = Mathf.Clamp01(((x - a.x) * ab.x + (z - a.y) * ab.y) / l2); float dx = a.x + ab.x * t - x, dz = a.y + ab.y * t - z; float d2 = dx * dx + dz * dz; int k = j * N + i; if (d2 < g[k]) g[k] = d2; } }
                }
            for (int i = 0; i < g.Length; i++) g[i] = Mathf.Sqrt(g[i]); return g;
        }
        static float RoadDist(float x, float z) { if (roadGrid == null) { var all = new List<Vector2[]>(ROADS); all.Add(RAIL); roadGrid = Stamp(all.ToArray()); } return Samp(roadGrid, x, z); }
        static float RiverDist(float x, float z) { if (riverGrid == null) riverGrid = Stamp(RIVERS); return Samp(riverGrid, x, z); }
        static float RoadDistExact(float x, float z)
        {
            Boxes(); var p = new Vector2(x, z); float best = 1e9f;
            for (int i = 0; i < ROADS.Length; i++) if (roadBox[i].Contains(p)) best = Mathf.Min(best, PolyD(ROADS[i], p));
            if (railBox.Contains(p)) best = Mathf.Min(best, PolyD(RAIL, p));
            return best;
        }
        /// jaama ümbrus vaba (puud ei varja jaama, robot 25.11)
        static bool NearJaam(float x, float z, float r) { var p = new Vector2(x, z); foreach (var j in JAAMAD) if ((j - p).magnitude < r) return true; return (KM_JAAM - p).magnitude < r; }
        /// 1 = kõrged künkad lubatud, 0 = paik või tee (tasane): paikade ümber ja teede ääres kahaneb
        static readonly Vector3[] TASANE = { new Vector3(0, -205, 75), new Vector3(2, -40, 52), new Vector3(0, 70, 42), new Vector3(34, 46, 30), new Vector3(195, 10, 62), new Vector3(130, -120, 48), new Vector3(-175, -95, 60), new Vector3(-168, 135, 40), new Vector3(0, 195, 58), new Vector3(158, 150, 55), new Vector3(6, 141, 22) };
        static float HillMask(float x, float z)
        {
            float m = 1; var p = new Vector2(x, z);
            foreach (var t in TASANE) { float d = (p - new Vector2(t.x, t.y)).magnitude; m = Mathf.Min(m, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(t.z * .75f, t.z * 1.25f, d))); if (m <= 0) return 0; }
            float rd = RoadDist(x, z); m = Mathf.Min(m, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5f, 26f, rd)));
            return m;
        }
        static float RiverDistExact(float x, float z)
        {
            Boxes(); var p = new Vector2(x, z); float best = 1e9f;
            for (int i = 0; i < RIVERS.Length; i++) if (riverBox[i].Contains(p)) best = Mathf.Min(best, PolyD(RIVERS[i], p));
            return best;
        }
        // ---------- sillad: tee × jõgi ----------
        public struct Sild { public Vector2 p, road, river; }
        static List<Sild> sillad;
        static bool SegX(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 q)
        {
            q = Vector2.zero; float den = (a.x - b.x) * (c.y - d.y) - (a.y - b.y) * (c.x - d.x); if (Mathf.Abs(den) < 1e-6f) return false;
            float t = ((a.x - c.x) * (c.y - d.y) - (a.y - c.y) * (c.x - d.x)) / den, u = -((a.x - b.x) * (a.y - c.y) - (a.y - b.y) * (a.x - c.x)) / den;
            if (t < 0 || t > 1 || u < 0 || u > 1) return false; q = a + (b - a) * t; return true;
        }
        public static List<Sild> Sillad
        {
            get
            {
                if (sillad != null) return sillad; sillad = new List<Sild>();
                foreach (var rd in ROADS) for (int i = 0; i + 1 < rd.Length; i++) foreach (var rv in RIVERS) for (int j = 0; j + 1 < rv.Length; j++)
                            {
                                Vector2 q; if (!SegX(rd[i], rd[i + 1], rv[j], rv[j + 1], out q)) continue; bool dup = false; foreach (var s in sillad) if ((s.p - q).magnitude < 8) dup = true; if (dup) continue;
                                if ((q - LAKE).magnitude < 24) continue;
                                sillad.Add(new Sild { p = q, road = (rd[i + 1] - rd[i]).normalized, river = (rv[j + 1] - rv[j]).normalized });
                            }
                return sillad;
            }
        }
        /// jõesängi sügavus (HRaw lahutab): 1,6 m keskel, kalda poole sujuvalt; silla all ja linnas, järves, laguunis mitte
        static float RiverCarve(float x, float z)
        {
            float d = RiverDist(x, z); if (d > 22f) return 0;
            float k = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.6f, 6.5f, d)), vk = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3f, 22f, d)); // säng + lai org
            var p = new Vector2(x, z); if ((p - LAKE).magnitude < 22) return 0;
            foreach (var s in Sillad) { float bd = (s.p - p).magnitude; if (bd < 7.5f) k *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4.6f, 7.5f, bd)); }
            float town = 1 - Mathf.Clamp01(G(x, z, 60, 0, -205) * 1.8f * 2.5f - .4f);
            return (1.6f * k + 2.6f * vk) * town;
        }

        // ---------- ehitus: sillad, raudtee, jaamad (tükkides), vesi (eraldi) ----------
        void Network()
        {
            foreach (var s in Sillad) Bridge(s);
            var rail = new List<Vector2>(); Smooth(RAIL, rail); Rails(rail);
            for (int i = 0; i < JAAMAD.Length; i++) Jaam(i);
            // ringtee ja harude laternad iga ~40 m (öösel tee nähtav)
            foreach (var rd in ROADS) { float acc = 20; for (int i = 0; i + 1 < rd.Length; i++) { var a = rd[i]; var b = rd[i + 1]; float L = (b - a).magnitude; var n = new Vector2(-(b - a).y, (b - a).x) / Mathf.Max(.01f, L); for (float t = 0; t < L; t += 2) { acc += 2; if (acc < 40) continue; acc = 0; var q = a + (b - a) * (t / L) + n * 3.7f; if (H(q.x, q.y) > 1.2f && RiverDist(q.x, q.y) > 7 && G(q.x, q.y, 60, 0, -205) < .3f) Lantern(q); } } }
        }
        void Bridge(Sild s)
        {
            var nk = Near(s.p.x, s.p.y); var fk = Far(s.p.x, s.p.y); if (nk == null) return; float y = H(s.p.x, s.p.y);
            var rd = new Vector3(s.road.x, 0, s.road.y); var sd = Vector3.Cross(Vector3.up, rd).normalized; var c = new Vector3(s.p.x, y, s.p.y); const float L = 6.2f, W = 2.6f;
            // laudtekk kerge kaarega, kivist rinnatised, otstes postid laternatega
            for (int i = 0; i < 12; i++)
            {
                float t0 = -L + 2 * L * i / 12f, t1 = -L + 2 * L * (i + 1) / 12f; System.Func<float, float> A = t => .35f * (1 - (t / L) * (t / L));
                var a0 = c + rd * t0 + Vector3.up * (A(t0) + .12f); var a1 = c + rd * t1 + Vector3.up * (A(t1) + .12f); a0.y = Mathf.Max(a0.y, H(a0.x, a0.z) + .1f); a1.y = Mathf.Max(a1.y, H(a1.x, a1.z) + .1f);
                QuadOut(nk, a0 - sd * W, a0 + sd * W, a1 + sd * W, a1 - sd * W, Vector3.up, KC.Puit, -1);
                for (int k = -1; k <= 1; k += 2) { var b0 = a0 + sd * k * W; var b1 = a1 + sd * k * W; QuadOut(nk, b0 + Vector3.down * .6f, b1 + Vector3.down * .6f, b1 + Vector3.up * .75f, b0 + Vector3.up * .75f, sd * k, KC.Kivisein, -1); QuadOut(nk, b0 + Vector3.up * .75f - sd * k * .3f, b1 + Vector3.up * .75f - sd * k * .3f, b1 + Vector3.up * .75f, b0 + Vector3.up * .75f, Vector3.up, KC.Kivisein, -1); QuadOut(nk, b0 + Vector3.down * .6f - sd * k * .3f, b1 + Vector3.down * .6f - sd * k * .3f, b1 + Vector3.up * .75f - sd * k * .3f, b0 + Vector3.up * .75f - sd * k * .3f, -sd * k, KC.Kivisein, -1); }
            }
            for (int e = -1; e <= 1; e += 2) for (int k = -1; k <= 1; k += 2) { var p = c + rd * e * L + sd * k * (W - .15f); p.y = H(p.x, p.z); Limb(nk, p, p + Vector3.up * 1.6f, .2f, .18f, KC.Kivisein, 6); if (k == 1) { nk.Glass(p + new Vector3(-.15f, 1.6f, -.15f), p + new Vector3(.15f, 2f, .15f)); Cone(nk, p + Vector3.up * 2f, .25f, .25f, 4, KC.Metall, Mathf.PI / 4); } }
            // kaar mõlemal jõe poolel (tume ava kalda sees)
            var rv = new Vector3(s.river.x, 0, s.river.y); var rs = Vector3.Cross(Vector3.up, rv).normalized;
            for (int e = -1; e <= 1; e += 2)
            {
                var f = c + rv * e * 4.4f; float fy = H(f.x, f.z); var face = new Vector3(f.x, fy, f.z) + rv * e * .05f; var bm = nk.M; nk.M = Matrix4x4.TRS(face, Quaternion.LookRotation(rv * e), Vector3.one);
                QuadOut(nk, new Vector3(-3f, -.2f, 0), new Vector3(3f, -.2f, 0), new Vector3(3f, y - fy + .9f, 0), new Vector3(-3f, y - fy + .9f, 0), Vector3.forward, KC.Kivisein, 2f);
                for (int i = 0; i < 10; i++) { float a0 = Mathf.PI * i / 10, a1 = Mathf.PI * (i + 1) / 10; TriOut(nk, new Vector3(0, 0, .03f), new Vector3(Mathf.Cos(a0) * 1.7f, Mathf.Sin(a0) * 1.4f, .03f), new Vector3(Mathf.Cos(a1) * 1.7f, Mathf.Sin(a1) * 1.4f, .03f), Vector3.forward, KC.Must); }
                nk.M = bm;
            }
            fk.Box(c - rd * L - sd * W + Vector3.down * .3f, c + rd * L + sd * W + Vector3.up * .5f, KC.Puit, KC.Kivisein, false);
        }
        void Jaam(int i)
        {
            var p = JAAMAD[i]; int bi = 0; float bd = 1e9f; for (int k = 0; k + 1 < RAIL.Length; k++) { float d2 = SegD2(p, RAIL[k], RAIL[k + 1]); if (d2 < bd) { bd = d2; bi = k; } }
            var dir = (RAIL[bi + 1] - RAIL[bi]).normalized; var side = new Vector2(dir.y, -dir.x); var c2 = p + side * 2.9f; var nk = Near(c2.x, c2.y); var fk = Far(c2.x, c2.y); float y = H(c2.x, c2.y);
            var rot = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)); nk.M = Matrix4x4.TRS(new Vector3(c2.x, y, c2.y), rot, Vector3.one);
            nk.Box(new Vector3(-1.4f, -.5f, -6), new Vector3(1.4f, .55f, 6), KC.Plats, KC.Kivisein, false);
            for (int q = 0; q < 4; q++) nk.Box(new Vector3(-.12f + (q % 2 == 0 ? -.9f : .9f), .55f, -4 + (q / 2) * 8 - .12f), new Vector3(.12f + (q % 2 == 0 ? -.9f : .9f), 3.1f, -4 + (q / 2) * 8 + .12f), KC.PuitTume, KC.PuitTume, false);
            Gable(nk, 0, 0, 2.6f, 9.6f, 3.1f, 1f, .35f, KC.KatusTurk, KC.Puit, false);
            nk.Box(new Vector3(-.7f, .55f, -1f), new Vector3(-.4f, 1f, 1f), KC.Puit, KC.PuitTume, false); // pink
            nk.Box(new Vector3(.9f, 2f, -1.2f), new Vector3(1.0f, 2.6f, 1.2f), KC.Puit, KC.PuitTume, false); // nimesilt (kiri: TextMesh LoheViil)
            nk.M = Matrix4x4.identity; block.Add(new Rect(c2.x - 1.8f, c2.y - 1.8f, 3.6f, 3.6f));
            fk.Box(new Vector3(c2.x - 1.5f, y - .5f, c2.y - 1.5f), new Vector3(c2.x + 1.5f, y + 3.5f, c2.y + 1.5f), KC.KatusTurk, KC.Puit, false);
        }
        /// kaljurahnud küngastel (O-268: rohkem kaljusid) – kus künka müra kõrge, 2–4 kivi kobaras
        void Rocks()
        {
            for (int gx = -28; gx < 28; gx++) for (int gz = -28; gz < 28; gz++)
                {
                    float x = gx * 10 + U.Hash(gx, gz, 71) * 6, z = gz * 10 + U.Hash(gx, gz, 72) * 6; float hill = Mathf.PerlinNoise(x * .018f + 50f, z * .018f + 20f);
                    if (hill < .66f || U.Hash(gx, gz, 73) > .55f || H(x, z) < 2 || !Free(x, z, 2.5f) || RiverDist(x, z) < 8 || NearJaam(x, z, 12)) continue;
                    var nk = Near(x, z); var fk = Far(x, z); if (nk == null) continue; int n = 2 + Mathf.FloorToInt(U.Hash(gx, gz, 74) * 3);
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * 2.3f + gx, r = i == 0 ? 0 : 1.6f + i * .4f, s = (i == 0 ? 1.8f : 1.1f) * (.8f + U.Hash(gx + i, gz, 75) * .5f); var p = new Vector3(x + Mathf.Cos(a) * r, 0, z + Mathf.Sin(a) * r); p.y = H(p.x, p.z) - s * .25f;
                        if (KitOut != null) KitOut.Add(new KeyValuePair<string, Matrix4x4>(i % 2 == 0 ? "rock_moss_set_01" : "rock_moss_set_02", Matrix4x4.TRS(p + Vector3.up * s * .3f, Quaternion.Euler(0, U.Hash(gx + i, gz, 76) * 360, 0), new Vector3(s * .95f, s * .9f, s * .95f)))); // O-269 päris kaljud (Kodu2 glb)
                        else { nk.Ball(p, new Vector3(s * 1.2f, s, s), 7, i % 2 == 0 ? KC.Kalju : KC.Kalju2); if (i == 0) nk.Ball(p + Vector3.up * s * .8f, new Vector3(s * .9f, s * .25f, s * .9f), 6, KC.Poosas); }
                        if (i == 0) fk.Ball(p, new Vector3(s * 1.2f, s, s), 4, KC.Kalju);
                    }
                    blockTop[block.Count] = H(x, z) + 2.6f; block.Add(new Rect(x - 2, z - 2, 4, 4)); // 28.11 kaamera: kivikobar 2,6 m (telefonipilt: kividel ülaltvaade)
                }
            if (KitOut == null || Env.Hide("nolvakivid")) return;
            int nk2 = 0; // 27.11 O-276: järsud nõlvad ja rannad 3D-kividega (venitatud kaljutekstuuri asemel, Oceanhorni-laadne)
            for (int gx = -40; gx < 40; gx++) for (int gz = -40; gz < 40; gz++)
                {
                    float x = gx * 7 + (U.Hash(gx, gz, 171) - .5f) * 5, z = gz * 7 + (U.Hash(gx, gz, 172) - .5f) * 5; float h = H(x, z); if (h < .6f || h > 40) continue;
                    float sl = Slope(x, z); bool rand = h < 1.6f && U.Hash(gx, gz, 173) < .12f; if (!(sl > 1.15f && U.Hash(gx, gz, 174) < .3f) && !rand) continue; /* pildil: mäel kartulipõld → ainult päris järsakud */
                    if (!Free(x, z, 2.5f) || VNearPath(new Vector2(x, z), 6f) || RoadDist(x, z) < 6f || RiverDist(x, z) < 10 || G(x, z, 48, 0, -205) > .35f) continue; /* pildil: rahnud hõljusid silla kohal */
                    float s = rand ? .7f + U.Hash(gx, gz, 175) * .6f : 1.4f + U.Hash(gx, gz, 175) * 1.4f; float hm = Mathf.Min(Mathf.Min(H(x + s, z), H(x - s, z)), Mathf.Min(H(x, z + s), H(x, z - s))); var p = new Vector3(x, Mathf.Min(h, hm) - s * .2f, z); // nõlval madalaima naabri järgi (ei hõlju)
                    KitOut.Add(new KeyValuePair<string, Matrix4x4>(U.Hash(gx, gz, 176) < .5f ? "rock_moss_set_01" : "rock_moss_set_02", Matrix4x4.TRS(p, Quaternion.Euler(0, U.Hash(gx, gz, 177) * 360, 0), new Vector3(s * 1.2f, s * (.5f + U.Hash(gx, gz, 178) * .3f), s)))); nk2++;
                }
            Debug.Log("[K] nõlvakive " + nk2);
        }
        /// jõgede vesi (eraldi võrk nagu Peegeljärv): lint mööda jõge, silla all ja järves vahele
        void RiverWater(Transform root)
        {
            var mb = new MeshB(); int quads = 0;
            foreach (var rv in RIVERS)
            {
                var pts = new List<Vector2>(); for (int i = 0; i + 1 < rv.Length; i++) { float L = (rv[i + 1] - rv[i]).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(L / 2f)); for (int k = 0; k < n; k++) pts.Add(Vector2.Lerp(rv[i], rv[i + 1], k / (float)n)); }
                pts.Add(rv[rv.Length - 1]);
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    var a = pts[i]; var b = pts[i + 1]; if (!WaterOk(a) || !WaterOk(b)) continue;
                    // 26.11: risti suund punkti kohta (naabrite keskmine) → lint katkematu, käänakus ei teki saehammast
                    var ta = (pts[i + 1] - pts[Mathf.Max(0, i - 1)]).normalized; var tb = (pts[Mathf.Min(pts.Count - 1, i + 2)] - pts[i]).normalized;
                    float wa = 3.2f * (1 + .18f * (Mathf.PerlinNoise(a.x * .07f, a.y * .07f) - .5f)), wb = 3.2f * (1 + .18f * (Mathf.PerlinNoise(b.x * .07f, b.y * .07f) - .5f));
                    var na = new Vector2(-ta.y, ta.x) * wa; var nb = new Vector2(-tb.y, tb.x) * wb;
                    float ya = H(a.x, a.y) + .7f, yb = H(b.x, b.y) + .7f; if (H(a.x, a.y) < .5f) ya = Mathf.Max(ya, .2f); if (H(b.x, b.y) < .5f) yb = Mathf.Max(yb, .2f);
                    mb.Quad(new Vector3(a.x - na.x, ya, a.y - na.y), new Vector3(b.x - nb.x, yb, b.y - nb.y), new Vector3(b.x + nb.x, yb, b.y + nb.y), new Vector3(a.x + na.x, ya, a.y + na.y), Vector3.up, new Rect(0, i * .3f, .6f, .3f)); quads++;
                }
            }
            if (quads == 0) return; var g = mb.Go("jogede_vesi", root, Vesi(new Color(.28f, .68f, .82f))); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        bool WaterOk(Vector2 p)
        {
            if ((p - LAKE).magnitude < 21) return false; foreach (var s in Sillad) if ((s.p - p).magnitude < 5.2f) return false;
            if (G(p.x, p.y, 60, 0, -205) * 1.8f > .45f) return false; return RiverDist(p.x, p.y) < 1f && (RiverCarve(p.x, p.y) > 2.6f || H(p.x, p.y) < 1.2f);
        }

        // ---------- teelint (25.11, Ott: „looduses sirgeid jooni pole“) ----------
        // Tee oli maastikuruutude värv (lähedal 2 m, kaugel 8 m ruut) → servad trepiti ja ülalt paistis ruuduline.
        // Nüüd sujuv lint maastikuvõrgu enda pinna kohal; laius kõigub veidi. Sadamalinnas jääb ruuduvärv (tänavad teljesihis).
        // -kpeida teelint = vana
        static int teelintS;
        static bool TeelintOn { get { if (teelintS == 0) teelintS = Env.Hide("teelint") ? 2 : 1; return teelintS == 1; } }
        static bool InTown(float x, float z) { return G(x, z, 48, 0, -205) > .35f; }
        static int linnS; static bool LinnLint { get { if (linnS == 0) linnS = Env.Hide("linnalint") ? 2 : 1; return linnS == 1 && TeelintOn; } } // 27.11: Sadamalinna munakivi hajuva servaga (oli trepikujuline)
        /// 27.11 sügavuskaart stiliseeritud vee jaoks (meri ja järv): R = (10 − kõrgus) / 20
        public static Texture2D SygavusKaart(int n)
        {
            var px = new Color32[n * n]; float st = 2 * HALF / n;
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float h = H(-HALF + (i + .5f) * st, -HALF + (j + .5f) * st); px[j * n + i] = new Color32((byte)Mathf.Clamp(Mathf.RoundToInt((10 - h) * 12.75f), 0, 255), 0, 0, 255); /* R = (10 − h) / 20 → sügavus = R·20 − 10 + veetase */ }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "sygavus" }; t.SetPixels32(px); t.Apply(false, true); return t;
        }
        /// lindi tipu kõrgus: maastik punktis ja poole sammu kaugusel (27.11: linna astangutel torkas muru lindist läbi)
        static float LintH(Vector2 q, Vector2 t, Vector2 sd, float hs, float st)
        {
            float h = Mathf.Max(H(q.x, q.y), MeshH(q.x, q.y, st)); Vector2 a = t * hs, b = sd * hs;
            h = Mathf.Max(h, Mathf.Max(MeshH(q.x + a.x, q.y + a.y, st), MeshH(q.x - a.x, q.y - a.y, st))); return Mathf.Max(h, Mathf.Max(MeshH(q.x + b.x, q.y + b.y, st), MeshH(q.x - b.x, q.y - b.y, st)));
        }
        /// maastikuvõrgu (Terrain: QuadN a,b,c,d, kolmnurgad abc + acd) tegelik kõrgus punktis
        static float MeshH(float x, float z, float st)
        {
            float xa = -HALF + Mathf.Floor((x + HALF) / st) * st, za = -HALF + Mathf.Floor((z + HALF) / st) * st;
            float u = (x - xa) / st, w = (z - za) / st; float h00 = H(xa, za), h01 = H(xa, za + st), h11 = H(xa + st, za + st), h10 = H(xa + st, za);
            return w >= u ? h00 + (h01 - h00) * w + (h11 - h01) * u : h00 + (h10 - h00) * u + (h11 - h10) * w;
        }
        static List<Vector2> Resample(IList<Vector2> c, float step)
        {
            var o = new List<Vector2> { c[0] }; float carry = 0;
            for (int i = 0; i + 1 < c.Count; i++)
            {
                var a = c[i]; var b = c[i + 1]; float L = (b - a).magnitude; float d = step - carry;
                while (d <= L) { o.Add(Vector2.Lerp(a, b, d / L)); d += step; }
                carry = L - (d - step);
            }
            if ((o[o.Count - 1] - c[c.Count - 1]).magnitude > step * .3f) o.Add(c[c.Count - 1]); return o;
        }
        void Teelint()
        {
            if (!TeelintOn) return;
            var rail = new List<Vector2>(); Smooth(RAIL, rail);
            var lines = new List<IList<Vector2>>(); foreach (var r in ROADS) lines.Add(r); lines.Add(rail);
            for (int r = 0; r < lines.Count; r++)
            {
                bool isRail = r == lines.Count - 1; float hw = isRail ? 1.7f : 2.25f;
                Lint(Resample(lines[r], 1.1f), hw * 1.45f, 6, .1f + r * .006f, 2f, true, r, LinnLint); // 6 veergu: 2 välimist hajuvad (alfa 0 → 1)
                Lint(Resample(lines[r], 4.4f), hw * 1.3f + .5f, 4, .3f + r * .02f, 8f, false, r, LinnLint);
            }
            if (LinnLint) FadeRect(new Rect(-17, -252, 34, 26), 2.6f, .09f); // sadama munakiviplats (Col: KC.Tanav ristkülik)
        }
        /// 27.11 (Ott: „kuidas veel paremaks“): vahujoon ranna ääres – kiir saare servast sissepoole kuni maani (H > 0), seal lint: maa poolt 0 → veepiiril 1 → merel 0
        void Vahujoon(Transform root)
        {
            if (Env.Hide("vahujoon") || !Env.Hide("uusvesi")) return; /* uus meri joonistab vahu ise */ const int NR = 1080; var cp = new Vector2[NR]; var cn = new Vector2[NR]; var ok = new bool[NR];
            for (int i = 0; i < NR; i++)
            {
                float a = i * Mathf.PI * 2 / NR; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); float r = HALF - 4; while (r > 10 && H(d.x * r, d.y * r) < 0) r -= .5f; if (r <= 10) continue;
                float lo = r, hi = r + .5f; for (int k = 0; k < 6; k++) { float m = (lo + hi) * .5f; if (H(d.x * m, d.y * m) < 0) hi = m; else lo = m; } var c = d * ((lo + hi) * .5f);
                var g = new Vector2(H(c.x + .5f, c.y) - H(c.x - .5f, c.y), H(c.x, c.y + .5f) - H(c.x, c.y - .5f)); if (g.sqrMagnitude < 1e-6f) g = -d; var nn = -g.normalized; if (Vector2.Dot(nn, d) < -.2f) nn = d;
                cp[i] = c; cn[i] = nn; ok[i] = true;
            }
            var kb = new KB { Solid = false, Fade = true }; // oma võrk ja järjekord vee järel (lähitüki hajuv materjal on 2950 < vesi 3000 → vahtu kattis vesi)
            for (int i = 0; i < NR; i++)
            {
                int j = (i + 1) % NR; if (!ok[i] || !ok[j] || (cp[i] - cp[j]).sqrMagnitude > 16) continue;
                float w0 = 1.6f + .8f * Mathf.PerlinNoise(cp[i].x * .13f, cp[i].y * .13f), w1 = 1.6f + .8f * Mathf.PerlinNoise(cp[j].x * .13f, cp[j].y * .13f);
                System.Func<Vector2, float, Vector3> P = (q, y) => new Vector3(q.x, y, q.y);
                Vector3 a0 = P(cp[i] - cn[i] * .9f, Mathf.Max(0, H(cp[i].x - cn[i].x * .9f, cp[i].y - cn[i].y * .9f)) + .06f), a1 = P(cp[j] - cn[j] * .9f, Mathf.Max(0, H(cp[j].x - cn[j].x * .9f, cp[j].y - cn[j].y * .9f)) + .06f);
                Vector3 b0 = P(cp[i], .07f), b1 = P(cp[j], .07f), c0 = P(cp[i] + cn[i] * w0, .05f), c1 = P(cp[j] + cn[j] * w1, .05f);
                kb.QuadNU(a0, a1, b1, b0, Vector3.up, Vector3.up, Vector3.up, Vector3.up, KC.Vaht, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); kb.FadeA(0, 0, .85f, .85f); kb.Lay(KAtlas.MaaKiht(KC.Vaht), -1);
                kb.QuadNU(b0, b1, c1, c0, Vector3.up, Vector3.up, Vector3.up, Vector3.up, KC.Vaht, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); kb.FadeA(.85f, .85f, 0, 0); kb.Lay(KAtlas.MaaKiht(KC.Vaht), -1);
            }
            if (kb.VertCount == 0) return; var go = kb.Go("vahujoon", root); var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = new Material(KAtlas.MatFade) { renderQueue = 3060 }; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        /// ristküliku ümber hajuv äär (sees alfa 1 → väljas 0), nurgad ümarad; ääre laius kõigub
        void FadeRect(Rect r, float bw, float off)
        {
            var pts = new List<Vector2>(); var dirs = new List<Vector2>();
            System.Action<Vector2, Vector2, Vector2> Edge = (a, b, n) => { int m = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1.1f)); for (int i = 0; i < m; i++) { pts.Add(Vector2.Lerp(a, b, i / (float)m)); dirs.Add(n); } };
            System.Action<Vector2, float> Corner = (c, a0) => { for (int i = 0; i <= 4; i++) { float a = (a0 + i * 22.5f) * Mathf.Deg2Rad; pts.Add(c); dirs.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a))); } };
            Vector2 c00 = new Vector2(r.xMin, r.yMin), c10 = new Vector2(r.xMax, r.yMin), c11 = new Vector2(r.xMax, r.yMax), c01 = new Vector2(r.xMin, r.yMax);
            Corner(c10, -90); Edge(c10, c11, Vector2.right); Corner(c11, 0); Edge(c11, c01, Vector2.up); Corner(c01, 90); Edge(c01, c00, Vector2.left); Corner(c00, 180); Edge(c00, c10, Vector2.down);
            int n = pts.Count; var ip = new Vector3[n]; var op = new Vector3[n];
            for (int i = 0; i < n; i++) { var q = pts[i]; var tg = new Vector2(dirs[i].y, -dirs[i].x); ip[i] = new Vector3(q.x, LintH(q, tg, dirs[i], .55f, 2f) + off, q.y); float w = bw * (.65f + .7f * Mathf.PerlinNoise(q.x * .21f + 3, q.y * .21f)); var o = q + dirs[i] * w; op[i] = new Vector3(o.x, LintH(o, tg, dirs[i], .55f, 2f) + off, o.y); }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; var m = (pts[i] + pts[j]) * .5f; var kb = NearF(m.x, m.y); if (kb == null || H(m.x, m.y) < .9f) continue;
                kb.QuadNU(ip[i], ip[j], op[j], op[i], Vector3.up, Vector3.up, Vector3.up, Vector3.up, KC.Tanav, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); kb.FadeA(1, 1, 0, 0); kb.Lay(KAtlas.MaaKiht(KC.Tanav), -1);
            }
        }
        /// lint mööda punkte P: nx lõiku risti, kõrgus = max(H, maastikuvõrk) + off; uv peegeldub (0→1→0), et tekstuur jookseks katkematult
        void Lint(List<Vector2> P, float hw, int nx, float off, float st, bool near, int seed, bool town = false)
        {
            int n = P.Count; if (n < 2) return; var pos = new Vector3[n, nx + 1]; var nrm = new Vector3[n, nx + 1]; var ok = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var t = (P[Mathf.Min(n - 1, i + 1)] - P[Mathf.Max(0, i - 1)]).normalized; var sd = new Vector2(-t.y, t.x);
                float w = hw * (1 + .16f * (Mathf.PerlinNoise(P[i].x * .09f + seed, P[i].y * .09f) - .5f));
                ok[i] = (town || !InTown(P[i].x, P[i].y)) && H(P[i].x, P[i].y) > .9f && (P[i] - LAKE).magnitude > 24;
                for (int a = 0; a <= nx; a++) { var q = P[i] + sd * w * (a * 2f / nx - 1); pos[i, a] = new Vector3(q.x, LintH(q, t, sd, near ? .55f : 2.2f, st) + off, q.y); nrm[i, a] = Nrm(q.x, q.y); }
            }
            for (int i = 0; i + 1 < n; i++)
            {
                if (!ok[i] || !ok[i + 1]) continue; var m = (P[i] + P[i + 1]) * .5f; var kb = near ? NearF(m.x, m.y) : FarF(m.x, m.y); if (kb == null) continue;
                var k = town && InTown(m.x, m.y) ? KC.Tanav : KC.Rada; float v0 = i % 2 == 0 ? 0 : .5f, v1 = v0 == 0 ? .5f : 1f; if (!near) { v0 = i % 2 == 0 ? 0 : 1; v1 = 1 - v0; }
                int c0 = kb.VertCount;
                for (int a = 0; a < nx; a++)
                {
                    float u0 = UL(a, nx), u1 = UL(a + 1, nx);
                    kb.QuadNU(pos[i, a], pos[i, a + 1], pos[i + 1, a + 1], pos[i + 1, a], nrm[i, a], nrm[i, a + 1], nrm[i + 1, a + 1], nrm[i + 1, a], k,
                        new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
                    float fA = FA(a, nx), fB = FA(a + 1, nx); kb.FadeA(fA, fB, fB, fA); kb.Lay(KAtlas.MaaKiht(k), -1);
                }
                if (kb.Shade != null) kb.ShadeRange(c0, kb.VertCount);
            }
        }
        /// risti uv: 0 → 1 → 0 (≈ 2,2 m kohta üks tekstuurikord, peegeldatud)
        /// serva alfa: välimine veerg 0, järgmine 1 (nx ≥ 4), keskel 1
        static float FA(int a, int nx) { int e = Mathf.Min(a, nx - a); return e == 0 ? 0 : 1; }
        static float UL(int a, int nx) { float f = a * 2f / nx; return nx >= 4 ? (f <= 1 ? f : 2 - f) : (a % 2 == 0 ? 0 : 1); }
    }
}
