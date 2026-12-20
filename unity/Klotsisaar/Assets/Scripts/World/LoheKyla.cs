// O-265 Klotsu küla Otti Gemini piltide järgi (tools/saar/lohesaar/klotsu_kyla_gemini/1..5): orgu kasvanud hubane küla, mille laps ise ehitab ja nimetab.
// Külaplats kaevu ja suure puuga (pink ümber tüve), ~10 eri kujuga maja (ümarmaja koonuskatusega, viltune kõrge maja, murukatusega hütt, sale torn,
// ümaraknaga maja türkiissinise mansardkatusega, puumaja, seenemaja, töökoda kraana ja värviliste klotsidega), kuldse äärisega tühjad krundid,
// juurviljaaed, tiik astumiskividega, kiik, puuviljalett, teadetetahvel, lipuvanikud, laternad, aiad, roosad õitsvad puud; sissepääsus nimeta silt.
// Hooned kohalikes koordinaatides (KB.M = asukoht + pööre, Building() LoheLinn.cs), esikülg = −z (külaplatsi poole).
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Lohesaar
    {
        public static readonly Vector2 KYLA_PLATS = new Vector2(2, -38), KYLA_TIIK = new Vector2(-8, -66), KYLA_SILT = new Vector2(0, -77), KYLA_AED = new Vector2(-15, -57);
        public static readonly Vector2[] KYLA_KRUNT = { new Vector2(15, -66), new Vector2(23, -61) };
        public int VillageHouses, VillagePlots;
        readonly List<Vector2> vDoors = new List<Vector2>(); readonly List<Vector4> vPaths = new List<Vector4>(); readonly List<Vector3> vClear = new List<Vector3>();

        void Village()
        {
            var g = KYLA_PLATS; int s = 700;
            vClear.Add(new Vector3(g.x, g.y, 9f)); vClear.Add(new Vector3(KYLA_TIIK.x, KYLA_TIIK.y, 4f)); vClear.Add(new Vector3(KYLA_AED.x, KYLA_AED.y, 5f));
            foreach (var p in KYLA_KRUNT) vClear.Add(new Vector3(p.x, p.y, 4.2f));
            // majad platsi ümber, esikülg platsi poole (Otti pilt 1: ring ümber külaplatsi, tee läbi küla)
            VHouse(20, new Vector2(-14, -44), g, 6.2f, 7f, s++);      // ümarmaja koonuskatusega
            VHouse(1, new Vector2(-14, -29), g, 3.9f, 4.4f, s += 5);   // viltune kõrge maja
            VHouse(4, new Vector2(-4, -21), g, 4.6f, 3.9f, s++);       // murukatusega hütt
            VHouse(23, new Vector2(13, -22), g, 6.6f, 4f, s++);        // sale torn + murukatusega tiib
            VHouse(24, new Vector2(18, -31), g, 5.4f, 4.8f, s++);      // ümaraknaga maja
            VHouse(25, new Vector2(19, -43), g, 4.6f, 5.2f, s++);      // puumaja
            VHouse(26, new Vector2(15, -54), g, 6.8f, 6.8f, s++);      // seenemaja
            VHouse(27, new Vector2(6, -57), g, 7.6f, 5.4f, s++);       // töökoda kraana ja klotsidega
            VHouse(4, new Vector2(-20, -37), g, 4.2f, 3.6f, s += 3);   // teine hütt
            VHouse(12, new Vector2(-21, -21), g, 5f, 4.4f, s += 2);    // väike krohvitud maja
            Green();
            // rajad: tee → plats, uksed → plats, plats → krundid
            foreach (var d in vDoors) VPath(d, PlatsEdge(d), .9f);
            foreach (var p in KYLA_KRUNT) VPath(PlatsEdge(p), p + (g - p).normalized * 3.2f, .9f);
            Plots(); Garden(); PondStones(); Swing(new Vector2(-7, -51)); Gate(); EntryFences();
            // laternad raja ääres ja platsi ümber
            for (int i = 0; i < 7; i++) { float a = i * Mathf.PI * 2 / 7 + .3f; Lantern(g + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 8.9f); }
            for (int i = 0; i < 3; i++) { Lantern(new Vector2(-4.4f, -74 + i * 5)); Lantern(new Vector2(4.4f, -72 + i * 5)); }
            // lipuvanikud platsi kohal (pilt 3) ja majade vahel
            var bp = new List<Vector2>(); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI * 2 / 6 + .55f; bp.Add(g + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 9.2f); }
            for (int i = 0; i < bp.Count; i++) VBunting(bp[i], bp[(i + 1) % bp.Count], i);
            // roosad õitsvad puud ja põõsad küla ümber
            for (int k = 0, n = 0; k < 500 && n < 24; k++)
            {
                float a = U.Hash(k, 1, 971) * Mathf.PI * 2, r = 25 + U.Hash(k, 2, 971) * 20; var p = new Vector2(0, -40) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!Free(p.x, p.y, 2.4f) || VClear(p, 3f) || VNearPath(p, 2.5f) || NearTree(p, 5f)) continue;
                Tree(p.x, p.y, .95f + U.Hash(k, 3, 971) * .45f, n % 4 == 3 ? KC.Leht : KC.LehtRoosa); n++;
            }
            for (int k = 0; k < 420; k++)
            {
                float a = U.Hash(k, 4, 971) * Mathf.PI * 2, r = 8.6f + U.Hash(k, 5, 971) * 24; var p = g + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!Free(p.x, p.y, .9f) || VClear(p, .8f) || VNearPath(p, 1.4f)) continue; var nk = Near(p.x, p.y); if (nk == null) continue;
                float y = H(p.x, p.y); int t = k % 5;
                if (t < 2) { if (KitOut != null) KitOut.Add(new KeyValuePair<string, Matrix4x4>("Bush_Common_Flowers", Matrix4x4.TRS(new Vector3(p.x, y, p.y), Quaternion.Euler(0, p.x * 37, 0), Vector3.one * .8f))); else nk.Ball(new Vector3(p.x, y + .3f, p.y), new Vector3(.75f, .6f, .75f), 6, t == 0 ? KC.Poosas : KC.PoosasRoosa); }
                else for (int f = 0; f < 3; f++) nk.Ball(new Vector3(p.x + (f - 1) * .45f, y + .2f, p.y + (f % 2) * .35f), new Vector3(.28f, .22f, .28f), 5, f == 1 ? KC.LillKollane : KC.Lill);
            }
        }

        // ---------- maapind (v3): tõstetud külaplats kiviseinaga, põhjapoolne terrass, künkad ümber; kirju muru ----------
        static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        /// küla kõrgus (HRaw segab selle küla alal maastikuga): plats +0,9 m, terrass põhjas +1,5 m, künkad 29–50 m keskelt (lõunas sissepääsu ees madal)
        public static float KylaH(float x, float z)
        {
            var p = new Vector2(x, z); float dp = (p - KYLA_PLATS).magnitude;
            float plats = .9f * (1 - SS(8.3f, 9.9f, dp)), north = 1.5f * SS(-31f, -26.5f, z);
            float dc = (p - new Vector2(0, -40)).magnitude, n = Mathf.PerlinNoise(x * .045f + 5.3f, z * .045f + 1.7f);
            float hills = (3.5f + 4f * n) * SS(29f, 50f, dc) * SS(-80f, -58f, z);
            return 5f + Mathf.Max(plats, north) + hills;
        }
        /// muru 3 tooni (suured laigud) + lilletäpid
        public static KC KylaMuru(float x, float z)
        {
            if (U.Hash(Mathf.FloorToInt(x), Mathf.FloorToInt(z), 5) < .13f) return KC.MuruLill;
            float n = Mathf.PerlinNoise(x * .07f + 11.1f, z * .07f + 3.3f) + .3f * (Mathf.PerlinNoise(x * .23f + 2f, z * .23f + 9f) - .5f);
            return Env.Hide("lohevarv") ? (n < .4f ? KC.MuruTume : n > .62f ? KC.MuruSoe : KC.Muru) : KC.Muru; // O-266: toonid tipuvärvist
        }
        /// platsi kivisein (tõstetud serv) kaarel a0..a1
        void PlazaWall(KB nk, float a0, float a1)
        {
            var g = KYLA_PLATS; const int N = 3;
            for (int i = 0; i < N; i++)
            {
                float b0 = Mathf.Lerp(a0, a1, i / (float)N), b1 = Mathf.Lerp(a0, a1, (i + 1) / (float)N);
                var d0 = new Vector2(Mathf.Cos(b0), Mathf.Sin(b0)); var d1 = new Vector2(Mathf.Cos(b1), Mathf.Sin(b1));
                System.Func<Vector2, float, Vector3> P = (d, r) => new Vector3(g.x + d.x * r, 0, g.y + d.y * r);
                float t0 = H(g.x + d0.x * 8f, g.y + d0.y * 8f) + .32f, t1 = H(g.x + d1.x * 8f, g.y + d1.y * 8f) + .32f, l0 = H(g.x + d0.x * 9.9f, g.y + d0.y * 9.9f) - .2f, l1 = H(g.x + d1.x * 9.9f, g.y + d1.y * 9.9f) - .2f;
                Vector3 o0 = P(d0, 8.55f), o1 = P(d1, 8.55f), i0 = P(d0, 8.15f), i1 = P(d1, 8.15f); var od = new Vector3(d0.x + d1.x, 0, d0.y + d1.y);
                QuadOut(nk, new Vector3(o0.x, l0, o0.z), new Vector3(o1.x, l1, o1.z), new Vector3(o1.x, t1, o1.z), new Vector3(o0.x, t0, o0.z), od, KC.Kivisein, 2f);
                QuadOut(nk, new Vector3(i0.x, t0, i0.z), new Vector3(i1.x, t1, i1.z), new Vector3(o1.x, t1, o1.z), new Vector3(o0.x, t0, o0.z), Vector3.up, KC.Kivisein, -1);
                QuadOut(nk, new Vector3(i0.x, t0 - .45f, i0.z), new Vector3(i1.x, t1 - .45f, i1.z), new Vector3(i1.x, t1, i1.z), new Vector3(i0.x, t0, i0.z), -od, KC.Kivisein, -1);
                var m = g + (d0 + d1) * .5f * 8.35f; block.Add(new Rect(m.x - .3f, m.y - .3f, .6f, .6f));
            }
        }

        // ---------- paigutus ----------
        Vector2 PlatsEdge(Vector2 from) { var g = KYLA_PLATS; var d = from - g; return g + (d.sqrMagnitude > .01f ? d.normalized : Vector2.down) * 7.3f; }
        bool VClear(Vector2 p, float r) { foreach (var c in vClear) if ((p - new Vector2(c.x, c.y)).magnitude < c.z + r) return true; return false; }
        bool VNearPath(Vector2 p, float r)
        {
            foreach (var s in vPaths)
            {
                var a = new Vector2(s.x, s.y); var ab = new Vector2(s.z, s.w) - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.01f, ab.sqrMagnitude));
                if ((a + ab * t - p).magnitude < r) return true;
            }
            return false;
        }
        bool NearTree(Vector2 p, float r) { foreach (var t in trunks) if ((new Vector2(t.x, t.z) - p).magnitude < r) return true; return false; }
        /// hoone p lähedale (spiraal), esikülg look poole; jätab ukse koha raja jaoks meelde
        bool VHouse(int kind, Vector2 p, Vector2 look, float w, float d, int s)
        {
            for (int k = 0; k < 30; k++)
            {
                float an = k * 2.4f, r = k * .5f; var q = p + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * r;
                if (VClear(q, (KitOut != null ? 3.6f : Mathf.Max(w, d) * .5f)) || !Building(kind, q.x, q.y, look, w, d, s)) continue; // O-271: komplektimaja on suurem (≈ 5 m) – hoia rajad ja krundid vabad
                var dir = (look - q).normalized; vDoors.Add(q + dir * (d * .5f + 1.3f)); VillageHouses++; CamBlock.Add(new Vector4(q.x, q.y, (KitOut != null ? 3.6f : Mathf.Max(w, d) * .55f) + .6f, H(q.x, q.y) + 10f)); return true;
            }
            Debug.LogWarning("[K] küla: hoone " + kind + " ei mahtunud " + p); return false;
        }

        // ---------- abivahendid ----------
        /// kast a → b (paksus t), suvalises suunas (tala, redelipuu, nöör, kraana nool)
        public static void Beam(KB k, Vector3 a, Vector3 b, float t, KC col)
        {
            var d = b - a; float L = d.magnitude; if (L < .01f) return; var up = Mathf.Abs(d.y / L) > .98f ? Vector3.forward : Vector3.up;
            var bm = k.M; k.M = bm * Matrix4x4.TRS(a, Quaternion.LookRotation(d, up), Vector3.one);
            k.Box(new Vector3(-t / 2, -t / 2, 0), new Vector3(t / 2, t / 2, L), col, col, false, true); k.M = bm;
        }
        /// lame ketas (maapinna järgi, kui onGround), keskel c
        void Disc(KB k, Vector2 c, float r, float off, KC col, int seg)
        {
            var cc = new Vector3(c.x, H(c.x, c.y) + off, c.y);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; var p0 = c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r; var p1 = c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r;
                TriOut(k, cc, new Vector3(p0.x, H(p0.x, p0.y) + off, p0.y), new Vector3(p1.x, H(p1.x, p1.y) + off, p1.y), Vector3.up, col);
            }
        }
        /// 26.11 platsi serv hajub murusse (r0 täis → r1 läbipaistev)
        void FadeRing(Vector2 c, float r0, float r1, float off, int seg)
        {
            var k = NearF(c.x, c.y); if (k == null) return;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; var d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)); var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                System.Func<Vector2, Vector3> P = q => new Vector3(q.x, H(q.x, q.y) + off, q.y);
                k.QuadNU(P(c + d0 * r0), P(c + d1 * r0), P(c + d1 * r1), P(c + d0 * r1), Vector3.up, Vector3.up, Vector3.up, Vector3.up, KC.Rada, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.FadeA(1, 1, 0, 0); k.Lay(5, -1);
            }
        }
        void Ring(KB k, Vector2 c, float r0, float r1, float off, KC col, int seg)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; var d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)); var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                System.Func<Vector2, Vector3> P = q => new Vector3(q.x, H(q.x, q.y) + off, q.y);
                QuadOut(k, P(c + d0 * r0), P(c + d1 * r0), P(c + d1 * r1), P(c + d0 * r1), Vector3.up, col, -1);
            }
        }
        /// ülemine poolkera (seenemütsi kuppel)
        static void Dome(KB k, Vector3 c, Vector3 r, int seg, KC col)
        {
            int rows = Mathf.Max(2, seg / 4);
            for (int j = 0; j < rows; j++) for (int i = 0; i < seg; i++)
                {
                    float t0 = Mathf.PI * .5f * j / rows, t1 = Mathf.PI * .5f * (j + 1) / rows, p0 = Mathf.PI * 2 * i / seg, p1 = Mathf.PI * 2 * (i + 1) / seg;
                    System.Func<float, float, Vector3> S = (th, ph) => c + Vector3.Scale(r, new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)));
                    var a = S(t0, p0); var b = S(t0, p1); var cc = S(t1, p1); var d = S(t1, p0); var o = (a + cc) * .5f - c;
                    if (j == 0) TriOut(k, a, cc, d, o, col); else QuadOut(k, a, b, cc, d, o, col, -1);
                }
        }
        /// looklev rada a → b: keskpunkt nihkub külje peale (Catmull-Rom), pinnas (Rada) + äärekivid + mõni põõsas
        void VPath(Vector2 a, Vector2 b, float hw)
        {
            var t0 = b - a; float L = t0.magnitude; if (L < .5f) return; t0 /= L; var side = new Vector2(-t0.y, t0.x);
            float bend = (U.Hash(Mathf.RoundToInt(a.x * 7), Mathf.RoundToInt(b.y * 7), 983) - .5f) * L * .32f;
            var pts = new List<Vector2>(); Smooth(new[] { a, Vector2.Lerp(a, b, .5f) + side * bend, b }, pts);
            for (int i = 0; i + 1 < pts.Count; i++) vPaths.Add(new Vector4(pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y));
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var p0 = pts[i]; var p1 = pts[i + 1]; var ta = (pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized; var tb = (pts[Mathf.Min(pts.Count - 1, i + 2)] - pts[i]).normalized;
                float w0 = hw * (.9f + .2f * U.Hash(i, 1, 985)), w1 = hw * (.9f + .2f * U.Hash(i + 1, 1, 985)); var na = new Vector2(-ta.y, ta.x) * w0; var nb = new Vector2(-tb.y, tb.x) * w1;
                var nk = Near(p0.x, p0.y); if (nk == null) continue;
                if (Mathf.Abs(H(p0.x, p0.y) - H(p1.x, p1.y)) > .28f) Stairs(nk, p0, p1, na, nb); // kivitrepp kaldel (plats, terrass)
                else if (Env.Hide("hajuv")) QuadOut(nk, On3(p0 - na), On3(p0 + na), On3(p1 + nb), On3(p1 - nb), Vector3.up, KC.Rada, 2f);
                else
                {   // 26.11 hajuv serv: keskel täis, servas 0,6 m sulab murusse
                    var fk2 = NearF(p0.x, p0.y); var ea = na.normalized * (na.magnitude + .6f); var eb = nb.normalized * (nb.magnitude + .6f);
                    Vector3[] A = { On3(p0 - ea), On3(p0 - na), On3(p0 + na), On3(p0 + ea) }, B = { On3(p1 - eb), On3(p1 - nb), On3(p1 + nb), On3(p1 + eb) }; float[] al = { 0, 1, 1, 0 };
                    for (int c = 0; c < 3; c++) { fk2.QuadNU(A[c], A[c + 1], B[c + 1], B[c], Vector3.up, Vector3.up, Vector3.up, Vector3.up, KC.Rada, new Vector2(c / 3f, 0), new Vector2((c + 1) / 3f, 0), new Vector2((c + 1) / 3f, 1), new Vector2(c / 3f, 1)); fk2.FadeA(al[c], al[c + 1], al[c + 1], al[c]); fk2.Lay(5, -1); }
                }
                if (i % 2 == 0) { var sp = p0 + na.normalized * (w0 + .3f) * (i % 4 == 0 ? 1 : -1); nk.Ball(new Vector3(sp.x, H(sp.x, sp.y) + .03f, sp.y), new Vector3(.32f, .15f, .26f), 5, i % 3 == 0 ? KC.Kalju2 : KC.Kalju); }
                if (i % 5 == 3) { var bp = p0 + na.normalized * (w0 + 1.1f) * (i % 2 == 0 ? -1 : 1); if (Free(bp.x, bp.y, .6f)) { if (KitOut != null) KitOut.Add(new KeyValuePair<string, Matrix4x4>("Bush_Common_Flowers", Matrix4x4.TRS(new Vector3(bp.x, H(bp.x, bp.y), bp.y), Quaternion.Euler(0, i * 53, 0), Vector3.one * .75f))); else nk.Ball(new Vector3(bp.x, H(bp.x, bp.y) + .3f, bp.y), new Vector3(.7f, .55f, .7f), 6, i % 3 == 0 ? KC.PoosasRoosa : KC.Poosas); } }
            }
        }
        /// puitaed a → b: postid + 2 lippi; takistus (väikesed ruudud mööda joont)
        void VFence(Vector2 a, Vector2 b)
        {
            var d = b - a; float L = d.magnitude; if (L < .3f) return; int n = Mathf.Max(1, Mathf.CeilToInt(L / 1.6f));
            for (int i = 0; i <= n; i++)
            {
                var p = a + d * (i / (float)n); var nk = Near(p.x, p.y); if (nk == null) continue; float y = H(p.x, p.y) - .1f;
                nk.Box(new Vector3(p.x - .08f, y, p.y - .08f), new Vector3(p.x + .08f, y + 1.05f, p.y + .08f), KC.PuitTume, KC.PuitTume, false);
            }
            for (int i = 0; i < n; i++)
            {
                var p0 = a + d * (i / (float)n); var p1 = a + d * ((i + 1) / (float)n); var nk = Near(p0.x, p0.y); if (nk == null) continue;
                foreach (var h in new[] { .42f, .8f }) Beam(nk, new Vector3(p0.x, H(p0.x, p0.y) + h, p0.y), new Vector3(p1.x, H(p1.x, p1.y) + h, p1.y), .07f, KC.Puit);
            }
            for (float t = 0; t <= L; t += .6f) { var p = a + d * (t / L); block.Add(new Rect(p.x - .2f, p.y - .2f, .4f, .4f)); }
        }
        void VBunting(Vector2 a, Vector2 b, int ci)
        {
            var nk = Near(a.x, a.y); if (nk == null || RoadDist(a.x, a.y) < 3f || RoadDist(b.x, b.y) < 3f) return; var cols = new[] { KC.Lill, KC.LillKollane, KC.Katus1, KC.Katus2, KC.KatusTurk, KC.Katus0 };
            float ya = H(a.x, a.y) - .1f, yb = H(b.x, b.y) - .1f;
            nk.Cyl(new Vector3(a.x, ya, a.y), .08f, 5.3f, 5, KC.PuitTume, KC.PuitTume); block.Add(new Rect(a.x - .2f, a.y - .2f, .4f, .4f));
            var A = new Vector3(a.x, ya + 5.2f, a.y); var B = new Vector3(b.x, yb + 5.2f, b.y); var t = B - A; var fw = Vector3.Cross(t, Vector3.up).normalized; int N = Mathf.Max(3, Mathf.RoundToInt(t.magnitude / .8f));
            for (int k = 0; k < N; k++)
            {
                float u0 = (k + .15f) / N, u1 = (k + .85f) / N, um = (k + .5f) / N;
                System.Func<float, Vector3> P = u => Vector3.Lerp(A, B, u) + Vector3.down * (4 * u * (1 - u) * .7f);
                var p0 = P(u0); var p1 = P(u1); var tip = P(um) + Vector3.down * .34f;
                TriOut(nk, p0, p1, tip, fw, cols[(k + ci) % cols.Length]); TriOut(nk, p0, p1, tip, -fw, cols[(k + ci) % cols.Length]);
            }
        }

        // ---------- külaplats: kaev, suur puu pingiga, puuviljalett, teadetetahvel, lilled, aiad ----------
        void Green()
        {
            var g = KYLA_PLATS; var nk = Near(g.x, g.y); var fk = Far(g.x, g.y); float y = H(g.x, g.y);
            Disc(nk, g, 7.6f, .07f, KC.Rada, 22); if (!Env.Hide("hajuv")) FadeRing(g, 7.6f, 8.6f, .07f, 22); Disc(nk, g, 4.3f, .1f, KC.Muru, 18); Ring(nk, g, 1.35f, 2.2f, .13f, KC.Plats, 14); Disc(fk, g, 7.6f, .07f, KC.Rada, 8);
            if (!Env.Hide("kylakivid")) for (int i = 0; i < 16; i++) { float a = i * .39f + U.Hash(i, 3, 917) * .2f, r = 5.6f + U.Hash(i, 4, 917) * 1.2f; var q = g + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; nk.Cyl(new Vector3(q.x, H(q.x, q.y) + .03f, q.y), .32f + U.Hash(i, 5, 917) * .18f, .08f, 7, KC.Kalju2, KC.Kalju2); } // astumiskivid rajal (Gemini pilt 3)
            // kaev: kiviring, 2 posti, vänt, ämber, väike laastukatus
            nk.Cyl(new Vector3(g.x, y - .1f, g.y), .95f, 1.05f, 12, KC.Kivisein, KC.Must); nk.Cyl(new Vector3(g.x, y + .9f, g.y), 1.02f, .14f, 12, KC.Kivisein, KC.Kivisein);
            for (int i = -1; i <= 1; i += 2) nk.Box(new Vector3(g.x + i * .85f - .08f, y + .9f, g.y - .08f), new Vector3(g.x + i * .85f + .08f, y + 2.55f, g.y + .08f), KC.PuitTume, KC.PuitTume, false);
            Beam(nk, new Vector3(g.x - .95f, y + 1.8f, g.y), new Vector3(g.x + 1.15f, y + 1.8f, g.y), .13f, KC.Puit); Beam(nk, new Vector3(g.x + 1.15f, y + 1.8f, g.y), new Vector3(g.x + 1.15f, y + 1.45f, g.y - .1f), .06f, KC.Metall);
            Beam(nk, new Vector3(g.x + .1f, y + 1.8f, g.y), new Vector3(g.x + .1f, y + 1.25f, g.y), .025f, KC.Must); nk.Cyl(new Vector3(g.x + .1f, y + .98f, g.y), .17f, .27f, 6, KC.Puit, KC.Must);
            nk.M = Matrix4x4.TRS(new Vector3(g.x, y, g.y), Quaternion.identity, Vector3.one); Gable(nk, 0, 0, 1.9f, 1.4f, 2.55f, .75f, .12f, KC.PuitTume, KC.Puit, true); nk.M = Matrix4x4.identity;
            fk.Cyl(new Vector3(g.x, y, g.y), 1f, 2.6f, 5, KC.Kivisein, KC.PuitTume); block.Add(new Rect(g.x - 1.15f, g.y - 1.15f, 2.3f, 2.3f));
            // suur vari andev puu platsi põhjaserval, pink ümber tüve (pilt 3)
            var tp = g + new Vector2(3f, 10f); float ty = H(tp.x, tp.y) - .3f;
            bool kitPuu = KitOut != null && !Env.Hide("kitpuu"); // O-269: platsi suur puu päris mudelist (Quaternius TwistedTree)
            if (kitPuu) KitOut.Add(new KeyValuePair<string, Matrix4x4>("TwistedTree_3", Matrix4x4.TRS(new Vector3(tp.x, ty + .3f, tp.y), Quaternion.Euler(0, 35, 0), Vector3.one * .95f)));
            else nk.Cyl(new Vector3(tp.x, ty, tp.y), 1.05f, 7f, 10, KC.Koor, KC.Koor);
            if (!kitPuu) {
            for (int i = 0; i < 5; i++) { float a = i * 1.26f + .4f; var dv = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Beam(nk, new Vector3(tp.x, ty + .9f, tp.y) + dv * .6f, new Vector3(tp.x, ty - .1f, tp.y) + dv * 2f, .45f, KC.Koor); }
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + 1f; var dv = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Beam(nk, new Vector3(tp.x, ty + 5.5f, tp.y), new Vector3(tp.x, ty + 8.5f, tp.y) + dv * 3.2f, .5f, KC.Koor); }
            if (Env.Hide("kylapuu"))
            {
                nk.Ball(new Vector3(tp.x, ty + 10.2f, tp.y), new Vector3(6.2f, 3.6f, 6f), 12, KC.Leht); nk.Ball(new Vector3(tp.x + 3.4f, ty + 8.8f, tp.y - 1.5f), new Vector3(3.6f, 2.6f, 3.4f), 9, KC.Leht);
                nk.Ball(new Vector3(tp.x - 3.6f, ty + 9f, tp.y + 1f), new Vector3(3.4f, 2.5f, 3.4f), 9, KC.LehtTume); nk.Ball(new Vector3(tp.x + .5f, ty + 12f, tp.y + 1.8f), new Vector3(3.4f, 2.2f, 3.2f), 8, KC.Leht);
            }
            else
            {   // 26.11 Gemini-näidis (pilt 3): võra lehepuhmastest (heledad üleval, tumedad all ja sees), oksad paistavad vahelt, juured laiali
                for (int i = 0; i < 7; i++) { float a = i * .9f + .2f; var dv = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Lohesaar.Limb(nk, new Vector3(tp.x, ty + 1.2f, tp.y) + dv * .7f, new Vector3(tp.x, ty - .2f, tp.y) + dv * (2.2f + (i % 3) * .5f), .42f, .16f, KC.Koor, 6); }
                for (int i = 0; i < 6; i++) { float a = i * 1.05f + .5f; var dv = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Lohesaar.Limb(nk, new Vector3(tp.x, ty + 6f, tp.y), new Vector3(tp.x, ty + 9.5f + (i % 2) * 1.2f, tp.y) + dv * (3.4f + (i % 3) * .8f), .42f, .16f, KC.Koor, 6); }
                for (int i = 0; i < 34; i++)
                {
                    float a = i * 2.39996f, r = Mathf.Sqrt((i + .5f) / 34f) * 6.4f, hh = 9.6f + Mathf.Cos(r / 6.4f * 1.5f) * 2.6f + (U.Hash(i, 1, 913) - .5f) * 1.2f;
                    var c = new Vector3(tp.x + Mathf.Cos(a) * r, ty + hh, tp.y + Mathf.Sin(a) * r); float s = 1.55f + U.Hash(i, 2, 913) * .9f;
                    var col = hh > 10.8f ? (i % 3 == 0 ? KC.MuruSoe : KC.Leht) : (i % 2 == 0 ? KC.LehtTume : KC.Leht);
                    nk.Ball(c, new Vector3(s * 1.15f, s * .82f, s * 1.1f), 8, col);
                }
            }
            }
            for (int i = 0; i < 8; i++)
            {   // kaheksanurkne pink
                float a = (i + .5f) * Mathf.PI / 4; nk.M = Matrix4x4.TRS(new Vector3(tp.x, ty + .3f, tp.y), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector3.one);
                nk.Box(new Vector3(1.45f, .2f, -.66f), new Vector3(2.15f, .32f, .66f), KC.Puit, KC.PuitTume, false); nk.Box(new Vector3(1.75f, -.3f, -.06f), new Vector3(1.85f, .2f, .06f), KC.PuitTume, KC.PuitTume, false);
                nk.Box(new Vector3(1.3f, .32f, -.6f), new Vector3(1.42f, .85f, .6f), KC.Puit, KC.PuitTume, false);
            }
            nk.M = Matrix4x4.identity;
            fk.Cyl(new Vector3(tp.x, ty, tp.y), 1f, 7f, 5, KC.Koor, KC.Koor); fk.Ball(new Vector3(tp.x, ty + 10f, tp.y), new Vector3(7f, 4f, 7f), 7, KC.Leht);
            trunks.Add(new Vector3(tp.x, 2.3f, tp.y)); Trees++; vClear.Add(new Vector3(tp.x, tp.y, 6.5f)); CamBlock.Add(new Vector4(tp.x, tp.y, 7.5f, ty + 16f));
            // puuviljalett (pilt 3)
            var sp = g + new Vector2(4.6f, -4.4f); float sy = H(sp.x, sp.y); nk.M = Matrix4x4.TRS(new Vector3(sp.x, sy, sp.y), Quaternion.LookRotation(new Vector3(g.x - sp.x, 0, g.y - sp.y)) * Quaternion.Euler(0, 180, 0), Vector3.one);
            for (int i = 0; i < 4; i++) nk.Box(new Vector3((i % 2 == 0 ? -.75f : .65f), -.1f, (i < 2 ? -.35f : .25f)), new Vector3((i % 2 == 0 ? -.65f : .75f), .8f, (i < 2 ? -.25f : .35f)), KC.PuitTume, KC.PuitTume, false);
            nk.Box(new Vector3(-.85f, .8f, -.45f), new Vector3(.85f, .9f, .45f), KC.Puit, KC.Puit, false);
            var fruit = new[] { KC.Katus0, KC.Katus2, KC.Katus3, KC.LillKollane, KC.Katus0, KC.Katus4 };
            for (int i = 0; i < 6; i++)
            {
                float x = -.55f + (i % 3) * .55f, z = i < 3 ? -.2f : .2f, yb = .9f + (i < 3 ? 0 : .12f);
                nk.Box(new Vector3(x - .24f, yb, z - .18f), new Vector3(x + .24f, yb + .2f, z + .18f), KC.Puit, KC.Puit, false);
                for (int f = 0; f < 3; f++) nk.Ball(new Vector3(x - .12f + f * .12f, yb + .24f, z + (f == 1 ? .06f : -.04f)), new Vector3(.08f, .08f, .08f), 5, fruit[i]);
            }
            nk.Cyl(new Vector3(.4f, -.1f, .55f), .25f, .35f, 7, KC.Puit, KC.Katus0); nk.M = Matrix4x4.identity; block.Add(new Rect(sp.x - 1f, sp.y - 1f, 2f, 2f));
            // teadetetahvel 3 paberiga (pilt 3)
            var bpp = g + new Vector2(5.4f, 3.8f); float by = H(bpp.x, bpp.y) - .1f; nk.M = Matrix4x4.TRS(new Vector3(bpp.x, by, bpp.y), Quaternion.LookRotation(new Vector3(bpp.x - g.x, 0, bpp.y - g.y)), Vector3.one);
            for (int i = -1; i <= 1; i += 2) nk.Box(new Vector3(i * .85f - .07f, 0, -.07f), new Vector3(i * .85f + .07f, 2.1f, .07f), KC.PuitTume, KC.PuitTume, false);
            nk.Box(new Vector3(-.8f, .85f, -.06f), new Vector3(.8f, 1.95f, .04f), KC.Puit, KC.PuitTume, false); nk.Box(new Vector3(-.95f, 2.05f, -.18f), new Vector3(.95f, 2.15f, .12f), KC.PuitTume, KC.PuitTume, false);
            Win(nk, new Vector3(-.45f, 1.5f, -.08f), Vector3.back, .38f, .48f, KC.Aar); Win(nk, new Vector3(.05f, 1.3f, -.08f), Vector3.back, .36f, .44f, KC.Aar); Win(nk, new Vector3(.5f, 1.55f, -.08f), Vector3.back, .34f, .42f, KC.Aar);
            nk.M = Matrix4x4.identity; block.Add(new Rect(bpp.x - .9f, bpp.y - .9f, 1.8f, 1.8f));
            // lillekastid + aed muruplatsi ääres (vahed radade jaoks)
            var entries = new List<float>(); foreach (var d in vDoors) entries.Add(Mathf.Atan2(d.y - g.y, d.x - g.x)); foreach (var p in KYLA_KRUNT) entries.Add(Mathf.Atan2(p.y - g.y, p.x - g.x));
            const int SEGS = 20;
            for (int i = 0; i < SEGS; i++)
            {
                float a0 = i * Mathf.PI * 2 / SEGS, a1 = (i + 1) * Mathf.PI * 2 / SEGS, am = (a0 + a1) * .5f; bool gap = false;
                foreach (var e in entries) if (Mathf.Abs(Mathf.DeltaAngle(am * Mathf.Rad2Deg, e * Mathf.Rad2Deg)) < 17) gap = true;
                if (gap) continue; var qm = g + new Vector2(Mathf.Cos(am), Mathf.Sin(am)) * 7.9f; if (RoadDist(qm.x, qm.y) < 4f) continue; var q0 = g + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 7.9f; var q1 = g + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 7.9f;
                PlazaWall(nk, a0, a1);
                if (i % 2 == 0) VFence(q0, q1);
                else
                {   // lillekast
                    var m = (q0 + q1) * .5f; float my = H(m.x, m.y); var t3 = new Vector3(q1.x - q0.x, 0, q1.y - q0.y); nk.M = Matrix4x4.TRS(new Vector3(m.x, my, m.y), Quaternion.LookRotation(t3), Vector3.one);
                    nk.Box(new Vector3(-.3f, -.1f, -.9f), new Vector3(.3f, .38f, .9f), KC.Muru, KC.Puit, false);
                    if (Env.Hide("kylalilled")) for (int f = 0; f < 4; f++) nk.Ball(new Vector3((f % 2) * .2f - .1f, .45f, -.65f + f * .43f), new Vector3(.24f, .2f, .24f), 5, f % 3 == 0 ? KC.LillKollane : f % 3 == 1 ? KC.Lill : KC.PoosasRoosa);
                    else for (int f = 0; f < 3; f++) { var wp = nk.M.MultiplyPoint(new Vector3(0, .36f, -.6f + f * .6f)); Taimed.Add(new Puu { p = wp, s = .55f + (f % 2) * .15f, yaw = f * 70 + i * 13, kind = f == 1 ? 3 : 0, d = 46 }); } // 26.11: päris lillepuhmad kastides (Gemini pilt 3)
                    nk.M = Matrix4x4.identity; block.Add(new Rect(m.x - .5f, m.y - .5f, 1f, 1f));
                }
            }
        }

        // ---------- tühjad krundid kuldse äärisega (pilt 1, 4): laps ehitab siia ----------
        void Plots()
        {
            for (int i = 0; i < KYLA_KRUNT.Length; i++)
            {
                var p = KYLA_KRUNT[i]; var nk = Near(p.x, p.y); if (nk == null) continue; float y = H(p.x, p.y), S = 2.8f;
                nk.M = Matrix4x4.TRS(new Vector3(p.x, y, p.y), Quaternion.Euler(0, -12 + i * 20, 0), Vector3.one);
                nk.Box(new Vector3(-S, -.05f, -S - .12f), new Vector3(S, .1f, -S + .12f), KC.Kuld, KC.Kuld, false); nk.Box(new Vector3(-S, -.05f, S - .12f), new Vector3(S, .1f, S + .12f), KC.Kuld, KC.Kuld, false);
                nk.Glass(new Vector3(-S, .1f, -S - .05f), new Vector3(S, .16f, -S + .05f)); nk.Glass(new Vector3(-S, .1f, S - .05f), new Vector3(S, .16f, S + .05f));
                nk.Box(new Vector3(-S - .12f, -.05f, -S), new Vector3(-S + .12f, .1f, S), KC.Kuld, KC.Kuld, false); nk.Box(new Vector3(S - .12f, -.05f, -S), new Vector3(S + .12f, .1f, S), KC.Kuld, KC.Kuld, false);
                nk.Glass(new Vector3(-S - .05f, .1f, -S), new Vector3(-S + .05f, .16f, S)); nk.Glass(new Vector3(S - .05f, .1f, -S), new Vector3(S + .05f, .16f, S));
                for (int c = 0; c < 4; c++) { float x = c % 2 == 0 ? -S : S, z = c < 2 ? -S : S; nk.Box(new Vector3(x - .07f, -.1f, z - .07f), new Vector3(x + .07f, .45f, z + .07f), KC.Kuld, KC.Kuld, false); }
                if (i == 0)
                {   // klotsikast krundi kõrval (pilt 4 „enne“)
                    nk.Box(new Vector3(S + .5f, -.05f, -S + .3f), new Vector3(S + 1.6f, .65f, -S + 1.2f), KC.PuitTume, KC.Puit, false);
                    var bc = new[] { KC.KlotsPun, KC.KlotsSin, KC.KlotsRoh, KC.KlotsKol };
                    for (int b = 0; b < 5; b++) { float x = S + .7f + (b % 3) * .32f, z = -S + .5f + (b / 3) * .38f, yy = .65f + (b == 4 ? .3f : 0); nk.Box(new Vector3(x - .14f, yy, z - .14f), new Vector3(x + .14f, yy + .28f, z + .14f), bc[b % 4], bc[b % 4], false); }
                }
                nk.M = Matrix4x4.identity; VillagePlots++;
            }
        }

        // ---------- juurviljaaed (pilt 1, vasakul all) ----------
        void Garden()
        {
            var c = KYLA_AED; var nk = Near(c.x, c.y); if (nk == null) return; float y = H(c.x, c.y);
            for (int r = 0; r < 3; r++)
            {
                float z = c.y - 1.6f + r * 1.6f; nk.Box(new Vector3(c.x - 2.8f, y - .2f, z - .5f), new Vector3(c.x + 2.8f, y + .28f, z + .5f), KC.Rada, KC.PuitTume, false);
                for (int i = 0; i < 7; i++)
                {
                    float x = c.x - 2.4f + i * .8f; var k = r == 1 ? (i % 2 == 0 ? KC.Poosas : KC.Leht) : KC.Leht;
                    nk.Ball(new Vector3(x, y + .45f, z), new Vector3(.3f, .24f, .3f), 6, k);
                    if (r == 2 && i % 2 == 1) nk.Ball(new Vector3(x + .12f, y + .55f, z - .15f), new Vector3(.1f, .1f, .1f), 5, KC.Katus0);
                    if (r == 0 && i % 3 == 0) nk.Box(new Vector3(x - .03f, y + .28f, z - .03f), new Vector3(x + .03f, y + .9f, z + .03f), KC.Puit, KC.Puit, false);
                }
            }
            VFence(new Vector2(c.x - 3.4f, c.y - 2.6f), new Vector2(c.x - 3.4f, c.y + 2.6f)); VFence(new Vector2(c.x - 3.4f, c.y + 2.6f), new Vector2(c.x + 3.4f, c.y + 2.6f));
            VFence(new Vector2(c.x - 3.4f, c.y - 2.6f), new Vector2(c.x + 1.2f, c.y - 2.6f));
            block.Add(new Rect(c.x - 2.9f, c.y - 2.2f, 5.8f, 4.4f));
        }

        // ---------- kiik (pilt 5) ----------
        void Swing(Vector2 p)
        {
            if (!Free(p.x, p.y, 1.5f)) p += new Vector2(2, 2); var nk = Near(p.x, p.y); if (nk == null) return; float y = H(p.x, p.y) - .1f;
            nk.M = Matrix4x4.TRS(new Vector3(p.x, y, p.y), Quaternion.LookRotation(new Vector3(KYLA_PLATS.x - p.x, 0, KYLA_PLATS.y - p.y)) * Quaternion.Euler(0, 90, 0), Vector3.one);
            for (int i = -1; i <= 1; i += 2) { Beam(nk, new Vector3(i * 1.7f, 0, -.9f), new Vector3(i * 1.6f, 2.7f, 0), .14f, KC.Puit); Beam(nk, new Vector3(i * 1.7f, 0, .9f), new Vector3(i * 1.6f, 2.7f, 0), .14f, KC.Puit); }
            Beam(nk, new Vector3(-1.75f, 2.72f, 0), new Vector3(1.75f, 2.72f, 0), .16f, KC.PuitTume);
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * .75f; Beam(nk, new Vector3(x - .25f, 2.65f, 0), new Vector3(x - .25f, .55f, 0), .03f, KC.Aar); Beam(nk, new Vector3(x + .25f, 2.65f, 0), new Vector3(x + .25f, .55f, 0), .03f, KC.Aar);
                nk.Box(new Vector3(x - .33f, .48f, -.16f), new Vector3(x + .33f, .56f, .16f), KC.Puit, KC.PuitTume, false, true);
            }
            nk.M = Matrix4x4.identity; block.Add(new Rect(p.x - 1.9f, p.y - 1.9f, .5f, .5f)); block.Add(new Rect(p.x + 1.4f, p.y + 1.4f, .5f, .5f));
            vClear.Add(new Vector3(p.x, p.y, 2.5f));
        }

        // ---------- sissepääs: puitvärav nimeta sildiga (laps paneb nime), laternad, lilled ----------
        void Gate()
        {
            var p = KYLA_SILT; var nk = Near(p.x, p.y); var fk = Far(p.x, p.y); if (nk == null) return; float y = H(p.x, p.y) - .15f;
            for (int i = -1; i <= 1; i += 2)
            {
                float x = p.x + i * 2.8f; nk.Cyl(new Vector3(x, y, p.y), .19f, 4.3f, 7, KC.PuitTume, KC.PuitTume); block.Add(new Rect(x - .3f, p.y - .3f, .6f, .6f));
                nk.Box(new Vector3(x - .24f, y + 3.85f, p.y - .24f), new Vector3(x + .24f, y + 4.05f, p.y + .24f), KC.Must, KC.Must, false); // nöörisidumine
                // rippuv latern posti välisküljel
                float lx = x + i * .45f; nk.Box(new Vector3(lx - .03f, y + 2.85f, p.y - .03f), new Vector3(x + .02f * i, y + 2.92f, p.y + .03f), KC.Metall, KC.Metall, false);
                nk.Glass(new Vector3(lx - .14f, y + 2.35f, p.y - .14f), new Vector3(lx + .14f, y + 2.8f, p.y + .14f)); Cone(nk, new Vector3(lx, y + 2.8f, p.y), .22f, .22f, 4, KC.Metall, Mathf.PI / 4);
                for (int f = 0; f < 3; f++) nk.Ball(new Vector3(x + i * (.5f + f * .3f), y + .25f, p.y - .4f + f * .3f), new Vector3(.3f, .25f, .3f), 5, f == 1 ? KC.LillKollane : KC.Lill);
            }
            Beam(nk, new Vector3(p.x - 3.3f, y + 4.0f, p.y), new Vector3(p.x + 3.3f, y + 4.0f, p.y), .3f, KC.PuitTume);
            for (int i = -1; i <= 1; i += 2) Beam(nk, new Vector3(p.x + i * 1.2f, y + 3.86f, p.y), new Vector3(p.x + i * 1.2f, y + 3.4f, p.y), .04f, KC.Must);
            nk.Box(new Vector3(p.x - 1.6f, y + 2.6f, p.y - .07f), new Vector3(p.x + 1.6f, y + 3.4f, p.y + .07f), KC.Puit, KC.PuitTume, false, true); // nimeta silt
            for (int i = 0; i < 2; i++) nk.Box(new Vector3(p.x - 1.6f, y + 2.85f + i * .27f, p.y - .085f), new Vector3(p.x + 1.6f, y + 2.88f + i * .27f, p.y + .085f), KC.PuitTume, KC.PuitTume, false);
            fk.Box(new Vector3(p.x - 3f, y + 2.6f, p.y - .2f), new Vector3(p.x + 3f, y + 4.1f, p.y + .2f), KC.PuitTume, KC.Puit, false);
        }
        void EntryFences()
        {
            VFence(new Vector2(-3.5f, -75.5f), new Vector2(-3.5f, -64)); VFence(new Vector2(3.5f, -75.5f), new Vector2(3.5f, -66));
        }

        /// tiik astumiskividega (vesi eraldi võrgus nagu Peegeljärv) – kutsutakse pärast juurt
        void KylaVesi(Transform root)
        {
            var c = KYLA_TIIK; float y = H(c.x, c.y) + .1f; // äärekivid ja astumiskivid: PondStones (tükis)
            var mb = new MeshB(); const int SEG = 16; const float R = 2.9f;
            for (int i = 0; i < SEG; i++)
            {
                float a0 = i * Mathf.PI * 2 / SEG, a1 = (i + 1) * Mathf.PI * 2 / SEG; var cc = new Vector3(c.x, 0, c.y);
                var p0 = cc + new Vector3(Mathf.Cos(a0) * R * (1 + .08f * Mathf.Sin(a0 * 3)), 0, Mathf.Sin(a0) * R); var p1 = cc + new Vector3(Mathf.Cos(a1) * R * (1 + .08f * Mathf.Sin(a1 * 3)), 0, Mathf.Sin(a1) * R);
                mb.Quad(cc, p0, p1, cc, Vector3.up, new Rect(0, 0, .6f, .6f));
            }
            var g = mb.Go("kyla_tiik", root, Mats.Water(new Color(.3f, .72f, .8f))); g.transform.position = new Vector3(0, y, 0);
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void PondStones()
        {
            var c = KYLA_TIIK; var nk = Near(c.x, c.y); if (nk == null) return; float y = H(c.x, c.y);
            for (int i = 0; i < 15; i++)
            {
                float a = i * Mathf.PI * 2 / 15 + U.Hash(i, 1, 977) * .2f, r = 3.0f + U.Hash(i, 2, 977) * .3f; var p = c + new Vector2(Mathf.Cos(a) * r * (1 + .08f * Mathf.Sin(a * 3)), Mathf.Sin(a) * r);
                float s = .35f + U.Hash(i, 3, 977) * .3f; nk.Ball(new Vector3(p.x, H(p.x, p.y) + .02f, p.y), new Vector3(s * 1.3f, s * .7f, s), 6, i % 3 == 0 ? KC.Kalju2 : KC.Kalju);
                if (i % 4 == 1) nk.Ball(new Vector3(p.x, H(p.x, p.y) + .3f, p.y) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .6f, new Vector3(.4f, .35f, .4f), 5, KC.Poosas);
            }
            for (int i = 0; i < 4; i++) { float x = c.x - 2.1f + i * 1.4f, z = c.y + (i % 2 == 0 ? -.3f : .35f); nk.Cyl(new Vector3(x, y + .02f, z), .45f, .16f, 7, KC.Kalju2, KC.Kalju); }
            vClear.Add(new Vector3(c.x, c.y, 3.6f));
        }

        // ================= hooned (kohalikud koordinaadid, esikülg −z) =================
        // 20 ümarmaja: kivijalg, krohvitud ümar sein, terav koonuskatus kahe katuseaknaga, varikatusega uks, korsten
        void B_Round(KB n, KB f, float w, float lo, float hi, int s)
        {
            for (int st = 0; st < STAGES; st++) RoundStage(n, st, w, lo, hi, s);
            float r = w * .5f - .45f, yr = hi + .3f + 3.1f, rh = r * 1.35f + 1.2f; var wc = Hs(s, 1) < .5f ? KC.Krohv0 : KC.Krohv7; var rc = Hs(s, 2) < .7f ? KC.Katus4 : KC.Katus0;
            f.Cyl(new Vector3(0, lo, 0), r, yr - lo, 6, wc, rc); Cone(f, new Vector3(0, yr, 0), r + .75f, rh, 6, rc, 0);
        }
        /// lapse ehitatav maja 5 osas (Otti Gemini pilt 4): 0 kivijalg, 1 seinad + aknad, 2 uks + varikatus, 3 katus, 4 katuseaknad + korsten
        public const int STAGES = 5;
        public static void RoundStage(KB n, int st, float w, float lo, float hi, int s) { RoundStage(n, st, w, lo, hi, s, Hs(s, 1) < .5f ? KC.Krohv0 : KC.Krohv7, Hs(s, 2) < .7f ? KC.Katus4 : KC.Katus0); }
        public static void RoundStage(KB n, int st, float w, float lo, float hi, int s, KC wc, KC rc)
        {
            float r = w * .5f - .45f, y0 = hi + .3f, wh = 3.1f, yr = y0 + wh, ap = r * Mathf.Cos(Mathf.PI / 14), rh = r * 1.35f + 1.2f, rr = r + .75f; const int SEG = 14;
            if (st == 0) Taper(n, new Vector3(0, lo - .5f, 0), r + .2f, r + .16f, y0 + .05f - lo + .5f, SEG, KC.Kivisein, 0);
            if (st == 1)
            {
                Taper(n, new Vector3(0, y0, 0), r, r * .985f, wh, SEG, wc, 0);
                for (int i = -2; i <= 2; i++)
                {   // aknad tahkude keskel (tahk 0 = −z on uks)
                    if (i == 0) continue; float a = 1.5f * Mathf.PI + i * 2 * Mathf.PI / 14 * 2; var dv = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Win(n, dv * (ap + .04f) + Vector3.up * (y0 + 1.7f), dv, .7f, .9f, KC.Aken);
                }
                { float a = .5f * Mathf.PI; var dv = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Win(n, dv * (ap + .04f) + Vector3.up * (y0 + 1.7f), dv, .7f, .9f, KC.Aken); }
            }
            if (st == 2)
            {
                Door(n, 0, y0, 2 * ap);
                for (int i = -1; i <= 1; i += 2) n.Box(new Vector3(i * .75f - .07f, y0, -ap - 1.05f), new Vector3(i * .75f + .07f, y0 + 2.35f, -ap - .91f), KC.PuitTume, KC.PuitTume, false);
                Gable(n, 0, -ap - .5f, 1.6f, 1.1f, y0 + 2.35f, .6f, .15f, rc, KC.Puit, false);
            }
            if (st == 3) Cone(n, new Vector3(0, yr, 0), rr, rh, SEG, rc, 0);
            if (st == 4)
            {
                for (int i = -1; i <= 1; i += 2)
                {   // katuseaknad
                    float a = 1.5f * Mathf.PI + i * .75f, rho = rr * .5f, yc = yr + rh * (1 - rho / rr); var dv = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var bm = n.M; n.M = bm * Matrix4x4.TRS(dv * rho + Vector3.up * (yc - .45f), Quaternion.LookRotation(-dv), Vector3.one);
                    n.Box(new Vector3(-.42f, 0, -.55f), new Vector3(.42f, .85f, .45f), wc, wc, false); Win(n, new Vector3(0, .45f, -.58f), Vector3.back, .4f, .45f, KC.Aken);
                    Gable(n, 0, -.05f, .84f, 1f, .85f, .45f, .12f, rc, wc, false); n.M = bm;
                }
                Chimney(n, r * .4f, r * .35f, yr + .4f, yr + rh * .55f + .5f);
            }
        }
        // 23 sale torn: kivijalg, valge krohv, punane terav koonuskatus vardaga; kõrval murukatusega tiib
        void B_Slim(KB n, KB f, float lo, float hi, int s)
        {
            float r = 1.65f, y0 = hi + .2f, h = 7.6f + Hs(s, 2) * 1.6f, top = y0 + h, ox = -1.2f; var c = new Vector3(ox, 0, 0); const int SEG = 12; float ap = (r + .22f) * Mathf.Cos(Mathf.PI / 12);
            Taper(n, c + Vector3.up * (lo - .5f), r + .22f, r + .2f, y0 + 1.3f - lo + .5f, SEG, KC.Kivisein, 0);
            Taper(n, c + Vector3.up * (y0 + 1.25f), r, r * .9f, h - 1.25f, SEG, KC.Krohv6, 0);
            Taper(n, c + Vector3.up * (top - .3f), r * .9f + .14f, r * .9f + .14f, .3f, SEG, KC.PuitTume, 0);
            Cone(n, c + Vector3.up * top, r * .9f + .55f, 3.3f, SEG, KC.Katus0, 0); n.Cyl(c + Vector3.up * (top + 3.2f), .05f, 1f, 4, KC.Metall, KC.Metall);
            for (int k = 0; k < 2; k++) { float yy = y0 + 3.4f + k * 2.4f, rk = r * (1 - .1f * (yy - y0 - 1.25f) / (h - 1.25f)) * Mathf.Cos(Mathf.PI / 12); Win(n, c + new Vector3(0, yy, -rk - .04f), Vector3.back, .55f, .85f, KC.Aken); Win(n, c + new Vector3(-rk - .04f, yy + 1.1f, 0), Vector3.left, .5f, .8f, KC.Aken); }
            n.Box(c + new Vector3(-.75f, y0, -ap - .02f), c + new Vector3(.75f, y0 + 2.45f, -r * .9f), KC.Kivisein, KC.Kivisein, false); Win(n, c + new Vector3(0, y0 + 1.05f, -ap - .06f), Vector3.back, 1f, 2.1f, KC.Uks); n.Box(c + new Vector3(-.9f, y0 - .7f, -ap - .9f), c + new Vector3(.9f, y0, -ap), KC.Aste, KC.Kivisein, false);
            // tiib
            var wc = KC.Krohv0; n.Box(new Vector3(ox + r - .4f, lo - .4f, -1.2f), new Vector3(ox + r + 2.3f, y0 + 2.3f, 1.2f), wc, wc, false);
            Gable(n, ox + r + .95f, 0, 2.7f, 2.4f, y0 + 2.3f, 1.3f, .35f, KC.Muru, wc, true);
            Win(n, new Vector3(ox + r + 1.2f, y0 + .85f, -1.23f), Vector3.back, .8f, 1.7f, KC.Uks); Win(n, new Vector3(ox + r + 2.33f, y0 + 1.3f, 0), Vector3.right, .6f, .7f, KC.Aken);
            n.Ball(new Vector3(ox + r + 2.6f, lo + .3f, -1f), new Vector3(.6f, .5f, .6f), 6, KC.PoosasRoosa);
            f.Cyl(c + Vector3.up * lo, r, top - lo, 6, KC.Krohv6, KC.Katus0); Cone(f, c + Vector3.up * top, r + .5f, 3.3f, 6, KC.Katus0, 0);
        }
        // 24 ümaraknaga maja: krohv + puitpostid, türkiissinine mansardkatus, suur ümar aken viilus, plekist korsten
        void B_RoundWin(KB n, KB f, float w, float d, float lo, float hi, int s)
        {
            float y0 = hi + .35f, wh = 2.7f, yE = y0 + wh, yK = yE + 1.45f, yR = yK + .85f, xk = w / 2 - .55f, o = .35f; Plinth(n, w, d, lo, y0); var wc = KC.Krohv0; var rc = KC.KatusTurk;
            n.Box(new Vector3(-w / 2, y0, -d / 2), new Vector3(w / 2, yE, d / 2), wc, wc, false);
            for (int i = 0; i < 4; i++) { float x = i % 2 == 0 ? -w / 2 : w / 2, z = i < 2 ? -d / 2 : d / 2; n.Box(new Vector3(x - .14f, y0, z - .14f), new Vector3(x + .14f, yE, z + .14f), KC.PuitTume, KC.PuitTume, false); }
            n.Box(new Vector3(-w / 2 - .06f, yE - .22f, -d / 2 - .06f), new Vector3(w / 2 + .06f, yE, d / 2 + .06f), KC.PuitTume, KC.PuitTume, false);
            Windows(n, 0, w, d, y0 + 1.4f, s, true, true); Door(n, 0, y0, d);
            Gable(n, 0, -d / 2 - .45f, 1.4f, .9f, y0 + 2.3f, .45f, .08f, rc, KC.PuitTume, false);
            // mansard (hari piki z-telge, viil ees)
            float z0 = -d / 2 - o, z1 = d / 2 + o, xe = w / 2 + o;
            var L0 = new Vector3(-xe, yE, z0); var L1 = new Vector3(-xe, yE, z1); var K0 = new Vector3(-xk, yK, z0); var K1 = new Vector3(-xk, yK, z1); var R0 = new Vector3(0, yR, z0); var R1 = new Vector3(0, yR, z1);
            var M0 = new Vector3(xk, yK, z0); var M1 = new Vector3(xk, yK, z1); var E0 = new Vector3(xe, yE, z0); var E1 = new Vector3(xe, yE, z1);
            QuadOut(n, L0, L1, K1, K0, new Vector3(-1, .4f, 0), rc); QuadOut(n, K0, K1, R1, R0, new Vector3(-.3f, 1, 0), rc); QuadOut(n, R0, R1, M1, M0, new Vector3(.3f, 1, 0), rc); QuadOut(n, M0, M1, E1, E0, new Vector3(1, .4f, 0), rc);
            QuadOut(n, L0, E0, E1, L1, Vector3.down, rc, -1);
            for (int e = -1; e <= 1; e += 2)
            {   // viilusein
                float z = e * d / 2; var cz = new Vector3(0, yE, z); var pts = new[] { new Vector3(-w / 2, yE, z), new Vector3(-xk + .05f, yK - .05f, z), new Vector3(0, yR - .08f, z), new Vector3(xk - .05f, yK - .05f, z), new Vector3(w / 2, yE, z) };
                for (int i = 0; i + 1 < pts.Length; i++) TriOut(n, cz, pts[i], pts[i + 1], new Vector3(0, 0, e), wc);
            }
            // ümar aken
            var wcn = new Vector3(0, yE + 1.1f, -d / 2 - .05f); const int RS = 14;
            for (int i = 0; i < RS; i++)
            {
                float a0 = i * Mathf.PI * 2 / RS, a1 = (i + 1) * Mathf.PI * 2 / RS; var d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0); var d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                QuadOut(n, wcn + d0 * .62f, wcn + d1 * .62f, wcn + d1 * .82f + Vector3.back * .04f, wcn + d0 * .82f + Vector3.back * .04f, Vector3.back, KC.PuitTume, -1);
                TriOut(n, wcn, wcn + d0 * .62f, wcn + d1 * .62f, Vector3.back, KC.Aken);
            }
            n.Box(wcn + new Vector3(-.62f, -.04f, -.05f), wcn + new Vector3(.62f, .04f, 0), KC.PuitTume, KC.PuitTume, false); n.Box(wcn + new Vector3(-.04f, -.62f, -.05f), wcn + new Vector3(.04f, .62f, 0), KC.PuitTume, KC.PuitTume, false);
            n.Cyl(new Vector3(w * .27f, yK - .6f, d * .18f), .22f, 2.6f, 8, KC.Metall, KC.Must); n.Cyl(new Vector3(w * .27f, yK + 1.95f, d * .18f), .32f, .14f, 8, KC.Metall, KC.Metall);
            f.Box(new Vector3(-w / 2, lo, -d / 2), new Vector3(w / 2, yK + .4f, d / 2), rc, wc, false);
        }
        // 25 puumaja: tüvi juurtega, laudplatvorm reelinguga, majake, lehtvõra, redel
        void B_TreeHouse(KB n, KB f, float lo, float hi, int s)
        {
            float y0 = hi, yp = y0 + 3.4f, P = 2.1f;
            n.Cyl(new Vector3(0, lo - .3f, .2f), .7f, yp + 4.2f - lo, 9, KC.Koor, KC.Koor);
            for (int i = 0; i < 5; i++) { float a = i * 1.26f; var dv = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Beam(n, new Vector3(0, y0 + .7f, .2f) + dv * .45f, new Vector3(0, y0 - .2f, .2f) + dv * 1.6f, .38f, KC.Koor); }
            for (int i = 0; i < 4; i++) { float x = i % 2 == 0 ? -P + .3f : P - .3f, z = i < 2 ? -P + .3f : P - .3f; Beam(n, new Vector3(0, yp - 1.8f, .2f), new Vector3(x, yp - .2f, z), .16f, KC.PuitTume); }
            n.Box(new Vector3(-P, yp - .25f, -P), new Vector3(P, yp, P), KC.Puit, KC.PuitTume, false, true);
            for (int i = 0; i < 4; i++) { float x = i % 2 == 0 ? -P + .08f : P - .08f, z = i < 2 ? -P + .08f : P - .08f; n.Box(new Vector3(x - .07f, yp, z - .07f), new Vector3(x + .07f, yp + .95f, z + .07f), KC.PuitTume, KC.PuitTume, false); }
            n.Box(new Vector3(-P, yp + .85f, P - .12f), new Vector3(P, yp + .95f, P), KC.Puit, KC.Puit, false);
            n.Box(new Vector3(-P, yp + .85f, -P), new Vector3(-P + .12f, yp + .95f, P), KC.Puit, KC.Puit, false); n.Box(new Vector3(P - .12f, yp + .85f, -P), new Vector3(P, yp + .95f, P), KC.Puit, KC.Puit, false);
            n.Box(new Vector3(-P, yp + .85f, -P), new Vector3(-.55f, yp + .95f, -P + .12f), KC.Puit, KC.Puit, false); n.Box(new Vector3(.55f, yp + .85f, -P), new Vector3(P, yp + .95f, -P + .12f), KC.Puit, KC.Puit, false);
            n.Box(new Vector3(-1.25f, yp, -.7f), new Vector3(1.25f, yp + 2.1f, 1.5f), KC.Puit, KC.Puit, false);
            Gable(n, 0, .4f, 2.5f, 2.2f, yp + 2.1f, 1.25f, .35f, KC.PuitTume, KC.Puit, true);
            Win(n, new Vector3(-.3f, yp + .95f, -.73f), Vector3.back, .75f, 1.75f, KC.Uks); Win(n, new Vector3(.7f, yp + 1.3f, -.73f), Vector3.back, .45f, .5f, KC.Aken); Win(n, new Vector3(1.28f, yp + 1.2f, .4f), Vector3.right, .55f, .6f, KC.Aken);
            n.Glass(new Vector3(-1.05f, yp + 1.5f, -.98f), new Vector3(-.8f, yp + 1.85f, -.75f));
            n.Ball(new Vector3(0, yp + 4.6f, .4f), new Vector3(3f, 2.2f, 3f), 10, KC.Leht); n.Ball(new Vector3(1.7f, yp + 3.5f, -.6f), new Vector3(1.7f, 1.3f, 1.5f), 8, KC.Leht); n.Ball(new Vector3(-1.8f, yp + 3.7f, 1f), new Vector3(1.6f, 1.3f, 1.6f), 8, KC.LehtTume);
            // redel platvormi avause juurde
            for (int i = -1; i <= 1; i += 2) Beam(n, new Vector3(i * .32f, y0 - .1f, -P - .9f), new Vector3(i * .32f, yp + .3f, -P - .05f), .08f, KC.Puit);
            for (int k = 1; k < 10; k++) { float t = k / 10f; var c = Vector3.Lerp(new Vector3(0, y0 - .1f, -P - .9f), new Vector3(0, yp + .3f, -P - .05f), t); n.Box(c + new Vector3(-.32f, -.03f, -.03f), c + new Vector3(.32f, .03f, .03f), KC.Puit, KC.Puit, false); }
            f.Cyl(new Vector3(0, lo, .2f), .7f, yp - lo, 5, KC.Koor, KC.Koor); f.Box(new Vector3(-P, yp - .25f, -P), new Vector3(P, yp + 2.6f, P), KC.PuitTume, KC.Puit, false); f.Ball(new Vector3(0, yp + 4.4f, .4f), new Vector3(3f, 2.2f, 3f), 6, KC.Leht);
        }
        // 26 seenemaja: kreemjas tüvi-sein, punane täppidega kübar, ümar uks, korsten, väike aed ees
        void B_Mushroom(KB n, KB f, float lo, float hi, int s)
        {
            for (int st = 0; st < STAGES; st++) MushStage(n, st, lo, hi, s);
            float y0 = hi + .15f, yc = y0 + 2.75f;
            f.Cyl(new Vector3(0, lo, 0), 1.8f, yc - lo, 6, KC.Aar, KC.Aar); Dome(f, new Vector3(0, yc, 0), new Vector3(3.3f, 2.2f, 3.3f), 6, KC.Seen);
        }
        /// seenemaja 5 osas: 0 tüvi-sein, 1 uks + aknad + aste, 2 kübara alune, 3 punane täpiline kübar, 4 korsten + aed + põõsad
        public static void MushStage(KB n, int st, float lo, float hi, int s)
        {
            float y0 = hi + .15f, yc = y0 + 2.75f; const int SEG = 14; float ap = 1.95f * Mathf.Cos(Mathf.PI / SEG);
            if (st == 0) Taper(n, new Vector3(0, lo - .4f, 0), 2.05f, 1.75f, yc + .3f - lo + .4f, SEG, KC.Aar, 0);
            if (st == 3) Dome(n, new Vector3(0, yc, 0), new Vector3(3.3f, 2.2f, 3.3f), 16, KC.Seen);
            if (st == 2) for (int i = 0; i < 16; i++)
            {   // kübara alune (kreemjad lehekesed)
                float a0 = i * Mathf.PI * 2 / 16, a1 = (i + 1) * Mathf.PI * 2 / 16; TriOut(n, new Vector3(0, yc + .35f, 0), new Vector3(Mathf.Cos(a0) * 3.3f, yc, Mathf.Sin(a0) * 3.3f), new Vector3(Mathf.Cos(a1) * 3.3f, yc, Mathf.Sin(a1) * 3.3f), Vector3.down, KC.Aar);
            }
            if (st == 1)
            {
            Win(n, new Vector3(0, y0 + 1f, -ap - .05f), Vector3.back, 1f, 2f, KC.Uks);
            for (int i = 0; i < 6; i++) { float a0 = i * Mathf.PI / 6, a1 = (i + 1) * Mathf.PI / 6; var c = new Vector3(0, y0 + 2f, -ap - .05f); TriOut(n, c, c + new Vector3(Mathf.Cos(a0) * .5f, Mathf.Sin(a0) * .5f, 0), c + new Vector3(Mathf.Cos(a1) * .5f, Mathf.Sin(a1) * .5f, 0), Vector3.back, KC.Uks); }
            n.Box(new Vector3(-.8f, y0 - .6f, -ap - .85f), new Vector3(.8f, y0, -ap), KC.Aste, KC.Kalju, false);
            for (int i = -1; i <= 1; i += 2) { float a = 1.5f * Mathf.PI + i * 2 * 2 * Mathf.PI / SEG; var dv = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Win(n, dv * (1.86f * Mathf.Cos(Mathf.PI / SEG) + .05f) + Vector3.up * (y0 + 1.45f), dv, .6f, .6f, KC.Aken); }
            }
            if (st != 4) return;
            n.Box(new Vector3(.9f, yc + 1.2f, .5f), new Vector3(1.45f, yc + 2.9f, 1.05f), KC.Must, KC.Kivisein, false);
            for (int i = 0; i < 9; i++)
            {   // väike aed ukse ümber (vahe ees)
                float a = 1.5f * Mathf.PI + (i - 4) * .27f; if (Mathf.Abs(i - 4) < 1) continue; var p = new Vector3(Mathf.Cos(a) * 3.35f, y0 - .15f, Mathf.Sin(a) * 3.35f);
                n.Box(p + new Vector3(-.07f, 0, -.07f), p + new Vector3(.07f, .8f, .07f), KC.PuitTume, KC.PuitTume, false);
                float a2 = a + .27f; if (i < 8 && Mathf.Abs(i + 1 - 4) >= 1) { var p2 = new Vector3(Mathf.Cos(a2) * 3.35f, y0 - .15f, Mathf.Sin(a2) * 3.35f); Beam(n, p + Vector3.up * .55f, p2 + Vector3.up * .55f, .06f, KC.Puit); }
            }
            for (int i = 0; i < 6; i++) { float a = i * 1.05f + .3f; if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270)) < 25) continue; n.Ball(new Vector3(Mathf.Cos(a) * 2.3f, y0 + .15f, Mathf.Sin(a) * 2.3f), new Vector3(.45f, .38f, .45f), 6, i % 2 == 0 ? KC.Poosas : KC.Lill); }
        
        }
        // 27 töökoda: kivijalg, laudseinad, punane katus, suur kahepoolne uks, kraana katusel klotsiga, värviliste klotside virnad
        void B_Workshop(KB n, KB f, float w, float d, float lo, float hi, int s)
        {
            float bw = w - 1.9f, ox = -.95f, y0 = hi + .3f, wh = 3.4f, yE = y0 + wh;
            n.Box(new Vector3(ox - bw / 2 - .15f, lo - .5f, -d / 2 - .15f), new Vector3(ox + bw / 2 + .15f, y0, d / 2 + .15f), KC.Kivisein, KC.Kivisein, false);
            n.Box(new Vector3(ox - bw / 2, y0, -d / 2), new Vector3(ox + bw / 2, yE, d / 2), KC.Puit, KC.Puit, false);
            for (int i = 0; i < 4; i++) { float x = ox + (i % 2 == 0 ? -bw / 2 : bw / 2), z = i < 2 ? -d / 2 : d / 2; n.Box(new Vector3(x - .16f, y0, z - .16f), new Vector3(x + .16f, yE, z + .16f), KC.PuitTume, KC.PuitTume, false); }
            Win(n, new Vector3(ox, y0 + 1.3f, -d / 2 - .04f), Vector3.back, 2.4f, 2.6f, KC.Uks); n.Box(new Vector3(ox - .03f, y0, -d / 2 - .07f), new Vector3(ox + .03f, y0 + 2.6f, -d / 2), KC.Must, KC.Must, false);
            n.Box(new Vector3(ox - 1.4f, y0 + 2.6f, -d / 2 - .1f), new Vector3(ox + 1.4f, y0 + 2.8f, -d / 2), KC.PuitTume, KC.PuitTume, false);
            n.Box(new Vector3(ox - 1.2f, y0 - .5f, -d / 2 - 1.2f), new Vector3(ox + 1.2f, y0, -d / 2), KC.Aste, KC.Kivisein, false);
            Win(n, new Vector3(ox - bw / 2 - .04f, y0 + 1.6f, 0), Vector3.left, .9f, 1f, KC.Aken); Win(n, new Vector3(ox + bw / 2 + .04f, y0 + 1.6f, .6f), Vector3.right, .9f, 1f, KC.Aken);
            Gable(n, ox, 0, bw, d, yE, 2.1f, .4f, KC.Katus0, KC.Puit, true); Win(n, new Vector3(ox - bw / 2 - .02f, yE + .8f, 0), Vector3.left, .6f, .6f, KC.Aken);
            // kraana: mast katuse taga paremal, nool üle ukse, konks klotsiga
            var mb = new Vector3(ox + bw * .3f, yE + .6f, d * .22f); n.Box(mb + new Vector3(-.17f, -.6f, -.17f), mb + new Vector3(.17f, 3.6f, .17f), KC.Metall, KC.Metall, false);
            var tip = new Vector3(ox - bw * .45f, yE + 4f, -d / 2 - .6f); Beam(n, mb + Vector3.up * 3.4f, tip, .2f, KC.Metall); Beam(n, mb + Vector3.up * 3.4f, mb + new Vector3(1.4f, 3.1f, .6f), .2f, KC.Metall);
            n.Box(mb + new Vector3(1.1f, 2.6f, .3f), mb + new Vector3(1.7f, 3.1f, .9f), KC.Kivisein, KC.Kivisein, false); Beam(n, mb + Vector3.up * 3.6f, (mb + tip) * .5f + Vector3.up * .3f, .06f, KC.Metall);
            Beam(n, tip, tip + Vector3.down * 1.7f, .03f, KC.Must); n.Box(tip + new Vector3(-.32f, -2.35f, -.32f), tip + new Vector3(.32f, -1.71f, .32f), KC.KlotsSin, KC.KlotsSin, false);
            // klotsivirnad paremal ees
            var bc = new[] { KC.KlotsPun, KC.KlotsSin, KC.KlotsRoh, KC.KlotsKol }; float bx = ox + bw / 2 + .35f;
            for (int st = 0; st < 3; st++)
            {
                int hgt = 4 - st; float cx = bx + .45f + (st % 2) * .5f, cz = -d / 2 + .45f + st * 1.2f;
                for (int k = 0; k < hgt; k++) { var col = bc[(st + k * 3) % 4]; float yy = lo + k * .55f + (k == 0 ? -.05f : 0), jit = (k % 2 == 0 ? .06f : -.06f); n.Box(new Vector3(cx - .27f + jit, yy, cz - .27f), new Vector3(cx + .27f + jit, yy + .55f, cz + .27f), col, col, false); }
            }
            n.Box(new Vector3(bx + .1f, lo, -d / 2 - .9f), new Vector3(bx + .65f, lo + .55f, -d / 2 - .35f), KC.KlotsKol, KC.KlotsKol, false); n.Box(new Vector3(bx + .8f, lo, -d / 2 - .75f), new Vector3(bx + 1.35f, lo + .55f, -d / 2 - .2f), KC.KlotsPun, KC.KlotsPun, false);
            n.Box(new Vector3(ox - bw / 2 - 1f, lo, -d / 2 + .3f), new Vector3(ox - bw / 2 - .2f, lo + .6f, -d / 2 + 1.4f), KC.Puit, KC.PuitTume, false); // tööpink
            f.Box(new Vector3(ox - bw / 2, lo, -d / 2), new Vector3(ox + bw / 2, yE + 1.2f, d / 2), KC.Katus0, KC.Puit, false); f.Box(mb + new Vector3(-.2f, -.6f, -.2f), mb + new Vector3(.2f, 3.6f, .2f), KC.Metall, KC.Metall, false);
        }
    }
}
