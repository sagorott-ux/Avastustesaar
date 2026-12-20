// O-264 Sadamalinn: vana kaluriküla Otti Gemini piltide järgi (klotsisaar/saar_ideed/lohesaar_gemini/v2_*.jpg).
// Iga hoone oma kuju ja suurusega (viltune kõrge maja, kivitorn, võõrastemaja, murukatusega hütt, vaiadel maja, kaljumaja,
// paadikuur, pagarikoda, kellatorn, majakas, turulett), looklevad munakivitänavad, sadam kraana ja paatidega.
// Hooned ehitatakse kohalikes koordinaatides (KB.M = asukoht + pööre), esikülg = −z (tänava poole).
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Lohesaar
    {
        public int TownKinds;
        readonly List<Vector2> lanePts = new List<Vector2>();
        readonly HashSet<int> kinds = new HashSet<int>();

        // tänavad: kontrollpunktid (Catmull-Rom), algavad sadamast ja ronivad mööda nõlva üles
        static readonly Vector2[][] LANES = {
            new[] { new Vector2(2, -233), new Vector2(-12, -229), new Vector2(-26, -224), new Vector2(-40, -217), new Vector2(-52, -207) },
            new[] { new Vector2(5, -231), new Vector2(18, -227), new Vector2(29, -218), new Vector2(33, -205), new Vector2(27, -191), new Vector2(18, -183), new Vector2(16, -175) },
            new[] { new Vector2(-6, -209), new Vector2(-16, -199), new Vector2(-29, -192), new Vector2(-39, -180), new Vector2(-47, -167) },
            new[] { new Vector2(33, -205), new Vector2(45, -199), new Vector2(55, -187), new Vector2(59, -173) },
            new[] { new Vector2(-26, -224), new Vector2(-31, -211), new Vector2(-29, -192) },
            new[] { new Vector2(-16, -199), new Vector2(-12, -186), new Vector2(-18, -173), new Vector2(-14, -160) },
        };
        static readonly Vector2 SQUARE = new Vector2(-12, -214);
        // loo kohad jäävad vabaks: krunt, kodu ees, kirst, Beriti algus, liuguri maandumine
        static readonly Vector2[] KEEP = { new Vector2(13, -166), new Vector2(13, -170.4f), new Vector2(4, -201), new Vector2(7, -213), new Vector2(0, -150) };
        static readonly float[] KEEPR = { 8, 5, 4, 4, 7 };

        // ---------- astangud (Otti pildid: küla tõuseb sadamast kiviseintega astmetena) ----------
        // kaared sadama ümber: iga T_ST m järel aste T_R m kõrgemale, kalle T_RW osa astmest (3,2 m: smoothstep'i järseim koht ≈ 0,84 < Walk piir 1,1); serv laineline nurga järgi.
        // T_OFF valitud nii, et loo kohad (algus, Beriti, kirst, krunt, kodu, liuguri maandumine, plats) jäävad astme tasasele osale (≥ 3,8 m kaldest)
        static readonly Vector2 HARB = new Vector2(0, -250);
        const float T_OFF = 30.5f, T_ST = 16, T_R = 1.8f, T_RW = .2f, T_MAX = 5.8f;
        static float TN(float th) { return 2f * Mathf.Sin(3 * th + 1) + 1.2f * Mathf.Sin(7 * th + 2); }
        static float TU(float x, float z) { float dx = x - HARB.x, dz = z - HARB.y; return Mathf.Clamp((Mathf.Sqrt(dx * dx + dz * dz) + TN(Mathf.Atan2(dx, dz)) - T_OFF) / T_ST, 0, T_MAX); }
        /// astmeline linnapind (Lohesaar.HRaw segab selle linna alal maastikuga)
        static float Terr(float x, float z)
        {
            float u = TU(x, z); int k = Mathf.FloorToInt(u); float t = Mathf.Clamp01((u - k - (1 - T_RW)) / T_RW); return 2.2f + T_R * (k + t * t * (3 - 2 * t));
        }
        static float TMask(float x, float z) { return Mathf.Clamp01(G(x, z, 60, 0, -205) * 1.8f) * Land(x, z); }
        /// astme kaldel (± varu) – sinna ei panda maju ega puid
        static bool OnRamp(float x, float z, float pad)
        {
            if (TMask(x, z) < .25f) return false; float u = TU(x, z); if (u <= 0 || u >= T_MAX - .01f) return false; float f = u - Mathf.Floor(u); return f > 1 - T_RW - pad / T_ST || f < pad / T_ST * .5f && u > 1;
        }
        /// tugimüürid astmete servas (kivisein, ülal rinnatis); tänavate ja ringtee kohal vahe
        void Walls()
        {
            for (int k = 0; k < Mathf.FloorToInt(T_MAX); k++)
            {
                float uM = k + 1 - T_RW * .5f; Vector2 prev = Vector2.zero; bool hasPrev = false;
                for (float th = -1.7f; th <= 1.7f; th += .02f)
                {
                    float d = T_OFF + T_ST * uM - TN(th); var p = HARB + new Vector2(Mathf.Sin(th), Mathf.Cos(th)) * d;
                    if (!hasPrev) { prev = p; hasPrev = true; continue; }
                    if ((p - prev).magnitude < 2f) continue;
                    var a = prev; var b = p; prev = p; var m = (a + b) * .5f;
                    if (TMask(m.x, m.y) < .8f || H(m.x, m.y) < 1.6f) continue;
                    float ld; NearestLane(m, out ld); if (ld < 2.6f || RoadDist(m.x, m.y) < 3f || InKeep(m.x, m.y, 1)) continue;
                    var nk = Near(m.x, m.y); var fk = Far(m.x, m.y); if (nk == null) continue;
                    var dn = (HARB - m).normalized * .7f; var n3 = new Vector3(dn.x, 0, dn.y).normalized;
                    float yl = 2.2f + T_R * k - .5f, yu = 2.2f + T_R * (k + 1), yt = yu + .55f;
                    Vector3 A0 = new Vector3(a.x + dn.x, yl, a.y + dn.y), B0 = new Vector3(b.x + dn.x, yl, b.y + dn.y), A1 = new Vector3(a.x - dn.x, yl, a.y - dn.y), B1 = new Vector3(b.x - dn.x, yl, b.y - dn.y);
                    Vector3 At = new Vector3(A0.x, yt, A0.z), Bt = new Vector3(B0.x, yt, B0.z), Ai = new Vector3(A1.x, yt, A1.z), Bi = new Vector3(B1.x, yt, B1.z);
                    QuadOut(nk, A0, B0, Bt, At, n3, KC.Kivisein, 2f); QuadOut(nk, A1, B1, Bi, Ai, -n3, KC.Kivisein, 2f); QuadOut(nk, At, Bt, Bi, Ai, Vector3.up, KC.Kivisein, -1);
                    var sd = new Vector3(b.x - a.x, 0, b.y - a.y);
                    QuadOut(nk, A0, At, Ai, A1, -sd, KC.Kivisein, -1); QuadOut(nk, B0, Bt, Bi, B1, sd, KC.Kivisein, -1);
                    if (fk != null) QuadOut(fk, A0, B0, Bt, At, n3, KC.Kivisein, -1);
                    float ax = Mathf.Abs(dn.x) + .15f, az = Mathf.Abs(dn.y) + .15f; float x0 = Mathf.Min(a.x, b.x) - ax, x1 = Mathf.Max(a.x, b.x) + ax, z0 = Mathf.Min(a.y, b.y) - az, z1 = Mathf.Max(a.y, b.y) + az;
                    block.Add(new Rect(x0, z0, x1 - x0, z1 - z0)); WallSegs++;
                }
            }
        }
        public int WallSegs;

        void Linn()
        {
            foreach (var L in LANES) Smooth(L, lanePts);
            Lanes();
            Walls();
            Harbor();
            int s = 0;
            // erilised hooned linna keskel
            if (KitOut != null && !Env.Hide("kirik")) { bool ok = false; foreach (var c in new[] { new Vector2(20, -12), new Vector2(-30, -14), new Vector2(16, 18), new Vector2(-26, 20) }) { ok = Special(28, SQUARE.x + c.x, SQUARE.y + c.y, 7.5f, 20f, s); if (ok) break; } s++; Debug.Log("[K] kirik: " + (ok ? "jah" : "kohta pole")); } /* 29.11 Ott: „lisa erinevaid hoonetüüpe“ */
            Special(9, SQUARE.x - 2, SQUARE.y + 8, 3.4f, 3.4f, s++);     // kellatorn platsi ääres
            Special(3, SQUARE.x - 14, SQUARE.y + 4, 10f, 6.4f, s++);     // võõrastemaja
            Special(8, SQUARE.x + 2, SQUARE.y + 20, 6.4f, 5.2f, s++);    // pagarikoda
            Special(11, SQUARE.x - 4, SQUARE.y - 6, 2.8f, 1.8f, s++);    // turulett
            Special(11, SQUARE.x + 4, SQUARE.y - 7, 2.8f, 1.8f, s++);
            // tänavate ääres mõlemal pool tihe majarida (iga maja oma kuju), pea-tänav = ringtee linnas
            var main = new List<Vector2>(); Line(main, new Vector2(0, -150), new Vector2(0, -218)); Line(main, new Vector2(0, -218), new Vector2(-60, -200));
            Row(main, 0, 3.6f);
            int li = 1; foreach (var L in LANES) { var pts = new List<Vector2>(); Smooth(L, pts); Row(pts, li++, 2.7f); }
            // astmete serval majarida, esikülg mere poole (nagu Otti pildil merelt); rida 0 astme esiservas, rida 1 järgmise astme müüri all
            for (int row = 0; row < 2; row++) for (int k = 0; k < Mathf.FloorToInt(T_MAX); k++)
            {
                int n = 0; float th = -1.6f + row * .05f;
                while (th < 1.6f)
                {
                    int kind = PICK[(k * 5 + n * 3 + 2) % PICK.Length]; int s2 = 20000 + row * 1000 + k * 200 + n; float w, d; Size(kind, s2, out w, out d);
                    float along = kind == 2 ? 2 * w + 5.2f : w, deep = kind == 2 ? 2 * w + 1.4f : d;
                    float r = row == 0 ? T_OFF + T_ST * (k + 1) - TN(th) + 1.6f + deep * .5f : T_OFF + T_ST * (k + 2 - T_RW) - TN(th) - 1.1f - deep * .5f; var c = HARB + new Vector2(Mathf.Sin(th), Mathf.Cos(th)) * r;
                    if (TMask(c.x, c.y) > .6f && Building(kind, c.x, c.y, HARB, w, d, s2)) { th += (along + 1.2f + U.Hash(s2, 4, 917) * 1.5f) / r; n++; }
                    else th += 1.5f / r;
                }
            }
            // teine rida: majad tänavate taga, esikülg lähima tänava poole
            for (int k = 0; k < 700; k++)
            {
                float x = -68 + U.Hash(k, 1, 921) * 136, z = -240 + U.Hash(k, 2, 921) * 86; var p = new Vector2(x, z);
                float ld; var lp = NearestLane(p, out ld); if (ld < 4.5f || ld > 18) continue;
                int kind = new[] { 12, 1, 4, 12, 2, 6, 12, 4 }[k % 8]; float w, d; Size(kind, k * 31, out w, out d);
                Building(kind, x, z, lp, w, d, 50000 + k);
            }
            // puud ja põõsad majade vahel
            for (int k = 0; k < 200; k++)
            {
                float x = -68 + U.Hash(k, 3, 931) * 136, z = -242 + U.Hash(k, 4, 931) * 90; float ld; NearestLane(new Vector2(x, z), out ld);
                if (ld < 2.6f || H(x, z) < 1.2f || !Free(x, z, 1.2f) || InKeep(x, z, 1.6f) || OnRamp(x, z, 1f)) continue;
                if (k % 3 == 0) Tree(x, z, .75f + U.Hash(k, 5, 931) * .4f, k % 2 == 0 ? KC.LehtRoosa : KC.Leht);
                else if (KitOut != null) KitOut.Add(new KeyValuePair<string, Matrix4x4>("Bush_Common_Flowers", Matrix4x4.TRS(new Vector3(x, H(x, z), z), Quaternion.Euler(0, k * 47, 0), Vector3.one * (.9f + (k % 3) * .15f)))); // O-269 põõsas mudelist
                else { var n = Near(x, z); if (n != null) n.Ball(new Vector3(x, H(x, z) + .35f, z), new Vector3(.9f, .7f, .9f), 6, k % 4 == 1 ? KC.PoosasRoosa : KC.Poosas); }
            }
            Bunting();
            TownKinds = kinds.Count;
        }

        // ---------- tänavad ----------
        static void Smooth(Vector2[] c, List<Vector2> outp)
        {
            for (int i = 0; i + 1 < c.Length; i++)
            {
                var p0 = c[Mathf.Max(0, i - 1)]; var p1 = c[i]; var p2 = c[i + 1]; var p3 = c[Mathf.Min(c.Length - 1, i + 2)];
                int n = Mathf.Max(2, Mathf.CeilToInt((p2 - p1).magnitude / 1.5f));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                    outp.Add(.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                }
            }
            outp.Add(c[c.Length - 1]);
        }
        static void Line(List<Vector2> o, Vector2 a, Vector2 b)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1.5f)); for (int k = 0; k <= n; k++) o.Add(a + (b - a) * (k / (float)n));
        }
        static readonly int[] PICK = { 1, 12, 4, 12, 1, 2, 12, 4, 1, 12, 6, 12, 4, 1, 12, 2 };
        /// tänava mõlemale küljele majad üksteise kõrvale (vahe ~1–2 m), esikülg tänava poole
        void Row(List<Vector2> pts, int li, float off)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float run = 0, next = 1.5f + U.Hash(li, side + 5, 911) * 3; int n = 0;
                for (int i = 1; i < pts.Count; i++)
                {
                    run += (pts[i] - pts[i - 1]).magnitude; if (run < next) continue;
                    var t = (pts[i] - pts[Mathf.Max(0, i - 2)]).normalized; var nrm = new Vector2(-t.y, t.x) * side;
                    int kind = PICK[(li * 7 + n * 3 + (side > 0 ? 1 : 0)) % PICK.Length]; float w, d; int s = li * 1000 + i * 2 + (side > 0 ? 1 : 0); Size(kind, s, out w, out d);
                    float along = kind == 2 ? 2 * w + 5.2f : w, deep = kind == 2 ? 2 * w + 1.4f : d;
                    var c = pts[i] + nrm * (off + deep * .5f);
                    if (Building(kind, c.x, c.y, pts[i], w, d, s)) { next = run + along * .5f + 1f + U.Hash(s, 3, 917) * 1.6f; n++; continue; }
                    Size(12, s + 1, out w, out d); w *= .8f; d *= .85f; c = pts[i] + nrm * (off + d * .5f);
                    if (Building(12, c.x, c.y, pts[i], w, d, s + 1)) { next = run + w * .5f + 1f; n++; continue; }
                    c = pts[i] + nrm * (off + 1.6f);
                    if (Building(s % 3 == 0 ? 4 : 12, c.x, c.y, pts[i], 3.4f, 3.2f, s + 3)) { next = run + 2.6f; n++; } else next = run + 1.5f;
                }
            }
        }
        Vector2 NearestLane(Vector2 p, out float dist)
        {
            float best = 1e9f; var bp = p; foreach (var q in lanePts) { float d = (q - p).sqrMagnitude; if (d < best) { best = d; bp = q; } }
            dist = Mathf.Sqrt(best); return bp;
        }
        void Lanes()
        {
            foreach (var L in LANES)
            {
                var pts = new List<Vector2>(); Smooth(L, pts); var run = new List<Vector2>(); int li = System.Array.IndexOf(LANES, L);
                System.Action Flush = () => { if (run.Count > 1) Lint(Resample(run, 1.1f), 2.25f, 6, .14f + li * .004f, 2f, true, 40 + li, true); run.Clear(); }; // 27.11 hajuva servaga (oli kandiline nelinurk)
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    var a = pts[i]; var b = pts[i + 1]; if (H(a.x, a.y) < .9f || H(b.x, b.y) < .9f) { Flush(); continue; }
                    var ta = (pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized; var tb = (pts[Mathf.Min(pts.Count - 1, i + 2)] - pts[i]).normalized;
                    var na = new Vector2(-ta.y, ta.x) * 1.6f; var nb = new Vector2(-tb.y, tb.x) * 1.6f;
                    var nk = Near(a.x, a.y); if (nk == null) continue;
                    if (OnRamp(a.x, a.y, .3f) || OnRamp(b.x, b.y, .3f) || Mathf.Abs(H(a.x, a.y) - H(b.x, b.y)) > .5f) { Flush(); Stairs(nk, a, b, na, nb); }
                    else if (LinnLint) { if (run.Count == 0) run.Add(a); run.Add(b); }
                    else QuadOut(nk, On3(a - na), On3(a + na), On3(b + nb), On3(b - nb), Vector3.up, KC.Tanav, 2f);
                    // laternad iga ~14 m järel
                    if (i % 9 == 4) Lantern(a + na * 1.25f);
                    if (KitOut != null && i % 11 == 8 && !Env.Hide("tanavaasjad")) { var q = a - na * 1.25f; if (Open(q)) { float y = H(q.x, q.y); var tf = new Vector3(ta.x, 0, ta.y); float yaw0 = Mathf.Atan2(tf.x, tf.z) * Mathf.Rad2Deg; int v = (i / 11 + li) % 4; if (v == 0) { K("barrel_03", Matrix4x4.TRS(new Vector3(q.x, y, q.y), Quaternion.Euler(0, yaw0, 0), Vector3.one * 1.5f)); K("barrel_03", Matrix4x4.TRS(new Vector3(q.x, y, q.y) + tf * .95f, Quaternion.Euler(0, yaw0 + 50, 0), Vector3.one * 1.5f)); } else if (v == 1) K("Barrel_Apples", Matrix4x4.TRS(new Vector3(q.x, y, q.y), Quaternion.Euler(0, yaw0, 0), Vector3.one * 1.5f)); else if (v == 2) { K("wooden_crate_01", Matrix4x4.TRS(new Vector3(q.x, y, q.y), Quaternion.Euler(0, yaw0, 0), Vector3.one * 1.5f)); K("wicker_basket_01", Matrix4x4.TRS(new Vector3(q.x, y + .5f, q.y), Quaternion.Euler(0, yaw0 + 20, 0), Vector3.one * 1.6f)); } else K("potted_plant_02", Matrix4x4.TRS(new Vector3(q.x, y, q.y), Quaternion.Euler(0, yaw0, 0), Vector3.one * 2f)); } } /* 28.11 tänavaasjad */
                }
                Flush();
            }
        }
        /// trepp astme kohal: 4 astet (pealis + püstine), kõnnipind jääb maapinna kaldeks
        static void Stairs(KB nk, Vector2 a, Vector2 b, Vector2 na, Vector2 nb)
        {
            const int N = 4; float yPrev = H(a.x, a.y) + .1f; var dir = new Vector3(b.x - a.x, 0, b.y - a.y);
            for (int i = 0; i < N; i++)
            {
                float t0 = i / (float)N, t1 = (i + 1) / (float)N; var p0 = Vector2.Lerp(a, b, t0); var p1 = Vector2.Lerp(a, b, t1); var n0 = Vector2.Lerp(na, nb, t0); var n1 = Vector2.Lerp(na, nb, t1);
                float y = H(Vector2.Lerp(a, b, (t0 + t1) * .5f).x, Vector2.Lerp(a, b, (t0 + t1) * .5f).y) + .12f;
                Vector3 l0 = new Vector3(p0.x - n0.x, y, p0.y - n0.y), r0 = new Vector3(p0.x + n0.x, y, p0.y + n0.y), r1 = new Vector3(p1.x + n1.x, y, p1.y + n1.y), l1 = new Vector3(p1.x - n1.x, y, p1.y - n1.y);
                QuadOut(nk, l0, r0, r1, l1, Vector3.up, KC.Tanav, -1);
                if (Mathf.Abs(y - yPrev) > .02f) { var lo = Mathf.Min(y, yPrev); var hi = Mathf.Max(y, yPrev); QuadOut(nk, new Vector3(l0.x, lo, l0.z), new Vector3(r0.x, lo, r0.z), new Vector3(r0.x, hi, r0.z), new Vector3(l0.x, hi, l0.z), y > yPrev ? -dir : dir, KC.Kivisein, -1); }
                yPrev = y;
            }
        }
        static Vector3 On3(Vector2 p) { return new Vector3(p.x, H(p.x, p.y) + .1f, p.y); }
        void Lantern(Vector2 p)
        {
            if (!Free(p.x, p.y, .3f)) return; var nk = Near(p.x, p.y); if (nk == null) return; float y = H(p.x, p.y) - .1f;
            if (!Env.Hide("uuslatern")) { /* 29.11 Ott: „selliseid laternaposte nagu piltidel“ (TikToki klipp): kõrge hall post, ümar kübar, helendav alune */ nk.Cyl(new Vector3(p.x, y, p.y), .16f, .45f, 8, KC.Metall, KC.Metall); nk.Cyl(new Vector3(p.x, y, p.y), .08f, 5.2f, 8, KC.Metall, KC.Metall); nk.Cyl(new Vector3(p.x, y + 5.2f, p.y), .5f, .16f, 10, KC.Metall, KC.Metall); nk.Ball(new Vector3(p.x, y + 5.19f, p.y), new Vector3(.4f, .07f, .4f), 10, KC.Vaht); LoheElu.Laternad.Add(new Vector3(p.x, y + 4.8f, p.y)); return; }
            nk.Cyl(new Vector3(p.x, y, p.y), .07f, 2.7f, 5, KC.Metall, KC.Metall);
            nk.Box(new Vector3(p.x - .18f, y + 2.7f, p.y - .18f), new Vector3(p.x + .18f, y + 3.1f, p.y + .18f), KC.LillKollane, KC.LillKollane, false); LoheElu.Laternad.Add(new Vector3(p.x, y + 2.9f, p.y)); /* 29.11 öövalgus */ // mitte Glass: helendav alammaterjal = +1 kutse tüki kohta
            Cone(nk, new Vector3(p.x, y + 3.1f, p.y), .3f, .35f, 4, KC.Metall, Mathf.PI / 4);
        }

        /// lipuvanikud üle tänava (Otti krundipilt: värvilised lipud ja laternad); postid ainult vabas kohas
        void Bunting()
        {
            int li = 0; var cols = new[] { KC.Lill, KC.LillKollane, KC.Katus1, KC.Katus2, KC.Katus0 };
            foreach (var L in LANES)
            {
                var pts = new List<Vector2>(); Smooth(L, pts);
                for (int i = 6 + li * 2; i + 1 < pts.Count; i += 11)
                {
                    var t = (pts[i + 1] - pts[i]).normalized; var nr = new Vector2(-t.y, t.x) * 2.3f; var a = pts[i] + nr; var b = pts[i] - nr;
                    if (H(a.x, a.y) < 1.5f || H(b.x, b.y) < 1.5f || !Open(a) || !Open(b)) continue;
                    var nk = Near(pts[i].x, pts[i].y); if (nk == null) continue; float ya = H(a.x, a.y) - .1f, yb = H(b.x, b.y) - .1f;
                    nk.Cyl(new Vector3(a.x, ya, a.y), .07f, 4.3f, 5, KC.PuitTume, KC.PuitTume); nk.Cyl(new Vector3(b.x, yb, b.y), .07f, 4.3f, 5, KC.PuitTume, KC.PuitTume);
                    var A = new Vector3(a.x, ya + 4.2f, a.y); var B = new Vector3(b.x, yb + 4.2f, b.y); var fw = new Vector3(t.x, 0, t.y);
                    const int N = 7;
                    for (int k = 0; k < N; k++)
                    {
                        float u0 = (k + .15f) / N, u1 = (k + .85f) / N, um = (k + .5f) / N;
                        System.Func<float, Vector3> P = u => Vector3.Lerp(A, B, u) + Vector3.down * (4 * u * (1 - u) * .55f);
                        var p0 = P(u0); var p1 = P(u1); var tip = P(um) + Vector3.down * .5f;
                        TriOut(nk, p0, p1, tip, fw, cols[(k + li) % cols.Length]); TriOut(nk, p0, p1, tip, -fw, cols[(k + li) % cols.Length]);
                    }
                    block.Add(new Rect(a.x - .2f, a.y - .2f, .4f, .4f)); block.Add(new Rect(b.x - .2f, b.y - .2f, .4f, .4f));
                }
                li++;
            }
        }
        bool Open(Vector2 p) { foreach (var r in block) if (r.Contains(p)) return false; return true; }

        // ---------- paigutus ----------
        bool InKeep(float x, float z, float r)
        {
            var p = new Vector2(x, z); for (int i = 0; i < KEEP.Length; i++) if ((p - KEEP[i]).magnitude < KEEPR[i] + r) return true; return false;
        }
        static void Size(int kind, int s, out float w, out float d)
        {
            float a = U.Hash(s, 1, 941), b = U.Hash(s, 2, 941);
            switch (kind)
            {
                case 1: w = 3.6f + a * 1.1f; d = 4.2f + b * .9f; break;          // viltune kõrge maja
                case 2: w = 2.3f + a * .6f; d = w; break;                          // kivitorn (w = raadius)
                case 4: w = 4f + a * 1.2f; d = 3.6f + b * .8f; break;             // murukatusega hütt
                case 6: w = 6.4f; d = 5.6f; break;                                 // kaljumaja
                default: w = 4.8f + a * 2.4f; d = 4.4f + b * 1.8f; break;         // linnamaja
            }
        }
        bool Special(int kind, float x, float z, float w, float d, int s)
        {
            // otsi platsi lähedalt vaba koht (spiraal)
            for (int k = 0; k < 40; k++)
            {
                float an = k * 2.4f, r = k * .45f; float px = x + Mathf.Cos(an) * r, pz = z + Mathf.Sin(an) * r;
                float ld; var lp = NearestLane(new Vector2(px, pz), out ld);
                var look = ld < 30 ? lp : SQUARE;
                if (Building(kind, px, pz, look, w, d, 300 + s * 17 + k)) return true;
            }
            return false;
        }
        /// hoone (x, z), esikülg look-punkti poole; false = koht pole vaba
        bool Building(int kind, float x, float z, Vector2 look, float w, float d, int s)
        {
            float fw = kind == 2 ? 2 * w + 5.2f : w, fd = kind == 2 ? 2 * w + 1.4f : d;
            if (kind == 28) { fw = 6 * KS + .4f; fd = 16 * KS + .4f; } else if (KitOut != null && KitLiik(kind)) { int wm, dm; KitMoodulid(kind, w, d, out wm, out dm); fw = wm * 2 * KS + .4f; fd = dm * 2 * KS + .4f; } // O-271: suurendatud komplektimaja vajab rohkem ruumi
            var dir = look - new Vector2(x, z); float yaw = dir.sqrMagnitude > .01f ? Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg : 0;
            yaw += (U.Hash(s, 9, 951) - .5f) * 10;
            float cs = Mathf.Cos(yaw * Mathf.Deg2Rad), sn = Mathf.Sin(yaw * Mathf.Deg2Rad);
            float ex = Mathf.Abs(cs) * fw * .5f + Mathf.Abs(sn) * fd * .5f, ez = Mathf.Abs(sn) * fw * .5f + Mathf.Abs(cs) * fd * .5f;
            if (!Fits(x, z, cs, sn, fw, fd, ex, ez)) return false;
            float gc = H(x, z), lo = 0, hi = 0;
            for (int i = 0; i < 4; i++)
            {
                float lx = (i % 2 == 0 ? -.5f : .5f) * fw, lz = (i < 2 ? -.5f : .5f) * fd; float h = H(x + lx * cs + lz * sn, z - lx * sn + lz * cs) - gc;
                lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
            }
            if (gc + lo < 1.0f || hi - lo > 3.2f) return false;
            var nk = Near(x, z); var fk = Far(x, z); if (nk == null || fk == null) return false;
            var m = Matrix4x4.TRS(new Vector3(x, gc, z), Quaternion.Euler(0, yaw, 0), Vector3.one); nk.M = m; fk.M = m;
            switch (kind)
            {
                case 1: if (KitOut != null) B_Kit(nk, fk, w, d, lo, hi, s, false, 2, 1); else B_Crooked(nk, fk, w, d, lo, hi, s); break;
                case 2: if (KitOut != null && !Env.Hide("kittorn")) B_Kit(nk, fk, 4, 4, lo, hi, s, false, 3, 23); else B_Tower(nk, fk, w, lo, hi, s); break; // 28.11 hallid kivitornid komplektist
                case 3: if (KitOut != null) B_Kit(nk, fk, w, d, lo, hi, s, false, 2, 3); else B_Inn(nk, fk, w, d, lo, hi, s); break;
                case 4: if (KitOut != null) B_Kit(nk, fk, w, d, lo, hi, s, true, 0, 4); else B_Cottage(nk, fk, w, d, lo, hi, s); break;
                case 6: B_Rock(nk, fk, lo, s); break;
                case 8: if (KitOut != null) B_Kit(nk, fk, w, d, lo, hi, s, false, 2, 8); else B_Bakery(nk, fk, w, d, lo, hi, s); break;
                case 9: if (KitOut != null) B_Kit(nk, fk, 4, 4, lo, hi, s, false, 3, 9, true); else B_Clock(nk, fk, lo, hi, s); break;
                case 11: B_Stall(nk, fk, s); break;
                case 28: B_Kirik(nk, fk, lo, hi, s); break;
                case 20: B_Round(nk, fk, w, lo, hi, s); break;      // O-265 Klotsu küla (LoheKyla.cs)
                case 23: if (KitOut != null) B_Kit(nk, fk, 4, 4, lo, hi, s, false, 2, 23); else B_Slim(nk, fk, lo, hi, s); break;
                case 24: if (KitOut != null) B_Kit(nk, fk, w, d, lo, hi, s, true, 0, 24); else B_RoundWin(nk, fk, w, d, lo, hi, s); break;
                case 25: B_TreeHouse(nk, fk, lo, hi, s); break;
                case 26: B_Mushroom(nk, fk, lo, hi, s); break;
                case 27: if (KitOut != null) B_Kit(nk, fk, w, d, lo, hi, s, false, 2, 27); else B_Workshop(nk, fk, w, d, lo, hi, s); break;
                default: if (KitOut != null && KitLiik(kind)) B_Kit(nk, fk, w, d, lo, hi, s, false, 0, kind); else B_Town(nk, fk, w, d, lo, hi, s); break;
            }
            nk.M = Matrix4x4.identity; fk.M = Matrix4x4.identity;
            if (kind != 11) { if (kitTop > 0) blockTop[block.Count] = kitTop; block.Add(new Rect(x - ex - .2f, z - ez - .2f, 2 * ex + .4f, 2 * ez + .4f)); } /* 28.11 kaamera: maja tegelik kõrgus (Solid kuni +16 m saatis kaamera ülaltvaatesse) */
            else block.Add(new Rect(x - 1.2f, z - 1.2f, 2.4f, 2.4f));
            kitTop = 0; Houses++; kinds.Add(kind); return true;
        }

        /// mahub: nurgad ja servad tänavast/ringteest eemal, loo kohad vabad, ei kattu teiste hoonetega (vahe ≥ ~0,9 m)
        bool Fits(float x, float z, float cs, float sn, float fw, float fd, float ex, float ez)
        {
            for (int i = 0; i < 9; i++)
            {
                float lx = (i % 3 - 1) * .5f * fw, lz = (i / 3 - 1) * .5f * fd, px = x + lx * cs + lz * sn, pz = z - lx * sn + lz * cs;
                if (RoadDist(px, pz) < 2.4f || InKeep(px, pz, .6f) || OnRamp(px, pz, .6f)) return false;
                float ld; NearestLane(new Vector2(px, pz), out ld); if (ld < 1.8f) return false;
            }
            var me = new Rect(x - ex - .25f, z - ez - .25f, 2 * ex + .5f, 2 * ez + .5f);
            foreach (var b in block) if (b.Overlaps(me)) return false;
            return true;
        }

        // ---------- ehitusosad (kohalikud koordinaadid) ----------
        static float Hs(int s, int k) { return U.Hash(s, k, 907); }
        // ---------- 26.11 (Ott valis A): komplektimaja (Quaternius Medieval Village MegaKit, CC0): 2 m seinamoodulid, aknad, uks, ümarkivikatus, otsaviilud ----------
        // nk-sse jääb sisse nihutatud lihtne kast + madalam viilkatus (kaugemal kui 70 m näha, lähedal komplekti seinte/katuse taga peidus)
        static int curS, curR; // 28.11 maja seina- ja katusetoon (LohePuud.SEIN/KATUS), 0 = komplekti oma
        static void K(string n, Matrix4x4 m) { if (curS > 0 && (n.StartsWith("Wall_") || n.StartsWith("Overhang_"))) n += "#s" + curS; else if (curR > 0 && (n.StartsWith("Roof_RoundTiles") || n.StartsWith("Roof_Tower") || n.StartsWith("Roof_Dormer"))) n += "#r" + curR; KitOut.Add(new KeyValuePair<string, Matrix4x4>(n, m)); }
        static readonly Dictionary<string, Vector2> KATUS_NIHE = new Dictionary<string, Vector2> { { "Roof_RoundTiles_6x4", new Vector2(0, -2.35f) } };
        /// O-271 (Ott 26.11 „Jah, suurenda majad“): komplektimaja 1,7× (uks 2,35 → 4,0 m), et täiskasvanud tegelased (kuni 3,8) mahuvad; ≤ 2 korrust
        const float KS = 1.25f, KY = 1.65f; // laius 1,25×, kõrgus 1,65× (1,7× kõiges ei mahtunud linna: 97 → 40 maja)
        static bool KitLiik(int kind) { return kind == 9 || kind == 0 || kind == 1 || kind == 3 || kind == 4 || kind == 5 || kind == 7 || kind == 8 || kind == 10 || kind == 12 || kind == 23 || kind == 24 || kind == 27; }
        static void KitMoodulid(int kind, float w, float d, out int wm, out int dm)
        {
            if (kind == 9 || kind == 23 || kind == 24 || kind == 27) { wm = 2; dm = 2; return; } // küla: väiksem (robot 27.11: suurem töökoda sulges raja krundile)
            float k = 2 * KS * .85f; wm = Mathf.Clamp(Mathf.FloorToInt(w / k + .3f), 2, 3); dm = Mathf.Clamp(Mathf.FloorToInt(d / k + .3f), 2, kind == 3 ? 4 : 3);
        }
        /// komplekti kest (seinad, uks, aknad, nurgad, katus) maatriksis M (komplekti ühikud); puit = sõrestikseinad
        void KitKere(Matrix4x4 M, int wm, int dm, int fl, int s, bool brick, bool puit)
        {
            float W = wm * 2, D = dm * 2; const float FH = 3.12f; curS = 0; curR = 0;
            for (int fi = 0; fi < fl; fi++)
            {
                float y = fi * FH; string mat = brick && fi == 0 ? "UnevenBrick" : "Plaster";
                for (int side = 0; side < 4; side++)
                {
                    int cnt = side < 2 ? wm : dm; float L = side < 2 ? W : D;
                    for (int i = 0; i < cnt; i++)
                    {
                        float t = -L / 2 + 1 + 2 * i; Vector3 p; float ry;
                        if (side == 0) { p = new Vector3(t, y, -D / 2); ry = 180; } else if (side == 1) { p = new Vector3(-t, y, D / 2); ry = 0; } else if (side == 2) { p = new Vector3(W / 2, y, t); ry = 90; } else { p = new Vector3(-W / 2, y, -t); ry = -90; }
                        var lm = M * Matrix4x4.TRS(p, Quaternion.Euler(0, ry, 0), Vector3.one); float r = Hs(s * 31 + fi * 7 + side, i);
                        if (fi == 0 && side == 0 && i == (wm - 1) / 2) { K("Wall_" + mat + "_Door_Round", lm); K("Door_1_Round", lm * Matrix4x4.Translate(new Vector3(-.51f, 0, -.05f))); continue; }
                        if (puit && r < .5f) { K("Wall_Plaster_Straight", lm); K("Wall_Plaster_WoodGrid", lm); continue; } /* 27.11: sõrestik üksi oli läbipaistev */
                        if (r < .8f) { K("Wall_" + mat + "_Window_Wide_Flat", lm); K("Window_Wide_Flat1", lm); if (r < .45f) K("WindowShutters_Wide_Flat_Open", lm); }
                        else K("Wall_" + mat + "_Straight", lm);
                    }
                }
                for (int c = 0; c < 4; c++) K("Corner_Exterior_Wood", M * Matrix4x4.TRS(new Vector3(c % 2 == 0 ? -W / 2 : W / 2, y, c < 2 ? -D / 2 : D / 2), Quaternion.Euler(0, c == 0 ? 180 : c == 1 ? 90 : c == 2 ? -90 : 0, 0), Vector3.one));
            }
            float top = fl * FH; K("Roof_RoundTiles_" + (int)W + "x" + (int)D, M * Matrix4x4.Translate(new Vector3(0, top, 0)));
            K("Roof_Front_Brick" + (int)W, M * Matrix4x4.Translate(new Vector3(0, top, D / 2))); K("Roof_Front_Brick" + (int)W, M * Matrix4x4.TRS(new Vector3(0, top, -D / 2), Quaternion.Euler(0, 180, 0), Vector3.one));
        }
        /// 27.11: Beriti kodu (5 klotsi) valmimisel komplektimajaks – sama ilme kui linnas (klotsid jäävad sisse kaugvaateks)
        public void KoduKit(Vector3 c, float yaw, int s)
        {
            var old = KitOut; KitOut = new List<KeyValuePair<string, Matrix4x4>>();
            KitKere(Matrix4x4.TRS(c, Quaternion.Euler(0, yaw, 0), new Vector3(KS, KY, KS)), 2, 2, 1, s, false, true); Kit.AddRange(KitOut); KitOut = old;
        }
        /// proksi kasti aknad (> 38 m, kui komplekti seinad on peidus): samad moodulid kui B_Kit (r < .75 aken, alumine esikülg uks)
        void ProksiAknad(KB n, int wm, int dm, float RW, float RD, float y0, int fl, int s)
        {
            const float FH = 3.12f; float W = wm * 2, D = dm * 2; int doorI = (wm - 1) / 2;
            for (int fi = 0; fi < fl; fi++)
            {
                bool up = fi > 0; bool grid = up && Hs(s, 10 + fi) < .45f; if (grid) continue; float yc = y0 + (fi * FH + 1.75f) * KY;
                for (int side = 0; side < 4; side++)
                {
                    int cnt = side < 2 ? wm : dm; float L = side < 2 ? W : D; float hw = (side < 2 ? RD : RW) / 2 - .57f;
                    for (int i = 0; i < cnt; i++)
                    {
                        float t = (-L / 2 + 1 + 2 * i) * KS; Vector3 c, nn;
                        if (side == 0) { c = new Vector3(t, yc, -hw); nn = Vector3.back; } else if (side == 1) { c = new Vector3(-t, yc, hw); nn = Vector3.forward; } else if (side == 2) { c = new Vector3(hw, yc, t); nn = Vector3.right; } else { c = new Vector3(-hw, yc, -t); nn = Vector3.left; }
                        var sd = Vector3.Cross(Vector3.up, nn).normalized;
                        if (!up && side == 0 && i == doorI) { var b0 = new Vector3(c.x, y0, c.z); QuadOut(n, b0 - sd * .7f, b0 + sd * .7f, b0 + sd * .7f + Vector3.up * 3.6f, b0 - sd * .7f + Vector3.up * 3.6f, nn, KC.Uks, -1); continue; }
                        if (Hs(s * 31 + fi * 7 + side, i) >= .75f) continue;
                        QuadOut(n, c - sd * .55f - Vector3.up * .95f, c + sd * .55f - Vector3.up * .95f, c + sd * .55f + Vector3.up * .95f, c - sd * .55f + Vector3.up * .95f, nn, KC.Aken, -1);
                    }
                }
            }
        }
        /// maja ümber elu: tünnid, kastid, korvid, lillepott, kompostikotid ukse kõrval ja külgedel (komplekt + Kodu2, instantsitud)
        static readonly string[] ASJAD = { "barrel_03", "wooden_crate_01", "Barrel_Apples", "potted_plant_02", "wicker_basket_01", "compost_bags", "FarmCrate_Apple", "Prop_Crate", "wine_barrel_01" };
        void MajaAsjad(Matrix4x4 M, float RW, float RD, int s)
        {
            int n = 2 + Mathf.FloorToInt(Hs(s, 61) * 3);
            for (int i = 0; i < n; i++)
            {
                float side = Hs(s, 62 + i); Vector3 lp; float ry = Hs(s, 70 + i) * 360;
                if (side < .45f) lp = new Vector3((i % 2 == 0 ? -1 : 1) * (1.8f + Hs(s, 80 + i) * (RW / 2 - 1.6f)), 0, -RD / 2 - .7f); // esikülg ukse kõrval (uks keskel ±1,3)
                else if (side < .8f) lp = new Vector3((side < .62f ? -1 : 1) * (RW / 2 + .7f), 0, (Hs(s, 90 + i) - .5f) * (RD - 1.2f));
                else lp = new Vector3((Hs(s, 95 + i) - .5f) * (RW - 1.2f), 0, RD / 2 + .7f);
                var w = M.MultiplyPoint3x4(lp); if (!(Mathf.Abs(w.x) < 1e5f)) continue; w.y = H(w.x, w.z); if (w.y < 1.2f) continue;
                string a = ASJAD[Mathf.FloorToInt(Hs(s, 100 + i) * ASJAD.Length) % ASJAD.Length]; float sc = a.StartsWith("Prop_") ? 1f : 1.5f;
                K(a, Matrix4x4.TRS(w, Quaternion.Euler(0, ry, 0), Vector3.one * sc));
                if (a == "barrel_03" && Hs(s, 110 + i) < .5f) K("barrel_03", Matrix4x4.TRS(w + Quaternion.Euler(0, ry, 0) * new Vector3(1f, 0, .2f), Quaternion.Euler(0, ry + 40, 0), Vector3.one * sc));
            }
        }
        /// 28.11 (Ott: „ilusamaks“): lillepeenrad maja ees ukse kõrval – kiviserv + lilled (komplekt + Kodu2)
        void Peenar(Matrix4x4 M, float RW, float RD, float dx, int s)
        {
            float fz = -RD / 2 - .05f; string[] FL = { "Flower_4_Group", "Flower_3_Group", "Bush_Common_Flowers" };
            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = dx + side * 1.4f, x1 = side < 0 ? -RW / 2 + .3f : RW / 2 - .3f; float len = Mathf.Abs(x1 - x0); if (len < 1.2f) continue; int segs = Mathf.Min(3, Mathf.FloorToInt(len / 2f + .4f)); if (segs < 1) continue;
                for (int i = 0; i < segs; i++)
                {
                    float cx = x0 + side * (1 + i * 2f); if (side * (cx - x1) > .2f) break;
                    var bp = M.MultiplyPoint3x4(new Vector3(cx, 0, fz)); bp.y = H(bp.x, bp.z); var rot = Quaternion.Euler(0, M.rotation.eulerAngles.y + 180, 0);
                    K("Prop_ExteriorBorder_Straight1", Matrix4x4.TRS(bp, rot, Vector3.one));
                    for (int f = 0; f < 2; f++) { var fp = M.MultiplyPoint3x4(new Vector3(cx - .45f + f * .9f, 0, fz - .38f)); fp.y = H(fp.x, fp.z) + .05f; K(FL[Mathf.FloorToInt(Hs(s, 190 + i * 2 + f + side) * FL.Length) % FL.Length], Matrix4x4.TRS(fp, Quaternion.Euler(0, Hs(s, 200 + i + f) * 360, 0), Vector3.one * (.75f + Hs(s, 210 + f) * .3f))); }
                }
            }
        }
        /// 28.11 (Ott: „rohkem detaile“): seinalatern ukse kõrval, lipp/vimpel fassaadil (poodidel alati), kivipink ukse kõrval
        void MajaDetail(Matrix4x4 M, float RW, float RD, float y0, int fl, float dx, int s, int ots)
        {
            var rot = M.rotation; var fwdOut = rot * Vector3.back; float fz = -RD / 2;
            if (Hs(s, 221) < .8f) { float lx = dx + (Hs(s, 222) < .5f ? -1.55f : 1.55f); K("Lantern_Wall", Matrix4x4.TRS(M.MultiplyPoint3x4(new Vector3(lx, y0 + 2.4f, fz - .03f)), Quaternion.LookRotation(fwdOut), Vector3.one * .65f)); }
            if (ots == 1 || Hs(s, 223) < .35f) { float bx = Hs(s, 224) < .5f ? -RW / 2 + .5f : RW / 2 - .5f; float by = y0 + (fl > 1 ? 3.12f * KY + 2.2f : 3.6f); K(Hs(s, 225) < .5f ? "Banner_1" : "Banner_2", Matrix4x4.TRS(M.MultiplyPoint3x4(new Vector3(bx, by, fz - .05f)), rot * Quaternion.Euler(0, 90, 0), Vector3.one * 1.1f)); }
            if (ots == 0 && Hs(s, 226) < .3f) { var n = Near(M.m03, M.m23); if (n != null) { var om = n.M; n.M = M; float bx = dx + (Hs(s, 227) < .5f ? -2.4f : 2.4f); n.Box(new Vector3(bx - .8f, y0 - .1f, fz - .9f), new Vector3(bx + .8f, y0 + .45f, fz - .5f), KC.Puit, KC.PuitTume, false); n.Box(new Vector3(bx - .8f, y0 + .45f, fz - .25f), new Vector3(bx + .8f, y0 + 1f, fz - .15f), KC.Puit, KC.PuitTume, false); n.M = om; } }
        }
        float kitTop; readonly Dictionary<int, float> blockTop = new Dictionary<int, float>();
        static int OtsVali(int s) { float h = Hs(s, 151); return h < .16f ? 1 : h < .26f ? 2 : h < .34f ? 3 : h < .43f ? 4 : h < .49f ? 5 : 0; }
        /// otstarbe tunnused maja ees (maja koordinaadid meetrites, esikülg −z, uks x = dx)
        void Otstarve(KB n, int ots, float RW, float RD, float y0, float top, int s, float dx)
        {
            float fz = -RD / 2; var M = n.M;
            System.Action<string, Vector3, float, float> P = (a, lp, ry, sc) => { var w = M.MultiplyPoint3x4(lp); w.y = Mathf.Max(w.y, H(w.x, w.z)); K(a, Matrix4x4.TRS(w, Quaternion.Euler(0, M.rotation.eulerAngles.y + ry, 0), Vector3.one * sc)); };
            System.Action<KC, KC> Silt = (k1, k2) => { Lohesaar.Beam(n, new Vector3(dx + 1.3f, y0 + 4.3f, fz - .05f), new Vector3(dx + 1.3f, y0 + 4.3f, fz - 1f), .05f, KC.PuitTume); n.Box(new Vector3(dx + 1.27f, y0 + 3.3f, fz - 1f), new Vector3(dx + 1.33f, y0 + 4.2f, fz - .3f), k1, KC.Puit, false); n.Ball(new Vector3(dx + 1.38f, y0 + 3.75f, fz - .65f), new Vector3(.08f, .28f, .28f), 8, k2); n.Ball(new Vector3(dx + 1.22f, y0 + 3.75f, fz - .65f), new Vector3(.08f, .28f, .28f), 8, k2); };
            if (ots == 1)
            {   // pood: triibuline varikatus, silt, kaubad ukse kõrval
                for (int i = 0; i < 6; i++) { float x0 = dx - 1.6f + i * .53f, x1 = x0 + .53f; var kc = i % 2 == 0 ? (Hs(s, 160) < .5f ? KC.Katus0 : KC.Katus1) : KC.Vaht; QuadOut(n, new Vector3(x0, y0 + 3.5f, fz - .05f), new Vector3(x1, y0 + 3.5f, fz - .05f), new Vector3(x1, y0 + 2.9f, fz - 1.4f), new Vector3(x0, y0 + 2.9f, fz - 1.4f), Vector3.up, kc, -1); QuadOut(n, new Vector3(x0, y0 + 2.9f, fz - 1.4f), new Vector3(x1, y0 + 2.9f, fz - 1.4f), new Vector3(x1, y0 + 3.5f, fz - .05f), new Vector3(x0, y0 + 3.5f, fz - .05f), Vector3.down, kc, -1); }
                Silt(KC.Puit, KC.KlotsKol);
                P("FarmCrate_Apple", new Vector3(dx - 1.9f, y0, fz - .8f), 10, 1.5f); P("Barrel_Apples", new Vector3(dx + 1.9f, y0, fz - .7f), 0, 1.5f); P("wicker_basket_01", new Vector3(dx - 1.3f, y0, fz - 1.1f), 30, 1.6f);
            }
            else if (ots == 2)
            {   // pagarikoda: suur kivikorsten paksu suitsuga, leivasilt, jahukotid
                float cx = RW / 2 - .9f, cz = RD / 4; n.Box(new Vector3(cx - .6f, top - 1f, cz - .6f), new Vector3(cx + .6f, top + RW * .55f + 1.4f, cz + .6f), KC.Kivisein, KC.Kivisein, false);
                LoheElu.Korstnad.Add(M.MultiplyPoint3x4(new Vector3(cx, top + RW * .55f + 1.7f, cz))); LoheElu.Korstnad.Add(M.MultiplyPoint3x4(new Vector3(cx, top + RW * .55f + 1.9f, cz)));
                Silt(KC.Puit, KC.Kuld); P("compost_bags", new Vector3(dx + 1.8f, y0, fz - .7f), 20, 1.5f); P("wooden_crate_01", new Vector3(dx - 1.8f, y0, fz - .7f), 0, 1.5f);
            }
            else if (ots == 3)
            {   // sepikoda: kõrvalvarjualune, alasi, helendav ääs
                float sx = RW / 2; for (int i = 0; i < 2; i++) Lohesaar.Beam(n, new Vector3(sx + 2.6f, y0 - .3f, -RD / 2 + .4f + i * (RD - .8f)), new Vector3(sx + 2.6f, y0 + 2.8f, -RD / 2 + .4f + i * (RD - .8f)), .12f, KC.PuitTume);
                QuadOut(n, new Vector3(sx, y0 + 3.6f, -RD / 2), new Vector3(sx, y0 + 3.6f, RD / 2), new Vector3(sx + 2.8f, y0 + 2.8f, RD / 2), new Vector3(sx + 2.8f, y0 + 2.8f, -RD / 2), Vector3.up, KC.Katus5, -1); QuadOut(n, new Vector3(sx + 2.8f, y0 + 2.8f, -RD / 2), new Vector3(sx + 2.8f, y0 + 2.8f, RD / 2), new Vector3(sx, y0 + 3.6f, RD / 2), new Vector3(sx, y0 + 3.6f, -RD / 2), Vector3.down, KC.Katus5, -1);
                n.Box(new Vector3(sx + .5f, y0 - .3f, -.9f), new Vector3(sx + 1.7f, y0 + .9f, .3f), KC.Kivisein, KC.Kivisein, false); n.Box(new Vector3(sx + .7f, y0 + .9f, -.7f), new Vector3(sx + 1.5f, y0 + .95f, .1f), KC.Kuld, KC.Kuld, false); // ääs (hõõguv süsi)
                n.Box(new Vector3(sx + 1.5f, y0 - .3f, .9f), new Vector3(sx + 1.9f, y0 + .5f, 1.2f), KC.PuitTume, KC.PuitTume, false); n.Box(new Vector3(sx + 1.3f, y0 + .5f, .85f), new Vector3(sx + 2.1f, y0 + .75f, 1.25f), KC.Must, KC.Must, false); // alasi
                LoheElu.Korstnad.Add(M.MultiplyPoint3x4(new Vector3(sx + 1.1f, y0 + 1.2f, -.3f))); Silt(KC.Puit, KC.Must); P("barrel_03", new Vector3(sx + 2.2f, y0, -RD / 2 + .6f), 0, 1.5f);
            }
            else if (ots == 4)
            {   // ait: heinapallid, vanker, kastivirn
                for (int i = 0; i < 4; i++) { float bx = -RW / 2 - 1.2f, bz = -1.2f + (i % 2) * 1.3f, by = y0 - .3f + (i / 2) * .85f; n.Box(new Vector3(bx - .6f, by, bz - .55f), new Vector3(bx + .6f, by + .85f, bz + .55f), KC.Oled, KC.Oled, false); }
                P("Prop_Wagon", new Vector3(dx + 3.2f, y0, fz - 2.2f), 70, 1f); P("Prop_Crate", new Vector3(dx - 2f, y0, fz - .8f), 15, 1f); P("Prop_Crate", new Vector3(dx - 2.1f, y0 + 1.1f, fz - .8f), 40, .8f);
            }
            else if (ots == 5)
            {   // tehas: kõrge tellistest korsten paksu suitsuga, kastid
                float cx = RW / 2 + 1.2f, cz = RD / 2 - .8f; n.Cyl(new Vector3(cx, y0 - .5f, cz), 1f, top - y0 + RW * .5f + 7f, 10, KC.Katus0, KC.Katus0); /* KlotsPun oli neoonpunane */ n.Cyl(new Vector3(cx, top + RW * .5f + 6.3f, cz), 1.2f, .5f, 10, KC.Must, KC.Kivisein); /* telliskivipunane (Cyl: esimene = kate, teine = külg) */
                for (int i = 0; i < 3; i++) LoheElu.Korstnad.Add(M.MultiplyPoint3x4(new Vector3(cx, top + RW * .5f + 7.2f + i * .3f, cz)));
                P("Prop_Crate", new Vector3(dx - 2f, y0, fz - .8f), 0, 1f); P("Prop_Crate", new Vector3(dx - 2.9f, y0, fz - .9f), 25, 1f); P("barrel_03", new Vector3(dx + 2f, y0, fz - .7f), 0, 1.5f); P("barrel_03", new Vector3(dx + 2.8f, y0, fz - .6f), 30, 1.5f);
            }
        }
        /// 29.11 kirik (Ott: „lisa erinevaid hoonetüüpe“): kivist pikihoone 6x12 + esitorn 4x4 tornikiivriga, uks tornis; komplekti ühikud, keskpunkt = kogu hoone kese (torn −z)
        void B_Kirik(KB n, KB f, float lo, float hi, int s)
        {
            curS = 0; curR = Env.Ilme == 3 ? 3 : 0; const float FH = 3.12f; float y0 = hi + .3f;
            Plinth(n, 6 * KS + .6f, 16 * KS, lo, y0);
            var M = n.M * Matrix4x4.Translate(new Vector3(0, y0, 0)) * Matrix4x4.Scale(new Vector3(KS, KY, KS));
            System.Action<Vector3, int, int, int, bool> Kest = (c, wmB, dmB, flB, torn) =>
            {
                float W = wmB * 2, D = dmB * 2;
                for (int fi = 0; fi < flB; fi++) for (int side = 0; side < 4; side++)
                {
                    int cnt = side < 2 ? wmB : dmB; float L = side < 2 ? W : D;
                    for (int i = 0; i < cnt; i++)
                    {
                        float t = -L / 2 + 1 + 2 * i, y = fi * FH; Vector3 p; float ry;
                        if (side == 0) { p = new Vector3(t, y, -D / 2); ry = 180; } else if (side == 1) { p = new Vector3(-t, y, D / 2); ry = 0; } else if (side == 2) { p = new Vector3(W / 2, y, t); ry = 90; } else { p = new Vector3(-W / 2, y, -t); ry = -90; }
                        var lm = M * Matrix4x4.TRS(c + p, Quaternion.Euler(0, ry, 0), Vector3.one);
                        if (torn && fi == 0 && side == 0 && i == 0) { K("Wall_UnevenBrick_Door_Round", lm); K("Door_1_Round", lm * Matrix4x4.Translate(new Vector3(-.51f, 0, -.05f))); continue; }
                        if (!torn && side == 0) { K("Wall_UnevenBrick_Straight", lm); continue; } /* torni taga */
                        if ((torn && fi % 2 == 1) || (!torn && side >= 2)) { K("Wall_UnevenBrick_Window_Thin_Round", lm); K("Window_Thin_Round1", lm); }
                        else K("Wall_UnevenBrick_Straight", lm);
                    }
                }
                for (int fi = 0; fi < flB; fi++) for (int cc = 0; cc < 4; cc++) K("Corner_Exterior_Wood", M * Matrix4x4.TRS(c + new Vector3(cc % 2 == 0 ? -W / 2 : W / 2, fi * FH, cc < 2 ? -D / 2 : D / 2), Quaternion.Euler(0, cc == 0 ? 180 : cc == 1 ? 90 : cc == 2 ? -90 : 0, 0), Vector3.one));
            };
            var nc = new Vector3(0, 0, 2); var tc = new Vector3(0, 0, -6);
            Kest(nc, 3, 6, 2, false); Kest(tc, 2, 2, 4, true);
            K("Roof_RoundTiles_6x12", M * Matrix4x4.Translate(nc + new Vector3(0, 2 * FH, 0)));
            K("Roof_Front_Brick6", M * Matrix4x4.TRS(nc + new Vector3(0, 2 * FH, 6), Quaternion.identity, Vector3.one)); K("Roof_Front_Brick6", M * Matrix4x4.TRS(nc + new Vector3(0, 2 * FH, -6), Quaternion.Euler(0, 180, 0), Vector3.one));
            K("Roof_Tower_RoundTiles", M * Matrix4x4.Translate(tc + new Vector3(0, 4 * FH, 0)));
            float ky = KY, tzM = -6 * KS, nzM = 2 * KS, topN = y0 + 2 * FH * ky, topT = y0 + 4 * FH * ky;
            Win(n, new Vector3(0, y0 + 3.5f * FH * ky, tzM - 2 * KS - .2f), Vector3.back, 2.6f, 2.6f, KC.Kell);
            /* proksid (kaugvaade) */
            n.Box(new Vector3(-3 * KS + .6f, y0, nzM - 6 * KS + .6f), new Vector3(3 * KS - .6f, topN - .05f, nzM + 6 * KS - .6f), KC.Kivisein, KC.Kivisein, false);
            Gable(n, 0, nzM, 6 * KS - .3f, 12 * KS - .3f, topN - .5f, (1.41f + .58f * 6) * ky + .15f, .4f, KC.Katus0, KC.Kivisein, false);
            n.Box(new Vector3(-2 * KS + .6f, y0, tzM - 2 * KS + .6f), new Vector3(2 * KS - .6f, topT - .05f, tzM + 2 * KS - .6f), KC.Kivisein, KC.Kivisein, false);
            f.Box(new Vector3(-3 * KS, lo, nzM - 6 * KS), new Vector3(3 * KS, topN, nzM + 6 * KS), KC.Kivisein, KC.Kivisein, false); Gable(f, 0, nzM, 6 * KS, 12 * KS, topN - .5f, (1.41f + .58f * 6) * ky + .5f, .9f, KC.Katus0, KC.Kivisein, false);
            f.Box(new Vector3(-2 * KS, lo, tzM - 2 * KS), new Vector3(2 * KS, topT, tzM + 2 * KS), KC.Kivisein, KC.Kivisein, false); Cone(f, new Vector3(0, topT, tzM), 2.9f * KS, 7f * ky, 4, KC.Katus0, Mathf.PI / 4);
            n.Box(new Vector3(-1.3f, y0 - .6f, tzM - 2 * KS - 1.2f), new Vector3(1.3f, y0, tzM - 2 * KS), KC.Aste, KC.Kivisein, false);
            kitTop = n.M.m13 + topT + 6f * ky;
        }
        void B_Kit(KB n, KB f, float w, float d, float lo, float hi, int s, bool cottage, int flSet = 0, int kind = 0, bool torn = false)
        {
            int wm, dm; KitMoodulid(kind, w, d, out wm, out dm); float W = wm * 2, D = dm * 2, RW = W * KS, RD = D * KS;
            int ots = Env.Hide("otstarve") || torn ? 0 : kind == 8 ? 2 : kind == 27 ? 3 : kind == 3 ? 1 : s >= 900 && s < 1000 ? (Hs(s, 152) < .5f ? 4 : 0) : OtsVali(s); /* talud: pooled aidad */ // 28.11 hoone otstarve (Ott: „kõiksugu hooneid“): 0 elumaja, 1 pood, 2 pagarikoda, 3 sepikoda, 4 ait, 5 tehas
            if (!Env.Hide("majatoon")) { curS = Mathf.FloorToInt(Hs(s, 131) * 8) % 8; float hr = Hs(s, 137); curR = hr < .4f ? 0 : 1 + Mathf.FloorToInt((hr - .4f) / .6f * 4) % 4; if (Env.Ilme == 3) curR = hr < .55f ? 0 : 3; /* ilme 3: ainult kivikatuse toonid (sinine/roheline/lilla mänguasjalikud) */ } /* 28.11 Ott: „iga maja oma toon“ – 8 seina × 5 katust */ else { curS = 0; curR = 0; }
            float y0 = hi + .3f; Plinth(n, RW, RD, lo, y0); int fl = Mathf.Min(torn ? 3 : 2, flSet > 0 ? flSet : cottage ? 1 : 1 + Mathf.FloorToInt(Hs(s, 1) * 1.6f));
            if (!torn && !cottage && !Env.Hide("korrused")) { var wp = n.M.GetColumn(3); float dc = (new Vector2(wp.x, wp.z) - SQUARE).magnitude; int mx = (dc < 30 ? 4 : dc < 60 ? 3 : 2) - (wm < 3 && dc < 60 ? 1 : 0); /* kitsas maja ei saa torniks */ float hf = Hs(s, 171); fl = ots == 4 ? 1 : ots == 5 ? 2 : Mathf.Clamp(1 + Mathf.FloorToInt(hf * hf * mx + (dc < 30 ? .6f : 0)), 1, mx); } /* 28.11 (Ott: „kõrgused erinevad nagu päris linnades“): keskel kõrgem (kuni 4 korrust), äärtes madalam */ bool jet = !torn && fl > 1 && !Env.Hide("ulekorrus") && !(Hs(s, 3) < .4f || ots == 3 || ots == 5) && ((wm == 2 && dm >= 3) || (wm == 3 && dm == 4)) && Hs(s, 191) < .75f; /* 29.11 Ott: „igavad kandilised kastid“ – ülemised korrused ulatuvad külgedel 1 moodul välja (Quaterniuse näidislinna moodi) */ bool pc = !torn && !jet && W >= D && !Env.Hide("poikkatus") && Hs(s, 199) < .5f; /* 29.11 Ott: „majad kõik ühte nägu“ – pool majadest hari tänavaga paralleelne (räästas tänava poole) */ float Wr = jet ? W + 2 : W, RWr = Wr * KS; const float FH = 3.12f; float top = y0 + fl * FH * KY; float RH = (1.41f + .58f * (pc ? D : Wr)) * KY; /* 29.11 komplekti katuse harja kõrgus (4x4: 3,73 ühikut = 6,2 m) */ kitTop = n.M.m13 + top + RH;
            float ar = Hs(s, 197); bool allBrick = !jet && !Env.Hide("arhetyyp") && ar < .22f, allGrid = !Env.Hide("arhetyyp") && ar > .78f; int ws = Env.Hide("arhetyyp") ? -1 : Mathf.FloorToInt(Hs(s, 198) * 3); /* 29.11 maja oma nägu: kivimaja / sõrestikmaja / segu; üks aknastiil maja kohta */ bool brick = Hs(s, 3) < .4f || ots == 3 || ots == 5 || allBrick; var wc = KitOut != null ? (brick ? KC.Kivisein : KC.Krohv1) : Wall(s); // proksi komplekti tooni (kaugelt sama maja)
            // proksi: sisse nihutatud kast ja madalam viil (komplekti taga peidus; kaugelt see)
            n.Box(new Vector3(-RW / 2 + .6f, y0, -RD / 2 + .6f), new Vector3(RW / 2 - .6f, top - .05f, RD / 2 - .6f), wc, wc, false);
            Gable(n, 0, 0, RWr - (KitOut != null ? .3f : 1.2f), RD - (KitOut != null ? .3f : 1.2f), top - .5f, Env.Hide("suurkatus") ? RW * .5f : RH + .15f, Env.Hide("suurkatus") ? 0f : .4f, /* 29.11 Ott: „katus väiksem kui maja“ – proksi viil sama kõrge kui komplekti katus (oli pool), räästaga, komplekti katuse all */ curR == 1 ? KC.Katus1 : curR == 2 ? KC.Katus2 : curR == 4 ? KC.Katus3 : KC.Katus0, wc, pc); /* 28.11 proksi katus maja tooni */ // 27.11: kaugel komplekti seinte peal (laius peaaegu täis, kalle nagu komplekti katusel); ilma räästata
            if (KitOut != null) ProksiAknad(n, wm, dm, RW, RD, y0, fl - (torn ? 1 : 0), s); // 27.11 kaugvaade: aknad ja uks proksil (merelt paistsid tühjad tornid)
            if (KitOut == null) { f.Box(new Vector3(-RW / 2, lo, -RD / 2), new Vector3(RW / 2, top + RW * .45f, RD / 2), KC.Katus0, wc, false); return; }
            f.Box(new Vector3(-RW / 2, lo, -RD / 2), new Vector3(RW / 2, top, RD / 2), wc, wc, false); if (!torn) Gable(f, 0, 0, RWr, RD, top - .5f, Env.Hide("suurkatus") ? RW * .5f : RH + .5f, Env.Hide("suurkatus") ? .35f : .9f, /* 29.11 kaugvaade: komplekti katuse mõõdus (kõrge hari, 0,9 m räästas) */ curR == 1 ? KC.Katus1 : curR == 2 ? KC.Katus2 : curR == 4 ? KC.Katus3 : KC.Katus0, wc, pc); else f.Box(new Vector3(-RW / 2 + .4f, top, -RD / 2 + .4f), new Vector3(RW / 2 - .4f, top + RW * .9f, RD / 2 - .4f), KC.Katus0, KC.Katus0, false); // 27.11 kaugvaade: viilkatus (lennult paistsid valged tornid)
            var M = n.M * Matrix4x4.Translate(new Vector3(0, y0, 0)) * Matrix4x4.Scale(new Vector3(KS, KY, KS)); y0 = 0; int doorI = (wm - 1) / 2; // komplekti ühikutes (KS-skaalas)
            for (int fi = 0; fi < fl; fi++)
            {
                float y = y0 + fi * FH; bool up = fi > 0; string mat = (!up && brick) || allBrick ? "UnevenBrick" : "Plaster"; bool grid = up && !allBrick && (allGrid || Hs(s, 10 + fi) < .45f);
                float Wf = jet && up ? W + 2 : W; int wmf = jet && up ? wm + 1 : wm; /* ülekorrus: laiem */
                for (int side = 0; side < 4; side++)
                {
                    int cnt = side < 2 ? wmf : dm; float L = side < 2 ? Wf : D;
                    for (int i = 0; i < cnt; i++)
                    {
                        float t = -L / 2 + 1 + 2 * i; Vector3 p; float ry;
                        if (side == 0) { p = new Vector3(t, y, -D / 2); ry = 180; } else if (side == 1) { p = new Vector3(-t, y, D / 2); ry = 0; } else if (side == 2) { p = new Vector3(Wf / 2, y, t); ry = 90; } else { p = new Vector3(-Wf / 2, y, -t); ry = -90; }
                        var lm = M * Matrix4x4.TRS(p, Quaternion.Euler(0, ry, 0), Vector3.one); float r = Hs(s * 31 + fi * 7 + side, i);
                        if (jet && !up && side >= 2) { K("Overhang_Plaster_Short", lm); continue; } /* räästaga sein: ülakorrus toetub konsoolidele */
                        if (!up && side == 0 && i == doorI) { K("Wall_" + mat + "_Door_Round", lm); K("Door_1_Round", lm * Matrix4x4.Translate(new Vector3(-.51f, 0, -.05f))); continue; }
                        if (torn && fi == fl - 1) { K("Wall_UnevenBrick_Straight", lm); continue; } // kellakorrus
                        if (grid) { K("Wall_Plaster_Straight", lm); K("Wall_Plaster_WoodGrid", lm); continue; }
                        if (ws == 2 && r < .7f) { K("Wall_" + mat + "_Window_Thin_Round", lm); K("Window_Thin_Round1", lm); if (Hs(s * 7 + side, 40 + i + fi) < .6f) K("WindowShutters_Thin_Round_Open", lm); }
                        else if (ws >= 0 ? r < .7f : r < .55f) { bool round = ws >= 0 ? ws == 0 : Hs(s, 20 + fi) < .5f; K("Wall_" + mat + (round ? "_Window_Wide_Round" : "_Window_Wide_Flat"), lm); K(round ? "Window_Wide_Round1" : "Window_Wide_Flat1", lm); if (Hs(s * 7 + side, 40 + i + fi) < .5f) K(round ? "WindowShutters_Wide_Round_Open" : "WindowShutters_Wide_Flat_Open", lm); if (!Env.Hide("aknakast") && Hs(s * 11 + side, 60 + i + fi) < .55f) { K("Prop_Crate", lm * Matrix4x4.TRS(new Vector3(0, .9f, -.3f), Quaternion.identity, new Vector3(.9f, .2f / KY, .3f))); K(Hs(s, 70 + i + side) < .5f ? "Flower_4_Group" : "Flower_3_Group", lm * Matrix4x4.TRS(new Vector3(0, .9f + .22f / KY, -.3f), Quaternion.identity, new Vector3(.45f, .45f / KY, .3f))); } } /* 28.11 aknakastid lilledega */
                        else if (r < .75f) { K("Wall_" + mat + "_Window_Thin_Round", lm); K("Window_Thin_Round1", lm); }
                        else K("Wall_" + mat + "_Straight", lm);
                        if (!up && r > .9f) K("Prop_Vine" + (r > .95f ? "2" : "1"), lm * Matrix4x4.Translate(new Vector3(0, 2.9f, .1f)));
                    }
                }
                for (int c = 0; c < 4; c++) K("Corner_Exterior_Wood", /* 27.11 kiirus: telliskivinurk 3100 kolmnurka → puit */ M * Matrix4x4.TRS(new Vector3(c % 2 == 0 ? -Wf / 2 : Wf / 2, y, c < 2 ? -D / 2 : D / 2), Quaternion.Euler(0, c == 0 ? 180 : c == 1 ? 90 : c == 2 ? -90 : 0, 0), Vector3.one));
            }
            top = fl * FH;
            if (torn)
            {   // kellatorn: tornikatus + kell neljal küljel (kell = Otti Gemini tekstuur atlases)
                K("Roof_Tower_RoundTiles", M * Matrix4x4.Translate(new Vector3(0, top, 0)));
                float cy = hi + .3f + (fl - .5f) * FH * KY; float o = RD / 2 + .2f;
                Win(n, new Vector3(0, cy, -o), Vector3.back, 2.6f, 2.6f, KC.Kell); Win(n, new Vector3(0, cy, o), Vector3.forward, 2.6f, 2.6f, KC.Kell);
                Win(n, new Vector3(-o, cy, 0), Vector3.left, 2.6f, 2.6f, KC.Kell); Win(n, new Vector3(o, cy, 0), Vector3.right, 2.6f, 2.6f, KC.Kell);
                n.Box(new Vector3(-1.3f, hi + .3f - .6f, -RD / 2 - 1.2f), new Vector3(1.3f, hi + .3f, -RD / 2), KC.Aste, KC.Kivisein, false); return;
            }
            if (pc) { K("Roof_RoundTiles_" + (int)D + "x" + (int)W, M * Matrix4x4.TRS(new Vector3(0, top, 0), Quaternion.Euler(0, 90, 0), Vector3.one)); K("Roof_Front_Brick" + (int)D, M * Matrix4x4.TRS(new Vector3(W / 2, top, 0), Quaternion.Euler(0, 90, 0), Vector3.one)); K("Roof_Front_Brick" + (int)D, M * Matrix4x4.TRS(new Vector3(-W / 2, top, 0), Quaternion.Euler(0, -90, 0), Vector3.one)); }
            string roof = "Roof_RoundTiles_" + (int)Wr + "x" + (int)D; Vector2 nh; KATUS_NIHE.TryGetValue(roof, out nh);
            if (!pc) K(roof, M * Matrix4x4.Translate(new Vector3(nh.x, top, nh.y)));
            if (!pc) K("Roof_Front_Brick" + (int)Wr, M * Matrix4x4.TRS(new Vector3(0, top, D / 2), Quaternion.identity, Vector3.one)); if (!pc) K("Roof_Front_Brick" + (int)Wr, M * Matrix4x4.TRS(new Vector3(0, top, -D / 2), Quaternion.Euler(0, 180, 0), Vector3.one));
            if (Wr >= 6 && !pc && !Env.Hide("katuseaken") && Hs(s, 195) < .7f)
            {   /* 29.11 katuseaknad (Roof_Dormer: aken +x, keha −x suunas katusesse): esiserv seina joone lähedal, põhi katuse pinnast veidi all */
                float ex = 2.76f + (Wr - 4) * .68f, ey = -.52f - (Wr - 4) * .13f, rr = 3.73f + (Wr - 4) * .58f, fx = Wr / 2 - .2f, by = ey + (ex - fx) * (rr - ey) / ex - .1f; int nd = D >= 6 ? 2 : 1;
                for (int sd = 0; sd < 2; sd++) { if (sd == 1 && Hs(s, 196) < .4f) continue; for (int di = 0; di < nd; di++) { float dz = nd == 1 ? 0 : (di == 0 ? -D / 4 : D / 4); K("Roof_Dormer_RoundTile", M * Matrix4x4.TRS(new Vector3(sd == 0 ? fx - 1.8f : -(fx - 1.8f), top + by, dz), Quaternion.Euler(0, sd == 0 ? 0 : 180, 0), Vector3.one)); } }
            }
            if (Hs(s, 7) < .6f) { K("Prop_Chimney2", M * Matrix4x4.Translate(new Vector3(W * .22f, top + W * .25f, D * .22f))); LoheElu.Korstnad.Add(M.MultiplyPoint3x4(new Vector3(W * .22f, top + W * .25f + .9f, D * .22f))); }
            if (Hs(s, 8) < .35f && fl > 1) K("Balcony_Simple_Straight", M * Matrix4x4.TRS(new Vector3(0, y0 + FH, -D / 2), Quaternion.Euler(0, 180, 0), Vector3.one));
            n.Box(new Vector3(-1.3f, hi + .3f - .6f, -RD / 2 - 1.2f), new Vector3(1.3f, hi + .3f, -RD / 2), KC.Aste, KC.Kivisein, false); // trepp ukse ees
            if (!Env.Hide("majadetail")) MajaDetail(n.M, RW, RD, hi + .3f, fl, (-W / 2 + 1 + 2 * doorI) * KS, s, ots);
            if (ots > 0) Otstarve(n, ots, RW, RD, hi + .3f, hi + .3f + fl * FH * KY, s, (-W / 2 + 1 + 2 * doorI) * KS); else { if (!Env.Hide("peenrad") && Hs(s, 181) < .7f) Peenar(n.M, RW, RD, (-W / 2 + 1 + 2 * doorI) * KS, s); if (!Env.Hide("majaasjad")) MajaAsjad(n.M, RW, RD, s); } // 27.11 O-276 (Ott: „lisa saarele objekte“)
        }
        /// komplekti detailid ehituse ajal (aknaluugid, laternad, ronitaimed): nimi + maailma maatriks; LohePuud joonistab ≤ 45 m
        public static List<KeyValuePair<string, Matrix4x4>> KitOut;
        static KC Wall(int s) { return (KC)((int)KC.Krohv0 + (((s % 8) + 8) % 8)); }
        static KC Roof(int s) { int r = ((s % 8) + 8) % 8; return r >= 6 ? KC.Kiltkivi : (KC)((int)KC.Katus0 + r); }
        /// lame ristkülik (aken, uks, kell): kese c, väljapoole n
        static void Win(KB k, Vector3 c, Vector3 n, float ww, float wh, KC col)
        {
            var sd = Vector3.Cross(Vector3.up, n).normalized * ww * .5f; var up = Vector3.up * wh * .5f;
            QuadOut(k, c - sd - up, c + sd - up, c + sd + up, c - sd + up, n, col, -1);
            if (KitOut != null && col == KC.Aken && ww < 1.3f && wh > .6f && wh < 1.6f)
            {   // 26.11 (Ott: „algeline“): komplekti aknaluugid + vahel ronitaim (Kodu2 glb), instantsitud LohePuud-is
                var wp = k.M.MultiplyPoint3x4(c); var wn = k.M.MultiplyVector(n); wn.y = 0; if (wn.sqrMagnitude < .01f) return; wn.Normalize(); var rot = Quaternion.LookRotation(wn);
                float s = wh * 1.12f / 1.52f; int h = Mathf.RoundToInt(wp.x * 3.1f) * 7919 + Mathf.RoundToInt(wp.z * 2.7f);
                KitOut.Add(new KeyValuePair<string, Matrix4x4>(U.Hash(h, 1, 961) < .5f ? "WindowShutters_Thin_Round_Open" : "WindowShutters_Wide_Flat_Open", Matrix4x4.TRS(wp + wn * .02f - Vector3.up * (1.85f * s), rot, new Vector3(ww / .9f * s, s, s))));
                if (U.Hash(h, 2, 961) < .16f) KitOut.Add(new KeyValuePair<string, Matrix4x4>(U.Hash(h, 3, 961) < .5f ? "Prop_Vine2" : "Prop_Vine1", Matrix4x4.TRS(wp + wn * .05f + Vector3.up * (wh * .5f + .5f) + Vector3.Cross(Vector3.up, wn) * ww * .9f, rot, Vector3.one * .8f)));
            }
            if (KitOut != null && col == KC.Uks && wh > 1.8f)
            {
                var wp = k.M.MultiplyPoint3x4(c); var wn = k.M.MultiplyVector(n); wn.y = 0; if (wn.sqrMagnitude < .01f) return; wn.Normalize(); int h = Mathf.RoundToInt(wp.x * 3.1f) * 7919 + Mathf.RoundToInt(wp.z * 2.7f);
                if (U.Hash(h, 4, 961) < .55f) KitOut.Add(new KeyValuePair<string, Matrix4x4>("Lantern_Wall", Matrix4x4.TRS(wp + wn * .03f + Vector3.Cross(Vector3.up, wn) * (ww * .5f + .45f) + Vector3.up * (wh * .5f - 1.2f), Quaternion.LookRotation(wn), Vector3.one * .6f)));
            }
        }
        static void Windows(KB n, float ox, float w, float d, float y, int s, bool door, bool boxes)
        {
            int nf = Mathf.Max(1, Mathf.FloorToInt(w / 2.3f)), ns = Mathf.Max(1, Mathf.FloorToInt(d / 2.6f));
            for (int i = 0; i < nf; i++)
            {
                float x = ox - w / 2 + w * (i + .5f) / nf; if (door && Mathf.Abs(x) < 1f) continue;
                Win(n, new Vector3(x, y, -d / 2 - .03f), Vector3.back, .8f, 1f, KC.Aken); Win(n, new Vector3(x, y, d / 2 + .03f), Vector3.forward, .8f, 1f, KC.Aken);
                if (boxes) n.Box(new Vector3(x - .48f, y - .74f, -d / 2 - .3f), new Vector3(x + .48f, y - .5f, -d / 2), Hs(s, i) < .5f ? KC.Lill : KC.LillKollane, KC.PuitTume, false);
            }
            for (int i = 0; i < ns; i++)
            {
                float z = -d / 2 + d * (i + .5f) / ns;
                Win(n, new Vector3(ox - w / 2 - .03f, y, z), Vector3.left, .8f, 1f, KC.Aken); Win(n, new Vector3(ox + w / 2 + .03f, y, z), Vector3.right, .8f, 1f, KC.Aken);
            }
        }
        static void Door(KB n, float x, float y0, float d)
        {
            Win(n, new Vector3(x, y0 + 1.05f, -d / 2 - .04f), Vector3.back, 1.1f, 2.1f, KC.Uks);
            n.Box(new Vector3(x - .9f, y0 - .7f, -d / 2 - .9f), new Vector3(x + .9f, y0, -d / 2), KC.Aste, KC.Kivisein, false);
            // lillepotid ukse kõrval (Otti pildid: lilled igal pool)
            for (int i = -1; i <= 1; i += 2)
            {
                var c = new Vector3(x + i * 1.25f, y0 - .05f, -d / 2 - .45f); n.Cyl(c, .26f, .42f, 6, KC.Katus0, KC.Muru);
                n.Ball(c + Vector3.up * .62f, new Vector3(.34f, .26f, .34f), 6, i < 0 ? KC.Lill : KC.LillKollane);
            }
        }
        static void Plinth(KB n, float w, float d, float lo, float y0) { n.Box(new Vector3(-w / 2 - .15f, lo - .5f, -d / 2 - .15f), new Vector3(w / 2 + .15f, y0, d / 2 + .15f), KC.Kivisein, KC.Kivisein, false); }
        static void Chimney(KB n, float x, float z, float y0, float y1) { n.Box(new Vector3(x - .35f, y0, z - .35f), new Vector3(x + .35f, y1, z + .35f), KC.Must, KC.Kivisein, false); }
        /// viilkatus: kese (ox, oz), laius w (x), sügavus d (z), hari x-telje (alongX) või z-telje suunas, nihkes lean (viltune maja)
        static void Gable(KB k, float ox, float oz, float w, float d, float y, float rh, float o, KC roof, KC gable, bool alongX, float lean = 0)
        {
            float x0 = ox - w / 2 - o, x1 = ox + w / 2 + o, z0 = oz - d / 2 - o, z1 = oz + d / 2 + o;
            var r0 = new Vector3(x0, y, z0); var r1 = new Vector3(x1, y, z0); var r2 = new Vector3(x1, y, z1); var r3 = new Vector3(x0, y, z1);
            if (alongX)
            {
                var ra = new Vector3(x0 + lean, y + rh, oz + lean * .4f); var rb = new Vector3(x1 + lean, y + rh, oz + lean * .4f);
                QuadOut(k, r0, r1, rb, ra, new Vector3(0, 1, -1), roof); QuadOut(k, r3, r2, rb, ra, new Vector3(0, 1, 1), roof);
                TriOut(k, r0, r3, ra, Vector3.left, gable); TriOut(k, r1, r2, rb, Vector3.right, gable);
            }
            else
            {
                var ra = new Vector3(ox + lean * .4f, y + rh, z0 + lean); var rb = new Vector3(ox + lean * .4f, y + rh, z1 + lean);
                QuadOut(k, r0, r3, rb, ra, new Vector3(-1, 1, 0), roof); QuadOut(k, r1, r2, rb, ra, new Vector3(1, 1, 0), roof);
                TriOut(k, r0, r1, ra, Vector3.back, gable); TriOut(k, r3, r2, rb, Vector3.forward, gable);
            }
            QuadOut(k, r0, r1, r2, r3, Vector3.down, roof, -1);
        }
        static void Cone(KB k, Vector3 c, float r, float h, int seg, KC col, float phase)
        {
            var top = c + Vector3.up * h;
            for (int i = 0; i < seg; i++)
            {
                float a0 = phase + i * Mathf.PI * 2 / seg, a1 = phase + (i + 1) * Mathf.PI * 2 / seg;
                var p0 = c + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r); var p1 = c + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                var o = (p0 + p1) * .5f - c; o.y = r * .7f; TriOut(k, p0, p1, top, o, col); TriOut(k, p0, p1, c, Vector3.down, col);
            }
        }
        /// koonusjas silinder (majakas): alt r0, ülalt r1
        static void Taper(KB k, Vector3 c, float r0, float r1, float h, int seg, KC side, float phase)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = phase + i * Mathf.PI * 2 / seg, a1 = phase + (i + 1) * Mathf.PI * 2 / seg;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                QuadOut(k, c + d0 * r0, c + d1 * r0, c + d1 * r1 + Vector3.up * h, c + d0 * r1 + Vector3.up * h, d0 + d1, side, -1);
            }
        }

        // 12 linnamaja: 1–3 korrust, mõnel ülemine korrus sõrestikuga ja eendub, hari kummaski suunas, katuseaken
        void B_Town(KB n, KB f, float w, float d, float lo, float hi, int s)
        {
            float y0 = hi + .35f; Plinth(n, w, d, lo, y0); int fl = 1 + Mathf.FloorToInt(Hs(s, 1) * 2.6f); var wc = Wall(s); float y = y0, ww = w, dd = d;
            for (int i = 0; i < fl; i++)
            {
                bool jet = i > 0 && Hs(s, 2) < .55f; if (jet) { ww = w + .5f; dd = d + .4f; }
                var c = jet ? KC.Sorestik : (i == 0 && Hs(s, 3) < .35f ? KC.Kivisein : wc); float fh = i == 0 ? 3f : 2.7f;
                n.Box(new Vector3(-ww / 2, y, -dd / 2), new Vector3(ww / 2, y + fh, dd / 2), c, c, false);
                Windows(n, 0, ww, dd, y + 1.55f, s + i, i == 0, i == 1); y += fh;
            }
            Door(n, Hs(s, 4) < .5f ? 0 : -w * .2f, y0, d);
            bool ax = Hs(s, 5) < .6f; float rh = (ax ? dd : ww) * (.45f + Hs(s, 6) * .35f); var rc = Roof(s + 3);
            Gable(n, 0, 0, ww, dd, y, rh, .35f, rc, wc, ax);
            if (Hs(s, 7) < .5f) { Chimney(n, ww * .25f, dd * .1f, y + rh * .3f, y + rh + .7f); }
            if (ax && Hs(s, 8) < .45f) { n.Box(new Vector3(-.7f, y, -dd / 2 + .2f), new Vector3(.7f, y + 1.5f, -dd / 2 + 1.4f), wc, wc, false); Gable(n, 0, -dd / 2 + .8f, 1.4f, 1.2f, y + 1.5f, .8f, .15f, rc, wc, false); Win(n, new Vector3(0, y + .9f, -dd / 2 + .17f), Vector3.back, .6f, .7f, KC.Aken); }
            f.Box(new Vector3(-ww / 2, lo, -dd / 2), new Vector3(ww / 2, y + rh * .55f, dd / 2), rc, wc, false);
        }
        // 1 viltune kõrge kitsas maja: 3–4 korrust, iga korrus eendub ja nihkub, järsk viltu katus
        void B_Crooked(KB n, KB f, float w, float d, float lo, float hi, int s)
        {
            float y0 = hi + .4f; Plinth(n, w, d, lo, y0); int fl = 3 + (Hs(s, 1) < .4f ? 1 : 0); var wc = Wall(s); float y = y0, sx = 0, ww = w, dd = d, lean = Hs(s, 2) < .5f ? .28f : -.28f;
            for (int i = 0; i < fl; i++)
            {
                float fh = i == 0 ? 3f : 2.6f; var c = i % 2 == 1 ? KC.Sorestik : wc;
                n.Box(new Vector3(sx - ww / 2, y, -dd / 2), new Vector3(sx + ww / 2, y + fh, dd / 2), c, c, false);
                Windows(n, sx, ww, dd, y + 1.5f, s + i, i == 0, i == 1); y += fh; ww += .35f; dd += .3f; sx += lean;
            }
            ww -= .35f; dd -= .3f; sx -= lean; Door(n, 0, y0, d); var rc = Roof(s + 5); if (rc != KC.Kiltkivi && Hs(s, 3) < .5f) rc = KC.Kiltkivi;
            float rh = ww * 1.25f; Gable(n, sx, 0, ww, dd, y, rh, .4f, rc, wc, false, lean * 2.2f);
            Chimney(n, sx + ww * .28f, dd * .2f, y + rh * .35f, y + rh * .9f);
            f.Box(new Vector3(-w / 2, lo, -d / 2), new Vector3(w / 2, y + rh * .6f, d / 2), rc, wc, false);
        }
        // 2 ümar kivitorn koonuskatusega + väike tiib
        void B_Tower(KB n, KB f, float r, float lo, float hi, int s)
        {
            float y0 = hi + .2f, h = 8.5f + Hs(s, 2) * 3, top = y0 + h; const float ph = Mathf.PI / 12;
            Taper(n, new Vector3(0, lo - .5f, 0), r, r * .94f, top - lo + .5f, 12, KC.Kivisein, ph);
            n.Cyl(new Vector3(0, top - .35f, 0), r + .2f, .35f, 12, KC.Kivisein, KC.Kivisein);
            Cone(n, new Vector3(0, top, 0), r + .5f, r * 1.9f, 12, KC.Kiltkivi, ph);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++)
                {
                    float a = (i * 3 + (k == 1 ? 1 : 0)) * Mathf.PI * 2 / 12 + ph + Mathf.PI / 12; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float rr = r * .97f * Mathf.Cos(Mathf.PI / 12);
                    if (i == 3 && k == 0) continue; Win(n, dir * (rr + .04f) + Vector3.up * (y0 + 2.6f + k * 2.6f), dir, .55f, .9f, KC.Aken);
                }
            n.Box(new Vector3(-.9f, lo - .3f, -r - .7f), new Vector3(.9f, y0 + 2.7f, -r + .5f), KC.Kivisein, KC.Kivisein, false); Gable(n, 0, -r - .1f, 1.8f, 1.2f, y0 + 2.7f, .7f, .15f, KC.Kiltkivi, KC.Kivisein, false);
            Door(n, 0, y0, 2 * (r + .7f));
            var wc = Wall(s); n.Box(new Vector3(r - .6f, lo - .4f, -1.5f), new Vector3(r + 2.6f, y0 + 3.2f, 1.5f), wc, wc, false);
            Gable(n, r + 1f, 0, 3.2f, 3f, y0 + 3.2f, 1.5f, .3f, Roof(s + 2), wc, true); Win(n, new Vector3(r + 1f, y0 + 1.6f, -1.53f), Vector3.back, .8f, 1f, KC.Aken);
            f.Cyl(new Vector3(0, lo, 0), r, top - lo + r * 1.2f, 6, KC.Kivisein, KC.Kiltkivi);
        }
        // 3 võõrastemaja: kivist alumine korrus, sõrestikuga eenduv ülemine, pikk notsuv katus, katuseaknad, rõdu, silt
        void B_Inn(KB n, KB f, float w, float d, float lo, float hi, int s)
        {
            float y0 = hi + .4f; Plinth(n, w, d, lo, y0);
            n.Box(new Vector3(-w / 2, y0, -d / 2), new Vector3(w / 2, y0 + 3.2f, d / 2), KC.Kivisein, KC.Kivisein, false);
            float y1 = y0 + 3.2f, W = w + .6f, D = d + .5f, y2 = y1 + 2.9f, rh = D * .55f, o = .45f;
            n.Box(new Vector3(-W / 2, y1, -D / 2), new Vector3(W / 2, y2, D / 2), KC.Sorestik, KC.Sorestik, false);
            Windows(n, 0, w, d, y0 + 1.6f, s, true, true); Windows(n, 0, W, D, y1 + 1.5f, s + 1, false, false); Door(n, 0, y0, d);
            // notsuv hari: otstes rh, keskel rh − .45
            float x0 = -W / 2 - o, x1 = W / 2 + o, z0 = -D / 2 - o, z1 = D / 2 + o; var rc = KC.Kiltkivi;
            var a0 = new Vector3(x0, y2 + rh, 0); var am = new Vector3(0, y2 + rh - .45f, 0); var a1 = new Vector3(x1, y2 + rh, 0);
            var f0 = new Vector3(x0, y2, z0); var fm = new Vector3(0, y2, z0); var f1 = new Vector3(x1, y2, z0); var b0 = new Vector3(x0, y2, z1); var bm = new Vector3(0, y2, z1); var b1 = new Vector3(x1, y2, z1);
            QuadOut(n, f0, fm, am, a0, new Vector3(0, 1, -1), rc); QuadOut(n, fm, f1, a1, am, new Vector3(0, 1, -1), rc);
            QuadOut(n, b0, bm, am, a0, new Vector3(0, 1, 1), rc); QuadOut(n, bm, b1, a1, am, new Vector3(0, 1, 1), rc);
            TriOut(n, f0, b0, a0, Vector3.left, KC.Sorestik); TriOut(n, f1, b1, a1, Vector3.right, KC.Sorestik); QuadOut(n, f0, f1, b1, b0, Vector3.down, rc, -1);
            for (int i = -1; i <= 1; i += 2) { float x = i * W / 4; n.Box(new Vector3(x - .7f, y2 - .2f, -D / 2 + .1f), new Vector3(x + .7f, y2 + 1.3f, -D / 2 + 1.3f), KC.Sorestik, KC.Sorestik, false); Gable(n, x, -D / 2 + .7f, 1.4f, 1.2f, y2 + 1.3f, .8f, .15f, rc, KC.Sorestik, false); Win(n, new Vector3(x, y2 + .6f, -D / 2 + .07f), Vector3.back, .6f, .7f, KC.Aken); }
            n.Box(new Vector3(-1.7f, y1 - .12f, -D / 2 - 1.1f), new Vector3(1.7f, y1 + .08f, -D / 2), KC.Puit, KC.PuitTume, false);
            n.Box(new Vector3(-1.7f, y1 + .08f, -D / 2 - 1.1f), new Vector3(1.7f, y1 + .95f, -D / 2 - 1f), KC.PuitTume, KC.PuitTume, false);
            n.Box(new Vector3(W / 2 - .9f, y1 - .25f, -D / 2 - 1.5f), new Vector3(W / 2 - .8f, y1 - .15f, -D / 2), KC.Metall, KC.Metall, false);
            n.Box(new Vector3(W / 2 - .9f, y1 - 1.5f, -D / 2 - 1.4f), new Vector3(W / 2 - .78f, y1 - .4f, -D / 2 - .5f), KC.Puit, KC.Katus4, false);
            Chimney(n, -W * .3f, .3f, y2 + rh * .3f, y2 + rh + .8f); Chimney(n, W * .32f, -.2f, y2 + rh * .3f, y2 + rh + .6f);
            f.Box(new Vector3(-W / 2, lo, -D / 2), new Vector3(W / 2, y2 + rh * .55f, D / 2), rc, KC.Sorestik, false);
        }
        // 4 murukatusega hütt kivide vahel
        void B_Cottage(KB n, KB f, float w, float d, float lo, float hi, int s)
        {
            float y0 = hi + .3f; Plinth(n, w, d, lo, y0); var wc = Hs(s, 1) < .5f ? KC.Puit : KC.Kivisein;
            n.Box(new Vector3(-w / 2, y0, -d / 2), new Vector3(w / 2, y0 + 2.4f, d / 2), wc, wc, false);
            Windows(n, 0, w, d, y0 + 1.3f, s, true, false); Door(n, 0, y0, d);
            Gable(n, 0, 0, w, d, y0 + 2.4f, 1.8f, .55f, KC.Muru, wc, Hs(s, 2) < .6f);
            n.Ball(new Vector3(w / 2 + .6f, lo + .3f, -d / 2 + .4f), new Vector3(.9f, .7f, .8f), 6, KC.Kalju); n.Ball(new Vector3(-w / 2 - .5f, lo + .2f, d / 2 - .3f), new Vector3(.7f, .55f, .7f), 6, KC.Kalju);
            if (Hs(s, 3) < .6f) Chimney(n, -w * .25f, 0, y0 + 2.6f, y0 + 4.6f);
            f.Box(new Vector3(-w / 2, lo, -d / 2), new Vector3(w / 2, y0 + 3.2f, d / 2), KC.Muru, wc, false);
        }
        // 6 kaljumaja: kivikünkas ümara uksega, peal pisike murukatusega hütt
        void B_Rock(KB n, KB f, float lo, int s)
        {
            n.Ball(new Vector3(0, lo + 1f, 0), new Vector3(3.1f, 2.5f, 2.7f), 8, KC.Kalju); n.Ball(new Vector3(2f, lo + .6f, -.9f), new Vector3(1.6f, 1.4f, 1.5f), 6, KC.Kalju2); n.Ball(new Vector3(-2.1f, lo + .5f, .7f), new Vector3(1.4f, 1.2f, 1.4f), 6, KC.Kalju);
            var c = new Vector3(0, lo + 1.05f, -2.78f);
            for (int i = 0; i < 10; i++)
            {
                float a0 = i * Mathf.PI * 2 / 10, a1 = (i + 1) * Mathf.PI * 2 / 10;
                TriOut(n, c + new Vector3(Mathf.Cos(a0) * 1.15f, Mathf.Sin(a0) * 1.15f, .05f), c + new Vector3(Mathf.Cos(a1) * 1.15f, Mathf.Sin(a1) * 1.15f, .05f), c + new Vector3(0, 0, .05f), Vector3.back, KC.Kivisein);
                TriOut(n, c + new Vector3(Mathf.Cos(a0) * .85f, Mathf.Sin(a0) * .85f, -.02f), c + new Vector3(Mathf.Cos(a1) * .85f, Mathf.Sin(a1) * .85f, -.02f), c + new Vector3(0, 0, -.02f), Vector3.back, KC.Uks);
            }
            n.Box(new Vector3(-1.1f, lo - .2f, -3.4f), new Vector3(1.1f, lo + .15f, -2.6f), KC.Aste, KC.Kivisein, false);
            float yt = lo + 3.15f; n.Box(new Vector3(-1.2f, yt, -1f), new Vector3(1.2f, yt + 1.9f, 1.1f), KC.Puit, KC.Puit, false);
            Gable(n, 0, .05f, 2.4f, 2.1f, yt + 1.9f, 1.2f, .4f, KC.Muru, KC.Puit, true); Win(n, new Vector3(0, yt + 1f, -1.03f), Vector3.back, .6f, .7f, KC.Aken);
            f.Box(new Vector3(-3f, lo, -2.6f), new Vector3(3f, lo + 3.4f, 2.6f), KC.Muru, KC.Kalju, false);
        }
        // 8 pagarikoda: kollane, punane katus, 2 ümarat korstnat, välistrepp teisele korrusele, ahjuvõlv
        void B_Bakery(KB n, KB f, float w, float d, float lo, float hi, int s)
        {
            float y0 = hi + .35f; Plinth(n, w, d, lo, y0); var wc = KC.Krohv2;
            n.Box(new Vector3(-w / 2, y0, -d / 2), new Vector3(w / 2, y0 + 5.8f, d / 2), wc, wc, false);
            Windows(n, 0, w, d, y0 + 1.6f, s, true, true); Windows(n, 0, w, d, y0 + 4.3f, s + 1, false, false); Door(n, .6f, y0, d);
            float y = y0 + 5.8f; Gable(n, 0, 0, w, d, y, 2.6f, .4f, KC.Katus0, wc, true);
            n.Cyl(new Vector3(-w * .3f, y + .4f, d * .2f), .45f, 2.8f, 8, KC.Kivisein, KC.Must); n.Cyl(new Vector3(w * .28f, y + .2f, -d * .1f), .4f, 2.6f, 8, KC.Kivisein, KC.Must);
            for (int i = 0; i < 6; i++) n.Box(new Vector3(w / 2, y0 - .2f, -d / 2 + .2f + i * .62f), new Vector3(w / 2 + 1.1f, y0 + (i + 1) * .5f, -d / 2 + .2f + (i + 1) * .62f), KC.Aste, KC.Kivisein, false);
            Win(n, new Vector3(w / 2 + .04f, y0 + 4f, d / 2 - .7f), Vector3.right, 1f, 2f, KC.Uks);
            n.Box(new Vector3(-w / 2 + .5f, y0 - .2f, -d / 2 - .9f), new Vector3(-w / 2 + 2.3f, y0 + 1.7f, -d / 2), KC.Kivisein, KC.Kivisein, false);
            Win(n, new Vector3(-w / 2 + 1.4f, y0 + .7f, -d / 2 - .93f), Vector3.back, .9f, .9f, KC.Must);
            f.Box(new Vector3(-w / 2, lo, -d / 2), new Vector3(w / 2, y + 1.4f, d / 2), KC.Katus0, wc, false);
        }
        // 9 kellatorn: kivialus, sõrestikuga vahekorrus, kell 4 küljel, terav kiltkivikatus, kõrval madal tiib
        void B_Clock(KB n, KB f, float lo, float hi, int s)
        {
            float y0 = hi + .3f, y1 = y0 + 5, y2 = y1 + 3, y3 = y2 + 2.6f;
            n.Box(new Vector3(-1.6f, lo - .5f, -1.6f), new Vector3(1.6f, y1, 1.6f), KC.Kivisein, KC.Kivisein, false);
            n.Box(new Vector3(-1.4f, y1, -1.4f), new Vector3(1.4f, y2, 1.4f), KC.Sorestik, KC.Sorestik, false);
            n.Box(new Vector3(-1.55f, y2, -1.55f), new Vector3(1.55f, y3, 1.55f), KC.PuitTume, KC.PuitTume, false);
            float cy = (y2 + y3) * .5f;
            Win(n, new Vector3(0, cy, -1.6f), Vector3.back, 2.2f, 2.2f, KC.Kell); Win(n, new Vector3(0, cy, 1.6f), Vector3.forward, 2.2f, 2.2f, KC.Kell);
            Win(n, new Vector3(-1.6f, cy, 0), Vector3.left, 2.2f, 2.2f, KC.Kell); Win(n, new Vector3(1.6f, cy, 0), Vector3.right, 2.2f, 2.2f, KC.Kell);
            Cone(n, new Vector3(0, y3, 0), 2.45f, 4.2f, 4, KC.Kiltkivi, Mathf.PI / 4); n.Cyl(new Vector3(0, y3 + 4.1f, 0), .06f, 1.1f, 4, KC.Metall, KC.Metall);
            Win(n, new Vector3(0, y0 + 1.05f, -1.64f), Vector3.back, 1.1f, 2.1f, KC.Uks); Win(n, new Vector3(0, y1 + 1.5f, -1.44f), Vector3.back, .7f, 1f, KC.Aken);
            n.Box(new Vector3(-3.8f, lo - .4f, -1.2f), new Vector3(-1.6f, y0 + 2.8f, 1.4f), Wall(s + 1), Wall(s + 1), false);
            Gable(n, -2.7f, .1f, 2.2f, 2.6f, y0 + 2.8f, 1.2f, .25f, KC.Katus4, Wall(s + 1), false);
            f.Box(new Vector3(-1.6f, lo, -1.6f), new Vector3(1.6f, y3 + 2f, 1.6f), KC.Kiltkivi, KC.Kivisein, false);
        }
        // 11 turulett triibulise varikatusega
        void B_Stall(KB n, KB f, int s)
        {
            for (int i = 0; i < 4; i++) n.Cyl(new Vector3(i % 2 == 0 ? -1.3f : 1.3f, -.1f, i < 2 ? -.8f : .8f), .07f, i < 2 ? 2.2f : 2.7f, 5, KC.PuitTume, KC.PuitTume);
            n.Box(new Vector3(-1.3f, -.1f, -.8f), new Vector3(1.3f, .95f, -.2f), KC.Puit, KC.Puit, false);
            QuadOut(n, new Vector3(-1.5f, 2.75f, .95f), new Vector3(1.5f, 2.75f, .95f), new Vector3(1.5f, 2.1f, -1.25f), new Vector3(-1.5f, 2.1f, -1.25f), new Vector3(0, 1, -.3f), KC.Triip, -1);
            QuadOut(n, new Vector3(-1.5f, 2.73f, .95f), new Vector3(1.5f, 2.73f, .95f), new Vector3(1.5f, 2.08f, -1.25f), new Vector3(-1.5f, 2.08f, -1.25f), Vector3.down, KC.Triip, -1);
            for (int i = 0; i < 3; i++) n.Ball(new Vector3(-.8f + i * .8f, 1.12f, -.5f), new Vector3(.28f, .2f, .22f), 6, i == 1 ? KC.LillKollane : KC.Lill);
            n.Box(new Vector3(.9f, -.1f, .1f), new Vector3(1.6f, .55f, .8f), KC.Puit, KC.Puit, false);
            f.Box(new Vector3(-1.3f, 0, -.8f), new Vector3(1.3f, 2.4f, .8f), KC.Triip, KC.Puit, false);
        }

        // ---------- sadam: kai, kraana, tünnid, paadid, vaiadel majad, paadikuur, majakas ----------
        void Harbor()
        {
            // kai (laudtekk vaiadel)
            var nk = Near(0, -248); var fk = Far(0, -248); if (nk == null) return;
            float z0 = -262, z1 = -233, yd = 1.5f;
            nk.Box(new Vector3(-3.5f, yd - .35f, z0), new Vector3(3.5f, yd, z1), KC.Puit, KC.PuitTume, false); fk.Box(new Vector3(-3.5f, yd - .35f, z0), new Vector3(3.5f, yd, z1), KC.Puit, KC.PuitTume, false);
            nk.Box(new Vector3(3.5f, yd - .35f, -251), new Vector3(15, yd, -247), KC.Puit, KC.PuitTume, false);
            for (float z = z0 + .3f; z < z1; z += 4) for (int sd = -1; sd <= 1; sd += 2) nk.Cyl(new Vector3(sd * 3.3f, -3, z), .22f, yd + 3.4f, 6, KC.PuitTume, KC.PuitTume);
            for (float x = 6; x < 15; x += 4) nk.Cyl(new Vector3(x, -3, -251), .2f, yd + 3.3f, 6, KC.PuitTume, KC.PuitTume);
            // kraana
            nk.Box(new Vector3(1.6f, yd, -259.5f), new Vector3(2.3f, yd + 4.4f, -258.8f), KC.PuitTume, KC.PuitTume, false);
            nk.Box(new Vector3(1.75f, yd + 4f, -263.3f), new Vector3(2.15f, yd + 4.45f, -258.5f), KC.Puit, KC.Puit, false);
            nk.Box(new Vector3(1.92f, yd + 1.6f, -263f), new Vector3(1.98f, yd + 4f, -262.9f), KC.Metall, KC.Metall, false);
            nk.Box(new Vector3(1.75f, yd + 1.3f, -263.2f), new Vector3(2.15f, yd + 1.6f, -262.7f), KC.Metall, KC.Metall, false);
            // tünnid ja kastid
            for (int i = 0; i < 7; i++)
            {
                float x = -2.6f + U.Hash(i, 1, 961) * 4.2f, z = -238 - U.Hash(i, 2, 961) * 19; if (x > .8f && z < -256) continue;
                if (KitOut != null) { string[] PR = { "barrel_03", "wooden_crate_01", "Barrel_Apples", "wine_barrel_01", "wicker_basket_01", "FarmCrate_Apple", "barrel_03" }; K(PR[i], Matrix4x4.TRS(new Vector3(x, yd, z), Quaternion.Euler(0, U.Hash(i, 3, 961) * 360, 0), Vector3.one * 1.5f)); if (i % 2 == 0) K("barrel_03", Matrix4x4.TRS(new Vector3(x + .9f, yd, z + .3f), Quaternion.Euler(0, i * 47, 0), Vector3.one * 1.5f)); continue; } // 27.11 päris tünnid ja kastid (Kodu2)
                if (i % 3 == 2) nk.Box(new Vector3(x - .4f, yd, z - .4f), new Vector3(x + .4f, yd + .8f, z + .4f), KC.Puit, KC.Puit, false);
                else nk.Cyl(new Vector3(x, yd, z), .4f, .9f, 8, KC.PuitTume, KC.Puit);
            }
            // paadid vees
            Boat(-7f, 1.5f, 8, 0); Boat(7.5f, 6, -12, 1); Boat(12, 1.5f, 80, 2); Boat(-9f, 9, -5, 3);
            // vaiadel majad läänekaldal
            for (int i = 0; i < 3; i++) { float x = -13 - i * 8.5f; float sz = Shore(x); if (!float.IsNaN(sz)) Stilt(x, sz - 1.5f, i); }
            // paadikuur idakaldal
            { float x = 22; float sz = Shore(x); if (!float.IsNaN(sz)) Boathouse(x, sz + 3.5f); }
            // majakas lääneneemel
            Lighthouse();
            QuayWall();
        }
        /// esimene z (lõunasse), kus maa lõpeb (H < 1.2)
        /// kivist kaldamüür sadama ees (Otti pilt 3): kai ja paadikuuri vahel, nägu mere poole
        void QuayWall()
        {
            for (float x = -9; x < 16; x += 2)
            {
                if (x > -5.5f && x < 3.5f) continue; float za = Shore(x), zb = Shore(x + 2); if (float.IsNaN(za) || float.IsNaN(zb)) continue;
                var nk = Near(x, za); if (nk == null) continue; za += .6f; zb += .6f;
                float top = Mathf.Max(H(x, za), H(x + 2, zb)) + .35f;
                Vector3 a0 = new Vector3(x, -1.6f, za), b0 = new Vector3(x + 2, -1.6f, zb), a1 = new Vector3(x, top, za), b1 = new Vector3(x + 2, top, zb);
                QuadOut(nk, a0, b0, b1, a1, Vector3.back, KC.Kivisein, 2f);
                QuadOut(nk, a1, b1, b1 + Vector3.forward * 1.2f, a1 + Vector3.forward * 1.2f, Vector3.up, KC.Kivisein, -1);
                if (((int)x & 3) == 1) nk.Cyl(new Vector3(x + 1, top, za - .5f), .22f, .6f, 6, KC.PuitTume, KC.Metall); // pollar köie jaoks
            }
        }
        static float Shore(float x)
        {
            for (float z = -200; z > -300; z -= .5f) if (H(x, z) < 1.2f) return z; return float.NaN;
        }
        /// paat x-teljel: esimesest sügavast veekohast (H < −0,8) veel extra m lõunasse
        void Boat(float x, float extra, float yaw, int s)
        {
            float z = -232; while (H(x, z) > -.8f && z > -300) z -= 1; z -= extra; // kallas võib olla eri kohas: otsi vesi
            var nk = Near(x, z); if (nk == null || z <= -300) return;
            nk.M = Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0), Vector3.one * 1.5f);
            var hc = s % 2 == 0 ? KC.PuitTume : KC.Katus1; // 27.11 (Ott: „jätka saare iluga“): ümar puupaat (8 lõiget, parras, põhi, tohtrid, triibuline puri), oli kolmnurkne kiil
            const int NS = 8; var G = new Vector3[NS + 1, 2]; var C = new Vector3[NS + 1, 2]; var Kl = new Vector3[NS + 1];
            for (int i = 0; i <= NS; i++)
            {
                float t = i / (float)NS, zz = Mathf.Lerp(-2.1f, 2.3f, t), w = .9f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * (.18f + .82f * t))), .55f) /* 28.11: sin(π) < 0 → Pow = NaN (telefonis maastikutükk kadus) */ + (i == NS ? 0 : .02f), top = .55f + .32f * t * t, kb = -.32f + .14f * t * t;
                for (int sd = 0; sd < 2; sd++) { float sx = sd == 0 ? -1 : 1; G[i, sd] = new Vector3(sx * w, top, zz); C[i, sd] = new Vector3(sx * w * .78f, Mathf.Lerp(kb, top, .38f), zz); }
                Kl[i] = new Vector3(0, kb, zz);
            }
            for (int i = 0; i < NS; i++) for (int sd = 0; sd < 2; sd++)
                {
                    var o = sd == 0 ? Vector3.left : Vector3.right;
                    QuadOut(nk, G[i, sd], G[i + 1, sd], C[i + 1, sd], C[i, sd], o, hc, -1); QuadOut(nk, C[i, sd], C[i + 1, sd], Kl[i + 1], Kl[i], o + Vector3.down, KC.Puit, -1);
                    QuadOut(nk, G[i, sd], G[i + 1, sd], C[i + 1, sd], C[i, sd], -o, KC.Puit, -1); // sisekülg
                    var gi = G[i, sd] - o * .09f; var gi1 = G[i + 1, sd] - o * .09f; QuadOut(nk, G[i, sd], G[i + 1, sd], gi1 + Vector3.up * .02f, gi + Vector3.up * .02f, Vector3.up, KC.PuitTume, -1); // parras
                }
            TriOut(nk, G[0, 0], G[0, 1], C[0, 1], Vector3.back, hc); TriOut(nk, G[0, 0], C[0, 1], C[0, 0], Vector3.back, hc); TriOut(nk, C[0, 0], C[0, 1], Kl[0], Vector3.back, KC.Puit);
            QuadOut(nk, new Vector3(-.55f, -.08f, -1.8f), new Vector3(.55f, -.08f, -1.8f), new Vector3(.45f, -.04f, 1.4f), new Vector3(-.45f, -.04f, 1.4f), Vector3.up, KC.Puit, -1); // põhjalauad
            nk.Box(new Vector3(-.78f, .32f, -.9f), new Vector3(.78f, .4f, -.62f), KC.PuitTume, KC.PuitTume, false); nk.Box(new Vector3(-.82f, .32f, .55f), new Vector3(.82f, .4f, .83f), KC.PuitTume, KC.PuitTume, false); // tohtrid
            if (s != 3)
            {
                nk.Cyl(new Vector3(0, .3f, .65f), .06f, 3.7f, 6, KC.PuitTume, KC.PuitTume);
                Vector3 a = new Vector3(0, 1.0f, .55f), b = new Vector3(0, 3.85f, .6f), c = new Vector3(.12f, .95f, -1.75f), m = new Vector3(.18f, 2.2f, -.5f); // kergelt kumer puri
                TriOut(nk, a, b, m, Vector3.left, KC.Triip); TriOut(nk, a, m, c, Vector3.left, KC.Triip); TriOut(nk, a, b, m, Vector3.right, KC.Aar); TriOut(nk, a, m, c, Vector3.right, KC.Aar);
                TriOut(nk, new Vector3(0, 3.95f, .65f), new Vector3(0, 4.25f, .65f), new Vector3(0, 4.1f, .05f), Vector3.left, KC.Katus1); TriOut(nk, new Vector3(0, 3.95f, .65f), new Vector3(0, 4.25f, .65f), new Vector3(0, 4.1f, .05f), Vector3.right, KC.Katus1); // lipuke
            }
            else { nk.Box(new Vector3(-.05f, .42f, -.3f), new Vector3(.05f, .48f, 1.6f), KC.Puit, KC.Puit, false); nk.Box(new Vector3(.25f, .42f, -.3f), new Vector3(.35f, .48f, 1.6f), KC.Puit, KC.Puit, false); } // aerud
            nk.M = Matrix4x4.identity;
        }
        void Stilt(float x, float z, int s)
        {
            var nk = Near(x, z); var fk = Far(x, z); if (nk == null || fk == null) return;
            var m = Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.Euler(0, (s - 1) * 6, 0), Vector3.one); nk.M = m; fk.M = m;
            float w = 5.4f + s * .5f, d = 4.6f, yF = 2.4f; var wc = s == 1 ? KC.Krohv3 : KC.Puit;
            for (int i = 0; i < 6; i++) nk.Cyl(new Vector3((i % 3 - 1) * (w / 2 + .3f), -3, i < 3 ? -d / 2 - .9f : d / 2 + .2f), .17f, yF + 3, 6, KC.PuitTume, KC.PuitTume);
            nk.Box(new Vector3(-w / 2 - .8f, yF - .3f, -d / 2 - 1.2f), new Vector3(w / 2 + .8f, yF, d / 2 + .4f), KC.Puit, KC.PuitTume, false);
            if (KitOut != null)
            {   // O-269/271: sadama vaiamaja komplektist (puitsõrestik, 1 korrus), proksi sees
                nk.Box(new Vector3(-w / 2 + .6f, yF, -d / 2 + .6f), new Vector3(w / 2 - .6f, yF + 3.12f * KY - .05f, d / 2 - .6f), KC.Puit, KC.Puit, false);
                KitKere(nk.M * Matrix4x4.Translate(new Vector3(0, yF, 0)) * Matrix4x4.Scale(new Vector3(KS, KY, KS)), 2, 2, 1, s + 77, false, true); Gable(nk, 0, 0, w - 1.2f, d - 1.2f, yF + 3.12f * KY - .5f, (w - 1.2f) * .6f, 0f, KC.Katus0, KC.Puit, false); ProksiAknad(nk, 2, 2, w, d, yF, 1, s + 77); // 27.11 kaugvaade: katus ja aknad (merelt paistsid katuseta kastid)
            }
            else
            {
                nk.Box(new Vector3(-w / 2, yF, -d / 2), new Vector3(w / 2, yF + 2.8f, d / 2), wc, wc, false);
                Windows(nk, 0, w, d, yF + 1.5f, s, true, s != 1); Win(nk, new Vector3(0, yF + 1.05f, -d / 2 - .04f), Vector3.back, 1.1f, 2.1f, KC.Uks);
                Gable(nk, 0, 0, w, d, yF + 2.8f, 2f, .4f, KC.Kiltkivi, wc, true);
            }
            nk.Box(new Vector3(-w / 2 - .8f, yF, -d / 2 - 1.25f), new Vector3(w / 2 + .8f, yF + .9f, -d / 2 - 1.15f), KC.PuitTume, KC.PuitTume, false);
            fk.Box(new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, yF + 4f, d / 2), KC.Kiltkivi, wc, false);
            nk.M = Matrix4x4.identity; fk.M = Matrix4x4.identity;
            block.Add(new Rect(x - w / 2 - 1.2f, z - d / 2 - 1.5f, w + 2.4f, d + 2.2f)); Houses++; kinds.Add(5);
        }
        void Boathouse(float x, float z)
        {
            var nk = Near(x, z); var fk = Far(x, z); if (nk == null || fk == null || !Free(x, z, 4) || InKeep(x, z, 4)) return; float gc = H(x, z);
            var m = Matrix4x4.TRS(new Vector3(x, gc, z), Quaternion.identity, Vector3.one); nk.M = m; fk.M = m;
            float w = 7, d = 9, yw = 2.4f, R = w / 2 + .3f; const int seg = 8;
            nk.Box(new Vector3(-w / 2, -2.5f, -d / 2), new Vector3(w / 2, yw, d / 2), KC.Kivisein, KC.Kivisein, false);
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg; System.Func<float, float, Vector3> P = (a, zz) => new Vector3(Mathf.Cos(a) * R, yw + Mathf.Sin(a) * R * .8f, zz);
                QuadOut(nk, P(a0, -d / 2 - .4f), P(a1, -d / 2 - .4f), P(a1, d / 2 + .4f), P(a0, d / 2 + .4f), new Vector3(Mathf.Cos((a0 + a1) * .5f), Mathf.Sin((a0 + a1) * .5f), 0), KC.Kiltkivi, 2f);
                QuadOut(nk, P(a0, -d / 2 - .4f), P(a1, -d / 2 - .4f), P(a1, d / 2 + .4f), P(a0, d / 2 + .4f), -new Vector3(Mathf.Cos((a0 + a1) * .5f), Mathf.Sin((a0 + a1) * .5f), 0), KC.PuitTume, -1);
                var g0 = new Vector3(Mathf.Cos(a0) * w / 2, yw + Mathf.Sin(a0) * w / 2 * .8f, 0); var g1 = new Vector3(Mathf.Cos(a1) * w / 2, yw + Mathf.Sin(a1) * w / 2 * .8f, 0);
                TriOut(nk, g0 + Vector3.back * d / 2, g1 + Vector3.back * d / 2, new Vector3(0, yw, -d / 2), Vector3.back, KC.Puit);
                TriOut(nk, g0 + Vector3.forward * d / 2, g1 + Vector3.forward * d / 2, new Vector3(0, yw, d / 2), Vector3.forward, KC.Puit);
            }
            Win(nk, new Vector3(0, 1.4f, -d / 2 - .04f), Vector3.back, 3.4f, 3.2f, KC.Uks); Win(nk, new Vector3(0, yw + 1.5f, -d / 2 - .04f), Vector3.back, .9f, .9f, KC.Aken);
            for (int i = 0; i < 3; i++) nk.Cyl(new Vector3(-w / 2 - .7f, 0, -d / 2 + 1 + i * 1.1f), .4f, .9f, 8, KC.PuitTume, KC.Puit);
            fk.Box(new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, yw + 2.4f, d / 2), KC.Kiltkivi, KC.Kivisein, false);
            nk.M = Matrix4x4.identity; fk.M = Matrix4x4.identity;
            block.Add(new Rect(x - w / 2 - 1.2f, z - d / 2 - .3f, w + 1.6f, d + .6f)); Houses++; kinds.Add(7);
        }
        void Lighthouse()
        {
            // läänekaldal, platsist edela suunas esimene rannakoht
            var d = new Vector2(-.82f, -.57f); Vector2 p = SQUARE; bool ok = false;
            for (float r = 10; r < 120; r += .5f) { p = SQUARE + d * r; if (H(p.x, p.y) < 1.1f) { p = SQUARE + d * (r - 3); ok = true; break; } }
            if (!ok) return; var nk = Near(p.x, p.y); var fk = Far(p.x, p.y); if (nk == null || fk == null) return;
            float y = Mathf.Max(.4f, H(p.x, p.y)); var c = new Vector3(p.x, y - .4f, p.y);
            for (int i = 0; i < 6; i++) { float a = i * 1.05f; nk.Ball(c + new Vector3(Mathf.Cos(a) * 3.6f, -.2f, Mathf.Sin(a) * 3.6f), new Vector3(2f, 1.5f, 1.8f) * (.8f + U.Hash(i, 1, 971) * .5f), 6, i % 2 == 0 ? KC.Kalju : KC.Kalju2); }
            nk.Cyl(c, 3.2f, .8f, 12, KC.Kivisein, KC.Kivisein);
            const float ph = Mathf.PI / 12; float r0 = 2.3f, r1 = 1.6f, H0 = 15f; int bands = 6;
            for (int b = 0; b < bands; b++)
            {
                float t0 = b / (float)bands, t1 = (b + 1) / (float)bands;
                Taper(nk, c + Vector3.up * (.8f + t0 * H0), Mathf.Lerp(r0, r1, t0), Mathf.Lerp(r0, r1, t1), H0 / bands, 12, b % 2 == 0 ? KC.Krohv6 : KC.Katus0, ph);
            }
            var tp = c + Vector3.up * (.8f + H0);
            nk.Cyl(tp, r1 + .6f, .3f, 12, KC.PuitTume, KC.PuitTume); nk.Cyl(tp + Vector3.up * .3f, r1 + .5f, .8f, 12, KC.Metall, KC.Metall);
            nk.Glass(tp + new Vector3(-1f, .3f, -1f), tp + new Vector3(1f, 2f, 1f));
            Cone(nk, tp + Vector3.up * 2f, 1.5f, 1.4f, 8, KC.Katus0, 0); nk.Ball(tp + Vector3.up * 3.5f, Vector3.one * .25f, 6, KC.Metall);
            Win(nk, c + new Vector3(0, 1.9f, -r0 * Mathf.Cos(ph) - .05f), Vector3.back, 1f, 2f, KC.Uks);
            fk.Cyl(c, r0, H0 + 3.5f, 6, KC.Katus0, KC.Katus0);
            block.Add(new Rect(p.x - 3.4f, p.y - 3.4f, 6.8f, 6.8f)); Houses++; kinds.Add(10);
        }
    }
}
