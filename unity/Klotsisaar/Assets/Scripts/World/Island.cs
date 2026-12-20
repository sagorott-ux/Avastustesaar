// Kodusaar (proov): rand, niit, oja sillaga, tiik hüppekividega, mägi lõkkega, Klotsu maja, puud, lilled
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public static class Island
    {
        public static readonly Vector2[] Stream = { new Vector2(-8, 24), new Vector2(-13, 12), new Vector2(-18, -4), new Vector2(-21, -16), new Vector2(-27, -30), new Vector2(-36, -42), new Vector2(-46, -52) };
        public static readonly Vector2[] PathA = { new Vector2(8, -13.5f), new Vector2(0, -12), new Vector2(-8, -7), new Vector2(-13, -4), new Vector2(-23, -4), new Vector2(-26, 2), new Vector2(-26, 7.5f) };
        public static readonly Vector2[] PathB = { new Vector2(-26, 21), new Vector2(-24.5f, 24.5f), new Vector2(-22, 27.5f), new Vector2(-20, 30) };
        public static readonly Vector2 Hill = new Vector2(-20, 30), Pond = new Vector2(-26, 14), House = new Vector2(8, -8);
        public static readonly float[] Stones = { 10, 13, 16, 19 };

        public static World Build(Transform parent)
        {
            var w = new World(); w.Init(100, 34, 4); int N = w.N, SL = w.SL;
            w.Root = new GameObject("Kodusaar").transform; w.Root.SetParent(parent, false);
            var paths = new List<Vector2[]> { PathA, PathB };
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    float cx = x + .5f - N / 2f, cz = z + .5f - N / 2f; var p = new Vector2(cx, cz);
                    float d = p.magnitude / 40f + (U.Fbm(x * .06f, z * .06f, 3) - .5f) * .28f;
                    int h; B top = B.Grass, under = B.Dirt, deep = B.Stone;
                    if (d > 1.05f) { h = Mathf.Max(1, SL - 2 - (int)((d - 1.05f) * 14)); top = under = B.Sand; }
                    else if (d > 1f) { h = SL - 1; top = under = B.Sand; }
                    else if (d > .9f) { h = SL; top = under = B.Sand; }
                    else if (d > .84f) { h = SL + 1; top = U.Hash(x, z, 4) > .6f ? B.Sand : B.Grass; }
                    else
                    {
                        h = SL + 2;
                        if (U.Fbm(x * .09f + 7, z * .09f, 9) > .63f) h++;
                        if (U.Hash(x / 3, z / 3, 11) > .86f && U.Fbm(x * .2f, z * .2f, 13) > .5f) top = B.Flowers;
                    }
                    // mägi: terrassid
                    float dh = Vector2.Distance(p, Hill) + (U.Noise(x * .3f, z * .3f, 21) - .5f) * 1.6f;
                    int add = Mathf.Clamp(6 - Mathf.FloorToInt(Mathf.Max(0, dh - 2.6f) / 1.5f), 0, 6);
                    if (add > 0 && d < 1.25f) { h = Mathf.Max(h, SL + 2 + add); top = add >= 5 && U.Hash(x, z, 30) > .3f ? B.Grass : add > 2 && U.Hash(x, z, 31) > .55f ? B.Stone : B.Grass; under = add > 1 ? B.Stone : B.Dirt; }
                    // oja
                    float ds = World.PolyDist(p, Stream);
                    if (ds < 1.9f && d < 1.1f) { h = SL - 2; top = under = B.Sand; w.Wet[x, z] = true; }
                    else if (ds < 3.2f && d < 1f && add == 0) { h = Mathf.Min(h, SL + 1); if (top == B.Flowers) top = B.Grass; }
                    // tiik
                    float dp = Vector2.Distance(p, Pond) + (U.Noise(x * .4f, z * .4f, 25) - .5f) * 1.2f;
                    if (dp < 5.6f) { h = dp < 3 ? SL - 3 : SL - 2; top = under = dp < 4.5f ? B.Sand : B.Sand; w.Wet[x, z] = true; }
                    else if (dp < 7.5f && add == 0) { h = Mathf.Min(h, SL + 1); }
                    // rajad
                    float dr = Mathf.Min(World.PolyDist(p, PathA), World.PolyDist(p, PathB));
                    if (dr < 1.25f && !w.Wet[x, z] && top != B.Sand) top = B.Path;
                    // maja plats
                    if (cx > 1.5f && cx < 15 && cz > -15.5f && cz < -2) { h = SL + 2; if (top == B.Flowers) top = B.Grass; }
                    if (d > .9f) w.Wet[x, z] = h <= SL - 1;
                    w.Column(x, z, h, top, under, deep);
                }
            // rajad ühtlaseks: kõrvuti lahtrite vahe ≤ 1
            // hüppekivid
            foreach (var sz in Stones)
            {
                var c = w.Cell(Pond.x, sz);
                for (int dz = -1; dz <= 0; dz++) for (int dx = -1; dx <= 0; dx++) { w.Column(c.x + dx, c.y + dz, SL, B.Cobble, B.Stone, B.Stone); w.Wet[c.x + dx, c.y + dz] = false; }
            }
            // sild üle oja (z = -4), x -23 … -13
            {
                var a = w.Cell(-23.5f, -5.5f); var b = w.Cell(-12.5f, -2.5f);
                for (int z = a.y; z <= b.y; z++)
                    for (int x = a.x; x <= b.x; x++)
                    {
                        bool water = w.Wet[x, z];
                        if (w.H[x, z] <= SL + 1) { w.V.Set(x, SL, z, B.Planks); for (int y = SL + 1; y < w.V.Y; y++) w.V.Set(x, y, z, B.Air); w.H[x, z] = SL + 1; w.Wet[x, z] = false; }
                        if ((z == a.y || z == b.y) && water) { w.V.Set(x, SL + 1, z, x % 2 == 0 ? B.Log : B.Air); if (x % 2 == 0) w.Block[x, z] = true; }
                    }
            }
            BuildHouse(w);
            // puud
            int made = 0;
            for (int i = 0; i < 400 && made < 34; i++)
            {
                int x = 3 + (int)(U.Hash(i, 1, 77) * (N - 6)), z = 3 + (int)(U.Hash(i, 2, 77) * (N - 6));
                float cx = x + .5f - N / 2f, cz = z + .5f - N / 2f; var p = new Vector2(cx, cz);
                if (p.magnitude > 33 || p.magnitude < 6) continue;
                if (w.Wet[x, z] || w.Block[x, z]) continue;
                var tb = w.V.Get(x, w.H[x, z] - 1, z); if (tb != B.Grass && tb != B.Flowers) continue;
                if (Mathf.Min(World.PolyDist(p, PathA), World.PolyDist(p, PathB)) < 3.5f) continue;
                if (World.PolyDist(p, Stream) < 4 || Vector2.Distance(p, Pond) < 8.5f || Vector2.Distance(p, Hill) < 4.5f) continue;
                if (cx > -1 && cx < 18 && cz > -19 && cz < 1) continue;
                bool near = false; for (int dz = -4; dz <= 4 && !near; dz++) for (int dx = -4; dx <= 4; dx++) if (x + dx >= 0 && z + dz >= 0 && x + dx < N && z + dz < N && w.Block[x + dx, z + dz]) { near = true; break; }
                if (near) continue;
                w.Tree(x, z, i, i % 5 == 0); made++;
            }
            // lõke mäe tipus
            w.Pts["fire"] = w.C(Hill.x, Hill.y);
            w.Pts["door"] = w.C(8, -14.5f);
            w.Pts["spawn"] = w.C(5, -16);
            w.Pts["bridgeE"] = w.C(-12.5f, -4); w.Pts["bridgeW"] = w.C(-23.5f, -4);
            for (int i = 0; i < Stones.Length; i++) w.Pts["stone" + i] = w.C(Pond.x, Stones[i]);
            w.Pts["pondS"] = w.C(Pond.x, 7.5f); w.Pts["pondN"] = w.C(Pond.x, 21);
            w.Pts["bush"] = w.C(-2, -9.5f);
            w.Finish("saar");
            // kaunistused
            w.Tufts(2200, 5, (x, z) => !w.Block[x, z] && w.V.Get(x, w.H[x, z] - 1, z) != B.Path, Color.white);
            Decor(w);
            return w;
        }

        static void BuildHouse(World w)
        {
            int SL = w.SL; var a = w.Cell(4, -12); int x0 = a.x, z0 = a.y, X = 8, Z = 7, y0 = SL + 2;
            for (int z = z0; z < z0 + Z; z++) for (int x = x0; x < x0 + X; x++)
                {
                    bool edge = x == x0 || x == x0 + X - 1 || z == z0 || z == z0 + Z - 1;
                    bool corner = (x == x0 || x == x0 + X - 1) && (z == z0 || z == z0 + Z - 1);
                    w.V.Set(x, y0 - 1, z, B.Cobble);
                    for (int y = y0; y < y0 + 5; y++)
                    {
                        if (!edge) { w.V.Set(x, y, z, y == y0 ? B.DarkPlanks : B.Air); continue; }
                        B b = corner ? B.Log : y == y0 + 4 ? B.Log : B.Planks;
                        bool win = !corner && (y == y0 + 2) && ((z == z0 || z == z0 + Z - 1) ? (x == x0 + 2 || x == x0 + 5) : (z == z0 + 3));
                        if (win) b = B.Window;
                        bool door = z == z0 && (x == x0 + 3 || x == x0 + 4) && y < y0 + 3 && y >= y0;
                        if (door) b = (y == y0 + 2) ? B.Planks : B.Door;
                        w.V.Set(x, y, z, b);
                    }
                    w.Block[x, z] = true;
                }
            // katus (viil x-telje suunas), räästad üle
            for (int k = 0; k <= 4; k++)
            {
                int y = y0 + 5 + k;
                for (int x = x0 - 1; x <= x0 + X; x++)
                {
                    w.V.Set(x, y, z0 - 1 + k, B.Roof); w.V.Set(x, y, z0 + Z - k, B.Roof);
                    if (k == 4) for (int z = z0 + 3; z <= z0 + Z - 4; z++) w.V.Set(x, y, z, B.Roof);
                    if (x == x0 || x == x0 + X - 1) for (int z = z0 + k; z <= z0 + Z - 1 - k; z++) w.V.Set(x, y, z, B.Planks);
                }
            }
            // korsten
            for (int y = y0 + 5; y < y0 + 11; y++) w.V.Set(x0 + 6, y, z0 + 4, B.Brick);
            // lillepeenrad ukse kõrval + aed
            for (int x = x0 - 3; x <= x0 + X + 2; x++) { if (x >= x0 && x < x0 + X) continue; w.V.Set(x, y0 - 1, z0 - 2, B.Flowers); }
        }

        static void Decor(World w)
        {
            // lilled (väiksed värvilised klotsid) ja kivid
            var mb = new MeshB(); int SL = w.SL;
            Color[] fc = { U.Hex("#f4f0e6"), U.Hex("#ffd23f"), U.Hex("#ef6f8a"), U.Hex("#8f7bf0"), U.Hex("#ff8a3d") };
            for (int i = 0; i < 520; i++)
            {
                int x = (int)(U.Hash(i, 1, 55) * w.N), z = (int)(U.Hash(i, 2, 55) * w.N);
                if (w.Block[x, z] || w.Wet[x, z]) continue; var t = w.V.Get(x, w.H[x, z] - 1, z); if (t != B.Grass && t != B.Flowers) continue;
                var p = w.V.Origin + new Vector3((x + .2f + U.Hash(i, 3, 55) * .6f) * Vol.S, w.H[x, z] * Vol.S, (z + .2f + U.Hash(i, 4, 55) * .6f) * Vol.S);
                float s = .06f + U.Hash(i, 5, 55) * .05f, st = .16f + U.Hash(i, 6, 55) * .16f;
                mb.Box(p + Vector3.up * st / 2, new Vector3(.025f, st, .025f), Quaternion.identity, Pal.Uv(U.Hex("#4f8a2e")));
                var c = fc[i % fc.Length];
                mb.Box(p + Vector3.up * (st + s * .4f), new Vector3(s * 2, s, s * 2), Quaternion.Euler(0, U.Hash(i, 7, 55) * 90, 0), Pal.Uv(c));
                mb.Box(p + Vector3.up * (st + s * .9f), new Vector3(s * .8f, s * .5f, s * .8f), Quaternion.identity, Pal.Uv(U.Hex("#ffcf3a")));
            }
            var go = mb.Go("lilled", w.Root, Pal.Mat); go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 18; i++)
            {
                float a = U.Hash(i, 1, 66) * Mathf.PI * 2, r = 30 + U.Hash(i, 2, 66) * 6;
                var p = w.C(Mathf.Cos(a) * r, Mathf.Sin(a) * r); if (Vector2.Distance(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r), Hill) < 12) continue;
                w.Rock(p, .5f + U.Hash(i, 3, 66) * .7f, i, U.Hex("#9a9ea3"));
            }
            // lõkkeplats: kivid ringis + halud + pakud
            var f = w.Pts["fire"];
            for (int i = 0; i < 9; i++) { float a = i / 9f * Mathf.PI * 2; w.Rock(f + new Vector3(Mathf.Cos(a) * .75f, 0, Mathf.Sin(a) * .75f), .3f, 100 + i, U.Hex("#7d8186")); }
            var lg = new MeshB();
            for (int i = 0; i < 4; i++) lg.Cyl(f + Vector3.up * .15f, .08f, .9f, 8, Quaternion.Euler(0, i * 45, 70), Atlas.Uv(Atlas.T.LogSide));
            lg.Cyl(f + new Vector3(-2.2f, .25f, .4f), .25f, 1.9f, 12, Quaternion.Euler(0, 20, 90), Atlas.Uv(Atlas.T.LogSide));
            lg.Cyl(f + new Vector3(1.9f, .25f, 1.1f), .25f, 1.9f, 12, Quaternion.Euler(0, -50, 90), Atlas.Uv(Atlas.T.LogSide));
            lg.Go("halud", w.Root, Mats.Atlas);
            w.Pts["seat"] = f + new Vector3(-2.2f, .5f, -.5f);
        }
    }
}
