// Kuressaare loo abi (O-288): ukse kohad, vabad kohad, sildid ja teeotsija (A* 2 m ruudustikul, eelistab tänavaid; arvutab jupikaupa, et kaader ei seisaks)
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public partial class Kures
    {
        /// lähim koht, kus r raadiuses on vaba (inimese jaoks; mitte autoteel)
        public Vector3 Vaba(Vector2 c, float r = 1.2f, bool teel = false)
        {
            for (float d = 0; d < 70; d += 1.2f) for (int a = 0; a < (d == 0 ? 1 : 18); a++)
                {
                    var q = c + new Vector2(Mathf.Cos(a * .349f), Mathf.Sin(a * .349f)) * d; var p = new Vector3(q.x, 0, q.y); bool ok = Walk(p);
                    for (int k = 0; k < 8 && ok; k++) ok = Walk(p + new Vector3(Mathf.Cos(k * .785f), 0, Mathf.Sin(k * .785f)) * r);
                    if (ok && !teel && AutoTeel(q)) ok = false; if (ok) { p.y = Ground(p); return p; }
                }
            return FindFree(c);
        }
        /// punkt sõidutee asfaldil (tegelane seal ei seisa)
        /// ükskõik mis tee või jalgrada (kiik, mänguväljak, veski ei seisa rajal)
        bool MisTahesTeel(Vector2 q, float varu) { foreach (var t in Teed) for (int i = 0; i + 1 < t.p.Length; i++) if (SegDist(q, t.p[i], t.p[i + 1]) < t.w * .5f + varu) return true; return false; }
        public bool AutoTeel(Vector2 q)
        {
            foreach (var t in Teed)
            {
                if (t.pind != null && t.pind != "asphalt") continue; if (t.liik == "footway" || t.liik == "path" || t.liik == "pedestrian" || t.liik == "cycleway") continue;
                for (int i = 0; i + 1 < t.p.Length; i++) if (SegDist(q, t.p[i], t.p[i + 1]) < t.w * .5f + .3f) return true;
            }
            return false;
        }
        /// maja ukse koht: p = ukse ees maas, n = majast väljapoole
        public bool UksKoht(long id, out Vector3 p, out Vector3 n)
        {
            p = n = Vector3.zero; foreach (var h in Hooned) if (h.id == id)
                {
                    int i = Mathf.Clamp(h.uks, 0, h.p.Length - 1); var a = h.p[i]; var b = h.p[(i + 1) % h.p.Length]; var m = (a + b) * .5f; var d = (b - a).normalized; var nn = new Vector2(d.y, -d.x); if (InPoly(h.p, m.x + nn.x, m.y + nn.y)) nn = -nn;
                    n = new Vector3(nn.x, 0, nn.y); var q = m + nn * 2.5f; p = new Vector3(q.x, 0, q.y); p.y = Ground(p); return true;
                }
            return false;
        }
        /// linnuse kirdevärava ees, d m väravast väljapoole
        public Vector2 LinnuseVarav(float d) { var c = LP(LS - 26.45f, 0, 0) - LW * d; return new Vector2(c.x, c.z); }
        public Vector3 LinnuseVaravaSuund() { return -LW; }
        /// vallikraavi kallas: kuiv koht, mille ees on vähemalt 6 m vett; n = vee poole
        public bool OnVesi(Vector3 p) { return Hb(p.x, p.z) < .05f; }
        public Vector3 VeeServ(Vector3 c, out Vector3 n)
        {
            for (float d = 10; d < 260; d += 3) for (int a = 0; a < 36; a++)
                {
                    var p = new Vector3(c.x + Mathf.Cos(a * .1745f) * d, 0, c.z + Mathf.Sin(a * .1745f) * d); if (!Walk(p)) continue;
                    for (int q = 0; q < 16; q++) { var u = new Vector3(Mathf.Cos(q * .3927f), 0, Mathf.Sin(q * .3927f)); if (!OnVesi(p + u * 2.6f) || !OnVesi(p + u * 4) || !OnVesi(p + u * 6) || !OnVesi(p + u * 9) || Cls(p.x + u.x * 6, p.z + u.z * 6) != VESI || !Walk(p - u * 2) || !Walk(p - u * 5) || !Walk(p - u * 8)) continue; var w = Vector3.Cross(Vector3.up, u); if (!OnVesi(p + u * 4 + w * 3) || !OnVesi(p + u * 4 - w * 3)) continue; n = u; p.y = Ground(p); return p; }
                }
            n = Vector3.forward; return Vaba(new Vector2(c.x, c.z), 2);
        }
        bool LiivKate(Vector3 p) { foreach (var o in new[] { new Vector2(0, 0), new Vector2(5, 0), new Vector2(-5, 0), new Vector2(0, 5), new Vector2(0, -5) }) { int i = Mathf.Clamp(Mathf.RoundToInt((p.x + o.x - X0) / GS), 0, GW), j = Mathf.Clamp(Mathf.RoundToInt((p.z + o.y - Z0) / GS), 0, GH), k = Gi(i, j); if (lay[k] != 3) return false; } return true; }
        /// rand: liiv (või muru) mere ääres, n = mere poole
        public Vector3 Rand(Vector2 c, out Vector3 n)
        {
            for (int ring = 0; ring < 3; ring++) for (float d = 30; d < 900; d += 8) for (int a = 0; a < 48; a++)
                    {
                        var p = new Vector3(c.x + Mathf.Cos(a * .1309f) * d, 0, c.y + Mathf.Sin(a * .1309f) * d); if (!Walk(p) || ring == 0 && Cls(p.x, p.z) != LIIV || ring < 2 && !LiivKate(p)) continue;
                        for (int q = 0; q < 16; q++) { var u = new Vector3(Mathf.Cos(q * .3927f), 0, Mathf.Sin(q * .3927f)); if (!OnVesi(p + u * 7) || !OnVesi(p + u * 12) || Cls(p.x + u.x * 12, p.z + u.z * 12) != MERI || !Walk(p + u * 2) || !Walk(p - u * 3) || !Walk(p - u * 6)) continue; var w = Vector3.Cross(Vector3.up, u); if (!Walk(p + w * 3) || !Walk(p - w * 3)) continue; n = u; p.y = Ground(p); return p; }
                    }
            n = Vector3.forward; return Vaba(c, 2);
        }
        /// paaditee vees: kaugeim punkt kuni L meetrit, 3 m ruudustik, 3 m varu kaldast, silutud
        public List<Vector3> VeeTee(Vector3 a, float L)
        {
            const float C = 3; System.Func<Vector2Int, Vector3> P = q => a + new Vector3(q.x * C, 0, q.y * C); System.Func<Vector2Int, bool> ok = q => { var p = P(q); for (int i = 0; i < 8; i++) if (!OnVesi(p + new Vector3(Mathf.Cos(i * .785f), 0, Mathf.Sin(i * .785f)) * 2.8f)) return false; return OnVesi(p); };
            var eel = new Dictionary<Vector2Int, Vector2Int>(); var kaug = new Dictionary<Vector2Int, int>(); var jrk = new Queue<Vector2Int>(); var o = Vector2Int.zero; eel[o] = o; kaug[o] = 0; jrk.Enqueue(o); var viim = o; var N = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right, new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };
            while (jrk.Count > 0 && eel.Count < 6000) { var q = jrk.Dequeue(); if (kaug[q] * C > L) break; viim = q; foreach (var d in N) { var w = q + d; if (eel.ContainsKey(w) || !ok(w)) continue; eel[w] = q; kaug[w] = kaug[q] + 1; jrk.Enqueue(w); } }
            var r = new List<Vector3>(); for (var q = viim; q != o; q = eel[q]) r.Add(P(q)); r.Add(a); r.Reverse(); for (int i = 0; i < r.Count; i++) r[i] = new Vector3(r[i].x, 0, r[i].z); for (int k = 0; k < 6; k++) for (int i = 1; i + 1 < r.Count; i++) r[i] = (r[i - 1] + r[i] * 2 + r[i + 1]) * .25f; return r;
        }
        /// suur lage plats (tuuleveski): muru või niit, r meetrit puude, teede ja majadeta
        public Vector3 Lage(Vector2 c, float r)
        {
            for (float d = 0; d < 420; d += 7) for (int a = 0; a < (d == 0 ? 1 : 24); a++)
                {
                    var q = c + new Vector2(Mathf.Cos(a * .2618f), Mathf.Sin(a * .2618f)) * d; var p = new Vector3(q.x, 0, q.y); int k = Cls(q.x, q.y); if (k != NIIT && k != MURU && k != PARK && k != AED || MisTahesTeel(q, r + .5f)) continue; bool ok = Walk(p) && !AutoTeel(q); float g0 = Ground(p);
                    for (int i = 0; i < 24 && ok; i++) { var w = p + new Vector3(Mathf.Cos(i * .7854f), 0, Mathf.Sin(i * .7854f)) * (r * (1 + i / 8) / 3f); ok = Walk(w) && !AutoTeel(new Vector2(w.x, w.z)) && Mathf.Abs(Ground(w) - g0) < .6f; } if (ok) { p.y = g0; return p; }
                }
            return Vaba(c, r * .6f);
        }
        /// saleda torni (Pikk Hermann) ülemine aken idaküljel: õhtul vilgub seal tuli (linnuse saladus)
        public Vector3 TorniTuli { get { var p = LP(LS + 1f, 3.6f, 0); return new Vector3(p.x, Hb(p.x + 4, p.z + 4) + 25.2f, p.z); } }
        /// kas joon a → b on vaba: majad (0,6 m varuga), puutüved, põõsad ja võrad
        public float VabaJoon(Vector3 a, Vector3 b, float varu = .6f)
        {
            float L = Vector3.Distance(a, b); int n = Mathf.Max(2, Mathf.CeilToInt(L / .4f)); for (int k = 1; k <= n; k++) if (Kinni(Vector3.Lerp(a, b, k / (float)n), varu)) return (k - 1) / (float)n * L; return L;
        }
        /// O-311 kaamera mõõdik: punkt maja, puuvõra või takistuse sees
        public bool KinniP(Vector3 q, float varu) { return Kinni(q, varu, Env.Hide("vorakaam")); } // O-313: kaamera ei põikle puuvõrade eest (võra hajub kaamera ees – KuresLeht _KamA), muidu kalle/kaugus hüppas
        /// O-311 robot: mis punkti kinni hoiab
        public string KinniMiks(Vector3 q)
        {
            if (q.y < Hb(q.x, q.z) + .35f) return "maa"; var h = HouseAt(q.x, q.z, 0); if (h != null && q.y < h.top + 1.2f) return "maja"; float g = Hb(q.x, q.z);
            for (int j = Bz(q.z - 2); j <= Bz(q.z + 2); j++) for (int i = Bx(q.x - 2); i <= Bx(q.x + 2); i++) { var l = tb[j * bnx + i]; if (l != null) foreach (var t in l) { float r = t.z + .25f; if ((new Vector2(t.x, t.y) - new Vector2(q.x, q.z)).sqrMagnitude < r * r && q.y < g + (t.z > .5f ? 2.6f : 9)) return t.z > .5f ? "takistus" : "tüvi"; } }
            if (Kinni(q, 0)) return "võra"; return "muu";
        }
        bool Kinni(Vector3 q, float varu, bool vora = true)
        {
            if (q.y < Hb(q.x, q.z) + .35f) return true; var h = HouseAt(q.x, q.z, varu); if (h != null && q.y < h.top + 1.2f) return true; float g = Hb(q.x, q.z);
            for (int j = Bz(q.z - 2); j <= Bz(q.z + 2); j++) for (int i = Bx(q.x - 2); i <= Bx(q.x + 2); i++) { var l = tb[j * bnx + i]; if (l != null) foreach (var t in l) { float r = t.z + .25f; if ((new Vector2(t.x, t.y) - new Vector2(q.x, q.z)).sqrMagnitude < r * r && q.y < g + (t.z > .5f ? 2.6f : 9)) return true; } }
            int c0 = Ch(q.x, q.z); if (vora && cTree[c0] != null) foreach (var p in cTree[c0]) { float ph = p.h > 0 ? p.h : 8, cr = p.cr > 0 ? p.cr : 2.4f; if (p.k == 5) continue; float alg = p.k == 7 || p.k == 3 || p.k == 1 ? 0 : ph * .28f; if (q.y > g + alg && q.y < g + ph && (new Vector2(p.x, p.z) - new Vector2(q.x, q.z)).sqrMagnitude < cr * cr * .9f) return true; }
            return false;
        }
        // ---------- õhtu: laternad põlevad (telefonis: üks helendav võrk + 4 valgust lähimatel) ----------
        GameObject lambiGo; readonly List<Light> lambid = new List<Light>(); readonly List<Vector3> lampP = new List<Vector3>(); readonly HashSet<Vector3> norgad = new HashSet<Vector3>(); float lampT;
        public void Laternad(bool on)
        {
            if (!on) { if (lambiGo != null) Destroy(lambiGo); lambiGo = null; lambid.Clear(); lampP.Clear(); norgad.Clear(); return; }
            if (lambiGo != null) return; lambiGo = new GameObject("laternavalgus"); lambiGo.transform.SetParent(transform, false); var c = CamRig.I.Cam.transform.position; var mb = new MeshB(); var uv = new Rect(.5f, .5f, 0, 0);
            foreach (var d in Detailid)
            {
                if (d.k != 0 && d.k != 8) continue; if ((d.p - new Vector2(c.x, c.z)).sqrMagnitude > 190 * 190) continue; float g = GY(d.p); var b = new Vector3(d.p.x, g, d.p.y);
                if (d.k == 0) { var q = d.a < .5f ? b + Vector3.up * 5.07f : b + Vector3.up * 7.4f + new Vector3(d.n.x, 0, d.n.y) * 1.85f; mb.Sphere(q, d.a < .5f ? new Vector3(.2f, .27f, .2f) : new Vector3(.26f, .1f, .26f), 8, Quaternion.identity, uv); lampP.Add(q); }
                else { var u = new Vector3(Mathf.Cos(d.a), 0, Mathf.Sin(d.a)); foreach (var sg in new[] { -1f, 1f }) mb.Sphere(b + u * sg * .84f + Vector3.up * (sg > 0 ? 4.74f : 4.44f), new Vector3(.23f, .16f, .23f), 8, Quaternion.identity, uv); lampP.Add(b + Vector3.up * 4.4f); }
            }
            if (mb.Count > 0) mb.Go("kuplid", lambiGo.transform, Mats.Emit(Texture2D.whiteTexture, new Color(1, .85f, .55f), new Color(2.6f, 1.45f, .45f))).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 4; i++) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(lambiGo.transform, false); l.type = LightType.Point; l.range = 22; l.intensity = 46; l.color = new Color(1, .76f, .42f); l.shadows = LightShadows.None; lambid.Add(l); } lampT = 0; LaternaKoht();
        }
        public void LaternaKoht()
        {
            if (lambiGo == null || Time.time < lampT) return; lampT = Time.time + .6f; var t = CamRig.I.Target != null && !CamRig.I.Film ? CamRig.I.Target.position : CamRig.I.Cam.transform.position + CamRig.I.Cam.transform.forward * 7; lampP.Sort((a, b) => (a - t).sqrMagnitude.CompareTo((b - t).sqrMagnitude));
            for (int i = 0; i < lambid.Count; i++) { lambid[i].enabled = i < lampP.Count; if (i < lampP.Count) { lambid[i].transform.position = lampP[i] - Vector3.up * .5f; lambid[i].intensity = norgad.Contains(lampP[i]) ? 4.5f : 46; lambid[i].range = norgad.Contains(lampP[i]) ? 9 : 22; } }
        }
        /// õhtul lisalatern (tahvel, uks): valguskoht + hõõguv kuppel
        public void LisaLatern(Vector3 p)
        {
            if (lambiGo == null) return; var mb = new MeshB(); mb.Sphere(Vector3.zero, new Vector3(.12f, .17f, .12f), 8, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); var g = mb.Go("latern", lambiGo.transform, Mats.Emit(Texture2D.whiteTexture, new Color(1, .85f, .55f), new Color(2.6f, 1.45f, .45f))); g.transform.position = p; g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; lampP.Add(p + Vector3.up * .3f); norgad.Add(p + Vector3.up * .3f); lampT = 0;
        }
        /// lähim latern, mida punktist p ka näha on
        public Vector3 LahimLatern(Vector3 p)
        {
            float bd = 1e9f; var r = p; foreach (var q in lampP) { if (norgad.Contains(q)) continue; float d = (q - p).magnitude; if (d > 7 && d < bd && VabaJoon(p, q - Vector3.up * .5f, .1f) > d - 1.2f) { bd = d; r = q; } } return r;
        }
        public static GameObject LooSilt(Transform parent, string s, Vector3 p, Vector3 nr, float suurus, Color c)
        {
            if (silt == null) silt = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); var go = new GameObject("loosilt"); go.transform.SetParent(parent, false); go.transform.position = p; go.transform.rotation = Quaternion.LookRotation(-nr, Vector3.up);
            var tm = go.AddComponent<TextMesh>(); tm.font = silt; tm.text = s; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 90; tm.fontStyle = FontStyle.Bold; tm.characterSize = suurus; tm.color = c;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = SiltMat(); mr.shadowCastingMode = ShadowCastingMode.Off; return go;
        }

        public class Teeleidja
        {
            const float C = 2; readonly Kures S; readonly int W, H; readonly float ox, oz; readonly sbyte[] w; readonly bool[] tee; readonly float[] g; readonly int[] came, st; int stamp; public float Aeg; public int Ava;
            readonly List<int> hk = new List<int>(); readonly List<float> hv = new List<float>();
            int elus = -10; public string Miks = "";   // O-334: kaadrinumber, millal käiv otsing viimati elus oli; miks teed ei leitud
            /// roboti/lapse tõke, mida kaart ei tea: ruut keelatuks
            public void Keela(Vector3 p) { int i = (int)((p.x - ox) / C), j = (int)((p.z - oz) / C); if (i > 0 && j > 0 && i < W && j < H) w[j * W + i] = -1; }
            public Teeleidja(Kures s)
            {
                S = s; ox = s.X0; oz = s.Z0; W = Mathf.CeilToInt((s.X1 - s.X0) / C); H = Mathf.CeilToInt((s.Z1 - s.Z0) / C); int n = W * H; w = new sbyte[n]; tee = new bool[n]; g = new float[n]; came = new int[n]; st = new int[n];
                foreach (var t in s.Teed) for (int i = 0; i + 1 < t.p.Length; i++)
                    {
                        float L = (t.p[i + 1] - t.p[i]).magnitude, r = t.w * .5f + 1.6f; int k = Mathf.CeilToInt(r / C);
                        for (float d = 0; d <= L; d += C)
                        {
                            var q = Vector2.Lerp(t.p[i], t.p[i + 1], L > 0 ? d / L : 0); int ci = (int)((q.x - ox) / C), cj = (int)((q.y - oz) / C);
                            for (int b = -k; b <= k; b++) for (int a = -k; a <= k; a++) { int x = ci + a, y = cj + b; if (x >= 0 && y >= 0 && x < W && y < H && (P(x, y) - q).sqrMagnitude < r * r) tee[y * W + x] = true; }
                        }
                    }
            }
            Vector2 P(int i, int j) { return new Vector2(ox + (i + .5f) * C, oz + (j + .5f) * C); }
            bool Ok(int i, int j)
            {
                if (i < 1 || j < 1 || i >= W - 1 || j >= H - 1) return false; int k = j * W + i; if (w[k] != 0) return w[k] > 0; var q = P(i, j); var p = new Vector3(q.x, 0, q.y);
                bool ok = S.Walk(p) && (S.SildP(p) || S.Walk(p + new Vector3(.7f, 0, 0)) && S.Walk(p - new Vector3(.7f, 0, 0)) && S.Walk(p + new Vector3(0, 0, .7f)) && S.Walk(p - new Vector3(0, 0, .7f))); w[k] = (sbyte)(ok ? 1 : -1); return ok;
            }
            int Lahim(Vector3 p, HashSet<int> mitte = null)
            {
                int ci = (int)((p.x - ox) / C), cj = (int)((p.z - oz) / C), bi = -1; float best = 1e9f;
                for (int r = 0; r <= 5 && bi < 0; r++) for (int j = cj - r; j <= cj + r; j++) for (int i = ci - r; i <= ci + r; i++) if (Ok(i, j) && (mitte == null || !mitte.Contains(j * W + i))) { float d = (P(i, j) - new Vector2(p.x, p.z)).sqrMagnitude; if (d < best) { best = d; bi = j * W + i; } }
                return bi;
            }
            // kahendkuhi
            void Sw(int a, int b) { var k = hk[a]; hk[a] = hk[b]; hk[b] = k; var v = hv[a]; hv[a] = hv[b]; hv[b] = v; }
            void Push(int k, float v) { hk.Add(k); hv.Add(v); int i = hk.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (hv[p] <= hv[i]) break; Sw(i, p); i = p; } }
            int Pop()
            {
                int r = hk[0], l = hk.Count - 1; hk[0] = hk[l]; hv[0] = hv[l]; hk.RemoveAt(l); hv.RemoveAt(l); int i = 0;
                while (true) { int a = i * 2 + 1, b = a + 1, m = i; if (a < l && hv[a] < hv[m]) m = a; if (b < l && hv[b] < hv[m]) m = b; if (m == i) break; Sw(i, m); i = m; }
                return r;
            }
            bool Tee(Vector3 p) { int i = (int)((p.x - ox) / C), j = (int)((p.z - oz) / C); return i >= 0 && j >= 0 && i < W && j < H && tee[j * W + i]; }
            bool Otse(Vector3 a, Vector3 b)
            {
                float L = Vector3.Distance(a, b); var sd = Vector3.Cross(Vector3.up, (b - a).normalized) * .6f;
                for (float t = .5f; t < L; t += .6f) { var p = Vector3.Lerp(a, b, t / L); if (!S.Walk(p) || !S.Walk(p + sd) || !S.Walk(p - sd)) return false; if (L > 9 && !Tee(p)) return false; }
                return true;
            }
            /// tee a → b; tulemus null, kui teed pole. Kuni 3 ms kaadri kohta
            public IEnumerator Otsi(Vector3 a, Vector3 b, System.Action<List<Vector3>> valmis)
            {
                while (Time.frameCount - elus <= 1) yield return null;   // O-334: teine otsing (nuusk) ootab, mitte ei katkesta juhatajat
                var sw = System.Diagnostics.Stopwatch.StartNew(); double kokku = 0; stamp++; int my = stamp; hk.Clear(); hv.Clear(); Ava = 0; int s0 = Lahim(a), t0 = Lahim(b); if (s0 < 0 || t0 < 0) { Miks = s0 < 0 ? "alguses pole vaba ruutu" : "sihis pole vaba ruutu"; valmis(null); yield break; }
                // O-334: kui lähim vaba ruut on aia või seina taga kinnises taskus, võta järgmine (muidu teed ei leita ja jäljed lähevad otse läbi aia)
                for (int ots = 0; ots < 2; ots++)
                {
                    var p = ots == 0 ? a : b; var mitte = new HashSet<int>(); int c = ots == 0 ? s0 : t0, esimene = c, teine = ots == 0 ? t0 : s0;
                    for (int katse = 0; katse < 6 && c >= 0; katse++)
                    {
                        var jrk = new Queue<int>(); jrk.Enqueue(c); var nahtud = new HashSet<int> { c }; int m = 0;
                        while (jrk.Count > 0 && nahtud.Count < 12000 && !nahtud.Contains(teine))
                        {
                            int cur = jrk.Dequeue(), ci = cur % W, cj = cur / W;
                            if (Ok(ci + 1, cj) && nahtud.Add(cur + 1)) jrk.Enqueue(cur + 1); if (Ok(ci - 1, cj) && nahtud.Add(cur - 1)) jrk.Enqueue(cur - 1);
                            if (Ok(ci, cj + 1) && nahtud.Add(cur + W)) jrk.Enqueue(cur + W); if (Ok(ci, cj - 1) && nahtud.Add(cur - W)) jrk.Enqueue(cur - W);
                            if ((++m & 63) == 0 && sw.Elapsed.TotalMilliseconds > 3) { kokku += sw.Elapsed.TotalMilliseconds; elus = Time.frameCount; yield return null; sw.Restart(); }
                        }
                        if (jrk.Count > 0 || nahtud.Contains(teine)) break;   // piisavalt suur ala või mõlemad samas
                        mitte.UnionWith(nahtud); c = Lahim(p, mitte);
                    }
                    if (c < 0) c = esimene; if (ots == 0) s0 = c; else t0 = c;
                }
                st[s0] = stamp; g[s0] = 0; came[s0] = -1; Push(s0, 0); var goal = P(t0 % W, t0 / W); bool leitud = false;
                while (hk.Count > 0)
                {
                    int cur = Pop(); if (cur == t0) { leitud = true; break; } Ava++; int ci = cur % W, cj = cur / W; float cg = g[cur];
                    for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                        {
                            if (di == 0 && dj == 0) continue; int ni = ci + di, nj = cj + dj; if (!Ok(ni, nj)) continue; if (di != 0 && dj != 0 && (!Ok(ci + di, cj) || !Ok(ci, cj + dj)) && !(S.SildP(new Vector3((P(ci, cj).x + P(ni, nj).x) * .5f, 0, (P(ci, cj).y + P(ni, nj).y) * .5f)) && S.SildP(new Vector3(P(ni, nj).x, 0, P(ni, nj).y)))) continue; // 05.12 viltu kail diagonaalsamm lubatud
                            int nk = nj * W + ni; float ng = cg + (di != 0 && dj != 0 ? 1.414f : 1) * (tee[nk] ? 1 : 2.4f); if (st[nk] == stamp && ng >= g[nk] - .001f) continue;
                            st[nk] = stamp; g[nk] = ng; came[nk] = cur; Push(nk, ng + (P(ni, nj) - goal).magnitude / C);
                        }
                    if ((Ava & 63) == 0 && sw.Elapsed.TotalMilliseconds > 3) { kokku += sw.Elapsed.TotalMilliseconds; elus = Time.frameCount; yield return null; if (my != stamp) yield break; sw.Restart(); }
                }
                if (!leitud) { Miks = "läbi otsitud " + Ava + " ruutu"; elus = -10; valmis(null); yield break; }
                var pts = new List<Vector3>(); for (int k = t0; k >= 0; k = came[k]) { var q = P(k % W, k / W); var p = new Vector3(q.x, 0, q.y); p.y = S.Ground(p); pts.Add(p); } pts.Reverse(); pts.Add(new Vector3(b.x, S.Ground(b), b.z));
                var r = new List<Vector3>(); var at = a;
                for (int k = 0; k < pts.Count; k++)
                {
                    if (k == pts.Count - 1 || (pts[k + 1] - at).magnitude > 24 || !Otse(at, pts[k + 1])) { r.Add(pts[k]); at = pts[k]; }
                    if ((k & 15) == 15 && sw.Elapsed.TotalMilliseconds > 3) { kokku += sw.Elapsed.TotalMilliseconds; elus = Time.frameCount; yield return null; if (my != stamp) yield break; sw.Restart(); }
                }
                Aeg = (float)(kokku + sw.Elapsed.TotalMilliseconds); elus = -10; valmis(r);
            }
        }
    }
}
