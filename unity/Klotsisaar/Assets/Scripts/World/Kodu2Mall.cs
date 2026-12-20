// ilu 59 (O-258, Ott 23.11 23:27 „Ühtne trepimall kõigile“; kirjeldus project-files klotsisaar/unity/trepimall.md): proov -kluba trepimall.
// Iga trepi (trepid.json keskjoon) jaoks üks puhas kivitrepp:
//  1) puhastus: vana trepi plokid (trepid_th ± 2 m, trepid_laternad ± 1,25 m) trepijoonest −0,5…+3 m ära (lõige LabiVols kaudu, küpsetatakse lk_kupsetus-sse);
//     käsipuud, aarisaed, trepisein/-alus, trepiotsad, otsakalju, kaljulai, lahendaja parandused ja vaateplatsid jäävad tegemata;
//  2) kalju/maa trepi kohal ± 1,6 m, 4 m kõrguseni ära (T28–T34 ka kaljuruumid, O-253) + kaljusein lõike servas; otstes made-ala ± 2,1 m, 3,2 m ette, taevani lahti;
//  3) astmed 2,2 m laiad, tõus ~0,17 m, kõik ühtlased, iga murdepunkt = vahemade 2,4 × 2,4 m, > 12 astet → keskel vahemade 1,2 m;
//  4) otstes made 2,2 m (tänavakivi), tasa trepi otsaga; maja ees lühem;
//  5) külgedel kivisein: langus > 0,45 m → rinnatis 0,85 m kattekiviga, muidu madal äärekivi; puitu ei ole;
//  6) kaldtee (Klotsu kõnnipind) = uus trepijoon (vanad rambid ära), et Klotsu ei hõljuks;
//  7) kose vahukihid ja udu trepi kohal ära.
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Kodu2
    {
        static bool Mall { get { return Env.On("trepimall"); } }
        const float MALL_HW = 1.1f, MALL_RISE = .17f, MALL_PAD = 1.2f, MALL_LAND = 2.2f;
        List<LkVol> mallV;

        LkVol MallVol(Vector3 a, Vector3 b, float khw, float kh, float fl, string[] cut, bool sein, float e0, float e1, int id)
        {
            var v = new LkVol { a = a, b = b, lin = false, cut = cut, first = true, last = true, t = id, fl = fl, sein = sein, maa = sein, khw = khw, kh = kh };
            var d = v.b - v.a; v.L = new Vector2(d.x, d.z).magnitude; v.u = new Vector3(d.x, 0, d.z) / Mathf.Max(.01f, v.L); v.s = new Vector3(-v.u.z, 0, v.u.x); v.sl = d.y / Mathf.Max(.01f, v.L); v.e0 = e0; v.e1 = e1;
            var nc = new Vector3(-v.sl * v.u.x, 1, -v.sl * v.u.z); float c0 = v.a.y - v.sl * Vector3.Dot(v.u, v.a);
            v.n = new[] { v.s, -v.s, v.u, -v.u, nc, -nc };
            v.c = new[] { Vector3.Dot(v.s, v.a) + khw, -Vector3.Dot(v.s, v.a) + khw, Vector3.Dot(v.u, v.a) + v.L + v.e1, -Vector3.Dot(v.u, v.a) + v.e0, c0 + kh, -(c0 - v.fl) };
            var A = v.a - v.u * v.e0; var B = v.b + v.u * v.e1; v.bb = new Bounds(A, Vector3.zero);
            foreach (var q in new[] { A + v.s * khw, A - v.s * khw, B + v.s * khw, B - v.s * khw }) { v.bb.Encapsulate(new Vector3(q.x, Mathf.Min(A.y, B.y) - Mathf.Max(0, v.fl) - .3f, q.z)); v.bb.Encapsulate(new Vector3(q.x, Mathf.Max(A.y, B.y) + kh + .3f, q.z)); }
            return v;
        }
        static Vector3 MallOut(Vector3[] w, int end) { var E = end == 0 ? w[0] : w[w.Length - 1]; var P = end == 0 ? w[1] : w[w.Length - 2]; var u = E - P; u.y = 0; return u.sqrMagnitude > 1e-4f ? u.normalized : Vector3.forward; }
        /// lõiked (LabiVols lõppu, küpsetatakse): puhastus, kalju trepi kohal, made-ala otstes
        List<LkVol> MallVols()
        {
            if (mallV != null) return mallV; mallV = new List<LkVol>(); int id = 2500;
            foreach (var kv in TrepiW())
            {
                var w = kv.Value; if (w.Length < 2) continue; bool kr = kv.Key >= 28 && kv.Key <= 34; var rock = kr ? new[] { "maa", "muur", "kaljuruumid" } : new[] { "maa", "muur" };
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var a = w[i]; var b = w[i + 1]; if (new Vector2(b.x - a.x, b.z - a.z).magnitude < .05f) continue; float e0 = i == 0 ? 2.5f : .6f, e1 = i + 2 == w.Length ? 2.5f : .6f;
                    mallV.Add(MallVol(a, b, 2f, 3f, .5f, new[] { "trepid_th" }, false, e0, e1, id++));
                    mallV.Add(MallVol(a, b, 1.25f, 3f, .5f, new[] { "trepid_laternad" }, false, e0, e1, id++));
                    if (!Env.Hide("mallkalju")) mallV.Add(MallVol(a, b, 1.6f, 4f, .05f, rock, true, .6f, .6f, id++));
                }
                if (!Env.Hide("mallkalju")) for (int end = 0; end < 2; end++) { var E = end == 0 ? w[0] : w[w.Length - 1]; var u = MallOut(w, end); mallV.Add(MallVol(E, E + u * (MALL_LAND + 1f), MALL_HW + 1f, 30f, -.05f, rock, true, .05f, .05f, id++)); }
            }
            return mallV;
        }
        /// kõrguskaart alla trepi ja madeala kohal (MaaRada lõpus)
        int MallMaa()
        {
            int n = 0;
            foreach (var kv in TrepiW())
            {
                var w = kv.Value; if (w.Length < 2) continue; n += MaaRadaSeg(w, 1.6f, null);
                for (int end = 0; end < 2; end++) { var E = end == 0 ? w[0] : w[w.Length - 1]; n += MaaRadaSeg(new[] { E, E + MallOut(w, end) * (MALL_LAND + 1f) }, MALL_HW + 1f, null); }
            }
            return n;
        }
        /// maapind punkti all: kõrguskaart või esimene põrkekeha allpool (trepimall ise veel puudub)
        float MallGround(Vector3 p, float top)
        {
            float h = M.GroundY(p); RaycastHit hit;
            if (Physics.Raycast(new Vector3(p.x, top - .05f, p.z), Vector3.down, out hit, 40f, NoTerrain, QueryTriggerInteraction.Ignore) && hit.point.y > h) h = hit.point.y;
            return h;
        }
        /// ehituskast (nelinurk + kõrgus), täide maani kui vahe ≤ 2,5 m, muidu 0,5 m plaat (all võib olla käik)
        void MallSlab(Vector3[] c, float top, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            float g = float.MaxValue; foreach (var q in c) g = Mathf.Min(g, MallGround(q, top)); var m = (c[0] + c[1] + c[2] + c[3]) * .25f; g = Mathf.Min(g, MallGround(m, top));
            float th = top - g > 2.5f ? .5f : Mathf.Clamp(top - g + .3f, .3f, 3f);
            Block(c, new[] { top, top, top, top }, th, v, t, uv, nr);
        }
        readonly List<Vector3> mallRamp = new List<Vector3>(); readonly List<int> mallRampS = new List<int>();
        void MallRampQ(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int si) { mallRamp.Add(p0); mallRamp.Add(p1); mallRamp.Add(p2); mallRampS.Add(si); mallRamp.Add(p0); mallRamp.Add(p2); mallRamp.Add(p3); mallRampS.Add(si); }
        /// külgsein lõigul x0..x1 (raja suund u, külg sg): langus > 0,45 m → rinnatis + kattekivi, muidu äärekivi; yl(x) = joone kõrgus
        int MallSide(Vector3 A, Vector3 u, Vector3 s, float x0, float x1, System.Func<float, float> yl, float over, int sg, List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> nr)
        {
            int n = 0; int ms = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 1f));
            for (int k = 0; k < ms; k++)
            {
                float xa = x0 + (x1 - x0) * k / ms, xb = x0 + (x1 - x0) * (k + 1) / ms; var pa = A + u * xa; var pb = A + u * xb; float ya = yl(xa), yb = yl(xb);
                var mo = (pa + pb) * .5f + s * sg * (MALL_HW + .6f); float gm = MallGround(mo, Mathf.Max(ya, yb) + .3f); bool drop = (ya + yb) * .5f - gm > .45f;
                float h = (drop ? .85f : .12f) + over; float i0 = sg > 0 ? MALL_HW : -MALL_HW - .25f, i1 = sg > 0 ? MALL_HW + .25f : -MALL_HW;
                float gl = Mathf.Min(MallGround(pa + s * sg * (MALL_HW + .12f), ya + h), MallGround(pb + s * sg * (MALL_HW + .12f), yb + h)); float th = Mathf.Clamp(Mathf.Max(ya, yb) + h - gl + .3f, h + .4f, 8f);
                Block(new[] { pa + s * i0, pa + s * i1, pb + s * i1, pb + s * i0 }, new[] { ya + h, ya + h, yb + h, yb + h }, th, v, t, uv, nr); n++;
                if (drop) Block(new[] { pa + s * (i0 - .05f), pa + s * (i1 + .05f), pb + s * (i1 + .05f), pb + s * (i0 - .05f) }, new[] { ya + h + .12f, ya + h + .12f, yb + h + .12f, yb + h + .12f }, .12f, v, t, uv, nr);
            }
            return n;
        }
        /// kõik trepid malli järgi: „trepimall“ (trepikivi: astmed, vahemademed, seinad) + „trepimall_made“ (tänavakivi: otste mademed); Klotsu kaldteed uueks
        void TrepiMall()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); mallRamp.Clear(); mallRampS.Clear();
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var nr = new List<Vector3>();
            var mv = new List<Vector3>(); var mt = new List<int>(); var muv = new List<Vector2>(); var mnr = new List<Vector3>();
            int nSt = 0, nSteps = 0, nMid = 0, nPad = 0, nWall = 0, nLand = 0; var sb = new System.Text.StringBuilder();
            foreach (var kv in TrepiW())
            {
                var w = kv.Value; if (w.Length < 2) continue; nSt++; int si = kv.Key; int stS = 0;
                for (int i = 1; i + 1 < w.Length; i++)
                {   // murdepunkt = vahemade 2,4 × 2,4 (väljuva suuna järgi); sein külgedel, kust trepp ei tule ega lähe
                    var d0 = w[i] - w[i - 1]; d0.y = 0; d0.Normalize(); var d1 = w[i + 1] - w[i]; d1.y = 0; d1.Normalize(); var bs = new Vector3(-d1.z, 0, d1.x);
                    var P = w[i]; var c = new[] { P - d1 * MALL_PAD - bs * MALL_PAD, P - d1 * MALL_PAD + bs * MALL_PAD, P + d1 * MALL_PAD + bs * MALL_PAD, P + d1 * MALL_PAD - bs * MALL_PAD };
                    MallSlab(c, P.y, v, t, uv, nr); MallRampQ(new Vector3(c[0].x, P.y, c[0].z), new Vector3(c[1].x, P.y, c[1].z), new Vector3(c[2].x, P.y, c[2].z), new Vector3(c[3].x, P.y, c[3].z), si); nPad++;
                    foreach (var sd in new[] { bs, -bs, d1, -d1 })
                    {
                        if (Vector3.Dot(sd, d1) > .5f || Vector3.Dot(sd, -d0) > .5f) continue; var ax = new Vector3(-sd.z, 0, sd.x);
                        nWall += MallSide(P - ax * MALL_PAD + sd * (MALL_PAD - MALL_HW), ax, sd, 0, 2 * MALL_PAD, x => P.y, 0f, 1, v, t, uv, nr);
                    }
                }
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var a = w[i]; var b = w[i + 1]; var d = b - a; float L = new Vector2(d.x, d.z).magnitude; if (L < .05f) continue; var u = new Vector3(d.x, 0, d.z) / L; var s = new Vector3(-u.z, 0, u.x);
                    float x0 = i > 0 ? MALL_PAD : 0f, x1 = L - (i + 2 < w.Length ? MALL_PAD : 0f); if (x1 - x0 < .25f) continue; float dy = b.y - a.y, Lr = x1 - x0;
                    // astmed: n tõusu, n−1 astet; > 12 → keskmine aste = vahemade 1,2 m
                    var runs = new List<KeyValuePair<float, float>>(); // (pikkus, pealis)
                    int n = Mathf.Abs(dy) < .1f ? 0 : Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(dy) / MALL_RISE));
                    if (n == 0) runs.Add(new KeyValuePair<float, float>(Lr, Mathf.Max(a.y, b.y)));
                    else if (n == 1) { runs.Add(new KeyValuePair<float, float>(Lr * .5f, a.y)); runs.Add(new KeyValuePair<float, float>(Lr * .5f, b.y)); }
                    else
                    {
                        int mid = n > 12 && !Env.Hide("mallvahemade") && Lr - 1.2f >= (n - 2) * .22f ? n / 2 : -1; float g = mid > 0 ? (Lr - 1.2f) / (n - 2) : Lr / (n - 1); if (mid > 0) nMid++;
                        for (int k = 1; k < n; k++) runs.Add(new KeyValuePair<float, float>(k == mid ? 1.2f : g, a.y + dy * k / n));
                        nSteps += n; stS += n;
                    }
                    float xc = x0; var A = a; var tops = new List<Vector2>(); // (x, pealis) kaldtee jaoks
                    foreach (var r in runs)
                    {
                        var c0 = A + u * xc; var c1 = A + u * (xc + r.Key + .02f);
                        MallSlab(new[] { c0 - s * MALL_HW, c0 + s * MALL_HW, c1 + s * MALL_HW, c1 - s * MALL_HW }, r.Value, v, t, uv, nr); tops.Add(new Vector2(xc, r.Value)); tops.Add(new Vector2(xc + r.Key, r.Value)); xc += r.Key;
                    }
                    // kaldtee: astmetel joon esimese astme algusest viimase lõpuni (ninade joon), tasastel pind
                    if (n >= 2) { float yA = a.y + dy * .5f / n, yB = b.y - dy * .5f / n; var p0 = A + u * x0; var p1 = A + u * x1; MallRampQ(new Vector3((p0 - s * MALL_HW).x, yA, (p0 - s * MALL_HW).z), new Vector3((p0 + s * MALL_HW).x, yA, (p0 + s * MALL_HW).z), new Vector3((p1 + s * MALL_HW).x, yB, (p1 + s * MALL_HW).z), new Vector3((p1 - s * MALL_HW).x, yB, (p1 - s * MALL_HW).z), si); }
                    else for (int q = 0; q + 1 < tops.Count; q += 2) { var p0 = A + u * tops[q].x; var p1 = A + u * tops[q + 1].x; float y = tops[q].y; MallRampQ(new Vector3((p0 - s * MALL_HW).x, y, (p0 - s * MALL_HW).z), new Vector3((p0 + s * MALL_HW).x, y, (p0 + s * MALL_HW).z), new Vector3((p1 + s * MALL_HW).x, y, (p1 + s * MALL_HW).z), new Vector3((p1 - s * MALL_HW).x, y, (p1 - s * MALL_HW).z), si); }
                    float over = n >= 2 ? MALL_RISE : 0f; System.Func<float, float> yl = x => n >= 2 ? Mathf.Lerp(a.y, b.y, Mathf.Clamp01((x - x0) / Lr)) : (x - x0 < Lr * .5f || n == 0 ? (n == 0 ? Mathf.Max(a.y, b.y) : a.y) : b.y);
                    for (int sg = -1; sg <= 1; sg += 2) nWall += MallSide(A, u, s, x0, x1, yl, over, sg, v, t, uv, nr);
                }
                for (int end = 0; end < 2; end++)
                {   // otsa made (tänavakivi) 2,2 m ette, maja ees lühem
                    var E = end == 0 ? w[0] : w[w.Length - 1]; var u = MallOut(w, end); var s = new Vector3(-u.z, 0, u.x); float Ll = MALL_LAND;
                    for (float x = .6f; x <= MALL_LAND + .01f; x += .4f) { var q = E + u * x; bool hit = false; foreach (var hc in Physics.OverlapCapsule(new Vector3(q.x, E.y + .5f, q.z), new Vector3(q.x, E.y + 1.8f, q.z), .4f, NoTerrain, QueryTriggerInteraction.Ignore)) if (hc.name.StartsWith("linn") || hc.name.StartsWith("kindlus")) hit = true; if (hit) { Ll = Mathf.Max(.6f, x - .4f); break; } }
                    var c0 = E - u * .02f; var c1 = E + u * Ll; var cs = new[] { c0 - s * MALL_HW, c0 + s * MALL_HW, c1 + s * MALL_HW, c1 - s * MALL_HW };
                    MallSlab(cs, E.y, mv, mt, muv, mnr); MallRampQ(new Vector3(cs[0].x, E.y, cs[0].z), new Vector3(cs[1].x, E.y, cs[1].z), new Vector3(cs[2].x, E.y, cs[2].z), new Vector3(cs[3].x, E.y, cs[3].z), si); nLand++;
                    for (int sg = -1; sg <= 1; sg += 2) { var mo = E + u * (Ll * .5f) + s * sg * (MALL_HW + .6f); if (E.y - MallGround(mo, E.y + .3f) > .45f) nWall += MallSide(E, u, s, 0, Ll, x => E.y, 0f, sg, v, t, uv, nr); }
                    var mf = E + u * (Ll + .6f); if (E.y - MallGround(mf, E.y + .3f) > .45f) { var B0 = E + u * Ll - s * MALL_HW; nWall += MallSide(B0, s, -u, 0, 2 * MALL_HW, x => E.y, 0f, 1, v, t, uv, nr); }
                }
                sb.Append(" T").Append(si).Append(' ').Append(stS);
            }
            var stone = new BkMesh { v = v.ToArray(), n = nr.ToArray(), uv = uv.ToArray(), t = t.ToArray(), log = new string[0] }; StoneGO("trepimall", stone);
            var made = new BkMesh { v = mv.ToArray(), n = mnr.ToArray(), uv = muv.ToArray(), t = mt.ToArray(), log = new string[0] }; StoneGO("trepimall_made", made);
            var mg = transform.Find("trepimall_made"); if (mg != null && cobble != null) mg.GetComponent<MeshRenderer>().sharedMaterial = cobble;
            if (!Env.Hide("mallramp"))
            {   // Klotsu kaldteed: vanad (rambid.json) ära, uued = malli astmete ninajoon + mademed
                var tw = TrepiW(); var oT = new List<Vector3>(rampT); var oS = new List<int>(rampS); var nT = new List<Vector3>(); var nS = new List<int>(); int keep = 0;
                for (int k = 0; k < oS.Count; k++) if (!tw.ContainsKey(oS[k])) { nT.Add(oT[3 * k]); nT.Add(oT[3 * k + 1]); nT.Add(oT[3 * k + 2]); nS.Add(oS[k]); keep++; }
                for (int k = 0; k < mallRampS.Count; k++) { nT.Add(mallRamp[3 * k]); nT.Add(mallRamp[3 * k + 1]); nT.Add(mallRamp[3 * k + 2]); nS.Add(mallRampS[k]); }
                rampT.Clear(); rampS.Clear(); rampG.Clear(); Debug.Log("[K] trepimall: vanu trepikaldteid ära " + (oS.Count - keep) + ", teisi (loss jm) alles " + keep);
                for (int k = 0; k < nS.Count; k++)
                {
                    Vector3 a = nT[3 * k], b = nT[3 * k + 1], c = nT[3 * k + 2]; int kk = rampT.Count / 3; rampT.Add(a); rampT.Add(b); rampT.Add(c); rampS.Add(nS[k]);
                    int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / 2), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / 2), z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / 2), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / 2);
                    for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { List<int> l; long key = RKey(x, z); if (!rampG.TryGetValue(key, out l)) rampG[key] = l = new List<int>(); l.Add(kk); }
                }
                rampOn = rampT.Count > 0;
            }
            Debug.Log("[K] trepimall (O-258): " + nSt + " treppi, astmeid " + nSteps + ", vahemademeid (murdekohad) " + nPad + " + keskel " + nMid + ", otsamademeid " + nLand + ", seinu " + nWall + ", kaldtee kolmnurki " + mallRampS.Count + " (" + sw.ElapsedMilliseconds + " ms) |" + sb);
        }
        /// kose vahukihid ja udu trepi kohal (± 1,6 m, −3…+4 m) ära – laadimise lõpus (kosk tehakse hiljem)
        void MallKoskUdu()
        {
            if (Env.Hide("mallkosk")) return; var vols = new List<LkVol>(); int id = 2900;
            foreach (var kv in TrepiW()) { var w = kv.Value; for (int i = 0; i + 1 < w.Length; i++) if (new Vector2(w[i + 1].x - w[i].x, w[i + 1].z - w[i].z).magnitude >= .05f) vols.Add(MallVol(w[i], w[i + 1], 1.6f, 4f, 3f, new[] { "kosk_kiht", "kosk_vaht", "udu" }, false, .6f, .6f, id++)); }
            lkUndo.Clear(); LabiLoige(gameObject, vols); lkUndo.Clear(); int nOff = 0;
            foreach (Transform ch in transform)
            {   // udu-/pritsmeosakesed (mitte võrk) trepi kohal välja
                if (ch.name != "udu" && ch.name != "pritsmed") continue; var q = ch.position;
                foreach (var kv in TrepiW()) { var w = kv.Value; bool near = false; for (int i = 0; i + 1 < w.Length && !near; i++) { var ab = w[i + 1] - w[i]; float tt = Mathf.Clamp01(Vector3.Dot(q - w[i], ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); var c = w[i] + ab * tt; near = new Vector2(q.x - c.x, q.z - c.z).magnitude < 3f && q.y > c.y - 4f && q.y < c.y + 5f; } if (near) { ch.gameObject.SetActive(false); nOff++; break; } }
            }
            Debug.Log("[K] trepimall: kosk/udu trepi kohal lõigatud, osakesi välja " + nOff);
        }
    }
}
