// Klotsisaar Unity proov – abifunktsioonid (müra, sujuvus, värvid, lihtne JSON)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Klotsi
{
    public static class U
    {
        /// failinimeks: väiketähed, täpitähed lahti, tühik → _
        public static string Slug(string n)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var ch in n.ToLowerInvariant()) sb.Append(ch == 'õ' || ch == 'ö' ? 'o' : ch == 'ä' ? 'a' : ch == 'ü' ? 'u' : ch == 'š' ? 's' : ch == 'ž' ? 'z' : char.IsLetterOrDigit(ch) ? ch : '_');
            return sb.ToString();
        }
        public static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }
        public static float Hash3(int x, int y, int z, int s) { return Hash(x * 7919 + z * 104729, y, s); }

        public static float Noise(float x, float y, int s)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float a = Hash(ix, iy, s), b = Hash(ix + 1, iy, s), c = Hash(ix, iy + 1, s), d = Hash(ix + 1, iy + 1, s);
            float ux = Smooth(fx), uy = Smooth(fy);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }
        public static float Fbm(float x, float y, int s, int oct = 4)
        {
            float v = 0, a = 0.5f, f = 1, n = 0;
            for (int i = 0; i < oct; i++) { v += Noise(x * f, y * f, s + i * 31) * a; n += a; a *= 0.5f; f *= 2.03f; }
            return v / n;
        }
        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        public static float Smoother(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6 - 15) + 10); }
        public static float EaseInOut(float t) { t = Mathf.Clamp01(t); return t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2; }
        public static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1 - (1 - t) * (1 - t) * (1 - t); }
        public static float EaseOutBack(float t) { t = Mathf.Clamp01(t); const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2); }
        public static float Damp(float a, float b, float lambda, float dt) { return Mathf.Lerp(a, b, 1 - Mathf.Exp(-lambda * dt)); }
        public static Vector3 Damp(Vector3 a, Vector3 b, float lambda, float dt) { return Vector3.Lerp(a, b, 1 - Mathf.Exp(-lambda * dt)); }
        public static float DampAngle(float a, float b, float lambda, float dt) { return a + Mathf.DeltaAngle(a, b) * (1 - Mathf.Exp(-lambda * dt)); }
        public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
        public static Color Mul(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, c.a); }
        public static float Bell(float t, float a, float b) { if (t <= a || t >= b) return 0; return Mathf.Sin((t - a) / (b - a) * Mathf.PI); }
        /// 0..1 aknas [a,b] sujuvalt sisse, [c,d] välja
        public static float Window(float t, float a, float b, float c, float d) { return Smooth(Mathf.InverseLerp(a, b, t)) * (1 - Smooth(Mathf.InverseLerp(c, d, t))); }
        public static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        public static float Yaw(Vector3 dir) { return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; }
        public static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t) { float u = 1 - t; return u * u * a + 2 * u * t * b + t * t * c; }

        public static Transform Child(Transform p, string name, Vector3 pos)
        {
            var g = new GameObject(name).transform; g.SetParent(p, false); g.localPosition = pos; return g;
        }
        public static float Ffloat(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
    }

    /// Väike JSON-lugeja (glTF jaoks): Dictionary<string,object>, List<object>, double, string, bool, null
    public static class Json
    {
        public static object Parse(string s) { int i = 0; return Val(s, ref i); }
        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Val(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++;
                Ws(s, ref i); if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i); i++; // :
                    d[k] = Val(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return d;
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++;
                Ws(s, ref i); if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Val(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return l;
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }
        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder(); i++;
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++; char e = s[i];
                    if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                    else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == 'r' ? '\r' : e == 'b' ? '\b' : e == 'f' ? '\f' : e);
                }
                else sb.Append(s[i]);
                i++;
            }
            i++; return sb.ToString();
        }
        // mugavad lugejad
        public static Dictionary<string, object> O(object o, string k) { object v; return (o as Dictionary<string, object>) != null && ((Dictionary<string, object>)o).TryGetValue(k, out v) ? v as Dictionary<string, object> : null; }
        public static List<object> L(object o, string k) { object v; return (o as Dictionary<string, object>) != null && ((Dictionary<string, object>)o).TryGetValue(k, out v) ? v as List<object> : null; }
        public static int I(object o, string k, int def = -1) { object v; return (o as Dictionary<string, object>) != null && ((Dictionary<string, object>)o).TryGetValue(k, out v) && v is double ? (int)(double)v : def; }
        public static float F(object o, string k, float def = 0) { object v; return (o as Dictionary<string, object>) != null && ((Dictionary<string, object>)o).TryGetValue(k, out v) && v is double ? (float)(double)v : def; }
        public static string S(object o, string k) { object v; return (o as Dictionary<string, object>) != null && ((Dictionary<string, object>)o).TryGetValue(k, out v) ? v as string : null; }
        public static float[] Fa(object o, string k) { var l = L(o, k); if (l == null) return null; var r = new float[l.Count]; for (int i = 0; i < r.Length; i++) r[i] = (float)(double)l[i]; return r; }
    }
}
