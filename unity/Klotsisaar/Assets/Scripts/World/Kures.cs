// Kuressaare saar OpenStreetMap'ist (Ott 29.11: „Kuressaare kesklinna koopia mängu … praeguse saare asemel“) – PROOV eraldi stseenina (-kluba kures), Lohesaar jääb puutumata.
// Andmed: Resources/Kures/linn.json (tools/kuressaare/osm2kures.py; © OpenStreetMap contributors, ODbL). x = ida, z = põhi, 0 = raekoja keskpunkt.
// 30.11 (Ott: „saare serv loogiline, mitte kandiline sirge lõikeserv“): saar = maakasutuse raster (2 m sõlmed, klass + lapi variant). Lõunas päris rannajoon
//   (linnuse laht, poolsaar), mujal käänuline väljamõeldud kallas + laiud; servas linn hõreneb → aiad, põllud, niidud kadakatega, mets, roostik, rannakivid, paadisillad.
// Jõudlus (telefon): tükid CH m. Lähedal (NEAR_M) detailne võrk, mis ehitatakse tükkhaaval kaadrite vahel (≤ BUDGET_MS kaadris); kaugemal plokid FB m lihtsana
//   (majad prismad, puud koonused, maapind 8 m sammuga, varjud väljas). Kaugemal kui DROP_M detailne võrk visatakse ära (mälu).
// Kõik ühe tüki asjad ühes võrgus (KAtlas.MatVC: atlase lahter × tipuvärv, maapind Gemini kihtidega, lahtris kahe kihi sujuv üleminek) → 1 joonistuskutse tüki kohta.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public partial class Kures : MonoBehaviour
    {
        public const float Y = 1.4f, CH = 64, FB = 128, GS = 2f, NEAR_M = 205, DROP_M = 560, FAR_M = 760, BUDGET_MS = 5;
        public static Kures I;
        public Vector3 Spawn; public float SpawnYaw = 20;
        public int Tris, FarTris, Houses, Chunks, Trees, Visible, VisibleFar; public float BuildMs;
        public string Allikas = "© OpenStreetMap contributors";
        public bool ShowAll;
        public Vector2 Center; public float Extent; // maismaa keskpunkt ja poolläbimõõt (meri, ülaltvaade)
        public readonly List<KeyValuePair<string, Vector2>> Vaated = new List<KeyValuePair<string, Vector2>>();
        public readonly List<Vector2> Tuur = new List<Vector2>(); // roboti läbimängu tee (tänavaid pidi, osm2kures.py)
        public float Lag = 999; public int Queue; // lähim plokk, mis peaks olema detailne, aga pole veel valmis (m); ehitusjärjekord
        float X0, Z0, X1, Z1; int GW, GH, NCX, NCZ, NBX, NBZ;
        byte[] cls; float[] hf; sbyte[] lay; Color32[] gcol; bool[] sea, saar; static readonly Vector2 LINNUS_C = new Vector2(-363, -654);
        // maakasutuse klassid (osm2kures.py)
        public const int MERI = 0, VESI = 1, LINN = 2, PARK = 3, PLATS_K = 4, VALJAK = 5, METS = 6, POLD = 7, NIIT = 8, AED = 9, LIIV = 10, ROOG = 11, KADAKAS = 12, MURU = 13, KALMISTU = 14, SILLUTIS = 15;

        public class Hoone { public Vector2[] p; public float h, eave, top; public string katus, t, nimi; public float ocx, ocz, oang, oL, oW; public Rect bb; public int s, uks; public float tanav; public bool vana; public long id; public List<Vector2[]> augud = new List<Vector2[]>(); public short[] g; public float gh; public bool hasFc; public Color32 fc; public float[][] ft; }
        public class Tee { public Vector2[] p; public float w, hl = 1; public string liik, nimi, pind; public float[] kt; } // kt: lõigu kõnniteed (1 vasak, 2 parem), hl: asfaldi heledus ortofotolt
        public class Ala { public Vector2[] p; public List<Vector2[]> augud = new List<Vector2[]>(); public string liik, nimi; }
        public class Sild { public Vector2 p, d; public float L; }
        public class Det { public byte k; public Vector2 p, n; public float a, L; public string nimi, liik; public Vector2[] line; } // 0 latern, 1 pink, 2 prügikast, 3 bussipeatus, 4 poesilt, 5 aed/müür/hekk, 6 sebra
        public readonly List<Det> Detailid = new List<Det>(); readonly List<Vector2> detPuud = new List<Vector2>(); readonly List<Vector4> puud2 = new List<Vector4>(); readonly List<byte> puud2k = new List<byte>();
        public struct Puu { public float x, z, r, h, cr; public byte k; } // h, cr > 0: päris kõrgus ja võra raadius (nDSM); k 7 = põõsas // k: 0 lehtpuu, 1 kuusk, 2 mänd, 3 kadakas, 4 viljapuu, 5 roog, 6 rahn
        public readonly List<Hoone> Hooned = new List<Hoone>(); public readonly List<Tee> Teed = new List<Tee>(); public readonly List<Ala> Alad = new List<Ala>(); public readonly List<Sild> Sillad = new List<Sild>();

        // ---------- laadimine ----------
        public static Kures Build(Transform parent)
        {
            var ta = Resources.Load<TextAsset>("Kures/linn"); if (ta == null) { Debug.LogError("[K] kures: Resources/Kures/linn.json puudub"); return null; }
            KAtlas.KuresRezhiim(); float t0 = Time.realtimeSinceStartup; var go = new GameObject("Kuressaare"); go.transform.SetParent(parent, false); var k = go.AddComponent<Kures>(); I = k;
            k.Load(ta.text); k.Make(); k.BuildMs = (Time.realtimeSinceStartup - t0) * 1000;
            Debug.Log("[K] kures: hooneid " + k.Houses + ", puid " + k.Trees + ", lähitükke " + k.Chunks + ", kolmnurki lähedal " + k.Tris + " + kaugel " + k.FarTris + ", " + k.BuildMs.ToString("F0") + " ms");
            return k;
        }
        static Vector2[] Pts(object o) { var l = o as List<object>; var r = new Vector2[l.Count]; for (int i = 0; i < l.Count; i++) { var q = l[i] as List<object>; r[i] = new Vector2((float)(double)q[0], (float)(double)q[1]); } return r; }
        void Load(string txt)
        {
            var j = Json.Parse(txt) as Dictionary<string, object>; object o;
            if (j.TryGetValue("allikas", out o)) Allikas = o as string; if (!Env.On("fotofass") && Allikas != null) Allikas = Allikas.Replace(" · fassaadifotod Wikimedia Commons (CC BY-SA)", "");
            var mj = Json.O(j, "maa"); X0 = Json.F(mj, "x0"); Z0 = Json.F(mj, "z0"); GW = Json.I(mj, "w") - 1; GH = Json.I(mj, "h") - 1;
            X1 = X0 + GW * GS; Z1 = Z0 + GH * GS; NCX = Mathf.RoundToInt((X1 - X0) / CH); NCZ = Mathf.RoundToInt((Z1 - Z0) / CH); NBX = (NCX + 1) / 2; NBZ = (NCZ + 1) / 2;
            var raw = System.Convert.FromBase64String(Json.S(mj, "rle")); cls = new byte[(GW + 1) * (GH + 1)]; int w = 0;
            for (int i = 0; i + 2 < raw.Length; i += 3) { byte v = raw[i]; int c = raw[i + 1] | raw[i + 2] << 8; for (int q = 0; q < c && w < cls.Length; q++) cls[w++] = v; }
            foreach (var e in Json.L(j, "hooned"))
            {
                var d = e as Dictionary<string, object>; var h = new Hoone { p = Pts(d["p"]), h = Json.F(e, "h", 6), katus = Json.S(e, "katus") ?? "kelp", t = Json.S(e, "t") ?? "yes", nimi = Json.S(e, "nimi"), uks = Json.I(e, "uks", 0), tanav = Json.F(e, "tanav_m", 99) };
                var ob = Json.Fa(e, "obb"); h.ocx = ob[0]; h.ocz = ob[1]; h.oang = ob[2]; h.oL = ob[3]; h.oW = ob[4];
                float mx = 1e9f, mz = 1e9f, Mx = -1e9f, Mz = -1e9f; foreach (var q in h.p) { mx = Mathf.Min(mx, q.x); mz = Mathf.Min(mz, q.y); Mx = Mathf.Max(Mx, q.x); Mz = Mathf.Max(Mz, q.y); }
                h.bb = Rect.MinMaxRect(mx, mz, Mx, Mz); h.id = (long)(double)d["id"]; h.s = (int)(h.id % 100003);
                if (d.TryGetValue("augud", out o) && o is List<object>) foreach (var hh in (List<object>)o) h.augud.Add(Pts(hh)); h.vana = new Vector2(h.ocx, h.ocz).magnitude < 260;
                h.eave = Y + h.h * .75f; h.top = Y + h.h + 1.5f; // ligikaudne, kuni maja on ehitatud (kaamera kokkupõrge)
                var gs = Json.S(e, "g"); if (gs != null) { var gb = System.Convert.FromBase64String(gs); h.g = new short[gb.Length / 2]; System.Buffer.BlockCopy(gb, 0, h.g, 0, h.g.Length * 2); h.gh = Json.F(e, "gh", h.h); h.top = Y + h.gh + .5f; }
                var ftl = Json.L(e, "ft"); if (ftl != null) { h.ft = new float[ftl.Count][]; for (int q = 0; q < ftl.Count; q++) { var l2 = ftl[q] as List<object>; h.ft[q] = new float[l2.Count]; for (int r2 = 0; r2 < l2.Count; r2++) h.ft[q][r2] = (float)(double)l2[r2]; } }
                var fca = Json.Fa(e, "fc"); if (fca != null && fca.Length == 3) { h.hasFc = true; h.fc = new Color32((byte)fca[0], (byte)fca[1], (byte)fca[2], 255); if (h.ft != null && !Env.On("fotofass")) { float m = (fca[0] + fca[1] + fca[2]) / 3f; System.Func<float, byte> S = v => (byte)Mathf.Clamp(m + (v - m) * 1.8f - 8, 0, 255); h.fc = new Color32(S(fca[0]), S(fca[1]), S(fca[2]), 255); } } // O-313: fotolt keskmine toon on kahvatu (aknad, varjud) → modelleeritud seinal küllastatum
                Hooned.Add(h);
            }
            foreach (var e in Json.L(j, "teed")) { var d = e as Dictionary<string, object>; Teed.Add(new Tee { p = Pts(d["p"]), w = Json.F(e, "w", 4), liik = Json.S(e, "liik"), nimi = Json.S(e, "nimi"), pind = Json.S(e, "pind"), hl = Json.F(e, "hl", 1), kt = d.ContainsKey("kt") ? Json.Fa(e, "kt") : null }); }
            foreach (var e in Json.L(j, "alad") ?? new List<object>())
            {
                var d = e as Dictionary<string, object>; var a = new Ala { p = Pts(d["p"]), liik = Json.S(e, "liik"), nimi = Json.S(e, "nimi") };
                if (d.TryGetValue("augud", out o) && o is List<object>) foreach (var hh in (List<object>)o) a.augud.Add(Pts(hh));
                Alad.Add(a);
            }
            foreach (var e in Json.L(j, "sillad") ?? new List<object>()) { var p = Json.Fa(e, "p"); var dd = Json.Fa(e, "d"); Sillad.Add(new Sild { p = new Vector2(p[0], p[1]), d = new Vector2(dd[0], dd[1]).normalized, L = Json.F(e, "L", 24) }); }
            var dj = Json.O(j, "detail");
            if (dj != null)
            {
                foreach (var e in Json.L(dj, "puud2") ?? new List<object>()) { var q = e as List<object>; puud2.Add(new Vector4((float)(double)q[0], (float)(double)q[1], (float)(double)q[2], (float)(double)q[3])); puud2k.Add((byte)(double)q[4]); }
                foreach (var e in Json.L(dj, "puu") ?? new List<object>()) { var q = e as List<object>; detPuud.Add(new Vector2((float)(double)q[0], (float)(double)q[1])); }
                foreach (var e in Json.L(dj, "lamp") ?? new List<object>()) { var q = e as List<object>; Detailid.Add(new Det { k = 0, p = new Vector2((float)(double)q[0], (float)(double)q[1]) }); }
                foreach (var e in Json.L(dj, "pink") ?? new List<object>()) { var q = e as List<object>; Detailid.Add(new Det { k = 1, p = new Vector2((float)(double)q[0], (float)(double)q[1]), a = (float)(double)q[2] }); }
                foreach (var e in Json.L(dj, "kast") ?? new List<object>()) { var q = e as List<object>; if ((new Vector2((float)(double)q[0], (float)(double)q[1]) - LinnuseVarav(6)).sqrMagnitude < 196) continue; /* valvuri ja keldriukse ees ei seisa prügikast */ Detailid.Add(new Det { k = 2, p = new Vector2((float)(double)q[0], (float)(double)q[1]) }); }
                foreach (var e in Json.L(dj, "peatus") ?? new List<object>()) { var q = e as List<object>; Detailid.Add(new Det { k = 3, p = new Vector2((float)(double)q[0], (float)(double)q[1]), a = (float)(double)q[2] }); }
                foreach (var e in Json.L(dj, "pood") ?? new List<object>()) { var pp = Json.Fa(e, "p"); var nn = Json.Fa(e, "n"); if ((new Vector2(pp[0], pp[1]) - new Vector2(-52.27f, -39.8f)).sqrMagnitude < 4) continue; /* O-325: fotol siin teised sildid */ Detailid.Add(new Det { k = 4, p = new Vector2(pp[0], pp[1]), n = new Vector2(nn[0], nn[1]), L = Json.F(e, "L", 4), nimi = Json.S(e, "nimi"), liik = Json.S(e, "k") }); }
                foreach (var e in Json.L(dj, "aed") ?? new List<object>()) { var d = e as Dictionary<string, object>; Detailid.Add(new Det { k = 5, line = Pts(d["p"]), a = Json.F(e, "k", 0) }); }
                foreach (var e in Json.L(dj, "autod") ?? new List<object>()) { var q = e as List<object>; Detailid.Add(new Det { k = 7, p = new Vector2((float)(double)q[0], (float)(double)q[1]), a = (float)(double)q[2], L = (float)(double)q[3] }); }
                foreach (var e in Json.L(dj, "sebra") ?? new List<object>()) { var q = e as List<object>; Detailid.Add(new Det { k = 6, p = new Vector2((float)(double)q[0], (float)(double)q[1]), a = (float)(double)q[2] }); }
            }
            foreach (var e in Json.L(j, "tuur") ?? new List<object>()) { var q = e as List<object>; Tuur.Add(new Vector2((float)(double)q[0], (float)(double)q[1])); }
            foreach (var e in Json.L(j, "vaated") ?? new List<object>()) { var p = Json.Fa(e, "p"); Vaated.Add(new KeyValuePair<string, Vector2>(Json.S(e, "nimi"), new Vector2(p[0], p[1]))); }
        }
        bool LiivLahedal(float x, float z) { for (int a = 0; a < 8; a++) { float u = Mathf.Cos(a * .7854f), v = Mathf.Sin(a * .7854f); if (Cls(x + u * 8, z + v * 8) == LIIV || Cls(x + u * 16, z + v * 16) == LIIV) return true; } return false; } // 03.12 liivaranna veepiir on liiv, mitte kivid
        public int Cls(float x, float z) { int i = Mathf.Clamp(Mathf.RoundToInt((x - X0) / GS), 0, GW), j = Mathf.Clamp(Mathf.RoundToInt((z - Z0) / GS), 0, GH); return cls[Gi(i, j)] & 15; }

        // ---------- geomeetria abi ----------
        public static bool InPoly(Vector2[] p, float x, float z)
        {
            bool c = false; for (int i = 0, k = p.Length - 1; i < p.Length; k = i++) if (((p[i].y > z) != (p[k].y > z)) && (x < (p[k].x - p[i].x) * (z - p[i].y) / (p[k].y - p[i].y) + p[i].x)) c = !c; return c;
        }
        static float SegDist(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float L = ab.sqrMagnitude; float u = L < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / L); return (a + ab * u - p).magnitude; }
        static float Area(Vector2[] p) { float s = 0; for (int i = 0; i < p.Length; i++) { var a = p[i]; var b = p[(i + 1) % p.Length]; s += a.x * b.y - b.x * a.y; } return s * .5f; }
        static float Hs(int s, int k) { return U.Hash(s, k, 77); }

        /// kõrvaga lõikamine (CCW xz-hulknurk) → kolmnurkade indeksid
        static List<int> Ear(Vector2[] p)
        {
            var r = new List<int>(); int n = p.Length; if (n < 3) return r; var idx = new List<int>(); for (int i = 0; i < n; i++) idx.Add(i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 5000)
            {
                bool cut = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count]; Vector2 a = p[ia], b = p[ib], c = p[ic];
                    float cr = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); if (cr <= 1e-5f) continue;
                    bool inside = false;
                    foreach (var k in idx) { if (k == ia || k == ib || k == ic || p[k] == a || p[k] == b || p[k] == c) continue; if (PtTri(p[k], a, b, c)) { inside = true; break; } }
                    if (inside) continue;
                    r.Add(ia); r.Add(ib); r.Add(ic); idx.RemoveAt(i); cut = true; break;
                }
                if (!cut) break;
            }
            if (idx.Count == 3) { r.Add(idx[0]); r.Add(idx[1]); r.Add(idx[2]); }
            return r;
        }
        static bool PtTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; return !(neg && pos);
        }
        /// hulknurga nihutamine (d > 0 = sisse), nurgad poolitajat pidi; null kui läks katki
        static Vector2[] Inset(Vector2[] p, float d)
        {
            int n = p.Length; var r = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var a = p[(i + n - 1) % n]; var b = p[i]; var c = p[(i + 1) % n];
                var e0 = (b - a).normalized; var e1 = (c - b).normalized; var n0 = new Vector2(-e0.y, e0.x); var n1 = new Vector2(-e1.y, e1.x); // CCW: vasak = sisse
                var bis = (n0 + n1); float bl = bis.magnitude; if (bl < 1e-3f) bis = n0; else bis /= bl;
                float cs = Mathf.Max(.35f, Vector2.Dot(bis, n0)); r[i] = b + bis * (d / cs);
            }
            float A0 = Area(p), A1 = Area(r); if (d > 0 && (A1 <= A0 * .12f)) return null;
            for (int i = 0; i < n; i++) { var e0 = p[(i + 1) % n] - p[i]; var e1 = r[(i + 1) % n] - r[i]; if (Vector2.Dot(e0, e1) <= 0) return null; }
            return r;
        }

        // ---------- võrgu koostaja: tipud + normaalid + atlase uv + tipuvärv + maapinna kiht ----------
        class MB
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(), lay = new List<Vector2>(); public readonly List<Color32> c = new List<Color32>(); public readonly List<int> t = new List<int>();
            public int Tris { get { return t.Count / 3; } }
            int V(Vector3 p, Vector3 nr, Vector2 u, Color32 col, float ly) { v.Add(p); n.Add(nr); uv.Add(u); c.Add(col); lay.Add(new Vector2(ly, -1)); return v.Count - 1; }
            void T(int a, int b, int cc, Vector3 want) { var f = Vector3.Cross(v[b] - v[a], v[cc] - v[a]); if (Vector3.Dot(f, want) >= 0) { t.Add(a); t.Add(b); t.Add(cc); } else { t.Add(a); t.Add(cc); t.Add(b); } }
            /// nelinurk (a-b-c-d ümber), normaal nr; atlase lahter k, uv kordub iga tile m järel (≤ 0 = üks kord); col = toon
            public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 nr, KC k, Color32 col, float tile = 0)
            {
                var r = KAtlas.Cell(k); float lu = Mathf.Max((b - a).magnitude, (cc - d).magnitude), lv = Mathf.Max((d - a).magnitude, (cc - b).magnitude);
                int nu = tile > 0 ? Mathf.Clamp(Mathf.CeilToInt(lu / tile - .01f), 1, 96) : 1, nv = tile > 0 ? Mathf.Clamp(Mathf.CeilToInt(lv / tile - .01f), 1, 24) : 1;
                float su = tile > 0 ? Mathf.Min(1, lu / nu / tile) : 1, sv = tile > 0 ? Mathf.Min(1, lv / nv / tile) : 1; // 03.12 üle 1 läks atlases naaberruutu (pika aia mustad tahvlid)
                for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
                    {
                        float u0 = i / (float)nu, u1 = (i + 1) / (float)nu, v0 = j / (float)nv, v1 = (j + 1) / (float)nv;
                        int o0 = V(Bl(a, b, cc, d, u0, v0), nr, new Vector2(r.x, r.y), col, -1), o1 = V(Bl(a, b, cc, d, u1, v0), nr, new Vector2(r.x + su * r.width, r.y), col, -1);
                        int o2 = V(Bl(a, b, cc, d, u1, v1), nr, new Vector2(r.x + su * r.width, r.y + sv * r.height), col, -1), o3 = V(Bl(a, b, cc, d, u0, v1), nr, new Vector2(r.x, r.y + sv * r.height), col, -1);
                        T(o0, o1, o2, nr); T(o0, o2, o3, nr);
                    }
            }
            /// 02.12 ruudustik tipuvärviga (müüri ilmastik): iga tipu toon funktsioonist, null = valge
            public void QuadF(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 nr, KC k, float tile, System.Func<Vector3, Color32> f)
            {
                var r = KAtlas.Cell(k); float lu = (b - a).magnitude, lv = (d - a).magnitude; int nu = Mathf.Clamp(Mathf.CeilToInt(lu / tile - .01f), 1, 24), nv = Mathf.Clamp(Mathf.CeilToInt(lv / tile - .01f), 1, 24); float su = lu / nu / tile, sv = lv / nv / tile; var w = new Color32(232, 228, 216, 255);
                for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
                    {
                        Vector3 p0 = Bl(a, b, cc, d, i / (float)nu, j / (float)nv), p1 = Bl(a, b, cc, d, (i + 1) / (float)nu, j / (float)nv), p2 = Bl(a, b, cc, d, (i + 1) / (float)nu, (j + 1) / (float)nv), p3 = Bl(a, b, cc, d, i / (float)nu, (j + 1) / (float)nv);
                        int o0 = V(p0, nr, new Vector2(r.x, r.y), f != null ? f(p0) : w, -1), o1 = V(p1, nr, new Vector2(r.x + su * r.width, r.y), f != null ? f(p1) : w, -1), o2 = V(p2, nr, new Vector2(r.x + su * r.width, r.y + sv * r.height), f != null ? f(p2) : w, -1), o3 = V(p3, nr, new Vector2(r.x, r.y + sv * r.height), f != null ? f(p3) : w, -1);
                        T(o0, o1, o2, nr); T(o0, o2, o3, nr);
                    }
            }
            static Vector3 Bl(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float w) { return Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), w); }
            public void Tri(Vector3 a, Vector3 b, Vector3 cc, Vector3 nr, KC k, Color32 col)
            {
                var r = KAtlas.Cell(k); float w = Mathf.Min(1, (b - a).magnitude / 3), h = Mathf.Min(1, Vector3.Distance(cc, (a + b) * .5f) / 3);
                int o0 = V(a, nr, new Vector2(r.x, r.y), col, -1), o1 = V(b, nr, new Vector2(r.x + w * r.width, r.y), col, -1), o2 = V(cc, nr, new Vector2(r.x + w * .5f * r.width, r.y + h * r.height), col, -1); T(o0, o1, o2, nr);
            }
            /// lame hulknurk kõrgusel y (ülespoole), maapinna kiht ly (−1 = atlas k)
            public void Cap(Vector2[] p, float y, KC k, Color32 col, float ly = -1, bool down = false)
            {
                var ix = Ear(p); if (ix.Count == 0) return; var r = KAtlas.Cell(k); int o = v.Count; var nr = down ? Vector3.down : Vector3.up;
                foreach (var q in p) V(new Vector3(q.x, y, q.y), nr, new Vector2(r.x + r.width * .5f, r.y + r.height * .5f), col, ly);
                for (int i = 0; i + 2 < ix.Count; i += 3) T(o + ix[i], o + ix[i + 1], o + ix[i + 2], nr);
            }
            /// maapinna ruut (sujuvad normaalid), kiht ly
            public int G(Vector3 p, Vector3 nr, float ly, Color32 col) { var r = KAtlas.Cell(KC.Muru); return V(p, nr, new Vector2(r.x + r.width * .5f, r.y + r.height * .5f), col, ly); }
            public void GT(int a, int b, int cc) { T(a, b, cc, Vector3.up); }
            /// madala polüga ellipsoid (võra)
            public void Ball(Vector3 cen, Vector3 rad, int seg, KC k, Color32 col)
            {
                var r = KAtlas.Cell(k); int rows = Mathf.Max(3, seg / 2); int o = v.Count;
                for (int j = 0; j <= rows; j++) for (int i = 0; i <= seg; i++)
                    {
                        float th = Mathf.PI * j / rows, ph = 2 * Mathf.PI * i / seg; var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), -Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                        V(cen + Vector3.Scale(d, rad), d, new Vector2(r.x + r.width * i / seg, r.y + r.height * j / rows), col, -1);
                    }
                for (int j = 0; j < rows; j++) for (int i = 0; i < seg; i++)
                    {
                        int a = o + j * (seg + 1) + i, b = a + 1, cc = a + seg + 1, d = cc + 1; var nr = (v[a] + v[d]) * .5f - cen;
                        if (j > 0) T(a, b, d, nr); if (j < rows - 1) T(a, d, cc, nr);
                    }
            }
            /// 30.11 orgaaniline võra: pall, mille raadius on müraga (kühmuline), all tumedam (varjund)
            public void Lump(Vector3 cen, Vector3 rad, int seg, KC k, Color32 col, int seed)
            {
                var r = KAtlas.Cell(k); int rows = Mathf.Max(3, seg / 2 + 1); int o = v.Count;
                for (int j = 0; j <= rows; j++) for (int i = 0; i <= seg; i++)
                    {
                        float th = Mathf.PI * j / rows, ph = 2 * Mathf.PI * (i % seg) / seg; var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), -Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                        float n = 1 + .22f * (U.Noise(d.x * 1.7f + seed * .37f, d.z * 1.7f + d.y * 1.3f, seed) - .5f) * 2; if (j == 0 || j == rows) n = 1;
                        float sh = .7f + .3f * (d.y + 1) * .5f; var c = new Color32((byte)(col.r * sh), (byte)(col.g * sh), (byte)(col.b * sh), 255);
                        V(cen + Vector3.Scale(d, rad) * n, d, new Vector2(r.x + r.width * (i % seg) / seg, r.y + r.height * j / rows), c, -1);
                    }
                for (int j = 0; j < rows; j++) for (int i = 0; i < seg; i++)
                    {
                        int a = o + j * (seg + 1) + i, b = a + 1, cc = a + seg + 1, d = cc + 1; var nr = (v[a] + v[d]) * .5f - cen;
                        if (j > 0) T(a, b, d, nr); if (j < rows - 1) T(a, d, cc, nr);
                    }
            }
            /// 02.12 alfa-kaart (leht.bytes 2 × 2 lahtrit): keskpunkt c, pooltelg u ja w, ühine normaal nr
            public void Kaart(Vector3 c, Vector3 u, Vector3 w, Vector3 nr, int lahter, Color32 col, bool peegel = false)
            {
                float x0 = (lahter & 1) * .25f + .002f, x1 = x0 + .246f, y0 = (lahter < 2 ? .5f : 0) + .004f, y1 = y0 + .492f; if (peegel) { float t0 = x0; x0 = x1; x1 = t0; }
                int a = VX(c - u - w, nr, new Vector2(x0, y0), col), b = VX(c + u - w, nr, new Vector2(x1, y0), col), d = VX(c + u + w, nr, new Vector2(x1, y1), col), e = VX(c - u + w, nr, new Vector2(x0, y1), col);
                TX(a, b, d, nr); TX(a, d, e, nr);
            }
            /// 02.12 võrkaia tahvel (leht.bytes parem pool): a → b, kõrgus h, kuni 1,28 m lai
            public void Vork(Vector3 a, Vector3 b, float h, Color32 col)
            {
                float L = (b - a).magnitude, u1 = .502f + .496f * Mathf.Min(1, L / 1.28f), v1 = .002f + .996f * Mathf.Min(1, h / 1.28f); var up = Vector3.up * h; var nr = new Vector3(a.z - b.z, L * .8f, b.x - a.x).normalized;
                int p = VX(a, nr, new Vector2(.502f, .002f), col), q = VX(b, nr, new Vector2(u1, .002f), col), r = VX(b + up, nr, new Vector2(u1, v1), col), s = VX(a + up, nr, new Vector2(.502f, v1), col); TX(p, q, r, nr); TX(p, r, s, nr);
            }
            /// lehevõra: n kaarti ellipsoidi pinnal, veidi juhuslikult kaldu; all ja sees tumedam
            public void Lehed(Vector3 cen, Vector3 rad, int n, Color32 col, int seed, float suur)
            {
                for (int i = 0; i < n; i++)
                {
                    float y = 1 - 2 * (i + .5f) / n, q = Mathf.Sqrt(1 - y * y), ph = i * 2.39996f + seed; var d = new Vector3(q * Mathf.Cos(ph), y, q * Mathf.Sin(ph)); var c = cen + Vector3.Scale(d, rad) * (.74f + .2f * U.Hash(seed, i, 44));
                    var fn = (d + new Vector3(U.Hash(seed, i, 45) - .5f, U.Hash(seed, i, 46) - .5f, U.Hash(seed, i, 47) - .5f) * 1.5f).normalized; var s1 = Vector3.Cross(fn, Mathf.Abs(fn.y) > .9f ? Vector3.right : Vector3.up).normalized; var s2 = Vector3.Cross(s1, fn);
                    float an = U.Hash(seed, i, 41) * 6.28f, L = suur * (.85f + .35f * U.Hash(seed, i, 42)), f = (.84f + .3f * U.Hash(seed, i, 43)) * (.66f + .34f * (y + 1) * .5f); var u = (s1 * Mathf.Cos(an) + s2 * Mathf.Sin(an)) * L; var w = Vector3.Cross(fn, u);
                    Kaart(c, u, w, (d + Vector3.up * .35f).normalized, i & 1, new Color32((byte)Mathf.Min(255, col.r * f), (byte)Mathf.Min(255, col.g * f), (byte)Mathf.Min(255, col.b * f), col.a), (i & 2) != 0);
                }
            }
            public void Cyl(Vector3 b0, float rad, float h, int seg, KC k, Color32 col)
            {
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    Quad(b0 + d0 * rad, b0 + d1 * rad, b0 + d1 * rad + Vector3.up * h, b0 + d0 * rad + Vector3.up * h, (d0 + d1).normalized, k, col);
                }
            }
            public void Box(Vector3 lo, Vector3 hi, KC k, Color32 col, float tile = 0)
            {
                Vector3 a = new Vector3(lo.x, lo.y, lo.z), b = new Vector3(hi.x, lo.y, lo.z), cc = new Vector3(hi.x, lo.y, hi.z), d = new Vector3(lo.x, lo.y, hi.z);
                Vector3 e = new Vector3(lo.x, hi.y, lo.z), f = new Vector3(hi.x, hi.y, lo.z), g = new Vector3(hi.x, hi.y, hi.z), h = new Vector3(lo.x, hi.y, hi.z);
                Quad(e, f, g, h, Vector3.up, k, col, tile); Quad(a, b, f, e, Vector3.back, k, col, tile); Quad(b, cc, g, f, Vector3.right, k, col, tile); Quad(cc, d, h, g, Vector3.forward, k, col, tile); Quad(d, a, e, h, Vector3.left, k, col, tile);
            }
            public GameObject Go(string nm, Transform parent)
            {
                var go = new GameObject(nm); go.transform.SetParent(parent, false); if (v.Count == 0) return go;
                var m = new Mesh { name = nm, indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, uv); m.SetUVs(2, lay); m.SetColors(Env.Hide("varvid349") ? c : Varvikas(c)); m.SetTriangles(t, 0); m.RecalculateBounds(); m.UploadMeshData(true); // GPU-sse kohe ja mälukoopia ära: üleslaadimine ei kuhju tüki ilmumise kaadrisse
                go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = KAtlas.MatVC;
                mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true; return go;
            }
            /// O-347: soojemad ja küllastunumad toonid (TikToki viitepilt): küllastus ×1,5 (roheline 1,55) ja kerge soe kalle; hallid jäävad hallideks
            static List<Color32> Varvikas(List<Color32> src)
            {
                var o = new List<Color32>(src.Count);
                for (int i = 0; i < src.Count; i++)
                {
                    var q = src[i]; float r = q.r, g = q.g, b = q.b, l = .299f * r + .587f * g + .114f * b;
                    r = l + (r - l) * 1.5f; g = l + (g - l) * 1.55f; b = l + (b - l) * 1.5f; r *= 1.03f; g *= 1.03f; b *= .95f;
                    o.Add(new Color32((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(g, 0, 255), (byte)Mathf.Clamp(b, 0, 255), q.a));
                }
                return o;
            }
            public int VX(Vector3 p, Vector3 nr, Vector2 u, Color32 col) { return V(p, nr, u, col, -1); }
            public void TX(int a, int b, int cc, Vector3 want) { T(a, b, cc, want); }
            /// maapinna tipp kahe kihiga: l1 = oma kiht, l2 = naaberkiht; alfa 255 = l1, 0 = l2 (varjutis segab sujuvalt)
            public int G2(Vector3 p, Vector3 nr, float l1, float l2, Color32 col) { var r = KAtlas.Cell(KC.Krohv6); /* kiht −1 (sillutis) = valge krohvilahter × tipuvärv */ v.Add(p); n.Add(nr); uv.Add(new Vector2(r.x + r.width * .5f, r.y + r.height * .5f)); c.Add(col); lay.Add(new Vector2(l1, l2)); return v.Count - 1; }
            /// koonus (kuusk, kadakas): alus b, raadius r, kõrgus h (h < 0 = alla)
            public void Cone(Vector3 b, float r, float h, int seg, KC k, Color32 col)
            {
                var ap = b + Vector3.up * h;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg, am = (a0 + a1) * .5f; var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    var nr = (new Vector3(Mathf.Cos(am), 0, Mathf.Sin(am)) * Mathf.Abs(h) + Vector3.up * Mathf.Sign(h) * r).normalized; Tri(b + d0 * r, b + d1 * r, ap, nr, k, col);
                }
            }
            /// pööratud kast: keskjoon c (maapinnal), pikitelg u (ühikvektor xz), pool-pikkus hl, pool-laius hw, y0..y1 (põhja ei tee)
            public void OBox(Vector3 c, Vector3 u, float hl, float hw, float y0, float y1, KC k, Color32 col, float tile = 0)
            {
                var w = new Vector3(-u.z, 0, u.x); Vector3 P(float a, float b, float y) { return new Vector3(c.x, 0, c.z) + u * a + w * b + Vector3.up * y; }
                Quad(P(-hl, -hw, y1), P(hl, -hw, y1), P(hl, hw, y1), P(-hl, hw, y1), Vector3.up, k, col, tile);
                Quad(P(-hl, -hw, y0), P(hl, -hw, y0), P(hl, -hw, y1), P(-hl, -hw, y1), -w, k, col, tile); Quad(P(hl, hw, y0), P(-hl, hw, y0), P(-hl, hw, y1), P(hl, hw, y1), w, k, col, tile);
                Quad(P(hl, -hw, y0), P(hl, hw, y0), P(hl, hw, y1), P(hl, -hw, y1), u, k, col, tile); Quad(P(-hl, hw, y0), P(-hl, -hw, y0), P(-hl, -hw, y1), P(-hl, hw, y1), -u, k, col, tile);
            }
        }


        // ---------- toonid (päris Kuressaare: pastelsed krohvid, punane kivi- ja plekk-katus) ----------
        static readonly Color32[] SEIN_VANA = { C("#e6c789"), C("#f0dca8"), C("#d9a88a"), C("#c6d4b2"), C("#e7c3b3"), C("#f2ece0"), C("#cdb594"), C("#b8c8cf"), C("#e3b46c"), C("#dcc6a4"), C("#efe2c4") };
        static readonly Color32[] SEIN_UUS = { C("#cfc8b9"), C("#c2bcae"), C("#ddd5c3"), C("#b5ae9f"), C("#d6c6a8"), C("#bec4c2") };
        static readonly Color32[] KATUS_KIVI = { C("#ffffff"), C("#f0d2c8"), C("#e4b9a6") }; // × punane katusekivi (Katus0)
        static readonly Color32[] KATUS_PLEKK = { C("#5d646b"), C("#4f565c"), C("#8a3e30"), C("#4f6656"), C("#6e6e6a"), C("#3f5a6e") }; // 30.11 tumedamaks: hele krohvilahter tegi plekk-katused valgeks // × hele krohv = värvitud plekk (metalli lahter oli must)
        static Color32 C(string h) { return U.Hex(h); }
        static readonly Color32 VALGE = new Color32(255, 255, 255, 255), RAAM = new Color32(244, 242, 236, 255), KLAAS = new Color32(52, 62, 72, 255), ASFALT = new Color32(58, 60, 64, 255), KONNITEE = new Color32(140, 136, 130, 255), LAME = new Color32(92, 92, 95, 255), PUIT = new Color32(140, 100, 70, 255);

        // ---------- ehitus: maapind kohe, lähitükid laisalt, kaugplokid kohe ----------
        List<int>[] cHouse; List<Vector2Int>[] cRoad; List<Puu>[] cTree; List<int>[] cSild; List<int>[] cDet;
        GameObject[] nearGo, farGo; byte[] st; int[] nearTris;
        int Ch(float x, float z) { int i = Mathf.Clamp(Mathf.FloorToInt((x - X0) / CH), 0, NCX - 1), j = Mathf.Clamp(Mathf.FloorToInt((z - Z0) / CH), 0, NCZ - 1); return j * NCX + i; }
        void Make()
        {
            int nc = NCX * NCZ; cHouse = new List<int>[nc]; cRoad = new List<Vector2Int>[nc]; cTree = new List<Puu>[nc]; cSild = new List<int>[nc];
            cDet = new List<int>[nc];
            for (int i = 0; i < nc; i++) { cHouse[i] = new List<int>(); cRoad[i] = new List<Vector2Int>(); cTree[i] = new List<Puu>(); cSild[i] = new List<int>(); cDet[i] = new List<int>(); }
            nearGo = new GameObject[nc]; st = new byte[nc]; nearTris = new int[nc]; farGo = new GameObject[NBX * NBZ];
            HeightField();
            for (int n = 0; n < Hooned.Count; n++) cHouse[Ch(Hooned[n].ocx, Hooned[n].ocz)].Add(n);
            Houses = Hooned.Count;
            for (int t = 0; t < Teed.Count; t++) for (int s = 0; s + 1 < Teed[t].p.Length; s++) { var m = (Teed[t].p[s] + Teed[t].p[s + 1]) * .5f; cRoad[Ch(m.x, m.y)].Add(new Vector2Int(t, s)); }
            for (int n = 0; n < Sillad.Count; n++) cSild[Ch(Sillad[n].p.x, Sillad[n].p.y)].Add(n);
            Buckets(); AedPuhasta(); ValjakuMoobel(); GenLaternad(); GenAiad();
            for (int n = 0; n < Detailid.Count; n++) { var dd = Detailid[n]; var pp = dd.line != null ? dd.line[0] : dd.p; cDet[Ch(pp.x, pp.y)].Add(n); }
            Scatter(); AutoTakist(); if (!Env.Hide("seinad")) SeinTakist(); // O-313
            for (int b = 0; b < farGo.Length; b++) FarBlock(b);
            Merepohi(); LiiklusAlgus();
            // algus: Raekoja plats (raekoja ja vaekoja vahel), vaade põhja poole
            Spawn = FindFree(new Vector2(-22, 30)); SpawnYaw = 200;
            UpdateLod(Spawn, true);
        }
        Vector3 FindFree(Vector2 c)
        {
            for (float r = 0; r < 60; r += 1.5f) for (int a = 0; a < 16; a++) { var q = c + new Vector2(Mathf.Cos(a * .3927f), Mathf.Sin(a * .3927f)) * r; var p = new Vector3(q.x, 0, q.y); if (Walk(p)) { p.y = Ground(p); return p; } }
            return new Vector3(c.x, Y, c.y);
        }

        // ---------- maapind ----------
        int Gi(int i, int j) { return j * (GW + 1) + i; }
        float ShoreType(float x, float z) { return U.Noise(x * .0045f, z * .0045f, 41); } // < .42 liiv, < .7 rannakivid, muidu rohune/roostik
        void HeightField()
        {
            Shader.SetGlobalFloat("_KuresServ", 1); Shader.SetGlobalFloat("_KVana", Env.Hide("vana319") ? 0 : 1); /* O-319 ilmastik: seinad, katused, asfalt pole enam ühtlased („paberist makett“) */ int N = (GW + 1) * (GH + 1); hf = new float[N]; lay = new sbyte[N]; gcol = new Color32[N]; sea = new bool[N]; var land = new bool[N];
            float mnx = 1e9f, mnz = 1e9f, mxx = -1e9f, mxz = -1e9f;
            for (int j = 0; j <= GH; j++) for (int i = 0; i <= GW; i++)
                {
                    int k = Gi(i, j), c = cls[k] & 15; sea[k] = c == MERI; land[k] = c != MERI && c != VESI;
                    if (land[k]) { float x = X0 + i * GS, z = Z0 + j * GS; mnx = Mathf.Min(mnx, x); mxx = Mathf.Max(mxx, x); mnz = Mathf.Min(mnz, z); mxz = Mathf.Max(mxz, z); }
                }
            Center = new Vector2((mnx + mxx) * .5f, (mnz + mxz) * .5f); Extent = Mathf.Max(mxx - mnx, mxz - mnz) * .5f;
            saar = new bool[N]; var land0 = (bool[])land.Clone();
            {   // linnuse saar vallikraavi sees (bastionide muldvallid)
                int ci0 = Mathf.RoundToInt((LINNUS_C.x - X0) / GS), cj0 = Mathf.RoundToInt((LINNUS_C.y - Z0) / GS); var stk = new Stack<int>(); if (ci0 > 0 && cj0 > 0 && ci0 < GW && cj0 < GH) { stk.Push(Gi(ci0, cj0)); }
                while (stk.Count > 0)
                {
                    int k = stk.Pop(); if (saar[k] || !land0[k]) continue; int i = k % (GW + 1), j = k / (GW + 1); float x = X0 + i * GS - LINNUS_C.x, z = Z0 + j * GS - LINNUS_C.y; if (x * x + z * z > 270 * 270 || VallKinni(x + LINNUS_C.x, z + LINNUS_C.y) < 2.6f) continue; // 02.12 täide lekkis üle tammide ja tõstis ka kraavi väliskalda (Kuursaal oli vallis)
                    saar[k] = true; if (i > 0) stk.Push(k - 1); if (i < GW) stk.Push(k + 1); if (j > 0) stk.Push(k - GW - 1); if (j < GH) stk.Push(k + GW + 1);
                }
                foreach (var a in Alad) foreach (var hh in a.augud)
                    {
                        float mx = 1e9f, mz = 1e9f, Mx = -1e9f, Mz = -1e9f; foreach (var q in hh) { mx = Mathf.Min(mx, q.x); mz = Mathf.Min(mz, q.y); Mx = Mathf.Max(Mx, q.x); Mz = Mathf.Max(Mz, q.y); }
                        for (int j = Mathf.Max(0, Mathf.FloorToInt((mz - Z0) / GS)); j <= Mathf.Min(GH, Mathf.CeilToInt((Mz - Z0) / GS)); j++)
                            for (int i = Mathf.Max(0, Mathf.FloorToInt((mx - X0) / GS)); i <= Mathf.Min(GW, Mathf.CeilToInt((Mx - X0) / GS)); i++) { int k = Gi(i, j); if (land0[k] && InPoly(hh, X0 + i * GS, Z0 + j * GS)) saar[k] = true; }
                    }
            }
            // tammid teede all, mis lähevad üle sisevee (Lossi tänav linnusesse)
            foreach (var t in Teed)
            {
                float hw = t.w * .5f + 1.2f;
                for (int s = 0; s + 1 < t.p.Length; s++)
                {
                    Vector2 a = t.p[s], b = t.p[s + 1]; int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - hw - X0) / GS)), i1 = Mathf.Min(GW, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + hw - X0) / GS));
                    int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - hw - Z0) / GS)), j1 = Mathf.Min(GH, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + hw - Z0) / GS));
                    for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { int k = Gi(i, j); if (land[k] || sea[k]) continue; if (SegDist(new Vector2(X0 + i * GS, Z0 + j * GS), a, b) <= hw) land[k] = true; }
                }
            }
            dL = Dist(land, true); dW = Dist(land, false); Buckets();
            for (int j = 0; j <= GH; j++) for (int i = 0; i <= GW; i++)
                {
                    int k = Gi(i, j); float x = X0 + i * GS, z = Z0 + j * GS; int c = cls[k] & 15, v = cls[k] >> 4; var col = VALGE; sbyte ly = 0;
                    if (land[k])
                    {
                        float d = dL[k]; hf[k] = d >= 5 ? Y : Mathf.Lerp(.25f, Y, U.Smooth(d / 5f));
                        switch (c)
                        {
                            case PARK: ly = 0; col = new Color32(226, 236, 218, 255); break; case KALMISTU: ly = 1; break; // 02.12 kaldfoto: pargid on muru, mitte tume metsaalune
                            case PLATS_K: ly = 11; break;
                            case VALJAK: ly = 3; break;
                            case METS: ly = 1; col = new Color32(214, 226, 208, 255); break;
                            case NIIT: ly = 7; break;
                            case LIIV: ly = 3; break;
                            case SILLUTIS: { int sk = v / 5, sl = v % 5; ly = (sbyte)(sk == 0 ? 9 : sk == 1 ? 10 : 12); byte g2 = (byte)(200 + sl * 12); col = sk == 2 ? new Color32(g2, (byte)(g2 - 6), (byte)(g2 - 16), 255) : new Color32(g2, g2, g2, 255); break; } // 01.12 katte liik ortofotolt: asfalt / plaat / kruus
                            case ROOG: ly = 0; col = new Color32(232, 226, 168, 255); break;
                            case KADAKAS: ly = 0; col = new Color32(226, 222, 182, 255); break;
                            case POLD:
                                {   // põllulapp: vili (kuldne), küntud (pruun) või hein (roheline); vaod lapi suunas
                                    float an = v * Mathf.PI / 16f, f = .9f + .1f * Mathf.Sin((x * Mathf.Cos(an) + z * Mathf.Sin(an)) * .8f);
                                    if (v < 7) { ly = 3; col = Tint(250, 238, 168, f); } else if (v < 9) { ly = 5; col = Tint(188, 158, 128, f); } else { ly = 0; col = Tint(238, 248, 205, f); }
                                    break;
                                }
                        }
                        if (d < 6 && NearSea(i, j))
                        {
                            float stp = ShoreType(x, z);
                            if (c == LIIV || stp < .42f || LiivLahedal(x, z)) { ly = 3; col = VALGE; } else if (stp < .7f) { ly = 8; col = VALGE; } else if (ly == 5 || ly == 2) { ly = 0; col = VALGE; }
                        }
                    }
                    else
                    {
                        float d = dW[k]; hf[k] = d < 9 ? Mathf.Lerp(.05f, -2.4f, d / 9f) : Mathf.Lerp(-2.4f, -7f, Mathf.Clamp01((d - 9) / 70f));
                        bool ns = NearSea(i, j); ly = (sbyte)(ns ? 3 : 4); // vee all ainult liiv/kalju (rannakivid paistsid läbi vee valgete ruutudena)
                    }
                    if (land[k] && (c == LINN || c == SILLUTIS) && InPoly(PLATS, x, z))
                    {   // 02.12 Raekoja plats fotolt: läänes väikesed sillutiskivid, raekoja pool suured hallid plaadid; purskkaevu ovaal on eraldi (ValjakuMoobel)
                        bool kivi = x < -24.5f - (z + 8) * .16f; float g3 = .93f + .07f * U.Noise(x * .12f, z * .12f, 83); ly = (sbyte)(kivi ? 11 : 13); col = kivi ? Tint(206, 208, 206, g3) : Tint(206, 204, 200, g3);
                    }
                    if (land[k] && x > 25 && x < 110 && z > -102 && z < -25)
                    {   // 02.12 Raekoja tn 6 (ortofoto): haljasriba Raekoja 10 ees, hele sillutis Thule koja ümber ja parkla sissesõidul
                        if (InPoly(RK_MURU, x, z)) { ly = 0; col = VALGE; } else if (InPoly(RK_SILL, x, z) || InPoly(RK_SILL2, x, z)) { ly = 10; col = Tint(196, 194, 190, .95f + .05f * U.Noise(x * .2f, z * .2f, 84)); }
                    }
                    if (land[k] && x > 510 && x < 645 && z > 200 && z < 290 && (InPoly(BUSS_ASF, x, z) || InPoly(PAASTE_ASF, x, z))) { ly = 9; col = Tint(240, 238, 234, .95f + .05f * U.Noise(x * .15f, z * .15f, 88)); } // 03.12 bussijaama õu (foto 023)
                    if (land[k] && x > 112 && x < 194 && z > -152 && z < -60)
                    {   // 02.12 Uus × Raekoja × Kaevu nurga parkla: ühtlane asfalt, munakivikolmnurk Uue tn ääres
                        if (InPoly(PN_ASF, x, z) || !InPoly(PN_MK, x, z) && InPoly(PN_TEE, x, z)) { ly = 9; col = Tint(236, 236, 236, .95f + .05f * U.Noise(x * .15f, z * .15f, 85)); } else if (InPoly(PN_MK, x, z)) { ly = 11; col = Tint(206, 208, 206, 1); }
                    }
                    if (land[k] && x > -312 && x < -255 && z > -558 && z < -490 && (InPoly(VI_P1, x, z) || InPoly(VI_P2, x, z))) { ly = 9; col = Tint(246, 244, 240, .95f + .05f * U.Noise(x * .15f, z * .15f, 87)); } // villade parkla ja hoov (kaldfoto)
                    if (land[k] && x > -368 && x < -322 && z > -642 && z < -570 && (c == VALJAK || c == SILLUTIS || c == LINN)) col = Tint(236, 226, 208, .93f + .07f * U.Noise(x * .15f, z * .15f, 86)); // linnuse esine hele kivisillutis (kaldfoto)
                    if (land[k] && saar[k]) { float d = Mathf.Min(dL[k], 2 + VallKinni(x, z) * .4f); float r = d < 2 ? 0 : d < 8 ? U.Smooth((d - 2) / 6f) : d < 22 ? 1 : d < 32 ? 1 - U.Smooth((d - 22) / 10f) : 0; hf[k] += VALL * r; }
                    if (land[k] && (ly == 0 || ly == 1 || ly == 7) && Same(col, VALGE))
                    {   // 01.12 muru laiguliseks ja tumedamaks (foto: kevadine muru on tumedam ja kirju, mitte ühtlane heleroheline)
                        float nz = U.Noise(x * .06f, z * .06f, 81) * .6f + U.Noise(x * .23f, z * .23f, 82) * .4f; col = Tint(Mathf.RoundToInt(Mathf.Lerp(140, 190, nz)), Mathf.RoundToInt(Mathf.Lerp(150, 198, nz)), Mathf.RoundToInt(Mathf.Lerp(118, 156, nz)), 1);
                    }
                    if (ly == 0 || ly == 1 || ly == 7) col = new Color32((byte)(col.r * .8f), (byte)(col.g * .81f), (byte)(col.b * .86f), 255); // 02.12 muru kaldfoto järgi tumedam ja vähem kollane
                    lay[k] = ly; gcol[k] = col;
                }
            KitsasMuru(); TeedMaasse(); int pm = 0;
            foreach (var d in Detailid)
            {   // 02.12 parkla autode all on asfalt, mitte muru (tänavaäärsed autod seisavad niigi teel)
                if (d.k != 7 || d.line != null || NearRoad(d.p.x, d.p.y, 1.5f)) continue; var f = new Vector2(Mathf.Cos(d.a), Mathf.Sin(d.a)); int ci = Mathf.RoundToInt((d.p.x - X0) / GS), cj = Mathf.RoundToInt((d.p.y - Z0) / GS);
                for (int dj = -3; dj <= 3; dj++) for (int di = -3; di <= 3; di++)
                    {
                        int i = Mathf.Clamp(ci + di, 0, GW), j = Mathf.Clamp(cj + dj, 0, GH), k = Gi(i, j); if (!land[k] || lay[k] != 0 && lay[k] != 1 && lay[k] != 7) continue; var q = new Vector2(X0 + i * GS, Z0 + j * GS) - d.p; if (Mathf.Abs(Vector2.Dot(q, f)) > 3.6f || Mathf.Abs(q.x * f.y - q.y * f.x) > 2.2f) continue;
                        lay[k] = 9; gcol[k] = Tint(226, 226, 226, 1); pm++;
                    }
            }
            Debug.Log("[K] parkla muru → asfalt " + pm);
        }
        /// 02.12 vanalinn: kuni 4 m laiune muruviir tee ja majaseina vahel on tegelikult kõnnitee → plaadid majaseinani
        void KitsasMuru()
        {
            int i0 = Mathf.RoundToInt((-30 - 175 - X0) / GS), i1 = Mathf.RoundToInt((-30 + 175 - X0) / GS), j0 = Mathf.RoundToInt((-40 - 175 - Z0) / GS), j1 = Mathf.RoundToInt((-40 + 175 - Z0) / GS), w = i1 - i0 + 1, h = j1 - j0 + 1; var m = new byte[w * h]; // 1 = muru õues, 2 = majas
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { int k = Gi(i + i0, j + j0); float x = X0 + (i + i0) * GS, z = Z0 + (j + j0) * GS; m[j * w + i] = (byte)(HouseAt(x, z) != null ? 2 : (lay[k] == 0 || lay[k] == 1 || lay[k] == 7) ? 1 : 0); }
            int[] DX = { 1, 0, 1, 1 }, DZ = { 0, 1, 1, -1 }; var l = new List<int>();
            for (int j = 3; j < h - 3; j++) for (int i = 3; i < w - 3; i++)
                {
                    if (m[j * w + i] != 1) continue; float x = X0 + (i + i0) * GS, z = Z0 + (j + j0) * GS; if (InPoly(RK_MURU, x, z) || !NearRoad(x, z, 7) || HouseAt(x, z, 4.4f) == null) continue;
                    for (int d = 0; d < 4; d++) { int n = 1; for (int s = -1; s <= 1; s += 2) for (int q = 1; q < 4 && m[(j + DZ[d] * q * s) * w + i + DX[d] * q * s] == 1; q++) n++; if (n * (d < 2 ? 1 : 1.414f) <= 2.1f) { l.Add(j * w + i); break; } }
                }
            foreach (int e in l) for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                    {
                        if ((di != 0 || dj != 0) && m[e + dj * w + di] != 2) continue; int i = e % w + di + i0, j = e / w + dj + j0, k = Gi(i, j); if (lay[k] != 0 && lay[k] != 1 && lay[k] != 7) continue; lay[k] = 10; gcol[k] = Tint(226, 224, 220, .96f + .04f * U.Noise(i * .4f, j * .4f, 86));
                    }
            // kinnised sisehoovid (6 suunda 8-st 16 m sees majasein) on vanalinnas kruusa- ja plaadihoovid; ortofotol jäid need varju ja said muru
            var hoov = new List<int>(); int[] HX = { 1, 1, 0, -1, -1, -1, 0, 1 }, HZ = { 0, 1, 1, 1, 0, -1, -1, -1 };
            for (int j = 9; j < h - 9; j++) for (int i = 9; i < w - 9; i++)
                {
                    if (m[j * w + i] != 1) continue; float x = X0 + (i + i0) * GS, z = Z0 + (j + j0) * GS; if ((x + 30) * (x + 30) + (z + 20) * (z + 20) > 135 * 135 || InPoly(RK_MURU, x, z)) continue;
                    int n = 0; for (int d = 0; d < 8; d++) for (int q = 1; q <= (d % 2 == 0 ? 8 : 6); q++) { byte b = m[(j + HZ[d] * q) * w + i + HX[d] * q]; if (b == 2) { n++; break; } }
                    if (n >= 6) hoov.Add(j * w + i);
                }
            // OSM-i jalajälg katab ka lahtise sisehoovi (Luminori maja): sügaval jalajälje sees on pind kruus
            for (int j = 1; j < h - 1; j++) for (int i = 1; i < w - 1; i++) { if (m[j * w + i] != 2) continue; int k = Gi(i + i0, j + j0); if (lay[k] != 0 && lay[k] != 1 && lay[k] != 7) continue; bool sees = true; for (int d = 0; d < 8; d++) if (m[(j + HZ[d]) * w + i + HX[d]] != 2) sees = false; if (sees) hoov.Add(j * w + i); }
            foreach (int e in hoov) { int k = Gi(e % w + i0, e / w + j0); lay[k] = 12; gcol[k] = Tint(214, 210, 202, .94f + .06f * U.Noise(e % w * .4f, e / w * .4f, 87)); if (m[e] == 1) m[e] = 0; }
            Debug.Log("[K] sisehoov kruusaks " + hoov.Count);
            // majaalune muru ei tohi seina alt kõnniteele paista: sisemine sõlm võtab lähima õues oleva katte kihi
            var uus = new List<KeyValuePair<int, int>>();
            for (int j = 1; j < h - 1; j++) for (int i = 1; i < w - 1; i++)
                {
                    int k = Gi(i + i0, j + j0); if (m[j * w + i] != 2 || lay[k] != 0 && lay[k] != 1 && lay[k] != 7) continue; int src = -1;
                    for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) { int kk = Gi(i + i0 + di, j + j0 + dj); if (m[(j + dj) * w + i + di] == 2 || lay[kk] == 0 || lay[kk] == 1 || lay[kk] == 7) continue; if (src < 0 || di == 0 || dj == 0) src = kk; }
                    if (src >= 0) uus.Add(new KeyValuePair<int, int>(k, src));
                }
            foreach (var e in uus) { lay[e.Key] = lay[e.Value]; gcol[e.Key] = gcol[e.Value]; }
            Debug.Log("[K] kitsas muru → kõnnitee " + l.Count + ", majaalune " + uus.Count);
        }
        float[] dL, dW;
        // 30.11 (Ott: „teekattematerjalid vastavusse ja ilusad üleminekud“): kate OSM-ist (puudu → ortofotolt, osm2kures.py)
        public const int K_ASFALT = 0, K_PLAAT = 1, K_MUNAKIVI = 2, K_KRUUS = 3, K_MULD = 4, K_MURU = 5, K_PUIT = 6;
        static int Kate(Tee t)
        {
            switch (t.pind)
            {
                case "asphalt": case "chipseal": return K_ASFALT;
                case "paving_stones": case "paved": case "concrete": case "concrete:plates": case "concrete:lanes": case "bricks": case "metal": return K_PLAAT;
                case "sett": case "cobblestone": case "unhewn_cobblestone": case "rock": case "stone": return K_MUNAKIVI;
                case "compacted": case "fine_gravel": case "gravel": case "pebblestone": case "woodchips": case "unpaved": return K_KRUUS;
                case "ground": case "dirt": case "earth": case "mud": case "sand": return K_MULD;
                case "grass": case "grass_paver": return K_MURU;
                case "wood": return K_PUIT;
            }
            if (t.liik == "track" || t.liik == "path" || t.liik == "bridleway") return K_KRUUS;
            if (t.liik == "pedestrian") return K_MUNAKIVI;
            if (t.liik == "footway") return K_PLAAT;
            return K_ASFALT;
        }
        static bool Soidutee(Tee t) { return t.liik != "footway" && t.liik != "path" && t.liik != "cycleway" && t.liik != "steps" && t.liik != "track" && t.liik != "pedestrian" && t.liik != "service" && t.liik != "bridleway"; }
        bool Linnas(float x, float z) { int c = Cls(x, z); return c == LINN || c == SILLUTIS || c == PLATS_K || c == MURU; }
        void TeedMaasse()
        {
            foreach (var t in Teed)
            {
                int k = Kate(t); bool peenar = k == K_ASFALT && Soidutee(t);
                if (!peenar) continue; // munakivi/kruus/muld nüüd lindina (PehmeTee), siin ainult maantee kruusapeenar
                float hw = Mathf.Max(t.w * .5f, 1.25f) + (peenar ? 1.4f : .35f);
                for (int s = 0; s + 1 < t.p.Length; s++)
                {
                    Vector2 a = t.p[s], b = t.p[s + 1]; int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - hw - X0) / GS)), i1 = Mathf.Min(GW, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + hw - X0) / GS));
                    int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - hw - Z0) / GS)), j1 = Mathf.Min(GH, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + hw - Z0) / GS));
                    for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                        {
                            int n = Gi(i, j); if (hf[n] < Y - .3f) continue; var q = new Vector2(X0 + i * GS, Z0 + j * GS); float dd = SegDist(q, a, b); if (dd > hw) continue;
                            if (peenar) { if (Linnas(q.x, q.y) || lay[n] >= 9 || lay[n] == 2) continue; lay[n] = 12; gcol[n] = new Color32(214, 206, 188, 255); continue; } // maantee pervel kruus
                            float hh = U.Hash(i, j, 61) * .1f + .9f;
                            if (k == K_MUNAKIVI) { lay[n] = 11; gcol[n] = VALGE; }
                            else if (k == K_KRUUS) { lay[n] = 12; gcol[n] = Tint(255, 252, 246, hh); }
                            else { lay[n] = 5; gcol[n] = Tint(196, 168, 138, hh); }
                        }
                }
            }
        }
        /// üks suur merepõhi −7 m (sama kiht mis tükkide sügav põhi): tükkide piirid ega ruudustiku serv ei paista läbi vee
        void Merepohi()
        {
            var mb = new MB(); float R = Extent + 1450; var c = new Vector3(Center.x, -7f, Center.y);
            int a = mb.G2(c + new Vector3(-R, 0, -R), Vector3.up, 3, -1, VALGE), b = mb.G2(c + new Vector3(R, 0, -R), Vector3.up, 3, -1, VALGE), d = mb.G2(c + new Vector3(R, 0, R), Vector3.up, 3, -1, VALGE), e = mb.G2(c + new Vector3(-R, 0, R), Vector3.up, 3, -1, VALGE);
            mb.GT(a, d, b); mb.GT(a, e, d); var go = mb.Go("merepohi", transform); go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        static Color32 Tint(int r, int g, int b, float f) { return new Color32((byte)Mathf.Min(255, r * f), (byte)Mathf.Min(255, g * f), (byte)Mathf.Min(255, b * f), 255); }
        /// Raekoja plats (raekoja, Vaekoja ja Tallinna/Lossi tänava vahel), käsitsi OSM-kaardi järgi
        static readonly Vector2[] RK_MURU = { new Vector2(30.4f, -28.2f), new Vector2(69.4f, -50.9f), new Vector2(66.6f, -55.8f), new Vector2(27.6f, -33.2f) }, RK_SILL = { new Vector2(72.5f, -70), new Vector2(104, -88), new Vector2(101, -94.5f), new Vector2(91, -89), new Vector2(79, -81), new Vector2(69, -98), new Vector2(58, -94), new Vector2(60, -89) }, RK_SILL2 = { new Vector2(70.2f, -51.4f), new Vector2(79, -52.5f), new Vector2(84, -58), new Vector2(75, -67), new Vector2(66, -61.5f), new Vector2(67.2f, -56.3f) };
        static Vector2[] VV(params float[] f) { var r = new Vector2[f.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(f[2 * i], f[2 * i + 1]); return r; }
        static readonly Vector2[] PN_ASF = VV(130, -97, 135.5f, -94, 141, -90.5f, 149, -89.3f, 157, -90.5f, 168, -96, 181, -103.5f, 188, -99, 191, -103, 188, -108, 184.5f, -114, 182.5f, -121, 172.5f, -132.5f, 164, -140.5f, 156.5f, -148, 151, -145.5f, 147.5f, -147.5f, 138, -141, 129, -134.5f, 123, -129, 121, -121, 120, -113, 124, -110.5f, 129, -107.5f, 127, -101.5f), PN_MK = VV(148.5f, -66, 149, -73, 156, -76, 161, -77, 163, -76, 156, -68, 151, -62),
            PN_TEE = VV(122, -106, 114, -99, 121, -92, 128, -86, 134, -76, 140, -75.5f, 142, -72, 142.5f, -60, 147, -60, 147.2f, -70, 150, -73.5f, 161, -76.5f, 174, -83.5f, 190, -94.5f, 196, -100, 190, -106, 181, -104, 168, -97, 157, -91.5f, 149, -90.5f, 142, -92, 136, -97), // tee ja kõnnitee alune: rohukiilud äärtest välja
            VI_P1 = VV(-286, -541, -281, -530.5f, -258, -541, -257.5f, -543, -261.5f, -552, -267, -555), VI_P2 = VV(-297, -493.5f, -292, -497, -302.7f, -511, -286, -522.5f, -285, -527, -289, -529.5f, -301, -521, -309, -512, -309, -505),
            PN_SKIP = VV(128, -96, 131, -86, 138, -79.5f, 141, -70, 152, -68, 166, -74, 180, -83, 200, -95, 200, -108, 181, -103, 157, -91, 145, -88.5f, 136, -93.5f); // siin on kõnnitee käsitsi (Parklanurk)
        static readonly Vector2[] PLATS = { new Vector2(-64, 12), new Vector2(-58, 23), new Vector2(-26, 38), new Vector2(-15, 43), new Vector2(-5, 49), new Vector2(10, 50), new Vector2(24, 44), new Vector2(32, 26), new Vector2(16, 4), new Vector2(6, -24), new Vector2(-10, -22), new Vector2(-20, -36), new Vector2(-32, -46), new Vector2(-42, -35), new Vector2(-53, -2) }; // 02.12 kogu väljak majaseinast majaseinani (sama osm2kures.py-s)
        const float VALL = 4.5f; // linnuse bastionide muldvallid (vallikraavi saarel)
        bool NearSea(int i, int j) { for (int dj = -3; dj <= 3; dj += 3) for (int di = -3; di <= 3; di += 3) { int a = Mathf.Clamp(i + di, 0, GW), b = Mathf.Clamp(j + dj, 0, GH); if (sea[Gi(a, b)]) return true; } return false; }
        float[] Dist(bool[] land, bool inside)
        {
            int N = land.Length; var d = new float[N]; for (int k = 0; k < N; k++) d[k] = land[k] == inside ? 1e6f : 0;
            float a = GS, b = GS * 1.4142f;
            for (int j = 0; j <= GH; j++) for (int i = 0; i <= GW; i++) { int k = Gi(i, j); if (d[k] == 0) continue; float m = d[k]; if (i > 0) m = Mathf.Min(m, d[k - 1] + a); if (j > 0) { m = Mathf.Min(m, d[k - GW - 1] + a); if (i > 0) m = Mathf.Min(m, d[k - GW - 2] + b); if (i < GW) m = Mathf.Min(m, d[k - GW] + b); } d[k] = m; }
            for (int j = GH; j >= 0; j--) for (int i = GW; i >= 0; i--) { int k = Gi(i, j); if (d[k] == 0) continue; float m = d[k]; if (i < GW) m = Mathf.Min(m, d[k + 1] + a); if (j < GH) { m = Mathf.Min(m, d[k + GW + 1] + a); if (i < GW) m = Mathf.Min(m, d[k + GW + 2] + b); if (i > 0) m = Mathf.Min(m, d[k + GW] + b); } d[k] = m; }
            return d;
        }
        public static float H(float x, float z) { return I == null ? Y : I.Hb(x, z); }
        float Hb(float x, float z)
        {
            float fx = (x - X0) / GS, fz = (z - Z0) / GS; int i = Mathf.Clamp(Mathf.FloorToInt(fx), 0, GW - 1), j = Mathf.Clamp(Mathf.FloorToInt(fz), 0, GH - 1); float u = Mathf.Clamp01(fx - i), w = Mathf.Clamp01(fz - j);
            return Mathf.Lerp(Mathf.Lerp(hf[Gi(i, j)], hf[Gi(i + 1, j)], u), Mathf.Lerp(hf[Gi(i, j + 1)], hf[Gi(i + 1, j + 1)], u), w);
        }
        /// tüki maapind sammuga st (1 = 2 m lähedal, 4 = 8 m kaugel); igal ruudul oma 4 tippu: kaks kihti + sujuv segu (kihi indeksid ei interpoleeru vahekihtideks)
        void GroundChunk(MB mb, int ci, int stp)
        {
            int per = Mathf.RoundToInt(CH / GS); int i0 = (ci % NCX) * per, j0 = (ci / NCX) * per;
            bool flat = true, deep = true; sbyte l0 = lay[Gi(i0, j0)]; var c0 = gcol[Gi(i0, j0)];
            for (int j = j0; j <= j0 + per; j++) for (int i = i0; i <= i0 + per; i++) { int k = Gi(i, j); if (hf[k] > -6.99f) deep = false; if (hf[k] != Y || lay[k] != l0 || !Same(gcol[k], c0)) flat = false; }
            if (flat) for (int e = -1; e <= per + 1; e++) if (LayK(i0 + e, j0 - 1) != l0 || LayK(i0 + e, j0 + per + 1) != l0 || LayK(i0 - 1, j0 + e) != l0 || LayK(i0 + per + 1, j0 + e) != l0) { flat = false; break; }
            if (deep) return; // sügav meri: ühine merepõhi (Merepohi) samal sügavusel
            if (flat) stp = per;
            for (int j = j0; j < j0 + per; j += stp) for (int i = i0; i < i0 + per; i += stp)
                {
                    int ka = Gi(i, j), kb = Gi(i + stp, j), kc = Gi(i + stp, j + stp), kd = Gi(i, j + stp);
                    sbyte A, B; KihiPaar(i, j, stp, out A, out B); // −1 = atlas (sillutis), −2 = teist kihti pole
                    int a = GV(mb, i, j, A, B), b = GV(mb, i + stp, j, A, B), c = GV(mb, i + stp, j + stp, A, B), d = GV(mb, i, j + stp, A, B);
                    mb.GT(a, c, b); mb.GT(a, d, c);
                }
        }
        sbyte LayK(int i, int j) { return lay[Gi(Mathf.Clamp(i, 0, GW), Mathf.Clamp(j, 0, GH))]; }
        readonly int[] kihtN = new int[32];
        /// ruudu kaks valitsevat kihti nurkade 3×3 naabruse järgi (väiksem indeks ees), et kõrvuti ruutudes oleks sama paar ja sama kaal
        void KihiPaar(int i, int j, int stp, out sbyte A, out sbyte B)
        {
            A = LayK(i, j); B = -2; bool yks = true; for (int n = 0; n < 4; n++) for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) if (LayK(i + (n & 1) * stp + di, j + (n >> 1) * stp + dj) != A) { yks = false; n = 4; dj = 2; break; }
            if (yks) return; System.Array.Clear(kihtN, 0, 32);
            for (int n = 0; n < 4; n++) for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) kihtN[LayK(i + (n & 1) * stp + di, j + (n >> 1) * stp + dj) + 2] += di == 0 && dj == 0 ? 8 : 1;
            int a = 0, b = -1; for (int q = 1; q < 32; q++) if (kihtN[q] > kihtN[a]) a = q; for (int q = 0; q < 32; q++) if (q != a && kihtN[q] > 0 && (b < 0 || kihtN[q] > kihtN[b])) b = q;
            A = (sbyte)(a - 2); if (b < 0) return; B = (sbyte)(b - 2); if (B < A) { var t = A; A = B; B = t; }
        }
        static bool Same(Color32 a, Color32 b) { return a.r == b.r && a.g == b.g && a.b == b.b; }
        int GV(MB mb, int i, int j, sbyte A, sbyte B)
        {
            int k = Gi(i, j); var p = new Vector3(X0 + i * GS, hf[k], Z0 + j * GS);
            var nr = new Vector3(hf[Gi(Mathf.Max(i - 1, 0), j)] - hf[Gi(Mathf.Min(i + 1, GW), j)], 2 * GS, hf[Gi(i, Mathf.Max(j - 1, 0))] - hf[Gi(i, Mathf.Min(j + 1, GH))]).normalized;
            var col = gcol[k]; float w = 1;
            if (B != -2)
            {
                int na = 0, nb = 0; for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) { sbyte q = LayK(i + di, j + dj); int kw = (di == 0 ? 2 : 1) * (dj == 0 ? 2 : 1); if (q == A) na += kw; else if (q == B) nb += kw; }
                w = na + nb == 0 ? .5f : na / (float)(na + nb); if (na > 0 && nb > 0) w = Mathf.Clamp01(w + (U.Noise(p.x * .35f, p.z * .35f, 71) - .5f) * .16f);
                if (lay[k] == A && w < .5f) w = .5f; else if (lay[k] == B && w > .5f) w = .5f; // kitsas riba (üks sõlm) ei kao ära
            }
            col.a = (byte)(w * 255);
            return mb.G2(p, nr, A, B, col);
        }

        // ---------- O-313 (Ott 06.12: „mitmed kohad virvendavad maas“): telefonis (GLES3, 24-bit sügavus) virvendasid kattuvad teelindid,
        // mis olid täpselt samal kõrgusel (eri toon) või 4 mm vahega. Iga tee saab oma kihi: klass (6 mm samm) + graafivärv (2,5 mm samm),
        // nii et kaks kattuvat teed on alati ≥ 2,5 mm (tavaliselt ≥ 6 mm) lahus; kaamera lähitasand .1 → .25 m (App)
        Dictionary<Tee, float> teeKiht;
        static int TeeKlass(Tee t) { switch (t.liik) { case "primary": case "trunk": return 5; case "secondary": return 4; case "tertiary": return 3; case "residential": case "unclassified": case "living_street": return 2; case "service": return 1; default: return 0; } }
        float TeeKiht(Tee t)
        {
            if (Env.Hide("virvendus")) return 0;
            if (teeKiht == null)
            {
                Buckets(); teeKiht = new Dictionary<Tee, float>(); var varv = new Dictionary<Tee, int>(); var naab = new HashSet<int>();
                foreach (var a in Teed)
                {
                    naab.Clear(); int ka = TeeKlass(a);
                    for (int s = 0; s + 1 < a.p.Length; s++)
                    {
                        var m = (a.p[s] + a.p[s + 1]) * .5f; float r = (a.p[s + 1] - a.p[s]).magnitude * .5f + a.w;
                        for (int bj = Bz(m.y - r); bj <= Bz(m.y + r); bj++) for (int bi = Bx(m.x - r); bi <= Bx(m.x + r); bi++)
                            { var l = rb[bj * bnx + bi]; if (l == null) continue; foreach (var rs in l) { var b = Teed[rs.x]; int c; if (b == a || TeeKlass(b) != ka || !varv.TryGetValue(b, out c)) continue; if (LoikDist(a.p[s], a.p[s + 1], b.p[rs.y], b.p[rs.y + 1]) < (a.w + b.w) * .5f + .5f) naab.Add(c); } }
                    }
                    int v = 0; while (naab.Contains(v) && v < 3) v++; varv[a] = v; teeKiht[a] = ka * .0115f + v * .0025f;
                }
            }
            float o; return teeKiht.TryGetValue(t, out o) ? o : 0;
        }
        static float LoikDist(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { return Mathf.Min(Mathf.Min(SegDist(a, c, d), SegDist(b, c, d)), Mathf.Min(SegDist(c, a, b), SegDist(d, a, b))); }
        /// O-313 (Ott 06.12: „ülekäigurajad on valet pidi“): ülekäigu suund lähima sõidutee järgi (OSM-ist tuli osal ristmikel kõnnitee suund) ja laius tee laiuse järgi
        public bool SoiduteeSuund(Vector2 q, out Vector2 dir, out float w, out Tee tee)
        {
            Buckets(); dir = Vector2.right; w = 7; tee = null; float bd = 6; var l = rb[Bz(q.y) * bnx + Bx(q.x)]; if (l == null) return false;
            foreach (var rs in l) { var t = Teed[rs.x]; if (!Soidutee(t)) continue; float dd = SegDist(q, t.p[rs.y], t.p[rs.y + 1]); if (dd < bd) { bd = dd; dir = (t.p[rs.y + 1] - t.p[rs.y]).normalized; w = t.w; tee = t; } }
            return tee != null;
        }
        /// O-350: punkt asub asfaltsõidutee sõidurajal (marg = kui palju sõidutee servast sissepoole loeb)
        bool AsfaltTeel(Vector2 q, float marg)
        {
            Buckets(); var l = rb[Bz(q.y) * bnx + Bx(q.x)]; if (l == null) return false;
            foreach (var rs in l) { var t = Teed[rs.x]; if (!Soidutee(t) || Kate(t) != K_ASFALT) continue; if (SegDist(q, t.p[rs.y], t.p[rs.y + 1]) < t.w * .5f - marg) return true; }
            return false;
        }
        /// O-350 (Ott 18.12 „aiad vales asendis“): tavalised aiad/hekid/müürid (liik < 8, käsitsi tehtud eriaiad jäävad) ei lähe läbi hoonete ega asfaltsõidutee:
        /// joon lõigatakse tükkideks, hoone või sõidutee peale jääv osa jäetakse ära (värav/vahe). Lüliti -khide aed350.
        void AedPuhasta()
        {
            if (Env.Hide("aed350")) return;
            var uus = new List<Det>(); int loigatud = 0;
            foreach (var d in Detailid)
            {
                if (d.k != 5 || d.line == null || d.line.Length < 2 || d.a >= 8 || (d.line[0] - new Vector2(-442.9f, -415.5f)).sqrMagnitude < 9) { uus.Add(d); continue; }
                var runs = new List<List<Vector2>>(); var cur = new List<Vector2>(); Vector2 prev = Vector2.zero; bool prevGood = false, bad = false;
                for (int i = 0; i + 1 < d.line.Length; i++)
                {
                    Vector2 a = d.line[i], b = d.line[i + 1]; int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / .5f));
                    for (int s = (i == 0 ? 0 : 1); s <= n; s++)
                    {
                        var q = Vector2.Lerp(a, b, s / (float)n); bool good = HouseAt(q.x, q.y, 0) == null && !AsfaltTeel(q, .3f);
                        if (!good) bad = true;
                        if (good) { if (!prevGood) cur.Add(q); else if (s == n) cur.Add(q); }
                        else if (prevGood) { cur.Add(prev); if (cur.Count >= 2) runs.Add(cur); cur = new List<Vector2>(); }
                        prev = q; prevGood = good;
                    }
                }
                if (prevGood && cur.Count >= 1) { if (cur[cur.Count - 1] != prev) cur.Add(prev); if (cur.Count >= 2) runs.Add(cur); }
                if (!bad) { uus.Add(d); continue; }
                loigatud++; foreach (var r in runs) { float L = 0; for (int i = 0; i + 1 < r.Count; i++) L += (r[i + 1] - r[i]).magnitude; if (L >= 1f) uus.Add(new Det { k = 5, line = r.ToArray(), a = d.a }); }
            }
            Detailid.Clear(); Detailid.AddRange(uus); Debug.Log("[K] aedu loigatud hoonete/sõidutee kohalt: " + loigatud);
        }
        /// O-348: lähim punkt tee joonel (sebra keskpunkt kinnitatakse sõidutee peale) ja kaugus sellest
        static Vector2 TeeJalg(Tee t, Vector2 q, out float dist)
        {
            Vector2 best = t.p[0]; dist = 1e9f;
            for (int i = 0; i + 1 < t.p.Length; i++) { var a = t.p[i]; var ab = t.p[i + 1] - a; float L = ab.sqrMagnitude; float u = L < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(q - a, ab) / L); var f = a + ab * u; float dd = (f - q).magnitude; if (dd < dist) { dist = dd; best = f; } }
            return best;
        }

        // ---------- tänavad: lindid maapinna kohal, ühenduskohtades ümar ots ----------
        static readonly Color32 ASF = new Color32(44, 46, 50, 255), AAREKIVI = new Color32(178, 176, 170, 255), PLAAT = new Color32(206, 200, 190, 255), PLAAT2 = new Color32(176, 160, 150, 255);
        void RoadSeg(MB mb, Tee t, int s, bool far)
        {
            int k = Kate(t); if (k == K_MURU || t.liik == "steps") return;
            if (k == K_MUNAKIVI || k == K_KRUUS || k == K_MULD) { if (!far) PehmeTee(mb, t, s, k); return; }
            if (far && !Soidutee(t) && t.liik != "service") return;
            float hw = t.w * .5f; bool soit = !far && k == K_ASFALT && Soidutee(t); if (k == K_PLAAT && InPoly(PLATS, (t.p[s].x + t.p[s + 1].x) * .5f, (t.p[s].y + t.p[s + 1].y) * .5f)) return; // väljaku plaadid on juba maapinnal
            Vector2 a = t.p[s], b = t.p[s + 1]; var d = b - a; float L = d.magnitude; if (L < .05f) return; d /= L; var nn = new Vector2(-d.y, d.x);
            float lift = (far ? .2f : k == K_ASFALT ? .045f : k == K_PLAAT ? .041f : .05f) + (far ? 0 : TeeKiht(t)); byte ah = (byte)Mathf.Clamp(236 * Mathf.Pow(t.hl, 1.5f), 190, 255); var col = k == K_ASFALT ? new Color32(ah, ah, (byte)(ah * .985f), 255) : k == K_PUIT ? new Color32(176, 146, 112, 255) : new Color32(244, 242, 238, 255); float rly = far ? -1 : k == K_ASFALT ? 9 : k == K_PUIT ? -1 : 10;
            int steps = far ? 1 : Mathf.Max(1, Mathf.CeilToInt(L / (Env.Hide("virvendus") ? 8f : 4f))); // O-313: tihedam, et lint järgiks maapinda
            for (int q = 0; q < steps; q++)
            {
                var p0 = Vector2.Lerp(a, b, q / (float)steps); var p1 = Vector2.Lerp(a, b, (q + 1) / (float)steps);
                var pm = (p0 + p1) * .5f; if (Hb(pm.x, pm.y) < .4f) continue; // vee kohal ei joonista
                if (far) RibQuad(mb, p0 - nn * hw, p1 - nn * hw, p1 + nn * hw, p0 + nn * hw, lift, -1, k == K_ASFALT ? ASF : PLAAT);
                else if (k == K_PUIT) TexQuad(mb, p0 - nn * hw, p1 - nn * hw, p1 + nn * hw, p0 + nn * hw, lift, KC.Puit, col, 2.1f);
                else RibQuad(mb, p0 - nn * hw, p1 - nn * hw, p1 + nn * hw, p0 + nn * hw, lift, rly, col);
                if (soit && t.w >= 7 && !InPoly(PN_SKIP, pm.x, pm.y) && (t.liik == "primary" || t.liik == "secondary" || t.liik == "tertiary"))
                {   // 01.12 keskjoon (katkendlik, 3 m kriips, 6 m samm)
                    float L0 = (p0 - a).magnitude; for (float u = Mathf.Ceil(L0 / 9) * 9 - L0; u < (p1 - p0).magnitude; u += 9) { var c0 = p0 + d * u; var c1 = c0 + d * Mathf.Min(3, (p1 - p0).magnitude - u); var w2 = nn * .06f; RibQuad(mb, c0 - w2, c1 - w2, c1 + w2, c0 + w2, lift + .006f, -1, new Color32(232, 230, 222, 255)); }
                }
                if (soit && Linnas(pm.x, pm.y))
                {   // äärekivi (püstine serv + pealt) ja kõrgem plaaditud kõnnitee mõlemal pool; ristmikel (teine tee lähedal) mitte
                    // 02.12 kõnnitee lõpeb täpselt ristuva tee serval (enne lõpetas 8 m jupi kaupa, nurkadesse jäid augud ja üle tee ulatuvad kivid)
                    foreach (var sg in new[] { -1f, 1f })
                    {
                        if (t.kt != null && s < t.kt.Length && ((int)t.kt[s] & (sg > 0 ? 1 : 2)) == 0)
                        {   // kõnniteed pole: asfaldi serv sulab muruks
                            var h0 = p0 + nn * sg * hw; var h1 = p1 + nn * sg * hw; float fj = .35f + .3f * U.Noise(h0.x * .3f, h0.y * .3f, 88); var hm = (h0 + h1) * .5f + nn * sg * .5f; if (!NearOtherRoad(hm.x, hm.y, t, .2f, 2)) FadeStrip(mb, h0, h1, h1 + nn * sg * fj, h0 + nn * sg * fj, lift, 9, col); continue;
                        }
                        var o = nn * sg; float len = (p1 - p0).magnitude; const int NS = 5; float from = -1;
                        bool Vaba(float u) { var e = p0 + d * u + o * hw; var m = e + o; return !NearOtherRoad(m.x, m.y, t, .25f, 2) && !NearOtherRoad(e.x + o.x * .06f, e.y + o.y * .06f, t, .02f, 1) && !NearOtherRoad(e.x + o.x * 2.05f, e.y + o.y * 2.05f, t, .02f, 1) && HouseAt(m.x, m.y, 0) == null && !InPoly(PN_SKIP, m.x, m.y); }
                        float Piir(float a0, float b0) { for (int z = 0; z < 5; z++) { float c0 = (a0 + b0) * .5f; if (Vaba(c0)) a0 = c0; else b0 = c0; } return a0; } // a0 = vaba pool
                        void Jupp(float u0, float u1, bool ots0, bool ots1)
                        {
                            if (u1 - u0 < .3f) return; float y0 = .045f, y1 = .17f; var e0 = p0 + d * u0 + o * hw; var e1 = p0 + d * u1 + o * hw;
                            var A0 = new Vector3(e0.x, GY(e0) + y0, e0.y); var B0 = new Vector3(e1.x, GY(e1) + y0, e1.y); var up = Vector3.up * (y1 - y0); var o3 = new Vector3(o.x, 0, o.y) * 2.1f; var d3 = new Vector3(d.x, 0, d.y);
                            mb.Quad(A0, B0, B0 + up, A0 + up, -o3.normalized, KC.Krohv6, AAREKIVI);
                            if (ots0) mb.Quad(A0, A0 + o3, A0 + o3 + up, A0 + up, -d3, KC.Krohv6, AAREKIVI); if (ots1) mb.Quad(B0, B0 + o3, B0 + o3 + up, B0 + up, d3, KC.Krohv6, AAREKIVI);
                            RibQuad(mb, e0, e1, e1 + o * .2f, e0 + o * .2f, y1, -1, AAREKIVI);
                            RibQuad(mb, e0 + o * .2f, e1 + o * .2f, e1 + o * 2.1f, e0 + o * 2.1f, y1 - .005f, 10, new Color32(244, 242, 238, 255));
                        }
                        bool ev = Vaba(0); if (ev) from = 0; bool ots = false;
                        for (int z = 1; z <= NS; z++)
                        {
                            float ua = len * (z - 1) / NS, ub = len * z / NS; bool v = Vaba(ub);
                            if (v && !ev) { from = Piir(ub, ua); ots = true; } else if (!v && ev) { Jupp(from, Piir(ua, ub), ots, true); from = -1; }
                            ev = v;
                        }
                        if (ev && from >= 0) Jupp(from, len, ots, false);
                    }
                }
            }
            if (!far && k != K_PUIT && Hb(a.x, a.y) >= .4f) Disc(mb, a, hw, lift - .002f, rly, col); // ühenduskohad ja otsad ümarad
            if (!far && k != K_PUIT && s + 2 == t.p.Length && Hb(b.x, b.y) >= .4f) Disc(mb, b, hw, lift - .002f, rly, col);
        }
        /// 30.11 (Ott: „valed üleminekud, sirged koledad lõiked“): pehme servaga tee – keskel täis kate, servas 0,9 m ulatuses sulab all olevasse maapinda (kiht + toon)
        void PehmeTee(MB mb, Tee t, int s, int k)
        {
            Vector2 a = t.p[s], b = t.p[s + 1]; var d = b - a; float L = d.magnitude; if (L < .05f) return; d /= L; var nn = new Vector2(-d.y, d.x);
            float hw = Mathf.Max(t.w * .5f, .8f) * (k == K_MULD ? .8f : 1f), fe = k == K_MUNAKIVI ? .5f : .9f; float ly = k == K_MUNAKIVI ? 11 : k == K_KRUUS ? 12 : 5;
            var col = k == K_MULD ? new Color32(232, 222, 206, 255) : k == K_KRUUS ? new Color32(250, 246, 238, 255) : new Color32(206, 208, 206, 255); float lift = .035f + TeeKiht(t);
            int steps = Mathf.Max(1, Mathf.CeilToInt(L / 4f));
            for (int q = 0; q < steps; q++)
            {
                var p0 = Vector2.Lerp(a, b, q / (float)steps); var p1 = Vector2.Lerp(a, b, (q + 1) / (float)steps); var pm = (p0 + p1) * .5f; if (Hb(pm.x, pm.y) < .4f) continue;
                // keskel kerge laius-müra, et serv poleks joonlauaga
                float j0 = (U.Noise(p0.x * .4f, p0.y * .4f, 73) - .5f) * .5f, j1 = (U.Noise(p1.x * .4f, p1.y * .4f, 73) - .5f) * .5f;
                Vector2 A0 = p0 - nn * (hw + j0), A1 = p1 - nn * (hw + j1), B0 = p0 + nn * (hw - j0), B1 = p1 + nn * (hw - j1);
                RibQuad(mb, A0, A1, B1, B0, lift, ly, col);
                FadeStrip(mb, A0, A1, A1 - nn * fe, A0 - nn * fe, lift, ly, col); FadeStrip(mb, B0, B1, B1 + nn * fe, B0 + nn * fe, lift, ly, col);
            }
            if (Hb(a.x, a.y) >= .4f) FadeDisc(mb, a, hw, fe, lift - .003f, ly, col);
            if (s + 2 == t.p.Length && Hb(b.x, b.y) >= .4f) FadeDisc(mb, b, hw, fe, lift - .003f, ly, col);
        }
        sbyte LayAt(Vector2 q, out Color32 c) { int i = Mathf.Clamp(Mathf.RoundToInt((q.x - X0) / GS), 0, GW), j = Mathf.Clamp(Mathf.RoundToInt((q.y - Z0) / GS), 0, GH); c = gcol[Gi(i, j)]; return lay[Gi(i, j)]; }
        /// riba: sisemine serv (a, b) = tee kiht täis, välimine (c, d) = maapinna kiht (alfa 0)
        void FadeStrip(MB mb, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float lift, float ly, Color32 col)
        {
            var r = KAtlas.Cell(KC.Krohv6); var uvc = new Vector2(r.x + r.width * .5f, r.y + r.height * .5f); int o = mb.v.Count; Color32 gc; sbyte g = LayAt((c + d) * .5f, out gc); // üks alumine kiht kogu ribale: tiputi erinev kiht interpoleerus läbi võõraste tekstuuride
            foreach (var q in new[] { a, b, c, d })
            {
                bool outer = q == c || q == d; LayAt(q, out gc); var cc = outer ? gc : col; cc.a = (byte)(outer ? 0 : 255);
                mb.v.Add(new Vector3(q.x, GY(q) + (outer ? .005f : lift), q.y)); mb.n.Add(Vector3.up); mb.uv.Add(uvc); mb.c.Add(cc); mb.lay.Add(new Vector2(ly, g));
            }
            Up(mb, o, o + 1, o + 2); Up(mb, o, o + 2, o + 3);
        }
        void FadeDisc(MB mb, Vector2 c, float r, float fe, float lift, float ly, Color32 col)
        {
            const int S = 10; Disc(mb, c, r, lift, ly, col);
            for (int i = 0; i < S; i++)
            {
                float a0 = i * Mathf.PI * 2 / S, a1 = (i + 1) * Mathf.PI * 2 / S; var d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)); var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                FadeStrip(mb, c + d0 * r, c + d1 * r, c + d1 * (r + fe), c + d0 * (r + fe), lift, ly, col);
            }
        }
        /// atlase lahter korduvana (lõikamisega) lindile maapinna kohal
        void TexQuad(MB mb, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float lift, KC k, Color32 col, float tile)
        {
            var P = new List<Vector3> { new Vector3(a.x, GY(a) + lift, a.y), new Vector3(b.x, GY(b) + lift, b.y), new Vector3(c.x, GY(c) + lift, c.y), new Vector3(d.x, GY(d) + lift, d.y) };
            PolyTiled(mb, P, Vector3.up, k, col, tile);
        }
        /// robotipiltideks: tänav antud kattega (k) lähim punktile; kaamera kõnniteel, vaade piki tänavat
        public bool TeeNaide(int k, bool soit, Vector2 near, out Vector3 cam, out Vector3 look)
        {
            cam = look = Vector3.zero; float bd = 1e9f; Vector2 ba = Vector2.zero, bb = Vector2.zero; float bw = 0;
            foreach (var t in Teed) { if (Kate(t) != k || Soidutee(t) != soit) continue; for (int i = 0; i + 1 < t.p.Length; i++) { var a = t.p[i]; var b = t.p[i + 1]; if ((b - a).magnitude < 25) continue; var m = (a + b) * .5f; if (!Linnas(m.x, m.y) && soit) continue; float d = (m - near).sqrMagnitude; if (d < bd) { bd = d; ba = a; bb = b; bw = t.w; } } }
            if (bd > 1e8f) return false; var dir = (bb - ba).normalized; var nn = new Vector2(-dir.y, dir.x); var c = ba + nn * (bw * .5f + 1.1f);
            cam = new Vector3(c.x, GY(c) + 1.7f, c.y); var l = c + dir * 30 - nn * 2; look = new Vector3(l.x, GY(l) + .8f, l.y); return true;
        }
        bool NearOtherRoad(float x, float z, Tee self, float m, int liik = 0) // liik 1 = ainult sõiduteed, 2 = ainult asfaltrajad
        {
            var l = rb[Bz(z) * bnx + Bx(x)]; if (l == null) return false; var q = new Vector2(x, z);
            foreach (var rs in l) { var t = Teed[rs.x]; if (t == self || !Soidutee(t) && Kate(t) != K_ASFALT || liik == 1 && !Soidutee(t) || liik == 2 && Soidutee(t)) continue; if (SegDist(q, t.p[rs.y], t.p[rs.y + 1]) < t.w * .5f + m) return true; }
            return false;
        }
        /// kaugus kahest tammist, mis ühendavad linnuse saart ja ravelliini linnaga (valli seal pole)
        static float VallKinni(float x, float z) { var q = new Vector2(x, z); return Mathf.Min(SegDist(q, new Vector2(-481, -714), new Vector2(-498, -750)), SegDist(q, new Vector2(-254, -446), new Vector2(-232, -446))); }
        float GY(Vector2 p) { return Mathf.Max(Hb(p.x, p.y), Y - .02f); }
        void RibQuad(MB mb, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float lift, float ly, Color32 col)
        {
            var r = KAtlas.Cell(KC.Krohv6); var pts = new[] { a, b, c, d }; int o = mb.v.Count;
            foreach (var q in pts) { mb.v.Add(new Vector3(q.x, GY(q) + lift, q.y)); mb.n.Add(Vector3.up); mb.uv.Add(new Vector2(r.x + r.width * .5f, r.y + r.height * .5f)); mb.c.Add(col); mb.lay.Add(new Vector2(ly, -1)); }
            Up(mb, o, o + 1, o + 2); Up(mb, o, o + 2, o + 3);
        }
        static void Up(MB mb, int a, int b, int c) { var f = Vector3.Cross(mb.v[b] - mb.v[a], mb.v[c] - mb.v[a]); if (f.y >= 0) { mb.t.Add(a); mb.t.Add(b); mb.t.Add(c); } else { mb.t.Add(a); mb.t.Add(c); mb.t.Add(b); } }
        void Disc(MB mb, Vector2 c, float r, float lift, float ly, Color32 col)
        {
            var rc = KAtlas.Cell(KC.Krohv6); int o = mb.v.Count; const int S = 8;
            mb.v.Add(new Vector3(c.x, GY(c) + lift, c.y)); mb.n.Add(Vector3.up); mb.uv.Add(new Vector2(rc.x + rc.width * .5f, rc.y + rc.height * .5f)); mb.c.Add(col); mb.lay.Add(new Vector2(ly, -1));
            for (int i = 0; i < S; i++) { var q = c + new Vector2(Mathf.Cos(i * Mathf.PI * 2 / S), Mathf.Sin(i * Mathf.PI * 2 / S)) * r; mb.v.Add(new Vector3(q.x, GY(q) + lift, q.y)); mb.n.Add(Vector3.up); mb.uv.Add(mb.uv[o]); mb.c.Add(col); mb.lay.Add(new Vector2(ly, -1)); }
            for (int i = 0; i < S; i++) Up(mb, o, o + 1 + i, o + 1 + (i + 1) % S);
        }

        // ---------- paadisillad (suur tee lõpeb väljamõeldud kaldal) ----------
        const float SILD_Y = 1.25f;
        void SildMesh(MB mb, Sild s, bool far)
        {
            var u = new Vector3(s.d.x, 0, s.d.y); var c = new Vector3(s.p.x, 0, s.p.y) + u * (s.L * .5f); var lauad = new Color32(196, 170, 136, 255);
            mb.OBox(c, u, s.L * .5f, 1.3f, SILD_Y - .25f, SILD_Y, KC.Puit, lauad, 2);
            if (far) return;
            var w = new Vector3(-u.z, 0, u.x);
            for (float a = 4; a <= s.L; a += 3.2f) foreach (var sg in new[] { -1f, 1f }) { var pp = new Vector3(s.p.x, 0, s.p.y) + u * a + w * sg * 1.15f; mb.Cyl(pp + Vector3.up * -2.6f, .13f, 2.6f + SILD_Y - .2f, 5, KC.PuitTume, new Color32(150, 128, 104, 255)); }
            var e = new Vector3(s.p.x, 0, s.p.y) + u * (s.L - .4f); foreach (var sg in new[] { -1f, 1f }) mb.Cyl(e + w * sg * 1.1f + Vector3.up * SILD_Y, .16f, .9f, 6, KC.PuitTume, new Color32(150, 128, 104, 255)); // pollarid
            // paat silla otsas
            var bp = e + w * 2.6f - u * 2.5f; mb.OBox(bp, u, 2.2f, .75f, -.1f, .45f, KC.Puit, new Color32(230, 236, 240, 255)); mb.OBox(bp, u, 1.9f, .55f, .3f, .38f, KC.Puit, new Color32(176, 120, 82, 255));
        }
        public bool SildP(Vector3 p) { float y; return OnSild(p, out y); } // 05.12 teeotsing: kitsal kail piisab keskpunktist
        bool OnSild(Vector3 p, out float y)
        {
            y = SILD_Y; var q = new Vector2(p.x, p.z);
            foreach (var s in Sillad) { var r = q - s.p; float a = Vector2.Dot(r, s.d), b = Mathf.Abs(r.x * s.d.y - r.y * s.d.x); if (a > 0 && a < s.L && b < 1.2f && Hb(p.x, p.z) < SILD_Y) return true; }
            return false;
        }

        // ---------- majad ----------
        // 30.11 (Ott: „majad detailsemaks, realistlikumaks ja omanäolisemaks“): stiilid päris Kuressaare järgi
        //   KROHV = vanalinna krohvitud kivimaja (karniis, vahevööd, vihmaveetorud, poeaknad), PAAS = dolomiidist kivimaja, PUU = värvitud laudvooderdusega
        //   puumaja (valged nurgalauad ja piirdelauad, varikatusega trepp), KORTER = korterelamu (rõdud, trepikoja varikatus), KUUR = kuur/garaaž (lauad, plekk).
        //   Aknad = maalitud aknapilt (KC.Aken) raami ja aknalauaga; viilkatusel katuseaknad.
        const int KROHV = 0, PUU = 1, PAAS = 2, KORTER = 3, KUUR = 4;
        struct Stiil { public int k; public Color32 sein, katus; public KC seinK, katusK; public float tile; }
        static readonly Color32[] LAUD = { C("#d9b25e"), C("#a4513a"), C("#b8cc98"), C("#a7bfd0"), C("#efe9dc"), C("#c2bcae"), C("#c98f5a"), C("#e6d08c"), C("#8fb3a6"), C("#b44a3c") };
        static readonly Color32[] ETERNIIT = { C("#8c918c"), C("#7f8783"), C("#959083") }; // × kiltkivi = hall laineline eterniit / kiltkivi
        static readonly Color32 PAASC = C("#f4efe2"), SOKKEL = C("#c9c3b5");
        static readonly HashSet<string> ELAMU = new HashSet<string> { "yes", "house", "detached", "semidetached_house", "residential", "farm", "cabin", "bungalow", "terrace" };
        static bool Vaike(Hoone h) { return h.t == "garage" || h.t == "garages" || h.t == "shed" || h.t == "hut" || h.t == "kiosk" || h.t == "service" || h.t == "greenhouse"; }
        Stiil Style(Hoone h)
        {
            int s = h.s; var st = new Stiil(); bool uus = h.katus == "lame" || h.t == "apartments" && h.h >= 12;
            if (Vaike(h)) st.k = KUUR;
            else if (uus) st.k = KORTER;
            else if (h.vana) st.k = Hs(s, 12) < .13f ? PAAS : KROHV;
            else st.k = h.oL * h.oW < 320 && h.h <= 9.5f && ELAMU.Contains(h.t) && Hs(s, 12) < .78f ? PUU : Hs(s, 12) > .95f ? PAAS : KROHV;
            if (st.k == PAAS && h.hasFc) { int mx = Mathf.Max(h.fc.r, Mathf.Max(h.fc.g, h.fc.b)), mn = Mathf.Min(h.fc.r, Mathf.Min(h.fc.g, h.fc.b)); if (mx < 150) st.k = mx - mn > 14 ? PUU : KROHV; else if (mx > 196 || mx - mn > 34 || Hs(s, 13) > .45f) st.k = KROHV; } // 02.12 paekivi ainult siis, kui foto toon on hall-beež (Lossi 3 oli ekslikult paekivist)
            if (h.id == 54461322) st.k = PUU; // Raekoja 4
            switch (st.k)
            {
                case PUU: st.sein = LAUD[(int)(Hs(s, 1) * LAUD.Length) % LAUD.Length]; st.seinK = KC.Puit; st.tile = 2.6f; break;
                case KUUR: st.sein = Hs(s, 1) < .5f ? C("#94503a") : C("#a29d92"); st.seinK = KC.Puit; st.tile = 2.6f; break;
                case PAAS: st.sein = PAASC; st.seinK = KC.Kai; st.tile = 4.5f; break;
                case KORTER: st.sein = SEIN_UUS[(int)(Hs(s, 1) * SEIN_UUS.Length) % SEIN_UUS.Length]; st.seinK = KC.Krohv6; st.tile = 4; break;
                default: st.sein = SEIN_VANA[(int)(Hs(s, 1) * SEIN_VANA.Length) % SEIN_VANA.Length]; st.seinK = KC.Krohv6; st.tile = 4; break;
            }
            float r = Hs(s, 2);
            if (st.k == KUUR || (st.k == PUU && r < .42f) || (st.k == KROHV && r < (h.vana ? .45f : .55f))) { st.katus = KATUS_PLEKK[(int)(Hs(s, 3) * KATUS_PLEKK.Length) % KATUS_PLEKK.Length]; st.katusK = KC.Krohv6; }
            else if ((st.k == PUU && r < .76f) || (st.k == PAAS && r < .4f) || (st.k == KROHV && r > .92f)) { st.katus = ETERNIIT[(int)(Hs(s, 3) * ETERNIIT.Length) % ETERNIIT.Length]; st.katusK = KC.Krohv6; }
            else { st.katus = KATUS_KIVI[(int)(Hs(s, 3) * KATUS_KIVI.Length) % KATUS_KIVI.Length]; st.katusK = KC.Katus0; }
            if (ILME.TryGetValue(h.id, out var il)) { st.k = il.k; st.sein = Lin(il.sein); st.seinK = il.k == PUU || il.tellis ? KC.LaudValge : il.k == PAAS ? KC.Kai : KC.Krohv6; st.tile = il.tellis ? .9f : il.k == PUU ? 2.6f : il.k == PAAS ? 4.5f : 4; if (il.katusV) { st.katus = Lin(il.katus); st.katusK = il.kivi ? KC.KatusValge : KC.Krohv6; } } // 03.12 O-295 fotolt
            return st;
        }
        void House(MB mb, Hoone h)
        {
            var p = h.p; int n = p.Length; int s = h.s;
            bool vaike = Vaike(h); var st = Style(h);
            float baseY = Y; foreach (var q in p) baseY = Mathf.Min(baseY, Hb(q.x, q.y)); baseY = Mathf.Max(baseY, .3f) - .15f;
            var wallC = st.sein; var roofC = st.katus; KC roofK = st.katusK, wallK = st.seinK; float tile = st.tile;
            if (h.id == KOLAKODA) { Kolakoda(mb, h, baseY, false); return; } if (h.id == VVARAV) { VeskiVarav(mb, h, baseY, false); return; }
            if (h.t == "roof") { Varjualune(mb, h, baseY); return; }
            if (h.id == LINNUS) { LinnusFoto(mb, h, baseY, false); return; }
            if (h.id == KUURSAAL) { Kuursaal(mb, h, baseY, false); return; }
            if (h.id == KODUMAJA) { Kodumaja(mb, h, baseY, false); return; }
            if (h.id == KODUKUUR) { Kodukuur(mb, h, baseY, false); return; }
            if (h.id == LOSSI16) { Lossi16(mb, h, baseY, false); return; }
            if (h.id == EKESPARRE) { Ekesparre(mb, h, baseY, false); return; }
            if (h.g != null) { HouseLod(mb, h, baseY, st, false); return; }
            Maamark mk = null; MARK.TryGetValue(h.id, out mk);
            if (mk != null) { wallC = mk.sein; roofC = mk.katusC; roofK = mk.katusK; h.katus = mk.katus; wallK = KC.Krohv6; tile = 4; st.k = KROHV; }
            // katuse kõrgus ja räästas
            float pitch = (mk != null ? mk.kalle : Mathf.Lerp(st.k == PUU ? 36 : 34, st.k == PUU ? 48 : 46, Hs(s, 4))) * Mathf.Deg2Rad; float W = Mathf.Max(h.oW, 2.5f);
            string kind = h.katus; float rh = 0;
            if (kind == "viil" || kind == "kelp") { rh = Mathf.Clamp(W * .5f * Mathf.Tan(pitch), 1.2f, 9f); if (vaike) rh = Mathf.Min(rh, 1.4f); }
            float total = Mathf.Max(h.h, 3); float eave = Mathf.Max(vaike ? 2.4f : 2.9f, total - rh); if (kind == "lame") eave = total;
            h.eave = baseY + eave; h.top = h.eave + rh;
            float e = h.eave; bool kivi = st.k == KROHV || st.k == PAAS;
            var hele = Mix(wallC, VALGE, .55f); var sok = st.k == KORTER ? new Color32((byte)(wallC.r * .78f), (byte)(wallC.g * .78f), (byte)(wallC.b * .78f), 255) : SOKKEL;
            float sokH = st.k == PUU || st.k == KUUR ? Y + .7f : Y + .55f;
            int fl = Mathf.Max(1, Mathf.FloorToInt((e - baseY - .3f) / 3.0f));
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % n]; var d = b - a; float L = d.magnitude; if (L < .05f) continue; var nr = new Vector3(d.y, 0, -d.x) / L; var dir = new Vector3(d.x, 0, d.y) / L;
                Vector3 A0 = new Vector3(a.x, baseY, a.y), B0 = new Vector3(b.x, baseY, b.y);
                mb.Quad(A0, B0, new Vector3(b.x, e, b.y), new Vector3(a.x, e, a.y), nr, wallK, wallC, tile);
                // sokkel: paekivi (puumajal kõrgem), korterelamul betoon
                var no = nr * .05f; mb.Quad(A0 + no, B0 + no, new Vector3(b.x, sokH, b.y) + no, new Vector3(a.x, sokH, a.y) + no, nr, st.k == KORTER ? KC.Krohv6 : KC.Kai, sok, 3);
                if (!vaike && kivi && L > 1.5f)
                {   // räästakarniis (ette ulatuv riba + alune) ja vahevööd korruste vahel
                    var c0 = nr * .16f; float ch = Mathf.Min(.42f, (e - baseY) * .08f);
                    mb.Quad(new Vector3(a.x, e - ch, a.y) + c0, new Vector3(b.x, e - ch, b.y) + c0, new Vector3(b.x, e, b.y) + c0, new Vector3(a.x, e, a.y) + c0, nr, KC.Krohv6, hele);
                    mb.Quad(new Vector3(a.x, e - ch, a.y), new Vector3(b.x, e - ch, b.y), new Vector3(b.x, e - ch, b.y) + c0, new Vector3(a.x, e - ch, a.y) + c0, Vector3.down, KC.Krohv6, hele);
                    if (h.vana) for (int f = 1; f < fl; f++) { float y = baseY + f * (e - baseY - .2f) / fl + .05f; var v0 = nr * .06f; mb.Quad(new Vector3(a.x, y, a.y) + v0, new Vector3(b.x, y, b.y) + v0, new Vector3(b.x, y + .2f, b.y) + v0, new Vector3(a.x, y + .2f, a.y) + v0, nr, KC.Krohv6, hele); }
                }
                if (st.k == PUU || st.k == KUUR)
                {   // valged nurgalauad (iga nurga mõlemal küljel) ja piirdelaud räästa all
                    var wb = st.k == PUU ? RAAM : new Color32(120, 104, 90, 255); var o = nr * .035f;
                    mb.Quad(A0 + o + Vector3.up * (sokH - baseY), A0 + o + dir * .16f + Vector3.up * (sokH - baseY), new Vector3(a.x, e, a.y) + o + dir * .16f, new Vector3(a.x, e, a.y) + o, nr, KC.Krohv6, wb);
                    mb.Quad(B0 + o - dir * .16f + Vector3.up * (sokH - baseY), B0 + o + Vector3.up * (sokH - baseY), new Vector3(b.x, e, b.y) + o, new Vector3(b.x, e, b.y) + o - dir * .16f, nr, KC.Krohv6, wb);
                    if (st.k == PUU) mb.Quad(new Vector3(a.x, e - .28f, a.y) + o, new Vector3(b.x, e - .28f, b.y) + o, new Vector3(b.x, e, b.y) + o, new Vector3(a.x, e, a.y) + o, nr, KC.Krohv6, wb);
                }
                if (!vaike) Aknad(mb, h, a, b, nr, L, i, baseY, e - baseY, s, st.k, wallC);
            }
            // vihmaveetorud kahes nurgas (kivi- ja korterimajad)
            if (!vaike && (kivi || st.k == KORTER) && n >= 4) foreach (int vi in new[] { 0, n / 2 }) { var q = p[vi]; var cc = Vector2.zero; foreach (var pp in p) cc += pp; cc /= n; var off = (q - cc).normalized * .12f; mb.Cyl(new Vector3(q.x + off.x, baseY, q.y + off.y), .07f, e - baseY, 4, KC.Krohv6, new Color32(150, 152, 150, 255)); }
            // katus
            if (kind == "viil" && Rectish(h)) Viil(mb, h, e, rh, roofK, roofC, wallC, s, vaike, st.k);
            else if (kind == "viil" || (kind == "kelp" && Rectish(h))) Kelp(mb, h, e, rh, roofK, roofC, s, vaike);
            else if (kind == "kelp") { if (!Mansard(mb, h, e, rh, roofK, roofC)) Flat(mb, h, e, s); }
            else Flat(mb, h, e, s);
            if (mk != null && mk.lisa != null) mk.lisa(this, mb, h, e, rh);
        }
        /// robotipiltideks: lähim antud stiiliga maja (≥ 6 m kõrge kui korter) punkti juures; kaamera ukse poolt tänavalt
        public bool Naide(int stil, Vector2 near, out Vector3 cam, out Vector3 look)
        {
            cam = look = Vector3.zero; Hoone best = null; float bd = 1e9f;
            foreach (var h in Hooned) { if (h.t == "roof" || MARK.ContainsKey(h.id) || h.id == LINNUS || h.tanav > 14) continue; if (Style(h).k != stil) continue; float d = (new Vector2(h.ocx, h.ocz) - near).sqrMagnitude; if (d < bd) { bd = d; best = h; } }
            if (best == null) return false;
            var a = best.p[best.uks % best.p.Length]; var b = best.p[(best.uks + 1) % best.p.Length]; var dd = (b - a).normalized; var nr = new Vector3(dd.y, 0, -dd.x); var m = new Vector3((a.x + b.x) * .5f, 0, (a.y + b.y) * .5f);
            float dist = 9 + best.h * .9f; cam = m + nr * dist + new Vector3(dd.x, 0, dd.y) * dist * .35f;
            foreach (var (f, sg) in new[] { (1f, 1f), (1f, -1f), (.7f, 1f), (.7f, -1f), (.5f, 1f), (.5f, -1f), (1.4f, 1f), (1.4f, -1f) }) { var c2 = m + nr * dist * f + new Vector3(dd.x, 0, dd.y) * dist * .35f * f * sg; if (HouseAt(c2.x, c2.z, 1f) == null) { cam = c2; break; } } // O-319: robotikaamera ei seisa maja sees (m2: kaubamaja jalajälje sees – seinad tagant nähtamatud, vitriiniraamid „hõljusid“)
            cam.y = Ground(cam) + 2.2f + best.h * .15f; look = m; look.y = Y + best.h * .45f; return true;
        }
        // ---------- 30.11 Maa- ja Ruumiameti LOD2 kuju (laserskaneerimisest) + ortofoto värvid ----------
        // h.g: [pindu] + iga pinna kohta [n, rgb565 − 32768, lipud (1 katus, 2 kivikatus, 4 ukse sein)] + n × (x, y, z) cm maja keskme / maapinna suhtes
        static readonly Vector3 TEX_KROHV = new Vector3(1, 1, 1);
        static Color32 C565(int c) { c += 32768; return new Color32((byte)(((c >> 11) & 31) * 255 / 31), (byte)(((c >> 5) & 63) * 255 / 63), (byte)((c & 31) * 255 / 31), 255); }
        void HouseLod(MB mb, Hoone h, float baseY, Stiil st, bool far)
        {
            if (h.id == 50779769) baseY -= 1.2f; // 03.12 muuseumi kantselei: LOD2 kõrgus on mõõdetud madalamast põhjaküljest, õuepoolne sein on fotol 3,7 m
            var g = h.g; int np = g[0], i = 1; var cen = new Vector3(h.ocx, 0, h.ocz);
            Maamark mk = null; MARK.TryGetValue(h.id, out mk); bool linnus = h.id == LINNUS;
            // seinad: pildistatud värv valgel krohvil / valgel laudisel; muidu stiili värv
            KC wk = st.seinK; var wc = st.sein; float tile = st.tile;
            if (h.hasFc) { if (st.k == PUU || st.k == KUUR) wk = KC.LaudValge; else if (st.k != PAAS) wk = KC.Krohv6; wc = Lin(h.fc); tile = wk == KC.LaudValge ? 2.6f : 4; }
            ILME.TryGetValue(h.id, out var il); if (il != null) { mk = null; wk = st.seinK; wc = st.sein; tile = st.tile; }
            if (mk != null) { wk = KC.Krohv6; wc = mk.sein; tile = 4; }
            if (linnus) { wk = KC.Krohv6; wc = C("#e2ddd0"); tile = 4.5f; } // dolomiit: hele hall (Kai lahter tegi pruuniks)
            if (h.id == PRITS) { wk = KC.Krohv6; wc = Lin(new Color32(226, 204, 158, 255)); tile = 4; } // 02.12 fotolt (Commons): kollakas krohv, valge torn
            if (h.id == HALLMAJA) { wk = KC.Krohv6; wc = HALLPUIT; tile = 4; } else if (h.id == KOLLMAJA) { wk = KC.Krohv6; wc = KOLLPUIT; tile = 4; } // O-332
            if (h.id == OKKERMAJA) { wk = KC.Krohv6; wc = OKKER; tile = 4; } // O-333
            if (h.id == PIKKMAJA) { wk = KC.Krohv6; wc = OLIIV; tile = 4; } // O-335
            if (h.id == BEEZMAJA) { wk = KC.Krohv6; wc = BEEZ; tile = 4; } // O-336
            if (h.id == PRUUNMAJA) { wk = KC.Krohv6; wc = ROOSTE; tile = 4; } // O-337
            if (h.id == KOHUS) { wk = KC.Krohv6; wc = LOHE; tile = 4; } // O-339
            if (h.id == APRIKOOS) { wk = KC.Krohv6; wc = APRI; tile = 4; } // O-340
            if (h.id == SAMBAMAJA) { wk = KC.Krohv6; wc = HELEROOSA; tile = 4; } // O-343
            if (h.id == VINOMAJA) { wk = KC.Krohv6; wc = VINOVALGE; tile = 4; } // O-344
            if (h.id == ROOSA) { wk = KC.Krohv6; wc = ROOSASEIN; tile = 4; } // O-324: fotol heleroosa, mitte sinepikollane
            if (h.id == KALEV) { wk = KC.Krohv6; wc = KOLLANE; tile = 4; } // O-325: Lossi tn alguse majad fotode toonis
            if (h.id == POEMAJA) { wk = KC.Krohv6; wc = KREEM; tile = 4; }
            if (h.id == LUMINOR) { wk = KC.Krohv6; wc = new Color32(168, 165, 156, 255); tile = 4; }
            if (h.id == PUITMAJA) { wk = KC.Krohv6; wc = PUITPRUUN; tile = 4; } // O-323: pruun laudis (foto), mitte punane
            { int mx = Mathf.Max(wc.r, Mathf.Max(wc.g, wc.b)); if (mx > 140) { float ff = (140 + (mx - 140) * .3f) / mx; wc = new Color32((byte)(wc.r * ff), (byte)(wc.g * ff), (byte)(wc.b * ff), 255); } } // 02.12 valge sein põles päikeses läbi
            if (wk == KC.Kai && h.hasFc) wc = new Color32((byte)Mathf.Min(255, wc.r * 2.1f), (byte)Mathf.Min(255, wc.g * 2.1f), (byte)Mathf.Min(255, wc.b * 2.1f), 255); // paekivi pilt on ise hall: keskmine toon = fotolt mõõdetu
            bool kivi = (st.k == KROHV || st.k == PAAS) && !linnus; var hele = Mix(wc, VALGE, .55f);
            float top = 0; var pts = new List<Vector3>(); var astC = wc; { int z = 1; for (int q = 0; q < np; q++) { if ((g[z + 2] & 1) != 0) { astC = Lin(C565(g[z + 1])); break; } int n = g[z], fl = g[z + 2]; z += 3 + 3 * n; if ((fl & 8) != 0) z += 1 + g[z] * 6; } } // katuseastme püstsein = katuse toon
            for (int pi = 0; pi < np; pi++)
            {
                int n = g[i], col = g[i + 1], fl = g[i + 2]; i += 3; pts.Clear();
                for (int k = 0; k < n; k++) { pts.Add(new Vector3(h.ocx + g[i] * .01f, baseY + (h.id == PRITS ? Mathf.Min(g[i + 1] * .01f, PTORN) : h.id == NIKO ? Mathf.Min(g[i + 1] * .01f, h.ocx + g[i] * .01f < -147 ? 18.6f : 11.2f) : g[i + 1] * .01f), h.ocz + g[i + 2] * .01f)); i += 3; }
                int akI = -1; if ((fl & 8) != 0) { akI = i; i += 1 + g[i] * 6; } // 30.11 aknad kaldfotolt
                if (ValjaPind(h.id, pts, baseY, (fl & 1) != 0)) continue; if (il != null && il.katusV) fl = il.kivi ? fl | 2 : fl & ~2;
                var nr = Newell(pts); if (nr.sqrMagnitude < 1e-6f) continue; foreach (var q in pts) top = Mathf.Max(top, q.y);
                if ((fl & 1) != 0)
                {   // katus: ortofoto värv valgel kivi- või plekikatusel
                    if (nr.y < 0) nr = -nr; var rc = C565(col); if (mk != null && mk.katusK != KC.Katus0) rc = mk.katusC; if (il != null && il.katusV) rc = il.katus;
                    PolyTiled(mb, pts, nr, (fl & 2) != 0 ? KC.KatusValge : KC.Krohv6, Lin(rc), far ? 0 : (fl & 2) != 0 ? 2.4f : 4);
                    if (!far && nr.y > .99f && !linnus) LameKatus(mb, pts, h);
                    if (!far && nr.y < .97f && !linnus) Raastas(mb, pts, nr, (fl & 2) != 0 ? KC.KatusValge : KC.Krohv6, Lin(rc), h.p);
                    continue;
                }
                var mid = Vector3.zero; foreach (var q in pts) mid += q; mid /= pts.Count; var flat = new Vector3(mid.x - cen.x, 0, mid.z - cen.z);
                nr.y = 0; nr.Normalize();
                { bool inF = InPoly(h.p, mid.x + nr.x * .7f, mid.z + nr.z * .7f), inB = InPoly(h.p, mid.x - nr.x * .7f, mid.z - nr.z * .7f); // 30.11 välja jalajälje järgi (L-kujul majal keskpunkt eksis)
                  if (inF && !inB) nr = -nr; else if (inF == inB && Vector3.Dot(nr, flat) < 0 && flat.sqrMagnitude > .5f) nr = -nr; }
                if (!far && fotoMB != null && h.ft != null && FotoSein(h, pts, mid, nr, baseY)) { if (h.id == 81897805) FotoSein(h, pts, mid, -nr, baseY); continue; } /* Thule koda: sisehoovi seinad mõlemalt poolt */ // 30.11 päris foto seinal (aknad, uksed, värv fotolt)
                { float lo = 1e9f, hi = -1e9f; foreach (var q in pts) { lo = Mathf.Min(lo, q.y); hi = Mathf.Max(hi, q.y); } if (lo > baseY + 2 && hi - lo < 1.3f && InPoly(h.p, mid.x + nr.x * .5f, mid.z + nr.z * .5f) && InPoly(h.p, mid.x - nr.x * .5f, mid.z - nr.z * .5f)) { PolyTiled(mb, pts, nr, KC.Krohv6, astC, 0); PolyTiled(mb, pts, -nr, KC.Krohv6, astC, 0); continue; } }
                if (h.id == PRITS) { float ph = 0; foreach (var q in pts) ph = Mathf.Max(ph, q.y - baseY); if (ph > 12) { if (Env.On("fotofass") || far) { PolyTiled(mb, pts, nr, wk, PVALGE, far ? 0 : tile); PolyTiled(mb, pts, -nr, wk, PVALGE, far ? 0 : tile); continue; } wc = PVALGE; } } // O-315: valge torn saab aknad (fotot pole)
                if (FotoFassaad(mb, h, pts, mid, nr, baseY, far)) continue; // O-322 apteegi maja ja Ferrum fotode järgi
                if (il != null) IlmeSein(h, pts, mid, baseY, st, ref wk, ref wc);
                PolyTiled(mb, pts, nr, wk, wc, far ? 0 : tile);
                if (!(InPoly(h.p, mid.x + nr.x * .7f, mid.z + nr.z * .7f) ^ InPoly(h.p, mid.x - nr.x * .7f, mid.z - nr.z * .7f))) PolyTiled(mb, pts, -nr, wk, wc, far ? 0 : tile); // suund ebakindel → kahepoolne (muidu must sein)
                if (far) continue;
                // seina alumine serv (maapinnal) ja räästa kõrgus → sokkel, aknad, karniis
                var dir = Vector3.Cross(Vector3.up, nr); float u0 = 1e9f, u1 = -1e9f, ymin = 1e9f; foreach (var q in pts) { float u = Vector3.Dot(q - mid, dir); u0 = Mathf.Min(u0, u); u1 = Mathf.Max(u1, u); ymin = Mathf.Min(ymin, q.y); }
                float L = u1 - u0; if (L < 1.2f) continue;
                float eave = 1e9f; foreach (var q in pts) if (q.y > ymin + .5f) eave = Mathf.Min(eave, q.y); if (eave > 1e8f) continue;
                float eA = ymin, eB = ymin; foreach (var q in pts) { float u = Vector3.Dot(q - mid, dir); if (u < u0 + .12f) eA = Mathf.Max(eA, q.y); if (u > u1 - .12f) eB = Mathf.Max(eB, q.y); } bool sirge = Mathf.Abs(eA - eB) < .6f && Mathf.Min(eA, eB) > ymin + .5f; // 03.12 nurkade päris kõrgus (viilukolmnurgal hõljusid lauad õhus)
                var A3 = mid + dir * u0; var B3 = mid + dir * u1; A3.y = B3.y = ymin;
                var a2 = new Vector2(A3.x, A3.z); var b2 = new Vector2(B3.x, B3.z); var o = nr * .05f; bool maas = ymin < baseY + .7f;
                if (maas && !linnus) mb.Quad(A3 + o, B3 + o, new Vector3(B3.x, Mathf.Max(Y + .55f, ymin + .4f), B3.z) + o, new Vector3(A3.x, Mathf.Max(Y + .55f, ymin + .4f), A3.z) + o, nr, st.k == PAAS ? KC.Kai : KC.Krohv6, st.k == PAAS ? SOKKEL : Lin(Mix(new Color32(150, 147, 141, 255), new Color32(116, 112, 108, 255), Hs(h.s, 67))), 3); // 02.12 sokkel krohv/betoon (samblane kivi oli kõigil ühesugune)
                if (sirge && maas && !linnus && L > 1.5f && eave - ymin > 2.4f && !Env.Hide("varjud316"))
                {   // O-316: seina alaosa tumeneb maa poole (niiskus, kontaktvari) ja räästa alla jääb vari – sein pole enam ühtlane paberileht
                    var r0 = KAtlas.Cell(KC.Krohv6); var uvc = new Vector2(r0.x + r0.width * .5f, r0.y + r0.height * .5f); var dk = Lighter(wc, .72f); var dk2 = Lighter(wc, .8f); var of = nr * .02f;
                    float y0 = Mathf.Max(ymin, Y + .55f), y1 = y0 + 1.1f, e0 = Mathf.Min(eA, eB), e1 = e0 - .9f;
                    void Riba(float ya, float yb, Color32 ca, Color32 cb) { int o2 = mb.v.Count; mb.VX(new Vector3(A3.x, ya, A3.z) + of, nr, uvc, ca); mb.VX(new Vector3(B3.x, ya, B3.z) + of, nr, uvc, ca); mb.VX(new Vector3(B3.x, yb, B3.z) + of, nr, uvc, cb); mb.VX(new Vector3(A3.x, yb, A3.z) + of, nr, uvc, cb); mb.TX(o2, o2 + 1, o2 + 2, nr); mb.TX(o2, o2 + 2, o2 + 3, nr); }
                    Riba(y0, y1, dk, wc); if (e1 > y1 + .5f) Riba(e1, e0, wc, dk2);
                }
                if (kivi && sirge && maas && !linnus && L > 3 && eave - ymin > 3 && !Env.Hide("sygavus316"))
                {   // O-316 (Ott 11.12: „näeb välja nagu paberist makett“): krohvimajal nurgapilastrid ja korrustevahelised vöökarniisid – sein saab reljeefi ja varjud
                    var tr = Mix(wc, new Color32(250, 248, 240, 255), .45f); float pw = Mathf.Min(.28f, L * .05f);
                    foreach (var E in new[] { A3 + dir * pw, B3 - dir * pw }) mb.OBox(E + nr * .05f, dir, pw, .08f, Mathf.Max(ymin, Y + .5f), Mathf.Min(eA, eB) - .02f, KC.Krohv6, tr, 4);
                    int fl2 = Mathf.Max(1, Mathf.FloorToInt((eave - ymin - .3f) / 3.0f)); float fh2 = (eave - ymin - .2f) / fl2; var mc = (A3 + B3) * .5f;
                    for (int f = 1; f < fl2; f++) { float yb = ymin + .1f + f * fh2 - .18f; mb.OBox(mc + nr * .04f, dir, L * .5f, .07f, yb - .07f, yb + .07f, KC.Krohv6, tr, 4); }
                }
                if (kivi && sirge && eave - ymin > 3 && L > 1.5f) { var c0 = nr * .14f; float ch = Mathf.Min(.4f, (eave - ymin) * .07f); mb.Quad(new Vector3(A3.x, eave - ch, A3.z) + c0, new Vector3(B3.x, eave - ch, B3.z) + c0, new Vector3(B3.x, eave, B3.z) + c0, new Vector3(A3.x, eave, A3.z) + c0, nr, KC.Krohv6, hele); mb.Quad(new Vector3(A3.x, eave - ch, A3.z), new Vector3(B3.x, eave - ch, B3.z), new Vector3(B3.x, eave - ch, B3.z) + c0, new Vector3(A3.x, eave - ch, A3.z) + c0, Vector3.down, KC.Krohv6, hele); }
                if (!maas && !linnus && ymin > baseY + 2.4f && L < 5 && !Vaike(h))
                {   // 02.12 vintskapi ja katuseakna esisein: aken, kui seinas on selle jaoks sümmeetriline ruum (külgseinad on kolmnurgad)
                    float yx = 0, us = 0; var pu = new Vector2[pts.Count]; for (int q = 0; q < pts.Count; q++) { pu[q] = new Vector2(Vector3.Dot(pts[q] - mid, dir), pts[q].y - ymin); yx = Mathf.Max(yx, pu[q].y); us += pu[q].x; }
                    var xo = mid + nr * .9f; var hx = HouseAt(xo.x, xo.z);
                    if (yx > 1.1f && yx < 4 && Mathf.Abs(us / pts.Count - (u0 + u1) * .5f) < .13f * L && (hx == null || hx == h))
                    {
                        float uc = (u0 + u1) * .5f, vh = 0, vw = 0, yb = .3f; foreach (float tw in new[] { 1.1f, .85f, .62f }) { foreach (float th in new[] { 1.25f, 1f, .75f }) if (InPoly(pu, uc - tw * .5f - .12f, yb) && InPoly(pu, uc + tw * .5f + .12f, yb) && InPoly(pu, uc - tw * .5f - .12f, yb + th + .1f) && InPoly(pu, uc + tw * .5f + .12f, yb + th + .1f)) { vw = tw; vh = th; break; } if (vw > 0) break; }
                        if (vw > 0) Aken(mb, h, st.k, new Vector3(mid.x, ymin + yb, mid.z) + dir * uc + nr * .09f, dir, nr, vw, vh, RaamV(h, st.k, wc), pi);
                    }
                }
                if ((maas || h.id == BUSSIJ || h.id == GYM) && ErilineAken(mb, h, A3, dir, nr, L, ymin, eave, h.s + pi * 31)) { }
                else if (akI >= 0 && maas) FotoAknad(mb, h, g, akI, nr, dir, mid, baseY, st.k, wc, (fl & 4) != 0 && h.tanav < 30, A3, B3, eave);
                else if (maas && st.k != KUUR && !Vaike(h) && !linnus) { akSyg = InPoly(h.p, mid.x + nr.x * .7f, mid.z + nr.z * .7f) ^ InPoly(h.p, mid.x - nr.x * .7f, mid.z - nr.z * .7f); /* O-316: sisesein / ebakindel suund → raamid hõljusid õues */ Aknad(mb, h, a2, b2, nr, L, (fl & 4) != 0 ? h.uks : -999, ymin, eave - ymin, h.s + pi * 31, st.k, wc); akSyg = false; }
                if ((wk == KC.LaudValge || wk == KC.Puit) && L > 1.5f && maas && (il == null || !il.tellis) && !Moodne(h.id))
                {   // laudismaja: nurgalauad + piirdelaud räästa all (maja raami tooni)
                    var rc2 = RaamV(h, st.k, wc); var oo = nr * .035f; float yb = Mathf.Max(ymin, Y + .5f);
                    mb.Quad(new Vector3(A3.x, yb, A3.z) + oo, new Vector3(A3.x, yb, A3.z) + dir * .16f + oo, new Vector3(A3.x, eA, A3.z) + dir * .16f + oo, new Vector3(A3.x, eA, A3.z) + oo, nr, KC.Krohv6, rc2);
                    mb.Quad(new Vector3(B3.x, yb, B3.z) - dir * .16f + oo, new Vector3(B3.x, yb, B3.z) + oo, new Vector3(B3.x, eB, B3.z) + oo, new Vector3(B3.x, eB, B3.z) - dir * .16f + oo, nr, KC.Krohv6, rc2);
                    if (sirge) mb.Quad(new Vector3(A3.x, eave - .24f, A3.z) + oo, new Vector3(B3.x, eave - .24f, B3.z) + oo, new Vector3(B3.x, eave, B3.z) + oo, new Vector3(A3.x, eave, A3.z) + oo, nr, KC.Krohv6, rc2);
                }
            }
            h.eave = baseY + (h.gh > 0 ? h.gh * .7f : h.h); h.top = Mathf.Max(top, baseY + 2) + .3f;
            if (il != null) MaamarkLisa(mb, h, baseY, far); if (h.id == RAAMAT) RaamatuRaastas(mb, baseY);
            if (h.id == NIKO) { NikolaiTornid(mb, baseY, far); h.top = Mathf.Max(h.top, baseY + 26); }
            if (!far && h.id == PRITS) { PritsuTorn(mb, baseY); h.top = Mathf.Max(h.top, baseY + 20); }
            if (!far && h.id == KALEV) { KaleviRodu(mb, baseY); FotoKorsten(mb, h, baseY, -12.66f, -37.7f, VALGE); FotoKorsten(mb, h, baseY, -20.36f, -49.5f, VALGE); }
            if (!far && h.id == LUMINOR)
            {
                Silmaken(mb, h, baseY, new Vector3(-47.6f, 0, -35.4f), new Vector3(.372f, 0, -.928f)); // O-325: kaarega katuseaken lõunaküljel   // Luminori maja: kaks telliskorstnat harjal, seitse kaarset silmakatuseakent (Rene Mitt 9957)
                var te = new Color32(168, 100, 78, 255); FotoKorsten(mb, h, baseY, -47.76f, -25.11f, te); FotoKorsten(mb, h, baseY, -54.53f, -9.45f, te);
                foreach (var s in new[] { .12f, .21f, .34f, .55f, .67f, .8f, .92f }) Silmaken(mb, h, baseY, Vector3.Lerp(new Vector3(-53.3f, 0, -5.2f), new Vector3(-42f, 0, -33.1f), s), new Vector3(.927f, 0, .373f));
            }
            if (!far && h.id == ROOSA) { var te = new Color32(184, 138, 108, 255); FotoKorsten(mb, h, baseY, -52.88f, 29.98f, te); FotoKorsten(mb, h, baseY, -43.03f, 34.79f, te); }
            if (!far && h.id == RAEKODA) RaeTrepp(mb, baseY);
            if (!far && h.id == TOLLI2) { var kk = new Color32(196, 190, 178, 255); FotoKorsten(mb, h, baseY, -321.5f, -251.5f, kk); FotoKorsten(mb, h, baseY, -319.7f, -262, kk); FotoKorsten(mb, h, baseY, -314, -266.3f, kk); } // 03.12 kaldfotolt
            if (!far && h.id == LOSSI25) { var kk = new Color32(176, 152, 132, 255); FotoKorsten(mb, h, baseY, -226.5f, -387.5f, kk); FotoKorsten(mb, h, baseY, -221, -381.3f, kk); FotoKorsten(mb, h, baseY, -217.1f, -375.3f, kk); }
            if (!far && h.id == 55083839)
            {   // 02.12 Lossi 2 kaldfotolt: viis plekist kaarjat katuseakent tänava pool, räästal astmeline valge petik
                var A2 = new Vector3(-77.97f, 0, -117.3f); var d2 = new Vector3(.468f, 0, .884f); var n2 = new Vector3(.884f, 0, -.468f); Color32 va = Lin(new Color32(226, 224, 218, 255)), or2 = Lin(new Color32(214, 160, 116, 255));
                foreach (var x in new[] { 8.3f, 11.1f, 15f, 18.8f, 21.4f }) Silmaken(mb, h, baseY, A2 + d2 * x - n2 * 3f, n2, true);
                foreach (var (x, w, t) in new[] { (14.4f, 3.5f, .62f), (14.4f, 1.75f, 1.05f), (14.4f, .5f, 1.5f) }) { mb.OBox(A2 + d2 * x - n2 * .05f, d2, w, .16f, baseY + 8.7f, baseY + 8.75f + t, KC.Krohv6, va); }
                mb.OBox(A2 + d2 * 14.4f + n2 * .14f, d2, 1.5f, .02f, baseY + 8.85f, baseY + 9.5f, KC.Krohv6, or2); mb.OBox(A2 + d2 * 14.4f, d2, 3.62f, .22f, baseY + 8.62f, baseY + 8.78f, KC.Krohv6, va);
            }
            if (!far && h.id == ROOSA) { RoosaTorn(mb, baseY); h.top = Mathf.Max(h.top, baseY + 14.5f); }
            if (!far && h.id == ALLMANN) { KellatornAllmann(mb, baseY); h.top = Mathf.Max(h.top, baseY + 11.5f); }
            if (!far && !Vaike(h) && st.k != KORTER && mk == null && !linnus && (il == null || il.k == PUU && h.id != METO && !Moodne(h.id) && h.id != PUKK && h.id != SA39) && h.id != TOLLI2 && h.id != LOSSI25 && Hs(h.s, 47) < .8f)
            {   // korsten harja lähedal (LOD2-s pole): kõrgeim katusepunkt, veidi harjast eemal
                Vector3 hi = Vector3.zero; float hy = -1e9f; int ii = 1; for (int pi = 0; pi < np; pi++) { int n = g[ii], fl = g[ii + 2]; ii += 3; for (int k = 0; k < n; k++) { if ((fl & 1) != 0 && g[ii + 1] * .01f > hy) { hy = g[ii + 1] * .01f; hi = new Vector3(h.ocx + g[ii] * .01f, baseY + hy, h.ocz + g[ii + 2] * .01f); } ii += 3; } if ((fl & 8) != 0) ii += 1 + g[ii] * 6; }
                if (hy > 2.5f) { var c0 = Vector3.Lerp(hi, new Vector3(h.ocx, hi.y, h.ocz), .3f + .4f * Hs(h.s, 48)); float yb = HRoof(h, baseY, c0.x, c0.z); if (yb > baseY + 1) Korsten(mb, new Vector3(c0.x, 0, c0.z), yb - .3f, Mathf.Max(yb + .9f, hi.y + .7f), h.s); }
            }
        }
        /// 02.12 Kauba 1 (Allmanni maja) kellatorn fotode järgi (Commons 2026): LOD2-s ainult punane alus kuni 6,4 m → kollane kellakoda 4 kellaga, punane kaarjas kiiver, hõbedane tipp
        const long ALLMANN = 60012117;
        void KellatornAllmann(MB mb, float baseY)
        {
            var c = new Vector3(-88.3f, 0, -48.7f); var f = new Vector3(-.981f, 0, -.191f); var sd = new Vector3(-f.z, 0, f.x); float y0 = baseY + 6.3f;
            Color32 kol = Lin(new Color32(214, 182, 112, 255)), pun = Lin(new Color32(150, 44, 40, 255)), val = Lin(new Color32(240, 240, 234, 255)), tum = new Color32(20, 20, 22, 255), hob = Lin(new Color32(205, 205, 200, 255));
            mb.OBox(c, f, .95f, .95f, y0, y0 + 2.0f, KC.Krohv6, kol);                         // kellakoda
            mb.OBox(c, f, 1.08f, 1.08f, y0 + 1.95f, y0 + 2.12f, KC.Krohv6, val);               // karniis
            foreach (var nn in new[] { f, -f, sd, -sd })
            {
                var w = Vector3.Cross(Vector3.up, nn); var p = c + nn * .97f;
                mb.OBox(p, nn, .03f, .5f, y0 + .5f, y0 + 1.5f, KC.Krohv6, val);                 // kellaplaat
                mb.OBox(p + nn * .04f, nn, .02f, .04f, y0 + 1.0f, y0 + 1.38f, KC.Krohv6, tum);  // minutiosuti
                mb.OBox(p + nn * .04f + w * .12f, w, .14f, .03f, y0 + .97f, y0 + 1.03f, KC.Krohv6, tum); // tunniosuti
                mb.OBox(p + w * .78f, nn, .06f, .1f, y0, y0 + 2.0f, KC.Krohv6, val);           // nurgapilastrid
            }
            // kiiver: kahekordselt kalduv punane püramiid (alt laiem, ülal järsk)
            float yk = y0 + 2.12f; float[] r = { 1.25f, .62f, .12f }; float[] yy = { yk, yk + .55f, yk + 1.55f };
            for (int t = 0; t < 2; t++)
                foreach (var nn in new[] { f, -f, sd, -sd })
                {
                    var w = Vector3.Cross(Vector3.up, nn);
                    Vector3 a0 = c + nn * r[t] - w * r[t] + Vector3.up * yy[t], b0 = c + nn * r[t] + w * r[t] + Vector3.up * yy[t], a1 = c + nn * r[t + 1] - w * r[t + 1] + Vector3.up * yy[t + 1], b1 = c + nn * r[t + 1] + w * r[t + 1] + Vector3.up * yy[t + 1];
                    var nr = Vector3.Cross(b0 - a0, a1 - a0).normalized; if (Vector3.Dot(nr, nn) < 0) nr = -nr;
                    mb.Tri(a0, b0, b1, nr, KC.Krohv6, pun); mb.Tri(a0, b1, a1, nr, KC.Krohv6, pun); mb.Tri(b1, b0, a0, nr, KC.Krohv6, pun); mb.Tri(a1, b1, a0, nr, KC.Krohv6, pun); // mõlemad keerdumissuunad
                }
            mb.Cyl(c + Vector3.up * yy[2], .09f, .5f, 6, KC.Metall, hob); mb.Ball(c + Vector3.up * (yy[2] + .75f), new Vector3(.24f, .38f, .24f), 8, KC.Metall, hob);
            mb.Cyl(c + Vector3.up * (yy[2] + 1.1f), .03f, 1.3f, 4, KC.Metall, tum); mb.OBox(c + Vector3.up * 0 + f * .25f, f, .3f, .015f, yy[2] + 1.9f, yy[2] + 2.1f, KC.Metall, tum); // tuulelipp
        }
        /// 02.12 Kalevi maja eenduv kivikaarestik rõduga fotolt (Commons 008)
        const long TOLLI2 = 715060604, LOSSI25 = 51493728; // seinad joonistatud Commonsi fotode järgi
        const long KALEV = 50840709;
        void KaleviRodu(MB mb, float baseY)
        {   // O-325: kolme kaarega hall kivist portikus ja rõdu (panoraamfoto 2024-08)
            var a = new Vector3(-10.5f, 0, -21.5f); var u = new Vector3(-.485f, 0, -.8745f); var n = new Vector3(-.8745f, 0, .485f); float s0 = 22.2f, s1 = 29.7f, sg = 1.7f, y = baseY; Color32 ki = Lin(new Color32(190, 187, 178, 255)), vuuk = Lin(new Color32(138, 135, 128, 255)), m = MUST_METALL;
            Vector3 P(float s_, float h_, float off) => a + u * s_ + n * off + Vector3.up * (y + h_);
            foreach (var (p0, p1) in new[] { (22.2f, 23.1f), (24.5f, 25.2f), (26.7f, 27.3f), (28.8f, 29.7f) })
            {
                mb.OBox(a + u * ((p0 + p1) * .5f) + n * (sg - .25f), u, (p1 - p0) * .5f, .25f, y, y + 2.7f, KC.Krohv6, ki, 2);
                for (float h_ = .45f; h_ < 2.6f; h_ += .45f) mb.Quad(P(p0, h_, sg + .006f), P(p1, h_, sg + .006f), P(p1, h_ + .035f, sg + .006f), P(p0, h_ + .035f, sg + .006f), n, KC.Krohv6, vuuk);
            }
            foreach (var (k0, k1) in new[] { (23.1f, 24.5f), (25.2f, 26.7f), (27.3f, 28.8f) })
            {
                float c_ = (k0 + k1) * .5f, r = (k1 - k0) * .5f;
                for (int i = 0; i < 10; i++)
                {
                    float x0 = k0 + (k1 - k0) * i / 10f, x1 = k0 + (k1 - k0) * (i + 1) / 10f;
                    float h0 = 1.9f + Mathf.Sqrt(Mathf.Max(0, r * r - (x0 - c_) * (x0 - c_))) * .9f, h1 = 1.9f + Mathf.Sqrt(Mathf.Max(0, r * r - (x1 - c_) * (x1 - c_))) * .9f;
                    mb.Quad(P(x0, h0, sg), P(x1, h1, sg), P(x1, 2.7f, sg), P(x0, 2.7f, sg), n, KC.Krohv6, ki);
                    mb.Quad(P(x0, h0, sg - .5f), P(x1, h1, sg - .5f), P(x1, h1, sg), P(x0, h0, sg), Vector3.down, KC.Krohv6, vuuk);
                    mb.Quad(P(x0, h0, sg + .006f), P(x1, h1, sg + .006f), P(x1, h1 + .05f, sg + .006f), P(x0, h0 + .05f, sg + .006f), n, KC.Krohv6, vuuk);
                }
            }
            var c = a + u * ((s0 + s1) * .5f) + n * (sg * .5f); float L = (s1 - s0) * .5f;
            mb.OBox(c, u, L + .12f, sg * .5f + .12f, y + 2.7f, y + 2.95f, KC.Krohv6, ki);
            foreach (var e in new[] { s0 + .12f, s1 - .12f }) mb.OBox(a + u * e + n * (sg * .5f), u, .12f, sg * .5f, y + 2.2f, y + 2.7f, KC.Krohv6, ki, 2);
            foreach (var h_ in new[] { 3.05f, 3.85f }) { mb.OBox(c + n * (sg * .5f), u, L, .02f, y + h_, y + h_ + .05f, KC.Krohv6, m); foreach (var e in new[] { s0, s1 }) mb.OBox(a + u * e + n * (sg * .5f), n, sg * .5f, .02f, y + h_, y + h_ + .05f, KC.Krohv6, m); }
            for (int i = 0; i <= 30; i++) mb.OBox(a + u * Mathf.Lerp(s0, s1, i / 30f) + n * sg, u, i % 10 == 0 ? .05f : .014f, i % 10 == 0 ? .05f : .014f, y + 2.95f, y + (i % 10 == 0 ? 4.1f : 3.88f), KC.Krohv6, m);
        }
        /// 02.12 roosa nurgamaja ümar nurgatorn kellukakupliga Rene Mitti fotolt 9961
        const long ROOSA = 54509174;
        void RoosaTorn(MB mb, float baseY)
        {
            var c = new Vector3(-55.62f, 0, 24.4f); float y = baseY + 9.3f; mb.Cyl(c + Vector3.up * y, 1.42f, 1.15f, 12, KC.Krohv6, Lin(new Color32(206, 190, 182, 255)));
            float[] R = { 1.9f, 1.62f, 1.42f, 1.3f, 1.12f, .8f, .74f, .78f, .62f, .34f, .04f }, Hh = { 0, .25f, .7f, 1.3f, 1.8f, 2.2f, 2.3f, 2.65f, 3.0f, 3.22f, 3.3f }; var kat = Lin(new Color32(146, 80, 64, 255)); const int S = 14; y += 1.15f;
            for (int j = 0; j + 1 < R.Length; j++) for (int i = 0; i < S; i++)
                {
                    float a0 = i * Mathf.PI * 2 / S, a1 = (i + 1) * Mathf.PI * 2 / S; var u0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var u1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)); var um = (u0 + u1).normalized;
                    var nr = (um * (Hh[j + 1] - Hh[j]) + Vector3.up * (R[j] - R[j + 1])).normalized; mb.Quad(c + u0 * R[j] + Vector3.up * (y + Hh[j]), c + u1 * R[j] + Vector3.up * (y + Hh[j]), c + u1 * R[j + 1] + Vector3.up * (y + Hh[j + 1]), c + u0 * R[j + 1] + Vector3.up * (y + Hh[j + 1]), nr, KC.Krohv6, kat);
                }
            mb.Cyl(c + Vector3.up * y, 1.9f, .03f, S, KC.Krohv6, kat); mb.Cyl(c + Vector3.up * (y + 3.25f), .03f, 1.5f, 4, KC.Metall, VMUST);
        }
        const long LUMINOR = 9007729982, RAEKODA = 50773812;
        void FotoKorsten(MB mb, Hoone h, float baseY, float x, float z, Color32 col)
        {
            float yb = HRoof(h, baseY, x, z); if (yb < baseY + 3) yb = baseY + h.gh; var c = new Vector3(x, 0, z); var f = new Vector3(.9f, 0, .436f); col = Lin(col);
            mb.OBox(c, f, .48f, .42f, yb - .8f, yb + 1.45f, KC.Krohv6, col); mb.OBox(c, f, .58f, .52f, yb + 1.25f, yb + 1.42f, KC.Krohv6, col); mb.OBox(c, f, .52f, .46f, yb + 1.45f, yb + 1.62f, KC.Krohv6, new Color32(60, 58, 56, 255));
        }
        /// kaarega silmakatuseaken: valge poolringaken + katusekivist kaar, mis jookseb katusesse tagasi (n = välja tänava poole)
        void Silmaken(MB mb, Hoone h, float baseY, Vector3 q, Vector3 n, bool plekk = false)
        {
            float y = HRoof(h, baseY, q.x, q.z); if (y < baseY + 3) return; var c = new Vector3(q.x, y - .12f, q.z) + n * .25f; var u = new Vector3(-n.z, 0, n.x); var kat = Lin(plekk ? new Color32(168, 176, 188, 255) : new Color32(190, 88, 62, 255)); const int S = 8; const float R = .62f, HH = .62f, D = 1.5f;
            for (int i = 0; i < S; i++)
            {
                float a0 = Mathf.PI * i / S, a1 = Mathf.PI * (i + 1) / S; var p0 = u * Mathf.Cos(a0) * R + Vector3.up * Mathf.Sin(a0) * HH; var p1 = u * Mathf.Cos(a1) * R + Vector3.up * Mathf.Sin(a1) * HH;
                mb.Tri(c, c + p0, c + p1, n, KC.Krohv6, i == 0 || i == S - 1 ? VALGE : new Color32(70, 84, 96, 255)); var o0 = p0 * 1.3f; var o1 = p1 * 1.3f; var e = n * .04f; mb.Quad(c + p0 * .9f + e, c + p1 * .9f + e, c + p1 * 1.06f + e, c + p0 * 1.06f + e, n, KC.Krohv6, VALGE);
                mb.Quad(c + p0 + e, c + p1 + e, c + o1 + e, c + o0 + e, n, KC.Krohv6, kat); var nr = (p0 + p1).normalized; mb.Quad(c + o0 + e, c + o1 + e, c + o1 - n * D * 1.1f, c + o0 - n * D * 1.1f, nr, KC.Krohv6, kat);
            }
            foreach (var s in new[] { -.2f, .2f }) mb.OBox(c + u * s + n * .05f, u, .02f, .015f, c.y, c.y + .52f, KC.Krohv6, VALGE);
        }
        /// raekoja portaali ees: kolm paeastet ja kaks kivist põskmüüri lamavate lõvidega (Commons 001 + Rene Mitt 9965)
        void RaeTrepp(MB mb, float baseY)
        {
            var a = new Vector3(-15.19f, 0, -7.07f); var e = new Vector3(.6028f, 0, .7979f); var n = new Vector3(-.7979f, 0, .6028f); var c = a + e * 16.5f; float y = baseY; var ki = Lin(new Color32(138, 132, 118, 255)); var kt = Lin(new Color32(176, 170, 154, 255));
            if (!Env.On("fotofass") && !Env.Hide("portaal315"))
            {   // O-315: barokkportaal (fotofassaadi asemel): tume tammeuks, kivist pilastrid, karniis ja vapikilp
                float y0 = y + .51f, y1 = y0 + 2.9f; var up = Vector3.up; var d0 = new Vector3(c.x, y0, c.z) + n * .05f;
                mb.Quad(d0 - e * .82f, d0 + e * .82f, d0 + e * .82f + up * 2.9f, d0 - e * .82f + up * 2.9f, n, KC.Uks, new Color32(74, 52, 36, 255));
                foreach (var s in new[] { -1f, 1f }) mb.OBox(c + e * s * 1.12f + n * .1f, e, .22f, .14f, y0, y1 + .2f, KC.Kai, kt, 2);
                mb.OBox(c + n * .16f, e, 1.55f, .2f, y1 + .2f, y1 + .55f, KC.Kai, kt, 2); mb.OBox(c + n * .2f, e, 1.7f, .24f, y1 + .55f, y1 + .68f, KC.Kai, ki, 2);
                mb.OBox(c + n * .12f, e, .55f, .1f, y1 + .68f, y1 + 1.45f, KC.Kai, kt, 2); mb.Ball(new Vector3(c.x, y1 + 1.05f, c.z) + n * .24f, new Vector3(.36f, .4f, .1f), 7, KC.Krohv6, Lin(new Color32(168, 140, 70, 255)));
            }
            for (int i = 0; i < 3; i++) mb.OBox(c + n * (.95f + (2 - i) * .18f), e, 1.75f, .95f + (2 - i) * .18f, y - .1f, y + .17f * (i + 1), KC.Kai, i % 2 == 0 ? ki : kt, 2);
            foreach (var s in new[] { -1f, 1f })
            {
                var m = c + e * s * 2.1f + n * 1.35f; mb.OBox(m, n, 1.35f, .34f, y - .1f, y + 1.05f, KC.Kai, kt, 2); mb.OBox(m, n, 1.4f, .4f, y + 1.05f, y + 1.17f, KC.Krohv6, ki); mb.Cyl(m + n * 1.3f + Vector3.up * (y - .1f), .42f, 1.27f, 8, KC.Kai, kt);
                var l = m + n * .35f + Vector3.up * (y + 1.4f); mb.OBox(l, n, .55f, .17f, y + 1.17f, y + 1.55f, KC.Kai, ki, 2); mb.Ball(l - n * .4f, new Vector3(.26f, .24f, .26f), 7, KC.Krohv6, ki); mb.Ball(l + n * .46f + Vector3.up * .3f, new Vector3(.21f, .24f, .21f), 7, KC.Krohv6, ki);
                mb.Ball(l + n * .64f + Vector3.up * .2f, new Vector3(.13f, .12f, .13f), 6, KC.Krohv6, kt); foreach (var q in new[] { -1f, 1f }) mb.OBox(l + n * .55f + e * q * .17f, n, .3f, .07f, y + 1.17f, y + 1.29f, KC.Krohv6, ki);
            }
        }
        /// 02.12 pritsumaja torni ots fotolt (Commons 006): valge karniis, sakid, punane puidust kellatorn püramiidkatusega
        const long NIKO = 50841242;
        /// pöördkeha profiiliga (r, y) alt üles; n = 4 → kandiline kuppel
        static void Pook(MB mb, Vector3 c, float[] ry, int n, float a0, KC k, Color32 col)
        {
            for (int q = 0; q + 3 < ry.Length; q += 2) for (int i = 0; i < n; i++)
                {
                    float a = a0 + i * Mathf.PI * 2 / n, b = a0 + (i + 1) * Mathf.PI * 2 / n; Vector3 P(float t, int z) { return c + new Vector3(Mathf.Cos(t) * ry[z], ry[z + 1], Mathf.Sin(t) * ry[z]); }
                    float m = (a + b) * .5f, dr = ry[q + 2] - ry[q], dy = ry[q + 3] - ry[q + 1]; var nr = new Vector3(Mathf.Cos(m) * dy, -dr, Mathf.Sin(m) * dy).normalized; if (nr.sqrMagnitude < .5f) nr = Vector3.up; mb.Quad(P(a, q), P(b, q), P(b, q + 2), P(a, q + 2), nr, k, col);
                }
        }
        /// 02.12 Nikolai kirik kaldfotolt: kandiline kellatorn kumera tumeda katusega ja ümar trummel sibulkupliga, mõlemal valge latern ja kullatud rist (LOD2 kuplid olid viltused killud)
        void NikolaiTornid(MB mb, float g, bool far)
        {
            var tume = Lin(new Color32(80, 72, 74, 255)); var va = Lin(new Color32(214, 212, 204, 255)); var kuld = new Color32(212, 175, 80, 255); int n = far ? 8 : 16; float d45 = Mathf.PI / 4 + .06f;
            var a = new Vector3(-152.3f, g, -191.9f); Pook(mb, a, new[] { 4.15f, 18.35f, 4.3f, 18.55f, 4.3f, 18.75f, 4.05f, 18.8f }, 4, d45, KC.Krohv6, va);
            Pook(mb, a, new[] { 4.2f, 18.75f, 4.05f, 19.8f, 3.5f, 21f, 2.5f, 21.9f, 1.2f, 22.4f, .9f, 22.5f }, 4, d45, KC.Krohv6, tume); Latern(mb, a + Vector3.up * 22.4f, va, tume, kuld, n);
            var b = new Vector3(-138.8f, g, -191f); Pook(mb, b, new[] { 2.2f, 9f, 2.2f, 16.2f, 2.4f, 16.4f, 2.4f, 16.7f, 2.1f, 16.8f }, n, 0, KC.Krohv6, va);
            Pook(mb, b, new[] { 2.3f, 16.7f, 2.62f, 17.5f, 2.6f, 18.4f, 2.2f, 19.4f, 1.4f, 20.2f, .7f, 20.7f, .55f, 20.9f }, n, 0, KC.Krohv6, tume); Latern(mb, b + Vector3.up * 20.8f, va, tume, kuld, n);
            if (far) return; var ak = new Color32(30, 34, 42, 255);
            for (int i = 0; i < 4; i++) { float t = .06f + i * Mathf.PI / 2; var f = new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)); var u = new Vector3(-f.z, 0, f.x); mb.OBox(b + f * 2.17f, u, .42f, .06f, g + 12.2f, g + 14.8f, KC.Krohv6, ak); mb.OBox(b + f * 2.2f, u, .03f, .06f, g + 12.2f, g + 14.8f, KC.Krohv6, va); }
        }
        static void Latern(MB mb, Vector3 c, Color32 va, Color32 tume, Color32 kuld, int n)
        {
            Pook(mb, c, new[] { .5f, 0f, .5f, 1.1f, .62f, 1.2f }, n / 2, 0, KC.Krohv6, va); Pook(mb, c, new[] { .6f, 1.15f, .74f, 1.5f, .62f, 1.95f, .25f, 2.35f, .04f, 2.7f }, n / 2, 0, KC.Krohv6, tume);
            mb.OBox(c, Vector3.right, .04f, .04f, c.y + 2.6f, c.y + 4.1f, KC.Krohv6, kuld); mb.OBox(c, Vector3.right, .42f, .04f, c.y + 3.5f, c.y + 3.6f, KC.Krohv6, kuld); mb.OBox(c, Vector3.right, .2f, .04f, c.y + 3.78f, c.y + 3.86f, KC.Krohv6, kuld);
        }
        const long PRITS = 303729551; const float PTORN = 15.9f; static readonly Color32 PVALGE = new Color32(158, 157, 152, 255);
        void PritsuTorn(MB mb, float baseY)
        {
            var c = new Vector3(18.65f, 0, 16.45f); var f = new Vector3(.579f, 0, .815f); var w = new Vector3(-f.z, 0, f.x); float y = baseY + PTORN; Color32 pun = Lin(new Color32(112, 38, 36, 255)), kat = Lin(new Color32(96, 40, 38, 255));
            mb.OBox(c, f, 2.55f, 2.05f, y - .35f, y + .02f, KC.Krohv6, PVALGE);
            foreach (var a in new[] { -1f, 0f, 1f }) foreach (var b in new[] { -1f, 1f }) mb.OBox(c + f * a * 2.0f + w * b * 1.55f, f, .42f, .3f, y, y + 1.15f, KC.Krohv6, PVALGE);
            foreach (var a in new[] { -1f, 1f }) mb.OBox(c + f * a * 2.1f, f, .3f, .4f, y, y + 1.15f, KC.Krohv6, PVALGE);
            foreach (var a in new[] { -1f, 1f }) foreach (var b in new[] { -1f, 1f }) mb.OBox(c + f * a * .8f + w * b * .8f, f, .12f, .12f, y, y + 2.7f, KC.Krohv6, pun);
            mb.OBox(c, f, .95f, .95f, y + 2.45f, y + 2.75f, KC.Krohv6, pun);
            Vector3 ti = c + Vector3.up * (y + 3.55f); var nu = new[] { f + w, w - f, -f - w, f - w };
            for (int t = 0; t < 4; t++) { var p0 = c + nu[t] * 1.25f + Vector3.up * (y + 2.7f); var p1 = c + nu[(t + 1) % 4] * 1.25f + Vector3.up * (y + 2.7f); var nr = Vector3.Cross(p1 - p0, ti - p0).normalized; if (nr.y < 0) nr = -nr; mb.Tri(p0, p1, ti, nr, KC.Krohv6, kat); mb.Tri(p1, p0, ti, nr, KC.Krohv6, kat); }
            mb.Quad(c + nu[0] * 1.25f + Vector3.up * (y + 2.7f), c + nu[1] * 1.25f + Vector3.up * (y + 2.7f), c + nu[2] * 1.25f + Vector3.up * (y + 2.7f), c + nu[3] * 1.25f + Vector3.up * (y + 2.7f), Vector3.down, KC.Krohv6, kat);
            mb.Cyl(ti, .025f, 2.2f, 4, KC.Metall, MUST_METALL);
        }
        /// katuse kõrgus punktis (LOD2 katusepindadelt, kiirtest ülalt)
        float HRoof(Hoone h, float baseY, float x, float z)
        {
            var g = h.g; int np = g[0], i = 1; float best = -1e9f; var pts = new List<Vector3>();
            for (int pi = 0; pi < np; pi++)
            {
                int n = g[i], fl = g[i + 2]; i += 3; pts.Clear(); for (int k = 0; k < n; k++) { pts.Add(new Vector3(h.ocx + g[i] * .01f, baseY + g[i + 1] * .01f, h.ocz + g[i + 2] * .01f)); i += 3; }
                if ((fl & 8) != 0) i += 1 + g[i] * 6;
                if ((fl & 1) == 0) continue; var p2 = new Vector2[n]; for (int k = 0; k < n; k++) p2[k] = new Vector2(pts[k].x, pts[k].z); if (!InPoly(p2, x, z)) continue;
                var nr = Newell(pts); if (Mathf.Abs(nr.y) < .05f) continue; float y = pts[0].y - (nr.x * (x - pts[0].x) + nr.z * (z - pts[0].z)) / nr.y; best = Mathf.Max(best, y);
            }
            return best;
        }
        // ---------- 30.11 fotofassaadid: sirgestatud kaldfoto (Resources/Kures/fassaad.bytes = png 2048²), ft = [mx, mz, Ax, Az, dx, dz, v0, v1, rx, ry, rw, rh] ----------
        MB fotoMB; static Material fotoMat; static int fotoMiss, fotoHit; const float FPPM = 8f; static float fah = 2048f, FAW = 4096f; static float FAH { get { if (fotoMat == null) FotoMat(); return fah; } }
        bool FotoSein(Hoone h, List<Vector3> pts, Vector3 mid, Vector3 nr, float baseY)
        {
            float[] f = null; float bd = .6f; foreach (var q in h.ft) { float d = Mathf.Sqrt((q[0] - mid.x) * (q[0] - mid.x) + (q[1] - mid.z) * (q[1] - mid.z)); if (d < bd) { bd = d; f = q; } }
            if (f == null) return false;
            var A = new Vector2(f[2], f[3]); var dd = new Vector2(f[4], f[5]); int n = pts.Count; var p2 = new Vector2[n]; int o = fotoMB.v.Count;
            for (int k = 0; k < n; k++)
            {
                var p = pts[k]; float u = Vector2.Dot(new Vector2(p.x, p.z) - A, dd), v = p.y - baseY; p2[k] = new Vector2(u, v);
                float ppm = f.Length > 12 ? f[12] : FPPM; // 02.12 Commonsi fotodel 16 px/m
                float px = f[8] + Mathf.Clamp(u * ppm, 0, f[10]), py = f[9] + Mathf.Clamp((f[7] - v) * ppm, 0, f[11]);
                fotoMB.VX(p + nr * .01f, nr, new Vector2(px / FAW, 1 - py / FAH), VALGE);
            }
            if (Area(p2) < 0) { var ix0 = Ear(Rev(p2)); for (int t = 0; t + 2 < ix0.Count; t += 3) fotoMB.TX(o + n - 1 - ix0[t], o + n - 1 - ix0[t + 1], o + n - 1 - ix0[t + 2], nr); }
            else { var ix = Ear(p2); for (int t = 0; t + 2 < ix.Count; t += 3) fotoMB.TX(o + ix[t], o + ix[t + 1], o + ix[t + 2], nr); }
            FotoAknad(f, pts, p2, nr, baseY); return true;
        }
        /// 05.12 (Ott: „fotofassaadidel võiksid ka aknad särada“): fassaad_aknad.json = fassaaditekstuurilt leitud klaasipinnad px-des (kures_tool/fas_aknad.py) → seina pealt akende kohad (öine valgus, KuresAeg)
        static List<int[]> fotoAknad;
        void FotoAknad(float[] f, List<Vector3> pts, Vector2[] p2, Vector3 nr, float baseY)
        {
            if (fotoAknad == null) { fotoAknad = new List<int[]>(); var ta = Resources.Load<TextAsset>("Kures/fassaad_aknad"); if (ta != null) { var mm = System.Text.RegularExpressions.Regex.Matches(ta.text, @"-?\d+"); for (int i = 0; i + 3 < mm.Count; i += 4) fotoAknad.Add(new[] { int.Parse(mm[i].Value), int.Parse(mm[i + 1].Value), int.Parse(mm[i + 2].Value), int.Parse(mm[i + 3].Value) }); } Debug.Log("[K] fotoaknaid " + fotoAknad.Count); }
            int n = pts.Count; if (n < 3 || fotoAknad.Count == 0) return; int ia = 0, ib = 0; float vmin = 1e9f, vmax = -1e9f;
            for (int k = 0; k < n; k++) { if (p2[k].x < p2[ia].x) ia = k; if (p2[k].x > p2[ib].x) ib = k; vmin = Mathf.Min(vmin, p2[k].y); vmax = Mathf.Max(vmax, p2[k].y); }
            float ua = p2[ia].x, ub = p2[ib].x; if (ub - ua < .5f) return; float ppm = f.Length > 12 ? f[12] : FPPM;
            var Pa = new Vector2(pts[ia].x, pts[ia].z); var Pb = new Vector2(pts[ib].x, pts[ib].z); var d3 = new Vector3(Pb.x - Pa.x, 0, Pb.y - Pa.y).normalized;
            foreach (var a in fotoAknad)
            {
                if (a[0] < f[8] - 1 || a[0] + a[2] > f[8] + f[10] + 1 || a[1] < f[9] - 1 || a[1] + a[3] > f[9] + f[11] + 1) continue;
                float u0 = (a[0] - f[8]) / ppm, u1 = (a[0] + a[2] - f[8]) / ppm, vt = f[7] - (a[1] - f[9]) / ppm, vb = f[7] - (a[1] + a[3] - f[9]) / ppm, uc = (u0 + u1) * .5f, ww = u1 - u0, hh = vt - vb;
                if (ww < .6f || ww > 3.2f || hh < .8f || hh > 3.4f || hh < ww * .85f || uc < ua + .1f || uc > ub - .1f || vb < vmin - .05f || vt > vmax + .1f) continue;
                var xz = Vector2.Lerp(Pa, Pb, (uc - ua) / (ub - ua)); var b = new Vector3(xz.x, baseY + vb, xz.y) + nr * .012f; var key = Vector3Int.RoundToInt(b * 4);
                if (!AknaKohad.ContainsKey(key)) AknaKohad[key] = new Aknake { b = b, d = d3, n = nr, w = ww, h = hh, foto = true };
            }
        }
        static Vector2[] Rev(Vector2[] a) { var r = (Vector2[])a.Clone(); System.Array.Reverse(r); return r; }
        static Material FotoMat()
        {
            if (fotoMat != null) return fotoMat; var ta = Resources.Load<TextAsset>("Kures/fassaad"); if (ta == null) { Debug.Log("[K] fassaad.bytes puudub"); return null; }
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "fassaad" }; if (!t.LoadImage(ta.bytes, false)) return null; fah = t.height; FAW = t.width; { var sw = System.Diagnostics.Stopwatch.StartNew(); t.Compress(true); Debug.Log("[K] fassaad " + t.width + "x" + t.height + " " + t.format + " " + sw.ElapsedMilliseconds + " ms"); } t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4;
            fotoMat = new Material(KAtlas.MatVC) { name = "fotofassaad" }; fotoMat.SetTexture("_BaseMap", t); fotoMat.SetFloat("_HasGround", 0); return fotoMat;
        }
        /// 30.11 fotolt mõõdetud värv on sRGB, projekt on lineaarses värviruumis → tipuvärv tuleb teisendada (muidu kõik kahvatu)
        static Color32 Lin(Color32 c) { return new Color32((byte)(Mathf.GammaToLinearSpace(c.r / 255f) * 255), (byte)(Mathf.GammaToLinearSpace(c.g / 255f) * 255), (byte)(Mathf.GammaToLinearSpace(c.b / 255f) * 255), 255); }
        /// 02.12 suur lamekatus kaldfoto järgi: päikesepaneelide read (Kaubamaja tihedalt, Maxima hõredalt), ventilatsioonikastid ja katuseluugid
        void LameKatus(MB mb, List<Vector3> P, Hoone h)
        {
            var q = new Vector2[P.Count]; float A = 0, x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; for (int i = 0; i < q.Length; i++) { q[i] = new Vector2(P[i].x, P[i].z); int j = (i + 1) % q.Length; A += P[i].x * P[j].z - P[j].x * P[i].z; x0 = Mathf.Min(x0, q[i].x); x1 = Mathf.Max(x1, q[i].x); z0 = Mathf.Min(z0, q[i].y); z1 = Mathf.Max(z1, q[i].y); }
            A = Mathf.Abs(A) * .5f; if (A < 110) return; float y = P[0].y, pan = h.id == 50779385 ? .74f : h.id == 50779911 ? .34f : 0; var e = Vector2.right; float b = 0;
            for (int i = 0; i < h.p.Length; i++) { var w = h.p[(i + 1) % h.p.Length] - h.p[i]; if (w.magnitude > b) { b = w.magnitude; e = w / b; } }
            if (pan > 0) e = new Vector2(.84f, -.5426f); var u = new Vector3(e.x, 0, e.y); var v = new Vector3(-e.y, 0, e.x); var c = new Vector3((x0 + x1) * .5f, 0, (z0 + z1) * .5f); float R = new Vector2(x1 - x0, z1 - z0).magnitude * .5f; float su = pan > 0 ? 5.9f : 7.5f, sv = pan > 0 ? 1.95f : 7.5f; int nu = (int)(R / su) + 1, nv = (int)(R / sv) + 1;
            var must = new Color32(22, 26, 38, 255); var hall = new Color32(150, 154, 156, 255);
            for (int j = -nv; j <= nv; j++) for (int i = -nu; i <= nu; i++)
                {
                    var m = c + u * (i * su) + v * (j * sv); float hl = pan > 0 ? 2.55f : .7f, hw = pan > 0 ? .55f : .7f; bool ok = true; foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f }) { var t = m + u * (sx * (hl + .9f)) + v * (sz * (hw + .9f)); if (!InPoly(q, t.x, t.z)) ok = false; }
                    if (!ok) continue; float r = Hs(h.s + i * 31 + j * 57, 91), r2 = Hs(h.s + i * 13 + j * 91, 92);
                    if (pan > 0 && Mathf.PerlinNoise(i * .55f + 40.3f, j * .21f + 17.7f) * .6f + r * .4f < .22f + pan * .5f)
                    {   // rida kolm paneeli, 12° lõunasse kaldu, hall serv
                        Vector3 T(float a, float d, float yy) { return new Vector3(m.x, y + yy, m.z) + u * a + v * d; } float s = v.z < 0 ? 1 : -1; mb.Quad(T(-hl, -hw, s > 0 ? .34f : .12f), T(hl, -hw, s > 0 ? .34f : .12f), T(hl, hw, s > 0 ? .12f : .34f), T(-hl, hw, s > 0 ? .12f : .34f), Vector3.up, KC.Krohv6, must);
                        for (int z = 0; z <= 3; z++) { float a = -hl + z * hl * 2 / 3; mb.Quad(T(a - .025f, -hw, (s > 0 ? .34f : .12f) + .012f), T(a + .025f, -hw, (s > 0 ? .34f : .12f) + .012f), T(a + .025f, hw, (s > 0 ? .12f : .34f) + .012f), T(a - .025f, hw, (s > 0 ? .12f : .34f) + .012f), Vector3.up, KC.Krohv6, hall); }
                    }
                    else if (r2 < (pan > 0 ? .1f : .22f)) { float k = .35f + r * .45f; mb.OBox(m, u, k, k * .8f, y, y + .35f + r * .7f, KC.Krohv6, r < .6f ? hall : new Color32(206, 208, 206, 255)); }
                }
        }
        /// 01.12 räästas: kaldkatuse madalaim serv jätkub katuse tasandis 0,45 m väljapoole (LOD2 lõpeb seinajoonel → kastilik); all puitlaud
        void Raastas(MB mb, List<Vector3> P, Vector3 nr, KC k, Color32 col, Vector2[] pohi)
        {
            float ymin = 1e9f; foreach (var q in P) ymin = Mathf.Min(ymin, q.y); int n = P.Count;
            for (int i = 0; i < n; i++)
            {
                var a = P[i]; var b = P[(i + 1) % n]; if (Mathf.Abs(a.y - ymin) > .15f || Mathf.Abs(b.y - ymin) > .15f) continue;
                var e = b - a; e.y = 0; float L = e.magnitude; if (L < 1f) continue; e /= L; var o = new Vector3(e.z, 0, -e.x); var m = (a + b) * .5f;
                if (Vector3.Dot(o, new Vector3(nr.x, 0, nr.z)) < 0) o = -o; // väljapoole = katuse kalde suunas
                if (InPoly(pohi, m.x + o.x * .5f, m.z + o.z * .5f)) continue; // 02.12 serv on maja enda kohal (katuse aste või liitumine), mitte räästas
                const float d = .45f; float dy = -(nr.x * o.x + nr.z * o.z) / Mathf.Max(nr.y, .2f) * d;
                Vector3 a2 = a + o * d + Vector3.up * dy - e * .1f, b2 = b + o * d + Vector3.up * dy + e * .1f;
                mb.Quad(a, b, b2, a2, nr, k, col); mb.Quad(b, a, a2, b2, -nr, KC.Krohv6, new Color32(60, 52, 46, 255)); // pealt katus, alt tume räästa-alune
                mb.Quad(a2 - Vector3.up * .12f, b2 - Vector3.up * .12f, b2, a2, o, KC.Krohv6, new Color32(Lin(new Color32(200, 196, 186, 255)).r, Lin(new Color32(200, 196, 186, 255)).g, Lin(new Color32(200, 196, 186, 255)).b, 255)); // otsalaud
            }
        }
        /// oks: kaks risti ahenevat linti a → b
        static void Haru(MB mb, Vector3 a, Vector3 b, float wa, float wb, Color32 col, bool yks = false)
        {
            var d = (b - a).normalized; var s1 = Vector3.Cross(d, Vector3.up); if (s1.sqrMagnitude < 1e-4f) s1 = Vector3.right; s1.Normalize(); var s2 = Vector3.Cross(d, s1).normalized;
            foreach (var sv in yks ? new[] { s1 } : new[] { s1, s2 }) { var nr = Vector3.Cross(sv, d).normalized; mb.Quad(a - sv * wa, a + sv * wa, b + sv * wb, b - sv * wb, nr, KC.Koor, col); mb.Quad(a + sv * wa, a - sv * wa, b - sv * wb, b + sv * wb, -nr, KC.Koor, col); }
        }
        static Color32 Lighter(Color32 c, float f) { return new Color32((byte)Mathf.Min(255, c.r * f), (byte)Mathf.Min(255, c.g * f), (byte)Mathf.Min(255, c.b * f), 255); }
        static Vector3 Newell(List<Vector3> p) { var n = Vector3.zero; for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; n.x += (a.y - b.y) * (a.z + b.z); n.y += (a.z - b.z) * (a.x + b.x); n.z += (a.x - b.x) * (a.y + b.y); } return n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.zero; }
        /// tasapinnaline hulknurk atlase lahtriga, mis kordub iga `tile` m järel (lõikamine ruutudeks, kõrvaga lõikamine); tile ≤ 0 = üks lahter
        void PolyTiled(MB mb, List<Vector3> P, Vector3 nr, KC k, Color32 col, float tile)
        {
            var u = Vector3.Cross(Vector3.up, nr); if (u.sqrMagnitude < 1e-4f) u = Vector3.right; u.Normalize(); var v = Vector3.Cross(nr, u).normalized;
            int n = P.Count; var o = P[0]; var q = new Vector2[n]; float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
            for (int i = 0; i < n; i++) { var d = P[i] - o; q[i] = new Vector2(Vector3.Dot(d, u), Vector3.Dot(d, v)); x0 = Mathf.Min(x0, q[i].x); x1 = Mathf.Max(x1, q[i].x); y0 = Mathf.Min(y0, q[i].y); y1 = Mathf.Max(y1, q[i].y); }
            if (Area(q) < 0) System.Array.Reverse(q);
            var r = KAtlas.Cell(k); float tx = tile > 0 ? tile : Mathf.Max(x1 - x0, .01f), ty = tile > 0 ? tile : Mathf.Max(y1 - y0, .01f);
            float gx0 = tile > 0 ? Mathf.Floor(x0 / tx) * tx : x0, gy0 = tile > 0 ? Mathf.Floor(y0 / ty) * ty : y0;
            for (float cx = gx0; cx < x1 - 1e-3f; cx += tx) for (float cy = gy0; cy < y1 - 1e-3f; cy += ty)
                {
                    var pc = Clip(q, cx, cx + tx, cy, cy + ty); if (pc == null || pc.Length < 3) continue;
                    var ix = Ear(pc); if (ix.Count == 0) continue; int b0 = mb.v.Count;
                    foreach (var p in pc) mb.VX(o + u * p.x + v * p.y, nr, new Vector2(r.x + Mathf.Clamp01((p.x - cx) / tx) * r.width, r.y + Mathf.Clamp01((p.y - cy) / ty) * r.height), col);
                    for (int t = 0; t + 2 < ix.Count; t += 3) mb.TX(b0 + ix[t], b0 + ix[t + 1], b0 + ix[t + 2], nr);
                }
        }
        /// Sutherland–Hodgman: hulknurk ristküliku sisse
        static Vector2[] Clip(Vector2[] p, float x0, float x1, float y0, float y1)
        {
            var cur = new List<Vector2>(p);
            for (int e = 0; e < 4 && cur.Count > 0; e++)
            {
                var nx = new List<Vector2>(); int m = cur.Count;
                for (int i = 0; i < m; i++)
                {
                    var a = cur[i]; var b = cur[(i + 1) % m]; float da = Side(a, e, x0, x1, y0, y1), db = Side(b, e, x0, x1, y0, y1);
                    if (da >= 0) nx.Add(a); if ((da >= 0) != (db >= 0)) nx.Add(Vector2.Lerp(a, b, da / (da - db)));
                }
                cur = nx;
            }
            for (int i = cur.Count - 1; i > 0; i--) if ((cur[i] - cur[i - 1]).sqrMagnitude < 1e-8f) cur.RemoveAt(i);
            return cur.Count >= 3 ? cur.ToArray() : null;
        }
        static float Side(Vector2 p, int e, float x0, float x1, float y0, float y1) { return e == 0 ? p.x - x0 : e == 1 ? x1 - p.x : e == 2 ? p.y - y0 : y1 - p.y; }
        static Color32 Mix(Color32 a, Color32 b, float t) { return new Color32((byte)Mathf.Lerp(a.r, b.r, t), (byte)Mathf.Lerp(a.g, b.g, t), (byte)Mathf.Lerp(a.b, b.b, t), 255); }
        // ---------- maamärgid (käsitsi, päris pildi järgi lihtsustatud) ----------
        const long LINNUS = 414356;
        class Maamark { public Color32 sein, katusC; public KC katusK = KC.Katus0; public string katus = "kelp"; public float kalle = 50; public System.Action<Kures, MB, Hoone, float, float> lisa; }
        static readonly Dictionary<long, Maamark> MARK = new Dictionary<long, Maamark> {
            { 50773812, new Maamark { sein = Env.On("fotofass") ? C("#efe4c6") : C("#e2c98a"), /* O-315: modelleeritud raekoda fotode kollases toonis */ katusC = C("#f2d0c2"), katus = "kelp", kalle = 52, lisa = (k, mb, h, e, rh) => k.Torn(mb, h, 0, 2.6f, h.top - 1.2f, 4.2f, 5.5f, C("#efe4c6"), C("#6f9e8a"), true) } }, // raekoda: kõrge kelpkatus, harjal kellatorn (vaskne kiiver)
            { 80339880, new Maamark { sein = C("#f6f2e8"), katusC = C("#f0c9b6"), katus = "viil", kalle = 54, lisa = (k, mb, h, e, rh) => k.Astmed(mb, h, e, rh, C("#f6f2e8")) } }, // Vaekoda: järsk viilkatus, astmikviilud; O-321 Mapillary 2026: valge
            { 50906028, new Maamark { sein = C("#f2efe6"), katusC = C("#b4674a"), katus = "viil", kalle = 48, lisa = (k, mb, h, e, rh) => k.Torn(mb, h, -1, 7.5f, Y, 34, 14, C("#f2efe6"), C("#7a4238"), false) } }, // Laurentiuse kirik: lääneotsas torn + terav kiiver
            { 50841242, new Maamark { sein = C("#f0eee6"), katusC = C("#4c4446"), katusK = KC.Metall, katus = "viil", kalle = 40, lisa = (k, mb, h, e, rh) => { k.Torn(mb, h, -1, 6f, Y, 24, 0, C("#f0eee6"), C("#4c4446"), false); k.Sibul(mb, h, -1, Y + 24, 3.6f); k.Sibul(mb, h, 0, h.top, 3f); } } }, // Nikolai kirik: kellatorn + rohelised sibulkuplid
        };
        /// torn OBB pikal teljel (ots −1 = lääs, +1 = ida, 0 = keskel), ruudukujuline; kiiver = püramiid (0 = ilma)
        void Torn(MB mb, Hoone h, float ots, float w, float y0, float hgt, float kiiver, Color32 sc, Color32 kc, bool hari)
        {
            var u = new Vector3(Mathf.Cos(h.oang), 0, Mathf.Sin(h.oang)); if (ots != 0 && (u.x > 0) == (ots < 0)) u = -u;
            var c = new Vector3(h.ocx, 0, h.ocz) + (ots == 0 ? Vector3.zero : u * (h.oL * .5f - w * .5f + .3f)); float r = w * .5f, top = y0 + hgt;
            mb.Box(new Vector3(c.x - r, y0, c.z - r), new Vector3(c.x + r, top, c.z + r), KC.Krohv6, sc, 4);
            foreach (var nn in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) { var sd = Vector3.Cross(Vector3.up, nn) * Mathf.Min(.7f, r * .3f); var pc = c + nn * (r + .05f) + Vector3.up * (top - 2.4f); mb.Quad(pc - sd, pc + sd, pc + sd + Vector3.up * 1.7f, pc - sd + Vector3.up * 1.7f, nn, KC.Krohv6, KLAAS); }
            if (hari) { mb.Box(new Vector3(c.x - r * .7f, top, c.z - r * .7f), new Vector3(c.x + r * .7f, top + 1.6f, c.z + r * .7f), KC.Krohv6, sc); top += 1.6f; r *= .7f; }
            if (kiiver <= 0) { h.top = Mathf.Max(h.top, top); return; }
            var ap = c + Vector3.up * (top + kiiver); float o = .25f; Vector3[] cr = { new Vector3(c.x - r - o, top, c.z - r - o), new Vector3(c.x + r + o, top, c.z - r - o), new Vector3(c.x + r + o, top, c.z + r + o), new Vector3(c.x - r - o, top, c.z + r + o) };
            for (int i = 0; i < 4; i++) { var a = cr[i]; var b = cr[(i + 1) % 4]; var mid = (a + b) * .5f; var nr = (new Vector3(mid.x - c.x, 0, mid.z - c.z).normalized * kiiver + Vector3.up * r).normalized; mb.Tri(a, b, ap, nr, KC.Metall, kc); }
            mb.Cyl(ap, .05f, 1.4f, 4, KC.Metall, new Color32(212, 175, 80, 255)); h.top = Mathf.Max(h.top, top + kiiver);
        }
        void Sibul(MB mb, Hoone h, float ots, float y, float r)
        {
            var u = new Vector3(Mathf.Cos(h.oang), 0, Mathf.Sin(h.oang)); if (ots != 0 && (u.x > 0) == (ots < 0)) u = -u;
            var c = new Vector3(h.ocx, 0, h.ocz) + (ots == 0 ? Vector3.zero : u * (h.oL * .5f - 3f + .3f));
            mb.Cyl(c + Vector3.up * y, r * .45f, r * .6f, 8, KC.Krohv6, C("#f0eee6")); mb.Ball(c + Vector3.up * (y + r * .6f + r * .55f), new Vector3(r * .62f, r * .75f, r * .62f), 10, KC.Metall, C("#4c4446"));
            mb.Cyl(c + Vector3.up * (y + r * 1.8f), .06f, 1.6f, 4, KC.Metall, new Color32(212, 175, 80, 255));
        }
        /// Vaekoja astmikviilud: viilu ees astmed (seina värvi kastid), harjal väike tipp
        void Astmed(MB mb, Hoone h, float e, float rh, Color32 sc)
        {
            var u = new Vector3(Mathf.Cos(h.oang), 0, Mathf.Sin(h.oang)); var v = new Vector3(-u.z, 0, u.x); var c = new Vector3(h.ocx, 0, h.ocz); float W = h.oW * .5f; const int N = 4;
            foreach (var sg in new[] { 1f, -1f })
            {
                var ec = c + u * sg * (h.oL * .5f + .05f);
                for (int i = 0; i < N; i++)
                {
                    float w0 = W * (1 - i / (float)N), y0 = e + rh * i / N, y1 = e + rh * (i + 1) / N + .5f;
                    // üks täislai aste: OBB teljesuunaline kast (pööratud kasti asemel nelinurgad)
                    float ww = w0 - W / N * .35f; var A0 = ec + v * ww - u * sg * .2f; var B0 = ec - v * ww - u * sg * .2f; var A1 = A0 + u * sg * .65f; var B1 = B0 + u * sg * .65f; var up0 = Vector3.up * y0; var up1 = Vector3.up * y1;
                    mb.Quad(A1 + up0, B1 + up0, B1 + up1, A1 + up1, u * sg, KC.Krohv6, sc); mb.Quad(A0 + up1, A1 + up1, B1 + up1, B0 + up1, Vector3.up, KC.Krohv6, sc);
                    mb.Quad(A0 + up0, A1 + up0, A1 + up1, A0 + up1, v, KC.Krohv6, sc); mb.Quad(B1 + up0, B0 + up0, B0 + up1, B1 + up1, -v, KC.Krohv6, sc);
                }
                mb.Box(ec - new Vector3(.4f, 0, .4f) + Vector3.up * (e + rh), ec + new Vector3(.4f, 0, .4f) + Vector3.up * (e + rh + 1.4f), KC.Krohv6, sc);
            }
        }
        /// Kuressaare piiskopilinnus: dolomiidist kast siseõuega, sakmeline rinnatis, kaitsetorn ja sale Pikk Hermann
        void Linnus(MB mb, Hoone h, float baseY)
        {
            var stone = C("#e4dcc8"); float top = baseY + 21; h.eave = top;
            WallsL(mb, h, h.p, false, baseY, top, stone); foreach (var hh in h.augud) WallsL(mb, h, hh, true, baseY, top, stone);
            if (h.augud.Count > 0) mb.Cap(Bridge(h.p, h.augud[0]), top, KC.Kivisein, new Color32(170, 165, 152, 255)); else mb.Cap(h.p, top, KC.Kivisein, stone);
            var u = new Vector3(Mathf.Cos(h.oang), 0, Mathf.Sin(h.oang)); var v = new Vector3(-u.z, 0, u.x); var c = new Vector3(h.ocx, 0, h.ocz);
            var t1 = c + u * (h.oL * .5f - 5.2f) + v * (h.oW * .5f - 5.2f); var t2 = c - u * (h.oL * .5f - 3.6f) + v * (h.oW * .5f - 3.6f);
            TornKivi(mb, t1, 5.2f, baseY, baseY + 30, stone); TornKivi(mb, t2, 3.3f, baseY, baseY + 37, stone);
            h.top = baseY + 40;
        }
        void WallsL(MB mb, Hoone h, Vector2[] ring, bool inward, float baseY, float top, Color32 stone)
        {
            int n = ring.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % n]; var d = b - a; float L = d.magnitude; if (L < .05f) continue; var nr = new Vector3(d.y, 0, -d.x) / L; if (inward) nr = -nr;
                mb.Quad(new Vector3(a.x, baseY, a.y), new Vector3(b.x, baseY, b.y), new Vector3(b.x, top + 1.1f, b.y), new Vector3(a.x, top + 1.1f, a.y), nr, KC.Kivisein, stone, 4);
                var dir = new Vector3(d.x, 0, d.y) / L; int cnt = Mathf.FloorToInt(L / 4.5f);
                for (int k = 0; k < cnt; k++) for (int f = 0; f < 3; f++)
                    {
                        if (Hs(h.s + i * 7 + f, k) < .35f) continue; var pc = new Vector3(a.x, 0, a.y) + dir * ((k + .5f) * L / cnt) + nr * .06f + Vector3.up * (baseY + 5 + f * 5.2f); var sw = dir * (inward ? .55f : .35f); float wh = inward ? 1.6f : 1.3f;
                        mb.Quad(pc - sw, pc + sw, pc + sw + Vector3.up * wh, pc - sw + Vector3.up * wh, nr, KC.Krohv6, new Color32(40, 42, 46, 255));
                    }
                if (!inward) { int m = Mathf.Max(2, Mathf.FloorToInt(L / 2.4f)); for (int k = 0; k < m; k += 2) { var p0 = new Vector3(a.x, top + 1.1f, a.y) + dir * (k * L / m); var p1 = p0 + dir * (L / m) - nr * .6f; var lo = Vector3.Min(p0, p1); var hi = Vector3.Max(p0, p1) + Vector3.up * 1.1f; mb.Box(lo, hi, KC.Kivisein, stone); } }
            }
        }
        void TornKivi(MB mb, Vector3 c, float r, float y0, float y1, Color32 sc)
        {
            mb.Box(new Vector3(c.x - r, y0, c.z - r), new Vector3(c.x + r, y1, c.z + r), KC.Kivisein, sc, 4);
            var ap = new Vector3(c.x, y1 + r * .9f, c.z); float o = .3f; Vector3[] cr = { new Vector3(c.x - r - o, y1, c.z - r - o), new Vector3(c.x + r + o, y1, c.z - r - o), new Vector3(c.x + r + o, y1, c.z + r + o), new Vector3(c.x - r - o, y1, c.z + r + o) };
            for (int i = 0; i < 4; i++) { var a = cr[i]; var b = cr[(i + 1) % 4]; var mid = (a + b) * .5f; var nr = (new Vector3(mid.x - c.x, 0, mid.z - c.z).normalized * r * .9f + Vector3.up * r).normalized; mb.Tri(a, b, ap, nr, KC.Katus0, new Color32(205, 160, 145, 255)); }
            foreach (var nn in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) for (int f = 0; f < 3; f++) { var sd = Vector3.Cross(Vector3.up, nn) * .3f; var pc = c + nn * (r + .05f) + Vector3.up * (y1 - 3 - f * 7); mb.Quad(pc - sd, pc + sd, pc + sd + Vector3.up * 1.2f, pc - sd + Vector3.up * 1.2f, nn, KC.Krohv6, new Color32(40, 42, 46, 255)); }
        }
        /// auguga hulknurk → üks lihtne hulknurk (sild lähimate tippude vahel), kõrvaga lõikamiseks
        static Vector2[] Bridge(Vector2[] outer, Vector2[] hole)
        {
            var ho = (Vector2[])hole.Clone(); if (Area(ho) > 0) System.Array.Reverse(ho);
            int bi = 0, bj = 0; float bd = 1e9f; for (int i = 0; i < outer.Length; i++) for (int j = 0; j < ho.Length; j++) { float dd = (outer[i] - ho[j]).sqrMagnitude; if (dd < bd) { bd = dd; bi = i; bj = j; } }
            var r = new List<Vector2>(); for (int i = 0; i <= bi; i++) r.Add(outer[i]); for (int k = 0; k <= ho.Length; k++) r.Add(ho[(bj + k) % ho.Length]); for (int i = bi; i < outer.Length; i++) r.Add(outer[i]);
            return r.ToArray();
        }
        static bool Rectish(Hoone h) { float A = Mathf.Abs(Area(h.p)); return A > h.oL * h.oW * .8f; }
        // 30.11 (Ott: „majad liiga ühenäolised“): iga maja oma aknaraami, ukse, sokli ja korstna toon/kuju
        /// 30.11 (Ott: „akende asukohad fotode järgi“): aknad ja uksed täpselt kaldfotolt leitud kohtadesse (raam, klaas, aknalaud); uks, kui fotol pole aga sein on tänava pool
        void FotoAknad(MB mb, Hoone h, short[] g, int i, Vector3 nr, Vector3 dir, Vector3 mid, float baseY, int stil, Color32 wallC, bool ukseSein, Vector3 A3, Vector3 B3, float eave = 1e9f)
        {
            int nw = g[i]; i++; var raam = RaamV(h, stil, wallC); var lauaC = stil == PUU ? raam : new Color32(190, 186, 178, 255); var o = nr * .06f; var o2 = nr * .09f; bool uks = false;
            float fr = stil == PUU ? .14f : .09f;
            for (int k = 0; k < nw; k++, i += 6)
            {
                var c = new Vector3(h.ocx + g[i] * .01f, 0, h.ocz + g[i + 1] * .01f); float v0 = g[i + 2] * .01f, v1 = g[i + 3] * .01f, w = g[i + 4] * .01f; int t = g[i + 5];
                c -= nr * Vector3.Dot(c - mid, nr); c.y = 0; // seina tasandile
                // O-348 (Ott 18.12: uksed 90° valesti platsil, aknad läbi räästa): foto asukoht peab jääma SEINA lõigu sisse ja räästa alla (muidu hõljub seina tasandi pikendusel õues)
                { float uA = Vector3.Dot(A3 - mid, dir), uB = Vector3.Dot(B3 - mid, dir), uc = Vector3.Dot(c - mid, dir); if (uc - w * .5f < uA + .05f || uc + w * .5f > uB - .05f) continue; }
                { float lim = eave - baseY - .1f; if (v0 + .5f > lim) continue; if (v1 > lim) v1 = lim; }
                var hx = dir * (w * .5f);
                if (t == 1)
                {
                    uks = true; var b0 = c + Vector3.up * (baseY + Mathf.Max(v0, Y - baseY + .1f)); float hh = Mathf.Max(2.0f, v1 - v0);
                    mb.Quad(b0 - hx * 1.12f + o, b0 + hx * 1.12f + o, b0 + hx * 1.12f + Vector3.up * (hh + .15f) + o, b0 - hx * 1.12f + Vector3.up * (hh + .15f) + o, nr, KC.Krohv6, raam);
                    mb.Quad(b0 - hx + o2, b0 + hx + o2, b0 + hx + Vector3.up * hh + o2, b0 - hx + Vector3.up * hh + o2, nr, KC.Uks, UksV(h)); continue;
                }
                var w0 = c + Vector3.up * (baseY + v0); float wh = v1 - v0;
                mb.Quad(w0 - hx - dir * fr - Vector3.up * fr + o, w0 + hx + dir * fr - Vector3.up * fr + o, w0 + hx + dir * fr + Vector3.up * (wh + fr) + o, w0 - hx - dir * fr + Vector3.up * (wh + fr) + o, nr, KC.Krohv6, raam);
                Aken(mb, h, stil, w0 + o2, dir, nr, w, wh, raam, k);
                var sl = w0 - Vector3.up * fr + nr * .2f; var sw2 = hx + dir * (fr + .05f);
                mb.Quad(sl - sw2 - nr * .14f, sl + sw2 - nr * .14f, sl + sw2, sl - sw2, Vector3.up, KC.Krohv6, lauaC);
            }
            if (ukseSein && !uks)
            {   // uks seina keskele, kui seal pole akent
                var c = (A3 + B3) * .5f; c.y = 0; bool vaba = true; int j = i - nw * 6;
                for (int k = 0; k < nw; k++) { var wc = new Vector3(h.ocx + g[j + k * 6] * .01f, 0, h.ocz + g[j + k * 6 + 1] * .01f); if (Mathf.Abs(Vector3.Dot(wc - c, dir)) < 1.2f && g[j + k * 6 + 2] * .01f < 2.4f) vaba = false; }
                if (vaba) { var b0 = c + Vector3.up * (Y + .15f); var hx = dir * .62f; mb.Quad(b0 - hx * 1.18f + o, b0 + hx * 1.18f + o, b0 + hx * 1.18f + Vector3.up * 2.55f + o, b0 - hx * 1.18f + Vector3.up * 2.55f + o, nr, KC.Krohv6, RaamV(h, stil, wallC)); mb.Quad(b0 - hx + o2, b0 + hx + o2, b0 + hx + Vector3.up * 2.35f + o2, b0 - hx + Vector3.up * 2.35f + o2, nr, KC.Uks, UksV(h)); }
            }
        }
        // 30.11 (Ott: „aknad on kõigil majadel ühesugused“): aknatüüp maja kaupa (ruutude jaotus), klaasi toon ja peegeldus akna kaupa, mõnel kardin
        static readonly Color32[] KLAASID = { new Color32(30, 38, 48, 255), new Color32(38, 48, 60, 255), new Color32(26, 32, 36, 255), new Color32(46, 58, 70, 255), new Color32(34, 44, 46, 255), new Color32(60, 74, 90, 255) };
        static readonly Color32[] KARDIN = { new Color32(226, 222, 210, 255), new Color32(196, 184, 160, 255), new Color32(170, 150, 140, 255) };
        /// O-306: akende kohad öise valguse jaoks (b = alumise serva keskkoht)
        public struct Aknake { public Vector3 b, d, n; public float w, h; public bool foto; }
        public readonly Dictionary<Vector3Int, Aknake> AknaKohad = new Dictionary<Vector3Int, Aknake>();
        bool akSyg; // O-313: aknalaud/sillus ainult tavaakendel (muude akende klaas võib olla seina sees → laud hõljus)
        void Aken(MB mb, Hoone h, int stil, Vector3 b, Vector3 dir, Vector3 nr, float w, float hh, Color32 raam, int idx)
        {
            var ak = Vector3Int.RoundToInt(b * 4); if (!AknaKohad.ContainsKey(ak)) AknaKohad[ak] = new Aknake { b = b, d = dir, n = nr, w = w, h = hh };
            int typ; float r = Hs(h.s, 61);
            if (stil == KORTER) typ = r < .5f ? 3 : 4; else if (stil == PUU) typ = r < .45f ? 2 : r < .8f ? 1 : 0; else if (h.vana) typ = r < .6f ? 1 : r < .85f ? 2 : 0; else typ = r < .35f ? 0 : r < .65f ? 3 : r < .85f ? 1 : 4;
            if (w > 1.9f && typ != 4) typ = 4; // lai aken: kolm ruutu
            float hv = Hs(h.s * 7 + idx, 62); var gl = KLAASID[(int)(hv * KLAASID.Length) % KLAASID.Length]; var hx = dir * (w * .5f); var up = Vector3.up;
            // klaas: alt tumedam, üleval taeva peegeldus
            int o = mb.v.Count; var r0 = KAtlas.Cell(KC.Krohv6); var uvc = new Vector2(r0.x + r0.width * .5f, r0.y + r0.height * .5f); var top = Lighter(gl, 1.3f);
            foreach (var (pp, cc) in new[] { (b - hx, gl), (b + hx, gl), (b + hx + up * hh, top), (b - hx + up * hh, top) }) mb.VX(pp, nr, uvc, cc);
            mb.TX(o, o + 1, o + 2, nr); mb.TX(o, o + 2, o + 3, nr);
            if (Hs(h.s * 5 + idx, 63) < .35f) { var kc = KARDIN[(int)(Hs(h.s, 64) * KARDIN.Length) % KARDIN.Length]; var kb = b + nr * .005f; float kw = w * (.18f + .1f * Hs(h.s * 3 + idx, 65)); mb.Quad(kb - hx, kb - hx + dir * kw, kb - hx + dir * kw + up * hh, kb - hx + up * hh, nr, KC.Krohv6, kc); mb.Quad(kb + hx - dir * kw, kb + hx, kb + hx + up * hh, kb + hx - dir * kw + up * hh, nr, KC.Krohv6, kc); }
            var mb_ = b + nr * .012f; float t = stil == PUU ? .06f : .045f;
            void V(float u) { var c = mb_ + dir * u; mb.Quad(c - dir * t, c + dir * t, c + dir * t + up * hh, c - dir * t + up * hh, nr, KC.Krohv6, raam); }
            void Hh(float v) { var c = mb_ + up * v; mb.Quad(c - hx - up * t, c + hx - up * t, c + hx + up * t, c - hx + up * t, nr, KC.Krohv6, raam); }
            switch (typ)
            {
                case 0: V(0); break;                                   // kaks tiiba
                case 1: V(0); Hh(hh * .62f); break;                    // ristpost (4 ruutu)
                case 2: V(-w / 6); V(w / 6); Hh(hh * .66f); break;     // 6 ruutu (vana puumaja)
                case 3: Hh(hh * .76f); break;                          // üks klaas + tuulutusaken
                case 4: V(-w / 6); V(w / 6); break;                    // kolm ruutu
            }
            if (akSyg && !Env.Hide("aknasyg"))
            {   // O-313: sügavus – aknalaud ja sillus seinast väljas (fotofassaadi asemel), heledam seinast; kaugelt ei ehitata
                var lc = stil == PUU ? raam : new Color32(226, 222, 212, 255); var bw = b; float lw = w * .5f + .1f;
                mb.OBox(new Vector3(bw.x, 0, bw.z) + nr * .03f, dir, lw + .05f, .12f, b.y - .08f, b.y, KC.Krohv6, lc);
                mb.OBox(new Vector3(bw.x, 0, bw.z) + nr * 0f, dir, lw, .09f, b.y + hh + .02f, b.y + hh + .17f, KC.Krohv6, lc);
                if (!Env.Hide("sygavus316")) foreach (var s in new[] { -1f, 1f }) mb.OBox(new Vector3(bw.x, 0, bw.z) + dir * s * (w * .5f + .05f), dir, .06f, .1f, b.y, b.y + hh + .02f, KC.Krohv6, lc); // O-316 piirdelauad: klaas jääb raami taha (sügavus)
            }
        }
        static readonly Color32[] RAAMID = { C("#f4f2ec"), C("#f4f2ec"), C("#f4f2ec"), C("#efe9dc"), C("#6b4a32"), C("#3e5a45"), C("#4a4f55"), C("#2f4f73"), C("#8a2f2a"), C("#d8cfb8") };
        static readonly Color32[] UKSED = { C("#6b4a32"), C("#4a3424"), C("#3e5a45"), C("#8a2f2a"), C("#2f4f73"), C("#d9d3c4"), C("#5a5f66"), C("#a5734a") };
        Color32 RaamV(Hoone h, int stil, Color32 wallC)
        {
            if (h.id == METO) return new Color32(196, 194, 168, 255); if (stil == KORTER) return Hs(h.s, 44) < .7f ? new Color32(236, 236, 232, 255) : C("#5a5f66");
            var c = RAAMID[(int)(Hs(h.s, 45) * RAAMID.Length) % RAAMID.Length];
            if (h.hasFc && Mathf.Abs(c.r - h.fc.r) + Mathf.Abs(c.g - h.fc.g) + Mathf.Abs(c.b - h.fc.b) < 60) c = RAAMID[0]; // raam ei kao seina sisse
            return c;
        }
        Color32 UksV(Hoone h) { return UKSED[(int)(Hs(h.s, 46) * UKSED.Length) % UKSED.Length]; }
        bool PoodSeinal(Vector2 a, Vector2 b) { foreach (var d in Detailid) if (d.k == 4) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(d.p - a, ab) / Mathf.Max(ab.sqrMagnitude, .01f)); if ((a + ab * t - d.p).sqrMagnitude < 2.2f) return true; } return false; } // 02.12 poeaknad ainult päris poe juures (OSM)
        static readonly Color32[] SILT = { C("#2f5a44"), C("#7a2e2a"), C("#2c4a72"), C("#3b3b3d"), C("#8a6a2a") }; // poesildid
        void Aknad(MB mb, Hoone h, Vector2 a, Vector2 b, Vector3 nr, float L, int edge, float baseY, float wallH, int s, int stil, Color32 wallC)
        {
            int fl = Mathf.Max(1, Mathf.FloorToInt((wallH - .3f) / 3.0f)); float fh = (wallH - .2f) / fl; if (fh < 2.3f) return;
            bool puu = stil == PUU, korter = stil == KORTER;
            int hs = h.s; float vA = Hs(hs, 41), vB = Hs(hs, 42), vC = Hs(hs, 43);
            float sp = (korter ? 3.2f : puu ? 2.6f : h.vana ? 3.0f : 2.8f) * Mathf.Lerp(.85f, 1.25f, vA); int cnt = Mathf.FloorToInt((L - 1.0f) / sp); if (cnt < 1) { if (L > 2.4f) cnt = 1; else return; }
            var dir = new Vector3(b.x - a.x, 0, b.y - a.y) / L; var o = nr * .06f; var o2 = nr * .09f; bool uks = edge == h.uks && h.tanav < 30;
            float ww = (korter ? 1.45f : puu ? .95f : h.vana ? 1.05f : 1.2f) * Mathf.Lerp(.85f, 1.3f, vB), wh = (korter ? 1.4f : puu ? 1.25f : 1.5f) * Mathf.Lerp(.85f, 1.15f, vC); int door = uks ? cnt / 2 : -1;
            bool pood = !puu && !korter && uks && h.vana && h.tanav < 9 && wallH > 5.5f && PoodSeinal(a, b); // vanalinna tänavaäärne maja: all poeaknad + silt
            var raam = RaamV(h, stil, wallC); var lauaC = puu ? raam : new Color32(190, 186, 178, 255); var uksC = UksV(h);
            for (int f = 0; f < fl; f++)
                for (int k = 0; k < cnt; k++)
                {
                    float u = (k + .5f) * L / cnt; var c0 = new Vector3(a.x, baseY, a.y) + dir * u;
                    if (f == 0 && k == door)
                    {   // uks: raam + maalitud uks; puumajal trepp ja varikatus, korterelamul betoonist varikatus
                        var b0 = c0 + Vector3.up * (Y - baseY + .15f); var hw = dir * (korter ? .8f : .62f);
                        mb.Quad(b0 - hw * 1.18f + o, b0 + hw * 1.18f + o, b0 + hw * 1.18f + Vector3.up * 2.55f + o, b0 - hw * 1.18f + Vector3.up * 2.55f + o, nr, KC.Krohv6, raam);
                        mb.Quad(b0 - hw + o2, b0 + hw + o2, b0 + hw + Vector3.up * 2.35f + o2, b0 - hw + Vector3.up * 2.35f + o2, nr, KC.Uks, korter ? new Color32(170, 175, 180, 255) : uksC);
                        if (puu)
                        {
                            var tc = c0 + nr * .55f; mb.OBox(new Vector3(tc.x, 0, tc.z), dir, .85f, .55f, baseY, Y + .15f, KC.Puit, new Color32(176, 150, 120, 255), 2); // trepp
                            var r0 = b0 + Vector3.up * 2.75f; var w2 = dir * 1.0f; var out1 = nr * 1.1f;
                            mb.Quad(r0 - w2, r0 + w2, r0 + w2 + out1 - Vector3.up * .45f, r0 - w2 + out1 - Vector3.up * .45f, (Vector3.up + nr * .4f).normalized, KC.Krohv6, new Color32(120, 122, 124, 255));
                            mb.Quad(r0 - w2 + out1 - Vector3.up * .45f, r0 + w2 + out1 - Vector3.up * .45f, r0 + w2, r0 - w2, -(Vector3.up + nr * .4f).normalized, KC.Puit, RAAM);
                            foreach (var sg in new[] { -1f, 1f }) mb.Cyl(b0 + dir * sg * .9f + nr * 1.0f - Vector3.up * .15f, .06f, 2.45f, 4, KC.Krohv6, RAAM);
                        }
                        else if (korter) { var r0 = b0 + Vector3.up * 2.6f + nr * .7f; mb.OBox(new Vector3(r0.x, 0, r0.z), dir, 1.4f, .75f, r0.y, r0.y + .18f, KC.Krohv6, new Color32(170, 168, 162, 255)); }
                        if (pood) { var sc = b0 + Vector3.up * 2.75f + o2; var sw = dir * 1.6f; mb.Quad(sc - sw, sc + sw, sc + sw + Vector3.up * .55f, sc - sw + Vector3.up * .55f, nr, KC.Krohv6, SILT[(int)(Hs(s, 21) * SILT.Length) % SILT.Length]); }
                        continue;
                    }
                    if (f == 0 && pood)
                    {   // poeaken: suur klaas, tume raam
                        var p0 = c0 + Vector3.up * (Y - baseY + .45f); var hx = dir * Mathf.Min(1.05f, L / cnt * .4f); var fc = SILT[(int)(Hs(s, 21) * SILT.Length) % SILT.Length];
                        mb.Quad(p0 - hx * 1.1f + o, p0 + hx * 1.1f + o, p0 + hx * 1.1f + Vector3.up * 2.25f + o, p0 - hx * 1.1f + Vector3.up * 2.25f + o, nr, KC.Krohv6, fc);
                        mb.Quad(p0 - hx + o2, p0 + hx + o2, p0 + hx + Vector3.up * 2.1f + o2, p0 - hx + Vector3.up * 2.1f + o2, nr, KC.Krohv6, new Color32(60, 74, 86, 255));
                        continue;
                    }
                    float y0 = baseY + f * fh + (f == 0 ? Mathf.Max(.95f, Y - baseY + .9f) : .95f); if (y0 + wh > baseY + (f + 1) * fh + .1f) continue;
                    var w0 = c0 + Vector3.up * (y0 - baseY); var hxx = dir * (ww * .5f); float fr = puu ? .16f : .1f;
                    // piirdelaud / raam, maalitud aken, aknalaud
                    mb.Quad(w0 - hxx - dir * fr - Vector3.up * fr + o, w0 + hxx + dir * fr - Vector3.up * fr + o, w0 + hxx + dir * fr + Vector3.up * (wh + fr) + o, w0 - hxx - dir * fr + Vector3.up * (wh + fr) + o, nr, KC.Krohv6, raam);
                    Aken(mb, h, stil, w0 + o2, dir, nr, ww, wh, raam, f * 31 + k);
                    var sl = w0 - Vector3.up * fr + nr * .2f; var sw2 = hxx + dir * (fr + .05f);
                    mb.Quad(sl - sw2 - nr * .14f, sl + sw2 - nr * .14f, sl + sw2, sl - sw2, Vector3.up, KC.Krohv6, lauaC);
                    mb.Quad(sl - sw2 - Vector3.up * .08f, sl + sw2 - Vector3.up * .08f, sl + sw2, sl - sw2, nr, KC.Krohv6, lauaC);
                    if (puu && h.vana == false && Hs(s * 7 + f, k + 3) < .22f) // aknakast lilledega
                    { var fb = sl + nr * .05f; mb.OBox(new Vector3(fb.x, 0, fb.z), dir, ww * .45f, .14f, sl.y - .3f, sl.y - .05f, KC.Puit, new Color32(150, 110, 80, 255)); mb.Ball(fb + Vector3.up * .02f, new Vector3(ww * .45f, .22f, .16f), 5, KC.Lill, new Color32(255, 200, 210, 255)); }
                    if (korter && !MARK.ContainsKey(h.id) && h.t == "apartments" && f > 0 && k % 3 == 1 && Hs(s * 3 + k, 31) < .85f)
                    {   // rõdu: plaat + piire
                        var bc = c0 + nr * .65f; float by = baseY + f * fh + .02f; var rc = Hs(s, 32) < .5f ? new Color32(205, 200, 190, 255) : new Color32(160, 96, 80, 255);
                        mb.OBox(new Vector3(bc.x, 0, bc.z), dir, 1.4f, .62f, by, by + .16f, KC.Krohv6, new Color32(176, 174, 168, 255));
                        var f0 = bc + nr * .6f; mb.Quad(new Vector3(f0.x, by, f0.z) - dir * 1.4f, new Vector3(f0.x, by, f0.z) + dir * 1.4f, new Vector3(f0.x, by + 1.05f, f0.z) + dir * 1.4f, new Vector3(f0.x, by + 1.05f, f0.z) - dir * 1.4f, nr, KC.Krohv6, rc);
                        foreach (var sg in new[] { -1f, 1f }) { var e0 = bc + dir * sg * 1.4f; mb.Quad(new Vector3(e0.x, by, e0.z) - nr * .62f, new Vector3(e0.x, by, e0.z) + nr * .6f, new Vector3(e0.x, by + 1.05f, e0.z) + nr * .6f, new Vector3(e0.x, by + 1.05f, e0.z) - nr * .62f, dir * sg, KC.Krohv6, rc); }
                    }
                }
        }
        // viilkatus OBB peal: hari pikka telge pidi, otsaviilud seinte värvi, 0,35 m räästas
        void Viil(MB mb, Hoone h, float e, float rh, KC rk, Color32 rc, Color32 wc, int s, bool vaike, int stil)
        {
            var u = new Vector3(Mathf.Cos(h.oang), 0, Mathf.Sin(h.oang)); var v = new Vector3(-u.z, 0, u.x); var c = new Vector3(h.ocx, 0, h.ocz);
            float L = h.oL * .5f, W = h.oW * .5f, o = .35f, drop = o * rh / Mathf.Max(W, .5f);
            Vector3 Pt(float a, float b, float y) { return c + u * a + v * b + Vector3.up * y; }
            float ey = e - drop, top = e + rh;
            // kaks katusepoolt
            var n1 = (Vector3.up * W + v * rh).normalized; var n2 = (Vector3.up * W - v * rh).normalized;
            mb.Quad(Pt(-L - o, W + o, ey), Pt(L + o, W + o, ey), Pt(L + o, 0, top), Pt(-L - o, 0, top), n1, rk, rc, 3);
            mb.Quad(Pt(L + o, -W - o, ey), Pt(-L - o, -W - o, ey), Pt(-L - o, 0, top), Pt(L + o, 0, top), n2, rk, rc, 3);
            // räästa alune ja otsalaud (tänavalt vaadates ei paista taevas läbi)
            mb.Quad(Pt(-L - o, W + o, ey), Pt(L + o, W + o, ey), Pt(L, W, e), Pt(-L, W, e), Vector3.down, KC.Krohv6, PUIT);
            mb.Quad(Pt(L + o, -W - o, ey), Pt(-L - o, -W - o, ey), Pt(-L, -W, e), Pt(L, -W, e), Vector3.down, KC.Krohv6, PUIT);
            mb.Quad(Pt(-L - o, W + o, ey - .16f), Pt(L + o, W + o, ey - .16f), Pt(L + o, W + o, ey), Pt(-L - o, W + o, ey), v, KC.Krohv6, PUIT);
            mb.Quad(Pt(L + o, -W - o, ey - .16f), Pt(-L - o, -W - o, ey - .16f), Pt(-L - o, -W - o, ey), Pt(L + o, -W - o, ey), -v, KC.Krohv6, PUIT);
            // otsaviilud
            mb.Tri(Pt(L, -W, e), Pt(L, W, e), Pt(L, 0, top - .05f), u, KC.Krohv6, wc); mb.Tri(Pt(-L, W, e), Pt(-L, -W, e), Pt(-L, 0, top - .05f), -u, KC.Krohv6, wc);
            if (!vaike && rh > 2.2f)
            {   // viilu aken (pööning)
                foreach (var sg in new[] { 1f, -1f })
                {
                    var pc = Pt(sg * (L + .06f), 0, e + rh * .38f); var hx = v * .38f; var nn = u * sg;
                    mb.Quad(pc - hx - Vector3.up * .45f, pc + hx - Vector3.up * .45f, pc + hx + Vector3.up * .45f, pc - hx + Vector3.up * .45f, nn, KC.Krohv6, KLAAS);
                }
            }
            if (!vaike && Hs(s, 6) < .75f) Korsten(mb, Pt(L * (Hs(s, 7) - .5f) * 1.2f, W * .25f, 0), e + rh * .7f, top + .9f, s);
            // katuseaknad (kuurkatusega) pikal viilkatusel
            if (!vaike && stil != KORTER && rh > 2.3f && L > 4.2f)
                foreach (var sg in new[] { 1f, -1f })
                {
                    if (Hs(s, sg > 0 ? 33 : 34) > (stil == PUU ? .45f : .7f)) continue;
                    int nd = Mathf.Clamp(Mathf.FloorToInt(L * 2 / 6.5f), 1, 3); float dw = .75f, dh = 1.25f;
                    for (int k = 0; k < nd; k++)
                    {
                        float ua = -L + (k + .5f) * 2 * L / nd; float v0 = sg * W * .62f, y0 = e + rh * (1 - Mathf.Abs(v0) / W); float y1 = y0 + dh; if (y1 > top - .35f) continue;
                        float v1 = sg * W * (1 - (y1 + .05f - e) / rh); var vn = v * sg;
                        Vector3 F0 = Pt(ua - dw, v0, y0 - .05f), F1 = Pt(ua + dw, v0, y0 - .05f), F2 = Pt(ua + dw, v0, y1), F3 = Pt(ua - dw, v0, y1);
                        mb.Quad(F0, F1, F2, F3, vn, KC.Krohv6, wc); var ao = vn * .04f; mb.Quad(Pt(ua - dw * .7f, v0, y0 + .12f) + ao, Pt(ua + dw * .7f, v0, y0 + .12f) + ao, Pt(ua + dw * .7f, v0, y1 - .12f) + ao, Pt(ua - dw * .7f, v0, y1 - .12f) + ao, vn, KC.Aken, VALGE);
                        mb.Tri(F1, F2, Pt(ua + dw, v1, y1), u, KC.Krohv6, wc); mb.Tri(F3, F0, Pt(ua - dw, v1, y1), -u, KC.Krohv6, wc);
                        mb.Quad(Pt(ua - dw - .15f, v0 + sg * .3f, y1 - .08f), Pt(ua + dw + .15f, v0 + sg * .3f, y1 - .08f), Pt(ua + dw + .15f, v1, y1 + .12f), Pt(ua - dw - .15f, v1, y1 + .12f), (Vector3.up + vn * .25f).normalized, rk, rc);
                    }
                }
        }
        // kelpkatus OBB peal (hari L − W, otsad kolmnurgad)
        void Kelp(MB mb, Hoone h, float e, float rh, KC rk, Color32 rc, int s, bool vaike)
        {
            var u = new Vector3(Mathf.Cos(h.oang), 0, Mathf.Sin(h.oang)); var v = new Vector3(-u.z, 0, u.x); var c = new Vector3(h.ocx, 0, h.ocz);
            float L = h.oL * .5f + .3f, W = h.oW * .5f + .3f, ey = e - .3f * rh / Mathf.Max(h.oW * .5f, .5f), top = e + rh, r = Mathf.Max(0, L - W);
            Vector3 Pt(float a, float b, float y) { return c + u * a + v * b + Vector3.up * y; }
            var A = Pt(-L, -W, ey); var B = Pt(L, -W, ey); var Cc = Pt(L, W, ey); var D = Pt(-L, W, ey); var R0 = Pt(-r, 0, top); var R1 = Pt(r, 0, top);
            mb.Quad(B, A, R0, R1, (Vector3.up * W - v * rh).normalized, rk, rc, 3);
            mb.Quad(D, Cc, R1, R0, (Vector3.up * W + v * rh).normalized, rk, rc, 3);
            mb.Tri(Cc, B, R1, (Vector3.up * W + u * rh).normalized, rk, rc); mb.Tri(A, D, R0, (Vector3.up * W - u * rh).normalized, rk, rc);
            mb.Quad(B, A, D, Cc, Vector3.down, KC.Krohv6, PUIT); // räästa alune (kogu põhi, seest ei paista)
            if (!vaike && Hs(s, 6) < .6f) Korsten(mb, Pt(r * .5f, W * .2f, 0), e + rh * .6f, top + .8f, s);
        }
        // keeruline põhiplaan: kaldus servad sissepoole nihutatud hulknurgani + lame pealis
        bool Mansard(MB mb, Hoone h, float e, float rh, KC rk, Color32 rc)
        {
            float d = Mathf.Min(h.oW * .32f, 3.2f); var ins = Inset(h.p, d); if (ins == null) { d *= .5f; ins = Inset(h.p, d); } if (ins == null) return false;
            float ht = Mathf.Min(rh, d * 1.1f); var outr = Inset(h.p, -.3f) ?? h.p; int n = h.p.Length; float ey = e - .25f;
            for (int i = 0; i < n; i++)
            {
                var a = outr[i]; var b = outr[(i + 1) % n]; var a2 = ins[i]; var b2 = ins[(i + 1) % n]; var dd = b - a; var nn = new Vector3(dd.y, 0, -dd.x).normalized; var nr = (Vector3.up * d + nn * ht).normalized;
                mb.Quad(new Vector3(a.x, ey, a.y), new Vector3(b.x, ey, b.y), new Vector3(b2.x, e + ht, b2.y), new Vector3(a2.x, e + ht, a2.y), nr, rk, rc, 3);
            }
            mb.Cap(outr, ey, KC.Krohv6, PUIT, -1, true);
            mb.Cap(ins, e + ht, rk, rc); h.top = e + ht; return true;
        }
        void Flat(MB mb, Hoone h, float e, int s)
        {
            mb.Cap(h.p, e, KC.Krohv6, LAME);
            // rinnatis + katusel ventilatsioonikastid
            var ins = Inset(h.p, .3f); int n = h.p.Length;
            if (ins != null) for (int i = 0; i < n; i++) { var a = ins[i]; var b = ins[(i + 1) % n]; var dd = b - a; var nn = -new Vector3(dd.y, 0, -dd.x).normalized; mb.Quad(new Vector3(a.x, e, a.y), new Vector3(b.x, e, b.y), new Vector3(b.x, e + .45f, b.y), new Vector3(a.x, e + .45f, a.y), nn, KC.Krohv6, new Color32(150, 148, 142, 255)); }
            for (int i = 0; i < n; i++) { var a = h.p[i]; var b = h.p[(i + 1) % n]; var dd = b - a; var nn = new Vector3(dd.y, 0, -dd.x).normalized; mb.Quad(new Vector3(a.x, e, a.y), new Vector3(b.x, e, b.y), new Vector3(b.x, e + .45f, b.y), new Vector3(a.x, e + .45f, a.y), nn, KC.Krohv6, new Color32(150, 148, 142, 255)); }
            if (h.oL * h.oW > 200) for (int k = 0; k < 2; k++) { var u = new Vector3(Mathf.Cos(h.oang), 0, Mathf.Sin(h.oang)); var c = new Vector3(h.ocx, e, h.ocz) + u * (k == 0 ? -.25f : .25f) * h.oL; if (!InPoly(h.p, c.x, c.z)) continue; mb.Box(c - new Vector3(.8f, 0, .8f), c + new Vector3(.8f, 1.3f, .8f), KC.Krohv6, new Color32(170, 168, 160, 255)); }
            h.top = e + .45f;
        }
        void Varjualune(MB mb, Hoone h, float baseY)
        {
            float e = baseY + Mathf.Max(h.h, 4); mb.Cap(h.p, e, KC.Krohv6, LAME); mb.Cap(h.p, e - .1f, KC.Krohv6, PUIT, -1, true); h.top = e; h.eave = e;
        }
        void Korsten(MB mb, Vector3 c, float y0, float y1, int s)
        {
            var col = Hs(s, 8) < .5f ? new Color32(150, 72, 52, 255) : new Color32(226, 219, 205, 255); float r = .32f;
            mb.Box(new Vector3(c.x - r, y0, c.z - r), new Vector3(c.x + r, y1, c.z + r), KC.Krohv6, col); mb.Box(new Vector3(c.x - r - .06f, y1, c.z - r - .06f), new Vector3(c.x + r + .06f, y1 + .12f, c.z + r + .06f), KC.Krohv6, new Color32(90, 88, 86, 255));
        }


        // ---------- taimestik maakasutuse järgi (laadimisel ainult asukohad; võrk tükkidega koos) ----------
        void Scatter()
        {
            // (vahe m, klass → [lehtpuu, kuusk, mänd, kadakas, viljapuu] tõenäosused)
            foreach (var q in detPuud) if (HouseAt(q.x, q.y, 1.5f) == null) Add(q.x, q.y, 0, 6.5f + 3 * U.Hash((int)(q.x * 3), (int)(q.y * 3), 11), 2.1f + U.Hash((int)(q.x * 3), (int)(q.y * 3), 12)); // päris puud OSM-ist (natural=tree)
            for (int i = 0; i < puud2.Count; i++) { var q = puud2[i]; if (HouseAt(q.x, q.y, .3f) == null && !NearRoad(q.x, q.y, -.3f) && !PuuKeeld(q.x, q.y)) Add(q.x, q.y, puud2k[i], q.z, q.w); } // 30.11 päris puud ja põõsad kõrgusmudelist
            bool paris = puud2.Count > 0;
            Place(6.5f, 1, (c, h) => c == METS ? (h < .14f ? 0 : h < .58f ? 1 : h < .92f ? 2 : 255) : 255);
            Place(5f, 2, (c, h) => c == KADAKAS ? (h < .55f ? 3 : h < .6f ? 2 : 255) : 255);
            Place(9f, 3, (c, h) => c == NIIT ? (h < .16f ? 3 : h < .19f ? 0 : 255) : c == AED ? (h < .2f ? 4 : h < .25f ? 0 : 255) : c == KALMISTU && !paris ? (h < .55f ? 0 : h < .8f ? 1 : 255) : 255);
            if (!paris) { Place(8.5f, 4, (c, h) => c == PARK ? 0 : 255); Place(14f, 5, (c, h) => c == MURU && h < .5f ? 0 : 255); }
            Place(3f, 6, (c, h) => c == ROOG && h < .28f ? 5 : 255);
            // rand: roog madalas vees (rohune kallas), rahnud kivisel rannal
            float sp = 3.2f;
            for (float z = Z0 + 2; z < Z1 - 2; z += sp) for (float x = X0 + 2; x < X1 - 2; x += sp)
                {
                    float jx = x + (U.Hash(Mathf.RoundToInt(x * 3), Mathf.RoundToInt(z * 3), 91) - .5f) * sp * .8f, jz = z + (U.Hash(Mathf.RoundToInt(z * 3), Mathf.RoundToInt(x * 3), 92) - .5f) * sp * .8f;
                    int i = Mathf.Clamp(Mathf.RoundToInt((jx - X0) / GS), 0, GW), j = Mathf.Clamp(Mathf.RoundToInt((jz - Z0) / GS), 0, GH); int k = Gi(i, j);
                    float h = U.Hash(Mathf.RoundToInt(jx * 7), Mathf.RoundToInt(jz * 7), 93), stp = ShoreType(jx, jz);
                    if (!sea[k]) { if (dL[k] < 5 && stp >= .42f && stp < .7f && h < .05f && !NearRoad(jx, jz, 1.5f)) Add(jx, jz, 6); continue; }
                    float d = dW[k]; if (d > 9) continue;
                    if (stp >= .7f && d < 5 && h < .6f) Add(jx, jz, 5); else if (stp >= .42f && stp < .7f && h < .1f) Add(jx, jz, 6);
                }
        }
        void Place(float sp, int seed, System.Func<int, float, int> pick)
        {
            for (float z = Z0 + sp * .5f; z < Z1; z += sp) for (float x = X0 + sp * .5f; x < X1; x += sp)
                {
                    float jx = x + (U.Hash(Mathf.RoundToInt(x * 2), Mathf.RoundToInt(z * 2), seed) - .5f) * sp * .85f, jz = z + (U.Hash(Mathf.RoundToInt(z * 2), Mathf.RoundToInt(x * 2), seed + 50) - .5f) * sp * .85f;
                    int c = Cls(jx, jz); if (c == MERI || c == VESI || c == LINN || c == POLD || c == SILLUTIS) continue;
                    int k = pick(c, U.Hash(Mathf.RoundToInt(jx * 5), Mathf.RoundToInt(jz * 5), seed + 100)); if (k == 255) continue;
                    if (Hb(jx, jz) < Y - .05f || NearRoad(jx, jz, k == 3 ? 1.2f : 1.8f) || HouseAt(jx, jz, 2.5f) != null) continue;
                    if (puud2.Count > 0 && (k == 4 || k == 0 && c != METS)) { float q1 = U.Hash(Mathf.RoundToInt(jx * 7), Mathf.RoundToInt(jz * 7), 13), q2 = U.Hash(Mathf.RoundToInt(jx * 7), Mathf.RoundToInt(jz * 7), 14); Add(jx, jz, 0, k == 4 ? 3.4f + q1 * 1.6f : 6.5f + q1 * 4, k == 4 ? 1.4f + q2 * .7f : 2.1f + q2 * 1.3f); } // 02.12 lehekaartidega, mitte klots
                    else if (c == METS && k < 3 && jx * jx + jz * jz < 620 * 620 && MetsaServ(jx, jz)) { float q1 = U.Hash(Mathf.RoundToInt(jx * 7), Mathf.RoundToInt(jz * 7), 13), q2 = U.Hash(Mathf.RoundToInt(jx * 7), Mathf.RoundToInt(jz * 7), 14); Add(jx, jz, k, (k == 0 ? 8 : 10) + q1 * 5, (k == 0 ? 2.6f : 2.1f) + q2 * 1.2f); } // 03.12 metsa serv päris puudega, sisu lihtne
                    else Add(jx, jz, k);
                }
        }
        bool MetsaServ(float x, float z) { for (int i = 0; i < 8; i++) { float a = i * .785f; if (Cls(x + Mathf.Cos(a) * 13, z + Mathf.Sin(a) * 13) != METS) return true; } return false; }
        void Add(float x, float z, int k, float h = 0, float cr = 0)
        {
            if (PuuKeeld(x, z)) return;
            if ((k == 0 || k == 9) && h > 0 && cr < h * .19f) { h = Mathf.Min(h, cr * 5.5f + 3); cr = Mathf.Max(cr, h * .2f); } // 03.12 kitsas tipp suurema puu küljes: mitte palm
            var p = new Puu { x = x, z = z, k = (byte)k, h = h, cr = cr, r = U.Hash(Mathf.RoundToInt(x * 3), Mathf.RoundToInt(z * 3), 9) }; cTree[Ch(x, z)].Add(p); Trees++;
            float tr = k == 3 ? .45f : k == 5 ? 0 : k == 6 ? (.8f + p.r) * .9f : k == 7 ? cr * .75f : .45f; if (tr > 0) { int b = Bz(z) * bnx + Bx(x); if (tb[b] == null) tb[b] = new List<Vector3>(); tb[b].Add(new Vector3(x, z, tr)); }
        }
        static readonly Color32 KOOR = new Color32(200, 194, 186, 255), MANNIKOOR = new Color32(176, 122, 92, 255), KUUSK = new Color32(108, 138, 120, 255), MAND = new Color32(176, 206, 164, 255), KADAK = new Color32(46, 68, 54, 255), ROOGC = new Color32(226, 222, 150, 255), RAHN = new Color32(176, 174, 168, 255);
        public static bool TalvVesi { get { return TalvPuud && !Env.Hide("talvvesi"); } }
        /// O-328: talvine meri ja vallikraav (Vesi-varjutaja joonistab madalasse vette ja linnuse ümber jää)
        public static void TalvineMeri(MeshRenderer mr)
        {
            var sh = Resources.Load<Shader>("K/Vesi"); if (mr == null || I == null || sh == null || !sh.isSupported) return;
            const int N = 512; float W = I.Extent * 2 + 300, x0 = I.Center.x - W / 2, z0 = I.Center.y - W / 2; var px = new Color32[N * N];
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float h = H(x0 + (i + .5f) * W / N, z0 + (j + .5f) * W / N); byte b = (byte)Mathf.Clamp(Mathf.RoundToInt((10 - h) / 20f * 255), 0, 255); px[j * N + i] = new Color32(b, b, b, 255); }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false, true) { name = "linna_sygavus", wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(false, true);
            var m = new Material(sh) { name = "linna_meri_talv" }; m.SetTexture("_DepthMap", t); m.SetVector("_MapRect", new Vector4(x0, z0, W, 0)); m.SetFloat("_Lines", .25f);
            var mt = KAtlas.Loe("meri"); if (mt != null) m.SetTexture("_BaseMap", mt); mr.sharedMaterial = m;
        }
        const byte OKAS = 200;   // lehekaardi alfa: okaspuu — talvel vähem lund (KuresLeht)
        static bool TalvPuud { get { return AastaAeg == 0 && !Env.On("lehes"); } }
        static readonly Color32 RAAGUS = new Color32(126, 114, 104, 255);
        void TreeNear(MB mb, Puu q)
        {
            float g = Hb(q.x, q.z); var p = new Vector3(q.x, g, q.z); float s = .85f + q.r * .5f;
            if (q.h > 0) { TreeReal(mb, q, p); return; }
            if (Env.On("vanamets") ? TalvPuud && (q.k == 0 || q.k == 4) : lehtMB != null && (q.k <= 2 || q.k == 4))
            {   // O-330: mõõtmata metsapuu saab kõrguse ja võra, siis sama kuju mis linna puudel (hõredam, metsas on neid palju)
                q.h = (q.k == 1 ? 10.5f : q.k == 2 ? 12f : q.k == 4 ? 4f : 9.5f) * s; q.cr = (q.k == 1 ? 2.3f : q.k == 2 ? 3f : q.k == 4 ? 1.8f : 3f) * s; hore = true; TreeReal(mb, q, p); hore = false; return;
            }
            switch (q.k)
            {
                case 0:
                    {
                        mb.Cyl(p, .28f * s, 4.2f * s, 6, KC.Koor, KOOR);
                        var lc = LEHT[(int)(q.r * LEHT.Length) % LEHT.Length]; var lk = KC.LehtKevad; // 01.12 sama kevadlehestik mis päris puudel
                        mb.Lump(p + Vector3.up * 6.2f * s, new Vector3(3.3f, 3.0f, 3.3f) * s, 7, lk, lc, (int)(q.r * 1000)); if (Cls(q.x, q.z) != METS) mb.Lump(p + new Vector3(1.4f, 7.9f, .6f) * s, new Vector3(2.2f, 2.0f, 2.2f) * s, 6, lk, lc, (int)(q.r * 1000) + 3);
                        break;
                    }
                case 1: mb.Cyl(p, .22f * s, 2.2f * s, 4, KC.Koor, KOOR); mb.Cone(p + Vector3.up * 1.3f * s, 2.5f * s, 6.2f * s, 7, KC.LehtTume, KUUSK); mb.Cone(p + Vector3.up * 4.6f * s, 1.8f * s, 5.2f * s, 7, KC.LehtTume, KUUSK); break;
                case 2: mb.Cyl(p, .24f * s, 9.5f * s, 5, KC.Koor, MANNIKOOR); mb.Ball(p + Vector3.up * 10.4f * s, new Vector3(3f, 1.7f, 3f) * s, 7, KC.LehtTume, MAND); mb.Ball(p + new Vector3(1.2f, 9.3f, -.8f) * s, new Vector3(1.8f, 1.1f, 1.8f) * s, 6, KC.LehtTume, MAND); break;
                case 3:
                    {
                        float h1 = Hs((int)(q.x * 13 + q.z * 7), 1), hh = .9f + h1 * h1 * 2.8f; int nk = 1 + (int)(Hs((int)(q.x * 7 + q.z * 11), 2) * 2.99f);
                        for (int i = 0; i < nk; i++) { float a = i * 2.4f + q.r * 9, ra = i == 0 ? 0 : .3f + .3f * Hs((int)q.x, i), hi = hh * (i == 0 ? 1 : .45f + .4f * Hs((int)q.z, i)), rr = .22f + hi * .14f; var c = p + new Vector3(Mathf.Cos(a) * ra, -.1f, Mathf.Sin(a) * ra); var kc = i == 0 ? KADAK : new Color32(40, 58, 46, 255);
                            if (lehtMB == null) { mb.Cone(c, rr, hi, 6, KC.Krohv6, kc); continue; }
                            mb.Cone(c, rr * .7f, hi * .9f, 5, KC.Krohv6, kc); // O-331: kadakas = tume tuum + peen okaskate (atlase lehelahter oli kollakasroheline)
                            lehtMB.Lehed(c + Vector3.up * hi * .44f, new Vector3(rr * .95f, hi * .48f, rr * .95f), 7 + (int)(hi * 4), new Color32(kc.r, (byte)(kc.g + 14), kc.b, OKAS), (int)(q.r * 997) + i, .2f + rr * .35f); }
                        break;
                    }
                case 4: mb.Cyl(p, .14f, 1.7f, 4, KC.Koor, KOOR); mb.Ball(p + Vector3.up * 2.7f, new Vector3(1.9f, 1.5f, 1.9f) * s, 7, KC.LehtTume, new Color32(214, 236, 190, 255)); break;
                case 5:
                    {   // O-331 roog: 7 peenikest kõrt eri pikkuse ja kaldega, iga teise tipus pruunikas pööris; talvel kuiv õlgkollane (mitte kollakasroheline koonus)
                        float hh = 1.5f + q.r * .7f; var b0 = new Vector3(q.x, Mathf.Max(g, -.6f), q.z); bool kuiv = AastaAeg == 0;
                        var rc = kuiv ? (q.r < .5f ? new Color32(190, 164, 112, 255) : new Color32(168, 140, 96, 255)) : (q.r < .5f ? new Color32(132, 150, 82, 255) : new Color32(156, 158, 92, 255)); var pc = kuiv ? new Color32(132, 108, 84, 255) : new Color32(126, 96, 80, 255);
                        for (int i = 0; i < 7; i++)
                        {
                            float a = i * 2.4f + q.r * 9, ra = .06f + .42f * Hs((int)(q.x * 9), i), bh = hh * (.6f + .4f * Hs((int)(q.z * 9), i)); var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var nr = new Vector3(-u.z, 0, u.x); var dd = u * .028f;
                            var p0 = b0 + u * ra; var top = p0 + Vector3.up * bh + new Vector3(Mathf.Cos(a * 1.7f), 0, Mathf.Sin(a * 1.3f)) * bh * .16f;
                            mb.Quad(p0 - dd, p0 + dd, top + dd * .35f, top - dd * .35f, nr, KC.Krohv6, rc); mb.Quad(p0 + dd, p0 - dd, top - dd * .35f, top + dd * .35f, -nr, KC.Krohv6, rc);
                            if ((i & 1) == 0) { var t1 = top + Vector3.up * .24f + u * .05f; mb.Quad(top - dd * .5f, top + dd * 2.2f, t1 + dd * .6f, t1 - dd * .6f, nr, KC.Krohv6, pc); mb.Quad(top + dd * 2.2f, top - dd * .5f, t1 - dd * .6f, t1 + dd * .6f, -nr, KC.Krohv6, pc); }
                        }
                        break;
                    }
                case 6: { float r = (.8f + q.r) * 1.1f; mb.Ball(p + Vector3.up * (r * .2f), new Vector3(r, r * .62f, r * .85f), 6, KC.Kivisein, RAHN); break; }
            }
        }
        // 30.11 päris puu (nDSM kõrgus + võra raadius): lehtpuu = 1–2 palli, okaspuu = koonused, põõsas = madal pall; toon varieerub
        static readonly Color32[] LEHT = { new Color32(255, 222, 214, 255), new Color32(236, 212, 200, 255), new Color32(255, 214, 178, 255), new Color32(220, 206, 196, 255), new Color32(246, 226, 206, 255) }; // 02.12 kaldfoto: noor leht on oliivikam, mitte neoonroheline; × LehtKevad (#78ad46)
        void TreeReal(MB mb, Puu q, Vector3 p)
        {
            float h = q.h, cr = q.cr, v = q.r; var lc = LEHT[(int)(v * LEHT.Length) % LEHT.Length];
            bool talv = TalvPuud, parn = q.k == 9 && (p.x + 20) * (p.x + 20) + p.z * p.z < 62 * 62;   // parn = keskväljaku vana pärn (O-321)
            if (q.k == 9 && (AastaAeg != 0 || !parn)) q.k = 0; // 03.12 suvefotodel on kõik puud lehes
            if (talv && q.k != 1 && q.k != 2 && q.k != 7) q.k = 9;   // O-328: talvel on kõik lehtpuud raagus, mitte valged lehepallid
            if (q.k == 7)
            {   // põõsas: lame pall (vahel kaks), maapinnal
                float hh = Mathf.Max(1.0f, Mathf.Min(h, 2.4f)); var bc = new Color32((byte)(lc.r * .82f), (byte)(lc.g * .88f), (byte)(lc.b * .8f), 255);
                var pr = new Vector3(cr, hh * .55f, cr * (.8f + .3f * v)); var pc = p + Vector3.up * hh * .45f; if (lehtMB == null) { mb.Lump(pc, pr, 6, KC.LehtTume, Lighter(bc, 1.25f), (int)(v * 1000)); return; }
                mb.Lump(pc, pr * .64f, 5, KC.LehtKevad, new Color32((byte)(bc.r * .5f), (byte)(bc.g * .54f), (byte)(bc.b * .48f), 255), (int)(v * 1000)); lehtMB.Lehed(pc, pr, 12, new Color32((byte)(bc.r * .82f), (byte)(bc.g * .9f), (byte)(bc.b * .85f), 255), (int)(v * 1000), Mathf.Clamp(Mathf.Min(cr, hh) * .6f, .4f, 1.1f));
                return;
            }
            if (q.k == 1 || q.k == 2)
            {   // kuusk / mänd: tüvi + 2 koonust
                if (q.k == 1 && lehtMB != null && (hore || q.x * q.x + q.z * q.z < 600 * 600))
                {   // 02.12 kuusk: neli kitsast koonust südamikuks, peal rippuvad oksakaardid ringidena
                    mb.Cyl(p, .1f + h * .012f, h * .2f, 5, KC.Koor, KOOR); var sk = new Color32(40, 58, 46, 255); for (int i = 0; i < 3; i++) mb.Cone(p + Vector3.up * h * (.1f + i * .27f), cr * (.74f - .2f * i) * (hore ? .72f : 1), h * (.45f - .03f * i), 6, KC.LehtTume, sk);
                    int rd = hore ? 7 : Mathf.Clamp(Mathf.RoundToInt(h * 1.1f), 5, 9); for (int r = 0; r < rd; r++) { float f = r / (float)rd, ro = cr * (1 - f) * 1.02f + .12f, y = h * (.12f + .8f * f); int n = hore ? 5 : Mathf.Max(4, 8 - r / 2); for (int i = 0; i < n; i++) { float a = (i + r * .5f) * 6.283f / n + v * 9; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = new Vector3(-d.z, 0, d.x); float g = .55f + .3f * f + .18f * Hs((int)(v * 999), r * 9 + i); lehtMB.Kaart(p + Vector3.up * y + d * ro * .55f, s * ro * .62f, (d * .86f - Vector3.up * .42f) * ro * .62f, (d + Vector3.up * .7f).normalized, i & 1, new Color32((byte)(72 * g), (byte)(112 * g), (byte)(92 * g), OKAS)); } }
                    return;
                }
                if (q.k == 2 && lehtMB != null && (hore || q.x * q.x + q.z * q.z < 600 * 600))
                {   // 02.12 mänd: sirge punakas tüvi ja 6 lamedat okkapilve eri kõrgustel, mitte kaks koonust
                    float mr = Mathf.Min(cr, h * .22f); mb.Cyl(p, .14f + h * .012f, h * .5f, 6, KC.Koor, KOOR); mb.Cyl(p + Vector3.up * h * .49f, .1f + h * .007f, h * .42f, 5, KC.Koor, MANNIKOOR);
                    for (int i = 0; i < 7; i++) { float f = i / 6f, a = i * 2.4f + v * 9; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float ro = mr * (i == 6 ? 0 : .62f - .2f * f); var c = p + d * ro + Vector3.up * h * (.56f + .38f * f); var rr2 = new Vector3(mr * (.62f - .16f * f), h * .07f, mr * (.62f - .16f * f)); if (i < 6) Haru(mb, p + Vector3.up * h * (.5f + .36f * f), c, .07f, .04f, MANNIKOOR); mb.Lump(c, rr2 * .7f, 5, KC.LehtTume, new Color32(44, 62, 46, 255), i + (int)(v * 99)); lehtMB.Lehed(c, rr2, 13, new Color32(58, 90, 70, OKAS), i + (int)(v * 999), Mathf.Clamp(mr * .42f, .6f, 1.6f)); }
                    return;
                }
                float tb = h * (q.k == 2 ? .55f : .12f); mb.Cyl(p, .12f + h * .012f, tb + .3f, 4, KC.Koor, q.k == 2 ? MANNIKOOR : KOOR);
                var cc = q.k == 2 ? MAND : KUUSK; mb.Cone(p + Vector3.up * tb, cr, (h - tb) * .62f, 7, KC.LehtTume, cc); mb.Cone(p + Vector3.up * (tb + (h - tb) * .38f), cr * .72f, (h - tb) * .62f, 7, KC.LehtTume, cc);
                return;
            }
            if (q.k == 9)
            {   // 01.12 raagus puu: oksaskelett (tüvi → 5 harust → 3 peenharu), iga haru kaks risti ahenevat lindi; harude otstes väike peenoksapilv
                if (parn) { Parn(mb, p, h, cr, (int)(v * 1000)); return; }
                float chh = Mathf.Min(cr * 1.7f, h * .62f), tr = h - chh; var bc = new Color32(150, 140, 128, 255); var tc = new Color32(124, 114, 104, 255); // 02.12 koor hallikam, oli peaaegu must
                Haru(mb, p, p + Vector3.up * (tr + chh * .44f), .12f + h * .013f, .08f + h * .006f, KOOR);
                for (int b = 0; b < 5; b++)
                {
                    float a = (b * 72 + v * 300) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var s0 = p + Vector3.up * (tr + chh * (.05f + .08f * b));
                    var s1 = s0 + d * cr * .55f + Vector3.up * chh * .5f; Haru(mb, s0, s1, .07f + h * .004f, .04f, bc);
                    for (int c = 0; c < 3; c += talv ? 2 : 1)
                    {
                        float a2 = a + (c - 1) * .7f; var d2 = new Vector3(Mathf.Cos(a2), 0, Mathf.Sin(a2)); var s2 = s1 + d2 * cr * .4f + Vector3.up * chh * (.25f + .1f * c);
                        Haru(mb, s1, s2, .045f, .026f, bc, true);
                        if (lehtMB != null)
                        {
                            var dv = (s2 - s1).normalized; var sv = Vector3.Cross(dv, Vector3.up).normalized; var tv = Vector3.Cross(sv, dv); float L2 = cr * (.36f + .1f * c * .5f); var kc = new Color32(186, 188, 190, 255); var nl = (int)(v * 37) % 5 < 2 ? new Color32(255, 216, 150, 255) : new Color32(236, 214, 160, 255); /* noored lehed raos: raagus ja lehes puud samast kevadest */ var cc = s1 + dv * L2 * .98f; bool pg = ((b + c) & 1) != 0;
                            lehtMB.Kaart(cc, sv * L2 * .85f, dv * L2, Vector3.up, 2 + ((b + c) & 1), kc, pg); lehtMB.Kaart(cc + dv * L2 * .25f, tv * L2 * .85f, dv * L2, Vector3.up, 3 - ((b + c) & 1), kc, !pg); if (!talv) lehtMB.Kaart(cc + dv * L2 * .1f + Vector3.up * L2 * .12f, (sv + tv * (pg ? .7f : -.7f)).normalized * L2 * .62f, dv * L2 * .72f, Vector3.up, (b + c) & 1, nl, pg);
                        }
                        else for (int t = 0; t < 2; t++) { float a3 = a2 + (t - .5f) * 1.1f + v; var s3 = s2 + new Vector3(Mathf.Cos(a3), 0, Mathf.Sin(a3)) * cr * .22f + Vector3.up * chh * (.08f + .07f * t); Haru(mb, s2, s3, .028f, .016f, tc, true); }
                    }
                }
                return;
            }
            float ch = Mathf.Max(Mathf.Min(cr * 1.7f, h * .62f), Mathf.Min(h * .7f, cr * 3.4f)); /* 02.12 kitsas kõrge puu: piklik võra, mitte pulgakomm */ float trunk = h - ch; mb.Cyl(p, .1f + h * .014f, trunk + ch * .3f, 5, KC.Koor, KOOR);
            var cen = p + Vector3.up * (trunk + ch * .5f); int sd = (int)(v * 1000); var rr = new Vector3(cr, ch * .5f, cr * (.85f + .25f * v)); if (lehtMB == null) { mb.Lump(cen, rr, 7, KC.LehtKevad, lc, sd); return; }
            mb.Lump(cen, rr * .74f, 5, KC.LehtKevad, new Color32((byte)(lc.r * .5f), (byte)(lc.g * .56f), (byte)(lc.b * .5f), 255), sd);
            lehtMB.Lehed(cen, rr, cr > 5 ? 46 : cr > 3 ? 30 : cr > 1.8f ? 24 : 16, lc, sd, Mathf.Clamp(Mathf.Min(cr, ch * .5f) * .62f, .55f, 2.9f) * (cr > 3 ? 1.05f : 1.15f));
        }
        // 02.12 lehe- ja oksakaardid: oma võrk ja materjal tüki kohta (+1 joonistuskutse)
        bool hore; MB lehtMB; static Material lehtMat; static bool lehtOtsitud;
        static Material LehtMat()
        {
            if (lehtOtsitud) return lehtMat; lehtOtsitud = true; var ta = Resources.Load<TextAsset>("Kures/leht"); var sh = Resources.Load<Shader>("K/KuresLeht"); if (ta == null || sh == null || !sh.isSupported) { Debug.Log("[K] lehekaardid puudu"); return null; }
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "leht", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 }; t.LoadImage(ta.bytes, true); lehtMat = new Material(sh) { name = "kures_leht" }; lehtMat.SetTexture("_BaseMap", t); return lehtMat;
        }
        /// 02.12 keskväljaku vana raagus pärn (Rene Mitti fotod): jäme lühike tüvi, püstised peaharud, tihe peenoksastik, all pinnasering kivirandiga
        void Parn(MB mb, Vector3 p, float h, float cr, int seed)
        {
            var kt = new Color32(44, 40, 37, 255); var ko = new Color32(52, 46, 42, 255); var kp = new Color32(70, 62, 56, 255); float r = .16f + h * .012f, th = h * .24f;
            mb.Cyl(p, r * 1.18f, .5f, 7, KC.Koor, kt); mb.Cyl(p, r, th, 7, KC.Koor, kt); int n = 0;
            System.Action<Vector3, Vector3, float, float, int> kasva = null;
            kasva = (a, d, L, w, g) =>
            {
                var b = a + d * L; Haru(mb, a, b, w, w * .62f, g < 2 ? kt : g == 2 ? ko : kp, g >= 3); if (g >= 4 || n > 420) return; n++;
                int c = g == 0 ? 3 : g == 1 ? 3 : g == 2 ? 3 : 3; var s1 = Vector3.Cross(d, Vector3.up); if (s1.sqrMagnitude < 1e-3f) s1 = Vector3.right; s1.Normalize(); var s2 = Vector3.Cross(d, s1);
                for (int i = 0; i < c; i++)
                {
                    float an = i * 6.283f / c + Hs(seed + n, i) * 1.9f, k = (g == 0 ? .34f : .5f) + Hs(seed + n, i + 9) * .35f; var dd = (d + (s1 * Mathf.Cos(an) + s2 * Mathf.Sin(an)) * k + Vector3.up * (g < 2 ? .12f : .03f)).normalized;
                    kasva(a + d * L * (i == 0 ? 1 : .62f + .3f * Hs(seed + n, i + 20)), dd, L * (.6f + .18f * Hs(seed + n, i + 30)), Mathf.Max(w * .58f, .018f), g + 1);
                }
            };
            for (int i = 0; i < 4; i++) { float an = i * 1.571f + Hs(seed, i) * 1.1f; var d = (Vector3.up + new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * (.28f + .3f * Hs(seed, i + 5)) * Mathf.Clamp(cr / 5f, .6f, 1.3f)).normalized; kasva(p + Vector3.up * (th - .15f), d, h * .27f, r * .56f, 0); }
            if (InPoly(PLATS, p.x, p.z))
            {
                var c = new Vector2(p.x, p.z); var ex = new Vector2(.6f, .8f); var ey = new Vector2(-.8f, .6f); const float A = 1.15f, B = .85f; var rant = new Color32(150, 142, 136, 255);
                RibQuad(mb, c - ex * A - ey * A, c + ex * A - ey * A, c + ex * A + ey * A, c - ex * A + ey * A, .03f, 11, rant); RibQuad(mb, c - ex * B - ey * B, c + ex * B - ey * B, c + ex * B + ey * B, c - ex * B + ey * B, .045f, -1, Lin(new Color32(98, 88, 76, 255)));
            }
        }
        void TreeFar(MB mb, Puu q)
        {
            if (q.h > 0)
            {
                if (q.k == 9 && (q.x + 20) * (q.x + 20) + q.z * q.z >= 62 * 62) q.k = 0; if (q.k == 7 || q.h < 5) return; var p0 = new Vector3(q.x, Hb(q.x, q.z), q.z);
                if (q.k == 1 || q.k == 2) { mb.Cone(p0 + Vector3.up * q.h * .1f, q.cr, q.h * .9f, 4, KC.LehtTume, KUUSK); return; }
                float ch = Mathf.Max(Mathf.Min(q.cr * 1.7f, q.h * .62f), Mathf.Min(q.h * .7f, q.cr * 3.4f)); var c0 = p0 + Vector3.up * (q.h - ch * .5f); var lc = LEHT[(int)(q.r * LEHT.Length) % LEHT.Length];
                if (TalvPuud) { mb.Cyl(p0, .2f, q.h - ch * .7f, 3, KC.Koor, KOOR); mb.Cone(c0, q.cr * .68f, ch * .48f, 5, KC.Koor, RAAGUS); mb.Cone(c0, q.cr * .68f, -ch * .4f, 5, KC.Koor, RAAGUS); return; }
                var kk = q.k == 9 ? KC.Krohv6 : KC.LehtKevad; if (q.k == 9) { var c1 = c0 + Vector3.up * ch * .1f; mb.Cone(c1, q.cr * .8f, ch * .4f, 5, kk, new Color32(74, 86, 44, 255)); mb.Cone(c1, q.cr * .8f, -ch * .4f, 5, kk, new Color32(74, 86, 44, 255)); return; } if (q.k == 9) lc = new Color32(74, 86, 44, 255);
                mb.Cone(c0, q.cr, ch * .5f, 5, kk, lc); mb.Cone(c0, q.cr, -ch * .5f, 5, kk, lc); return;
            }
            if (q.k >= 3 && q.k != 4) return; var p = new Vector3(q.x, Hb(q.x, q.z), q.z); float s = .85f + q.r * .5f;
            if (TalvPuud && q.k != 1 && q.k != 2) { var c2 = p + Vector3.up * 6f * s; mb.Cyl(p, .2f, 4.2f * s, 3, KC.Koor, KOOR); mb.Cone(c2, 2.2f * s, 3.4f * s, 5, KC.Koor, RAAGUS); mb.Cone(c2, 2.2f * s, -2.6f * s, 5, KC.Koor, RAAGUS); return; }
            if (q.k == 1) mb.Cone(p + Vector3.up * 1f * s, 2.5f * s, 9.5f * s, 4, KC.LehtTume, KUUSK);
            else if (q.k == 2) { mb.Cone(p + Vector3.up * 10.4f * s, 3f * s, 1.8f * s, 4, KC.LehtTume, MAND); mb.Cone(p + Vector3.up * 10.4f * s, 3f * s, -1.6f * s, 4, KC.LehtTume, MAND); }
            else { var c = p + Vector3.up * 6f * s; float r = 3.2f * s; mb.Cone(c, r, 3f * s, 5, KC.LehtTume, new Color32(205, 228, 190, 255)); mb.Cone(c, r, -3.2f * s, 5, KC.LehtTume, new Color32(205, 228, 190, 255)); }
        }

        // ---------- 30.11 tänavadetailid OSM-ist ----------
        static readonly Color32 VMUST = new Color32(9, 10, 10, 255), MUST_METALL = new Color32(52, 56, 58, 255), PINK = new Color32(150, 104, 70, 255), LATERN = new Color32(255, 238, 196, 255);
        static readonly Dictionary<string, Color32> SILDIV = new Dictionary<string, Color32> { { "cafe", new Color32(122, 70, 46, 255) }, { "restaurant", new Color32(110, 30, 36, 255) }, { "pub", new Color32(60, 36, 24, 255) }, { "bank", new Color32(30, 60, 110, 255) }, { "pharmacy", new Color32(30, 120, 70, 255) }, { "hotel", new Color32(40, 50, 90, 255) }, { "museum", new Color32(90, 74, 50, 255) } };
        // 02.12 keskväljaku mööbel Rene Mitti 360° fotodelt (autori loal), kohad kaamera asendist arvutatud: kaarlambid, valged lillekastid, tähekujulised pingid
        static readonly float[,] V_LAMP = { { -26.0f, -2.9f }, { -37.4f, -36.0f }, { -19.5f, -20.3f }, { -36.4f, -6.6f }, { -21.8f, 14.2f }, { -14.4f, 4.7f }, { -14.6f, -5.2f } };
        static readonly float[,] V_KAST = { { -28.4f, -12.9f }, { -31.9f, -23.2f }, { -10.7f, -19.1f }, { -23.8f, 8.9f }, { -21.2f, 16.3f }, { -19.2f, 18.7f }, { -16.3f, 22.7f } };
        static readonly float[,] V_PINK = { { -32.2f, -18.2f, 1.95f }, { -33.0f, -15.0f, 1.45f }, { -27.2f, -7.4f, .55f }, { -26.2f, .6f, .2f }, { -17.2f, -18.9f, .5f } };
        void ValjakuMoobel()
        {
            Detailid.RemoveAll(d => d.line == null && (d.k == 1 || d.k == 0) && (d.p - new Vector2(-28, 0)).sqrMagnitude < 24 * 24); // vanad OSM-i pingid samas kohas
            for (int i = 0; i < V_LAMP.GetLength(0); i++) Detailid.Add(new Det { k = 8, p = new Vector2(V_LAMP[i, 0], V_LAMP[i, 1]), a = i * 1.3f });
            for (int i = 0; i < V_KAST.GetLength(0); i++) Detailid.Add(new Det { k = 9, p = new Vector2(V_KAST[i, 0], V_KAST[i, 1]) });
            for (int i = 0; i < V_PINK.GetLength(0); i++) Detailid.Add(new Det { k = 10, p = new Vector2(V_PINK[i, 0], V_PINK[i, 1]), a = V_PINK[i, 2] });
            Detailid.Add(new Det { k = 11, p = new Vector2(-30.2f, 18.8f) });
            // O-321 (Mapillary 2024–2026): kohvikute päikesevarjud vaekoja ees ja Tallinna tn ääres, sinine suunaviit Raekoja tn nurgal
            foreach (var v in new[] { new Vector2(-14.1f, 45.4f), new Vector2(-16.2f, 49.4f), new Vector2(-18.2f, 53.4f), new Vector2(10, 24), new Vector2(13.5f, 28) }) Detailid.Add(new Det { k = 31, p = v, a = v.x > 0 ? .75f : 2.03f }); FassaadiKirjad(); // vaekoja Tallinna tn poolsel küljel: lõunafassaadi ees varjaks Klotsu alguskaamerat, läänekülg on naabermaja vastas
            Detailid.Add(new Det { k = 32, p = new Vector2(-12.5f, -20.5f), a = .4f });
            ValjakudLisa(); Detailid.Add(new Det { k = 22, p = new Vector2(98.4f, -89.6f), a = 1.9f }); Detailid.Add(new Det { k = 23, p = new Vector2(-132.9f, -263.3f), a = .6f }); Detailid.Add(new Det { k = 23, p = new Vector2(31, 33.7f), a = 2.28f }); Detailid.Add(new Det { k = 20, p = new Vector2(535, 245) }); Detailid.Add(new Det { k = 19, p = new Vector2(269.5f, 440f) }); Detailid.Add(new Det { k = 18, p = new Vector2(-726.6f, -626.4f) }); Detailid.Add(new Det { k = 17, p = new Vector2(-264, -534) }); Detailid.Add(new Det { k = 16, p = new Vector2(264, -240) });
            Detailid.Add(new Det { k = 12, p = new Vector2(62, -62), nimi = "SAAREMAA  KAUBAMAJA" }); Detailid.RemoveAll(d => d.line == null && d.k == 0 && ((d.p - new Vector2(131, -95)).sqrMagnitude < 81 || InPoly(PN_SKIP, d.p.x, d.p.y))); Detailid.Add(new Det { k = 13, p = new Vector2(150, -100) }); Detailid.Add(new Det { k = 14, p = new Vector2(-60, -65) }); foreach (var lk in new[] { new Vector2(45.2f, 50.6f), new Vector2(48.6f, 54f), new Vector2(20.3f, 53.6f), new Vector2(7.9f, 46f), new Vector2(11.6f, 49f), new Vector2(31.2f, 41.8f), new Vector2(34.3f, 43.6f) }) Detailid.Add(new Det { k = 15, p = lk });
            if (tb != null) foreach (var q in new[] { new Vector3(83.2f, -63.4f, 1.7f), new Vector3(81.4f, -64.9f, .9f), new Vector3(86.2f, -60.6f, .7f) }) { int b = Bz(q.y) * bnx + Bx(q.x); if (tb[b] == null) tb[b] = new List<Vector3>(); tb[b].Add(q); }
        }
        /// kõrreliste / männioksa puhmas: kitsad kolmnurgad keskelt lehvikuna välja (foto: kastides kuivad kõrred, pingis madal mänd)
        void Korred(MB mb, Vector3 c, float R, float H, int n, Color32 all, Color32 ulal, int seed)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f + Hs(seed, i) * .8f, k = .25f + .75f * Hs(seed + 7, i); var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var w = new Vector3(-u.z, 0, u.x) * .05f; var b = c + u * R * .25f * k; var t = c + u * R * k + Vector3.up * H * (1.1f - .55f * k) * (.8f + .4f * Hs(seed + 3, i));
                var nr = Vector3.Cross(w, t - b).normalized; if (nr.y < 0) nr = -nr; var col = Color32.Lerp(all, ulal, Hs(seed + 5, i)); mb.Tri(b - w, b + w, t, nr, KC.Krohv6, col); mb.Tri(b + w, b - w, t, nr, KC.Krohv6, col);
            }
        }
        // 02.12 Raekoja tn 6 ümbrus (Maa-ameti kaldfotode 2024 järgi; fassaadid joonistatud: tools/kuressaare/joonis.py)
        static readonly Vector2 RK_A = new Vector2(66.73f, -72.25f), RK_D = new Vector2(-.8716f, .4905f), RK_N = new Vector2(.491f, .871f); // Kaubamaja põhjaseina idanurk, suund, normaal
        void PeenraPoosas(MB mb, Vector3 c, float r, float h, Color32 col, int seed)
        {
            if (TalvPuud) { mb.Lump(c + Vector3.up * h * .28f, new Vector3(r * .8f, h * .34f, r * .8f), 5, KC.Koor, new Color32(170, 158, 146, 255), seed); return; }
            var rr = new Vector3(r, h * .55f, r); var pc = c + Vector3.up * h * .42f; mb.Lump(pc, rr * (lehtMB != null ? .78f : 1), 5, KC.LehtTume, new Color32((byte)(col.r * .6f), (byte)(col.g * .6f), (byte)(col.b * .6f), 255), seed); if (lehtMB != null) lehtMB.Lehed(pc, rr, 11, col, seed, Mathf.Min(r, h) * .62f);
        }
        /// 02.12 Vabadussõja monumendi haljak Lossi tn alguses (Maa-ameti kaldfoto 2024-05): ümar sõelmeplats, graniidist alus pronksfiguuriga, neli lipuvarrast
        void Monument(MB mb)
        {
            var sole = new Color32(214, 206, 188, 255); var gr = Lin(new Color32(140, 132, 126, 255)); var pr = Lin(new Color32(62, 66, 58, 255)); var c = new Vector2(-59.2f, -63.6f);
            for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9, b = (i + 1) * Mathf.PI / 9; Vector2 A = c + new Vector2(Mathf.Cos(a) * 4.4f, Mathf.Sin(a) * 3.3f), B = c + new Vector2(Mathf.Cos(b) * 4.4f, Mathf.Sin(b) * 3.3f); RibQuad(mb, c, A, B, c, .05f, 12, sole); }
            float g = GY(new Vector2(-60, -64)); var p = new Vector3(-60, g, -64); var u = new Vector3(.87f, 0, -.49f); var f = new Vector3(.49f, 0, .87f);
            {   // O-326: fotol (2024-08) on siin suur punakaspruun rändrahn reljeeftahvliga, mitte büst postamendil
                var k1 = Lin(new Color32(150, 114, 100, 255)); var k2 = Lin(new Color32(132, 100, 90, 255));
                mb.Lump(p + Vector3.up * .25f, new Vector3(1.45f, .55f, 1.15f), 9, KC.Kai, Lin(new Color32(150, 144, 136, 255)), 17);
                mb.Lump(p + Vector3.up * 1.25f, new Vector3(1.0f, 1.25f, .72f), 9, KC.Kai, k1, 23); mb.Lump(p + Vector3.up * 2.35f + u * .12f, new Vector3(.66f, .85f, .52f), 8, KC.Kai, k2, 31);
                mb.OBox(p + f * .78f, u, .36f, .05f, g + .95f, g + 1.75f, KC.Krohv6, pr); mb.Ball(p + f * .86f + Vector3.up * 1.5f, new Vector3(.16f, .2f, .05f), 7, KC.Krohv6, pr);
                mb.OBox(p + u * .12f, u, .05f, .05f, g + 3.05f, g + 3.55f, KC.Metall, pr); mb.OBox(p + u * .12f, u, .24f, .04f, g + 3.3f, g + 3.38f, KC.Metall, pr);
            }
            var LP = new[] { new Vector2(-68.3f, -70.7f), new Vector2(-67.8f, -72.6f), new Vector2(-67.2f, -74.4f), new Vector2(-66.6f, -76.2f) }; var si = Lin(new Color32(40, 96, 176, 255)); var mu = Lin(new Color32(24, 24, 26, 255)); var va = Lin(new Color32(238, 238, 238, 255)); var ko = Lin(new Color32(232, 196, 64, 255));
            for (int i = 0; i < 4; i++)
            {
                float gy = GY(LP[i]); var b = new Vector3(LP[i].x, gy, LP[i].y); mb.Cyl(b, .055f, 8.4f, 6, KC.Krohv6, va); var d = new Vector3(.8f, 0, -.6f); var n = new Vector3(.6f, 0, .8f); var a = b + Vector3.up * 8.25f + d * .06f;
                var V3 = i == 0 ? new[] { si, mu, va } : i == 1 ? new[] { si, ko, si } : i == 2 ? new[] { si, si, si } : new[] { va, si, va }; // Eesti, Saaremaa/linn, EL ja valge-sinine
                for (int q = 0; q < 3; q++) foreach (var sg in new[] { -1f, 1f }) { var t = a + Vector3.down * (q * .36f); var e = d * 1.6f + Vector3.down * .25f; mb.Quad(t, t + e, t + e + Vector3.down * .36f, t + Vector3.down * .36f, n * sg, KC.Krohv6, V3[q]); }
            }
        }
        /// 02.12 Uus × Raekoja × Kaevu nurga parkla (Ott: „nüüd see koht“): mõõdud kaldfotode pealtvaatelt, kõnnitee, äärekivid, haljassaared, jooned, lambid, tahvel
        void Parklanurk(MB mb)
        {
            var beez = Lin(new Color32(176, 160, 138, 255)); var joon = Lin(new Color32(222, 218, 206, 255)); var kol = Lin(new Color32(214, 186, 96, 255)); var kivi = Lin(new Color32(150, 146, 138, 255)); var tume = Lin(new Color32(92, 86, 80, 255));
            Vector3 G(Vector2 q, float y) => new Vector3(q.x, GY(q) + y, q.y);
            void Riba(Vector2[] A, Vector2[] B, float lift, float ly, Color32 col) { for (int i = 0; i + 1 < A.Length; i++) { if (ly < -1.5f) TexQuad(mb, A[i], A[i + 1], B[i + 1], B[i], lift, KC.Krohv6, col, 4); else RibQuad(mb, A[i], A[i + 1], B[i + 1], B[i], lift, ly, col); } }
            void Aar(Vector2[] K, float h, Color32 col, float samm, float vahe)
            {   // äärekivid ükshaaval
                for (int i = 0; i + 1 < K.Length; i++)
                {
                    float L = (K[i + 1] - K[i]).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / samm)); var u = (K[i + 1] - K[i]) / L; var u3 = new Vector3(u.x, 0, u.y);
                    for (int j = 0; j < n; j++) { var m = K[i] + u * (L * (j + .5f) / n); float g = GY(m); mb.OBox(new Vector3(m.x, 0, m.y), u3, L * .5f / n - vahe, .09f, g - .02f, g + h, KC.Krohv6, col); }
                }
            }
            void Joon(Vector2 a, Vector2 b, Color32 col, float hw) { var u = (b - a).normalized; var w = new Vector2(-u.y, u.x) * hw; RibQuad(mb, a - w, b - w, b + w, a + w, .058f, -1, col); }
            // kõnnitee müüri ja Kaevu tänava vahel
            var sis = VV(130.4f, -95.6f, 133.2f, -95.1f, 135.7f, -91.8f, 138.8f, -88.4f, 142.3f, -86.5f, 147.6f, -85.7f, 152.8f, -86.3f, 157.8f, -88, 163.8f, -90.8f, 170.6f, -94.5f, 175.9f, -97.6f, 181.2f, -101.6f, 182.8f, -102.6f);
            var val = VV(129.2f, -93, 131, -89.5f, 133.6f, -86.6f, 137.1f, -84.1f, 141.4f, -82.5f, 146.4f, -81.9f, 151.2f, -82.2f, 156.6f, -83.4f, 162.1f, -85.8f, 169.3f, -89.5f, 176.4f, -93.4f, 182.9f, -98.4f, 185, -100.4f);
            Riba(sis, val, .115f, -2, beez); Aar(val, .13f, tume, 1.05f, .04f);
            var ren = new Vector2[sis.Length]; for (int i = 0; i < sis.Length; i++) ren[i] = Vector2.Lerp(sis[i], val[i], .26f); Aar(ren, .125f, kivi, 3, .0f); // renniriba müüri ääres
            // haljasriba müüri taga ja sisekõnnitee
            var h0 = VV(136.3f, -92.1f, 139.2f, -88.9f, 142.5f, -87.1f, 147.6f, -86.3f, 152.6f, -86.9f, 157, -88.1f); var h1 = VV(137.3f, -92.9f, 140.5f, -90.2f, 143.3f, -88.9f, 147.7f, -88.2f, 152.2f, -88.7f, 156.4f, -89.7f); var h2 = VV(138.9f, -94.4f, 141.8f, -92.2f, 144.2f, -91.1f, 147.8f, -90.5f, 151.9f, -90.9f, 157, -92.2f);
            Riba(h0, h1, .12f, 0, new Color32(168, 178, 136, 255)); Riba(h1, h2, .1f, -2, beez); Aar(h2, .12f, kivi, 1.1f, .02f); Aar(h1, .13f, kivi, 2, 0);
            int s = 0; foreach (var v in new[] { new Vector4(144.4f, -87.6f, 1.35f, 1.9f), new Vector4(146.4f, -87.2f, 1.05f, 1.5f), new Vector4(154.6f, -88.2f, .95f, 1.5f), new Vector4(140.6f, -88.9f, .5f, .6f), new Vector4(141.7f, -88.2f, .45f, .55f), new Vector4(149.3f, -87.1f, .5f, .55f), new Vector4(150.6f, -87.3f, .55f, .6f), new Vector4(138.5f, -90.6f, .45f, .5f) }) { s++; PeenraPoosas(mb, G(new Vector2(v.x, v.y), .1f), v.z, v.w, v.z > .9f ? new Color32(212, 226, 168, 255) : new Color32(240, 226, 120, 255), s * 31); }
            // haljassaared äärekiviga
            var muru = new Color32(160, 176, 128, 255);
            var a0 = VV(146.2f, -102.4f, 147.6f, -101.3f, 151.4f, -100.7f, 156.4f, -101.9f, 161.4f, -104.5f, 165.7f, -107.7f, 170.8f, -111.2f, 171.4f, -112.8f); var a1 = VV(146.9f, -103.2f, 149.2f, -104.9f, 152, -106.7f, 155.8f, -109.2f, 160, -112, 164, -114.8f, 167.2f, -116.6f, 169.2f, -115.8f);
            var b0 = VV(134.4f, -116.4f, 138, -117.4f, 142.6f, -120.7f, 149, -125.1f, 154.6f, -129, 155.4f, -130.2f); var b1 = VV(135, -118.8f, 137.4f, -124.3f, 141.2f, -124.4f, 147.9f, -126.8f, 153.4f, -130.6f, 154.4f, -131);
            var d0 = VV(121.2f, -105.4f, 124.4f, -103, 127.4f, -103, 129.6f, -104.6f, 130.4f, -107); var d1 = VV(121.8f, -107.2f, 124, -108.4f, 125.8f, -109.6f, 127.6f, -110.2f, 129.6f, -109.2f);
            foreach (var sr in new[] { new[] { a0, a1 }, new[] { b0, b1 }, new[] { d0, d1 } })
            {
                Riba(sr[0], sr[1], .13f, 0, muru); var r = new List<Vector2>(sr[0]); for (int i = sr[1].Length - 1; i >= 0; i--) r.Add(sr[1][i]); r.Add(sr[0][0]); Aar(r.ToArray(), .15f, kivi, 1.1f, .015f);
            }
            { var r = new Vector2[13]; for (int i = 0; i < 13; i++) r[i] = new Vector2(131.4f + Mathf.Cos(i * .5236f) * 2, -118.2f + Mathf.Sin(i * .5236f) * 2); Disc(mb, new Vector2(131.4f, -118.2f), 2, .13f, 0, muru); Aar(r, .15f, kivi, 1, .015f); }
            // parkimiskohtade jooned (saarte mõlemal pool risti, müüri ääres piki, idaaia ääres risti)
            var ri = new Vector2(.57f, .82f);
            for (int i = 0; i < 8; i++) { var p = Vector2.Lerp(new Vector2(148, -104.2f), new Vector2(166.4f, -116.4f), i / 7f); Joon(p - ri * .2f, p - ri * 4.8f, joon, .05f); }
            for (int i = 0; i < 7; i++) { var p = Vector2.Lerp(new Vector2(138.4f, -117.6f), new Vector2(154.8f, -129.1f), i / 6f); Joon(p + ri * .25f, p + ri * 4.8f, joon, .05f); p = Vector2.Lerp(new Vector2(138.4f, -124.5f), new Vector2(154, -131), i / 6f); Joon(p - ri * .25f, p - ri * 4.8f, joon, .05f); }
            for (int i = 0; i < 11; i++) { var p = Vector2.Lerp(new Vector2(179, -120.8f), new Vector2(160.5f, -141.2f), i / 10f); Joon(p, p + new Vector2(-.741f, .672f) * 4.9f, joon, .05f); }
            for (int i = 0; i < 5; i++) { var p = Vector2.Lerp(new Vector2(160.8f, -91.8f), new Vector2(180, -103.2f), i / 4f); Joon(p, p + new Vector2(-.505f, -.863f) * 2.2f, kol, .05f); }
            for (int i = 0; i < 4; i++) { var p = Vector2.Lerp(new Vector2(151.6f, -100.6f), new Vector2(166, -107.8f), i / 3f); Joon(p, p + new Vector2(.46f, .89f) * 2.1f, joon, .05f); }
            for (int i = 0; i < 6; i++) Joon(new Vector2(149.4f + i * 1.6f, -92 - i * .32f - (i % 2) * 1.5f), new Vector2(151 + i * 1.6f, -92.3f - i * .32f - ((i + 1) % 2) * 1.5f), kol, .06f); // kollane siksak
            // maakivi, infotahvel, punane konteiner, telliskivist postike punase katusega
            mb.Lump(G(new Vector2(152.5f, -103.8f), .35f), new Vector3(.95f, .55f, .6f), 7, KC.Kai, Lin(new Color32(206, 198, 184, 255)), 41);
            {
                var u = new Vector3(.966f, 0, -.259f); var c = new Vector3(128.8f, 0, -106.1f); float g = GY(new Vector2(128.8f, -106.1f)); foreach (float x in new[] { -1.2f, 1.2f }) mb.OBox(c + u * x, u, .05f, .05f, g, g + 3.1f, KC.Krohv6, new Color32(90, 94, 98, 255));
                mb.OBox(c, u, 1.5f, .04f, g + 1.3f, g + 3.05f, KC.Krohv6, new Color32(196, 202, 210, 255)); foreach (float sg in new[] { -1f, 1f }) { var w = new Vector3(.259f, 0, .966f) * (.045f * sg); var p = c + w + Vector3.up * (g + 2.72f); mb.Quad(p - u * 1.45f, p + u * 1.45f, p + u * 1.45f + Vector3.up * .28f, p - u * 1.45f + Vector3.up * .28f, w.normalized, KC.Krohv6, new Color32(18, 62, 116, 255)); }
                var k = new Vector3(120.4f, 0, -124.6f); g = GY(new Vector2(k.x, k.z)); mb.OBox(k, new Vector3(.82f, 0, -.57f), .65f, .55f, g, g + 1.7f, KC.Krohv6, Lin(new Color32(196, 44, 40, 255)));
                k = new Vector3(147.5f, 0, -69.6f); g = GY(new Vector2(k.x, k.z)); mb.OBox(k, Vector3.right, .5f, .45f, g - .1f, g + 2.2f, KC.Kai, Lin(new Color32(176, 128, 104, 255)), 1.4f); mb.Cone(new Vector3(k.x, g + 2.2f, k.z), .85f, .8f, 4, KC.Katus0, VALGE);
            }
            // kahe käega lambid ja üks käega nurgal
            foreach (var v in new[] { new Vector4(140.4f, -88.3f, .85f, .52f), new Vector4(157.2f, -109.6f, .57f, .82f), new Vector4(174.3f, -97.6f, .5f, .86f), new Vector4(131.2f, -95.9f, .8f, -.6f) })
            {
                var p = G(new Vector2(v.x, v.y), 0); var f = new Vector3(v.z, 0, v.w).normalized; var hall = new Color32(128, 132, 134, 255); mb.Cyl(p, .07f, 6.6f, 6, KC.Krohv6, hall); mb.Cyl(p, .11f, .9f, 6, KC.Krohv6, hall); bool yks = v.x < 132;
                foreach (float sg in new[] { -1f, 1f }) { if (yks && sg < 0) continue; mb.OBox(p + f * (sg * .55f), f, .55f, .03f, p.y + 6.5f, p.y + 6.57f, KC.Krohv6, hall); mb.OBox(p + f * (sg * 1.25f), f, .34f, .14f, p.y + 6.48f, p.y + 6.6f, KC.Krohv6, new Color32(190, 194, 198, 255)); mb.OBox(p + f * (sg * 1.25f), f, .28f, .1f, p.y + 6.45f, p.y + 6.49f, KC.Krohv6, LATERN); }
            }
            // Raekoja 2 valge klaasitud esik Raekoja tn poolel, viilkatusega
            {
                var R0 = new Vector3(117, 0, -82); var n = new Vector3(Mathf.Sin(215 * Mathf.Deg2Rad), 0, Mathf.Cos(215 * Mathf.Deg2Rad)); var u = new Vector3(n.z, 0, -n.x); var c = R0 + n * .75f; float g = GY(new Vector2(c.x, c.z)); var va = Lin(new Color32(236, 234, 228, 255)); var pl = Lin(new Color32(150, 156, 162, 255));
                mb.OBox(c, u, 1.9f, .85f, g - .1f, g + 2.35f, KC.Puit, va, 1.4f); var o = c + n * .86f;
                for (int i = 0; i < 4; i++) { var p = o + u * (-1.35f + i * .9f) + Vector3.up * (g + .95f); if (i == 2) { p.y = g + .1f; mb.Quad(p - u * .36f, p + u * .36f, p + u * .36f + Vector3.up * 2, p - u * .36f + Vector3.up * 2, n, KC.Krohv6, Lin(new Color32(206, 202, 194, 255))); } else mb.Quad(p - u * .34f, p + u * .34f, p + u * .34f + Vector3.up * 1.15f, p - u * .34f + Vector3.up * 1.15f, n, KC.Krohv6, new Color32(44, 54, 62, 255)); }
                var e0 = c + Vector3.up * (g + 2.35f); var h = e0 + Vector3.up * .85f; foreach (float sg in new[] { -1f, 1f }) mb.Quad(h - n * .9f, h + n * 1.05f, e0 + u * (sg * 2.1f) + n * 1.05f, e0 + u * (sg * 2.1f) - n * .9f, (Vector3.up + u * sg * .4f).normalized, KC.Krohv6, pl);
                mb.Tri(e0 - u * 1.9f + n * .85f, e0 + u * 1.9f + n * .85f, h + n * .85f - Vector3.up * .08f, n, KC.Puit, va);
            }
        }
        void RaekojaTn(MB mb)
        {
            Vector3 K(float t, float o, float y) { var q = RK_A + RK_D * t + RK_N * o; return new Vector3(q.x, Hb(q.x, q.y) + y, q.y); }
            Vector3 U3(Vector2 q) { return new Vector3(q.x, 0, q.y); }
            var d = U3(RK_D); var n = U3(RK_N); float y0 = K(18, 1, 0).y - .1f; const float L = 35.75f, H = 10.75f; var bet = Lin(new Color32(206, 200, 188, 255)); var pruun = Lin(new Color32(64, 54, 50, 255));
            // betoonraam reljeefis: 7 posti, karniis, vahevöö
            for (int i = 0; i <= 6; i++) { float t = Mathf.Clamp(i * L / 6, .28f, L - .28f); mb.OBox(K(t, .18f, 0), d, .28f, .24f, y0, y0 + H - 1, KC.Krohv6, bet, 4); }
            mb.OBox(K(L * .5f, .22f, 0), d, L * .5f, .34f, y0 + H - 1.1f, y0 + H + .05f, KC.Krohv6, bet, 4); mb.OBox(K(L * .5f, .1f, 0), d, L * .5f, .14f, y0 + 4.5f, y0 + 5.1f, KC.Krohv6, bet, 4);
            // katusekirja raam (tekst: RkTekst)
            mb.OBox(K(15, .1f, 0), d, 9.2f, .03f, y0 + H + .3f, y0 + H + .36f, KC.Krohv6, VMUST); mb.OBox(K(15, .1f, 0), d, 9.2f, .03f, y0 + H + 1.1f, y0 + H + 1.16f, KC.Krohv6, VMUST);
            for (int i = 0; i < 9; i++) mb.OBox(K(6 + i * 2.25f, .1f, 0), d, .03f, .03f, y0 + H, y0 + H + 1.16f, KC.Krohv6, VMUST);
            // haljaspeenrad betoonääriga, põõsad
            var aar = Lin(new Color32(150, 146, 138, 255)); int s = 0;
            foreach (var v in new[] { new Vector2(2.2f, 12.6f), new Vector2(16.4f, 31.5f) })
            {
                float m = (v.x + v.y) * .5f, hl = (v.y - v.x) * .5f; var cb = K(m, 4.2f, 0); mb.OBox(cb, d, hl, .95f, cb.y - .1f, cb.y + .42f, KC.Krohv6, aar, 3); mb.OBox(cb, d, hl - .16f, .79f, cb.y, cb.y + .45f, KC.Krohv6, Lin(new Color32(74, 62, 48, 255)), 3);
                for (float t = v.x + .7f; t < v.y - .4f; t += 1.15f) { s++; if (Mathf.Abs(t - 14.5f) < 1 || Mathf.Abs(t - 21.5f) < 1) continue; float h = .7f + .7f * Hs(s, 3); PeenraPoosas(mb, K(t, 4.2f + (Hs(s, 4) - .5f) * .5f, .4f), .62f + .25f * Hs(s, 5), h, Hs(s, 6) < .3f ? new Color32(235, 176, 120, 255) : Hs(s, 6) < .55f ? new Color32(170, 205, 175, 255) : new Color32(225, 240, 205, 255), s * 17); }
            }
            // kolm lippu
            for (int i = 0; i < 3; i++)
            {
                var p = K(3.2f + i * 2.4f, 5.6f, 0); mb.Cyl(p, .05f, 8.2f, 5, KC.Krohv6, new Color32(205, 206, 208, 255)); var a = p + Vector3.up * 8.1f + d * .06f; var b = a + d * .95f; var dn = Vector3.down * 3.1f; var va = Lin(new Color32(236, 236, 240, 255)); var li = Lin(new Color32(74, 66, 96, 255));
                foreach (float sg in new[] { 1f, -1f }) { mb.Quad(a, b, b + dn, a + dn, n * sg, KC.Krohv6, va); mb.Tri(a + dn * .45f + n * sg * .01f, b + dn * .3f + n * sg * .01f, b + dn * .85f + n * sg * .01f, n * sg, KC.Krohv6, li); mb.Tri(a + dn * .6f + n * sg * .01f, b + dn * .85f + n * sg * .01f, a + dn * .97f + n * sg * .01f, n * sg, KC.Krohv6, li); }
            }
            // Raekoja 4: kolm uksevarikatust ja kolmnurkne plekk-katusega juurdeehitus läänes
            var w0 = new Vector3(83.84f, 0, -66.36f); var e = new Vector3(.881f, 0, -.473f); var m4 = new Vector3(-.473f, 0, -.881f); float g4 = Hb(88, -70); var plekk = Lin(new Color32(132, 140, 146, 255)); const float U = 15.9f;
            foreach (float f in new[] { .11f, .455f, .80f })
            {
                var c = w0 + e * (f * U) + Vector3.up * (g4 + 2.75f); var l = c - e * .8f; var r = c + e * .8f; var t = c + Vector3.up * .5f; var o = m4 * .85f; mb.Quad(t, t + o * .7f, l + o, l, (Vector3.up - e * .6f).normalized, KC.Krohv6, plekk); mb.Quad(t, t + o * .7f, r + o, r, (Vector3.up + e * .6f).normalized, KC.Krohv6, plekk); mb.Tri(l + o, r + o, t + o * .7f, (m4 + Vector3.up).normalized, KC.Krohv6, plekk); mb.Quad(l, r, r + o, l + o, Vector3.down, KC.Krohv6, pruun);
            }
            {
                var A = w0 - e * 4.4f + Vector3.up * g4; var B = w0 + Vector3.up * g4; var C = new Vector3(87.7f, g4, -59.2f); Vector3 u2 = Vector3.up * 2.7f, u5 = Vector3.up * 5.3f; var ook = Lin(new Color32(196, 162, 110, 255)); var wn = new Vector3(-(C - A).z, 0, (C - A).x).normalized; if (Vector3.Dot(wn, e) > 0) wn = -wn; var valge = Lin(new Color32(214, 212, 206, 255));
                mb.Quad(A, B, B + u2, A + u2, m4, KC.LaudValge, ook, 2.6f); mb.Quad(A, C, C + u5 + Vector3.up * .25f, A + u2 + Vector3.up * .25f, wn, KC.Krohv6, valge, 4); mb.Tri(A + u2 + m4 * .25f, B + u2 + m4 * .25f, C + u5, (Vector3.up + m4 * .4f).normalized, KC.Krohv6, plekk);
                var ak = w0 - e * 1.5f + m4 * .03f + Vector3.up * (g4 + .8f); mb.Quad(ak - e * .95f, ak + e * .95f, ak + e * .95f + Vector3.up * 1.65f, ak - e * .95f + Vector3.up * 1.65f, m4, KC.Krohv6, Lin(new Color32(236, 234, 226, 255)));
                for (int i = 0; i < 3; i++) { var q = ak + m4 * .01f + e * (-.58f + .58f * i) + Vector3.up * .12f; mb.Quad(q - e * .24f, q + e * .24f, q + e * .24f + Vector3.up * 1.4f, q - e * .24f + Vector3.up * 1.4f, m4, KC.Krohv6, Lin(new Color32(72, 78, 84, 255))); }
            }
            // Thule koda: puuaugud, infopost
            var ex = new Vector2(.863f, -.505f); var ey = new Vector2(.505f, .863f);
            foreach (var q in new[] { new Vector2(82.2f, -77.1f), new Vector2(88.3f, -80.5f), new Vector2(94f, -83.9f), new Vector2(72.2f, -80.4f) }) RibQuad(mb, q - ex * .8f - ey * .8f, q + ex * .8f - ey * .8f, q + ex * .8f + ey * .8f, q - ex * .8f + ey * .8f, .05f, -1, Lin(new Color32(104, 92, 78, 255)));
            var ip = new Vector3(75.5f, 0, -75.5f); mb.OBox(ip, new Vector3(.505f, 0, .863f), .32f, .07f, Hb(75.5f, -75.5f), Hb(75.5f, -75.5f) + 1.7f, KC.Krohv6, VMUST);
        }
        void RkTekst(Transform parent, Det d)
        {
            if (silt == null) silt = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (silt == null) return; var q = RK_A + RK_D * 15 + RK_N * .18f; var go = new GameObject("silt"); go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(q.x, Hb(q.x, q.y) + 10.65f + .78f, q.y); go.transform.rotation = Quaternion.LookRotation(-new Vector3(RK_N.x, 0, RK_N.y), Vector3.up); var tm = go.AddComponent<TextMesh>(); tm.font = silt; tm.text = d.nimi; tm.anchor = TextAnchor.MiddleCenter; tm.fontSize = 64; tm.characterSize = .2f; tm.fontStyle = FontStyle.Bold; tm.color = new Color(.93f, .94f, .97f);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = SiltMat(); mr.shadowCastingMode = ShadowCastingMode.Off;
        }
        /// purskkaevu ovaal väljaku põhjaosas (ortofoto: tume kivirant, hall kivimosaiik)
        void Purskkaev(MB mb, Vector3 c)
        {
            var r0 = new Vector2(c.x, c.z); const int S = 20; var tume = new Color32(96, 94, 90, 255); var hall = new Color32(178, 176, 170, 255); System.Func<float, float, Vector2> q = (an, m) => r0 + new Vector2(Mathf.Cos(an) * 4.3f * m + Mathf.Sin(an) * 1.2f * m, Mathf.Sin(an) * 5.9f * m);
            for (int i = 0; i < S; i++)
            {
                float a0 = i * Mathf.PI * 2 / S, a1 = (i + 1) * Mathf.PI * 2 / S;
                RibQuad(mb, q(a0, .74f), q(a1, .74f), q(a1, 1), q(a0, 1), .16f, 11, tume); RibQuad(mb, r0, q(a1, .74f), q(a0, .74f), r0, .1f, 11, hall);
                var e0 = q(a0, 1); var e1 = q(a1, 1); var o = new Vector3((e0.x + e1.x) * .5f - r0.x, 0, (e0.y + e1.y) * .5f - r0.y).normalized; var A0 = new Vector3(e0.x, c.y, e0.y); var B0 = new Vector3(e1.x, c.y, e1.y); mb.Quad(A0, B0, B0 + Vector3.up * .16f, A0 + Vector3.up * .16f, o, KC.Kai, new Color32(70, 68, 64, 255));
            }
            if (Kohvikuhooaeg) PurskkaevuVesi(mb, c);
        }
        void DetMesh(MB mb, Det d)
        {
            float g = d.line == null ? GY(d.p) : 0; var c = new Vector3(d.p.x, g, d.p.y);
            switch (d.k)
            {
                case 0: // latern: vanalinnas must laternapost, mujal hall mast käpaga tänava kohale
                    if (d.a < .5f) { mb.Cyl(c, .085f, 4.7f, 5, KC.Krohv6, MUST_METALL); mb.Cyl(c + Vector3.up * 4.7f, .14f, .12f, 6, KC.Krohv6, MUST_METALL); mb.OBox(c + Vector3.up * 0, Vector3.right, .22f, .22f, g + 4.82f, g + 5.32f, KC.Krohv6, LATERN); mb.Cone(c + Vector3.up * 5.32f, .34f, .3f, 4, KC.Krohv6, MUST_METALL); }
                    else
                    {
                        var f = new Vector3(d.n.x, 0, d.n.y); var gr = new Color32(150, 152, 150, 255); mb.Cyl(c, .1f, 7.5f, 5, KC.Krohv6, gr);
                        var e0 = c + Vector3.up * 7.3f; var e1 = e0 + f * 1.6f + Vector3.up * .25f; var w = Vector3.Cross(Vector3.up, f) * .05f;
                        mb.Quad(e0 - w, e1 - w, e1 + w, e0 + w, Vector3.up, KC.Krohv6, gr); mb.OBox(e1 + f * .25f, f, .38f, .14f, e1.y - .14f, e1.y + .04f, KC.Krohv6, gr); mb.OBox(e1 + f * .25f, f, .32f, .1f, e1.y - .17f, e1.y - .13f, KC.Krohv6, LATERN);
                    }
                    break;
                case 8:
                    {   // must kahe kaarega lamp (keskväljak)
                        var u = new Vector3(Mathf.Cos(d.a), 0, Mathf.Sin(d.a)); var m = VMUST; mb.Cyl(c, .11f, 1.3f, 6, KC.Krohv6, m); mb.Cyl(c, .06f, 5.2f, 6, KC.Krohv6, m); var kk = Vector3.Cross(u, Vector3.up);
                        foreach (var sg in new[] { -1f, 1f })
                        {
                            var b = c + Vector3.up * (sg > 0 ? 5.1f : 4.8f); Vector3 pr = b; float R = .42f;
                            for (int t = 1; t <= 5; t++)
                            {
                                float an = Mathf.PI * t / 5; var q = b + u * sg * (R - R * Mathf.Cos(an)) + Vector3.up * Mathf.Sin(an) * .62f; var s1 = Vector3.Cross((q - pr).normalized, kk).normalized * .03f; var s2 = kk * .03f;
                                mb.Quad(pr - s1, q - s1, q + s1, pr + s1, kk, KC.Krohv6, m); mb.Quad(pr + s1, q + s1, q - s1, pr - s1, -kk, KC.Krohv6, m); mb.Quad(pr - s2, q - s2, q + s2, pr + s2, s1.normalized, KC.Krohv6, m); mb.Quad(pr + s2, q + s2, q - s2, pr - s2, -s1.normalized, KC.Krohv6, m); pr = q;
                            }
                            mb.Cone(pr - Vector3.up * .34f, .36f, .36f, 8, KC.Krohv6, m); mb.Ball(pr - Vector3.up * .36f, new Vector3(.2f, .13f, .2f), 6, KC.Krohv6, LATERN);
                        }
                        if (AastaAeg == 2) Lillekorv(mb, c + Vector3.up * 3.1f);
                        break;
                    }
                case 9:
                    {   // valge ruudukujuline lillekast kõrrelistega
                        var va = Lin(new Color32(206, 205, 198, 255)); mb.OBox(c, Vector3.right, .5f, .5f, g, g + .85f, KC.Krohv6, va); mb.OBox(c, Vector3.right, .43f, .43f, g + .85f, g + .87f, KC.Krohv6, new Color32(40, 32, 24, 255));
                        Korred(mb, c + Vector3.up * .86f, .42f, .5f, 30, new Color32(70, 46, 24, 255), new Color32(150, 108, 62, 255), (int)(d.p.x * 7)); break;
                    }
                case 10:
                    {   // tähekujuline valge puitpink: kaks nurga all plokki, seljatugi, põõsas
                        var va = Lin(new Color32(204, 203, 196, 255)); var f = new Vector3(Mathf.Cos(d.a), 0, Mathf.Sin(d.a)); var f2 = new Vector3(Mathf.Cos(d.a + .9f), 0, Mathf.Sin(d.a + .9f)); var c2 = c + f * 1.25f + f2 * 1.0f;
                        mb.OBox(c, f, 1.5f, .62f, g + .08f, g + .46f, KC.Krohv6, va); mb.OBox(c, f, 1.52f, .64f, g + .46f, g + .5f, KC.LaudValge, va, 1.2f); mb.OBox(c2, f2, 1.4f, .62f, g + .08f, g + .455f, KC.Krohv6, va); mb.OBox(c2, f2, 1.42f, .64f, g + .455f, g + .51f, KC.LaudValge, va, 1.2f);
                        mb.OBox(c - f * .7f, f, .5f, .1f, g + .5f, g + 1.0f, KC.LaudValge, va, 1.2f); Korred(mb, c2 + f2 * .5f + Vector3.up * .5f, .5f, .6f, 26, new Color32(30, 52, 22, 255), new Color32(64, 96, 40, 255), (int)(d.p.y * 5)); break;
                    }
                case 11: Purskkaev(mb, c); break;
                case 12: RaekojaTn(mb); break;
                case 13: Parklanurk(mb); break;
                case 14: Monument(mb); break;
                case 17: VillaOu(mb); break;
                case 18: TollPiret(mb); break;
                case 19: GymOu(mb); break;
                case 20: BussiOu(mb); break;
                case 31: if (Kohvikuhooaeg) Paikesevari(mb, c, d.a); break;
                case 32: Suunaviit(mb, c, d.a); break;
                case 34: ValgePink(mb, c, d.a); break;
                case 35: Sammas(mb, c, d.a); break;
                case 36: PeatuseMark(mb, c); break;
                case 37: if (Kohvikuhooaeg) Lillepeenar(mb, c, d.a); break;
                case 38: PuuKuju(mb, c, (int)d.a); break;
                case 39: ValgeMyyr(mb, c, d.a, d.L); break;
                case 22: TolluKasi(mb, c, d.a); break;
                case 23: Postkast(mb, c, d.a); break;
                case 21: Spordivaljak(mb, (int)d.a); break;
                case 16: KoduOu(mb, Sein(273, -248, 279.2f, -240, GY(d.p))); break;
                case 15:
                    {   // 02.12 Tallinna tn kuuskantne betoonist lillekast (kaldfoto)
                        mb.Cyl(new Vector3(d.p.x, GY(d.p), d.p.y), .85f, .62f, 6, KC.Krohv6, new Color32(212, 208, 200, 255)); var lk = new Vector3(d.p.x, GY(d.p) + .62f, d.p.y); mb.Lump(lk, new Vector3(.6f, .34f, .6f), 5, KC.LehtTume, new Color32(96, 112, 66, 255), (int)(d.p.x * 7));
                        if (lehtMB != null) lehtMB.Lehed(lk + Vector3.up * .12f, new Vector3(.62f, .42f, .62f), 8, new Color32(170, 190, 140, 255), (int)(d.p.x * 7), .42f); break;
                    }
                case 1:
                    {   // pink: iste, seljatugi, jalad; nägu tee poole
                        var f = new Vector3(Mathf.Sin(d.a), 0, Mathf.Cos(d.a)); var u = new Vector3(f.z, 0, -f.x);
                        for (int q = 0; q < 3; q++) mb.OBox(c + f * (.16f - q * .16f), u, .85f, .065f, g + .43f, g + .47f, KC.Puit, PINK, 2); for (int q = 0; q < 2; q++) mb.OBox(c - f * (.235f + q * .03f), u, .85f, .02f, g + .56f + q * .2f, g + .71f + q * .2f, KC.Puit, PINK, 2);
                        foreach (var sg in new[] { -1f, 1f }) { mb.OBox(c + u * sg * .7f, u, .03f, .2f, g, g + .43f, KC.Krohv6, MUST_METALL); mb.OBox(c + u * sg * .7f - f * .26f, u, .025f, .025f, g + .4f, g + .92f, KC.Krohv6, MUST_METALL); } break;
                    }
                case 2: mb.Cyl(c, .24f, .9f, 6, KC.Krohv6, new Color32(46, 84, 60, 255)); break;
                case 3:
                    {   // bussiootepaviljon
                        var f = new Vector3(Mathf.Sin(d.a), 0, Mathf.Cos(d.a)); var u = new Vector3(f.z, 0, -f.x); var b = c - f * .6f;
                        mb.OBox(b, u, 1.6f, .75f, g + 2.35f, g + 2.5f, KC.Krohv6, new Color32(70, 80, 90, 255));
                        var rm = new Color32(60, 66, 70, 255); var matt = new Color32(206, 216, 218, 255); var tg = b - f * .7f; // klaas on läbipaistev: raamid ja matid triibud
                        for (int q = 0; q < 4; q++) mb.OBox(tg + u * (q - 1.5f), u, .03f, .03f, g, g + 2.35f, KC.Krohv6, rm); foreach (var ry in new[] { .18f, 2.28f }) mb.OBox(tg, u, 1.5f, .025f, g + ry, g + ry + .05f, KC.Krohv6, rm); foreach (var ry in new[] { 1.02f, 1.5f }) mb.OBox(tg, u, 1.48f, .006f, g + ry, g + ry + .05f, KC.Krohv6, matt);
                        foreach (var sg in new[] { -1f, 1f })
                        {
                            var kc = b + u * (sg * 1.5f); mb.OBox(kc + f * .55f, u, .03f, .03f, g, g + 2.35f, KC.Krohv6, rm); foreach (var ry in new[] { .18f, 2.28f }) mb.OBox(kc - f * .08f, u, .025f, .62f, g + ry, g + ry + .05f, KC.Krohv6, rm); foreach (var ry in new[] { 1.02f, 1.5f }) mb.OBox(kc - f * .08f, u, .006f, .6f, g + ry, g + ry + .05f, KC.Krohv6, matt);
                        }
                        mb.OBox(tg + f * .3f - u * .3f, u, .95f, .17f, g + .44f, g + .49f, KC.Puit, PINK, 2); foreach (var sg in new[] { -1f, 1f }) mb.OBox(tg + f * .3f + u * (sg * .75f - .3f), u, .025f, .14f, g, g + .44f, KC.Krohv6, rm); mb.OBox(tg + f * .04f + u * 1f, u, .3f, .015f, g + .95f, g + 1.75f, KC.Krohv6, new Color32(232, 234, 230, 255));
                        mb.Cyl(c + u * 2.2f + f * .4f, .05f, 2.6f, 4, KC.Krohv6, MUST_METALL); mb.OBox(c + u * 2.2f + f * .4f, u, .25f, .03f, g + 2.2f, g + 2.65f, KC.Krohv6, new Color32(240, 190, 40, 255)); break;
                    }
                case 4:
                    {   // poe / kohviku silt seinal (tekst eraldi TextMesh)
                        var n = new Vector3(d.n.x, 0, d.n.y); var u = new Vector3(-n.z, 0, n.x); float w = Mathf.Clamp(.35f + (d.nimi ?? "").Length * .2f, 1.2f, Mathf.Min(4.2f, d.L * .85f));
                        Color32 col; if (!SILDIV.TryGetValue(d.liik ?? "", out col)) col = SILT[Mathf.Abs((d.nimi ?? "x").GetHashCode()) % SILT.Length];
                        var b = new Vector3(d.p.x, Y + 2.85f, d.p.y) + n * .14f; mb.OBox(new Vector3(b.x, 0, b.z), u, w * .5f, .05f, b.y, b.y + .62f, KC.Krohv6, col); break;
                    }
                case 5:
                    {   // aed (puit/valge), hekk, kivimüür, linnamüür
                        int k = (int)d.a; for (int i = 0; i + 1 < d.line.Length; i++)
                        {
                            Vector2 a = d.line[i], b = d.line[i + 1]; var dd = b - a; float L = dd.magnitude; if (L < .1f) continue; dd /= L; var m = (a + b) * .5f; var mm = new Vector3(m.x, 0, m.y); float y0 = Mathf.Min(GY(a), GY(b)) - .05f;
                            var u = new Vector3(dd.x, 0, dd.y);
                            if (k == 4)
                            {   // 02.12 võrkaed: postid iga ~2,5 m, ülalatt ja päris võrk (alfakaart)
                                var vc = new Color32(104, 112, 108, 255); int np = Mathf.Max(1, Mathf.RoundToInt(L / 2.5f)); mb.OBox(mm, u, L * .5f, .018f, y0 + 1.29f, y0 + 1.325f, KC.Krohv6, vc); var a3 = new Vector3(a.x, y0, a.y);
                                for (int q = 0; q <= np; q++) { if (q == np && i + 2 < d.line.Length) break; mb.Cyl(a3 + u * (L * q / np), .03f, 1.38f, 4, KC.Krohv6, vc); }
                                if (lehtMB != null) { int nv = Mathf.CeilToInt(L / 1.28f - .02f); for (int q = 0; q < nv; q++) lehtMB.Vork(a3 + u * (q * 1.28f) + Vector3.up * .06f, a3 + u * Mathf.Min(L, (q + 1) * 1.28f) + Vector3.up * .06f, 1.24f, new Color32(215, 222, 218, 255)); }
                                continue;
                            }
                            if (k == 13) { TerrassiAed(mb, a, b, y0); continue; }                              // O-342
                            if (k == 12) { Paemuur(mb, a, b, y0); if ((b - new Vector2(-117.1f, -191.6f)).sqrMagnitude < 1) KaarVarav(mb, new Vector2(-120.6f, -198.8f), b, y0); continue; }   // O-341: Nikolai kirikuaed
                            if (k == 11) { Kivivarav(mb, a, b, y0); continue; }
                            if (k == 10) { Lippaed(mb, a, b, y0); continue; }   // O-336: beeži maja lippaed
                            if (k == 9) { Rauaaed(mb, a, b, y0); continue; }   // O-335: must raudaed betoonalusel
                            if (k == 8) { Sepiaed(mb, a, b, y0); continue; }   // O-333: kiviväravapostid ja must sepisaed
                            if (k == 0 && (d.line[0] - new Vector2(-442.9f, -415.5f)).sqrMagnitude < 9) { Ristiaed(mb, a, b, y0, i + 2 == d.line.Length); continue; }   // O-332: pargi ristidega puitaed
                            if (k == 0 || k == 5 || k == 7) { var fc_ = k == 0 ? new Color32(236, 232, 224, 255) : k == 7 ? new Color32(120, 62, 48, 255) : new Color32(150, 112, 80, 255); float ah_ = k == 7 ? 1.55f : 1.05f; var tc_ = k == 0 ? fc_ : k == 7 ? new Color32(132, 66, 50, 255) : new Color32(140, 104, 74, 255); var ln_ = new Vector3(-u.z, 0, u.x); // värvitud püstlauad (muster pööratud)
                                foreach (var sg in new[] { -1f, 1f }) { var o_ = ln_ * (.014f * sg); Vector3 F(Vector2 q, float y) { return new Vector3(q.x, y, q.y) + o_; } Vector2 a_ = sg < 0 ? a : b, b_ = sg < 0 ? b : a; mb.Quad(F(b_, y0 + .07f), F(b_, y0 + ah_), F(a_, y0 + ah_), F(a_, y0 + .07f), ln_ * sg, KC.LaudValge, tc_, 1.6f); }
                                // 02.12 laudaed: postid iga ~2,4 m järel, kaks põikpuud taga ja kattelaud (enne lihtne kast)
                                var pc_ = new Color32((byte)(tc_.r * .82f), (byte)(tc_.g * .82f), (byte)(tc_.b * .82f), 255); var wn = new Vector3(-u.z, 0, u.x); int np_ = Mathf.Max(1, Mathf.RoundToInt(L / 2.4f)); for (int q = 0; q <= np_; q++) { if (q == np_ && i + 2 < d.line.Length) break; mb.OBox(new Vector3(a.x, 0, a.y) + u * (L * q / np_), u, .05f, .05f, y0, y0 + ah_ + .07f, KC.Krohv6, pc_); }
                                foreach (var ry in new[] { .25f, .78f }) mb.OBox(mm + wn * .03f, u, L * .5f, .02f, y0 + ah_ * ry, y0 + ah_ * ry + .07f, KC.Krohv6, pc_); mb.OBox(mm, u, L * .5f, .04f, y0 + ah_, y0 + ah_ + .03f, KC.Krohv6, pc_); continue; } // laudaed (lauad tekstuurina)
                            if (k == 5) { mb.OBox(mm, u, L * .5f, .03f, y0, y0 + 1.05f, KC.Puit, new Color32(150, 112, 80, 255), 2); continue; } // pruun puitaed
                            if (k == 0) { mb.OBox(mm, u, L * .5f, .03f, y0, y0 + 1.1f, KC.Puit, new Color32(236, 232, 224, 255), 2); }
                            else if (k == 1)
                            {   // hekk: tume tuum + lehekaardid mõlemal küljel ja peal
                                if (TalvPuud)
                                {   // O-328: raagus hekk — madal tihnik, oksakaardid ja lumemüts
                                    mb.OBox(mm, u, L * .5f, .15f, y0, y0 + .6f, KC.Koor, new Color32(150, 138, 126, 255), 1.2f);
                                    mb.OBox(mm, u, L * .5f, .17f, y0 + .93f, y0 + 1f, KC.Vaht, new Color32(232, 237, 244, 255), 2);
                                    if (lehtMB != null)
                                    {
                                        var tw = new Vector3(-u.z, 0, u.x); int tn = Mathf.Max(1, Mathf.RoundToInt(L / .8f)); float tl = L / tn * .5f; var kc = new Color32(178, 170, 162, 255);
                                        for (int q = 0; q < tn; q++)
                                        {
                                            var hc = new Vector3(a.x, y0, a.y) + u * (tl * (2 * q + 1));
                                            for (int z = -1; z <= 1; z++) lehtMB.Kaart(hc + tw * (z * .22f) + Vector3.up * .55f, u * (tl * 1.8f), Vector3.up * .62f + tw * (z * .12f), (tw * (z == 0 ? 1 : z) + Vector3.up * .5f).normalized, 2 + ((q + z) & 1), kc, ((q + z) & 1) == 0);
                                        }
                                    }
                                    continue;
                                }
                                if (lehtMB == null) { mb.OBox(mm, u, L * .5f, .45f, y0, y0 + 1.3f, KC.LehtTume, new Color32(150, 190, 140, 255), 2); continue; }
                                mb.OBox(mm, u, L * .5f, .34f, y0, y0 + 1.14f, KC.LehtTume, new Color32(84, 92, 70, 255), 2); var hw = new Vector3(-u.z, 0, u.x); int hn = Mathf.Max(1, Mathf.RoundToInt(L / .95f)); float hl = L / hn * .5f;
                                for (int q = 0; q < hn; q++)
                                {
                                    var hc = new Vector3(a.x, y0, a.y) + u * (hl * (2 * q + 1)); int hs = (int)(hc.x * 31 + hc.z * 17);
                                    for (int z = 0; z < 3; z++) { float f = .62f + .2f * Hs(hs, z); var hk = new Color32((byte)(225 * f), (byte)(235 * f), (byte)(215 * f), 255); float j = (Hs(hs, z + 5) - .5f) * .3f; if (z == 2) lehtMB.Kaart(hc + Vector3.up * (1.15f + j * .2f), u * (hl * 1.75f), hw * .74f, Vector3.up, q & 1, hk); else { var o = z == 0 ? hw : -hw; lehtMB.Kaart(hc + o * .42f + Vector3.up * .62f + u * j, u * (hl * 1.75f), Vector3.up * .78f - o * .12f, (o + Vector3.up * .5f).normalized, (q + z) & 1, hk, (hs & 1) == 0); } }
                                }
                            }
                            else if (k == 6)
                            {   // madal paekivimüür: laotud kivi, veidi laiem katteplaat, otstes postid
                                var mc = new Color32(196, 188, 170, 255); mb.OBox(mm, u, L * .5f + .12f, .2f, y0 - .2f, y0 + .98f, KC.Kai, mc, 1.6f); mb.OBox(mm, u, L * .5f + .14f, .26f, y0 + .98f, y0 + 1.07f, KC.Kai, new Color32(214, 208, 194, 255), 2.4f);
                                if (i == 0) mb.OBox(new Vector3(a.x, 0, a.y), u, .3f, .3f, y0 - .2f, y0 + 1.2f, KC.Kai, mc, 1.6f); if (i + 2 == d.line.Length) mb.OBox(new Vector3(b.x, 0, b.y), u, .3f, .3f, y0 - .2f, y0 + 1.2f, KC.Kai, mc, 1.6f);
                            }
                            else mb.OBox(mm, u, L * .5f, k == 3 ? .7f : .25f, y0, y0 + (k == 3 ? 3.2f : 1.5f), KC.Kai, new Color32(236, 230, 214, 255), 3);
                        }
                        break;
                    }
                case 7:
                    {   // parkiv auto: kere + kabiin (klaas) + 4 ratast; värv tüüpilistest autovärvidest
                        if (HouseAt(d.p.x, d.p.y, .3f) != null) break;
                        if (autoL == null) break; float ah = Hs((int)(d.p.x * 7 + d.p.y * 13), 5); // KuresAuto.cs: luukpära 34 %, universaal 24 %, linnamaastur 20 %, sedaan 14 %, kaubik 8 %
                        autoL.Add(new KuresAuto.Koht { raw = d.L >= 12 ? default(Color32) : AUTOD[(int)d.L % AUTOD.Length], glb = d.L < 12, p = c + Vector3.up * .05f, a = d.a, liik = d.L >= 12 ? 4 : ah < .34f ? 0 : ah < .58f ? 2 : ah < .78f ? 3 : ah < .92f ? 1 : 4, col = d.L >= 12 ? (int)d.L == 13 ? new Color32(0, 80, 72, 255) : new Color32(128, 130, 132, 255) : Toon(Lin(AUTOD[(int)d.L % AUTOD.Length]), .74f) }); break;
                    }
                case 6:
                    {   // sebra: valged triibud tee suunas üle tee
                        var u = new Vector3(Mathf.Cos(d.a), 0, Mathf.Sin(d.a)); float y = g + .075f; int nS = 3;
                        if (!Env.Hide("sebra313")) { Vector2 sd; float sw; Tee st; if (SoiduteeSuund(d.p, out sd, out sw, out st)) { float jd; var jp = TeeJalg(st, d.p, out jd); if (jd > st.w * .5f + 1.5f) break; /* O-348: sebra ei ole sõidutee peal → ei joonistata platsile */ c = new Vector3(jp.x, g, jp.y); u = new Vector3(sd.x, 0, sd.y); nS = Mathf.Clamp(Mathf.RoundToInt(sw * .5f - .6f), 2, 6); } if (!Env.Hide("sebra350")) { var c2 = new Vector2(c.x, c.z); var ud = new Vector2(u.x, u.z); bool ok = false; /* O-350: triibud peavad jääma tervelt asfaldile (kate vahetuse kohas nihutame piki teed või jätame ära) */ foreach (var sh in new[] { 0f, .7f, -.7f, 1.4f, -1.4f, 2.1f, -2.1f, 2.8f, -2.8f, 3.5f, -3.5f, 4.5f, -4.5f }) { var cc = c2 + ud * sh; if (AsfaltTeel(cc, 0) && AsfaltTeel(cc + ud * 1.7f, 0) && AsfaltTeel(cc - ud * 1.7f, 0)) { c2 = cc; ok = true; break; } } if (!ok) break; c = new Vector3(c2.x, g, c2.y); } }
                        var w = new Vector3(-u.z, 0, u.x);
                        for (int i = -nS; i <= nS; i++)
                        {
                            var p = c + w * (i * 1.0f); var p0 = p - u * 1.4f - w * .25f; var p1 = p + u * 1.4f - w * .25f; var p2 = p + u * 1.4f + w * .25f; var p3 = p - u * 1.4f + w * .25f;
                            if (Env.Hide("sebra313")) { p0.y = p1.y = p2.y = p3.y = y; } else { p0.y = GY(new Vector2(p0.x, p0.z)) + .095f; p1.y = GY(new Vector2(p1.x, p1.z)) + .095f; p2.y = GY(new Vector2(p2.x, p2.z)) + .095f; p3.y = GY(new Vector2(p3.x, p3.z)) + .095f; }
                            mb.Quad(p0, p1, p2, p3, Vector3.up, KC.Krohv6, VALGE);
                        }
                        break;
                    }
            }
        }
        /// robotipiltideks: lähim antud liiki detail (4 = poesilt nimega) ja kaamera selle ette
        public bool DetNaide(int k, Vector2 near, out Vector3 cam, out Vector3 look)
        {
            cam = look = Vector3.zero; Det best = null; float bd = 1e9f;
            foreach (var d in Detailid) { if (d.k != k || (k == 4 && string.IsNullOrEmpty(d.nimi))) continue; float dd = (d.p - near).sqrMagnitude; if (dd < bd) { bd = dd; best = d; } }
            if (best == null) return false; var n = k == 4 ? new Vector3(best.n.x, 0, best.n.y) : new Vector3(Mathf.Sin(best.a), 0, Mathf.Cos(best.a));
            look = new Vector3(best.p.x, Y + (k == 4 ? 3f : 1.2f), best.p.y); cam = look + n * 9 + new Vector3(-n.z, 0, n.x) * 4; cam.y = Y + 2.4f; return true;
        }
        // 30.11 tänavavalgustid: OSM-i laternad + linnas iga ~30 m sõidutee ääres (vahelduvalt), vanalinnas must laternapost, mujal mast
        void GenLaternad()
        {
            var olemas = new List<Vector2>(); foreach (var d in Detailid) if (d.k == 8) olemas.Add(d.p);
            foreach (var d in Detailid) if (d.k == 0) { olemas.Add(d.p); d.a = d.p.magnitude < 330 ? 0 : 1; }
            int n0 = 0;
            foreach (var t in Teed)
            {
                if (!Soidutee(t) && t.liik != "living_street") continue; float hw = t.w * .5f + 2.3f, acc = 15 + Hs(t.p.Length * 7, 5) * 10; int side = 0;
                for (int s = 0; s + 1 < t.p.Length; s++)
                {
                    Vector2 a = t.p[s], b = t.p[s + 1]; float L = (b - a).magnitude; if (L < .1f) continue; var d = (b - a) / L; var nn = new Vector2(-d.y, d.x);
                    while (acc < L)
                    {
                        var q0 = a + d * acc; acc += 29; float sg = side++ % 2 == 0 ? 1 : -1; var q = q0 + nn * sg * hw;
                        if (InPoly(PN_SKIP, q.x, q.y) || (q - new Vector2(131, -95)).sqrMagnitude < 81) continue; // parklanurgas on lambid käsitsi
                        if (!Linnas(q.x, q.y) || Hb(q.x, q.y) < Y - .3f || HouseAt(q.x, q.y, 1.0f) != null || NearOtherRoad(q.x, q.y, t, .8f)) continue;
                        bool lahedal = false; foreach (var o in olemas) if ((o - q).sqrMagnitude < 14 * 14) { lahedal = true; break; } if (lahedal) continue;
                        Detailid.Add(new Det { k = 0, p = q, n = -nn * sg, a = q.magnitude < 330 ? 0 : 1 }); olemas.Add(q); n0++;
                    }
                    acc -= L;
                }
            }
            Debug.Log("[K] kures: laternaid lisatud " + n0);
        }
        // 30.11 aiad eramute ees: tänavapoolne piirdeaed (puit valge/pruun, võrk, hekk) ukse kohal väravaavaga; kesklinnas ja kortermajadel ei
        void GenAiad()
        {
            int n0 = 0; string vn = ", võrkaia näited:"; int vi = 0;
            foreach (var h in Hooned)
            {
                var st = Style(h); if (st.k == KORTER || st.k == KUUR || Vaike(h) || h.oL * h.oW > 420 || h.t == "garage" || h.t == "garages" || h.id == TOLLI2 || h.id == LOSSI25 || h.id == OKKERMAJA || h.id == HALLMAJA || h.id == VINOMAJA || h.id == SAMBAMAJA || h.id == KUNSTIMAJA || h.id == KOLLMAJA || h.id == PIKKMAJA || h.id == BEEZMAJA || h.id == PRUUNMAJA) continue;   // O-333: fotol otse kõnnitee ääres, hekita if (h.tanav > 26 || new Vector2(h.ocx, h.ocz).magnitude < 260) continue; // 01.12: kõik eramud (fotol peaaegu igal krundil aed)
                // lähim sõidutee lõik
                var c = new Vector2(h.ocx, h.ocz); Tee bt = null; Vector2 ba = Vector2.zero, bb = Vector2.zero; float bd = 1e9f;
                var l = rb[Bz(c.y) * bnx + Bx(c.x)]; if (l == null) continue;
                foreach (var rs in l) { var t = Teed[rs.x]; if (!Soidutee(t) && t.liik != "service") continue; float dd = SegDist(c, t.p[rs.y], t.p[rs.y + 1]); if (dd < bd) { bd = dd; bt = t; ba = t.p[rs.y]; bb = t.p[rs.y + 1]; } }
                if (bt == null || bd > 28) continue;
                var dir = (bb - ba).normalized; var nn = new Vector2(-dir.y, dir.x); if (Vector2.Dot(c - ba, nn) < 0) nn = -nn;
                float off = bt.w * .5f + (bt.liik == "service" ? .8f : 2.6f); float u0 = 1e9f, u1 = -1e9f; foreach (var q in h.p) { float u = Vector2.Dot(q - ba, dir); u0 = Mathf.Min(u0, u); u1 = Mathf.Max(u1, u); }
                u0 -= 4 + Hs(h.s, 51) * 3; u1 += 4 + Hs(h.s, 52) * 3; float gate = Mathf.Clamp(Vector2.Dot(c - ba, dir) + (Hs(h.s, 53) - .5f) * 4, u0 + 2, u1 - 4);
                float r = Hs(h.s, 54); int typ = r < .3f ? 0 : r < .55f ? 5 : r < .8f ? 4 : 1;
                foreach (var seg in new[] { new Vector2(u0, gate), new Vector2(gate + 3.4f, u1) })
                {
                    if (seg.y - seg.x < 1) continue; var pts = new List<Vector2>(); float stp = 2;
                    for (float u = seg.x; u <= seg.y + .01f; u += stp)
                    {
                        var q = ba + dir * Mathf.Min(u, seg.y) + nn * off; bool ok = HouseAt(q.x, q.y, .6f) == null && !NearOtherRoad(q.x, q.y, bt, .6f) && Hb(q.x, q.y) > Y - .3f;
                        if (ok) pts.Add(q); if ((!ok || u + stp > seg.y + .01f) && pts.Count >= 2) { Detailid.Add(new Det { k = 5, line = pts.ToArray(), a = typ }); n0++; if (typ == 4 && pts.Count > 5 && vi++ < 6) vn += " " + pts[0] + "→" + pts[pts.Count - 1] + " maja " + c; pts = new List<Vector2>(); } else if (!ok) pts.Clear();
                    }
                }
            }
            Debug.Log("[K] kures: aedu lisatud " + n0 + vn);
        }
        static readonly Color32[] AUTOD = { new Color32(220, 222, 224, 255), new Color32(28, 30, 34, 255), new Color32(150, 154, 160, 255), new Color32(196, 198, 200, 255), new Color32(40, 52, 80, 255), new Color32(120, 20, 22, 255), new Color32(236, 236, 236, 255), new Color32(60, 62, 66, 255), new Color32(18, 18, 20, 255), new Color32(90, 96, 104, 255), new Color32(30, 60, 110, 255), new Color32(176, 176, 172, 255) };
        static readonly Color32 AUTOKLAAS = new Color32(26, 32, 40, 255);
        static Font silt; static Material siltMat;
        static Material SiltMat()
        {
            if (siltMat != null) return siltMat; var sh = Resources.Load<Shader>("K/KuresTekst"); if (sh == null || !sh.isSupported) return silt.material;
            siltMat = new Material(sh) { name = "kures_silt", mainTexture = silt.material.mainTexture }; Font.textureRebuilt += f => { if (f == silt && siltMat != null) siltMat.mainTexture = f.material.mainTexture; }; return siltMat;
        }
        void SiltTekst(Transform parent, Det d)
        {
            if (string.IsNullOrEmpty(d.nimi)) return; if (silt == null) silt = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (silt == null) return;
            var n = new Vector3(d.n.x, 0, d.n.y); var go = new GameObject("silt"); go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(d.p.x, Y + 3.16f, d.p.y) + n * .2f; go.transform.rotation = Quaternion.LookRotation(-n, Vector3.up);
            var tm = go.AddComponent<TextMesh>(); tm.font = silt; tm.text = d.nimi; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = .06f; tm.color = new Color(1, .97f, .9f);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = SiltMat(); mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------- kaugplokk: lihtsad majad, koonuspuud, jäme maapind; varje ei heida ----------
        void HouseFar(MB mb, Hoone h)
        {
            if (h.id == KOLAKODA) { Kolakoda(mb, h, Mathf.Max(Hb(h.ocx, h.ocz), .3f) - .15f, true); return; } if (h.id == VVARAV) { VeskiVarav(mb, h, Mathf.Max(Hb(h.ocx, h.ocz), .3f) - .15f, true); return; }
            if (h.t == "roof") return;
            if (h.id == LINNUS || h.id == KUURSAAL || h.id == KODUMAJA || h.id == KODUKUUR || h.id == LOSSI16 || h.id == EKESPARRE) { float by = Y; foreach (var q in h.p) by = Mathf.Min(by, Hb(q.x, q.y)); by = Mathf.Max(by, .3f) - .15f; if (h.id == LINNUS) LinnusFoto(mb, h, by, true); else if (h.id == LOSSI16) Lossi16(mb, h, by, true); else if (h.id == EKESPARRE) Ekesparre(mb, h, by, true); else if (h.id == KODUMAJA) Kodumaja(mb, h, by, true); else if (h.id == KODUKUUR) Kodukuur(mb, h, by, true); else Kuursaal(mb, h, by, true); return; }
            if (h.g != null) { float by = Y; foreach (var q in h.p) by = Mathf.Min(by, Hb(q.x, q.y)); HouseLod(mb, h, Mathf.Max(by, .3f) - .15f, Style(h), true); return; }
            if (h.id == LINNUS || MARK.ContainsKey(h.id)) { House(mb, h); return; }
            var p = h.p; int n = p.Length; int s = h.s;
            bool vaike = h.t == "garage" || h.t == "garages" || h.t == "shed" || h.t == "hut" || h.t == "kiosk" || h.t == "service" || h.t == "greenhouse";
            bool uus = h.katus == "lame" || h.t == "apartments" && h.h >= 12;
            float baseY = Y; foreach (var q in p) baseY = Mathf.Min(baseY, Hb(q.x, q.y)); baseY = Mathf.Max(baseY, .3f) - .15f;
            var sty = Style(h); var wallC = sty.sein; var roofC = sty.katus; KC rk = sty.katusK; KC wk = sty.seinK == KC.Kai ? KC.Kai : sty.seinK == KC.Puit ? KC.Puit : KC.Krohv6;
            float pitch = Mathf.Lerp(34, 46, Hs(s, 4)) * Mathf.Deg2Rad, W = Mathf.Max(h.oW, 2.5f); string kind = h.katus; float rh = 0;
            if (kind == "viil" || kind == "kelp") { rh = Mathf.Clamp(W * .5f * Mathf.Tan(pitch), 1.2f, 9f); if (vaike) rh = Mathf.Min(rh, 1.4f); }
            float total = Mathf.Max(h.h, 3); float eave = Mathf.Max(vaike ? 2.4f : 2.9f, total - rh); if (kind == "lame") eave = total; float e = baseY + eave;
            for (int i = 0; i < n; i++) { Vector2 a = p[i], b = p[(i + 1) % n]; var d = b - a; float L = d.magnitude; if (L < .05f) continue; var nr = new Vector3(d.y, 0, -d.x) / L; mb.Quad(new Vector3(a.x, baseY, a.y), new Vector3(b.x, baseY, b.y), new Vector3(b.x, e, b.y), new Vector3(a.x, e, a.y), nr, wk, wallC); }
            if ((kind == "viil" || kind == "kelp") && Rectish(h))
            {
                var u = new Vector3(Mathf.Cos(h.oang), 0, Mathf.Sin(h.oang)); var v = new Vector3(-u.z, 0, u.x); var c = new Vector3(h.ocx, 0, h.ocz); float L = h.oL * .5f + .3f, Wd = h.oW * .5f + .3f, top = e + rh, r = kind == "viil" ? L : Mathf.Max(0, L - Wd);
                Vector3 Pt(float a, float b, float y) { return c + u * a + v * b + Vector3.up * y; }
                var A = Pt(-L, -Wd, e); var B = Pt(L, -Wd, e); var Cc = Pt(L, Wd, e); var D = Pt(-L, Wd, e); var R0 = Pt(-r, 0, top); var R1 = Pt(r, 0, top);
                mb.Quad(B, A, R0, R1, (Vector3.up * Wd - v * rh).normalized, rk, roofC); mb.Quad(D, Cc, R1, R0, (Vector3.up * Wd + v * rh).normalized, rk, roofC);
                if (kind == "viil") { mb.Tri(B, Cc, R1, u, KC.Krohv6, wallC); mb.Tri(D, A, R0, -u, KC.Krohv6, wallC); } else { mb.Tri(Cc, B, R1, (Vector3.up * Wd + u * rh).normalized, rk, roofC); mb.Tri(A, D, R0, (Vector3.up * Wd - u * rh).normalized, rk, roofC); }
            }
            else mb.Cap(p, e, KC.Krohv6, kind == "lame" ? LAME : roofC);
        }
        void FarBlock(int b)
        {
            int bi = b % NBX, bj = b / NBX; var mb = new MB();
            for (int dj = 0; dj < 2; dj++) for (int di = 0; di < 2; di++)
                {
                    int ci = bi * 2 + di, cj = bj * 2 + dj; if (ci >= NCX || cj >= NCZ) continue; int c = cj * NCX + ci;
                    GroundChunk(mb, c, 4);
                    foreach (var rs in cRoad[c]) RoadSeg(mb, Teed[rs.x], rs.y, true);
                    foreach (var n in cHouse[c]) HouseFar(mb, Hooned[n]);
                    foreach (var q in cTree[c]) TreeFar(mb, q);
                    foreach (var n in cSild[c]) SildMesh(mb, Sillad[n], true);
                }
            FarTris += mb.Tris; if (mb.v.Count == 0) return;
            var go = mb.Go("kaug_" + b, transform); var mr = go.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; go.SetActive(false); farGo[b] = go;
        }

        // ---------- lähitükk: kõik detailid; ehitatakse osade kaupa (IEnumerator), et kaader ei hakiks ----------
        IEnumerator BuildChunk(int ci)
        {
            var mb = new MB(); GroundChunk(mb, ci, 1); yield return null;
            int n = 0; foreach (var rs in cRoad[ci]) { RoadSeg(mb, Teed[rs.x], rs.y, false); if (++n % 40 == 0) yield return null; }
            var fmb = Env.On("fotofass") && FotoMat() != null ? new MB() : null; // O-313 (Ott 06.12: „fotofassaadid näevad kohutavad välja“): vaikimisi modelleeritud fassaad – aknad, uks, sügavus; fotolt ainult seina värv (h.fc)
            foreach (var h in cHouse[ci]) { fotoMB = fmb; House(mb, Hooned[h]); fotoMB = null; yield return null; }
            var lmb = LehtMat() != null ? new MB() : null; n = 0; foreach (var q in cTree[ci]) { lehtMB = lmb; TreeNear(mb, q); lehtMB = null; if (++n % 12 == 0) yield return null; }
            foreach (var s in cSild[ci]) SildMesh(mb, Sillad[s], false);
            var al = KuresAuto.Mat() != null ? new List<KuresAuto.Koht>() : null; n = 0; foreach (var di in cDet[ci]) { lehtMB = lmb; autoL = al; DetMesh(mb, Detailid[di]); lehtMB = null; autoL = null; if (++n % 15 == 0) yield return null; } // 02.12 osade kaupa: kõik korraga tegi 150–300 ms kaadri
            yield return null;
            nearTris[ci] = mb.Tris; Tris += mb.Tris;
            if (lmb != null && lmb.v.Count > 0) { nearTris[ci] += lmb.Tris; Tris += lmb.Tris; }
            if (fmb != null && fmb.v.Count > 0) { if (mb.v.Count == 0) mb.Quad(Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.up, KC.Krohv6, VALGE); nearTris[ci] += fmb.Tris; Tris += fmb.Tris; }
            if (mb.v.Count > 0) { nearGo[ci] = mb.Go("tykk_" + ci, transform); nearGo[ci].SetActive(false); Chunks++; yield return null; if (fmb != null && fmb.v.Count > 0) { var fg = fmb.Go("foto", nearGo[ci].transform); fg.GetComponent<MeshRenderer>().sharedMaterial = fotoMat; yield return null; } if (lmb != null && lmb.v.Count > 0) { var lg = lmb.Go("lehed", nearGo[ci].transform); var lr = lg.GetComponent<MeshRenderer>(); lr.sharedMaterial = lehtMat; lr.shadowCastingMode = ShadowCastingMode.Off; yield return null; } foreach (var di in cDet[ci]) if (Detailid[di].k == 4) SiltTekst(nearGo[ci].transform, Detailid[di]); else if (Detailid[di].k == 12) RkTekst(nearGo[ci].transform, Detailid[di]); else if (Detailid[di].k == 33) KiriSeinal(nearGo[ci].transform, Detailid[di]); }
            if (al != null && al.Count > 0) pkL[ci] = al; // parkivad autod: lähedal valmismudelid (KuresLiiklus.ParkKaader)
            if (al != null && al.Count > 0 && nearGo[ci] != null)
            {   // autod: oma läikiv materjal; peen võrk ainult lähimates tükkides (UpdateLod → AutoAste)
                int t0, t1; KuresAuto.Vork("autoK", nearGo[ci].transform, al, 1, out t1).SetActive(false); yield return null; KuresAuto.Vork("autoP", nearGo[ci].transform, al, 0, out t1).SetActive(false); yield return null; KuresAuto.Vork("autoX", nearGo[ci].transform, al, 2, out t0); nearTris[ci] += t0; Tris += t0; AutoAste(ci, lastCam);
            }
            st[ci] = 2;
        }
        List<KuresAuto.Koht> autoL; static Color32 Toon(Color32 c, float f) { return new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), 255); }
        /// O-313 (Ott 06.12: „Klotsu läheb tuimalt läbi seinte ja objektide“): aiad, hekid, müürid, laternad, pingid, prügikastid,
        /// bussiootepaviljonid, lillekastid, purskkaev ja postkast on takistused (ring ämbrites; raadius + keha .25 m)
        public int SeinaRinge, Labipaase;
        List<Vector3>[] wb; // O-313: seinte/aedade/pinkide ringid ainult kõndimisele (kaamera neid ei arvesta – madalad, kaamera liuguks muidu)
        void TakRing(float x, float z, float r) { if (wb == null) wb = new List<Vector3>[bnx * bnz]; for (int bj = Bz(z - r); bj <= Bz(z + r); bj++) for (int bi = Bx(x - r); bi <= Bx(x + r); bi++) { int b = bj * bnx + bi; if (wb[b] == null) wb[b] = new List<Vector3>(); wb[b].Add(new Vector3(x, z, r)); } SeinaRinge++; }
        /// O-313: aiajoone ja tee/raja ristumiskohad = värav/läbipääs (robot jäi linnuse ja aedade taha kinni)
        List<Vector3> Varavad(Vector2[] line)
        {
            var v = new List<Vector3>();
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var a = line[i]; var b = line[i + 1];
                for (int bj = Bz(Mathf.Min(a.y, b.y)); bj <= Bz(Mathf.Max(a.y, b.y)); bj++) for (int bi = Bx(Mathf.Min(a.x, b.x)); bi <= Bx(Mathf.Max(a.x, b.x)); bi++)
                { var l = rb[bj * bnx + bi]; if (l == null) continue; foreach (var rs in l) { var t = Teed[rs.x]; var c = t.p[rs.y]; var d = t.p[rs.y + 1]; var r = b - a; var s = d - c; float den = r.x * s.y - r.y * s.x; if (Mathf.Abs(den) < 1e-6f) continue; var ac = c - a; float tt = (ac.x * s.y - ac.y * s.x) / den, uu = (ac.x * r.y - ac.y * r.x) / den; if (tt < 0 || tt > 1 || uu < 0 || uu > 1) continue; var x = a + r * tt; v.Add(new Vector3(x.x, x.y, Mathf.Max(1.1f, t.w * .5f + .5f))); } }
            }
            return v;
        }
        void SeinTakist()
        {
            const float K = .25f;
            foreach (var d in Detailid)
            {
                if (d.line != null)
                {
                    if (d.k != 5) continue; int t = (int)d.a; float r = (t == 1 ? .45f : t == 3 ? .7f : t == 2 ? .25f : t == 6 ? .32f : .12f) + K;
                    var vv = Env.Hide("varav313") ? null : Varavad(d.line);
                    for (int i = 0; i + 1 < d.line.Length; i++) { var a = d.line[i]; var b = d.line[i + 1]; float L = (b - a).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(L / (r * .9f))); for (int s = 0; s <= n; s++) { if (s == n && i + 2 < d.line.Length) break; var q = Vector2.Lerp(a, b, s / (float)n); bool ava = false; if (vv != null) foreach (var x in vv) if ((new Vector2(x.x, x.y) - q).sqrMagnitude < x.z * x.z) { ava = true; break; } if (ava) { Labipaase++; continue; } TakRing(q.x, q.y, r); } }
                    continue;
                }
                var f = new Vector2(Mathf.Sin(d.a), Mathf.Cos(d.a)); var u = new Vector2(f.y, -f.x);
                switch (d.k)
                {
                    case 0: case 8: TakRing(d.p.x, d.p.y, .18f + K); break;                                   // latern
                    case 2: case 9: case 23: TakRing(d.p.x, d.p.y, .26f + K); break;                           // prügikast, postkast
                    case 31: if (Kohvikuhooaeg) TakRing(d.p.x, d.p.y, .7f + K); break;                           // kohvikulaud
                    case 32: TakRing(d.p.x, d.p.y, .1f + K); break;
                    case 34: { var a3 = new Vector2(Mathf.Cos(d.a), Mathf.Sin(d.a)); for (int i = -1; i <= 1; i++) { var q = d.p + a3 * (i * .75f); TakRing(q.x, q.y, .45f + K); } break; } // valge pink
                    case 36: TakRing(d.p.x, d.p.y, .1f + K); break;
                    case 38: TakRing(d.p.x, d.p.y, .45f + K); break;                                          // puitkuju
                    case 39: { var v = new Vector2(Mathf.Sin(d.a), Mathf.Cos(d.a)); for (float s = -d.L * .5f; s <= d.L * .5f; s += .35f) { var q = d.p + v * s; TakRing(q.x, q.y, .2f + K); } break; } // valge müür
                    case 35: TakRing(d.p.x, d.p.y, .2f + K); break;                                          // sammas
                    case 1: case 10: for (int i = -1; i <= 1; i++) { var q = d.p + u * (i * .55f) - f * .05f; TakRing(q.x, q.y, .3f + K); } break; // pink
                    case 3: { var b = d.p - f * .6f; for (int i = -2; i <= 2; i++) { var q = b + u * (i * .75f); TakRing(q.x, q.y, .55f + K); } break; } // paviljon
                    case 15: TakRing(d.p.x, d.p.y, .85f + K); break;                                           // lillekast
                    case 11: TakRing(d.p.x, d.p.y, 4.4f); break;                                                // purskkaev
                }
            }
            Debug.Log("[K] seinaringe " + SeinaRinge + ", läbipääse " + Labipaase);
        }
        /// 02.12 parkivatest autodest ei saa läbi kõndida: kolm ringi piki kere igas ämbris, kuhu ring ulatub
        void AutoTakist()
        {
            foreach (var d in Detailid)
            {
                if (d.k != 7 || d.line != null || HouseAt(d.p.x, d.p.y, .3f) != null) continue; var f = new Vector2(Mathf.Cos(d.a), Mathf.Sin(d.a));
                for (int i = -1; i <= 1; i++) { var q = d.p + f * (i * 1.35f); const float r = 1.02f; for (int bj = Bz(q.y - r); bj <= Bz(q.y + r); bj++) for (int bi = Bx(q.x - r); bi <= Bx(q.x + r); bi++) { int b = bj * bnx + bi; if (tb[b] == null) tb[b] = new List<Vector3>(); tb[b].Add(new Vector3(q.x, q.y, r)); } }
            }
        }
        void AutoAste(int ci, Vector3 cam)
        {
            var g = nearGo[ci].transform; var p = g.Find("autoP"); if (p == null) return; var b = p.GetComponent<MeshFilter>().sharedMesh.bounds; var x = g.Find("autoX").gameObject; float d2 = b.SqrDistance(cam); bool pg = ParkGlb(ci); bool on = d2 < (p.gameObject.activeSelf ? 36 * 36 : 30 * 30) && !pg, kg = d2 > (x.activeSelf ? 90 * 90 : 100 * 100); if (p.gameObject.activeSelf != on) p.gameObject.SetActive(on); if (x.activeSelf != kg) x.SetActive(kg); var k = g.Find("autoK").gameObject; if (k.activeSelf != (!on && !kg && !pg)) k.SetActive(!on && !kg && !pg);
        }
        void Drop(int ci)
        {
            ParkVabasta(ci);
            if (nearGo[ci] != null) { var mf = nearGo[ci].GetComponent<MeshFilter>(); if (mf != null) Destroy(mf.sharedMesh); foreach (Transform tc in nearGo[ci].transform) if (tc.name == "foto" || tc.name == "lehed" || tc.name == "autoK" || tc.name == "autoP" || tc.name == "autoX") { var m2 = tc.GetComponent<MeshFilter>(); if (m2 != null) Destroy(m2.sharedMesh); } /* 02.12 lapse võrk lekkis */ Destroy(nearGo[ci]); nearGo[ci] = null; Chunks--; }
            Tris -= nearTris[ci]; nearTris[ci] = 0; st[ci] = 0;
        }
        readonly List<int> queue = new List<int>(); IEnumerator job; int jobCi = -1; Vector3 lastCam;
        void Update()
        {
            LiiklusKaader();
            if (Time.unscaledTime >= nextT) { nextT = Time.unscaledTime + .2f; var c = CamRig.I != null && CamRig.I.Cam != null ? CamRig.I.Cam.transform.position : Spawn; UpdateLod(c, false); }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.Elapsed.TotalMilliseconds < BUDGET_MS)
            {
                if (job == null)
                {
                    if (queue.Count == 0) break; int ci = queue[0]; queue.RemoveAt(0); if (st[ci] != 1) continue;
                    jobCi = ci; job = BuildChunk(ci);
                }
                if (!job.MoveNext()) { job = null; jobCi = -1; }
            }
        }
        float nextT;
        /// nähtavus kaamera järgi; sync = ehita puuduvad lähitükid kohe (algus, robotipildid)
        public void UpdateLod(Vector3 cam, bool sync = true)
        {
            if (farGo == null) return; lastCam = cam; int vis = 0, visF = 0; float lag = 999;
            for (int b = 0; b < farGo.Length; b++)
            {
                int bi = b % NBX, bj = b / NBX; float x0 = X0 + bi * FB, z0 = Z0 + bj * FB;
                float dx = Mathf.Max(0, Mathf.Max(x0 - cam.x, cam.x - (x0 + FB))), dz = Mathf.Max(0, Mathf.Max(z0 - cam.z, cam.z - (z0 + FB))); float d = Mathf.Sqrt(dx * dx + dz * dz);
                bool near = !ShowAll && d < NEAR_M, all = true;
                for (int dj = 0; dj < 2; dj++) for (int di = 0; di < 2; di++)
                    {
                        int ci = bi * 2 + di, cj = bj * 2 + dj; if (ci >= NCX || cj >= NCZ) continue; int c = cj * NCX + ci;
                        if (near)
                        {
                            if (st[c] != 2)
                            {
                                if (sync) { if (c == jobCi) { while (job.MoveNext()) { } job = null; jobCi = -1; } else { st[c] = 1; var e = BuildChunk(c); while (e.MoveNext()) { } } }
                                else if (st[c] == 0) { st[c] = 1; queue.Add(c); }
                            }
                            if (st[c] != 2) all = false;
                        }
                        else if (st[c] == 2 && d > DROP_M) Drop(c);
                        else if (st[c] == 1 && c != jobCi) st[c] = 0;
                    }
                bool showNear = near && all; if (near && !all) lag = Mathf.Min(lag, d);
                for (int dj = 0; dj < 2; dj++) for (int di = 0; di < 2; di++)
                    {
                        int ci = bi * 2 + di, cj = bj * 2 + dj; if (ci >= NCX || cj >= NCZ) continue; var g = nearGo[cj * NCX + ci]; if (g == null) continue;
                        if (g.activeSelf != showNear) g.SetActive(showNear); if (showNear) { vis++; AutoAste(cj * NCX + ci, cam); }
                    }
                var f = farGo[b]; if (f != null) { bool on = !showNear && (ShowAll || d < FAR_M); if (f.activeSelf != on) f.SetActive(on); if (on) visF++; }
            }
            Visible = vis; VisibleFar = visF; Lag = lag; Queue = queue.Count + (job != null ? 1 : 0);
            if (!sync && queue.Count > 1) queue.Sort((a, b) => ChDist(a, cam).CompareTo(ChDist(b, cam)));
        }
        float ChDist(int c, Vector3 cam) { float x = X0 + (c % NCX + .5f) * CH - cam.x, z = Z0 + (c / NCX + .5f) * CH - cam.z; return x * x + z * z; }

        // ---------- käidavus, maapind, kaamera ----------
        const float BK = 16; List<int>[] bb; List<Vector2Int>[] rb; List<Vector3>[] tb; int bnx, bnz;
        void Buckets()
        {
            if (bb != null) return; bnx = Mathf.CeilToInt((X1 - X0) / BK); bnz = Mathf.CeilToInt((Z1 - Z0) / BK); bb = new List<int>[bnx * bnz]; rb = new List<Vector2Int>[bnx * bnz]; tb = new List<Vector3>[bnx * bnz];
            for (int n = 0; n < Hooned.Count; n++) { var r = Hooned[n].bb; for (int j = Bz(r.yMin); j <= Bz(r.yMax); j++) for (int i = Bx(r.xMin); i <= Bx(r.xMax); i++) { int k = j * bnx + i; if (bb[k] == null) bb[k] = new List<int>(); bb[k].Add(n); } }
            for (int t = 0; t < Teed.Count; t++)
            {
                float m = Teed[t].w * .5f + 4;
                for (int s = 0; s + 1 < Teed[t].p.Length; s++)
                {
                    var a = Teed[t].p[s]; var b = Teed[t].p[s + 1];
                    for (int j = Bz(Mathf.Min(a.y, b.y) - m); j <= Bz(Mathf.Max(a.y, b.y) + m); j++) for (int i = Bx(Mathf.Min(a.x, b.x) - m); i <= Bx(Mathf.Max(a.x, b.x) + m); i++) { int k = j * bnx + i; if (rb[k] == null) rb[k] = new List<Vector2Int>(); rb[k].Add(new Vector2Int(t, s)); }
                }
            }
        }
        int Bx(float x) { return Mathf.Clamp(Mathf.FloorToInt((x - X0) / BK), 0, bnx - 1); }
        int Bz(float z) { return Mathf.Clamp(Mathf.FloorToInt((z - Z0) / BK), 0, bnz - 1); }
        bool NearRoad(float x, float z, float m) { var l = rb[Bz(z) * bnx + Bx(x)]; if (l == null) return false; var q = new Vector2(x, z); foreach (var rs in l) { var t = Teed[rs.x]; if (SegDist(q, t.p[rs.y], t.p[rs.y + 1]) < t.w * .5f + m) return true; } return false; }
        public Hoone HouseAt(float x, float z, float pad = 0)
        {
            Buckets(); var l = bb[Bz(z) * bnx + Bx(x)]; if (l == null) return null;
            foreach (var n in l) { var h = Hooned[n]; if (x < h.bb.xMin - pad || x > h.bb.xMax + pad || z < h.bb.yMin - pad || z > h.bb.yMax + pad) continue; if (InPoly(h.p, x, z)) return h; if (pad > 0) { var q = new Vector2(x, z); for (int i = 0; i < h.p.Length; i++) if (SegDist(q, h.p[i], h.p[(i + 1) % h.p.Length]) < pad) return h; } } // 02.12 pad päris seinast, mitte ümbriskastist (viltuse maja ümber kadusid puud)
            return null;
        }
        public float Ground(Vector3 p) { float y; if (OnSild(p, out y)) return y; return Hb(p.x, p.z); }
        /// 05.12: ajutised takistused (jõulukuusk, turuletid): Walk ja Vaba arvestavad, TakistusedMaha võtab kõik ära
        /// 05.12: grupp (0 tähtpäevad, 2 mereäär), et ühe rühma mahavõtt teist ei puudutaks
        readonly List<Vector4> lisaTak = new List<Vector4>();
        public void Takistus(float x, float z, float r, int grupp = 0) { Buckets(); var q = new Vector3(x, z, r); for (int bj = Bz(z - r); bj <= Bz(z + r); bj++) for (int bi = Bx(x - r); bi <= Bx(x + r); bi++) { int b = bj * bnx + bi; if (tb[b] == null) tb[b] = new List<Vector3>(); tb[b].Add(q); } lisaTak.Add(new Vector4(x, z, r, grupp)); }
        public void TakistusedMaha(int grupp = 0) { if (tb == null) return; foreach (var q4 in lisaTak) { if ((int)q4.w != grupp) continue; var q = new Vector3(q4.x, q4.y, q4.z); for (int bj = Bz(q.y - q.z); bj <= Bz(q.y + q.z); bj++) for (int bi = Bx(q.x - q.z); bi <= Bx(q.x + q.z); bi++) { var l = tb[bj * bnx + bi]; if (l != null) l.Remove(q); } } lisaTak.RemoveAll(q4 => (int)q4.w == grupp); }
        public bool Walk(Vector3 p)
        {
            if (p.x < X0 + 4 || p.x > X1 - 4 || p.z < Z0 + 4 || p.z > Z1 - 4) return false;
            float sy; if (OnSild(p, out sy)) return true;
            if (Hb(p.x, p.z) < .35f) return false; // vesi
            if (HouseAt(p.x, p.z, Env.Hide("seinad") ? 0 : .22f) != null) return false; // O-313: keha ei lähe poolenisti seina sisse
            var l = tb[Bz(p.z) * bnx + Bx(p.x)]; if (l != null) foreach (var t in l) if ((new Vector2(t.x, t.y) - new Vector2(p.x, p.z)).sqrMagnitude < t.z * t.z) return false;
            if (wb != null) { l = wb[Bz(p.z) * bnx + Bx(p.x)]; if (l != null) foreach (var t in l) if ((new Vector2(t.x, t.y) - new Vector2(p.x, p.z)).sqrMagnitude < t.z * t.z) return false; }
            return true;
        }
        public bool Solid(Vector3 p) { var h = HouseAt(p.x, p.z); return h != null && p.y < h.top + .5f; }
    }
}
