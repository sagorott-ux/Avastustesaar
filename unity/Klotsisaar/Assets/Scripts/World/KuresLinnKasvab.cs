// Kuressaare „Linn kasvab“ (O-292): palvetest saadud klotsidest ehitab laps linnale uusi asju. Tahvlil kuldne EHITA → retsept → klotsid kärusse (loeme) → kummituse järgi kiht kihi haaval → jääb linna alles.
// Sisu: Resources/Kures/lugu_linn.json. Klotse kulub nii palju, kui retsept ütleb; poolik ehitis salvestub kihi täpsusega (keskendumine otsas → ülejäänu järgmisel korral, O-280).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        class Tykk { public Vector3 C; public System.Action<KB> Tee; public string M; }
        class Ehitis { public string Id, Nimi, Tanab; public readonly Dictionary<string, int[]> Retsept = new Dictionary<string, int[]>(); public int Kihte; public List<string> Read = new List<string>(); public Vector3 P; public float Yaw, Korgus = 2, R = 3, Tous; public List<List<Tykk>> K = new List<List<Tykk>>(); public Transform Juur, Tiivik; }
        readonly List<Ehitis> ehitised = new List<Ehitis>(); readonly List<string> tookoda = new List<string>(); bool ehitaValik; public bool Linnas; float tiivikuHoog;
        static readonly Dictionary<string, string> KL_E = new Dictionary<string, string> { { "puit", "🪵" }, { "kivi", "🪨" }, { "klaas", "🪟" }, { "katusekivi", "🧱" } };
        static readonly Dictionary<string, string> KL_N = new Dictionary<string, string> { { "puit", "PUIT" }, { "kivi", "KIVI" }, { "klaas", "KLAAS" }, { "katusekivi", "KATUSEKIVI" } };

        void LinnAlgus()
        {
            if (hahmud.ContainsKey("tonu2") && !hahmud.ContainsKey("tonu")) hahmud["tonu"] = hahmud["tonu2"];
            var j = OJson.Parse(Resources.Load<TextAsset>("Kures/lugu_linn").text); foreach (var r in OJson.L(j, "tookoda")) tookoda.Add(OJson.S(r, "voti")); var jrk = OJson.Ls(j, "jarjekord");
            foreach (var o in OJson.L(j, "ehitised")) { var e = new Ehitis { Id = OJson.S(o, "id"), Nimi = OJson.S(o, "nimi"), Tanab = OJson.S(o, "tanab"), Kihte = OJson.L(o, "kihid").Count }; var re = OJson.O(o, "retsept"); foreach (var kv in re) e.Retsept[kv.Key] = new[] { OJson.I(kv.Value, "vaike"), OJson.I(kv.Value, "suur") }; foreach (var r in OJson.L(o, "read")) e.Read.Add(OJson.S(r, "voti")); ehitised.Add(e); }
            ehitised.Sort((a, b) => jrk.IndexOf(a.Id).CompareTo(jrk.IndexOf(b.Id))); foreach (var e in ehitised) Plaan(e);
            var on = Hulk("ehitised"); string pool = PlayerPrefs.GetString(V("ehitus"), ""); foreach (var e in ehitised) { int n = on.Contains(e.Id) ? e.K.Count : e.Id == pool ? G("kiht") : 0; for (int k = 0; k < n && k < e.K.Count; k++) foreach (var t in e.K[k]) Pane(e, k, t); if (on.Contains(e.Id)) Takista(e); }
            if (on.Contains("tuuleveski")) tiivikuHoog = 40;
        }
        Ehitis JargmineEhitis() { if (G("ohtu") == 0) return null; var on = Hulk("ehitised"); return ehitised.Find(e => !on.Contains(e.Id)); }
        int Vaja(Ehitis e, string m) { var r = e.Retsept[m]; return Mathf.Min(10, Mathf.Clamp(G(m), r[0], Fookus.Pikkus(r[0], r[1]))); }
        bool Jatkub(Ehitis e) { return PlayerPrefs.GetString(V("ehitus"), "") == e.Id || e.Retsept.Keys.All(m => G(m) >= Vaja(e, m)); }

        // ---------- kohad ja klotsid ----------
        void Plaan(Ehitis e)
        {
            System.Action<int, string, Vector3, System.Action<KB>> L = (k, m, c, t) => { while (e.K.Count <= k) e.K.Add(new List<Tykk>()); e.K[k].Add(new Tykk { C = c, Tee = t, M = m }); };
            switch (e.Id)
            {
                case "paadisild":
                    {
                        Vector3 n; e.P = S.VeeServ(kustavP, out n); e.Yaw = U.Yaw(n); e.Korgus = 1.6f; e.R = 5; float d = .12f; e.Tous = .1f;
                        for (int i = 0; i < 3; i++) { float z = 1.2f + i * 2; L(0, "kivi", new Vector3(0, d, z), b => { foreach (var x in new[] { -.95f, .95f }) b.Cyl(new Vector3(x, -3.2f, z), .13f, 3.2f + d + .06f, 8, KC.PuitTume, KC.Puit); b.Box(new Vector3(-1, d - .22f, z - .08f), new Vector3(1, d - .06f, z + .08f), KC.PuitTume, KC.PuitTume, false, true); }); }
                        for (int i = 0; i < 4; i++) { float z = -.7f + i * 1.5f; L(1, "puit", new Vector3(0, d, z + .7f), b => { for (int q = 0; q < 4; q++) b.Box(new Vector3(-1.1f, d - .06f, z + q * .37f), new Vector3(1.1f, d + .03f, z + q * .37f + .33f), KC.Puit, KC.PuitTume, false, true); }); }
                        foreach (var x in new[] { -1f, 1f }) L(2, "puit", new Vector3(x, d + .7f, 2.6f), b => { for (int q = 0; q < 4; q++) b.Box(new Vector3(x - .05f, d, -.4f + q * 1.8f), new Vector3(x + .05f, d + .95f, -.3f + q * 1.8f), KC.PuitTume, KC.PuitTume, false); b.Box(new Vector3(x - .06f, d + .9f, -.5f), new Vector3(x + .06f, d + 1, 5.2f), KC.Puit, KC.Puit, false, true); }); break;
                    }
                case "manguvaljak":
                    {
                        foreach (var o in new[] { new Vector2(30, -8), new Vector2(-28, -10), new Vector2(0, -40), new Vector2(50, -30) }) { e.P = S.Lage(new Vector2(tammP.x + o.x, tammP.z + o.y), 4.9f); if (U.Flat(e.P - kiikP).magnitude > 11) break; } e.Yaw = 200; e.Korgus = 2.6f; e.R = 5;
                        L(0, "puit", new Vector3(-2.6f, .2f, 0), b => { b.Box(new Vector3(-3.9f, -.1f, -1.2f), new Vector3(-1.3f, .28f, -1.02f), KC.KlotsKol, KC.KlotsKol, false); b.Box(new Vector3(-3.9f, -.1f, 1.02f), new Vector3(-1.3f, .28f, 1.2f), KC.KlotsKol, KC.KlotsKol, false); }); L(0, "puit", new Vector3(-3.8f, .2f, 0), b => { b.Box(new Vector3(-3.9f, -.1f, -1.2f), new Vector3(-3.72f, .28f, 1.2f), KC.KlotsSin, KC.KlotsSin, false); b.Box(new Vector3(-1.48f, -.1f, -1.2f), new Vector3(-1.3f, .28f, 1.2f), KC.KlotsSin, KC.KlotsSin, false); }); L(0, "kivi", new Vector3(-2.6f, .15f, .2f), b => { b.Box(new Vector3(-3.72f, -.1f, -1.02f), new Vector3(-1.48f, .14f, 1.02f), KC.Liiv, KC.Liiv, false); b.Ball(new Vector3(-2.8f, .18f, .3f), new Vector3(.45f, .28f, .4f), 10, KC.Liiv); b.Cyl(new Vector3(-2, .14f, -.4f), .14f, .22f, 10, KC.KlotsPun, KC.KlotsPun); });
                        L(1, "puit", new Vector3(.6f, 1.4f, -2.2f), b => { foreach (var x in new[] { -.7f, 1.9f }) { Lohesaar.Beam(b, new Vector3(x, -.1f, -3), new Vector3(x, 2.5f, -2.2f), .09f, KC.KlotsRoh); Lohesaar.Beam(b, new Vector3(x, -.1f, -1.4f), new Vector3(x, 2.5f, -2.2f), .09f, KC.KlotsRoh); } Lohesaar.Beam(b, new Vector3(-.8f, 2.5f, -2.2f), new Vector3(2, 2.5f, -2.2f), .09f, KC.KlotsKol); }); L(1, "puit", new Vector3(.6f, .6f, -2.2f), b => { foreach (var x in new[] { .2f, 1 }) Lohesaar.Beam(b, new Vector3(x, 2.45f, -2.2f), new Vector3(x, .6f, -2.2f), .022f, KC.Must); b.Box(new Vector3(.1f, .54f, -2.42f), new Vector3(1.1f, .62f, -1.98f), KC.KlotsPun, KC.KlotsPun, false, true); });
                        L(2, "puit", new Vector3(3, 1, 1.4f), b => { foreach (var x in new[] { 2.5f, 3.5f }) foreach (var z in new[] { .9f, 1.9f }) b.Box(new Vector3(x - .06f, -.1f, z - .06f), new Vector3(x + .06f, 2.5f, z + .06f), KC.KlotsSin, KC.KlotsSin, false); b.Box(new Vector3(2.45f, 1.4f, .85f), new Vector3(3.55f, 1.5f, 1.95f), KC.Puit, KC.Puit, false, true); b.Box(new Vector3(2.4f, 2.5f, .8f), new Vector3(3.6f, 2.62f, 2), KC.KlotsPun, KC.KlotsPun, false, true); }); L(2, "kivi", new Vector3(3, .8f, 2.4f), b => { foreach (var x in new[] { 2.65f, 3.35f }) Lohesaar.Beam(b, new Vector3(x, -.1f, 2.7f), new Vector3(x, 1.5f, 1.95f), .05f, KC.PuitTume); for (int q = 0; q < 5; q++) Lohesaar.Beam(b, new Vector3(2.65f, .2f + q * .27f, 2.6f - q * .13f), new Vector3(3.35f, .2f + q * .27f, 2.6f - q * .13f), .04f, KC.Puit); }); L(2, "kivi", new Vector3(3, .8f, -.2f), b => { var a = new Vector3(2.6f, 1.48f, .9f); var c = new Vector3(2.6f, .18f, -1.1f); var w = Vector3.right * .8f; b.Quad(c, a, a + w, c + w, KC.KlotsKol); b.Quad(c + w, a + w, a, c, KC.KlotsKol); Lohesaar.Beam(b, a + Vector3.up * .12f, c + Vector3.up * .12f, .06f, KC.KlotsPun); Lohesaar.Beam(b, a + w + Vector3.up * .12f, c + w + Vector3.up * .12f, .06f, KC.KlotsPun); b.Box(new Vector3(2.6f, .1f, -1.7f), new Vector3(3.4f, .18f, -1.08f), KC.KlotsKol, KC.KlotsKol, false, true); }); break;
                    }
                case "raamatukapp":
                    {
                        e.P = S.Vaba(new Vector2(tammP.x - 5, tammP.z + 5), 1.6f, true); e.Yaw = 160; e.Korgus = 1.7f; e.R = 2;
                        L(0, "puit", new Vector3(0, .4f, 0), b => b.Box(new Vector3(-.12f, -.2f, -.12f), new Vector3(.12f, .8f, .12f), KC.PuitTume, KC.PuitTume, false)); L(0, "puit", new Vector3(0, 1.3f, 0), b => { b.Box(new Vector3(-.7f, .8f, -.3f), new Vector3(.7f, .88f, .3f), KC.KlotsPun, KC.KlotsPun, false, true); b.Box(new Vector3(-.7f, .88f, -.3f), new Vector3(.7f, 1.9f, -.22f), KC.KlotsPun, KC.KlotsPun, false, true); b.Box(new Vector3(-.7f, .88f, -.3f), new Vector3(-.62f, 1.9f, .3f), KC.KlotsPun, KC.KlotsPun, false, true); b.Box(new Vector3(.62f, .88f, -.3f), new Vector3(.7f, 1.9f, .3f), KC.KlotsPun, KC.KlotsPun, false, true); b.Box(new Vector3(-.64f, 1.37f, -.25f), new Vector3(.64f, 1.42f, .22f), KC.Puit, KC.Puit, false, true); var kk = new[] { KC.KlotsSin, KC.KlotsRoh, KC.KlotsKol, KC.Aar, KC.LehtRoosa }; for (int q = 0; q < 9; q++) foreach (var y in new[] { .88f, 1.42f }) if (q != (y > 1 ? 6 : 3)) b.Box(new Vector3(-.58f + q * .13f, y, -.18f), new Vector3(-.48f + q * .13f, y + .32f + q % 3 * .04f, .14f), kk[(q + (y > 1 ? 2 : 0)) % 5], kk[(q + (y > 1 ? 2 : 0)) % 5], false); }); L(0, "puit", new Vector3(0, 2.05f, 0), b => { b.Quad(new Vector3(-.85f, 1.88f, .5f), new Vector3(.85f, 1.88f, .5f), new Vector3(.85f, 2.25f, 0), new Vector3(-.85f, 2.25f, 0), KC.Katus0); b.Quad(new Vector3(.85f, 1.88f, -.5f), new Vector3(-.85f, 1.88f, -.5f), new Vector3(-.85f, 2.25f, 0), new Vector3(.85f, 2.25f, 0), KC.Katus0); b.Box(new Vector3(-.7f, 1.88f, -.3f), new Vector3(.7f, 1.94f, .3f), KC.Puit, KC.Puit, false, true); foreach (var s in new[] { -1, 1 }) { b.Tri(new Vector3(s * .8f, 1.88f, -.46f), new Vector3(s * .8f, 2.22f, 0), new Vector3(s * .8f, 1.88f, .46f), KC.KlotsPun); b.Tri(new Vector3(s * .8f, 1.88f, .46f), new Vector3(s * .8f, 2.22f, 0), new Vector3(s * .8f, 1.88f, -.46f), KC.KlotsPun); } });
                        L(1, "klaas", new Vector3(0, 1.4f, .3f), b => { foreach (var x in new[] { -.62f, 0f }) { b.Box(new Vector3(x, .9f, .26f), new Vector3(x + .05f, 1.88f, .32f), KC.Aar, KC.Aar, false, true); b.Box(new Vector3(x + .57f, .9f, .26f), new Vector3(x + .62f, 1.88f, .32f), KC.Aar, KC.Aar, false, true); b.Box(new Vector3(x, .9f, .26f), new Vector3(x + .62f, .95f, .32f), KC.Aar, KC.Aar, false, true); b.Box(new Vector3(x, 1.83f, .26f), new Vector3(x + .62f, 1.88f, .32f), KC.Aar, KC.Aar, false, true); } b.Ball(new Vector3(-.08f, 1.38f, .35f), Vector3.one * .035f, 6, KC.Kuld); b.Ball(new Vector3(.08f, 1.38f, .35f), Vector3.one * .035f, 6, KC.Kuld); }); break;
                    }
                case "laternad":
                    {
                        e.P = S.Vaba(new Vector2(tammP.x + 8, tammP.z - 14), 1.5f, true); e.Yaw = 115; e.Korgus = 3; e.R = 8; for (int i = 0; i < 4; i++) { float x = -7.5f + i * 5; var w = e.P + Quaternion.Euler(0, e.Yaw, 0) * new Vector3(x, 0, 0); float y = H(w) - e.P.y;
                            L(0, "kivi", new Vector3(x, y + 1.4f, 0), b => { b.Cyl(new Vector3(x, y - .2f, 0), .22f, .4f, 8, KC.Kai, KC.Kai); b.Cyl(new Vector3(x, y + .2f, 0), .07f, 2.5f, 8, KC.Must, KC.Must); b.Cyl(new Vector3(x, y + 2.6f, 0), .18f, .08f, 8, KC.Must, KC.Must); });
                            L(1, "klaas", new Vector3(x, y + 2.95f, 0), b => { b.Ball(new Vector3(x, y + 2.92f, 0), new Vector3(.2f, .26f, .2f), 10, KC.LillKollane); b.Cyl(new Vector3(x, y + 3.14f, 0), .24f, .06f, 8, KC.Must, KC.Must); b.Ball(new Vector3(x, y + 3.24f, 0), Vector3.one * .06f, 6, KC.Kuld); }); } break;
                    }
                case "tuuleveski":
                    {
                        e.P = S.Lage(new Vector2(kustavP.x - 60, kustavP.z - 230), 6.5f); e.Yaw = U.Yaw(U.Flat(new Vector3(kustavP.x, 0, kustavP.z) - e.P)); e.Korgus = 6.5f; e.R = 6;
                        L(0, "kivi", new Vector3(0, .3f, 0), b => b.Cyl(new Vector3(0, -.6f, 0), 2.5f, 1.2f, 16, KC.Kai, KC.Kai)); L(0, "kivi", new Vector3(0, .9f, 0), b => b.Cyl(new Vector3(0, .6f, 0), 2.3f, .7f, 16, KC.Kai, KC.Kai));
                        for (int i = 0; i < 3; i++) { int q = i; L(1, "puit", new Vector3(0, 2.1f + i * 1.6f, 0), b => { Koonus(b, 1.3f + q * 1.6f, 2.05f - q * .28f, 2.9f + q * 1.6f, 1.77f - q * .28f, KC.PuitTume); if (q == 0) { b.Box(new Vector3(-.5f, 1.3f, 1.86f), new Vector3(.5f, 2.8f, 2.02f), KC.KlotsRoh, KC.KlotsRoh, false, true); } else b.Box(new Vector3(-.3f, 1.9f + q * 1.6f, 1.5f - (q - 1) * .28f), new Vector3(.3f, 2.5f + q * 1.6f, 1.78f - (q - 1) * .28f), KC.Aar, KC.Aar, false, true); }); }
                        L(2, "katusekivi", new Vector3(0, 6.5f, 0), b => { Koonus(b, 6.05f, 1.5f, 6.3f, 1.5f, KC.Katus0); Koonus(b, 6.3f, 1.55f, 7.9f, .05f, KC.Katus0); }); L(2, "katusekivi", new Vector3(0, 6.6f, 1.6f), b => { b.Box(new Vector3(-.2f, 6.4f, 1), new Vector3(.2f, 6.8f, 2.05f), KC.PuitTume, KC.PuitTume, false, true); b.Cyl(new Vector3(0, 7.8f, 0), .04f, .9f, 6, KC.Must, KC.Kuld); });
                        for (int i = 0; i < 4; i++) { int q = i; L(3, "puit", new Vector3(q % 2 == 0 ? 0 : (q == 1 ? 1.8f : -1.8f), q % 2 == 1 ? 0 : (q == 0 ? 1.8f : -1.8f), .2f), b => { var r = Quaternion.Euler(0, 0, -q * 90); System.Func<float, float, float, Vector3> T = (x, y, z) => r * new Vector3(x, y, z); Lohesaar.Beam(b, T(0, 0, .1f), T(0, 3.6f, .1f), .08f, KC.PuitTume); for (int s = 0; s < 7; s++) Lohesaar.Beam(b, T(-.1f, 1 + s * .42f, .12f), T(.85f, 1 + s * .42f, .12f), .035f, KC.Puit); Lohesaar.Beam(b, T(.85f, 1, .12f), T(.85f, 3.52f, .12f), .035f, KC.Puit); b.Quad(T(0, 1, .1f), T(.85f, 1, .1f), T(.85f, 3.5f, .1f), T(0, 3.5f, .1f), KC.Aar); b.Quad(T(0, 3.5f, .1f), T(.85f, 3.5f, .1f), T(.85f, 1, .1f), T(0, 1, .1f), KC.Aar); }); } break;
                    }
                default:
                    {   // lohetorn: kivitorn lohe puhkeplatsiga
                        e.P = S.Vaba(new Vector2(263.5f, -246.5f), 2.4f, true); e.Yaw = U.Yaw(U.Flat(pesaP - e.P)); e.Korgus = 4; e.R = 4;
                        L(0, "kivi", new Vector3(0, .2f, 0), b => b.Cyl(new Vector3(0, -.6f, 0), 1.95f, 1f, 16, KC.Kai, KC.Kai)); L(0, "puit", new Vector3(0, .5f, 1.9f), b => { for (int q = 0; q < 2; q++) b.Box(new Vector3(-.6f, -.2f, 1.7f + q * .35f), new Vector3(.6f, .4f - q * .2f, 2.1f + q * .35f), KC.Puit, KC.PuitTume, false); });
                        for (int i = 0; i < 2; i++) { int q = i; L(1 + q, "kivi", new Vector3(0, 1.1f + q * 1.5f, 0), b => { Koonus(b, .4f + q * 1.5f, 1.72f, 1.5f + q * 1.5f, 1.72f, KC.Kivisein); if (q == 0) { b.Box(new Vector3(-.5f, .4f, 1.5f), new Vector3(.5f, 1.48f, 1.76f), KC.KlotsPun, KC.KlotsPun, false, true); } }); L(1 + q, "kivi", new Vector3(0, 1.75f + q * 1.5f, 0), b => { Koonus(b, 1.5f + q * 1.5f, 1.72f, 1.9f + q * 1.5f, 1.72f, KC.Kivisein); if (q == 1) foreach (var x in new[] { -1, 1 }) b.Box(new Vector3(x * .6f - .18f, 2.2f, 1.45f), new Vector3(x * .6f + .18f, 2.8f, 1.74f), KC.Must, KC.Must, false, true); }); }
                        L(3, "puit", new Vector3(0, 3.5f, 0), b => b.Cyl(new Vector3(0, 3.4f, 0), 2.05f, .16f, 16, KC.PuitTume, KC.Puit)); L(3, "katusekivi", new Vector3(0, 3.9f, 1.7f), b => { for (int q = 0; q < 10; q += 2) { float a = q * 36 * Mathf.Deg2Rad; var c = new Vector3(Mathf.Sin(a) * 1.82f, 3.56f, Mathf.Cos(a) * 1.82f); b.Box(c - new Vector3(.22f, 0, .22f), c + new Vector3(.22f, .5f, .22f), KC.Katus0, KC.Katus0, false); } }); L(3, "katusekivi", new Vector3(-1.5f, 4.6f, -1), b => { b.Cyl(new Vector3(-1.5f, 3.56f, -1), .05f, 2.2f, 6, KC.PuitTume, KC.Kuld); var a = new Vector3(-1.5f, 5.1f, -1); var c = a + new Vector3(1.1f, .28f, 0); var d = a + Vector3.up * .6f; b.Tri(a, c, d, KC.KlotsPun); b.Tri(d, c, a, KC.KlotsPun); }); break;
                    }
            }
        }
        static void Koonus(KB b, float y0, float r0, float y1, float r1, KC k, int seg = 14)
        {
            for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2 / seg, c = (i + 1) * Mathf.PI * 2 / seg; System.Func<float, float, float, Vector3> T = (g, r, y) => new Vector3(Mathf.Sin(g) * r, y, Mathf.Cos(g) * r); b.Quad(T(a, r0, y0), T(c, r0, y0), T(c, r1, y1), T(a, r1, y1), k); }
        }
        GameObject Pane(Ehitis e, int kiht, Tykk t, bool kummitus = false)
        {
            if (e.Juur == null) { e.Juur = new GameObject("ehitis_" + e.Id).transform; e.Juur.SetParent(transform, false); e.Juur.position = e.P + Vector3.up * e.Tous; e.Juur.rotation = Quaternion.Euler(0, e.Yaw, 0); if (e.Id == "tuuleveski") { e.Tiivik = new GameObject("tiivik").transform; e.Tiivik.SetParent(e.Juur, false); e.Tiivik.localPosition = new Vector3(0, 6.6f, 2.05f); } }
            var kb = new KB { Solid = false }; t.Tee(kb); var par = e.Tiivik != null && kiht == 3 ? e.Tiivik : e.Juur; var g = kb.Go(kummitus ? "kummitus" : "klots", par); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { if (kummitus) { r.sharedMaterial = KummitusMat(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } else r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; } return g;
        }
        Material kumMat; Material KummitusMat() { if (kumMat == null) { kumMat = Mats.ParticleAlpha(new Color(.35f, .85f, 1, .3f)); kumMat.SetTexture("_BaseMap", Texture2D.whiteTexture); } return kumMat; }
        Vector3 Maailm(Ehitis e, int kiht, Tykk t) { var p = e.Tiivik != null && kiht == 3 ? e.Tiivik : e.Juur; return p.TransformPoint(t.C); }
        readonly List<Vector3> takistus = new List<Vector3>(); // x, z, raadius
        void Takista(Ehitis e) { float r = e.Id == "tuuleveski" ? 2.7f : e.Id == "lohetorn" ? 2.2f : e.Id == "raamatukapp" ? .9f : 0; if (r == 0) return; takistus.Add(new Vector3(e.P.x, e.P.z, r)); float rk = r + .9f; for (float x = -rk; x <= rk; x += .5f) for (float z = -rk; z <= rk; z += .5f) if (x * x + z * z < rk * rk) tee.Keela(e.P + new Vector3(x, 0, z)); }
        bool EhitisEes(Vector3 p) { var k = K.transform.position; foreach (var t in takistus) { float d1 = (p.x - t.x) * (p.x - t.x) + (p.z - t.y) * (p.z - t.y), d0 = (k.x - t.x) * (k.x - t.x) + (k.z - t.y) * (k.z - t.y); if (d1 < t.z * t.z && d1 < d0) return true; } return false; }

        // ---------- retsept ja loendamine ----------
        IEnumerator Retsept(Ehitis e, System.Action<bool> tulemus)
        {
            GameObject g; var l = Leht(e.Nimi, out g); var ms = e.Retsept.Keys.ToList(); for (int i = 0; i < ms.Count; i++) { float x = (i - (ms.Count - 1) * .5f) * 400; var r = OppeUi.Raw(l, OppeUi.Emoji(KL_E[ms[i]]), new Vector2(190, 190)); OppeUi.At(r.rectTransform, MID, new Vector2(x - 70, 60), new Vector2(190, 190)); var t = OppeUi.Txt(l, Vaja(e, ms[i]).ToString(), 130, OppeUi.Tint); OppeUi.At(t.rectTransform, MID, new Vector2(x + 90, 60), new Vector2(170, 170)); var s = OppeUi.Txt(l, KL_N[ms[i]], 46, OppeUi.PuitSygav); OppeUi.At(s.rectTransform, MID, new Vector2(x, -90), new Vector2(380, 70)); }
            yield return Talk(tookoda[1]); yield return Pilt("e_retsept_" + e.Id); var puudu = ms.Find(m => G(m) < Vaja(e, m)); if (puudu != null) { int vaja = Vaja(e, puudu), on = G(puudu), v = vaja - on; for (int i = 0; i < vaja; i++) { var r = OppeUi.Raw(l, OppeUi.Emoji(KL_E[puudu]), new Vector2(84, 84)); OppeUi.At(r.rectTransform, MID, new Vector2((i - (vaja - 1) * .5f) * 92, -180), new Vector2(84, 84)); if (i >= on) r.color = new Color(1, 1, 1, .25f); } yield return Talk(tookoda[7]); var val = Valikud(v, Fookus.Kergem ? 2 : 3); yield return ValiKaart(l, val.Select(x => x.ToString()).ToList(), null, val.IndexOf(v), -320, new Vector2(210, 150), x => Talk(tookoda[5]), "e_puudu", 92, k => Arv(val[k])); yield return Talk(Kiida()); yield return Talk(tookoda[6]); Sulge(g); tulemus(false); yield break; }
            bool ok = false; Suur(l, "LOEME!", new Vector2(0, -290), new Vector2(460, 140), () => ok = true); yield return Oota(() => ok, .4f, () => ok = true); Sulge(g); tulemus(true);
        }
        static List<int> Valikud(int n, int kui) { var l = new List<int> { n }; for (int d = 1; l.Count < kui; d++) { if (n - d > 0) l.Add(n - d); if (l.Count < kui) l.Add(n + d); } l.Sort(); return l; }
        IEnumerator Karu(Ehitis e)
        {
            bool esimene = true; foreach (var m in e.Retsept.Keys.ToList())
            {
                int n = Vaja(e, m); GameObject g; var l = Leht("PANE KÄRUSSE: " + n + " × " + KL_N[m], out g); var ka = OppeUi.Raw(l, OppeUi.Emoji("🛒"), new Vector2(300, 300)); OppeUi.At(ka.rectTransform, MID, new Vector2(470, -20), new Vector2(330, 330)); ka.rectTransform.localScale = new Vector3(-1, 1, 1); var lo = new Plaat[n]; int karus = 0; int rida = n > 5 ? (n + 1) / 2 : n;
                for (int i = 0; i < n; i++) { int k = i; bool sees = false; int rw = i / rida, mm = Mathf.Min(rida, n - rw * rida); lo[i] = Kaart(l, "", KL_E[m], new Vector2(-330 + (i % rida - (mm - 1) * .5f) * 158, (n > 5 ? 95 : 10) - rw * 165), new Vector2(148, 148), () => { if (sees) return; sees = true; int nr = karus++; StartCoroutine(Lenda(lo[k].Root, new Vector2(340 + nr % 5 * 62, 60 + nr / 5 * 70))); StartCoroutine(Vaiksem(lo[k].Root)); lo[k].Root.SetAsLastSibling(); Arv(karus); }); }
                yield return Talk(tookoda[2]); if (esimene) yield return Pilt("e_karu_" + e.Id); int ri = 0; yield return Oota(() => karus >= n, .12f, () => { if (ri < n) lo[ri++].B.onClick.Invoke(); }); yield return new WaitForSeconds(.5f);
                if (esimene || Fookus.Span > 5) { yield return Talk(tookoda[3]); var val = Valikud(n, Fookus.Kergem ? 2 : 3); yield return ValiKaart(l, val.Select(x => x.ToString()).ToList(), null, val.IndexOf(n), -305, new Vector2(230, 170), x => LoeUuesti(lo), esimene ? "e_mitu_" + e.Id : null, 110, k => Arv(val[k])); } yield return Talk(esimene ? tookoda[4] : Kiida()); esimene = false; P(m, G(m) - n); Sulge(g);
            }
            PlayerPrefs.SetString(V("ehitus"), e.Id); P("kiht", 0); SeisuRiba();
        }
        IEnumerator Vaiksem(RectTransform r) { float t = 0; while (t < .35f && r != null) { t += Time.unscaledDeltaTime; r.localScale = Vector3.one * Mathf.Lerp(1, .46f, t / .35f); yield return null; } }
        IEnumerator LoeUuesti(Plaat[] lo) { yield return Talk(tookoda[5]); for (int i = 0; i < lo.Length; i++) { Kuma(lo[i], true); Arv(i + 1); yield return new WaitForSeconds(Auto ? .04f : .85f); Kuma(lo[i], false); } }

        // ---------- ehitamine ----------
        readonly Dictionary<string, KeyValuePair<Vector3, float>> kodud = new Dictionary<string, KeyValuePair<Vector3, float>>();
        LoheViil.Hahm Too(string id, Vector3 p, Vector3 vaata) { LoheViil.Hahm h; if (!hahmud.TryGetValue(id, out h)) { h = Tegelane(id, p, Vector3.back); kodud[id] = new KeyValuePair<Vector3, float>(p + Vector3.down * 500, 0); } else if (!kodud.ContainsKey(id)) kodud[id] = new KeyValuePair<Vector3, float>(h.Pos, h.gameObject.transform.eulerAngles.y); h.gameObject.SetActive(true); h.Teleport(p, U.Yaw(U.Flat(vaata - p))); return h; }
        void KojuTagasi() { foreach (var kv in kodud) { LoheViil.Hahm h; if (hahmud.TryGetValue(kv.Key, out h)) h.Teleport(kv.Value.Key, kv.Value.Value); } kodud.Clear(); }
        static string Kes(string r) { return r.StartsWith("@") ? r.Substring(1, r.IndexOf(':') - 1) : "klotsu"; }
        Vector3 Ymber(Ehitis e, float nurk, float r) { for (int i = 0; i < 12; i++) { var q = e.P + Quaternion.Euler(0, e.Yaw + nurk + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 26, 0) * Vector3.forward * r; if (S.Walk(q)) return On(q); } return S.Vaba(new Vector2(e.P.x, e.P.z), .5f, true); }
        void EhitusKaamera(Ehitis e, Vector3 siht0, float kaugus)
        {
            var c0 = e.P + Vector3.up * (siht0.y - e.P.y + .3f); float best = -1e9f; var cp = c0 + Vector3.up * 5; for (int a = 0; a < 360; a += 12) for (int ri = 0; ri < 4; ri++) for (int hi = 0; hi < 2; hi++) { var d = Quaternion.Euler(0, e.Yaw + a, 0) * Vector3.forward; float R0 = kaugus * (1.1f - ri * .13f); var c = c0 + d * R0 + Vector3.up * (kaugus * (.14f + hi * .22f)); if (c.y < H(c) + 1.2f) c.y = H(c) + 1.2f; float s = Mathf.Cos((a - 25) * Mathf.Deg2Rad) * 2 - ri * .5f - hi * .4f; if (s <= best || S.VabaJoon(c0, c, .2f) < (c - c0).magnitude - .05f || S.VabaJoon(e.P + Vector3.up * .7f, c, .1f) < (c - e.P).magnitude - 1.2f || Varjab(c0, c, 1.5f) && (s -= 1.3f) <= best) continue; best = s; cp = c; }
            foreach (var kv in hahmud) if (kv.Value.gameObject.activeInHierarchy && Ees(kv.Value.Pos, c0, cp, 1.5f)) Korvale(e, c0, cp, p => kv.Value.Teleport(p, U.Yaw(U.Flat(e.P - p)))); if (Ees(K.transform.position, c0, cp, 1.3f)) Korvale(e, c0, cp, p => K.Teleport(p, U.Yaw(U.Flat(e.P - p)))); Rivi(e, c0, cp);
            var lk = c0; CamRig.I.Shot(q => cp, q => lk, 50);
        }
        /// ehitajad seisavad pildis ehituse kõrval (sama kaugel kui ehitus, mitte kaamera ees ega ehituse taga)
        void Rivi(Ehitis e, Vector3 a, Vector3 c)
        {
            var f = U.Flat(a - c); float L = f.magnitude; if (L < .5f) return; f /= L; var s = Vector3.Cross(Vector3.up, f); var voetud = new List<Vector3>();
            System.Func<Vector3, float, float, float> hind = (q, r, alla) =>
            {
                var o = U.Flat(q - c); float z = Vector3.Dot(o, f), x = Mathf.Abs(Vector3.Dot(o, s)); if (z < L * .86f || z > L + e.R + 5 || x > z * .72f - r * .6f || x < z * (e.R * .6f + r) / L) return 99; float m = Mathf.Abs(z - L) * .25f + x / z; foreach (var v in voetud) if (Vector3.Dot(U.Flat(v - c), s) * Vector3.Dot(o, s) > 0) m += .5f; if (m >= alla || !S.Walk(q)) return 99; var w = On(q); if (Mathf.Abs(w.y - e.P.y) > 1.3f) return 99;
                foreach (var v in voetud) if (U.Flat(v - q).magnitude < r + .9f) return 99; return S.VabaJoon(c, w + Vector3.up * 1.3f, .12f) < (w + Vector3.up * 1.3f - c).magnitude - .1f ? 99 : m; // kallis vaatejoon ainult siis, kui koht on senisest parem
            };
            System.Action<Vector3, float, System.Action<Vector3>> sea = (nyyd, r, vii) =>
            {
                float best = hind(nyyd, r, 99) - .4f; var bp = nyyd; if (best > 50) best = 90; if (best < 0) best = -1; for (float z = L * .88f; z < L + e.R + 4; z += .9f) for (float x = -z * .72f; x <= z * .72f; x += .7f) { var q = c + f * z + s * x; float h = hind(q, r, best); if (h < best) { best = h; bp = q; } }
                if ((bp - nyyd).sqrMagnitude > .01f) { bp = On(bp); vii(bp); } voetud.Add(bp);
            };
            foreach (var kv in hahmud.OrderBy(q => q.Key == "tonu" ? 0 : 1)) { var h = kv.Value; if (kv.Key != "lohe" && h.gameObject.activeInHierarchy && U.Flat(h.Pos - e.P).magnitude < e.R + 6) sea(h.Pos, 1.1f, p => h.Teleport(p, U.Yaw(U.Flat(e.P - p)))); }
            sea(K.transform.position, .7f, p => K.Teleport(p, U.Yaw(U.Flat(e.P - p))));
        }
        /// kaamera ees seisja astub ehituse kõrvale
        void Korvale(Ehitis e, Vector3 a, Vector3 c, System.Action<Vector3> vii) { for (float r = e.R * .6f + 1.6f; r < e.R + 7; r += 1.2f) for (int i = 0; i < 12; i++) { var q = e.P + Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 30 + 90, 0) * U.Flat(c - a).normalized * r; if (!S.Walk(q) || Ees(q, a, c, 1.9f) || U.Flat(q - K.transform.position).magnitude < 1.5f || hahmud.Values.Any(h => h.gameObject.activeInHierarchy && U.Flat(h.Pos - q).magnitude < 1.5f)) continue; vii(On(q)); return; } }
        static bool Ees(Vector3 q, Vector3 a, Vector3 c, float r) { { var f = U.Flat(a - c); float L = f.magnitude; if (L > .1f) { f /= L; var o = U.Flat(q - c); float z = Vector3.Dot(o, f), x = Mathf.Abs(Vector3.Cross(f, o).y); if (z > 0 && z < Mathf.Min(L * .62f, 6) && x < z * .85f + .6f && c.y < q.y + 4.5f) return true; } } // kaamera lähedal külje peal täidab poole pildist
            var d = U.Flat(c - a); float L2 = d.sqrMagnitude, t = L2 < .01f ? 0 : Mathf.Clamp01(Vector3.Dot(U.Flat(q - a), d) / L2); return t > .02f && U.Flat(a + (c - a) * t - q).magnitude < r && Mathf.Lerp(a.y, c.y, t) < q.y + 3.2f || U.Flat(q - c).magnitude < r + .6f && c.y < q.y + 4; }
        /// kas mõni tegelane (või Klotsu) jääb kaamera ja sihi vahele
        bool Varjab(Vector3 a, Vector3 c, float r, string v1 = null, bool klotsu = true)
        {
            System.Func<Vector3, bool> ees = q => Ees(q, a, c, r);
            foreach (var kv in hahmud) if (kv.Value.gameObject.activeInHierarchy && kv.Value.Id != v1 && ees(kv.Value.Pos)) return true; return klotsu && ees(K.transform.position);
        }
        public class Lohista : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public System.Action<Vector2> Lahti; public bool Hoiab; RectTransform r, v; void Awake() { r = (RectTransform)transform; v = (RectTransform)r.parent; }
            public void OnPointerDown(PointerEventData e) { Hoiab = true; OnDrag(e); } public void OnDrag(PointerEventData e) { Vector2 q; if (RectTransformUtility.ScreenPointToLocalPointInRectangle(v, e.position, e.pressEventCamera, out q)) r.localPosition = new Vector3(q.x, q.y, 0); } public void OnPointerUp(PointerEventData e) { Hoiab = false; Lahti(r.localPosition); }
        }
        Vector2 Ekraanil(RectTransform p, Vector3 w) { var sp = CamRig.I.Cam.WorldToScreenPoint(w); Vector2 q; var cv = hud.Play.GetComponentInParent<Canvas>(); RectTransformUtility.ScreenPointToLocalPointInRectangle(p, sp, cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null, out q); return q; }
        IEnumerator Kiht(Ehitis e, int k)
        {
            var kih = e.K[k]; var gh = kih.Select(t => Pane(e, k, t, true)).ToList(); var keskp = Vector3.zero; foreach (var t in kih) keskp += Maailm(e, k, t) / kih.Count; EhitusKaamera(e, keskp, Mathf.Max(6.5f, e.R * 1.7f + 2.5f)); yield return new WaitForSeconds(Auto ? .3f : .8f); var juur = (RectTransform)hud.Play; if (k == 0 || k == 2) ShotReq = "e_" + e.Id + "_" + k; if (Auto) yield return new WaitForSeconds(.25f);
            for (int i = 0; i < kih.Count; i++)
            {
                var t = kih[i]; var rg = OppeUi.Ring(juur, "siht", new Color(1, .82f, .25f, .75f)); rg.raycastTarget = false; OppeUi.At(rg.rectTransform, MID, Vector2.zero, new Vector2(150, 150)); var rs = OppeUi.Ring(rg.transform, "sees", new Color(.35f, .85f, 1, .55f)); rs.raycastTarget = false; OppeUi.Place(rs.rectTransform, .12f, .12f, .88f, .88f);
                var kl = OppeUi.Raw(juur, OppeUi.Emoji(KL_E[t.M]), new Vector2(190, 190)); kl.raycastTarget = true; var kr = kl.rectTransform; OppeUi.At(kr, MID, new Vector2(0, -330), new Vector2(190, 190)); var lohi = kl.gameObject.AddComponent<Lohista>(); bool ok = false; int mooda = 0; float at = 0; lohi.Lahti = q => { if (ok) return; var s = Ekraanil(juur, Maailm(e, k, t)); if ((q - s).magnitude < (mooda < 2 ? 150 : 420)) ok = true; else { mooda++; Sfx.I.Play("tip", .5f); StartCoroutine(Lenda(kr, new Vector2(0, -330))); } };
                while (!ok) { at += Time.deltaTime; var s = Ekraanil(juur, Maailm(e, k, t)); rg.rectTransform.localPosition = new Vector3(s.x, s.y, 0); rg.rectTransform.localScale = Vector3.one * (1 + .14f * Mathf.Sin(at * 6)); gh[i].SetActive(Mathf.Sin(at * 6) > -.75f); if (!lohi.Hoiab) kr.localScale = Vector3.one * (1 + .05f * Mathf.Sin(at * 4)); if (Auto && at > .35f) ok = true; yield return null; }
                Destroy(rg.gameObject); Destroy(kl.gameObject); Destroy(gh[i]); var g = Pane(e, k, t); Sfx.I.Play("plumps", .8f, .9f + i * .08f); Arv(i + 1); StartCoroutine(Hypata(g.transform)); yield return new WaitForSeconds(Auto ? .1f : .55f);
            }
            P("kiht", k + 1); Sfx.I.Play("chime", .7f);
        }
        IEnumerator Hypata(Transform t) { float a = 0; while (a < .35f && t != null) { a += Time.deltaTime; t.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(a / .35f * Mathf.PI)) * .35f * (1 - a / .35f); yield return null; } if (t != null) t.localPosition = Vector3.zero; }

        /// kogu ehitus: retsept → käru → koht → kihid → tänu
        IEnumerator Ehita(Ehitis e)
        {
            kokku = oige = pausid = 0; palveKaib = true; float t0 = Time.time; bool jatk = PlayerPrefs.GetString(V("ehitus"), "") == e.Id; var tonuK = hahmud["tonu"].Pos;
            if (!jatk)
            {
                if (!Jatkub(e)) { yield return Retsept(e, x => { }); palveKaib = false; yield break; }
                yield return Mine(tonuK, 3.4f, "MINE EHITAJA TÕNU JUURDE", e.Read[0]); yield return Kohtu("tonu", "e_tonu"); if (Hulk("ehitised").Count == 0) yield return Talk(tookoda[0]); yield return Talk(e.Read[0]); bool ok = false; yield return Retsept(e, x => ok = x); if (!ok) { Tagasi(); palveKaib = false; yield break; } yield return Karu(e);
            }
            // käruga kohale: linn on suur, ehitusele sõidame
            yield return Soida(Ymber(e, 10, e.R + 2.5f), e.P); var tonu = Too("tonu", Ymber(e, 75, e.R + 1.4f), e.P); Too2(tonu); var vahe = e.Read.Skip(1).Take(Mathf.Max(0, e.Read.Count - 2)).Where(r => !r.Contains("Pööra")).ToList(); int nr = 0; var siin = new List<string>(); foreach (var id in e.Read.Select(Kes).Distinct()) if (id != "tonu" && id != "klotsu") { Too(id, Ymber(e, -70 - nr++ * 34, e.R + 1.6f), e.P); siin.Add(id); }
            K.Face(e.P); EhitusKaamera(e, e.P + Vector3.up * e.Korgus * .5f, e.R * 2 + 4); yield return new WaitForSeconds(.4f); if (!jatk) foreach (var r in vahe) yield return Talk(r); if (Hulk("ehitised").Count < 2 || jatk) yield return Talk(tookoda[8]); if (!jatk) yield return Talk(tookoda[9]);
            int k = G("kiht"), kihte = Mathf.Max(2, Fookus.Pikkus(2, 5)); if (Linnas && e.Id != "lohetorn") kihte = 9; for (int q = 0; q < kihte && k < e.K.Count; q++) { yield return Kiht(e, k); k++; }
            if (k < e.K.Count) { EhitusKaamera(e, e.P + Vector3.up * e.Korgus * .5f, e.R * 2 + 3); yield return Talk(tookoda[10]); }
            else
            {
                HulgaLisa("ehitised", e.Id); PlayerPrefs.SetString(V("ehitus"), ""); P("kiht", 0); Takista(e); EhitusKaamera(e, e.P + Vector3.up * e.Korgus * .55f, e.R * 2 + 4); StartCoroutine(Konfetid(e.P + Vector3.up * (e.Korgus + .5f))); if (e.Id == "tuuleveski") { yield return Talk(e.Read.First(r => r.Contains("Pööra"))); yield return Kuldne("PÖÖRA TIIVAD"); tiivikuHoog = 40; Sfx.I.Play("chime", .8f); }
                yield return new WaitForSeconds(.35f); ShotReq = "e_" + e.Id + "_valmis"; yield return Talk(tookoda[11]); foreach (var id in siin) hahmud[id].Anim("Happy"); yield return Talk(e.Read[e.Read.Count - 1]); yield return Talk(tookoda[12]); P("tahti", G("tahti") + 1); SeisuRiba();
            }
            Fookus.Lopp("ehitus_" + e.Id, k, kokku, oige, pausid, Time.time - t0, 2, 11); Log.Add("ehitus " + e.Id + " kihte " + k + "/" + e.K.Count + " " + oige + "/" + kokku); palveKaib = false; Tagasi(); yield return new WaitForSeconds(Auto ? .3f : 1); KojuTagasi();
        }
        void Too2(LoheViil.Hahm h) { h.Anim("Talk"); }

        // ---------- käruga / rattaga sõit: pikk tee jääb vahele ----------
        Plaat soiduNupp; bool soidab;
        IEnumerator Soida(Vector3 p, Vector3 vaata)
        {
            if ((K.transform.position - p).magnitude < 30) { K.Teleport(p, U.Yaw(U.Flat(vaata - p))); yield break; } hud.FadeTo = 1; yield return new WaitForSeconds(.7f); Sfx.I.Play("plumps", .4f); K.Teleport(p, U.Yaw(U.Flat(vaata - p))); if (Ber != null && Ber.Follow != null) Ber.Teleport(On(p - K.transform.forward * 1.6f)); if (loheSabas) hahmud["lohe"].Teleport(On(p - K.transform.forward * 2.6f), K.Yaw); Tagasi(); yield return Laeb(); hud.FadeTo = 0; yield return new WaitForSeconds(Auto ? .2f : .7f);
        }
        /// kõndides pika tee ajal: nupp SÕIDA viib teele 25 m enne sihti
        void SoiduKaader(Vector3 kp)
        {
            bool naha = onSiht && !soidab && G("samm") >= 2 && G("ohtu") > 0 && !raagib && rada != null && rada.Count > 2 && (siht - kp).magnitude > 130 && !CamRig.I.Film; if (soiduNupp == null && naha) { soiduNupp = OppeUi.TeePlaat(hud.Play, "soida", OppeUi.KuldHele, OppeUi.Kuld, OppeUi.KuldTume, 10, false, () => { if (!soidab && onSiht) StartCoroutine(SoidaSihile()); }); OppeUi.At(soiduNupp.Root, new Vector2(0, 1), new Vector2(232, -296), new Vector2(118, 118)); var im = OppeUi.Raw(soiduNupp.Sisu, OppeUi.Emoji("🚲"), new Vector2(88, 88)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(88, 88)); }
            if (soiduNupp != null && soiduNupp.Root.gameObject.activeSelf != naha) soiduNupp.Root.gameObject.SetActive(naha); if (Auto && naha && (Linnas || Kaua) && !soidab) StartCoroutine(SoidaSihile());
        }
        IEnumerator SoidaSihile() { soidab = true; if (Auto) K.GoPath(new List<Vector3>(), 0); var p = rada[0]; float d = 0; for (int i = rada.Count - 1; i > 0; i--) { float L = (rada[i] - rada[i - 1]).magnitude; if (d + L >= 22) { p = Vector3.Lerp(rada[i], rada[i - 1], (22 - d) / L); break; } d += L; } p = S.Vaba(new Vector2(p.x, p.z), .5f, true); var s = siht; yield return Soida(p, s); soidab = false; seisT = 0; if (onSiht) StartCoroutine(Otsi()); }
    }
}
