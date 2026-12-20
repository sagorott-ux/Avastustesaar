// Kaamera: mängus järgib Klotsut (lohistades pööra, kaks sõrme = suum), filmis kaadrid (sõit, ring, käeshoitav värin)
using System;
using UnityEngine;

namespace Klotsi
{
    public class CamRig : MonoBehaviour
    {
        public static CamRig I;
        public Camera Cam;
        public Transform Target; public Func<Vector3, float> Ground = p => 0;
        public float Yaw = 0, Pitch = 24, Dist = 8.5f; float yawV, userT = 99;
        /// 0..1 jooksu hoog (Klotsu): kaamera jääb jooksus veidi kaugemale ja vaade laiemaks
        public static float RunK;
        /// takistus peale maapinna ja põrkekehade (puud on instantsid ilma põrkekehata): Kodu2.InTree
        public Func<Vector3, bool> Solid = p => false;
        /// Klotsu silmade koht (esimese isiku vaade); null = sihtmärk + 1,7 m
        public Func<Vector3> Eye; public Action<bool> HideTarget;
        // VAADE (Ott 19.11, O-238): 0 selja tagant, 1 Klotsu silmad (käsi näha), 2 kaugelt
        public int View; public Action<int> OnView; float eyePitch = 4, squeeze; Transform arm; float armT;
        public static readonly string[] ViewName = { "TAGANT", "SILMAD", "KAUGELT" };
        static readonly float[] VD = { 6.5f, 0, 16f }, VP = { 18, 4, 36 };
        /// viimase kaadri mõõdud (kontrollrobot): kui palju kaamerat tõmmati, kas kaamera on millegi sees
        float offP, offY, tgtP, tgtY, searchT, big; bool nearHid; float hidWant; const float PTOP = 82;
        /// Klotsu peidus, sest kaamera on liiga lähedal (kontrollrobot)
        public bool TargetHidden { get { return nearHid; } }
        static int seesI = -1; static bool SeesG { get { if (seesI < 0) seesI = Env.Hide("kamsees") ? 0 : 1; return seesI == 1; } } // ilu 56u: lipp kamsees
        static int guardI = -1; static bool Guard { get { if (guardI < 0) guardI = Env.Hide("kaamerakaitse") ? 0 : 1; return guardI == 1; } } // ilu 34: lipp kaamerakaitse
        static readonly Vector3[] PD = { Vector3.left, Vector3.right, Vector3.forward, Vector3.back, Vector3.up, new Vector3(1, 0, 1).normalized, new Vector3(-1, 0, 1).normalized, new Vector3(1, 0, -1).normalized, new Vector3(-1, 0, -1).normalized };
        Vector3 pushS, eyePush;
        static int rotI = -1; static bool RotG { get { if (rotI < 0) rotI = Env.Hide("kaamerapööre") ? 0 : 1; return rotI == 1; } } // ilu 35: lipp kaamerapööre
        Vector3 lastTP, headV; float revT, yawVel, offYV, offPV; bool tpInit;
        /// ilu 36: kogu kaamera olek (robot võtab vahepeal teise vaate pildi ja taastab selle – kaamera ei hüppa)
        public struct State { public int view; public float yaw, pitch, dist, offP, offY, tgtP, tgtY, fov, squeeze, yawVel, offYV, offPV, revT, eyePitch; public Vector3 cur, look, lastTP, headV, pushS; public bool nearHid, tpInit; }
        public State Save() { return new State { view = View, yaw = Yaw, pitch = Pitch, dist = Dist, offP = offP, offY = offY, tgtP = tgtP, tgtY = tgtY, fov = Cam.fieldOfView, squeeze = squeeze, yawVel = yawVel, offYV = offYV, offPV = offPV, revT = revT, eyePitch = eyePitch, cur = cur, look = look, lastTP = lastTP, headV = headV, pushS = pushS, nearHid = nearHid, tpInit = tpInit }; }
        public void Restore(State s)
        {
            if (View != s.view) SetView(s.view);
            Yaw = s.yaw; Pitch = s.pitch; Dist = s.dist; offP = s.offP; offY = s.offY; tgtP = s.tgtP; tgtY = s.tgtY; Cam.fieldOfView = s.fov; squeeze = s.squeeze; yawVel = s.yawVel; offYV = s.offYV; offPV = s.offPV; revT = s.revT; eyePitch = s.eyePitch;
            cur = s.cur; look = s.look; lastTP = s.lastTP; headV = s.headV; pushS = s.pushS; tpInit = s.tpInit; first = false; userT = 99;
            if (nearHid != s.nearHid && HideTarget != null) HideTarget(s.nearHid); nearHid = s.nearHid;
        }
        /// ilu 39: kaamera maapind – katus/sild/kaar Klotsu pea kohal ei ole maapind (enne tõsteti kaamera üle 1,15 m kõrgemal oleva pinna → sillutise/katuse sisse, tee_0066)
        public float GroundAt(Vector3 q)
        {
            float g = Ground(q); if (Target == null) return g;
            float ty = Target.position.y; if (g <= ty + 1.6f || q.y >= g) return g; // pind kaamera all = päris maapind (katus, sild)
            float g2 = Ground(new Vector3(q.x, ty + .3f, q.z)); return g2 <= ty + 1.6f ? g2 : g;
        }
        /// vaba kaugus Klotsu peast kaamera suunas (põrkekehad, maapind, puud)
        float Free(Vector3 tp, float pitch, float yaw, float full)
        {
            var back = -(Quaternion.Euler(pitch, yaw, 0) * Vector3.forward); float d = full; RaycastHit hit;
            // väiksem kera (Klotsu pea müüri ääres: kera, mis algab seina sees, ei näe seda seina) + iga proovipunkti ümber 0,4 m vaba ruum (robot 6: tume müürikiil kaadri all)
            if (Physics.SphereCast(tp, .3f, back, out hit, full, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) d = Mathf.Min(d, Mathf.Max(.9f, hit.distance - .2f)); // robot 8: kitsas trepp, sein < 0,4 m → raadius .3
            for (int k = 1; k <= 12; k++)
            {
                float s = full * k / 12f; if (s > d) break;
                var q = tp + back * s;
                if (q.y < GroundAt(q) + .45f || Solid(q) || (s > .7f && Physics.CheckSphere(q, .4f, Kodu2.NoFence, QueryTriggerInteraction.Ignore))) { d = Mathf.Max(.9f, s - full * .08f); break; }
            }
            return d;
        }
        float snapT = -9, srchP, srchY, dbgCamT;
        static int hypI = -1; static bool HypG { get { if (hypI < 0) hypI = Env.Hide("kaamhyppe") ? 0 : 1; return hypI == 1; } } // ilu 57n
        static int narI = -1; static bool NarrowG { get { if (narI < 0) narI = Env.Hide("kitsastanav") ? 0 : 1; return narI == 1; } } // ilu 40: lipp kitsastanav
        float narrowS, freeT, pullT = -9; static readonly float[] SA = { 0, 20, -20 };
        /// vaba kaugus Klotsu peast küljele (kuni 3 m; 3 kiirt ±20°, lühim)
        float Side(Vector3 tp, float yaw)
        {
            float m = 3; RaycastHit h;
            foreach (var a in SA) if (Physics.Raycast(tp, Quaternion.Euler(0, yaw + a, 0) * Vector3.forward, out h, 3, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) m = Mathf.Min(m, h.distance);
            if (Linn) foreach (var a in SA) { var dv = Quaternion.Euler(0, yaw + a, 0) * Vector3.forward; for (float s = .3f; s < m; s += .3f) if (Solid(tp + dv * s)) { m = s; break; } }
            return m;
        }
        public float LastFull, LastDist; public bool LastInside, LastBlocked;
        // O-311 (Ott 06.12 „kaamera lõikab pidevalt objekte ja fookus käib üles-alla“): LINN = kollaideriteta majad (Kuressaare) – majad Solid-iga ka vaatejoonel ja küljel,
        // kaamera ei tõuse ülaltvaatesse (≤ +28°), tagasi tavavaatesse alles 1,5 s vaba vaate järel, Klotsu pea kõrgus silutud (munakivi), puuvõrad kaamera ees hajuvad (KuresLeht _KamA/_KamB)
        public bool Linn; public Func<Vector3, bool> SeesLisa; float tpY; bool tpYOk;
        bool Kinni(Vector3 a, Vector3 b)
        {
            if (Physics.Linecast(a, b, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) return true; if (!Linn) return false;
            float L = Vector3.Distance(a, b); int n = Mathf.CeilToInt(L / .5f); for (int k = 1; k < n; k++) if (Solid(Vector3.Lerp(a, b, k / (float)n))) return true; return false;
        }
        // roboti mõõdik: kalde liikumine (°/s), kalde ja kauguse hüpped (1 s aknas > 10° / > 2,5 m), aeg kaamera millegi sees, aeg Klotsu varjatud
        public float MootT, MootLiik, MootSees, MootVarj; public int MootHyp, MootDHyp; float mP0 = -999, mAken, mPmin = 999, mPmax = -999, mDmin = 999, mDmax = -999;
        /// O-311 robot: miks kaamera sees / Klotsu varjatud (maa, maja, tüvi, võra, tegelane) ja kus (kuni 12 kohta, ≥ 8 m vahega)
        public Func<Vector3, string> Miks; public readonly System.Collections.Generic.Dictionary<string, float> MootMiks = new System.Collections.Generic.Dictionary<string, float>(); public readonly System.Collections.Generic.List<Vector3> MootKohad = new System.Collections.Generic.List<Vector3>();
        void MiksLisa(string k, float dt, Vector3 q) { float o; MootMiks.TryGetValue(k, out o); MootMiks[k] = o + dt; if (MootKohad.Count < 12) { foreach (var c in MootKohad) if ((c - q).sqrMagnitude < 64) return; MootKohad.Add(q); } }
        public void MootNulli() { MootMiks.Clear(); MootKohad.Clear(); MootT = MootLiik = MootSees = MootVarj = 0; MootHyp = MootDHyp = 0; mP0 = -999; mAken = 0; mPmin = mDmin = 999; mPmax = mDmax = -999; }
        void Moot(Vector3 cp, Vector3 tp, float dt)
        {
            var d = cp - tp; float L = d.magnitude; if (L < .05f || dt <= 0 || dt > .25f) { mP0 = -999; return; }
            float p = Mathf.Asin(Mathf.Clamp(d.y / L, -1, 1)) * Mathf.Rad2Deg; MootT += dt; if (mP0 > -900) MootLiik += Mathf.Abs(p - mP0); mP0 = p;
            mPmin = Mathf.Min(mPmin, p); mPmax = Mathf.Max(mPmax, p); mDmin = Mathf.Min(mDmin, L); mDmax = Mathf.Max(mDmax, L); mAken += dt;
            if (mAken >= 1) { if (mPmax - mPmin > 10) MootHyp++; if (mDmax - mDmin > 2.5f) MootDHyp++; mAken = 0; mPmin = mDmin = 999; mPmax = mDmax = -999; }
            if (Physics.CheckSphere(cp, .12f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) || Solid(cp) || (SeesLisa != null && SeesLisa(cp))) { MootSees += dt; if (Miks != null) MiksLisa("sees:" + Miks(cp), dt, cp); }
            var tpL = tp + (cp - tp).normalized * .5f; bool v = Kinni(cp, tpL); Vector3 vq = cp;
            if (!v && SeesLisa != null) { int n = Mathf.CeilToInt(L / .6f); for (int k = 1; k < n - 1 && !v; k++) { vq = Vector3.Lerp(cp, tpL, k / (float)n); v = SeesLisa(vq); } }
            if (v) { MootVarj += dt; if (Miks != null) MiksLisa("varj:" + Miks(vq), dt, vq); }
        }
        public string MootKokku()
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture; float m = Mathf.Max(MootT, 1e-3f);
            return "jälgitud " + MootT.ToString("0", ci) + " s, kalle liigub " + (MootLiik / m).ToString("0.0", ci) + " °/s, kalde hüppeid " + (MootHyp * 60 / m).ToString("0.0", ci) + "/min, kauguse hüppeid " + (MootDHyp * 60 / m).ToString("0.0", ci) + "/min, kaamera sees " + (MootSees * 100 / m).ToString("0.0", ci) + " %, Klotsu varjatud " + (MootVarj * 100 / m).ToString("0.0", ci) + " %" + MiksTekst(m);
        }
        string MiksTekst(float m)
        {
            if (MootMiks.Count == 0) return ""; var ci = System.Globalization.CultureInfo.InvariantCulture; var sb = new System.Text.StringBuilder(" ("); bool e = true;
            foreach (var kv in MootMiks) { if (!e) sb.Append(", "); e = false; sb.Append(kv.Key).Append(' ').Append((kv.Value * 100 / m).ToString("0.0", ci)).Append('%'); }
            sb.Append("; kohad"); foreach (var q in MootKohad) sb.Append(' ').Append(q.x.ToString("0", ci)).Append('/').Append(q.z.ToString("0", ci)).Append('/').Append(q.y.ToString("0.0", ci)); return sb.Append(')').ToString();
        }
        /// ilu 57m: roboti logi – kaamera otsus (kalle, külgnihe, siht, vaba kaugus taha / ülalt / eest)
        public string Dbg()
        {
            if (Target == null) return "-"; var tp = Target.position + Vector3.up * 1.5f; float P0 = Mathf.Min(Pitch + squeeze * 16 + narrowS * 24, 60);
            return "P0 " + P0.ToString("F0") + " offP " + offP.ToString("F0") + "→" + tgtP.ToString("F0") + " offY " + offY.ToString("F0") + "→" + tgtY.ToString("F0") + " full " + LastFull.ToString("F1") + " dist " + LastDist.ToString("F2") + " | vaba taha " + Free(tp, P0, Yaw, LastFull).ToString("F1") + ", ülalt " + Free(tp, PTOP, Yaw, LastFull).ToString("F1") + ", eest " + Free(tp, P0, Yaw + 180, LastFull).ToString("F1") + ", külg " + Free(tp, P0, Yaw + 110, LastFull).ToString("F1") + "/" + Free(tp, P0, Yaw - 110, LastFull).ToString("F1") + ", nar " + narrowS.ToString("F2") + ", big " + big.ToString("F2");
        }
        public bool Film; Func<float, Vector3> shotPos, shotLook; Func<float, float> shotFov; float shotT; public float Shake = .015f;
        Vector3 cur, look; bool first = true;

        public static CamRig Make(Transform parent)
        {
            var go = new GameObject("Kaamera"); go.transform.SetParent(parent, false); go.tag = "MainCamera";
            var c = go.AddComponent<Camera>(); c.nearClipPlane = .1f; c.farClipPlane = 600; c.fieldOfView = 50; c.allowHDR = true; c.allowMSAA = true;
            go.AddComponent<AudioListener>();
            var r = go.AddComponent<CamRig>(); r.Cam = c; I = r; return r;
        }

        public void Shot(Func<float, Vector3> pos, Func<float, Vector3> lookAt, float fov = 40, Func<float, float> fovF = null)
        {
            Film = true; shotPos = pos; shotLook = lookAt; shotFov = fovF ?? (t => fov); shotT = 0; first = true; LateUpdate();
        }
        public void Shot(Vector3 a, Vector3 b, float dur, Func<Vector3> lookAt, float fov = 40, bool ease = true)
        {
            Shot(t => Vector3.Lerp(a, b, ease ? U.EaseInOut(t / dur) : Mathf.Clamp01(t / dur)), t => lookAt(), fov);
        }
        public void Follow(Transform t) { Film = false; Target = t; first = true; }

        public void Drag(Vector2 d)
        {
            Yaw += d.x * .25f; userT = 0;
            if (View == 1) eyePitch = Mathf.Clamp(eyePitch - d.y * .15f, -35, 50);
            else Pitch = Mathf.Clamp(Pitch - d.y * .15f, 8, 55); // kuni 55°: otse ülevalt ei näe midagi
        }
        public void SetView(int v)
        {
            View = ((v % 3) + 3) % 3; userT = 99; first = true; offP = offY = tgtP = tgtY = 0; nearHid = false; tpInit = false; yawVel = offYV = 0; eyePush = Vector3.zero;
            if (View != 1) { Dist = VD[View]; Pitch = VP[View]; } else eyePitch = 4;
            if (Target != null) Yaw = Target.eulerAngles.y;
            if (HideTarget != null) HideTarget(View == 1);
            Arm(false); // käsi peidus (robot 3: väike käsi nägi välja nagu sigaret); hiljem tööriistaga GLB päris käsi
            if (OnView != null) OnView(View);
        }
        /// esimese isiku käsi paremas allnurgas (veebi KY.fpArm): särgivarrukas + puust käsi, kõndides õõtsub
        void Arm(bool on)
        {
            if (arm == null && on)
            {
                arm = new GameObject("käsi").transform; arm.SetParent(transform, false);
                // väike puust käsi all paremas nurgas (≤ 1/10 kaadrist): ümar triibulise särgi valge varrukas + puust käsi (mitte kandiline klotsikäsi)
                var mb = new MeshB(2); var rz = Quaternion.Euler(90, 0, 0);
                mb.Cyl(new Vector3(0, 0, .07f), .042f, .14f, 14, rz, new Rect(.5f, .5f, 0, 0), 0);
                mb.Sphere(new Vector3(0, 0, .17f), new Vector3(.045f, .04f, .055f), 14, Quaternion.identity, new Rect(.5f, .5f, 0, 0), 1);
                var go = mb.Go("käsi", arm, Mats.Lit(U.Hex("#f1f0ea"), .1f), Mats.Lit(U.Hex("#c99a62"), .25f));
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            if (arm != null) arm.gameObject.SetActive(on);
        }
        public void Zoom(float k) { Dist = Mathf.Clamp(Dist * k, 4, 22); }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (Film && shotPos != null)
            {
                shotT += dt; mP0 = -999; if (Linn) Shader.SetGlobalVector("_KamA", Vector4.zero);
                var p = shotPos(shotT); var l = shotLook(shotT);
                // käeshoitava kaamera pehme värin
                float tt = Time.time;
                var sh = new Vector3(Mathf.PerlinNoise(tt * .7f, 1) - .5f, Mathf.PerlinNoise(tt * .6f, 7) - .5f, Mathf.PerlinNoise(tt * .5f, 13) - .5f) * Shake * Vector3.Distance(p, l);
                transform.position = p; transform.LookAt(l + sh);
                Cam.fieldOfView = shotFov(shotT);
                if (Look.I != null) Look.I.FocusDist = Vector3.Distance(p, l);
                return;
            }
            if (Target == null) return;
            userT += dt;
            if (View == 1) { EyeCam(dt); return; }
            float portrait = Screen.height > Screen.width ? 1.18f : 1;
            var tp = Target.position + Vector3.up * 1.5f;
            if (Linn) { if (!tpYOk || first || Mathf.Abs(tpY - tp.y) > 1.5f) { tpY = tp.y; tpYOk = true; } tpY = U.Damp(tpY, tp.y, 5, dt); tp.y = tpY; } // munakivi/äärekivi: pea kõrgus ei tõmble
            // tagant järgimine, kui laps ei pööra ise
            bool rg = RotG;
            if (!rg) { if (userT > 2.5f) { Yaw = U.DampAngle(Yaw, Target.eulerAngles.y, .6f, dt); } }
            else
            {   // ilu 35: suund = liikumise ~1 s keskmine (trepid/siksak ei pööra iga lõiguga); tagasi pöörates (> 120°) oota 1 s; pöörde kiirus ≤ 100°/s, sujuv algus ja lõpp
                var tn = Target.position; if (!tpInit) { lastTP = tn; tpInit = true; headV = Quaternion.Euler(0, Target.eulerAngles.y, 0) * Vector3.forward; }
                var mv = tn - lastTP; mv.y = 0; lastTP = tn; float sp = dt > 1e-4f ? mv.magnitude / dt : 0;
                if (sp > .4f && sp < 30) headV = Vector3.Lerp(headV, mv / mv.magnitude, 1 - Mathf.Exp(-dt / .6f));
                float headY = headV.sqrMagnitude > .04f ? Mathf.Atan2(headV.x, headV.z) * Mathf.Rad2Deg : Target.eulerAngles.y, diff = Mathf.DeltaAngle(Yaw, headY);
                revT = Mathf.Abs(diff) > 120 ? revT + dt : 0;
                float vmax = View == 2 ? Mathf.Min(100, 7f / Mathf.Max(1, Dist * portrait) * Mathf.Rad2Deg) : 100; // ilu 41: kaugvaates kaar ≤ 7 m/s (16 m kaugusel 100°/s = 8 m hüpe pooles sekundis)
                float wantV = userT > 2.5f && (Mathf.Abs(diff) <= 120 || revT > 1f) ? Mathf.Clamp(diff * .8f, -vmax, vmax) : 0;
                yawVel = U.Damp(yawVel, wantV, 3, dt); Yaw += yawVel * dt;
            }
            // kitsas koht (robot 3: kaamera Klotsu kuklas): kui vaba kaugus < 1,6 m, otsi kõrgem kaar (kuni 65°) ja mõlemad õlad; vali pikim vaba vaade
            // ilu 40: kitsas tänav (külgseinad kokku < 4 m Klotsu pea kõrgusel) → kaamera ise lähemale (kuni −20 %) ja kõrgemale (kuni +24°): müürid ei lükka kaamerat hüppama
            float nw = NarrowG && View == 0 ? Mathf.InverseLerp(4.2f, 2.2f, Side(tp, Yaw - 90) + Side(tp, Yaw + 90)) : 0;
            narrowS = U.Damp(narrowS, nw, nw > narrowS ? 4 : 1.2f, dt);
            float full = Dist * portrait * (1 - .2f * narrowS) * (1 + .04f * RunK), P0 = Mathf.Min(Pitch + squeeze * 16 + narrowS * 24, 60);
            float ptop = Linn ? Mathf.Min(PTOP, P0 + 28) : PTOP; // linnas mitte katuste kohale (laps ei näe teed)
            float d = Free(tp, P0 + offP, Yaw + offY, full);
            searchT -= dt;
            if (d < Mathf.Min(3f, full * .6f) && searchT <= 0 && (!HypG || Time.time - snapT > 1.5f || d < 1.5f)) // ilu 57p: pärast lõiget hoia valikut 1,5 s (T16/T18 pöördel lõige ette ja kohe tagasi)
            {   // robot 4: müür selja taga kogu laiuses → ka küljelt ja eest (110°, 180°); otsing kuni 4× sekundis (telefon)
                searchT = .25f; float bp = offP, by = offY, bs = -1e9f;
                // robot 5: eestvaade (110°/180°) = Klotsu nägu kogu kaadris → ainult selja tagant ja õlgade kohalt; kinni → üles peaaegu ülalt (kuni 68°)
                foreach (var dp in Linn ? new[] { 0f, 10f, 20f, ptop - P0 } : new[] { 0f, 15f, 30f, 45f, 68f - P0, PTOP - P0 })
                    foreach (var dy in Mathf.Abs(offY) > 100 && !Env.Hide("kaamaesvaade") ? new[] { 0f, 35f, -35f, 70f, -70f, offY } : new[] { 0f, 35f, -35f, 70f, -70f }) // ilu 57n: praegune külje-/eestvaade jääb valikusse
                    {
                        float pp = Mathf.Clamp(P0 + dp, 5, ptop), dd = Free(tp, pp, Yaw + dy, full);
                        float sc = Mathf.Min(dd, full) - Mathf.Abs(dy) * .01f - dp * (Linn ? .03f : .01f);
                        if (Mathf.Abs(dy - offY) < 1 && Mathf.Abs(pp - P0 - offP) < 1) sc += .5f; // jää praegusele, kui see on sama hea (ei hüple)
                        if (rg) sc -= Mathf.Abs(Mathf.DeltaAngle(dy, offY)) * .006f; // ilu 35: eelista praegusele lähedast suunda (ei hüppa teisele poole)
                        if (sc > bs) { bs = sc; bp = pp - P0; by = dy; }
                    }
                tgtP = bp; tgtY = by;
                if (bs < 2.5f && Capture.Robot() && Time.time > dbgCamT) { dbgCamT = Time.time + 5; var bkD = -(Quaternion.Euler(P0, Yaw, 0) * Vector3.forward); RaycastHit hh; string why = Physics.SphereCast(tp, .3f, bkD, out hh, full, Kodu2.NoFence, QueryTriggerInteraction.Ignore) ? "kera:" + hh.collider.name + "@" + hh.distance.ToString("F1") : "-"; for (int k = 1; k <= 12; k++) { var q = tp + bkD * full * k / 12f; if (q.y < GroundAt(q) + .45f) { why += " maa@" + k; break; } if (Solid(q)) { why += " tahke@" + k + " " + Lohesaar.SolidWhy; break; } var cs = Physics.OverlapSphere(q, .4f, Kodu2.NoFence, QueryTriggerInteraction.Ignore); if (cs.Length > 0 && k > 1) { why += " kerak:" + cs[0].name + "@" + k; break; } } Debug.Log("[K] kaamera ülal põhjus: " + why + " full " + full.ToString("F1") + " P0 " + P0.ToString("F0")); }
                if (bs < 2.5f && !Linn) { tgtP = PTOP - P0; tgtY = 0; } // kõik kinni: ülaltvaade (ilu 5: kuni 82° – ülalt on Klotsu väike ja nähtav, mitte peidus)
                if (bs < 2.5f && !Linn && !Env.Hide("kaamaesvaade"))
                {   // ilu 57m: ka ülal kinni (trepi pööre, ülemine trepilõik pea kohal: T16/T18 üles tee_0156/0342 kaamera 0,5 m pea kohal, sein 0,18) → küljelt/eest, kui seal ≥ 0,8 m rohkem ruumi
                    float bd = Free(tp, PTOP, Yaw, full) + .8f;
                    if (bd < 2.8f) foreach (var dy in new[] { 110f, -110f, 145f, -145f, 180f }) foreach (var dp in new[] { 0f, 15f, 30f }) { float pp = Mathf.Clamp(P0 + dp, 5, PTOP), dd = Free(tp, pp, Yaw + dy, full); if (dd > bd) { bd = dd; tgtP = pp - P0; tgtY = dy; } }
                }
                srchP = tgtP; srchY = tgtY;
            }
            else if (d >= full - .05f && (tgtP != 0 || tgtY != 0) && (!HypG || Time.time - snapT > 2.5f) && Free(tp, P0, Yaw, full) >= full - .05f) { freeT += dt; if (freeT > (Linn ? 1.5f : Guard ? .8f : 0)) { tgtP = 0; tgtY = 0; freeT = 0; } } // ilu 41: tavavaade peab olema vaba 0,8 s (trepil seina ääres vahetus 0,5 s järel edasi-tagasi = 5 m hüpped)
            else freeT = 0; // ilu 6: tagasi tavavaatesse alles siis, kui see ise on vaba (muidu ülaltvaade ↔ müür kõigub ja Klotsu peidetakse)
            bool snap = false;
            if (big > .26f || (d < 1.8f && searchT > 0 && Mathf.Abs(tgtY) < 100))
            {   // ilu 57n (lipp kaamhyppe): tõus ülaltvaatesse ainult siis, kui üleval on ruumi (kallas tee_0701: ülalt 0,9, taha 5,9 → kaamera tõusis seina ja tuli 2,2 m peale)
                float up = Mathf.Min(ptop - P0, offP + 30);
                if (!HypG) tgtP = Mathf.Max(tgtP, up);
                else
                {   // ilu 57o: võrdle sihiga (T16/T18 üles: siht eest 4,7 / küljelt 6,3, aga tõus viis selle 82° peale → ülalt 0,9 ja lõige ei käivitunud)
                    bool sm = Mathf.Abs(Mathf.DeltaAngle(srchY, tgtY)) < 1; // otsingu valik (enne tõusu) samas suunas
                    float fU = Free(tp, Mathf.Clamp(P0 + up, 5, ptop), Yaw + tgtY, full), fT = sm ? Free(tp, Mathf.Clamp(P0 + srchP, 5, ptop), Yaw + tgtY, full) : 0;
                    if (fU >= Mathf.Max(d, fT) - .1f) tgtP = Mathf.Max(tgtP, up);
                    else if (fT > d + 1) tgtP = srchP;
                    else if (Free(tp, P0, Yaw + tgtY, full) > d + 1) tgtP = 0;
                }
            }
            if (HypG && Guard && d < full * .6f && Time.time - snapT > 1.5f && (Mathf.Abs(tgtP - offP) > 3 || Mathf.Abs(Mathf.DeltaAngle(offY, tgtY)) > 5))
            {   // ilu 57n: praegune suund kinni (kaamera tuli lähedale), sihtsuund palju vabam → kohe sinna (lõige), mitte 1–2 s pööret seina ääres (T9/T16/T18 üles, → loss: dist 0,5–3,7, siht vaba 4,7–6,5)
                float dT = Free(tp, Mathf.Clamp(P0 + tgtP, 5, ptop), Yaw + tgtY, full);
                if (dT > d + 2f) { if (Capture.Robot()) Debug.Log("[K] kaamera lõige: kalle " + (P0 + offP).ToString("F0") + "→" + (P0 + tgtP).ToString("F0") + ", nihe " + offY.ToString("F0") + "→" + tgtY.ToString("F0") + ", vaba " + d.ToString("F1") + "→" + dT.ToString("F1") + " @ " + Target.position.ToString("F2")); offP = tgtP; offY = tgtY; offPV = 0; offYV = 0; snap = true; snapT = Time.time; } // ilu 57o: lõigete vahel ≥ 1,5 s (T18 terrass 7 m edasi-tagasi 1 s jooksul)
            }
            if (!rg) offP = U.Damp(offP, tgtP, big > .26f ? 8 : 4, dt);
            else { float pmax = View == 2 ? Mathf.Min(70, 7f / Mathf.Max(1, Dist * portrait) * Mathf.Rad2Deg) : 70; offPV = U.Damp(offPV, Mathf.Clamp((tgtP - offP) * (big > .26f ? 8 : 4), -pmax, pmax), 6, dt); offP += offPV * dt; if ((tgtP - offP) * offPV < 0 && Mathf.Abs(tgtP - offP) < .5f) { offP = tgtP; offPV = 0; } } // ilu 36: kõrgusnurk (ülaltvaatesse tõus) ≤ 90°/s, sujuv — ilu 41c: ≤ 70°/s, kaugvaates kaar ≤ 7 m/s
            if (!rg) offY = U.DampAngle(offY, tgtY, 4, dt);
            else { offYV = U.Damp(offYV, Mathf.Clamp(Mathf.DeltaAngle(offY, tgtY) * 4, View == 2 ? -40 : -110, View == 2 ? 40 : 110), 5, dt); offY += offYV * dt; } // ilu 35: külgnihe ≤ 110°/s, sujuv
            var rot = Quaternion.Euler(P0 + offP, Yaw + offY, 0); var back = -(rot * Vector3.forward);
            d = Free(tp, P0 + offP, Yaw + offY, full);
            var want = tp + back * d;
            float gy = GroundAt(want) + (d < full ? .45f : 1.2f); if (want.y < gy) want.y = gy;
            if (want.y < Target.position.y + .4f) want.y = Target.position.y + .4f; // mitte kunagi jalgadest madalamal (ei vaata alt üles)
            if (first || snap) { cur = want; look = tp; first = false; }
            bool pulled = d < full - .05f; // takistus: tule kohe lähemale (ei libise läbi seina), eemale vaikselt
            squeeze = U.Damp(squeeze, pulled ? Mathf.Clamp01(1 - d / full) : 0, pulled ? 3 : 1, dt);
            bool pullIn = pulled && (cur - tp).sqrMagnitude > (want - tp).sqrMagnitude; if (pullIn) pullT = Time.time;
            if (pullIn)
            {   // ilu 42c: sissetõmme hüppas 5–8 m (robot tee_0127, 0132, 0555): kui praegune koht näeb Klotsut ja pole millegi sees (Free varud 0,3–0,45 m), liugu ≤ 9 m/s; vaade kinni → kohe
                bool seen = Guard && !Kinni(tp, cur) && !Physics.CheckSphere(cur, .3f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) && cur.y > GroundAt(cur) + .3f && !Solid(cur);
                if (!seen)
                {   // ilu 43: vaade on juba kinni (trepi pööre, T12 tee_0134; T8 0089) → enne sissetõmmet otsi kõrgem/küljelt vaba vaade täiskaugusel; leitud → sinna kohe (lõige), muidu sisse nagu enne
                    if (Guard && d < full * .5f)
                    {
                        float bd = d, bp = offP, by = offY;
                        foreach (var dp in new[] { 0f, 15f, 30f, 45f })
                            foreach (var dy in new[] { 0f, 35f, -35f, 70f, -70f })
                            {
                                float pp = Mathf.Clamp(P0 + offP + dp, 5, ptop), yy = offY + dy, dd = Free(tp, pp, Yaw + yy, full);
                                if (dd > bd + .8f) { bd = dd; bp = pp - P0; by = yy; }
                            }
                        if (bd > d + .8f)
                        {
                            offP = tgtP = bp; offY = tgtY = by; offPV = 0; offYV = 0; d = bd; searchT = .25f;
                            var r2 = Quaternion.Euler(P0 + offP, Yaw + offY, 0); want = tp - (r2 * Vector3.forward) * d;
                            float gy2 = GroundAt(want) + (d < full ? .45f : 1.2f); if (want.y < gy2) want.y = gy2;
                            if (want.y < Target.position.y + .4f) want.y = Target.position.y + .4f;
                        }
                    }
                    cur = want;
                }
                else
                {   // ilu 42e: sirge liug vedru punkti poole võib minna läbi kaljuseina (T12 pöördel tee_0133–36: 2 kaadrit tumedat kalju, „objekti sees“) → siis tõmba mööda praegust vaba joont pea poole
                    var nx = Vector3.MoveTowards(cur, want, Mathf.Min(9 * dt, Mathf.Max(3 * dt, (cur - want).magnitude * (1 - Mathf.Exp(-dt * 8)))));
                    if (Kinni(tp, nx) || Physics.CheckSphere(nx, .3f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) || nx.y < GroundAt(nx) + .3f || Solid(nx))
                    {
                        float cl = Vector3.Distance(cur, tp), wl = Vector3.Distance(want, tp), st = Mathf.Min(9 * dt, Mathf.Max(3 * dt, (cl - wl) * (1 - Mathf.Exp(-dt * 8))));
                        nx = cl > 1e-3f ? tp + (cur - tp) / cl * Mathf.Max(wl, cl - st) : want;
                    }
                    cur = nx;
                }
            }
            else if (Guard && Time.time - pullT < 1.2f)
            {   // ilu 41c: pärast sissetõmmet 1,2 s aeglane ainult KAUGUS (ei põrka seina ja vaba koha vahel); suund, kõrgus ja kalle = vedru punkt kohe
                var wd = want - tp; float wl = wd.magnitude, cl = Vector3.Distance(cur, tp);
                cur = wl > 1e-3f ? tp + wd / wl * U.Damp(cl, wl, 1.5f, dt) : want;
            }
            else cur = U.Damp(cur, want, 6, dt);
            if (cur.y < Target.position.y + .4f) cur.y = Target.position.y + .4f; // ilu 41c: ka sissetõmbes mitte jalgadest madalamal
            look = U.Damp(look, tp, 10, dt); // ilu 41c: see rida oli ilu 41-s kommentaari sees → vaatepunkt jäi teleportikohta (kaljutrepil „alt üles“, Klotsu kaadrist väljas)
            // viimane kaitse: kui kaamera on ikka millegi sees või vaade Klotsuni kinni (järsk pööre), hüppa vedru punkti
            if (Physics.CheckSphere(cur, .3f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) || cur.y < GroundAt(cur) + .3f || Solid(cur)) cur = want;
            else if (Kinni(tp, cur)) cur = Guard ? Vector3.MoveTowards(cur, want, Mathf.Max(8 * dt, (cur - want).magnitude * (1 - Mathf.Exp(-dt * 14)))) : want; // ilu 40b: vaade kinni, aga kaamera ei ole sees → kiire liug (≤ ~8 m/s + 14/s vedru), mitte 5 m hüpe
            var camP = cur; // ilu 34: nihe ainult kuvamisel (cur on vedru olek – muidu nihe koguneks)
            if (Guard)
            {   // ilu 34: kaamera ei kleepu seina/katuse külge – ≤ 0,8 m kaugusel olevast pinnast lükatakse eemale (sujuvalt), kui vaade Klotsuni jääb vabaks
                var push = Vector3.zero; RaycastHit ph;
                foreach (var pd in PD) if (Physics.Raycast(cur, pd, out ph, .8f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) push -= pd * (.8f - ph.distance);
                var np = cur + push; bool okP = push.sqrMagnitude > 1e-4f && !Kinni(tp, np) && !Physics.CheckSphere(np, .3f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) && np.y > GroundAt(np) + .3f && !Solid(np);
                pushS = U.Damp(pushS, okP ? push : Vector3.zero, 6, dt);
                var cp2 = cur + pushS; if (!Kinni(tp, cp2) && !Physics.CheckSphere(cp2, .2f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) camP = cp2;
            }
            if (Guard && SeesG && Physics.CheckSphere(camP, .15f, Kodu2.NoFence, QueryTriggerInteraction.Ignore))
            {   // ilu 56u: Free annab vähemalt 0,9 m ka siis, kui sein on lähemal (T16 tee_0156: kaamera 0,08 m seinast, T18) → viimane kaitse: kera pea juurest kaamera poole, kaamera esimese takistuse ette
                var dv = camP - tp; float dl = dv.magnitude; RaycastHit sh;
                if (dl > .05f && Physics.SphereCast(tp, .15f, dv / dl, out sh, dl, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) camP = tp + dv / dl * Mathf.Max(.3f, sh.distance - .05f);
            }
            transform.position = camP; transform.LookAt(look);
            // Klotsu kaamerale väga lähedal (< 1 m) → peidus, et puupea ei täidaks kaadrit
            float cd = Vector3.Distance(camP, tp);
            // peitmine ekraani järgi (robot 5): Klotsu > 42 % kaadri kõrgusest → peidus (vari jääb), < 33 % → nähtav
            var tpos = Target.position; var v0 = Cam.WorldToViewportPoint(tpos); var v1 = Cam.WorldToViewportPoint(tpos + Vector3.up * 2f);
            big = v0.z > 0 && v1.z > 0 ? Mathf.Abs(v1.y - v0.y) : (cd < 1.5f ? 1 : 0);
            { // ilu 40b: ülaltvaates (vaade otse alla) Klotsu kõrgus ekraanil ≈ 0, aga pea täidab kaadri (robot tee_0090) → pea suurus kera järgi (r 0,55 m)
                float dh = Vector3.Distance(camP, tpos + Vector3.up * 1.55f); float bh = dh > .05f ? .55f / (dh * Mathf.Tan(Cam.fieldOfView * .5f * Mathf.Deg2Rad)) : 1; if (bh > big) big = bh; }
            bool g = Guard; bool near = cd < (g ? .6f : .75f) || big > (nearHid ? .3f : g ? .44f : .36f); // ilu 34: peida harvem – enne laiem vaade ja tõus
            hidWant = near && !nearHid ? hidWant + dt : 0; // ilu 6: peida alles 0,15 s pärast (kaamera jõuab ülaltvaatesse tõusta), väga lähedal kohe
            if (near && !nearHid && hidWant < (g ? .35f : .15f) && cd > .5f && big < (g ? .55f : .48f)) near = false;
            if (near != nearHid && HideTarget != null) { nearHid = near; HideTarget(near); }
            float fovT = Mathf.Lerp(72, 50, Mathf.InverseLerp(1.5f, 4.5f, cd)); if (g && !nearHid) fovT = Mathf.Max(fovT, Mathf.Lerp(50, 82, Mathf.InverseLerp(.22f, .4f, big))); // ilu 34: Klotsu kaadris suur → laiem vaade enne peitmist
            fovT += 5 * RunK;
            Cam.fieldOfView = U.Damp(Cam.fieldOfView, fovT, 4, dt); // lähedal laiem vaade: Klotsu ei täida kaadrit
            if (Look.I != null) Look.I.FocusDist = Vector3.Distance(camP, look);
            LastBlocked = Kinni(camP, tp) || Kinni(tp, camP);
            if (Linn) { Shader.SetGlobalVector("_KamA", new Vector4(camP.x, camP.y, camP.z, 1)); Shader.SetGlobalVector("_KamB", tp); }
            Moot(camP, tp, dt);
            LastFull = full; LastDist = Vector3.Distance(camP, tp); LastInside = Physics.CheckSphere(camP, .12f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) || camP.y < GroundAt(camP) + .1f || Solid(camP);
        }
        /// Klotsu silmad: kaamera pea kohal, keha peidus (vari jääb), juhtkang külg = keera, lohistus = vaata ringi
        void EyeCam(float dt)
        {
            if (userT > 1.2f) Yaw = U.DampAngle(Yaw, Target.eulerAngles.y, 5, dt);
            var e = Eye != null ? Eye() : Target.position + Vector3.up * 1.7f;
            if (first) { cur = e; first = false; }
            cur = new Vector3(e.x, U.Damp(cur.y, e.y, 14, dt), e.z); // pea hüpe pehmemaks
            var camE = cur;
            if (Guard)
            {   // ilu 37: silmavaates ka seinast/laest ≥ 0,5 m (robot: külatee SILMAD 0,33 m) – nihe ainult kuvamisel, mitte kunagi läbi seina
                var push = Vector3.zero; RaycastHit ph;
                foreach (var pd in PD) if (Physics.Raycast(cur, pd, out ph, .5f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) push -= pd * (.5f - ph.distance);
                if (push.sqrMagnitude > .36f) push = push.normalized * .6f;
                var np = cur + push; bool okP = push.sqrMagnitude > 1e-4f && !Kinni(cur, np) && !Physics.CheckSphere(np, .12f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) && !Solid(np);
                eyePush = U.Damp(eyePush, okP ? push : Vector3.zero, 12, dt);
                var cp2 = cur + eyePush; if (!Kinni(cur, cp2) && !Physics.CheckSphere(cp2, .08f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) camE = cp2;
            }
            transform.position = camE; transform.rotation = Quaternion.Euler(eyePitch, Yaw, 0);
            Cam.fieldOfView = U.Damp(Cam.fieldOfView, 64, 6, dt);
            if (Look.I != null) Look.I.FocusDist = 6;
            if (arm != null)
            {
                var hv = Target.GetComponent<Klotsu>(); float sp = hv != null ? hv.Speed : 0; armT += dt * (2 + sp * 2.2f);
                float sw = Mathf.Clamp01(sp / 2);
                arm.localPosition = new Vector3(.2f + Mathf.Sin(armT) * .012f * sw, -.25f + Mathf.Abs(Mathf.Cos(armT)) * .015f * sw, .36f);
                arm.localRotation = Quaternion.Euler(-8 + Mathf.Sin(armT) * 4 * sw, -14, 6);
            }
            LastFull = 0; LastDist = 0; LastBlocked = false; LastInside = Physics.CheckSphere(camE, .08f, Kodu2.NoFence, QueryTriggerInteraction.Ignore);
        }
    }
}
