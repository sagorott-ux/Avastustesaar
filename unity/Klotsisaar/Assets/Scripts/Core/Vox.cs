// Klotsimootor: klotsiruum (0,5 m klotsid) → võrgud tükkidena; võrguabi (ümar kast, silinder, kera, värvipalett)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public enum B : byte
    {
        Air, Grass, Dirt, Stone, Sand, Path, Planks, Log, Leaves, Roof, Cobble, Window, Door, DarkPlanks, Flowers,
        Mud, RedRock, Ash, WetSand, Moss, Hay, Brick, LeavesDark, Glow, PalmLeaf, Fern
    }

    public class Vol
    {
        public const float S = .5f;
        public readonly int X, Y, Z;
        public readonly byte[] V;
        public Vector3 Origin; // klotsi (0,0,0) nurk maailmas
        public Vol(int x, int y, int z) { X = x; Y = y; Z = z; V = new byte[x * y * z]; }
        public bool In(int x, int y, int z) { return x >= 0 && y >= 0 && z >= 0 && x < X && y < Y && z < Z; }
        public B Get(int x, int y, int z) { return In(x, y, z) ? (B)V[(y * Z + z) * X + x] : B.Air; }
        public void Set(int x, int y, int z, B b) { if (In(x, y, z)) V[(y * Z + z) * X + x] = (byte)b; }
        public void Fill(int x0, int y0, int z0, int x1, int y1, int z1, B b) { for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) Set(x, y, z, b); }
        /// kõrgeim tahke klots (0 = tühi veerg)
        public int Top(int x, int z) { for (int y = Y - 1; y >= 0; y--) { var b = Get(x, y, z); if (b != B.Air && b != B.Leaves && b != B.LeavesDark && b != B.PalmLeaf) return y + 1; } return 0; }
        public Vector3 W(float x, float y, float z) { return Origin + new Vector3(x * S, y * S, z * S); }
        public Vector2Int Cell(Vector3 w) { var p = (w - Origin) / S; return new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)); }

        static bool Opaque(B b) { return b != B.Air; }
        static bool Emissive(B b) { return b == B.Window || b == B.Glow; }
        static void Tiles(B b, out Atlas.T top, out Atlas.T side, out Atlas.T bot)
        {
            switch (b)
            {
                case B.Grass: top = Atlas.T.GrassTop; side = Atlas.T.GrassSide; bot = Atlas.T.Dirt; return;
                case B.Flowers: top = Atlas.T.Flowers; side = Atlas.T.GrassSide; bot = Atlas.T.Dirt; return;
                case B.Dirt: top = side = bot = Atlas.T.Dirt; return;
                case B.Stone: top = side = bot = Atlas.T.Stone; return;
                case B.Sand: top = side = bot = Atlas.T.Sand; return;
                case B.WetSand: top = side = bot = Atlas.T.WetSand; return;
                case B.Path: top = Atlas.T.Path; side = Atlas.T.Dirt; bot = Atlas.T.Dirt; return;
                case B.Planks: top = side = bot = Atlas.T.Planks; return;
                case B.DarkPlanks: top = side = bot = Atlas.T.DarkPlanks; return;
                case B.Log: top = bot = Atlas.T.LogTop; side = Atlas.T.LogSide; return;
                case B.Leaves: top = side = bot = Atlas.T.Leaves; return;
                case B.LeavesDark: top = side = bot = Atlas.T.LeavesDark; return;
                case B.PalmLeaf: top = side = bot = Atlas.T.PalmTop; return;
                case B.Fern: top = side = bot = Atlas.T.Fern; return;
                case B.Roof: top = side = bot = Atlas.T.Roof; return;
                case B.Cobble: top = side = bot = Atlas.T.Cobble; return;
                case B.Window: top = bot = Atlas.T.Planks; side = Atlas.T.Window; return;
                case B.Door: top = bot = Atlas.T.Planks; side = Atlas.T.Door; return;
                case B.Mud: top = Atlas.T.Mud; side = Atlas.T.MudSide; bot = Atlas.T.MudSide; return;
                case B.RedRock: top = side = bot = Atlas.T.RedRock; return;
                case B.Ash: top = side = bot = Atlas.T.Ash; return;
                case B.Moss: top = Atlas.T.Moss; side = Atlas.T.RedRock; bot = Atlas.T.RedRock; return;
                case B.Hay: top = side = bot = Atlas.T.Hay; return;
                case B.Brick: top = side = bot = Atlas.T.Brick; return;
                case B.Glow: top = side = bot = Atlas.T.Glow; return;
                default: top = side = bot = Atlas.T.Stone; return;
            }
        }

        static readonly Vector3Int[] Dirs = { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };

        /// tükid (CH×CH veergu) eraldi võrkudeks; kaks alamvõrku: tavaline + helendav (aknad)
        public List<GameObject> Build(Transform parent, string name, int CH = 32, bool skipBottom = true, int minY = 0)
        {
            var res = new List<GameObject>();
            for (int cz = 0; cz < Z; cz += CH)
                for (int cx = 0; cx < X; cx += CH)
                {
                    var mb = new MeshB(2);
                    for (int y = minY; y < Y; y++)
                        for (int z = cz; z < Mathf.Min(Z, cz + CH); z++)
                            for (int x = cx; x < Mathf.Min(X, cx + CH); x++)
                            {
                                var b = Get(x, y, z); if (b == B.Air) continue;
                                Atlas.T tt, ts, tb; Tiles(b, out tt, out ts, out tb);
                                for (int f = 0; f < 6; f++)
                                {
                                    if (f == 3 && skipBottom && y <= minY) continue;
                                    var d = Dirs[f]; var nb = Get(x + d.x, y + d.y, z + d.z);
                                    if (Opaque(nb) && !(IsLeaf(nb) && !IsLeaf(b))) continue;
                                    if (IsLeaf(nb) && IsLeaf(b)) continue;
                                    var tile = f == 2 ? tt : f == 3 ? tb : ts;
                                    int sub = Emissive(b) && f != 2 && f != 3 ? 1 : 0;
                                    mb.Face(new Vector3(x * S, y * S, z * S), f, S, Atlas.Uv(tile), sub, ShadeJitter(x, y, z));
                                }
                            }
                    if (mb.Count == 0) continue;
                    var go = new GameObject(name + "_" + cx + "_" + cz);
                    go.transform.SetParent(parent, false); go.transform.position = Origin;
                    go.AddComponent<MeshFilter>().sharedMesh = mb.Mesh(name);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = new[] { Mats.Atlas, Mats.AtlasEmit };
                    mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
                    res.Add(go);
                }
            return res;
        }
        static bool IsLeaf(B b) { return b == B.Leaves || b == B.LeavesDark || b == B.PalmLeaf; }
        static float ShadeJitter(int x, int y, int z) { return 0; }
    }

    /// Võrguehitaja: mitu alamvõrku, kast/tahk/silinder/kera; värvid paleti kaudu (Pal) või atlase lahtrid
    public class MeshB
    {
        public readonly List<Vector3> P = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<int>[] T;
        public MeshB(int subs = 1) { T = new List<int>[subs]; for (int i = 0; i < subs; i++) T[i] = new List<int>(); }
        public int Count { get { return P.Count; } }

        // tahu nurgad (ühikkuubis), järjekord: vasak-all, parem-all, parem-üleval, vasak-üleval (väljast vaadates)
        static readonly Vector3[][] FaceV = {
            new[]{ new Vector3(1,0,0), new Vector3(1,0,1), new Vector3(1,1,1), new Vector3(1,1,0) }, // +X
            new[]{ new Vector3(0,0,1), new Vector3(0,0,0), new Vector3(0,1,0), new Vector3(0,1,1) }, // -X
            new[]{ new Vector3(0,1,0), new Vector3(1,1,0), new Vector3(1,1,1), new Vector3(0,1,1) }, // +Y
            new[]{ new Vector3(0,0,1), new Vector3(1,0,1), new Vector3(1,0,0), new Vector3(0,0,0) }, // -Y
            new[]{ new Vector3(1,0,1), new Vector3(0,0,1), new Vector3(0,1,1), new Vector3(1,1,1) }, // +Z
            new[]{ new Vector3(0,0,0), new Vector3(1,0,0), new Vector3(1,1,0), new Vector3(0,1,0) }, // -Z
        };
        static readonly Vector3[] FaceN = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        public void Face(Vector3 o, int f, float s, Rect uv, int sub = 0, float shade = 0)
        {
            int b = P.Count; var fv = FaceV[f];
            for (int i = 0; i < 4; i++) { P.Add(o + fv[i] * s); N.Add(FaceN[f]); }
            UV.Add(new Vector2(uv.xMin, uv.yMin)); UV.Add(new Vector2(uv.xMax, uv.yMin)); UV.Add(new Vector2(uv.xMax, uv.yMax)); UV.Add(new Vector2(uv.xMin, uv.yMax));
            // Unity: päripäeva = esikülg
            T[sub].Add(b); T[sub].Add(b + 2); T[sub].Add(b + 1); T[sub].Add(b); T[sub].Add(b + 3); T[sub].Add(b + 2);
        }
        /// kast (keskpunkt, mõõdud, pööre), kõik tahud sama uv-ga
        public void Box(Vector3 c, Vector3 size, Quaternion r, Rect uv, int sub = 0)
        {
            for (int f = 0; f < 6; f++)
            {
                int b = P.Count; var fv = FaceV[f];
                for (int i = 0; i < 4; i++) { var p = Vector3.Scale(fv[i] - new Vector3(.5f, .5f, .5f), size); P.Add(c + r * p); N.Add(r * FaceN[f]); }
                UV.Add(new Vector2(uv.xMin, uv.yMin)); UV.Add(new Vector2(uv.xMax, uv.yMin)); UV.Add(new Vector2(uv.xMax, uv.yMax)); UV.Add(new Vector2(uv.xMin, uv.yMax));
                T[sub].Add(b); T[sub].Add(b + 2); T[sub].Add(b + 1); T[sub].Add(b); T[sub].Add(b + 3); T[sub].Add(b + 2);
            }
        }
        public void Quad(Vector3 a, Vector3 b2, Vector3 c, Vector3 d, Vector3 n, Rect uv, int sub = 0, bool twoSided = false)
        {
            int b = P.Count; P.Add(a); P.Add(b2); P.Add(c); P.Add(d); for (int i = 0; i < 4; i++) N.Add(n);
            UV.Add(new Vector2(uv.xMin, uv.yMin)); UV.Add(new Vector2(uv.xMax, uv.yMin)); UV.Add(new Vector2(uv.xMax, uv.yMax)); UV.Add(new Vector2(uv.xMin, uv.yMax));
            T[sub].Add(b); T[sub].Add(b + 2); T[sub].Add(b + 1); T[sub].Add(b); T[sub].Add(b + 3); T[sub].Add(b + 2);
            if (twoSided) { T[sub].Add(b); T[sub].Add(b + 1); T[sub].Add(b + 2); T[sub].Add(b); T[sub].Add(b + 2); T[sub].Add(b + 3); }
        }
        /// silinder telg Y-s (keskpunkt c), pööre r
        public void Cyl(Vector3 c, float rad, float h, int seg, Quaternion r, Rect uv, int sub = 0, bool caps = true, float rad2 = -1)
        {
            if (rad2 < 0) rad2 = rad;
            int b = P.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                P.Add(c + r * (dir * rad + Vector3.down * h / 2)); N.Add(r * dir); UV.Add(new Vector2(Mathf.Lerp(uv.xMin, uv.xMax, i / (float)seg), uv.yMin));
                P.Add(c + r * (dir * rad2 + Vector3.up * h / 2)); N.Add(r * dir); UV.Add(new Vector2(Mathf.Lerp(uv.xMin, uv.xMax, i / (float)seg), uv.yMax));
            }
            for (int i = 0; i < seg; i++) { int k = b + i * 2; T[sub].Add(k); T[sub].Add(k + 1); T[sub].Add(k + 3); T[sub].Add(k); T[sub].Add(k + 3); T[sub].Add(k + 2); }
            if (!caps) return;
            foreach (int s in new[] { -1, 1 })
            {
                int cb = P.Count; float rr = s > 0 ? rad2 : rad;
                P.Add(c + r * (Vector3.up * h / 2 * s)); N.Add(r * Vector3.up * s); UV.Add(uv.center);
                for (int i = 0; i <= seg; i++) { float a = i / (float)seg * Mathf.PI * 2; P.Add(c + r * (new Vector3(Mathf.Cos(a) * rr, h / 2 * s, Mathf.Sin(a) * rr))); N.Add(r * Vector3.up * s); UV.Add(uv.center); }
                for (int i = 0; i < seg; i++) { if (s > 0) { T[sub].Add(cb); T[sub].Add(cb + i + 2); T[sub].Add(cb + i + 1); } else { T[sub].Add(cb); T[sub].Add(cb + i + 1); T[sub].Add(cb + i + 2); } }
            }
        }
        public void Sphere(Vector3 c, Vector3 rad, int seg, Quaternion r, Rect uv, int sub = 0)
        {
            int b = P.Count, rings = Mathf.Max(3, seg / 2);
            for (int j = 0; j <= rings; j++)
            {
                float v = j / (float)rings, th = v * Mathf.PI;
                for (int i = 0; i <= seg; i++)
                {
                    float u = i / (float)seg, ph = u * Mathf.PI * 2;
                    var n = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    P.Add(c + r * Vector3.Scale(n, rad)); N.Add(r * new Vector3(n.x / rad.x, n.y / rad.y, n.z / rad.z).normalized);
                    UV.Add(new Vector2(Mathf.Lerp(uv.xMin, uv.xMax, u), Mathf.Lerp(uv.yMax, uv.yMin, v)));
                }
            }
            for (int j = 0; j < rings; j++) for (int i = 0; i < seg; i++)
                {
                    int a = b + j * (seg + 1) + i, d = a + seg + 1;
                    T[sub].Add(a); T[sub].Add(a + 1); T[sub].Add(d); T[sub].Add(a + 1); T[sub].Add(d + 1); T[sub].Add(d);
                }
        }
        public Mesh Mesh(string name)
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(P); m.SetNormals(N); m.SetUVs(0, UV);
            m.subMeshCount = T.Length;
            for (int i = 0; i < T.Length; i++) m.SetTriangles(T[i], i, false);
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }
        public GameObject Go(string name, Transform parent, params Material[] mats)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Mesh(name);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats; return go;
        }
    }

    /// värvipalett: iga värv = üks piksel 64×64 tekstuuris
    public static class Pal
    {
        static Texture2D tex; static readonly Dictionary<Color32, int> idx = new Dictionary<Color32, int>(); static Material mat, matE;
        const int N = 64;
        public static Texture2D Tex { get { if (tex == null) { tex = new Texture2D(N, N, TextureFormat.RGBA32, false); tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp; var px = new Color32[N * N]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255); tex.SetPixels32(px); tex.Apply(false); } return tex; } }
        public static Rect Uv(Color c)
        {
            var k = (Color32)c; int i;
            if (!idx.TryGetValue(k, out i)) { i = idx.Count + 1; idx[k] = i; Tex.SetPixel(i % N, i / N, c); dirty = true; }
            float u = (i % N + .5f) / N, v = (i / N + .5f) / N; return new Rect(u, v, 0, 0);
        }
        static bool dirty;
        public static void Apply() { if (dirty) { Tex.Apply(false); dirty = false; } }
        public static Material Mat { get { if (mat == null) mat = Mats.Lit(Tex, Color.white, .25f); Apply(); return mat; } }
        public static Material MatEmit { get { if (matE == null) matE = Mats.Emit(Tex, Color.white, Color.white); Apply(); return matE; } }
    }

    /// ümar kast (6 alamvõrku: +X −X +Y −Y +Z −Z), servaraadius r
    public static class RBox
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        static List<float> Axis(float h, float r, int k)
        {
            var l = new List<float>();
            for (int i = 0; i <= k; i++) l.Add(-h + r - r * Mathf.Cos(i / (float)k * Mathf.PI / 2));
            for (int i = k; i >= 0; i--) { float v = h - r + r * Mathf.Cos(i / (float)k * Mathf.PI / 2); if (v > l[l.Count - 1] + 1e-5f) l.Add(v); }
            return l;
        }
        public static Mesh Get(Vector3 size, float r, Vector3 off = default(Vector3), int k = 3)
        {
            string key = size.ToString("F3") + r.ToString("F3") + off.ToString("F3") + k;
            Mesh m; if (cache.TryGetValue(key, out m)) return m;
            var h = size / 2; r = Mathf.Min(r, h.x, Mathf.Min(h.y, h.z));
            var P = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>(); var T = new List<int>[6];
            var ax = new[] { Axis(h.x, r, k), Axis(h.y, r, k), Axis(h.z, r, k) };
            var inner = h - Vector3.one * r;
            for (int f = 0; f < 6; f++)
            {
                T[f] = new List<int>();
                int axis = f / 2, sgn = f % 2 == 0 ? 1 : -1;
                int ua = axis == 0 ? 2 : 0, va = axis == 1 ? 2 : 1; // tahu u- ja v-telg
                var U_ = ax[ua]; var V_ = ax[va];
                int b = P.Count;
                for (int j = 0; j < V_.Count; j++)
                    for (int i = 0; i < U_.Count; i++)
                    {
                        var p = Vector3.zero; p[axis] = h[axis] * sgn; p[ua] = U_[i]; p[va] = V_[j];
                        var c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        var n = (p - c); n = n.sqrMagnitude < 1e-8f ? Vector3.zero : n.normalized; if (n == Vector3.zero) { n[axis] = sgn; }
                        P.Add(c + n * r + off); N.Add(n);
                        float u = (U_[i] + h[ua]) / (2 * h[ua]), v = (V_[j] + h[va]) / (2 * h[va]);
                        // u peegeldus nii, et tekstuur paistab väljast õiget pidi
                        if (axis == 0 && sgn < 0) u = 1 - u; if (axis == 2 && sgn > 0) u = 1 - u; if (axis == 1 && sgn < 0) v = 1 - v;
                        UV.Add(new Vector2(u, v));
                    }
                int W = U_.Count;
                for (int j = 0; j < V_.Count - 1; j++)
                    for (int i = 0; i < W - 1; i++)
                    {
                        int a = b + j * W + i, c2 = a + W;
                        // pööramissuund: kontrollime normaali ja kolmnurga normaali kokkulangevust
                        var tn = Vector3.Cross(P[c2] - P[a], P[a + 1] - P[a]);
                        bool flip = Vector3.Dot(tn, N[a] + N[a + 1] + N[c2]) < 0;
                        if (!flip) { T[f].Add(a); T[f].Add(c2); T[f].Add(a + 1); T[f].Add(a + 1); T[f].Add(c2); T[f].Add(c2 + 1); }
                        else { T[f].Add(a); T[f].Add(a + 1); T[f].Add(c2); T[f].Add(a + 1); T[f].Add(c2 + 1); T[f].Add(c2); }
                    }
            }
            m = new Mesh { name = "rbox" };
            m.SetVertices(P); m.SetNormals(N); m.SetUVs(0, UV); m.subMeshCount = 6;
            for (int f = 0; f < 6; f++) m.SetTriangles(T[f], f);
            m.RecalculateBounds(); m.RecalculateTangents();
            cache[key] = m; return m;
        }
    }
}
