// Maailma alus: klotsiruum + kõrguskaart (kõndimiseks) + nimega punktid + kaunistused (rohututid, lilled)
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public class World
    {
        public Vol V; public int N, SL;
        public int[,] H;          // kõndimise kõrgus klotsides
        public bool[,] Wet, Block;
        public float WaterY;
        public readonly Dictionary<string, Vector3> Pts = new Dictionary<string, Vector3>();
        public Transform Root;
        public static World Cur;  // salvestuse kontroll (Capture) loeb
        public readonly List<Vector4> Rocks = new List<Vector4>(); // kivid: x, y, z, suurus
        public Vector3 C(float cx, float cz)
        {   // lahtri (keskpunktist nihkega) maailmapunkt maapinnal
            float x = N / 2f + cx, z = N / 2f + cz;
            var p = V.Origin + new Vector3(x * Vol.S, 0, z * Vol.S); p.y = GroundY(p); return p;
        }
        public Vector2Int Cell(float cx, float cz) { return new Vector2Int(Mathf.FloorToInt(N / 2f + cx), Mathf.FloorToInt(N / 2f + cz)); }
        public float GroundY(Vector3 p)
        {
            var c = V.Cell(p);
            if (c.x < 0 || c.y < 0 || c.x >= V.X || c.y >= V.Z) return WaterY - .4f;
            return V.Origin.y + H[c.x, c.y] * Vol.S;
        }
        public bool Walk(Vector3 p)
        {
            var c = V.Cell(p);
            if (c.x < 1 || c.y < 1 || c.x >= V.X - 1 || c.y >= V.Z - 1) return false;
            return !Wet[c.x, c.y] && !Block[c.x, c.y];
        }
        public void Init(int n, int y, int sl)
        {
            N = n; SL = sl; V = new Vol(n, y, n); V.Origin = new Vector3(-n / 2f * Vol.S, 0, -n / 2f * Vol.S);
            H = new int[n, n]; Wet = new bool[n, n]; Block = new bool[n, n];
            WaterY = SL * Vol.S - .2f;
        }
        public void Column(int x, int z, int h, B top, B under, B deep)
        {
            if (x < 0 || z < 0 || x >= N || z >= N) return;
            for (int y = 0; y < V.Y; y++) V.Set(x, y, z, B.Air);
            for (int y = 0; y < h; y++) V.Set(x, y, z, y == h - 1 ? top : y >= h - 3 ? under : deep);
            H[x, z] = h;
        }
        public void RecalcH() { for (int z = 0; z < N; z++) for (int x = 0; x < N; x++) H[x, z] = V.Top(x, z); }

        public static float SegDist(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            var d = b - a; t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-5f, d.sqrMagnitude)); return Vector2.Distance(p, a + d * t);
        }
        public static float PolyDist(Vector2 p, IList<Vector2> pts)
        {
            float best = 1e9f, t; for (int i = 0; i + 1 < pts.Count; i++) best = Mathf.Min(best, SegDist(p, pts[i], pts[i + 1], out t)); return best;
        }

        // ---------- puud ----------
        public void Tree(int x, int z, int seed, bool dark = false)
        {
            int h0 = H[x, z]; int th = 4 + (int)(U.Hash(x, z, seed) * 3);
            for (int y = 0; y < th; y++) V.Set(x, h0 + y, z, B.Log);
            int cy = h0 + th; float r = 2.2f + U.Hash(x, z, seed + 1) * .9f;
            for (int dy = -2; dy <= 3; dy++)
                for (int dz = -3; dz <= 3; dz++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        float rr = r * (dy > 1 ? .62f : dy < -1 ? .8f : 1);
                        float d = Mathf.Sqrt(dx * dx + dz * dz + dy * dy * 1.3f);
                        if (d > rr + (U.Hash3(x + dx, h0 + dy, z + dz, seed) - .5f) * .9f) continue;
                        if (V.Get(x + dx, cy + dy, z + dz) != B.Air) continue;
                        V.Set(x + dx, cy + dy, z + dz, dark || U.Hash3(x + dx, cy + dy, z + dz, 5) > .82f ? B.LeavesDark : B.Leaves);
                    }
            Block[x, z] = true;
        }
        public void Palm(int x, int z, int seed)
        {
            int h0 = H[x, z]; int th = 6 + (int)(U.Hash(x, z, seed) * 3); int lx = 0, lz = 0;
            for (int y = 0; y < th; y++) { if (y == th / 2) lx = U.Hash(x, z, seed + 2) > .5f ? 1 : 0; V.Set(x + lx, h0 + y, z + lz, B.Log); }
            int top = h0 + th; int cx = x + lx;
            V.Set(cx, top, z, B.PalmLeaf);
            for (int a = 0; a < 6; a++)
            {
                float ang = a / 6f * Mathf.PI * 2 + U.Hash(x, z, seed) * 2;
                for (int k = 1; k <= 4; k++)
                {
                    int px = cx + Mathf.RoundToInt(Mathf.Cos(ang) * k), pz = z + Mathf.RoundToInt(Mathf.Sin(ang) * k), py = top - (k > 2 ? k - 2 : 0);
                    V.Set(px, py, pz, B.PalmLeaf);
                }
            }
            Block[x, z] = true;
        }

        // ---------- kaunistused: rohututid ja kivid (eraldi võrgud) ----------
        public void Tufts(int count, int seed, System.Func<int, int, bool> ok, Color tint)
        {
            var mb = new MeshB(); var uv = new Rect(0, 0, 1, 1); int made = 0;
            for (int i = 0; i < count * 4 && made < count; i++)
            {
                int x = 1 + (int)(U.Hash(i, 1, seed) * (N - 2)), z = 1 + (int)(U.Hash(i, 2, seed) * (N - 2));
                if (!ok(x, z)) continue;
                var top = V.Get(x, H[x, z] - 1, z); if (top != B.Grass && top != B.Flowers && top != B.Moss) continue;
                var p = V.Origin + new Vector3((x + U.Hash(i, 3, seed)) * Vol.S, H[x, z] * Vol.S - .02f, (z + U.Hash(i, 4, seed)) * Vol.S);
                float s = .35f + U.Hash(i, 5, seed) * .35f, a = U.Hash(i, 6, seed) * 180;
                for (int k = 0; k < 2; k++)
                {
                    var r = Quaternion.Euler(0, a + k * 90, 0); var dx = r * Vector3.right * s * .5f;
                    mb.Quad(p - dx, p + dx, p + dx + Vector3.up * s, p - dx + Vector3.up * s, Vector3.up, uv, 0, true);
                }
                made++;
            }
            var go = mb.Go("rohi", Root, Mats.Tuft);
            var mr = go.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public GameObject Rock(Vector3 p, float s, int seed, Color col)
        {
            var mb = new MeshB();
            for (int i = 0; i < 3; i++)
            {
                var o = new Vector3((U.Hash(seed, i, 1) - .5f) * s * .7f, s * (.25f + U.Hash(seed, i, 2) * .2f), (U.Hash(seed, i, 3) - .5f) * s * .7f);
                mb.Box(o, new Vector3(s * (.6f + U.Hash(seed, i, 4) * .4f), s * (.45f + U.Hash(seed, i, 5) * .3f), s * (.6f + U.Hash(seed, i, 6) * .4f)), Quaternion.Euler(U.Hash(seed, i, 7) * 20, U.Hash(seed, i, 8) * 90, U.Hash(seed, i, 9) * 20), Pal.Uv(U.Mul(col, .9f + U.Hash(seed, i, 10) * .2f)));
            }
            var go = mb.Go("kivi", Root, Pal.Mat); go.transform.position = p; Rocks.Add(new Vector4(p.x, p.y, p.z, s)); return go;
        }
        public void Finish(string name)
        {
            Pal.Apply();
            V.Build(Root, name);
        }
    }
}
