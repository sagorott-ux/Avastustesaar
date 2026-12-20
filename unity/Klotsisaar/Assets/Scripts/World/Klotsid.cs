// Kodusaar 2 klotsidest, etapp 2 (O-259): klotsikomplekt. Saar pannakse kokku ainult nendest osadest.
// Ühised reeglid: ruudustik 2 m (osa algab ja lõpeb ruudu serval), korrus 3 m, ühendusäär tasa naaberosaga (0 cm), lahtisi latte/palke/ujuvaid tükke pole.
// Kõik osad ühes tekstuuriatlases (KAtlas, 8 × 8 ruutu, 1 ruut = 2 m pinda) → 1 materjal; vesi ja laternaklaas eraldi. Telefonis = vähe joonistuskutseid.
// Iga osa: nähtav võrk (atlas), põrkekeha (seinad, rinnatised, majad), kõnnipind (kiht KOND: tasane / trepil astmeninade kald) + ühendusääred (Ots).
// Pildid: robot -kseq klotsid → klotsid/<osa>_1..3.jpg + osad.json (kolmnurgad, ühendusäärte kõrgusviga), kontaktleht tools/unity/kontaktleht.py.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    /// atlase ruudud (1 ruut = 2 × 2 m pinda)
    public enum KC
    {
        Tanav, Plats, Aste, AsteKylg, Muur, Kate, Kalju, Kalju2,
        Krohv0, Krohv1, Krohv2, Krohv3, Krohv4, Krohv5, Krohv6, Krohv7,
        Katus0, Katus1, Katus2, Katus3, Katus4, Katus5, Puit, PuitTume,
        Muru, MuruLill, Liiv, Rada, Uks, Aken, Metall, Aar,
        Leht, LehtRoosa, LehtTume, Poosas, PoosasRoosa, Koor, Lill, LillKollane,
        Kai, Kalju3, Vaht, Must,
        // O-264 Sadamalinn: lubjatud kivisein, sõrestik, kiltkivikatus (sambla laikudega), kella sihverplaat, triibuline varikatus
        Kivisein, Sorestik, Kiltkivi, Kell, Triip,
        // O-265 Klotsu küla: türkiissinine katus, seenekübar (punane valgete täppidega), kuldne krundiäär, mänguklotsid
        KatusTurk, Seen, Kuld, KlotsPun, KlotsSin, KlotsRoh, KlotsKol,
        MuruSoe, MuruTume, // O-265 v3 kirju muru
        Limus, LimusSin, Karv, // O-267 järve-elukad: sile roheline, sile sinine, pruun karv
        Pilv, Oled, // O-267 taevasaared: pehme pilv, õlgkatus
        KatusValge, LaudValge, LehtKevad, // 30.11 Kuressaare: valge kivikatus ja valge laudis, värv tuleb tipuvärvist (ortofoto) – atlas 8 → 9 ruutu reas
    }

    public static class KAtlas
    {
        public const int N = 9, C = 128, P = 8, IN = C - 2 * P;
        static Texture2D tex; static Material mat, glow, matvc;
        public static Texture2D Tex { get { if (tex == null) Build(); return tex; } }
        public static Material Mat { get { if (mat == null) { mat = Mats.Lit(Tex, Color.white, .08f); mat.name = "klotsiatlas"; } return mat; } }
        /// O-266: sama atlas + tipuvärv (Resources/K/AtlasVC.shader); kui varjutajat pole, tavaline atlas
        static Material matfade;
        /// 26.11 hajuva servaga (teed/rajad): AtlasVCFade, sama atlas ja maapinna tekstuurid
        public static Material MatFade { get { if (matfade == null) { var sh = Resources.Load<Shader>("K/AtlasVCFade"); if (sh == null || !sh.isSupported) return MatVC; matfade = new Material(sh) { name = "klotsiatlas_fade", renderQueue = 2950 }; matfade.SetTexture("_BaseMap", Tex); var gr = Ground; if (gr != null) { matfade.SetTexture("_Ground", gr); matfade.SetFloat("_HasGround", 1); } } return matfade; } }
        public static Material MatVC { get { if (matvc == null) { var sh = Resources.Load<Shader>("K/AtlasVC"); if (sh == null || !sh.isSupported) return Mat; matvc = new Material(sh) { name = "klotsiatlas_vc" }; matvc.SetTexture("_BaseMap", Tex); var gr = Ground; if (gr != null) { matvc.SetTexture("_Ground", gr); matvc.SetFloat("_HasGround", 1); } } return matvc; } }
        public static Material Glow { get { if (glow == null) { glow = Mats.Emit(Texture2D.whiteTexture, new Color(1, .86f, .55f), new Color(2.2f, 1.6f, .7f)); glow.name = "laternaklaas"; } return glow; } }
        public static Rect Cell(KC c) { int i = (int)c, x = i % N, y = i / N; return new Rect((x * C + P) / (float)(N * C), (y * C + P) / (float)(N * C), IN / (float)(N * C), IN / (float)(N * C)); }
        public static readonly Color[] WALL = { U.Hex("#f4e3c3"), U.Hex("#f6c9a8"), U.Hex("#fbe7a1"), U.Hex("#d9ecf2"), U.Hex("#f3d0dd"), U.Hex("#d8ead0"), U.Hex("#ffffff"), U.Hex("#e8cfa8") };
        public static readonly Color[] ROOF = { U.Hex("#c4513a"), U.Hex("#2f7fb8"), U.Hex("#3e9a6b"), U.Hex("#7a4f9e"), U.Hex("#d98b2b"), U.Hex("#5b6470") };

        // ---------- kordumatud mürad (ruudu sees tsükliline → servas pole joont) ----------
        static float H(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 974634389); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f; }
        static float VN(float u, float v, int f, int s)
        {
            float x = u * f, y = v * f; int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int a0 = ((x0 % f) + f) % f, a1 = (a0 + 1) % f, b0 = ((y0 % f) + f) % f, b1 = (b0 + 1) % f;
            return Mathf.Lerp(Mathf.Lerp(H(a0, b0, s), H(a1, b0, s), fx), Mathf.Lerp(H(a0, b1, s), H(a1, b1, s), fx), fy);
        }
        static float Fbm(float u, float v, int f, int s, int oct = 4) { float r = 0, a = .5f, t = 0; for (int o = 0; o < oct; o++) { r += VN(u, v, f << o, s + o * 31) * a; t += a; a *= .5f; } return r / t; }
        /// Voronoi tsükliliselt (kivisillutis): d1, d2, raku id
        static void Vor(float u, float v, int f, int s, out float d1, out float d2, out float id)
        {
            float x = u * f, y = v * f; int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y); d1 = d2 = 9; id = 0;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                {
                    int gx = cx + i, gy = cy + j, wx = ((gx % f) + f) % f, wy = ((gy % f) + f) % f;
                    float px = gx + .15f + H(wx, wy, s) * .7f, py = gy + .15f + H(wx, wy, s + 7) * .7f; float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                    if (d < d1) { d2 = d1; d1 = d; id = H(wx, wy, s + 13); } else if (d < d2) d2 = d;
                }
        }
        static Color Mul(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1); }
        static Color Cobble(float u, float v, Color a, Color b, int f, int s)
        {
            float d1, d2, id; Vor(u, v, f, s, out d1, out d2, out id); float edge = d2 - d1; var c = Color.Lerp(a, b, id) * (.88f + Fbm(u, v, 8, s + 3) * .24f);
            float m = Mathf.SmoothStep(.04f, .16f, edge); var mortar = Mul(a, .55f); var r = Color.Lerp(mortar, c, m); r.r *= 1 - d1 * .12f; r.g *= 1 - d1 * .12f; r.b *= 1 - d1 * .12f; r.a = 1; return r;
        }
        static Color Blocks(float u, float v, Color a, int rows, int perRow, int s, float mortarW = .035f)
        {
            float y = v * rows; int row = Mathf.FloorToInt(y); float fy = y - row; float x = u * perRow + (row % 2) * .5f; int col = Mathf.FloorToInt(x); float fx = x - col;
            int wc = ((col % perRow) + perRow) % perRow; float k = .86f + H(wc, row, s) * .22f; var c = Mul(a, k * (.92f + Fbm(u, v, 8, s) * .16f));
            float e = Mathf.Min(Mathf.Min(fx, 1 - fx) / perRow * rows, Mathf.Min(fy, 1 - fy)); if (e < mortarW) return Mul(a, .62f);
            if (e < mortarW * 2) c = Mul(c, .9f + (e - mortarW) / mortarW * .1f); return c;
        }
        /// mänguklots: ühtlane värv, servad heledamad/tumedamad (faas)
        static Color Bevel(float u, float v, Color a, int s) { float e = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)); var c = Mul(a, .96f + Fbm(u, v, 8, s) * .06f); if (e < .07f) c = Mul(a, v > .5f || u < .5f ? 1.12f : .78f); c.a = 1; return c; }
        static Color Rock(float u, float v, Color a, int s)
        {   // kalju: kihid + mõrad müraga, aga mitte tükkideks jagatud (O-258 „ilma pusle-jooneta“)
            float n = Fbm(u, v, 4, s, 5), st = Fbm(u * .25f, v, 4, s + 9, 3); float strata = Mathf.Sin((v * 6 + st * 1.6f) * Mathf.PI * 2) * .5f + .5f;
            var c = Mul(a, .86f + n * .2f + strata * .07f); float crack = Mathf.Abs(Fbm(u, v, 3, s + 21, 3) - .5f); if (crack < .012f) c = Mul(c, .9f); return c; // O-260: pehmem, heledam (Gemini: hele liivakivi, mitte muld)
        }
        static Color Leaves(float u, float v, Color a, int s)
        {
            float d1, d2, id; Vor(u, v, 6, s, out d1, out d2, out id); var c = Mul(a, .8f + id * .3f - d1 * .25f); float n = Fbm(u, v, 8, s + 5); return Mul(c, .9f + n * .2f);
        }
        static Color Paint(KC k, float u, float v)
        {
            int s = (int)k * 17 + 3;
            switch (k)
            {
                case KC.Tanav: return Cobble(u, v, U.Hex("#b8ad9c"), U.Hex("#d6cbb7"), 4, s);
                case KC.Plats: return Cobble(u, v, U.Hex("#cfc2a8"), U.Hex("#e6dcc6"), 5, s);
                case KC.Aste: return Mul(U.Hex("#d9d2c4"), .9f + Fbm(u, v, 8, s) * .2f);
                case KC.AsteKylg: return Blocks(u, v, U.Hex("#cfc6b6"), 4, 2, s);
                case KC.Muur: return Blocks(u, v, U.Hex("#c9bda6"), 4, 2, s, .045f);
                case KC.Kate: return Mul(U.Hex("#e3dccf"), .92f + Fbm(u, v, 8, s) * .14f);
                case KC.Kalju: return Rock(u, v, U.Hex("#c6b9a3"), s);
                case KC.Kalju2: return Rock(u, v, U.Hex("#a9a297"), s);
                case KC.Kalju3: return Rock(u, v, U.Hex("#d6c3a0"), s);
                case KC.KatusValge: { var a = U.Hex("#f4f1ec"); float y = v * 8; float fy = y - Mathf.Floor(y); float x = u * 8 + (Mathf.FloorToInt(y) % 2) * .5f; float fx = x - Mathf.Floor(x); float sh = .8f + fy * .28f - Mathf.Pow(Mathf.Abs(fx - .5f) * 2, 6) * .12f; return Mul(a, Mathf.Min(1, sh * (.95f + H(Mathf.FloorToInt(x) % 8, Mathf.FloorToInt(y), s) * .08f))); }
                case KC.LaudValge: { float x = v * 8; int b = Mathf.FloorToInt(x); float f = x - b; var c = Mul(U.Hex("#f6f3ee"), .9f + H(b % 8, 0, s) * .1f + Fbm(u * 4, v * .3f, 4, s + b) * .05f); return f < .07f ? Mul(c, .62f) : c; }
                case KC.Puit: { float x = u * 8; int b = Mathf.FloorToInt(x); float f = x - b; var c = Mul(U.Hex("#b07a4a"), .85f + H(b % 8, 0, s) * .25f + Fbm(u * .3f, v * 4, 4, s + b) * .1f); return f < .06f ? Mul(c, .6f) : c; }
                case KC.PuitTume: { float x = u * 8; int b = Mathf.FloorToInt(x); float f = x - b; var c = Mul(U.Hex("#6e4a2c"), .85f + H(b % 8, 0, s) * .25f + Fbm(u * .3f, v * 4, 4, s + b) * .1f); return f < .06f ? Mul(c, .6f) : c; }
                case KC.Muru: return Mul(U.Hex("#6cc04a"), .82f + Fbm(u, v, 8, s) * .3f);
                case KC.MuruLill: { var c = Mul(U.Hex("#6cc04a"), .82f + Fbm(u, v, 8, s) * .3f); float d1, d2, id; Vor(u, v, 8, s + 4, out d1, out d2, out id); if (d1 < .12f) return id < .33f ? U.Hex("#ff7eb6") : id < .66f ? U.Hex("#fff07a") : Color.white; return c; }
                case KC.Liiv: return Mul(U.Hex("#f2dfab"), .9f + Fbm(u, v, 8, s) * .18f);
                case KC.Rada: return Mul(U.Hex("#c9a77a"), .86f + Fbm(u, v, 8, s) * .25f);
                case KC.Uks: { var c = Mul(U.Hex("#7a4b2a"), .9f + Fbm(u * .3f, v * 3, 4, s) * .2f); if (u < .08f || u > .92f || v > .94f) c = U.Hex("#4b2e1a"); if (Mathf.Abs(u - .5f) < .02f) c = Mul(c, .7f); if ((u - .78f) * (u - .78f) + (v - .48f) * (v - .48f) < .002f) c = U.Hex("#e9c15a"); return c; }
                case KC.Aken: { if (u < .1f || u > .9f || v < .1f || v > .9f || Mathf.Abs(u - .5f) < .04f || Mathf.Abs(v - .55f) < .04f) return U.Hex("#f7f1e3"); return Color.Lerp(U.Hex("#5b8fb8"), U.Hex("#bfe3f5"), v * .7f + Fbm(u, v, 4, s) * .2f); }
                case KC.Metall: return Mul(U.Hex("#3b3f45"), .9f + Fbm(u, v, 8, s) * .2f);
                case KC.Aar: return Mul(U.Hex("#e8e2d6"), .9f + Fbm(u, v, 8, s) * .14f);
                case KC.Leht: return Leaves(u, v, U.Hex("#4fae3c"), s);
                case KC.LehtRoosa: return Leaves(u, v, U.Hex("#f59cc4"), s);
                case KC.LehtTume: return Leaves(u, v, U.Hex("#2f7d3a"), s);
                case KC.LehtKevad: return Leaves(u, v, U.Hex("#93c25a"), s); // 01.12 Kuressaare mai alguse lehestik
                case KC.Poosas: return Leaves(u, v, U.Hex("#5fbd45"), s);
                case KC.PoosasRoosa: return Leaves(u, v, U.Hex("#e86fa8"), s);
                case KC.Koor: { var c = Mul(U.Hex("#7b5a3c"), .8f + Fbm(u * 4, v * .5f, 4, s) * .35f); return c; }
                case KC.Lill: return Leaves(u, v, U.Hex("#ff6fa3"), s);
                case KC.LillKollane: return Leaves(u, v, U.Hex("#ffd84a"), s);
                case KC.Kai: return Blocks(u, v, U.Hex("#9d9486"), 3, 2, s, .05f);
                case KC.Vaht: return Color.Lerp(U.Hex("#d9f4f6"), Color.white, Fbm(u, v * .3f, 4, s));
                case KC.Must: return U.Hex("#2a2622");
                case KC.Kivisein: { float d1, d2, id; Vor(u, v, 5, s, out d1, out d2, out id); var c = Mul(U.Hex("#e9e1d0"), .84f + id * .16f + Fbm(u, v, 8, s + 2) * .08f); return d2 - d1 < .07f ? Mul(U.Hex("#b9ad98"), .9f) : c; }
                case KC.Sorestik:
                    {
                        var beam = Mul(U.Hex("#5b3c25"), .9f + Fbm(u * .5f, v * 3, 4, s) * .2f); float bu = u * 3; int pi = Mathf.FloorToInt(bu); float fu = bu - pi;
                        if (fu < .08f || v < .07f || v > .93f || Mathf.Abs(v - .5f) < .035f) return beam;
                        if (pi == 1 && Mathf.Abs(fu - v) < .06f) return beam;
                        return Mul(U.Hex("#f2e8d2"), .92f + Fbm(u, v, 8, s + 4) * .1f);
                    }
                case KC.Kiltkivi:
                    {
                        float y = v * 7; float fy = y - Mathf.Floor(y); float x = u * 6 + (Mathf.FloorToInt(y) % 2) * .5f; float fx = x - Mathf.Floor(x);
                        var c = Mul(U.Hex("#56636f"), (.8f + fy * .28f) * (.9f + H(Mathf.FloorToInt(x) % 6, Mathf.FloorToInt(y), s) * .18f)); if (fx < .05f) c = Mul(c, .75f);
                        float m = Fbm(u, v, 4, s + 8); if (m > .62f) c = Color.Lerp(c, U.Hex("#7d9a47"), Mathf.Clamp01((m - .62f) * 5)); c.a = 1; return c;
                    }
                case KC.Kell:
                    {
                        float dx = u - .5f, dy = v - .5f, r = Mathf.Sqrt(dx * dx + dy * dy); if (r > .47f) return U.Hex("#6e4a2c"); if (r > .42f) return U.Hex("#d9a441");
                        float an = Mathf.Atan2(dy, dx); float tick = Mathf.Abs(Mathf.Repeat(an / (Mathf.PI * 2) * 12 + .5f, 1f) - .5f); if (r > .34f && tick < .06f) return U.Hex("#3a2a1c");
                        float ah = Mathf.PI * .5f - Mathf.PI * 2 / 12 * 2, am = Mathf.PI * .5f - Mathf.PI * 2 * .75f;
                        float hx = Mathf.Cos(ah), hy = Mathf.Sin(ah), mx = Mathf.Cos(am), my = Mathf.Sin(am); float th = dx * hx + dy * hy, tm = dx * mx + dy * my;
                        if (th > 0 && th < .22f && Mathf.Abs(dx * hy - dy * hx) < .025f) return U.Hex("#2a2622"); if (tm > 0 && tm < .33f && Mathf.Abs(dx * my - dy * mx) < .018f) return U.Hex("#2a2622");
                        return U.Hex("#f6efdc");
                    }
                case KC.Triip: return Mul(Mathf.FloorToInt(u * 6) % 2 == 0 ? U.Hex("#d9483a") : U.Hex("#f2cf55"), .94f + Fbm(u, v, 8, s) * .1f);
                case KC.KatusTurk: { float y = v * 8; float fy = y - Mathf.Floor(y); float x = u * 8 + (Mathf.FloorToInt(y) % 2) * .5f; float fx = x - Mathf.Floor(x); float sh = .78f + fy * .3f - Mathf.Pow(Mathf.Abs(fx - .5f) * 2, 6) * .12f; return Mul(U.Hex("#45a9a7"), sh * (.94f + H(Mathf.FloorToInt(x) % 8, Mathf.FloorToInt(y), s) * .1f)); }
                case KC.Seen: { float d1, d2, id; Vor(u, v, 3, s, out d1, out d2, out id); if (d1 < .2f + id * .08f) return Mul(U.Hex("#fbf1dc"), .95f + Fbm(u, v, 8, s) * .05f); return Mul(U.Hex("#e0472f"), .88f + Fbm(u, v, 8, s + 1) * .18f); }
                case KC.MuruSoe: return Mul(U.Hex("#78c24a"), .83f + Fbm(u, v, 8, s) * .3f);
                case KC.MuruTume: return Mul(U.Hex("#62b646"), .83f + Fbm(u, v, 8, s) * .3f);
                case KC.Limus: return Mul(Color.Lerp(U.Hex("#7fcaa6"), U.Hex("#a6e0c2"), v), .94f + Fbm(u, v, 4, s) * .08f);
                case KC.LimusSin: return Mul(Color.Lerp(U.Hex("#3f9be0"), U.Hex("#7cc4f2"), v), .94f + Fbm(u, v, 4, s) * .08f);
                case KC.Karv: return Leaves(u, v, U.Hex("#8a6040"), s);
                case KC.Pilv: return Mul(Color.Lerp(U.Hex("#e4ecf8"), U.Hex("#ffffff"), v * .7f + Fbm(u, v, 4, s) * .3f), 1f);
                case KC.Oled: { float st = Mathf.Abs(Mathf.Sin((u * 26 + Fbm(u, v, 4, s) * 3) * Mathf.PI)); return Mul(U.Hex("#d6b062"), .78f + st * .22f + Fbm(u, v, 8, s + 2) * .08f); }
                case KC.Kuld: return Mul(U.Hex("#ffd447"), .95f + Fbm(u, v, 8, s) * .1f);
                case KC.KlotsPun: return Bevel(u, v, U.Hex("#e8483b"), s);
                case KC.KlotsSin: return Bevel(u, v, U.Hex("#3f86d6"), s);
                case KC.KlotsRoh: return Bevel(u, v, U.Hex("#4cb84a"), s);
                case KC.KlotsKol: return Bevel(u, v, U.Hex("#f6c935"), s);
            }
            int ki = (int)k;
            if (k >= KC.Krohv0 && k <= KC.Krohv7) return Mul(WALL[ki - (int)KC.Krohv0], .93f + Fbm(u, v, 8, s) * .1f);
            if (k >= KC.Katus0 && k <= KC.Katus5)
            {   // katusekivid: read, iga rida alt tumedam
                var a = ROOF[ki - (int)KC.Katus0]; float y = v * 8; float fy = y - Mathf.Floor(y); float x = u * 8 + (Mathf.FloorToInt(y) % 2) * .5f; float fx = x - Mathf.Floor(x);
                float sh = .78f + fy * .3f - Mathf.Pow(Mathf.Abs(fx - .5f) * 2, 6) * .12f; return Mul(a, sh * (.94f + H(Mathf.FloorToInt(x) % 8, Mathf.FloorToInt(y), s) * .1f));
            }
            return Color.magenta;
        }
        /// 26.11 Gemini tekstuurid (Resources/Lohe/tekstuur/*.bytes = png): puukoor ja lehestik atlasesse; maapind eraldi kihtidena (Ground)
        static readonly Dictionary<KC, string> PILT = new Dictionary<KC, string> { { KC.Koor, "koor" }, { KC.Muru, "muru" }, { KC.MuruTume, "murutume" }, { KC.Tanav, "munakivi" }, { KC.Liiv, "liiv" }, { KC.Kalju, "kalju" }, { KC.Leht, "lehestik" }, { KC.Poosas, "lehestik" }, /* 27.11: LehtTume puhas roheline (kaugemad puud olid lehestiku-pildiga oliivikollased) */ { KC.MuruSoe, "muru" }, { KC.Vaht, "lumi" }, { KC.Sorestik, "sorestik" }, { KC.Oled, "olg" }, { KC.Plats, "plats" }, { KC.MuruLill, "lilled" }, { KC.Pilv, "pilv" }, { KC.Kiltkivi, "kiltkivi" }, { KC.Kai, "kai" }, { KC.Aste, "trepp" }, { KC.AsteKylg, "trepp" }, { KC.Triip, "triip" }, { KC.Seen, "seen" }, { KC.Uks, "uks" }, { KC.Aken, "aken" }, { KC.Kell, "kell" }, { KC.Kalju3, "vulk" }, { KC.Karv, "karv" } }; // partiid 3–4 (26.11)
        /// 26.11 teine partii: värviline atlaseruut × maalitud muster (krohvi ja katuse 8/6 värvi jäävad, pind saab pintslitõmbed)
        static readonly Dictionary<KC, string> DETAIL = new Dictionary<KC, string> {
            { KC.Krohv0, "krohv" }, { KC.Krohv1, "krohv" }, { KC.Krohv2, "krohv" }, { KC.Krohv3, "krohv" }, { KC.Krohv4, "krohv" }, { KC.Krohv5, "krohv" }, { KC.Krohv6, "krohv" }, { KC.Krohv7, "krohv" },
            { KC.Katus0, "katus" }, { KC.Katus1, "katus" }, { KC.Katus2, "katus" }, { KC.Katus3, "katus" }, { KC.Katus4, "katus" }, { KC.Katus5, "katus" }, { KC.KatusTurk, "katus" },
            { KC.Kivisein, "kivisein" }, { KC.Muur, "kivisein" }, { KC.Puit, "lauad" }, { KC.KatusValge, "katus" }, { KC.LaudValge, "lauad" }, { KC.PuitTume, "lauad" }, { KC.Rada, "mullatee" }, { KC.Kalju2, "sammal" }, { KC.Metall, "metall" }, { KC.LehtRoosa, "kirss" }, { KC.PoosasRoosa, "kirss" }, { KC.Lill, "kirss" }, { KC.LillKollane, "kollased" } }; // roosad/lilled mustrina (otse: puud triibulised, põõsad pruunid – robot 26.11) // Rada/Kalju2 mustrina (otse andis platsi kettal oranžid triibud, astumiskivid rohelised)
        static readonly Dictionary<string, float> keskmine = new Dictionary<string, float>();
        static float Kesk(Texture2D t) { float m; if (keskmine.TryGetValue(t.name, out m)) return m; double s = 0; var px = t.GetPixels32(); foreach (var c in px) s += (c.r * .3 + c.g * .59 + c.b * .11) / 255.0; m = (float)(s / px.Length); keskmine[t.name] = m; return m; } // 26.11: võrad maalitud muru-tuttidega (Gemini lehestik veel tulemas) // lehestik (foto, kuldne) andis pallivõrale triibud → välja (robot 26.11)
        static readonly Dictionary<string, Texture2D> pildid = new Dictionary<string, Texture2D>();
        public static Texture2D Loe(string n)
        {
            Texture2D t; if (pildid.TryGetValue(n, out t)) return t; t = null; var ta = Resources.Load<TextAsset>("Lohe/tekstuur/" + n);
            if (ta != null) { t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = n }; if (!t.LoadImage(ta.bytes, false)) t = null; else { t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; } }
            pildid[n] = t; return t;
        }
        static Texture2D Pilt(KC k) { string n; if (Env.Hide("geminitekstuur") || !PILT.TryGetValue(k, out n)) return null; return Loe(n); }
        /// maapinna kihid: 0 muru, 1 tume muru, 2 munakivi, 3 liiv, 4 kalju (kiht −1 = atlas)
        static readonly string[] MAA = { "muru", "murutume", "munakivi", "liiv", "kalju", "mullatee", "lumi", "lilled", "rannakivid" }; static Texture2DArray ground; static bool groundTried;
        public static Texture2DArray Ground
        {
            get
            {
                if (groundTried) return ground; groundTried = true; if (Env.Hide("geminitekstuur")) return null;
                var ls = new Texture2D[MAA.Length]; for (int i = 0; i < MAA.Length; i++) { ls[i] = Loe(MAA[i]); if (ls[i] == null || ls[i].width != 512 || ls[i].height != 512) return null; }
                ground = new Texture2DArray(512, 512, MAA.Length + 5, TextureFormat.RGBA32, true) { name = "maapind", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                for (int i = 0; i < MAA.Length; i++) ground.SetPixels32(ls[i].GetPixels32(), i, 0);
                for (int i = 0; i < 5; i++) ground.SetPixels32(Linn(i), MAA.Length + i, 0); // 30.11 linnakatted: 9 asfalt, 10 betoonplaat, 11 graniitsillutis, 12 kruus, 13 suured hallid kiviplaadid (keskväljak)
                ground.Apply(true, true); return ground;
            }
        }
        /// 30.11 (Ott: „teekatte tüüp ja värv imelikud ja valed“): realistlikud linnakatted protseduuriliselt, 512 px korduvad
        static Color32[] Linn(int t)
        {
            const int S = 512; var px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float u = (x + .5f) / S, v = (y + .5f) / S; Color c;
                    if (t == 0)
                    {   // asfalt: tumehall, peen täpiline kruus, veidi laike
                        float n = Fbm(u, v, 64, 11, 3), m = Fbm(u, v, 4, 12, 3), sp = H(x, y, 13); c = Mul(new Color(.30f, .31f, .32f), .86f + n * .22f + m * .1f); if (sp > .93f) c = Mul(c, 1.35f); else if (sp < .05f) c = Mul(c, .8f);
                    }
                    else if (t == 1)
                    {   // betoonplaat 8 × 8 ruudus (tekstuur = 4 m → plaat 0,5 m), õhuke vuuk, iga plaat veidi eri toon
                        float gx = u * 8, gy = v * 8; int ix = Mathf.FloorToInt(gx), iy = Mathf.FloorToInt(gy); float fx = gx - ix, fy = gy - iy; float e = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
                        c = Mul(new Color(.72f, .71f, .68f), .9f + H(ix & 7, iy & 7, 14) * .12f + (Fbm(u, v, 48, 15, 3) - .5f) * .12f); if (e < .025f) c = Mul(c, .62f); else if (e < .05f) c = Mul(c, .9f);
                    }
                    else if (t == 2)
                    {   // graniitsillutis (nupukivi read): halli ja roosaka segu, tumedad vuugid, kivid ridade kaupa nihkes
                        float gy = v * 16; int iy = Mathf.FloorToInt(gy); float gx = u * 16 + (iy % 2) * .5f + H(iy, 0, 16) * .3f; int ix = Mathf.FloorToInt(gx); float fx = gx - ix, fy = gy - iy;
                        float e = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy)); float hv = H(ix & 15, iy & 15, 17);
                        var bc = Color.Lerp(new Color(.5f, .5f, .49f), new Color(.61f, .59f, .56f), hv); c = Mul(bc, .85f + (Fbm(u, v, 96, 18, 2)) * .3f) ;
                        float bump = Mathf.Sin(fx * Mathf.PI) * Mathf.Sin(fy * Mathf.PI); c = Mul(c, .82f + bump * .25f); if (e < .07f) c = Mul(new Color(.28f, .27f, .25f), 1 + Fbm(u, v, 64, 19, 2) * .3f);
                    }
                    else if (t == 4)
                    {   // 02.12 keskväljaku suured hallid kiviplaadid fotolt: read 0,67 m, plaadid 0,8–1,33 m nihkega, kitsas tume vuuk, laiguline hall
                        float gy = v * 6; int iy = Mathf.FloorToInt(gy); float gx = u * 4 + H(iy % 6, 3, 31); int ix = Mathf.FloorToInt(gx); float fx = gx - ix, fy = gy - iy; float ex = Mathf.Min(fx, 1 - fx) * 1.0f, ey = Mathf.Min(fy, 1 - fy) * .667f, e = Mathf.Min(ex, ey);
                        float hv = H(ix & 3, iy % 6, 32); c = Mul(Color.Lerp(new Color(.52f, .51f, .49f), new Color(.6f, .585f, .56f), hv), .86f + Fbm(u, v, 8, 33, 3) * .16f + (Fbm(u, v, 96, 34, 2) - .5f) * .16f); if (e < .012f) c = Mul(c, .58f); else if (e < .025f) c = Mul(c, .9f);
                    }
                    else
                    {   // kruus: hele beežikashall killustik
                        float n = Fbm(u, v, 96, 20, 2), m = Fbm(u, v, 6, 21, 3), sp = H(x, y, 22); c = Mul(new Color(.69f, .65f, .58f), .82f + n * .26f + m * .12f); if (sp > .9f) c = Mul(c, 1.2f); else if (sp < .08f) c = Mul(c, .72f);
                    }
                    c.a = 1; px[y * S + x] = c;
                }
            return px;
        }
        public static int MaaKiht(KC k) { switch (k) { case KC.Muru: case KC.MuruSoe: return 0; case KC.MuruLill: return 7; case KC.Vaht: return 6; case KC.MuruTume: return 1; case KC.Tanav: return 2; case KC.Liiv: return 3; case KC.Kalju: case KC.Kalju2: case KC.Kalju3: return 4; case KC.Rada: return 5; default: return -1; } }
        /// 02.12 Kuressaare: puukoor hallikaspruun (oli tume punakas), paekivi hele hall ilma samblata; muster jääb heledusena
        static bool KuresToon;
        public static void KuresRezhiim() { if (KuresToon) return; KuresToon = true; if (tex == null) return; Build(); foreach (var m in new[] { mat, matvc, matfade }) if (m != null) m.SetTexture("_BaseMap", tex); }
        /// 02.12 linnuse dolomiitmüür (4 m ruut, kordub): 10 ebaühtlase kõrgusega rida, plokid 0,35–0,95 m, kitsad tumedad vuugid
        static readonly float[] DR = { 0, .085f, .2f, .29f, .41f, .49f, .6f, .7f, .79f, .9f, 1 };
        static Color Dolomiit(float u, float v)
        {
            v += (Fbm(u, v, 6, 61, 2) - .5f) * .012f; v -= Mathf.Floor(v); int r = 0; while (r < 9 && v >= DR[r + 1]) r++; float fy = (v - DR[r]) * 4, hy = (DR[r + 1] - DR[r]) * 4; int n = 5 + (int)(H(r, 1, 62) * 3.99f); float gx = u * n + H(r, 2, 63); int ix = Mathf.FloorToInt(gx); float fx = gx - ix;
            float j0 = (H((ix % n + n) % n, r, 64) - .5f) * .44f, j1 = (H(((ix + 1) % n + n) % n, r, 64) - .5f) * .44f; if (fx < j0) { ix--; fx += 1; j1 = j0; j0 = (H((ix % n + n) % n, r, 64) - .5f) * .44f; } else if (fx > 1 + j1) { ix++; fx -= 1; j0 = j1; j1 = (H(((ix + 1) % n + n) % n, r, 64) - .5f) * .44f; }
            int b = (ix % n + n) % n; float e = Mathf.Min(Mathf.Min(fx - j0, 1 + j1 - fx) * 4 / n, Mathf.Min(fy, hy - fy)); float t = H(b, r, 65), s = H(b, r, 66); var c = Color.Lerp(new Color(.735f, .70f, .63f), new Color(.80f, .772f, .71f), t); if (s > .9f) c = new Color(.745f, .685f, .59f); else if (s < .08f) c = new Color(.69f, .67f, .62f);
            float m = .88f + Fbm(u, v, 12, 67, 3) * .18f + (Fbm(u, v, 72, 68, 2) - .5f) * .2f; float vk = Fbm(u, v, 16, 69, 2); if (e < .016f) m *= .7f + .22f * vk; else if (e < .034f) m *= .93f; return new Color(Mathf.Clamp01(c.r * m), Mathf.Clamp01(c.g * m), Mathf.Clamp01(c.b * m), 1);
        }
        static Color KToon(KC k, Color c) { float l = c.r * .3f + c.g * .59f + c.b * .11f; l = k == KC.Koor ? 1 + (l / .262f - 1) * .62f : 1 + (l / .511f - 1) * .6f; var b = k == KC.Koor ? new Color(.47f, .43f, .385f) : new Color(.73f, .705f, .645f); return new Color(Mathf.Clamp01(b.r * l), Mathf.Clamp01(b.g * l), Mathf.Clamp01(b.b * l), 1); }
        static void Build()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); int W = N * C; var px = new Color32[W * W];
            foreach (KC k in System.Enum.GetValues(typeof(KC)))
            {
                int i = (int)k, cx = i % N, cy = i / N; var cell = new Color32[IN * IN];
                Texture2D pic = Pilt(k); Color tm = k == KC.MuruSoe ? new Color(1.08f, 1.12f, .86f) : k == KC.LehtTume ? new Color(.62f, .74f, .6f) : k == KC.Poosas ? new Color(.82f, .95f, .8f) : Color.white;
                string dn; Texture2D det = !Env.Hide("geminitekstuur") && DETAIL.TryGetValue(k, out dn) ? Loe(dn) : null; float dm = det != null ? Kesk(det) : 1;
                for (int y = 0; y < IN; y++) for (int x = 0; x < IN; x++) { if (KuresToon && k == KC.Kivisein) { cell[y * IN + x] = Dolomiit((x + .5f) / IN, (y + .5f) / IN); continue; } if (pic != null) { var c = pic.GetPixelBilinear((x + .5f) / IN, (y + .5f) / IN); cell[y * IN + x] = KuresToon && (k == KC.Koor || k == KC.Kai) ? KToon(k, c) : new Color(c.r * tm.r, c.g * tm.g, c.b * tm.b, 1); } else if (det != null) { var c = (Color)Paint(k, (x + .5f) / IN, (y + .5f) / IN); var d = det.GetPixelBilinear((x + .5f) / IN, (y + .5f) / IN); float l = Mathf.Lerp(1, (d.r * .3f + d.g * .59f + d.b * .11f) / dm, .5f); /* .85 → .5: krohvi praod, müüri vuugid jt jooned pehmemaks */ cell[y * IN + x] = new Color(c.r * l, c.g * l, c.b * l, 1); } else cell[y * IN + x] = Paint(k, (x + .5f) / IN, (y + .5f) / IN); }
                for (int y = 0; y < C; y++) for (int x = 0; x < C; x++) { int sx = ((x - P) % IN + IN) % IN, sy = ((y - P) % IN + IN) % IN; px[(cy * C + y) * W + cx * C + x] = cell[sy * IN + sx]; } // serv = kordus (mip ei too naaberruutu)
            }
            tex = new Texture2D(W, W, TextureFormat.RGBA32, true) { name = "klotsiatlas", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, mipMapBias = -.3f };
            tex.SetPixels32(px); tex.Apply(true, true);
            Debug.Log("[K] klotsiatlas " + W + " px, " + System.Enum.GetValues(typeof(KC)).Length + " ruutu (" + sw.ElapsedMilliseconds + " ms)");
        }
    }

    /// ühendusäär: keskpunkt (osa kohalikes m), suund väljapoole, laius; kõrgus = p.y
    public struct KOts { public Vector3 p, dir; public float w; public string nm; public KOts(string nm, Vector3 p, Vector3 dir, float w) { this.nm = nm; this.p = p; this.dir = dir; this.w = w; } }

    /// osa ehitaja: nähtav võrk (atlas + klaas), põrkekeha, kõnnipind; M = paigutus (pööre 90° kaupa + nihe)
    public class KB
    {
        public const int KOND = 10;
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>(), tg = new List<int>();
        readonly List<Vector3> cv = new List<Vector3>(); readonly List<int> ct = new List<int>();
        readonly List<Vector3> wv = new List<Vector3>(); readonly List<int> wt = new List<int>();
        public Matrix4x4 M = Matrix4x4.identity; public bool Solid = true;
        /// O-266: tipuvärv vahemikele (maapind): Shade(maailmapunkt, normaal) → värv; muud tipud valged
        public System.Func<Vector3, Vector3, Color32> Shade; readonly List<Vector2Int> shadeR = new List<Vector2Int>();
        public int VertCount { get { return v.Count; } }
        /// 26.11 Lohesaar pehmem: kerad ümaramad ja tekstuur ümber kera (-kpeida pehme)
        public static bool Pehme;
        /// kõik kolmnurgad (maailma koordinaadid; Lohesaare tahke kaart)
        public void ForTris(System.Action<Vector3, Vector3, Vector3> f) { for (int i = 0; i + 2 < t.Count; i += 3) f(v[t[i]], v[t[i + 1]], v[t[i + 2]]); for (int i = 0; i + 2 < tg.Count; i += 3) f(v[tg[i]], v[tg[i + 1]], v[tg[i + 2]]); }
        public void ShadeRange(int a, int b) { if (b > a) shadeR.Add(new Vector2Int(a, b)); }
        public int Tris { get { return (t.Count + tg.Count) / 3; } }

        Vector3 P(Vector3 p) { return M.MultiplyPoint3x4(p); }
        Vector3 D(Vector3 d) { return M.MultiplyVector(d).normalized; }
        /// nelinurk a-b-c-d (vastupäeva väljast vaadates), jagatakse ≤ tile m tükkideks; tile ≤ 0 = üks tükk, terve ruut (aken, uks)
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, KC k, float tile = 2f, bool glass = false)
        {
            var r = KAtlas.Cell(k); var nr = Vector3.Cross(b - a, d - a).normalized; if (nr.sqrMagnitude < .5f) nr = Vector3.Cross(c - b, a - b).normalized; var N2 = D(nr);
            float lu = Mathf.Max((b - a).magnitude, (c - d).magnitude), lv = Mathf.Max((d - a).magnitude, (c - b).magnitude);
            int nu = tile > 0 ? Mathf.Max(1, Mathf.CeilToInt(lu / tile - .01f)) : 1, nv = tile > 0 ? Mathf.Max(1, Mathf.CeilToInt(lv / tile - .01f)) : 1; var tl = glass ? tg : t;
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
                {
                    float u0 = i / (float)nu, u1 = (i + 1) / (float)nu, v0 = j / (float)nv, v1 = (j + 1) / (float)nv;
                    float su = tile > 0 ? lu / nu / tile : 1, sv = tile > 0 ? lv / nv / tile : 1; int o = v.Count;
                    foreach (var q in new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) })
                    {
                        var p = Vector3.Lerp(Vector3.Lerp(a, b, q.x), Vector3.Lerp(d, c, q.x), q.y); v.Add(P(p)); n.Add(N2);
                        float uu = q.x == u0 ? 0 : su, vv = q.y == v0 ? 0 : sv; uv.Add(new Vector2(r.x + uu * r.width, r.y + vv * r.height));
                    }
                    tl.Add(o); tl.Add(o + 1); tl.Add(o + 2); tl.Add(o); tl.Add(o + 2); tl.Add(o + 3); // esikülg = cross(b − a, d − a)
                }
        }
        /// sujuv nelinurk: oma normaalid igas nurgas (kaljupõhi), üks atlase lahter (uv 0..1 → u0..u1); esikülg = cross(b − a, d − a)
        public void QuadN(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, KC k, float u0 = 0, float u1 = 1, float v0 = 0, float v1 = 1)
        {
            var r = KAtlas.Cell(k); int o = v.Count; v.Add(P(a)); v.Add(P(b)); v.Add(P(c)); v.Add(P(d)); n.Add(D(na)); n.Add(D(nb)); n.Add(D(nc)); n.Add(D(nd));
            uv.Add(new Vector2(r.x + u0 * r.width, r.y + v0 * r.height)); uv.Add(new Vector2(r.x + u1 * r.width, r.y + v0 * r.height)); uv.Add(new Vector2(r.x + u1 * r.width, r.y + v1 * r.height)); uv.Add(new Vector2(r.x + u0 * r.width, r.y + v1 * r.height));
            t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3);
        }
        /// 26.11 sujuv üleminek: nelinurk kahe atlase lahtriga (k → k2), tipukaalud wa..wd (0 = k, 1 = k2); AtlasVC segab
        List<Vector2> uv2; List<float> bw; List<Vector2> lay;
        /// 26.11 maapinna tekstuurikihid viimasele nelinurgale (KAtlas.MaaKiht; −1 = atlas)
        /// 26.11 hajuv serv: tipualfa viimasele nelinurgale (KB.Fade = true)
        public bool Fade; List<float> fa;
        public void FadeA(float a, float b, float c, float d) { if (fa == null) fa = new List<float>(); while (fa.Count < v.Count - 4) fa.Add(1); fa.Add(a); fa.Add(b); fa.Add(c); fa.Add(d); }
        public void Lay(int a, int b) { if (lay == null) lay = new List<Vector2>(); while (lay.Count < v.Count - 4) lay.Add(new Vector2(-1, -1)); while (lay.Count < v.Count) lay.Add(new Vector2(a, b)); }
        void PadB() { if (uv2 == null) { uv2 = new List<Vector2>(); bw = new List<float>(); } while (uv2.Count < v.Count) { uv2.Add(Vector2.zero); bw.Add(0); } }
        public void QuadNB(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, KC k, KC k2, float wa, float wb, float wc, float wd)
        {
            PadB(); QuadN(a, b, c, d, na, nb, nc, nd, k); var r = KAtlas.Cell(k2);
            uv2.Add(new Vector2(r.x, r.y)); uv2.Add(new Vector2(r.x + r.width, r.y)); uv2.Add(new Vector2(r.x + r.width, r.y + r.height)); uv2.Add(new Vector2(r.x, r.y + r.height));
            bw.Add(wa); bw.Add(wb); bw.Add(wc); bw.Add(wd);
        }
        /// sujuv nelinurk oma uv-ga (0..1 atlase lahtri sees)
        public void QuadNU(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, KC k, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            var r = KAtlas.Cell(k); int o = v.Count; v.Add(P(a)); v.Add(P(b)); v.Add(P(c)); v.Add(P(d)); n.Add(D(na)); n.Add(D(nb)); n.Add(D(nc)); n.Add(D(nd));
            foreach (var q in new[] { ua, ub, uc, ud }) uv.Add(new Vector2(r.x + q.x * r.width, r.y + q.y * r.height));
            t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3);
        }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, KC k)
        {
            var r = KAtlas.Cell(k); var N2 = D(Vector3.Cross(b - a, c - a)); int o = v.Count; v.Add(P(a)); v.Add(P(b)); v.Add(P(c)); n.Add(N2); n.Add(N2); n.Add(N2);
            float w = Mathf.Min(1, (b - a).magnitude / 2), h = Mathf.Min(1, Vector3.Distance(c, (a + b) * .5f) / 2);
            uv.Add(new Vector2(r.x, r.y)); uv.Add(new Vector2(r.x + w * r.width, r.y)); uv.Add(new Vector2(r.x + w * .5f * r.width, r.y + h * r.height)); t.Add(o); t.Add(o + 1); t.Add(o + 2);
        }
        /// telliskivi (min, max nurk): pealis top, küljed side, põhja ei tee (all on alati midagi); col = ka põrkekehasse
        public void Box(Vector3 lo, Vector3 hi, KC top, KC side, bool col = true, bool bottom = false)
        {
            Vector3 a = new Vector3(lo.x, lo.y, lo.z), b = new Vector3(hi.x, lo.y, lo.z), c = new Vector3(hi.x, lo.y, hi.z), d = new Vector3(lo.x, lo.y, hi.z);
            Vector3 e = new Vector3(lo.x, hi.y, lo.z), f = new Vector3(hi.x, hi.y, lo.z), g = new Vector3(hi.x, hi.y, hi.z), h = new Vector3(lo.x, hi.y, hi.z);
            Quad(e, h, g, f, top); // pealis üles
            Quad(a, e, f, b, side); Quad(b, f, g, c, side); Quad(c, g, h, d, side); Quad(d, h, e, a, side);
            if (bottom) Quad(a, b, c, d, side);
            if (col && Solid) ColBox(lo, hi);
        }
        public void ColBox(Vector3 lo, Vector3 hi)
        {
            int o = cv.Count; for (int i = 0; i < 8; i++) cv.Add(P(new Vector3((i & 1) == 0 ? lo.x : hi.x, (i & 2) == 0 ? lo.y : hi.y, (i & 4) == 0 ? lo.z : hi.z)));
            int[] f = { 0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3 };
            foreach (var i in f) ct.Add(o + i); for (int i = f.Length - 1; i >= 0; i--) ct.Add(o + f[i]); // mõlemalt poolt (kiir tabab ka seest)
        }
        /// kõnnipind (nähtamatu, kiht KOND): a-b-c-d ülalt vaadates
        public void Walk(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int o = wv.Count; wv.Add(P(a)); wv.Add(P(b)); wv.Add(P(c)); wv.Add(P(d)); wt.Add(o); wt.Add(o + 2); wt.Add(o + 1); wt.Add(o); wt.Add(o + 3); wt.Add(o + 2); wt.Add(o); wt.Add(o + 1); wt.Add(o + 2); wt.Add(o); wt.Add(o + 2); wt.Add(o + 3); }
        public void WalkRect(float x0, float z0, float x1, float z1, float y) { Walk(new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1)); }
        /// silinder (tüvi, post), seg külge
        public void Cyl(Vector3 c, float r, float h, int seg, KC side, KC top, bool col = false)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; var p0 = c + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r); var p1 = c + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                Quad(p1, p0, p0 + Vector3.up * h, p1 + Vector3.up * h, side, -1); Tri(c + Vector3.up * h, p1 + Vector3.up * h, p0 + Vector3.up * h, top);
            }
            if (col && Solid) ColBox(c - new Vector3(r, 0, r), c + new Vector3(r, h, r));
        }
        /// madala polüga kera / ellipsoid (võra, põõsas, kivi)
        public void Ball(Vector3 c, Vector3 r, int seg, KC k)
        {
            if (Pehme && Mathf.Max(r.x, Mathf.Max(r.y, r.z)) > 1.1f) seg = Mathf.Max(seg, 12); // 26.11 (Ott: „liiga kontrastsed jooned“): suured võrad ümaramaks
            int rows = Mathf.Max(3, seg / 2);
            for (int j = 0; j < rows; j++) for (int i = 0; i < seg; i++)
                {
                    float t0 = Mathf.PI * j / rows, t1 = Mathf.PI * (j + 1) / rows, p0 = Mathf.PI * 2 * i / seg, p1 = Mathf.PI * 2 * (i + 1) / seg;
                    System.Func<float, float, Vector3> S = (th, ph) => c + Vector3.Scale(r, new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)));
                    var a = S(t0, p0); var b = S(t0, p1); var cc = S(t1, p1); var d = S(t1, p0);
                    int o = v.Count; var rr = KAtlas.Cell(k); var qs = new[] { a, b, cc, d }; var th = new[] { t0, t0, t1, t1 }; var ph = new[] { p0, p1, p1, p0 };
                    for (int q4 = 0; q4 < 4; q4++)
                    {
                        var q = qs[q4]; v.Add(P(q)); n.Add(D((q - c).normalized));
                        if (Pehme) { float u = ph[q4] / (Mathf.PI * 2), vv = 1 - th[q4] / Mathf.PI; uv.Add(new Vector2(rr.x + rr.width * (.06f + .88f * u), rr.y + rr.height * (.06f + .88f * vv))); } // ümber kera (külgprojektsioon venitas triipudeks)
                        else uv.Add(new Vector2(rr.x + rr.width * (.1f + .8f * ((q.x - c.x) / (2 * r.x) + .5f)), rr.y + rr.height * (.1f + .8f * ((q.y - c.y) / (2 * r.y) + .5f))));
                    }
                    t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3);
                }
        }
        /// klaasi (helendav) kast – laternad
        public void Glass(Vector3 lo, Vector3 hi)
        {
            Vector3 a = new Vector3(lo.x, lo.y, lo.z), b = new Vector3(hi.x, lo.y, lo.z), c = new Vector3(hi.x, lo.y, hi.z), d = new Vector3(lo.x, lo.y, hi.z), e = new Vector3(lo.x, hi.y, lo.z), f = new Vector3(hi.x, hi.y, lo.z), g = new Vector3(hi.x, hi.y, hi.z), h = new Vector3(lo.x, hi.y, hi.z);
            Quad(a, e, f, b, KC.Aar, -1, true); Quad(b, f, g, c, KC.Aar, -1, true); Quad(c, g, h, d, KC.Aar, -1, true); Quad(d, h, e, a, KC.Aar, -1, true);
        }
        static Mesh Mk(string nm, List<Vector3> pv, List<Vector3> pn, List<Vector2> pu, params List<int>[] subs)
        {
            var m = new Mesh { name = nm, indexFormat = IndexFormat.UInt32 }; m.SetVertices(pv); if (pn != null) m.SetNormals(pn); if (pu != null) m.SetUVs(0, pu);
            int sc = 0; foreach (var s in subs) if (s.Count > 0) sc++; m.subMeshCount = Mathf.Max(1, sc); int si = 0; foreach (var s in subs) if (s.Count > 0) m.SetTriangles(s, si++, false);
            m.RecalculateBounds(); return m;
        }
        /// valmis GameObject: <nm> (nähtav), <nm>_keha (põrge), <nm>_kond (kiht KOND)
        public GameObject Go(string nm, Transform parent)
        {
            var go = new GameObject(nm); go.transform.SetParent(parent, false);
            if (v.Count > 0)
            {
                var m = Mk(nm, v, n, uv, t, tg); go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>();
                var am = KAtlas.Mat;
                if (Fade)
                {
                    var cols = new Color32[v.Count]; for (int i = 0; i < cols.Length; i++) cols[i] = Shade != null ? Shade(v[i], n[i]) : new Color32(255, 255, 255, 255);
                    if (fa != null) for (int i = 0; i < cols.Length && i < fa.Count; i++) cols[i].a = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(fa[i]));
                    if (lay != null) { while (lay.Count < v.Count) lay.Add(new Vector2(-1, -1)); m.SetUVs(2, lay); }
                    m.SetColors(cols); mr.sharedMaterials = new[] { KAtlas.MatFade }; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = true; return go;
                }
                if ((Shade != null && shadeR.Count > 0) || uv2 != null)
                {
                    var cols = new Color32[v.Count]; for (int i = 0; i < cols.Length; i++) cols[i] = new Color32(255, 255, 255, 255);
                    if (Shade != null) foreach (var r in shadeR) for (int i = r.x; i < r.y; i++) cols[i] = Shade(v[i], n[i]);
                    if (uv2 != null) { PadB(); for (int i = 0; i < cols.Length; i++) if (bw[i] > 0) cols[i].a = (byte)Mathf.RoundToInt(255 * (1 - bw[i])); m.SetUVs(1, uv2); }
                    if (lay != null) { while (lay.Count < v.Count) lay.Add(new Vector2(-1, -1)); m.SetUVs(2, lay); }
                    m.SetColors(cols); am = KAtlas.MatVC;
                }
                mr.sharedMaterials = tg.Count > 0 && t.Count > 0 ? new[] { am, KAtlas.Glow } : tg.Count > 0 ? new[] { KAtlas.Glow } : new[] { am };
                mr.shadowCastingMode = Alus.Active ? ShadowCastingMode.Off : ShadowCastingMode.On; mr.receiveShadows = true;
            }
            if (ct.Count > 0) { var cg = new GameObject(nm + "_keha"); cg.transform.SetParent(go.transform, false); cg.AddComponent<MeshCollider>().sharedMesh = Mk(nm + "_keha", cv, null, null, ct); }
            if (wt.Count > 0) { var wg = new GameObject(nm + "_kond"); wg.layer = KOND; wg.transform.SetParent(go.transform, false); wg.AddComponent<MeshCollider>().sharedMesh = Mk(nm + "_kond", wv, null, null, wt); }
            return go;
        }
    }

    /// üks osa: id, nimi (eesti k), mõõt (m), ehitus, ühendusääred
    public class KOsa
    {
        public string Id, Nimi; public Vector3 Size; public System.Action<KB> Make; public List<KOts> Ots = new List<KOts>();
        public KOsa(string id, string nimi, Vector3 size, System.Action<KB> make) { Id = id; Nimi = nimi; Size = size; Make = make; }
        public KOsa O(string nm, Vector3 p, Vector3 dir, float w = 2.2f) { Ots.Add(new KOts(nm, p, dir, w)); return this; }
    }

    public static partial class Klotsid
    {
        public const float G = 2, KORRUS = 3, TREPP_W = 2.2f, TOUS = 1.5f / 9f, AST = .30f, RINN = .85f;
        static List<KOsa> all;
        /// saare kaardi maja värv (sein, katus); −1 = osa enda värv
        public static int VarvS = -1, VarvK = -1;
        /// jõe kallas katkeb (sild peal): kohalik z vahemik, −1 = ei katke
        public static float AukZ0 = -1, AukZ1 = -1;
        public static List<KOsa> All { get { if (all == null) Make(); return all; } }
        public static KOsa Get(string id) { foreach (var o in All) if (o.Id == id) return o; return null; }

        static void Make()
        {
            all = new List<KOsa>();
            // trepp: 4 m lai (trepp 2,2 keskel, külgedel kivimass), alumine ja ülemine made ≥ 2,2 × 2,2, rinnatis 0,85 kukkumise poolel
            all.Add(new KOsa("trepp_15", "Trepp 1,5 m (9 astet), rinnatis mõlemal pool", new Vector3(4, 1.5f, 8), b => Trepp(b, 1, true, true)).O("all", new Vector3(2, 0, 0), Vector3.back).O("üleval", new Vector3(2, 1.5f, 8), Vector3.forward));
            all.Add(new KOsa("trepp_15_sein", "Trepp 1,5 m, vasakul kaljusein, paremal rinnatis", new Vector3(4, 1.5f, 8), b => Trepp(b, 1, false, true)).O("all", new Vector3(2, 0, 0), Vector3.back).O("üleval", new Vector3(2, 1.5f, 8), Vector3.forward));
            all.Add(new KOsa("trepp_30", "Trepp 3 m (korrus): 2 × 9 astet + vahemade", new Vector3(4, 3, 12), b => Trepp(b, 2, true, true)).O("all", new Vector3(2, 0, 0), Vector3.back).O("üleval", new Vector3(2, 3, 12), Vector3.forward));
            // tänav 4 m
            foreach (var L in new[] { 2, 4, 8 }) { int l = L; all.Add(new KOsa("tanav_" + l, "Tänav " + l + " m", new Vector3(4, 0, l), b => Tanav(b, l, true, true)).O("algus", new Vector3(2, 0, 0), Vector3.back, 4).O("lõpp", new Vector3(2, 0, l), Vector3.forward, 4)); }
            all.Add(new KOsa("tanav_nurk", "Tänava nurk", new Vector3(4, 0, 4), b => Ristmik(b, false)).O("algus", new Vector3(2, 0, 0), Vector3.back, 4).O("parem", new Vector3(4, 0, 2), Vector3.right, 4));
            all.Add(new KOsa("tanav_t", "T-ristmik", new Vector3(4, 0, 4), b => Ristmik(b, true)).O("algus", new Vector3(2, 0, 0), Vector3.back, 4).O("parem", new Vector3(4, 0, 2), Vector3.right, 4).O("vasak", new Vector3(0, 0, 2), Vector3.left, 4));
            all.Add(new KOsa("latern", "Latern (iga 8 m)", new Vector3(2, 3.2f, 2), b => Latern(b, new Vector3(1, 0, 1))));
            // plats
            all.Add(new KOsa("plats_8", "Plats 8 × 8 m, purskkaev", new Vector3(8, 0, 8), b => Plats(b, 8, true)).O("lõuna", new Vector3(4, 0, 0), Vector3.back, 4).O("põhi", new Vector3(4, 0, 8), Vector3.forward, 4).O("ida", new Vector3(8, 0, 4), Vector3.right, 4).O("lääs", new Vector3(0, 0, 4), Vector3.left, 4));
            all.Add(new KOsa("plats_12", "Plats 12 × 12 m, puu keskel", new Vector3(12, 0, 12), b => Plats(b, 12, false)).O("lõuna", new Vector3(6, 0, 0), Vector3.back, 4).O("põhi", new Vector3(6, 0, 12), Vector3.forward, 4).O("ida", new Vector3(12, 0, 6), Vector3.right, 4).O("lääs", new Vector3(0, 0, 6), Vector3.left, 4));
            // majad: 3 kuju, 1–3 korrust, uks tänava poole (−z), lävi tasa
            all.Add(new KOsa("maja_v1", "Väike maja 6 × 6, 1 korrus", new Vector3(6, 6, 6), b => Maja(b, 6, 6, 1, 0, 0, false)).O("uks", new Vector3(3, 0, 0), Vector3.back, 1.2f));
            all.Add(new KOsa("maja_v2", "Väike maja 6 × 6, 2 korrust", new Vector3(6, 9, 6), b => Maja(b, 6, 6, 2, 1, 1, false)).O("uks", new Vector3(3, 0, 0), Vector3.back, 1.2f));
            all.Add(new KOsa("maja_k3", "Kitsas maja 4 × 8, 3 korrust", new Vector3(4, 12, 8), b => Maja(b, 4, 8, 3, 3, 2, false)).O("uks", new Vector3(2, 0, 0), Vector3.back, 1.2f));
            all.Add(new KOsa("torn_3", "Torn 4 × 4, 3 korrust", new Vector3(4, 13, 4), b => Maja(b, 4, 4, 3, 6, 3, true)).O("uks", new Vector3(2, 0, 0), Vector3.back, 1.2f));
            all.Add(new KOsa("varvid", "Seinavärvid 8 + katusevärvid 6", new Vector3(16, 3, 4), Varvid));
            // müür
            all.Add(new KOsa("muur_2_rinnatis", "Müür 2 m, rinnatis 0,85", new Vector3(2, RINN, .4f), b => Muur(b, 2, RINN)));
            all.Add(new KOsa("muur_4_rinnatis", "Müür 4 m, rinnatis 0,85", new Vector3(4, RINN, .4f), b => Muur(b, 4, RINN)));
            all.Add(new KOsa("muur_4_tugi", "Tugimüür 4 m, kõrgus 3 m", new Vector3(4, 3, .6f), b => Muur(b, 4, 3)));
            // sild
            all.Add(new KOsa("sild_8", "Kaarsild 8 m", new Vector3(4, 0, 8), b => Sild(b, 8)).O("algus", new Vector3(2, 0, 0), Vector3.back).O("lõpp", new Vector3(2, 0, 8), Vector3.forward));
            all.Add(new KOsa("sild_12", "Kaarsild 12 m", new Vector3(4, 0, 12), b => Sild(b, 12)).O("algus", new Vector3(2, 0, 0), Vector3.back).O("lõpp", new Vector3(2, 0, 12), Vector3.forward));
            // kalju 4 × 4 × 3 (pealt muru, kõnnitav)
            all.Add(new KOsa("kalju_plokk", "Kaljuplokk 4 × 4 × 3", new Vector3(4, 3, 4), b => Kalju(b, 15, 1)).O("pealt", new Vector3(2, 3, 2), Vector3.up, 4));
            all.Add(new KOsa("kalju_serv", "Kalju serv (üks kaljukülg)", new Vector3(4, 3, 4), b => Kalju(b, 1, 2)).O("pealt", new Vector3(2, 3, 2), Vector3.up, 4));
            all.Add(new KOsa("kalju_nurk", "Kalju välisnurk (kaks kaljukülge)", new Vector3(4, 3, 4), b => Kalju(b, 1 | 2, 3)).O("pealt", new Vector3(2, 3, 2), Vector3.up, 4));
            // kai
            all.Add(new KOsa("kai", "Kai 4 × 8 + paat", new Vector3(4, 0, 8), Kai).O("kallas", new Vector3(2, 0, 0), Vector3.back, 4));
            // loodus
            all.Add(new KOsa("puu_lehis", "Puu: roheline lehtpuu", new Vector3(4, 7, 4), b => Puu(b, new Vector3(2, 0, 2), 0, 1)));
            all.Add(new KOsa("puu_roosa", "Puu: roosa õitega", new Vector3(4, 6, 4), b => Puu(b, new Vector3(2, 0, 2), 1, 1)));
            all.Add(new KOsa("puu_kuusk", "Puu: kuusk", new Vector3(4, 8, 4), b => Puu(b, new Vector3(2, 0, 2), 2, 1)));
            all.Add(new KOsa("puu_tume", "Puu: tumeroheline suur", new Vector3(6, 9, 6), b => Puu(b, new Vector3(3, 0, 3), 3, 1.3f)));
            all.Add(new KOsa("poosad", "Põõsad 3 liiki", new Vector3(6, 1.4f, 2), b => { Poosas(b, new Vector3(1, 0, 1), 0); Poosas(b, new Vector3(3, 0, 1), 1); Poosas(b, new Vector3(5, 0, 1), 2); }));
            all.Add(new KOsa("lilled_muru", "Lilled ja muru", new Vector3(4, .4f, 4), Lilled));
            // vesi
            all.Add(new KOsa("meri", "Meri + liivarand", new Vector3(8, 0, 8), b => Vesi(b, 0)));
            all.Add(new KOsa("jogi", "Jõgi 4 m (kaldad, vesi −0,6)", new Vector3(8, 0, 8), b => Vesi(b, 1)));
            all.Add(new KOsa("kosk", "Kosk 3 m", new Vector3(8, 3, 8), b => Vesi(b, 2)));
            // etapi 3 kaardi uued osad (disainilõim 24.11)
            all.Add(new KOsa("kaldtee", "Kaldtee 24 m, tõus 3 m (1:8), rinnatis paremal (+x), all tugimüür", new Vector3(4, 3, 24), b => Kaldtee(b, 24, 3)).O("all", new Vector3(1.85f, 0, 0), Vector3.back, 3.4f).O("üleval", new Vector3(1.85f, 3, 24), Vector3.forward, 3.4f));
            all.Add(new KOsa("vanapuu", "Vanapuu 8 × 8, ~14 m, roosad võrad, juured kividel", new Vector3(8, 14, 8), Vanapuu));
            // O-260 avastussaare klotsid (disainilõim 24.11): laugjas rohunõlv, astmekivid, rippsild, kivisammas, koopasuu, saare alune kaljupõhi
            all.Add(new KOsa("nolv_3", "Rohunõlv 8 × 12, tõus 3 m (laugjas, muru, max ~20°)", new Vector3(8, 3, 12), b => Nolv(b, 8, 12, 3)).O("all", new Vector3(4, 0, 0), Vector3.back, 7).O("üleval", new Vector3(4, 3, 12), Vector3.forward, 7));
            all.Add(new KOsa("nolv_15", "Rohunõlv 4 × 8, tõus 1,5 m (kitsas rada künkale)", new Vector3(4, 1.5f, 8), b => Nolv(b, 4, 8, 1.5f)).O("all", new Vector3(2, 0, 0), Vector3.back, 3.4f).O("üleval", new Vector3(2, 1.5f, 8), Vector3.forward, 3.4f));
            all.Add(new KOsa("astmekivid", "Astmekivid 4 × 8 üle vee (kivid kõrvuti, kõnd ilma hüppeta)", new Vector3(4, 0, 8), Astmekivid).O("algus", new Vector3(2, 0, 0), Vector3.back, 1f).O("lõpp", new Vector3(2, 0, 8), Vector3.forward, 1f));
            all.Add(new KOsa("rippsild_12", "Rippsild 12 m (lauad, köied, vajub 0,7 m)", new Vector3(4, 0, 12), b => Rippsild(b, 12, .7f)).O("algus", new Vector3(2, 0, 0), Vector3.back, 1.1f).O("lõpp", new Vector3(2, 0, 12), Vector3.forward, 1.1f));
            all.Add(new KOsa("kivisammas", "Kivisammas 6 × 6 (pealt muru, all kihiline kalju 10 m)", new Vector3(6, 10, 6), Kivisammas).O("pealt", new Vector3(3, 0, 3), Vector3.up, 5));
            all.Add(new KOsa("koobas", "Koopasuu kaljunõlvas 8 × 6 (ümar kaljumass, sammal, tunnel 5 m, kristallide kuma)", new Vector3(8, 5, 6), Koobas).O("suu", new Vector3(4, 0, 0), Vector3.back, 2f));
            all.Add(new KOsa("kaljupohi", "Saare alune kaljupõhi (näidis 16 × 16, kihid, ripuvad kivid)", new Vector3(16, 18, 16), KaljupohiNaidis));
        }

        // ---------- trepp ----------
        static void Trepp(KB b, int flights, bool rinnL, bool rinnR)
        {
            float W = 4, x0 = (W - TREPP_W) / 2, x1 = x0 + TREPP_W, run = 8 * AST; // 9 tõusu, 8 astet
            float land = flights == 1 ? (8 - run) / 2 : (12 - 2 * run) / 3; float y = 0, z = 0;
            // alumine made (tasa tänavaga, tänavakivi)
            Slab(b, 0, z, W, z + land, y, KC.Tanav); b.WalkRect(x0 - .3f, z, x1 + .3f, z + land, y); z += land;
            for (int f = 0; f < flights; f++)
            {
                float zs = z, ys = y;
                for (int k = 1; k <= 8; k++) { float top = ys + TOUS * k; Step(b, x0, x1, z, z + AST, top, ys); z += AST; }
                // kaldtee (astmeninade joon): esimesest ninast viimase tõusuni
                b.Walk(new Vector3(x0, ys + TOUS, zs), new Vector3(x1, ys + TOUS, zs), new Vector3(x1, ys + TOUS * 9, z), new Vector3(x0, ys + TOUS * 9, z));
                // külgede kivimass astmete kõrval (rinnatise all)
                Side(b, 0, x0, zs, z, ys, ys + TOUS * 9, rinnL); Side(b, x1, W, zs, z, ys, ys + TOUS * 9, rinnR);
                y = ys + TOUS * 9;
                float zl = f + 1 < flights ? z + land : (flights == 1 ? 8 : 12);
                Slab(b, 0, z, W, zl, y, f + 1 < flights ? KC.Aste : KC.Tanav); b.WalkRect(x0 - .3f, z, x1 + .3f, zl, y);
                if (f + 1 < flights) { if (rinnL) Parapet(b, 0, z, .3f, zl, y); if (rinnR) Parapet(b, W - .3f, z, W, zl, y); }
                z = zl;
            }
            if (!rinnL) b.Box(new Vector3(-.6f, 0, 0), new Vector3(0, y + 1.2f, z), KC.Muru, KC.Kalju); // „kaljusein“ vasakul (näidis)
        }
        /// tasane plaat pealisega top kõrgusel y, mass alla 0-ni (või 0,3 kui y = 0)
        static void Slab(KB b, float x0, float z0, float x1, float z1, float y, KC top) { b.Box(new Vector3(x0, Mathf.Min(0, y) - (y > .01f ? 0 : .3f), z0), new Vector3(x1, y, z1), top, KC.AsteKylg); }
        static void Step(KB b, float x0, float x1, float z0, float z1, float top, float y0) { b.Box(new Vector3(x0, 0, z0), new Vector3(x1, top, z1), KC.Aste, KC.AsteKylg); }
        static void Side(KB b, float x0, float x1, float z0, float z1, float y0, float y1, bool rinn)
        {   // kaldus külgmass: 1 kast iga astme kohta, peal rinnatis (või madal põsk)
            int n = 9; float dz = (z1 - z0) / 8;
            for (int k = 0; k < 8; k++) { float top = y0 + (y1 - y0) * (k + 1) / n; b.Box(new Vector3(x0, 0, z0 + k * dz), new Vector3(x1, top + .2f, z0 + (k + 1) * dz), KC.Kate, KC.AsteKylg); }
            if (rinn) { float xa = x0 < .5f ? 0 : x1 - .3f; for (int k = 0; k < 8; k++) { float top = y0 + (y1 - y0) * (k + 1) / n + .2f; b.Box(new Vector3(xa, top, z0 + k * dz), new Vector3(xa + .3f, top + RINN - .2f, z0 + (k + 1) * dz), KC.Kate, KC.Muur); } }
        }
        static void Parapet(KB b, float x0, float z0, float x1, float z1, float y)
        {
            b.Box(new Vector3(x0, y, z0), new Vector3(x1, y + RINN - .1f, z1), KC.Kate, KC.Muur); b.Box(new Vector3(x0 - .04f, y + RINN - .1f, z0), new Vector3(x1 + .04f, y + RINN, z1), KC.Kate, KC.Kate);
        }

        // ---------- tänav, plats ----------
        static void Tanav(KB b, float L, bool curbL, bool curbR)
        {
            b.Box(new Vector3(0, -.3f, 0), new Vector3(4, 0, L), KC.Tanav, KC.AsteKylg); b.WalkRect(0, 0, 4, L, 0);
            if (curbL) b.Box(new Vector3(0, 0, 0), new Vector3(.25f, .06f, L), KC.Aar, KC.Aar, false);
            if (curbR) b.Box(new Vector3(3.75f, 0, 0), new Vector3(4, .06f, L), KC.Aar, KC.Aar, false);
            if (L >= 8) Latern(b, new Vector3(.4f, 0, L / 2));
        }
        static void Ristmik(KB b, bool t)
        {
            b.Box(new Vector3(0, -.3f, 0), new Vector3(4, 0, 4), KC.Tanav, KC.AsteKylg); b.WalkRect(0, 0, 4, 4, 0);
            b.Box(new Vector3(0, 0, 3.75f), new Vector3(4, .06f, 4), KC.Aar, KC.Aar, false); // põhjakülg kinni
            if (!t) b.Box(new Vector3(0, 0, 0), new Vector3(.25f, .06f, 3.75f), KC.Aar, KC.Aar, false); // nurk: vasak kinni
        }
        static void Plats(KB b, float S, bool kaev)
        {
            b.Box(new Vector3(0, -.3f, 0), new Vector3(S, 0, S), KC.Plats, KC.AsteKylg); b.WalkRect(0, 0, S, S, 0); var c = new Vector3(S / 2, 0, S / 2);
            if (kaev)
            {   // purskkaev: 8-nurkne ääris, vesi, keskel sammas
                for (int i = 0; i < 8; i++) { var d = Quaternion.Euler(0, i * 45 + 22.5f, 0) * Vector3.forward; var p = c + d * 1.55f; var s = Quaternion.Euler(0, i * 45 + 22.5f, 0) * Vector3.right * .65f; b.Box(Vector3.Min(p - s, p + s) - new Vector3(.18f, 0, .18f), Vector3.Max(p - s, p + s) + new Vector3(.18f, .5f, .18f), KC.Kate, KC.Muur); }
                b.Quad(c + new Vector3(-1.5f, .38f, -1.5f), c + new Vector3(-1.5f, .38f, 1.5f), c + new Vector3(1.5f, .38f, 1.5f), c + new Vector3(1.5f, .38f, -1.5f), KC.Vaht, 3);
                b.Cyl(c, .25f, 1.6f, 8, KC.Kate, KC.Kate, true); b.Ball(c + Vector3.up * 1.75f, new Vector3(.45f, .2f, .45f), 8, KC.Kate);
            }
            else { b.Box(c - new Vector3(1.2f, 0, 1.2f), c + new Vector3(1.2f, .4f, 1.2f), KC.Muru, KC.Muur); Puu(b, c + Vector3.up * .4f, 1, 1); }
            foreach (var q in new[] { new Vector3(.5f, 0, .5f), new Vector3(S - .5f, 0, S - .5f) }) Latern(b, q);
        }
        static void Latern(KB b, Vector3 p)
        {
            b.Cyl(p, .07f, 2.6f, 6, KC.Metall, KC.Metall, true); b.Box(p + new Vector3(-.17f, 2.55f, -.17f), p + new Vector3(.17f, 2.62f, .17f), KC.Metall, KC.Metall, false);
            b.Glass(p + new Vector3(-.13f, 2.62f, -.13f), p + new Vector3(.13f, 2.95f, .13f)); b.Box(p + new Vector3(-.19f, 2.95f, -.19f), p + new Vector3(.19f, 3.02f, .19f), KC.Metall, KC.Metall, false); b.Ball(p + Vector3.up * 3.08f, new Vector3(.1f, .08f, .1f), 6, KC.Metall);
        }

        // ---------- majad ----------
        static void Maja(KB b, float W, float D, int fl, int wallC, int roofC, bool torn)
        {
            if (VarvS >= 0) wallC = VarvS; if (VarvK >= 0) roofC = VarvK;
            float H = fl * KORRUS; var wall = (KC)((int)KC.Krohv0 + wallC % 8); var roof = (KC)((int)KC.Katus0 + roofC % 6);
            b.Box(new Vector3(-.1f, -.3f, -.1f), new Vector3(W + .1f, 0, D + .1f), KC.Kate, KC.Muur); // vundament tasa maaga
            b.Box(new Vector3(0, 0, 0), new Vector3(W, H, D), wall, wall); b.Box(new Vector3(-.04f, 0, -.04f), new Vector3(W + .04f, .4f, D + .04f), KC.Kate, KC.Muur, false); // sokliriba
            for (int f = 0; f < fl; f++)
            {   // aknad igal korrusel igal küljel (eest: ukse kõrval), korruse vöö
                float y = f * KORRUS + 1.1f; if (f > 0) b.Box(new Vector3(-.06f, f * KORRUS - .08f, -.06f), new Vector3(W + .06f, f * KORRUS + .08f, D + .06f), KC.Kate, KC.Kate, false);
                for (float x = 1; x < W - .5f; x += 2) { if (f == 0 && Mathf.Abs(x + .5f - W / 2) < 1.2f) continue; Win(b, new Vector3(x, y, -.02f), Vector3.right, Vector3.back); Win(b, new Vector3(W - x, y, D + .02f), Vector3.left, Vector3.forward); }
                for (float z = 1; z < D - .5f; z += 2) { Win(b, new Vector3(-.02f, y, D - z), Vector3.back, Vector3.left); Win(b, new Vector3(W + .02f, y, z), Vector3.forward, Vector3.right); }
            }
            // uks keskel ees, lävi tasa tänavaga (y 0)
            float dx = W / 2 - .6f; b.Quad(new Vector3(dx + 1.2f, 0, -.05f), new Vector3(dx, 0, -.05f), new Vector3(dx, 2.2f, -.05f), new Vector3(dx + 1.2f, 2.2f, -.05f), KC.Uks, -1);
            b.WalkRect(dx - .15f, -.35f, dx + 1.35f, .3f, 0); // lävi tasa (0 cm)
            b.Box(new Vector3(dx - .2f, 2.2f, -.5f), new Vector3(dx + 1.4f, 2.32f, 0), roof, roof, false); // varikatus
            if (torn)
            {   // telkkatus (püramiid) + räästas
                b.Box(new Vector3(-.3f, H, -.3f), new Vector3(W + .3f, H + .15f, D + .3f), roof, roof, false);
                var a = new Vector3(-.3f, H + .15f, -.3f); var bb = new Vector3(W + .3f, H + .15f, -.3f); var c = new Vector3(W + .3f, H + .15f, D + .3f); var d = new Vector3(-.3f, H + .15f, D + .3f); var tp = new Vector3(W / 2, H + .15f + W * .9f, D / 2);
                b.Tri(a, bb, tp, roof); b.Tri(bb, c, tp, roof); b.Tri(c, d, tp, roof); b.Tri(d, a, tp, roof); b.Ball(tp + Vector3.up * .15f, new Vector3(.18f, .18f, .18f), 6, KC.LillKollane);
            }
            else
            {   // viilkatus harjaga piki pikemat külge
                bool alongZ = D >= W; float span = alongZ ? W : D, len = alongZ ? D : W, rh = span * .5f, o = .35f;
                System.Func<float, float, float, Vector3> R = (s, l, h) => alongZ ? new Vector3(s, h, l) : new Vector3(l, h, D - s); // pööre, mitte peegel (esikülg jääb välja)
                b.Quad(R(-o, -o, H - .15f), R(-o, len + o, H - .15f), R(span / 2, len + o, H + rh), R(span / 2, -o, H + rh), roof);
                b.Quad(R(span + o, len + o, H - .15f), R(span + o, -o, H - .15f), R(span / 2, -o, H + rh), R(span / 2, len + o, H + rh), roof);
                b.Quad(R(-o, len + o, H - .15f), R(-o, -o, H - .15f), R(span / 2, -o, H + rh), R(span / 2, len + o, H + rh), roof); b.Quad(R(span + o, -o, H - .15f), R(span + o, len + o, H - .15f), R(span / 2, len + o, H + rh), R(span / 2, -o, H + rh), roof); // räästa alune
                b.Tri(R(span, 0, H), R(0, 0, H), R(span / 2, 0, H + rh - .1f), wall); b.Tri(R(0, len, H), R(span, len, H), R(span / 2, len, H + rh - .1f), wall);
                b.Box(alongZ ? new Vector3(W * .7f, H + rh * .4f, D * .6f) : new Vector3(W * .6f, H + rh * .4f, D * .7f), alongZ ? new Vector3(W * .7f + .6f, H + rh + .6f, D * .6f + .6f) : new Vector3(W * .6f + .6f, H + rh + .6f, D * .7f + .6f), KC.Kate, KC.Muur, false); // korsten
            }
        }
        static void Win(KB b, Vector3 p, Vector3 along, Vector3 outN)
        {   // aken 1 × 1,1 m + aknalaud
            var a = p - along * .5f; var c = p + along * .5f; b.Quad(c, a, a + Vector3.up * 1.1f, c + Vector3.up * 1.1f, KC.Aken, -1);
            var lo = a - Vector3.up * .08f + outN * .0f; var l1 = Vector3.Min(lo, c + outN * .14f - Vector3.up * .02f); var l2 = Vector3.Max(lo, c + outN * .14f - Vector3.up * .02f); b.Box(new Vector3(l1.x - .05f, l1.y, l1.z), new Vector3(l2.x + .05f, l2.y + .02f, l2.z), KC.Kate, KC.Kate, false);
        }
        static void Varvid(KB b)
        {
            for (int i = 0; i < 8; i++) b.Box(new Vector3(i * 2 + .2f, 0, 0), new Vector3(i * 2 + 1.8f, 1.6f, 1.6f), (KC)((int)KC.Krohv0 + i), (KC)((int)KC.Krohv0 + i));
            for (int i = 0; i < 6; i++) b.Box(new Vector3(i * 2 + 2.2f, 0, 2.2f), new Vector3(i * 2 + 3.8f, 1.6f, 3.8f), (KC)((int)KC.Katus0 + i), (KC)((int)KC.Katus0 + i));
        }

        // ---------- müür, sild ----------
        static void Muur(KB b, float L, float h)
        {
            float th = h > 1.5f ? .6f : .4f; b.Box(new Vector3(0, -.3f, 0), new Vector3(L, h - .1f, th), KC.Kate, KC.Muur);
            b.Box(new Vector3(-.03f, h - .1f, -.05f), new Vector3(L + .03f, h, th + .05f), KC.Kate, KC.Kate);
        }
        static void Sild(KB b, float L)
        {
            float x0 = (4 - TREPP_W) / 2 - .3f, x1 = 4 - x0; int n = Mathf.RoundToInt(L);
            for (int i = 0; i < n; i++)
            {   // tekk + kaar (alt kaarjas, ots tasa maaga)
                float za = i * L / n, zb = (i + 1) * L / n, zm = (za + zb) / 2; float k = 1 - Mathf.Pow((zm - L / 2) / (L / 2), 2); float under = -.5f - (1 - k) * 2.2f;
                b.Box(new Vector3(x0, under, za), new Vector3(x1, 0, zb), KC.Aste, KC.AsteKylg);
            }
            b.WalkRect(x0 + .3f, 0, x1 - .3f, L, 0); Parapet(b, x0, 0, x0 + .3f, L, 0); Parapet(b, x1 - .3f, 0, x1, L, 0);
            b.Box(new Vector3(x0 - .2f, -3, -.6f), new Vector3(x1 + .2f, -.3f, 0), KC.Muur, KC.Muur); b.Box(new Vector3(x0 - .2f, -3, L), new Vector3(x1 + .2f, -.3f, L + .6f), KC.Muur, KC.Muur); // tugipadjad
        }

        /// kaldtee: tänavakivist kald 0 → rise (otstes 0,4 m tasa – ühendus naabriga ilma astmeta), all tugimüür, +x küljel kivirinnatis (kaldu)
        static void Kaldtee(KB b, float L, float rise)
        {
            float xr = 3.7f, zA = .4f, zB = L - .4f; System.Func<float, float> Y = z => rise * Mathf.Clamp01((z - zA) / (zB - zA));
            var zs = new List<float> { 0, zA }; for (float z = zA + 2; z < zB - .01f; z += 2) zs.Add(z); zs.Add(zB); zs.Add(L);
            for (int i = 0; i + 1 < zs.Count; i++)
            {
                float z0 = zs[i], z1 = zs[i + 1], y0 = Y(z0), y1 = Y(z1);
                QuadF(b, new Vector3(0, y0, z0), new Vector3(0, y1, z1), new Vector3(4, y1, z1), new Vector3(4, y0, z0), Vector3.up, KC.Tanav);
                b.Walk(new Vector3(0, y0, z0), new Vector3(xr, y0, z0), new Vector3(xr, y1, z1), new Vector3(0, y1, z1));
                QuadF(b, new Vector3(0, -.3f, z0), new Vector3(0, y0, z0), new Vector3(0, y1, z1), new Vector3(0, -.3f, z1), Vector3.left, KC.Muur);
                QuadF(b, new Vector3(4.07f, -.3f, z0), new Vector3(4.07f, y0 + RINN, z0), new Vector3(4.07f, y1 + RINN, z1), new Vector3(4.07f, -.3f, z1), Vector3.right, KC.Muur);
                QuadF(b, new Vector3(xr, y0, z0), new Vector3(xr, y0 + RINN, z0), new Vector3(xr, y1 + RINN, z1), new Vector3(xr, y1, z1), Vector3.left, KC.Muur);
                QuadF(b, new Vector3(xr - .04f, y0 + RINN, z0), new Vector3(xr - .04f, y1 + RINN, z1), new Vector3(4.07f, y1 + RINN, z1), new Vector3(4.07f, y0 + RINN, z0), Vector3.up, KC.Kate);
                b.ColBox(new Vector3(xr, Mathf.Min(y0, y1), z0), new Vector3(4.07f, Mathf.Max(y0, y1) + RINN, z1)); b.ColBox(new Vector3(0, -.3f, z0), new Vector3(4, Mathf.Min(y0, y1), z1));
            }
            QuadF(b, new Vector3(0, -.3f, L), new Vector3(0, rise, L), new Vector3(4.07f, rise, L), new Vector3(4.07f, -.3f, L), Vector3.forward, KC.Muur);
            QuadF(b, new Vector3(xr, RINN, 0), new Vector3(xr, 0, 0), new Vector3(4.07f, 0, 0), new Vector3(4.07f, RINN, 0), Vector3.back, KC.Muur);
            QuadF(b, new Vector3(xr, rise, L), new Vector3(xr, rise + RINN, L), new Vector3(4.07f, rise + RINN, L), new Vector3(4.07f, rise, L), Vector3.forward, KC.Muur);
        }
        /// Vanapuu: jäme tüvi, juured kividel, suured roosad võrad (+ mõni roheline), ~14 m
        // ---------- O-260 avastussaare klotsid ----------
        /// nelinurk, mille esikülg on alati outDir poole (uutes osades: pole keerdumisvigu)
        public static void QuadF(KB b, Vector3 a, Vector3 c1, Vector3 c2, Vector3 d, Vector3 outDir, KC k, float tile = 2f)
        {
            if (Vector3.Dot(Vector3.Cross(c1 - a, d - a), outDir) < 0) b.Quad(a, d, c2, c1, k, tile); else b.Quad(a, c1, c2, d, k, tile);
        }
        static void TriF(KB b, Vector3 a, Vector3 c1, Vector3 c2, Vector3 outDir, KC k) { if (Vector3.Dot(Vector3.Cross(c1 - a, c2 - a), outDir) < 0) b.Tri(a, c2, c1, k); else b.Tri(a, c1, c2, k); }
        /// nelikantne „köis“/palk p0 → p1 (paksus 2r)
        static void Beam(KB b, Vector3 p0, Vector3 p1, float r, KC k)
        {
            var u = (p1 - p0).normalized; var s1 = Vector3.Cross(u, Mathf.Abs(u.y) > .9f ? Vector3.right : Vector3.up).normalized * r; var t1 = Vector3.Cross(u, s1).normalized * r;
            var o = new[] { s1 + t1, -s1 + t1, -s1 - t1, s1 - t1 };
            for (int i = 0; i < 4; i++) { var a = o[i]; var c = o[(i + 1) % 4]; QuadF(b, p0 + a, p1 + a, p1 + c, p0 + c, a + c, k, -1); }
        }
        /// kõnniketas (ring ketas kiviplaadil), fänn 4-nurkadest
        static void WalkDisc(KB b, Vector3 c, float r, int seg = 10)
        {
            for (int i = 0; i < seg; i++) { float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg, am = (a0 + a1) / 2; System.Func<float, Vector3> P = a => c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); b.Walk(c, P(a0), P(am), P(a1)); }
        }
        /// laugjas rohunõlv: profiil smoothstep (alt ja ülevalt tasa), muru, küljed ja tagakülg kaljust (naabri sees peidus)
        static void Nolv(KB b, float W, float L, float rise)
        {
            int nz = Mathf.CeilToInt(L); System.Func<float, float> Y = z => { float t = Mathf.Clamp01(z / L); return rise * t * t * (3 - 2 * t); };
            for (int i = 0; i < nz; i++)
            {
                float z0 = i * L / nz, z1 = (i + 1) * L / nz, y0 = Y(z0), y1 = Y(z1);
                for (float x = 0; x < W - .01f; x += 2) { float xa = x, xb = Mathf.Min(W, x + 2); QuadF(b, new Vector3(xa, y0, z0), new Vector3(xa, y1, z1), new Vector3(xb, y1, z1), new Vector3(xb, y0, z0), Vector3.up, (i * 3 + (int)x) % 9 == 4 ? KC.MuruLill : KC.Muru); b.Walk(new Vector3(xa, y0, z0), new Vector3(xb, y0, z0), new Vector3(xb, y1, z1), new Vector3(xa, y1, z1)); }
                if (y1 > .01f) { QuadF(b, new Vector3(0, -.3f, z0), new Vector3(0, y0, z0), new Vector3(0, y1, z1), new Vector3(0, -.3f, z1), Vector3.left, KC.Kalju); QuadF(b, new Vector3(W, -.3f, z0), new Vector3(W, y0, z0), new Vector3(W, y1, z1), new Vector3(W, -.3f, z1), Vector3.right, KC.Kalju); }
            }
            QuadF(b, new Vector3(0, -.3f, L), new Vector3(0, rise, L), new Vector3(W, rise, L), new Vector3(W, -.3f, L), Vector3.forward, KC.Kalju);
            // kivid ja põõsad nõlval (ääres, kõnniteed ei sulge)
            for (int i = 0; i < (W > 5 ? 4 : 2); i++)
            {
                float z = L * (.2f + .6f * Hash(7, i, 1)), x = i % 2 == 0 ? .5f + Hash(7, i, 2) * .5f : W - .5f - Hash(7, i, 2) * .5f; var p = new Vector3(x, Y(z), z);
                if (i % 2 == 0) b.Ball(p + Vector3.up * .05f, new Vector3(.45f, .3f, .4f), 7, KC.Kalju2); else Poosas(b, p, i % 4 == 1 ? 1 : 0);
            }
        }
        /// astmekivid: vesi + liivapõhi, 7 lamedat kivi siksakis (kõnniketas r 0,62 – kõrvuti kettad kattuvad, Klotsu kõnnib üle)
        static void Astmekivid(KB b)
        {
            b.Box(new Vector3(0, -1.6f, 0), new Vector3(4, -1.2f, 8), KC.Liiv, KC.Kalju, false);
            int n = 7; for (int i = 0; i < n; i++)
            {
                float z = .45f + i * (8 - .9f) / (n - 1), x = i == 0 || i == n - 1 ? 2 : 2 + (i % 2 == 0 ? .2f : -.2f) + (Hash(3, i, 4) - .5f) * .1f, y = i == 0 || i == n - 1 ? 0 : (Hash(3, i, 5) - .5f) * .08f;
                var c = new Vector3(x, y, z); b.Cyl(c - Vector3.up * 1.25f, .7f, 1.25f, 9, i % 2 == 0 ? KC.Kalju : KC.Kalju2, KC.Kalju3, true);
                b.Ball(c - Vector3.up * .5f, new Vector3(.8f, .45f, .75f), 7, KC.Kalju2); WalkDisc(b, c, .7f);
            }
            for (int i = 0; i < 5; i++) b.Ball(new Vector3(.3f + Hash(4, i, 1) * 3.4f, -1.2f, .5f + i * 1.7f), new Vector3(.3f, .2f, .3f), 6, KC.Kalju3); // põhjakivid
            Water(b, new Vector3(0, -.45f, 0), new Vector3(4, -.45f, 8));
        }
        /// rippsild: otsas 0,6 m kivimadal + postid (part sees), lauad vajuvad parabooliga, 2 köit käsipuuks + võrk; kõnnipind lõikude kaupa, köite põrge ei lase maha kukkuda
        static void Rippsild(KB b, float L, float sag)
        {
            float x0 = 1.3f, x1 = 2.7f, E = .6f, S = L - 2 * E; System.Func<float, float> Y = z => { float u = Mathf.Clamp01((z - E) / S); return -sag * 4 * u * (1 - u); };
            foreach (var ze in new[] { 0f, L - E })
            {
                b.Box(new Vector3(.8f, -1.2f, ze), new Vector3(3.2f, 0, ze + E), KC.Kalju3, KC.Kalju); b.WalkRect(.8f, ze, 3.2f, ze + E, 0);
                foreach (var xp in new[] { x0 - .25f, x1 + .25f }) b.Cyl(new Vector3(xp, 0, ze == 0 ? E - .1f : ze + .1f), .13f, 1.3f, 7, KC.PuitTume, KC.PuitTume, true);
            }
            int n = Mathf.RoundToInt(S / .35f); for (int i = 0; i < n; i++) { float za = E + i * S / n + .02f, zb = E + (i + 1) * S / n - .03f, y = Y((za + zb) / 2); b.Box(new Vector3(x0 - .05f, y - .07f, za), new Vector3(x1 + .05f, y, zb), i % 3 == 0 ? KC.PuitTume : KC.Puit, KC.PuitTume, false, true); }
            int seg = Mathf.RoundToInt(S); float rail = .95f;
            for (int i = 0; i < seg; i++)
            {
                float za = E + i * S / seg, zb = E + (i + 1) * S / seg, ya = Y(za), yb = Y(zb);
                b.Walk(new Vector3(x0, ya, za), new Vector3(x1, ya, za), new Vector3(x1, yb, zb), new Vector3(x0, yb, zb));
                foreach (var xr in new[] { x0 - .2f, x1 + .2f })
                {
                    float ra = ya * .55f + rail, rb = yb * .55f + rail; // käsipuu vajub vähem kui tekk
                    Beam(b, new Vector3(xr, ra, za), new Vector3(xr, rb, zb), .03f, KC.Koor);
                    Beam(b, new Vector3(xr, yb, zb), new Vector3(xr, rb, zb), .015f, KC.Koor);
                    b.ColBox(new Vector3(xr - .08f, Mathf.Min(ya, yb) - .1f, za), new Vector3(xr + .08f, Mathf.Max(ra, rb), zb));
                }
            }
        }
        /// kivisammas: muru pealt (y 0), all kihiline kalju aheneb 10 m sügavusele, ripuvad kivid
        static void Kivisammas(KB b)
        {
            b.Box(new Vector3(0, -.4f, 0), new Vector3(6, 0, 6), KC.Muru, KC.Kalju3); b.WalkRect(0, 0, 6, 6, 0);
            var on = new bool[6, 6]; for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++) on[i, j] = !((i == 0 || i == 5) && (j == 0 || j == 5));
            Kaljupohi(b, on, 1, -.4f, 10, Vector3.zero, 9, 10);
            for (int i = 0; i < 3; i++) { float a = i * 2.1f; Poosas(b, new Vector3(3 + Mathf.Cos(a) * 2.2f, 0, 3 + Mathf.Sin(a) * 2.2f), i == 1 ? 1 : 0); }
        }
        /// koopasuu (disainilõim 24.11: suu kaljunõlva sees): ümar kaljumass suurtest pehmetest kividest, peal muru ja sammal, kaarjas suu,
        /// tunnel 5 m tumedate seintega, kristallide kuma paistab seest; põrge kastidega (nähtamatu), kõnd ainult sees
        static void Koobas(KB b)
        {
            float a0 = 2.7f, a1 = 5.3f, D = 5.4f, Hc = 2.7f;
            b.ColBox(new Vector3(-.6f, 0, 0), new Vector3(a0, 3.6f, 6)); b.ColBox(new Vector3(a1, 0, 0), new Vector3(8.6f, 3.6f, 6)); b.ColBox(new Vector3(a0, 0, D), new Vector3(a1, 3.6f, 6.6f));
            // sisepinnad (tunnel)
            QuadF(b, new Vector3(a0, 0, 0), new Vector3(a0, Hc, 0), new Vector3(a0, Hc, D), new Vector3(a0, 0, D), Vector3.right, KC.Kalju2);
            QuadF(b, new Vector3(a1, 0, 0), new Vector3(a1, Hc, 0), new Vector3(a1, Hc, D), new Vector3(a1, 0, D), Vector3.left, KC.Kalju2);
            QuadF(b, new Vector3(a0, Hc, 0), new Vector3(a1, Hc, 0), new Vector3(a1, Hc, 1.5f), new Vector3(a0, Hc, 1.5f), Vector3.down, KC.Kalju2); QuadF(b, new Vector3(a0, Hc, 1.5f), new Vector3(a1, Hc, 1.5f), new Vector3(a1, Hc, D), new Vector3(a0, Hc, D), Vector3.down, KC.Must);
            QuadF(b, new Vector3(a0, 0, D), new Vector3(a0, Hc, D), new Vector3(a1, Hc, D), new Vector3(a1, 0, D), Vector3.back, KC.Must);
            b.Box(new Vector3(a0, -.3f, 0), new Vector3(a1, 0, D), KC.Rada, KC.Kalju, false); b.WalkRect(a0 + .3f, -.6f, a1 - .3f, D, 0);
            // väline kaljumass (pehmed kerad, ei ulatu tunnelisse)
            b.Ball(new Vector3(.9f, 1.5f, 3f), new Vector3(1.75f, 2.1f, 3.1f), 12, KC.Kalju); b.Ball(new Vector3(7.1f, 1.5f, 3f), new Vector3(1.75f, 2.1f, 3.1f), 12, KC.Kalju3);
            b.Ball(new Vector3(4f, 1.9f, 6.1f), new Vector3(3.6f, 2.3f, 1.1f), 12, KC.Kalju); b.Ball(new Vector3(4f, 3.75f, 3.1f), new Vector3(3.9f, 1.05f, 3.0f), 12, KC.Kalju3);
            b.Ball(new Vector3(2.75f, 2.8f, .35f), new Vector3(.75f, .62f, .55f), 9, KC.Kalju2); b.Ball(new Vector3(5.25f, 2.8f, .35f), new Vector3(.75f, .62f, .55f), 9, KC.Kalju2); // kaare nurgad
            b.Ball(new Vector3(4f, 3.35f, .5f), new Vector3(1.6f, .55f, .6f), 10, KC.Kalju3);
            // muru ja sammal peal, sammal suu kohal, põõsad
            b.Ball(new Vector3(4f, 4.55f, 3.2f), new Vector3(3.2f, .55f, 2.4f), 12, KC.Muru); b.Ball(new Vector3(1.4f, 3.45f, 3.4f), new Vector3(1.1f, .4f, 2f), 9, KC.Muru); b.Ball(new Vector3(6.7f, 3.45f, 2.8f), new Vector3(1.1f, .4f, 2f), 9, KC.Muru);
            for (int i = 0; i < 5; i++) b.Ball(new Vector3(2.6f + i * .7f, 3.75f - Mathf.Abs(i - 2) * .12f, .12f + Mathf.Abs(i - 2) * .05f), new Vector3(.45f, .2f, .3f), 7, i % 2 == 0 ? KC.Muru : KC.LehtTume);
            Poosas(b, new Vector3(1.2f, 3.6f, 4.2f), 0); Poosas(b, new Vector3(6.8f, 3.6f, 1.8f), 1); Poosas(b, new Vector3(.6f, 0, -.2f), 2);
            for (int i = 0; i < 5; i++) { var p = new Vector3(i < 2 ? .9f + i * 1.2f : 5.7f + (i - 2) * .9f, 0, -.25f + U.Hash(i, 2, 6) * .25f); b.Ball(p + Vector3.up * .2f, new Vector3(.5f, .4f, .45f), 8, i % 2 == 0 ? KC.Kalju2 : KC.Kalju3); }
            // kristallid: kumav rühm sügavamal (paistab suust), väiksemad seinte ääres
            for (int i = 0; i < 7; i++) { float z = 1.4f + i * .55f, x = i % 2 == 0 ? a0 + .12f : a1 - .42f, h = .3f + U.Hash(i, 5, 1) * .5f; b.Glass(new Vector3(x, 0, z), new Vector3(x + .3f, h, z + .22f)); }
            foreach (var cx in new[] { 3.4f, 3.9f, 4.4f }) b.Glass(new Vector3(cx, 0, D - .6f), new Vector3(cx + .35f, .7f + U.Hash((int)(cx * 10), 7, 1) * .8f, D - .3f));
        }
        static void KaljupohiNaidis(KB b)
        {
            int n = 8; var on = new bool[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { float dx = i - 3.5f, dz = j - 3.5f; on[i, j] = dx * dx + dz * dz < 16.5f; }
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (on[i, j]) { b.Box(new Vector3(i * 2, -.4f, j * 2), new Vector3(i * 2 + 2, 0, j * 2 + 2), KC.Muru, KC.Kalju3); b.WalkRect(i * 2, j * 2, i * 2 + 2, j * 2 + 2, 0); }
            Kaljupohi(b, on, 2, -.4f, 18, Vector3.zero, 21);
        }
        /// saare alune kaljupõhi (taevasaar, O-205; disainilõim 24.11: orgaaniline, mitte 2 m astmed): lahtrite on[,] välisjoon → silutud (Chaikin) + müra,
        /// rõngad keskpunkti poole (profiil: püstine sein, väike pung, siis ümar ahenev põhi kuni maxD), 4 laia eri paksusega kihti lainelise piiriga,
        /// karniisid tükati, harvad eri suurusega ripuvad kivid, ülal rohune üleulatuv serv + luuderohi. top = alumise pinna algus (nt −3), o = nihe
        public static void Kaljupohi(KB b, bool[,] on, float cs, float top, float maxD, Vector3 o, int seed, float exactD = -1)
        {
            foreach (var loop in Outline(on, cs, o))
            {
                if (loop.Count < 8) continue;
                var L = loop; for (int it = 0; it < 3; it++) { var q = new List<Vector3>(); for (int i = 0; i < L.Count; i++) { var p0 = L[i]; var p1 = L[(i + 1) % L.Count]; q.Add(Vector3.Lerp(p0, p1, .25f)); q.Add(Vector3.Lerp(p0, p1, .75f)); } L = q; } // 3 × Chaikin
                KaljuRing(b, L, top, maxD, seed, exactD, true, .45f);
            }
        }
        /// kaljupõhi ühe (vastupäeva, x-z) välisjoone alla: L = joone punktid (kõrgus top), lip = rohune serv ülal, topNoise = ülemise rõnga müra (0 = täpselt joonel, nt saare maapinna serv)
        public static void KaljuRing(KB b, List<Vector3> L, float top, float maxD, int seed, float exactD, bool lipOn, float topNoise)
        {
            {
                var R = new List<Vector3>(); float acc = 0, step = 1.2f; R.Add(L[0]);
                for (int i = 1; i <= L.Count; i++) { var p0 = L[i - 1]; var p1 = L[i % L.Count]; float d = Vector3.Distance(p0, p1); while (acc + d >= step) { float t = (step - acc) / d; p0 = Vector3.Lerp(p0, p1, t); d = Vector3.Distance(p0, p1); acc = 0; R.Add(p0); } acc += d; }
                if (R.Count > 3 && Vector3.Distance(R[R.Count - 1], R[0]) < step * .5f) R.RemoveAt(R.Count - 1);
                int n = R.Count; if (n < 6) return; var C = Vector3.zero; foreach (var p in R) C += p; C /= n;
                var nrm = new Vector3[n]; for (int i = 0; i < n; i++) { var tg = R[(i + 1) % n] - R[(i + n - 1) % n]; nrm[i] = new Vector3(tg.z, 0, -tg.x).normalized; } // vastupäeva joon → (tz, −tx) = väljapoole (ka lahtedes)
                float per = n * step; System.Func<float, int, float> Wav = (s0, k) => Mathf.Sin(s0 * 6.283f / per * (2 + k % 3) + seed * 1.7f + k * 2.1f) * .5f + Mathf.Sin(s0 * 6.283f / per * (5 + k) + k * 3.3f + seed) * .3f + Mathf.Sin(s0 * .9f + k) * .2f;
                var R0 = new List<Vector3>(R); for (int i = 0; i < n; i++) { R0[i] += nrm[i] * Wav(i * step, 1) * topNoise; R[i] += nrm[i] * Wav(i * step, 1) * .45f; } // R0 = ülemine rõngas, R = sügavamad
                float rad = 0; foreach (var p in R) rad = Mathf.Max(rad, new Vector2(p.x - C.x, p.z - C.z).magnitude); float D = exactD > 0 ? exactD : Mathf.Min(maxD, Mathf.Max(3f, rad * .55f));
                // 2) profiil: (mõõt keskpunkti suhtes, sügavus 0..1); esimesed rõngad = sein
                float wallF = Mathf.Clamp(2.2f / D, .08f, .3f);
                var prof = new List<Vector2> { new Vector2(1, 0), new Vector2(1.015f, wallF * .35f), new Vector2(1.01f, wallF * .7f), new Vector2(.995f, wallF) };
                int nb = 14; for (int k = 1; k <= nb; k++) { float t = k / (float)nb; float sc = Mathf.Cos(t * Mathf.PI * .5f); prof.Add(new Vector2(.995f * Mathf.Pow(sc, .85f), wallF + (1 - wallF) * Mathf.Pow(t, 1.25f))); }
                prof[prof.Count - 1] = new Vector2(0, 1);
                int m = prof.Count; var P = new Vector3[m, n];
                // kihtide piirid (sügavus 0..1), eri paksusega; karniis = punnis rõngas tükati
                float[] band = { .16f, .43f, .55f, .82f }; KC[] BK = { KC.Kalju3, KC.Kalju, KC.Rada, KC.Kalju3, KC.Kalju2 };
                for (int j = 0; j < m; j++) for (int i = 0; i < n; i++)
                    {
                        var rp = (j == 0 ? R0[i] : R[i]) - C; float sc = prof[j].x, dp = prof[j].y; float wob = 1 + (j > 0 && j < m - 1 ? Wav(i * step + j * 7, j + 3) * .05f : 0);
                        float lip = 0; foreach (var bd in band) if (Mathf.Abs(dp - bd) < .035f && Wav(i * step, 11 + (int)(bd * 10)) > .25f) lip = .35f;
                        var hp = C + rp * sc * wob + (sc > .2f ? nrm[i] * lip : Vector3.zero); P[j, i] = new Vector3(hp.x, top - dp * D + (j == 0 ? 0 : Wav(i * step, j) * .25f), hp.z);
                    }
                // 3) pinnad sujuvate normaalidega
                System.Func<int, int, Vector3> Nm = (j, i) => { var a = P[j, (i + 1) % n] - P[j, (i + n - 1) % n]; var d = P[Mathf.Min(m - 1, j + 1), i] - P[Mathf.Max(0, j - 1), i]; return Vector3.Cross(a, d).normalized; }; // mööda joont × alla = väljapoole
                var N = new Vector3[m, n]; for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) N[j, i] = j == m - 1 ? Vector3.down : Nm(j, i);
                for (int j = 0; j + 1 < m; j++)
                {
                    float dm = (prof[j].y + prof[j + 1].y) / 2;
                    for (int i = 0; i < n; i++)
                    {
                        int i1 = (i + 1) % n; float wv = Wav(i * step, 21) * .05f; int bi = 0; foreach (var bd in band) if (dm + wv > bd) bi++;
                        var k = BK[bi]; Vector3 a = P[j, i], c1 = P[j, i1], c2 = P[j + 1, i1], d = P[j + 1, i];
                        // UV maailmaruumis (ei veni): sein = kaare pikkus × mõõt ja kõrgus, lame põhi = x/z; lahtri piires (algus nihutatud täisarvu võrra)
                        const float T = 3.5f; bool flat = Mathf.Abs((N[j, i] + N[j + 1, i1]).normalized.y) > .7f;
                        var uv = new Vector2[4]; var pts = new[] { a, c1, c2, d }; var sj = new[] { prof[j].x, prof[j].x, prof[j + 1].x, prof[j + 1].x }; var si = new[] { i, i + 1, i + 1, i };
                        for (int q = 0; q < 4; q++) uv[q] = flat ? new Vector2(pts[q].x / T, pts[q].z / T) : new Vector2(si[q] * step * Mathf.Max(.15f, sj[q]) / T, pts[q].y / T);
                        float mu = Mathf.Min(Mathf.Min(uv[0].x, uv[1].x), Mathf.Min(uv[2].x, uv[3].x)), mv = Mathf.Min(Mathf.Min(uv[0].y, uv[1].y), Mathf.Min(uv[2].y, uv[3].y)); var bu = new Vector2(Mathf.Floor(mu), Mathf.Floor(mv));
                        for (int q = 0; q < 4; q++) { uv[q] -= bu; uv[q].x = Mathf.Min(uv[q].x, 1); uv[q].y = Mathf.Min(uv[q].y, 1); }
                        b.QuadNU(a, c1, c2, d, N[j, i], N[j, i1], N[j + 1, i1], N[j + 1, i], k, uv[0], uv[1], uv[2], uv[3]);
                    }
                }
                // 4) ülal rohune üleulatuv serv + luuderohi
                for (int i = 0; i < (lipOn ? n : 0); i++)
                {
                    int i1 = (i + 1) % n; var a = R0[i] + nrm[i] * .3f; var c = R0[i1] + nrm[i1] * .3f; float y0 = top + .05f, y1 = top - .45f;
                    QuadF(b, new Vector3(R0[i].x, y0, R0[i].z), new Vector3(a.x, y0, a.z), new Vector3(c.x, y0, c.z), new Vector3(R0[i1].x, y0, R0[i1].z), Vector3.up, KC.Muru, -1);
                    QuadF(b, new Vector3(a.x, y1, a.z), new Vector3(a.x, y0, a.z), new Vector3(c.x, y0, c.z), new Vector3(c.x, y1, c.z), nrm[i] + nrm[i1], KC.Muru, -1);
                    QuadF(b, new Vector3(R0[i].x, y1 + .02f, R0[i].z), new Vector3(a.x, y1, a.z), new Vector3(c.x, y1, c.z), new Vector3(R0[i1].x, y1 + .02f, R0[i1].z), Vector3.down, KC.LehtTume, -1);
                    if (Wav(i * step, 31) > .45f && i % 2 == 0)
                    {   // luuderohi: rippuv riba 1,5–4 m
                        float h = 1.5f + (Wav(i * step, 33) * .5f + .5f) * 2.5f; var e0 = P[1, i] + nrm[i] * .38f; var e1 = P[1, i1] + nrm[i1] * .38f;
                        QuadF(b, new Vector3(a.x, y1 - h, a.z) + nrm[i] * .08f, new Vector3(a.x, y1, a.z), new Vector3(c.x, y1, c.z), new Vector3(c.x, y1 - h * .7f, c.z) + nrm[i1] * .08f, nrm[i], KC.Leht, -1);
                    }
                }
                // 5) harvad ripuvad kivid (põhja keskosas, eri suurusega)
                int nr = Mathf.Clamp((int)(rad / 6), 2, 9);
                for (int s2 = 0; s2 < nr; s2++)
                {
                    float ang = U.Hash(s2, seed, 51) * 6.283f, fr = .15f + U.Hash(s2, seed, 52) * .5f; int j = Mathf.Clamp((int)((1 - fr) * (m - 1)), 5, m - 2); int i = (int)(ang / 6.283f * n) % n;
                    var c0 = Vector3.Lerp(P[j, i], P[j + 1, (i + 1) % n], .5f); c0.y += .3f; float h = 1.5f + U.Hash(s2, seed, 53) * (2 + rad * .08f), r = .6f + h * .22f; var tip = c0 + Vector3.down * h + new Vector3(U.Hash(s2, 1, 54) - .5f, 0, U.Hash(s2, 2, 54) - .5f) * h * .2f;
                    for (int k = 0; k < 7; k++) { float q0 = k * 6.283f / 7, q1 = (k + 1) * 6.283f / 7; var p0 = c0 + new Vector3(Mathf.Cos(q0) * r, 0, Mathf.Sin(q0) * r); var p1 = c0 + new Vector3(Mathf.Cos(q1) * r, 0, Mathf.Sin(q1) * r); TriF(b, p0, p1, tip, (p0 + p1) / 2 - c0, s2 % 2 == 0 ? KC.Kalju2 : KC.Kalju); }
                }
            }
        }
        /// lahtrite välisjooned (sisemised augud välja jäetud): nurgapunktid, vastupäeva (x-z)
        static List<List<Vector3>> Outline(bool[,] on, float cs, Vector3 o)
        {
            var res = new List<List<Vector3>>(); foreach (var lp in OutlineIdx(on)) { var pts = new List<Vector3>(); foreach (var c in lp) pts.Add(o + new Vector3(c.x * cs, 0, c.y * cs)); res.Add(pts); }
            return res;
        }
        /// sama nurgaindeksitena (i, j = lahtrite nurk)
        public static List<List<Vector2Int>> OutlineIdx(bool[,] on)
        {
            int nx = on.GetLength(0), nz = on.GetLength(1); System.Func<int, int, bool> In = (i, j) => i >= 0 && j >= 0 && i < nx && j < nz && on[i, j];
            var nxt = new Dictionary<long, long>(); System.Func<int, int, long> K = (x, z) => (long)x * 100000 + z;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                {
                    if (!on[i, j]) continue;
                    if (!In(i, j - 1)) nxt[K(i, j)] = K(i + 1, j); if (!In(i + 1, j)) nxt[K(i + 1, j)] = K(i + 1, j + 1);
                    if (!In(i, j + 1)) nxt[K(i + 1, j + 1)] = K(i, j + 1); if (!In(i - 1, j)) nxt[K(i, j + 1)] = K(i, j);
                }
            var res = new List<List<Vector2Int>>(); var seen = new HashSet<long>();
            foreach (var st in new List<long>(nxt.Keys))
            {
                if (seen.Contains(st)) continue; var pts = new List<Vector2Int>(); long cur = st; int guard = 0;
                while (!seen.Contains(cur) && nxt.ContainsKey(cur) && guard++ < 200000) { seen.Add(cur); pts.Add(new Vector2Int((int)(cur / 100000), (int)(cur % 100000))); cur = nxt[cur]; }
                long area = 0; for (int i = 0; i < pts.Count; i++) { var a = pts[i]; var c = pts[(i + 1) % pts.Count]; area += (long)a.x * c.y - (long)c.x * a.y; }
                if (area > 0 && pts.Count >= 4) res.Add(pts); // välisjoon; augud (päripäeva) välja
            }
            return res;
        }

        static void Vanapuu(KB b)
        {
            var c = new Vector3(4, 0, 4);
            for (int i = 0; i < 7; i++) { float a = i * Mathf.PI * 2 / 7 + .3f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); b.Ball(c + d * 2.6f + Vector3.up * .15f, new Vector3(.7f, .45f, .6f), 7, i % 2 == 0 ? KC.Kalju2 : KC.Kalju); b.Ball(c + d * 1.5f + Vector3.up * .35f, new Vector3(.75f, .45f, .75f), 7, KC.Koor); }
            b.Cyl(c, 1.15f, 6.5f, 12, KC.Koor, KC.Koor, true); b.Cyl(c + Vector3.up * 6.4f, .8f, 1.6f, 10, KC.Koor, KC.Koor);
            var lk = new[] { KC.LehtRoosa, KC.LehtRoosa, KC.Leht, KC.LehtRoosa, KC.LehtRoosa, KC.Leht, KC.LehtRoosa };
            var off = new[] { new Vector3(0, 10.2f, 0), new Vector3(2.4f, 9f, .8f), new Vector3(-2.2f, 9.1f, -1.2f), new Vector3(.6f, 9.4f, -2.6f), new Vector3(-1f, 9.5f, 2.5f), new Vector3(1.6f, 11.6f, 1.4f), new Vector3(-.6f, 12.3f, -.4f) };
            var rr = new[] { 3.6f, 2.6f, 2.4f, 2.4f, 2.5f, 2f, 1.9f };
            for (int i = 0; i < off.Length; i++) b.Ball(c + off[i], new Vector3(rr[i], rr[i] * .82f, rr[i]), 11, lk[i]);
        }

        // ---------- kalju ----------
        /// kaljuplokk: rock = millised küljed on kaljud (bitid 1 = −z ees, 2 = +x, 4 = +z, 8 = −x), muud küljed sirged (sees naabriga); pealt muru
        static void Kalju(KB b, int rock, int seed)
        {
            b.Box(new Vector3(0, 0, 0), new Vector3(4, 3, 4), KC.Muru, KC.Kalju); b.WalkRect(0, 0, 4, 4, 3);
            for (int s = 0; s < 4; s++)
            {
                if ((rock & (1 << s)) == 0) continue;
                for (int i = 0; i < 5; i++)
                {   // kaljukühmud: ebakorrapärased kastid seina ees (üks materjal, pole jooni)
                    float h = Hash(seed, s, i); float a = .3f + h * 3.2f, w = .5f + Hash(seed, s, i + 9) * .9f, y0 = Hash(seed, s, i + 17) * 1.6f, y1 = Mathf.Min(3.05f, y0 + .8f + Hash(seed, s, i + 23) * 1.4f), dpt = .12f + Hash(seed, s, i + 31) * .25f;
                    Vector3 lo, hi; switch (s) { case 0: lo = new Vector3(a, y0, -dpt); hi = new Vector3(Mathf.Min(4, a + w), y1, 0); break; case 1: lo = new Vector3(4, y0, a); hi = new Vector3(4 + dpt, y1, Mathf.Min(4, a + w)); break; case 2: lo = new Vector3(a, y0, 4); hi = new Vector3(Mathf.Min(4, a + w), y1, 4 + dpt); break; default: lo = new Vector3(-dpt, y0, a); hi = new Vector3(0, y1, Mathf.Min(4, a + w)); break; }
                    b.Box(lo, hi, KC.Kalju3, i % 2 == 0 ? KC.Kalju : KC.Kalju2, false);
                }
                // muruserv üle kalju ääre
                switch (s) { case 0: b.Box(new Vector3(0, 2.9f, -.15f), new Vector3(4, 3.02f, 0), KC.Muru, KC.Muru, false); break; case 1: b.Box(new Vector3(4, 2.9f, 0), new Vector3(4.15f, 3.02f, 4), KC.Muru, KC.Muru, false); break; case 2: b.Box(new Vector3(0, 2.9f, 4), new Vector3(4, 3.02f, 4.15f), KC.Muru, KC.Muru, false); break; default: b.Box(new Vector3(-.15f, 2.9f, 0), new Vector3(0, 3.02f, 4), KC.Muru, KC.Muru, false); break; }
            }
        }
        static float Hash(int a, int b, int c) { return U.Hash(a * 7 + 3, b * 13 + c, 59); }

        // ---------- kai ----------
        static void Kai(KB b)
        {
            b.Box(new Vector3(0, -2.5f, 0), new Vector3(4, -.4f, 8), KC.Kai, KC.Kai); // kivipier
            for (int i = 0; i < 8; i++) b.Box(new Vector3(.05f, -.4f, i + .02f), new Vector3(3.95f, 0, i + .98f), KC.Puit, KC.PuitTume); // laudtekk
            b.WalkRect(0, 0, 4, 8, 0);
            foreach (var p in new[] { new Vector3(.3f, 0, 7.6f), new Vector3(3.7f, 0, 7.6f), new Vector3(3.7f, 0, 4) }) b.Cyl(p, .14f, .55f, 8, KC.PuitTume, KC.PuitTume, true); // pollarid
            // paat kai kõrval (vesi −0,8)
            var c = new Vector3(5.6f, -.8f, 5); b.Box(c + new Vector3(-.8f, -.3f, -2), c + new Vector3(.8f, .35f, 2), KC.Puit, KC.Puit, false);
            b.Tri(c + new Vector3(-.8f, .35f, 2), c + new Vector3(0, .35f, 3), c + new Vector3(.8f, .35f, 2), KC.Puit); b.Quad(c + new Vector3(.8f, -.3f, 2), c + new Vector3(.8f, .35f, 2), c + new Vector3(0, .35f, 3), c + new Vector3(0, -.3f, 3), KC.PuitTume); b.Quad(c + new Vector3(0, -.3f, 3), c + new Vector3(0, .35f, 3), c + new Vector3(-.8f, .35f, 2), c + new Vector3(-.8f, -.3f, 2), KC.PuitTume);
            b.Box(c + new Vector3(-.75f, .1f, -.3f), c + new Vector3(.75f, .2f, .1f), KC.PuitTume, KC.PuitTume, false);
            Water(b, new Vector3(4, -.8f, -1), new Vector3(8, -.8f, 9));
        }

        // ---------- loodus ----------
        /// kind 0 lehtpuu, 1 roosa, 2 kuusk, 3 tume suur
        public static void Puu(KB b, Vector3 p, int kind, float s)
        {
            if (kind == 2)
            {
                b.Cyl(p, .22f * s, 1.4f * s, 6, KC.Koor, KC.Koor, true);
                for (int i = 0; i < 4; i++) { float y = (1.1f + i * 1.35f) * s, r = (1.9f - i * .4f) * s; Cone(b, p + Vector3.up * y, r, 2f * s, 8, KC.LehtTume); }
                return;
            }
            float th = kind == 3 ? 2.6f : 2.2f; b.Cyl(p, .26f * s, th * s, 7, KC.Koor, KC.Koor, true);
            var lk = kind == 1 ? KC.LehtRoosa : kind == 3 ? KC.LehtTume : KC.Leht;
            b.Ball(p + new Vector3(0, (th + 1.3f) * s, 0), new Vector3(1.8f, 1.5f, 1.8f) * s, 9, lk);
            b.Ball(p + new Vector3(.9f, (th + .8f) * s, .3f), new Vector3(1.1f, .95f, 1.1f) * s, 7, lk);
            b.Ball(p + new Vector3(-.7f, (th + .9f) * s, -.6f), new Vector3(1.1f, .95f, 1.1f) * s, 7, lk);
            b.Ball(p + new Vector3(-.2f, (th + 2.3f) * s, .4f), new Vector3(1.0f, .9f, 1.0f) * s, 7, lk);
        }
        static void Cone(KB b, Vector3 c, float r, float h, int seg, KC k)
        {
            for (int i = 0; i < seg; i++) { float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg; var p0 = c + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r); var p1 = c + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r); b.Tri(p1, p0, c + Vector3.up * h, k); b.Tri(p0, p1, c, k); }
        }
        public static void Poosas(KB b, Vector3 p, int kind)
        {
            var k = kind == 1 ? KC.PoosasRoosa : KC.Poosas;
            if (kind == 2) { b.Ball(p + Vector3.up * .7f, new Vector3(.45f, .75f, .45f), 7, KC.LehtTume); b.Ball(p + new Vector3(.35f, .5f, .1f), new Vector3(.35f, .5f, .35f), 6, KC.LehtTume); return; }
            b.Ball(p + Vector3.up * .45f, new Vector3(.75f, .5f, .7f), 8, k); b.Ball(p + new Vector3(.4f, .35f, .3f), new Vector3(.45f, .35f, .45f), 6, k); b.Ball(p + new Vector3(-.4f, .3f, -.2f), new Vector3(.45f, .32f, .45f), 6, k);
        }
        static void Lilled(KB b)
        {
            b.Box(new Vector3(0, -.3f, 0), new Vector3(4, 0, 4), KC.MuruLill, KC.Rada); b.WalkRect(0, 0, 4, 4, 0);
            for (int i = 0; i < 14; i++)
            {
                var p = new Vector3(.3f + U.Hash(i, 1, 77) * 3.4f, 0, .3f + U.Hash(i, 2, 77) * 3.4f); var k = i % 3 == 0 ? KC.LillKollane : i % 3 == 1 ? KC.Lill : KC.Aar;
                b.Cyl(p, .015f, .25f, 3, KC.Leht, KC.Leht); b.Ball(p + Vector3.up * .28f, new Vector3(.07f, .05f, .07f), 5, k);
            }
            for (int i = 0; i < 10; i++) { var p = new Vector3(.2f + U.Hash(i, 5, 78) * 3.6f, 0, .2f + U.Hash(i, 6, 78) * 3.6f); b.Ball(p + Vector3.up * .05f, new Vector3(.16f, .14f, .16f), 5, KC.Muru); }
        }
        // ---------- vesi ----------
        /// 0 meri + rand, 1 jõgi kallastega, 2 kosk 3 m
        static void Vesi(KB b, int kind)
        {
            if (kind == 0)
            {
                b.Box(new Vector3(0, -.3f, 0), new Vector3(8, 0, 3), KC.Liiv, KC.Liiv); b.WalkRect(0, 0, 8, 3, 0);
                for (int i = 0; i < 4; i++) b.Box(new Vector3(0, -.3f - i * .25f, 3 + i), new Vector3(8, -.05f - i * .25f, 4 + i), KC.Liiv, KC.Liiv, false); // rand vee alla
                Water(b, new Vector3(-2, -.45f, 3), new Vector3(10, -.45f, 12));
            }
            else if (kind == 1)
            {
                foreach (var zr in Spans(0, 8)) { b.Box(new Vector3(0, -.3f, zr.x), new Vector3(2, 0, zr.y), KC.Muru, KC.Kalju); b.Box(new Vector3(6, -.3f, zr.x), new Vector3(8, 0, zr.y), KC.Muru, KC.Kalju); b.WalkRect(0, zr.x, 2, zr.y, 0); b.WalkRect(6, zr.x, 8, zr.y, 0); }
                b.Box(new Vector3(2, -1.6f, 0), new Vector3(6, -1.2f, 8), KC.Liiv, KC.Kalju, false); b.Box(new Vector3(2, -1.2f, 0), new Vector3(2.3f, -.3f, 8), KC.Kalju, KC.Kalju); b.Box(new Vector3(5.7f, -1.2f, 0), new Vector3(6, -.3f, 8), KC.Kalju, KC.Kalju);
                for (int i = 0; i < 4; i++) b.Ball(new Vector3(2.6f + U.Hash(i, 3, 91) * 2.8f, -1.15f, 1 + i * 1.8f), new Vector3(.35f, .25f, .3f), 6, KC.Kalju2);
                Water(b, new Vector3(2.3f, -.6f, 0), new Vector3(5.7f, -.6f, 8));
            }
            else
            {   // ülal jõgi (y 3), kosk alla basseini (y 0)
                b.Box(new Vector3(0, 0, 4), new Vector3(2.3f, 3, 8), KC.Muru, KC.Kalju); b.Box(new Vector3(5.7f, 0, 4), new Vector3(8, 3, 8), KC.Muru, KC.Kalju); b.Box(new Vector3(2.3f, 0, 4.4f), new Vector3(5.7f, 2.6f, 8), KC.Kalju, KC.Kalju2);
                b.WalkRect(0, 4, 2.3f, 8, 3); b.WalkRect(5.7f, 4, 8, 8, 3);
                b.Box(new Vector3(0, -.3f, 0), new Vector3(2, 0, 4), KC.Muru, KC.Kalju); b.Box(new Vector3(6, -.3f, 0), new Vector3(8, 0, 4), KC.Muru, KC.Kalju); b.WalkRect(0, 0, 2, 4, 0); b.WalkRect(6, 0, 8, 4, 0);
                b.Box(new Vector3(2, -1.4f, 0), new Vector3(6, -1, 4.4f), KC.Liiv, KC.Kalju, false);
                Water(b, new Vector3(2.3f, 2.6f, 4.4f), new Vector3(5.7f, 2.6f, 8)); Water(b, new Vector3(2, -.6f, 0), new Vector3(6, -.6f, 4.4f));
                // langev vesi: vaht (atlas, heledad triibud) kaldu
                b.Quad(new Vector3(5.6f, -.6f, 4.2f), new Vector3(2.4f, -.6f, 4.2f), new Vector3(2.4f, 2.62f, 4.42f), new Vector3(5.6f, 2.62f, 4.42f), KC.Vaht, 3.2f);
                for (int i = 0; i < 5; i++) b.Ball(new Vector3(2.6f + i * .7f, -.5f, 4 - U.Hash(i, 4, 92) * .4f), new Vector3(.4f, .25f, .35f), 6, KC.Vaht);
            }
        }
        /// [z0, z1] ilma auguta AukZ0..AukZ1
        static List<Vector2> Spans(float z0, float z1)
        {
            var r = new List<Vector2>(); if (AukZ1 <= AukZ0 || AukZ1 <= z0 || AukZ0 >= z1) { r.Add(new Vector2(z0, z1)); return r; }
            if (AukZ0 > z0) r.Add(new Vector2(z0, AukZ0)); if (AukZ1 < z1) r.Add(new Vector2(AukZ1, z1)); return r;
        }
        /// osa olemasolevasse ehitajasse (saar: kõik osad tükkide kaupa ühte võrku); vesi läheb WaterQ-sse
        public static void Into(KB b, KOsa o, Matrix4x4 m) { var m0 = b.M; b.M = m; o.Make(b); b.M = m0; }
        /// veepind (kogutakse eraldi, üks veematerjal): KB ei tee – lisatakse Klotsid.WaterQ ja ehitab KitGo
        public static readonly List<Vector3> WaterQ = new List<Vector3>();
        static void Water(KB b, Vector3 lo, Vector3 hi) { WaterQ.Add(b.M.MultiplyPoint3x4(lo)); WaterQ.Add(b.M.MultiplyPoint3x4(hi)); }
        static Material waterM;
        /// osa valmis: atlasvõrk + põrge + kõnd + vesi; pos/rot (rot 0..3 × 90°)
        public static GameObject Build(KOsa o, Transform parent, Vector3 pos, int rot)
        {
            var b = new KB(); b.M = Matrix4x4.TRS(pos, Quaternion.Euler(0, rot * 90, 0), Vector3.one); WaterQ.Clear();
            o.Make(b); var go = b.Go("klots_" + o.Id, parent);
            if (WaterQ.Count > 0)
            {
                if (waterM == null) { waterM = Mats.Water2() ?? Mats.Water(new Color(.24f, .72f, .78f, .82f)); waterM.name = "klotsivesi"; }
                var v = new List<Vector3>(); var t = new List<int>();
                for (int i = 0; i + 1 < WaterQ.Count; i += 2) { var a = WaterQ[i]; var c = WaterQ[i + 1]; int k = v.Count; v.Add(new Vector3(a.x, a.y, a.z)); v.Add(new Vector3(a.x, a.y, c.z)); v.Add(new Vector3(c.x, a.y, c.z)); v.Add(new Vector3(c.x, a.y, a.z)); t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3); t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k); t.Add(k + 3); t.Add(k + 2); }
                var m = new Mesh { name = "vesi_" + o.Id }; m.SetVertices(v); m.SetTriangles(t, 0); var uv = new List<Vector2>(); foreach (var q in v) uv.Add(new Vector2(q.x / 8, q.z / 8)); m.SetUVs(0, uv); var nn = new List<Vector3>(); foreach (var q in v) nn.Add(Vector3.up); m.SetNormals(nn); m.RecalculateBounds();
                var wg = new GameObject("vesi"); wg.transform.SetParent(go.transform, false); wg.AddComponent<MeshFilter>().sharedMesh = m; var mr = wg.AddComponent<MeshRenderer>(); mr.sharedMaterial = waterM; mr.shadowCastingMode = ShadowCastingMode.Off;
                WaterQ.Clear();
            }
            tris = b.Tris; return go;
        }
        public static int tris;
        /// maapind (kõnnipind) punkti all: kiht KOND, ülevalt alla; NaN, kui pole
        public static float Ground(Vector3 p, float up = 1.2f)
        {
            RaycastHit h; return Physics.Raycast(new Vector3(p.x, p.y + up, p.z), Vector3.down, out h, 60f, 1 << KB.KOND, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
        }
    }
}
