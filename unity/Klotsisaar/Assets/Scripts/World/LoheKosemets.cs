// O-267 Kosemets Otti Gemini piltide järgi (tools/saar/lohesaar/kosemets_gemini/1..5):
// kolmeastmeline kosk samblastel kaljuastmetel tiikidega, kose taga koobas helendavate seente, kristallide ja kirstuga, jõgi astumiskivide ja vesirattaga,
// 3 hiidpuud puumajadega (õlgkatusega ümarmaja, kõrge tornimaja, puitmaja), rippsild, köisrada korviga, torukujuline keerdliumägi tiiki, redelid, laternad, sõnajalad, seened.
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Lohesaar
    {
        public static readonly Vector2 KOSE = new Vector2(-172, 148), KOSE_TIIK = new Vector2(-165, 137);
        static readonly Vector2[] KOSE_JOGI = { new Vector2(-165, 137), new Vector2(-160, 131), new Vector2(-155, 127), new Vector2(-149, 125), new Vector2(-143, 127) };
        static readonly Vector2[] KOSE_PUU = { new Vector2(-184, 126), new Vector2(-177, 112), new Vector2(-150, 145) };

        void Kosemets()
        {
            var f = KOSE; float g = H(f.x, f.y); var nk = Near(f.x, f.y); var fk = Far(f.x, f.y); var dir = (KOSE_TIIK - f).normalized; var d3 = new Vector3(dir.x, 0, dir.y); var sd = new Vector3(-dir.y, 0, dir.x);
            // 3 kaljuastet (ülemine taga) + samblased pealsed + kosk iga astme serval
            float[] hgt = { 13f, 8.5f, 4.2f }; float[] back = { 0f, 4.5f, 8.5f };
            for (int i = 0; i < 3; i++)
            {
                var c = new Vector3(f.x, g, f.y) + d3 * back[i]; float w = 9 - i * .8f, dep = 5.2f;
                var bm = nk.M; nk.M = Matrix4x4.TRS(c, Quaternion.LookRotation(d3), Vector3.one);
                nk.Box(new Vector3(-w, -1.5f, -dep), new Vector3(w, hgt[i], dep * .5f), KC.MuruTume, KC.Kalju3, false);
                for (int b = 0; b < 6; b++) nk.Ball(new Vector3(-w + b * w * .4f, hgt[i] * .5f, dep * .45f + (b % 2) * .3f), new Vector3(1.8f, hgt[i] * .45f, 1.1f), 6, b % 2 == 0 ? KC.Kalju : KC.Kalju3);
                for (int b = 0; b < 5; b++) nk.Ball(new Vector3(-w * .8f + b * w * .4f, hgt[i] + .2f, dep * .3f), new Vector3(1.4f, .5f, 1.1f), 6, KC.Poosas);
                // 26.11 (Ott: „kaota kandilised servad looduses“): kivimürakad külgedele ja nurkadele, et astme kast ei paistaks
                for (int sdn = -1; sdn <= 1; sdn += 2) for (int b = 0; b < 4; b++) { float zz = -dep + b * dep * .5f, yy = hgt[i] * (.25f + .2f * (b % 2)); nk.Ball(new Vector3(sdn * (w + .2f), yy, zz), new Vector3(1.3f, hgt[i] * .42f, 1.7f), 6, b % 2 == 0 ? KC.Kalju3 : KC.Kalju); nk.Ball(new Vector3(sdn * (w - .4f), hgt[i] - .1f, zz), new Vector3(1.5f, .7f, 1.6f), 6, KC.MuruTume); }
                for (int b = 0; b < 7; b++) nk.Ball(new Vector3(-w + b * w / 3f, hgt[i] - .15f, dep * .5f - .1f), new Vector3(1.2f, .6f, .8f), 6, b % 2 == 0 ? KC.Kalju : KC.MuruTume);
                nk.M = bm;
                fk.Box(c + new Vector3(-w, -1.5f, -w), c + new Vector3(w, hgt[i], w * .5f), KC.MuruTume, KC.Kalju3, false);
                var edge = c + d3 * (dep * .5f + .2f) + Vector3.up * hgt[i]; Waterfall(nk, edge, d3, 3.2f - i * .3f, hgt[i] - (i < 2 ? hgt[i + 1] : 0) + .4f);
                if (i < 2) { var pool = c + d3 * (dep * .5f + 2.2f) + Vector3.up * (hgt[i + 1] + .05f); nk.Cyl(pool + Vector3.down * .1f, 2.4f, .18f, 12, KC.Kalju2, KC.LimusSin); }
                var blk = new Rect(c.x - w, c.z - w, 2 * w, 2 * w); block.Add(new Rect(c.x - w * .8f, c.z - w * .8f, w * 1.6f, w * 1.6f));
            }
            // koobas alumise astme sees kose taga: tume kaar, helendavad seened, kristallid, kirst, laternad
            var cave = new Vector3(f.x, g, f.y) + d3 * (back[2] + 2.7f) + sd * 2.6f; var cbm = nk.M; nk.M = Matrix4x4.TRS(cave, Quaternion.LookRotation(d3), Vector3.one);
            for (int i = 0; i < 10; i++) { float a0 = Mathf.PI * i / 10, a1 = Mathf.PI * (i + 1) / 10; TriOut(nk, new Vector3(0, 0, .05f), new Vector3(Mathf.Cos(a0) * 1.8f, Mathf.Sin(a0) * 2.6f, .05f), new Vector3(Mathf.Cos(a1) * 1.8f, Mathf.Sin(a1) * 2.6f, .05f), Vector3.forward, KC.Must); }
            for (int m = 0; m < 7; m++) { var p = new Vector3((m - 3) * .55f, 0, .6f + (m % 2) * .4f); float hh = .3f + (m % 3) * .2f; nk.Cyl(p, .05f, hh, 5, KC.Aar, KC.Aar); nk.Ball(p + Vector3.up * hh, new Vector3(.24f, .1f, .24f), 6, KC.LimusSin); nk.Glass(p + new Vector3(-.05f, hh - .04f, -.05f), p + new Vector3(.05f, hh + .02f, .05f)); }
            nk.Box(new Vector3(-1.4f, 0, .3f), new Vector3(-.6f, .55f, .8f), KC.PuitTume, KC.Puit, false); nk.Box(new Vector3(-1.45f, .55f, .28f), new Vector3(-.55f, .7f, .82f), KC.Metall, KC.PuitTume, false);
            for (int q = 0; q < 3; q++) { var bm2 = nk.M; nk.M = bm2 * Matrix4x4.TRS(new Vector3(1.2f + q * .3f, 0, .5f), Quaternion.Euler(0, q * 40, (q - 1) * 15), Vector3.one); nk.Box(new Vector3(-.15f, 0, -.15f), new Vector3(.15f, 1f + q * .3f, .15f), KC.Katus3, KC.LimusSin, false); nk.M = bm2; }
            nk.M = cbm;
            // jõgi astumiskividega + vesiratas
            for (int i = 0; i + 1 < KOSE_JOGI.Length; i++)
            {
                var a = KOSE_JOGI[i]; var b = KOSE_JOGI[i + 1]; var t = (b - a).normalized; var n = new Vector2(-t.y, t.x);
                if (i == 1) for (int s = -1; s <= 1; s++) { var p = (a + b) * .5f + n * s * 1.2f; var k2 = Near(p.x, p.y); k2.Cyl(new Vector3(p.x, H(p.x, p.y) - .1f, p.y), .5f, .35f, 8, KC.Kalju2, KC.MuruTume); }
                for (int r = 0; r < 4; r++) { var p = Vector2.Lerp(a, b, r / 4f) + n * (r % 2 == 0 ? 2.2f : -2.2f); var k2 = Near(p.x, p.y); k2.Ball(new Vector3(p.x, H(p.x, p.y) + .1f, p.y), new Vector3(.6f, .3f, .5f), 6, KC.Kalju); }
            }
            { var wp = KOSE_JOGI[2] + new Vector2(0, 2.2f); var k2 = Near(wp.x, wp.y); var c = new Vector3(wp.x, H(wp.x, wp.y) + 1.4f, wp.y); var ax = Vector3.right;
                for (int i = 0; i < 10; i++) { float a0 = i * Mathf.PI / 5, a1 = (i + 1) * Mathf.PI / 5; var p0 = c + new Vector3(0, Mathf.Sin(a0), Mathf.Cos(a0)) * 1.4f; var p1 = c + new Vector3(0, Mathf.Sin(a1), Mathf.Cos(a1)) * 1.4f; Beam(k2, p0, p1, .14f, KC.PuitTume); Beam(k2, c, p0, .08f, KC.Puit); k2.Box(p0 + new Vector3(-.35f, -.04f, -.04f), p0 + new Vector3(.35f, .04f, .04f) + (p0 - c).normalized * .45f, KC.Puit, KC.Puit, false); }
                k2.Cyl(c + new Vector3(-.5f, 0, 0) + Vector3.down * 1.5f, .12f, 1.6f, 5, KC.PuitTume, KC.PuitTume); }
            // hiidpuud puumajadega
            var plat = new List<Vector3>();
            for (int i = 0; i < KOSE_PUU.Length; i++)
            {
                var p = KOSE_PUU[i]; var k2 = Near(p.x, p.y); var b = new Vector3(p.x, H(p.x, p.y) - .5f, p.y); float ph = 8f + i * 1.2f;
                Taper(k2, b, 2.6f, 1.9f, ph + 6, 10, KC.Koor, i * .4f); for (int r = 0; r < 5; r++) { float a = r * 1.26f + i; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Limb(k2, b + d * 2f + Vector3.up * 1.6f, b + d * 4.2f + Vector3.down * .3f, .7f, .25f, KC.Koor, 6); }
                for (int m = 0; m < 4; m++) { float a = m * 1.6f + i; k2.Ball(b + new Vector3(Mathf.Cos(a) * 2.1f, 2 + m * 2.5f, Mathf.Sin(a) * 2.1f), new Vector3(.9f, 1.4f, .9f), 6, KC.Poosas); }
                k2.Cyl(b + Vector3.up * ph, 4.2f, .35f, 14, KC.PuitTume, KC.Puit); for (int r = 0; r < 14; r++) { float a = r * Mathf.PI * 2 / 14; Limb(k2, b + Vector3.up * ph + new Vector3(Mathf.Cos(a) * 4.1f, 0, Mathf.Sin(a) * 4.1f), b + Vector3.up * (ph + 1) + new Vector3(Mathf.Cos(a) * 4.1f, 0, Mathf.Sin(a) * 4.1f), .06f, .05f, KC.PuitTume, 4); }
                for (int r = 0; r < 4; r++) { float a = r * 1.57f + .4f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Limb(k2, b + d * 2f + Vector3.up * (ph - 3), b + d * 3.6f + Vector3.up * ph, .22f, .18f, KC.PuitTume, 5); }
                var hc = b + Vector3.up * (ph + .35f) + new Vector3(1.2f, 0, .6f);
                if (i == 0) { Taper(k2, hc, 1.9f, 1.8f, 2.4f, 12, KC.Krohv0, 0); Cone(k2, hc + Vector3.up * 2.4f, 2.6f, 2.2f, 12, KC.Oled, 0); RoundWin(k2, hc + new Vector3(-1.85f, 1.3f, 0), Vector3.left, .4f); Win(k2, hc + new Vector3(0, 1f, -1.88f), Vector3.back, .8f, 1.6f, KC.Uks); }
                else if (i == 1) { Taper(k2, hc, 1.4f, 1.2f, 4.6f, 8, KC.Puit, 0); Cone(k2, hc + Vector3.up * 2.2f, 2f, .9f, 8, KC.Katus4, 0); Cone(k2, hc + Vector3.up * 4.6f, 1.7f, 2.4f, 8, KC.Katus4, 0); Win(k2, hc + new Vector3(0, 3.4f, -1.25f), Vector3.back, .5f, .7f, KC.Aken); Win(k2, hc + new Vector3(0, 1f, -1.36f), Vector3.back, .8f, 1.6f, KC.Uks); }
                else { k2.Box(hc + new Vector3(-1.6f, 0, -1.4f), hc + new Vector3(1.6f, 2.3f, 1.4f), KC.Puit, KC.Puit, false); var bm = k2.M; k2.M = Matrix4x4.TRS(hc, Quaternion.identity, Vector3.one); Gable(k2, 0, 0, 3.2f, 2.8f, 2.3f, 1.4f, .3f, KC.Oled, KC.Puit, true); k2.M = bm; RoundWin(k2, hc + new Vector3(.6f, 1.3f, -1.43f), Vector3.back, .35f); Win(k2, hc + new Vector3(-.7f, 1f, -1.43f), Vector3.back, .8f, 1.6f, KC.Uks); }
                // redel maast platvormile, latern
                var lb = b + new Vector3(-2.9f, .5f, -1.2f); for (int s = -1; s <= 1; s += 2) Beam(k2, lb + new Vector3(0, 0, s * .3f), lb + new Vector3(-.6f, ph, s * .3f), .08f, KC.Puit);
                for (int s = 1; s < ph * 2.5f; s++) { var q = lb + new Vector3(-.6f * s / (ph * 2.5f), s / 2.5f, 0); k2.Box(q + new Vector3(-.04f, -.03f, -.3f), q + new Vector3(.04f, .03f, .3f), KC.Puit, KC.Puit, false); }
                var lt = b + Vector3.up * (ph - .3f) + new Vector3(3.4f, 0, -2.2f); Beam(k2, lt + Vector3.up * .8f, lt, .02f, KC.Must); k2.Glass(lt + new Vector3(-.15f, -.45f, -.15f), lt + new Vector3(.15f, 0, .15f));
                if (KitOut != null && !Env.Hide("vanapuukit")) { KitOut.Add(new KeyValuePair<string, Matrix4x4>("CommonTree_1#lehed", Matrix4x4.TRS(b + Vector3.up * (ph + 7 - 14f), Quaternion.Euler(0, i * 77, 0), Vector3.one * 3f))); KitOut.Add(new KeyValuePair<string, Matrix4x4>("CommonTree_2#lehed", Matrix4x4.TRS(b + Vector3.up * (ph + 9.5f - 12f) + new Vector3(2.5f, 0, 1), Quaternion.Euler(0, i * 131 + 40, 0), Vector3.one * 2.5f))); } /* 27.11 võra päris lehestikust (kerad nägid välja nagu ajud) */
                else { k2.Ball(b + Vector3.up * (ph + 7), new Vector3(7, 4.5f, 7), 10, KC.Leht); k2.Ball(b + Vector3.up * (ph + 9) + new Vector3(2.5f, 0, 1), new Vector3(5, 3.5f, 5), 9, KC.LehtTume); }
                var fp = Far(p.x, p.y); fp.Cyl(b, 2.2f, ph + 6, 5, KC.Koor, KC.Koor); fp.Ball(b + Vector3.up * (ph + 7), new Vector3(7, 4.5f, 7), 6, KC.Leht);
                trunks.Add(new Vector3(p.x, 2.8f, p.y)); Trees++; plat.Add(b + Vector3.up * (ph + .35f));
            }
            RopeBridge(Near(KOSE_PUU[0].x, KOSE_PUU[0].y), plat[0] + (plat[1] - plat[0]).normalized * 4f, plat[1] - (plat[1] - plat[0]).normalized * 4f, 1.4f, 1.6f);
            // köisrada puult 1 puule 3 üle jõe, korv
            { var a = plat[0] + Vector3.up * 3.2f + (plat[2] - plat[0]).normalized * 2f; var b = plat[2] + Vector3.up * 2.2f - (plat[2] - plat[0]).normalized * 2f; var k2 = Near(KOSE_PUU[0].x, KOSE_PUU[0].y);
                Beam(k2, a, b, .05f, KC.Must); var bk = Vector3.Lerp(a, b, .35f) + Vector3.down * .3f; Beam(k2, bk, bk + Vector3.down * 1.2f, .03f, KC.Koor); k2.Cyl(bk + Vector3.down * 1.9f, .5f, .7f, 9, KC.Puit, KC.PuitTume); }
            // torukujuline keerdliumägi puult 3 tiiki
            { var p0 = plat[2] + new Vector3(3.6f, 0, -.5f); var k2 = Near(KOSE_PUU[2].x, KOSE_PUU[2].y); var c = p0 + new Vector3(2.2f, 0, 0); float H0 = p0.y - H(c.x, c.z) - .4f; const int N = 26;
                System.Func<float, Vector3> S = t => c + new Vector3(Mathf.Cos(t * 6.5f + Mathf.PI) * 2.2f, -t * H0, Mathf.Sin(t * 6.5f + Mathf.PI) * 2.2f) + new Vector3(t * 3.5f, 0, 0);
                for (int i = 0; i < N; i++) { var a = S(i / (float)N); var b = S((i + 1) / (float)N); Limb(k2, a, b, .65f, .65f, KC.Puit, 8); if (i % 5 == 2) Limb(k2, new Vector3(a.x, H(a.x, a.z), a.z), a, .1f, .1f, KC.PuitTume, 4); }
                var e = S(1); var pd = new Vector3(e.x + 1.4f, H(e.x, e.z), e.z); k2.Cyl(pd + Vector3.down * .15f, 2f, .25f, 12, KC.Kalju2, KC.LimusSin); }
            // sõnajalad, seened, laternad, rada
            for (int k = 0; k < 70; k++)
            {
                float a = U.Hash(k, 1, 995) * Mathf.PI * 2, r = 6 + U.Hash(k, 2, 995) * 26; var p = new Vector2(-165, 132) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; var k2 = Near(p.x, p.y);
                if (k2 == null || !Free(p.x, p.y, .6f) || NearTree(p, 3f)) continue; float y = H(p.x, p.y);
                if (k % 3 == 0) { for (int m = 0; m < 3; m++) { var q = new Vector3(p.x + m * .3f, y, p.y + (m % 2) * .25f); float hh = .25f + m * .12f; k2.Cyl(q, .05f, hh, 5, KC.Aar, KC.Aar); k2.Ball(q + Vector3.up * hh, new Vector3(.2f, .1f, .2f), 6, k % 2 == 0 ? KC.Katus4 : KC.LimusSin); } }
                else for (int fr = 0; fr < 6; fr++) { float fa = fr * 1.05f + k; var d = new Vector3(Mathf.Cos(fa), 0, Mathf.Sin(fa)); var root = new Vector3(p.x, y, p.y); TriOut(k2, root, root + d * 1.1f + Vector3.up * .7f + new Vector3(-d.z, 0, d.x) * .25f, root + d * 1.1f + Vector3.up * .7f - new Vector3(-d.z, 0, d.x) * .25f, Vector3.up, KC.LehtTume); TriOut(k2, root, root + d * 1.1f + Vector3.up * .7f + new Vector3(-d.z, 0, d.x) * .25f, root + d * 1.1f + Vector3.up * .7f - new Vector3(-d.z, 0, d.x) * .25f, Vector3.down, KC.LehtTume); }
            }
            VPath(new Vector2(-150, 118), new Vector2(-158, 128), 1f); VPath(new Vector2(-158, 128), new Vector2(-170, 124), .9f);
            foreach (var lp in new[] { new Vector2(-153, 122), new Vector2(-163, 127), new Vector2(-171, 120) }) Lantern(lp);
        }

        /// Kosemetsa vesi (tiik, jõgi, liumäe tiik) eraldi võrgus nagu Peegeljärv – kutsutakse pärast juurt
        void KoseVesi(Transform root)
        {
            var mb = new MeshB(); System.Action<Vector2, float> Disc = (c, r) => { var cc = new Vector3(c.x, H(c.x, c.y) + .12f, c.y); for (int i = 0; i < 14; i++) { float a0 = i * Mathf.PI * 2 / 14, a1 = (i + 1) * Mathf.PI * 2 / 14; mb.Quad(cc, cc + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), cc + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r), cc, Vector3.up, new Rect(0, 0, .5f, .5f)); } };
            Disc(KOSE_TIIK, 3.6f); Disc(KOSE_JOGI[KOSE_JOGI.Length - 1], 3.2f); LoheElu.Udu.Add(new Vector3(KOSE_TIIK.x, H(KOSE_TIIK.x, KOSE_TIIK.y) + .4f, KOSE_TIIK.y)); // 27.11 O-276 kose veeudu
            for (int i = 0; i + 1 < KOSE_JOGI.Length; i++)
            {
                var a = KOSE_JOGI[i]; var b = KOSE_JOGI[i + 1]; var t = (b - a).normalized; var n = new Vector2(-t.y, t.x) * 1.8f;
                System.Func<Vector2, Vector3> P = q => new Vector3(q.x, H(q.x, q.y) + .1f, q.y);
                mb.Quad(P(a - n), P(b - n), P(b + n), P(a + n), Vector3.up, new Rect(0, 0, .5f, 1f));
            }
            var g = mb.Go("kosemetsa_vesi", root, Mats.Water(new Color(.3f, .75f, .78f))); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
