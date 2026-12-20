// Kodusaar 2 klotsidest, etapp 4 (O-259): saar kokku kaardist Resources/Saar3/kaart.json (disainilõime kodu2_kaart.py, 60 × 60 ruutu à 2 m).
// Maapind: iga ruut = tulp tasemeni lvl × 3 m (muru/liiv pealt, kõnnipind), külg madalama naabri poole: kalju (kühmudega) või tugimüür (+ rinnatis, kui ülal linn).
// Osad: Klotsid osad (rect + suund), kõik 4 × 4 tükki kaupa ühte võrku (1 atlas + klaas) → vähe joonistuskutseid. Jõgi ja kosk on kaardil „vool lõunasse“: meie osa ülesvool = +z.
// Kaardi (x, z) → maailm (x − 60, y, z − 60): saar keskel. Klotsu: kõnnipind (kiht KOND), sein/serv Walk-is.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public class Saar3
    {
        public const float OFF = 60, SEAFLOOR = -3f;
        public int N = 60; public float Cell = 2, Floor = 3, SeaY = -.6f;
        public int[,] Lvl; public string[,] Pind; public float[,] Top; public Vector2[,] CP;
        public readonly List<P> Osad = new List<P>(); public Vector3 Spawn; public float SpawnYaw;
        public int Tris, Chunks; public float BuildMs;
        /// -kluba taevas3: taevasaar (O-205) – meri ära, saare all kihiline kaljupõhi (Klotsid.Kaljupohi), all pilvemeri (Env.SkyIsland)
        public readonly bool Sky = Env.On("taevas3");
        public class P { public string osa, nimi; public float x0, z0, x1, z1, y; public int lvl, rot, varvS = -1, varvK = -1; public string suund; public Vector3 Center { get { return W(new Vector3((x0 + x1) / 2, y, (z0 + z1) / 2)); } } public Vector3 Dir { get { return Quaternion.Euler(0, rot * 90, 0) * Vector3.forward; } } }
        public static Vector3 W(Vector3 m) { return new Vector3(m.x - OFF, m.y, m.z - OFF); }
        static int Rot(string s) { return s == "E" ? 1 : s == "S" ? 2 : s == "W" ? 3 : 0; }

        public static Saar3 Build(Transform parent)
        {
            var s = new Saar3(); if (!s.Load()) return null; s.Make(parent); return s;
        }
        bool Load()
        {
            var ta = Resources.Load<TextAsset>("Saar3/kaart"); if (ta == null) { Debug.LogError("[K] saar3: Resources/Saar3/kaart.json puudub"); return false; }
            var j = Json.Parse(ta.text); N = Json.I(j, "n", 60); Cell = Json.F(j, "ruut_m", 2); Floor = Json.F(j, "korrus_m", 3); SeaY = Json.F(j, "meri_y", -.6f);
            Lvl = new int[N, N]; Pind = new string[N, N]; Top = new float[N, N];
            var L = Json.L(j, "lvl"); var Pn = Json.L(j, "pind");
            for (int jj = 0; jj < N; jj++) { var r = L[jj] as List<object>; var rp = Pn[jj] as List<object>; for (int i = 0; i < N; i++) { Lvl[i, jj] = (int)(double)r[i]; Pind[i, jj] = rp[i] as string; } }
            foreach (var o in Json.L(j, "osad"))
            {
                var r = Json.Fa(o, "rect"); var p = new P { osa = Json.S(o, "osa"), nimi = Json.S(o, "nimi"), x0 = r[0], z0 = r[1], x1 = r[2], z1 = r[3], y = Json.F(o, "y"), lvl = Json.I(o, "lvl", 0), suund = Json.S(o, "suund") ?? "N" };
                p.rot = Rot(p.suund); if (p.osa == "jogi" || p.osa == "kosk") p.rot = (p.rot + 2) % 4; // meie jõeosa ülesvool = kohalik +z; kaardi suund = voolu suund
                var vv = Json.Fa(o, "varv"); if (vv != null && vv.Length >= 2) { p.varvS = (int)vv[0]; p.varvK = (int)vv[1]; }
                Osad.Add(p);
            }
            servad.Clear();
            foreach (var e in Json.L(j, "servad")) { var d = e as Dictionary<string, object>; object rv; servad[Key(Json.I(e, "i"), Json.I(e, "j"), Json.S(e, "suund"))] = new Edge { kalju = Json.S(e, "tyyp") != "tugimuur", rinn = d != null && d.TryGetValue("rinnatis", out rv) && rv is bool && (bool)rv }; }
            return true;
        }
        struct Edge { public bool kalju, rinn; }
        readonly Dictionary<long, Edge> servad = new Dictionary<long, Edge>();
        static long Key(int i, int j, string d) { return ((long)i * 1000 + j) * 8 + (d == "N" ? 0 : d == "E" ? 1 : d == "S" ? 2 : 3); }

        /// paigutus: osa kohalik ruut [0, Size.x] × [0, Size.z] pööratakse (rot × 90°) ja nihutatakse rect nurka (kaardi koordinaadid → maailm)
        public static Matrix4x4 Place(KOsa o, P p)
        {
            var q = Quaternion.Euler(0, p.rot * 90, 0); float mx = float.MaxValue, mz = float.MaxValue;
            foreach (var c in new[] { Vector3.zero, new Vector3(o.Size.x, 0, 0), new Vector3(0, 0, o.Size.z), new Vector3(o.Size.x, 0, o.Size.z) }) { var r = q * c; mx = Mathf.Min(mx, r.x); mz = Mathf.Min(mz, r.z); }
            return Matrix4x4.TRS(W(new Vector3(p.x0 - mx, p.y, p.z0 - mz)), q, Vector3.one);
        }
        static readonly HashSet<string> SLAB = new HashSet<string> { "tanav_2", "tanav_4", "tanav_8", "tanav_nurk", "tanav_t", "plats_8", "plats_12", "lilled_muru", "maja_v1", "maja_v2", "maja_k3", "torn_3", "trepp_15", "trepp_15_sein", "trepp_30", "kaldtee" };

        void Make(Transform parent)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); const int CH = 4; float chS = N * Cell / CH;
            var kb = new KB[CH, CH]; for (int a = 0; a < CH; a++) for (int b = 0; b < CH; b++) kb[a, b] = new KB();
            System.Func<float, float, KB> KBat = (mx, mz) => kb[Mathf.Clamp((int)(mx / chS), 0, CH - 1), Mathf.Clamp((int)(mz / chS), 0, CH - 1)];
            // 1) ruutude kõrgus: osa all pind 0,3 m madalamal (osa plaat katab), jõe all põhi −1,6, kai all meri
            var kind = new string[N, N];
            foreach (var p in Osad)
            {
                int i0 = (int)(p.x0 / Cell), i1 = (int)(p.x1 / Cell), j0 = (int)(p.z0 / Cell), j1 = (int)(p.z1 / Cell); bool riv = p.osa == "jogi" || p.osa == "kosk";
                for (int i = i0; i < i1; i++) for (int j = j0; j < j1; j++)
                    {
                        if (i < 0 || j < 0 || i >= N || j >= N) continue;
                        bool bank = riv && (p.rot % 2 == 0 ? (i == i0 || i == i1 - 1) : (j == j0 || j == j1 - 1)); // jõe kaldaruut (osa kallas 2 m, plaat 0,3)
                        if (riv) kind[i, j] = bank ? (kind[i, j] == "jogi" ? "jogi" : "kallas") : "jogi"; else if (p.osa == "kai") kind[i, j] = "kai"; else if (SLAB.Contains(p.osa) && kind[i, j] == null) kind[i, j] = "plaat";
                    }
            }
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                {
                    int l = Lvl[i, j]; float y = l * Floor; var k = kind[i, j];
                    Top[i, j] = l < 0 || k == "kai" ? SEAFLOOR : k == "jogi" ? y - 1.6f : k == "plaat" || k == "kallas" ? y - .3f : y;
                }
            // 1b) looduslikud servad siledaks (disainilõim 24.11: mitte 2 m trepikujuline sakk): nurgad mööda taseme piiri Laplace'iga (4 ×, ≤ 0,9 m);
            // paigas: osade (tänav, maja, trepp, jõgi, kai) nurgad, tugimüürid, ristumised – kõik ruudud jagavad sama nihutatud nurka → seinad ja pealispind klapivad
            CP = new Vector2[N + 1, N + 1]; for (int i = 0; i <= N; i++) for (int j = 0; j <= N; j++) CP[i, j] = new Vector2(i * Cell, j * Cell);
            {
                System.Func<int, int, int> LK = (i, j) => i < 0 || j < 0 || i >= N || j >= N || Top[i, j] <= SEAFLOOR + .01f ? -1 : Lvl[i, j];
                System.Func<int, int, bool> Pt = (i, j) => i >= 0 && j >= 0 && i < N && j < N && kind[i, j] != null;
                var nb = new List<Vector2Int>[N + 1, N + 1]; var fix = new bool[N + 1, N + 1];
                System.Action<int, int, int, int, int, int, int, int> Ed = (ai, aj, ci, cj, pi, pj, qi, qj) =>
                {   // serv nurkade a–c vahel, ruudud p ja q mõlemal pool
                    int lp = LK(pi, pj), lq = LK(qi, qj); if (lp == lq) return;
                    if (nb[ai, aj] == null) nb[ai, aj] = new List<Vector2Int>(); if (nb[ci, cj] == null) nb[ci, cj] = new List<Vector2Int>();
                    nb[ai, aj].Add(new Vector2Int(ci, cj)); nb[ci, cj].Add(new Vector2Int(ai, aj));
                    bool upP = lp > lq; int ui = upP ? pi : qi, uj = upP ? pj : qj; int di = upP ? qi - pi : pi - qi, dj = upP ? qj - pj : pj - qj; string ds = dj > 0 ? "N" : dj < 0 ? "S" : di > 0 ? "E" : "W";
                    Edge e; bool wall = servad.TryGetValue(Key(ui, uj, ds), out e) && !e.kalju;
                    if (wall || Pt(pi, pj) || Pt(qi, qj)) { fix[ai, aj] = true; fix[ci, cj] = true; }
                };
                for (int i = 0; i < N; i++) for (int j = 0; j <= N; j++) Ed(i, j, i + 1, j, i, j - 1, i, j);   // vaakumsuunaline serv (z = j)
                for (int i = 0; i <= N; i++) for (int j = 0; j < N; j++) Ed(i, j, i, j + 1, i - 1, j, i, j);   // püstsuunaline serv (x = i)
                for (int i = 0; i <= N; i++) for (int j = 0; j <= N; j++) if (nb[i, j] != null && nb[i, j].Count != 2) fix[i, j] = true;
                for (int it = 0; it < 4; it++)
                {
                    var nw = (Vector2[,])CP.Clone();
                    for (int i = 0; i <= N; i++) for (int j = 0; j <= N; j++)
                        {
                            if (nb[i, j] == null || fix[i, j]) continue; var a = nb[i, j][0]; var c = nb[i, j][1]; var q = CP[a.x, a.y] * .25f + CP[i, j] * .5f + CP[c.x, c.y] * .25f;
                            var o0 = new Vector2(i * Cell, j * Cell); var dv = q - o0; if (dv.magnitude > .9f) q = o0 + dv.normalized * .9f; nw[i, j] = q;
                        }
                    CP = nw;
                }
            }
            // 2) maapinna tulbad
            int nCliff = 0, nWall = 0, nRinn = 0;
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                {
                    float h = Top[i, j]; if (h <= SEAFLOOR + .01f) continue; float x0 = i * Cell, z0 = j * Cell, x1 = x0 + Cell, z1 = z0 + Cell; var b = KBat(x0 + 1, z0 + 1); b.M = Matrix4x4.Translate(new Vector3(-OFF, 0, -OFF)); b.Solid = true;
                    bool sand = Pind[i, j] == "liiv"; bool open = kind[i, j] == null;
                    Vector2 c00 = CP[i, j], c10 = CP[i + 1, j], c11 = CP[i + 1, j + 1], c01 = CP[i, j + 1]; System.Func<Vector2, float, Vector3> V3 = (q, y) => new Vector3(q.x, y, q.y);
                    if (open) { b.Quad(V3(c00, h), V3(c01, h), V3(c11, h), V3(c10, h), sand ? KC.Liiv : ((i * 7 + j * 3) % 11 == 0 ? KC.MuruLill : KC.Muru)); b.Walk(V3(c00, h), V3(c10, h), V3(c11, h), V3(c01, h)); }
                    for (int d = 0; d < 4; d++)
                    {
                        int ni = i + (d == 1 ? 1 : d == 3 ? -1 : 0), nj = j + (d == 0 ? 1 : d == 2 ? -1 : 0); float hn = ni < 0 || nj < 0 || ni >= N || nj >= N ? SEAFLOOR : Top[ni, nj];
                        if (hn >= h - .01f) continue;
                        string ds = d == 0 ? "N" : d == 1 ? "E" : d == 2 ? "S" : "W"; Edge e; bool has = servad.TryGetValue(Key(i, j, ds), out e);
                        bool stairN = ni >= 0 && nj >= 0 && ni < N && nj < N && (Pind[ni, nj] == "trepp" || Pind[ni, nj] == "kald");
                        KC tex = sand ? KC.Liiv : has ? (e.kalju ? KC.Kalju : KC.Muur) : (Lvl[i, j] >= 1 && h - hn > 1.2f ? KC.Kalju : KC.AsteKylg);
                        Vector3 a, c; switch (d) { case 0: a = V3(c11, 0); c = V3(c01, 0); break; case 1: a = V3(c10, 0); c = V3(c11, 0); break; case 2: a = V3(c00, 0); c = V3(c10, 0); break; default: a = V3(c01, 0); c = V3(c00, 0); break; }
                        bool outside = ni < 0 || nj < 0 || ni >= N || nj >= N || Lvl[ni, nj] < 0; if (Sky && outside) tex = KC.Kalju3; // taevasaar: välisserv sama kivi kui kaljupõhi
                        b.Quad(new Vector3(a.x, hn, a.z), new Vector3(a.x, h, a.z), new Vector3(c.x, h, c.z), new Vector3(c.x, hn, c.z), tex); // väljapoole (nagu Box-i külg): enne oli tagurpidi → nähtamatu, läbi paistis kauge serv ja meri
                        var nrm = Vector3.Cross(Vector3.up, c - a).normalized; // väljapoole (ka nihutatud nurkadega)
                        if ((tex == KC.Kalju || tex == KC.Kalju3) && h - hn > 1f)
                        {   // kaljukühmud (pole jooni, üks materjal)
                            nCliff++; // kühmud ära (robot 24.11: paistsid postidena vee sees)
                            if (open && !sand)
                            {   // rohune üleulatuv serv (0,3 m üle, 0,35 paks) + tükati luuderohi alla (disainilõim 24.11: mitte mullasein)
                                var ao = a + nrm * .3f; var co = c + nrm * .3f;
                                Klotsid.QuadF(b, V3(new Vector2(a.x, a.z), h + .03f), V3(new Vector2(ao.x, ao.z), h + .03f), V3(new Vector2(co.x, co.z), h + .03f), V3(new Vector2(c.x, c.z), h + .03f), Vector3.up, KC.Muru, -1);
                                Klotsid.QuadF(b, V3(new Vector2(ao.x, ao.z), h - .33f), V3(new Vector2(ao.x, ao.z), h + .03f), V3(new Vector2(co.x, co.z), h + .03f), V3(new Vector2(co.x, co.z), h - .33f), nrm, KC.Muru, -1);
                                Klotsid.QuadF(b, V3(new Vector2(a.x, a.z), h - .31f), V3(new Vector2(ao.x, ao.z), h - .33f), V3(new Vector2(co.x, co.z), h - .33f), V3(new Vector2(c.x, c.z), h - .31f), Vector3.down, KC.LehtTume, -1);
                                float hv = U.Hash(i * 3 + d, j * 5 + 1, 61); if (hv < .3f && h - hn > 2) { float L = 1.2f + hv * 6; var e0 = a + nrm * .32f; var e1 = Vector3.Lerp(a, c, .5f + hv) + nrm * .32f; Klotsid.QuadF(b, new Vector3(e0.x, h - .33f - L, e0.z), new Vector3(e0.x, h - .33f, e0.z), new Vector3(e1.x, h - .33f, e1.z), new Vector3(e1.x, h - .33f - L * .6f, e1.z), nrm, KC.Leht, -1); }
                            }
                        }
                        else if (tex == KC.Muur && h - hn > .6f)
                        {   // tugimüüri kattekivi; linnas rinnatis 0,85 (mitte trepi/kaldtee poole)
                            nWall++; var inN = -nrm; var lo = Vector3.Min(a, c + inN * .3f); var hi = Vector3.Max(a, c + inN * .3f); float yb = Top[i, j] < Lvl[i, j] * Floor - .01f ? Lvl[i, j] * Floor : h;
                            if (has && e.rinn && !stairN) { nRinn++; b.Box(new Vector3(lo.x, yb, lo.z), new Vector3(hi.x, yb + Klotsid.RINN - .1f, hi.z), KC.Kate, KC.Muur); b.Box(new Vector3(lo.x - .03f, yb + Klotsid.RINN - .1f, lo.z - .03f), new Vector3(hi.x + .03f, yb + Klotsid.RINN, hi.z + .03f), KC.Kate, KC.Kate); }
                            else if (!stairN) b.Box(new Vector3(lo.x, yb - .08f, lo.z), new Vector3(hi.x, yb + .06f, hi.z), KC.Kate, KC.Kate, false); // kattekivi
                        }
                    }
                }
            // 3) osad
            int nP = 0, miss = 0; Klotsid.WaterQ.Clear(); var sild = Osad.FindAll(q => q.osa.StartsWith("sild"));
            foreach (var p in Osad)
            {
                var o = Klotsid.Get(p.osa); if (o == null) { miss++; Debug.LogWarning("[K] saar3: osa puudub " + p.osa); continue; }
                var m = Place(o, p); var b = KBat((p.x0 + p.x1) / 2, (p.z0 + p.z1) / 2); b.Solid = true;
                Klotsid.VarvS = p.varvS; Klotsid.VarvK = p.varvK; Klotsid.AukZ0 = Klotsid.AukZ1 = -1;
                if (p.osa == "jogi") foreach (var s in sild) if (s.x0 < p.x1 && s.x1 > p.x0 && s.z0 < p.z1 && s.z1 > p.z0)
                        {   // silla all kallas katki (muidu kaks pinda üksteise peal); kohalik z = maailma z sel pöördel
                            var inv = m.inverse; var a = inv.MultiplyPoint3x4(W(new Vector3(s.x0, p.y, s.z0))); var c = inv.MultiplyPoint3x4(W(new Vector3(s.x1, p.y, s.z1)));
                            Klotsid.AukZ0 = Mathf.Min(a.z, c.z); Klotsid.AukZ1 = Mathf.Max(a.z, c.z);
                        }
                Klotsid.Into(b, o, m); nP++;
            }
            Klotsid.VarvS = Klotsid.VarvK = -1; Klotsid.AukZ0 = Klotsid.AukZ1 = -1;
            // 4) võrgud tükkide kaupa
            var root = new GameObject("saar3"); root.transform.SetParent(parent, false);
            for (int a = 0; a < CH; a++) for (int b = 0; b < CH; b++) { if (kb[a, b].Tris == 0) continue; kb[a, b].Go("saar3_" + a + "_" + b, root.transform); Tris += kb[a, b].Tris; Chunks++; }
            // vesi: jõed, kosk, kai ääres (üks materjal); meri = Env
            if (Klotsid.WaterQ.Count > 0)
            {
                var v = new List<Vector3>(); var t = new List<int>(); var nn = new List<Vector3>(); var uv = new List<Vector2>();
                for (int i = 0; i + 1 < Klotsid.WaterQ.Count; i += 2) { var a = Klotsid.WaterQ[i]; var c = Klotsid.WaterQ[i + 1]; if (Mathf.Abs(a.y - SeaY) < .25f) continue; int k = v.Count; v.Add(new Vector3(a.x, a.y, a.z)); v.Add(new Vector3(a.x, a.y, c.z)); v.Add(new Vector3(c.x, a.y, c.z)); v.Add(new Vector3(c.x, a.y, a.z)); for (int q = 0; q < 4; q++) { nn.Add(Vector3.up); uv.Add(new Vector2(v[k + q].x / 8, v[k + q].z / 8)); } t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3); t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k); t.Add(k + 3); t.Add(k + 2); }
                if (v.Count > 0) { var mm = new Mesh { name = "saar3_vesi", indexFormat = IndexFormat.UInt32 }; mm.SetVertices(v); mm.SetNormals(nn); mm.SetUVs(0, uv); mm.SetTriangles(t, 0); mm.RecalculateBounds(); var wg = new GameObject("saar3_vesi"); wg.transform.SetParent(root.transform, false); wg.AddComponent<MeshFilter>().sharedMesh = mm; var mr = wg.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mats.Water(new Color(.24f, .72f, .78f, .82f)); mr.shadowCastingMode = ShadowCastingMode.Off; }
                Klotsid.WaterQ.Clear();
            }
            if (Sky)
            {   // saare alune kaljupõhi: kõik maaruudud, sügavus kasvab serva kaugusega (kuni 30 m), kihid 1,5 m
                var on = new bool[N, N]; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) on[i, j] = Lvl[i, j] >= 0 && kind[i, j] != "kai";
                var pb = new KB(); pb.Solid = false; foreach (var lp in Klotsid.OutlineIdx(on)) { if (lp.Count < 8) continue; var L = new List<Vector3>(); foreach (var q in lp) L.Add(new Vector3(CP[q.x, q.y].x - OFF, SEAFLOOR, CP[q.x, q.y].y - OFF)); Klotsid.KaljuRing(pb, L, SEAFLOOR, 30, 5, -1, false, 0); }
                pb.Go("saar3_pohi", root.transform); Tris += pb.Tris; Chunks++; // algab täpselt maapinna servast (silutud nurgad)
            }
            else
            {   // merepõhi (üks ruut liiva, vee all)
                var fm = new KB(); fm.Solid = false; fm.Quad(new Vector3(-260, SEAFLOOR, -260), new Vector3(-260, SEAFLOOR, 260), new Vector3(260, SEAFLOOR, 260), new Vector3(260, SEAFLOOR, -260), KC.Liiv, -1); fm.Go("merepohi", root.transform);
            }
            // alguskoht: kai (Sadamakai) kalda pool, nägu saare poole
            var kai = Osad.Find(q => q.osa == "kai"); Spawn = kai != null ? W(new Vector3((kai.x0 + kai.x1) / 2, kai.y, Mathf.Max(kai.z0, kai.z1) - 1.5f)) : W(new Vector3(60, 3, 60)); SpawnYaw = 0;
            BuildMs = sw.ElapsedMilliseconds;
            Debug.Log("[K] saar3: " + N + "×" + N + " ruutu, osi " + nP + (miss > 0 ? " (PUUDU " + miss + ")" : "") + ", kaljuservi " + nCliff + ", tugimüüre " + nWall + " (rinnatisi " + nRinn + "), " + Tris + " kolmnurka, " + Chunks + " tükki (" + BuildMs + " ms)");
        }

        // ---------- kõnd ----------
        /// pilvemere jaoks: kas (x, z) on saare all (varuga m)
        public bool Under(float x, float z, float m) { return Mathf.Abs(x) < OFF + m && Mathf.Abs(z) < OFF + m; }
        public float Ground(Vector3 p) { var g = Klotsid.Ground(p, 1.2f); return float.IsNaN(g) ? (p.y > SEAFLOOR ? p.y - 50 : SEAFLOOR) : g; }
        static readonly Collider[] buf = new Collider[4];
        /// kapsli alumise kera kese maast: 0,6 → kapsel algab 0,32 m kõrgusel, astme tõus (0,17) ei peata Klotsut enne astet (robot 24.11: 0,4 peatas iga trepi esimese astme ees)
        const float CAP0 = .6f;
        public bool Walk(Vector3 p)
        {
            var g = Klotsid.Ground(p, 1.2f); if (float.IsNaN(g) || g > p.y + .7f || g < p.y - 1f) return false;
            return Physics.OverlapCapsuleNonAlloc(new Vector3(p.x, g + CAP0, p.z), new Vector3(p.x, g + 1.5f, p.z), .28f, buf, 1, QueryTriggerInteraction.Ignore) == 0;
        }
        /// kõnnivõrk 1 m (robot, mõõtmise ring): kõnnipind + vaba ruum (kapsel), naabrid |Δy| ≤ 0,65 (diagonaal 0,85)
        float[,] gy; bool[,] gok; int GR; const float GS = 1f;
        static readonly Vector2Int[] DIRS = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1) };
        void Grid()
        {
            if (gok != null) return; Physics.SyncTransforms(); GR = (int)(N * Cell / GS); gy = new float[GR, GR]; gok = new bool[GR, GR];
            for (int i = 0; i < GR; i++) for (int j = 0; j < GR; j++)
                {
                    var q = new Vector3(i * GS + .5f - OFF, 40, j * GS + .5f - OFF); RaycastHit h;
                    if (!Physics.Raycast(q, Vector3.down, out h, 80, 1 << KB.KOND, QueryTriggerInteraction.Ignore)) continue;
                    gy[i, j] = h.point.y; var p = h.point; gok[i, j] = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * CAP0, p + Vector3.up * 1.5f, .28f, buf, 1, QueryTriggerInteraction.Ignore) == 0;
                }
        }
        Vector2Int GC(Vector3 v) { return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((v.x + OFF) / GS), 0, GR - 1), Mathf.Clamp(Mathf.FloorToInt((v.z + OFF) / GS), 0, GR - 1)); }
        Vector2Int Snap(Vector2Int c)
        {   // lähim vaba ruut (alguspunkt võib olla kapsli serval)
            if (gok[c.x, c.y]) return c;
            for (int r = 1; r < 3; r++) for (int dx = -r; dx <= r; dx++) for (int dz = -r; dz <= r; dz++) { int x = c.x + dx, z = c.y + dz; if (x >= 0 && z >= 0 && x < GR && z < GR && gok[x, z]) return new Vector2Int(x, z); }
            return c;
        }
        /// BFS: prev[] kõigist alguspunktist kättesaadavatest ruutudest
        int[] Flood(Vector2Int s0)
        {
            var prev = new int[GR * GR]; for (int i = 0; i < prev.Length; i++) prev[i] = -2; var dq = new Queue<Vector2Int>(); dq.Enqueue(s0); prev[s0.x * GR + s0.y] = -1;
            while (dq.Count > 0)
            {
                var c = dq.Dequeue();
                foreach (var d in DIRS)
                {
                    var n = c + d; if (n.x < 0 || n.y < 0 || n.x >= GR || n.y >= GR || !gok[n.x, n.y] || prev[n.x * GR + n.y] != -2) continue;
                    if (Mathf.Abs(gy[n.x, n.y] - gy[c.x, c.y]) > (d.x != 0 && d.y != 0 ? .85f : .65f)) continue;
                    if (d.x != 0 && d.y != 0 && (!gok[c.x + d.x, c.y] || !gok[c.x, c.y + d.y])) continue;
                    prev[n.x * GR + n.y] = c.x * GR + c.y; dq.Enqueue(n);
                }
            }
            return prev;
        }
        int[] fPrev; Vector2Int fFrom = new Vector2Int(-1, -1);
        /// tee punkti; null, kui lähim kättesaadav ruut on sihist kaugemal kui maxR
        public List<Vector3> PathTo(Vector3 from, Vector3 to, float maxR = .9f) { float miss; return PathTo(from, to, maxR, out miss); }
        public List<Vector3> PathTo(Vector3 from, Vector3 to, float maxR, out float miss)
        {
            Grid(); var s0 = Snap(GC(from)); if (s0 != fFrom || fPrev == null) { fPrev = Flood(s0); fFrom = s0; }
            var g0 = GC(to); int best = -1; float bd = 1e9f;
            for (int dx = -6; dx <= 6; dx++) for (int dz = -6; dz <= 6; dz++)
                {
                    int x = g0.x + dx, z = g0.y + dz; if (x < 0 || z < 0 || x >= GR || z >= GR || fPrev[x * GR + z] == -2) continue;
                    float d = new Vector2(x * GS + .5f - OFF - to.x, z * GS + .5f - OFF - to.z).sqrMagnitude + Mathf.Pow(Mathf.Max(0, Mathf.Abs(gy[x, z] - to.y) - .4f) * 3, 2); if (d < bd) { bd = d; best = x * GR + z; }
                }
            miss = best < 0 ? 99 : Mathf.Sqrt(bd); if (best < 0 || miss > maxR) return null;
            var path = new List<Vector3>(); int k = best; while (k >= 0) { int a = k / GR, b = k % GR; path.Add(new Vector3(a * GS + .5f - OFF, gy[a, b], b * GS + .5f - OFF)); k = fPrev[k]; }
            path.Reverse(); var outP = new List<Vector3>(); for (int i = 0; i < path.Count; i++) if (i == 0 || i == path.Count - 1 || i % 2 == 0) outP.Add(path[i]);
            return outP;
        }
        /// kaist kättesaadavad 2 m maaruudud (kaardi kontroll: kaist_kattesaadav_ruute) + kõnnitavad 2 m ruudud kokku
        public void Reach(Vector3 from, out int reached, out int walkable)
        {
            Grid(); var pr = Flood(Snap(GC(from))); reached = walkable = 0; int k = (int)(Cell / GS);
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                {
                    bool w = false, r = false; for (int a = 0; a < k; a++) for (int b = 0; b < k; b++) { int x = i * k + a, z = j * k + b; if (x >= GR || z >= GR) continue; w |= gok[x, z]; r |= pr[x * GR + z] != -2; }
                    if (w) walkable++; if (r) reached++;
                }
        }
        /// robotile: trepi/kaldtee otsad (made 1,2 m osast väljas) ja uste ees (1 m)
        public List<KeyValuePair<string, Vector3>> Targets()
        {
            var r = new List<KeyValuePair<string, Vector3>>();
            foreach (var p in Osad)
            {
                var o = Klotsid.Get(p.osa); if (o == null) continue; string nm = p.nimi ?? p.osa;
                if (p.osa.StartsWith("trepp") || p.osa == "kaldtee")
                {
                    var m = Place(o, p); r.Add(new KeyValuePair<string, Vector3>(nm + " all", m.MultiplyPoint3x4(new Vector3(o.Size.x / 2, 0, -1.2f))));
                    r.Add(new KeyValuePair<string, Vector3>(nm + " üleval", m.MultiplyPoint3x4(new Vector3(o.Size.x / 2, o.Size.y, o.Size.z + 1.2f))));
                }
                else if (p.osa.StartsWith("maja") || p.osa.StartsWith("torn")) { var m = Place(o, p); r.Add(new KeyValuePair<string, Vector3>(nm + " uks", m.MultiplyPoint3x4(new Vector3(o.Size.x / 2, 0, -1.0f)))); }
            }
            return r;
        }
    }
}
