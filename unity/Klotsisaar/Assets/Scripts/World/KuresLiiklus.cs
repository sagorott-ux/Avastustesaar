// KuresLiiklus.cs – 23.12 (Ott: „autosid peaks linnas oluliselt rohkem olema ja nad peaksid ringi sõitma nagu päris linnas“).
// Sõiduteede graafik (OSM-i sõiduteed, ühised tipud = ristmikud), ~26 sõitvat autot mängija ümber (spawn 70–190 m, kaugemal taaskasutatakse),
// parempoolne liiklus, pikivahe, aeglustus käänakutes, peatus mängija ees, RISTMIKU EESÕIGUS: kõrgema klassi tee (primary > secondary > tertiary >
// residential) läbib esimesena, võrdsel teel parempoolne eesõigus, vasakule pööraja annab vastutulijale teed. Seisma jäänud auto (4 s) sõidab läbi.
// Sõidukiliigid on laiendatavad: `Kures.LiiklusLisa(id, kaal, mudel, pikkus, kiirus, värvid)` (kaal = osakaal liikluses; mudel = GameObject-tehas,
// ees = +X, jalamil y = 0; null = KuresAuto mall `mall` 0..4). Uus mark/mudel = üks rida `LiiklusLiigid`-s või üks `LiiklusLisa` kutse. Lüliti: -khide liiklus.
// KONTROLLIMATA ehitusega (litsents puudub, 23.12): kompileerimata, pildiga kontrollimata.
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Kures
    {
        /// üks sõidukiliik liikluses; kaal = suhteline sagedus, pikkus = m (pikivahe), kiirus = kordaja
        public class LgLiik
        {
            public string id; public float kaal = 1, pikkus = 4.5f, kiirus = 1; public int mall = -1; public System.Func<Color32, GameObject> mudel; public Color32[] varvid;
            /// valmismudeli sobitus importimisel: yaw = mitu kraadi pöörata, et ees oleks +X (Tripo GLB: tavaliselt 90 või -90); sobita = skaleeri pikkusele `pikkus` ja pane jalam y = 0, keskpunkt 0
            public float yaw; public bool sobita = true;
            /// kui mudelis pole „kere“/body/paint-materjali (Tripo annab ühe materjali): värvi kogu materjal (valge kere × värv; tume klaas/rattad jäävad tumedaks)
            public bool toonKogu = true;
            /// Tripo automudel: ressursi tunnus (nt „p10“) → Resources/Glb/Auto_<id>_tripo (LOD0: kere, osad, ratas_ees_1/2, ratas_taga_1/2 → _veere → _mesh) ja Auto_<id>_l1_tripo (LOD1: kere + osad); pikkus 1,0, ees +X (failis)
            public string glb;
        }
        /// praegused KuresAuto mallid (0 luukpära, 1 sedaan, 2 universaal, 3 linnamaastur, 4 kaubik); osakaalud nagu parkivatel
        public static readonly List<LgLiik> LiiklusLiigid = new List<LgLiik> {
            new LgLiik { id = "luukpara", kaal = .34f, mall = 0, pikkus = 4.2f }, new LgLiik { id = "universaal", kaal = .24f, mall = 2, pikkus = 4.6f },
            new LgLiik { id = "linnamaastur", kaal = .20f, mall = 3, pikkus = 4.5f }, new LgLiik { id = "sedaan", kaal = .14f, mall = 1, pikkus = 4.6f },
            new LgLiik { id = "kaubik", kaal = .08f, mall = 4, pikkus = 5f, kiirus = .9f } };
        /// uus sõidukiliik (nt buss, traktor, saiaauto, mark X): kutsu enne linna ehitust (nt KuresLugu.Awake) või igal ajal – uued autod tulevad spawnil
        public static LgLiik LiiklusLisa(string id, float kaal, System.Func<Color32, GameObject> mudel, float pikkus = 4.5f, float kiirus = 1f, Color32[] varvid = null)
        { var l = new LgLiik { id = id, kaal = kaal, mudel = mudel, pikkus = pikkus, kiirus = kiirus, varvid = varvid }; LiiklusLiigid.Add(l); return l; }

        struct LgKant { public int n, kl; public float w; }
        class LgAuto
        {
            public GameObject go, peen, kauge; public LgLiik liik; public int a, b, nb, kl, nkl; public float u, L, v, vMax, lane, w, nw, seisT, vaim, pik; public Vector2 dir, edir, xz; public bool aktiivne;
            public Transform[] rv, rs; public float spin, steer, yaw0, rR; public bool yawOk; // rattad: veere (Z), pööra (Y)
        }
        bool lgOn; readonly List<Vector2> lgN = new List<Vector2>(); readonly List<List<LgKant>> lgK = new List<List<LgKant>>(); readonly List<int> lgDeg = new List<int>(); readonly List<LgAuto> lgA = new List<LgAuto>();
        Transform lgRoot; readonly System.Random lgR = new System.Random(2312); float lgT; int lgKaader;
        const int LG_N = 26;
        /// mängija koht (KuresLugu.LateUpdate); autod peatuvad tema ees
        public Vector3 LiiklusMangija = new Vector3(0, -1e5f, 0);

        /// tee klass eesõiguse jaoks
        static int LgKlass(Tee t)
        {
            switch (t.liik) { case "primary": return 6; case "secondary": return 5; case "tertiary": return 4; case "residential": case "unclassified": return 2; case "living_street": return 1; }
            return 2;
        }

        void LiiklusAlgus()
        {
            if (Env.Hide("liiklus") || KuresAuto.Mat() == null) return;
            GlbAutod();
            var key = new Dictionary<long, int>();
            System.Func<Vector2, int> node = q =>
            {
                long k = (long)Mathf.RoundToInt(q.x * 5) * 4000037L + Mathf.RoundToInt(q.y * 5); int id;
                if (!key.TryGetValue(k, out id)) { id = lgN.Count; key[k] = id; lgN.Add(q); lgK.Add(new List<LgKant>()); }
                return id;
            };
            foreach (var t in Teed)
            {
                if (!Soidutee(t)) continue; int ka = Kate(t); if (ka != K_ASFALT && ka != K_PLAAT && ka != K_MUNAKIVI) continue; int kl = LgKlass(t);
                for (int s = 0; s + 1 < t.p.Length; s++)
                {
                    Vector2 a = t.p[s], b = t.p[s + 1]; if ((b - a).sqrMagnitude < .09f) continue;
                    var m = (a + b) * .5f; if (InPoly(PLATS, m.x, m.y)) continue; // jalakäijate plats
                    int ia = node(a), ib = node(b); if (ia == ib) continue;
                    lgK[ia].Add(new LgKant { n = ib, w = t.w, kl = kl }); lgK[ib].Add(new LgKant { n = ia, w = t.w, kl = kl });
                }
            }
            if (lgN.Count < 10) return;
            for (int i = 0; i < lgN.Count; i++) { var hs = new HashSet<int>(); foreach (var kk in lgK[i]) hs.Add(kk.n); lgDeg.Add(hs.Count); }
            lgRoot = new GameObject("liiklus").transform; lgRoot.SetParent(transform, false); lgOn = true;
            Debug.Log("[K] liiklus: sõiduteede tippe " + lgN.Count);
        }

        LgLiik LgVaeli()
        {
            float sum = 0; foreach (var l in LiiklusLiigid) if (l.kaal > 0 && (l.mudel != null || l.mall >= 0 || l.glb != null)) sum += l.kaal;
            float x = (float)lgR.NextDouble() * Mathf.Max(sum, .0001f); LgLiik viimane = null;
            foreach (var l in LiiklusLiigid) { if (l.kaal <= 0 || (l.mudel == null && l.mall < 0 && l.glb == null)) continue; viimane = l; x -= l.kaal; if (x <= 0) return l; }
            return viimane;
        }

        LgAuto LgLoo()
        {
            var liik = LgVaeli(); if (liik == null) return null;
            var pal = liik.varvid != null && liik.varvid.Length > 0 ? liik.varvid : AUTOD; var raw = pal[lgR.Next(pal.Length)]; var col = Toon(Lin(raw), .74f);
            var c = new LgAuto { liik = liik, pik = liik.pikkus, go = new GameObject("auto_" + liik.id) };
            c.go.transform.SetParent(lgRoot, false);
            GameObject mud = liik.mudel != null ? liik.mudel(raw) : null; Material km;
            if (liik.glb != null)
            {   // Tripo automudel: LOD0 (rattad veerevad, esirattad pöörduvad) + LOD1; kere värv tekstuuris
                c.peen = LgInst(liik, false, raw, c.go.transform, out km); c.kauge = LgInst(liik, true, raw, c.go.transform, out km);
                if (c.peen == null) { Destroy(c.go); return null; }
                if (c.kauge != null) c.kauge.SetActive(false); LgRattadLeia(c);
            }
            else if (mud != null) { mud.transform.SetParent(c.go.transform, false); if (liik.sobita) LgSobita(mud, liik.pikkus, liik.yaw); LgVarvi(mud, raw, liik.toonKogu); c.peen = mud; }
            else if (liik.mall >= 0)
            {
                var l = new List<KuresAuto.Koht> { new KuresAuto.Koht { p = Vector3.zero, a = 0, liik = liik.mall, col = col } }; int t1;
                c.peen = KuresAuto.Vork("peen", c.go.transform, l, 0, out t1); c.kauge = KuresAuto.Vork("kauge", c.go.transform, l, 1, out t1);
            }
            else { Destroy(c.go); return null; }
            c.go.SetActive(false); return c;
        }

        // ---------- Tripo automudelid (23.12, O-351): sõitvad ja parkivad autod; kõik kontrollimata (pole ehitust) ----------
        /// id, pikkus m (hinnang tüübi järgi), osakaal liikluses (Eesti levinuimad tavaautod enim, kaubikud/luksus/elektri vähem; vahetada saab ilma koodita tabelist)
        static readonly string AUTO_TABEL = "p10:4.7:.4 p12:3.9:1 p13:4.6:.8 p14:4.5:.6 p15:4.5:1 p16:4.7:1 p17:4.9:.5 p18:4.2:1 p19:4.5:1 p20:4.95:.4 p22:4.9:.4 p23:4.6:.5 p24:5.0:.25 p25:4.75:.4 p26:4.7:.4 p27:4.5:.7 p28:4.9:.3 p29:5.0:.3 p30:6.0:.15 p31:5.3:.2 "
            + "p33:4.2:1 p34:4.6:1 p35:4.7:1 p36:4.6:1 p37:4.7:1 p38:4.6:.6 p39:4.8:.5 p40:4.4:.7 p41:4.6:.9 p42:4.8:.5 p43:3.9:.6 p44:4.0:1 p45:4.5:.6 p46:4.6:.7 p47:4.6:.6 p48:4.4:1 p49:4.7:.9 p50:4.6:1 p51:4.6:.9 p52:4.4:.9 p53:4.5:.9 p54:4.4:.35 p55:5.0:.15 p56:5.3:.15 p57:6.0:.12 p58:6.5:.08 "
            + "p59:4.33:.8 p60:4.72:.8 p61:4.78:.8 p62:4.98:.3 p63:4.47:.8 p64:4.84:.8 p65:4.86:.6 p66:4.8:.8 p67:4.93:.8 p68:4.92:.8 p69:4.7:.8 p70:4.93:.7 p71:4.43:.8";
        bool pkOn;
        readonly Dictionary<string, GameObject> lgMalli = new Dictionary<string, GameObject>(); GameObject lgMalliRoot;

        /// registreerib Resources/Glb/Auto_lista.txt-s olevad mudelid; kui neid on ≥10, jäävad vanad kastiautod ära (parkivatel ka)
        void GlbAutod()
        {
            if (Env.Hide("autoglb")) return; var ta = Resources.Load<TextAsset>("Glb/Auto_lista"); if (ta == null) return;
            var on = new HashSet<string>(ta.text.Split(new[] { '\n', '\r', ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries)); int n = 0; var uued = new List<LgLiik>();
            foreach (var e in AUTO_TABEL.Split(' '))
            {
                var q = e.Split(':'); if (q.Length < 3 || !on.Contains(q[0])) continue;
                float pk = float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture), kl = float.Parse(q[2], System.Globalization.CultureInfo.InvariantCulture);
                uued.Add(new LgLiik { id = "glb_" + q[0], glb = q[0], pikkus = pk, kaal = kl, kiirus = pk > 5.5f ? .85f : pk > 4.95f ? .92f : 1f }); n++;
            }
            if (n < 10) return;
            foreach (var l in LiiklusLiigid) if (l.glb == null) l.kaal = 0; LiiklusLiigid.AddRange(uued); pkOn = true; Debug.Log("[K] automudeleid " + n);
        }

        /// üks Tripo auto: mall (üks kord, peidus) → koopia; pikkus, ees +X (failis) → Unity peegeldab x (Glb), seega pööra 180°; kere värv = värvitud kere tekstuur
        GameObject LgInst(LgLiik liik, bool lod1, Color32 raw, Transform parent, out Material kereMat)
        {
            kereMat = null; string res = "Auto_" + liik.glb + (lod1 ? "_l1" : "") + "_tripo"; var g = Glb.Load(res, true); if (g == null) return null;
            GameObject tpl;
            if (!lgMalli.TryGetValue(res, out tpl))
            {
                if (lgMalliRoot == null) { lgMalliRoot = new GameObject("auto_mallid"); lgMalliRoot.transform.SetParent(transform, false); lgMalliRoot.SetActive(false); }
                tpl = g.Spawn(lgMalliRoot.transform, res, 0); var an = tpl.GetComponent<GlbAnim>(); if (an != null) Destroy(an); lgMalli[res] = tpl;
            }
            var m = Instantiate(tpl, parent, false); m.name = lod1 ? "kauge" : "peen"; m.SetActive(true); m.transform.localScale = Vector3.one * liik.pikkus; m.transform.localRotation = Quaternion.Euler(0, 180, 0);
            foreach (var t in m.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "kere") continue; var r = t.GetComponent<Renderer>(); if (r == null || r.sharedMaterial == null) break;
                var mm = new Material(r.sharedMaterial); var tex = Env.Hide("autotekst") ? null : g.KereTekstuur(raw);
                if (tex != null) { if (mm.HasProperty("_BaseMap")) mm.SetTexture("_BaseMap", tex); if (mm.HasProperty("_MainTex")) mm.SetTexture("_MainTex", tex); }
                else { var cc = (Color)raw; if (mm.HasProperty("_BaseColor")) mm.SetColor("_BaseColor", cc); if (mm.HasProperty("_Color")) mm.SetColor("_Color", cc); } // varu: terve kere (ka klaas) värvi järgi
                r.sharedMaterial = mm; kereMat = mm; break;
            }
            return m;
        }

        void LgRattadLeia(LgAuto c)
        {
            var rv = new List<Transform>(); var rs = new List<Transform>();
            foreach (var t in c.peen.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("ratas_")) continue;
                if (t.name.EndsWith("_veere")) rv.Add(t); else if (t.name.StartsWith("ratas_ees_") && !t.name.EndsWith("_mesh")) rs.Add(t);
            }
            if (rv.Count > 0) { c.rv = rv.ToArray(); c.rs = rs.ToArray(); c.rR = .0825f * c.pik; } // ratta raadius = 0,0825 × pikkus (mudeli pikkus 1,0)
        }

        /// rataste veeremine (kiirus / raadius) ja esirataste pööre sõidusuuna muutuse järgi (Ackermann ligikaudu: atan(teljevahe × pöördekiirus / tee))
        void LgRattad(LgAuto c, float dt)
        {
            float yaw = c.go.transform.eulerAngles.y; float dy = c.yawOk ? Mathf.DeltaAngle(c.yaw0, yaw) : 0; c.yaw0 = yaw; c.yawOk = true;
            float ds = c.v * dt; c.spin += ds / Mathf.Max(.05f, c.rR) * Mathf.Rad2Deg; if (c.spin > 36000) c.spin -= 36000;
            float tgt = ds > .005f && Mathf.Abs(dy) < 40 ? Mathf.Clamp(Mathf.Atan(c.pik * .55f * dy * Mathf.Deg2Rad / ds) * Mathf.Rad2Deg, -32, 32) : 0;
            c.steer = Mathf.Lerp(c.steer, tgt, 1 - Mathf.Exp(-10f * dt));
            foreach (var t in c.rv) if (t != null) t.localRotation = Quaternion.Euler(0, 0, c.spin);
            foreach (var t in c.rs) if (t != null) t.localRotation = Quaternion.Euler(0, c.steer, 0);
        }

        // ---------- parkivad autod: lähedal (<34 m) valmismudel LOD1, kaugemal (>46 m) vana võrk ----------
        class PkS { public List<GameObject> go = new List<GameObject>(); public List<Material> mat = new List<Material>(); public List<KuresAuto.Koht> L; public int n, vaja; public bool valmis; }
        readonly Dictionary<int, List<KuresAuto.Koht>> pkL = new Dictionary<int, List<KuresAuto.Koht>>(); readonly Dictionary<int, PkS> pkS = new Dictionary<int, PkS>();
        Transform pkRoot; float pkT; int pkKokku; const int PK_MAX = 60;
        /// true, kui tüki parkivad autod on parajasti valmismudelid (vana võrk peidus)
        bool ParkGlb(int ci) { PkS s; return pkS.TryGetValue(ci, out s) && s.valmis; }
        void ParkLoobu(int ci)
        {
            PkS s; if (!pkS.TryGetValue(ci, out s)) return;
            foreach (var g in s.go) if (g != null) Destroy(g); foreach (var m in s.mat) if (m != null) Destroy(m);
            pkKokku -= s.vaja; pkS.Remove(ci);
        }
        void ParkVabasta(int ci) { ParkLoobu(ci); pkL.Remove(ci); }
        LgLiik LgPark(Vector3 p)
        {
            float sum = 0; foreach (var l in LiiklusLiigid) if (l.glb != null) sum += l.kaal; if (sum <= 0) return null;
            float x = Hs((int)(p.x * 7 + p.z * 13), 9) * sum; LgLiik v = null; foreach (var l in LiiklusLiigid) { if (l.glb == null) continue; v = l; x -= l.kaal; if (x <= 0) break; }
            return v;
        }
        void ParkKaader(Vector3 cam)
        {
            pkT -= Time.deltaTime; if (pkT > 0 || nearGo == null) return; pkT = .25f; int budget = 2; var rm = new List<int>();
            foreach (var kv in pkS)
            {
                var g = nearGo[kv.Key]; if (g == null) { rm.Add(kv.Key); continue; } var p = g.transform.Find("autoP"); if (p == null) continue;
                if (p.GetComponent<MeshFilter>().sharedMesh.bounds.SqrDistance(cam) > 46 * 46) rm.Add(kv.Key);
            }
            foreach (var ci in rm) ParkLoobu(ci);
            foreach (var kv in pkL)
            {
                if (budget <= 0) break; int ci = kv.Key; if (nearGo[ci] == null || !nearGo[ci].activeSelf) continue; PkS s; pkS.TryGetValue(ci, out s); if (s != null && s.valmis) continue;
                var p = nearGo[ci].transform.Find("autoP"); if (p == null || p.GetComponent<MeshFilter>().sharedMesh.bounds.SqrDistance(cam) > 34 * 34) continue;
                if (s == null)
                {
                    int vaja = 0; foreach (var k in kv.Value) if (k.glb) vaja++; if (vaja == 0 || pkKokku + vaja > PK_MAX) continue;
                    s = new PkS { L = kv.Value, vaja = vaja }; pkS[ci] = s; pkKokku += vaja; if (pkRoot == null) { pkRoot = new GameObject("pargitud").transform; pkRoot.SetParent(transform, false); }
                }
                while (budget > 0 && s.n < s.L.Count)
                {
                    var k = s.L[s.n++]; if (!k.glb) continue; var liik = LgPark(k.p); if (liik == null) continue; budget--;
                    var h = new GameObject("park"); h.transform.SetParent(pkRoot, false); h.transform.position = k.p; h.transform.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(k.a), 0, Mathf.Cos(k.a)), Vector3.up); // kohalik +X = k.a suund
                    Material km; var m = LgInst(liik, true, k.raw, h.transform, out km); s.go.Add(h); if (km != null) s.mat.Add(km); if (m == null) { Destroy(h); s.go.Remove(h); }
                }
                if (s.n >= s.L.Count) { s.valmis = true; AutoAste(ci, cam); }
            }
        }

        /// valmismudeli (Tripo GLB) sobitus: pööra (yaw), skaleeri pikkusele (m, mööda X) ja pane jalam y = 0, keskpunkt x = z = 0 (c.go on selle ajal alguspunktis)
        static void LgSobita(GameObject m, float pikkus, float yaw)
        {
            m.transform.localRotation = Quaternion.Euler(0, yaw, 0) * m.transform.localRotation;
            var rs = m.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.size.x > .01f) m.transform.localScale *= pikkus / b.size.x;
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            m.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
        }

        /// kerevärv valmismudelile: materjal, mille nimes on „kere“, „body“ või „paint“, saab auto värvi (sRGB), muud osad jäävad. Kui sellist materjali pole ja koguTooniga,
        /// korrutatakse värviga kõik materjalid (sobib valge kerega ühe materjaliga mudelile). Sama mudel eri värvides = üks mudel + värvipalett `LgLiik.varvid`.
        public static void LgVarvi(GameObject go, Color32 col, bool koguTooniga = true)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); bool leitud = false;
            foreach (var r in rs) foreach (var m in r.sharedMaterials) { if (m == null) continue; string n = m.name.ToLowerInvariant(); if (n.Contains("kere") || n.Contains("body") || n.Contains("paint")) leitud = true; }
            if (!leitud && !koguTooniga) return;
            foreach (var r in rs)
            {
                var ms = r.sharedMaterials; bool muudetud = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i]; if (m == null) continue; string n = m.name.ToLowerInvariant(); if (leitud && !(n.Contains("kere") || n.Contains("body") || n.Contains("paint"))) continue;
                    var mm = new Material(m); if (mm.HasProperty("_BaseColor")) mm.SetColor("_BaseColor", col); if (mm.HasProperty("_Color")) mm.SetColor("_Color", col); ms[i] = mm; muudetud = true;
                }
                if (muudetud) r.sharedMaterials = ms;
            }
        }

        /// järgmine tipp valitakse ette (eesõiguse ja pöörde jaoks)
        void LgVali(LgAuto c)
        {
            var ks = lgK[c.b]; var wts = new float[ks.Count]; float sum = 0; int valik = -1;
            for (int i = 0; i < ks.Count; i++) { if (ks[i].n == c.a) continue; var nd = (lgN[ks[i].n] - lgN[c.b]).normalized; wts[i] = Mathf.Max(.2f, Vector2.Dot(c.edir, nd) + 1.2f); sum += wts[i]; }
            if (sum <= 0) { for (int i = 0; i < ks.Count; i++) if (ks[i].n == c.a) valik = i; }
            else { float x = (float)lgR.NextDouble() * sum; for (int i = 0; i < ks.Count; i++) { x -= wts[i]; if (wts[i] > 0 && x <= 0) { valik = i; break; } } if (valik < 0) for (int i = ks.Count - 1; i >= 0; i--) if (wts[i] > 0) { valik = i; break; } }
            if (valik < 0) { c.nb = -1; return; }
            c.nb = ks[valik].n; c.nw = ks[valik].w; c.nkl = ks[valik].kl;
        }

        void LgServ(LgAuto c)
        {
            Vector2 A = lgN[c.a], B = lgN[c.b]; var d = B - A; c.L = Mathf.Max(.1f, d.magnitude); c.edir = d / c.L; c.lane = Mathf.Clamp(c.w * .25f, .9f, 1.7f);
            c.vMax = (c.w < 5.5f ? 6f : c.w < 7f ? 8f : 10.5f) * c.liik.kiirus; LgVali(c);
        }

        bool LgPane(LgAuto c, Vector2 cam)
        {
            for (int k = 0; k < 40; k++)
            {
                int ia = lgR.Next(lgN.Count); var q = lgN[ia]; float d = (q - cam).magnitude; if (d < 70 || d > 190 || lgK[ia].Count == 0) continue;
                var ks = lgK[ia][lgR.Next(lgK[ia].Count)]; bool vaba = true; foreach (var o in lgA) if (o != c && o.aktiivne && (o.xz - q).sqrMagnitude < 64) { vaba = false; break; }
                if (!vaba) continue;
                c.a = ia; c.b = ks.n; c.w = ks.w; c.kl = ks.kl; LgServ(c); c.u = Mathf.Min(3f, c.L * .4f); c.v = c.vMax * .6f; c.dir = c.edir; c.seisT = 0; c.vaim = 0; c.aktiivne = true;
                var right = new Vector2(c.edir.y, -c.edir.x); c.xz = lgN[c.a] + c.edir * c.u + right * c.lane; return true;
            }
            return false;
        }

        void LgJargmine(LgAuto c)
        {
            if (c.nb < 0) { c.aktiivne = false; return; }
            var eelmine = c.edir; c.a = c.b; c.b = c.nb; c.w = c.nw; c.kl = c.nkl; LgServ(c);
            float turn = Vector2.Angle(eelmine, c.edir); if (turn > 35) c.vMax *= .5f; else if (turn > 15) c.vMax *= .8f;
        }

        /// kas auto c peab ristmikul teed andma (kaugus peatumiskohani tagastatakse, muidu 99)
        float LgAnna(LgAuto c)
        {
            if (c.vaim > 0 || c.nb < 0 || lgDeg[c.b] < 3) return 99; float jaak = c.L - c.u; if (jaak > 12 || jaak < 2.5f) return 99;
            var node = lgN[c.b]; var rc = new Vector2(c.edir.y, -c.edir.x); var nd = (lgN[c.nb] - node).normalized; float ristk = c.edir.x * nd.y - c.edir.y * nd.x; bool vasak = ristk > .4f && Vector2.Dot(c.edir, nd) < .8f;
            foreach (var o in lgA)
            {
                if (o == c || !o.aktiivne || o.vaim > 0) continue; bool anna = false; var r = o.xz - node; float rl = r.magnitude; if (rl < .1f) continue;
                if (o.b == c.b && o.a != c.a && o.L - o.u < 14)
                {   // o läheneb samale ristmikule teiselt teelt
                    if (o.kl > c.kl) anna = true;
                    else if (o.kl == c.kl)
                    {
                        float paremal = Vector2.Dot(r, rc) / rl, ees = Vector2.Dot(r, c.edir) / rl;
                        if (paremal > .35f) anna = true;                       // parempoolne eesõigus
                        else if (vasak && ees > .35f && Mathf.Abs(paremal) < .6f) anna = true; // vasakule pööraja annab vastutulijale teed
                    }
                }
                else if (o.a == c.b && o.u < 6 && o.b != c.nb) anna = true;   // ristmikul juba olev auto, kes väljub teist teed
                if (anna) return jaak - 3f;
            }
            return 99;
        }

        void LiiklusKaader()
        {
            if (pkOn) ParkKaader(CamRig.I != null && CamRig.I.Cam != null ? CamRig.I.Cam.transform.position : Spawn);
            if (!lgOn) return; float dt = Mathf.Min(Time.deltaTime, .1f); lgKaader++;
            Vector3 cam3 = CamRig.I != null && CamRig.I.Cam != null ? CamRig.I.Cam.transform.position : Spawn; var cam = new Vector2(cam3.x, cam3.z);
            if (lgA.Count < LG_N && lgKaader % 4 == 0) { var uus = LgLoo(); if (uus != null) lgA.Add(uus); } // ühe auto kaupa, et käivitus ei hangi
            lgT -= dt; bool taasta = lgT <= 0; if (taasta) lgT = 1f;
            var pl = new Vector2(LiiklusMangija.x, LiiklusMangija.z); bool plOn = LiiklusMangija.y > -1e4f; int peeneid = 0;
            foreach (var c in lgA)
            {
                if (!c.aktiivne || (taasta && (c.xz - cam).sqrMagnitude > 230 * 230)) { if (taasta && !LgPane(c, cam)) { c.go.SetActive(false); c.aktiivne = false; } if (!c.aktiivne) continue; }
                // takistus ees: auto, mängija, ristmiku eesõigus
                float vaba = 99; var h = c.dir;
                foreach (var o in lgA)
                {
                    if (o == c || !o.aktiivne) continue; var d = o.xz - c.xz; float ees = Vector2.Dot(d, h); if (ees < .3f || ees > 14) continue;
                    if (c.vaim > 0 && ees > 3) continue; if (Mathf.Abs(d.x * h.y - d.y * h.x) < 1.9f) vaba = Mathf.Min(vaba, ees - (c.pik + o.pik) * .5f - .5f);
                }
                if (plOn) { var d = pl - c.xz; float ees = Vector2.Dot(d, h); if (ees > 0 && ees < 18 && Mathf.Abs(d.x * h.y - d.y * h.x) < 1.8f) vaba = Mathf.Min(vaba, ees - 3.2f); }
                vaba = Mathf.Min(vaba, LgAnna(c));
                float siht = c.vMax * Mathf.Clamp01((vaba - 1.2f) / 9f); if (vaba < 1.5f) siht = 0;
                c.v = Mathf.MoveTowards(c.v, siht, (siht > c.v ? 2.6f : 9f) * dt);
                if (c.v < .2f) { c.seisT += dt; if (c.seisT > 4) { c.vaim = 3; c.seisT = 0; } } else c.seisT = 0; if (c.vaim > 0) c.vaim -= dt;
                c.u += c.v * dt; int kaitseks = 0; while (c.u >= c.L && kaitseks++ < 4) { c.u -= c.L; LgJargmine(c); if (!c.aktiivne) break; }
                if (!c.aktiivne) { c.go.SetActive(false); continue; }
                var right = new Vector2(c.edir.y, -c.edir.x); var tgt = lgN[c.a] + c.edir * Mathf.Min(c.u, c.L) + right * c.lane;
                float k = 1 - Mathf.Exp(-10f * dt); c.xz = Vector2.Lerp(c.xz, tgt, k); c.dir = Vector2.Lerp(c.dir, c.edir, 1 - Mathf.Exp(-7f * dt)).normalized;
                float y = Ground(new Vector3(c.xz.x, 0, c.xz.y)) + .05f; var tr = c.go.transform; tr.position = new Vector3(c.xz.x, y, c.xz.y);
                tr.rotation = Quaternion.LookRotation(new Vector3(-c.dir.y, 0, c.dir.x), Vector3.up); // KuresAuto: kohalik +X = sõidusuund
                if (c.rv != null && c.peen != null && c.peen.activeInHierarchy) LgRattad(c, dt);
                float dist = (c.xz - cam).magnitude; bool nah = dist < 230; if (c.go.activeSelf != nah) c.go.SetActive(nah);
                bool peen = dist < 50 && peeneid < 10; if (peen) peeneid++;
                if (c.kauge != null) { if (c.peen.activeSelf != peen) c.peen.SetActive(peen); if (c.kauge.activeSelf == peen) c.kauge.SetActive(!peen); }
            }
        }
    }
}
