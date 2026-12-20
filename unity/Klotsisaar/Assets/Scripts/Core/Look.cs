// Pilt nagu film: URP järeltöötlus (bloom, ACES, värvid, vinjett, teravussügavus), kvaliteedi tasemed telefonidele
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Klotsi
{
    public class Look : MonoBehaviour
    {
        public static Look I;
        Volume vol; VolumeProfile prof;
        Bloom bloom; Tonemapping tone; ColorAdjustments col; Vignette vig; DepthOfField dof; WhiteBalance wb; bool airy;
        public float FocusDist = 10, Aperture = 5.6f, FocalLen = 50; public bool DofOn;
        public int Quality = 2; // 0 madal, 1 keskmine, 2 kõrge
        public float Exposure; float expBase = .35f;

        public static Look Make(Transform parent)
        {
            var go = new GameObject("Pilt"); go.transform.SetParent(parent, false);
            var l = go.AddComponent<Look>(); I = l; l.Build(); return l;
        }
        void Build()
        {
            vol = gameObject.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10;
            var tpl = Resources.Load<VolumeProfile>("K/Look");
            prof = tpl != null ? Instantiate(tpl) : ScriptableObject.CreateInstance<VolumeProfile>();
            vol.sharedProfile = prof;
            if (!prof.TryGet(out bloom)) bloom = prof.Add<Bloom>(true);
            if (!prof.TryGet(out tone)) tone = prof.Add<Tonemapping>(true);
            if (!prof.TryGet(out col)) col = prof.Add<ColorAdjustments>(true);
            if (!prof.TryGet(out vig)) vig = prof.Add<Vignette>(true);
            if (!prof.TryGet(out dof)) dof = prof.Add<DepthOfField>(true);
            if (!prof.TryGet(out wb)) wb = prof.Add<WhiteBalance>(true);
            bloom.active = true; tone.active = true; col.active = true; vig.active = true; dof.active = true;
            bloom.intensity.Override(.55f); bloom.threshold.Override(1.05f); bloom.scatter.Override(.68f);
            tone.mode.Override(TonemappingMode.ACES);
            col.postExposure.Override(.35f); col.contrast.Override(12f); col.saturation.Override(14f);
            vig.intensity.Override(.2f); vig.smoothness.Override(.45f);
            dof.mode.Override(DepthOfFieldMode.Off);
            var q = PlayerPrefs.GetInt("kv", -1);
            if (q < 0) q = SystemInfo.systemMemorySize >= 7000 && SystemInfo.graphicsMemorySize >= 1500 ? 2 : SystemInfo.systemMemorySize >= 4000 ? 1 : 0;
            if (Application.isMobilePlatform && PlayerPrefs.GetInt("kv2", 0) == 0) { q = Mathf.Min(q, 1); PlayerPrefs.SetInt("kv2", 1); } // telefon: vaikimisi KESKMINE (S25 FE Kodu2 KÕRGE = 17 FPS); ühekordne, lapse/vanema valik jääb
            SetQuality(q);
        }

        public void SetQuality(int q)
        {
            Quality = Mathf.Clamp(q, 0, 2); PlayerPrefs.SetInt("kv", Quality);
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (rp != null)
            {
                bool mob = Application.isMobilePlatform; Alus.Remember(rp);
                rp.renderScale = Quality == 2 ? (mob ? .9f : 1f) : Quality == 1 ? (mob ? .78f : .85f) : .7f;
                rp.msaaSampleCount = Quality == 2 ? (mob ? 2 : 4) : Quality == 1 && !mob ? 2 : 1;
                rp.shadowDistance = Quality == 2 ? (mob ? 40 : 55) : Quality == 1 ? (mob ? 30 : 40) : 25;
            }
            var refs = Resources.Load<KRefs>("K/Refs");
            if (refs != null && refs.ssao != null) refs.ssao.SetActive(!Alus.Active && (Application.isMobilePlatform ? Quality >= 2 : Quality >= 1)); // telefonis SSAO ainult KÕRGE
            bloom.active = Quality >= 1 && !Alus.Active; vig.active = !Alus.Active; // O-259: alusel järeltöötlus ainult toon + värv
            QualitySettings.shadows = Quality == 0 ? UnityEngine.ShadowQuality.HardOnly : UnityEngine.ShadowQuality.All;
            if (Alus.Active) Alus.Tune(rp); else Alus.Undo(rp); // O-259 telefoni alus (kaadrisagedus ühest kohast: Alus.Rate)
        }

        /// taevasaare meeleolu (Gemini-pilt): pehmem kontrast, soojem valge tasakaal, rohkem helki
        public void Mood(bool on)
        {
            airy = on; if (col == null) return;
            // ilu 1 (Ott 20.11 „Gemini piltidega vastavusse“): enne pehme ja valkjas (kontrast 4, küllastus 6) → küllastunud, selge, soe
            bool g = on && !Env.Hide("gemvalgus");
            col.contrast.Override(g ? 16f : on ? 4f : 12f); col.saturation.Override(g ? 22f : on ? 6f : 14f);
            wb.active = on; wb.temperature.Override(g ? 9f : on ? 4f : 0f); wb.tint.Override(on ? 1f : 0f);
            bloom.intensity.Override(g ? .6f : on ? .85f : .55f); bloom.threshold.Override(g ? 1.0f : on ? .92f : 1.05f);
            vig.intensity.Override(g ? .22f : on ? .14f : .2f);
            expBase = g ? .25f : .35f;
        }
        /// O-266 Lohesaar: soe, hele pärastlõuna (Gemini) – Mood(true) oli liiga tume ja küllastunud (robot 25.11)
        public void Warm(bool on)
        {
            if (col == null) return; airy = false;
            bool k = on && Env.Pehme && !Env.Hide("soevalgus"); // 27.11 (Ott: „kuidas veel paremaks“): päev kuldse näidise poole – Pehme päev oli lame ja valkjas
            col.contrast.Override(on ? (k ? 5f : Env.Pehme ? -4f : 8f) : 12f); col.saturation.Override(on ? (k ? 14f : Env.Pehme ? 6f : 10f) : 14f); // Pehme: Ott 26.11 „liiga kontrastsed jooned“
            wb.active = on; wb.temperature.Override(on ? (k ? 14f : 10f) : 0f); wb.tint.Override(on ? (k ? 3f : 2f) : 0f);
            if (k) { bloom.intensity.Override(.72f); bloom.threshold.Override(.98f); vig.intensity.Override(.24f); }
            expBase = on ? (k ? .4f : .45f) : .35f;
            if (k && Env.Ilme == 1) { col.contrast.Override(12f); col.saturation.Override(20f); wb.temperature.Override(8f); wb.tint.Override(2f); bloom.intensity.Override(.75f); expBase = .32f; } // selge ja erk
            if (k && Env.Ilme == 2) { col.contrast.Override(16f); col.saturation.Override(36f); wb.temperature.Override(12f); wb.tint.Override(4f); bloom.intensity.Override(.9f); bloom.threshold.Override(.9f); vig.intensity.Override(.3f); expBase = .3f; } // muinasjutt
            if (k && Env.Ilme == 3) { col.contrast.Override(22f); col.saturation.Override(-16f); wb.temperature.Override(5f); wb.tint.Override(0f); bloom.intensity.Override(.35f); bloom.threshold.Override(1.1f); vig.intensity.Override(.16f); expBase = .28f; } /* 29.11 Ott: „stiil ei ole piltide poole liikunud“ (TikToki klipp) – päris valgus: vaoshoitud värvid, sügavad varjud */
        }
        /// 26.11 Gemini-näidis: kuldne tund (soojem, küllastum, vinjett, rohkem helki)
        public void Gemini(bool on)
        {
            if (col == null) return; Warm(!on); if (!on) return;
            col.contrast.Override(Env.Pehme ? 0f : 12f); col.saturation.Override(Env.Pehme ? 12f : 20f); wb.active = true; wb.temperature.Override(18f); wb.tint.Override(4f);
            bloom.intensity.Override(.85f); bloom.threshold.Override(.95f); vig.intensity.Override(.3f); expBase = .5f;
        }
        public void SetupCamera(Camera cam)
        {
            var d = cam.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High;
            d.renderShadows = true; d.stopNaN = true; // mobiili-GPU NaN ei muuda järeltöötlust mustaks
        }

        void LateUpdate()
        {
            if (dof == null) return;
            bool on = DofOn && Quality >= 1 && !Alus.Active;
            dof.mode.Override(on ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off);
            if (on) { dof.focusDistance.Override(FocusDist); dof.aperture.Override(Aperture); dof.focalLength.Override(FocalLen); }
            col.postExposure.Override(expBase + Exposure);
        }
    }
}
