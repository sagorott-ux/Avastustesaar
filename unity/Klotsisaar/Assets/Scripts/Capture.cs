// Video salvestus (ainult CI-s, Linuxi mängija xvfb all): virtuaalne kell Time.captureFramerate → iga kaader JPG-ks,
// helid logina (Sfx.Log) + protseduursed helid WAV-ina → tools/unity/mux.py paneb kokku mp4.
// Argumendid: -kapture <kaust> -kfps 30 -kseq film|demo|pildid|kodu2|kodu2tee|treppid|trepiaed|alus|alusvana|klotsid -kq 0..2 (kodu2tee = kontrollrobot: pildid/tee_*.jpg, tee.tsv, VIGA-read)
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Klotsi
{
    public class Capture : MonoBehaviour
    {
        string dir, seq = "film"; int fps = 30, q = 2, frame; bool on;

        public static Capture FromArgs()
        {
            var a = Environment.GetCommandLineArgs(); string d = null, s = "film"; int f = 30, q = 2;
            for (int i = 0; i < a.Length - 1; i++)
            {
                if (a[i] == "-kapture") d = a[i + 1];
                if (a[i] == "-kseq") s = a[i + 1];
                if (a[i] == "-kfps") int.TryParse(a[i + 1], out f);
                if (a[i] == "-kq") int.TryParse(a[i + 1], out q);
            }
            if (d == null) return null;
            Mute(); // Ott 20.11: arvutis robot ilma helita (hääled, linnud, kosk, muusika)
            var c = new GameObject("Salvestus").AddComponent<Capture>(); c.dir = d; sDir = d; c.seq = s; c.fps = f; c.q = q; return c;
        }

        /// heli täiesti välja (robot ja -vaikne); telefoni mängus ei kutsuta
        public static void Mute() { AudioListener.volume = 0; AudioListener.pause = true; }
        /// ilu 45b: robot töötab (-kapture) → laadimisel ka mõõtmised (trepi laius), mida telefonis ei tehta
        /// ilu 46b: robotijada nimi (-kseq), muidu null; küpsetav jada (taimed, labikaik) ei loe Resources'i pakki, vaid arvutab kõik uuesti
        public static string Seq() { var a = Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-kseq" && Robot()) return a[i + 1]; return null; }
        public static bool Robot() { foreach (var x in Environment.GetCommandLineArgs()) if (x == "-kapture") return true; return false; }
        public static bool Vaikne() { foreach (var x in Environment.GetCommandLineArgs()) if (x == "-vaikne" || x == "-kapture") return true; return false; }
        public void Begin(App app) { StartCoroutine(Run(app)); }

        IEnumerator Run(App app)
        {
            Mute();
            Directory.CreateDirectory(Path.Combine(dir, "f"));
            Look.I.SetQuality(q);
            Time.captureFramerate = fps;
            yield return null;
            Mute(); Sfx.Logging = true; Sfx.Log.Clear();
            { var es = FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>(); if (es != null) es.enabled = false; } // ilu 44e: robot – hiireklõps aknas ei vaheta maailma (T9 ajal laadis keegi menüüst saar2)
            if (seq == "pildid") { yield return Stills(app); Finish(); yield break; }
            if (seq == "saar2") { yield return Stills2(app); Finish(); yield break; }
            if (seq == "kodu2") { yield return Stills3(app); Finish(); yield break; }
            if (seq == "kodu2tee") { yield return Tee(app); Finish(); yield break; }
            if (seq == "treppid") { yield return Treppid(app); Finish(); yield break; }
            if (seq == "trepiaed") { yield return TrepiAedPildid(app); Finish(); yield break; }
            if (seq == "labikaik") { yield return LabikaikPildid(app); Finish(); yield break; }
            if (seq == "trepiotsad") { yield return TrepiOtsadPildid(app); Finish(); yield break; }
            if (seq == "trepilahendaja") { yield return TrepiLahendaja(app); Finish(); yield break; }
            if (seq == "trepikesk") { yield return TrepiKesk(app); Finish(); yield break; }
            if (seq == "alus" || seq == "alusvana") { yield return AlusMoot(app, seq == "alusvana"); Finish(); yield break; }
            if (seq == "loheviil") { yield return LoheViilRobot(app); Finish(); yield break; }
            if (seq == "lohemoot") { yield return LoheMoot(app); Finish(); yield break; }
            if (seq == "lohenaidis") { yield return LoheNaidis(app); Finish(); yield break; }
            if (seq == "lohekond") { yield return LoheKond(app); Finish(); yield break; }
            if (seq == "kureskaik") { yield return KuresKaik(app); Finish(); yield break; }
            if (seq == "kuresvirv") { yield return KuresVirv(app); Finish(); yield break; }
            if (seq == "kureslugu" || seq == "kurespalved" || seq == "kureslinn" || seq == "kuresvaba" || seq == "kuressaladus" || seq == "kuresretked" || seq == "kurespaev" || seq == "kuresleiud" || seq == "kuresseiklus" || seq == "kuresoskus" || seq == "kuresjatku" || seq == "kuresjatku2" || seq == "kuresjatku3" || seq == "kuresseiklus2" || seq == "kuresseiklus3" || seq == "kuresilu" || seq == "kuresilutalv" || seq == "kuressoit" || seq == "kuresoo" || seq == "kureshooaeg" || seq == "kuresmeri" || seq == "kuresrahvas" || seq == "kurespuhad") { yield return KuresLuguRobot(app); Finish(); yield break; }
            if (seq == "saar3moot") { yield return AlusMoot(app, false, true); Finish(); yield break; }
            if (seq == "kures") { yield return KuresPildid(app); Finish(); yield break; }
            if (seq == "saar3") { yield return Saar3Robot(app); Finish(); yield break; }
            if (seq == "klotsid") { yield return KlotsidPildid(app); Finish(); yield break; }
            if (seq == "taimed") { yield return TaimedPildid(app); Finish(); yield break; }
            IEnumerator body; DinoFilm film = null;
            if (seq == "demo") body = app.Demo();
            else { film = app.Valley(); Hud.I.Show(); body = WaitFilm(film); }
            yield return null; // maailm valmis enne esimest kaadrit
            Sfx.LogT0 = Time.time; frame = 0; on = true;
            StartCoroutine(Grab());
            if (film != null) film.Begin();
            yield return body;
            yield return new WaitForSeconds(.3f);
            on = false; yield return null;
            Finish();
        }
        IEnumerator WaitFilm(DinoFilm f) { while (!f.Done) yield return null; }

        // kvaliteedirobot (filmilõime reeglid.json): iga 0,5 s tegelaste ja kaamera asukoht → probe.tsv → tools/unity/kontroll.py
        readonly System.Text.StringBuilder probe = new System.Text.StringBuilder();
        float probeT = -1;
        static string F3(Vector3 v) { var c = System.Globalization.CultureInfo.InvariantCulture; return v.x.ToString("F3", c) + "," + v.y.ToString("F3", c) + "," + v.z.ToString("F3", c); }
        void Probe()
        {
            float t = Time.time - Sfx.LogT0; if (t < probeT + .5f) return; probeT = t;
            var w = World.Cur; var cam = CamRig.I.transform.position; var sb = probe;
            sb.Append(t.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append("\tcam=").Append(F3(cam));
            if (w != null) sb.Append("\tmaa=").Append(w.GroundY(cam).ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
            foreach (var k in FindObjectsByType<Klotsu>(FindObjectsSortMode.None)) if (k.isActiveAndEnabled) sb.Append("\tKlotsu=").Append(F3(k.Pos));
            foreach (var c in FindObjectsByType<Critter>(FindObjectsSortMode.None)) if (c.isActiveAndEnabled) sb.Append("\t").Append(c.name).Append("=").Append(F3(c.Pos));
            sb.Append('\n');
        }
        void WriteProbe()
        {
            var w = World.Cur; var sb = new System.Text.StringBuilder();
            if (w != null)
            {
                sb.Append("#maailm\t").Append(F3(w.V.Origin)).Append("\t").Append((w.N * Vol.S).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
                foreach (var kv in w.Pts) sb.Append("#punkt\t").Append(kv.Key).Append("\t").Append(F3(kv.Value)).Append('\n');
                foreach (var r in w.Rocks) sb.Append("#kivi\t").Append(F3(r)).Append("\t").Append(r.w.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            }
            File.WriteAllText(Path.Combine(dir, "probe.tsv"), sb.ToString() + probe.ToString());
        }

        IEnumerator Grab()
        {
            var eof = new WaitForEndOfFrame();
            while (on)
            {
                yield return eof;
                Probe();
                var t = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, "f", frame.ToString("D5") + ".jpg"), t.EncodeToJPG(90));
                Destroy(t); frame++;
                if (frame % 150 == 0) Debug.Log("[K] kaader " + frame + " (" + (frame / (float)fps).ToString("F1") + " s)");
            }
        }

        // pildid: saar eri aegadel + liigutused + org (võrdluseks praeguse mänguga)
        IEnumerator Stills(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid"));
            app.Busy = true; app.Island(); Hud.I.Show();
            var cam = CamRig.I; var env = Env.I;
            var K = FindAnyObjectByType<Klotsu>();
            string[] times = { "hommik", "päev", "õhtu", "öö" };
            foreach (var tm in times)
            {
                env.Preset(tm, true); yield return Settle(30);
                cam.Shot(t => K.Pos + new Vector3(-14, 11, -16), t => K.Pos + new Vector3(-6, 0, 6), 46); yield return Settle(20);
                yield return ShotEof("saar_" + tm);
            }
            env.Preset("päev", true);
            // Klotsu portree (võrdluseks tools/play Klotsuga)
            K.Teleport(K.Pos, 180); cam.Shot(t => K.Pos + new Vector3(0, 1.5f, -3.6f), t => K.Pos + Vector3.up * 1.2f, 36); Look.I.DofOn = true;
            yield return Settle(30); yield return ShotEof("klotsu_ees");
            cam.Shot(t => K.Pos + new Vector3(2.6f, 1.6f, -2.6f), t => K.Pos + Vector3.up * 1.2f, 36); yield return Settle(10); yield return ShotEof("klotsu_nurk");
            foreach (var a in new[] { "wave", "dance", "cheer", "sit", "stomp", "point" })
            {
                K.Act(a, a == "sit" ? 0 : 3, null, a == "sit"); yield return Settle(a == "dance" ? 40 : 25); yield return ShotEof("liigutus_" + a); K.StopAct(); yield return Settle(15);
            }
            K.Act("wave", 0); K.StopAct();
            K.SetInput(new Vector2(0, .6f), false); cam.Shot(t => K.Pos + Quaternion.Euler(0, K.Yaw + 80, 0) * Vector3.forward * 4 + Vector3.up * 1.3f, t => K.Pos + Vector3.up * 1.1f, 38);
            yield return Settle(40); yield return ShotEof("kond"); K.SetInput(new Vector2(0, 1), true); yield return Settle(40); yield return ShotEof("jooks"); K.SetInput(Vector2.zero, false);
            Look.I.DofOn = false;
            // org
            var f = app.Valley(); var w = FindAnyObjectByType<Klotsu>();
            Env.I.Preset("hommik", true); yield return Settle(30);
            var n = f.transform.parent; // maailm
            cam.Shot(t => new Vector3(-20, 30, -45), t => new Vector3(0, 6, 15), 50); yield return Settle(20); yield return ShotEof("org_ylevalt");
            for (int qq = 0; qq < 3; qq++) { Look.I.SetQuality(qq); yield return Settle(10); yield return ShotEof("org_kvaliteet" + qq); }
            Look.I.SetQuality(q);
        }
        // uus sujuv saar: ülevaade, kõrgemalt, Klotsu lähedalt, rand, õhtu
        IEnumerator Stills2(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid"));
            app.Busy = true; var s2 = app.Island2(); Hud.I.Show(); var cam = CamRig.I; var env = Env.I; var K = FindAnyObjectByType<Klotsu>(); var M = s2.M;
            float k = M.Size / 160f; System.Func<string, Vector3> P = n => M.Pts.ContainsKey(n) ? M.Pts[n] : M.At(0, 0);
            env.Preset("päev", true); yield return Settle(30);
            cam.Shot(t => new Vector3(-70, 55, -95) * k, t => new Vector3(0, 6 * k, 0), 45); yield return Settle(20); yield return ShotEof("saar2_ylevalt");
            cam.Shot(t => new Vector3(60, 22, -60) * k, t => P("kyngas"), 50); yield return Settle(20); yield return ShotEof("saar2_kyngas");
            cam.Shot(t => K.Pos + new Vector3(-6, 3.2f, -8), t => K.Pos + Vector3.up * 1.2f, 42); yield return Settle(20); yield return ShotEof("saar2_klotsu");
            // disainipaki kohad (kui on): küla, sild + kosk, tuletorn, sadam
            foreach (var n in new[] { "Küla", "Kosk", "Tuletorn", "Sadam", "Vanapuu" })
            {
                if (!M.Pts.ContainsKey(n)) continue; var c = M.Pts[n];
                cam.Shot(t => c + new Vector3(-14, 9, -18), t => c + Vector3.up * 2, 48); yield return Settle(20); yield return ShotEof("saar2_" + U.Slug(n));
            }
            K.Teleport(P("rand"), 0); yield return Settle(5);
            cam.Shot(t => K.Pos + new Vector3(4, 2.4f, -7), t => K.Pos + new Vector3(0, 1.2f, 6), 50); yield return Settle(20); yield return ShotEof("saar2_rand");
            K.Teleport(P("spawn"), 20); K.SetInput(new Vector2(0, .7f), false);
            cam.Shot(t => K.Pos + Quaternion.Euler(0, K.Yaw + 120, 0) * Vector3.forward * 6 + Vector3.up * 2.2f, t => K.Pos + Vector3.up * 1.1f, 45); yield return Settle(60); yield return ShotEof("saar2_kond"); K.SetInput(Vector2.zero, false);
            env.Preset("õhtu", true); yield return Settle(30);
            cam.Shot(t => new Vector3(-60, 30, -70) * k, t => new Vector3(0, 6 * k, 0), 45); yield return Settle(20); yield return ShotEof("saar2_ohtu");
        }
        // Kodusaar 2 (taevasaar): kaugelt, turg, linnamägi, kosk, Klotsu kõnnib, õhtu, madal kvaliteet
        IEnumerator Stills3(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid"));
            app.Busy = true; var k = app.Home2(); Hud.I.Show(); var cam = CamRig.I; var env = Env.I; var K = FindAnyObjectByType<Klotsu>();
            if (k == null || !k.Ok) { Debug.LogError("[K] kodu2 ei laadinud"); yield break; }
            var turg = k.M.Pts["turg"]; var loss = k.M.Pts["loss"];
            env.Preset("kuldne", true); yield return Settle(8); yield return new WaitForSecondsRealtime(3); // ilu 26: esimese kaadri FPS kõikus (25–42) – laadimise järelkoormus
            // proovikoht täisiluga (Gemini-pildi vaade): turg ees, linnamägi taga. Kaader on kohe paigas, oodatakse ainult rohulahtreid (4 kaadris) → llvmpipe kiirem
            cam.Shot(t => turg + (Env.Hide("gemkoht") ? new Vector3(10, 24, 48) : new Vector3(13, 30, 63)), t => turg + new Vector3(-4, GemK ? 32f : 10, -45), Env.Hide("gemkoht") ? 52 : GemK ? 70 : 57); /* ilu 56x: lossi tipp lõikus ülaservast – 56u kõrgem vaade lõikas putkad → kaamera 16 m tahapoole ja 6 m üles, vaade 57° */ yield return Settle(18); yield return ShotF("kodu2_gemini"); Kaadris("gemini_roheline_v", .03f, .25f, .84f, .98f); Kaadris("gemini_roheline_p", .8f, .97f, .82f, .98f);
            cam.Shot(t => turg + new Vector3(-26, 9, 22), t => turg + new Vector3(0, 3, -10), 55); yield return Settle(18); yield return ShotF("kodu2_turg_lahedal");
            cam.Shot(t => turg + new Vector3(4, 6, 8), t => loss + Vector3.up * 5, 52); yield return Settle(18); yield return ShotF("kodu2_linnamagi");
            if (k.LossiTee != null && !Env.Hide("lossitorn"))
            {   // ilu 56w (O-247): lossi keerdtrepp aiast ja uks kindluse esiselt
                cam.Shot(t => new Vector3(.5f, 125f, -9f), t => new Vector3(-10.5f, 128.5f, -22f), 55); yield return Settle(18); yield return ShotF("kodu2_lossitorn");
                cam.Shot(t => new Vector3(-16.5f, 141f, -13f), t => new Vector3(-10.5f, 132f, -22.5f), 55); yield return Settle(18); yield return ShotF("kodu2_lossitorn_ylalt");
                var ue = k.LossiEes; var un = (k.LossiEes - k.LossiUks).normalized;
                cam.Shot(t => ue + un * 3.2f + Vector3.up * 1.6f + new Vector3(-un.z, 0, un.x) * 1.5f, t => k.LossiUks + Vector3.up * 1.7f, 55); yield return Settle(18); yield return ShotF("kodu2_lossiuks"); Kaadris("lossiuks_vasak", 0f, .42f, .15f, .9f); yield return LattOtsi(k, "lossiuks_plaat", new[] { new Vector2(.106f, .722f), new Vector2(.09f, .66f), new Vector2(.012f, .68f) }); // ilu 56y: hõljuv hall plaat ukse vasakul – kelle oma
                if (!Env.Hide("lossitee"))
                {   // ilu 56y: kõnnitee torni väljapääsust ukseni (torni platvormilt ja kalju poolt)
                    cam.Shot(t => new Vector3(-10.2f, 140.4f, -21.4f), t => new Vector3(-2.5f, 138.9f, -22.7f), 55); yield return Settle(18); yield return ShotF("kodu2_lossitee"); yield return LattOtsi(k, "lossitee_taevas", new[] { new Vector2(.088f, .708f), new Vector2(.125f, .61f) }, 400f);
                    cam.Shot(t => new Vector3(2.5f, 143f, -13.5f), t => new Vector3(-5.5f, 138.4f, -22.8f), 55); yield return Settle(18); yield return ShotF("kodu2_lossitee_kylg"); yield return LattOtsi(k, "lossitee_kaar", new[] { new Vector2(.653f, .861f), new Vector2(.63f, .847f), new Vector2(.677f, .847f) }, 400f);
                }
            }
            {   // ilu 57h: T1 trepi ülaosa „pulk“ (lääs tee_0472: õhuke diagonaalne laud trepi astmel, x 590–620 y 110–210, ülal teine x 640–700 y 0–50) – kelle oma
                cam.Shot(t => new Vector3(-26.067f, 115.859f, -24.979f), t => new Vector3(-25.621f, 109.62f, -27.476f), 50); yield return Settle(18); yield return ShotF("kodu2_t1_ylaosa");
                yield return LattOtsi(k, "t1_ylaosa", new[] { new Vector2(.465f, .847f), new Vector2(.471f, .8f), new Vector2(.477f, .754f), new Vector2(.484f, .708f), new Vector2(.52f, .965f), new Vector2(.535f, .955f) }, 20f);
            }
            {   // ilu 57l: T18 terrassi hele latt (57k tee_0219: muur4 kaljukesta üleulatuv rida) – lipp kaljunihe peab selle ära viima
                cam.Shot(t => new Vector3(-41.66f, 78.04f, -26.16f), t => new Vector3(-40.825f, 68.24f, -24.355f), 51.9f); yield return Settle(18); yield return ShotF("kodu2_t18_latt");
                yield return LattOtsi(k, "t18_latt", new[] { new Vector2(.344f, .979f), new Vector2(.352f, .9375f), new Vector2(.36f, .903f), new Vector2(.368f, .861f), new Vector2(.377f, .826f) }, 20f);
            }
            {   // ilu 57z: T15 varras (muur3) ja T23 tala (linn199 marmor_62) – roboti „alt“ kaadrid 57x (1280×720, punktid ülalt → vaateava alt)
                System.Func<Vector3, float, float, Vector3> fw = (c0, px, yw) => c0 + new Vector3(Mathf.Sin(yw * Mathf.Deg2Rad) * Mathf.Cos(px * Mathf.Deg2Rad), -Mathf.Sin(px * Mathf.Deg2Rad), Mathf.Cos(yw * Mathf.Deg2Rad) * Mathf.Cos(px * Mathf.Deg2Rad)) * 10f;
                System.Func<int[], Vector2[]> vpx = a => { var r = new Vector2[a.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(a[2 * i] / 1280f, 1f - a[2 * i + 1] / 720f); return r; };
                var c15 = new Vector3(-20.461f, 60.6f, 18.681f); cam.Shot(t => c15, t => fw(c15, 1.51f, 279.89f), 60); yield return Settle(18); yield return ShotF("kodu2_t15_varras");
                yield return LattOtsi(k, "t15_varras", vpx(new[] { 515, 40, 530, 180, 550, 330, 570, 480, 585, 620 }), 20f);
                var c23 = new Vector3(8.529f, 89.964f, -57.715f); cam.Shot(t => c23, t => fw(c23, 9.37f, 83.29f), 60); yield return Settle(18); yield return ShotF("kodu2_t23_tala");
                // ilu 57zb: punktid roboti 1920×1009 kaadrist: varras p0–p2, tala p3–p5, rippuvad aknad A p6, B p7, C p8, D p9, luuk p10
                System.Func<int[], Vector2[]> vpb = q => { var r = new Vector2[q.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(q[2 * i] / 1920f, 1f - q[2 * i + 1] / 1009f); return r; };
                yield return LattOtsi(k, "t23_tala", vpb(new[] { 640, 190, 745, 390, 850, 590, 1150, 465, 1500, 470, 1850, 480, 630, 760, 1145, 830, 540, 70, 1210, 90, 560, 255 }), 40f);
            }
            cam.Shot(t => new Vector3(-270, 260, 270), t => new Vector3(0, -55, 0), 50); yield return Settle(6); yield return ShotF("kodu2_kaugelt");
            cam.Shot(t => new Vector3(0, 390, 390), t => new Vector3(0, -10, 0), 50); yield return Settle(6); yield return ShotF("kodu2_gemini_kaugvaade"); // Gemini-pildi nurk: eest ülalt, sadam all, linnamägi keskel // kõrgemalt ja lähemalt nagu Gemini-pilt
            cam.Shot(t => K.Pos + new Vector3(-5, 2.6f, 7), t => K.Pos + Vector3.up * 1.1f, 45); yield return Settle(18); yield return ShotF("kodu2_klotsu");
            {   // ilu 38: kaljutrepp külje pealt kõrgemalt – kõik astmed 20,6 → 18,7 nähtavad (kivipiire ei varja)
                Vector3 c = new Vector3(-3.05f, 19.6f, 120.8f), su = new Vector3(.9489f, 0, -.3156f), sv = new Vector3(.3175f, 0, .9483f);
                cam.Shot(t => c + su * 8.5f - sv * 1.5f + Vector3.up * 8.5f, t => c + sv * .8f + Vector3.down * .4f, 50); yield return Settle(18); yield return ShotF("kodu2_kaljutrepp"); Kaadris("kaljutrepp_roheline", .47f, .62f, .66f, .9f);
            }
            foreach (var p in k.FxPoints())
            {
                cam.Shot(t => p + new Vector3(-26, 12, 22), t => p, 50); yield return Settle(18); yield return ShotF("kodu2_kosk0");
                cam.Shot(t => p + new Vector3(-52, 22, 44), t => p + Vector3.down * 4, 55); yield return Settle(18); yield return ShotF("kodu2_kosk0_kesk"); break; // ilu 16: 2× kaugemalt, kogu kosk + kalju
            }
            if (k.M.Pts.TryGetValue("kyla", out var ky))
            {   // ilu 21: küla õued – keskelt 12 m kõrguselt 30° alla, siis ~60 m kauguselt
                cam.Shot(t => ky + new Vector3(-17, 12, 10.5f), t => ky, 55); yield return Settle(18); yield return ShotF("kodu2_kyla_lahedal");
                cam.Shot(t => ky + new Vector3(-46, 30, 28), t => ky, 50); yield return Settle(18); yield return ShotF("kodu2_kyla_kaugelt");
            }
            if (k.TallTops.Count > 0)
            {   // ilu 16: servakose ülaosa saare servalt ~15 m kauguselt (pihustus, vahukatkestused)
                var tp = k.TallTops[0]; var od = new Vector3(tp.x, 0, tp.z).normalized; var sd = Vector3.Cross(Vector3.up, od);
                cam.Shot(t => tp - od * 9 + sd * 11 + Vector3.up * 5, t => tp + od * 3 + Vector3.down * 8, 55); yield return Settle(18); yield return ShotF("kodu2_servakosk");
            }
            Look.I.SetQuality(0); yield return Settle(4);
            // silt (FPS · MADAL) uueneb 0,5 s järel – kiirel GPU-l oli pildil veel KÕRGE
            cam.Shot(t => turg + (Env.Hide("gemkoht") ? new Vector3(10, 24, 48) : new Vector3(13, 30, 63)), t => turg + new Vector3(-4, GemK ? 32f : 10, -45), Env.Hide("gemkoht") ? 52 : GemK ? 70 : 57); /* ilu 56x: lossi tipp lõikus ülaservast – 56u kõrgem vaade lõikas putkad → kaamera 16 m tahapoole ja 6 m üles, vaade 57° */ yield return Settle(45); yield return ShotF("kodu2_gemini_madal");
            Look.I.SetQuality(q);
            Debug.Log("[K] kodu2 laadimine " + Kodu2.LoadSeconds + " s");
        }
        // ---------- kontrollrobot kodu2tee (O-238): Klotsu kõnnib ja jookseb raja, iga 0,5 s kaader + mõõdud, VIGA-read ----------
        // turg → linnamäe jalam → trepp/terrassid üles → tagasi turule → külatee (silmade vaates) → kallas → trepp alla lõunakülla.
        // Kitsas koht (sein ≤ 1,5 m) → kaadrid mõlemas vaates. Profiil: kõnd ja jooks küljelt (8 kaadrit kumbki).
        readonly System.Text.StringBuilder tee = new System.Text.StringBuilder(); int teeN, viga, ummikN; bool ummik; float lastTight = -99; bool teeOn; string teeKoht = "";
        static string F2(float v) { return v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture); }
        IEnumerator Tee(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid"));
            app.Busy = true; var k = app.Home2(); var cam = CamRig.I; var K = FindAnyObjectByType<Klotsu>();
            if (k == null || !k.Ok || K == null) { Debug.LogError("[K] kodu2 ei laadinud"); yield break; }
            Hud.I.Show(Hud.I.Play); Env.I.Preset("kuldne", true); yield return Settle(10);
            tee.Append("t\tkoht\tvaade\tklotsu\tkõrgus_maast\ttald\tkaamera\tkaam_maast\tsein\tvedru\trohi\tfps\tmärkus\n");
            Sfx.LogT0 = Time.time;
            // 1 profiil: lage tasane koht (10 m sirget, 5 m küljel vaba), kaamera 4,5 m küljelt, kogu keha kaadris, Beriti eemal
            var sp = K.Pos; Vector3 pp = sp, flat = Vector3.forward, side = Vector3.right; float bestS = -1;
            for (float r = 0; r <= 48 && bestS < 9.5f; r += 4)
                for (int ai = 0; ai < (r == 0 ? 1 : 12); ai++)
                {
                    var c = sp + Quaternion.Euler(0, ai * 30, 0) * Vector3.forward * r; c.y = k.Ground(new Vector3(c.x, sp.y + 6, c.z)); if (!k.Walk(c)) continue;
                    for (int a = 0; a < 8; a++)
                    {
                        var d = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward; float L = 0;
                        for (float s = .5f; s <= 10; s += .5f) { var q = c + d * s; q.y = k.Ground(new Vector3(q.x, c.y + .4f, q.z)); if (!k.Walk(q) || Mathf.Abs(q.y - c.y) > .35f) break; L = s; }
                        if (L < 8) continue;
                        for (int sg = -1; sg <= 1; sg += 2)
                        {
                            var sd = Quaternion.Euler(0, 90 * sg, 0) * d; bool clear = true;
                            for (float s = 0; s <= L && clear; s += 2) clear = !Physics.Raycast(c + d * s + Vector3.up * 1, sd, 5.5f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) && !k.InTree(c + d * s + sd * 4.5f + Vector3.up);
                            float sc = L + (clear ? 10 : 0) - r * .05f;
                            if (clear && sc > bestS) { bestS = sc; pp = c; flat = d; side = sd; }
                        }
                    }
                }
            Debug.Log("[K] tee: profiilikoht " + F3(pp) + (bestS < 0 ? " (lagedat kohta ei leitud)" : ""));
            var ber = FindAnyObjectByType<Beriti>(); if (ber != null) ber.gameObject.SetActive(false);
            for (int r = 0; r < 2; r++)
            {
                bool run = r == 1; K.Teleport(pp, U.Yaw(flat)); yield return Settle(5);
                K.GoTo(pp + flat * 10, run ? K.RunSpeed : K.WalkSpeed);
                var sv = side;
                cam.Shot(t => K.Pos + sv * 4.6f + Vector3.up * 1.0f, t => K.Pos + Vector3.up * .95f, 40);
                yield return new WaitForSeconds(run ? .5f : .8f);
                for (int i = 0; i < 8; i++)
                {
                    yield return ShotEof("profiil_" + (run ? "jooks" : "kond") + "_" + i);
                    Debug.Log("[K] tee profiil " + (run ? "jooks" : "kond") + " " + i + ": tald " + F2(K.FootGap()) + " m, kiirus " + F2(K.Speed));
                    yield return new WaitForSeconds(run ? .06f : .09f);
                }
            }
            if (ber != null) { ber.gameObject.SetActive(true); ber.transform.position = sp + new Vector3(-1.6f, 0, 1); }
            K.Teleport(sp, 180); cam.Follow(K.transform); cam.SetView(0); yield return Settle(10);
            teeOn = true; StartCoroutine(TeeLog(k, K));
            var B = new Vector3(-10, 21, 64);
            teeKoht = "turg→linnamäe jalam"; yield return WalkTo(k, K, B, false, 40);
            yield return LinnaAhel(k, K); // ilu 38: jalam → loss ühe jalutuskäiguna (trepp → sild → terrass → järgmine trepp), ilma teleportita
            if (ummik) { teeKoht = "ummik T16 (paigutus): müüri äär (vana koht)"; yield return Wander(k, K, 14); ummik = false; } // ilu 41b: T16 terrassi ummik loetakse eraldi
            teeKoht = "müüri äär (terrass 43)"; K.Teleport(new Vector3(-22.6f, 43f, 31.4f), 300); cam.SetView(0); yield return Settle(5); yield return Wander(k, K, 14); // ilu 41b: muur2 ääres T12 alumise astme juures
            teeKoht = "tagasi turule"; K.Teleport(sp, 0); cam.SetView(0); yield return Settle(5);
            cam.SetView(1); teeKoht = "külatee (silmad)";
            foreach (var p in new[] { new Vector3(-14, 19, 104), new Vector3(-40, 19, 100), new Vector3(-68, 20, 92) }) yield return WalkTo(k, K, p, false, 35);
            cam.SetView(0); teeKoht = "külatee (tagant, jooks)"; yield return WalkTo(k, K, new Vector3(-76, 20, 91), true, 20);
            teeKoht = "kallas"; var edge = Edge(k, K.Pos, 18);
            if (edge.HasValue) yield return WalkTo(k, K, edge.Value, false, 30); else Note(K, "kallast ei leitud 18 m raadiuses");
            yield return Wander(k, K, 8);
            // lõunakülla kaljutrepist (pakk mlk8oh 20e17d0: 22 m trepp turult alla, ülal (−3,3; 20,5; 120), all ≈ (3; 2,5; 140))
            teeKoht = "kaljutrepp alla lõunakülla"; K.Teleport(sp, 0); yield return Settle(5);
            foreach (var p in new[] { new Vector3(-10, 20, 112), new Vector3(-4, 20, 116), new Vector3(-4, 20, 119.5f), new Vector3(-2, 17, 124), new Vector3(0, 12, 130), new Vector3(2, 6, 136), new Vector3(3, 3, 141), new Vector3(7, 1, 148), new Vector3(12, 0, 160) }) yield return WalkTo(k, K, p, false, 30);
            { var lg = new Vector3(12, 0, 160) - K.Pos; lg.y = 0; Info(K, "kaljutrepp: lõunakülla jõudis " + (lg.magnitude < 4 && K.Pos.y < 6 ? "JAH" : "EI") + " (y " + F2(K.Pos.y) + ")"); }
            teeKoht = "kaljutrepp üles platsile"; // ilu 37b: sama trepp tagasi üles (laps peab saama ka üles)
            foreach (var p in new[] { new Vector3(7, 1, 148), new Vector3(3, 3, 141), new Vector3(2, 6, 136), new Vector3(0, 12, 130), new Vector3(-2, 17, 124), new Vector3(-3.5f, 20, 120), new Vector3(-4, 20, 116), new Vector3(-10, 20, 112) }) yield return WalkTo(k, K, p, false, 30);
            { var ug = new Vector3(-10, 20, 112) - K.Pos; ug.y = 0; Info(K, "kaljutrepp: üles platsile jõudis " + (ug.magnitude < 4 && K.Pos.y > 19.5f ? "JAH" : "EI") + " (y " + F2(K.Pos.y) + ")"); }
            cam.SetView(2); teeKoht = "kaugelt"; yield return WalkTo(k, K, new Vector3(20, 1, 175), false, 15);
            teeOn = false; yield return null;
            File.WriteAllText(Path.Combine(dir, "tee.tsv"), tee.ToString());
            File.WriteAllText(Path.Combine(dir, "tee_kokkuvote.txt"), "kaadreid\t" + teeN + "\nVIGA\t" + viga + "\nUMMIK_T16\t" + ummikN + "\n");
            Debug.Log("[K] tee valmis: " + teeN + " kaadrit, VIGA-ridu " + viga + ", T16 ummiku ridu " + ummikN);
            cam.SetView(0);
        }
        // ilu 42b (-kseq trepiaed): iga trepi ülemine ots (trepimajad.json „aed“ c, lillekast C + u·0,55) – kaamera koht otsitakse: 24 suunda × 3 kaugust × 2 kõrgust,
        // vaba joon kasti keskele ja nurkadesse (kasti enda põrge loeb), kaamera mitte seina/maa sees, kast täidab kaadrist ≥ 5 % (fov kitseneb kuni 22°).
        // Ei leia → logi „trepiaed Tn: vaadet ei leia“. Iga paari juurde ka kaader ülalt-viltu (45°, 15 m). T15 maja: sama otsing, eelistab kitsenduse teljega risti vaadet.
        // Failinimes lipud: aed / tm / aed_tm / ilma → sama jada lippudega ja ilma = enne/pärast paar.
        IEnumerator TrepiAedPildid(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid"));
            app.Busy = true; var k = app.Home2(); var cam = CamRig.I; var K = FindAnyObjectByType<Klotsu>();
            if (k == null || !k.Ok || K == null) { Debug.LogError("[K] kodu2 ei laadinud"); yield break; }
            var ta = Resources.Load<TextAsset>("Kodu2/trepimajad"); if (ta == null) { Debug.LogError("[K] trepimajad.json puudub"); yield break; }
            Hud.I.Show(Hud.I.Play); Env.I.Preset("kuldne", true); yield return Settle(10);
            var ber = FindAnyObjectByType<Beriti>(); if (ber != null) ber.gameObject.SetActive(false);
            string suf = (Env.On("trepiaed") ? "aed" : "") + (Env.On("trepimajad") ? (Env.On("trepiaed") ? "_tm" : "tm") : ""); if (suf == "") suf = "ilma";
            var J = Json.Parse(ta.text); int leit = 0, kokku = 0;
            foreach (var o in Json.L(J, "aed"))
            {
                var c = Json.Fa(o, "c"); var d = Json.Fa(o, "d"); if (c == null || d == null) continue; int t = Json.I(o, "t"); kokku++;
                var u = new Vector3(d[0], 0, d[1]).normalized; var sd = new Vector3(-u.z, 0, u.x); float hw = Mathf.Clamp(Json.F(o, "w", 2.4f), 1.2f, 4f) * .5f;
                var C = new Vector3(c[0], c[1], c[2]) + u * .55f;
                var cn = new Vector3[8]; for (int q = 0; q < 8; q++) cn[q] = C + sd * ((q & 1) == 0 ? -hw : hw) + u * ((q & 2) == 0 ? -.45f : .45f) + Vector3.up * ((q & 4) == 0 ? -.05f : .6f);
                var kp = C + u * 1.9f + sd * 1.2f; kp.y = k.Ground(new Vector3(kp.x, C.y + .6f, kp.z)); K.Teleport(kp, U.Yaw(-u)); yield return Settle(3); // Klotsu mõõtkavaks lillekasti taha
                Vector3 cp; float fov, fill; int vis; string kus;
                bool far = t == 2 || t == 20; // ilu 42d: T2 kaljuseina ääres, T20 udus → kaugem ja kõrgem vaade (15–20 m, +6…+8 m), kast ≥ 2 %, fov kuni 14° (ilu 42f: 22° juures jäi 20 m pealt kast < 2 % → kaugotsing ei leidnud midagi)
                if ((far && FindView(k, cn, -u, new[] { 15f, 20f }, new[] { 6f, 8f }, out cp, out fov, out fill, out vis, out kus, .02f, 14)) || FindView(k, cn, -u, new[] { 5f, 8f, 12f }, new[] { 2f, 4.5f }, out cp, out fov, out fill, out vis, out kus))
                {
                    leit++; var tg = Mid(cn); cam.Shot(tt => cp, tt => tg, fov); yield return Settle(12);
                    yield return ShotEof("trepiaed_T" + t + "_" + suf);
                    Debug.Log("[K] trepiaed T" + t + ": kaamera " + F3(cp) + " " + kus + ", näha " + vis + "/5, kast " + (fill * 100).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " % (fov " + fov.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + ") " + suf);
                }
                else Debug.Log("[K] trepiaed T" + t + ": vaadet ei leia (" + suf + ")");
                if (far) Debug.Log("[K] trepiaed T" + t + ": kaugotsing " + (kus.StartsWith("suund") && (kus.Contains(", 15 m") || kus.Contains(", 20 m")) ? "JAH" : "EI (tavaotsing)"));
                yield return Overview(k, cam, cn, -u, "trepiaed_T" + t + "_yl_" + suf);
            }
            Debug.Log("[K] trepiaed: vaade leitud " + leit + "/" + kokku + " (" + suf + ")");
            Vector3 lo = Vector3.zero, hi = Vector3.zero; Vector2 ax = Vector2.zero; bool has = false; // T15 maja: kõigi T15 kobarate ühine kast
            foreach (var o in Json.L(J, "m"))
            {
                if (Json.I(o, "t") != 15) continue; var l = Json.Fa(o, "lo"); var h = Json.Fa(o, "hi"); var uu = Json.Fa(o, "u"); if (l == null || h == null || uu == null) continue;
                var L3 = new Vector3(l[0], l[1], l[2]); var H3 = new Vector3(h[0], h[1], h[2]);
                if (!has) { lo = L3; hi = H3; } else { lo = Vector3.Min(lo, L3); hi = Vector3.Max(hi, H3); } ax = new Vector2(uu[0], uu[1]); has = true;
            }
            if (has)
            {
                var hc = new Vector3[8]; for (int q = 0; q < 8; q++) hc[q] = new Vector3((q & 1) == 0 ? lo.x : hi.x, (q & 4) == 0 ? lo.y : hi.y, (q & 2) == 0 ? lo.z : hi.z);
                var mc = Mid(hc); var pr = new Vector3(-ax.y, 0, ax.x).normalized; float ext = (hi - lo).magnitude * .5f;
                K.Teleport(new Vector3(mc.x, lo.y + .3f, mc.z) + new Vector3(ax.x, 0, ax.y) * (ext + 2), 0); yield return Settle(3);
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    Vector3 cp; float fov, fill; int vis; string kus; string nm = "trepimaja_T15_" + (sgn < 0 ? "a" : "b") + "_" + suf;
                    if (FindView(k, hc, pr * sgn, new[] { ext + 6, ext + 10, ext + 16 }, new[] { 3f, 8f }, out cp, out fov, out fill, out vis, out kus))
                    {
                        cam.Shot(tt => cp, tt => mc, fov); yield return Settle(12); yield return ShotEof(nm);
                        Debug.Log("[K] trepimaja T15 " + (sgn < 0 ? "a" : "b") + ": kaamera " + F3(cp) + " " + kus + ", näha " + vis + "/5, maja " + (fill * 100).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " % (fov " + fov.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + ") " + suf);
                    }
                    else Debug.Log("[K] trepimaja T15 " + (sgn < 0 ? "a" : "b") + ": vaadet ei leia (" + suf + ")");
                }
                yield return Overview(k, cam, hc, pr, "trepimaja_T15_yl_" + suf);
            }
            cam.Film = false; cam.Follow(K.transform); cam.SetView(0); yield return Settle(2);
            if (ber != null) ber.gameObject.SetActive(true);
        }
        // ilu 43 (-kseq labikaik): iga läbikäigu (labikaik.json „L“) kaadrid: alt väljast portaali poole, ülevalt väljast tagasi, seest (Klotsu keskel, kaamera tema taga tunnelis)
        // + Klotsu läbib tunneli (StairGo alumisest punktist ülemiseni) → logi JAH/EI ja kõrgus.
        IEnumerator LabikaikPildid(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid"));
            app.Busy = true; var k = app.Home2(); var cam = CamRig.I; var K = FindAnyObjectByType<Klotsu>();
            if (k == null || !k.Ok || K == null) { Debug.LogError("[K] kodu2 ei laadinud"); yield break; }
            { var ab = k.BkCacheBytes(); if (ab != null) { File.WriteAllBytes(Path.Combine(dir, "aaris_kupsetus.bytes"), ab); Debug.Log("[K] aaris_kupsetus.bytes kirjutatud (" + ab.Length / 1024 + " kB) → kopeeri Assets/Resources/Kodu2/aaris_kupsetus.bytes"); } } // ilu 45b
            { var lb = k.LkCacheBytes(); if (lb != null) { File.WriteAllBytes(Path.Combine(dir, "lk_kupsetus.bytes"), lb); Debug.Log("[K] lk_kupsetus.bytes kirjutatud (" + lb.Length / 1024 + " kB) → kopeeri Assets/Resources/Kodu2/lk_kupsetus.bytes"); } } // ilu 45
            var ta = Resources.Load<TextAsset>("Kodu2/labikaik"); var tt = Resources.Load<TextAsset>("Kodu2/trepid"); if (ta == null || tt == null) { Debug.LogError("[K] labikaik.json/trepid.json puudub"); yield break; }
            Hud.I.Show(Hud.I.Play); Env.I.Preset("kuldne", true); yield return Settle(10);
            var ber = FindAnyObjectByType<Beriti>(); if (ber != null) ber.gameObject.SetActive(false);
            var W = new System.Collections.Generic.Dictionary<int, Vector3[]>();
            foreach (var o in Json.L(Json.Parse(tt.text), "trepid")) { var f = Json.Fa(o, "w"); var w = new Vector3[f.Length / 3]; for (int j = 0; j < w.Length; j++) w[j] = new Vector3(f[3 * j], f[3 * j + 1], f[3 * j + 2]); W[Json.I(o, "i")] = w; }
            int ok = 0, n = 0; var ava = new System.Collections.Generic.HashSet<int>();
            foreach (var o in Json.L(Json.Parse(ta.text), "lk"))
            {
                int t = Json.I(o, "t"); Vector3[] w; if (!W.TryGetValue(t, out w)) continue; var R = Json.L(o, "L"); if (R == null) continue;
                foreach (var ro in R)
                {
                    var rl = ro as System.Collections.Generic.List<object>; int i0 = (int)(double)rl[0], i1 = Mathf.Min((int)(double)rl[1], w.Length - 2); n++;
                    string nm = "labikaik_T" + t + "_" + i0 + "-" + i1;
                    Vector3 A = w[i0], B = w[i1 + 1]; var ua = w[i0 + 1] - w[i0]; ua.y = 0; ua.Normalize(); var ub = w[i1 + 1] - w[i1]; ub.y = 0; ub.Normalize();
                    var mi = (i0 + i1 + 1) / 2; var M = w[mi];
                    // alt väljast
                    var kp = A - ua * 1.5f; kp.y = k.Ground(new Vector3(kp.x, A.y + .6f, kp.z)); K.Teleport(kp, U.Yaw(ua)); yield return Settle(3);
                    var l1 = A + ua * 1.5f + Vector3.up * 1.4f; var c1 = CamPick(k, A - ua * 7 + Vector3.up * 2.4f, l1); cam.Shot(q => c1, q => l1, 50); yield return Settle(10); yield return ShotEof(nm + "_alt");
                    if (nm == "labikaik_T25_6-12") yield return LattOtsi(k, nm + "_alt", new[] { new Vector2(0.309f, 0.861f), new Vector2(0.328f, 0.653f), new Vector2(0.352f, 0.444f), new Vector2(0.367f, 0.278f), new Vector2(0.406f, 0.861f), new Vector2(0.418f, 0.653f), new Vector2(0.426f, 0.472f), new Vector2(0.320f, 0.167f), new Vector2(0.477f, 0.944f) }, 20f); // ilu 57j2: heledad diagonaalsed kivikiilud tunneli ees – kelle omad
                    if (nm == "labikaik_T27_0-6") yield return LattOtsi(k, nm + "_alt", new[] { new Vector2(0.408f, 0.861f), new Vector2(0.438f, 0.583f), new Vector2(0.480f, 0.889f), new Vector2(0.445f, 0.417f), new Vector2(0.582f, 0.181f), new Vector2(0.424f, 0.125f) }, 20f); // ilu 57j2: tume diagonaalne post kaare kohal + roheline kast (750, 590)
                    if (!ava.Contains(t)) { ava.Add(t); yield return ShotEof("trepiava_T" + t); }
                    // ülevalt väljast
                    var kq = B + ub * 1.5f; kq.y = k.Ground(new Vector3(kq.x, B.y + .6f, kq.z)); K.Teleport(kq, U.Yaw(-ub)); yield return Settle(3);
                    var l2 = B - ub * 1.5f + Vector3.up * 1.2f; var c2 = CamPick(k, B + ub * 7 + Vector3.up * 2.4f, l2); cam.Shot(q => c2, q => l2, 50); yield return Settle(10); yield return ShotEof(nm + "_ylalt"); if (nm.Contains("T25") || nm.Contains("T2_")) { Kaadris(nm + "_kesk", .44f, .56f, .55f, .92f); Kaadris(nm + "_parem", .62f, .8f, .02f, .5f); Kaadris(nm + "_must", .35f, .65f, .35f, .75f); if (nm.Contains("T2_")) Kaadris(nm + "_must2", .48f, .54f, .33f, .4f); } // ilu 54: T25 kivikiil kaare all, hele lõikepind; T2 must nelinurk
                    // seest
                    var um = w[Mathf.Min(mi + 1, w.Length - 1)] - w[Mathf.Max(mi - 1, 0)]; um.y = 0; um.Normalize();
                    var km = M; km.y = k.Ground(new Vector3(M.x, M.y + .6f, M.z)); K.Teleport(km, U.Yaw(um)); yield return Settle(3);
                    var c3 = A + ua * .6f + Vector3.up * 1.5f; var l3 = Vector3.Lerp(M, B, .5f) + Vector3.up * 1.0f; cam.Shot(q => c3, q => l3, 70); yield return Settle(10); yield return ShotEof(nm + "_seest"); // ilu 44: alumisest otsast sees mööda tunnelit üles (enne nägi ainult lage)
                    // läbimine
                    cam.Film = false; cam.Follow(K.transform); cam.SetView(0);
                    // ilu 46: algus väljast 0,8 m; tasase sissepääsuga (ex0) läbikäigu algus selle välisotsas; kui väljas on sein/kalju/järsak → trepi algus (T20, T25)
                    float ex0 = rl.Count >= 4 ? (float)(double)rl[2] : 0, dy0 = rl.Count >= 4 ? (float)(double)rl[3] : 0;
                    var s0 = ex0 > .5f ? A - ua * (ex0 - .3f) : A - ua * .8f; s0.y = k.Ground(new Vector3(s0.x, A.y + dy0 + .6f, s0.z));
                    if (!k.Walk(s0) || Mathf.Abs(s0.y - (A.y + dy0)) > .45f) { s0 = A; s0.y = k.Ground(new Vector3(A.x, A.y + .3f, A.z)); }
                    K.Teleport(s0, U.Yaw(ua)); yield return Settle(6);
                    var wp = new Vector3[i1 - i0 + 3]; wp[0] = K.Pos; for (int j = i0; j <= i1 + 1; j++) wp[j - i0 + 1] = w[j];
                    var r = new bool[1]; var y = new float[1]; teeKoht = nm; yield return StairGo(k, K, wp, false, r, y);
                    if (r[0]) ok++; else yield return StairShot(K, B, nm + "_kinni");
                    Debug.Log("[K] " + nm + ": läbi " + (r[0] ? "JAH" : "EI") + " (y " + F2(y[0]) + "/" + F2(B.y) + ")");
                }
            }
            var KK = Json.L(Json.Parse(ta.text), "kaik");
            if (KK != null) foreach (var o in KK)
                {   // ilu 44: vaba läbikäik (mitte trepp)
                    { var lo = Json.S(o, "on"); if (!string.IsNullOrEmpty(lo) && !Env.On(lo)) continue; } // ilu 57zw: vaikimisi väljas olev proov
                    var f = Json.L(o, "p"); if (f == null || f.Count < 2) continue; n++; var wp = new Vector3[f.Count];
                    for (int j = 0; j < f.Count; j++) { var l = f[j] as System.Collections.Generic.List<object>; wp[j] = new Vector3((float)(double)l[0], (float)(double)l[1], (float)(double)l[2]); }
                    string nm = "labikaik_" + Json.S(o, "id"); Vector3 A = wp[0], B = wp[wp.Length - 1]; var ua = wp[1] - wp[0]; ua.y = 0; ua.Normalize();
                    var kp = A - ua * 1.5f; kp.y = k.Ground(new Vector3(kp.x, A.y + .6f, kp.z)); K.Teleport(kp, U.Yaw(ua)); yield return Settle(3);
                    var l1 = A + ua * 1.5f + Vector3.up * 1.4f; var c1 = CamPick(k, A - ua * 7 + Vector3.up * 2.4f, l1); cam.Shot(q => c1, q => l1, 50); yield return Settle(10); yield return ShotEof(nm + "_alt");
                    if (nm == "labikaik_T1-värav" || Env.On("lkkaadris")) { Kaadris(nm + "_alt", .33f, .53f, 0f, .6f); var ct = Camera.main.transform; Debug.Log("[K] " + nm + "_alt kaamera " + ct.position.ToString("F2") + " (eelistus " + (A - ua * 7 + Vector3.up * 2.4f).ToString("F1") + ") | objektid ees ≤ 12 m: " + k.ObjNear(ct.position, ct.forward, 12)); if (nm == "labikaik_T1-värav") yield return LattOtsi(k, nm + "_alt", new[] { new Vector2(0.321f, 0.932f), new Vector2(0.346f, 0.830f), new Vector2(0.370f, 0.728f), new Vector2(0.395f, 0.626f), new Vector2(0.420f, 0.524f), new Vector2(0.444f, 0.422f), new Vector2(0.369f, 0.951f), new Vector2(0.379f, 0.853f), new Vector2(0.390f, 0.755f) }); } // ilu 56q: kaks pikka diagonaalset latti trepi kohal – kelle omad
                    var c3 = A + ua * .6f + Vector3.up * 1.5f; var l3 = B + Vector3.up * 1.0f; cam.Shot(q => c3, q => l3, 70); yield return Settle(10); yield return ShotEof(nm + "_seest");
                    cam.Film = false; cam.Follow(K.transform); cam.SetView(0);
                    var s0 = A - ua * .8f; s0.y = k.Ground(new Vector3(s0.x, A.y + .6f, s0.z)); K.Teleport(s0, U.Yaw(ua)); yield return Settle(6);
                    var w2 = new Vector3[wp.Length + 1]; w2[0] = K.Pos; for (int j = 0; j < wp.Length; j++) w2[j + 1] = wp[j];
                    var r = new bool[1]; var y = new float[1]; teeKoht = nm; yield return StairGo(k, K, w2, false, r, y);
                    if (r[0]) ok++; else yield return StairShot(K, B, nm + "_kinni");
                    Debug.Log("[K] " + nm + ": läbi " + (r[0] ? "JAH" : "EI") + " (y " + F2(y[0]) + "/" + F2(B.y) + ")");
                }
            Debug.Log("[K] läbikäigud korras " + ok + "/" + n);
            foreach (int t in new[] { 12, 8, 19 })
            {   // käsipuud: trepi keskelt viltu küljelt ja ülevalt
                Vector3[] w; if (!W.TryGetValue(t, out w)) continue; int mi = w.Length / 2; var M = w[mi]; var u = w[mi + 1] - w[mi - 1]; u.y = 0; u.Normalize(); var sd = new Vector3(-u.z, 0, u.x);
                var km = M; km.y = k.Ground(new Vector3(M.x, M.y + .6f, M.z)); K.Teleport(km, U.Yaw(u)); yield return Settle(3);
                var lk = M + u * 1.5f + Vector3.up * .6f; var cp = FreeCam(k, M, u, sd, lk); cam.Shot(q => cp, q => lk, 55); yield return Settle(10);
                yield return ShotEof("kasipuud_T" + t);
            }
            foreach (int t in new[] { 14, 19, 22, 27 }) { Vector3[] w; if (W.TryGetValue(t, out w)) Naabrid("T" + t, w, 2.6f); } // ilu 45: kahtlased väikesed asjad trepi ääres (T19 raud, T27 roheline kuup, T22 raamid/kiilud, T14 terav tükk)
            cam.Film = false; cam.Follow(K.transform); cam.SetView(0); yield return Settle(2);
            if (ber != null) ber.gameObject.SetActive(true);
        }
        /// ilu 47: mis on kaadri alal (x0..x1, y0..y1 ülevalt, 0..1)? Logib renderdajad, mille piirde ekraaniala kattub (väiksemad enne), ja kiirte tabamused (kõik põrkekehad)
        /// ilu 56y/57c: kelle oma on pildil punktis vp (vaateava 0…1, y alt) olev asi. Renderdajad rühmitatakse nime järgi (linn224, trepid, kasipuud …) ja objektid tüübi järgi;
        /// iga rühm peidetakse 8 kaadriks (ajaline silumine settib), ekraan loetakse kaadri lõpus. Müra = kaks lugemist ilma muutuseta. Rühm loetakse, kui ≥ 2 punkti muutuvad > müra + 0,15.
        static string sDir; // ilu 57f: LattOtsi pildid (staatiline)
        static void LattPilt(Texture2D tx, string n) { if (sDir == null) return; try { File.WriteAllBytes(Path.Combine(sDir, "pildid", n + ".jpg"), tx.EncodeToJPG(90)); } catch (System.Exception) { } }
        /// ilu 57zw (disain 57zv: plangud = õhukesed püstlatid trepi all, T8/T16): pildi rida (kõrgus row 0…1 alt) iga step px järel – mis on pildil nähtav:
        /// lähim esikülje kolmnurk kõigist loetavatest võrkudest (ka ilma põrkekehata pilt, nt trepialus) või põrkekeha kiir (staatiline pakk). Järjestikused samad px liidetakse.
        /// Logi: „[K] latt-pilt TAG px a–b: objekt / alamvõrk / materjal / kaugus (põrkekeha jah/ei)“. Avalik, et kohalik vaadete jada saaks kutsuda.
        public static IEnumerator LattRida(string tag, float row = .5f, int step = 8, float maxD = 60f)
        {
            yield return new WaitForEndOfFrame(); var cam = Camera.main; if (cam == null) yield break; int W = Screen.width;
            var rs = new System.Collections.Generic.List<MeshRenderer>(); var vc = new System.Collections.Generic.Dictionary<MeshRenderer, Vector3[]>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var mf = r.GetComponent<MeshFilter>(); var ms = mf != null ? mf.sharedMesh : null; if (ms == null || !ms.isReadable) continue;
                if ((r.bounds.ClosestPoint(cam.transform.position) - cam.transform.position).sqrMagnitude > maxD * maxD) continue; rs.Add(r);
            }
            var ct = cam.transform; Debug.Log("[K] latt-pilt " + tag + " kaamera " + ct.position.ToString("F2") + " rot " + ct.eulerAngles.ToString("F2") + " fov " + cam.fieldOfView.ToString("F1") + " " + W + "×" + Screen.height + " rida " + row.ToString("0.00") + " samm " + step + " px, võrke " + rs.Count);
            string runK = null, runT = null; int runA = 0, runB = 0; float dMin = 0, dMax = 0; var sb = new System.Text.StringBuilder(); int nRun = 0;
            System.Action flush = () => { if (runK == null) return; Debug.Log("[K] latt-pilt " + tag + " px " + runA + "–" + runB + ": " + runT + " / " + dMin.ToString("0.0") + (dMax - dMin > .05f ? "–" + dMax.ToString("0.0") : "") + " m"); nRun++; runK = null; };
            for (int px = step / 2; px < W; px += step)
            {
                var ray = cam.ScreenPointToRay(new Vector3(px, row * Screen.height, 0)); float bt = maxD; string key = null, txt = null;
                foreach (var r in rs)
                {
                    float d0; if (!r.bounds.IntersectRay(ray, out d0) || d0 > bt) continue; var ms = r.GetComponent<MeshFilter>().sharedMesh; var tf = r.transform;
                    Vector3[] wv; if (!vc.TryGetValue(r, out wv)) { var vv = ms.vertices; wv = new Vector3[vv.Length]; for (int i = 0; i < vv.Length; i++) wv[i] = tf.TransformPoint(vv[i]); vc[r] = wv; }
                    for (int sm = 0; sm < ms.subMeshCount; sm++)
                    {
                        var tri = ms.GetTriangles(sm);
                        for (int ti = 0; ti + 2 < tri.Length; ti += 3)
                        {
                            Vector3 a = wv[tri[ti]], e1 = wv[tri[ti + 1]] - a, e2 = wv[tri[ti + 2]] - a, pv = Vector3.Cross(ray.direction, e2); float det = Vector3.Dot(e1, pv); if (det > -1e-9f && det < 1e-9f) continue;
                            var tv = ray.origin - a; float u = Vector3.Dot(tv, pv) / det; if (u < 0 || u > 1) continue; var qv = Vector3.Cross(tv, e1); float w = Vector3.Dot(ray.direction, qv) / det; if (w < 0 || u + w > 1) continue;
                            float tt = Vector3.Dot(e2, qv) / det; if (tt <= .05f || tt >= bt) continue; if (Vector3.Dot(Vector3.Cross(e1, e2), -ray.direction) <= 0) continue; // tagakülg ei paista
                            var mats = r.sharedMaterials; bt = tt; key = r.gameObject.name + "|" + sm;
                            txt = r.gameObject.name + " / alam " + sm + " / " + (sm < mats.Length && mats[sm] != null ? mats[sm].name : "?") + " (põrkekeha " + (r.GetComponent<Collider>() != null ? "jah" : "ei") + ")";
                        }
                    }
                }
                RaycastHit ph; if (Physics.Raycast(ray, out ph, bt, Kodu2.NoFence, QueryTriggerInteraction.Ignore))
                {   // staatiline pakk (Combined Mesh) pole loetav → põrkekeha
                    var col = ph.collider; var mr = col.GetComponent<MeshRenderer>(); string mt = "?"; int sub = -1;
                    if (mr != null && col is MeshCollider) { var cm = ((MeshCollider)col).sharedMesh; if (cm != null && cm.isReadable && ph.triangleIndex >= 0) for (int q = 0; q < cm.subMeshCount; q++) { var smd = cm.GetSubMesh(q); if (ph.triangleIndex * 3 >= smd.indexStart && ph.triangleIndex * 3 < smd.indexStart + smd.indexCount) { sub = q; break; } } }
                    if (mr != null) { var mats = mr.sharedMaterials; if (sub >= 0 && sub < mats.Length && mats[sub] != null) mt = mats[sub].name; else if (mats.Length == 1 && mats[0] != null) mt = mats[0].name; }
                    bt = ph.distance; key = col.name + "|" + sub; txt = col.name + " / alam " + sub + " / " + mt + " (põrkekeha, võrk loetamatu)";
                }
                if (key == null) { key = "-"; txt = "taevas / mitte midagi"; bt = 0; }
                if (key != runK) { flush(); runK = key; runT = txt; runA = runB = px; dMin = dMax = bt; } else { runB = px; dMin = Mathf.Min(dMin, bt); dMax = Mathf.Max(dMax, bt); }
            }
            flush(); Debug.Log("[K] latt-pilt " + tag + ": lõike " + nRun);
        }
        static IEnumerator LattOtsi(Kodu2 k, string tag, Vector2[] vp, float maxD = 15f)
        {
            var cam = Camera.main; if (cam == null) yield break; int W = Screen.width, H = Screen.height; var tx = new Texture2D(W, H, TextureFormat.RGB24, false);
            System.Func<Color[]> read = () => { tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(false); var c = new Color[vp.Length]; for (int i = 0; i < vp.Length; i++) c[i] = tx.GetPixel(Mathf.RoundToInt(vp[i].x * (W - 1)), Mathf.RoundToInt(vp[i].y * (H - 1))); return c; };
            var eof = new WaitForEndOfFrame(); const int NF = 8;
            for (int f = 0; f < NF; f++) yield return eof; var c0 = read(); for (int f = 0; f < NF; f++) yield return eof; var c0b = read();
            System.Func<Color[], Color[], float[]> dif = (a, b) => { var d = new float[vp.Length]; for (int i = 0; i < vp.Length; i++) { var dc = a[i] - b[i]; d[i] = Mathf.Abs(dc.r) + Mathf.Abs(dc.g) + Mathf.Abs(dc.b); } return d; };
            LattPilt(tx, tag + "_latt_alus"); { var ct = cam.transform; Debug.Log("[K] latt " + tag + " kaamera " + ct.position.ToString("F2") + " rot " + ct.eulerAngles.ToString("F2") + " fov " + cam.fieldOfView.ToString("F1") + " " + W + "×" + H); }
            var nz = dif(c0, c0b); float noise = 0; foreach (var x in nz) noise = Mathf.Max(noise, x);
            System.Func<Color[], string> judge = c1 => { var d = dif(c1, c0); int n = 0; float mx = 0; var sbp = new System.Text.StringBuilder(); for (int i = 0; i < d.Length; i++) { if (d[i] > nz[i] + .15f) { n++; sbp.Append('p').Append(i).Append(' '); } mx = Mathf.Max(mx, d[i]); } return n >= Mathf.Min(2, vp.Length) ? "punkte " + n + "/" + vp.Length + " (" + sbp.ToString().Trim() + "), max " + mx.ToString("0.00") : null; };
            for (int pi = 0; pi < vp.Length; pi++)
            {   // ilu 57zb: iga punkti NÄHTAV kolmnurk kõigist võrkudest (esikülg, lähim) – ka siis, kui ühegi rühma peitmine pilti ei muuda
                var ray = cam.ViewportPointToRay(new Vector3(vp[pi].x, vp[pi].y, 0)); float bt = maxD * 3; string bs = null;
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var mf = r.GetComponent<MeshFilter>(); var ms = mf != null ? mf.sharedMesh : null; if (ms == null || !ms.isReadable) continue; float d0; if (!r.bounds.IntersectRay(ray, out d0) || d0 > bt) continue;
                    var tf = r.transform; var vv = ms.vertices;
                    for (int sm = 0; sm < ms.subMeshCount; sm++)
                    {
                        var tri = ms.GetTriangles(sm);
                        for (int ti = 0; ti + 2 < tri.Length; ti += 3)
                        {
                            Vector3 a = tf.TransformPoint(vv[tri[ti]]), b = tf.TransformPoint(vv[tri[ti + 1]]), c = tf.TransformPoint(vv[tri[ti + 2]]); Vector3 e1 = b - a, e2 = c - a, pv = Vector3.Cross(ray.direction, e2); float det = Vector3.Dot(e1, pv); if (Mathf.Abs(det) < 1e-9f) continue;
                            var tv = ray.origin - a; float u = Vector3.Dot(tv, pv) / det; if (u < 0 || u > 1) continue; var qv = Vector3.Cross(tv, e1); float w = Vector3.Dot(ray.direction, qv) / det; if (w < 0 || u + w > 1) continue; float tt = Vector3.Dot(e2, qv) / det; if (tt < .05f || tt >= bt) continue;
                            var n = Vector3.Cross(e1, e2).normalized; if (Vector3.Dot(n, -ray.direction) <= 0) continue; // tagakülg ei paista
                            var mats = r.sharedMaterials; bt = tt; bs = r.gameObject.name + " / " + (sm < mats.Length && mats[sm] != null ? mats[sm].name : "?") + " k" + (ti / 3) + " " + tt.ToString("F2") + " m [" + a.ToString("F2") + " " + b.ToString("F2") + " " + c.ToString("F2") + "] n " + n.ToString("F2");
                        }
                    }
                }
                Debug.Log("[K] latt " + tag + " p" + pi + " nähtav → " + (bs ?? "taevas / mitte midagi"));
                // ilu 57zc: staatiline pakk (Combined Mesh) pole loetav → põrkekeha kiir (esikülg); kolmnurga tipud põrkekeha võrgust
                RaycastHit ph; if (Physics.Raycast(ray, out ph, maxD * 3, Kodu2.NoFence, QueryTriggerInteraction.Ignore))
                {
                    var mc = ph.collider as MeshCollider; string tv0 = ""; if (mc != null && mc.sharedMesh != null && mc.sharedMesh.isReadable && ph.triangleIndex >= 0) { var cm = mc.sharedMesh; var ct = cm.triangles; var cv = cm.vertices; var tf = mc.transform; int q0 = ph.triangleIndex * 3; if (q0 + 2 < ct.Length) tv0 = " [" + tf.TransformPoint(cv[ct[q0]]).ToString("F2") + " " + tf.TransformPoint(cv[ct[q0 + 1]]).ToString("F2") + " " + tf.TransformPoint(cv[ct[q0 + 2]]).ToString("F2") + "]"; }
                    Debug.Log("[K] latt " + tag + " p" + pi + " kiir → " + ph.collider.name + " k" + ph.triangleIndex + " " + ph.distance.ToString("F2") + " m @ " + ph.point.ToString("F2") + " n " + ph.normal.ToString("F2") + tv0);
                }
                else Debug.Log("[K] latt " + tag + " p" + pi + " kiir → mitte midagi");
            }
            var grp = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Renderer>>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue; bool on = false;
                foreach (var v in vp) { float d; if (r.bounds.IntersectRay(cam.ViewportPointToRay(new Vector3(v.x, v.y, 0)), out d) && d < maxD) { on = true; break; } }
                if (!on) continue; var nm = r.gameObject.name; int us = nm.IndexOf('_'); string g = us > 0 ? nm.Substring(0, us) : nm; System.Collections.Generic.List<Renderer> l; if (!grp.TryGetValue(g, out l)) grp[g] = l = new System.Collections.Generic.List<Renderer>(); l.Add(r);
            }
            var sb = new System.Text.StringBuilder(); int hit = 0, nT = 0;
            foreach (var kv in grp)
            {
                foreach (var r in kv.Value) r.enabled = false; for (int f = 0; f < NF; f++) yield return eof; var c1 = read(); foreach (var r in kv.Value) r.enabled = true;
                var js = judge(c1); if (js == null) continue; hit++; LattPilt(tx, tag + "_latt_ilma_" + kv.Key);
                sb.Append(" | ").Append(kv.Key).Append(" ×").Append(kv.Value.Count).Append(": ").Append(js);
                for (int pi = 0; pi < vp.Length; pi++)
                {   // ilu 57z: iga punkti lähim kolmnurk selle rühma võrkudes (maailma tipud, normaal, kas kaamera poole) – parandus täpselt sihile
                    var ray = cam.ViewportPointToRay(new Vector3(vp[pi].x, vp[pi].y, 0)); float bt = maxD; string bs = null;
                    foreach (var r in kv.Value)
                    {
                        var mf = r.GetComponent<MeshFilter>(); var ms = mf != null ? mf.sharedMesh : null; if (ms == null || !ms.isReadable) continue; float d0; if (!r.bounds.IntersectRay(ray, out d0) || d0 > bt) continue;
                        var tf = r.transform; var vv = ms.vertices; var tri = ms.triangles;
                        for (int ti = 0; ti + 2 < tri.Length; ti += 3)
                        {
                            Vector3 a = tf.TransformPoint(vv[tri[ti]]), b = tf.TransformPoint(vv[tri[ti + 1]]), c = tf.TransformPoint(vv[tri[ti + 2]]); Vector3 e1 = b - a, e2 = c - a, pv = Vector3.Cross(ray.direction, e2); float det = Vector3.Dot(e1, pv); if (Mathf.Abs(det) < 1e-9f) continue;
                            var tv = ray.origin - a; float u = Vector3.Dot(tv, pv) / det; if (u < 0 || u > 1) continue; var qv = Vector3.Cross(tv, e1); float w = Vector3.Dot(ray.direction, qv) / det; if (w < 0 || u + w > 1) continue; float tt = Vector3.Dot(e2, qv) / det; if (tt < .05f || tt >= bt) continue;
                            var n = Vector3.Cross(e1, e2).normalized; bt = tt; bs = r.gameObject.name + " k" + (ti / 3) + " " + tt.ToString("F2") + " m [" + a.ToString("F2") + " " + b.ToString("F2") + " " + c.ToString("F2") + "] n " + n.ToString("F2") + (Vector3.Dot(n, -ray.direction) > 0 ? " esikülg" : " TAGAKÜLG"); // ilu 57za: Unity esikülg = +Cross (57z märk oli vastupidi)
                        }
                    }
                    if (bs != null) Debug.Log("[K] latt " + tag + " p" + pi + " → " + bs);
                }
                if (kv.Value.Count <= 6) foreach (var r in kv.Value) { var mf = r.GetComponent<MeshFilter>(); sb.Append(" [").Append(r.gameObject.name).Append(", ").Append(r.sharedMaterial != null ? r.sharedMaterial.name : "?").Append(", võrk ").Append(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-").Append(", kast ").Append(r.bounds.center.ToString("F1")).Append(" ± ").Append(r.bounds.extents.ToString("F1")).Append(']'); }
            }
            if (k != null)
            {
                var cp = cam.transform.position; var near = new System.Collections.Generic.Dictionary<string, string>();
                foreach (var o in k.ObjAt) if ((o.Value - cp).sqrMagnitude < 15f * 15f || (maxD > 15f && (o.Value - cp).magnitude < maxD && RayNear(cam, vp, o.Value, 6f))) { string s0; near.TryGetValue(o.Key, out s0); if (s0 == null || s0.Length < 60) near[o.Key] = (s0 == null ? "" : s0 + " ") + o.Value.ToString("F1"); }
                foreach (var kv in near)
                {
                    System.Collections.Generic.List<int> ids; if (!k.TypeIds.TryGetValue(kv.Key, out ids)) continue; nT++;
                    k.ObjSkip.UnionWith(ids); for (int f = 0; f < NF; f++) yield return eof; var c1 = read(); k.ObjSkip.Clear(); var js = judge(c1); if (js == null) continue; hit++;
                    sb.Append(" | objekt ").Append(kv.Key).Append(" @ ").Append(kv.Value).Append(": ").Append(js);
                }
            }
            {   // ilu 57e: kas latt on VARI? 1) kõik varjud välja; 2) varjuheitjad kuni 40 m (rühm korraga ainult vari välja, pilt jääb)
                var sun = RenderSettings.sun; if (sun == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional && l.enabled) { sun = l; break; }
                if (sun != null)
                {
                    var sh0 = sun.shadows; sun.shadows = LightShadows.None; for (int f = 0; f < NF; f++) yield return eof; var c1 = read(); sun.shadows = sh0;
                    var js = judge(c1); sb.Append(" | VARJUD VÄLJA: ").Append(js ?? "ei muuda");
                    if (js != null)
                    {
                        var cp = cam.transform.position; var sg = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Renderer>>();
                        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                        {
                            if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
                            if (r.bounds.SqrDistance(cp) > 40f * 40f) continue; var nm = r.gameObject.name; int us = nm.IndexOf('_'); string g = us > 0 ? nm.Substring(0, us) : nm; System.Collections.Generic.List<Renderer> l; if (!sg.TryGetValue(g, out l)) sg[g] = l = new System.Collections.Generic.List<Renderer>(); l.Add(r);
                        }
                        foreach (var kv in sg)
                        {
                            var m0 = new UnityEngine.Rendering.ShadowCastingMode[kv.Value.Count]; for (int i = 0; i < m0.Length; i++) { m0[i] = kv.Value[i].shadowCastingMode; kv.Value[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                            for (int f = 0; f < NF; f++) yield return eof; var c2 = read(); for (int i = 0; i < m0.Length; i++) kv.Value[i].shadowCastingMode = m0[i];
                            var j2 = judge(c2); if (j2 == null) continue;
                            sb.Append(" | vari ").Append(kv.Key).Append(" ×").Append(kv.Value.Count).Append(": ").Append(j2);
                            if (kv.Value.Count <= 6) foreach (var r in kv.Value) { var mf = r.GetComponent<MeshFilter>(); sb.Append(" [").Append(r.gameObject.name).Append(", võrk ").Append(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-").Append(", kast ").Append(r.bounds.center.ToString("F1")).Append(" ± ").Append(r.bounds.extents.ToString("F1")).Append(']'); }
                        }
                        if (k != null)
                        {
                            var seen = new System.Collections.Generic.HashSet<string>();
                            foreach (var o in k.ObjAt)
                            {
                                if ((o.Value - cp).sqrMagnitude > 40f * 40f || !seen.Add(o.Key)) continue; System.Collections.Generic.List<int> ids; if (!k.TypeIds.TryGetValue(o.Key, out ids)) continue;
                                k.ObjSkip.UnionWith(ids); for (int f = 0; f < NF; f++) yield return eof; var c2 = read(); k.ObjSkip.Clear(); var j2 = judge(c2); if (j2 == null) continue;
                                sb.Append(" | vari/objekt ").Append(o.Key).Append(": ").Append(j2);
                            }
                        }
                    }
                }
            }
            if (Env.On("lattpool"))
            {   // ilu 57j4: iga renderdaja, mille kast lõikub p0/p1 kiirega (kaugus piiramata), ükshaaval välja; mõõdetakse ainult p0/p1 (poolitus 57j3 läks valguse muutuse järgi rappa)
                var rays = new Ray[vp.Length]; for (int i = 0; i < vp.Length; i++) rays[i] = cam.ViewportPointToRay(new Vector3(vp[i].x, vp[i].y, 0)); // ilu 57j5: kõik punktid (kaamera 22,71/101,72/−20,70: p0 p1 p3 post, p2 ülemine kiil, p4 roheline kast, p5 õhuke latt)
                var cand = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, Renderer>>();
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue; float best = 1e9f;
                    foreach (var ry in rays) { float d; var bb = r.bounds; bb.Expand(.5f); if (bb.IntersectRay(ry, out d)) best = Mathf.Min(best, d); }
                    if (best < 1e8f) cand.Add(new System.Collections.Generic.KeyValuePair<float, Renderer>(best, r));
                }
                cand.Sort((x, y) => x.Key.CompareTo(y.Key)); int nt = 0; var res = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
                foreach (var kv in cand)
                {
                    if (nt >= 400) break; nt++; var r = kv.Value; r.enabled = false; for (int f = 0; f < NF; f++) yield return eof; var cR = read(); r.enabled = true;
                    var dd = dif(cR, c0); float m01 = 0; var pl = new System.Text.StringBuilder(); for (int i = 0; i < vp.Length; i++) if (dd[i] - nz[i] > .2f) { m01 = Mathf.Max(m01, dd[i] - nz[i]); pl.Append('p').Append(i); }
                    if (m01 > .2f) { var mf = r.GetComponent<MeshFilter>(); res.Add(new System.Collections.Generic.KeyValuePair<float, string>(m01, r.gameObject.name + " (vanem " + (r.transform.parent != null ? r.transform.parent.name : "-") + ", " + (r.sharedMaterial != null ? r.sharedMaterial.name : "?") + ", võrk " + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-") + ", kast " + r.bounds.center.ToString("F1") + " ± " + r.bounds.extents.ToString("F1") + ", kiirel " + kv.Key.ToString("F1") + " m) " + pl + " Δ " + m01.ToString("0.00"))); if (res.Count == 1) LattPilt(tx, tag + "_latt_yks_" + r.gameObject.name); }
                }
                res.Sort((x, y) => y.Key.CompareTo(x.Key));
                sb.Append(" | ÜKSHAAVAL: kandidaate ").Append(cand.Count).Append(", proovitud ").Append(nt).Append(", muudavad ").Append(res.Count); for (int i = 0; i < res.Count && i < 8; i++) sb.Append(" ; ").Append(res[i].Value);
                if (res.Count == 0) sb.Append(" → ükski renderdaja üksi ei muuda p0/p1 (DrawMesh/instants, järeltöötlus või mitu kattuvat)");
            }
            if (k != null)
            {   // ilu 57f: kõik instantsobjektid korraga välja → pilt
                foreach (var kv in k.TypeIds) k.ObjSkip.UnionWith(kv.Value); for (int f = 0; f < NF; f++) yield return eof; var c1 = read(); k.ObjSkip.Clear(); LattPilt(tx, tag + "_latt_ilma_objektid");
                sb.Append(" | KÕIK OBJEKTID VÄLJA: ").Append(judge(c1) ?? "ei muuda");
                k.GrassSkip = true; for (int f = 0; f < NF; f++) yield return eof; var cG = read(); k.GrassSkip = false; LattPilt(tx, tag + "_latt_ilma_muru"); // ilu 57j6: muru/lilled (RenderMeshInstanced, mitte objektid ega renderdajad) – T27 roheline kast
                sb.Append(" | MURU VÄLJA: ").Append(judge(cG) ?? "ei muuda");
            }
            if (k != null && k.TrepT.Count > 0)
            {   // ilu 57d: trepi (loetamatu liidetud võrk) kolmnurk, mida iga punkti kiir esimesena tabab
                for (int pi = 0; pi < vp.Length; pi++)
                {
                    var ray = cam.ViewportPointToRay(new Vector3(vp[pi].x, vp[pi].y, 0)); float best = maxD; int bi = -1;
                    for (int i = 0; i + 2 < k.TrepT.Count; i += 3)
                    {
                        Vector3 a = k.TrepT[i], e1 = k.TrepT[i + 1] - a, e2 = k.TrepT[i + 2] - a, pv = Vector3.Cross(ray.direction, e2); float det = Vector3.Dot(e1, pv); if (Mathf.Abs(det) < 1e-8f) continue;
                        float inv = 1 / det; var tv = ray.origin - a; float uu = Vector3.Dot(tv, pv) * inv; if (uu < 0 || uu > 1) continue; var qv = Vector3.Cross(tv, e1); float vv = Vector3.Dot(ray.direction, qv) * inv; if (vv < 0 || uu + vv > 1) continue;
                        float tt = Vector3.Dot(e2, qv) * inv; if (tt > .05f && tt < best) { best = tt; bi = i; }
                    }
                    if (bi >= 0) sb.Append(" | trepikiir p").Append(pi).Append(' ').Append(k.TrepN[bi / 3]).Append(" d ").Append(best.ToString("0.0")).Append(' ').Append(k.TrepT[bi].ToString("F2")).Append(k.TrepT[bi + 1].ToString("F2")).Append(k.TrepT[bi + 2].ToString("F2"));
                }
            }
            Debug.Log("[K] latt " + tag + ": müra " + noise.ToString("0.00") + ", rühmi " + grp.Count + ", objektitüüpe " + nT + ", pilti muudavad " + hit + sb);
            UnityEngine.Object.Destroy(tx);
        }
        static bool RayNear(Camera cam, Vector2[] vp, Vector3 p, float r)
        {
            foreach (var v in vp) { var ray = cam.ViewportPointToRay(new Vector3(v.x, v.y, 0)); var d = p - ray.origin; float t = Vector3.Dot(d, ray.direction); if (t > 0 && (d - ray.direction * t).sqrMagnitude < r * r) return true; }
            return false;
        }
        static bool GemK { get { return !Env.Hide("gemkoht") && !Env.Hide("gemkuppel"); } } // ilu 56z: kindluse kuplid (vask_14, kuni 177 m) on kaamerast 32° üles, turg 25…30° alla → vaate kese +1° ja 70° (56y +3,8°/62° jäi tipust 8° puudu)
        static void Kaadris(string tag, float x0, float x1, float y0, float y1)
        {
            var cam = Camera.main; if (cam == null) return; float bw = x1 - x0, bh = y1 - y0;
            var L = new System.Collections.Generic.List<(float a, string s)>();
            foreach (var mr in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy || mr is ParticleSystemRenderer) continue; var b = mr.bounds;
                float a0 = 9, a1 = -9, c0 = 9, c1 = -9; bool back = false;
                for (int i = 0; i < 8; i++)
                {
                    var q = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var v = cam.WorldToViewportPoint(q); if (v.z < .5f) { back = true; break; }
                    float vy = 1 - v.y; a0 = Mathf.Min(a0, v.x); a1 = Mathf.Max(a1, v.x); c0 = Mathf.Min(c0, vy); c1 = Mathf.Max(c1, vy);
                }
                if (back || a1 < x0 || a0 > x1 || c1 < y0 || c0 > y1) continue;
                float ar = (a1 - a0) * (c1 - c0) / (bw * bh); var pa = mr.transform.parent;
                L.Add((ar, mr.gameObject.name + " (" + (pa != null ? pa.name : "-") + ") mat " + (mr.sharedMaterial != null ? mr.sharedMaterial.name : "-") + " ala× " + ar.ToString("0.0") + " suurus " + b.size.x.ToString("0.0") + "×" + b.size.y.ToString("0.0") + "×" + b.size.z.ToString("0.0") + " @ " + b.center.ToString("F1")));
            }
            L.Sort((x, y) => x.a.CompareTo(y.a));
            Debug.Log("[K] kaadris " + tag + ": " + L.Count + " renderdajat");
            for (int i = 0; i < L.Count && i < 40; i++) Debug.Log("[K]   " + tag + " " + L[i].s);
            var H = new System.Collections.Generic.Dictionary<string, int>(); var triSeen = new System.Collections.Generic.HashSet<long>();
            for (int gx = 0; gx <= 6; gx++) for (int gy = 0; gy <= 8; gy++)
                {
                    var ray = cam.ViewportPointToRay(new Vector3(x0 + bw * gx / 6f, 1 - (y0 + bh * gy / 8f), 0));
                    foreach (var h in Physics.RaycastAll(ray, 600, Kodu2.NoFence))
                    {
                        string k = h.collider.gameObject.name + " d" + Mathf.RoundToInt(h.distance); int c; H.TryGetValue(k, out c); H[k] = c + 1;
                        var mc = h.collider as MeshCollider; if (mc == null || mc.sharedMesh == null || !mc.sharedMesh.isReadable || h.triangleIndex < 0 || triSeen.Count >= 16 || !triSeen.Add(mc.GetInstanceID() * 7919L + h.triangleIndex)) continue;
                        var ms = mc.sharedMesh; var tr = mc.transform; int ti = h.triangleIndex * 3, sub = -1, acc = 0;
                        for (int q = 0; q < ms.subMeshCount; q++) { int ic = (int)ms.GetIndexCount(q); if (ti < acc + ic) { sub = q; break; } acc += ic; }
                        var tri = ms.triangles; var vv = ms.vertices; var nn = ms.normals; var mrH = mc.GetComponent<Renderer>();
                        string mat = mrH != null && sub >= 0 && sub < mrH.sharedMaterials.Length && mrH.sharedMaterials[sub] != null ? mrH.sharedMaterials[sub].name : "?";
                        Vector3 A = tr.TransformPoint(vv[tri[ti]]), B = tr.TransformPoint(vv[tri[ti + 1]]), C = tr.TransformPoint(vv[tri[ti + 2]]); var gn = Vector3.Cross(B - A, C - A).normalized;
                        string vn = nn.Length == vv.Length ? tr.TransformDirection(nn[tri[ti]]).ToString("F2") : "-";
                        Debug.Log("[K]   " + tag + " kolmnurk " + h.collider.gameObject.name + " mat " + mat + " d " + h.distance.ToString("0.0") + " tipud " + A.ToString("F2") + " " + B.ToString("F2") + " " + C.ToString("F2") + " geom.n " + gn.ToString("F2") + " tipu n " + vn);
                    }
                }
            foreach (var kv in H) Debug.Log("[K]   " + tag + " kiir " + kv.Key + " ×" + kv.Value);
            // ilu 49: nähtav pind ilma füüsikata – kiir vs kõigi renderdajate kolmnurgad (ka põrkekehata võrgud); lähim tabamus = see, mida pildil näeb
            var rends = new System.Collections.Generic.List<(Renderer r, Vector3[] w, int[] t, int[] sub)>(); var unread = new System.Collections.Generic.List<string>();
            foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue; var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                bool any = false;
                for (int gx = 0; gx <= 6 && !any; gx++) for (int gy = 0; gy <= 8 && !any; gy++) if (mr.bounds.IntersectRay(cam.ViewportPointToRay(new Vector3(x0 + bw * gx / 6f, 1 - (y0 + bh * gy / 8f), 0)))) any = true;
                if (!any) continue;
                if (!mf.sharedMesh.isReadable) { float bdC; bool hC = mr.bounds.IntersectRay(cam.ViewportPointToRay(new Vector3(x0 + bw * .5f, 1 - (y0 + bh * .5f), 0)), out bdC); unread.Add((hC ? bdC : 9999f).ToString("0000.0") + " " + mr.gameObject.name + " (" + (mr.transform.parent != null ? mr.transform.parent.name : "-") + ", " + (mr.sharedMaterial != null ? mr.sharedMaterial.name : "?") + ", kast " + mr.bounds.center.ToString("F1") + " ± " + mr.bounds.extents.ToString("F1") + ")"); continue; } // ilu 55f: kõik, sorditakse keskkiire kastikauguse järgi // ilu 55b: loetamatu võrk (nt trepid?) – kiir läheb läbi, näha-rida võib näidata selle taga olevat
                var ms = mf.sharedMesh; var vv = ms.vertices; var w = new Vector3[vv.Length]; for (int i = 0; i < vv.Length; i++) w[i] = mr.transform.TransformPoint(vv[i]);
                var tt = ms.triangles; var sb = new int[tt.Length / 3]; int acc = 0, q = 0; for (int s2 = 0; s2 < ms.subMeshCount; s2++) { int ic = (int)ms.GetIndexCount(s2) / 3; for (int k = 0; k < ic && acc + k < sb.Length; k++) sb[acc + k] = s2; acc += ic; q++; }
                rends.Add((mr, w, tt, sb));
            }
            var V = new System.Collections.Generic.Dictionary<string, int>();
            for (int gx = 0; gx <= 6; gx++) for (int gy = 0; gy <= 8; gy++)
                {
                    var ray = cam.ViewportPointToRay(new Vector3(x0 + bw * gx / 6f, 1 - (y0 + bh * gy / 8f), 0)); float best = 1e9f; string who = "-";
                    foreach (var R in rends)
                    {
                        if (!R.r.bounds.IntersectRay(ray, out float bd) || bd > best) continue;
                        for (int i = 0; i + 2 < R.t.Length; i += 3)
                        {
                            Vector3 A = R.w[R.t[i]], e1 = R.w[R.t[i + 1]] - A, e2 = R.w[R.t[i + 2]] - A, pv = Vector3.Cross(ray.direction, e2); float det = Vector3.Dot(e1, pv); if (Mathf.Abs(det) < 1e-9f) continue;
                            float inv = 1 / det; var sv = ray.origin - A; float u = Vector3.Dot(sv, pv) * inv; if (u < 0 || u > 1) continue; var qv = Vector3.Cross(sv, e1); float w2 = Vector3.Dot(ray.direction, qv) * inv; if (w2 < 0 || u + w2 > 1) continue;
                            float dt = Vector3.Dot(e2, qv) * inv; if (dt <= .05f || dt >= best) continue;
                            int sm = R.sub[i / 3]; var mats = R.r.sharedMaterials; var mtl = sm < mats.Length ? mats[sm] : null; string mn = mtl != null ? mtl.name : "?";
                            if (Vector3.Dot(Vector3.Cross(e1, e2), ray.direction) * Mathf.Sign(R.r.transform.localToWorldMatrix.determinant) > 0 && !(mtl != null && mtl.HasProperty("_Cull") && mtl.GetFloat("_Cull") < .5f)) continue; // ilu 55: tagakülg ei paista (kärbitakse) → näha = päriselt nähtav
                            best = dt;
                            var fn = Vector3.Cross(e1, e2).normalized; who = R.r.gameObject.name + " (" + (R.r.transform.parent != null ? R.r.transform.parent.name : "-") + ") mat " + mn + " n " + fn.ToString("F1") + " kolmnurk " + A.ToString("F1") + " / " + (A + e1).ToString("F1") + " / " + (A + e2).ToString("F1");
                        }
                    }
                    string key = who + " d" + Mathf.RoundToInt(best); int c; V.TryGetValue(key, out c); V[key] = c + 1;
                }
            foreach (var kv in V) Debug.Log("[K]   " + tag + " näha " + kv.Key + " ×" + kv.Value);
            if (unread.Count > 0) { unread.Sort(System.StringComparer.Ordinal); Debug.Log("[K]   " + tag + " loetamatud võrgud alal (" + unread.Count + ", näha-kiir läheb läbi), keskkiirel kastini lähimad: " + string.Join(" | ", unread.GetRange(0, Mathf.Min(10, unread.Count)))); }
        }
        /// ilu 45: logi väikesed renderdajad (≤ 3 m) trepi joone ääres: nimi, materjal, kaugus, suurus – et leida ja eemaldada
        static void Naabrid(string tag, Vector3[] w, float r)
        {
            var L = new System.Collections.Generic.List<(float d, string s)>();
            foreach (var mr in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue; var b = mr.bounds; if (b.extents.magnitude > 3f) continue;
                string nm = mr.gameObject.name; if (nm.StartsWith("trepid") || nm.StartsWith("luuderohi") || nm.Contains("Klotsu") || mr is ParticleSystemRenderer) continue;
                float best = 1e9f;
                for (int i = 0; i + 1 < w.Length; i++) for (int q = 0; q <= 4; q++) { var p = Vector3.Lerp(w[i], w[i + 1], q / 4f); float d = Vector3.Distance(b.ClosestPoint(p), p); if (d < best) best = d; }
                if (best > r) continue;
                var pa = mr.transform.parent; string par = pa != null ? pa.name : "-";
                L.Add((best, nm + " (" + par + ") mat " + (mr.sharedMaterial != null ? mr.sharedMaterial.name : "-") + " d " + best.ToString("0.00") + " suurus " + b.size.x.ToString("0.0") + "×" + b.size.y.ToString("0.0") + "×" + b.size.z.ToString("0.0") + " @ " + b.center.ToString("F1")));
            }
            L.Sort((x, y) => x.d.CompareTo(y.d));
            Debug.Log("[K] naabrid " + tag + ": " + L.Count + " väikest asja ≤ " + r + " m");
            for (int i = 0; i < L.Count && i < 25; i++) Debug.Log("[K]   " + tag + " " + L[i].s);
        }
        // ilu 44d (-kseq taimed): taimede kontroll laadimisel (Kodu2.PlantWhy) → logi „taim valel kohal liik – põhjus: n“ + näidispildid
        // taim_i_enne (Kodu2.TaimedEnne: algsed kohad) ja taim_i_parast (nihutatud/eemaldatud); esimesena T12 lähim „tee keskel“.
        /// ilu 44e: kaamera koht, mis pole kalju/maja sees ja näeb sihti (enne kasipuud_T8 kaljuseinas): taga 5/4/3 m × külg ±3,5/0 × kõrgus 3,2/2,2/4,5
        static Vector3 FreeCam(Kodu2 k, Vector3 M, Vector3 u, Vector3 sd, Vector3 lk)
        {
            foreach (float b in new[] { 5f, 4f, 3f, 6.5f }) foreach (float sx in new[] { 3.5f, -3.5f, 0f, 2f, -2f }) foreach (float hy in new[] { 3.2f, 2.2f, 4.5f, 6f })
                    {
                        var cp = M - u * b + sd * sx + Vector3.up * hy;
                        if (CamOk(k, cp, lk)) return cp;
                    }
            return M - u * 2 + Vector3.up * 12;
        }
        /// ilu 45: kaamera vaba koht – mitte maa all, mitte kinnises kaljus (kiir ülalt ei taba enne punkti, sihist kaamerani ja tagasi puhas: seestpoolt ei taba tagaküljed)
        static bool CamOk(Kodu2 k, Vector3 cp, Vector3 lk)
        {
            if (k.M.GroundY(cp) > cp.y - .4f || Physics.CheckSphere(cp, .45f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.Raycast(cp + Vector3.up * 40, Vector3.down, out var h, 39.6f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) && h.point.y > cp.y + .2f) return false;
            if (Physics.Linecast(cp, lk, Kodu2.NoFence, QueryTriggerInteraction.Ignore) || Physics.Linecast(lk, cp, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) return false;
            foreach (var d in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                if (Physics.Raycast(cp + d * 1.2f, -d, 1.15f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) return false;
            if (!Env.Hide("kaamlahe"))
            {   // ilu 56r: kollaiderita detailid (poolpuitfassaadi talad, luuderohi) ≤ 1,5 m kaamerast – T1 värava alt-kaadris kaks diagonaalset latti üle pildi
                if (camRs == null) camRs = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
                foreach (var r in camRs) { if (r == null || !r.enabled) continue; var b = r.bounds; if (b.size.x < 12 && b.size.z < 12 && b.SqrDistance(cp) < 2.25f) { camWhy = r.name + " " + Mathf.Sqrt(b.SqrDistance(cp)).ToString("0.0") + " m"; return false; } }
            }
            return true;
        }
        static MeshRenderer[] camRs; static string camWhy;
        /// ilu 45: eelistatud koht; kui see on kalju/seina sees → otsi vaba vaade samast suunast
        static Vector3 CamPick(Kodu2 k, Vector3 pref, Vector3 lk)
        {
            camRs = null; camWhy = null; // ilu 56s: renderdajad iga kaadri jaoks uuesti (staatiline loend oli enne Kodu2 valmimist tehtud → kaamlahe ei mõjunud)
            if (CamOk(k, pref, lk)) return pref;
            if (camWhy != null) Debug.Log("[K] kaamera " + pref.ToString("F1") + " liiga lähedal: " + camWhy);
            var u = lk - pref; u.y = 0; if (u.sqrMagnitude < .01f) u = Vector3.forward; u.Normalize(); var sd = new Vector3(-u.z, 0, u.x);
            return FreeCam(k, lk, u, sd, lk);
        }
        IEnumerator TaimedPildid(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid"));
            app.Busy = true; var k = app.Home2(); var cam = CamRig.I; var K = FindAnyObjectByType<Klotsu>();
            if (k == null || !k.Ok || K == null) { Debug.LogError("[K] kodu2 ei laadinud"); yield break; }
            Hud.I.Show(Hud.I.Play); Env.I.Preset("kuldne", true); yield return Settle(10);
            var ber = FindAnyObjectByType<Beriti>(); if (ber != null) ber.gameObject.SetActive(false);
            int bad = 0; foreach (var kv in k.taimVale) { bad += kv.Value; Debug.Log("[K] taim valel kohal " + kv.Key + ": " + kv.Value); }
            Debug.Log("[K] taim valel kohal " + bad + " (nihutatud " + k.taimNihut + ", ära " + k.taimAra + ", korras " + k.taimOk + ")");
            if (k.TaimFixN > 0) { File.WriteAllText(Path.Combine(dir, "taimed.json"), k.TaimFixJson()); Debug.Log("[K] taimed.json kirjutatud (" + k.TaimFixN + " parandust) → kopeeri Assets/Resources/Kodu2/taimed.json"); }
            var ord = new System.Collections.Generic.List<int>(); for (int i = 0; i < k.taimNaide.Count; i++) ord.Add(i);
            Vector3 t12 = Vector3.zero; var W = k.TrepiW(); if (W.ContainsKey(12)) t12 = W[12][W[12].Length / 2];
            int best = -1; float bd = 400;
            for (int i = 0; i < k.taimNaide.Count; i++) { if (!k.taimNaideW[i].Contains("tee keskel")) continue; float d = (k.taimNaide[i][0] - t12).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            if (best >= 0) { ord.Remove(best); ord.Insert(0, best); }
            int n = 0;
            foreach (int i in ord)
            {
                if (n >= 8) break; var c = k.taimNaide[i][0]; var c2 = k.taimNaide[i][1]; var mid = (c + c2) * .5f;
                Vector3 cp = mid + new Vector3(4, 3, 4);
                for (int a = 0; a < 8; a++)
                {
                    float an = a * Mathf.PI / 4; var q = mid + new Vector3(Mathf.Cos(an) * 4.5f, 3f, Mathf.Sin(an) * 4.5f);
                    if (q.y > k.Ground(q) + 1 && !Physics.Linecast(q, mid + Vector3.up * .4f, Kodu2.NoTerrain, QueryTriggerInteraction.Ignore)) { cp = q; break; }
                }
                var lk = mid + Vector3.up * .3f; Debug.Log("[K] taim_" + n + ": " + k.taimNaideW[i] + " @ " + c.ToString("0.0"));
                var kp = mid + (mid - cp).normalized * 3f; kp.y = k.Ground(new Vector3(kp.x, mid.y + .5f, kp.z)); K.Teleport(kp, 0); yield return Settle(2);
                Kodu2.TaimedEnne = true; cam.Shot(q => cp, q => lk, 55); yield return Settle(8); yield return ShotEof("taim_" + n + "_enne");
                Kodu2.TaimedEnne = false; yield return Settle(4); yield return ShotEof("taim_" + n + "_parast");
                n++;
            }
            Kodu2.TaimedEnne = false;
            cam.Film = false; cam.Follow(K.transform); cam.SetView(0); yield return Settle(2);
            if (ber != null) ber.gameObject.SetActive(true);
        }
        // ilu 44b (-kseq trepiotsad): iga trepi (41) alumine ja ülemine ots – pilt küljelt-ülalt + Kodu2.OtsKontroll (Walk() üleujutus 6 m: lahtine < 3 m², õhus, algab veest)
        // + ääriseta avatud servad trepi kaupa; lõpus „trepiotsad korras x/82“, „trepp veest n“, „ääris puudu“ kokku.
        /// ilu 57zf/57zg/57zh: otsa kaamera 5–8 m kauguselt, väljast ja ülevalt. Sobib, kui kaamera ei ole seina sees ja vaade sihini on vaba (kiir mõlemas suunas – seina tagakülg).
        /// 57zh: luuderohi, läbikäigu vooder ja trepiäärise tõke ei loe (57zg: 14× „parim -1/5“); kui küljelt vaba kohta pole → otse ülevalt (10…4 m), siis trepi teljel taga ja kõrgel
        static bool OkHit(Collider c) { var n = c.name; return n.StartsWith("luuderohi") || n.StartsWith("labikaik") || n.StartsWith("Prop_Vine") || c.gameObject.layer == Kodu2.FenceLayer; }
        static string blk; // ilu 57zh2: viimane takistus (logisse)
        /// vaba vaade a → b; 2 m sihist lähemal olevaid tabamusi ei loe (57zh: 10× „-1/5“ – sihi ümber oli alati midagi: maastikuvõrgu kaamerakest trepil, käsipuu, made)
        static bool Vaba(Vector3 a, Vector3 b)
        {
            var d = b - a; float L = d.magnitude; if (L < .01f) return true;
            foreach (var h in Physics.RaycastAll(a, d / L, L, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) if (!OkHit(h.collider) && L - h.distance > 2f) { blk = h.collider.name; return false; }
            foreach (var h in Physics.RaycastAll(b, -d / L, L, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) if (!OkHit(h.collider) && h.distance > 2f) { blk = h.collider.name; return false; }
            return true;
        }
        static bool Sees(Vector3 p) { foreach (var c in Physics.OverlapSphere(p, .5f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) if (!OkHit(c)) return true; return false; }
        static Vector3 OtsKaamera(Vector3 E, Vector3 u, Vector3 lk, bool alt)
        {
            var sd = new Vector3(-u.z, 0, u.x); var hs = alt ? new[] { -2.5f, -1.5f, -3.5f, 0f, 1.5f } : new[] { 3f, 4.5f, 2f, 6f, 8f };
            var tg = new[] { E + Vector3.up * .8f, lk + Vector3.up * .5f, E + u * .6f + sd * 1.2f + Vector3.up * .5f, E + u * .6f - sd * 1.2f + Vector3.up * .5f, E - u * 1f + Vector3.up * 1f }; // 57zh: põhisiht = ots ise 0,8 m astmest (lk võis olla nõlva/torni sees → alati „-1/5“)
            Vector3 best = Vector3.zero; int bestSc = -1;
            var dirs = new System.Collections.Generic.List<Vector3>(); foreach (float ad in new[] { 0f, 180f, 30f, 150f, -30f, -150f, 60f, 120f, -60f, -120f, 90f, -90f }) { float a = ad * Mathf.Deg2Rad; dirs.Add((sd * Mathf.Cos(a) + u * Mathf.Sin(a)).normalized); } // 57zj: kõik 12 suunda (enne trepi poolt ei vaadatud – T17 alus torni ees, T14 seina ees)
            foreach (float h in hs) foreach (float dist in new[] { 7f, 6f, 5f, 8f }) foreach (var dir in dirs)
                    {
                        var cp = E + dir * dist + (Vector3.Dot(dir, u) > -.3f ? u * (alt ? 2f : 1f) : Vector3.zero) + Vector3.up * h;
                        if (Sees(cp) || !Vaba(cp, tg[0])) continue; // keskne siht peab paistma
                        int sc = 0; foreach (var q in tg) if (Vaba(cp, q)) sc++;
                        if (sc == tg.Length) return cp;
                        if (sc > bestSc) { bestSc = sc; best = cp; }
                    }
            if (bestSc >= 3) return best;
            foreach (float h in new[] { 10f, 8f, 6f, 4f }) { var cp = lk + u * .3f + sd * .4f + Vector3.up * h; if (!Sees(cp) && Vaba(cp, tg[0])) { Debug.Log("[K] otsakaamera: ülevalt " + h + " m"); return cp; } }
            foreach (float h in new[] { 4f, 6f, 3f }) { var cp = E - u * 3f + Vector3.up * h; if (!Sees(cp) && Vaba(cp, tg[0])) { Debug.Log("[K] otsakaamera: trepi teljel taga " + h + " m"); return cp; } }
            {   // ilu 57zk (robot 57zj: T17 alus „-1/5“, ülevalt-varu kadus – 4…10 m kõrgusel torni katus/müür): otse ülevalt lae alt – kiir üles otsast, kaamera 0,4 m esimesest takistusest allpool (≤ 8 m)
                var o = E + Vector3.up * .8f; float lim = 8.4f; string who = "taevas";
                foreach (var hh in Physics.RaycastAll(o, Vector3.up, 8.4f, ~0, QueryTriggerInteraction.Ignore)) if (!OkHit(hh.collider) && hh.distance < lim) { lim = hh.distance; who = hh.collider.name; }
                if (lim > 1.2f) { var cp = o + Vector3.up * (Mathf.Min(8f, lim - .4f)) - u * .25f; Debug.Log("[K] otsakaamera: otse ülevalt " + (cp.y - E.y).ToString("0.0") + " m (lagi " + who + ", parim suund " + bestSc + "/5, viimati ees " + blk + ")"); return cp; }
            }
            Debug.Log("[K] otsakaamera: vaba kohta ei leitud (parim " + bestSc + "/5, viimati ees " + blk + ")");
            return bestSc >= 0 ? best : lk + Vector3.up * 8f;
        }
        /// ilu 58 (O-257): -kseq trepilahendaja [-klahendaja_max 360] [-klahendaja_ots "T12 ots"] → <kapture>/lahendaja/trepiparandused.json + lahendaja_logi.txt + pildid/lahendaja_*.jpg
        /// (json → Assets/Resources/Kodu2/trepiparandused.json; mäng ehitab laadimisel, -kpeida trepilahendaja peidab)
        /// ilu 58h (disain 23.11: Otti trepileht – iga trepi kohta algus, kesk, lõpp): -kseq trepikesk → <kaust>/trepikesk/
        /// trepikesk_Tn_kylg (trepi keskpunkt kõrvalt: ~6 m eemal, 3 m kõrgemal, pikal trepil kaugemal, et kogu trepp mahuks), trepikesk_Tn_silm (keskelt Klotsu silmade kõrguselt mööda trepijoont üles),
        /// trepikesk_Tn_alus_kylg / _ots_kylg (otsad samast kõrvalvaatest). Kaamera pool = see, kust vaatejoon on vaba ja kaamera pole maa sees.
        IEnumerator TrepiKesk(App app)
        {
            var od = Path.Combine(dir, "trepikesk"); Directory.CreateDirectory(od);
            app.Busy = true; var k = app.Home2(); var cam = CamRig.I; var K = FindAnyObjectByType<Klotsu>();
            if (k == null || !k.Ok) { Debug.LogError("[K] kodu2 ei laadinud"); yield break; }
            Hud.I.Show(Hud.I.Play); Env.I.Preset("kuldne", true); yield return Settle(10);
            var ber = FindAnyObjectByType<Beriti>(); if (ber != null) ber.gameObject.SetActive(false);
            if (K != null) { K.gameObject.SetActive(false); yield return Settle(2); } // Klotsu kaadrist välja
            var W = k.TrepiW(); var keys = new System.Collections.Generic.List<int>(W.Keys); keys.Sort(); int nP = 0;
            System.Func<Vector3, Vector3, float, float, Vector3> side = (c, ud, dist, up) =>
            {   // kõrvalkaamera: mõlemad pooled + kaldu ette/taha, esimene vaba vaatejoonega ja maa kohal
                var sd = new Vector3(-ud.z, 0, ud.x); Vector3 best = c + sd * dist + Vector3.up * up; int bestS = -1;
                foreach (float ang in new[] { 0f, 25f, -25f, 50f, -50f })
                    foreach (int sg in new[] { 1, -1 })
                    {
                        var dv = Quaternion.Euler(0, ang, 0) * (sd * sg); var cp = c + dv * dist + Vector3.up * up; float gy = k.M.GroundY(cp); int sc = 0;
                        if (gy > cp.y - .5f) { cp.y = gy + 1.8f; sc++; }
                        if (Physics.Linecast(cp, c + Vector3.up * .5f, out RaycastHit hh) && hh.distance < dist * .85f) sc += 2;
                        if (bestS < 0 || sc < bestS) { bestS = sc; best = cp; } if (sc == 0) return cp;
                    }
                return best;
            };
            foreach (int t in keys)
            {
                var w = W[t]; if (w.Length < 2) continue; float tot = 0; for (int j = 0; j + 1 < w.Length; j++) tot += Vector3.Distance(w[j], w[j + 1]);
                System.Func<float, Vector3> at = s0 => { float acc = 0; for (int j = 0; j + 1 < w.Length; j++) { float L = Vector3.Distance(w[j], w[j + 1]); if (acc + L >= s0 || j + 2 == w.Length) return Vector3.Lerp(w[j], w[j + 1], Mathf.Clamp01((s0 - acc) / Mathf.Max(1e-3f, L))); acc += L; } return w[w.Length - 1]; };
                var c = at(tot * .5f); var c0 = at(Mathf.Max(0, tot * .5f - 1f)); var c1 = at(Mathf.Min(tot, tot * .5f + 1f)); var ud = c1 - c0; ud.y = 0; ud = ud.sqrMagnitude > 1e-4f ? ud.normalized : Vector3.forward;
                var lo = w[0]; var hi = w[w.Length - 1]; var bb = new Bounds(w[0], Vector3.zero); foreach (var p in w) bb.Encapsulate(p);
                float dist = Mathf.Max(6f, Mathf.Max(bb.size.x, bb.size.z) * .75f); var lk = bb.center + Vector3.up * .5f;
                var cp = side(bb.center, ud, dist, 3f + Mathf.Max(0, dist - 6f) * .3f); cam.Shot(q => cp, q => lk, 60); yield return Settle(10);
                yield return ShotTo(od, "trepikesk_T" + t + "_kylg"); nP++;
                // silmade kõrguselt mööda trepijoont üles (madalamast otsast kõrgema poole)
                bool upFwd = hi.y >= lo.y; float s1 = upFwd ? Mathf.Min(tot, tot * .5f + 5f) : Mathf.Max(0, tot * .5f - 5f); float s0 = upFwd ? Mathf.Max(0, tot * .5f - 1.2f) : Mathf.Min(tot, tot * .5f + 1.2f);
                var e0 = at(s0); e0.y = k.Ground(new Vector3(e0.x, e0.y + .5f, e0.z)) + 1.45f; var e1 = at(s1); e1.y = k.Ground(new Vector3(e1.x, e1.y + .5f, e1.z)) + 1.2f;
                cam.Shot(q => e0, q => e1, 70); yield return Settle(10); yield return ShotTo(od, "trepikesk_T" + t + "_silm"); nP++;
                for (int end = 0; end < 2; end++)
                {   // otsad samast kõrvalvaatest
                    var E = end == 0 ? w[0] : w[w.Length - 1]; var P = end == 0 ? w[1] : w[w.Length - 2]; var u = E - P; u.y = 0; u = u.sqrMagnitude > 1e-4f ? u.normalized : Vector3.forward;
                    var lkE = E + u * 1f + Vector3.up * .5f; var cpE = side(E + u * 1f, u, 6f, 3f); cam.Shot(q => cpE, q => lkE, 60); yield return Settle(8);
                    yield return ShotTo(od, "trepikesk_T" + t + (end == 0 ? "_alus" : "_ots") + "_kylg"); nP++;
                }
            }
            Debug.Log("[K] trepikesk valmis: " + keys.Count + " treppi, " + nP + " pilti → " + od);
        }
        /// O-259 etapp 1: telefoni aluse mõõtmine PÄRIS ajaga (virtuaalne kell välja) – alus = alus-saar (Klotsu käib ringi), alusvana = Kodusaar 2 (kaamera tiirleb, võrdluseks; -kluba alus = sama alusega).
        /// -kmin 5 (minutid). Välja: alus/alus.json (kokkuvõte + read sekundi kaupa), alus/alus_1..3.jpg
        /// saar3moot (O-259 etapp 4) = sama mõõtmine Kodusaar 2 klotsidest saarel (Klotsu käib App.S3Loop ringi) → saar3/alus.json, saar3/alus_1..3.jpg
        IEnumerator AlusMoot(App app, bool vana, bool s3 = false)
        {
            Time.captureFramerate = 0; var od = Path.Combine(dir, s3 ? "saar3" : "alus"); Directory.CreateDirectory(od);
            float min = 5; var a = Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-kmin") float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out min);
            Hud.I.Show(Hud.I.Play); Alus.SetIdle(false); yield return null;
            float t0 = Time.realtimeSinceStartup; float loadS;
            if (vana) { app.Busy = true; var k = app.Home2(); loadS = Kodu2.LoadSeconds > 0 ? Kodu2.LoadSeconds : Time.realtimeSinceStartup - t0; if (k == null || !k.Ok) { Debug.LogError("[K] alusvana: kodu2 ei laadinud"); yield break; } }
            else if (s3) { if (app.Saar3Scene() == null) { Debug.LogError("[K] saar3moot: kaart puudub"); yield break; } loadS = Time.realtimeSinceStartup - t0; app.AlusAuto = true; }
            else { app.AlusScene(); loadS = Time.realtimeSinceStartup - t0; app.AlusAuto = true; }
            Mootja.Show(true); yield return new WaitForSecondsRealtime(3);
            var cam = CamRig.I; int shot = 0; float total = min * 60;
            System.Action<float> tick = t => { if (vana && cam != null) cam.Yaw += Time.unscaledDeltaTime * 6; if (shot < 3 && t > (shot == 0 ? 10 : shot == 1 ? total * .5f : total - 5)) { shot++; StartCoroutine(ShotTo(od, "alus_" + shot)); } };
            yield return Mootja.I.Record(total, Path.Combine(od, "alus.json"), vana ? "Kodusaar 2 (vana)" : s3 ? "Kodusaar 2 klotsidest (saar3)" : "alus-saar", loadS, tick);
            app.AlusAuto = false; app.Busy = false;
        }
        /// O-262 koormustest: Lohesaar (~600 m). Pildid lohesaar/: ylalt.jpg (udu ära, kõik tükid lihtsana), p1..p9_<piirkond>.jpg (mängija kõrguselt, udu sees).
        /// Siis mõõtmine PÄRIS ajaga -kmin (vaikimisi 5): Klotsu jookseb ringteed; 50–80 % ajast „lend“ (kaamera 60 m kõrgusel 25 m/s ringiga üle saare).
        /// Välja: lohesaar/alus.json (Mootja) + lohesaar/lohesaar.json (ehitus, kolmnurgad, tükid, ringtee, lennu ajal halvim) + alus_1..3.jpg
        /// 26.11 Gemini-näidis: Klotsu küla plats Gemini pildi 3 vaatest (püstine pilt), päev / kuldne tund / kuldne + teravussügavus; FPS iga vaate kohta
        IEnumerator LoheNaidis(App app)
        {
            Time.captureFramerate = 0; var od = Path.Combine(dir, "naidis"); Directory.CreateDirectory(od); var ci = System.Globalization.CultureInfo.InvariantCulture;
            Hud.I.Show(Hud.I.Play); Alus.SetIdle(false); yield return null;
            var s = app.LohesaarScene(); if (s == null) yield break; app.Busy = true; var cam = CamRig.I; yield return Settle(30); Hud.I.Show(); Hud.I.Hint(""); Hud.I.Sub(""); Hud.I.SetTitleText("");
            var g = Lohesaar.KYLA_PLATS; var lk = new Vector3(g.x + 1.5f, Lohesaar.H(g.x, g.y) + 4f, g.y + 5f); var cp = lk + new Vector3(-2f, 10f, -25f);
            var K = FindAnyObjectByType<Klotsu>(); if (K != null) K.Teleport(new Vector3(g.x - 1.2f, Lohesaar.H(g.x - 1.2f, g.y - 3.2f), g.y - 3.2f), 30);
            var sb = new System.Text.StringBuilder();
            string[] nm = { "naidis_1_paev", "naidis_2_kuldne", "naidis_3_kuldne_svk" }; float[] hr = { Env.Ilme == 2 ? 17.0f : 16.0f, 16.7f, 16.7f }; // 27.11: päev = mängu kellaaeg
            for (int v = 0; v < nm.Length; v++)
            {
                Env.I.Hour = Env.I.HourTarget = hr[v]; Look.I.Gemini(v >= 1);
                Alus.Scene = v < 1; Look.I.SetQuality(Look.I.Quality); // kuldne vaade: täis järeltöötlus (bloom, vinjett, SSAO; telefoni „alus“ lülitab need Lohesaarel välja) Look.I.DofOn = v == 2; Look.I.FocusDist = Vector3.Distance(cp, lk); Look.I.Aperture = 4f; Look.I.FocalLen = 60;
                s.UpdateLod(cp); cam.Shot(q => cp, q => lk, 42); yield return Settle(40);
                float sum = 0; int n = 0; while (n < 90) { sum += Time.unscaledDeltaTime; n++; yield return null; }
                sb.Append(nm[v]).Append(" FPS ").Append((n / sum).ToString("0.0", ci)).Append('\n'); yield return ShotTo(od, nm[v]);
            }
            File.WriteAllText(Path.Combine(od, "naidis.txt"), sb.ToString()); Debug.Log("[K] näidis: " + sb.ToString().Replace('\n', ' '));
        }
        /// Ott 29.11 Kuressaare proov: ülaltvaade + Raekoja plats, tänav, linnus, Lossipark, Laurentiuse kirik, mängukaamera; FPS ja kolmnurgad → kures/kures.txt
        IEnumerator KuresPildid(App app)
        {
            Time.captureFramerate = 0; var od = Path.Combine(dir, "kures"); Directory.CreateDirectory(od); var ci = System.Globalization.CultureInfo.InvariantCulture;
            Hud.I.Show(Hud.I.Play); Alus.SetIdle(false); yield return null;
            float t0 = Time.realtimeSinceStartup; var s = app.KuresScene(); float loadS = Time.realtimeSinceStartup - t0; if (s == null) yield break;
            app.Busy = true; var cam = CamRig.I; yield return Settle(20);
            var sb = new System.Text.StringBuilder(); sb.Append("laadimine ").Append(loadS.ToString("0.0", ci)).Append(" s, hooneid ").Append(s.Houses).Append(", puid ").Append(s.Trees).Append(", lähitükke ").Append(s.Chunks).Append(", kolmnurki lähedal ").Append(s.Tris).Append(" + kaugel ").Append(s.FarTris).Append('\n');
            // mängukaamera (nagu telefonis): Klotsu Raekoja platsil
            Hud.I.Show(Hud.I.Play); yield return Settle(40);
            { float sum = 0; int n = 0; while (n < 90) { sum += Time.unscaledDeltaTime; n++; yield return null; } sb.Append("mang FPS ").Append((n / sum).ToString("0.0", ci)).Append(" nähtavaid tükke ").Append(s.Visible).Append('\n'); }
            yield return ShotTo(od, "k0_mang");
            if (Env.On("talvpilt")) { var lu = KAtlas.Cell(KC.LehtKevad); Shader.SetGlobalVector("_KLehtUV", new Vector4(lu.xMin, lu.yMin, lu.xMax, lu.yMax)); Shader.SetGlobalVector("_KHooaeg", new Vector4(0, 1, 0, 0)); }   // 13.12 pildid talves
            Hud.I.Show(); Hud.I.Hint(""); Hud.I.Sub(""); Hud.I.SetTitleText("");
            var V = new System.Collections.Generic.List<object[]> {
                new object[] { "k1_plats", new Vector3(-95, 38, -45), new Vector3(-25, 4, 35), 50f },
                new object[] { "k2_plats_maast", new Vector3(-38, 3.3f, -12), new Vector3(-28, 5, 50), 60f },
                new object[] { "k3_linnus", new Vector3(-215, 70, -470), new Vector3(-357, 4, -651), 55f },
                new object[] { "k4_lossipark", new Vector3(-290, 6, -470), new Vector3(-350, 6, -600), 60f },
                new object[] { "k5_kirik", new Vector3(10, 30, 20), new Vector3(75, 8, 117), 55f },
                new object[] { "k6_linn_kaugelt", new Vector3(250, 120, -300), new Vector3(-80, 0, -60), 55f },
                new object[] { "k7_raekoda", new Vector3(-22, 4.4f, 30), new Vector3(0, 7, 0), 55f },
                new object[] { "k8_vaekoda", new Vector3(-14, 4.2f, 22), new Vector3(-31, 7, 59), 55f } };
            // 30.11 majade stiilid lähedalt: puumaja, krohvitud kivimaja (vanalinn), paemaja, korterelamu
            { Vector3 nc, nl; var st = new[] { 1, 0, 2, 3, 1, 1 }; var pt = new[] { new Vector2(250, -250), new Vector2(-60, 60), new Vector2(-150, -100), new Vector2(300, 200), new Vector2(-500, 150), new Vector2(150, 450) }; var nm = new[] { "m1_puumaja", "m2_kivimaja", "m3_paemaja", "m4_korter", "m5_puumaja2", "m6_puumaja3" };
              for (int q = 0; q < st.Length; q++) if (s.Naide(st[q], pt[q], out nc, out nl)) { V.Add(new object[] { nm[q], nc, nl, 55f }); if (q == 1 && Env.On("silu")) { var sbS = new System.Text.StringBuilder("[K] silu m2 cam " + nc + " look " + nl); var c2 = new Vector2(nc.x, nc.z); foreach (var d in s.Detailid) { var dp = d.line != null && d.line.Length > 0 ? d.line[0] : d.p; if ((dp - c2).magnitude < 40) sbS.Append(" | det k" + d.k + " " + dp + (d.line != null ? " n" + d.line.Length : "") + " a" + d.a); } foreach (var h in s.Hooned) if ((new Vector2(h.ocx, h.ocz) - c2).magnitude < 40) sbS.Append(" | maja " + h.id + " " + h.t + " c(" + h.ocx.ToString("0") + "," + h.ocz.ToString("0") + ") " + h.oL.ToString("0.0") + "x" + h.oW.ToString("0.0") + " h" + h.h); Debug.Log(sbS.ToString()); }
                    if (q == 1) V.Add(new object[] { nm[q] + "_ylalt", nc + (nc - nl).normalized * 10 + Vector3.up * 30, nl + (nl - nc) * .8f, 60f }); } }
            { Vector3 tc, tl; if (s.TeeNaide(Kures.K_ASFALT, true, new Vector2(60, 250), out tc, out tl)) V.Add(new object[] { "t1_tanav_konnitee", tc, tl, 60f }); if (s.TeeNaide(Kures.K_MUNAKIVI, false, new Vector2(-20, 60), out tc, out tl)) V.Add(new object[] { "t2_munakivi", tc, tl, 60f }); if (s.TeeNaide(Kures.K_KRUUS, false, new Vector2(300, -300), out tc, out tl)) V.Add(new object[] { "t3_kruus", tc, tl, 60f }); if (s.TeeNaide(Kures.K_PLAAT, false, new Vector2(0, 100), out tc, out tl)) V.Add(new object[] { "t4_plaat", tc, tl, 60f }); }
            {   // 01.12 -kvaated fail.json: [{"n":nimi,"c":[x,y,z],"l":[x,y,z],"f":fov}] – kaldfotoga sama kaamera (vordlus.py)
                var ar = Environment.GetCommandLineArgs(); for (int q = 0; q + 1 < ar.Length; q++) if (ar[q] == "-kvaated" && File.Exists(ar[q + 1]))
                    {
                        var jl = Json.Parse(File.ReadAllText(ar[q + 1])) as System.Collections.Generic.List<object>;
                        foreach (var e in jl) { var c = Json.Fa(e, "c"); var l = Json.Fa(e, "l"); V.Add(new object[] { "v_" + Json.S(e, "n"), new Vector3(c[0], c[1], c[2]), new Vector3(l[0], l[1], l[2]), Json.F(e, "f", 30) }); }
                    }
            }
            {   // 30.11 -kmaja x,z: konkreetne maja nelja nurga alt + ülalt (soov: pilt konkreetsest majast)
                var ar = Environment.GetCommandLineArgs(); for (int q = 0; q + 1 < ar.Length; q++) if (ar[q] == "-kmaja")
                    {
                        var xz = ar[q + 1].Split(','); float mx = float.Parse(xz[0], System.Globalization.CultureInfo.InvariantCulture), mz = float.Parse(xz[1], System.Globalization.CultureInfo.InvariantCulture);
                        var c = new Vector3(mx, s.Ground(new Vector3(mx, 0, mz)), mz);
                        float[] az = { 32, 69, 170, 267 }; if (xz.Length > 2) { az = new float[xz.Length - 2]; for (int k = 2; k < xz.Length; k++) az[k - 2] = float.Parse(xz[k], System.Globalization.CultureInfo.InvariantCulture); }
                        for (int k = 0; k < az.Length; k++)
                        {
                            float an = az[k] * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an));
                            var cp = c + dir * 15; cp.y = s.Ground(cp) + 3.2f; V.Add(new object[] { "maja_maast_" + (int)az[k], cp, c + Vector3.up * 2.8f, 60f });
                            V.Add(new object[] { "maja_kald_" + (int)az[k], c + dir * 42 + Vector3.up * 40, c + Vector3.up * 2, 40f }); // nagu Maa-ameti kaldfoto
                        }
                    }
            }
            V.Add(new object[] { "v1_vanalinn_ylalt", new Vector3(-10, 230, -45), new Vector3(-10, 0, 15), 50f }); // 30.11 võrdlus ortofotoga
            { Vector3 nc, nl; if (s.DetNaide(4, new Vector2(-20, 60), out nc, out nl)) V.Add(new object[] { "d1_poesilt", nc, nl, 55f }); if (s.DetNaide(4, new Vector2(60, 150), out nc, out nl)) V.Add(new object[] { "d2_poesilt", nc, nl, 55f }); if (s.DetNaide(1, new Vector2(-30, 30), out nc, out nl)) V.Add(new object[] { "d3_pink", nc, nl, 55f }); if (s.DetNaide(6, new Vector2(0, 0), out nc, out nl)) V.Add(new object[] { "d4_sebra", nc + Vector3.up * 3, nl, 55f }); }
            // 30.11 saare servad: iga väljamõeldud kalda punkti juurde merelt (45 m kõrgelt) ja kaldalt maapinna kõrguselt
            foreach (var kv in s.Vaated)
            {
                var c = new Vector3(kv.Value.x, 0, kv.Value.y); var o = new Vector3(c.x - s.Center.x, 0, c.z - s.Center.y).normalized;
                V.Add(new object[] { "r_" + kv.Key + "_merelt", c + o * 190 + Vector3.up * 45, c - o * 120, 55f });
                var g = c - o * 45; g.y = s.Ground(g) + 3.2f; var lk = c + o * 60 + Vector3.Cross(Vector3.up, o) * 25; lk.y = 2;
                V.Add(new object[] { "r_" + kv.Key + "_kaldalt", g, lk, 60f });
            }
            foreach (var v in V)
            {
                var cp = (Vector3)v[1]; var lk = (Vector3)v[2]; s.UpdateLod(cp); cam.Shot(q => cp, q => lk, (float)v[3]); yield return Settle(12);
                float sum = 0; int n = 0; while (n < 30) { sum += Time.unscaledDeltaTime; n++; yield return null; }
                sb.Append(v[0]).Append(" FPS ").Append((n / sum).ToString("0.0", ci)).Append(" tükke ").Append(s.Visible).Append(" + kaug ").Append(s.VisibleFar).Append('\n'); yield return ShotTo(od, (string)v[0]);
            }
            // ülalt: udu ära, kõik tükid
            bool fog = RenderSettings.fog; float fc = cam.Cam.farClipPlane; RenderSettings.fog = false; cam.Cam.farClipPlane = 9000; s.ShowAll = true; s.UpdateLod(Vector3.zero);
            var cpU = new Vector3(s.Center.x, s.Extent * 2.1f, s.Center.y - s.Extent * 1.15f); var lkU = new Vector3(s.Center.x, 0, s.Center.y + s.Extent * .05f); cam.Shot(q => cpU, q => lkU, 50); yield return Settle(10); yield return ShotTo(od, "k9_ylalt");
            var cpU2 = new Vector3(s.Center.x, s.Extent * 2.9f, s.Center.y + 1); var lkU2 = new Vector3(s.Center.x, 0, s.Center.y); cam.Shot(q => cpU2, q => lkU2, 50); yield return Settle(10); yield return ShotTo(od, "k9_otse_ylalt");
            RenderSettings.fog = fog; cam.Cam.farClipPlane = fc; s.ShowAll = false;
            File.WriteAllText(Path.Combine(od, "kures.txt"), sb.ToString()); Debug.Log("[K] kures: " + sb.ToString().Replace('\n', ' '));
        }
        /// O-288 Kuressaare esimene päev: robot mängib loo algusest õhtuni → kureslugu/lugu.json, pildid iga sammu juures
        IEnumerator KuresLuguRobot(App app)
        {
            Time.captureFramerate = 0; var od = Path.Combine(dir, "kureslugu"); Directory.CreateDirectory(od); var ci = System.Globalization.CultureInfo.InvariantCulture;
            Hud.I.Show(Hud.I.Play); Alus.SetIdle(false); yield return null; float t0 = Time.realtimeSinceStartup; app.KuresScene(); float loadS = Time.realtimeSinceStartup - t0; var v = KuresLugu.I; if (v == null) { Debug.LogError("[K] kureslugu: lugu puudub"); yield break; } if (CamRig.I != null) CamRig.I.MootNulli();
            float tEnd = Time.time + 900, sec = 0, worst = 0, minFps = 999, aeglaneT = 0; int fr = 0, slow = 0, nr = 0; string minAt = "", slowAt = "";
            while (!v.Done && Time.time < tEnd)
            {
                if (v.ShotReq != null) { var s = v.ShotReq; v.ShotReq = null; yield return ShotTo(od, (nr++).ToString("00") + "_" + s); sec = 0; fr = 0; aeglaneT = Time.time + .3f; }
                yield return null; float dt = Time.unscaledDeltaTime; if (Time.time < aeglaneT || Time.time - v.T0 < 4 || Hud.I.FadeV > .95f) { sec = 0; fr = 0; continue; } sec += dt; fr++; worst = Mathf.Max(worst, dt); if (dt > .05f) { slow++; if (slow < 12) slowAt += v.Samm + " " + (dt * 1000).ToString("0") + " ms @" + (Time.time - v.T0).ToString("0", ci) + "; "; }
                if (sec >= 1) { float f = fr / sec; if (f < minFps) { minFps = f; minAt = v.Samm + " " + (Time.time - v.T0).ToString("0", ci) + " s"; } if (f < 26 && Env.On("aeglane")) { var m9 = Mootja.I; var c9 = CamRig.I.Cam.transform; Debug.Log("[K] aeglane " + f.ToString("0.0", ci) + " " + v.Samm + " " + (Time.time - v.T0).ToString("0", ci) + " s, kaamera " + c9.position.ToString("F0") + " suund " + c9.eulerAngles.y.ToString("0") + (m9 != null ? ", tris " + m9.Tris + " kutsed " + m9.Calls : "")); } sec = 0; fr = 0; }
            }
            yield return ShotTo(od, "lopp"); string Q(string s) { return "\"" + s.Replace("\"", "'") + "\""; }
            bool ok = v.Done && v.Kinni == 0 && v.TeePuudu == 0 && minFps > 20; var js = "{\n  \"valmis\": " + (v.Done ? "true" : "false") + ",\n  \"tulemus\": " + Q(ok ? "OK" : "PROBLEEM") + ",\n  \"samm\": " + Q(v.Samm) + ",\n  \"laadimine_s\": " + loadS.ToString("0.0", ci) + ",\n  \"kinni\": " + v.Kinni + ",\n  \"tee_puudu\": " + v.TeePuudu + ",\n  \"tee_otsing_max_ms\": " + v.MaxOtsing.ToString("0", ci) + ",\n  \"min_fps\": " + minFps.ToString("0.0", ci) + ",\n  \"min_fps_kus\": " + Q(minAt) + ",\n  \"kaadreid_yle_50ms\": " + slow + ",\n  \"aeglased\": " + Q(slowAt) + ",\n  \"fookus\": " + Fookus.Span.ToString("0.00", ci) + ",\n  \"kaamera\": " + Q(CamRig.I != null ? CamRig.I.MootKokku() : "-") + ",\n  \"tegevusi\": " + Q(ElavKokku()) + /* O-312 */ ",\n  \"ajad_s\": {" + string.Join(", ", v.Times.Select(kv => Q(kv.Key) + ": " + kv.Value.ToString("0", ci)).ToArray()) + "},\n  \"vead\": [" + string.Join(", ", v.Vigu.Select(Q).ToArray()) + "],\n  \"laused\": [\n    " + string.Join(",\n    ", v.Log.Select(Q).ToArray()) + "\n  ]\n}\n";
            File.WriteAllText(Path.Combine(od, "lugu.json"), js); Debug.Log("[K] kureslugu " + (ok ? "OK" : "PROBLEEM") + " samm " + v.Samm); KuresLugu.Nulli();
        }
        IEnumerator LoheMoot(App app)
        {
            Time.captureFramerate = 0; var od = Path.Combine(dir, "lohesaar"); Directory.CreateDirectory(od); var ci = System.Globalization.CultureInfo.InvariantCulture;
            float min = 5; var a = Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-kmin") float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out min);
            Hud.I.Show(Hud.I.Play); Alus.SetIdle(false); yield return null;
            float t0 = Time.realtimeSinceStartup; var s = app.LohesaarScene(); float loadS = Time.realtimeSinceStartup - t0;
            if (s == null) { Debug.LogError("[K] lohemoot: saar ei tulnud"); yield break; }
            app.Busy = true; var cam = CamRig.I; Env.I.Preset("päev", true); yield return Settle(10);
            // pilt ülalt: udu ära, kõik tükid lihtsana
            bool fog = RenderSettings.fog; float fc = cam.Cam.farClipPlane; RenderSettings.fog = false; cam.Cam.farClipPlane = 1600; s.ShowAll = true; s.UpdateLod(Vector3.zero);
            var cpU = new Vector3(0, 520, -430); var lkU = new Vector3(0, 0, 10); cam.Shot(q => cpU, q => lkU, 50); yield return Settle(8); yield return ShotTo(od, "ylalt");
            RenderSettings.fog = fog; cam.Cam.farClipPlane = fc; s.ShowAll = false;
            for (int r = 0; r < Lohesaar.RegName.Length; r++)
            {
                var rp = Lohesaar.RegPos[r]; var lk = new Vector3(rp.x, Lohesaar.H(rp.x, rp.y) + 4, rp.y); var cp = lk + new Vector3(0, 22, -48); cp.y = Mathf.Max(cp.y, Lohesaar.H(cp.x, cp.z) + 6);
                s.UpdateLod(cp); cam.Shot(q => cp, q => lk, 55); yield return Settle(8);
                yield return ShotTo(od, "p" + (r + 1) + "_" + Lohesaar.RegName[r].Split(' ')[0].ToLowerInvariant().Replace("ä", "a").Replace("ü", "u"));
            }
            // O-264 Sadamalinn: samad vaated mis Otti Gemini piltidel (merelt, tänav, sadam, plats, ülalt)
            var lv = new[] {
                new[] { new Vector3(-12, 24, -312), new Vector3(-4, 10, -208) }, new[] { new Vector3(19, 0, -229), new Vector3(31, 0, -213) },
                new[] { new Vector3(16, 7, -272), new Vector3(-6, 3, -246) }, new[] { new Vector3(6, 0, -231), new Vector3(-14, 0, -210) }, new[] { new Vector3(0, 95, -290), new Vector3(0, 0, -205) } };
            var ln = new[] { "linn_merelt", "linn_tanav", "linn_sadam", "linn_plats", "linn_ylalt" }; var lh = new[] { 0f, 2.2f, 0, 9f, 0 }; var lt = new[] { 0f, 3.5f, 0, 2.5f, 0 };
            for (int r = 0; r < ln.Length; r++)
            {
                var cp = lv[r][0]; var lk = lv[r][1]; if (lh[r] > 0) { cp.y = Lohesaar.H(cp.x, cp.z) + lh[r]; lk.y = Lohesaar.H(lk.x, lk.z) + lt[r]; }
                s.UpdateLod(cp); cam.Shot(q => cp, q => lk, 55); yield return Settle(8); yield return ShotTo(od, ln[r]);
            }
            if (Env.I != null)
            {   // 29.11 stiiliproov (Otti TikToki klipp): sama linn öösel laternavalgusega
                float h0 = Env.I.Hour; Env.I.Hour = Env.I.HourTarget = 21.3f; yield return Settle(12);
                foreach (int r in new[] { 1, 2, 3, 0 }) { var cp = lv[r][0]; var lk = lv[r][1]; if (lh[r] > 0) { cp.y = Lohesaar.H(cp.x, cp.z) + lh[r]; lk.y = Lohesaar.H(lk.x, lk.z) + lt[r]; } s.UpdateLod(cp); cam.Shot(q => cp, q => lk, 55); yield return Settle(10); yield return ShotTo(od, ln[r] + "_oo"); }
                Env.I.Hour = Env.I.HourTarget = h0; yield return Settle(6);
            }
            // O-265 Klotsu küla: samad vaated mis Otti Gemini piltidel (ülalt-viltu, sissepääs lapse taga, külaplats, krunt, töökoda)
            var kv = new[] { new[] { new Vector3(-34, 0, -100), new Vector3(2, 0, -38) }, new[] { new Vector3(-34, 0, -100), new Vector3(2, 0, -38) }, new[] { new Vector3(0, 0, -88), new Vector3(3, 0, -44) },
                new[] { new Vector3(-3, 0, -51), new Vector3(5, 0, -29) }, new[] { new Vector3(6, 0, -79), new Vector3(18, 0, -62) }, new[] { new Vector3(22, 0, -28), new Vector3(-2, 0, -48) } };
            kv = new[] { kv[0], kv[1], kv[2], kv[3], kv[4], kv[5],
                new[] { new Vector3(28, 0, 8), new Vector3(4, 0, 62) }, new[] { new Vector3(-7, 0, 33), new Vector3(0, 0, 66) }, new[] { new Vector3(-2.5f, 0, 57.5f), new Vector3(0, 0, 65.5f) },
                new[] { new Vector3(26, 0, 44), new Vector3(2, 0, 68) }, new[] { new Vector3(4, 0, 41), new Vector3(0, 0, 49) },
                new[] { new Vector3(-128, 0, 100), new Vector3(-166, 0, 136) }, new[] { new Vector3(-154, 0, 122), new Vector3(-171, 0, 146) }, new[] { new Vector3(-163.5f, 0, 139.5f), new Vector3(-168, 0, 145) }, new[] { new Vector3(-163, 0, 102), new Vector3(-180, 0, 120) },
                new[] { new Vector3(48, 0, 112), new Vector3(0, 0, 192) }, new[] { new Vector3(4, 0, 127), new Vector3(2, 0, 160) }, new[] { new Vector3(16, 0, 134), new Vector3(2, 0, 143) }, new[] { new Vector3(14, 0, 178), new Vector3(0, 0, 195) },
                new[] { new Vector3(112, 0, 96), new Vector3(158, 0, 140) }, new[] { new Vector3(143, 0, 143), new Vector3(162, 0, 118) }, new[] { new Vector3(146, 0, 134), new Vector3(150, 0, 147) }, new[] { new Vector3(52, 0, 18), new Vector3(0, 0, 66) }, new[] { new Vector3(-45, 0, 105), new Vector3(0, 0, 66) } }; // 27.11 vp_vora: Vanapuu võra kaugelt
            var kn = new[] { "kyla_ylalt_paev", "kyla_ylalt", "kyla_sissepaas", "kyla_plats", "kyla_krunt", "kyla_majad", "vp_ylalt", "vp_tee", "vp_puu_all", "vp_jarv", "vp_liugur", "ks_ylalt", "ks_jogi", "ks_koobas", "ks_puumajad", "km_ylalt", "km_jaam", "km_rong", "km_tipp", "lt_ylalt", "lt_kelk", "lt_maja", "vp_vora", "vp_vora2" };
            var kh = new[] { 38f, 38f, 6.5f, 4.5f, 8f, 7f, 34f, 3.2f, 2.4f, 2.2f, 3f, 30f, 3f, 1.8f, 6f, 30f, 3f, 3.5f, 5f, 34f, 3f, 2.4f, 22f, 22f }; var kt = new[] { 0f, 0f, 1.5f, 2.5f, 0f, 2f, 6f, 7f, 1.4f, 7f, 1f, 4f, 7f, 1.2f, 9f, 10f, 14f, 1.2f, 9f, 6f, -2f, 2.5f, 30f, 30f };
            for (int r = 0; r < kn.Length; r++)
            {
                if (r == 1) { Env.I.Hour = Env.I.HourTarget = 17.3f; yield return Settle(10); } // Gemini: soe kuldne pärastlõuna (kell 17.3: päike soe, varjud pikad)
                var cp = kv[r][0]; var lk = kv[r][1]; cp.y = Lohesaar.H(cp.x, cp.z) + kh[r]; lk.y = Lohesaar.H(lk.x, lk.z) + kt[r];
                s.UpdateLod(cp); cam.Shot(q => cp, q => lk, 55); yield return Settle(8); yield return ShotTo(od, kn[r]);
            }
            // O-267 taevasaared (Otti Gemini pildid): koos, Lohepesa, Pilvesaar, Tähesaar – absoluutsed kaamerakohad
            var sv = new[] { new[] { new Vector3(0, 116, 140), new Vector3(0, 142, 214) }, new[] { Lohesaar.SKY_PESA + new Vector3(-9, 9, -17), Lohesaar.SKY_PESA + new Vector3(0, 3, 0) },
                new[] { Lohesaar.SKY_PILV + new Vector3(8, 7, -21), Lohesaar.SKY_PILV + new Vector3(0, 4, 2) }, new[] { Lohesaar.SKY_TAHT + new Vector3(-12, 6, -16), Lohesaar.SKY_TAHT + new Vector3(2, 3, 3) } };
            var sn = new[] { "ts_koos", "ts_lohepesa", "ts_pilvesaar", "ts_tahesaar" };
            for (int r = 0; r < sn.Length; r++) { var cp = sv[r][0]; var lk = sv[r][1]; float fc0 = cam.Cam.farClipPlane; cam.Cam.farClipPlane = 900; cam.Shot(q => cp, q => lk, 55); yield return Settle(10); yield return ShotTo(od, sn[r]); cam.Cam.farClipPlane = fc0; }
            // O-268 põhiplaan: sillad ja jaamad
            { int bi = 0; foreach (var sb in Lohesaar.Sillad) { if (bi >= 4) break; var rv = new Vector3(sb.river.x, 0, sb.river.y); var bp = new Vector3(sb.p.x, Lohesaar.H(sb.p.x, sb.p.y), sb.p.y); var cp = bp + rv * 13 + Vector3.Cross(Vector3.up, rv) * 4 + Vector3.up * 4.5f; var lk = bp + Vector3.up * .5f; s.UpdateLod(cp); cam.Shot(q => cp, q => lk, 55); yield return Settle(8); yield return ShotTo(od, "pp_sild" + (++bi)); }
              for (int ji = 0; ji < Lohesaar.JAAMAD.Length; ji++) { var jp = Lohesaar.JAAMAD[ji]; var lk = new Vector3(jp.x, Lohesaar.H(jp.x, jp.y) + 1.5f, jp.y); var cp = lk + new Vector3(14, 6, -10); s.UpdateLod(cp); cam.Shot(q => cp, q => lk, 55); yield return Settle(8); yield return ShotTo(od, "pp_jaam" + (ji + 1)); }
              Debug.Log("[K] põhiplaan: sildu " + Lohesaar.Sillad.Count); }
            // sprint 30.11: Klotsu kool (varjualune Vanapuu all) – lõunast, tunni kaamera kohalt, ülalt; teelint ülalt-viltu
            { var km = Lohesaar.KOOL_M; var kp = new[] { new[] { new Vector3(-9, 3.2f, 1.5f), new Vector3(.5f, 1.6f, 0) }, new[] { new Vector3(-6.5f, 2.1f, .6f), new Vector3(1.2f, 1.1f, -.2f) }, new[] { new Vector3(-12, 12, 9), new Vector3(0, 1, 0) } };
              var kn2 = new[] { "kool_louna", "kool_tund", "kool_ylalt" };
              for (int r = 0; r < kp.Length; r++) { var cp = km.MultiplyPoint(kp[r][0]); var lk = km.MultiplyPoint(kp[r][1]); s.UpdateLod(cp); cam.Shot(q => cp, q => lk, 55); yield return Settle(8); yield return ShotTo(od, kn2[r]); }
              var tv = new[] { new[] { new Vector3(-60, 0, -10), new Vector3(-10, 0, 40) }, new[] { new Vector3(90, 0, -40), new Vector3(120, 0, 10) } }; var tn = new[] { "tee_kesk", "tee_ida" };
              for (int r = 0; r < tv.Length; r++) { var cp = tv[r][0]; var lk = tv[r][1]; cp.y = Lohesaar.H(cp.x, cp.z) + 22; lk.y = Lohesaar.H(lk.x, lk.z); s.UpdateLod(cp); cam.Shot(q => cp, q => lk, 55); yield return Settle(8); yield return ShotTo(od, tn[r]); } }
            Env.I.Preset("päev", true); yield return Settle(10);
            Debug.Log("[K] küla: maju " + s.VillageHouses + ", krunte " + s.VillagePlots);
            cam.Follow(app.HeroT); cam.Yaw = 0; cam.Pitch = 22; cam.Dist = 8.5f; app.Busy = false; app.AlusAuto = true;
            Mootja.Show(true); yield return new WaitForSecondsRealtime(3);
            int shotF = -1, phaseF = -1, lsPrev = s.LodSwitches, gcPrev = GC.CollectionCount(0), dlPrev = 0, dgPrev = 0, nFly = 0, nWalk = 0; float flyGame = 0, walkGame = 0; var nk = new System.Collections.Generic.List<string>();
            int shot = 0; float total = min * 60; int phase = 0; float flyFps = 999, flyMs = 0; long flyTri = 0, flyCalls = 0; float walkFps = 999; long walkTri = 0, walkCalls = 0;
            System.Action<float> tick = t =>
            {
                if (shot < 3 && t > (shot == 0 ? 10 : shot == 1 ? total * .45f : total - 5)) { shot++; shotF = Time.frameCount; StartCoroutine(ShotTo(od, "alus_" + shot)); }
                {   // lennu nõks (24.11): iga kaader > 45 ms kirja koos põhjusega (robotipilt, LOD-vahetused, GC, hüpe); mängu halvim kaader ilma robotipildita
                    float fms = Time.unscaledDeltaTime * 1000; int ls = s.LodSwitches, gc = GC.CollectionCount(0); int dl = ls - lsPrev, dg = gc - gcPrev; lsPrev = ls; gcPrev = gc;
                    bool pilt = shotF >= 0 && Time.frameCount - shotF <= 2, hype = phaseF >= 0 && Time.frameCount - phaseF <= 2;
                    if (t > 5 && fms > 45 && nk.Count < 300) nk.Add(t.ToString("0.00", ci) + " s  " + fms.ToString("0.0", ci) + " ms  " + (phase == 1 ? "lend" : "kond") + "  lod " + dlPrev + "+" + dl + "  gc " + dgPrev + "+" + dg + (pilt ? "  ROBOTIPILT" : "") + (hype ? "  KAAMERA HÜPE" : "") + "  lähedal " + s.NearCount);
                    if (t > 5 && !pilt && !hype) { if (phase == 1) { flyGame = Mathf.Max(flyGame, fms); if (fms > 40) nFly++; } else { walkGame = Mathf.Max(walkGame, fms); if (fms > 40) nWalk++; } }
                    dlPrev = dl; dgPrev = dg;
                }
                if (phase == 0 && t > total * .5f) { phase = 1; phaseF = Time.frameCount; cam.Shot(q => new Vector3(Mathf.Sin(q * .1f) * 200, 60 + Lohesaar.H(Mathf.Sin(q * .1f) * 200, Mathf.Cos(q * .1f) * 200 - 20) * .5f, Mathf.Cos(q * .1f) * 200 - 20), q => new Vector3(Mathf.Sin(q * .1f + .5f) * 200, 30, Mathf.Cos(q * .1f + .5f) * 200 - 20), 55); }
                if (phase == 1 && t > total * .8f) { phase = 2; phaseF = Time.frameCount; cam.Follow(app.HeroT); }
                var m = Mootja.I; if (m == null || t < 5) return;
                if (phase == 1) { flyFps = Mathf.Min(flyFps, m.Fps); flyMs = Mathf.Max(flyMs, m.MsMax); flyTri = Math.Max(flyTri, m.Tris); flyCalls = Math.Max(flyCalls, m.Calls); }
                else { walkFps = Mathf.Min(walkFps, m.Fps); walkTri = Math.Max(walkTri, m.Tris); walkCalls = Math.Max(walkCalls, m.Calls); }
            };
            yield return Mootja.I.Record(total, Path.Combine(od, "alus.json"), "Lohesaar koormustest (O-262)", loadS, tick);
            app.AlusAuto = false; cam.Follow(app.HeroT);
            var js = new System.Text.StringBuilder("{\n");
            js.Append("  \"laadimine_s\": ").Append(loadS.ToString("0.00", ci)).Append(",\n  \"ehitus_ms\": ").Append(s.BuildMs.ToString("0", ci));
            js.Append(",\n  \"tykke\": ").Append(s.Chunks).Append(",\n  \"kolmnurki_lahedal_kokku\": ").Append(s.TrisNear).Append(",\n  \"kolmnurki_kaugel_kokku\": ").Append(s.TrisFar).Append(",\n  \"kolmnurki_taevasaared\": ").Append(s.TrisSky);
            js.Append(",\n  \"puid\": ").Append(s.Trees).Append(",\n  \"maju\": ").Append(s.Houses).Append(",\n  \"linna_hoonetuupe\": ").Append(s.TownKinds).Append(",\n  \"ringtee_punkte\": ").Append(s.Tour.Count).Append(",\n  \"ringtee_konnitamatu\": ").Append(s.TourBad).Append(",\n  \"lod_vahetusi\": ").Append(s.LodSwitches);
            js.Append(",\n  \"kond_min_fps\": ").Append(walkFps.ToString("0.0", ci)).Append(",\n  \"kond_max_kolmnurki\": ").Append(walkTri).Append(",\n  \"kond_max_kutseid\": ").Append(walkCalls);
            js.Append(",\n  \"lend_min_fps\": ").Append(flyFps.ToString("0.0", ci)).Append(",\n  \"lend_max_kaader_ms\": ").Append(flyMs.ToString("0.0", ci)).Append(",\n  \"lend_max_kolmnurki\": ").Append(flyTri).Append(",\n  \"lend_max_kutseid\": ").Append(flyCalls);
            js.Append(",\n  \"lend_max_kaader_ms_mang\": ").Append(flyGame.ToString("0.0", ci)).Append(",\n  \"kond_max_kaader_ms_mang\": ").Append(walkGame.ToString("0.0", ci)).Append(",\n  \"noksud_lend_40ms\": ").Append(nFly).Append(",\n  \"noksud_kond_40ms\": ").Append(nWalk).Append(",\n  \"lod_max_kaadris\": ").Append(s.LodMaxPerFrame).Append(",\n  \"lod_jaotus\": ").Append(s.Spread ? "true" : "false");
            File.WriteAllLines(Path.Combine(od, "noksud.txt"), nk);
            js.Append(",\n  \"klotsu_lopus\": [").Append(app.HeroT != null ? app.HeroT.position.x.ToString("0.0", ci) + ", " + app.HeroT.position.y.ToString("0.0", ci) + ", " + app.HeroT.position.z.ToString("0.0", ci) : "").Append("]\n}\n");
            File.WriteAllText(Path.Combine(od, "lohesaar.json"), js.ToString());
            Debug.Log("[K] lohemoot valmis → " + od);
        }
        /// Ott 24.11 „jooks ja kõnd paremaks“: -kseq lohekond [-kpeida uuskond = vana liikumine võrdluseks] → <kaust>/lohekond/
        /// lagedal kohal sama juhtkangi jada 2× (1 mängukaamera, 2 küljelt): seisab → kõnd → sörk → jooks → pööre jooksus → tagasipööre → peatus.
        /// Välja: kond.csv (iga kaader: aeg, osa, kiirus, suund, kalle külg/ette, jooksu hoog, vaateväli, kaamera kaugus) + pildid m_/k_<osa>.jpg
        /// 30.11 Kuressaare roboti läbimäng: Klotsu jookseb tuuri (Raekoja plats → linnus → põhjakallas → paadisild) KAHEKORDSE jooksukiirusega,
        /// et lähitükkide ehitus peaks rohkem vastu kui lapsel; logi iga sekund (FPS, halvim kaader, tükid, „Lag“ = lähim veel lihtne plokk) → kureskaik/kaik.csv + kokkuvote.txt
        /// O-313 robot: maapinna virvendus. Igas vaatekohas kaks kaadrit, kaamera nihutatud 0,7 mm – päris pilt peaaegu ei muutu,
        /// virvendav (z-fighting) piksel vahetab värvi. Loendab ekraani alumise 2/3 (maapind) pikslid, mille värv muutus > 40.
        /// Telefoni (GLES3, tavaline Z) sügavustäpsust jäljendab mängija käivitus -force-glcore; kirjas, kas Z on pööratud.
        /// O-312 robot: tegelaste omaette tegevused (lehvitus, ringivaatamine, …) ja mitu tegelast liigub luustikuga
        static string ElavKokku() { int n = 0, a = 0, s = 0; foreach (var l in FindObjectsByType<Loomake>(FindObjectsSortMode.None)) { n++; if (l.Tripo) a++; s += l.Tegevusi; } return "tegelasi " + n + ", luustikuga " + a + ", omaette tegevusi " + s + ", esemeid " + Loomake.EsemeidKokku + ", kattub max " + Loomake.KattubMax; }
        IEnumerator KuresVirv(App app)
        {
            Time.captureFramerate = 0; var od = Path.Combine(dir, "kuresvirv"); Directory.CreateDirectory(od); var ci = System.Globalization.CultureInfo.InvariantCulture;
            Hud.I.Show(Hud.I.Play); Alus.SetIdle(false); yield return null;
            var s = app.KuresScene(); if (s == null || s.Tuur.Count < 2) { Debug.LogError("[K] kuresvirv: saar/tuur puudub"); yield break; }
            var K = FindAnyObjectByType<Klotsu>(); var cam = CamRig.I; yield return Settle(30);
            var sb = new System.Text.StringBuilder("vaade,x,z,yaw,virv_protsent\n"); const int W = 960, H = 540; var rt = new RenderTexture(W, H, 24); var tx = new Texture2D(W, H, TextureFormat.RGB24, false);
            float sum = 0, worst = -1; int n = 0, nHalb = 0; Color32[] best = null; string worstN = "";
            int N = Mathf.Min(24, s.Tuur.Count);
            for (int v = 0; v < N; v++)
            {
                var q = s.Tuur[v * s.Tuur.Count / N]; var p = new Vector3(q.x, s.Ground(new Vector3(q.x, 0, q.y)), q.y);
                foreach (float yaw in new[] { 0f, 120f, 240f })
                {
                    K.Teleport(p, yaw); cam.Follow(app.HeroT); cam.Yaw = yaw; cam.Pitch = 22; cam.Dist = 9f; yield return Settle(25);
                    yield return new WaitForEndOfFrame();
                    var c = cam.Cam; var t0 = c.transform.position; var r0 = c.transform.rotation; var tt = c.targetTexture; c.targetTexture = rt;
                    Color32[] A, B;
                    c.Render(); RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); A = tx.GetPixels32();
                    c.transform.position = t0 + c.transform.right * .0007f + c.transform.up * .0005f;
                    c.Render(); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); B = tx.GetPixels32();
                    c.transform.position = t0; c.transform.rotation = r0; c.targetTexture = tt; RenderTexture.active = null;
                    int cnt = 0, tot = 0; var M = new Color32[A.Length];
                    for (int y = 0; y < H * 2 / 3; y++) for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x; tot++; int dd = Mathf.Max(Mathf.Abs(A[i].r - B[i].r), Mathf.Max(Mathf.Abs(A[i].g - B[i].g), Mathf.Abs(A[i].b - B[i].b)));
                        if (dd > 40) { cnt++; M[i] = new Color32(255, 0, 0, 255); } else M[i] = new Color32((byte)(A[i].r / 2), (byte)(A[i].g / 2), (byte)(A[i].b / 2), 255);
                    }
                    for (int i = W * (H * 2 / 3); i < A.Length; i++) M[i] = A[i];
                    float pr = cnt * 100f / tot; sum += pr; n++; if (pr > .05f) nHalb++;
                    string nm = "v" + v.ToString("00") + "_" + (int)yaw;
                    sb.Append(nm).Append(',').Append(p.x.ToString("0", ci)).Append(',').Append(p.z.ToString("0", ci)).Append(',').Append(yaw.ToString("0", ci)).Append(',').Append(pr.ToString("0.000", ci)).Append('\n');
                    if (pr > worst) { worst = pr; best = M; worstN = nm; }
                    if (v % 6 == 0 && yaw == 0) { tx.SetPixels32(M); tx.Apply(); File.WriteAllBytes(Path.Combine(od, nm + ".jpg"), tx.EncodeToJPG(88)); }
                }
            }
            if (best != null) { tx.SetPixels32(best); tx.Apply(); File.WriteAllBytes(Path.Combine(od, "halvim_" + worstN + ".jpg"), tx.EncodeToJPG(90)); }
            File.WriteAllText(Path.Combine(od, "virv.csv"), sb.ToString());
            string kokku = "virvendus: " + SystemInfo.graphicsDeviceType + (SystemInfo.usesReversedZBuffer ? " (pööratud Z)" : " (tavaline Z nagu telefon)") + ", lähitasand " + cam.Cam.nearClipPlane.ToString("0.00", ci)
                + ", vaateid " + n + ", keskmine " + (sum / Mathf.Max(1, n)).ToString("0.000", ci) + " %, halvim " + worst.ToString("0.000", ci) + " % (" + worstN + "), vaateid > 0,05 %: " + nHalb;
            File.WriteAllText(Path.Combine(od, "kokkuvote.txt"), kokku + "\n"); Debug.Log("[K] " + kokku);
            Destroy(rt); Destroy(tx);
        }
        IEnumerator KuresKaik(App app)
        {
            Time.captureFramerate = 0; var od = Path.Combine(dir, "kureskaik"); Directory.CreateDirectory(od); var ci = System.Globalization.CultureInfo.InvariantCulture;
            Hud.I.Show(Hud.I.Play); Alus.SetIdle(false); yield return null;
            float t0 = Time.realtimeSinceStartup; var s = app.KuresScene(); float loadS = Time.realtimeSinceStartup - t0; if (s == null || s.Tuur.Count < 2) { Debug.LogError("[K] kureskaik: saar/tuur puudub"); yield break; }
            var K = FindAnyObjectByType<Klotsu>(); var cam = CamRig.I; yield return Settle(30);
            var pts = new System.Collections.Generic.List<Vector3>(); foreach (var q in s.Tuur) pts.Add(new Vector3(q.x, s.Ground(new Vector3(q.x, 0, q.y)), q.y));
            K.Teleport(pts[0], 0); cam.Follow(app.HeroT); cam.Pitch = 18; cam.Dist = 9f; yield return Settle(20);
            float speed = K.RunSpeed * (Env.On("kaamtuur") ? 1 : 2); bool done = false; cam.MootNulli(); /* O-311 -kluba kaamtuur: tavakiirus (kaamera mõõdik) */ int from = 1; K.GoPath(pts.GetRange(from, pts.Count - from), speed, () => done = true);
            var sb = new System.Text.StringBuilder("aeg,x,z,fps,halvim_ms,tykke,kaug,lag_m,jarjekord,kolmnurki_lahedal\n");
            float t = 0, secT = 0, worst = 0, minFps = 999, minLag = 999, dist = 0; int frames = 0, slow = 0, stuck = 0, wet = 0, shots = 0; var last = K.Pos; var stuckP = K.Pos; float stuckT = 0; float limit = Env.On("kaamtuur") ? 240 : 900;
            while (!done && t < limit)
            {
                yield return null; float dt = Time.unscaledDeltaTime; t += dt; secT += dt; frames++; worst = Mathf.Max(worst, dt); if (dt > .05f) slow++;
                dist += (K.Pos - last).magnitude; last = K.Pos; if (t > 3) minLag = Mathf.Min(minLag, s.Lag);
                if (K.Pos.y < .3f) wet++;
                stuckT += dt; if (stuckT > 5) { if ((K.Pos - stuckP).magnitude < 1.5f && !done) { stuck++; int bi = from; float bd = 1e9f; for (int k = from; k < pts.Count; k++) { float dd = (pts[k] - K.Pos).sqrMagnitude; if (dd < bd) { bd = dd; bi = k; } } from = Mathf.Min(bi + 1, pts.Count - 1); K.Teleport(pts[from], K.Yaw); K.GoPath(pts.GetRange(from, pts.Count - from), speed, () => done = true); Debug.Log("[K] kureskaik: kinni " + stuckP.ToString("F0") + " → " + pts[from].ToString("F0")); } stuckP = K.Pos; stuckT = 0; }
                if (secT >= 1)
                {
                    float fps = frames / secT; if (t > 4) minFps = Mathf.Min(minFps, fps);
                    sb.Append(t.ToString("0.0", ci)).Append(',').Append(K.Pos.x.ToString("0", ci)).Append(',').Append(K.Pos.z.ToString("0", ci)).Append(',').Append(fps.ToString("0.0", ci)).Append(',').Append((worst * 1000).ToString("0", ci))
                      .Append(',').Append(s.Visible).Append(',').Append(s.VisibleFar).Append(',').Append(s.Lag.ToString("0", ci)).Append(',').Append(s.Queue).Append(',').Append(s.Tris).Append('\n');
                    secT = 0; frames = 0; worst = 0;
                }
                if (t >= shots * 40 + 5) { StartCoroutine(ShotTo(od, "s" + shots.ToString("00"))); shots++; }
            }
            K.SetInput(Vector2.zero, false); yield return Settle(10); yield return ShotTo(od, "lopp");
            bool valim = Env.On("kaamtuur") && t >= limit && dist > .8f * limit * speed; // O-321: kaamera mõõtmine tavakiirusel = 240 s valim (kogu tee 3,6 km ei mahu sisse)
            bool ok = (done || valim) && minLag > 90 && wet == 0 && stuck <= 2;
            var sum = "valmis " + done + (valim ? " (240 s valim)" : "") + ", aeg " + t.ToString("0", ci) + " s, teekond " + dist.ToString("0", ci) + " m (" + speed.ToString("0.0", ci) + " m/s), laadimine " + loadS.ToString("0.0", ci) + " s\n" +
                      "kaamera: " + cam.MootKokku() + "\n" + "halvim 1 s FPS " + minFps.ToString("0.0", ci) + ", kaadreid > 50 ms " + slow + ", lähim veel lihtne plokk " + minLag.ToString("0", ci) + " m (peab > 90), kinni " + stuck + ", vees " + wet + " kaadrit\n" + (ok ? "TULEMUS: OK" : "TULEMUS: PROBLEEM") + "\n";
            File.WriteAllText(Path.Combine(od, "kaik.csv"), sb.ToString()); File.WriteAllText(Path.Combine(od, "kokkuvote.txt"), sum); Debug.Log("[K] kureskaik: " + sum.Replace('\n', ' '));
        }
        IEnumerator LoheKond(App app)
        {
            Time.captureFramerate = 0; var od = Path.Combine(dir, "lohekond"); Directory.CreateDirectory(od); var ci = System.Globalization.CultureInfo.InvariantCulture;
            Hud.I.Show(Hud.I.Play); Alus.SetIdle(false); yield return null;
            var s = app.LohesaarScene(); if (s == null) { Debug.LogError("[K] lohekond: saar ei tulnud"); yield break; }
            Env.I.Preset("päev", true); var K = FindAnyObjectByType<Klotsu>(); var cam = CamRig.I; app.Busy = true; yield return Settle(10);
            // lage koht: 24 suunas 2…22 m kõnnitav ja puudeta
            Vector3 best = s.Spawn; float bs = -1;
            for (int k = 0; k < 400 && bs < 1; k++)
            {
                float x = -200 + U.Hash(k, 1, 77) * 400, z = -200 + U.Hash(k, 2, 77) * 400; var p = new Vector3(x, Lohesaar.H(x, z), z); bool ok = true;
                for (int d = 0; d < 24 && ok; d++) for (float r = 0; r <= 22 && ok; r += 2) { var q = p + Quaternion.Euler(0, d * 15, 0) * Vector3.forward * r; ok = s.Walk(q) && !s.NearTrunk(q, 1.2f); }
                if (ok) { best = p; bs = 1; }
            }
            var sb = new System.Text.StringBuilder("tee,aeg,osa,kiirus,suund,kalle_kylg,kalle_ette,jooksuhoog,vaateväli,kaamera_kaugus\n");
            string[] part = { "seisab", "kond", "sork", "jooks", "poore", "tagasi", "peatus" }; float[] end = { 1, 3.5f, 6, 9, 11, 12.5f, 15 }; float[] shotAt = { .8f, 3f, 5.5f, 8.5f, 9.15f, 11.2f, 12.8f };
            for (int pass = 0; pass < 2; pass++)
            {
                K.Teleport(best, 0); cam.Follow(app.HeroT); cam.Yaw = 0; cam.Pitch = 22; cam.Dist = 8.5f; s.UpdateLod(best); yield return Settle(30);
                if (pass == 1) cam.Shot(q => K.Pos + new Vector3(6, 1.5f, 0), q => K.Pos + Vector3.up * 1f, 40);
                float t = 0; int shot = 0;
                while (t < end[end.Length - 1])
                {
                    int ph = 0; while (ph < end.Length - 1 && t >= end[ph]) ph++;
                    // juhtkang maailma suuna järgi (mõlemas kaameras sama liikumine): 1–3 otse põhja, 4 täisnurkne parempööre jooksus, 5 tagasipööre (180°)
                    float wy = ph == 4 ? 90 : ph == 5 ? 270 : 0; float amt = ph == 1 ? .5f : ph == 2 ? .85f : ph >= 3 && ph <= 5 ? 1 : 0;
                    var wd = Quaternion.Euler(0, wy, 0) * Vector3.forward; var ct = cam.Cam.transform; var cf = U.Flat(ct.forward).normalized; var cr = U.Flat(ct.right).normalized;
                    var mv = new Vector2(Vector3.Dot(wd, cr), Vector3.Dot(wd, cf)).normalized * amt;
                    K.SetInput(mv, ph >= 3 && ph <= 5);
                    if (shot < shotAt.Length && t >= shotAt[shot]) { StartCoroutine(ShotTo(od, (pass == 0 ? "m" : "k") + (shot + 1) + "_" + part[shot])); shot++; }
                    float cd = cam.Cam != null ? (cam.Cam.transform.position - K.Pos).magnitude : 0;
                    sb.Append(pass == 0 ? "mang" : "kylg").Append(',').Append(t.ToString("0.000", ci)).Append(',').Append(part[ph]).Append(',').Append(K.Speed.ToString("0.000", ci)).Append(',').Append(K.Yaw.ToString("0.0", ci))
                      .Append(',').Append(K.LeanR.ToString("0.00", ci)).Append(',').Append(K.LeanF.ToString("0.00", ci)).Append(',').Append(CamRig.RunK.ToString("0.000", ci))
                      .Append(',').Append(cam.Cam != null ? cam.Cam.fieldOfView.ToString("0.0", ci) : "0").Append(',').Append(cd.ToString("0.00", ci)).Append('\n');
                    yield return null; t += Time.deltaTime;
                }
                K.SetInput(Vector2.zero, false);
            }
            File.WriteAllText(Path.Combine(od, "kond.csv"), sb.ToString());
            File.WriteAllText(Path.Combine(od, "koht.txt"), best.ToString("F1") + (bs < 0 ? " (lagedat kohta ei leitud, algus)" : "") + (Env.Hide("uuskond") ? " VANA liikumine" : " UUS liikumine") + "\n");
            app.Busy = false; Debug.Log("[K] lohekond valmis → " + od);
        }
        /// O-262 esimene viil (LoheViil.cs): robot mängib viilu läbi (A*-tee sihtideni, vajutab kuldse nupu, korjab 20 kivi). Pilt igal sammul s<NN>_<nimi>.jpg.
        /// Välja loheviil/viil.json: sammude ajad (esimene maja ≤ 60 s), kivid, kinnijäämised (≥ 30 s paigal sihiga), FPS/kolmnurgad/kutsed, laused.
        IEnumerator LoheViilRobot(App app)
        {
            Time.captureFramerate = 0; var od = Path.Combine(dir, "loheviil"); Directory.CreateDirectory(od); var ci = System.Globalization.CultureInfo.InvariantCulture;
            Hud.I.Show(Hud.I.Play); Alus.SetIdle(false); yield return null;
            float t0 = Time.realtimeSinceStartup; app.LohesaarScene(); float loadS = Time.realtimeSinceStartup - t0;
            var v = LoheViil.I; if (v == null) { Debug.LogError("[K] loheviil: viil puudub"); yield break; }
            yield return v.Prewarm(); v.Auto = true; Mootja.Show(true); Env.I.Preset("päev", true);
            int last = -1; string maxAt = ""; float tEnd = Time.time + 900; float minFps = 999, shotT = 0; string minAt = ""; long maxTri = 0, maxCalls = 0; int stuck = 0; float stillT = 0; var lastP = app.HeroT.position; var sb = new System.Text.StringBuilder();
            while (Time.time < tEnd && !(v.Done && v.Stones + v.Skipped.Count >= LoheViil.STONES))
            {
                if (v.Step != last) { last = v.Step; yield return ShotTo(od, "s" + last.ToString("00") + "_" + LoheViil.StepName[Mathf.Min(last, LoheViil.StepName.Length - 1)]); shotT = Time.time; }
                if (v.ShotReq != null) { var sr = v.ShotReq; v.ShotReq = null; yield return ShotTo(od, sr); shotT = Time.time; } // O-267 küla ehitus
                var m = Mootja.I; if (m != null && Time.time - v.T0 > 5 && Time.time - shotT > 1.5f) { if (m.Fps < minFps) minAt = LoheViil.StepName[Mathf.Min(v.Step, LoheViil.StepName.Length - 1)] + " " + (Time.time - v.T0).ToString("0", ci) + " s"; minFps = Mathf.Min(minFps, m.Fps); maxTri = Math.Max(maxTri, m.Tris); if (m.Calls > maxCalls) { var cpp = CamRig.I != null ? CamRig.I.Cam.transform.position : Vector3.zero; maxAt = LoheViil.StepName[Mathf.Min(v.Step, LoheViil.StepName.Length - 1)] + " " + (Time.time - v.T0).ToString("0", ci) + " s, Klotsu (" + app.HeroT.position.x.ToString("0", ci) + ", " + app.HeroT.position.z.ToString("0", ci) + "), kaamera y " + cpp.y.ToString("0", ci) + ", " + m.Tris + " kolmnurka"; } maxCalls = Math.Max(maxCalls, m.Calls); }
                var hp = app.HeroT.position; if ((hp - lastP).sqrMagnitude > 1) { lastP = hp; stillT = 0; }
                else if (!v.Talking && (v.HasGoal || v.Done)) { stillT += Time.deltaTime; if (stillT > 30) { stuck++; stillT = 0; sb.Append(sb.Length > 0 ? ", " : "").Append("[").Append(hp.x.ToString("0.0", ci)).Append(", ").Append(hp.z.ToString("0.0", ci)).Append("]"); Debug.LogWarning("[K] loheviil KINNI " + hp); if (stuck <= 3) yield return ShotTo(od, "kinni" + stuck); } }
                yield return null;
            }
            yield return ShotTo(od, "lopp");
            var js = new System.Text.StringBuilder("{\n  \"laadimine_s\": ").Append(loadS.ToString("0.00", ci)).Append(",\n  \"ajad_s\": {");
            bool first = true; foreach (var kv in v.Times) { js.Append(first ? "" : ", ").Append("\"").Append(kv.Key).Append("\": ").Append(kv.Value.ToString("0.0", ci)); first = false; }
            float maja; bool majaOk = v.Times.TryGetValue("maja", out maja) && maja <= 60;
            js.Append("},\n  \"esimene_maja_ok\": ").Append(majaOk ? "true" : "false").Append(",\n  \"valmis\": ").Append(v.Done ? "true" : "false").Append(",\n  \"kivid\": ").Append(v.Stones).Append(",\n  \"vahele\": [").Append(string.Join(", ", v.Skipped.ConvertAll(x => "\"" + x + "\"").ToArray())).Append("]").Append(",\n  \"max_kutseid_kus\": \"").Append(maxAt).Append("\"").Append(",\n  \"kinni\": ").Append(stuck).Append(",\n  \"kinni_kohad\": [").Append(sb).Append("]");
            js.Append(",\n  \"tee_puudu\": ").Append(v.AutoFail).Append(",\n  \"uus_tee\": ").Append(v.AutoReplan).Append(",\n  \"teid\": ").Append(v.AutoPaths).Append(",\n  \"kaart_avatud\": ").Append(v.MapSeen.ToString("0.00", ci));
            js.Append(",\n  \"min_fps\": ").Append(minFps.ToString("0.0", ci)).Append(",\n  \"min_fps_kus\": \"").Append(minAt).Append("\"").Append(",\n  \"max_kolmnurki\": ").Append(maxTri).Append(",\n  \"max_kutseid\": ").Append(maxCalls).Append(",\n  \"laused\": [");
            for (int i = 0; i < v.Log.Count; i++) js.Append(i > 0 ? ", " : "").Append("\"").Append(v.Log[i].Replace("\"", "'")).Append("\"");
            js.Append("]\n}\n"); File.WriteAllText(Path.Combine(od, "viil.json"), js.ToString());
            Debug.Log("[K] loheviil valmis: samm " + v.Step + ", kivid " + v.Stones + ", kinni " + stuck + ", kaamera ülal " + v.camYl + "/" + v.camN + " s → " + od);
        }
        /// O-259 etapp 2: iga klotsikomplekti osa laual, 3 vaadet (1 = 3/4 eest, 2 = küljelt, 3 = ülalt) → klotsid/<id>_1..3.jpg + osad.json
        /// (kolmnurgad, materjalid, mõõt ruudustikus, iga ühendusääre kõnnipinna kõrgusviga – peab olema ≤ 1 cm). -kosa id1,id2 = ainult need
        IEnumerator KlotsidPildid(App app)
        {
            var od = Path.Combine(dir, "klotsid"); Directory.CreateDirectory(od); app.Busy = true; Hud.I.Show();
            string only = null; var a = Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-kosa") only = "," + a[i + 1] + ",";
            var ci = System.Globalization.CultureInfo.InvariantCulture; var js = new System.Text.StringBuilder("{\n  \"osad\": [\n"); int nOk = 0, nBad = 0; bool first = true;
            foreach (var o in Klotsid.All)
            {
                if (only != null && !only.Contains("," + o.Id + ",")) continue;
                var go = app.KlotsScene(o); yield return Settle(3); Physics.SyncTransforms();
                var bd = new Bounds(go.transform.position, Vector3.zero); int mats = 0; foreach (var r in go.GetComponentsInChildren<Renderer>()) { bd.Encapsulate(r.bounds); mats += r.sharedMaterials.Length; }
                var off = new Vector3(-o.Size.x / 2, 0, -o.Size.z / 2); var sb = new System.Text.StringBuilder(); float worst = 0; bool okAll = true;
                foreach (var ot in o.Ots)
                {   // 5 punkti üle laiuse, 15 cm osa sees; ülemine äär (dir = üles) = 3 × 3 ruudustik
                    var p = ot.p + off; float dev = 0; int miss = 0; var pts = new System.Collections.Generic.List<Vector3>();
                    if (ot.dir == Vector3.up) { for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) pts.Add(p + new Vector3(i * ot.w * .4f, 0, j * ot.w * .4f)); }
                    else { var sd = new Vector3(-ot.dir.z, 0, ot.dir.x); for (int i = -2; i <= 2; i++) pts.Add(p - ot.dir * .15f + sd * (i * ot.w * .2f)); }
                    foreach (var q in pts) { float g = Klotsid.Ground(q, 1.2f); if (float.IsNaN(g)) miss++; else dev = Mathf.Max(dev, Mathf.Abs(g - p.y)); }
                    bool ok = miss == 0 && dev <= .011f; okAll &= ok; worst = Mathf.Max(worst, dev);
                    sb.Append(sb.Length > 0 ? ", " : "").Append("{\"nimi\": \"").Append(ot.nm).Append("\", \"korgus\": ").Append(p.y.ToString("0.00", ci)).Append(", \"viga_cm\": ").Append((dev * 100).ToString("0.0", ci)).Append(", \"pinnata\": ").Append(miss).Append(", \"ok\": ").Append(ok ? "true" : "false").Append("}");
                    if (!ok) Debug.LogWarning("[K] KLOTS VIGA " + o.Id + " äär " + ot.nm + ": kõrgusviga " + (dev * 100).ToString("0.0", ci) + " cm, pinnata " + miss);
                }
                bool grid = Mathf.Abs(o.Size.x / 2 - Mathf.Round(o.Size.x / 2)) < .01f && Mathf.Abs(o.Size.z / 2 - Mathf.Round(o.Size.z / 2)) < .01f;
                if (okAll) nOk++; else nBad++;
                js.Append(first ? "" : ",\n").Append("    {\"id\": \"").Append(o.Id).Append("\", \"nimi\": \"").Append(o.Nimi).Append("\", \"moot\": [").Append(o.Size.x.ToString("0.##", ci)).Append(", ").Append(o.Size.y.ToString("0.##", ci)).Append(", ").Append(o.Size.z.ToString("0.##", ci)).Append("], \"ruudustik_2m\": ").Append(grid ? "true" : "false")
                  .Append(", \"kolmnurgad\": ").Append(Klotsid.tris).Append(", \"materjale\": ").Append(mats).Append(", \"aared\": [").Append(sb).Append("], \"aared_ok\": ").Append(okAll ? "true" : "false").Append(", \"pildid\": [\"").Append(o.Id).Append("_1.jpg\", \"").Append(o.Id).Append("_2.jpg\", \"").Append(o.Id).Append("_3.jpg\"]}"); first = false;
                // kaadrid: kaugus mõõdu järgi, sihtpunkt osa keskel
                var c = bd.center; float R = Mathf.Max(bd.extents.x, Mathf.Max(bd.extents.y, bd.extents.z)) + 1.2f; float dist = R / Mathf.Tan(20 * Mathf.Deg2Rad) * 1.05f;
                var views = new[] { Quaternion.Euler(28, -35, 0) * Vector3.back, Quaternion.Euler(12, 80, 0) * Vector3.back, Quaternion.Euler(78, -20, 0) * Vector3.back };
                for (int vi = 0; vi < 3; vi++) { var cp = c + views[vi] * dist; CamRig.I.Shot(t => cp, t => c, 40); yield return Settle(4); yield return ShotTo(od, o.Id + "_" + (vi + 1)); }
                Debug.Log("[K] klots " + o.Id + ": " + Klotsid.tris + " kolmnurka, " + mats + " materjali, ääred " + (okAll ? "OK" : "VIGA") + " (halvim " + (worst * 100).ToString("0.0", ci) + " cm)");
            }
            js.Append("\n  ],\n  \"aared_korras\": ").Append(nOk).Append(",\n  \"aared_vigu\": ").Append(nBad).Append("\n}\n");
            File.WriteAllText(Path.Combine(od, "osad.json"), js.ToString());
            Debug.Log("[K] klotsid valmis: " + (nOk + nBad) + " osa, ääred korras " + nOk + ", vigu " + nBad);
            app.Busy = false;
        }
        /// O-259 etapp 4: saar3 (kaart → klotsid). Välja saar3/: vaade_0..2.jpg (kaardi 3D-eelvaate kaamerad, FOV 36), maa_<koht>.jpg (6 maapinna vaadet),
        /// kond.json (Klotsu kõnnib kaist iga trepi/kaldtee otsa ja iga ukse ette; kõnnivõrgu tee + päris kõnd) ja kontroll: kaist kättesaadavad 2 m ruudud vs kaart
        IEnumerator Saar3Robot(App app)
        {
            var od = Path.Combine(dir, "saar3"); Directory.CreateDirectory(od); app.Busy = true; var ci = System.Globalization.CultureInfo.InvariantCulture;
            float t0 = Time.realtimeSinceStartup; var s = app.Saar3Scene(); float loadS = Time.realtimeSinceStartup - t0;
            if (s == null) { Debug.LogError("[K] saar3: kaart puudub"); app.Busy = false; yield break; }
            Hud.I.Show(Hud.I.Play); Env.I.Preset("päev", true); yield return Settle(10); Physics.SyncTransforms();
            var cam = CamRig.I;
            // 1) üldvaated: kolm (three.js) [x,y,z] → kaart (x, y, −z) → maailm
            System.Func<float, float, float, Vector3> T3 = (x, y, z) => Saar3.W(new Vector3(x, y, -z));
            var V = new[] { new[] { T3(60, 120, 60), T3(58, 0, -64) }, new[] { T3(-20, 70, 40), T3(62, 4, -60) }, new[] { T3(150, 60, 20), T3(58, 4, -66) } };
            for (int i = 0; i < 3; i++) { var cp = V[i][0]; var lk = V[i][1]; cam.Shot(q => cp, q => lk, 36); yield return Settle(6); yield return ShotTo(od, "vaade_" + i); }
            if (s.Sky) { var ca = Saar3.W(new Vector3(-50, -22, 20)); var la = Saar3.W(new Vector3(60, -12, 60)); cam.Shot(q => ca, q => la, 40); yield return Settle(6); yield return ShotTo(od, "vaade_alt"); } // taevas3: kaljupõhi altpoolt
            // 2) maapinna vaated (kaardi meetrites, silmad ~2 m kõrgusel)
            var G = new[] { new object[] { "sadam", new Vector3(54, 2.2f, 5), new Vector3(54, 2, 28) }, new object[] { "turuplats", new Vector3(50, 5.5f, 33), new Vector3(50, 4, 46) },
                new object[] { "linnatrepp", new Vector3(62, 5, 44), new Vector3(62, 6, 62) }, new object[] { "klotsu_plats", new Vector3(62, 8.2f, 66.5f), new Vector3(56, 7, 73) },
                new object[] { "vaateplats", new Vector3(72, 11, 94), new Vector3(60, 4, 40) }, new object[] { "sild", new Vector3(84, 5, 40), new Vector3(95, 3.5f, 47) } };
            foreach (var g in G) { var cp = Saar3.W((Vector3)g[1]); var lk = Saar3.W((Vector3)g[2]); cam.Shot(q => cp, q => lk, 55); yield return Settle(6); yield return ShotTo(od, "maa_" + g[0]); }
            // 3) kõnd: kõnnivõrgu tee kaist (BFS 1 m) + Klotsu päris kõnd sihini (aeg ≤ teepikkus / kiirus × 2 + 6 s)
            var K = FindAnyObjectByType<Klotsu>(); int reached, walkable; s.Reach(s.Spawn, out reached, out walkable);
            var js = new System.Text.StringBuilder(); int nOk = 0, nBad = 0; var tg = s.Targets();
            foreach (var kv in tg)
            {
                float miss; var path = s.PathTo(s.Spawn, kv.Value, 1.2f, out miss); bool vok = path != null; float len = 0, endD = -1; bool walkOk = false;
                if (vok)
                {
                    for (int i = 1; i < path.Count; i++) len += Vector3.Distance(path[i - 1], path[i]);
                    K.Teleport(s.Spawn, 0); yield return null; K.GoPath(path, K.RunSpeed); cam.Follow(K.transform); cam.SetView(0);
                    float tMax = len / K.RunSpeed * 2 + 6, tt = 0; while (K.Moving && tt < tMax) { tt += Time.deltaTime; yield return null; }
                    var e = K.Pos - path[path.Count - 1]; endD = new Vector2(e.x, e.z).magnitude; walkOk = endD < 1.2f && Mathf.Abs(e.y) < .8f;
                    if (walkOk && (nOk + nBad) % 4 == 0) yield return ShotTo(od, "kond_" + (nOk + nBad));
                }
                if (vok && walkOk) nOk++; else { nBad++; Debug.LogWarning("[K] SAAR3 VIGA kõnd " + kv.Key + ": " + (!vok ? "teed pole (lähim kättesaadav " + miss.ToString("0.0", ci) + " m)" : "Klotsu jäi " + endD.ToString("0.0", ci) + " m kaugusele")); }
                var w = kv.Value; js.Append(js.Length > 0 ? ",\n" : "").Append("    {\"siht\": \"").Append(kv.Key).Append("\", \"kaart\": [").Append((w.x + Saar3.OFF).ToString("0.0", ci)).Append(", ").Append(w.y.ToString("0.0", ci)).Append(", ").Append((w.z + Saar3.OFF).ToString("0.0", ci))
                  .Append("], \"tee\": ").Append(vok ? "true" : "false").Append(", \"lahim_m\": ").Append(Mathf.Min(miss, 99).ToString("0.0", ci)).Append(", \"tee_m\": ").Append(len.ToString("0", ci)).Append(", \"kond_ok\": ").Append(walkOk ? "true" : "false").Append(", \"lopus_m\": ").Append(endD.ToString("0.0", ci)).Append(", \"klotsu_kaart\": [").Append((K.Pos.x + Saar3.OFF).ToString("0.0", ci)).Append(", ").Append(K.Pos.y.ToString("0.0", ci)).Append(", ").Append((K.Pos.z + Saar3.OFF).ToString("0.0", ci)).Append("]}");
            }
            var sum = "{\n  \"saar\": \"Kodusaar 2 klotsidest (O-259 etapp 4)\",\n  \"laadimine_s\": " + loadS.ToString("0.0", ci) + ",\n  \"ehitus_ms\": " + s.BuildMs.ToString("0", ci) + ",\n  \"kolmnurgad_kokku\": " + s.Tris + ",\n  \"tukke\": " + s.Chunks
                + ",\n  \"kaist_kattesaadav_ruute\": " + reached + ",\n  \"konnitav_ruute\": " + walkable + ",\n  \"sihte\": " + tg.Count + ",\n  \"korras\": " + nOk + ",\n  \"vigu\": " + nBad + ",\n  \"sihid\": [\n" + js + "\n  ]\n}\n";
            File.WriteAllText(Path.Combine(od, "kond.json"), sum);
            Debug.Log("[K] saar3 valmis: " + s.Tris + " kolmnurka, " + s.Chunks + " tükki, laadimine " + loadS.ToString("0.0", ci) + " s; kaist kättesaadav " + reached + " ruutu (kaart 1883), kõnd " + nOk + "/" + tg.Count + " korras, vigu " + nBad);
            app.Busy = false;
        }
        IEnumerator ShotTo(string od, string n)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(od, n + ".jpg"), t.EncodeToJPG(93)); Destroy(t);
            Debug.Log("[K] pilt " + n);
        }
        IEnumerator TrepiLahendaja(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid")); var od = Path.Combine(dir, "lahendaja"); Directory.CreateDirectory(od);
            app.Busy = true; var k = app.Home2(); var cam = CamRig.I; var K = FindAnyObjectByType<Klotsu>();
            if (k == null || !k.Ok) { Debug.LogError("[K] kodu2 ei laadinud"); yield break; }
            Hud.I.Show(Hud.I.Play); Env.I.Preset("kuldne", true); yield return Settle(10);
            var ber = FindAnyObjectByType<Beriti>(); if (ber != null) ber.gameObject.SetActive(false);
            float mx = 360; string one = null; var a = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++) { if (a[i] == "-klahendaja_max") float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out mx); if (a[i] == "-klahendaja_ots") one = a[i + 1]; }
            yield return k.Lahendaja(od, mx, one);
            int n = 0;
            foreach (var f in k.tlNew)
            {   // pärast: inimese silmade kõrguselt raja kõrvalt (enne = sama kaader -kpeida trepilahendaja jooksul)
                var c = (f.a + f.b) * .5f; var d = f.b - f.a; d.y = 0; var u = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; var sd = new Vector3(-u.z, 0, u.x);
                var cp = c + sd * 5f - u * 3f + Vector3.up * 2.2f; if (k.M.GroundY(cp) > cp.y - .5f) cp = c - sd * 5f - u * 3f + Vector3.up * 2.2f; if (k.M.GroundY(cp) > cp.y - .5f) cp.y = k.M.GroundY(cp) + 1.7f;
                var lk = c + Vector3.up * .5f; cam.Shot(q => cp, q => lk, 60); yield return Settle(10);
                yield return ShotEof("lahendaja_" + (++n).ToString("D2") + "_" + f.ots.Replace(' ', '_'));
            }
            Debug.Log("[K] trepilahendaja valmis: " + od);
        }
        IEnumerator TrepiOtsadPildid(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid"));
            app.Busy = true; var k = app.Home2(); var cam = CamRig.I; var K = FindAnyObjectByType<Klotsu>();
            if (k == null || !k.Ok || K == null) { Debug.LogError("[K] kodu2 ei laadinud"); yield break; }
            Hud.I.Show(Hud.I.Play); Env.I.Preset("kuldne", true); yield return Settle(10);
            var ber = FindAnyObjectByType<Beriti>(); if (ber != null) ber.gameObject.SetActive(false);
            foreach (var l in k.otsLog) Debug.Log("[K] laadimisel trepiots " + l);
            var ki = new System.Collections.Generic.List<string>(); int kn = k.KoskTrepil(ki); foreach (var l in ki) Debug.Log("[K] " + l);
            Debug.Log("[K] kosk trepil " + kn + "/" + k.koskKoht.Count + " (parandatud kohti " + k.koskKoht.Count + ")");
            for (int i = 0; i < k.koskKoht.Count; i++)
            {   // pilt igast kose kohast (-kpeida kosktrepp = enne, tavaline = pärast)
                var c = k.koskKoht[i][0]; var od = k.koskKoht[i][1]; var ud = new Vector3(od.z, 0, -od.x);
                var cp = c + od * 9f + ud * 4f + Vector3.up * 3f; var lk = c + Vector3.up * .5f; cam.Shot(q => cp, q => lk, 60); yield return Settle(10);
                yield return ShotEof("kosk_" + i + (Env.Hide("kosktrepp") ? "_enne" : "_parast"));
            }
            int ok = 0, n = 0, wet = 0, aar = 0; var W = k.TrepiW();
            if (Env.On("plangulatt"))
            {   // ilu 57zn (robot 57zm: plangud pole magenta → pole trepialus ega trepiaste): T3 külgkaadri (57zk2 trepp_T03_kylg) planguribade punktid → kelle võrk/materjal
                var pP = new Vector3(17.169f, 80.665f, -19.208f); var pF = Quaternion.Euler(4.24f, 33.47f, 0) * Vector3.forward; var pL = pP + pF * 10f;
                cam.Shot(q => pP, q => pL, 55); yield return Settle(18); yield return ShotEof("plangud_T3");
                yield return LattOtsi(k, "plangud_T3", new[] { new Vector2(.385f, .45f), new Vector2(.40f, .35f), new Vector2(.42f, .25f), new Vector2(.44f, .55f), new Vector2(.49f, .30f), new Vector2(.52f, .20f), new Vector2(.53f, .40f), new Vector2(.40f, .65f), new Vector2(.46f, .62f), new Vector2(.12f, .55f) }, 30f);
            }
            if (Env.On("lattpilt"))
            {   // ilu 57zw (disain 57zv: latt-pilt): külgkaamera iga trepi (T3/T8/T12/T16) keskel mõlemalt poolt trepi alla, pildi keskrida iga 8 px → nähtav objekt
                foreach (int pt in new[] { 3, 8, 12, 16 })
                {
                    Vector3[] pw; if (!W.TryGetValue(pt, out pw) || pw.Length < 2) continue; float tot = 0; for (int j = 0; j + 1 < pw.Length; j++) tot += Vector3.Distance(pw[j], pw[j + 1]);
                    float want = tot * .5f, acc = 0; Vector3 c = pw[0], ud = Vector3.forward;
                    for (int j = 0; j + 1 < pw.Length; j++) { float L = Vector3.Distance(pw[j], pw[j + 1]); if (acc + L >= want || j + 2 == pw.Length) { c = Vector3.Lerp(pw[j], pw[j + 1], Mathf.Clamp01((want - acc) / Mathf.Max(1e-3f, L))); ud = pw[j + 1] - pw[j]; break; } acc += L; }
                    ud.y = 0; ud.Normalize();
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        var sd = new Vector3(-ud.z, 0, ud.x) * sg; float gy = k.M.GroundY(c + sd * 2f); var tg = c + sd * 1f + Vector3.up * (Mathf.Min(0, gy - c.y) * .5f);
                        // ilu 57zx (robot 57zw: P-kaamerad olid mäe sees – maa 43 vs kaamera 37,6 → nähti trepiseina kalju sees olevaid otsi): kaamera maast kõrgemale
                        var org = tg + sd * 8f + Vector3.up * 1.5f; string tn = "lattpilt_T" + pt + (sg < 0 ? "V" : "P"); { float gO = k.M.GroundY(org); if (gO > org.y - .3f) { Debug.Log("[K] " + tn + " kaamera maa sees (maa " + gO.ToString("0.0") + ", kaamera " + org.y.ToString("0.0") + ") → maa kohale"); org.y = gO + 1.8f; } }
                        cam.Shot(q => org, q => tg, 55); yield return Settle(18); yield return ShotEof(tn);
                        yield return LattRida(tn, .5f, 8);
                    }
                }
            }
            // ilu 57zw2: pealtvaade ka .jpg (kopeerimine võtab ainult jpg)
            if (Env.On("pealt"))
            {   // ilu 57zw (disain 57zv): pealtvaated y 99 ja y 118 – ühendatud alad värviga, trepiotsad numbriga
                foreach (float Y in new[] { 99f, 118f })
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew(); var pl = new System.Collections.Generic.List<string>(); var tx = k.Pealt(Y, pl); foreach (var l in pl) Debug.Log(l);
                    if (tx != null) { File.WriteAllBytes(Path.Combine(dir, "pildid", "pealt_y" + Y.ToString("0") + ".png"), tx.EncodeToPNG()); File.WriteAllBytes(Path.Combine(dir, "pildid", "pealt_y" + Y.ToString("0") + ".jpg"), tx.EncodeToJPG(95)); Destroy(tx); Debug.Log("[K] pilt pealt_y" + Y.ToString("0") + " (" + sw.ElapsedMilliseconds + " ms)"); }
                    yield return null;
                }
            }
            foreach (var l in k.ViibEdasi()) Debug.Log(l); // ilu 57zl: „viib edasi“ = trepiotsa ainus tõde (Ott 22.11)
            foreach (int pt in new[] { 3, 8, 12, 16 })
            {   // ilu 57zk (robot 57zj: T3/T8 külje all „plangud“, trepisein3 ei muutnud): külje kiired – mis objekt ja materjal on trepi all (astme ja maa vahel)
                Vector3[] pw; if (!W.TryGetValue(pt, out pw) || pw.Length < 2) continue; var sbP = new System.Text.StringBuilder("[K] plangud T" + pt + ":");
                float tot = 0; for (int j = 0; j + 1 < pw.Length; j++) tot += Vector3.Distance(pw[j], pw[j + 1]);
                foreach (float f in new[] { .3f, .5f, .7f }) for (int sg = -1; sg <= 1; sg += 2)
                    {
                        float want = tot * f, acc = 0; Vector3 c = pw[0], ud = Vector3.forward;
                        for (int j = 0; j + 1 < pw.Length; j++) { float L = Vector3.Distance(pw[j], pw[j + 1]); if (acc + L >= want || j + 2 == pw.Length) { c = Vector3.Lerp(pw[j], pw[j + 1], Mathf.Clamp01((want - acc) / Mathf.Max(1e-3f, L))); ud = pw[j + 1] - pw[j]; break; } acc += L; }
                        ud.y = 0; ud.Normalize(); var sd = new Vector3(-ud.z, 0, ud.x) * sg; float gy = k.M.GroundY(c + sd * 2f);
                        var tg = c + sd * 1f + Vector3.up * ((gy - c.y) * .5f); var org = tg + sd * 6f + Vector3.up * 1f; var dir = (tg - org).normalized;
                        sbP.Append(" | ").Append(f.ToString("0.0")).Append(sg < 0 ? "V" : "P").Append(" (aste ").Append(c.y.ToString("0.0")).Append(", maa ").Append(gy.ToString("0.0")).Append("):");
                        int nh = 0;
                        foreach (var hh in System.Linq.Enumerable.OrderBy(Physics.RaycastAll(org, dir, 9f, ~0, QueryTriggerInteraction.Ignore), x => x.distance))
                        {
                            if (nh >= 2) break; var col = hh.collider; string mt = "?"; var mr = col.GetComponent<MeshRenderer>();
                            if (mr != null && mr.sharedMaterials.Length == 1 && mr.sharedMaterial != null) mt = mr.sharedMaterial.name;
                            else if (mr != null && col is MeshCollider) { var mc = (MeshCollider)col; var ms = mc.sharedMesh; if (ms != null && ms.isReadable && hh.triangleIndex >= 0) for (int q = 0; q < ms.subMeshCount && q < mr.sharedMaterials.Length; q++) { var smd = ms.GetSubMesh(q); if (hh.triangleIndex * 3 >= smd.indexStart && hh.triangleIndex * 3 < smd.indexStart + smd.indexCount) { mt = mr.sharedMaterials[q] != null ? mr.sharedMaterials[q].name : "null"; break; } } }
                            var rel = hh.point - c; sbP.Append(' ').Append(col.name).Append(" [").Append(mt).Append("] s ").Append(Vector3.Dot(rel, sd).ToString("0.00")).Append(" dy ").Append(rel.y.ToString("0.0")).Append(" n ").Append(hh.normal.ToString("F1")).Append(OkHit(col) ? " (vääde/aed)" : "").Append(';'); nh++;
                        }
                        if (nh == 0) sbP.Append(" tühi;");
                    }
                Debug.Log(sbP.ToString());
            }
            foreach (var kv in W)
            {
                int ap = k.AarisPuudu(kv.Key); aar += ap; if (ap > 0) Debug.Log("[K] ääris puudu T" + kv.Key + ": " + ap + " m");
                for (int end = 0; end < 2; end++)
                {
                    Vector3 E, u; string r = k.OtsKontroll(kv.Key, end, out E, out u); n++; string vb; if (k.viib != null && k.viib.TryGetValue("T" + kv.Key + (end == 0 ? " alus" : " ots"), out vb)) r = (vb.StartsWith("viib") ? "OK" : "VIGA") + " viib: " + vb + " | põrand: " + r; bool good = r.StartsWith("OK"); if (good) ok++; if (r.Contains("veest")) wet++;
                    string nm = "trepiots_T" + kv.Key + (end == 0 ? "_alus" : "_ots");
                    Debug.Log("[K] " + nm + ": " + r);
                    var sd = new Vector3(-u.z, 0, u.x); var kp = E - u * .6f; kp.y = k.Ground(new Vector3(kp.x, E.y + .5f, kp.z)); K.Teleport(kp, U.Yaw(u)); yield return Settle(2);
                    var cp = E - u * 2.5f + sd * 6f + Vector3.up * 5f; var lk = E + u * 1.2f; cam.Shot(q => cp, q => lk, 55); yield return Settle(8);
                    yield return ShotEof(nm + (good ? "" : "_VIGA"));
                    if (Kodu2.OtsKasiTabelis("T" + kv.Key + (end == 0 ? " alus" : " ots")))
                    {   // ilu 57zd (O-251): käsitsi parandatud ots – küljelt ja alt (-kpeida otsadkasi = enne, tavaline = pärast)
                        string ep = Env.Hide("otsadkasi") ? "_enne" : "_parast";
                        // ilu 57zf: kaamera 5–7 m väljast, vaba vaatejoonega (enne oli T10 ots / T20 alus / T2 ja T23 alt kaamera seinas)
                        var lkK = E + u * 1.5f; var cpK = OtsKaamera(E, u, lkK, false); cam.Shot(q => cpK, q => lkK, 55); yield return Settle(8); yield return ShotEof(nm + "_kylg" + ep);
                        var lkA = E + u * 1f; var cpA = OtsKaamera(E, u, lkA, true); cam.Shot(q => cpA, q => lkA, 60); yield return Settle(8); yield return ShotEof(nm + "_alt" + ep);
                    }
                    if (nm == "trepiots_T1_ots" || Env.On("otsnaha")) Kaadris(nm, .25f, .75f, .3f, .8f); // ilu 56g: T1 ots – mis on pildil (bassein, põõsas): näha-read
                }
            }
            Debug.Log("[K] trepiotsad korras " + ok + "/" + n + " | trepp veest " + wet + " | ääris puudu kokku " + aar + " m");
            foreach (var kv in W)
            {   // ilu 57w (O-250): kas trepp on kaljuseina ääres – iga ~1 m keskjoonest risti mõlemale poole (0,6 ja 1,5 m astmest, ≤ 8 m), kaugus astme servast esimese takistuseni
                var w = kv.Value; var dl = new[] { new System.Collections.Generic.List<float>(), new System.Collections.Generic.List<float>() }; var nm = new[] { new System.Collections.Generic.Dictionary<string, int>(), new System.Collections.Generic.Dictionary<string, int>() };
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    var d = w[i + 1] - w[i]; float L = new Vector2(d.x, d.z).magnitude; if (L < .3f) continue; var u = new Vector3(d.x, 0, d.z) / L; var sd0 = new Vector3(-u.z, 0, u.x);
                    for (float f = .5f / L; f < 1; f += 1f / L)
                    {
                        var c = Vector3.Lerp(w[i], w[i + 1], f);
                        for (int si = 0; si < 2; si++)
                        {
                            var sd = si == 0 ? -sd0 : sd0; float hw = k.TreadHalf(c, sd), best = 99; string bn = "-";
                            foreach (float hy in new[] { .6f, 1.5f }) foreach (var h in Physics.RaycastAll(c + Vector3.up * hy, sd, 8f, Kodu2.NoFence, QueryTriggerInteraction.Ignore))
                                {   // ääris, trepiotsad, trepp ise ja raudpiire ei ole sein
                                    var cn0 = h.collider.name; if (cn0 == "kasipuud" || (cn0.StartsWith("trepi") && cn0 != "trepisein") || cn0.StartsWith("trepid") || cn0.EndsWith("_v8") || h.distance < hw - .05f) continue;
                                    if (h.distance - hw < best) { best = Mathf.Max(0, h.distance - hw); bn = cn0; }
                                }
                            dl[si].Add(best); int cn; nm[si].TryGetValue(bn, out cn); nm[si][bn] = cn + 1;
                        }
                    }
                }
                var sb = new System.Text.StringBuilder("[K] trepp seina ääres T" + kv.Key + ":");
                for (int si = 0; si < 2; si++)
                {
                    var l = dl[si]; if (l.Count == 0) continue; l.Sort(); int nIn = 0; foreach (var x in l) if (x <= .5f) nIn++;
                    string top = "-"; int tc = 0; foreach (var e in nm[si]) if (e.Value > tc) { tc = e.Value; top = e.Key; }
                    sb.Append(si == 0 ? " vasak" : " | parem").Append(" min ").Append(l[0] > 98 ? "-" : l[0].ToString("F1")).Append(" kesk ").Append(l[l.Count / 2] > 98 ? "-" : l[l.Count / 2].ToString("F1")).Append(" max ").Append(l[l.Count - 1] > 98 ? "-" : l[l.Count - 1].ToString("F1")).Append(" m, seina ääres ").Append(nIn * 100 / l.Count).Append(" % (").Append(top).Append(')');
                }
                Debug.Log(sb.ToString());
            }
            if (!Env.Hide("aarisaed"))
            {   // ilu 57t (O-249): igal trepil hüpe äärise poole (≤ 4 kohta trepi kohta) – Klotsu ei tohi üle äärise lennata ega alla kukkuda
                int hn = 0, hv = 0; cam.Film = false; cam.Follow(K.transform); cam.SetView(0);
                for (float tw = 0; !k.FenceReady && tw < 20f; tw += Time.deltaTime) yield return null; // ilu 57x: tõke küpseb taustal
                foreach (var kv in W)
                {
                    var w = kv.Value; int done = 0;
                    for (int i = 0; i + 1 < w.Length && done < 4; i += 2)
                    {
                        var d = w[i + 1] - w[i]; float L = new Vector2(d.x, d.z).magnitude; if (L < 1f) continue; var u = new Vector3(d.x, 0, d.z) / L; var sd0 = new Vector3(-u.z, 0, u.x);
                        var c = Vector3.Lerp(w[i], w[i + 1], .5f); c.y = k.Ground(new Vector3(c.x, c.y + .6f, c.z));
                        for (int sg = -1; sg <= 1 && done < 4; sg += 2)
                        {
                            var sd = sd0 * sg; RaycastHit fh; if (!Physics.Raycast(c + Vector3.up * .5f, sd, out fh, 2.5f, 1 << Kodu2.FenceLayer, QueryTriggerInteraction.Ignore)) continue;
                            done++; hn++; K.Teleport(c, U.Yaw(sd)); yield return null; yield return null;
                            var cf = Camera.main.transform; Vector3 f = U.Flat(cf.forward).normalized, r = U.Flat(cf.right).normalized;
                            K.SetInput(new Vector2(Vector3.Dot(sd, r), Vector3.Dot(sd, f)).normalized, true); K.Jump(1.15f);
                            // ilu 57y: hoob arvutatakse igas kaadris kaamera järgi (enne pööras kaamera hüppes ja Klotsu läks mööda treppi – T7/T28 „lõpp“ 2 m piki treppi)
                            // ilu 57x: maandudes lase hoob lahti – enne libises Klotsu hoovaga mööda äärist trepist alla (T11: väljas 0,02 m, „madalaim −1,81“ = trepp, mitte kukkumine)
                            float t0 = Time.time, minY = c.y, maxO = 0; bool air = false, rel = false; while (Time.time - t0 < 1.3f) { if (!rel) { var cq = Camera.main.transform; K.SetInput(new Vector2(Vector3.Dot(sd, U.Flat(cq.right).normalized), Vector3.Dot(sd, U.Flat(cq.forward).normalized)).normalized, true); } if (!K.Grounded) air = true; else if (air && !rel) { rel = true; K.SetInput(Vector2.zero, false); } if (!rel) minY = Mathf.Min(minY, K.Pos.y); maxO = Mathf.Max(maxO, Vector3.Dot(K.Pos - c, sd)); yield return null; }
                            K.SetInput(Vector2.zero, false); yield return null;
                            if (minY < c.y - 1.2f || maxO > fh.distance + .35f)
                            {
                                hv++; RaycastHit th; float ftop = Physics.Raycast(fh.point + sd * .08f + Vector3.up * 6f, Vector3.down, out th, 9f, 1 << Kodu2.FenceLayer, QueryTriggerInteraction.Ignore) ? th.point.y - c.y : -99;
                                float atop = Physics.Raycast(fh.point + sd * .08f + Vector3.up * 3f, Vector3.down, out th, 6f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) ? th.point.y - c.y : -99;
                                Debug.Log("[K] VIGA äärisehüpe T" + kv.Key + " lõik " + i + (sg < 0 ? " vasak" : " parem") + " @ " + c.ToString("F2") + ": väljas " + maxO.ToString("F2") + " m (tõke " + fh.distance.ToString("F2") + " m), madalaim " + (minY - c.y).ToString("F2") + " m, lõpp " + (K.Pos - c).ToString("F2") + ", tõkke hari +" + ftop.ToString("F2") + ", äärise hari (" + (th.collider ? th.collider.name : "-") + ") +" + atop.ToString("F2") + ", maandus " + (rel ? "jah" : "ei") + ", rada " + K.Trail());
                            }
                        }
                    }
                }
                Debug.Log("[K] äärisehüpe: proovitud " + hn + ", üle/alla " + hv);
            }
            cam.Film = false; cam.Follow(K.transform); cam.SetView(0); yield return Settle(2);
            if (ber != null) ber.gameObject.SetActive(true);
        }
        static Vector3 Mid(Vector3[] c) { var m = Vector3.zero; foreach (var v in c) m += v; return m / c.Length; }
        /// joon p → q vaba: midagi ei taba või tabab sihtkasti (laiendatud 0,4 m) – kast ise / maja pind loeb nähtavaks
        static bool LineFree(Vector3 p, Vector3 q, Bounds B)
        {
            var dd = q - p; float L = dd.magnitude; RaycastHit h;
            if (L < .01f || !Physics.Raycast(p, dd / L, out h, L, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) return true;
            return B.Contains(h.point) || h.collider.name.StartsWith("trepiaed");
        }
        /// kaadri osa, mille nurkade ümbris katab (0–1); fov kraadides, ekraani kuvasuhe
        static float Fill(Vector3 p, Vector3 tg, Vector3[] cn, float fov)
        {
            var r = Quaternion.Inverse(Quaternion.LookRotation(tg - p)); float th = Mathf.Tan(fov * .5f * Mathf.Deg2Rad), asp = Screen.width / (float)Mathf.Max(1, Screen.height);
            float x0 = 1, x1 = -1, y0 = 1, y1 = -1;
            foreach (var c in cn) { var v = r * (c - p); if (v.z < .2f) return 0; float sx = Mathf.Clamp(v.x / (v.z * th * asp), -1, 1), sy = Mathf.Clamp(v.y / (v.z * th), -1, 1); x0 = Mathf.Min(x0, sx); x1 = Mathf.Max(x1, sx); y0 = Mathf.Min(y0, sy); y1 = Mathf.Max(y1, sy); }
            return Mathf.Max(0, x1 - x0) * Mathf.Max(0, y1 - y0) * .25f;
        }
        /// kaamera koha otsing ümber kasti cn (8 nurka): 24 suunda × kaugused × kõrgused (kasti keskelt). Nõue: kaamera vabas õhus (kera 0,45 m), ≥ 1,2 m maast,
        /// vaba joon keskele + ≥ 2 ülemist nurka (vis = keskpunkt + 4 ülemist nurka), kast ≥ 5 % kaadrist (fov 50 → kuni 22). Eelistab suunda pref (tasapinnaline) ja keskmist kaugust.
        bool FindView(Kodu2 k, Vector3[] cn, Vector3 pref, float[] dists, float[] hs, out Vector3 cp, out float fov, out float fill, out int vis, out string kus, float minFill = .05f, float fovMin = 22)
        {
            var tg = Mid(cn); var B = new Bounds(tg, Vector3.zero); foreach (var c in cn) B.Encapsulate(c); B.Expand(.8f);
            var top = new[] { cn[4], cn[5], cn[6], cn[7] }; pref.y = 0; if (pref.sqrMagnitude > 1e-4f) pref.Normalize();
            float best = -1e9f; cp = tg; fov = 50; fill = 0; vis = 0; kus = "";
            for (int a = 0; a < 24; a++)
            {
                float ang = a * 15 * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                for (int di = 0; di < dists.Length; di++) foreach (var h in hs)
                    {
                        var p = tg + dir * dists[di] + Vector3.up * h;
                        if (Physics.CheckSphere(p, .45f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) continue;
                        if (p.y < k.M.GroundY(p) + 1.2f) continue;
                        if (!LineFree(p, tg, B)) continue;
                        int v = 1; foreach (var q in top) if (LineFree(p, Vector3.Lerp(q, tg, .15f), B)) v++;
                        if (v < 3) continue;
                        float f = 50, fl = Fill(p, tg, cn, f);
                        if (fl < .12f && fl > 0) { float th = Mathf.Tan(25 * Mathf.Deg2Rad) * Mathf.Sqrt(fl / .12f); f = Mathf.Max(fovMin, 2 * Mathf.Atan(th) * Mathf.Rad2Deg); fl = Fill(p, tg, cn, f); }
                        if (fl < minFill) continue;
                        float sc = v * 2 + Vector3.Dot(dir, pref) * 1.5f - Mathf.Abs(di - 1) * .4f + Mathf.Min(fl, .25f) * 4;
                        if (sc > best) { best = sc; cp = p; fov = f; fill = fl; vis = v; kus = "suund " + (a * 15) + "°, " + dists[di].ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " m, +" + h.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " m"; }
                    }
            }
            return best > -1e8f;
        }
        /// ülalt-viltu kaader: 45° kaldega, 15 m kasti keskelt; 8 suunast esimene vaba joonega (pref enne), muidu pref
        IEnumerator Overview(Kodu2 k, CamRig cam, Vector3[] cn, Vector3 pref, string nm)
        {
            var tg = Mid(cn); var B = new Bounds(tg, Vector3.zero); foreach (var c in cn) B.Encapsulate(c); B.Expand(.8f);
            pref.y = 0; pref.Normalize(); float r = 15 * .7071f; Vector3 cp = tg + pref * r + Vector3.up * r; bool ok = false;
            for (int a = 0; a < 8 && !ok; a++)
            {
                var dir = Quaternion.Euler(0, (a % 2 == 0 ? 1 : -1) * ((a + 1) / 2) * 45, 0) * pref; var p = tg + dir * r + Vector3.up * r;
                if (!Physics.CheckSphere(p, .45f, Kodu2.NoFence, QueryTriggerInteraction.Ignore) && LineFree(p, tg, B)) { cp = p; ok = true; }
            }
            cam.Shot(tt => cp, tt => tg, 45); yield return Settle(12);
            yield return ShotEof(nm);
            Debug.Log("[K] " + nm + ": ülalt-viltu " + F3(cp) + (ok ? "" : " (joon kinni)"));
        }
        // ilu 38: kõik kodusaare trepid (Resources/Kodu2/trepid.json – offline skanner: astmete järjekord alt üles, punktid ~1,5 m vahega).
        // Iga trepp: teleport alumisele astmele → üles ülemisele → tagasi alla. EI korral 1 kaader kinni jäänud kohas.
        IEnumerator Treppid(App app)
        {
            Directory.CreateDirectory(Path.Combine(dir, "pildid"));
            app.Busy = true; var k = app.Home2(); var cam = CamRig.I; var K = FindAnyObjectByType<Klotsu>();
            if (k == null || !k.Ok || K == null) { Debug.LogError("[K] kodu2 ei laadinud"); yield break; }
            var ta = Resources.Load<TextAsset>("Kodu2/trepid"); if (ta == null) { Debug.LogError("[K] trepid.json puudub"); yield break; }
            Hud.I.Show(Hud.I.Play); Env.I.Preset("kuldne", true); yield return Settle(10);
            var ber = FindAnyObjectByType<Beriti>(); if (ber != null) ber.gameObject.SetActive(false);
            cam.Follow(K.transform); cam.SetView(0);
            var L = Json.L(Json.Parse(ta.text), "trepid"); int ok = 0; var sb = new System.Text.StringBuilder("trepp\tüles\ty_üles\ty_siht\talla\ty_alla\ty_algus\taeg_s\n");
            foreach (var o in L)
            {
                int i = Json.I(o, "i"); var f = Json.Fa(o, "w"); var w = new Vector3[f.Length / 3];
                for (int j = 0; j < w.Length; j++) w[j] = new Vector3(f[3 * j], f[3 * j + 1], f[3 * j + 2]);
                if (K == null || k == null || !k.Ok) { Debug.LogError("[K] treppid: maailm vahetus enne T" + i + " → laen kodu2 uuesti"); k = app.Home2(); yield return Settle(10); K = FindAnyObjectByType<Klotsu>(); if (k == null || K == null) yield break; cam.Follow(K.transform); cam.SetView(0); }
                float t0 = Time.time; var lo = w[0]; var hi = w[w.Length - 1];
                var st = lo; st.y = k.Ground(new Vector3(lo.x, lo.y + .3f, lo.z));
                K.Teleport(st, U.Yaw(w.Length > 1 ? w[1] - w[0] : Vector3.forward)); yield return Settle(6);
                teeKoht = "T" + i + " üles"; var rU = new bool[1]; var yU = new float[1];
                yield return StairGo(k, K, w, false, rU, yU);
                if (!rU[0]) yield return StairShot(K, hi, "trepp_T" + i + "_yles");
                if (!rU[0]) { var h2 = hi; h2.y = k.Ground(new Vector3(hi.x, hi.y + .3f, hi.z)); K.Teleport(h2, 0); yield return Settle(6); } // alla proovitakse ikka ülevalt
                teeKoht = "T" + i + " alla"; var rD = new bool[1]; var yD = new float[1];
                yield return StairGo(k, K, w, true, rD, yD);
                if (!rD[0]) yield return StairShot(K, lo, "trepp_T" + i + "_alla");
                float dt = Time.time - t0; if (rU[0] && rD[0]) ok++;
                Debug.Log("[K] trepp T" + i + ": üles " + (rU[0] ? "JAH" : "EI") + " (y " + F2(yU[0]) + "/" + F2(hi.y) + "), alla " + (rD[0] ? "JAH" : "EI") + " (y " + F2(yD[0]) + "/" + F2(lo.y) + "), aeg " + dt.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " s");
                sb.Append("T").Append(i).Append('\t').Append(rU[0] ? "JAH" : "EI").Append('\t').Append(F2(yU[0])).Append('\t').Append(F2(hi.y)).Append('\t').Append(rD[0] ? "JAH" : "EI").Append('\t').Append(F2(yD[0])).Append('\t').Append(F2(lo.y)).Append('\t').Append(F2(dt)).Append('\n');
            }
            Debug.Log("[K] treppe korras " + ok + "/" + L.Count);
            sb.Append("korras\t").Append(ok).Append('/').Append(L.Count).Append('\n');
            File.WriteAllText(Path.Combine(dir, "trepid.tsv"), sb.ToString());
            if (ber != null) ber.gameObject.SetActive(true);
        }
        /// ilu 38: linnamäe ahel (Resources/Kodu2/linnaahel.json „ahel“ + trepid.json): iga trepi alus → trepp üles → sild A → B → järgmise trepi alus. Lõpus loss.
        IEnumerator LinnaAhel(Kodu2 k, Klotsu K)
        {
            var ta = Resources.Load<TextAsset>("Kodu2/linnaahel"); var tt = Resources.Load<TextAsset>("Kodu2/trepid");
            if (ta == null || tt == null) { Note(K, "linnaahel.json või trepid.json puudub"); yield break; }
            var W = new System.Collections.Generic.Dictionary<int, Vector3[]>();
            foreach (var o in Json.L(Json.Parse(tt.text), "trepid")) { var f = Json.Fa(o, "w"); var w = new Vector3[f.Length / 3]; for (int j = 0; j < w.Length; j++) w[j] = new Vector3(f[3 * j], f[3 * j + 1], f[3 * j + 2]); W[Json.I(o, "i")] = w; }
            float t0 = Time.time; bool ok = true;
            var AJ = Json.Parse(ta.text); string ak = Env.On("laaneahel") && Json.L(AJ, "ahel_laas") != null ? "ahel_laas" : Env.On("trepimajad") && Json.L(AJ, "ahel_tm") != null ? "ahel_tm" : "ahel"; // ilu 40: majad nihutatud → teine ahel (T15 kaudu); ilu 42: lääne trepid T5 → T9 → T0 → T16 (terrass 58 ummikust mööda)
            Info(K, "linnaahel: ahel " + ak);
            foreach (var o in Json.L(AJ, ak))
            {
                int t = Json.I(o, "t"); var a = Json.Fa(o, "A"); var b = Json.Fa(o, "B"); Vector3[] w; if (!W.TryGetValue(t, out w)) continue;
                Vector3 A = new Vector3(a[0], a[1], a[2]), B = new Vector3(b[0], b[1], b[2]);
                ummik = t == 16 && ak == "ahel"; // ilu 41b: T16 terrass (y 58) = paigutuse ummik (linn149 majad + kivialus) → read eraldi, mitte VIGA/peidus üldarvus
                var via = Json.L(o, "via"); teeKoht = (ummik ? "ummik T16 (paigutus): " : "") + "linnaahel T" + t + " terrass";
                // ilu 42b: T5 alus (20,6) on kitsas riba kalju (26,9) ja muur0 kaljumüüri vahel, trepi jalg 3 m üle madala maa (16,8) → maapinnalt teed pole (paigutus), kohe teleport
                bool t5tp = ak == "ahel_laas" && t == 5;
                if (t5tp) { Info(K, "linnaahel: T5 alus = paigutuse ummik (muur0 kaljumüür + trepi jalg 3 m üle maa) → teleport"); var g5 = w[0]; g5.y = k.Ground(new Vector3(g5.x, g5.y + .3f, g5.z)); K.Teleport(g5, U.Yaw(w[1] - w[0])); yield return Settle(6); }
                else
                {
                    if (via != null) foreach (var vo in via) { var vl = vo as System.Collections.Generic.List<object>; if (vl != null && vl.Count >= 3) yield return WalkTo(k, K, new Vector3((float)(double)vl[0], (float)(double)vl[1], (float)(double)vl[2]), false, 25, vl.Count >= 4 ? (float)(double)vl[3] : 1.5f); } // ilu 56o: 4. väli = täpsus (T1 värav: 0,4 m) // ilu 42d: vahepunkt 1,5 m täpsusega (3,5 m jättis T16 esimese vahepunkti vahele)
                    teeKoht = (ummik ? "ummik T16 (paigutus): " : "") + "linnaahel T" + t + " alus"; yield return WalkTo(k, K, w[0], false, 40);
                }
                var d0 = w[0] - K.Pos;
                if (new Vector2(d0.x, d0.z).magnitude > 4 || Mathf.Abs(d0.y) > 1.2f) { Info(K, "linnaahel: T" + t + " alusele ei jõudnud"); ok = false; break; }
                teeKoht = (ummik ? "ummik T16 (paigutus): " : "") + "linnaahel T" + t + " üles"; var r = new bool[1]; var y = new float[1];
                var wp = new Vector3[w.Length + 1]; wp[0] = K.Pos; System.Array.Copy(w, 0, wp, 1, w.Length); // ilu 39: alumine aste on ka siht (enne jäi 2–3 m kaugusele, trepi alla)
                yield return StairGo(k, K, wp, false, r, y);
                if (!r[0]) { Info(K, "linnaahel: T" + t + " trepp üles EI (y " + F2(K.Pos.y) + "/" + F2(w[w.Length - 1].y) + ")"); ok = false; break; }
                teeKoht = "linnaahel T" + t + " sild"; var u = B - A; u.y = 0; u.Normalize();
                yield return StairGo(k, K, new[] { K.Pos, A, B, B + u * 1.5f }, false, r, y);
                Info(K, "linnaahel: T" + t + " sild " + (r[0] ? "JAH" : "EI") + " (y " + F2(K.Pos.y) + ")");
                if (!r[0]) { ok = false; break; }
                ummik = false;
            }
            Vector3 loss; if (!k.M.Pts.TryGetValue("loss", out loss)) loss = new Vector3(-20, 118, -40);
            if (!Env.Hide("lossjalam")) loss = new Vector3(-11.8f, 118f, -26.1f); // ilu 56q: Pts["loss"] = ANKUR_null (0, 99, 0) ei ole loss – Klotsu läks ringterrassil põhja T27 ülaotsa. Kindlus (kindlus_th_*) on mäe tipus 137+ m, sinna treppi pole; siht = ringterrass (118) kindluse jalamil
            if (ok) { teeKoht = "linnaahel → loss"; yield return WalkTo(k, K, loss, false, 30); }
            Info(K, "loss jõudis " + (K.Pos.y > 117.5f && (Env.Hide("lossjalam") || new Vector2(K.Pos.x - loss.x, K.Pos.z - loss.z).magnitude < 4.5f) ? "JAH" : "EI") + " (y " + F2(K.Pos.y) + ", aeg " + (Time.time - t0).ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " s)");
            if (ok && k.LossiTee != null && !Env.Hide("lossitorn"))
            {   // ilu 56w (O-247): lossjalamilt keerdtrepist üles, kindluse esisel ukse ette (JAH = ≤ 2 m ukse ees, y > 137,5)
                teeKoht = "lossi keerdtrepp"; var rr = new bool[1]; var yy = new float[1]; var lw = new Vector3[k.LossiTee.Length + 1]; lw[0] = K.Pos; System.Array.Copy(k.LossiTee, 0, lw, 1, k.LossiTee.Length);
                yield return StairGo(k, K, lw, false, rr, yy);
                var du = K.Pos - k.LossiEes; float dh = new Vector2(du.x, du.z).magnitude;
                Info(K, "lossi uks jõudis " + (K.Pos.y > 137.5f && dh <= 2f ? "JAH" : "EI") + " (y " + F2(K.Pos.y) + ", ukse eest " + F2(dh) + " m, aeg " + (Time.time - t0).ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " s)");
            }
        }
        /// ilu 39: EI-kaader – kaamera 6 m Klotsu taga (sihist vastassuunas) ja 3 m kõrgemal, vaatab trepi poole (enne oli kaamera Klotsu pea sees)
        IEnumerator StairShot(Klotsu K, Vector3 toward, string n)
        {
            if (K == null) yield break;
            var cam = CamRig.I; var d = toward - K.Pos; d.y = 0; if (d.sqrMagnitude < .01f) d = Quaternion.Euler(0, K.Yaw, 0) * Vector3.forward; d.Normalize();
            var p = K.Pos; cam.Shot(t => p - d * 6 + Vector3.up * 3, t => p + d * 2 + Vector3.up * .8f, 55); yield return Settle(4);
            yield return ShotEof(n);
            cam.Film = false; cam.Follow(K.transform); cam.SetView(0); yield return Settle(2);
        }
        /// trepi punktid läbi (alla = tagurpidi): 16 suunast 0,5–1,5 m samm, mis viib punktile kõige lähemale (kõrgus ×2), käidud kohad karistatud.
        /// Punkt käes: horisontaalselt < 1 m ja kõrgus ± 0,7 m. 6 s ilma edasiminekuta = EI. res[0] = jõudis lõppu, yr[0] = Klotsu kõrgus lõpus.
        Vector3 lastBp; float lastMiss; int nStill, nMove, nStop; string stopWhy = "-";
        /// ilu 56l: punkti p kaugus (xz) lõigust a–b
        static float SegT(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = new Vector2(b.x - a.x, b.z - a.z); float L = ab.sqrMagnitude; return L < 1e-4f ? 0 : Vector2.Dot(new Vector2(p.x - a.x, p.z - a.z), ab) / L;
        }
        static float SegLat(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = new Vector2(b.x - a.x, b.z - a.z); var ap = new Vector2(p.x - a.x, p.z - a.z); float L = ab.sqrMagnitude; if (L < 1e-4f) return ap.magnitude;
            float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / L); return (ap - ab * t).magnitude;
        }
        IEnumerator StairGo(Kodu2 k, Klotsu K, Vector3[] w, bool down, bool[] res, float[] yr)
        {
            lastBp = K.Pos; lastMiss = 0; nStill = 0; nMove = 0; nStop = 0; stopWhy = "-";
            int n = w.Length; float t0 = Time.time, best = 1e9f, bestT = Time.time; var seen = new System.Collections.Generic.Dictionary<long, int>();
            int wi = down ? n - 2 : 1; if (n == 1) wi = 0;
            while (Time.time - t0 < Mathf.Min(60, 20 + n * 4))
            {
                if (K == null) { Debug.LogError("[K] trepp: Klotsu kadus (maailm vahetus?)"); res[0] = false; yield break; }
                var g = w[wi]; var d = g - K.Pos; float hd = new Vector2(d.x, d.z).magnitude;
                if (hd < 1f && Mathf.Abs(d.y) < .7f)
                {
                    if (down ? wi == 0 : wi == n - 1) { res[0] = true; yr[0] = K.Pos.y; yield break; }
                    wi += down ? -1 : 1; best = 1e9f; bestT = Time.time; continue;
                }
                float cost = hd + Mathf.Abs(d.y) * 2;
                if (cost < best - .3f) { best = cost; bestT = Time.time; }
                if (Time.time - bestT > 6) { Note(K, "trepp: ei pääse edasi (" + F2(hd) + " m, dy " + F2(d.y) + " punktini " + wi + ") @ " + F3(K.Pos) + " | ees: " + Ees(K.Pos, d) + WalkWhy(k, K.Pos, d) + " | samm: viimane " + F3(lastBp) + " (Ground " + F2(k.Ground(new Vector3(lastBp.x, K.Pos.y + .6f, lastBp.z))) + ") jäi " + F2(lastMiss) + " m, paigal " + nStill + " / liikus " + nMove + ", grounded " + K.Grounded + ", maa all " + F2(k.Ground(K.Pos)) + ", Klotsu peatas ise " + nStop + " sammul (viimati " + stopWhy + ")"); break; }
                long key = (long)Mathf.FloorToInt(K.Pos.x * 2) * 100000 + Mathf.FloorToInt(K.Pos.z * 2); int nv; seen.TryGetValue(key, out nv); seen[key] = nv + 1;
                float bs = 1e9f; Vector3 bp = K.Pos; int wj = down ? Mathf.Min(n - 1, wi + 1) : Mathf.Max(0, wi - 1); bool onSt = !Env.Hide("trepikesk") && wj != wi && Mathf.Abs(g.y - w[wj].y) > .5f && SegLat(K.Pos, w[wj], g) < 1f && SegT(K.Pos, w[wj], g) > .02f && SegT(K.Pos, w[wj], g) < .98f;
                for (int a = 0; a < 16; a++)
                {
                    var dd = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward; var prev = K.Pos;
                    for (float s = .25f; s <= Mathf.Min(1.5f, hd + .3f) + .01f; s += .25f)
                    {
                        var q = K.Pos + dd * s; q.y = k.Ground(new Vector3(q.x, prev.y + .6f, q.z));
                        if (!k.Walk(q) || q.y - prev.y > .7f || prev.y - q.y > 1.3f) break;
                        prev = q;
                    }
                    if ((prev - K.Pos).sqrMagnitude < .04f) continue;
                    var e = g - prev; long k2 = (long)Mathf.FloorToInt(prev.x * 2) * 100000 + Mathf.FloorToInt(prev.z * 2); int v2; seen.TryGetValue(k2, out v2);
                    float sc = new Vector2(e.x, e.z).magnitude + Mathf.Abs(e.y) * 2 + v2 * .8f;
                    if (onSt) sc += Mathf.Max(0, SegLat(prev, w[wj], g) - .45f) * 2f; // ilu 56l: trepi keskele (T15 alla: Klotsu läks 0,6 m keskjoonest kõrvale, kapsel tabas äärekivi 0,73 m kõrgemal); ilu 56m: ainult siis, kui Klotsu on juba trepil (T0 jalamil 1,25 m trepist läänes tõmbas trahv ta otse käsipuu vastu; ahela tasane lähenemislõik ei ole trepp)
                    if (sc < bs) { bs = sc; bp = prev; }
                }
                if (bs > 1e8f)
                {   // ilu 44: miks – Walk() põhjus Klotsu kohal ja 0,25 m sihi suunas / küljele / tagasi
                    var gd = new Vector3(d.x, 0, d.z).normalized; var sb = new System.Text.StringBuilder("trepp: kõik suunad kinni | Pos: " + (k.WalkR(K.Pos, true) ?? "vaba"));
                    foreach (int ang in new[] { 0, 90, -90, 180 })
                    {
                        var q = K.Pos + Quaternion.Euler(0, ang, 0) * gd * .25f; q.y = k.Ground(new Vector3(q.x, K.Pos.y + .6f, q.z));
                        sb.Append(" | " + ang + "° (dy " + F2(q.y - K.Pos.y) + "): " + (k.WalkR(q, true) ?? "vaba"));
                    }
                    Note(K, sb.ToString()); break;
                }
                K.GoTo(bp, K.WalkSpeed * 1.4f); var sp0 = K.Pos; int st0 = K.StopN;
                float tw = Time.time; while (Time.time - tw < .9f && (K.Pos - bp).sqrMagnitude > .01f) yield return null;
                lastBp = bp; lastMiss = new Vector2(K.Pos.x - bp.x, K.Pos.z - bp.z).magnitude; if ((K.Pos - sp0).magnitude < .05f) nStill++; else nMove++; if (K.StopN > st0) { nStop++; stopWhy = F3(K.StopP) + " " + (k.WalkR(K.StopP, true) ?? "walk ok") + (k.Walk(K.Pos) ? "" : " (Pos ka mitte)"); } // ilu 55c: kas valitud samm tehti (T15/T27/T29/T33 „ees“ ja walk vabad, aga ei edene)
            }
            res[0] = false; yr[0] = K.Pos.y;
        }
        void Info(Klotsu K, string s) { tee.Append(F2(Time.time - Sfx.LogT0)).Append("\t").Append(teeKoht).Append("\t\t").Append(F3(K.Pos)).Append("\t\t\t\t\t\t\t\t\tINFO ").Append(s).Append('\n'); Debug.Log("[K] tee INFO " + teeKoht + ": " + s); }
        /// ilu 46: mis on Klotsu ees sihi suunas (kiired 0,3/0,8/1,2 m kõrgusel, 2 m) ja kapsli sees 0,4 m ees – põrkekehade nimed (EI-kohtade põhjus)
        /// ilu 49: tabatud kolmnurga tipud (MeshCollider), et leida seina päritolu
        static string TriTxt(RaycastHit h)
        {
            var mc = h.collider as MeshCollider; if (mc == null || mc.sharedMesh == null || !mc.sharedMesh.isReadable || h.triangleIndex < 0) return "";
            var ms = mc.sharedMesh; var tri = ms.triangles; int ti = h.triangleIndex * 3; if (ti + 2 >= tri.Length) return ""; var vv = ms.vertices; var tr = mc.transform;
            return " [" + ms.name + " #" + h.triangleIndex + " " + tr.TransformPoint(vv[tri[ti]]).ToString("F2") + tr.TransformPoint(vv[tri[ti + 1]]).ToString("F2") + tr.TransformPoint(vv[tri[ti + 2]]).ToString("F2") + " n " + h.normal.ToString("F2") + " @ " + h.point.ToString("F2") + "]";
        }
        /// ilu 51: Walk põhjus 0,2/0,35/0,5 m ees (Klotsu peatub, kui WalkR != null)
        static string WalkWhy(Kodu2 k, Vector3 p, Vector3 d)
        {
            d.y = 0; if (d.sqrMagnitude < 1e-4f || k == null) return ""; d.Normalize(); var sb = new System.Text.StringBuilder(" | walk:");
            foreach (float s in new[] { .2f, .35f, .5f }) { var q = p + d * s; sb.Append(' ').Append(s.ToString("0.00")).Append("m ").Append(k.WalkR(q, true) ?? "ok").Append(" (g ").Append(k.Ground(q).ToString("F2")).Append(");"); }
            return sb.ToString();
        }
        static string Ees(Vector3 p, Vector3 d)
        {
            d.y = 0; if (d.sqrMagnitude < 1e-4f) return "-"; d.Normalize(); var sb = new System.Text.StringBuilder();
            foreach (float hy in new[] { .3f, .8f, 1.2f }) { RaycastHit h; sb.Append(hy.ToString("0.0")).Append("m:"); if (Physics.Raycast(p + Vector3.up * hy, d, out h, 2f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) { sb.Append(h.collider.name).Append(' ').Append(h.distance.ToString("0.00")).Append(TriTxt(h)); } else sb.Append('-'); sb.Append("; "); }
            var c = p + d * .4f; var cs = Physics.OverlapCapsule(c + Vector3.up * .55f, c + Vector3.up * 1.4f, .25f, Kodu2.NoFence, QueryTriggerInteraction.Ignore);
            sb.Append("kapsel:"); var seen = new System.Collections.Generic.HashSet<string>(); foreach (var x in cs) if (seen.Add(x.name)) sb.Append(' ').Append(x.name);
            RaycastHit g; if (Physics.Raycast(c + Vector3.up * 2f, Vector3.down, out g, 4f, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) sb.Append("; maa ees ").Append(g.collider.name).Append(" y ").Append(g.point.y.ToString("0.00"));
            return sb.ToString();
        }
        void Note(Klotsu K, string s) { tee.Append(F2(Time.time - Sfx.LogT0)).Append("\t").Append(teeKoht).Append("\t\t").Append(F3(K.Pos)).Append("\t\t\t\t\t\t\t\t\tMÄRKUS ").Append(s).Append('\n'); Debug.Log("[K] tee MÄRKUS " + teeKoht + ": " + s); }
        /// ahne kõndija: proovib sihi suunda, siis kõrvale kuni ±150°; 6 s ilma lähenemata = märkus ja edasi
        IEnumerator WalkTo(Kodu2 k, Klotsu K, Vector3 goal, bool run, float maxT, float near = 3.5f)
        {
            float t0 = Time.time, best = 1e9f, bestT = Time.time; bool why = false;
            var ban = new System.Collections.Generic.List<Vector3>(); bool mem = !Env.Hide("kondijamalu"); float stp = Env.Hide("kondija25") ? .5f : .25f; // ilu 57k: samm 0,25 m (0,5 m vahel jäi müürisakk vahele) + suund, kuhu Klotsu ei liikunud, keelatud kuni edasiminekuni
            while (Time.time - t0 < maxT)
            {
                var d = goal - K.Pos; d.y = 0; float dist = d.magnitude;
                if (dist < near) yield break;
                if (dist < best - .5f) { best = dist; bestT = Time.time; ban.Clear(); }
                if (Time.time - bestT > 6) { Note(K, "ei pääse edasi (" + F2(dist) + " m sihini) @ " + F3(K.Pos) + " | ees: " + Ees(K.Pos, d) + WalkWhy(k, K.Pos, d) + " | olek: " + K.Dbg() + (K.StopN > 0 ? " | stopP " + F3(K.StopP) + " (Δ " + F3(K.StopP - K.Pos) + "): " + (k.WalkR(K.StopP, true) ?? "vaba") + " [" + k.GroundDbg(K.StopP) + "]" : "") + ", Pos: " + (k.WalkR(K.Pos, true) ?? "vaba") + " | kaadrid: " + K.Trail() + " | keelud " + ban.Count); yield break; }
                var dir = d / dist; Vector3 step = Vector3.zero; bool ok = false;
                foreach (var a in new[] { 0, 25, -25, 50, -50, 80, -80, 115, -115, 150, -150 })
                {
                    var dd = Quaternion.Euler(0, a, 0) * dir; var prev = K.Pos; ok = true;
                    bool bn = false; foreach (var bd in ban) if (Vector3.Dot(bd, dd) > .93f) { bn = true; break; } if (bn) { ok = false; continue; }
                    for (float s = stp; s <= 2.01f; s += stp)
                    {
                        var q = K.Pos + dd * s; q.y = k.Ground(new Vector3(q.x, prev.y + .6f, q.z));
                        if (!k.Walk(q) || q.y - prev.y > .7f || prev.y - q.y > 1.3f) { ok = s > 1.1f; break; }
                        prev = q;
                    }
                    if (ok) { step = prev; break; }
                }
                if (!ok && ban.Count > 0) { ban.Clear(); yield return null; continue; } // kõik vabad suunad keelatud → proovi uuesti
                if (!ok) { Note(K, "kõik suunad kinni"); yield break; }
                var p0 = K.Pos; K.GoTo(step, run ? K.RunSpeed : K.WalkSpeed);
                yield return new WaitForSeconds(.35f);
                if (mem) { var sd0 = step - p0; sd0.y = 0; var mv = K.Pos - p0; mv.y = 0; if (sd0.sqrMagnitude > .01f && Vector3.Dot(mv, sd0.normalized) < .12f) ban.Add(sd0.normalized); }
                if (!why && (K.Pos - p0).magnitude < .03f)
                {   // ilu 42d: Klotsu ei liigu, kuigi kõndija leidis vaba sammu → logi, mis Walk() keelab (Klotsu ise kontrollib Walk(Pos + vel·dt) praegusel kõrgusel)
                    why = true; var sd = step - K.Pos; sd.y = 0; sd.Normalize(); var np = K.Pos + sd * .1f;
                    var q5 = K.Pos + sd * .5f; q5.y = k.Ground(new Vector3(q5.x, K.Pos.y + .6f, q5.z));
                    Note(K, "liikumine kinni: siht " + F3(step) + ", maa " + F2(k.Ground(K.Pos)) + ", grounded " + K.Grounded + " | Pos: " + (k.WalkR(K.Pos, true) ?? "vaba") + " | 0,1 m: " + (k.WalkR(np, true) ?? "vaba") + " | 0,5 m (y " + F2(q5.y) + "): " + (k.WalkR(q5, true) ?? "vaba") + " | olek: " + K.Dbg() + " | stopP " + F3(K.StopP) + " (Δ " + F3(K.StopP - K.Pos) + "): " + (k.WalkR(K.StopP, true) ?? "vaba") + " [" + k.GroundDbg(K.StopP) + "], Pos: " + (k.WalkR(K.Pos, true) ?? "vaba"));
                }
            }
            Note(K, "aeg läbi");
        }
        /// trepist/terrassidest üles: 16 suunast see 2 m samm, mis tõstab kõige rohkem (veidi sihi poole), käidud kohti väldib; 12 s ilma tõusuta = valmis
        IEnumerator Climb(Kodu2 k, Klotsu K, Vector3 goal, float maxT)
        {
            float t0 = Time.time, top = K.Pos.y, topT = Time.time; var seen = new System.Collections.Generic.Dictionary<long, int>();
            while (Time.time - t0 < maxT && Time.time - topT < 12)
            {
                long key = (long)Mathf.FloorToInt(K.Pos.x) * 100000 + Mathf.FloorToInt(K.Pos.z); int nv; seen.TryGetValue(key, out nv); seen[key] = nv + 1;
                var tg = goal - K.Pos; tg.y = 0; tg.Normalize(); float best = -1e9f; Vector3 bestP = K.Pos;
                for (int a = 0; a < 16; a++)
                {
                    var dd = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward; var prev = K.Pos; bool ok = true;
                    for (float s = .5f; s <= 2.01f && ok; s += .5f)
                    {
                        var q = K.Pos + dd * s; q.y = k.Ground(new Vector3(q.x, prev.y + .6f, q.z));
                        if (!k.Walk(q) || q.y - prev.y > .7f || prev.y - q.y > 1.3f) ok = false; else prev = q;
                    }
                    if ((prev - K.Pos).sqrMagnitude < 1) continue;
                    long k2 = (long)Mathf.FloorToInt(prev.x) * 100000 + Mathf.FloorToInt(prev.z); int v2; seen.TryGetValue(k2, out v2);
                    float sc = (prev.y - K.Pos.y) * 3 + Vector3.Dot(dd, tg) * .6f - v2 * 1.5f;
                    if (sc > best) { best = sc; bestP = prev; }
                }
                if (best < -1e8f) { Note(K, "trepp: kõik suunad kinni"); yield break; }
                K.GoTo(bestP, K.RunSpeed * .8f);
                yield return new WaitForSeconds(.45f);
                if (K.Pos.y > top + .3f) { top = K.Pos.y; topT = Time.time; }
            }
            Info(K, "trepp: tõusin " + F2(top) + " m kõrgusele");    // ilu 37: info, mitte märkus – trepi lõpp on terrass (linnamäel ≈ 30 m), järgmine trepp algab terrassi teises otsas
        }
        /// kitsas koht: tiir ümber (kaamera pöördub, Klotsu kõnnib väikese ringi)
        IEnumerator Wander(Kodu2 k, Klotsu K, float sec)
        {
            float t0 = Time.time; int i = 0;
            while (Time.time - t0 < sec)
            {   // 8 suunda × 3 kaugust: robot 6 seisis müüri peal 7 s, sest 5 juhuslikku 2,5 m suunda olid kõik serva taga
                bool moved = false;
                for (int a = 0; a < 8 && !moved; a++)
                    foreach (var r in new[] { 2.5f, 1.5f, 1f })
                    {
                        var d = Quaternion.Euler(0, (i + a * 3) * 45, 0) * Vector3.forward; var q = K.Pos + d * r; q.y = k.Ground(new Vector3(q.x, K.Pos.y + .5f, q.z));
                        if (k.Walk(q) && Mathf.Abs(q.y - K.Pos.y) < 1.2f) { K.GoTo(q, K.WalkSpeed); moved = true; break; }
                    }
                if (!moved) Note(K, "kitsas: ühtki kõnnitavat suunda 1–2,5 m (Klotsu kinni?)");
                i++;
                yield return new WaitForSeconds(1.4f);
            }
        }
        /// lähim kõnnitav punkt, mille taga 1 m on kuristik või vesi
        static Vector3? Edge(Kodu2 k, Vector3 c, float rad)
        {
            Vector3? best = null; float bd = 1e9f;
            for (float r = 2; r <= rad; r += 1.5f)
                for (int a = 0; a < 24; a++)
                {
                    var d = Quaternion.Euler(0, a * 15, 0) * Vector3.forward; var q = c + d * r; q.y = k.Ground(new Vector3(q.x, c.y + 2, q.z));
                    if (!k.Walk(q)) continue;
                    var o = q + d * 1.2f; o.y = k.Ground(new Vector3(o.x, q.y + .5f, o.z));
                    if (!k.Walk(o) && o.y < q.y - .4f && r < bd) { bd = r; best = q; }
                }
            return best;
        }
        float blockT, stillT, hidT, stillN = -1, camDbgT = -9; Vector3 stillP;
        /// kaadri keskosa (40 %) heleduse hajuvus: väike = ekraan täis kaljut/seina/varikatust
        static float Spread(Texture2D t)
        {
            float s = 0, s2 = 0; int n = 0;
            for (int j = 0; j < 16; j++) for (int i = 0; i < 16; i++)
                {
                    var c = t.GetPixelBilinear(.3f + i * .4f / 15, .3f + j * .4f / 15); float l = c.r * .3f + c.g * .59f + c.b * .11f; s += l; s2 += l * l; n++;
                }
            float m = s / n; return Mathf.Sqrt(Mathf.Max(0, s2 / n - m * m));
        }
        IEnumerator TeeLog(Kodu2 k, Klotsu K)
        {
            var cam = CamRig.I; float fpsT = 0; int fpsN = 0; float fps = 0, next = Time.time;
            var dirs = new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back, Vector3.up, Vector3.down, new Vector3(1, 0, 1).normalized, new Vector3(-1, 0, 1).normalized, new Vector3(1, 0, -1).normalized, new Vector3(-1, 0, -1).normalized };
            var eof = new WaitForEndOfFrame(); stillP = K.Pos; stillT = Time.time;
            while (teeOn)
            {
                yield return eof;
                fpsT += Time.unscaledDeltaTime; fpsN++; if (fpsT > .5f) { fps = fpsN / fpsT; fpsT = 0; fpsN = 0; }
                bool tight = false; // kitsas: sein/maja 1,5 m kaugusel keskkõrgusel (põrand ei loe)
                for (int a = 0; a < 8 && !tight; a++) tight = Physics.Raycast(K.Pos + Vector3.up * 1.2f, Quaternion.Euler(0, a * 45, 0) * Vector3.forward, 1.5f, Kodu2.NoTerrain, QueryTriggerInteraction.Ignore);
                blockT = cam.LastBlocked ? blockT + Time.deltaTime : 0;
                if (cam.TargetHidden) hidT += Time.deltaTime;
                else if (hidT > 0) { Note(K, ummik ? "ummik T16 (paigutus): peitus " + F2(hidT) + " s" : "Klotsu peidus " + F2(hidT) + " s (kaamera lähedal)"); hidT = 0; }
                if ((K.Pos - stillP).sqrMagnitude > .09f) { stillP = K.Pos; stillT = Time.time; }
                if (Time.time < next && !(tight && Time.time - lastTight > 6)) continue;
                var cp = cam.transform.position; float wall = 9;
                foreach (var d in dirs) { RaycastHit h; if (Physics.Raycast(cp, d, out h, 2, Kodu2.NoFence, QueryTriggerInteraction.Ignore)) wall = Mathf.Min(wall, h.distance); }
                float camG = cp.y - cam.GroundAt(cp), kh = K.Pos.y - k.Ground(K.Pos + Vector3.up * .05f), gap = K.FootGap(), gr = k.NearGrass;
                var err = new System.Text.StringBuilder();
                if (cam.LastInside) { err.Append("VIGA kaamera on objekti sees; "); if (Time.time - camDbgT > 2) { camDbgT = Time.time; Note(K, "kaamera: " + cam.Dbg()); } }
                if (cam.View != 1 && camG < .2f) err.Append("VIGA kaamera maa sees (" + F2(camG) + " m); ");
                if (cam.View != 1 && k.VisTree(cp)) err.Append("VIGA kaamera puu sees; ");
                { var hd = cp - (K.Pos + Vector3.up * 1.55f); float hz = new Vector2(cp.x - K.Pos.x, cp.z - K.Pos.z).magnitude; // ilu 40b: kaamera Klotsu peas/kehas, Klotsu nähtav
                  if (cam.View != 1 && !cam.TargetHidden && (hd.magnitude < .9f || (hz < .45f && cp.y > K.Pos.y && cp.y < K.Pos.y + 2.1f))) err.Append("VIGA kaamera Klotsu sees (pea keskmest " + F2(hd.magnitude) + " m); "); }
                if (K.Grounded && kh > .15f) err.Append("VIGA Klotsu hõljub (" + F2(kh) + " m); ");
                if (K.Grounded && kh < -.15f) err.Append("VIGA Klotsu vajub maasse (" + F2(kh) + " m); ");
                if (K.Grounded && K.Speed > .8f && Mathf.Abs(gap) > .09f) err.Append("VIGA tald ei ole maas (" + F2(gap) + " m); ");
                if (cam.View == 0 && gr < 1.5f) err.Append("VIGA rohututt kaamera ees (" + F2(gr) + " m); ");
                if (cam.View != 1 && blockT > .5f) { err.Append("VIGA vaade Klotsuni kinni " + F2(blockT) + " s; "); if (Time.time - camDbgT > 2) { camDbgT = Time.time; Note(K, "kaamera: " + cam.Dbg()); } }
                if (wall < .4f) { err.Append("VIGA sein/maa kaamerast " + F2(wall) + " m; "); if (Time.time - camDbgT > 2) { camDbgT = Time.time; Note(K, "kaamera: " + cam.Dbg()); } } // ilu 57m
                if (cam.View != 1 && k.NearObj < .4f) err.Append("VIGA asi kaamerast " + F2(k.NearObj) + " m; ");
                if (Time.time - stillT > 5) { err.Append("VIGA Klotsu paigal " + F2(Time.time - stillT) + " s; "); if (stillN != stillT) { stillN = stillT; Note(K, "paigal – viimased kaadrid (f vaba, s±nurk libiseb, a üle riba, x peatus, k kinni→välja, l õhus): " + K.Trail() + "| olek: " + K.Dbg()); } } // ilu 57k
                if (cam.View == 0)
                {   // Klotsu ekraanil > 35 % kõrgusest = kaamera liiga lähedal; kaamera alt üles
                    var cc = cam.Cam; var v0 = cc.WorldToViewportPoint(K.Pos); var v1 = cc.WorldToViewportPoint(K.Pos + Vector3.up * 2f);
                    if (!cam.TargetHidden && v0.z > 0 && v1.z > 0 && Mathf.Abs(v1.y - v0.y) > .35f) { err.Append("VIGA Klotsu liiga suur ekraanil (" + F2(Mathf.Abs(v1.y - v0.y) * 100) + " %); "); if (Time.time - camDbgT > 2) { camDbgT = Time.time; Note(K, "kaamera: " + cam.Dbg()); } }
                    if (cp.y < K.Pos.y + .2f || cam.transform.forward.y > .05f) err.Append("VIGA kaamera vaatab alt üles; ");
                }
                if (err.Length > 0 && ummik) { ummikN++; var es = err.ToString().Replace("VIGA ", "ummik T16 (paigutus): "); err.Length = 0; err.Append(es); } // ilu 41b
                else if (err.Length > 0) { viga++; Debug.Log("[K] tee " + teeKoht + ": " + err); }
                string nm = "tee_" + teeN.ToString("D4");
                tee.Append(F2(Time.time - Sfx.LogT0)).Append('\t').Append(teeKoht).Append('\t').Append(CamRig.ViewName[cam.View]).Append('\t').Append(F3(K.Pos)).Append('\t').Append(F2(kh)).Append('\t').Append(F2(gap))
                   .Append('\t').Append(F3(cp)).Append('\t').Append(F2(camG)).Append('\t').Append(F2(wall)).Append('\t').Append(F2(cam.LastFull > 0 ? cam.LastDist / cam.LastFull : 0)).Append('\t').Append(F2(gr)).Append('\t').Append(F2(fps))
                   .Append('\t').Append(nm).Append(err.Length > 0 ? " " + err : "").Append('\n');
                var tx = ScreenCapture.CaptureScreenshotAsTexture();
                float sd = Spread(tx);
                if (sd < .035f && ummik) { ummikN++; tee.Append(F2(Time.time - Sfx.LogT0)).Append('\t').Append(teeKoht).Append("\t\t\t\t\t\t\t\t\t\t\t").Append(nm).Append(" ummik T16 (paigutus): kaadri keskosa ühevärviline\n"); }
                else if (sd < .035f) { viga++; Debug.Log("[K] tee " + teeKoht + ": VIGA kaadri keskosa ühevärviline (std " + F2(sd) + ")"); tee.Append(F2(Time.time - Sfx.LogT0)).Append('\t').Append(teeKoht).Append("\t\t\t\t\t\t\t\t\t\t\t").Append(nm).Append(" VIGA kaadri keskosa ühevärviline (std ").Append(F2(sd)).Append(")\n"); }
                File.WriteAllBytes(Path.Combine(dir, "pildid", nm + ".jpg"), tx.EncodeToJPG(80)); Destroy(tx); teeN++;
                if (tight && Time.time - lastTight > 6 && Time.time >= next - .5f)
                {   // kitsas koht: sama hetk teises vaates
                    lastTight = Time.time; int v0 = cam.View; var cst = cam.Save(); cam.SetView(v0 == 1 ? 0 : 1); // ilu 36: olek talletatakse → pärast pilti kaamera ei hüppa
                    for (int i = 0; i < 6; i++) yield return null;
                    yield return eof;
                    var t2 = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, "pildid", nm + "_kitsas_" + CamRig.ViewName[cam.View].ToLower() + ".jpg"), t2.EncodeToJPG(80)); Destroy(t2);
                    if (cam.LastInside && !ummik) { viga++; tee.Append(F2(Time.time - Sfx.LogT0)).Append('\t').Append(teeKoht).Append("\t").Append(CamRig.ViewName[cam.View]).Append("\t\t\t\t\t\t\t\t\t\tVIGA kitsas koht: kaamera objekti sees\n"); }
                    cam.SetView(v0); cam.Restore(cst);
                }
                next = Time.time + .5f;
            }
        }
        IEnumerator Settle(int frames) { for (int i = 0; i < frames; i++) yield return null; }
        void Shot(string n)
        {
            StartCoroutine(ShotEof(n));
        }
        /// ilu 26: soojendus 1,5 s, siis FPS 1 s keskmisena logisse ("[K] FPS <kaader> X"), siis pilt (HUD-i number on 0,5 s keskmine)
        IEnumerator ShotF(string n)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            float t0 = Time.realtimeSinceStartup; int f = 0; while (Time.realtimeSinceStartup - t0 < 1) { f++; yield return null; }
            Debug.Log("[K] FPS " + n + " " + (f / (Time.realtimeSinceStartup - t0)).ToString("0.0"));
            yield return ShotEof(n);
        }
        IEnumerator ShotEof(string n)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, "pildid", n + ".jpg"), t.EncodeToJPG(93)); Destroy(t);
            Debug.Log("[K] pilt " + n);
        }

        void Finish()
        {
            File.WriteAllLines(Path.Combine(dir, "heli.tsv"), Sfx.Log.ToArray());
            WriteProbe();
            Sfx.I.DumpClips(Path.Combine(dir, "wav"));
            File.WriteAllText(Path.Combine(dir, "info.txt"), "fps\t" + fps + "\nframes\t" + frame + "\nseq\t" + seq + "\nscreen\t" + Screen.width + "x" + Screen.height + "\ngpu\t" + SystemInfo.graphicsDeviceName + "\n");
            Debug.Log("[K] salvestus valmis: " + frame + " kaadrit");
            foreach (var mc in FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) mc.sharedMesh = null; RenderTexture.active = null; foreach (var cm in Camera.allCameras) cm.targetTexture = null; GL.Flush(); // D3D12Core 0xc0000005: renderdussihtmärgid lahti // 0xC0000005 sulgemisel (klotsid): füüsika võrgud lahti enne füüsika mooduli sulgemist
            Application.Quit(0);
        }
    }
}
