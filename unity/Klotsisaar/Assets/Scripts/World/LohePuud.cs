// Puud (26.11, Ott: „tee ilusamaks ja loomulikumaks“): enne olid kõik puud ühesugused pallid (tüvi + kera).
// Nüüd Kodu2 looduskomplekti puud (CommonTree_1/3, Pine_2) instantsituna, kolm detailitaset:
//   ≤ 22 m täis mudel, ≤ 70 m lod1 (800 kolmnurka), ≤ 300 m lihtne klotsipuu (≈ 60 kolmnurka).
// Liik koha järgi: roosad kirsipuud (LehtRoosa), Kosemetsas tumedad kuused (LehtTume), mujal kaks lehtpuud vaheldumisi.
// Tüved jäävad Walk() jaoks (trunks). -kpeida lohepuud = vana (pallipuud tükivõrgus).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public partial class Lohesaar
    {
        static int puudS; static bool PuudGlb { get { if (puudS == 0) puudS = Env.Hide("lohepuud") ? 2 : 1; return puudS == 1; } }
        public struct Puu { public Vector3 p; public float s, yaw, d; public int kind; } // d > 0: oma nähtavuskaugus (külaplatsi lillekastid)
        public readonly List<Puu> Puud = new List<Puu>();
        void PuuKirja(float x, float z, float s, KC leaf)
        {
            int kind = leaf == KC.LehtRoosa ? 2 : leaf == KC.LehtTume ? 3 : (U.Hash(Mathf.RoundToInt(x * 3), Mathf.RoundToInt(z * 3), 77) < .5f ? 0 : 1);
            Puud.Add(new Puu { p = new Vector3(x, H(x, z) - .15f, z), s = s, yaw = U.Hash(Mathf.RoundToInt(x * 7), Mathf.RoundToInt(z * 7), 78) * 360, kind = kind });
        }
        public readonly List<KeyValuePair<string, Matrix4x4>> Kit = new List<KeyValuePair<string, Matrix4x4>>();
        void PuudInit(Transform root) { if (PuudGlb && Puud.Count > 0) root.gameObject.AddComponent<LohePuud>().Init(this); }
        /// taimed muruplatsidele (26.11: „tühjad muruplatsid“): lillepuhmad, kõrge rohi, sõnajalad metsa all, põõsad, seened – lähedal (≤ 34 m), varjuta
        public readonly List<Puu> Taimed = new List<Puu>();
        void Taimestik()
        {
            if (!PuudGlb || Env.Hide("lohetaimed")) return;
            for (int gx = -100; gx < 100; gx++) for (int gz = -100; gz < 100; gz++)
                {
                    float x = gx * 3 + (U.Hash(gx, gz, 81) - .5f) * 2.8f, z = gz * 3 + (U.Hash(gx, gz, 82) - .5f) * 2.8f; float m = Mathf.PerlinNoise(x * .035f + 3.3f, z * .035f + 9.1f);
                    float rdK = RoadDist(x, z); bool tee = rdK > 2.4f && rdK < 4.2f; if (U.Hash(gx, gz, 83) > (tee ? .3f : .08f + .3f * m * m)) continue; /* 27.11 tihedam, teeääred lilledega */ float h = H(x, z); if (h < 1.4f || h > 30 || Slope(x, z) > .6f) continue;
                    if (!Free(x, z, .4f) || VNearPath(new Vector2(x, z), 1.8f) || RiverDist(x, z) < 5.5f || (new Vector2(x, z) - LAKE).magnitude < 24 || G(x, z, 48, 0, -205) > .35f || G(x, z, 70, 158, 150) > .3f) continue;
                    bool forest = NearTrunkAny(x, z, 7f); float r = U.Hash(gx, gz, 84); int kind;
                    if (forest) kind = r < .5f ? 2 : r < .75f ? 7 : 5; else if (tee) kind = r < .3f ? 0 : r < .55f ? 4 : r < .7f ? 3 : r < .85f ? 6 : 8; else if (rdK < 6.5f) kind = r < .4f ? 0 : r < .6f ? 4 : r < .8f ? 3 : 6; else kind = r < .25f ? 0 : r < .35f ? 4 : r < .7f ? 1 : r < .88f ? 5 : 3;
                    Taimed.Add(new Puu { p = new Vector3(x, h - .05f, z), s = .8f + U.Hash(gx, gz, 85) * .5f, yaw = U.Hash(gx, gz, 86) * 360, kind = kind });
                }
            Debug.Log("[K] taimi " + Taimed.Count);
        }
        bool NearTrunkAny(float x, float z, float r) { foreach (var t in Puud) { float dx = t.p.x - x, dz = t.p.z - z; if (dx * dx + dz * dz < r * r) return true; } return false; }
    }

    public class LohePuud : MonoBehaviour
    {
        static readonly string[] GLB = { "CommonTree_1", "CommonTree_1", "CommonTree_2", "Pine_2" }; /* 27.11: lopsakam (CommonTree_3 lod1 nägi välja nagu seen) */ // 0 ja 1 sama (robot 26.11: 165 kutset → vähem liike)
        static readonly KC[] LEAF = { KC.Leht, KC.Leht, KC.LehtRoosa, KC.LehtTume };
        static readonly string[] TAIM = { "Flower_3_Group", "Grass_Common_Tall", "Fern_1", "Bush_Common_Flowers", "Flower_4_Group", "Grass_Wispy_Tall", "Clover_1", "Plant_1", "Pebble_Round_2" }; /* 27.11 O-276: kihiline taimestik (Ott: „lisa objekte“) */ const float D_TAIM = 18; // küla: 358k kolmnurka (robot 26.11) → lähemale
        List<Part>[] taim; readonly Dictionary<string, List<Part>> kit = new Dictionary<string, List<Part>>(); const float D_KIT = 30, D_LAT = 22, D_MAJA = 90, D_DET = 26, D_KATUS = 90; /* 29.11 Ott: „katus väiksem kui maja“ – 38–90 m paistis kitsas proksi viil päris seintel */ /* 27.11: seinad ~100 kolmnurka → kaugele (kauged majad olid kastid), katused rasked → 45 m, edasi proksi viil */ // DET: aknad, luugid, nurgad, uks ainult lähedal
        const float D_FULL = 11, D_LOD1 = 34, D_LOW = 800; /* 27.11: lähedal täismudel */ // täismudel (CommonTree_3) oli lähedal piitsjas, lod1 ümar → ainult lod1 (ei hüppa kuju) // kaugel ka ülevaates (robot 26.11: ülalt polnud metsa)
        class Part { public Mesh mesh; public int sub; public RenderParams rp; public Matrix4x4 local; public readonly List<Matrix4x4> vis = new List<Matrix4x4>(), sw = new List<Matrix4x4>(); }
        /// 28.11 O-276 tuul ilma oma shaderita: iga kaader nihutatakse eksemplari tippu (lõige y järgi, alus paigal), faas asukohast
        static List<Matrix4x4> Kooguta(Part p, float amp, float sag)
        {
            if (amp <= 0) return p.vis; float t = Time.time * sag; p.sw.Clear();
            for (int i = 0; i < p.vis.Count; i++)
            {
                var w = p.vis[i]; float ph = w.m03 * .37f + w.m23 * .23f, g = .7f + .3f * Mathf.Sin(Time.time * .45f + w.m03 * .05f + w.m23 * .04f);
                float kx = (Mathf.Sin(t + ph) * .7f + Mathf.Sin(t * 2.3f + ph * 1.7f) * .3f) * amp * g, kz = Mathf.Cos(t * .8f + ph) * .35f * amp * g;
                var sh = Matrix4x4.identity; sh.m01 = kx; sh.m21 = kz; sh.m03 = -kx * w.m13; sh.m23 = -kz * w.m13; p.sw.Add(sh * w);
            }
            return p.sw;
        }
        static readonly bool tuulOn = !Env.Hide("tuul");
        class Kind { public List<Part>[] lod = new List<Part>[4]; public float hgt = 6.5f; }
        Lohesaar S; Kind[] kinds; Vector3 lastCam = new Vector3(1e9f, 0, 0), lastFwd; float lastT, cfx, cfz, cLim = -2; /* 27.11 kiirus: vaatesuuna kontroll (selja taha ei joonista) */ Transform tpl;
        public int Drawn0, Drawn1, Drawn2; float dbgT; int liitKutsed;
        /// 28.11 (Ott: „tee“ – liida maja tükid): komplekti eksemplarid liidetakse 64 m tüki, grupi ja materjali kaupa (joonistuskäsud ~3× vähem)
        class Liit { public Mesh mesh; public RenderParams[] rp; public Bounds b; public float r, dmax; }
        List<Liit> liidud; bool[] liidetud;
        static int Grupp(string k)
        {
            if (k.EndsWith("#lehed") || k.StartsWith("TwistedTree") || k.StartsWith("CommonTree") || k.StartsWith("rock_")) return -1;
            if (k.StartsWith("Roof_RoundTiles") || k.StartsWith("Roof_Tower") || k.StartsWith("Roof_Dormer")) return -1; // rasked katused jäävad eraldi (kauguse järgi 38 m)
            if (k.StartsWith("Wall_") || k.StartsWith("Corner_") || k.StartsWith("Roof_") || k.StartsWith("Overhang_") || k.StartsWith("Stairs_") || k.StartsWith("Balcony") || k.StartsWith("Prop_Chimney")) return 0;
            return 2;
        }
        void Liida()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); liidud = new List<Liit>(); liidetud = new bool[S.Kit.Count]; float[] DM = { 85, 50, 34 }; float[] CK = { 128, 64, 48 };
            var grupid = new Dictionary<long, Dictionary<Material, List<CombineInstance>>>();
            for (int i = 0; i < S.Kit.Count; i++)
            {
                var kv = S.Kit[i]; int g = Grupp(kv.Key); if (g < 0) continue; List<Part> ps; if (!kit.TryGetValue(kv.Key, out ps) || ps.Count == 0) continue;
                int cx = Mathf.FloorToInt((kv.Value.m03 + 512) / CK[g]), cz = Mathf.FloorToInt((kv.Value.m23 + 512) / CK[g]); long key = ((long)cx * 1000 + cz) * 4 + g;
                Dictionary<Material, List<CombineInstance>> dm; if (!grupid.TryGetValue(key, out dm)) { dm = new Dictionary<Material, List<CombineInstance>>(); grupid[key] = dm; }
                foreach (var p in ps) { var mat = p.rp.material; List<CombineInstance> l; if (!dm.TryGetValue(mat, out l)) { l = new List<CombineInstance>(); dm[mat] = l; } l.Add(new CombineInstance { mesh = p.mesh, subMeshIndex = p.sub, transform = kv.Value * p.local }); }
                liidetud[i] = true;
            }
            int nTri = 0;
            foreach (var kv in grupid)
            {
                var subs = new List<CombineInstance>(); var rps = new List<RenderParams>();
                foreach (var mk in kv.Value) { var tmp = new Mesh { indexFormat = IndexFormat.UInt32 }; tmp.CombineMeshes(mk.Value.ToArray(), true, true); subs.Add(new CombineInstance { mesh = tmp, transform = Matrix4x4.identity }); rps.Add(new RenderParams(mk.Key) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }); }
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "liit_" + kv.Key }; mesh.CombineMeshes(subs.ToArray(), false, false); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
                foreach (var c in subs) Destroy(c.mesh); nTri += 0;
                int g = (int)(kv.Key % 4); var b = mesh.bounds; liidud.Add(new Liit { mesh = mesh, rp = rps.ToArray(), b = b, r = new Vector2(b.extents.x, b.extents.z).magnitude, dmax = DM[g] });
            }
            Debug.Log("[K] liidetud " + liidud.Count + " võrku, " + System.Linq.Enumerable.Count(liidetud, x => x) + " eksemplari, " + sw.ElapsedMilliseconds + " ms");
        }

        public void Init(Lohesaar s)
        {
            S = s; tpl = new GameObject("puu_mallid").transform; tpl.SetParent(transform, false); tpl.gameObject.SetActive(false);
            kinds = new Kind[GLB.Length];
            for (int k = 0; k < GLB.Length; k++)
            {
                if (k == 1 && GLB[1] == GLB[0]) { kinds[1] = kinds[0]; continue; } // sama mudel → samad kutsed
                var kd = new Kind(); kinds[k] = kd; float h0;
                kd.lod[0] = Load(GLB[k], k == 2, out h0); float h1; kd.lod[1] = Load(GLB[k] + "_lod1", k == 2, out h1); kd.lod[2] = Low(k, false); kd.lod[3] = Low(k, true);
                if (h0 > .5f) kd.hgt = h0; if (kd.lod[1].Count == 0) kd.lod[1] = kd.lod[0];
            }
            taim = new List<Part>[TAIM.Length]; for (int k = 0; k < TAIM.Length; k++) { int same = System.Array.IndexOf(TAIM, TAIM[k]); if (same < k) { taim[k] = new List<Part>(); continue; } float hh; taim[k] = Load(TAIM[k], false, out hh); foreach (var p in taim[k]) { var rp = p.rp; rp.shadowCastingMode = ShadowCastingMode.Off; p.rp = rp; } }
            foreach (var mi in new[] { "MI_Plaster", "MI_RoundTiles", "MI_WoodTrim", "MI_WoodTrim_Wear", "MI_RockTrim", "MI_Brick", "MI_UnevenBrick", "MI_MetalOrnaments", "MI_WindowGlass", "MI_Vine" }) { float hh0; if (Resources.Load<TextAsset>("Lohe/kit/_mat_" + mi) != null) Load("_mat_" + mi, false, out hh0); } // 28.11: komplekti materjalid (tekstuurid) ühe korra; osad on ilma piltideta
            foreach (var kv in S.Kit) if (!kit.ContainsKey(kv.Key)) { float hh; var ps = Load(kv.Key, false, out hh); bool sh = kv.Key.StartsWith("TwistedTree") || kv.Key.StartsWith("CommonTree"); /* 27.11 kiirus: komplekti varjud maha */ foreach (var p in ps) { var rp = p.rp; rp.shadowCastingMode = sh ? ShadowCastingMode.On : ShadowCastingMode.Off; p.rp = rp; } kit[kv.Key] = ps; } // seinad ja katused heidavad varju // eellaadimine (muidu nõks linna sisenedes)
            if (Env.On("liida")) Liida(); // 28.11: liitmine andis käsud 244 → 144, aga kolmnurgad 350k → 650k → vaikimisi väljas
            Debug.Log("[K] puud: " + S.Puud.Count + " (GLB " + string.Join(",", GLB) + ")");
        }
        static readonly Dictionary<string, Material> jagatud = new Dictionary<string, Material>(); public static Material AkenMat; // 29.11 öösel helendavad aknad
        static readonly Dictionary<Material, Material> tuulM = new Dictionary<Material, Material>(); static Shader lehSh; static bool lehOtsitud;
        /// 27.11 O-276: lehed ja taimed tuules (Klotsi/Lehestik); puul ainult lehestik, taimel kõik osad
        static Material Tuul(Material m, string name)
        {
            if (m == null || !Env.On("tuul")) return m; /* 27.11: lehed Lehestik-shaderiga nähtamatud (lilleõied nähtavad), põhjus selgitamata → vaikimisi väljas */ bool taim = name.StartsWith("Flower") || name.StartsWith("Grass") || name.StartsWith("Fern") || name.StartsWith("Bush") || name.StartsWith("Plant") || name.StartsWith("Clover");
            bool puu = Env.On("puutuul") && (name.StartsWith("CommonTree") || name.StartsWith("Pine") || name.StartsWith("TwistedTree")) && m.name.Contains("Leaves"); if (!taim && !puu) return m; // puulehed Lehestik-shaderiga kadusid (27.11, põhjus selgitamata) → praegu ainult taimed
            if (!lehOtsitud) { lehOtsitud = true; lehSh = Resources.Load<Shader>("K/Lehestik"); if (lehSh != null && !lehSh.isSupported) lehSh = null; } if (lehSh == null) return m;
            Material r; if (tuulM.TryGetValue(m, out r)) return r;
            r = new Material(lehSh) { name = m.name + " tuul", enableInstancing = true }; if (m.HasProperty("_BaseMap")) { r.SetTexture("_BaseMap", m.GetTexture("_BaseMap")); r.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap")); r.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap")); } if (m.HasProperty("_BaseColor")) r.SetColor("_BaseColor", m.GetColor("_BaseColor"));
            bool clipOn = m.IsKeywordEnabled("_ALPHATEST_ON") || m.renderQueue >= 2450 || (m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > .5f); r.SetFloat("_Cutoff", clipOn && m.HasProperty("_Cutoff") && !Env.Hide("tuulclip") ? m.GetFloat("_Cutoff") : -1f); if (Env.Hide("tuulpaigal")) r.SetVector("_Wind", Vector4.zero); // läbipaistmatu leht: ära lõika (tekstuuri alfa võib olla 0)
            Debug.Log("[K] tuul " + name + " " + m.name + " lõige=" + clipOn + " q=" + m.renderQueue + " tex=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name + " " + ((Texture2D)m.GetTexture("_BaseMap")).format : "null") + " col=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-") + " st=" + (m.HasProperty("_BaseMap") ? m.GetTextureScale("_BaseMap") + "/" + m.GetTextureOffset("_BaseMap") : "-") + " sh=" + m.shader.name + " cull=" + (m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString() : "-"));
            if (!Env.Hide("tuulpaigal")) r.SetVector("_Wind", taim ? new Vector4(.09f, .7f, 1.9f, 0) : new Vector4(.22f, 7f, 1.3f, 0)); tuulM[m] = r; return r;
        }
        static readonly Dictionary<Material, Material> pinkM = new Dictionary<Material, Material>();
        /// 28.11 (Ott: „kuidas majad ilusamaks“): majade seina- ja katusetoonid – tekstuur heleduse järgi uude tooni (korrutamine ei teeks oranžist sinist)
        public static readonly Color[] SEIN = { Color.white, new Color(1f, .97f, .9f), new Color(1f, .8f, .76f), new Color(.78f, .88f, 1f), new Color(1f, .93f, .62f), new Color(.8f, 1f, .84f), new Color(1f, .86f, .66f), new Color(.9f, .84f, 1f) };
        public static readonly Color[] KATUS = { Color.white, new Color(.36f, .55f, .85f), new Color(.45f, .62f, .38f), new Color(.85f, .42f, .3f), new Color(.58f, .42f, .78f) };
        static readonly Dictionary<string, Material> toonM = new Dictionary<string, Material>();
        static Material Toon(Material m, Color c, string tag)
        {
            string key = m.name.Split(' ')[0] + tag; Material r; if (toonM.TryGetValue(key, out r)) return r;
            r = new Material(m) { name = key }; var src = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") as Texture2D : null;
            if (src != null && src.isReadable)
            {
                var px = src.GetPixels32(); bool sein = tag.StartsWith("#s");
                for (int i = 0; i < px.Length; i++) { var q = px[i]; float l = (q.r * .3f + q.g * .59f + q.b * .11f) / 255f; Color o = q; Color n = sein ? Color.Lerp(o, new Color(l * c.r * 1.3f, l * c.g * 1.3f, l * c.b * 1.3f), .8f) : new Color(l * c.r * 1.9f, l * c.g * 1.9f, l * c.b * 1.9f); px[i] = new Color32((byte)Mathf.Clamp(n.r * 255, 0, 255), (byte)Mathf.Clamp(n.g * 255, 0, 255), (byte)Mathf.Clamp(n.b * 255, 0, 255), q.a); }
                var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, true) { name = key, wrapMode = src.wrapMode, filterMode = FilterMode.Bilinear, anisoLevel = 2 }; t.SetPixels32(px); t.Apply(true, true); r.SetTexture("_BaseMap", t);
            }
            else if (m.HasProperty("_BaseColor")) r.SetColor("_BaseColor", c);
            toonM[key] = r; return r;
        }
        List<Part> Load(string name, bool pink, out float hgt)
        {
            var ps = new List<Part>(); hgt = 0; bool lehed = name.EndsWith("#lehed"); if (lehed) name = name.Substring(0, name.Length - 6); int sv = 0, rv = 0; { int h = name.IndexOf("#s"); if (h > 0) { sv = name[h + 2] - '0'; name = name.Substring(0, h); } h = name.IndexOf("#r"); if (h > 0) { rv = name[h + 2] - '0'; name = name.Substring(0, h); } } /* 28.11 majade toonid */ /* 27.11 Vanapuu võra: ainult lehestik */ var ta = Resources.Load<TextAsset>("Lohe/kit/" + name); if (ta == null) ta = Resources.Load<TextAsset>("Kodu2/glb/" + name); if (ta == null) { Debug.LogWarning("[K] puu puudub: " + name); return ps; } // Lohe/kit = Quaternius Medieval Village MegaKit (CC0) tekstuuridega
            var g = new Glb(ta.bytes) { IgnoreVertexColor = true }; var go = g.Spawn(tpl, name, 0, null, null, false, true); var b = new Bounds(); bool first = true;
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; var mtx = go.transform.worldToLocalMatrix * mr.transform.localToWorldMatrix;
                var wb = GeometryUtility.CalculateBounds(new[] { mf.sharedMesh.bounds.min, mf.sharedMesh.bounds.max }, mtx); if (first) { b = wb; first = false; } else b.Encapsulate(wb);
                for (int si = 0; si < mf.sharedMesh.subMeshCount; si++)
                {
                    var mat = mr.sharedMaterials[si]; if (lehed && !mat.name.Contains("Leaves")) continue; bool toonita = (sv > 0 && mat.name.StartsWith("MI_Plaster")) || (rv > 0 && mat.name.StartsWith("MI_RoundTiles")); if (pink && mat.name.Contains("Leaves")) mat = Pink(mat); mat = Tuul(mat, name);
                    if (mat.name.StartsWith("MI_")) { string mk = mat.name.Split(' ')[0]; Material sm; if (jagatud.TryGetValue(mk, out sm)) { if (sm != mat) { var tx = mat.mainTexture; if (tx != null && tx != sm.mainTexture && !tx.name.StartsWith("Unity")) Destroy(tx); var bx = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null; if (bx != null && sm.HasProperty("_BumpMap") && bx != sm.GetTexture("_BumpMap") && !bx.name.StartsWith("Unity") && bx != Texture2D.normalTexture) Destroy(bx); mat = sm; } } else { jagatud[mk] = mat; if (mk == "MI_WindowGlass") AkenMat = mat; } } // komplekti materjal üks kord (tekstuurimälu)
                    if (toonita) mat = Toon(mat, mat.name.StartsWith("MI_Plaster") ? SEIN[sv] : KATUS[rv], mat.name.StartsWith("MI_Plaster") ? "#s" + sv : "#r" + rv);
                    mat.enableInstancing = true;
                    ps.Add(new Part { mesh = mf.sharedMesh, sub = si, local = mtx, rp = new RenderParams(mat) { receiveShadows = true, shadowCastingMode = ShadowCastingMode.On } });
                }
            }
            hgt = first ? 0 : b.max.y; return ps;
        }
        /// kirsiõis: helepunane-roosa (Lohesaare roosad puud, Gemini)
        static Material Pink(Material src)
        {
            Material m; if (pinkM.TryGetValue(src, out m)) return m; m = new Material(src) { name = src.name + "_roosa" }; pinkM[src] = m;
            var t = src.GetTexture("_BaseMap") as Texture2D; Color[] sp = null; if (t != null) try { sp = t.GetPixels(); } catch { sp = null; }
            if (sp == null) { m.SetColor("_BaseColor", new Color(1f, .7f, .85f)); return m; }
            var px = new Color[sp.Length];
            for (int i = 0; i < sp.Length; i++) { var c = sp[i]; float l = Mathf.Clamp01((c.r * .3f + c.g * .59f + c.b * .11f) * 2.1f); px[i] = new Color(Mathf.Lerp(.72f, .98f, l), Mathf.Lerp(.33f, .62f, l), Mathf.Lerp(.5f, .78f, l), c.a); /* küllastum (lähedal oli kahvatu) */ }
            var tx = new Texture2D(t.width, t.height, TextureFormat.RGBA32, true) { wrapMode = t.wrapMode, filterMode = t.filterMode }; tx.SetPixels(px); tx.Apply(true, true); m.SetTexture("_BaseMap", tx); return m;
        }
        /// lihtne klotsipuu kaugele (sama kõrgus 1 ühikus: tüvi + 2 kera / kuusk = 3 koonust)
        List<Part> Low(int k, bool lihtne)
        {
            var kb = new KB { Solid = false }; var leaf = LEAF[k]; // kaugel ühtlane (maalitud Leht andis pallil triibud)
            if (k == 3) { kb.Cyl(Vector3.zero, .05f, .25f, 5, KC.Koor, KC.Koor); for (int i = 0; i < 3; i++) Cone(kb, new Vector3(0, .2f + i * .22f, 0), .3f - i * .08f, .36f, leaf); }
            else if (lihtne) { kb.Cyl(Vector3.zero, .05f, .45f, 4, KC.Koor, KC.Koor); kb.Ball(new Vector3(0, .66f, 0), new Vector3(.36f, .3f, .36f), 5, k == 2 ? leaf : KC.LehtTume); }
            else { kb.Cyl(Vector3.zero, .05f, .45f, 5, KC.Koor, KC.Koor); var lc = k == 2 ? leaf : KC.LehtTume; /* 27.11: Poosas oli oliivikollane, kõrvuti rohelise lähimudeliga vale */ kb.Ball(new Vector3(0, .62f, 0), new Vector3(.33f, .27f, .33f), 8, lc); kb.Ball(new Vector3(.15f, .74f, .07f), new Vector3(.22f, .2f, .22f), 7, lc); kb.Ball(new Vector3(-.13f, .76f, -.09f), new Vector3(.21f, .19f, .21f), 7, lc); /* 28.11: ümaramad (5–6 tahku oli kandiline) */ } // 27.11: kolmest kerast kobar, roheline (üks 5-tahuline kera oli kandiline ja kollakaspruun)
            var go = kb.Go("puu_kauge_" + k, tpl); var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>(); var mat = mr.sharedMaterial; mat.enableInstancing = true;
            return new List<Part> { new Part { mesh = mf.sharedMesh, sub = 0, local = Matrix4x4.identity, rp = new RenderParams(mat) { receiveShadows = true, shadowCastingMode = ShadowCastingMode.On } } };
        }
        static void Cone(KB k, Vector3 c, float r, float h, KC col)
        {
            const int n = 6; var top = c + Vector3.up * h;
            for (int i = 0; i < n; i++) { float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n; var p0 = c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r; var p1 = c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r; k.Tri(p1, p0, top, col); k.Tri(p0, p1, c, col); }
        }

        public static bool Varske; // 27.11: uus komplektimaja (Beriti kodu) kohe nähtavaks
        bool Nahtav(float dx, float dz, float d2) { if (cLim < -1 || d2 < 225) return true; return dx * cfx + dz * cfz > cLim * Mathf.Sqrt(d2) - 9f; } // 15 m ümber alati, muidu vaatekoonus +28° varu, 9 m objekti raadius

        void Update()
        {
            var cc = CamRig.I != null ? CamRig.I.Cam : null; var cam = cc != null ? cc.transform.position : Vector3.zero; var fwd = cc != null ? cc.transform.forward : Vector3.forward;
            if (Varske || (cam - lastCam).sqrMagnitude > 4 || Time.time - lastT > .5f || Vector3.Dot(fwd, lastFwd) < .985f)
            {
                Varske = false; lastCam = cam; lastFwd = fwd; lastT = Time.time; Drawn0 = Drawn1 = Drawn2 = 0; float fl = Mathf.Sqrt(fwd.x * fwd.x + fwd.z * fwd.z); if (cc == null || fl < .35f) cLim = -2; else { cfx = fwd.x / fl; cfz = fwd.z / fl; float half = Camera.VerticalToHorizontalFieldOfView(cc.fieldOfView, cc.aspect) * .5f + 28f; cLim = half >= 89f ? 0 : Mathf.Cos(half * Mathf.Deg2Rad); }
                foreach (var kd in kinds) for (int lv = 0; lv < 4; lv++) foreach (var p in kd.lod[lv]) p.vis.Clear();
                float dLow = cam.y > 45 ? D_LOW : 300; // 27.11: kõndides kaugemad kui 300 m udus peidus (lennul ja ülevaates kõik)
                foreach (var t in S.Puud)
                {
                    float dx = t.p.x - cam.x, dz = t.p.z - cam.z, d2 = dx * dx + dz * dz; if (d2 > dLow * dLow || !Nahtav(dx, dz, d2)) continue;
                    var kd = kinds[t.kind]; int lv = d2 < D_FULL * D_FULL ? 0 : d2 < D_LOD1 * D_LOD1 ? 1 : 2;
                    if (lv == 2 && d2 > 150 * 150) lv = 3; /* 27.11: üle 150 m üks kera (kobar 3× kolmnurki) */ float sc = lv >= 2 ? 7.2f * t.s : 7.2f * t.s / kd.hgt; // võra laiem (Gemini: lopsakad puud, mitte piitsad)
                    var m = Matrix4x4.TRS(t.p, Quaternion.Euler(0, t.yaw, 0), new Vector3(sc * 1.25f, sc, sc * 1.25f)); foreach (var p in kd.lod[lv]) p.vis.Add(m * p.local);
                    if (lv == 0) Drawn0++; else if (lv == 1) Drawn1++; else Drawn2++;
                }
                foreach (var l in taim) foreach (var p in l) p.vis.Clear();
                foreach (var l in kit.Values) foreach (var p in l) p.vis.Clear();
                for (int kix = 0; kix < S.Kit.Count; kix++)
                {
                    if (liidetud != null && kix < liidetud.Length && liidetud[kix]) continue; var kv = S.Kit[kix];
                    var m = kv.Value; float dx = m.m03 - cam.x, dz = m.m23 - cam.z, dm = kv.Key.EndsWith("#lehed") ? 200 : kv.Key.StartsWith("TwistedTree") || kv.Key.StartsWith("CommonTree") ? 140 : kv.Key.StartsWith("rock_") ? 35 : char.IsLower(kv.Key[0]) || kv.Key.StartsWith("Barrel_") || kv.Key.StartsWith("FarmCrate") ? 20 : kv.Key == "Lantern_Wall" ? D_LAT : kv.Key.StartsWith("Wall_") || kv.Key.StartsWith("Corner_") ? D_MAJA : kv.Key.StartsWith("Roof_") ? D_KATUS : kv.Key.StartsWith("Corner_") || kv.Key.StartsWith("Door_") || kv.Key.StartsWith("Window_") || kv.Key.StartsWith("Balcony") ? D_DET : D_KIT; float d2k = dx * dx + dz * dz; if (d2k > dm * dm || !Nahtav(dx, dz, d2k)) continue;
                    List<Part> ps; if (!kit.TryGetValue(kv.Key, out ps)) { float hh; ps = Load(kv.Key, false, out hh); foreach (var p in ps) { var rp = p.rp; rp.shadowCastingMode = ShadowCastingMode.Off; p.rp = rp; } kit[kv.Key] = ps; }
                    foreach (var p in ps) p.vis.Add(m * p.local);
                }
                foreach (var t in S.Taimed)
                {
                    float dx = t.p.x - cam.x, dz = t.p.z - cam.z, dm = t.d > 0 ? t.d : D_TAIM; if (dx * dx + dz * dz > dm * dm) continue;
                    var m = Matrix4x4.TRS(t.p, Quaternion.Euler(0, t.yaw, 0), Vector3.one * t.s); foreach (var p in taim[t.kind]) p.vis.Add(m * p.local);
                }
            }
            if (liidud != null && liidud.Count > 0 && cc != null)
            {   // 28.11 liidetud komplekt: üks võrk tüki ja grupi kohta, materjal = alamvõrk
                var pl = GeometryUtility.CalculateFrustumPlanes(cc); int nl = 0;
                foreach (var L in liidud) { float d = Vector2.Distance(new Vector2(cam.x, cam.z), new Vector2(L.b.center.x, L.b.center.z)) - L.r; if (d > L.dmax || !GeometryUtility.TestPlanesAABB(pl, L.b)) continue; for (int i = 0; i < L.rp.Length; i++) Graphics.RenderMesh(L.rp[i], L.mesh, i, Matrix4x4.identity); nl += L.rp.Length; }
                liitKutsed = nl;
            }
            if (Time.time > dbgT) { dbgT = Time.time + 5; int ct = 0, ck = 0, cp = 0; foreach (var l in taim) foreach (var p in l) if (p.vis.Count > 0) ct++; foreach (var l in kit.Values) foreach (var p in l) if (p.vis.Count > 0) ck++; foreach (var kd in kinds) for (int lv = 0; lv < 4; lv++) foreach (var p in kd.lod[lv]) if (p.vis.Count > 0) cp++; Debug.Log("[K] kutsed taim " + ct + " komplekt " + ck + " liidetud " + liitKutsed + " puud " + cp); }
            foreach (var l in taim) foreach (var p in l) if (p.vis.Count > 0) Graphics.RenderMeshInstanced(p.rp, p.mesh, p.sub, Kooguta(p, tuulOn ? .07f : 0, 1.9f));
            foreach (var l in kit.Values) foreach (var p in l) if (p.vis.Count > 0) Graphics.RenderMeshInstanced(p.rp, p.mesh, p.sub, p.vis);
            for (int ki = 0; ki < kinds.Length; ki++) { var kd = kinds[ki]; if (ki == 1 && kd == kinds[0]) continue; for (int lv = 0; lv < 4; lv++) { if (lv == 1 && kd.lod[1] == kd.lod[0]) continue; foreach (var p in kd.lod[lv]) if (p.vis.Count > 0) Graphics.RenderMeshInstanced(p.rp, p.mesh, p.sub, lv < 2 ? Kooguta(p, tuulOn ? .022f : 0, 1.2f) : p.vis); } }
        }
    }
}
