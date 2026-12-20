// Päeva tund Unitys: Muinasjuturaamatu leht (B) ja Lava (C) O-208 ja hittmängu kujundusstandardi järgi, Klotsu kool, hingamine, tunni lõpp.
// Kasutus saarel: OppeAken.Ava(() => { /* saareaeg */ });  Robot: OppeAken.Ava(null, robot: true) või käsurida -koppe.
// Seis: PlayerPrefs "klotsi_oppe_seis" (edusamme ei nullita; ainult vanema nupp OppeAken.Nulli()).
// Kujundus (Otti pildid 26.11): B = puidust päis (tagasi, koha nimesilt, ⭐), pärgamendileht puitraamiga, 3D Klotsu vasakul üleval,
// küsimus tema kõrval + kuldne 🔊, katkendjoon, suur pilt; paksud puitnupud lehe all. C = maailm terav, Klotsu suur, valge mull, ümarad kivinupud.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Klotsi.Oppe
{
    public class OppeAken : MonoBehaviour
    {
        public const string PREF = "klotsi_oppe_seis";
        public static OppeAken I;
        /// saare lõim võib liigutada kaamera oskuse kohta saarel (ala: read/math/logic/world/feel), enne kui maailm hägustub
        public static Action<string> KohtAlal;
        /// C-laval: Klotsu suureks maailmas (saare lõim paneb kaamera Klotsu juurde); false = tagasi. Kui see on antud, lehel Klotsut C-s ei joonistata.
        public static Action<bool> LavaMaailmas;
        public static bool KasRobot { get { return Environment.GetCommandLineArgs().Contains("-koppe"); } }
        /// robot: algseis (null = tühi, esimene päev); robotipiltide arv
        public static OppeSeis RobotiSeis; public static int MaxPilte = 30;
        /// B-lehe ajal maailm seisab (true): leht kasutab ühte hägustatud kaadrit ja peakaamera on väljas; saar võib siin peatada ka loomad, vee jms
        public static Action<bool> MaailmPaus;

        Action onDone; bool robot; OppeSisu C; OppeSeis S; PaevaTund T; OppeHeli H; System.Random rnd;
        Canvas canvas; RectTransform root, page; RawImage hagu; Image toon; RenderTexture rt; Camera cam; KlotsuPilt klotsu;
        Kujundus? kuju; string lastJuhis, koht = ""; int tahti; readonly List<Canvas> peidetud = new List<Canvas>(); readonly List<string> log = new List<string>(); int shots;

        public static OppeAken Ava(Action onDone, bool robot = false, bool lyhike = false)
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("Oppetund"); I = go.AddComponent<OppeAken>();
            I.onDone = onDone; I.robot = robot || KasRobot; I.Alusta(lyhike); return I;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RobotKasurealt()
        {
            if (!KasRobot) return;
            var go = new GameObject("OppeRobot"); DontDestroyOnLoad(go); go.AddComponent<OppeRobotAlgus>();
        }
        public static OppeSeis LaeSeis() { return OppeSeis.FromJson(PlayerPrefs.GetString(PREF, "")); }
        /// ainult vanema nupp „Alusta algusest“ (lapse reegel: automaatselt ei nullita)
        public static void Nulli() { PlayerPrefs.DeleteKey(PREF); PlayerPrefs.Save(); }

        void Alusta(bool lyhike)
        {
            var ta = Resources.Load<TextAsset>("Oppe/sisu");
            if (ta == null) { Debug.LogError("Oppe/sisu.json puudub – käivita tools/unity/oppe_eksport.py"); Sulge(); return; }
            C = OppeSisu.Lae(ta.text); rnd = new System.Random();
            // robot alustab alati tühjalt (esimene päev: uus oskus + Klotsu kool) ega puutu lapse salvestust
            S = robot ? (RobotiSeis ?? new OppeSeis()) : LaeSeis();
            T = new PaevaTund(C, S, Environment.TickCount, lyhike);
            H = new OppeHeli(gameObject) { Vaikne = robot, Kiirus = robot ? 20 : 1 };
            Ehita();
            StartCoroutine(Tund(lyhike));
        }

        // ---------------- ekraan ----------------
        void Ehita()
        {
            if (EventSystem.current == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>(); }
            canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var cs = gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1080, 1920); cs.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)transform;
            // saare liides (juhtkang, nupud) peitu tunni ajaks; Sulge() taastab
            foreach (var c in Resources.FindObjectsOfTypeAll<Canvas>())
                if (c != canvas && c.isRootCanvas && c.enabled && c.gameObject.scene.IsValid() && c.gameObject.activeInHierarchy) { c.enabled = false; peidetud.Add(c); }
            // hägune maailm: kaamera renderdab väikesesse pilti, mis venitatakse üle ekraani (odav hägu, telefon jahedam)
            hagu = OppeUi.Raw(root, null, Vector2.zero); OppeUi.Place(hagu.rectTransform, 0, 0, 1, 1); hagu.enabled = false; hagu.raycastTarget = true;
            toon = OppeUi.Box(root, "toon", new Color(.98f, .9f, .72f, .28f), false); OppeUi.Place(toon.rectTransform, 0, 0, 1, 1); toon.raycastTarget = true;
            klotsu = KlotsuPilt.Tee();
        }

        void Hagu(bool on)
        {
            if (cam == null) cam = Camera.main;
            if (on && cam != null)
            {
                if (rt == null) { rt = new RenderTexture(Mathf.Max(64, Screen.width / 8), Mathf.Max(64, Screen.height / 8), 16); rt.filterMode = FilterMode.Bilinear; }
                cam.targetTexture = rt; cam.enabled = true; hagu.texture = rt; hagu.enabled = true; toon.color = new Color(.3f, .22f, .14f, .32f);
                // kiirus (S25 FE): saar ei renderdu lehe taga edasi – kaks kaadrit pildiks, siis kaamera välja
                if (kulm != null) StopCoroutine(kulm); kulm = StartCoroutine(Kulmuta());
            }
            else
            {
                if (kulm != null) { StopCoroutine(kulm); kulm = null; }
                if (cam != null) cam.enabled = true;
                if (paus) { paus = false; if (MaailmPaus != null) MaailmPaus(false); }
                if (cam != null && cam.targetTexture == rt) cam.targetTexture = null;
                hagu.enabled = false; toon.color = new Color(1, 1, 1, cam == null ? 1 : 0.02f);
                if (cam == null) toon.color = new Color(.55f, .75f, .62f, 1);
            }
        }

        Coroutine kulm; bool paus;
        IEnumerator Kulmuta()
        {
            yield return null; yield return null;
            if (cam != null && cam.targetTexture == rt) { cam.enabled = false; paus = true; if (MaailmPaus != null) MaailmPaus(true); }
            kulm = null;
        }

        // ---------- paigutus (CanvasScaler 1080×1920, match 0,5: telefon püsti ~980×2120, arvuti/telefon rõhti ~1920×1080) ----------
        static Vector2 Louend()
        {
            float W = Mathf.Max(1, Screen.width), H = Mathf.Max(1, Screen.height);
            float sc = Mathf.Pow(2, Mathf.Lerp(Mathf.Log(W / 1080f, 2), Mathf.Log(H / 1920f, 2), .5f));
            return new Vector2(W / sc, H / sc);
        }
        /// telefoni lõige/nupuriba lõuendi ühikutes: x vasak, y üla, z parem, w all
        static Vector4 Turv()
        {
            var L = Louend(); var sa = Screen.safeArea; float sx = L.x / Mathf.Max(1, Screen.width), sy = L.y / Mathf.Max(1, Screen.height);
            return new Vector4(sa.xMin * sx, (Screen.height - sa.yMax) * sy, (Screen.width - sa.xMax) * sx, sa.yMin * sy);
        }
        /// koht vanema vasakust ülanurgast (ühikutes)
        static RectTransform Px(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        static RectTransform Ala(RectTransform parent, string name, float x, float y, float w, float h) { return Px(OppeUi.Rt(parent, name), x, y, w, h); }

        /// üks leht: kõik osad ja nende mõõdud
        class Leht
        {
            public RectTransform Root, Parg, KlotsuR, KysR, SisuR, ValikR, Taht; public Text Kys, TahtTekst; public Plaat Kuula;
            public bool B; public float W, H, M, Pea, RidaH;
        }

        /// valikuRead: 0 = valikuid pole (leht ulatub alla), -1 = üks kuldne põhinupp, n = n rida valikunuppe
        Leht UusLeht(Kujundus k, string pais, int nr, int kokku, int valikuRead, Action kuula)
        {
            if (page != null) Destroy(page.gameObject);
            if (kuju != k) { Hagu(k == Kujundus.B); if (LavaMaailmas != null) LavaMaailmas(k == Kujundus.C); kuju = k; }
            var L = Louend(); float W = L.x, H = L.y; var sa = Turv(); bool roht = W > H * 1.05f, B = k == Kujundus.B;
            page = OppeUi.Rt(root, B ? "Muinasjuturaamat" : "Lava"); OppeUi.Place(page, 0, 0, 1, 1);
            var l = new Leht { Root = page, B = B, W = W, H = H };
            float m = l.M = roht ? H * .035f : W * .04f;
            float hb = l.Pea = roht ? Mathf.Clamp(H * .105f, 84, 120) : Mathf.Clamp(W * .125f, 100, 140);
            float top = sa.y + m * .6f, xl = sa.x + m, xr = W - sa.z - m;

            // ülariba: tagasi vasakul, B-s koha nimesilt ja ⭐ loendur, täpid (mitmes ülesanne)
            var back = B ? OppeUi.TeePlaat(page, "tagasi", OppeUi.Puit, OppeUi.PuitTume, OppeUi.PuitSygav, hb * .08f, true, () => StartCoroutine(Katkesta()))
                         : OppeUi.TeePlaat(page, "tagasi", OppeUi.Kivi, OppeUi.KiviServ, OppeUi.KiviAlus, hb * .08f, true, () => StartCoroutine(Katkesta()));
            Px(back.Root, xl, top, hb, hb); OppeUi.Nool(back.Sisu, hb * .92f, B ? OppeUi.Pilv : OppeUi.Tint);
            float dotsY = top + hb * .5f, dotsX = xr, dotsW = 0; bool dotsRight = !B;
            if (B)
            {
                float lw = hb * 1.75f, lh = hb * .8f;
                var lo = OppeUi.TeePlaat(page, "tähed", OppeUi.PuitTume, OppeUi.PuitSygav, OppeUi.PuitSygav, hb * .06f, false, null); lo.B.interactable = false;
                Px(lo.Root, xr - lw, top + (hb - lh) * .5f, lw, lh); l.Taht = lo.Root;
                var st = OppeUi.Emoji("⭐"); if (st != null) { var si = OppeUi.Raw(lo.Sisu, st, new Vector2(lh * .62f, lh * .62f)); var sr = si.rectTransform; sr.anchorMin = sr.anchorMax = new Vector2(.3f, .5f); sr.anchoredPosition = Vector2.zero; }
                l.TahtTekst = OppeUi.Txt(lo.Sisu, tahti.ToString(), (int)(lh * .5f), OppeUi.KuldHele); OppeUi.Place(l.TahtTekst.rectTransform, .48f, 0, .96f, 1);
                float a0 = xl + hb + m * .9f, a1 = xr - lw - m * .9f, bw = Mathf.Min(a1 - a0, roht ? W * .42f : 760), bh = hb * .78f, bx = (a0 + a1 - bw) * .5f;
                Nimesilt(page, pais, bx, top + (hb - bh) * .5f, bw, bh);
                dotsY = top + hb + hb * .2f; dotsX = W * .5f;
            }
            if (kokku > 0) Tapid(page, nr, kokku, dotsX, dotsY, hb, dotsRight);

            // valikute ala all (pöidla kõrgusel)
            float rowH = l.RidaH = roht ? Mathf.Clamp(H * .19f, 150, 230) : B ? Mathf.Clamp(W * .22f, 170, 270) : Mathf.Clamp(W * .27f, 190, 300);
            float vh = valikuRead > 0 ? rowH * valikuRead + (valikuRead - 1) * m * .5f : valikuRead < 0 ? hb * 1.2f : 0;
            float yv = H - sa.w - m * 1.1f - vh;

            if (B)
            {
                float y0 = top + hb + (kokku > 0 ? hb * .45f : m * .4f), y1 = vh > 0 ? yv - m * .7f : H - sa.w - m * 1.1f;
                float pw = Mathf.Min(xr - xl, roht ? (y1 - y0) * 2.1f : 99999), x0 = (W - pw) * .5f, ph = y1 - y0;
                Raam(l, x0, y0, pw, ph);
                if (vh > 0) l.ValikR = Ala(page, "valikud", x0, yv, pw, vh);
                // pärgamendi sisu: Klotsu vasakul üleval (≥ 25 % ekraani laiusest), küsimus tema kõrval, 🔊 paremal, katkendjoon, siis suur pilt
                float iw = pw - 32, ih = ph - 32, pad = Mathf.Max(iw * .045f, 20);
                bool lai = iw / ih > 1.25f;
                float s = Mathf.Clamp(Mathf.Min(iw, ih) * (lai ? .14f : .13f), 78, 124);
                float kw, kh, kx, ky, qx, qy, qw, qh, sy0;
                if (!lai) { kw = Mathf.Max(iw * .3f, W * .26f); kh = kw * 1.25f; kx = pad * .4f; ky = pad * .3f; qx = kx + kw + pad * .3f; qy = pad * .5f; qh = kh * .8f; sy0 = ky + kh + pad * .2f; }
                else { kh = ih - pad; kw = Mathf.Min(kh / 1.25f, iw * .28f); kh = kw * 1.25f; kx = pad * .4f; ky = ih - kh - pad * .3f; qx = kx + kw + pad * .4f; qy = pad * .6f; qh = Mathf.Min(ih * .26f, 200); sy0 = qy + qh + pad * .5f; }
                qw = iw - qx - s - pad * .9f;
                l.KlotsuR = Ala(l.Parg, "klotsu", kx, ky, kw, kh); klotsu.Naita(l.KlotsuR, kw, kh);
                l.KysR = Ala(l.Parg, "küsimus", qx, qy, qw, qh);
                l.Kys = OppeUi.Txt(l.KysR, "", (int)Mathf.Clamp(qh * .3f, 44, 72), OppeUi.Tint, TextAnchor.MiddleLeft);
                OppeUi.Place(l.Kys.rectTransform, 0, 0, 1, 1);
                OppeUi.Kriips(l.Parg, qy + qh + pad * .15f, qx, iw - pad * .5f, new Color(OppeUi.Puit.r, OppeUi.Puit.g, OppeUi.Puit.b, .55f));
                if (kuula != null) { l.Kuula = KuulaNupp(l.Parg, s, kuula); Px(l.Kuula.Root, iw - pad * .5f - s, qy + (qh - s) * .5f, s, s); }
                float sx0 = lai ? qx : pad * .5f;
                l.SisuR = Ala(l.Parg, "sisu", sx0, sy0, iw - sx0 - pad * .5f, ih - sy0 - pad * .5f);
            }
            else
            {
                // lava: maailm terav; Klotsu suur (lehel, kui saar teda ise ette ei too), valge mull pildiga, küsimus nuppude kohal
                float s = Mathf.Clamp(hb * .8f, 76, 112), qh = roht ? H * .1f : W * .15f;
                float qy = yv - m * .5f - qh;
                l.KysR = Ala(page, "küsimus", xl, qy, xr - xl - s - m * .4f, qh);
                l.Kys = OppeUi.Varjuga(OppeUi.Txt(l.KysR, "", (int)Mathf.Clamp(qh * .36f, 48, 72), Color.white), new Color(.18f, .12f, .07f, .9f), 3);
                OppeUi.Place(l.Kys.rectTransform, 0, 0, 1, 1);
                if (kuula != null) { l.Kuula = KuulaNupp(page, s, kuula); Px(l.Kuula.Root, xr - s, qy + (qh - s) * .5f, s, s); }
                float bx, by, bw, bh;
                if (!roht) { bx = W * .35f; by = top + hb * 1.05f; bw = xr - bx; bh = Mathf.Min(bw * .95f, (qy - by) * .55f); }
                else { by = top + hb * .15f; bh = qy - by - m * .5f; bw = Mathf.Min(W * .46f, bh * 1.5f); bx = xr - bw - W * .04f; }
                var alus = OppeUi.Box(page, "mullivari", new Color(0, 0, 0, .18f)); alus.pixelsPerUnitMultiplier = roht ? .3f : .12f; Px(alus.rectTransform, bx + 6, by + 12, bw, bh);
                var mull = OppeUi.Box(page, "mull", new Color(1, 1, 1, .97f)); mull.pixelsPerUnitMultiplier = roht ? .3f : .12f; Px(mull.rectTransform, bx, by, bw, bh);
                float kx, ky, kw, kh;
                if (!roht) { kw = W * .58f; kh = kw * 1.25f; ky = Mathf.Min(by + bh * .8f, qy - kh - m * .2f); kx = sa.x + m * .2f; }
                else { kh = qy - (top + hb * .4f); kw = kh / 1.25f; kx = Mathf.Max(xl, bx - kw - W * .02f); ky = qy - kh; }
                // mulli saba: kaks väikest ringi Klotsu pea poole
                var t1 = OppeUi.Ring(page, "saba", new Color(1, 1, 1, .97f)); float r1 = Mathf.Min(bw, bh) * .09f;
                Px(t1.rectTransform, bx + (roht ? -r1 * .4f : bw * .05f), by + bh * (roht ? .62f : .9f), r1, r1);
                var t2 = OppeUi.Ring(page, "saba", new Color(1, 1, 1, .97f)); Px(t2.rectTransform, bx - r1 * (roht ? 1.4f : .5f), by + bh * (roht ? .7f : 1.02f), r1 * .6f, r1 * .6f);
                if (LavaMaailmas == null) { l.KlotsuR = Ala(page, "klotsu", kx, ky, kw, kh); klotsu.Naita(l.KlotsuR, kw, kh); }
                float pd = Mathf.Min(bw, bh) * (roht ? .1f : .16f);
                l.SisuR = Ala((RectTransform)mull.transform, "sisu", pd, pd, bw - 2 * pd, bh - 2 * pd);
                if (vh > 0) l.ValikR = Ala(page, "valikud", xl, yv, xr - xl, vh);
                // mull ja küsimus Klotsu ees
                mull.transform.SetAsLastSibling(); l.KysR.SetAsLastSibling(); if (l.Kuula != null) l.Kuula.Root.SetAsLastSibling();
            }
            return l;
        }

        /// pärgament puitraamiga (paksus all), servad tumedamad nagu vanal raamatul
        void Raam(Leht l, float x, float y, float w, float h)
        {
            var vari = OppeUi.Box(page, "raamivari", new Color(0, 0, 0, .25f)); vari.pixelsPerUnitMultiplier = .45f; Px(vari.rectTransform, x + 4, y + 16, w, h);
            var alus = OppeUi.Box(page, "raamialus", OppeUi.PuitSygav); alus.pixelsPerUnitMultiplier = .45f; Px(alus.rectTransform, x, y + 9, w, h);
            var raam = OppeUi.Box(page, "raam", OppeUi.PuitTume); raam.pixelsPerUnitMultiplier = .45f; Px(raam.rectTransform, x, y, w, h);
            var raam2 = OppeUi.Box(raam.transform, "raam2", OppeUi.Puit); raam2.pixelsPerUnitMultiplier = .5f; OppeUi.Place(raam2.rectTransform, 0, 0, 1, 1, 5, 5, 5, 5);
            var leht = OppeUi.Box(raam2.transform, "pärgament", OppeUi.Parg); leht.pixelsPerUnitMultiplier = .6f; OppeUi.Place(leht.rectTransform, 0, 0, 1, 1, 11, 11, 11, 11);
            var v = OppeUi.Raw(leht.transform, OppeUi.Vignett, Vector2.zero); OppeUi.Place(v.rectTransform, 0, 0, 1, 1);
            l.Parg = (RectTransform)leht.transform;
        }

        /// koha nimi puidust lindil (kuldsed rombid kõrval), tume kiri heledal – alati loetav
        static void Nimesilt(RectTransform page, string nimi, float x, float y, float w, float h)
        {
            foreach (var side in new[] { 0f, 1f })
            {
                var ots = OppeUi.Box(page, "lindiots", OppeUi.PuitTume, false); var orr = ots.rectTransform;
                Px(orr, x + side * w - h * .42f + (side == 0 ? h * .12f : -h * .12f), y + h * .3f, h * .84f, h * .84f * .82f); orr.localRotation = Quaternion.Euler(0, 0, side == 0 ? 8 : -8);
            }
            var alus = OppeUi.Box(page, "silt_alus", OppeUi.PuitTume); Px(alus.rectTransform, x, y + h * .07f, w, h);
            var serv = OppeUi.Box(page, "silt", OppeUi.Puit); Px(serv.rectTransform, x, y, w, h);
            var pind = OppeUi.Box(serv.transform, "silt_pind", new Color(1f, .93f, .78f)); OppeUi.Place(pind.rectTransform, 0, 0, 1, 1, 5, 5, 5, 5);
            var la = OppeUi.Box(pind.transform, "läige", new Color(1, 1, 1, .5f)); la.sprite = OppeUi.Fade; OppeUi.Place(la.rectTransform, 0, 0, 1, 1, 2, 2, 2, 2);
            var t = OppeUi.Txt(pind.transform, Tekst.Suur(nimi), (int)(h * .5f), OppeUi.PuitSygav); OppeUi.Place(t.rectTransform, .1f, 0, .9f, 1, 0, h * .04f, 0, 0);
            OppeUi.Romb((RectTransform)pind.transform, new Vector2(0, .5f), new Vector2(h * .3f, 0), h * .16f, OppeUi.KuldTume);
            OppeUi.Romb((RectTransform)pind.transform, new Vector2(1, .5f), new Vector2(-h * .3f, 0), h * .16f, OppeUi.KuldTume);
        }

        /// täpid: mitmes ülesanne (kuldne = tehtud), C-s tumedas pillis paremal üleval
        static void Tapid(RectTransform page, int nr, int kokku, float x, float y, float hb, bool paremal)
        {
            int n = Mathf.Min(kokku, 16); float w = hb * .26f, pw = n * w + w * .8f, ph = w * 1.5f;
            var r = OppeUi.Rt(page, "täpid");
            if (paremal) { Px(r, x - pw, y - ph * .5f, pw, ph); var bg = OppeUi.Box(r, "pill", new Color(.1f, .08f, .06f, .35f)); OppeUi.Place(bg.rectTransform, 0, 0, 1, 1); }
            else Px(r, x - pw * .5f, y - ph * .5f, pw, ph);
            for (int i = 0; i < n; i++)
            {
                var d = OppeUi.Ring(r, "täpp", i < nr - 1 ? OppeUi.Kuld : i == nr - 1 ? (paremal ? Color.white : OppeUi.Puit) : (paremal ? new Color(1, 1, 1, .35f) : new Color(.2f, .12f, .06f, .25f)));
                OppeUi.At(d.rectTransform, new Vector2(0, .5f), new Vector2(w * .9f + i * w, 0), new Vector2(w * .66f, w * .66f));
            }
        }

        Plaat KuulaNupp(RectTransform parent, float s, Action kuula)
        {
            var p = OppeUi.TeePlaat(parent, "kuula", OppeUi.Kuld, OppeUi.KuldTume, new Color(.7f, .47f, .1f), s * .07f, true, kuula);
            var e = OppeUi.Emoji("🔊"); if (e != null) OppeUi.Fit(p.Sisu, e, s * .52f, s * .52f);
            return p;
        }

        /// kuldne põhinupp puidust alusel (EDASI, SAAREAEG)
        Plaat Pohinupp(RectTransform ala, string tekst, Action onClick)
        {
            var sz = new Vector2(ala.sizeDelta.x, ala.sizeDelta.y); float w = Mathf.Min(sz.x * .8f, 720), h = Mathf.Min(sz.y, 150);
            var p = OppeUi.TeePlaat(ala, "põhinupp", OppeUi.Kuld, OppeUi.PuitTume, OppeUi.PuitSygav, h * .09f, false, onClick);
            OppeUi.At(p.Root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(w, h));
            var t = OppeUi.Txt(p.Sisu, Tekst.Suur(tekst), (int)(h * .44f), OppeUi.PuitSygav); OppeUi.Place(t.rectTransform, 0, 0, 1, 1);
            return p;
        }

        string KohaNimi(string pesaId)
        {
            var id = pesaId == null ? "" : pesaId.Split(':')[0];
            var a = C.Alad.FirstOrDefault(x => x.Id == id); return a != null ? a.Nimi : "Päeva tund";
        }
        static int Read(int n) { return n <= 4 ? 1 : 2; }

        // ---------------- tunni käik ----------------
        IEnumerator Tund(bool lyhike)
        {
            var esim = T.Kava.FirstOrDefault(p => p.K != Plokk.Soojendus) ?? T.Kava.FirstOrDefault();
            if (KohtAlal != null && esim != null) KohtAlal(esim.Id.Split(':')[0]);
            klotsu.Tee("wave", 1.6f);
            yield return Silt("📚", lyhike ? "VEEL ÜKS RING" : "PÄEVA TUND", C.Lause(lyhike ? "tuShort" : "tuIntro"));
            while (true)
            {
                var s = T.Jargmine();
                if (s.Lopp) break;
                if (s.Hinga) { yield return Hinga(s.Lause); continue; }
                if (KohtAlal != null && s.Pesa != null) KohtAlal(s.Pesa.Id.Split(':')[0]);
                if (s.Pesa != null) koht = KohaNimi(s.Pesa.Id);
                if (s.PlokiNimi != null) yield return Silt(s.PlokiEmoji, s.PlokiNimi, s.PlokiLause);
                if (s.Kool != null) { yield return Kool(s); T.KoolTehtud(s); }
                yield return Ylesanne(s);
            }
            var won = T.Lopeta(); Salvesta();
            yield return Lopp(won, lyhike);
            Logi(); Sulge();
        }

        void Salvesta() { if (robot) return; PlayerPrefs.SetString(PREF, S.ToJson()); PlayerPrefs.Save(); }

        IEnumerator Katkesta()
        {
            // pooleli tund: tehtu jääb kirja (õpitud vastused on juba seisus), saar ei avane enne tunni lõppu
            T.Lopeta(); Salvesta(); Logi(); Sulge(); yield break;
        }

        void Sulge()
        {
            StopAllCoroutines(); if (H != null) H.Stop();
            Hagu(false); if (LavaMaailmas != null && kuju == Kujundus.C) LavaMaailmas(false);
            if (rt != null) { rt.Release(); Destroy(rt); }
            if (klotsu != null) klotsu.Lopeta();
            foreach (var c in peidetud) if (c != null) c.enabled = true;
            var cb = onDone; I = null; Destroy(gameObject); if (cb != null) cb();
        }

        IEnumerator Silt(string emoji, string nimi, string lause)
        {
            var l = UusLeht(Kujundus.B, koht == "" ? "Päeva tund" : koht, T.Naidatud + 1, T.Kokku, 0, () => StartCoroutine(H.Ytle(lause)));
            l.Kys.text = Tekst.Suur(lause ?? "");
            var ss = l.SisuR.sizeDelta;
            var e = OppeUi.EmojiRida(l.SisuR, new[] { emoji }, Mathf.Min(300, ss.y * .45f), ss.x); e.anchorMin = e.anchorMax = new Vector2(.5f, .64f); e.anchoredPosition = Vector2.zero;
            var t = OppeUi.Txt(l.SisuR, Tekst.Suur(nimi), (int)Mathf.Min(120, ss.y * .14f), OppeUi.Tint); OppeUi.Place(t.rectTransform, 0, .1f, 1, .36f);
            Pilt("silt_" + nimi);
            yield return H.Ytle(lause);
            yield return Oota(robot ? .05f : .5f);
        }

        IEnumerator Hinga(string lause)
        {
            var l = UusLeht(Kujundus.B, "Hingame koos", T.Naidatud, T.Kokku, 0, null);
            l.Kys.text = Tekst.Suur(lause ?? "Hingame koos");
            var ss = l.SisuR.sizeDelta; float r0 = Mathf.Min(ss.x, ss.y) * .4f, r1 = Mathf.Min(ss.x, ss.y) * .82f;
            var ring = OppeUi.Ring(l.SisuR, "hingamine", new Color(.25f, .71f, .84f, .8f)); OppeUi.At(ring.rectTransform, new Vector2(.5f, .58f), Vector2.zero, new Vector2(r0, r0));
            var sis = OppeUi.Txt(l.SisuR, "", (int)Mathf.Min(84, ss.y * .1f), OppeUi.Tint); OppeUi.Place(sis.rectTransform, 0, 0, 1, .14f);
            Pilt("hinga");
            yield return H.Ytle(lause);
            for (int i = 0; i < 3; i++)
            {
                float d = robot ? .05f : 4f;
                sis.text = "HINGA SISSE"; for (float x = 0; x < d; x += Time.unscaledDeltaTime) { ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(r0, r1, U2(x / d)); yield return null; }
                sis.text = "HINGA VÄLJA"; for (float x = 0; x < d; x += Time.unscaledDeltaTime) { ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(r1, r0, U2(x / d)); yield return null; }
            }
        }
        static float U2(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        IEnumerator Oota(float s) { for (float x = 0; x < s; x += Time.unscaledDeltaTime) yield return null; }

        // ---------------- Klotsu kool (uus asi, alati B) ----------------
        IEnumerator Kool(Samm s)
        {
            foreach (var pi in s.KoolPeatykid)
            {
                var title = pi < s.Kool.Pealkirjad.Count ? s.Kool.Pealkirjad[pi] : (s.Kool.Pealkirjad.Count > 0 ? s.Kool.Pealkirjad[0] : "");
                foreach (var st in s.Kool.Peatykid[pi]) yield return KoolSamm(st, title);
            }
            klotsu.Tee("cheer", 1.2f);
            yield return H.Ytle(C.Lause("koDone"));
        }

        IEnumerator KoolSamm(KoolSamm st, string title)
        {
            bool tap = st.K == "tap" && st.Laud.Count > 0, q = st.K == "q" && st.Valikud.Count > 0;
            var kuula = st.Kuula.Count > 0 ? st.Kuula : new List<string> { st.Tekst };
            bool lukus = true;
            var l = UusLeht(Kujundus.B, "Klotsu kool", T.Naidatud + 1, T.Kokku, q ? Read(st.Valikud.Count) : tap ? 0 : -1, () => { if (!lukus) StartCoroutine(H.Ytle(kuula)); });
            // Klotsu räägib: tema lause küsimuse kohal; peatüki nimi tahvli kohal väikselt
            l.Kys.text = Tekst.Suur(Tekst.IlmaEmojitaVoiTekst(st.Tekst, OppeUi.Emoji));
            var ss = l.SisuR.sizeDelta; float capH = Mathf.Min(ss.y * .12f, 70);
            var cap = OppeUi.Txt(l.SisuR, Tekst.Suur(Tekst.IlmaEmojita(title)), (int)(capH * .72f), OppeUi.Puit); Px(cap.rectTransform, 0, 0, ss.x, capH);
            // tahvel: puitraamis roheline, sisu virnana (pealkiri, suur märk, tekst/tehe, emojid, laud; tap korral laud nuppudena)
            var traam = OppeUi.Box(l.SisuR, "tahvliraam", OppeUi.PuitTume); Px(traam.rectTransform, ss.x * .02f, capH + 6, ss.x * .96f, ss.y - capH - 10);
            var tahvel = OppeUi.Box(traam.transform, "tahvel", OppeUi.Mets); OppeUi.Place(tahvel.rectTransform, 0, 0, 1, 1, 9, 9, 9, 9);
            var tv = (RectTransform)tahvel.transform; var ts = new Vector2(ss.x * .96f - 18, ss.y - capH - 28);
            bool laudKorduv = !tap && st.Laud.SequenceEqual(st.TahvelRida);
            var osad = new List<KeyValuePair<string, float>>();
            if (!string.IsNullOrEmpty(st.TahvelTekst)) osad.Add(new KeyValuePair<string, float>("t", .7f));
            if (!string.IsNullOrEmpty(st.TahvelSuur)) osad.Add(new KeyValuePair<string, float>("big", 1.6f));
            if (!string.IsNullOrEmpty(st.TahvelRead)) osad.Add(new KeyValuePair<string, float>("read", 1f + .5f * st.TahvelRead.Split('\n').Length));
            if (st.TahvelRida.Count > 0) osad.Add(new KeyValuePair<string, float>("rida", 1.2f));
            if (st.Laud.Count > 0 && !laudKorduv) osad.Add(new KeyValuePair<string, float>("laud", tap ? 1.5f : 1.2f));
            float sum = Mathf.Max(.01f, osad.Sum(o => o.Value)), y = 1, pad = .05f;
            Text[] numbrid = new Text[st.Laud.Count]; int n = 0; var done = new HashSet<int>();
            foreach (var o in osad)
            {
                float h = (1 - 2 * pad) * o.Value / sum, y1 = y - (y == 1 ? pad : 0), y0 = y1 - h; y = y0;
                var r = OppeUi.Place(OppeUi.Rt(tv, o.Key), .04f, y0, .96f, y1); var rs = new Vector2(ts.x * .92f, ts.y * h);
                if (o.Key == "t") { var t = OppeUi.Txt(r, Tekst.Suur(st.TahvelTekst), (int)Mathf.Min(90, rs.y * .7f), new Color(1, 1, 1, .85f)); OppeUi.Place(t.rectTransform, 0, 0, 1, 1); }
                else if (o.Key == "big") { var t = OppeUi.Txt(r, Tekst.Suur(st.TahvelSuur), (int)Mathf.Min(220, rs.y * .85f), Color.white); OppeUi.Place(t.rectTransform, 0, 0, 1, 1); }
                else if (o.Key == "read")
                {
                    // tekst/tehe; emojid (nt muster 🐱🐶🐭) piltidena
                    int ln = st.TahvelRead.Split('\n').Length;
                    if (Tekst.Tykid(st.TahvelRead).Any(x => x.Emoji && OppeUi.Emoji(x.S) != null)) OppeUi.Sisu(r, st.TahvelRead, null, rs.x, rs.y, (int)Mathf.Min(110, rs.y * .8f / ln), Color.white);
                    else { var t = OppeUi.Txt(r, Tekst.Suur(st.TahvelRead), (int)Mathf.Min(110, rs.y * .8f / ln), Color.white); OppeUi.Place(t.rectTransform, 0, 0, 1, 1); }
                }
                else if (o.Key == "rida") OppeUi.EmojiMahu(r, st.TahvelRida, rs.x, rs.y);
                else if (!tap) OppeUi.EmojiMahu(r, st.Laud, rs.x, rs.y);
                else
                {
                    // puuduta iga asja: number ilmub, kõik puudutatud → edasi
                    float w = Mathf.Min(rs.y * .8f, rs.x / st.Laud.Count);
                    for (int i = 0; i < st.Laud.Count; i++)
                    {
                        int k = i;
                        var b = OppeUi.TeePlaat(r, "asi", new Color(1, 1, 1, .16f), new Color(1, 1, 1, .3f), new Color(0, 0, 0, .2f), w * .05f, false, () => { if (done.Add(k)) { n++; numbrid[k].text = n.ToString(); } });
                        OppeUi.At(b.Root, new Vector2(.5f, .5f), new Vector2((i - (st.Laud.Count - 1) * .5f) * w, 0), new Vector2(w * .92f, w * .92f));
                        b.Laige.enabled = false;
                        var e = OppeUi.Emoji(st.Laud[i]); if (e != null) OppeUi.Fit(b.Sisu, e, w * .72f, w * .72f);
                        numbrid[i] = OppeUi.Txt(b.Sisu, "", (int)(w * .4f), OppeUi.Kuld); OppeUi.Place(numbrid[i].rectTransform, 0, .55f, 1, 1.25f);
                    }
                }
            }
            if (tap)
            {
                int need = Mathf.Max(1, Mathf.Min(st.N > 0 ? st.N : st.Laud.Count, st.Laud.Count));
                Pilt("kool_tap"); klotsu.Tee("point", 1.4f);
                yield return H.Ytle(kuula); lukus = false;
                float idle = 0;
                while (n < need) { if (robot) { done.Add(n); numbrid[n].text = (n + 1).ToString(); n++; } idle += Time.unscaledDeltaTime; if (idle > 25 && !robot) { idle = 0; yield return H.Ytle(kuula); } yield return null; }
                klotsu.Tee("cheer", 1f);
                yield return H.Ytle(C.Lause("koYes"));
                yield break;
            }
            if (q)
            {
                yield return Valikud(l, st.Valikud.Select(v => new Valik { V = v, Tekst = v }).ToList(), kuula, Kujundus.B,
                    v => st.Oige.Contains(v),
                    v => { string w; return st.Miks.TryGetValue(v, out w) ? w : null; },
                    v => { List<string> w; return st.MiksKuula.TryGetValue(v, out w) ? w : null; }, false, null);
                yield break;
            }
            Pilt("kool_t"); klotsu.Tee("show", 1.6f);
            // jutt: räägib ja läheb ise edasi; kuldne EDASI, kui laps tahab kiiremini
            bool next = false; Pohinupp(l.ValikR, "Edasi", () => next = true); lukus = false;
            var say = StartCoroutine(H.Ytle(kuula));
            float tm = 0, max = robot ? .1f : 3f + st.Tekst.Length * .07f;
            while (!next && tm < max) { tm += Time.unscaledDeltaTime; yield return null; }
            StopCoroutine(say); H.Stop();
        }

        // ---------------- ülesanne ----------------
        IEnumerator Ylesanne(Samm s)
        {
            var y = s.Y; var kuula = new List<string>();
            if (!string.IsNullOrEmpty(y.Juhis) && y.Juhis != lastJuhis) kuula.Add(y.Juhis);
            lastJuhis = y.Juhis; kuula.AddRange(y.Kuula);
            if (s.Lause != null) yield return H.Ytle(s.Lause);
            yield return Valikud(null, y.Valikud, kuula, s.Kuju, v => y.OnOige(v), v => { string w; return y.Miks.TryGetValue(v, out w) ? w : null; }, v => null, s.Koos, s);
        }

        /// ühine valikuleht (ülesanne ja kooli küsimus). s == null → kooli küsimus lehel `kool` (ei loe tunni statistikasse)
        IEnumerator Valikud(Leht kool, List<Valik> valikud, List<string> kuula, Kujundus k, Func<string, bool> oige,
            Func<string, string> miks, Func<string, List<string>> miksKuula, bool koos, Samm s)
        {
            string valitud = null; bool lukus = true; var nupud = new Dictionary<string, Plaat>();
            var maha = new HashSet<string>(); Leht l = kool; string kysTekst = kool != null ? kool.Kys.text : "";
            Action kordaKys = () => { if (!lukus) StartCoroutine(H.Ytle(kuula.Count > 0 ? kuula : new List<string> { s != null ? s.Y.Juhis : "" })); };
            Action<Kujundus> joonista = kk =>
            {
                bool Bk = kk == Kujundus.B;
                if (s != null)
                {
                    var y = s.Y;
                    l = UusLeht(kk, koht, s.Nr, s.Kokku, Read(valikud.Count), kordaKys);
                    // küsimus: juhis; kui juhist pole, siis see, mida Klotsu ütleb (iga tekst kõlab ja on nähtav)
                    var sisuT = Tekst.IlmaEmojita(y.Tekst ?? "").ToUpperInvariant();
                    var kt = !string.IsNullOrEmpty(y.Juhis) ? y.Juhis : string.Join(" ", y.Kuula.Where(x => !sisuT.Contains(Tekst.IlmaEmojita(x).ToUpperInvariant())));
                    kysTekst = Tekst.Suur(Tekst.IlmaEmojitaVoiTekst(kt, OppeUi.Emoji)); l.Kys.text = kysTekst;
                    var ss = l.SisuR.sizeDelta;
                    if (!Bk && string.IsNullOrEmpty(y.Tekst) && OppeUi.Pilt(y.Pilt) == null)
                    {
                        // lava ilma pildita: küsimus suurelt mulli sisse (all jääb ainult 🔊)
                        l.Kys.text = ""; l.Kys = OppeUi.Txt(l.SisuR, kysTekst, (int)Mathf.Min(84, ss.y * .2f), OppeUi.Tint); OppeUi.Place(l.Kys.rectTransform, 0, 0, 1, 1);
                    }
                    else if (string.IsNullOrEmpty(y.Tekst) && OppeUi.Pilt(y.Pilt) == null)
                    {
                        // ainult kuulamise küsimus: suur kuldne 🔊 (puudutus kordab)
                        float d = Mathf.Min(ss.y * .6f, ss.x * .5f, 300);
                        var big = KuulaNupp(l.SisuR, d, kordaKys); OppeUi.At(big.Root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(d, d));
                    }
                    else OppeUi.Sisu(l.SisuR, y.Tekst, y.Pilt, ss.x, ss.y, Bk ? 96 : 84, OppeUi.Tint, Mathf.Min(ss.x, ss.y) * .55f);
                }
                else foreach (Transform vana in l.ValikR) Destroy(vana.gameObject);
                // valikunupud: B = paksud puitnupud lehe all, C = ümarad kivid; kuni 4 ühes reas
                var os = l.ValikR.sizeDelta; float gap = l.M * .5f;
                int n = valikud.Count, rows = Read(n), cols = (n + rows - 1) / rows;
                float rh = (os.y - gap * (rows - 1)) / rows, cw = (os.x - gap * (cols - 1)) / cols;
                bool kivi = !Bk;
                nupud.Clear();
                for (int i = 0; i < n; i++)
                {
                    var v = valikud[i]; int r = i / cols, c = i % cols, inRow = Mathf.Min(cols, n - r * cols);
                    float bw = Mathf.Min(cw, rh * 1.6f), bh = rh;
                    if (kivi) bw = bh = Mathf.Min(cw, rh);
                    float depth = Mathf.Clamp(bh * .075f, 8, 18);
                    var p = kivi ? OppeUi.TeePlaat(l.ValikR, "valik", OppeUi.Kivi, OppeUi.KiviServ, OppeUi.KiviAlus, depth, true, () => valitud = v.V)
                                 : OppeUi.TeePlaat(l.ValikR, "valik", new Color(.97f, .82f, .5f), OppeUi.PuitTume, OppeUi.PuitSygav, depth, false, () => valitud = v.V);
                    float rowW = inRow * bw + (inRow - 1) * gap;
                    Px(p.Root, (os.x - rowW) * .5f + c * (bw + gap), r * (rh + gap) + (rh - bh) * .5f, bw, bh);
                    var cs = new Vector2(bw, bh - depth);
                    OppeUi.Sisu(p.Sisu, v.Tekst, v.Pilt, cs.x * .8f, cs.y * .78f, (int)Mathf.Min(120, cs.y * .5f), OppeUi.Tint);
                    if (maha.Contains(v.V)) Hall(p);
                    nupud[v.V] = p;
                }
            };
            joonista(k);
            Pilt(s == null ? "kool_q" : (k == Kujundus.C ? "C_lava" : "B_raamat"));
            yield return H.Ytle(kuula);
            lukus = false;
            if (koos)
            {
                // Teeme koos: Klotsu näitab, kus vastus on (vilgub); laps vajutab ise
                l.Kys.text = "TEEME KOOS!"; klotsu.Tee("point", 2f);
                yield return H.Ytle(C.Lause("tuKoos"));
                StartCoroutine(Vilgu(valikud.First(v => oige(v.V)).V, nupud));
            }
            int katse = 0; float idle = 0;
            while (true)
            {
                if (robot && valitud == null)
                {
                    // robot: 80 % õige esimesel katsel, siis õige
                    var ok = valikud.Where(v => oige(v.V)).Select(v => v.V).First();
                    var bad = valikud.Where(v => !oige(v.V) && !maha.Contains(v.V)).Select(v => v.V).FirstOrDefault();
                    valitud = (katse == 0 && bad != null && rnd.NextDouble() < .2) ? bad : ok;
                }
                if (valitud == null)
                {
                    idle += Time.unscaledDeltaTime;
                    // ei kiirusta: pika vaikuse järel loeb küsimuse uuesti ette (ajasurvet pole)
                    if (idle > 40) { idle = 0; lukus = true; yield return H.Ytle(kuula); lukus = false; }
                    yield return null; continue;
                }
                var v0 = valitud; valitud = null; idle = 0;
                if (lukus || maha.Contains(v0)) continue;
                katse++; lukus = true;
                bool right; Vastus res = null;
                if (s != null) { res = T.Vasta(v0); right = res.Oige; } else right = oige(v0);
                Plaat pv; nupud.TryGetValue(v0, out pv);
                if (right)
                {
                    // õige: nupp kasvab ja helendab kuldselt, Klotsu rõõmustab, täht lendab loendurisse (B)
                    if (pv != null) StartCoroutine(Kuldne(pv));
                    klotsu.Tee("cheer", 1.2f);
                    if (s != null) { tahti++; if (pv != null && l.Taht != null && !robot) StartCoroutine(Taht(pv.Root, l)); else if (l.TahtTekst != null) l.TahtTekst.text = tahti.ToString(); }
                    var praise = katse > 1 ? C.Lause("rhyRetryOk") : (C.Kiitus.Count > 0 ? C.Kiitus[rnd.Next(C.Kiitus.Count)] : "Tubli!");
                    l.Kys.text = Tekst.Suur(praise);
                    if (robot) Pilt("oige");
                    yield return H.Ytle(praise);
                    yield return Oota(robot ? .02f : .6f);
                    yield break;
                }
                // vale: pehme värin (punast pole), seletus alati B-lehel (O-208); vastus hallis ja lukus, kuni seletus on ette loetud (O-142)
                maha.Add(v0); klotsu.Tee("look", 1.2f);
                bool naita = res != null ? res.Naita : (katse >= 2 || valikud.Count <= 2);
                if (s != null && k == Kujundus.C) { k = Kujundus.B; joonista(k); Pilt("C_viga_B"); }
                else if (pv != null) StartCoroutine(Varin(pv));
                var sel = miks(v0); var selK = miksKuula(v0);
                l.Kys.text = Tekst.Suur(Tekst.IlmaEmojitaVoiTekst(sel ?? C.Lause(s == null ? "koTry" : "tryAgain"), OppeUi.Emoji));
                if (robot && katse == 1) Pilt("vale");
                yield return H.Ytle(selK ?? new List<string> { sel ?? (s == null ? C.Lause("koTry") : C.Lause("tryAgain")) });
                if (naita)
                {
                    l.Kys.text = Tekst.Suur(C.Lause("lookHint")); klotsu.Tee("point", 1.5f);
                    StartCoroutine(Vilgu(valikud.First(v => oige(v.V)).V, nupud));
                    yield return H.Ytle(C.Lause("lookHint"));
                }
                else l.Kys.text = kysTekst;
                lukus = false;
            }
        }

        // ---------------- tagasiside (kujundusstandard ptk 4) ----------------
        static void Hall(Plaat p)
        {
            p.B.interactable = false; p.Grupp.alpha = .45f; p.Taide.color = new Color(.97f, .94f, .87f); p.Serv.color = OppeUi.Hall; p.Alus.color = new Color(.75f, .71f, .64f);
        }
        IEnumerator Varin(Plaat p)
        {
            var r = p.Root; var p0 = r.anchoredPosition;
            for (float t = 0; t < .4f && r != null; t += Time.unscaledDeltaTime) { r.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 45) * 14 * (1 - t / .4f), 0); yield return null; }
            if (r != null) { r.anchoredPosition = p0; Hall(p); }
        }
        IEnumerator Kuldne(Plaat p)
        {
            p.Taide.color = OppeUi.Kuld; p.Serv.color = OppeUi.KuldTume; p.Alus.color = new Color(.7f, .47f, .1f);
            var r = p.Root;
            for (float t = 0; t < .6f && r != null; t += Time.unscaledDeltaTime)
            {
                float u = t / .6f; r.localScale = Vector3.one * (1 + .14f * Mathf.Sin(Mathf.Min(1, u * 1.6f) * Mathf.PI) + .05f * u);
                p.Kuma.color = new Color(OppeUi.Kuld.r, OppeUi.Kuld.g, OppeUi.Kuld.b, .85f * Mathf.Sin(u * Mathf.PI * .5f + .3f)); yield return null;
            }
        }
        IEnumerator Taht(RectTransform from, Leht l)
        {
            var e = OppeUi.Emoji("⭐"); if (e == null || l.Taht == null) { if (l.TahtTekst != null) l.TahtTekst.text = tahti.ToString(); yield break; }
            var st = OppeUi.Raw(root, e, new Vector2(110, 110)); var sr = st.rectTransform; Vector3 a = from.position, b = l.Taht.position;
            for (float t = 0; t < .6f && sr != null && l.Taht != null; t += Time.unscaledDeltaTime)
            {
                float u = U2(t / .6f); sr.position = Vector3.Lerp(a, b, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 160 * canvas.scaleFactor; sr.localScale = Vector3.one * (1.2f - .6f * u); yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
            if (l.TahtTekst != null) { l.TahtTekst.text = tahti.ToString(); l.Taht.localScale = Vector3.one * 1.15f; yield return Oota(.12f); if (l.Taht != null) l.Taht.localScale = Vector3.one; }
        }
        IEnumerator Vilgu(string v, Dictionary<string, Plaat> nupud)
        {
            Plaat p; if (!nupud.TryGetValue(v, out p) || p == null) yield break;
            for (float t = 0; t < 8 && p.Root != null && p.Taide.color != OppeUi.Kuld; t += Time.unscaledDeltaTime)
            {
                p.Kuma.color = new Color(OppeUi.Kuld.r, OppeUi.Kuld.g, OppeUi.Kuld.b, .45f + .4f * Mathf.Sin(t * 6)); yield return null;
            }
            if (p.Root != null && p.Taide.color != OppeUi.Kuld) p.Kuma.color = new Color(1, 1, 1, 0);
        }

        // ---------------- lõpp (vaheülesanne C: auhind, suur rõõmuhetk) ----------------
        IEnumerator Lopp(List<string> won, bool lyhike)
        {
            bool go = false;
            var l = UusLeht(T.NoLava ? Kujundus.B : Kujundus.C, "Päeva tund", 0, 0, -1, null);
            l.Kys.text = "";
            var ss = l.SisuR.sizeDelta;
            var t = OppeUi.Txt(l.SisuR, lyhike ? "RING TEHTUD!" : "TUND TEHTUD!", (int)Mathf.Min(110, ss.y * .2f), OppeUi.Tint); OppeUi.Place(t.rectTransform, 0, .68f, 1, 1);
            var star = OppeUi.EmojiMahu(l.SisuR, Enumerable.Repeat("⭐", Mathf.Clamp(1 + won.Count, 1, 5)).ToList(), ss.x * .8f, ss.y * .3f, 150);
            star.anchorMin = star.anchorMax = new Vector2(.5f, .5f);
            if (won.Count > 0)
            {
                var names = string.Join(", ", won.Select(id => { Oskus o; return C.OskusId.TryGetValue(id, out o) ? o.Nimi : id; }));
                var w = OppeUi.Txt(l.SisuR, Tekst.Suur("Sa oskad nüüd kindlalt: " + names), (int)Mathf.Min(54, ss.y * .08f), OppeUi.Tint); OppeUi.Place(w.rectTransform, 0, 0, 1, .3f);
            }
            Pohinupp(l.ValikR, "Saareaeg!", () => go = true);
            klotsu.Tee("dance", 3f);
            if (!robot) StartCoroutine(Konfetid());
            Pilt("lopp");
            if (won.Count > 0) yield return H.Ytle(C.Lause("tuWin"));
            yield return H.Ytle(C.Lause(lyhike ? "tuShortDone" : "tuDone"));
            float tm = 0; while (!go && !(robot && tm > .2f)) { tm += Time.unscaledDeltaTime; yield return null; }
        }
        IEnumerator Konfetid()
        {
            var L = Louend(); var cols = new[] { OppeUi.Kuld, OppeUi.Muru, new Color(.25f, .71f, .84f), new Color(.55f, .45f, .85f), new Color(1f, .6f, .4f) };
            var tk = new List<RectTransform>(); var v = new List<Vector2>();
            for (int i = 0; i < 46; i++)
            {
                var b = OppeUi.Box(root, "konfett", cols[i % cols.Length], false); var r = b.rectTransform; b.raycastTarget = false;
                r.anchorMin = r.anchorMax = new Vector2(0, 1); r.sizeDelta = new Vector2(18, 30); r.anchoredPosition = new Vector2(UnityEngine.Random.Range(0, L.x), UnityEngine.Random.Range(0, 300));
                tk.Add(r); v.Add(new Vector2(UnityEngine.Random.Range(-80, 80), -UnityEngine.Random.Range(380, 640)));
            }
            for (float t = 0; t < 2.8f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < tk.Count; i++) if (tk[i] != null) { tk[i].anchoredPosition += v[i] * Time.unscaledDeltaTime; tk[i].localRotation = Quaternion.Euler(0, 0, t * 240 + i * 40); }
                yield return null;
            }
            foreach (var r in tk) if (r != null) Destroy(r.gameObject);
        }

        // ---------------- robot: pildid ja kokkuvõte (Otti arvutis -koppe) ----------------
        void Pilt(string nimi)
        {
            log.Add($"{Time.realtimeSinceStartup:0.0}\t{nimi}\t{(kuju == Kujundus.C ? "C" : "B")}\t{T.Naidatud}/{T.Kokku}");
            if (!robot || shots >= MaxPilte) return;
            var dir = Path.Combine(Application.persistentDataPath, "oppe_robot"); Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{shots++:00}_{nimi}.png"));
        }
        void Logi()
        {
            try
            {
                var dir = Path.Combine(Application.persistentDataPath, "oppe_robot"); Directory.CreateDirectory(dir);
                var sum = $"ülesandeid {T.Naidatud}/{T.Kokku}, B {T.BArv}, C {T.CArv} ({(T.BArv + T.CArv == 0 ? 0 : 100 * T.CArv / (T.BArv + T.CArv))} %), koos {T.KoosArv}, õigeid {T.Oigeid}, vigu {T.Vigu}, kindlaks {T.Voidetud.Count}, ainult B (2 viga) {T.NoLava}, ekraan {Screen.width}×{Screen.height}, Klotsu 3D {(klotsu != null && klotsu.Olemas)}";
                File.WriteAllText(Path.Combine(dir, "oppe_robot.txt"), sum + "\n" + string.Join("\n", log) + "\n");
                Debug.Log("OPPE ROBOT: " + sum);
            }
            catch (Exception e) { Debug.LogWarning("oppe logi: " + e.Message); }
        }
    }

    /// robotirežiim: oota, kuni saar on laetud, siis üks päeva tund; pildid ja kokkuvõte persistentDataPath/oppe_robot/
    /// Arvutis teeb robot pildid telefoni püstiformaadis (720×1560), -koppe_rohti jätab akna rõhtsaks.
    public class OppeRobotAlgus : MonoBehaviour
    {
        IEnumerator Start()
        {
            if (!Application.isMobilePlatform && !Environment.GetCommandLineArgs().Contains("-koppe_rohti"))
                Screen.SetResolution(720, 1560, FullScreenMode.Windowed);
            for (float t = 0; t < 4; t += Time.unscaledDeltaTime) yield return null;
            OppeAken.Ava(() => { Debug.Log("OPPE ROBOT VALMIS"); Application.Quit(); }, true);
        }
    }
}
