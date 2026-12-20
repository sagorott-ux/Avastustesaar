// Kodusaar 2 klotsidest, etapp 1 (O-259, Ott 23.11 „APK ajab telefoni tulikuumaks“): telefoni alus + mõõtja.
// Alus = 30 FPS (menüüs 15), ekraan kustub süsteemi järgi, vSync 0, renderScale 0,75, MSAA 2x, varjud ≤ 30 m 1 kaskaad (kõva vari, 1024), HDR väljas, järeltöötlus ainult toon + värv (bloom, vinjett, DOF, SSAO väljas), SMAA väljas.
// Sees: alus-saarel alati; kogu mängus menüü GRAAFIKA → ALUS (PlayerPrefs "alus") või -kluba alus. Lipud: -kluba alus60 (60 FPS), alusmsaa0, aluspehme (pehme vari), alushdr.
// Mõõtja: FPS, kaadriaeg (keskmine/halvim), kolmnurgad, joonistuskutsed, SetPass, aku temperatuur + Androidi soojusolek; menüü MÕÕTJA või -kluba mootja.
// Mõõtmine 5 min: Record → JSON (robot -kseq alus/alusvana, telefonis menüü MÕÕDA 5 MIN → persistentDataPath).
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Klotsi
{
    public static class Alus
    {
        public const int TRI_MAX = 300000, CALL_MAX = 150, FPS_GOAL = 30;
        public static bool Scene; // alus-saar laetud
        public static bool SoftScene; // O-266 Lohesaar: pehmed varjud
        public static bool Global { get { return Env.On("alus") || PlayerPrefs.GetInt("alus", 0) == 1; } set { PlayerPrefs.SetInt("alus", value ? 1 : 0); } }
        public static bool Active { get { return Scene || Global; } }
        /// URP ja kaamera telefoni aluseks (Look.SetQuality lõpus, kui Active)
        public static void Tune(UniversalRenderPipelineAsset rp)
        {
            Application.targetFrameRate = Rate(); QualitySettings.vSyncCount = 0; Screen.sleepTimeout = SleepTimeout.SystemSetting;
            QualitySettings.shadows = Env.On("aluspehme") || SoftScene ? UnityEngine.ShadowQuality.All : UnityEngine.ShadowQuality.HardOnly;
            if (rp != null)
            {
                rp.renderScale = .75f; rp.msaaSampleCount = Env.On("alusmsaa0") ? 1 : 2;
                rp.shadowDistance = 30; rp.shadowCascadeCount = 1; rp.mainLightShadowmapResolution = 1024;
                if (!Env.On("alushdr")) rp.supportsHDR = false;
            }
            Cam(true);
        }
        /// kaamera: alusel SMAA väljas (MSAA 2x teeb servad), muidu tagasi SMAA
        public static void Cam(bool on)
        {
            if (CamRig.I == null || CamRig.I.Cam == null) return; var d = CamRig.I.Cam.GetUniversalAdditionalCameraData(); if (d == null) return;
            d.antialiasing = on ? AntialiasingMode.None : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }
        /// alus välja (Look.SetQuality, kui ei ole Active): kaamera ja kaadrisagedus nagu enne
        public static void Undo(UniversalRenderPipelineAsset rp)
        {
            Application.targetFrameRate = Rate(); Screen.sleepTimeout = SleepTimeout.NeverSleep; if (rp != null) { rp.shadowCascadeCount = rpCasc0; rp.mainLightShadowmapResolution = rpRes0; rp.supportsHDR = rpHdr0; }
            Cam(false);
        }
        /// üks allikas kaadrisagedusele (App, Look): alus 30, menüüs/pausil 15; muidu 60 nagu enne
        public static bool Idle; // menüü lahti
        public static int Rate() { return !Active ? 60 : Idle ? 15 : Env.On("alus60") ? 60 : FPS_GOAL; }
        public static void SetIdle(bool on) { Idle = on; Application.targetFrameRate = Rate(); }
        static int rpCasc0 = -1, rpRes0 = 2048; static bool rpHdr0 = true;
        /// URP-vara algväärtused (enne esimest Tune)
        public static void Remember(UniversalRenderPipelineAsset rp)
        {
            if (rp == null || rpCasc0 >= 0) return; rpCasc0 = rp.shadowCascadeCount; rpRes0 = rp.mainLightShadowmapResolution; rpHdr0 = rp.supportsHDR;
        }
    }

    /// ekraanil väike mõõtja + 5 min logi
    public class Mootja : MonoBehaviour
    {
        public static Mootja I;
        public static bool Want { get { return Env.On("mootja") || PlayerPrefs.GetInt("mootja", 0) == 1; } set { PlayerPrefs.SetInt("mootja", value ? 1 : 0); } }
        Text txt; Image bg;
        ProfilerRecorder rTri, rDraw, rSet, rBatch;
        float accT, worstMs; int accN; readonly List<float> win = new List<float>(256);
        public float Fps, MsAvg, MsMax, Ms1Low; public long Tris, Calls, SetPass, Batches; public bool Est; public float TempC = -1; public int Thermal = -1; float tempT = -99, estT = -99;
        public bool Recording; public string Status = "";

        public static Mootja Ensure()
        {
            if (I != null) return I; var go = new GameObject("Mõõtja"); DontDestroyOnLoad(go); I = go.AddComponent<Mootja>(); return I;
        }
        /// näita/peida ekraanil (mõõtmine käib ikka, kui komponent on olemas)
        public static void Show(bool on) { var m = Ensure(); m.Vis(on); }
        void Vis(bool on) { if (txt == null) Build(); if (bg != null) bg.gameObject.SetActive(on); }
        void Build()
        {
            if (Hud.I == null) return; var root = Hud.I.Canvas.transform;
            var g = new GameObject("mootja", typeof(RectTransform), typeof(Image)); g.transform.SetParent(root, false); bg = g.GetComponent<Image>(); bg.color = new Color(0, 0, 0, .55f); bg.raycastTarget = false;
            var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(16, -150); r.sizeDelta = new Vector2(620, 196);
            txt = Hud.I.Txt(r, "", 26, TextAnchor.UpperLeft, Color.white); var tr = txt.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(12, 8); tr.offsetMax = new Vector2(-12, -8); txt.raycastTarget = false;
        }
        void OnEnable()
        {
            rTri = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); rDraw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            rSet = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"); rBatch = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        }
        void OnDisable() { rTri.Dispose(); rDraw.Dispose(); rSet.Dispose(); rBatch.Dispose(); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; if (dt > 1) return; accT += dt; accN++; worstMs = Mathf.Max(worstMs, dt * 1000); win.Add(dt * 1000);
            if (accT < .5f) return;
            Fps = accN / accT; MsAvg = accT * 1000 / accN; MsMax = worstMs; win.Sort(); Ms1Low = win[Mathf.Clamp(Mathf.CeilToInt(win.Count * .99f) - 1, 0, win.Count - 1)];
            accT = 0; accN = 0; worstMs = 0; win.Clear();
            long tri = rTri.Valid ? rTri.LastValue : 0, dc = rDraw.Valid ? rDraw.LastValue : 0; SetPass = rSet.Valid ? rSet.LastValue : -1; Batches = rBatch.Valid ? rBatch.LastValue : -1;
            if (tri > 0 && dc > 0) { Tris = tri; Calls = dc; Est = false; } else if (Time.unscaledTime - estT > 2) { estT = Time.unscaledTime; Estimate(); Est = true; }
            if (Time.unscaledTime - tempT > 5) { tempT = Time.unscaledTime; Heat(); }
            if (txt != null && bg.gameObject.activeSelf) { txt.text = Line(); bg.rectTransform.sizeDelta = new Vector2(620, Mathf.Max(196, txt.preferredHeight + 20)); }
        }
        /// hinnang, kui profiilija loendurid väljalaskes puuduvad: nähtavad võrgud (kolmnurgad, alamvõrgud), osakesed +1
        void Estimate()
        {
            long t = 0, c = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.isVisible || !r.gameObject.activeInHierarchy) continue; Mesh m = null;
                var mr = r as MeshRenderer; if (mr != null) { var mf = r.GetComponent<MeshFilter>(); if (mf != null) m = mf.sharedMesh; }
                var sr = r as SkinnedMeshRenderer; if (sr != null) m = sr.sharedMesh;
                if (m == null) { c++; continue; }
                for (int s = 0; s < m.subMeshCount; s++) t += (long)m.GetIndexCount(s) / 3; c += m.subMeshCount;
            }
            Tris = t; Calls = c;
        }
        /// aku temperatuur ja Androidi soojusolek (0 = normaalne … 6 = väljalülitus), API 29+
        void Heat()
        {
            if (Application.platform != RuntimePlatform.Android) return;
#if UNITY_ANDROID
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    using (var f = new AndroidJavaObject("android.content.IntentFilter", "android.intent.action.BATTERY_CHANGED"))
                    using (var it = act.Call<AndroidJavaObject>("registerReceiver", null, f))
                        if (it != null) TempC = it.Call<int>("getIntExtra", "temperature", -10) / 10f;
                    try { using (var pm = act.Call<AndroidJavaObject>("getSystemService", "power")) if (pm != null) Thermal = pm.Call<int>("getCurrentThermalStatus"); } catch (System.Exception) { Thermal = -1; }
                }
            }
            catch (System.Exception e) { TempC = -1; Debug.Log("[K] mõõtja: temperatuuri ei saa (" + e.Message + ")"); }
#endif
        }
        static readonly string[] THN = { "normaalne", "kerge", "mõõdukas", "tugev", "kriitiline", "hädaolukord", "väljalülitus" };
        string Line()
        {
            var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
            sb.Append(Mathf.RoundToInt(Fps)).Append(" FPS  ").Append(MsAvg.ToString("0.0", ci)).Append(" ms (halvim ").Append(MsMax.ToString("0", ci)).Append(", 1 % ").Append(Ms1Low.ToString("0", ci)).Append(")\n");
            sb.Append(Est ? "~" : "").Append((Tris / 1000f).ToString("0", ci)).Append("k △").Append(Tris > Alus.TRI_MAX ? " ÜLE!" : "").Append("  ").Append(Est ? "~" : "").Append(Calls).Append(" kutset").Append(Calls > Alus.CALL_MAX ? " ÜLE!" : "");
            if (SetPass >= 0) sb.Append("  SetPass ").Append(SetPass); sb.Append('\n');
            sb.Append(TempC > 0 ? TempC.ToString("0.0", ci) + " °C" : "temp –").Append("  soojus ").Append(Thermal >= 0 && Thermal < THN.Length ? THN[Thermal] : "–").Append("  ").Append(Alus.Active ? "ALUS" : "tavaline").Append(" ").Append(Application.targetFrameRate).Append(" FPS-siht");
            if (Status.Length > 0) sb.Append('\n').Append(Status);
            return sb.ToString();
        }

        /// sek sekundit mõõtmist, iga sekund rida → JSON faili path (kokkuvõte + read); tick(t) kutsutakse igas kaadris (robot liigutab kaamerat)
        public IEnumerator Record(float sek, string path, string what, float loadS, System.Action<float> tick = null)
        {
            Recording = true; var rows = new List<float[]>(); var ms = new List<float>(); float t0 = Time.unscaledTime, nextS = 1; int frames = 0, pauses = 0; float sumMs = 0, pauseS = 0;
            while (Time.unscaledTime - t0 < sek)
            {
                yield return null; float t = Time.unscaledTime - t0; float d = Time.unscaledDeltaTime * 1000;
                if (d > 1000) { pauses++; pauseS += d / 1000; continue; }
                ms.Add(d); sumMs += d; frames++;
                if (tick != null) tick(t);
                if (t >= nextS) { nextS += 1; rows.Add(new[] { t, Fps, MsAvg, MsMax, Tris, Calls, SetPass, TempC, Thermal }); Status = "MÕÕDAN " + Mathf.FloorToInt(t) + " / " + Mathf.RoundToInt(sek) + " s"; }
            }
            ms.Sort(); var ci = CultureInfo.InvariantCulture; System.Func<float, string> F = x => x.ToString("0.##", ci);
            float p = ms.Count > 0 ? ms[ms.Count / 2] : 0, p95 = ms.Count > 0 ? ms[Mathf.Min(ms.Count - 1, (int)(ms.Count * .95f))] : 0, p99 = ms.Count > 0 ? ms[Mathf.Min(ms.Count - 1, (int)(ms.Count * .99f))] : 0;
            float triMax = 0, callMax = 0, tempMax = -1; int thMax = -1; foreach (var r in rows) { triMax = Mathf.Max(triMax, r[4]); callMax = Mathf.Max(callMax, r[5]); tempMax = Mathf.Max(tempMax, r[7]); thMax = Mathf.Max(thMax, (int)r[8]); }
            float fpsAvg = sumMs > 0 ? frames * 1000 / sumMs : 0, fps1 = p99 > 0 ? 1000 / p99 : 0;
            float[] slow = null, big = null; foreach (var r in rows) { if (slow == null || r[1] < slow[1]) slow = r; if (big == null || r[4] > big[4]) big = r; }
            bool ok = fps1 >= Alus.FPS_GOAL * .9f && triMax <= Alus.TRI_MAX && callMax <= Alus.CALL_MAX && (loadS <= 0 || loadS <= 10);
            var sb = new StringBuilder("{\n");
            sb.Append("  \"mis\": \"").Append(what).Append("\",\n  \"alus\": ").Append(Alus.Active ? "true" : "false").Append(",\n  \"siht_fps\": ").Append(Application.targetFrameRate).Append(",\n  \"sek\": ").Append(F(sek)).Append(",\n  \"laadimine_s\": ").Append(F(loadS)).Append(",\n");
            sb.Append("  \"fps_kesk\": ").Append(F(fpsAvg)).Append(",\n  \"fps_1pr_madal\": ").Append(F(fps1)).Append(",\n  \"pausid\": ").Append(pauses).Append(",\n  \"pausid_s\": ").Append(F(pauseS)).Append(",\n  \"ms_mediaan\": ").Append(F(p)).Append(",\n  \"ms_p95\": ").Append(F(p95)).Append(",\n  \"ms_p99\": ").Append(F(p99)).Append(",\n");
            sb.Append("  \"kolmnurgad_max\": ").Append(F(triMax)).Append(",\n  \"kutsed_max\": ").Append(F(callMax)).Append(",\n  \"hinnang\": ").Append(Est ? "true" : "false").Append(",\n  \"temp_max_c\": ").Append(F(tempMax)).Append(",\n  \"soojus_max\": ").Append(thMax).Append(",\n");
            sb.Append("  \"eelarve\": {\"kolmnurgad\": ").Append(Alus.TRI_MAX).Append(", \"kutsed\": ").Append(Alus.CALL_MAX).Append(", \"fps\": ").Append(Alus.FPS_GOAL).Append(", \"laadimine_s\": 10},\n  \"eelarve_korras\": ").Append(ok ? "true" : "false").Append(",\n");
            sb.Append("  \"seade\": \"").Append(Esc(SystemInfo.deviceModel)).Append("\",\n  \"gpu\": \"").Append(Esc(SystemInfo.graphicsDeviceName)).Append("\",\n  \"api\": \"").Append(Esc(SystemInfo.graphicsDeviceVersion)).Append("\",\n  \"mälu_mb\": ").Append(SystemInfo.systemMemorySize).Append(",\n  \"ekraan\": \"").Append(Screen.width).Append('x').Append(Screen.height).Append("\",\n");
            sb.Append("  \"read_veerud\": [\"t\", \"fps\", \"ms\", \"ms_max\", \"kolmnurgad\", \"kutsed\", \"setpass\", \"temp_c\", \"soojus\"],\n  \"read\": [\n");
            for (int i = 0; i < rows.Count; i++) { sb.Append("    ["); for (int j = 0; j < rows[i].Length; j++) { if (j > 0) sb.Append(", "); sb.Append(F(rows[i][j])); } sb.Append(i + 1 < rows.Count ? "],\n" : "]\n"); }
            sb.Append("  ]\n}\n");
            try { var dd = Path.GetDirectoryName(path); if (!string.IsNullOrEmpty(dd)) Directory.CreateDirectory(dd); File.WriteAllText(path, sb.ToString()); } catch (System.Exception e) { Debug.LogError("[K] mõõtja: ei saa kirjutada " + path + ": " + e.Message); }
            Status = string.Format(ci, "VALMIS: {0:0} FPS (1 % {1:0}), {2:0}k △, {3:0} kutset {4}", fpsAvg, fps1, triMax / 1000, callMax, ok ? "– EELARVES" : "– ÜLE EELARVE");
            if (slow != null) Status += string.Format(ci, "\nAEGLASEIM {0:0}. s: {1:0} FPS, {2:0}k △, {3:0} kutset", slow[0], slow[1], slow[4] / 1000, slow[5]);
            if (big != null) Status += string.Format(ci, "\nSUURIM {0:0}. s: {1:0} FPS, {2:0}k △, {3:0} kutset", big[0], big[1], big[4] / 1000, big[5]);
            Status += string.Format(ci, "\nPAUSID {0} ({1:0} s){2}", pauses, pauseS, pauses > 0 ? " – mäng oli taustal, need ei loe" : "");
            Debug.Log("[K] mõõtja " + what + ": " + Status + " → " + path); Recording = false;
        }
        static string Esc(string s) { return (s ?? "").Replace("\\", "/").Replace("\"", "'"); }
    }
}
