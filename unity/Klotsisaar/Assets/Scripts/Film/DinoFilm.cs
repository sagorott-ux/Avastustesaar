// Seiklus filmina: Dinosauruste org, stseenid 2 (värisenud org), 3 (pesa mäe peal) ja 6 (geisrid) – lugu docs/lood/dinoorg.md,
// hääled app/aud/dino.json (Otti PRO-kloon). Kaadrid nagu multikas: üldplaan → lähiplaan → kahene plaan, sõidud, teravussügavus.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public class DinoFilm : MonoBehaviour
    {
        World w; Klotsu K; Critter maru, kiku; Hud hud; CamRig cam; Env env;
        Transform portal; ParticleSystem portalPs, ventPs, drip; Transform cloud; Material portalMat;
        readonly List<Geyser> gey = new List<Geyser>();
        public bool Done; public Action OnDone; bool NewDinos;
        Vector3 nestP, hollowP; Transform[] eggs;

        public static DinoFilm Make(Transform parent)
        {
            var go = new GameObject("Film: Dinosauruste org"); go.transform.SetParent(parent, false);
            var f = go.AddComponent<DinoFilm>(); return f;
        }

        public void Setup(World world, Klotsu k)
        {
            w = world; K = k; hud = Hud.I; cam = CamRig.I; env = Env.I;
            // uued dinosaurused (O-181, filmilõim: tools/film/dino/tegelased_uued): suu kinni, värv tippudes, ette = −Z
            var gm = Glb.Load("Maru"); var gk = Glb.Load("Kiku");
            Vector3 n = w.Pts["nest"]; nestP = n;
            if (gm != null && gk != null)
            {
                maru = Critter.Make(gm, w.Root, "Maru", 2.8f, null, n, 180, true).Nat(1.617f, 3.326f, 2.8f);
                kiku = Critter.Make(gk, w.Root, "Kiku", 1.2f, null, w.Pts["nestKiku"], 150, true).Nat(.67f, 1.378f, 1.2f);
                maru.Ground = kiku.Ground = w.GroundY; NewDinos = true;
            }
            else
            {
                var glb = Glb.Load("Dino");
                if (glb != null)
                {
                    maru = Critter.Make(glb, w.Root, "Maru", 2.5f, Tint("#4f9a54", "#efe0a2"), n + new Vector3(0, 0, .6f), 180);
                    kiku = Critter.Make(glb, w.Root, "Kiku", 1.35f, Tint("#e8893a", "#ffe6b0"), w.Pts["nestKiku"], 150);
                    maru.Ground = kiku.Ground = w.GroundY;
                }
            }
            if (maru != null && NewDinos) { maru.Idle("SitNest"); }
            BuildPortal(w.Pts["portal"]);
            BuildVent(w.Pts["vent"]);
            BuildNest(n);
            for (int i = 0; i < 4; i++) gey.Add(Geyser.Make(w, w.Pts["gey" + i], i));
            BuildCloud(n + new Vector3(4, 13, 16));
        }
        static List<KeyValuePair<Vector2Int, Color>> Tint(string body, string belly)
        {
            return new List<KeyValuePair<Vector2Int, Color>> { new KeyValuePair<Vector2Int, Color>(new Vector2Int(2, 6), U.Hex(body)), new KeyValuePair<Vector2Int, Color>(new Vector2Int(3, 6), U.Hex(belly)) };
        }

        // ---------- rekvisiit ----------
        void BuildPortal(Vector3 p)
        {
            portal = new GameObject("portaal").transform; portal.SetParent(w.Root, false); portal.position = p; portal.rotation = Quaternion.Euler(0, 45, 0);
            var mb = new MeshB(); var stone = Pal.Uv(U.Hex("#6e6a78"));
            for (int i = 0; i < 22; i++)
            {
                float a = i / 22f * Mathf.PI * 2; var c = new Vector3(Mathf.Cos(a) * 1.9f, 2.0f + Mathf.Sin(a) * 2.0f, 0);
                mb.Box(c, new Vector3(.62f, .62f, .7f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), stone);
            }
            mb.Go("kaar", portal, Pal.Mat);
            var disc = new MeshB(); disc.Sphere(new Vector3(0, 2, 0), new Vector3(1.7f, 1.8f, .05f), 32, Quaternion.identity, new Rect(.5f, .5f, 0, 0));
            portalMat = Mats.Emit(Texture2D.whiteTexture, new Color(.55f, .35f, .95f), new Color(1.2f, .6f, 2.6f));
            disc.Go("valgus", portal, portalMat).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pg = new GameObject("sädelus"); pg.transform.SetParent(portal, false); pg.transform.localPosition = new Vector3(0, 2, 0);
            portalPs = pg.AddComponent<ParticleSystem>(); portalPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            pg.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.ParticleAdd(new Color(.8f, .6f, 1f, 1));
            var m = portalPs.main; m.startLifetime = 1.4f; m.startSpeed = .4f; m.startSize = new ParticleSystem.MinMaxCurve(.05f, .14f); m.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh = portalPs.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.8f;
            var em = portalPs.emission; em.rateOverTime = 40; portalPs.Play();
        }
        void BuildVent(Vector3 p)
        {
            for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2; w.Rock(p + new Vector3(Mathf.Cos(a) * .6f, 0, Mathf.Sin(a) * .6f), .35f, 400 + i, U.Hex("#5d5a58")); }
            var g = new GameObject("aur"); g.transform.SetParent(w.Root, false); g.transform.position = p + Vector3.up * .2f;
            ventPs = g.AddComponent<ParticleSystem>(); ventPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            g.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.ParticleAlpha(new Color(1, 1, 1, .5f));
            var m = ventPs.main; m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f); m.startSpeed = new ParticleSystem.MinMaxCurve(.6f, 1.2f); m.startSize = new ParticleSystem.MinMaxCurve(.4f, .8f); m.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh = ventPs.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12; sh.radius = .2f; sh.rotation = new Vector3(-90, 0, 0);
            var sz = ventPs.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(1, 2.6f)));
            var col = ventPs.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.8f, .15f), new GradientAlphaKey(0, 1) }); col.color = gr;
            var em = ventPs.emission; em.rateOverTime = 4; ventPs.Play();
        }
        void Puff()
        {
            var m = ventPs.main; ventPs.Emit(new ParticleSystem.EmitParams { startSize = 1.1f, velocity = Vector3.up * 5 }, 1);
            for (int i = 0; i < 26; i++) ventPs.Emit(new ParticleSystem.EmitParams { velocity = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(4f, 7f), UnityEngine.Random.Range(-1f, 1f)), startSize = UnityEngine.Random.Range(.6f, 1.3f) }, 1);
        }
        void BuildNest(Vector3 n)
        {
            var mb = new MeshB();
            for (int i = 0; i < 70; i++)
            {
                float a = U.Hash(i, 1, 9) * Mathf.PI * 2, r = 1.25f + U.Hash(i, 2, 9) * .5f;
                var c = n + new Vector3(Mathf.Cos(a) * r, .12f + U.Hash(i, 3, 9) * .22f, Mathf.Sin(a) * r);
                mb.Box(c, new Vector3(.07f, .07f, .7f + U.Hash(i, 4, 9) * .4f), Quaternion.Euler(U.Hash(i, 5, 9) * 30 - 15, a * Mathf.Rad2Deg + 90 + U.Hash(i, 6, 9) * 40, 0), Pal.Uv(Color.Lerp(U.Hex("#9a7a4a"), U.Hex("#d8c070"), U.Hash(i, 7, 9))));
            }
            mb.Cyl(n + Vector3.up * .05f, 1.35f, .1f, 24, Quaternion.identity, Pal.Uv(U.Hex("#c8a860")));
            mb.Go("pesa", w.Root, Pal.Mat);
            eggs = new Transform[3]; var eggMat = Mats.Lit(Atlas.Tex, Color.white, .35f);
            Vector3[] ep = { new Vector3(-.5f, 0, .35f), new Vector3(.45f, 0, .45f), new Vector3(0, 0, -.25f) };
            for (int i = 0; i < 3; i++)
            {
                var e = new MeshB(); e.Sphere(Vector3.zero, new Vector3(.32f, .42f, .32f), 20, Quaternion.identity, Atlas.Uv(Atlas.T.Egg));
                var go = e.Go("muna", w.Root, eggMat); go.transform.position = n + ep[i] + Vector3.up * .45f; go.transform.rotation = Quaternion.Euler(8, i * 70, 6); eggs[i] = go.transform;
            }
            hollowP = n + new Vector3(.55f, .12f, -.55f);
            var h = new MeshB(); h.Cyl(Vector3.zero, .38f, .04f, 16, Quaternion.identity, Pal.Uv(U.Hex("#7a5a30"))); h.Go("tühi lohk", w.Root, Pal.Mat).transform.position = hollowP;
        }
        void BuildCloud(Vector3 p)
        {
            cloud = new GameObject("väike hall pilv").transform; cloud.SetParent(w.Root, false); cloud.position = p;
            var mb = new MeshB(); var g = Pal.Uv(U.Hex("#7b8089")); var g2 = Pal.Uv(U.Hex("#5e636c"));
            for (int i = 0; i < 9; i++) mb.Box(new Vector3((U.Hash(i, 1, 4) - .5f) * 4, (U.Hash(i, 2, 4) - .5f) * 1, (U.Hash(i, 3, 4) - .5f) * 2.5f), new Vector3(1.6f + U.Hash(i, 4, 4) * 1.6f, 1 + U.Hash(i, 5, 4), 1.4f + U.Hash(i, 6, 4)), Quaternion.identity, i % 3 == 0 ? g2 : g);
            mb.Go("pilv", cloud, Pal.Mat);
        }

        // ---------- režii ----------
        float T0;
        public void Begin() { StartCoroutine(Run()); }
        IEnumerator Wait(float s) { float e = Time.time + s; while (Time.time < e) yield return null; }
        IEnumerator Line(string key, float pad = .3f)
        {
            float d = Sfx.I.Say(key);
            hud.Sub(Caption(key));
            yield return Wait(d + pad);
            hud.Sub("");
        }
        static string Caption(string key)
        {
            if (!key.StartsWith("@")) return key;
            int i = key.IndexOf(':'); string who = key.Substring(1, i - 1), t = key.Substring(i + 1);
            string nm = who == "dinoema" ? "Maru" : who == "kiku" ? "Kiku" : who == "rex" ? "Vanaema Rex" : who == "pisi" ? "Pisi" : who;
            return "<color=#ffe08a>" + nm + ":</color> " + t;
        }
        Vector3 Eye(Critter c, float up = .82f) { return c.Pos + Vector3.up * c.H * up; }
        Vector3 KEye { get { return K.Pos + Vector3.up * 1.9f; } }

        IEnumerator Run()
        {
            T0 = Time.time;
            hud.Bars = true; hud.FadeV = 1; hud.FadeTo = 0; hud.Show(hud.FilmBar);
            env.HourSpeed = 0; env.Hour = env.HourTarget = 7.6f; env.Rain = env.RainTarget = 0;
            Sfx.I.Ambience("amb_valley", .5f); Sfx.I.Music(true);
            Look.I.DofOn = true; Look.I.Aperture = 4f;
            K.gameObject.SetActive(false);
            if (kiku != null) { kiku.gameObject.SetActive(false); }
            var nest = w.Pts["nest"];

            // ===== Stseen 2: Värisenud org =====
            {   // A: üldplaan kõrgelt, laskub
                var a = w.Pts["portal"] + new Vector3(-6, 34, -20); var b = w.Pts["portal"] + new Vector3(4, 9, -6); var tgt = nest + new Vector3(0, -2, -10);
                cam.Shot(t => Vector3.Lerp(a, b, U.EaseInOut(t / 7.5f)), t => Vector3.Lerp(nest, tgt, U.EaseInOut(t / 7.5f)), 45);
                hud.Title("DINOSAURUSTE ORG", "Klotsu seiklus · Unity proov", 0);
                for (float t = 0; t < 1.2f; t += Time.deltaTime) { hud.Title("DINOSAURUSTE ORG", "Klotsu seiklus · Unity proov", U.Smooth(t / 1.2f)); yield return null; }
                yield return Line("Dinosauruste org.", .6f);
                for (float t = 0; t < 1f; t += Time.deltaTime) { hud.Title("DINOSAURUSTE ORG", "Klotsu seiklus · Unity proov", 1 - U.Smooth(t)); yield return null; }
                hud.Title("", "", 0);
                yield return Wait(1.6f);
            }
            {   // B: madalalt mööda kukkunud puid ja kive
                var f = w.Pts["fallen"]; var a = f + new Vector3(-5, .9f, -4.5f); var b = f + new Vector3(3, 1.4f, -5.5f);
                cam.Shot(t => Vector3.Lerp(a, b, U.EaseInOut(t / 5.5f)), t => f + new Vector3(1, .6f, 0), 38);
                cam.Shake = .03f; Sfx.I.Play("rumble", .8f);
                yield return Wait(.6f);
                yield return Line("Öösel värises siin maa.", 1.2f);
                cam.Shake = .015f;
            }
            {   // C: portaal, Klotsu astub välja, aurulõhe puhh!
                var pp = w.Pts["portal"]; var outP = w.Pts["out"];
                K.gameObject.SetActive(true); K.Teleport(pp + portal.forward * -.2f, portal.eulerAngles.y);
                var side = pp + portal.right * 6.5f + portal.forward * 3.5f + Vector3.up * 1.6f;
                cam.Shot(t => side + portal.forward * t * .25f, t => Vector3.Lerp(pp + Vector3.up * 1.6f, K.Pos + Vector3.up * 1.4f, Mathf.Clamp01(t / 1.6f)), 40);
                Sfx.I.Play("portal", .7f);
                var em = portalPs.emission; em.rateOverTime = 120; portalMat.SetColor("_EmissionColor", new Color(2.4f, 1.2f, 5f));
                yield return Wait(.6f);
                K.GoTo(K.Pos + portal.forward * 3.4f, 1.5f);
                yield return Wait(1.6f);
                em.rateOverTime = 40; portalMat.SetColor("_EmissionColor", new Color(1.2f, .6f, 2.6f));
                K.GoTo(w.Pts["vent"] + (K.Pos - w.Pts["vent"]).normalized * 1.3f, 1.4f);
                while (K.Moving) yield return null;
                K.Face(w.Pts["vent"]);
                var close = K.Pos + Quaternion.Euler(0, K.Yaw + 60, 0) * Vector3.forward * 3.6f + Vector3.up * 1.7f;
                cam.Shot(t => close, t => K.Pos + Vector3.up * 1.9f, 36);
                yield return Wait(.7f);
                Puff(); Sfx.I.Play("puhh", 1); K.Wind = 1; K.Act("surprised", 1.1f);
                yield return Wait(1.2f);
                K.Mood(2, 3);
                yield return Line("Puhh! Maa hingab!", .4f);
                K.Wind = 0;
                yield return Wait(.6f);
            }
            hud.FadeTo = 1; yield return Wait(.7f);

            // ===== Stseen 3: Pesa mäe peal =====
            K.Teleport(w.Pts["nestK"], 0); K.Face(nest);
            if (maru != null)
            {
                maru.Teleport(NewDinos ? nest : nest + new Vector3(0, 0, .2f), 180); maru.Idle(NewDinos ? "SitNest" : "Idle");
                kiku.gameObject.SetActive(true); kiku.Teleport(w.Pts["nestKiku"], 120); kiku.Idle();
                kiku.Face(K.Pos); maru.Face(K.Pos);
            }
            hud.FadeTo = 0;
            {   // D: Maru lähedalt, nägu kaamera poole
                var mp = maru != null ? maru.Pos : nest;
                var camP = mp + new Vector3(.6f, 2.0f, -3.2f);
                cam.Shot(t => camP + new Vector3(t * .05f, 0, t * .08f), t => (maru != null ? Eye(maru, .78f) : nest + Vector3.up * 2), 34);
                if (maru != null) { maru.Face(hollowP); }
                yield return Wait(.4f);
                yield return Line("@dinoema:Öösel müristas taevas väike tume pilv.", .2f);
                if (maru != null) { maru.Face(camP); if (!NewDinos) maru.Do("No", .8f); }
                yield return Line("@dinoema:Maa värises ja üks muna veeres alla!", .4f);
            }
            {   // E: pesa lähedalt, Maru katab mune
                var camP = nest + new Vector3(-2.6f, 1.6f, -2.4f);
                cam.Shot(t => camP + new Vector3(t * .12f, -t * .03f, 0), t => nest + new Vector3(.1f, .5f, -.1f), 36);
                if (maru != null && !NewDinos) maru.Do("Duck", .7f, true);
                yield return Wait(.5f);
                yield return Line("@dinoema:Ma ei saa minna. Munad jahtuksid.", .3f);
                yield return Line("Päris dinosaurused hoidsid ka mune soojas.", .3f);
                if (maru != null && !NewDinos) maru.Idle();
            }
            {   // F: Kiku hüppab ja keerutab – saba lööb Klotsu pikali
                if (kiku != null)
                {
                    var kp = K.Pos + (K.Pos - nest).normalized * 0 + Quaternion.Euler(0, K.Yaw - 90, 0) * Vector3.forward * 1.25f;
                    kiku.Teleport(kp, K.Yaw + 30); kiku.Face(K.Pos + Vector3.forward);
                    var mid = (K.Pos + kiku.Pos) / 2;
                    var camP = mid + Quaternion.Euler(0, K.Yaw + 180 + 25, 0) * Vector3.forward * -4.4f + Vector3.up * 1.4f;
                    cam.Shot(t => camP + (mid - camP).normalized * t * .12f, t => mid + Vector3.up * 1.1f, 40);
                    kiku.Do("Jump", 1.1f); Sfx.I.Play("boing", .5f, 1.2f);
                    yield return Wait(.5f);
                    StartCoroutine(Line("@kiku:Mina olen suur vend! Mina kannan ta!", .2f));
                    yield return Wait(.6f);
                    kiku.Do("Jump", 1.2f); yield return Wait(.55f);
                    kiku.SpinV = 620; Sfx.I.Play("boing", .4f, .8f);
                    yield return Wait(.3f);
                    K.Act("fall", 2.4f); Sfx.I.Play("plumps", 1);
                    yield return Wait(1.3f);
                    kiku.Do("Yes", 1);
                    while (Sfx.I.Speaking) yield return null;
                    yield return Wait(1.0f);
                }
            }
            {   // G: Maru ja Klotsu
                if (maru != null && !NewDinos) { maru.GoTo(Vector3.Lerp(maru.Pos, K.Pos, .35f), 1.2f); }
                if (NewDinos) { K.GoTo(Vector3.Lerp(K.Pos, nest, .3f), K.WalkSpeed); }
                var mid = maru != null ? (maru.Pos + K.Pos) / 2 : K.Pos;
                var camP = mid + new Vector3(-4.2f, 1.9f, -1.6f);
                cam.Shot(t => camP + new Vector3(0, 0, t * .1f), t => mid + Vector3.up * 1.5f, 38);
                yield return Wait(.8f);
                if (maru != null) { maru.Face(K.Pos); K.Face(maru.Pos); K.LookAt = maru.transform; }
                yield return Line("@dinoema:Veeremine ehmatas beebit. Muna on nüüd vaikne.", .3f);
                if (maru != null && !NewDinos) maru.Do("Yes", .8f);
                yield return Line("@dinoema:Klotsu, hoia Kikul silm peal.", .2f);
                K.LookAt = null; K.Act("cheer", 1.2f);
                yield return Wait(1.3f);
            }
            {   // H: pesa servalt alla – vagu
                var top = w.Pts["grooveTop"]; var down = w.Pts["groove2"];
                K.Teleport(top + new Vector3(-1.2f, 0, .8f), U.Yaw(down - top)); if (kiku != null) kiku.Teleport(top + new Vector3(1.0f, 0, 1.0f), U.Yaw(down - top));
                var dir = (down - top).normalized; var camA = top - dir * 4.5f + Vector3.up * 3.2f; var camB = top - dir * 2.2f + Vector3.up * 2.6f;
                cam.Shot(t => Vector3.Lerp(camA, camB, U.EaseInOut(t / 5)), t => Vector3.Lerp(down, top + dir * 14, U.EaseInOut(t / 5)) + Vector3.down * 2, 44);
                Look.I.Aperture = 8;
                K.Act("point", 3);
                yield return Wait(.6f);
                yield return Line("Vaata, muna jättis mutta vao.", 1.0f);
                Look.I.Aperture = 4;
            }
            hud.FadeTo = 1; yield return Wait(.8f);

            // ===== Stseen 6: Geisrid =====
            var gA = w.Pts["geyA"]; var g0 = gey[0].P; var g3 = gey[3].P; var gd = (g3 - g0).normalized; var perp = new Vector3(-gd.z, 0, gd.x);
            K.Teleport(gA, U.Yaw(g0 - gA)); if (kiku != null) kiku.Teleport(gA + perp * 1.2f, U.Yaw(g0 - gA));
            K.StopAct();
            hud.FadeTo = 0;
            foreach (var g in gey) g.Idle();
            {   // I: Kiku tormab kohe – pahh!
                var camP = gA + perp * -5.5f - gd * 2 + Vector3.up * 2.4f;
                cam.Shot(t => camP + gd * t * .4f, t => Vector3.Lerp(gA, g0, .6f) + Vector3.up * 1.4f, 44);
                yield return Wait(.5f);
                if (kiku != null)
                {
                    kiku.GoTo(g0 - gd * .3f, 2.0f);
                    while (kiku.Busy) yield return null;
                    gey[0].Erupt(2.2f); Sfx.I.Play("pahh", 1);
                    kiku.Do("HitReact", 1); Wet(kiku);
                    yield return Wait(.5f);
                    yield return Line("@kiku:Pahh! Ma olen märg!", .5f);
                    kiku.GoTo(g0 - gd * 2.4f + perp * 1.2f, 2.2f);
                    K.GoTo(g0 - gd * 2.6f - perp * .4f, 1.6f);
                    while (kiku.Busy || K.Moving) yield return null;
                }
            }
            {   // J: Klotsu näitab – geisrid purskavad kordamööda
                var camP = K.Pos - gd * 3.2f - perp * 3.6f + Vector3.up * 2.2f;
                cam.Shot(t => camP + perp * t * .2f, t => Vector3.Lerp(K.Pos + Vector3.up * 1.6f, (g0 + g3) / 2 + Vector3.up, Mathf.Clamp01((t - 1) / 2.5f)), 42);
                K.Face(g3); K.Act("point", 4);
                yield return Wait(.4f);
                StartCoroutine(Sequence(0));
                yield return Line("Geisrid purskavad kordamööda.", .4f);
                yield return Line("Päris geisrid purskavad ka kindla aja tagant.", .4f);
            }
            {   // K: Kiku hüppab paigal – ootamine on raske; Klotsu loeb
                if (kiku != null)
                {
                    var camP = kiku.Pos + Quaternion.Euler(0, kiku.Yaw, 0) * new Vector3(.8f, 0, 2.6f) + Vector3.up * 1.1f;
                    kiku.Face(camP); cam.Shot(t => camP, t => Eye(kiku, .7f), 34);
                    kiku.Do("Jump", 1.3f, true);
                    yield return Line("@kiku:Ootamine on raske!", .2f);
                    kiku.Idle(); kiku.Face(g3);
                }
                var two = (K.Pos + (kiku != null ? kiku.Pos : K.Pos)) / 2;
                var camK = two - gd * 3.5f + perp * -.6f + Vector3.up * 1.8f;
                cam.Shot(t => camK, t => two + Vector3.up * 1.4f + gd * 2, 40);
                K.Face(g3);
                yield return Line("Ootame koos. Üks, kaks, nüüd!", .1f);
            }
            {   // L: jooksevad vaikse geisri kõrvalt mööda, taga purskab
                var path = new List<Vector3>(); foreach (var g in gey) path.Add(g.P + perp * 1.7f); path.Add(w.Pts["geyEnd"]);
                var pathK = new List<Vector3>(); foreach (var p in path) pathK.Add(p + perp * 1.1f);
                K.GoPath(path, 2.4f);
                if (kiku != null) { StartCoroutine(Follow(kiku, pathK, 2.4f)); }
                var c0 = path[0] + perp * 7 + Vector3.up * 2.2f;
                cam.Shot(t => c0 + gd * Mathf.Min(t * 2.2f, 13), t => K.Pos + Vector3.up * 1.3f, 42);
                Look.I.Aperture = 6;
                for (int i = 0; i < 4; i++)
                {
                    while (Vector3.Distance(K.Pos, gey[i].P) > 1.9f && K.Moving) yield return null;
                    yield return Wait(.45f); gey[i].Erupt(1.6f); Sfx.I.Play("geiser", .55f);
                }
                while (K.Moving) yield return null;
                K.Face(cam.transform.position); K.Act("cheer", 2.4f); if (kiku != null) { kiku.Face(cam.transform.position); kiku.Do("Yes", 1); }
                var endP = K.Pos + perp * 4 + gd * 3 + Vector3.up * 1.6f;
                cam.Shot(t => endP + Vector3.up * t * .9f - gd * t * .6f, t => K.Pos + Vector3.up * 1.3f, 40);
                yield return Line("Läbi! Seekord ei saanud keegi märjaks!", .8f);
            }
            // lõputiiter
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { hud.Title("PROOV VALMIS", "Unity 6 · URP · Dinosauruste org (stseenid 2, 3, 6)", U.Smooth(t / 1.2f)); yield return null; }
            yield return Wait(2.6f);
            hud.FadeTo = 1; Sfx.I.Music(false);
            yield return Wait(1.4f);
            hud.Title("", "", 0); hud.Bars = false; hud.Sub(""); Look.I.DofOn = false;
            Done = true; if (OnDone != null) OnDone();
        }

        IEnumerator Follow(Critter c, List<Vector3> pts, float s)
        {
            foreach (var p in pts) { bool done = false; c.GoTo(p, s, () => done = true); while (!done) yield return null; }
            c.Face(CamRig.I.transform.position);
        }
        IEnumerator Sequence(int start)
        {
            for (int i = start; i < gey.Count; i++) { gey[i].Erupt(1.3f); Sfx.I.Play("geiser", .45f, 1 + i * .05f); yield return Wait(1.25f); }
        }
        void Wet(Critter c)
        {
            foreach (var r in c.GetComponentsInChildren<Renderer>()) foreach (var m in r.materials) { m.SetColor("_BaseColor", m.GetColor("_BaseColor") * .78f); m.SetFloat("_Smoothness", .75f); }
            var g = new GameObject("tilgad"); g.transform.SetParent(c.transform, false); g.transform.localPosition = Vector3.up * c.H * .8f;
            var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            g.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.ParticleAlpha(new Color(.7f, .85f, 1f, .8f));
            var m2 = ps.main; m2.startLifetime = .7f; m2.startSpeed = .2f; m2.startSize = .06f; m2.gravityModifier = 1.2f; m2.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = c.H * .35f;
            var em = ps.emission; em.rateOverTime = 26; ps.Play();
        }

        void Update()
        {
            if (cloud != null) { cloud.position += new Vector3(Mathf.Sin(Time.time * .2f) * .2f, Mathf.Sin(Time.time * .7f) * .1f, 0) * Time.deltaTime; }
        }
    }

    /// geiser: kivisõõr, auruke puhkusel, purskel veesammas + aur
    public class Geyser : MonoBehaviour
    {
        public Vector3 P; ParticleSystem col, steam; float erupt;
        public static Geyser Make(World w, Vector3 p, int i)
        {
            var go = new GameObject("geiser" + i); go.transform.SetParent(w.Root, false); go.transform.position = p;
            var g = go.AddComponent<Geyser>(); g.P = p;
            for (int k = 0; k < 7; k++) { float a = k / 7f * Mathf.PI * 2; w.Rock(p + new Vector3(Mathf.Cos(a) * .7f, 0, Mathf.Sin(a) * .7f), .32f, 500 + i * 10 + k, U.Hex("#8a8f94")); }
            var pool = new MeshB(); pool.Cyl(Vector3.up * .04f, .55f, .06f, 18, Quaternion.identity, Pal.Uv(U.Hex("#4aa3c8"))); pool.Go("lomp", go.transform, Mats.Lit(Pal.Tex, Color.white, .9f)).transform.localPosition = Vector3.zero;
            g.col = g.Ps("sammas", new Color(.85f, .93f, 1f, .75f), false);
            { var m = g.col.main; m.startLifetime = new ParticleSystem.MinMaxCurve(.9f, 1.4f); m.startSpeed = new ParticleSystem.MinMaxCurve(8, 11); m.startSize = new ParticleSystem.MinMaxCurve(.25f, .55f); m.gravityModifier = 1.1f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 800;
              var sh = g.col.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6; sh.radius = .25f; sh.rotation = new Vector3(-90, 0, 0);
              var r = g.col.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .06f; }
            g.steam = g.Ps("aur", new Color(1, 1, 1, .35f), false);
            { var m = g.steam.main; m.startLifetime = new ParticleSystem.MinMaxCurve(2, 3.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 1.2f); m.startSize = new ParticleSystem.MinMaxCurve(.5f, 1.1f); m.simulationSpace = ParticleSystemSimulationSpace.World;
              var sh = g.steam.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 15; sh.radius = .3f; sh.rotation = new Vector3(-90, 0, 0);
              var sz = g.steam.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(1, 3f)));
              var c = g.steam.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(0, 1) }); c.color = gr; }
            g.Idle(); return g;
        }
        ParticleSystem Ps(string n, Color c, bool add)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * .1f;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = add ? Mats.ParticleAdd(c) : Mats.ParticleAlpha(c);
            var em = ps.emission; em.rateOverTime = 0; ps.Play(); return ps;
        }
        public void Idle() { erupt = 0; }
        public void Erupt(float s) { erupt = s; }
        void Update()
        {
            erupt -= Time.deltaTime;
            var e1 = col.emission; e1.rateOverTime = erupt > 0 ? 260 : 0;
            var e2 = steam.emission; e2.rateOverTime = erupt > 0 ? 14 : 2.5f;
        }
    }
}
