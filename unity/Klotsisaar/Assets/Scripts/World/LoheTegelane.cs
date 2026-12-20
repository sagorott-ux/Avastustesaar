// Lohesaare loo tegelased (lugu.json, lõim „Kirjuta Lohesaare lugu ja repliigid“): ajutised klotsikujud, kuni Tripo mudelid tulevad (lõim „Valmista tegelased Unitysse“).
// Igal liigil oma tunnus: Leeni kaelkirjak (pikk kael, täpid, prillid, lilla vest), Tõnu kobras (oranž kiiver, lai saba, tööriistavöö), Muhv karu (pagarimüts, valge põll),
// Tuuli jänes (pikad kõrvad, sinine jakk, kott), Elli siil (okkad, kollane kampsun), Vana Kilpkonn (kilp seljas, latern, turukott).
// Liigub GoTo-ga sihtpunkti (kõnni-õõtsumine), muidu hingab ja vaatab Klotsu poole.
using UnityEngine;

namespace Klotsi
{
    public class Loomake : MonoBehaviour
    {
        public string Id; public System.Func<Vector3, float> Ground = p => 0; public Transform Look;
        /// O-320 (Ott 12.12: „tegelased lähevad üksteise sisse“): kõik tegelased nimekirjas; igaüks hoiab teistest raadiuse jagu eemale (kõndija annab teed)
        static readonly System.Collections.Generic.List<Loomake> koik = new System.Collections.Generic.List<Loomake>(); public static int KattubMax; static float kattT;
        void OnEnable() { if (!koik.Contains(this)) koik.Add(this); } void OnDisable() { koik.Remove(this); }
        float Raadius { get { return Mathf.Clamp(h * .17f, .3f, .75f); } }
        void Lahku(float dt)
        {
            float r = Raadius;
            foreach (var o in koik)
            {
                if (o == this || !o.isActiveAndEnabled) continue; float dx = pos.x - o.pos.x, dz = pos.z - o.pos.z, m = r + o.Raadius, d2 = dx * dx + dz * dz; if (d2 >= m * m) continue;
                float d = Mathf.Sqrt(d2); if (d < .01f) { float a = (GetInstanceID() & 1023) * .37f; dx = Mathf.Cos(a); dz = Mathf.Sin(a); d = 1; }
                float osa = going == o.going ? .5f : going ? 1f : 0f; if (osa <= 0) continue; float nihe = Mathf.Min((m - Mathf.Min(d, m)) * osa, 2.5f * dt + (m - d) * .2f);
                pos.x += dx / d * nihe; pos.z += dz / d * nihe;
            }
        }
        public static void KattubMoot() { if (Time.time < kattT) return; kattT = Time.time + 1; int n = 0; for (int i = 0; i < koik.Count; i++) for (int j = i + 1; j < koik.Count; j++) { var a = koik[i]; var b = koik[j]; if (!a.isActiveAndEnabled || !b.isActiveAndEnabled) continue; float m = (a.Raadius + b.Raadius) * .7f; if ((new Vector2(a.pos.x - b.pos.x, a.pos.z - b.pos.z)).sqrMagnitude < m * m) n++; } KattubMax = Mathf.Max(KattubMax, n); }
        Vector3 pos, goal; bool going; float spd, yaw, t, h, cs, ysiht = float.NaN; System.Action done; Transform body; // O-317: cs – kiirendus/aeglustus, ysiht – sujuv pööre
        // O-310 Tripo mudel (Kuressaares): luustik + animatsioon; kaugel (> 70 m) keha peidus (telefon: 10k kolmnurka tegelase kohta)
        GlbAnim anim; string oneShot; public bool Linnaelanik; bool variKinni; float oneT, kaugT, tegT, terT; /* O-312: tegT – järgmine omaette tegevus, terT – viimane tervitus */ public bool Tripo { get { return anim != null; } } public string AnimNyyd { get { return anim != null ? anim.Current : ""; } }
        /// O-318 (Ott 11.12: „erinevad riided ja aksessuaarid“): kõvad esemed luu lapseks (Tripo lõime kinnitus.json: luu, nihe glTF-teljestikus, mõõt); talv → mütsid ja sallid. Madala kaelaluuga rigid (leopold .24, kustav .44, lilli .42) ilma kaela-esemeteta – lips jäi kõhule
        static readonly System.Collections.Generic.Dictionary<string, string[]> ESEMED = new System.Collections.Generic.Dictionary<string, string[]> {
            { "tonu", new[] { "kiiver", "toovoo" } }, { "muhv", new[] { "kokamyts" } }, { "tuuli", new[] { "postimyts", "oakott" } }, { "august", new[] { "oleymts" } },
            { "hoiu", new[] { "kikilips" } }, { "salme", new[] { "traatprillid" } }, { "ken", new[] { "korvaklapid" } },
            { "jouluvana", new[] { "joulumyts" } }, { "pakapikk", new[] { "joulumyts" } }, { "mari", new[] { "talvemyts", "sall" } }, { "rasmus", new[] { "seljakott" } },
            { "oskar", new[] { "seljakott" } }, { "lotte", new[] { "talvemyts" } } };
        static System.Collections.Generic.List<object> kinnitus; public static int Hooaeg = -1;
        static readonly string[] MADALKAEL = { "leopold", "kustav", "lilli", "ants", "kaarel", "ruudi", "aili" }; // kaelaluu < 45 % kõrgusest – esemed jäid kõhule
        static readonly string[] ILMA_MYTSITA = { "kalju", "sammalmomm", "taevakivi", "august", "jouluvana", "pakapikk" };
        public static int EsemeidKokku;
        static void Esemed(string id, GlbAnim an)
        {
            string[] ee; if (an == null) return; if (!ESEMED.TryGetValue(id, out ee)) ee = new string[0];
            bool omaTalv = TripoNimi(id).EndsWith("_talv_tripo");   // sall ja müts on juba mudelis
            if (omaTalv) ee = System.Array.FindAll(ee, e => e != "sall" && e != "talvemyts" && e != "korvaklapid");
            if (!omaTalv && !Env.Hide("talv320") && Talv && System.Array.IndexOf(MADALKAEL, id) < 0 && System.Array.IndexOf(ILMA_MYTSITA, id) < 0)
            {   // O-320 (Ott 12.12: „riideesemed puudu või ei vasta ilmale“): talvel müts ja sall neile, kel neid pole
                var l = new System.Collections.Generic.List<string>(ee); bool pea = false, kael = false; foreach (var e in ee) { if (e.Contains("myts") || e == "kiiver" || e == "korvaklapid") pea = true; if (e == "sall" || e == "kikilips") kael = true; }
                if (!pea) l.Add("talvemyts"); if (!kael && (id.GetHashCode() & 1) == 0) l.Add("sall"); ee = l.ToArray();
            }
            if (ee.Length == 0) return;
            if (kinnitus == null) { var ta = Resources.Load<TextAsset>("Kures/kinnitus"); kinnitus = ta != null ? Json.Parse(ta.text) as System.Collections.Generic.List<object> : new System.Collections.Generic.List<object>(); }
            foreach (var e in ee)
            {
                object rida = null; foreach (var r in kinnitus) { if (Json.S(r, "ese") != e) continue; var k = Json.S(r, "kes"); if (k == id) { rida = r; break; } if (k == "*" && rida == null) rida = r; }
                if (rida == null) continue; var ln = Json.S(rida, "luu") ?? "head"; var luu = an.Bone(ln); if (luu != null && luu.name != ln) luu = null; /* vana (O-312) rig: teised luud */ var g = Glb.Load("ese_" + e, true); if (luu == null || g == null) continue;
                var go = g.Spawn(luu, "ese_" + e, 0, null, null, false, true); var n = Json.Fa(rida, "nihe"); var p = Json.Fa(rida, "poore"); float s = Json.F(rida, "mood", Json.F(rida, "mõõt", 1));
                go.transform.localPosition = n != null && n.Length == 3 ? new Vector3(-n[0], n[1], n[2]) : Vector3.zero; go.transform.localRotation = p != null && p.Length == 3 ? Quaternion.Euler(p[0], -p[1], -p[2]) : Quaternion.identity; go.transform.localScale = Vector3.one * s;
                var ga = go.GetComponent<GlbAnim>(); if (ga != null) Object.Destroy(ga); EsemeidKokku++;
            }
        }
        public static bool Talv { get { return (Hooaeg >= 0 ? Hooaeg : KuresLugu.Hooaeg(System.DateTime.Today.Month)) == 0; } }
        /// O-327 (Ott 12.12: „igaühel samad riided, ei vasta ilmale“): talvel tegelase oma talveriietega mudel, kui see on olemas (tools/tripo/riided_v3.py)
        public static string TripoNimi(string id) { if (id == "tonu2") id = "tonu"; return Talv && !Env.Hide("talv327") && Glb.Load(id + "_talv_tripo", true) != null ? id + "_talv_tripo" : id + "_tripo"; }
        static readonly System.Collections.Generic.HashSet<string> LAPSED = new System.Collections.Generic.HashSet<string> { "lotte", "rasmus", "mari", "ruudi", "oskar", "lilli", "mia", "mirtel", "teele" };
        /// mõõdud (O-270): Klotsu 2,3; täiskasvanu ~1,3–1,5× Klotsu pea; lapsed 2,0
        public static float TripoH(string id)
        {
            if (LAPSED.Contains(id)) return 2.0f;
            switch (id) { case "leeni": return 3.8f; case "muhv": return 3.75f; case "tiit": return 3.6f; case "tuuli": return 3.3f; case "tonu": case "tonu2": return 2.8f; case "kilpkonn": return 2.6f; case "elli": return 2.75f; case "lohe": return 1f; case "pakapikk": return 1.7f; case "jouluvana": return 3.4f; case "beriti_pikk": return 2.6f; case "beriti_kera": return 1f; case "noop": return 2.4f; case "hoiu": return 2.6f; }
            return 3.2f;
        }
        /// üks animatsioon (Talk, Wave, Happy), siis tagasi puhkusesse
        public void Anim(string clip) { if (anim != null && anim.Len(clip) <= 0 && clip != "Talk" && anim.Len("Talk") > 0 && System.Array.IndexOf(new[] { "Sad", "Angry", "Surprised", "Think", "Nod" }, clip) >= 0) clip = "Talk"; if (anim == null || anim.Len(clip) <= 0 || going) return; oneShot = clip; oneT = 0; anim.Play(clip, .15f, false); }
        public bool Busy { get { return going; } }
        public Vector3 Pos { get { return pos; } }

        public static Loomake Make(string id, Transform parent, Vector3 p, float yaw)
        {
            var go = new GameObject("tegelane_" + id); go.transform.SetParent(parent, false); var m = go.AddComponent<Loomake>(); m.Id = id; m.pos = p; m.yaw = yaw;
            m.body = new GameObject("keha").transform; m.body.SetParent(go.transform, false);
            var tg = KuresElanik.Sees ? Glb.Load(TripoNimi(id), true) : null;
            if (tg != null)
            {
                m.h = TripoH(id); var tgo = tg.Spawn(m.body, "tripo", m.h); m.anim = tgo.GetComponent<GlbAnim>(); m.anim.Play("Idle", 0); m.anim.Speed = Random.Range(.9f, 1.1f);
                if (!Env.Hide("esemed318")) Esemed(id, m.anim);
                foreach (var r in tgo.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                m.Place(); return m;
            }
            GameObject g; if (KuresElanik.Olemas(id)) g = KuresElanik.Tee(id, m.body, out m.h); else { var kb = new KB { Solid = false }; m.h = Build(kb, id); g = kb.Go("kuju", m.body); } g.transform.localPosition = Vector3.zero;
            // 26.11 (Ott: „Klotsu on laps, teised enamjaolt täiskasvanud“): Klotsu 2,3 → täiskasvanud ~3,3 (kaelkirjak 4,6), lapsed 2,0, lohepoeg 1,2
            float siht = id == "lotte" || id == "rasmus" || id == "mari" || id == "ruudi" ? 2.0f : id == "leeni" ? 3.8f : id == "tiit" ? 3.6f : 3.2f; // O-270: täiskasvanu ~1,3–1,5× Klotsu
            float sk = m.h > .1f ? siht / m.h : 1; g.transform.localScale = Vector3.one * sk; m.h *= sk;
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            m.Place(); return m;
        }
        public void GoTo(Vector3 p, float speed, System.Action d = null) { goal = p; going = true; spd = speed; done = d; oneShot = null; }
        public void Teleport(Vector3 p, float y) { pos = p; yaw = y; going = false; Place(); }
        void Update()
        {
            float dt = Time.deltaTime; t += dt;
            if (going)
            {
                var d = goal - pos; d.y = 0; float L = d.magnitude;
                if (L < .1f) { going = false; var cb = done; done = null; if (cb != null) cb(); }
                else { cs = Env.Hide("loomulik317") ? spd : Mathf.MoveTowards(cs, spd, spd * 2.5f * dt); pos += d / L * Mathf.Min(cs, L * 3) * dt; yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 8 * dt); }
            }
            else cs = 0;
            if (!going && !float.IsNaN(ysiht)) { yaw = Mathf.MoveTowardsAngle(yaw, ysiht, 240 * dt); if (Mathf.Abs(Mathf.DeltaAngle(yaw, ysiht)) < 1) ysiht = float.NaN; }
            if (anim != null && !Env.Hide("loomulik317")) { var kt = CamRig.I != null ? CamRig.I.Target : null; Vector3? la = null; if (Look != null) la = Look.position + Vector3.up * 1.2f; else if (kt != null && !going && (kt.position - pos).sqrMagnitude < 7 * 7) la = kt.position + Vector3.up * 1.1f; anim.LookAt = la; }
            else if (Look != null) { var d = Look.position - pos; d.y = 0; if (d.sqrMagnitude > .5f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 4 * dt); }
            if (!Env.Hide("lahku320")) Lahku(dt); KattubMoot();
            pos.y = Mathf.Lerp(pos.y, Ground(pos), 12 * dt); Place();
            if (anim != null)
            {
                if (oneShot != null) { oneT += dt; if (oneT > anim.Len(oneShot) + .05f) { oneShot = null; anim.Play("Idle", .25f); } }
                if (!Env.Hide("elav312")) Elav();
                if (Time.time > kaugT) { kaugT = Time.time + .5f + Random.value * .2f; var cam = Camera.main; float k2 = cam == null ? 0 : (cam.transform.position - pos).sqrMagnitude, kuni = Linnaelanik ? 40 : 70; bool lahedal = k2 < kuni * kuni; if (body.gameObject.activeSelf != lahedal) body.gameObject.SetActive(lahedal);
                    // O-329: linnaelanikke on üle 90 – kaugemal kui 14 m ilma varjuta ja peitu juba 45 m pealt (FPS)
                    if (Linnaelanik) { anim.Samm = k2 > 24 * 24 ? 3 : k2 > 12 * 12 ? 2 : 1; if (anim.Nahtav == null) anim.Nahtav = body.GetComponentInChildren<SkinnedMeshRenderer>(); }
                    bool vk = Linnaelanik && k2 > 14 * 14; if (lahedal && vk != variKinni) { variKinni = vk; foreach (var r in body.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = vk ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; } }
            }
        }
        /// O-312 (Ott 06.12: „tegelased on nagu kummitused … pole liikumist, tegevust, keha asendit ega emotsioone“): seistes teeb tegelane
        /// aeg-ajalt midagi omaette (vaatab ringi, paneb käed rinnale, naerab, plaksutab) ja lehvitab, kui Klotsu tuleb lähedale
        static readonly string[] OMAETTE = { "LookAround", "LookAround", "FoldArms", "FoldArms", "Laugh", "Clap", "Happy", "Think", "Think", "Nod", "Sleepy" }; // O-318: v2 klipid (puuduvad jäetakse vahele)
        /// O-318 (Ott 11.12: „emotsioonid loomulikuks ja ehedaks“): repliigi sisu järgi tundeklipp – rõõm, mure, üllatus, mõtlemine, pahameel; muidu rääkimine
        public static string Tunne(string s)
        {
            var l = (s ?? "").ToLowerInvariant();
            if (l.Contains("aitäh") || l.Contains("hurraa") || l.Contains("tore") || l.Contains("tubli") || l.Contains("jess") || l.Contains("super") || l.Contains("rõõm")) return "Happy";
            if (l.Contains("appi") || l.Contains("oh ei") || l.Contains("kadu") || l.Contains("katki") || l.Contains("kurb") || l.Contains("puudu") || l.Contains("ei leia")) return "Sad";
            if (l.Contains("pahane") || l.Contains("vihane") || l.Contains("sodi") || l.Contains("ära tee")) return "Angry";
            if (l.StartsWith("oi") || l.Contains("vau") || l.Contains("ohoo") || l.Contains("mis see")) return "Surprised";
            if (l.TrimEnd().EndsWith("?")) return "Think";
            if (l.StartsWith("jah") || l.StartsWith("just") || l.StartsWith("õige")) return "Nod";
            return "Talk";
        }
        public int Tegevusi;
        void Elav()
        {
            if (going || oneShot != null || !body.gameObject.activeSelf) return;
            var k = CamRig.I != null ? CamRig.I.Target : null;
            if (k != null && Time.time - terT > 40) { var d = k.position - pos; d.y = 0; if (d.sqrMagnitude < 4.5f * 4.5f && d.sqrMagnitude > 1) { terT = Time.time; if (Look == null) ysiht = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; Anim(Random.value < .7f || anim.Len("Nod") <= 0 ? "Wave" : "Nod"); Tegevusi++; return; } }
            if (tegT == 0) tegT = Time.time + Random.Range(2f, 12f);
            if (Time.time > tegT) { tegT = Time.time + Random.Range(8f, 18f); var c = OMAETTE[Random.Range(0, OMAETTE.Length)]; if (anim.Len(c) > 0) { Anim(c); Tegevusi++; } }
        }
        void Place()
        {
            transform.position = pos; transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (body == null) return;
            if (anim != null)
            {   // Tripo: kõnd animatsioonist (jalg ei libise: loomulik kiirus ~0,6 × kõrgus m/s)
                if (going) { bool jooks = spd > h * 1.0f; var wc = anim.Find(jooks ? "Run" : "Walk"); float nat = wc != null && wc.kiirus > .05f && !Env.Hide("elav312") ? wc.kiirus * h : h * (jooks ? 1.7f : .62f); anim.Play(jooks ? "Run" : "Walk", .2f, true, Mathf.Clamp(spd / nat, .5f, 2f)); }
                else if (oneShot == null && anim.Current != "Idle") anim.Play("Idle", .25f);
                return;
            }
            if (going) { body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(t * 9)) * .12f; body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 9) * 6); }
            else { body.localPosition = Vector3.zero; body.localRotation = Quaternion.identity; body.localScale = new Vector3(1, 1 + Mathf.Sin(t * 2.2f) * .02f, 1); }
        }

        // ---------- kujud (kohalikud, ees = +z) ----------
        static void Eyes(KB k, Vector3 c, float r, float sep)
        {
            for (int s = -1; s <= 1; s += 2) { k.Ball(c + new Vector3(s * sep, 0, r * .9f), new Vector3(.11f, .13f, .06f), 6, KC.Aar); k.Ball(c + new Vector3(s * sep, -.01f, r * .95f), new Vector3(.065f, .08f, .04f), 5, KC.Must); }
        }
        static float Build(KB k, string id)
        {
            switch (id)
            {
                case "leeni": // kaelkirjak
                    k.Ball(new Vector3(0, .75f, 0), new Vector3(.5f, .55f, .45f), 10, KC.LillKollane); for (int i = 0; i < 4; i++) k.Ball(new Vector3((i - 1.5f) * .25f, .85f + (i % 2) * .2f, .38f), new Vector3(.1f, .1f, .06f), 5, KC.Koor);
                    k.Box(new Vector3(-.36f, .6f, -.38f), new Vector3(.36f, 1.05f, .4f), KC.Katus3, KC.Katus3, false); // lilla vest
                    Lohesaar.Limb(k, new Vector3(0, 1.1f, .1f), new Vector3(0, 2.1f, .2f), .14f, .11f, KC.LillKollane, 7);
                    k.Ball(new Vector3(0, 2.25f, .25f), new Vector3(.27f, .24f, .34f), 9, KC.LillKollane); Eyes(k, new Vector3(0, 2.32f, .3f), .28f, .12f);
                    for (int s = -1; s <= 1; s += 2) { Lohesaar.Limb(k, new Vector3(s * .1f, 2.4f, .15f), new Vector3(s * .12f, 2.62f, .12f), .03f, .03f, KC.Koor, 4); k.Ball(new Vector3(s * .12f, 2.64f, .12f), Vector3.one * .05f, 4, KC.Koor); k.Box(new Vector3(s * .12f - .07f, 2.31f, .54f), new Vector3(s * .12f + .07f, 2.34f, .56f), KC.Kuld, KC.Kuld, false); }
                    for (int f = 0; f < 4; f++) Lohesaar.Limb(k, new Vector3(f < 2 ? -.22f : .22f, .4f, f % 2 == 0 ? -.15f : .2f), new Vector3(f < 2 ? -.24f : .24f, 0, f % 2 == 0 ? -.15f : .2f), .08f, .07f, KC.LillKollane, 5);
                    return 2.7f;
                case "tonu": // kobras
                    k.Ball(new Vector3(0, .55f, 0), new Vector3(.45f, .55f, .4f), 10, KC.PuitTume); k.Ball(new Vector3(0, .5f, .25f), new Vector3(.3f, .38f, .2f), 8, KC.Puit);
                    k.Box(new Vector3(-.4f, .3f, -.38f), new Vector3(.4f, .4f, .38f), KC.Koor, KC.Koor, false); // tööriistavöö
                    k.Ball(new Vector3(0, 1.2f, .05f), new Vector3(.32f, .3f, .3f), 9, KC.PuitTume); Eyes(k, new Vector3(0, 1.25f, .08f), .3f, .12f); k.Box(new Vector3(-.06f, 1.02f, .34f), new Vector3(.06f, 1.1f, .38f), KC.Aar, KC.Aar, false);
                    Dome(k, new Vector3(0, 1.32f, .03f), new Vector3(.34f, .22f, .34f), KC.Katus4); // oranž kiiver
                    k.Ball(new Vector3(0, .25f, -.55f), new Vector3(.25f, .06f, .4f), 7, KC.Must); // lai saba
                    return 1.6f;
                case "muhv": // karu pagar
                    k.Ball(new Vector3(0, .65f, 0), new Vector3(.55f, .65f, .5f), 10, KC.Koor); k.Box(new Vector3(-.4f, .3f, .3f), new Vector3(.4f, 1f, .48f), KC.Aar, KC.Aar, false); // põll
                    k.Ball(new Vector3(0, 1.4f, .05f), new Vector3(.38f, .35f, .35f), 9, KC.Koor); k.Ball(new Vector3(0, 1.33f, .36f), new Vector3(.14f, .1f, .1f), 6, KC.Puit); Eyes(k, new Vector3(0, 1.47f, .05f), .36f, .14f);
                    for (int s = -1; s <= 1; s += 2) k.Ball(new Vector3(s * .28f, 1.7f, 0), Vector3.one * .1f, 5, KC.Koor);
                    k.Cyl(new Vector3(0, 1.68f, 0), .3f, .4f, 9, KC.Aar, KC.Aar); k.Ball(new Vector3(0, 2.1f, 0), new Vector3(.36f, .16f, .36f), 8, KC.Aar); // pagarimüts
                    return 2.2f;
                case "tuuli": // jänes postiljon
                    k.Ball(new Vector3(0, .55f, 0), new Vector3(.38f, .5f, .35f), 10, KC.Aar); k.Box(new Vector3(-.36f, .45f, -.33f), new Vector3(.36f, .95f, .35f), KC.KlotsSin, KC.KlotsSin, false); // sinine jakk
                    k.Ball(new Vector3(0, 1.22f, .05f), new Vector3(.3f, .28f, .28f), 9, KC.Aar); Eyes(k, new Vector3(0, 1.27f, .05f), .28f, .11f); k.Ball(new Vector3(0, 1.17f, .32f), Vector3.one * .05f, 4, KC.Krohv4);
                    for (int s = -1; s <= 1; s += 2) { k.Ball(new Vector3(s * .12f, 1.75f, -.02f), new Vector3(.07f, .35f, .05f), 6, KC.Aar); k.Ball(new Vector3(s * .12f, 1.75f, .01f), new Vector3(.04f, .28f, .03f), 5, KC.Krohv4); }
                    k.Box(new Vector3(.3f, .35f, -.15f), new Vector3(.5f, .7f, .2f), KC.Koor, KC.PuitTume, false); Lohesaar.Beam(k, new Vector3(-.3f, 1f, 0), new Vector3(.4f, .7f, 0), .04f, KC.Koor); // kott
                    k.Box(new Vector3(-.3f, .98f, .1f), new Vector3(.3f, 1.06f, .34f), KC.KlotsPun, KC.KlotsPun, false); // punane sall
                    return 2f;
                case "elli": // siil
                    k.Ball(new Vector3(0, .5f, 0), new Vector3(.4f, .5f, .38f), 10, KC.LillKollane); k.Ball(new Vector3(0, 1.05f, .05f), new Vector3(.3f, .28f, .28f), 9, KC.Puit); Eyes(k, new Vector3(0, 1.1f, .06f), .28f, .11f);
                    for (int i = 0; i < 14; i++) { float a = i * .45f; var d = new Vector3(Mathf.Cos(a) * .3f, .1f + Mathf.Abs(Mathf.Sin(a)) * .15f, -.2f); Cone(k, new Vector3(0, .95f, -.05f) + d * .8f, .08f, .3f, KC.PuitTume); }
                    return 1.5f;
                // ---------- Sadamalinna elanikud (B1, elanikud_lohesaarel.md) ----------
                case "leopold": // kapibaara linnapea: kübar, kuldne kett
                    k.Ball(new Vector3(0, .6f, 0), new Vector3(.55f, .6f, .6f), 10, KC.Karv); k.Ball(new Vector3(0, 1.25f, .2f), new Vector3(.34f, .3f, .42f), 9, KC.Karv); Eyes(k, new Vector3(0, 1.33f, .2f), .38f, .14f);
                    k.Box(new Vector3(-.1f, 1.12f, .58f), new Vector3(.1f, 1.22f, .64f), KC.Must, KC.Must, false); for (int s = -1; s <= 1; s += 2) k.Ball(new Vector3(s * .22f, 1.55f, .1f), Vector3.one * .08f, 5, KC.PuitTume);
                    k.Cyl(new Vector3(0, 1.52f, .15f), .26f, .45f, 10, KC.Must, KC.Must); k.Cyl(new Vector3(0, 1.5f, .15f), .4f, .04f, 10, KC.Must, KC.Must); k.Box(new Vector3(-.3f, .95f, .5f), new Vector3(.3f, 1.02f, .58f), KC.Kuld, KC.Kuld, false); k.Ball(new Vector3(0, .85f, .6f), Vector3.one * .09f, 6, KC.Kuld);
                    return 2.1f;
                case "marta": // kana kohvikupidaja: hari, nokk, põll, kruus
                    k.Ball(new Vector3(0, .6f, 0), new Vector3(.45f, .55f, .45f), 10, KC.Aar); k.Ball(new Vector3(0, 1.2f, .1f), new Vector3(.28f, .28f, .28f), 9, KC.Aar); Eyes(k, new Vector3(0, 1.26f, .1f), .27f, .11f);
                    for (int i = 0; i < 3; i++) k.Ball(new Vector3(0, 1.48f + (i == 1 ? .05f : 0), .02f + i * .1f), new Vector3(.06f, .11f, .07f), 5, KC.KlotsPun); k.Ball(new Vector3(0, 1.18f, .4f), new Vector3(.07f, .06f, .12f), 5, KC.KlotsKol);
                    k.Box(new Vector3(-.32f, .3f, .3f), new Vector3(.32f, .9f, .44f), KC.Triip, KC.Triip, false); k.Cyl(new Vector3(.45f, .85f, .2f), .09f, .16f, 8, KC.Krohv4, KC.PuitTume);
                    return 1.7f;
                case "ats": // konn muusik: suured silmad pealael, lõõtspill
                    k.Ball(new Vector3(0, .5f, 0), new Vector3(.5f, .5f, .45f), 10, KC.Limus); k.Ball(new Vector3(0, 1.0f, .08f), new Vector3(.38f, .26f, .32f), 9, KC.Limus); Eyes(k, new Vector3(0, 1.22f, .02f), .2f, .17f);
                    for (int s = -1; s <= 1; s += 2) k.Ball(new Vector3(s * .17f, 1.2f, .02f), new Vector3(.13f, .13f, .13f), 7, KC.Limus); k.Box(new Vector3(-.15f, .93f, .38f), new Vector3(.15f, .96f, .4f), KC.KlotsPun, KC.KlotsPun, false);
                    for (int i = 0; i < 4; i++) k.Box(new Vector3(-.42f + i * .2f, .45f, .4f), new Vector3(-.3f + i * .2f, .8f, .6f), i % 2 == 0 ? KC.KlotsPun : KC.Aar, i % 2 == 0 ? KC.KlotsPun : KC.Aar, false);
                    return 1.5f;
                case "tiit": // haigur laternasüütaja: pikk kael, nokk, latern ridvas
                    k.Ball(new Vector3(0, 1.1f, 0), new Vector3(.38f, .42f, .5f), 10, KC.Kalju); Lohesaar.Limb(k, new Vector3(0, 1.4f, .2f), new Vector3(0, 2.1f, .3f), .1f, .08f, KC.Aar, 6);
                    k.Ball(new Vector3(0, 2.2f, .3f), new Vector3(.18f, .17f, .2f), 8, KC.Aar); Eyes(k, new Vector3(0, 2.25f, .32f), .16f, .08f); Lohesaar.Limb(k, new Vector3(0, 2.17f, .45f), new Vector3(0, 2.1f, .85f), .05f, .01f, KC.KlotsKol, 5);
                    k.Ball(new Vector3(0, 2.38f, .22f), new Vector3(.05f, .03f, .18f), 4, KC.Must); for (int s = -1; s <= 1; s += 2) Lohesaar.Limb(k, new Vector3(s * .12f, .8f, 0), new Vector3(s * .14f, 0, 0), .04f, .04f, KC.KlotsKol, 4);
                    Lohesaar.Limb(k, new Vector3(.45f, .2f, .1f), new Vector3(.45f, 2.6f, .1f), .03f, .03f, KC.PuitTume, 4); k.Glass(new Vector3(.36f, 2.55f, .01f), new Vector3(.54f, 2.8f, .19f));
                    return 2.8f;
                case "roosi": // lammas lillemüüja: kohev villa, must nägu, lillekorv
                    for (int i = 0; i < 7; i++) { float a = i * .9f; k.Ball(new Vector3(Mathf.Cos(a) * .28f, .7f + Mathf.Sin(a * 1.3f) * .2f, Mathf.Sin(a) * .25f), Vector3.one * .3f, 7, KC.Pilv); }
                    k.Ball(new Vector3(0, 1.25f, .3f), new Vector3(.22f, .27f, .22f), 8, KC.Must); Eyes(k, new Vector3(0, 1.3f, .32f), .2f, .09f); k.Ball(new Vector3(0, 1.5f, .25f), Vector3.one * .18f, 6, KC.Pilv);
                    k.Box(new Vector3(.3f, .55f, .25f), new Vector3(.6f, .75f, .5f), KC.Puit, KC.PuitTume, false); for (int i = 0; i < 3; i++) k.Ball(new Vector3(.37f + i * .1f, .8f, .37f), Vector3.one * .07f, 5, i == 0 ? KC.KlotsPun : i == 1 ? KC.KlotsKol : KC.Krohv4);
                    return 1.7f;
                case "august": // kormoran kalur: must, kollane nokk, meremütsiga
                    k.Ball(new Vector3(0, .75f, 0), new Vector3(.4f, .55f, .42f), 10, KC.Must); Lohesaar.Limb(k, new Vector3(0, 1.1f, .15f), new Vector3(0, 1.55f, .22f), .12f, .1f, KC.Must, 6);
                    k.Ball(new Vector3(0, 1.65f, .22f), new Vector3(.2f, .19f, .22f), 8, KC.Must); Eyes(k, new Vector3(0, 1.7f, .24f), .19f, .09f); Lohesaar.Limb(k, new Vector3(0, 1.6f, .4f), new Vector3(0, 1.55f, .7f), .05f, .02f, KC.KlotsKol, 5);
                    k.Cyl(new Vector3(0, 1.8f, .2f), .2f, .12f, 9, KC.Aar, KC.Aar); k.Cyl(new Vector3(0, 1.79f, .2f), .22f, .03f, 9, KC.KlotsSin, KC.KlotsSin); k.Box(new Vector3(-.36f, .5f, .3f), new Vector3(.36f, .95f, .42f), KC.KlotsKol, KC.KlotsKol, false);
                    return 2f;
                case "salme": // küülik vanaema: pikad kõrvad, prillid, sall, raamat
                    k.Ball(new Vector3(0, .55f, 0), new Vector3(.42f, .5f, .4f), 10, KC.Kalju); k.Ball(new Vector3(0, 1.15f, .05f), new Vector3(.3f, .28f, .28f), 9, KC.Kalju); Eyes(k, new Vector3(0, 1.2f, .05f), .28f, .11f);
                    for (int s = -1; s <= 1; s += 2) { k.Ball(new Vector3(s * .12f, 1.65f, -.03f), new Vector3(.07f, .32f, .05f), 6, KC.Kalju); k.Box(new Vector3(s * .11f - .07f, 1.17f, .32f), new Vector3(s * .11f + .07f, 1.2f, .34f), KC.Kuld, KC.Kuld, false); }
                    k.Box(new Vector3(-.36f, .85f, -.3f), new Vector3(.36f, 1.0f, .34f), KC.Katus3, KC.Katus3, false); k.Box(new Vector3(-.2f, .5f, .38f), new Vector3(.2f, .78f, .46f), KC.KlotsSin, KC.Aar, false);
                    return 1.9f;
                case "mihkel": // lõvi konstaabel: lakk, sinine müts
                    k.Ball(new Vector3(0, .65f, 0), new Vector3(.5f, .6f, .45f), 10, KC.LillKollane); k.Box(new Vector3(-.42f, .55f, -.4f), new Vector3(.42f, 1.05f, .42f), KC.KlotsSin, KC.KlotsSin, false);
                    k.Ball(new Vector3(0, 1.4f, 0), new Vector3(.5f, .48f, .42f), 10, KC.Karv); k.Ball(new Vector3(0, 1.38f, .15f), new Vector3(.32f, .3f, .3f), 9, KC.LillKollane); Eyes(k, new Vector3(0, 1.45f, .16f), .29f, .12f);
                    k.Cyl(new Vector3(0, 1.72f, .05f), .3f, .2f, 10, KC.KlotsSin, KC.KlotsSin); k.Box(new Vector3(-.08f, 1.78f, .33f), new Vector3(.08f, 1.88f, .36f), KC.Kuld, KC.Kuld, false);
                    return 2.1f;
                // ---------- lapsed (B2, B3) ----------
                case "lotte": // pardipoeg: kollane, oranž nokk, üks kollane kummik
                    k.Ball(new Vector3(0, .42f, 0), new Vector3(.36f, .4f, .38f), 9, KC.KlotsKol); k.Ball(new Vector3(0, .95f, .05f), new Vector3(.27f, .26f, .26f), 9, KC.KlotsKol); Eyes(k, new Vector3(0, 1f, .06f), .25f, .1f);
                    k.Ball(new Vector3(0, .9f, .32f), new Vector3(.12f, .05f, .12f), 6, KC.Katus4); k.Ball(new Vector3(0, 1.22f, 0), new Vector3(.05f, .1f, .05f), 4, KC.KlotsKol);
                    for (int s = -1; s <= 1; s += 2) k.Ball(new Vector3(s * .36f, .5f, -.02f), new Vector3(.08f, .2f, .16f), 5, KC.KlotsKol); k.Box(new Vector3(-.2f, 0, -.05f), new Vector3(-.04f, .22f, .15f), KC.LillKollane, KC.LillKollane, false); k.Ball(new Vector3(.12f, .04f, .08f), new Vector3(.08f, .04f, .12f), 5, KC.Katus4);
                    return 1.3f;
                case "rasmus": // kutsikas: pruun, rippkõrvad, punane särk
                    k.Ball(new Vector3(0, .45f, 0), new Vector3(.36f, .42f, .34f), 9, KC.Puit); k.Box(new Vector3(-.33f, .35f, -.3f), new Vector3(.33f, .72f, .3f), KC.KlotsPun, KC.KlotsPun, false);
                    k.Ball(new Vector3(0, 1f, .05f), new Vector3(.3f, .28f, .28f), 9, KC.Puit); k.Ball(new Vector3(0, .94f, .3f), new Vector3(.12f, .09f, .1f), 6, KC.Aar); k.Ball(new Vector3(0, .98f, .4f), Vector3.one * .05f, 4, KC.Must); Eyes(k, new Vector3(0, 1.06f, .05f), .27f, .11f);
                    for (int s = -1; s <= 1; s += 2) k.Ball(new Vector3(s * .3f, .98f, 0), new Vector3(.07f, .2f, .12f), 5, KC.PuitTume);
                    return 1.3f;
                case "mari": // kassipoeg: hall-valge, teravad kõrvad, kohev saba, lilla kleit
                    k.Ball(new Vector3(0, .45f, 0), new Vector3(.34f, .42f, .32f), 9, KC.Kalju); k.Box(new Vector3(-.32f, .2f, -.29f), new Vector3(.32f, .7f, .29f), KC.Katus3, KC.Katus3, false);
                    k.Ball(new Vector3(0, 1f, .05f), new Vector3(.29f, .27f, .27f), 9, KC.Kalju); k.Ball(new Vector3(0, .93f, .28f), new Vector3(.12f, .08f, .06f), 6, KC.Aar); Eyes(k, new Vector3(0, 1.05f, .05f), .27f, .11f);
                    for (int s = -1; s <= 1; s += 2) { var e0 = new Vector3(s * .12f, 1.2f, 0); k.Tri(e0 + new Vector3(-.08f * s, 0, 0), e0 + new Vector3(.1f * s, 0, 0), e0 + new Vector3(.04f * s, .2f, 0), KC.Kalju); k.Tri(e0 + new Vector3(.1f * s, 0, 0), e0 + new Vector3(-.08f * s, 0, 0), e0 + new Vector3(.04f * s, .2f, 0), KC.Kalju); }
                    Lohesaar.Limb(k, new Vector3(0, .35f, -.3f), new Vector3(0, .8f, -.55f), .08f, .1f, KC.Kalju, 6);
                    return 1.3f;
                default: // Vana Kilpkonn
                    k.Ball(new Vector3(0, .9f, -.1f), new Vector3(.75f, .55f, .8f), 12, KC.MuruTume); Dome(k, new Vector3(0, .95f, -.1f), new Vector3(.82f, .7f, .86f), KC.Koor);
                    k.Ball(new Vector3(0, 1.05f, .75f), new Vector3(.25f, .23f, .28f), 9, KC.Limus); Eyes(k, new Vector3(0, 1.12f, .78f), .26f, .1f);
                    for (int f = 0; f < 4; f++) k.Ball(new Vector3(f < 2 ? -.45f : .45f, .3f, f % 2 == 0 ? -.45f : .35f), new Vector3(.16f, .3f, .16f), 6, KC.Limus);
                    k.Box(new Vector3(-.4f, 1.6f, -.5f), new Vector3(.4f, 1.9f, .1f), KC.Puit, KC.PuitTume, false); for (int i = 0; i < 3; i++) k.Ball(new Vector3(-.25f + i * .25f, 2f, -.2f), Vector3.one * .1f, 5, i == 1 ? KC.Kuld : KC.KlotsPun); // turukast
                    Lohesaar.Limb(k, new Vector3(.4f, 1.4f, -.4f), new Vector3(.5f, 2.3f, -.4f), .03f, .03f, KC.Metall, 4); k.Glass(new Vector3(.4f, 2f, -.5f), new Vector3(.6f, 2.25f, -.3f));
                    return 2.3f;
            }
        }
        static void Dome(KB k, Vector3 c, Vector3 r, KC col)
        {
            const int seg = 10, rows = 3;
            for (int j = 0; j < rows; j++) for (int i = 0; i < seg; i++)
                {
                    float t0 = Mathf.PI * .5f * j / rows, t1 = Mathf.PI * .5f * (j + 1) / rows, p0 = Mathf.PI * 2 * i / seg, p1 = Mathf.PI * 2 * (i + 1) / seg;
                    System.Func<float, float, Vector3> S = (th, ph) => c + Vector3.Scale(r, new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)));
                    var a = S(t0, p0); var b = S(t0, p1); var cc = S(t1, p1); var d = S(t1, p0);
                    k.Quad(a, d, cc, b, col, -1); k.Quad(a, b, cc, d, col, -1);
                }
        }
        static void Cone(KB k, Vector3 c, float r, float h, KC col)
        {
            var top = c + Vector3.back * h + Vector3.up * h * .3f;
            for (int i = 0; i < 5; i++) { float a0 = i * Mathf.PI * 2 / 5, a1 = (i + 1) * Mathf.PI * 2 / 5; var p0 = c + new Vector3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0); var p1 = c + new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0); k.Tri(p0, p1, top, col); k.Tri(p1, p0, top, col); }
        }
    }
}
