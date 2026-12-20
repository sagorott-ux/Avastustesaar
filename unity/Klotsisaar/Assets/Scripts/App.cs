// Unity proov: käivitus, näidiste menüü (film, saar, liigutused, päev/õhtu/öö, vihm, kvaliteet), puute- ja klaviatuurijuhtimine
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Klotsi
{
    public class App : MonoBehaviour
    {
        public static App I;
        Transform worldGo; World w; Klotsu K; Beriti ber; Env env; Hud hud; CamRig cam; DinoFilm film;
        string cur; bool run; int dayIx = 1; bool rainOn;
        static readonly string[] Days = { "hommik", "päev", "õhtu", "öö" };
        static readonly string[] DayNames = { "HOMMIK", "PÄEV", "ÕHTU", "ÖÖ" };
        public bool Busy; // demo/film juhib ise

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<App>() != null) return;
            new GameObject("Klotsisaar").AddComponent<App>();
        }

        void Awake()
        {
            if (Capture.Vaikne()) Capture.Mute(); // robot (-kapture) ja -vaikne: heli välja enne, kui ükski heli algab
            I = this; Application.targetFrameRate = Alus.Rate(); Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.AutoRotation; Screen.autorotateToPortrait = Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true; Screen.autorotateToPortraitUpsideDown = false;
            Look.Make(transform); cam = CamRig.Make(transform); Look.I.SetupCamera(cam.Cam);
            Sfx.Make(transform); hud = Hud.Make(transform);
            BuildPanels();
            if (Mootja.Want) Mootja.Show(true);
        }

        void Start()
        {
            if (Capture.Vaikne()) Capture.Mute(); // -vaikne: tavaline käivitus ilma helita (arvutis)
            var cap = Capture.FromArgs();
            if (cap != null) { cap.Begin(this); return; }
            if (Env.On("kures")) { KuresScene(); ShowPlay(); return; } // Ott 29.11: Kuressaare kesklinn (proov) = -kluba kures
            if (Env.On("saar3")) { Saar3Scene(); ShowPlay(); return; } // O-259 etapp 4: -kluba saar3 = uus klotsisaar kohe
            if (Resources.Load<TextAsset>("Kodu2/info") != null) StartCoroutine(GoHome2(false)); // Kodusaar 2 on avaleht (O-227)
            else { Island(); ShowMenu(); }
        }
        /// laadimine võtab telefonis mitu sekundit: enne teade ekraanile
        IEnumerator GoHome2(bool play)
        {
            Busy = true; hud.Show(hud.Play); hud.Hint("Laen Kodusaart 2 …"); yield return null; yield return null;
            Home2(); Busy = false;
            hud.Hint(Kodu2.LoadSeconds > 0 ? string.Format("Kodusaar 2 laetud ({0:0} s)", Kodu2.LoadSeconds) : "");
            if (play) ShowPlay(); else ShowMenu();
        }

        // ---------- maailmad ----------
        void Clear()
        {
            if (film != null) { Destroy(film.gameObject); film = null; }
            if (worldGo != null) Destroy(worldGo.gameObject);
            if (cam != null && cam.Cam != null) cam.Cam.farClipPlane = 600;
            if (Look.I != null) Look.I.Mood(false);
            worldGo = new GameObject("maailm").transform; worldGo.SetParent(transform, false);
            K = null; ber = null; w = null; alus = null; s3 = null; lohe = null; kures = null;
            if (cam != null) cam.Solid = q => false;
            if (Alus.Scene) { Shader.SetGlobalVector("_MuruTint", Vector4.zero); Shader.SetGlobalVector("_MargLiiv", Vector4.zero); Alus.Scene = false; if (Alus.SoftScene) Look.I.Warm(false); Alus.SoftScene = false; Look.I.SetQuality(Look.I.Quality); if (!Mootja.Want) Mootja.Show(false); } // O-259: alus-saarest lahkudes tavaline kvaliteet (kui menüü ALUS pole sees)
        }
        System.Func<Vector3, float> gY; System.Func<Vector3, bool> gW; // maapind (klotsimaailm või sujuv saar)
        System.Collections.IEnumerator AllikasMaha(string s) { yield return new WaitForSeconds(7); if (hud != null && hud.SubTekst == s) hud.Sub(""); }
        void Hero(Vector3 p, float yaw) { Hero(p, yaw, w.GroundY, w.Walk); }
        void Hero(Vector3 p, float yaw, System.Func<Vector3, float> ground, System.Func<Vector3, bool> walk)
        {
            gY = ground; gW = walk;
            K = Klotsu.Make(worldGo, p, yaw); K.Ground = ground; K.Walkable = walk;
            cam.Ground = ground; cam.Eye = () => K != null ? K.EyePos : cam.transform.position; cam.HideTarget = h => { if (K != null) K.HideBody(h); };
            if (cam.View == 1) K.HideBody(true);
        }
        public void Island()
        {
            Clear(); cur = "saar";
            w = Klotsi.Island.Build(worldGo); World.Cur = w;
            env = Env.Make(worldGo, w.WaterY, false);
            env.MakeFire(w.Pts["fire"]); env.Preset(Days[dayIx], true); env.RainTarget = env.Rain = rainOn ? 1 : 0;
            Hero(w.Pts["spawn"], 20);
            ber = Beriti.Make(worldGo, w.Pts["spawn"] + new Vector3(-1.6f, 0, -1)); ber.Follow = K.transform; ber.Ground = w.GroundY; ber.Walkable = w.Walk;
            cam.Follow(K.transform); cam.Yaw = 20; cam.Pitch = 22; cam.Dist = 8.5f;
            Sfx.I.Ambience("amb_island", .45f); Sfx.I.Music(true);
            hud.SetTitleText("KLOTSISAAR · UNITY PROOV");
        }
        // uus sujuv saar (U1 proov): maastik kõrguskaardist, ümarad puud ja kivid, rohi
        public Saar2 Island2()
        {
            Clear(); cur = "saar2"; Env.SoftClouds = true;
            var s2 = Saar2.Build(worldGo); var m = s2.M;
            env = Env.Make(worldGo, m.SeaY, false); Env.SoftClouds = false; env.FogScale = Mathf.Max(1, m.Size / 150f);
            env.Preset(Days[dayIx], true); env.RainTarget = env.Rain = rainOn ? 1 : 0;
            var sp = m.Pts.ContainsKey("spawn") ? m.Pts["spawn"] : m.At(0, 0);
            Hero(sp, 20, m.GroundY, m.Walk);
            ber = Beriti.Make(worldGo, sp + new Vector3(-1.6f, 0, -1)); ber.Follow = K.transform; ber.Ground = m.GroundY; ber.Walkable = m.Walk;
            cam.Follow(K.transform); cam.Yaw = 20; cam.Pitch = 20; cam.Dist = 9f;
            Sfx.I.Ambience("amb_island", .45f); Sfx.I.Music(true);
            hud.SetTitleText("KLOTSISAAR · UUS SAAR (PROOV)");
            return s2;
        }
        /// Kodusaar 2 (O-227): disainilõime taevasaar, ilu Unitys
        public Kodu2 Home2()
        {
            Clear(); cur = "kodu2"; Env.SoftClouds = true; Env.CloudSpread = 3.2f; Env.CloudLift = 95;
            var k = Kodu2.Build(worldGo); var m = k.M;
            env = Env.Make(worldGo, m != null ? m.SeaY : -45, false); Env.SoftClouds = false; Env.CloudSpread = 1; Env.CloudLift = 0;
            env.FogScale = 3.6f; env.SkyIsland(-100, 280, k.Under); Look.I.Mood(true); cam.Cam.farClipPlane = 2500; // pilvemeri 60 m madalamal: saare kihiline külg ja kosed paistavad (enne kattis udutasand kõik alla −35 m)
            env.Preset(dayIx == 1 ? "kuldne" : Days[dayIx], true); // päev = madal soe päike (Gemini-pilt)
            env.RainTarget = env.Rain = rainOn ? 1 : 0;
            if (m == null) { hud.SetTitleText("KODUSAAR 2: PAKK PUUDUB"); return k; }
            Hero(k.Spawn, k.SpawnYaw, k.Ground, k.Walk); if (!Env.Hide("aarisaed")) K.Fence = k.Fence; // ilu 57t (O-249)
            ber = Beriti.Make(worldGo, k.Spawn + new Vector3(-1.6f, 0, 1)); ber.Follow = K.transform; ber.Ground = k.Ground; ber.Walkable = k.Walk;
            cam.Follow(K.transform); cam.Solid = k.CamTree; cam.SetView(cam.View); // VAADE: selja tagant 6,5 m / silmad / kaugelt (O-238)
            Sfx.I.Ambience("amb_island", .45f); Sfx.I.Music(true);
            hud.SetTitleText("KODUSAAR 2 (PROOV)");
            return k;
        }
        /// O-259 etapp 1: tühi alus-saar (plats, 4 maja, 10 puud, Klotsu) telefoni aluse mõõtmiseks
        public AlusSaar alus; public bool AlusAuto;
        public AlusSaar AlusScene()
        {
            Clear(); cur = "alus"; Alus.Scene = true; Look.I.SetQuality(Look.I.Quality);
            alus = AlusSaar.Build(worldGo); cam.Cam.farClipPlane = 400;
            env = Env.Make(worldGo, -2.2f, false); env.Preset(Days[dayIx], true); env.RainTarget = env.Rain = rainOn ? 1 : 0;
            Hero(alus.Spawn, 0, alus.Ground, alus.Walk);
            cam.Follow(K.transform); cam.Yaw = 20; cam.Pitch = 22; cam.Dist = 8.5f;
            Sfx.I.Ambience("amb_island", .45f); Sfx.I.Music(true);
            hud.SetTitleText("ALUS-SAAR (O-259 MÕÕTMINE)"); Mootja.Show(true);
            StartCoroutine(AlusWalk());
            return alus;
        }
        /// mõõtmise ajal käib Klotsu platsi ümber ringi (kaamera järgneb)
        IEnumerator AlusWalk()
        {
            var a = alus; int i = 0;
            while (alus == a && a != null)
            {
                if (AlusAuto && K != null && !K.Moving) { var pts = new List<Vector3>(); for (int k = 0; k < a.Loop.Count; k++) pts.Add(a.Loop[(i + k) % a.Loop.Count]); pts.Add(a.Loop[i % a.Loop.Count]); K.GoPath(pts, (i / a.Loop.Count) % 2 == 0 ? K.WalkSpeed : K.RunSpeed); i += a.Loop.Count; }
                yield return null;
            }
        }
        /// O-259 etapp 4: Kodusaar 2 klotsidest (kaart Resources/Saar3/kaart.json, Klotsid osad); alus-seaded (30 FPS) alati
        public Saar3 s3;
        public Saar3 Saar3Scene()
        {
            Clear(); cur = "saar3"; Alus.Scene = true; Look.I.SetQuality(Look.I.Quality);
            s3 = Saar3.Build(worldGo); if (s3 == null) { hud.SetTitleText("SAAR3: KAART PUUDUB"); return null; }
            cam.Cam.farClipPlane = 520;
            env = Env.Make(worldGo, s3.SeaY, false); env.FogScale = 3.2f; env.Preset(Days[dayIx], true); // udu kaugemale (robot 24.11: kaugvaade piimjas) env.RainTarget = env.Rain = rainOn ? 1 : 0;
            if (s3.Sky) { env.SkyIsland(Saar3.SEAFLOOR - 32, 75, s3.Under); cam.Cam.farClipPlane = 1500; } // -kluba taevas3: pilvemeri all, kaljupõhi
            Hero(s3.Spawn, s3.SpawnYaw, s3.Ground, s3.Walk);
            cam.Follow(K.transform); cam.Yaw = 0; cam.Pitch = 22; cam.Dist = 8.5f;
            Sfx.I.Ambience("amb_island", .45f); Sfx.I.Music(true);
            hud.SetTitleText("KODUSAAR KLOTSIDEST (PROOV)"); if (Mootja.Want) Mootja.Show(true);
            StartCoroutine(Saar3Walk());
            return s3;
        }
        /// mõõtmisel käib Klotsu kai → turuplats → linnatrepp → Klotsu plats → vaateplats → tagasi (tee kõnnivõrgust)
        public static readonly Vector3[] S3Loop = { new Vector3(54, 0, 14), new Vector3(50, 3, 34), new Vector3(50, 3, 46), new Vector3(62, 3, 50), new Vector3(62, 6, 67), new Vector3(62, 6, 72), new Vector3(70, 6, 78), new Vector3(70, 9, 95), new Vector3(62, 6, 72), new Vector3(62, 3, 50), new Vector3(50, 3, 34) };
        IEnumerator Saar3Walk()
        {
            var a = s3; int i = 0;
            while (s3 == a && a != null)
            {
                if (AlusAuto && K != null && !K.Moving)
                {
                    var to = Saar3.W(S3Loop[i % S3Loop.Length]); var path = a.PathTo(K.transform.position, to, 2.5f); i++;
                    if (path != null && path.Count > 1) K.GoPath(path, i % 3 == 0 ? K.RunSpeed : K.WalkSpeed); else yield return new WaitForSeconds(.5f);
                }
                yield return null;
            }
        }
        /// O-262 koormustest: Lohesaar hall saar ~600 m (Lohesaar.cs), alus-seaded (30 FPS); udu ~250 m, kaugus 400 m
        public Lohesaar lohe;
        public Transform HeroT { get { return K != null ? K.transform : null; } }
        public Lohesaar LohesaarScene()
        {
            Clear(); cur = "lohe"; Env.Pehme = !Env.Hide("pehme"); KB.Pehme = Env.Pehme; Alus.Scene = true; Alus.SoftScene = !Env.Hide("lohepehme"); Look.I.SetQuality(Look.I.Quality); // O-266: pehmed varjud
            lohe = Lohesaar.Build(worldGo); cam.Cam.farClipPlane = 400;
            bool pp = !Env.Hide("lohepilv"); if (pp) { Env.SoftClouds = true; Env.CloudSpread = 3.4f; Env.CloudLift = 62; } // 26.11: ümarad pehmed pilved kõrgel (enne hallid kastid 26–34 m, Vanapuu kohal)
            env = Env.Make(worldGo, 0, false); env.FogScale = 1.32f; env.Preset(Days[dayIx], true);
            if (pp) { Env.SoftClouds = false; Env.CloudSpread = 1; Env.CloudLift = 0; }
            { var mt = Env.Hide("geminitekstuur") ? null : KAtlas.Loe("meri"); var mg = env.transform.Find("meri"); if (mt != null && mg != null) { var mm = mg.GetComponent<MeshRenderer>().material; mm.SetTexture("_BaseMap", mt); mm.SetTextureScale("_BaseMap", new Vector2(.22f, .22f)); mm.SetColor("_BaseColor", new Color(.92f, 1f, 1f, mm.GetColor("_BaseColor").a)); } } // 26.11 Otti maalitud meri
            { var vs = Env.Hide("uusvesi") ? null : Resources.Load<Shader>("K/Vesi"); var mg = env.transform.Find("meri"); if (vs != null && vs.isSupported && mg != null) { var vm = new Material(vs) { name = "meri_stiliseeritud" }; vm.SetTexture("_DepthMap", Lohesaar.SygavusKaart(512)); vm.SetVector("_MapRect", new Vector4(-Lohesaar.HALF, -Lohesaar.HALF, 2 * Lohesaar.HALF, 0)); var mt2 = KAtlas.Loe("meri"); if (mt2 != null) vm.SetTexture("_BaseMap", mt2); mg.GetComponent<MeshRenderer>().sharedMaterial = vm; } } // 27.11 O-276 stiliseeritud meri (Oceanhorn 2 suund)
            if (dayIx == 1 && !Env.Hide("lohevalgus")) { env.Hour = env.HourTarget = Env.Hide("kuldne") ? 14.8f : Env.Ilme == 2 ? 17.0f : 16.0f; } // 27.11: 16.0 kuldse näidise poole (14,8 oli lame ja valkjas); 26.11: päev = pärastlõuna (madalam päike: pikemad varjud, soojem, sügavam pilt; keskpäev oli lame)
            Shader.SetGlobalVector("_MargLiiv", Env.Hide("margliiv") ? Vector4.zero : new Vector4(.15f, .75f, 0, 1));
            Shader.SetGlobalVector("_MuruTint", Env.Ilme == 3 ? new Vector4(.46f, .66f, .4f, .8f) : Env.Ilme > 0 && !Env.Hide("muruhele") ? new Vector4(.52f, .84f, .5f, 1) : Vector4.zero); // 27.11: muru vähem kollane (Ott: „tuim“)
            if (!Env.Hide("lohesoe")) Look.I.Warm(true); // O-266: Gemini-meeleolu (soe valge tasakaal, küllastus, kontrast)
            Hero(lohe.Spawn, lohe.SpawnYaw, lohe.Ground, lohe.Walk); cam.Solid = lohe.Solid;
            if (!Env.Hide("loheaed")) { var lw = lohe; K.Fence = (a, b) => lw.Walk(a) && !lw.Walk(b); } // 26.11: hüppes ei lenda majadest/asjadest läbi
            cam.Follow(K.transform); cam.Yaw = 0; cam.Pitch = 22; cam.Dist = 8.5f;
            Sfx.I.Ambience("amb_island", .45f); Sfx.I.Music(true);
            hud.SetTitleText("LOHESAAR"); if (Mootja.Want) Mootja.Show(true);
            if (Capture.Seq() != "lohemoot" && Capture.Seq() != "lohekond" && Capture.Seq() != "lohenaidis") LoheViil.Begin(worldGo, lohe, K, hud);
            StartCoroutine(LoheWalk());
            return lohe;
        }
        IEnumerator GoKures() { Busy = true; hud.Show(hud.Play); hud.Hint("Laen Kuressaaret …"); yield return null; yield return null; KuresScene(); Busy = false; hud.Hint(""); ShowPlay(); }
        /// Ott 29.11: Kuressaare kesklinn OpenStreetMap'ist (proov, Kures.cs); valgus nagu Lohesaarel
        public Kures kures;
        public Kures KuresScene()
        {
            Clear(); cur = "kures"; Env.Pehme = !Env.Hide("pehme"); KB.Pehme = Env.Pehme; Alus.Scene = true; Alus.SoftScene = !Env.Hide("lohepehme"); Look.I.SetQuality(Look.I.Quality);
            kures = Kures.Build(worldGo); if (kures == null) { hud.SetTitleText("KURESSAARE: ANDMED PUUDUVAD"); return null; }
            cam.Cam.farClipPlane = Kures.FAR_M; if (!Env.Hide("virvendus")) cam.Cam.nearClipPlane = .25f; // O-313: telefoni sügavustäpsus 2,5× parem // 30.11: kaugplokid (lihtsad) kuni FAR_M
            Env.SoftClouds = true; Env.CloudSpread = 3.4f; Env.CloudLift = 62; // ümarad pehmed pilved (nagu Lohesaarel), mitte kastid
            env = Env.Make(worldGo, 0, false); env.FogScale = 1.5f; env.Varjuvalgus = 1.34f; env.Preset(Days[dayIx], true);
            Env.SoftClouds = false; Env.CloudSpread = 1; Env.CloudLift = 0;
            { var mt = Env.Hide("geminitekstuur") ? null : KAtlas.Loe("meri"); var mg = env.transform.Find("meri"); if (mt != null && mg != null) { var mm = mg.GetComponent<MeshRenderer>().material; mm.SetTexture("_BaseMap", mt); mm.SetTextureScale("_BaseMap", new Vector2(.22f, .22f)); mm.SetColor("_BaseColor", new Color(.92f, 1f, 1f, mm.GetColor("_BaseColor").a)); } }
            { var mg = env.transform.Find("meri"); if (mg != null) { float sc = (kures.Extent + 1600) / 700f; mg.position = new Vector3(kures.Center.x, 0, kures.Center.y); mg.localScale = new Vector3(sc, 1, sc); var mr = mg.GetComponent<MeshRenderer>(); if (mr != null && mr.material.HasProperty("_BaseMap")) mr.material.SetTextureScale("_BaseMap", new Vector2(.22f, .22f) * sc / 1.7f); } } // 30.11: meri saare ümber (saar ~2 × 2,5 km)
            if (Kures.TalvVesi) { var mg = env.transform.Find("meri"); if (mg != null) Kures.TalvineMeri(mg.GetComponent<MeshRenderer>()); }
            if (dayIx == 1) env.Hour = env.HourTarget = 15.5f;
            Shader.SetGlobalVector("_MargLiiv", new Vector4(.15f, .75f, 0, 1));
            Shader.SetGlobalVector("_MuruTint", new Vector4(.5f, .78f, .46f, .3f)); // 01.12 vähem rohelist (foto: kevadmuru oliivikas) // linnamuru: roheline, aga mitte neoon
            if (!Env.Hide("lohesoe")) Look.I.Warm(true);
            Hero(kures.Spawn, kures.SpawnYaw, kures.Ground, kures.Walk); cam.Solid = kures.Solid; cam.Linn = !Env.Hide("kaamlinn"); cam.SeesLisa = q => kures.KinniP(q, 0); cam.Miks = q => kures.KinniP(q, 0) ? kures.KinniMiks(q) : "tegelane";
            var kw = kures; K.Fence = (a, b) => kw.Walk(a) && !kw.Walk(b);
            cam.Follow(K.transform); cam.Yaw = kures.SpawnYaw; cam.Pitch = 18; cam.Dist = 9f;
            Sfx.I.Ambience("amb_island", .45f); Sfx.I.Music(true);
            hud.SetTitleText("KURESSAARE"); hud.Sub(kures.Allikas); if (!Env.Hide("allikas313")) StartCoroutine(AllikasMaha(kures.Allikas)); // O-313: allikaviide ekraani keskel segas vaadet (Ott: „ei näe kuhu minna“)
            var ks = Capture.Seq(); if (!Env.Hide("kureslugu") && (ks == null || ks == "kureslugu" || ks == "kurespalved" || ks == "kureslinn" || ks == "kuresvaba" || ks == "kuressaladus" || ks == "kuresretked" || ks == "kurespaev" || ks == "kuresleiud" || ks == "kuresseiklus" || ks == "kuresoskus" || ks == "kuresjatku" || ks == "kuresjatku2" || ks == "kuresjatku3" || ks == "kuresseiklus2" || ks == "kuresseiklus3" || ks == "kuresilu" || ks == "kuresilutalv" || ks == "kuressoit" || ks == "kuresoo" || ks == "kureshooaeg" || ks == "kuresmeri" || ks == "kuresrahvas" || ks == "kurespuhad")) KuresLugu.Begin(worldGo, kures, K, hud, ks != null); // O-288
            return kures;
        }
        /// mõõtmisel käib Klotsu ringteed (Lohesaar.Tour, 4 m sammud) läbi kõigi 9 piirkonna, jookseb
        IEnumerator LoheWalk()
        {
            var a = lohe;
            while (lohe == a && a != null)
            {
                if (AlusAuto && K != null && !K.Moving)
                {
                    float best = 1e9f; int bi = 0; var kp = K.transform.position;
                    for (int k = 0; k < a.Tour.Count; k++) { float d = (a.Tour[k] - kp).sqrMagnitude; if (d < best) { best = d; bi = k; } }
                    var pts = new List<Vector3>(); for (int k = 1; k <= a.Tour.Count; k++) pts.Add(a.Tour[(bi + k) % a.Tour.Count]);
                    K.GoPath(pts, K.RunSpeed);
                }
                yield return null;
            }
        }
        /// menüü MÕÕDA 5 MIN: telefonis aluse logi persistentDataPath/alus_*.json (laeb alus-saare, kui pole)
        void Measure()
        {
            if (measuring || (Mootja.I != null && Mootja.I.Recording)) return; measuring = true;
            if (cur != "alus" && cur != "saar3" && cur != "lohe") LohesaarScene(); ShowPlay(); AlusAuto = true; Mootja.Show(true);
            var path = System.IO.Path.Combine(Application.persistentDataPath, (cur == "saar3" ? "saar3_" : cur == "lohe" ? "lohe_" : "alus_") + System.DateTime.Now.ToString("yyyyMMdd_HHmm") + ".json");
            StartCoroutine(MeasureRun(path));
        }
        bool measuring;
        IEnumerator MeasureRun(string path)
        {
            for (int s = 5; s > 0; s--) { Mootja.I.Status = "ALUSTAN " + s + " s pärast"; yield return new WaitForSecondsRealtime(1); }
            yield return Mootja.I.Record(300, path, cur == "saar3" ? "saar3 (klotsidest) telefonis" : cur == "lohe" ? "Lohesaar koormustest telefonis (O-262)" : "alus-saar telefonis", 0);
            AlusAuto = false; measuring = false; hud.Hint("Mõõtmine valmis: " + path); StartCoroutine(HintOff());
        }
        /// O-259 etapp 2: üks klotsikomplekti osa laual (kontaktlehe pildid); Klotsu kõrval mõõtkavaks. Tagastab osa GameObjecti
        public GameObject KlotsScene(KOsa o, bool klotsu = true)
        {
            Clear(); cur = "klotsid"; cam.Cam.farClipPlane = 400;
            var go = Klotsid.Build(o, worldGo, new Vector3(-o.Size.x / 2, 0, -o.Size.z / 2), 0);
            var bd = new Bounds(go.transform.position, Vector3.zero); foreach (var r in go.GetComponentsInChildren<Renderer>()) bd.Encapsulate(r.bounds);
            float ty = Mathf.Min(-.31f, bd.min.y - .02f); var tb = new KB(); tb.Solid = false; tb.Box(new Vector3(-40, ty - .5f, -40), new Vector3(40, ty, 40), KC.Muru, KC.Kalju2, false); tb.Go("laud", worldGo);
            env = Env.Make(worldGo, -60, false); env.Preset("päev", true);
            System.Func<Vector3, float> gy = p => { var g = Klotsid.Ground(p, 2); return float.IsNaN(g) ? ty : g; };
            var kp = new Vector3(-o.Size.x / 2 - 1.2f, 0, -o.Size.z / 2 + .8f); kp.y = gy(kp); Hero(kp, 150, gy, p => true);
            if (!klotsu) K.gameObject.SetActive(false);
            hud.SetTitleText("KLOTS: " + o.Nimi);
            return go;
        }
        public DinoFilm Valley()
        {
            Clear(); cur = "org";
            w = Klotsi.Valley.Build(worldGo); World.Cur = w;
            env = Env.Make(worldGo, w.WaterY, true, new Color(.36f, .25f, .15f, .93f));
            Hero(w.Pts["out"], 45);
            film = DinoFilm.Make(worldGo); film.Setup(w, K);
            return film;
        }

        // ---------- liides ----------
        static readonly Color Green = U.Hex("#3fae4a"), Blue = U.Hex("#2f6fd0"), Orange = U.Hex("#e8893a"), Grey = new Color(.15f, .17f, .2f, .78f), Purple = U.Hex("#7a4fd0");
        void BuildPanels()
        {
            // menüü
            var m = hud.Menu; float y = 680;
            hud.Btn(m, "ALUS-SAAR", new Vector2(.5f, .5f), new Vector2(-290, 840), new Vector2(280, 110), U.Hex("#5a6b7d"), () => { if (cur != "alus") AlusScene(); ShowPlay(); }, 32);
            mootBtn = hud.Btn(m, "", new Vector2(.5f, .5f), new Vector2(0, 840), new Vector2(280, 110), U.Hex("#5a6b7d"), () => { Mootja.Want = !Mootja.Want; Mootja.Show(Mootja.Want || cur == "alus"); MenuLabels(); }, 32);
            hud.Btn(m, "MÕÕDA 5 MIN", new Vector2(.5f, .5f), new Vector2(290, 840), new Vector2(280, 110), U.Hex("#5a6b7d"), Measure, 32);
            hud.Btn(m, "FILM: DINOSAURUSTE ORG", new Vector2(.5f, .5f), new Vector2(-220, y), new Vector2(420, 150), Purple, PlayFilm, 36);
            hud.Btn(m, "KURESSAARE (PROOV)", new Vector2(.5f, .5f), new Vector2(220, y), new Vector2(420, 150), U.Hex("#b5442e"), () => { if (cur != "kures") StartCoroutine(GoKures()); else ShowPlay(); }, 36); y -= 165; // 30.11: Kuressaare saar telefonis proovimiseks (Lohesaar jääb alles)
            hud.Btn(m, "SAAR: KÕNNI ISE", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(860, 150), Green, () => { if (cur != "saar") Island(); ShowPlay(); }, 46); y -= 165;
            hud.Btn(m, "LOHESAAR (KOORMUSTEST)", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(860, 150), U.Hex("#d9822b"), () => { if (cur != "lohe") LohesaarScene(); ShowPlay(); }, 46); y -= 165;
            hud.Btn(m, "LOHESAAR: UUS MÄNG", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(860, 150), U.Hex("#c96a1f"), () => { PlayerPrefs.DeleteKey("lohe_jatka"); PlayerPrefs.DeleteKey("lohe_kivid"); PlayerPrefs.Save(); LohesaarScene(); ShowPlay(); }, 46); y -= 165; // 26.11: jätkamine salvestub, siit algusest
            hud.Btn(m, "KODUSAAR KLOTSIDEST (PROOV)", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(860, 150), U.Hex("#1f9e8a"), () => { if (cur != "saar3") Saar3Scene(); ShowPlay(); }, 46); y -= 165; // O-259 etapp 4 (enne: uus sujuv saar = saar2)
            hud.Btn(m, "KLOTSU LIIGUTUSED", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(860, 150), Blue, () => { if (cur != "saar" && cur != "saar2" && cur != "kodu2") Island(); ShowMoves(); }, 46); y -= 165;
            dayBtn = hud.Btn(m, "", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(860, 150), Orange, () => { dayIx = (dayIx + 1) % Days.Length; if (env != null) env.Preset(Days[dayIx]); MenuLabels(); }, 46); y -= 165;
            rainBtn = hud.Btn(m, "", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(860, 150), Grey, () => { rainOn = !rainOn; if (env != null) env.RainTarget = rainOn ? 1 : 0; MenuLabels(); }, 46); y -= 165;
            qBtn = hud.Btn(m, "", new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(860, 150), Grey, () => { if (Alus.Global) { Alus.Global = false; Look.I.SetQuality(0); } else if (Look.I.Quality == 2) { Alus.Global = true; Look.I.SetQuality(Look.I.Quality); } else Look.I.SetQuality(Look.I.Quality + 1); MenuLabels(); }, 46); y -= 165;
            hud.Btn(m, "SULGE", new Vector2(.5f, .5f), new Vector2(0, y - 20), new Vector2(420, 120), Grey, ShowPlay, 40);
            MenuLabels();

            // mäng
            var p = hud.Play;
            hud.Btn(p, "MENÜÜ", new Vector2(1, 1), new Vector2(-150, -190), new Vector2(240, 110), Grey, ShowMenu, 36);
            var viewBtn = hud.Btn(p, "VAADE: TAGANT", new Vector2(1, 1), new Vector2(-190, -320), new Vector2(320, 110), Blue, () => cam.SetView(cam.View + 1), 32);
            cam.OnView = v => viewBtn.GetComponentInChildren<UnityEngine.UI.Text>().text = "VAADE: " + CamRig.ViewName[v];
            hud.Btn(p, "HÜPPA", new Vector2(1, 0), new Vector2(-170, 420), new Vector2(250, 250), Green, () => { if (K != null) K.Jump(1.15f); }, 44);
            runBtn = hud.Btn(p, "KÕNNI", new Vector2(1, 0), new Vector2(-440, 300), new Vector2(230, 140), Blue, () => { run = !run; runBtn.GetComponentInChildren<UnityEngine.UI.Text>().text = run ? "JOOKSE" : "KÕNNI"; }, 36);
            hud.Btn(p, "LIIGUTUSED", new Vector2(1, 0), new Vector2(-170, 170), new Vector2(300, 120), Orange, ShowMoves, 34);

            // liigutused
            var mv = hud.Moves;
            string[,] acts = { { "wave", "LEHVITA" }, { "cheer", "RÕÕMUSTA" }, { "dance", "TANTSI" }, { "sit", "ISTU" }, { "crouch", "KÜKITA" }, { "stretch", "RINGUTA" }, { "point", "NÄITA" }, { "look", "VAATA" }, { "tiptoe", "HIILI" }, { "stomp", "TRAMBI" }, { "surprised", "EHMATA" }, { "fall", "KUKU" } };
            for (int i = 0; i < acts.GetLength(0); i++)
            {
                string a = acts[i, 0]; int cx = i % 3, cy = i / 3;
                hud.Btn(mv, acts[i, 1], new Vector2(.5f, 0), new Vector2((cx - 1) * 330, 760 - cy * 140), new Vector2(310, 120), i % 2 == 0 ? Blue : Green, () => DoAct(a), 34);
            }
            hud.Btn(mv, "TAGASI", new Vector2(.5f, 0), new Vector2(0, 170), new Vector2(420, 110), Grey, ShowPlay, 36);

            // film
            hud.Btn(hud.FilmBar, "JÄTA VAHELE", new Vector2(1, 1), new Vector2(-190, -70), new Vector2(320, 90), new Color(0, 0, 0, .45f), () => { Island(); ShowMenu(); }, 30);
        }
        UnityEngine.UI.Button dayBtn, rainBtn, qBtn, runBtn, mootBtn;
        void MenuLabels()
        {
            dayBtn.GetComponentInChildren<UnityEngine.UI.Text>().text = "AEG: " + DayNames[dayIx];
            rainBtn.GetComponentInChildren<UnityEngine.UI.Text>().text = "VIHM: " + (rainOn ? "SEES" : "VÄLJAS");
            qBtn.GetComponentInChildren<UnityEngine.UI.Text>().text = "GRAAFIKA: " + (Alus.Global ? "ALUS 30 FPS" : new[] { "MADAL", "KESKMINE", "KÕRGE" }[Look.I.Quality]);
            mootBtn.GetComponentInChildren<UnityEngine.UI.Text>().text = "MÕÕTJA: " + (Mootja.Want ? "SEES" : "VÄLJAS");
        }
        void DoAct(string a)
        {
            if (K == null) return;
            float d = a == "dance" ? 4 : a == "sit" || a == "crouch" ? 0 : a == "tiptoe" ? 3 : a == "fall" ? 2.4f : 2;
            if ((a == "sit" || a == "crouch") && K.CurrentAct == a) { K.StopAct(); return; }
            K.Act(a, d, null, d == 0);
            cam.Yaw = K.Yaw + 180; // vaata Klotsut eest
        }
        public void ShowMenu() { hud.Show(hud.Menu); hud.Hint(""); Alus.SetIdle(true); }
        public void ShowPlay() { Alus.SetIdle(false); hud.Show(hud.Play); hud.Hint(cur == "saar" || cur == "saar2" || cur == "kodu2" || cur == "alus" || cur == "saar3" || cur == "lohe" || cur == "kures" ? "Juhtkang või puuduta maad · lohista = pööra kaamerat" : ""); StartCoroutine(HintOff()); }
        void ShowMoves() { Alus.SetIdle(false); hud.Show(hud.Moves); hud.Hint("Vali liigutus"); }
        IEnumerator HintOff() { yield return new WaitForSeconds(5); hud.Hint(""); }

        void PlayFilm()
        {
            var f = Valley(); hud.Show(hud.FilmBar);
            if (Screen.width < Screen.height) { hud.Hint("Pööra telefon külili – film on laiekraanil"); StartCoroutine(HintOff()); }
            f.OnDone = () => { Island(); ShowMenu(); };
            f.Begin();
        }

        // ---------- juhtimine ----------
        Vector2 downPos; float downT; bool dragging, fingerUI; float pinch0;
        void Update()
        {
            if (Busy || K == null || (cur != "saar" && cur != "saar2" && cur != "kodu2" && cur != "alus" && cur != "saar3" && cur != "lohe" && cur != "kures") || film != null) return;
            if (!hud.Play.gameObject.activeSelf && !hud.Moves.gameObject.activeSelf) { K.SetInput(Vector2.zero, false); return; }
            var mv = hud.Joy != null ? hud.Joy.Value : Vector2.zero;
            var kb = new Vector2((Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                                 (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            if (kb.sqrMagnitude > 0) mv = kb.normalized;
            K.SetInput(mv, run || Input.GetKey(KeyCode.LeftShift));
            if (Input.GetKeyDown(KeyCode.Space)) K.Jump(1.15f);

            // puudutused: 1 sõrm = lohista kaamerat / puuduta maad, 2 sõrme = suum
            if (Input.touchCount == 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1); float d = (a.position - b.position).magnitude;
                if (b.phase == TouchPhase.Began) pinch0 = d; else if (pinch0 > 0) { cam.Zoom(pinch0 / Mathf.Max(1, d)); pinch0 = d; }
                dragging = true; return;
            }
            bool down, held, up; Vector2 pos; int id = -1;
            if (Input.touchCount == 1) { var t = Input.GetTouch(0); pos = t.position; down = t.phase == TouchPhase.Began; up = t.phase == TouchPhase.Ended; held = !up && t.phase != TouchPhase.Canceled; id = t.fingerId; }
            else { pos = Input.mousePosition; down = Input.GetMouseButtonDown(0); up = Input.GetMouseButtonUp(0); held = Input.GetMouseButton(0); }
            if (down)
            {
                fingerUI = EventSystem.current != null && (id >= 0 ? EventSystem.current.IsPointerOverGameObject(id) : EventSystem.current.IsPointerOverGameObject());
                downPos = pos; downT = Time.unscaledTime; dragging = false;
            }
            else if (held && !fingerUI)
            {
                var delta = pos - downPos; if (!dragging && delta.magnitude > Screen.height * .015f) dragging = true;
                if (dragging) { cam.Drag(id >= 0 ? Input.GetTouch(0).deltaPosition : (Vector2)(Input.mousePosition) - lastMouse); }
            }
            if (up && !fingerUI && !dragging && Time.unscaledTime - downT < .4f) TapWalk(pos);
            if (Input.mouseScrollDelta.y != 0) cam.Zoom(Input.mouseScrollDelta.y > 0 ? .9f : 1.1f);
            lastMouse = Input.mousePosition;
        }
        Vector2 lastMouse;

        void TapWalk(Vector2 sp)
        {
            var ray = cam.Cam.ScreenPointToRay(sp);
            for (float t = .5f; t < 160; t += .2f)
            {
                var p = ray.GetPoint(t);
                if (p.y <= gY(p) + .02f) { if (gW(p)) { K.GoTo(new Vector3(p.x, gY(p), p.z), run ? K.RunSpeed : K.WalkSpeed); Marker(p); } return; }
            }
        }
        GameObject marker;
        void Marker(Vector3 p)
        {
            if (marker == null) { var mb = new MeshB(); mb.Cyl(Vector3.zero, .28f, .04f, 18, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); marker = mb.Go("siht", transform, Mats.Emit(Texture2D.whiteTexture, new Color(1, .85f, .2f), new Color(1.5f, 1.1f, .2f))); }
            marker.SetActive(true); marker.transform.position = new Vector3(p.x, gY(p) + .03f, p.z); StopCoroutine("MarkerOff"); StartCoroutine("MarkerOff");
        }
        IEnumerator MarkerOff() { yield return new WaitForSeconds(1.2f); if (marker) marker.SetActive(false); }

        // ---------- automaatne näidis (video jaoks) ----------
        public IEnumerator Demo()
        {
            Busy = true; dayIx = 1; rainOn = false; Island(); hud.Show(); env.Preset("päev", true);
            hud.Bars = true; hud.FadeV = 1; hud.FadeTo = 0;
            var spawn = K.Pos;
            // 1 üldplaan
            var c = w.Pts["spawn"];
            cam.Shot(t => c + new Vector3(-16 + t * 1.4f, 16 - t * .5f, -22 + t * .6f), t => c + new Vector3(-8, 0, 6), 46);
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { hud.Title("KLOTSISAAR", "Unity 6 proov · sama saar, uus mootor", U.Smooth(t / 1.2f)); yield return null; }
            yield return new WaitForSeconds(2.4f);
            for (float t = 0; t < 1f; t += Time.deltaTime) { hud.Title("KLOTSISAAR", "Unity 6 proov · sama saar, uus mootor", 1 - U.Smooth(t)); yield return null; }
            hud.Title("", "", 0);
            // 2 kõnd (külgvaade – jalg ei libise)
            var path = new List<Vector3>(); foreach (var q in Klotsi.Island.PathA) path.Add(w.C(q.x, q.y));
            K.Teleport(path[0], U.Yaw(path[1] - path[0]));
            K.GoPath(path.GetRange(0, 4), K.WalkSpeed);
            cam.Shot(t => K.Pos + Quaternion.Euler(0, K.Yaw + 75, 0) * Vector3.forward * 4.2f + Vector3.up * 1.3f, t => K.Pos + Vector3.up * 1.1f, 40);
            hud.Sub("Kõnnib – samm kiiruse järgi, jalg ei libise");
            yield return new WaitForSeconds(5.5f);
            // 3 jooks
            K.GoPath(path.GetRange(3, path.Count - 3), K.RunSpeed);
            cam.Shot(t => K.Pos + Quaternion.Euler(0, K.Yaw + 140, 0) * Vector3.forward * 5.5f + Vector3.up * 1.8f, t => K.Pos + Vector3.up * 1.2f, 44);
            hud.Sub("Jookseb – idu peas vetrub");
            while (K.Moving) yield return null;
            // 4 kivilt kivile
            K.Teleport(w.Pts["pondS"], 0);
            cam.Shot(t => w.Pts["stone1"] + new Vector3(7, 3.2f, -1 + t * .3f), t => K.Pos + Vector3.up * 1, 42);
            hud.Sub("Hüppab kivilt kivile");
            yield return new WaitForSeconds(.6f);
            for (int i = 0; i < 4; i++) { bool done = false; K.JumpTo(w.Pts["stone" + i], .9f, .62f, () => done = true); while (!done) yield return null; yield return new WaitForSeconds(.35f); }
            { bool done = false; K.JumpTo(w.Pts["pondN"], .9f, .62f, () => done = true); while (!done) yield return null; }
            // 5 liigutused lõkke juures
            var f = w.Pts["fire"]; K.Teleport(f + new Vector3(0, 0, -3), 0); K.Face(f + new Vector3(0, 0, -8));
            yield return new WaitForSeconds(.3f);
            hud.Sub("15 liigutust: lehvitab, tantsib, rõõmustab, istub …");
            cam.Shot(t => K.Pos + Quaternion.Euler(0, 180 + Mathf.Sin(t * .3f) * 25, 0) * Vector3.forward * 4.6f + Vector3.up * 1.6f, t => K.Pos + Vector3.up * 1.2f, 38);
            foreach (var a in new[] { "wave", "dance", "cheer", "stomp", "surprised" }) { K.Act(a, a == "dance" ? 3.5f : 1.8f); yield return new WaitForSeconds(a == "dance" ? 3.6f : 1.9f); }
            // 6 õhtu → öö lõkkega
            K.GoTo(w.Pts["seat"] + new Vector3(0, -.5f, 0), K.WalkSpeed); while (K.Moving) yield return null; K.Face(f); yield return new WaitForSeconds(.3f); K.Act("sit", 0, null, true);
            hud.Sub("Päev → õhtu → öö, lõke valgustab");
            env.HourSpeed = 3.2f; env.HourTarget = 22.5f;
            cam.Shot(t => f + new Vector3(4.5f - t * .2f, 2.2f, -5 + t * .15f), t => f + new Vector3(-1, .9f, 0), 40);
            yield return new WaitForSeconds(7.5f);
            env.HourSpeed = 0;
            // 7 vihm (päeval)
            hud.FadeTo = 1; yield return new WaitForSeconds(.7f); K.StopAct();
            env.Preset("päev", true); env.RainTarget = env.Rain = .9f; K.Teleport(w.Pts["door"] + new Vector3(0, 0, -3), 180);
            hud.FadeTo = 0; hud.Sub("Vihm ja udu");
            cam.Shot(t => K.Pos + new Vector3(3 - t * .3f, 2, -5), t => K.Pos + Vector3.up * 1.5f + new Vector3(0, 0, 4), 46);
            K.Act("look", 3);
            yield return new WaitForSeconds(4.5f);
            hud.Sub(""); hud.FadeTo = 1; yield return new WaitForSeconds(1.2f);
            env.RainTarget = env.Rain = 0; hud.Bars = false; Busy = false;
        }
    }
}
