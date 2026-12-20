// Klotsu: puust klotsitegelane liigestega (puus, põlv, pahkluu, õlg, küünarnukk, ranne, kael, selg)
// Animatsioon on protseduurne ja kiirusega seotud (jalg ei libise), kihid: puhkus → kõnd/jooks → õhus → tegevus (lehvita, tantsi, istu, kukub …)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public class Pose
    {
        public const int J = 17;
        // 0 vaagen 1 selg 2 rind 3 kael 4 pea 5 õlgV 6 küünarV 7 randeV 8 õlgP 9 küünarP 10 randeP 11 puusV 12 põlvV 13 pahkV 14 puusP 15 põlvP 16 pahkP
        public readonly Vector3[] R = new Vector3[J];
        public Vector3 Off; // vaagna nihe
        public void Clear() { for (int i = 0; i < J; i++) R[i] = Vector3.zero; Off = Vector3.zero; }
        public void Lerp(Pose a, Pose b, float t) { for (int i = 0; i < J; i++) R[i] = Vector3.LerpUnclamped(a.R[i], b.R[i], t); Off = Vector3.LerpUnclamped(a.Off, b.Off, t); }
        public void Mix(Pose b, float t, bool upperOnly = false)
        {
            for (int i = 0; i < J; i++) { if (upperOnly && (i == 0 || i >= 11)) continue; R[i] = Vector3.LerpUnclamped(R[i], b.R[i], t); }
            if (!upperOnly) Off = Vector3.LerpUnclamped(Off, b.Off, t);
        }
        public void Copy(Pose b) { Array.Copy(b.R, R, J); Off = b.Off; }
    }

    public class Klotsu : MonoBehaviour
    {
        // luustik
        Transform root, hips, spine, neck, head, sprout, pelvis;
        Transform[] T = new Transform[Pose.J];
        Material faceMat; Texture2D[] faces;
        Vector3 hipsRest = new Vector3(0, .95f, 0); // vaagna puhkeasend (GLB: luu B koht)
        SkinnedMeshRenderer[] lids; Transform[] irises; float gazeX, gazeY, gazeTx, gazeTy, nextGaze;
        public float Height = 2.3f; public float Mastaap = 1; // O-303: sipelgasuurune Klotsu
        /// O-305 sõiduk: null = jalgsi, "touk" tõukeratas, "rula" rula, "ratas" jalgratas; SoitK = kiiruse kordaja
        public string Soit; public float SoitK = 1; float soitPh;

        // liikumine
        public Vector3 Pos; public float Yaw;
        public Func<Vector3, float> Ground = p => 0;
        public Func<Vector3, bool> Walkable = p => true;
        public Func<Vector3, Vector3, bool> Fence; // ilu 57t (O-249): hüppes ei lenda üle trepiäärise
        public int StopN; public Vector3 StopP; // ilu 56: mitu korda serva/takistuse reegel liikumise peatas ja kus (roboti diagnostika)
        // ilu 57k: viimased 24 kaadrit liikumise otsust (f vaba, s±35/70 libiseb, a üle kitsa riba, x peatus, k kinni → välja) + koht – roboti „paigal“ (T18: Klotsu võbises 0,3 m edasi-tagasi, stop 0)
        readonly string[] trK = new string[24]; readonly Vector3[] trP = new Vector3[24]; int trN;
        void TrAdd(string k) { trK[trN % 24] = k; trP[trN % 24] = Pos; trN++; }
        public string Trail() { var sb = new System.Text.StringBuilder(); for (int i = Mathf.Max(0, trN - 24); i < trN; i++) sb.Append(trK[i % 24]).Append('@').Append(trP[i % 24].x.ToString("F2")).Append(',').Append(trP[i % 24].z.ToString("F2")).Append(' '); return sb.ToString(); }
        float slideSgn = 1, slideT; // ilu 57k: libisemise pool jääb 0,6 s samaks (enne +35° ja −35° vaheldumisi → võbin seina ees); lipp libisemalu
        public float Speed;           // tegelik horisontaalne kiirus
        Vector3 vel;
        public bool Grounded = true; float vy;
        public float WalkSpeed = 1.7f, RunSpeed = 4.4f;
        Vector2 input; bool runIn;
        // liikumine mängupuldiga (Ott 24.11 „nagu suurtes mängudes“): kiirus piki näo suunda (hoog), keha pöörab enne, kiire pööre pidurdab;
        // kalle pöörde sisse ja kiirendusel ette; kaamera jooksus kaugemale. Roboti teekond (GoPath) jääb vana täpse loogika peale. Lipp vanakond = vana.
        float spdS, yawRate, accS, leanF, leanR, prevYaw, prevSpd, turnLook; bool joy;
        public float LeanR { get { return leanR; } }
        public float LeanF { get { return leanF; } }
        /// juhtkangi kaugus → sihtkiirus: kõnd → sörk → jooks sujuvalt (enne hüppas 1,6 → 4,4 m/s)
        float TargetSpeed(float m, bool running)
        {
            float k = Mathf.Clamp01((m - .12f) / .86f);
            if (running) return Mathf.Lerp(2.2f, RunSpeed, k);
            return k < .62f ? Mathf.Lerp(.55f, WalkSpeed, k / .62f) : k < .95f ? Mathf.Lerp(WalkSpeed, 3f, (k - .62f) / .33f) : RunSpeed;
        }
        readonly List<Vector3> path = new List<Vector3>(); float pathSpeed; Action onArrive;
        float faceYaw = float.NaN;
        // skriptitud hüpe
        bool arcOn; Vector3 arcA, arcB; float arcH, arcT, arcDur; Action arcDone;
        float prep; Action prepGo; float landT = 9, landHard;
        // animatsioon
        float phase, t, moveW, runW, airW;
        readonly Pose idle = new Pose(), walk = new Pose(), run = new Pose(), air = new Pose(), actP = new Pose(), cur = new Pose(), basePose = new Pose();
        string act; float actT, actW, actDur; bool actUpper; Action actEnd; bool actHold;
        float lookYaw, lookYawT, lookPitch, nextLook = 2, blinkT = 3, blinking;
        int mood; float moodT;
        Vector2 sproutA, sproutV; Vector3 lastHeadPos, lastHeadVel; public float Wind;
        public float HeadYawExtra; public Transform LookAt;

        public static Klotsu Make(Transform parent, Vector3 pos, float yaw)
        {
            var go = new GameObject("Klotsu"); go.transform.SetParent(parent, false);
            var k = go.AddComponent<Klotsu>(); k.Pos = pos; k.Yaw = yaw;
            if (!k.BuildGlb()) k.BuildRig();
            k.Place(); return k;
        }

        MeshRenderer Part(Transform p, string n, Vector3 size, float r, Vector3 off, Material[] m)
        {
            var go = new GameObject(n); go.transform.SetParent(p, false);
            go.AddComponent<MeshFilter>().sharedMesh = RBox.Get(size, r, off);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = m.Length == 6 ? m : new[] { m[0], m[0], m[0], m[0], m[0], m[0] };
            return mr;
        }
        void Hinge(Transform p, float rad, float len, Material m, Vector3 axis)
        {
            var mb = new MeshB(); mb.Cyl(Vector3.zero, rad, len, 14, Quaternion.FromToRotation(Vector3.up, axis), new Rect(.5f, .5f, 0, 0));
            var go = mb.Go("liiges", p, m);
        }
        void Ball(Transform p, float rad, Material m)
        {
            var mb = new MeshB(); mb.Sphere(Vector3.zero, Vector3.one * rad, 14, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); mb.Go("liiges", p, m);
        }

        void BuildRig()
        {
            var wood = Mats.Lit(KTex.WoodTex(5), Color.white, .25f);
            var top = Mats.Lit(KTex.TopTex(), Color.white, .25f);
            faces = new[] { KTex.Face(0), KTex.Face(1), KTex.Face(2), KTex.Face(3) };
            faceMat = Mats.Lit(faces[0], Color.white, .25f);
            var shirt = Mats.Lit(KTex.ShirtTex(), Color.white, .05f);
            var bib = Mats.Lit(KTex.Bib(), Color.white, .05f);
            var back = Mats.Lit(KTex.Back(), Color.white, .05f);
            var denim = Mats.Lit(KTex.DenimSide(), Color.white, .05f);
            var denimF = Mats.Lit(KTex.Denim(), Color.white, .05f);
            var shoe = Mats.Lit(KTex.Shoe, .35f);
            var leaf = Mats.Lit(KTex.Leaf, .45f);
            var plain = Mats.Lit(Color.white, .3f);
            var shirtC = Mats.Lit(KTex.Shirt, .05f); var denC = Mats.Lit(KTex.Overall, .05f); var woodC = Mats.Lit(U.Mul(KTex.Wood0, .96f), .25f);

            root = transform;
            hips = U.Child(root, "vaagen", new Vector3(0, .95f, 0));
            pelvis = Part(hips, "puusad", new Vector3(.6f, .2f, .36f), .06f, new Vector3(0, -.02f, 0), new[] { denim, denim, denim, denim, denimF, denim }).transform;
            spine = U.Child(hips, "selg", new Vector3(0, .02f, 0));
            Part(spine, "keha", new Vector3(.64f, .72f, .38f), .07f, new Vector3(0, .36f, 0), new[] { shirt, shirt, shirt, shirt, bib, back });
            neck = U.Child(spine, "kael", new Vector3(0, .72f, 0));
            head = U.Child(neck, "pea", new Vector3(0, 0, 0));
            Part(head, "peaklots", new Vector3(.62f, .62f, .62f), .08f, new Vector3(0, .32f, 0), new[] { wood, wood, top, wood, faceMat, wood });
            sprout = U.Child(head, "idu", new Vector3(0, .63f, 0));
            {
                var mb = new MeshB();
                mb.Cyl(new Vector3(0, .12f, 0), .022f, .24f, 8, Quaternion.identity, new Rect(.5f, .5f, 0, 0));
                for (int s = -1; s <= 1; s += 2) mb.Sphere(new Vector3(s * .12f, .24f, 0), new Vector3(.13f, .035f, .075f), 12, Quaternion.Euler(0, 0, s * 22), new Rect(.5f, .5f, 0, 0));
                mb.Go("lehed", sprout, leaf);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                bool L = s < 0; int o = L ? 5 : 8;
                var sh = U.Child(spine, L ? "õlgV" : "õlgP", new Vector3(s * .43f, .6f, 0));
                Ball(sh, .115f, shirtC);
                Part(sh, "õlavars", new Vector3(.2f, .3f, .22f), .07f, new Vector3(0, -.13f, 0), new[] { shirt });
                var el = U.Child(sh, "küünarnukk", new Vector3(0, -.28f, 0));
                Hinge(el, .1f, .21f, shirtC, Vector3.right);
                Part(el, "küünarvars", new Vector3(.19f, .25f, .21f), .07f, new Vector3(0, -.13f, 0), new[] { shirt });
                var wr = U.Child(el, "ranne", new Vector3(0, -.25f, 0));
                Part(wr, "käsi", new Vector3(.21f, .2f, .22f), .07f, new Vector3(0, -.1f, .01f), new[] { wood });
                T[o] = sh; T[o + 1] = el; T[o + 2] = wr;
                int q = L ? 11 : 14;
                var hp = U.Child(hips, L ? "puusV" : "puusP", new Vector3(s * .15f, -.04f, 0));
                Part(hp, "reis", new Vector3(.26f, .4f, .3f), .07f, new Vector3(0, -.18f, 0), new[] { denim });
                var kn = U.Child(hp, "põlv", new Vector3(0, -.38f, 0));
                Hinge(kn, .135f, .29f, denC, Vector3.right);
                Part(kn, "säär", new Vector3(.25f, .35f, .29f), .07f, new Vector3(0, -.17f, 0), new[] { denim });
                var an = U.Child(kn, "pahkluu", new Vector3(0, -.36f, 0));
                Part(an, "king", new Vector3(.28f, .17f, .4f), .07f, new Vector3(0, -.075f, .05f), new[] { shoe });
                T[q] = hp; T[q + 1] = kn; T[q + 2] = an;
            }
            T[0] = hips; T[1] = spine; T[2] = null; T[3] = neck; T[4] = head;
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
            lastHeadPos = head.position;
        }

        /// puidust Klotsu (O-190, veebi app/liik/klotsu.glb → Resources/Glb/Klotsu): nahk on seotud luudega B P C head arm/fore/hand leg/shin/foot,
        /// samad protseduursed poosid käivad nende peal; näoosad H_* pea küljes, laud = kujuvõti „kinni“ (pilgutus), riided komplekt c (triibuline särk + traksipüksid).
        /// Vana klotskeha: -kpeida glbklotsu
        bool BuildGlb()
        {
            if (Env.Hide("glbklotsu")) return false;
            var g = Glb.Load("Klotsu"); if (g == null) return false;
            root = transform;
            var go = g.Spawn(transform, "puuklotsu", 0);
            var an = go.GetComponent<GlbAnim>(); if (an != null) Destroy(an);
            var all = go.GetComponentsInChildren<Transform>(true);
            System.Func<string, Transform> F = n => { foreach (var t0 in all) if (t0.name == n) return t0; return null; };
            hips = F("B"); spine = F("C"); head = F("head");
            if (hips == null || spine == null || head == null) { Destroy(go); return false; }
            hipsRest = hips.localPosition;
            // kael: vahepealne pöördepunkt (luu jääb samaks, nahk järgib maailmamaatriksit)
            neck = new GameObject("kael").transform; neck.SetParent(spine, false); neck.localPosition = head.localPosition;
            head.SetParent(neck, true);
            // käed ja jalad: V = Unity −x pool (nagu vana keha)
            var aL = F("armL"); bool lNeg = aL != null && go.transform.InverseTransformPoint(aL.position).x < 0;
            string v = lNeg ? "L" : "R", pp = lNeg ? "R" : "L";
            T[5] = F("arm" + v); T[6] = F("fore" + v); T[7] = F("hand" + v);
            T[8] = F("arm" + pp); T[9] = F("fore" + pp); T[10] = F("hand" + pp);
            T[11] = F("leg" + v); T[12] = F("shin" + v); T[13] = F("foot" + v);
            T[14] = F("leg" + pp); T[15] = F("shin" + pp); T[16] = F("foot" + pp);
            T[0] = hips; T[1] = spine; T[2] = null; T[3] = neck; T[4] = head;
            // näoosad pea külge; idu oma pöördepunktiga (vetruv)
            var hl = new List<SkinnedMeshRenderer>(); var ir = new List<Transform>();
            foreach (var t0 in all)
            {
                if (!t0.name.StartsWith("H_") || t0.parent == null || t0.parent.name.StartsWith("H_")) continue;
                if (t0.name == "H_sp")
                {
                    sprout = new GameObject("idu").transform; sprout.SetParent(head, false); sprout.position = t0.position; t0.SetParent(sprout, true);
                }
                else t0.SetParent(head, true);
                if (t0.name.StartsWith("H_lid")) hl.AddRange(t0.GetComponentsInChildren<SkinnedMeshRenderer>());
                if (t0.name.StartsWith("H_iris")) ir.Add(t0);
            }
            if (sprout == null) sprout = new GameObject("idu").transform;
            if (sprout.parent == null) sprout.SetParent(head, false);
            lids = hl.ToArray(); irises = ir.ToArray();
            if (irises.Length > 0)
            {   // silmad iiriste vahel, veidi näo ees
                var e = Vector3.zero; foreach (var t0 in irises) e += head.InverseTransformPoint(t0.position); e /= irises.Length;
                eyeLocal = e + head.InverseTransformDirection(transform.forward) * .1f;
            }
            // riided: ainult komplekt c (materjalid m_top_c, m_bot_c, m_shoe_c …)
            var re = new System.Text.RegularExpressions.Regex(@"^m_[a-z]+_([a-z])(\.\d+)?$");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                char of = '\0';
                foreach (var m in r.sharedMaterials) { if (m == null) continue; var mm = re.Match(m.name); if (mm.Success) { of = mm.Groups[1].Value[0]; break; } }
                if (of != '\0' && of != 'c') r.gameObject.SetActive(false);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true;
            }
            if (T[12] != null && T[13] != null) { legU = T[12].localPosition.magnitude; legL = T[13].localPosition.magnitude; } // GLB: reis (leg→shin), säär (shin→foot)
            Strides();
            if (T[13] != null && T[16] != null) footRest = Mathf.Min(T[13].position.y, T[16].position.y) - transform.position.y;
            lastHeadPos = head.position;
            Debug.Log("[K] samm kõnd " + strideW.ToString("0.00") + " m, jooks " + strideR.ToString("0.00") + " m");
            Debug.Log("[K] puidust Klotsu GLB: laud " + lids.Length + ", iirised " + irises.Length);
            return true;
        }

        // ---------- avalik liides ----------
        Vector3 eyeLocal = new Vector3(0, .36f, .34f); float footRest = -1;
        /// madalama pahkluu kõrgus võrreldes puhkeasendiga (m): kõndides/joostes ≈ 0 = tald maas; + hõljub, − maa sees (kontrollrobot)
        public float FootGap()
        {
            if (footRest < 0 || T[13] == null || T[16] == null) return 0;
            return Mathf.Min(T[13].position.y, T[16].position.y) - transform.position.y - footRest;
        }
        /// silmade koht (kaamera VAADE „silmad“)
        public Vector3 EyePos { get { return head != null ? head.TransformPoint(eyeLocal) : transform.position + Vector3.up * 1.7f; } }
        /// esimese isiku vaates keha peidus, vari jääb maha
        public void HideBody(bool h)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = h ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }
        public void SetInput(Vector2 dir, bool running) { input = dir; runIn = running; if (dir.sqrMagnitude > .01f) { path.Clear(); faceYaw = float.NaN; } }
        public void GoTo(Vector3 p, float speed = -1, Action done = null) { path.Clear(); path.Add(p); pathSpeed = speed < 0 ? WalkSpeed : speed; onArrive = done; faceYaw = float.NaN; }
        public void GoPath(IList<Vector3> pts, float speed, Action done = null) { path.Clear(); path.AddRange(pts); pathSpeed = speed; onArrive = done; faceYaw = float.NaN; }
        public bool Moving { get { return path.Count > 0 || input.sqrMagnitude > .01f || Speed > .15f; } }
        public void Face(Vector3 worldPoint) { var d = worldPoint - Pos; d.y = 0; if (d.sqrMagnitude > .001f) faceYaw = U.Yaw(d); }
        public void FaceYaw(float y) { faceYaw = y; }
        /// ilu 57e: robot – miks Klotsu seisab, kuigi tee on vaba (sisemine olek)
        public string Dbg() { return "en " + enabled + "/" + gameObject.activeInHierarchy + ", input " + input.ToString("F2") + ", tee " + path.Count + (path.Count > 0 ? " " + path[0].ToString("F2") : "") + ", v " + vel.ToString("F2") + ", act " + (act ?? "-") + ", arc " + arcOn + ", prep " + prep.ToString("F2") + (prepGo != null ? "+go" : "") + ", maas " + Grounded + ", vy " + vy.ToString("F2") + ", stop " + StopN + ", dt " + Time.deltaTime.ToString("F3"); }
        public void Teleport(Vector3 p, float yaw) { Pos = p; Yaw = yaw; prevYaw = yaw; vel = Vector3.zero; Speed = 0; spdS = 0; joy = false; path.Clear(); Grounded = true; vy = 0; arcOn = false; Place(); }
        public void Jump(float height = 1.1f)
        {
            if (!Grounded || prep > 0) return;
            prep = .13f; prepGo = () => { vy = Mathf.Sqrt(2 * 22f * height); Grounded = false; };
        }
        /// hüpe kaarega punkti (kivilt kivile)
        public void JumpTo(Vector3 to, float h = .9f, float dur = .62f, Action done = null)
        {
            prep = .12f; Face(to);
            prepGo = () => { arcOn = true; arcA = Pos; arcB = to; arcH = h; arcT = 0; arcDur = dur; arcDone = done; Grounded = false; };
        }
        /// tegevus: wave, cheer, dance, sit, crouch, stretch, fall, stomp, point, look, think, surprised, tiptoe, pull, hold
        /// ilu 56m: takistuse ees libise mööda (samm pööratud ±35°/±70°, lühendatud cos-iga) – enne jäi Klotsu seina/käsipuu vastu seisma
        /// (lapsel kaldu juhtkangiga, robotil T18 terrassil muur4 ja trepikivi 26× „paigal“). Lipp libise.
        /// ilu 57h: kitsas (≤ 0,3 m) keelatud riba – silla serva ja maa vahel järsk kõrguskaardi nõlv (lääs „→ loss“ @ −20,15 118,02 −38,15: 1 cm ees „nõlv 75“,
        /// 0,1 m ees juba käidav; Klotsu seisis 6 s). 0,3 m ees käidav ja kõrgus ±0,7 → astu üle. Lipp kitsasriba.
        bool Across(Vector3 v)
        {
            v.y = 0; if (v.sqrMagnitude < 1e-6f || Env.Hide("kitsasriba")) return false; var nd = v.normalized; var mid = Pos + nd * .03f; if (Ground(new Vector3(mid.x, Pos.y + .2f, mid.z)) > Pos.y - .2f) return false; var far = Pos + nd * .3f; if (!Walkable(far)) return false; // ainult lohk/pragu (mitte käsipuu ega müürihari)
            float gf = Ground(new Vector3(far.x, Pos.y + .2f, far.z)); return Mathf.Abs(gf - Pos.y) < .7f;
        }
        float lastSlide;
        Vector3 Slide(Vector3 st)
        {
            if (Env.Hide("libise") || st.sqrMagnitude < 1e-8f) return Vector3.zero;
            bool mem = !Env.Hide("libisemalu") && slideT > 0; float sg = mem ? slideSgn : 1;
            foreach (float a0 in mem ? new[] { 35f, 70f, -35f, -70f } : new[] { 35f, -35f, 70f, -70f })
            {
                float a = a0 * sg; var d = Quaternion.Euler(0, a, 0) * st * Mathf.Cos(a * Mathf.Deg2Rad); var q = Pos + d;
                if (Walkable(q)) { slideSgn = Mathf.Sign(a); slideT = .6f; lastSlide = a; return d; }
            }
            return Vector3.zero;
        }
        public void Act(string a, float dur = 0, Action end = null, bool hold = false)
        {
            act = a; actT = 0; actDur = dur; actEnd = end; actHold = hold;
            actUpper = a == "wave" || a == "point" || a == "look" || a == "hold" || a == "show";
            if (a == "cheer" || a == "dance" || a == "wave") Mood(2, dur > 0 ? dur : 2);
            if (a == "fall" || a == "surprised") Mood(3, 1.2f);
        }
        public void StopAct() { if (act != null) { act = null; } }
        public string CurrentAct { get { return act; } }
        public void Mood(int m, float dur) { mood = m; moodT = dur; }
        public void Look(Vector3? worldTarget) { LookAt = null; if (worldTarget.HasValue) { lookTarget = worldTarget.Value; hasLookTarget = true; } else hasLookTarget = false; }
        Vector3 lookTarget; bool hasLookTarget;

        // ---------- uuendus ----------
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1 / 20f); t += dt;
            Locomote(dt);
            Animate(dt);
            Place();
            Secondary(dt);
        }

        void Locomote(float dt)
        {
            Vector3 want = Vector3.zero; float spd = 0;
            if (act == "sit" || act == "fall" || act == "crouch" || act == "stomp") { input = Vector2.zero; }
            if (input.sqrMagnitude > .01f)
            {
                var cam = Camera.main != null ? Camera.main.transform : null;
                Vector3 f = cam ? U.Flat(cam.forward).normalized : Vector3.forward, r = cam ? U.Flat(cam.right).normalized : Vector3.right;
                want = (f * input.y + r * input.x); float m = Mathf.Min(1, want.magnitude); want = want.normalized;
                spd = (runIn || m > .92f ? RunSpeed : WalkSpeed) * Mathf.Max(.35f, m);
                if (!Env.Hide("uuskond")) spd = TargetSpeed(m, runIn); spd *= SoitK;
                if (act != null && !actUpper) act = null;
            }
            else if (path.Count > 0)
            {
                var d = path[0] - Pos; d.y = 0; float dist = d.magnitude;
                float slow = path.Count == 1 ? Mathf.Clamp01(dist / .9f) : 1;
                if (dist < .12f) { path.RemoveAt(0); if (path.Count == 0) { var cb = onArrive; onArrive = null; if (cb != null) cb(); } }
                else { want = d / dist; spd = pathSpeed * SoitK * Mathf.Max(.25f, slow); }
            }
            // kiirendus
            var target = want * spd;
            float acc = Grounded ? 9f : 3f;
            bool stick = input.sqrMagnitude > .01f; if (stick) joy = true; else if (path.Count > 0 || arcOn) joy = false;
            if (joy && !Env.Hide("uuskond"))
            {   // hoog: kiirus piki näo suunda; pööre enne (kiiremini aeglaselt liikudes), > 120° pööre jooksus = pidurdus ja pööre paigal
                float dA = stick ? Mathf.DeltaAngle(Yaw, U.Yaw(want)) : 0, tgt = stick ? spd * Mathf.Lerp(1, .5f, Mathf.InverseLerp(35, 160, Mathf.Abs(dA))) : 0;
                if (stick && Mathf.Abs(dA) > 120 && spdS > 2.4f) tgt = .3f;
                float a = tgt > spdS ? (spdS < WalkSpeed ? 6.5f : 3.4f) : (stick ? 7f : 9.5f); if (!Grounded) a = 1.2f;
                spdS = Mathf.MoveTowards(spdS, tgt, a * dt);
                if (stick) { float turnMax = Mathf.Lerp(820, 330, Mathf.InverseLerp(0, RunSpeed, spdS)); Yaw += Mathf.Clamp(dA * Mathf.Min(1, dt * 11), -turnMax * dt, turnMax * dt); }
                turnLook = stick ? Mathf.Clamp(dA, -55, 55) * .7f : 0;
                var fw = Quaternion.Euler(0, Yaw, 0) * Vector3.forward; vel = new Vector3(fw.x * spdS, vel.y, fw.z * spdS);
                if (spdS < .02f && !stick) joy = false;
            }
            else
            {
                vel = Vector3.MoveTowards(vel, target, acc * dt * Mathf.Max(1, vel.magnitude * .4f)); spdS = new Vector2(vel.x, vel.z).magnitude; turnLook = 0;
            }
            if (arcOn) { vel = Vector3.zero; spdS = 0; }
            // vaata liikumise suunas
            if (joy && !Env.Hide("uuskond")) { }
            else if (vel.sqrMagnitude > .04f && want.sqrMagnitude > .01f) Yaw = U.DampAngle(Yaw, U.Yaw(want), 9f, dt);
            else if (!float.IsNaN(faceYaw)) Yaw = U.DampAngle(Yaw, faceYaw, 6f, dt);
            // takistus (vesi / sein): peatu serval
            var np = Pos + vel * dt;
            slideT -= dt; string trk = null;
            bool wkN = arcOn || !Grounded || Walkable(np);
            if (!wkN && (Walkable(Pos) || Ground(new Vector3(np.x, Pos.y, np.z)) < Pos.y - 2.2f)) { var sl = Slide(vel * dt); if (sl != Vector3.zero) { np = Pos + sl; trk = "s" + lastSlide.ToString("+0;-0"); } else if (Across(vel)) { trk = "a"; } else { StopN++; StopP = np; vel = Vector3.zero; np = Pos; trk = "x"; } }
            else if (vel.sqrMagnitude > .01f) trk = arcOn || !Grounded ? "l" : wkN ? "f" : "k";
            if (!arcOn && !Grounded && Fence != null && (np.x != Pos.x || np.z != Pos.z) && Fence(Pos, np)) { np = Pos; vel.x = 0; vel.z = 0; trk = "e"; } // ilu 57t: ääris ees → kukub otse alla trepile
            if (trk != null) TrAdd(trk); // ilu 56: StopN/StopP – roboti logile (miks Klotsu trepil paigale jääb)
            // kui juba kinni (nt alguskoht seina sees), lase välja kõndida – aga mitte üle kalju serva (robot 4: kukkus 6,7 m müürilt)
            Pos.x = np.x; Pos.z = np.z;
            if (trk == "x" || trk == "e") spdS = 0;
            Speed = new Vector2(vel.x, vel.z).magnitude;
            // kalle: pöörde sisse (pöördekiirus × kiirus), kiirendusel ette, pidurdusel taha
            if (dt > 1e-4f)
            {
                yawRate = U.Damp(yawRate, Mathf.DeltaAngle(prevYaw, Yaw) / dt, 10, dt); accS = U.Damp(accS, (Speed - prevSpd) / dt, 6, dt);
                prevYaw = Yaw; prevSpd = Speed;
                bool on = !Env.Hide("uuskond") && Grounded;
                leanR = U.Damp(leanR, on ? Mathf.Clamp(-yawRate * Speed * .011f, -15, 15) : 0, 7, dt);
                leanF = U.Damp(leanF, on ? Mathf.Clamp(accS * 1.7f, -7, 9) : 0, 5, dt);
                CamRig.RunK = U.Damp(CamRig.RunK, Mathf.InverseLerp(2.6f, RunSpeed, Speed), 2.5f, dt);
            }

            // hüppe ettevalmistus
            if (prep > 0) { prep -= dt; if (prep <= 0 && prepGo != null) { var g = prepGo; prepGo = null; g(); } }
            if (arcOn)
            {
                arcT += dt / arcDur; float u = Mathf.Clamp01(arcT);
                var p = Vector3.Lerp(arcA, arcB, u); p.y = Mathf.Lerp(arcA.y, arcB.y, u) + 4 * arcH * u * (1 - u);
                vy = (p.y - Pos.y) / Mathf.Max(dt, 1e-4f); Pos = p;
                if (u >= 1) { arcOn = false; Land(.8f); var cb = arcDone; arcDone = null; if (cb != null) cb(); }
                return;
            }
            float gy = Ground(Pos);
            if (Grounded)
            {
                if (gy > Pos.y + .2f && Speed > .2f) { vy = Mathf.Sqrt(2 * 22f * (gy - Pos.y + .25f)); Grounded = false; }   // aste üles → väike hüpe
                else if (gy < Pos.y - .08f) { Grounded = false; vy = 0; }
                else Pos.y = U.Damp(Pos.y, gy, 25, dt);
            }
            else
            {
                vy -= 22f * dt; Pos.y += vy * dt;
                if (Pos.y <= gy && vy <= 0) { Pos.y = gy; Land(Mathf.Clamp01(-vy / 10f)); }
            }
        }
        void Land(float hard) { Grounded = true; vy = 0; landT = 0; landHard = hard; }

        void Place()
        {
            if (root == null) return;
            transform.position = Pos; transform.rotation = Quaternion.Euler(0, Yaw, leanR * .5f); // väike kogu keha kalle pöördes, ülejäänu selgroos
        }

        // ---------- poosid ----------
        static void Sym(Pose p, int L, int R, Vector3 v) { p.R[L] = v; p.R[R] = new Vector3(v.x, -v.y, -v.z); }
        /// sõidupoos: jalgratas (istub, väntab), tõukeratas (seisab, tõukab jalaga), rula (külg ees, põlved kõverad)
        void SoitPose(Pose p, float dt)
        {
            soitPh += Speed * dt * 2.4f; float s = Mathf.Sin(soitPh), c = Mathf.Cos(soitPh), liigub = Mathf.Clamp01(Speed / .6f);
            for (int i = 11; i <= 16; i++) p.R[i] = Vector3.zero; p.R[0] = Vector3.zero;
            if (Soit == "ratas")
            {   // 05.12 Ott: „ei istu loomulikult“ — puusad sadulal (mitte raami sees), jalad IK-ga pedaalidel, käed juhtraual
                p.Off = new Vector3(0, .07f, -.15f); p.R[1] = new Vector3(16, 0, 0); p.R[4] = new Vector3(-12, 0, 0); Sym(p, 5, 8, new Vector3(-64, 0, -8)); Sym(p, 6, 9, new Vector3(-16, 0, 0));
                p.R[11] = new Vector3(-62 + 24 * s, 0, -4); p.R[12] = new Vector3(72 + 28 * c, 0, 0); p.R[13] = new Vector3(-10, 0, 0); p.R[14] = new Vector3(-62 - 24 * s, 0, 4); p.R[15] = new Vector3(72 - 28 * c, 0, 0); p.R[16] = new Vector3(-10, 0, 0);
            }
            else if (Soit == "touk")
            {
                float tk2 = liigub * Mathf.Max(0, Mathf.Sin(soitPh * .5f)); p.Off = new Vector3(0, .07f - .1f * tk2, -.04f); p.R[1] = new Vector3(10, 0, 0); Sym(p, 5, 8, new Vector3(-40, 0, -6)); Sym(p, 6, 9, new Vector3(-30, 0, 0));
                p.R[11] = new Vector3(-4, 0, -2); p.R[12] = new Vector3(8, 0, 0); float k = liigub * Mathf.Max(0, Mathf.Sin(soitPh * .5f)); p.R[14] = new Vector3(-10 + 42 * k * Mathf.Sin(soitPh), 0, 4); p.R[15] = new Vector3(10 + 30 * k, 0, 0);
            }
            else if (Soit == "rula")
            {
                p.Off = new Vector3(0, -.03f + s * .01f, 0); p.R[0] = new Vector3(0, 80, 0); p.R[1] = new Vector3(8, 0, -4); p.R[4] = new Vector3(0, -66, 0); p.R[3] = new Vector3(0, -8, 0); Sym(p, 5, 8, new Vector3(-6, 0, -24 - s * 4)); Sym(p, 6, 9, new Vector3(-24, 0, 0));
                Sym(p, 11, 14, new Vector3(-18, 0, -8)); Sym(p, 12, 15, new Vector3(34, 0, 0)); Sym(p, 13, 16, new Vector3(-14, 0, 0));
            }
        }

        /// 05.12: sõidu IK — jalad pedaalidel (ratas, pedaalid käivad ringi) / tõukeraua laual ja maas tõukamas / rula laual harkis; käed juhtraual
        void SoitIK()
        {
            if (T[11] == null || T[13] == null || T[14] == null || T[16] == null) return; var tr = transform; float liigub = Mathf.Clamp01(Speed / .6f);
            float sx = tr.InverseTransformPoint(T[11].position).x < 0 ? -1 : 1; // V jalg (T[11]) on −x pool
            System.Func<Vector3, Vector3> W = q => tr.TransformPoint(q); var ett = hips != null ? hips.forward : tr.forward;
            if (Soit == "ratas")
            {
                for (int j = 0; j < 2; j++) { float a = soitPh + j * Mathf.PI, xs = (j == 0 ? sx : -sx); var ped = new Vector3(xs * .13f, .32f + Mathf.Sin(a) * .12f, .02f + Mathf.Cos(a) * .12f); int i0 = j == 0 ? 11 : 14;
                    Ik2(T[i0], T[i0 + 1], T[i0 + 2], W(ped + new Vector3(0, .1f, -.03f)), ett + Vector3.up * .3f); T[i0 + 2].rotation = tr.rotation * Quaternion.Euler(8, 0, 0); }
                IkKasi(new Vector3(.26f, 1.06f, .4f), sx);
            }
            else if (Soit == "touk")
            {
                Ik2(T[11], T[12], T[13], W(new Vector3(sx * .06f, .13f + .113f, .02f)), ett); T[13].rotation = tr.rotation; // seisev jalg laual
                float ph = Mathf.Repeat(soitPh * .5f, Mathf.PI * 2), k = liigub; Vector3 maas = ph < Mathf.PI ? new Vector3(-sx * .2f, .115f, .06f - .42f * (ph / Mathf.PI)) : new Vector3(-sx * .17f, .12f + .16f * Mathf.Sin(ph - Mathf.PI), -.36f + .42f * ((ph - Mathf.PI) / Mathf.PI));
                var puhka = new Vector3(-sx * .06f, .13f + .113f, -.3f); Ik2(T[14], T[15], T[16], W(Vector3.Lerp(puhka, maas, k)), ett); T[16].rotation = tr.rotation;
                IkKasi(new Vector3(.22f, 1.02f, .36f), sx);
            }
            else if (Soit == "rula")
            {   // külg ees: esimene jalg ees, teine taga, varbad risti lauaga
                var fr = tr.rotation * Quaternion.Euler(0, 80, 0);
                Ik2(T[11], T[12], T[13], W(new Vector3(.02f, .13f + .113f, .24f)), ett); T[13].rotation = fr; Ik2(T[14], T[15], T[16], W(new Vector3(-.02f, .13f + .113f, -.24f)), ett); T[16].rotation = fr;
            }
        }
        void IkKasi(Vector3 juht, float sx)
        {
            if (T[5] == null || T[7] == null || T[8] == null || T[10] == null) return; var tr = transform;
            for (int j = 0; j < 2; j++) { int i0 = j == 0 ? 5 : 8; float xs = j == 0 ? sx : -sx; var h = tr.TransformPoint(new Vector3(xs * juht.x, juht.y, juht.z) + new Vector3(0, .05f, -.06f)); Ik2(T[i0], T[i0 + 1], T[i0 + 2], h, -tr.up + tr.right * xs * .8f - tr.forward * .3f); }
        }
        /// kahe luuga IK: a (puus/õlg) → b (põlv/küünar) → c (pahkluu/ranne) sihtpunkti; vint = kuhu põlv/küünar paindub
        static void Ik2(Transform a, Transform b, Transform c, Vector3 siht, Vector3 vint)
        {
            if (a == null || b == null || c == null) return; var pa = a.position; float la = (b.position - pa).magnitude, lb = (c.position - b.position).magnitude; if (la < 1e-4f || lb < 1e-4f) return;
            var d = siht - pa; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(la - lb) + .01f, la + lb - .002f); var u = d.normalized; var n = Vector3.ProjectOnPlane(vint, u); if (n.sqrMagnitude < 1e-6f) n = Vector3.ProjectOnPlane(Vector3.up, u); n.Normalize();
            float x = (la * la - lb * lb + L * L) / (2 * L), y = Mathf.Sqrt(Mathf.Max(0, la * la - x * x)); var kesk = pa + u * x + n * y;
            a.rotation = Quaternion.FromToRotation(b.position - pa, kesk - pa) * a.rotation; b.rotation = Quaternion.FromToRotation(c.position - b.position, pa + u * L - b.position) * b.rotation;
        }

        void IdlePose(Pose p)
        {
            p.Clear();
            float br = Mathf.Sin(t * 1.7f);
            p.Off = new Vector3(0, br * .008f, 0);
            p.R[0] = new Vector3(0, 0, Mathf.Sin(t * .45f) * 1.6f);
            p.R[1] = new Vector3(1.5f + br * 1.4f, 0, -p.R[0].z * .6f);
            Sym(p, 5, 8, new Vector3(4 + br * 2, 0, -5 - br * 1.5f));
            Sym(p, 6, 9, new Vector3(-10, 0, 0));
            Sym(p, 7, 10, new Vector3(0, 0, 0));
            Sym(p, 11, 14, new Vector3(-2, 0, -2)); Sym(p, 12, 15, new Vector3(4, 0, 0)); Sym(p, 13, 16, new Vector3(-2, 0, 2));
            // pilk: vahel vaatab ringi
            nextLook -= Time.deltaTime;
            if (nextLook < 0) { nextLook = 2.2f + U.Hash((int)(t * 10), 3, 7) * 3.5f; lookYawT = (U.Hash((int)(t * 10), 4, 7) - .5f) * 70; if (U.Hash((int)(t * 10), 5, 7) < .35f) lookYawT = 0; }
        }
        // ---------- kõnd ja jooks inimese kõnnianalüüsi järgi (veebi KY.GAIT, O-181): puusa, põlve, pahkluu nurk sammutsükli % kaupa ----------
        // [faas, nurk °]; painutus ette = +. Kõnd: kand maha 0 %, varbad maast 60 %; jooks: maas 0–30 %, lend 30–50 %. Käed vastasjala faasis.
        class Gait { public float[][] hip, knee, ank; public float sh0, sh1, el0, el1, pel, lean, sway, fly, fw0, fw1, st0, st1; }
        static readonly Gait GW = new Gait
        {
            hip = new[] { new[] { 0f, 32 }, new[] { .1f, 28 }, new[] { .3f, 8 }, new[] { .5f, -16 }, new[] { .6f, -6 }, new[] { .7f, 18 }, new[] { .85f, 34 }, new[] { 1f, 32 } },
            knee = new[] { new[] { 0f, 4 }, new[] { .15f, 17 }, new[] { .4f, 4 }, new[] { .6f, 38 }, new[] { .72f, 60 }, new[] { .86f, 28 }, new[] { .95f, 6 }, new[] { 1f, 4 } },
            ank = new[] { new[] { 0f, 0 }, new[] { .07f, -6 }, new[] { .3f, 5 }, new[] { .45f, 10 }, new[] { .62f, -16 }, new[] { .72f, -2 }, new[] { .86f, 2 }, new[] { 1f, 0 } },
            sh0 = 16, sh1 = 3, el0 = 18, el1 = .7f, pel = .08f, lean = .04f, sway = .018f, fly = 0, st0 = .12f, st1 = .46f
        };
        static readonly Gait GR = new Gait
        {
            hip = new[] { new[] { 0f, 40 }, new[] { .12f, 24 }, new[] { .3f, -24 }, new[] { .45f, -2 }, new[] { .6f, 40 }, new[] { .78f, 62 }, new[] { .9f, 50 }, new[] { 1f, 40 } },
            knee = new[] { new[] { 0f, 22 }, new[] { .12f, 42 }, new[] { .3f, 16 }, new[] { .45f, 80 }, new[] { .62f, 110 }, new[] { .78f, 85 }, new[] { .9f, 40 }, new[] { 1f, 22 } },
            ank = new[] { new[] { 0f, 4 }, new[] { .12f, 16 }, new[] { .3f, -24 }, new[] { .45f, -8 }, new[] { .65f, 4 }, new[] { .88f, 8 }, new[] { 1f, 4 } },
            sh0 = 40, sh1 = 6, el0 = 85, el1 = .12f, pel = .11f, lean = .17f, sway = .012f, fly = .06f, fw0 = .3f, fw1 = .5f, st0 = .03f, st1 = .27f
        };
        /// perioodiline Catmull-Rom võtmekaadrite vahel (viimane = esimene faasil 1)
        static float CR(float[][] kf, float f)
        {
            f = f - Mathf.Floor(f); int n = kf.Length - 1, i = 0; while (i < n - 1 && kf[i + 1][0] <= f) i++;
            System.Func<int, Vector2> P = j => { int m = ((j % n) + n) % n, o = Mathf.FloorToInt(j / (float)n); return new Vector2(kf[m][0] + o, kf[m][1]); };
            Vector2 p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2); float t = (f - p1.x) / (p2.x - p1.x);
            float m1 = (p2.y - p0.y) / (p2.x - p0.x) * (p2.x - p1.x), m2 = (p3.y - p1.y) / (p3.x - p1.x) * (p2.x - p1.x), t2 = t * t, t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * p1.y + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2.y + (t3 - t2) * m2;
        }
        float legU = .38f, legL = .36f, strideW = 1.36f, strideR = 2.64f; // reie, sääre pikkus; tsükli pikkus (m), mille juures maas olev jalg ei libise
        float Az(Gait g, float q) { float t1 = -CR(g.hip, q) * Mathf.Deg2Rad, t2 = CR(g.knee, q) * Mathf.Deg2Rad; return -legU * Mathf.Sin(t1) - legL * Mathf.Sin(t1 + t2); }
        void Strides()
        {
            strideW = (Az(GW, GW.st0) - Az(GW, GW.st1)) / (GW.st1 - GW.st0);
            strideR = (Az(GR, GR.st0) - Az(GR, GR.st1)) / (GR.st1 - GR.st0);
        }
        /// pahkluu kõrgus puusast (külgvaates), et tald jääks maha
        float Drop(float hipDeg, float kneeDeg) { float t1 = -hipDeg * Mathf.Deg2Rad, t2 = kneeDeg * Mathf.Deg2Rad; return legU * Mathf.Cos(t1) + legL * Mathf.Cos(t1 + t2); }
        void GaitPose(Pose p, float ph, bool running)
        {
            p.Clear(); var g = running ? GR : GW; float f = ph / (Mathf.PI * 2); f -= Mathf.Floor(f);
            float c = Mathf.Cos(2 * Mathf.PI * f), R2D = Mathf.Rad2Deg; float maxDrop = 0;
            for (int sd = 0; sd < 2; sd++)
            {
                float q = f + (sd == 0 ? 0 : .5f); int L = sd == 0 ? 11 : 14, A = sd == 0 ? 5 : 8; float sg = sd == 0 ? -1 : 1;
                float hip = CR(g.hip, q), kn = Mathf.Clamp(CR(g.knee, q), 0, 140), an = Mathf.Clamp(CR(g.ank, q), -43, 48); // põlv ja pahkluu: hingliigesed, piiratud
                p.R[L] = new Vector3(-hip, 0, 0); p.R[L + 1] = new Vector3(kn, 0, 0); p.R[L + 2] = new Vector3(-an, 0, 0);
                maxDrop = Mathf.Max(maxDrop, Drop(hip, kn));
                float sh = g.sh0 * Mathf.Cos(2 * Mathf.PI * (q + .5f)) + g.sh1, el = Mathf.Clamp(g.el0 + g.el1 * Mathf.Max(0, sh), 0, 140); // käsi = vastasjala faas; küünarnukk paindub ainult ette
                p.R[A] = new Vector3(-sh, 0, sg * 3.5f); p.R[A + 1] = new Vector3(-el, 0, 0);
            }
            // vaagen pöörleb koos ette mineva jalaga, rind vastu, pea vaatab otse; tald maas (vaagen langeb painutatud jalgadega), jooksus lend
            p.R[0] = new Vector3(0, -g.pel * c * R2D, 0); p.R[1] = new Vector3(g.lean * R2D, g.pel * 1.5f * c * R2D, 0); p.R[4] = new Vector3(-g.lean * .6f * R2D, -g.pel * .5f * c * R2D, 0);
            float hp = f % .5f, fl = g.fly > 0 && hp > g.fw0 ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((hp - g.fw0) / (g.fw1 - g.fw0))) : 0;
            p.Off = new Vector3(g.sway * Mathf.Sin(2 * Mathf.PI * f), maxDrop - (legU + legL) + g.fly * fl, 0);
        }
        void AirPose(Pose p)
        {
            p.Clear();
            float up = Mathf.Clamp(vy / 6f, -1, 1);
            p.Off = new Vector3(0, -.05f, 0);
            p.R[1] = new Vector3(6 - up * 6, 0, 0);
            Sym(p, 5, 8, new Vector3(-55 - up * 40, 0, -35 - up * 10));
            Sym(p, 6, 9, new Vector3(-35, 0, 0));
            p.R[11] = new Vector3(-55 + up * 15, 0, -4); p.R[12] = new Vector3(75 - up * 20, 0, 0); p.R[13] = new Vector3(-15, 0, 0);
            p.R[14] = new Vector3(-25 - up * 10, 0, 4); p.R[15] = new Vector3(55, 0, 0); p.R[16] = new Vector3(-10, 0, 0);
            p.R[4] = new Vector3(-8 * up, 0, 0);
        }
        void Crouch(Pose p, float k)
        {   // kükk (hüppe ettevalmistus ja maandumine)
            p.Off += new Vector3(0, -.22f * k, 0);
            p.R[1].x += 18 * k;
            p.R[11].x += -40 * k; p.R[14].x += -40 * k; p.R[12].x += 75 * k; p.R[15].x += 75 * k; p.R[13].x += -35 * k; p.R[16].x += -35 * k;
            p.R[5].x += -20 * k; p.R[8].x += -20 * k; p.R[5].z += -15 * k; p.R[8].z += 15 * k;
        }

        void ActPose(Pose p, float at)
        {
            p.Copy(basePose);
            float s;
            switch (act)
            {
                case "wave":
                    p.R[8] = new Vector3(-150, 0, 28 + Mathf.Sin(at * 10) * 16); p.R[9] = new Vector3(-35 + Mathf.Sin(at * 10 + 1) * 12, 0, 0); p.R[10] = new Vector3(0, 0, Mathf.Sin(at * 10) * 15);
                    p.R[4] = new Vector3(-4, 0, Mathf.Sin(at * 5) * 6); break;
                case "point":
                    p.R[8] = new Vector3(-85, -10, 8); p.R[9] = new Vector3(-6, 0, 0); p.R[4] = new Vector3(0, 8, 0); break;
                case "show": // näitab käega kõrvale
                    p.R[8] = new Vector3(-60, 0, 55); p.R[9] = new Vector3(-10, 0, 0); p.R[4] = new Vector3(0, 25, 0); break;
                case "look": // käsi silmade kohal
                    p.R[8] = new Vector3(-125, 0, 40); p.R[9] = new Vector3(-115, 0, 0); p.R[4] = new Vector3(-6, Mathf.Sin(at * 1.2f) * 35, 0); break;
                case "hold": // hoiab midagi kahe käega ees
                    Sym(p, 5, 8, new Vector3(-55, 0, -8)); Sym(p, 6, 9, new Vector3(-55, 0, 0)); p.R[4] = new Vector3(14, 0, 0); break;
                case "cheer":
                    s = Mathf.Abs(Mathf.Sin(at * 6));
                    Sym(p, 5, 8, new Vector3(-165, 0, -22 - s * 8)); Sym(p, 6, 9, new Vector3(-15, 0, 0));
                    p.Off = new Vector3(0, -.06f + s * .1f, 0); Sym(p, 11, 14, new Vector3(-15 * (1 - s), 0, -2)); Sym(p, 12, 15, new Vector3(30 * (1 - s), 0, 0)); Sym(p, 13, 16, new Vector3(-15 * (1 - s), 0, 0));
                    p.R[4] = new Vector3(-12, 0, 0); break;
                case "dance":
                    {
                        float ph = at * 7, sn = Mathf.Sin(ph), cs = Mathf.Cos(ph);
                        p.Off = new Vector3(sn * .06f, -.05f + Mathf.Abs(sn) * .07f, 0);
                        p.R[0] = new Vector3(0, sn * 14, sn * 7); p.R[1] = new Vector3(4, -sn * 10, -sn * 8);
                        p.R[5] = new Vector3(-90 + sn * 60, 0, -40); p.R[8] = new Vector3(-90 - sn * 60, 0, 40);
                        Sym(p, 6, 9, new Vector3(-70, 0, 0));
                        p.R[11] = new Vector3(Mathf.Min(0, sn) * 45, 0, -4); p.R[12] = new Vector3(Mathf.Max(0, -sn) * 70 + 5, 0, 0);
                        p.R[14] = new Vector3(Mathf.Min(0, -sn) * 45, 0, 4); p.R[15] = new Vector3(Mathf.Max(0, sn) * 70 + 5, 0, 0);
                        p.R[4] = new Vector3(cs * 6, sn * 10, sn * 8);
                        break;
                    }
                case "sit": // istub (pakule / maha), vaagen ~0,5 m
                    p.Off = new Vector3(0, -.45f + Mathf.Sin(at * 1.7f) * .006f, -.06f);
                    p.R[0] = Vector3.zero; p.R[1] = new Vector3(6, 0, 0);
                    Sym(p, 11, 14, new Vector3(-86, 0, -6)); Sym(p, 12, 15, new Vector3(86, 0, 0)); Sym(p, 13, 16, new Vector3(0, 0, 0));
                    Sym(p, 5, 8, new Vector3(-38, 0, -10)); Sym(p, 6, 9, new Vector3(-42, 0, 0));
                    break;
                case "crouch":
                    p.Off = new Vector3(0, -.42f, -.05f); p.R[1] = new Vector3(32, 0, 0); p.R[3] = new Vector3(8, 0, 0); p.R[4] = new Vector3(18, 0, 0);
                    Sym(p, 11, 14, new Vector3(-80, 0, -12)); Sym(p, 12, 15, new Vector3(130, 0, 0)); Sym(p, 13, 16, new Vector3(-52, 0, 0));
                    Sym(p, 5, 8, new Vector3(-55, 0, -10)); Sym(p, 6, 9, new Vector3(-40, 0, 0)); break;
                case "stretch": // ringutab
                    s = U.Bell(at, 0, Mathf.Max(1.6f, actDur));
                    Sym(p, 5, 8, new Vector3(-170 * s, 0, -25 * s - 5)); Sym(p, 6, 9, new Vector3(-10, 0, 0));
                    p.R[1] = new Vector3(-10 * s, 0, Mathf.Sin(at * 2) * 4 * s); p.R[4] = new Vector3(-18 * s, 0, 0); p.Off = new Vector3(0, .03f * s, 0);
                    Sym(p, 13, 16, new Vector3(18 * s, 0, 0)); break;
                case "fall": // saba lõi pikali: kukub selili ja tõuseb
                    {
                        float k = at < .35f ? U.EaseOut(at / .35f) : at < 1.4f ? 1 : 1 - U.EaseInOut((at - 1.4f) / .8f);
                        float bounce = at > .35f && at < .7f ? Mathf.Sin((at - .35f) / .35f * Mathf.PI) * .06f : 0;
                        p.Off = new Vector3(0, -.62f * k + bounce, -.3f * k);
                        p.R[0] = new Vector3(-55 * k, 0, 0); p.R[1] = new Vector3(-10 * k, 0, 0); p.R[4] = new Vector3(18 * k, 0, 0);
                        Sym(p, 11, 14, new Vector3(-85 * k, 0, -10 * k)); Sym(p, 12, 15, new Vector3(25 * k, 0, 0)); Sym(p, 13, 16, new Vector3(10 * k, 0, 0));
                        float fl = Mathf.Sin(at * 18) * 20 * (at < .6f ? 1 : 0);
                        p.R[5] = new Vector3(-140 * k + fl, 0, -35 * k); p.R[8] = new Vector3(-140 * k - fl, 0, 35 * k); Sym(p, 6, 9, new Vector3(-20, 0, 0));
                        break;
                    }
                case "stomp": // trambib nagu dinosaurus
                    {
                        float cyc = at % 1.1f; int side = ((int)(at / 1.1f)) % 2; float lift = cyc < .45f ? U.EaseOut(cyc / .45f) : 1 - U.EaseOut((cyc - .45f) / .15f); lift = Mathf.Clamp01(lift);
                        int hp = side == 0 ? 11 : 14;
                        p.R[hp] = new Vector3(-75 * lift, 0, 0); p.R[hp + 1] = new Vector3(85 * lift, 0, 0); p.R[hp + 2] = new Vector3(-10 * lift, 0, 0);
                        p.R[0] = new Vector3(0, 0, (side == 0 ? 4 : -4) * lift);
                        Sym(p, 5, 8, new Vector3(-45, 0, -12)); Sym(p, 6, 9, new Vector3(-65, 0, 0)); Sym(p, 7, 10, new Vector3(40, 0, 0));
                        p.R[1] = new Vector3(12, 0, 0); p.R[4] = new Vector3(-10, 0, 0); p.Off = new Vector3(0, -.08f, 0);
                        break;
                    }
                case "surprised":
                    s = U.Bell(at, 0, 1.2f);
                    Sym(p, 5, 8, new Vector3(-35 * s, 0, -30 * s)); Sym(p, 6, 9, new Vector3(-60 * s, 0, 0)); p.R[1] = new Vector3(-8 * s, 0, 0); p.R[4] = new Vector3(-10 * s, 0, 0); p.Off = new Vector3(0, .05f * s, 0);
                    break;
                case "tiptoe": // hiilib
                    p.R[1].x += 14; p.R[4].x -= 8; Sym(p, 5, 8, new Vector3(-30, 0, -20)); Sym(p, 6, 9, new Vector3(-70, 0, 0)); break;
                case "pull": // tõmbab (köit / kedagi) mõlema käega
                    s = Mathf.Sin(at * 5) * .5f + .5f;
                    Sym(p, 5, 8, new Vector3(-75 + 20 * s, 0, -6)); Sym(p, 6, 9, new Vector3(-25 - 30 * s, 0, 0)); p.R[1] = new Vector3(-14 * s, 0, 0); p.Off = new Vector3(0, -.12f, -.1f * s);
                    Sym(p, 11, 14, new Vector3(-25, 0, -5)); Sym(p, 12, 15, new Vector3(35, 0, 0)); Sym(p, 13, 16, new Vector3(-10, 0, 0)); break;
            }
        }

        void Animate(float dt)
        {
            // gaidi faas kiiruse järgi: tsükli pikkus (m) kõnd 1,25 / jooks 2,3
            runW = U.Damp(runW, Env.Hide("uuskond") ? Mathf.InverseLerp(2.4f, 3.8f, Speed) : Mathf.InverseLerp(2.3f, 2.9f, Speed), 8, dt); // uus: kiire kõnd kuni 2,3 m/s, siis lühike üleminek jooksule (pikk segu andis kükitava sörgi, robot 24.11)
            float stride = Mathf.Lerp(strideW, strideR, runW);
            phase += Speed / stride * Mathf.PI * 2 * dt;
            moveW = U.Damp(moveW, Mathf.Clamp01(Speed / .45f), 10, dt);
            airW = U.Damp(airW, Grounded && !arcOn ? 0 : 1, Grounded ? 14 : 10, dt);

            IdlePose(idle); GaitPose(walk, phase, false); GaitPose(run, phase, true); AirPose(air);
            walk.Mix(run, runW);
            basePose.Copy(idle); basePose.Mix(walk, moveW); basePose.Mix(air, airW);
            if (prep > 0) Crouch(basePose, 1 - prep / .13f * .3f);
            landT += dt; if (landT < .3f) Crouch(basePose, U.Bell(landT, 0, .3f) * (.4f + landHard * .6f));
            cur.Copy(basePose);
            // tegevus
            if (act != null)
            {
                actT += dt; actW = U.Damp(actW, 1, 9, dt);
                ActPose(actP, actT); cur.Mix(actP, actW, actUpper);
                if (actDur > 0 && actT > actDur && !actHold) { var e = actEnd; act = null; actEnd = null; if (e != null) e(); }
            }
            else if (actW > .001f) { actW = U.Damp(actW, 0, 8, dt); ActPoseFade(dt); }
            if (!string.IsNullOrEmpty(Soit) && act == null) SoitPose(cur, dt); // O-305
            bool soitIk = !string.IsNullOrEmpty(Soit) && act == null && actW < .05f;

            // pilk (pea pööre)
            float wantYaw = lookYawT * (1 - moveW) + HeadYawExtra + turnLook; // pea vaatab pöörde suunda enne keha
            if (hasLookTarget || LookAt != null)
            {
                var tp = LookAt != null ? LookAt.position : lookTarget;
                var d = transform.InverseTransformDirection(tp - head.position); wantYaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -70, 70);
                lookPitch = U.Damp(lookPitch, Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -30, 35), 6, dt);
            }
            else lookPitch = U.Damp(lookPitch, 0, 4, dt);
            lookYaw = U.Damp(lookYaw, wantYaw, 5, dt);
            cur.R[4] += new Vector3(lookPitch * .7f, lookYaw * .7f, 0); cur.R[3] += new Vector3(lookPitch * .3f, lookYaw * .3f, 0);

            cur.R[1] += new Vector3(leanF, 0, leanR * .65f); cur.R[4] += new Vector3(-leanF * .5f, 0, -leanR * .4f); // selg kaldub, pea jääb otse
            Apply(cur);
            if (soitIk) SoitIK();

            // silmad: pilgutus ja tuju
            blinkT -= dt; if (blinkT < 0) { blinking = .13f; blinkT = 2.4f + U.Hash((int)(t * 7), 1, 1) * 3.2f; }
            if (moodT > 0) moodT -= dt; else mood = 0;
            int fm = mood; if (blinking > 0) { blinking -= dt; if (fm != 2) fm = 1; }
            if (act == "stretch" && actT > .3f && actT < actDur - .2f) fm = 1;
            if (faceMat != null) faceMat.SetTexture("_BaseMap", faces[fm]);
            if (lids != null)
            {   // puidust Klotsu: laud kinni (kujuvõti), pilk liigub
                float lw = fm == 1 ? 100 : fm == 2 ? 35 : 0;
                foreach (var l in lids) if (l != null && l.sharedMesh != null && l.sharedMesh.blendShapeCount > 0) l.SetBlendShapeWeight(0, lw);
                nextGaze -= dt; if (nextGaze < 0) { nextGaze = .8f + U.Hash((int)(t * 13), 6, 7) * 2.6f; gazeTx = (U.Hash((int)(t * 13), 7, 7) - .5f) * (U.Hash((int)(t * 13), 8, 7) < .5f ? .2f : 1); gazeTy = (U.Hash((int)(t * 13), 9, 7) - .5f) * .5f; }
                float ka = Mathf.Min(1, dt * 18); gazeX += (gazeTx - gazeX) * ka; gazeY += (gazeTy - gazeY) * ka;
                foreach (var e in irises) if (e != null) e.localRotation = Quaternion.Euler(-gazeY * .22f * Mathf.Rad2Deg, gazeX * .28f * Mathf.Rad2Deg, 0);
            }
        }
        Pose fadeFrom = new Pose();
        void ActPoseFade(float dt)
        {
            // tegevuse lõpp: segame viimase tegevusposi tagasi
            if (actW < .01f) return;
            cur.Mix(actP, actW, actUpper);
        }

        void Apply(Pose p)
        {
            hips.localPosition = hipsRest + p.Off;
            hips.localRotation = Quaternion.Euler(p.R[0]);
            spine.localRotation = Quaternion.Euler(p.R[1] + p.R[2]);
            for (int i = 3; i < Pose.J; i++) if (T[i] != null) T[i].localRotation = Quaternion.Euler(p.R[i]);
            // maandumise lömastus
            float sq = landT < .25f ? U.Bell(landT, 0, .25f) * .1f * landHard : 0;
            float st = !Grounded && vy > 2 ? Mathf.Clamp01(vy / 12f) * .06f : 0;
            root.localScale = new Vector3(1 + sq * .6f - st * .4f, 1 - sq + st, 1 + sq * .6f - st * .4f) * Mastaap;
        }

        void Secondary(float dt)
        {
            // idu vetruv järelliikumine (pea kiirendusest) + tuul
            if (head == null) return;
            var hv = (head.position - lastHeadPos) / Mathf.Max(dt, 1e-4f); var ha = (hv - lastHeadVel) / Mathf.Max(dt, 1e-4f);
            lastHeadPos = head.position; lastHeadVel = hv;
            var la = head.InverseTransformDirection(ha);
            float k = 120, c = 9;
            var force = new Vector2(-la.z, la.x) * .9f;
            sproutV += (force - sproutA * k - sproutV * c) * dt; sproutA += sproutV * dt;
            sproutA = Vector2.ClampMagnitude(sproutA, 50);
            float w = Wind * (Mathf.Sin(t * 23) * 12 + Mathf.Sin(t * 37) * 7);
            sprout.localRotation = Quaternion.Euler(sproutA.x + w * .4f, 0, sproutA.y + w);
        }

        public Vector3 HeadPos { get { return head.position + Vector3.up * .3f; } }
        public Transform Head { get { return head; } }
        public Transform HandR { get { return T[10]; } }
    }
}
