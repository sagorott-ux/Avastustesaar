// Ehitus ilma kohaliku redaktorita (GameCI GitHub Actionsis): materjalide mallid, viited, stseen, mängija seaded, APK / Linux.
// Kasutus: -executeMethod Klotsi.KBuild.CI  (-customBuildPath <väljund> annab GameCI)
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Klotsi
{
    public static class KBuild
    {
        const string RP = "Assets/Settings/PC_RPAsset.asset", REN = "Assets/Settings/PC_Renderer.asset", RES = "Assets/Resources/K", SCENE = "Assets/Scenes/Main.unity";

        [MenuItem("Klotsisaar/Seadista")]
        public static void Setup()
        {
            Directory.CreateDirectory(RES); Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
            Pipeline(); MaterialTemplates(); Refs(); Scene(); Player();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[K] seadistus valmis");
        }

        // ---------- URP ----------
        static void Pipeline()
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RP);
            if (rp == null) throw new Exception("PC_RPAsset puudub");
            rp.supportsHDR = true; rp.msaaSampleCount = 4; rp.renderScale = 1; rp.shadowDistance = 55; rp.shadowCascadeCount = 4;
            rp.supportsCameraDepthTexture = true;
            var so = new SerializedObject(rp);
            Set(so, "m_MainLightShadowmapResolution", 2048); Set(so, "m_SoftShadowsSupported", 1); Set(so, "m_SoftShadowQuality", 2);
            Set(so, "m_AdditionalLightsRenderingMode", 1); Set(so, "m_AdditionalLightShadowsSupported", 0);
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(rp);
            GraphicsSettings.defaultRenderPipeline = rp;
            int cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = rp; }
            QualitySettings.SetQualityLevel(cur, false);
            // SSAO seaded
            var ren = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(REN);
            var ssao = ren != null ? ren.rendererFeatures.FirstOrDefault(f => f is ScreenSpaceAmbientOcclusion) : null;
            if (ssao != null)
            {
                var s = new SerializedObject(ssao);
                Set(s, "m_Settings.Intensity", .7f); Set(s, "m_Settings.Radius", .4f); Set(s, "m_Settings.DirectLightingStrength", .3f);
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(ssao);
            }
            else Debug.LogWarning("[K] SSAO puudub renderdajas");
        }
        static void Set(SerializedObject so, string path, float v)
        {
            var p = so.FindProperty(path); if (p == null) { Debug.LogWarning("[K] väli puudub: " + path); return; }
            if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v;
            else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0;
            else p.intValue = (int)v;
        }

        // ---------- materjalide mallid (variandid jäävad ehitusse) ----------
        static void MaterialTemplates()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit"); var part = Shader.Find("Universal Render Pipeline/Particles/Unlit"); var sky = Shader.Find("Skybox/Procedural");
            if (lit == null || part == null || sky == null) throw new Exception("varjutid puuduvad");
            var flat = NormalTex();

            Mat("Lit", lit, m => { m.SetFloat("_Smoothness", .15f); });
            Mat("LitNorm", lit, m => { m.SetFloat("_Smoothness", .15f); m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", Texture2D.normalTexture); m.SetFloat("_BumpScale", 1f); }); // 28.11 komplekti majad pinnareljeefiga (O-276)
            Mat("LitEmit", lit, m => { m.SetColor("_EmissionColor", Color.white); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; });
            Mat("Cutout", lit, m => { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .45f); m.SetFloat("_Cull", 0); m.EnableKeyword("_ALPHATEST_ON"); });
            Mat("Water", lit, m =>
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0); m.SetTexture("_BumpMap", flat); m.SetFloat("_BumpScale", .55f); m.SetFloat("_Smoothness", .93f);
                m.SetColor("_BaseColor", new Color(.2f, .5f, .7f, .8f)); m.EnableKeyword("_NORMALMAP");
            });
            Mat("Water2", lit, m =>
            {   // ilu 31: läbipaistev vesi + detailinormaal (eraldi tihendus → liigub kaldavärvist sõltumata)
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0); m.SetTexture("_BumpMap", flat); m.SetFloat("_BumpScale", .4f); m.SetFloat("_Smoothness", .92f);
                m.SetTexture("_DetailAlbedoMap", GreyTex()); m.SetTexture("_DetailNormalMap", flat); m.SetColor("_BaseColor", Color.white);
                m.SetColor("_EmissionColor", new Color(.2f, .2f, .2f)); // ilu 35: emissiooni variant ehitusse (kaugelt heledam vesi)
                m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_DETAIL_MULX2"); m.EnableKeyword("_EMISSION");
            });
            Mat("Ground", lit, m =>
            {
                m.SetTexture("_BumpMap", flat); m.SetTexture("_DetailAlbedoMap", GreyTex()); m.SetTexture("_DetailNormalMap", flat); m.SetFloat("_Smoothness", .04f);
                m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_DETAIL_MULX2");
            });
            Mat("PartAdd", part, m => { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2); m.SetFloat("_ZWrite", 0); }, true);
            Mat("PartAlpha", part, m => { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0); }, true);
            var sm = Load("Sky", sky); sm.SetFloat("_SunDisk", 2); sm.SetFloat("_SunSize", .045f); sm.SetFloat("_AtmosphereThickness", 1); sm.SetFloat("_Exposure", 1.2f); EditorUtility.SetDirty(sm);
        }
        static Texture2D NormalTex()
        {
            const string p = RES + "/FlatNormal.png";
            if (!File.Exists(p))
            {
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false); var c = Enumerable.Repeat(new Color32(128, 128, 255, 255), 16).ToArray(); t.SetPixels32(c); t.Apply();
                File.WriteAllBytes(p, t.EncodeToPNG()); AssetDatabase.ImportAsset(p);
                var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static Texture2D GreyTex()
        {
            const string p = RES + "/Grey.png";
            if (!File.Exists(p))
            {
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false); var c = Enumerable.Repeat(new Color32(128, 128, 128, 255), 16).ToArray(); t.SetPixels32(c); t.Apply();
                File.WriteAllBytes(p, t.EncodeToPNG()); AssetDatabase.ImportAsset(p);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static Material Load(string n, Shader sh)
        {
            string p = RES + "/" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh; return m;
        }
        static void Mat(string n, Shader sh, Action<Material> f, bool particle = false)
        {
            var m = Load(n, sh); f(m);
            if (particle) BaseShaderGUI.SetMaterialKeywords(m, null, ParticleGUI.SetMaterialKeywords);
            else BaseShaderGUI.SetMaterialKeywords(m, LitGUI.SetMaterialKeywords);
            // GUI võib märksõnad maha võtta (pole tekstuuri) – kindlad märksõnad tagasi
            if (n == "LitEmit") m.EnableKeyword("_EMISSION");
            if (n == "Water") m.EnableKeyword("_NORMALMAP");
            if (n == "Cutout") m.EnableKeyword("_ALPHATEST_ON");
            if (n == "Ground" || n == "Water2") { m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_DETAIL_MULX2"); }
            if (n == "Water2") m.EnableKeyword("_EMISSION");
            if (!particle && n != "Sky") m.enableInstancing = true; // instantsitud asjad (Kodusaar 2 objektid, rohi) – variant jääb ehitusse
            EditorUtility.SetDirty(m);
        }

        static void Refs()
        {
            const string p = RES + "/Refs.asset";
            var r = AssetDatabase.LoadAssetAtPath<KRefs>(p);
            if (r == null) { r = ScriptableObject.CreateInstance<KRefs>(); AssetDatabase.CreateAsset(r, p); }
            var ren = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(REN);
            r.ssao = ren != null ? ren.rendererFeatures.FirstOrDefault(f => f is ScreenSpaceAmbientOcclusion) : null;
            EditorUtility.SetDirty(r);
        }

        // ---------- stseen ----------
        static void Scene()
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 45; RenderSettings.fogEndDistance = 190;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(RES + "/Sky.mat");
            new GameObject("Klotsisaar").AddComponent<App>();
            EditorSceneManager.SaveScene(sc, SCENE);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE, true) };
        }

        // ---------- mängija ----------
        static void Player()
        {
            PlayerSettings.companyName = "Klotsisaar"; PlayerSettings.productName = "Klotsisaar Unity proov";
            PlayerSettings.bundleVersion = "0.1." + DateTime.UtcNow.ToString("MMddHHmm");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "ee.klotsisaar.unityproov");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "ee.klotsisaar.unityproov");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true; PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode = int.Parse(DateTime.UtcNow.ToString("MMddHH"));
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan }); // S25 FE (Xclipse) Vulkaniga must pilt 16.11
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.OpenGLCore, GraphicsDeviceType.Vulkan });
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true; PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.usePlayerLog = true;
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps != null) { var so = new SerializedObject(ps); var p = so.FindProperty("activeInputHandler"); if (p != null && p.intValue != 0) { p.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); } }
            EditorUserBuildSettings.buildAppBundle = false;
        }

        // ---------- ehitus ----------
        static string Arg(string n)
        {
            var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null;
        }
        public static void CI()
        {
            Setup();
            if (File.Exists("kures.keystore"))   // pilv: sama allkiri kui MSI APK-del (Androidi avalik debug-võtme parool)
            { PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = Path.GetFullPath("kures.keystore"); PlayerSettings.Android.keystorePass = "android"; PlayerSettings.Android.keyaliasName = "androiddebugkey"; PlayerSettings.Android.keyaliasPass = "android"; }
            var target = EditorUserBuildSettings.activeBuildTarget;
            string outp = Arg("-customBuildPath") ?? ("Build/" + target + (target == BuildTarget.Android ? "/klotsisaar.apk" : "/klotsisaar.x86_64"));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outp)));
            var opt = new BuildPlayerOptions { scenes = new[] { SCENE }, locationPathName = outp, target = target, options = BuildOptions.None };
            var rep = BuildPipeline.BuildPlayer(opt);
            Debug.Log("[K] ehitus: " + rep.summary.result + " " + rep.summary.totalSize / 1048576 + " MB, vigu " + rep.summary.totalErrors + " → " + outp);
            if (rep.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
            else EditorApplication.Exit(0);
        }
    }
}
