// Kodusaar 2 (O-227, taevasaar O-205): disainilõime valmis saar Unitys. Paigutus tuleb pakist, ilu (muru, lilled, vesi, udu, pilved, valgus) teeb Unity.
// Pakk: projektifailid klotsisaar/saar_unity/kodu2/ → Resources/Kodu2/ (tools/unity/kodu2_pakk.sh)
//   info.json   {laius, korgus_max, res, nurk:[X0,Y0,Z0], meretase}
//   korgus.bytes  r16 LE res×res, rida 0 = Z min, veerg 0 = X min, kõrgus = nurk.y + v/65535·korgus_max, 0 = saarest väljas
//   alad.bytes   PNG R liiv, G rohi, B kalju, A mets; alad2.bytes PNG R tee, G vesi (pildi ülemine rida = Unity Z max)
//   valgus.bytes (valikuline) PNG hall, sama raam nagu alad: Blenderis küpsetatud maapinna päike+varjud+AO, 128 = 1× (heledam/tumedam), soovitus 2048²
//   maastik.bytes, ehitis.bytes  GLB Unity ruumis (Glb.cs x peegel); ehitis saab füüsikakeha (sillad, trepid, seinad)
//   glb/<tyyp>.bytes + objektid.json  korduvad asjad (puud, lilled, laternad…) → instantsitud joonistus lahtrite kaupa
//   andmed.json  ankrud, rajad, järved, jõed, udu_suits (kose pritsmed, udu)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public partial class Kodu2 : MonoBehaviour
    {
        const string RES = "Kodu2/";
        public Maastik M; public Vector3 Spawn; public float SpawnYaw = 180; public bool Ok;
        public static float LoadSeconds;
        ushort[] raw; int N; float L; Vector3 nurk;
        Texture2D alad, alad2, valgus; Vector3 turgP; // valgus = Blenderis küpsetatud maapinna valgus+AO (valikuline)
        Material water, foam, foamTall, glass, glass46; Material waterOld; bool waterV2; readonly List<Vector3> wTris = new List<Vector3>(); readonly HashSet<Mesh> wDone = new HashSet<Mesh>(); byte[] wMask; const int WS = 512; // ilu 31: kaldavärviga vesi

        public static Kodu2 Build(Transform parent)
        {
            var go = new GameObject("Kodu2"); go.transform.SetParent(parent, false);
            Physics.queriesHitBackfaces = Env.On("tagakuljed"); // ilu 56f: proov – allakiir tabab ka tagurpidi pealseid (T33 kaljuruumide kivi: „serv (maa 58)“)
            var k = go.AddComponent<Kodu2>(); k.Make(); return k;
        }

        static int loadErr;
        // ---------- ilu 25: kalju lähedalt – detailnormaal (kivi kühmud ja praod) URP Lit detailikihina; ainult KÕRGE/KESK ----------
        static Texture2D rockN, rockD; readonly HashSet<Material> rockDone = new HashSet<Material>();
        void RockDetail(Material m, float tile)
        {
            if (m == null || Env.Hide("kaljulahi") || (Look.I != null && Look.I.Quality < 1) || !rockDone.Add(m)) return;
            if (rockN == null) RockMaps();
            m.SetTexture("_DetailAlbedoMap", rockD); m.SetTexture("_DetailNormalMap", rockN); m.SetTextureScale("_DetailAlbedoMap", new Vector2(tile, tile));
            m.SetFloat("_DetailAlbedoMapScale", .6f); m.SetFloat("_DetailNormalMapScale", .9f);
            m.EnableKeyword("_DETAIL_MULX2"); m.EnableKeyword("_NORMALMAP"); // sama variant kui maapinnal (mall Ground) → ehituses olemas
        }
        static void RockMaps()
        {   // korduv kõrgus: 4 oktaavi müra + praod → normaal (Sobel), albeedo ~0,5 ± varjud (mulx2)
            const int W = 256; var hgt = new float[W * W];
            for (int y = 0; y < W; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, v = y / (float)W, h = 0, a = .5f;
                    for (int o = 0, f = 4; o < 4; o++, f *= 2, a *= .5f) h += TNoise(u * f, v * f, f, f, 300 + o) * a;
                    float cr = Mathf.Abs(TNoise(u * 6, v * 6, 6, 6, 333) - .5f); h -= Mathf.Clamp01(.06f - cr) * 4; // praod
                    hgt[y * W + x] = h;
                }
            var pn = new Color32[W * W]; var pd = new Color32[W * W];
            for (int y = 0; y < W; y++)
                for (int x = 0; x < W; x++)
                {
                    float H(int i, int j) => hgt[((j + W) % W) * W + ((i + W) % W)];
                    float dx = (H(x + 1, y) - H(x - 1, y)) * 6f, dy = (H(x, y + 1) - H(x, y - 1)) * 6f; var n = new Vector3(-dx, -dy, 1).normalized;
                    pn[y * W + x] = new Color32((byte)(n.x * 127.5f + 127.5f), (byte)(n.y * 127.5f + 127.5f), (byte)(n.z * 127.5f + 127.5f), 255);
                    byte g = (byte)Mathf.Clamp(128 + (H(x, y) - .45f) * 90, 70, 190); pd[y * W + x] = new Color32(g, g, g, 255);
                }
            rockN = new Texture2D(W, W, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "kalju_detailnormaal" };
            rockN.SetPixels32(pn); rockN.Apply(true, true);
            rockD = new Texture2D(W, W, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "kalju_detail" };
            rockD.SetPixels32(pd); rockD.Apply(true, true);
        }
        static void CountErr(string msg, string st, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) loadErr++; }
        void Make()
        {
            float t0 = Time.realtimeSinceStartup; loadErr = 0; ltOn = !Env.Hide("lossitorn"); lteeOn = ltOn && !Env.Hide("lossitee"); ltsOn = ltOn && !Env.Hide("tornisein"); Application.logMessageReceived += CountErr; // ilu 25: laadimise vead loendisse
            M = LoadHeight(); if (M == null) { Debug.LogError("[K] Kodu2 pakk puudub (Resources/Kodu2)"); return; }
            if (!Env.Hide("labikaik")) MaaRada(); // ilu 58 (O-254 + lahendaja lõiked)
            alad = Png(RES + "alad"); alad2 = Png(RES + "alad2"); valgus = Png(RES + "valgus");
            var at = Resources.Load<TextAsset>(RES + "andmed"); object andmed = andm = at != null ? Json.Parse(at.text) : null;
            turgP = Anchor(andmed, "ANKUR_turg", new Vector3(-10, 20.5f, 100));
            water = Mats.Water(Env.Hide("vesimadal") ? new Color(.2f, .6f, .74f, .86f) : new Color(.26f, .6f, .72f, .84f)); // ilu 29: sinisem türkiis, keskel ~15 % tumedam (kaldal heledaks madalikuriba) // ilu 28: pehme hele türkiis (Gemini) // ilu 9: pehmem türkiis-sinine (enne neoontsüaan .16,.74,.78)
            var swW = System.Diagnostics.Stopwatch.StartNew();
            if (!Env.Hide("veelahedal")) { var w2 = Mats.Water2(); if (w2 != null) { waterOld = water; water = w2; waterV2 = true; water.SetTextureScale("_DetailAlbedoMap", new Vector2(L / 7.5f, L / 7.5f)); } else Debug.Log("[K] Water2 mall puudub – vana vesi"); } // ilu 32: lained 7,5 m (enne 3,5 m)
            Debug.Log("[K] aeg: vee materjal " + swW.ElapsedMilliseconds + " ms");
            foam = Env.Hide("vaht") ? Mats.Water(new Color(1, 1, 1, 0)) : Mats.ParticleAlpha(new Color(1, 1, 1, 1));
            if (!Env.Hide("vaht")) { foam.SetTexture("_BaseMap", FallTex(.6f, .9f, .87f)); foam.renderQueue = 3005; } // ilu 15: triibud pool nõrgemad (enne .35–.95, .74)
            foamTall = Env.Hide("vaht") ? foam : Mats.ParticleAlpha(Color.white);
            if (!Env.Hide("vaht")) { foamTall.SetTexture("_BaseMap", FallTex(.8f, 1f, .9f, true)); foamTall.renderQueue = 3005; } // kosed: triibuline poolläbipaistev juga (Gemini), alfa tipu värvist
            float t1 = Time.realtimeSinceStartup;
            Big("maastik", false);
            float t2 = Time.realtimeSinceStartup;
            Big("ehitis", true); var swE = System.Diagnostics.Stopwatch.StartNew(); var tE = new System.Text.StringBuilder("[K] aeg: ehitise järeltöö"); System.Action<string> lap = nm => { tE.Append(" | ").Append(nm).Append(' ').Append(swE.ElapsedMilliseconds); swE.Reset(); swE.Start(); };
            // ilu 57zw: ribakate vaikimisi VÄLJAS (robot 57zv: ei aidanud, laadimine 9,3 → 12,3 s); -kluba ribakate = proov. ilu 57zw2: kommentaar eraldi real (57zw rea keskel kommentaar lülitas välja KaljuLai … KoskRenn)
            StripMesh(); LinnaAhel(); lap("ahel"); Rambid(); LossiTorn(); LossiAknad(); lap("rambid"); if (!Env.Hide("labikaik")) LabiVooder(); lap("vooder"); Physics.SyncTransforms(); bkC = BkLoad(); bkRec.Clear(); if (!Env.Hide("kaljuloige")) { KaljuLoigeSein(); Physics.SyncTransforms(); } if (!Env.Hide("labikaik")) { KaljuKaik(); Physics.SyncTransforms(); } bool mall = Mall; if (mall) { TrepiMall(); Physics.SyncTransforms(); lap("trepimall"); } if (Env.On("ribakate") && !mall) TrepiRibad(); if (!Env.Hide("kaljulai") && !mall) KaljuLai(); if (!Env.Hide("kasipuud") && !mall) Kasipuud(); lap("ääris"); if (Env.On("trepiaed") && !mall) TrepiAed(); Physics.SyncTransforms(); if (!Env.Hide("trepiotsad") && !mall) TrepiOtsad(); Physics.SyncTransforms(); if (!Env.Hide("trepilahendaja") && !mall) { TlLoad(); Physics.SyncTransforms(); } if (!Env.Hide("vaateplatsid") && !mall) VaatePlatsid(); lap("otsad"); if (Capture.Robot() || Env.On("laius")) TrepiLaius(); lap("laius"); KoskRenn(); lap("renn");
            Debug.Log(tE.Append(" ms (lõige ").Append(lkMs).Append(" ms, rinnatis ").Append(rnMs).Append(" ms)").ToString());
            if (waterV2) ShoreTex();
            float t3 = Time.realtimeSinceStartup;
            Objects();
            float t4 = Time.realtimeSinceStartup;
            Fx(andmed);
            MistPockets();
            if (Mall) MallKoskUdu();
            // algus: turu kõrval, nägu linnamäe poole (põhi = −Z)
            var turg = Anchor(andmed, "ANKUR_turg", new Vector3(-10, 20.5f, 100));
            Spawn = new Vector3(turg.x + 3, turg.y + 1.5f, turg.z - 4); Spawn.y = Ground(Spawn); SpawnYaw = 180;
            for (int ri = 1; ri <= 24 && !Walk(Spawn); ri++)
            {   // alguskoht leti/posti sees (uus pakk) → otsi lähim vaba koht
                for (int k = 0; k < 16; k++)
                {
                    float an = k * Mathf.PI / 8; var c = new Vector3(turg.x + 3 + Mathf.Cos(an) * ri * .5f, turg.y + 1.5f, turg.z - 4 + Mathf.Sin(an) * ri * .5f); c.y = Ground(c);
                    if (Walk(c)) { Spawn = c; break; }
                }
            }
            M.Pts["spawn"] = Spawn; M.Pts["turg"] = turg; M.Pts["loss"] = Anchor(andmed, "ANKUR_null", new Vector3(0, 99, 0));
            Resources.UnloadUnusedAssets(); // vanad (enne heledamaks tegemist) tekstuurid mälust
            Ok = true; LoadSeconds = Time.realtimeSinceStartup - t0;
            Application.logMessageReceived -= CountErr; if (loadErr > 0) Debug.LogWarning("[K] VIGU LAADIMISEL: " + loadErr); else Debug.Log("[K] laadimine vigadeta");
            Debug.Log(string.Format("[K] kodu2 valmis {0:0.0} s (kõrgus {1:0.0}, maastik {2:0.0}, ehitis {3:0.0}, objektid {4:0.0})", LoadSeconds, t1 - t0, t2 - t1, t3 - t2, t4 - t3));
        }

        // ---------- kõrguskaart ----------
        Maastik LoadHeight()
        {
            var it = Resources.Load<TextAsset>(RES + "info"); var hb = Resources.Load<TextAsset>(RES + "korgus");
            if (it == null || hb == null) return null;
            var j = Json.Parse(it.text); packToned = Json.I(j, "toonitud", 0) == 1;
            N = Json.I(j, "res", 1025); L = Json.F(j, "laius", 529); float kmax = Json.F(j, "korgus_max", 156);
            var nu = Json.Fa(j, "nurk"); nurk = nu != null ? new Vector3(nu[0], nu[1], nu[2]) : new Vector3(-L / 2, 0, -L / 2);
            var b = hb.bytes; raw = new ushort[N * N]; System.Buffer.BlockCopy(b, 0, raw, 0, N * N * 2);
            var m = new Maastik { R = N, Size = L, MaxH = kmax, Origin = nurk, SeaY = Json.F(j, "meretase", -45) };
            m.Hm = new float[N * N]; for (int i = 0; i < m.Hm.Length; i++) m.Hm[i] = raw[i] / 65535f * kmax;
            Resources.UnloadAsset(hb);
            return m;
        }
        /// ilu 58 (O-254): labikaik.json "m": 6 kirjed (T38 rada) – kõrguskaart raja koridoris (|s| ≤ hw + 0,25) põranda kõrgusele (ainult alla)
        void MaaRada()
        {
            var ta = Resources.Load<TextAsset>(RES + "labikaik"); if (ta == null) return; var KK = Json.L(Json.Parse(ta.text), "kaik"); if (KK == null) return; int n = 0;
            foreach (var o in KK)
            {
                if (Json.I(o, "m") != 6) continue; var lp = Json.S(o, "lipp"); if (!string.IsNullOrEmpty(lp) && Env.Hide(lp)) continue; var f = Json.L(o, "p"); if (f == null || f.Count < 2) continue; float hw = Json.F(o, "hw", LK_HW) + .25f;
                var w = new Vector3[f.Count]; for (int j = 0; j < f.Count; j++) { var l = f[j] as List<object>; w[j] = new Vector3((float)(double)l[0], (float)(double)l[1], (float)(double)l[2]); }
                n += MaaRadaSeg(w, hw, null);
            }
            if (!Env.Hide("trepilahendaja") && Env.Hide("tlelav") && !Mall) foreach (var f in TlRead()) if (f.lo) n += MaaRadaSeg(new[] { f.a, f.b }, f.hw + .3f, null);
            if (Mall) n += MallMaa();
            Debug.Log("[K] maarada (O-254): kõrguskaart alla " + n + " punktis");
        }
        int MaaRadaSeg(Vector3[] w, float hw, List<KeyValuePair<int, float>> undo)
        {
            int n = 0; float cell = M.Cell;
            {
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var a = w[i]; var b = w[i + 1]; float x0 = Mathf.Min(a.x, b.x) - hw - 1, x1 = Mathf.Max(a.x, b.x) + hw + 1, z0 = Mathf.Min(a.z, b.z) - hw - 1, z1 = Mathf.Max(a.z, b.z) + hw + 1;
                    var ab = new Vector2(b.x - a.x, b.z - a.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                    for (int iz = Mathf.FloorToInt((z0 - M.Origin.z) / cell); iz <= Mathf.CeilToInt((z1 - M.Origin.z) / cell); iz++)
                        for (int ix = Mathf.FloorToInt((x0 - M.Origin.x) / cell); ix <= Mathf.CeilToInt((x1 - M.Origin.x) / cell); ix++)
                        {
                            if (ix < 0 || iz < 0 || ix >= M.R || iz >= M.R) continue; var ap = new Vector2(M.Origin.x + ix * cell - a.x, M.Origin.z + iz * cell - a.z); float t = Vector2.Dot(ap, ab) / l2;
                            if (t < 0 || t > 1 || (ap - ab * t).magnitude > hw) continue; float y = Mathf.Lerp(a.y, b.y, t) - M.Origin.y; int k = iz * M.R + ix; if (M.Hm[k] > y) { if (undo != null) undo.Add(new KeyValuePair<int, float>(k, M.Hm[k])); M.Hm[k] = y; n++; }
                        }
                }
            }
            return n;
        }
        /// kas punkt (või mõni punkt m meetri raadiuses) on saare kohal – pilved ei tohi saare külje ette jääda
        public bool Under(float x, float z, float m)
        {
            if (raw == null) return false;
            for (int k = 0; k < 9; k++)
            {
                float a = k * Mathf.PI / 4, d = k == 8 ? 0 : m;
                if (!Hole(new Vector3(x + Mathf.Cos(a) * d, 0, z + Mathf.Sin(a) * d))) return true;
            }
            return false;
        }
        bool Hole(Vector3 p)
        {
            int x = Mathf.RoundToInt((p.x - nurk.x) / L * (N - 1)), z = Mathf.RoundToInt((p.z - nurk.z) / L * (N - 1));
            if (x < 0 || z < 0 || x >= N || z >= N) return true;
            return raw[z * N + x] == 0;
        }
        static Texture2D Png(string res)
        {
            var t = Resources.Load<TextAsset>(res); if (t == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false); bool ok = tex.LoadImage(t.bytes); Resources.UnloadAsset(t); return ok ? tex : null;
        }
        /// alade kaart: pildi ülemine rida = Unity Z MAX (Blender −Y) → Unity v = z (kontrollitud 19.11: munakivi/oja võrgud ühtivad 0,80 vs 0,46; enne peegeldatud – alguskoht „vees“, puud teedel)
        Color Area(Texture2D t, float wx, float wz)
        {
            if (t == null) return Color.clear;
            return t.GetPixelBilinear((wx - nurk.x) / L, (wz - nurk.z) / L);
        }
        static Vector3 Anchor(object a, string k, Vector3 def)
        {
            var f = Json.Fa(Json.O(a, "ankrud"), k); return f != null && f.Length >= 3 ? new Vector3(f[0], f[1], f[2]) : def;
        }

        // ---------- kõndimine: kõrguskaart + ehitis (sillad, trepid, müürid) ----------
        /// maastiku võrkudel on põrkekeha kihil 8 ainult kaamera jaoks (kaljud, mida kõrguskaart ei tea); kõndimine ja paigutus seda ei näe
        public const int TerrainLayer = 8, FenceLayer = 9, NoFence = ~(1 << FenceLayer), NoTerrain = ~((1 << TerrainLayer) | (1 << FenceLayer)); // ilu 57t: kiht 9 = trepiäärise nähtamatu hüppetõke (ainult õhus Klotsule)
        public float Ground(Vector3 p)
        {
            float ry; if (RampY(p, out ry)) return ry; // ilu 39: trepil nähtamatu kaldtee (astmete servad ei takista)
            float h = M.GroundY(p), top = p.y + 1.15f; RaycastHit hit;
            if (top > h && Physics.Raycast(new Vector3(p.x, top, p.z), Vector3.down, out hit, top - h + .7f, NoTerrain, QueryTriggerInteraction.Ignore))
            {
                float e = hit.point.y;
                if (e < h && h - e <= .6f && !Env.Hide("trepinolv") && M.Slope(p) > 35) { float se; return Seam(p, top, e, out se) ? se : e; }
                if (e >= h - .3f && e < h) { float se; if (Seam(p, top, h, out se)) return se; } // ilu 57h: allakiir tabas silla all midagi (h − 0,3…h) → enne tagastati h kohe, õmbluse kontroll jäi vahele // ilu 38: järsul kaljul torkab kõrguskaart trepiastmest läbi (kuni 0,24 m) – jalg astmel, mitte kõrguskaardil
                if (e >= h - .3f) return Mathf.Max(h, e);
            }
            float sy; if (Seam(p, top, h, out sy)) return sy;
            return h;
        }
        /// ilu 57g: sillal/kivipinnal kitsas õmblus (≤ 0,3 m) – allakiir läks läbi kõrguskaardile (lääs „→ loss“ @ −20,15 118,02 −38,15: h 117,61 → „nõlv 75“, Klotsu seisis 6 s).
        /// Mõlemal pool 0,15 m kaugusel sama kõrge pind (±0,15) = õmblus, mitte serv (serval on üks pool madalam) → see pind. Lipp pragu2.
        bool Seam(Vector3 p, float top, float lo, out float y)
        {
            y = lo; if (!Pragu2 || !(p.y > lo + .25f && p.y < lo + 1.5f && top > lo)) return false;
            for (int a8 = 0; a8 < 4; a8++)
            {
                float an = a8 * Mathf.PI / 4, ox = Mathf.Cos(an) * .15f, oz = Mathf.Sin(an) * .15f; RaycastHit h1, h2;
                if (!Physics.Raycast(new Vector3(p.x + ox, top, p.z + oz), Vector3.down, out h1, top - lo + .7f, NoTerrain, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(new Vector3(p.x - ox, top, p.z - oz), Vector3.down, out h2, top - lo + .7f, NoTerrain, QueryTriggerInteraction.Ignore)) continue;
                float y1 = h1.point.y, y2 = h2.point.y; if (Mathf.Abs(y1 - y2) < .15f && Mathf.Min(y1, y2) > lo + .25f && Mathf.Max(y1, y2) <= top) { y = Mathf.Max(y1, y2); return true; }
            }
            return false;
        }
        /// ilu 57h: robot – Ground() sisend ja kiirte tulemused (miks õmblus ei aidanud)
        public string GroundDbg(Vector3 p)
        {
            float ry; bool rp = RampY(p, out ry); float h = M.GroundY(p), top = p.y + 1.15f; RaycastHit hit; var sb = new System.Text.StringBuilder();
            sb.Append("ramp ").Append(rp ? ry.ToString("F2") : "-").Append(", h ").Append(h.ToString("F2")).Append(", slope ").Append(M.Slope(p).ToString("F0")).Append(", kiir ");
            if (Physics.Raycast(new Vector3(p.x, top, p.z), Vector3.down, out hit, top - h + .7f, NoTerrain, QueryTriggerInteraction.Ignore)) sb.Append(hit.collider.name).Append(' ').Append(hit.point.y.ToString("F2")); else sb.Append("mööda");
            for (int a8 = 0; a8 < 8; a8++) { float an = a8 * Mathf.PI / 4; var q = new Vector3(p.x + Mathf.Cos(an) * .15f, top, p.z + Mathf.Sin(an) * .15f); sb.Append(a8 == 0 ? " | ±0,15: " : " "); if (Physics.Raycast(q, Vector3.down, out hit, top - h + .7f, NoTerrain, QueryTriggerInteraction.Ignore)) sb.Append(hit.point.y.ToString("F2")); else sb.Append('-'); }
            sb.Append(" | Ground ").Append(Ground(p).ToString("F2")); return sb.ToString();
        }
        static int prg2 = -1; static bool Pragu2 { get { if (prg2 < 0) prg2 = Env.Hide("pragu2") ? 0 : 1; return prg2 == 1; } }
        public bool Walk(Vector3 p) { return WalkR(p, false) == null; }
        /// ilu 42d: sama kui Walk, aga tagastab põhjuse (null = käidav); names = kapsli takistuste nimed (ainult roboti logi jaoks)
        public string WalkR(Vector3 p, bool names)
        {
            float rw; int rs; if (RampY(p, out rw, out rs) && rw - p.y < .75f && p.y - rw < (Env.On("rampalla") ? 1.3f : .75f)) return !RampBlocked(new Vector3(p.x, rw, p.z), rs) ? null : "kaldtee kapsel (rw " + rw.ToString("F2") + ")" + (names ? CapNames(new Vector3(p.x, rw, p.z)) : ""); // ilu 39: kaldteel ainult kapsel (trepp, müür, luuderohi ei loe)
            if (Hole(p)) return "auk";
            float h = M.GroundY(p), g = Ground(p); RaycastHit eh; float top = p.y + 1.15f;
            bool onE = top > h && Physics.Raycast(new Vector3(p.x, top, p.z), Vector3.down, out eh, top - h + .7f, NoTerrain, QueryTriggerInteraction.Ignore) && eh.point.y >= h - (Env.Hide("trepinolv") ? .2f : .6f); // ilu 37b: seisab ehitisel (trepp, sillutis) – ka siis, kui kõrguskaart on astmest kuni 0,2 m kõrgemal (kalju kõrguskaart „läbistab“ trepi)
            // sein: kapsel astme pinnast (mitte praegusest kõrgusest) – enne keelas järgmise trepiastme serv juba esimese astme (Klotsu seisis trepi all)
            if (g > p.y + .7f) return "sein (aste " + g.ToString("F2") + ")";
            float b0 = Mathf.Max(p.y, g);
            if (Physics.CheckCapsule(new Vector3(p.x, b0 + .82f, p.z), new Vector3(p.x, b0 + 1.4f, p.z), .25f, NoTerrain, QueryTriggerInteraction.Ignore)) return "kapsel (b0 " + b0.ToString("F2") + ")" + (names ? CapNames(new Vector3(p.x, b0, p.z)) : "");
            if (g < p.y - .7f && !Env.Hide("pragu"))
            {   // ilu 56k: kitsas pragu kahe kivi vahel (T33: Klotsu 60,84 ja kivi pealis 61,16 vahel 0,07 m, allakiir läks praost läbi → „serv (maa 58)“) – 0,15 m ümber leidub pind ±0,7 → see
                for (int a8 = 0; a8 < 4; a8++) { float an = a8 * Mathf.PI / 4, ox = Mathf.Cos(an) * .15f, oz = Mathf.Sin(an) * .15f; float g1 = Ground(new Vector3(p.x + ox, p.y, p.z + oz)), g2 = Ground(new Vector3(p.x - ox, p.y, p.z - oz)); if (Mathf.Abs(g1 - p.y) < .7f && Mathf.Abs(g2 - p.y) < .7f) { g = Mathf.Max(g1, g2); break; } } // mõlemal pool pind = pragu (serval ainult ühel pool → serv jääb)
            }
            if (g < p.y - 2.2f) return "serv (maa " + g.ToString("F2") + ")";
            if (!Env.Hide("harjaei") && !noRidge)
            {   // ilu 56q: käsipuu / müüri hari ei ole kõnnitee (T27 ülaotsas seisis Klotsu kivirinnatise peal – trepiastmelt on ääris ≤ 0,7 m kõrgem)
                RaycastHit kh; if (Physics.Raycast(new Vector3(p.x, p.y + 1.15f, p.z), Vector3.down, out kh, 1.85f, NoTerrain, QueryTriggerInteraction.Ignore) && kh.point.y > p.y - .7f)
                {
                    var cn = kh.collider.name; if (cn == "kasipuud") return "käsipuu peal";
                    if ((cn == "trepiotsad" || cn.StartsWith("muur")) && Ridge(kh.point)) return "müüri harjal (" + cn + ")";
                }
            }
            if (g <= h + .15f)
            {   // maapind (mitte sild): järsk nõlv ja vesi ei sobi
                if (!onE && M.Slope(p) > 42 && !Env.Hide("trepinolv") && !Lip(p)) return "nõlv " + M.Slope(p).ToString("F0") + " (h " + h.ToString("F2") + ", ring " + lipMn.ToString("F2") + "…" + lipMx.ToString("F2") + ")"; // ilu 37b: trepiaste maapinna lähedal – järsk on kalju kõrguskaart, mitte aste (Klotsu jäi kaljutrepil 19,0 m astmele kinni)
                if (Env.Hide("trepinolv") && M.Slope(p) > 42 && !Lip(p)) return "nõlv " + M.Slope(p).ToString("F0");
                if (Area(alad2, p.x, p.z).g > .5f) return "vesi";
            }
            int cx = Mathf.FloorToInt(p.x / BC), cz = Mathf.FloorToInt(p.z / BC); List<Vector3> bl;
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                    if (block.TryGetValue(Key(cx + dx, cz + dz), out bl))
                        foreach (var b in bl) { float ex = p.x - b.x, ez = p.z - b.z; float br = b.y + (Env.Hide("tyvikeha") ? 0 : .22f); if (ex * ex + ez * ez < br * br) return "tüvi/kivi r " + b.y.ToString("F2") + (names ? " @ (" + b.x.ToString("F2") + ", " + b.z.ToString("F2") + ")" : ""); } // ilu 56p: raadius + Klotsu keha 0,22 m (T1 aias lõikus tüvi Klotsust läbi), lipp tyvikeha
            return null;
        }
        /// ilu 56q: kitsas hari (≤ 0,6 m): 0,3 m mõlemal pool (x või z teljel) maa ≥ 0,35 m madalamal
        bool Ridge(Vector3 q)
        {
            for (int a = 0; a < 2; a++)
            {
                var d = a == 0 ? new Vector3(.3f, 0, 0) : new Vector3(0, 0, .3f);
                if (Ground(q + d) < q.y - .35f && Ground(q - d) < q.y - .35f) return true;
            }
            return false;
        }
        /// ilu 42f: järsk, aga madal serv (kõrguskaart 0,4 m ringis kõigub ≤ 0,45 m) = aste, mitte kalju; ilu 43: ka platoo serv (punkt ise ringi kõrgeim) – nt sillaotsa ja terrassi vahel 0,4 m kaldriba 48–59° (T0 sild → T16, Klotsu jäi paigale)
        bool Lip(Vector3 p)
        {
            if (Env.Hide("nolvaserv")) return false;
            float h0 = M.GroundY(p), mn = h0, mx = h0;
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; float y = M.GroundY(new Vector3(p.x + Mathf.Cos(a) * .4f, p.y, p.z + Mathf.Sin(a) * .4f)); mn = Mathf.Min(mn, y); mx = Mathf.Max(mx, y); }
            lipMn = mn; lipMx = mx;
            return mx - mn <= .45f || h0 >= mx - (Env.Hide("servaots") ? .05f : lipTol); // ilu 43: või punkt on platoo serval (ise kõrgeim) – nõlv on kõrval allapoole, mitte ees üles (T0 silla ots: h 58,00, ring 56,6…58,0); ilu 56l: ≤ 0,25 m alla kõrgeima (T21 silla ots → T1: h 98,89, ring 97,56…99,00 – ülesmäge ≤ 32°, lohk on kõrval). Lipp servaots
        }
        float lipMn, lipMx, lipTol = .25f;
        string CapNames(Vector3 p)
        {
            int n = Physics.OverlapCapsuleNonAlloc(new Vector3(p.x, p.y + .82f, p.z), new Vector3(p.x, p.y + 1.4f, p.z), .25f, capBuf, NoTerrain, QueryTriggerInteraction.Ignore);
            var sb = new System.Text.StringBuilder(" [");
            for (int i = 0; i < n; i++) sb.Append(i > 0 ? ", " : "").Append(capBuf[i].name).Append(rampIgn.Contains(capBuf[i]) ? " (ign)" : "");
            return sb.Append(']').ToString();
        }
        const float BC = 4; readonly Dictionary<long, List<Vector3>> block = new Dictionary<long, List<Vector3>>(); // puutüved, kivid: x, raadius, z
        /// ilu 37: kaljutrepi (turg → lõunaküla) ülemine plats (pind 20,59, põhi 19,23) oli 2,1 m sügav ja kattis augu: esimese astme (20,21) järel puudusid 3 astet (19,91/19,61/19,31),
        /// järgmine aste oli 19,01 → platsi serv 1,9 m kõrge, alla ega üles ei saanud (robot „ei pääse edasi“ 4×). Puuduvad astmed = esimese astme koopia (UV, normaalid, materjal samad),
        /// iga aste 0,30 m alla ja 0,36 m edasi; platsi esikülg lükatakse tagasi esimese astme algusesse → katkematu trepp 0,30–0,38 m astmetega
        /// ilu 57zp (robot 57zo plangulatt: T3/T8/T12/T16 „plangud“ = astmeplokkide 6–10 m kõrged püstküljed (y 70,4 → 80), tekstuur venitatud piki kõrgust → triibud):
        /// püstkolmnurgad (|n.y| < 0,3, kõrgus > 0,7 m) saavad maailma tasandi UV sama tihedusega kui astme pealispind → kiviplokkide muster, mitte laudis. Lipp -kpeida astmeuv.
        int AstmeUV(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return 0;
            var m = mf.sharedMesh; var tf = mr.transform; int nv = m.vertexCount;
            var P = m.vertices; var N = m.normals; var Tg = m.tangents; var U0 = m.uv; var U1 = m.uv2; var C = m.colors;
            if (U0.Length != nv) return 0; bool hN = N.Length == nv, hT = Tg.Length == nv, h1 = U1.Length == nv, hC = C.Length == nv;
            var W = new Vector3[nv]; for (int i = 0; i < nv; i++) W[i] = tf.TransformPoint(P[i]);
            double sUv = 0, sP = 0; int sc = m.subMeshCount; var tris = new int[sc][];
            for (int sm = 0; sm < sc; sm++)
            {
                var tri = tris[sm] = m.GetTriangles(sm);
                for (int i = 0; i + 2 < tri.Length && sP < 4000; i += 3)
                {   // tihedus astme pealispinnalt (UV ühikut meetri kohta)
                    var n = Vector3.Cross(W[tri[i + 1]] - W[tri[i]], W[tri[i + 2]] - W[tri[i]]); if (n.sqrMagnitude < 1e-8f || n.normalized.y < .9f) continue;
                    for (int k = 0; k < 3; k++) { int a = tri[i + k], b = tri[i + (k + 1) % 3]; float dp = (W[b] - W[a]).magnitude; if (dp < .05f) continue; sP += dp; sUv += (U0[b] - U0[a]).magnitude; }
                }
            }
            float D = sP > 1 ? (float)(sUv / sP) : 1f; if (D < .05f || D > 20f) D = 1f;
            var oP = new List<Vector3>(P); var oN = new List<Vector3>(hN ? N : new Vector3[0]); var oT = new List<Vector4>(hT ? Tg : new Vector4[0]); var o0 = new List<Vector2>(U0); var o1 = new List<Vector2>(h1 ? U1 : new Vector2[0]); var oC = new List<Color>(hC ? C : new Color[0]);
            int nt = 0; bool toRock = !Env.Hide("astmekalju") && RockMat() != null; var rockT = new List<int>(); // ilu 57zq (robot 57zp: UV ei mõjunud – astmeploki materjal ei kasuta UV0): kõrged küljed eraldi alamvõrku kaljumaterjaliga
            for (int sm = 0; sm < sc; sm++)
            {
                var tri = tris[sm]; var keep = toRock ? new List<int>(tri.Length) : null;
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    int i0 = tri[i], i1 = tri[i + 1], i2 = tri[i + 2]; var n = Vector3.Cross(W[i1] - W[i0], W[i2] - W[i0]); if (n.sqrMagnitude < 1e-8f) continue; n.Normalize();
                    float y0 = Mathf.Min(W[i0].y, Mathf.Min(W[i1].y, W[i2].y)), y1 = Mathf.Max(W[i0].y, Mathf.Max(W[i1].y, W[i2].y));
                    var th = Vector3.Cross(Vector3.up, n); th.y = 0;
                    if (Mathf.Abs(n.y) >= .3f || y1 - y0 < .7f || th.sqrMagnitude < 1e-6f) { if (keep != null) { keep.Add(i0); keep.Add(i1); keep.Add(i2); } continue; }
                    th.Normalize(); float Dk = toRock ? .14f : D; // kaljumaterjal: sama UV mõõt nagu RockWall (UVS)
                    for (int k = 0; k < 3; k++)
                    {
                        int a = tri[i + k]; oP.Add(P[a]); if (hN) oN.Add(N[a]); if (hT) oT.Add(new Vector4(th.x, th.y, th.z, 1)); if (h1) o1.Add(U1[a]); if (hC) oC.Add(C[a]);
                        o0.Add(new Vector2(Vector3.Dot(W[a], th) * Dk, W[a].y * Dk)); tri[i + k] = oP.Count - 1;
                    }
                    if (toRock) { rockT.Add(tri[i]); rockT.Add(tri[i + 1]); rockT.Add(tri[i + 2]); } else if (keep != null) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); }
                    nt++;
                }
                if (keep != null) tris[sm] = keep.ToArray();
            }
            if (nt == 0) return 0;
            var nm = Instantiate(m); nm.name = m.name + "_astmeuv"; nm.indexFormat = IndexFormat.UInt32; nm.Clear();
            nm.SetVertices(oP); if (hN) nm.SetNormals(oN); if (hT) nm.SetTangents(oT); nm.SetUVs(0, o0); if (h1) nm.SetUVs(1, o1); if (hC) nm.SetColors(oC);
            nm.subMeshCount = sc + (toRock ? 1 : 0); for (int sm = 0; sm < sc; sm++) nm.SetTriangles(tris[sm], sm); if (toRock) nm.SetTriangles(rockT, sc); nm.RecalculateBounds(); mf.sharedMesh = nm;
            if (toRock) { var ms = mr.sharedMaterials; var m2 = new Material[sc + 1]; for (int i = 0; i < sc; i++) m2[i] = i < ms.Length ? ms[i] : ms[ms.Length - 1]; m2[sc] = RockMat(); mr.sharedMaterials = m2; }
            return nt;
        }
        static int LandingFix(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return 0;
            var m = mf.sharedMesh; var t = mr.transform; int n = 0;
            var vv = new Vector3(.3175f, 0, .9483f);                                   // trepi suund (laskub lõunasse), maailmas
            var A = new Vector2(-5.55f, 120.86f); var uu = new Vector2(.9489f, -.3156f); // 1. astme nurk ja laiussuund (4,75 m)
            var v = new List<Vector3>(); m.GetVertices(v); var nr = new List<Vector3>(); m.GetNormals(nr); var uv = new List<Vector2>(); m.GetUVs(0, uv);
            var tg = new List<Vector4>(); m.GetTangents(tg); var col = new List<Color>(); m.GetColors(col); int v0 = v.Count;
            bool hN = nr.Count == v0, hU = uv.Count == v0, hT = tg.Count == v0, hC = col.Count == v0; // ilu 39: enne lisati normaal ainult esimesele koopiatipule (nr.Count == v0) → koopiate normaalid puudu, külg must
            var W = new Vector3[v0]; var inT = new bool[v0]; var inP = new bool[v0]; bool posts = !Env.Hide("kaljupostid");
            for (int i = 0; i < v0; i++)
            {
                W[i] = t.TransformPoint(v[i]); var d = new Vector2(W[i].x - A.x, W[i].z - A.y);
                float pu = Vector2.Dot(d, uu), pv = d.x * vv.x + d.y * vv.z;
                inT[i] = pu > -.03f && pu < 4.78f && pv > -.03f && pv < .41f && W[i].y > 18.98f && W[i].y < 20.24f;
                inP[i] = posts && ((pu > -.35f && pu < .05f) || (pu > 4.7f && pu < 5.2f)) && pv > 1.40f && pv < 1.86f && W[i].y > 17.95f && W[i].y < 19.95f; // ilu 39: külgpost (piire) astme 19,01 juures
            }
            var tris = new List<int[]>(); bool any = false;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var tr = new List<int>(m.GetTriangles(s)); var add = new List<int>(); int nOrig = tr.Count;
                for (int i = 0; i + 2 < tr.Count; i += 3) if (inT[tr[i]] && inT[tr[i + 1]] && inT[tr[i + 2]]) { add.Add(tr[i]); add.Add(tr[i + 1]); add.Add(tr[i + 2]); }
                if (add.Count > 0 && add.Count <= 60)
                {
                    var map = new Dictionary<int, int>();
                    for (int k = 1; k <= 3; k++)
                    {
                        map.Clear(); var off = t.InverseTransformVector(new Vector3(vv.x * .361f * k, -.3f * k, vv.z * .361f * k));
                        foreach (var ix in add)
                        {
                            int j; if (!map.TryGetValue(ix, out j))
                            {
                                j = v.Count; map[ix] = j; v.Add(v[ix] + off);
                                if (hN) nr.Add(nr[ix]); if (hU) uv.Add(uv[ix]); if (hT) tg.Add(tg[ix]); if (hC) col.Add(col[ix]);
                            }
                            tr.Add(j);
                        }
                    }
                    any = true; n += add.Count / 3;
                    for (int k = 1; k <= 3; k++)
                    {   // ilu 37b: iga lisatud astme pealispinna keskpunkt ja normaal logisse
                        Vector3 cs = Vector3.zero, ns = Vector3.zero; int cn = 0;
                        for (int i = 0; i + 2 < add.Count; i += 3)
                        {
                            Vector3 a = W[add[i]], b = W[add[i + 1]], c2 = W[add[i + 2]]; var cr = Vector3.Cross(b - a, c2 - a);
                            if (Mathf.Abs(cr.normalized.y) < .9f || Mathf.Min(a.y, Mathf.Min(b.y, c2.y)) < 20f) continue;
                            cs += (a + b + c2) / 3; ns += t.TransformDirection(nr.Count > add[i] ? nr[add[i]] : Vector3.up); cn++;
                        }
                        if (cn > 0) { var off = new Vector3(vv.x * .361f * k, -.3f * k, vv.z * .361f * k); Debug.Log("[K] kaljutrepp: lisatud aste " + k + " keskpunkt " + (cs / cn + off).ToString("F2") + " normaal " + (ns / cn).normalized.ToString("F2")); }
                    }
                }
                var addP = new List<int>(); var mapP = new Dictionary<int, int>();   // ilu 39: puuduvate astmete külgpostid (must vahe kaljutrepi ülaosas trepi ja piirde vahel) – post 0,36 m ülespoole, 0,3 m kõrgemale
                    for (int i = 0; i + 2 < nOrig; i += 3) if (inP[tr[i]] && inP[tr[i + 1]] && inP[tr[i + 2]]) { addP.Add(tr[i]); addP.Add(tr[i + 1]); addP.Add(tr[i + 2]); }
                    if (addP.Count > 0 && addP.Count <= 90)
                        for (int k = 1; k <= 3; k++)
                        {
                            mapP.Clear(); var offP = t.InverseTransformVector(new Vector3(-vv.x * .361f * k, .3f * k, -vv.z * .361f * k));
                            foreach (var ix in addP)
                            {
                                int j; if (!mapP.TryGetValue(ix, out j))
                                {
                                    j = v.Count; mapP[ix] = j; v.Add(v[ix] + offP);
                                    if (hN) nr.Add(nr[ix]); if (hU) uv.Add(uv[ix]); if (hT) tg.Add(tg[ix]); if (hC) col.Add(col[ix]);
                                }
                                tr.Add(j);
                            }
                        }
                    if (addP.Count > 0) { any = true; Debug.Log("[K] kaljutrepp: külgposte kopeeritud " + (addP.Count / 3) + " kolmnurka ×3"); }
                tris.Add(tr.ToArray());
            }
            if (any)
            {
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); if (nr.Count == v.Count) m.SetNormals(nr); if (uv.Count == v.Count) m.SetUVs(0, uv); if (tg.Count == v.Count) m.SetTangents(tg); if (col.Count == v.Count) m.SetColors(col);
                for (int s = 0; s < tris.Count; s++) m.SetTriangles(tris[s], s, false);
            }
            var back = vv * 1.99f; var c = new[] { new Vector2(-4.92f, 122.75f), new Vector2(-.41f, 121.25f) }; int moved = 0; // platsi esinurgad: sügavus 2,11 → 0,12 m
            for (int i = 0; i < v0; i++)
            {
                if (Mathf.Abs(W[i].y - 20.59f) > .04f && Mathf.Abs(W[i].y - 19.23f) > .04f) continue;
                bool hit = false; foreach (var q in c) if (Mathf.Abs(W[i].x - q.x) < .05f && Mathf.Abs(W[i].z - q.y) < .05f) hit = true;
                if (hit) { v[i] = t.InverseTransformPoint(W[i] - back); moved++; }
            }
            if (moved > 0) m.SetVertices(v);
            if (any || moved > 0) m.RecalculateBounds();
            return n * 100 + moved;
        }
        /// ilu 41b (lipp t38ava): T38 kaks haru ristuvad – 1. haru (tõuseb u-suunas) jõuab 2. haru (tõuseb −w suunas) külje alla, kus 2. haru saagkäsipuu
        /// (0,32 m plokid 21,8 … 26,2–27,4) oli 1. haru ees 1–2 m sein. Eemaldatakse 5 käsipuuplokki 1. haru paremal poolel (w 0,2 … 2,0):
        /// alt tuleb nähtavale 1. haru aste 25,18, 2. haru astmed algavad 25,56 / 25,86 → ava ~1,4 m. Plokk = keevitatud komponent täielikult kastis
        /// (2. haru astmete otstahud on samas kastis, aga 2 kolmnurka ja u-laius ~0 → jäävad). Kaldtee lapp: rambid.json T38.
        /// ilu 44e (O-244 „sile ääris, mitte sakiline“): paki astmeline rinnatis = iga astme kohal eraldi plokk trepi serval (külglaius < 0,6 m, pikkus < 2,5 m,
        /// ülaserv 0,5–1,5 m trepijoonest, all ≥ −0,8 m, keskjoonest > 0,5 m). Plokid ära → Kasipuud paneb sinna pideva kaldus kivist äärise. Postid (T40, ulatuvad maani) jäävad.
        /// ilu 57j (lipp kaljuaste): muur-võrgu kaljukest (ühepoolne) läbib kohati trepiastmeid – kolmnurk algab astme sees ja ulatub 0,25–2,5 m astmest kõrgemale
        /// (T1 ülaosa „pulk“: muur6 kolmnurk 1,5 m astme kohal, trepi keskjoonest 0,8 m). Astme sees olev osa on niikuinii astmeploki sees peidus →
        /// terve kolmnurk ära, kui kõik tipud on mõne trepiastme kohal/all ja astmest kõrgemal olevad punktid (tipud, servade keskpunktid, keskpunkt) on
        /// astme sees ≥ 0,3 m servast ja keskjoonest ≤ 1 m (müür/kalju trepi kõrval jääb). Pärast läbikäigu lõiget, enne põrkekehi.
        /// ilu 57l (lipp kaljunihe): muur-kaljukesta üksikud tipud, mis ulatuvad terrassi kohale üle (T18: kest on terrassi poolt nähtamatu tagakülg,
        /// ainult üleulatuv rida y 72,8 paistis ülespoole – robot „hele latt“ tee_0219 x 430–490). Tipp (maailm) → uus koht; normaal kolmnurkadest uuesti.
        static readonly float[] KN = {
            -41.54f, 72.8f, -21.49f, -40.62f, 72.8f, -21.49f, // T18 terrass, latt
            -41.40f, 72.8f, -20.53f, -40.72f, 72.8f, -20.53f,
        };
        int KaljuNihe(GameObject go)
        {
            if (Env.Hide("kaljunihe")) return 0; int n = 0;
            var bb = new Bounds(new Vector3(KN[0], KN[1], KN[2]), Vector3.zero); for (int i = 0; i < KN.Length; i += 6) bb.Encapsulate(new Vector3(KN[i], KN[i + 1], KN[i + 2])); bb.Expand(.2f);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var mr = mf.GetComponent<MeshRenderer>(); var ms = mf.sharedMesh; if (!mf.name.StartsWith("muur") || mr == null || ms == null || !ms.isReadable || !mr.bounds.Intersects(bb)) continue;
                var tf = mf.transform; var v = ms.vertices; var mv = new HashSet<int>();
                for (int i = 0; i < v.Length; i++)
                {
                    var w = tf.TransformPoint(v[i]); if (!bb.Contains(w)) continue;
                    for (int k = 0; k < KN.Length; k += 6) if (Mathf.Abs(w.x - KN[k]) < .03f && Mathf.Abs(w.y - KN[k + 1]) < .03f && Mathf.Abs(w.z - KN[k + 2]) < .03f) { v[i] = tf.InverseTransformPoint(new Vector3(KN[k + 3], KN[k + 4], KN[k + 5])); mv.Add(i); break; }
                }
                if (mv.Count == 0) continue;
                var nr = ms.normals; bool hasN = nr != null && nr.Length == v.Length; var acc = new Dictionary<int, Vector3>();
                if (hasN) for (int sm = 0; sm < ms.subMeshCount; sm++) { var tri = ms.GetTriangles(sm); for (int i = 0; i + 2 < tri.Length; i += 3) for (int j = 0; j < 3; j++) if (mv.Contains(tri[i + j])) { var c = Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]); Vector3 o; acc.TryGetValue(tri[i + j], out o); acc[tri[i + j]] = o + c; } }
                foreach (var kv in acc) { var c = kv.Value.normalized; if (Vector3.Dot(c, nr[kv.Key]) < 0) c = -c; nr[kv.Key] = c; } // suund nagu enne (Unity mähkimine)
                ms.vertices = v; if (hasN) ms.normals = nr; ms.RecalculateBounds(); n += mv.Count;
            }
            return n;
        }
        /// ilu 57z (lipp kaljulatt): muur-kaljukesta tükid, mis on terrassi ees, aga vaatavad kalju poole (terrassilt nähtamatu tagakülg) –
        /// sakilise kesta küljed paistsid terrassilt pulgana (T15 „varras“ muur3 x −20…−24,6, z 18,3…19,8, normaal −z; maa z ≥ 18 on 58, z 17 on 63).
        /// Kast [min, max] + suund: kolmnurk ära, kui kõik tipud kastis ja esikülje normaal · suund > 0,6. Alt paistab kalju maastik.
        /// ilu 57za: Unity esikülje normaal = +Cross(b − a, c − a) (57z võttis miinusmärgiga → ära 0).
        static readonly float[] KL = {
            -29.6f, 56.7f, 18.2f, -20.0f, 61.9f, 20.7f, 0, 0, -1, // T15 varras (57zc: kogu riba x −29,3 … −20,2, 26 kolmnurka – 57zb jäi 73422/73429/73444 alles)
        };
        int KaljuLatt(GameObject go)
        {
            if (Env.Hide("kaljulatt")) return 0; int n = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var mr = mf.GetComponent<MeshRenderer>(); var ms = mf.sharedMesh; if (!mf.name.StartsWith("muur") || mr == null || ms == null || !ms.isReadable) continue;
                for (int bi = 0; bi < KL.Length; bi += 9)
                {
                    var bb = new Bounds(); bb.SetMinMax(new Vector3(KL[bi], KL[bi + 1], KL[bi + 2]), new Vector3(KL[bi + 3], KL[bi + 4], KL[bi + 5])); if (!mr.bounds.Intersects(bb)) continue;
                    var dir = new Vector3(KL[bi + 6], KL[bi + 7], KL[bi + 8]); var tf = mf.transform; var v = ms.vertices; bool ch = false;
                    for (int sm = 0; sm < ms.subMeshCount; sm++)
                    {
                        var tri = ms.GetTriangles(sm); var keep = new List<int>(tri.Length);
                        for (int i = 0; i + 2 < tri.Length; i += 3)
                        {
                            Vector3 a = tf.TransformPoint(v[tri[i]]), b = tf.TransformPoint(v[tri[i + 1]]), c = tf.TransformPoint(v[tri[i + 2]]);
                            if (bb.Contains(a) && bb.Contains(b) && bb.Contains(c) && Vector3.Dot(Vector3.Cross(b - a, c - a).normalized, dir) > .6f) { n++; ch = true; continue; }
                            keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]);
                        }
                        if (keep.Count != tri.Length) ms.SetTriangles(keep, sm, false);
                    }
                    if (ch) ms.RecalculateBounds();
                }
            }
            return n;
        }
        int KaljuAste(GameObject go, out float area)
        {
            area = 0; var TA = new List<Vector3>(); var TY = new List<float>(); var segA = new List<Vector3>(); var segB = new List<Vector3>();
            foreach (var kv in TrepiW()) for (int i = 0; i + 1 < kv.Value.Length; i++) { var d = kv.Value[i + 1] - kv.Value[i]; if (new Vector2(d.x, d.z).magnitude >= .3f) { segA.Add(kv.Value[i]); segB.Add(kv.Value[i + 1]); } }
            int nS = segA.Count; var sA = new Vector3[nS]; var sU = new Vector2[nS]; var sL = new float[nS]; var sDy = new float[nS]; var sBox = new Vector4[nS]; // ilu 57j2: lõigud massiividesse + kasti eelkontroll (enne 400 ms)
            for (int i = 0; i < nS; i++) { var a = segA[i]; var d = segB[i] - a; float L = new Vector2(d.x, d.z).magnitude; sA[i] = a; sU[i] = new Vector2(d.x, d.z) / L; sL[i] = L; sDy[i] = d.y; sBox[i] = new Vector4(Mathf.Min(a.x, segB[i].x) - 1.9f, Mathf.Max(a.x, segB[i].x) + 1.9f, Mathf.Min(a.z, segB[i].z) - 1.9f, Mathf.Max(a.z, segB[i].z) + 1.9f); }
            System.Func<Vector3, Vector2> line = q =>
            {   // x = trepijoone y lähima lõigu kohal (NaN, kui pole), y = kaugus keskjoonest
                float bd = 1.6f, by = float.NaN;
                for (int i = 0; i < nS; i++)
                {
                    var bx = sBox[i]; if (q.x < bx.x || q.x > bx.y || q.z < bx.z || q.z > bx.w) continue;
                    var a = sA[i]; var u = sU[i]; float rx = q.x - a.x, rz = q.z - a.z, al = rx * u.x + rz * u.y, L = sL[i];
                    if (al < -.3f || al > L + .3f) continue; float pp = Mathf.Abs(rx * u.y - rz * u.x); if (pp >= bd) continue; bd = pp; by = a.y + Mathf.Clamp01(al / L) * sDy[i];
                }
                return new Vector2(by, bd);
            };
            var swP = System.Diagnostics.Stopwatch.StartNew(); var tm = new System.Text.StringBuilder();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.name.StartsWith("trepid") || !mf.name.Contains("kiviplokk")) continue; var ms = mf.sharedMesh; if (ms == null || !ms.isReadable) continue;
                var v = ms.vertices; var tf = mf.transform; var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = tf.TransformPoint(v[i]); var tri = ms.triangles;
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    Vector3 a = w[tri[i]], b = w[tri[i + 1]], c = w[tri[i + 2]]; var n = Vector3.Cross(b - a, c - a); float nl = n.magnitude; if (nl < 1e-6f || Mathf.Abs(n.y) / nl < .98f) continue;
                    var m = (a + b + c) / 3f; var ly = line(m); if (float.IsNaN(ly.x) || Mathf.Abs(m.y - ly.x) >= .45f) continue; // astme pealis trepijoonel (mitte rinnatise pealis ega ploki põhi)
                    TA.Add(a); TA.Add(b); TA.Add(c); TY.Add(m.y);
                }
            }
            tm.Append("astmed ").Append(TY.Count).Append(" ").Append(swP.ElapsedMilliseconds).Append(" ms"); swP.Reset(); swP.Start(); ktAeg = "";
            if (TY.Count == 0) return 0;
            var grid = new Dictionary<long, List<int>>();
            for (int k = 0; k < TY.Count; k++)
            {
                Vector3 a = TA[3 * k], b = TA[3 * k + 1], c = TA[3 * k + 2];
                int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))), z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z))), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { long key = ((long)x << 32) ^ (uint)z; List<int> l; if (!grid.TryGetValue(key, out l)) grid[key] = l = new List<int>(); l.Add(k); }
            }
            System.Func<float, float, float> top = (px, pz) =>
            {   // kõrgeim astmepealis punkti (px, pz) kohal, −1e9 = pole astme kohal
                float best = -1e9f; List<int> l; if (!grid.TryGetValue(((long)Mathf.FloorToInt(px) << 32) ^ (uint)Mathf.FloorToInt(pz), out l)) return best;
                foreach (int k in l)
                {
                    Vector3 a = TA[3 * k], b = TA[3 * k + 1], c = TA[3 * k + 2]; const float e = 1e-4f;
                    float d1 = (b.x - a.x) * (pz - a.z) - (b.z - a.z) * (px - a.x), d2 = (c.x - b.x) * (pz - b.z) - (c.z - b.z) * (px - b.x), d3 = (a.x - c.x) * (pz - c.z) - (a.z - c.z) * (px - c.x);
                    if (((d1 >= -e && d2 >= -e && d3 >= -e) || (d1 <= e && d2 <= e && d3 <= e)) && TY[k] > best) best = TY[k];
                }
                return best;
            };
            const float MG = .3f, D7 = MG * .7f; var off = new[] { new Vector2(MG, 0), new Vector2(-MG, 0), new Vector2(0, MG), new Vector2(0, -MG), new Vector2(D7, D7), new Vector2(-D7, D7), new Vector2(D7, -D7), new Vector2(-D7, -D7) };
            System.Func<Vector3, bool> deep = q =>
            {   // astmest kõrgemal punkt on astme sees ≥ 0,3 m servast ja keskjoonest ≤ 1 m
                float t0 = top(q.x, q.z); if (q.y <= t0 - .05f) return true;
                foreach (var o in off) if (top(q.x + o.x, q.z + o.y) < -1e8f) return false;
                return line(q).y <= 1f;
            };
            int nRem = 0; var pts = new Vector3[7]; var vari = new List<Vector3>(); Material vMat = null; bool vOn = !Env.Hide("kaljuastevari");
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.name.StartsWith("muur")) continue; var mr = mf.GetComponent<MeshRenderer>(); var ms = mf.sharedMesh; if (mr == null || ms == null || !ms.isReadable) continue;
                var mats = mr.sharedMaterials; Vector3[] w = null; bool ch = false; var subs = new List<int>[ms.subMeshCount];
                for (int sm = 0; sm < ms.subMeshCount; sm++)
                {
                    var tri = ms.GetTriangles(sm); subs[sm] = null;
                    if (sm >= mats.Length || mats[sm] == null || !mats[sm].name.ToLowerInvariant().Contains("kalju")) continue;
                    if (w == null) { var v = ms.vertices; var tf = mf.transform; w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = tf.TransformPoint(v[i]); }
                    var o = new List<int>(tri.Length); int n0 = nRem;
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        Vector3 a = w[tri[i]], b = w[tri[i + 1]], c = w[tri[i + 2]]; bool kill = false;
                        float ta = top(a.x, a.z), tb = ta > -1e8f ? top(b.x, b.z) : -1e9f, tc = tb > -1e8f ? top(c.x, c.z) : -1e9f;
                        if (tc > -1e8f)
                        {
                            float mx = Mathf.Max(a.y - ta, Mathf.Max(b.y - tb, c.y - tc));
                            if (mx > .25f && mx < 2.5f)
                            {
                                pts[0] = a; pts[1] = b; pts[2] = c; pts[3] = (a + b) * .5f; pts[4] = (b + c) * .5f; pts[5] = (c + a) * .5f; pts[6] = (a + b + c) / 3f; kill = true;
                                foreach (var q in pts) if (!deep(q)) { kill = false; break; }
                            }
                        }
                        if (kill) { nRem++; area += Vector3.Cross(b - a, c - a).magnitude * .5f; if (vOn) { vari.Add(a); vari.Add(b); vari.Add(c); if (vMat == null) vMat = mats[sm]; } } else { o.Add(tri[i]); o.Add(tri[i + 1]); o.Add(tri[i + 2]); }
                    }
                    if (nRem > n0) { subs[sm] = o; ch = true; }
                }
                if (ch) for (int sm = 0; sm < subs.Length; sm++) if (subs[sm] != null) ms.SetTriangles(subs[sm], sm);
            }
            tm.Append(" | muur ").Append(swP.ElapsedMilliseconds).Append(" ms");
            if (vari.Count > 0 && vMat != null)
            {   // ilu 57j2: eemaldatud kolmnurgad jäävad ainult varju heitma (robot: T1 alumistel astmetel hele siksak-laik – päike paistis kaljukesta august läbi), lipp kaljuastevari
                var vg = new GameObject("kaljuaste_vari"); vg.transform.SetParent(transform, false); var vt = new int[vari.Count]; for (int i = 0; i < vt.Length; i++) vt[i] = i;
                var vm = new Mesh { name = "kaljuaste_vari" }; vm.SetVertices(vari); vm.SetTriangles(vt, 0); vm.RecalculateNormals(); vm.RecalculateBounds();
                vg.AddComponent<MeshFilter>().sharedMesh = vm; var vr = vg.AddComponent<MeshRenderer>(); vr.sharedMaterial = vMat; vr.shadowCastingMode = ShadowCastingMode.ShadowsOnly; vr.receiveShadows = false;
            }
            ktAeg = tm.ToString();
            return nRem;
        }
        string ktAeg = "";
        public bool GrassSkip;
        long lkMs, rnMs;
        int RinnatisAra(MeshRenderer mr)
        {
            return KompAra(mr, (a, b) => b.y - a.y < .6f && b.x - a.x < 2.5f && b.z > .5f && b.z < 1.5f && a.z > -.8f && Mathf.Abs((a.y + b.y) * .5f) > .5f);
        }
        /// ilu 45b: kaljuruumide treppide must raudpiire (kaljuruumid_th_v8: postid 7 cm, ≤ 1,1 m keskjoonest) ära → trepp laiemaks (KaljuLai), kivist ääris asemele. Lipp kaljulai.
        // ---------- ilu 57zl (O-253, Ott 22.11 „Jah, lõika sein trepi kõrvalt“): T28–T34 kaljuruumide sein trepi kõrvalt tagasi ----------
        // Iga trepilõigu koridor (piki −0,3 … L + 0,3, külg ±1,3 m, 0,45 … 2,6 m trepijoonest) lahutatakse kaljuruumide püstistest kolmnurkadest
        // (kumer kast: kolmnurk lõigatakse 6 tasandiga, välimised tükid jäävad). Lõike taha kaljusein (KaljuLoigeSein, põrkekehaga) → trepp vastu kaljuseina (O-250).
        // Rõhtsad pinnad (astmed, põrandad, laed) jäävad. Muu maja jääb samaks. Lipp kaljuloige.
        const float KL_HW = 1.3f, KL_Y0 = .45f, KL_Y1 = 2.6f;
        class KlSeg { public Vector3 a, b, u, s; public float L, k; public int t; public Vector3[] n; public float[] d; public Bounds bb; public float[] cut = new float[2]; public float[,] cs; public bool low; } // cs[külg, 0,5 m viil piki trepi (−0,3 … L + 0,3)] = lõigatud pind (ilu 57zm)
        List<KlSeg> klSeg;
        List<KlSeg> KlSegs()
        {
            if (klSeg != null) return klSeg; klSeg = new List<KlSeg>();
            foreach (var kv in TrepiW())
            {
                if (kv.Key < 28 || kv.Key > 34) continue; var w = kv.Value;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var d = w[i + 1] - w[i]; float L = new Vector2(d.x, d.z).magnitude; if (L < .3f) continue;
                    var g = new KlSeg { a = w[i], b = w[i + 1], L = L, t = kv.Key }; g.u = new Vector3(d.x, 0, d.z) / L; g.s = new Vector3(-g.u.z, 0, g.u.x); g.k = d.y / L;
                    float c0 = g.a.y - g.k * Vector3.Dot(g.u, g.a); // trepijoon: y = c0 + k·(u·p)
                    g.n = new[] { g.s, -g.s, g.u, -g.u, g.k * g.u - Vector3.up, Vector3.up - g.k * g.u };
                    g.d = new[] { Vector3.Dot(g.a, g.s) + KL_HW, -Vector3.Dot(g.a, g.s) + KL_HW, Vector3.Dot(g.a, g.u) + L + .3f, -Vector3.Dot(g.a, g.u) + .3f, -(c0 + KL_Y0), c0 + KL_Y1 };
                    g.bb = new Bounds((g.a + g.b) * .5f + Vector3.up * 1.5f, Vector3.zero); foreach (var q in new[] { g.a, g.b }) foreach (float sg in new[] { -1f, 1f }) foreach (float hy in new[] { 0f, 3f }) foreach (float uu in new[] { -.3f, .3f }) g.bb.Encapsulate(q + g.s * (sg * KL_HW) + g.u * uu + Vector3.up * hy);
                    g.cs = new float[2, Mathf.CeilToInt((L + .6f) / .5f)]; klSeg.Add(g);
                    if (i == 0 && (kv.Key == 29 || kv.Key == 30 || kv.Key == 31 || kv.Key == 33 || kv.Key == 34) && !Env.Hide("kaljuloigev"))
                    {   // ilu 57zx (robot 57zw, O-253: T29–T31, T33, T34 lõik 0 V-pool „sein 0.0 kaljuruumid“ – lõige algab 0,45 m trepijoonest, madalam seinaosa jäi): V-poolel
                        // 0,75…1,3 m keskjoonest (väljaspool astmeid) püstised tahud ka −0,1…0,46 m trepijoonest. Seina (KaljuLoigeSein) selle kasti järgi ei tehta. Lipp -kpeida kaljuloigev.
                        var q = new KlSeg { a = g.a, b = g.b, L = L, t = kv.Key, u = g.u, s = g.s, k = g.k, low = true, bb = new Bounds(g.bb.center, g.bb.size + Vector3.one * .8f), cs = new float[2, g.cs.GetLength(1)] };
                        q.n = new[] { g.s, -g.s, g.u, -g.u, g.k * g.u - Vector3.up, Vector3.up - g.k * g.u };
                        q.d = new[] { Vector3.Dot(g.a, g.s) - .75f, -Vector3.Dot(g.a, g.s) + KL_HW, Vector3.Dot(g.a, g.u) + L + .3f, -Vector3.Dot(g.a, g.u) + .3f, -(c0 - .1f), c0 + KL_Y0 + .01f };
                        klSeg.Add(q);
                    }
                }
            }
            return klSeg;
        }
        struct KlV { public Vector3 p, w, n; public Vector4 t; public Vector2 uv, uv2; public Color c; }
        static KlV KlLerp(KlV A, KlV B, float f) { return new KlV { p = Vector3.Lerp(A.p, B.p, f), w = Vector3.Lerp(A.w, B.w, f), n = Vector3.Lerp(A.n, B.n, f).normalized, t = Vector4.Lerp(A.t, B.t, f), uv = Vector2.Lerp(A.uv, B.uv, f), uv2 = Vector2.Lerp(A.uv2, B.uv2, f), c = Color.Lerp(A.c, B.c, f) }; }
        int KaljuLoige(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return 0;
            var segs = KlSegs(); var rb = mr.bounds; var hit = new List<KlSeg>(); foreach (var g in segs) if (g.bb.Intersects(rb)) hit.Add(g); if (hit.Count == 0) return 0;
            var m = mf.sharedMesh; var tf = mr.transform; int nv = m.vertexCount;
            var P = m.vertices; var N = m.normals; var Tg = m.tangents; var U0 = m.uv; var U1 = m.uv2; var C = m.colors;
            bool hN = N.Length == nv, hT = Tg.Length == nv, h0 = U0.Length == nv, h1 = U1.Length == nv, hC = C.Length == nv;
            var W = new Vector3[nv]; for (int i = 0; i < nv; i++) W[i] = tf.TransformPoint(P[i]);
            System.Func<int, KlV> mk = i => new KlV { p = P[i], w = W[i], n = hN ? N[i] : Vector3.up, t = hT ? Tg[i] : Vector4.zero, uv = h0 ? U0[i] : Vector2.zero, uv2 = h1 ? U1[i] : Vector2.zero, c = hC ? C[i] : Color.white };
            var oP = new List<Vector3>(P); var oN = new List<Vector3>(hN ? N : new Vector3[0]); var oT = new List<Vector4>(hT ? Tg : new Vector4[0]); var o0 = new List<Vector2>(h0 ? U0 : new Vector2[0]); var o1 = new List<Vector2>(h1 ? U1 : new Vector2[0]); var oC = new List<Color>(hC ? C : new Color[0]);
            System.Func<KlV, int> add = q => { oP.Add(q.p); if (hN) oN.Add(q.n); if (hT) oT.Add(q.t); if (h0) o0.Add(q.uv); if (h1) o1.Add(q.uv2); if (hC) oC.Add(q.c); return oP.Count - 1; };
            int sc = m.subMeshCount; var outT = new List<int>[sc]; int nCut = 0;
            for (int sm = 0; sm < sc; sm++)
            {
                var tri = m.GetTriangles(sm); var ot = outT[sm] = new List<int>(tri.Length);
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    int i0 = tri[i], i1 = tri[i + 1], i2 = tri[i + 2]; Vector3 A = W[i0], B = W[i1], Cc = W[i2]; var nn = Vector3.Cross(B - A, Cc - A); float nl = nn.magnitude;
                    bool vert = nl > 1e-8f && Mathf.Abs(nn.y) / nl < .5f;
                    var tb = new Bounds(A, Vector3.zero); tb.Encapsulate(B); tb.Encapsulate(Cc);
                    bool any = false; if (vert) foreach (var g in hit) if (g.bb.Intersects(tb)) { any = true; break; }
                    if (!any) { ot.Add(i0); ot.Add(i1); ot.Add(i2); continue; }
                    var polys = new List<List<KlV>> { new List<KlV> { mk(i0), mk(i1), mk(i2) } }; bool changed = false;
                    foreach (var g in hit)
                    {
                        var nxt = new List<List<KlV>>();
                        foreach (var poly in polys)
                        {
                            var cur = poly; bool inAll = true;
                            for (int pl = 0; pl < 6 && cur.Count >= 3; pl++)
                            {
                                var on = new List<KlV>(); var inn = new List<KlV>();
                                for (int k = 0; k < cur.Count; k++)
                                {
                                    var q0 = cur[k]; var q1 = cur[(k + 1) % cur.Count]; float f0 = Vector3.Dot(g.n[pl], q0.w) - g.d[pl], f1 = Vector3.Dot(g.n[pl], q1.w) - g.d[pl];
                                    if (f0 > 0) on.Add(q0); else inn.Add(q0);
                                    if ((f0 > 0) != (f1 > 0)) { var x = KlLerp(q0, q1, f0 / (f0 - f1)); on.Add(x); inn.Add(x); }
                                }
                                if (on.Count >= 3) nxt.Add(on);
                                if (inn.Count < 3) { inAll = false; break; }
                                cur = inn;
                            }
                            if (inAll && cur.Count >= 3)
                            {   // täiesti koridoris → ära; pindala külje kaupa (kaljusein)
                                changed = true; float ar = 0; Vector3 cen = Vector3.zero; for (int k = 1; k + 1 < cur.Count; k++) ar += Vector3.Cross(cur[k].w - cur[0].w, cur[k + 1].w - cur[0].w).magnitude * .5f; foreach (var q in cur) cen += q.w; cen /= cur.Count;
                                int sdi = Vector3.Dot(cen - g.a, g.s) >= 0 ? 1 : 0; g.cut[sdi] += ar; g.cs[sdi, Mathf.Clamp(Mathf.FloorToInt((Vector3.Dot(cen - g.a, g.u) + .3f) / .5f), 0, g.cs.GetLength(1) - 1)] += ar;
                            }
                        }
                        polys = nxt;
                    }
                    if (!changed) { ot.Add(i0); ot.Add(i1); ot.Add(i2); continue; }
                    nCut++;
                    foreach (var poly in polys)
                    {
                        var ids = new int[poly.Count]; for (int k = 0; k < poly.Count; k++) ids[k] = add(poly[k]);
                        for (int k = 1; k + 1 < poly.Count; k++)
                        {   // sama keerdumissuund kui algsel kolmnurgal
                            var cr = Vector3.Cross(poly[k].w - poly[0].w, poly[k + 1].w - poly[0].w);
                            if (Vector3.Dot(cr, nn) >= 0) { ot.Add(ids[0]); ot.Add(ids[k]); ot.Add(ids[k + 1]); } else { ot.Add(ids[0]); ot.Add(ids[k + 1]); ot.Add(ids[k]); }
                        }
                    }
                }
            }
            if (nCut == 0) return 0;
            var nm = Instantiate(m); nm.name = m.name + "_loige"; nm.indexFormat = IndexFormat.UInt32; nm.Clear();
            nm.SetVertices(oP); if (hN) nm.SetNormals(oN); if (hT) nm.SetTangents(oT); if (h0) nm.SetUVs(0, o0); if (h1) nm.SetUVs(1, o1); if (hC) nm.SetColors(oC);
            nm.subMeshCount = sc; for (int sm = 0; sm < sc; sm++) nm.SetTriangles(outT[sm], sm); nm.RecalculateBounds(); mf.sharedMesh = nm;
            return nCut;
        }
        /// lõike taha kaljusein (koridori serv ±1,3 m, mügarad väljapoole, põrkekehaga): ainult küljel, kus lõigati ≥ 0,05 m²
        void KaljuLoigeSein()
        {
            if (klSeg == null) return; var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); int n = 0, nOpen = 0; var sb = new System.Text.StringBuilder();
            bool viil = !Env.Hide("kaljuloigeviil");
            foreach (var g in klSeg) if (!g.low) for (int sd = 0; sd < 2; sd++)
                {
                    if (g.cut[sd] < .05f) continue; var side = g.s * (sd == 1 ? 1 : -1);
                    if (!viil)
                    {
                        var a = g.a - g.u * .3f - Vector3.up * (g.k * .3f); var b = g.b + g.u * .3f + Vector3.up * (g.k * .3f);
                        var A0 = a + side * KL_HW; var B0 = b + side * KL_HW; var A1 = A0 + side * .6f; var B1 = B0 + side * .6f;
                        RockWall(A0, B0, A1, B1, side, side, a.y + KL_Y1 + .15f, b.y + KL_Y1 + .15f, Mathf.Min(a.y, b.y) - .3f, v, t, uv, nr, true, .5f, true, .4f); n++;
                    }
                    else
                    {   // ilu 57zm (robot 57zl: T29/T31/T33 ots „lahtine, õhus 5 m“ – sein ka trepi lõpu kõrval sulges külgmise mademe): sein ainult 0,5 m viiludel,
                        // kus lõigati, ja mitte seal, kus kõrval (1,75 m keskjoonest) on trepi kõrgusel käidav põrand (made/uks külje peal). Lipp -kpeida kaljuloigeviil = vana.
                        int ns = g.cs.GetLength(1); var on = new bool[ns];
                        int kf = 0, kl = ns - 1; // ilu 57zo (robot 57zn: T30/T34 keskmine laius 2,9 → 2,0/1,5 – lõikeosa järgi lühem sein → äärisekivi astme servale): sein kogu lõigu ulatuses nagu 57zl
                        for (int k = kf; k <= kl; k++) on[k] = true; // ilu 57zm2 (robot 57zm: viiludest lühikesed seinad kitsendasid T29/T30/T34 – keskmine 2,9 → 1,5–2,0 m): üks sein lõigatud osa algusest lõpuni
                        System.Func<int, bool> open = k =>
                        {
                            float f = Mathf.Clamp(-.3f + (k + .5f) * .5f, 0, g.L); var c = g.a + g.u * f + Vector3.up * (g.k * f);
                            var q = c + side * 1.75f; float gy = Ground(new Vector3(q.x, c.y + .6f, q.z)); return Mathf.Abs(gy - c.y) < .45f && Walk(new Vector3(q.x, gy, q.z));
                        };
                        while (kf <= kl && open(kf)) { on[kf++] = false; nOpen++; } // ainult otstest: külgmine made / uks
                        while (kl >= kf && open(kl)) { on[kl--] = false; nOpen++; }
                        for (int k = 0; k < ns; k++)
                        {
                            if (!on[k]) continue; int k1 = k; while (k1 + 1 < ns && on[k1 + 1]) k1++;
                            float f0 = -.3f + k * .5f, f1 = -.3f + (k1 + 1) * .5f; var a = g.a + g.u * f0 + Vector3.up * (g.k * f0); var b = g.a + g.u * f1 + Vector3.up * (g.k * f1);
                            var A0 = a + side * KL_HW; var B0 = b + side * KL_HW; var A1 = A0 + side * .6f; var B1 = B0 + side * .6f;
                            RockWall(A0, B0, A1, B1, side, side, a.y + KL_Y1 + .15f, b.y + KL_Y1 + .15f, Mathf.Min(a.y, b.y) - .3f, v, t, uv, nr, true, .5f, true, .4f); n++;
                            k = k1;
                        }
                    }
                    sb.Append(" T").Append(g.t).Append(sd == 1 ? "P" : "V").Append(' ').Append(g.cut[sd].ToString("0.0")).Append("m²");
                }
            Debug.Log("[K] kaljuruumide sein trepi kõrvalt (O-253): lõike " + n + (viil ? " (viilud, kõrval põrand → sein jäi ära " + nOpen + " viilul)" : "") + sb);
            if (n == 0) return; var b2 = new BkMesh { v = v.ToArray(), n = nr.ToArray(), uv = uv.ToArray(), t = t.ToArray(), log = new string[0] }; StoneGO("kaljuloige", b2);
        }
        /// ilu 57zs (T3 alus, kujundus 22.11): kaljumüüri lõikest (labikaik.json kaik „sein“: 1) jääb külgedele lahtine kest → mõlemale lõike servale kaljusein
        /// alles jäänud kalju kõrguseni (kiir alla 0,15 m väljaspool serva, ainult muur*), 0,5 m viilud, ainult kus kalju on ≥ 0,3 m üle põranda. Lipp t3kalju (kirje lipp).
        static bool LkInOther(List<LkVol> all, LkVol g, Vector3 q)
        {
            foreach (var o in all)
            {
                if (o == g) continue; var r = q - o.a; r.y = 0; float al = Vector3.Dot(r, o.u), la = Mathf.Abs(Vector3.Dot(r, o.s)); if (al < -o.e0 || al > o.L + o.e1 || la > o.khw + .1f) continue;
                float ly = o.a.y + o.sl * al; if (q.y > ly - 1f && q.y < ly + o.kh) return true;
            }
            return false;
        }
        void KaljuKaik(List<LkVol> only = null, string goNm = "kaljukaik") // ilu 58: lahendaja annab oma lõiked (only) ja võrgu nime
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); int n = 0; var sb = new System.Text.StringBuilder(); RaycastHit h;
            var lv = new List<Vector3>(); var lt = new List<int>(); var luv = new List<Vector2>(); var lnr = new List<Vector3>(); int nL = 0;
            foreach (var g in only ?? LabiVols())
            {
                if (g.lagi)
                {   // ilu 57zu (T10 ots → linna põrand T13 alt): astmeplokkide sammaste lõike kohale kivilagi – ainult ruutudes, mille kohal on trepi aste (kiir ülevalt tabab trepid*)
                    var A2 = g.a - g.u * g.e0; var B2 = g.b + g.u * g.e1; float L2 = new Vector2(B2.x - A2.x, B2.z - A2.z).magnitude; const float C = .25f;
                    for (float fa = 0; fa < L2 - .01f; fa += C) for (float fb = -g.khw; fb < g.khw - .01f; fb += C)
                        {
                            var c = A2 + g.u * (fa + C * .5f) + g.s * (fb + C * .5f); float fy = A2.y + (B2.y - A2.y) * ((fa + C * .5f) / Mathf.Max(.01f, L2)); float yc = fy + g.kh;
                            bool over = false; foreach (var hh in Physics.RaycastAll(new Vector3(c.x, yc + 6f, c.z), Vector3.down, 6f, NoTerrain, QueryTriggerInteraction.Ignore)) if (hh.collider.name.StartsWith("trepid") && hh.point.y > yc + .05f) over = true;
                            if (!over) continue; var p0 = A2 + g.u * fa + g.s * fb; var p1 = p0 + g.u * C; var p2 = p1 + g.s * C; var p3 = p0 + g.s * C;
                            Block(new[] { p0, p3, p2, p1 }, new[] { yc + .3f, yc + .3f, yc + .3f, yc + .3f }, .3f, lv, lt, luv, lnr); nL++;
                        }
                }
                if (g.pl)
                {   // ilu 58 (O-254): raja põrand kiviplaat (lõike põrand fl all)
                    var A3 = g.a - g.u * (g.first ? 0 : .05f); var B3 = g.b + g.u * (g.last ? 0 : .05f);
                    Block(new[] { A3 - g.s * (g.khw + .3f), A3 + g.s * (g.khw + .3f), B3 + g.s * (g.khw + .3f), B3 - g.s * (g.khw + .3f) }, new[] { A3.y, A3.y, B3.y, B3.y }, .7f, v, t, uv, nr); n++;
                }
                if (!g.sein) continue; var A = g.a - g.u * g.e0; var B = g.b + g.u * g.e1; float L = new Vector2(B.x - A.x, B.z - A.z).magnitude; int ns = Mathf.Max(1, Mathf.CeilToInt(L / .5f));
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var side = g.s * sd; var top = new float[ns + 1];
                    for (int k = 0; k <= ns; k++)
                    {
                        var q = Vector3.Lerp(A, B, k / (float)ns) + side * (g.khw + .15f); top[k] = float.NaN;
                        foreach (var hh in Physics.RaycastAll(new Vector3(q.x, q.y + 20f, q.z), Vector3.down, 25f, NoTerrain, QueryTriggerInteraction.Ignore))
                            if ((hh.collider.name.StartsWith("muur") || g.maa && hh.collider.name.StartsWith("luusid")) && (float.IsNaN(top[k]) || hh.point.y > top[k])) top[k] = hh.point.y;
                        if (only != null && !Env.Hide("tlrinnatiskate") && LkInOther(only, g, new Vector3(q.x, Mathf.Lerp(A.y, B.y, k / (float)ns), q.z))) { top[k] = float.NaN; continue; } // ilu 58g (robot: „kapsel tl_sein_*“ raja sees): sein ei tule teise lõike käiguruumi
                        if (g.maa) { RaycastHit mh; if (Physics.Raycast(new Vector3(q.x, q.y + 20f, q.z), Vector3.down, out mh, 25f, 1 << TerrainLayer, QueryTriggerInteraction.Ignore) && (float.IsNaN(top[k]) || mh.point.y + .1f > top[k])) top[k] = mh.point.y + .1f; } // ilu 58: maastiku võrgu kõrgus (lõike serv)
                    }
                    int nw = 0;
                    for (int k = 0; k < ns; k++)
                    {
                        float ta = top[k], tb = top[k + 1]; float fy = A.y;
                        if (float.IsNaN(ta) && float.IsNaN(tb)) continue; if (float.IsNaN(ta)) ta = tb; if (float.IsNaN(tb)) tb = ta;
                        if (g.maa) fy = Mathf.Lerp(A.y, B.y, (k + .5f) / ns); // ilu 58: kaldtee – sein raja kõrgusest
                        if (Mathf.Max(ta, tb) < fy + .3f) continue;
                        var a = Vector3.Lerp(A, B, k / (float)ns); var b = Vector3.Lerp(A, B, (k + 1) / (float)ns);
                        bool thin = !Env.Hide("kaikohuke"); // ilu 57zs2 (robot 57zs: V-nurkades kest paistis paksu tumeda tahvlina): sein 0,3 m paks ja pealt 0,12 m kalju sees (pealispind ei ulatu välja)
                        var A0 = a + side * g.khw; var B0 = b + side * g.khw; var A1 = A0 + side * (thin ? .3f : .6f); var B1 = B0 + side * (thin ? .3f : .6f); float tw = thin ? -.12f : .05f;
                        RockWall(A0, B0, A1, B1, side, side, Mathf.Max(ta + tw, fy + .3f), Mathf.Max(tb + tw, fy + .3f), fy - .3f, v, t, uv, nr, true, thin ? .3f : .5f, true, .4f); n++; nw++;
                    }
                    sb.Append(" T").Append(g.t).Append(sd > 0 ? "P " : "V ").Append(nw).Append('/').Append(ns);
                }
            }
            if (nL > 0) { Debug.Log("[K] läbikäigu kivilagi trepi all: ruute " + nL); StoneGO("kaiklagi", new BkMesh { v = lv.ToArray(), n = lnr.ToArray(), uv = luv.ToArray(), t = lt.ToArray(), log = new string[0] }); }
            if (n == 0) return; Debug.Log("[K] kaljumüüri läbikäigu servad kaljuseinaga: viile " + n + sb);
            StoneGO(goNm, new BkMesh { v = v.ToArray(), n = nr.ToArray(), uv = uv.ToArray(), t = t.ToArray(), log = new string[0] });
        }
        /// ilu 57zu (robot 57zt: plangud T3/T8/T12/T16 jäid – külgvaates õhukesed püstised ribad): astmeplokkide püstised kitsad kõrged tahud (|n.y| < 0,15, kõrgus > 2 m, laius < 0,7 m),
        /// mille ees (normaali suunas 4 m) pole midagi → logi; lipp ribakate (vaikimisi sees) katab need kaljuprismaga (0,25 m tahu ees, ainult pilt).
        void TrepiRibad()
        {
            var W = TrepiW(); bool kate = Env.On("ribakate"); var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>();
            var cnt = new Dictionary<int, int>(); var ex = new Dictionary<int, System.Text.StringBuilder>(); int nAll = 0, nOpen = 0;
            foreach (var mf in GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.name.StartsWith("trepid") || !mf.name.Contains("kiviplokk")) continue; var ms = mf.sharedMesh; if (ms == null || !ms.isReadable) continue;
                var tf = mf.transform; var pv = ms.vertices; var wv = new Vector3[pv.Length]; for (int i = 0; i < pv.Length; i++) wv[i] = tf.TransformPoint(pv[i]);
                for (int sm = 0; sm < ms.subMeshCount; sm++)
                {
                    var tri = ms.GetTriangles(sm);
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        Vector3 a = wv[tri[i]], b = wv[tri[i + 1]], c = wv[tri[i + 2]]; var n = Vector3.Cross(b - a, c - a); float nl = n.magnitude; if (nl < 1e-6f) continue; n /= nl; if (Mathf.Abs(n.y) > .15f) continue;
                        float y0 = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = Mathf.Max(a.y, Mathf.Max(b.y, c.y)); if (y1 - y0 < 2f) continue;
                        var hd = new Vector3(-n.z, 0, n.x).normalized; float h0 = Mathf.Min(Vector3.Dot(a, hd), Mathf.Min(Vector3.Dot(b, hd), Vector3.Dot(c, hd))), h1 = Mathf.Max(Vector3.Dot(a, hd), Mathf.Max(Vector3.Dot(b, hd), Vector3.Dot(c, hd)));
                        if (h1 - h0 > .7f || h1 - h0 < .05f) continue; nAll++;
                        var m = (a + b + c) / 3f; int who; if (StairDy(new Vector3(m.x, m.y, m.z), 3f, -1, out who) > 40f || who < 0) continue;
                        bool open = !Physics.Raycast(m + n * .03f, n, 4f, NoTerrain, QueryTriggerInteraction.Ignore); if (!open) continue; nOpen++;
                        int cc; cnt.TryGetValue(who, out cc); cnt[who] = cc + 1;
                        System.Text.StringBuilder sb; if (!ex.TryGetValue(who, out sb)) ex[who] = sb = new System.Text.StringBuilder(); if (cc < 3) sb.Append(" | ").Append(m.ToString("F1")).Append(" n ").Append(n.ToString("F2")).Append(" l ").Append((h1 - h0).ToString("0.00")).Append(" k ").Append((y1 - y0).ToString("0.0"));
                        if (kate)
                        {   // kaljuprisma tahu ette (kogu tahu laius + 0,1 m mõlemale poole)
                            var o0 = m - hd * (Vector3.Dot(m, hd) - h0 + .1f); var o1 = m + hd * (h1 - Vector3.Dot(m, hd) + .1f); o0.y = o1.y = y0;
                            var A0 = o0 + n * .02f; var B0 = o1 + n * .02f; var A1 = A0 + n * .25f; var B1 = B0 + n * .25f;
                            RockWall(A0, B0, A1, B1, n, n, y1, y1, y0 - .2f, v, t, uv, nr, true, .15f, false, .3f);
                        }
                    }
                }
            }
            var sbL = new System.Text.StringBuilder("[K] astmeploki ribad (püstised kitsad tahud, ees tühi): kokku kitsaid " + nAll + ", lahtisi " + nOpen + (kate ? " → kaetud kaljuga" : " (ribakate väljas)"));
            foreach (var kv in cnt) sbL.Append(" | T").Append(kv.Key).Append(' ').Append(kv.Value);
            Debug.Log(sbL.ToString()); foreach (var kv in ex) Debug.Log("[K] ribad T" + kv.Key + ":" + kv.Value);
            if (kate && v.Count > 0) StoneGO("ribakate", new BkMesh { v = v.ToArray(), n = nr.ToArray(), uv = uv.ToArray(), t = t.ToArray(), log = new string[0] });
        }
        int RaudAra(MeshRenderer mr)
        {
            return KompAra(mr, (a, b) => b.y - a.y < .4f && b.x - a.x < 3f && b.z > .3f && b.z < 2f && a.z > -1f && Mathf.Abs((a.y + b.y) * .5f) > .3f && Mathf.Abs((a.y + b.y) * .5f) < 1.15f);
        }
        /// komponendid (keevitatud tipud) lähima trepilõigu teljestikus: lo/hi = (piki, külg, dy, y); kill → komponent ära. Tagastab plokke·100000 + kolmnurki.
        int KompAra(MeshRenderer mr, System.Func<Vector4, Vector4, bool> killF)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return 0;
            var m = mf.sharedMesh; var tf = mr.transform; var v = new List<Vector3>(); m.GetVertices(v); int nv = v.Count; var Wv = new Vector3[nv]; for (int i = 0; i < nv; i++) Wv[i] = tf.TransformPoint(v[i]);
            var SA = new List<Vector3>(); var SB = new List<Vector3>(); foreach (var kv in TrepiW()) for (int i = 0; i + 1 < kv.Value.Length; i++) { var d = kv.Value[i + 1] - kv.Value[i]; if (new Vector2(d.x, d.z).magnitude >= .3f) { SA.Add(kv.Value[i]); SB.Add(kv.Value[i + 1]); } }
            var par = new int[nv]; for (int i = 0; i < nv; i++) par[i] = i;
            System.Func<int, int> F = null; F = x => { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; };
            System.Action<int, int> Un = (x, y) => { int rx = F(x), ry = F(y); if (rx != ry) par[rx] = ry; };
            var key = new Dictionary<Vector3Int, int>(nv);
            for (int i = 0; i < nv; i++) { var q = new Vector3Int(Mathf.RoundToInt(Wv[i].x * 1000), Mathf.RoundToInt(Wv[i].y * 1000), Mathf.RoundToInt(Wv[i].z * 1000)); int o; if (key.TryGetValue(q, out o)) Un(i, o); else key[q] = i; }
            int sc = m.subMeshCount; var tr = new int[sc][];
            for (int s = 0; s < sc; s++) { tr[s] = m.GetTriangles(s); for (int i = 0; i + 2 < tr[s].Length; i += 3) { Un(tr[s][i], tr[s][i + 1]); Un(tr[s][i], tr[s][i + 2]); } }
            var cen = new Dictionary<int, Vector4>(); // komponendi tippude summa + arv
            for (int i = 0; i < nv; i++) { int r = F(i); Vector4 c; cen.TryGetValue(r, out c); cen[r] = c + new Vector4(Wv[i].x, Wv[i].y, Wv[i].z, 1); }
            var seg = new Dictionary<int, int>(); // komponent → lähim trepilõik
            foreach (var kv in cen)
            {
                var c = new Vector3(kv.Value.x, kv.Value.y, kv.Value.z) / kv.Value.w; int best = -1; float bl = 2.5f;
                for (int j = 0; j < SA.Count; j++)
                {
                    var a = SA[j]; var d = SB[j] - a; float L = new Vector2(d.x, d.z).magnitude; var u = new Vector3(d.x, 0, d.z) / L; var sd = new Vector3(-u.z, 0, u.x);
                    float f = Vector3.Dot(c - a, u) / L; if (f < -.2f || f > 1.2f) continue; float yl = a.y + d.y * Mathf.Clamp01(f); if (Mathf.Abs(c.y - yl) > 2.5f) continue;
                    float lat = Mathf.Abs(Vector3.Dot(c - a, sd)); if (lat < bl) { bl = lat; best = j; }
                }
                if (best >= 0) seg[kv.Key] = best;
            }
            var lo = new Dictionary<int, Vector4>(); var hi = new Dictionary<int, Vector4>(); // (u, lat, dy, y)
            for (int i = 0; i < nv; i++)
            {
                int r = F(i), j; if (!seg.TryGetValue(r, out j)) continue;
                var a = SA[j]; var d = SB[j] - a; float L = new Vector2(d.x, d.z).magnitude; var u = new Vector3(d.x, 0, d.z) / L; var sd = new Vector3(-u.z, 0, u.x);
                var p = Wv[i]; float fu = Vector3.Dot(p - a, u); var e = new Vector4(fu, Vector3.Dot(p - a, sd), p.y - (a.y + d.y * Mathf.Clamp01(fu / L)), p.y);
                Vector4 l0, h0; if (!lo.TryGetValue(r, out l0)) { lo[r] = e; hi[r] = e; } else { lo[r] = Vector4.Min(l0, e); hi.TryGetValue(r, out h0); hi[r] = Vector4.Max(h0, e); }
            }
            var kill = new HashSet<int>();
            foreach (var r in lo.Keys)
            {
                if (killF(lo[r], hi[r])) kill.Add(r);
            }
            if (kill.Count == 0) return 0; int nt0 = 0;
            for (int s = 0; s < sc; s++)
            {
                var nt = new List<int>(tr[s].Length);
                for (int i = 0; i + 2 < tr[s].Length; i += 3) if (!kill.Contains(F(tr[s][i]))) { nt.Add(tr[s][i]); nt.Add(tr[s][i + 1]); nt.Add(tr[s][i + 2]); } else nt0++;
                if (nt.Count != tr[s].Length) m.SetTriangles(nt, s);
            }
            return Mathf.Min(kill.Count, 9999) * 100000 + Mathf.Min(nt0, 99999);
        }
        /// ilu 56l: T33 ülemise astme kiviplaat (kaljuruumid_th_kiviplokk_17, 0,7 × 3,3 m, 62,10–62,35) ulatub alumiste astmete kohale – 61,47 astmelt
        /// oli ees 0,88 m sein ja kapsel tabas plaati. Plaat 0,25 m alla: pealis 62,10 = trepi w3 kõrgus (aste 0,31 m 61,79 astmelt). Lipp t33plaat.
        static int T33Plaat(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return 0;
            var m = mf.sharedMesh; var t = mr.transform; var v = new List<Vector3>(); m.GetVertices(v);
            float px = -35.03f, pz = -55.87f, ax = 2.6f, az = -2.03f, bx = .43f, bz = .55f, det = ax * bz - az * bx; int n = 0;
            for (int i = 0; i < v.Count; i++)
            {
                var w = t.TransformPoint(v[i]); if (w.y < 62.07f || w.y > 62.38f) continue;
                float dx = w.x - px, dz = w.z - pz, a = (dx * bz - dz * bx) / det, b = (ax * dz - az * dx) / det;
                if (a < -.01f || a > 1.01f || b < -.03f || b > 1.03f) continue;
                v[i] = t.InverseTransformPoint(w + Vector3.down * .25f); n++;
            }
            if (n > 0) { m.SetVertices(v); m.RecalculateBounds(); }
            return n;
        }
        static int T38Fix(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return 0;
            var m = mf.sharedMesh; var t = mr.transform;
            var v = new List<Vector3>(); m.GetVertices(v); var W = new Vector3[v.Count]; for (int i = 0; i < v.Count; i++) W[i] = t.TransformPoint(v[i]);
            float ax = 74.47f, az = -69.65f, ux = .915f, uz = .4034f;            // 1. haru alguspunkt ja suund (maailmas)
            System.Func<Vector3, float> U = p => (p.x - ax) * ux + (p.z - az) * uz, Wf = p => -(p.x - ax) * uz + (p.z - az) * ux;
            int sc = m.subMeshCount; var tr = new int[sc][]; var cs = new List<int>(); var cT = new List<int>(); // kandidaadid: (alamvõrk, kolmnurga algus)
            for (int s = 0; s < sc; s++)
            {
                tr[s] = m.GetTriangles(s);
                for (int i = 0; i + 2 < tr[s].Length; i += 3)
                {
                    var c = (W[tr[s][i]] + W[tr[s][i + 1]] + W[tr[s][i + 2]]) / 3; float cu = U(c), cw = Wf(c);
                    if (cu > 9f && cu < 10.4f && cw > -.5f && cw < 2.6f && c.y > 21f && c.y < 28.5f) { cs.Add(s); cT.Add(i); }
                }
            }
            if (cs.Count == 0) return 0;
            var par = new int[cs.Count]; for (int i = 0; i < par.Length; i++) par[i] = i;
            System.Func<int, int> F = null; F = a => { while (par[a] != a) { par[a] = par[par[a]]; a = par[a]; } return a; };
            var key = new Dictionary<Vector3Int, int>();
            for (int k = 0; k < cs.Count; k++)
                for (int j = 0; j < 3; j++)
                {
                    var p = W[tr[cs[k]][cT[k] + j]]; var q = new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000)); int o;
                    if (key.TryGetValue(q, out o)) par[F(k)] = F(o); else key[q] = k;
                }
            var lo = new Dictionary<int, Vector3>(); var hi = new Dictionary<int, Vector3>(); var cnt = new Dictionary<int, int>(); // komponendi kast (u, y, w)
            for (int k = 0; k < cs.Count; k++)
            {
                int r = F(k); for (int j = 0; j < 3; j++)
                {
                    var p = W[tr[cs[k]][cT[k] + j]]; var e = new Vector3(U(p), p.y, Wf(p));
                    if (!lo.ContainsKey(r)) { lo[r] = e; hi[r] = e; cnt[r] = 0; } else { lo[r] = Vector3.Min(lo[r], e); hi[r] = Vector3.Max(hi[r], e); }
                }
                cnt[r]++;
            }
            var kill = new HashSet<long>(); int nb = 0;
            foreach (var r in lo.Keys)
            {
                Vector3 a = lo[r], b = hi[r];
                if (b.x - a.x > .2f && a.x > 9.4f && b.x < 10f && a.z > .15f && b.z < 2.1f && b.y < 27.45f && a.y > 21.5f)
                {
                    nb++; for (int k = 0; k < cs.Count; k++) if (F(k) == r) kill.Add(((long)cs[k] << 32) | (uint)cT[k]);
                    Debug.Log("[K] T38: käsipuuplokk ära, ülaserv " + b.y.ToString("F2") + ", w " + a.z.ToString("F2") + "…" + b.z.ToString("F2") + ", kolmnurki " + cnt[r]);
                }
            }
            if (kill.Count == 0) return 0;
            for (int s = 0; s < sc; s++)
            {
                var nt = new List<int>(tr[s].Length);
                for (int i = 0; i + 2 < tr[s].Length; i += 3) if (!kill.Contains(((long)s << 32) | (uint)i)) { nt.Add(tr[s][i]); nt.Add(tr[s][i + 1]); nt.Add(tr[s][i + 2]); }
                if (nt.Count != tr[s].Length) m.SetTriangles(nt, s);
            }
            return nb * 1000 + kill.Count;
        }
        // ilu 39 (lipp trepirambid): igal trepil nähtamatu kaldtee astmete keskelt (Resources/Kodu2/rambid.json, offline skanner: astmete ahel alt üles,
        // astme esiserv y − ½ astet, tagaserv y + ½ astet; külgedel 0,3 m vaba – piirded jäävad kaldteest välja). Kaldteel on maapind = kaldtee
        // ja Walk() kontrollib ainult kapslit; trepi enda võrgud, müürid ja luuderohi kapslis ei loe (müüri kaljupind ulatus astmetele).
        readonly List<Vector3> rampT = new List<Vector3>(); readonly Dictionary<long, List<int>> rampG = new Dictionary<long, List<int>>();
        readonly HashSet<Collider> rampIgn = new HashSet<Collider>(); readonly Collider[] capBuf = new Collider[24]; bool rampOn;
        readonly List<int> rampS = new List<int>(); readonly Dictionary<int, HashSet<Collider>> rampX = new Dictionary<int, HashSet<Collider>>(); // ilu 40: trepi nr kolmnurgal + selle trepi lisaerandid (maja-/torninurk astme servas)
        static long RKey(int x, int z) { return ((long)x << 32) ^ (uint)z; }
        void Rambid()
        {
            if (Env.Hide("trepirambid")) return;
            var ta = Resources.Load<TextAsset>(RES + "rambid"); if (ta == null) { Debug.LogWarning("[K] rambid.json puudub"); return; }
            var J = Json.Parse(ta.text); var R = Json.L(J, "r"); if (R == null) return; int nT = 0;
            var xPre = new Dictionary<int, List<string>>();
            foreach (var o in R)
            {
                var f = Json.Fa(o, "t"); if (f == null) continue; int si = Json.I(o, "i");
                var xl = Json.L(o, "x"); if (xl != null) { var ls = new List<string>(); foreach (var xo in xl) if (xo is string) ls.Add((string)xo); xPre[si] = ls; }
                for (int i = 0; i + 8 < f.Length; i += 9)
                {
                    int k = rampT.Count / 3;
                    Vector3 a = new Vector3(f[i], f[i + 1], f[i + 2]), b = new Vector3(f[i + 3], f[i + 4], f[i + 5]), c = new Vector3(f[i + 6], f[i + 7], f[i + 8]);
                    rampT.Add(a); rampT.Add(b); rampT.Add(c); rampS.Add(si); nT++;
                    int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / 2), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / 2);
                    int z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / 2), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / 2);
                    for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { List<int> l; long key = RKey(x, z); if (!rampG.TryGetValue(key, out l)) rampG[key] = l = new List<int>(); l.Add(k); }
                }
            }
            var ign = Json.L(J, "ign"); var pre = new List<string>(); if (ign != null) foreach (var o in ign) pre.Add(o as string);
            foreach (var col in GetComponentsInChildren<Collider>(true))
            {
                foreach (var pf in pre) if (pf != null && col.name.StartsWith(pf)) { rampIgn.Add(col); break; }
                foreach (var kv in xPre) foreach (var pf in kv.Value) if (col.name.StartsWith(pf)) { HashSet<Collider> hs; if (!rampX.TryGetValue(kv.Key, out hs)) rampX[kv.Key] = hs = new HashSet<Collider>(); hs.Add(col); break; }
            }
            rampOn = nT > 0;
            Debug.Log("[K] trepirambid: " + R.Count + " treppi, kolmnurki " + nT + ", kapslis ei loe " + rampIgn.Count + " võrku");
            var B = Json.L(J, "b"); if (B != null) foreach (var o in B) { var l = o as List<object>; if (l != null && l.Count >= 2) Debug.Log("[K] trepp T" + (int)(double)l[0] + ": " + l[1]); }
        }
        /// kaldtee kõrgus punktis: kõrgeim kaldtee vahemikus p.y − 1,5 … p.y + 1,15 (sama aken mis Ground() kiirel)
        public bool RampY(Vector3 p, out float y) { int s; return RampY(p, out y, out s); }
        public bool RampY(Vector3 p, out float y, out int si)
        {
            y = -1e9f; si = -1; if (!rampOn) return false;
            List<int> l; if (!rampG.TryGetValue(RKey(Mathf.FloorToInt(p.x / 2), Mathf.FloorToInt(p.z / 2)), out l)) return false;
            float top = p.y + 1.15f, bot = p.y - 1.5f;
            foreach (int k in l)
            {
                Vector3 A = rampT[3 * k], B = rampT[3 * k + 1], C = rampT[3 * k + 2];
                float v0x = C.x - A.x, v0z = C.z - A.z, v1x = B.x - A.x, v1z = B.z - A.z, dd = v0x * v1z - v0z * v1x;
                if (Mathf.Abs(dd) < 1e-9f) continue;
                float u = ((p.x - A.x) * v1z - (p.z - A.z) * v1x) / dd, v = (v0x * (p.z - A.z) - v0z * (p.x - A.x)) / dd;
                if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                float h = A.y + u * (C.y - A.y) + v * (B.y - A.y);
                if (h <= top && h >= bot && h > y) { y = h; si = rampS[k]; }
            }
            return y > -1e8f;
        }
        bool RampBlocked(Vector3 p, int si = -1)
        {
            HashSet<Collider> xs = null; if (si >= 0) rampX.TryGetValue(si, out xs);
            int n = Physics.OverlapCapsuleNonAlloc(new Vector3(p.x, p.y + .82f, p.z), new Vector3(p.x, p.y + 1.4f, p.z), .25f, capBuf, NoTerrain, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!rampIgn.Contains(capBuf[i]) && (xs == null || !xs.Contains(capBuf[i]))) return true;
            return false;
        }
        // ilu 38 (lipp linnaahel): linnamäe treppide ülemised platsid lõppesid 2–6 m enne järgmist terrassi (vahel kalju) → kivisild platsilt terrassi servani.
        // Andmed Resources/Kodu2/linnaahel.json „sillad“: [Ax, Ay, Az, Bx, By, Bz, laius] (offline kõnniemulaator: A = platsi serv, B = terrassi serv).
        // Sild = trepi kivi (sama materjal, UV 0,455/m nagu GLB-s), 0,35 m paks, laius ≥ trepi laius, äärtes madal piire 0,5 m (kapsel algab 0,82 m – ei takista).
        void LinnaAhel()
        {
            if (Env.Hide("linnaahel")) return;
            var ta = Resources.Load<TextAsset>(RES + "linnaahel"); if (ta == null) { Debug.LogWarning("[K] linnaahel.json puudub"); return; }
            var S = Json.L(Json.Parse(ta.text), "sillad"); if (S == null) return;
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); int n = 0;
            foreach (var o in S)
            {
                var l = o as List<object>; if (l == null || l.Count < 7) continue;
                var f = new float[l.Count]; for (int i = 0; i < f.Length; i++) f[i] = (float)(double)l[i];
                Bridge(new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], f[5]), f[6], v, t, uv, nr); n++;
            }
            if (n == 0) return;
            var m = new Mesh { name = "linnaahel", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents();
            var go = new GameObject("linnaahel"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = stairStone != null ? stairStone : cobble; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = m;
            Debug.Log("[K] linnaahel: sildu " + n + (stairStone == null ? " (trepi kivi ei leitud – sillutis)" : ""));
        }
        static void Bridge(Vector3 A, Vector3 B, float w, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var u = B - A; u.y = 0; float L = u.magnitude; if (L < .01f) return; u /= L; var sd = new Vector3(-u.z, 0, u.x);
            const float ext = .6f, th = .35f, ph = .5f, pw = .22f; float h = w * .5f, ya = A.y + .02f, yb = B.y + .02f;
            Vector3 a = A - u * ext, b = B + u * ext;
            Block(new[] { a - sd * h, a + sd * h, b + sd * h, b - sd * h }, new[] { ya, ya, yb, yb }, th, v, t, uv, nr);
            Vector3 pa = A + u * .15f, pb = B - u * .15f;
            for (int sg = -1; sg <= 1; sg += 2)
            {
                Vector3 o0 = sd * (sg * (h - pw)), o1 = sd * (sg * h);
                Block(new[] { pa + o0, pa + o1, pb + o1, pb + o0 }, new[] { ya + ph, ya + ph, yb + ph, yb + ph }, ph, v, t, uv, nr);
            }
        }
        /// klots: 4 nurka (xz), ülemise pinna kõrgus nurkades, paksus alla; tahud väljapoole, tasased normaalid
        static void Block(Vector3[] c, float[] top, float th, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var Q = new Vector3[4]; var P = new Vector3[4]; var ctr = Vector3.zero;
            for (int i = 0; i < 4; i++) { Q[i] = new Vector3(c[i].x, top[i], c[i].z); P[i] = Q[i] - Vector3.up * th; ctr += Q[i] + P[i]; }
            ctr /= 8;
            Face(Q[0], Q[1], Q[2], Q[3], ctr, v, t, uv, nr); Face(P[0], P[1], P[2], P[3], ctr, v, t, uv, nr);
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Face(P[i], P[j], Q[j], Q[i], ctr, v, t, uv, nr); }
        }
        static void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 ctr, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, (a + b + c + d) * .25f - ctr) < 0) { var tmp = b; b = d; d = tmp; n = -n; }
            int k = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            var hz = new Vector3(-n.z, 0, n.x); if (hz.sqrMagnitude < 1e-4f) hz = Vector3.right; hz.Normalize();
            foreach (var p in new[] { a, b, c, d })
            {
                nr.Add(n);
                uv.Add(Mathf.Abs(n.y) > .5f ? new Vector2(p.x, p.z) * .455f : new Vector2(Vector3.Dot(p, hz), p.y) * .455f);
            }
            t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3);
        }
        // ---------- ilu 56w (O-247): lossi keerdtrepp – lääne trepiahela jalamilt (lossjalam, 118) kindluse ukseni (138) ----------
        // Koht (offline emulaator): kindluse jalamil ringterrassil ruumi pole (majad kalju ääres) – ainus vaba koht on lääne kanali ja aia ristumine (lossjalam).
        // Kaljumüür muur7 on seal ainult kest tasasel maal (kõrguskaart 118) → torni idapool läheb müüri sisse: müür lõigatakse 32-nurkse silindriga, torni tagasein täidab.
        // Keerdtrepp: 80 astet × 0,25 m, 950° (2,6 pööret), kõnnijoon r 1,55 m → 38°, laius 2,2 m (sammas r 0,45 … rinnatis r 2,62), kivirinnatis 1,05 m,
        // ülal platvorm sakmetega, väljapääs kindluse esisele (muur7 hari 138,1) → uks kardinamüüril (kaunistus, kinni; sisu hiljem). Lipp lossitorn.
        static readonly Vector3 LT_C = new Vector3(-11.4f, 118f, -22.2f);
        const float LT_R = 2.95f, LT_RI = 2.62f, LT_RC = .45f, LT_Y0 = 118f, LT_TOP = 138.1f, LT_A0 = -150f, LT_SPAN = 950f, LT_PH = 1.05f, LT_OPEN = 135f, LT_GAP = 25f; const int LT_N = 80;
        public Vector3[] LossiTee; public Vector3 LossiUks, LossiEes, LossiN; bool ltOn, lteeOn, ltsOn; readonly float[] ltH = new float[32];
        // ilu 56y (O-247, lipp lossitee): kivist kõnnitee torni väljapääsust (315°…359°) kindluse ukseni – muur7 harja ja kindluse vahel on pragu (robot: „serv“), kõnnitee katab selle;
        // laius 2,2 m, välisküljel (kalju pool) kivirinnatis 1 m (O-245 käsipuu), ukse ees laiem esik. Lipp tornisein: tagasein ka lõike servani (tumedad kiilud).
        const float LT_WALK = 138.2f; static readonly Vector2[] LT_WP = { new Vector2(-8.205f, -23.363f), new Vector2(-6.0f, -22.85f), new Vector2(-3.62f, -22.43f), new Vector2(.4f, -21.9f) };
        public bool TeeIn(Vector3 p)
        {
            if (!lteeOn || p.y < LT_TOP - 2 || p.y > LT_TOP + 4) return false; var q = new Vector2(p.x, p.z);
            for (int i = 0; i + 1 < LT_WP.Length; i++) { Vector2 a = LT_WP[i], b = LT_WP[i + 1], ab = b - a; float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude); if ((a + ab * u - q).sqrMagnitude < 1.7f * 1.7f) return true; }
            return false;
        }
        static float LtDl { get { return LT_SPAN / LT_N; } }
        static float LtY(float d) { float s = (LT_TOP - LT_Y0) / LT_N; return Mathf.Clamp(LT_Y0 + (d / LtDl + 1) * s, LT_Y0, LT_TOP); }
        static Vector3 LtP(float r, float d, float y) { float a = (LT_A0 - d) * Mathf.Deg2Rad; return new Vector3(LT_C.x + Mathf.Cos(a) * r, y, LT_C.z + Mathf.Sin(a) * r); }
        public bool TornIn(Vector3 p, float m) { if (!ltOn) return false; float dx = p.x - LT_C.x, dz = p.z - LT_C.z; return dx * dx + dz * dz < (LT_R + m) * (LT_R + m) && p.y > LT_Y0 - 3 && p.y < LT_TOP + 4; }
        /// tagaseina kõrgus 32-nurga tipus j (lõigatud müüri kõrgeim punkt r ≥ 2,3 m mõlemas naabersektoris)
        float LtHv(int j) { j = ((j % 32) + 32) % 32; return Mathf.Max(ltH[j], ltH[(j + 31) % 32]); }
        /// tagaseina kõrgus absoluutse nurga a (kraadid) juures
        float LtHa(float a) { float f = ((a % 360) + 360) % 360 / 11.25f; int j = Mathf.FloorToInt(f); float h0 = LtHv(j), h1 = LtHv(j + 1); if (h0 <= 0 && h1 <= 0) return 0; return Mathf.Lerp(Mathf.Max(h0, LT_Y0), Mathf.Max(h1, LT_Y0), f - j); }
        static List<List<LkX>> LtSub(List<LkX> poly, Vector3[] n, float[] c, out List<LkX> inner)
        {
            inner = null;
            for (int k = 0; k < n.Length; k++) { bool allOut = true; foreach (var x in poly) if (Vector3.Dot(n[k], x.w) - c[k] <= 1e-4f) { allOut = false; break; } if (allOut) return null; }
            var res = new List<List<LkX>>(); var rem = poly;
            for (int k = 0; k < n.Length; k++)
            {
                var o = LkClip(rem, n[k], c[k], false); if (o.Count >= 3) res.Add(o);
                rem = LkClip(rem, n[k], c[k], true); if (rem.Count < 3) { rem = null; break; }
            }
            inner = rem; return res;
        }
        /// kaljumüür (muur*) torni silindri sees ära – täpne lõige 32-nurga tahkudega (torni välissein on samas 32-nurgas)
        void TornLoige(GameObject go)
        {
            var n = new Vector3[34]; var c = new float[34]; float ap = LT_R * Mathf.Cos(Mathf.PI / 32);
            for (int k = 0; k < 32; k++) { float a = (k + .5f) * Mathf.PI / 16; n[k] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); c[k] = n[k].x * LT_C.x + n[k].z * LT_C.z + ap; }
            n[32] = Vector3.down; c[32] = -(LT_Y0 - 1.5f); n[33] = Vector3.up; c[33] = LT_TOP + .3f;
            var bb = new Bounds(new Vector3(LT_C.x, (LT_Y0 + LT_TOP) * .5f, LT_C.z), new Vector3(2 * LT_R + .4f, LT_TOP - LT_Y0 + 4, 2 * LT_R + .4f));
            int nM = 0, nC = 0; for (int k = 0; k < 32; k++) ltH[k] = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var ms = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>(); if (ms == null || mr == null || !ms.isReadable || !mf.name.StartsWith("muur") || !mr.bounds.Intersects(bb)) continue;
                var t = mf.transform; var pv = ms.vertices; var pn = ms.normals; var puv = ms.uv; var ptg = ms.tangents; var pc = ms.colors;
                bool hN = pn.Length == pv.Length, hU = puv.Length == pv.Length, hT = ptg.Length == pv.Length, hC = pc.Length == pv.Length;
                var wv = new Vector3[pv.Length]; for (int i = 0; i < pv.Length; i++) wv[i] = t.TransformPoint(pv[i]);
                var V2 = new List<Vector3>(pv); var N2 = hN ? new List<Vector3>(pn) : null; var U2 = hU ? new List<Vector2>(puv) : null; var T2 = hT ? new List<Vector4>(ptg) : null; var C2 = hC ? new List<Color>(pc) : null;
                var subs = new List<int>[ms.subMeshCount]; bool ch = false;
                for (int sm = 0; sm < ms.subMeshCount; sm++)
                {
                    var tri = ms.GetTriangles(sm); var o = new List<int>(tri.Length);
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        Vector3 p0 = wv[tri[i]], p1 = wv[tri[i + 1]], p2 = wv[tri[i + 2]]; var tb = new Bounds(p0, Vector3.zero); tb.Encapsulate(p1); tb.Encapsulate(p2);
                        List<List<LkX>> polys = null; List<LkX> inner = null;
                        if (ltsOn)
                        {   // ilu 56y (tornisein): müür torni ümber (r 2,9…3,6 m) – kest tõuseb lõikest väljapoole (11°…34°: 127 → 138) → tagasein selle kõrguseni, muidu kesta sisemus paistab lõike kohal tumeda kiiluna
                            var cc = (p0 + p1 + p2) / 3f;
                            foreach (var q in new[] { p0, p1, p2, (p0 + p1) * .5f, (p1 + p2) * .5f, (p2 + p0) * .5f, cc })
                            {
                                float dx = q.x - LT_C.x, dz = q.z - LT_C.z, r2 = dx * dx + dz * dz; if (r2 < 2.9f * 2.9f || r2 > 3.6f * 3.6f || q.y < LT_Y0 - 1 || q.y > LT_TOP + .5f) continue;
                                int bi = Mathf.FloorToInt((((Mathf.Atan2(dz, dx) * Mathf.Rad2Deg) % 360 + 360) % 360) / 11.25f) % 32; ltH[bi] = Mathf.Max(ltH[bi], Mathf.Min(q.y, LT_TOP));
                            }
                        }
                        if (tb.Intersects(bb))
                        {
                            var pl = new List<LkX>(3);
                            for (int j = 0; j < 3; j++) { int k = tri[i + j]; pl.Add(new LkX { p = pv[k], w = wv[k], n = hN ? pn[k] : Vector3.up, uv = hU ? puv[k] : Vector2.zero, tg = hT ? ptg[k] : Vector4.zero, c = hC ? pc[k] : Color.white }); }
                            polys = LtSub(pl, n, c, out inner);
                        }
                        if (polys == null) { o.Add(tri[i]); o.Add(tri[i + 1]); o.Add(tri[i + 2]); continue; }
                        ch = true; nC++;
                        if (inner != null) foreach (var x in inner)
                            {
                                float dx = x.w.x - LT_C.x, dz = x.w.z - LT_C.z; if (dx * dx + dz * dz < 2.3f * 2.3f) continue;
                                int bi = Mathf.FloorToInt((((Mathf.Atan2(dz, dx) * Mathf.Rad2Deg) % 360 + 360) % 360) / 11.25f) % 32; ltH[bi] = Mathf.Max(ltH[bi], Mathf.Min(x.w.y, LT_TOP));
                            }
                        foreach (var pg in polys)
                        {
                            int b0 = V2.Count;
                            foreach (var x in pg) { V2.Add(x.p); if (hN) N2.Add(x.n.normalized); if (hU) U2.Add(x.uv); if (hT) T2.Add(x.tg); if (hC) C2.Add(x.c); }
                            for (int k = 1; k + 1 < pg.Count; k++) { o.Add(b0); o.Add(b0 + k); o.Add(b0 + k + 1); }
                        }
                    }
                    subs[sm] = o;
                }
                if (!ch) continue;
                if (!Env.Hide("tornikaks"))
                {   // ilu 56z: kaljumüür on kest – lõige paljastab vastaskülje tagused tahud (tagakülg = läbipaistev) → torni ümber (r < 6 m) tahud kahepoolseks (tagurpidi koopia, normaal vastupidi)
                    int nDup = 0;
                    for (int sm = 0; sm < subs.Length; sm++)
                    {
                        var o = subs[sm]; int cnt = o.Count;
                        for (int i = 0; i + 2 < cnt; i += 3)
                        {
                            var cw = t.TransformPoint((V2[o[i]] + V2[o[i + 1]] + V2[o[i + 2]]) / 3f); float dx = cw.x - LT_C.x, dz = cw.z - LT_C.z;
                            if (dx * dx + dz * dz > 36f || cw.y < LT_Y0 - 2 || cw.y > LT_TOP + 1) continue;
                            int b0 = V2.Count;
                            for (int j = 2; j >= 0; j--) { int k = o[i + j]; V2.Add(V2[k]); if (hN) N2.Add(-N2[k]); if (hU) U2.Add(U2[k]); if (hT) { var tg = T2[k]; T2.Add(new Vector4(tg.x, tg.y, tg.z, -tg.w)); } if (hC) C2.Add(C2[k]); }
                            o.Add(b0); o.Add(b0 + 1); o.Add(b0 + 2); nDup++;
                        }
                    }
                    Debug.Log("[K] lossitorn: kaljumüüri kahepoolseid tahke " + nDup);
                }
                var m2 = new Mesh { name = ms.name + "_lt", indexFormat = IndexFormat.UInt32 }; m2.SetVertices(V2); if (hN) m2.SetNormals(N2); if (hU) m2.SetUVs(0, U2); if (hT) m2.SetTangents(T2); if (hC) m2.SetColors(C2);
                m2.subMeshCount = subs.Length; for (int sm = 0; sm < subs.Length; sm++) m2.SetTriangles(subs[sm], sm); m2.RecalculateBounds();
                mf.sharedMesh = m2; nM++;
            }
            var sb = new System.Text.StringBuilder(); for (int k = 0; k < 32; k++) if (ltH[k] > 0) sb.Append(k * 11.25f).Append('°').Append(' ').Append(ltH[k].ToString("F1")).Append(' ');
            Debug.Log("[K] lossitorn: kaljumüür lõigatud " + nM + " võrgus, kolmnurki " + nC + "; tagasein " + sb);
        }
        /// klots: 4 nurka (xz), ülemine ja alumine kõrgus igas nurgas
        static void Block2(Vector3[] c, float[] top, float[] bot, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var Q = new Vector3[4]; var P = new Vector3[4]; var ctr = Vector3.zero;
            for (int i = 0; i < 4; i++) { Q[i] = new Vector3(c[i].x, top[i], c[i].z); P[i] = new Vector3(c[i].x, Mathf.Min(bot[i], top[i] - .01f), c[i].z); ctr += Q[i] + P[i]; }
            ctr /= 8;
            Face(Q[0], Q[1], Q[2], Q[3], ctr, v, t, uv, nr); Face(P[0], P[1], P[2], P[3], ctr, v, t, uv, nr);
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Face(P[i], P[j], Q[j], Q[i], ctr, v, t, uv, nr); }
        }
        /// keerdtrepi kiil: raadiused r0…r1, nurgad d0…d1 (Δ kraadides), ülemine ja alumine kõrgus d0/d1 juures
        static void LtWedge(float r0, float r1, float d0, float d1, float t0, float t1, float b0, float b1, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            Block2(new[] { LtP(r0, d0, 0), LtP(r1, d0, 0), LtP(r1, d1, 0), LtP(r0, d1, 0) }, new[] { t0, t0, t1, t1 }, new[] { b0, b0, b1, b1 }, v, t, uv, nr);
        }
        /// orienteeritud kast (keskpunkt, teljed, poolmõõdud)
        static void LtBox(Vector3 o, Vector3 ax, Vector3 ay, Vector3 az, Vector3 h, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            Vector3 X = ax * h.x, Y = ay * h.y, Z = az * h.z;
            Vector3 a = o - X - Y - Z, b = o + X - Y - Z, c = o + X - Y + Z, d = o - X - Y + Z, e = o - X + Y - Z, f = o + X + Y - Z, g = o + X + Y + Z, k = o - X + Y + Z;
            Face(a, b, c, d, o, v, t, uv, nr); Face(e, f, g, k, o, v, t, uv, nr); Face(a, b, f, e, o, v, t, uv, nr); Face(d, c, g, k, o, v, t, uv, nr); Face(a, d, k, e, o, v, t, uv, nr); Face(b, c, g, f, o, v, t, uv, nr);
        }
        void LossiTorn()
        {
            if (!ltOn) return;
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>();
            float dl = LtDl, s = (LT_TOP - LT_Y0) / LT_N, rw0 = LT_RC - .02f, rw1 = LT_RI + .02f;
            for (int k = 0; k < LT_N; k++)
            {   // astmed: pealis tasane, all kattuvad (astmeline lae alune)
                float d0 = k * dl, d1 = (k + 1) * dl, y = LT_Y0 + (k + 1) * s, b = k == 0 ? LT_Y0 - .1f : y - .6f;
                LtWedge(rw0, rw1, d0, d1, y, y, b, b, v, t, uv, nr);
            }
            for (int k = 0; k < LT_N; k++)
            {   // rinnatis astmete välisserval (kaldu nagu kõnnijoon), tagaseina kohal ainult seina kohal olev osa
                float hg = lteeOn ? 19f : LT_GAP, d0 = k * dl, d1 = (k + 1) * dl; if (d0 >= LT_SPAN - hg) break; if (lteeOn) d1 = Mathf.Min(d1, LT_SPAN - hg); // ilu 56y: rinnatis kuni 359° (kõnnitee välisrinnatiseni)
                float a0 = LT_A0 - d0, a1 = LT_A0 - d1, t0 = LtY(d0) + LT_PH, t1 = LtY(d1) + LT_PH, b0 = Mathf.Max(LtY(d0) - .6f, LtHa(a0)), b1 = Mathf.Max(LtY(d1) - .6f, LtHa(a1));
                if (b0 >= t0 - .05f && b1 >= t1 - .05f) continue;
                LtWedge(LT_RI, LT_R, d0, d1, t0, t1, Mathf.Min(b0, t0 - .05f), Mathf.Min(b1, t1 - .05f), v, t, uv, nr);
            }
            int nW = 0;
            for (int k = 0; k < 32; k++)
            {   // tagasein (kaljumüüri lõike kohal): 32-nurga tahk täpselt lõike tahul
                float h0 = LtHv(k), h1 = LtHv(k + 1); if (Mathf.Max(h0, h1) <= LT_Y0 + .05f) continue;
                float a0 = k * 11.25f * Mathf.Deg2Rad, a1 = (k + 1) * 11.25f * Mathf.Deg2Rad;
                var cs = new[] { LT_C + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * LT_RI, LT_C + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * LT_R, LT_C + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * LT_R, LT_C + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * LT_RI };
                float y0 = Mathf.Max(h0, LT_Y0), y1 = Mathf.Max(h1, LT_Y0);
                Block2(cs, new[] { y0, y0, y1, y1 }, new[] { LT_Y0 - .3f, LT_Y0 - .3f, LT_Y0 - .3f, LT_Y0 - .3f }, v, t, uv, nr); nW++;
            }
            {   // keskne sammas + kivikübar
                const int S = 16; float yb = LT_Y0 - .2f, yt = LT_TOP + 1.2f; var axB = new Vector3(LT_C.x, yb, LT_C.z); var ctr = new Vector3(LT_C.x, (yb + yt) * .5f, LT_C.z); var apx = new Vector3(LT_C.x, yt + .55f, LT_C.z);
                for (int i = 0; i < S; i++)
                {
                    float a = i * Mathf.PI * 2 / S, b = (i + 1) * Mathf.PI * 2 / S; var ea = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * LT_RC; var eb = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * LT_RC;
                    Face(axB + ea, axB + eb, new Vector3(axB.x, yt, axB.z) + eb, new Vector3(axB.x, yt, axB.z) + ea, ctr, v, t, uv, nr);
                    var ca = ea * 1.35f; var cb = eb * 1.35f; var yt2 = new Vector3(axB.x, yt, axB.z);
                    Face(yt2 + ca, yt2 + cb, yt2 + cb + Vector3.up * .18f, yt2 + ca + Vector3.up * .18f, ctr, v, t, uv, nr);
                    Face(yt2 + ca, yt2 + cb, yt2 + eb * .01f, yt2 + ea * .01f, ctr + Vector3.up * 50, v, t, uv, nr);
                    Face(yt2 + ca + Vector3.up * .18f, yt2 + cb + Vector3.up * .18f, apx, apx, ctr, v, t, uv, nr);
                }
            }
            for (float d = LT_SPAN - 360; d < LT_SPAN - LT_OPEN - .01f; d += 5)
            {   // ülaplatvorm (avaus viimase 135° kohal – pea ei puutu) + sakmetega rinnatis (väljapääsu kohal mitte)
                float d1 = Mathf.Min(d + 5, LT_SPAN - LT_OPEN);
                LtWedge(rw0, rw1, d, d1, LT_TOP, LT_TOP, LT_TOP - .35f, LT_TOP - .35f, v, t, uv, nr);
                if (d < LT_SPAN - 360 + LT_GAP) { LtWedge(LT_RI, LT_R, d, d1, LT_TOP, LT_TOP, LT_TOP - .35f, LT_TOP - .35f, v, t, uv, nr); continue; }
                bool mer = Mathf.FloorToInt((d - (LT_SPAN - 360)) / 7.5f) % 2 == 0; float ty = LT_TOP + (mer ? 1.45f : .9f);
                LtWedge(LT_RI, LT_R, d, d1, ty, ty, LT_TOP - .35f, LT_TOP - .35f, v, t, uv, nr);
            }
            var m = new Mesh { name = "lossitorn", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents();
            var go = new GameObject("lossitorn"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = stairStone != null ? stairStone : cobble; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = m;
            // kõnnipind (nähtamatu kaldtee nagu GLB-treppidel): astmeninade joon r 0,5 … 2,57, viimane aste tasane
            int nT = 0; const int RS = 950;
            System.Action<Vector3, Vector3, Vector3> tri = (a, b, c) =>
            {
                int k = rampT.Count / 3; rampT.Add(a); rampT.Add(b); rampT.Add(c); rampS.Add(RS); nT++;
                int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / 2), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / 2);
                int z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / 2), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / 2);
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { List<int> l; long key = RKey(x, z); if (!rampG.TryGetValue(key, out l)) rampG[key] = l = new List<int>(); l.Add(k); }
            };
            for (float d = -dl; d < LT_SPAN - .01f; d += 3)
            {
                float d1 = Mathf.Min(d + 3, LT_SPAN); float y0 = LtY(d), y1 = LtY(d1);
                Vector3 a = LtP(.5f, d, y0), b = LtP(2.57f, d, y0), c = LtP(2.57f, d1, y1), e = LtP(.5f, d1, y1);
                tri(a, b, c); tri(a, c, e);
            }
            rampOn = true;
            // robot: tee kanalist torni, üles, välja kindluse esisele, ukse ette
            var L = new List<Vector3> { LtP(3.7f, -24, LT_Y0), LtP(1.7f, -12, LT_Y0) };
            for (float d = 0; d < LT_SPAN; d += 18) L.Add(LtP(1.55f, d, LtY(d)));
            L.Add(LtP(1.55f, LT_SPAN, LT_TOP));
            if (lteeOn) { L.Add(LtP(2.2f, 595, LT_TOP)); L.Add(LtP(3.6f, 595, LT_WALK)); } else L.Add(LtP(3.4f, LT_SPAN, LT_TOP));
            LossiUksEhita(L);
            if (lteeOn) LossiKonnitee(L);
            LossiTee = L.ToArray();
            Debug.Log("[K] lossitorn: keerdtrepp " + LT_N + " astet, " + LT_SPAN + "°, tagaseina tahke " + nW + ", kaldtee kolmnurki " + nT + "; uks " + LossiUks.ToString("F2") + ", ukse ees " + LossiEes.ToString("F2"));
        }
        /// lossi uks kardinamüüril (kaunistus, kinni): kivist kaarportaal, puidust kahepoolne uks, raudvööd ja rõngad, lävekivi
        void LossiUksEhita(List<Vector3> L)
        {
            Physics.SyncTransforms();
            float ux = -1.75f; RaycastHit h; Vector3 fp = new Vector3(ux, LT_TOP + 1.4f, -23.2f), nrm = Vector3.forward;
            foreach (var hit in Physics.RaycastAll(new Vector3(ux, LT_TOP + 1.4f, -17f), Vector3.back, 12f, NoFence, QueryTriggerInteraction.Ignore))
                if (hit.collider.name.StartsWith("kindlus") && (fp.z == -23.2f || hit.point.z > fp.z)) { fp = hit.point; nrm = hit.normal; }
            nrm.y = 0; if (nrm.sqrMagnitude < .1f || nrm.z < .3f) nrm = Vector3.forward; nrm.Normalize();
            var rt = Vector3.Cross(Vector3.up, nrm).normalized; var o = new Vector3(fp.x, lteeOn ? LT_WALK : LT_TOP, fp.z);
            LossiUks = o; LossiEes = o + nrm * 1.3f; LossiN = nrm;
            if (!lteeOn) { L.Add(new Vector3(-7.2f, LT_TOP, -23.0f)); L.Add(new Vector3(-4.2f, LT_TOP, -22.7f)); L.Add(LossiEes); }
            var v = new List<Vector3>(); var tS = new List<int>(); var tW = new List<int>(); var tI = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>();
            const float W = 1.2f, HR = 2.4f; // ava poollaius, sirge osa kõrgus (kaar r 1,2 peal → kokku 3,6 m)
            var up = Vector3.up;
            // piilarid ja kaare kiilkivid (eenduvad seinast 0,22 m)
            foreach (int sg in new[] { -1, 1 })
                for (int i = 0; i < 3; i++) LtBox(o + rt * sg * (W + .2f) + up * (i * HR / 3 + HR / 6) + nrm * .06f, rt, up, nrm, new Vector3(.2f + (i % 2) * .04f, HR / 6 - .01f, .17f), v, tS, uv, nr);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.PI * (i + .5f) / 9; var dir = rt * Mathf.Cos(a) + up * Mathf.Sin(a); var tg = rt * -Mathf.Sin(a) + up * Mathf.Cos(a);
                LtBox(o + up * HR + dir * (W + .2f) + nrm * .06f, tg, dir, nrm, new Vector3(Mathf.PI * (W + .2f) / 18 - .015f, i == 4 ? .26f : .2f, .17f), v, tS, uv, nr);
            }
            LtBox(o + nrm * .35f + up * -.04f, rt, up, nrm, new Vector3(W + .55f, .1f, .38f), v, tS, uv, nr); // lävekivi
            // puituks: lauad (sirge osa + kaar astmetena), keskel vuuk
            for (int i = 0; i < 8; i++)
            {
                float x0 = -W + i * W / 4 + .012f, x1 = -W + (i + 1) * W / 4 - .012f, xm = (x0 + x1) * .5f;
                float top = HR + Mathf.Sqrt(Mathf.Max(0, W * W - xm * xm)) - .02f;
                LtBox(o + rt * xm + up * (top * .5f) + nrm * .03f, rt, up, nrm, new Vector3((x1 - x0) * .5f, top * .5f, .06f), v, tW, uv, nr);
            }
            foreach (float yb in new[] { .55f, HR - .35f })
                foreach (int sg in new[] { -1, 1 }) LtBox(o + rt * sg * W * .5f + up * yb + nrm * .1f, rt, up, nrm, new Vector3(W * .5f - .05f, .055f, .02f), v, tI, uv, nr); // raudvööd
            foreach (int sg in new[] { -1, 1 })
            {   // rõngad (kast-rõngas) + naastud
                var rc = o + rt * sg * .28f + up * 1.25f + nrm * .13f;
                LtBox(rc + up * .1f, rt, up, nrm, new Vector3(.11f, .02f, .02f), v, tI, uv, nr); LtBox(rc - up * .1f, rt, up, nrm, new Vector3(.11f, .02f, .02f), v, tI, uv, nr);
                LtBox(rc + rt * .1f, rt, up, nrm, new Vector3(.02f, .1f, .02f), v, tI, uv, nr); LtBox(rc - rt * .1f, rt, up, nrm, new Vector3(.02f, .1f, .02f), v, tI, uv, nr);
            }
            var m = new Mesh { name = "lossiuks", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv);
            m.subMeshCount = 3; m.SetTriangles(tS, 0); m.SetTriangles(tW, 1); m.SetTriangles(tI, 2); m.RecalculateBounds(); m.RecalculateTangents();
            var go = new GameObject("lossiuks"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { stairStone != null ? stairStone : cobble, Mats.Lit(U.Hex("#6e4527"), .22f), Mats.Lit(U.Hex("#2b2927"), .4f) };
            mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
        }
        /// ilu 56z (lipp aknaraam): kindluse aknad (v233 – õhuke kast seinal) said kivist raami ja aknalaua (robot: „mustad ristkülikud ilma raamita, teravad servad“)
        readonly List<Vector3[]> aknad = new List<Vector3[]>(); // [kese, laiuse telg, sügavuse telg, (poollaius, poolkõrgus, poolsügavus)]
        void AknaKogu(MeshRenderer mr, int sm)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || sm >= mf.sharedMesh.subMeshCount) return;
            var ms = mf.sharedMesh; var tri = ms.GetTriangles(sm); var vv = ms.vertices; var tr = mr.transform;
            var key = new Dictionary<Vector3Int, int>(); var par = new List<int>(); var pos = new List<Vector3>(); var vid = new int[tri.Length];
            System.Func<int, int> F = null; F = x => { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; };
            for (int i = 0; i < tri.Length; i++)
            {
                var w = tr.TransformPoint(vv[tri[i]]); var kq = new Vector3Int(Mathf.RoundToInt(w.x * 200), Mathf.RoundToInt(w.y * 200), Mathf.RoundToInt(w.z * 200)); int id;
                if (!key.TryGetValue(kq, out id)) { id = pos.Count; key[kq] = id; pos.Add(w); par.Add(id); }
                vid[i] = id;
            }
            for (int i = 0; i + 2 < tri.Length; i += 3) { int a0 = F(vid[i]); par[F(vid[i + 1])] = a0; par[F(vid[i + 2])] = a0; }
            var grp = new Dictionary<int, List<Vector3>>(); for (int i = 0; i < pos.Count; i++) { int r = F(i); List<Vector3> l; if (!grp.TryGetValue(r, out l)) grp[r] = l = new List<Vector3>(); l.Add(pos[i]); }
            foreach (var g in grp.Values)
            {
                if (g.Count < 4) continue; var c = Vector3.zero; foreach (var q in g) c += q; c /= g.Count;
                float y0 = 1e9f, y1 = -1e9f; foreach (var q in g) { y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y); }
                Vector3 ax = Vector3.right; float best = -1; // horisontaalne pikem ulatus = laius, risti = sügavus (seina normaal)
                for (int a = 0; a < 36; a++) { var d = new Vector3(Mathf.Cos(a * Mathf.PI / 36), 0, Mathf.Sin(a * Mathf.PI / 36)); float lo = 1e9f, hi = -1e9f; foreach (var q in g) { float p = Vector3.Dot(q - c, d); lo = Mathf.Min(lo, p); hi = Mathf.Max(hi, p); } if (hi - lo > best) { best = hi - lo; ax = d; } }
                var az = new Vector3(-ax.z, 0, ax.x); float zl = 1e9f, zh = -1e9f; foreach (var q in g) { float p = Vector3.Dot(q - c, az); zl = Mathf.Min(zl, p); zh = Mathf.Max(zh, p); }
                float hw = best * .5f, hh = (y1 - y0) * .5f, hd = Mathf.Max(.04f, (zh - zl) * .5f);
                if (hw < .15f || hw > 2f || hh < .2f || hh > 3f) continue;
                aknad.Add(new[] { new Vector3(c.x, (y0 + y1) * .5f, c.z), ax, az, new Vector3(hw, hh, hd) });
            }
        }
        /// ilu 56z/57 (lipp aknaraam): kindluse aknad (v233 – õhuke kast seinal) said kivist raami ja aknalaua (robot: „mustad ristkülikud ilma raamita, teravad servad“)
        void LossiAknad()
        {
            if (aknad.Count == 0) return;
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>();
            const float FW = .13f, FD = .1f;
            foreach (var a in aknad)
            {   // kaks külgkivi, sillus, laiem aknalaud (ulatuvad kasti mõlemale poole – sein on ühel pool)
                Vector3 o = a[0], ax = a[1], az = a[2]; float hw = a[3].x, hh = a[3].y, hd = a[3].z;
                LtBox(o + ax * (hw + FW * .5f), ax, Vector3.up, az, new Vector3(FW * .5f, hh + FW, hd + FD), v, t, uv, nr);
                LtBox(o - ax * (hw + FW * .5f), ax, Vector3.up, az, new Vector3(FW * .5f, hh + FW, hd + FD), v, t, uv, nr);
                LtBox(o + Vector3.up * (hh + FW * .5f), ax, Vector3.up, az, new Vector3(hw + FW, FW * .5f, hd + FD), v, t, uv, nr);
                LtBox(o - Vector3.up * (hh + FW * .6f), ax, Vector3.up, az, new Vector3(hw + FW * 1.6f, FW * .6f, hd + FD * 1.8f), v, t, uv, nr);
            }
            var m = new Mesh { name = "lossiaknad", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents();
            var go = new GameObject("lossiaknad"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var r2 = go.AddComponent<MeshRenderer>(); r2.sharedMaterial = stairStone != null ? stairStone : cobble; r2.shadowCastingMode = ShadowCastingMode.On; r2.receiveShadows = true;
            Debug.Log("[K] lossiaknad: " + aknad.Count + " akent said kivist raami"); aknad.Clear();
        }
        /// ilu 56y: kivist kõnnitee torni väljapääsust ukseni (2,2 m, välisküljel rinnatis 1 m), ukse ees esik; põrkekehaga
        void LossiKonnitee(List<Vector3> L)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>();
            const float TOP = LT_WALK, BOT = LT_WALK - 1.3f, HW = 1.1f, HIN = 1.5f, PT = .3f, PH = 1.0f;
            for (float d = 571; d < 612 - .01f; d += 4)
            {   // ühendus torni platvormilt (väljapääs 315…359°) kõnniteele
                float d1 = Mathf.Min(d + 4, 612); LtWedge(LT_R - .05f, 3.6f, d, d1, TOP, TOP, BOT, BOT, v, t, uv, nr);
            }
            var o = LossiUks; var nrm = LossiN; var rt = Vector3.Cross(Vector3.up, nrm).normalized;
            Vector3 q2 = o - rt * 1.7f + nrm * 1.15f;
            var P = new[] { LtP(3.4f, LT_SPAN, TOP), new Vector3(-6.0f, TOP, -22.85f), new Vector3(q2.x, TOP, q2.z) };
            int n = P.Length; var so = new Vector3[n]; // välisnormaal (kalju pool, +z) iga punkti juures, nurkades poolitaja
            for (int i = 0; i < n; i++)
            {
                Vector3 a = (i > 0 ? P[i] - P[i - 1] : P[1] - P[0]).normalized, b = (i + 1 < n ? P[i + 1] - P[i] : P[i] - P[i - 1]).normalized;
                Vector3 pa = new Vector3(-a.z, 0, a.x), pb = new Vector3(-b.z, 0, b.x); if (pa.z < 0) { pa = -pa; pb = -pb; }
                var m = (pa + pb).normalized; so[i] = m / Mathf.Max(.5f, Vector3.Dot(m, pa));
            }
            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 a = P[i], b = P[i + 1];
                Block2(new[] { a - so[i] * HIN, a + so[i] * HW, b + so[i + 1] * HW, b - so[i + 1] * HIN }, new[] { TOP, TOP, TOP, TOP }, new[] { BOT, BOT, BOT, BOT }, v, t, uv, nr);
                Block2(new[] { a + so[i] * (HW - PT), a + so[i] * HW, b + so[i + 1] * HW, b + so[i + 1] * (HW - PT) }, new[] { TOP + PH, TOP + PH, TOP + PH, TOP + PH }, new[] { TOP - .05f, TOP - .05f, TOP - .05f, TOP - .05f }, v, t, uv, nr);
                Block2(new[] { a + so[i] * (HW - PT - .05f), a + so[i] * (HW + .05f), b + so[i + 1] * (HW + .05f), b + so[i + 1] * (HW - PT - .05f) }, new[] { TOP + PH + .1f, TOP + PH + .1f, TOP + PH + .1f, TOP + PH + .1f }, new[] { TOP + PH, TOP + PH, TOP + PH, TOP + PH }, v, t, uv, nr); // kaanekivi
            }
            {   // esik ukse ees (lävest 2,3 m välja, uksest 1,7 m lääne ja 2,6 m ida poole)
                Vector3 a = new Vector3(o.x, TOP, o.z);
                Block2(new[] { a - rt * 1.7f - nrm * .35f, a - rt * 1.7f + nrm * 2.3f, a + rt * 2.6f + nrm * 2.3f, a + rt * 2.6f - nrm * .35f }, new[] { TOP, TOP, TOP, TOP }, new[] { BOT, BOT, BOT, BOT }, v, t, uv, nr);
            }
            var ms = new Mesh { name = "lossitee", indexFormat = IndexFormat.UInt32 };
            ms.SetVertices(v); ms.SetNormals(nr); ms.SetUVs(0, uv); ms.SetTriangles(t, 0); ms.RecalculateBounds(); ms.RecalculateTangents();
            var go = new GameObject("lossitee"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = ms;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = stairStone != null ? stairStone : cobble; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = ms;
            L.Add(P[1]); L.Add(new Vector3(q2.x, TOP, q2.z)); L.Add(LossiEes);
            Debug.Log("[K] lossitee: kõnnitee " + P[0].ToString("F2") + " → " + q2.ToString("F2") + ", esik ukse ees, rinnatis " + PH + " m");
        }
        static void Widen(Mesh m, float f)
        {
            var v = m.vertices; var c = m.bounds.center;
            for (int i = 0; i < v.Length; i++) { v[i].x = c.x + (v[i].x - c.x) * f; v[i].z = c.z + (v[i].z - c.z) * f; }
            m.vertices = v; m.RecalculateBounds();
        }
        /// kosed on GLB-s kahepoolsed (doubleSided), meie vahu materjal ühepoolne → normaalid saare poole = väljast nähtamatu.
        /// Lisame tagurpidi koopia (pööratud normaalid), siis paistab juga mõlemalt poolt õigesti valgustatuna.
        static void TwoSide(Mesh m)
        {
            var v = m.vertices; var nr = m.normals; var uv = m.uv; var cl = m.colors; int n = v.Length;
            var v2 = new Vector3[n * 2]; var n2 = new Vector3[n * 2]; var u2 = uv.Length == n ? new Vector2[n * 2] : null; var c2 = cl.Length == n ? new Color[n * 2] : null;
            for (int i = 0; i < n; i++)
            {
                v2[i] = v2[i + n] = v[i];
                var q = nr.Length == n ? nr[i] : Vector3.up;
                n2[i] = q; n2[i + n] = -q;
                if (u2 != null) u2[i] = u2[i + n] = uv[i];
                if (c2 != null) c2[i] = c2[i + n] = cl[i];
            }
            var subs = new List<int[]>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s); var t2 = new int[t.Length * 2];
                for (int i = 0; i < t.Length; i += 3)
                {
                    t2[i] = t[i]; t2[i + 1] = t[i + 1]; t2[i + 2] = t[i + 2];
                    t2[t.Length + i] = t[i] + n; t2[t.Length + i + 1] = t[i + 2] + n; t2[t.Length + i + 2] = t[i + 1] + n;
                }
                subs.Add(t2);
            }
            m.indexFormat = IndexFormat.UInt32; m.vertices = v2; m.normals = n2;
            if (u2 != null) m.uv = u2;
            if (c2 != null) m.colors = c2;
            for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s);
            m.RecalculateBounds();
        }
        /// maailma y alla y0: y0 + (y − y0)·f (mesh võib olla teisendatud sõlme all)
        /// ilu 31: vee UV0 = (x, z) saare ulatuses 0–1 → põhitekstuur = kaldavärv; kolmnurgad maskiks
        float wuvMs; // ilu 32: aeg kokku
        void WaterUV(Mesh m, Transform t)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var v = m.vertices; var uv = new Vector2[v.Length]; var w = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) { w[i] = t.TransformPoint(v[i]); uv[i] = new Vector2((w[i].x - nurk.x) / L, (w[i].z - nurk.z) / L); }
            m.uv = uv; var tr = m.triangles; for (int i = 0; i < tr.Length; i++) wTris.Add(w[tr[i]]); wuvMs += sw.ElapsedMilliseconds;
        }
        /// ilu 31: kaldavärv kauguse järgi kaldast (1 m/px): kaldal valkjas madalik → hele türkiis → keskel sinakas sügav; varjutaja interpoleerib (pole kolmnurgamustrit)
        void ShoreTex()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); const int S = WS; float cs = L / S; wMask = new byte[S * S];
            for (int t = 0; t + 2 < wTris.Count; t += 3)
            {
                Vector2 A = new Vector2((wTris[t].x - nurk.x) / cs, (wTris[t].z - nurk.z) / cs), B = new Vector2((wTris[t + 1].x - nurk.x) / cs, (wTris[t + 1].z - nurk.z) / cs), C = new Vector2((wTris[t + 2].x - nurk.x) / cs, (wTris[t + 2].z - nurk.z) / cs);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, Mathf.Min(B.x, C.x)))), x1 = Mathf.Min(S - 1, Mathf.CeilToInt(Mathf.Max(A.x, Mathf.Max(B.x, C.x))));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, Mathf.Min(B.y, C.y)))), y1 = Mathf.Min(S - 1, Mathf.CeilToInt(Mathf.Max(A.y, Mathf.Max(B.y, C.y))));
                float d = (B.y - C.y) * (A.x - C.x) + (C.x - B.x) * (A.y - C.y); if (Mathf.Abs(d) < 1e-6f) continue;
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    {
                        float px = x + .5f, py = y + .5f, l1 = ((B.y - C.y) * (px - C.x) + (C.x - B.x) * (py - C.y)) / d, l2 = ((C.y - A.y) * (px - C.x) + (A.x - C.x) * (py - C.y)) / d;
                        if (l1 >= -.02f && l2 >= -.02f && l1 + l2 <= 1.02f) wMask[y * S + x] = 1;
                    }
            }
            var dist = new float[S * S]; const float BIG = 1e5f, D1 = 1, D2 = 1.4142f;
            for (int i = 0; i < dist.Length; i++) dist[i] = wMask[i] == 1 ? BIG : 0;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    int i = y * S + x; float d = dist[i]; if (d == 0) continue;
                    if (x > 0) d = Mathf.Min(d, dist[i - 1] + D1); if (y > 0) d = Mathf.Min(d, dist[i - S] + D1);
                    if (x > 0 && y > 0) d = Mathf.Min(d, dist[i - S - 1] + D2); if (x < S - 1 && y > 0) d = Mathf.Min(d, dist[i - S + 1] + D2); dist[i] = d;
                }
            for (int y = S - 1; y >= 0; y--) for (int x = S - 1; x >= 0; x--)
                {
                    int i = y * S + x; float d = dist[i]; if (d == 0) continue;
                    if (x < S - 1) d = Mathf.Min(d, dist[i + 1] + D1); if (y < S - 1) d = Mathf.Min(d, dist[i + S] + D1);
                    if (x < S - 1 && y < S - 1) d = Mathf.Min(d, dist[i + S + 1] + D2); if (x > 0 && y < S - 1) d = Mathf.Min(d, dist[i + S - 1] + D2); dist[i] = d;
                }
            Color pale = new Color(.88f, .91f, 1f, .72f), lite = new Color(.54f, .82f, .99f, .78f), deep = new Color(.41f, .74f, .97f, .82f); // ilu 34: sinisem (B +8 %, G −6 %; Gemini: sinine > roheline ~12 %) // ilu 33: veel heledam // ilu 32: kaugelt hele türkiis (Lit tumendab ~15 %), keskel ~15 % tumedam kui kallas
            var px2 = new Color32[S * S];
            for (int i = 0; i < px2.Length; i++)
            {
                float d = dist[i] * cs + (U.Hash(i % S, i / S, 931) - .5f) * .5f; // m; väike müra → kaldajoon pole sirge
                px2[i] = d < 2.6f ? Color.Lerp(pale, lite, Mathf.SmoothStep(.4f, 2.6f, d)) : Color.Lerp(lite, deep, Mathf.SmoothStep(2.6f, 9f, d));
            }
            var tx = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "kaldavarv" };
            tx.SetPixels32(px2); tx.Apply(true, true); water.SetTexture("_BaseMap", tx); water.SetTextureScale("_BaseMap", Vector2.one); water.SetTextureOffset("_BaseMap", Vector2.zero);
            if (!Env.Hide("veeemiss") && water.IsKeywordEnabled("_EMISSION")) { water.SetTexture("_EmissionMap", tx); water.SetColor("_EmissionColor", new Color(.26f, .26f, .28f)); water.SetFloat("_Smoothness", .65f); } // ilu 35: kaugelt ~20 % heledam (Lit + taevapeegeldus tumendas), siledus .8 → .65
            Debug.Log("[K] vee emissioon: " + (water.IsKeywordEnabled("_EMISSION") ? "on" : "mallis puudub (käivita Klotsisaar → Seadista)"));
            Debug.Log("[K] kaldavärv: " + wTris.Count / 3 + " kolmnurka, " + sw.ElapsedMilliseconds + " ms; aeg: vee UV kokku " + wuvMs + " ms"); wTris.Clear(); wTris.TrimExcess();
        }
        /// ilu 31: pilliroo tutid kaldale (maa ruut, mille naaber on vesi), ~22 %; mitte teele/sillale ega järsule
        int Reeds(Dictionary<string, List<int>> cache)
        {
            if (wMask == null || Env.Hide("kallasliiv")) return 0; const int S = WS; float cs = L / S; int n = 0;
            for (int y = 1; y < S - 1; y++) for (int x = 1; x < S - 1; x++)
                {
                    int i = y * S + x; if (wMask[i] == 1) continue; if (wMask[i - 1] + wMask[i + 1] + wMask[i - S] + wMask[i + S] == 0) continue;
                    if (U.Hash(x, y, 932) > .07f) continue; // ilu 32: vähem kohti, aga tihedad kimbud 3–5 tutti
                    var c0 = new Vector3(nurk.x + (x + .5f) * cs, 0, nurk.z + (y + .5f) * cs); int nk = 3 + (int)(U.Hash(x, y, 937) * 2.99f);
                    for (int k = 0; k < nk; k++)
                    {
                        float a = k * 2.4f + U.Hash(x, y, 938) * 6.28f, rr = k == 0 ? 0 : .25f + U.Hash(x * 7 + k, y, 933) * .4f; var p = c0 + new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                        var a2 = Area(alad2, p.x, p.z); if (a2.r > .1f || Hole(p)) continue; p.y = M.GroundY(p); if (M.Slope(p) > 30) continue;
                        float sc = .85f + U.Hash(x * 7 + k, y, 935) * .5f;
                        if (Put("Grass_Wispy_Tall" + TERR, p, Quaternion.Euler(0, U.Hash(x * 7 + k, y, 936) * 360, 0), new Vector3(sc, sc * 1.8f, sc), cache)) n++;
                    }
                }
            Debug.Log("[K] kalda tutid: " + n); return n;
        }
        /// ilu 28: madalik – vee piirservade äärde poolläbipaistev hele riba (sissepoole ≤4,5 m, kitsas oja ≤ pool laiust), alfa kahaneb kaldast
        void ShoreRibbon(Mesh m, Transform t)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); var v = m.vertices; var tri = m.triangles; int n = v.Length; if (n == 0 || tri.Length == 0) return;
            var wi = new int[n]; var wp = new List<Vector3>(); var key = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < n; i++) { var p = t.TransformPoint(v[i]); var k = new Vector3Int(Mathf.RoundToInt(p.x * 20), Mathf.RoundToInt(p.y * 20), Mathf.RoundToInt(p.z * 20)); if (!key.TryGetValue(k, out int j)) { j = wp.Count; key[k] = j; wp.Add(p); } wi[i] = j; }
            var ed = new Dictionary<long, int>(tri.Length);
            for (int q = 0; q < tri.Length; q += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = wi[tri[q + e]], b = wi[tri[q + (e + 1) % 3]], c = wi[tri[q + (e + 2) % 3]]; if (a == b) continue;
                    long k = a < b ? (long)a * 4000000 + b : (long)b * 4000000 + a; ed[k] = ed.ContainsKey(k) ? -1 : c;
                }
            var nr = new Dictionary<int, Vector2>(); var be = new List<Vector2Int>();
            foreach (var kv in ed)
            {
                if (kv.Value < 0) continue; int a = (int)(kv.Key / 4000000), b = (int)(kv.Key % 4000000); var A = wp[a]; var B = wp[b]; var C = wp[kv.Value];
                var dv = new Vector2(B.x - A.x, B.z - A.z); var pn = new Vector2(-dv.y, dv.x).normalized; if (Vector2.Dot(pn, new Vector2(C.x - A.x, C.z - A.z)) < 0) pn = -pn;
                nr.TryGetValue(a, out var na); nr[a] = na + pn; nr.TryGetValue(b, out var nb); nr[b] = nb + pn; be.Add(new Vector2Int(a, b));
            }
            if (be.Count == 0) return;
            var grid = new Dictionary<long, List<int>>(); System.Func<float, float, long> gk = (x, z) => (long)Mathf.FloorToInt(x / 6) * 100000 + Mathf.FloorToInt(z / 6);
            foreach (var kv in nr) { long k = gk(wp[kv.Key].x, wp[kv.Key].z); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(kv.Key); }
            var ov = new List<Vector3>(); var ouv = new List<Vector2>(); var oi = new Dictionary<int, int>();
            foreach (var kv in nr)
            {
                var P = wp[kv.Key]; var d = kv.Value.sqrMagnitude > 1e-6f ? kv.Value.normalized : Vector2.zero; float wd = 9f; // laius: vastaskalda kaugus (normaal vastupidi) / 2
                int gx = Mathf.FloorToInt(P.x / 6), gz = Mathf.FloorToInt(P.z / 6);
                for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++)
                        if (grid.TryGetValue((long)(gx + dx) * 100000 + gz + dz, out var l)) foreach (int o in l)
                            {
                                if (o == kv.Key) continue; var Q = wp[o]; var dq = new Vector2(Q.x - P.x, Q.z - P.z); float L = dq.magnitude; if (L < .3f || L > 12) continue;
                                if (Vector2.Dot(d, nr[o].normalized) < -.3f && Vector2.Dot(dq / L, d) > .5f) wd = Mathf.Min(wd, L * .5f);
                            }
                oi[kv.Key] = ov.Count; ov.Add(P + Vector3.up * .05f); ouv.Add(new Vector2(.5f, 0)); ov.Add(P + new Vector3(d.x, 0, d.y) * wd + Vector3.up * .05f); ouv.Add(new Vector2(.5f, 1));
            }
            var ot = new List<int>(be.Count * 6);
            foreach (var e in be)
            {
                int a = oi[e.x], b = oi[e.y]; var cr = Vector3.Cross(ov[b] - ov[a], ov[a + 1] - ov[a]);
                if (cr.y >= 0) ot.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 }); else ot.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
            var mm = new Mesh { name = "madalik", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mm.SetVertices(ov); mm.SetUVs(0, ouv); mm.SetTriangles(ot, 0); mm.RecalculateNormals(); mm.RecalculateBounds();
            var g2 = new GameObject("madalik"); g2.transform.SetParent(t.parent, false); g2.AddComponent<MeshFilter>().sharedMesh = mm;
            var r2 = g2.AddComponent<MeshRenderer>(); r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r2.receiveShadows = false;
            const int TH = 64; var tp = new Color32[4 * TH];
            for (int y = 0; y < TH; y++)
            {   // ilu 29: 0–45 % valkjas madalik, edasi hele türkiis (.30/.68/.80) → 0 keskel (sügavuse gradient)
                float f = y / (TH - 1f); Color sh = new Color(.86f, .96f, .94f, .6f), tq = new Color(.36f, .72f, .84f, .42f);
                var cc = f < .45f ? Color.Lerp(sh, tq, Mathf.SmoothStep(0, 1, f / .45f)) : new Color(tq.r, tq.g, tq.b, tq.a * Mathf.Pow(1 - (f - .45f) / .55f, 1.3f));
                for (int x = 0; x < 4; x++) tp[y * 4 + x] = cc;
            }
            var tx = new Texture2D(4, TH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "madalik" }; tx.SetPixels32(tp); tx.Apply(false, true);
            var mt = Mats.Glass(Color.white); mt.SetTexture("_BaseMap", tx); mt.SetFloat("_Smoothness", .9f); mt.renderQueue = water.renderQueue + 1; mt.name = "madalik"; r2.sharedMaterial = mt;
            Debug.Log("[K] madalik: 1 võrk, " + be.Count + " servalõiku, " + ot.Count / 3 + " kolmnurka, vari väljas, ZWrite " + (mt.HasProperty("_ZWrite") ? mt.GetFloat("_ZWrite").ToString() : "?") + ", " + sw.ElapsedMilliseconds + " ms");
        }
        /// ilu 27–28: saare külg (Gemini): servamüüri all esmalt ~18 m peaaegu püstine sein, siis kitseneb; 9 m kihid väikese eendiga, püstised basaldisambad + paar suurt rünkat; UV v = kiht → kihitekstuur
        static void IslandSide(Mesh m, Transform t)
        {
            var v = m.vertices; int n = v.Length; if (n == 0) return; var w = new Vector3[n]; float ymin = 1e9f; Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            for (int i = 0; i < n; i++) { w[i] = t.TransformPoint(v[i]); ymin = Mathf.Min(ymin, w[i].y); lo = Vector3.Min(lo, w[i]); hi = Vector3.Max(hi, w[i]); }
            var cen = (lo + hi) * .5f; const float TOP = -26, LH = 9; const int NB = 180; var uv = new Vector2[n];
            var rb = new float[NB]; // servamüüri raadius suuna kaupa (pohi tipud servamüüri kõrgusel)
            for (int i = 0; i < n; i++) if (w[i].y > TOP - 4 && w[i].y < -4) { float a = Mathf.Atan2(w[i].z - cen.z, w[i].x - cen.x); int k = ((int)((a + Mathf.PI) / (2 * Mathf.PI) * NB) % NB + NB) % NB; rb[k] = Mathf.Max(rb[k], new Vector2(w[i].x - cen.x, w[i].z - cen.z).magnitude); }
            for (int it = 0; it < NB; it++) for (int k = 0; k < NB; k++) if (rb[k] <= 0) { float l = rb[(k + NB - 1) % NB], r2 = rb[(k + 1) % NB]; rb[k] = Mathf.Max(l, r2); } // tühjad suunad naabritest
            var rs = new float[NB]; for (int k = 0; k < NB; k++) rs[k] = (rb[(k + NB - 1) % NB] + rb[k] * 2 + rb[(k + 1) % NB]) * .25f;
            for (int i = 0; i < n; i++)
            {
                var p = w[i]; var d = new Vector2(p.x - cen.x, p.z - cen.z); float r = d.magnitude; var dn = r > .01f ? d / r : Vector2.right;
                float jit = (Mathf.PerlinNoise(dn.x * 3 + 20, dn.y * 3 + 20) - .5f) * 4; float s = (p.y + jit) / LH; // kihid veidi lainelised
                uv[i] = new Vector2((p.x + p.z * .7f) / 26f, s);
                if (p.y >= TOP) continue;
                float dz = TOP - p.y, depth = Mathf.Clamp01(dz / Mathf.Max(1, TOP - ymin)), fr = s - Mathf.Floor(s);
                float af = (Mathf.Atan2(dn.y, dn.x) + Mathf.PI) / (2 * Mathf.PI) * NB - .5f; int k0 = ((int)Mathf.Floor(af) % NB + NB) % NB; float rim = Mathf.Lerp(rs[k0], rs[(k0 + 1) % NB], af - Mathf.Floor(af));
                float wall = rim - 1.2f - 1.4f * Mathf.Min(dz, 18) / 18, cone = r * (1 - .3f * Mathf.Pow(depth, 1.5f)); // ülal püstine (kerge sisse kaldu), all algne koonus
                float rn = rim > 0 ? Mathf.Lerp(wall, Mathf.Min(cone, wall), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(16, 42, dz))) : cone;
                float fade = Mathf.SmoothStep(0, 1, dz / 6) * (1 - depth * .7f);
                float pil = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, .74f, Mathf.PerlinNoise(dn.x * 16 + 5, dn.y * 16 + 5))) * 4.2f; // püstised sambad ~13 m
                float crag = Mathf.Max(0, Mathf.PerlinNoise(dn.x * 2.4f + 50, dn.y * 2.4f + 50) - .58f) * 20; // paar suurt püstist rünkat
                rn += (pil + crag) * fade + .8f * fr * fr * (1 - depth * .5f) * Mathf.SmoothStep(0, 1, dz / 4); // + väike kihi eend
                p.x = cen.x + dn.x * rn; p.z = cen.z + dn.y * rn; v[i] = t.InverseTransformPoint(p);
            }
            m.vertices = v; m.uv = uv; m.RecalculateNormals(); m.RecalculateBounds(); Debug.Log("[K] saare külg kihiliseks (" + n + " tippu)");
        }
        /// ilu 28: rippuv servarohi – heledam roheline; mipi alfa skaleeritud nii, et kaetus jääb (muidu kaugelt läbipaistev)
        bool EdgeGrass(Material m)
        {
            var src = m.GetTexture("_BaseMap") as Texture2D; if (src == null) return false; Color32[] sp; try { sp = src.GetPixels32(); } catch { return false; }
            int W = src.width, H = src.height; for (int i = 0; i < sp.Length; i++) { var c = sp[i]; sp[i] = new Color32((byte)Mathf.Min(255, c.r * 1.45f), (byte)Mathf.Min(255, c.g * 1.4f), (byte)Mathf.Min(255, c.b * 1.2f), c.a); }
            var tx = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = src.wrapMode, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = src.name + "_serv" };
            tx.SetPixels32(sp); tx.Apply(true, false); float cut = m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") * 255 : 128; int cov0 = 0; foreach (var c in sp) if (c.a > cut) cov0++;
            float want = cov0 / (float)sp.Length;
            for (int mip = 1; mip < tx.mipmapCount; mip++)
            {
                var mp = tx.GetPixels32(mip); if (mp.Length < 4) break; float lo = 1, hi = 8;
                for (int it = 0; it < 12; it++) { float sc = (lo + hi) * .5f; int cv = 0; foreach (var c in mp) if (c.a * sc > cut) cv++; if (cv / (float)mp.Length < want) lo = sc; else hi = sc; }
                for (int i = 0; i < mp.Length; i++) mp[i].a = (byte)Mathf.Min(255, mp[i].a * hi); tx.SetPixels32(mp, mip);
            }
            tx.Apply(false, true); m.SetTexture("_BaseMap", tx); return true;
        }
        static Material strataM;
        static Material StrataMat()
        {   // kihid: ülaosa hele beež serv, keskel hall-beež triibuline, all tumedam varjus alakülg; u-suunas müra
            if (strataM != null) return strataM; const int W = 64, H = 256; var px = new Color32[W * H];
            Color top = new Color(.8f, .76f, .68f), mid = new Color(.72f, .68f, .6f), bot = new Color(.6f, .58f, .53f); // ilu 28: hele hall-beež, kihi alaosa vähe tumedam
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float f = y / (float)H, nz = TNoise(x / 8f, y / 32f, 8, 8, 401) * .6f + TNoise(x / 4f, y / 8f, 16, 32, 402) * .4f;
                    var c = f > .82f ? Color.Lerp(mid, top, Mathf.SmoothStep(.82f, .9f, f)) : f < .2f ? Color.Lerp(bot, mid, Mathf.SmoothStep(0, .2f, f)) : mid;
                    c *= .86f + nz * .28f + Mathf.Sin(f * 40 + nz * 3) * .03f; px[y * W + x] = c;
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "saare_kihid" };
            t.SetPixels32(px); t.Apply(true, true); strataM = Mats.Lit(Color.white, .06f); strataM.SetTexture("_BaseMap", t); strataM.name = "saare_kihid"; return strataM;
        }
        static void Deepen(Mesh m, Transform t, float y0, float f)
        {
            var v = m.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                var w = t.TransformPoint(v[i]); if (w.y >= y0) continue;
                w.y = y0 + (w.y - y0) * f; v[i] = t.InverseTransformPoint(w);
            }
            m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds();
            Debug.Log("[K] põhi sügavamaks ×" + f + ", alumine y " + t.TransformPoint(m.bounds.min).y.ToString("0"));
        }
        /// juga: UV maailmast (u = üle joa 7 m kohta, v = kõrgus/25 m → triibud liiguvad alla), tipu värv = alfa;
        /// kõrge serva kosk (> 60 m): ülal 1,4× laiem, all 3× (laieneb), alfa 1 → 0 y −60 … −150 (sulab pilvemerre)
        static bool FallMesh(Mesh m, Transform t)
        {
            int nv0 = m.vertexCount; Subdiv(m, t, out float hh); Debug.Log("[K] kosk tipud " + (t.parent != null ? t.parent.name + "/" : "") + t.name + " h " + hh.ToString("0") + " m: " + nv0 + " → " + m.vertexCount); // ilu 16/17: servalainetus vajab tippe kõrguses
            var v = m.vertices; var nr = m.normals; int n = v.Length; if (n == 0) return false;
            var w = new Vector3[n]; Vector3 nm = Vector3.zero, c = Vector3.zero; float y0 = 1e9f, y1 = -1e9f;
            for (int i = 0; i < n; i++)
            {
                w[i] = t.TransformPoint(v[i]); c += w[i];
                if (nr.Length == n) nm += t.TransformDirection(nr[i]);
                y0 = Mathf.Min(y0, w[i].y); y1 = Mathf.Max(y1, w[i].y);
            }
            c /= n; nm.y = 0; if (nm.sqrMagnitude < 1e-6f) nm = Vector3.forward;
            var ax = Vector3.Cross(Vector3.up, nm.normalized).normalized; // horisontaalne suund üle joa
            bool tall = y1 - y0 > 60; var uv = new Vector2[n]; var col = new Color[n];
            float s0 = 1e9f, s1 = -1e9f; for (int i = 0; i < n; i++) { float sd = Vector3.Dot(w[i] - c, ax); s0 = Mathf.Min(s0, sd); s1 = Mathf.Max(s1, sd); }
            float sw = Mathf.Max(.5f, s1 - s0); int seed = Mathf.RoundToInt(c.x * 3 + c.z * 7), nTop = 0; float wf = Mathf.Max(.07f, 2.6f / Mathf.Max(1, y1 - y0)); // ilu 18: lühikesel kosel 2–3 hõlma kõrguses
            Vector3 top = Vector3.zero; for (int i = 0; i < n; i++) if (w[i].y > y1 - .6f) { top += w[i]; nTop++; } top = nTop > 0 ? top / nTop : c;
            var outD0 = new Vector3(c.x, 0, c.z).normalized; LastLip = top; LastLipW = sw; LastOut = outD0; LastAx = ax;
            for (int i = 0; i < n; i++)
            {
                float k = (y1 - w[i].y) / Mathf.Max(1, y1 - y0); // 0 üleval, 1 all
                var p = w[i]; float side = Vector3.Dot(p - c, ax), s01 = (side - s0) / sw;
                uv[i] = new Vector2(side / 7f, p.y / 25f);
                // ilu 14: serv ei ole joonlauaga – laineline nihe servades (müra kõrguse järgi), alt veidi laiem
                float edgeW = Mathf.Abs(s01 - .5f) * 2; // 0 keskel, 1 servas
                p += ax * Mathf.Sign(side) * (Wob(p.y * wf + seed, s01) * 1.5f * edgeW); // ilu 18: päriselt ±1,5 m (Perlin üksi andis ±0,5) // ilu 15: ±1,5 m, madalam sagedus = hõlmad
                if (!tall) { p += ax * side * (k * k * .3f); w[i] = p; } // ilu 17: VIGA – tavakosel jäi nihe w[i]-sse kirjutamata (servad sirged)
                if (tall)
                {
                    float f = Mathf.Lerp(1.4f, 3f, k * k) * (1 + (Mathf.PerlinNoise(p.y * .045f + seed, 2.3f) - .5f) * .3f); p += ax * side * (f - 1); // kaskaadiastmed ±15 %
                    var outD = new Vector3(c.x, 0, c.z).normalized; // saare keskelt väljapoole
                    p += outD * (k * k * 8); // alt veidi kaljust eemale (pritsmed)
                    float dd = y1 - w[i].y; const float R = 4f; // ilu 17: ümar huul – veerandring R=4: üleval 4 m tagasi järve pinnal, 4 m all püstine
                    if (dd < R) p += -outD * (R - Mathf.Sqrt(Mathf.Max(0, R * R - (R - dd) * (R - dd)))) + Vector3.up * (.25f * (1 - dd / R));
                    w[i] = p;
                }
                float a = tall ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-60, -150, w[i].y)) : .95f;
                a *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .12f, s01)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, .88f, s01)); // ilu 14: servad sumbuvad (12 %)
                if (!tall && k < .12f) a = Mathf.Max(a, Mathf.Lerp(1, a, k / .12f) * Mathf.Min(1, edgeW < .76f ? 1 : (1 - edgeW) * 4)); // ülaserv: valge vaht
                col[i] = new Color(1, 1, 1, a);
                v[i] = t.InverseTransformPoint(w[i]);
            }
            m.vertices = v; m.uv = uv; m.colors = col; m.RecalculateBounds();
            if (tall) Debug.Log("[K] kosk triibuline + laieneb: " + m.name + " " + (y1 - y0).ToString("0") + " m");
            return tall;
        }
        /// ilu 18: servalainetus −1..1 – 2 oktaavi Perlini, venitatud nii, et ulatus kasutatakse ära
        static float Wob(float y, float s01)
        {
            float n = (Mathf.PerlinNoise(y, s01 * 2) - .5f) * .7f + (Mathf.PerlinNoise(y * 2.3f + 17, s01 * 3 + 5) - .5f) * .3f;
            return Mathf.Clamp(n * 3.2f, -1, 1);
        }
        /// ilu 17: jaga kose kolmnurgad kõrguse järgi (≤2,5 m; servakosel huule juures ≤1 m) ja laiuses ≥5 lõiku, sõltumata servade pikkusest.
        /// Jagatud serva naaber jagatakse samast punktist (pragusid ei teki).
        static void Subdiv(Mesh m, Transform t, out float hgt)
        {
            var v = new List<Vector3>(m.vertices); var nr = new List<Vector3>(m.normals); bool hasN = nr.Count == v.Count; hgt = 0; if (v.Count == 0) return;
            var w = new List<Vector3>(v.Count); float y0 = 1e9f, y1 = -1e9f; Vector3 nm = Vector3.zero;
            for (int i = 0; i < v.Count; i++) { var p = t.TransformPoint(v[i]); w.Add(p); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); if (hasN) nm += t.TransformDirection(nr[i]); }
            nm.y = 0; if (nm.sqrMagnitude < 1e-6f) nm = Vector3.forward; var ax = Vector3.Cross(Vector3.up, nm.normalized).normalized;
            float s0 = 1e9f, s1 = -1e9f; foreach (var p in w) { float sd = Vector3.Dot(p, ax); s0 = Mathf.Min(s0, sd); s1 = Mathf.Max(s1, sd); }
            hgt = y1 - y0; bool tall = hgt > 60; float segY = tall ? Mathf.Max(2.5f, hgt / 40f) : 2.5f, segX = Mathf.Max(.8f, (s1 - s0) / 5f);
            System.Func<int, int, float> score = (a, b) =>
            {
                var d = w[a] - w[b]; float lim = tall && Mathf.Max(w[a].y, w[b].y) > y1 - 7 ? 1f : segY;
                return Mathf.Max(Mathf.Abs(d.y) / lim, Mathf.Abs(Vector3.Dot(d, ax)) / segX);
            };
            System.Func<int, int, long> key = (a, b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            var mid = new Dictionary<long, int>(); var subs = new List<int>[m.subMeshCount]; int tris = 0;
            for (int s = 0; s < m.subMeshCount; s++) { subs[s] = new List<int>(m.GetTriangles(s)); tris += subs[s].Count / 3; }
            const int CAP = 30000;
            for (int pass = 0; pass < 60; pass++)
            {
                bool any = false;
                for (int s = 0; s < subs.Length; s++)
                {
                    var src = subs[s]; var dst = new List<int>(src.Count + 16);
                    for (int i = 0; i + 2 < src.Count; i += 3)
                    {
                        int a = src[i], b = src[i + 1], c = src[i + 2];
                        int e = mid.ContainsKey(key(a, b)) ? 0 : mid.ContainsKey(key(b, c)) ? 1 : mid.ContainsKey(key(c, a)) ? 2 : -1; // naabri jagatud serv enne
                        if (e < 0 && tris < CAP)
                        {
                            float sa = score(a, b), sb = score(b, c), sc2 = score(c, a), sm = Mathf.Max(sa, Mathf.Max(sb, sc2));
                            if (sm > 1) e = sm == sa ? 0 : sm == sb ? 1 : 2;
                        }
                        if (e < 0) { dst.Add(a); dst.Add(b); dst.Add(c); continue; }
                        if (e == 1) { int q = a; a = b; b = c; c = q; } else if (e == 2) { int q = a; a = c; c = b; b = q; } // jagatav serv = a–b (järjekord säilib)
                        long k = key(a, b);
                        if (!mid.TryGetValue(k, out int mi)) { mi = v.Count; v.Add((v[a] + v[b]) * .5f); w.Add((w[a] + w[b]) * .5f); if (hasN) nr.Add((nr[a] + nr[b]).normalized); mid[k] = mi; }
                        dst.Add(a); dst.Add(mi); dst.Add(c); dst.Add(mi); dst.Add(b); dst.Add(c); tris++; any = true;
                    }
                    subs[s] = dst;
                }
                if (!any) break;
                var done = new HashSet<long>(); // kasutatud keskpunktid: serv a–b ei ole enam ühegi kolmnurga serv
                foreach (var sl in subs) for (int i = 0; i + 2 < sl.Count; i += 3) { done.Add(key(sl[i], sl[i + 1])); done.Add(key(sl[i + 1], sl[i + 2])); done.Add(key(sl[i + 2], sl[i])); }
                var drop = new List<long>(); foreach (var kv in mid) if (!done.Contains(kv.Key)) drop.Add(kv.Key); foreach (var d in drop) mid.Remove(d);
            }
            int sc = subs.Length; m.Clear(); m.indexFormat = IndexFormat.UInt32; m.SetVertices(v); if (hasN) m.SetNormals(nr); // Clear: vanad uv/tangendid teise pikkusega ei jää
            m.uv = new Vector2[v.Count]; m.colors = new Color[v.Count]; m.subMeshCount = sc;
            for (int s = 0; s < sc; s++) m.SetTriangles(subs[s], s);
        }
        /// joa tekstuur: püstised heledad ja hallikad triibud, alfa triibu järgi (ülekordne mõlemas suunas)
        static Texture2D FallTex(float aLo, float aHi, float gLo, bool bands = false)
        {
            const int W = 64, H = 256; var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x / (float)W * Mathf.PI * 2, fy = y / (float)H * Mathf.PI * 2;
                    float s = .5f + .22f * Mathf.Sin(fx * 3 + 1.3f) + .16f * Mathf.Sin(fx * 7 + 2.1f + Mathf.Sin(fy) * .8f) + .12f * Mathf.Sin(fx * 13 + .4f + Mathf.Sin(fy * 2 + fx) * .6f);
                    s += .1f * Mathf.Sin(fy * 4 + fx * 2) * Mathf.Sin(fx * 5);
                    if (bands) s += .45f * Mathf.Max(0, Mathf.Sin(fy * 3 + Mathf.Sin(fx * 2) * .7f) - .55f) * 2.2f; // ilu 15: servakose heledad vahukatkestused
                    s = Mathf.Clamp01(s);
                    float g = Mathf.Lerp(gLo, 1f, s);
                    px[y * W + x] = new Color32((byte)(g * 238), (byte)(g * 246), (byte)(g * 255), (byte)(Mathf.Lerp(aLo, aHi, s) * 255));
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4, name = "kosk_triibud" };
            t.SetPixels32(px); t.Apply(true, true); return t;
        }
        /// submesh s: ülespoole vaatavad kolmnurgad (normaal y > .85, laiem kui 1 m²) eraldi uude submeshi, tipud kopeeritakse, UV = maailm xz × .45 (munakivi mõõt)
        /// edge > 0 (ilu 4, linnamäe terrassid): välisserva riba (edge m, nurga kaupa kaugeim raadius keskmest) → veel üks submesh maapinna toonikaardi UV-ga = roheline riba; grass = kas see tekkis
        bool SplitTops(Mesh m, int s, Transform t, float edge, out bool grass)
        {
            grass = false;
            var tri = m.GetTriangles(s); var v = m.vertices; var nr = m.normals; var uv = m.uv; if (uv.Length != v.Length) return false;
            var keep = new List<int>(); var top = new List<int>(); var grn = new List<int>(); var vv = new List<Vector3>(v); var nn = new List<Vector3>(nr.Length == v.Length ? nr : new Vector3[v.Length]); var uu = new List<Vector2>(uv);
            float detS = Mathf.Sign(t.localToWorldMatrix.determinant); // ilu 55: peegeldatud (glTF x) sõlmes on nähtav pool maailma ristkorrutise vastas
            const int NB = 180; var rmax = new float[NB]; Vector3 cen = Vector3.zero; var upL = t.InverseTransformDirection(Vector3.up).normalized;
            if (edge > 0)
            {   // keskpunkt = rõhtsate kolmnurkade pindala-kaalutud kese; siis iga nurga (2°) kaugeim raadius
                float aw = 0;
                for (int i = 0; i < tri.Length; i += 3)
                {
                    Vector3 a = t.TransformPoint(v[tri[i]]), b = t.TransformPoint(v[tri[i + 1]]), c = t.TransformPoint(v[tri[i + 2]]);
                    var cr = Vector3.Cross(b - a, c - a); if (cr.sqrMagnitude < 1e-8f || Mathf.Abs(cr.normalized.y) < .85f) continue;
                    float ar = cr.magnitude; cen += (a + b + c) / 3 * ar; aw += ar;
                }
                if (aw <= 0) edge = 0; else cen /= aw;
                if (edge > 0)
                    for (int i = 0; i < tri.Length; i++)
                    {
                        var w = t.TransformPoint(v[tri[i]]); float dx = w.x - cen.x, dz = w.z - cen.z;
                        int bi = ((int)((Mathf.Atan2(dz, dx) + Mathf.PI) / (2 * Mathf.PI) * NB) % NB + NB) % NB; float r = Mathf.Sqrt(dx * dx + dz * dz); if (r > rmax[bi]) rmax[bi] = r;
                    }
            }
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = t.TransformPoint(v[tri[i]]), b = t.TransformPoint(v[tri[i + 1]]), c = t.TransformPoint(v[tri[i + 2]]);
                var cr = Vector3.Cross(b - a, c - a); float ar = cr.magnitude * .5f;
                // ilu 5/7: alumine pind jääb kiviks. Müüride (edge > 0) pealne on pakis normaaliga ALLA (ainus rõhtne tasand) → seal suunda ei kontrolli, normaal pannakse üles
                bool up = edge > 0 || nr.Length != v.Length || t.TransformDirection(nr[tri[i]] + nr[tri[i + 1]] + nr[tri[i + 2]]).y > 0;
                if (ar < (edge > 0 ? .05f : 1) || Mathf.Abs(cr.normalized.y) < .85f || !up) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); continue; }
                bool g = false;
                if (edge > 0)
                {
                    var o = (a + b + c) / 3; float dx = o.x - cen.x, dz = o.z - cen.z;
                    int bi = ((int)((Mathf.Atan2(dz, dx) + Mathf.PI) / (2 * Mathf.PI) * NB) % NB + NB) % NB;
                    float rr = Mathf.Sqrt(dx * dx + dz * dz); g = rr > rmax[bi] - edge * (.75f + .5f * Fbm((o.x - nurk.x) / L, (o.z - nurk.z) / L, 48, 83));
                    if (g && rr > rmax[bi] - 1.3f) { var e = o + new Vector3(dx, 0, dz) / Mathf.Max(rr, .01f) * (rmax[bi] - .9f - rr); edgePts.Add(new Vector4(e.x, o.y, e.z, Mathf.Atan2(dz, dx))); } // ilu 6: põõsarea koht (0,9 m servast)
                }
                bool flip = cr.y < 0 && !Env.Hide("ribapoore"), flipT = cr.y * detS < 0 && Env.On("pealnepoore"); // ilu 55: pakis allapoole keeratud kolmnurk (ülalt nähtamatu → must auk müüri sisse) → järjekord ümber; ilu 55c: ainult rohelisel ribal (oma võrk) – pealne on põrkevõrk, T39 astmed jäid kiirtele nähtamatuks (Klotsu kukkus trepist läbi)
                if (g)
                {   // ilu 5: kõigi müüride rohelised ribad ühte võrku (üks joonistus), maailmakoordinaadid
                    for (int k = 0; k < 3; k++)
                    {
                        var w = t.TransformPoint(v[tri[i + (flip ? 2 - k : k)]]); grn.Add(stripV.Count); stripV.Add(w); stripN.Add(Vector3.up); stripU.Add(new Vector2((w.x - nurk.x) / L, (w.z - nurk.z) / L));
                    }
                    continue;
                }
                for (int k = 0; k < 3; k++)
                {
                    int kk = flipT ? 2 - k : k; var w = t.TransformPoint(v[tri[i + kk]]); top.Add(vv.Count);
                    vv.Add(v[tri[i + kk]]); nn.Add(upL); uu.Add(new Vector2(w.x * .45f, w.z * .45f)); // pealne: normaal alati üles (müüri pealne oli pakis alla → tume)
                }
            }
            if (top.Count == 0 && grn.Count == 0) return false;
            int sc = m.subMeshCount; var subs = new List<int[]>(); for (int k = 0; k < sc; k++) subs.Add(k == s ? keep.ToArray() : m.GetTriangles(k));
            grass = grn.Count > 0;
            m.indexFormat = IndexFormat.UInt32; m.SetVertices(vv); m.SetNormals(nn); m.SetUVs(0, uu); m.subMeshCount = sc + 1;
            for (int k = 0; k < sc; k++) m.SetTriangles(subs[k], k);
            m.SetTriangles(top.ToArray(), sc);
            m.RecalculateBounds(); topsSplit += top.Count / 3; edgeGreen += grn.Count / 3; return true;
        }
        int edgeGreen; readonly List<Vector4> edgePts = new List<Vector4>(); readonly List<Vector3> stripV = new List<Vector3>(), stripN = new List<Vector3>(); readonly List<Vector2> stripU = new List<Vector2>();
        /// terrassiribad ühe võrguna (ilu 5: FPS – enne oli iga müüri jaoks oma alamvõrk)
        void StripMesh()
        {
            if (stripV.Count == 0 || ground == null) return;
            var m = new Mesh { name = "terrassiribad", indexFormat = IndexFormat.UInt32 }; m.SetVertices(stripV); m.SetNormals(stripN); m.SetUVs(0, stripU);
            var idx = new int[stripV.Count]; for (int i = 0; i < idx.Length; i++) idx[i] = i; m.SetTriangles(idx, 0); m.RecalculateBounds();
            var go = new GameObject("terrassiribad"); go.transform.SetParent(transform, false); go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off;
            if (!Env.Hide("ribamuru")) { r.sharedMaterial = ground; stripV.Clear(); stripN.Clear(); stripU.Clear(); return; } // ilu 55b: sama muru kui nõlval (toonikaart + rohu detail, maailma-UV); oma 256 px tekstuur üle saare UV oli lame erkroheline
            var sm = new Material(ground) { name = "terrassiriba" }; const int GT = 256; var gt = new Texture2D(GT, GT, TextureFormat.RGBA32, true) { name = "terrassiriba_roheline", wrapMode = TextureWrapMode.Clamp }; var gp = new Color32[GT * GT];
            for (int y = 0; y < GT; y++) for (int x = 0; x < GT; x++)
                {   // ilu 10: aasaroheline + heledamad täpid (õied/päikeselised põõsad) ja tumedamad (põõsa varjud), ~2 m täpp
                    float h = Fbm(x / (float)GT, y / (float)GT, 24, 98) - .5f, d = U.Hash(x, y, 99);
                    var c = new Color(.5f + h * .16f, .74f + h * .12f, .23f, 1);
                    if (d < .07f) c = new Color(.72f, .86f, .36f, 1); else if (d < .1f) c = new Color(.95f, .86f, .55f, 1); else if (d > .95f) c = new Color(.3f, .5f, .14f, 1);
                    gp[y * GT + x] = c;
                }
            gt.SetPixels32(gp); gt.Apply(true, true); sm.SetTexture("_BaseMap", gt); sm.SetColor("_BaseColor", Color.white); r.sharedMaterial = sm; // ilu 9: erksam aasaroheline (ülalt paistis oliivina kuldsel mäel; _BaseColor > 1 ei mõju → oma tekstuur)
            stripV.Clear(); stripN.Clear(); stripU.Clear();
        }
        /// ilu 3: kalju tipunormaalid pakis vaatasid üles (püstine 13 m sein valgustus nagu lage maa → kaugelt liivatriibud) → normaalid kolmnurkadest (suund nagu vanal)
        static void CliffNormals(Mesh m, List<int> subs)
        {
            var v = m.vertices; var nr = m.normals; if (nr.Length != v.Length) return;
            var acc = new Vector3[v.Length]; var hit = new bool[v.Length]; int nF = 0;
            foreach (int s in subs)
            {
                var tri = m.GetTriangles(s);
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    int a = tri[i], b = tri[i + 1], c = tri[i + 2]; var cr = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                    if (cr.sqrMagnitude < 1e-10f) continue;
                    if (Vector3.Dot(cr, nr[a] + nr[b] + nr[c]) < 0) cr = -cr;
                    acc[a] += cr; acc[b] += cr; acc[c] += cr; hit[a] = hit[b] = hit[c] = true; nF++;
                }
            }
            for (int k = 0; k < v.Length; k++) if (hit[k] && acc[k].sqrMagnitude > 1e-12f) nr[k] = acc[k].normalized;
            m.normals = nr; Debug.Log("[K] kalju normaalid kolmnurkadest: " + nF);
        }
        /// ilu 3b: kalju rõhtsamad kolmnurgad (normaal y > ~.55 ± müra) → maapinna materjal (toonikaart, maailma-UV), tipud kopeeritakse; gmask jääb (rohtu ega puid kaljule ei tule)
        bool MossTops(Mesh m, List<int> subs, Transform t, List<int> nolvSubs, Dictionary<long, Vector2> bk = null)
        {
            var v = m.vertices; var nr = m.normals; var uv = m.uv; if (uv.Length != v.Length || nr.Length != v.Length) return false;
            int sc = m.subMeshCount; var all = new List<int[]>(); for (int k = 0; k < sc; k++) all.Add(m.GetTriangles(k));
            var vv = new List<Vector3>(v); var nn = new List<Vector3>(nr); var uu = new List<Vector2>(uv); var moss = new List<int>();
            int rim = 0; var th0 = new Dictionary<int, float>(); // ilu 4: nõlva kalju (idanõlva heledad laigud) laugem lävi → rohkem rohelist
            foreach (int s in subs) th0[s] = .55f;
            if (nolvSubs != null) foreach (int s in nolvSubs) th0[s] = .4f;
            foreach (int s in subs)
            {
                var tri = all[s]; var keep = new List<int>(tri.Length);
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    Vector3 a = t.TransformPoint(v[tri[i]]), b = t.TransformPoint(v[tri[i + 1]]), c = t.TransformPoint(v[tri[i + 2]]);
                    var cr = Vector3.Cross(b - a, c - a); float fy = cr.sqrMagnitude > 1e-10f ? Mathf.Abs(cr.normalized.y) : 0;
                    float vy = t.TransformDirection(nr[tri[i]] + nr[tri[i + 1]] + nr[tri[i + 2]]).normalized.y;
                    var o = (a + b + c) / 3; float thr = th0[s] + (Fbm((o.x - nurk.x) / L, (o.z - nurk.z) / L, 40, 71) - .5f) * .3f;
                    if (fy < .25f || vy < thr)
                    {
                        if (bk != null && !Env.Hide("kaljuserv"))
                        {   // ilu 19: sammal ka kaljuserva ülemisel 1–2 m-l (Gemini rohelised ääred) – kolmnurk lõigatakse lõikejoonest
                            var lt = BucketAt(bk, o); float cut = lt.y - (1f + Fbm((o.x - nurk.x) / L, (o.z - nurk.z) / L, 60, 83));
                            float ya = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), yb = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                            if (lt.y - lt.x > 3 && yb > cut)
                            {
                                int[] id = { tri[i], tri[i + 1], tri[i + 2] }; Vector3[] wp = { a, b, c };
                                var up = new List<int>(); var dn = new List<int>();
                                for (int k = 0; k < 3; k++)
                                {
                                    int k2 = (k + 1) % 3; bool inA = wp[k].y >= cut, inB = wp[k2].y >= cut;
                                    if (inA) up.Add(id[k]); else dn.Add(id[k]);
                                    if (inA != inB)
                                    {
                                        float f = (cut - wp[k].y) / (wp[k2].y - wp[k].y); int ni = vv.Count;
                                        vv.Add(Vector3.Lerp(vv[id[k]], vv[id[k2]], f)); nn.Add(Vector3.Lerp(nn[id[k]], nn[id[k2]], f).normalized); uu.Add(Vector2.Lerp(uu[id[k]], uu[id[k2]], f));
                                        up.Add(ni); dn.Add(ni);
                                    }
                                }
                                for (int k = 1; k + 1 < dn.Count; k++) { keep.Add(dn[0]); keep.Add(dn[k]); keep.Add(dn[k + 1]); }
                                for (int k = 1; k + 1 < up.Count; k++)
                                    foreach (int q in new[] { up[0], up[k], up[k + 1] })
                                    {
                                        var w2 = t.TransformPoint(vv[q]); moss.Add(vv.Count); vv.Add(vv[q]); nn.Add(nn[q]); uu.Add(new Vector2((w2.x - nurk.x) / L, (w2.z - nurk.z) / L)); rim++;
                                    }
                                continue;
                            }
                        }
                        keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); continue;
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        var w = t.TransformPoint(v[tri[i + k]]); moss.Add(vv.Count);
                        vv.Add(v[tri[i + k]]); nn.Add(nr[tri[i + k]]); uu.Add(new Vector2((w.x - nurk.x) / L, (w.z - nurk.z) / L));
                    }
                }
                all[s] = keep.ToArray();
            }
            if (moss.Count == 0) return false;
            m.indexFormat = IndexFormat.UInt32; m.SetVertices(vv); m.SetNormals(nn); m.SetUVs(0, uu); m.subMeshCount = sc + 1;
            for (int k = 0; k < sc; k++) m.SetTriangles(all[k], k);
            m.SetTriangles(moss.ToArray(), sc); m.RecalculateBounds(); Debug.Log("[K] kalju rohukate: " + moss.Count / 3 + " kolmnurka (servad " + rim / 3 + ")"); return true;
        }
        /// linnamäe terrassid (pakk 20e17d0, muur0–7 ülemine pind, Unity koordinaadid): y, keskpunkt x/z, välisraadius
        static readonly float[,] HILL = { { 30.1f, -10.4f, -10.1f, 81 }, { 43.1f, -8.8f, -13.5f, 72 }, { 58.1f, -7.2f, -17f, 58.2f }, { 71.1f, -5.6f, -20.6f, 50.3f }, { 86.1f, -4f, -24.2f, 41.6f }, { 99.1f, -2.4f, -27.9f, 32.6f }, { 118.1f, -.9f, -31.6f, 25.9f }, { 138.1f, .6f, -35.2f, 16 } };
        Material hillRock, muurDark, rockDark, rockLight; bool kd { get { return !Env.Hide("kaljudetail"); } } bool kt2 { get { return !Env.Hide("kivitoon2"); } } // ilu 12: linnamäe kivi hall-beež; -kpeida kivitoon2 = ilu 11 toon
        /// ilu 11: muuri kalju alumine rida (alumine ~40 %) eraldi tumedama materjaliga → astangud eristuvad ülalt (Gemini: varjud astangute vahel)
        bool WallFoot(Mesh m, int s, Transform t)
        {
            var tri = m.GetTriangles(s); var v = m.vertices; float y0 = 1e9f, y1 = -1e9f;
            foreach (int k in tri) { float y = t.TransformPoint(v[k]).y; y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            if (y1 - y0 < 1) return false; float cut = y0 + (y1 - y0) * .4f;
            var keep = new List<int>(tri.Length); var foot = new List<int>();
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                float oy = (t.TransformPoint(v[tri[i]]).y + t.TransformPoint(v[tri[i + 1]]).y + t.TransformPoint(v[tri[i + 2]]).y) / 3;
                (oy < cut ? foot : keep).AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] });
            }
            if (foot.Count == 0 || keep.Count == 0) return false;
            int sc = m.subMeshCount; var subs = new List<int[]>(); for (int k = 0; k < sc; k++) subs.Add(k == s ? keep.ToArray() : m.GetTriangles(k));
            m.subMeshCount = sc + 1; for (int k = 0; k < sc; k++) m.SetTriangles(subs[k], k); m.SetTriangles(foot.ToArray(), sc); return true;
        }
        /// ilu 10: turu kõrval pakis tühi krohvitud torn (umbes 6×6×11 m, ilma akendeta) → igale küljele aknad raamiga, turu poole uks; ainult turu lähedal (22 m)
        void BoxWindows(MeshRenderer mr, Transform root)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return;
            var v = mf.sharedMesh.vertices; var tri = mf.sharedMesh.triangles; var t = mr.transform; var pts = new List<Vector3>(); var nrm = new List<Vector3>();
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                Vector3 a = t.TransformPoint(v[tri[i]]), b = t.TransformPoint(v[tri[i + 1]]), c = t.TransformPoint(v[tri[i + 2]]), o = (a + b + c) / 3;
                if (new Vector2(o.x - turgP.x, o.z - turgP.z).magnitude > 22 || o.y > turgP.y + 16) continue;
                var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-6f) continue; n.Normalize(); if (Mathf.Abs(n.y) > .2f) continue;
                pts.Add(a); pts.Add(b); pts.Add(c); nrm.Add(n);
            }
            if (pts.Count == 0) return;
            Vector3 cen = Vector3.zero; foreach (var p in pts) cen += p; cen /= pts.Count;
            var faces = new Dictionary<int, List<Vector3>>(); var fn = new Dictionary<int, Vector3>();
            for (int k = 0; k < nrm.Count; k++)
            {
                var n = nrm[k]; var o = (pts[k * 3] + pts[k * 3 + 1] + pts[k * 3 + 2]) / 3; if (Vector3.Dot(n, o - cen) < 0) n = -n;
                int key = Mathf.RoundToInt(Mathf.Atan2(n.x, n.z) / (Mathf.PI / 4)); List<Vector3> l; if (!faces.TryGetValue(key, out l)) { l = new List<Vector3>(); faces[key] = l; fn[key] = Vector3.zero; }
                l.Add(pts[k * 3]); l.Add(pts[k * 3 + 1]); l.Add(pts[k * 3 + 2]); fn[key] += n;
            }
            var frame = Mats.Lit(new Color(.95f, .92f, .84f), .2f); var glass = Mats.Lit(new Color(.2f, .33f, .46f), .7f); var wood = Mats.Lit(new Color(.47f, .29f, .16f), .2f); var shut = Mats.Lit(new Color(.33f, .58f, .45f), .2f);
            var gr = new GameObject("tornaknad").transform; gr.SetParent(root, true); int nW = 0;
            Vector3 toM = new Vector3(turgP.x - cen.x, 0, turgP.z - cen.z).normalized; int doorKey = int.MinValue; float best = -2;
            foreach (var kv in fn) { float dd = Vector3.Dot(kv.Value.normalized, toM); if (dd > best) { best = dd; doorKey = kv.Key; } }
            foreach (var kv in faces)
            {
                var n = new Vector3(fn[kv.Key].x, 0, fn[kv.Key].z).normalized; var u = Vector3.Cross(Vector3.up, n).normalized;
                float s0 = 1e9f, s1 = -1e9f, y0 = 1e9f, y1 = -1e9f, pd = -1e9f; var c0 = kv.Value[0];
                foreach (var p in kv.Value) { float sp = Vector3.Dot(p - c0, u); s0 = Mathf.Min(s0, sp); s1 = Mathf.Max(s1, sp); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); pd = Mathf.Max(pd, Vector3.Dot(p - c0, n)); }
                float w = s1 - s0; if (w < 2.5f || y1 - y0 < 4) continue;
                var basePt = c0 + n * pd + u * (s0 + s1) * .5f; int cols = Mathf.Max(1, Mathf.FloorToInt(w / 2f));
                bool door = kv.Key == doorKey;
                for (float y = y0 + (door ? 3.4f : 2.2f); y + 1.4f < y1 - .6f; y += 2.8f)
                    for (int ci = 0; ci < cols; ci++)
                    {
                        float off = (ci - (cols - 1) * .5f) * (w / cols); var p = new Vector3(basePt.x, y + .7f, basePt.z) + u * off;
                        Slab(gr, p, n, u, 1.05f, 1.45f, .06f, frame); Slab(gr, p, n, u, .8f, 1.2f, .1f, glass);
                        Slab(gr, p - u * .72f, n, u, .36f, 1.25f, .08f, shut); Slab(gr, p + u * .72f, n, u, .36f, 1.25f, .08f, shut); nW++;
                    }
                if (door)
                {
                    var p = new Vector3(basePt.x, y0 + 1.15f, basePt.z);
                    Slab(gr, p, n, u, 1.6f, 2.5f, .06f, frame); Slab(gr, p, n, u, 1.3f, 2.3f, .12f, wood);
                }
            }
            Debug.Log("[K] turu torn: aknaid " + nW + ", uks " + (doorKey != int.MinValue));
        }
        static void Slab(Transform par, Vector3 p, Vector3 n, Vector3 u, float w, float h, float d, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.transform.SetParent(par, true); go.transform.position = p + n * (d * .5f); go.transform.rotation = Quaternion.LookRotation(n, Vector3.up); go.transform.localScale = new Vector3(w, h, d);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        }
        /// ilu 5: maastiku kalju linnamäe sees (terrasside vahel tume kumer sein) → eraldi alamvõrk kuldse kiviga; kolmnurk jääb, kui kese on mäe koonuses (allpool olev terrass + 3 m)
        /// ilu 19: normaalid siledaks – sama koha tipud (ka pakis lahku lõigatud) saavad kõigi ≤ 60° naabertahkude keskmise
        static void CliffNormals2(Mesh m, List<int> subs)
        {
            var v = m.vertices; var nr = m.normals; if (nr.Length != v.Length) return;
            var fl = new List<Vector3>(); var fv = new List<int>(); var own = new Vector3[v.Length]; var grp = new Dictionary<Vector3Int, List<int>>();
            foreach (int s in subs)
            {
                var tri = m.GetTriangles(s);
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    int a = tri[i], b = tri[i + 1], c = tri[i + 2]; var cr = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                    if (cr.sqrMagnitude < 1e-10f) continue;
                    if (Vector3.Dot(cr, nr[a] + nr[b] + nr[c]) < 0) cr = -cr;
                    int f = fl.Count; fl.Add(cr);
                    foreach (int k in new[] { a, b, c })
                    {
                        own[k] += cr; var q = new Vector3Int(Mathf.RoundToInt(v[k].x * 50), Mathf.RoundToInt(v[k].y * 50), Mathf.RoundToInt(v[k].z * 50));
                        if (!grp.TryGetValue(q, out var lst)) grp[q] = lst = new List<int>(6); lst.Add(f);
                    }
                }
            }
            int nS = 0;
            for (int k = 0; k < v.Length; k++)
            {
                if (own[k].sqrMagnitude < 1e-12f) continue; var rf = own[k].normalized;
                var q = new Vector3Int(Mathf.RoundToInt(v[k].x * 50), Mathf.RoundToInt(v[k].y * 50), Mathf.RoundToInt(v[k].z * 50));
                var acc = Vector3.zero; foreach (int f in grp[q]) if (Vector3.Dot(fl[f].normalized, rf) > .5f) acc += fl[f]; // 60°
                if (acc.sqrMagnitude > 1e-12f) { nr[k] = acc.normalized; nS++; }
            }
            m.normals = nr; Debug.Log("[K] kalju normaalid siledaks (60°): " + fl.Count + " tahku, " + nS + " tippu");
        }
        /// ilu 19: kast-UV kolmnurga kaupa (tahu normaali põhitelg); kui tipp on juba teise teljega, tehakse koopia → kolmnurga sees ei veni (teravad õmblused kadusid)
        static void BoxUV2(Mesh m, List<int> subs, Transform t, float S = .14f)
        {
            var v0 = m.vertices; var n0 = m.normals; var u0 = new List<Vector2>(); m.GetUVs(0, u0); if (u0.Count != v0.Length || n0.Length != v0.Length) return;
            var v = new List<Vector3>(v0); var nr = new List<Vector3>(n0); var uv = u0; var ax = new int[v0.Length]; for (int i = 0; i < ax.Length; i++) ax[i] = -1;
            var dup = new Dictionary<long, int>(); int nd = 0, sc = m.subMeshCount; var all = new List<int[]>(); for (int k = 0; k < sc; k++) all.Add(m.GetTriangles(k));
            foreach (int s in subs)
            {
                var tri = all[s];
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    Vector3 a = t.TransformPoint(v0[tri[i]]), b = t.TransformPoint(v0[tri[i + 1]]), c = t.TransformPoint(v0[tri[i + 2]]);
                    var fn = Vector3.Cross(b - a, c - a); float fx = Mathf.Abs(fn.x), fy = Mathf.Abs(fn.y), fz = Mathf.Abs(fn.z);
                    int p = fy > .7f * fn.magnitude ? 0 : fx > fz ? 1 : 2;
                    for (int k = 0; k < 3; k++)
                    {
                        int id = tri[i + k];
                        if (ax[id] == p) continue;
                        if (ax[id] >= 0) { long key = ((long)id << 2) | (uint)p; if (!dup.TryGetValue(key, out int ni)) { ni = v.Count; v.Add(v0[id]); nr.Add(n0[id]); uv.Add(Vector2.zero); dup[key] = ni; nd++; } id = ni; tri[i + k] = id; if (uv[id] != Vector2.zero) continue; }
                        else ax[id] = p;
                        var w = t.TransformPoint(v[id]);
                        uv[id] = p == 0 ? new Vector2(w.x, w.z) * S : p == 1 ? new Vector2(w.z, w.y) * S : new Vector2(w.x, w.y) * S;
                    }
                }
            }
            m.indexFormat = IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv);
            for (int k = 0; k < sc; k++) m.SetTriangles(all[k], k);
            Debug.Log("[K] kalju kast-UV tahu kaupa, koopiaid " + nd);
        }
        /// ilu 19: kalju kõrgus 5 m lahtrites (min, max y) – kohalik kalju jalam ja serv
        static Dictionary<long, Vector2> CliffBucket(Mesh m, List<int> subs, Transform t)
        {
            var v = m.vertices; var bk = new Dictionary<long, Vector2>();
            foreach (int s in subs)
                foreach (int k in m.GetTriangles(s))
                {
                    var w = t.TransformPoint(v[k]); long q = Key(Mathf.FloorToInt(w.x / 5), Mathf.FloorToInt(w.z / 5));
                    bk[q] = bk.TryGetValue(q, out var o) ? new Vector2(Mathf.Min(o.x, w.y), Mathf.Max(o.y, w.y)) : new Vector2(w.y, w.y);
                }
            return bk;
        }
        static Vector2 BucketAt(Dictionary<long, Vector2> bk, Vector3 p)
        {
            int cx = Mathf.FloorToInt(p.x / 5), cz = Mathf.FloorToInt(p.z / 5); var r = new Vector2(p.y, p.y);
            for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) if (bk.TryGetValue(Key(cx + dx, cz + dz), out var o)) r = new Vector2(Mathf.Min(r.x, o.x), Mathf.Max(r.y, o.y));
            return r;
        }
        /// ilu 19: kalju alumine ~30 % → tumedam niiske, ülemine ~22 % → heledam (2 uut alammeshi lõppu)
        bool CliffBands(Mesh m, int s, Transform t, Dictionary<long, Vector2> bk)
        {
            if (bk == null) return false;
            var tri = m.GetTriangles(s); var v = m.vertices; var keep = new List<int>(tri.Length); var lo = new List<int>(); var hi = new List<int>();
            for (int i = 0; i + 2 < tri.Length; i += 3)
            {
                var o = (t.TransformPoint(v[tri[i]]) + t.TransformPoint(v[tri[i + 1]]) + t.TransformPoint(v[tri[i + 2]])) / 3; var lt = BucketAt(bk, o);
                float rel = lt.y - lt.x > 4 ? (o.y - lt.x) / (lt.y - lt.x) + (Fbm((o.x - nurk.x) / L, (o.z - nurk.z) / L, 50, 91) - .5f) * .16f : .5f;
                int lv = 0; for (int k = 0; k < HILL.GetLength(0); k++) if (o.y >= HILL[k, 0] - .5f) lv = k; // ilu 20: linnamägi jääb ilu 12 sooja beeži tooni (ei tumene all)
                float hx = o.x - HILL[lv, 1], hz = o.z - HILL[lv, 2]; if (hx * hx + hz * hz < (HILL[lv, 3] + 10) * (HILL[lv, 3] + 10)) rel = .5f;
                (rel < .3f ? lo : rel > .78f ? hi : keep).AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] });
            }
            if (lo.Count + hi.Count == 0) return false;
            int sc = m.subMeshCount; var all = new List<int[]>(); for (int k = 0; k < sc; k++) all.Add(k == s ? keep.ToArray() : m.GetTriangles(k));
            m.subMeshCount = sc + 2; for (int k = 0; k < sc; k++) m.SetTriangles(all[k], k);
            m.SetTriangles(lo.ToArray(), sc); m.SetTriangles(hi.ToArray(), sc + 1); Debug.Log("[K] kalju toonid: all " + lo.Count / 3 + ", üleval " + hi.Count / 3); return true;
        }
        bool HillSplit(Mesh m, int s, Transform t)
        {
            var tri = m.GetTriangles(s); var v = m.vertices; var keep = new List<int>(tri.Length); var hill = new List<int>();
            for (int i = 0; i < tri.Length; i += 3)
            {
                var o = (t.TransformPoint(v[tri[i]]) + t.TransformPoint(v[tri[i + 1]]) + t.TransformPoint(v[tri[i + 2]])) / 3;
                int lv = 0; for (int k = 0; k < HILL.GetLength(0); k++) if (o.y >= HILL[k, 0] - .5f) lv = k;
                float dx = o.x - HILL[lv, 1], dz = o.z - HILL[lv, 2];
                (o.y > 21 && dx * dx + dz * dz < (HILL[lv, 3] + 3) * (HILL[lv, 3] + 3) ? hill : keep).AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] });
            }
            if (hill.Count == 0) return false;
            int sc = m.subMeshCount; var subs = new List<int[]>(); for (int k = 0; k < sc; k++) subs.Add(k == s ? keep.ToArray() : m.GetTriangles(k));
            m.subMeshCount = sc + 1; for (int k = 0; k < sc; k++) m.SetTriangles(subs[k], k);
            m.SetTriangles(hill.ToArray(), sc); Debug.Log("[K] linnamäe kalju kuldseks: " + hill.Count / 3 + " kolmnurka"); return true;
        }
        /// ilu 13: kalju kast-UV (iga tipp oma normaali põhitelje järgi), 0,14 UV meetri kohta nagu pakis
        static void BoxUV(Mesh m, List<int> subs, Transform t)
        {
            var v = m.vertices; var nr = m.normals; var uv = new List<Vector2>(); m.GetUVs(0, uv); if (uv.Count != v.Length || nr.Length != v.Length) return;
            var done = new bool[v.Length]; const float S = .14f;
            foreach (int s in subs)
                foreach (int k in m.GetTriangles(s))
                {
                    if (done[k]) continue; done[k] = true;
                    var w = t.TransformPoint(v[k]); var n = t.TransformDirection(nr[k]);
                    float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                    uv[k] = ay > .7f ? new Vector2(w.x, w.z) * S : ax > az ? new Vector2(w.z, w.y) * S : new Vector2(w.x, w.y) * S;
                }
            m.SetUVs(0, uv);
        }
        /// ilu 13: kose jalam (alumised tipud) → vahurõnga koht; ainult ≥ 6 m kosed
        void FallFoot(Mesh m, Transform t)
        {
            if (Env.Hide("vahuring")) return;
            var v = m.vertices; if (v.Length == 0) return; float y0 = 1e9f, y1 = -1e9f;
            foreach (var p in v) { float y = t.TransformPoint(p).y; y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            if (y1 - y0 < 6) return;
            Vector3 c = Vector3.zero; int n = 0; float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
            foreach (var p in v) { var w = t.TransformPoint(p); if (w.y > y0 + 1) continue; c += w; n++; x0 = Mathf.Min(x0, w.x); x1 = Mathf.Max(x1, w.x); z0 = Mathf.Min(z0, w.z); z1 = Mathf.Max(z1, w.z); }
            if (n == 0) return; c /= n;
            float qk = Look.I != null && Look.I.Quality < 2 ? .7f : 1; // ilu 14: KESK/MADAL väiksem (läbipaistev ülejoonistus)
            foot.Add(new Vector4(c.x, y0, c.z, Mathf.Clamp(Mathf.Max(x1 - x0, z1 - z0) * 1.35f, 4, 22) * qk));
        }
        void FootRings()
        {
            if (foot.Count == 0) return;
            var mat = Mats.ParticleAlpha(new Color(1, 1, 1, .85f)); mat.SetTexture("_BaseMap", Misc.SoftDot()); mat.renderQueue = 3004; mat.SetFloat("_Cull", 0);
            var q = new Mesh { name = "vahuring" }; q.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f) };
            q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }; q.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            q.triangles = new[] { 0, 2, 1, 1, 2, 3 }; q.RecalculateNormals(); q.RecalculateBounds();
            foreach (var f in foot)
            {
                var go = new GameObject("vahuring"); go.transform.SetParent(transform, false); go.transform.position = new Vector3(f.x, f.y + .12f, f.z);
                go.AddComponent<MeshFilter>().sharedMesh = q; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                go.transform.localScale = new Vector3(f.w, 1, f.w); footT.Add(go.transform);
            }
            Debug.Log("[K] kosed: vahurõngaid " + foot.Count);
        }
        Material foamTall2, foamClump;
        /// ilu 15: kose vahulaigud – laiad pehmed heledad kaared, mujal läbipaistev (kerib kiiremini kui triibud)
        static Texture2D ClumpTex()
        {   // ilu 16: ebakorrapärased laigud – 2 oktaavi korduvat müra (6×4 ja 12×8 lahtrit → laik ~3× pikem kui lai), pehme lävi .55
            const int W = 64, H = 256; var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x / (float)W, fy = y / (float)H;
                    float n = TNoise(fx * 6, fy * 4, 6, 4, 11) * .65f + TNoise(fx * 12, fy * 8, 12, 8, 37) * .35f;
                    float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, .64f, n));
                    px[y * W + x] = new Color32(245, 250, 255, (byte)(a * 225));
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "kosk_vahulaigud" };
            t.SetPixels32(px); t.Apply(true, true); return t;
        }
        /// korduv (perioodiline) väärtusmüra 0..1
        static float TNoise(float x, float y, int px, int py, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float tx = x - x0, ty = y - y0; tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
            float H(int i, int j) { i = ((i % px) + px) % px; j = ((j % py) + py) % py; uint h = (uint)(i * 374761393 + j * 668265263 + seed * 2246822519u); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 1023) / 1023f; }
            return Mathf.Lerp(Mathf.Lerp(H(x0, y0), H(x0 + 1, y0), tx), Mathf.Lerp(H(x0, y0 + 1), H(x0 + 1, y0 + 1), tx), ty);
        }
        /// ilu 14: servakose teine kiht – 0,8× laius, 0,6 m eespool, teine triibumuster ja kiirus (vesi langeb, mitte paigal riba)
        void FallLayer(Mesh src, Transform t, bool clumps = false)
        {
            var v = src.vertices; int n = v.Length; if (n == 0) return; var w = new Vector3[n]; Vector3 c = Vector3.zero, nm = Vector3.zero; var nr = src.normals;
            for (int i = 0; i < n; i++) { w[i] = t.TransformPoint(v[i]); c += w[i]; if (nr.Length == n) nm += t.TransformDirection(nr[i]); } c /= n; nm.y = 0;
            var outD = clumps && nm.sqrMagnitude > 1e-6f ? nm.normalized : new Vector3(c.x, 0, c.z).normalized; var nv = new Vector3[n]; var uv = src.uv; var u2 = new Vector2[n];
            float sc = clumps ? .92f : .8f, push = clumps ? .18f : .6f;
            for (int i = 0; i < n; i++)
            {
                var d = w[i] - new Vector3(c.x, w[i].y, c.z); var p = new Vector3(c.x, w[i].y, c.z) + d * sc + outD * push;
                nv[i] = t.InverseTransformPoint(p); if (uv.Length == n) u2[i] = clumps ? new Vector2(uv[i].x * .5f, uv[i].y * .8f) : new Vector2(uv[i].x * 1.6f + .37f, uv[i].y * 1.3f);
            }
            var m = new Mesh { name = "kosk_kiht", indexFormat = IndexFormat.UInt32 }; m.vertices = nv; m.uv = u2; m.colors = src.colors; m.normals = src.normals;
            m.subMeshCount = src.subMeshCount; for (int s = 0; s < src.subMeshCount; s++) m.SetTriangles(src.GetTriangles(s), s); m.RecalculateBounds();
            if (foamTall2 == null) { foamTall2 = Mats.ParticleAlpha(new Color(1, 1, 1, .75f)); foamTall2.SetTexture("_BaseMap", FallTex(.5f, .95f, .85f)); foamTall2.renderQueue = 3006; }
            if (clumps && foamClump == null) { foamClump = Mats.ParticleAlpha(Color.white); foamClump.SetTexture("_BaseMap", ClumpTex()); foamClump.renderQueue = 3006; }
            var go = new GameObject(clumps ? "kosk_vaht" : "kosk_kiht"); go.transform.SetParent(t, false);
            go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = clumps ? foamClump : foamTall2; r.shadowCastingMode = ShadowCastingMode.Off;
            TwoSide(m);
        }
        /// ilu 15: servakose ülaserva (kus vesi üle serva kaldub) väike pihustus
        void TopSpray(Mesh m, Transform t)
        {   // ilu 17: emitter huule serval (FallMesh LastLip – enne oli järve pinnal −2 m = maa/vee all, ei paistnud), kogu huule laiuses
            if (Env.Hide("koskudu")) return;
            var c = LastLip + LastOut * .5f + Vector3.up * .5f; TallTops.Add(LastLip);
            var go = new GameObject("kose_pihustus"); go.transform.SetParent(transform, false); go.transform.position = c;
            go.transform.rotation = Quaternion.LookRotation(LastOut, Vector3.up);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var mn = ps.main; mn.loop = true; mn.prewarm = true; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            mn.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 2f); mn.startSize = new ParticleSystem.MinMaxCurve(4f, 8f); mn.startColor = new Color(1, 1, 1, .5f); mn.maxParticles = 90; mn.gravityModifier = .15f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(Mathf.Max(3, LastLipW * .9f), 1.5f, 2f); // x = huule laius (lokaalne x = ax)
            var em = ps.emission; em.rateOverTime = 30;
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(0, 1) }); col.color = gr;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.5f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mats.ParticleAlpha(Color.white); r.sharedMaterial.renderQueue = 3007; r.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
            Debug.Log("[K] kose pihustus " + c.ToString("0") + " laius " + LastLipW.ToString("0") + " m");
        }
        static long Key(int x, int z) { return ((long)x << 32) ^ (uint)z; }

        // ---------- suured GLB-d ----------
        readonly HashSet<Material> lit = new HashSet<Material>();
        readonly HashSet<Mesh> twoSided = new HashSet<Mesh>(), splitDone = new HashSet<Mesh>(); readonly List<Vector4> foot = new List<Vector4>(); readonly List<Transform> footT = new List<Transform>(); Material cobble, stairStone; int topsSplit;
        /// tekstuuri kontrast väiksemaks (tumedad vuugid heledamaks) + toon + heledus: px = (lerp(keskm + (px − keskm)·k, toon, t))·mul
        /// sama lähtetekstuur + reegel → üks uus tekstuur (mälu)
        readonly Dictionary<string, Texture2D> recol = new Dictionary<string, Texture2D>(); public int Recolored; bool packToned;
        bool Recolor(Material m, float k, Color mul, Color tint, float t, float det = 0)
        {
            if (packToned) return true; // pakk on juba toonitud (info.json "toonitud": true)
            var src = m.GetTexture("_BaseMap") as Texture2D; if (src == null) return false;
            string key = src.GetInstanceID() + "|" + k + mul + tint + t + "|" + det; Texture2D tx;
            if (recQ != null && !recol.ContainsKey(key))
            {   // ilu 56x: arvutus hiljem paralleelselt (RecFlush), materjal saab tekstuuri siis
                RecJob j; if (!recJ.TryGetValue(key, out j)) { Color32[] sp0; try { sp0 = src.GetPixels32(); } catch { return false; } j = new RecJob { key = key, src = src, sp = sp0, w = src.width, h = src.height, k = k, mul = mul, tint = tint, t = t, det = det }; recJ[key] = j; recQ.Add(j); }
                j.mats.Add(m); return true;
            }
            if (!recol.TryGetValue(key, out tx))
            {
                Color32[] sp; try { sp = src.GetPixels32(); } catch { return false; }
                long sr = 0, sg = 0, sb = 0; for (int i = 0; i < sp.Length; i += 7) { sr += sp[i].r; sg += sp[i].g; sb += sp[i].b; } // keskmine hõredalt (kiire)
                int nS = (sp.Length + 6) / 7; float mr = sr / (float)nS, mg = sg / (float)nS, mb = sb / (float)nS, ml = Mathf.Max(12, mr * .3f + mg * .59f + mb * .11f);
                // värvitabel 256 heleduse kohta ei sobi (toon sõltub kanalist) → täisarvuline arvutus kanali kaupa
                float ar = (1 - t) * k * mul.r, ag = (1 - t) * k * mul.g, ab = (1 - t) * k * mul.b;
                float cr = (1 - t) * mr * (1 - k) * mul.r, cg = (1 - t) * mg * (1 - k) * mul.g, cb = (1 - t) * mb * (1 - k) * mul.b;
                float tr = t * tint.r * mul.r * 255 / ml, tg = t * tint.g * mul.g * 255 / ml, tb = t * tint.b * mul.b * 255 / ml; // toon × heledus/keskmine (0–255)
                for (int i = 0; i < sp.Length; i++)
                {
                    var c = sp[i]; float l = (mr + (c.r - mr) * k) * .3f + (mg + (c.g - mg) * k) * .59f + (mb + (c.b - mb) * k) * .11f;
                    int r = (int)(c.r * ar + cr + l * tr), g = (int)(c.g * ag + cg + l * tg), b = (int)(c.b * ab + cb + l * tb);
                    sp[i] = new Color32((byte)(r > 255 ? 255 : r), (byte)(g > 255 ? 255 : g), (byte)(b > 255 ? 255 : b), c.a);
                }
                if (det > 0) DetailMix(sp, src.width, src.height, det);
                tx = new Texture2D(src.width, src.height, TextureFormat.RGBA32, true) { wrapMode = src.wrapMode, filterMode = src.filterMode, anisoLevel = 4, name = src.name + "_hele" };
                tx.SetPixels32(sp); tx.Apply(true, true); recol[key] = tx; Recolored++;
            }
            m.SetTexture("_BaseMap", tx); return true;
        }
        class RecJob { public string key; public Texture2D src; public Color32[] sp; public int w, h; public float k, t, det; public Color mul, tint; public readonly List<Material> mats = new List<Material>(); }
        List<RecJob> recQ; readonly Dictionary<string, RecJob> recJ = new Dictionary<string, RecJob>();
        static void RecPix(RecJob j)
        {
            var sp = j.sp; float k = j.k, t = j.t; Color mul = j.mul, tint = j.tint;
            long sr = 0, sg = 0, sb = 0; for (int i = 0; i < sp.Length; i += 7) { sr += sp[i].r; sg += sp[i].g; sb += sp[i].b; }
            int nS = (sp.Length + 6) / 7; float mr = sr / (float)nS, mg = sg / (float)nS, mb = sb / (float)nS, ml = Mathf.Max(12, mr * .3f + mg * .59f + mb * .11f);
            float ar = (1 - t) * k * mul.r, ag = (1 - t) * k * mul.g, ab = (1 - t) * k * mul.b;
            float cr = (1 - t) * mr * (1 - k) * mul.r, cg = (1 - t) * mg * (1 - k) * mul.g, cb = (1 - t) * mb * (1 - k) * mul.b;
            float tr = t * tint.r * mul.r * 255 / ml, tg = t * tint.g * mul.g * 255 / ml, tb = t * tint.b * mul.b * 255 / ml;
            for (int i = 0; i < sp.Length; i++)
            {
                var c = sp[i]; float l = (mr + (c.r - mr) * k) * .3f + (mg + (c.g - mg) * k) * .59f + (mb + (c.b - mb) * k) * .11f;
                int r = (int)(c.r * ar + cr + l * tr), g = (int)(c.g * ag + cg + l * tg), b = (int)(c.b * ab + cb + l * tb);
                sp[i] = new Color32((byte)(r > 255 ? 255 : r), (byte)(g > 255 ? 255 : g), (byte)(b > 255 ? 255 : b), c.a);
            }
            if (j.det > 0) DetailMix(sp, j.w, j.h, j.det); // lõimes: ainult massiivid (Unity API ainult põhilõimes)
        }
        /// ilu 56x (laadimisaeg): kõik tooni-tööd korraga – pikslid paralleelselt (lõimed), tekstuurid põhilõimes. Lipp paratoon
        void RecFlush(string nm)
        {
            if (recQ == null) return; var q = recQ; recQ = null; if (q.Count == 0) return; var sw = System.Diagnostics.Stopwatch.StartNew();
            System.Threading.Tasks.Parallel.For(0, q.Count, i => RecPix(q[i])); long pm = sw.ElapsedMilliseconds;
            foreach (var j in q)
            {
                var tx = new Texture2D(j.src.width, j.src.height, TextureFormat.RGBA32, true) { wrapMode = j.src.wrapMode, filterMode = j.src.filterMode, anisoLevel = 4, name = j.src.name + "_hele" };
                tx.SetPixels32(j.sp); tx.Apply(true, true); recol[j.key] = tx; Recolored++; j.sp = null;
                foreach (var m in j.mats) m.SetTexture("_BaseMap", tx);
            }
            recJ.Clear(); Debug.Log("[K] aeg: toon " + nm + " " + q.Count + " tekstuuri, pikslid " + pm + " ms, tekstuurid " + (sw.ElapsedMilliseconds - pm) + " ms");
        }
        /// ilu 19: sama tekstuur 4× tihedamalt peale (heleduse kõrvalekalle, segu det) → lähedalt paistab kivi, mitte ühtlane pruun
        static void DetailMix(Color32[] sp, int W, int H, float det)
        {
            var lum = new float[sp.Length]; double sum = 0;
            for (int i = 0; i < sp.Length; i++) { lum[i] = sp[i].r * .3f + sp[i].g * .59f + sp[i].b * .11f; sum += lum[i]; }
            float mean = Mathf.Max(8, (float)(sum / sp.Length));
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; float d = (lum[((y * 4) % H) * W + (x * 4) % W] - mean) / mean, f = Mathf.Clamp(1 + det * d * 1.6f, .55f, 1.5f);
                    var c = sp[i]; sp[i] = new Color32((byte)Mathf.Min(255, c.r * f), (byte)Mathf.Min(255, c.g * f), (byte)Mathf.Min(255, c.b * f), c.a);
                }
        }
        /// ilu 40 (proov, lipp -kluba trepimajad): trepiastmetele ulatuv maja/torn kitseneb trepi poolt eemale (ilu 40c, k ≥ ~0,6) või nihkub („o“). Pakki ei muudeta – nihe tehakse laadimisel enne põrkekehi ja staatilist liitmist.
        /// Resources/Kodu2/trepimajad.json „m“: [{t, lo:[x,y,z], hi:[x,y,z], o:[dx,dz], ex}] – liigub iga võrgutükk (keevitatud kolmnurgad ühe materjali sees),
        /// mille ümbriskasti keskpunkt on lo–hi sees ja kast ise ei ulatu üle ex (y 0,3) – sama reegel mis offline otsingus (cluster2.py).
        void TrepiMajad(GameObject go)
        {
            var ta = Resources.Load<TextAsset>(RES + "trepimajad"); if (ta == null) { Debug.LogWarning("[K] trepimajad.json puudub"); return; }
            var L0 = new List<Vector3>(); var L1 = new List<Vector3>(); var O = new List<Vector3>(); var E = new List<float>(); var Tn = new List<int>(); var Uk = new List<Vector4>(); // Uk = (ux, uz, a, k)
            foreach (var o in Json.L(Json.Parse(ta.text), "m"))
            {
                if (Json.I(o, "ok", 1) == 0) { Debug.Log("[K] trepimaja T" + Json.I(o, "t") + ": ei sobi (" + Json.S(o, "miks") + ")"); continue; }
                var lo = Json.Fa(o, "lo"); var hi = Json.Fa(o, "hi"); var of = Json.Fa(o, "o"); var u = Json.Fa(o, "u"); if (lo == null || hi == null || (of == null && u == null)) continue;
                L0.Add(new Vector3(lo[0], lo[1], lo[2])); L1.Add(new Vector3(hi[0], hi[1], hi[2])); O.Add(of != null ? new Vector3(of[0], 0, of[1]) : Vector3.zero); E.Add(Json.F(o, "ex", .8f)); Tn.Add(Json.I(o, "t"));
                Uk.Add(u != null ? new Vector4(u[0], u[1], Json.F(o, "a"), Json.F(o, "k", 1)) : new Vector4(1, 0, 0, 1));
            }
            var moved = new int[L0.Count];
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                string nm = mf.name; if (!(nm.StartsWith("linn") || nm.StartsWith("Cylinder") || nm.StartsWith("Cone"))) continue;
                var ms = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>(); if (ms == null || !ms.isReadable || mr == null) continue;
                var rb = mr.bounds; bool nearB = false;
                for (int b = 0; b < L0.Count && !nearB; b++) nearB = rb.max.x > L0[b].x - 1 && rb.min.x < L1[b].x + 1 && rb.max.z > L0[b].z - 1 && rb.min.z < L1[b].z + 1 && rb.max.y > L0[b].y - 1 && rb.min.y < L1[b].y + 1;
                if (!nearB) continue;
                var t = mf.transform; var v = ms.vertices; var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = t.TransformPoint(v[i]);
                var mv = new int[v.Length]; for (int i = 0; i < mv.Length; i++) mv[i] = -1;
                var rc = new float[v.Length]; for (int i = 0; i < rc.Length; i++) rc[i] = float.NaN; // ilu 42d: väike tükk (aken, raam, palk, u-ulatus ≤ 1,6 m) liigub tervikuna – kitsendus ei lömasta aknaid
                bool rigid = !Env.Hide("majajaik");
                for (int sm = 0; sm < ms.subMeshCount; sm++)
                {
                    var tri = ms.GetTriangles(sm); if (tri.Length == 0) continue;
                    var kid = new Dictionary<long, int>(); var vid = new Dictionary<int, int>(); var par = new List<int>();
                    System.Func<int, int> idOf = vi => { int r; if (vid.TryGetValue(vi, out r)) return r; var q = w[vi];
                        long key = ((long)(Mathf.RoundToInt(q.x * 1000) + 1048576) << 42) ^ ((long)(Mathf.RoundToInt(q.y * 1000) + 1048576) << 21) ^ (long)(Mathf.RoundToInt(q.z * 1000) + 1048576);
                        if (!kid.TryGetValue(key, out r)) { r = par.Count; par.Add(r); kid[key] = r; } vid[vi] = r; return r; };
                    System.Func<int, int> find = x => { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; };
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        int a = find(idOf(tri[i])), b2 = find(idOf(tri[i + 1])), c = find(idOf(tri[i + 2]));
                        par[b2] = a; par[find(c)] = find(a);
                    }
                    var mn = new Dictionary<int, Vector3>(); var mx = new Dictionary<int, Vector3>();
                    for (int i = 0; i < tri.Length; i++)
                    {
                        int r = find(idOf(tri[i])); var q = w[tri[i]]; Vector3 m0, m1;
                        if (mn.TryGetValue(r, out m0)) { mn[r] = Vector3.Min(m0, q); mx[r] = Vector3.Max(mx[r], q); } else { mn[r] = q; mx[r] = q; }
                    }
                    var who = new Dictionary<int, int>();
                    foreach (var kv in mn)
                    {
                        Vector3 m0 = kv.Value, m1 = mx[kv.Key], c = (m0 + m1) * .5f;
                        for (int b = 0; b < L0.Count; b++)
                        {
                            Vector3 lo = L0[b], hi = L1[b], ex = new Vector3(E[b], .3f, E[b]);
                            if (c.x < lo.x || c.y < lo.y || c.z < lo.z || c.x > hi.x || c.y > hi.y || c.z > hi.z) continue;
                            var l2 = lo - ex; var h2 = hi + ex;
                            if (m0.x < l2.x || m0.y < l2.y || m0.z < l2.z || m1.x > h2.x || m1.y > h2.y || m1.z > h2.z) continue;
                            who[kv.Key] = b; moved[b]++; break;
                        }
                    }
                    if (who.Count == 0) continue;
                    for (int i = 0; i < tri.Length; i++)
                    {
                        int r = find(idOf(tri[i])), b; if (!who.TryGetValue(r, out b)) continue; mv[tri[i]] = b;
                        if (!rigid || Uk[b].w >= .999f) continue;
                        Vector3 m0 = mn[r], m1 = mx[r]; float ux = Uk[b].x, uz = Uk[b].y, eu = Mathf.Abs(ux) * (m1.x - m0.x) + Mathf.Abs(uz) * (m1.z - m0.z);
                        if (eu <= 1.6f) { var c = (m0 + m1) * .5f + O[b]; rc[tri[i]] = c.x * ux + c.z * uz; }
                    }
                }
                bool ch = false;
                for (int i = 0; i < v.Length; i++) if (mv[i] >= 0)
                    {   // skaleerimine trepi poolt eemale ühel teljel u: s' = a + (s − a)·k (a = maja kaugem külg), kõrgus jääb
                        var q = w[i] + O[mv[i]]; var uk = Uk[mv[i]];
                        if (uk.w < .999f) { float sv = float.IsNaN(rc[i]) ? q.x * uk.x + q.z * uk.y : rc[i], d = (uk.z - sv) * (1 - uk.w); q.x += uk.x * d; q.z += uk.y * d; }
                        v[i] = t.InverseTransformPoint(q); ch = true;
                    }
                if (ch) { ms.vertices = v; ms.RecalculateBounds(); }
            }
            for (int b = 0; b < L0.Count; b++) Debug.Log("[K] trepimaja T" + Tn[b] + ": " + moved[b] + " tükki, kitsendus " + Uk[b].w.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ", nihe " + O[b].magnitude.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " m");
        }
        /// ilu 40c (varuvariant, lipp -kluba trepiaed): maja all kinni treppide ülemisse otsa kivist lillekast (trepp jääb kaunistuseks).
        /// trepimajad.json „aed“: [{t, c:[x,y,z] ülemise astme keskpunkt, d:[dx,dz] trepi suund üles, w laius}]
        void TrepiAed()
        {
            var ta = Resources.Load<TextAsset>(RES + "trepimajad"); if (ta == null) return; var A = Json.L(Json.Parse(ta.text), "aed"); if (A == null) return;
            var V = new List<Vector3>[5]; var Tr = new List<int>[5]; var UV = new List<Vector2>[5]; var NR = new List<Vector3>[5];
            for (int i = 0; i < 5; i++) { V[i] = new List<Vector3>(); Tr[i] = new List<int>(); UV[i] = new List<Vector2>(); NR[i] = new List<Vector3>(); }
            int n = 0;
            foreach (var o in A)
            {
                if (Json.I(o, "tm", 0) == 1 && Env.On("trepimajad")) continue; // maja kitsendatud → trepp käidav, lillekasti pole vaja
                var c = Json.Fa(o, "c"); var d = Json.Fa(o, "d"); if (c == null || d == null) continue; float w = Mathf.Clamp(Json.F(o, "w", 2.4f), 1.2f, 4f); int t = Json.I(o, "t");
                var u = new Vector3(d[0], 0, d[1]).normalized; var sd = new Vector3(-u.z, 0, u.x); var C = new Vector3(c[0], c[1], c[2]) + u * .55f;
                float hw = w * .5f, hd = .45f, y0 = C.y - .05f, y1 = C.y + .6f, th = .14f;
                System.Func<float, float, Vector3> P = (a, b) => C + sd * a + u * b;
                // kivist äär (4 seina) + põhi
                Block(new[] { P(-hw, -hd), P(hw, -hd), P(hw, -hd + th), P(-hw, -hd + th) }, new[] { y1, y1, y1, y1 }, y1 - y0, V[0], Tr[0], UV[0], NR[0]);
                Block(new[] { P(-hw, hd - th), P(hw, hd - th), P(hw, hd), P(-hw, hd) }, new[] { y1, y1, y1, y1 }, y1 - y0, V[0], Tr[0], UV[0], NR[0]);
                Block(new[] { P(-hw, -hd + th), P(-hw + th, -hd + th), P(-hw + th, hd - th), P(-hw, hd - th) }, new[] { y1, y1, y1, y1 }, y1 - y0, V[0], Tr[0], UV[0], NR[0]);
                Block(new[] { P(hw - th, -hd + th), P(hw, -hd + th), P(hw, hd - th), P(hw - th, hd - th) }, new[] { y1, y1, y1, y1 }, y1 - y0, V[0], Tr[0], UV[0], NR[0]);
                float ys = y1 - .08f; Block(new[] { P(-hw + th, -hd + th), P(hw - th, -hd + th), P(hw - th, hd - th), P(-hw + th, hd - th) }, new[] { ys, ys, ys, ys }, ys - y0, V[1], Tr[1], UV[1], NR[1]);
                // ilu 42d: taimed = mängu enda ümarad põõsad ja õiekobarad (Objects → AedPlants), mitte kuubikud (Minecrafti hekk, O-originaalsus)
                aedPl.Add(new Vector4(C.x, ys, C.z, hw - th)); aedU.Add(u);
                n++; Debug.Log("[K] trepiaed T" + t + ": lillekast " + w.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " m");
            }
            if (n == 0) return;
            var mats = new[] { stairStone != null ? stairStone : cobble, Mats.Lit(U.Hex("#5a3f2a"), .05f), Mats.Lit(U.Hex("#4f8f3a"), .1f), Mats.Lit(U.Hex("#f2a7c9"), .2f), Mats.Lit(U.Hex("#ffe36b"), .2f) };
            for (int i = 0; i < 5; i++)
            {
                if (V[i].Count == 0) continue;
                var m = new Mesh { name = "trepiaed" + i, indexFormat = IndexFormat.UInt32 }; m.SetVertices(V[i]); m.SetNormals(NR[i]); m.SetUVs(0, UV[i]); m.SetTriangles(Tr[i], 0); m.RecalculateBounds();
                var go = new GameObject("trepiaed" + i); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[i]; mr.shadowCastingMode = ShadowCastingMode.On;
                if (i == 0) go.AddComponent<MeshCollider>().sharedMesh = m;
            }
        }
        /// ilu 40: kaljutrepi astmetel roheline teravatipuline rohuriba = maastiku nõlvamuru tõuseb astmetest läbi (kõrguskaart 0,2 m üle astme).
        /// Maastiku tipud trepi jalajäljes lastakse astmete alumise joone alla (y ≈ 19,7 − 0,9·pv − 0,25). Pakki ei muudeta.
        void KaljuMaa(GameObject go)
        {
            Vector2 A = new Vector2(-5.55f, 120.86f), uu = new Vector2(.9489f, -.3156f), vv = new Vector2(.3175f, .9483f); int n = 0;
bool side = !Env.Hide("kaljumaaserv");             float floor = Env.Hide("kaljumaapohi") ? -99f : 1.55f; // ilu 47: trepi jalam (pv ≈ 22, maa y ≈ 1,8) – edasi ei kaevata auku (roheline viltu nelinurk trepi all)
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var ms = mf.sharedMesh; if (ms == null || !ms.isReadable) continue; var t = mf.transform;
                var mr0 = mf.GetComponent<Renderer>(); if (mr0 != null) { var rb = mr0.bounds; if (rb.max.x < -12 || rb.min.x > 10 || rb.max.z < 115 || rb.min.z > 146) continue; }
                var v = ms.vertices; bool ch = false;
                for (int i = 0; i < v.Length; i++)
                {
                    var w = t.TransformPoint(v[i]); var d = new Vector2(w.x, w.z) - A; float pu = Vector2.Dot(d, uu), pv = Vector2.Dot(d, vv);
                    if (pu < (side ? -.27f : -.6f) || pu > (side ? 4.9f : 5.4f) || pv < .3f || pv > 23) continue; // ilu 48: külgseina (pu 4,78…5,05) taga maad alla ei lasta – muidu viltu rohukolmnurk kõnnitee ääre ja seina vahel
                    float lo = Mathf.Max(19.7f - .9f * pv - .25f, floor); if (w.y <= lo) continue;
                    w.y = lo; v[i] = t.InverseTransformPoint(w); ch = true; n++;
                }
                if (ch) { ms.vertices = v; ms.RecalculateBounds(); }
            }
            Debug.Log("[K] kaljutrepi maastik astmete alla: " + n + " tippu");
        }
        Material gondMast, gondTross;
        /// ilu 57zz (disain 57zy2: „2 musta diagonaalset joont lõikavad lähivaates pilti“): gondli trossid (v254, 7 cm kastid T24 jaamast 108 m alla (−25; 30; 92)) peenemaks –
        /// iga trossi (ühendatud tipud) tipud telje poole k korda (7 → ~4 cm). Lipp trossipeen.
        readonly HashSet<int> trossTehtud = new HashSet<int>();
        void TrossPeen(MeshRenderer mr, int sub, float k)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || sub >= mf.sharedMesh.subMeshCount) return;
            var m = mf.sharedMesh; if (!trossTehtud.Add(m.GetInstanceID() * 64 + sub)) return; var vs = m.vertices; var tr = m.GetTriangles(sub); var par = new Dictionary<int, int>();
            System.Func<int, int> find = null; find = x => { int p; if (!par.TryGetValue(x, out p)) { par[x] = x; return x; } if (p == x) return x; int r = find(p); par[x] = r; return r; };
            var pos = new Dictionary<Vector3Int, int>();
            foreach (int ix in tr) { var key = Vector3Int.RoundToInt(vs[ix] * 1000f); int o; if (pos.TryGetValue(key, out o)) par[find(ix)] = find(o); else { pos[key] = ix; find(ix); } }
            for (int q = 0; q < tr.Length; q += 3) { par[find(tr[q + 1])] = find(tr[q]); par[find(tr[q + 2])] = find(tr[q]); }
            var grp = new Dictionary<int, List<int>>(); foreach (int ix in new HashSet<int>(tr)) { int r = find(ix); List<int> l; if (!grp.TryGetValue(r, out l)) grp[r] = l = new List<int>(); l.Add(ix); }
            int nT = 0;
            foreach (var l in grp.Values)
            {
                Vector3 c = Vector3.zero; foreach (int ix in l) c += vs[ix]; c /= l.Count; Vector3 a = Vector3.zero; float best = 0;
                foreach (int ix in l) { var d = vs[ix] - c; if (d.sqrMagnitude > best) { best = d.sqrMagnitude; a = d; } }
                if (best < 25f) continue; a.Normalize(); nT++;
                foreach (int ix in l) { var d = vs[ix] - c; var r = d - a * Vector3.Dot(d, a); vs[ix] = vs[ix] - r * (1f - k); }
            }
            m.vertices = vs; m.RecalculateBounds(); Debug.Log("[K] gondli trossid peenemaks: " + nT + " trossi × " + k.ToString("0.00"));
        }
        /// ilu 48: maastiku „maa“ sõlme normaalid kokku (sama koht, ka eri materjalid), kui tahkude nurk ≤ 55° – kaljuservad jäävad teravaks
        void MaaSile(GameObject go)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); int nv = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.gameObject.name != "maa") continue; var ms = mf.sharedMesh; if (ms == null || !ms.isReadable) continue;
                var v = ms.vertices; var n0 = ms.normals; if (n0.Length != v.Length) continue; var tri = ms.triangles;
                var key = new int[v.Length]; var kd = new Dictionary<Vector3Int, int>(v.Length);
                for (int i = 0; i < v.Length; i++) { var q = new Vector3Int(Mathf.RoundToInt(v[i].x * 200), Mathf.RoundToInt(v[i].y * 200), Mathf.RoundToInt(v[i].z * 200)); int k; if (!kd.TryGetValue(q, out k)) { k = kd.Count; kd[q] = k; } key[i] = k; }
                var fl = new List<Vector3>[kd.Count];
                for (int f = 0; f + 2 < tri.Length; f += 3)
                {
                    var fn = Vector3.Cross(v[tri[f + 1]] - v[tri[f]], v[tri[f + 2]] - v[tri[f]]); if (fn.sqrMagnitude < 1e-10f) continue;
                    for (int j = 0; j < 3; j++) { int k = key[tri[f + j]]; if (fl[k] == null) fl[k] = new List<Vector3>(6); fl[k].Add(fn); }
                }
                var nn = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    var l = fl[key[i]]; var o = n0[i]; if (l == null) { nn[i] = o; continue; }
                    var sum = Vector3.zero; foreach (var fn in l) if (Vector3.Dot(fn.normalized, o) > .57f) sum += fn;
                    nn[i] = sum.sqrMagnitude > 1e-12f ? sum.normalized : o; nv++;
                }
                ms.normals = nn;
            }
            Debug.Log("[K] maastik sujuvaks: " + nv + " tippu, " + sw.ElapsedMilliseconds + " ms");
        }
        void Big(string name, bool collide)
        {
            var ta = Resources.Load<TextAsset>(RES + name); if (ta == null) { Debug.LogWarning("[K] puudub " + name); return; }
            var swB = System.Diagnostics.Stopwatch.StartNew(); var tB = new System.Text.StringBuilder("[K] aeg: " + name); System.Action<string> lapB = nm => { tB.Append(" | ").Append(nm).Append(' ').Append(swB.ElapsedMilliseconds); swB.Reset(); swB.Start(); }; // ilu 56u: laadimise jaotus (ehitis 4,4 s)
            var g = new Glb(ta.bytes) { IgnoreVertexColor = true }; Resources.UnloadAsset(ta); lapB("glb");
            var go = g.Spawn(transform, name, 0, null, null, false, true); lapB("spawn");
            if (!collide && !Env.Hide("kaljumaa")) KaljuMaa(go); if (!collide && !Env.Hide("maasile")) MaaSile(go); if (!collide && !Env.Hide("labikaik") && name == "maastik") { LabiLoige(go); lkMaaDone = true; } // ilu 58 (O-254): T38 rada – maastiku võrk lõigatakse (m 6) // ilu 48: madalpolü maastiku tahud (kodu2_gemini esiplaan) → sujuvad normaalid // ilu 41: enne põrkekehi (muidu küpsetati maa põrkekeha uuesti, +0,4 s)
            if (collide && Env.On("trepimajad")) TrepiMajad(go); // ilu 40: proov -kluba trepimajad (vaikimisi väljas – paigutus muutub alles Otti otsusel)
            if (collide && !Env.Hide("labikaik")) { var swL = System.Diagnostics.Stopwatch.StartNew(); LabiLoige(go); lkMs = swL.ElapsedMilliseconds; if (Env.On("lkholjuv")) LkFloat(go); } // ilu 57zd: lkholjuv vaikimisi väljas (4 s laadimist 17 kolmnurga pärast), sisse -kluba lkholjuv
            if (collide && !Env.Hide("vaadiotsad")) VaadiOtsad(go); // ilu 57ze (O-252): luuderohu väädiotsad trepi kohal ära
            if (collide && !Env.Hide("kaljuaste")) { var swA = System.Diagnostics.Stopwatch.StartNew(); float ar; int na = KaljuAste(go, out ar); Debug.Log("[K] kaljukest trepiastmest läbi: ära " + na + " kolmnurka (" + ar.ToString("F0") + " m², " + swA.ElapsedMilliseconds + " ms: " + ktAeg + ")"); } // ilu 57j: muur-kalju kolmnurk torkas astmest läbi (T1 ülaosa „pulk“ = muur6 kolmnurk 1,5 m astme kohal, trepi keskelt 0,8 m)
            if (collide) { int kn = KaljuNihe(go); if (kn > 0) Debug.Log("[K] kaljukest: üleulatuvaid tippe nihutatud " + kn); int kl = KaljuLatt(go); Debug.Log("[K] kaljukest: terrassi poolt nähtamatuid tagakülgi ära " + kl); } // ilu 57l: T18 hele latt
            if (collide && ltOn) TornLoige(go); // ilu 56w (O-247): lossi keerdtrepi silinder kaljumüürist välja (enne põrkekehi) // ilu 43 (O-243): trepi kohal maja/torn → läbikäik (lõige enne põrkekehi)
            var an = go.GetComponent<GlbAnim>(); if (an != null) Destroy(an);
            int nCol = 0; lapB("lõige"); if (!Env.Hide("paratoon")) recQ = new List<RecJob>(); long colMs = 0; var pend = collide && !Env.Hide("parakeha") ? new List<KeyValuePair<GameObject, Mesh>>() : null; // ilu 56u: põrkekehad küpsetatakse paralleelselt (Physics.BakeMesh tööd), siis lisatakse
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = mr.sharedMaterials; var wet = new bool[mats.Length]; var nolvI = new List<int>(); bool any = false, killR = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (!collide && n.Contains("munakivi") && cobble == null) cobble = mats[i]; // maastiku sillutis → linnamäe terrasside pealispind
                    if (collide && n.Contains("th_v273") && !Env.Hide("lillavarras")) { killR = true; continue; } // ilu 31: lilla markiis (4 tk) lõikab läbi maja seina
                    if ((n.EndsWith("th_v19") || (n.EndsWith("th_v47") && !Env.Hide("klaas47") && mats[i].HasProperty("_BaseColor") && mats[i].GetColor("_BaseColor").maxColorComponent < .35f)) && !Env.Hide("klaas")) { if (glass == null) { glass = new Material(mats[i]) { name = "klaas" }; glass.SetColor("_BaseColor", new Color(.2f, .28f, .38f)); glass.SetFloat("_Smoothness", .82f); } mats[i] = glass; } // ilu 57z: lävi .35 (GLB alus 0,07 lineaarne → gamma ~0,29; 57v .15 ei rakendunud)
                    else if (n.EndsWith("th_v46") && !Env.Hide("klaas46") && !Env.Hide("klaas")) { if (glass46 == null) { glass46 = new Material(mats[i]) { name = "klaas46" }; glass46.SetColor("_BaseColor", new Color(.36f, .29f, .21f)); glass46.SetFloat("_Smoothness", .8f); } mats[i] = glass46; } // ilu 57z: v46 = 1660 aknapaani 1,4×0,9 m (hele kreem, robot T22 „värvimata luuk“) → soe tume klaas (kardinaga tuba) // ilu 57v: ka must v47 (T2 jalami aken, lipp klaas47); ilu 56d: tornide aknaklaas (alus 0,05 ≈ must, Gemini: sinakas peegeldav klaas) – T2 „must ruut“
                    if (n.Contains("vaht")) { mats[i] = foam; wet[i] = any = true; if (!Env.Hide("vahtvesi")) wetR.Add(new KeyValuePair<MeshRenderer, int>(mr, i)); } // ilu 56g: ka vaht (kose bassein) veekontrolli
                    else if (n.Contains("oja") || n.Contains("vesi") || n.Contains("jarv") || n.Contains("järv")) { mats[i] = water; wet[i] = any = true; if (!collide || !Env.Hide("kanalvesi")) wetR.Add(new KeyValuePair<MeshRenderer, int>(mr, i)); } // ilu 56: ka ehitise U_oja (linna kanalid, basseinid) – enne ainult maastiku vesi (1 alamvõrk)
                    else if (!collide && n.Contains("nolv_muru") && !Env.Hide("nolvmuru")) nolvI.Add(i); // ilu 49: järsk nõlvamuru = sama maapind (toonikaart + rohu detail), mitte ere ühtlane tahk
                    else if (n.Contains("maapind") && mats[i].HasProperty("_BaseMap"))
                    {
                        mats[i] = Ground(mats[i]);
                        var mf0 = mr.GetComponent<MeshFilter>(); if (mf0 != null && mf0.sharedMesh != null) PlanarUV(mf0.sharedMesh, i, mr.transform);
                    }
                    else if (n.EndsWith("th_v233") && !Env.Hide("lossiaken"))
                    {   // ilu 56y: kindluse tornide aknad (v233, 0,6 × 1,3 m) olid hallid lamedad plaadid seinal → tume aknaava (Gemini: tumedad aknad heledas kivis)
                        if (lossiAken == null) lossiAken = Env.Hide("aknaraam") ? Mats.Lit(U.Hex("#2a211b"), .3f) : Mats.Lit(U.Hex("#1c2636"), .72f); mats[i] = lossiAken; if (!Env.Hide("aknaraam")) AknaKogu(mr, i); // ilu 56z: tume sinakas klaas nagu linnamajade akendel; ilu 57: aknad kogutakse kohe (hiljem on võrk staatiliselt liidetud, loetamatu)
                    }
                    else if (collide && (n.EndsWith("th_v253") || n.EndsWith("th_v252") || n.EndsWith("th_v254")) && !Env.Hide("gondel"))
                    {   // ilu 47: gondliraja mast (v253) ja trossid (v252/v254) olid metall 0,6–0,8 → peegeldas taevast valgeks „võremastiks“ → tumepruun puit, trossid tumedad, metall 0
                        if (n.EndsWith("th_v253")) { if (gondMast == null) gondMast = Mats.Lit(U.Hex("#5e4532"), .12f); mats[i] = gondMast; }
                        else { if (gondTross == null) gondTross = Mats.Lit(U.Hex("#2e2925"), .2f); mats[i] = gondTross; if (n.EndsWith("th_v254") && !Env.Hide("trossipeen")) TrossPeen(mr, i, .55f); }
                    }
                    else if (mats[i] != null && mats[i].HasProperty("_BaseColor") && !lit.Contains(mats[i]))
                    {   // heledus tekstuuri pikslitesse (lihv 18: _BaseColor > 1 ei mõjunud); Gemini: hele soe kivi, kreemjad majad
                        lit.Add(mats[i]); bool ok = true;
                        // lihv 29 (Gemini): linnamägi hele beež-hall kivi, mitte pruun-oranž → toon hall-beež (t = küllastus maha; toon on absoluutne värv, mul ≈ 1,1 – keskmine ≈ (186,171,143))
                        if (n.Contains("kiviplokk")) ok = kt2 ? Recolor(mats[i], .6f, new Color(1, 1, 1), new Color(.8f, .71f, .58f), .65f) : Recolor(mats[i], .6f, new Color(1.15f, 1.15f, 1.15f), new Color(.88f, .76f, .56f), .6f); // ilu 12: hall-beež (kt2) // ilu 11: beežim, vähem küllastust; ilu 4: kuldne liivakivi (Gemini), mitte porune pruun
                        else if (n.Contains("kivisein")) ok = kt2 ? Recolor(mats[i], .65f, new Color(1, 1, 1), new Color(.8f, .72f, .6f), .65f) : Recolor(mats[i], .65f, new Color(1.12f, 1.12f, 1.12f), new Color(.86f, .76f, .6f), .55f);
                        else if (n.Contains("kalju") && !n.Contains("pohi") && collide)
                        {
                            if (muurDark == null && !Env.Hide("muurivari")) { muurDark = new Material(mats[i]) { name = mats[i].name + "_vari" }; Recolor(muurDark, .7f, new Color(1, 1, 1), new Color(.6f, .5f, .37f), .5f); } // ilu 11: astangu alumine osa tumedam
                            ok = kt2 ? Recolor(mats[i], .7f, new Color(1, 1, 1), new Color(.76f, .67f, .55f), .65f) : Recolor(mats[i], .7f, new Color(1.05f, 1.05f, 1.05f), new Color(.84f, .72f, .52f), .5f);
                            RockDetail(mats[i], 3); RockDetail(muurDark, 3);
                        } // linnamäe terrassimüürid (muur0–7): soe kuldne liivakivi
                        else if (n.Contains("kalju") && !n.Contains("pohi"))
                        {
                            if (!n.Contains("nolv") && hillRock == null && !Env.Hide("magikuld")) { hillRock = new Material(mats[i]) { name = mats[i].name + "_linnamagi" }; if (kt2) Recolor(hillRock, .7f, new Color(1, 1, 1), new Color(.76f, .67f, .55f), .65f, kd ? .3f : 0); else Recolor(hillRock, .7f, new Color(1.05f, 1.05f, 1.05f), new Color(.84f, .72f, .52f), .5f); } // ilu 5: linnamäe enda kalju = muuridega sama kuldne liivakivi
                            if (kd && !n.Contains("nolv") && rockDark == null)
                            {   // ilu 19: alumine/ülemine toon – algtekstuurist (Recolor väljund pole loetav)
                                rockDark = new Material(mats[i]) { name = mats[i].name + "_alt" }; Recolor(rockDark, 1.1f, new Color(.65f, .65f, .68f), new Color(.5f, .48f, .44f), .38f, .3f); rockDark.SetFloat("_Smoothness", .38f);
                                rockLight = new Material(mats[i]) { name = mats[i].name + "_ylt" }; Recolor(rockLight, 1.1f, new Color(1f, .98f, .95f), new Color(.6f, .58f, .52f), .38f, .3f);
                            }
                            RockDetail(hillRock, 4); RockDetail(rockDark, 4); RockDetail(rockLight, 4);
                            ok = kd ? Recolor(mats[i], 1.1f, new Color(.88f, .88f, .88f), new Color(.55f, .53f, .48f), .38f, .3f) : Recolor(mats[i], .7f, new Color(.86f, .86f, .86f), new Color(.55f, .53f, .48f), .55f); RockDetail(mats[i], 4); if (!n.Contains("nolv") && cliffMat == null) cliffMat = mats[i]; // ilu 19: kivi kontrast tagasi + 4× detail
                        } // ilu 3a: maastiku kalju tumedam ja külmem hall-pruun (kaugvaates ei paista liivatriipudena)
                        else if ((n.Contains("puit_vana") || n.Contains("th_puit_")) && !n.Contains("varv")) ok = Recolor(mats[i], .7f, new Color(1.15f, 1.15f, 1.15f), new Color(.62f, .55f, .47f), .5f); // oranž puit → hall-pruun
                        else if (n.Contains("serv_kihid") && !Env.Hide("saareserv")) ok = Recolor(mats[i], .9f, new Color(1.05f, 1.05f, 1.05f), new Color(.76f, .72f, .64f), .7f); // ilu 28: servamüür hele hall-beež (Gemini), mitte tumepruun
                        else if (n.Contains("serv_rohi") && !Env.Hide("saareserv") && !Env.Hide("servarohi")) ok = EdgeGrass(mats[i]); // ilu 28: üle ääre rippuv rohi heledam + ei haihu kaugelt (mipi alfa)
                        else if (!collide && n == "u_liiv" && !Env.Hide("kallasliiv")) ok = Recolor(mats[i], .8f, new Color(1.1f, 1.1f, 1.1f), new Color(.8f, .74f, .58f), .7f); // ilu 31: kallas hele liiv (enne tume pruun mullariba)
                        else if (n.Contains("munakivi") && !Env.Hide("munatoon")) ok = Recolor(mats[i], .9f, new Color(1.12f, 1.12f, 1.12f), new Color(.64f, .6f, .54f), .65f); // ilu 27: platsid hele soe hall (Gemini), kaugelt ~ .62/.57/.49
                        else if (n.Contains("krohv")) ok = Recolor(mats[i], .7f, new Color(1.08f, 1.08f, 1.08f), new Color(.96f, .92f, .84f), .5f); // krohv → kreem/valge
                        else if (collide) mats[i].SetColor("_BaseColor", mats[i].GetColor("_BaseColor") * 1.18f);
                        if (!ok) Debug.Log("[K] hele EI SAANUD: " + mats[i].name);
                    }
                }
                if (collide && muurDark != null && mr.name.StartsWith("muur"))
                {
                    var mfW = mr.GetComponent<MeshFilter>(); var msW = mfW != null ? mfW.sharedMesh : null;
                    if (msW != null) for (int s0 = 0; s0 < mats.Length && s0 < msW.subMeshCount; s0++)
                            if (mats[s0] != null && mats[s0] != muurDark && mats[s0].name.ToLowerInvariant().Contains("kalju") && WallFoot(msW, s0, mr.transform))
                            { var nm5 = new Material[mats.Length + 1]; mats.CopyTo(nm5, 0); nm5[mats.Length] = muurDark; var wet5 = new bool[wet.Length + 1]; wet.CopyTo(wet5, 0); mats = nm5; wet = wet5; break; }
                }
                if (collide && cobble != null)
                {   // linnamäe terrassid: kiviploki ülemine pind nägi telefonis välja nagu paljas liiv → sillutis (maailma-UV nagu maastiku munakivi)
                    var mfT = mr.GetComponent<MeshFilter>(); var msT = mfT != null ? mfT.sharedMesh : null;
                    if (msT != null && splitDone.Add(msT)) // ilu 13: oma hulk (enne twoSided → kosed jäid FallMesh/TwoSide'ita = nähtamatud)
                        for (int s0 = 0; s0 < mats.Length && s0 < msT.subMeshCount; s0++)
                            if (mats[s0] != null && mats[s0].name.ToLowerInvariant().Contains("kiviplokk") && SplitTops(msT, s0, mr.transform, ground != null && mr.name.StartsWith("muur") && !Env.Hide("terrassiriba") ? 3.6f : 0, out bool gr)) // ilu 10: riba laiem (2,7–4,5 m), ülalt nähtav vööt
                            {   // ilu 4: terrassi välisserv roheline riba (Gemini: rohelised astmed), muu sillutis
                                int add = 1; var nm2 = new Material[mats.Length + add]; mats.CopyTo(nm2, 0); nm2[mats.Length] = cobble;
                                var wet2 = new bool[wet.Length + add]; wet.CopyTo(wet2, 0); mats = nm2; wet = wet2; break;
                            }
                }
                if (!collide && ground != null && mr.name != "pohi")
                {   // ilu 3: maastiku kalju – päris normaalid (püstine sein ei paista lamedana) + rohukate rõhtsamatel servadel
                    var mfK = mr.GetComponent<MeshFilter>(); var msK = mfK != null ? mfK.sharedMesh : null;
                    var ks = new List<int>(); var kn = new List<int>();
                    if (msK != null) for (int s0 = 0; s0 < mats.Length && s0 < msK.subMeshCount; s0++)
                            if (mats[s0] != null && mats[s0] != ground) { string n0 = mats[s0].name.ToLowerInvariant(); if (n0.Contains("kalju") && !n0.Contains("pohi")) { ks.Add(s0); if (n0.Contains("nolv")) kn.Add(s0); } }
                    if (ks.Count > 0)
                    {
                        var swK = System.Diagnostics.Stopwatch.StartNew();
                        if (!Env.Hide("kaljunormaal")) { if (kd) CliffNormals2(msK, ks); else CliffNormals(msK, ks); }
                        if (!Env.Hide("kaljuuv")) { if (kd && !Env.Hide("kaljuuv2")) BoxUV2(msK, ks, mr.transform); else BoxUV(msK, ks, mr.transform); } // ilu 13: püstine kalju ei veni (pakis UV ülalt → sein ühtlane pruun)
                        var bk = kd ? CliffBucket(msK, ks, mr.transform) : null;
                        int hs = -1; foreach (int s1 in ks) if (!kn.Contains(s1)) { hs = s1; break; }
                        if (!Env.Hide("kaljusammal") && MossTops(msK, ks, mr.transform, Env.Hide("nolvsammal") ? null : kn, bk)) { var nm3 = new Material[mats.Length + 1]; mats.CopyTo(nm3, 0); nm3[mats.Length] = ground; var wet3 = new bool[wet.Length + 1]; wet.CopyTo(wet3, 0); mats = nm3; wet = wet3; }
                        if (hillRock != null && hs >= 0 && HillSplit(msK, hs, mr.transform)) { var nm4 = new Material[mats.Length + 1]; mats.CopyTo(nm4, 0); nm4[mats.Length] = hillRock; var wet4 = new bool[wet.Length + 1]; wet.CopyTo(wet4, 0); mats = nm4; wet = wet4; }
                        if (kd && hs >= 0 && mats[hs] != null && !Env.Hide("kaljutoon") && (Look.I == null || Look.I.Quality >= 2)) // ilu 20: ainult KÕRGE (2 lisaalammeshi)
                        {   // ilu 19: kalju alumine osa tumedam/niiskem, ülemine heledam (2 lisamaterjali sama tekstuuriga)
                            if (rockDark != null && rockLight != null && CliffBands(msK, hs, mr.transform, bk)) { int L0 = mats.Length; var nm5 = new Material[L0 + 2]; mats.CopyTo(nm5, 0); nm5[L0] = rockDark; nm5[L0 + 1] = rockLight; var wet5 = new bool[wet.Length + 2]; wet.CopyTo(wet5, 0); mats = nm5; wet = wet5; }
                        }
                        Debug.Log("[K] aeg: kalju töötlus " + mr.name + " " + swK.ElapsedMilliseconds + " ms");
                    }
                    if (msK != null) CollectCobble(msK, mats, mr.transform);
                }
                if (!collide && mr.name != "pohi" && !Env.Hide("maakeha"))
                {   // kaamera ei lähe kalju/mulla sisse (robot 2: kaader täis pruuni kaljut): maastikule põrkekeha kaamera kihil
                    var mfC = mr.GetComponent<MeshFilter>(); var swC = System.Diagnostics.Stopwatch.StartNew();
                    if (mfC != null && mfC.sharedMesh != null) { mr.gameObject.layer = TerrainLayer; mr.gameObject.AddComponent<MeshCollider>().sharedMesh = mfC.sharedMesh; nCol++; }
                    if (swC.ElapsedMilliseconds > 50) Debug.Log("[K] aeg: põrkekeha " + mr.name + " " + swC.ElapsedMilliseconds + " ms");
                }
                if (waterV2 && any)
                {   // ilu 31: vee UV = saare tasand (kaldavärv põhitekstuuris); segavõrgud (vesi + muu) jäävad vana vee peale
                    bool allW = true; for (int i = 0; i < mats.Length; i++) if (mats[i] != water) allW = false;
                    var mfW2 = mr.GetComponent<MeshFilter>();
                    if (allW && mfW2 != null && mfW2.sharedMesh != null && mfW2.sharedMesh.isReadable) { if (wDone.Add(mfW2.sharedMesh)) WaterUV(mfW2.sharedMesh, mr.transform); }
                    else for (int i = 0; i < mats.Length; i++) if (mats[i] == water) mats[i] = waterOld;
                }
                if (!collide && !waterV2 && mr.name == "vesi" && !Env.Hide("vesimadal"))
                {   // ilu 28: kalda ääres 3–5 m hele valkjas madalik (Gemini)
                    var mfV = mr.GetComponent<MeshFilter>(); if (mfV != null && mfV.sharedMesh != null) ShoreRibbon(mfV.sharedMesh, mr.transform);
                }
                if (mr.name == "pohi")
                {   // saare alumine kalju oli ~37° kaldu (kaamera vaatab ~40° alla) → serva taha peidus; 2,1× sügavamaks = järsk kihiline külg pilvedesse
                    var mfP = mr.GetComponent<MeshFilter>();
                    if (mfP != null && mfP.sharedMesh != null) Deepen(mfP.sharedMesh, mr.transform, -26, 2.1f); // alates servavoo põhjast (−25): muidu vahe kihilise serva ja põhja vahel
                    if (mfP != null && mfP.sharedMesh != null && !Env.Hide("saareserv")) { IslandSide(mfP.sharedMesh, mr.transform); var sm = StrataMat(); for (int i = 0; i < mats.Length; i++) mats[i] = sm; }
                }
                if (any && mats.Length == 1 && mats[0] == foam)
                {   // joad: triibuline poolläbipaistev vesi, kõrged serva kosed laienevad alla ja sulavad pilvedesse; kahepoolsed
                    var mfF = mr.GetComponent<MeshFilter>();
                    if (mfF != null && mfF.sharedMesh != null && twoSided.Add(mfF.sharedMesh))
                    {
                        bool tallF = FallMesh(mfF.sharedMesh, mr.transform);
                        KoskTrepp(mfF.sharedMesh, mr.transform); // ilu 44c: kosk ei voola trepile; ilu 46: PÄRAST FallMesh'i (tükeldus/laienemine viis T3 kose jala trepile – robot „allikas.009 trepil T3“)
                        if (tallF) { mats[0] = foamTall; if (!Env.Hide("koskkiht") && (Look.I == null || Look.I.Quality >= 2)) FallLayer(mfF.sharedMesh, mr.transform); TopSpray(mfF.sharedMesh, mr.transform); } // ilu 15: teine kiht ainult KÕRGE // serva kosk: ülal särav ja läbipaistmatu (Gemini); ilu 14: teine kitsam kiht teise kiirusega
                        else { FallFoot(mfF.sharedMesh, mr.transform); if (!Env.Hide("koskvaht") && mfF.sharedMesh.bounds.size.y > 14) FallLayer(mfF.sharedMesh, mr.transform, true); } // ilu 15: suurematel kosedel kiiremad vahulaigud
                        TwoSide(mfF.sharedMesh);
                    }
                }
                if (killR) { mr.gameObject.SetActive(false); Destroy(mr.gameObject); continue; }
                if (nolvI.Count > 0 && ground != null) { var mfN = mr.GetComponent<MeshFilter>(); if (mfN != null && mfN.sharedMesh != null) foreach (int sN in nolvI) { mats[sN] = ground; PlanarUV(mfN.sharedMesh, sN, mr.transform, false); } }
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = any && mats.Length == 1 ? ShadowCastingMode.Off : collide && mr.bounds.size.magnitude > 2.5f ? ShadowCastingMode.On : ShadowCastingMode.Off; // ilu 6: väikesed asjad (laternad, detailid) varjuta – turu vaade FPS
                mr.receiveShadows = true;
                if (collide && stairStone == null && mr.name.StartsWith("trepid_th")) foreach (var m in mats) if (m != null && m.name.ToLowerInvariant().Contains("kiviplokk")) { stairStone = m; break; } // ilu 38: linnaahela sildade kivi = linnamäe trepi kivi
                if (collide && mr.name.Contains("trepid_laternad_th_kiviplokk") && !Env.Hide("kaljutrepp")) { int lf = LandingFix(mr); Debug.Log("[K] kaljutrepp: 1. astme kolmnurki " + (lf / 100) + " (×3 puuduvat astet), platsi tippe nihutatud " + (lf % 100)); }
                if (collide && mr.name.Contains("trepid_laternad_th_kiviplokk") && !Env.Hide("t38ava")) { int tf = T38Fix(mr); Debug.Log("[K] T38 ava: käsipuuplokke eemaldatud " + (tf / 1000) + " (kolmnurki " + (tf % 1000) + ")"); }
                if (collide && (mr.name == "linn224_th_v48" || mr.name == "linn224_th_v49" || mr.name == "linn224_th_v50") && !Env.Hide("kastid")) { int rn = KompAra(mr, (lo, hi) => Mathf.Abs((lo.y + hi.y) * .5f) < 1.6f && hi.x - lo.x < 1.3f && hi.y - lo.y < 1f && hi.z - lo.z < 1.3f && hi.z > -1.5f && lo.z < 2.2f); if (rn > 0) Debug.Log("[K] " + mr.name + ": kast trepi koridoris ära " + (rn / 100000) + " (T27 roheline/pruun kast)"); } // ilu 45b // ilu 46b: ka seina eendil kast (külg 1,35 m, 1,8–3 m kõrgemal)
                if (collide && mr.name == "kaljuruumid_th_kiviplokk_17" && !Env.Hide("t33plaat")) { int tp = T33Plaat(mr); Debug.Log("[K] T33 plaat 0,25 m alla (pealis 62,35 → 62,10 = w3): tippe " + tp); }
                if (collide && mr.name.StartsWith("kaljuruumid") && !Env.Hide("kaljuloige")) { int kl = KaljuLoige(mr); if (kl > 0) Debug.Log("[K] " + mr.name + ": sein trepi kõrvalt lõigatud (O-253), kolmnurki " + kl); }
                if (collide && mr.name.StartsWith("kaljuruumid") && mr.name.EndsWith("_v8") && !Env.Hide("kaljulai")) { int rn = RaudAra(mr); if (rn > 0) Debug.Log("[K] " + mr.name + ": must raudpiire treppidel ära " + (rn / 100000) + " osa (" + (rn % 100000) + " kolmnurka)"); }
                if (collide && mr.name.StartsWith("trepid") && mr.name.Contains("kiviplokk") && !Env.Hide("astmeuv")) { int su = AstmeUV(mr); if (su > 0) Debug.Log("[K] " + mr.name + ": astmeploki kõrged küljed " + (Env.Hide("astmekalju") ? "kivimustriga (ilu 57zp)" : "kaljumaterjaliga (ilu 57zq, eraldi alamvõrk)") + ", kolmnurki " + su); }
                if (collide && mr.name.StartsWith("trepid") && mr.name.Contains("kiviplokk") && !Env.Hide("kasipuud") && !Env.Hide("glbrinnatis")) { var swR = System.Diagnostics.Stopwatch.StartNew(); int rn = RinnatisAra(mr); rnMs += swR.ElapsedMilliseconds; if (Capture.Robot()) TrepKogu(mr); if (rn > 0) Debug.Log("[K] " + mr.name + ": astmeline rinnatis ära " + (rn / 100000) + " plokki (" + (rn % 100000) + " kolmnurka) → sile kivist ääris"); }
                if (!collide) continue;
                if (mr.name.StartsWith("luuderohi") && !Env.Hide("luudekeha")) continue; // ilu 38: luuderohi (110 võrku) ei ole sein – lehed seisid linnamäe treppidel ees (T15 → T18 terrass 71)
                var mesh = mr.GetComponent<MeshFilter>().sharedMesh; if (mesh == null) continue;
                Mesh cm = mesh;
                if (any)
                {   // vesi ei kanna: füüsikakeha ilma veeosadeta
                    var tri = new List<int>(); for (int s = 0; s < mesh.subMeshCount; s++) if (!wet[s]) tri.AddRange(mesh.GetTriangles(s));
                    if (tri.Count == 0) continue;
                    cm = new Mesh { indexFormat = IndexFormat.UInt32 }; cm.vertices = mesh.vertices; cm.SetTriangles(tri, 0);
                }
                if (pend != null) pend.Add(new KeyValuePair<GameObject, Mesh>(mr.gameObject, cm));
                else { var swM = System.Diagnostics.Stopwatch.StartNew(); mr.gameObject.AddComponent<MeshCollider>().sharedMesh = cm; colMs += swM.ElapsedMilliseconds; }
                nCol++;
            }
            lapB("materjalid (põrkekehad " + colMs + ")"); RecFlush(name); lapB("toon");
            if (pend != null && pend.Count > 0)
            {
                var ids = new Unity.Collections.NativeArray<int>(pend.Count, Unity.Collections.Allocator.TempJob);
                for (int i = 0; i < pend.Count; i++) ids[i] = pend[i].Value.GetInstanceID();
                Unity.Jobs.IJobParallelForExtensions.Schedule(new BakeJob { ids = ids }, pend.Count, 1).Complete(); ids.Dispose(); lapB("küpsetus " + pend.Count);
                foreach (var kv in pend) kv.Key.AddComponent<MeshCollider>().sharedMesh = kv.Value; lapB("lisamine");
            }
            if (collide && !Env.Hide("krohvkivi")) { int kk = KrohvKivi(go); if (kk > 0) Debug.Log("[K] kaljuruumide valge krohv → trepikivi: " + kk + " võrku"); } // ilu 57u
            if (collide && !Env.Hide("tornaknad")) foreach (var mr in go.GetComponentsInChildren<MeshRenderer>()) if (mr.name.Contains("krohv_251")) BoxWindows(mr, go.transform); // ilu 10: turu kõrval tühi beež torn → aknad + uks
            if (collide) { Physics.SyncTransforms(); Playground(go); } // ilu 25: enne staatilist liitmist (pärast on võrgud „Combined Mesh“, mitte loetavad)
            KoskSnap(); if (collide && Env.On("kanalmadal")) KanalMadal(go); if (collide && !Env.Hide("kanalaed")) KanalAed(go); WetGrab(); if (!Env.Hide("staatpakk")) StaticBatchingUtility.Combine(go); // ilu 56b: vee kolmnurgad enne staatilist pakkimist (pärast on võrk loetamatu → kanalid andsid 0 kolmnurka)
            if (collide) FootRings(); // ilu 56: -kpeida staatpakk = võrgud jäävad loetavaks (robot: kolmnurga-täpne kiir loetamatute „hiigelkastide“ asemel)
            lapB("järel"); Debug.Log(tB.Append(" ms").ToString());
            Debug.Log("[K] " + name + ": " + go.GetComponentsInChildren<MeshRenderer>().Length + " võrku, füüsika " + nCol + ", heledamaks tekstuure " + Recolored + ", sillutis " + topsSplit + ", terrassiriba " + edgeGreen);
        }

        struct BakeJob : Unity.Jobs.IJobParallelFor { [Unity.Collections.ReadOnly] public Unity.Collections.NativeArray<int> ids; public void Execute(int i) { Physics.BakeMesh(ids[i], false); } }

        // ---------- korduvad asjad: instantsitud, lahtrite kaupa, kaugel peidus ----------
        class Part { public Mesh mesh; public int sub; public RenderParams rp; public Matrix4x4 local; public float dist, near; }
        const float LOD = 55, FAR = 950; // kaugemal lihtsam puu (<tyyp>_lod1)
        class Cell { public Bounds b; public int vis; public readonly Dictionary<int, List<Matrix4x4>> lists = new Dictionary<int, List<Matrix4x4>>(); public readonly List<KeyValuePair<int, Matrix4x4[]>> draw = new List<KeyValuePair<int, Matrix4x4[]>>(); }
        /// ilu 57d: robot – treppide (trepid_*) maailma kolmnurgad pärast rinnatise eemaldamist (hiljem on võrk staatiliselt liidetud, loetamatu) → Capture.LattOtsi kiir vs kolmnurk
        public readonly List<Vector3> TrepT = new List<Vector3>(); public readonly List<string> TrepN = new List<string>();
        void TrepKogu(MeshRenderer mr)
        {
            var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return; var ms = mf.sharedMesh; var vv = ms.vertices; var tf = mr.transform;
            for (int sm = 0; sm < ms.subMeshCount; sm++) { var tr = ms.GetTriangles(sm); for (int i = 0; i + 2 < tr.Length; i += 3) { TrepT.Add(tf.TransformPoint(vv[tr[i]])); TrepT.Add(tf.TransformPoint(vv[tr[i + 1]])); TrepT.Add(tf.TransformPoint(vv[tr[i + 2]])); TrepN.Add(mr.name + "#" + sm + ":" + (i / 3)); } }
        }
        Material lossiAken;
        public readonly Dictionary<string, List<int>> TypeIds = new Dictionary<string, List<int>>(); public readonly List<KeyValuePair<string, Vector3>> ObjAt = new List<KeyValuePair<string, Vector3>>(); public readonly HashSet<int> ObjSkip = new HashSet<int>();
        readonly List<Part> parts = new List<Part>(); readonly Dictionary<long, Cell> cells = new Dictionary<long, Cell>(); const float CS = 32;
        Transform tplRoot;

        List<int> TypeParts(string t, Dictionary<string, List<int>> cache, out float size)
        {
            size = 1; List<int> ids;
            if (cache.TryGetValue(t, out ids)) { size = sizes[t]; return ids; }
            if (t.EndsWith(TERR))
            {   // ilu 9: terrassipõõsas = sama tüüp, aga ainult lähivõrk, nähtav ≤ 60 m, varjuta (137 põõsast maksis ~9 FPS: kaugvõrk 950 m + varjud)
                string bt = t.Substring(0, t.Length - TERR.Length); var b0 = TypeParts(bt, cache, out size); ids = new List<int>();
                foreach (var i in b0)
                {
                    var p0 = parts[i]; if (p0.near > 0) continue;
                    var rp = p0.rp; rp.shadowCastingMode = ShadowCastingMode.Off;
                    ids.Add(parts.Count); parts.Add(new Part { mesh = p0.mesh, sub = p0.sub, local = p0.local, dist = 40, near = 0, rp = rp }); // ilu 10: 40 m (turu vaade)
                }
                cache[t] = ids; sizes[t] = size; Bounds bb1; if (tbox.TryGetValue(bt, out bb1)) tbox[t] = bb1; return ids;
            }
            if (t.Length > 3 && t[t.Length - 3] == '#' && t[t.Length - 2] == 'k')
            {   // ilu 23: küla katus maja kaupa – sama mudel, katusekivi materjal 4 sooja tooni (seemne järgi)
                int kv = t[t.Length - 1] - '0'; var b0 = TypeParts(t.Substring(0, t.Length - 3), cache, out size); ids = new List<int>();
                foreach (var i in b0)
                {
                    var p0 = parts[i]; var np = new Part { mesh = p0.mesh, sub = p0.sub, local = p0.local, dist = p0.dist, near = p0.near, rp = p0.rp };
                    if (p0.rp.material != null && p0.rp.material.name.Contains("RoundTiles")) { var rp = np.rp; rp.material = RoofMat(p0.rp.material, kv); np.rp = rp; }
                    ids.Add(parts.Count); parts.Add(np);
                }
                cache[t] = ids; sizes[t] = size; return ids;
            }
            if (t.EndsWith(ROOSA))
            {   // õitsev puu: sama puu, lehed roosaks (Gemini-piltide roosad puud)
                var b0 = TypeParts(t.Substring(0, t.Length - ROOSA.Length), cache, out size); ids = new List<int>();
                foreach (var i in b0)
                {
                    var p0 = parts[i]; var np = new Part { mesh = p0.mesh, sub = p0.sub, local = p0.local, dist = p0.dist, near = p0.near, rp = p0.rp };
                    if (p0.rp.material != null && p0.rp.material.name.Contains("Leaves")) { var rp = np.rp; rp.material = Pink(p0.rp.material); np.rp = rp; }
                    ids.Add(parts.Count); parts.Add(np);
                }
                cache[t] = ids; sizes[t] = size; Bounds bb0; if (tbox.TryGetValue(t.Substring(0, t.Length - ROOSA.Length), out bb0)) tbox[t] = bb0; return ids;
            }
            ids = new List<int>(); cache[t] = ids; sizes[t] = 1;
            var ta = Resources.Load<TextAsset>(RES + "glb/" + t); if (ta == null) { Debug.LogWarning("[K] objekt puudub: " + t); return ids; }
            var g = new Glb(ta.bytes) { IgnoreVertexColor = true }; Resources.UnloadAsset(ta);
            var go = g.Spawn(tplRoot, t, 0, null, null, false, true);
            var b = new Bounds(); bool first = true; int tris = 0;
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var mtx = go.transform.worldToLocalMatrix * mr.transform.localToWorldMatrix;
                var wb = GeometryUtility.CalculateBounds(new[] { mf.sharedMesh.bounds.min, mf.sharedMesh.bounds.max }, mtx);
                if (first) { b = wb; first = false; } else b.Encapsulate(wb);
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                {
                    tris += (int)mf.sharedMesh.GetIndexCount(s) / 3;
                    var mat = mr.sharedMaterials[s]; mat.enableInstancing = true;
                    if (mat.name.Contains("Leaves") && !leafDark.Contains(mat)) { leafDark.Add(mat); if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mat.GetColor("_BaseColor") * new Color(.8f, .85f, .8f, 1)); } // mets tumedam roheline mass
                    ids.Add(parts.Count); parts.Add(new Part { mesh = mf.sharedMesh, sub = s, local = mtx, rp = new RenderParams(mat) { receiveShadows = true } });
                }
            }
            size = Mathf.Max(b.size.x, b.size.y, b.size.z); sizes[t] = size; if (!first) tbox[t] = b;
            // nähtavuse kaugus suuruse järgi; väga raske skaneeritud asi ainult lähedalt (kuni disainilõim vähendab)
            float dist = Mathf.Clamp(size * 45, 28, 420); if (tris > 15000) dist = Mathf.Min(dist, 45);
            bool shadow = size > 2.2f;
            foreach (var i in ids) { parts[i].dist = dist; var rp = parts[i].rp; rp.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; parts[i].rp = rp; }
            // madalam variant kaugele: lähedal täis, kaugel lod1
            if (!t.EndsWith("_lod1") && dist > LOD && Resources.Load<TextAsset>(RES + "glb/" + t + "_lod1") != null)
            {
                float s2; var lo = TypeParts(t + "_lod1", cache, out s2);
                foreach (var i in ids) parts[i].dist = LOD;
                foreach (var i in lo) { parts[i].near = LOD; parts[i].dist = Mathf.Max(dist, FAR); } // puud kaugele (lod1): ülevaates mets tihe nagu Gemini-pildil
                ids = new List<int>(ids); ids.AddRange(lo); cache[t] = ids;
            }
            return ids;
        }
        readonly Dictionary<string, Bounds> tbox = new Dictionary<string, Bounds>();
        // puude võrad kaamera jaoks (instantsitud puul pole põrkekeha): x, z, raadius, võra alumine ja ülemine y, tüve raadius, maapind
        struct Crown { public float x, z, r, y0, y1, tr, gy; }
        const float CC = 8; readonly Dictionary<long, List<Crown>> crowns = new Dictionary<long, List<Crown>>();
        /// kas punkt on puu (tüve või võra) sees – kaamera vedruvars (CamRig.Solid) ja kontrollrobot
        public bool InTree(Vector3 p) { return InTree(p, false, 0); }
        /// ilu 40: kaamera lähedal (≤ 2,5 m võrast) ja kaamera–Klotsu joonel olevad puud on peidus nagu markiisid → kaamera ei pea puu eest põgenema (vähem hüppeid)
        static int puuP = -1; public static bool TreeHide { get { if (puuP < 0) puuP = Env.Hide("puupeitu") ? 0 : 1; return puuP == 1; } }
        readonly List<Crown> hidC = new List<Crown>();
        /// kaamera vedruvars: peidetud puu ei sega
        public bool CamTree(Vector3 p) { return !TreeHide && InTree(p); }
        /// robot: kaamera nähtava puu sees (peidetud puu ei loe)
        public bool VisTree(Vector3 p) { return InTree(p, TreeHide, 0); }
        bool InTree(Vector3 p, bool skipHid, float pad)
        {
            int cx = Mathf.FloorToInt(p.x / CC), cz = Mathf.FloorToInt(p.z / CC); List<Crown> bl;
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                    if (crowns.TryGetValue(Key(cx + dx, cz + dz), out bl))
                        foreach (var c in bl)
                            if (CrownHas(c, p, pad) && !(skipHid && Hid(c))) return true;
            return false;
        }
        static bool CrownHas(Crown c, Vector3 p, float pad)
        {
            if (p.y < c.gy - .5f - pad || p.y > c.y1 + pad) return false;
            float ex = p.x - c.x, ez = p.z - c.z, h2 = ex * ex + ez * ez;
            if (p.y < c.y0) return h2 < (c.tr + .25f + pad) * (c.tr + .25f + pad);
            float r = c.r + pad, yc = (c.y0 + c.y1) * .5f, hy = Mathf.Max(.5f, (c.y1 - c.y0) * .5f) + pad, ey = (p.y - yc) / hy;
            return h2 / (r * r) + ey * ey < 1;
        }
        bool Hid(Crown c) { foreach (var h in hidC) if (h.x == c.x && h.z == c.z) return true; return false; }
        /// kaadri alguses: puud, mille võra on kaamerast ≤ 2,5 m või mille võrast läheb kaamera–Klotsu joon läbi
        void HideTrees(Vector3 cp, Vector3 kp)
        {
            hidC.Clear(); if (!TreeHide) return;
            for (int s = 0; s <= 6; s++)
            {
                var p = Vector3.Lerp(cp, kp, s / 7f); float pad = s == 0 ? 2.5f : .3f;
                int cx = Mathf.FloorToInt(p.x / CC), cz = Mathf.FloorToInt(p.z / CC); List<Crown> bl;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                        if (crowns.TryGetValue(Key(cx + dx, cz + dz), out bl))
                            foreach (var c in bl) if (CrownHas(c, p, pad) && !Hid(c)) hidC.Add(c);
            }
        }
        bool TreeInst(Vector3 piv)
        {
            foreach (var h in hidC) { float ex = piv.x - h.x, ez = piv.z - h.z; if (ex * ex + ez * ez < .64f && piv.y > h.gy - 1.5f && piv.y < h.y1) return true; }
            return false;
        }
        readonly Dictionary<string, float> sizes = new Dictionary<string, float>(); readonly HashSet<Material> leafDark = new HashSet<Material>();

        int vineAir, mountAir, vaatObj;
        /// ilu 57zc: seinal rippuv ese – 0,9 m piires põrkekeha 4 suunast (0,1 / 0,5 / 1,1 m kõrgusel)
        static bool MountWall(Vector3 pos, Quaternion rot)
        {
            var f = rot * Vector3.forward; f.y = 0; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward; f.Normalize(); var r = new Vector3(f.z, 0, -f.x);
            foreach (float hy in new[] { .1f, .5f, 1.1f }) foreach (var d in new[] { f, -f, r, -r }) if (Physics.Raycast(pos + Vector3.up * hy, d, .9f, NoFence, QueryTriggerInteraction.Ignore)) return true;
            return false;
        }
        /// ilu 56x: ronitaim peab olema seina/kalju vastas: 0,9 m piires põrkekeha vähemalt ühes 4 suunast (0,6 ja 2 m kõrgusel)
        static bool VineWall(Vector3 pos, Quaternion rot)
        {
            var f = rot * Vector3.forward; f.y = 0; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward; f.Normalize(); var r = new Vector3(f.z, 0, -f.x);
            foreach (float hy in new[] { .6f, 2f }) foreach (var d in new[] { f, -f, r, -r }) if (Physics.Raycast(pos + Vector3.up * hy, d, .9f, NoFence, QueryTriggerInteraction.Ignore)) return true;
            return false;
        }
        bool Put(string t, Vector3 pos, Quaternion rot, Vector3 scl, Dictionary<string, List<int>> cache)
        {
            if (TornIn(pos, .6f) || TeeIn(pos)) return false; // ilu 56w: lossi keerdtrepi sees puid/taimi ei ole; ilu 56y: kõnniteel ka mitte
            if (t.StartsWith("Prop_Vine") && !Env.Hide("ronitaimsein") && !VineWall(pos, rot)) { vineAir++; return false; }
            if (t.StartsWith("Prop_Vine") && !Env.Hide("vaadiotsad")) { int vt = VaatTrepil(pos); if (vt < 0) vt = VaatTrepil(pos - Vector3.up * 1.5f); if (vt < 0) vt = VaatTrepil(pos - Vector3.up * 3f); if (vt >= 0) { VaatLog(vt, t); vaatObj++; return false; } } // ilu 57ze (O-252)
            if ((t.StartsWith("Lantern_Wall") || t.StartsWith("WindowShutters") || t.StartsWith("Balcony") || t.StartsWith("Banner") || t.StartsWith("Window_")) && Env.On("seinataara") && !MountWall(pos, rot)) { mountAir++; return false; } // ilu 57zd: seinataara vaikimisi väljas (370 eset läks ära), sisse -kluba seinataara; ilu 57zc: seinalatern/luugid/rõdu/lipp ilma seinata (läbikäigu lõige või kaljulinn) – T23 „tala“ ja „varras“ = õhus seinalatern 1–6 m kaamerast // ilu 56x: ronitaim ilma seinata (T1 trepi kohal õhus – robot „tume latt“ alt-kaadris)
            if (!plantFree && !Env.Hide("taimereegel") && IsPlant(t)) return PutPlant(t, pos, rot, scl, cache); // ilu 44d
            if (!plantFree && !Env.Hide("puutrepil") && (t.Contains("Tree") || t.StartsWith("Pine") || t.Contains("boulder") || t.StartsWith("rock_")) && (InStair(pos, 1.6f) || StairFront(pos, .5f))) { puuTrep++; return false; } // ilu 56j2: puud/kivid ei ole taimereeglis (IsPlant) – T21 esimesel astmel CommonTree_4 (Klotsu „tüvi/kivi r 0,47“)
            float size; var ids = TypeParts(t, cache, out size); if (ids.Count == 0) return false; if (Capture.Robot()) { TypeIds[t] = ids; ObjAt.Add(new KeyValuePair<string, Vector3>(t, pos)); } // ilu 56y: robot – millise objekti oma on pildil olev asi (Capture.LattOtsi)
            var m = Matrix4x4.TRS(pos, rot, scl);
            long key = Key(Mathf.FloorToInt(pos.x / CS), Mathf.FloorToInt(pos.z / CS)) ^ ((long)putVis << 60); Cell c;
            if (!cells.TryGetValue(key, out c)) { c = new Cell { b = new Bounds(pos, Vector3.zero), vis = putVis }; cells[key] = c; }
            c.b.Encapsulate(new Bounds(pos + Vector3.up * size * .5f * scl.y, Vector3.one * size * Mathf.Max(scl.x, scl.y, scl.z)));
            foreach (var id in ids)
            {
                List<Matrix4x4> li; if (!c.lists.TryGetValue(id, out li)) { li = new List<Matrix4x4>(); c.lists[id] = li; }
                li.Add(m * parts[id].local);
            }
            // takistus: puutüvi, suur kivi
            if (t.StartsWith("Prop_Chimney")) smoke.Add(pos + rot * Vector3.up * size * scl.y);
            bool tree = t.Contains("Tree") || t.StartsWith("Pine"); bool rock = t.Contains("boulder") || t.StartsWith("rock_");
            if ((tree || rock) && (putVis != 2 || Env.Hide("tyvivale"))) // ilu 56j: algse vale koha joonis (putVis 2) ei jäta tüve takistust (T21: puu nihutati trepi eest, tüvi jäi)
            {
                float r = tree ? .45f * scl.x : size * .35f * scl.x;
                long bk = Key(Mathf.FloorToInt(pos.x / BC), Mathf.FloorToInt(pos.z / BC)); List<Vector3> bl;
                if (!block.TryGetValue(bk, out bl)) { bl = new List<Vector3>(); block[bk] = bl; }
                bl.Add(new Vector3(pos.x, r, pos.z));
                Bounds tb;
                if (tree && tbox.TryGetValue(t, out tb))
                {
                    float sx = Mathf.Max(scl.x, scl.z), cr = Mathf.Max(tb.extents.x, tb.extents.z) * sx * .8f;
                    var cw = new Crown { x = pos.x, z = pos.z, r = Mathf.Max(.6f, cr), y0 = pos.y + (tb.min.y + tb.size.y * .35f) * scl.y, y1 = pos.y + tb.max.y * scl.y, tr = r, gy = pos.y };
                    long ck = Key(Mathf.FloorToInt(pos.x / CC), Mathf.FloorToInt(pos.z / CC)); List<Crown> cl;
                    if (!crowns.TryGetValue(ck, out cl)) { cl = new List<Crown>(); crowns[ck] = cl; }
                    cl.Add(cw);
                }
            }
            return true;
        }

        // ---------- metsatukad (lihv 6): Gemini-saarel on puid palju rohkem – tukad niidul, serval põõsad, mõni roosa õitsev puu ----------
        const string ROOSA = "#roosa", TERR = "#terr";
        readonly Dictionary<Material, Material> pink = new Dictionary<Material, Material>();
        readonly Dictionary<string, Material> roofM = new Dictionary<string, Material>();
        static readonly Color[] ROOF = { new Color(.74f, .42f, .29f), new Color(.56f, .29f, .22f), new Color(.48f, .34f, .25f), new Color(.52f, .56f, .62f) }; // ilu 24: terrakota, tume pruunikas tellis, pruun, hele sinakashall kiltkivi
        Material RoofMat(Material src, int k)
        {
            string key = src.name + "#" + k; Material m; if (roofM.TryGetValue(key, out m)) return m;
            m = new Material(src) { name = key, enableInstancing = true }; m.SetTexture("_BaseMap", null); m.SetColor("_BaseColor", ROOF[Mathf.Clamp(k, 0, 3)]); roofM[key] = m; return m;
        }
        Material Pink(Material src)
        {
            Material m; if (pink.TryGetValue(src, out m)) return m;
            m = new Material(src) { name = src.name + ROOSA }; pink[src] = m;
            var t = src.GetTexture("_BaseMap") as Texture2D; Color[] sp = null;
            if (t != null) try { sp = t.GetPixels(); } catch { sp = null; }
            if (sp == null) { m.SetColor("_BaseColor", new Color(1f, .62f, .82f)); return m; }
            var px = new Color[sp.Length];
            for (int i = 0; i < sp.Length; i++)
            {
                var c = sp[i]; float l = Mathf.Clamp01((c.r * .3f + c.g * .59f + c.b * .11f) * 2.1f);
                px[i] = new Color(Mathf.Lerp(.42f, .86f, l), Mathf.Lerp(.07f, .3f, l), Mathf.Lerp(.24f, .52f, l), c.a); // tume magenta (#B0306A), mitte pastell
            }
            var tx = new Texture2D(t.width, t.height, TextureFormat.RGBA32, true) { wrapMode = t.wrapMode, filterMode = t.filterMode, name = t.name + ROOSA };
            tx.SetPixels(px); tx.Apply(true, true); m.SetTexture("_BaseMap", tx); return m;
        }
        bool NearBlock(float x, float z, float r)
        {
            int cx = Mathf.FloorToInt(x / BC), cz = Mathf.FloorToInt(z / BC); List<Vector3> bl;
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                    if (block.TryGetValue(Key(cx + dx, cz + dz), out bl))
                        foreach (var b in bl) { float ex = x - b.x, ez = z - b.z; if (ex * ex + ez * ez < r * r) return true; }
            return false;
        }
        int Groves(Dictionary<string, List<int>> cache)
        {
            int q = Look.I != null ? Look.I.Quality : 2; float keep = new[] { .35f, .65f, 1f }[q];
            string[] leaf = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5" }, pine = { "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5" }, bush = { "Bush_Common_Flowers", "Plant_1_Big", "Plant_7_Big" };
            const float SP = 2.9f; int n = 0, nx = Mathf.FloorToInt(L / SP); float hiY = nurk.y + M.MaxH * .3f; // SP 3,3 m: tihedam (Gemini-saarel mets)
            for (int iz = 0; iz < nx; iz++) for (int ix = 0; ix < nx; ix++)
                {
                    float x = nurk.x + (ix + U.Hash(ix, iz, 71)) * SP, z = nurk.z + (iz + U.Hash(ix, iz, 72)) * SP, hr = U.Hash(ix, iz, 73);
                    float u = (x - nurk.x) / L, v = (z - nurk.z) / L, grove = Fbm(u, v, 9, 41);
                    var a = Area(alad, x, z);
                    float want = .012f + Mathf.SmoothStep(.5f, .64f, grove) * .85f + Mathf.SmoothStep(.6f, .7f, grove) * .1f + a.a * .3f; // ilu 11: tuka südamik tihedam // ilu 2: niitudel üksikuid puid ~60 % vähem // lihv 30: väiksemad tukad, vahel lagedad niidud (Gemini)
                    float edge = Mathf.SmoothStep(.44f, .52f, grove) * (1 - Mathf.SmoothStep(.52f, .6f, grove)) * .35f; // tuka serv → põõsad
                    bool isBush = hr >= want && hr < want + edge;
                    if (hr >= want && !isBush) continue;
                    bool hiRock = a.b > .35f; if (U.Hash(ix, iz, 74) > keep || a.r > .25f || (hiRock && (isBush || hr > .45f))) continue; // kaljualal (mäed) ainult hõredad kuused
                    if (!hiRock && !OnMeadow(x, z, isBush ? 1 : 1.5f)) continue;
                    var p = new Vector3(x, 0, z); if (Hole(p)) continue;
                    if (!Env.Hide("kylalagendik") && InClearing(p)) continue; // ilu 22: küla majade ümber lagendik
                    if (hills.Count > 0 && InHill(p)) continue; // ilu 29: taustamäe sees
                    bool road = false; float rr = isBush ? 3 : 7; // puud ≥ 7 m teest/veest: rajad ja kaldad jäävad lagedaks
                    for (int k = 0; k < 9 && !road; k++) { float d = k < 5 ? (k == 0 ? 0 : 3) : rr; int kk = k < 5 ? k : k - 4; var a2 = Area(alad2, x + (kk == 1 ? d : kk == 2 ? -d : 0), z + (kk == 3 ? d : kk == 4 ? -d : 0)); road = a2.r > .1f || a2.g > .1f; }
                    if (road) continue;
                    p.y = M.GroundY(p); if (M.Slope(p) > (isBush ? 30 : hiRock ? 38 : 24)) continue;
                    float dt = Vector2.Distance(new Vector2(x, z), new Vector2(turgP.x, turgP.z)); if (dt < 34 || (dt < 55 && U.Hash(ix, iz, 75) < .5f)) continue; // turu ümber vaba vaade
                    if (NearBlock(x, z, isBush ? 1.4f : 2.8f)) continue;
                    if (Physics.CheckCapsule(p + Vector3.up * 1.2f, p + Vector3.up * 7, isBush ? 1f : 1.6f, NoTerrain, QueryTriggerInteraction.Ignore)) continue; // majad, müürid, sillad
                    string t; float s; float h2 = U.Hash(ix, iz, 77);
                    if (isBush) { t = bush[(int)(U.Hash(ix, iz, 76) * 2.99f)]; s = t.StartsWith("Bush") ? .3f + h2 * .15f : .45f + h2 * .2f; }
                    else if (hiRock || p.y > hiY || U.Hash(ix, iz, 78) < (grove > .56f ? .42f : .18f)) { t = pine[(int)(U.Hash(ix, iz, 76) * 4.99f)]; s = 1.4f + h2 * .8f; } // ilu 11: tihedas metsas rohkem kuuski (Gemini tumerohelised kobarad)
                    else { t = leaf[(int)(U.Hash(ix, iz, 76) * 4.99f)]; if (Fbm(u, v, 14, 57) > .66f && U.Hash(ix, iz, 79) < (grove > .56f ? .3f : .7f)) t += ROOSA; s = 1.3f + h2 * .8f; if (t.EndsWith(ROOSA)) s *= 1.3f; } // ilu 2: roosad puud kobaratena (Gemini), mitte üksikult laiali
                    if (Put(t, p, Quaternion.Euler(0, U.Hash(ix, iz, 80) * 360, 0), Vector3.one * s, cache)) n++;
                }
            return n;
        }

        /// ilu 6 (Gemini linnamägi: igal astmel rohelus): terrassi välisserva ribale põõsad ja mõni väike lehtpuu, ~2,4 m vahega, majade/müüride kohale mitte
        // ---------- ilu 43 (O-243): läbikäik majast/tornist trepi kohal ----------
        // Resources/Kodu2/labikaik.json „lk“: [{t, L:[[i0,i1]…], C:[[i0,i1]…]}] – trepi t punktide (trepid.json w) lõigud i0…i1.
        // L: maja/torni/müüri osad lõigatakse trepi koridorist välja (laius 2·LK_HW, kõrgus LK_H trepijoonest, põrand −LK_FL) ja koridor vooderdatakse
        // trepi kiviga: paksud seinad, astmeline kaar (nurgad + lagi), otstes portaal (kaar + piilarid), sees latern + valgus. C: ainult lõige (puitplatvorm).
        // Kolmnurgad lõigatakse täpselt (kumer ruumala lahutatakse: pind väljaspool iga tasandit jääb alles), nii et ava serv = voodri sisekülg.
        const float LK_HW = 1.1f, LK_H = 2.7f, LK_FL = .45f, LK_EX = .5f, LK_WT = .35f;
        static readonly string[] LK_CUTL = { "linn", "Cylinder", "Cone", "platvormid", "muur" }, LK_CUTC = { "platvormid" }, LK_CUTR = { "linn" }, LK_CUTK = { "linn", "Cylinder", "Cone", "platvormid" }, LK_CUTM = { "muur" }, LK_CUTT = { "trepid" }, LK_CUTKR = { "kaljuruumid" }, LK_CUTMG = { "maamargid" }, LK_CUTMA = { "maa", "luusid", "trepid_laternad" }; // ilu 58: "m": 6 = maastiku võrk „maa“ + luusid (T38 rada, O-254); ilu 58c (robot 57zz3: T38 ots UMMIK 16 – „Ground +0,91 kiir trepid_laternad“): ka T38 ülemised laternaplokid ja ida laternasammas raja koridoris // ilu 57j6: "m": 2 = ainult kaljumüür (T27 suu – maja kaar/fassaad jääb)
        class LkVol { public Vector3 a, b, u, s; public float sl, e0, e1, L, fl = LK_FL; public Vector3[] n; public float[] c; public bool lin, first, last, sein, lagi, maa, pl; public float khw = LK_HW, kh = LK_H; public string[] cut; public Bounds bb; public int t; }
        List<LkVol> lkV; readonly List<Vector4> lkLamp = new List<Vector4>();
        readonly Dictionary<int, string> lkId = new Dictionary<int, string>(); // ilu 57zx: kaik t → id (logi)
        List<LkVol> LabiVols()
        {
            if (lkV != null) return lkV; lkV = new List<LkVol>();
            var ta = Resources.Load<TextAsset>(RES + "labikaik"); var tt = Resources.Load<TextAsset>(RES + "trepid"); if (ta == null || tt == null) return lkV;
            var W = new Dictionary<int, Vector3[]>();
            foreach (var o in Json.L(Json.Parse(tt.text), "trepid")) { var f = Json.Fa(o, "w"); var w = new Vector3[f.Length / 3]; for (int j = 0; j < w.Length; j++) w[j] = new Vector3(f[3 * j], f[3 * j + 1], f[3 * j + 2]); W[Json.I(o, "i")] = w; }
            foreach (var o in Json.L(Json.Parse(ta.text), "lk"))
            {
                int t = Json.I(o, "t"); Vector3[] w; if (!W.TryGetValue(t, out w)) continue;
                for (int pass = 0; pass < 3; pass++)
                {
                    if (pass == 2 && Env.Hide("lkraastas")) continue;
                    var R = Json.L(o, pass == 0 ? "L" : pass == 1 ? "C" : "R"); if (R == null) continue; // ilu 55: R = ainult lõige linna osadest (fassaadist välja ulatuv räästas/katus trepi kohal, T25 linn224 katus_vana_43)
                    foreach (var ro in R)
                    {
                        var rl = ro as List<object>; if (rl == null || rl.Count < 2) continue; int i0 = (int)(double)rl[0], i1 = Mathf.Min((int)(double)rl[1], w.Length - 2);
                        // ilu 44e: [i0, i1, ex0, dy0, ex1, dy1] – maja/müür jätkub trepi otsast kaugemale kui 0,5 m (T14 alus 7 m linn99 sees) → tasane läbikäik
                        // otsast välja ex m pikkuselt, põrand trepi otsa kõrgusel + dy (maja põrand), lõige 5 cm põrandast üles (põrandat ei lõigata)
                        float ex0 = rl.Count >= 4 ? (float)(double)rl[2] : 0, dy0 = rl.Count >= 4 ? (float)(double)rl[3] : 0, ex1 = rl.Count >= 6 ? (float)(double)rl[4] : 0, dy1 = rl.Count >= 6 ? (float)(double)rl[5] : 0;
                        if (pass == 0 && ex0 > LK_EX) { var u0 = w[i0] - w[i0 + 1]; u0.y = 0; u0.Normalize(); var p0 = w[i0] + Vector3.up * dy0; lkV.Add(LkFlat(p0 + u0 * ex0, p0, t, true, false)); }
                        for (int i = i0; i <= i1; i++)
                        {
                            var v = new LkVol { a = w[i], b = w[i + 1], lin = pass == 0, cut = pass == 0 ? LK_CUTL : pass == 1 ? LK_CUTC : LK_CUTR, first = i == i0 && !(pass == 0 && ex0 > LK_EX), last = i == i1 && !(pass == 0 && ex1 > LK_EX), t = t };
                            var d = v.b - v.a; v.L = new Vector2(d.x, d.z).magnitude; if (v.L < .05f) continue;
                            v.u = new Vector3(d.x, 0, d.z) / v.L; v.s = new Vector3(-v.u.z, 0, v.u.x); v.sl = d.y / v.L; v.e0 = v.first ? LK_EX : .05f; v.e1 = v.last ? LK_EX : .05f;
                            var nc = new Vector3(-v.sl * v.u.x, 1, -v.sl * v.u.z); float c0 = v.a.y - v.sl * Vector3.Dot(v.u, v.a);
                            v.n = new[] { v.s, -v.s, v.u, -v.u, nc, -nc };
                            v.c = new[] { Vector3.Dot(v.s, v.a) + LK_HW, -Vector3.Dot(v.s, v.a) + LK_HW, Vector3.Dot(v.u, v.a) + v.L + v.e1, -Vector3.Dot(v.u, v.a) + v.e0, c0 + LK_H, -(c0 - v.fl) };
                            var A = v.a - v.u * v.e0; var B = v.b + v.u * v.e1; v.bb = new Bounds(A, Vector3.zero);
                            foreach (var q in new[] { A + v.s * LK_HW, A - v.s * LK_HW, B + v.s * LK_HW, B - v.s * LK_HW })
                            { v.bb.Encapsulate(new Vector3(q.x, Mathf.Min(v.a.y, v.b.y) - v.fl - Mathf.Abs(v.sl) * Mathf.Max(v.e0, v.e1) - .3f, q.z)); v.bb.Encapsulate(new Vector3(q.x, Mathf.Max(v.a.y, v.b.y) + LK_H + .3f, q.z)); }
                            lkV.Add(v);
                        }
                        if (pass == 0 && ex1 > LK_EX) { var u1 = w[i1 + 1] - w[i1]; u1.y = 0; u1.Normalize(); var p1 = w[i1 + 1] + Vector3.up * dy1; lkV.Add(LkFlat(p1, p1 + u1 * ex1, t, false, true)); }
                    }
                }
            }
            // ilu 44: „kaik“ = vaba läbikäik (mitte trepp), nt T16 ülemiselt terrassilt läbi linn149 nurga T19 alusele: p = punktid, põrand −0,05 (terrassi/müüri ei lõigata)
            var KK = Json.L(Json.Parse(ta.text), "kaik"); int kn = 0;
            if (KK != null) foreach (var o in KK)
                {
                    var f = Json.L(o, "p"); float khw = LK_HW, kh = LK_H, kfl = .05f;
                    if ((!Env.Hide("t1kalju") || Json.I(o, "sein") == 1 || Json.I(o, "lagi") == 1) && Json.L(o, "p2") != null) { f = Json.L(o, "p2"); khw = Json.F(o, "hw", LK_HW); kh = Json.F(o, "h", LK_H); kfl = Json.F(o, "fl", .05f); } // ilu 57g: T1 värava lõige jätkub trepi esimestele astmetele (laiem/kõrgem/sügavam) – muur6 kaljukesta kiil (pikk diagonaalne latt + püstpost trepi kohal) jäi värava ja trepi nurka
                    if (Json.I(o, "m") == 2 && Env.Hide("t27suu")) continue; // ilu 57j6: lipp t27suu
                    { var lp = Json.S(o, "lipp"); if (!string.IsNullOrEmpty(lp) && Env.Hide(lp)) continue; var lo = Json.S(o, "on"); if (!string.IsNullOrEmpty(lo) && !Env.On(lo)) continue; } // ilu 57zw: "on" = vaikimisi väljas olev proov (-kluba) // ilu 57zh: kirje oma lipuga (T17-torn → -kpeida t17torn)
                    if (f == null || f.Count < 2) continue; var w = new Vector3[f.Count]; lkId[1000 + kn] = Json.S(o, "id") ?? "?";
                    for (int j = 0; j < f.Count; j++) { var l = f[j] as List<object>; w[j] = new Vector3((float)(double)l[0], (float)(double)l[1], (float)(double)l[2]); }
                    for (int i = 0; i + 1 < w.Length; i++)
                    {
                        var v = new LkVol { a = w[i], b = w[i + 1], lin = !(Json.I(o, "v") == 0 && !Env.Hide("varavlahti")), maa = Json.I(o, "m") == 6, pl = Json.I(o, "m") == 6, cut = Json.I(o, "m") == 6 ? LK_CUTMA : Json.I(o, "m") == 5 ? LK_CUTMG : Json.I(o, "m") == 4 ? LK_CUTKR : Json.I(o, "m") == 3 ? LK_CUTT : Json.I(o, "m") == 2 ? LK_CUTM : Json.I(o, "m") == 1 && !Env.Hide("muurvarav") ? LK_CUTL : LK_CUTK, first = i == 0, last = i == w.Length - 2, t = 1000 + kn, fl = kfl, sein = Json.I(o, "sein") == 1, lagi = Json.I(o, "lagi") == 1, khw = khw, kh = kh }; // ilu 56c: "m": 1 = lõikab ka muuri (värav linnamüüris, O-243); ilu 56p: "v": 0 = ainult lõige, vooder/kaar ei (T1 värav oli platsil vabalt seisev kaar), lipp varavlahti
                        var d = v.b - v.a; v.L = new Vector2(d.x, d.z).magnitude; if (v.L < .05f) continue;
                        v.u = new Vector3(d.x, 0, d.z) / v.L; v.s = new Vector3(-v.u.z, 0, v.u.x); v.sl = d.y / v.L; v.e0 = v.first ? LK_EX : .05f; v.e1 = v.last ? LK_EX : .05f;
                        var nc = new Vector3(-v.sl * v.u.x, 1, -v.sl * v.u.z); float c0 = v.a.y - v.sl * Vector3.Dot(v.u, v.a);
                        v.n = new[] { v.s, -v.s, v.u, -v.u, nc, -nc };
                        v.c = new[] { Vector3.Dot(v.s, v.a) + khw, -Vector3.Dot(v.s, v.a) + khw, Vector3.Dot(v.u, v.a) + v.L + v.e1, -Vector3.Dot(v.u, v.a) + v.e0, c0 + kh, -(c0 - v.fl) };
                        var A = v.a - v.u * v.e0; var B = v.b + v.u * v.e1; v.bb = new Bounds(A, Vector3.zero);
                        foreach (var q in new[] { A + v.s * khw, A - v.s * khw, B + v.s * khw, B - v.s * khw }) { v.bb.Encapsulate(new Vector3(q.x, Mathf.Min(A.y, B.y) - v.fl - .3f, q.z)); v.bb.Encapsulate(new Vector3(q.x, Mathf.Max(A.y, B.y) + kh + .3f, q.z)); }
                        lkV.Add(v);
                    }
                    kn++;
                }
            if (!Env.Hide("trepilahendaja") && Env.Hide("tlelav") && !Mall) foreach (var f in TlRead()) if (f.lo) { lkId[1900 + kn] = "lahendaja " + f.ots; lkV.Add(LkCutVol(f, 1900 + kn)); kn++; } // ilu 58: lahendaja kalju-/maalõiked (trepiparandused.json "lo": 1)
            if (Mall) foreach (var mv in MallVols()) { lkId[mv.t] = "trepimall"; lkV.Add(mv); } // ilu 59 (O-258): trepimalli puhastus + kalju lõige
            return lkV;
        }
        /// ilu 44e: tasane läbikäigu lõik a → b (trepi otsa jätk maja sees), põrand a.y, lõige algab 5 cm põrandast üles
        static LkVol LkFlat(Vector3 a, Vector3 b, int t, bool first, bool last)
        {
            b.y = a.y; var v = new LkVol { a = a, b = b, lin = true, cut = LK_CUTL, first = first, last = last, t = t, fl = -.05f };
            var d = v.b - v.a; v.L = new Vector2(d.x, d.z).magnitude; v.u = new Vector3(d.x, 0, d.z) / Mathf.Max(.01f, v.L); v.s = new Vector3(-v.u.z, 0, v.u.x); v.sl = 0;
            v.e0 = first ? LK_EX : .05f; v.e1 = last ? LK_EX : .05f; var nc = Vector3.up; float c0 = v.a.y;
            v.n = new[] { v.s, -v.s, v.u, -v.u, nc, -nc };
            v.c = new[] { Vector3.Dot(v.s, v.a) + LK_HW, -Vector3.Dot(v.s, v.a) + LK_HW, Vector3.Dot(v.u, v.a) + v.L + v.e1, -Vector3.Dot(v.u, v.a) + v.e0, c0 + LK_H, -(c0 - v.fl) };
            var A = v.a - v.u * v.e0; var B = v.b + v.u * v.e1; v.bb = new Bounds(A, Vector3.zero);
            foreach (var q in new[] { A + v.s * LK_HW, A - v.s * LK_HW, B + v.s * LK_HW, B - v.s * LK_HW }) { v.bb.Encapsulate(new Vector3(q.x, v.a.y - .3f, q.z)); v.bb.Encapsulate(new Vector3(q.x, v.a.y + LK_H + .3f, q.z)); }
            return v;
        }
        struct LkX { public Vector3 p, n; public Vector2 uv; public Vector4 tg; public Color c; public Vector3 w; }
        static LkX LkLerp(LkX a, LkX b, float t) { return new LkX { p = Vector3.Lerp(a.p, b.p, t), n = Vector3.Lerp(a.n, b.n, t), uv = Vector2.Lerp(a.uv, b.uv, t), tg = Vector4.Lerp(a.tg, b.tg, t), c = Color.Lerp(a.c, b.c, t), w = Vector3.Lerp(a.w, b.w, t) }; }
        static List<LkX> LkClip(List<LkX> poly, Vector3 n, float c, bool keepIn)
        {
            var o = new List<LkX>(poly.Count + 2); int m = poly.Count;
            for (int k = 0; k < m; k++)
            {
                var p = poly[k]; var q = poly[(k + 1) % m]; float fp = Vector3.Dot(n, p.w) - c, fq = Vector3.Dot(n, q.w) - c;
                bool ip = keepIn ? fp <= 0 : fp > 0, iq = keepIn ? fq <= 0 : fq > 0;
                if (ip) o.Add(p);
                if (ip != iq) o.Add(LkLerp(p, q, fp / (fp - fq)));
            }
            return o;
        }
        /// kumer hulknurk miinus kumer ruumala: osa väljaspool iga tasandit järjest (null = ei puutu ruumala)
        static List<List<LkX>> LkSub(List<LkX> poly, LkVol v)
        {
            for (int k = 0; k < 6; k++) { bool allOut = true; foreach (var x in poly) if (Vector3.Dot(v.n[k], x.w) - v.c[k] <= 1e-4f) { allOut = false; break; } if (allOut) return null; }
            var res = new List<List<LkX>>(); var rem = poly;
            for (int k = 0; k < 6; k++)
            {
                var o = LkClip(rem, v.n[k], v.c[k], false); if (o.Count >= 3) res.Add(o);
                rem = LkClip(rem, v.n[k], v.c[k], true); if (rem.Count < 3) break;
            }
            return res;
        }
        // ---------- ilu 45: läbikäigu lõike küpsetus (laadimisaeg) ----------
        // Robot (-kseq labikaik) kirjutab lk_kupsetus.bytes: iga lõigatud võrgu kohta eemaldatud kolmnurgad + lisatud tipud/kolmnurgad.
        // Laadimisel: kui fail on olemas ja labikaik.json + trepid.json räsi klapib → lõige rakendatakse kohe (arvutust pole). Lipp -kpeida lkkupsetus.
        class LkPatch { public bool hN, hU, hT, hC; public int sub; public Vector3[] v, n; public Vector2[] uv; public Vector4[] tg; public Color[] c; public List<int>[] rem, add; }
        readonly Dictionary<string, LkPatch> lkRec = new Dictionary<string, LkPatch>();
        static uint LkHash()
        {
            uint h = 2166136261;
            foreach (var nm in new[] { "labikaik", "trepid" }) { var ta = Resources.Load<TextAsset>(RES + nm); if (ta == null) continue; foreach (char ch in ta.text) { h ^= ch; h *= 16777619; } }
            return h ^ 58u ^ (Env.Hide("t1kalju") ? 0u : 0x5700u) ^ (Env.Hide("t27suu") ? 0x2700000u : 0u) ^ (Env.Hide("t17torn") ? 0x17000u : 0u) ^ (Env.Hide("t3kalju") ? 0x3000000u : 0u) ^ (Env.Hide("t10t13") ? 0x10130000u : 0u) ^ (Env.Hide("t10t13katus") ? 0u : 0x1013CA00u) ^ (Env.Hide("t34loige") ? 0x34100000u : 0u) ^ (Env.Hide("t5kai") ? 0x05CA0000u : 0u) ^ (Env.Hide("t5sild") ? 0x05510D00u : 0u) ^ (Env.Hide("t24uks") ? 0u : 0x24050000u) ^ (Env.Hide("t38rada") ? 0x38000000u : 0u) ^ (Env.Hide("tlelav") ? TlHash() : 0u) ^ (Env.On("trepimall") ? 0x59A10000u ^ (Env.Hide("mallkalju") ? 0x1Cu : 0u) : 0u); // ilu 59: trepimall // ilu 58c: 45 → 58 (LK_CUTMA + trepid_laternad) // ilu 57zy: t5sild, t24uks // ilu 57zs: kirje lipud (lipp) muudavad lõiget → räsi; ilu 57g: lipp muudab kaigu lõiget; ilu 57j6: t27suu
        }
        Dictionary<string, LkPatch> LkCacheLoad()
        {
            if (Env.Hide("lkkupsetus") || Capture.Seq() == "labikaik") return null;
            var ta = Resources.Load<TextAsset>(RES + "lk_kupsetus"); if (ta == null) return null;
            try
            {
                using (var br = new System.IO.BinaryReader(new System.IO.MemoryStream(ta.bytes)))
                {
                    if (br.ReadInt32() != 0x4B4C3435 || br.ReadUInt32() != LkHash()) { Debug.Log("[K] lk_kupsetus.bytes vananenud → lõige arvutatakse"); return null; }
                    int nm = br.ReadInt32(); var d = new Dictionary<string, LkPatch>();
                    for (int m = 0; m < nm; m++)
                    {
                        var p = new LkPatch(); string key = br.ReadString(); byte f = br.ReadByte(); p.hN = (f & 1) != 0; p.hU = (f & 2) != 0; p.hT = (f & 4) != 0; p.hC = (f & 8) != 0;
                        int nv = br.ReadInt32(); p.v = new Vector3[nv]; if (p.hN) p.n = new Vector3[nv]; if (p.hU) p.uv = new Vector2[nv]; if (p.hT) p.tg = new Vector4[nv]; if (p.hC) p.c = new Color[nv];
                        for (int i = 0; i < nv; i++)
                        {
                            p.v[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                            if (p.hN) p.n[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                            if (p.hU) p.uv[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
                            if (p.hT) p.tg[i] = new Vector4(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                            if (p.hC) p.c[i] = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        }
                        p.sub = br.ReadInt32(); p.rem = new List<int>[p.sub]; p.add = new List<int>[p.sub];
                        for (int s = 0; s < p.sub; s++)
                        {
                            int nr = br.ReadInt32(); p.rem[s] = new List<int>(nr); for (int i = 0; i < nr; i++) p.rem[s].Add(br.ReadInt32());
                            int na = br.ReadInt32(); p.add[s] = new List<int>(na); for (int i = 0; i < na; i++) p.add[s].Add(br.ReadInt32());
                        }
                        d[key] = p;
                    }
                    return d;
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[K] lk_kupsetus.bytes ei loe: " + e.Message); return null; }
        }
        public byte[] LkCacheBytes()
        {
            if (lkRec.Count == 0) return null; var ms = new System.IO.MemoryStream();
            using (var bw = new System.IO.BinaryWriter(ms))
            {
                bw.Write(0x4B4C3435); bw.Write(LkHash()); bw.Write(lkRec.Count);
                foreach (var kv in lkRec)
                {
                    var p = kv.Value; bw.Write(kv.Key); bw.Write((byte)((p.hN ? 1 : 0) | (p.hU ? 2 : 0) | (p.hT ? 4 : 0) | (p.hC ? 8 : 0))); bw.Write(p.v.Length);
                    for (int i = 0; i < p.v.Length; i++)
                    {
                        bw.Write(p.v[i].x); bw.Write(p.v[i].y); bw.Write(p.v[i].z);
                        if (p.hN) { bw.Write(p.n[i].x); bw.Write(p.n[i].y); bw.Write(p.n[i].z); }
                        if (p.hU) { bw.Write(p.uv[i].x); bw.Write(p.uv[i].y); }
                        if (p.hT) { bw.Write(p.tg[i].x); bw.Write(p.tg[i].y); bw.Write(p.tg[i].z); bw.Write(p.tg[i].w); }
                        if (p.hC) { bw.Write(p.c[i].r); bw.Write(p.c[i].g); bw.Write(p.c[i].b); bw.Write(p.c[i].a); }
                    }
                    bw.Write(p.sub); for (int s = 0; s < p.sub; s++) { bw.Write(p.rem[s].Count); foreach (var x in p.rem[s]) bw.Write(x); bw.Write(p.add[s].Count); foreach (var x in p.add[s]) bw.Write(x); }
                }
            }
            return ms.ToArray();
        }
        static Mesh LkApply(Mesh ms, LkPatch p)
        {
            var V2 = new List<Vector3>(ms.vertices); V2.AddRange(p.v); var m2 = new Mesh { name = ms.name + "_lk", indexFormat = IndexFormat.UInt32 }; m2.SetVertices(V2);
            if (p.hN) { var l = new List<Vector3>(ms.normals); l.AddRange(p.n); m2.SetNormals(l); }
            if (p.hU) { var l = new List<Vector2>(ms.uv); l.AddRange(p.uv); m2.SetUVs(0, l); }
            if (p.hT) { var l = new List<Vector4>(ms.tangents); l.AddRange(p.tg); m2.SetTangents(l); }
            if (p.hC) { var l = new List<Color>(ms.colors); l.AddRange(p.c); m2.SetColors(l); }
            m2.subMeshCount = ms.subMeshCount;
            for (int s = 0; s < ms.subMeshCount; s++)
            {
                var tri = ms.GetTriangles(s); var o = new List<int>(tri.Length); var rem = s < p.sub ? new HashSet<int>(p.rem[s]) : null;
                for (int i = 0; i + 2 < tri.Length; i += 3) if (rem == null || !rem.Contains(i / 3)) { o.Add(tri[i]); o.Add(tri[i + 1]); o.Add(tri[i + 2]); }
                if (s < p.sub) o.AddRange(p.add[s]); m2.SetTriangles(o, s);
            }
            m2.RecalculateBounds(); return m2;
        }
        /// ilu 57zc (robot T23: aknad, marmortala ja palk rippusid õhus): läbikäigu lõige viis maja seina, sellele kinnitatud tükid jäid alles.
        /// Lõike ümber (kast + 2,5 m) kõik ehitise kolmnurgad → tükid (ühised tipud, kõik materjalid) → tükk on toetatud, kui ulatub tsoonist välja,
        /// on > 12 m, puudutab maad (alumine tipp ≤ maapind + 0,2) või puudutab (tipp ≤ 0,25 m kolmnurgast) toetatud tükki. Toetamata tükid ära. Lipp lkholjuv.
        struct LfT { public int m, sm, i, c; public Vector3 a, b, c3; }
        void LkFloat(GameObject go)
        {
            var V = LabiVols(); if (V.Count == 0) return; var sw = System.Diagnostics.Stopwatch.StartNew();
            var Z = new List<Bounds>(); foreach (var v in V) { var b = v.bb; b.Expand(5f); Z.Add(b); }
            System.Func<Vector3, bool> inZ = q => { foreach (var b in Z) if (b.Contains(q)) return true; return false; };
            var mfs = new List<MeshFilter>(); var TRs = new List<int[][]>(); var T = new List<LfT>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var ms = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>(); if (ms == null || mr == null || !ms.isReadable) continue;
                bool hit = false; foreach (var b in Z) if (mr.bounds.Intersects(b)) { hit = true; break; } if (!hit) continue;
                var tf = mf.transform; var pv = ms.vertices; int mi = mfs.Count; mfs.Add(mf); var TR = new int[ms.subMeshCount][]; TRs.Add(TR);
                for (int sm = 0; sm < ms.subMeshCount; sm++)
                {
                    var tri = ms.GetTriangles(sm); TR[sm] = tri;
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        Vector3 a = tf.TransformPoint(pv[tri[i]]), b = tf.TransformPoint(pv[tri[i + 1]]), c = tf.TransformPoint(pv[tri[i + 2]]);
                        if (!inZ(a) && !inZ(b) && !inZ(c)) continue; T.Add(new LfT { m = mi, sm = sm, i = i, a = a, b = b, c3 = c });
                    }
                }
            }
            int n = T.Count; if (n == 0) return; var par = new int[n]; for (int i = 0; i < n; i++) par[i] = i;
            System.Func<int, int> fnd = null; fnd = x => { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; };
            var weld = new Dictionary<Vector3Int, int>(n * 2);
            System.Action<Vector3, int> wl = (q, i) => { var k = Vector3Int.RoundToInt(q * 200f); int j; if (weld.TryGetValue(k, out j)) par[fnd(i)] = fnd(j); else weld[k] = i; };
            for (int i = 0; i < n; i++) { wl(T[i].a, i); wl(T[i].b, i); wl(T[i].c3, i); }
            var cid = new Dictionary<int, int>(); var cB = new List<Bounds>(); var cOut = new List<bool>();
            for (int i = 0; i < n; i++)
            {
                int r = fnd(i), c; if (!cid.TryGetValue(r, out c)) { c = cid[r] = cB.Count; cB.Add(new Bounds(T[i].a, Vector3.zero)); cOut.Add(false); }
                var t = T[i]; t.c = c; T[i] = t; var bb = cB[c]; bb.Encapsulate(t.a); bb.Encapsulate(t.b); bb.Encapsulate(t.c3); cB[c] = bb;
                if (!inZ(t.a) || !inZ(t.b) || !inZ(t.c3)) cOut[c] = true; // ulatub tsoonist välja (suur sein) → toetatud
            }
            int nc = cB.Count; var sup = new bool[nc]; var q = new Queue<int>();
            for (int c = 0; c < nc; c++)
            {
                var bb = cB[c]; bool near = false; foreach (var v in V) { var b2 = v.bb; b2.Expand(2.5f); if (b2.Intersects(bb)) { near = true; break; } }
                if (!near || cOut[c] || bb.size.magnitude > 12f) { sup[c] = true; q.Enqueue(c); }
            }
            for (int i = 0; i < n; i++) { var t = T[i]; if (sup[t.c]) continue; foreach (var p in new[] { t.a, t.b, t.c3 }) if (p.y <= M.GroundY(p) + .2f) { sup[t.c] = true; q.Enqueue(t.c); break; } }
            // kontaktid: ruudustik 0,5 m kolmnurkadest; tipud ≤ 0,25 m teise tüki kolmnurgast
            const float CS = .5f, TOL = .25f; var grid = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                var t = T[i]; var mn = Vector3.Min(Vector3.Min(t.a, t.b), t.c3) - Vector3.one * TOL; var mx = Vector3.Max(Vector3.Max(t.a, t.b), t.c3) + Vector3.one * TOL;
                var g0 = Vector3Int.FloorToInt(mn / CS); var g1 = Vector3Int.FloorToInt(mx / CS); if ((g1 - g0).sqrMagnitude > 4000) continue; // väga suur kolmnurk = suur sein (tüki ülesehitus toetab)
                for (int x = g0.x; x <= g1.x; x++) for (int y = g0.y; y <= g1.y; y++) for (int z = g0.z; z <= g1.z; z++) { var k = new Vector3Int(x, y, z); List<int> l; if (!grid.TryGetValue(k, out l)) grid[k] = l = new List<int>(); l.Add(i); }
            }
            var adj = new List<int>[nc]; var seen = new HashSet<long>();
            for (int i = 0; i < n; i++)
            {
                var t = T[i];
                foreach (var p in new[] { t.a, t.b, t.c3 })
                {
                    List<int> l; if (!grid.TryGetValue(Vector3Int.FloorToInt(p / CS), out l)) continue;
                    foreach (int j in l)
                    {
                        var u = T[j]; if (u.c == t.c) continue; long key = (long)Mathf.Min(t.c, u.c) * 1000003L + Mathf.Max(t.c, u.c); if (seen.Contains(key)) continue;
                        if ((ClosestOnTri(p, u.a, u.b, u.c3) - p).sqrMagnitude > TOL * TOL) continue;
                        seen.Add(key); if (adj[t.c] == null) adj[t.c] = new List<int>(); if (adj[u.c] == null) adj[u.c] = new List<int>(); adj[t.c].Add(u.c); adj[u.c].Add(t.c);
                    }
                }
            }
            while (q.Count > 0) { int c = q.Dequeue(); if (adj[c] == null) continue; foreach (int d in adj[c]) if (!sup[d]) { sup[d] = true; q.Enqueue(d); } }
            var rem = new Dictionary<int, HashSet<long>>(); int nT = 0, nC = 0; var cnt = new Dictionary<string, int>();
            for (int c = 0; c < nc; c++) if (!sup[c]) nC++;
            for (int i = 0; i < n; i++)
            {
                var t = T[i]; if (sup[t.c]) continue; HashSet<long> hs; if (!rem.TryGetValue(t.m, out hs)) rem[t.m] = hs = new HashSet<long>(); hs.Add((long)t.sm << 32 | (uint)t.i); nT++;
                var nm = mfs[t.m].name; int c0; cnt.TryGetValue(nm, out c0); cnt[nm] = c0 + 1;
            }
            foreach (var kv in rem)
            {
                var ms = mfs[kv.Key].sharedMesh; var TR = TRs[kv.Key];
                for (int sm = 0; sm < TR.Length; sm++)
                {
                    var tri = TR[sm]; var o = new List<int>(tri.Length); bool ch = false;
                    for (int i = 0; i + 2 < tri.Length; i += 3) { if (kv.Value.Contains((long)sm << 32 | (uint)i)) { ch = true; continue; } o.Add(tri[i]); o.Add(tri[i + 1]); o.Add(tri[i + 2]); }
                    if (ch) ms.SetTriangles(o, sm, false);
                }
                ms.RecalculateBounds();
            }
            var sb = new System.Text.StringBuilder(); foreach (var kv in cnt) sb.Append(kv.Key).Append(' ').Append(kv.Value).Append("; ");
            Debug.Log("[K] läbikäik: õhku jäänud tükke ära " + nC + " (" + nT + " kolmnurka, tükke kokku " + nc + ", " + sw.ElapsedMilliseconds + " ms) " + sb);
        }
        static Vector3 ClosestOnTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
            Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4; if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
            float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
        }
        bool lkMaaDone; // ilu 58: maastiku lõige (T38 rada) enne ehitist – ehitise lõige ei kustuta maa kirjet küpsetusest
        readonly List<KeyValuePair<MeshFilter, Mesh>> lkUndo = new List<KeyValuePair<MeshFilter, Mesh>>();
        void LabiLoige(GameObject go, List<LkVol> only = null) // ilu 58: only = lahendaja lõige jooksu ajal (küpsetust ei loe ega kirjuta, põrkekeha uueks, lkUndo tagasivõtuks)
        {
            var V = only ?? LabiVols(); if (V.Count == 0) return; int nMesh = 0, nCut = 0, nNew = 0, nDrop = 0;
            var all = new Bounds(V[0].bb.center, Vector3.zero); foreach (var v in V) all.Encapsulate(v.bb);
            var KC = only != null ? null : LkCacheLoad(); if (only == null && (!lkMaaDone || go.name == "maastik")) lkRec.Clear(); var seenK = new Dictionary<string, int>();
            var kC = new SortedDictionary<int, Dictionary<string, int>>(); System.Action<int, string> kCnt = (id, mn) => { Dictionary<string, int> d; if (!kC.TryGetValue(id, out d)) kC[id] = d = new Dictionary<string, int>(); string k2 = mn.Length > 24 ? mn.Substring(0, 24) : mn; int c; d.TryGetValue(k2, out c); d[k2] = c + 1; }; // ilu 57zx: iga „kaik“ lõike kolmnurgad võrgu kaupa (robot 57zw: t5kai/t34loige ei mõjunud?)
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var ms = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>(); if (ms == null || mr == null || !ms.isReadable || !mr.bounds.Intersects(all)) continue;
                string nm = mf.name; var vs = new List<LkVol>();
                string ck = nm + "#" + ms.vertexCount; int ckn; seenK.TryGetValue(ck, out ckn); seenK[ck] = ckn + 1; ck += "#" + ckn;
                if (KC != null) { LkPatch pt; if (KC.TryGetValue(ck, out pt)) { mf.sharedMesh = LkApply(ms, pt); nMesh++; } continue; } // ilu 45: küpsetatud lõige
                foreach (var v in V) { if (!mr.bounds.Intersects(v.bb)) continue; bool ok = false; foreach (var pre in v.cut) if (nm.StartsWith(pre) && (pre != "maa" || nm == "maa")) { ok = true; break; } if (ok) vs.Add(v); }
                if (vs.Count == 0) continue;
                var t = mf.transform; var pv = ms.vertices; var pn = ms.normals; var puv = ms.uv; var ptg = ms.tangents; var pc = ms.colors;
                bool hN = pn.Length == pv.Length, hU = puv.Length == pv.Length, hT = ptg.Length == pv.Length, hC = pc.Length == pv.Length;
                var wv = new Vector3[pv.Length]; for (int i = 0; i < pv.Length; i++) wv[i] = t.TransformPoint(pv[i]);
                var V2 = new List<Vector3>(pv); var N2 = hN ? new List<Vector3>(pn) : null; var U2 = hU ? new List<Vector2>(puv) : null; var T2 = hT ? new List<Vector4>(ptg) : null; var C2 = hC ? new List<Color>(pc) : null;
                var subs = new List<int>[ms.subMeshCount]; bool ch = false;
                // ilu 44: väikesed eraldi tükid (aknaluuk, raam, lillekast, ≤ 1,6 m) ei lõigata pooleks: koridori puutuv tükk läheb tervikuna ära, teised jäävad terveks
                var par = new int[pv.Length]; for (int i = 0; i < par.Length; i++) par[i] = i;
                System.Func<int, int> fnd = null; fnd = x => { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; };
                var weld = new Dictionary<Vector3Int, int>(); var vsm = new int[pv.Length]; // ilu 44e: kokku keevitatakse ainult sama materjali tipud (luuk seina pinnal ei ole seina osa – T22 luuk jäi pooleks)
                var TR = new int[ms.subMeshCount][]; for (int sm = 0; sm < ms.subMeshCount; sm++) { TR[sm] = ms.GetTriangles(sm); var tri = TR[sm]; for (int i = 0; i < tri.Length; i++) vsm[tri[i]] = sm; }
                // ilu 44e (laadimisaeg): tükid arvutatakse ainult lõikekastide ümber (+ 3,3 m) – kaugemale ulatuv tükk on niikuinii > 1,6 m (enne kogu linnavõrk ~100 k tippu)
                var nb = new Bounds(vs[0].bb.center, Vector3.zero); foreach (var v in vs) nb.Encapsulate(v.bb); nb.Expand(6.6f); var near = new bool[pv.Length];
                for (int i = 0; i < pv.Length; i++) { if (!nb.Contains(wv[i])) continue; bool ok = false; foreach (var v in vs) { var b2 = v.bb; b2.Expand(6.6f); if (b2.Contains(wv[i])) { ok = true; break; } } near[i] = ok; }
                for (int i = 0; i < pv.Length; i++) { if (!near[i]) continue; var key = Vector3Int.RoundToInt(wv[i] * 500f); key.x = key.x * 64 + vsm[i]; int j; if (weld.TryGetValue(key, out j)) par[fnd(i)] = fnd(j); else weld[key] = i; }
                for (int sm = 0; sm < ms.subMeshCount; sm++) { var tri = TR[sm]; for (int i = 0; i + 2 < tri.Length; i += 3) { if (!near[tri[i]] && !near[tri[i + 1]] && !near[tri[i + 2]]) continue; int r0 = fnd(tri[i]); par[fnd(tri[i + 1])] = r0; par[fnd(tri[i + 2])] = fnd(r0); } }
                var cb = new Dictionary<int, Bounds>(); for (int i = 0; i < pv.Length; i++) { if (!near[i]) continue; int r = fnd(i); Bounds bb; if (cb.TryGetValue(r, out bb)) { bb.Encapsulate(wv[i]); cb[r] = bb; } else cb[r] = new Bounds(wv[i], Vector3.zero); }
                var hitC = new HashSet<int>(); var cutP = new List<List<List<LkX>>>[ms.subMeshCount];
                for (int sm = 0; sm < ms.subMeshCount; sm++)
                {
                    var tri = TR[sm]; cutP[sm] = new List<List<List<LkX>>>(tri.Length / 3);
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        Vector3 p0 = wv[tri[i]], p1 = wv[tri[i + 1]], p2 = wv[tri[i + 2]]; var tb = new Bounds(p0, Vector3.zero); tb.Encapsulate(p1); tb.Encapsulate(p2);
                        List<List<LkX>> polys = null;
                        foreach (var v in vs)
                        {
                            if (!tb.Intersects(v.bb)) continue;
                            if (polys == null)
                            {
                                var pl = new List<LkX>(3);
                                for (int j = 0; j < 3; j++) { int k = tri[i + j]; pl.Add(new LkX { p = pv[k], w = wv[k], n = hN ? pn[k] : Vector3.up, uv = hU ? puv[k] : Vector2.zero, tg = hT ? ptg[k] : Vector4.zero, c = hC ? pc[k] : Color.white }); }
                                var r0 = LkSub(pl, v); if (r0 == null) continue; polys = r0; if (v.t >= 1000) kCnt(v.t, nm); continue;
                            }
                            var nx = new List<List<LkX>>(); bool any = false; foreach (var pg in polys) { var r = LkSub(pg, v); if (r == null) nx.Add(pg); else { nx.AddRange(r); any = true; } } polys = nx; if (any && v.t >= 1000) kCnt(v.t, nm);
                        }
                        cutP[sm].Add(polys); if (polys != null) hitC.Add(fnd(tri[i]));
                    }
                }
                var remL = new List<int>[ms.subMeshCount]; var addL = new List<int>[ms.subMeshCount];
                for (int sm = 0; sm < ms.subMeshCount; sm++)
                {
                    var tri = TR[sm]; var o = new List<int>(tri.Length); var rl = remL[sm] = new List<int>(); var al = addL[sm] = new List<int>();
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        int rc = fnd(tri[i]); Bounds cbb; bool small = cb.TryGetValue(rc, out cbb) && Mathf.Max(cbb.size.x, Mathf.Max(cbb.size.y, cbb.size.z)) <= 1.6f;
                        if (small && !hitC.Contains(rc) && !Env.Hide("lkraam")) { var cc = cbb.center; float mg = .35f + cbb.extents.magnitude * .5f; foreach (var v in vs) { bool inn = true; for (int q = 0; q < 6 && inn; q++) if (Vector3.Dot(v.n[q], cc) - v.c[q] > mg) inn = false; if (inn) { hitC.Add(rc); break; } } } // ilu 45: aknaraam/klaas, mille sein lõigati ära (lõikest ≤ 0,35 m) → ära (T22 hõljuvad raamid)
                        if (small) { if (hitC.Contains(rc)) { ch = true; nDrop++; rl.Add(i / 3); } else { o.Add(tri[i]); o.Add(tri[i + 1]); o.Add(tri[i + 2]); } continue; }
                        var polys = cutP[sm][i / 3];
                        if (polys == null) { o.Add(tri[i]); o.Add(tri[i + 1]); o.Add(tri[i + 2]); continue; }
                        ch = true; nCut++; rl.Add(i / 3);
                        foreach (var pg in polys)
                        {
                            int b0 = V2.Count;
                            foreach (var x in pg) { V2.Add(x.p); if (hN) N2.Add(x.n.normalized); if (hU) U2.Add(x.uv); if (hT) T2.Add(x.tg); if (hC) C2.Add(x.c); }
                            for (int k = 1; k + 1 < pg.Count; k++) { o.Add(b0); o.Add(b0 + k); o.Add(b0 + k + 1); al.Add(b0); al.Add(b0 + k); al.Add(b0 + k + 1); nNew++; }
                        }
                    }
                    subs[sm] = o;
                }
                if (!ch) continue;
                { var pt = new LkPatch { hN = hN, hU = hU, hT = hT, hC = hC, sub = subs.Length, rem = remL, add = addL };
                  int nv0 = pv.Length; pt.v = V2.GetRange(nv0, V2.Count - nv0).ToArray(); if (hN) pt.n = N2.GetRange(nv0, N2.Count - nv0).ToArray(); if (hU) pt.uv = U2.GetRange(nv0, U2.Count - nv0).ToArray(); if (hT) pt.tg = T2.GetRange(nv0, T2.Count - nv0).ToArray(); if (hC) pt.c = C2.GetRange(nv0, C2.Count - nv0).ToArray();
                  if (only == null) lkRec[ck] = pt; }
                var m2 = new Mesh { name = ms.name + "_lk", indexFormat = IndexFormat.UInt32 }; m2.SetVertices(V2); if (hN) m2.SetNormals(N2); if (hU) m2.SetUVs(0, U2); if (hT) m2.SetTangents(T2); if (hC) m2.SetColors(C2);
                m2.subMeshCount = subs.Length; for (int sm = 0; sm < subs.Length; sm++) m2.SetTriangles(subs[sm], sm); m2.RecalculateBounds();
                if (only != null) { lkUndo.Add(new KeyValuePair<MeshFilter, Mesh>(mf, ms)); var mcU = mf.GetComponent<MeshCollider>(); if (mcU != null) mcU.sharedMesh = m2; }
                mf.sharedMesh = m2; nMesh++;
            }
            if (KC != null) { Debug.Log("[K] läbikäik: küpsetatud lõige (lk_kupsetus.bytes) " + nMesh + " võrku"); return; }
            foreach (var kv in kC) { var sbk = new System.Text.StringBuilder("[K] läbikäik kaik T" + kv.Key + " " + (lkId.ContainsKey(kv.Key) ? lkId[kv.Key] : "") + " lõige:"); foreach (var q in kv.Value) sbk.Append(' ').Append(q.Key).Append(" ×").Append(q.Value); Debug.Log(sbk.ToString()); }
            { var sbn = new System.Text.StringBuilder("[K] läbikäik kaik lõiked:"); foreach (var g in V) if (g.t >= 1000 && g.first) sbn.Append(' ').Append(lkId.ContainsKey(g.t) ? lkId[g.t] : "T" + g.t).Append(kC.ContainsKey(g.t) ? " jah" : " EI").Append(';'); Debug.Log(sbn.ToString()); }
            Debug.Log("[K] läbikäik: lõigatud " + nMesh + " võrku, kolmnurki " + nCut + " → tükke " + nNew + ", väikesi tükke (luuk/raam) ära " + nDrop + " kolmnurka (" + V.Count + " lõiku)");
        }
        /// ilu 44: tunneli vooder = silindervõlv (seinad kuni kandeni LK_H − LK_HW, siis poolring), paksus LK_WT; jooksu otsad maja fassaadi pinnas
        /// (kiired väljast fassaadi poole ava kõrvalt) – seal kiilkividega kaarportaal (9 kiilkivi + lukukivi, piilarid 3 kivist), mitte kast väljas.
        void LabiVooder()
        {
            var V = LabiVols(); var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); int nRun = 0, nPort = 0, nFree = 0;
            var itS = new List<int>(); var itN = new List<string>(); // ilu 55e: lõikude kaupa (diagnostika lipp lkvarv)
            int runN = 0; Vector3 runA = Vector3.zero, lastLp = Vector3.zero;
            for (int gi = 0; gi < V.Count; gi++)
            {
                var g = V[gi]; if (!g.lin) continue; int t0K = t.Count; itS.Add(t.Count); itN.Add("T" + g.t + " v" + gi + (g.sl == 0 && g.fl < 0 ? " tasane" : "") + (g.first ? " algus" : "") + (g.last ? " lõpp" : ""));
                float e0 = g.e0, e1 = g.e1;
                if (g.first) { runN = 0; nRun++; float df = LkFacade(g.a, -g.u, g.s, g.a.y); if (float.IsNaN(df)) { nFree++; e0 = .1f; Debug.Log("[K] läbikäik T" + g.t + " algus fassaadita " + g.a.ToString("F1")); if (!Env.Hide("vabakaar")) { LkPortal(g.a - g.u * e0, g.u, g.s, g.a.y - g.sl * e0, -1, v, t, uv, nr); nPort++; } } else { e0 = Mathf.Clamp(df, -1.6f, LK_EX); LkPortal(g.a - g.u * e0, g.u, g.s, g.a.y - g.sl * e0, -1, v, t, uv, nr); nPort++; } runA = g.a - g.u * e0; }
                else e0 = .3f;
                if (g.last) { float df = LkFacade(g.b, g.u, g.s, g.b.y); if (float.IsNaN(df)) { nFree++; e1 = .1f; Debug.Log("[K] läbikäik T" + g.t + " lõpp fassaadita " + g.b.ToString("F1")); if (!Env.Hide("vabakaar")) { LkPortal(g.b + g.u * e1, g.u, g.s, g.b.y + g.sl * e1, 1, v, t, uv, nr); nPort++; } } else { e1 = Mathf.Clamp(df, -1.6f, LK_EX); LkPortal(g.b + g.u * e1, g.u, g.s, g.b.y + g.sl * e1, 1, v, t, uv, nr); nPort++; } }
                else e1 = .3f;
                Vector3 sA = g.s, sB = g.s;
                if (!Env.Hide("lkliide"))
                {   // ilu 55: jooksu sees naaberlõikudega kaldlõikes liide (sein nurgapoolitajal), mitte 0,3 m ülekate – kurvi välisküljel jäi lõikude vahele pilu (hele lõikepind) ja sein paistis vabalt seisva kiiluna (T25)
                    if (!g.first && gi > 0) { var pg = V[gi - 1]; float dd = Vector3.Dot(pg.s, g.s); if (pg.lin && pg.t == g.t && LkJoin(pg.b, g.a) && dd > -.1f) { e0 = 0; sA = (pg.s + g.s) / (1 + dd); } }
                    if (!g.last && gi + 1 < V.Count) { var ng = V[gi + 1]; float dd = Vector3.Dot(ng.s, g.s); if (ng.lin && ng.t == g.t && LkJoin(g.b, ng.a) && dd > -.1f) { e1 = 0; sB = (ng.s + g.s) / (1 + dd); } }
                }
                LkVault(g.a - g.u * e0, g.b + g.u * e1, g.a.y - g.sl * e0, g.b.y + g.sl * e1, g.u, sA, sB, g.first, g.last, v, t, uv, nr);
                if (g.t >= 1000 && !Env.Hide("kaiktrepp"))
                {   // ilu 47: vaba läbikäigu („kaik“) sein/kaar ei tohi olla trepi käiguruumis (T16→T19: „labikaik 0,35 m ees“ T19 esimestel astmetel)
                    int nDrop = 0; var src = t.GetRange(t0K, t.Count - t0K); t.RemoveRange(t0K, t.Count - t0K); var swC = System.Diagnostics.Stopwatch.StartNew();
                    var kb = new Bounds(v[src[0]], Vector3.zero); foreach (int q in src) kb.Encapsulate(v[q]); var sg = StairSegs(kb, 1.4f);
                    for (int i = 0; i + 2 < src.Count; i += 3) nDrop += sg.Count == 0 ? KeepT(src[i], src[i + 1], src[i + 2], t) : KaikCut(src[i], src[i + 1], src[i + 2], 0, v, t, uv, nr, sg); // ilu 49: tükeldab (T19 #8880: 5,5 m sein, ükski tipp/kese polnud trepi kehas)
                    Debug.Log("[K] läbikäik T" + g.t + ": trepi käiguruumist ära " + nDrop + " tükki (" + sg.Count / 2 + " trepilõiku, " + swC.ElapsedMilliseconds + " ms)");
                }
                if (!Env.Hide("kaikava") && t.Count > t0K)
                {   // ilu 52: kaigu käiguruum (põrandast 0,15 m üles) lõikab läbi ka teiste läbikäikude seinad/kaared ja kaigu enda teiste lõikude seinad (T19→T22: T22 tunneli vasak sein kaigu ees)
                    var sgK = new List<Vector3>(); foreach (var o in V) if (o.lin && o.t >= 1000 && !(o.a == g.a && o.b == g.b)) { sgK.Add(o.a); sgK.Add(o.b - o.a); }
                    if (sgK.Count > 0)
                    {
                        var srcK = t.GetRange(t0K, t.Count - t0K); var kb2 = new Bounds(v[srcK[0]], Vector3.zero); foreach (int q in srcK) kb2.Encapsulate(v[q]); kb2.Expand(new Vector3(3, 6, 3));
                        var sgN = new List<Vector3>(); for (int q = 0; q + 1 < sgK.Count; q += 2) { var sb2 = new Bounds(sgK[q], Vector3.zero); sb2.Encapsulate(sgK[q] + sgK[q + 1]); if (sb2.Intersects(kb2)) { sgN.Add(sgK[q]); sgN.Add(sgK[q + 1]); } }
                        if (sgN.Count > 0)
                        {
                            t.RemoveRange(t0K, t.Count - t0K); int nK = 0;
                            for (int i = 0; i + 2 < srcK.Count; i += 3) nK += KaikCut(srcK[i], srcK[i + 1], srcK[i + 2], 0, v, t, uv, nr, sgN, 1.0f, .15f);
                            if (nK > 0) Debug.Log("[K] läbikäik T" + g.t + ": kaigu käiguruumist ära " + nK + " tükki");
                        }
                    }
                }
                if (!Env.Hide("lkkorge") && t.Count > t0K)
                {   // ilu 56z: robot – lossi juures taevas hõljuvad kivilatid ja kahekaar on labikaik-võrgu tükid (kast ulatub 235 m-ni); tunneli/kaare osa ei saa olla lõigu kõrgemast otsast > 7 m kõrgemal
                    float yMax = Mathf.Max(g.a.y, g.b.y) + 7f; int nHi = 0; var hb = new Bounds(); bool hf = true;
                    for (int i = t0K; i + 2 < t.Count; )
                    {
                        if (v[t[i]].y > yMax || v[t[i + 1]].y > yMax || v[t[i + 2]].y > yMax) { for (int q = 0; q < 3; q++) { if (hf) { hb = new Bounds(v[t[i + q]], Vector3.zero); hf = false; } else hb.Encapsulate(v[t[i + q]]); } t.RemoveRange(i, 3); nHi++; }
                        else i += 3;
                    }
                    if (nHi > 0) Debug.Log("[K] läbikäik T" + g.t + " v" + gi + ": liiga kõrgel " + nHi + " kolmnurka ära (lõik " + g.a.ToString("F1") + " → " + g.b.ToString("F1") + ", tükid " + hb.min.ToString("F1") + "…" + hb.max.ToString("F1") + ")");
                }
                var mid = (g.a + g.b) * .5f;
                if (g.last && runN > 0 && !Env.Hide("lkvalgus") && (mid - lastLp).magnitude < 3f && lkLamp.Count > 0) { lkLamp.RemoveAt(lkLamp.Count - 1); runN--; } // ilu 55b: viimane lõik saab laterna alati (ülemise kaare all oli pime), eelmine liiga lähedal ära
                if (g.first || g.last || runN == 0 || Env.Hide("lkvalgus") || (mid - lastLp).magnitude >= 3f) // ilu 55: laternad jooksus ≥ 3 m vahega (lühikestel lõikudel ja tasase jätku liitekohas rippus kaks risti)
                {
                    runN++; int side = (runN & 1) == 0 ? 1 : -1; lastLp = mid;
                    var lp = mid + g.s * side * (LK_HW - .1f); lkLamp.Add(new Vector4(lp.x, mid.y + 1.45f, lp.z, U.Yaw(-g.s * side)));
                }
                if (g.last)
                {
                    var lgo = new GameObject("labikaik_valgus"); lgo.transform.SetParent(transform, false); lgo.transform.position = new Vector3(mid.x, mid.y + 2.1f, mid.z);
                    var L = lgo.AddComponent<Light>(); L.type = LightType.Point; L.color = new Color(1f, .76f, .48f); L.range = 7; L.intensity = 1.6f; L.shadows = LightShadows.None;
                }
            }
            if (v.Count == 0) return;
            var m = new Mesh { name = "labikaik", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents();
            var go = new GameObject("labikaik"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = stairStone != null ? stairStone : cobble; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = m;
            if (Env.On("lkvarv"))
            {   // ilu 55e: diagnostika – iga lõik (portaal + võlv) oma erksa värviga eraldi objektina, logis värv ja nimi (T25 kiil: mis lõigu osa see on)
                mr.enabled = false; itS.Add(t.Count);
                for (int k = 0; k + 1 < itS.Count; k++)
                {
                    if (itS[k + 1] <= itS[k]) continue; var c = Color.HSVToRGB((k * .618f) % 1f, .85f, 1f);
                    var mk = new Mesh { name = "lkv" + k, indexFormat = IndexFormat.UInt32 }; mk.SetVertices(v); mk.SetNormals(nr); mk.SetUVs(0, uv); mk.SetTriangles(t.GetRange(itS[k], itS[k + 1] - itS[k]), 0); mk.RecalculateBounds();
                    var gk = new GameObject("lkv_" + itN[k]); gk.transform.SetParent(go.transform, false); gk.AddComponent<MeshFilter>().sharedMesh = mk; gk.AddComponent<MeshRenderer>().sharedMaterial = Mats.Lit(c, .1f);
                    var bk = new Bounds(v[t[itS[k]]], Vector3.zero); for (int q = itS[k]; q < itS[k + 1]; q++) bk.Encapsulate(v[t[q]]); // ilu 56: kese ainult selle lõigu tippudest (mk.bounds võttis kõik tipud)
                    Debug.Log("[K] lkvarv " + itN[k] + ": #" + ColorUtility.ToHtmlStringRGB(c) + " kolmnurki " + (itS[k + 1] - itS[k]) / 3 + " kese " + bk.center.ToString("F1") + " ± " + bk.extents.ToString("F1"));
                }
            }
            Debug.Log("[K] läbikäik: tunneleid " + nRun + ", kaarportaale " + nPort + " (fassaadita otsi " + nFree + "), laternaid " + lkLamp.Count);
        }
        /// fassaadi kaugus punktist P väljapoole (uo) – kiired väljast (P + uo·3) tagasi, ava kõrvalt ja kohalt; mediaan; NaN = < 2 tabamust
        float LkFacade(Vector3 P, Vector3 uo, Vector3 s, float y)
        {
            var hits = new List<float>(); RaycastHit h;
            foreach (float lo in new[] { -(LK_HW + .45f), -(LK_HW + .9f), LK_HW + .45f, LK_HW + .9f, 0 })
                foreach (float hy in lo == 0 ? new[] { LK_H + .5f, LK_H + 1f } : new[] { 1f, 2.2f })
                {
                    var o = P + uo * 3f + s * lo; o.y = y + hy;
                    if (!Physics.Raycast(o, -uo, out h, 6f, NoTerrain, QueryTriggerInteraction.Ignore)) continue;
                    var nm = h.collider.name; bool ok = false; foreach (var pre in LK_CUTL) if (nm.StartsWith(pre)) { ok = true; break; }
                    if (ok) hits.Add(3f - h.distance);
                }
            if (hits.Count < 2) return float.NaN; hits.Sort(); return hits[hits.Count / 2];
        }
        static void LkArch(List<Vector2> o, float hw, float spring, float lo, int seg)
        {   // profiil vasakult põrandast → kand → poolring → paremale põrandani (x külg, y kõrgus)
            o.Add(new Vector2(-hw, lo)); o.Add(new Vector2(-hw, spring));
            for (int k = 1; k < seg; k++) { float a = Mathf.PI * (1 - k / (float)seg); o.Add(new Vector2(Mathf.Cos(a) * hw, spring + Mathf.Sin(a) * hw)); }
            o.Add(new Vector2(hw, spring)); o.Add(new Vector2(hw, lo));
        }
        static bool LkJoin(Vector3 p, Vector3 q) => new Vector2(p.x - q.x, p.z - q.z).sqrMagnitude < .0025f && Mathf.Abs(p.y - q.y) < .05f; // sama punkt (ka kõrguselt – astmega liide jääb ülekattega)
        static void LkVault(Vector3 A, Vector3 B, float ya, float yb, Vector3 u, Vector3 sA, Vector3 sB, bool capA, bool capB, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var s = new Vector3(-u.z, 0, u.x); // seina tasand jääb u-ga paralleelseks (sA·s = sB·s = 1)
            float spring = LK_H - LK_HW; var pi = new List<Vector2>(); var po = new List<Vector2>();
            LkArch(pi, LK_HW, spring, -.6f, 14); LkArch(po, LK_HW + LK_WT, spring, -.6f, 14);
            System.Func<Vector2, bool, Vector3> W = (p, b) => (b ? B : A) + (b ? sB : sA) * p.x + Vector3.up * ((b ? yb : ya) + p.y - (b ? B.y : A.y));
            float L = Vector3.Distance(new Vector3(A.x, 0, A.z), new Vector3(B.x, 0, B.z));
            for (int pass = 0; pass < 2; pass++)
            {
                var pr = pass == 0 ? pi : po; float sgn = pass == 0 ? -1 : 1; float acc = 0;
                for (int k = 0; k + 1 < pr.Count; k++)
                {
                    var p0 = pr[k]; var p1 = pr[k + 1]; float l = (p1 - p0).magnitude;
                    var mid = (p0 + p1) * .5f; Vector2 n2 = mid.y > spring + .01f ? (mid - new Vector2(0, spring)).normalized : new Vector2(Mathf.Sign(mid.x), 0); // n2 = teljest väljapoole; sisepind (sgn −1) vaatab telje poole
                    var n = (s * n2.x + Vector3.up * n2.y) * sgn;
                    int b0 = v.Count; v.Add(W(p0, false)); v.Add(W(p1, false)); v.Add(W(p1, true)); v.Add(W(p0, true));
                    for (int q = 0; q < 4; q++) nr.Add(n);
                    uv.Add(new Vector2(0, acc * .455f)); uv.Add(new Vector2(0, (acc + l) * .455f)); uv.Add(new Vector2(L * .455f, (acc + l) * .455f)); uv.Add(new Vector2(L * .455f, acc * .455f)); acc += l;
                    var fn = Vector3.Cross(v[b0 + 1] - v[b0], v[b0 + 2] - v[b0]);
                    if (Vector3.Dot(fn, n) < 0) { t.Add(b0); t.Add(b0 + 2); t.Add(b0 + 1); t.Add(b0); t.Add(b0 + 3); t.Add(b0 + 2); } else { t.Add(b0); t.Add(b0 + 1); t.Add(b0 + 2); t.Add(b0); t.Add(b0 + 2); t.Add(b0 + 3); }
                }
            }
            for (int e = 0; e < 2; e++)
            {   // otsarõngas (sise- ja välisprofiili vahel)
                if (e == 0 ? !capA : !capB) continue; bool bb = e == 1; var on = bb ? u : -u;
                for (int k = 0; k + 1 < pi.Count; k++) LkQuad(W(pi[k], bb), W(pi[k + 1], bb), W(po[k + 1], bb), W(po[k], bb), on, v, t, uv, nr);
            }
        }
        static void LkQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            int b0 = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); var hz = new Vector3(-n.z, 0, n.x); if (hz.sqrMagnitude < 1e-4f) hz = Vector3.right; hz.Normalize();
            foreach (var p in new[] { a, b, c, d }) { nr.Add(n); uv.Add(Mathf.Abs(n.y) > .5f ? new Vector2(p.x, p.z) * .455f : new Vector2(Vector3.Dot(p, hz), p.y) * .455f); }
            var fn = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(fn, n) < 0) { t.Add(b0); t.Add(b0 + 2); t.Add(b0 + 1); t.Add(b0); t.Add(b0 + 3); t.Add(b0 + 2); } else { t.Add(b0); t.Add(b0 + 1); t.Add(b0 + 2); t.Add(b0); t.Add(b0 + 2); t.Add(b0 + 3); }
        }
        /// kaarportaal fassaadi pinnas: P = fassaadi punkt teljel, y = trepijoon seal, dir −1 = alumine ots (väljas −u), +1 ülemine.
        /// Kiilkivid (9, vuugid 0,02 m) raadiusel LK_HW…LK_HW+0,42 (lukukivi 0,52 ja 0,05 m ees), piilarid 3 kivist 0,42 m laiad; sügavus 0,1 m väljas … 0,22 m sees.
        static void LkPortal(Vector3 P, Vector3 u, Vector3 s, float y, int dir, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            float hw = LK_HW, spring = LK_H - hw, rw = .42f, gap = .02f; var uo = u * dir;
            if (!Env.Hide("lkportaal")) P.y = 0; // ilu 57: P.y + y = kaks korda trepijoon (kõik 28 kaarportaali olid 2× kõrgusel taevas – lkkorge kustutas need)
            System.Func<float, float, float, Vector3> L = (x, yy, d) => P + s * x + Vector3.up * (y + yy) + uo * d;
            System.Action<Vector2[], float, float> prism = (c, dIn, dOut) =>
            {   // kumer hulknurk (x, y) + sügavus −dIn … +dOut
                int nc = c.Length; var ctr = Vector3.zero; foreach (var q in c) ctr += L(q.x, q.y, 0); ctr /= nc; ctr += uo * (dOut - dIn) * .5f;
                for (int k = 0; k < nc; k++) { int j = (k + 1) % nc; var a = L(c[k].x, c[k].y, -dIn); var b = L(c[j].x, c[j].y, -dIn); var cc = L(c[j].x, c[j].y, dOut); var d = L(c[k].x, c[k].y, dOut); var n = Vector3.Cross(b - a, cc - a).normalized; if (Vector3.Dot(n, (a + cc) * .5f - ctr) < 0) n = -n; LkQuad(a, b, cc, d, n, v, t, uv, nr); }
                for (int f = 0; f < 2; f++)
                {
                    float dd = f == 0 ? dOut : -dIn; var on = f == 0 ? uo : -uo; int b0 = v.Count;
                    foreach (var q in c) { var p = L(q.x, q.y, dd); v.Add(p); nr.Add(on); uv.Add(new Vector2(Vector3.Dot(p, s), p.y) * .455f); }
                    for (int k = 1; k + 1 < nc; k++) { var fn = Vector3.Cross(v[b0 + k] - v[b0], v[b0 + k + 1] - v[b0]); if (Vector3.Dot(fn, on) < 0) { t.Add(b0); t.Add(b0 + k + 1); t.Add(b0 + k); } else { t.Add(b0); t.Add(b0 + k); t.Add(b0 + k + 1); } }
                }
            };
            const int NV = 9; float da = Mathf.PI / NV;
            for (int k = 0; k < NV; k++)
            {
                float a0 = k * da + gap / hw * .5f, a1 = (k + 1) * da - gap / hw * .5f; bool key = k == NV / 2; float ro = hw + (key ? rw + .1f : rw);
                var c = new List<Vector2>();
                for (int q = 0; q <= 2; q++) { float a = Mathf.Lerp(a0, a1, q / 2f); c.Add(new Vector2(-Mathf.Cos(a) * hw, spring + Mathf.Sin(a) * hw)); }
                for (int q = 2; q >= 0; q--) { float a = Mathf.Lerp(a0, a1, q / 2f); c.Add(new Vector2(-Mathf.Cos(a) * ro, spring + Mathf.Sin(a) * ro)); }
                prism(c.ToArray(), .22f, key ? .15f : .1f);
            }
            for (int sg = -1; sg <= 1; sg += 2)
            {   // piilar: 3 kivi (alt 0,6 m maasse)
                float x0 = sg * hw, x1 = sg * (hw + rw); float[] ys = { -.6f, .5f, 1.05f, spring - gap * .5f };
                for (int k = 0; k < 3; k++)
                {
                    float yA = ys[k] + (k > 0 ? gap * .5f : 0), yB = ys[k + 1] - gap * .5f; float xo = k == 1 ? x1 - sg * .06f : x1;
                    prism(new[] { new Vector2(Mathf.Min(x0, xo), yA), new Vector2(Mathf.Max(x0, xo), yA), new Vector2(Mathf.Max(x0, xo), yB), new Vector2(Mathf.Min(x0, xo), yB) }, .22f, .1f);
                }
            }
        }
        int LabiLaternad(Dictionary<string, List<int>> cache)
        {
            int n = 0; foreach (var l in lkLamp) if (Put("Lantern_Wall", new Vector3(l.x, l.y, l.z), Quaternion.Euler(0, l.w, 0), Vector3.one * .7f, cache)) n++;
            lkLamp.Clear(); return n;
        }
        /// ilu 44 (O-244 „kivist sujuv ääris, mitte puidust/raudne käsipuu“): iga trepi (trepid.json) avatud servale madal liivakivi rinnatis –
        /// laius 0,3 m (astme serva taga, trepi küljeseina peal – vaba laius jääb), kõrgus 0,75 m trepijoonest (astmeninade joon → sile kalle, mitte sakiline), ümardatud pealispind, trepi kivi (stairStone), põrkekehaga.
        /// Välispind astme serva joonel (keskjoonest kiir alla, kuni all on trepi kivi). 0,3 m tükkide kaupa: tükk jääb ära, kui all pole trepi kivi,
        /// kõrval on sein/olemasolev rinnatis (GLB sakiline müür), läbikäigu tunnel, silla ots (≤ 1,4 m) või mõne teise trepilõigu koridor (≤ 1,15 m keskjoonest,
        /// |dy| < 2 m; sama trepi kõrvallõik ainult siis, kui see pöörab > 20°) – nii ei lõika ääris pöördemademel järgmise lõigu teed. Lipp -kpeida kasipuud.
        const float AA_H = .75f, AA_W = .3f, AA_DS = .3f, AA_BOT = .6f;
        /// ilu 45b: kaljuruumide trepid (T28–T34, astmed paki kaljuruumid-mesh'is, vaba laius 1–1,3 m) laiemaks: raudpiire on ära (RaudAra), kukkumise poolele astme kõrgusel
        /// kiviplaat kuni 1,15 m keskjoonest (sein/tala ees → kuni selleni, 0,1 m vahe), täidetud allapoole (≤ 3 m); Kasipuud paneb kivist äärise uuele servale. Lipp kaljulai.
        void KaljuLai()
        {
            if (BkUse("trepid_kaljulai")) return; // ilu 57zk: räsi sisaldab lippu kaljulai2
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); int nSt = 0, nBl = 0, nHead = 0, nJal = 0; float area = 0; RaycastHit h;
            bool aste = !Env.Hide("kaljulaiaste"); bool jalam = !Env.Hide("kaljulaijalam"); // ilu 57zr (robot 57zq: T29–T34 kitsaim 0,76–1,47 m lõigul 0 – trepi jalamil tasane maa 0,5–1,5 m all → plaat jäi „pearuumi“ reegli tõttu ära): all maa/põrand, mitte teine trepp → täida maani
            var AW = TrepiW(); var klW = new Dictionary<string, Dictionary<string, int>>(); string klK = null; // ilu 57zs: lõik 0 põhjused (robot 57zr: T29–T31 kitsaim lõigul 0, ääris mõlemal pool 0,9 m)
            System.Action<string> why = r => { if (klK == null) return; Dictionary<string, int> d; if (!klW.TryGetValue(klK, out d)) klW[klK] = d = new Dictionary<string, int>(); int c; d.TryGetValue(r, out c); d[r] = c + 1; };
            System.Func<Vector3, float, float, bool> walkBelow = (q, gy, top) =>
            {   // all on käiguala: mõni trepijoon (ka sama trepp, aga mitte sama lend plaadi kõrgusel) 1,6 m sees, ±0,35 m maapinna kõrgusel ja ≥ 0,45 m plaadist all
                foreach (var kw in AW)
                {
                    var ww = kw.Value;
                    for (int j = 0; j + 1 < ww.Length; j++)
                    {
                        var a0 = ww[j]; var dj = ww[j + 1] - a0; var ab = new Vector2(dj.x, dj.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                        var ap = new Vector2(q.x - a0.x, q.z - a0.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / l2);
                        float ly = a0.y + dj.y * f; if ((ap - ab * f).sqrMagnitude < 1.6f * 1.6f && Mathf.Abs(ly - gy) < .35f && ly < top - .45f) return true;
                    }
                }
                return false;
            };
            System.Func<Vector3, float, float> topAt = (p, y0) => Physics.Raycast(new Vector3(p.x, y0 + .45f, p.z), Vector3.down, out h, .9f, NoTerrain, QueryTriggerInteraction.Ignore) && h.collider.name.StartsWith("kaljuruumid") ? h.point.y : float.NaN;
            bool lai2 = !Env.Hide("kaljulai2"); // ilu 57zk (O-245/O-250): vaba laius ≥ 2,2 m – plaat 1,45 m keskjoonest (ääris 0,3 m sees → vaba ~2,3 m); sein ≤ 2,4 m → plaat seinani (trepp vastu seina, äärist pole vaja)
            float E = lai2 ? 1.45f : 1.15f, EW = lai2 ? 2.4f : 1.15f; const float DS = .1f;
            foreach (var kv in TrepiW())
            {
                var w = kv.Value; if (w.Length < 2) continue; var m0 = (w[0] + w[1]) * .5f; if (float.IsNaN(topAt(m0, m0.y))) continue; nSt++;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var d = w[i + 1] - w[i]; float L = new Vector2(d.x, d.z).magnitude; if (L < .3f) continue; var u = new Vector3(d.x, 0, d.z) / L; var sdv = new Vector3(-u.z, 0, u.x);
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        var side = sdv * sg; int n = Mathf.Max(1, Mathf.FloorToInt(L / DS)); float bf0 = 0, by = float.NaN, be0 = 0, be1 = 0;
                        klK = i == 0 && kv.Key >= 28 && kv.Key <= 34 ? "T" + kv.Key + " lõik 0 " + (sg > 0 ? "P" : "V") : null;
                        System.Action<float> emit = (f1) =>
                        {
                            if (float.IsNaN(by) || be1 - be0 < .12f || f1 - bf0 < .05f) return;
                            Vector3 a = w[i] + u * bf0, b = w[i] + u * f1; var mid = (a + b) * .5f + side * ((be0 + be1) * .5f); float th = .35f;
                            // ilu 46b: all ≤ 0,45 m maa → täida; all 0,45–2,6 m teine trepp/põrand (kaljuruumide U-trepp: alumine lõik) → plaati EI (pea- ja käiguruum; T29/T33 EI)
                            foreach (var pp in new[] { mid, a + side * be1, b + side * be1, a + side * ((be0 + be1) * .5f), b + side * ((be0 + be1) * .5f) })
                            {
                                float gT = M.GroundY(pp), gy = gT; string hn = null; if (Physics.Raycast(new Vector3(pp.x, by - .05f, pp.z), Vector3.down, out h, 3f, NoTerrain, QueryTriggerInteraction.Ignore) && h.point.y > gy) { gy = h.point.y; hn = h.collider.name; }
                                float dd = by - gy;
                                if (dd > .45f && dd < 2.6f)
                                {   // ilu 57zr: kaljuruumi põrand (kõrgem kui maa) või trepp all → pearuum jääb; muidu (maa, kivi) täidetakse
                                    bool room = hn != null && hn.StartsWith("kaljuruumid") && gy - gT > .15f;
                                    if (jalam && !room && !walkBelow(pp, gy, by)) { th = Mathf.Max(th, dd + .05f); nJal++; } else { nHead++; why(room ? "põrand all" : "trepp all"); return; }
                                }
                                else if (dd <= .45f) th = Mathf.Max(th, dd + .05f);
                            }
                            Block(new[] { a + side * be0, a + side * be1, b + side * be1, b + side * be0 }, new[] { by, by, by, by }, th, v, t, uv, nr); nBl++; area += (be1 - be0) * (f1 - bf0);
                        };
                        for (int k = 0; k < n; k++)
                        {
                            float f = (k + .5f) * L / n; var c = w[i] + u * f; c.y = w[i].y + d.y * (f / L); float yc = topAt(c, c.y);
                            float e = 0, e1 = 0; bool ok = !float.IsNaN(yc);
                            if (ok)
                            {
                                bool serv = Env.On("kaljulaiserv"); // ilu 57zw: vaikimisi VÄLJAS (robot 57zv: T30/T31 kitsaim 1,78 → 0,40 – plaat astme sisse) // ilu 57zu (robot 57zt: T29–T34 lõik 0 „aste kitsas 0.0“ – külje proov astme serval sattus naaberastmele): proovi ka ±0,08 m piki treppi
                                for (float x = .25f; x <= E + .01f; x += .05f)
                                {
                                    bool hit = false;
                                    foreach (float dl in serv ? new[] { 0f, -.08f, .08f, -.16f } : new[] { 0f }) { float yy = topAt(c + side * x + u * dl, yc); if (!float.IsNaN(yy) && Mathf.Abs(yy - yc) <= .06f) { hit = true; break; } }
                                    if (!hit) break; e = x;
                                }
                                float o0 = 0; // ilu 57zx: seinakiirte algus (aste: astme servast – keskelt tabasid kiired viltuste astmete tõuse = „sein 0.0 kaljuruumid“)
                                if (aste && i == 0 && kv.Key >= 28 && kv.Key <= 34)
                                {   // ilu 57zw (robot 57zv: T29–T31 lõik 0 „aste kitsas 0.0“ – lõigu 0 astmed on trepijoone suhtes viltu, külje proov ületab astmeserva): trepi keha ulatus
                                    // (kaljuruumide pind järjest ±0,45 m eelmisest, kuni 1,0 m keskjoonest) ja plaat serva kõrgusel – plaat ei lähe astme peale. Lipp -kpeida kaljulaiaste.
                                    float yp = yc, e2 = e, e3 = e > 0 ? e : .2f; for (float x = e > 0 ? e + .05f : .25f; x <= 1.0f; x += .05f) { float yy = topAt(c + side * x, yp); if (float.IsNaN(yy) || Mathf.Abs(yy - yp) > .45f) break; yp = yy; e2 = x; if (Mathf.Abs(yy - yc) <= .45f && e3 >= x - .06f) e3 = x; }
                                    if (Mathf.Abs(yp - yc) <= .15f || Env.Hide("kaljulaiaste2")) { e = e2; yc = yp; if (!Env.Hide("kaljulaiaste2")) o0 = Mathf.Max(0, e - .05f); }
                                    else if (Env.On("kaljulaiaste3") && e3 > .2f) { e = e3; o0 = Mathf.Max(0, e - .05f); why("aste serv " + (yp - yc).ToString("+0.0;-0.0") + " → plaat keskjoone astme kõrgusel"); } // ilu 57zy (robot 57zx: T29 1,88 / T31 1,76 / T33 1,47 / T34 1,93 – lõik 0 plaati polnud): plaat trepi keha servast keskjoone astme kõrgusel (serva vahe ≤ 0,45 m = aste), lipp kaljulaiaste3
                                    else why("aste serv " + (yp - yc).ToString("+0.0;-0.0")); // ilu 57zx (robot 57zw: T30 kitsaim 1,78 → 0,40 kaljulaiaste'ga): serv teisel astmel (> 0,15 m) → plaati ei tee
                                }
                                e1 = E; float ew = EW; bool wall = false; string wn = "";
                                if (!lai2) { foreach (float hy in new[] { .15f, .8f, 1.6f }) if (Physics.Raycast(new Vector3(c.x, yc + hy, c.z), side, out h, ew + .1f, NoTerrain, QueryTriggerInteraction.Ignore)) { ew = Mathf.Min(ew, h.distance - .1f); wall = true; } }
                                else
                                {   // 57zk: sein = tabab nii 0,15 kui 0,8 m kõrgusel (põrandast üles kinnine); üksik tabamus (nt teise lõigu põhi üleval) piirab ainult 1,45 m sees
                                    float d15 = 99, d80 = 99, d160 = 99;
                                    if (Physics.Raycast(new Vector3(c.x, yc + .15f, c.z) + side * o0, side, out h, EW + .1f - o0, NoTerrain, QueryTriggerInteraction.Ignore)) { d15 = h.distance + o0; wn = h.collider.name; }
                                    if (Physics.Raycast(new Vector3(c.x, yc + .8f, c.z) + side * o0, side, out h, EW + .1f - o0, NoTerrain, QueryTriggerInteraction.Ignore)) { d80 = h.distance + o0; if (d80 < d15) wn = h.collider.name; }
                                    if (Physics.Raycast(new Vector3(c.x, yc + 1.6f, c.z) + side * o0, side, out h, EW + .1f - o0, NoTerrain, QueryTriggerInteraction.Ignore)) { d160 = h.distance + o0; if (d160 < Mathf.Min(d15, d80)) wn = h.collider.name; }
                                    if (d15 < 99 && d80 < 99 && Mathf.Abs(d15 - d80) < .3f) { ew = Mathf.Min(d15, d80) - .1f; wall = true; }
                                    else { float dm = Mathf.Min(d15, Mathf.Min(d80, d160)); if (dm < E + .1f) { ew = dm - .1f; wall = true; } else ew = EW; }
                                    if (wall && ew > E) { float dmin = Mathf.Min(d15, Mathf.Min(d80, d160)); ew = Mathf.Min(ew, dmin - .1f); }
                                }
                                if (lai2) for (float x = e + .1f; x < ew; x += .1f) if (M.GroundY(c + side * x) > yc + .6f) { ew = x - .1f; wall = true; wn = "maa"; break; } // kalju (kõrguskaart) on ka sein
                                if (wall) e1 = lai2 ? ew : Mathf.Min(E, ew); // ilu 57zk: sein 2,4 m sees → plaat seinani
                                ok = e > .2f && e < Mathf.Max(E, e1) - .1f && e1 - e > .15f;
                                if (!ok) why(e <= .2f ? "aste kitsas " + e.ToString("0.0") : e >= Mathf.Max(E, e1) - .1f ? "juba lai" : "sein " + (e1 - e).ToString("0.0") + (wall ? "" : "?") + (wn.Length > 0 ? " " + (wn.Length > 22 ? wn.Substring(0, 22) : wn) : ""));
                            }
                            else why("astet pole");
                            float f0 = (float)k * L / n, fE = (k + 1f) * L / n;
                            if (ok && !float.IsNaN(by) && Mathf.Abs(yc - by) < .02f && Mathf.Abs(e - .02f - be0) < .06f && Mathf.Abs(e1 - be1) < .06f) continue; // sama aste → jätka plaati
                            emit(f0);
                            if (ok) { bf0 = f0; by = yc; be0 = e - .02f; be1 = e1; } else by = float.NaN;
                        }
                        emit(L);
                    }
                }
            }
            foreach (var kw in klW) { var sbw = new System.Text.StringBuilder("[K] kaljulai " + kw.Key + ":"); foreach (var r in kw.Value) sbw.Append(' ').Append(r.Key).Append('×').Append(r.Value); Debug.Log(sbw.ToString()); }
            Debug.Log("[K] kaljuruumide trepid laiemaks: treppe " + nSt + ", plaate " + nBl + ", pinda " + area.ToString("0.0") + " m² | jäi ära (all teine trepp/põrand < 2,6 m) " + nHead + " | jalamil täidetud maani " + nJal + (jalam ? "" : " (kaljulaijalam väljas)"));
            bkRec["trepid_kaljulai"] = new BkMesh { v = v.ToArray(), n = nr.ToArray(), uv = uv.ToArray(), t = t.ToArray(), log = new string[0] };
            StoneGO("trepid_kaljulai", bkRec["trepid_kaljulai"]);
        }
        void Kasipuud()
        {
            if (BkUse("kasipuud")) { BkUse("trepisein"); BkUse("trepialus"); return; }
            var tt = Resources.Load<TextAsset>(RES + "trepid"); if (tt == null) return;
            bool rockOn = !Env.Hide("trepisein"); var rv = new List<Vector3>(); var rt = new List<int>(); var ruv = new List<Vector2>(); var rnr = new List<Vector3>(); int nRock = 0;
            bool alusOn = !Env.Hide("trepialus"); var av = new List<Vector3>(); var at = new List<int>(); var auv = new List<Vector2>(); var anr = new List<Vector3>(); int nAlus = 0; float alusM = 0; bool alus2 = !Env.Hide("trepialus2"); // ilu 57zk
            var W = new Dictionary<int, Vector3[]>();
            foreach (var o in Json.L(Json.Parse(tt.text), "trepid")) { var f = Json.Fa(o, "w"); var w = new Vector3[f.Length / 3]; for (int j = 0; j < w.Length; j++) w[j] = new Vector3(f[3 * j], f[3 * j + 1], f[3 * j + 2]); W[Json.I(o, "i")] = w; }
            var ends = new List<Vector3>(); var la = Resources.Load<TextAsset>(RES + "linnaahel");
            if (la != null) { var S = Json.L(Json.Parse(la.text), "sillad"); if (S != null) foreach (var so in S) { var l = so as List<object>; if (l != null && l.Count >= 6) { ends.Add(new Vector3((float)(double)l[0], (float)(double)l[1], (float)(double)l[2])); ends.Add(new Vector3((float)(double)l[3], (float)(double)l[4], (float)(double)l[5])); } } }
            var tun = new List<LkVol>(); if (!Env.Hide("labikaik")) foreach (var g in LabiVols()) if (g.lin) tun.Add(g);
            var kaikL = new List<LkVol>(); int nKaik = 0; if (!Env.Hide("labikaik") && !Env.Hide("kaikaaris")) foreach (var g in LabiVols()) if (g.lagi) kaikL.Add(g); // ilu 57zw (robot 57zv: T10 ots → T13 alt käigus kasipuud +0,93 @ (0,6; −73,0)): ääris ei lähe lae all olevasse käiku
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); int nSide = 0, nWall = 0, nSkip = 0, nRun = 0, nCut = 0, nSeinA = 0; float len = 0;
            System.Func<Vector3, float, float> tread = (q, yl) =>
            {   // trepi kivi pind punktis q (keskjoone kõrgus yl), NaN = pole
                RaycastHit h; var o = new Vector3(q.x, yl + 1.3f, q.z);
                if (!Physics.Raycast(o, Vector3.down, out h, 2.6f, NoTerrain, QueryTriggerInteraction.Ignore)) return float.NaN;
                return (h.collider.name.StartsWith("trepid") || h.collider.name.StartsWith("kaljuruumid")) && Mathf.Abs(h.point.y - yl) < .75f ? h.point.y : float.NaN; // ilu 45b: kaljuruumide trepid (laiendus KaljuLai)
            };
            var run = new List<Vector3>(); // x, z = rinnatise keskjoon, y = trepijoone kõrgus
            System.Action<Vector3> flush = (side) =>
            {
                if (run.Count >= 2 && (run[run.Count - 1] - run[0]).magnitude >= .55f) { AarisSweep(run, side, v, t, uv, nr); nRun++; len += (run[run.Count - 1] - run[0]).magnitude; }
                run.Clear();
            };
            foreach (var kv in W)
            {
                var w = kv.Value; int nsg = w.Length - 1; int dT = 0, dK = 0, dW = 0, dO = 0, dR = 0; float dE = 0; var dN = new HashSet<string>(); // ilu 57s: põhjused trepi kaupa (robot „ääris puudu“)
                // ilu 44e: üks pidev jooks kogu trepi külje ulatuses (enne iga lõik eraldi → otsakaaned ja serva hüpped lõikude vahel = „saehambad“)
                var U3 = new Vector3[nsg]; var SD = new Vector3[nsg]; var LL = new float[nsg];
                for (int i = 0; i < nsg; i++) { var d = w[i + 1] - w[i]; LL[i] = new Vector2(d.x, d.z).magnitude; U3[i] = LL[i] > 1e-3f ? new Vector3(d.x, 0, d.z) / LL[i] : Vector3.forward; SD[i] = new Vector3(-U3[i].z, 0, U3[i].x); }
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    var E = new float[nsg]; var SK = new bool[nsg]; // ilu 57zk2: SK = trepisein või läbikäik → trepialust ei tee
                    for (int i = 0; i < nsg; i++)
                    {
                        E[i] = float.NaN; Vector3 a = w[i], b = w[i + 1]; float L = LL[i]; if (L < .3f) continue;
                        var m = (a + b) * .5f; var side = SD[i] * sg;
                        bool inT = false; foreach (var g in tun) if (g.t == kv.Key && Vector3.Distance(m, (g.a + g.b) * .5f) < .2f) inT = true;
                        if (inT) { nSkip++; dT++; SK[i] = true; continue; }
                        if (!Env.Hide("ummikmade") && ((kv.Key == 10 && i == nsg - 1 && sg == 1) || (kv.Key == 9 && i == 0 && sg == 1))) { nSkip++; dK++; continue; } // ilu 57zr (robot 57zq ummikud): T10 ülemise lõigu linna-poolne ja T9 alumise lõigu platoo-poolne ääris ära – sealt läheb uus made (OTS_KASI)
                        float e = 0; for (float x = .4f; x <= 2.01f; x += .1f) { if (float.IsNaN(tread(m + side * x, m.y))) break; e = x; }
                        if (e < (kv.Key >= 28 && kv.Key <= 34 && !Env.Hide("aariskitsas") ? .4f : .9f)) { nSkip++; dK++; dE = Mathf.Max(dE, e); continue; } // ilu 57u: kaljuruumide kitsad trepid T28–T34 (laius 0,4–0,7) said äärise ainult 2–6 lõigul → ≥ 0,4 m
                        if (kv.Key >= 28 && kv.Key <= 34 && !Env.Hide("aarismadal"))
                        {   // ilu 57zq (robot 57zp: T29–T34 kitsaim 0,76–1,26 m lõigul 0 = trepi alguses, piirab ääris): kus kõrval on langus < 0,5 m (trepi jalam, põrand kõrval), äärist ei tee – kukkuda pole kuhugi
                            float drop = 0; foreach (float f in new[] { .2f, .5f, .8f }) { var c = Vector3.Lerp(a, b, f); var q = c + side * (e + .45f); drop = Mathf.Max(drop, c.y - Ground(new Vector3(q.x, c.y + .5f, q.z))); }
                            if (drop < .5f) { nSkip++; dK++; continue; }
                        }
                        bool seinA = false;
                        if (rockOn && alusOn && alus2 && !Env.Hide("seinalus") && !(kv.Key >= 28 && kv.Key <= 34) && i > 0 && i < nsg - 1 && OtsKaugel(w, a, b, 2.5f)) // ilu 57zz3 (robot 57zz: T12 ots ikka UMMIK – viimane lõik 0,5 m, eelviimase ääris otsani): lõigu otsad ≥ 2,5 m trepi otstest // ilu 57zz: mitte esimesel/viimasel lõigul
                        {   // ilu 57zy (robot 57zx päris kaamerad T3/T8/T12/T16 r0,3: trepisein 13–16 m ja trepialus 15–18 m vahelduvad = seina jupid 1,5–2 m aluse pinnast ees): kus samale küljele tuleb trepialus, seina ei tee – külg on üks pind (alus), ääris tuleb tagasi. Lipp seinalus
                            alusDry = true; try { seinA = TrepiAlus2(kv.Key, a, b, side, true, tun, new List<Vector3>(), new List<int>(), new List<Vector2>(), new List<Vector3>()); } finally { alusDry = false; }
                            if (seinA) nSeinA++;
                        }
                        if (rockOn && !seinA && TrepiSein(W, kv.Key, i, a, b, side, e + .02f, U3[i], ends, rv, rt, ruv, rnr)) { dR++; nRock++; SK[i] = Env.Hide("alussein"); continue; } // ilu 57zr (robot 57zq plangud T3 P-külg 52 % trepisein): kaljukest ka seina poolel astmeploki küljele, lipp alussein // ilu 57za: alles pärast kitsa kontrolli, sisepind äärise sisepinnal (57y: e < 0,4 → sein 0,45 m keskjoonest, trepid kitsaks) // ilu 57y (O-250): kalju ≤ 4 m → kivisein trepi kõrval, ääris ainult avatud poolele
                        bool wall = false; RaycastHit wh;
                        foreach (float hy in new[] { .5f, .95f }) foreach (float f in new[] { .2f, .5f, .8f })
                            {
                                var q = Vector3.Lerp(a, b, f) + side * (e - .25f); q.y = Mathf.Lerp(a.y, b.y, f) + hy;
                                if (Physics.Raycast(q, side, out wh, .75f, NoTerrain, QueryTriggerInteraction.Ignore) && !wh.collider.name.StartsWith("trepid")) { wall = true; if (dN.Count < 6) dN.Add(wh.collider.name); }
                            }
                        if (wall) { nWall++; dW++; continue; }
                        nSide++; dO++; E[i] = e;
                        if (alusOn && !alus2 && !(kv.Key >= 28 && kv.Key <= 34) && TrepiAlus(W, kv.Key, i, a, b, side, e, U3[i], ends, tun, av, at, auv, anr)) { nAlus++; alusM += L; } // ilu 57zk (robot 57zj „plangud“ T3/T8/T12/T16): astmeplokid ulatuvad maani → külg kaljuks
                    }
                    if (alusOn && alus2 && !(kv.Key >= 28 && kv.Key <= 34)) for (int i = 0; i < nsg; i++) if (!SK[i] && LL[i] >= .3f && TrepiAlus2(kv.Key, w[i], w[i + 1], SD[i] * sg, !float.IsNaN(E[i]), tun, av, at, auv, anr)) { nAlus++; alusM += LL[i]; } // ilu 57zk2 (robot 57zk: T3 plangud olid P küljel – kitsas/sein, äärist pole → 57zk kate ei tulnud)
                    Vector3 runSide = SD[0] * sg; int miss = 0;
                    for (int i = 0; i < nsg; i++)
                    {
                        if (float.IsNaN(E[i])) { flush(runSide); miss = 0; continue; }
                        Vector3 a = w[i], b = w[i + 1]; float L = LL[i]; var u = U3[i];
                        bool pv = i > 0 && !float.IsNaN(E[i - 1]), nx = i + 1 < nsg && !float.IsNaN(E[i + 1]);
                        float e0 = pv ? (E[i - 1] + E[i]) * .5f : E[i], e1 = nx ? (E[i + 1] + E[i]) * .5f : E[i];
                        int ns = Mathf.Max(2, Mathf.CeilToInt(L / AA_DS));
                        for (int k = pv && run.Count > 0 ? 1 : 0; k <= ns; k++)
                        {
                            float f = k / (float)ns; var c = Vector3.Lerp(a, b, f); float yl = c.y;
                            float e = f < .5f ? Mathf.Lerp(e0, E[i], f * 2) : Mathf.Lerp(E[i], e1, (f - .5f) * 2);
                            var sv = SD[i] * sg; float mit = 1;
                            if (k == 0 && pv) { var mv = (SD[i - 1] + SD[i]).normalized * sg; mit = Mathf.Min(1.5f, 1f / Mathf.Max(.3f, Vector3.Dot(mv, sv))); sv = mv; }
                            else if (k == ns && nx) { var mv = (SD[i + 1] + SD[i]).normalized * sg; mit = Mathf.Min(1.5f, 1f / Mathf.Max(.3f, Vector3.Dot(mv, sv))); sv = mv; }
                            float rc = e + AA_W * .5f - .02f; var q = c + sv * (rc * mit); runSide = SD[i] * sg;
                            bool trd = !float.IsNaN(tread(c + sv * ((e - .06f) * mit), yl)), ok = true;
                            foreach (var k2 in W)
                            {
                                var w2 = k2.Value;
                                for (int j = 0; j + 1 < w2.Length && ok; j++)
                                {
                                    if (k2.Key == kv.Key && j == i) continue;
                                    Vector3 a2 = w2[j], b2 = w2[j + 1]; var d2 = b2 - a2; float L2 = new Vector2(d2.x, d2.z).magnitude; if (L2 < .05f) continue;
                                    if (k2.Key == kv.Key && Mathf.Abs(j - i) == 1 && Vector3.Dot(new Vector3(d2.x, 0, d2.z) / L2, u) > .94f) continue; // sama trepi sirge jätk (pööre < 20°) = pidev jooks; ilu 45: suurem pööre lõikab (44e .7 sulges mademe väljapääsu: T13/T16/T19/T25/T26 EI)
                                    var ab = new Vector2(d2.x, d2.z); var ap = new Vector2(q.x - a2.x, q.z - a2.z); float fp = Mathf.Clamp01(Vector2.Dot(ap, ab) / (L2 * L2));
                                    float y2 = a2.y + d2.y * fp; if (Mathf.Abs(y2 - yl) > 2f) continue;
                                    if ((ap - ab * fp).sqrMagnitude < 1.15f * 1.15f) ok = false;
                                }
                                if (!ok) break;
                            }
                            if (ok) foreach (var p in ends) if (Mathf.Abs(p.y - yl) < 2.5f && new Vector2(p.x - q.x, p.z - q.z).sqrMagnitude < 1.4f * 1.4f) { ok = false; break; }
                            if (ok) foreach (var g in tun) if (g.t != kv.Key && LkInside(g, q + Vector3.up * .5f)) { ok = false; break; }
                            if (ok) foreach (var g in kaikL) if (LkInside(g, q + Vector3.up * .5f) || LkInside(g, q + Vector3.up * 1f)) { ok = false; nKaik++; break; }
                            if (!ok) { nCut++; flush(runSide); miss = 0; continue; }
                            if (!trd) { if (++miss >= 2) { nCut++; flush(runSide); miss = 0; } continue; } // 1 puuduv astmeserv (0,3 m) = sild üle; ilu 45: 2 = ava (väljapääs terrassile), lõika
                            miss = 0; run.Add(new Vector3(q.x, yl, q.z));
                        }
                    }
                    flush(runSide);
                }
                if (dT + dK + dW + dR > 0) Debug.Log("[K] ääris T" + kv.Key + ": lõike ok " + dO + ", tunnel " + dT + ", kitsas " + dK + (dK > 0 ? " (laius ≤ " + dE.ToString("F1") + " m)" : "") + ", kaljusein " + dR + ", sein " + dW + (dN.Count > 0 ? " [" + string.Join(", ", dN) + "]" : "")); // ilu 57s
            }
            Debug.Log("[K] ääris (kivist rinnatis): külgi " + nSide + ", jooksu " + nRun + ", pikkus " + len.ToString("0") + " m | sein/rinnatis " + nWall + ", vahele (tunnel/kitsas) " + nSkip + ", lõigatud tükke (pööre/ristumine/silla ots) " + nCut + ", lae all käigus " + nKaik);
            bkRec["kasipuud"] = new BkMesh { v = v.ToArray(), n = nr.ToArray(), uv = uv.ToArray(), t = t.ToArray(), log = new string[0] };
            StoneGO("kasipuud", bkRec["kasipuud"]);
            if (rockOn) { Debug.Log("[K] trepisein (O-250): lõike " + nRock + ", aluse tõttu ära (seinalus) " + nSeinA); bkRec["trepisein"] = new BkMesh { v = rv.ToArray(), n = rnr.ToArray(), uv = ruv.ToArray(), t = rt.ToArray(), log = new string[0] }; StoneGO("trepisein", bkRec["trepisein"]); }
            foreach (var kv in alusWhy) if (kv.Key == 3 || kv.Key == 8 || kv.Key == 12 || kv.Key == 16) { var sbw = new System.Text.StringBuilder("[K] trepialus T" + kv.Key + " vahele:"); foreach (var r in kv.Value) sbw.Append(' ').Append(r.Key).Append(" x").Append(r.Value).Append(';'); Debug.Log(sbw.ToString()); }
            foreach (var kv in alusDbg) Debug.Log("[K] trepialus T" + kv.Key + ": küljed " + kv.Value.x + ", normaal " + (kv.Value.y >= 0 ? "välja" : "SISSE") + " (keskmine dot " + (kv.Value.y / Mathf.Max(1, kv.Value.z)).ToString("F2") + "), esimene " + alusPos[kv.Key]);
            if (alusOn) { Debug.Log("[K] trepialus (57zk, kalju astmeplokkide ees): lõike " + nAlus + ", " + alusM.ToString("0") + " m"); bkRec["trepialus"] = new BkMesh { v = av.ToArray(), n = anr.ToArray(), uv = auv.ToArray(), t = at.ToArray(), log = new string[0] }; StoneGO("trepialus", bkRec["trepialus"]); }
        }
        /// ilu 57zk (robot 57zj: T3/T8/T12/T16 külje all „planguaed“ – pikad õhukesed püstlauad vahedega; trepisein3 ei muutnud): linnamäe trepi iga aste on
        /// kiviplokk trepi alumise otsa kõrguseni (T3: 70,4 → 86 m), venitatud tekstuur ja pöörde astmed nihkes = plangud. Avatud külje (ääris) alla kaljukate:
        /// välispind 0,32 m astme servast väljas, mügarad ainult sissepoole (≤ 0,25 m), pealis äärise alumise serva kõrgusel (aste − 0,6), põhi maa sees.
        /// Ainult pilt (põrkekeha pole – kõnd ja hüpe ei muutu). Ei tee: maja/sild/teine trepp/läbikäik kõrval, vahe maaga < 0,5 m. Lipp trepialus.
        /// ilu 57zk2: astmeploki pind leitakse kiirega väljast (külje kiir 3,5 m, 5 kohta lõigul), kate igale küljele, kus esimene tabamus on trepi kiviplokk
        /// (ka kitsas/seina pool, kus äärist pole – seal pealis astmest 0,3 m all ja väljaulatus 0,2 m). Ainult pilt.
        bool TrepiAlus2(int ti, Vector3 a, Vector3 b, Vector3 side, bool aar, List<LkVol> tun, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            float TOP = aar ? .6f : .3f, OUT = aar ? .32f : .2f, fs = -1e9f, gmin = 1e9f; int ok = 0; RaycastHit h;
            foreach (float f in new[] { .1f, .3f, .5f, .7f, .9f })
            {
                var c = Vector3.Lerp(a, b, f); float gy = M.GroundY(c + side * 1.6f); gmin = Mathf.Min(gmin, gy);
                foreach (var g in tun) if (LkInside(g, c + side * 1.4f + Vector3.up * (gy - c.y + .5f))) { AlusWhy(ti, "läbikäik T" + g.t); return false; }
                if (c.y - TOP - gy < .5f) continue;
                bool hit = false;
                foreach (float hy in new[] { (c.y - TOP + gy) * .5f, c.y - TOP - .3f })
                {
                    var o = new Vector3(c.x, hy, c.z) + side * 3.5f;
                    bool got = Physics.Raycast(o, -side, out h, 3.5f, NoTerrain, QueryTriggerInteraction.Ignore);
                    if (got && !h.collider.name.StartsWith("trepid") && h.collider.name.StartsWith("muur") && !Env.Hide("alusmuur"))
                    {   // ilu 57zo (robot 57zn plangulatt: T3 plangud = astmeplokkide küljed 70,4 → 80 m, kalju (muur4) visuaal on seal astme pärast ära lõigatud, põrkekeha jäi ette): muur läbi
                        got = false; foreach (var hh in Physics.RaycastAll(o, -side, 3.5f, NoTerrain, QueryTriggerInteraction.Ignore)) if (hh.collider.name.StartsWith("trepid") && (!got || hh.distance < h.distance)) { h = hh; got = true; }
                        if (got) AlusWhy(ti, "läbi muuri");
                    }
                    if (!got || !h.collider.name.StartsWith("trepid")) { hit = false; AlusWhy(ti, !got || h.collider == null ? "kiir tühi" : "ees " + h.collider.name); break; }
                    fs = Mathf.Max(fs, 3.5f - h.distance); hit = true;
                }
                if (hit) ok++;
            }
            if (ok < 3 || fs < .3f || fs > 2.4f) { AlusWhy(ti, "ok " + ok + "/5 pind " + fs.ToString("0.0")); return false; }
            if (!Env.Hide("alusyle")) { var dd = b - a; float hl = new Vector2(dd.x, dd.z).magnitude; if (hl > .01f) { var ex = dd * (.5f / hl); a -= ex; b += ex; } } // ilu 57zs (robot 57zr plangud p0/p3: kõverate treppide välisnurgas astmeploki otsatahk 0,46 m kesta ees): kest 0,5 m üle lõigu otste
            var A0 = a + side * (fs + OUT); var B0 = b + side * (fs + OUT); var A1 = a + side * (fs - .4f); var B1 = b + side * (fs - .4f);
            float bot = gmin - .5f, tA = Mathf.Max(a.y - TOP, bot + .3f), tB = Mathf.Max(b.y - TOP, bot + .3f);
            int t0 = t.Count; RockWall(A0, B0, A1, B1, -side, -side, tA, tB, bot, v, t, uv, nr, true, OUT / .9f, false, .5f);
            {   // 57zm: robot – kas näod vaatavad välja (dot > 0) ja kus kate on
                float sd = 0; int nd = 0; for (int q = t0; q < t.Count; q += 3) { var n = Vector3.Cross(v[t[q + 1]] - v[t[q]], v[t[q + 2]] - v[t[q]]); if (n.sqrMagnitude < 1e-10f || Mathf.Abs(n.normalized.y) > .5f) continue; sd += Vector3.Dot(n.normalized, side); nd++; }
                Vector4 a4; alusDbg.TryGetValue(ti, out a4); if (!alusDry) alusDbg[ti] = a4 + new Vector4(1, sd, nd, 0);
                if (a4.x == 0 && !alusDry) alusPos[ti] = "lõik " + ((A0 + B0) * .5f).ToString("F1") + " y " + bot.ToString("0.0") + "…" + tA.ToString("0.0") + " külg " + side.ToString("F2") + " pind " + (fs + OUT).ToString("0.00") + " m";
            }
            return true;
        }
        readonly Dictionary<int, Dictionary<string, int>> alusWhy = new Dictionary<int, Dictionary<string, int>>();
        static bool OtsKaugel(Vector3[] w, Vector3 a, Vector3 b, float d) { var e0 = new Vector2(w[0].x, w[0].z); var e1 = new Vector2(w[w.Length - 1].x, w[w.Length - 1].z); foreach (var p in new[] { new Vector2(a.x, a.z), new Vector2(b.x, b.z) }) if ((p - e0).magnitude < d || (p - e1).magnitude < d) return false; return true; }
        bool alusDry; void AlusWhy(int ti, string r) { if (alusDry) return; if (r.Length > 34) r = r.Substring(0, 34); Dictionary<string, int> d; if (!alusWhy.TryGetValue(ti, out d)) alusWhy[ti] = d = new Dictionary<string, int>(); int n; d.TryGetValue(r, out n); d[r] = n + 1; }
        readonly Dictionary<int, Vector4> alusDbg = new Dictionary<int, Vector4>(); readonly Dictionary<int, string> alusPos = new Dictionary<int, string>();
        bool TrepiAlus(Dictionary<int, Vector3[]> W, int ti, int i, Vector3 a, Vector3 b, Vector3 side, float e, Vector3 u, List<Vector3> ends, List<LkVol> tun, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            const float OUT = .32f, TOP = .6f; float gap = 0, gmin = 1e9f; RaycastHit h;
            foreach (float f in new[] { 0f, .25f, .5f, .75f, 1f })
            {
                var c = Vector3.Lerp(a, b, f); var q = c + side * (e + OUT); float gy = M.GroundY(q); gmin = Mathf.Min(gmin, gy); gap = Mathf.Max(gap, c.y - TOP - gy);
                if (Physics.Raycast(new Vector3(q.x, c.y - .05f, q.z), Vector3.down, out h, Mathf.Max(.2f, c.y - gy + .5f), NoTerrain, QueryTriggerInteraction.Ignore) && h.point.y > gy + .15f)
                {   // all midagi muud kui trepi enda plokk (maja, sild, teine trepp, müür) → ei kata
                    var cn = h.collider.name; if (!cn.StartsWith("trepid") || h.point.y > c.y - TOP - .3f) return false;
                }
                if (Physics.Raycast(q + Vector3.up * .3f, side, out h, .6f, NoTerrain, QueryTriggerInteraction.Ignore) && !h.collider.name.StartsWith("trepid")) return false; // sein kohe kõrval
                foreach (var g in tun) if (LkInside(g, q + Vector3.up * .5f)) return false;
                foreach (var p2 in ends) if (Mathf.Abs(p2.y - c.y) < 3f && new Vector2(p2.x - q.x, p2.z - q.z).sqrMagnitude < 1.6f * 1.6f) return false;
                foreach (var k2 in W)
                {   // teine trepp (või sama trepi teine lõik) läheb külje alt/kõrvalt läbi → ei kata (koridor jääb vabaks)
                    var w2 = k2.Value;
                    for (int j2 = 0; j2 + 1 < w2.Length; j2++)
                    {
                        if (k2.Key == ti && Mathf.Abs(j2 - i) <= 1) continue;
                        Vector3 a2 = w2[j2], b2 = w2[j2 + 1]; var d2 = b2 - a2; float L2 = new Vector2(d2.x, d2.z).magnitude; if (L2 < .05f) continue;
                        var ab = new Vector2(d2.x, d2.z); var ap = new Vector2(q.x - a2.x, q.z - a2.z); float fp = Mathf.Clamp01(Vector2.Dot(ap, ab) / (L2 * L2)); float y2 = a2.y + d2.y * fp;
                        if (y2 < c.y + .5f && y2 > gy - 2.5f && (ap - ab * fp).sqrMagnitude < 1.8f * 1.8f) return false;
                    }
                }
            }
            if (gap < .5f) return false;
            var wv = W[ti]; int nsg = wv.Length - 1; Vector3 mA = side, mB = side; float sgn;
            { var d0 = b - a; var s0 = new Vector3(-d0.z, 0, d0.x).normalized; sgn = Vector3.Dot(s0, side) >= 0 ? 1 : -1; }
            System.Func<int, Vector3> sdOf = j => { var d1 = wv[j + 1] - wv[j]; return new Vector3(-d1.z, 0, d1.x).normalized * sgn; };
            if (i > 0 && new Vector2(wv[i].x - wv[i - 1].x, wv[i].z - wv[i - 1].z).sqrMagnitude > .01f) mA = (sdOf(i - 1) + side).normalized;
            if (i + 1 < nsg && new Vector2(wv[i + 2].x - wv[i + 1].x, wv[i + 2].z - wv[i + 1].z).sqrMagnitude > .01f) mB = (sdOf(i + 1) + side).normalized;
            float kA = 1f / Mathf.Max(.5f, Vector3.Dot(mA, side)), kB = 1f / Mathf.Max(.5f, Vector3.Dot(mB, side));
            var A0 = a + mA * ((e + OUT) * kA); var B0 = b + mB * ((e + OUT) * kB); var A1 = a + mA * ((e - .4f) * kA); var B1 = b + mB * ((e - .4f) * kB);
            float bot = gmin - .5f, tA = Mathf.Max(a.y - TOP, bot + .3f), tB = Mathf.Max(b.y - TOP, bot + .3f);
            RockWall(A0, B0, A1, B1, -mA, -mB, tA, tB, bot, v, t, uv, nr, true, .35f, false, .5f); return true;
        }
        /// ilu 57y (O-250 „trepid vastu kaljuseina, kui võimalik“): lõigu küljel tõuseb kalju (maastiku kiir 0,6 ja 1,5 m kõrgusel tabab ≤ 4 m kolmes kohas)
        /// ja vahel pole käidavat maad (|maa − aste| < 0,4 ja nõlv < 40°), ehitist, teise trepi koridori ega silla otsa → vahe täidetakse kaljukiviga:
        /// sisepind astme serval, välisserv 0,5 m kalju sees, pealis kalju kõrgusel (0,9 … 2,4 m astmest). Lipp trepisein.
        bool TrepiSein(Dictionary<int, Vector3[]> W, int ti, int i, Vector3 a, Vector3 b, Vector3 side, float re, Vector3 u, List<Vector3> ends, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var fr = new[] { .15f, .5f, .85f }; var dd = new float[3]; RaycastHit h;
            for (int j = 0; j < 3; j++)
            {
                var q = Vector3.Lerp(a, b, fr[j]) + side * re; float dm = 99;
                foreach (float hy in new[] { .6f, 1.5f }) { if (!Physics.Raycast(q + Vector3.up * hy, side, out h, 4.2f, 1 << TerrainLayer, QueryTriggerInteraction.Ignore)) return false; dm = Mathf.Min(dm, h.distance); }
                if (Physics.Raycast(q + Vector3.up * .6f, side, out h, dm, NoTerrain, QueryTriggerInteraction.Ignore) && !h.collider.name.StartsWith("trepid")) return false;
                for (float x = .25f; x < dm; x += .4f)
                {   // vahel käidav maa või põrand/ehitis (kaljuruumide toad, müür) → ei täida
                    var gp = q + side * x; float gy = M.GroundY(gp); if (Mathf.Abs(gy - q.y) < .4f && M.Slope(gp) < 40) return false;
                    if (Physics.Raycast(new Vector3(gp.x, q.y + 2.6f, gp.z), Vector3.down, out h, 2.6f + Mathf.Max(0, q.y - gy) + .5f, NoTerrain, QueryTriggerInteraction.Ignore) && h.point.y > gy + .15f && !h.collider.name.StartsWith("trepid")) return false;
                }
                for (float x = .3f; x < dm + .3f; x += .6f)
                {
                    var p = q + side * x;
                    foreach (var p2 in ends) if (Mathf.Abs(p2.y - q.y) < 3f && new Vector2(p2.x - p.x, p2.z - p.z).sqrMagnitude < 1.6f * 1.6f) return false;
                    foreach (var k2 in W)
                    {
                        var w2 = k2.Value;
                        for (int j2 = 0; j2 + 1 < w2.Length; j2++)
                        {
                            if (k2.Key == ti && j2 == i) continue;
                            Vector3 a2 = w2[j2], b2 = w2[j2 + 1]; var d2 = b2 - a2; float L2 = new Vector2(d2.x, d2.z).magnitude; if (L2 < .05f) continue;
                            if (k2.Key == ti && Mathf.Abs(j2 - i) == 1 && Vector3.Dot(new Vector3(d2.x, 0, d2.z) / L2, u) > .94f) continue;
                            var ab = new Vector2(d2.x, d2.z); var ap = new Vector2(p.x - a2.x, p.z - a2.z); float fp = Mathf.Clamp01(Vector2.Dot(ap, ab) / (L2 * L2));
                            if (Mathf.Abs(a2.y + d2.y * fp - q.y) < 3f && (ap - ab * fp).sqrMagnitude < 1.3f * 1.3f) return false;
                        }
                    }
                }
                dd[j] = dm;
            }
            // ilu 57zc: pöördel sisemine ja välimine serv poolitaja suunas (nagu ääris) → naaberlõikude seinad liituvad, otsakaaned ei paista „uimedena“
            var wv = W[ti]; int nsg = wv.Length - 1; Vector3 mA = side, mB = side; float sgn = 1;
            { var d0 = b - a; var s0 = new Vector3(-d0.z, 0, d0.x).normalized; sgn = Vector3.Dot(s0, side) >= 0 ? 1 : -1; }
            System.Func<int, Vector3> sdOf = j => { var d1 = wv[j + 1] - wv[j]; return new Vector3(-d1.z, 0, d1.x).normalized * sgn; };
            if (i > 0 && new Vector2(wv[i].x - wv[i - 1].x, wv[i].z - wv[i - 1].z).sqrMagnitude > .01f) mA = (sdOf(i - 1) + side).normalized;
            if (i + 1 < nsg && new Vector2(wv[i + 2].x - wv[i + 1].x, wv[i + 2].z - wv[i + 1].z).sqrMagnitude > .01f) mB = (sdOf(i + 1) + side).normalized;
            float kA = 1f / Mathf.Max(.5f, Vector3.Dot(mA, side)), kB = 1f / Mathf.Max(.5f, Vector3.Dot(mB, side));
            var A0 = a + mA * (re * kA); var B0 = b + mB * (re * kB); var A1 = a + mA * ((re + Mathf.Max(dd[0], dd[1]) + .5f) * kA); var B1 = b + mB * ((re + Mathf.Max(dd[1], dd[2]) + .5f) * kB);
            float tA = Mathf.Clamp(M.GroundY(A1), a.y + .9f, a.y + 2.4f), tB = Mathf.Clamp(M.GroundY(B1), b.y + .9f, b.y + 2.4f);
            float bot = Mathf.Min(Mathf.Min(a.y, b.y) - .4f, Mathf.Min(Mathf.Min(M.GroundY(A0), M.GroundY(B0)), Mathf.Min(M.GroundY((A0 + A1) * .5f), M.GroundY((B0 + B1) * .5f))) - .3f);
            if (Env.Hide("trepisein2")) { Block(new[] { A0, B0, B1, A1 }, new[] { tA, tB, tB, tA }, Mathf.Max(tA, tB) - bot, v, t, uv, nr); return true; }
            RockWall(A0, B0, A1, B1, mA, mB, tA, tB, bot, v, t, uv, nr, !Env.Hide("trepisein3"), 1f, true, !Env.Hide("trepisein3") && !Env.Hide("seinharv") ? .45f : 0f); return true; // ilu 57zk: 0,3 m võrk ei muutnud pilti (plangud polnud trepisein), laadimine 8,1 → 9,2 s → 0,45 m (lipp seinharv)
        }
        /// ilu 57zc (robot 57zb: „planguaed / püstlauad“, „triibuline paneel“): suured ümarad kaljumügarad – 0,5 m võrk, madala sagedusega müra maailma
        /// koordinaatidest (naaberlõigud klapivad), pinda lükatakse ainult kalju poole (0 … 0,6 m, trepp ei kitsene), kihid (rõhtsad astangud), ümar pealis.
        /// Otsakaantel omad tipud ja UV (enne venitatud triibud). UV tihedus nagu kaljumüüril (0,14 / m).
        static void RockWall(Vector3 A0, Vector3 B0, Vector3 A1, Vector3 B1, Vector3 mA, Vector3 mB, float tA, float tB, float bot, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr, bool fine = false, float amp = 1f, bool round = true, float grid = 0f)
        {
            const float UVS = .14f; if (grid <= 0) grid = fine ? .3f : .5f; // ilu 57zk: amp/round/grid – trepi alune kaljukate (trepialus) ja hõredam trepisein (seinharv)
            System.Func<Vector3, float> nz = p => Mathf.PerlinNoise(p.x * .33f + 31.7f, p.y * .42f + 7.3f) * .45f + Mathf.PerlinNoise(p.z * .33f + 5.1f, p.y * .42f + 17.9f) * .45f + Mathf.PerlinNoise((p.x + p.z) * 1.1f + 3.1f, p.y * 1.1f + 11.9f) * .1f;
            if (fine) nz = p => Mathf.PerlinNoise(p.x * .33f + 31.7f, p.y * .42f + 7.3f) * .3f + Mathf.PerlinNoise(p.z * .33f + 5.1f, p.y * .42f + 17.9f) * .3f + Mathf.PerlinNoise(p.x * .95f + 2.3f, p.y * 1.15f + 4.1f) * .25f + Mathf.PerlinNoise(p.z * .95f + 6.9f, p.y * 1.15f + 9.7f) * .25f + Mathf.PerlinNoise((p.x - p.z) * 2.4f + 8.3f, p.y * 2.4f + 1.7f) * .12f; // ilu 57zj (trepisein3): 1 m ja 0,4 m mügarad – 3 m mustriga paistis sein „plankudena“
            System.Func<Vector3, float> lay = p => { float y = p.y / 1.1f + Mathf.PerlinNoise(p.x * .2f, p.z * .2f) * 1.5f; float fr = y - Mathf.Floor(y); return Mathf.SmoothStep(0, 1, Mathf.Clamp01((fr - .75f) / .25f)) * .12f; }; // kihtide astang
            if (fine) lay = p => { float y = p.y / .55f + Mathf.PerlinNoise(p.x * .5f, p.z * .5f) * 1.6f; float fr = y - Mathf.Floor(y); return Mathf.SmoothStep(0, 1, Mathf.Clamp01((fr - .7f) / .3f)) * .14f; };
            float L = new Vector2(B0.x - A0.x, B0.z - A0.z).magnitude; int nu = Mathf.Max(2, Mathf.CeilToInt(L / grid)); int k0 = v.Count;
            float hMax = Mathf.Max(tA, tB) - bot; int nh = Mathf.Max(2, Mathf.CeilToInt(hMax / grid));
            var uax = (B0 - A0); uax.y = 0; uax = uax.sqrMagnitude > 1e-6f ? uax.normalized : Vector3.right;
            for (int ii = 0; ii <= nu; ii++)
            {
                float f = ii / (float)nu; var e0 = Vector3.Lerp(A0, B0, f); var md = Vector3.Lerp(mA, mB, f).normalized;
                float top = Mathf.Lerp(tA, tB, f) + (Mathf.PerlinNoise(e0.x * .22f + 9.1f, e0.z * .22f + 2.7f) - .5f) * .6f + (fine ? (Mathf.PerlinNoise(e0.x * 1.1f + 4.4f, e0.z * 1.1f + 7.7f) - .5f) * .45f : 0f); // 57zj: harjajoon ei ole sirge „laud“
                if (!round) top = Mathf.Lerp(tA, tB, f) - Mathf.PerlinNoise(e0.x * .9f + 4.4f, e0.z * .9f + 7.7f) * .15f; // 57zk trepialus: pealis äärise all, mitte üle
                for (int j = 0; j <= nh; j++)
                {
                    float y = Mathf.Lerp(bot, top, j / (float)nh); var p = new Vector3(e0.x, y, e0.z);
                    float dsp = (nz(p) * .6f + lay(p)) * amp; if (round) { if (j == nh) dsp += .3f; else if (j == nh - 1) dsp += .08f; } // ümar pealis
                    p += md * dsp; v.Add(p); uv.Add(new Vector2(Vector3.Dot(p, uax), p.y) * UVS); nr.Add(Vector3.zero);
                }
            }
            System.Func<int, int, int> id = (ii, j) => k0 + ii * (nh + 1) + j;
            int kT = v.Count; for (int ii = 0; ii <= nu; ii++) { float f = ii / (float)nu; var o = Vector3.Lerp(A1, B1, f); var p = new Vector3(o.x, v[id(ii, nh)].y + .2f, o.z); v.Add(p); uv.Add(new Vector2(p.x, p.z) * UVS); nr.Add(Vector3.zero); }
            int t0 = t.Count; var side = (mA + mB).normalized;
            System.Action<int, int, int, Vector3> tri = (x, y, z, want) => { var n = Vector3.Cross(v[y] - v[x], v[z] - v[x]); if (Vector3.Dot(n, want) < 0) { t.Add(x); t.Add(z); t.Add(y); } else { t.Add(x); t.Add(y); t.Add(z); } };
            for (int ii = 0; ii < nu; ii++)
            {
                for (int j = 0; j < nh; j++) { tri(id(ii, j), id(ii + 1, j), id(ii + 1, j + 1), -side); tri(id(ii, j), id(ii + 1, j + 1), id(ii, j + 1), -side); }
                tri(id(ii, nh), id(ii + 1, nh), kT + ii + 1, Vector3.up); tri(id(ii, nh), kT + ii + 1, kT + ii, Vector3.up);
            }
            for (int q = t0; q < t.Count; q += 3) { var n = Vector3.Cross(v[t[q + 1]] - v[t[q]], v[t[q + 2]] - v[t[q]]); nr[t[q]] += n; nr[t[q + 1]] += n; nr[t[q + 2]] += n; }
            for (int q = k0; q < v.Count; q++) nr[q] = nr[q].sqrMagnitude > 1e-12f ? nr[q].normalized : Vector3.up;
            foreach (var en in new[] { 0, nu })
            {   // otsakaas omade tippudega (lame normaal, UV kaane tasapinnas)
                var mdn = en == 0 ? mA : mB; var want = en == 0 ? -uax : uax; int c0 = v.Count; var o = en == 0 ? A1 : B1;
                for (int j = 0; j <= nh; j++) { var p = v[id(en, j)]; v.Add(p); uv.Add(new Vector2(Vector3.Dot(p, mdn), p.y) * UVS); nr.Add(want); }
                int cT = v.Count; var pt = v[kT + en]; v.Add(pt); uv.Add(new Vector2(Vector3.Dot(pt, mdn), pt.y) * UVS); nr.Add(want);
                int cB = v.Count; var pb = new Vector3(o.x, bot, o.z); v.Add(pb); uv.Add(new Vector2(Vector3.Dot(pb, mdn), pb.y) * UVS); nr.Add(want);
                for (int j = 0; j < nh; j++) tri(c0 + j, c0 + j + 1, cB, want);
                tri(c0 + nh, cT, cB, want);
            }
        }
        /// ilu 45b: ääris ja trepiotsad küpsetatud (Resources/Kodu2/aaris_kupsetus.bytes, robot -kseq labikaik kirjutab) – telefonis ei kiiri ega arvuta; lipp aariskupsetus.
        /// Vananenud (trepid/labikaik/linnaahel/rambid/info muutus) → arvutatakse nagu enne.
        class BkMesh { public Vector3[] v, n; public Vector2[] uv; public int[] t; public string[] log; }
        readonly Dictionary<string, BkMesh> bkRec = new Dictionary<string, BkMesh>(); Dictionary<string, BkMesh> bkC;
        static uint BkHash()
        {
            uint h = 2166136261;
            foreach (var nm in new[] { "labikaik", "trepid", "linnaahel", "rambid", "info" }) { var ta = Resources.Load<TextAsset>(RES + nm); if (ta == null) continue; foreach (char ch in ta.text) { h ^= ch; h *= 16777619; } }
            return h ^ (Env.Hide("lossitorn") ? 0x531Fu : 0x5320u) ^ (Env.Hide("lossitee") ? 0u : 0x7E00u) ^ (Env.Hide("tornisein") ? 0u : 0x0A00u) ^ (Env.Hide("tornikaks") ? 0u : 0x00B0u) ^ (Env.Hide("lkportaal") ? 0u : 0x000Cu) ^ (Env.Hide("aariskitsas") ? 0u : 0x5700000u) ^ (Env.Hide("trepisein") ? 0u : Env.Hide("trepisein2") ? 0x2500000u : Env.Hide("trepisein3") ? 0x2500C00u : 0x2500C30u) ^ (Env.Hide("otsadkasi") ? 0u : 0x10000F50u) ^ (Env.Hide("madekalju2") ? 0u : 0x00000A00u) ^ (Env.Hide("t17torn") ? 0u : 0x01700000u) ^ (Env.Hide("kaljulai2") ? 0u : 0x00045000u) ^ (Env.Hide("trepialus") ? 0u : 0x00A1A500u) ^ (Env.Hide("seinharv") ? 0u : 0x0000005Au) ^ (Env.Hide("kaisygav") ? 0u : 0x00000036u) ^ (Env.Hide("trepialus2") ? 0u : 0x00A20000u) ^ (Env.Hide("kaljuloige") ? 0u : 0x0253000Bu) ^ (Env.Hide("kaljuloigeviil") ? 0u : 0x00570D00u) ^ (Env.Hide("kaljuotsmade") ? 0u : 0x0057DE00u) ^ (Env.Hide("alusmuur") ? 0u : 0x00A1D000u) ^ (Env.Hide("aarismadal") ? 0u : 0x00AA0500u) ^ (Env.Hide("kaljulaijalam") ? 0u : 0x0A1A0000u) ^ (Env.Hide("alussein") ? 0u : 0x00A15E00u) ^ (Env.Hide("ummikmade") ? 0u : 0x0000BB50u) ^ (Env.Hide("alusyle") ? 0u : 0x0A150000u) ^ (Env.On("kaljulaiserv") ? 0x5E2F0000u : 0u) ^ (Env.Hide("kaljulaiaste") ? 0u : 0x0A57E000u) ^ (Env.Hide("kaikaaris") ? 0u : 0x00CA1500u) ^ (Env.Hide("t5kai") ? 0x05CA0000u : 0u) ^ (Env.Hide("kaljulaiaste2") ? 0x0A57E200u : 0u) ^ (Env.Hide("kaljuloigev") ? 0x0C10E000u : 0u) ^ (Env.Hide("astmedsild") ? 0x05510000u : 0u) ^ (Env.Hide("t5sild") ? 0x05510D00u : 0u) ^ (Env.Hide("y118aste") ? 0x01180000u : 0u) ^ (Env.On("kaljulaiaste3") ? 0u : 0x0A57E300u) ^ (Env.Hide("seinalus") ? 0x5E1A0000u : 0u) ^ (Env.Hide("vaateplats") ? 0x0A7E0000u : 0u) ^ (Env.Hide("vaateplatsid") ? 0x0A7E1000u : 0u) ^ (Env.Hide("tlelav") ? TlHash() : 0u) ^ (Env.Hide("t38rada") ? 0x38000000u : 0u) ^ (Env.Hide("astekivi") ? 0x0A5E0000u : 0u) ^ (Env.On("t5sildaste") ? 0x05A50000u : 0u) ^ (Env.On("trepimall") ? 0x59A20000u : 0u) ^ 0xCu; // ilu 58: 0xA → 0xB (T38 ots vaateplatsidest välja, trepiparandused.json räsi) // ilu 57zz3: 0x9 → 0xA (vaateplatsid, T5 astmed, seinalus otsast 2,5 m) // ilu 57zz: 0x8 → 0x9 (seinalus otstes ära, aste3 proov, vabad astmed) // ilu 57zy: 0x7 → 0x8 (vabad astmed, seinalus, kaljulaiaste3) // ilu 57zx: 0x6 → 0x7 // ilu 57zw: 0x5 → 0x6 (OTS_KASI T5/T34) // ilu 57zu: 0x4 → 0x5 (OTS_KASI T13 alus / T34 ots muutus) // ilu 56w: lossi keerdtrepp (kaljumüür lõigatud, uus kaldtee)
            // // ilu 56r: otsad ilma harjareeglita; ilu 56q: hari/käsipuu ei ole kõnnitee; ilu 56p: tüve raadius + keha; ilu 56m: otsad vana servareegliga; ilu 56l: T33 plaat alla, servaots; ilu 56k: puud trepilt ära, pragu; ilu 56j: kanalipeenar, tüvi ainult tegelikul kohal; ilu 56i: kanali vesi madalamale, trepi ette taimi ei pane; ilu 56g: vaht veekontrollis; ilu 56d: taim kanali põhjas; ilu 56b: vee kolmnurgad enne staatilist pakkimist; ilu 56: kanalivesi (ehitise U_oja) taimede ja otste kontrollis; ilu 55f: kivisild üle kanali otsa ees (OtsKanal) // koodi versioon: ääris/otsad/kaljulai algoritmi muutus → tõsta (robot küpsetab uuesti)
        }
        bool BkUse(string nm)
        {
            BkMesh b; if (bkC == null || !bkC.TryGetValue(nm, out b)) return false;
            StoneGO(nm, b); bkRec[nm] = b; Debug.Log("[K] " + nm + ": küpsetatud (" + b.v.Length + " tippu)");
            if (nm == "trepiotsad") foreach (var l in b.log) { otsLog.Add(l); Debug.Log("[K] trepiots " + l); }
            if (nm == "vaateplatsid") foreach (var l in b.log) { Debug.Log("[K] vaateplats " + l); int ci = l.IndexOf(": ala "); if (ci > 0) vpOk.Add(l.Substring(0, ci)); }
            return true;
        }
        void StoneGO(string nm, BkMesh b)
        {
            if (b.v.Length == 0 || b.t.Length == 0) return;
            var m = new Mesh { name = nm, indexFormat = IndexFormat.UInt32 }; m.vertices = b.v; m.normals = b.n; m.uv = b.uv; m.SetTriangles(b.t, 0); m.RecalculateBounds(); m.RecalculateTangents();
            var go = new GameObject(nm); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = (nm == "trepisein" || nm == "otsakalju" || nm == "vaateplatsid" || nm == "trepialus" || nm == "kaljuloige" || nm == "kaljukaik" || nm == "ribakate") && RockMat() != null ? RockMat() : stairStone != null ? stairStone : cobble; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true; // ilu 57y: kaljusein = mäe kivi
            if (nm == "trepialus" && Env.On("trepialusdbg")) { var dm = Mats.Emit(Texture2D.whiteTexture, Color.magenta, Color.magenta); if (dm.HasProperty("_Cull")) dm.SetFloat("_Cull", 0); mr.sharedMaterial = dm; Debug.Log("[K] trepialus: silumisvärv magenta, kahepoolne (" + m.vertexCount + " tippu, kast " + m.bounds.center.ToString("F0") + " ± " + m.bounds.extents.ToString("F0") + ")"); } // 57zm
            if (nm != "trepialus" && nm != "ribakate") go.AddComponent<MeshCollider>().sharedMesh = m; // 57zk: trepialus ainult pilt
            if (nm == "kasipuud" && !Env.Hide("aarisaed"))
            {   // ilu 57t (O-249): ääris 0,75 m on madal (vaade alla), aga hüpe (1,15 m) viis üle → nähtamatu tõke: sama ääris + koopia 1,2 m kõrgemal (kokku astmest ~1,95 m), kiht 9 – ainult hüppes (Klotsu.Fence), kaamera ja kõnd ei näe
                var sw = System.Diagnostics.Stopwatch.StartNew();
                // ilu 57x: robot – T15/T39 lendas üle (madal ääris → koopia +1,2 jäi hüppest madalamaks) → koopiad iga 0,6 m tagant kuni +2,4 (lipp aedkorgem)
                var ofs = Env.Hide("aedkorgem") ? new[] { 0f, 1.2f } : new[] { 0f, .6f, 1.2f, 1.8f, 2.4f };
                int nv = b.v.Length, nt = b.t.Length; var fv = new Vector3[nv * ofs.Length]; var ft = new int[nt * ofs.Length];
                for (int o = 0; o < ofs.Length; o++)
                {
                    for (int i = 0; i < nv; i++) fv[o * nv + i] = b.v[i] + Vector3.up * ofs[o];
                    for (int i = 0; i < nt; i++) ft[o * nt + i] = b.t[i] + o * nv;
                }
                var fm = new Mesh { name = "aarisaed", indexFormat = IndexFormat.UInt32 }; fm.vertices = fv; fm.SetTriangles(ft, 0); fm.RecalculateBounds();
                var fg = new GameObject("aarisaed") { layer = FenceLayer }; fg.transform.SetParent(transform, false);
                const MeshColliderCookingOptions co = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase;
                if (Env.Hide("aedtaust")) { var mc = fg.AddComponent<MeshCollider>(); mc.cookingOptions = co; mc.sharedMesh = fm; FenceReady = true; }
                else
                {   // ilu 57x: laadimine +1,4 s (robot 57t) → tõkke põrkekeha küpsetatakse taustalõimes, lisatakse valmis kujul (tõke on vaja alles hüppes)
                    int id = fm.GetInstanceID(); var task = System.Threading.Tasks.Task.Run(() => Physics.BakeMesh(id, false, co));
                    StartCoroutine(FenceAdd(task, fg, fm, co));
                }
                Debug.Log("[K] aarisaed: " + (ft.Length / 3) + " kolmnurka, kihte " + ofs.Length + ", põhilõimes " + sw.ElapsedMilliseconds + " ms");
            }
            Physics.SyncTransforms();
        }
        public bool FenceReady;
        Material rockMat; bool rockMatT;
        /// ilu 57za: trepiseina materjal = kaljumüüri (muur*) enda kaljutekstuur; puudub → mäe kivi
        Material RockMat()
        {
            if (rockMatT) return rockMat; rockMatT = true;
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("muur") && r.sharedMaterial != null && r.sharedMaterial.name.ToLowerInvariant().Contains("kalju")) { rockMat = r.sharedMaterial; break; }
            if (rockMat == null) rockMat = hillRock != null ? hillRock : rockDark;
            Debug.Log("[K] trepisein materjal " + (rockMat != null ? rockMat.name : "-")); return rockMat;
        }
        System.Collections.IEnumerator FenceAdd(System.Threading.Tasks.Task t, GameObject g, Mesh m, MeshColliderCookingOptions co)
        {
            float t0 = Time.realtimeSinceStartup; while (!t.IsCompleted) yield return null;
            var mc = g.AddComponent<MeshCollider>(); mc.cookingOptions = co; mc.sharedMesh = m; FenceReady = true;
            Debug.Log("[K] aarisaed: taustal valmis " + ((Time.realtimeSinceStartup - t0) * 1000).ToString("F0") + " ms" + (t.IsFaulted ? " (VIGA " + t.Exception.InnerException.Message + ")" : ""));
        }
        /// ilu 57t (O-249): hüppes (õhus) horisontaalne samm a → b läbib trepiäärise tõket (kapsel jalgadest 0,35 … 1,3 m)
        public bool Fence(Vector3 a, Vector3 b)
        {
            var d = b - a; d.y = 0; float L = d.magnitude; if (L < 1e-4f) return false;
            const int FM = 1 << FenceLayer; // väike raadius: äärise vastas seistes algus ei kattu (kattuvat CapsuleCast ei näe) + sihtkoht ise
            return Physics.CapsuleCast(a + Vector3.up * .35f, a + Vector3.up * 1.3f, .1f, d / L, L + .12f, FM, QueryTriggerInteraction.Ignore) || Physics.CheckCapsule(b + Vector3.up * .35f, b + Vector3.up * 1.3f, .1f, FM, QueryTriggerInteraction.Ignore);
        }
        Dictionary<string, BkMesh> BkLoad()
        {
            if (Env.Hide("aariskupsetus") || Capture.Seq() == "labikaik") return null;
            var ta = Resources.Load<TextAsset>(RES + "aaris_kupsetus"); if (ta == null) return null;
            try
            {
                using (var br = new System.IO.BinaryReader(new System.IO.MemoryStream(ta.bytes)))
                {
                    if (br.ReadInt32() != 0x4B415235 || br.ReadUInt32() != BkHash()) { Debug.Log("[K] aaris_kupsetus.bytes vananenud → ääris ja otsad arvutatakse"); return null; }
                    int nm = br.ReadInt32(); var d = new Dictionary<string, BkMesh>();
                    for (int k = 0; k < nm; k++)
                    {
                        var b = new BkMesh(); string key = br.ReadString(); int nv = br.ReadInt32(); b.v = new Vector3[nv]; b.n = new Vector3[nv]; b.uv = new Vector2[nv];
                        for (int i = 0; i < nv; i++) { b.v[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()); b.n[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()); b.uv[i] = new Vector2(br.ReadSingle(), br.ReadSingle()); }
                        int nt = br.ReadInt32(); b.t = new int[nt]; for (int i = 0; i < nt; i++) b.t[i] = br.ReadInt32();
                        int nl = br.ReadInt32(); b.log = new string[nl]; for (int i = 0; i < nl; i++) b.log[i] = br.ReadString();
                        d[key] = b;
                    }
                    return d;
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[K] aaris_kupsetus.bytes ei loe: " + e.Message); return null; }
        }
        public byte[] BkCacheBytes()
        {
            if (bkRec.Count == 0) return null; var ms = new System.IO.MemoryStream();
            using (var bw = new System.IO.BinaryWriter(ms))
            {
                bw.Write(0x4B415235); bw.Write(BkHash()); bw.Write(bkRec.Count);
                foreach (var kv in bkRec)
                {
                    var b = kv.Value; bw.Write(kv.Key); bw.Write(b.v.Length);
                    for (int i = 0; i < b.v.Length; i++) { bw.Write(b.v[i].x); bw.Write(b.v[i].y); bw.Write(b.v[i].z); bw.Write(b.n[i].x); bw.Write(b.n[i].y); bw.Write(b.n[i].z); bw.Write(b.uv[i].x); bw.Write(b.uv[i].y); }
                    bw.Write(b.t.Length); foreach (var x in b.t) bw.Write(x);
                    bw.Write(b.log.Length); foreach (var l in b.log) bw.Write(l);
                }
            }
            return ms.ToArray();
        }
        /// O-245: trepi vaba laius (keskjoonest 0,5 ja 1,1 m kõrgusel kiir mõlemale poole, esimene mitte-trepi takistus; max 1,6 m pool) – iga trepi kitsaim lõik + mis piirab
        void TrepiLaius()
        {
            var tt = Resources.Load<TextAsset>(RES + "trepid"); if (tt == null) return; int nW = 0, nT = 0;
            foreach (var o in Json.L(Json.Parse(tt.text), "trepid"))
            {
                var f = Json.Fa(o, "w"); int ti = Json.I(o, "i"); var w = new Vector3[f.Length / 3]; for (int j = 0; j < w.Length; j++) w[j] = new Vector3(f[3 * j], f[3 * j + 1], f[3 * j + 2]);
                float mn = 1e9f; string why = "-"; var all = new List<float>(); Vector3 mnP = Vector3.zero; int mnI = -1;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var d = w[i + 1] - w[i]; float L = new Vector2(d.x, d.z).magnitude; if (L < .3f) continue; var u = new Vector3(d.x, 0, d.z) / L; var sd = new Vector3(-u.z, 0, u.x);
                    foreach (float fr in new[] { .3f, .7f })
                    {
                        var c = Vector3.Lerp(w[i], w[i + 1], fr); float tot = 0; string wn = "";
                        for (int sg = -1; sg <= 1; sg += 2)
                        {
                            float dm = 1.6f; string n = "serv"; RaycastHit h;
                            foreach (float hy in new[] { .5f, 1.1f })
                                if (Physics.Raycast(c + Vector3.up * hy, sd * sg, out h, 1.6f, NoTerrain, QueryTriggerInteraction.Ignore) && !h.collider.name.StartsWith("trepid") && h.distance < dm) { dm = h.distance; n = h.collider.name; }
                            if (n == "serv") { float e = 0; for (float x = .3f; x <= 1.6f; x += .1f) { RaycastHit g; var q = c + sd * (sg * x) + Vector3.up * 1.2f; if (!Physics.Raycast(q, Vector3.down, out g, 2.4f, NoTerrain, QueryTriggerInteraction.Ignore) || Mathf.Abs(g.point.y - c.y) > .6f) break; e = x; } dm = e; } // ilu 44e: astme pind kõrguse järgi (ka mitte-„trepid“ võrgud: T28–T34, T39)
                            tot += dm; if (wn.Length > 0) wn += " / "; wn += n.Length > 28 ? n.Substring(0, 28) : n;
                        }
                        all.Add(tot); if (tot < mn) { mn = tot; why = wn; mnP = c; mnI = i; }
                    }
                }
                if (mn > 1e8f) continue; nT++; all.Sort();
                if (mn < 1.2f && !Env.Hide("laiusmiks"))
                {   // ilu 57zx (robot 57zw: T30 0,40 „kasipuud / serv“): kitsaima koha sisu – kas keskpunkt on põrkekeha sees, mis on külgedel ja all
                    var dd = w[mnI + 1] - w[mnI]; var uu = new Vector3(dd.x, 0, dd.z).normalized; var sdd = new Vector3(-uu.z, 0, uu.x); var sbm = new System.Text.StringBuilder("[K] trepi laius T" + ti + " kitsaim miks @ " + mnP.ToString("F2") + ":");
                    foreach (var cl in Physics.OverlapSphere(mnP + Vector3.up * .5f, .05f, NoTerrain, QueryTriggerInteraction.Ignore)) sbm.Append(" sees ").Append(cl.name).Append(';');
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        sbm.Append(sg < 0 ? " | V:" : " | P:");
                        foreach (float hy in new[] { .5f, 1.1f }) foreach (var hh in Physics.RaycastAll(mnP + Vector3.up * hy, sdd * sg, 1.6f, NoTerrain, QueryTriggerInteraction.Ignore)) sbm.Append(" k").Append(hy.ToString("0.0")).Append(' ').Append(hh.collider.name).Append(' ').Append(hh.distance.ToString("0.00")).Append(';');
                        foreach (float x in new[] { .3f, .6f, .9f, 1.2f }) { RaycastHit g; var q = mnP + sdd * (sg * x) + Vector3.up * 1.2f; sbm.Append(" a").Append(x.ToString("0.0")).Append(' ').Append(Physics.Raycast(q, Vector3.down, out g, 2.4f, NoTerrain, QueryTriggerInteraction.Ignore) ? g.collider.name + " " + (g.point.y - mnP.y).ToString("+0.00;-0.00") : "-").Append(';'); }
                    }
                    Debug.Log(sbm.ToString());
                } float med = all[all.Count / 2]; if (med >= 2.15f) nW++; // ilu 44e: trepi laius = mediaan (üks kitsas koht otsas ei määra kogu treppi)
                Debug.Log("[K] trepi vaba laius T" + ti + ": " + med.ToString("0.00") + " m (kitsaim " + mn.ToString("0.00") + " m, piirab " + why + ", lõik " + mnI + "/" + (w.Length - 1) + " @ " + mnP.ToString("F1") + ")");
            }
            Debug.Log("[K] laiad trepid (mediaan ≥ 2,15 m) " + nW + "/" + nT);
        }
        // ---------- ilu 44b (O-244): trepi algus ja lõpp loogiliseks ----------
        // Iga trepi (trepid.json) mõlemas otsas: kas otsast pääseb käidavale pinnale (±0,45 m, mitte teise trepi koridori, mitte vette)?
        // Ei pääse → (A) maa all 0,45–4,5 m: lisaastmed alla kuni maani (kivi täis maani = alus), ees takistus → made + astmed küljele;
        // (B) maa ees 0,45–2,5 m kõrgemal: lisaastmed üles; (C) vesi / sügav / mitte midagi: lähim kuiv käidav koht ≤ 12 m → kivisild (made + teekäik + sambad + ääris);
        // muidu made (1,5 × trepi laius) + alus ja logi „lahtine“. Otsa all tühjus > 0,3 m → kivialus maani. Lipp -kpeida trepiotsad.
        Dictionary<int, Vector3[]> trW;
        public Dictionary<int, Vector3[]> TrepiW()
        {
            if (trW != null) return trW; trW = new Dictionary<int, Vector3[]>(); var tt = Resources.Load<TextAsset>(RES + "trepid"); if (tt == null) return trW;
            foreach (var o in Json.L(Json.Parse(tt.text), "trepid")) { var f = Json.Fa(o, "w"); var w = new Vector3[f.Length / 3]; for (int j = 0; j < w.Length; j++) w[j] = new Vector3(f[3 * j], f[3 * j + 1], f[3 * j + 2]); trW[Json.I(o, "i")] = w; }
            return trW;
        }
        /// q mõne trepi koridoris (keskjoonest < r, kõrgus ±1,5 m)
        /// ilu 56i: trepi otsa ette (1 m otsast väljapoole) ei kasva puid/põõsaid – trepile pääseb
        bool StairFront(Vector3 q, float r)
        {
            foreach (var kv in TrepiW())
            {
                var w = kv.Value; if (w.Length < 2) continue;
                for (int e = 0; e < 2; e++)
                {
                    Vector3 E = e == 0 ? w[0] : w[w.Length - 1], P = e == 0 ? w[1] : w[w.Length - 2]; var u = E - P; u.y = 0; if (u.sqrMagnitude < 1e-4f) continue; u.Normalize();
                    var c = E + u * 1f; float dx = q.x - c.x, dz = q.z - c.z, rr = 1.3f + r;
                    if (Mathf.Abs(q.y - E.y) < 1.5f && dx * dx + dz * dz < rr * rr) return true;
                }
            }
            return false;
        }
        public bool InStair(Vector3 q, float r)
        {
            foreach (var kv in TrepiW())
            {
                var w = kv.Value;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                    var ap = new Vector2(q.x - a.x, q.z - a.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / l2);
                    if (Mathf.Abs(a.y + d.y * f - q.y) < 1.5f && (ap - ab * f).sqrMagnitude < r * r) return true;
                }
            }
            return false;
        }
        /// ilu 55: kõrgeim teise trepi koridori (keskjoonest < 1,35 m) põrand vahemikus y0…y1 punktide pq all; −1e9 = pole
        float StairUnder(int self, Vector3[] pq, float y0, float y1)
        {
            float best = -1e9f;
            foreach (var kv in TrepiW())
            {
                if (kv.Key == self) continue; var w = kv.Value;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                    foreach (var q in pq)
                    {
                        var ap = new Vector2(q.x - a.x, q.z - a.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / l2); float y = a.y + d.y * f;
                        if (y > y0 && y < y1 && y > best && (ap - ab * f).sqrMagnitude < 1.35f * 1.35f) best = y;
                    }
                }
            }
            return best;
        }
        public bool Wet(Vector3 p) { return Area(alad2, p.x, p.z).g > .5f && Ground(new Vector3(p.x, p.y + .5f, p.z)) <= M.GroundY(p) + .15f; }
        public float TreadHalf(Vector3 c, Vector3 sd)
        {
            float best = 1.2f; RaycastHit h;
            for (int sg = -1; sg <= 1; sg += 2) { float e = 0; for (float x = .3f; x <= 1.8f; x += .1f) { var o = c + sd * (sg * x) + Vector3.up * 1.2f; if (!Physics.Raycast(o, Vector3.down, out h, 2.4f, NoTerrain, QueryTriggerInteraction.Ignore) || !h.collider.name.StartsWith("trepid")) break; e = x; } if (e > .5f) best = Mathf.Min(best, e); }
            return best;
        }
        /// otsast käidavale pinnale: lehvik ±120°, 0,5…3 m; tagastab leitud punkti
        bool OtsConn(Vector3 E, Vector3 u, float hw, out Vector3 hitP)
        {
            hitP = E;
            foreach (int ang in new[] { 0, 30, -30, 60, -60, 90, -90, 120, -120 })
                foreach (float d in new[] { .5f, 1f, 1.6f, 2.2f, 3f })
                {
                    var q = E + Quaternion.Euler(0, ang, 0) * u * d; q.y = Ground(new Vector3(q.x, E.y + .5f, q.z));
                    if (Mathf.Abs(q.y - E.y) > .45f || InStair(q, hw + .15f) || !Walk(q)) continue;
                    if (!Env.Hide("otsala") && OtsAla(E, q, hw, 40) < 34) continue; // ilu 46: käidavat pinda ≥ 3 m² (robot: „lahtine/õhus“, kuigi 1 punkt leiti)
                    hitP = q; return true;
                }
            return false;
        }
        /// käidavad 0,3 m ruudud väljaspool trepi koridore (üleujutus punktist s, ≤ 6 m otsast E, kuni max ruutu) – OtsKontrolli lühike variant
        int OtsAla(Vector3 E, Vector3 s, float hw, int max)
        {
            const float G = .3f; var seen = new HashSet<long>(); var q = new Queue<Vector3>(); System.Func<Vector3, long> key = p => (long)Mathf.RoundToInt((p.x - E.x) / G) * 100000 + Mathf.RoundToInt((p.z - E.z) / G);
            q.Enqueue(s); seen.Add(key(s)); int outC = 0;
            while (q.Count > 0 && outC < max && seen.Count < 600)
            {
                var p = q.Dequeue(); if (!InStair(p, hw + .2f)) outC++;
                foreach (var dd in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    var n = p + dd * G; if (new Vector2(n.x - E.x, n.z - E.z).magnitude > 6f) continue; long kk = key(n); if (seen.Contains(kk)) continue;
                    n.y = Ground(new Vector3(n.x, p.y + .6f, n.z)); if (n.y - p.y > .7f || p.y - n.y > 1.3f || !Walk(n)) continue;
                    seen.Add(kk); q.Enqueue(n);
                }
            }
            return outC;
        }
        int otsN, otsStep, otsBr, otsPier, otsLand, otsOpen; public readonly List<string> otsLog = new List<string>();
        void TrepiOtsad()
        {
            bool nr0 = noRidge; noRidge = true; try { TrepiOtsad0(); } finally { noRidge = nr0; }
        }
        void TrepiOtsad0()
        {
            if (BkUse("trepiotsad")) { BkUse("otsakalju"); return; } int log0 = otsLog.Count; kRv.Clear(); kRt.Clear(); kRuv.Clear(); kRn.Clear();
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>();
            foreach (var kv in TrepiW())
                for (int end = 0; end < 2; end++)
                {
                    var w = kv.Value; if (w.Length < 2) continue; otsN++;
                    Vector3 E = end == 0 ? w[0] : w[w.Length - 1], P = end == 0 ? w[1] : w[w.Length - 2]; var u = E - P; u.y = 0; u.Normalize(); var sd = new Vector3(-u.z, 0, u.x);
                    float hw = TreadHalf(E - u * .3f, sd); string nm = "T" + kv.Key + (end == 0 ? " alus" : " ots"), res; Vector3 cp;
                    string rk = null; float[][] kk;
                    bool umm = Env.Hide("ummikmade"); if ((umm && nm == "T10 ots" || Env.Hide("t5kai") && nm == "T5 alus") && OTS_KASI.TryGetValue(nm, out kk)) kk = new[] { kk[0] }; else kk = null; // ilu 57zr: lipp ummikmade väljas → vana T10 ots, T9 alus ja T34 ots
                    if (!Env.Hide("otsadkasi") && (kk != null || OTS_KASI.TryGetValue(nm, out kk)) && !(umm && (nm == "T9 alus" || nm == "T34 ots" || nm == "T13 alus")) && !(nm == "T17 alus" && !Env.Hide("t17torn")) && !((nm == "T29 ots" || nm == "T33 ots") && Env.Hide("kaljuotsmade"))) res = OtsKasi(kk, kv.Key, E, u, v, t, uv, nr); // ilu 57zd (O-251): selle otsa parandus on käsitsi tabelis
                    else if (!Env.Hide("otskanal") && OtsKanal(E, u, hw, v, t, uv, nr, out rk)) res = rk;
                    else if (OtsConn(E, u, hw, out cp)) res = "ühendatud" + (rk != null ? " (" + rk + ")" : "");
                    else res = OtsFix(E, u, sd, hw, v, t, uv, nr);
                    // tühjus otsa all (trepi enda kivi sees alustatud kiir ei taba trepi põhja)
                    var o = E - u * .4f; o.y = E.y - .05f; float yb; float gap = UnderGap(o, out yb);
                    if (gap > .3f && gap < 30f)
                    {
                        float gy = yb - gap - .3f; var c0 = E - u * 1.3f; var c1 = E - u * .05f; float bw = hw * .92f, ya = E.y - .4f - .35f, yc = E.y - .4f;
                        if (!Env.Hide("alusvilt"))
                        {   // ilu 47: ülemise otsa all langeb trepp otsast tagasi kiiremini kui 0,35 m / 1,3 m → alus tuli astmetest läbi (T3/T26/T20: „trepiotsad 0,23 m ees“, maa ees 0,75 m kõrgemal)
                            float hz = new Vector2(E.x - P.x, E.z - P.z).magnitude, sl = hz > .05f ? Mathf.Max(0, (E.y - P.y) / hz) : 0;
                            ya = Mathf.Min(ya, E.y - sl * 1.3f - .45f); yc = Mathf.Min(yc, E.y - sl * .05f - .45f);
                        }
                        float ys = Env.Hide("alusteine") ? -1e9f : StairUnder(kv.Key, new[] { c0 - sd * bw, c0 + sd * bw, c1 + sd * bw, c1 - sd * bw, (c0 + c1) * .5f }, gy - .2f, Mathf.Min(ya, yc));
                        if (ys > -1e8f) { gy = Mathf.Max(gy, ys + 2.6f); res += ", alus lõpeb teise trepi kohal (" + ys.ToString("0.0") + ")"; } // ilu 55: T23 aluse kivisammas seisis T20 astmetel (robot T20 alla: „kaldtee kapsel [trepiotsad]“)
                        if (Mathf.Min(ya, yc) - gy > .3f)
                        {
                            Block(new[] { c0 - sd * bw, c0 + sd * bw, c1 + sd * bw, c1 - sd * bw }, new[] { ya, ya, yc, yc }, yc - gy, v, t, uv, nr);
                            otsPier++; res += ", alus " + gap.ToString("0.0") + " m";
                        }
                    }
                    else if (gap >= 30f) res += ", all tühi " + gap.ToString("0") + " m (kalju)";
                    if (Wet(E + u * .6f)) res += ", VESI";
                    if (nm == "T1 ots" || Env.On("otsnaabrid")) OtsNaabrid(nm, E, u); // ilu 56d: T1 ots – mis on otsa ees (bassein/kanal: võrgud, materjalid, vee kõrgus)
                    otsLog.Add(nm + ": " + res); Debug.Log("[K] trepiots " + nm + ": " + res);
                }
            if (!Env.Hide("vaateplats")) for (int vi = 0; vi < VP_NM.Count; vi++) { string r = VaatePlats(VP_P[vi], v, t, uv, nr); otsLog.Add(VP_NM[vi] + " vaateplats: " + r); Debug.Log("[K] trepiots " + VP_NM[vi] + " vaateplats: " + r); }
            for (int ai = 0; ai < AV_NM.Length; ai++) { if (Env.Hide(AV_LIP[ai]) || ai == 0 && !Env.On("t5sildaste")) continue; string r = Env.Hide("astekivi") ? AsteVaba(AV_P[ai], v, t, uv, nr) : AsteVaba(AV_P[ai], kRv, kRt, kRuv, kRn); otsLog.Add(AV_NM[ai] + ": " + r); Debug.Log("[K] trepiots " + AV_NM[ai] + ": " + r); } // ilu 57zy: vabad astmed (mitte trepi otsas) // ilu 58 (disain 57zz: y118 astmed puidu moodi → O-244 kivi): kaljukivist (otsakalju võrk) // ilu 58d (robot 57zz3: T5 silla ots „pind ei klapi A 20,59 / B 22,55“ – kaldtee serv on 1,96 m kõrgem): vabad astmed T5-le ainult -kluba t5sildaste, ühenduse teeb lahendaja (A*)
            Debug.Log("[K] trepiotsad: " + otsN + " otsa | lisaastmeid " + otsStep + ", sildu " + otsBr + ", made " + otsLand + ", aluseid " + otsPier + ", lahtisi " + otsOpen);
            bkRec["trepiotsad"] = new BkMesh { v = v.ToArray(), n = nr.ToArray(), uv = uv.ToArray(), t = t.ToArray(), log = otsLog.GetRange(log0, otsLog.Count - log0).ToArray() };
            StoneGO("trepiotsad", bkRec["trepiotsad"]);
            if (kRv.Count > 0) { bkRec["otsakalju"] = new BkMesh { v = kRv.ToArray(), n = kRn.ToArray(), uv = kRuv.ToArray(), t = kRt.ToArray(), log = new string[0] }; StoneGO("otsakalju", bkRec["otsakalju"]); } // ilu 57zf: käsitsi mademete kaljualus
        }
        /// o trepi kivi sees: trepi alumine pind (tagaküljed loevad) ja selle all järgmine pind / maa; tagastab vahe
        float UnderGap(Vector3 o, out float yb)
        {
            RaycastHit h; yb = o.y; bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            if (Physics.Raycast(o, Vector3.down, out h, 40f, NoTerrain, QueryTriggerInteraction.Ignore)) yb = h.point.y; Physics.queriesHitBackfaces = bf;
            float g = M.GroundY(o); if (Physics.Raycast(new Vector3(o.x, yb - .02f, o.z), Vector3.down, out h, 40f, NoTerrain, QueryTriggerInteraction.Ignore)) g = Mathf.Max(g, h.point.y);
            return yb - g;
        }
        bool FreeLine(Vector3 a, Vector3 b) { var d = b - a; float l = d.magnitude; return l < .01f || !Physics.Raycast(a, d / l, l, NoTerrain, QueryTriggerInteraction.Ignore); }
        /// astmed punktist S suunas dir: dy < 0 alla kuni maani, dy > 0 üles kuni sihtkõrguseni; true = jõudis käidavale maale
        bool OtsSteps(Vector3 S, Vector3 dir, float hw, float target, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr, bool build)
        {
            const float run = .38f; float dy = target - S.y; int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(dy) / .3f), 1, 16); float rise = dy / n; var sd = new Vector3(-dir.z, 0, dir.x);
            for (float hy = .4f; hy <= 2.01f; hy += .8f) if (!FreeLine(S + Vector3.up * (hy + Mathf.Max(0, dy)), S + dir * (n * run + .5f) + Vector3.up * (hy + Mathf.Max(0, dy)))) return false;
            foreach (float so in new[] { -hw * .9f, hw * .9f }) if (!FreeLine(S + sd * so + Vector3.up * (.4f + Mathf.Max(0, dy)), S + sd * so + dir * (n * run + .3f) + Vector3.up * (.4f + Mathf.Max(0, dy)))) return false;
            int k = 0; float yTop = S.y;
            for (; k < n; k++)
            {
                var c = S + dir * (run * (k + .5f)); float yk = S.y + rise * (k + 1); float gk = Ground(new Vector3(c.x, yk + .3f, c.z));
                if (rise < 0 && gk >= yk - .12f) break; // maa käes
                yTop = yk;
            }
            var endP = S + dir * (run * k + .45f); endP.y = Ground(new Vector3(endP.x, yTop + .5f, endP.z));
            if (Mathf.Abs(endP.y - yTop) > .45f || Wet(endP) || !Walk(endP)) return false;
            if (!build) return true;
            for (int j = 0; j < k; j++)
            {
                var c0 = S + dir * (run * j); var c1 = c0 + dir * run; float yk = S.y + rise * (j + 1); float gmin = Mathf.Min(M.GroundY(c0), M.GroundY(c1));
                RaycastHit h; if (Physics.Raycast(new Vector3((c0.x + c1.x) * .5f, yk - .05f, (c0.z + c1.z) * .5f), Vector3.down, out h, 40f, NoTerrain, QueryTriggerInteraction.Ignore)) gmin = Mathf.Max(gmin, h.point.y);
                Block(new[] { c0 - sd * hw, c0 + sd * hw, c1 + sd * hw, c1 - sd * hw }, new[] { yk, yk, yk, yk }, Mathf.Max(.3f, yk - gmin + .3f), v, t, uv, nr);
            }
            otsStep += k; return true;
        }
        /// made (kiviplaat) punktist E suunas u, sügavus dd, laius 2·hw, kivi täis maani (≤ 30 m) või 0,6 m paksune
        void OtsLanding(Vector3 E, Vector3 u, float hw, float dd, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var sd = new Vector3(-u.z, 0, u.x); var c0 = E - u * .1f; var c1 = E + u * dd; float y = E.y; float g = Mathf.Min(M.GroundY(c0), M.GroundY(c1)); RaycastHit h;
            if (Physics.Raycast((c0 + c1) * .5f + Vector3.up * (y - (c0.y + c1.y) * .5f - .05f), Vector3.down, out h, 40f, NoTerrain, QueryTriggerInteraction.Ignore)) g = Mathf.Max(g, h.point.y);
            float th = y - g < 30f ? y - g + .3f : .6f;
            Block(new[] { c0 - sd * hw, c0 + sd * hw, c1 + sd * hw, c1 - sd * hw }, new[] { y, y, y, y }, Mathf.Max(.3f, th), v, t, uv, nr); otsLand++;
        }
        // ---------- ilu 57ze (O-252, Ott 22.11 „Eemalda väädiotsad, mis ripuvad treppide peale.“) ----------
        /// trepi koridor: keskjoonest < trepi poollaius (1,25) + 0,5 m, astmest −0,3 … +3 m; tagastab trepi nr või −1. Lipp -kpeida vaadiotsad = vana.
        const float VA_R = 1.75f, VA_LO = -.3f, VA_HI = 3f;
        int VaatTrepil(Vector3 q)
        {
            foreach (var kv in TrepiW())
            {
                var w = kv.Value;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                    var ap = new Vector2(q.x - a.x, q.z - a.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / l2); float dy = q.y - (a.y + d.y * f);
                    if (dy > VA_LO && dy < VA_HI && (ap - ab * f).sqrMagnitude < VA_R * VA_R) return kv.Key;
                }
            }
            return -1;
        }
        readonly SortedDictionary<int, Dictionary<string, int>> vaatL = new SortedDictionary<int, Dictionary<string, int>>(); int vaatTri;
        void VaatLog(int tr, string nm, int n = 1)
        {
            Dictionary<string, int> m; if (!vaatL.TryGetValue(tr, out m)) vaatL[tr] = m = new Dictionary<string, int>();
            int c; m.TryGetValue(nm, out c); m[nm] = c + n;
        }
        void VaatKokku()
        {
            var sb = new System.Text.StringBuilder("[K] väädid trepi kohal ära " + vaatTri + " kolmnurka, objekte " + vaatObj + " (");
            bool first = true;
            foreach (var kv in vaatL)
            {
                sb.Append(first ? "" : "; ").Append('T').Append(kv.Key).Append(": "); first = false; bool f2 = true;
                foreach (var e in kv.Value) { sb.Append(f2 ? "" : ", ").Append(e.Key).Append(' ').Append(e.Value); f2 = false; }
            }
            Debug.Log(sb.Append(')').ToString());
        }
        /// luuderohu võrkudest lähevad ära kolmnurgad, mille keskpunkt on trepi koridoris (väädiots ripub trepi kohal); muu luuderohi seinal jääb
        void VaadiOtsad(GameObject go)
        {
            var W = TrepiW(); if (W.Count == 0) return; var sw = System.Diagnostics.Stopwatch.StartNew();
            var segB = new List<KeyValuePair<int, Bounds>>();
            foreach (var kv in W) { var w = kv.Value; for (int i = 0; i + 1 < w.Length; i++) { var b = new Bounds(w[i], Vector3.zero); b.Encapsulate(w[i + 1]); b.min -= new Vector3(VA_R, -VA_LO, VA_R); b.max += new Vector3(VA_R, VA_HI, VA_R); segB.Add(new KeyValuePair<int, Bounds>(kv.Key, b)); } }
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.name.StartsWith("luuderohi")) continue; var ms = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>(); if (ms == null || mr == null || !ms.isReadable) continue;
                bool near = false; foreach (var sb in segB) if (sb.Value.Intersects(mr.bounds)) { near = true; break; }
                if (!near) continue;
                var t = mf.transform; var pv = ms.vertices; var wv = new Vector3[pv.Length]; for (int i = 0; i < pv.Length; i++) wv[i] = t.TransformPoint(pv[i]);
                var subs = new int[ms.subMeshCount][]; int rm = 0; var per = new Dictionary<int, int>();
                for (int sm = 0; sm < ms.subMeshCount; sm++)
                {
                    var tri = ms.GetTriangles(sm); var keep = new List<int>(tri.Length);
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        var c = (wv[tri[i]] + wv[tri[i + 1]] + wv[tri[i + 2]]) / 3f; int tr = VaatTrepil(c);
                        if (tr >= 0) { rm++; int pc; per.TryGetValue(tr, out pc); per[tr] = pc + 1; continue; }
                        keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]);
                    }
                    subs[sm] = keep.ToArray();
                }
                if (rm == 0) continue;
                var m2 = Object.Instantiate(ms); m2.name = ms.name; for (int sm = 0; sm < subs.Length; sm++) m2.SetTriangles(subs[sm], sm); mf.sharedMesh = m2;
                var mc = mf.GetComponent<MeshCollider>(); if (mc != null && mc.sharedMesh == ms) mc.sharedMesh = m2;
                vaatTri += rm; foreach (var e in per) VaatLog(e.Key, mf.name, e.Value);
            }
            Debug.Log("[K] väädid: luuderohu kolmnurki trepi kohal ära " + vaatTri + " (" + sw.ElapsedMilliseconds + " ms)");
        }
        // ---------- ilu 57zd (O-251, Ott 22.11 „14 vigast otsa ükshaaval käsitsi“) ----------
        /// Iga vigane ots oma kirjega (trepi kaupa); ühine otsaalgoritm (OtsFix) jääb kõigile teistele otstele samaks. Lipp -kpeida otsadkasi = vana.
        /// Koordinaadid otsa teljestikus: i = ette (u), j = paremale (sd), y = otsa kõrguse suhtes; pööre (kraadi) keerab suuna u ümber.
        /// [0, i0, i1, j0, j1, y, alus, pööre, äärised] = kivist made: alus 0 = kivi maani (≤ 30 m), > 0 = plaadi paksus; äärised bitid 1 ees, 2 vasak, 4 parem
        /// [1, i0, i1, j0, j1, äärised] = kai vee kohal: pealis max(otsa y, põhi + 0,45)
        /// [2, i, j, pööre, poollaius] = astmed alla maani (0,30 m / 0,38 m, ≤ 16 astet; kõrgus loetakse maast)
        /// [3, L, W, y, nurgad…] = made vabasse kohta (KasiFree), äärised ise (KasiAutoRails); äärised bitid ka 8 = taga
        /// [4, …] = nagu [0], aga ainult siis, kui eelmine [3] vaba kohta ei leidnud (ilu 57zg: varuks 57ze kirje)
        /// ilu 57zy (disain 57zx): vabad astmed kahe pinna vahel, mis ei ole trepi otsas. [ax, ay, az, bx, by, bz, poollaius] – A madalam/kõrgem pind (y = vihje), B teine;
        /// A → B suunas otsitakse astmeserv (maa muutub > 0,1 m), astmed (≤ 0,3 m) serva ette A poolele, igaüks 0,35 m sügav. Lipud AV_LIP.
        static readonly string[] AV_NM = { "T5 silla ots", "y118 vaheaste lõuna", "y118 vaheaste põhi" }, AV_LIP = { "t5sild", "y118aste", "y118aste" };
        static readonly float[][] AV_P = {
            new[] { -70.6f, 20.55f, 21.2f, -70.6f, 21.65f, 22.65f, .5f, 1f }, // robot 57zz: astmed jäid silla kaldtee alla (z 22,6 kohal kaldtee juba 21,65 – Ground +0,83 astmelt) → astmed lõunast otse kaldtee servale (−70,6; 22,65) // robot 57zy: 1 aste jäi väikese sillatüki (21,2) peale → ühtlased astmed kailt otse silla kaldtee pinnale (21,5), [7] = 1: astmeserva ei otsi
            new[] { -20.5f, 118.0f, -36.1f, -20.5f, 118.5f, -35.5f, .6f },  // robot 57zy pealt y 118: 0,5 m kõrgune riba kahe 118,0 ala vahel (1/3 ja 2/3 punktis +0,5) → astmed mõlemalt poolt
            new[] { -20.5f, 118.0f, -34.9f, -20.5f, 118.5f, -35.5f, .6f }
        };
        /// ilu 57zy (disain 57zy: T34 ots = vaateplats kivist rinnatisega nagu T12 ots, maja ei muudeta): platoo [seeme x, y, z, sisenemine x, z, raadius] –
        /// rakud 0,25 m (maa ±0,08 m platoo kõrgusest, ≤ raadius), servas langus > 0,45 m → kivirinnatis 0,9 m (0,3 m paks), sisenemise 1,1 m sees jääb lahti. Lipp vaateplats.
        static readonly List<string> VP_NM = new List<string> { "T34 ots" };
        static readonly float[][] VP_P = { new[] { 4.8f, 77.4f, 12.0f, 6.4f, 11.6f, 5f } };
        string VaatePlats(float[] o, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            const float G = .25f; float Y = Ground(new Vector3(o[0], o[1] + .3f, o[2])); if (Mathf.Abs(Y - o[1]) > .2f) return "platood ei leitud (" + Y.ToString("0.00") + ")";
            var ent = new Vector2(o[3], o[4]); float R = o[5]; var cell = new HashSet<long>(); var q = new Queue<Vector2Int>(); var gy = new Dictionary<long, float>();
            System.Func<int, int, long> key = (i, j) => (long)(i + 1000) * 10000 + (j + 1000);
            System.Func<int, int, float> g = (i, j) => { long k = key(i, j); float r; if (gy.TryGetValue(k, out r)) return r; r = Ground(new Vector3(o[0] + i * G, Y + .3f, o[2] + j * G)); gy[k] = r; return r; };
            q.Enqueue(Vector2Int.zero); cell.Add(key(0, 0));
            while (q.Count > 0 && cell.Count < 2000)
            {
                var c = q.Dequeue();
                foreach (var dd in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                { var n2 = c + dd; long k = key(n2.x, n2.y); if (cell.Contains(k) || n2.magnitude * G > R) continue; if (Mathf.Abs(g(n2.x, n2.y) - Y) <= .08f) { cell.Add(k); q.Enqueue(n2); } }
            }
            int nE = 0, nOpen = 0; float len = 0;
            foreach (long k in cell)
            {
                int i = (int)(k / 10000) - 1000, j = (int)(k % 10000) - 1000; var c = new Vector3(o[0] + i * G, Y, o[2] + j * G);
                foreach (var dd in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                {
                    if (cell.Contains(key(i + dd.x, j + dd.y))) continue; float gn = g(i + dd.x, j + dd.y); if (Y - gn <= .45f) continue; // sein või aste – rinnatist pole vaja
                    var nd = new Vector3(dd.x, 0, dd.y); var em = c + nd * (G * .5f);
                    if ((new Vector2(em.x, em.z) - ent).magnitude < 1.1f) { nOpen++; continue; }
                    var sd = new Vector3(-nd.z, 0, nd.x); var a0 = em - nd * .05f; var a1 = em + nd * .25f; float th = Mathf.Min(3f, .9f + Mathf.Max(0, Y - gn));
                    Block(new[] { a0 - sd * (G * .5f), a0 + sd * (G * .5f), a1 + sd * (G * .5f), a1 - sd * (G * .5f) }, new[] { Y + .9f, Y + .9f, Y + .9f, Y + .9f }, th, v, t, uv, nr); nE++; len += G;
                }
            }
            return "platoo " + (cell.Count * G * G).ToString("0.0") + " m² y " + Y.ToString("0.00") + ", rinnatis " + len.ToString("0.0") + " m (" + nE + " tükki), sisenemine lahti " + (nOpen * G).ToString("0.0") + " m";
        }
        /// ilu 57zz3 (disain 22.11: „väikesed ummikud (< ~40 m²) vaateplatsiks rinnatisega nagu T34“, Ott otsustab, kas treppidega lõpetame): ots „viib: vaateplats“.
        /// Ala otsa ees (E + u·0,6) täidetakse 0,25 m rakkudena (naaber ±0,3 m, ±1,5 m otsa kõrgusest, ≤ 6 m, mitte trepi peale tagasi), servas langus > 0,45 m →
        /// kivirinnatis 0,9 m; trepi otsa 1,2 m sees lahti. Eraldi võrk „vaateplatsid“ (küpsetatakse). Lipp vaateplatsid.
        readonly HashSet<string> vpOk = new HashSet<string>(); // ilu 58c (robot 57zz3: T28o/T30o/T31o/T32o/T37a/T40o „otsa ees pinda pole“ loeti vaateplatsiks): „viib: vaateplats“ ainult kui plats tehti
        static readonly List<string> VP_AUTO = new List<string> { "T2 ots", "T11 ots", "T13 alus", "T13 ots", "T14 alus", "T15 ots", "T17 alus", "T17 ots", "T20 alus", "T20 ots", "T22 ots", "T23 alus", "T23 ots", "T25 alus", "T25 ots", "T26 alus", "T28 ots", "T29 ots", "T30 ots", "T31 ots", "T32 ots", "T33 alus", "T33 ots", "T36 alus", "T36 ots", "T37 alus", "T38 alus", "T39 alus", "T40 ots" };
        void VaatePlatsid()
        {
            if (Env.Hide("tlelav") && BkUse("vaateplatsid")) return; // ilu 58e (disain: json muutis küpsetuse räsi): vaateplatsid sõltuvad parandustest → alati elusalt (~0,2 s)
            var kv = new List<Vector3>(); var kt = new List<int>(); var kuv = new List<Vector2>(); var knr = new List<Vector3>();
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); var lg = new List<string>(); var W = TrepiW(); var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (var nm in VP_AUTO)
            {
                if (TlHas(nm)) { lg.Add(nm + ": trepilahendaja ühendus olemas – vaateplatsi ei tehta"); continue; } // ilu 58 (O-257)
                int k; if (!int.TryParse(nm.Substring(1, nm.IndexOf(' ') - 1), out k)) continue; Vector3[] w; if (!W.TryGetValue(k, out w) || w.Length < 2) continue; bool ots = nm.EndsWith("ots");
                var E = ots ? w[w.Length - 1] : w[0]; var P = ots ? w[w.Length - 2] : w[1]; var u = E - P; u.y = 0; u.Normalize();
                string r = VaateAuto(E, u, v, t, uv, nr); if (r.StartsWith("otsa ees pinda pole") && !Env.Hide("vaatekonsool")) r = VaateKonsool(E, u, kv, kt, kuv, knr) + " (" + r + ")"; lg.Add(nm + ": " + r); if (r.StartsWith("ala ")) vpOk.Add(nm); Debug.Log("[K] vaateplats " + nm + ": " + r);
            }
            Debug.Log("[K] vaateplatsid: " + VP_AUTO.Count + " otsa, " + sw.ElapsedMilliseconds + " ms");
            bkRec["vaateplatsid"] = new BkMesh { v = v.ToArray(), n = nr.ToArray(), uv = uv.ToArray(), t = t.ToArray(), log = lg.ToArray() };
            StoneGO("vaateplatsid", bkRec["vaateplatsid"]);
            if (kv.Count > 0) StoneGO("vaatekonsool", new BkMesh { v = kv.ToArray(), n = knr.ToArray(), uv = kuv.ToArray(), t = kt.ToArray(), log = new string[0] });
        }
        /// ilu 58e (disain tsükkel 2: T28o/T30o/T31o/T32o/T40o „otsa ees pinda pole“ → „ehita plats välja: konsool/rõdu kaljuseinal kivirinnatisega“):
        /// kivirõdu otsa ees 2,8 × 2,6 m otsa kõrgusel, all kaks astmelist kandekivi, rinnatis 0,9 m kolmel küljel (otsa poolt lahti), trepikivi materjal. Lipp vaatekonsool.
        string VaateKonsool(Vector3 E, Vector3 u, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var s = new Vector3(-u.z, 0, u.x); const float hw = 1.4f, D = 2.6f; var A = E - u * .15f; var B = E + u * D; float y = E.y;
            System.Func<Vector3, Vector3, float, float, Vector3[]> q4 = (a, b, l, r) => new[] { a + s * l, a + s * r, b + s * r, b + s * l };
            Block(q4(A, B, -hw, hw), new[] { y, y, y, y }, .5f, v, t, uv, nr);
            foreach (float sd in new[] { -hw + .25f, hw - .55f })
            {
                Block(q4(E, E + u * 1.1f, sd, sd + .3f), new[] { y - .5f, y - .5f, y - .5f, y - .5f }, 1.6f, v, t, uv, nr);
                Block(q4(E + u * 1.1f, E + u * 1.9f, sd, sd + .3f), new[] { y - .5f, y - .5f, y - .5f, y - .5f }, .8f, v, t, uv, nr);
            }
            int nR = 0; var C = E + u * .6f;
            foreach (float sg in new[] { -1f, 1f }) { var m = (C + B) * .5f + s * sg * (hw + .4f); if (y - Ground(new Vector3(m.x, y + .3f, m.z)) <= .45f) continue; Block(q4(C, B, sg > 0 ? hw - .25f : -hw, sg > 0 ? hw : -hw + .25f), new[] { y + .9f, y + .9f, y + .9f, y + .9f }, .95f, v, t, uv, nr); nR++; }
            var mf = B + u * .4f; if (y - Ground(new Vector3(mf.x, y + .3f, mf.z)) > .45f) { Block(q4(B - u * .25f, B, -hw, hw), new[] { y + .9f, y + .9f, y + .9f, y + .9f }, .95f, v, t, uv, nr); nR++; }
            return "ala " + (2 * hw * D).ToString("0.0") + " m², konsool kaljuseinal, rinnatis " + nR + " külge";
        }
        string VaateAuto(Vector3 E, Vector3 u, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            const float G = .25f, R = 6f; var s0 = E + u * .6f; float Y0 = Ground(new Vector3(s0.x, E.y + .5f, s0.z));
            if (Mathf.Abs(Y0 - E.y) > .6f) { s0 = E + u * .3f; Y0 = Ground(new Vector3(s0.x, E.y + .5f, s0.z)); }
            if (Mathf.Abs(Y0 - E.y) > .6f) return "otsa ees pinda pole (" + (Y0 - E.y).ToString("+0.0;-0.0") + ")";
            var hgt = new Dictionary<long, float>(); var q = new Queue<Vector2Int>(); System.Func<int, int, long> key = (i, j) => (long)(i + 1000) * 10000 + (j + 1000);
            System.Func<int, int, Vector3> pos = (i, j) => new Vector3(s0.x + i * G, 0, s0.z + j * G);
            var D4 = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            hgt[key(0, 0)] = Y0; q.Enqueue(Vector2Int.zero);
            while (q.Count > 0 && hgt.Count < 700)
            {
                var c = q.Dequeue(); float hc = hgt[key(c.x, c.y)];
                foreach (var dd in D4)
                {
                    var n2 = c + dd; long kk = key(n2.x, n2.y); if (hgt.ContainsKey(kk)) continue; var p = pos(n2.x, n2.y); var rel = p - new Vector3(E.x, 0, E.z);
                    if (rel.magnitude > R || Vector3.Dot(rel, u) < -.1f) continue;
                    float g = Ground(new Vector3(p.x, hc + .5f, p.z)); if (Mathf.Abs(g - hc) > .3f || Mathf.Abs(g - E.y) > 1.5f) continue;
                    hgt[kk] = g; q.Enqueue(n2);
                }
            }
            int nE = 0; float len = 0, lenOpen = 0;
            foreach (var kv in hgt)
            {
                int i = (int)(kv.Key / 10000) - 1000, j = (int)(kv.Key % 10000) - 1000; float h = kv.Value; var c = pos(i, j); c.y = h;
                foreach (var dd in D4)
                {
                    if (hgt.ContainsKey(key(i + dd.x, j + dd.y))) continue; var np = pos(i + dd.x, j + dd.y); float gn = Ground(new Vector3(np.x, h + .5f, np.z)); if (h - gn <= .45f) continue;
                    var nd = new Vector3(dd.x, 0, dd.y); var em = c + nd * (G * .5f);
                    if (new Vector2(em.x - E.x, em.z - E.z).magnitude < 1.2f) { lenOpen += G; continue; }
                    var sd = new Vector3(-nd.z, 0, nd.x); var a0 = em - nd * .05f; var a1 = em + nd * .25f; float th = Mathf.Min(3f, .9f + Mathf.Max(0, h - gn));
                    Block(new[] { a0 - sd * (G * .5f), a0 + sd * (G * .5f), a1 + sd * (G * .5f), a1 - sd * (G * .5f) }, new[] { h + .9f, h + .9f, h + .9f, h + .9f }, th, v, t, uv, nr); nE++; len += G;
                }
            }
            return "ala " + (hgt.Count * G * G).ToString("0.0") + " m², rinnatis " + len.ToString("0.0") + " m (" + nE + "), otsa juures lahti " + lenOpen.ToString("0.0") + " m";
        }
        string AsteVaba(float[] o, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var A = new Vector3(o[0], o[1], o[2]); var B = new Vector3(o[3], o[4], o[5]); float hw = o[6];
            float yA = Ground(new Vector3(A.x, A.y + .3f, A.z)), yB = Ground(new Vector3(B.x, B.y + .3f, B.z));
            if (Mathf.Abs(yA - A.y) > .5f || Mathf.Abs(yB - B.y) > .5f) return "pind ei klapi (A " + yA.ToString("0.00") + " / B " + yB.ToString("0.00") + ") – ei tee";
            if (yA > yB) { var tq = A; A = B; B = tq; float ty = yA; yA = yB; yB = ty; }
            float H = yB - yA; if (H < .2f) return "vahe " + H.ToString("0.00") + " m – pole vaja"; if (H > 1.6f) return "vahe " + H.ToString("0.00") + " m – liiga suur";
            var d = B - A; d.y = 0; float L = d.magnitude; d /= L; var s = new Vector3(-d.z, 0, d.x);
            float xr = float.NaN; string rn = ""; RaycastHit h;
            for (float x = .05f; x <= L + .01f; x += .05f) { var p = A + d * x; float g = Ground(new Vector3(p.x, yA + .3f, p.z)); if (g - yA > .1f) { xr = x; if (Physics.Raycast(new Vector3(p.x, yA + 1.2f, p.z), Vector3.down, out h, 1.4f, NoTerrain, QueryTriggerInteraction.Ignore)) rn = h.collider.name; break; } }
            bool even = o.Length > 7 && o[7] > 0; if (even) { xr = L; rn = "ühtlased"; } // ilu 57zz: ühtlased astmed A → B
            if (float.IsNaN(xr)) return "astmeserva ei leitud (" + L.ToString("0.0") + " m)";
            int n = Mathf.CeilToInt(H / .3f); float dh = H / n;
            for (int q = 0; q < n - 1; q++)
            {
                var c0 = even ? A + d * (L * q / n) : A + d * (xr - .35f * (n - 1 - q)); var c1 = even ? A + d * (L * (q + 1) / n + .05f) : A + d * (xr + .05f); float top = yA + dh * (q + 1);
                float g = Mathf.Min(Mathf.Min(M.GroundY(c0 - s * hw), M.GroundY(c0 + s * hw)), Mathf.Min(M.GroundY(c1 - s * hw), M.GroundY(c1 + s * hw)));
                if (Physics.Raycast(new Vector3(c0.x, top - .05f, c0.z), Vector3.down, out h, 3f, NoTerrain, QueryTriggerInteraction.Ignore)) g = Mathf.Max(g, h.point.y);
                Block(new[] { c0 - s * hw, c0 + s * hw, c1 + s * hw, c1 - s * hw }, new[] { top, top, top, top }, Mathf.Max(.25f, top - g + .3f), v, t, uv, nr);
            }
            otsStep += n - 1;
            return "astmed " + (n - 1) + " × " + dh.ToString("0.00") + " m (" + yA.ToString("0.00") + " → " + yB.ToString("0.00") + "), serv " + xr.ToString("0.00") + " m A-st" + (rn.Length > 0 ? " [" + rn + "]" : "") + " @ " + (A + d * xr).ToString("F1");
        }
        static readonly Dictionary<string, float[][]> OTS_KASI = new Dictionary<string, float[][]>
        {
            // trepp → [kirjed]; kõik mõõdud meetrites otsa teljestikus (i ette, j paremale)
            { "T2 ots", new[] { new[] { 0f, 0f, 2.2f, -2.8f, 2.2f, 0f, 1f, 0f, 0f }, new[] { 0f, -3.2f, 0f, -2.8f, -1.35f, 0f, 1f, 0f, 0f } } },   // torni sees: põrand augu kohale (tornisein ümber)
            { "T5 alus", new[] { new[] { 0f, -.1f, 4f, -1.3f, 1.3f, 0f, 0f, 0f, 4f }, new[] { 0f, 3f, 4f, -1.9f, -1.3f, -.16f, .3f, 0f, 0f } } }, // ilu 57zw (robot 57zv: made → kai 20,6 katkes): mademe idaserva ette poolaste 20,76 kaljulõike (labikaik T5-kai) suhu; lipp t5kai                                                     // järve kaldal: kivimade kalda kõrval, paremal ääris
            { "T10 alus", new[] { new[] { 0f, -.1f, 1f, -1.1f, 1.1f, 0f, 0f, 0f, 0f }, new[] { 2f, 1f, 0f, 0f, 1f } } },                     // 2,3 m õhus: made + astmed alla maani
            { "T10 ots", new[] { new[] { 0f, -.1f, 4f, -2.3f, 1.3f, 0f, 0f, 0f, 3f }, new[] { 0f, -1.6f, .3f, 1.15f, 2.2f, .1f, .3f, 0f, 0f } } }, // ilu 57zr (robot 57zq: UMMIK 12 m² – ees torn Cylinder.001, linna põrand +0,2 vasakul 1,5 m, vahel auk): kitsas made trepi vasakult küljelt linna põrandale (lipp ummikmade)
            { "T13 alus", new[] { new[] { 0f, -1.3f, .2f, -2.4f, -1f, -.03f, .3f, 0f, 0f } } },                                             // ilu 57zu (kaart 57zt: alusest põhja 0,5–1 m auk, taga linna põrand ±0): plaat augu kohale (lipp ummikmade)
            { "T9 alus", new[] { new[] { 0f, -1.2f, .4f, -2.4f, -.6f, -.1f, 0f, 0f, 0f } } },                                               // ilu 57zr (robot 57zq: UMMIK 0 m² – ees 5–10 m langus, paremal 1,5 m platoo +30,0): made trepi paremale küljele platoole (lipp ummikmade)
            { "T34 ots", new[] { new[] { 5f, 0f, 0f, .6f, -36f } } },                                                                                 // ilu 57zr (robot 57zq: UMMIK 8 m² – ees kaljuruumi põrand +1,35 m): astmed üles põrandale (lipp ummikmade)                                                    // made ees ja vasakul, ääris ees + vasakul
            { "T13 ots", new[] { new[] { 3f, 2.5f, 2.2f, 0f, 0f, -30f, 30f, -60f, 60f, -90f, 90f, -120f, 120f }, new[] { 4f, -.1f, 2.5f, -1.3f, 1.3f, 0f, 0f, 0f, 3f } } },                           // T17 all: vaba koha otsing (ilu 57zf), kast 3,5 × 3 m
            { "T14 alus", new[] { new[] { 0f, -.1f, 7.8f, -1.1f, 1.1f, .25f, .35f, 0f, 0f } } },                                               // ilu 57zh: alus jätkub 7,3 m läbikäiguna maja sees (müürikäik −0,2, põrand puudus/lõigatud) → plaatpõrand läbikäigu kõrgusel (+0,25 = vooderdise alumine serv)
            { "T17 alus", new[] { new[] { 3f, 2.5f, 2.2f, 0f, 0f, -30f, 30f, -60f, 60f, -90f, 90f, -120f, 120f }, new[] { 4f, -.1f, 3f, -1.3f, 1.3f, 0f, .6f, 0f, 7f } } },                          // maja seina ees, T13 kohal: vaba koha otsing, õhuke plaat
            { "T17 ots", new[] { new[] { 0f, -.1f, 2.5f, -2.3f, 1.3f, 0f, 0f, 0f, 3f } } },                                                  // made ees ja vasakul, ääris ees + vasakul
            { "T20 alus", new[] { new[] { 0f, -.1f, 3f, -1f, 1f, 0f, 0f, 0f, 0f } } },                                                       // läbikäigu suu: pikem made
            { "T23 alus", new[] { new[] { 3f, 2.5f, 2.2f, 0f, 0f, -30f, 30f, -60f, 60f, -90f, 90f, -120f, 120f }, new[] { 4f, -.1f, 3.5f, -1.3f, 1.3f, 0f, 0f, 0f, 0f } } },                          // maja seina ees: vaba koha otsing
            { "T26 alus", new[] { new[] { 0f, -.1f, 3.5f, -3.3f, 1.3f, 0f, 0f, 0f, 2f } } },                                                 // made ees ja vasakul, ääris vasakul
            { "T29 ots", new[] { new[] { 0f, -.1f, 2.1f, -1.3f, 1.3f, .2f, .3f, 0f, 0f } } },                                                   // ilu 57zm2 (robot 57zm: „lahtine 2,6, õhus 5,1“): ülemise astme ja ruumi põranda (+0,4, 1,4–1,8 m ees) vahel auk → plaat +0,2
            { "T33 ots", new[] { new[] { 0f, -.1f, 2.3f, -1.3f, 1.3f, .2f, .3f, 0f, 0f } } },                                                   // sama: põrand +0,4 alles 1,8–2,2 m ees
            { "T36 alus", new[] { new[] { 1f, -.1f, 2.8f, -1.4f, 1.4f, 7f } } },                                                             // vees: kivikai, ääris kolmel küljel
            { "T38 alus", new[] { new[] { 1f, -.1f, 2f, -1.4f, 1.4f, 6f } } },                                                               // vee ääres: kivikai kaldani, ääris külgedel
            { "T38 ots", new[] { new[] { 0f, -.1f, .8f, -1.4f, .9f, 0f, 0f, 0f, 4f }, new[] { 0f, -.1f, 1.3f, -7.5f, -1.4f, 0f, 0f, 0f, 10f } } }, // ilu 57zh: ees 45–50° nõlv 6,5 m (hari +6,6, taga sadamaväli +2,9) → trepi ette made + vaaterõdu vasakule mööda kallast (äär vasak + järve pool)
        };
        public static bool OtsKasiTabelis(string nm) { return OTS_KASI.ContainsKey(nm); }
        readonly List<Vector3> kRv = new List<Vector3>(), kRn = new List<Vector3>(); readonly List<int> kRt = new List<int>(); readonly List<Vector2> kRuv = new List<Vector2>();
        /// alus maani: maa/esimene pind all; kui all on teine trepp (koridor 1,8 m), siis õhuke plaat (ilu 57zf: T14 aluse sammas seisis T11 astmetel → T11 kinni)
        float KasiBase(Vector3[] c, float y, int self, out bool overStair)
        {
            float g = 1e9f; overStair = false; var pts = new[] { c[0], c[1], c[2], c[3], (c[0] + c[2]) * .5f };
            foreach (var p in pts)
            {
                float gp = M.GroundY(p); RaycastHit h;
                if (Physics.Raycast(new Vector3(p.x, y - .05f, p.z), Vector3.down, out h, 40f, NoTerrain, QueryTriggerInteraction.Ignore)) { gp = Mathf.Max(gp, h.point.y); int who; if (h.point.y < y - 1f && StairDy(h.point, 1.8f, self, out who) < 1.5f) overStair = true; }
                g = Mathf.Min(g, gp);
            }
            return g;
        }
        /// made: kiviplaatidest pealis (0,6 m plaadid, vuugid, väike kõrguse kõikumine), ümber kivikant (eraldi kivid, vuugid, ±2 cm), all kaljumügar (kaljumüüri materjal);
        /// teise trepi kohal (overSt) ainult õhuke plaat (põhi y − 0,5 → all oleva trepi kõrgus jääb vabaks)
        /// ilu 57zg: kalju näod olid sissepoole (RockWall: md = suund seina sisse, näod −md poole) → väljast ei paistnud, külg nägi välja nagu kast
        void KasiMade(Vector3[] c, Vector3 d, Vector3 s, float y, float th, bool rock, bool overSt, int self, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var o = c[0]; float L = Vector3.Dot(c[3] - c[0], d), Wd = Vector3.Dot(c[1] - c[0], s); // c: (i0,j0) (i0,j1) (i1,j1) (i1,j0)
            System.Func<float, float, Vector3> P = (a, b) => o + d * a + s * b;
            System.Func<Vector3, int, float> hj = (q, sd) => U.Hash(Mathf.RoundToInt(q.x * 10), Mathf.RoundToInt(q.z * 10), sd);
            // plaadid (ilu 57zh2: kitsas made nägi välja nagu laudtee – pidev tekstuur üle plaatide ja pikad read) → nihkes read 0,5 m, plaadi pikkus 0,45…0,8 m,
            // igal plaadil oma tekstuurinihe ja pööre, vuuk 1,5 cm, all mört (y − 0,04)
            Block(new[] { P(0, 0), P(0, Wd), P(L, Wd), P(L, 0) }, new[] { y - .04f, y - .04f, y - .04f, y - .04f }, .1f, v, t, uv, nr);
            bool rowsAlongI = L >= Wd; float RA = rowsAlongI ? L : Wd, RB = rowsAlongI ? Wd : L; int nr0 = Mathf.Max(1, Mathf.RoundToInt(RB / .5f)); float rw = RB / nr0; const float gap = .015f;
            System.Func<float, float, Vector3> PR = (ra, rb) => rowsAlongI ? P(ra, rb) : P(rb, ra);
            for (int r = 0; r < nr0; r++)
            {
                float x = 0; int k = 0;
                while (x < RA - .05f)
                {
                    var q0 = PR(x, r * rw); float len = (k == 0 && (r & 1) == 1 ? .3f : .45f) + .35f * hj(q0, 577); float x1 = Mathf.Min(RA, x + len); if (RA - x1 < .3f) x1 = RA;
                    float jit = (hj(q0, 571) - .5f) * .024f, tp = y + jit;
                    var tc = new[] { PR(x + gap, r * rw + gap), PR(x + gap, (r + 1) * rw - gap), PR(x1 - gap, (r + 1) * rw - gap), PR(x1 - gap, r * rw + gap) };
                    int u0 = uv.Count; Block(tc, new[] { tp, tp, tp, tp }, .12f, v, t, uv, nr);
                    var uvo = new Vector2(hj(q0, 583) * 7.3f, hj(q0, 587) * 5.1f); bool rot = hj(q0, 593) > .5f;
                    for (int m = u0; m < uv.Count; m++) { var w0 = uv[m]; uv[m] = (rot ? new Vector2(w0.y, -w0.x) : w0) + uvo; }
                    x = x1; k++;
                }
            }
            // kivikant: 4 serva eraldi kividest (0,4…0,65 m), 0,14 m väljas … 0,12 m sees, pealis y − 0,06 ± 0,02
            const float KO = .14f, KI = .12f, KG = .03f;
            for (int e = 0; e < 4; e++)
            {
                // e 0 tagumine (i = 0), 1 eesmine (i = L): kivid j suunas üle nurkade; 2 vasak (j = 0), 3 parem (j = Wd): i suunas nurkade vahel
                bool alongJ = e < 2; float a0 = alongJ ? -KO : KI, a1 = alongJ ? Wd + KO : L - KI; float x = a0; int sd = 900 + e;
                while (x < a1 - .05f)
                {
                    float len = .4f + .25f * hj(P(alongJ ? (e == 0 ? 0 : L) : x, alongJ ? x : (e == 2 ? 0 : Wd)), sd); float x1 = Mathf.Min(a1, x + len); if (a1 - x1 < .25f) x1 = a1;
                    float top = y - .06f + (hj(P(x, x1), sd + 7) - .5f) * .04f; Vector3[] kc;
                    if (alongJ) { float i0 = e == 0 ? -KO : L - KI, i1 = e == 0 ? KI : L + KO; kc = new[] { P(i0, x + KG * .5f), P(i0, x1 - KG * .5f), P(i1, x1 - KG * .5f), P(i1, x + KG * .5f) }; }
                    else { float j0 = e == 2 ? -KO : Wd - KI, j1 = e == 2 ? KI : Wd + KO; kc = new[] { P(x + KG * .5f, j0), P(x + KG * .5f, j1), P(x1 - KG * .5f, j1), P(x1 - KG * .5f, j0) }; }
                    Block(kc, new[] { top, top, top, top }, .34f, v, t, uv, nr); x = x1;
                }
            }
            bool kj = !Env.Hide("madekalju2"); // ilu 57zj: lipp madekalju2 (enne: kalju 0,15 m väljas → mügar läks sisse, plokk paistis; plaadil kaljut polnud)
            if (overSt || !rock && th < .7f)
            {   // õhuke plaat: kandi sees alus kuni y − 0,5; ilu 57zj: kaljune serv (põhi y − 0,9), kui all olev trepp on ≥ 2,9 m madalamal (kõrgus jääb 2 m)
                float mn = 1e9f; int who;
                if (kj && overSt) foreach (var q in new[] { P(0, 0), P(0, Wd), P(L, Wd), P(L, 0), P(L * .5f, 0), P(L * .5f, Wd), P(0, Wd * .5f), P(L, Wd * .5f), P(L * .5f, Wd * .5f) }) mn = Mathf.Min(mn, StairDy(new Vector3(q.x, y, q.z), 1.8f, self, out who));
                if (!kj || overSt && mn < 2.9f) { Block(new[] { P(KI, KI), P(KI, Wd - KI), P(L - KI, Wd - KI), P(L - KI, KI) }, new[] { y - .12f, y - .12f, y - .12f, y - .12f }, .38f, v, t, uv, nr); return; }
                th = .9f; rock = true;
            }
            float IC = kj ? Mathf.Max(KI, Mathf.Min(.6f, Mathf.Min(L, Wd) * .5f - .1f)) : KI;
            Block(new[] { P(IC, IC), P(IC, Wd - IC), P(L - IC, Wd - IC), P(L - IC, IC) }, new[] { y - .12f, y - .12f, y - .12f, y - .12f }, .5f, v, t, uv, nr); // kandi ja kalju vahe kinni
            if (kj) Block(new[] { P(KI, KI), P(KI, Wd - KI), P(L - KI, Wd - KI), P(L - KI, KI) }, new[] { y - .12f, y - .12f, y - .12f, y - .12f }, .3f, v, t, uv, nr); // plaatide alus kandi kõrguseni
            float bot = rock ? y - th : y - Mathf.Max(1f, th);
            // kalju serv: väljas 0,55 m (57zj; enne 0,15), mügar ulatub kuni ~1 m sissepoole → pind 0,55 m väljas … 0,5 m sees; tagumine serv 0,5 m sees (seal on trepp)
            float OO = kj ? .55f : .15f; var off = new[] { -.5f, OO, OO, OO }; // serv k: cr[k] → cr[k+1]: 0 tagumine (i = 0), 1 parem (j = Wd), 2 eesmine (i = L), 3 vasak (j = 0)
            var cr = new[] { P(off[0], -off[3]), P(off[0], Wd + off[1]), P(L + off[2], Wd + off[1]), P(L + off[2], -off[3]) };
            var nrm = new[] { -d, s, d, -s };
            for (int k = 0; k < 4; k++)
            {
                int k1 = (k + 1) % 4; var e0 = cr[k]; var e1 = cr[k1];
                var mA = -(nrm[(k + 3) % 4] + nrm[k]).normalized; var mB = -(nrm[k] + nrm[k1]).normalized; // nurgas poolitaja, sissepoole
                var i0 = e0 + mA * .9f; var i1 = e1 + mB * .9f;
                KasiKalju(new Vector3(e0.x, y - .5f, e0.z), new Vector3(e1.x, y - .5f, e1.z), i0, i1, mA, mB, y - .5f, bot, kRv, kRt, kRuv, kRn); // ilu 57zh: pealis −0,5 (enne −0,75: kandi ja kalju vahel paistis sile plokk – T5 külg „kastjas“)
            }
        }
        /// mademe kaljualus (ilu 57zh2: RockWall on kaljumüüri jaoks – 3 m mustrid, mademe 3 m küljel paistis sirge sein): tihedam võrk (0,3 × 0,25 m),
        /// mügarad 3 mõõtkavas + kihtide astangud 0,5 m, all laieneb (jalam); näod väljapoole (md = sisse), pealt kaas sissepoole
        static void KasiKalju(Vector3 A0, Vector3 B0, Vector3 A1, Vector3 B1, Vector3 mA, Vector3 mB, float top, float bot, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            const float UVS = .14f;
            System.Func<Vector3, float> nz = p => Mathf.PerlinNoise(p.x * .9f + 31.7f, p.y * 1.1f + 7.3f) * .32f + Mathf.PerlinNoise(p.z * .9f + 5.1f, p.y * 1.1f + 17.9f) * .32f
                + Mathf.PerlinNoise((p.x + p.z) * .3f + 3.1f, p.y * .35f + 11.9f) * .3f + Mathf.PerlinNoise((p.x - p.z) * 2.3f + 8.3f, p.y * 2.3f + 1.7f) * .1f;
            System.Func<Vector3, float> lay = p => { float yy = p.y / .5f + Mathf.PerlinNoise(p.x * .6f, p.z * .6f) * 1.2f; float fr = yy - Mathf.Floor(yy); return Mathf.SmoothStep(0, 1, Mathf.Clamp01((fr - .7f) / .3f)) * .16f; };
            float L = new Vector2(B0.x - A0.x, B0.z - A0.z).magnitude; int nu = Mathf.Max(2, Mathf.CeilToInt(L / .3f)); int k0 = v.Count;
            float hMax = top - bot; int nh = Mathf.Max(2, Mathf.CeilToInt(Mathf.Min(hMax, 3f) / .25f) + Mathf.CeilToInt(Mathf.Max(0, hMax - 3f) / .6f));
            var uax = (B0 - A0); uax.y = 0; uax = uax.sqrMagnitude > 1e-6f ? uax.normalized : Vector3.right;
            System.Func<int, float> rowY = j => { float hh = j <= 12 ? j * .25f : 3f + (j - 12) * ((hMax - 3f) / Mathf.Max(1, nh - 12)); if (nh <= 12) hh = j * hMax / nh; return top - Mathf.Min(hh, hMax); };
            for (int ii = 0; ii <= nu; ii++)
            {
                float f = ii / (float)nu; var e0 = Vector3.Lerp(A0, B0, f); var md = Vector3.Lerp(mA, mB, f).normalized;
                float tt = (Mathf.PerlinNoise(e0.x * .7f + 9.1f, e0.z * .7f + 2.7f) - .5f) * .25f;
                for (int j = 0; j <= nh; j++)
                {
                    float yy = rowY(nh - j) + (j == nh ? tt : 0); var p = new Vector3(e0.x, yy, e0.z);
                    float dsp = nz(p) * .7f + lay(p); if (j == nh) dsp += .3f; else if (j == nh - 1) dsp += .08f;
                    float foot = Mathf.Clamp01(1f - (yy - bot) / 1.2f) * .35f; dsp -= foot; // jalam laieneb väljapoole
                    p += md * dsp; v.Add(p); uv.Add(new Vector2(Vector3.Dot(p, uax), p.y) * UVS); nr.Add(Vector3.zero);
                }
            }
            System.Func<int, int, int> id = (ii, j) => k0 + ii * (nh + 1) + j;
            int kT = v.Count; for (int ii = 0; ii <= nu; ii++) { float f = ii / (float)nu; var o = Vector3.Lerp(A1, B1, f); var p = new Vector3(o.x, v[id(ii, nh)].y + .2f, o.z); v.Add(p); uv.Add(new Vector2(p.x, p.z) * UVS); nr.Add(Vector3.zero); }
            int t0 = t.Count; var side = (mA + mB).normalized;
            System.Action<int, int, int, Vector3> tri = (x, y2, z, want) => { var n = Vector3.Cross(v[y2] - v[x], v[z] - v[x]); if (Vector3.Dot(n, want) < 0) { t.Add(x); t.Add(z); t.Add(y2); } else { t.Add(x); t.Add(y2); t.Add(z); } };
            for (int ii = 0; ii < nu; ii++)
            {
                for (int j = 0; j < nh; j++) { tri(id(ii, j), id(ii + 1, j), id(ii + 1, j + 1), -side); tri(id(ii, j), id(ii + 1, j + 1), id(ii, j + 1), -side); }
                tri(id(ii, nh), id(ii + 1, nh), kT + ii + 1, Vector3.up); tri(id(ii, nh), kT + ii + 1, kT + ii, Vector3.up);
            }
            for (int q = t0; q < t.Count; q += 3) { var n = Vector3.Cross(v[t[q + 1]] - v[t[q]], v[t[q + 2]] - v[t[q]]); nr[t[q]] += n; nr[t[q + 1]] += n; nr[t[q + 2]] += n; }
            for (int q = k0; q < v.Count; q++) nr[q] = nr[q].sqrMagnitude > 1e-12f ? nr[q].normalized : Vector3.up;
        }
        void KasiRails(System.Func<float, float, Vector3> P, Vector3 d, Vector3 s, float i0, float i1, float j0, float j1, float y, int rails, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            for (int e = 0; e < 4; e++)
            {
                if ((rails & (1 << e)) == 0) continue; var run = new List<Vector3>(); Vector3 a, b, side;
                if (e == 0) { a = P(i1 - AA_W * .5f, j0 + .05f); b = P(i1 - AA_W * .5f, j1 - .05f); side = d; }
                else if (e == 1) { a = P(i0 + .3f, j0 + AA_W * .5f); b = P(i1 - .05f, j0 + AA_W * .5f); side = -s; }
                else if (e == 2) { a = P(i0 + .3f, j1 - AA_W * .5f); b = P(i1 - .05f, j1 - AA_W * .5f); side = s; }
                else { a = P(i0 + AA_W * .5f, j0 + .05f); b = P(i0 + AA_W * .5f, j1 - .05f); side = -d; }
                int ns = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(a, b) / AA_DS));
                for (int q = 0; q <= ns; q++) { var pp = Vector3.Lerp(a, b, q / (float)ns); run.Add(new Vector3(pp.x, y, pp.z)); }
                AarisSweep(run, side, v, t, uv, nr);
            }
        }
        /// automaatsed äärised: serva taga (0,4 m) maa > 0,7 m allpool → ääris (bitid 1 ees, 2 vasak, 4 parem, 8 taga)
        int KasiAutoRails(System.Func<float, float, Vector3> P, float i0, float i1, float j0, float j1, float y)
        {
            int r = 0;
            for (int e = 0; e < 4; e++)
            {
                int drop = 0;
                for (int q = 1; q <= 3; q++)
                {
                    float f = q / 4f; Vector3 p = e == 0 ? P(i1 + .4f, Mathf.Lerp(j0, j1, f)) : e == 1 ? P(Mathf.Lerp(i0, i1, f), j0 - .4f) : e == 2 ? P(Mathf.Lerp(i0, i1, f), j1 + .4f) : P(i0 - .4f, Mathf.Lerp(j0, j1, f));
                    if (e == 3 && InStair(new Vector3(p.x, y, p.z), 1.4f)) continue; // taga on trepp ise
                    if (Ground(new Vector3(p.x, y + .5f, p.z)) < y - .7f) drop++;
                }
                if (drop >= 2) r |= 1 << e;
            }
            return r;
        }
        /// [3, L, W, y, nurgad…] vaba koha otsing: kast L × W (ette, laius) pööratakse antud nurkadele (kraadi u suhtes) ja nihutatakse nii, et tagaserv on otsa joonel;
        /// iga nurga juures proovitakse ka külgnihet ±0,7 m. 0,3 m ruut on halb, kui: maa sees (> pealis + 0,35; lubatud ≤ 30 %), kapsel pealispinnal tabab (0,82…1,4 m, r 0,3; ≤ 8 %),
        /// teise trepi koridor (r 1,3) on mademest < 2,2 m kõrgemal/madalamal (≤ 8 %). Oma trepp ei loe (ilu 57zg: oma trepi 1,3 m ring otsa ees võttis enne ¼ kastist → kõik nurgad läbi).
        bool KasiFree(Vector3 E, Vector3 u, float ang, float L, float W, float y, int self, System.Text.StringBuilder why, out float i0, out float j0, out Vector3 d, out Vector3 s)
        {
            float a = ang * Mathf.Deg2Rad; d = new Vector3(u.x * Mathf.Cos(a) - u.z * Mathf.Sin(a), 0, u.x * Mathf.Sin(a) + u.z * Mathf.Cos(a)); s = new Vector3(-d.z, 0, d.x);
            var dl = d; var sl = s; i0 = 0; j0 = -W * .5f;
            float mn = 1e9f; foreach (var q in new[] { new Vector2(0, -W * .5f), new Vector2(0, W * .5f), new Vector2(L, W * .5f), new Vector2(L, -W * .5f) }) mn = Mathf.Min(mn, Vector3.Dot(dl * q.x + sl * q.y, u));
            var su = new Vector3(-u.z, 0, u.x); string best = null; float bestBad = 1e9f;
            foreach (float off in new[] { 0f, -.7f, .7f })
            {
                var shift = u * (-.1f - mn) + su * off;
                int n = 0, nG = 0, nC = 0, nS = 0; var cHit = new Dictionary<string, int>(); var sHit = new Dictionary<int, int>(); var buf = new Collider[4];
                for (float x = .15f; x < L; x += .3f) for (float z = -W * .5f + .15f; z < W * .5f; z += .3f)
                    {
                        var p = E + shift + dl * x + sl * z; n++;
                        float g = Ground(new Vector3(p.x, y + 1f, p.z));
                        if (g > y + .35f) { nG++; continue; }
                        int nh = Physics.OverlapCapsuleNonAlloc(new Vector3(p.x, y + .82f, p.z), new Vector3(p.x, y + 1.4f, p.z), .3f, buf, NoTerrain, QueryTriggerInteraction.Ignore);
                        if (nh > 0) { nC++; string cn = buf[0].name; int cc; cHit.TryGetValue(cn, out cc); cHit[cn] = cc + 1; continue; }
                        int who; if (StairDy(new Vector3(p.x, y, p.z), 1.3f, self, out who) < 2.2f) { nS++; int cc; sHit.TryGetValue(who, out cc); sHit[who] = cc + 1; }
                    }
                bool ok = nG <= n * .3f && nC <= n * .08f && nS <= n * .08f;
                if (ok) { i0 = Vector3.Dot(shift, dl); j0 = -W * .5f + Vector3.Dot(shift, sl); return true; }
                float bad = nG * .3f + nC + nS;
                if (bad < bestBad)
                {
                    bestBad = bad; var r = new System.Text.StringBuilder();
                    r.Append(ang.ToString("0")).Append(off != 0 ? (off > 0 ? "+" : "") + off.ToString("0.0") : "").Append("°: maa ").Append(100 * nG / n).Append("%");
                    if (nC > 0) { string top = null; int tc = 0; foreach (var kv in cHit) if (kv.Value > tc) { tc = kv.Value; top = kv.Key; } r.Append(" kapsel ").Append(100 * nC / n).Append("% (").Append(top).Append(')'); }
                    if (nS > 0) { int top = 0, tc = 0; foreach (var kv in sHit) if (kv.Value > tc) { tc = kv.Value; top = kv.Key; } r.Append(" koridor ").Append(100 * nS / n).Append("% (T").Append(top).Append(')'); }
                    best = r.ToString();
                }
            }
            why.Append(why.Length > 0 ? " | " : "").Append(best); return false;
        }
        /// väikseim kõrgusvahe q ja teise trepi (mitte self) koridori vahel, kui keskjoonest < r; 1e9 = pole
        float StairDy(Vector3 q, float r, int self, out int who)
        {
            float best = 1e9f; who = -1;
            foreach (var kv in TrepiW())
            {
                if (kv.Key == self) continue; var w = kv.Value;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                    var ap = new Vector2(q.x - a.x, q.z - a.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / l2);
                    if ((ap - ab * f).sqrMagnitude >= r * r) continue; float dy = Mathf.Abs(a.y + d.y * f - q.y); if (dy < best) { best = dy; who = kv.Key; }
                }
            }
            return best;
        }
        string OtsKasi(float[][] ops, int self, Vector3 E, Vector3 u, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var sb = new System.Text.StringBuilder("käsitsi (O-251):"); bool freeOk = true;
            foreach (var o in ops)
            {
                int k = (int)o[0]; var su = new Vector3(-u.z, 0, u.x);
                if (k == 4) { if (freeOk) continue; k = 0; sb.Append(" varu (57ze):"); }
                if (k == 0 || k == 1 || k == 3)
                {
                    float ang = k == 0 ? o[7] : 0, i0, i1, j0, j1, y; int rails; Vector3 d, s;
                    if (k == 3)
                    {
                        float L = o[1], W = o[2]; y = E.y + o[3]; bool ok = false; i0 = j0 = 0; d = u; s = su;
                        var why = new System.Text.StringBuilder();
                        for (int q = 4; q < o.Length && !ok; q++) { ok = KasiFree(E, u, o[q], L, W, y, self, why, out i0, out j0, out d, out s); if (ok) ang = o[q]; }
                        freeOk = ok;
                        if (!ok) { sb.Append(" vaba kohta ei leitud [").Append(why).Append("];"); continue; }
                        i1 = i0 + L; j1 = j0 + W; rails = -1;
                    }
                    else
                    {
                        float a = ang * Mathf.Deg2Rad; d = new Vector3(u.x * Mathf.Cos(a) - u.z * Mathf.Sin(a), 0, u.x * Mathf.Sin(a) + u.z * Mathf.Cos(a)); s = new Vector3(-d.z, 0, d.x);
                        i0 = o[1]; i1 = o[2]; j0 = o[3]; j1 = o[4]; rails = (int)(k == 0 ? o[8] : o[5]);
                        var mid0 = E + d * ((i0 + i1) * .5f) + s * ((j0 + j1) * .5f);
                        y = k == 0 ? E.y + o[5] : Mathf.Max(E.y, M.GroundY(mid0) + .45f);
                    }
                    var dd = d; var ss = s; System.Func<float, float, Vector3> P = (i, j) => E + dd * i + ss * j;
                    var c = new[] { P(i0, j0), P(i0, j1), P(i1, j1), P(i1, j0) };
                    bool overSt; float g = KasiBase(c, y, self, out overSt);
                    bool thin = (k == 0 && o[6] > 0) || overSt || y - g >= 30f; float th = thin ? (k == 0 && o[6] > 0 ? o[6] : .6f) : y - g + .3f;
                    if (k == 1 && !thin && !Env.Hide("kaisygav")) th = Mathf.Max(th, 2.5f); // ilu 57zk (robot 57zj: T36 kai sirge plokk, külje ülaosas tume joon = 0,3 m kaljuriba): kai kalju ≥ 2,5 m sügavale (vee põhja)
                    KasiMade(c, d, s, y, Mathf.Max(.6f, th), !thin, overSt, self, v, t, uv, nr); otsLand++;
                    if (rails < 0) rails = KasiAutoRails(P, i0, i1, j0, j1, y);
                    if (self == 38 && E.y > 30f && !Env.Hide("t38rada") && !Env.Hide("labikaik")) rails &= ~4; // ilu 58 (O-254): T38 ots – mademe parem (ida) ääris ära, sealt läheb rada sadamasse
                    KasiRails(P, d, s, i0, i1, j0, j1, y, rails, v, t, uv, nr);
                    sb.Append(k == 1 ? " kai " : " made ").Append((i1 - i0).ToString("0.0")).Append('×').Append((j1 - j0).ToString("0.0")).Append(" m y ").Append(y.ToString("0.00"));
                    if (k == 3) sb.Append(" nurk ").Append(ang.ToString("0"));
                    sb.Append(thin ? " plaat " : " kaljualus ").Append(th.ToString("0.0")).Append(" m").Append(overSt ? " (all trepp)" : "").Append(" äär ").Append(rails).Append(';');
                }
                else if (k == 2)
                {
                    float ang = o[3] * Mathf.Deg2Rad; var d = new Vector3(u.x * Mathf.Cos(ang) - u.z * Mathf.Sin(ang), 0, u.x * Mathf.Sin(ang) + u.z * Mathf.Cos(ang)); var s = new Vector3(-d.z, 0, d.x);
                    var S = E + u * o[1] + su * o[2]; float hw = o[4]; int n = 0; float yk = E.y;
                    for (; n < 16; n++)
                    {
                        var c0 = S + d * (.38f * n); var c1 = c0 + d * .38f; float gk = Ground(new Vector3((c0.x + c1.x) * .5f, yk + .3f, (c0.z + c1.z) * .5f));
                        if (gk >= yk - .45f) break; // maa käes
                        yk -= .3f; float gmin = Mathf.Min(M.GroundY(c0), M.GroundY(c1)); RaycastHit h;
                        if (Physics.Raycast(new Vector3((c0.x + c1.x) * .5f, yk - .05f, (c0.z + c1.z) * .5f), Vector3.down, out h, 40f, NoTerrain, QueryTriggerInteraction.Ignore)) gmin = Mathf.Max(gmin, h.point.y);
                        Block(new[] { c0 - s * hw, c0 + s * hw, c1 + s * hw, c1 - s * hw }, new[] { yk, yk, yk, yk }, Mathf.Max(.3f, yk - gmin + .3f), v, t, uv, nr);
                    }
                    otsStep += n; sb.Append(" astmed alla ").Append(n).Append(" (").Append((E.y - yk).ToString("0.0")).Append(" m);");
                }
                else if (k == 5)
                {   // ilu 57zr: astmed ÜLES ees olevale põrandale ([5, algus i, nihe j, poollaius]); põrand 1,6 m eest, 0,25–2,2 m kõrgemal
                    float a5 = (o.Length > 4 ? o[4] : 0) * Mathf.Deg2Rad; var u5 = new Vector3(u.x * Mathf.Cos(a5) - u.z * Mathf.Sin(a5), 0, u.x * Mathf.Sin(a5) + u.z * Mathf.Cos(a5)); var su5 = new Vector3(-u5.z, 0, u5.x); // ilu 57zu: [5, i, j, poollaius, nurk]
                    var S = E + u * o[1] + su * o[2]; float hw = o[3]; float H = float.NaN; RaycastHit hp;
                    foreach (float dist in new[] { .6f, .9f, 1.2f, 1.6f, 2f }) { var fp = S + u5 * dist; if (Physics.Raycast(new Vector3(fp.x, E.y + 2.2f, fp.z), Vector3.down, out hp, 2.2f, NoTerrain, QueryTriggerInteraction.Ignore) && hp.normal.y > .8f && hp.point.y - E.y > .25f && (float.IsNaN(H) || hp.point.y - E.y > H)) H = hp.point.y - E.y; } // ilu 57zs/57zu: ainult põrkekeha; kõrgeim põrand 0,6–2 m ees (57zt: vahepealne +0,7 plaat, platoo +1,35)
                    if (float.IsNaN(H)) H = 0;
                    if (H < .25f || H > 2.2f) { sb.Append(" astmed üles: põrand ").Append(H.ToString("0.00")).Append(" m – ei tee;"); continue; }
                    int n = Mathf.CeilToInt(H / .34f) - 1; float dh = H / (n + 1); RaycastHit h;
                    for (int q = 0; q < n; q++)
                    {
                        var c0 = S + u5 * (.38f * q); var c1 = c0 + u5 * .38f; float yk = E.y + dh * (q + 1), g = Mathf.Min(M.GroundY(c0), M.GroundY(c1));
                        if (Physics.Raycast(new Vector3((c0.x + c1.x) * .5f, E.y - .05f, (c0.z + c1.z) * .5f), Vector3.down, out h, 40f, NoTerrain, QueryTriggerInteraction.Ignore)) g = Mathf.Max(g, h.point.y);
                        Block(new[] { c0 - su5 * hw, c0 + su5 * hw, c1 + su5 * hw, c1 - su5 * hw }, new[] { yk, yk, yk, yk }, Mathf.Max(.3f, yk - g + .3f), v, t, uv, nr);
                    }
                    if (!Env.Hide("astmedsild"))
                    {   // ilu 57zx (robot 57zw: T34 ots – viimase astme ja platoo serva vahel auk, Ground −6): viimase astme lõpust platoo põranda alguseni plaat põranda kõrgusel
                        float yF = E.y + H, dF = float.NaN; for (float x = .38f * n; x <= .38f * n + 1.5f; x += .05f) { var fp = S + u5 * x; if (Physics.Raycast(new Vector3(fp.x, yF + .4f, fp.z), Vector3.down, out hp, .55f, NoTerrain, QueryTriggerInteraction.Ignore) && hp.normal.y > .8f && Mathf.Abs(hp.point.y - yF) < .1f) { dF = x; break; } }
                        if (!float.IsNaN(dF) && dF > .38f * n + .05f)
                        {
                            var c0 = S + u5 * (.38f * n); var c1 = S + u5 * (dF + .1f); float g = Mathf.Min(M.GroundY(c0), M.GroundY(c1));
                            Block(new[] { c0 - su5 * hw, c0 + su5 * hw, c1 + su5 * hw, c1 - su5 * hw }, new[] { yF, yF, yF, yF }, Mathf.Max(.3f, Mathf.Min(yF - g + .3f, 3f)), v, t, uv, nr);
                            sb.Append(" sild platoole ").Append((dF - .38f * n).ToString("0.00")).Append(" m;");
                        }
                        else sb.Append(float.IsNaN(dF) ? " platoo serva ei leitud;" : " platoo kohe astme taga;");
                    }
                    otsStep += n; sb.Append(" astmed üles ").Append(n).Append(" (").Append(H.ToString("0.00")).Append(" m);");
                }
            }
            return sb.ToString();
        }
        /// ilu 56m: otste küpsetus vana servareegliga (0,05 m) – leebem servaots viis T26 aluse kivisilla kitsale servale (1,6 → 1,7 m, ala 3 → 2,3 m²). Lipp otsrange
        string OtsFix(Vector3 E, Vector3 u, Vector3 sd, float hw, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            float lt = lipTol; if (!Env.Hide("otsrange")) lipTol = .05f; bool nr0 = noRidge; noRidge = true;
            try { return OtsFix0(E, u, sd, hw, v, t, uv, nr); } finally { lipTol = lt; noRidge = nr0; }
        }
        string OtsFix0(Vector3 E, Vector3 u, Vector3 sd, float hw, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var a = E + u * 1f; float gA = Ground(new Vector3(a.x, E.y + .5f, a.z)); float drop = E.y - gA; bool wet = Wet(a) || Wet(E + u * .3f);
            if (!wet && drop > .45f && drop <= 4.5f)
            {
                if (OtsSteps(E, u, hw, gA, v, t, uv, nr, true)) return "astmed alla " + drop.ToString("0.0") + " m";
                for (int sg = -1; sg <= 1; sg += 2)
                {   // ees takistus → made + astmed küljele
                    var L = E + u * hw; if (!OtsSteps(L + sd * sg * hw, sd * sg, hw, Ground(new Vector3((L + sd * sg * (hw + 1)).x, E.y + .5f, (L + sd * sg * (hw + 1)).z)), v, t, uv, nr, false)) continue;
                    OtsLanding(E, u, hw, 2 * hw, v, t, uv, nr); OtsSteps(L + sd * sg * hw, sd * sg, hw, Ground(new Vector3((L + sd * sg * (hw + 1)).x, E.y + .5f, (L + sd * sg * (hw + 1)).z)), v, t, uv, nr, true);
                    return "made + astmed küljele " + drop.ToString("0.0") + " m";
                }
            }
            if (!wet && drop < -.45f && drop >= -2.5f && OtsSteps(E, u, hw, gA, v, t, uv, nr, true)) return "astmed üles " + (-drop).ToString("0.0") + " m";
            // lähim kuiv käidav koht ≤ 12 m samal kõrgusel → kivisild
            Vector3 best = Vector3.zero; float bd = 1e9f;
            for (int ang = 0; ang < 360; ang += 15)
            {
                var dir = Quaternion.Euler(0, ang, 0) * u; if (Vector3.Dot(dir, u) < -.2f) continue;
                for (float d = 1.2f; d <= 12.01f; d += .4f)
                {
                    var q = E + dir * d; q.y = Ground(new Vector3(q.x, E.y + .6f, q.z));
                    if (Mathf.Abs(q.y - E.y) > .6f || Wet(q) || InStair(q, hw + .2f) || !Walk(q)) continue;
                    float sc = d + (1 - Vector3.Dot(dir, u)) * 1.5f;
                    if (sc < bd && FreeLine(E + Vector3.up * 1.2f, q + Vector3.up * 1.2f) && FreeLine(E + Vector3.up * .4f, q + Vector3.up * .4f)) { bd = sc; best = q; }
                    break;
                }
            }
            if (bd < 1e8f) { OtsBridge(E, best, hw, v, t, uv, nr); otsBr++; return "kivisild " + Vector3.Distance(E, best).ToString("0.0") + " m" + (wet ? " (üle vee)" : ""); }
            if (wet && !Env.Hide("kai"))
            {   // ilu 45: trepp algab järve kaldal (kallas tõuseb järsult, kuiva samal kõrgusel pole) → kivikai vee kohal: pealis ≥ 0,45 m põhjast, 3 m vette, ääris kolmel küljel
                float gE = M.GroundY(E + u * 1.5f), y = Mathf.Max(E.y, gE + .45f), qw = hw + .5f, ql = 3f; var Eq = new Vector3(E.x, y, E.z);
                OtsLanding(Eq, u, qw, ql, v, t, uv, nr);
                var c0 = Eq - u * .1f; var c1 = Eq + u * ql;
                foreach (var sg in new[] { -1, 1 })
                {
                    var run = new List<Vector3>(); for (int k = 0; k <= 10; k++) { var c = Vector3.Lerp(c0 + u * .9f, c1, k / 10f) + sd * sg * (qw - AA_W * .5f); run.Add(c); }
                    AarisSweep(run, sd * sg, v, t, uv, nr);
                }
                { var run = new List<Vector3>(); for (int k = 0; k <= 10; k++) run.Add(Vector3.Lerp(c1 - sd * (qw - AA_W), c1 + sd * (qw - AA_W), k / 10f) - u * (AA_W * .5f)); AarisSweep(run, u, v, t, uv, nr); }
                return "kai vee ääres (pealis " + y.ToString("0.00") + ", põhi " + gE.ToString("0.00") + ")";
            }
            OtsLanding(E, u, hw, Mathf.Max(1.5f, 3 * hw * .75f), v, t, uv, nr); otsOpen++; return "LAHTINE: made, käidavat kohta ≤ 12 m ei leitud" + (wet ? " (vesi)" : "") + " (maa ees " + drop.ToString("0.0") + " m all)";
        }
        /// kivisild E → Q: teekäik 0,45 m paksune (laius ≥ 1,8 m), sambad iga ≤ 3 m maani (≤ 30 m), mõlemal serval kivist ääris
        void OtsBridge(Vector3 E, Vector3 Q, float hw, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var d = Q - E; d.y = 0; float L = d.magnitude; var u = d / L; var sd = new Vector3(-u.z, 0, u.x); float bw = Mathf.Max(.9f, hw * .85f) + AA_W;
            var A = E - u * .2f; var B = Q + u * .5f; float ya = E.y, yb = Q.y + .02f;
            Block(new[] { A - sd * bw, A + sd * bw, B + sd * bw, B - sd * bw }, new[] { ya, ya, yb, yb }, .45f, v, t, uv, nr);
            int np = Mathf.Max(1, Mathf.CeilToInt(L / 3f));
            for (int k = 0; k <= np; k++)
            {
                var c = Vector3.Lerp(E, Q, k / (float)np); float y = Mathf.Lerp(ya, yb, k / (float)np) - .45f; float g = M.GroundY(c); RaycastHit h;
                if (Physics.Raycast(new Vector3(c.x, y - .05f, c.z), Vector3.down, out h, 40f, NoTerrain, QueryTriggerInteraction.Ignore)) g = Mathf.Max(g, h.point.y);
                if (y - g < .2f || y - g > 30f) continue; float pw = .35f;
                Block(new[] { c - u * pw - sd * (bw - .1f), c - u * pw + sd * (bw - .1f), c + u * pw + sd * (bw - .1f), c + u * pw - sd * (bw - .1f) }, new[] { y, y, y, y }, y - g + .3f, v, t, uv, nr);
            }
            for (int sg = -1; sg <= 1; sg += 2)
            {
                var run = new List<Vector3>(); int ns = Mathf.Max(2, Mathf.CeilToInt(L / AA_DS));
                for (int k = 0; k <= ns; k++) { float f = k / (float)ns; var c = Vector3.Lerp(A + u * .6f, B - u * .6f, f) + sd * sg * (bw - AA_W * .5f); run.Add(new Vector3(c.x, Mathf.Lerp(ya, yb, f), c.z)); }
                AarisSweep(run, sd * sg, v, t, uv, nr);
            }
        }
        /// robot (-kseq trepiotsad): Walk() üleujutus otsast (raadius 6 m, samm 0,3 m) – käidav pind väljaspool trepi koridore (m²), tühjus otsa all, vesi, avatud servad ilma ääriseta
        // ---------- ilu 57zl/57zm (Ott 22.11 „Kas T5 ja T10 ei vii mitte kuskile?“): kontroll „viib edasi“ (ainult robot) ----------
        // 57zl viga: trepikoridorid olid KÕIGIST treppidest välja lõigatud ja pind ainult põrkekehadest (maastiku võrk ≠ kõrguskaart) → 1/82.
        // 57zm: iga otsa kohta oma üleujutus 0,6 m sammuga ILMA SELLE TREPITA (ainult oma trepi koridor on suletud, teised trepid on teed).
        // Pind = kõrguskaart (nagu Klotsu kõnnib, kalle ≤ 42°) või põrkekeha (normaal ≥ 0,74), kõrgem võidab; aste ≤ 0,45 m; sein/ääris 0,55 ja 1,1 m kõrgusel takistab; vesi ei vii edasi.
        // Ots viib edasi, kui ilma oma trepita jõuab teise trepini või ≥ VB_OK m² käidavale pinnale; muidu UMMIK (ala N m²). Tulemus viib["T5 alus"].
        const float VB_OK = 120f;
        public Dictionary<string, string> viib;
        public List<string> ViibEdasi(HashSet<string> only = null)
        {
            var log = new List<string>(); if (only == null || viib == null) viib = new Dictionary<string, string>(); var sw = System.Diagnostics.Stopwatch.StartNew();
            const float G = .4f; var W = TrepiW(); int cap = Mathf.CeilToInt(VB_OK / (G * G)); bool kWalk = !Env.Hide("viibkond"); // ilu 57zo: 0,6 → 0,4 (kitsad uksed/väravad)
            System.Func<float, float, float, Vector4> surf = (x, z, y) =>
            {   // (x, y', z, 1 = käidav / 2 = vesi), w = 0 = pole
                var p = new Vector3(x, y, z); float hy = M.GroundY(p); bool hOk = Mathf.Abs(hy - y) <= .5f && M.Slope(p) <= 42f;
                RaycastHit h; bool pHit = Physics.Raycast(new Vector3(x, y + .5f, z), Vector3.down, out h, 1f, NoTerrain, QueryTriggerInteraction.Ignore);
                float yy; if (pHit && h.point.y > hy - .05f) { if (h.normal.y < .74f) return Vector4.zero; yy = h.point.y; } else if (hOk) yy = hy; else if (pHit && h.normal.y >= .74f) yy = h.point.y; else return Vector4.zero;
                var q = new Vector3(x, yy, z); return new Vector4(x, yy, z, Wet(q) ? 2 : 1);
            };
            int ok = 0, nE = 0; var um = new List<string>();
            System.Func<float, float, float, int, int> other = (x, z, y, self) =>
            {   // teise trepi koridor (sama mõõt nagu own) → trepi nr, muidu −1
                foreach (var k2 in W)
                {
                    if (k2.Key == self) continue; var w2 = k2.Value;
                    for (int i = 0; i + 1 < w2.Length; i++)
                    {
                        var a = w2[i]; var d = w2[i + 1] - a; if (Mathf.Abs(x - a.x) > 6f + Mathf.Abs(d.x) || Mathf.Abs(z - a.z) > 6f + Mathf.Abs(d.z)) continue; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                        var ap = new Vector2(x - a.x, z - a.z); float f = Vector2.Dot(ap, ab) / l2; if (f < 0 || f > 1) continue;
                        if ((ap - ab * f).sqrMagnitude < 1.35f * 1.35f && Mathf.Abs(y - (a.y + d.y * f)) < 1.4f) return k2.Key;
                    }
                }
                return -1;
            };
            foreach (var kv in W)
            {
                var w = kv.Value; if (w.Length < 2) continue;
                float eY = 0; int eDir = 1; // ilu 57zo (robot 57zn: 0 m² otsad – müürikäik jookseb trepi ülemise lõigu kõrval ja jäi „oma koridori“): suletud on ainult trepi osa, mis on otsast > 0,45 m eemal (alla/üles)
                System.Func<float, float, float, bool> own = (x, z, y) =>
                {   // oma trepi koridor (keskjoonest ≤ 1,35 m, astmest ± 1,4 m), ainult otsast eemale jääv osa
                    for (int i = 0; i + 1 < w.Length; i++)
                    {
                        var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                        var ap = new Vector2(x - a.x, z - a.z); float f = Vector2.Dot(ap, ab) / l2; if (f < 0 || f > 1) continue;
                        float ly = a.y + d.y * f; if (Env.Hide("viibots") ? false : (ly - eY) * eDir > -.45f) continue;
                        if ((ap - ab * f).sqrMagnitude < 1.35f * 1.35f && Mathf.Abs(y - ly) < 1.4f) return true;
                    }
                    return false;
                };
                for (int end = 0; end < 2; end++)
                {
                    var E = end == 0 ? w[0] : w[w.Length - 1]; var P = end == 0 ? w[1] : w[w.Length - 2]; var u = E - P; u.y = 0; u.Normalize(); eY = E.y; eDir = end == 0 ? -1 : 1;
                    string nm = "T" + kv.Key + (end == 0 ? " alus" : " ots"), r; if (only != null && !only.Contains(nm)) continue; nE++; var vbC = vbRec ? new List<Vector3>() : null; if (vbRec) vbEnd[nm] = new[] { E, u }; // ilu 58 (O-257 trepilahendaja): üks ots + tasku rakud
                    Vector4 s0 = Vector4.zero; int ix0 = 0, iz0 = 0; bool found = false; bool sawWet = false;
                    bool seedOn = !Env.Hide("viibalgus"); var seeds = new List<Vector4>(); Vector4 sLoose = Vector4.zero; int lx = 0, lz = 0; // ilu 57zs (robot 57zr: T9 alus/T34 ots algus läks otsast lahti olevale pinnale): kõik otsaga ühendatud alguspunktid korraga
                    System.Func<Vector3, bool> conn = c => { foreach (float f in new[] { .33f, .66f }) { var pm = Vector3.Lerp(E, c, f); if (Mathf.Abs(Ground(new Vector3(pm.x, E.y + .5f, pm.z)) - E.y) > .5f) return false; } return true; };
                    // ilu 57zm2 (robot 57zm: 22 ülemist otsa „pole pinda, kõrguskaart −15“ – trepp jõuab müürikäigule KÜLJELT, otse ees on müüri välisserv):
                    // algus = lähim käidav pind otsa ümber (0,6–1,8 m, ±150° otsa suunast), otsa kõrgusel ± 0,5 m, mitte oma trepi koridoris
                    foreach (float dist in new[] { .6f, .9f, 1.3f, 1.8f })
                    {
                        foreach (float ang in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f, 150f, -150f })
                        {
                            var dir = Quaternion.Euler(0, ang, 0) * u; var st = E + dir * dist; int jx = Mathf.FloorToInt(st.x / G), jz = Mathf.FloorToInt(st.z / G);
                            var sc0 = surf((jx + .5f) * G, (jz + .5f) * G, E.y + .1f);
                            if (sc0.w == 2) sawWet = true;
                            if (sc0.w != 1 || Mathf.Abs(sc0.y - E.y) > .5f || own((jx + .5f) * G, (jz + .5f) * G, sc0.y)) continue;
                            if (seedOn)
                            {
                                if (conn(new Vector3(sc0.x, sc0.y, sc0.z))) { bool dup = false; foreach (var sd0 in seeds) if ((int)sd0.x == jx && (int)sd0.y == jz) dup = true; if (!dup) seeds.Add(new Vector4(jx, jz, sc0.y, 1)); }
                                else if (sLoose.w == 0) { sLoose = sc0; lx = jx; lz = jz; }
                                continue;
                            }
                            s0 = sc0; ix0 = jx; iz0 = jz; found = true; break;
                        }
                        if (found) break;
                    }
                    string seedNote = "";
                    if (seedOn) { if (seeds.Count > 0) { found = true; s0 = new Vector4(0, seeds[0].z, 0, 1); ix0 = (int)seeds[0].x; iz0 = (int)seeds[0].y; seedNote = ", algusi " + seeds.Count; } else if (sLoose.w == 1) { found = true; s0 = sLoose; ix0 = lx; iz0 = lz; seeds.Add(new Vector4(lx, lz, sLoose.y, 1)); seedNote = ", algus otsaga ühendamata"; } }
                    if (!found && sawWet) s0 = new Vector4(0, 0, 0, 2);
                    if (s0.w != 1)
                    {   // mis otsa ees on (silumiseks)
                        var o = E + u * .9f; var sb = new System.Text.StringBuilder(s0.w == 2 ? "VESI otsa ees" : "UMMIK (otsas pole käidavat pinda:");
                        if (s0.w != 2)
                        {
                            sb.Append(" kõrguskaart ").Append((M.GroundY(o) - E.y).ToString("+0.0;-0.0")).Append(" kalle ").Append(M.Slope(o).ToString("0"));
                            var hs = Physics.RaycastAll(new Vector3(o.x, E.y + 1.6f, o.z), Vector3.down, 3.2f, NoTerrain, QueryTriggerInteraction.Ignore); System.Array.Sort(hs, (x1, x2) => x1.distance.CompareTo(x2.distance));
                            for (int k = 0; k < hs.Length && k < 3; k++) sb.Append(" | ").Append(hs[k].collider.name.Length > 24 ? hs[k].collider.name.Substring(0, 24) : hs[k].collider.name).Append(' ').Append((hs[k].point.y - E.y).ToString("+0.00;-0.00")).Append(" n ").Append(hs[k].normal.y.ToString("0.00"));
                            if (hs.Length == 0) sb.Append(" | põrkekehi pole"); sb.Append(')');
                        }
                        r = sb.ToString();
                    }
                    else
                    {
                        var seen = new HashSet<long>(); var q = new Queue<Vector4>(); System.Func<int, int, float, long> nk = (ix, iz, y) => ((long)(ix + 4000) * 8000L + (iz + 4000)) * 4000L + Mathf.RoundToInt(y * 2f) + 1000;
                        if (seeds.Count > 0) foreach (var sd0 in seeds) { if (seen.Add(nk((int)sd0.x, (int)sd0.y, sd0.z))) q.Enqueue(sd0); } else { seen.Add(nk(ix0, iz0, s0.y)); q.Enqueue(new Vector4(ix0, iz0, s0.y, 1)); }
                        int n = 0, nw = 0, via = -1; var dbg = new System.Text.StringBuilder(); int dbgN = 0; bool dbgEnd = nm == "T29 alus" || nm == "T10 ots" || nm == "T9 alus" || nm == "T34 ots";
                        bool farOn = !Env.Hide("viibkaugel"); var far = new List<KeyValuePair<float, string>>(); // ilu 57zx (robot 57zw: T5 alus tasku 85 m² – keelatud sammud ainult alguse ümber): tasku kaugeim serv
                        while (q.Count > 0 && n < cap && via < 0)
                        {
                            var cur = q.Dequeue(); if (cur.w == 2) { nw++; continue; } n++; int ix = (int)cur.x, iz = (int)cur.y; float y = cur.z; var from = new Vector3((ix + .5f) * G, y, (iz + .5f) * G); if (vbC != null) vbC.Add(from);
                            via = other(from.x, from.z, y, kv.Key); if (via >= 0) break; // jõudis teise trepini → võrk jätkub
                            for (int dd = 0; dd < 4; dd++)
                            {
                                int jx = ix + (dd == 0 ? 1 : dd == 1 ? -1 : 0), jz = iz + (dd == 2 ? 1 : dd == 3 ? -1 : 0); float cx = (jx + .5f) * G, cz = (jz + .5f) * G;
                                Vector4 sN = Vector4.zero; string whyA = null, whyB = null;
                                if (kWalk)
                                {   // ilu 57zp: Klotsu reegel – Ground + Walk, ka poolel teel
                                    float gy = Ground(new Vector3(cx, y + .5f, cz)); var to2 = new Vector3(cx, gy, cz);
                                    if (Mathf.Abs(gy - y) > .45f) whyA = "Ground " + (gy - y).ToString("+0.00;-0.00");
                                    else if (own(cx, cz, gy)) whyA = "oma trepp";
                                    else { var wr = WalkR(to2, false); if (wr != null) whyA = "Walk: " + wr; }
                                    if (whyA == null)
                                    {
                                        var mid = (from + to2) * .5f; mid.y = Ground(new Vector3(mid.x, Mathf.Max(y, gy) + .5f, mid.z));
                                        if (Mathf.Abs(mid.y - y) > .45f) whyA = "pool Ground " + (mid.y - y).ToString("+0.00;-0.00"); else { var wr = WalkR(mid, false); if (wr != null) whyA = "pool Walk: " + wr; }
                                    }
                                    if (whyA == null) sN = new Vector4(cx, gy, cz, Wet(to2) ? 2 : 1);
                                }
                                if (!kWalk || whyA != null)
                                {   // ilu 57zq (robot 57zp: Ground+Walk üksi 28/82 < vana 36/82): vana reegel (põrkekeha/kõrguskaart + joonkiir) on teine võimalus – sobib kumb tahes
                                    var sB = surf(cx, cz, y);
                                    if (sB.w == 0) whyB = "pinda pole"; else if (Mathf.Abs(sB.y - y) > .45f) whyB = "pind " + (sB.y - y).ToString("+0.00;-0.00"); else if (own(cx, cz, sB.y)) whyB = "oma trepp";
                                    else
                                    {
                                        var to = new Vector3(cx, sB.y, cz); RaycastHit lh;
                                        if (Physics.Linecast(from + Vector3.up * .55f, to + Vector3.up * .55f, out lh, NoTerrain, QueryTriggerInteraction.Ignore) || Physics.Linecast(from + Vector3.up * 1.1f, to + Vector3.up * 1.1f, out lh, NoTerrain, QueryTriggerInteraction.Ignore)) whyB = "kiir " + lh.collider.name;
                                        else sN = sB;
                                    }
                                }
                                if (sN.w == 0)
                                {
                                    if (dbgN < 12 && (dbgEnd || n <= 3)) { dbg.Append(" | ").Append(new Vector3(cx, y, cz).ToString("F1")).Append(": ").Append(whyA ?? "-").Append(" / ").Append(whyB ?? "-"); dbgN++; }
                                    if (farOn && far.Count < 6000) far.Add(new KeyValuePair<float, string>(new Vector2(cx - E.x, cz - E.z).magnitude, new Vector3(cx, y, cz).ToString("F1") + ": " + (whyA ?? "-") + " / " + (whyB ?? "-")));
                                    continue;
                                }
                                long kn = nk(jx, jz, sN.y); if (seen.Contains(kn)) continue;
                                seen.Add(kn); q.Enqueue(new Vector4(jx, jz, sN.y, sN.w));
                            }
                        }
                        float ar = n * G * G; r = via >= 0 ? "viib edasi (T" + via + " juurde, " + ar.ToString("0") + " m² pärast)" : n >= cap ? "viib edasi (≥ " + VB_OK.ToString("0") + " m²)" : "UMMIK (ala " + ar.ToString("0") + " m²" + (nw > 0 ? ", vesi kõrval" : "") + ", teist treppi pole, algus " + new Vector3((ix0 + .5f) * G, s0.y, (iz0 + .5f) * G).ToString("F1") + ")";
                        r += seedNote;
                        if (vbC != null) vbPock[nm] = vbC;
                        if (!vbRaw && r.StartsWith("UMMIK") && (VP_NM.Contains(nm) && !Env.Hide("vaateplats") || VP_AUTO.Contains(nm) && !Env.Hide("vaateplatsid") && !TlHas(nm) && vpOk.Contains(nm))) r = "viib: vaateplats rinnatisega (ala " + ar.ToString("0") + " m², disain 57zy)"; // ilu 57zy: T34 ots = vaateplats (maja ei muudeta), ei loe ummikuks
                        if (r.StartsWith("UMMIK") && dbg.Length > 0) log.Add("[K] viib " + nm + " keelatud sammud:" + dbg);
                        if (r.StartsWith("UMMIK") && farOn && ar >= 8f && far.Count > 0)
                        {
                            far.Sort((x1, x2) => x2.Key.CompareTo(x1.Key)); var sbf = new System.Text.StringBuilder("[K] viib " + nm + " tasku kaugeim serv (" + far.Count + " keelatud sammu):"); int nf = 0; var seenF = new HashSet<string>();
                            foreach (var fk in far) { string k3 = fk.Value.Substring(0, fk.Value.IndexOf(':')); if (!seenF.Add(k3)) continue; sbf.Append(" | ").Append(fk.Key.ToString("0.0")).Append(" m ").Append(fk.Value); if (++nf >= 14) break; }
                            log.Add(sbf.ToString());
                        }
                        if (!vbRaw && r.StartsWith("UMMIK") && (nm == "T9 alus" || nm == "T10 ots" || nm == "T13 alus" || nm == "T34 ots" || nm == "T33 alus" || nm == "T5 alus" || nm == "T27 alus" || nm == "T26 ots" || nm == "T1 ots" || nm == "T24 ots")) log.AddRange(ViibKaart(nm, E, u));
                        if (!vbRaw && r.StartsWith("UMMIK") && nm == "T5 alus") { log.AddRange(ViibKaart("T5 kallas1", new Vector3(-81.5f, E.y, 9f), u)); log.AddRange(ViibKaart("T5 kallas2", new Vector3(-77f, E.y, 15f), u)); log.AddRange(ViibKaart("T5 kallas3", new Vector3(-72f, E.y, 20.5f), u)); log.AddRange(ViibKaart("T5 sild", new Vector3(-70.6f, 21.6f, 23.5f), u)); } // ilu 57zu: kallas 20,6 kanali ääres silla idaotsani (−70…−67, 23) // ilu 57zs: kaart ümber otsa
                    }
                    bool good = r.StartsWith("viib"); if (good) ok++; else um.Add(nm); viib[nm] = r; log.Add("[K] viib " + nm + ": " + r);
                }
            }
            if (vbBig != null)
            {   // ilu 58e (disain tsükkel 2: A* „ei leidnud head ala“ – head alad olid ainult korras otste ≤ 120 m² taskud): kogu käidav võrk korras otste taskutest,
                // sama sammureegel (Ground ± 0,45 + Walk, ka poolel teel; varuks pind + joonkiir), kõik trepikoridorid kinni (nii ei jõua ükski ummik-tasku võrku oma trepi kaudu)
                var swB = System.Diagnostics.Stopwatch.StartNew(); var seenB = new HashSet<long>(); var qB = new Queue<Vector3>();
                System.Func<int, int, float, long> nkB = (ix, iz, y) => ((long)(ix + 4000) * 8000L + (iz + 4000)) * 4000L + Mathf.RoundToInt(y * 2f) + 1000;
                foreach (var c in vbBig) { int ix = Mathf.FloorToInt(c.x / G), iz = Mathf.FloorToInt(c.z / G); if (seenB.Add(nkB(ix, iz, c.y))) qB.Enqueue(new Vector3(ix, c.y, iz)); }
                int nS = vbBig.Count; vbBig.Clear(); int nB = 0;
                while (qB.Count > 0 && nB < VB_BIG)
                {
                    var cur = qB.Dequeue(); nB++; int ix = (int)cur.x, iz = (int)cur.z; float y = cur.y; var from = new Vector3((ix + .5f) * G, y, (iz + .5f) * G); vbBig.Add(from);
                    for (int dd = 0; dd < 4; dd++)
                    {
                        int jx = ix + (dd == 0 ? 1 : dd == 1 ? -1 : 0), jz = iz + (dd == 2 ? 1 : dd == 3 ? -1 : 0); float cx = (jx + .5f) * G, cz = (jz + .5f) * G; Vector4 sN = Vector4.zero;
                        float gy = Ground(new Vector3(cx, y + .5f, cz)); var to2 = new Vector3(cx, gy, cz);
                        if (Mathf.Abs(gy - y) <= .45f && other(cx, cz, gy, -1) < 0 && WalkR(to2, false) == null)
                        {
                            var mid = (from + to2) * .5f; mid.y = Ground(new Vector3(mid.x, Mathf.Max(y, gy) + .5f, mid.z));
                            if (Mathf.Abs(mid.y - y) <= .45f && WalkR(mid, false) == null) sN = new Vector4(cx, gy, cz, Wet(to2) ? 2 : 1);
                        }
                        if (sN.w == 0)
                        {
                            var sB = surf(cx, cz, y);
                            if (sB.w == 1 && Mathf.Abs(sB.y - y) <= .45f && other(cx, cz, sB.y, -1) < 0) { var to = new Vector3(cx, sB.y, cz); if (!Physics.Linecast(from + Vector3.up * .55f, to + Vector3.up * .55f, NoTerrain, QueryTriggerInteraction.Ignore) && !Physics.Linecast(from + Vector3.up * 1.1f, to + Vector3.up * 1.1f, NoTerrain, QueryTriggerInteraction.Ignore)) sN = sB; }
                        }
                        if (sN.w != 1) continue; if (seenB.Add(nkB(jx, jz, sN.y))) qB.Enqueue(new Vector3(jx, sN.y, jz));
                    }
                }
                log.Add("[K] viib suur võrk: " + nS + " algrakust " + nB + " rakku (" + (nB * G * G).ToString("0") + " m²" + (nB >= VB_BIG ? ", piir" : "") + ", " + swB.ElapsedMilliseconds + " ms)");
            }
            log.Add("[K] viib edasi " + ok + "/" + nE + (um.Count > 0 ? " | ei vii: " + string.Join(", ", um) : "") + " (" + sw.ElapsedMilliseconds + " ms)");
            return log;
        }
        /// ilu 57zs (robot): 13×13 ruutu à 0,5 m otsa ümber (read põhjast lõunasse, veerud läänest itta): Ground − otsa y, „·“ = Walk lubab, muidu takistuse 3 tähte; „@“ = ots
        /// ilu 57zw (disain 57zv: y 99 ja y 118 pealtvaated – samal tasandil ummikud T24/T27/T25/T22/T23 ja T1/T26/T25): pealtvaade tasandil Y (põhi üleval, 0,4 m ruut).
        /// Iga trepiotsa (|y − Y| < 3) juurest Klotsu reegliga üleujutus (Ground ± 0,45, Walk; trepikoridorid suletud, v.a oma otsa 1 m) → igal ühendatud alal oma värv.
        /// Hall = pind ilma ühenduseta (heledam = kõrgem), sinine = vesi/sügav, kollane = trepijoon, valge täpp + number = trepiots (a = alus, o = ots). Logi: ala → otsad, pindala.
        public Texture2D Pealt(float Y, List<string> log)
        {
            const float G = .4f; var W = TrepiW(); var ends = new List<KeyValuePair<string, Vector3>>();
            foreach (var kv in W) { var w = kv.Value; if (w.Length < 2) continue; if (Mathf.Abs(w[0].y - Y) < 3f) ends.Add(new KeyValuePair<string, Vector3>(kv.Key + "a", w[0])); if (Mathf.Abs(w[w.Length - 1].y - Y) < 3f) ends.Add(new KeyValuePair<string, Vector3>(kv.Key + "o", w[w.Length - 1])); }
            if (ends.Count == 0) { log.Add("[K] pealt y " + Y + ": otsi pole"); return null; }
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var e in ends) { x0 = Mathf.Min(x0, e.Value.x); x1 = Mathf.Max(x1, e.Value.x); z0 = Mathf.Min(z0, e.Value.z); z1 = Mathf.Max(z1, e.Value.z); }
            x0 -= 20; x1 += 20; z0 -= 20; z1 += 20; int nx = Mathf.Min(700, Mathf.CeilToInt((x1 - x0) / G)), nz = Mathf.Min(700, Mathf.CeilToInt((z1 - z0) / G));
            var comp = new int[nx, nz]; var hy = new float[nx, nz]; for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { hy[i, j] = float.NaN; }
            System.Func<int, int, float, float> gnd = (i, j, y) => Ground(new Vector3(x0 + (i + .5f) * G, y + .5f, z0 + (j + .5f) * G));
            System.Func<float, float, float, string, bool> corridor = (x, z, y, self) =>
            {   // trepikoridor (keskjoonest < 1,2 m, ±1 m), v.a oma otsa 1 m
                foreach (var kv in W)
                {
                    var w = kv.Value;
                    for (int i = 0; i + 1 < w.Length; i++)
                    {
                        var a = w[i]; var d = w[i + 1] - a; if (Mathf.Abs(x - a.x) > 3f + Mathf.Abs(d.x) || Mathf.Abs(z - a.z) > 3f + Mathf.Abs(d.z)) continue; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                        var ap = new Vector2(x - a.x, z - a.z); float f = Vector2.Dot(ap, ab) / l2; if (f < 0 || f > 1) continue; float ly = a.y + d.y * f; if ((ap - ab * f).sqrMagnitude >= 1.2f * 1.2f || Mathf.Abs(y - ly) > 1f) continue;
                        if (Mathf.Min(Mathf.Abs(ly - w[0].y), Mathf.Abs(ly - w[w.Length - 1].y)) > .45f) return true; // ilu 57zw2 (robot 57zw: alad 2–5 m² – otsa ümber 1,2 m ring oli kinni): suletud ainult trepi osa, mis on mõlemast otsast > 0,45 m kõrgusel
                    }
                }
                return false;
            };
            int nc = 0; var cArea = new List<int>(); var cEnds = new List<string>(); var endC = new Dictionary<string, int>();
            foreach (var e in ends)
            {
                if (endC.ContainsKey(e.Key)) continue; int si = -1, sj = -1; float sy = 0;
                foreach (float dist in new[] { .6f, 1f, 1.5f }) { if (si >= 0) break; for (int a = 0; a < 12 && si < 0; a++) { var dir = Quaternion.Euler(0, a * 30f, 0) * Vector3.forward; var q = e.Value + dir * dist; int i = Mathf.FloorToInt((q.x - x0) / G), j = Mathf.FloorToInt((q.z - z0) / G); if (i < 0 || j < 0 || i >= nx || j >= nz) continue; float g = gnd(i, j, e.Value.y); if (Mathf.Abs(g - e.Value.y) > .5f || corridor(x0 + (i + .5f) * G, z0 + (j + .5f) * G, g, e.Key) || WalkR(new Vector3(x0 + (i + .5f) * G, g, z0 + (j + .5f) * G), false) != null) continue; si = i; sj = j; sy = g; } }
                if (si < 0) { endC[e.Key] = 0; continue; }
                if (comp[si, sj] > 0) { endC[e.Key] = comp[si, sj]; cEnds[comp[si, sj] - 1] += " T" + e.Key; continue; }
                nc++; cArea.Add(0); cEnds.Add("T" + e.Key); endC[e.Key] = nc; var qu = new Queue<Vector3Int>(); comp[si, sj] = nc; hy[si, sj] = sy; qu.Enqueue(new Vector3Int(si, sj, 0)); int n = 0;
                while (qu.Count > 0 && n < 60000)
                {
                    var c = qu.Dequeue(); n++; float y = hy[c.x, c.y];
                    for (int dd = 0; dd < 4; dd++)
                    {
                        int i = c.x + (dd == 0 ? 1 : dd == 1 ? -1 : 0), j = c.y + (dd == 2 ? 1 : dd == 3 ? -1 : 0); if (i < 0 || j < 0 || i >= nx || j >= nz || comp[i, j] != 0) continue;
                        float g = gnd(i, j, y); if (Mathf.Abs(g - y) > .45f || Mathf.Abs(g - Y) > 6f) continue; var p = new Vector3(x0 + (i + .5f) * G, g, z0 + (j + .5f) * G);
                        if (corridor(p.x, p.z, g, e.Key) || Wet(p) || WalkR(p, false) != null) continue;
                        comp[i, j] = nc; hy[i, j] = g; qu.Enqueue(new Vector3Int(i, j, 0));
                    }
                }
                cArea[nc - 1] = n;
            }
            int nPale = 0;
            if (!Env.Hide("pealtpiir"))
            {   // ilu 57zx (disain 57zw: „rõnga katkestused“): iga kahe ala vahel ≤ 6 m – lähim paar ääreruute ja sirgel vahel iga 0,4 m: kõrgus Y suhtes + Walk põhjus
                var bd = new List<Vector3Int>[nc + 1]; for (int c = 1; c <= nc; c++) bd[c] = new List<Vector3Int>();
                for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { int c = comp[i, j]; if (c <= 0) continue; bool edge = false; for (int dd = 0; dd < 4 && !edge; dd++) { int a2 = i + (dd == 0 ? 1 : dd == 1 ? -1 : 0), b2 = j + (dd == 2 ? 1 : dd == 3 ? -1 : 0); if (a2 < 0 || b2 < 0 || a2 >= nx || b2 >= nz || comp[a2, b2] != c) edge = true; } if (edge) bd[c].Add(new Vector3Int(i, j, 0)); }
                for (int c1 = 1; c1 <= nc; c1++) for (int c2 = c1 + 1; c2 <= nc; c2++)
                    {
                        float best = 1e9f; Vector3Int A = default(Vector3Int), B = default(Vector3Int);
                        foreach (var a in bd[c1]) foreach (var b in bd[c2]) { float dq = (a - b).sqrMagnitude; if (dq < best) { best = dq; A = a; B = b; } }
                        float dist = Mathf.Sqrt(best) * G; if (dist > (Env.Hide("pealt15") ? 6f : 15f)) continue; // ilu 57zy (disain 57zx): 6 → 15 m, lipp pealt15
                        var pa = new Vector3(x0 + (A.x + .5f) * G, hy[A.x, A.y], z0 + (A.y + .5f) * G); var pb = new Vector3(x0 + (B.x + .5f) * G, hy[B.x, B.y], z0 + (B.y + .5f) * G);
                        var sbg = new System.Text.StringBuilder("[K] pealt y " + Y + " piir ala " + c1 + " (" + cEnds[c1 - 1].Trim() + ") ↔ ala " + c2 + " (" + cEnds[c2 - 1].Trim() + "): " + dist.ToString("0.0") + " m " + pa.ToString("F1") + " → " + pb.ToString("F1") + " |");
                        int ns = Mathf.Max(1, Mathf.CeilToInt(dist / G)); float yPrev = pa.y; string tk0 = null; int tkN = 0;
                        for (int q = 1; q <= ns; q++)
                        {   // ilu 57zy: sama põhjus järjest → „×n“ (15 m rida lühemaks)
                            string tk = null;
                            if (q < ns)
                            {
                                var pq = Vector3.Lerp(pa, pb, q / (float)ns); float g = Ground(new Vector3(pq.x, yPrev + .5f, pq.z)); var w0 = WalkR(new Vector3(pq.x, g, pq.z), true);
                                tk = (g - Y).ToString("+0.0;-0.0") + (Mathf.Abs(g - yPrev) > .45f ? "!aste " + (g - yPrev).ToString("+0.0;-0.0") : "") + (w0 != null ? " " + (w0.Length > 60 ? w0.Substring(0, 60) : w0) : " ok");
                                if (Mathf.Abs(g - yPrev) <= .6f) yPrev = g;
                            }
                            if (tk != null && tk == tk0) { tkN++; continue; }
                            if (tk0 != null) sbg.Append(' ').Append(tk0).Append(tkN > 1 ? " ×" + tkN : "").Append(';');
                            tk0 = tk; tkN = 1;
                        }
                        log.Add(sbg.ToString());
                    }
            }
            var tx = new Texture2D(nx, nz, TextureFormat.RGB24, false); var px = new Color32[nx * nz];
            var pal = new[] { new Color32(80, 200, 90, 255), new Color32(230, 120, 40, 255), new Color32(70, 140, 240, 255), new Color32(220, 70, 200, 255), new Color32(40, 200, 200, 255), new Color32(240, 210, 60, 255), new Color32(160, 100, 230, 255), new Color32(230, 70, 70, 255), new Color32(140, 200, 60, 255), new Color32(255, 160, 160, 255) };
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                {
                    Color32 col; if (comp[i, j] > 0) col = pal[(comp[i, j] - 1) % pal.Length];
                    else { float g = gnd(i, j, Y + 3f); float d = g - Y; var p = new Vector3(x0 + (i + .5f) * G, g, z0 + (j + .5f) * G); if (Wet(p) || d < -6f) col = new Color32(40, 60, 110, 255); else if (Mathf.Abs(d) <= 1.5f && WalkR(p, false) == null) { col = new Color32(200, 225, 200, 255); nPale++; } else { byte b = (byte)Mathf.Clamp(110 + d * 12f, 40, 230); col = new Color32(b, b, b, 255); } } // ilu 57zx: kahvatu roheline = käidav, aga ühegi trepiotsaga ühendamata
                    px[j * nx + i] = col;
                }
            System.Action<float, float, Color32> dot = (x, z, cl) => { int i = Mathf.FloorToInt((x - x0) / G), j = Mathf.FloorToInt((z - z0) / G); if (i >= 0 && j >= 0 && i < nx && j < nz) px[j * nx + i] = cl; };
            foreach (var kv in W) { var w = kv.Value; for (int i = 0; i + 1 < w.Length; i++) { float L = Vector3.Distance(w[i], w[i + 1]); for (float f = 0; f <= L; f += G * .5f) { var q = Vector3.Lerp(w[i], w[i + 1], f / Mathf.Max(.01f, L)); if (Mathf.Abs(q.y - Y) < 8f) dot(q.x, q.z, new Color32(250, 230, 40, 255)); } } }
            // 3×5 numbrid + a/o (skaala 2) otsa kõrvale
            var FN = new Dictionary<char, string> { { '0', "111101101101111" }, { '1', "010110010010111" }, { '2', "111001111100111" }, { '3', "111001111001111" }, { '4', "101101111001001" }, { '5', "111100111001111" }, { '6', "111100111101111" }, { '7', "111001010010010" }, { '8', "111101111101111" }, { '9', "111101111001111" }, { 'a', "000011101101011" }, { 'o', "000111101101111" } };
            foreach (var e in ends)
            {
                int ci = Mathf.FloorToInt((e.Value.x - x0) / G), cj = Mathf.FloorToInt((e.Value.z - z0) / G); bool lv = Mathf.Abs(e.Value.y - Y) < 1.5f;
                for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++) if (a * a + b * b <= 9) { int i = ci + a, j = cj + b; if (i >= 0 && j >= 0 && i < nx && j < nz) px[j * nx + i] = a * a + b * b >= 5 ? new Color32(0, 0, 0, 255) : lv ? new Color32(255, 255, 255, 255) : new Color32(255, 100, 255, 255); }
                int ox = ci + 5, oy = cj + 4;
                foreach (char ch in e.Key) { string bm; if (!FN.TryGetValue(ch, out bm)) continue; for (int r = 0; r < 5; r++) for (int cc = 0; cc < 3; cc++) if (bm[r * 3 + cc] == '1') for (int s2 = 0; s2 < 4; s2++) { int i = ox + cc * 2 + (s2 & 1), j = oy + (4 - r) * 2 + (s2 >> 1); if (i >= 0 && j >= 0 && i < nx && j < nz) px[j * nx + i] = new Color32(0, 0, 0, 255); } ox += 8; }
            }
            tx.SetPixels32(px); tx.Apply(false);
            log.Add("[K] pealt y " + Y + ": x " + x0.ToString("0") + "…" + x1.ToString("0") + ", z " + z0.ToString("0") + "…" + z1.ToString("0") + " (põhi üleval, 1 px = 0,4 m, " + nx + "×" + nz + "), otsi " + ends.Count + ", alasid " + nc + ", käidav aga ühendamata (kahvatu roheline) " + (nPale * G * G).ToString("0") + " m² | hall = pind ilma käiduta (heledam = kõrgem), sinine = vesi/sügav");
            for (int c = 0; c < nc; c++) log.Add("[K] pealt y " + Y + " ala " + (c + 1) + " (" + pal[c % pal.Length].r + "," + pal[c % pal.Length].g + "," + pal[c % pal.Length].b + "): " + (cArea[c] * G * G).ToString("0") + " m²" + (cArea[c] >= 60000 ? "+" : "") + " | otsad " + cEnds[c]);
            foreach (var e in ends) if (endC[e.Key] == 0) log.Add("[K] pealt y " + Y + " T" + e.Key + " " + e.Value.ToString("F1") + ": otsa kõrval käidavat pinda pole");
            return tx;
        }
        List<string> ViibKaart(string nm, Vector3 E, Vector3 u)
        {
            var o = new List<string> { "[K] kaart " + nm + " ots " + E.ToString("F2") + " suund " + u.ToString("F2") + " | x " + (E.x - 3).ToString("0.0") + "…" + (E.x + 3).ToString("0.0") + ", z ülalt " + (E.z + 3).ToString("0.0") };
            for (int r = 6; r >= -6; r--)
            {
                var sb = new System.Text.StringBuilder("[K] kaart " + nm + " z " + (E.z + r * .5f).ToString("0.0") + ":");
                for (int c = -6; c <= 6; c++)
                {
                    var p = new Vector3(E.x + c * .5f, E.y, E.z + r * .5f); if (r == 0 && c == 0) { sb.Append("     @"); continue; }
                    float gy = Ground(new Vector3(p.x, E.y + 1.2f, p.z)); float dy = gy - E.y; string wr = Mathf.Abs(dy) < 3f ? WalkR(new Vector3(p.x, gy, p.z), false) : null;
                    string tag = wr == null ? "·" : wr.Contains("kiir ") ? wr.Substring(wr.IndexOf("kiir ") + 5, Mathf.Min(3, wr.Length - wr.IndexOf("kiir ") - 5)) : wr.Substring(0, Mathf.Min(3, wr.Length));
                    sb.Append(' ').Append(Mathf.Abs(dy) >= 9.95f ? (dy > 0 ? " +++" : " ---") : dy.ToString("+0.0;-0.0").PadLeft(4)).Append(tag.Length > 0 ? tag.Substring(0, 1) : "·");
                }
                o.Add(sb.ToString());
            }
            return o;
        }
        public string OtsKontroll(int ti, int end, out Vector3 E, out Vector3 u)
        {
            bool nr0 = noRidge; noRidge = true; try { return OtsKontroll0(ti, end, out E, out u); } finally { noRidge = nr0; }
        }
        /// ilu 56r: harjareegel (harjaei) on ainult kõndimiseks – otste küpsetus ja pindala nagu enne (56q: trepiotsad 70 → 65)
        bool noRidge;
        string OtsKontroll0(int ti, int end, out Vector3 E, out Vector3 u)
        {
            var w = TrepiW()[ti]; E = end == 0 ? w[0] : w[w.Length - 1]; var P = end == 0 ? w[1] : w[w.Length - 2]; u = E - P; u.y = 0; u.Normalize(); var sd = new Vector3(-u.z, 0, u.x);
            float hw = TreadHalf(E - u * .3f, sd); var bad = new List<string>();
            const float G = .3f; var seen = new HashSet<long>(); var q = new Queue<Vector3>(); var s0 = E - u * .2f; s0.y = Ground(new Vector3(s0.x, E.y + .5f, s0.z)); q.Enqueue(s0); seen.Add(0); int outC = 0;
            var E0 = E; System.Func<Vector3, long> key = p => (long)Mathf.RoundToInt((p.x - E0.x) / G) * 100000 + Mathf.RoundToInt((p.z - E0.z) / G);
            seen.Clear(); seen.Add(key(s0));
            while (q.Count > 0 && seen.Count < 2500)
            {
                var p = q.Dequeue(); if (!InStair(p, hw + .2f)) outC++;
                foreach (var dd in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    var n = p + dd * G; if (new Vector2(n.x - E.x, n.z - E.z).magnitude > 6f) continue; long kk = key(n); if (seen.Contains(kk)) continue;
                    n.y = Ground(new Vector3(n.x, p.y + .6f, n.z)); if (n.y - p.y > .7f || p.y - n.y > 1.3f || !Walk(n)) continue;
                    seen.Add(kk); q.Enqueue(n);
                }
            }
            float area = outC * G * G; if (area < 3f) bad.Add("lahtine (" + area.ToString("0.0") + " m²)");
            RaycastHit h; var o = E + u * .4f; o.y = E.y + .3f; float y2 = M.GroundY(o); if (Physics.Raycast(o, Vector3.down, out h, 40f, NoTerrain, QueryTriggerInteraction.Ignore)) y2 = Mathf.Max(y2, h.point.y);
            if (E.y - y2 > .45f && area < 3f) bad.Add("õhus (" + (E.y - y2).ToString("0.0") + " m tühi)");
            if (end == 0 && Wet(E + u * .6f)) bad.Add("algab veest");
            return bad.Count == 0 ? "OK (" + area.ToString("0") + " m²)" : string.Join(", ", bad);
        }
        /// robot: trepi avatud servad ilma äriseta (iga 1 m lõigul: väljas serva taga > 0,7 m langus ja külgkiir 0,5 m kõrgusel ei taba midagi)
        public int AarisPuudu(int ti)
        {
            var w = TrepiW()[ti]; int n = 0;
            for (int i = 0; i + 1 < w.Length; i++)
            {
                var d = w[i + 1] - w[i]; float L = new Vector2(d.x, d.z).magnitude; if (L < .3f) continue; var u = new Vector3(d.x, 0, d.z) / L; var sd = new Vector3(-u.z, 0, u.x);
                for (float f = .5f / L; f < 1; f += 1f / L)
                {
                    var c = Vector3.Lerp(w[i], w[i + 1], f); float hw = TreadHalf(c, sd);
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        var o = c + sd * sg * (hw + .45f); if (InStair(o, .9f)) continue; float g = Ground(new Vector3(o.x, c.y + .5f, o.z)); if (c.y - g < .7f) continue;
                        if (Physics.Raycast(c + Vector3.up * .5f, sd * sg, hw + .6f, NoTerrain, QueryTriggerInteraction.Ignore)) continue;
                        n++;
                    }
                }
            }
            return n;
        }
        // ---------- ilu 44c (Ott 20.11 „kosk voolab osades kohtades trepi peale“) ----------
        /// Kose (vahu) võrk, mis lõikub trepi koridoriga (keskjoonest < 1,8 m, astmest −0,3 … +2,5 m): vesi läheb kanali otsast kivikaane all truupi
        /// ja tuleb välja trepi välisseinast kivirennist – võrk nihutatakse trepist välja (välispool = madalam maa), ülaots langetatakse trepi alla
        /// (min astmekõrgus kose kohal − 0,6 m). Lipp -kpeida kosktrepp. Logi „kosk <nimi> trepil Tn (y …)“.
        readonly List<Vector3[]> koskW = new List<Vector3[]>(); readonly List<string> koskNm = new List<string>();
        void KoskSnap()
        {   // ilu 45: kose tipud maailmas enne staatilist liitmist (robot luges hiljem „Combined Mesh“ tippe → 31 viga, punane tekst piltidel)
            foreach (var mf in koskMF)
            {
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || koskNm.Contains(mf.name + "#" + mf.GetInstanceID())) continue;
                var vw = new List<Vector3>(); mf.sharedMesh.GetVertices(vw); for (int i = 0; i < vw.Count; i++) vw[i] = mf.transform.TransformPoint(vw[i]);
                koskW.Add(vw.ToArray()); koskNm.Add(mf.name + "#" + mf.GetInstanceID());
            }
        }
        readonly List<MeshFilter> koskMF = new List<MeshFilter>(); public readonly List<Vector3[]> koskKoht = new List<Vector3[]>(); readonly List<Vector3> rennV = new List<Vector3>(); readonly List<int> rennT = new List<int>(); readonly List<Vector2> rennU = new List<Vector2>(); readonly List<Vector3> rennN = new List<Vector3>(); // koskKoht (robot): [kose kese, välissuund]
        /// world punkt trepi koridoris → trepi number, astme kõrgus, lõigu külgsuund, külgnihe; −1 = ei
        static int KeepT(int a, int b, int c, List<int> t) { t.Add(a); t.Add(b); t.Add(c); return 0; }
        /// ilu 49: kaigu kolmnurk – kui mõni proovipunkt (6×6 baritsentriline võre) on trepi kehas, tükeldatakse 4-ks (kuni 4 korda / serv ≤ 0,3 m), trepi kehas tükid jäävad ära
        int KaikCut(int a, int b, int c, int dep, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr, List<Vector3> sg, float hw = 1.15f, float ylo = -.25f)
        {
            bool hit = false; Vector3 A = v[a], B = v[b], C = v[c]; int ns = dep == 0 ? 6 : 3;
            for (int i = 0; i <= ns && !hit; i++) for (int j = 0; i + j <= ns && !hit; j++) if (StairBody(A + (B - A) * ((float)i / ns) + (C - A) * ((float)j / ns), hw, sg, ylo)) hit = true;
            if (!hit) { t.Add(a); t.Add(b); t.Add(c); return 0; }
            float e = Mathf.Max((B - A).magnitude, Mathf.Max((C - B).magnitude, (A - C).magnitude));
            if (dep >= 3 || e < .4f)
            {
                var cc = (A + B + C) / 3f; if (StairBody(cc, hw, sg, ylo)) return 1;
                t.Add(a); t.Add(b); t.Add(c); return 0;
            }
            System.Func<int, int, int> mid = (x, y) => { v.Add((v[x] + v[y]) * .5f); uv.Add((uv[x] + uv[y]) * .5f); nr.Add((nr[x] + nr[y]).normalized); return v.Count - 1; };
            int ab = mid(a, b), bc = mid(b, c), ca = mid(c, a);
            return KaikCut(a, ab, ca, dep + 1, v, t, uv, nr, sg, hw, ylo) + KaikCut(ab, b, bc, dep + 1, v, t, uv, nr, sg, hw, ylo) + KaikCut(ca, bc, c, dep + 1, v, t, uv, nr, sg, hw, ylo) + KaikCut(ab, bc, ca, dep + 1, v, t, uv, nr, sg, hw, ylo);
        }
        /// ilu 47: p on mõne trepi kehas (külg ≤ hw keskjoonest, kõrgus trepijoonest −0,25 … +2,4 m); ilu 50: ainult eelvalitud lõigud (sg), kiire
        static bool StairBody(Vector3 p, float hw, List<Vector3> sg, float ylo = -.25f)
        {
            for (int i = 0; i + 1 < sg.Count; i += 2)
            {
                var a = sg[i]; var d = sg[i + 1]; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude;
                var ap = new Vector2(p.x - a.x, p.z - a.z); float f = Vector2.Dot(ap, ab) / l2; if (f < -.25f || f > 1.25f) continue; f = Mathf.Clamp01(f);
                float y = a.y + d.y * f; if ((ap - ab * f).sqrMagnitude < hw * hw && p.y > y + ylo && p.y < y + 2.4f) return true;
            }
            return false;
        }
        /// trepilõigud (a, suund) kasti b lähedal (xz varu m)
        List<Vector3> StairSegs(Bounds b, float m)
        {
            var r = new List<Vector3>(); b.Expand(new Vector3(m * 2, 6, m * 2));
            foreach (var kv in TrepiW())
            {
                var w = kv.Value;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var d = w[i + 1] - w[i]; if (new Vector2(d.x, d.z).sqrMagnitude < 1e-4f) continue;
                    var sb = new Bounds(w[i], Vector3.zero); sb.Encapsulate(w[i + 1]); if (!sb.Intersects(b)) continue; r.Add(w[i]); r.Add(d);
                }
            }
            return r;
        }
        int KoskHit(Vector3 p, out float ty, out Vector3 sd, out float lat)
        {
            ty = 0; sd = Vector3.zero; lat = 0;
            foreach (var kv in TrepiW())
            {
                var w = kv.Value;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                    var ap = new Vector2(p.x - a.x, p.z - a.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / l2); float y = a.y + d.y * f; var r = ap - ab * f;
                    if (r.sqrMagnitude < 1.8f * 1.8f && p.y > y - .3f && p.y < y + 2.5f) { ty = y; var u = ab.normalized; sd = new Vector3(-u.y, 0, u.x); lat = Vector2.Dot(r, new Vector2(sd.x, sd.z)); return kv.Key; }
                }
            }
            return -1;
        }
        void KoskTrepp(Mesh m, Transform tr)
        {
            koskMF.Add(tr.GetComponent<MeshFilter>());
            if (Env.Hide("kosktrepp")) { var b0 = m.bounds; var cw = tr.TransformPoint(b0.center); float t0, l0; Vector3 s0; foreach (var v0 in m.vertices) if (KoskHit(tr.TransformPoint(v0), out t0, out s0, out l0) >= 0) { koskKoht.Add(new[] { cw, s0 }); break; } return; }
            var vs = m.vertices; var wv = new Vector3[vs.Length]; for (int i = 0; i < vs.Length; i++) wv[i] = tr.TransformPoint(vs[i]);
            int hitT = -1; float tyMin = 1e9f; Vector3 sd = Vector3.zero; float latS = 0; int nh = 0;
            foreach (var p in wv) { float ty, lat; Vector3 s; int t = KoskHit(p, out ty, out s, out lat); if (t < 0) continue; if (hitT < 0) { hitT = t; sd = s; } nh++; latS += lat; }
            if (hitT < 0) return;
            // trepi kõrgus kogu kose jalajäljel (ka seal, kus vesi praegu on trepist kõrgemal/madalamal)
            var w = TrepiW()[hitT]; float yTop0 = -1e9f; Vector3 lip = Vector3.zero; int nl = 0;
            foreach (var p in wv) if (p.y > yTop0 - .01f) { if (p.y > yTop0 + .01f) { lip = Vector3.zero; nl = 0; } yTop0 = Mathf.Max(yTop0, p.y); lip += p; nl++; }
            lip /= Mathf.Max(1, nl);
            foreach (var p in wv)
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue;
                    var ap = new Vector2(p.x - a.x, p.z - a.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / l2); if ((ap - ab * f).sqrMagnitude < 2.2f * 2.2f) tyMin = Mathf.Min(tyMin, a.y + d.y * f);
                }
            var c = Vector3.zero; foreach (var p in wv) c += p; c /= wv.Length;
            float gp = M.GroundY(c + sd * 3f), gm = M.GroundY(c - sd * 3f); var outD = gp < gm ? sd : -sd; float lat0 = Vector3.Dot(new Vector3(c.x - w[0].x, 0, c.z - w[0].z), outD);
            // lähim punkt trepi keskjoonel kose keskme suhtes
            float best = 1e9f; Vector3 cl = c; for (int i = 0; i + 1 < w.Length; i++) { var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue; var ap = new Vector2(c.x - a.x, c.z - a.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / l2); var q = a + d * f; float dd = new Vector2(q.x - c.x, q.z - c.z).sqrMagnitude; if (dd < best) { best = dd; cl = q; } }
            float latC = Vector3.Dot(new Vector3(c.x - cl.x, 0, c.z - cl.z), outD);
            // kose sügavus välissuunas (paksus)
            float dmin = 1e9f, dmax = -1e9f; foreach (var p in wv) { float x = Vector3.Dot(new Vector3(p.x - cl.x, 0, p.z - cl.z), outD); dmin = Mathf.Min(dmin, x); dmax = Mathf.Max(dmax, x); }
            float shift = 1.85f - dmin; var S = outD * shift; float yTop = tyMin - .6f, yMin = 1e9f; foreach (var p in wv) yMin = Mathf.Min(yMin, p.y);
            if (yMin > yTop - 1f) yTop = 1e9f; // kosk on kogu ulatuses trepist kõrgemal → ainult nihe välja
            for (int i = 0; i < wv.Length; i++) { var p = wv[i]; if (p.y > yTop) p.y = yTop; p += S; vs[i] = tr.InverseTransformPoint(p); }
            m.vertices = vs; m.RecalculateBounds(); // ilu 46: normaalid jäävad FallMesh'i omad
            // renn trepi välisseinas (kivist, 0,55 m välja) + kanali otsale kivikaas (truubi suu)
            float wmin = 1e9f, wmax = -1e9f; var ud = new Vector3(outD.z, 0, -outD.x); foreach (var p in wv) { float x = Vector3.Dot(p - c, ud); wmin = Mathf.Min(wmin, x); wmax = Mathf.Max(wmax, x); }
            float hwid = (wmax - wmin) * .5f + .2f; var cm = c + ud * ((wmin + wmax) * .5f); var R0 = new Vector3(cl.x, 0, cl.z) + new Vector3(cm.x - c.x, 0, cm.z - c.z) + outD * 1.3f;
            var R1 = R0 + outD * (dmin + shift - 1.3f + .35f);
            if (yTop < 1e8f) {
            Block(new[] { R0 - ud * hwid, R0 + ud * hwid, R1 + ud * hwid, R1 - ud * hwid }, new[] { yTop + .05f, yTop + .05f, yTop + .05f, yTop + .05f }, .28f, rennV, rennT, rennU, rennN);
            foreach (int sg in new[] { -1, 1 }) Block(new[] { R0 + ud * sg * hwid, R0 + ud * sg * (hwid - .12f), R1 + ud * sg * (hwid - .12f), R1 + ud * sg * hwid }, new[] { yTop + .3f, yTop + .3f, yTop + .3f, yTop + .3f }, .3f, rennV, rennT, rennU, rennN);
            }
            bool kaas = yTop < 1e8f && yTop0 - yTop > 1.5f;
            if (kaas && !Env.Hide("rennkaas"))
            {   // ilu 47: kivikaas ei tohi olla trepi/silla käiguruumis (T9 sild: „kosk_renn 0,43 m ees“ 0,8/1,2 m kõrgusel)
                var K0 = new Vector3(lip.x, yTop0 + .1f, lip.z) + outD * .25f; float t0, l0; Vector3 s0;
                foreach (float f in new[] { 0f, .55f, 1.1f }) foreach (float g in new[] { -1f, 0f, 1f })
                        if (kaas && KoskHit(K0 - outD * f + ud * g * hwid, out t0, out s0, out l0) >= 0) { kaas = false; Debug.Log("[K] kosk " + tr.name + ": kivikaas jäi ära (trepi käiguruumis, trepp y " + t0.ToString("0.0") + ")"); }
            }
            if (kaas)
            {   // kanali ots kose algses ülaservas: kivikaas + küljed (vesi läheb truupi)
                var L0 = new Vector3(lip.x, 0, lip.z) + outD * .25f; var L1 = L0 - outD * 1.1f;
                Block(new[] { L0 - ud * hwid, L0 + ud * hwid, L1 + ud * hwid, L1 - ud * hwid }, new[] { yTop0 + .55f, yTop0 + .55f, yTop0 + .55f, yTop0 + .55f }, .2f, rennV, rennT, rennU, rennN);
                foreach (int sg in new[] { -1, 1 }) Block(new[] { L0 + ud * sg * hwid, L0 + ud * sg * (hwid - .15f), L1 + ud * sg * (hwid - .15f), L1 + ud * sg * hwid }, new[] { yTop0 + .36f, yTop0 + .36f, yTop0 + .36f, yTop0 + .36f }, .6f, rennV, rennT, rennU, rennN);
            }
            koskKoht.Add(new[] { c, outD });
            Debug.Log("[K] kosk " + tr.name + " trepil T" + hitT + " (y " + tyMin.ToString("0.0") + "…" + yTop0.ToString("0.0") + ", " + nh + " tippu): nihutatud " + shift.ToString("0.0") + " m trepist välja, ülaots " + yTop.ToString("0.0") + " (renn trepi seinas, kanali otsal kivikaas)");
        }
        void KoskRenn()
        {
            if (rennV.Count == 0) return;
            var m = new Mesh { name = "kosk_renn", indexFormat = IndexFormat.UInt32 }; m.SetVertices(rennV); m.SetNormals(rennN); m.SetUVs(0, rennU); m.SetTriangles(rennT, 0); m.RecalculateBounds(); m.RecalculateTangents();
            var go = new GameObject("kosk_renn"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = stairStone != null ? stairStone : cobble; mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = m;
        }
        /// robot: kose tipud trepi koridoris (pärast parandust) – „kosk Kn trepil Tm (y …)“
        public int KoskTrepil(List<string> info)
        {
            int n = 0;
            for (int i = 0; i < koskW.Count; i++)
            {
                int t = -1; float ty = 0;
                foreach (var p in koskW[i]) { float y, lat; Vector3 s; t = KoskHit(p, out y, out s, out lat); if (t >= 0) { ty = y; break; } }
                if (t >= 0) { n++; info.Add("kosk " + koskNm[i].Split('#')[0] + " trepil T" + t + " (y " + ty.ToString("0.0") + ")"); }
            }
            return n;
        }
        static bool LkInside(LkVol g, Vector3 p) { for (int k = 0; k < 6; k++) if (Vector3.Dot(g.n[k], p) - g.c[k] > 0) return false; return true; }
        /// rinnatise pühkimine: profiil (külg-, kõrgusnihe trepijoonest) ümardatud pealisega, iga serv oma tippudega (sujuvad normaalid), otsad kinni
        static readonly Vector2[] AA_P = { new Vector2(.15f, -AA_BOT), new Vector2(.15f, AA_H - .11f), new Vector2(.12f, AA_H - .04f), new Vector2(.06f, AA_H - .005f), new Vector2(0, AA_H), new Vector2(-.06f, AA_H - .005f), new Vector2(-.12f, AA_H - .04f), new Vector2(-.15f, AA_H - .11f), new Vector2(-.15f, -AA_BOT) };
        static readonly Vector2[] AA_N = { new Vector2(1, 0), new Vector2(1, .05f), new Vector2(.75f, .65f), new Vector2(.3f, .95f), new Vector2(0, 1), new Vector2(-.3f, .95f), new Vector2(-.75f, .65f), new Vector2(-1, .05f), new Vector2(-1, 0) };
        static void AarisSweep(List<Vector3> run, Vector3 side, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            int n = run.Count, np = AA_P.Length; var acc = new float[n]; for (int k = 1; k < n; k++) acc[k] = acc[k - 1] + (run[k] - run[k - 1]).magnitude;
            var pl = new float[np]; for (int j = 1; j < np; j++) pl[j] = pl[j - 1] + (AA_P[j] - AA_P[j - 1]).magnitude;
            var u = run[n - 1] - run[0]; u.y = 0; u.Normalize();
            var SV = new Vector3[n]; var T0 = run[Mathf.Min(1, n - 1)] - run[0]; float sgn = Mathf.Sign(Vector3.Dot(side, new Vector3(-T0.z, 0, T0.x))); if (sgn == 0) sgn = 1;
            for (int k = 0; k < n; k++)
            {   // ilu 44e: külg iga punkti puutuja järgi (jooks võib pöörata), nurgas kaldlõige
                var tg = run[Mathf.Min(n - 1, k + 1)] - run[Mathf.Max(0, k - 1)]; tg.y = 0; if (tg.sqrMagnitude < 1e-6f) tg = u; tg.Normalize();
                SV[k] = new Vector3(-tg.z, 0, tg.x) * sgn;
            }
            System.Func<int, int, Vector3> P = (k, j) => new Vector3(run[k].x, run[k].y + AA_P[j].y, run[k].z) + SV[k] * AA_P[j].x;
            System.Func<int, int, Vector3> NK = (k, j) => (SV[k] * AA_N[j].x + Vector3.up * AA_N[j].y).normalized;
            for (int j = 0; j + 1 < np; j++)
            {
                int b0 = v.Count;
                for (int k = 0; k < n; k++)
                    for (int jj = j; jj <= j + 1; jj++) { v.Add(P(k, jj)); nr.Add(NK(k, jj)); uv.Add(new Vector2(acc[k] * .455f, pl[jj] * .455f)); }
                for (int k = 0; k + 1 < n; k++)
                {
                    int q0 = b0 + k * 2, q1 = q0 + 1, q2 = q0 + 3, q3 = q0 + 2; // (k,j) (k,j+1) (k+1,j+1) (k+1,j)
                    var fn = Vector3.Cross(v[q1] - v[q0], v[q2] - v[q0]); bool flip = Vector3.Dot(fn, nr[q0] + nr[q1]) < 0;
                    if (flip) { t.Add(q0); t.Add(q2); t.Add(q1); t.Add(q0); t.Add(q3); t.Add(q2); } else { t.Add(q0); t.Add(q1); t.Add(q2); t.Add(q0); t.Add(q2); t.Add(q3); }
                }
            }
            for (int e = 0; e < 2; e++)
            {   // otsakaas (kumer profiil → lehvik)
                int k = e == 0 ? 0 : n - 1; var on = new Vector3(SV[k].z, 0, -SV[k].x) * sgn; if (e == 0) on = -on; int b0 = v.Count;
                for (int j = 0; j < np; j++) { var p = P(k, j); v.Add(p); nr.Add(on); uv.Add(new Vector2(Vector3.Dot(p, side) * .455f, p.y * .455f)); }
                for (int j = 1; j + 1 < np; j++)
                {
                    var fn = Vector3.Cross(v[b0 + j] - v[b0], v[b0 + j + 1] - v[b0]);
                    if (Vector3.Dot(fn, on) < 0) { t.Add(b0); t.Add(b0 + j + 1); t.Add(b0 + j); } else { t.Add(b0); t.Add(b0 + j); t.Add(b0 + j + 1); }
                }
            }
        }
        static float SegDist2(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = new Vector2(b.x - a.x, b.z - a.z); var ap = new Vector2(p.x - a.x, p.z - a.z); float l = ab.sqrMagnitude;
            float f = l > 1e-6f ? Mathf.Clamp01(Vector2.Dot(ap, ab) / l) : 0; return (ap - ab * f).sqrMagnitude;
        }
        readonly List<Vector4> aedPl = new List<Vector4>(); readonly List<Vector3> aedU = new List<Vector3>(); // trepiaed: kasti mulla keskpunkt (x, mulla y, z, sisemine poollaius) + trepi suund
        /// ilu 42d: trepiaia kast – 2–3 ümarat õitsvat põõsast (Bush_Common_Flowers, 0,55–0,85 m) + ette serva õiekobarad (Flower_3/4_Group), veidi üle serva
        int AedPlants(Dictionary<string, List<int>> cache)
        {
            int n = 0;
            for (int i = 0; i < aedPl.Count; i++)
            {
                var a = aedPl[i]; var u = aedU[i]; var sd = new Vector3(-u.z, 0, u.x); var C = new Vector3(a.x, a.y, a.z); float hw = a.w;
                int nb = Mathf.Clamp(Mathf.RoundToInt(hw * 2 / .85f), 2, 3);
                for (int j = 0; j < nb; j++)
                {
                    float f = nb == 1 ? 0 : -1 + 2f * j / (nb - 1), hr = U.Hash(i, j, 431);
                    var p = C + sd * (f * (hw - .32f)) + u * ((j & 1) == 0 ? .04f : -.06f);
                    if (PutH("Bush_Common_Flowers", p, .55f + .3f * hr, U.Hash(i, j, 432) * 360, cache)) n++;
                }
                for (int j = 0; j < 2; j++)
                {
                    var p = C + sd * ((j == 0 ? -.5f : .5f) * hw) - u * .36f;
                    if (PutH(j == 0 ? "Flower_3_Group" : "Flower_4_Group", p, .35f, U.Hash(i, j, 433) * 360, cache)) n++;
                }
            }
            if (aedPl.Count > 0) Debug.Log("[K] trepiaed: taimi " + n + " (" + aedPl.Count + " kasti)");
            aedPl.Clear(); aedU.Clear(); return n;
        }
        /// tüüp kõrgusega h (mudeli kastist; kast puudu → skaala .4)
        bool PutH(string t, Vector3 p, float h, float yaw, Dictionary<string, List<int>> cache)
        {
            float size; var ids = TypeParts(t, cache, out size); if (ids.Count == 0) return false; if (Capture.Robot()) { TypeIds[t] = ids; ObjAt.Add(new KeyValuePair<string, Vector3>(t, p)); } // ilu 56y: robot – millise objekti oma on pildil olev asi (Capture.LattOtsi)
            Bounds b; float s = tbox.TryGetValue(t, out b) && b.size.y > .01f ? h / b.size.y : .4f;
            return Put(t, p, Quaternion.Euler(0, yaw, 0), Vector3.one * s, cache);
        }
        // ---------- ilu 44d: taimed loogilistesse kohtadesse (Ott 20.11: „Lilled ja taimed ebaloomulikes kohtades.“) ----------
        // Iga lill/põõsas/rohututt/sõnajalg/seen (pakk + Unitys lisatud) läbib PlantWhy: trepil, läbikäigus, maa all, õhus, osaliselt õhus,
        // järsk (> 40°) / katus, vees, tee keskel, platsi keskel (kivi/puitpind), maja sees, seina/eseme sees. Vale koht → lähim hea koht ≤ 3 m, muidu ära.
        // Robot: TaimedEnne = true näitab algseid kohti (pildid enne/pärast), taimVale = liik – põhjus → arv.
        public static bool TaimedEnne;
        bool plantCheap; // ilu 45: niidule lisatud rohututid/tukad – ilma platsi- ja servakontrollita (laadimisaeg)
        int putVis, curEnt = -1, objN, objLen; bool plantFree; readonly Dictionary<int, Vector3> entFix = new Dictionary<int, Vector3>();
        /// ilu 45: küpsetatud taimeparandus – {"len": objektid.json pikkus, "n": kirjeid, "fix": [[i, x, y, z] = nihuta, [i] = ära]}; pakk muutunud → null (kontroll laadimisel)
        Dictionary<int, Vector3> TaimFixLoad(int len, int n)
        {
            if (Env.Hide("taimekupsetus") || Capture.Seq() == "taimed") return null;
            var ta = Resources.Load<TextAsset>(RES + "taimed"); if (ta == null) return null; var o = Json.Parse(ta.text); Resources.UnloadAsset(ta);
            if (Json.I(o, "len") != len || Json.I(o, "n") != n) { Debug.Log("[K] taimed.json vananenud (pakk muutus) → kontroll laadimisel"); return null; }
            System.Func<List<object>, Dictionary<int, Vector3>> rd = L => { var r = new Dictionary<int, Vector3>(); if (L != null) foreach (var e in L) { var a = e as List<object>; if (a == null || a.Count < 1) continue; int i = (int)(double)a[0]; r[i] = a.Count >= 4 ? new Vector3((float)(double)a[1], (float)(double)a[2], (float)(double)a[3]) : new Vector3(float.NaN, 0, 0); } return r; };
            var d = rd(Json.L(o, "fix"));
            // ilu 46: mängu lisatud taimed (rohututid, tukad, terrassipõõsad) järjekorranumbri järgi; versioon GEN_V – algoritmi muutus → robot küpsetab uuesti
            if (Json.I(o, "gv") == GEN_V && Json.L(o, "gen") != null) { genC = rd(Json.L(o, "gen")); genExp = Json.I(o, "gn"); }
            return d;
        }
        const int GEN_V = 1; Dictionary<int, Vector3> genC; readonly Dictionary<int, Vector3> genFix = new Dictionary<int, Vector3>(); int genN, genExp = -1;
        /// robot (-kseq taimed): pakis olevate taimede parandus faili Resources/Kodu2/taimed.json jaoks
        public string TaimFixJson()
        {
            var sb = new System.Text.StringBuilder("{\"len\":" + objLen + ",\"n\":" + objN + ",\"fix\":[");
            bool f = true; var ci = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var kv in entFix) { if (!f) sb.Append(','); f = false; sb.Append('[').Append(kv.Key); if (!float.IsNaN(kv.Value.x)) sb.Append(',').Append(kv.Value.x.ToString("0.###", ci)).Append(',').Append(kv.Value.y.ToString("0.###", ci)).Append(',').Append(kv.Value.z.ToString("0.###", ci)); sb.Append(']'); }
            sb.Append("],\"gv\":").Append(GEN_V).Append(",\"gn\":").Append(genN).Append(",\"gen\":[");
            f = true; foreach (var kv in genFix) { if (!f) sb.Append(','); f = false; sb.Append('[').Append(kv.Key); if (!float.IsNaN(kv.Value.x)) sb.Append(',').Append(kv.Value.x.ToString("0.###", ci)).Append(',').Append(kv.Value.y.ToString("0.###", ci)).Append(',').Append(kv.Value.z.ToString("0.###", ci)); sb.Append(']'); }
            return sb.Append("]}").ToString();
        }
        public int TaimFixN { get { return entFix.Count; } } // putVis: 1 = ainult pärast (nihutatud), 2 = ainult enne (algne vale koht)
        public readonly Dictionary<string, int> taimVale = new Dictionary<string, int>(); public int taimOk, taimNihut, taimAra;
        public readonly List<Vector3[]> taimNaide = new List<Vector3[]>(); public readonly List<string> taimNaideW = new List<string>();
        readonly Dictionary<string, int> taimMat = new Dictionary<string, int>(); readonly List<KeyValuePair<string, Vector3>> taimPos = new List<KeyValuePair<string, Vector3>>();
        static readonly string[] PLANT = { "Flower", "Plant_", "Grass", "Clover", "Fern", "Bush", "Mushroom" };
        static readonly string[] PAVED = { "kivi", "marmor", "tellis", "plaat", "sillut", "puit", "muna" };
        static bool IsPlant(string t) { foreach (var s in PLANT) if (t.StartsWith(s)) return true; return false; }
        static string MatAt(RaycastHit hit)
        {
            var mc = hit.collider as MeshCollider; if (mc == null || mc.sharedMesh == null || hit.triangleIndex < 0) return hit.collider != null ? hit.collider.name : "";
            var mr = mc.GetComponent<MeshRenderer>(); var mf = mc.GetComponent<MeshFilter>(); var m = mc.sharedMesh;
            if (mr == null || mf == null || mf.sharedMesh != m) return mc.name;
            int ix = hit.triangleIndex * 3;
            for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++) { var d = m.GetSubMesh(s); if (ix >= d.indexStart && ix < d.indexStart + d.indexCount) return mr.sharedMaterials[s] != null ? mr.sharedMaterials[s].name : ""; }
            return mc.name;
        }
        readonly List<KeyValuePair<MeshRenderer, int>> wetR = new List<KeyValuePair<MeshRenderer, int>>(); Dictionary<long, float> wetG;
        readonly List<Vector3> wetT = new List<Vector3>(); int wetN; // ilu 56b: vee kolmnurgad maailmas (kopeeritud enne StaticBatchingUtility.Combine)
        /// ilu 56j: „kanali“ vesi, mille sees kasvavad paki taimed/puud (T1 ülemise otsa ees: männid, lilled y 118,0, vesi 118,2), on tegelikult peenar → muld (vesi ära, pind taimede jalale)
        void KanalAed(GameObject go)
        {
            int nl; var l = ObjL(out nl); if (l == null) return; var pl = new List<Vector3>();
            foreach (var o in l) { var t = Json.S(o, "tyyp"); if (t == null || !(IsPlant(t) || t.Contains("Tree") || t.StartsWith("Pine"))) continue; pl.Add(nurk + new Vector3(Json.F(o, "x"), Json.F(o, "y"), Json.F(o, "z"))); }
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
            {
                if (!mr.name.StartsWith("kanalid_linn_oja")) continue; var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var ms = mf.sharedMesh; var tr = mr.transform; var vv = ms.vertices; var W = new Vector3[vv.Length]; for (int i = 0; i < vv.Length; i++) W[i] = tr.TransformPoint(vv[i]);
                for (int sm = 0; sm < ms.subMeshCount; sm++)
                {
                    var tri = ms.GetTriangles(sm); int nt = tri.Length / 3; var g = new bool[nt]; var gy = new float[nt]; bool any = false;
                    for (int k = 0; k < nt; k++)
                    {
                        Vector3 a = W[tri[3 * k]], b = W[tri[3 * k + 1]], c = W[tri[3 * k + 2]]; float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-6f) continue;
                        float my = (a.y + b.y + c.y) / 3, best = 1e9f; int cnt = 0;
                        foreach (var p in pl)
                        {
                            if (Mathf.Abs(p.y - my) > .6f) continue; float l1 = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d, l2 = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d;
                            if (l1 < 0 || l2 < 0 || l1 + l2 > 1) continue; cnt++; best = Mathf.Min(best, p.y);
                        }
                        if (cnt >= 2) { g[k] = any = true; gy[k] = best; }
                    }
                    if (!any) continue;
                    for (bool ch = true; ch;)
                    {   // sama tasapinna naaberkolmnurgad (ühine tipp, |dy| < 5 cm) samuti peenraks
                        ch = false;
                        for (int k = 0; k < nt; k++)
                        {
                            if (g[k]) continue;
                            for (int j = 0; j < nt && !g[k]; j++)
                            {
                                if (!g[j]) continue; bool sh = false;
                                for (int x = 0; x < 3 && !sh; x++) for (int y = 0; y < 3 && !sh; y++) if ((W[tri[3 * k + x]] - W[tri[3 * j + y]]).sqrMagnitude < .0025f) sh = true;
                                if (sh && Mathf.Abs((W[tri[3 * k]].y + W[tri[3 * k + 1]].y + W[tri[3 * k + 2]].y) / 3 - (W[tri[3 * j]].y + W[tri[3 * j + 1]].y + W[tri[3 * j + 2]].y) / 3) < .05f) { g[k] = true; gy[k] = gy[j]; ch = true; }
                            }
                        }
                    }
                    var keep = new List<int>(); var gv = new List<Vector3>(); var gt = new List<int>(); int ng = 0;
                    for (int k = 0; k < nt; k++)
                    {
                        if (!g[k]) { keep.Add(tri[3 * k]); keep.Add(tri[3 * k + 1]); keep.Add(tri[3 * k + 2]); continue; }
                        ng++; for (int x = 0; x < 3; x++) { var q = W[tri[3 * k + x]]; q.y = gy[k] - .02f; gt.Add(gv.Count); gv.Add(q); }
                    }
                    ms.SetTriangles(keep, sm);
                    var gm = new Mesh { name = "kanalipeenar" }; gm.SetVertices(gv); gm.SetTriangles(gt, 0); gm.RecalculateNormals(); gm.RecalculateBounds();
                    var gg = new GameObject("kanalipeenar"); gg.transform.SetParent(go.transform, false); gg.AddComponent<MeshFilter>().sharedMesh = gm; var gr = gg.AddComponent<MeshRenderer>(); gr.sharedMaterial = Mats.Lit(new Color(.31f, .36f, .19f), .05f); gr.receiveShadows = true;
                    Debug.Log("[K] kanal → peenar: " + mr.name + " #" + sm + " " + ng + " kolmnurka (taimed sees), vett jäi " + keep.Count / 3);
                }
            }
        }
        /// ilu 56i: linna kanalite veepind oli kiviäärise pealispinnast kõrgemal (T1 ülemise otsa ees y 118,2 vs maa 118,0) → 0,5 m madalamale
        void KanalMadal(GameObject go)
        {
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
            {
                if (!mr.name.StartsWith("kanalid_linn_oja")) continue; var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var ms = mf.sharedMesh; var vv = ms.vertices; var dl = mr.transform.InverseTransformVector(Vector3.down * .5f);
                for (int i = 0; i < vv.Length; i++) vv[i] += dl;
                ms.vertices = vv; ms.RecalculateBounds(); Debug.Log("[K] kanali vesi 0,5 m madalamale: " + mr.name + " (" + vv.Length + " tippu)");
            }
        }
        void WetGrab()
        {
            for (; wetN < wetR.Count; wetN++)
            {
                var kv = wetR[wetN]; if (kv.Key == null) continue; var mf = kv.Key.GetComponent<MeshFilter>(); var ms = mf != null ? mf.sharedMesh : null;
                if (ms == null || !ms.isReadable || kv.Value >= ms.subMeshCount) { Debug.Log("[K] vesi alamvõrk " + kv.Key.name + " #" + kv.Value + ": loetamatu/puudub"); continue; }
                var tr = kv.Key.transform; var vv = ms.vertices; var tri = ms.GetTriangles(kv.Value); int t0 = wetT.Count;
                for (int i = 0; i + 2 < tri.Length; i += 3) { wetT.Add(tr.TransformPoint(vv[tri[i]])); wetT.Add(tr.TransformPoint(vv[tri[i + 1]])); wetT.Add(tr.TransformPoint(vv[tri[i + 2]])); }
                var bb = new Bounds(); for (int i = t0; i < wetT.Count; i++) { if (i == t0) bb = new Bounds(wetT[i], Vector3.zero); else bb.Encapsulate(wetT[i]); }
                Debug.Log("[K] vesi alamvõrk " + kv.Key.name + " #" + kv.Value + " (" + (kv.Key.sharedMaterials.Length > kv.Value && kv.Key.sharedMaterials[kv.Value] != null ? kv.Key.sharedMaterials[kv.Value].name : "?") + "): " + (wetT.Count - t0) / 3 + " kolmnurka, kast " + bb.center.ToString("F1") + " ± " + bb.extents.ToString("F1"));
            }
        }
        /// ilu 55f: veepinna kõrgus 0,5 m ruudus (kõik vee-alamvõrgud: järv, oja, linna kanalid, basseinid) – Wet() näeb ainult alade kaarti (T1 kanali põõsas)
        bool WaterAt(Vector3 p)
        {
            if (wetG == null)
            {
                if (wetR.Count == 0) return false; // vee võrgud pole veel laetud
                wetG = new Dictionary<long, float>(); const float G = .5f; int nW = 0;
                WetGrab();
                {
                    for (int i = 0; i + 2 < wetT.Count; i += 3)
                    {
                        Vector3 a = wetT[i], b = wetT[i + 1], c = wetT[i + 2];
                        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-6f) continue;
                        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / G), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / G), z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / G), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / G);
                        if ((x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
                        for (int zi = z0; zi <= z1; zi++) for (int xi = x0; xi <= x1; xi++)
                            {
                                float px = (xi + .5f) * G, pz = (zi + .5f) * G, l1 = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / d, l2 = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / d, l3 = 1 - l1 - l2;
                                if (l1 < -.3f || l2 < -.3f || l3 < -.3f) continue; float y = l1 * a.y + l2 * b.y + l3 * c.y; long k = (long)xi * 1000003L + zi; float o;
                                if (!wetG.TryGetValue(k, out o) || y > o) wetG[k] = y;
                            }
                        nW++;
                    }
                }
                Debug.Log("[K] taimede veekontroll: " + wetR.Count + " vee-alamvõrku, " + nW + " kolmnurka, " + wetG.Count + " ruutu (0,5 m)");
            }
            int cx = Mathf.FloorToInt(p.x / .5f), cz = Mathf.FloorToInt(p.z / .5f); float wy;
            return wetG.TryGetValue((long)cx * 1000003L + cz, out wy) && wy > p.y - .35f && wy < p.y + (Env.Hide("veesugav") ? .8f : 2.5f); // ilu 56d: kanali põhjas taim (vesi kuni 2,5 m kõrgemal) – enne ainult ≤ 0,8 m
        }
        /// ilu 55f: veepinna y ruudus (NaN = vett pole)
        float WaterYAt(float x, float z) { WaterAt(new Vector3(x, -1e4f, z)); float wy; return wetG != null && wetG.TryGetValue((long)Mathf.FloorToInt(x / .5f) * 1000003L + Mathf.FloorToInt(z / .5f), out wy) ? wy : float.NaN; }
        /// ilu 55f: otsa ees ≤ 3 m kanal/bassein (vesi 0,2…3 m otsast madalamal) → kivisild otse üle kaugemale kaldale (T1 ots lõppes kanali ees, külje kaudu „ühendatud“)
        bool OtsKanal(Vector3 E, Vector3 u, float hw, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr, out string res)
        {
            res = null; bool water = false;
            for (float d = .4f; d <= 3f && !water; d += .3f) { var q = E + u * d; float wy = WaterYAt(q.x, q.z); if (!float.IsNaN(wy) && wy < E.y - .15f && wy > E.y - 3f) water = true; }
            if (!water) return false;
            foreach (int ang in new[] { 0, 15, -15, 30, -30 })
            {
                var dir = Quaternion.Euler(0, ang, 0) * u; bool seenW = false;
                for (float d = .8f; d <= 7.01f; d += .3f)
                {
                    var q = E + dir * d; float wy = WaterYAt(q.x, q.z); bool w = !float.IsNaN(wy) && wy > E.y - 3f; if (w) { seenW = true; continue; }
                    if (!seenW) continue; q.y = Ground(new Vector3(q.x, E.y + .6f, q.z));
                    if (Mathf.Abs(q.y - E.y) > .6f || InStair(q, hw + .2f) || !Walk(q)) break;
                    var q2 = q + dir * .6f; q2.y = Ground(new Vector3(q2.x, E.y + .6f, q2.z)); if (Mathf.Abs(q2.y - E.y) > .6f || !Walk(q2)) break;
                    OtsBridge(E, q2, hw, v, t, uv, nr); otsBr++; res = "kivisild üle kanali " + Vector3.Distance(E, q2).ToString("0.0") + " m"; return true;
                }
            }
            res = "kanal ees, kaugemat kallast ei leitud"; return false;
        }
        /// ilu 56d: diagnostika – otsa ees 0…5 m: vee y ruudustikust, maa, ja kõik renderdajad (kast ≤ 3 m punktist E + u·1,5) materjalidega
        void OtsNaabrid(string nm, Vector3 E, Vector3 u)
        {
            var sb = new System.Text.StringBuilder("[K] otsa naabrid " + nm + " E " + E.ToString("F2") + " u " + u.ToString("F2") + " | vesi/maa:");
            for (float d = .5f; d <= 5.01f; d += .5f) { var q = E + u * d; float wy = WaterYAt(q.x, q.z); sb.Append(' ').Append(d.ToString("0.0")).Append(":").Append(float.IsNaN(wy) ? "-" : wy.ToString("F2")).Append('/').Append(Ground(new Vector3(q.x, E.y + .6f, q.z)).ToString("F2")); }
            var c = E + u * 1.5f; int n = 0;
            foreach (var mr in GetComponentsInChildren<MeshRenderer>())
            {
                var bb = mr.bounds; if (bb.SqrDistance(c) > 9f || bb.extents.magnitude > 60f) continue; if (++n > 30) break;
                sb.Append(" | ").Append(mr.name).Append(" (").Append(mr.transform.parent != null ? mr.transform.parent.name : "-").Append(") [");
                foreach (var m in mr.sharedMaterials) sb.Append(m != null ? m.name : "?").Append(' ');
                sb.Append("] kast ").Append(bb.center.ToString("F1")).Append(" ± ").Append(bb.extents.ToString("F1"));
            }
            Debug.Log(sb.ToString());
        }
        string PlantWhy(Vector3 p, float r, float h)
        {
            if (InStair(p, 1.25f)) return "trepil";
            if (!plantFree && !Env.Hide("taimvesi") && WaterAt(p)) return "vees (kanal/bassein)";
            if (!Env.Hide("trepiees") && StairFront(p, r)) return "trepi ees"; // ilu 56i: T21 alguses puutüvi (Klotsu „tüvi/kivi r 0,47“)
            foreach (var g in LabiVols()) if (LkInside(g, p + Vector3.up * .3f)) return "läbikäigus";
            float gy = M.GroundY(p); if (gy > p.y + .4f) return "maa all";
            float sup = Ground(new Vector3(p.x, p.y - .9f, p.z));
            if (p.y - sup > .12f) return "õhus";
            RaycastHit hit; bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            bool on = Physics.Raycast(p + Vector3.up * .25f, Vector3.down, out hit, .6f, NoTerrain, QueryTriggerInteraction.Ignore) && hit.point.y > gy + .15f;
            Physics.queriesHitBackfaces = bf;
            float sl = on ? Mathf.Acos(Mathf.Clamp01(Mathf.Abs(hit.normal.y))) * Mathf.Rad2Deg : M.Slope(p);
            if (sl > 40) return on ? "katusel/järsul" : "järsul";
            if (Wet(p)) return "vees";
            if (r > .2f && !plantCheap)
            {   // suur põõsas: ≥ 3 suunas serv (kukub üle ääre)
                int nAir = 0;
                for (int k = 0; k < 4; k++) { var d = new Vector3(k == 0 ? 1 : k == 1 ? -1 : 0, 0, k == 2 ? 1 : k == 3 ? -1 : 0) * r * .8f; if (Ground(new Vector3(p.x + d.x, sup - .9f, p.z + d.z)) < sup - .5f) nAir++; }
                if (nAir >= 3) return "osaliselt õhus";
            }
            if (!on)
            {
                if (Area(alad2, p.x, p.z).r > .5f)
                {
                    int nR = 0; for (int k = 0; k < 4; k++) if (Area(alad2, p.x + (k == 0 ? .8f : k == 1 ? -.8f : 0), p.z + (k == 2 ? .8f : k == 3 ? -.8f : 0)).r > .5f) nR++;
                    if (nR == 4) return "tee keskel";
                }
            }
            else if (!plantCheap)
            {
                string mn = MatAt(hit).ToLowerInvariant(); bool paved = false; foreach (var s in PAVED) if (mn.Contains(s)) paved = true;
                if (paved)
                {   // plats: pind jätkub samal kõrgusel 1,8 m igas suunas ja seina pole lähedal → keskel
                    int nF = 0;
                    for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4; var q = new Vector3(p.x + Mathf.Cos(a) * 1.8f, sup - .9f, p.z + Mathf.Sin(a) * 1.8f); if (Mathf.Abs(Ground(q) - sup) < .15f) nF++; }
                    if (nF == 8 && !Physics.CheckSphere(p + Vector3.up * 1f, 1.5f, NoTerrain, QueryTriggerInteraction.Ignore)) { taimMat.TryGetValue(mn, out int c0); taimMat[mn] = c0 + 1; return "platsi keskel"; }
                }
            }
            for (int i = 0; i < hN; i++)
            {
                var d = p - hCen[i]; if (d.y < -.5f || d.y > 12) continue;
                if (Mathf.Abs(Vector3.Dot(d, hAx[i])) < hHalf[i].x - .7f && Mathf.Abs(Vector3.Dot(d, hAz[i])) < hHalf[i].y - .7f) return "maja sees";
            }
            float rr = Mathf.Clamp(r * .45f, .08f, .25f);
            if (Physics.CheckCapsule(p + Vector3.up * (.18f + rr), p + Vector3.up * Mathf.Max(.2f + rr, h * .85f), rr, NoTerrain, QueryTriggerInteraction.Ignore)) return "seina/eseme sees";
            return null;
        }
        bool PutPlant(string t, Vector3 pos, Quaternion rot, Vector3 scl, Dictionary<string, List<int>> cache)
        {
            taimSw.Start(); try { return PutPlant0(t, pos, rot, scl, cache); } finally { taimSw.Stop(); }
        }
        readonly System.Diagnostics.Stopwatch taimSw = new System.Diagnostics.Stopwatch();
        bool PutPlant0(string t, Vector3 pos, Quaternion rot, Vector3 scl, Dictionary<string, List<int>> cache)
        {
            int gi = curEnt < 0 ? genN++ : -1;
            if (gi >= 0 && genC != null)
            {   // ilu 46: küpsetatud – kontrolli pole
                Vector3 fp; if (genC.TryGetValue(gi, out fp)) { if (float.IsNaN(fp.x)) return false; pos = fp; }
                plantFree = true; try { return Put(t, pos, rot, scl, cache); } finally { plantFree = false; }
            }
            float size; var ids = TypeParts(t, cache, out size); if (ids.Count == 0) return false; if (Capture.Robot()) { TypeIds[t] = ids; ObjAt.Add(new KeyValuePair<string, Vector3>(t, pos)); } // ilu 56y: robot – millise objekti oma on pildil olev asi (Capture.LattOtsi)
            Bounds b; bool hb = tbox.TryGetValue(t, out b);
            float r = Mathf.Clamp((hb ? Mathf.Max(b.extents.x, b.extents.z) : size * .5f) * Mathf.Max(scl.x, scl.z), .08f, 1.2f), h = (hb ? b.size.y : size) * scl.y;
            string sp = t.Split('#')[0]; plantFree = true;
            try
            {
                string why = PlantWhy(pos, r, h);
                if (why == null) { taimOk++; taimPos.Add(new KeyValuePair<string, Vector3>(sp, pos)); return Put(t, pos, rot, scl, cache); }
                string k = sp + " – " + why; taimVale.TryGetValue(k, out int c0); taimVale[k] = c0 + 1;
                putVis = 2; Put(t, pos, rot, scl, cache); putVis = 0;
                var q = new Vector3(float.NaN, 0, 0); float a0 = U.Hash(Mathf.RoundToInt(pos.x * 10), Mathf.RoundToInt(pos.z * 10), 441) * 6.283f;
                // ilu 45: maja sees → ära (mitte nihutada); pakk: kuni 3 m × 10 suunda; mängu lisatud (rohututt, tukk): 0,6 ja 1,2 m × 6 suunda (laadimisaeg)
                bool pk = curEnt >= 0; float dMax = why == "maja sees" ? 0 : pk ? 3.01f : 1.21f, dSt = pk ? .5f : .6f; int nj = pk ? 10 : 6;
                for (float dd = dSt; dd <= dMax && float.IsNaN(q.x); dd += dSt)
                    for (int j = 0; j < nj; j++)
                    {
                        float a = a0 + j * 6.283f / nj; var c = new Vector3(pos.x + Mathf.Cos(a) * dd, 0, pos.z + Mathf.Sin(a) * dd);
                        c.y = Ground(new Vector3(c.x, pos.y + .3f, c.z)); if (Mathf.Abs(c.y - pos.y) > 1.2f) continue;
                        if (PlantWhy(c, r, h) == null) { q = c; break; }
                    }
                bool mv = !float.IsNaN(q.x); if (mv) taimNihut++; else taimAra++; if (pk) entFix[curEnt] = mv ? q : new Vector3(float.NaN, 0, 0); else genFix[gi] = mv ? q : new Vector3(float.NaN, 0, 0);
                int nw = 0; foreach (var w in taimNaideW) if (w.Contains(why)) nw++;
                if (nw < 2) { taimNaide.Add(new[] { pos, mv ? q : pos }); taimNaideW.Add(sp + " " + why + (mv ? " → nihutatud " + Vector3.Distance(pos, q).ToString("0.0") + " m" : " → ära")); }
                if (!mv) return false;
                putVis = 1; bool ok = Put(t, q, rot, scl, cache); putVis = 0; taimPos.Add(new KeyValuePair<string, Vector3>(sp, q)); return ok;
            }
            finally { plantFree = false; putVis = 0; }
        }
        void TaimLog()
        {
            if (puuTrep > 0) Debug.Log("[K] puud/kivid trepil või trepi ees ära: " + puuTrep);
            if (taimOk + taimNihut + taimAra == 0) return;
            int bad = 0; foreach (var kv in taimVale) bad += kv.Value;
            Debug.Log("[K] taimed: korras " + taimOk + ", valel kohal " + bad + " (nihutatud " + taimNihut + ", ära " + taimAra + "), kontroll " + taimSw.ElapsedMilliseconds + " ms");
            foreach (var kv in taimVale) Debug.Log("[K] taim valel kohal " + kv.Key + ": " + kv.Value);
            foreach (var kv in taimMat) Debug.Log("[K] taim platsi keskel, pind " + kv.Key + ": " + kv.Value);
            // rühmad: sama liik ≤ 2 m kaugusel – üksikud (0 kaaslast) ja suured hunnikud (> 7)
            var grid = new Dictionary<long, List<int>>(); for (int i = 0; i < taimPos.Count; i++) { var p = taimPos[i].Value; long kk = Key(Mathf.FloorToInt(p.x / 2), Mathf.FloorToInt(p.z / 2)); if (!grid.TryGetValue(kk, out var li)) grid[kk] = li = new List<int>(); li.Add(i); }
            int one = 0, grp = 0, big = 0;
            for (int i = 0; i < taimPos.Count; i++)
            {
                var p = taimPos[i].Value; int cx = Mathf.FloorToInt(p.x / 2), cz = Mathf.FloorToInt(p.z / 2), n = 0;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) if (grid.TryGetValue(Key(cx + dx, cz + dz), out var li)) foreach (var j in li) if (j != i && taimPos[j].Key == taimPos[i].Key && (taimPos[j].Value - p).sqrMagnitude < 4 && Mathf.Abs(taimPos[j].Value.y - p.y) < 1) n++;
                if (n == 0) one++; else if (n <= 6) grp++; else big++;
            }
            Debug.Log("[K] taimede rühmad (sama liik ≤ 2 m): üksikuid " + one + ", rühmas 2–7 " + grp + ", tihedas hunnikus > 7 " + big);
            taimPos.Clear();
        }
        int TerraceBushes(Dictionary<string, List<int>> cache)
        {
            int q = Look.I != null ? Look.I.Quality : 2; float keep = new[] { 0f, .5f, 1f }[q]; if (keep <= 0) { edgePts.Clear(); return 0; } // MADAL: põõsaid pole (telefon)
            string[] bush = { "Bush_Common_Flowers", "Plant_7_Big", "Bush_Common_Flowers", "Plant_1_Big" }, leaf = { "CommonTree_1", "CommonTree_3", "CommonTree_5" };
            var used = new HashSet<long>(); int n = 0, nKeep = 0, nHouse = 0, nNoGround = 0, nPut = 0; const float SP = 1.8f;
            bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; // ilu 8: müüri pealne on pakis tagurpidi (normaal alla) → kiir ülevalt ei tabanud seda (põõsaid tekkis 18)
            foreach (var e in edgePts)
            {
                int gx = Mathf.FloorToInt(e.x / SP), gz = Mathf.FloorToInt(e.z / SP); long key = Key(gx, gz) ^ ((long)Mathf.RoundToInt(e.y) << 52);
                if (!used.Add(key)) continue;
                float h = U.Hash(gx, gz, 91); if (h > keep) { nKeep++; continue; }
                var p = new Vector3(e.x, e.y, e.z);
                bool tree = U.Hash(gx, gz, 92) < .16f; float rad = tree ? .8f : .4f;
                if (Physics.CheckCapsule(p + Vector3.up * (.45f + rad), p + Vector3.up * (tree ? 3.5f : 1.3f), rad, NoTerrain, QueryTriggerInteraction.Ignore))
                {   // maja, trepp, piire: puu asemel proovi põõsast
                    if (!tree || Physics.CheckCapsule(p + Vector3.up * .85f, p + Vector3.up * 1.3f, .4f, NoTerrain, QueryTriggerInteraction.Ignore)) { nHouse++; continue; }
                    tree = false;
                }
                RaycastHit gh; if (!Physics.Raycast(p + Vector3.up * .6f, Vector3.down, out gh, 1.4f, NoTerrain, QueryTriggerInteraction.Ignore)) { nNoGround++; continue; } // all peab olema terrassi pind (mitte õhk)
                p.y = gh.point.y;
                if (tree && NearBlock(p.x, p.z, 3)) tree = false;
                float s = U.Hash(gx, gz, 93); string t;
                if (tree) { t = leaf[(int)(U.Hash(gx, gz, 94) * 2.99f)]; if (U.Hash(gx, gz, 95) < .25f) t += ROOSA; s = .6f + s * .3f; }
                else { t = bush[(int)(U.Hash(gx, gz, 94) * 3.99f)]; s = t.StartsWith("Bush") ? .32f + s * .14f : .5f + s * .2f; }
                if (Put(t + TERR, p, Quaternion.Euler(0, U.Hash(gx, gz, 96) * 360, 0), Vector3.one * s, cache)) n++; else nPut++;
            }
            Physics.queriesHitBackfaces = bf;
            Debug.Log("[K] terrassipõõsad: kohti " + edgePts.Count + ", ruute " + used.Count + ", pandud " + n + " | ära: kvaliteet " + nKeep + ", maja/trepp/piire " + nHouse + ", pind puudu " + nNoGround + ", tüüp puudu " + nPut);
            edgePts.Clear(); return n;
        }
        int puuTrep; // ilu 56j2: trepilt/trepi eest ära jäetud puid ja kive
        List<object> objL; int objTL;
        /// objektid.json üks kord (ilu 56j: KanalAed vajab taimede kohti juba ehitise laadimisel)
        /// ilu 56u: robot – objektid.json asjad kaamera ees ≤ r m (puud/taimed on instantsid, mitte renderdajad – Kaadris ei näe neid)
        public string ObjNear(Vector3 c, Vector3 fwd, float r)
        {
            int nl; var l = ObjL(out nl); if (l == null) return "-"; var sb = new System.Text.StringBuilder();
            foreach (var o in l)
            {
                var p = nurk + new Vector3(Json.F(o, "x"), Json.F(o, "y"), Json.F(o, "z")); var d = p - c; if (d.magnitude > r || Vector3.Dot(d, fwd) < -2) continue;
                sb.Append(Json.S(o, "tyyp")).Append(' ').Append(p.ToString("F1")).Append(" d ").Append(d.magnitude.ToString("0.0")).Append("; ");
            }
            return sb.Length > 0 ? sb.ToString() : "-";
        }
        List<object> ObjL(out int len)
        {
            if (objL == null) { var ot = Resources.Load<TextAsset>(RES + "objektid"); if (ot == null) { len = 0; return null; } objTL = ot.text.Length; objL = Json.Parse(ot.text) as List<object>; Resources.UnloadAsset(ot); }
            len = objTL; return objL;
        }
        void Objects()
        {
            int otLen; var l = ObjL(out otLen); if (l == null) return; objN = l.Count; objLen = otLen;
            tplRoot = new GameObject("mallid").transform; tplRoot.SetParent(transform, false); tplRoot.gameObject.SetActive(false);
            var cache = new Dictionary<string, List<int>>(); int n = 0; var ents = new List<Ent>(); int oi = -1;
            var tfix = TaimFixLoad(otLen, l.Count); // ilu 45: pakis olevate taimede kontroll küpsetatud (Resources/Kodu2/taimed.json) → laadimisel ei kontrollita
            foreach (var o in l)
            {
                oi++; string t = Json.S(o, "tyyp"); if (t == null) continue;
                var pos = nurk + new Vector3(Json.F(o, "x"), Json.F(o, "y"), Json.F(o, "z"));
                var q = Json.Fa(o, "q"); var sv = Json.Fa(o, "s"); float sc = Json.F(o, "skaala", 1);
                var rot = q != null && q.Length == 4 ? new Quaternion(q[0], q[1], q[2], q[3]) : Quaternion.Euler(0, Json.F(o, "poore"), 0);
                var scl = sv != null && sv.Length == 3 ? new Vector3(sv[0], sv[1], sv[2]) : Vector3.one * sc;
                ents.Add(new Ent { t = t, p = pos, r = rot, s = scl, i = oi });
                if (t == "Door_1_Round") kDoors.Add(new KeyValuePair<Vector3, Quaternion>(pos, rot));
                else if (t.StartsWith("Wall_") || t.StartsWith("Corner_Exterior")) kWalls.Add(pos);
            }
            HouseCalc(); int nCut = 0; bool clr = !Env.Hide("kylalagendik"); BackHills(ents);
            foreach (var e in ents)
            {
                if (clr && (e.t.Contains("Tree") || e.t.StartsWith("Pine")) && InClearing(e.p)) { nCut++; continue; } // ilu 22: küla lagendik
                if (hills.Count > 0 && InHill(e.p)) continue; // ilu 29: taustamäe sees
                string tt = e.t; if (IsPlant(tt)) continue;
                if (tt.StartsWith("Roof_") && hN > 0 && !Env.Hide("katusetoon"))
                {   // lähima maja (ukse) järgi toon: 40 % terrakota, 25 % punane, 20 % pruun, 15 % ardoosihall
                    int bh = -1; float bd = 15 * 15;
                    for (int h = 0; h < hN; h++) { var d = e.p - hCen[h]; float dy = d.y; d.y = 0; if (dy < -3 || dy > 25) continue; if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; bh = h; } }
                    if (bh >= 0) { float r = U.Hash(bh, 23, 530); tt += "#k" + (r < .52f ? 0 : r < .72f ? 1 : r < .87f ? 2 : 3); } // ilu 24: terrakota ülekaalus
                }
                if (Put(tt, e.p, e.r, e.s, cache)) n++;
            }
            int nFx = 0;
            foreach (var e in ents)
            {   // ilu 44d: taimed pärast maju/puid/kive; ilu 45: küpsetatud parandus (nihutatud/ära) või kontroll ja parandus kirja (robot)
                if (!IsPlant(e.t) || (hills.Count > 0 && InHill(e.p))) continue;
                if (tfix != null)
                {
                    Vector3 fp; var pp = e.p; if (tfix.TryGetValue(e.i, out fp)) { nFx++; if (float.IsNaN(fp.x)) continue; pp = fp; }
                    plantFree = true; if (Put(e.t, pp, e.r, e.s, cache)) n++; plantFree = false; continue;
                }
                curEnt = e.i; if (Put(e.t, e.p, e.r, e.s, cache)) n++; curEnt = -1;
            }
            if (tfix != null) Debug.Log("[K] taimed: pakk küpsetatud (taimed.json), parandusi " + nFx + " – laadimisel ei kontrollita" + (genC != null ? "; lisatud taimed ka küpsetatud (" + genC.Count + " parandust)" : "; lisatud taimi kontrollitakse (gen puudub/vana)"));
            ents.Clear(); Debug.Log("[K] küla lagendik: paki puid eemaldatud " + nCut); if (vineAir > 0) Debug.Log("[K] ronitaimi ilma seinata ära " + vineAir); if (!Env.Hide("vaadiotsad")) VaatKokku(); Debug.Log("[K] seinaesemeid (latern, luugid, rõdu, lipp, aken) ilma seinata ära " + mountAir);
            int nv = Env.Hide("kylaaiad") ? 0 : Villages(cache); kDoors.Clear(); kWalls.Clear();
            plantCheap = true; int nc = CobbleDeco(cache); plantCheap = false; cobE.Clear(); cobT.Clear(); plantFree = true; nc += Reeds(cache); plantFree = false; // pilliroog = kaldal (vesi lubatud)
            plantCheap = true; int ng = Groves(cache); plantCheap = false; int nt = Env.Hide("terrassipoosad") ? 0 : TerraceBushes(cache);
            plantFree = true; nt += AedPlants(cache); plantFree = false; // trepiaia kastid = loogiline koht trepi kõrval
            nt += LabiLaternad(cache); TaimLog(); if (genC != null && genExp != genN) Debug.LogWarning("[K] taimed.json gen: oodati " + genExp + " lisatud taime, tuli " + genN + " → küpseta uuesti (-kseq taimed)");
            foreach (var c in cells.Values) foreach (var kv in c.lists)
                    for (int i = 0; i < kv.Value.Count; i += 1023) c.draw.Add(new KeyValuePair<int, Matrix4x4[]>(kv.Key, kv.Value.GetRange(i, Mathf.Min(1023, kv.Value.Count - i)).ToArray()));
            foreach (var c in cells.Values) c.lists.Clear();
            Debug.Log("[K] kodu2 objektid: " + n + " + munakivi " + nc + " + küla aiad " + nv + " + tukad " + ng + " + terrassipõõsad " + nt + ", tüüpe " + cache.Count + ", osi " + parts.Count + ", lahtreid " + cells.Count);
        }

        // ---------- ilu 24: munakivi serv (äärekivid + rohututid) ja detail (tumedad/samblased kivid, lehed, kivikesed) ----------
        struct EK : System.IEquatable<EK>
        {
            public long a, b; public bool Equals(EK o) { return a == o.a && b == o.b; }
            public override bool Equals(object o) { return o is EK && Equals((EK)o); }
            public override int GetHashCode() { unchecked { return (int)(a * 73856093 ^ b * 19349663 ^ (a >> 32) ^ (b >> 29)); } }
        }
        static long PK(Vector3 p) { long x = Mathf.RoundToInt(p.x * 20) + 32768, y = Mathf.RoundToInt(p.y * 20) + 32768, z = Mathf.RoundToInt(p.z * 20) + 32768; return (x & 0xffff) | ((y & 0xffff) << 16) | ((z & 0xffff) << 32); }
        readonly List<Vector3> cobT = new List<Vector3>(); readonly List<Vector3> cobE = new List<Vector3>(); // kolmnurgad (3 tippu), servad (a, b, kolmas tipp)
        void CollectCobble(Mesh m, Material[] mats, Transform t)
        {
            if (Env.Hide("maaserv") && Env.Hide("munadetail")) return;
            var v = m.vertices;
            for (int s = 0; s < mats.Length && s < m.subMeshCount; s++)
            {
                if (mats[s] == null || !mats[s].name.ToLowerInvariant().Contains("munakivi")) continue;
                var tri = m.GetTriangles(s); var cnt = new Dictionary<EK, int>(tri.Length);
                var w = new Vector3[tri.Length]; for (int i = 0; i < tri.Length; i++) w[i] = t.TransformPoint(v[tri[i]]);
                System.Func<Vector3, Vector3, EK> ek = (p, q) => { long x = PK(p), y = PK(q); return x < y ? new EK { a = x, b = y } : new EK { a = y, b = x }; };
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    cobT.Add(w[i]); cobT.Add(w[i + 1]); cobT.Add(w[i + 2]);
                    for (int k = 0; k < 3; k++) { var key = ek(w[i + k], w[i + (k + 1) % 3]); cnt.TryGetValue(key, out int c0); cnt[key] = c0 + 1; }
                }
                for (int i = 0; i + 2 < tri.Length; i += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 a = w[i + k], b = w[i + (k + 1) % 3]; if (cnt[ek(a, b)] != 1) continue;
                        cobE.Add(a); cobE.Add(b); cobE.Add(w[i + (k + 2) % 3]);
                    }
            }
        }
        int CobbleDeco(Dictionary<string, List<int>> cache)
        {
            if (cobT.Count == 0) return 0;
            int q = Look.I != null ? Look.I.Quality : 2; if (q == 0) return 0; // MADAL: ei midagi
            var mbs = new Dictionary<long, MB>(); int n = 0, nSein = 0; System.Func<Vector3, MB> mbAt = p => { long k = Key(Mathf.FloorToInt(p.x / 60), Mathf.FloorToInt(p.z / 60)); if (!mbs.TryGetValue(k, out var mb)) mbs[k] = mb = new MB(8); return mb; };
            // 0 äärekivi hele, 1 äärekivi tume, 2 tume kivi, 3 samblane kivi, 4 leht oranž, 5 leht kollane, 6 kivike
            var cols = new[] { new Color(.66f, .63f, .58f), new Color(.57f, .54f, .5f), new Color(.33f, .31f, .29f), new Color(.36f, .45f, .26f), new Color(.82f, .45f, .15f), new Color(.86f, .7f, .2f), new Color(.58f, .56f, .52f), new Color(.47f, .52f, .38f) }; // ilu 27: äärekivi soe keskmine hall, 7 = samblane
            if (!Env.Hide("maaserv"))
                for (int i = 0; i + 2 < cobE.Count; i += 3)
                {
                    Vector3 a = cobE[i], b = cobE[i + 1], c = cobE[i + 2]; var d = b - a; float len = new Vector2(d.x, d.z).magnitude; if (len < .25f || Mathf.Abs(d.y) > len * .35f) continue;
                    var al = new Vector3(d.x, 0, d.z) / len; var o = Vector3.Cross(Vector3.up, al); if (Vector3.Dot(o, c - a) > 0) o = -o; // väljapoole
                    var mid = (a + b) * .5f; var outP = mid + o * .5f; float gy = M.GroundY(outP); if (Mathf.Abs(gy - mid.y) > .35f) continue; // teisel pool sein/kalju/trepp
                    if (!Env.Hide("aarekivisein") && Physics.CheckSphere(new Vector3(outP.x, mid.y + .6f, outP.z), .25f, NoTerrain, QueryTriggerInteraction.Ignore)) { nSein++; continue; } // ilu 57j7: teisel pool maja/müür/trepp (põrkekeha) → äärekivi pole vaja (T27 kaare ees üksik roheline „kast“ = samblane äärekivi maja seina ees)
                    int ns = Mathf.CeilToInt(len / .8f); float sl = len / ns; var rot = Quaternion.LookRotation(al);
                    for (int k = 0; k < ns; k++)
                    {
                        float f = (k + .5f) / ns; var p = Vector3.Lerp(a, b, f) + o * .08f; float hh = U.Hash(i, k, 601);
                        mbAt(p).Box(hh < .12f ? 7 : hh < .38f ? 1 : 0, p + Vector3.up * (.06f + hh * .02f), new Vector3(.22f, .3f, sl - .05f), rot * Quaternion.Euler(0, (hh - .5f) * 4, 0)); n++; // ilu 26: pealt ~0,2 m kõrgem
                    }
                    // rohututid väljaspool äärekivi (madal muru, mitte sirge joon)
                    for (float f = U.Hash(i, 0, 602) * .5f; f < len; f += .4f + U.Hash(i, (int)(f * 10), 603) * .5f) // ilu 26: tihedam (0,4–0,9 m)
                    {
                        var p = Vector3.Lerp(a, b, f / len) + o * (.28f + U.Hash(i, (int)(f * 10), 604) * .35f); p.y = M.GroundY(p);
                        if (Mathf.Abs(p.y - a.y - (b.y - a.y) * f / len) > .4f || !OnMeadow(p.x, p.z)) continue;
                        string ty = U.Hash(i, (int)(f * 10), 605) < .7f ? "Grass_Common_Tall" : "Clover_1"; float sc = ty == "Clover_1" ? .26f : .15f + U.Hash(i, (int)(f * 10), 606) * .09f;
                        if (Put(ty + TERR, p, Quaternion.Euler(0, U.Hash(i, (int)(f * 10), 607) * 360, 0), Vector3.one * sc, cache)) n++;
                    }
                }
            if (!Env.Hide("munadetail"))
            {
                float dens = q >= 2 ? .3f : .14f; // tükki m² kohta
                for (int i = 0; i + 2 < cobT.Count; i += 3)
                {
                    Vector3 a = cobT[i], b = cobT[i + 1], c = cobT[i + 2]; var cr = Vector3.Cross(b - a, c - a); float area = cr.magnitude * .5f; if (area < 1e-4f) continue;
                    var nrm = cr / (area * 2); if (nrm.y < 0) nrm = -nrm; if (nrm.y < .85f) continue; // trepid/kallakud vahele
                    float want = area * dens; int cnt = Mathf.FloorToInt(want) + (U.Hash(i, 1, 610) < want - Mathf.Floor(want) ? 1 : 0);
                    for (int k = 0; k < cnt; k++)
                    {
                        float r1 = U.Hash(i, k, 611), r2 = U.Hash(i, k, 612); if (r1 + r2 > 1) { r1 = 1 - r1; r2 = 1 - r2; }
                        var p = a + (b - a) * r1 + (c - a) * r2 + nrm * .012f; float kind = U.Hash(i, k, 613), rr = U.Hash(i, k, 614); var mb = mbAt(p);
                        var rot = Quaternion.FromToRotation(Vector3.up, nrm) * Quaternion.Euler(0, rr * 360, 0);
                        if (kind < .35f) mb.Flat(2, p, rot, .12f + rr * .1f, .1f + rr * .08f, 6);
                        else if (kind < .6f) mb.Flat(3, p, rot, .14f + rr * .1f, .12f + rr * .07f, 7);
                        else if (kind < .85f) mb.Flat(kind < .72f ? 4 : 5, p + nrm * .004f, rot, .06f, .032f, 5);
                        else mb.Prism(6, p - nrm * .01f, p + nrm * (.03f + rr * .03f), .04f + rr * .04f, 5, rr * 6);
                        n++;
                    }
                }
            }
            var pal = PalMat(cols, "munakivi_detail"); int nGo = 0;
            foreach (var kv in mbs) { if (kv.Value.v.Count == 0) continue; MBObj(kv.Value, pal, cols.Length, "munakivi_detail", false); nGo++; }
            Debug.Log("[K] munakivi detail: " + nGo + " võrku (1 joonistus igaüks)");
            Debug.Log("[K] munakivi serv + detail: " + n + " osa, servi " + cobE.Count / 3 + ", seina ääres äärekivita " + nSein);
            return n;
        }
        // ---------- ilu 24: mänguväljak – sinised klotsid, punased lipud, kollased postid värvitud puiduks, pehmed servad, klotsidele tugijalad ----------
        void Playground(GameObject root)
        {
            if (Env.Hide("mangupuit")) return;
            var rs = root.GetComponentsInChildren<MeshRenderer>(); Texture2D wood = null; int nSkip = 0;
            foreach (var r in rs) { foreach (var m in r.sharedMaterials) if (m != null && (m.name == "U_puit" || m.name.StartsWith("U_puit ")) && m.GetTexture("_BaseMap") is Texture2D t0) { wood = t0; break; } if (wood != null) break; }
            var paint = PaintTex(wood); var legs = new MB(1); int nr = 0, nl = 0;
            foreach (var r in rs)
            {
                var mm = r.sharedMaterial; if (mm == null) continue; string nm = mm.name;
                int kind = nm.Contains("th_v281") ? 0 : nm.Contains("th_v279") ? 1 : nm.Contains("th_v280") ? 2 : nm.Contains("th_v282") ? 3 : -1; if (kind < 0) continue;
                var col = mm.HasProperty("_BaseColor") ? mm.GetColor("_BaseColor") : Color.white;
                var nmat = Mats.Lit(Color.Lerp(col, new Color(.78f, .64f, .46f), .18f) * 1.08f, .25f); if (paint != null) nmat.SetTexture("_BaseMap", paint);
                var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = nmat; r.sharedMaterials = ms;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; var mesh = mf.sharedMesh;
                if (!mesh.isReadable || mesh.name.StartsWith("Combined Mesh")) { nSkip++; continue; } // kaitse: liidetud/lukus võrku ei puudu
                var subs = new List<int>(); for (int i = 0; i < mesh.subMeshCount; i++) subs.Add(i);
                BoxUV2(mesh, subs, r.transform, .55f); SoftEdges(mesh); nr++;
                if (kind == 0) nl += Legs(mesh, r.transform, legs);
            }
            if (legs.v.Count > 0)
            {
                var m = new Mesh { name = "mangu_jalad" }; m.SetVertices(legs.v); m.SetNormals(legs.n); m.SetTriangles(legs.t[0], 0); m.RecalculateBounds();
                var go = new GameObject("mangu_jalad"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
                var lr = go.AddComponent<MeshRenderer>(); lr.sharedMaterial = Mats.Lit(new Color(.62f, .48f, .33f), .15f); lr.shadowCastingMode = ShadowCastingMode.On;
            }
            if (nSkip > 0) Debug.LogWarning("[K] mänguväljak: " + nSkip + " võrku pole loetavad, vahele jäetud");
            Debug.Log("[K] mänguväljak puiduks: " + nr + " osa, jalgu " + nl);
        }
        /// värvitud puit: puidutekstuuri heledus ümber ~0,9 (toon tuleb _BaseColor-ist), sooned alles
        static Texture2D PaintTex(Texture2D w)
        {
            if (w == null) return null; Color32[] sp; try { sp = w.GetPixels32(); } catch { return null; }
            double sum = 0; foreach (var c in sp) sum += c.r * .3f + c.g * .59f + c.b * .11f; float ml = Mathf.Max(8, (float)(sum / sp.Length));
            var px = new Color32[sp.Length];
            for (int i = 0; i < sp.Length; i++) { float l = sp[i].r * .3f + sp[i].g * .59f + sp[i].b * .11f; byte g = (byte)Mathf.Clamp(230 + (l / ml - 1) * 110, 120, 255); px[i] = new Color32(g, g, g, 255); }
            var t = new Texture2D(w.width, w.height, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "varvitud_puit" };
            t.SetPixels32(px); t.Apply(true, true); return t;
        }
        /// pehmed servad: tipu normaal = tahu normaal + 0,45 × sama koha kõigi tahkude keskmine (servad ümaramad, tahud jäävad tasaseks)
        static void SoftEdges(Mesh m)
        {
            var v = m.vertices; var nr = m.normals; if (nr.Length != v.Length) return; var acc = new Dictionary<long, Vector3>();
            for (int i = 0; i < v.Length; i++) { long k = PK(v[i]); acc.TryGetValue(k, out var a); acc[k] = a + nr[i]; }
            for (int i = 0; i < v.Length; i++) nr[i] = (nr[i] + acc[PK(v[i])].normalized * .45f).normalized;
            m.normals = nr;
        }
        /// tugijalad: klotsi (ühenduses tükk) all ≥ 0,25 m maast → 4 jalga nurkadesse
        int Legs(Mesh m, Transform t, MB mb)
        {
            var v = m.vertices; var tri = m.triangles; int n = v.Length; var par = new int[n]; for (int i = 0; i < n; i++) par[i] = i;
            System.Func<int, int> F = null; F = x => par[x] == x ? x : (par[x] = F(par[x]));
            var first = new Dictionary<long, int>(); for (int i = 0; i < n; i++) { long k = PK(v[i]); if (first.TryGetValue(k, out int j)) par[F(i)] = F(j); else first[k] = i; }
            for (int i = 0; i + 2 < tri.Length; i += 3) { par[F(tri[i])] = F(tri[i + 1]); par[F(tri[i + 1])] = F(tri[i + 2]); }
            var bb = new Dictionary<int, Bounds>();
            for (int i = 0; i < n; i++) { var w = t.TransformPoint(v[i]); int r = F(i); if (bb.TryGetValue(r, out var b)) { b.Encapsulate(w); bb[r] = b; } else bb[r] = new Bounds(w, Vector3.zero); }
            int nl = 0; var sb = new System.Text.StringBuilder();
            foreach (var b in bb.Values)
            {
                float gy = M.GroundY(b.center); RaycastHit hit; string hn = "-";
                if (Physics.Raycast(new Vector3(b.center.x, b.min.y - .05f, b.center.z), Vector3.down, out hit, 8, NoTerrain, QueryTriggerInteraction.Ignore)) { gy = Mathf.Max(gy, hit.point.y); hn = hit.collider.name; }
                sb.AppendFormat(" [{0:0.0}×{1:0.0}×{2:0.0} m, all {3:0.00} m maast, kiir {4}]", b.size.x, b.size.y, b.size.z, b.min.y - gy, hn); // ilu 26: logi, miks jalgu ei tule
                if (b.size.x < .4f || b.size.z < .4f) continue;
                if (b.min.y - gy < .25f || b.min.y - gy > 6) continue;
                for (int k = 0; k < 4; k++)
                {
                    float sx = (k & 1) == 0 ? -1 : 1, sz = (k & 2) == 0 ? -1 : 1; var p = new Vector3(b.center.x + sx * (b.extents.x - .12f), 0, b.center.z + sz * (b.extents.z - .12f));
                    float g2 = Mathf.Max(M.GroundY(p), gy - .3f); mb.Prism(0, new Vector3(p.x, g2 - .05f, p.z), new Vector3(p.x, b.min.y + .02f, p.z), .07f, 6); nl++;
                }
            }
            Debug.Log("[K] mänguväljak " + t.name + ": kaste " + bb.Count + sb);
            return nl;
        }
        // ---------- ilu 21: küla majade õued (Gemini): kivirada, puitaed väravaga, lillepeenrad, puuriit/pink, viljapuu ----------
        readonly List<KeyValuePair<Vector3, Quaternion>> kDoors = new List<KeyValuePair<Vector3, Quaternion>>(); readonly List<Vector3> kWalls = new List<Vector3>();
        sealed class MB
        {   // lihtne võrgu koostaja: kastid ja prismad, iga alammesh oma värv, tahunormaalid
            public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector3> n = new List<Vector3>(); public readonly List<int>[] t;
            public MB(int subs) { t = new List<int>[subs]; for (int i = 0; i < subs; i++) t[i] = new List<int>(); }
            void Quad(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var nn = Vector3.Cross(b - a, d - a).normalized; int i0 = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int k = 0; k < 4; k++) n.Add(nn);
                t[s].Add(i0); t[s].Add(i0 + 1); t[s].Add(i0 + 2); t[s].Add(i0); t[s].Add(i0 + 2); t[s].Add(i0 + 3);
            }
            public void Box(int s, Vector3 c, Vector3 size, Quaternion r)
            {
                var e = size * .5f; Vector3 P(float x, float y, float z) => c + r * new Vector3(x * e.x, y * e.y, z * e.z);
                Quad(s, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1)); Quad(s, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
                Quad(s, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1)); Quad(s, P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1));
                Quad(s, P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1)); Quad(s, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1));
            }
            public void Flat(int s, Vector3 c, Quaternion r, float rx, float rz, int sides)
            {   // lame ebakorrapärane ketas (ainult pealmine pind)
                var up = r * Vector3.up; int i0 = v.Count; v.Add(c); n.Add(up);
                for (int k = 0; k < sides; k++) { float a = k * Mathf.PI * 2 / sides; float j = .8f + ((k * 37 + sides * 11) % 7) / 7f * .35f; v.Add(c + r * new Vector3(Mathf.Cos(a) * rx * j, 0, Mathf.Sin(a) * rz * j)); n.Add(up); }
                for (int k = 0; k < sides; k++) { t[s].Add(i0); t[s].Add(i0 + 1 + (k + 1) % sides); t[s].Add(i0 + 1 + k); }
            }
            public void Prism(int s, Vector3 a, Vector3 b, float r, int sides, float rot0 = 0)
            {   // telg a→b, ots kaanega
                var ax = (b - a).normalized; var u = Vector3.Cross(ax, Mathf.Abs(ax.y) > .9f ? Vector3.right : Vector3.up).normalized; var w = Vector3.Cross(ax, u);
                for (int k = 0; k < sides; k++)
                {
                    float a0 = rot0 + k * Mathf.PI * 2 / sides, a1 = rot0 + (k + 1) * Mathf.PI * 2 / sides; Vector3 o0 = (u * Mathf.Cos(a0) + w * Mathf.Sin(a0)) * r, o1 = (u * Mathf.Cos(a1) + w * Mathf.Sin(a1)) * r;
                    Quad(s, a + o0, a + o1, b + o1, b + o0);
                    int i0 = v.Count; v.Add(b); v.Add(b + o0); v.Add(b + o1); for (int q = 0; q < 3; q++) n.Add(ax); t[s].Add(i0); t[s].Add(i0 + 1); t[s].Add(i0 + 2);
                    i0 = v.Count; v.Add(a); v.Add(a + o1); v.Add(a + o0); for (int q = 0; q < 3; q++) n.Add(-ax); t[s].Add(i0); t[s].Add(i0 + 1); t[s].Add(i0 + 2);
                }
            }
        }
        /// ilu 26: MB → üks alammesh, värv paletitekstuurist (UV tipu kaupa) → 1 joonistus tüki kohta (enne 7–9 alammeshi × tükid)
        static Material PalMat(Color[] cols, string name)
        {
            int W = cols.Length * 2; var t = new Texture2D(W, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name + "_palett" };
            var px = new Color[W * 2]; for (int i = 0; i < W; i++) { px[i] = cols[i / 2]; px[W + i] = cols[i / 2]; } t.SetPixels(px); t.Apply(false, true);
            var m = Mats.Lit(Color.white, .15f); m.SetTexture("_BaseMap", t); m.name = name; return m;
        }
        GameObject MBObj(MB mb, Material pal, int nCol, string name, bool shadow)
        {
            var uv = new Vector2[mb.v.Count]; var tri = new List<int>();
            for (int s = 0; s < mb.t.Length; s++) { var c = new Vector2((s + .5f) / nCol, .5f); foreach (int i in mb.t[s]) uv[i] = c; tri.AddRange(mb.t[s]); }
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.SetVertices(mb.v); m.SetNormals(mb.n); m.uv = uv; m.SetTriangles(tri, 0); m.RecalculateBounds();
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = pal; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return go;
        }
        struct Ent { public string t; public Vector3 p; public Quaternion r; public Vector3 s; public int i; }
        object andm; Material cliffMat; readonly List<Vector4> hills = new List<Vector4>(); // ilu 30: kaljupaljandite rühmad x, z, r (puud eemale)
        bool InHill(Vector3 p) { foreach (var h in hills) { float dx = p.x - h.x, dz = p.z - h.y; if (dx * dx + dz * dz < h.z * h.z * .95f) return true; } return false; }
        /// ilu 30 (Gemini): saare tagaosa olemasolevate künkade harjadele hallid kaljupaljandid (künka kuju ei muutu).
        /// Harja punkt = kõrgem kui mõlemad naabrid 8 m kaugusel; mitte majade/teede/vee juures; rühmas 2–5 tahulist kivi, 2–6 m maast, osaliselt rohus
        void BackHills(List<Ent> ents)
        {
            if (Env.Hide("taustamaed")) return; var sw = System.Diagnostics.Stopwatch.StartNew();
            var segs = new List<Vector4>(); var segW = new List<float>(); var rl = Json.L(andm, "rajad");
            if (rl != null) foreach (var r in rl)
                {
                    float w = Json.F(r, "laius", 4); var pl = Json.L(r, "punktid"); if (pl == null) continue; Vector2? prev = null;
                    foreach (var q in pl) { var ql = q as List<object>; if (ql == null || ql.Count < 3) continue; var c = new Vector2(System.Convert.ToSingle(ql[0]), System.Convert.ToSingle(ql[2])); if (prev != null) { segs.Add(new Vector4(prev.Value.x, prev.Value.y, c.x, c.y)); segW.Add(w); } prev = c; }
                }
            string[] nat = { "Tree", "Pine", "Flower", "Plant", "Grass", "Clover", "Fern", "Bush", "Mushroom" };
            var hard = new List<Vector2>(); foreach (var e in ents) { bool nt = false; foreach (var k in nat) if (e.t.Contains(k)) { nt = true; break; } if (!nt) hard.Add(new Vector2(e.p.x, e.p.z)); }
            var cand = new List<Vector3>(); System.Func<float, float, float> G = (x, z) => M.GroundY(new Vector3(x, 0, z));
            for (float z = -250; z < -60; z += 4)
                for (float x = -260; x < 260; x += 4)
                {
                    if (z > -90 || (new Vector2(x + 10, z + 10)).magnitude < 110) continue;
                    float c = G(x, z); if (c < 2) continue; bool ok = true;
                    for (int k = 0; k < 8 && ok; k++) { float a = k * Mathf.PI / 4; if (G(x + Mathf.Cos(a) * 10, z + Mathf.Sin(a) * 10) < 0) ok = false; }
                    if (!ok) continue; bool rid = false;
                    for (int k = 0; k < 4 && !rid; k++) { float a = k * Mathf.PI / 4, dx = Mathf.Cos(a) * 8, dz = Mathf.Sin(a) * 8, h1 = c - G(x + dx, z + dz), h2 = c - G(x - dx, z - dz); if (h1 > 1 && h2 > 1 && h1 < 10 && h2 < 10) rid = true; }
                    if (!rid || Area(alad2, x, z).g > .5f) continue;
                    var p2 = new Vector2(x, z); foreach (var hp in hard) if ((hp - p2).sqrMagnitude < 81) { ok = false; break; }
                    for (int i = 0; i < segs.Count && ok; i++) { var A = new Vector2(segs[i].x, segs[i].y); var ab = new Vector2(segs[i].z, segs[i].w) - A; float t = Mathf.Clamp01(Vector2.Dot(p2 - A, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); if ((A + ab * t - p2).magnitude - segW[i] * .5f < 8) ok = false; }
                    if (ok && (new Vector2(turgP.x, turgP.z) - p2).magnitude < 30) ok = false;
                    if (ok) cand.Add(new Vector3(x, c, z));
                }
            cand.Sort((a, b) => b.y.CompareTo(a.y)); var pick = new List<Vector3>();
            foreach (var c in cand) { bool far = true; foreach (var q in pick) if ((new Vector2(c.x - q.x, c.z - q.z)).sqrMagnitude < 15 * 15) { far = false; break; } if (far) pick.Add(c); }
            if (pick.Count == 0) { Debug.Log("[K] kaljupaljandid: kohti pole"); return; }
            var ico = IcoSphere(); var vv = new List<Vector3>(); var nn = new List<Vector3>(); var uv = new List<Vector2>(); var tt = new List<int>(); int nR = 0;
            for (int pi = 0; pi < pick.Count; pi++)
            {
                var c = pick[pi]; int nr = 2 + (int)(U.Hash(pi, 1, 901) * 3.99f); float ang0 = U.Hash(pi, 2, 901) * 6.28f;
                for (int j = 0; j < nr; j++)
                {
                    float a = ang0 + j * 2.4f, d = j == 0 ? 0 : 1.6f + U.Hash(pi, j, 902) * 2.8f; var q = new Vector3(c.x + Mathf.Cos(a) * d, 0, c.z + Mathf.Sin(a) * d);
                    float hgt = (j == 0 ? 3.5f : 2f) + U.Hash(pi, j, 903) * (j == 0 ? 2.5f : 2.2f), sx = .8f + U.Hash(pi, j, 904) * 1.6f, sz = .8f + U.Hash(pi, j, 905) * 1.4f, sy = hgt * .62f; // nähtav kõrgus ~ hgt
                    q.y = M.GroundY(q) - sy * .55f + hgt * .5f - .4f;
                    var rot = Quaternion.Euler((U.Hash(pi, j, 906) - .5f) * 22, U.Hash(pi, j, 907) * 360, (U.Hash(pi, j, 908) - .5f) * 22);
                    var P = new Vector3[ico.Key.Length];
                    for (int k = 0; k < P.Length; k++) { var v0 = ico.Key[k]; float nz = .82f + U.Hash3((int)(v0.x * 9) + pi * 31, (int)(v0.y * 9) + j * 17, (int)(v0.z * 9), 909) * .36f; P[k] = q + rot * new Vector3(v0.x * sx * nz, v0.y * sy * nz * (v0.y > 0 ? 1 : .7f), v0.z * sz * nz); }
                    var T = ico.Value;
                    for (int t = 0; t < T.Length; t += 3)
                    {
                        var A = P[T[t]]; var B = P[T[t + 1]]; var C = P[T[t + 2]]; var fn = Vector3.Cross(B - A, C - A).normalized; var an = new Vector3(Mathf.Abs(fn.x), Mathf.Abs(fn.y), Mathf.Abs(fn.z));
                        foreach (var p in new[] { A, B, C }) { tt.Add(vv.Count); vv.Add(p); nn.Add(fn); uv.Add((an.y > an.x && an.y > an.z ? new Vector2(p.x, p.z) : an.x > an.z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) * .14f); }
                    }
                    nR++;
                }
                hills.Add(new Vector4(c.x, c.z, 5.5f, 0));
            }
            var m = new Mesh { name = "kaljupaljandid", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(vv); m.SetNormals(nn); m.SetUVs(0, uv); m.SetTriangles(tt, 0); m.RecalculateBounds();
            var go = new GameObject("kaljupaljandid"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = rockLight != null ? rockLight : cliffMat != null ? cliffMat : hillRock; go.AddComponent<MeshCollider>().sharedMesh = m; // vaikekiht → Walk näeb kivi
            Debug.Log("[K] kaljupaljandid: " + pick.Count + " rühma, " + nR + " kivi, " + tt.Count / 3 + " kolmnurka, " + sw.ElapsedMilliseconds + " ms");
        }
        static KeyValuePair<Vector3[], int[]> icoC;
        static KeyValuePair<Vector3[], int[]> IcoSphere()
        {   // ikosaeeder, 1× jagatud (42 tippu, 80 tahku) – tahuline kivi
            if (icoC.Key != null) return icoC; float t = (1 + Mathf.Sqrt(5)) / 2;
            var v = new List<Vector3> { new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var mid = new Dictionary<long, int>(); var o = new List<int>();
            System.Func<int, int, int> M2 = (a, b) => { long k = a < b ? (long)a * 1000 + b : (long)b * 1000 + a; if (!mid.TryGetValue(k, out int r)) { r = v.Count; v.Add(((v[a] + v[b]) * .5f).normalized); mid[k] = r; } return r; };
            for (int i = 0; i < f.Length; i += 3) { int a = f[i], b = f[i + 1], c = f[i + 2], ab = M2(a, b), bc = M2(b, c), ca = M2(c, a); o.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca }); }
            icoC = new KeyValuePair<Vector3[], int[]>(v.ToArray(), o.ToArray()); return icoC;
        }
        int hN; Vector3[] hCen, hOD, hAL, hAx, hAz; Vector2[] hHalf; readonly List<Vector4> kClear = new List<Vector4>(); // x, z, r², y
        readonly List<Vector3[]> yards = new List<Vector3[]>(); // [kese, OD·ulatus, AL·ulatus] – aia sees muru madal
        /// ilu 22: majade ristkülikud (enne Villages ja puid) + lagendik 9 m maja ümber + küla kaadri punkt
        void HouseCalc()
        {
            hN = 0; if (kDoors.Count == 0) return;
            // majad: seinad lähima ukse järgi → ristkülik ukse teljestikus
            int H = kDoors.Count; var lo = new Vector2[H]; var hi = new Vector2[H]; var ax = new Vector3[H]; var az = new Vector3[H];
            for (int h = 0; h < H; h++)
            {
                var f = kDoors[h].Value * Vector3.forward; f.y = 0; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward; az[h] = f.normalized; ax[h] = Vector3.Cross(Vector3.up, az[h]);
                lo[h] = new Vector2(-1, -1); hi[h] = new Vector2(1, 1);
            }
            foreach (var w in kWalls)
            {
                int best = -1; float bd = 100;
                for (int h = 0; h < H; h++) { var d = w - kDoors[h].Key; float dy = d.y; d.y = 0; if (dy < -1.5f || dy > 14) continue; float m = d.sqrMagnitude; if (m < bd) { bd = m; best = h; } }
                if (best < 0) continue; var dd = w - kDoors[best].Key; var pp = new Vector2(Vector3.Dot(dd, ax[best]), Vector3.Dot(dd, az[best]));
                lo[best] = Vector2.Min(lo[best], pp); hi[best] = Vector2.Max(hi[best], pp);
            }
            var cen = new Vector3[H]; var outD = new Vector3[H]; var along = new Vector3[H]; var half = new Vector2[H];
            for (int h = 0; h < H; h++)
            {
                lo[h] -= Vector2.one * .6f; hi[h] += Vector2.one * .6f; var c2 = (lo[h] + hi[h]) * .5f; half[h] = (hi[h] - lo[h]) * .5f;
                cen[h] = kDoors[h].Key + ax[h] * c2.x + az[h] * c2.y; var rel = new Vector2(-c2.x / Mathf.Max(.1f, half[h].x), -c2.y / Mathf.Max(.1f, half[h].y)); // uks keskme suhtes
                if (Mathf.Abs(rel.x) > Mathf.Abs(rel.y)) { outD[h] = ax[h] * Mathf.Sign(rel.x); along[h] = az[h]; } else { outD[h] = az[h] * Mathf.Sign(rel.y); along[h] = ax[h]; }
            }
            hN = H; hCen = cen; hOD = outD; hAL = along; hHalf = half; hAx = ax; hAz = az; Vector3 best3 = Vector3.zero; int bestN = 0;
            for (int h = 0; h < H; h++)
            {
                float r = Mathf.Max(half[h].x, half[h].y) + 9; kClear.Add(new Vector4(cen[h].x, cen[h].z, r * r, cen[h].y));
                int nNear = 0; for (int g = 0; g < H; g++) if ((kDoors[g].Key - kDoors[h].Key).sqrMagnitude < 40 * 40) nNear++; if (nNear > bestN) { bestN = nNear; best3 = kDoors[h].Key; }
            }
            if (bestN > 0) { best3.y = M.GroundY(best3); M.Pts["kyla"] = best3; }
        }
        bool InClearing(Vector3 p)
        {
            foreach (var c in kClear) { float dx = p.x - c.x, dz = p.z - c.y; if (dx * dx + dz * dz < c.z && (p.y == 0 || Mathf.Abs(p.y - c.w) < 12)) return true; }
            return false;
        }
        bool InYard(float x, float z)
        {
            foreach (var y in yards)
            {
                var d = new Vector3(x - y[0].x, 0, z - y[0].z); float a = y[1].sqrMagnitude, b = y[2].sqrMagnitude;
                if (Mathf.Abs(Vector3.Dot(d, y[1])) < a && Mathf.Abs(Vector3.Dot(d, y[2])) < b) return true;
            }
            return false;
        }
        int Villages(Dictionary<string, List<int>> cache)
        {
            if (hN == 0) return 0;
            int q = Look.I != null ? Look.I.Quality : 2; bool rich = q > 0; // MADAL: ainult rada ja aed
            // 0 puit, 1 kivi, 2 muld, 3 punane, 4 kollane, 5 lilla, 6 leheroheline
            var cols = new[] { new Color(.78f, .62f, .42f), new Color(.68f, .66f, .62f), new Color(.36f, .25f, .17f), new Color(1f, .12f, .14f), new Color(1f, .88f, .1f), new Color(.72f, .3f, 1f), new Color(.3f, .58f, .22f), new Color(.95f, .94f, .9f), new Color(1f, .45f, .7f) }; // ilu 22: hele puit, 7 valge aed, 8 roosa
            int H = hN; var cen = hCen; var outD = hOD; var along = hAL; var half = hHalf; var ax = hAx; var az = hAz;
            System.Func<Vector3, int, bool> inHouse = (p, skip) =>
            {
                for (int h = 0; h < H; h++) { if (h == skip) continue; var d = p - cen[h]; if (Mathf.Abs(Vector3.Dot(d, ax[h])) < half[h].x + .5f && Mathf.Abs(Vector3.Dot(d, az[h])) < half[h].y + .5f) return true; }
                return false;
            };
            System.Func<float, float, bool> road = (x, z) => { var a2 = Area(alad2, x, z); return a2.r > .1f || a2.g > .1f; };
            var mbs = new Dictionary<long, MB>(); int nObj = 0;
            for (int h = 0; h < H; h++)
            {
                var door = kDoors[h].Key; float gy = M.GroundY(door); if (Mathf.Abs(gy - door.y) > 2.5f) continue; // uks pole maapinnal (rõdu, kalju)
                long key = Key(Mathf.FloorToInt(door.x / 60), Mathf.FloorToInt(door.z / 60)); if (!mbs.TryGetValue(key, out var mb)) mbs[key] = mb = new MB(9);
                float fd = 2.2f + U.Hash(h, 3, 501) * 1.4f; // aed 2–4 m maja seintest
                // seina keskpunkt ukse küljel → ukse ette
                Vector3 OD = outD[h], AL = along[h]; var c0 = cen[h]; float hd = Mathf.Abs(Vector3.Dot(door - c0, OD)) > .1f ? Mathf.Abs(Vector3.Dot(door - c0, OD)) : (OD == ax[h] || OD == -ax[h] ? half[h].x : half[h].y);
                var wallP = door + OD * .35f; float pathEnd = fd + 1.4f;
                // 1) kivirada uksest õuest välja (kuni teeni või aiast 1,4 m välja)
                for (float d = .3f; d < 7; d += .62f)
                {
                    var p = wallP + OD * d + AL * ((U.Hash(h, (int)(d * 10), 502) - .5f) * .16f); p.y = M.GroundY(p);
                    if (Hole(p) || inHouse(p, h)) break; if (d > 1.6f && road(p.x, p.z)) break; if (d > pathEnd && d > 1.6f) break;
                    float r = .26f + U.Hash(h, (int)(d * 10), 503) * .1f; mb.Prism(1, p + Vector3.up * -.02f, p + Vector3.up * .05f, r, 7, U.Hash(h, (int)(d * 10), 504) * 3); nObj++;
                }
                // 2) puitaed (värav raja kohal); post 1,6 m, kaks lati; ei teele, teise maja sisse, järsule ega auku
                float eAl = Mathf.Abs(Vector3.Dot(AL, ax[h])) > .5f ? half[h].x : half[h].y, eOd = Mathf.Abs(Vector3.Dot(OD, ax[h])) > .5f ? half[h].x : half[h].y;
                if (!Env.Hide("oumuru")) yards.Add(new[] { c0, OD * (eOd + fd), AL * (eAl + fd) });
                int fm = U.Hash(h, 19, 522) < .3f ? 7 : 0; // 30 % valgeks värvitud aiad
                Vector3[] cr = { c0 + OD * (eOd + fd) + AL * (eAl + fd), c0 + OD * (eOd + fd) - AL * (eAl + fd), c0 - OD * (eOd + fd) - AL * (eAl + fd), c0 - OD * (eOd + fd) + AL * (eAl + fd) };
                for (int e = 0; e < 4; e++)
                {
                    Vector3 a = cr[e], b = cr[(e + 1) % 4]; float len = Vector3.Distance(a, b); int nP = Mathf.Max(1, Mathf.RoundToInt(len / 1.6f));
                    Vector3 prev = Vector3.zero; bool hasPrev = false;
                    for (int k = 0; k <= nP; k++)
                    {
                        var p = Vector3.Lerp(a, b, k / (float)nP); p.y = M.GroundY(p);
                        bool gate = e == 0 && Mathf.Abs(Vector3.Dot(p - door, AL)) < .85f; // e 0 = ukse ees olev külg
                        bool ok = !gate && !Hole(p) && !road(p.x, p.z) && !inHouse(p, h) && M.Slope(p) < 32 && Mathf.Abs(p.y - gy) < 3;
                        if (!ok) { hasPrev = false; continue; }
                        mb.Box(fm, p + Vector3.up * .44f, new Vector3(.14f, .88f, .14f), Quaternion.LookRotation(b - a)); mb.Box(fm, p + Vector3.up * .9f, new Vector3(.17f, .05f, .17f), Quaternion.LookRotation(b - a)); nObj++;
                        if (hasPrev && Mathf.Abs(prev.y - p.y) < .9f)
                        {
                            var mid = (prev + p) * .5f; var dir = p - prev; var rr = Quaternion.LookRotation(dir); float L2 = dir.magnitude;
                            mb.Box(fm, mid + Vector3.up * .36f, new Vector3(.08f, .11f, L2), rr); mb.Box(fm, mid + Vector3.up * .7f, new Vector3(.08f, .11f, L2), rr);
                        }
                        prev = p; hasPrev = true;
                    }
                }
                if (!rich) continue;
                // 3) 1–2 lillepeenart seina ees ukse kõrval
                int nb = U.Hash(h, 7, 505) < .5f ? 1 : 2;
                for (int bI = 0; bI < nb; bI++)
                {
                    float sg = bI == 0 ? (U.Hash(h, 8, 506) < .5f ? 1 : -1) : -(U.Hash(h, 8, 506) < .5f ? 1 : -1);
                    var bc = wallP + OD * .75f + AL * sg * (1.95f + U.Hash(h, 9, 507) * .5f); bc.y = M.GroundY(bc);
                    if (Hole(bc) || road(bc.x, bc.z) || inHouse(bc, h) || M.Slope(bc) > 25) continue;
                    var rb = Quaternion.LookRotation(OD); mb.Box(2, bc + Vector3.up * .06f, new Vector3(2.55f, .16f, .93f), rb); nObj++; // ilu 22: 1,5× suurem
                    for (int f = 0; f < 34; f++)
                    {
                        float u = (U.Hash(h * 31 + bI, f, 508) - .5f) * 2.3f, v = (U.Hash(h * 31 + bI, f, 509) - .5f) * .74f; var fp = bc + AL * u + OD * v;
                        float hh = .22f + U.Hash(h * 31 + bI, f, 510) * .2f; mb.Box(6, fp + Vector3.up * (hh * .5f + .1f), new Vector3(.06f, hh, .06f), rb);
                        if (f % 3 == 0) mb.Box(6, fp + Vector3.up * .2f, new Vector3(.22f, .1f, .22f), Quaternion.Euler(0, U.Hash(h, f, 514) * 90, 0)); // lehepadjad
                        float cu = U.Hash(h * 31 + bI, f, 511); int col = cu < .3f ? 3 : cu < .55f ? 4 : cu < .8f ? 5 : 8; float fs = .15f + U.Hash(h * 31 + bI, f, 512) * .09f;
                        mb.Box(col, fp + Vector3.up * (hh + .12f), new Vector3(fs, fs * .75f, fs), Quaternion.Euler(0, U.Hash(h, f, 513) * 90, 45));
                    }
                }
                // 4) 30 %: puuriit või pink maja küljel; 5) 20 %: viljapuu aia nurgas
                float rp = U.Hash(h, 11, 514);
                if (rp < .3f)
                {
                    float sg = U.Hash(h, 12, 515) < .5f ? 1 : -1; var sp = c0 + AL * sg * (eAl + .7f) + OD * ((U.Hash(h, 13, 516) - .5f) * eOd); sp.y = M.GroundY(sp);
                    if (!Hole(sp) && !road(sp.x, sp.z) && !inHouse(sp, h) && M.Slope(sp) < 25)
                    {
                        if (rp < .15f)
                        {   // puuriit: palgid piki seina, 3 rida
                            for (int row = 0; row < 3; row++) for (int k = 0; k < 4 - row; k++)
                                {
                                    var lp = sp + OD * ((k - (3 - row) * .5f) * .27f) + Vector3.up * (.13f + row * .23f);
                                    mb.Prism(0, lp - AL * .55f, lp + AL * .55f, .13f, 7, k * .7f);
                                }
                        }
                        else
                        {   // pink: istme laud + 2 jalga + seljatugi, nägu seinast eemale
                            var fw = AL * sg; var rb = Quaternion.LookRotation(fw);
                            mb.Box(0, sp + Vector3.up * .45f, new Vector3(1.4f, .06f, .42f), rb);
                            mb.Box(0, sp + OD * .55f + Vector3.up * .21f, new Vector3(.08f, .42f, .38f), rb); mb.Box(0, sp - OD * .55f + Vector3.up * .21f, new Vector3(.08f, .42f, .38f), rb);
                            mb.Box(0, sp - fw * .2f + Vector3.up * .78f, new Vector3(1.4f, .3f, .05f), rb);
                        }
                        nObj++;
                    }
                }
                if (U.Hash(h, 14, 517) < .2f)
                {
                    float s1 = U.Hash(h, 15, 518) < .5f ? 1 : -1; var tp = c0 + AL * s1 * (eAl + fd * .55f) - OD * (eOd + fd * .45f); tp.y = M.GroundY(tp);
                    if (!Hole(tp) && !road(tp.x, tp.z) && !inHouse(tp, -1) && M.Slope(tp) < 22 && Put("CommonTree_" + (2 + (int)(U.Hash(h, 16, 519) * 2.99f)), tp, Quaternion.Euler(0, U.Hash(h, 17, 520) * 360, 0), Vector3.one * (.62f + U.Hash(h, 18, 521) * .2f), cache)) nObj++;
                }
            }
            var pal = PalMat(cols, "kylaaiad");
            foreach (var kv in mbs) if (kv.Value.v.Count > 0) MBObj(kv.Value, pal, cols.Length, "kylaaiad", false); // madalad asjad (< 1,5 m) varjuta
            Debug.Log("[K] küla õued: majad " + H + ", osi " + nObj + ", tükke " + mbs.Count);
            return nObj;
        }

        // ---------- muru ja lilled kaamera ümber (alad G) ----------
        // maapind (lihv 6): UV = maailmatasand üle kogu saare → põhitekstuur on toonikaart (laigud, orud tumedamad, metsaalune, lilled = rohututid),
        // rohu tera tuleb detailikaardina (mall „Ground“, _DETAIL_MULX2) → kaugelt pole ühtlane vaip ega korduv muster
        Material ground; byte[] gmask; const int GM = 512; // gmask: 1 = siin on muru (maapinna kolmnurgad), rohi ja puud ainult siia
        Material Ground(Material src)
        {
            if (ground != null) return ground;
            var gt = src.GetTexture("_BaseMap") as Texture2D; var nt = src.HasProperty("_BumpMap") ? src.GetTexture("_BumpMap") : null;
            ground = Mats.Ground(); ground.name = src.name;
            ground.SetTexture("_BaseMap", ToneMap()); ground.SetTextureScale("_BaseMap", Vector2.one); ground.SetTextureOffset("_BaseMap", Vector2.zero);
            ground.SetColor("_BaseColor", Color.white); ground.SetFloat("_Smoothness", .04f);
            ground.SetFloat("_SpecularHighlights", 0); ground.SetFloat("_EnvironmentReflections", 0);
            ground.SetTexture("_BumpMap", null);
            GrainX = !Env.Hide("murudetail"); var swG = System.Diagnostics.Stopwatch.StartNew(); var d = Grain(gt); Debug.Log("[K] aeg: murudetail " + swG.ElapsedMilliseconds + " ms"); if (d != null) ground.SetTexture("_DetailAlbedoMap", d);
            if (nt != null) ground.SetTexture("_DetailNormalMap", nt);
            float rep = L / 3.2f; ground.SetTextureScale("_DetailAlbedoMap", new Vector2(rep, rep));
            ground.SetFloat("_DetailAlbedoMapScale", 1); ground.SetFloat("_DetailNormalMapScale", .7f);
            ground.EnableKeyword("_DETAIL_MULX2"); ground.EnableKeyword("_NORMALMAP");
            return ground;
        }
        /// ilu 57u (robot treppide ülevaatus: T28–T31, T34 „suur valge tekstuurita kast trepi kõrval“ = kaljuruumid_th_krohv_27/28/29):
        /// kaljuruumide krohv saab trepi kivi (kaljuruumid_th_kiviplokk_17 materjal), UV kasti järgi maailmas (0,455/m nagu ääris). Lipp krohvkivi.
        int KrohvKivi(GameObject go)
        {
            Material st = null; foreach (var mr in go.GetComponentsInChildren<MeshRenderer>()) if (mr.name == "kaljuruumid_th_kiviplokk_17") { st = mr.sharedMaterial; break; }
            if (st == null) return 0; int n = 0;
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
            {
                if (!mr.name.StartsWith("kaljuruumid_th_krohv")) continue; var mf = mr.GetComponent<MeshFilter>(); var ms = mf != null ? mf.sharedMesh : null; if (ms == null || !ms.isReadable) continue;
                var v = ms.vertices; var tf = mr.transform; var tri = new List<int>(); for (int s0 = 0; s0 < ms.subMeshCount; s0++) tri.AddRange(ms.GetTriangles(s0));
                var nv = new Vector3[tri.Count]; var nn = new Vector3[tri.Count]; var nu = new Vector2[tri.Count]; var nt = new int[tri.Count];
                for (int i = 0; i + 2 < tri.Count; i += 3)
                {
                    Vector3 a = v[tri[i]], b = v[tri[i + 1]], c = v[tri[i + 2]]; var fn = Vector3.Cross(b - a, c - a).normalized; var wn = tf.TransformDirection(fn); float ax = Mathf.Abs(wn.x), ay = Mathf.Abs(wn.y), az = Mathf.Abs(wn.z);
                    for (int j = 0; j < 3; j++)
                    {
                        var p = tf.TransformPoint(v[tri[i + j]]); nv[i + j] = v[tri[i + j]]; nn[i + j] = fn; nt[i + j] = i + j;
                        nu[i + j] = (ay >= ax && ay >= az ? new Vector2(p.x, p.z) : ax >= az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) * .455f;
                    }
                }
                var m2 = new Mesh { name = ms.name + "_kivi", indexFormat = IndexFormat.UInt32 }; m2.vertices = nv; m2.normals = nn; m2.uv = nu; m2.SetTriangles(nt, 0); m2.RecalculateBounds(); m2.RecalculateTangents();
                mf.sharedMesh = m2; mr.sharedMaterials = new[] { st }; var mc = mr.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = m2; n++;
            }
            return n;
        }
        void PlanarUV(Mesh mesh, int sub, Transform tr, bool mask = true)
        {
            if (sub >= mesh.subMeshCount) return;
            var v = mesh.vertices; var uv = new List<Vector2>(); mesh.GetUVs(0, uv);
            if (uv.Count != v.Length) uv = new List<Vector2>(new Vector2[v.Length]);
            var idx = mesh.GetIndices(sub); var w = new Vector2[v.Length]; var done = new bool[v.Length];
            foreach (int k in idx)
                if (!done[k])
                {
                    done[k] = true; var p = tr.TransformPoint(v[k]);
                    uv[k] = new Vector2((p.x - nurk.x) / L, (p.z - nurk.z) / L); w[k] = uv[k] * GM;
                }
            mesh.SetUVs(0, uv);
            if (gmask == null) gmask = new byte[GM * GM];
            if (mask) for (int t = 0; t + 2 < idx.Length; t += 3) Tri(w[idx[t]], w[idx[t + 1]], w[idx[t + 2]]);
        }
        void Tri(Vector2 a, Vector2 b, Vector2 c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)))), x1 = Mathf.Min(GM - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)))), y1 = Mathf.Min(GM - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            float d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y); if (Mathf.Abs(d) < 1e-6f) return;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + .5f, py = y + .5f;
                    float l1 = ((b.y - c.y) * (px - c.x) + (c.x - b.x) * (py - c.y)) / d, l2 = ((c.y - a.y) * (px - c.x) + (a.x - c.x) * (py - c.y)) / d;
                    if (l1 >= -.08f && l2 >= -.08f && l1 + l2 <= 1.08f) gmask[y * GM + x] = 1;
                }
        }
        /// muru siin? r = varu meetrites (kõik ruudud raadiuses peavad olema muru)
        bool OnMeadow(float wx, float wz, float r = 0)
        {
            if (gmask == null) return true;
            float cs = L / GM; int cx = Mathf.FloorToInt((wx - nurk.x) / cs), cz = Mathf.FloorToInt((wz - nurk.z) / cs), k = Mathf.CeilToInt(r / cs);
            for (int z = cz - k; z <= cz + k; z++) for (int x = cx - k; x <= cx + k; x++)
                {
                    if (x < 0 || z < 0 || x >= GM || z >= GM || gmask[z * GM + x] == 0) return false;
                }
            return true;
        }
        bool RoadSoft;
        Texture2D ToneMap()
        {
            RoadSoft = !Env.Hide("teeserv"); var sw = System.Diagnostics.Stopwatch.StartNew();
            const int S = 1024, Q = 256; float cq = L / Q;
            // jämedad väljad 2 m sammuga: kõrgus → nõgusus (orud tumedamad, harjad heledamad)
            var h = new float[Q * Q];
            for (int z = 0; z < Q; z++) for (int x = 0; x < Q; x++) { int ix = Mathf.Min(N - 1, x * (N - 1) / (Q - 1)), iz = Mathf.Min(N - 1, z * (N - 1) / (Q - 1)); h[z * Q + x] = M.Hm[iz * N + ix]; }
            var hb = Blur(Blur(h, Q, 4), Q, 4);
            Color dark = new Color(.27f, .45f, .13f), lush = new Color(.44f, .66f, .19f), sunny = new Color(.63f, .76f, .25f), warm = new Color(.72f, .72f, .33f), dry = new Color(.76f, .7f, .38f), forest = new Color(.17f, .33f, .1f), sand = new Color(.55f, .52f, .3f), rock = new Color(.4f, .4f, .3f), path = new Color(.5f, .45f, .28f);
            // ilu 24: alade kaardid massiividesse ja silmused paralleelselt (GetPixelBilinear 1M× + üks lõim → 1,3 s)
            Color32[] pA = alad != null ? alad.GetPixels32() : null, pA2 = alad2 != null ? alad2.GetPixels32() : null, pV = valgus != null ? valgus.GetPixels32() : null;
            int wA = alad != null ? alad.width : 1, hA = alad != null ? alad.height : 1, wA2 = alad2 != null ? alad2.width : 1, hA2 = alad2 != null ? alad2.height : 1, wV = valgus != null ? valgus.width : 1, hV = valgus != null ? valgus.height : 1;
            bool soft = RoadSoft, hasV = pV != null, sage = !Env.Hide("taganiit"), sandB = !Env.Hide("kallasliiv");
            float[] wdist = null; int wdW = 1, wdH = 1; // ilu 32: kaugus veest (alad2 G > .5) pikslites, chamfer 2 käiku
            if (sandB && pA2 != null)
            {
                int W2 = (wA2 + 1) / 2, H2 = (hA2 + 1) / 2; wdist = new float[W2 * H2]; // ilu 33: poole lahutusega (4× kiirem); väärtus = alad2 pikslites
                for (int y = 0; y < H2; y++) for (int x = 0; x < W2; x++) wdist[y * W2 + x] = pA2[Mathf.Min(hA2 - 1, y * 2) * wA2 + Mathf.Min(wA2 - 1, x * 2)].g > 128 ? 0 : 1e5f;
                float q; const float A = 2, B = 2.828f; // poollahutuse samm = 2 alad2 pikslit
                for (int y = 0; y < H2; y++) for (int x = 0; x < W2; x++) { int i = y * W2 + x; float d = wdist[i]; if (d == 0) continue; if (x > 0 && (q = wdist[i - 1] + A) < d) d = q; if (y > 0 && (q = wdist[i - W2] + A) < d) d = q; if (x > 0 && y > 0 && (q = wdist[i - W2 - 1] + B) < d) d = q; if (x < W2 - 1 && y > 0 && (q = wdist[i - W2 + 1] + B) < d) d = q; wdist[i] = d; }
                for (int y = H2 - 1; y >= 0; y--) for (int x = W2 - 1; x >= 0; x--) { int i = y * W2 + x; float d = wdist[i]; if (d == 0) continue; if (x < W2 - 1 && (q = wdist[i + 1] + A) < d) d = q; if (y < H2 - 1 && (q = wdist[i + W2] + A) < d) d = q; if (x < W2 - 1 && y < H2 - 1 && (q = wdist[i + W2 + 1] + B) < d) d = q; if (x > 0 && y < H2 - 1 && (q = wdist[i + W2 - 1] + B) < d) d = q; wdist[i] = d; }
                wdW = W2; wdH = H2;
                Debug.Log("[K] aeg: kallasliiva kaugusväli " + sw.ElapsedMilliseconds + " ms");
            }
            var tq = new Color[Q * Q];
            System.Threading.Tasks.Parallel.For(0, Q, z =>
            {
                for (int x = 0; x < Q; x++)
                {
                    float u = (x + .5f) / Q, v = (z + .5f) / Q;
                    float n1 = Fbm(u, v, 6, 11), n2 = Fbm(u, v, 17, 23), n3 = Fbm(u, v, 40, 31);
                    var c = Color.Lerp(dark, lush, Mathf.SmoothStep(0, 1, n1 * 1.8f - .4f));
                    c = Color.Lerp(c, sunny, Mathf.SmoothStep(.52f, .74f, n2));
                    c = Color.Lerp(c, warm, Mathf.SmoothStep(.58f, .76f, n3) * .75f);
                    c = Color.Lerp(c, dry, Mathf.SmoothStep(.62f, .8f, Fbm(u, v, 28, 61)) * .5f); // ilu 2 (Gemini): kollakam ja laigulisem niit, vähem neoonrohelist
                    if (sage) { float back = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(120, 170, -10 - (nurk.z + v * L))); c = Color.Lerp(c, new Color(.66f, .76f, .38f), back * .5f); } // ilu 30: tagumised künkad heledam kollakam salveiroheline (Gemini)
                    var a = Smp(pA, wA, hA, u, v); var a2 = Smp(pA2, wA2, hA2, u, v);
                    c = Color.Lerp(c, forest, Mathf.Max(a.a * .7f, Mathf.SmoothStep(.56f, .68f, Fbm(u, v, 9, 41)) * .45f)); // metsaalune tumeroheline vöö (sama müra kui Groves)
                    c = Color.Lerp(c, sand, a.r * .55f); c = Color.Lerp(c, rock, a.b * .45f); if (!soft) c = Color.Lerp(c, path, a2.r * .5f);
                    float cv = hasV ? 0 : Mathf.Clamp((h[z * Q + x] - hb[z * Q + x]) * .06f, -.22f, .15f); c *= 1 + cv; // küpsetatud valgus sisaldab juba orge
                    c.a = 1; tq[z * Q + x] = c;
                }
            });
            var px = new Color32[S * S]; const int F = S / Q;
            System.Threading.Tasks.Parallel.For(0, S, y =>
            {
                for (int x = 0; x < S; x++)
                {
                    float gx = (x + .5f) / F - .5f, gy = (y + .5f) / F - .5f; int qx = Mathf.Clamp(Mathf.FloorToInt(gx), 0, Q - 2), qy = Mathf.Clamp(Mathf.FloorToInt(gy), 0, Q - 2); float fx = Mathf.Clamp01(gx - qx), fy = Mathf.Clamp01(gy - qy);
                    var c = Color.Lerp(Color.Lerp(tq[qy * Q + qx], tq[qy * Q + qx + 1], fx), Color.Lerp(tq[(qy + 1) * Q + qx], tq[(qy + 1) * Q + qx + 1], fx), fy);
                    float u = (x + .5f) / S, v = (y + .5f) / S;
                    if (soft && pA2 != null)
                    {   // ilu 22: tee/raja serv täislahutusega ja müraga (enne 2 m ruudud → sirge tume serv)
                        float rr2 = Smp(pA2, wA2, hA2, u, v).r + (Vn(u * 180, v * 180, 180, 97) - .5f) * .32f + (U.Hash(x, y, 9) - .5f) * .08f;
                        float rw = Mathf.SmoothStep(.18f, .5f, rr2); if (rw > 0) c = Color.Lerp(c, path * (.9f + U.Hash(x >> 1, y >> 1, 11) * .2f), rw * .6f);
                    }
                    if (wdist != null)
                    {   // ilu 31–32: vee ääres 1–2 m hele liiv/kruus, läheb sujuvalt rohuks (kaugusväli, mitte 16 proovi pikslis)
                        float dm = wdist[Mathf.Min(wdH - 1, (int)(v * wdH)) * wdW + Mathf.Min(wdW - 1, (int)(u * wdW))] * (L / wA2);
                        if (dm > 0 && dm < 2.6f) { float wsd = 1 - Mathf.SmoothStep(.9f, 2.5f, dm); c = Color.Lerp(c, new Color(.8f, .74f, .56f) * (.88f + U.Hash(x >> 1, y >> 1, 12) * .24f), wsd * (.55f + Vn(u * 300, v * 300, 300, 98) * .35f)); }
                    }
                    c *= .93f + U.Hash(x, y, 5) * .14f;
                    if (hasV) { float bv = Smp(pV, wV, hV, u, v).r * 2; c *= 1.22f + (bv - 1) * .5f; } // hall 128 = 1×; AO pehmemalt + niit heledam (Windowsi proov: muru liiga tume)
                    px[y * S + x] = c;
                }
            });
            var tx = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "toonikaart" };
            tx.SetPixels32(px); tx.Apply(true, true); Debug.Log("[K] aeg: toonikaart " + sw.ElapsedMilliseconds + " ms"); return tx;
        }
        /// bilineaarne proov massiivist (nagu GetPixelBilinear, servas clamp) – lõimes ohutu
        static Color Smp(Color32[] p, int w, int h, float u, float v)
        {
            if (p == null) return Color.clear;
            float fx = u * w - .5f, fy = v * h - .5f; int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy); float tx = fx - x0, ty = fy - y0;
            int x1 = Mathf.Clamp(x0 + 1, 0, w - 1), y1 = Mathf.Clamp(y0 + 1, 0, h - 1); x0 = Mathf.Clamp(x0, 0, w - 1); y0 = Mathf.Clamp(y0, 0, h - 1);
            Color32 a = p[y0 * w + x0], b = p[y0 * w + x1], c = p[y1 * w + x0], d = p[y1 * w + x1];
            float k = 1 / 255f, w00 = (1 - tx) * (1 - ty), w10 = tx * (1 - ty), w01 = (1 - tx) * ty, w11 = tx * ty;
            return new Color((a.r * w00 + b.r * w10 + c.r * w01 + d.r * w11) * k, (a.g * w00 + b.g * w10 + c.g * w01 + d.g * w11) * k, (a.b * w00 + b.b * w10 + c.b * w01 + d.b * w11) * k, (a.a * w00 + b.a * w10 + c.a * w01 + d.a * w11) * k);
        }
        static float[] Blur(float[] a, int Q, int r)
        {
            var t = new float[a.Length]; var o = new float[a.Length];
            for (int z = 0; z < Q; z++) for (int x = 0; x < Q; x++) { float s = 0; int n = 0; for (int k = -r; k <= r; k++) { int xx = x + k; if (xx < 0 || xx >= Q) continue; s += a[z * Q + xx]; n++; } t[z * Q + x] = s / n; }
            for (int z = 0; z < Q; z++) for (int x = 0; x < Q; x++) { float s = 0; int n = 0; for (int k = -r; k <= r; k++) { int zz = z + k; if (zz < 0 || zz >= Q) continue; s += t[zz * Q + x]; n++; } o[z * Q + x] = s / n; }
            return o;
        }
        /// rohu tera: halltoon ümber 0,5 (mulx2 → keskmiselt 1), veidi värvi alles
        static bool GrainX = true;
        static Texture2D Grain(Texture2D t)
        {
            if (t == null) return null; Color[] sp;
            try { sp = t.GetPixels(); } catch { return null; }
            Color m = Color.black; foreach (var c in sp) m += c; m /= sp.Length; float ml = m.r * .3f + m.g * .59f + m.b * .11f; if (ml < .01f) return null;
            var px = new Color[sp.Length];
            for (int i = 0; i < sp.Length; i++)
            {
                var c = sp[i]; float l = c.r * .3f + c.g * .59f + c.b * .11f; float g = .5f + (l / ml - 1) * .42f;
                if (GrainX) { int W = t.width, Hh = t.height, x4 = (i % W) * 4 % W, y4 = (i / W) * 4 % Hh; var c4 = sp[y4 * W + x4]; g += ((c4.r * .3f + c4.g * .59f + c4.b * .11f) / ml - 1) * .3f; } // ilu 22: 4× tihedam detail lähedalt
                float hue = (c.g - c.r) - (m.g - m.r); // kollasem/rohelisem tera
                px[i] = new Color(Mathf.Clamp01(g - hue * .25f), Mathf.Clamp01(g + hue * .08f), Mathf.Clamp01(g - hue * .1f), 1);
            }
            var tx = new Texture2D(t.width, t.height, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "rohutera" };
            tx.SetPixels(px); tx.Apply(true, true); return tx;
        }
        static float Fbm(float u, float v, int f0, int seed)
        {
            float s = 0, a = .5f, tot = 0; int f = f0;
            for (int o = 0; o < 3; o++) { s += Vn(u * f, v * f, f, seed + o) * a; tot += a; a *= .5f; f *= 2; }
            return s / tot;
        }
        static float Vn(float x, float y, int per, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float h(int a, int b) => U.Hash(((a % per) + per) % per, ((b % per) + per) % per, seed);
            return Mathf.Lerp(Mathf.Lerp(h(xi, yi), h(xi + 1, yi), fx), Mathf.Lerp(h(xi, yi + 1), h(xi + 1, yi + 1), fx), fy);
        }
        Mesh tuft; Material[] grassM, flowerM; const float GC = 12;
        readonly Dictionary<long, Matrix4x4[][]> grass = new Dictionary<long, Matrix4x4[][]>(); readonly Queue<long> grassOrder = new Queue<long>();
        void GrassSetup()
        {
            tuft = TuftMesh();
            var gt = Misc.Tuft();
            grassM = new[] { Mats.Cutout(gt, new Color(1.0f, .9f, .6f)), Mats.Cutout(gt, new Color(1.18f, 1.02f, .58f)), Mats.Cutout(gt, new Color(.86f, .8f, .54f)) }; // ilu 2: vähem neooni, kollakam // tekstuur on juba roheline; toon = maapinna toonikaart (muidu heledad laigud)
            var ft = FlowerTex();
            flowerM = new[] { Mats.Cutout(ft, U.Hex("#ff8fc8")), Mats.Cutout(ft, U.Hex("#ffe066")), Mats.Cutout(ft, Color.white), Mats.Cutout(ft, U.Hex("#b78cff")) };
            foreach (var m in grassM) { m.enableInstancing = true; m.SetFloat("_Smoothness", 0); m.SetFloat("_SpecularHighlights", 0); m.SetFloat("_EnvironmentReflections", 0); } // ilma läiketa (muidu taevasinine)
            foreach (var m in flowerM) { m.enableInstancing = true; m.SetFloat("_Smoothness", 0); }
        }
        Matrix4x4[][] GrassCell(int cx, int cz)
        {
            int q = Look.I != null ? Look.I.Quality : 2; float dens = new[] { 2f, 4.5f, 9f }[q];
            var lists = new List<Matrix4x4>[7]; for (int i = 0; i < 7; i++) lists[i] = new List<Matrix4x4>();
            int tries = Mathf.RoundToInt(GC * GC * dens);
            int seed = cx * 7349 + cz * 1931;
            // kaetud (turuplats, sild, maja põrand): 2 m ruudud, kiir alla → rohi ei kasva läbi
            const int CV = 6; var cov = new bool[CV * CV];
            for (int k = 0; k < CV * CV; k++)
            {
                float rx = (cx + ((k % CV) + .5f) / CV) * GC, rz = (cz + ((k / CV) + .5f) / CV) * GC; float gy = M.GroundY(new Vector3(rx, 0, rz));
                cov[k] = Physics.Raycast(new Vector3(rx, gy + 40, rz), Vector3.down, 39.85f, NoTerrain, QueryTriggerInteraction.Ignore);
            }
            for (int i = 0; i < tries; i++)
            {
                float x = (cx + U.Hash(seed, i, 1)) * GC, z = (cz + U.Hash(seed, i, 2)) * GC;
                var a = Area(alad, x, z); float w = Mathf.Max(a.g, (1 - Mathf.Max(a.r, a.b)) * .7f); if (w < .25f || U.Hash(seed, i, 3) > w + .25f) continue; // G = kõrge rohi, tavaline muru (kõik kanalid 0) = madalam rohi
                var a2 = Area(alad2, x, z); if (a2.r > .2f || a2.g > .2f) continue;
                var p = new Vector3(x, 0, z); if (Hole(p) || !OnMeadow(x, z)) continue;
                bool yard = yards.Count > 0 && InYard(x, z); if (yard && U.Hash(seed, i, 9) > .3f) continue; // ilu 22: aia sees niidetud muru – 30 % tihedus
                int ci = Mathf.Clamp((int)((x / GC - cx) * CV), 0, CV - 1) + Mathf.Clamp((int)((z / GC - cz) * CV), 0, CV - 1) * CV; if (cov[ci]) continue;
                p.y = M.GroundY(p);
                if (M.Slope(p) > 34) continue;
                if (Physics.CheckSphere(p + Vector3.up * .7f, .6f, NoTerrain, QueryTriggerInteraction.Ignore)) continue; // müüri/maja ääres rohtu pole (kitsas kohas kaamera ees hiiglaslikud libled)
                if (!Env.Hide("trepirohi") && Physics.Raycast(p + Vector3.up * 1.6f, Vector3.down, 2.4f, NoTerrain, QueryTriggerInteraction.Ignore)) continue; // ilu 40: trepiaste/sild/sillutis tuti kohal või all (kõrguskaart astmest läbi) → rohtu pole
                float s = (.8f + U.Hash(seed, i, 4) * .5f) * (a.g > .35f ? 1f : .7f) * (yard ? .5f : 1f); // madalam: kõrge rohi ≤ 1 m, muru ~0,4 m (enne hekid)
                bool fl = U.Hash(seed, i, 5) < .09f;
                int li = fl ? 3 + (int)(U.Hash(seed, i, 6) * 3.99f) : (int)(U.Hash(seed, i, 6) * 2.99f);
                var up = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, M.Normal(x, z), .5f));
                lists[li].Add(Matrix4x4.TRS(p, up * Quaternion.Euler(0, U.Hash(seed, i, 7) * 360, 0), new Vector3(s * 1.1f, s * (fl ? .9f : .9f + U.Hash(seed, i, 8) * .5f), s * 1.1f)));
            }
            var r = new Matrix4x4[7][]; for (int i = 0; i < 7; i++) r[i] = lists[i].ToArray(); return r;
        }
        static Mesh TuftMesh()
        {
            var b = new MeshB();
            for (int k = 0; k < 3; k++)
            {
                var r = Quaternion.Euler(0, k * 60, 0); var a = r * new Vector3(-.35f, 0, 0); var c = r * new Vector3(.35f, 0, 0);
                b.Quad(a, c, c + Vector3.up * .55f, a + Vector3.up * .55f, r * Vector3.back, new Rect(0, 0, 1, 1), 0, true);
            }
            var m = b.Mesh("tutt"); var n = new Vector3[m.vertexCount]; for (int i = 0; i < n.Length; i++) n[i] = Vector3.up; m.normals = n; return m;
        }
        static Texture2D FlowerTex()
        {   // rohelised varred, ülal valged õied (värv tuleb materjalist)
            const int S = 64; var px = new Color32[S * S];
            for (int k = 0; k < 7; k++)
            {
                int x0 = 6 + k * 8 + (k * 5 % 3); int top = 30 + (k * 13 % 22);
                for (int y = 0; y < top; y++) { int x = x0 + (int)(Mathf.Sin(y * .12f + k) * 1.5f); for (int w = 0; w < 2; w++) if (x + w < S) px[y * S + x + w] = new Color32(70, 140, 50, 255); }
                for (int dy = -4; dy <= 4; dy++) for (int dx = -4; dx <= 4; dx++)
                        if (dx * dx + dy * dy <= 16) { int x = x0 + dx, y = top + dy; if (x >= 0 && x < S && y >= 0 && y < S) px[y * S + x] = dx * dx + dy * dy <= 3 ? new Color32(255, 220, 120, 255) : new Color32(255, 255, 255, 255); }
            }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true); t.SetPixels32(px); t.Apply(true); t.wrapMode = TextureWrapMode.Clamp; return t;
        }

        // ---------- kose pritsmed ja udu ----------
        /// lihv 32 (Gemini): udu ainult saare tagaosas – põhjamägede vöönd ja lossi taga, 19 suurt pehmet valget laiku (40–80 m); esiosas ja linnas pole
        void MistPockets()
        {
            if (Env.Hide("taskud")) return;
            var pts = new List<ParticleSystem.Particle>();
            System.Action<Vector3, float, float, int> add = (p, sz, al, i) => pts.Add(new ParticleSystem.Particle { position = p, startSize = sz, startColor = new Color(1f, 1f, 1f, al), rotation = U.Hash(i, 3, 98) * 360, remainingLifetime = 1e6f, startLifetime = 1e6f });
            // põhjamägede jalam ja nõlvad (Unity z < −120): suured pehmed valged pilved, mis katavad osa mägedest
            for (int i = 0, tries = 0; pts.Count < 13 && tries < 400; tries++, i++)
            {
                var p = new Vector3(Mathf.Lerp(-190, 190, U.Hash(i, 1, 99)), 0, Mathf.Lerp(-215, -115, U.Hash(i, 2, 99)));
                if (Hole(p)) continue;
                p.y = M.GroundY(p) + 8 + U.Hash(i, 4, 99) * 22;
                add(p, 40 + U.Hash(i, 5, 99) * 40, .38f + U.Hash(i, 6, 99) * .17f, i);
            }
            // lossi taga ja külgedel (linnamäe tipp ANKUR_null ≈ (0, 99, 0), kaamera vaatab −Z poole)
            bool nu = !Env.Hide("udulossi"); var TW = nu ? TrepiW() : null;
            for (int k = 0; k < 6; k++)
            {
                float an = Mathf.Lerp(nu ? 235 : 200, nu ? 305 : 340, (k + U.Hash(k, 7, 99) * .6f) / 6f) * Mathf.Deg2Rad, rad = (nu ? 72 : 50) + U.Hash(k, 8, 99) * 25;
                var p = new Vector3(Mathf.Cos(an) * rad, 58 + U.Hash(k, 9, 99) * 25, (nu ? -35 : 0) + Mathf.Sin(an) * rad);
                if (nu)
                {   // ilu 56t: loss (kindlus) on (0, 137+, −35), mitte ANKUR_null – udulaik oli linnas T16 kohal (robot: 6 ühevärvilist kaadrit); 35 m treppidest eemal
                    bool near = false; foreach (var w in TW) foreach (var q in w.Value) if (new Vector2(q.x - p.x, q.z - p.z).sqrMagnitude < 35 * 35) near = true;
                    if (near) continue;
                }
                add(p, 40 + U.Hash(k, 10, 99) * 30, .35f + U.Hash(k, 11, 99) * .15f, 500 + k);
            }
            if (pts.Count == 0) return;
            var go = new GameObject("udutaskud"); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = false; m.playOnAwake = false; m.maxParticles = pts.Count + 4; m.startLifetime = 1e6f; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>(); var mat = Mats.ParticleAlpha(Color.white); mat.SetTexture("_BaseMap", Misc.Puff()); r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sortMode = ParticleSystemSortMode.Distance; r.maxParticleSize = 50;
            ps.SetParticles(pts.ToArray(), pts.Count); ps.Pause();
            Debug.Log("[K] udutaskud " + pts.Count);
        }
        void Fx(object andmed)
        {
            var l = Json.L(andmed, "udu_suits"); if (l == null || Env.Hide("udu")) return;
            int n = 0;
            foreach (var o in l)
            {
                var k = Json.Fa(o, "kese"); var sz = Json.Fa(o, "mõõt"); if (k == null || sz == null) continue;
                bool spray = (Json.S(o, "tyyp") ?? "") == "pritsmed";
                if (!spray && (k[1] < 0 || Mathf.Max(sz[0], sz[2]) > 40)) continue; // serva all olevad suured udumahud (kose jalam) = valged kerad saare külje ees
                if (spray) fxPts.Add(new Vector3(k[0], k[1], k[2]));
                var go = new GameObject(spray ? "pritsmed" : "udu"); go.transform.SetParent(transform, false); go.transform.position = new Vector3(k[0], k[1], k[2]);
                var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = ps.main; m.loop = true; m.playOnAwake = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
                m.startLifetime = spray ? new ParticleSystem.MinMaxCurve(1.2f, 2.2f) : new ParticleSystem.MinMaxCurve(5, 8);
                m.startSpeed = spray ? new ParticleSystem.MinMaxCurve(.6f, 2f) : new ParticleSystem.MinMaxCurve(.1f, .4f);
                m.startSize = spray ? new ParticleSystem.MinMaxCurve(1f, 2.4f) : new ParticleSystem.MinMaxCurve(10, 18); // udu = õhuke loor, mitte kerad
                m.startColor = new Color(1, 1, 1, spray ? .3f : .1f); m.maxParticles = spray ? 100 : 24; m.gravityModifier = spray ? -.05f : 0;
                var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(sz[0], Mathf.Max(.5f, sz[1]), sz[2]);
                var em = ps.emission; em.rateOverTime = spray ? Mathf.Clamp(sz[0] * sz[2] * .25f, 10, 50) : 5;
                var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient();
                gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(0, 1) });
                col.color = gr;
                var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.4f));
                var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mats.ParticleAlpha(Color.white); r.shadowCastingMode = ShadowCastingMode.Off;
                if (!spray) r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; // loor lamab vee kohal (kaugelt ei paista valge kerana)
                ps.Play(); n++;
            }
            foreach (var c in smoke)
            {   // korstnasuits: aeglane hall-valge, kaob ülespoole
                var go = new GameObject("suits"); go.transform.SetParent(transform, false); go.transform.position = c;
                var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = ps.main; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new ParticleSystem.MinMaxCurve(4, 6);
                m.startSpeed = new ParticleSystem.MinMaxCurve(.5f, .9f); m.startSize = new ParticleSystem.MinMaxCurve(.6f, 1.1f); m.startColor = new Color(.92f, .92f, .95f, .5f); m.maxParticles = 30;
                var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8; sh.radius = .15f;
                sh.rotation = new Vector3(-90, 0, 0);
                var em = ps.emission; em.rateOverTime = 5;
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(.35f); vel.y = new ParticleSystem.MinMaxCurve(.1f); vel.z = new ParticleSystem.MinMaxCurve(.15f);
                var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient();
                gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.8f, .15f), new GradientAlphaKey(0, 1) }); col.color = gr;
                var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .5f, 1, 3f));
                var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mats.ParticleAlpha(Color.white); r.shadowCastingMode = ShadowCastingMode.Off;
                ps.Play(); n++;
            }
            Debug.Log("[K] kodu2 udu/pritsmed/suits: " + n);
        }

        readonly List<Vector3> fxPts = new List<Vector3>(), smoke = new List<Vector3>();
        public List<Vector3> FxPoints() { return fxPts; }
        public readonly List<Vector3> TallTops = new List<Vector3>(); // servakoste ülaserva keskpunktid (Capture)
        static Vector3 LastLip, LastOut, LastAx; static float LastLipW; // FallMesh → TopSpray: huule keskpunkt (enne nihet), laius, suunad
        // ---------- joonistamine ----------
        readonly Plane[] planes = new Plane[6];
        /// lähim nähtav rohututt kaamerast (m) – kontrollrobot
        public float NearGrass = 99;
        readonly List<List<Matrix4x4>> pool = new List<List<Matrix4x4>>(); int poolN;
        /// lähim nähtav instantsitud asi kaamerast (m, ümbriskera pind) – kontrollrobot
        public float NearObj = 99;
        static int camG = -1; static bool CamGuard { get { if (camG < 0) camG = Env.Hide("kaamerakaitse") ? 0 : 1; return camG == 1; } } // ilu 34
        /// ilma põrketa asjad (turu varikatused, lauad, põõsad, oksad) kaamera lähedal ja kaamera–Klotsu vahel peidus (robot 2: varikatus üle pildi)
        List<Matrix4x4> ClearObj(Part pt, Matrix4x4[] src, Vector3 cp, Vector3 kp)
        {
            if (poolN >= pool.Count) pool.Add(new List<Matrix4x4>(256));
            var li = pool[poolN++]; li.Clear(); var ab = kp - cp; float L2 = Mathf.Max(ab.sqrMagnitude, 1e-4f); var mb = pt.mesh.bounds; var ccam = Camera.main;
            foreach (var m in src)
            {
                if (hidC.Count > 0 && TreeInst((Vector3)m.GetColumn(3))) continue; // ilu 40: puu kaamera lähedal / vaatejoonel peidus
                var c = m.MultiplyPoint3x4(mb.center); float sc = Mathf.Max(((Vector3)m.GetColumn(0)).magnitude, ((Vector3)m.GetColumn(1)).magnitude, ((Vector3)m.GetColumn(2)).magnitude);
                float r = mb.extents.magnitude * sc; var d = c - cp; float dd = d.magnitude;
                if (CamGuard && r >= 12)
                {   // ilu 34: suur asi – kaugus päris kastini (kohalikus ruumis), mitte ümbriskerani (robot: „asi kaamerast 0.00 m“ trepil)
                    var lp = m.inverse.MultiplyPoint3x4(cp); var cl = mb.ClosestPoint(lp); float bd = (m.MultiplyPoint3x4(cl) - cp).magnitude;
                    if (bd < .35f) continue; if (bd < NearObj) NearObj = bd; li.Add(m); continue;
                }
                if (r < 12)
                {
                    if (dd < r + .5f) continue;
                    if (CamGuard && dd - r < 1.8f) continue; // ilu 34: kaamera kõrval olev asi (turu varikatus, lett) peidus, mitte pool kaadrit
                    if (dd < r + 2.5f && ccam != null) { var vp = ccam.WorldToViewportPoint(c); if (vp.z > 0 && vp.y < .34f) continue; } // all ees (turu lauad) – robot 3
                    float t = Vector3.Dot(d, ab) / L2;
                    if (t > 0 && t < .9f && (d - ab * t).magnitude < r * .85f) continue;
                }
                if (dd - r < NearObj) NearObj = Mathf.Max(0, dd - r);
                li.Add(m);
            }
            return li;
        }
        List<Matrix4x4> Clear(Matrix4x4[] src, Vector3 cp, Vector3 kp)
        {
            if (poolN >= pool.Count) pool.Add(new List<Matrix4x4>(256));
            var li = pool[poolN++]; li.Clear(); var ab = kp - cp; float L2 = Mathf.Max(ab.sqrMagnitude, 1e-4f);
            foreach (var m in src)
            {
                var pc = (Vector3)m.GetColumn(3) + Vector3.up * .35f; var d = pc - cp; float dd = d.sqrMagnitude;
                if (dd < 4.4f) continue;
                float t = Vector3.Dot(d, ab) / L2;
                if (t > 0 && t < .85f && (d - ab * t).sqrMagnitude < .8f) continue;
                if (dd < NearGrass * NearGrass) NearGrass = Mathf.Sqrt(dd);
                li.Add(m);
            }
            return li;
        }
        void Update()
        {
            if (!Ok) return;
            float tt = Time.time;
            if (water && !waterV2) water.SetTextureOffset("_BaseMap", new Vector2(tt * .02f, tt * .05f));
            if (water && waterV2) water.SetTextureOffset("_DetailAlbedoMap", new Vector2(tt * .03f + Mathf.Sin(tt * .21f) * .08f, tt * .017f + Mathf.Cos(tt * .17f) * .06f)); // ilu 31: virvendus liigub, suund kõigub aeglaselt
            if (foam) foam.SetTextureOffset("_BaseMap", new Vector2(0, tt * .8f));
            if (foamTall) foamTall.SetTextureOffset("_BaseMap", new Vector2(0, tt * .8f));
            if (foamTall2) foamTall2.SetTextureOffset("_BaseMap", new Vector2(0, tt * 1.15f));
            if (foamClump) foamClump.SetTextureOffset("_BaseMap", new Vector2(0, tt * 1.7f));
            for (int i = 0; i < footT.Count; i++) { float k = 1 + .07f * Mathf.Sin(tt * 2.3f + i * 1.7f); footT[i].localScale = new Vector3(foot[i].w * k, 1, foot[i].w * k); } // vahurõngas pulseerib
            var cam = Camera.main; if (cam == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes); var cp = cam.transform.position;
            int q = Look.I != null ? Look.I.Quality : 2; float qf = new[] { .6f, .8f, 1f }[q];
            NearGrass = 99; NearObj = 99; poolN = 0;
            var tg = CamRig.I != null && CamRig.I.View != 1 ? CamRig.I.Target : null; Vector3 kp = tg != null ? tg.position + Vector3.up * .9f : cp;
            var clr = new Bounds(cp, Vector3.one * 5); clr.Encapsulate(new Bounds(kp, Vector3.one * 3)); HideTrees(cp, kp); if (hidC.Count > 0) clr.Encapsulate(new Bounds(cp, Vector3.one * 12)); // ilu 40: puud peitu
            foreach (var c in cells.Values)
            {
                if (c.vis != 0 && (c.vis == 2) != TaimedEnne) continue; // ilu 44d: nihutatud taimed vs algsed kohad (robot enne/pärast)
                if (!GeometryUtility.TestPlanesAABB(planes, c.b)) continue;
                float d = Vector3.Distance(cp, c.b.ClosestPoint(cp));
                bool nearC = c.b.Intersects(clr);
                foreach (var kv in c.draw)
                {
                    if (ObjSkip.Count > 0 && ObjSkip.Contains(kv.Key)) continue;
                    var p = parts[kv.Key]; if (d > p.dist * qf || d < p.near * qf) continue;
                    var rp = p.rp; rp.worldBounds = c.b;
                    if (nearC) { var li = ClearObj(p, kv.Value, cp, kp); if (li.Count > 0) Graphics.RenderMeshInstanced(rp, p.mesh, p.sub, li); }
                    else Graphics.RenderMeshInstanced(rp, p.mesh, p.sub, kv.Value);
                }
            }
            // muru kaamera ümber
            if (GrassSkip) return; // ilu 57j6: robot (LattOtsi „ilma_muru“)
            if (tuft == null) GrassSetup();
            float gr = new[] { 26f, 36f, 48f }[q]; var fp = cam.transform.position + cam.transform.forward * gr * .45f; fp.y = cp.y;
            int x0 = Mathf.FloorToInt((fp.x - gr) / GC), x1 = Mathf.FloorToInt((fp.x + gr) / GC), z0 = Mathf.FloorToInt((fp.z - gr) / GC), z1 = Mathf.FloorToInt((fp.z + gr) / GC);
            int made = 0;
            for (int cz = z0; cz <= z1; cz++) for (int cx = x0; cx <= x1; cx++)
                {
                    var cb = new Bounds(new Vector3((cx + .5f) * GC, cp.y, (cz + .5f) * GC), new Vector3(GC, 400, GC));
                    if (Vector3.Distance(new Vector3(cp.x, 0, cp.z), new Vector3(cb.center.x, 0, cb.center.z)) > gr + GC) continue;
                    if (!GeometryUtility.TestPlanesAABB(planes, cb)) continue;
                    long k = Key(cx, cz); Matrix4x4[][] g;
                    if (!grass.TryGetValue(k, out g)) { if (made++ > 3) continue; g = GrassCell(cx, cz); grass[k] = g; grassOrder.Enqueue(k); if (grassOrder.Count > 500) grass.Remove(grassOrder.Dequeue()); }
                    for (int i = 0; i < 7; i++)
                        if (g[i].Length > 0)
                        {
                            var rp = new RenderParams(i < 3 ? grassM[i] : flowerM[i - 3]) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, worldBounds = cb };
                            if (cb.Intersects(clr))
                            {   // kaamera lähedal (2 m) ja kaamera–Klotsu vahel tukad peidus: muidu hiiglaslikud libled ekraanil (Ott 19.11)
                                var li = Clear(g[i], cp, kp); if (li.Count > 0) Graphics.RenderMeshInstanced(rp, tuft, 0, li);
                            }
                            else Graphics.RenderMeshInstanced(rp, tuft, 0, g[i]);
                        }
                }
        }
    }
}
