// Uus sujuv saar (Ott 16.11: „suured kohmakad klotsid maha“, O-189 U1): maastik kõrguskaardist, mitte klotsidest.
// Välimuse pakk tuleb disainilõimest (projektifailid klotsisaar/saar_unity/ → Resources/Saar/):
//   info.json   {"laius":m,"korgus_max":m,"meretase":m,"res":N}
//   korgus.bytes  .r16 (16-bit little-endian, N×N, rida 0 = z 0)
//   alad.bytes    PNG: R rand, G rohi, B kalju, A mets (valikuline)
//   objektid.json [{"tyyp":"puu|kivi|maja|...","x":m,"z":m,"poore":kraadid,"skaala":1}] (meetrid kõrguskaardi nurgast)
//   glb/<tyyp>.bytes GLB mudelid (Y üles, 1 = 1 m, päritolu põhja keskel)
// Paki puudumisel tehakse proovisaar koodist (sama kuju: rand, rohi, küngas, kaljud, mets, rada).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public class Maastik
    {
        public int R; public float Size, MaxH, SeaY; public float[] Hm; // kõrgus meetrites, R×R
        public Vector3 Origin;   // kõrguskaardi (0,0) nurk maailmas
        public readonly Dictionary<string, Vector3> Pts = new Dictionary<string, Vector3>();
        public float Cell { get { return Size / (R - 1); } }

        public float H(int x, int z) { x = Mathf.Clamp(x, 0, R - 1); z = Mathf.Clamp(z, 0, R - 1); return Hm[z * R + x]; }
        public float GroundY(Vector3 p)
        {
            float fx = (p.x - Origin.x) / Cell, fz = (p.z - Origin.z) / Cell;
            if (fx < 0 || fz < 0 || fx > R - 1 || fz > R - 1) return SeaY - 1.5f;
            int x = Mathf.FloorToInt(fx), z = Mathf.FloorToInt(fz); float tx = fx - x, tz = fz - z;
            // sama kolmnurk mis võrgus (diagonaal a→d)
            float a = H(x, z), b = H(x + 1, z), c = H(x, z + 1), d = H(x + 1, z + 1);
            float h = tx > tz ? a + (b - a) * tx + (d - b) * tz : a + (d - c) * tx + (c - a) * tz;
            h += Origin.y;
            for (int i = 0; i < Decks.Count; i++) h = Mathf.Max(h, Decks[i].On(p)); // sild/kai
            return h;
        }
        /// kõnnitav laud (sild, kai): keskpunkt, pööre, pool-laius/pikkus, pinna kõrgus
        public struct Deck
        {
            public Vector3 C; public float Rot, HW, HL, Y;
            public float On(Vector3 p)
            {
                var l = Quaternion.Euler(0, -Rot, 0) * (p - C);
                return Mathf.Abs(l.x) <= HW && Mathf.Abs(l.z) <= HL ? Y : -999;
            }
        }
        public readonly List<Deck> Decks = new List<Deck>();
        public bool OnDeck(Vector3 p) { foreach (var d in Decks) if (d.On(p) > -900) return true; return false; }
        public Vector3 Normal(float wx, float wz)
        {
            float e = Cell;
            float hl = GroundY(new Vector3(wx - e, 0, wz)), hr = GroundY(new Vector3(wx + e, 0, wz)), hd = GroundY(new Vector3(wx, 0, wz - e)), hu = GroundY(new Vector3(wx, 0, wz + e));
            return new Vector3(hl - hr, 2 * e, hd - hu).normalized;
        }
        public float Slope(Vector3 p) { return Vector3.Angle(Normal(p.x, p.z), Vector3.up); }
        public readonly List<Vector4> Blockers = new List<Vector4>(); // puutüved, kivid, majad: x, z, raadius
        public readonly List<Vector4> River = new List<Vector4>();    // jõgi: x, z, veepind, laius (maailmas)
        public Vector4 Pond = new Vector4(0, 0, -99, 0);              // tiik: x, z, veepind, raadius
        public float WaterAt(Vector3 p)
        {   // siseveekogu pind (või -999)
            float best = -999;
            for (int i = 0; i + 1 < River.Count; i++)
            {
                var a = River[i]; var b = River[i + 1]; float t;
                float d = World.SegDist(new Vector2(p.x, p.z), new Vector2(a.x, a.y), new Vector2(b.x, b.y), out t);
                if (d < Mathf.Lerp(a.w, b.w, t) * .5f) best = Mathf.Max(best, Mathf.Lerp(a.z, b.z, t));
            }
            if (Pond.w > 0 && new Vector2(p.x - Pond.x, p.z - Pond.y).magnitude < Pond.w) best = Mathf.Max(best, Pond.z);
            return best;
        }
        public bool Walk(Vector3 p)
        {
            if (OnDeck(p)) return true;
            float g = GroundY(p); if (g < SeaY + .05f || Slope(p) > 38) return false;
            if (g < WaterAt(p) - .15f) return false;
            foreach (var b in Blockers) { float dx = p.x - b.x, dz = p.z - b.y; if (dx * dx + dz * dz < b.z * b.z) return false; }
            return true;
        }
        public Vector3 At(float x, float z) { var p = new Vector3(x, 0, z); p.y = GroundY(p); return p; }
    }

    public class Saar2 : MonoBehaviour
    {
        public Maastik M; Mesh tuft; Material tuftMat; readonly List<Matrix4x4[]> grass = new List<Matrix4x4[]>(); RenderParams rp;
        // alade kaal igas kõrguskaardi punktis: rand, rohi, kalju, mets
        float[] sand, rock, forest, path;
        static readonly Color Sand = U.Hex("#e9d3a1"), SandWet = U.Hex("#c9ad7c"), Grass0 = U.Hex("#7cc24a"), Grass1 = U.Hex("#5aa83a"), Grass2 = U.Hex("#9bcf55"),
            Rock0 = U.Hex("#8d8a84"), Rock1 = U.Hex("#6f6a63"), Dirt = U.Hex("#b08a5a"), Forest = U.Hex("#4e8f33");

        public static Saar2 Build(Transform parent)
        {
            var go = new GameObject("Saar2"); go.transform.SetParent(parent, false);
            var s = go.AddComponent<Saar2>(); s.Make(); return s;
        }

        void Make()
        {
            M = LoadPack() ?? Procedural();
            Areas();
            Terrain();
            var objs = LoadObjects() ?? ProcObjects();
            Objects(objs);
            Waters();
            Grass();
        }

        // ---------- pakk ----------
        Maastik LoadPack()
        {
            var info = Resources.Load<TextAsset>("Saar/info"); var raw = Resources.Load<TextAsset>("Saar/korgus");
            if (info == null || raw == null) return null;
            var j = Json.Parse(info.text);
            int R0 = Json.I(j, "pikslid", Json.I(j, "res", 0)); float size = Json.F(j, "kylg_m", Json.F(j, "laius", 200)), maxH = Json.F(j, "korgus_max_m", Json.F(j, "korgus_max", 30));
            var b = raw.bytes; if (R0 <= 0) R0 = Mathf.RoundToInt(Mathf.Sqrt(b.Length / 2f));
            if (b.Length < R0 * R0 * 2) { Debug.LogError("[K] korgus.bytes liiga lühike"); return null; }
            // võrgu tihedus telefoni järgi: kõrge 0,5 m, muidu 1 m (sama võrk ka kõndimiseks)
            int step = 1; float want = Look.I != null && Look.I.Quality >= 2 ? .5f : 1f;
            while ((R0 - 1) % (step * 2) == 0 && size / ((R0 - 1) / (step * 2)) <= want) step *= 2;
            var m = new Maastik { R = (R0 - 1) / step + 1, Size = size, MaxH = maxH };
            m.Hm = new float[m.R * m.R];
            for (int z = 0; z < m.R; z++) for (int x = 0; x < m.R; x++)
                {
                    int i = (z * step) * R0 + x * step; m.Hm[z * m.R + x] = (b[2 * i] | (b[2 * i + 1] << 8)) / 65535f * maxH;
                }
            m.Origin = new Vector3(-size / 2, 0, -size / 2); m.SeaY = Json.F(j, "meretase_m", Json.F(j, "meretase", 2));
            var kohad = Json.O(j, "kohad");
            if (kohad != null) foreach (var kv in kohad) m.Pts[kv.Key] = m.At(Json.F(kv.Value, "x") + m.Origin.x, Json.F(kv.Value, "z") + m.Origin.z);
            var jogi = Json.L(j, "jogi");
            if (jogi != null) foreach (var o in jogi) m.River.Add(new Vector4(Json.F(o, "x") + m.Origin.x, Json.F(o, "z") + m.Origin.z, Json.F(o, "vesi"), Json.F(o, "laius", 3)));
            var tiik = Json.O(j, "tiik");
            if (tiik != null) m.Pond = new Vector4(Json.F(tiik, "x") + m.Origin.x, Json.F(tiik, "z") + m.Origin.z, Json.F(tiik, "vesi"), Json.F(tiik, "r", 5));
            var kosk = Json.L(j, "kosk");
            if (kosk != null && kosk.Count == 2) { Fall0 = new Vector3(Json.F(kosk[0], "x") + m.Origin.x, Json.F(kosk[0], "y"), Json.F(kosk[0], "z") + m.Origin.z); Fall1 = new Vector3(Json.F(kosk[1], "x") + m.Origin.x, Json.F(kosk[1], "y"), Json.F(kosk[1], "z") + m.Origin.z); }
            // vanad nimed (pildid, kaamera): küngas = Vanapuu, rand = Numbriranna, maja = Küla
            foreach (var al in new[] { "kyngas|Vanapuu", "rand|Numbriranna", "maja|Küla" }) { var q = al.Split('|'); if (!m.Pts.ContainsKey(q[0]) && m.Pts.ContainsKey(q[1])) m.Pts[q[0]] = m.Pts[q[1]]; }
            if (!m.Pts.ContainsKey("spawn")) m.Pts["spawn"] = m.Pts.ContainsKey("Küla") ? m.Pts["Küla"] + new Vector3(2, 0, -3) : m.At(0, 0);
            m.Pts["spawn"] = m.At(m.Pts["spawn"].x, m.Pts["spawn"].z);
            Debug.Log("[K] saare pakk: " + R0 + "² → võrk " + m.R + "², " + size + " m, meri " + m.SeaY);
            return m;
        }
        Vector3 Fall0, Fall1;
        List<Obj> LoadObjects()
        {
            var t = Resources.Load<TextAsset>("Saar/objektid"); if (t == null) return null;
            var l = Json.Parse(t.text) as List<object>; if (l == null) return null;
            var r = new List<Obj>();
            foreach (var o in l) r.Add(new Obj { T = Json.S(o, "tyyp") ?? "puu", X = Json.F(o, "x") + M.Origin.x, Z = Json.F(o, "z") + M.Origin.z, Rot = Json.F(o, "poore"), S = Json.F(o, "skaala", 1), Y = Json.F(o, "y", -999), L = Json.F(o, "pikkus", 0), V = Json.I(o, "variant", 0) });
            return r;
        }
        struct Obj { public string T; public float X, Z, Rot, S, Y, L; public int V; }

        // ---------- proovisaar koodist ----------
        static readonly Vector2[] Trail = { new Vector2(6, -46), new Vector2(2, -30), new Vector2(-6, -16), new Vector2(-4, -2), new Vector2(6, 10), new Vector2(14, 22) };
        Maastik Procedural()
        {
            var m = new Maastik { R = 257, Size = 160, MaxH = 30, SeaY = 2f };
            m.Origin = new Vector3(-m.Size / 2, 0, -m.Size / 2); m.Hm = new float[m.R * m.R];
            for (int z = 0; z < m.R; z++) for (int x = 0; x < m.R; x++)
                {
                    float wx = x * m.Cell + m.Origin.x, wz = z * m.Cell + m.Origin.z;
                    // saare kuju: ovaal + lainetav rand
                    float a = Mathf.Atan2(wz, wx), rr = 56 + 7 * Mathf.Sin(a * 3 + .7f) + 4 * Mathf.Sin(a * 5 + 2) + 6 * (U.Fbm(Mathf.Cos(a) * 2 + 9, Mathf.Sin(a) * 2 + 9, 4, 3) - .5f);
                    float d = new Vector2(wx * .95f, wz * 1.1f).magnitude / rr;            // 0 keskel, 1 rannajoonel
                    float land = 1 - U.Smooth(Mathf.InverseLerp(.72f, 1.08f, d));           // 1 sisemaal, 0 meres
                    float h = Mathf.Lerp(-3f, 3.2f, land);                                   // rand → rohumaa
                    h += land * (U.Fbm(wx * .025f, wz * .025f, 11, 4) - .45f) * 5f;          // pehmed künkad
                    // küngas kirdes kaljuseinaga
                    float hd = Vector2.Distance(new Vector2(wx, wz), new Vector2(18, 24));
                    h += 15 * U.Smooth(1 - hd / 26f) + 6 * U.Smooth(1 - hd / 12f);
                    float cliff = U.Smooth(Mathf.InverseLerp(.3f, .7f, U.Fbm(wx * .05f + 3, wz * .05f, 7, 3))) * U.Smooth(1 - hd / 20f);
                    h += cliff * 5;
                    // tasane plats (maja ja Klotsu algus)
                    float pd = Vector2.Distance(new Vector2(wx, wz), new Vector2(-4, -6));
                    h = Mathf.Lerp(h, 3.6f, U.Smooth(1 - (pd - 7) / 6f) * land);
                    // rada siledaks
                    float td = World.PolyDist(new Vector2(wx, wz), Trail);
                    h = Mathf.Lerp(h, h * .85f + .4f, U.Smooth(1 - td / 2.5f) * .5f);
                    m.Hm[z * m.R + x] = Mathf.Max(h, -4) + 4;  // kõik ≥ 0 (meretase 4 + SeaY)
                }
            m.SeaY = 4f; // kõrguskaardi 4 m = rannajoon
            // punktid
            m.Pts["spawn"] = m.At(-2, -8);
            m.Pts["maja"] = m.At(-8, -2);
            m.Pts["kyngas"] = m.At(18, 24);
            m.Pts["rand"] = m.At(6, -46);
            return m;
        }
        List<Obj> ProcObjects()
        {
            var r = new List<Obj>();
            for (int i = 0; i < 900 && r.Count < 170; i++)
            {
                float x = (U.Hash(i, 1, 21) - .5f) * M.Size * .8f, z = (U.Hash(i, 2, 21) - .5f) * M.Size * .8f;
                var p = M.At(x, z); if (p.y < M.SeaY + 1.2f || M.Slope(p) > 26) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-4, -6)) < 13) continue;
                if (World.PolyDist(new Vector2(x, z), Trail) < 3.2f) continue;
                float f = Forest01(x, z); if (U.Hash(i, 3, 21) > .12f + f * .85f) continue;
                r.Add(new Obj { T = "puu", X = x, Z = z, Rot = U.Hash(i, 4, 21) * 360, S = .8f + U.Hash(i, 5, 21) * .5f });
            }
            for (int i = 0; i < 400 && r.Count < 230; i++)
            {
                float x = (U.Hash(i, 1, 22) - .5f) * M.Size * .85f, z = (U.Hash(i, 2, 22) - .5f) * M.Size * .85f;
                var p = M.At(x, z); if (p.y < M.SeaY - .4f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-4, -6)) < 9) continue;
                bool beach = p.y < M.SeaY + 1.5f, steep = M.Slope(p) > 22;
                if (!beach && !steep && U.Hash(i, 3, 22) > .15f) continue;
                r.Add(new Obj { T = "kivi", X = x, Z = z, Rot = U.Hash(i, 4, 22) * 360, S = .5f + U.Hash(i, 5, 22) * (steep ? 1.6f : .9f) });
            }
            r.Add(new Obj { T = "maja", X = -8, Z = -2, Rot = 160, S = 1 });
            return r;
        }
        float Forest01(float x, float z) { return U.Smooth(Mathf.InverseLerp(.48f, .62f, U.Fbm(x * .03f + 40, z * .03f, 13, 3))); }

        // ---------- alad ----------
        void Areas()
        {
            int R = M.R; sand = new float[R * R]; rock = new float[R * R]; forest = new float[R * R]; path = new float[R * R];
            Texture2D map = Png("Saar/alad"), rada = Png("Saar/rada");
            for (int z = 0; z < R; z++) for (int x = 0; x < R; x++)
                {
                    int i = z * R + x; float wx = x * M.Cell + M.Origin.x, wz = z * M.Cell + M.Origin.z; var p = new Vector3(wx, 0, wz); float h = M.H(x, z), sl = M.Slope(p);
                    if (map != null)
                    {
                        var c = map.GetPixelBilinear(x / (R - 1f), z / (R - 1f));
                        sand[i] = c.r; rock[i] = Mathf.Max(c.b, U.Smooth(Mathf.InverseLerp(34, 46, sl))); forest[i] = c.a; path[i] = rada != null ? rada.GetPixelBilinear(x / (R - 1f), z / (R - 1f)).r : 0;
                        continue;
                    }
                    sand[i] = 1 - U.Smooth(Mathf.InverseLerp(M.SeaY + .7f, M.SeaY + 1.7f, h + (U.Noise(wx * .3f, wz * .3f, 3) - .5f) * .5f));
                    rock[i] = U.Smooth(Mathf.InverseLerp(26, 38, sl + (U.Noise(wx * .2f, wz * .2f, 4) - .5f) * 8));
                    forest[i] = Forest01(wx, wz);
                    path[i] = U.Smooth(1 - World.PolyDist(new Vector2(wx, wz), Trail) / 1.6f) * (1 - sand[i]);
                }
        }
        static Texture2D Png(string res)
        {
            var t = Resources.Load<TextAsset>(res); if (t == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false); return tex.LoadImage(t.bytes) ? tex : null; // pildi alaserv = lõuna (z = 0)
        }
        float Area(float[] a, float wx, float wz)
        {
            float fx = Mathf.Clamp((wx - M.Origin.x) / M.Cell, 0, M.R - 1.001f), fz = Mathf.Clamp((wz - M.Origin.z) / M.Cell, 0, M.R - 1.001f);
            int x = (int)fx, z = (int)fz; float tx = fx - x, tz = fz - z; int R = M.R;
            return Mathf.Lerp(Mathf.Lerp(a[z * R + x], a[z * R + x + 1], tx), Mathf.Lerp(a[(z + 1) * R + x], a[(z + 1) * R + x + 1], tx), tz);
        }

        // ---------- maapind: võrk + värvitekstuur ----------
        void Terrain()
        {
            int TS = 2048; var px = new Color32[TS * TS];
            for (int y = 0; y < TS; y++) for (int x = 0; x < TS; x++)
                {
                    float wx = M.Origin.x + (x + .5f) / TS * M.Size, wz = M.Origin.z + (y + .5f) / TS * M.Size;
                    float n1 = U.Noise(wx * .9f, wz * .9f, 1), n2 = U.Fbm(wx * .12f, wz * .12f, 2, 3), n3 = U.Noise(wx * 3.1f, wz * 3.1f, 5);
                    Color g = Color.Lerp(Color.Lerp(Grass1, Grass0, n2), Grass2, Mathf.Clamp01(n1 * 1.4f - .7f)) * (.92f + n3 * .12f);
                    g = Color.Lerp(g, Forest * (.9f + n3 * .15f), Area(forest, wx, wz) * .65f);
                    float h = M.GroundY(new Vector3(wx, 0, wz));
                    Color s = Color.Lerp(SandWet, Sand, U.Smooth(Mathf.InverseLerp(M.SeaY - .1f, M.SeaY + .6f, h))) * (.95f + n3 * .08f);
                    Color r = Color.Lerp(Rock1, Rock0, U.Noise(wx * .6f, wz * 1.8f, 7)) * (.9f + n3 * .2f);
                    Color c = Color.Lerp(g, s, Area(sand, wx, wz));
                    c = Color.Lerp(c, Dirt * (.9f + n3 * .15f), Area(path, wx, wz) * .9f);
                    c = Color.Lerp(c, r, Area(rock, wx, wz));
                    c.a = 1; px[y * TS + x] = c;
                }
            var tex = new Texture2D(TS, TS, TextureFormat.RGBA32, true); tex.SetPixels32(px); tex.Apply(true, true); tex.wrapMode = TextureWrapMode.Clamp; tex.anisoLevel = 4;
            var mat = Mats.Lit(tex, Color.white, .08f);

            int R = M.R, CH = 32;
            for (int cz = 0; cz < R - 1; cz += CH) for (int cx = 0; cx < R - 1; cx += CH)
                {
                    int nx = Mathf.Min(CH, R - 1 - cx), nz = Mathf.Min(CH, R - 1 - cz);
                    var P = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>(); var T = new List<int>();
                    for (int z = 0; z <= nz; z++) for (int x = 0; x <= nx; x++)
                        {
                            int gx = cx + x, gz = cz + z; float wx = M.Origin.x + gx * M.Cell, wz = M.Origin.z + gz * M.Cell;
                            P.Add(new Vector3(wx, M.Origin.y + M.H(gx, gz), wz));
                            float hl = M.H(gx - 1, gz), hr = M.H(gx + 1, gz), hd = M.H(gx, gz - 1), hu = M.H(gx, gz + 1);
                            N.Add(new Vector3(hl - hr, 2 * M.Cell, hd - hu).normalized);
                            UV.Add(new Vector2(gx / (R - 1f), gz / (R - 1f)));
                        }
                    for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++)
                        {
                            int a = z * (nx + 1) + x, b = a + 1, c = a + nx + 1, d = c + 1;
                            T.Add(a); T.Add(c); T.Add(d); T.Add(a); T.Add(d); T.Add(b);
                        }
                    var mesh = new Mesh { name = "maa", indexFormat = IndexFormat.UInt32 };
                    mesh.SetVertices(P); mesh.SetNormals(N); mesh.SetUVs(0, UV); mesh.SetTriangles(T, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents();
                    var go = new GameObject("maa"); go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                }
        }

        // ---------- puud, kivid, maja ----------
        void Objects(List<Obj> objs)
        {
            var glb = new Dictionary<string, Glb>();
            var trees = new MeshB(); var rocks = new MeshB(); int nT = 0;
            foreach (var o in objs)
            {
                var p = M.At(o.X, o.Z);
                Glb g; if (!glb.TryGetValue(o.T, out g)) { var ta = Resources.Load<TextAsset>("Saar/glb/" + o.T); g = ta != null ? new Glb(ta.bytes) : null; glb[o.T] = g; }
                if (g != null)
                {
                    var inst = g.Spawn(transform, o.T, 0).transform;   // 0 = mudeli oma mõõt
                    inst.position = p; inst.rotation = Quaternion.Euler(0, o.Rot, 0); inst.localScale *= o.S;
                    M.Blockers.Add(new Vector4(o.X, o.Z, o.T == "maja" ? 3.5f * o.S : o.T == "puu" ? .45f * o.S : .6f * o.S, 0));
                    continue;
                }
                var rot = Quaternion.Euler(0, o.Rot, 0); float s = o.S; int seed = (int)(o.X * 13 + o.Z * 7);
                switch (o.T)
                {
                    case "puu": case "lehtpuu": case "vanapuu": Leafy(trees, p, rot, s, seed, o.T == "vanapuu"); nT++; break;
                    case "kask": Birch(trees, p, rot, s, seed); nT++; break;
                    case "kuusk": Spruce(trees, p, rot, s, seed); nT++; break;
                    case "poosas":
                        for (int i = 0; i < 4; i++) { float a2 = i * 1.7f + seed; var c = p + rot * new Vector3(Mathf.Cos(a2) * .6f, .45f, Mathf.Sin(a2) * .6f) * s; float r = (.75f + U.Hash(seed, i, 5) * .3f) * s; trees.Sphere(c, new Vector3(r, r * .8f, r), 10, rot, Pal.Uv(Color.Lerp(U.Hex("#3f7a2a"), U.Hex("#6fa83e"), U.Hash(seed, i, 6)))); }
                        M.Blockers.Add(new Vector4(o.X, o.Z, .9f * s, 0)); break;
                    case "kivi":
                    {
                        var c = p + Vector3.up * .15f * s; var col = Color.Lerp(Rock1, Rock0, U.Hash(seed, 1, 9));
                        rocks.Sphere(c, new Vector3(1.1f, .7f, .9f) * s, 10, rot, Pal.Uv(col));
                        if (s > 1) rocks.Sphere(c + rot * new Vector3(.7f, -.1f, .3f) * s, new Vector3(.6f, .45f, .55f) * s, 8, rot, Pal.Uv(col * .92f));
                        M.Blockers.Add(new Vector4(o.X, o.Z, .8f * s, 0)); break;
                    }
                    case "maja": House(p, rot, s, o.V == 1 ? "#3f6fa8" : o.V == 2 ? "#5b8a3c" : "#c4553b", o.V == 1 ? "#f2ead8" : "#efe2c8"); break;
                    case "kodu": House(p, rot, s * 1.1f, "#e0913a", "#fff4dc"); break;
                    default: Prop(rocks, o, p, rot, s, seed); break;
                }
                if (trees.P.Count > 50000) { Flush(trees, "puud"); trees = new MeshB(); }
                if (rocks.P.Count > 50000) { Flush(rocks, "kivid"); rocks = new MeshB(); }
            }
            Flush(trees, "puud"); Flush(rocks, "kivid");
            Debug.Log("[K] saar2: " + nT + " puud, " + objs.Count + " objekti");
        }
        static readonly Rect TrunkC = Pal.Uv(U.Hex("#7a5432"));
        void Leafy(MeshB t, Vector3 p, Quaternion rot, float s, int seed, bool big)
        {
            float th = (big ? 4.2f : 3.2f) * s;
            t.Cyl(p + Vector3.up * th * .5f, (big ? .55f : .22f) * s, th + .3f, 10, rot, TrunkC, 0, false, (big ? .3f : .14f) * s);
            int k = big ? 10 : 4 + (seed & 3);
            for (int i = 0; i < k; i++)
            {
                float a = i / (float)k * Mathf.PI * 2 + U.Hash(seed, i, 1), rr = i == 0 ? 0 : (big ? 1.5f : 1.1f) * s;
                var c = p + new Vector3(Mathf.Cos(a) * rr, th + .6f * s + (i == 0 ? .9f * s : U.Hash(seed, i, 2) * .8f * s), Mathf.Sin(a) * rr);
                float rad = (i == 0 ? 1.9f : 1.35f + U.Hash(seed, i, 3) * .4f) * s;
                t.Sphere(c, new Vector3(rad, rad * .85f, rad), 12, rot, Pal.Uv(Color.Lerp(U.Hex("#3f8f2c"), U.Hex("#78bf3f"), U.Hash(seed, i, 4))));
            }
            M.Blockers.Add(new Vector4(p.x, p.z, (big ? .9f : .45f) * s, 0));
        }
        void Birch(MeshB t, Vector3 p, Quaternion rot, float s, int seed)
        {
            float th = 4.4f * s; var bark = Pal.Uv(U.Hex("#ece7dc"));
            t.Cyl(p + Vector3.up * th * .5f, .15f * s, th + .3f, 8, rot, bark, 0, false, .09f * s);
            for (int i = 0; i < 4; i++) t.Cyl(p + Vector3.up * (.8f + i * .9f) * s, .16f * s, .08f * s, 8, rot, Pal.Uv(U.Hex("#3a3631")), 0, false); // tumedad triibud
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.3f + seed, rr = i == 0 ? 0 : .8f * s;
                var c = p + new Vector3(Mathf.Cos(a) * rr, th + (i == 0 ? .8f : U.Hash(seed, i, 2) * .9f - .2f) * s, Mathf.Sin(a) * rr);
                float rad = (1f + U.Hash(seed, i, 3) * .35f) * s;
                t.Sphere(c, new Vector3(rad * .9f, rad * 1.1f, rad * .9f), 10, rot, Pal.Uv(Color.Lerp(U.Hex("#7fb848"), U.Hex("#a7d05a"), U.Hash(seed, i, 4))));
            }
            M.Blockers.Add(new Vector4(p.x, p.z, .35f * s, 0));
        }
        void Spruce(MeshB t, Vector3 p, Quaternion rot, float s, int seed)
        {
            t.Cyl(p + Vector3.up * .8f * s, .2f * s, 1.6f * s, 8, rot, TrunkC, 0, false, .16f * s);
            for (int i = 0; i < 4; i++)
            {
                float y = (1.1f + i * 1.25f) * s, r = (2.1f - i * .42f) * s;
                var col = Color.Lerp(U.Hex("#24481b"), U.Hex("#3d6e2c"), U.Hash(seed, i, 7));
                t.Cyl(p + Vector3.up * (y + 1f * s), r, 2f * s, 12, rot, Pal.Uv(col), 0, true, .05f * s);
            }
            M.Blockers.Add(new Vector4(p.x, p.z, .45f * s, 0));
        }
        void Prop(MeshB b, Obj o, Vector3 p, Quaternion rot, float s, int seed)
        {
            var wood = Pal.Uv(U.Hex("#8a5a35")); var plank = Pal.Uv(U.Hex("#a8774a")); var stone = Pal.Uv(U.Hex("#9a948b"));
            switch (o.T)
            {
                case "kaev":
                    b.Cyl(p + Vector3.up * .45f * s, .9f * s, .9f * s, 14, rot, stone);
                    b.Cyl(p + Vector3.up * .91f * s, .7f * s, .02f * s, 14, rot, Pal.Uv(U.Hex("#2f6f8a")));
                    for (int k = -1; k <= 1; k += 2) b.Box(p + rot * new Vector3(k * .8f, 1.5f, 0) * s, new Vector3(.12f, 1.4f, .12f) * s, rot, wood);
                    b.Box(p + rot * new Vector3(0, 2.3f, 0) * s, new Vector3(2.1f, .14f, 1.4f) * s, rot * Quaternion.Euler(0, 0, 0), Pal.Uv(U.Hex("#c4553b")));
                    M.Blockers.Add(new Vector4(o.X, o.Z, 1f * s, 0)); break;
                case "tuletorn":
                    for (int i = 0; i < 6; i++)
                        b.Cyl(p + Vector3.up * (1.1f + i * 2f) * s, (1.9f - i * .18f) * s, 2f * s, 18, rot, Pal.Uv(U.Hex(i % 2 == 0 ? "#f4f1ea" : "#d2453a")), 0, i == 5, (1.9f - (i + 1) * .18f) * s);
                    b.Cyl(p + Vector3.up * 13.2f * s, .95f * s, 1.4f * s, 14, rot, Pal.Uv(U.Hex("#ffe08a")));
                    b.Cyl(p + Vector3.up * 14.4f * s, 1.15f * s, 1.1f * s, 14, rot, Pal.Uv(U.Hex("#d2453a")), 0, true, .1f * s);
                    M.Blockers.Add(new Vector4(o.X, o.Z, 2f * s, 0)); break;
                case "koobas":
                    b.Sphere(p + Vector3.up * .4f * s, new Vector3(2.4f, 2.2f, 1.2f) * s, 14, rot, Pal.Uv(U.Hex("#1c1a18")));
                    for (int i = 0; i < 7; i++) { float a = Mathf.PI * (i / 6f); b.Sphere(p + rot * new Vector3(Mathf.Cos(a) * 2.7f, Mathf.Sin(a) * 2.6f, -.4f) * s, Vector3.one * (.8f + U.Hash(seed, i, 3) * .4f) * s, 9, rot, Pal.Uv(Color.Lerp(Rock1, Rock0, U.Hash(seed, i, 4)))); }
                    break;
                case "paat":
                    b.Sphere(p + Vector3.up * (M.SeaY - p.y + .2f), new Vector3(1.1f, .5f, 2.6f) * s, 12, rot, Pal.Uv(U.Hex("#b4523c")));
                    b.Box(new Vector3(p.x, M.SeaY + .55f, p.z), new Vector3(1.6f, .1f, 3.6f) * s, rot, plank);
                    break;
                case "kai": case "sild":
                {
                    bool kai = o.T == "kai"; float len = o.L > 0 ? o.L : 6, w = kai ? 3f : 2.2f;
                    var dir = rot * Vector3.forward; var c = kai ? p + dir * len * .5f : p;
                    float water = Mathf.Max(M.SeaY, M.WaterAt(c)), y = kai ? M.SeaY + .7f : Mathf.Max(o.Y > -900 ? o.Y : p.y, water) + .55f;
                    // otsad maapinnaga ühte (sild): kõrgem kallas
                    if (!kai) y = Mathf.Max(y, Mathf.Min(M.GroundY(c - dir * len * .5f), M.GroundY(c + dir * len * .5f)) + .05f);
                    c.y = y;
                    int n = Mathf.Max(3, Mathf.RoundToInt(len / .55f));
                    for (int i = 0; i < n; i++)
                    {
                        var q = c + dir * ((i + .5f) / n - .5f) * len; q.y = y - .07f;
                        b.Box(q, new Vector3(w, .14f, len / n * .9f), rot, Pal.Uv(Color.Lerp(U.Hex("#9c6c40"), U.Hex("#b8875a"), U.Hash(seed, i, 2))));
                    }
                    for (int i = 0; i <= (kai ? 6 : 2); i++)
                        for (int k = -1; k <= 1; k += 2)
                        {
                            var q = c + dir * (i / (kai ? 6f : 2f) - .5f) * len + rot * Vector3.right * k * (w * .5f - .1f);
                            float bot = Mathf.Min(M.GroundY(q) - .3f, y - 1.2f);
                            b.Cyl(new Vector3(q.x, (bot + y + (kai ? .3f : .9f)) * .5f, q.z), .11f, y + (kai ? .3f : .9f) - bot, 8, rot, wood);
                        }
                    if (!kai) for (int k = -1; k <= 1; k += 2) b.Box(c + rot * new Vector3(k * (w * .5f - .1f), .85f, 0), new Vector3(.1f, .1f, len), rot, wood);
                    M.Decks.Add(new Maastik.Deck { C = c, Rot = o.Rot, HW = w * .5f - .15f, HL = len * .5f + (kai ? 0 : .6f), Y = y });
                    break;
                }
            }
        }
        void Flush(MeshB b, string n) { if (b.P.Count == 0) return; var go = b.Go(n, transform, Pal.Mat); go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On; }
        void House(Vector3 p, Quaternion rot, float s, string roofC = "#c4553b", string wallC = "#efe2c8")
        {   // ajutine pehme maja (päris maja tuleb disainipakist GLB-na)
            var b = new MeshB(); var wall = Pal.Uv(U.Hex(wallC)); var roof = Pal.Uv(U.Hex(roofC)); var wood = Pal.Uv(U.Hex("#8a5a35"));
            var c = p + Vector3.up * 1.6f * s;
            b.Box(c, new Vector3(6, 3.2f, 5) * s, rot, wall);
            for (int i = 0; i < 6; i++)
            {   // katus astmeteta: kaks kaldpinda kitsenevatest kastidest
                float t = i / 6f; b.Box(p + rot * new Vector3(0, (3.4f + t * 2.2f) * s, 0), new Vector3(6.6f * s, .45f * s, (5.8f - t * 5.4f) * s), rot, roof);
            }
            b.Box(p + rot * new Vector3(0, 1.1f * s, -2.52f * s), new Vector3(1.1f, 2.2f, .1f) * s, rot, wood);
            var go = b.Go("maja", transform, Pal.Mat); go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            M.Blockers.Add(new Vector4(p.x, p.z, 3.4f * s, 0));
        }

        // ---------- jõgi, tiik, kosk ----------
        Material fresh, fall;
        void Waters()
        {
            var b = new MeshB(); var uv = new Rect(0, 0, 1, 1);
            for (int i = 0; i + 1 < M.River.Count; i++)
            {
                var a = M.River[i]; var c = M.River[i + 1];
                var pa = new Vector3(a.x, a.z + .02f, a.y); var pc = new Vector3(c.x, c.z + .02f, c.y);
                var d = (pc - pa); d.y = 0; var side = Vector3.Cross(Vector3.up, d.normalized);
                float wa = a.w * .5f + .7f, wc = c.w * .5f + .7f; float ext = .6f; var e = d.normalized * ext;
                b.Quad(pa - side * wa - e, pc - side * wc + e, pc + side * wc + e, pa + side * wa - e, Vector3.up, new Rect(0, i * .3f, 1, .3f), 0, true);
            }
            if (M.Pond.w > 0)
            {
                var c = new Vector3(M.Pond.x, M.Pond.z + .03f, M.Pond.y); int n = 28; float r = M.Pond.w + .6f;
                for (int i = 0; i < n; i++)
                {
                    float a0 = i / (float)n * Mathf.PI * 2, a1 = (i + 1) / (float)n * Mathf.PI * 2;
                    var p0 = c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r; var p1 = c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r;
                    b.Quad(c, p1, p1, p0, Vector3.up, uv, 0, true);
                }
            }
            if (b.Count > 0)
            {
                fresh = Mats.Water(new Color(.32f, .72f, .78f, .82f));
                b.Go("magevesi", transform, fresh).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            if (Fall1 != Fall0)
            {   // kosk: kaardus lint ülevalt alla
                var f = new MeshB(); var d = Fall1 - Fall0; var flat = new Vector3(d.x, 0, d.z); var side = Vector3.Cross(Vector3.up, flat.normalized) * 1.6f;
                int n = 8;
                for (int i = 0; i < n; i++)
                {
                    float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                    var q0 = Fall0 + flat * (t0 * t0 * .6f + t0 * .4f) + Vector3.up * d.y * t0; var q1 = Fall0 + flat * (t1 * t1 * .6f + t1 * .4f) + Vector3.up * d.y * t1;
                    q0 += flat.normalized * .4f; q1 += flat.normalized * .4f;
                    f.Quad(q0 - side, q1 - side, q1 + side, q0 + side, -flat.normalized, new Rect(0, t0, 1, 1f / n), 0, true);
                }
                fall = Mats.Water(new Color(.85f, .95f, 1f, .75f));
                f.Go("kosk", transform, fall).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ---------- rohi: instantsitud tutid ----------
        void Grass()
        {
            tuft = TuftMesh(); tuftMat = Mats.Cutout(Misc.Tuft(), U.Hex("#9fd36a")); tuftMat.enableInstancing = true;
            rp = new RenderParams(tuftMat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
            int want = Look.I != null ? new[] { 5000, 10000, 18000 }[Look.I.Quality] : 10000;
            var all = new List<Matrix4x4>();
            for (int i = 0; i < want * 4 && all.Count < want; i++)
            {
                float x = (U.Hash(i, 7, 31) - .5f) * M.Size, z = (U.Hash(i, 8, 31) - .5f) * M.Size;
                var p = M.At(x, z); if (p.y < M.SeaY + .4f) continue;
                if (Area(sand, x, z) > .3f || Area(rock, x, z) > .3f || Area(path, x, z) > .3f) continue;
                bool blocked = false; foreach (var b in M.Blockers) { float dx = x - b.x, dz = z - b.y; if (dx * dx + dz * dz < b.z * b.z * 1.2f) { blocked = true; break; } }
                if (blocked || M.OnDeck(p) || p.y < M.WaterAt(p) + .2f) continue;
                float s = .5f + U.Hash(i, 9, 31) * .6f;
                all.Add(Matrix4x4.TRS(p, Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, M.Normal(x, z), .5f)) * Quaternion.Euler(0, U.Hash(i, 10, 31) * 360, 0), new Vector3(s, s * (.8f + U.Hash(i, 11, 31) * .5f), s)));
            }
            for (int i = 0; i < all.Count; i += 1023) grass.Add(all.GetRange(i, Mathf.Min(1023, all.Count - i)).ToArray());
        }
        static Mesh TuftMesh()
        {
            var b = new MeshB();
            for (int k = 0; k < 3; k++)
            {
                var r = Quaternion.Euler(0, k * 60, 0); var a = r * new Vector3(-.35f, 0, 0); var c = r * new Vector3(.35f, 0, 0);
                b.Quad(a, c, c + Vector3.up * .55f, a + Vector3.up * .55f, r * Vector3.back, new Rect(0, 0, 1, 1), 0, true);
            }
            var m = b.Mesh("tutt");
            var n = new Vector3[m.vertexCount]; for (int i = 0; i < n.Length; i++) n[i] = Vector3.up; m.normals = n; // pehme valgus nagu maapind
            return m;
        }
        void Update()
        {
            float tt = Time.time;
            if (fresh != null) fresh.SetTextureOffset("_BaseMap", new Vector2(tt * .02f, tt * .05f));
            if (fall != null) fall.SetTextureOffset("_BaseMap", new Vector2(0, tt * .9f));
            if (tuft == null) return;
            foreach (var g in grass) Graphics.RenderMeshInstanced(rp, tuft, 0, g);
        }
    }
}
