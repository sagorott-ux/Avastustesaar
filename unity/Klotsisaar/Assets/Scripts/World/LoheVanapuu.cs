// O-267 Vanapuu ja Peegeljärv Otti Gemini piltide järgi (tools/saar/lohesaar/vanapuu_gemini/1..5):
// künkal hiiglaslik vana puu (keerdus tüvi, kaarjad juured, roosa-roheline võra, rippuvad laternad), tüve õõnsuses samblapesa lohemunale (muna = LoheViil),
// juurte all lugemisnurk (raamatualus, 3 kännu, kriiditahvel), künkal liuguri platvorm (LoheViil), kivitrepiga rada külast üles, helendavad seened,
// Peegeljärv: paadisild ja sõudepaat, astumiskivid, vesiroosid, hundinuiad ja 3 sõbralikku järve-elukat (suur roheline, väike sinine, karvane lehega).
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Lohesaar
    {
        public static readonly Vector2 VP_LUGE = new Vector2(-6.5f, 63.5f), VP_DOKK = new Vector2(19.5f, 55f);
        /// Klotsu kool (lugemisnurk + varjualune) – kohalik ruum: +x põhja (tahvel), -x lõunasse (silt, tulek), +z läände (kännud), -z puu poole
        public static Matrix4x4 KOOL_M = Matrix4x4.identity;

        /// koonusjas ümar toru a → b (juur, haru): r0 algus, r1 ots; seg tahku (Beam on kandiline ja paistis lauana, robot 25.11)
        public static void Limb(KB k, Vector3 a, Vector3 b, float r0, float r1, KC col, int seg = 7)
        {
            var d = b - a; float L = d.magnitude; if (L < .01f) return; d /= L; var u = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.forward : Vector3.up).normalized; var v = Vector3.Cross(d, u);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; var n0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0); var n1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
                QuadOut(k, a + n0 * r0, a + n1 * r0, b + n1 * r1, b + n0 * r1, n0 + n1, col, -1);
            }
        }
        void Vanapuu()
        {
            var c = RegPos[2]; float y = H(c.x, c.y) - .4f; var nk = Near(c.x, c.y); var fk = Far(c.x, c.y); var b = new Vector3(c.x, y, c.y);
            const float S = 1.8f; var TS = Matrix4x4.TRS(b, Quaternion.identity, Vector3.one * S) * Matrix4x4.Translate(-b); nk.M = TS; fk.M = TS; // O-268: puu 1,8× suurem, saare maamärk
            System.Func<Vector3, float, float> Gl = (q, off) => { var w = b + (q - b) * S; return b.y + (H(w.x, w.z) + off - b.y) / S; };
            // tüvi: lai jalg, keerdus, kitseneb; 3 suurt haru
            Taper(nk, b + Vector3.down * .6f, 4.1f, 2.7f, 6.6f, 12, KC.Koor, .2f);
            Taper(nk, b + Vector3.up * 5.9f, 2.7f, 2f, 5.5f, 12, KC.Koor, .45f);
            for (int i = 0; i < 6; i++)
            {   // keerdus kiud tüvel
                float a = i * Mathf.PI / 3 + .3f; if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270)) < 35) continue; var d0 = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var d1 = new Vector3(Mathf.Cos(a + .9f), 0, Mathf.Sin(a + .9f));
                Limb(nk, b + d0 * 3.7f + Vector3.up * .1f, b + d1 * 2.3f + Vector3.up * 10.5f, .75f, .45f, KC.Koor);
            }
            var top = b + Vector3.up * 11f; var arms = new List<Vector3>();
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.257f + .5f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var e = top + d * (7f + (i % 2) * 2.5f) + Vector3.up * (4.5f + (i % 3));
                Limb(nk, top - Vector3.up * 1.5f, e, 1.1f - (i % 2) * .15f, .55f, KC.Koor); arms.Add(e); nk.Ball(e, Vector3.one * .6f, 6, KC.Koor);
                Limb(nk, e, e + d * 3.5f + Vector3.up * 2.5f + new Vector3(-d.z, 0, d.x) * 2f, .5f, .22f, KC.Koor);
            }
            // juured: kaared tüvelt maasse (ees mune jaoks vaba, Otti pilt 1, 2)
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2 / 9 + .35f; if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 270)) < 60) continue; // ees lai ava: muna ja lugemisnurk
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float L = 6.5f + (i % 3) * 1.6f;
                // kaarjas juur: tüvelt üles-välja kaareks, siis maasse (Otti pilt 1: juurte alt saab läbi)
                var p0 = b + d * 2.8f + Vector3.up * 3.2f; var p1 = b + d * 4.6f + Vector3.up * 2.6f; var p2 = b + d * (3.8f + L * .6f); p2.y = Gl(p2, 1.6f); var p3 = b + d * (3.4f + L); p3.y = Gl(p3, -.4f);
                Limb(nk, p0, p1, 1f, .75f, KC.Koor); Limb(nk, p1, p2, .75f, .5f, KC.Koor); Limb(nk, p2, p3, .5f, .22f, KC.Koor);
                nk.Ball(p1, new Vector3(.75f, .7f, .75f), 7, KC.Koor); nk.Ball(p2, new Vector3(.5f, .48f, .5f), 6, KC.Koor);
                if (i % 2 == 0) nk.Ball(p1 + Vector3.up * .6f, new Vector3(.8f, .25f, .8f), 6, KC.Poosas); // sammal
            }
            // õõnsus mune taga (tume kaar), samblapesa
            var hol = b + new Vector3(0, 0, -4.05f); var bm = nk.M; nk.M = TS * Matrix4x4.TRS(hol, Quaternion.identity, Vector3.one);
            for (int i = 0; i < 10; i++) { float a0 = Mathf.PI * i / 10, a1 = Mathf.PI * (i + 1) / 10; TriOut(nk, new Vector3(0, 0, -.05f), new Vector3(Mathf.Cos(a0) * 1.7f, Mathf.Sin(a0) * 2.6f, -.05f), new Vector3(Mathf.Cos(a1) * 1.7f, Mathf.Sin(a1) * 2.6f, -.05f), Vector3.back, KC.PuitTume); }
            QuadOut(nk, new Vector3(-1.7f, 0, -.05f), new Vector3(1.7f, 0, -.05f), new Vector3(1.7f, -.6f, -.05f), new Vector3(-1.7f, -.6f, -.05f), Vector3.back, KC.PuitTume, -1);
            nk.M = bm;
            nk.M = Matrix4x4.identity; var egg = new Vector2(0, 61f); float ey = H(egg.x, egg.y);
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; nk.Ball(new Vector3(egg.x + Mathf.Cos(a) * .75f, ey + .12f, egg.y + Mathf.Sin(a) * .75f), new Vector3(.42f, .26f, .42f), 6, i % 3 == 0 ? KC.LehtTume : KC.Poosas); }
            nk.Cyl(new Vector3(egg.x, ey - .05f, egg.y), .8f, .12f, 10, KC.Poosas, KC.LehtTume);
            nk.M = TS;
            // võra: lai vihmavarjukuppel kohevatest puhmastest, roosa ja roheline vaheldumisi (Otti pilt 1, 5)
            bool kitVora = KitOut != null && !Env.Hide("vanapuukit"); // 27.11 (Ott: „jätka saare iluga“): võra päris puudest (Quaternius TwistedTree), oli 17 kera
            if (kitVora)
            {
                string[] TT = { "TwistedTree_3", "CommonTree_1", "TwistedTree_5", "CommonTree_2", "TwistedTree_1" }; // roosa ja roheline vaheldumisi (Otti pilt 1, 5)
                for (int i = 0; i < arms.Count; i++) { bool tw = TT[i].StartsWith("Twisted"); var w = TS.MultiplyPoint3x4(arms[i]) + Vector3.down * (tw ? 14f : 15f); KitOut.Add(new KeyValuePair<string, Matrix4x4>(TT[i % TT.Length] + "#lehed", Matrix4x4.TRS(w, Quaternion.Euler(0, i * 72 + 20, 0), Vector3.one * (tw ? 2f : 4f)))); /* ainult lehestik (tüved rippusid harude all) */ } // vp_vora pilt: 1,2× jäi harude otsas väikeseks
                KitOut.Add(new KeyValuePair<string, Matrix4x4>("TwistedTree_5#lehed", Matrix4x4.TRS(TS.MultiplyPoint3x4(top) + Vector3.down * 12f, Quaternion.Euler(0, 140, 0), Vector3.one * 2.6f)));
            }
            else
            {
            nk.Ball(top + Vector3.up * 8.5f, new Vector3(9.5f, 4.2f, 9.5f), 14, KC.Leht);
            for (int k = 0; k < 16; k++)
            {
                float an = k * 2.39996f, rr = 4f + (k % 5) * 1.9f; var q = top + new Vector3(Mathf.Cos(an) * rr, 7.5f + (1 - rr / 12f) * 4.5f + (k % 3) * .6f, Mathf.Sin(an) * rr); float sz = 3.6f + (k % 4) * .5f;
                nk.Ball(q, new Vector3(sz, sz * .72f, sz), 10, k % 3 == 1 ? KC.Leht : KC.LehtRoosa);
            }
            }
            // rippuvad laternad harudel
            for (int i = 0; i < arms.Count; i++)
            {
                var e = Vector3.Lerp(top, arms[i], .6f) + Vector3.up * 1.5f; float hang = 2.2f + (i % 2) * 1.2f; Beam(nk, e, e + Vector3.down * hang, .03f, KC.Must);
                var l = e + Vector3.down * hang; nk.Glass(l + new Vector3(-.2f, -.55f, -.2f), l + new Vector3(.2f, 0, .2f)); Cone(nk, l, .3f, .3f, 4, KC.Metall, Mathf.PI / 4);
            }
            fk.Cyl(b, 3.4f, 12, 6, KC.Koor, KC.Koor); fk.Ball(top + Vector3.up * 7, KitOut != null && !Env.Hide("vanapuukit") ? new Vector3(10, 5.5f, 10) : new Vector3(15, 8, 15), 8, KC.LehtRoosa); nk.M = Matrix4x4.identity; fk.M = Matrix4x4.identity;
            trunks.Add(new Vector3(c.x, 3.6f * S, c.y)); Trees++;
            ReadingNook(); VanapuuPath(); LakeShore();
        }

        /// lugemisnurk juurte all: raamatualus avatud raamatuga, 3 kändu, kriiditahvel, latern (Otti pilt 3)
        void ReadingNook()
        {
            var p = VP_LUGE; var nk = Near(p.x, p.y); float y = H(p.x, p.y); var look = new Vector3(0 - p.x, 0, 64.8f - p.y);
            nk.M = Matrix4x4.TRS(new Vector3(p.x, y, p.y), Quaternion.LookRotation(-look), Vector3.one);
            Beam(nk, new Vector3(0, -.1f, -1.2f), new Vector3(0, 1f, -1.2f), .12f, KC.PuitTume);
            for (int i = -1; i <= 1; i += 2) Beam(nk, new Vector3(0, 0, -1.2f), new Vector3(i * .45f, -.1f, -1.5f), .08f, KC.PuitTume);
            nk.M = nk.M * Matrix4x4.TRS(new Vector3(0, 1f, -1.2f), Quaternion.Euler(-28, 0, 0), Vector3.one);
            nk.Box(new Vector3(-.55f, 0, -.35f), new Vector3(.55f, .06f, .35f), KC.PuitTume, KC.PuitTume, false, true);
            QuadOut(nk, new Vector3(-.5f, .07f, -.3f), new Vector3(0, .1f, -.3f), new Vector3(0, .1f, .3f), new Vector3(-.5f, .07f, .3f), Vector3.up, KC.Aar, -1);
            QuadOut(nk, new Vector3(0, .1f, -.3f), new Vector3(.5f, .07f, -.3f), new Vector3(.5f, .07f, .3f), new Vector3(0, .1f, .3f), Vector3.up, KC.Aar, -1);
            nk.M = Matrix4x4.TRS(new Vector3(p.x, y, p.y), Quaternion.LookRotation(-look), Vector3.one);
            for (int i = 0; i < 3; i++) { var s = new Vector3((i - 1) * .95f, -.15f, .15f + (i % 2) * .45f); nk.Cyl(s, .32f, .6f, 9, KC.Koor, KC.Puit); }
            // kriiditahvel
            Beam(nk, new Vector3(1.7f, -.1f, -1.35f), new Vector3(1.75f, 1.45f, -1.05f), .07f, KC.PuitTume); Beam(nk, new Vector3(2.75f, -.1f, -1.35f), new Vector3(2.7f, 1.45f, -1.05f), .07f, KC.PuitTume);
            nk.M = nk.M * Matrix4x4.TRS(new Vector3(2.22f, .75f, -1.2f), Quaternion.Euler(-12, 0, 0), Vector3.one);
            nk.Box(new Vector3(-.6f, -.45f, -.04f), new Vector3(.6f, .45f, .04f), KC.PuitTume, KC.PuitTume, false, true); Win(nk, new Vector3(0, 0, -.05f), Vector3.back, 1.05f, .78f, KC.Must);
            KoolKatus(nk, Matrix4x4.TRS(new Vector3(p.x, y, p.y), Quaternion.LookRotation(-look), Vector3.one));
            nk.M = Matrix4x4.identity; block.Add(new Rect(p.x - 1.6f, p.y - 1.6f, 3.2f, 3.2f));
        }
        static readonly Dictionary<char, string[]> FONT3 = new Dictionary<char, string[]> {
            { 'K', new[] { "1.1", "1.1", "11.", "1.1", "1.1" } }, { 'L', new[] { "1..", "1..", "1..", "1..", "111" } }, { 'O', new[] { "111", "1.1", "1.1", "1.1", "111" } },
            { 'T', new[] { "111", ".1.", ".1.", ".1.", ".1." } }, { 'S', new[] { "111", "1..", "111", "..1", "111" } }, { 'U', new[] { "1.1", "1.1", "1.1", "1.1", "111" } } };
        /// kiri väikestest klotsidest x = fx tasandil (vaataja -x poolel, loeb -z suunas), alumine serv y0, keskel zc
        static void KlotsKiri(KB nk, string t, float fx, float y0, float zc, float px)
        {
            float w = t.Length * 4 * px - px, z = zc + w * .5f;
            foreach (var ch in t)
            {
                string[] g; if (FONT3.TryGetValue(ch, out g))
                    for (int r = 0; r < 5; r++) for (int c = 0; c < 3; c++) if (g[r][c] == '1')
                            { float zz = z - c * px, yy = y0 + (4 - r) * px; nk.Box(new Vector3(fx - .045f, yy, zz - px), new Vector3(fx, yy + px, zz), KC.PuitTume, KC.PuitTume, false); }
                z -= 4 * px;
            }
        }
        /// Klotsu kool kui hoone (sprint 30.11): avatud varjualune 4 postil, türkiis viilkatus, kellatorn, silt lõunaotsas (kiri: TextMesh LoheViil)
        void KoolKatus(KB nk, Matrix4x4 m)
        {
            KOOL_M = m; nk.M = m; const float x0 = -2.4f, x1 = 3.4f, z0 = -1.6f, z1 = 1.9f, eave = 2.55f, ridge = 3.75f, o = .35f; float zr = (z0 + z1) * .5f;
            foreach (var c in new[] { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x0, z1), new Vector2(x1, z1) })
            {
                Beam(nk, new Vector3(c.x, -.4f, c.y), new Vector3(c.x, eave, c.y), .13f, KC.PuitTume);
                var w = m.MultiplyPoint(new Vector3(c.x, 0, c.y)); block.Add(new Rect(w.x - .3f, w.z - .3f, .6f, .6f));
            }
            Beam(nk, new Vector3(x0, eave, z0), new Vector3(x1, eave, z0), .1f, KC.PuitTume); Beam(nk, new Vector3(x0, eave, z1), new Vector3(x1, eave, z1), .1f, KC.PuitTume);
            Vector3 a0 = new Vector3(x0 - o, eave - .1f, z0 - o), a1 = new Vector3(x1 + o, eave - .1f, z0 - o), r0 = new Vector3(x0 - o, ridge, zr), r1 = new Vector3(x1 + o, ridge, zr), b0 = new Vector3(x0 - o, eave - .1f, z1 + o), b1 = new Vector3(x1 + o, eave - .1f, z1 + o);
            QuadOut(nk, a0, a1, r1, r0, new Vector3(0, 1, -1), KC.KatusTurk); QuadOut(nk, b0, b1, r1, r0, new Vector3(0, 1, 1), KC.KatusTurk);
            QuadOut(nk, a0, a1, r1, r0, new Vector3(0, -1, 1), KC.Puit, -1); QuadOut(nk, b0, b1, r1, r0, new Vector3(0, -1, -1), KC.Puit, -1);
            foreach (var x in new[] { x0, x1 }) TriOut(nk, new Vector3(x, eave, z0), new Vector3(x, eave, z1), new Vector3(x, ridge - .05f, zr), x < 0 ? Vector3.left : Vector3.right, KC.Puit);
            // silt lõunaotsas räästa all, kiri klotsitähtedega (TextMesh ei paistnud: robot 26.11)
            nk.Box(new Vector3(x0 - .12f, eave - .7f, zr - 1.6f), new Vector3(x0 - .03f, eave - .1f, zr + 1.6f), KC.PuitTume, KC.Kuld, false);
            KlotsKiri(nk, "KLOTSU KOOL", x0 - .12f, eave - .62f, zr, .07f);
            // kellatorn harjal
            float bx = x0 + .7f; for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2) Beam(nk, new Vector3(bx + i * .3f, ridge - .2f, zr + j * .3f), new Vector3(bx + i * .3f, ridge + .85f, zr + j * .3f), .06f, KC.PuitTume);
            nk.Box(new Vector3(bx - .45f, ridge + .85f, zr - .45f), new Vector3(bx + .45f, ridge + 1f, zr + .45f), KC.KatusTurk, KC.PuitTume, false, true);
            TriOut(nk, new Vector3(bx - .45f, ridge + 1f, zr - .45f), new Vector3(bx + .45f, ridge + 1f, zr - .45f), new Vector3(bx, ridge + 1.5f, zr), new Vector3(0, 1, -1), KC.KatusTurk);
            TriOut(nk, new Vector3(bx + .45f, ridge + 1f, zr + .45f), new Vector3(bx - .45f, ridge + 1f, zr + .45f), new Vector3(bx, ridge + 1.5f, zr), new Vector3(0, 1, 1), KC.KatusTurk);
            TriOut(nk, new Vector3(bx - .45f, ridge + 1f, zr + .45f), new Vector3(bx - .45f, ridge + 1f, zr - .45f), new Vector3(bx, ridge + 1.5f, zr), Vector3.left, KC.KatusTurk);
            TriOut(nk, new Vector3(bx + .45f, ridge + 1f, zr - .45f), new Vector3(bx + .45f, ridge + 1f, zr + .45f), new Vector3(bx, ridge + 1.5f, zr), Vector3.right, KC.KatusTurk);
            nk.Ball(new Vector3(bx, ridge + .45f, zr), new Vector3(.22f, .26f, .22f), 8, KC.Kuld);
        }

        /// kivitrepiga rada külast künkale (liuguri platvorm, puu), laternad ja helendavad seened (Otti pilt 2)
        void VanapuuPath()
        {
            VPath(new Vector2(-9, 38), new Vector2(-2, 49), 1.1f); VPath(new Vector2(-2, 49), new Vector2(0, 60), 1.1f);
            VPath(new Vector2(0, 60), VP_LUGE + new Vector2(1.5f, -1.5f), .8f);
            var lp = new[] { new Vector2(-9.5f, 42), new Vector2(-5.5f, 47.5f), new Vector2(-3.4f, 54), new Vector2(2.2f, 58.5f), new Vector2(-2.8f, 60.5f) };
            foreach (var p in lp) Lantern(p);
            for (int k = 0; k < 26; k++)
            {   // helendavad seened rajaservas
                float t = U.Hash(k, 1, 991), sd = (U.Hash(k, 2, 991) < .5f ? -1 : 1) * (1.8f + U.Hash(k, 3, 991) * 1.5f);
                var a = Vector2.Lerp(new Vector2(-9, 38), new Vector2(0, 60), t); var n = new Vector2(.84f, -.54f) * sd; var p = a + n; var nk = Near(p.x, p.y); if (nk == null || !Free(p.x, p.y, .3f)) continue;
                float y = H(p.x, p.y); for (int m = 0; m < 3; m++) { var q = new Vector3(p.x + m * .22f, y, p.y + (m % 2) * .2f); float hh = .18f + m * .06f; nk.Cyl(q, .04f, hh, 5, KC.Aar, KC.Aar); nk.Ball(q + Vector3.up * hh, new Vector3(.14f, .07f, .14f) * (1 + m * .2f), 6, k % 3 == 0 ? KC.LehtRoosa : KC.Aar); }
            }
            for (int k = 0; k < 60; k++)
            {   // lilled künkal
                float a = U.Hash(k, 4, 991) * Mathf.PI * 2, r = 9 + U.Hash(k, 5, 991) * 16; var p = RegPos[2] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; var nk = Near(p.x, p.y);
                if (nk == null || !Free(p.x, p.y, .5f) || VNearPath(p, 1.3f)) continue; float y = H(p.x, p.y);
                for (int f = 0; f < 3; f++) nk.Ball(new Vector3(p.x + (f - 1) * .35f, y + .18f, p.y + (f % 2) * .3f), new Vector3(.22f, .18f, .22f), 5, f == 1 ? KC.LillKollane : k % 2 == 0 ? KC.Lill : KC.PoosasRoosa);
            }
        }

        /// Peegeljärve kallas: paadisild + sõudepaat, astumiskivid, vesiroosid, hundinuiad (Otti pilt 4)
        void LakeShore()
        {
            float wy = LakeLevel + .7f; var nk = Near(VP_DOKK.x, VP_DOKK.y); if (nk == null) return; var toLake = (LAKE - VP_DOKK).normalized; var t3 = new Vector3(toLake.x, 0, toLake.y);
            nk.M = Matrix4x4.TRS(new Vector3(VP_DOKK.x, wy, VP_DOKK.y), Quaternion.LookRotation(t3), Vector3.one);
            nk.Box(new Vector3(-1.1f, .25f, -1.5f), new Vector3(1.1f, .42f, 5.5f), KC.Puit, KC.PuitTume, false, true);
            for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) nk.Cyl(new Vector3(s * 1.05f, -1.6f, -.8f + i * 2f), .14f, 2.4f, 6, KC.PuitTume, KC.PuitTume);
            // sõudepaat silla kõrval
            nk.M = nk.M * Matrix4x4.TRS(new Vector3(2.3f, 0, 2.6f), Quaternion.Euler(0, 12, 0), Vector3.one);
            Vector3[] hp = { new Vector3(0, .5f, -2.1f), new Vector3(.75f, .5f, -1f), new Vector3(.8f, .5f, .8f), new Vector3(0, .5f, 2f), new Vector3(-.8f, .5f, .8f), new Vector3(-.75f, .5f, -1f) };
            for (int i = 0; i < hp.Length; i++)
            {
                var a = hp[i]; var bq = hp[(i + 1) % hp.Length]; var a0 = new Vector3(a.x * .55f, -.15f, a.z * .8f); var b0 = new Vector3(bq.x * .55f, -.15f, bq.z * .8f); var o = (a + bq) * .5f; o.y = 0;
                QuadOut(nk, a0, b0, bq, a, o, KC.Puit, -1); QuadOut(nk, a0 + Vector3.up * .05f, b0 + Vector3.up * .05f, bq + Vector3.down * .02f, a + Vector3.down * .02f, -o, KC.PuitTume, -1);
            }
            nk.Box(new Vector3(-.6f, .25f, -.2f), new Vector3(.6f, .33f, .2f), KC.Puit, KC.Puit, false, true); Beam(nk, new Vector3(.4f, .45f, .3f), new Vector3(1.6f, -.1f, 1.2f), .06f, KC.Puit);
            nk.M = Matrix4x4.identity;
            // astumiskivid, vesiroosid, hundinuiad
            var side = new Vector2(-toLake.y, toLake.x);
            for (int i = 0; i < 5; i++) { var p = VP_DOKK - side * 4f + toLake * (i * 1.5f + .5f) + side * Mathf.Sin(i) * .4f; nk.Cyl(new Vector3(p.x, wy - .6f, p.y), .55f + (i % 2) * .1f, .75f, 8, KC.Kalju2, KC.MuruTume); }
            for (int k = 0; k < 26; k++)
            {
                float a = U.Hash(k, 6, 993) * Mathf.PI * 2, r = 4 + U.Hash(k, 7, 993) * 13; var p = LAKE + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (H(p.x, p.y) > wy - .3f) continue;
                var lk = Near(p.x, p.y); if (lk == null) continue; float s = .4f + U.Hash(k, 8, 993) * .35f; lk.Cyl(new Vector3(p.x, wy + .01f, p.y), s, .03f, 9, KC.Leht, KC.Leht);
                if (k % 3 == 0) { lk.Ball(new Vector3(p.x, wy + .12f, p.y), new Vector3(.16f, .12f, .16f), 6, k % 2 == 0 ? KC.LehtRoosa : KC.Aar); lk.Ball(new Vector3(p.x, wy + .17f, p.y), new Vector3(.06f, .06f, .06f), 5, KC.LillKollane); }
            }
            for (int k = 0; k < 90; k++)
            {
                float a = U.Hash(k, 9, 993) * Mathf.PI * 2; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Vector2 p = LAKE; bool ok = false;
                for (float r = 10; r < 26; r += .5f) { p = LAKE + dir * r; float h = H(p.x, p.y); if (h > wy - .15f && h < wy + .4f) { ok = true; break; } }
                if (!ok || (p - VP_DOKK).magnitude < 3.5f) continue; var lk = Near(p.x, p.y); if (lk == null) continue; float y = H(p.x, p.y);
                for (int m = 0; m < 3; m++) { var q = new Vector3(p.x + (m - 1) * .25f, y - .1f, p.y + (m % 2) * .2f); float hh = 1.1f + (m + k % 3) * .2f; lk.Cyl(q, .025f, hh, 4, KC.Leht, KC.Leht); if (m != 1) lk.Cyl(q + Vector3.up * (hh - .35f), .07f, .32f, 6, KC.Koor, KC.Koor); }
            }
        }

        /// 3 järve-elukat eraldi objektidena (kõiguvad vees): suur roheline, väike sinine, karvane lehega (Otti pilt 4, 5)
        void LakeCritters(Transform root)
        {
            float wy = LakeLevel + .7f; var c = VP_DOKK + (LAKE - VP_DOKK).normalized * 6f;
            var pos = new[] { c + new Vector2(2.5f, 1.5f), c + new Vector2(-.8f, 3.2f), c + new Vector2(4.6f, 4.2f) };
            for (int i = 0; i < 3; i++)
            {
                var kb = new KB { Solid = false }; float s = i == 0 ? 1.6f : i == 1 ? .55f : .8f; var col = i == 0 ? KC.Limus : i == 1 ? KC.LimusSin : KC.Karv;
                kb.Ball(new Vector3(0, s * .45f, 0), new Vector3(s, s * 1.05f, s * .9f), 12, col);
                for (int e = -1; e <= 1; e += 2) { kb.Ball(new Vector3(e * s * .3f, s * .85f, -s * .82f), Vector3.one * s * .1f, 6, KC.Must); kb.Ball(new Vector3(e * s * .3f + s * .03f, s * .89f, -s * .9f), Vector3.one * s * .035f, 4, KC.Aar); }
                if (i == 0) Beam(kb, new Vector3(-s * .25f, s * .6f, -s * .86f), new Vector3(s * .25f, s * .6f, -s * .86f), s * .04f, KC.Must); // naeratus
                if (i == 2) { Beam(kb, new Vector3(0, s * 1.35f, 0), new Vector3(0, s * 1.7f, 0), .04f, KC.Leht); kb.Ball(new Vector3(.25f, s * 1.85f, 0), new Vector3(.38f, .06f, .32f), 6, KC.Leht); }
                var g = kb.Go("jarveelukas_" + (i + 1), root); g.transform.position = new Vector3(pos[i].x, wy - s * .5f, pos[i].y); g.transform.rotation = Quaternion.LookRotation(new Vector3(-(LAKE - VP_DOKK).x, 0, -(LAKE - VP_DOKK).y));
                g.AddComponent<Kolkuja>().Set(.08f + i * .02f, .8f + i * .3f);
            }
        }
    }

    /// vees kõikuja (järve-elukad)
    public class Kolkuja : MonoBehaviour
    {
        float amp, spd, ph; Vector3 p0;
        public void Set(float a, float s) { amp = a; spd = s; p0 = transform.position; ph = transform.position.x * .37f; }
        void Update() { transform.position = p0 + Vector3.up * Mathf.Sin(Time.time * spd + ph) * amp; }
    }
}
