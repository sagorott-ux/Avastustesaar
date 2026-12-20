// O-267 Lumetipp Otti Gemini piltide järgi (tools/saar/lohesaar/lumetipp_gemini/1..5):
// lumine mägi lumiste kuuskedega, tipu tasandikul palkmaja lumekatuse, purikate ja soojade akendega, kakaoputka triibulise varikatusega, lumememm salliga, iglud,
// puidust kelgurenn kurvidega alla jäätunud järvele (latern iga kurvi juures), järvel jäämaja, värviliste toolidega suusalift, teleskoobiplatvorm, aiad.
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Lohesaar
    {
        public static readonly Vector2 LT_MAJA = new Vector2(150, 147), LT_JARV = new Vector2(176, 122);
        public const float LT_PLATOO = 36f;
        static readonly Vector2[] LT_RENN = { new Vector2(146, 139), new Vector2(150, 132), new Vector2(160, 133), new Vector2(162, 126), new Vector2(155, 120), new Vector2(158, 113), new Vector2(168, 114) };

        void Lumetipp()
        {
            // palkmaja
            var m = LT_MAJA; var nk = Near(m.x, m.y); var fk = Far(m.x, m.y); float y = H(m.x, m.y);
            nk.M = Matrix4x4.TRS(new Vector3(m.x, y, m.y), Quaternion.Euler(0, 200, 0), Vector3.one);
            nk.Box(new Vector3(-3.6f, -.6f, -2.8f), new Vector3(3.6f, 3.4f, 2.8f), KC.Puit, KC.Puit, false);
            for (int i = 0; i < 8; i++) nk.Box(new Vector3(-3.7f, i * .45f - .2f, -2.9f), new Vector3(3.7f, i * .45f - .08f, 2.9f), KC.PuitTume, KC.PuitTume, false); // palgid
            Gable(nk, 0, 0, 7.2f, 5.6f, 3.4f, 2.6f, .7f, KC.Vaht, KC.Puit, true);
            nk.Box(new Vector3(-1.2f, 3.4f, -3.4f), new Vector3(1.2f, 5f, -1.8f), KC.Puit, KC.Puit, false); Gable(nk, 0, -2.6f, 2.4f, 1.6f, 5f, 1.1f, .3f, KC.Vaht, KC.Puit, false);
            Chimney(nk, 2.2f, 1f, 4f, 7.2f);
            foreach (var w in new[] { new Vector3(-2.2f, 1.6f, -2.86f), new Vector3(2.2f, 1.6f, -2.86f), new Vector3(0, 4.2f, -3.42f) }) { nk.Glass(w + new Vector3(-.45f, -.5f, -.03f), w + new Vector3(.45f, .5f, .03f)); nk.Box(w + new Vector3(-.55f, -.6f, -.06f), w + new Vector3(.55f, -.5f, .02f), KC.PuitTume, KC.PuitTume, false); }
            Win(nk, new Vector3(0, 1.05f, -2.88f), Vector3.back, 1.1f, 2.1f, KC.Uks); nk.Box(new Vector3(-2.4f, -.6f, -4.2f), new Vector3(2.4f, .05f, -2.8f), KC.Puit, KC.PuitTume, false);
            for (int i = 0; i < 14; i++) { float x = -3.9f + i * .6f, L = .3f + (i % 3) * .25f; TriOut(nk, new Vector3(x - .08f, 3.35f, -3.5f), new Vector3(x + .08f, 3.35f, -3.5f), new Vector3(x, 3.35f - L, -3.5f), Vector3.back, KC.Aar); }
            for (int i = 0; i < 6; i++) nk.Cyl(new Vector3(2.9f + (i % 2) * .4f, -.5f + (i / 2) * .35f, -3.4f), .17f, .9f, 6, KC.Koor, KC.Puit); // küttepuud
            nk.M = Matrix4x4.identity; block.Add(new Rect(m.x - 4.2f, m.y - 4.2f, 8.4f, 8.4f)); fk.Box(new Vector3(m.x - 3.6f, y - .6f, m.y - 3.6f), new Vector3(m.x + 3.6f, y + 5.5f, m.y + 3.6f), KC.Vaht, KC.Puit, false);
            // kakaoputka triibulise varikatusega
            var kp = m + new Vector2(-6.5f, -3); float ky = H(kp.x, kp.y); nk.M = Matrix4x4.TRS(new Vector3(kp.x, ky, kp.y), Quaternion.Euler(0, 210, 0), Vector3.one);
            nk.Box(new Vector3(-1.3f, -.2f, -.5f), new Vector3(1.3f, 1f, .5f), KC.Puit, KC.PuitTume, false); for (int i = 0; i < 2; i++) nk.Cyl(new Vector3(i == 0 ? -1.2f : 1.2f, -.2f, .4f), .07f, 2.6f, 5, KC.Triip, KC.Triip);
            QuadOut(nk, new Vector3(-1.5f, 2.6f, .6f), new Vector3(1.5f, 2.6f, .6f), new Vector3(1.5f, 2.1f, -.9f), new Vector3(-1.5f, 2.1f, -.9f), new Vector3(0, 1, -.3f), KC.Triip, -1);
            for (int i = 0; i < 3; i++) nk.Cyl(new Vector3(-.6f + i * .6f, 1f, -.1f), .12f, .22f, 7, KC.KlotsPun, KC.PuitTume);
            nk.M = Matrix4x4.identity;
            // lumememm, iglud
            var sm = m + new Vector2(5.5f, -5f); float sy = H(sm.x, sm.y); var sb = new Vector3(sm.x, sy, sm.y);
            nk.Ball(sb + Vector3.up * .7f, Vector3.one * .9f, 10, KC.Pilv); nk.Ball(sb + Vector3.up * 1.9f, Vector3.one * .65f, 9, KC.Pilv); nk.Ball(sb + Vector3.up * 2.8f, Vector3.one * .45f, 8, KC.Pilv);
            nk.Cyl(sb + Vector3.up * 2.3f, .52f, .22f, 10, KC.Oled, KC.Oled); var bm = nk.M; nk.M = Matrix4x4.TRS(sb + new Vector3(0, 2.82f, -.42f), Quaternion.Euler(-90, 0, 0), Vector3.one); Cone(nk, Vector3.zero, .08f, .4f, 6, KC.Katus4, 0); nk.M = bm;
            for (int e = -1; e <= 1; e += 2) { nk.Ball(sb + new Vector3(e * .15f, 2.95f, -.4f), Vector3.one * .05f, 4, KC.Must); Limb(nk, sb + new Vector3(e * .6f, 2f, 0), sb + new Vector3(e * 1.3f, 2.5f, 0), .04f, .02f, KC.Koor, 4); }
            for (int g = 0; g < 2; g++) { var ip = m + new Vector2(g == 0 ? -7f : 8f, g == 0 ? 4f : 3f); var ib = new Vector3(ip.x, H(ip.x, ip.y) - .1f, ip.y); Dome(nk, ib, new Vector3(2.2f, 1.9f, 2.2f), 12, KC.Pilv); nk.M = Matrix4x4.TRS(ib + new Vector3(0, 0, -2f), Quaternion.identity, Vector3.one); Dome(nk, Vector3.zero, new Vector3(.8f, .9f, 1f), 8, KC.Pilv); nk.M = Matrix4x4.identity; block.Add(new Rect(ip.x - 2f, ip.y - 2f, 4f, 4f)); }
            // kelgurenn: puidust renn kurvidega platoolt järvele, laternad
            var pts = new List<Vector2>(); Smooth(LT_RENN, pts);
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[i + 1]; var ta = (pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized; var tb = (pts[Mathf.Min(pts.Count - 1, i + 2)] - pts[i]).normalized;
                var na = new Vector2(-ta.y, ta.x) * 1.1f; var nb = new Vector2(-tb.y, tb.x) * 1.1f; var k2 = Near(a.x, a.y); if (k2 == null) continue; vPaths.Add(new Vector4(a.x, a.y, b.x, b.y));
                System.Func<Vector2, float, Vector3> P = (q, up) => new Vector3(q.x, H(q.x, q.y) + up, q.y);
                QuadOut(k2, P(a - na, .3f), P(a + na, .3f), P(b + nb, .3f), P(b - nb, .3f), Vector3.up, KC.Vaht, -1);
                for (int s = -1; s <= 1; s += 2) { var o3 = new Vector3(na.x, 0, na.y) * s; QuadOut(k2, P(a + na * s, -.2f), P(b + nb * s, -.2f), P(b + nb * s, .95f), P(a + na * s, .95f), o3, KC.Puit, -1); QuadOut(k2, P(a + na * s, -.2f), P(b + nb * s, -.2f), P(b + nb * s, .95f), P(a + na * s, .95f), -o3, KC.Puit, -1); QuadOut(k2, P(a + na * s * 1.08f, .95f), P(b + nb * s * 1.08f, .95f), P(b + nb * s * .92f, .95f), P(a + na * s * .92f, .95f), Vector3.up, KC.Vaht, -1); }
                if (i % 6 == 3) { var lp = a + na * 1.6f; float ly = H(lp.x, lp.y); Limb(k2, new Vector3(lp.x, ly, lp.y), new Vector3(lp.x, ly + 1.6f, lp.y), .06f, .05f, KC.PuitTume, 4); k2.Glass(new Vector3(lp.x - .14f, ly + 1.6f, lp.y - .14f), new Vector3(lp.x + .14f, ly + 2f, lp.y + .14f)); }
            }
            { var s0 = LT_RENN[0]; var k2 = Near(s0.x, s0.y); var sl = new Vector3(s0.x, H(s0.x, s0.y) + .45f, s0.y); for (int s = -1; s <= 1; s += 2) Beam(k2, sl + new Vector3(s * .35f, 0, -.8f), sl + new Vector3(s * .35f, 0, .8f), .06f, KC.PuitTume); k2.Box(sl + new Vector3(-.45f, .15f, -.6f), sl + new Vector3(.45f, .25f, .6f), KC.Puit, KC.Puit, false); }
            // jäätunud järv + jäämaja + teleskoobiplatvorm
            var j = LT_JARV; var jk = Near(j.x, j.y); float jy = H(j.x, j.y);
            for (int i = 0; i < 18; i++) { float a0 = i * Mathf.PI * 2 / 18, a1 = (i + 1) * Mathf.PI * 2 / 18; float r0 = 9 + Mathf.Sin(a0 * 3) * .8f, r1 = 9 + Mathf.Sin(a1 * 3) * .8f; TriOut(jk, new Vector3(j.x, jy + .08f, j.y), new Vector3(j.x + Mathf.Cos(a0) * r0, H(j.x + Mathf.Cos(a0) * r0, j.y + Mathf.Sin(a0) * r0) + .08f, j.y + Mathf.Sin(a0) * r0), new Vector3(j.x + Mathf.Cos(a1) * r1, H(j.x + Mathf.Cos(a1) * r1, j.y + Mathf.Sin(a1) * r1) + .08f, j.y + Mathf.Sin(a1) * r1), Vector3.up, KC.LimusSin); }
            var ih = new Vector3(j.x + 3, jy + .1f, j.y + 2); jk.Box(ih + new Vector3(-1.1f, 0, -1f), ih + new Vector3(1.1f, 1.8f, 1f), KC.Puit, KC.Puit, false); jk.M = Matrix4x4.TRS(ih, Quaternion.identity, Vector3.one); Gable(jk, 0, 0, 2.2f, 2f, 1.8f, .9f, .3f, KC.Vaht, KC.Puit, true); jk.M = Matrix4x4.identity; jk.Glass(ih + new Vector3(-.3f, .6f, -1.04f), ih + new Vector3(.3f, 1.2f, -1.0f));
            var tp = j + new Vector2(-6, -9); var tk = Near(tp.x, tp.y); float ty = H(tp.x, tp.y); tk.Box(new Vector3(tp.x - 2, ty - .2f, tp.y - 1.5f), new Vector3(tp.x + 2, ty + .5f, tp.y + 1.5f), KC.Puit, KC.PuitTume, false);
            var tc = new Vector3(tp.x + .8f, ty + 1.6f, tp.y); for (int l = 0; l < 3; l++) { float a = l * 2.1f; Beam(tk, tc, new Vector3(tp.x + .8f + Mathf.Cos(a) * .6f, ty + .5f, tp.y + Mathf.Sin(a) * .6f), .05f, KC.PuitTume); } Limb(tk, tc + new Vector3(-.5f, -.2f, 0), tc + new Vector3(.8f, .7f, 0), .09f, .14f, KC.Kuld, 7);
            // suusalift: postid, tross, värvilised toolid
            var la = j + new Vector2(-2, 9); var lb = m + new Vector2(9, -1); float yl0 = H(la.x, la.y), yl1 = H(lb.x, lb.y);
            for (int i = 0; i <= 3; i++) { var p = Vector2.Lerp(la, lb, i / 3f); var k2 = Near(p.x, p.y); float py = H(p.x, p.y); Beam(k2, new Vector3(p.x, py - .5f, p.y), new Vector3(p.x, py + 6, p.y), .3f, KC.Metall); Beam(k2, new Vector3(p.x - 1, py + 6, p.y), new Vector3(p.x + 1, py + 6, p.y), .2f, KC.Metall); }
            var ca = new Vector3(la.x, yl0 + 6, la.y); var cb = new Vector3(lb.x, yl1 + 6, lb.y); var lk = Near(la.x, la.y); Beam(lk, ca, cb, .05f, KC.Must); var chc = new[] { KC.KlotsPun, KC.KlotsKol, KC.KlotsRoh, KC.KlotsSin, KC.Krohv4 };
            for (int i = 1; i < 8; i++) { var c = Vector3.Lerp(ca, cb, i / 8f); var k2 = Near(c.x, c.z); Beam(k2, c, c + Vector3.down * 1.4f, .04f, KC.Metall); k2.Box(c + new Vector3(-.5f, -1.6f, -.3f), c + new Vector3(.5f, -1.45f, .3f), chc[i % 5], chc[i % 5], false); k2.Box(c + new Vector3(-.5f, -1.45f, .2f), c + new Vector3(.5f, -.9f, .3f), chc[i % 5], chc[i % 5], false); }
            // lumised kuused mäel
            for (int k = 0, n = 0; k < 400 && n < 55; k++)
            {
                float a = U.Hash(k, 1, 997) * Mathf.PI * 2, r = 8 + U.Hash(k, 2, 997) * 42; var p = RegPos[5] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!Free(p.x, p.y, 1.5f) || VNearPath(p, 2.5f) || (p - LT_JARV).magnitude < 11 || (p - m).magnitude < 11 || Slope(p.x, p.y) > .9f) continue;
                var k2 = Near(p.x, p.y); var f2 = Far(p.x, p.y); if (k2 == null) continue; float py = H(p.x, p.y) - .2f, s = .8f + U.Hash(k, 3, 997) * .6f;
                k2.Cyl(new Vector3(p.x, py, p.y), .22f * s, 1.2f * s, 5, KC.Koor, KC.Koor);
                for (int l = 0; l < 3; l++) { float yy = py + (1 + l * 1.3f) * s, rr = (1.7f - l * .45f) * s; Cone(k2, new Vector3(p.x, yy, p.y), rr, 1.9f * s, 7, KC.LehtTume, l); Cone(k2, new Vector3(p.x, yy + .35f * s, p.y), rr * .78f, 1.6f * s, 7, KC.Vaht, l + .2f); }
                Cone(f2, new Vector3(p.x, py + .8f * s, p.y), 1.6f * s, 4.5f * s, 4, KC.Vaht, 0); trunks.Add(new Vector3(p.x, .35f * s, p.y)); Trees++; n++;
            }
        }
    }
}
