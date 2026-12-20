// Kuressaare rahvas (O-310): Tripo tegelased (tools/tripo/tripo_unity.py) linnas oma ameti järgi – turul müüjad, raekoja platsil linlased,
// pargis lapsed ja vanaisa, linnuse juures giidid, rannas ja sadamas mereinimesed, jõuluajal kuuse juures jõuluvana ja päkapikk.
// Mudel laaditakse alles siis, kui kaamera on lähemal kui 90 m (telefon: ~10k kolmnurka ja 1 tekstuur tegelase kohta); kaugel on keha peidus (Loomake).
// Müüjad seisavad, teised jalutavad paar meetrit kodukoha ümber; Klotsu lähedal vaatavad teda. Jõuluasjad: kivilõvid raekoja ukse kõrval,
// ehitud kuusk, lumememm, turulettidel piparkoogimaja, küünlasild, suss ja ehted (küünlad ja kuusetuled helendavad õhtul).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public partial class KuresLugu
    {
        class Elanik { public string Id; public Vector3 Kodu, Vaata; public float R, T; public Loomake L; }
        readonly List<Elanik> rahvas = new List<Elanik>(); GameObject rahvasGo; int rahvasI;
        /// koht → elanikud (lugu_*.json tegelased ja jõuluturu müüjad on mujal)
        static readonly string[][] RAHVAS =
        {
            new[] { "turg", "aadu", "ilse", "sulev", "mirr", "kaie", "albert", "anni", "erik" },
            new[] { "plats", "mihkel", "liina", "tiksu", "vikki", "kalju", "juhan", "noop", "liisu", "helga", "hendrik", "kadri", "kaarel", "epp", "tiit", "ulo", "toomas", "lenna" },
            new[] { "pagar", "kerli" },
            new[] { "park", "oskar", "lilli", "mia", "mirtel", "teele", "lotte", "leida", "ants", "sammu", "sarts", "oo", "piia", "helmi", "kalle", "karbik", "kaur", "kiir", "kiku", "kilpkonn" },
            new[] { "linnus", "nora", "kart", "aare", "kirke", "komps", "kusti", "laine", "liis" },
            new[] { "kodu", "tarmo", "ragnar", "raimo" },
            new[] { "rand", "helge", "saara", "merle", "mart", "momo", "olev", "oliivia" },
            new[] { "sadam", "rein", "partel", "paula", "peep", "peeter", "priit" },
            new[] { "kuusk", "jouluvana", "pakapikk" },
            new[] { "lossipark", "haru", "ilmar", "jaagup", "joonas", "juku", "kalev" },
            new[] { "tallinna", "raul", "riin", "rin", "ruubi", "sade", "sammalmomm" },
            new[] { "lossi", "signe", "siim", "silvi", "taevakivi", "tomo", "udu" },
            new[] { "kirik", "udutuk", "uku", "valdur", "vello", "vihur" },
        };
        static readonly HashSet<string> SEISAB = new HashSet<string> { "aadu", "ilse", "sulev", "mirr", "kaie", "liina", "tiksu", "jouluvana", "pakapikk", "oo", "ants" };

        void RahvasAlgus()
        {
            if (Env.Hide("rahvas")) return;
            rahvasGo = new GameObject("rahvas"); rahvasGo.transform.SetParent(transform, false); rahvas.Clear();
            string pk; var puha = PuhaNyyd(out pk); bool joulud = puha != null && puha.Id == "joulud";
            foreach (var rida in RAHVAS)
            {
                Vector3 c; float hajuv = 3.2f;
                switch (rida[0])
                {
                    case "turg": c = On(new Vector3((TURG_A.x + TURG_B.x) * .5f, 0, (TURG_A.y + TURG_B.y) * .5f) - Vector3.Cross(Vector3.up, U.Flat(new Vector3(TURG_B.x - TURG_A.x, 0, TURG_B.y - TURG_A.y)).normalized) * 6); hajuv = 4f; break;
                    case "plats": c = UKS_C + UKS_N * 16; hajuv = 5.5f; break;
                    case "pagar": c = pagarP + new Vector3(2.5f, 0, -2.5f); break;
                    case "park": c = kiikP != Vector3.zero ? kiikP : tammP; hajuv = 5f; break;
                    case "linnus": var lv = S.LinnuseVarav(14); c = new Vector3(lv.x, 0, lv.y); break;
                    case "kodu": c = koduP + new Vector3(3, 0, 2); break;
                    case "rand": c = randP != Vector3.zero ? randP : new Vector3(RAND_C.x, 0, RAND_C.y); break;
                    case "sadam": c = new Vector3(SADAM_C.x, 0, SADAM_C.y); break;
                    case "kuusk": if (!joulud) continue; c = KuuskKoht(); hajuv = 6.5f; break;
                    case "lossipark": c = new Vector3(-285, 0, -505); hajuv = 6f; break;   // väljakul oli neid juba palju (FPS)
                    case "tallinna": c = new Vector3(24, 0, 36); hajuv = 5f; break;   // 13.12 uued elanikud hajali (üle 70 m jäävad peitu → FPS)
                    case "lossi": c = new Vector3(-74, 0, -96); hajuv = 5f; break;
                    case "kirik": c = new Vector3(66, 0, 100); hajuv = 5f; break;
                    default: continue;
                }
                for (int i = 1; i < rida.Length; i++)
                {
                    string id = rida[i]; if (hahmud.ContainsKey(id)) continue; var g9 = Glb.Load(Loomake.TripoNimi(id), true); if (g9 == null) continue; g9.Soojenda();   // O-345
                    float a = i * 2.39996f, d = hajuv + 1.6f * Mathf.Sqrt(i); var q = new Vector2(c.x + Mathf.Cos(a) * d, c.z + Mathf.Sin(a) * d);
                    if (UksJuures(q)) { var u = (q - new Vector2(UKS_C.x, UKS_C.z)).normalized; q = new Vector2(UKS_C.x, UKS_C.z) + u * 8; } // raekoja uks ja kivilõvid jäävad vabaks
                    var p = On(S.Vaba(q, .9f)); if ((p - new Vector3(q.x, p.y, q.y)).sqrMagnitude > 25 * 25) continue; // vaba kohta lähedal pole
                    rahvas.Add(new Elanik { Id = id, Kodu = p, Vaata = c, R = SEISAB.Contains(id) ? 0 : 2.6f, T = Random.Range(2f, 8f) });
                    if (id == "pakapikk") { var f = U.Flat(c - p).normalized; var kq = p + Vector3.Cross(Vector3.up, f) * 1.1f; TripoEse("pakapiku_kott", rahvasGo.transform, On(S.Vaba(new Vector2(kq.x, kq.z), .4f)), f, .95f); }
                }
            }
            Debug.Log("[K] rahvas " + rahvas.Count + " elanikku" + (joulud ? " (jõulud)" : ""));
            TripoEsemed(joulud);
        }
        bool UksJuures(Vector2 q) { return (q - new Vector2(UKS_C.x, UKS_C.z)).sqrMagnitude < 7.5f * 7.5f; }
        /// loos sama tegelane (lugu_*.json) → linnaelanik peitu, et teda kaks ei oleks
        void RahvasPeida(string id) { foreach (var e in rahvas) if (e.Id == id) { if (e.L != null) e.L.gameObject.SetActive(false); e.Id = "_" + id; } }

        void RahvasKaader(Vector3 kp)
        {
            if (rahvas.Count == 0) return; var cam = CamRig.I != null ? CamRig.I.Cam.transform.position : kp;
            for (int k = 0; k < 3; k++)
            {
                var e = rahvas[rahvasI = (rahvasI + 1) % rahvas.Count]; if (e.Id[0] == '_') continue;
                if (e.L == null)
                {   // 1 mudel kaadris: laadimine ~30–60 ms
                    if ((cam - e.Kodu).sqrMagnitude > 90 * 90) continue;
                    e.L = Loomake.Make(e.Id, rahvasGo.transform, e.Kodu, U.Yaw(U.Flat(e.Vaata - e.Kodu))); e.L.Ground = q => H(q); e.L.name = "elanik_" + e.Id; e.L.Linnaelanik = true; break;
                }
                float dk = (e.L.Pos - kp).sqrMagnitude; e.L.Look = dk < 7 * 7 ? K.transform : null;
                if (e.R > 0 && !e.L.Busy && Time.time > e.T && dk > 2.5f * 2.5f)
                {
                    e.T = Time.time + Random.Range(5f, 13f); var r = Random.insideUnitCircle * e.R; var q = e.Kodu + new Vector3(r.x, 0, r.y);
                    if (S.Walk(q) && !UksJuures(new Vector2(q.x, q.z)) && !S.AutoTeel(new Vector2(q.x, q.z)) && S.VabaJoon(e.L.Pos + Vector3.up, q + Vector3.up, .4f) >= Vector3.Distance(e.L.Pos, q) - .05f) e.L.GoTo(On(q), Random.Range(.9f, 1.3f));
                }
            }
        }
        bool RahvasEes(Vector3 p, Vector3 k)
        {
            foreach (var e in rahvas)
            {
                if (e.L == null || !e.L.gameObject.activeInHierarchy) continue; var c = e.L.Pos; float d1 = (new Vector2(p.x - c.x, p.z - c.z)).sqrMagnitude, d0 = (new Vector2(k.x - c.x, k.z - c.z)).sqrMagnitude;
                if (d1 < .9f * .9f && d1 < d0) return true;
            }
            return false;
        }

        // ---------- Tripo esemed ----------
        GameObject tripoEsemed; readonly List<Material> tripoTuled = new List<Material>();
        GameObject TripoEse(string nimi, Transform parent, Vector3 p, Vector3 fwd, float h, bool vari = true)
        {
            var g = Glb.Load(nimi + "_tripo", true); if (g == null) return null;
            var go = g.Spawn(parent, nimi, h); go.transform.position = p; go.transform.rotation = Quaternion.LookRotation(U.Flat(fwd).sqrMagnitude > 1e-4f ? U.Flat(fwd) : Vector3.forward);
            var an = go.GetComponent<GlbAnim>(); if (an != null) Destroy(an);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = vari ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = true; }
            return go;
        }
        /// helendavad täpid mudeli pinnal (kuusetuled) või kõrgeimatel tippudel (küünlaleegid); õhtul säravad (PuhadKaader)
        void Helendus(GameObject go, int n, Color c, float r, bool tipud, int seed)
        {
            var mf = go.GetComponentInChildren<MeshFilter>(); if (mf == null) return; var m = mf.sharedMesh; var v = m.vertices; var nn = m.normals; var tf = mf.transform; var rnd = new System.Random(seed); var kb = new KB { Solid = false };
            if (tipud)
            {   // küünlad: kõrgeim punkt igas x-lahtris
                var b = m.bounds; int cells = n; var best = new int[cells]; for (int i = 0; i < cells; i++) best[i] = -1;
                for (int i = 0; i < v.Length; i++) { int cI = Mathf.Clamp((int)((v[i].x - b.min.x) / Mathf.Max(1e-4f, b.size.x) * cells), 0, cells - 1); if (best[cI] < 0 || v[i].y > v[best[cI]].y) best[cI] = i; }
                foreach (var i in best) if (i >= 0 && v[i].y > b.min.y + b.size.y * .55f) { var wp = tf.TransformPoint(v[i]); kb.Ball(go.transform.InverseTransformPoint(wp) + Vector3.up * r / go.transform.lossyScale.y * .6f, new Vector3(r * .6f, r, r * .6f) / go.transform.lossyScale.y, 5, KC.Vaht); }
            }
            else for (int k = 0, katse = 0; k < n && katse < n * 20; katse++)
                {   // külgpinnal (mitte ülemisel/alumisel pinnal), veidi väljas
                    int i = rnd.Next(v.Length); if (nn.Length == v.Length && Mathf.Abs(nn[i].y) > .75f) continue;
                    var wp = tf.TransformPoint(v[i] + (nn.Length == v.Length ? nn[i] * .01f : Vector3.zero)); kb.Ball(go.transform.InverseTransformPoint(wp), Vector3.one * r, 4, KC.Vaht); k++;
                }
            var t = kb.Go("tuled", go.transform); var mat = PuhaTuli(c); t.GetComponent<Renderer>().sharedMaterial = mat; t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        void TripoEsemed(bool joulud)
        {
            if (tripoEsemed != null) Destroy(tripoEsemed); tripoEsemed = new GameObject("tripo_esemed"); tripoEsemed.transform.SetParent(transform, false);
            // raekoja kivilõvid (aastaringselt) ukse kõrval, nägu platsi poole
            var de = Vector3.Cross(Vector3.up, UKS_N);
            for (int s = -1; s <= 1; s += 2) { var q = UKS_C + UKS_N * 1.6f + de * s * 2.7f; var p = On(S.Vaba(new Vector2(q.x, q.z), .5f, true)); if (TripoEse(s < 0 ? "kivilovi_v" : "kivilovi_p", tripoEsemed.transform, p, UKS_N, 1.7f) != null) S.Takistus(p.x, p.z, .8f, 3); }
        }
        /// jõuluturu letile: müüdavad asjad (O-310)
        void TurgEsemed(Transform par, Vector3 b, Vector3 f, int i)
        {
            string[] asi = { "piparkoogimaja", "kuunlasild", "suss", "ehted" }; float[] h = { .75f, .5f, .4f, .45f };
            int k = i % asi.Length; var s = Vector3.Cross(Vector3.up, f); var top = b + Vector3.up * 1.02f * LETT_K;
            var go = TripoEse(asi[k], par, top + s * .5f * LETT_K, f, h[k] * LETT_K, false);
            if (go != null && asi[k] == "kuunlasild") Helendus(go, 7, new Color(1, .75f, .35f), .035f, true, 3);
        }
        /// ehitud jõulukuusk Tripo mudelist (14 m) + tuled; false → vana koodikuusk
        bool TripoKuusk(Vector3 p)
        {
            var go = TripoEse("kuusk_suur", puhadGo.transform, p, Vector3.forward, 14.5f); if (go == null) return false; go.name = "joulukuusk";
            Helendus(go, 160, new Color(1, .86f, .5f), .16f, false, 11);
            var ehted = new GameObject("ehted"); ehted.transform.SetParent(puhadGo.transform, false); // robot: kuusk ehitud
            return true;
        }
        void Lumememm(Vector3 c)
        {
            var lm = TripoEse("lumememm", puhadGo.transform, On(S.Vaba(new Vector2(c.x + 6.5f, c.z - 4f), 1f, true)), U.Flat(UKS_C - c), 2.1f); if (lm != null) { var lp = lm.transform.position; S.Takistus(lp.x, lp.z, .9f); }
        }

        // ---------- robot: -seq kuresrahvas ----------
        public bool RahvasRobot;
        /// roboti lähivõte: kaamera suund, kus puud/majad ei varja (proovib pöördeid), ees seisjad korraks peitu
        readonly List<GameObject> robotPeidus = new List<GameObject>();
        IEnumerator Foto(string nimi, Vector3 siht, Vector3 f, float d, float y, float fov, GameObject jata, float oota = .8f)
        {
            f = U.Flat(f).sqrMagnitude > 1e-4f ? U.Flat(f).normalized : Vector3.forward; var cam = siht + f * d + Vector3.up * y;
            foreach (var a in new[] { 0, 35, -35, 70, -70, 110, -110, 150, -150, 180 })
            {
                var q = siht + Quaternion.Euler(0, a, 0) * f * d + Vector3.up * y;
                if (S.Walk(q) && S.VabaJoon(siht + Vector3.up * y * .6f, q, .3f) >= Vector3.Distance(siht + Vector3.up * y * .6f, q) - .1f) { cam = q; break; }
            }
            var gos = new List<GameObject>(); foreach (var e in rahvas) if (e.L != null) gos.Add(e.L.gameObject); foreach (var h in hahmud.Values) if (h != null && (h.C != null || h.L != null)) gos.Add(h.gameObject); if (Ber != null) gos.Add(Ber.gameObject);
            Vector2 a2 = new Vector2(cam.x, cam.z), ab = new Vector2(siht.x, siht.z) - a2;
            foreach (var g in gos)
            {
                if (g == null || g == jata || !g.activeInHierarchy) continue; var p = g.transform.position; var c = new Vector2(p.x, p.z);
                float t = Mathf.Clamp01(Vector2.Dot(c - a2, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                if (t < .9f && (a2 + ab * t - c).sqrMagnitude < 1.4f * 1.4f) { g.SetActive(false); robotPeidus.Add(g); }
            }
            Vaade(cam, siht + Vector3.up * y * .55f, fov); yield return new WaitForSeconds(oota); yield return Pilt(nimi);
            foreach (var g in robotPeidus) if (g != null) g.SetActive(true); robotPeidus.Clear();
        }

        /// O-327 kontroll: kõik tegelased kuuekaupa reas (lähivaade), seistes ja kõndides – riided peavad sobima ja liikuma kehaga
        IEnumerator Rivi()
        {
            var ids = Resources.LoadAll<TextAsset>("Glb").Select(t => t.name).Where(n => n.EndsWith("_tripo") && !n.EndsWith("_talv_tripo")).Select(n => n.Substring(0, n.Length - 6))
                .Where(n => n != "lohe" && !n.StartsWith("beriti")).Where(n => { var g = Glb.Load(n + "_tripo", true); return g != null && g.Clips.Count >= 5; }).OrderBy(n => n).ToList();
            var o = UKS_C + Vector3.up * 80; int talv = 0, rivi = 0;
            for (int b = 0; b < ids.Count; b += 6, rivi++)
            {
                var ms = new List<Loomake>();
                for (int i = 0; i < 6 && b + i < ids.Count; i++)
                {
                    var m = Loomake.Make(ids[b + i], transform, o + Vector3.right * (i - 2.5f) * 2.7f, 180); m.Ground = p => o.y; ms.Add(m); if (Loomake.TripoNimi(ids[b + i]).EndsWith("_talv_tripo")) talv++;
                    if (!m.Tripo) Vigu.Add("rivis pole Tripo mudelit: " + ids[b + i]);
                }
                Vaade(o + new Vector3(0, 2.6f, -15.5f), o + Vector3.up * 1.6f, 34); yield return new WaitForSeconds(1.2f); yield return Pilt("rivi_" + rivi.ToString("00"));
                foreach (var m in ms) m.Anim("Walk"); yield return new WaitForSeconds(.45f); yield return Pilt("rivi_" + rivi.ToString("00") + "_kond");
                foreach (var m in ms) if (m != null) Destroy(m.gameObject);
                yield return null;
            }
            Debug.Log("[K] rivi: tegelasi " + ids.Count + ", talveriietes " + talv);
            // jalajäljed pealtvaates: liikumise suund on pildil üles
            var d0 = Vector3.Cross(Vector3.up, UKS_N); var a0 = On(UKS_C + UKS_N * 12 - d0 * 6); rada = new List<Vector3> { a0, a0 + d0 * 12 }; Jaljed(a0); rada = null;
            var mid = a0 + d0 * 5.4f; Vaade(mid - d0 * 1.6f + Vector3.up * 7, mid, 42); yield return new WaitForSeconds(1.2f); yield return Pilt("jaljed");
        }

        IEnumerator RahvasRobotKaik()
        {
            yield return new WaitForSeconds(7); hud.Sub(""); aegRobotFaas = 1;
            if (Env.On("rivi327")) { yield return Rivi(); yield break; }
            if (rahvas.Count < 30) Vigu.Add("linnas elanikke vähe: " + rahvas.Count);
            foreach (var id in new[] { "leopold", "muhv", "tuuli", "leeni", "hoiu", "ken", "kustav", "mari", "rasmus" })
            {
                LoheViil.Hahm h; if (!hahmud.TryGetValue(id, out h)) { Vigu.Add("tegelane puudub: " + id); continue; }
                bool tr = h.C != null ? h.C.GetComponentInChildren<SkinnedMeshRenderer>(true) != null && h.C.GetComponentsInChildren<SkinnedMeshRenderer>(true)[0].sharedMesh.vertexCount > 3000 : h.L != null && h.L.Tripo;
                if (!tr) Vigu.Add("pole Tripo mudelit: " + id);
            }
            var pc = UKS_C + UKS_N * 12; K.Teleport(On(S.Vaba(new Vector2(pc.x, pc.z), 1f)), U.Yaw(-UKS_N)); yield return new WaitForSeconds(4);
            int laetud = 0; foreach (var e in rahvas) if (e.L != null) laetud++; Debug.Log("[K] rahvas: laetud " + laetud + "/" + rahvas.Count);
            if (laetud < 10) Vigu.Add("platsi ümber laetud elanikke vähe: " + laetud);
            var de = Vector3.Cross(Vector3.up, UKS_N);
            Vaade(UKS_C + UKS_N * 34 + de * 10 + Vector3.up * 9, UKS_C + UKS_N * 12 + Vector3.up * 1.5f, 58); yield return new WaitForSeconds(1.5f); yield return Pilt("rahvas_plats");
            yield return Foto("rahvas_kivilovid", UKS_C + UKS_N * 1.6f, UKS_N + de * .25f, 8, 2.6f, 55, null, 1);
            if (tripoEsemed == null || tripoEsemed.transform.childCount < 2) Vigu.Add("kivilõvisid pole");
            var lahim = rahvas.Where(e => e.L != null && e.L.Tripo).OrderBy(e => (e.L.Pos - K.transform.position).sqrMagnitude).Take(3).ToList();
            for (int i = 0; i < lahim.Count; i++)
            {
                var e = lahim[i]; var f = Quaternion.Euler(0, e.L.transform.eulerAngles.y, 0) * Vector3.forward; float hh = Loomake.TripoH(e.Id);
                yield return Foto("rahvas_" + e.Id, e.L.Pos, f, hh * 1.5f, hh * .75f, 50, e.L.gameObject);
            }
            if (lahim.Count > 0)
            {   // kõnd ja lehvitus animatsioonist
                var e = lahim[0]; e.L.GoTo(e.L.Pos + Vector3.right * 1.5f, 1f); yield return new WaitForSeconds(.4f); if (e.L.AnimNyyd != "Walk") Vigu.Add("kõnnil pole Walk: " + e.Id + " " + e.L.AnimNyyd);
                yield return new WaitForSeconds(2); e.L.Anim("Wave"); yield return new WaitForSeconds(.4f); if (e.L.AnimNyyd != "Wave") Vigu.Add("lehvitus ei mängi: " + e.Id);
                var f = Quaternion.Euler(0, e.L.transform.eulerAngles.y, 0) * Vector3.forward; float hh = Loomake.TripoH(e.Id); yield return Foto("rahvas_lehvitab", e.L.Pos, f, hh * 1.6f, hh * .75f, 50, e.L.gameObject, .5f);
            }
            foreach (var id in new[] { "leopold", "kustav", "ken" })
            {
                LoheViil.Hahm h; if (!hahmud.TryGetValue(id, out h)) continue; h.gameObject.SetActive(true); var hp = h.Pos; K.Teleport(On(S.Vaba(new Vector2(hp.x + 3, hp.z + 3), 1f)), 0); yield return new WaitForSeconds(1.2f);
                var f = Quaternion.Euler(0, h.gameObject.transform.eulerAngles.y, 0) * Vector3.forward; yield return Foto("rahvas_lugu_" + id, hp, f, 5, 3.2f, 50, h.gameObject);
            }
            var park = rahvas.FirstOrDefault(e => e.Id == "oskar" || e.Id == "lilli"); if (park != null)
            {
                K.Teleport(On(S.Vaba(new Vector2(park.Kodu.x + 4, park.Kodu.z), 1f)), 0); yield return new WaitForSeconds(3); var c = park.Vaata;
                Vaade(c + new Vector3(16, 8, 16), c + Vector3.up, 60); yield return new WaitForSeconds(1.2f); yield return Pilt("rahvas_park");
            }
            var turg = rahvas.FirstOrDefault(e => e.Id == "aadu"); if (turg != null)
            {
                K.Teleport(On(S.Vaba(new Vector2(turg.Kodu.x + 4, turg.Kodu.z), 1f)), 0); yield return new WaitForSeconds(3); var c = turg.Kodu;
                Vaade(c + new Vector3(10, 5, 10), c + Vector3.up * 1.5f, 60); yield return new WaitForSeconds(1.2f); yield return Pilt("rahvas_turg");
            }
            // jõulud: ehitud kuusk (Tripo) päeval ja õhtul, letiasjad, lumememm
            string v0; PuhaNyyd(out v0); puhaKuup = new System.DateTime(2026, 12, 6); string v; PuhaNyyd(out v); var lipp0 = PS("lipp_kuusk"); PSet("lipp_kuusk", v); PuhadUuenda(); yield return new WaitForSeconds(2);
            var kk = KuuskKoht(); K.Teleport(On(S.Vaba(new Vector2(kk.x + 9, kk.z - 9), 1f)), 0); yield return new WaitForSeconds(3);
            var kt = puhadGo.transform.Find("joulukuusk"); if (kt == null || kt.GetComponentInChildren<MeshFilter>() == null || kt.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount < 3000) Vigu.Add("ehitud kuusk pole Tripo mudel");
            if (puhadGo.transform.Find("lumememm") == null) Vigu.Add("lumememme pole");
            var dn = U.Flat(kk - new Vector3(-24, 0, -22)).normalized; Vaade(kk - dn * 30 + Vector3.up * 9, kk + Vector3.up * 6, 58); yield return new WaitForSeconds(1.2f); yield return Pilt("rahvas_kuusk");
            if (Env.On("kuuskvaade")) { var kc = new[] { new Vector3(-30, 11, -5), new Vector3(-45, 11, -5), new Vector3(-40, 11, -18), new Vector3(-35, 9, -10) }; for (int q = 0; q < kc.Length; q++) { Vaade(kc[q], q == 3 ? new Vector3(-8, 4, 40) : new Vector3(-17, 5, 42), 50); yield return new WaitForSeconds(1f); yield return Pilt("rahvas_kuusk_kaam" + q); } } // 12.12 Saarte Hääle veebikaamera vaate otsimine
            var jv = rahvas.FirstOrDefault(e => e.Id == "jouluvana" && e.L != null); if (jv != null) { var f = U.Flat(kk - jv.L.Pos).normalized; yield return Foto("rahvas_jouluvana", jv.L.Pos, f, 6, 2.9f, 55, jv.L.gameObject); }
            if (turuKohad.Count > 0) { var tk = turuKohad[0]; var tn = U.Flat(kk - tk).normalized; yield return Foto("rahvas_lett", tk, tn, 4, 2.6f, 55, null, 1); }
            aegRobotFaas = 4; yield return new WaitForSeconds(4); Vaade(kk - dn * 30 + Vector3.up * 9, kk + Vector3.up * 6, 58); yield return new WaitForSeconds(1.2f); yield return Pilt("rahvas_kuusk_oo");
            if (turuKohad.Count > 1) { var tk = turuKohad[1]; var tn = U.Flat(kk - tk).normalized; yield return Foto("rahvas_kuunlad_oo", tk, tn, 3.5f, 2.4f, 55, null, 1); }
            aegRobotFaas = 1; PSet("lipp_kuusk", lipp0); puhaKuup = null; PuhadUuenda(); yield return new WaitForSeconds(1);
            // Beriti (kera ja pahur pikk) ja lohepoeg
            var bp = On(S.Vaba(new Vector2(K.transform.position.x + 3, K.transform.position.z + 2), .6f)); if (Ber == null) { Ber = Beriti.Make(transform, bp); Ber.Ground = q => H(q); Ber.Walkable = S.Walk; } else Ber.Teleport(bp);
            yield return new WaitForSeconds(1); yield return Foto("rahvas_beriti", Ber.transform.position, new Vector3(1, 0, 1), 4.2f, 1.4f, 50, Ber.gameObject, .6f);
            if (!Ber.Pahur(true)) Vigu.Add("Beriti pikk mudel puudub"); yield return Foto("rahvas_beriti_pahur", Ber.transform.position, new Vector3(1, 0, 1), 5.5f, 2.6f, 55, Ber.gameObject, .6f); Ber.Pahur(false); Ber.gameObject.SetActive(false);
            var lo = LoheKaasa(true); yield return new WaitForSeconds(1); var lp = lo.Pos; var ld = U.Flat(lp - K.transform.position); yield return Foto("rahvas_lohe", lp, Quaternion.Euler(0, 60, 0) * ld, 3.5f, 1.3f, 50, lo.gameObject, .6f);
            if (lo.C == null || lo.C.A == null || lo.C.A.Len("Fly") <= 0) Vigu.Add("lohel pole Fly"); else { lo.C.A.Play("Fly", .2f, true, .8f); yield return new WaitForSeconds(.2f); yield return Foto("rahvas_lohe_lend", lp, Quaternion.Euler(0, 60, 0) * ld, 3.5f, 1.3f, 50, lo.gameObject, .5f); }
            Tagasi(); aegRobotFaas = -1;
        }
    }
}
