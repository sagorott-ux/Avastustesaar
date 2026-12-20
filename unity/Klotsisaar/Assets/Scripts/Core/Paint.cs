// Protseduursed tekstuurid: lihtne lõuend (y alla nagu HTML-is), klotsiatlas, Klotsu puit/nägu/riided
using UnityEngine;

namespace Klotsi
{
    public class Cv
    {
        public readonly int W, H;
        public readonly Color[] P;
        public Cv(int w, int h, Color fill) { W = w; H = h; P = new Color[w * h]; for (int i = 0; i < P.Length; i++) P[i] = fill; }
        public Color Get(int x, int y) { x = Mathf.Clamp(x, 0, W - 1); y = Mathf.Clamp(y, 0, H - 1); return P[(H - 1 - y) * W + x]; }
        public void Set(int x, int y, Color c) { if (x < 0 || y < 0 || x >= W || y >= H) return; P[(H - 1 - y) * W + x] = c; }
        public void Blend(int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || a <= 0) return;
            int i = (H - 1 - y) * W + x; var o = P[i]; a = Mathf.Clamp01(a * c.a);
            P[i] = new Color(o.r + (c.r - o.r) * a, o.g + (c.g - o.g) * a, o.b + (c.b - o.b) * a, Mathf.Max(o.a, a));
        }
        public void Rect(float x0, float y0, float w, float h, Color c, float a = 1)
        {
            for (int y = Mathf.FloorToInt(y0); y < Mathf.CeilToInt(y0 + h); y++)
                for (int x = Mathf.FloorToInt(x0); x < Mathf.CeilToInt(x0 + w); x++) Blend(x, y, c, a);
        }
        /// täidetud ellips pehme servaga; inner != null → radiaalne üleminek keskelt (inner) servani (c)
        public void Ellipse(float cx, float cy, float rx, float ry, Color c, float a = 1, Color? inner = null, float gx = 0, float gy = 0)
        {
            for (int y = Mathf.FloorToInt(cy - ry - 1); y <= Mathf.CeilToInt(cy + ry + 1); y++)
                for (int x = Mathf.FloorToInt(cx - rx - 1); x <= Mathf.CeilToInt(cx + rx + 1); x++)
                {
                    float dx = (x + .5f - cx) / rx, dy = (y + .5f - cy) / ry, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01((1 - d) * Mathf.Min(rx, ry) + .5f);
                    if (edge <= 0) continue;
                    var col = c;
                    if (inner.HasValue)
                    {
                        float ex = (x + .5f - cx - gx) / rx, ey = (y + .5f - cy - gy) / ry;
                        col = Color.Lerp(inner.Value, c, Mathf.Clamp01(Mathf.Sqrt(ex * ex + ey * ey)));
                    }
                    Blend(x, y, col, edge * a);
                }
        }
        /// kaar (nurk radiaanides, 0 = paremale, kasvab päripäeva, sest y on alla)
        public void Arc(float cx, float cy, float r, float a0, float a1, float width, Color c, float a = 1)
        {
            for (int y = Mathf.FloorToInt(cy - r - width); y <= Mathf.CeilToInt(cy + r + width); y++)
                for (int x = Mathf.FloorToInt(cx - r - width); x <= Mathf.CeilToInt(cx + r + width); x++)
                {
                    float dx = x + .5f - cx, dy = y + .5f - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx); if (ang < 0) ang += Mathf.PI * 2;
                    float lo = a0, hi = a1; if (ang < lo) ang += Mathf.PI * 2;
                    float cap = 0;
                    if (ang > hi)
                    {   // ümar ots
                        Vector2 e0 = new Vector2(cx + Mathf.Cos(a0) * r, cy + Mathf.Sin(a0) * r), e1 = new Vector2(cx + Mathf.Cos(a1) * r, cy + Mathf.Sin(a1) * r);
                        float dd = Mathf.Min(Vector2.Distance(e0, new Vector2(x + .5f, y + .5f)), Vector2.Distance(e1, new Vector2(x + .5f, y + .5f)));
                        cap = Mathf.Clamp01(width / 2 - dd + .5f);
                        Blend(x, y, c, cap * a); continue;
                    }
                    float k = Mathf.Clamp01(width / 2 - Mathf.Abs(d - r) + .5f);
                    Blend(x, y, c, k * a);
                }
        }
        public void Line(Vector2 p0, Vector2 p1, float width, Color c, float a = 1)
        {
            float minx = Mathf.Min(p0.x, p1.x) - width, maxx = Mathf.Max(p0.x, p1.x) + width, miny = Mathf.Min(p0.y, p1.y) - width, maxy = Mathf.Max(p0.y, p1.y) + width;
            Vector2 d = p1 - p0; float L2 = Mathf.Max(1e-5f, d.sqrMagnitude);
            for (int y = Mathf.FloorToInt(miny); y <= Mathf.CeilToInt(maxy); y++)
                for (int x = Mathf.FloorToInt(minx); x <= Mathf.CeilToInt(maxx); x++)
                {
                    var p = new Vector2(x + .5f, y + .5f); float t = Mathf.Clamp01(Vector2.Dot(p - p0, d) / L2);
                    float dist = Vector2.Distance(p, p0 + d * t);
                    Blend(x, y, c, Mathf.Clamp01(width / 2 - dist + .5f) * a);
                }
        }
        public Texture2D Tex(bool point, bool mips = true, bool linear = false, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, mips, linear);
            t.SetPixels(P); t.filterMode = point ? FilterMode.Point : FilterMode.Trilinear; t.wrapMode = wrap; t.anisoLevel = point ? 0 : 4;
            t.Apply(mips, false); return t;
        }
    }

    /// Klotsiatlas: 8×4 lahtrit à 32 px (stiil „Klotsimaailm“: pehmed pikslimustrid, soojad toonid)
    public static class Atlas
    {
        public const int Cols = 8, Rows = 4, Px = 32;
        public enum T
        {
            GrassTop, GrassSide, Dirt, Stone, Sand, Path, Planks, LogSide,
            LogTop, Leaves, Roof, Cobble, Window, Door, DarkPlanks, Flowers,
            Mud, MudSide, RedRock, Fern, PalmTop, Ash, WetSand, Moss,
            Snow, Hay, Brick, LeavesDark, Glow, Water, Egg, Shell
        }
        static Texture2D tex;
        public static Texture2D Tex { get { if (tex == null) tex = Build(); return tex; } }
        public static Rect Uv(T t)
        {
            int i = (int)t, cx = i % Cols, cy = i / Cols; float pad = .6f / (Cols * Px);
            float u0 = (float)cx / Cols, v0 = 1f - (float)(cy + 1) / Rows;
            return new Rect(u0 + pad, v0 + pad * Cols / Rows, 1f / Cols - 2 * pad, 1f / Rows - 2 * pad * Cols / Rows);
        }

        static Cv cv;
        static int ox, oy;
        static void Px_(int x, int y, Color c) { cv.Set(ox + (x & 31), oy + (y & 31), c); }
        static Color Var(Color c, float v) { return new Color(c.r * v, c.g * v, c.b * v, 1); }
        /// pikslimuster: igal pikslil oma heledus (4 astet), väiksed laigud
        static void Noisy(Color c, float amt, int seed, float blot = .3f)
        {
            for (int y = 0; y < Px; y++)
                for (int x = 0; x < Px; x++)
                {
                    float n = U.Hash(x, y, seed), b = U.Noise(x / 5f, y / 5f, seed + 9);
                    float q = Mathf.Round((n * .6f + b * .4f) * 4) / 4;
                    Px_(x, y, Var(c, 1 + (q - .5f) * amt + (b - .5f) * blot * amt));
                }
        }
        static void Tile(T t) { int i = (int)t; ox = (i % Cols) * Px; oy = (i / Cols) * Px; }

        static Texture2D Build()
        {
            cv = new Cv(Cols * Px, Rows * Px, Color.magenta);
            Color grass = U.Hex("#6fb53e"), grassD = U.Hex("#4f9a2e"), dirt = U.Hex("#9a6b43"), stone = U.Hex("#9a9ea3"), sand = U.Hex("#ead9a0"),
                path = U.Hex("#c2ab83"), plank = U.Hex("#c79458"), bark = U.Hex("#7a5232"), leaf = U.Hex("#4da83a"), roof = U.Hex("#c4523e"),
                cob = U.Hex("#8d9094"), mud = U.Hex("#7a5a3c"), red = U.Hex("#c0764a"), ash = U.Hex("#6d6a68");

            Tile(T.GrassTop); Noisy(grass, .28f, 1);
            for (int k = 0; k < 26; k++) { int x = (int)(U.Hash(k, 1, 77) * 32), y = (int)(U.Hash(k, 2, 77) * 32); Px_(x, y, Var(grass, 1.22f)); Px_(x, y + 1, Var(grassD, .95f)); }
            Tile(T.GrassSide); Noisy(dirt, .3f, 2);
            for (int x = 0; x < 32; x++) { int d = 7 + (int)(U.Hash(x, 0, 5) * 4) + ((x % 5 == 0) ? 2 : 0); for (int y = 0; y < d; y++) Px_(x, y, Var(grass, .92f + U.Hash(x, y, 6) * .2f - y * .012f)); Px_(x, d, Var(grassD, .8f)); }
            Tile(T.Dirt); Noisy(dirt, .32f, 3);
            for (int k = 0; k < 10; k++) { int x = (int)(U.Hash(k, 3, 8) * 31), y = (int)(U.Hash(k, 4, 8) * 31); Px_(x, y, Var(stone, .9f)); Px_(x + 1, y, Var(stone, .8f)); }
            Tile(T.Stone); Noisy(stone, .3f, 4, .6f);
            for (int k = 0; k < 5; k++) { int x = (int)(U.Hash(k, 5, 9) * 28), y = (int)(U.Hash(k, 6, 9) * 30); for (int j = 0; j < 4; j++) Px_(x + j, y + (j & 1), Var(stone, .7f)); }
            Tile(T.Sand); Noisy(sand, .14f, 5);
            Tile(T.Path); Noisy(path, .26f, 6, .5f);
            for (int k = 0; k < 18; k++) { int x = (int)(U.Hash(k, 7, 3) * 31), y = (int)(U.Hash(k, 8, 3) * 31); Px_(x, y, Var(stone, 1.05f)); Px_(x + 1, y, Var(stone, .85f)); }
            Tile(T.Planks); Noisy(plank, .14f, 7, .2f);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    if (y % 8 == 7) Px_(x, y, Var(plank, .62f));
                    else if ((x + (y / 8) * 13) % 32 == 0) Px_(x, y, Var(plank, .7f));
                    else if (U.Hash(x / 6, y, 41) > .85f) Px_(x, y, Var(plank, .88f));
                }
            Tile(T.LogSide); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float s = (x % 6 == 0 || x % 6 == 3 && U.Hash(x, y / 5, 3) > .5f) ? .72f : 1; Px_(x, y, Var(bark, s * (.9f + U.Hash(x, y, 33) * .18f))); }
            Tile(T.LogTop); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float r = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)); Color c = r > 13 ? bark : plank; if (r < 13 && ((int)r) % 4 == 0) c = Var(plank, .8f); Px_(x, y, Var(c, .92f + U.Hash(x, y, 34) * .14f)); }
            Tile(T.Leaves); Noisy(leaf, .5f, 10, .5f);
            for (int k = 0; k < 20; k++) { int x = (int)(U.Hash(k, 9, 2) * 31), y = (int)(U.Hash(k, 10, 2) * 31); Px_(x, y, Var(leaf, .55f)); Px_(x + 1, y + 1, Var(leaf, 1.3f)); }
            Tile(T.LeavesDark); Noisy(U.Hex("#3d8a34"), .5f, 11, .5f);
            Tile(T.Roof); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { bool edge = y % 8 == 0 || (x + ((y / 8) % 2) * 4) % 8 == 0; Px_(x, y, Var(roof, (edge ? .7f : 1) * (.9f + U.Hash(x, y, 12) * .16f) * (1 - (y % 8) * .02f))); }
            Tile(T.Cobble); Noisy(cob, .2f, 13);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float v = U.Noise(x / 4.2f, y / 4.2f, 99); if (Mathf.Abs(v - .5f) < .05f) Px_(x, y, Var(cob, .6f)); }
            Tile(T.Window); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    bool frame = x < 3 || y < 3 || x > 28 || y > 28 || x == 15 || x == 16 || y == 15 || y == 16;
                    Px_(x, y, frame ? Var(U.Hex("#6b4224"), .9f + U.Hash(x, y, 14) * .2f) : Color.Lerp(U.Hex("#ffd98a"), U.Hex("#ffb24a"), (x + y) / 64f));
                }
            Tile(T.Door); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { bool edge = x < 2 || x > 29 || y < 2 || x % 8 == 0; Px_(x, y, Var(U.Hex("#8a5a32"), (edge ? .7f : 1) * (.9f + U.Hash(x, y, 15) * .15f))); }
            for (int y = 14; y < 18; y++) for (int x = 24; x < 27; x++) Px_(x, y, U.Hex("#e8c050"));
            Tile(T.DarkPlanks); Noisy(U.Hex("#7b5131"), .14f, 16, .2f); for (int y = 7; y < 32; y += 8) for (int x = 0; x < 32; x++) Px_(x, y, Var(U.Hex("#7b5131"), .6f));
            Tile(T.Flowers); Noisy(grass, .28f, 17);
            for (int k = 0; k < 9; k++)
            {
                int x = 2 + (int)(U.Hash(k, 11, 4) * 27), y = 2 + (int)(U.Hash(k, 12, 4) * 27); Color f = k % 3 == 0 ? U.Hex("#f4f0e6") : k % 3 == 1 ? U.Hex("#ffd23f") : U.Hex("#ef6f8a");
                Px_(x, y, f); Px_(x + 1, y, f); Px_(x, y + 1, f); Px_(x + 1, y + 1, Var(f, .8f));
            }
            Tile(T.Mud); Noisy(mud, .3f, 18, .6f);
            for (int k = 0; k < 8; k++) { int x = (int)(U.Hash(k, 13, 4) * 30), y = (int)(U.Hash(k, 14, 4) * 30); Px_(x, y, Var(mud, 1.35f)); }
            Tile(T.MudSide); Noisy(Var(mud, .85f), .3f, 19, .5f);
            Tile(T.RedRock); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) Px_(x, y, Var(red, (.85f + U.Hash(x, y, 20) * .18f) * (1 + .12f * Mathf.Sin(y * .9f + U.Noise(x / 6f, 0, 3) * 4))));
            Tile(T.Fern); Noisy(U.Hex("#5fa437"), .4f, 21, .5f);
            Tile(T.PalmTop); Noisy(U.Hex("#5cb848"), .35f, 22, .4f);
            Tile(T.Ash); Noisy(ash, .25f, 23, .5f);
            Tile(T.WetSand); Noisy(U.Hex("#c9b37e"), .14f, 24);
            Tile(T.Moss); Noisy(U.Hex("#6e9a4a"), .3f, 25, .5f);
            Tile(T.Snow); Noisy(U.Hex("#f2f6fb"), .06f, 26);
            Tile(T.Hay); Noisy(U.Hex("#e0c25a"), .2f, 27);
            Tile(T.Brick); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { bool m = y % 8 == 0 || (x + ((y / 8) % 2) * 8) % 16 == 0; Px_(x, y, m ? U.Hex("#d8cdbb") : Var(U.Hex("#b5553e"), .9f + U.Hash(x, y, 28) * .2f)); }
            Tile(T.Glow); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) Px_(x, y, Color.Lerp(U.Hex("#ffe08a"), U.Hex("#ff9c3a"), U.Hash(x / 2, y / 2, 29)));
            Tile(T.Water); Noisy(U.Hex("#3a8fc0"), .12f, 30);
            Tile(T.Egg); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) Px_(x, y, U.Hash(x / 4, y / 4, 31) > .82f ? U.Hex("#7aa05a") : Var(U.Hex("#f3ead2"), .95f + U.Hash(x, y, 32) * .08f));
            Tile(T.Shell); Noisy(U.Hex("#e8d8b8"), .1f, 33);
            return cv.Tex(true, true, false);
        }
    }

    /// Klotsu tekstuurid (kyla3d.js KY.klotsuM järgi: puit, rohelised silmad, põsepuna, naeratus; hall särk, sinised tunked)
    public static class KTex
    {
        public static Color Wood0 = U.Hex("#d9a566"), Wood1 = U.Hex("#a8703a"), Shirt = U.Hex("#9aa1a8"), Overall = U.Hex("#2f6fd0"), Shoe = U.Hex("#6b4224"), Leaf = U.Hex("#57b83a");
        const int S = 128;
        static void Wood(Cv c, int seed)
        {
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float g = (x + y) / (2f * S);
                    c.Set(x, y, Color.Lerp(U.Mul(Wood0, 1.06f), U.Mul(Wood0, .92f), g));
                }
            for (int i = 0; i < 16; i++)
            {
                float y0 = U.Hash(i, seed, 901) * S, amp = 2 + U.Hash(i, seed, 902) * 4, f = .02f + U.Hash(i, seed, 903) * .03f, a = .12f + U.Hash(i, seed, 905) * .16f, w = .8f + U.Hash(i, seed, 904) * 2.2f;
                Vector2 prev = new Vector2(0, y0 + Mathf.Sin(i) * amp);
                for (int X = 4; X <= S; X += 4) { var p = new Vector2(X, y0 + Mathf.Sin(X * f + i) * amp); c.Line(prev, p, w, Wood1, a); prev = p; }
            }
            float kx = S * (.2f + U.Hash(seed, 1, 906) * .6f), ky = S * (.2f + U.Hash(seed, 2, 906) * .6f);
            c.Ellipse(kx, ky, 7, 6, U.Mul(Wood1, .75f), .5f);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x - S / 2f) * (x - S / 2f) + (y - S / 2f) * (y - S / 2f)) / S;
                    c.Blend(x, y, new Color(.35f, .2f, .08f), Mathf.Clamp01((d - .32f) / .46f) * .3f);
                }
        }
        public static Texture2D WoodTex(int seed) { var c = new Cv(S, S, Wood0); Wood(c, seed); return c.Tex(false); }
        public static Texture2D TopTex()
        {
            var c = new Cv(S, S, Wood0); Wood(c, 7);
            for (int r = 10; r < 64; r += 12) c.Arc(64, 64, r, 0, Mathf.PI * 2 - .001f, 1.5f, Wood1, .28f);
            return c.Tex(false);
        }
        /// näod: 0 tavaline, 1 silmad kinni, 2 rõõmus (^ ^), 3 üllatunud (o)
        public static Texture2D Face(int mode)
        {
            var c = new Cv(S, S, Wood0); Wood(c, 3);
            foreach (float cx in new[] { 38f, 90f })
            {
                if (mode == 1) { c.Arc(cx, 50, 12, .3f, Mathf.PI - .3f, 4, U.Hex("#2b1a10")); continue; }
                if (mode == 2) { c.Arc(cx, 60, 12, Mathf.PI + .35f, Mathf.PI * 2 - .35f, 5, U.Hex("#2b1a10")); continue; }
                float ry = mode == 3 ? 19 : 17;
                c.Ellipse(cx, 52, 15, ry, U.Hex("#2b1a10"));
                c.Ellipse(cx, 53, 12, ry - 3, U.Hex("#1b6a28"), 1, U.Hex("#86e486"), -2, 1);
                c.Ellipse(cx + 1, 55, 6, 7, U.Hex("#0f2416"));
                c.Ellipse(cx - 4, 47, 4, 4, Color.white);
                c.Ellipse(cx + 4, 59, 1.8f, 1.8f, Color.white);
            }
            foreach (float cx in new[] { 20f, 108f }) c.Ellipse(cx, 84, 13, 11, new Color(.94f, .43f, .35f), .5f, new Color(.94f, .43f, .35f, 1));
            if (mode == 3) c.Ellipse(64, 92, 7, 9, U.Hex("#5a2d18"));
            else
            {
                c.Arc(64, 78, mode == 2 ? 20 : 17, .4f, Mathf.PI - .4f, 5, U.Hex("#5a2d18"));
                c.Ellipse(64, mode == 2 ? 95 : 93, 5, 2.4f, U.Hex("#c0463a"));
            }
            return c.Tex(false);
        }
        static void Cloth(Cv c, Color col, float y0, float y1, float x0, float x1)
        {
            for (int y = (int)y0; y < (int)y1; y++) for (int x = (int)x0; x < (int)x1; x++)
                {
                    var b = Color.Lerp(U.Mul(col, 1.08f), U.Mul(col, .9f), (y - y0) / Mathf.Max(1, y1 - y0));
                    if (y % 3 == 0) b = U.Mul(b, y % 6 == 0 ? 1.04f : .96f);
                    c.Set(x, y, b);
                }
        }
        static void Btn(Cv c, float x, float y) { c.Ellipse(x, y, 5.5f, 5.5f, U.Hex("#a07d10"), 1, U.Hex("#fff2a8"), -1.5f, -1.5f); }
        static void Stitch(Cv c, Vector2 a, Vector2 b)
        {
            float L = Vector2.Distance(a, b); int n = Mathf.Max(1, (int)(L / 7));
            for (int i = 0; i < n; i++) c.Line(Vector2.Lerp(a, b, i / (float)n), Vector2.Lerp(a, b, (i + .55f) / n), 1.5f, Color.white, .45f);
        }
        public static Texture2D Bib()
        {
            var c = new Cv(S, S, Shirt); Cloth(c, Shirt, 0, S, 0, S);
            c.Ellipse(64, 0, 22, 14, U.Mul(Shirt, .8f));
            c.Rect(22, 0, 15, 60, U.Mul(Overall, .95f)); c.Rect(91, 0, 15, 60, U.Mul(Overall, .95f));
            Cloth(c, Overall, 52, S, 20, 108);
            c.Rect(42, 72, 44, 30, U.Mul(Overall, .82f));
            Stitch(c, new Vector2(45, 75), new Vector2(83, 75)); Stitch(c, new Vector2(83, 75), new Vector2(83, 99)); Stitch(c, new Vector2(45, 99), new Vector2(83, 99)); Stitch(c, new Vector2(45, 75), new Vector2(45, 99));
            Stitch(c, new Vector2(24, 58), new Vector2(104, 58));
            Btn(c, 29, 60); Btn(c, 99, 60);
            return c.Tex(false);
        }
        public static Texture2D Back()
        {
            var c = new Cv(S, S, Shirt); Cloth(c, Shirt, 0, S, 0, S);
            c.Line(new Vector2(26, 0), new Vector2(98, 86), 14, U.Mul(Overall, .95f));
            c.Line(new Vector2(102, 0), new Vector2(30, 86), 14, U.Mul(Overall, .95f));
            Cloth(c, Overall, 84, S, 14, 114); Stitch(c, new Vector2(18, 92), new Vector2(110, 92));
            return c.Tex(false);
        }
        public static Texture2D ShirtTex() { var c = new Cv(S, S, Shirt); Cloth(c, Shirt, 0, S, 0, S); c.Rect(0, S - 12, S, 12, U.Mul(Shirt, .85f)); return c.Tex(false); }
        public static Texture2D Denim() { var c = new Cv(S, S, Overall); Cloth(c, Overall, 0, S, 0, S); Stitch(c, new Vector2(S / 2, 0), new Vector2(S / 2, S)); return c.Tex(false); }
        public static Texture2D DenimSide() { var c = new Cv(S, S, Overall); Cloth(c, Overall, 0, S, 0, S); return c.Tex(false); }
    }

    public static class Misc
    {
        /// pehme pilveudu (kordub servadest, valge + alfa) – taevasaare alune udukiht
        public static Texture2D CloudNoise(int s = 256, int seed = 7)
        {
            var c = new Cv(s, s, new Color(1, 1, 1, 0));
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float v = 0, amp = .55f, tot = 0; int f = 4;
                    for (int o = 0; o < 5; o++) { v += VNoise(x * f / (float)s, y * f / (float)s, f, seed + o) * amp; tot += amp; amp *= .5f; f *= 2; }
                    v /= tot; float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01((v - .38f) / .38f));
                    c.Set(x, y, new Color(1, 1, 1, a * .85f));
                }
            return c.Tex(false, true, false, TextureWrapMode.Repeat);
        }
        static float VNoise(float x, float y, int per, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float h(int a, int b) => U.Hash(((a % per) + per) % per, ((b % per) + per) % per, seed);
            return Mathf.Lerp(Mathf.Lerp(h(xi, yi), h(xi + 1, yi), fx), Mathf.Lerp(h(xi, yi + 1), h(xi + 1, yi + 1), fx), fy);
        }
        /// pehme pilvelaik (osakese tekstuur): ümar serv + sees udune muster
        public static Texture2D Puff(int s = 128)
        {
            var c = new Cv(s, s, new Color(1, 1, 1, 0));
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float dx = (x + .5f) / s * 2 - 1, dy = (y + .5f) / s * 2 - 1, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = 0, amp = .5f, tot = 0; int f = 3;
                    for (int o = 0; o < 4; o++) { n += VNoise(x * f / (float)s, y * f / (float)s, f, 31 + o) * amp; tot += amp; amp *= .5f; f *= 2; }
                    n /= tot; float edge = Mathf.Clamp01(1 - d + (n - .5f) * .55f);
                    float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01(edge * 1.8f)) * (.75f + n * .4f);
                    float sh = Mathf.Lerp(.86f, 1f, Mathf.Clamp01(.5f - dy * .5f + n * .3f)); // alumine pool veidi tumedam
                    c.Set(x, y, new Color(sh, sh, Mathf.Min(1, sh * 1.03f), Mathf.Clamp01(a)));
                }
            return c.Tex(false, true);
        }
        public static Texture2D SoftDot(int s = 64)
        {
            var c = new Cv(s, s, new Color(1, 1, 1, 0));
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x + .5f - s / 2f) * (x + .5f - s / 2f) + (y + .5f - s / 2f) * (y + .5f - s / 2f)) / (s / 2f);
                    c.Set(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 1.6f)));
                }
            return c.Tex(false, true);
        }
        /// rohututt: 5 kõrrt, läbipaistev taust (alpha clip)
        public static Texture2D Tuft()
        {
            int s = 64; var c = new Cv(s, s, new Color(.3f, .6f, .2f, 0));
            for (int i = 0; i < 7; i++)
            {
                float bx = 10 + i * 7 + U.Hash(i, 0, 3) * 4, lean = (U.Hash(i, 1, 3) - .5f) * 16, h = 34 + U.Hash(i, 2, 3) * 26;
                var col = Color.Lerp(U.Hex("#4f9a2e"), U.Hex("#8fd05a"), U.Hash(i, 3, 3));
                for (int k = 0; k < 6; k++)
                {
                    float t0 = k / 6f, t1 = (k + 1) / 6f;
                    var p0 = new Vector2(bx + lean * t0 * t0, s - h * t0); var p1 = new Vector2(bx + lean * t1 * t1, s - h * t1);
                    c.Line(p0, p1, 5 * (1 - t0 * .8f), Color.Lerp(U.Mul(col, .7f), col, t0));
                }
            }
            return c.Tex(false, true);
        }
        /// merepinna normaalkaart (r=x, g=y, b=z, a=1 → sobib nii RGB kui AG lahtipakkimisele)
        /// ilu 31: vee virvendus detailinormaaliks – 2 lainekomplekti eri suunas (täisarvulised sagedused → kordub õmbluseta)
        public static Texture2D WaterNormal2()
        {
            const int s = 256; var t = new Texture2D(s, s, TextureFormat.RGBA32, true, true); var px = new Color[s * s];
            int[,] wv = { { 3, 1 }, { -2, 3 }, { 5, -2 }, { 1, -6 }, { 7, 4 }, { -9, 5 }, { 12, -7 }, { 4, 13 } };
            float H(float x, float y)
            {
                float v = 0;
                for (int i = 0; i < 6; i++) { float k = Mathf.Sqrt(wv[i, 0] * wv[i, 0] + wv[i, 1] * wv[i, 1]); v += Mathf.Sin((wv[i, 0] * x + wv[i, 1] * y) / s * Mathf.PI * 2 + i * 1.3f + Mathf.Sin((wv[(i + 3) % 8, 0] * x - wv[(i + 3) % 8, 1] * y) / s * Mathf.PI * 2) * .6f) / Mathf.Pow(k, 1.1f); }
                return v;
            }
            var hg = new float[s * s]; // ilu 32: kõrgus üks kord ruudu kohta (enne 4× → laadimine +0,3 s)
            System.Threading.Tasks.Parallel.For(0, s, y => { for (int x = 0; x < s; x++) hg[y * s + x] = H(x, y); });
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float dx = (hg[y * s + (x + 1) % s] - hg[y * s + (x + s - 1) % s]) * 9f, dy = (hg[((y + 1) % s) * s + x] - hg[((y + s - 1) % s) * s + x]) * 9f; var n = new Vector3(-dx, -dy, 1).normalized;
                    px[y * s + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
                }
            t.SetPixels(px); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 1; t.Apply(true, false);
            // ilu 33: kaugusega sile – mip 0–2 täis, 3 pool, 4+ tasane (≈ 25 m täis, ~80 m sile); aniso 1, et kauged mipid ei jääks teravaks
            for (int mip = 3; mip < t.mipmapCount; mip++)
            {
                float k = mip == 3 ? .45f : 0; var mp = t.GetPixels(mip);
                for (int i = 0; i < mp.Length; i++) { var c = mp[i]; mp[i] = new Color(.5f + (c.r - .5f) * k, .5f + (c.g - .5f) * k, 1, 1); }
                t.SetPixels(mp, mip);
            }
            t.Apply(false, false); return t;
        }
        public static Texture2D WaterNormal()
        {
            int s = 128; var t = new Texture2D(s, s, TextureFormat.RGBA32, true, true);
            var px = new Color[s * s];
            float H(int x, int y)
            {
                x = (x % s + s) % s; y = (y % s + s) % s; float v = 0;
                for (int o = 0; o < 4; o++) { float f = 4 << o; v += Mathf.Sin((x / (float)s) * Mathf.PI * 2 * f * (o % 2 == 0 ? 1 : .75f) + o * 1.7f + Mathf.Sin(y / (float)s * Mathf.PI * 2 * (o + 1)) * 1.3f) / f; v += Mathf.Sin((y / (float)s) * Mathf.PI * 2 * f + o) / f * .7f; }
                return v;
            }
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
                {
                    float dx = (H(x + 1, y) - H(x - 1, y)) * 2.2f, dy = (H(x, y + 1) - H(x, y - 1)) * 2.2f;
                    var n = new Vector3(-dx, -dy, 1).normalized;
                    px[y * s + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
                }
            t.SetPixels(px); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.Apply(true, false); return t;
        }
    }
}
