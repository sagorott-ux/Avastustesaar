// O-262 koormustest: Lohesaar hall saar ~600 × 600 m, 9 piirkonda + 3 taevasaart (kontseptsioon https://claude.ai/artifact/TRNKWrRTpH1iDvLGPB7YvM).
// Eesmärk: kas nii suur saar mahub telefoni piiridesse (30 FPS, ≤ 300k kolmnurka, ≤ 150 kutset). Ilu pole eesmärk – kujud on lihtsad.
// Tükid 64 m (10 × 10). Igal tükil 2 võrku: lähedal (≤ LOD_M) maapind 2 m ruuduga, puud võraga, majad katusega; kaugel maapind 8 m, puu = püramiid, maja = kast.
// Kõik ühe tüki asjad ühes võrgus (KAtlas + klaas) → 1–2 kutset tüki kohta. Tükkide servas „põll“ alla (praod LOD-piiril ei paista).
// Maapind = valem H(x, z) (Klotsu kõnnib selle järgi). Põhi = +z. Robot: -kseq lohemoot (Capture.LoheMoot), -kmin minutid.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public partial class Lohesaar
    {
        public const int NC = 10;
        public const float CH = 64, LOD_M = 150, CULL_M = 290, HALF = NC * CH / 2;
        // CULL_M: udu lõpp 190 × FogScale 1,32 ≈ 251 m (sügavus z); 290 m kaugemal olev tükk on ka kaadri serval udu taga (telefon 24.11: 160 kutset > 150)
        public Vector3 Spawn; public float SpawnYaw = 0; public readonly List<Vector4> CamBlock = new List<Vector4>(); // 27.11 kaadrikaamera: x, z, raadius, ülemine kõrgus (külamajad, platsi puu) – neil pole põrkekehasid
        public readonly List<Vector3> Tour = new List<Vector3>();
        public int TrisNear, TrisFar, TrisSky, Chunks, Trees, Houses, TourBad, LodSwitches; public float BuildMs;
        public bool ShowAll;
        readonly GameObject[,] nearGo = new GameObject[NC, NC], farGo = new GameObject[NC, NC];
        readonly int[,] state = new int[NC, NC];
        readonly List<Rect> block = new List<Rect>();
        readonly List<Vector3> trunks = new List<Vector3>();

        /// 9 piirkonda (nimi, kese xz) – kaart dokumendis
        public static readonly string[] RegName = { "Sadamalinn", "Klotsu küla", "Vanapuu + Peegeljärv", "Kosemets", "Kristallimägi", "Lumetipp", "Talud + veskid", "Geisrite org", "Korallilaguun" };
        public static readonly Vector2[] RegPos = { new Vector2(0, -205), new Vector2(0, -40), new Vector2(0, 70), new Vector2(-160, 130), new Vector2(0, 185), new Vector2(158, 150), new Vector2(195, 10), new Vector2(130, -120), new Vector2(-175, -95) };
        static readonly Vector2 LAKE = new Vector2(34, 46);
        static float lakeL = float.NaN;
        public static float LakeLevel { get { if (float.IsNaN(lakeL)) lakeL = HRaw(LAKE.x, LAKE.y) - .6f; return lakeL; } }

        // ---------- maapind ----------
        static float G(float x, float z, float r, float cx, float cz) { float dx = x - cx, dz = z - cz; return Mathf.Exp(-(dx * dx + dz * dz) / (r * r)); }
        public static float Land(float x, float z)
        {
            float n = Mathf.PerlinNoise(x * .012f + 31.3f, z * .012f + 7.1f);
            float rr = Mathf.Sqrt((x / 285f) * (x / 285f) + (z / 275f) * (z / 275f)) + (n - .5f) * .12f;
            { float a = Mathf.Atan2(z, x), sea = 1 - Mathf.Exp(-(a + Mathf.PI / 2) * (a + Mathf.PI / 2) / .3f); // O-268 lahed ja neemed; lõunas sadama ümbrus jääb
              rr += sea * (.045f * Mathf.Sin(3 * a + .5f) + .03f * Mathf.Sin(5 * a + 1.3f) + .016f * Mathf.Sin(9 * a + 2.1f)); }
            float t = Mathf.Clamp01((1f - rr) / .14f); return t * t * (3 - 2 * t);
        }
        static float HRaw(float x, float z)
        {
            float n = Mathf.PerlinNoise(x * .012f + 31.3f, z * .012f + 7.1f), n2 = Mathf.PerlinNoise(x * .04f + 3f, z * .04f + 11f);
            float land = Land(x, z);
            float h = -5 + land * (7.5f + n * 6 + n2 * 2);
            { float hill = Mathf.PerlinNoise(x * .018f + 50f, z * .018f + 20f), h2 = Mathf.PerlinNoise(x * .045f + 9f, z * .045f + 33f); h += land * (Mathf.Max(0, hill - .45f) * 16f + Mathf.Max(0, hill - .38f) * 30f * HillMask(x, z) * (.75f + .5f * h2)); } // O-268 künkad; kõrged künkad paikade ja teede vahel
            h += land * (42 * G(x, z, 70, 0, 195) + 30 * G(x, z, 50, 160, 152) + 9 * G(x, z, 55, 0, 70) + 10 * G(x, z, 70, -160, 140));
            h -= 4 * G(x, z, 45, 130, -120);
            h -= land * RiverCarve(x, z); // O-268 jõesängid (LoheKaart.cs)
            h = Mathf.Lerp(h, -1.2f, Mathf.Clamp01(G(x, z, 55, -175, -95) * 1.6f));
            h = Mathf.Lerp(h, Terr(x, z), TMask(x, z)); // Sadamalinn: astmed sadamast üles (O-264, LoheLinn.cs)
            h = Mathf.Lerp(h, KylaH(x, z), Mathf.Clamp01(G(x, z, 46, 0, -40) * 1.6f)); // Klotsu küla: tõstetud plats, terrass, künkad (O-265 v3, LoheKyla.cs)
            h = Mathf.Lerp(h, 6f, Mathf.Clamp01(G(x, z, 45, 195, 10) * 1.4f));
            h = Mathf.Lerp(h, LT_PLATOO, Mathf.Clamp01(G(x, z, 11, LT_MAJA.x, LT_MAJA.y) * 2f)); h = Mathf.Lerp(h, 26f, Mathf.Clamp01(G(x, z, 10, LT_JARV.x, LT_JARV.y) * 2f)); // Lumetipp: maja tasandik, jäätunud järv (O-267)
            return h;
        }
        public static float H(float x, float z)
        {
            float h = HRaw(x, z); float w = Mathf.Clamp01(G(x, z, 20, LAKE.x, LAKE.y) * 1.8f);
            return w > .001f ? Mathf.Lerp(h, LakeLevel - 1f, w) : h;
        }
        static Vector3 Nrm(float x, float z) { const float e = 1f; return new Vector3(H(x - e, z) - H(x + e, z), 2 * e, H(x, z - e) - H(x, z + e)).normalized; }
        static float Slope(float x, float z) { var n = Nrm(x, z); return Mathf.Sqrt(1 - n.y * n.y) / Mathf.Max(.05f, n.y); }

        public float Ground(Vector3 p) { return Env.Hide("maavork") ? H(p.x, p.z) : Mathf.Max(H(p.x, p.z), MeshH(p.x, p.z, 2f)); } // 28.11 (Ott: „Klotsu läheb läbi maapinna“): nähtav maastik on 2 m võrk, mitte sile H
        public bool Walk(Vector3 p)
        {
            if (SolidAt(p.x, p.z)) return false; // tahke kaart enne (odav)
            float h = H(p.x, p.z); if (h < .3f) return false;
            if ((new Vector2(p.x, p.z) - LAKE).sqrMagnitude < 26 * 26 && h < LakeLevel - .2f) return false;
            if (Slope(p.x, p.z) > 1.1f && !OnLane(p.x, p.z)) return false; // 28.11 trepid alleedel läbitavad
            var q = new Vector2(p.x, p.z); Buckets(); int k = Bi(p.z) * BN + Bi(p.x);
            if (bb[k] != null) foreach (var i in bb[k]) if (block[i].Contains(q)) return false;
            if (tb[k] != null) foreach (var i in tb[k]) { var t = trunks[i]; if ((new Vector2(t.x, t.z) - q).sqrMagnitude < t.y * t.y) return false; }
            return true;
        }
        // Walk/Solid kiirelt: takistused 16 m ruutudesse (tihe Sadamalinn: ~300 maja/müüri + ~940 tüve; robot kontrollib 45 000 lahtrit)
        const float BK = 16; const int BN = (int)(2 * HALF / BK); List<int>[] bb, tb; int bbN, tbN;
        static int Bi(float v) { return Mathf.Clamp(Mathf.FloorToInt((v + HALF) / BK), 0, BN - 1); }
        void Buckets()
        {
            if (bb == null) { bb = new List<int>[BN * BN]; tb = new List<int>[BN * BN]; }
            for (; bbN < block.Count; bbN++) { var r = block[bbN]; for (int j = Bi(r.yMin); j <= Bi(r.yMax); j++) for (int i = Bi(r.xMin); i <= Bi(r.xMax); i++) { int k = j * BN + i; if (bb[k] == null) bb[k] = new List<int>(); bb[k].Add(bbN); } }
            for (; tbN < trunks.Count; tbN++) { var t = trunks[tbN]; for (int j = Bi(t.z - t.y); j <= Bi(t.z + t.y); j++) for (int i = Bi(t.x - t.y); i <= Bi(t.x + t.y); i++) { int k = j * BN + i; if (tb[k] == null) tb[k] = new List<int>(); tb[k].Add(tbN); } }
        }

        /// kaamera ei lähe majade sisse (CamRig.Solid)
        public static string SolidWhy = "";
        public bool Solid(Vector3 p)
        {
            if (p.y > H(p.x, p.z) + 16) return false; var q = new Vector2(p.x, p.z); Buckets(); int k = Bi(p.z) * BN + Bi(p.x);
            if (bb[k] != null) foreach (var i in bb[k]) if (block[i].width > 1.5f && block[i].height > 1.5f && (block[i].Contains(q) || (blockTop.ContainsKey(i) && new Rect(block[i].x - 1f, block[i].y - 1f, block[i].width + 2f, block[i].height + 2f).Contains(q)))) { /* majal +1 m katuse üleulatus (telefonipilt: kaamera katuse sees) */ float bt; SolidWhy = block[i] + " top " + (blockTop.TryGetValue(i, out bt) ? bt.ToString("F1") : "-") + " y " + p.y.ToString("F1") + " H " + H(p.x, p.z).ToString("F1"); /* 28.11: laternapostid, lipuvardad jms (0,4 m ruudud) saatsid kaamera ülaltvaatesse */ if (!blockTop.TryGetValue(i, out bt) || p.y <= bt + .6f) return true; } return false;
        }
        public void AddBlock(Rect r) { block.Add(r); }
        /// robot: kas puutüvi on lähemal kui r (Wide ristproovid lasksid tüve vahelt läbi → Klotsu jäi puu taha kinni, v2c)
        public bool NearTrunk(Vector3 p, float r)
        {
            Buckets(); var q = new Vector2(p.x, p.z);
            for (int j = Bi(p.z - r); j <= Bi(p.z + r); j++) for (int i = Bi(p.x - r); i <= Bi(p.x + r); i++)
                { var l = tb[j * BN + i]; if (l != null) foreach (var n in l) { var t = trunks[n]; float e = t.y + r; if ((new Vector2(t.x, t.z) - q).sqrMagnitude < e * e) return true; } }
            return false;
        }

        // ---------- ringtee (robot + rada maapinnal) ----------
        // robotiringtee = põhiplaani ringtee (O-268, LoheKaart.cs); RoadDist ka seal
        static Vector2[] TOUR { get { return RING; } }

        static KC Col(float x, float z, float h, float sl, float road)
        {
            if (h < 1.1f) return KC.Liiv;
            if (z < -226 && z > -252 && Mathf.Abs(x) < 17) return KC.Tanav; // sadama munakiviplats (O-264)
            if (road < 2.2f) return G(x, z, 48, 0, -205) > .35f ? KC.Tanav : KC.Rada; // Sadamalinnas munakivi (O-264)
            if (h > 34 && x > 70) return KC.Vaht;
            if (h > 12 && G(x, z, 70, 158, 150) > .3f) return KC.Vaht; // Lumetipp lumine (O-267)
            if (sl > .8f) return x > 70 ? KC.Kalju2 : KC.Kalju;
            if (h > 30) return KC.Kalju3;
            if (G(x, z, 40, 130, -120) > .45f) return KC.Kalju3;
            if (G(x, z, 60, 0, -40) > .25f) return KylaMuru(x, z); // kirju muru (Gemini: soe ja tume roheline vaheldub, lilled)
            if (!Env.Hide("lohesujuv")) { float m = Mathf.PerlinNoise(x * .021f + 13.7f, z * .021f + 5.3f) + .25f * Mathf.PerlinNoise(x * .09f + 2f, z * .09f + 7f); if (m > .86f) return KC.MuruTume; if (m < .42f) return KC.MuruSoe; } // 26.11: aasal heledamad ja tumedamad laigud (sujuvad)
            return KC.Muru;
        }

        public static Lohesaar Build(Transform parent)
        {
            var s = new Lohesaar(); float t0 = Time.realtimeSinceStartup; s.Make(parent); s.BuildMs = Mathf.Round((Time.realtimeSinceStartup - t0) * 1000); return s;
        }

        KB[,] nb = new KB[NC, NC], fb = new KB[NC, NC];
        KB Near(float x, float z) { int i, j; return Idx(x, z, out i, out j) ? nb[i, j] : null; }
        KB[,] fnb = new KB[NC, NC], ffb = new KB[NC, NC]; // 26.11 hajuva servaga teed/rajad (läbipaistev)
        KB NearF(float x, float z) { int i, j; return Idx(x, z, out i, out j) ? fnb[i, j] : null; }
        KB FarF(float x, float z) { int i, j; return Idx(x, z, out i, out j) ? ffb[i, j] : null; }
        KB Far(float x, float z) { int i, j; return Idx(x, z, out i, out j) ? fb[i, j] : null; }
        static bool Idx(float x, float z, out int i, out int j) { i = Mathf.FloorToInt((x + HALF) / CH); j = Mathf.FloorToInt((z + HALF) / CH); return i >= 0 && j >= 0 && i < NC && j < NC; }

        void Make(Transform parent)
        {
            for (int i = 0; i < NC; i++) for (int j = 0; j < NC; j++) { nb[i, j] = new KB { Solid = false }; fb[i, j] = new KB { Solid = false }; fnb[i, j] = new KB { Solid = false, Fade = true }; ffb[i, j] = new KB { Solid = false, Fade = true }; }
            bool vc = !Env.Hide("lohevarv"); // O-266: sujuv muru + maa tumedam majade/puude ümber (-kpeida lohevarv = vana)
            for (int i = 0; i < NC; i++) for (int j = 0; j < NC; j++)
                {
                    if (vc) { nb[i, j].Shade = GroundShade; fb[i, j].Shade = GroundShade; fnb[i, j].Shade = GroundShade; ffb[i, j].Shade = GroundShade; }
                    int a0 = nb[i, j].VertCount; Terrain(nb[i, j], i, j, 2f, true); nb[i, j].ShadeRange(a0, nb[i, j].VertCount);
                    int b0 = fb[i, j].VertCount; Terrain(fb[i, j], i, j, 8f, false); fb[i, j].ShadeRange(b0, fb[i, j].VertCount);
                }
            LoheElu.Korstnad.Clear(); LoheElu.Udu.Clear(); LoheElu.Laternad.Clear(); LoheLinnKit(true); Teelint(); Linn(); Village(); Farms(); Vanapuu(); Kosemets(); Crystals(); Lumetipp(); Network(); Geysers(); Rocks(); Forest(); Taimestik(); // Linn() = Sadamalinn koos sadamaga (LoheLinn.cs, O-264)
            var root = new GameObject("lohesaar").transform; root.SetParent(parent, false);
            for (int i = 0; i < NC; i++) for (int j = 0; j < NC; j++)
                {
                    if (nb[i, j].Tris == 0) continue;
                    TrisNear += nb[i, j].Tris; TrisFar += fb[i, j].Tris; Chunks++;
                    nearGo[i, j] = nb[i, j].Go("lohe_l_" + i + "_" + j, root); farGo[i, j] = fb[i, j].Go("lohe_k_" + i + "_" + j, root);
                    if (fnb[i, j].Tris > 0) fnb[i, j].Go("tee_l_" + i + "_" + j, nearGo[i, j].transform);
                    if (ffb[i, j].Tris > 0) ffb[i, j].Go("tee_k_" + i + "_" + j, farGo[i, j].transform);
                    nearGo[i, j].isStatic = true; farGo[i, j].isStatic = true; nearGo[i, j].SetActive(false); farGo[i, j].SetActive(true); state[i, j] = 1;
                }
            SolidMap(); nb = null; fb = null; fnb = null; ffb = null;
            SkyIslands(root); VeskiTiivad(root); Lake(root); Vahujoon(root); KylaVesi(root); LakeCritters(root); KoseVesi(root); RiverWater(root); LoheLinnKit(false); PuudInit(root); LoheElu.Make(root); foreach (var kv in Kit) if (kv.Key == "Lantern_Wall") LoheElu.Laternad.Add(kv.Value.MultiplyPoint3x4(new Vector3(0, .9f, 1f)));
            // lennu nõks (lohemoot 24.11: 67 ms): lähitüki võrk läks GPU-sse alles esimesel joonistamisel → kõik võrgud üles kohe ehitusel; LOD-vahetused jaotatakse kaadritele (LoheLod). -kpeida lodjaotus = vana viis
            Spread = !Env.Hide("lodjaotus");
            if (Spread) foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) mf.sharedMesh.UploadMeshData(false);
            root.gameObject.AddComponent<LoheLod>().S = this;
            // ringtee: 4 m sammudega, iga punkt kõnnitav?
            for (int k = 0; k + 1 < TOUR.Length; k++)
            {
                var a = TOUR[k]; var b = TOUR[k + 1]; int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 4f));
                for (int q = 0; q < n; q++) { var p = Vector2.Lerp(a, b, q / (float)n); var w = new Vector3(p.x, H(p.x, p.y), p.y); Tour.Add(w); if (!Walk(w)) { TourBad++; Debug.Log("[K] ringtee kõnnitamatu (" + p.x.ToString("0") + ", " + p.y.ToString("0") + ") h " + w.y.ToString("0.0") + " kalle " + Slope(p.x, p.y).ToString("0.00")); } }
            }
            Spawn = Tour[0]; SpawnYaw = 0;
            Debug.Log("[K] lohesaar: " + Chunks + " tükki, kolmnurki lähedal " + TrisNear + " / kaugel " + TrisFar + " / taevasaared " + TrisSky + ", puid " + Trees + ", maju " + Houses + ", ringtee " + Tour.Count + " punkti (kõnnitamatu " + TourBad + ")");
        }

        void Terrain(KB kb, int ci, int cj, float st, bool near)
        {
            float x0 = -HALF + ci * CH, z0 = -HALF + cj * CH; int n = Mathf.RoundToInt(CH / st);
            // 26.11 (Ott: „üleminekud sujuvamaks, kaota kandilised servad“): nurkade värviklass (nihutatud juhuslikult) → ruudus kahe tekstuuri sujuv segu
            bool bl = !Env.Hide("lohesujuv"); KC[] cc = null;
            // 26.11 laadimine: nurkade kõrgus ja normaal korra (enne iga ruut 4 + 16 H-kutset → laadimine 11 s)
            int N1 = n + 1; var hg = new float[N1 * N1]; var ng = new Vector3[N1 * N1];
            for (int a = 0; a <= n; a++) for (int b = 0; b <= n; b++) { float x = x0 + a * st, z = z0 + b * st; hg[a * N1 + b] = H(x, z); ng[a * N1 + b] = Nrm(x, z); }
            if (bl)
            {   // nurga klass: kõrgus ja kalle nurgast, piirkonnad/teed juhuslikult nihutatud kohast (looduslik serv)
                cc = new KC[N1 * N1];
                for (int a = 0; a <= n; a++) for (int b = 0; b <= n; b++)
                    {
                        float x = x0 + a * st, z = z0 + b * st; float jx = (U.Hash(Mathf.RoundToInt(x * 2), Mathf.RoundToInt(z * 2), 301) - .5f) * st * .7f, jz = (U.Hash(Mathf.RoundToInt(x * 2), Mathf.RoundToInt(z * 2), 302) - .5f) * st * .7f;
                        var nn = ng[a * N1 + b]; float rd = RoadDist(x + jx, z + jz); if (TeelintOn && !InTown(x + jx, z + jz)) rd = near ? rd + 1.2f : 99f; else if (!near) rd -= 2.4f;
                        cc[a * N1 + b] = Col(x + jx, z + jz, hg[a * N1 + b], Mathf.Sqrt(1 - nn.y * nn.y) / Mathf.Max(.05f, nn.y), rd);
                    }
            }
            for (int a = 0; a < n; a++) for (int b = 0; b < n; b++)
                {
                    float xa = x0 + a * st, xb = xa + st, za = z0 + b * st, zb = za + st;
                    float h00 = hg[a * N1 + b], h01 = hg[a * N1 + b + 1], h11 = hg[(a + 1) * N1 + b + 1], h10 = hg[(a + 1) * N1 + b];
                    Vector3 n00 = ng[a * N1 + b], n01 = ng[a * N1 + b + 1], n11 = ng[(a + 1) * N1 + b + 1], n10 = ng[(a + 1) * N1 + b];
                    if (Mathf.Max(Mathf.Max(h00, h01), Mathf.Max(h11, h10)) < -4.9f) continue; // 26.11: madal veealune serv oli ülalt trepiline (−2,5 m) → peaaegu merepõhjani (−5)
                    float cx = xa + st / 2, cz = za + st / 2; float hc = (h00 + h01 + h11 + h10) / 4;
                    float rd = RoadDist(cx, cz); if (TeelintOn && (LinnLint || !InTown(cx, cz))) rd = near ? rd + 1.2f : 99f; else if (!near) rd -= 2.4f; // teelint (LoheKaart): ruudu alla ainult tee südamik; kaugel 8 m ruut: tee laiemalt, muidu sakiline
                    var nc = (n00 + n01 + n11 + n10).normalized; var k = Col(cx, cz, hc, Mathf.Sqrt(1 - nc.y * nc.y) / Mathf.Max(.05f, nc.y), rd);
                    KC k2 = k; float w00 = 0, w01 = 0, w11 = 0, w10 = 0;
                    if (bl) { KC c00 = cc[a * (n + 1) + b], c01 = cc[a * (n + 1) + b + 1], c11 = cc[(a + 1) * (n + 1) + b + 1], c10 = cc[(a + 1) * (n + 1) + b]; if (c00 != k) k2 = c00; else if (c01 != k) k2 = c01; else if (c11 != k) k2 = c11; else if (c10 != k) k2 = c10; if (k2 != k) { w00 = c00 == k2 ? 1 : 0; w01 = c01 == k2 ? 1 : 0; w11 = c11 == k2 ? 1 : 0; w10 = c10 == k2 ? 1 : 0; } }
                    if (bl)
                    {   // 26.11 rand: liiv ↔ muru pideva kaaluga kõrguse järgi (binaarsed nurgad andsid kaugel 8 m ruutudes saehamba)
                        float mn = Mathf.Min(Mathf.Min(h00, h01), Mathf.Min(h11, h10)), mx = Mathf.Max(Mathf.Max(h00, h01), Mathf.Max(h11, h10));
                        System.Func<float, float> WL = hh => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.75f, .65f, hh));
                        if (k != KC.Liiv && mn < 1.75f && (k2 == k || k2 == KC.Liiv)) { k2 = KC.Liiv; w00 = WL(h00); w01 = WL(h01); w11 = WL(h11); w10 = WL(h10); }
                        else if (k == KC.Liiv && mx > .65f) { if (k2 == k) { k2 = CellCol(xb, zb, near); if (k2 == KC.Liiv) k2 = KC.Muru; } w00 = 1 - WL(h00); w01 = 1 - WL(h01); w11 = 1 - WL(h11); w10 = 1 - WL(h10); }
                    }
                    if (k2 != k && (k == KC.Tanav || k2 == KC.Tanav) && InTown(cx, cz)) k2 = k; // Sadamalinna munakivitänavad jäävad teravad (sujuv serv oli porine)
                    if (k2 != k) kb.QuadNB(new Vector3(xa, h00, za), new Vector3(xa, h01, zb), new Vector3(xb, h11, zb), new Vector3(xb, h10, za), n00, n01, n11, n10, k, k2, w00, w01, w11, w10);
                    else kb.QuadN(new Vector3(xa, h00, za), new Vector3(xa, h01, zb), new Vector3(xb, h11, zb), new Vector3(xb, h10, za), n00, n01, n11, n10, k);
                    kb.Lay(KAtlas.MaaKiht(k), KAtlas.MaaKiht(k2)); // Gemini maapinnatekstuur (AtlasVC _Ground)
                    // põll tüki servas (3 m alla)
                    if (a == 0) Skirt(kb, new Vector3(xa, h00, za), new Vector3(xa, h01, zb), new Vector3(-1, 0, 0));
                    if (a == n - 1) Skirt(kb, new Vector3(xb, h10, za), new Vector3(xb, h11, zb), new Vector3(1, 0, 0));
                    if (b == 0) Skirt(kb, new Vector3(xa, h00, za), new Vector3(xb, h10, za), new Vector3(0, 0, -1));
                    if (b == n - 1) Skirt(kb, new Vector3(xa, h01, zb), new Vector3(xb, h11, zb), new Vector3(0, 0, 1));
                }
        }
        void LoheLinnKit(bool on) { KitOut = on && !Env.Hide("kit") ? Kit : null; Debug.Log(on ? "[K] kit algab" : "[K] kit osi " + Kit.Count); }
        static KC CellCol(float x, float z, bool near) { float rd = RoadDist(x, z); if (TeelintOn && !InTown(x, z)) rd = near ? rd + 1.2f : 99f; else if (!near) rd -= 2.4f; return Col(x, z, H(x, z), Slope(x, z), rd); }
        static void Skirt(KB kb, Vector3 p, Vector3 q, Vector3 outDir) { QuadOut(kb, p, q, q + Vector3.down * 3, p + Vector3.down * 3, outDir, KC.Kalju, -1); }
        /// nelinurk, mille esikülg on outDir poole (järjekord pööratakse vajadusel)
        static void QuadOut(KB kb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outDir, KC k, float tile = 2f)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, d - a), outDir) >= 0) kb.Quad(a, b, c, d, k, tile); else kb.Quad(a, d, c, b, k, tile);
        }
        static void TriOut(KB kb, Vector3 a, Vector3 b, Vector3 c, Vector3 outDir, KC k)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outDir) >= 0) kb.Tri(a, b, c, k); else kb.Tri(a, c, b, k);
        }

        // ---------- maja: lähedal seinad + viilkatus + uks + aknad, kaugel kast ----------
        void House(float x, float z, float w, float d, int floors, int wall, int roof, bool alongX)
        {
            float y = Mathf.Min(Mathf.Min(H(x - w / 2, z - d / 2), H(x + w / 2, z - d / 2)), Mathf.Min(H(x - w / 2, z + d / 2), H(x + w / 2, z + d / 2))) - .3f;
            float top = Mathf.Max(Mathf.Max(H(x - w / 2, z - d / 2), H(x + w / 2, z - d / 2)), Mathf.Max(H(x - w / 2, z + d / 2), H(x + w / 2, z + d / 2)));
            float hgt = (top - y) + floors * 3f; var lo = new Vector3(x - w / 2, y, z - d / 2); var hi = new Vector3(x + w / 2, y + hgt, z + d / 2);
            var kw = (KC)((int)KC.Krohv0 + ((wall % 8) + 8) % 8); var kr = (KC)((int)KC.Katus0 + ((roof % 6) + 6) % 6);
            var nk = Near(x, z); var fk = Far(x, z); if (nk == null) return;
            nk.Box(lo, hi, kw, kw, false);
            float rh = Mathf.Min(w, d) * .45f; var o = .35f;
            if (alongX)
            {
                var r0 = new Vector3(lo.x - o, hi.y, lo.z - o); var r1 = new Vector3(hi.x + o, hi.y, lo.z - o); var r2 = new Vector3(hi.x + o, hi.y, hi.z + o); var r3 = new Vector3(lo.x - o, hi.y, hi.z + o);
                var ra = new Vector3(lo.x - o, hi.y + rh, z); var rb = new Vector3(hi.x + o, hi.y + rh, z);
                QuadOut(nk, r0, r1, rb, ra, new Vector3(0, 1, -1), kr); QuadOut(nk, r3, r2, rb, ra, new Vector3(0, 1, 1), kr);
                TriOut(nk, r0, r3, ra, Vector3.left, kw); TriOut(nk, r1, r2, rb, Vector3.right, kw);
                QuadOut(nk, r0, r1, r2, r3, Vector3.down, kr, -1);
            }
            else
            {
                var r0 = new Vector3(lo.x - o, hi.y, lo.z - o); var r1 = new Vector3(lo.x - o, hi.y, hi.z + o); var r2 = new Vector3(hi.x + o, hi.y, hi.z + o); var r3 = new Vector3(hi.x + o, hi.y, lo.z - o);
                var ra = new Vector3(x, hi.y + rh, lo.z - o); var rb = new Vector3(x, hi.y + rh, hi.z + o);
                QuadOut(nk, r0, r1, rb, ra, new Vector3(-1, 1, 0), kr); QuadOut(nk, r3, r2, rb, ra, new Vector3(1, 1, 0), kr);
                TriOut(nk, r0, r3, ra, Vector3.back, kw); TriOut(nk, r1, r2, rb, Vector3.forward, kw);
                QuadOut(nk, r0, r1, r2, r3, Vector3.down, kr, -1);
            }
            // uks + 2 akent lõunaküljel (-z), igal korrusel aknad
            float fz = lo.z - .03f, by = top;
            QuadOut(nk, new Vector3(x - .55f, by, fz), new Vector3(x + .55f, by, fz), new Vector3(x + .55f, by + 2.1f, fz), new Vector3(x - .55f, by + 2.1f, fz), Vector3.back, KC.Uks, -1);
            for (int f = 0; f < floors; f++) for (int s = -1; s <= 1; s += 2)
                {
                    if (f == 0 && Mathf.Abs(s * w * .3f) < 1.2f) continue;
                    float ax = x + s * w * .3f, ay = by + f * 3f + 1.1f;
                    QuadOut(nk, new Vector3(ax - .45f, ay, fz), new Vector3(ax + .45f, ay, fz), new Vector3(ax + .45f, ay + 1f, fz), new Vector3(ax - .45f, ay + 1f, fz), Vector3.back, KC.Aken, -1);
                }
            fk.Box(lo, hi + new Vector3(0, rh * .6f, 0), kr, kw, false);
            block.Add(new Rect(lo.x - .4f, lo.z - .4f, w + .8f, d + .8f)); Houses++;
        }

        // ---------- puu: lähedal tüvi + võra, kaugel püramiid ----------
        void Tree(float x, float z, float s, KC leaf)
        {
            float y = H(x, z) - .2f; var nk = Near(x, z); var fk = Far(x, z); if (nk == null) return;
            if (PuudGlb) { PuuKirja(x, z, s, leaf); trunks.Add(new Vector3(x, .55f * s, z)); Trees++; return; } // LohePuud.cs: instantsitud puud
            nk.Cyl(new Vector3(x, y, z), .3f * s, 2.8f * s, 6, KC.Koor, KC.Koor);
            nk.Ball(new Vector3(x, y + 4.2f * s, z), new Vector3(2.2f, 2f, 2.2f) * s, 8, leaf);
            float r = 2f * s, top = y + 6.5f * s, bot = y + 1.6f * s; var c = new Vector3(x, top, z);
            var p0 = new Vector3(x - r, bot, z - r); var p1 = new Vector3(x + r, bot, z - r); var p2 = new Vector3(x + r, bot, z + r); var p3 = new Vector3(x - r, bot, z + r);
            TriOut(fk, p0, p1, c, Vector3.back, leaf); TriOut(fk, p1, p2, c, Vector3.right, leaf); TriOut(fk, p2, p3, c, Vector3.forward, leaf); TriOut(fk, p3, p0, c, Vector3.left, leaf);
            trunks.Add(new Vector3(x, .55f * s, z)); Trees++;
        }
        bool Free(float x, float z, float r)
        {
            if (RoadDist(x, z) < r + 3) return false; var q = new Vector2(x, z);
            foreach (var b in block) { var e = new Rect(b.x - r, b.y - r, b.width + 2 * r, b.height + 2 * r); if (e.Contains(q)) return false; }
            return true;
        }

        // Village() = Klotsu küla (O-265, LoheKyla.cs)

        /// O-266 maapinna tipuvärv: suured soojad/jahedad laigud (sujuv, mitte 2 m ruutudena) × varjutus majade, müüride ja tüvede ümber
        Color32 GroundShade(Vector3 p, Vector3 nrm)
        {
            float a = Mathf.PerlinNoise(p.x * .033f + 7.7f, p.z * .033f + 2.2f), b = Mathf.PerlinNoise(p.x * .12f + 1.3f, p.z * .12f + 8.8f);
            float t = Mathf.Clamp01(a * .8f + b * .32f - .08f);
            var c = Color.Lerp(new Color(.86f, .94f, .86f), new Color(1f, 1f, .84f), t);
            float ao = GroundAO(p.x, p.z); c.r *= ao; c.g *= ao; c.b *= ao; c.a = 1;
            if (p.y < -.5f) { float k = Mathf.Clamp01((-p.y - .5f) / 4.3f); c = Color.Lerp(c, new Color(.1f, .22f, .3f), k * .9f); c.a = 1; } // 26.11: merepõhi sügavamal tumedaks → madala vee serv ei paista ülalt trepilisena
            return c;
        }
        float GroundAO(float x, float z)
        {
            Buckets(); var q = new Vector2(x, z); float f = 1; int k = Bi(z) * BN + Bi(x);
            for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                {
                    int jj = Bi(z) + dj, ii = Bi(x) + di; if (jj < 0 || ii < 0 || jj >= BN || ii >= BN) continue; int kk = jj * BN + ii;
                    if (bb[kk] != null) foreach (var i in bb[kk])
                        {
                            var r = block[i]; float dx = Mathf.Max(0, Mathf.Max(r.xMin - x, x - r.xMax)), dz = Mathf.Max(0, Mathf.Max(r.yMin - z, z - r.yMax));
                            float d = Mathf.Sqrt(dx * dx + dz * dz); if (d < 1.8f) f = Mathf.Min(f, Mathf.Lerp(.72f, 1f, d / 1.8f));
                        }
                    if (tb[kk] != null) foreach (var i in tb[kk])
                        {
                            var t = trunks[i]; float d = (new Vector2(t.x, t.z) - q).magnitude - t.y; if (d < 2.6f) f = Mathf.Min(f, Mathf.Lerp(.7f, 1f, Mathf.Max(0, d) / 2.6f));
                        }
                }
            return f;
        }
        readonly List<Vector3> Veskid = new List<Vector3>();
        void VeskiTiivad(Transform root)
        {
            foreach (var hub in Veskid)
            {
                var kb = new KB { Solid = false };
                for (int b = 0; b < 4; b++) { var dv = Quaternion.Euler(0, 0, 45 + b * 90) * Vector3.up; var sd = Vector3.Cross(dv, Vector3.forward); var e = dv * 7.5f;
                    Beam(kb, Vector3.zero, e, .12f, KC.PuitTume); for (int k = 0; k < 2; k++) { float a0 = 1.6f + k * 2.9f, a1 = a0 + 2.6f; QuadOut(kb, dv * a0, dv * a1, dv * a1 + sd * 1.3f, dv * a0 + sd * 1.3f, Vector3.back, KC.Vaht, -1); QuadOut(kb, dv * a0 + sd * 1.3f, dv * a1 + sd * 1.3f, dv * a1, dv * a0, Vector3.forward, KC.Vaht, -1); } }
                kb.Ball(Vector3.zero, Vector3.one * .45f, 8, KC.PuitTume);
                var go = kb.Go("veskitiivad", root); go.transform.position = hub; go.AddComponent<Poorleja>().Kiirus = 22;
            }
        }
        /// muruga kaetud küngas, ees kivisein ja puuuks (keldriuks), latern
        void Kelder(float x, float z, float yaw)
        {
            if (!Free(x, z, 3.5f) || H(x, z) < 1.5f || Slope(x, z) > .5f) return; var nk = Near(x, z); var fk = Far(x, z); if (nk == null || fk == null) return;
            float y = H(x, z) - .2f; var m = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0), Vector3.one); nk.M = m; fk.M = m;
            nk.Ball(new Vector3(0, 0, .6f), new Vector3(2.6f, 1.7f, 2.4f), 10, KC.MuruTume); fk.Ball(new Vector3(0, 0, .6f), new Vector3(2.6f, 1.7f, 2.4f), 5, KC.MuruTume);
            nk.Box(new Vector3(-1.5f, -.3f, -1.75f), new Vector3(1.5f, 1.55f, -1.2f), KC.Kivisein, KC.Kivisein, false); nk.Box(new Vector3(-.55f, 0, -1.8f), new Vector3(.55f, 1.3f, -1.74f), KC.Uks, KC.Uks, false);
            nk.Box(new Vector3(-.7f, 1.3f, -1.82f), new Vector3(.7f, 1.45f, -1.7f), KC.PuitTume, KC.PuitTume, false); nk.Box(new Vector3(-.75f, -.3f, -2.6f), new Vector3(.75f, -.1f, -1.75f), KC.Aste, KC.Kivisein, false);
            nk.M = Matrix4x4.identity; fk.M = Matrix4x4.identity; block.Add(new Rect(x - 3, z - 3, 6, 6));
        }
        void Farms()
        {
            var c = RegPos[6];
            for (int i = 0; i < 5; i++) { float x = c.x - 20 + i * 11, z = c.y + (i % 2 == 0 ? 16 : -18); if (!Free(x, z, 5)) continue; if (KitOut != null && !Env.Hide("talukit")) { if (!Building(4, x, z, c, 5.6f, 5f, 900 + i * 13)) House(x, z, 9, 7, 1, 6 + i, 4 + i, true); } else House(x, z, 9, 7, 1, 6 + i, 4 + i, true); } /* 28.11 talumajad komplektist (olid kastid) */
            if (!Env.Hide("keldrid")) for (int i = 0; i < 4; i++) Kelder(c.x - 26 + i * 17, c.y - 4 + (i % 2) * 7, i * 90 + 15); // 28.11 keldrid (Ott: „keldritest kuni tehasteni“)
            for (int i = 0; i < 3; i++)
            {
                float x = c.x - 30 + i * 28, z = c.y + 38; if (!Free(x, z, 4)) continue; float y = H(x, z) - .3f; var nk = Near(x, z); var fk = Far(x, z);
                nk.Cyl(new Vector3(x, y, z), 2.4f, 10, 8, KC.Krohv6, KC.Katus4); fk.Box(new Vector3(x - 2, y, z - 2), new Vector3(x + 2, y + 10, z + 2), KC.Katus4, KC.Krohv6, false);
                if (!Env.Hide("veskitiivad")) { Taper(nk, new Vector3(x, y + 10, z), 2.6f, .2f, 3.4f, 12, KC.Katus0 + (i % 3), 0); nk.Box(new Vector3(x - .6f, y, z - 2.45f), new Vector3(x + .6f, y + 2.1f, z - 2.3f), KC.Uks, KC.Uks, false); nk.Box(new Vector3(x - .4f, y + 5.5f, z - 2.45f), new Vector3(x + .4f, y + 6.5f, z - 2.3f), KC.Aken, KC.Aken, false); Veskid.Add(new Vector3(x, y + 9, z - 2.6f)); block.Add(new Rect(x - 3, z - 3, 6, 6)); continue; } // 28.11 koonuskatus, uks, aken; tiivad pöörlevad (eraldi objekt)
                for (int b = 0; b < 4; b++) { var q = Quaternion.Euler(0, 0, 45 + b * 90); var dv = q * Vector3.up; var hub = new Vector3(x, y + 9, z - 2.6f); var e = dv * 7; var sd = Vector3.Cross(dv, Vector3.forward) * .7f; QuadOut(nk, hub - sd, hub + sd, hub + e + sd, hub + e - sd, Vector3.back, KC.Puit, -1); QuadOut(nk, hub - sd, hub + sd, hub + e + sd, hub + e - sd, Vector3.forward, KC.Puit, -1); }
                block.Add(new Rect(x - 3, z - 3, 6, 6));
            }
        }
        // Vanapuu() = Vanapuu + Peegeljärv (O-267, LoheVanapuu.cs)
        // Crystals() = Kristallimägi (O-267, LoheKristall.cs)
        void Geysers()
        {
            var c = RegPos[7];
            for (int i = 0; i < 6; i++)
            {
                float x = c.x + (U.Hash(i, 1, 51) - .5f) * 60, z = c.y + (U.Hash(i, 2, 51) - .5f) * 60; if (H(x, z) < 1 || !Free(x, z, 3)) continue;
                float y = H(x, z) - .2f; var nk = Near(x, z); var fk = Far(x, z);
                // 26.11 loomulikumaks: valge post → kivikünkake, kuum sinine lomp ja tõusev aurupilv (puhvid laienevad ja kalduvad tuulega)
                for (int r = 0; r < 7; r++) { float a = r * .9f + i; nk.Ball(new Vector3(x + Mathf.Cos(a) * 2f, y + .1f, z + Mathf.Sin(a) * 2f), new Vector3(.8f, .45f, .7f), 6, r % 2 == 0 ? KC.Kalju3 : KC.Kalju); }
                nk.Cyl(new Vector3(x, y, z), 1.7f, .32f, 12, KC.Kalju3, KC.LimusSin);
                float top = 7 + i * .8f; for (int q = 0; q < 9; q++) { float t = q / 8f; var pc = new Vector3(x + t * t * 2.6f + (q % 2 == 0 ? .3f : -.3f), y + 1.1f + t * top, z + t * .7f); float r0 = .8f + t * 2.1f; nk.Ball(pc, new Vector3(r0, r0 * .8f, r0), 7, KC.Pilv); if (q % 2 == 1) fk.Ball(pc, new Vector3(r0, r0 * .8f, r0), 4, KC.Pilv); }
                block.Add(new Rect(x - 2.5f, z - 2.5f, 5, 5));
            }
        }
        void Forest()
        {
            for (int gx = -50; gx < 50; gx++) for (int gz = -50; gz < 50; gz++)
                {
                    float x = gx * 6 + (U.Hash(gx, gz, 61) - .5f) * 7.5f, z = gz * 6 + (U.Hash(gx, gz, 62) - .5f) * 7.5f; float h = H(x, z); // O-268 korrapäratu, mitte ruudustik
                    if (h < 1.8f || h > 33) continue;
                    float clump = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, .62f, Mathf.PerlinNoise(x * .022f + 7f, z * .022f + 3f))); // O-268 mets salkudena
                    float dens = (.25f + 1.5f * clump) * (.16f) + .5f * G(x, z, 80, -160, 130) + .25f * G(x, z, 60, 0, 70) + .2f * G(x, z, 70, -175, -95) - .3f * G(x, z, 50, 0, -40) - .4f * G(x, z, 55, 0, -205) - .3f * G(x, z, 45, 195, 10) - .3f * G(x, z, 40, 130, -120);
                    if (U.Hash(gx, gz, 63) > dens) continue;
                    if (Slope(x, z) > .7f || !Free(x, z, 1.5f) || (new Vector2(x, z) - RegPos[2]).magnitude < 30 || (new Vector2(x, z) - RegPos[1]).magnitude < 50 || VNearPath(new Vector2(x, z), 6f) || (new Vector2(x, z) - new Vector2(-166, 132)).magnitude < 28 || (new Vector2(x, z) - RegPos[5]).magnitude < 55 || NearJaam(x, z, 13) || RiverDist(x, z) < 5 || (new Vector2(x, z) - LAKE).magnitude < 24) continue;
                    float s = .65f + U.Hash(gx, gz, 64) * .9f + clump * .25f; float pk = U.Hash(gx, gz, 65);
                    var leaf = G(x, z, 80, -160, 130) > .3f ? KC.LehtTume : (pk < .18f ? KC.LehtRoosa : KC.Leht);
                    Tree(x, z, s, leaf);
                }
        }
        // SkyIslands() = taevasaared (O-267, LoheTaevas.cs)
        void Lake(Transform root)
        {
            var mb = new MeshB(); float S = 22, L = LakeLevel + .7f;
            // 27.11: ruut paistis lennult nurgaga üle madalama kalda → ümar, iga suuna kaldajoonest 1,5 m edasi (kaldajoon tuleb maastiku lõikest)
            const int NS = 48; System.Func<float, float, Vector2> UVw = (x, z) => new Vector2((x - LAKE.x + S) / 12f, (z - LAKE.y + S) / 12f);
            var rim = new Vector3[NS]; for (int i = 0; i < NS; i++) { float a = i * Mathf.PI * 2 / NS; var dr = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); float r = 2; while (r < S * 1.4f && H(LAKE.x + dr.x * r, LAKE.y + dr.y * r) < L - .05f) r += .5f; r = Mathf.Min(r + 1.5f, S * 1.4f); rim[i] = new Vector3(LAKE.x + dr.x * r, 0, LAKE.y + dr.y * r); }
            int c0 = mb.P.Count; mb.P.Add(new Vector3(LAKE.x, 0, LAKE.y)); mb.N.Add(Vector3.up); mb.UV.Add(UVw(LAKE.x, LAKE.y));
            for (int i = 0; i < NS; i++) { mb.P.Add(rim[i]); mb.N.Add(Vector3.up); mb.UV.Add(UVw(rim[i].x, rim[i].z)); }
            for (int i = 0; i < NS; i++) { mb.T[0].Add(c0); mb.T[0].Add(c0 + 1 + (i + 1) % NS); mb.T[0].Add(c0 + 1 + i); }
            var vs = Env.Hide("uusvesi") ? null : Resources.Load<Shader>("K/Vesi"); Material jm; // 27.11 O-276: järv sama stiliseeritud veega kui meri
            if (vs != null && vs.isSupported) { jm = new Material(vs) { name = "jarv_stiliseeritud" }; jm.SetTexture("_DepthMap", SygavusKaart(512)); jm.SetVector("_MapRect", new Vector4(-HALF, -HALF, 2 * HALF, L)); jm.SetColor("_Deep", new Color(.08f, .45f, .62f)); jm.SetColor("_Far", new Color(.12f, .52f, .7f)); jm.SetFloat("_Lines", 0); /* järvel jooned nägid välja nagu kaardi kõrgusjooned */ var mt = KAtlas.Loe("meri"); if (mt != null) jm.SetTexture("_BaseMap", mt); }
            else jm = Vesi(new Color(.25f, .7f, .75f));
            var g = mb.Go("peegeljarv", root, jm); g.transform.position = new Vector3(0, L, 0);
            g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// 26.11 maalitud vesi (Otti Gemini): põhitekstuur vee materjalile, värv heledamaks, et pilt paistaks
        static Material Vesi(Color c) { var m = Mats.Water(c); var t = Env.Hide("geminitekstuur") ? null : KAtlas.Loe("vesi"); if (t != null) { m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", new Color(.95f, 1f, 1f, c.a)); } return m; }
        /// detailitase: tükk lähedal (≤ LOD_M) = täis, kuni CULL_M = lihtne, kaugemal peidus. ShowAll = kõik lihtsana (pilt ülalt).
        /// max = mitu vahetust korraga (lähimad enne); tagastab true, kui midagi jäi ootele (LoheLod kutsub siis järgmisel kaadril uuesti).
        public void UpdateLod(Vector3 cam) { UpdateLod(cam, 9999); }
        public bool Spread; public int LodMaxPerFrame, LastDone;
        readonly int[,] want = new int[NC, NC]; readonly float[,] dist = new float[NC, NC];
        public bool UpdateLod(Vector3 cam, int max)
        {
            int pend = 0;
            for (int i = 0; i < NC; i++) for (int j = 0; j < NC; j++)
                {
                    if (nearGo[i, j] == null) continue;
                    float x0 = -HALF + i * CH, z0 = -HALF + j * CH; float dx = Mathf.Max(0, Mathf.Max(x0 - cam.x, cam.x - (x0 + CH))), dz = Mathf.Max(0, Mathf.Max(z0 - cam.z, cam.z - (z0 + CH)));
                    float d = Mathf.Sqrt(dx * dx + dz * dz); dist[i, j] = d;
                    want[i, j] = ShowAll ? 1 : d <= LOD_M ? 2 : d <= CULL_M ? 1 : 0;
                    if (want[i, j] != state[i, j]) pend++;
                }
            int done = 0;
            while (pend > 0 && done < max)
            {
                int bi = -1, bj = -1; float bd = float.MaxValue;
                for (int i = 0; i < NC; i++) for (int j = 0; j < NC; j++) if (nearGo[i, j] != null && want[i, j] != state[i, j] && dist[i, j] < bd) { bd = dist[i, j]; bi = i; bj = j; }
                if (bi < 0) break;
                int s = want[bi, bj]; state[bi, bj] = s; LodSwitches++; nearGo[bi, bj].SetActive(s == 2); farGo[bi, bj].SetActive(s == 1); pend--; done++;
            }
            LastDone = done;
            return pend > 0;
        }
        public int NearCount { get { int n = 0; for (int i = 0; i < NC; i++) for (int j = 0; j < NC; j++) if (state[i, j] == 2 && nearGo[i, j] != null) n++; return n; } }
    }

    public class LoheLod : MonoBehaviour
    {
        public Lohesaar S; float t; bool pend;
        void Update()
        {
            t -= Time.unscaledDeltaTime; if ((t > 0 && !pend) || S == null) return; if (t <= 0) t = .2f;
            var c = CamRig.I != null && CamRig.I.Cam != null ? CamRig.I.Cam.transform.position : Vector3.zero; pend = S.UpdateLod(c, S.Spread ? 3 : 9999); S.LodMaxPerFrame = Mathf.Max(S.LodMaxPerFrame, S.LastDone);
        }
    }
}
