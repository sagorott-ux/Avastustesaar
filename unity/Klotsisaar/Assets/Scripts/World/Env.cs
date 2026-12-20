// Valgus, taevas, meri, pilved, ilm (vihm), öö (tähed, jaanimardikad), lõke
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public class Env : MonoBehaviour
    {
        public static Env I;
        public Light Sun; Material sky; Material water; Transform waterT;
        public float Hour = 10.5f, HourTarget = 10.5f, HourSpeed = 0; // HourSpeed > 0 → aeg liigub
        public float Rain, RainTarget, Storm;
        ParticleSystem rain, stars, flies, fireP, sparks, smoke; Light fireL; Transform clouds; ReflectionProbe probe;
        public Vector3 FirePos; public bool FireOn; float fireW;
        float probeT; public float Tint = 1; // 0..1 (pilvesus)
        public Color FogExtra = Color.clear;
        public float WindStrength = .3f;
        /// Kodusaar 2 ilu (Gemini-pilt, Ott 20.11): kuldne päike, selge õhk; vana valkjas valgus: -kpeida gemvalgus
        public bool Gemini = !Hide("gemvalgus");
        public static bool Pehme; public static bool SoftClouds; public static float CloudSpread = 1, CloudLift = 0; public float FogScale = 1, Varjuvalgus = 1; /* 02.12 Kuressaare: varjupoolsed fotoseinad heledamaks */ // suurem saar → udu kaugemale // uus sujuv saar: ümarad pilved
        public bool Tropical; public Color WaterCol = new Color(.18f, .52f, .74f, .8f);

        public static Env Make(Transform parent, float waterY, bool tropical, Color? waterCol = null)
        {
            var go = new GameObject("Keskkond"); go.transform.SetParent(parent, false);
            var e = go.AddComponent<Env>(); I = e; e.Tropical = tropical; if (waterCol.HasValue) e.WaterCol = waterCol.Value; e.Build(waterY); return e;
        }

        void Build(float waterY)
        {
            var sg = new GameObject("Päike"); sg.transform.SetParent(transform, false);
            Sun = sg.AddComponent<Light>(); Sun.type = LightType.Directional; Sun.shadows = Alus.Active && !On("aluspehme") ? LightShadows.Hard : LightShadows.Soft; Sun.shadowStrength = .85f; Sun.shadowBias = .04f; Sun.shadowNormalBias = .3f;
            RenderSettings.sun = Sun;
            sky = Mats.Sky(); RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            // meri
            var mb = new MeshB(); float S = 700; int n = 1;
            mb.Quad(new Vector3(-S, 0, -S), new Vector3(S, 0, -S), new Vector3(S, 0, S), new Vector3(-S, 0, S), Vector3.up, new Rect(0, 0, S / 6f, S / 6f));
            water = Mats.Water(WaterCol);
            var wg = mb.Go("meri", transform, water); waterT = wg.transform; wg.transform.position = new Vector3(0, waterY, 0);
            wg.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // peegeldus: ainult taevas, uuendatakse harva
            var pg = new GameObject("peegeldus"); pg.transform.SetParent(transform, false); pg.transform.position = new Vector3(0, 8, 0);
            probe = pg.AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; probe.resolution = 128; probe.size = new Vector3(1000, 400, 1000); probe.cullingMask = 0; probe.clearFlags = ReflectionProbeClearFlags.Skybox; probe.hdr = true;
            // pilved
            clouds = new GameObject("pilved").transform; clouds.SetParent(transform, false);
            var cb = new MeshB();
            for (int i = 0; i < 14; i++)
            {
                float a = U.Hash(i, 1, 3) * Mathf.PI * 2, r = (25 + U.Hash(i, 2, 3) * 70) * CloudSpread; var c = new Vector3(Mathf.Cos(a) * r, 26 + CloudLift + U.Hash(i, 3, 3) * 8 * CloudSpread, Mathf.Sin(a) * r);
                int parts = 4 + (int)(U.Hash(i, 4, 3) * 5);
                for (int k = 0; k < parts; k++)
                {
                    var o = new Vector3((U.Hash(i, k, 5) - .5f) * 12, (U.Hash(i, k, 6) - .5f) * 1.5f, (U.Hash(i, k, 7) - .5f) * 7);
                    var cs = new Vector3(4 + U.Hash(i, k, 8) * 6, 1.6f + U.Hash(i, k, 9) * 1.4f, 3 + U.Hash(i, k, 10) * 4) * CloudSpread; o *= CloudSpread;
                    if (SoftClouds) cb.Sphere(c + o, cs * .62f, 12, Quaternion.identity, Pal.Uv(Color.white)); else cb.Box(c + o, cs, Quaternion.identity, Pal.Uv(Color.white));
                }
            }
            var cg = cb.Go("pilv", clouds, SoftClouds && Pehme && !Hide("pilvehele") ? PilvMat = Mats.Emit(Texture2D.whiteTexture, new Color(.97f, .97f, 1f), new Color(.5f, .52f, .58f)) : Pal.Mat); // 27.11: pehmed pilved seest helendavad (varjupool oli pruunikashall) cg.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            rain = Particles("vihm", 0, new Color(.75f, .85f, 1f, .55f), false);
            {
                var m = rain.main; m.startLifetime = 1.1f; m.startSpeed = 0; m.startSize = .05f; m.maxParticles = 4000; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 0;
                var v = rain.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-1.5f); v.y = new ParticleSystem.MinMaxCurve(-17); v.z = new ParticleSystem.MinMaxCurve(0);
                var sh = rain.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30, 1, 30); sh.position = new Vector3(0, 14, 0);
                var r = rain.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .045f; r.lengthScale = 1;
                var em = rain.emission; em.rateOverTime = 0;
            }
            stars = Particles("tähed", 0, Color.white, true);
            {
                var m = stars.main; m.startLifetime = 1e6f; m.startSpeed = 0; m.maxParticles = 900; m.simulationSpace = ParticleSystemSimulationSpace.Local; m.startSize = new ParticleSystem.MinMaxCurve(.5f, 1.6f);
                var sh = stars.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 300; sh.radiusThickness = 0;
                var em = stars.emission; em.rateOverTime = 0; stars.Emit(900);
            }
            flies = Particles("jaanimardikad", 0, new Color(1f, .95f, .5f, 1), true);
            {
                var m = flies.main; m.startLifetime = new ParticleSystem.MinMaxCurve(4, 8); m.startSpeed = .2f; m.startSize = new ParticleSystem.MinMaxCurve(.08f, .16f); m.maxParticles = 120; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var sh = flies.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26, 3, 26); sh.position = new Vector3(0, 3.5f, 0);
                var no = flies.noise; no.enabled = true; no.strength = .6f; no.frequency = .3f;
                var col = flies.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(.2f, .5f), new GradientAlphaKey(1, .7f), new GradientAlphaKey(0, 1) }); col.color = g;
                var em = flies.emission; em.rateOverTime = 0;
            }
        }

        ParticleSystem Particles(string n, float rate, Color c, bool add)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = add ? Mats.ParticleAdd(c) : Mats.ParticleAlpha(c);
            var m = ps.main; m.playOnAwake = false; m.startColor = Color.white;
            var em = ps.emission; em.rateOverTime = rate;
            ps.Play(); return ps;
        }

        /// lõke: leegid (osakesed), sädemed, suits, värelev valgus
        public void MakeFire(Vector3 p, float scale = 1)
        {
            FirePos = p; FireOn = true;
            fireP = Particles("leegid", 0, new Color(1f, .55f, .15f, 1), true); fireP.transform.position = p + Vector3.up * .15f;
            {
                var m = fireP.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.45f, .9f); m.startSpeed = new ParticleSystem.MinMaxCurve(.6f, 1.4f); m.startSize = new ParticleSystem.MinMaxCurve(.35f * scale, .7f * scale); m.maxParticles = 300; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var sh = fireP.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8; sh.radius = .28f * scale; sh.rotation = new Vector3(-90, 0, 0);
                var col = fireP.colorOverLifetime; col.enabled = true; var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(1, .9f, .5f), 0), new GradientColorKey(new Color(1, .45f, .1f), .5f), new GradientColorKey(new Color(.6f, .1f, .05f), 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.9f, .15f), new GradientAlphaKey(.5f, .6f), new GradientAlphaKey(0, 1) }); col.color = g;
                var sz = fireP.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .6f), new Keyframe(.3f, 1), new Keyframe(1, .2f)));
                var em = fireP.emission; em.rateOverTime = 70;
            }
            sparks = Particles("sädemed", 0, new Color(1f, .7f, .3f, 1), true); sparks.transform.position = p + Vector3.up * .3f;
            {
                var m = sparks.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3); m.startSize = new ParticleSystem.MinMaxCurve(.03f, .07f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = -.05f;
                var sh = sparks.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 20; sh.radius = .2f; sh.rotation = new Vector3(-90, 0, 0);
                var no = sparks.noise; no.enabled = true; no.strength = 1; no.frequency = 1.5f;
                var em = sparks.emission; em.rateOverTime = 9;
            }
            smoke = Particles("suits", 0, new Color(.55f, .55f, .58f, .22f), false); smoke.transform.position = p + Vector3.up * 1.2f;
            {
                var m = smoke.main; m.startLifetime = new ParticleSystem.MinMaxCurve(3, 5); m.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 1); m.startSize = new ParticleSystem.MinMaxCurve(.6f, 1.2f); m.simulationSpace = ParticleSystemSimulationSpace.World;
                var sh = smoke.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 10; sh.radius = .2f; sh.rotation = new Vector3(-90, 0, 0);
                var sz = smoke.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(1, 2.5f)));
                var col = smoke.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(0, 1) }); col.color = g;
                var em = smoke.emission; em.rateOverTime = 3;
            }
            var lg = new GameObject("lõkkevalgus"); lg.transform.SetParent(transform, false); lg.transform.position = p + Vector3.up * .9f;
            fireL = lg.AddComponent<Light>(); fireL.type = LightType.Point; fireL.color = new Color(1, .62f, .3f); fireL.range = 9 * scale; fireL.intensity = 0; fireL.shadows = LightShadows.None;
        }

        /// taevasaar (O-205): merd pole, all on pilvemeri
        /// silumine: -kpeida meri,kuhi,lahi,loor,udu,vaht → need kihid välja (proovipildid, mis teeb valged kerad)
        static string hideArg; static readonly System.Collections.Generic.Dictionary<string, bool> hideC = new System.Collections.Generic.Dictionary<string, bool>();
        /// ilu 23: tulemus vahemällu – enne loeti käsurida igal kutsel (toonikaardi pikslisilmus 1M× → maastiku laadimine +4 s)
        /// ilu 46: kõik „-kpeida“/„-kluba“ esinemised (mitu argumenti või komaga loetelu, ka „-kpeida=a,b“), tühikud/jutumärgid ära → ",a,b,"
        static string ArgList(string[] a, string key)
        {
            var sb = new System.Text.StringBuilder(",");
            for (int i = 0; i < a.Length; i++)
            {
                string v = null;
                if (a[i] == key && i + 1 < a.Length) v = a[i + 1]; else if (a[i].StartsWith(key + "=")) v = a[i].Substring(key.Length + 1);
                if (v == null) continue;
                foreach (var p in v.Split(',', ';', ' ')) { var q = p.Trim().Trim('"', '\''); if (q.Length > 0) sb.Append(q).Append(','); }
            }
            return sb.ToString();
        }
        /// 27.11 (Ott: „väga igav ja tuim“): ilme 0 = senine pehme, 1 = selge ja erk, 2 = muinasjutt (käsurida -kilme N, muidu PlayerPrefs lohe_ilme)
        static int ilmeS = -1; public static int Ilme { get { if (ilmeS < 0) { ilmeS = PlayerPrefs.GetInt("lohe_ilme", 3); /* 29.11 vaikimisi päris valgus (Ott: „juba palju parem“) */ /* 27.11: vaikimisi selge (Ott: „tuim“), 0 oli udune */ var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-kilme") int.TryParse(a[i + 1], out ilmeS); } return ilmeS; } set { ilmeS = value; } }
        public static bool Hide(string k)
        {
            if (hideArg == null)
            {
                hideArg = ","; var a = System.Environment.GetCommandLineArgs();
                hideArg = ArgList(a, "-kpeida");
            }
            bool r; if (!hideC.TryGetValue(k, out r)) { r = hideArg.Contains("," + k + ","); hideC[k] = r; } return r;
        }
        /// ilu 40: vaikimisi VÄLJAS olev proov (nt -kluba trepimajad) – paigutust muutvad asjad ainult beetaproovis, kuni Ott otsustab
        static string onArg; static readonly System.Collections.Generic.Dictionary<string, bool> onC = new System.Collections.Generic.Dictionary<string, bool>();
        public static bool On(string k)
        {
            if (onArg == null)
            {
                onArg = ","; var a = System.Environment.GetCommandLineArgs();
                onArg = ArgList(a, "-kluba");
            }
            bool r; if (!onC.TryGetValue(k, out r)) { r = onArg.Contains("," + k + ","); onC[k] = r; } return r;
        }
        public void SkyIsland(float floorY, float radius, System.Func<float, float, float, bool> under = null)
        {
            skyIsle = true; if (waterT != null) waterT.gameObject.SetActive(false);
            if (clouds != null) clouds.gameObject.SetActive(false); // multikapilved maha → pehmed pilvelaigud
            var puff = Misc.Puff(); var rnd = new System.Collections.Generic.List<ParticleSystem.Particle>();
            // pilvemeri: suured pehmed laigud saare all, kaugel servas tihedamalt
            for (int i = 0; i < (Hide("meri") ? 0 : 520); i++)
            {
                float a = U.Hash(i, 1, 41) * Mathf.PI * 2, r = Mathf.Lerp(radius * 1.05f, radius * 3.4f, Mathf.Sqrt(U.Hash(i, 2, 41))); // saare alt välja: muidu kerad saare külje ees
                var c = new Vector3(Mathf.Cos(a) * r, floorY - 4 - U.Hash(i, 3, 41) * 22, Mathf.Sin(a) * r);
                float sz = 70 + U.Hash(i, 4, 41) * 120, lo = U.Hash(i, 3, 41);
                if (under != null && under(c.x, c.z, sz * .6f + 25)) { c.y = floorY - 70 - U.Hash(i, 6, 41) * 30; sz = Mathf.Min(sz, 90); }
                else if (under != null && under(c.x, c.z, 200)) { sz = Mathf.Min(sz, 110); c.y -= 15; } // saare lähedal väiksemad ja madalamad // saare all: sügavamale, muidu kerad kalju ees
                rnd.Add(Puff(c, sz, Color.Lerp(new Color(1f, .98f, .95f, .95f), new Color(.8f, .85f, .94f, .9f), lo), U.Hash(i, 5, 41)));
            }
            // taevapilved: kuhjpilved kõrgel, iga pilv 6–10 laigust (ülevalt valged, alt hallikad)
            for (int i = 0; i < (Hide("kuhi") ? 0 : 34); i++)
            {
                float a = U.Hash(i, 1, 43) * Mathf.PI * 2, r = radius * (2.6f + U.Hash(i, 2, 43) * 2.6f); // ≥ 730 m: ülevaatekaamera (~640 m) ja saare vahele ei jää pilve (enne valged kerad saare peal)
                var c = new Vector3(Mathf.Cos(a) * r, 150 + U.Hash(i, 3, 43) * 150, Mathf.Sin(a) * r);
                int parts = 6 + (int)(U.Hash(i, 4, 43) * 5); float w = 30 + U.Hash(i, 5, 43) * 40;
                for (int k = 0; k < parts; k++)
                {
                    float up = U.Hash(i, k, 47);
                    var o = new Vector3((U.Hash(i, k, 44) - .5f) * w * 1.6f, up * w * .45f, (U.Hash(i, k, 45) - .5f) * w * .8f);
                    rnd.Add(Puff(c + o, w * (.55f + U.Hash(i, k, 46) * .5f), Color.Lerp(new Color(.82f, .85f, .92f, .92f), new Color(1f, .99f, .96f, .97f), up), U.Hash(i, k, 48)));
                }
            }
            // lähemad madalad pilved (linnast vaadates taevas pole tühi)
            for (int i = 0; i < (Hide("lahi") ? 0 : 26); i++)
            {
                float a = U.Hash(i, 1, 51) * Mathf.PI * 2, r = radius * (1.45f + U.Hash(i, 2, 51) * .85f); // väljaspool saart (enne .75 R → valged kerad saare kohal)
                var c = new Vector3(Mathf.Cos(a) * r, 55 + U.Hash(i, 3, 51) * 55, Mathf.Sin(a) * r); // madalal: ülevaate vaatejoon (cam → saar) on siin kõrgemal
                int parts = 5 + (int)(U.Hash(i, 4, 51) * 4); float w = 16 + U.Hash(i, 5, 51) * 22;
                for (int k = 0; k < parts; k++)
                {
                    float up = U.Hash(i, k, 57);
                    var o = new Vector3((U.Hash(i, k, 54) - .5f) * w * 1.6f, up * w * .4f, (U.Hash(i, k, 55) - .5f) * w * .8f);
                    rnd.Add(Puff(c + o, w * (.55f + U.Hash(i, k, 56) * .5f), Color.Lerp(new Color(.85f, .87f, .93f, .85f), new Color(1f, .99f, .96f, .92f), up), U.Hash(i, k, 58)));
                }
            }
            var ps = Particles("pilvelaigud", 0, Color.white, false);
            { var m = ps.main; m.maxParticles = rnd.Count + 10; m.startLifetime = 1e6f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.loop = false; }
            var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial.SetTexture("_BaseMap", puff); pr.sortMode = ParticleSystemSortMode.Distance; pr.maxParticleSize = 50; pr.minParticleSize = 0;
            pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false;
            ps.SetParticles(rnd.ToArray(), rnd.Count); ps.Pause();
            // udukihid pilvemere kohal: saare alus sulandub pilvedesse nagu Gemini-pildil
            haze.Clear(); var tex = Misc.CloudNoise();
            for (int k = 0; k < (Hide("loor") ? 0 : 4); k++)
            {
                float y = floorY + 3 + k * 10, sz = radius * 9; // pehme ülemine serv: 4 kihti, ülespoole hõredam
                var m = Mats.ParticleAlpha(new Color(1, 1, 1, new[] { .5f, .34f, .2f, .1f }[k])); m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", new Vector2(7 + k, 7 + k)); m.renderQueue = 3000 + k;
                var mesh = new Mesh(); float h = sz / 2;
                mesh.vertices = new[] { new Vector3(-h, 0, -h), new Vector3(h, 0, -h), new Vector3(h, 0, h), new Vector3(-h, 0, h) };
                mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; mesh.RecalculateBounds();
                var g = new GameObject("pilveudu" + k); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(0, y, 0);
                g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; haze.Add(m);
            }
        }
        static ParticleSystem.Particle Puff(Vector3 p, float size, Color c, float rot)
        {
            return new ParticleSystem.Particle { position = p, startSize = size, startColor = c, rotation = rot * 360, remainingLifetime = 1e6f, startLifetime = 1e6f };
        }
        bool skyIsle;
        readonly System.Collections.Generic.List<Material> haze = new System.Collections.Generic.List<Material>();
        void Floor(MeshB b, int n)
        {
            if (b.Count == 0) return;
            var g = b.Go("pilvemeri" + n, transform, Pal.Mat); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
        public void Preset(string p, bool instant = false)
        {
            switch (p)
            {
                case "koit": HourTarget = 6.4f; break;
                case "hommik": HourTarget = 8.5f; break;
                case "päev": HourTarget = 11.5f; break;
                case "kuldne": HourTarget = 16.9f; break;   // madal soe päike, pikad pehmed varjud
                case "õhtu": HourTarget = 18.3f; break;
                case "öö": HourTarget = 22.5f; break;
            }
            if (instant) Hour = HourTarget;
        }

        static Color Grad(float h, Color night, Color dawn, Color day, Color dusk)
        {
            // h 0..24
            if (h < 5) return night; if (h < 6.5f) return Color.Lerp(night, dawn, (h - 5) / 1.5f); if (h < 9) return Color.Lerp(dawn, day, (h - 6.5f) / 2.5f);
            if (h < 16.5f) return day; if (h < 18.6f) return Color.Lerp(day, dusk, (h - 16.5f) / 2.1f); if (h < 20.2f) return Color.Lerp(dusk, night, (h - 18.6f) / 1.6f); return night;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int k = 0; k < haze.Count; k++) if (haze[k]) haze[k].SetTextureOffset("_BaseMap", new Vector2(Time.time * (.0012f + k * .0007f), Time.time * .0005f * (k - 1.5f)));
            if (HourSpeed > 0) { Hour = Mathf.MoveTowards(Hour, HourTarget, HourSpeed * dt); }
            else Hour = U.Damp(Hour, HourTarget, 1.5f, dt);
            Rain = Mathf.MoveTowards(Rain, RainTarget, dt * .35f);
            float h = Hour;
            float elev = Mathf.Sin((h - 6f) / 12f * Mathf.PI);           // −1 … 1
            bool night = elev < -.05f;
            float sunEl = Mathf.Max(elev, -.25f) * 62f;
            float az = Mathf.Lerp(-110, 110, (h - 6) / 12f);
            if (night) { sunEl = 38; az = 160 + (h - 18) * 4; }
            Sun.transform.rotation = Quaternion.Euler(sunEl, az, 0);
            float nightK = Mathf.Clamp01(-elev * 6 + .3f); nightK = U.Smooth(nightK);
            var sunCol = Grad(h, new Color(.55f, .65f, 1f), new Color(1f, .62f, .38f), new Color(1f, .96f, .88f), new Color(1f, .55f, .3f));
            float dayI = Mathf.Lerp(1.9f, 1.2f, Mathf.Clamp01(1 - elev * 2.5f));
            Sun.color = sunCol; Sun.intensity = Mathf.Lerp(dayI, .28f, nightK) * (1 - Rain * .45f);
            Sun.shadowStrength = Mathf.Lerp(.85f, .6f, nightK) * (1 - Rain * .5f);
            // taevas
            var tint = Grad(h, new Color(.2f, .25f, .45f), new Color(.7f, .55f, .55f), Tropical ? new Color(.45f, .62f, .9f) : new Color(.5f, .62f, .85f), new Color(.75f, .5f, .45f));
            tint = Color.Lerp(tint, new Color(.45f, .48f, .52f), Rain * .7f);
            sky.SetColor("_SkyTint", tint);
            sky.SetColor("_GroundColor", Grad(h, new Color(.06f, .07f, .1f), new Color(.45f, .38f, .35f), new Color(.42f, .45f, .48f), new Color(.45f, .3f, .25f)));
            if (skyIsle) sky.SetColor("_GroundColor", Grad(h, new Color(.1f, .12f, .16f), new Color(.86f, .8f, .78f), new Color(.9f, .92f, .96f), new Color(.88f, .74f, .64f))); // taevasaar: horisondi all pilvevalge, mitte muld
            sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(Grad(h, Color.white * .6f, Color.white * 1.35f, Color.white * .95f, Color.white * 1.45f).r, 1.6f, Rain * .5f));
            sky.SetFloat("_Exposure", Mathf.Lerp(1.25f, .32f, nightK) * (1 - Rain * .35f));
            sky.SetFloat("_SunSize", .045f); sky.SetFloat("_SunSizeConvergence", 4.5f);
            // ümbritsev valgus
            RenderSettings.ambientSkyColor = Color.Lerp(Grad(h, new Color(.16f, .2f, .36f), new Color(.55f, .48f, .52f), new Color(.6f, .7f, .85f), new Color(.6f, .45f, .45f)), new Color(.45f, .48f, .52f), Rain * .5f);
            RenderSettings.ambientEquatorColor = Grad(h, new Color(.1f, .12f, .2f), new Color(.6f, .45f, .38f), new Color(.55f, .58f, .55f), new Color(.6f, .4f, .32f));
            RenderSettings.ambientGroundColor = Grad(h, new Color(.05f, .05f, .08f), new Color(.3f, .25f, .2f), new Color(.35f, .32f, .25f), new Color(.3f, .2f, .15f));
            if (skyIsle)
            {   // taevasaar (Gemini-pilt): hele soe õhk, pehmemad varjud, valgemad seinad
                float dayK = 1 - nightK;
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(.8f, .86f, .97f), .55f * dayK);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(.84f, .84f, .82f), .55f * dayK); // neutraalsem (lihv 17: beež-roosa udu → hele sinakas)
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, new Color(.52f, .48f, .36f), .5f * dayK);
                // ilu 1 (Gemini-pilt): madal soe kuldne päike vasakult (~28°), tugevamad pikad varjud, vähem valkjat ümbritsevat valgust → kontrast
                if (Gemini)
                {
                    Sun.transform.rotation = Quaternion.Slerp(Sun.transform.rotation, Quaternion.Euler(28, -122, 0), dayK);
                    Sun.color = Color.Lerp(Sun.color, new Color(1f, .86f, .66f), dayK); Sun.intensity = Mathf.Lerp(Sun.intensity, 2.15f * (1 - Rain * .45f), dayK);
                    Sun.shadowStrength = Mathf.Lerp(Sun.shadowStrength, .92f, dayK);
                    RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(.5f, .6f, .78f), .6f * dayK);
                    RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(.6f, .56f, .5f), .6f * dayK);
                    RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, new Color(.34f, .3f, .22f), .6f * dayK);
                }
                else Sun.shadowStrength *= .74f;
                if (Pehme) // 26.11 Lohesaar (Ott: „liiga kontrastsed jooned“): heledamad varjud, rohkem soojust varjus
                {
                    Sun.shadowStrength *= Ilme == 3 ? 1f : Ilme == 2 ? .92f : Ilme == 1 ? .85f : .62f;
                    RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(.78f, .8f, .86f), .45f * dayK);
                    RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(.82f, .74f, .62f), .45f * dayK);
                    RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, new Color(.6f, .52f, .38f), .45f * dayK);
                    if (nightK > .01f && !Hide("ooambient")) { RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(.2f, .26f, .46f), nightK * .85f); RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(.14f, .16f, .3f), nightK * .85f); RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, new Color(.08f, .08f, .14f), nightK * .85f); } // 29.11 öö: sinakas kuuvalgus (Oti klipp), mitte must
                    if (Ilme > 0 && !Hide("sinivari")) { RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(.6f, .68f, .95f), .6f * dayK); RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(.66f, .66f, .84f), .55f * dayK); if (Ilme == 3) { RenderSettings.ambientSkyColor *= .72f; RenderSettings.ambientEquatorColor *= .7f; RenderSettings.ambientGroundColor *= .6f; } } /* 29.11 ilme 3: tumedam ümbrusvalgus → päike ja vari eristuvad (klipi moodi) */ // 27.11 O-276: varjud sinakas-lillad (Oceanhorn), mitte pruunid
                }
                sky.SetColor("_SkyTint", Color.Lerp(tint, Pehme && Ilme > 0 ? new Color(.5f, .56f, .66f) : new Color(.72f, .7f, .6f), .9f * dayK)); // ilme 1–2: sügavam sinine taevas (piimjas oli tuim) // kõrgem R/G toon = rohkem punase/rohelise hajumist → heledam, piimjam taevas (sinine toon tegi sügavsiniseks)
                sky.SetFloat("_Exposure", Mathf.Lerp(1.7f, .32f, nightK));
            }
            if (Varjuvalgus != 1 && !Hide("linnataevas")) { float dk = 1 - nightK; sky.SetColor("_SkyTint", Color.Lerp(sky.GetColor("_SkyTint"), new Color(.6f, .62f, .67f), dk)); sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(sky.GetFloat("_AtmosphereThickness"), .76f, dk)); sky.SetFloat("_Exposure", Mathf.Lerp(sky.GetFloat("_Exposure"), 2.05f, dk)); } // 03.12 Kuressaare: silmapiir oli kollakasroheline
            if (Varjuvalgus != 1) { float vv = Mathf.Lerp(1, Varjuvalgus, 1 - nightK); RenderSettings.ambientSkyColor *= vv; RenderSettings.ambientEquatorColor *= vv; RenderSettings.ambientGroundColor *= vv; Sun.intensity *= Mathf.Lerp(1, .73f, 1 - nightK); } // 02.12 valged seinad põlesid päikeses läbi
            var fog = Color.Lerp(Grad(h, new Color(.07f, .09f, .16f), new Color(.85f, .62f, .5f), Tropical ? new Color(.7f, .82f, .92f) : new Color(.72f, .82f, .92f), new Color(.88f, .58f, .42f)), new Color(.55f, .58f, .62f), Rain * .7f);
            if (skyIsle) fog = Color.Lerp(fog, new Color(.86f, .91f, .98f), .55f * (1 - nightK));
            fog = Color.Lerp(fog, FogExtra, FogExtra.a);
            float fk = FogScale; if (skyIsle && Camera.main != null) fk *= Mathf.Max(1, Camera.main.transform.position.magnitude / 250f); // kaugelt vaadates saar ei kao udu sisse
            float fs = skyIsle && Gemini ? 1.6f : 1, fe = skyIsle && Gemini ? 2.2f : 1; // ilu 1: selge õhk saare kohal (Gemini), udu alles kaugel
            RenderSettings.fogColor = fog; if (Pehme && sky != null && !Hide("silmapiir")) sky.SetColor("_GroundColor", fog); /* 27.11: horisondi all udu tooni (pruun-hall vöö mere taga) */ if (Pehme && Ilme > 0) { fs *= 2.2f; fe *= 1.8f; } RenderSettings.fogStartDistance = Mathf.Lerp(45, 12, Rain) * fk * fs; RenderSettings.fogEndDistance = Mathf.Lerp(190, 70, Rain) * fk * fe;
            if (Camera.main != null) Camera.main.backgroundColor = fog;
            // meri
            if (water != null)
            {
                float tt = Time.time;
                water.SetTextureOffset("_BaseMap", new Vector2(tt * .012f, tt * .007f));
                water.SetColor("_BaseColor", Color.Lerp(WaterCol, new Color(.05f, .1f, .2f, .9f), nightK * .8f));
            }
            if (clouds != null) { clouds.position += new Vector3(.35f, 0, .12f) * dt; if (clouds.position.x > 60) clouds.position -= new Vector3(120, 0, 40); }
            // vihm kaamera ümber
            if (rain != null)
            {
                var em = rain.emission; em.rateOverTime = Rain * 2600;
                if (Camera.main != null) { var cp = Camera.main.transform.position; rain.transform.position = new Vector3(cp.x, 0, cp.z) + U.Flat(Camera.main.transform.forward) * 6; }
            }
            if (stars != null) { var r = stars.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial.SetColor("_BaseColor", new Color(1, 1, 1, nightK * (1 - Rain) * .9f)); stars.transform.position = Camera.main != null ? Camera.main.transform.position : Vector3.zero; }
            if (flies != null) { var em = flies.emission; em.rateOverTime = nightK * (1 - Rain) * 14; if (FireOn) flies.transform.position = new Vector3(FirePos.x, 0, FirePos.z); }
            // lõke
            fireW = Mathf.MoveTowards(fireW, FireOn ? 1 : 0, dt * .8f);
            if (fireL != null)
            {
                float fl = .82f + Mathf.PerlinNoise(Time.time * 7, 0) * .3f + Mathf.Sin(Time.time * 23) * .04f;
                fireL.intensity = fireW * fl * Mathf.Lerp(2.2f, 6.5f, nightK);
                var e1 = fireP.emission; e1.rateOverTime = 70 * fireW; var e2 = sparks.emission; e2.rateOverTime = 9 * fireW; var e3 = smoke.emission; e3.rateOverTime = 3 * fireW;
            }
            // peegelduse uuendus harva
            probeT -= dt; if (probeT < 0) { probeT = 2.5f; probe.RenderProbe(); }
            Shader.SetGlobalFloat("_KNight", nightK);
            NightK = nightK;
            if (Mats.AtlasEmit != null) Mats.AtlasEmit.SetColor("_EmissionColor", new Color(1, .75f, .4f) * (nightK * 2.2f + .05f));
        }
        /// 05.12 Kuressaare öö (O-306): kuu = üks suur osake tähtede süsteemis kindlas suunas (paistab koos tähtedega)
        public void Kuu(Vector3 suund, float suurus) { if (stars == null) return; var m = stars.main; m.maxParticles = 901; var ep = new ParticleSystem.EmitParams { position = suund.normalized * 280, startSize = suurus, startColor = new Color(1, .96f, .82f, 1), startLifetime = 1e6f, velocity = Vector3.zero, applyShapeToPosition = false }; stars.Emit(ep, 1); }
        public float NightK; public static Material PilvMat; // 29.11 öösel pilved tumedaks
    }
}
