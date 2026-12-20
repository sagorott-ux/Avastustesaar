// ilu 58 (O-257, Ott 22.11 22:28 „Arenda välja ja loo põhjalik algoritm, mis aitab trepid korda teha selle öö jooksul“; kirjeldus project-files klotsisaar/unity/trepilahendaja.md):
// trepilahendaja – parandused on ANDMED (Resources/Kodu2/trepiparandused.json), mäng ehitab need laadimisel (TlLoad, lipp trepilahendaja).
// Robot -kseq trepilahendaja: iga UMMIK-otsa tasku servast otsitakse sirge ühendus (astmed / tasane sild) käidavale pinnale väljaspool taskut,
// ehitatakse, kontrollitakse kohe sama „viib edasi“ reegliga (ViibEdasi, Klotsu Ground + Walk) + naaberotsad ei halvene → jääb, muidu võetakse tagasi.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Klotsi
{
    public partial class Kodu2
    {
        public class TlFix { public string ots, why; public Vector3 a, b; public float hw; public bool lo; } // lo = kalju-/maalõige (muur, maa) raja kohal
        public readonly List<TlFix> tlFix = new List<TlFix>();
        public readonly List<TlFix> tlNew = new List<TlFix>();
        public readonly List<string> tlLog = new List<string>();
        bool vbRaw, vbRec; readonly Dictionary<string, List<Vector3>> vbPock = new Dictionary<string, List<Vector3>>(); readonly Dictionary<string, Vector3[]> vbEnd = new Dictionary<string, Vector3[]>();
        const string TL_RES = "trepiparandused";
        List<Vector3> vbBig; const int VB_BIG = 400000; // ilu 58e: lahendaja suur võrk (ViibEdasi lõpus, kui vbBig != null)
        static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;

        /// ilu 58f (disain tsükkel 3: KITSAS 8 – muur0/1, kanalid, sillad, trepid, trepiotsad, linnatornid „ei ole majad (O-227), võib lõigata“): raja külgedelt lõigatavad
        static bool TlTrim(string hn, bool side = true) { if (Env.Hide("tltrim")) return false; foreach (var pre in TL_TRIM) if (hn.StartsWith(pre)) return true; if (side) foreach (var pre in TL_TRIM_S) if (hn.StartsWith(pre)) return true; return false; }
        static readonly string[] TL_TRIM = { "muur", "platvormid", "kanalid", "sillad", "trepiotsad", "otsakalju" }; // ilu 58g: ka raja keskelt (disain tsükkel 4: KITSAS kanalid T26o/T11o)
        static readonly string[] TL_TRIM_S = { "trepid_th", "trepid_laternad", "linnatornid" }; // ainult raja külgedelt (trepp/torn jääb käidavaks, regressioonikontroll)
        bool TlHas(string nm) { foreach (var f in tlFix) if (f.ots == nm) return true; return false; }
        static uint TlHash()
        {
            if (Env.Hide("trepilahendaja")) return 0u; var ta = Resources.Load<TextAsset>(RES + TL_RES); if (ta == null) return 0u;
            uint h = 2166136261; foreach (char ch in ta.text) { h ^= ch; h *= 16777619; } return h | 1u;
        }
        /// laadimisel: trepiparandused.json → üks võrk „trepiparandused“ (kivi, põrkekeha)
        List<TlFix> tlRead;
        List<TlFix> TlRead()
        {
            if (tlRead != null) return tlRead; tlRead = new List<TlFix>(); var ta = Resources.Load<TextAsset>(RES + TL_RES); if (ta == null) return tlRead;
            var L = Json.L(Json.Parse(ta.text), "fix"); if (L == null) return tlRead;
            foreach (var o in L)
            {
                var a = Json.Fa(o, "a"); var b = Json.Fa(o, "b"); if (a == null || b == null || a.Length < 3 || b.Length < 3) continue;
                tlRead.Add(new TlFix { ots = Json.S(o, "ots") ?? "?", a = new Vector3(a[0], a[1], a[2]), b = new Vector3(b[0], b[1], b[2]), hw = Json.F(o, "hw", 1.1f), why = Json.S(o, "k") ?? "", lo = Json.I(o, "lo") == 1 });
            }
            return tlRead;
        }
        /// lahendaja kaljulõige: läbikäigu ruumala raja kohal (muur + maa; T28–T34 juures ka kaljuruumid, O-253), põrand 0,1 m raja all, kõrgus 7 m, servadele kaljusein
        static string[] TlCutList(bool kr) { var l = new List<string> { "maa" }; l.AddRange(Env.Hide("tltrim") ? new[] { "muur", "platvormid" } : TL_TRIM); if (!Env.Hide("tltrim")) l.AddRange(TL_TRIM_S); if (kr) l.Add("kaljuruumid"); return l.ToArray(); }
        LkVol LkCutVol(TlFix f, int id)
        {
            int self = 0; int sp = f.ots.IndexOf(' '); if (sp > 1) int.TryParse(f.ots.Substring(1, sp - 1), out self); float khw = f.hw + .05f, kh = 7f;
            var v = new LkVol { a = f.a, b = f.b, lin = false, cut = TlCutList(self >= 28 && self <= 34), first = true, last = true, t = id, fl = Env.Hide("tlpohi") ? .1f : -.05f, sein = true, maa = true, khw = khw, kh = kh };
            var d = v.b - v.a; v.L = new Vector2(d.x, d.z).magnitude; v.u = new Vector3(d.x, 0, d.z) / Mathf.Max(.01f, v.L); v.s = new Vector3(-v.u.z, 0, v.u.x); v.sl = d.y / Mathf.Max(.01f, v.L); v.e0 = .3f; v.e1 = .3f;
            var nc = new Vector3(-v.sl * v.u.x, 1, -v.sl * v.u.z); float c0 = v.a.y - v.sl * Vector3.Dot(v.u, v.a);
            v.n = new[] { v.s, -v.s, v.u, -v.u, nc, -nc };
            v.c = new[] { Vector3.Dot(v.s, v.a) + khw, -Vector3.Dot(v.s, v.a) + khw, Vector3.Dot(v.u, v.a) + v.L + v.e1, -Vector3.Dot(v.u, v.a) + v.e0, c0 + kh, -(c0 - v.fl) };
            var A = v.a - v.u * v.e0; var B = v.b + v.u * v.e1; v.bb = new Bounds(A, Vector3.zero);
            foreach (var q in new[] { A + v.s * khw, A - v.s * khw, B + v.s * khw, B - v.s * khw }) { v.bb.Encapsulate(new Vector3(q.x, Mathf.Min(A.y, B.y) - v.fl - .3f, q.z)); v.bb.Encapsulate(new Vector3(q.x, Mathf.Max(A.y, B.y) + kh + .3f, q.z)); }
            return v;
        }
        void TlLoad()
        {
            tlFix.Clear(); tlFix.AddRange(TlRead()); var swL = System.Diagnostics.Stopwatch.StartNew();
            if (!Env.Hide("tlelav") && tlFix.Count > 0) TlCuts(tlFix, 1900, "laad", null, null, null); // ilu 58e (disain: json muutis lk/ääris küpsetuse räsi): lõiked laadimisel elusalt, küpsetus ei sõltu json-ist
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); var sb = new System.Text.StringBuilder();
            foreach (var f in tlFix) sb.Append(" | ").Append(f.ots).Append(": ").Append(TlBuild(f, tlFix, v, t, uv, nr));
            StoneGO("trepiparandused", new BkMesh { v = v.ToArray(), n = nr.ToArray(), uv = uv.ToArray(), t = t.ToArray(), log = new string[0] });
            Debug.Log("[K] trepilahendaja: parandusi " + tlFix.Count + " (" + swL.ElapsedMilliseconds + " ms)" + sb);
        }
        /// ilu 58e: paranduste lõiked – käsipuud (kasipuud) raja koridoris ära (iga parandus, disain: „käsipuu tohib lühendada, et 2,2 m mahuks“),
        /// lo = kaljulõige (ehitise müür/platvormid + maa võrk + kõrguskaart + kaljusein „tl_sein_*“). undo/hmU/gos = lahendaja tagasivõtt (laadimisel null).
        void TlCuts(List<TlFix> fs, int id0, string tag, List<KeyValuePair<MeshFilter, Mesh>> undo, List<KeyValuePair<int, float>> hmU, List<GameObject> gos)
        {
            var vol = new List<LkVol>(); var kpv = new List<LkVol>(); int q = 0;
            foreach (var f in fs) { var kv = LkCutVol(f, id0 + q); kv.cut = new[] { "kasipuud" }; kv.sein = false; kv.maa = false; kpv.Add(kv); if (f.lo) vol.Add(LkCutVol(f, id0 + q)); q++; }
            lkUndo.Clear();
            var kp = transform.Find("kasipuud"); if (kp != null && !Env.Hide("tlkasipuu")) LabiLoige(kp.gameObject, kpv);
            if (vol.Count > 0)
            {
                foreach (var gn in new[] { "ehitis", "maastik", "trepiotsad", "otsakalju" }) { var go = transform.Find(gn); if (go != null && (gn == "ehitis" || gn == "maastik" || !Env.Hide("tltrim"))) LabiLoige(go.gameObject, vol); }
                foreach (var f in fs) if (f.lo) MaaRadaSeg(new[] { f.a, f.b }, f.hw + .3f, hmU); Physics.SyncTransforms();
                string wn = "tl_sein_" + tag; KaljuKaik(vol, wn); var wt = transform.Find(wn); if (wt != null && gos != null) gos.Add(wt.gameObject);
            }
            if (undo != null) undo.AddRange(lkUndo); lkUndo.Clear(); Physics.SyncTransforms();
        }
        /// kas parandusel on otsas a (atA) / b liitekoht teise parandusega (sama ots, ühine punkt) → seal rinnatis/põsk lühem, et pööre ei sulgeks järgmist lõiku
        /// ilu 58f (disain tsükkel 3: „rinnatis/põsk 0“ lühikestel lõikudel – liitekohas lühendati mõlemalt poolt kuni otsani): teise lõigu suund liitekohast eemale (null = liitekohta pole)
        /// punkt (x, z, y) on mõne teise sama otsa lõigu käiguraja sees (laius hw, otstes 0,3 m, kõrgus ± 1,5 m)
        static bool TlInOther(List<TlFix> all, TlFix f, Vector3 p, float y)
        {
            if (all == null || Env.Hide("tlrinnatiskate")) return false;
            foreach (var g in all)
            {
                if (g == f || g.ots != f.ots) continue; var d = g.b - g.a; float L = new Vector2(d.x, d.z).magnitude; if (L < .05f) continue; var u = new Vector3(d.x, 0, d.z) / L; var sv = new Vector3(-u.z, 0, u.x);
                var r = p - g.a; r.y = 0; float al = Vector3.Dot(r, u), la = Mathf.Abs(Vector3.Dot(r, sv)); if (al < -.3f || al > L + .3f || la > g.hw + .05f) continue;
                if (Mathf.Abs(y - Mathf.Lerp(g.a.y, g.b.y, Mathf.Clamp01(al / L))) < 1.5f) return true;
            }
            return false;
        }
        static Vector3 TlJoinDir(TlFix f, List<TlFix> all, bool atA)
        {
            if (all == null) return Vector3.zero; var p = atA ? f.a : f.b;
            foreach (var g in all)
            {
                if (g == f || g.ots != f.ots) continue; Vector3 o;
                if (Vector3.Distance(g.a, p) < .2f) o = g.b - g.a; else if (Vector3.Distance(g.b, p) < .2f) o = g.a - g.b; else continue;
                o.y = 0; if (o.sqrMagnitude > 1e-4f) return o.normalized;
            }
            return Vector3.zero;
        }
        /// üks parandus: sirge rada a → b, laius 2·hw, astmed ≤ 0,2 m (tasane, kui vahe < 0,1), otstes 0,3 m üle.
        /// ilu 58e (disain tsükkel 2 „välimus“): rinnatis/põsk on käiguraja KÕRVAL (laius jääb 2·hw); tasane sild > 2 m tühimiku kohal = kivikaar all
        /// (0,4 m kiviread, kaare tõus ≤ 1,6 m, otsad maani), rinnatis 0,85 m + kattekivi mõlemal pool; astmetel kivipõsed mõlemal pool
        /// (kaldus, 0,35 m astmetest kõrgemal, languse kohal 1 m), maani. Liitekohas teise lõiguga lühem (pööre jääb lahti).
        string TlBuild(TlFix f, List<TlFix> ctx, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            var d = f.b - f.a; float L = new Vector2(d.x, d.z).magnitude; if (L < .05f) return "liiga lühike"; var u = new Vector3(d.x, 0, d.z) / L; var s = new Vector3(-u.z, 0, u.x);
            float H = f.b.y - f.a.y; int n = Mathf.Abs(H) < .1f ? 0 : Mathf.CeilToInt(Mathf.Abs(H) / .2f); var A = f.a - u * .3f; float LL = L + .6f; int nR = 0;
            bool old = Env.Hide("tlkuju"); bool flat = n == 0;
            float gapMax = 0; for (int i = 0; i <= 8; i++) { var pc = Vector3.Lerp(f.a, f.b, i / 8f); gapMax = Mathf.Max(gapMax, Mathf.Lerp(f.a.y, f.b.y, i / 8f) - Ground(new Vector3(pc.x, pc.y - .05f, pc.z))); }
            bool arch = !old && flat && L > 2f && gapMax > 1f; float rise = Mathf.Min(1.6f, LL * .22f);
            int m = flat ? Mathf.Max(1, Mathf.CeilToInt(LL / (old ? 1f : .4f))) : n + 1;
            for (int k = 0; k < m; k++)
            {
                float top = flat ? Mathf.Max(f.a.y, f.b.y) : f.a.y + H * k / n; var c0 = A + u * (LL * k / m); var c1 = A + u * (LL * (k + 1) / m + (k < m - 1 ? .02f : 0));
                float g = float.MaxValue; foreach (var q in new[] { c0 - s * f.hw, c0 + s * f.hw, c1 + s * f.hw, c1 - s * f.hw }) g = Mathf.Min(g, Ground(new Vector3(q.x, top - .05f, q.z)));
                float th = top - g > 3.6f ? .45f : Mathf.Clamp(top - g + .3f, .3f, 4f);
                if (arch) { float tt = (k + .5f) / m; th = k == 0 || k == m - 1 ? Mathf.Clamp(top - g + .3f, .5f + rise, 6f) : Mathf.Min(.5f + rise * (1f - Mathf.Sin(Mathf.PI * tt)), Mathf.Max(.5f, top - g + .3f)); }
                Block(new[] { c0 - s * f.hw, c0 + s * f.hw, c1 + s * f.hw, c1 - s * f.hw }, new[] { top, top, top, top }, th, v, t, uv, nr);
                if (!old) continue;
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    var mid = (c0 + c1) * .5f + s * sg * (f.hw + .3f); float g2 = Ground(new Vector3(mid.x, top + .3f, mid.z)); if (top - g2 <= .45f) continue;
                    float lo = sg > 0 ? f.hw - .2f : -f.hw, hi = sg > 0 ? f.hw : -(f.hw - .2f);
                    Block(new[] { c0 + s * lo, c0 + s * hi, c1 + s * hi, c1 + s * lo }, new[] { top + .9f, top + .9f, top + .9f, top + .9f }, .95f, v, t, uv, nr); nR++;
                }
            }
            if (!old)
            {   // külgmine kivisein (rinnatis / põsk) kummalgi pool, käiguraja kõrval; tükid 1 m, igaüks oma kõrgusega (langus > 0,45 m → 1 m, muidu põsk 0,35 m; tasasel maal põske pole)
                // liitekohas: pöörde sisekülg lühem, väliskülg pikem (hw · tan(θ/2)), sirge jätk ilma muutuseta
                var jA = TlJoinDir(f, ctx, true); var jB = TlJoinDir(f, ctx, false);
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    float x0 = .3f, x1 = LL - .3f;
                    if (jA != Vector3.zero) { float th2 = Mathf.Tan(Mathf.Min(80f, Vector3.Angle(u, -jA)) * .5f * Mathf.Deg2Rad) * (f.hw + .25f) + .05f; bool inner = Vector3.Dot(s * sg, jA) > 0; x0 += inner ? Mathf.Min(th2, L * .45f) : -Mathf.Min(th2, .3f); }
                    if (jB != Vector3.zero) { float th2 = Mathf.Tan(Mathf.Min(80f, Vector3.Angle(u, jB)) * .5f * Mathf.Deg2Rad) * (f.hw + .25f) + .05f; bool inner = Vector3.Dot(s * sg, jB) > 0; x1 -= inner ? Mathf.Min(th2, L * .45f) : -Mathf.Min(th2, .3f); }
                    int ms = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 1f));
                    for (int k = 0; k < ms && x1 > x0 + .2f; k++)
                    {
                        float xa = x0 + (x1 - x0) * k / ms, xb = x0 + (x1 - x0) * (k + 1) / ms; var pa = A + u * xa; var pb = A + u * xb;
                        float ya = flat ? Mathf.Max(f.a.y, f.b.y) : Mathf.Lerp(f.a.y, f.b.y, Mathf.Clamp01((xa - .3f) / L)), yb = flat ? ya : Mathf.Lerp(f.a.y, f.b.y, Mathf.Clamp01((xb - .3f) / L));
                        var mo = (pa + pb) * .5f + s * sg * (f.hw + .6f); float gm = Ground(new Vector3(mo.x, Mathf.Max(ya, yb) + .3f, mo.z)); float drop = (ya + yb) * .5f - gm;
                        bool bridge = flat && L > 2f && gapMax > .45f; float hgt = drop > .45f || bridge ? .85f : flat ? 0f : .35f; if (hgt <= 0f) continue;
                        float i0 = sg > 0 ? f.hw : -f.hw - .25f, i1 = sg > 0 ? f.hw + .25f : -f.hw;
                        if (TlInOther(ctx, f, pa + s * (sg * f.hw), ya) || TlInOther(ctx, f, pb + s * (sg * f.hw), yb) || TlInOther(ctx, f, (pa + pb) * .5f + s * (sg * f.hw), (ya + yb) * .5f)) continue; // ilu 58g: teise lõigu käiguraja peale ei tule
                        float gl = Mathf.Min(Ground(new Vector3((pa + s * sg * f.hw).x, ya - .05f, (pa + s * sg * f.hw).z)), Ground(new Vector3((pb + s * sg * f.hw).x, yb - .05f, (pb + s * sg * f.hw).z)));
                        float thW = Mathf.Clamp(Mathf.Max(ya, yb) + hgt - gl + .3f, hgt + .5f, 8f);
                        Block(new[] { pa + s * i0, pa + s * i1, pb + s * i1, pb + s * i0 }, new[] { ya + hgt, ya + hgt, yb + hgt, yb + hgt }, thW, v, t, uv, nr); nR++;
                        if (hgt > .5f) Block(new[] { pa + s * (i0 - .05f), pa + s * (i1 + .05f), pb + s * (i1 + .05f), pb + s * (i0 - .05f) }, new[] { ya + hgt + .12f, ya + hgt + .12f, yb + hgt + .12f, yb + hgt + .12f }, .12f, v, t, uv, nr); // kattekivi
                    }
                }
            }
            return (n == 0 ? (arch ? "kaarsild" : "sild") : "astmed " + n + " × " + (Mathf.Abs(H) / n).ToString("0.00", IC)) + ", " + L.ToString("0.0", IC) + " m, laius " + (2 * f.hw).ToString("0.0", IC) + ", rinnatis/põsk " + nR;
        }
        GameObject TlGO(TlFix f, List<TlFix> ctx, string nm)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>(); TlBuild(f, ctx, v, t, uv, nr);
            if (v.Count == 0) return null; var m = new Mesh { name = nm, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            var go = new GameObject(nm); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = stairStone != null ? stairStone : RockMat(); go.AddComponent<MeshCollider>().sharedMesh = m; return go;
        }

        struct TlCand { public Vector3 a, b; public float hw, cost, gap; public bool lo; }
        /// sirge rada a → b vaba? (kõrguskaart ei tõuse raja kohale, Klotsu kapsel mahub kolmes reas, maja/müür takistab) → null = vaba, muidu põhjus
        string TlLine(Vector3 a, Vector3 b, float hw, out float gap) { float cd; return TlLine(a, b, hw, out gap, 0, out cd); }
        /// cut > 0: muur* (T28–T34 ka kaljuruumid*) ja kõrguskaart (≤ 8 m) raja kohal on lubatud (need lõigatakse); cd = suurim lõike kõrgus
        string TlLine(Vector3 a, Vector3 b, float hw, out float gap, int cut, out float cd)
        {
            gap = 0; cd = 0; var d = b - a; float L = new Vector2(d.x, d.z).magnitude; var u = new Vector3(d.x, 0, d.z) / Mathf.Max(.01f, L); var s = new Vector3(-u.z, 0, u.x); int ns = Mathf.Max(2, Mathf.CeilToInt(L / .25f));
            for (int i = 0; i <= ns; i++)
            {
                float f = i / (float)ns; var p = Vector3.Lerp(a, b, f); float y = Mathf.Lerp(a.y, b.y, f);
                if (f > .08f && f < .92f && M.GroundY(p) > y + .08f) { if (cut == 0 || M.GroundY(p) - y > 8f) return "maa " + (M.GroundY(p) - y).ToString("+0.0", IC); cd = Mathf.Max(cd, M.GroundY(p) - y); }
                foreach (float o in new[] { -(hw - .3f), 0f, hw - .3f })
                {
                    var pc = p + s * o; var hit = Physics.OverlapCapsule(new Vector3(pc.x, y + .55f, pc.z), new Vector3(pc.x, y + 1.75f, pc.z), .28f, NoTerrain, QueryTriggerInteraction.Ignore);
                    foreach (var hc in hit)
                    {
                        string hn = hc.name; if (hn == "kasipuud" && !Env.Hide("tlkasipuu")) continue; // ilu 58e: käsipuu lõigatakse raja kohalt ära (TlCuts)
                        bool rock = cut > 0 && ((hn.StartsWith("muur") || hn.StartsWith("platvormid") || cut >= 28 && cut <= 34 && hn.StartsWith("kaljuruumid")) && f > .04f && f < .96f || TlTrim(hn, o != 0f));
                        if (!rock) return "kapsel " + hn; cd = Mathf.Max(cd, 1.75f);
                    }
                }
                if (y - Ground(new Vector3(p.x, y + .3f, p.z)) > .6f) gap += L / ns;
            }
            return null;
        }
        /// ühe UMMIK-otsa kandidaadid: tasku servarakkudest 16 suunas kuni 8 m, esimene käidav pind väljaspool taskut (± 4,5 m, kalle ≤ 37°)
        List<TlCand> TlCands(string nm, int self, List<Vector3> pock, Dictionary<string, int> why)
        {
            const float G = .4f; var key = new Dictionary<long, float>(); System.Func<float, float, long> kk = (x, z) => (long)Mathf.FloorToInt(x / G) * 100003L + Mathf.FloorToInt(z / G);
            foreach (var c in pock) key[kk(c.x, c.z)] = c.y;
            System.Func<Vector3, bool> inP = q => { float y; return key.TryGetValue(kk(q.x, q.z), out y) && Mathf.Abs(y - q.y) < .6f; };
            var edge = new List<Vector3>();
            foreach (var c in pock) { bool e = false; foreach (var o in new[] { new Vector3(G, 0, 0), new Vector3(-G, 0, 0), new Vector3(0, 0, G), new Vector3(0, 0, -G) }) if (!key.ContainsKey(kk(c.x + o.x, c.z + o.z))) e = true; if (e) edge.Add(c); }
            int stride = Mathf.Max(1, edge.Count / 70); var res = new List<TlCand>(); var W = TrepiW(); Vector3[] own; W.TryGetValue(self, out own);
            System.Action<string> no = w => { int c; why.TryGetValue(w, out c); why[w] = c + 1; };
            for (int ei = 0; ei < edge.Count; ei += stride)
            {
                var bp = edge[ei];
                for (int di = 0; di < 16; di++)
                {
                    var dir = Quaternion.Euler(0, di * 22.5f, 0) * Vector3.forward;
                    int nBad = 0;
                    for (float r = .4f; r <= 8.01f && nBad < 6; r += .4f)
                    {
                        var q = bp + dir * r; var ys = new List<float>(); float hy = M.GroundY(q); if (M.Slope(q) <= 37f) ys.Add(hy);
                        foreach (var h in Physics.RaycastAll(new Vector3(q.x, bp.y + 5f, q.z), Vector3.down, 10f, NoTerrain, QueryTriggerInteraction.Ignore)) if (h.normal.y >= .8f && h.point.y > hy - .05f) ys.Add(h.point.y);
                        bool took = false;
                        foreach (float ty in ys)
                        {
                            float dy = ty - bp.y; if (Mathf.Abs(dy) > 4.5f) continue; var tq = new Vector3(q.x, ty, q.z);
                            if (inP(tq)) continue; if (!Env.Hide("tlsirgehea") && !TlIsGood(tq)) { no("siht pole hea ala"); continue; } if (Mathf.Abs(dy) > .3f && r < Mathf.Abs(dy) / .75f) { no("järsk"); continue; }
                            if (Wet(tq)) { no("vesi"); continue; }
                            if (own != null && TlNearStair(own, tq)) { no("oma trepp"); continue; }
                            if (WalkR(tq, false) != null) { no("siht ei ole käidav"); continue; }
                            float gap; string w1 = TlLine(bp, tq, 1.1f, out gap); float hw = 1.1f;
                            bool lo = false; float cd = 0;
                            if (w1 != null) { string w2 = TlLine(bp, tq, .65f, out gap); if (w2 == null) hw = .65f; else if (!Env.Hide("lahendajaloige") && TlLine(bp, tq, 1.1f, out gap, self, out cd) == null) lo = true; else { no(w1.StartsWith("kapsel") ? w1 : "maa raja kohal"); nBad++; continue; } }
                            res.Add(new TlCand { a = bp, b = tq, hw = hw, gap = gap, lo = lo, cost = r + 3f * Mathf.Abs(dy) + 2f * gap + (hw < 1f ? 20f : 0f) + (lo ? 10f + 1.5f * cd : 0f) }); took = true; break;
                        }
                        if (took) break;
                    }
                }
            }
            res.Sort((x, y) => x.cost.CompareTo(y.cost));
            var pick = new List<TlCand>();
            foreach (var c in res) { bool dup = false; foreach (var p in pick) if (Vector3.Distance(p.b, c.b) < 1.2f || Vector3.Distance(p.a, c.a) < .5f && Vector3.Angle(p.b - p.a, c.b - c.a) < 20f) dup = true; if (!dup) pick.Add(c); if (pick.Count >= 8) break; }
            return pick;
        }
        static bool TlNearStair(Vector3[] w, Vector3 p)
        {
            for (int i = 0; i + 1 < w.Length; i++)
            {
                var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue; var ap = new Vector2(p.x - a.x, p.z - a.z);
                float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / l2); if ((ap - ab * f).sqrMagnitude < 1.35f * 1.35f && Mathf.Abs(p.y - (a.y + d.y * f)) < 1.4f) return true;
            }
            return false;
        }

        // ---------- ilu 58d (disain lahendaja 1. jooks: 5/35, „otsing liiga kitsas – vaja A* kuni 30 m, kõverad, vahemademed“) ----------
        // A* 0,5 m ruudustikul (olek = ruut + kõrgus 0,1 m kaupa) otsa taskust kuni hea alani (teiste korras otste taskud = tõestatult käidav, ≥ 120 m² või teine trepp).
        // Sammud: kõnd (olemas, 1), ehitus samal kõrgusel / ±0,33 m ruudu kohta (astmed ≤ 0,2 m, 3), sild üle languse (6), kivikai vee kohal ≤ 1 m (6),
        // kaljulõige (muur*, maa ≤ 6 m, T28–T34 kaljuruumid*, platvormid*; 10). Maja, linn, torn, trepp, vesi ilma kaita = keelatud. Raadius 30 m, kuni 60 000 olekut.
        public readonly HashSet<long> tlGoodK = new HashSet<long>(); readonly Dictionary<long, List<float>> tlGood = new Dictionary<long, List<float>>();
        static long TlK(float x, float z) { return (long)Mathf.FloorToInt(x / .4f) * 100003L + Mathf.FloorToInt(z / .4f); }
        void TlGoodAdd(List<Vector3> cells) { foreach (var c in cells) { long k = TlK(c.x, c.z); List<float> l; if (!tlGood.TryGetValue(k, out l)) tlGood[k] = l = new List<float>(); l.Add(c.y); } }
        bool TlIsGood(Vector3 p) { List<float> l; if (!tlGood.TryGetValue(TlK(p.x, p.z), out l)) return false; foreach (float y in l) if (Mathf.Abs(y - p.y) < .5f) return true; return false; }
        static bool TlOwn(Vector3[] w, float eY, Vector3 p)
        {   // oma trepi koridor, v.a otsa lähedane osa (sama reegel nagu ViibEdasi own)
            for (int i = 0; i + 1 < w.Length; i++)
            {
                var a = w[i]; var d = w[i + 1] - a; var ab = new Vector2(d.x, d.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue; var ap = new Vector2(p.x - a.x, p.z - a.z);
                float f = Vector2.Dot(ap, ab) / l2; if (f < 0 || f > 1) continue; float ly = a.y + d.y * f; if (Mathf.Abs(ly - eY) <= .45f) continue;
                if ((ap - ab * f).sqrMagnitude < 1.35f * 1.35f && Mathf.Abs(p.y - ly) < 1.4f) return true;
            }
            return false;
        }
        class TlNode { public int ix, iz, yq, kind, prev = -1; public float g, y; } // kind 0 kõnd, 1 ehitus, 2 sild, 3 kai, 4 lõige
        /// tagastab ehitatavad lõigud (kõnniosad välja jäetud) või null; why = põhjus.
        /// ilu 58e (disain tsükkel 2: 60 000 olekut otsas, „ei leidnud head ala“): head alad = suur võrk (vbBig), kaugushinnang = 2D kaugus lähima hea rakuni (×1,5),
        /// olek ruut + kõrgus 0,2 m kaupa, kõnd ainult 4 suunas ViibEdasi reegliga (ka poolel teel), ehitus 8 suunas + laiuse kontroll ±0,8 m (kitsas = +12/m),
        /// vesi: kai 0,2–1,2 m, kõrgemal sild; käsipuu ei takista (lõigatakse); väike tasku (< 4 m²) → algus otse trepi otsast.
        List<TlFix> TlAstar(string nm, int self, List<Vector3> pock, Vector3 E, Vector3 uE, HashSet<long> banned, out string why, float R = 30f)
        {
            const float G = .5f; int MAXP = R > 31f ? 220000 : 150000; why = null; Vector3[] own; TrepiW().TryGetValue(self, out own); bool kr = self >= 28 && self <= 34;
            int NC = Mathf.CeilToInt(2 * R / G) + 3, bx = Mathf.FloorToInt((E.x - R) / G) - 1, bz = Mathf.FloorToInt((E.z - R) / G) - 1; var hd = new float[NC, NC]; const float INF = 1e9f; int nGood = 0;
            for (int i = 0; i < NC; i++) for (int j = 0; j < NC; j++) { float cx = (bx + i + .5f) * G, cz = (bz + j + .5f) * G; bool gd = tlGood.ContainsKey(TlK(cx, cz)) || tlGood.ContainsKey(TlK(cx - .2f, cz - .2f)); hd[i, j] = gd ? 0 : INF; if (gd) nGood++; }
            if (nGood == 0) { why = R.ToString("0", IC) + " m sees head ala pole"; return null; }
            const float DG = 1.414f * G;
            for (int i = 0; i < NC; i++) for (int j = 0; j < NC; j++) { float h = hd[i, j]; if (i > 0) { h = Mathf.Min(h, hd[i - 1, j] + G); if (j > 0) h = Mathf.Min(h, hd[i - 1, j - 1] + DG); if (j < NC - 1) h = Mathf.Min(h, hd[i - 1, j + 1] + DG); } if (j > 0) h = Mathf.Min(h, hd[i, j - 1] + G); hd[i, j] = h; }
            for (int i = NC - 1; i >= 0; i--) for (int j = NC - 1; j >= 0; j--) { float h = hd[i, j]; if (i < NC - 1) { h = Mathf.Min(h, hd[i + 1, j] + G); if (j < NC - 1) h = Mathf.Min(h, hd[i + 1, j + 1] + DG); if (j > 0) h = Mathf.Min(h, hd[i + 1, j - 1] + DG); } if (j < NC - 1) h = Mathf.Min(h, hd[i, j + 1] + G); hd[i, j] = h; }
            System.Func<int, int, float> Hh = (ix, iz) => { int i = ix - bx, j = iz - bz; return i < 0 || j < 0 || i >= NC || j >= NC || hd[i, j] >= INF ? 0f : hd[i, j]; };
            var nodes = new List<TlNode>(); var best = new Dictionary<long, int>(); var heap = new List<KeyValuePair<float, int>>();
            System.Func<int, int, int, long> key = (ix, iz, yq) => ((long)(ix + 2000) * 4000L + (iz + 2000)) * 4000L + (yq + 2000);
            System.Action<int, float> push = (id, f0) => { heap.Add(new KeyValuePair<float, int>(f0, id)); int c = heap.Count - 1; while (c > 0) { int pa = (c - 1) / 2; if (heap[pa].Key <= heap[c].Key) break; var t0 = heap[pa]; heap[pa] = heap[c]; heap[c] = t0; c = pa; } };
            System.Func<int> pop = () => { var r = heap[0].Value; var last = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1); if (heap.Count > 0) { heap[0] = last; int c = 0; while (true) { int l = 2 * c + 1, rr = l + 1, m = c; if (l < heap.Count && heap[l].Key < heap[m].Key) m = l; if (rr < heap.Count && heap[rr].Key < heap[m].Key) m = rr; if (m == c) break; var t0 = heap[m]; heap[m] = heap[c]; heap[c] = t0; c = m; } } return r; };
            System.Func<int, int, float, int, float, int, bool> add = (ix, iz, y, kind, g, prev) =>
            {
                int yq = Mathf.RoundToInt(y * 5f); long k = key(ix, iz, yq); int o; if (best.TryGetValue(k, out o) && nodes[o].g <= g) return false;
                var n = new TlNode { ix = ix, iz = iz, yq = yq, y = y, kind = kind, g = g, prev = prev }; nodes.Add(n); best[k] = nodes.Count - 1; push(nodes.Count - 1, g + 1.5f * Hh(ix, iz)); return true;
            };
            System.Func<TlNode, Vector3> P = n => new Vector3((n.ix + .5f) * G, n.y, (n.iz + .5f) * G);
            bool fromE = pock.Count < 25 && !Env.Hide("tlalgusots"); var E0 = E + uE * .5f;
            if (fromE) add(Mathf.FloorToInt(E0.x / G), Mathf.FloorToInt(E0.z / G), E.y, 1, 0f, -1);
            else foreach (var c in pock) add(Mathf.FloorToInt(c.x / G), Mathf.FloorToInt(c.z / G), c.y, 0, 0f, -1);
            var cnt = new Dictionary<string, int>(); System.Action<string> no = w => { int c; cnt.TryGetValue(w, out c); cnt[w] = c + 1; };
            System.Func<string, int> cls = hn => hn == "kasipuud" && !Env.Hide("tlkasipuu") || hn.StartsWith("tl_") ? 0 : hn.StartsWith("muur") || hn.StartsWith("platvormid") || kr && hn.StartsWith("kaljuruumid") || TlTrim(hn, false) ? 1 : 2; // 0 ei takista, 1 lõigatav, 2 keelatud
            // ilu 58g (disain tsükkel 4: 6 tagasivõttu „kaldtee kapsel [tl_…]“ – uus rada kattis teise trepi): teiste treppide koridor (keskjoonest < 2,3 m, trepist −3…+2,6 m) ehitusele keelatud
            var stA = new List<Vector3>(); var stB = new List<Vector3>(); var stK = new List<int>();
            if (!Env.Hide("tltrepikoridor")) foreach (var kv in TrepiW()) { if (kv.Key == self) continue; var w = kv.Value; for (int i = 0; i + 1 < w.Length; i++) { if (TlDist2(w[i], w[i + 1], E) > (R + 8f) * (R + 8f) * 4f) continue; stA.Add(w[i]); stB.Add(w[i + 1]); stK.Add(kv.Key); } }
            System.Func<Vector3, int> inSt = b =>
            {
                for (int i = 0; i < stA.Count; i++)
                {
                    var a = stA[i]; var ab = new Vector2(stB[i].x - a.x, stB[i].z - a.z); float l2 = ab.sqrMagnitude; if (l2 < 1e-4f) continue; var ap = new Vector2(b.x - a.x, b.z - a.z); float t = Vector2.Dot(ap, ab) / l2; if (t < 0 || t > 1) continue;
                    if ((ap - ab * t).sqrMagnitude >= 2.3f * 2.3f) continue; float ly = Mathf.Lerp(a.y, stB[i].y, t); if (b.y > ly + 2.6f || b.y < ly - 3f) continue; return stK[i];
                }
                return -1;
            };
            int pops = 0, goal = -1; var closed = new HashSet<long>();
            while (heap.Count > 0 && pops < MAXP)
            {
                int id = pop(); var cur = nodes[id]; long ck = key(cur.ix, cur.iz, cur.yq); if (closed.Contains(ck)) continue; closed.Add(ck); pops++;
                var cp = P(cur);
                if (cur.prev >= 0 && cur.kind == 0 && TlIsGood(cp) && !banned.Contains(TlK(cp.x, cp.z))) { goal = id; break; }
                for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue; bool diag = dx != 0 && dz != 0; int nx = cur.ix + dx, nz = cur.iz + dz; float d = diag ? DG : G;
                        var q = new Vector3((nx + .5f) * G, cp.y, (nz + .5f) * G); if (new Vector2(q.x - E.x, q.z - E.z).magnitude > R) continue;
                        if (!diag)
                        {   // kõnd olemasoleval pinnal (sama reegel nagu ViibEdasi)
                            float gy = Ground(new Vector3(q.x, cp.y + .5f, q.z)); var qg = new Vector3(q.x, gy, q.z);
                            if (Mathf.Abs(gy - cp.y) <= .45f && (own == null || !TlOwn(own, E.y, qg)) && !Wet(qg) && WalkR(qg, false) == null)
                            {
                                var mid = (cp + qg) * .5f; mid.y = Ground(new Vector3(mid.x, Mathf.Max(cp.y, gy) + .5f, mid.z));
                                if (Mathf.Abs(mid.y - cp.y) <= .45f && WalkR(mid, false) == null) { add(nx, nz, gy, 0, cur.g + d, id); continue; }
                            }
                        }
                        float dyMax = .66f * d; var sd = new Vector3(-dz, 0, dx).normalized;
                        foreach (float dy in new[] { 0f, dyMax, -dyMax })
                        {
                            float y2 = cp.y + dy; var b = new Vector3(q.x, y2, q.z); if (own != null && TlOwn(own, E.y, b)) { no("oma trepp"); continue; }
                            int sk = inSt(b); if (sk >= 0) { no("trepi koridor"); continue; }
                            float above = Ground(new Vector3(q.x, y2 - .05f, q.z)); float hm = M.GroundY(b); int kind = 1; float cost = 3f; bool bad = false, narrow = false;
                            foreach (var hc in Physics.OverlapCapsule(new Vector3(q.x, y2 + .55f, q.z), new Vector3(q.x, y2 + 1.75f, q.z), .3f, NoTerrain, QueryTriggerInteraction.Ignore))
                            { int c = cls(hc.name); if (c == 1) { kind = 4; cost = 10f; } else if (c == 2) { bad = true; no("kapsel " + (hc.name.Length > 20 ? hc.name.Substring(0, 20) : hc.name)); break; } }
                            if (bad) continue;
                            if (!Env.Hide("tllaius")) foreach (float sg in new[] { -1f, 1f })
                                {
                                    var ps = q + sd * sg * .8f;
                                    foreach (var hc in Physics.OverlapCapsule(new Vector3(ps.x, y2 + .55f, ps.z), new Vector3(ps.x, y2 + 1.75f, ps.z), .25f, NoTerrain, QueryTriggerInteraction.Ignore))
                                    { int c = cls(hc.name); if (c == 1) { kind = 4; cost = 10f; } else if (c == 2) { if (TlTrim(hc.name, true)) { kind = 4; cost = Mathf.Max(cost, 6f); } else narrow = true; } }
                                }
                            if (hm > y2 + .05f) { if (hm - y2 > 6f) { no("maa > 6 m"); continue; } kind = 4; cost = 10f; }
                            float wy = WaterYAt(q.x, q.z); bool wet = !float.IsNaN(wy) && wy > hm - .05f && wy > y2 - 4f;
                            if (wet) { if (y2 < wy + .2f) { no("vesi"); continue; } if (kind != 4) { kind = y2 <= wy + 1.2f ? 3 : 2; cost = 6f; } }
                            else if (kind != 4 && y2 - above > .6f) { kind = 2; cost = 6f; }
                            if (narrow) { cost += 12f; no("kitsas"); }
                            add(nx, nz, y2, kind, cur.g + cost * d + (dy != 0 ? .2f : 0f), id);
                        }
                    }
            }
            if (goal < 0) { var sb = new System.Text.StringBuilder(); var wl = new List<KeyValuePair<string, int>>(cnt); wl.Sort((x, y) => y.Value.CompareTo(x.Value)); for (int i = 0; i < wl.Count && i < 5; i++) sb.Append(i > 0 ? ", " : "").Append(wl[i].Key).Append(" ×").Append(wl[i].Value); why = "A* ei leidnud " + R.ToString("0", IC) + " m sees head ala (" + pops + " olekut, häid rakke " + nGood + (fromE ? ", algus otsast" : "") + "; " + sb + ")"; return null; }
            var path = new List<TlNode>(); for (int i = goal; i >= 0; i = nodes[i].prev) path.Add(nodes[i]); path.Reverse();
            var res = new List<TlFix>(); int j2 = 0; bool sill = false; bool anyB = false; foreach (var pn in path) if (pn.kind != 0 && pn.prev >= 0) anyB = true;
            if (!anyB && path.Count >= 2 && !Env.Hide("tlsillutis")) { sill = true; foreach (var pn in path) if (pn.prev >= 0) pn.kind = 1; } // ilu 58f (T13 alus ×3 „ainult kõnnitee“): kõnnitee kivisillutiseks (laius 2,2, ViibEdasi näeb uut pinda)
            while (j2 < path.Count)
            {
                if (path[j2].kind == 0) { j2++; continue; }
                int a0 = Mathf.Max(0, j2 - 1), e = j2; while (e < path.Count && path[e].kind != 0) e++; int a1 = Mathf.Min(path.Count - 1, e); // ehitusjupp koos kõnni-ankrutega
                var pts = new List<Vector3>(); bool lo = false; for (int k = a0; k <= a1; k++) { pts.Add(k == 0 && fromE ? E : P(path[k])); if (path[k].kind == 4) lo = true; }
                int s0 = 0;
                while (s0 < pts.Count - 1)
                {
                    int s1 = s0 + 1;
                    while (s1 + 1 < pts.Count) { bool ok = true; var A = pts[s0]; var B = pts[s1 + 1]; for (int k = s0 + 1; k <= s1; k++) { var ab = new Vector2(B.x - A.x, B.z - A.z); var ap = new Vector2(pts[k].x - A.x, pts[k].z - A.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); if ((ap - ab * f).magnitude > .3f || Mathf.Abs(pts[k].y - Mathf.Lerp(A.y, B.y, f)) > .15f) { ok = false; break; } } if (!ok) break; s1++; }
                    var fa = pts[s0]; var fb = pts[s1]; float gap; float cd; int cm = Env.Hide("tltrim") ? (lo ? self : 0) : self == 0 ? 100 : self; string w1 = TlLine(fa, fb, 1.1f, out gap, cm, out cd); float hw = 1.1f; string k2 = sill ? "sillutis (A* kõnd ≠ ViibEdasi) " : "";
                    if (w1 != null) { hw = .65f; k2 += "KITSAS (" + w1 + ") "; } bool lo2 = lo || cd > 0f;
                    res.Add(new TlFix { ots = nm, a = fa, b = fb, hw = hw, lo = lo2, why = k2 }); s0 = s1;
                }
                j2 = e;
            }
            var gp = P(nodes[goal]); why = "A* " + pops + " olekut, hind " + nodes[goal].g.ToString("0", IC) + ", siht " + gp.ToString("F1") + ", lõike " + res.Count + (fromE ? ", algus otsast" : "") + (R > 31f ? ", raadius " + R.ToString("0", IC) : ""); for (int bi = -8; bi <= 8; bi++) for (int bj = -8; bj <= 8; bj++) if (bi * bi + bj * bj <= 64) banned.Add(TlK(gp.x + bi * .4f, gp.z + bj * .4f)); // ilu 58f: järgmine katse ≥ 3 m eemal
            return res;
        }
        void TlSave(string dir)
        {
            var sb = new System.Text.StringBuilder("{\"b\": \"ilu 58 (O-257) trepilahendaja: iga kirje = sirge kivirada a → b (astmed ≤ 0,2 m, laius 2·hw, rinnatis langusel > 0,45 m); mäng ehitab laadimisel (lipp trepilahendaja)\", \"fix\": [");
            for (int i = 0; i < tlFix.Count; i++)
            {
                var f = tlFix[i]; if (i > 0) sb.Append(','); sb.Append("\n  {\"ots\": \"").Append(f.ots).Append("\", \"a\": [").Append(f.a.x.ToString("0.00", IC)).Append(", ").Append(f.a.y.ToString("0.00", IC)).Append(", ").Append(f.a.z.ToString("0.00", IC))
                    .Append("], \"b\": [").Append(f.b.x.ToString("0.00", IC)).Append(", ").Append(f.b.y.ToString("0.00", IC)).Append(", ").Append(f.b.z.ToString("0.00", IC)).Append("], \"hw\": ").Append(f.hw.ToString("0.00", IC)).Append(f.lo ? ", \"lo\": 1" : "").Append(", \"k\": \"").Append((f.why ?? "").Replace("\"", "'")).Append("\"}");
            }
            sb.Append("\n]}\n");
            File.WriteAllText(Path.Combine(dir, TL_RES + ".json.tmp"), sb.ToString()); File.Copy(Path.Combine(dir, TL_RES + ".json.tmp"), Path.Combine(dir, TL_RES + ".json"), true);
            File.WriteAllLines(Path.Combine(dir, "lahendaja_logi.txt"), tlLog.ToArray());
        }
        void TlL(string s) { tlLog.Add(s); Debug.Log("[K] lahendaja " + s); }

        /// robot: kõik UMMIK-otsad (suurim tasku enne), igaühele kuni 8 kandidaati odavaimast; ühendus jääb, kui ots viib edasi ja ükski ±20 m naaberots ei halvene
        /// plaan (üks või mitu lõiku) ehitatakse kohe: kaljulõige (ehitise müür + maa võrk + kõrguskaart + kaljusein) ja kivirada; tagastab tagasivõtu
        System.Action TlApply(List<TlFix> fs, string tag, List<GameObject> gos)
        {
            var hmU = new List<KeyValuePair<int, float>>(); var undoMesh = new List<KeyValuePair<MeshFilter, Mesh>>(); int q = 0;
            TlCuts(fs, 1999, tag, undoMesh, hmU, gos);
            foreach (var f in fs) { q++; var go = TlGO(f, fs, "tl_" + tag + "_" + q); if (go != null) gos.Add(go); }
            Physics.SyncTransforms();
            return () =>
            {
                for (int ui = undoMesh.Count - 1; ui >= 0; ui--) { var mf = undoMesh[ui].Key; var cur = mf.sharedMesh; mf.sharedMesh = undoMesh[ui].Value; var mc = mf.GetComponent<MeshCollider>(); if (mc != null && mc.sharedMesh == cur) mc.sharedMesh = undoMesh[ui].Value; }
                for (int ui = hmU.Count - 1; ui >= 0; ui--) M.Hm[hmU[ui].Key] = hmU[ui].Value; foreach (var g in gos) if (g != null) Destroy(g); gos.Clear();
            };
        }
        /// ilu 58f (disain tsükkel 3: A* tee ehitati, aga ots jäi sama taskuga UMMIKuks): raja kõnnikontroll Klotsu reegliga 0,25 m sammuga
        /// (taskust 0,5 m enne algust → kõik lõigud → 0,5 m üle lõpu) → esimene koht, kus samm > 0,45 m või Walk keelab (koos takistuse nimega)
        string TlTrace(List<TlFix> fs)
        {
            if (fs.Count == 0) return null; var pts = new List<Vector3>();
            System.Func<TlFix, Vector3> dir = f => { var d = f.b - f.a; d.y = 0; return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; };
            foreach (var f in fs) { int n = Mathf.Max(1, Mathf.CeilToInt(new Vector2(f.b.x - f.a.x, f.b.z - f.a.z).magnitude / .25f)); for (int i = 0; i <= n; i++) pts.Add(Vector3.Lerp(f.a, f.b, i / (float)n)); }
            float py = Ground(new Vector3(pts[0].x, pts[0].y + .5f, pts[0].z));
            for (int i = 1; i < pts.Count; i++)
            {
                var p = pts[i]; float gy = Ground(new Vector3(p.x, py + .5f, p.z)); var q = new Vector3(p.x, gy, p.z);
                if (Mathf.Abs(gy - py) > .45f) return "samm " + (gy - py).ToString("+0.00;-0.00", IC) + " kohas " + q.ToString("F1") + "";
                var w = WalkR(q, true); if (w != null) return "Walk: " + w + " kohas " + q.ToString("F1") + ""; py = gy;
            }
            return null;
        }
        /// ilu 58f (disain tsükkel 3: T11 trepp katki pärast T11o/T14a parandusi): trepi kõnnikontroll keskjoonel 0,3 m sammuga (Ground ± 0,45 + Walk) → null = korras
        string TlStair(Vector3[] w)
        {
            float py = w[0].y; var q0 = Ground(new Vector3(w[0].x, w[0].y + .5f, w[0].z)); if (Mathf.Abs(q0 - py) < .45f) py = q0;
            for (int i = 0; i + 1 < w.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(w[i], w[i + 1]) / .3f));
                for (int k = 1; k <= n; k++)
                {
                    var p = Vector3.Lerp(w[i], w[i + 1], k / (float)n); float gy = Ground(new Vector3(p.x, Mathf.Max(py, p.y) + .5f, p.z)); var q = new Vector3(p.x, gy, p.z);
                    if (Mathf.Abs(gy - py) > .45f) return "samm " + (gy - py).ToString("+0.00;-0.00", IC) + " kohas " + q.ToString("F1");
                    var r = WalkR(q, true); if (r != null) return "Walk: " + r + " kohas " + q.ToString("F1"); py = gy;
                }
            }
            return null;
        }
        /// trepid, mille keskjoon on paranduse lõikudest ≤ 8 m
        List<int> TlStairsNear(List<TlFix> fs)
        {
            var res = new List<int>();
            foreach (var kv in TrepiW())
            {
                bool near = false;
                foreach (var f in fs) { foreach (var p in kv.Value) { if (TlDist2(f.a, f.b, p) < 64f) { near = true; break; } } if (near) break; }
                if (near) res.Add(kv.Key);
            }
            return res;
        }
        static float TlDist2(Vector3 a, Vector3 b, Vector3 p) { var ab = new Vector2(b.x - a.x, b.z - a.z); var ap = new Vector2(p.x - a.x, p.z - a.z); float f = Mathf.Clamp01(Vector2.Dot(ap, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); return (ap - ab * f).sqrMagnitude + (p.y - Mathf.Lerp(a.y, b.y, f)) * (p.y - Mathf.Lerp(a.y, b.y, f)) * .25f; }
        static string TlDesc(List<TlFix> fs) { var sb = new System.Text.StringBuilder(); foreach (var f in fs) sb.Append(sb.Length > 0 ? " + " : "").Append(f.a.ToString("F1")).Append("→").Append(f.b.ToString("F1")).Append(f.lo ? " lõige" : "").Append(f.hw < 1f ? " KITSAS" : ""); return sb.ToString(); }

        /// robot: kõik UMMIK-otsad (suurim tasku enne): 1) A* kuni 30 m (3 katset, iga kord eelmine siht keelatud), 2) sirged kandidaadid; jääb, kui ots viib edasi ja ±20 m naaberotsad ei halvene.
        /// Kaks ringi (teisel ringil on esimese ühendused juba head alad).
        public IEnumerator Lahendaja(string dir, float maxMin, string one)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); float lastSave = 0; tlNew.Clear(); tlLog.Clear(); tlGood.Clear();
            var vp = transform.Find("vaateplatsid"); if (vp != null) Destroy(vp.gameObject); var vk = transform.Find("vaatekonsool"); if (vk != null) Destroy(vk.gameObject); yield return null; Physics.SyncTransforms(); // vaateplatsi rinnatised ei tohi teed sulgeda
            vbRaw = true; vbRec = true; vbPock.Clear(); vbEnd.Clear(); viib = null;
            var l0 = ViibEdasi(); vbRec = false; TlL("algus: " + l0[l0.Count - 1].Replace("[K] ", "") + ", parandusi failis " + tlFix.Count);
            var before = new Dictionary<string, string>(viib);
            vbBig = Env.Hide("tlsuurvork") ? null : new List<Vector3>();
            foreach (var kv in viib) { List<Vector3> pk; if (kv.Value.StartsWith("viib") && vbPock.TryGetValue(kv.Key, out pk)) { TlGoodAdd(pk); if (vbBig != null) vbBig.AddRange(pk); } }
            if (vbBig != null) { yield return null; var lb = ViibEdasi(new HashSet<string>()); TlGoodAdd(vbBig); foreach (var l in lb) if (l.Contains("suur võrk")) TlL(l.Replace("[K] viib ", "")); vbBig = null; } // ilu 58e: head alad = kogu käidav võrk
            var um = new List<string>(); foreach (var kv in viib) if (!kv.Value.StartsWith("viib") && (one == null || kv.Key == one)) um.Add(kv.Key);
            um.Sort((x, y) => { List<Vector3> px, py; vbPock.TryGetValue(x, out px); vbPock.TryGetValue(y, out py); return (py != null ? py.Count : 0).CompareTo(px != null ? px.Count : 0); });
            int okN = 0; var jaab = new List<string>(); var why0 = new Dictionary<string, string>(); bool tOut = false;
            for (int pass = 0; pass < 2 && !tOut; pass++)
            {
                var todo = pass == 0 ? um : new List<string>(jaab); if (pass == 1) { if (todo.Count == 0) break; jaab.Clear(); TlL("2. ring: " + todo.Count + " otsa"); }
                foreach (var nm in todo)
                {
                    if (sw.Elapsed.TotalMinutes > maxMin) { TlL("ajapiir " + maxMin + " min – " + nm + " ja edasi jäid tegemata"); tOut = true; jaab.Add(nm); continue; }
                    int self; if (!int.TryParse(nm.Substring(1, nm.IndexOf(' ') - 1), out self)) continue;
                    List<Vector3> pock; if (!vbPock.TryGetValue(nm, out pock) || pock.Count == 0) { Vector3[] eu0; pock = new List<Vector3>(); if (vbEnd.TryGetValue(nm, out eu0)) pock.Add(eu0[0] + eu0[1] * .4f); }
                    Vector3[] eu; if (!vbEnd.TryGetValue(nm, out eu)) continue; var E = eu[0];
                    var plans = new List<KeyValuePair<string, List<TlFix>>>(); var banned = new HashSet<long>(); string aWhy = null;
                    var why = new Dictionary<string, int>(); bool straightDone = false; string ok = null; int tried = 0;
                    for (int at = 0; at < 3 + 8 && ok == null; at++)
                    {
                        List<TlFix> plan = null; string lab;
                        if (at < 3) { string aw; plan = TlAstar(nm, self, pock, E, eu[1], banned, out aw, pass == 0 || Env.Hide("tl45") ? 30f : 45f); lab = "A*" + (at + 1) + " (" + aw + ")"; if (plan == null) { aWhy = aw; TlL(nm + " " + lab); at = 2; yield return null; continue; } }
                        else
                        {
                            if (!straightDone) { straightDone = true; foreach (var c in TlCands(nm, self, pock, why)) plans.Add(new KeyValuePair<string, List<TlFix>>("sirge hind " + c.cost.ToString("0", IC), new List<TlFix> { new TlFix { ots = nm, a = c.a, b = c.b, hw = c.hw, lo = c.lo } })); }
                            int pi = at - 3; if (pi >= plans.Count) break; plan = plans[pi].Value; lab = plans[pi].Key;
                        }
                        if (plan.Count == 0) { TlL(nm + " " + lab + ": ainult kõnnitee (A* kõnd ≠ ViibEdasi) – siht keelatud, uus katse"); continue; } tried++;
                        var stN = Env.Hide("tltrepikontroll") ? new List<int>() : TlStairsNear(plan); var stB = new Dictionary<int, string>(); var WW = TrepiW(); foreach (int k in stN) stB[k] = TlStair(WW[k]);
                        var gos = new List<GameObject>(); var undo = TlApply(plan, nm.Replace(' ', '_') + "_" + tried, gos); yield return null;
                        ViibEdasi(new HashSet<string> { nm }); string r = viib[nm];
                        if (!r.StartsWith("viib")) { string tr = TlTrace(plan); TlL(nm + " " + lab + ": " + TlDesc(plan) + " – ei aidanud: " + r + " | rada: " + (tr ?? "rada käidav otsast lõpuni")); undo(); yield return null; Physics.SyncTransforms(); continue; }
                        string stBad = null; foreach (int k in stN) { if (stB[k] != null) continue; var sr = TlStair(WW[k]); if (sr != null) { stBad = "T" + k + " trepp katki: " + sr; break; } } // ilu 58f: trepi regressioon
                        if (stBad != null) { TlL(nm + " " + lab + ": " + TlDesc(plan) + " – regressioon, " + stBad + " → tagasi"); undo(); yield return null; Physics.SyncTransforms(); continue; }
                        var mid = Vector3.zero; foreach (var f in plan) mid += (f.a + f.b) * .5f; mid /= plan.Count;
                        var near = new HashSet<string>(); foreach (var e in vbEnd) if (e.Key != nm && before.ContainsKey(e.Key) && before[e.Key].StartsWith("viib") && Vector3.Distance(e.Value[0], mid) < 25f) near.Add(e.Key);
                        string bad = null; if (near.Count > 0) { ViibEdasi(near); foreach (var e in near) if (!viib[e].StartsWith("viib")) bad = e + ": " + viib[e]; }
                        if (bad != null) { TlL(nm + " " + lab + ": regressioon – " + bad + " → tagasi"); undo(); yield return null; Physics.SyncTransforms(); foreach (var e in near) viib[e] = before[e]; continue; }
                        var sbw = new System.Text.StringBuilder();
                        foreach (var f in plan) { f.why = (f.why ?? "") + TlBuild(f, plan, new List<Vector3>(), new List<int>(), new List<Vector2>(), new List<Vector3>()) + (f.lo ? ", kaljulõige" : "") + " | " + lab; tlFix.Add(f); tlNew.Add(f); sbw.Append(sbw.Length > 0 ? " + " : "").Append(f.why); }
                        ok = sbw.ToString(); before[nm] = r; foreach (var e in near) before[e] = viib[e]; TlGoodAdd(pock);
                    }
                    if (ok != null) { okN++; TlL(nm + ": ÜHENDATUD (" + ok + ") – " + before[nm]); if (ok.Contains("KITSAS")) TlL(nm + ": KITSAS – laius < 2,2 m (O-245), muud teed ei leitud"); }
                    else
                    {
                        var sb = new System.Text.StringBuilder(); var wl = new List<KeyValuePair<string, int>>(why); wl.Sort((x, y) => y.Value.CompareTo(x.Value)); for (int i = 0; i < wl.Count && i < 5; i++) sb.Append(i > 0 ? ", " : "").Append(wl[i].Key).Append(" ×").Append(wl[i].Value);
                        why0[nm] = (aWhy != null ? aWhy + "; " : "") + (tried > 0 ? tried + " plaani ei viinud edasi" : "plaani ei leitud") + " (sirged: " + sb + ")"; jaab.Add(nm);
                        if (pass == 1 || tOut) TlL("vaateplats JÄÄB: " + nm + " põhjus " + why0[nm]); else TlL(nm + ": 1. ringis ei õnnestunud – " + why0[nm]);
                    }
                    if (dir != null && sw.Elapsed.TotalMinutes - lastSave > 30f) { lastSave = (float)sw.Elapsed.TotalMinutes; TlSave(dir); TlL("vahesalvestus " + lastSave.ToString("0", IC) + " min"); }
                    yield return null;
                }
            }
            vbRaw = false; vbRec = false; viib = null; var l1 = ViibEdasi(); vbRaw = true; viib = null; var lr = ViibEdasi(); vbRaw = false;
            TlL("LÕPP " + sw.Elapsed.TotalMinutes.ToString("0.0", IC) + " min: uusi ühendusi " + okN + "/" + um.Count + ", kokku failis " + tlFix.Count + " | ilma vaateplatsideta " + lr[lr.Count - 1].Replace("[K] ", "") + " | vaateplatsidega " + l1[l1.Count - 1].Replace("[K] ", ""));
            if (jaab.Count > 0) TlL("vaateplats JÄÄB kokku " + jaab.Count + ": " + string.Join(", ", jaab));
            if (dir != null) TlSave(dir);
        }
    }
}
