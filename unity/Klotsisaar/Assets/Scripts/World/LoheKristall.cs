// O-267 Kristallimägi Otti Gemini piltide järgi (tools/saar/lohesaar/kristallimagi_gemini/1..5):
// kivine mägi suurte kaljumunakatega, tipus helendav kristallikobar (sinine, roosa, lilla), kaks korda ümber mäe keerduv rööbastee lampidega,
// jaamas värviline vedur 3 kristallivankriga, õlgkatusega katusealune sorteerimislauaga, ümara uksega kaevurimaja, rööpapööraja hoob, lipud,
// kaevanduse suud puitraamiga, vesiratas väikese jõega, redelid, kristallivõrsed.
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Lohesaar
    {
        public static readonly Vector2 KM_TIPP = new Vector2(0, 195), KM_JAAM = new Vector2(6, 141);

        void Crystals()
        {
            var t = KM_TIPP;
            // kaljumunakad nõlval (pilt 1: mägi on suurtest ümaratest kividest)
            for (int i = 0; i < 46; i++)
            {
                float a = i * 2.39996f, r = 6 + (i % 9) * 5.5f; var p = t + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if ((p - KM_JAAM).magnitude < 12) continue;
                var nk = Near(p.x, p.y); var fk = Far(p.x, p.y); if (nk == null) continue; float y = H(p.x, p.y), s = 5.5f - r * .05f + (i % 3);
                nk.Ball(new Vector3(p.x, y - s * .25f, p.y), new Vector3(s, s * .8f, s), 7, i % 3 == 0 ? KC.Kalju2 : KC.Kalju); if (i % 3 == 0) fk.Ball(new Vector3(p.x, y - s * .25f, p.y), new Vector3(s, s * .8f, s), 5, KC.Kalju);
            }
            // tipu kristallikobar
            { var nk = Near(t.x, t.y); var fk = Far(t.x, t.y); float y = H(t.x, t.y) - 1; var cols = new[] { KC.LimusSin, KC.Krohv4, KC.Katus3, KC.LimusSin, KC.Krohv3, KC.Krohv4, KC.Katus3 };
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.4f, r = i == 0 ? 0 : 1.8f + (i % 3) * 1.2f, hh = i == 0 ? 16 : 7 + (i % 4) * 2.5f, w = i == 0 ? 2.2f : 1.1f + (i % 2) * .4f;
                    var b = new Vector3(t.x + Mathf.Cos(a) * r, y, t.y + Mathf.Sin(a) * r); var bm = nk.M; nk.M = Matrix4x4.TRS(b, Quaternion.Euler(Mathf.Sin(a) * r * 4, a * 30, -Mathf.Cos(a) * r * 4), Vector3.one);
                    Taper(nk, Vector3.zero, w, w * .9f, hh, 6, cols[i % cols.Length], 0); Cone(nk, Vector3.up * hh, w * .9f, w * 1.4f, 6, cols[i % cols.Length], 0); nk.Glass(new Vector3(-w * .3f, hh * .2f, -w * .3f), new Vector3(w * .3f, hh * .85f, w * .3f)); nk.M = bm;
                }
                fk.Cyl(new Vector3(t.x, y, t.y), 3.5f, 14, 6, KC.LimusSin, KC.Krohv4); block.Add(new Rect(t.x - 5, t.y - 5, 10, 10)); }
            // rööbastee: 2 keerdu ümber mäe jaamast tipu lähedale
            var track = new List<Vector2>(); float th0 = -Mathf.PI / 2 + .2f;
            for (float th = 0; th < Mathf.PI * 4; th += .045f) { float r = 50 - 26 * th / (Mathf.PI * 4); track.Add(t + new Vector2(Mathf.Cos(th0 - th), Mathf.Sin(th0 - th)) * r); }
            track.Insert(0, KM_JAAM + new Vector2(-6, 0)); track.Insert(0, KM_JAAM + new Vector2(-20, 1));
            Rails(track);
            for (int i = 6; i < track.Count; i += 26) { var p = track[i]; var n = (p - t).normalized; var lp = p + n * 2.2f; var nk = Near(lp.x, lp.y); float y = H(lp.x, lp.y); Limb(nk, new Vector3(lp.x, y - .2f, lp.y), new Vector3(lp.x, y + 2.6f, lp.y), .08f, .06f, KC.PuitTume, 5); nk.Glass(new Vector3(lp.x - .16f, y + 2.1f, lp.y - .16f), new Vector3(lp.x + .16f, y + 2.55f, lp.y + .16f)); Cone(nk, new Vector3(lp.x, y + 2.55f, lp.y), .26f, .25f, 4, KC.Metall, Mathf.PI / 4); }
            // kaevanduse suud (puitraam, tume ava) rööbastee ääres
            foreach (int ti in new[] { track.Count / 3, track.Count * 3 / 4 })
            {
                var p = track[ti]; var n = (t - p).normalized; var c = p + n * 3.5f; var nk = Near(c.x, c.y); float y = H(c.x, c.y);
                var bm = nk.M; nk.M = Matrix4x4.TRS(new Vector3(c.x, y - .3f, c.y), Quaternion.LookRotation(new Vector3(-n.x, 0, -n.y)), Vector3.one);
                for (int i = 0; i < 10; i++) { float a0 = Mathf.PI * i / 10, a1 = Mathf.PI * (i + 1) / 10; TriOut(nk, new Vector3(0, 0, .05f), new Vector3(Mathf.Cos(a0) * 1.9f, 1 + Mathf.Sin(a0) * 2.2f, .05f), new Vector3(Mathf.Cos(a1) * 1.9f, 1 + Mathf.Sin(a1) * 2.2f, .05f), Vector3.forward, KC.Must); }
                nk.Box(new Vector3(-2.2f, -.2f, -.3f), new Vector3(-1.8f, 3.2f, .3f), KC.PuitTume, KC.Puit, false); nk.Box(new Vector3(1.8f, -.2f, -.3f), new Vector3(2.2f, 3.2f, .3f), KC.PuitTume, KC.Puit, false); nk.Box(new Vector3(-2.4f, 3.2f, -.35f), new Vector3(2.4f, 3.6f, .35f), KC.Puit, KC.PuitTume, false);
                nk.Ball(new Vector3(0, 2, -2.5f), new Vector3(4.5f, 4, 3), 7, KC.Kalju); nk.M = bm;
            }
            Station(); WaterWheelKm(track[track.Count / 6]);
        }

        /// rööpad: liiprid (Beam üle tee, maapinna järgi) + 2 rööbast
        void Rails(List<Vector2> pts)
        {
            float acc = 0;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[i + 1]; vPaths.Add(new Vector4(a.x, a.y, b.x, b.y)); var d = (b - a); float L = d.magnitude; if (L < .01f) continue; var n = new Vector2(-d.y, d.x) / L; var nk = Near(a.x, a.y); if (nk == null) continue;
                System.Func<Vector2, float, Vector3> P = (q, up) => new Vector3(q.x, H(q.x, q.y) + up, q.y);
                for (int s = -1; s <= 1; s += 2) Beam(nk, P(a + n * s * .55f, .32f), P(b + n * s * .55f, .32f), .09f, KC.Metall);
                acc += L; while (acc > 1.1f) { acc -= 1.1f; var q = Vector2.Lerp(a, b, 1 - acc / L); Beam(nk, P(q - n * .9f, .12f), P(q + n * .9f, .12f), .26f, KC.Puit); }
            }
        }
        void Station()
        {
            var s = KM_JAAM; var nk = Near(s.x, s.y); var fk = Far(s.x, s.y); float y = H(s.x, s.y);
            // munakiviplats + laudplatvorm
            for (int i = 0; i < 16; i++) { float a0 = i * Mathf.PI * 2 / 16, a1 = (i + 1) * Mathf.PI * 2 / 16; TriOut(nk, new Vector3(s.x, y + .06f, s.y), new Vector3(s.x + Mathf.Cos(a0) * 9, H(s.x + Mathf.Cos(a0) * 9, s.y + Mathf.Sin(a0) * 9) + .06f, s.y + Mathf.Sin(a0) * 9), new Vector3(s.x + Mathf.Cos(a1) * 9, H(s.x + Mathf.Cos(a1) * 9, s.y + Mathf.Sin(a1) * 9) + .06f, s.y + Mathf.Sin(a1) * 9), Vector3.up, KC.Tanav); }
            nk.Box(new Vector3(s.x - 6, y - .2f, s.y + 1.4f), new Vector3(s.x + 6, y + .45f, s.y + 4), KC.Puit, KC.PuitTume, false);
            // katusealune õlgkatusega + sorteerimislaud kristallidega
            nk.M = Matrix4x4.TRS(new Vector3(s.x - 1, y + .45f, s.y + 2.7f), Quaternion.identity, Vector3.one);
            for (int i = 0; i < 4; i++) nk.Box(new Vector3((i % 2 == 0 ? -3 : 3) - .15f, 0, (i < 2 ? -1.2f : 1.2f) - .15f), new Vector3((i % 2 == 0 ? -3 : 3) + .15f, 3, (i < 2 ? -1.2f : 1.2f) + .15f), KC.PuitTume, KC.PuitTume, false);
            Gable(nk, 0, 0, 6.4f, 2.8f, 3, 1.3f, .5f, KC.Oled, KC.Puit, true);
            nk.Box(new Vector3(-1.8f, 0, -.5f), new Vector3(1.8f, .9f, .5f), KC.Puit, KC.PuitTume, false); var cc = new[] { KC.LimusSin, KC.Krohv4, KC.Katus3 };
            for (int i = 0; i < 6; i++) { float x = -1.4f + i * .56f; nk.Box(new Vector3(x - .22f, .9f, -.3f), new Vector3(x + .22f, 1.05f, .3f), KC.Puit, KC.Puit, false); for (int q = 0; q < 2; q++) { var bm = nk.M; nk.M = bm * Matrix4x4.TRS(new Vector3(x + (q - .5f) * .2f, 1.05f, 0), Quaternion.Euler(0, 0, (q - .5f) * 30), Vector3.one); nk.Box(new Vector3(-.06f, 0, -.06f), new Vector3(.06f, .35f, .06f), cc[(i + q) % 3], cc[(i + q) % 3], false); nk.M = bm; } }
            nk.M = Matrix4x4.identity;
            // kaevurimaja ümara uksega
            var hc = new Vector3(s.x + 7.5f, y, s.y + 3.5f); nk.M = Matrix4x4.TRS(hc, Quaternion.Euler(0, 200, 0), Vector3.one);
            nk.Box(new Vector3(-2.2f, -.3f, -1.8f), new Vector3(2.2f, 2.6f, 1.8f), KC.Kivisein, KC.Kivisein, false); Gable(nk, 0, 0, 4.4f, 3.6f, 2.6f, 1.6f, .45f, KC.Oled, KC.Kivisein, true);
            for (int i = 0; i < 10; i++) { float a0 = Mathf.PI * i / 10, a1 = Mathf.PI * (i + 1) / 10; var cd = new Vector3(0, 1.1f, -1.85f); TriOut(nk, cd, cd + new Vector3(Mathf.Cos(a0) * .75f, Mathf.Sin(a0) * .75f, 0), cd + new Vector3(Mathf.Cos(a1) * .75f, Mathf.Sin(a1) * .75f, 0), Vector3.back, KC.Uks); }
            Win(nk, new Vector3(0, .55f, -1.86f), Vector3.back, 1.5f, 1.1f, KC.Uks); RoundWin(nk, new Vector3(1.4f, 1.5f, -1.8f), Vector3.back, .32f); Chimney(nk, 1.2f, .6f, 3.2f, 4.6f);
            nk.M = Matrix4x4.identity; block.Add(new Rect(hc.x - 2.4f, hc.z - 2.4f, 4.8f, 4.8f));
            // vedur + 3 kristallivankrit rööbastel jaama ees
            var tr0 = new Vector3(s.x - 13, H(s.x - 13, s.y + .5f), s.y + .5f);
            for (int v = 0; v < 4; v++)
            {
                var c = tr0 + new Vector3(v * 3.1f, 0, 0); c.y = H(c.x, c.z) + .5f; var body = v == 0 ? KC.Krohv1 : v % 2 == 0 ? KC.KlotsKol : KC.KlotsPun;
                for (int w = 0; w < 4; w++) nk.Cyl(new Vector3(c.x + (w % 2 == 0 ? -.8f : .8f), c.y, c.z + (w < 2 ? -.62f : .55f)), .3f, .07f, 8, KC.Metall, KC.Metall);
                if (v == 0)
                {
                    var bm = nk.M; nk.M = Matrix4x4.TRS(c, Quaternion.Euler(0, 0, 90), Vector3.one); Taper(nk, new Vector3(.2f, -1.3f, 0), .55f, .55f, 1.9f, 10, KC.KlotsSin, 0); nk.M = bm;
                    nk.Box(new Vector3(c.x + .3f, c.y + .2f, c.z - .6f), new Vector3(c.x + 1.3f, c.y + 1.9f, c.z + .6f), KC.KlotsPun, KC.KlotsPun, false); nk.Box(new Vector3(c.x + .2f, c.y + 1.9f, c.z - .7f), new Vector3(c.x + 1.4f, c.y + 2.05f, c.z + .7f), KC.KlotsKol, KC.KlotsKol, false);
                    nk.Cyl(new Vector3(c.x - .8f, c.y + .9f, c.z), .18f, .7f, 8, KC.Metall, KC.Must); nk.Box(new Vector3(c.x - 1.4f, c.y - .2f, c.z - .55f), new Vector3(c.x - 1.1f, c.y + .2f, c.z + .55f), KC.Metall, KC.Metall, false);
                }
                else
                {
                    nk.Box(new Vector3(c.x - 1.1f, c.y + .1f, c.z - .65f), new Vector3(c.x + 1.1f, c.y + 1.1f, c.z + .65f), body, KC.KatusTurk, false);
                    for (int q = 0; q < 5; q++) { var bm = nk.M; nk.M = Matrix4x4.TRS(new Vector3(c.x - .7f + q * .35f, c.y + 1f, c.z + (q % 2) * .25f - .12f), Quaternion.Euler((q - 2) * 9, q * 30, (q % 2 - .5f) * 20), Vector3.one); var cl = cc[q % 3]; nk.Box(new Vector3(-.12f, 0, -.12f), new Vector3(.12f, .55f + (q % 2) * .2f, .12f), cl, cl, false); Cone(nk, new Vector3(0, .55f + (q % 2) * .2f, 0), .17f, .2f, 4, cl, Mathf.PI / 4); nk.M = bm; }
                }
            }
            // rööpapööraja hoob, lipud, kristallivõrsed
            var lv = new Vector3(s.x - 2, y + .45f, s.y - 1.4f); nk.Box(lv + new Vector3(-.4f, -.45f, -.3f), lv + new Vector3(.4f, .05f, .3f), KC.Metall, KC.Metall, false); Beam(nk, lv, lv + new Vector3(.3f, 1f, -.2f), .08f, KC.KlotsPun); nk.Ball(lv + new Vector3(.32f, 1.05f, -.22f), Vector3.one * .12f, 5, KC.KlotsRoh);
            for (int i = 0; i < 3; i++) Flag(nk, new Vector3(s.x - 6 + i * 6, y + .4f, s.y + 4.1f), 3.4f, i == 1 ? KC.KlotsSin : KC.KlotsPun, 0);
            for (int k = 0; k < 10; k++) { float a = k * 1.9f; var p = s + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (10 + (k % 3)); var pk = Near(p.x, p.y); float py = H(p.x, p.y); for (int q = 0; q < 3; q++) { var bm = pk.M; pk.M = Matrix4x4.TRS(new Vector3(p.x + q * .3f, py, p.y), Quaternion.Euler((q - 1) * 15, k * 20, (q - 1) * -12), Vector3.one); var cl = cc[(k + q) % 3]; pk.Box(new Vector3(-.13f, 0, -.13f), new Vector3(.13f, .5f + q * .25f, .13f), cl, cl, false); pk.M = bm; } }
            fk.Box(new Vector3(s.x - 6, y, s.y + 1), new Vector3(s.x + 6, y + 3.5f, s.y + 4.5f), KC.Oled, KC.Puit, false);
        }
        void WaterWheelKm(Vector2 p)
        {
            var nk = Near(p.x, p.y); var n = (p - KM_TIPP).normalized; var c2 = p + n * 3.5f; var c = new Vector3(c2.x, H(c2.x, c2.y) + 1.6f, c2.y); var ax = new Vector3(-n.y, 0, n.x);
            var u = new Vector3(n.x, 0, n.y);
            for (int i = 0; i < 12; i++) { float a0 = i * Mathf.PI / 6, a1 = (i + 1) * Mathf.PI / 6; var p0 = c + (u * Mathf.Cos(a0) + Vector3.up * Mathf.Sin(a0)) * 1.6f; var p1 = c + (u * Mathf.Cos(a1) + Vector3.up * Mathf.Sin(a1)) * 1.6f; Beam(nk, p0, p1, .16f, KC.PuitTume); Beam(nk, c, p0, .09f, KC.Puit); }
            Waterfall(nk, c + Vector3.up * 3.2f - u * 1.2f, u, 1.6f, 4.6f);
        }
    }
}
