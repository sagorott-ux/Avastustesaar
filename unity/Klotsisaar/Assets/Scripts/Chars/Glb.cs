// Väike GLB-lugeja (glTF 2.0): luustikuga võrk, materjalid, tekstuur, animatsioonid → Unity (parem- → vasakukäeline: x peegel)
// Kasutus: var d = Glb.Load("Dino"); var go = d.Spawn(parent, "Maru", 2.1f, tint); go.GetComponent<GlbAnim>().Play("Walk");
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public class Glb
    {
        object J; byte[] bin;
        class Prim { public List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); public List<Vector2> UV = new List<Vector2>(); public List<BoneWeight> W = new List<BoneWeight>(); public List<List<int>> T = new List<List<int>>(); public List<int> Mat = new List<int>(); }
        public class Track { public int node; public int path; public float[] t; public Vector4[] v; public bool step; } // path 0 T 1 R 2 S
        public class Clip { public string name; public float len, kiirus; public List<Track> tracks = new List<Track>(); } // kiirus: O-312 klipi loomulik kõnnikiirus (kõrgust/s, extras)
        public readonly List<Clip> Clips = new List<Clip>();
        List<object> nodes; Texture2D[] texCache;
        public float BindHeight = 1, BindMinY;
        /// suured maailmapakid (Kodusaar 2): tipuvärv on andmed (rada, tuul), mitte värv
        public bool IgnoreVertexColor;
        Material[] matCache;

        static readonly Dictionary<string, Glb> cache = new Dictionary<string, Glb>();
        static readonly HashSet<string> puudu = new HashSet<string>();
        /// O-310 Tripo mudelid (<id>_tripo): suur tekstuur → pakitud (ETC/DXT) ja ilma protsessori koopiata; nahk ainult nähtavana
        public bool Pakk;
        public static Glb Load(string res, bool vaikne = false)
        {
            Glb g; if (cache.TryGetValue(res, out g)) return g; if (puudu.Contains(res)) return null;
            var ta = Resources.Load<TextAsset>("Glb/" + res);
            if (ta == null) { puudu.Add(res); if (!vaikne) Debug.LogWarning("[K] GLB puudub: " + res); return null; }
            try { g = new Glb(ta.bytes); } catch (Exception e) { puudu.Add(res); Debug.LogError("[K] GLB viga " + res + ": " + e); return null; }
            g.Pakk = res.EndsWith("_tripo"); Resources.UnloadAsset(ta);
            cache[res] = g; return g;
        }

        public Glb(byte[] b)
        {
            int jl = BitConverter.ToInt32(b, 12);
            J = Json.Parse(System.Text.Encoding.UTF8.GetString(b, 20, jl));
            int o = 20 + jl;
            if (o + 8 <= b.Length) { int bl = BitConverter.ToInt32(b, o); bin = new byte[bl]; Buffer.BlockCopy(b, o + 8, bin, 0, bl); }
            nodes = Json.L(J, "nodes") ?? new List<object>();
            ParseAnims();
        }

        // ---------- lugejad ----------
        float[] Acc(int ai, out int comps)
        {
            var acc = Json.L(J, "accessors")[ai];
            int count = Json.I(acc, "count"), ct = Json.I(acc, "componentType"); string type = Json.S(acc, "type");
            comps = type == "SCALAR" ? 1 : type == "VEC2" ? 2 : type == "VEC3" ? 3 : type == "VEC4" ? 4 : type == "MAT4" ? 16 : 1;
            bool norm = acc is Dictionary<string, object> && ((Dictionary<string, object>)acc).ContainsKey("normalized") && (bool)((Dictionary<string, object>)acc)["normalized"];
            var res = new float[count * comps];
            int bvI = Json.I(acc, "bufferView"); if (bvI < 0) return res;
            var bv = Json.L(J, "bufferViews")[bvI];
            int off = Json.I(bv, "byteOffset", 0) + Json.I(acc, "byteOffset", 0);
            int csz = ct == 5126 || ct == 5125 ? 4 : ct == 5123 || ct == 5122 ? 2 : 1;
            int stride = Json.I(bv, "byteStride", 0); if (stride <= 0) stride = csz * comps;
            if (ct == 5126 && stride == 4 * comps) { Buffer.BlockCopy(bin, off, res, 0, count * comps * 4); return res; } // kiire tee: tihe float
            if ((ct == 5125 || ct == 5123) && stride == csz * comps)
            {
                int n = count * comps;
                if (ct == 5125) { var u = new uint[n]; Buffer.BlockCopy(bin, off, u, 0, n * 4); for (int i = 0; i < n; i++) res[i] = u[i]; }
                else { var u = new ushort[n]; Buffer.BlockCopy(bin, off, u, 0, n * 2); if (norm) for (int i = 0; i < n; i++) res[i] = u[i] / 65535f; else for (int i = 0; i < n; i++) res[i] = u[i]; }
                return res;
            }
            for (int i = 0; i < count; i++)
                for (int c = 0; c < comps; c++)
                {
                    int p = off + i * stride + c * csz; float v;
                    switch (ct)
                    {
                        case 5126: v = BitConverter.ToSingle(bin, p); break;
                        case 5125: v = BitConverter.ToUInt32(bin, p); break;
                        case 5123: v = BitConverter.ToUInt16(bin, p); if (norm) v /= 65535f; break;
                        case 5122: v = BitConverter.ToInt16(bin, p); if (norm) v = Mathf.Max(v / 32767f, -1); break;
                        case 5121: v = bin[p]; if (norm) v /= 255f; break;
                        default: v = (sbyte)bin[p]; if (norm) v = Mathf.Max(v / 127f, -1); break;
                    }
                    res[i * comps + c] = v;
                }
            return res;
        }
        static Vector3 V3(float[] a, int i) { return new Vector3(-a[i * 3], a[i * 3 + 1], a[i * 3 + 2]); }
        static Quaternion Q(float[] a, int i) { return new Quaternion(a[i * 4], -a[i * 4 + 1], -a[i * 4 + 2], a[i * 4 + 3]); }
        static Matrix4x4 M4(float[] a, int i)
        {
            var m = new Matrix4x4(); for (int c = 0; c < 4; c++) m.SetColumn(c, new Vector4(a[i * 16 + c * 4], a[i * 16 + c * 4 + 1], a[i * 16 + c * 4 + 2], a[i * 16 + c * 4 + 3]));
            var S = Matrix4x4.Scale(new Vector3(-1, 1, 1)); return S * m * S;
        }

        void ParseAnims()
        {
            var anims = Json.L(J, "animations"); if (anims == null) return;
            foreach (var a in anims)
            {
                var clip = new Clip { name = Json.S(a, "name") ?? ("anim" + Clips.Count) }; var ex = Json.O(a, "extras"); if (ex != null) clip.kiirus = Json.F(ex, "kiirus", 0);
                var samplers = Json.L(a, "samplers");
                foreach (var ch in Json.L(a, "channels"))
                {
                    var tg = Json.O(ch, "target"); string path = Json.S(tg, "path"); int node = Json.I(tg, "node");
                    if (node < 0 || path == "weights") continue;
                    var sm = samplers[Json.I(ch, "sampler")];
                    int c1, c2; var ti = Acc(Json.I(sm, "input"), out c1); var vo = Acc(Json.I(sm, "output"), out c2);
                    string interp = Json.S(sm, "interpolation") ?? "LINEAR";
                    var tr = new Track { node = node, path = path == "translation" ? 0 : path == "rotation" ? 1 : 2, t = ti, step = interp == "STEP" };
                    int n = ti.Length; tr.v = new Vector4[n];
                    bool cubic = interp == "CUBICSPLINE";
                    for (int i = 0; i < n; i++)
                    {
                        int k = cubic ? i * 3 + 1 : i;
                        if (tr.path == 1) { var q = Q(vo, k); tr.v[i] = new Vector4(q.x, q.y, q.z, q.w); }
                        else if (tr.path == 0) { var p = V3(vo, k); tr.v[i] = p; }
                        else tr.v[i] = new Vector4(vo[k * 3], vo[k * 3 + 1], vo[k * 3 + 2], 0);
                    }
                    if (n > 0) clip.len = Mathf.Max(clip.len, ti[n - 1]);
                    clip.tracks.Add(tr);
                }
                Clips.Add(clip);
            }
        }

        /// O-345: tekstuurid valmis juba laadimisekraanil – kõndides pakkimine (≈40 ms tekstuuri kohta) tegi 1–2 s hakitud pildi
        public void Soojenda()
        {
            var mats = Json.L(J, "materials"); if (mats == null) return;
            foreach (var m in mats) { var p = Json.O(m, "pbrMetallicRoughness"); if (p == null) continue; var t = Json.O(p, "baseColorTexture"); if (t != null) Tex(Json.I(t, "index")); }
        }

        Texture2D[] nrmCache;
        /// normal map: lineaarne (sRGB-teisenduseta), ilma mipmapita teravus pole vajalik
        Texture2D TexLin(int ti)
        {
            var texs = Json.L(J, "textures"); if (texs == null || ti < 0) return null;
            if (nrmCache == null) nrmCache = new Texture2D[texs.Count]; if (nrmCache[ti] != null) return nrmCache[ti];
            int src = Json.I(texs[ti], "source"); var img = Json.L(J, "images")[src]; var bv = Json.L(J, "bufferViews")[Json.I(img, "bufferView")];
            int off = Json.I(bv, "byteOffset", 0), len = Json.I(bv, "byteLength"); var bytes = new byte[len]; Buffer.BlockCopy(bin, off, bytes, 0, len);
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, true); t.LoadImage(bytes, false); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.Apply(true, true);
            nrmCache[ti] = t; return t;
        }
        Texture2D Tex(int ti)
        {
            var texs = Json.L(J, "textures"); if (texs == null || ti < 0) return null;
            if (texCache == null) texCache = new Texture2D[texs.Count];
            if (texCache[ti] != null) return texCache[ti];
            int src = Json.I(texs[ti], "source"); var img = Json.L(J, "images")[src];
            var bv = Json.L(J, "bufferViews")[Json.I(img, "bufferView")];
            int off = Json.I(bv, "byteOffset", 0), len = Json.I(bv, "byteLength");
            var bytes = new byte[len]; Buffer.BlockCopy(bin, off, bytes, 0, len);
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            t.LoadImage(bytes, false);
            int smp = Json.I(texs[ti], "sampler"); bool nearest = false;
            if (smp >= 0) { var s = Json.L(J, "samplers")[smp]; nearest = Json.I(s, "magFilter", 9729) == 9728; }
            t.filterMode = nearest ? FilterMode.Point : FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Repeat;
            if (Pakk) { t.Compress(false); t.Apply(false, true); } else t.Apply(true, false);
            texCache[ti] = t; return t;
        }

        readonly Dictionary<uint, Texture2D> kereCache = new Dictionary<uint, Texture2D>(); int kereTi = -2;
        /// valmis auto (Tripo): sõlme „kere“ tekstuur värvitud – heledad, vähese küllastusega pikslid (värvitav plekk) korrutatakse värviga, tume klaas ja punased tuled jäävad.
        /// 512 px (mip 1), pakitud; vahemälu värvi kaupa. Tagastab null, kui sõlme/tekstuuri pole (siis jääb kere heledaks).
        public Texture2D KereTekstuur(Color32 col)
        {
            uint key = ((uint)col.r << 16) | ((uint)col.g << 8) | col.b; Texture2D r; if (kereCache.TryGetValue(key, out r)) return r;
            if (kereTi == -2)
            {
                kereTi = -1; var mats = Json.L(J, "materials"); var meshes = Json.L(J, "meshes");
                for (int i = 0; i < nodes.Count && mats != null && meshes != null; i++)
                {
                    if (Json.S(nodes[i], "name") != "kere") continue; int mi = Json.I(nodes[i], "mesh"); if (mi < 0) break;
                    var prs = Json.L(meshes[mi], "primitives"); if (prs == null || prs.Count == 0) break; int mt = Json.I(prs[0], "material"); if (mt < 0) break;
                    var bct = Json.O(Json.O(mats[mt], "pbrMetallicRoughness"), "baseColorTexture"); if (bct != null) kereTi = Json.I(bct, "index"); break;
                }
            }
            if (kereTi < 0) return null;
            var texs = Json.L(J, "textures"); int src = Json.I(texs[kereTi], "source"); var img = Json.L(J, "images")[src]; var bv = Json.L(J, "bufferViews")[Json.I(img, "bufferView")];
            int off = Json.I(bv, "byteOffset", 0), len = Json.I(bv, "byteLength"); var bytes = new byte[len]; Buffer.BlockCopy(bin, off, bytes, 0, len);
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true); t.LoadImage(bytes, false);
            int lv = t.mipmapCount > 1 ? 1 : 0; int w = Mathf.Max(1, t.width >> lv), h = Mathf.Max(1, t.height >> lv); var px = t.GetPixels32(lv); UnityEngine.Object.Destroy(t);
            float cr = col.r / 255f, cg = col.g / 255f, cb = col.b / 255f;
            for (int i = 0; i < px.Length; i++)
            {
                var p = px[i]; float mx = Mathf.Max(p.r, Mathf.Max(p.g, p.b)) / 255f, mn = Mathf.Min(p.r, Mathf.Min(p.g, p.b)) / 255f; float sat = mx > .001f ? (mx - mn) / mx : 0;
                float a = Mathf.Clamp01((mx - .30f) / .18f), b2 = Mathf.Clamp01((sat - .12f) / .16f); float wgt = a * a * (3 - 2 * a) * (1 - b2 * b2 * (3 - 2 * b2));
                px[i] = new Color32((byte)(p.r * (1 - wgt + wgt * cr)), (byte)(p.g * (1 - wgt + wgt * cg)), (byte)(p.b * (1 - wgt + wgt * cb)), 255);
            }
            var o = new Texture2D(w, h, TextureFormat.RGBA32, true); o.SetPixels32(px); o.wrapMode = TextureWrapMode.Repeat; o.filterMode = FilterMode.Bilinear; o.Apply(true, false); o.Compress(false); o.Apply(false, true);
            kereCache[key] = o; return o;
        }

        /// tint: (atlase lahter (x,y ülevalt), värv) – nagu svDnTint seik3dino.js
        Material Mat(int mi, List<KeyValuePair<Vector2Int, Color>> tint, Dictionary<string, Color> recolor)
        {
            var mats = Json.L(J, "materials");
            if (mats == null || mi < 0) return Mats.Lit(Color.gray, .3f);
            bool share = (tint == null || tint.Count == 0) && recolor == null && IgnoreVertexColor;
            if (share) { if (matCache == null) matCache = new Material[mats.Count]; if (matCache[mi] != null) return matCache[mi]; }
            var mm = MatNew(mi, tint, recolor);
            if (share) matCache[mi] = mm;
            return mm;
        }
        Material MatNew(int mi, List<KeyValuePair<Vector2Int, Color>> tint, Dictionary<string, Color> recolor)
        {
            var mats = Json.L(J, "materials");
            var m = mats[mi]; var pbr = Json.O(m, "pbrMetallicRoughness");
            var cf = Json.Fa(pbr, "baseColorFactor"); var col = cf != null ? new Color(cf[0], cf[1], cf[2], cf[3]).gamma : Color.white;
            string nm = Json.S(m, "name") ?? "";
            if (recolor != null && recolor.ContainsKey(nm)) col = recolor[nm];
            var bct = Json.O(pbr, "baseColorTexture"); Texture2D tex = bct != null ? Tex(Json.I(bct, "index")) : null;
            if (tex != null && tint != null && tint.Count > 0)
            {
                var t2 = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, true);
                var px = tex.GetPixels(); int s = tex.width / 32;
                foreach (var kv in tint)
                    for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                        {
                            int X = kv.Key.x * s + x, Y = tex.height - 1 - (kv.Key.y * s + y);
                            if (X < tex.width && Y >= 0) px[Y * tex.width + X] = kv.Value;
                        }
                t2.SetPixels(px); t2.filterMode = tex.filterMode; t2.wrapMode = tex.wrapMode; t2.Apply(true, false); tex = t2;
            }
            float rough = Json.F(pbr, "roughnessFactor", 1);
            string am = Json.S(m, "alphaMode") ?? "OPAQUE"; var ef = Json.Fa(m, "emissiveFactor");
            Material r;
            if (am != "OPAQUE" && tex != null) { r = Mats.Cutout(tex, col); r.SetFloat("_Cutoff", Json.F(m, "alphaCutoff", .5f)); }
            else if (ef != null && ef[0] + ef[1] + ef[2] > .05f)
            {
                var ext = Json.O(Json.O(m, "extensions"), "KHR_materials_emissive_strength"); float es = ext != null ? Json.F(ext, "emissiveStrength", 1) : 1;
                r = Mats.Emit(tex != null ? tex : Texture2D.whiteTexture, col, new Color(ef[0], ef[1], ef[2]) * Mathf.Min(es, 4));
            }
            else { var nt = Json.O(m, "normalTexture"); var nrm = nt != null && !Env.Hide("relieef") ? TexLin(Json.I(nt, "index")) : null; r = nrm != null ? Mats.LitNorm(tex != null ? tex : Texture2D.whiteTexture, nrm, col, Mathf.Clamp(1 - rough, .05f, .5f), nt != null ? Json.F(nt, "scale", 1) : 1) : Mats.Lit(tex != null ? tex : Texture2D.whiteTexture, col, Mathf.Clamp(1 - rough, .05f, .5f)); }
            r.name = nm; r.enableInstancing = true;
            return r;
        }

        /// loob mudeli: kõrgus h (m), juur jalgadel, nägu +Z
        public GameObject Spawn(Transform parent, string name, float h, List<KeyValuePair<Vector2Int, Color>> tint = null, Dictionary<string, Color> recolor = null, bool facesMinusZ = false, bool keepOrigin = false)
        {
            var root = new GameObject(name); root.transform.SetParent(parent, false);
            var model = new GameObject("mudel"); model.transform.SetParent(root.transform, false);
            var tf = new Transform[nodes.Count];
            for (int i = 0; i < nodes.Count; i++) { tf[i] = new GameObject(Json.S(nodes[i], "name") ?? ("n" + i)).transform; }
            var isChild = new bool[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                var ch = Json.L(nodes[i], "children"); if (ch != null) foreach (var c in ch) { int ci = (int)(double)c; tf[ci].SetParent(tf[i], false); isChild[ci] = true; }
            }
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!isChild[i]) tf[i].SetParent(model.transform, false);
                var n = nodes[i];
                var tr = Json.Fa(n, "translation"); var ro = Json.Fa(n, "rotation"); var sc = Json.Fa(n, "scale"); var mx = Json.Fa(n, "matrix");
                if (mx != null) { var m = M4(mx, 0); tf[i].localPosition = m.GetColumn(3); tf[i].localRotation = m.rotation; tf[i].localScale = m.lossyScale; }
                if (tr != null) tf[i].localPosition = V3(tr, 0);
                if (ro != null) tf[i].localRotation = Q(ro, 0);
                if (sc != null) tf[i].localScale = new Vector3(sc[0], sc[1], sc[2]);
            }
            // võrgud
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < nodes.Count; i++)
            {
                int mi = Json.I(nodes[i], "mesh"); if (mi < 0) continue;
                int si = Json.I(nodes[i], "skin");
                var mesh = Json.L(J, "meshes")[mi];
                var primT = new List<KeyValuePair<int, List<object>>>(); var P = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>(); var VC = new List<Color32>(); var colSub = new List<bool>(); var BW = new List<BoneWeight>(); var subs = new List<List<int>>(); var mats = new List<Material>();
                foreach (var pr in Json.L(mesh, "primitives"))
                {
                    var at = Json.O(pr, "attributes"); int b = P.Count, c;
                    var pos = Acc(Json.I(at, "POSITION"), out c); int vc = pos.Length / 3;
                    for (int k = 0; k < vc; k++) { var v = V3(pos, k); P.Add(v); }
                    var tgs = Json.L(pr, "targets"); if (tgs != null && tgs.Count > 0) primT.Add(new KeyValuePair<int, List<object>>(b, tgs)); // kujuvõtmed (nt laud „kinni“)
                    if (Json.I(at, "NORMAL") >= 0) { var nn = Acc(Json.I(at, "NORMAL"), out c); for (int k = 0; k < vc; k++) N.Add(V3(nn, k)); } else for (int k = 0; k < vc; k++) N.Add(Vector3.up);
                    if (Json.I(at, "TEXCOORD_0") >= 0) { var uu = Acc(Json.I(at, "TEXCOORD_0"), out c); for (int k = 0; k < vc; k++) UV.Add(new Vector2(uu[k * 2], 1 - uu[k * 2 + 1])); } else for (int k = 0; k < vc; k++) UV.Add(Vector2.zero);
                    // tippude värv (COLOR_0, lineaarne) → paletitekstuur (URP Lit ei loe tipuvärvi)
                    bool hasCol = !IgnoreVertexColor && Json.I(at, "COLOR_0") >= 0; colSub.Add(hasCol);
                    if (hasCol) { int cn; var cc = Acc(Json.I(at, "COLOR_0"), out cn); for (int k = 0; k < vc; k++) VC.Add((Color32)new Color(cc[k * cn], cc[k * cn + 1], cc[k * cn + 2], 1).gamma); }
                    else for (int k = 0; k < vc; k++) VC.Add(new Color32(255, 255, 255, 0));
                    if (si >= 0 && Json.I(at, "JOINTS_0") >= 0)
                    {
                        var jj = Acc(Json.I(at, "JOINTS_0"), out c); var ww = Acc(Json.I(at, "WEIGHTS_0"), out c);
                        for (int k = 0; k < vc; k++)
                        {
                            float s = ww[k * 4] + ww[k * 4 + 1] + ww[k * 4 + 2] + ww[k * 4 + 3]; if (s <= 0) s = 1;
                            BW.Add(new BoneWeight { boneIndex0 = (int)jj[k * 4], boneIndex1 = (int)jj[k * 4 + 1], boneIndex2 = (int)jj[k * 4 + 2], boneIndex3 = (int)jj[k * 4 + 3], weight0 = ww[k * 4] / s, weight1 = ww[k * 4 + 1] / s, weight2 = ww[k * 4 + 2] / s, weight3 = ww[k * 4 + 3] / s });
                        }
                    }
                    var tri = new List<int>();
                    if (Json.I(pr, "indices") >= 0) { var ix = Acc(Json.I(pr, "indices"), out c); for (int k = 0; k + 2 < ix.Length; k += 3) { tri.Add(b + (int)ix[k]); tri.Add(b + (int)ix[k + 2]); tri.Add(b + (int)ix[k + 1]); } }
                    else for (int k = 0; k + 2 < vc; k += 3) { tri.Add(b + k); tri.Add(b + k + 2); tri.Add(b + k + 1); }
                    subs.Add(tri); mats.Add(Mat(Json.I(pr, "material"), tint, recolor));
                }
                if (colSub.Contains(true))
                {
                    var pal = new Dictionary<Color32, int>(); foreach (var cv in VC) if (cv.a != 0 && !pal.ContainsKey(cv)) pal[cv] = pal.Count;
                    int W = 1; while (W * W < pal.Count) W *= 2;
                    var pt = new Texture2D(W, W, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name + "_palett" };
                    var px = new Color32[W * W]; foreach (var kv in pal) px[kv.Value] = kv.Key; pt.SetPixels32(px); pt.Apply(false, false);
                    for (int k = 0; k < VC.Count; k++) if (VC[k].a != 0) { int ix = pal[VC[k]]; UV[k] = new Vector2((ix % W + .5f) / W, (ix / W + .5f) / W); }
                    for (int sIx = 0; sIx < mats.Count; sIx++) if (colSub[sIx]) { mats[sIx].SetTexture("_BaseMap", pt); }
                }
                var um = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                um.SetVertices(P); um.SetNormals(N); um.SetUVs(0, UV); um.subMeshCount = subs.Count;
                for (int s = 0; s < subs.Count; s++) um.SetTriangles(subs[s], s);
                if (primT.Count > 0)
                {   // morph targets → Unity blendshape (ainult POSITION), nimed mesh.extras.targetNames
                    var tn = Json.L(Json.O(mesh, "extras"), "targetNames"); int nt = 0; foreach (var kv in primT) nt = Mathf.Max(nt, kv.Value.Count);
                    for (int t = 0; t < nt; t++)
                    {
                        var d = new Vector3[P.Count];
                        foreach (var kv in primT)
                        {
                            if (t >= kv.Value.Count) continue; int pa = Json.I(kv.Value[t], "POSITION"); if (pa < 0) continue;
                            int c0; var dd = Acc(pa, out c0); for (int k = 0; k * 3 < dd.Length && kv.Key + k < d.Length; k++) d[kv.Key + k] = V3(dd, k);
                        }
                        um.AddBlendShapeFrame(tn != null && t < tn.Count ? (tn[t] as string ?? ("k" + t)) : ("k" + t), 100, d, null, null);
                    }
                }
                if (si >= 0 && BW.Count == P.Count)
                {
                    var skin = Json.L(J, "skins")[si]; var joints = Json.L(skin, "joints");
                    var bones = new Transform[joints.Count]; var bp = new Matrix4x4[joints.Count];
                    int ibm = Json.I(skin, "inverseBindMatrices"); float[] ib = null; int cc;
                    if (ibm >= 0) ib = Acc(ibm, out cc);
                    for (int k = 0; k < joints.Count; k++) { bones[k] = tf[(int)(double)joints[k]]; bp[k] = ib != null ? M4(ib, k) : Matrix4x4.identity; }
                    um.boneWeights = BW.ToArray(); um.bindposes = bp; um.RecalculateBounds();
                    var holder = new GameObject("naha_" + mi); holder.transform.SetParent(model.transform, false);
                    var smr = holder.AddComponent<SkinnedMeshRenderer>(); smr.sharedMesh = um; smr.bones = bones; smr.sharedMaterials = mats.ToArray();
                    smr.rootBone = bones.Length > 0 ? bones[0] : holder.transform; smr.updateWhenOffscreen = !Pakk;
                    if (Pakk) { var lb = um.bounds; lb.Expand(lb.size.magnitude * .5f); smr.localBounds = lb; }
                    // kõrgus: võrk luudega (puhkepoos) läbi arvutatud
                    var baked = new Mesh(); smr.BakeMesh(baked); var bb = baked.bounds;
                    minY = Mathf.Min(minY, bb.min.y); maxY = Mathf.Max(maxY, bb.max.y); UnityEngine.Object.Destroy(baked);
                }
                else
                {
                    um.RecalculateBounds();
                    if (um.blendShapeCount > 0) { var sk = tf[i].gameObject.AddComponent<SkinnedMeshRenderer>(); sk.sharedMesh = um; sk.sharedMaterials = mats.ToArray(); sk.updateWhenOffscreen = true; }
                    else { tf[i].gameObject.AddComponent<MeshFilter>().sharedMesh = um; tf[i].gameObject.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray(); }
                    if (keepOrigin) continue;
                    var mtx = model.transform.worldToLocalMatrix * tf[i].localToWorldMatrix;
                    for (int k = 0; k < P.Count; k++) { var w = mtx.MultiplyPoint3x4(P[k]); minY = Mathf.Min(minY, w.y); maxY = Mathf.Max(maxY, w.y); }
                }
            }
            if (minY > maxY) { minY = 0; maxY = 1; }
            if (keepOrigin) { minY = 0; maxY = 1; h = 0; } // maailmapakk: koordinaadid nagu failis
            float sc2 = h > 0 ? h / Mathf.Max(.01f, maxY - minY) : 1; // h <= 0: mudeli oma mõõt (1 = 1 m)
            model.transform.localScale = Vector3.one * sc2; model.transform.localPosition = new Vector3(0, -minY * sc2, 0);
            if (facesMinusZ) model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
            var an = root.AddComponent<GlbAnim>(); an.Init(this, tf);
            return root;
        }
    }

    /// animatsioonimängija: sujuv üleminek kahe klipi vahel
    public class GlbAnim : MonoBehaviour
    {
        Glb g; Transform[] tf; Vector3[] rp, rs; Quaternion[] rr;
        Glb.Clip a, b; float ta, tb, w = 1, fade = .25f; bool loopA = true, loopB = true; public float Speed = 1, SpeedB = 1;
        public int Samm = 1; float dtKogu; public Renderer Nahtav;   // O-329: kauge linnaelaniku luud üle kaadri, ekraanist väljas üldse mitte (FPS)
        public string Current { get { return a != null ? a.name : ""; } }
        public void Init(Glb glb, Transform[] t)
        {
            g = glb; tf = t; rp = new Vector3[t.Length]; rr = new Quaternion[t.Length]; rs = new Vector3[t.Length];
            for (int i = 0; i < t.Length; i++) { rp[i] = t[i].localPosition; rr[i] = t[i].localRotation; rs[i] = t[i].localScale; }
        }
        public Glb.Clip Find(string n)
        {
            if (g == null) return null;
            foreach (var c in g.Clips) if (c.name == n) return c;
            foreach (var c in g.Clips) if (c.name.EndsWith("_" + n) || c.name.EndsWith("|" + n)) return c;
            foreach (var c in g.Clips) if (c.name.ToLower().Contains(n.ToLower())) return c;
            return null;
        }
        public float Len(string n) { var c = Find(n); return c != null ? c.len : 0; }
        public void Play(string n, float fadeT = .25f, bool loop = true, float speed = 1)
        {
            var c = Find(n); if (c == null) return;
            if (c == a) { loopA = loop; Speed = speed; return; }
            b = a; tb = ta; loopB = loopA; SpeedB = Speed; a = c; ta = b == null && loop ? UnityEngine.Random.value * c.len : 0; loopA = loop; Speed = speed; w = fadeT > 0 ? 0 : 1; fade = Mathf.Max(.01f, fadeT); // O-317: tegelased ei hinga ühes taktis
        }
        public float Time01 { get { return a != null && a.len > 0 ? Mathf.Clamp01(ta / a.len) : 0; } }
        public bool Done { get { return a != null && !loopA && ta >= a.len; } }

        static Vector4 Sample(Glb.Track tr, float t, out bool ok)
        {
            ok = true; var T = tr.t; int n = T.Length;
            if (t <= T[0]) return tr.v[0]; if (t >= T[n - 1]) return tr.v[n - 1];
            int lo = 0, hi = n - 1; while (hi - lo > 1) { int m = (lo + hi) >> 1; if (T[m] <= t) lo = m; else hi = m; }
            float u = tr.step ? 0 : (t - T[lo]) / Mathf.Max(1e-6f, T[hi] - T[lo]);
            if (tr.path == 1)
            {
                var q0 = new Quaternion(tr.v[lo].x, tr.v[lo].y, tr.v[lo].z, tr.v[lo].w); var q1 = new Quaternion(tr.v[hi].x, tr.v[hi].y, tr.v[hi].z, tr.v[hi].w);
                var q = Quaternion.Slerp(q0, q1, u); return new Vector4(q.x, q.y, q.z, q.w);
            }
            return Vector4.Lerp(tr.v[lo], tr.v[hi], u);
        }
        void Pose(Glb.Clip c, float t, Vector3[] P, Quaternion[] R, Vector3[] S)
        {
            for (int i = 0; i < tf.Length; i++) { P[i] = rp[i]; R[i] = rr[i]; S[i] = rs[i]; }
            if (c == null) return; bool ok;
            foreach (var tr in c.tracks)
            {
                if (tr.node >= tf.Length) continue; var v = Sample(tr, t, out ok);
                if (tr.path == 0) P[tr.node] = v; else if (tr.path == 1) R[tr.node] = new Quaternion(v.x, v.y, v.z, v.w).normalized; else S[tr.node] = v;
            }
        }
        Vector3[] pa, sa, pb, sb; Quaternion[] ra, rb;
        void LateUpdate()
        {
            if (g == null || a == null) return;
            if (pa == null) { int n = tf.Length; pa = new Vector3[n]; sa = new Vector3[n]; pb = new Vector3[n]; sb = new Vector3[n]; ra = new Quaternion[n]; rb = new Quaternion[n]; }
            dtKogu += UnityEngine.Time.deltaTime; if (Samm > 1 && ((UnityEngine.Time.frameCount + GetInstanceID()) & 0x7fffffff) % Samm != 0 || Nahtav != null && !Nahtav.isVisible) return;
            float dt = dtKogu; dtKogu = 0;
            ta += dt * Speed; if (loopA && a.len > 0) ta %= a.len; else ta = Mathf.Min(ta, a.len);
            Pose(a, ta, pa, ra, sa);
            if (w < 1 && b != null)
            {
                tb += dt * SpeedB; if (loopB && b.len > 0) tb %= b.len; else tb = Mathf.Min(tb, b.len);
                w = Mathf.Min(1, w + dt / fade); float k = U.Smooth(w);
                Pose(b, tb, pb, rb, sb);
                for (int i = 0; i < tf.Length; i++) { pa[i] = Vector3.Lerp(pb[i], pa[i], k); ra[i] = Quaternion.Slerp(rb[i], ra[i], k); sa[i] = Vector3.Lerp(sb[i], sa[i], k); }
            }
            for (int i = 0; i < tf.Length; i++) { tf[i].localPosition = pa[i]; tf[i].localRotation = ra[i]; tf[i].localScale = sa[i]; }
            Vaata(dt);
        }
        /// O-317 (Ott 11.12: „liikumine ja emotsioonid loomulikuks“): pea ja kael pööravad vaatesihi poole (Klotsu, rääkija) animatsiooni peale; kael 40 %, pea 60 %, kuni ±70° ja ±25°
        public Vector3? LookAt; float lookW, lookY, lookP; Transform pea, kael; bool luudOtsitud;
        void Vaata(float dt)
        {
            if (!luudOtsitud) { luudOtsitud = true; foreach (var t in tf) { var nl = t.name.ToLowerInvariant(); if (nl.EndsWith("head")) pea = t; else if (nl.EndsWith("neck")) kael = t; } /* mixamorig:Head ja v2 head */ }
            if (pea == null) return; float wy = 0, wp = 0, tw = 0;
            if (LookAt.HasValue) { var d = LookAt.Value - pea.position; var f = transform.forward; f.y = 0; var df = new Vector3(d.x, 0, d.z); if (df.sqrMagnitude > .04f) { float ay = Vector3.SignedAngle(f, df, Vector3.up); if (Mathf.Abs(ay) < 115) { tw = 1; wy = Mathf.Clamp(ay, -70, 70); wp = Mathf.Clamp(Mathf.Atan2(d.y, df.magnitude) * Mathf.Rad2Deg, -25, 25); } } }
            lookW = Mathf.MoveTowards(lookW, tw, dt * 2.2f); if (tw > 0) { lookY = Mathf.LerpAngle(lookY, wy, dt * 6); lookP = Mathf.Lerp(lookP, wp, dt * 6); } if (lookW < .01f) return;
            var q = Quaternion.AngleAxis(lookY * lookW, Vector3.up) * Quaternion.AngleAxis(-lookP * lookW, transform.right);
            if (kael != null) kael.rotation = Quaternion.Slerp(Quaternion.identity, q, .4f) * kael.rotation; pea.rotation = Quaternion.Slerp(Quaternion.identity, q, kael != null ? .6f : 1) * pea.rotation;
        }
        public Transform Bone(string name)
        {
            foreach (var t in tf) if (t.name == name) return t;
            foreach (var t in tf) if (t.name.ToLower().Contains(name.ToLower())) return t;
            return null;
        }
    }
}
