// O-262 esimene viil Sadamalinnas (Ott 24.11: „Kõik 4 tegevust väikeselt“): avasta + ehita + aita + lenda.
// Kulg: laev randub → Beriti kaldal palub maja → kirst (5 klotsi) → küla krunt, kuldne nupp PANE KLOTS × 5 → Beriti kolib sisse, küla ärkab
// → pudelikiri rannas → Vanapuu all lohemuna → künkalt liuguriga küla juurde → muna koju. Kõrval: 20 saladuskivi, udukaart (avaneb käidud kohtades).
// Reeglid: üks kuldne nupp korraga, iga juhis häälega (Sfx.Say, tekst = hääle võti), SUURED TÄHED, kella ja kaotust pole.
// Robot: -kseq loheviil (Auto = true): Klotsu käib A*-teega sihtideni, vajutab nupud, korjab kivid → loheviil/viil.json.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Klotsi
{
    public class LoheViil : MonoBehaviour
    {
        public static LoheViil I;
        public Lohesaar S; public Klotsu K; public Beriti Ber; Hud hud;
        public bool Auto; public int Step; public float T0; public int Stones; public const int STONES = 20;
        public readonly List<string> Log = new List<string>();
        public readonly Dictionary<string, float> Times = new Dictionary<string, float>();
        public static readonly string[] StepName = { "algus", "beriti", "kirst", "krunt", "ehitus", "kolib", "pudel", "vanapuu", "liugur", "lend", "valmis", "kyla" };
        public bool Done { get { return Step >= (Env.Hide("kylaehitus") ? 10 : 11); } }
        public string ShotReq; // robot: pilt sellel hetkel (Capture.LoheViilRobot)

        // --- laused (hääle võtmed; tools/saar/lohesaar/laused.txt) ---
        public const string L_START = "Torm tõi meid uuele saarele!", L_BER = "Vaata, Beriti ootab kaldal.", L_KODU = "Beriti tahab kodu. Ehitame talle maja!";
        public const string L_KIRST = "Leidsid kirstu! Selles on viis klotsi.", L_KYLA = "Vaata helendavat sammast. Seal on maja koht.", L_PANE = "Vajuta kuldset nuppu ja pane klots.";
        public const string L_VEEL = "Tubli! Veel üks klots.", L_MAJA = "Maja on valmis! Beriti kolib sisse.", L_ARKAS = "Linn ärkas ellu!";
        public const string L_PUDEL = "Rannas on pudel. Selles on kiri!", L_KIRI = "Kiri ütleb: suure puu all on saladus.", L_MUNA = "Muna! Lohemuna! Viime selle koju.";
        public const string L_LIUG = "Siin on liugur. Lenda alla küla juurde!", L_LENDA = "Sa lendad!", L_KOJU = "Muna on kodus. Homme vaatame, mis juhtub!";
        public const string L_KIVI = "Leidsid saladuskivi!", L_KIVID = "Kõik kakskümmend kivi on leitud!";
        // O-267 Klotsu küla: laps ehitab kuldsele krundile maja 5 osas, elanik kolib sisse (Otti Gemini pilt 4)
        public const string L_KYLA1 = "Klotsu külas on tühjad krundid. Ehitame sinna maju!", L_EHITA = "Vajuta kuldset nuppu ja ehita maja!";
        public const string L_KOLIS1 = "Kiku kolis uude majja!", L_KOLIS2 = "Maru kolis roosasse majja!", L_KASVAB = "Küla kasvab!";
        public const string L_NIMI = "Pane külale nimi!", L_NIMI2 = "Nüüd on külal nimi!";
        // --- lugu.json (25.11): A1 muna Vanapuu all (Leeni), A2 muna kodus, B4 Klotsu küla (Tõnu, Muhv, Tuuli, Elli), C0 Vana Kilpkonn ---
        public static readonly string[] A1a = { "Vaata, puu all midagi helendab!", "@leeni:Oi! Sa leidsid lohemuna!", "@leeni:Seda muna on siin kaua oodatud.", "@leeni:Pane käsi muna peale. Muna on soe." };
        public static readonly string[] A1b = { "@leeni:Lohepoeg kuulab juba seest.", "@leeni:Lohed armastavad lugusid. Kui sa talle raamatu loed, tuleb ta välja.", "@leeni:Võta see raamat kaasa. Loe see kodus munale ette." };
        public static readonly string[] A2 = { "Paneme muna pessa. Siin on tal soe ja hea.", "Kuula! Muna koputab!", "Muna tahab lugu kuulda. Istume ja loeme raamatu!" };
        public const string T1 = "@tonu:Tere, sõber! Mina olen ehitaja Tõnu.", T2 = "@tonu:Ehitame koos maju! Vaata kummituskuju.", T3 = "@tonu:Pane klots täpselt kummituse peale.", T4 = "@tonu:Väga hästi! Sein on püsti.", T5 = "@tonu:Veel katus ja ongi valmis!", T6 = "@tonu:Maja on valmis! Keegi tahab siia kolida.";
        public static readonly string[] MUHV = { "@muhv:Mis ilus maja! Siia teen oma pagarikoja.", "@muhv:Hommikul küpsetan sulle sooja saia." };
        public static readonly string[] TUULI = { "@tuuli:Tere-tere! Mina olen postiljon Tuuli. Kas ma võin siin elada?", "@tuuli:Aitäh! Nüüd toon kirju ka sinu külla!" };
        public static readonly string[] ELLI = { "@elli:Tere! Mina olen õpetaja Elli. Klotsu kool on Vanapuu all.", "@elli:Tund algab siis, kui sina oled valmis." };
        public static readonly string[] C0 = { "@elli:Täna on külas Vana Kilpkonn. Tema räägib meile rahast.", "@kilpkonn:Tere, noor sõber. Mina olen Vana Kilpkonn.", "@kilpkonn:Minu seljas on terve turg. Ma rändan saarelt saarele.", "@kilpkonn:Kilpkonn käib aeglaselt, aga jõuab alati kohale.", "@kilpkonn:Tule minu juurde, kui tahad rahast rohkem teada." };
        public static readonly string[] Lines = { L_START, L_BER, L_KODU, L_KIRST, L_KYLA, L_PANE, L_VEEL, L_MAJA, L_ARKAS, L_PUDEL, L_KIRI, L_MUNA, L_LIUG, L_LENDA, L_KOJU, L_KIVI, L_KIVID, L_KYLA1, L_EHITA, L_KOLIS1, L_KOLIS2, L_KASVAB, L_NIMI, L_NIMI2 };

        Vector3 berStart, chestP, plotP, bottleP, eggP, glideA, glideB, homeP; float plotY;
        GameObject beacon, chest, chestLid, bottle, egg, glider, gliderShow, flowers; Transform door;
        readonly List<GameObject> ghosts = new List<GameObject>(), placed = new List<GameObject>();
        readonly List<GameObject> stoneGo = new List<GameObject>(); readonly List<Vector3> stoneP = new List<Vector3>();
        Button gold; bool talking, carrying, flying; Vector3 goal; bool hasGoal; float goalR = 3f;
        RawImage map; Texture2D mapTex; Color32[] mapBase, mapPix; bool[] seen; const int MN = 96; Text stoneTxt; float mapT;

        public static LoheViil Begin(Transform parent, Lohesaar s, Klotsu k, Hud h)
        {
            var go = new GameObject("loheviil"); go.transform.SetParent(parent, false); var v = go.AddComponent<LoheViil>(); I = v;
            v.S = s; v.K = k; v.hud = h; v.Setup(); return v;
        }
        static float H(float x, float z) { return Lohesaar.H(x, z); }
        static Vector3 On(float x, float z) { return new Vector3(x, Lohesaar.H(x, z), z); }

        void Setup()
        {
            T0 = Time.time;
            // viil 2 (robot 1: esimene maja 68,6 s > 60 s): kirst Beriti lähedal, krunt Sadamalinna põhjaservas (ei pea küla juurde jooksma)
            berStart = On(7, -213); chestP = On(4, -201);
            plotP = On(13, -166); plotY = plotP.y + .35f;
            bottleP = Beach(-55); eggP = On(0, 61f); glideA = On(0, 47); glideB = On(0, -150); homeP = plotP + new Vector3(0, 0, -4.4f); homeP.y = H(homeP.x, homeP.z);
            Ber = Beriti.Make(transform, berStart); Ber.Ground = p => H(p.x, p.z); Ber.Walkable = S.Walk;
            // majakas-sihik: helendav sammas (kaugelt näha), kirst, pudel, muna
            var kb = new KB { Solid = false }; kb.Glass(new Vector3(-.35f, 0, -.35f), new Vector3(.35f, 28, .35f)); beacon = kb.Go("sihik", transform);
            chest = Part("kirst", chestP, b => b.Box(new Vector3(-.8f, 0, -.55f), new Vector3(.8f, .8f, .55f), KC.PuitTume, KC.Puit, false));
            chestLid = Part("kirstu_kaas", chestP + new Vector3(0, .8f, .55f), b => b.Box(new Vector3(-.85f, 0, -1.15f), new Vector3(.85f, .25f, .05f), KC.Metall, KC.PuitTume, false)); chestLid.transform.SetParent(chest.transform, true);
            bottle = Part("pudel", bottleP, b => { b.Glass(new Vector3(-.18f, .05f, -.18f), new Vector3(.18f, .75f, .18f)); b.Box(new Vector3(-.08f, .75f, -.08f), new Vector3(.08f, .95f, .08f), KC.Koor, KC.Koor, false); }); bottle.SetActive(false);
            egg = Part("lohemuna", eggP, b => { b.Ball(new Vector3(0, .55f, 0), new Vector3(.42f, .55f, .42f), 14, KC.Aar); for (int i = 0; i < 9; i++) { float a = i * 2.4f, h = .25f + (i % 4) * .18f, rr = .42f * Mathf.Sin(Mathf.Acos(Mathf.Clamp((h - .55f) / .55f, -1, 1))); var n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); b.Ball(new Vector3(0, h, 0) + n * (rr - .01f), new Vector3(.09f - Mathf.Abs(n.x) * .06f, .1f, .09f - Mathf.Abs(n.z) * .06f), 6, KC.LehtRoosa); } b.Glass(new Vector3(-.12f, .05f, -.12f), new Vector3(.12f, .1f, .12f)); }); // O-267: kreemjas roosade täppidega (Otti pilt 3) egg.SetActive(false);
            glider = Part("liugur", Vector3.zero, b => Tiib(b, -1.35f, -1f)); glider.SetActive(false); // 27.11: lennul sama värviline deltatiib kui platvormil (oli oranž laud), nina ette
            // O-267 liuguri platvorm Otti Vanapuu-pildi järgi: laudalus jalgadel, trepp, peal värviline deltatiib (lennu ajal peidus)
            var gp = Part("liuguri_koht", glideA + new Vector3(0, 0, 2.2f), b =>
            {
                float yd = 1.05f; b.Box(new Vector3(-1.9f, yd, -1.6f), new Vector3(1.9f, yd + .18f, 1.6f), KC.Puit, KC.PuitTume, false, true);
                for (int i = 0; i < 4; i++) { float x = i % 2 == 0 ? -1.7f : 1.7f, z = i < 2 ? -1.4f : 1.4f; Lohesaar.Beam(b, new Vector3(x, -.6f, z), new Vector3(x, yd, z), .16f, KC.PuitTume); }
                Lohesaar.Beam(b, new Vector3(-1.7f, .1f, -1.4f), new Vector3(1.7f, yd - .1f, -1.4f), .08f, KC.PuitTume); Lohesaar.Beam(b, new Vector3(-1.7f, .1f, 1.4f), new Vector3(1.7f, yd - .1f, 1.4f), .08f, KC.PuitTume);
                for (int k = 0; k < 4; k++) b.Box(new Vector3(-.6f, -.2f + k * .3f, -1.6f - (4 - k) * .35f), new Vector3(.6f, -.05f + k * .3f, -1.6f - (3 - k) * .35f), KC.Puit, KC.PuitTume, false);
            });
            gliderShow = Part("liuguri_tiib", glideA + new Vector3(0, 1.25f, 2.2f), b => Tiib(b, 0, 1f));
            var fb = new KB { Solid = false }; fb.Box(new Vector3(-4, -.6f, -4), new Vector3(4, .35f, 4), KC.Plats, KC.Kalju2, false); fb.Go("krunt", transform).transform.position = new Vector3(plotP.x, plotP.y, plotP.z);
            if (K != null && !Env.Hide("tegelasmoodu")) { var w0 = K.Walkable; K.Walkable = p => w0(p) && !TegelaneEes(p); } // 28.11 (Ott: „tegelastest mööda ei saa astuda?“, telefonipilt: Klotsu Lotte sees)
            Stones5x4(); Ghosts(); MapUi(); PreSpawn(); if (Capture.Seq() == null) hud.Btn(hud.Play, "PÄEVA TUND", new Vector2(1, 1), new Vector2(-190, -300), new Vector2(330, 110), U.Hex("#7cc4f2"), () => { if (!tundKaib && !talking) StartCoroutine(Tund(false)); }, 34); // menüünupp (U2) // elanikud valmis kohe alguses, peidus (robot: kolimise ajal 7,7 FPS nõks) var kn = PlayerPrefs.GetString("lohe_kylanimi", ""); if (kn != "") SetSign(kn);
            StartCoroutine(Run());
        }
        GameObject Part(string nm, Vector3 at, System.Action<KB> make)
        {
            var kb = new KB { Solid = false }; make(kb); var g = kb.Go(nm, transform); g.transform.position = at; return g;
        }
        /// rannapunkt nurga all (kraadid, 0 = ida): esimene punkt keskelt väljapoole, kus maa on 0,5–1 m kõrgusel
        Vector3 Beach(float deg)
        {
            var d = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
            for (float r = 120; r < 320; r += 1) { var p = d * r; float h = H(p.x, p.y); if (h < 1f && h > .4f) return new Vector3(p.x, h, p.y); }
            return On(d.x * 240, d.y * 240);
        }
        void Stones5x4()
        {
            var kb = new KB { Solid = false }; kb.Glass(new Vector3(-.22f, 0, -.22f), new Vector3(.22f, .6f, .22f)); kb.Box(new Vector3(-.32f, -.1f, -.32f), new Vector3(.32f, .05f, .32f), KC.Kalju3, KC.Kalju3, false);
            var proto = kb.Go("saladuskivi", transform); proto.SetActive(false);
            for (int i = 0, tries = 0; stoneP.Count < STONES && tries < 4000; tries++)
            {
                var c = i < 10 ? Lohesaar.RegPos[0] : Lohesaar.RegPos[1]; float a = U.Hash(tries, 7, 91) * Mathf.PI * 2, r = 12 + U.Hash(tries, 8, 91) * 46;
                var p = On(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r); if (p.y < 1.3f || !Wide(p, 1.3f) || !Reach(p) || Terrass(p)) continue;
                bool near = false; foreach (var q in stoneP) if ((q - p).sqrMagnitude < 64) near = true; if (near) continue;
                stoneP.Add(p); var g = Instantiate(proto, transform); g.transform.position = p; g.SetActive(true); stoneGo.Add(g); i++;
            }
        }
        /// kivi mitte terrassi serva (kivi 4 Sadamalinnas: müüri taga, robot jäi müüri ette kinni, 25.11)
        bool Terrass(Vector3 p) { for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; if (Mathf.Abs(H(p.x + Mathf.Cos(a) * 3.5f, p.z + Mathf.Sin(a) * 3.5f) - p.y) > 1.1f) return true; } return false; }
        void Ghosts()
        {
            var gm = Mats.ParticleAlpha(new Color(1f, .93f, .6f, .38f)); float s = 2.5f;
            for (int i = 0; i < 5; i++)
            {
                var m = new MeshB(); var full = new Rect(0, 0, 1, 1);
                if (i < 4) m.Box(new Vector3(0, WH / 2, 0), new Vector3(s, WH, s), Quaternion.identity, full); else m.Cyl(new Vector3(0, 0, 0), s * 1.45f, s * .9f, 4, Quaternion.Euler(0, 45, 0), full, 0, true, .05f);
                var g = m.Go("vaim_" + i, transform, gm); g.transform.position = BlockPos(i); g.SetActive(false); ghosts.Add(g);
            }
        }
        const float WH = 3f;
        Vector3 BlockPos(int i)
        {
            const float s = 2.5f; if (i == 4) return new Vector3(plotP.x, plotY + WH, plotP.z);
            return new Vector3(plotP.x + (i % 2 == 0 ? -s / 2 : s / 2), plotY, plotP.z + (i < 2 ? -s / 2 : s / 2));
        }
        /// deltatiib (O-267 Otti pilt): triibuline purje + metallraam; y0 nihe, zs = -1: nina +z suunas (lennul)
        static void Tiib(KB b, float y0, float zs)
        {
            var tip = new Vector3(0, y0 + 1.5f, -1.4f * zs); var l = new Vector3(-2.3f, y0 + 1.25f, 1f * zs); var r = new Vector3(2.3f, y0 + 1.25f, 1f * zs); var m = new Vector3(0, y0 + 1.3f, .7f * zs);
            b.Tri(tip, l, m, KC.Triip); b.Tri(tip, m, r, KC.KatusTurk); b.Tri(tip, m, l, KC.Triip); b.Tri(tip, r, m, KC.KatusTurk);
            Lohesaar.Beam(b, new Vector3(0, y0, .2f * zs), new Vector3(0, y0 + 1.35f, 0), .05f, KC.Metall); Lohesaar.Beam(b, new Vector3(-.5f, y0 + .45f, .1f * zs), new Vector3(.5f, y0 + .45f, .1f * zs), .05f, KC.Metall);
            Lohesaar.Beam(b, new Vector3(-.5f, y0 + .45f, .1f * zs), new Vector3(0, y0 + 1.35f, 0), .03f, KC.Metall); Lohesaar.Beam(b, new Vector3(.5f, y0 + .45f, .1f * zs), new Vector3(0, y0 + 1.35f, 0), .03f, KC.Metall);
        }
        GameObject Block(int i)
        {
            float s = 2.5f; var kb = new KB { Solid = false };
            if (i < 4) kb.Box(new Vector3(-s / 2, 0, -s / 2), new Vector3(s / 2, WH, s / 2), KC.Krohv2, KC.Krohv2, false);
            else
            {
                float r = s * 1.45f, h = s * .9f; var a = new Vector3(-r * .72f, 0, -r * .72f); var b = new Vector3(r * .72f, 0, -r * .72f); var c = new Vector3(r * .72f, 0, r * .72f); var d = new Vector3(-r * .72f, 0, r * .72f); var t = new Vector3(0, h, 0);
                kb.Tri(a, t, b, KC.Katus0); kb.Tri(b, t, c, KC.Katus0); kb.Tri(c, t, d, KC.Katus0); kb.Tri(d, t, a, KC.Katus0);
            }
            var g = kb.Go("klots_" + i, transform); g.transform.position = BlockPos(i); return g;
        }

        // ---------- udukaart (üleval vasakul) + kivide loendur ----------
        void MapUi()
        {
            mapTex = new Texture2D(MN, MN, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            mapBase = new Color32[MN * MN]; mapPix = new Color32[MN * MN]; seen = new bool[MN * MN];
            for (int j = 0; j < MN; j++) for (int i = 0; i < MN; i++)
                {
                    float x = -Lohesaar.HALF + (i + .5f) * (2 * Lohesaar.HALF / MN), z = -Lohesaar.HALF + (j + .5f) * (2 * Lohesaar.HALF / MN), h = H(x, z);
                    Color c = h < .2f ? new Color(.25f, .62f, .85f) : h < 1.1f ? new Color(.93f, .86f, .62f) : h > 34 ? new Color(.95f, .97f, 1f) : h > 26 ? new Color(.62f, .6f, .58f) : new Color(.42f, .72f, .33f);
                    mapBase[j * MN + i] = c;
                }
            var g = new GameObject("udukaart", typeof(RectTransform), typeof(RawImage)); g.transform.SetParent(hud.Play, false);
            var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(30, -150); r.sizeDelta = new Vector2(300, 300);
            map = g.GetComponent<RawImage>(); map.texture = mapTex; map.raycastTarget = false;
            stoneTxt = hud.Txt(hud.Play, "", 40, TextAnchor.UpperLeft, Color.white); var tr = stoneTxt.rectTransform; tr.anchorMin = tr.anchorMax = new Vector2(0, 1); tr.pivot = new Vector2(0, 1); tr.anchoredPosition = new Vector2(34, -460); tr.sizeDelta = new Vector2(420, 60);
            stoneTxt.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .8f);
            DrawMap();
        }
        void DrawMap()
        {
            float cell = 2 * Lohesaar.HALF / MN; var kp = K != null ? K.transform.position : Vector3.zero;
            int ci = Mathf.FloorToInt((kp.x + Lohesaar.HALF) / cell), cj = Mathf.FloorToInt((kp.z + Lohesaar.HALF) / cell), rr = 7;
            for (int j = cj - rr; j <= cj + rr; j++) for (int i = ci - rr; i <= ci + rr; i++) if (i >= 0 && j >= 0 && i < MN && j < MN && (i - ci) * (i - ci) + (j - cj) * (j - cj) <= rr * rr) seen[j * MN + i] = true;
            var fog = new Color32(52, 58, 74, 255);
            for (int k = 0; k < mapPix.Length; k++) mapPix[k] = seen[k] ? mapBase[k] : Color32.Lerp(mapBase[k], fog, .82f);
            Dot(kp, new Color32(255, 255, 255, 255), 2); if (hasGoal) Dot(goal, new Color32(255, 207, 72, 255), 2);
            mapTex.SetPixels32(mapPix); mapTex.Apply(false);
            stoneTxt.text = "KIVID " + Stones + " / " + STONES;
        }
        void Dot(Vector3 w, Color32 c, int r)
        {
            float cell = 2 * Lohesaar.HALF / MN; int ci = Mathf.FloorToInt((w.x + Lohesaar.HALF) / cell), cj = Mathf.FloorToInt((w.z + Lohesaar.HALF) / cell);
            for (int j = cj - r; j <= cj + r; j++) for (int i = ci - r; i <= ci + r; i++) if (i >= 0 && j >= 0 && i < MN && j < MN) mapPix[j * MN + i] = c;
        }
        public float MapSeen { get { int n = 0, l = 0; for (int k = 0; k < seen.Length; k++) if (mapBase[k].b < 200 || mapBase[k].g > 180) { l++; if (seen[k]) n++; } return l > 0 ? n / (float)l : 0; } }

        // ---------- abi ----------
        void Goal(Vector3 p, float r = 3f) { goal = p; goalR = r; hasGoal = true; beacon.SetActive(true); beacon.transform.position = p; }
        void NoGoal() { hasGoal = false; beacon.SetActive(false); }
        bool AtGoal() { if (!hasGoal || K == null) return false; if (Kiire) { K.Teleport(goal, K.Yaw); return true; } var d = K.transform.position - goal; d.y = 0; return d.magnitude < goalR; }
        IEnumerator Talk(params string[] lines)
        {
            if (Kiire) { yield return null; yield break; } // jätkamine: lugu kerib vaikselt edasi
            talking = true;
            foreach (var l in lines)
            {
                string shown = l; if (l.StartsWith("@")) { int ci = l.IndexOf(':'); if (ci > 0) { shown = l.Substring(ci + 1); Hahm sp; if (hahmud.TryGetValue(l.Substring(1, ci - 1), out sp) && sp.gameObject.activeInHierarchy) { if (K != null) sp.Face(K.transform.position); sp.Anim("Talk"); } } } // lugu.json: @tegelane:tekst (hääle võti)
                hud.Sub(shown.ToUpperInvariant()); Log.Add((Time.time - T0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " " + l);
                float d = Sfx.I != null ? Sfx.I.Say(l) : 2f; yield return new WaitForSeconds(d + .35f);
            }
            hud.Sub(""); talking = false;
        }
        // ---------- B1 Sadamalinn ärkab (lugu.json B1): 8 elanikku Beriti maja ümber, räägivad puudutusel ----------
        static readonly string[] B1_ID = { "leopold", "marta", "ats", "tiit", "roosi", "august", "salme", "mihkel" };
        static readonly string[][] B1 = {
            new[] { "@leopold:Tere tulemast Sadamalinna! Mina olen linnapea Leopold.", "@leopold:Sa ehitasid Beritile kodu. Nüüd ärkas meie linn!" },
            new[] { "@marta:Tere! Kohvikus on soe kakao.", "@marta:Tahad koogitükki? Võta, palun!" },
            new[] { "@ats:Kuula mu lõõtspilli! Tantsi kaasa!", "@ats:Hüppa ja keeruta! Väga lahe!" },
            new[] { "@tiit:Õhtul süütan ma laternad.", "@tiit:Kui on pime, näitavad laternad teed." },
            new[] { "@roosi:Need lilled on sulle! Vali ise värv.", "@roosi:Lilled teevad tuju heaks." },
            new[] { "@august:Ahoi! Torm tõi sind meie saarele.", "@august:Meri on täna rahulik. Kalad ujuvad sügaval." },
            new[] { "@salme:Tule istu minu kõrvale. Loeme koos?", "@salme:Sa loed nii hästi! Mulle meeldib kuulata." },
            new[] { "@mihkel:Tere! Mina olen konstaabel Mihkel.", "@mihkel:Kui keegi on eksinud, aitan ta koju." } };
        readonly List<Hahm> linlased = new List<Hahm>(), lapsed = new List<Hahm>(); readonly int[] b1n = new int[8]; public int B1Kone;
        IEnumerator LinnArkab()
        {
            var c = new Vector2(plotP.x, plotP.z);
            for (int t = 0; t < 600 && linlased.Count < B1_ID.Length; t++)
            {
                float a = U.Hash(t, 3, 411) * Mathf.PI * 2, r = 6 + U.Hash(t, 4, 411) * 16; var p = On(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r);
                if (p.y < 1.3f || !Wide(p, 1.2f)) continue; bool near = false; foreach (var q in linlased) if ((q.Pos - p).sqrMagnitude < 20) near = true; if (near) continue;
                linlased.Add(Tegelane(B1_ID[linlased.Count], p, a * Mathf.Rad2Deg + 180));
            }
            Debug.Log("[K] viil linlasi " + linlased.Count);
            if (linlased.Count == 0) yield break;
            // linnapea Leopold tuleb Klotsu juurde (raekoja trepilt)
            var L = linlased[0]; var kp = K.transform.position; var away = kp - plotP; away.y = 0; away = away.sqrMagnitude > .01f ? away.normalized : Vector3.back; var to = kp + away * 2.4f; // maja poolt eemale (robot 26.11: Leopold ja kaamera maja sees)
            for (int r = 0; r < 8; r++) { var cc = kp + Quaternion.Euler(0, (r % 2 == 0 ? 1 : -1) * (r + 1) / 2 * 45f, 0) * away * 2.4f; cc.y = H(cc.x, cc.z); if (S.Walk(cc)) { to = cc; break; } }
            Hint(""); L.GoTo(to, 3f); float w = 0; while (L.Busy && w < 5) { w += Time.deltaTime; yield return null; }
            TwoShot(K.transform.position, L.Pos); yield return new WaitForSeconds(.5f); ShotReq = "b1_leopold"; yield return Talk(B1[0]); b1n[0] = 2; B1Kone++;
            if (Auto && linlased.Count > 1) { var m = linlased[1]; TwoShot(K.transform.position, m.Pos); yield return new WaitForSeconds(.5f); ShotReq = "b1_" + B1_ID[1]; yield return Talk(B1[1][0]); b1n[1] = 1; B1Kone++; }
            if (CamRig.I != null) CamRig.I.Follow(K.transform);
        }
        // ---------- B2 Lotte kummik, B3 tüli platsil (lugu.json, sprint 30.11: Sadamalinna tegevused) ----------
        Vector3 Koht(Vector3 c, float r0, float r1, int seed, List<Vector3> avoid)
        {
            for (int t = 0; t < 400; t++)
            {
                float a = U.Hash(t, seed, 521) * Mathf.PI * 2, r = r0 + U.Hash(t, seed + 1, 522) * (r1 - r0); var p = On(c.x + Mathf.Cos(a) * r, c.z + Mathf.Sin(a) * r);
                if (p.y < 1.3f || !Wide(p, 1.2f) || !Reach(p)) continue; bool bad = false;
                if (avoid != null) foreach (var q in avoid) if ((q - p).sqrMagnitude < 25) bad = true; foreach (var h in linlased) if ((h.Pos - p).sqrMagnitude < 9) bad = true;
                if (!bad) return p;
            }
            return On(c.x + r0, c.z);
        }
        IEnumerator LotteKummik()
        {
            var kp = K.transform.position; var lp = Koht(kp, 8, 15, 1, null); var lotte = Tegelane("lotte", lp, 0); lapsed.Add(lotte);
            var kb = new KB { Solid = false }; for (int i = 0; i < 3; i++) { var q = lp + new Vector3((i - 1) * 1.7f, 0, 1.4f + (i % 2) * .8f); kb.Cyl(new Vector3(q.x, H(q.x, q.z) + .02f, q.z), .65f + i * .15f, .04f, 12, KC.LimusSin, KC.LimusSin); } kb.Go("lombid", transform);
            var bp = Koht(lp, 9, 13, 2, new List<Vector3> { lp });
            var bk = new KB { Solid = false }; bk.Box(new Vector3(-.12f, 0, -.18f), new Vector3(.12f, .38f, .05f), KC.LillKollane, KC.LillKollane, false); bk.Box(new Vector3(-.12f, 0, .05f), new Vector3(.12f, .13f, .27f), KC.LillKollane, KC.LillKollane, false);
            var bootGo = bk.Go("kummik", transform); bootGo.transform.position = bp;
            var bush = new KB { Solid = false }; bush.Ball(new Vector3(bp.x + .45f, bp.y + .25f, bp.z + .2f), new Vector3(.6f, .45f, .6f), 7, KC.Poosas); bush.Go("kummiku_poosas", transform);
            Goal(lp, 3.2f); HintH("LOTTE VAJAB ABI", "Lotte vajab abi."); while (!AtGoal()) yield return null; NoGoal(); Hint("");
            TwoShot(K.transform.position, lotte.Pos); yield return new WaitForSeconds(.4f); ShotReq = "b2_lotte";
            yield return Talk("@lotte:Oi-oi! Mu kummik kadus ära!", "@lotte:Kas aitad mul kummikut otsida?"); if (CamRig.I != null) CamRig.I.Follow(K.transform);
            yield return Talk("Otsime Lotte kummikut. Vaata lompide juurest!");
            Goal(bp, 1.9f); HintH("LEIA KOLLANE KUMMIK", "Leia kollane kummik."); while (!AtGoal()) { bootGo.transform.rotation = Quaternion.Euler(0, Time.time * 90, 0); bootGo.transform.position = bp + Vector3.up * (.15f + Mathf.Sin(Time.time * 4) * .08f); yield return null; }
            NoGoal(); Destroy(bootGo); Sfx.I.Play("chime", .8f); Mark("kummik"); yield return Talk("Leidsid kummiku!");
            Goal(lotte.Pos, 3f); HintH("VII KUMMIK LOTTELE", "Vii kummik Lottele."); while (!AtGoal()) yield return null; NoGoal(); Hint("");
            TwoShot(K.transform.position, lotte.Pos); yield return new WaitForSeconds(.3f); ShotReq = "b2_aitah"; lotte.Anim("Happy"); StartCoroutine(Hop(lotte, 6));
            yield return Talk("@lotte:Aitäh! Nüüd saan jälle lompides hüpata!", "@lotte:Sa oled hea sõber!"); if (CamRig.I != null) CamRig.I.Follow(K.transform);
        }
        IEnumerator Hop(Hahm h, int n) { var p0 = h.Pos; for (int i = 0; i < n; i++) { h.GoTo(p0 + new Vector3(i % 2 == 0 ? .9f : -.9f, 0, .5f), 2.5f); float t = 0; while (h.Busy && t < 1.2f) { t += Time.deltaTime; yield return null; } } }
        IEnumerator TuliPlatsil()
        {
            var kp = K.transform.position; var pp = Koht(kp, 12, 20, 3, null);
            var ras = Tegelane("rasmus", pp + new Vector3(.9f, 0, 0), 270); var mar = Tegelane("mari", pp - new Vector3(.9f, 0, 0), 90); lapsed.Add(ras); lapsed.Add(mar);
            var bl = new KB { Solid = false }; bl.Ball(Vector3.zero, Vector3.one * .22f, 8, KC.KlotsPun); var ballGo = bl.Go("pall", transform); ballGo.transform.position = pp + Vector3.up * .7f;
            Hahm mih = linlased.Count > 7 ? linlased[7] : null;
            var ad = K.transform.position - pp; ad.y = 0; ad = ad.sqrMagnitude > .01f ? ad.normalized : Vector3.back; var gp = On(pp.x + ad.x * 2.8f, pp.z + ad.z * 2.8f); if (!S.Walk(gp)) gp = pp; // laste ette, mitte vahele (robot 26.11)
            Goal(gp, 1.7f); HintH("MIS MÄNGUPLATSIL TOIMUB?", "Mis mänguplatsil toimub?"); while (!AtGoal()) yield return null; NoGoal(); Hint("");
            if (mih != null) { var dk = K.transform.position - pp; dk.y = 0; dk = dk.sqrMagnitude > .01f ? dk.normalized : Vector3.back; var to = pp + dk * 2f + Vector3.Cross(Vector3.up, dk) * 2f; to.y = H(to.x, to.z); mih.Teleport(to + dk * 6f, 0); mih.GoTo(to, 3.5f); }
            TwoShot(ras.Pos, mar.Pos); yield return new WaitForSeconds(.4f); ShotReq = "b3_tuli";
            yield return Talk("@rasmus:See on minu pall! Mina võtsin selle esimesena!", "@mari:Ei ole! Mina tahan ka mängida!", "Rasmus ja Mari tülitsevad. Mõlemad on pahased.");
            float w = 0; while (mih != null && mih.Busy && w < 6) { w += Time.deltaTime; yield return null; }
            if (mih != null) TwoShot(K.transform.position, mih.Pos);
            yield return Talk("@mihkel:Tülid lahendame sõnadega. Kas aitad mind?"); yield return Gold("AITA");
            Foor(0); Hint("HINGA SISSE… JA VÄLJA"); yield return Talk("@mihkel:Kõigepealt hingame rahulikult. Sisse… ja välja."); yield return new WaitForSeconds(Auto ? .5f : 2.5f); Hint("");
            TwoShot(ras.Pos, mar.Pos);
            Foor(1);
            yield return Talk("@mihkel:Rasmus, ütle Marile, mida sa tunned.", "@rasmus:Ma olen pahane. Ma kartsin, et ma ei saa üldse mängida.", "@mihkel:Mari, mida sina tunned?", "@mari:Mina olen kurb. Ma tahtsin ka palli visata.", "Kuidas saaksid mõlemad mängida? Vali!");
            // valik B-lehel (O-208: uus asi = B), pilvekaardid pildiga; vale = pehme värin, õige = kuldne helk
            GameObject bpg; var lh = BLeht("KUIDAS SAAKSID MÕLEMAD MÄNGIDA?", out bpg); string[] lab = { "KORDAMÖÖDA", "KOOS", "PALL KASTI" }; var bts = new Button[3]; int pick = -1;
            for (int i = 0; i < 3; i++) { int k = i; bts[i] = Kaart(lh, lab[i], new Vector2((i - 1) * 470, -60), new Vector2(430, 440), Valikuikoon(i), () => pick = k, 46); }
            ShotReq = "b3_valik"; int tries = 0;
            while (true)
            {
                pick = -1; float t = 0; if (Kiire) pick = 0; while (pick < 0) { t += Time.deltaTime; if (Auto && t > 1.2f) pick = tries == 0 ? 2 : 0; yield return null; }
                tries++;
                if (pick == 2) { Sfx.I.Play("tip", .6f); StartCoroutine(Raputa((RectTransform)bts[2].transform)); yield return Talk("Pall peidetakse ära.", "@mihkel:Siis ei saa keegi mängida. Mõtleme veel."); continue; }
                StartCoroutine(Kulda(bts[pick])); Sfx.I.Play("chime", .8f); yield return new WaitForSeconds(Kiire ? 0 : .7f); Destroy(bpg);
                if (pick == 0) yield return Talk("Mängivad kordamööda.", "@mihkel:Kordamööda! Kõigepealt Rasmus, siis Mari."); else yield return Talk("Mängivad koos.", "Koos! Nad viskavad palli teineteisele.");
                break;
            }
            Mark("tuli"); Foor(2); ShotReq = "b3_lepitud";
            yield return Talk("@rasmus:Vabandust, et ma palli endale haarasin.", "@mari:Vabandust, et ma palli tõmbasin. Mängime!", "@mihkel:Väga hästi! Sa aitasid tüli lahendada.");
            StartCoroutine(Pall(ballGo.transform, ras, mar)); yield return Talk("Vaata, nüüd on mõlemad rõõmsad!");
            Foor(-1); if (CamRig.I != null) CamRig.I.Follow(K.transform);
        }
        // ---------- valgusfoor (stopp-tuli: punane = peatu ja hinga, kollane = mõtle ja räägi, roheline = lahendus) ja pildinupud ----------
        GameObject foorGo; RawImage foorImg; Texture2D foorTex;
        void Foor(int st)
        {
            if (st < 0) { if (foorGo != null) Destroy(foorGo); foorGo = null; return; }
            if (foorGo == null) { foorGo = new GameObject("foor", typeof(RectTransform), typeof(RawImage)); foorGo.transform.SetParent(hud.Play, false); var rt = (RectTransform)foorGo.transform; rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1); rt.sizeDelta = new Vector2(330, 120); rt.anchoredPosition = new Vector2(0, -250); foorImg = foorGo.GetComponent<RawImage>(); foorImg.raycastTarget = false; foorTex = new Texture2D(264, 96, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear }; foorImg.texture = foorTex; }
            var px = new Color32[264 * 96]; Fill(px, 264, 96, (x, y) => { float dx = Mathf.Max(0, Mathf.Abs(x - 132) - 84), dy = Mathf.Max(0, Mathf.Abs(y - 48) - 0); return dx * dx + dy * dy < 46 * 46 ? new Color32(40, 40, 46, 235) : new Color32(0, 0, 0, 0); });
            Color32[] on = { new Color32(235, 64, 52, 255), new Color32(250, 200, 40, 255), new Color32(80, 200, 90, 255) };
            for (int i = 0; i < 3; i++) { var c = on[i]; if (i != st) c = new Color32((byte)(c.r / 4 + 30), (byte)(c.g / 4 + 30), (byte)(c.b / 4 + 30), 255); int cx = 48 + i * 84; Fill(px, 264, 96, (x, y) => (x - cx) * (x - cx) + (y - 48) * (y - 48) < 34 * 34 ? c : px[y * 264 + x]); }
            foorTex.SetPixels32(px); foorTex.Apply(false);
        }
        static void Fill(Color32[] px, int w, int h, System.Func<int, int, Color32> f) { for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y); }
        /// pildiga valikunupp (lugu.json: liivakell + pall / pall kahe vahel / pall kasti)
        void PildiNupp(Button bt, int kind)
        {
            const int S = 128; var px = new Color32[S * S]; Fill(px, S, S, (x, y) => new Color32(0, 0, 0, 0));
            Color32 red = new Color32(225, 60, 50, 255), brown = new Color32(140, 92, 50, 255), dark = new Color32(70, 50, 40, 255), sand = new Color32(240, 200, 110, 255), fig = new Color32(90, 120, 200, 255);
            System.Action<int, int, int, Color32> Circ = (cx, cy, r, c) => Fill(px, S, S, (x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) < r * r ? c : px[y * S + x]);
            System.Action<int, int, int, int, Color32> Rect0 = (x0, y0, x1, y1, c) => Fill(px, S, S, (x, y) => x >= x0 && x < x1 && y >= y0 && y < y1 ? c : px[y * S + x]);
            if (kind == 0) { Fill(px, S, S, (x, y) => { int ax = Mathf.Abs(x - 44), yy = y - 64; return (yy >= 0 && yy < 44 && ax < yy * .55f + 4) || (yy < 0 && yy > -44 && ax < -yy * .55f + 4) ? (Mathf.Abs(yy) > 28 ? sand : dark) : px[y * S + x]; }); Rect0(18, 104, 70, 110, brown); Rect0(18, 18, 70, 24, brown); Circ(98, 40, 18, red); }
            else if (kind == 1) { Circ(28, 46, 16, fig); Circ(28, 76, 12, fig); Circ(100, 46, 16, fig); Circ(100, 76, 12, fig); Circ(64, 92, 12, red); Fill(px, S, S, (x, y) => { float t = (x - 40) / 48f; float yy = 70 + Mathf.Sin(t * Mathf.PI) * 22; return t > 0 && t < 1 && Mathf.Abs(y - yy) < 2 && (x / 6) % 2 == 0 ? dark : px[y * S + x]; }); }
            else { Rect0(22, 14, 106, 70, brown); Rect0(22, 66, 106, 74, dark); Circ(64, 80, 16, red); Rect0(14, 70, 114, 76, brown); }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear }; tex.SetPixels32(px); tex.Apply(false);
            var g = new GameObject("pilt", typeof(RectTransform), typeof(RawImage)); g.transform.SetParent(bt.transform, false); var rt = (RectTransform)g.transform; rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1); rt.sizeDelta = new Vector2(170, 170); rt.anchoredPosition = new Vector2(0, -105);
            var ri = g.GetComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
            var tx = bt.GetComponentInChildren<Text>(); if (tx != null) { tx.alignment = TextAnchor.LowerCenter; var trt = (RectTransform)tx.transform; trt.offsetMin = new Vector2(trt.offsetMin.x, 18); }
        }
        IEnumerator Pall(Transform b, Hahm a, Hahm c)
        {
            for (int i = 0; i < 14 && b != null; i++)
            {
                var p0 = (i % 2 == 0 ? a : c).Pos + Vector3.up * .8f; var p1 = (i % 2 == 0 ? c : a).Pos + Vector3.up * .8f; float t = 0;
                while (t < 1 && b != null) { t += Time.deltaTime * 1.4f; b.position = Vector3.Lerp(p0, p1, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.2f; yield return null; }
            }
        }
        /// kaamera kahe tegelase kõrvalt (robot 26.11: kaamera oli Beriti uue maja sees)
        void TwoShot(Vector3 a, Vector3 b)
        {
            var cam = CamRig.I; if (cam == null) return; var mid = (a + b) * .5f + Vector3.up * 1.1f; var d = b - a; d.y = 0; if (d.sqrMagnitude < .01f) d = Vector3.forward; var side = Vector3.Cross(Vector3.up, d.normalized);
            Vector3 cp = b + d.normalized * 3.6f + side * 1.6f + Vector3.up * 2.3f; // üle teise tegelase õla (eemal majast)
            bool vaba = true; for (int k = 1; k <= 8 && vaba; k++) if (S.Solid(Vector3.Lerp(mid, cp, k / 8f))) vaba = false;
            if (!vaba) foreach (var sg in new[] { 1f, -1f, .6f, -.6f })
            {
                var c = mid + side * 6f * sg + d.normalized * (Mathf.Abs(sg) < 1 ? -4f : 0) + Vector3.up * 1.8f; bool ok = true;
                for (int k = 1; k <= 8 && ok; k++) if (S.Solid(Vector3.Lerp(mid, c, k / 8f))) ok = false; // vaatejoon vaba
                if (ok) { cp = c; break; }
            }
            cam.Shot(q => cp, q => mid, 50);
        }
        /// puudutus: lähim linlane, kelle pea on sõrme lähedal ekraanil (≤ 30 m), räägib oma järgmise lause
        void LinlaneTap()
        {
            if (Auto || talking || linlased.Count == 0 || CamRig.I == null) return;
            Vector2 pos; int id = -1; bool down;
            if (Input.touchCount > 0) { var t = Input.GetTouch(0); pos = t.position; down = t.phase == TouchPhase.Began; id = t.fingerId; } else { pos = Input.mousePosition; down = Input.GetMouseButtonDown(0); }
            if (!down) return; var es = UnityEngine.EventSystems.EventSystem.current; if (es != null && (id >= 0 ? es.IsPointerOverGameObject(id) : es.IsPointerOverGameObject())) return;
            var cam = CamRig.I.Cam; int best = -1; float bd = Screen.height * .16f;
            for (int i = 0; i < linlased.Count; i++)
            {
                var h = linlased[i]; if (!h.gameObject.activeInHierarchy) continue; var sp = cam.WorldToScreenPoint(h.Pos + Vector3.up * 1.1f); if (sp.z < 0 || sp.z > 30) continue;
                float d = (new Vector2(sp.x, sp.y) - pos).magnitude; if (d < bd) { bd = d; best = i; }
            }
            if (best < 0) return; var ls = B1[best]; StartCoroutine(Talk(ls[b1n[best]++ % ls.Length])); B1Kone++;
        }
        IEnumerator Gold(string label)
        {
            if (Kiire) { yield return null; yield break; }
            bool pressed = false; gold = hud.Btn(hud.Play, label, new Vector2(.5f, 0), new Vector2(0, 330), new Vector2(520, 200), U.Hex("#ffcf48"), () => pressed = true, 54);
            float t = 0; var rt = (RectTransform)gold.transform;
            while (!pressed) { t += Time.deltaTime; rt.localScale = Vector3.one * (1 + Mathf.Sin(t * 5) * .04f); if (Auto && t > 1f) pressed = true; yield return null; }
            Destroy(gold.gameObject); gold = null;
        }
        void Mark(string k) { Kontroll(k); Times[k] = Time.time - T0; Debug.Log("[K] viil " + k + " " + Times[k].ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s"); }
        void Hint(string s) { hud.Hint(s); }

        // ---------- kulg ----------
        IEnumerator Run()
        {
            yield return new WaitForSeconds(1f);
            JatkaAlgus();
            Sfx.I.Play("rumble", .6f); yield return Talk(L_START, L_BER); Step = 1; Goal(berStart, 3.2f); Hint("MINE BERITI JUURDE");
            while (!AtGoal()) yield return null;
            Mark("beriti"); Ber.Giggle(); Ber.Follow = K.transform; yield return Talk(L_KODU);
            Step = 2; Goal(chestP, 2.6f); Hint("LEIA KIRST");
            while (!AtGoal()) yield return null;
            Mark("kirst"); Sfx.I.Play("chime", .8f); yield return Lid();
            yield return Talk(L_KIRST, L_KYLA); Step = 3; Goal(plotP, 6f); Hint("MINE HELENDAVA SAMBA JUURDE");
            foreach (var g in ghosts) g.SetActive(true);
            while (!AtGoal()) yield return null;
            Mark("krunt"); NoGoal(); Step = 4; yield return Talk(L_PANE); Hint("PANE KLOTSID");
            for (int i = 0; i < 5; i++)
            {
                yield return Gold("PANE KLOTS");
                ghosts[i].SetActive(false); var b = Block(i); placed.Add(b); Sfx.I.Play("plumps", .9f); StartCoroutine(Pop(b.transform));
                if (i < 4 && i % 2 == 1) yield return Talk(L_VEEL); else yield return new WaitForSeconds(.4f);
            }
            Mark("maja"); Door(); if (!Env.Hide("kodukit")) StartCoroutine(KoduKit()); Step = 5; Sfx.I.Play("chime", 1f); yield return Talk(L_MAJA);
            Ber.Follow = door; Ber.Dist = .2f; float wt = 0; while ((Ber.Pos - door.position).sqrMagnitude > 1.2f && wt < 8) { wt += Time.deltaTime; yield return null; }
            Ber.gameObject.SetActive(false); Block(new Rect(plotP.x - 2.7f, plotP.z - 2.7f, 5.4f, 5.4f)); Wake(); yield return Talk(L_ARKAS); Mark("kolis"); yield return LinnArkab(); yield return LotteKummik(); yield return TuliPlatsil();
            Step = 6; bottle.SetActive(true); yield return Talk(L_PUDEL); Goal(bottleP, 2.6f); Hint("LEIA PUDEL RANNAST");
            while (!AtGoal()) yield return null;
            Mark("pudel"); bottle.SetActive(false); Sfx.I.Play("chime", .8f); yield return Talk(L_KIRI);
            Step = 7; Goal(eggP, 3.2f); Hint("MINE SUURE PUU JUURDE"); egg.SetActive(true);
            while (!AtGoal()) yield return null;
            Mark("muna"); Sfx.I.Play("portal", .8f); yield return MunaLeitud(); carrying = true; yield return Talk(L_MUNA);
            Step = 8; Goal(glideA, 2.6f); Hint("MINE LIUGURI JUURDE");
            while (!AtGoal()) yield return null;
            NoGoal(); yield return Talk(L_LIUG); yield return Gold("LENDA");
            Step = 9; Mark("lend_algus"); yield return Glide(); Mark("lend_lopp");
            Goal(homeP, 3f); Hint("VII MUNA KOJU");
            while (!AtGoal()) yield return null;
            carrying = false; egg.transform.position = homeP + new Vector3(1.2f, .1f, 0); NoGoal(); Sfx.I.Play("chime", 1f); yield return Talk(A2[0]); StartCoroutine(Wobble(egg.transform, 1.2f)); yield return Talk(A2[1], A2[2], L_KOJU);
            Mark("valmis"); Step = 10; Hint("");
            if (!Env.Hide("kylaehitus")) { yield return VillageBuild(); yield return NameVillage(); if (!Env.Hide("koorumine")) yield return Koorumine(); Step = 11; }
            Hint(Stones < STONES ? "OTSI SALADUSKIVE" : "");
        }
        // ---------- O-267 Klotsu küla: kuldne krunt → kummitusmaja → 5 × EHITA → elanik kolib sisse ----------
        public readonly List<Hahm> Residents = new List<Hahm>(); Hahm leeni, tonu, elli, kilpkonn; readonly Hahm[] pre = new Hahm[2];
        /// tegelane: GLB (lõim „Valmista tegelased Unitysse“, Resources/Glb/<id>_ajutine) kui olemas, muidu ajutine klotsikuju (Loomake)
        public class Hahm
        {
            public Critter C; public Loomake L; public string Id;
            public GameObject gameObject { get { return C != null ? C.gameObject : L.gameObject; } }
            public Vector3 Pos { get { return C != null ? C.Pos : L.Pos; } }
            public bool Busy { get { return C != null ? C.Busy : L.Busy; } }
            public void GoTo(Vector3 p, float spd, System.Action d = null) { if (C != null) C.GoTo(p, spd, d); else L.GoTo(p, spd, d); }
            public void Teleport(Vector3 p, float yaw) { if (C != null) C.Teleport(p, yaw); else L.Teleport(p, yaw); }
            public void Face(Vector3 p) { if (C != null) C.Face(p); }
            public void Anim(string clip) { if (C != null && C.A != null && C.A.Len(clip) > 0 && !C.Busy) C.Do(clip); else if (L != null) L.Anim(clip); }
        }
        /// tegelase sisse ei astu: keelatud ainult lähenemine (eemaldumine lubatud, muidu jääks kinni, kui tegelane ise peale kõnnib)
        bool TegelaneEes(Vector3 p)
        {
            var k = K.transform.position;
            foreach (var h in hahmud.Values) { var go = h.gameObject; if (go == null || !go.activeInHierarchy) continue; var c = h.Pos; float r = h.Id == "lohe" ? .6f : HAHM_H.ContainsKey(h.Id) ? 1.05f : .8f; float d1 = (new Vector2(p.x - c.x, p.z - c.z)).sqrMagnitude, d0 = (new Vector2(k.x - c.x, k.z - c.z)).sqrMagnitude; if (d1 < r * r && d1 < d0) return true; }
            if (Ber != null && Ber.gameObject.activeInHierarchy) { var c = Ber.transform.position; float d1 = (new Vector2(p.x - c.x, p.z - c.z)).sqrMagnitude, d0 = (new Vector2(k.x - c.x, k.z - c.z)).sqrMagnitude; if (d1 < .8f * .8f && d1 < d0) return true; }
            return false;
        }
        static readonly Dictionary<string, float> HAHM_H = new Dictionary<string, float> { { "kilpkonn", 2.6f }, { "muhv", 3.75f }, { "elli", 2.75f }, { "tonu", 2.8f }, { "tuuli", 3.3f }, { "leeni", 3.8f }, { "lohe", 1.0f } }; // O-270 (tegelaste lõim, moodud.json) // 26.11 Ott: täiskasvanud selgelt pikemad kui Klotsu (laps, 2,3)
        readonly Dictionary<string, Hahm> hahmud = new Dictionary<string, Hahm>();
        Hahm Tegelane(string id, Vector3 p, float yaw)
        {
            var h = new Hahm { Id = id }; var glb = Glb.Load(id + "_ajutine"); float hh;
            if (glb != null && HAHM_H.TryGetValue(id, out hh)) { h.C = Critter.Make(glb, transform, id, hh, null, p, yaw, false); h.C.Ground = q => H(q.x, q.z); }
            else { h.L = Loomake.Make(id, transform, p, yaw); h.L.Ground = q => H(q.x, q.z); h.L.Look = K != null ? K.transform : null; }
            hahmud[id] = h; return h;
        }
        void PreSpawn()
        {
            var kp = On(Lohesaar.KYLA_PLATS.x, Lohesaar.KYLA_PLATS.y);
            pre[0] = Tegelane("muhv", kp, 0); pre[1] = Tegelane("tuuli", kp, 0); foreach (var m in pre) m.gameObject.SetActive(false);
            leeni = Tegelane("leeni", On(Lohesaar.VP_LUGE.x + 1.5f, Lohesaar.VP_LUGE.y - 1.5f), 0); // Klotsu kool / raamatukogu Vanapuu all (B4: Elli, A1: Leeni)
            var k1 = Lohesaar.KYLA_KRUNT[0]; tonu = Tegelane("tonu", On(k1.x - 4.5f, k1.y + 3f), 0); tonu.gameObject.SetActive(false);
            elli = Tegelane("elli", On(Lohesaar.KYLA_PLATS.x - 4f, Lohesaar.KYLA_PLATS.y + 5f), 0); elli.gameObject.SetActive(false);
            kilpkonn = Tegelane("kilpkonn", On(Lohesaar.KYLA_PLATS.x + 5f, Lohesaar.KYLA_PLATS.y - 6f), 0); kilpkonn.gameObject.SetActive(false);
        }
        IEnumerator MunaLeitud()
        {
            goal = K.transform.position; goalR = 60f; hasGoal = true; // robot seisab
            yield return Talk(A1a[0]); leeni.GoTo(eggP + (leeni.Pos - eggP).normalized * 2.2f, 1.6f); yield return Talk(A1a[1], A1a[2], A1a[3]);
            yield return Gold("PUUDUTA MUNA"); Sfx.I.Play("chime", .8f); yield return Wobble(egg.transform, 1.2f);
            yield return Talk(A1b); Sfx.I.Play("plumps", .7f); NoGoal();
        }
        bool tundKaib;
        /// OppeAken.MaailmPaus (tunnilõim 91117ff): B-lehe ajal peakaamera seisab; saare pool peatab oma instantsitud puud/taimed (vähem protsessori tööd)
        void Saar(bool seisab) { var lp = S != null ? FindAnyObjectByType<LohePuud>() : null; if (lp != null) lp.enabled = !seisab; if (seisab && Auto) ShotReq = "tund_b"; }
        IEnumerator Tund(bool lyhike)
        {
            if (tundKaib || Kiire) yield break; tundKaib = true; bool done = false; var cam = CamRig.I;
            Klotsi.Oppe.OppeAken.KohtAlal = ala => { if (cam == null) return; var km = Lohesaar.KOOL_M; var lk = km.MultiplyPoint(new Vector3(1.2f, 1.1f, -.2f)); var cp = km.MultiplyPoint(new Vector3(-6.5f, 2.1f, .6f)); cam.Shot(q => cp, q => lk, 55); }; // Klotsu kooli varjualune lõunast (katus ei varja)
            Klotsi.Oppe.OppeAken.LavaMaailmas = on => { if (cam == null) return; if (on) { var kp = K.transform.position; var f = K.transform.forward; cam.Shot(q => kp + f * 3.2f + Vector3.up * 1.4f, q => kp + Vector3.up * 1f, 50); } else cam.Follow(K.transform); };
            Klotsi.Oppe.OppeAken.MaailmPaus = Saar;
            Mark("tund_algus"); Klotsi.Oppe.OppeAken.Ava(() => done = true, Auto, lyhike);
            float t = 0; while (!done && t < 420) { t += Time.unscaledDeltaTime; yield return null; }
            Saar(false); if (cam != null) cam.Follow(K.transform); Mark(done ? "tund_lopp" : "tund_aeg_otsas"); tundKaib = false;
        }
        // ---------- A3 koorumine + lohe nimi, A4 Beriti ja lohe (lugu.json; „esimene raamat loetud“ = päeva tund tehtud) ----------
        // ---------- jätkamine (26.11): edenemine salvestub peatükkide kaupa; uuel käivitusel kerib lugu kiirelt ja vaikselt salvestatud kohani ----------
        static readonly string[] KONTROLL = { "kolis", "tuli", "valmis", "nimi", "beriti_lohe" };
        public bool Kiire; int jatka; GameObject laeb;
        void JatkaAlgus()
        {
            bool test = false; foreach (var x in System.Environment.GetCommandLineArgs()) if (x == "-kjatka") test = true;
            bool robot = Capture.Seq() != null; // Auto pannakse alles pärast Prewarm-i
            jatka = robot ? (test ? KONTROLL.Length : 0) : PlayerPrefs.GetInt("lohe_jatka", 0); if (jatka <= 0) return;
            int mask = robot ? 0 : PlayerPrefs.GetInt("lohe_kivid", 0);
            for (int i = 0; i < stoneGo.Count; i++) if ((mask & (1 << i)) != 0 && stoneGo[i] != null) { Destroy(stoneGo[i]); stoneGo[i] = null; Stones++; }
            if (stoneTxt != null) stoneTxt.text = "KIVID " + Stones + " / " + STONES;
            Kiire = true; Time.timeScale = 8; AudioListener.volume = 0;
            laeb = new GameObject("laeb", typeof(RectTransform), typeof(Image)); laeb.transform.SetParent(hud.Play, false); var rt = (RectTransform)laeb.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; laeb.GetComponent<Image>().color = new Color(.98f, .93f, .8f, 1);
            var tx = hud.Txt(laeb.transform, "LAEN SINU SAART…", 80, TextAnchor.MiddleCenter, U.Hex("#3b2410")); var trt = (RectTransform)tx.transform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            var kg = new GameObject("klotsu_hupab", typeof(RectTransform), typeof(RawImage)); kg.transform.SetParent(laeb.transform, false); var krt = (RectTransform)kg.transform; krt.anchorMin = krt.anchorMax = new Vector2(.5f, .5f); krt.sizeDelta = new Vector2(220, 220); krt.anchoredPosition = new Vector2(0, 220);
            kg.GetComponent<RawImage>().texture = Ikoon((px, S) => { Kast(px, S, 24, 10, 104, 96, new Color32(214, 160, 100, 255)); Ring0(px, S, 48, 60, 9, new Color32(40, 30, 25, 255)); Ring0(px, S, 80, 60, 9, new Color32(40, 30, 25, 255)); Ring0(px, S, 51, 63, 3, new Color32(255, 255, 255, 255)); Ring0(px, S, 83, 63, 3, new Color32(255, 255, 255, 255)); Kast(px, S, 54, 30, 74, 34, new Color32(120, 60, 40, 255)); Kast(px, S, 62, 96, 66, 116, new Color32(95, 174, 60, 255)); Ring0(px, S, 54, 114, 9, new Color32(95, 174, 60, 255)); Ring0(px, S, 74, 114, 9, new Color32(95, 174, 60, 255)); });
            StartCoroutine(Hupp(krt));
            Debug.Log("[K] viil jätkan peatükist " + jatka + " (" + KONTROLL[jatka - 1] + ")");
        }
        IEnumerator Hupp(RectTransform r) { float t = 0; while (r != null) { t += Time.unscaledDeltaTime; r.anchoredPosition = new Vector2(0, 220 + Mathf.Abs(Mathf.Sin(t * 5)) * 70); r.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 5) * 6); yield return null; } }
        void Kontroll(string k)
        {
            int ci = System.Array.IndexOf(KONTROLL, k) + 1; if (ci <= 0) return;
            if (!Kiire && !Auto && ci > PlayerPrefs.GetInt("lohe_jatka", 0)) { PlayerPrefs.SetInt("lohe_jatka", ci); PlayerPrefs.Save(); }
            if (Kiire && ci >= jatka) { Kiire = false; Time.timeScale = 1; AudioListener.volume = 1; if (laeb != null) Destroy(laeb); Hint(""); Debug.Log("[K] viil jätkamine valmis: " + k); ShotReq = "jatka_" + k; }
        }
        static readonly string[] A3 = { "Muna liigub!", "Praks! Koor läks katki!", "Vaata, väike lohe!", "Tere tulemast, väike lohe!", "Ta vaatab sind. Sina oled tema esimene sõber.", "Lohel on vaja nime. Pane talle nimi!", "Vali tähed ja pane need ritta.", "Ilus nimi! Nüüd on lohel nimi.", "Lohe kasvab igast raamatust, mida sa loed." };
        static readonly string TAHED = "ABDEFGHIJKLMNOPRSŠZŽTUVÕÄÖÜ";
        Hahm lohe; bool loheKaasas;
        /// lohepoeg käib Klotsul järel (2,5 m taga; kaugel > 30 m hüppab lähemale)
        void LoheJarel()
        {
            if (!loheKaasas || lohe == null || K == null || flying) return; var kp = K.transform.position; var d = lohe.Pos - kp; d.y = 0; float L = d.magnitude;
            if (L > 30) { var p = kp + (L > .01f ? d / L : Vector3.back) * 2.5f; p.y = H(p.x, p.z); lohe.Teleport(p, 0); return; }
            if (L > 3.6f && !lohe.Busy) { var to = kp + d / L * 2.4f; to.y = H(to.x, to.z); if (S.Walk(to)) lohe.GoTo(to, Mathf.Clamp(L * 1.2f, 3f, 7f)); }
        }
        IEnumerator Koorumine()
        {
            Goal(homeP, 3.4f); HintH("MINE KOJU, MUNA LIIGUB!", "Mine koju, muna liigub!"); while (!AtGoal()) yield return null; NoGoal(); Hint("");
            var ep = egg.transform.position; var cam = CamRig.I; if (cam != null) { var kp = K.transform.position; var d = ep - kp; d.y = 0; var cp = ep - d.normalized * 3.2f + Vector3.Cross(Vector3.up, d.normalized) * 1.4f + Vector3.up * 1.6f; cam.Shot(q => cp, q => ep + Vector3.up * .3f, 50); }
            yield return Talk(A3[0]);
            // kujundusstandard ptk 5: muna praguneb 3 puudutusega
            for (int k = 0; k < 3; k++) { if (k == 0 && !Kiire) Sfx.I.Say("Puuduta muna!"); yield return Gold("PUUDUTA MUNA"); Sfx.I.Play("plumps", .7f + k * .15f); StartCoroutine(Wobble(egg.transform, .9f)); if (!Kiire) yield return new WaitForSeconds(.5f); }
            yield return Talk(A3[1]);
            // koor puruneb: killud lendavad, muna kaob, lohepoeg ilmub
            var kb = new KB { Solid = false }; for (int i = 0; i < 8; i++) kb.Ball(Vector3.zero, new Vector3(.09f, .05f, .07f), 5, i % 2 == 0 ? KC.Aar : KC.LehtRoosa); var shard = kb.Go("koorekild", transform);
            var bits = new List<Transform>(); for (int i = 0; i < 8; i++) { var b = Instantiate(shard, transform).transform; b.position = ep + Vector3.up * .3f; bits.Add(b); } Destroy(shard);
            egg.SetActive(false); var ky = K.transform.position - ep; ky.y = 0; lohe = Tegelane("lohe", ep, Mathf.Atan2(ky.x, ky.z) * Mathf.Rad2Deg); Sfx.I.Play("chime", 1f);
            StartCoroutine(Killud(bits, ep)); if (!Kiire) StartCoroutine(Konfetid(ep + Vector3.up * .6f)); // suur võit: konfetid, valgus (standard ptk 4)
            ShotReq = "a3_lohe"; lohe.Anim("Happy"); yield return Talk(A3[2], A3[3], A3[4]); lohe.Anim("Wave");
            yield return Varvivalik(); // standard ptk 5: värvi valib laps koorumisel
            yield return Talk(A3[5]);
            string nimi = null; yield return NimeValik(n => nimi = n);
            PlayerPrefs.SetString("lohe_nimi", nimi); Sfx.I.Play("chime", 1f); Hint("LOHE NIMI: " + nimi); if (!Kiire) StartCoroutine(Konfetid(lohe.Pos + Vector3.up * .8f)); ShotReq = "a3_nimi"; lohe.Anim("Happy");
            yield return Talk(A3[7], A3[8]); Hint(""); Mark("lohe_nimi");
            if (!Env.Hide("beritilohe")) yield return BeritiJaLohe();
            if (cam != null) cam.Follow(K.transform);
        }
        // ---------- hittmängu standard (kujundusstandard + O-208, 26.11): B-leht, pilvekaardid, tagasiside, hääl ----------
        static readonly Color PILV = new Color(.969f, .945f, .91f), PUIT = new Color(.431f, .29f, .192f), KULD = new Color(1f, .788f, .302f), KALJU = new Color(.608f, .545f, .49f);
        void HintH(string s, string voice) { Hint(s); if (voice != null && !Kiire && Sfx.I != null) Sfx.I.Say(voice); }
        /// B muinasjuturaamat: maailm hägus taga, puitraamis pärgamendileht, pealkiri üleval
        RectTransform BLeht(string title, out GameObject root)
        {
            root = new GameObject("b_leht", typeof(RectTransform), typeof(Image)); root.transform.SetParent(hud.Play, false); var rr = (RectTransform)root.transform; rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = rr.offsetMax = Vector2.zero; root.GetComponent<Image>().color = new Color(1f, .96f, .88f, .6f);
            var fr = hud.Btn(rr, "", new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(1580, 920), PUIT, () => { }, 10); fr.enabled = false;
            var pg = hud.Btn((RectTransform)fr.transform, "", new Vector2(.5f, .5f), Vector2.zero, new Vector2(1544, 884), PILV, () => { }, 10); pg.enabled = false; var prt = (RectTransform)pg.transform;
            var tt = hud.Txt(prt, title, 60, TextAnchor.UpperCenter, PUIT); tt.fontStyle = FontStyle.Bold; var trt = tt.rectTransform; trt.anchorMin = new Vector2(0, 1); trt.anchorMax = new Vector2(1, 1); trt.pivot = new Vector2(.5f, 1); trt.sizeDelta = new Vector2(-80, 100); trt.anchoredPosition = new Vector2(0, -34);
            return prt;
        }
        /// valikunupp: pilveleht, pilt üleval, sõna all (standard ptk 3)
        Button Kaart(RectTransform p, string label, Vector2 pos, Vector2 size, Texture2D icon, System.Action click, int fs = 44)
        {
            var b = hud.Btn(p, label, new Vector2(.5f, .5f), pos, size, PILV, click, fs); var ol = b.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(.43f, .29f, .19f, .75f); ol.effectDistance = new Vector2(3, -3);
            if (icon != null)
            {
                var g = new GameObject("pilt", typeof(RectTransform), typeof(RawImage)); g.transform.SetParent(b.transform, false); var rt = (RectTransform)g.transform; float s = Mathf.Min(size.x, size.y) * .6f; rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1); rt.sizeDelta = new Vector2(s, s); rt.anchoredPosition = new Vector2(0, -s * .5f - 24);
                var ri = g.GetComponent<RawImage>(); ri.texture = icon; ri.raycastTarget = false;
                var tx = b.GetComponentInChildren<Text>(); if (tx != null) { tx.alignment = TextAnchor.LowerCenter; var trt = (RectTransform)tx.transform; trt.offsetMin = new Vector2(trt.offsetMin.x, 26); }
            }
            return b;
        }
        IEnumerator Raputa(RectTransform r) { var p0 = r.anchoredPosition; float t = 0; while (t < .4f) { t += Time.unscaledDeltaTime; r.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 60) * 12 * (1 - t / .4f), 0); yield return null; } r.anchoredPosition = p0; }
        IEnumerator Kulda(Button b) { if (b == null) yield break; var r = (RectTransform)b.transform; var im = b.GetComponent<Image>(); var c0 = im.color; float t = 0; while (t < .6f && r != null) { t += Time.unscaledDeltaTime; float k = Mathf.Sin(Mathf.Clamp01(t / .3f) * Mathf.PI * .5f); r.localScale = Vector3.one * (1 + .12f * k); im.color = Color.Lerp(c0, KULD, k); yield return null; } }
        /// konfetid: 2–3 s, värvilised killud lendavad ja langevad keereldes
        IEnumerator Konfetid(Vector3 at)
        {
            var cols = new[] { KC.KlotsPun, KC.KlotsKol, KC.KlotsSin, KC.KlotsRoh, KC.LehtRoosa, KC.Kuld }; var bits = new List<Transform>(); var v = new List<Vector3>();
            for (int i = 0; i < 6; i++) { var kb = new KB { Solid = false }; kb.Box(new Vector3(-.06f, -.01f, -.04f), new Vector3(.06f, .01f, .04f), cols[i], cols[i], false, true); var g = kb.Go("konfett", transform); for (int j = 0; j < 7; j++) { var b = j == 0 ? g.transform : Instantiate(g, transform).transform; b.position = at; bits.Add(b); v.Add(new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(3.5f, 6f), Random.Range(-2.2f, 2.2f))); } }
            float t = 0; while (t < 2.6f) { t += Time.deltaTime; for (int i = 0; i < bits.Count; i++) { var vv = v[i]; vv.y = Mathf.Max(vv.y - 7 * Time.deltaTime, -1.2f); vv.x *= .99f; vv.z *= .99f; v[i] = vv; bits[i].position += vv * Time.deltaTime; bits[i].rotation = Quaternion.Euler(t * 400 + i * 37, t * 300 + i * 11, 0); } yield return null; }
            foreach (var b in bits) if (b != null) Destroy(b.gameObject);
        }
        static Texture2D Ikoon(System.Action<Color32[], int> draw) { const int S = 128; var px = new Color32[S * S]; Fill(px, S, S, (x, y) => new Color32(0, 0, 0, 0)); draw(px, S); var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear }; tex.SetPixels32(px); tex.Apply(false); return tex; }
        static void Ring0(Color32[] px, int S, int cx, int cy, int r, Color32 c) { Fill(px, S, S, (x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) < r * r ? c : px[y * S + x]); }
        static void Kast(Color32[] px, int S, int x0, int y0, int x1, int y1, Color32 c) { Fill(px, S, S, (x, y) => x >= x0 && x < x1 && y >= y0 && y < y1 ? c : px[y * S + x]); }
        Texture2D Valikuikoon(int kind)
        {
            Color32 red = new Color32(207, 75, 60, 255), brown = new Color32(110, 74, 49, 255), dark = new Color32(70, 50, 40, 255), sand = new Color32(240, 200, 110, 255), fig = new Color32(63, 182, 214, 255);
            return Ikoon((px, S) =>
            {
                if (kind == 0) { Fill(px, S, S, (x, y) => { int ax = Mathf.Abs(x - 44), yy = y - 64; return (yy >= 0 && yy < 44 && ax < yy * .55f + 4) || (yy < 0 && yy > -44 && ax < -yy * .55f + 4) ? (Mathf.Abs(yy) > 28 ? sand : dark) : px[y * S + x]; }); Kast(px, S, 18, 104, 70, 110, brown); Kast(px, S, 18, 18, 70, 24, brown); Ring0(px, S, 98, 40, 18, red); }
                else if (kind == 1) { Ring0(px, S, 28, 46, 16, fig); Ring0(px, S, 28, 76, 12, fig); Ring0(px, S, 100, 46, 16, fig); Ring0(px, S, 100, 76, 12, fig); Ring0(px, S, 64, 92, 12, red); }
                else { Kast(px, S, 22, 14, 106, 70, brown); Kast(px, S, 22, 66, 106, 74, dark); Ring0(px, S, 64, 80, 16, red); Kast(px, S, 14, 70, 114, 76, brown); }
            });
        }
        /// lohe värv (standard ptk 5: värvi valib laps koorumisel); salvestub lohe_varv
        static readonly string[] VARVID = { "LILLA", "ROHELINE", "SININE", "KOLLANE" }; static readonly Color[] VARV = { new Color(.545f, .447f, .847f), new Color(.373f, .682f, .235f), new Color(.247f, .714f, .839f), new Color(1f, .788f, .302f) };
        IEnumerator Varvivalik()
        {
            int pick = Kiire ? PlayerPrefs.GetInt("lohe_varv", 0) : -1;
            if (pick < 0)
            {
                HintH("", "Vali lohe värv!"); GameObject bl; var lh = BLeht("VALI LOHE VÄRV", out bl); var bts = new Button[4];
                for (int i = 0; i < 4; i++) { int k = i; var c = (Color32)VARV[i]; bts[i] = Kaart(lh, VARVID[i], new Vector2((i - 1.5f) * 360, -60), new Vector2(330, 400), Ikoon((px, S) => { Ring0(px, S, 64, 64, 56, new Color32(110, 74, 49, 255)); Ring0(px, S, 64, 64, 50, c); Ring0(px, S, 48, 82, 10, new Color32(255, 255, 255, 200)); }), () => { pick = k; Sfx.I.Say(VARVID[k].ToLowerInvariant()); }, 42); }
                ShotReq = "a3_varv"; float t = 0; while (pick < 0) { t += Time.deltaTime; if (Auto && t > 1f) pick = 0; yield return null; }
                StartCoroutine(Kulda(bts[pick])); yield return new WaitForSeconds(.7f); Destroy(bl); PlayerPrefs.SetInt("lohe_varv", pick);
            }
            LoheVarv(pick);
        }
        void LoheVarv(int i)
        {
            if (lohe == null || i < 0 || i >= VARV.Length) return; var tint = Color.Lerp(Color.white, VARV[i], .55f);
            foreach (var r in lohe.gameObject.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.materials) { if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint); else if (m.HasProperty("_Color")) m.color = m.color * tint; }
        }
        /// nimi: 4 häälega nime pilvekaartidel + OMA NIMI (tähepank); ekraanil ≤ 6 puudutatavat (standard ptk 3)
        static readonly string[] NIMED = { "TULI", "LUMI", "PILV", "PÄIKE" }; static readonly string[] NIMI_H = { "tuli", "Lumi", "pilv", "Päike" };
        IEnumerator NimeValik(System.Action<string> done)
        {
            if (Kiire) { done(PlayerPrefs.GetString("lohe_nimi", "TIPI")); yield break; }
            GameObject bl; var lh = BLeht("PANE LOHELE NIMI", out bl); int pick = -1; var bts = new Button[5];
            System.Func<int, Texture2D> ik = k => Ikoon((px, S) =>
            {
                if (k == 0) { Fill(px, S, S, (x, y) => { float dx = (x - 64) / 34f, dy = (y - 20) / 92f; return dy >= 0 && dy <= 1 && Mathf.Abs(dx) < (1 - dy) * (.6f + .4f * Mathf.Sin(dy * 3.1f)) + .05f ? (Mathf.Abs(dx) < (1 - dy) * .4f ? new Color32(255, 214, 80, 255) : new Color32(240, 110, 40, 255)) : px[y * S + x]; }); }
                else if (k == 1) { Ring0(px, S, 64, 64, 54, new Color32(63, 182, 214, 255)); for (int a = 0; a < 3; a++) { float an = a * Mathf.PI / 3; Fill(px, S, S, (x, y) => { float dx = x - 64, dy = y - 64; float along = dx * Mathf.Cos(an) + dy * Mathf.Sin(an), across = -dx * Mathf.Sin(an) + dy * Mathf.Cos(an); return Mathf.Abs(across) < 4 && Mathf.Abs(along) < 40 ? new Color32(255, 255, 255, 255) : px[y * S + x]; }); } }
                else if (k == 2) { Ring0(px, S, 40, 56, 24, new Color32(155, 170, 190, 255)); Ring0(px, S, 70, 66, 32, new Color32(155, 170, 190, 255)); Ring0(px, S, 96, 54, 22, new Color32(155, 170, 190, 255)); Ring0(px, S, 40, 58, 20, new Color32(247, 241, 232, 255)); Ring0(px, S, 70, 68, 28, new Color32(247, 241, 232, 255)); Ring0(px, S, 96, 56, 18, new Color32(247, 241, 232, 255)); }
                else if (k == 3) { for (int a = 0; a < 8; a++) { float an = a * Mathf.PI / 4; Fill(px, S, S, (x, y) => { float dx = x - 64, dy = y - 64; float along = dx * Mathf.Cos(an) + dy * Mathf.Sin(an), across = -dx * Mathf.Sin(an) + dy * Mathf.Cos(an); return Mathf.Abs(across) < 5 && along > 34 && along < 58 ? new Color32(255, 184, 74, 255) : px[y * S + x]; }); } Ring0(px, S, 64, 64, 30, new Color32(255, 201, 77, 255)); }
                else { Kast(px, S, 14, 40, 44, 70, new Color32(207, 75, 60, 255)); Kast(px, S, 49, 40, 79, 70, new Color32(255, 201, 77, 255)); Kast(px, S, 84, 40, 114, 70, new Color32(63, 182, 214, 255)); }
            });
            for (int i = 0; i < 5; i++) { int k = i; bts[i] = Kaart(lh, i < 4 ? NIMED[i] : "OMA NIMI", new Vector2((i - 2) * 295, -60), new Vector2(270, 380), ik(i), () => { pick = k; if (k < 4) Sfx.I.Say(NIMI_H[k]); }, 40); }
            ShotReq = "a3_nimed"; float t = 0; while (pick < 0) { t += Time.deltaTime; if (Auto && t > 1f) pick = 4; yield return null; }
            StartCoroutine(Kulda(bts[pick])); yield return new WaitForSeconds(.7f); Destroy(bl);
            if (pick < 4) { done(NIMED[pick]); yield break; }
            yield return Talk(A3[6]); string nm = null; yield return Tahepank(n => nm = n); done(nm);
        }
        IEnumerator Killud(List<Transform> bits, Vector3 c)
        {
            var v = new List<Vector3>(); foreach (var b in bits) v.Add(new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(2.2f, 3.4f), Random.Range(-1.6f, 1.6f)));
            float t = 0; while (t < 1.4f) { t += Time.deltaTime; for (int i = 0; i < bits.Count; i++) { var vv = v[i]; vv.y -= 9 * Time.deltaTime; v[i] = vv; var p = bits[i].position + vv * Time.deltaTime; float g = H(p.x, p.z) + .04f; if (p.y < g) { p.y = g; v[i] = Vector3.zero; } bits[i].position = p; } yield return null; }
            yield return new WaitForSeconds(6f); foreach (var b in bits) if (b != null) Destroy(b.gameObject);
        }
        /// tähepank (tähestiku järjekorras, O-208): laps paneb tähed ritta; KUSTUTA, VALMIS (≥ 2 tähte); robot: TIPI
        IEnumerator Tahepank(System.Action<string> done)
        {
            if (Kiire) { done(PlayerPrefs.GetString("lohe_nimi", "TIPI")); yield break; }
            string nm = ""; bool ok = false; var objs = new List<GameObject>(); GameObject bl; var lh = BLeht("PANE TÄHED RITTA", out bl); objs.Add(bl);
            var nameTxt = hud.Txt(lh, "_", 76, TextAnchor.MiddleCenter, PUIT); nameTxt.fontStyle = FontStyle.Bold; var nrt = (RectTransform)nameTxt.transform; nrt.anchorMin = nrt.anchorMax = new Vector2(.5f, .5f); nrt.sizeDelta = new Vector2(900, 110); nrt.anchoredPosition = new Vector2(0, 280);
            for (int i = 0; i < TAHED.Length; i++)
            {
                int k = i; int row = i / 9, col = i % 9; char ch = TAHED[k];
                Kaart(lh, ch.ToString(), new Vector2((col - 4) * 150, 150 - row * 135), new Vector2(132, 120), null, () => { if (nm.Length < 8) { nm += ch; Sfx.I.Say(char.ToLowerInvariant(ch).ToString()); } }, 58); // häälik kõlab (O-019)
            }
            var ku = hud.Btn(lh, "KUSTUTA", new Vector2(.5f, .5f), new Vector2(-320, -300), new Vector2(400, 110), KALJU, () => { if (nm.Length > 0) nm = nm.Substring(0, nm.Length - 1); }, 44);
            var va = hud.Btn(lh, "VALMIS", new Vector2(.5f, .5f), new Vector2(320, -300), new Vector2(400, 110), KULD, () => { if (nm.Length >= 2) ok = true; }, 48);
            float t = 0; string robot = "TIPI"; int ri = 0;
            while (!ok)
            {
                t += Time.deltaTime; if (Auto && t > .5f) { t = 0; if (ri < robot.Length) { nm += robot[ri++]; if (ri == 2) ShotReq = "a3_tahepank"; } else ok = true; }
                nameTxt.text = nm.Length == 0 ? "_" : nm; yield return null;
            }
            foreach (var o in objs) Destroy(o); done(nm);
        }
        static readonly string[] A4 = { "@beriti:Kes see on? Kas see on uus sõber?", "See on meie lohepoeg.", "@beriti:Kõik vaatavad ainult lohet. Mina olen ka siin!", "Oi, Beriti on pahane. Ta arvab, et me unustasime ta ära.", "Pahane olla võib. Aitame tal rahuneda.", "Hingame koos.", "Hinga sisse.", "Hinga välja.", "@beriti:Ma kartsin, et sa ei ole enam minu sõber.", "Sa oled ikka meie sõber. Sõpru võib olla mitu.", "@beriti:Kas ma võin lohele laulu laulda?", "Muidugi! Lohe kuulab ja jääb magama." };
        IEnumerator BeritiJaLohe()
        {
            var bp = door != null ? door.position : homeP + new Vector3(2, 0, 2); Ber.gameObject.SetActive(true); Ber.Follow = null; Ber.Teleport(bp); Ber.Giggle();
            var cam = CamRig.I; if (cam != null) { var mid = (bp + lohe.Pos) * .5f + Vector3.up; var cp = mid + (K.transform.position - mid).normalized * 4.5f + Vector3.up * 1.6f; cam.Shot(q => cp, q => mid, 55); }
            yield return Talk(A4[0], A4[1]);
            // Beriti venib pikaks pahuraks
            ShotReq = "a4_pahane"; yield return Venita(Ber.transform, 1.9f, .7f); yield return Talk(A4[2], A4[3], A4[4], A4[5]);
            var ring = HingaRing(); for (int b = 0; b < 3; b++) { yield return Talk(A4[6]); yield return Ring(ring, .5f, 1.4f, Auto ? .4f : 2f); yield return Talk(A4[7]); yield return Ring(ring, 1.4f, .5f, Auto ? .4f : 2f); } Destroy(ring.gameObject);
            yield return Venita(Ber.transform, 1f, .7f); Ber.Giggle(); ShotReq = "a4_rahu"; yield return Talk(A4[8], A4[9], A4[10], A4[11]);
            Ber.Follow = K.transform; Ber.Dist = 2.2f; Mark("beriti_lohe"); loheKaasas = true;
        }
        IEnumerator Venita(Transform t, float y, float dur) { var s0 = t.localScale; var s1 = new Vector3(y > 1.2f ? .8f : 1, y, y > 1.2f ? .8f : 1); float a = 0; while (a < dur) { a += Time.deltaTime; t.localScale = Vector3.Lerp(s0, s1, Mathf.SmoothStep(0, 1, a / dur)); yield return null; } }
        RectTransform HingaRing()
        {
            const int S = 256; var px = new Color32[S * S]; Fill(px, S, S, (x, y) => { float d = Mathf.Sqrt((x - 128) * (x - 128) + (y - 128) * (y - 128)); return d < 120 && d > 96 ? new Color32(120, 200, 240, 230) : d <= 96 ? new Color32(200, 235, 255, 90) : new Color32(0, 0, 0, 0); });
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply(false);
            var g = new GameObject("hingamisring", typeof(RectTransform), typeof(RawImage)); g.transform.SetParent(hud.Play, false); var rt = (RectTransform)g.transform; rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f); rt.sizeDelta = new Vector2(420, 420); rt.anchoredPosition = new Vector2(0, 80);
            var ri = g.GetComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; rt.localScale = Vector3.one * .5f; return rt;
        }
        IEnumerator Ring(RectTransform r, float a0, float a1, float dur) { float t = 0; while (t < dur) { t += Time.deltaTime; r.localScale = Vector3.one * Mathf.Lerp(a0, a1, Mathf.SmoothStep(0, 1, t / dur)); yield return null; } }
        IEnumerator Wobble(Transform t, float dur) { float a = 0; var r0 = t.rotation; while (a < dur) { a += Time.deltaTime; t.rotation = r0 * Quaternion.Euler(Mathf.Sin(a * 22) * 9 * (1 - a / dur), 0, Mathf.Cos(a * 19) * 7 * (1 - a / dur)); yield return null; } t.rotation = r0; }
        static void Stage(KB kb, int pi, int st, float lo, float hi) { if (pi == 0) Lohesaar.RoundStage(kb, st, 6.2f, lo, hi, 4242); else Lohesaar.RoundStage(kb, st, 5.6f, lo, hi, 4343, KC.Krohv4, KC.Katus0); } // 2. krunt: roosa sein, punane katus (küla seenemaja on kõrval)
        /// lühike vaade (maja valmis, elanik, nimesilt): kaamera näitab kohta, siis tagasi Klotsu taha
        /// kaadrikaamera vaba: lõik kaamerast vaatepunkti (v.a viimased 2,5 m) ei läbi külamaja, platsi puud ega puuvõra (27.11: k1 kaadrid olid seinte ja roosa võra sees)
        bool CamOk(Vector3 cp, Vector3 lk)
        {
            var dv = lk - cp; float L = dv.magnitude; if (L < .1f) return true;
            for (float t = 0; t <= L - 2.5f; t += .8f)
            {
                var q = cp + dv * (t / L);
                foreach (var c in S.CamBlock) { float dx = q.x - c.x, dz = q.z - c.y; if (dx * dx + dz * dz < c.z * c.z && q.y < c.w) return false; }
                foreach (var tr in S.Puud) { float dx = q.x - tr.p.x, dz = q.z - tr.p.z; if (dx * dx > 100 || dz * dz > 100) continue; float h = 7.2f * tr.s, r = h * .45f; if (dx * dx + dz * dz < r * r && q.y > tr.p.y + h * .2f && q.y < tr.p.y + h * 1.1f) return false; }
            }
            return true;
        }
        /// lähim vaba kaamerakoht: pööra vaatepunkti ümber ±25° sammuga, siis tõsta
        Vector3 FreeCam(Vector3 cp, Vector3 lk)
        {
            if (CamOk(cp, lk)) return cp;
            for (int up = 0; up < 3; up++) for (int k = 1; k <= 7; k++)
                {
                    float ang = (k % 2 == 1 ? 1 : -1) * ((k + 1) / 2) * 25f; var q = lk + Quaternion.Euler(0, ang, 0) * (cp - lk) + Vector3.up * up * 3f;
                    if (CamOk(q, lk)) { Debug.Log("[K] viil kaamera nihutatud " + ang + "° +" + up * 3 + " m"); return q; }
                }
            return cp + Vector3.up * 8f;
        }
        IEnumerator Cine(Vector3 cp, Vector3 lk, float dur, string shot)
        {
            var cam = CamRig.I; if (cam == null) yield break;
            { var dv = cp - lk; float best = dv.magnitude; foreach (var h in Physics.RaycastAll(lk, dv.normalized, dv.magnitude, ~0, QueryTriggerInteraction.Ignore)) { if (h.collider is CharacterController || h.collider.GetComponentInParent<Animator>() != null) continue; best = Mathf.Min(best, h.distance - .7f); } // 27.11: kaader jäi naabermaja sisse (k1_maja pilt seintest)
              if (best < dv.magnitude - .01f) { Debug.Log("[K] viil kaamera ette " + shot + " " + dv.magnitude.ToString("0.0") + " → " + Mathf.Max(3f, best).ToString("0.0")); cp = lk + dv.normalized * Mathf.Max(3f, best); } }
            cp = FreeCam(cp, lk);
            cam.Shot(q => cp, q => lk, 55); yield return new WaitForSeconds(.6f); if (shot != null) ShotReq = shot; yield return new WaitForSeconds(dur); cam.Follow(K.transform);
        }
        IEnumerator VillageBuild()
        {
            yield return Talk(L_KYLA1); tonu.gameObject.SetActive(true);
            var gm = Mats.ParticleAlpha(new Color(.35f, .72f, 1f, .55f)); // Otti pilt 4: selgelt sinine kummitusmaja
            for (int pi = 0; pi < Lohesaar.KYLA_KRUNT.Length; pi++)
            {
                var c2 = Lohesaar.KYLA_KRUNT[pi]; var pc = On(c2.x, c2.y);
                Goal(pc, 4.4f); Hint("MINE KULDSE KRUNDI JUURDE");
                while (!AtGoal()) yield return null;
                NoGoal(); Mark("kylakrunt" + (pi + 1));
                { var d0 = (Lohesaar.KYLA_PLATS - c2).normalized; var front = On(c2.x + d0.x * 6.5f, c2.y + d0.y * 6.5f); for (int k = 0; k < 12; k++) { float ang = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 30f; var dd = Quaternion.Euler(0, ang, 0) * new Vector3(d0.x, 0, d0.y); var q = On(c2.x + dd.x * 6.5f, c2.y + dd.z * 6.5f); if (Wide(q, 1.2f)) { front = q; d0 = new Vector2(dd.x, dd.z); break; } } K.Teleport(front, Mathf.Atan2(-d0.x, -d0.y) * Mathf.Rad2Deg); } // Klotsu astub krundi ette, maja ei kasva tema ümber
                goal = K.transform.position; goalR = 60f; hasGoal = true; // robot seisab (pildid), majakat pole; tee otsimine maja sisse andis 600 ms nõksud
                var dir = (Lohesaar.KYLA_PLATS - c2).normalized; float yaw = Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg; float gc = pc.y, lo = 0, hi = 0;
                for (int i = 0; i < 4; i++) { float h = H(c2.x + (i % 2 == 0 ? -2.8f : 2.8f), c2.y + (i < 2 ? -2.8f : 2.8f)) - gc; lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
                var root = new GameObject("kylamaja_" + (pi + 1)).transform; root.SetParent(transform, false); root.position = pc; root.rotation = Quaternion.Euler(0, yaw, 0);
                var gk = new KB { Solid = false }; for (int st = 0; st < Lohesaar.STAGES; st++) Stage(gk, pi, st, lo, hi);
                var ghost = gk.Go("kummitus", root); ghost.transform.localPosition = Vector3.zero; ghost.transform.localRotation = Quaternion.identity;
                foreach (var mr in ghost.GetComponentsInChildren<MeshRenderer>()) { var ms = mr.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = gm; mr.sharedMaterials = ms; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                { var lkG = pc + Vector3.up * 2f; var cG = FreeCam(pc + new Vector3(dir.x, 0, dir.y) * 12.5f + Vector3.up * 6.5f, lkG); CamRig.I.Shot(q => cG, q => lkG, 55); } // kummitusmaja ja ehitus paigalt kaadrist (taga oli platsi puu võra)
                Sfx.I.Play("portal", .6f); ShotReq = "k" + (pi + 1) + "_kummitus"; tonu.GoTo(On(c2.x + 3.8f, c2.y + 3.8f), 2f);
                if (pi == 0) yield return Talk(T1, T2, T3); else yield return Talk(L_EHITA); Hint("EHITA MAJA");
                for (int st = 0; st < Lohesaar.STAGES; st++)
                {
                    yield return Gold("EHITA");
                    var kb = new KB { Solid = false }; Stage(kb, pi, st, lo, hi); var g = kb.Go("osa_" + st, root); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
                    Sfx.I.Play("plumps", .9f); StartCoroutine(Pop(g.transform));
                    if (pi == 0 && st == 1) yield return Talk(T4); else if (pi == 0 && st == 3) yield return Talk(T5); else if (st == 2) yield return Talk(L_VEEL); else yield return new WaitForSeconds(.4f);
                }
                Destroy(ghost); for (int k = root.childCount - 1; k >= 0; k--) Destroy(root.GetChild(k).gameObject); // 5 osa → 1 võrk (1 joonistuskutse 5 asemel)
                { var all = new KB { Solid = false }; for (int st = 0; st < Lohesaar.STAGES; st++) Stage(all, pi, st, lo, hi); var g = all.Go("maja", root); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; }
                Block(new Rect(c2.x - 3f, c2.y - 3f, 6f, 6f)); Sfx.I.Play("chime", 1f); Mark("kylamaja" + (pi + 1)); Hint("");
                var side = new Vector3(-dir.y, 0, dir.x); var camP = pc + new Vector3(dir.x, 0, dir.y) * (pi == 0 ? 11f : 9f) + side * (pi == 0 ? 3.5f : -7f) + Vector3.up * 5.5f; var lookP = pc + Vector3.up * 2.2f;
                yield return Cine(camP, lookP, 1.6f, "k" + (pi + 1) + "_maja"); if (pi == 0) yield return Talk(T6);
                // elanik tuleb platsilt ja jääb ukse ette
                {
                    var from = On(Lohesaar.KYLA_PLATS.x + dir.x * -8.5f, Lohesaar.KYLA_PLATS.y + dir.y * -8.5f); var door = pc + new Vector3(dir.x, 0, dir.y) * (pi == 0 ? 4f : 4.3f); door.y = H(door.x, door.z);
                    var cr = pre[pi]; cr.gameObject.SetActive(true); cr.Teleport(from, yaw + 180); Residents.Add(cr); if (pi == 1) cr.Anim("Wave");
                    goal = K.transform.position; goalR = 60f; hasGoal = true; // robot seisab (pilt), majakat pole
                    bool there = false; cr.GoTo(door, 1.4f, () => there = true); float wt = 0; while (!there && wt < 12) { wt += Time.deltaTime; yield return null; }
                    
                }
                StartCoroutine(Cine(camP, lookP + new Vector3(dir.x, 0, dir.y) * 2.5f, 2.2f, "k" + (pi + 1) + "_elanik")); yield return Talk(pi == 0 ? MUHV : TUULI); Mark("kolis" + (pi + 1)); hasGoal = false;
            }
            yield return Talk(L_KASVAB); Mark("kyla"); tonu.gameObject.SetActive(false);
            // B4 + C0: õpetaja Elli ja Vana Kilpkonn külaplatsil (tund R1 tuleb lõimest „Too tunnid ja ülesanded Unitysse“)
            elli.gameObject.SetActive(true); kilpkonn.gameObject.SetActive(true); var pl = On(Lohesaar.KYLA_PLATS.x, Lohesaar.KYLA_PLATS.y - 5f);
            Goal(pl, 4f); Hint("MINE KÜLAPLATSILE"); while (!AtGoal()) yield return null; NoGoal(); goal = K.transform.position; goalR = 60f; hasGoal = true;
            ShotReq = "k_kilpkonn"; yield return Talk(ELLI); yield return Talk(C0); Mark("kilpkonn");
            // päeva tund (lõim „Too tunnid ja ülesanded Unitysse“, U2: Klotsu kool, O-208)
            yield return Gold("TUND"); yield return Tund(true); hasGoal = false;
        }
        // O-267 küla nimi: laps valib nime, see ilmub väravasildile (Otti Gemini pilt 2: nimeta silt, laps paneb nime)
        static readonly string[] NAMES = { "PÄIKESEKÜLA", "LILLEKÜLA", "KLOTSIKÜLA", "SEENEKÜLA", "VIKERKAAREKÜLA", "UNISTUSTE KÜLA" };
        TextMesh signTxt;
        IEnumerator NameVillage()
        {
            var sp = Lohesaar.KYLA_SILT; var at = On(sp.x, sp.y - 3f);
            Goal(at, 3f); Hint("MINE KÜLA VÄRAVASSE"); while (!AtGoal()) yield return null; NoGoal(); goal = at; goalR = 3f; hasGoal = true;
            yield return Talk(L_NIMI); Hint("");
            string chosen = null; var btns = new List<GameObject>();
            for (int i = 0; i < NAMES.Length; i++)
            {
                int k = i; var col = U.Hex(i % 3 == 0 ? "#ffcf48" : i % 3 == 1 ? "#8fd36b" : "#7cc4f2");
                var b = hud.Btn(hud.Play, NAMES[i], new Vector2(.5f, .5f), new Vector2(i % 2 == 0 ? -280 : 280, 230 - (i / 2) * 170), new Vector2(520, 140), col, () => chosen = NAMES[k], 42); btns.Add(b.gameObject);
            }
            float t = 0; if (Kiire) chosen = PlayerPrefs.GetString("lohe_kylanimi", NAMES[0]); while (chosen == null) { t += Time.deltaTime; if (Auto && t > 1.5f) chosen = NAMES[0]; yield return null; }
            foreach (var b in btns) Destroy(b);
            PlayerPrefs.SetString("lohe_kylanimi", chosen); SetSign(chosen); Sfx.I.Play("chime", 1f);
            var sg = On(sp.x, sp.y); StartCoroutine(Cine(sg + new Vector3(1.5f, 2.4f, -6.5f), sg + Vector3.up * 3f, 2.2f, "k_nimi")); yield return Talk(L_NIMI2); Mark("nimi"); hasGoal = false;
        }
        void SetSign(string s)
        {
            if (signTxt == null)
            {
                var g = new GameObject("kyla_nimi"); g.transform.SetParent(transform, false); var sp = Lohesaar.KYLA_SILT; float y = H(sp.x, sp.y) - .15f;
                g.transform.position = new Vector3(sp.x, y + 3.02f, sp.y - .1f);
                signTxt = g.AddComponent<TextMesh>(); var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); signTxt.font = f; g.GetComponent<MeshRenderer>().sharedMaterial = f.material;
                signTxt.anchor = TextAnchor.MiddleCenter; signTxt.alignment = TextAlignment.Center; signTxt.fontSize = 64; signTxt.characterSize = .05f; signTxt.color = U.Hex("#3b2410"); signTxt.fontStyle = FontStyle.Bold;
            }
            signTxt.text = s;
        }
        IEnumerator Lid() { float t = 0; while (t < .6f) { t += Time.deltaTime; chestLid.transform.localRotation = Quaternion.Euler(-Mathf.SmoothStep(0, 105, t / .6f), 0, 0); yield return null; } }
        IEnumerator Pop(Transform b) { float t = 0; while (t < .35f) { t += Time.deltaTime; float k = t / .35f; b.localScale = Vector3.one * (k < .7f ? Mathf.Lerp(.2f, 1.15f, k / .7f) : Mathf.Lerp(1.15f, 1f, (k - .7f) / .3f)); yield return null; } b.localScale = Vector3.one; }
        IEnumerator KoduKit()
        {
            S.KoduKit(new Vector3(plotP.x, plotY, plotP.z), 0, 4242); LohePuud.Varske = true; koduKit = true; kloShown = true; KloNahtav(false);
            for (int i = 0; i < placed.Count; i++) if (placed[i] != null) placed[i].transform.localScale = i == 4 ? new Vector3(.72f, .9f, .72f) : new Vector3(.86f, .97f, .86f); // kaugvaade 30–38 m: komplekti seinte sees
            if (uksGo != null) uksGo.SetActive(false); if (door != null) door.position = new Vector3(plotP.x - 1.25f, plotY, door.position.z - .2f);
            Sfx.I.Play("chime", 1.2f); if (!Kiire) StartCoroutine(Konfetid(new Vector3(plotP.x, plotY + 3f, plotP.z - 3f))); yield return new WaitForSeconds(.4f); if (placed.Count > 4 && placed[4] != null) placed[4].transform.localScale = new Vector3(.72f, .9f, .72f); // Pop lõpetab skaalaga 1
        }
        bool koduKit, kloShown; float camT; public int camN, camYl; // klotsid on komplektimaja kaugvaade: lähedal peidus (paistsid uksest ja aknast)
        void KloNahtav(bool on) { if (on == kloShown) return; kloShown = on; foreach (var b in placed) if (b != null) b.SetActive(on); }
        GameObject uksGo;
        void Door()
        {
            var kb = new KB { Solid = false }; float s = 2.5f; var z = plotP.z - s - .03f;
            kb.Quad(new Vector3(plotP.x - .6f, plotY, z), new Vector3(plotP.x - .6f, plotY + 2.1f, z), new Vector3(plotP.x + .6f, plotY + 2.1f, z), new Vector3(plotP.x + .6f, plotY, z), KC.Uks, -1);
            uksGo = kb.Go("uks", transform); door = new GameObject("ukse_ees").transform; door.SetParent(transform, false); door.position = new Vector3(plotP.x, plotY, z - .8f);
        }
        /// küla ärkab: lilled krundi ja platsi ümber, kõlab helin
        void Wake()
        {
            var kb = new KB { Solid = false }; var c = new Vector2(plotP.x, plotP.z);
            for (int i = 0; i < 70; i++)
            {
                float a = U.Hash(i, 1, 77) * Mathf.PI * 2, r = 6 + U.Hash(i, 2, 77) * 22; var p = On(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r); if (!S.Walk(p)) continue;
                kb.Cyl(p, .04f, .45f, 4, KC.Leht, KC.Leht); kb.Ball(p + Vector3.up * .5f, Vector3.one * .16f, 6, i % 3 == 0 ? KC.LillKollane : i % 3 == 1 ? KC.Lill : KC.LehtRoosa);
            }
            flowers = kb.Go("lilled", transform); Sfx.I.Play("chime", 1f); Sfx.I.Music(true);
        }
        IEnumerator Glide()
        {
            flying = true; Hint(""); glider.SetActive(true); if (gliderShow != null) gliderShow.SetActive(false); float dur = 15f, t = 0; var cam = CamRig.I; var a = glideA + Vector3.up * 1.5f; var b = glideB;
            float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg; StartCoroutine(Talk(L_LENDA)); Sfx.I.Play("puhh", .7f);
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; if (cam != null) cam.Shot(q => K.transform.position - fwd * 9f + Vector3.up * 4.5f, q => K.transform.position + fwd * 6f + Vector3.up * 1f, 55);
            while (t < dur)
            {
                t += Time.deltaTime; float k = Mathf.Clamp01(t / dur); var p = Vector3.Lerp(a, b, k);
                float lift = Mathf.Sin(k * Mathf.PI) * 9f, floor = H(p.x, p.z) + (k < .85f ? 10f : 1f);
                p.y = Mathf.Max(Mathf.Lerp(a.y, b.y, k) + lift, k < .92f ? floor : p.y);
                K.Teleport(p, yaw); glider.transform.position = p + Vector3.up * 2.6f; glider.transform.rotation = Quaternion.Euler(Mathf.Sin(t * 1.7f) * 4, yaw, Mathf.Sin(t * 1.1f) * 7);
                yield return null;
            }
            K.Teleport(b, yaw); glider.SetActive(false); flying = false; Sfx.I.Play("plumps", .8f); if (cam != null) cam.Follow(K.transform);
        }

        void LateUpdate()
        {
            if (K == null) return;
            if (koduKit && CamRig.I != null && CamRig.I.Cam != null) KloNahtav((CamRig.I.Cam.transform.position - plotP).sqrMagnitude > 900);
            if (Auto && CamRig.I != null && CamRig.I.Cam != null && Time.time > camT) { camT = Time.time + 1; float px = CamRig.I.Cam.transform.eulerAngles.x; if (px > 180) px -= 360; camN++; if (px > 55) { camYl++; if (camYl % 10 == 1) Debug.Log("[K] viil kaamera ülal " + px.ToString("0") + "° Klotsu " + K.transform.position.ToString("F0") + " samm " + Step); } } // 28.11 telefon: kaamera keeras ise alla
            if (Auto && Time.unscaledDeltaTime > .12f && Time.time - T0 > 5) { var cpp = CamRig.I != null ? CamRig.I.Cam.transform.position : Vector3.zero; Debug.Log("[K] viil NÕKS " + (Time.unscaledDeltaTime * 1000).ToString("0") + " ms t " + (Time.time - T0).ToString("0.0") + " Klotsu (" + K.transform.position.x.ToString("0") + ", " + K.transform.position.z.ToString("0") + ") kaamera (" + cpp.x.ToString("0") + ", " + cpp.y.ToString("0") + ", " + cpp.z.ToString("0") + ") gc " + System.GC.CollectionCount(0) + " lod " + S.LodSwitches); }
            if (carrying) egg.transform.position = K.transform.position + Vector3.up * (K.Height + .25f);
            if (hasGoal) beacon.transform.localScale = new Vector3(1 + Mathf.Sin(Time.time * 3) * .15f, 1, 1 + Mathf.Sin(Time.time * 3) * .15f);
            var kp = K.transform.position;
            for (int i = 0; i < stoneGo.Count; i++)
            {
                var g = stoneGo[i]; if (g == null) continue; var d = g.transform.position - kp; float d2 = d.x * d.x + d.z * d.z;
                bool vis = d2 < 45 * 45; if (g.activeSelf != vis) g.SetActive(vis);
                if (vis) g.transform.rotation = Quaternion.Euler(0, Time.time * 60 + i * 30, 0);
                if (d2 < 1.7f * 1.7f && Mathf.Abs(d.y) < 2.5f) { Destroy(g); stoneGo[i] = null; Stones++; if (!Auto) PlayerPrefs.SetInt("lohe_kivid", PlayerPrefs.GetInt("lohe_kivid", 0) | (1 << i)); Sfx.I.Play("chime", .7f); if (!talking) StartCoroutine(Talk(Stones == STONES ? L_KIVID : L_KIVI)); if (stoneTxt != null) stoneTxt.text = "KIVID " + Stones + " / " + STONES; if (Stones == STONES) { Mark("kivid"); if (Done) Hint(""); } }
            }
            mapT -= Time.deltaTime; if (mapT <= 0) { mapT = .5f; DrawMap(); }
            var cp = CamRig.I != null && CamRig.I.Cam != null ? CamRig.I.Cam.transform.position : kp; // elanikud kaugelt peidus (GLB-dino ~50k kolmnurka, telefoni eelarve)
            // ajutised dino-elanikud on ~70k kolmnurka (robot 25.11: kaks korraga = 336k > 300k) → nähtav ainult lähim ja ≤ 18 m (Tripo elanikud tulevad kergemad)
            foreach (var r in Residents) if (r != null) { var dd = r.Pos - cp; bool v = dd.x * dd.x + dd.z * dd.z < 60 * 60; if (r.gameObject.activeSelf != v) r.gameObject.SetActive(v); }
            LoheJarel(); LinlaneTap(); foreach (var r in linlased) { var dd = r.Pos - cp; bool v = dd.x * dd.x + dd.z * dd.z < 38 * 38; if (r.gameObject.activeSelf != v) r.gameObject.SetActive(v); } // 26.11: Sadamalinnas 166 kutset → linlased ≤ 38 m
            foreach (var r in lapsed) { var dd = r.Pos - cp; bool v = dd.x * dd.x + dd.z * dd.z < 38 * 38; if (r.gameObject.activeSelf != v) r.gameObject.SetActive(v); }
            if (Auto && !flying) { SkipCheck(); AutoMove(); }
        }

        // ---------- robot: A* 3 m ruudustikul Walk() järgi, siis sirgendus ----------
        const float GC = 3f; const int GN = (int)(2 * Lohesaar.HALF / GC); sbyte[] walk; float autoWait, autoStill; Vector3 autoLast; public int AutoFail, AutoPaths, AutoReplan;
        bool W(int i, int j)
        {
            if (i < 0 || j < 0 || i >= GN || j >= GN) return false; if (walk == null) walk = new sbyte[GN * GN]; int k = j * GN + i;
            if (walk[k] == 0) walk[k] = (sbyte)(Wide(Cw(i, j), .9f) ? 1 : -1); return walk[k] > 0;
        }
        /// uus maja kõnnivõrku: lahter uuesti Walk() järgi (Prewarm tegi enne maja)
        void Block(Rect r)
        {
            S.AddBlock(r); reach = null; if (walk == null) return; var e = new Rect(r.x - GC, r.y - GC, r.width + 2 * GC, r.height + 2 * GC);
            for (int j = 0; j < GN; j++) for (int i = 0; i < GN; i++) { var c = Cw(i, j); if (e.Contains(new Vector2(c.x, c.z))) walk[j * GN + i] = 0; }
            if (K != null) StartCoroutine(Vabasta()); // 27.11: uus maja võis Klotsu kinni piirata (robot: krundi juures taskus)
            if (midC != null) for (int j = 0; j < MID_N; j++) for (int i = 0; i < MID_N; i++) { float x = -Lohesaar.HALF + (i * .5f + .5f) * GC, z = -Lohesaar.HALF + (j * .5f + .5f) * GC; if (e.Contains(new Vector2(x, z))) midC[j * MID_N + i] = 0; }
        }
        public IEnumerator Prewarm() { for (int j = 0; j < GN; j++) { for (int i = 0; i < GN; i++) W(i, j); if (j % 4 == 3) yield return null; } }
        static Vector3 Cw(int i, int j) { float x = -Lohesaar.HALF + (i + .5f) * GC, z = -Lohesaar.HALF + (j + .5f) * GC; return new Vector3(x, Lohesaar.H(x, z), z); }
        static Vector2Int Gc(Vector3 p) { return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((p.x + Lohesaar.HALF) / GC), 0, GN - 1), Mathf.Clamp(Mathf.FloorToInt((p.z + Lohesaar.HALF) / GC), 0, GN - 1)); }
        /// lähim kõnnitav lahter (±3) – Klotsu võib seista kitsas kohas, mille lahtri kese on maja peal
        Vector2Int Near(Vector2Int c)
        {
            if (W(c.x, c.y)) return c; float best = 1e9f; var r = c;
            for (int j = c.y - 3; j <= c.y + 3; j++) for (int i = c.x - 3; i <= c.x + 3; i++) if (W(i, j)) { float d = (i - c.x) * (i - c.x) + (j - c.y) * (j - c.y); if (d < best) { best = d; r = new Vector2Int(i, j); } }
            return r;
        }
        /// kivi on kättesaadav: tema lahter on algusest (Spawn) kõnnitavate lahtrite kaudu ühendatud (üks laiutiotsing kõigi kivide jaoks)
        bool[] reach;
        bool Reach(Vector3 p)
        {
            if (reach == null)
            {
                reach = new bool[GN * GN]; var st = Near(Gc(S.Spawn)); var q = new Queue<int>(); int s0 = st.y * GN + st.x; reach[s0] = true; q.Enqueue(s0);
                while (q.Count > 0)
                {
                    int cur = q.Dequeue(), ci = cur % GN, cj = cur / GN;
                    for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                        {
                            int ni = ci + di, nj = cj + dj; if ((di == 0 && dj == 0) || !W(ni, nj)) continue; if (di != 0 && dj != 0 && (!W(ci + di, cj) || !W(ci, cj + dj))) continue; if (!Edge(ci, cj, ni, nj)) continue;
                            int nk = nj * GN + ni; if (!reach[nk]) { reach[nk] = true; q.Enqueue(nk); }
                        }
                }
            }
            var c = Gc(p); return W(c.x, c.y) && reach[c.y * GN + c.x] && Clear(Cw(c.x, c.y), p);
        }
        /// kui Klotsu seisab kohas, kust algusesse ei pääse (maja ehitati ümber), viib ta lähimasse ühendatud kohta
        IEnumerator Vabasta()
        {
            yield return null; if (K == null) yield break; var kp = K.transform.position; Reach(kp); var c = Gc(kp); if (reach == null || (W(c.x, c.y) && reach[c.y * GN + c.x])) yield break;
            float best = 1e9f; int bi = -1, bj = -1;
            for (int j = c.y - 8; j <= c.y + 8; j++) for (int i = c.x - 8; i <= c.x + 8; i++) { if (i < 0 || j < 0 || i >= GN || j >= GN || !W(i, j) || !reach[j * GN + i]) continue; float d = (i - c.x) * (i - c.x) + (j - c.y) * (j - c.y); if (d < best) { best = d; bi = i; bj = j; } }
            if (bi < 0) yield break; var to = Cw(bi, bj); K.Teleport(to, K.Yaw); Debug.Log("[K] viil Klotsu vabastatud (" + kp.x.ToString("0.0") + ", " + kp.z.ToString("0.0") + ") → (" + to.x.ToString("0.0") + ", " + to.z.ToString("0.0") + ")");
        }
        float[] pg; int[] pcame; bool[] pclosed; // A* puhvrid korduvkasutuseks (iga 0,4 s uus massiiv = prügikoristuse nõks)
        public List<Vector3> PathTo(Vector3 from, Vector3 to)
        {
            var a = Gc(from); var b = Gc(to); if (pg == null) { pg = new float[GN * GN]; pcame = new int[GN * GN]; pclosed = new bool[GN * GN]; } var g = pg; var came = pcame; var closed = pclosed; for (int k = 0; k < g.Length; k++) { g[k] = 1e9f; came[k] = -1; closed[k] = false; }
            a = Near(a); b = Near(b);
            if (false) { float best = 1e9f; for (int j = b.y - 3; j <= b.y + 3; j++) for (int i = b.x - 3; i <= b.x + 3; i++) if (W(i, j)) { float d = (i - b.x) * (i - b.x) + (j - b.y) * (j - b.y); if (d < best) { best = d; b = new Vector2Int(i, j); } } }
            var open = new SortedSet<System.ValueTuple<float, int>>(); int s0 = a.y * GN + a.x, t0 = b.y * GN + b.x; g[s0] = 0; open.Add(new System.ValueTuple<float, int>(0, s0)); int it = 0;
            while (open.Count > 0 && it++ < 60000)
            {
                var top = open.Min; open.Remove(top); int cur = top.Item2; if (closed[cur]) continue; closed[cur] = true; if (cur == t0) break;
                int ci = cur % GN, cj = cur / GN;
                for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                    {
                        if (di == 0 && dj == 0) continue; int ni = ci + di, nj = cj + dj; if (!W(ni, nj)) continue; if (di != 0 && dj != 0 && (!W(ci + di, cj) || !W(ci, cj + dj))) continue; if (!Edge(ci, cj, ni, nj)) continue;
                        int nk = nj * GN + ni; float ng = g[cur] + (di != 0 && dj != 0 ? 1.414f : 1f); if (ng >= g[nk]) continue;
                        g[nk] = ng; came[nk] = cur; float hh = Mathf.Sqrt((ni - b.x) * (ni - b.x) + (nj - b.y) * (nj - b.y)); open.Add(new System.ValueTuple<float, int>(ng + hh, nk));
                    }
            }
            if (came[t0] < 0 && t0 != s0) return null;
            var pts = new List<Vector3>(); for (int k = t0; k >= 0 && k != s0; k = came[k]) pts.Add(Cw(k % GN, k / GN)); pts.Reverse(); pts.Add(new Vector3(to.x, H(to.x, to.z), to.z));
            var outp = new List<Vector3>(); var at = from;
            for (int k = 0; k < pts.Count; k++) { if (k == pts.Count - 1 || !Clear(at, pts[k + 1])) { outp.Add(pts[k]); at = pts[k]; } }
            return outp;
        }
        /// lahtrite vaheline serv ei lähe läbi puutüve (lahter 3 m, tüvi võis jääda kahe lahtri piirile → Klotsu jäi puu taha kinni, v2c)
        /// + müür, trepiäär, järsak lahtrite vahel (26.11: robot jäi küla platsi trepile ja krundi juurde kinni – lahtrikeskmed kõnnitavad, vahel müür) – tulemus vahemällu
        // laadimine 22 s ja 5 FPS (robot 26.11, 5 Walk-kontrolli serva kohta) → ainult serva keskpunkt, vahemälu poole lahtri võrgus (ühine mõlemale suunale)
        sbyte[] midC; const int MID_N = GN * 2;
        bool Edge(int ci, int cj, int ni, int nj)
        {
            if (midC == null) midC = new sbyte[MID_N * MID_N]; int mk = (cj + nj) * MID_N + (ci + ni); if (midC[mk] != 0) return midC[mk] > 0;
            var q = Vector3.Lerp(Cw(ci, cj), Cw(ni, nj), .5f); bool ok = !S.NearTrunk(q, .5f) && S.Walk(q); midC[mk] = (sbyte)(ok ? 1 : -1); return ok;
        }
        bool Clear(Vector3 a, Vector3 b)
        {
            float L = Vector3.Distance(a, b); var sd = Vector3.Cross(Vector3.up, b - a).normalized * .6f;
            for (float t = .5f; t < L; t += .5f) { var p = Vector3.Lerp(a, b, t / L); if (S.NearTrunk(p, .55f) || !S.Walk(p) || !S.Walk(p + sd) || !S.Walk(p - sd)) return false; }
            return true;
        }
        /// O-264 tihe linn: koht on kõnnitav ka r kaugusel 4 suunas (kitsad majavahed ei lähe robotiteele ega kividele)
        bool Wide(Vector3 p, float r) { return !S.NearTrunk(p, r * .75f) && S.Walk(p) && S.Walk(p + new Vector3(r, 0, 0)) && S.Walk(p - new Vector3(r, 0, 0)) && S.Walk(p + new Vector3(0, 0, r)) && S.Walk(p - new Vector3(0, 0, r)); }
        // robot: kivi, mille poole 30 s jooksul ei edene, jääb vahele (logi + viil.json), et üks kinni jäämine ei peataks kogu läbimängu
        readonly HashSet<int> skip = new HashSet<int>(); public readonly List<string> Skipped = new List<string>(); int tgtIdx = -1; float tgtBest, tgtT;
        void SkipCheck()
        {
            if (Step < 10 || hasGoal) { tgtIdx = -1; return; } var kp = K.transform.position; int bi = -1; float best = 1e9f;
            for (int i = 0; i < stoneGo.Count; i++) if (stoneGo[i] != null && !skip.Contains(i)) { float d = (stoneP[i] - kp).sqrMagnitude; if (d < best) { best = d; bi = i; } }
            if (bi != tgtIdx) { tgtIdx = bi; tgtBest = best; tgtT = 0; return; }
            if (best < tgtBest - 1f) { tgtBest = best; tgtT = 0; return; }
            if (!talking && (tgtT += Time.deltaTime) > 30 && bi >= 0) { skip.Add(bi); var p = stoneP[bi]; var s = "kivi " + bi + " (" + p.x.ToString("0.0") + ", " + p.z.ToString("0.0") + ") Klotsu (" + kp.x.ToString("0.0") + ", " + kp.z.ToString("0.0") + ")"; Skipped.Add(s); Debug.Log("[K] loheviil VAHELE " + s); tgtIdx = -1; ShotReq = "vahele_kivi" + bi; }
        }
        Vector3 AutoTarget()
        {
            if (hasGoal) return goal;
            if (Step >= 10) { float best = 1e9f; Vector3 bp = Vector3.zero; bool any = false; var kp = K.transform.position; for (int i = 0; i < stoneGo.Count; i++) if (stoneGo[i] != null && !skip.Contains(i)) { float d = (stoneP[i] - kp).sqrMagnitude; if (d < best) { best = d; bp = stoneP[i]; any = true; } } if (any) return bp; }
            return new Vector3(float.NaN, 0, 0);
        }
        void AutoMove()
        {
            if (K.Moving && !talking)
            {
                // tee jäi seina taha (Klotsu ei liigu 2,5 s) → tee maha ja uus tee
                if ((K.transform.position - autoLast).sqrMagnitude > .09f) { autoLast = K.transform.position; autoStill = 0; }
                else if ((autoStill += Time.deltaTime) > 2.5f) { autoStill = 0; K.GoPath(new List<Vector3>(), 0); autoWait = 0; AutoReplan++; }
                return;
            }
            if (talking) return; autoWait -= Time.deltaTime; if (autoWait > 0) return; autoWait = .4f;
            var t = AutoTarget(); if (float.IsNaN(t.x)) return; if ((t - K.transform.position).sqrMagnitude < .8f) return;
            var p = PathTo(K.transform.position, t); AutoPaths++;
            if (p == null || p.Count == 0) { AutoFail++; Log.Add("tee puudub " + t); autoWait = 2f; if (AutoFail % 5 == 1) { var kp0 = K.transform.position; var gc = Gc(t); var kc = Gc(kp0); Debug.LogWarning("[K] loheviil TEE PUUDUB siht (" + t.x.ToString("0.0") + ", " + t.z.ToString("0.0") + ") W=" + W(gc.x, gc.y) + " Klotsu (" + kp0.x.ToString("0.0") + ", " + kp0.z.ToString("0.0") + ") W=" + W(kc.x, kc.y) + " reach=" + (reach != null ? reach[gc.y * GN + gc.x] + "/" + reach[kc.y * GN + kc.x] : "-")); } return; }
            K.GoPath(p, K.RunSpeed);
        }
        public Vector3 Goal3 { get { return goal; } }
        public bool Talking { get { return talking; } }
        void OnDestroy()
        {
            if (map != null) Destroy(map.gameObject); if (stoneTxt != null) Destroy(stoneTxt.gameObject); if (gold != null) Destroy(gold.gameObject);
            if (hud != null) { hud.Sub(""); hud.Hint(""); } if (I == this) I = null;
        }
        public bool HasGoal { get { return hasGoal; } }
    }
}
