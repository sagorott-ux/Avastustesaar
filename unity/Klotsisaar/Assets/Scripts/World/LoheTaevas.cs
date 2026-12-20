// O-267 taevasaared Otti Gemini piltide järgi (tools/saar/lohesaar/taevasaared_gemini/1..5):
// Lohepesa (keskel, kõrgeim): kaljusambad, laudplatvormid, rippsillad, oksapesa roosa padja ja magava mündirohelise beebilohega, õlgkatusega onn sadulaga, tuulelohe, lipud.
// Pilvesaar (vasakul): pilvemäed, pilvemaja õlgkatusega, õhupalli kai ja lapitud õhupall, oavars altpoolt üles, pilveaed, pilvelammas ja -jänes, vikerkaaresild Lohepesale.
// Tähesaar (paremal): tähetorn teleskoobiga, tähekujuline tiik, helendavad kristallid, laternad, puud; Lohepesalt rippsild.
// Iga saar kahes versioonis: lähedal detailne, kaugel (> SKY_LOD m) lihtne – maapinnalt on saared alati kaugel (telefoni eelarve).
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Lohesaar
    {
        public static readonly Vector3 SKY_PESA = new Vector3(0, 150, 225), SKY_PILV = new Vector3(-58, 138, 208), SKY_TAHT = new Vector3(60, 142, 210);
        public const float SKY_LOD = 140;

        void SkyIslands(Transform root)
        {
            var P = new[] { SKY_PILV, SKY_PESA, SKY_TAHT }; var nm = new[] { "pilvesaar", "lohepesa", "tahesaar" }; var R = new[] { 15f, 16f, 15f };
            for (int i = 0; i < 3; i++)
            {
                var c = P[i]; var near = new KB { Solid = false }; var far = new KB { Solid = false };
                if (i == 0) Pilvesaar(near, c, R[i]); else if (i == 1) Lohepesa(near, c, R[i]); else Tahesaar(near, c, R[i]);
                // kauge: kaljukoonus + muru/pilv + paar laiku
                if (i == 0) { for (int k = 0; k < 7; k++) { float a = k * .9f; far.Ball(c + new Vector3(Mathf.Cos(a) * 9, -2 - (k % 2) * 3, Mathf.Sin(a) * 9), new Vector3(10, 6, 10), 7, KC.Pilv); } }
                else { Taper(far, c + Vector3.down * 20, 2, R[i], 20, 8, KC.Kalju2, 0); far.Cyl(c, R[i], 1.2f, 10, KC.Kalju2, KC.Muru); far.Ball(c + Vector3.up * 6, new Vector3(6, 6, 6), 6, i == 1 ? KC.Limus : KC.Kiltkivi); }
                TrisSky += far.Tris;
                var gn = near.Go("lohe_taevas_" + nm[i], root); var gf = far.Go("lohe_taevas_" + nm[i] + "_kauge", root);
                gn.AddComponent<SkyLod>().Set(gn, gf, c);
            }
            Bridges(root);
        }

        // ---------- ühine: kaljualus rippuvate juurtega, juga ----------
        static void RockBase(KB k, Vector3 c, float R)
        {
            Taper(k, c + Vector3.down * 21, 1.5f, R * .82f, 13, 12, KC.Kalju2, .2f); Taper(k, c + Vector3.down * 8, R * .82f, R, 8, 14, KC.Kalju, .1f);
            k.Cyl(c, R, .9f, 20, KC.Kalju2, KC.Muru);
            for (int i = 0; i < 9; i++) { float a = i * .7f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Ball(c + d * R * .72f + Vector3.down * (5 + (i % 3) * 4), new Vector3(4, 5, 4) * (.8f + (i % 2) * .3f), 7, i % 2 == 0 ? KC.Kalju : KC.Kalju2); }
            for (int i = 0; i < 6; i++) { float a = i * 1.1f + .4f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var p = c + d * R * .6f + Vector3.down * 9; Limb(k, p, p + d * 2 + Vector3.down * (7 + i % 3 * 3), .35f, .08f, KC.Koor, 5); }
        }
        static void Waterfall(KB k, Vector3 top, Vector3 outDir, float w, float h)
        {
            var sd = Vector3.Cross(Vector3.up, outDir).normalized * w * .5f; var b = top + outDir * 1.5f + Vector3.down * h;
            QuadOut(k, top - sd, top + sd, b + sd * 1.6f, b - sd * 1.6f, outDir, KC.Vaht, -1); QuadOut(k, top - sd, top + sd, b + sd * 1.6f, b - sd * 1.6f, -outDir, KC.Vaht, -1);
            k.Ball(top + outDir * .3f, new Vector3(w * .6f, .4f, 1f), 6, KC.Vaht);
        }
        static void Flag(KB k, Vector3 foot, float h, KC col, float yaw)
        {
            Limb(k, foot, foot + Vector3.up * h, .08f, .05f, KC.PuitTume, 5); var d = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            var t0 = foot + Vector3.up * h; TriOut(k, t0, t0 + Vector3.down * .9f, t0 + d * 1.6f + Vector3.down * .35f, Vector3.Cross(d, Vector3.up), col); TriOut(k, t0, t0 + Vector3.down * .9f, t0 + d * 1.6f + Vector3.down * .35f, -Vector3.Cross(d, Vector3.up), col);
        }
        /// rippsild a → b: lauad + 2 köit + postid (läbib vahel nõtkudes)
        static void RopeBridge(KB k, Vector3 a, Vector3 b, float w, float sag)
        {
            var d = b - a; float L = d.magnitude; var f = d / L; var sd = Vector3.Cross(Vector3.up, f).normalized; int n = Mathf.Max(4, Mathf.RoundToInt(L / .7f));
            System.Func<float, Vector3> P = t => Vector3.Lerp(a, b, t) + Vector3.down * (4 * t * (1 - t) * sag);
            for (int i = 0; i < n; i++)
            {
                float t0 = (i + .1f) / n, t1 = (i + .9f) / n; var p0 = P(t0); var p1 = P(t1);
                QuadOut(k, p0 - sd * w * .5f, p0 + sd * w * .5f, p1 + sd * w * .5f, p1 - sd * w * .5f, Vector3.up, KC.Puit, -1); QuadOut(k, p0 - sd * w * .5f, p0 + sd * w * .5f, p1 + sd * w * .5f, p1 - sd * w * .5f, Vector3.down, KC.PuitTume, -1);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 12; i++) { var q0 = P(i / 12f) + sd * s * w * .5f + Vector3.up * .9f; var q1 = P((i + 1) / 12f) + sd * s * w * .5f + Vector3.up * .9f; Beam(k, q0, q1, .06f, KC.Koor); }
                for (int i = 0; i <= 2; i++) { var q = P(i / 2f) + sd * s * w * .5f; Limb(k, q + Vector3.down * .3f, q + Vector3.up * 1.2f, .12f, .1f, KC.PuitTume, 5); if (i != 1) k.Glass(q + new Vector3(-.12f, 1.2f, -.12f), q + new Vector3(.12f, 1.5f, .12f)); }
            }
        }

        // ---------- Lohepesa ----------
        void Lohepesa(KB k, Vector3 c, float R)
        {
            RockBase(k, c, R);
            // kaljusambad laudplatvormidega servas, keskel pesa sammas
            var pl = new List<Vector3>();
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2 / 5 + .3f, h = 4 + (i % 3) * 2.5f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var b = c + d * (R - 4);
                Taper(k, b, 2.6f, 2f, h, 8, KC.Kalju, a); k.Ball(b + Vector3.up * h * .4f + d * 1.2f, new Vector3(1.4f, 2f, 1.4f), 6, KC.Kalju2);
                var top = b + Vector3.up * h; k.Box(top + new Vector3(-2.2f, 0, -2.2f), top + new Vector3(2.2f, .25f, 2.2f), KC.Puit, KC.PuitTume, false, true);
                for (int q = 0; q < 4; q++) { var cp = top + new Vector3(q % 2 == 0 ? -2.1f : 2.1f, 0, q < 2 ? -2.1f : 2.1f); Limb(k, cp + Vector3.down * 1.5f, cp + Vector3.up * 1f, .1f, .08f, KC.PuitTume, 5); }
                pl.Add(top + Vector3.up * .25f); Flag(k, top + new Vector3(1.8f, .2f, 1.8f), 3.2f, i % 2 == 0 ? KC.Katus3 : KC.KatusTurk, a * Mathf.Rad2Deg);
            }
            for (int i = 0; i < pl.Count; i++) RopeBridge(k, pl[i], pl[(i + 1) % pl.Count], 1.6f, 1.2f);
            // pesa keskel: oksarõngas, roosa padi, magav beebilohe (mündiroheline, roosa kõht)
            var n = c + Vector3.up * 3.2f; Taper(k, c + Vector3.up * .8f, 4.2f, 3.6f, 2.4f, 10, KC.Kalju, .3f);
            for (int layer = 0; layer < 3; layer++) for (int i = 0; i < 18; i++)
                {
                    float a0 = i * Mathf.PI * 2 / 18 + layer * .3f, a1 = a0 + Mathf.PI * 2 / 18 * 1.6f, rr = 3.6f - layer * .2f, y = layer * .45f;
                    Limb(k, n + new Vector3(Mathf.Cos(a0) * rr, y, Mathf.Sin(a0) * rr), n + new Vector3(Mathf.Cos(a1) * rr, y + .25f, Mathf.Sin(a1) * rr), .28f, .22f, i % 3 == 0 ? KC.PuitTume : KC.Koor, 5);
                }
            k.Cyl(n + Vector3.up * .1f, 3.2f, .3f, 12, KC.Koor, KC.Poosas); k.Ball(n + Vector3.up * .75f, new Vector3(2.4f, .55f, 2f), 10, KC.Krohv4);
            var dr = n + Vector3.up * 1.4f;
            k.Ball(dr, new Vector3(1.6f, .95f, 1.15f), 12, KC.Limus); k.Ball(dr + new Vector3(-1.55f, .25f, -.3f), new Vector3(.9f, .8f, .85f), 10, KC.Limus); // keha + pea
            k.Ball(dr + new Vector3(-.2f, -.35f, -.6f), new Vector3(1.1f, .5f, .6f), 8, KC.LehtRoosa); // kõht
            for (int e = -1; e <= 1; e += 2) { Beam(k, dr + new Vector3(-2.3f, .35f, -.3f + e * .32f), dr + new Vector3(-2.3f, .32f, -.3f + e * .52f), .06f, KC.Must); Cone(k, dr + new Vector3(-1.4f, .95f, -.3f + e * .35f), .16f, .55f, 5, KC.Aar, 0); }
            for (int i = 0; i < 6; i++) { float t = i / 6f; var a = dr + new Vector3(1.4f - t * .2f, -.2f, Mathf.Sin(t * 3) * 1.4f); var b2 = dr + new Vector3(1.2f - (t + .17f) * .2f, -.25f, Mathf.Sin((t + .17f) * 3) * 1.4f); Limb(k, a, b2, .45f * (1 - t) + .08f, .4f * (1 - t) + .05f, KC.Limus, 6); }
            for (int s = -1; s <= 1; s += 2) { var w0 = dr + new Vector3(0, .85f, s * .2f); TriOut(k, w0, w0 + new Vector3(.9f, .2f, s * .9f), w0 + new Vector3(-.6f, .1f, s * .8f), Vector3.up, KC.LehtRoosa); TriOut(k, w0, w0 + new Vector3(.9f, .2f, s * .9f), w0 + new Vector3(-.6f, .1f, s * .8f), Vector3.down, KC.LehtRoosa); }
            // õlgkatusega kivionn (sadul sees), puuviljakauss, tuulelohe
            var hut = c + new Vector3(R * .45f, .9f, -R * .25f); Taper(k, hut, 2.2f, 2f, 2.6f, 12, KC.Kivisein, 0); Cone(k, hut + Vector3.up * 2.6f, 3f, 2.8f, 12, KC.Oled, 0);
            Win(k, hut + new Vector3(-2.15f, 1.1f, 0), Vector3.left, 1f, 1.9f, KC.Uks);
            var bowl = n + new Vector3(-1.5f, -.3f, -4.6f); k.Cyl(bowl, .7f, .35f, 10, KC.Puit, KC.PuitTume); for (int f = 0; f < 5; f++) k.Ball(bowl + new Vector3((f - 2) * .25f, .45f, (f % 2) * .2f - .1f), Vector3.one * .2f, 6, f % 3 == 0 ? KC.KlotsPun : f % 3 == 1 ? KC.KlotsKol : KC.Katus3);
            var kite = pl[1] + new Vector3(0, 9, 0); Beam(k, pl[1] + Vector3.up * .3f, kite, .03f, KC.Aar);
            QuadOut(k, kite + Vector3.up * 1.4f, kite + Vector3.right * 1f, kite + Vector3.down * 1.6f, kite + Vector3.left * 1f, Vector3.back, KC.Katus2, -1); QuadOut(k, kite + Vector3.up * 1.4f, kite + Vector3.right * 1f, kite + Vector3.down * 1.6f, kite + Vector3.left * 1f, Vector3.forward, KC.Katus0, -1);
            Waterfall(k, c + new Vector3(-R * .7f, .5f, -R * .7f), new Vector3(-.7f, 0, -.7f), 3f, 26f);
        }

        // ---------- Pilvesaar ----------
        void Pilvesaar(KB k, Vector3 c, float R)
        {
            // pilvemass: kohevad kuulid, ülal tasased pilvemäed
            for (int i = 0; i < 16; i++) { float a = i * 2.4f, rr = (i % 4) * R * .28f; var p = c + new Vector3(Mathf.Cos(a) * rr, -2.5f - (i % 3) * 2.2f, Mathf.Sin(a) * rr); float s = 5.5f + (i % 3) * 1.5f; k.Ball(p, new Vector3(s, s * .7f, s), 10, KC.Pilv); }
            for (int i = 0; i < 10; i++) { float a = i * .63f; var p = c + new Vector3(Mathf.Cos(a) * R * .75f, -.5f + (i % 2) * .8f, Mathf.Sin(a) * R * .75f); k.Ball(p, new Vector3(3.4f, 2.2f, 3.4f), 8, KC.Pilv); }
            k.Cyl(c + Vector3.down * .6f, R * .8f, .7f, 16, KC.Pilv, KC.Pilv);
            // pilvemaja õlgkatusega, ümarad aknad
            var h = c + new Vector3(R * .35f, 0, R * .25f);
            k.Ball(h + Vector3.up * 1.8f, new Vector3(3.2f, 2.4f, 2.8f), 12, KC.Pilv); k.Ball(h + new Vector3(2.2f, 1.2f, .6f), new Vector3(1.8f, 1.5f, 1.6f), 8, KC.Pilv); k.Ball(h + new Vector3(-2f, 1f, -.4f), new Vector3(1.6f, 1.3f, 1.5f), 8, KC.Pilv);
            k.Ball(h + new Vector3(.2f, 3.6f, .2f), new Vector3(2.9f, 1.3f, 2.6f), 10, KC.Oled); k.Ball(h + new Vector3(-1.2f, 2.6f, -2.2f), new Vector3(1.2f, .7f, 1f), 7, KC.Oled);
            for (int i = 0; i < 4; i++) { float a = 3.6f + i * .55f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); RoundWin(k, h + Vector3.up * (1.6f + (i % 2) * 1.1f) + d * 3.05f, d, .42f); }
            Win(k, h + new Vector3(-.9f, 1f, -2.75f), Vector3.back, .9f, 1.8f, KC.Uks);
            // õhupalli kai ja lapitud õhupall
            var dock = c + new Vector3(-R * .1f, 0, -R * .45f); k.Box(dock + new Vector3(-1.8f, -.1f, -1.4f), dock + new Vector3(1.8f, .15f, 1.4f), KC.Puit, KC.PuitTume, false, true);
            Limb(k, dock + new Vector3(-1.6f, -.3f, 1.2f), dock + new Vector3(-1.6f, 2.2f, 1.2f), .35f, .3f, KC.Koor, 7);
            var bal = dock + new Vector3(1, 9.5f, 1.5f); PatchBall(k, bal, new Vector3(3.2f, 3.8f, 3.2f), 12);
            var bas = bal + Vector3.down * 5.6f; k.Cyl(bas, .9f, 1f, 10, KC.Puit, KC.PuitTume);
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + .4f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Beam(k, bas + d * .85f + Vector3.up * 1f, bal + d * 2.2f + Vector3.down * 2.6f, .03f, KC.Koor); }
            Beam(k, bas + Vector3.up * .3f, dock + new Vector3(-1.6f, 1.8f, 1.2f), .03f, KC.Koor);
            // pilveaed, pilvelammas ja -jänes kastekannudega
            var g = c + new Vector3(-R * .3f, 0, R * .05f); k.Box(g + new Vector3(-1.6f, -.1f, -1.1f), g + new Vector3(1.6f, .15f, 1.1f), KC.Rada, KC.Pilv, false); for (int i = 0; i < 5; i++) k.Ball(g + new Vector3(-1.2f + i * .6f, .35f, (i % 2) * .4f - .2f), Vector3.one * .25f, 5, i % 2 == 0 ? KC.Leht : KC.LehtRoosa);
            var sheep = g + new Vector3(-2.4f, .7f, -.4f); k.Ball(sheep, new Vector3(.9f, .75f, .8f), 8, KC.Pilv); k.Ball(sheep + new Vector3(.75f, .2f, 0), new Vector3(.35f, .35f, .32f), 6, KC.Puit); for (int f = 0; f < 4; f++) Limb(k, sheep + new Vector3(f < 2 ? -.4f : .4f, -.4f, f % 2 == 0 ? -.3f : .3f), sheep + new Vector3(f < 2 ? -.4f : .4f, -.85f, f % 2 == 0 ? -.3f : .3f), .08f, .07f, KC.Puit, 5);
            var bun = g + new Vector3(2.2f, .6f, .3f); k.Ball(bun, new Vector3(.55f, .65f, .5f), 8, KC.Pilv); k.Ball(bun + Vector3.up * .75f, Vector3.one * .4f, 7, KC.Pilv); for (int e = -1; e <= 1; e += 2) k.Ball(bun + new Vector3(0, 1.35f, e * .15f), new Vector3(.1f, .4f, .12f), 5, KC.Pilv);
            // oavars altpoolt: keerdus vars + lehed
            var bs = c + new Vector3(-R * .8f, -18, -R * .55f);
            for (int i = 0; i < 14; i++)
            {
                float t0 = i / 14f, t1 = (i + 1) / 14f; System.Func<float, Vector3> S = t => bs + new Vector3(Mathf.Sin(t * 9) * 1.4f, t * 24, Mathf.Cos(t * 9) * 1.4f);
                Limb(k, S(t0), S(t1), .9f - t0 * .5f, .9f - t1 * .5f, KC.Leht, 7); if (i % 2 == 1) { var p = S(t1); var d = (p - bs); d.y = 0; d.Normalize(); k.Ball(p + d * 1.3f, new Vector3(1.1f, .25f, .7f), 6, KC.Leht); }
            }
        }
        static void RoundWin(KB k, Vector3 c, Vector3 n, float r)
        {
            var u = Vector3.Cross(n, Vector3.up).normalized; var v = Vector3.up;
            for (int i = 0; i < 10; i++) { float a0 = i * Mathf.PI * 2 / 10, a1 = (i + 1) * Mathf.PI * 2 / 10; TriOut(k, c + n * .05f, c + n * .05f + (u * Mathf.Cos(a0) + v * Mathf.Sin(a0)) * r, c + n * .05f + (u * Mathf.Cos(a1) + v * Mathf.Sin(a1)) * r, n, KC.LillKollane); }
            Beam(k, c + n * .08f - u * r, c + n * .08f + u * r, .05f, KC.PuitTume); Beam(k, c + n * .08f - v * r, c + n * .08f + v * r, .05f, KC.PuitTume);
        }
        /// lapitud õhupall: kuul vertikaalsete lappidega (6 värvi)
        static void PatchBall(KB k, Vector3 c, Vector3 r, int seg)
        {
            var cols = new[] { KC.Krohv4, KC.Krohv5, KC.Krohv3, KC.Krohv2, KC.Krohv1, KC.KatusTurk }; int rows = seg / 2 + 1;
            for (int j = 0; j < rows; j++) for (int i = 0; i < seg; i++)
                {
                    float t0 = Mathf.PI * j / rows, t1 = Mathf.PI * (j + 1) / rows, p0 = Mathf.PI * 2 * i / seg, p1 = Mathf.PI * 2 * (i + 1) / seg;
                    System.Func<float, float, Vector3> S = (th, ph) => c + Vector3.Scale(r, new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th) * (th > Mathf.PI * .5f ? 1.25f : 1f), Mathf.Sin(th) * Mathf.Sin(ph)));
                    var a = S(t0, p0); var b = S(t0, p1); var cc = S(t1, p1); var d = S(t1, p0); var o = (a + cc) * .5f - c;
                    QuadOut(k, a, b, cc, d, o, cols[(i + j) % cols.Length], -1);
                }
        }

        // ---------- Tähesaar ----------
        void Tahesaar(KB k, Vector3 c, float R)
        {
            RockBase(k, c, R);
            // tähetorn: kivisein, vöö, kuppel, pilu, teleskoop
            var o = c + new Vector3(R * .35f, .9f, R * .3f); Taper(k, o, 2.4f, 2.2f, 3.4f, 14, KC.Kivisein, 0); k.Cyl(o + Vector3.up * 3.3f, 2.5f, .3f, 14, KC.PuitTume, KC.PuitTume);
            Dome(k, o + Vector3.up * 3.6f, new Vector3(2.4f, 2.2f, 2.4f), 14, KC.Kiltkivi); Win(k, o + new Vector3(-1.2f, 5f, -1.9f), new Vector3(-.5f, .3f, -.8f).normalized, .7f, 1.3f, KC.Must);
            var tl = o + new Vector3(-1f, 5.2f, -1.4f); Limb(k, tl, tl + new Vector3(-2.2f, 1.1f, -1.3f), .3f, .4f, KC.Metall, 8); k.Ball(tl + new Vector3(-2.25f, 1.13f, -1.33f), new Vector3(.38f, .38f, .38f), 6, KC.LimusSin);
            Win(k, o + new Vector3(0, 1.05f, -2.33f), Vector3.back, 1f, 2f, KC.Uks); for (int s = 0; s < 3; s++) k.Box(o + new Vector3(-.9f, -.3f + s * .22f, -2.4f - (3 - s) * .35f), o + new Vector3(.9f, -.08f + s * .22f, -2.4f - (2 - s) * .35f), KC.Aste, KC.Kivisein, false);
            Win(k, o + new Vector3(2.38f, 1.6f, 0), Vector3.right, .6f, .9f, KC.LillKollane);
            // tähekujuline tiik
            var tp = c + new Vector3(-R * .2f, .95f, -R * .2f); const int PT = 5;
            for (int i = 0; i < PT * 2; i++)
            {
                float a0 = i * Mathf.PI / PT, a1 = (i + 1) * Mathf.PI / PT, r0 = i % 2 == 0 ? 3.4f : 1.6f, r1 = i % 2 == 0 ? 1.6f : 3.4f;
                var p0 = tp + new Vector3(Mathf.Cos(a0) * r0, 0, Mathf.Sin(a0) * r0); var p1 = tp + new Vector3(Mathf.Cos(a1) * r1, 0, Mathf.Sin(a1) * r1);
                TriOut(k, tp + Vector3.up * .02f, p0 + Vector3.up * .02f, p1 + Vector3.up * .02f, Vector3.up, KC.LimusSin);
                var e0 = p0 + (p0 - tp).normalized * .35f; var e1 = p1 + (p1 - tp).normalized * .35f; QuadOut(k, p0 + Vector3.up * .15f, p1 + Vector3.up * .15f, e1 + Vector3.up * .15f, e0 + Vector3.up * .15f, Vector3.up, KC.Kivisein, -1);
                QuadOut(k, p0 + Vector3.up * .15f, p1 + Vector3.up * .15f, p1 - Vector3.up * .05f, p0 - Vector3.up * .05f, tp - (p0 + p1) * .5f, KC.Kivisein, -1);
            }
            // helendavad kristallid (klaas = helendav), laternad, puud, astumiskivid
            for (int g = 0; g < 4; g++)
            {
                float a = g * 1.6f + .8f; var b = c + new Vector3(Mathf.Cos(a) * R * .6f, .9f, Mathf.Sin(a) * R * .6f);
                for (int q = 0; q < 3; q++) { var bm = k.M; k.M = bm * Matrix4x4.TRS(b + new Vector3((q - 1) * .45f, 0, (q % 2) * .3f), Quaternion.Euler((q - 1) * 14, a * 50, (q - 1) * -10), Vector3.one); float hh = 1.1f + (q == 1 ? .8f : 0); var cc = (g + q) % 3 == 0 ? KC.Katus3 : KC.LimusSin; k.Box(new Vector3(-.2f, 0, -.2f), new Vector3(.2f, hh, .2f), cc, cc, false); Cone(k, new Vector3(0, hh, 0), .28f, .35f, 4, cc, Mathf.PI / 4); k.Glass(new Vector3(-.08f, .1f, -.08f), new Vector3(.08f, hh * .8f, .08f)); k.M = bm; } // sinised/lillad kristallid (Otti pilt 4)
                k.Ball(b, new Vector3(.8f, .2f, .6f), 6, KC.Kalju2);
            }
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + .3f; var p = tp + new Vector3(Mathf.Cos(a) * 4.2f, 0, Mathf.Sin(a) * 4.2f); Limb(k, p, p + Vector3.up * 1.2f, .06f, .05f, KC.Metall, 5); k.Glass(p + new Vector3(-.15f, 1.2f, -.15f), p + new Vector3(.15f, 1.6f, .15f)); Cone(k, p + Vector3.up * 1.6f, .25f, .25f, 4, KC.Metall, Mathf.PI / 4); }
            for (int i = 0; i < 4; i++) { float a = i * 1.57f + 2.2f; var p = c + new Vector3(Mathf.Cos(a) * R * .72f, .9f, Mathf.Sin(a) * R * .72f); Limb(k, p, p + Vector3.up * 3.2f, .3f, .2f, KC.Koor, 6); k.Ball(p + Vector3.up * 4.2f, new Vector3(1.8f, 1.6f, 1.8f), 8, KC.LehtTume); }
            for (int i = 0; i < 7; i++) { var p = Vector3.Lerp(o + new Vector3(0, 0, -3.4f), tp, i / 7f) + Vector3.up * .05f; k.Cyl(p, .35f, .1f, 7, KC.Kivisein, KC.Kivisein); }
            Waterfall(k, c + new Vector3(-R * .95f, .5f, 0), Vector3.left, 2.5f, 24f);
        }

        // ---------- sillad saarte vahel: vikerkaar Pilvesaarelt Lohepesale, rippsild Lohepesalt Tähesaarele ----------
        void Bridges(Transform root)
        {
            var k = new KB { Solid = false };
            var a = SKY_PILV + new Vector3(12, 0, 4); var b = SKY_PESA + new Vector3(-14, .5f, -3); var cols = new[] { KC.KlotsPun, KC.Katus4, KC.KlotsKol, KC.KlotsRoh, KC.KlotsSin, KC.Katus3 };
            var f = (b - a); var sd = Vector3.Cross(Vector3.up, f).normalized; const int N = 30;
            for (int i = 0; i < N; i++)
            {
                float t0 = i / (float)N, t1 = (i + 1) / (float)N; var p0 = Vector3.Lerp(a, b, t0) + Vector3.up * Mathf.Sin(t0 * Mathf.PI) * 9; var p1 = Vector3.Lerp(a, b, t1) + Vector3.up * Mathf.Sin(t1 * Mathf.PI) * 9;
                for (int s = 0; s < 6; s++) { float w0 = -1.5f + s * .5f, w1 = w0 + .5f; QuadOut(k, p0 + sd * w0, p0 + sd * w1, p1 + sd * w1, p1 + sd * w0, Vector3.up, cols[s], -1); QuadOut(k, p0 + sd * w0, p0 + sd * w1, p1 + sd * w1, p1 + sd * w0, Vector3.down, cols[s], -1); }
            }
            RopeBridge(k, SKY_PESA + new Vector3(13, .5f, -4), SKY_TAHT + new Vector3(-12, .5f, 2), 1.8f, 5f);
            var g = k.Go("lohe_taevas_sillad", root); g.AddComponent<SkyLod>().Set(g, null, SKY_PESA);
        }
    }

    /// taevasaare detail: lähedal detailne võrk, kaugel lihtne (või mitte midagi)
    public class SkyLod : MonoBehaviour
    {
        GameObject near, far; Vector3 c; float t;
        public void Set(GameObject n, GameObject f, Vector3 center) { near = n; far = f; c = center; Apply(true); }
        void Apply(bool force)
        {
            var cam = CamRig.I != null && CamRig.I.Cam != null ? CamRig.I.Cam.transform.position : Vector3.zero; bool isNear = (cam - c).sqrMagnitude < Lohesaar.SKY_LOD * Lohesaar.SKY_LOD;
            var r = near.GetComponent<Renderer>(); if (r != null && (force || r.enabled != isNear)) r.enabled = isNear; if (far != null && far.activeSelf == isNear) far.SetActive(!isNear);
        }
        void Update() { t -= Time.unscaledDeltaTime; if (t > 0) return; t = .25f; Apply(false); }
    }
}
