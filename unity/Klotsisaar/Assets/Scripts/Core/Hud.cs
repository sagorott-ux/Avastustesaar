// Kasutajaliides (uGUI, koodist): näidiste menüü, juhtkang, nupud, subtiitrid, filmiribad, tiitrid
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Klotsi
{
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public Canvas Canvas; RectTransform root; Font font; Sprite round, circle;
        Text sub, title, fps, hint, err; readonly System.Collections.Generic.List<string> errs = new System.Collections.Generic.List<string>(); Image barTop, barBot, fade; CanvasGroup titleG;
        public RectTransform Menu, Moves, Play, FilmBar; public Joy Joy;
        float fpsT, fpsN, fpsV; public float FadeTo, FadeV; public bool Bars; float barsK;
        Text titleBig, titleSmall;

        public static Hud Make(Transform parent)
        {
            var go = new GameObject("Liides"); go.transform.SetParent(parent, false);
            var h = go.AddComponent<Hud>(); I = h; h.Build(); return h;
        }

        void Build()
        {
            if (FindAnyObjectByType<EventSystem>() == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>(); }
            Canvas = gameObject.AddComponent<Canvas>(); Canvas.renderMode = RenderMode.ScreenSpaceOverlay; Canvas.sortingOrder = 10;
            var cs = gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1080, 1920); cs.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)transform;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            round = RoundSprite(64, 24); circle = RoundSprite(128, 64);

            // filmiribad ja tumenemine
            barTop = Img(root, "riba", Color.black, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -0), new Vector2(0, 0)); barTop.raycastTarget = false;
            barBot = Img(root, "riba", Color.black, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, Vector2.zero); barBot.raycastTarget = false;
            sub = Txt(root, "", 52, TextAnchor.LowerCenter, Color.white); var sr = sub.rectTransform; sr.anchorMin = new Vector2(.06f, 0); sr.anchorMax = new Vector2(.94f, 0); sr.pivot = new Vector2(.5f, 0); sr.anchoredPosition = new Vector2(0, 330); sr.sizeDelta = new Vector2(0, 260);
            var sh = sub.gameObject.AddComponent<Outline>(); sh.effectColor = new Color(0, 0, 0, .85f); sh.effectDistance = new Vector2(3, -3);
            var sh2 = sub.gameObject.AddComponent<Shadow>(); sh2.effectColor = new Color(0, 0, 0, .6f); sh2.effectDistance = new Vector2(0, -6);

            // tiitrid
            var tg = new GameObject("tiiter", typeof(RectTransform)); tg.transform.SetParent(root, false); var tr = (RectTransform)tg.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            titleG = tg.AddComponent<CanvasGroup>(); titleG.alpha = 0; titleG.blocksRaycasts = false;
            titleBig = Txt(tr, "", 110, TextAnchor.MiddleCenter, Color.white); titleBig.fontStyle = FontStyle.Bold; Full(titleBig.rectTransform, new Vector2(0, 60)); titleBig.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .6f);
            titleSmall = Txt(tr, "", 50, TextAnchor.MiddleCenter, new Color(1, .95f, .8f)); Full(titleSmall.rectTransform, new Vector2(0, -60)); titleSmall.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .6f);
            fade = Img(root, "tume", Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); fade.raycastTarget = false; fade.color = new Color(0, 0, 0, 0);

            // ülariba
            title = Txt(root, "KLOTSISAAR · UNITY PROOV", 34, TextAnchor.UpperLeft, new Color(1, 1, 1, .92f)); var ttr = title.rectTransform; ttr.anchorMin = new Vector2(0, 1); ttr.anchorMax = new Vector2(1, 1); ttr.pivot = new Vector2(0, 1); ttr.anchoredPosition = new Vector2(36, -60); ttr.sizeDelta = new Vector2(-72, 60);
            title.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .55f);
            fps = Txt(root, "", 26, TextAnchor.UpperLeft, new Color(1, 1, 1, .8f)); var fr = fps.rectTransform; fr.anchorMin = new Vector2(0, 1); fr.anchorMax = new Vector2(1, 1); fr.pivot = new Vector2(0, 1); fr.anchoredPosition = new Vector2(36, -104); fr.sizeDelta = new Vector2(-72, 50); // pealkirja alla (telefonis olid üksteise peal)
            fps.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .55f);
            hint = Txt(root, "", 36, TextAnchor.UpperCenter, new Color(1, 1, .85f)); var hr = hint.rectTransform; hr.anchorMin = new Vector2(0, 1); hr.anchorMax = new Vector2(1, 1); hr.pivot = new Vector2(.5f, 1); hr.anchoredPosition = new Vector2(0, -130); hr.sizeDelta = new Vector2(-340, 120); hint.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .6f);

            // vead ekraanile (telefonis logi ei näe): viimased 4 viga/erandit
            err = Txt(root, "", 24, TextAnchor.UpperLeft, new Color(1, .55f, .5f)); var er = err.rectTransform; er.anchorMin = new Vector2(0, 1); er.anchorMax = new Vector2(1, 1); er.pivot = new Vector2(0, 1); er.anchoredPosition = new Vector2(36, -270); er.sizeDelta = new Vector2(-72, 400); err.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .8f);
            Application.logMessageReceived += (msg, st, type) =>
            {
                if (type == LogType.Log || type == LogType.Warning) return;
                var line = type + ": " + msg; if (line.Length > 170) line = line.Substring(0, 170);
                if (errs.Count > 0 && errs[errs.Count - 1] == line) return;
                errs.Add(line); if (errs.Count > 4) errs.RemoveAt(0);
                if (err != null) err.text = string.Join("\n", errs);
            };

            Menu = Panel("menüü"); Moves = Panel("liigutused"); Play = Panel("mäng"); FilmBar = Panel("film");
            var jg = new GameObject("juhtkang", typeof(RectTransform), typeof(Image)); jg.transform.SetParent(Play, false);
            var jr = (RectTransform)jg.transform; jr.anchorMin = jr.anchorMax = new Vector2(0, 0); jr.pivot = new Vector2(.5f, .5f); jr.anchoredPosition = new Vector2(220, 420); jr.sizeDelta = new Vector2(300, 300);
            var ji = jg.GetComponent<Image>(); ji.sprite = circle; ji.color = new Color(1, 1, 1, .22f);
            var knob = new GameObject("nupp", typeof(RectTransform), typeof(Image)); knob.transform.SetParent(jr, false); var kr = (RectTransform)knob.transform; kr.sizeDelta = new Vector2(130, 130); var kim = knob.GetComponent<Image>(); kim.sprite = circle; kim.color = new Color(1, 1, 1, .75f); kim.raycastTarget = false;
            Joy = jg.AddComponent<Joy>(); Joy.Knob = kr;
        }

        RectTransform Panel(string n)
        {
            var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(root, false);
            var r = (RectTransform)g.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; g.SetActive(false); return r;
        }
        static void Full(RectTransform r, Vector2 off) { r.anchorMin = new Vector2(0, .5f); r.anchorMax = new Vector2(1, .5f); r.sizeDelta = new Vector2(-80, 200); r.anchoredPosition = off; }
        Image Img(Transform p, string n, Color c, Vector2 a0, Vector2 a1, Vector2 o0, Vector2 o1)
        {
            var g = new GameObject(n, typeof(RectTransform), typeof(Image)); g.transform.SetParent(p, false); var r = (RectTransform)g.transform; r.anchorMin = a0; r.anchorMax = a1; r.offsetMin = o0; r.offsetMax = o1;
            var i = g.GetComponent<Image>(); i.color = c; return i;
        }
        public Text Txt(Transform p, string s, int size, TextAnchor a, Color c)
        {
            var g = new GameObject("tekst", typeof(RectTransform), typeof(Text)); g.transform.SetParent(p, false);
            var t = g.GetComponent<Text>(); t.font = font; t.fontSize = size; t.alignment = a; t.color = c; t.text = s; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.05f;
            return t;
        }
        /// nupp: ankur (0..1), asukoht ja mõõt pikslites (1080×1920 skaalas)
        public Button Btn(RectTransform p, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color col, Action click, int fs = 38)
        {
            var g = new GameObject("nupp_" + label, typeof(RectTransform), typeof(Image), typeof(Button)); g.transform.SetParent(p, false);
            var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = pos; r.sizeDelta = size;
            var im = g.GetComponent<Image>(); im.sprite = round; im.type = Image.Type.Sliced; im.color = col;
            var b = g.GetComponent<Button>(); var cb = b.colors; cb.pressedColor = new Color(.8f, .8f, .8f); cb.highlightedColor = Color.white; b.colors = cb;
            b.onClick.AddListener(() => { if (Sfx.I != null) Sfx.I.Play("tip", .4f); click(); });
            var t = Txt(r, label, fs, TextAnchor.MiddleCenter, new Color(.12f, .1f, .08f)); t.fontStyle = FontStyle.Bold; var tr = t.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(10, 4); tr.offsetMax = new Vector2(-10, -4);
            var sh = g.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .35f); sh.effectDistance = new Vector2(0, -6);
            return b;
        }
        public void Clear(RectTransform p) { for (int i = p.childCount - 1; i >= 0; i--) { var c = p.GetChild(i); if (c.GetComponent<Joy>() == null) Destroy(c.gameObject); } }
        public void Show(params RectTransform[] on) { foreach (var r in new[] { Menu, Moves, Play, FilmBar }) r.gameObject.SetActive(Array.IndexOf(on, r) >= 0); }

        Sprite RoundSprite(int s, int rad)
        {
            var c = new Cv(s, s, new Color(1, 1, 1, 0));
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad - x - .5f, x + .5f - (s - rad))), dy = Mathf.Max(0, Mathf.Max(rad - y - .5f, y + .5f - (s - rad)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy); c.Set(x, y, new Color(1, 1, 1, Mathf.Clamp01(rad - d + .5f)));
                }
            var t = c.Tex(false, false); t.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(rad, rad, rad, rad));
        }

        public void Sub(string s) { sub.text = s ?? ""; }
        public string SubTekst { get { return sub.text; } }
        /// jutu riba: 0 vana koht (liivakastid), 1 stseenis all keskel (nupud peidus), 2 kõndides juhtkangi ja nuppude vahel
        public void SubKoht(int k) { var r = sub.rectTransform; r.anchorMin = new Vector2(k == 2 ? .22f : .06f, 0); r.anchorMax = new Vector2(k == 2 ? .69f : .94f, 0); r.anchoredPosition = new Vector2(0, k == 1 ? 70 : k == 2 ? 60 : 330); hint.rectTransform.anchoredPosition = new Vector2(0, k == 0 ? -130 : -262); }
        public void FlashValge() { StartCoroutine(Valge()); }
        System.Collections.IEnumerator Valge() { var g = new GameObject("välk", typeof(RectTransform), typeof(Image)); g.transform.SetParent(Play, false); var r = (RectTransform)g.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; var i = g.GetComponent<Image>(); i.raycastTarget = false; float t = 0; while (t < .35f) { t += Time.unscaledDeltaTime; i.color = new Color(1, 1, 1, .85f * (1 - t / .35f)); yield return null; } Destroy(g); }
        public void Hint(string s) { hint.text = s ?? ""; }
        public void Title(string big, string small, float alpha) { titleBig.text = big; titleSmall.text = small; titleG.alpha = alpha; }
        public void SetTitleText(string s) { title.text = s; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            fpsT += dt; fpsN++; if (fpsT > .5f) { fpsV = fpsN / fpsT; fpsT = 0; fpsN = 0; fps.text = Mathf.RoundToInt(fpsV) + " FPS · " + (Look.I != null ? new[] { "MADAL", "KESK", "KÕRGE" }[Look.I.Quality] : "") + " · " + SystemInfo.graphicsDeviceType; }
            barsK = Mathf.MoveTowards(barsK, Bars ? 1 : 0, dt * 2);
            float bh = barsK * (Screen.width > Screen.height ? 120 : 230);
            barTop.rectTransform.offsetMin = new Vector2(0, -bh); barTop.rectTransform.offsetMax = Vector2.zero;
            barBot.rectTransform.offsetMin = Vector2.zero; barBot.rectTransform.offsetMax = new Vector2(0, bh);
            FadeV = Mathf.MoveTowards(FadeV, FadeTo, Time.deltaTime * 1.8f); fade.color = new Color(0, 0, 0, FadeV);
            title.enabled = fps.enabled = !Bars;
            sub.rectTransform.anchoredPosition = new Vector2(0, Bars ? (Screen.width > Screen.height ? 30 : 250) : 330);
        }
    }

    /// juhtkang: lohista → suund (−1..1)
    public class Joy : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Knob; public Vector2 Value; RectTransform rt;
        void Awake() { rt = (RectTransform)transform; }
        public void OnPointerDown(PointerEventData e) { OnDrag(e); }
        public void OnDrag(PointerEventData e)
        {
            Vector2 lp; RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out lp);
            float r = rt.sizeDelta.x * .5f; Value = Vector2.ClampMagnitude(lp / r, 1); Knob.anchoredPosition = Value * r;
        }
        public void OnPointerUp(PointerEventData e) { Value = Vector2.zero; Knob.anchoredPosition = Vector2.zero; }
    }
}
