// Õppelehe ehitusklotsid (uGUI koodist): ümarad kastid, tekst, emoji/pildid, nupud, Klotsu väike pea, hääl.
// Kujundus O-208 / hittmängu kujundusstandard: B „Muinasjuturaamat“ = pärgamendileht puitraamiga, maailm hägus taga;
// C „Lava“ = maailm terav, valge mull, ümarad kivinupud. Lapse vaates SUURED TRÜKITÄHED.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Klotsi.Oppe
{
    public static class OppeUi
    {
        // värvid kujundusstandardi paletist (ptk 2); punast ega rohelist vastuse hindamiseks ei kasutata
        public static readonly Color Parg = Hex("f8eedb"), PargTume = Hex("e6d2ad");
        public static readonly Color Puit = Hex("8a5a33"), PuitTume = Hex("6e4a31"), PuitSygav = Hex("4a2f1c");
        public static readonly Color Tint = Hex("4a2c17"), Kuld = Hex("ffc94d"), KuldTume = Hex("d9951e"), KuldHele = Hex("ffe9a8");
        public static readonly Color Muru = Hex("5fae3c"), Mets = Hex("2f5e36"), Pilv = Hex("f7f1e8"), Hall = Hex("d9d2c5");
        public static readonly Color Kivi = Hex("fbf8f2"), KiviServ = Hex("cfc8bc"), KiviAlus = Hex("a39b8e");
        static Font font, symbol; static Sprite round, circle, fade, fadeRing; static Texture2D vignett;
        static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

        /// ümar paks kiri (Fredoka SemiBold, OFL) lapse vaates; puudub → Unity vaikekiri
        public static Font Font { get { if (font == null) { font = Resources.Load<Font>("Oppe/Fredoka-SemiBold"); if (font == null) font = Symbol; } return font; } }
        /// märgid, mida Fredokas pole (←)
        public static Font Symbol { get { if (symbol == null) symbol = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return symbol; } }
        public static bool Ymar { get { return Font != Symbol; } }
        public static Sprite Round { get { if (round == null) round = MakeRound(64, 22, false); return round; } }
        public static Sprite Circle { get { if (circle == null) circle = MakeRound(128, 64, false); return circle; } }
        /// valge kuma ülalt alla (nupu pinna läige)
        public static Sprite Fade { get { if (fade == null) fade = MakeRound(64, 22, true); return fade; } }
        public static Sprite FadeRing { get { if (fadeRing == null) fadeRing = MakeRound(128, 64, true); return fadeRing; } }

        static Sprite MakeRound(int n, int r, bool grad)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, r, n - r), cy = Mathf.Clamp(y + .5f, r, n - r);
                    float d = Mathf.Sqrt((x + .5f - cx) * (x + .5f - cx) + (y + .5f - cy) * (y + .5f - cy));
                    float a = Mathf.Clamp01(r - d + .5f);
                    if (grad) a *= Mathf.Clamp01((y / (float)n - .25f) / .7f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            t.SetPixels32(px); t.Apply();
            var sp = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            sp.name = (grad ? "fade" : "round") + n; return sp;
        }
        /// pärgamendi servade tumenemine (läbipaistev keskel)
        public static Texture2D Vignett
        {
            get
            {
                if (vignett != null) return vignett;
                int n = 64; vignett = new Texture2D(n, n, TextureFormat.RGBA32, false); vignett.wrapMode = TextureWrapMode.Clamp;
                var px = new Color32[n * n]; var c = PargTume;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1;
                        float d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * .55f + Mathf.Sqrt(dx * dx + dy * dy) * .45f;
                        px[y * n + x] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(255 * .85f * Mathf.Clamp01((d - .55f) / .45f)));
                    }
                vignett.SetPixels32(px); vignett.Apply(); return vignett;
            }
        }

        public static RectTransform Rt(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
        /// ankrud 0..1 ja nihked pikslites (viide 1080×1920)
        public static RectTransform Place(RectTransform r, float ax0, float ay0, float ax1, float ay1, float l = 0, float b = 0, float rr = 0, float t = 0)
        {
            r.anchorMin = new Vector2(ax0, ay0); r.anchorMax = new Vector2(ax1, ay1); r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t);
            return r;
        }
        public static RectTransform At(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }
        public static Image Box(Transform parent, string name, Color c, bool roundCorners = true)
        {
            var r = Rt(parent, name); var i = r.gameObject.AddComponent<Image>(); i.color = c;
            if (roundCorners) { i.sprite = Round; i.type = Image.Type.Sliced; }
            return i;
        }
        public static Image Ring(Transform parent, string name, Color c)
        {
            var i = Box(parent, name, c, false); i.sprite = Circle; return i;
        }
        public static Text Txt(Transform parent, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool bold = true)
        {
            var r = Rt(parent, "tekst"); var t = r.gameObject.AddComponent<Text>();
            t.font = Font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.fontStyle = bold && !Ymar ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(30, (int)(size * .55f)); t.resizeTextMaxSize = size; t.lineSpacing = .92f;
            return t;
        }
        public static Texture2D Tex(string path)
        {
            Texture2D t; if (tex.TryGetValue(path, out t)) return t;
            t = Resources.Load<Texture2D>(path); if (t != null) t.wrapMode = TextureWrapMode.Clamp; tex[path] = t; return t;
        }
        public static Texture2D Emoji(string e) { return Tex("Oppe/Emoji/" + Tekst.EmojiNimi(e)); }
        public static Texture2D Pilt(string k) { return string.IsNullOrEmpty(k) ? null : Tex("Oppe/Pildid/" + k); }

        public static RawImage Raw(Transform parent, Texture t, Vector2 size)
        {
            var r = Rt(parent, "pilt"); var i = r.gameObject.AddComponent<RawImage>(); i.texture = t; i.raycastTarget = false;
            r.sizeDelta = size; return i;
        }
        /// pilt kasti sisse, proportsioone säilitades
        public static RawImage Fit(RectTransform box, Texture t, float maxW, float maxH)
        {
            var i = Raw(box, t, Vector2.one); var rt = i.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            float s = Mathf.Min(maxW / Mathf.Max(1, t.width), maxH / Mathf.Max(1, t.height));
            rt.sizeDelta = new Vector2(t.width * s, t.height * s); return i;
        }

        /// emoji rida (puuduv pilt → tekst), keskel, mahub laiusse w
        public static RectTransform EmojiRida(Transform parent, IList<string> emo, float size, float w)
        {
            var row = Rt(parent, "emojid"); int n = emo.Count; if (n == 0) return row;
            int perRow = Mathf.Max(1, Mathf.Min(n, Mathf.FloorToInt(w / (size * 1.08f))));
            int rows = (n + perRow - 1) / perRow; float s = size;
            row.sizeDelta = new Vector2(w, rows * s * 1.08f);
            for (int i = 0; i < n; i++)
            {
                int ry = i / perRow, rx = i % perRow, inRow = Mathf.Min(perRow, n - ry * perRow);
                var pos = new Vector2((rx - (inRow - 1) * .5f) * s * 1.08f, ((rows - 1) * .5f - ry) * s * 1.08f);
                var t = Emoji(emo[i]);
                if (t != null) { var im = Raw(row, t, new Vector2(s, s)); im.rectTransform.anchoredPosition = pos; }
                else { var tx = Txt(row, emo[i], (int)(s * .8f), Tint); At(tx.rectTransform, new Vector2(.5f, .5f), pos, new Vector2(s, s)); }
            }
            return row;
        }

        public static Button Btn(Transform parent, string name, Color c, Action onClick, bool circleShape = false)
        {
            var i = circleShape ? Ring(parent, name, c) : Box(parent, name, c);
            var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i;
            var cb = b.colors; cb.pressedColor = new Color(.85f, .85f, .85f); cb.disabledColor = new Color(.8f, .8f, .8f, .7f); b.colors = cb;
            b.onClick.AddListener(() => { if (onClick != null) onClick(); });
            return b;
        }

        /// „füüsiline“ nupp (kujundusstandard: paksus all, vajub puudutusel 4 px): alus + serv + pind + läige
        public static Plaat TeePlaat(Transform parent, string name, Color pind, Color serv, Color alus, float depth, bool ring, Action onClick)
        {
            var p = new Plaat { Depth = depth };
            p.Root = Rt(parent, name);
            var hit = p.Root.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);
            var sp = ring ? Circle : Round; float bw = Mathf.Clamp(depth * .45f, 3, 7);
            p.Alus = Box(p.Root, "alus", alus); p.Alus.sprite = sp; if (ring) p.Alus.type = Image.Type.Simple; Place(p.Alus.rectTransform, 0, 0, 1, 1, 0, 0, 0, depth);
            p.Kuma = Box(p.Root, "kuma", new Color(Kuld.r, Kuld.g, Kuld.b, 0)); p.Kuma.sprite = sp; if (ring) p.Kuma.type = Image.Type.Simple; Place(p.Kuma.rectTransform, 0, 0, 1, 1, -16, -16, -16, -16); p.Kuma.transform.SetAsFirstSibling();
            p.Pind = Rt(p.Root, "pind"); Place(p.Pind, 0, 0, 1, 1, 0, depth, 0, 0);
            p.Serv = Box(p.Pind, "serv", serv); p.Serv.sprite = sp; if (ring) p.Serv.type = Image.Type.Simple; Place(p.Serv.rectTransform, 0, 0, 1, 1);
            p.Taide = Box(p.Serv.transform, "täide", pind); p.Taide.sprite = sp; if (ring) p.Taide.type = Image.Type.Simple; Place(p.Taide.rectTransform, 0, 0, 1, 1, bw, bw, bw, bw);
            p.Laige = Box(p.Taide.transform, "läige", new Color(1, 1, 1, .62f)); p.Laige.sprite = ring ? FadeRing : Fade; if (ring) p.Laige.type = Image.Type.Simple; Place(p.Laige.rectTransform, 0, 0, 1, 1, 2, 2, 2, 2);
            p.Sisu = Rt(p.Taide.transform, "sisu"); Place(p.Sisu, 0, 0, 1, 1);
            p.Grupp = p.Pind.gameObject.AddComponent<CanvasGroup>();
            p.B = p.Root.gameObject.AddComponent<Button>(); p.B.targetGraphic = hit; p.B.transition = Selectable.Transition.None;
            p.B.onClick.AddListener(() => { if (onClick != null) onClick(); });
            p.Root.gameObject.AddComponent<Vajuv>().P = p;
            return p;
        }
        /// lehe-, nupu- ja päisekiri: suur, ümar; vari heledal taustal ei ole vaja, maailma peal on (C)
        public static Text Varjuga(Text t, Color vari, float d = 3)
        {
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = vari; o.effectDistance = new Vector2(d, -d);
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .35f); sh.effectDistance = new Vector2(0, -d * 1.6f);
            return t;
        }
        /// katkendjoon (küsimuse all, nagu raamatus)
        public static void Kriips(RectTransform parent, float y, float x0, float x1, Color c)
        {
            for (float x = x0; x + 12 <= x1; x += 22)
            {
                var d = Box(parent, "kriips", c, false); var r = d.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, .5f); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(12, 4);
            }
        }
        /// väike kuldne romb (nimesildi kaunistus)
        public static Image Romb(RectTransform parent, Vector2 anchor, Vector2 pos, float s, Color c)
        {
            var i = Box(parent, "romb", c, false); At(i.rectTransform, anchor, pos, new Vector2(s, s)); i.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); return i;
        }
        /// nool vasakule (puidust tagasi-nupp)
        public static void Nool(RectTransform parent, float s, Color c)
        {
            var t = Txt(parent, "←", (int)(s * .62f), c); t.font = Symbol; t.fontStyle = FontStyle.Bold; Place(t.rectTransform, 0, 0, 1, 1, 0, s * .06f, 0, 0);
        }

        /// emojid ruudustikus, mis mahub kasti w×h (suurim võimalik emoji, read keskel); kasti keskel
        public static RectTransform EmojiMahu(Transform parent, IList<string> emo, float w, float h, float maxS = 200)
        {
            int n = Mathf.Max(1, emo.Count); float best = 0; int bestPer = n;
            for (int per = 1; per <= n; per++)
            {
                int rows = (n + per - 1) / per; float sz = Mathf.Min(w / per, h / rows) / 1.08f;
                if (sz > best) { best = sz; bestPer = per; }
            }
            var r = EmojiRida(parent, emo, Mathf.Min(best, maxS), bestPer * Mathf.Min(best, maxS) * 1.08f + 1);
            r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = Vector2.zero;
            return r;
        }

        /// sisu (tekst/emoji/pilt) kasti w×h: AinultEmoji → emojid ruudustikus, muidu emojid üleval ja tekst all; lühike tekst (number, täht) suurelt
        public static void Sisu(RectTransform box, string tekst, string pilt, float w, float h, int fontSize, Color c, float maxEmoji = 200)
        {
            var p = Pilt(pilt);
            if (p != null) { Fit(box, p, w, h); return; }
            var tyk = Tekst.Tykid(tekst); var emo = new List<string>();
            foreach (var t in tyk) if (t.Emoji && Emoji(t.S) != null) emo.Add(t.S);
            var s = Tekst.Suur(Tekst.IlmaEmojitaVoiTekst(tekst, Emoji));
            if (emo.Count > 0 && s.Length == 0) { EmojiMahu(box, emo, w, h, maxEmoji); return; }
            int fs = s.Length <= 4 ? (int)Mathf.Min(h * .7f, 240) : fontSize;
            if (emo.Count > 0)
            {
                float eh = h * (maxEmoji > 250 ? .62f : .5f);
                var er = Rt(box, "emojid_ala"); er.anchorMin = new Vector2(0, 1); er.anchorMax = new Vector2(1, 1); er.pivot = new Vector2(.5f, 1); er.offsetMin = new Vector2(0, -eh); er.offsetMax = Vector2.zero;
                EmojiMahu(er, emo, w, eh, Mathf.Max(130, maxEmoji * .75f));
                var t = Txt(box, s, (int)Mathf.Min(fs, h * .4f), c); Place(t.rectTransform, 0, 0, 1, 1, 8, 4, 8, eh + 4);
                return;
            }
            var tx = Txt(box, s, fs, c); Place(tx.rectTransform, 0, 0, 1, 1, 8, 4, 8, 4);
        }

        /// Klotsu väike pea (originaalne puuklots: silmad, naeratus) – B-lehe nurgas; suurem C-laval
        public static RectTransform Klotsu(Transform parent, float size)
        {
            var r = Rt(parent, "Klotsu"); r.sizeDelta = new Vector2(size, size * 1.1f);
            var head = Box(r, "pea", new Color(.82f, .58f, .34f)); Place(head.rectTransform, .05f, .12f, .95f, 1f);
            var rim = Box(head.transform, "triip", new Color(.72f, .48f, .27f)); Place(rim.rectTransform, 0, .82f, 1, 1);
            foreach (var x in new[] { .32f, .68f })
            {
                var e = Ring(head.transform, "silm", new Color(.12f, .09f, .07f)); At(e.rectTransform, new Vector2(x, .56f), Vector2.zero, new Vector2(size * .13f, size * .17f));
                var g = Ring(e.transform, "läige", Color.white); At(g.rectTransform, new Vector2(.65f, .7f), Vector2.zero, new Vector2(size * .045f, size * .045f));
            }
            var m = Box(head.transform, "suu", new Color(.4f, .18f, .1f)); At(m.rectTransform, new Vector2(.5f, .27f), Vector2.zero, new Vector2(size * .34f, size * .08f));
            foreach (var x in new[] { .2f, .8f }) { var c = Ring(head.transform, "põsk", new Color(.95f, .5f, .45f, .55f)); At(c.rectTransform, new Vector2(x, .34f), Vector2.zero, new Vector2(size * .14f, size * .09f)); }
            var body = Box(r, "keha", new Color(.24f, .55f, .8f)); Place(body.rectTransform, .22f, 0, .78f, .16f);
            body.transform.SetAsFirstSibling();
            return r;
        }
    }

    public class Plaat
    {
        public RectTransform Root, Pind, Sisu; public Image Alus, Serv, Taide, Laige, Kuma; public CanvasGroup Grupp; public Button B; public float Depth;
        public bool Vajutatud;
        public void Vaju(bool all)
        {
            if (Pind == null) return; Vajutatud = all;
            float d = all ? Depth * .8f : 0; OppeUi.Place(Pind, 0, 0, 1, 1, 0, Depth - d, 0, d);
        }
    }

    /// puudutus: nupp vajub kohe (≤ 100 ms), lahti lastes tõuseb
    public class Vajuv : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public Plaat P;
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { if (P != null && P.B.interactable) P.Vaju(true); }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { if (P != null) P.Vaju(false); }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { if (P != null && P.Vajutatud) P.Vaju(false); }
    }

    /// hääled: Resources/Oppe/Heli (Otti PRO-kloon, tools/unity/oppe_eksport.py --haaled); puuduv klipp → aeg teksti pikkuse järgi
    public class OppeHeli
    {
        readonly Dictionary<string, string> idx = new Dictionary<string, string>();
        readonly AudioSource src; public bool Vaikne; public float Kiirus = 1;
        public OppeHeli(GameObject host)
        {
            src = host.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0;
            var ta = Resources.Load<TextAsset>("Oppe/Heli/index");
            if (ta != null) foreach (var l in ta.text.Split('\n')) { var p = l.Split('\t'); if (p.Length == 2) idx[p[1].Trim()] = p[0]; }
        }
        public bool Olemas(string t) { return t != null && idx.ContainsKey(t.Trim()); }
        public void Stop() { src.Stop(); }
        /// räägib osad järjest; tagastab korutiini
        public IEnumerator Ytle(IList<string> osad)
        {
            if (osad == null) yield break;
            foreach (var o in osad)
            {
                if (string.IsNullOrEmpty(o)) continue;
                string id; AudioClip c = null;
                if (!Vaikne && idx.TryGetValue(o.Trim(), out id)) c = Resources.Load<AudioClip>("Oppe/Heli/" + id);
                float len;
                if (c != null) { src.clip = c; src.Play(); len = c.length; }
                else len = Vaikne ? .05f : Mathf.Clamp(o.Length * .06f, .4f, 4f);
                float t = 0; while (t < len / Kiirus) { t += Time.unscaledDeltaTime; yield return null; }
                if (!Vaikne) { t = 0; while (t < .3f / Kiirus) { t += Time.unscaledDeltaTime; yield return null; } }
            }
        }
        public IEnumerator Ytle(string s) { return Ytle(new[] { s }); }
    }
}
