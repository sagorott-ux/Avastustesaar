// Dinosauruste org (docs/lood/dinoorg.md): org punaste kaljudega, mägi pesaga, vagu mudas, mudaoja, geisrite väli,
// portaal, aurulõhe, kukkunud puud, palmid ja sõnajalad, väike hall pilv mäe taga
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public static class Valley
    {
        public static readonly Vector2 Mount = new Vector2(0, 30), Portal = new Vector2(-18, -24), Vent = new Vector2(-13.5f, -21), Geysers = new Vector2(22, 8);
        public static readonly Vector2[] Groove = { new Vector2(1.5f, 25.5f), new Vector2(5, 19), new Vector2(2.5f, 12), new Vector2(7, 4), new Vector2(14, 0), new Vector2(19, 6), new Vector2(23, 12), new Vector2(30, 16) };
        public static readonly Vector2[] Creek = { new Vector2(-50, -4), new Vector2(-30, -1), new Vector2(-15, -5), new Vector2(0, -2), new Vector2(15, -4), new Vector2(32, 0), new Vector2(50, -3) };
        public static readonly Vector2[] GeyserPts = { new Vector2(18, 4.5f), new Vector2(21.5f, 7.5f), new Vector2(25, 10.5f), new Vector2(28.5f, 13.5f) };

        public static World Build(Transform parent)
        {
            var w = new World(); w.Init(110, 44, 4); int N = w.N, SL = w.SL;
            w.Root = new GameObject("Dinosauruste org").transform; w.Root.SetParent(parent, false);
            w.WaterY = (SL + 1) * Vol.S + .12f; // mudapind (mudaoja ja vagu)
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    float cx = x + .5f - N / 2f, cz = z + .5f - N / 2f; var p = new Vector2(cx, cz);
                    int h = SL + 2; B top = B.Grass, under = B.Dirt, deep = B.RedRock;
                    if (U.Fbm(x * .08f, z * .08f, 41) > .62f) h++;
                    if (U.Hash(x / 2, z / 2, 43) > .9f) top = B.Moss;
                    // kaljuseinad ümber oru
                    float r = new Vector2(cx * .9f, cz).magnitude + (U.Fbm(x * .07f, z * .07f, 45) - .5f) * 10;
                    if (r > 40) { int add = Mathf.Min(26, (int)((r - 40) * 1.8f)); h += add; top = add > 3 ? (U.Hash(x, z, 46) > .7f ? B.Moss : B.RedRock) : top; under = deep = B.RedRock; }
                    // mägi
                    float dm = Vector2.Distance(p, Mount) + (U.Noise(x * .25f, z * .25f, 47) - .5f) * 2.4f;
                    int ma = Mathf.Clamp(12 - Mathf.FloorToInt(Mathf.Max(0, dm - 4.5f) / 1.25f), 0, 12);
                    if (ma > 0) { h = Mathf.Max(h, SL + 2 + ma); top = ma > 10 ? B.Grass : U.Hash(x, z, 48) > .45f ? B.RedRock : B.Moss; under = B.RedRock; }
                    // mudaoja
                    float dc = World.PolyDist(p, Creek);
                    if (dc < 2.2f) { h = SL + 1; top = under = B.Mud; w.Wet[x, z] = true; }
                    else if (dc < 3.5f) { h = Mathf.Min(h, SL + 2); top = B.Mud; }
                    // vagu (muna veeres): 1 klots sügav mudarada
                    float dg = World.PolyDist(p, Groove);
                    if (dg < .9f) { h -= 1; top = B.Mud; }
                    else if (dg < 1.8f && top != B.Mud) top = B.Mud;
                    // geisrite väli
                    float dgy = Vector2.Distance(p, Geysers + new Vector2(3, 3)) + (U.Noise(x * .3f, z * .3f, 49) - .5f) * 3;
                    if (dgy < 10 && dc > 3.5f && ma == 0) { h = SL + 2; top = U.Hash(x, z, 50) > .5f ? B.Ash : B.Stone; }
                    // aurulõhe plats + portaali plats
                    if (Vector2.Distance(p, Vent) < 2.6f) { h = SL + 2; top = B.Ash; }
                    if (Vector2.Distance(p, Portal) < 4.5f) { h = SL + 2; if (top == B.Moss) top = B.Grass; }
                    w.Column(x, z, h, top, under, deep);
                }
            // mäe tipp: tasane plats pesa jaoks
            {
                var c = w.Cell(Mount.x, Mount.y); int top = SL + 2 + 12;
                for (int dz = -6; dz <= 6; dz++) for (int dx = -6; dx <= 6; dx++) if (dx * dx + dz * dz <= 30) w.Column(c.x + dx, c.y + dz, top, B.Grass, B.Dirt, B.RedRock);
                // vao algus pesa servast
                foreach (var g in new[] { new Vector2(1.5f, 25.5f), new Vector2(2.5f, 24) }) { var gc = w.Cell(g.x, g.y); w.V.Set(gc.x, top - 1, gc.y, B.Mud); }
            }
            // kivid mudaojas (väiksed ja suured)
            for (int i = 0; i < 26; i++)
            {
                float t = U.Hash(i, 1, 60); int seg = (int)(t * (Creek.Length - 1)); var a = Creek[seg]; var b = Creek[seg + 1];
                var p = Vector2.Lerp(a, b, U.Hash(i, 2, 60)) + new Vector2(0, (U.Hash(i, 3, 60) - .5f) * 3);
                var wp = w.C(p.x, p.y); wp.y = (SL + 1) * Vol.S;
                w.Rock(wp, i % 3 == 0 ? .9f : .35f, 200 + i, U.Hex("#8f7f70"));
            }
            // palmid ja puud
            int made = 0;
            for (int i = 0; i < 600 && made < 46; i++)
            {
                int x = 4 + (int)(U.Hash(i, 1, 70) * (N - 8)), z = 4 + (int)(U.Hash(i, 2, 70) * (N - 8));
                float cx = x + .5f - N / 2f, cz = z + .5f - N / 2f; var p = new Vector2(cx, cz);
                if (new Vector2(cx * .9f, cz).magnitude > 40) continue;
                if (w.Wet[x, z] || w.Block[x, z]) continue;
                if (World.PolyDist(p, Groove) < 3 || World.PolyDist(p, Creek) < 4 || Vector2.Distance(p, Geysers + new Vector2(3, 3)) < 11 || Vector2.Distance(p, Portal) < 7 || Vector2.Distance(p, Vent) < 4) continue;
                if (Vector2.Distance(p, Mount) < 10) continue;
                if (cx > -14 && cx < -2 && cz > -22 && cz < -10) continue; // kukkunud puude koht
                bool near = false; for (int dz = -4; dz <= 4 && !near; dz++) for (int dx = -4; dx <= 4; dx++) if (x + dx >= 0 && z + dz >= 0 && x + dx < N && z + dz < N && w.Block[x + dx, z + dz]) { near = true; break; }
                if (near) continue;
                if (i % 3 == 0) w.Tree(x, z, i, true); else w.Palm(x, z, i);
                made++;
            }
            // sõnajala põõsad (väiksed rohelised künkad)
            for (int i = 0; i < 70; i++)
            {
                int x = 4 + (int)(U.Hash(i, 1, 80) * (N - 8)), z = 4 + (int)(U.Hash(i, 2, 80) * (N - 8));
                float cx = x + .5f - N / 2f, cz = z + .5f - N / 2f; var p = new Vector2(cx, cz);
                if (w.Wet[x, z] || w.Block[x, z] || World.PolyDist(p, Groove) < 2.5f || Vector2.Distance(p, Portal) < 5 || Vector2.Distance(p, Geysers + new Vector2(3, 3)) < 10 || World.PolyDist(p, Creek) < 3.5f) continue;
                int h0 = w.H[x, z]; w.V.Set(x, h0, z, B.Fern); if (U.Hash(i, 3, 80) > .5f) { w.V.Set(x + 1, h0, z, B.Fern); w.V.Set(x, h0, z + 1, B.Fern); }
            }
            // kukkunud puud (juurtega ümber) ja veerenud kivid
            FallenTree(w, new Vector2(-9, -15), 30, 7); FallenTree(w, new Vector2(-4, -19.5f), -20, 6);
            w.Pts["portal"] = w.C(Portal.x, Portal.y);
            w.Pts["vent"] = w.C(Vent.x, Vent.y);
            w.Pts["out"] = w.C(Portal.x + 3, Portal.y + 3);
            w.Pts["nest"] = w.C(Mount.x, Mount.y + 1);
            w.Pts["nestK"] = w.C(Mount.x + 1.5f, Mount.y - 5);
            w.Pts["nestKiku"] = w.C(Mount.x - 4, Mount.y - 3.5f);
            w.Pts["grooveTop"] = w.C(1.5f, 25);
            w.Pts["groove2"] = w.C(5, 19);
            w.Pts["geyA"] = w.C(13, 0.5f);
            for (int i = 0; i < GeyserPts.Length; i++) w.Pts["gey" + i] = w.C(GeyserPts[i].x, GeyserPts[i].y);
            w.Pts["geyEnd"] = w.C(31, 18);
            w.Pts["fallen"] = w.C(-9, -15);
            w.Finish("org");
            w.Tufts(2600, 9, (x, z) => !w.Block[x, z], Color.white);
            for (int i = 0; i < 16; i++)
            {   // veerenud kivid mäe jalamil
                float a = U.Hash(i, 1, 90) * Mathf.PI * 2, rr = 12 + U.Hash(i, 2, 90) * 9;
                var pp = Mount + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .6f - .6f) * rr; if (World.PolyDist(pp, Groove) < 2.5f) continue;
                w.Rock(w.C(pp.x, pp.y), .4f + U.Hash(i, 3, 90) * .9f, 300 + i, U.Hex("#a9775a"));
            }
            return w;
        }

        static void FallenTree(World w, Vector2 at, float ang, int len)
        {
            var mb = new MeshB(); var p = w.C(at.x, at.y) + Vector3.up * .32f; var r = Quaternion.Euler(0, ang, 90);
            mb.Cyl(p, .32f, len * .5f, 12, r, Atlas.Uv(Atlas.T.LogSide));
            var end = p + Quaternion.Euler(0, ang, 0) * Vector3.right * (len * .25f + .1f);
            for (int i = 0; i < 7; i++)
            {   // juured
                float a = i / 7f * 360; var q = Quaternion.Euler(0, ang, 0) * Quaternion.Euler(a, 0, 0);
                mb.Cyl(end + q * Vector3.up * .3f, .07f, .7f, 6, q * Quaternion.Euler(30, 0, 0), Atlas.Uv(Atlas.T.LogSide));
            }
            mb.Box(end + Quaternion.Euler(0, ang, 0) * Vector3.right * .15f, new Vector3(.4f, 1.1f, 1.1f), Quaternion.Euler(0, ang, 0), Atlas.Uv(Atlas.T.Dirt));
            var go = mb.Go("kukkunud puu", w.Root, Mats.Atlas);
            // lehed maas
            var lb = new MeshB(); var oth = p - Quaternion.Euler(0, ang, 0) * Vector3.right * (len * .25f);
            for (int i = 0; i < 9; i++) lb.Box(oth + new Vector3((U.Hash(i, 1, len) - .5f) * 2.2f, .2f + U.Hash(i, 2, len) * .5f, (U.Hash(i, 3, len) - .5f) * 2.2f), Vector3.one * (.5f + U.Hash(i, 4, len) * .4f), Quaternion.Euler(0, U.Hash(i, 5, len) * 90, 0), Atlas.Uv(Atlas.T.LeavesDark));
            lb.Go("lehed", w.Root, Mats.Atlas);
        }
    }
}
