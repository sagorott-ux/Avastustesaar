// Kuressaare elanikud, kellel pole veel oma 3D-mudelit (O-288): sujuvate kujudega loomad püsti, riided ja tunnused loo järgi (lugu_*.json „kes“).
// Üks võrk ja üks palett-materjal tegelase kohta (telefon: 1 kutse, ~2–3 tuhat kolmnurka). Kasutab Loomake liikumist; kui Tripo mudel tuleb, asendab see kuju.
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public class KuresElanik
    {
        /// sees ainult Kuressaare loos (Lohesaare klotsikujud jäävad samaks)
        public static bool Sees;
        static readonly HashSet<string> ID = new HashSet<string> { "leopold", "hoiu", "ken", "kustav", "ruudi", "salme", "rasmus", "mari", "august", "tonu2", "lotte" };
        public static bool Olemas(string id) { return Sees && ID.Contains(id); }

        readonly MeshB m = new MeshB(); static Color H(string s) { return U.Hex(s); }
        void Ball(Vector3 c, Vector3 r, Color k, int seg = 14, Quaternion? q = null) { m.Sphere(c, r, seg, q ?? Quaternion.identity, Pal.Uv(k)); }
        void Ball(float x, float y, float z, float rx, float ry, float rz, Color k, int seg = 14) { Ball(new Vector3(x, y, z), new Vector3(rx, ry, rz), k, seg); }
        void Cyl(Vector3 c, float r, float h, Color k, float r2 = -1, int seg = 14) { m.Cyl(c + Vector3.up * h * .5f, r, h, seg, Quaternion.identity, Pal.Uv(k), 0, true, r2); }
        /// jäse otsast otsa, ümarad otsad
        void Varb(Vector3 a, Vector3 b, float r, float r2, Color k, int seg = 10)
        {
            var d = b - a; m.Cyl((a + b) * .5f, r, d.magnitude, seg, Quaternion.FromToRotation(Vector3.up, d), Pal.Uv(k), 0, false, r2); Ball(a, Vector3.one * r, k, seg); Ball(b, Vector3.one * r2, k, seg);
        }
        void Silmad(Vector3 c, float sep, float r, float yaw = 12)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var q = Quaternion.Euler(0, s * yaw, 0); var f = q * Vector3.forward; var p = c + Vector3.right * s * sep; Ball(p, new Vector3(r, r * 1.15f, r * .55f), Color.white, 12, q); Ball(p + f * r * .32f, new Vector3(r * .62f, r * .78f, r * .42f), H("#2a1a10"), 10, q); Ball(p + f * r * .68f + new Vector3(r * .2f, r * .28f, 0), Vector3.one * r * .2f, Color.white, 6);
            }
        }
        /// naeratus kera pinnal
        void Suu(Vector3 c, Vector3 r, float el, float lai, float t, Color k)
        {
            Vector3 pr = Vector3.zero; for (int i = 0; i <= 8; i++) { float a = Mathf.Lerp(-lai, lai, i / 8f), e = el + Mathf.Sin(i / 8f * Mathf.PI) * 9; var d = Quaternion.Euler(e, a, 0) * Vector3.forward; var p = c + Vector3.Scale(d, r) * 1.01f; if (i > 0) Varb(pr, p, t, t, k, 6); pr = p; }
        }
        /// keha: jalad, kere riides, kõht, käed (käpp näha), saba eraldi
        void Keha(Color karv, Color riie, Color kohtu, float w = 1, bool pyksid = false, Color? pk = null)
        {
            var jk = pyksid ? pk ?? riie : karv; for (int s = -1; s <= 1; s += 2)
            {
                Varb(new Vector3(s * .2f * w, .5f, 0), new Vector3(s * .22f * w, .14f, .02f), .15f * w, .12f * w, jk); Ball(s * .23f * w, .09f, .1f, .14f, .1f, .2f, karv, 12);
                var o = new Vector3(s * .4f * w, 1.14f, 0); var k = new Vector3(s * .6f * w, .82f, .06f); var p = new Vector3(s * .56f * w, .62f, .22f); Varb(o, k, .13f, .11f, riie); Varb(k, p, .11f, .09f, riie); Ball(p + (p - k).normalized * .06f, Vector3.one * .115f, karv, 12);
            }
            Ball(0, .86f, 0, .45f * w, .54f, .38f * w, riie, 20); if (kohtu != riie) Ball(0, .84f, .1f * w, .33f * w, .44f, .31f * w, kohtu, 16);
        }
        public static GameObject Tee(string id, Transform parent, out float h) { var e = new KuresElanik(); h = e.Kuju(id); return e.m.Go("kuju", parent, Pal.Mat); }

        float Kuju(string id)
        {
            var must = H("#231a18"); var kuld = H("#f2c230"); var valge = H("#fbf6ec");
            switch (id)
            {
                case "leopold":
                    {   // kapibaara linnapea: nüri koon, väikesed kõrvad, veinipunane vest, kuldkett, silinder
                        var ka = H("#a8743f"); var he = H("#c99a63"); Keha(ka, ka, he, 1.16f); Ball(0, .88f, .02f, .55f, .46f, .455f, H("#8a2436"), 20); Ball(0, .84f, .16f, .2f, .42f, .335f, valge, 14); for (int i = 0; i < 3; i++) Ball(0, .62f + i * .16f, .49f - Mathf.Abs(i - 1) * .02f, .03f, .03f, .02f, kuld, 6);
                        for (int i = 0; i <= 12; i++) { float a = Mathf.Lerp(-72, 72, i / 12f) * Mathf.Deg2Rad; Ball(Mathf.Sin(a) * .43f, 1.2f - Mathf.Cos(a) * .24f, .2f + Mathf.Cos(a) * .24f, .042f, .042f, .03f, kuld, 7); } Ball(0, .9f, .5f, .1f, .1f, .035f, kuld, 12); Ball(0, .9f, .53f, .055f, .055f, .02f, H("#d8303a"), 10);
                        Ball(0, 1.6f, -.02f, .33f, .31f, .33f, ka, 20); Ball(0, 1.55f, .24f, .285f, .27f, .34f, ka, 20); Ball(0, 1.53f, .46f, .27f, .26f, .2f, ka, 20); Ball(0, 1.44f, .5f, .235f, .17f, .165f, he, 16); Ball(0, 1.63f, .625f, .17f, .115f, .055f, H("#5a3a22"), 14); for (int s = -1; s <= 1; s += 2) { Ball(s * .1f, 1.64f, .672f, .035f, .03f, .015f, must, 8); Ball(s * .25f, 1.87f, -.14f, .06f, .085f, .05f, ka, 10); Ball(s * .25f, 1.87f, -.1f, .035f, .055f, .025f, H("#7c4f2c"), 8); }
                        Silmad(new Vector3(0, 1.76f, .2f), .235f, .062f, 46); Suu(new Vector3(0, 1.44f, .5f), new Vector3(.235f, .17f, .165f), 14, 44, .013f, must); Cyl(new Vector3(0, 1.87f, -.06f), .34f, .035f, must, -1, 20); Cyl(new Vector3(0, 1.88f, -.06f), .23f, .42f, must, .25f, 20); Cyl(new Vector3(0, 1.91f, -.06f), .24f, .08f, H("#8a2436"), -1, 20); return 2.32f;
                    }
                case "hoiu":
                    {   // hamster kaupmees: põsed, triibuline põll, kaal näpus
                        var ka = H("#e0a04e"); Keha(ka, ka, valge, 1.12f); Ball(0, .82f, .06f, .46f, .42f, .40f, H("#3f7f6a"), 18); for (int i = -2; i <= 2; i++) if (i % 2 == 0) Ball(i * .13f, .8f, .42f - Mathf.Abs(i) * .03f, .035f, .34f, .05f, valge, 8);
                        Ball(0, 1.55f, .02f, .4f, .34f, .36f, ka, 20); for (int s = -1; s <= 1; s += 2) { Ball(s * .22f, 1.44f, .18f, .2f, .17f, .19f, valge, 14); Ball(s * .28f, 1.86f, -.02f, .12f, .13f, .05f, ka, 12); Ball(s * .28f, 1.86f, .025f, .075f, .085f, .03f, H("#f0a8a0"), 10); } Ball(0, 1.53f, .38f, .05f, .04f, .04f, H("#e2736f"), 8);
                        Silmad(new Vector3(0, 1.62f, .32f), .15f, .07f, 16); Suu(new Vector3(0, 1.44f, .14f), new Vector3(.24f, .2f, .23f), 10, 26, .012f, must); Cyl(new Vector3(0, 1.84f, 0), .2f, .1f, H("#3f7f6a"), .17f, 16); Varb(new Vector3(.62f, .62f, .3f), new Vector3(.62f, .9f, .3f), .015f, .015f, kuld, 6); Varb(new Vector3(.44f, .9f, .3f), new Vector3(.8f, .9f, .3f), .015f, .015f, kuld, 6); foreach (var x in new[] { .46f, .78f }) Ball(x, .72f, .3f, .1f, .03f, .1f, kuld, 10); return 1.98f;
                    }
                case "ken":
                    {   // tiiger kellalööja: triibud, sinine vormikuub, kuldnööbid, kelluke
                        var ka = H("#f08a24"); Keha(ka, H("#28427c"), H("#28427c"), 1, true, H("#1c2c52")); for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) Ball(s * .1f, .62f + i * .14f, .375f - Mathf.Abs(i - 1.5f) * .02f, .025f, .025f, .02f, kuld, 6);
                        Ball(0, 1.58f, .02f, .37f, .34f, .33f, ka, 20); for (int s = -1; s <= 1; s += 2) { Ball(s * .1f, 1.46f, .28f, .13f, .11f, .12f, valge, 12); Ball(s * .26f, 1.87f, -.02f, .11f, .11f, .06f, ka, 12); Ball(s * .26f, 1.87f, .03f, .065f, .065f, .03f, valge, 8); for (int i = 0; i < 3; i++) Varb(new Vector3(s * .37f, 1.5f + i * .1f, .02f), new Vector3(s * (.29f - i * .02f), 1.49f + i * .1f, .2f), .018f, .008f, must, 6); Varb(new Vector3(s * .07f, 1.93f - .02f, .02f), new Vector3(s * .05f, 1.8f, .25f), .02f, .01f, must, 6); }
                        Varb(new Vector3(0, 1.93f, .04f), new Vector3(0, 1.8f, .27f), .022f, .01f, must, 6); Ball(0, 1.53f, .39f, .055f, .04f, .04f, H("#d86a5e"), 8); Silmad(new Vector3(0, 1.65f, .3f), .14f, .07f, 14); Suu(new Vector3(0, 1.45f, .2f), new Vector3(.2f, .15f, .2f), 14, 34, .012f, must);
                        for (int i = 0; i < 5; i++) { var a = new Vector3(Mathf.Sin(i * .5f) * .16f, .5f + i * .1f, -.4f - i * .09f); var b = new Vector3(Mathf.Sin((i + 1) * .5f) * .16f, .5f + (i + 1) * .1f, -.4f - (i + 1) * .09f); Varb(a, b, .06f, .058f, i % 2 == 0 ? ka : must, 8); }
                        Cyl(new Vector3(.58f, .48f, .3f), .1f, .15f, kuld, .05f, 12); Ball(.58f, .48f, .3f, .03f, .03f, .03f, must, 6); Cyl(new Vector3(0, 1.88f, 0), .22f, .12f, H("#28427c"), .25f, 16); Cyl(new Vector3(0, 1.88f, .1f), .2f, .02f, must, -1, 14); return 2.02f;
                    }
                case "kustav":
                    {   // bernhardiin linnuse valvur: valge koon, rippkõrvad, kiivri asemel punane barett, mantel, oda
                        var pr = H("#a05426"); Keha(valge, H("#7c2b2b"), H("#7c2b2b"), 1.18f, true, H("#4a3a34")); Ball(0, .9f, -.06f, .56f, .52f, .46f, H("#5c1f22"), 18); Cyl(new Vector3(0, .62f, 0), .5f, .09f, H("#3a2618"), -1, 18); Ball(0, .665f, .5f, .07f, .06f, .03f, kuld, 8); Ball(0, 1.16f, .28f, .12f, .08f, .05f, kuld, 10);
                        Ball(0, 1.62f, 0, .4f, .36f, .36f, pr, 20); Ball(0, 1.64f, .04f, .13f, .37f, .345f, valge, 14); Ball(0, 1.48f, .28f, .24f, .18f, .22f, valge, 16); Ball(0, 1.55f, .49f, .08f, .06f, .05f, must, 10); for (int s = -1; s <= 1; s += 2) { Ball(new Vector3(s * .4f, 1.52f, -.02f), new Vector3(.08f, .24f, .15f), H("#6d3516"), 12, Quaternion.Euler(0, 0, s * 12)); Ball(s * .12f, 1.4f, .36f, .12f, .12f, .1f, valge, 12); Varb(new Vector3(s * .21f, 1.79f, .31f), new Vector3(s * .09f, 1.76f, .36f), .02f, .02f, H("#6d3516"), 6); }
                        Silmad(new Vector3(0, 1.68f, .31f), .15f, .065f, 16); Suu(new Vector3(0, 1.46f, .26f), new Vector3(.22f, .18f, .22f), 34, 28, .012f, must); Ball(.05f, 1.96f, -.02f, .34f, .1f, .32f, H("#b3262e"), 16); Ball(.05f, 2.06f, -.02f, .03f, .03f, .03f, kuld, 6);
                        Varb(new Vector3(.69f, .05f, .28f), new Vector3(.69f, 2.35f, .28f), .03f, .03f, H("#6a4526"), 8); Cyl(new Vector3(.69f, 2.35f, .28f), .07f, .25f, H("#c9ced6"), .005f, 8); Ball(new Vector3(0, .6f, -.55f), new Vector3(.1f, .1f, .3f), valge, 10, Quaternion.Euler(-35, 0, 0)); return 2.1f;
                    }
                case "ruudi":
                    {   // põrsas (laps): roosa, sinised traksid, värvised käpad
                        var ro = H("#f4a9a6"); var si = H("#3a78c8"); Keha(ro, H("#f7e27a"), H("#f7e27a"), 1.05f, true, si); Ball(0, .68f, .02f, .48f, .34f, .42f, si, 16); for (int s = -1; s <= 1; s += 2) { Varb(new Vector3(s * .2f, .95f, .33f), new Vector3(s * .17f, 1.28f, .16f), .03f, .03f, si, 6); Ball(s * .2f, .93f, .38f, .035f, .035f, .02f, kuld, 6); Ball(new Vector3(s * .25f, 1.9f, .02f), new Vector3(.1f, .15f, .05f), ro, 10, Quaternion.Euler(28, 0, -s * 26)); }
                        Ball(0, 1.56f, 0, .41f, .37f, .37f, ro, 20); Ball(0, 1.5f, .34f, .16f, .12f, .09f, H("#ea8580"), 14); for (int s = -1; s <= 1; s += 2) { Ball(s * .055f, 1.5f, .42f, .025f, .04f, .015f, H("#a14a48"), 6); Ball(s * .27f, 1.46f, .25f, .07f, .05f, .04f, H("#ee8e8a"), 8); } Silmad(new Vector3(0, 1.65f, .32f), .15f, .08f, 16); Suu(new Vector3(0, 1.48f, .06f), new Vector3(.34f, .3f, .34f), 16, 22, .013f, H("#8a3a38"));
                        Ball(.56f, .6f, .3f, .08f, .06f, .06f, H("#e0392f"), 8); Ball(-.56f, .6f, .3f, .08f, .06f, .06f, H("#2f9e4f"), 8); for (int i = 0; i < 8; i++) { float a = i * .9f; Ball(Mathf.Cos(a) * .06f, .72f + Mathf.Sin(a) * .06f, -.42f - i * .018f, .025f, .025f, .025f, ro, 6); } return 2f;
                    }
                case "salme":
                    {   // küülik vanaema: hall, prillid, lilla sall, kudumiskorv
                        var ha = H("#b9b2aa"); Keha(ha, H("#7b5ea7"), H("#7b5ea7"), 1.05f); Cyl(new Vector3(0, .2f, 0), .5f, .55f, H("#6d4f98"), .42f, 18); Ball(0, 1.22f, .02f, .42f, .14f, .34f, H("#efd9e8"), 16); Ball(0, 1.12f, .32f, .1f, .1f, .05f, H("#efd9e8"), 8);
                        Ball(0, 1.58f, .02f, .33f, .31f, .31f, ha, 18); for (int s = -1; s <= 1; s += 2) { Ball(s * .08f, 1.48f, .27f, .1f, .085f, .09f, valge, 10); Ball(new Vector3(s * .15f, 2.12f, -.04f), new Vector3(.08f, .34f, .05f), ha, 12, Quaternion.Euler(0, 0, -s * 9)); Ball(new Vector3(s * .15f, 2.12f, 0), new Vector3(.045f, .27f, .025f), H("#e9b3ae"), 10, Quaternion.Euler(0, 0, -s * 9)); for (int i = 0; i < 12; i++) { float a = i * .5236f, b = a + .5236f; var c = new Vector3(s * .135f, 1.63f, .345f); Varb(c + new Vector3(Mathf.Cos(a) * .1f, Mathf.Sin(a) * .1f, 0), c + new Vector3(Mathf.Cos(b) * .1f, Mathf.Sin(b) * .1f, 0), .011f, .011f, kuld, 5); } }
                        Ball(0, 1.54f, .36f, .04f, .03f, .03f, H("#d9807c"), 8); Silmad(new Vector3(0, 1.63f, .28f), .13f, .062f, 14); Suu(new Vector3(0, 1.5f, .16f), new Vector3(.2f, .16f, .2f), 16, 26, .011f, must); Cyl(new Vector3(.62f, .34f, .26f), .14f, .16f, H("#b98545"), .18f, 14); Ball(.58f, .54f, .24f, .09f, .09f, .09f, H("#d8303a"), 10); Ball(.68f, .54f, .3f, .08f, .08f, .08f, H("#3a78c8"), 10); return 2.2f;
                    }
                case "rasmus":
                    {   // kutsikas (laps): pruun, rippkõrvad, punane särk
                        var pr = H("#b97a45"); Keha(pr, H("#d8352f"), H("#d8352f"), 1, true, H("#35507a")); Ball(0, 1.58f, 0, .38f, .35f, .35f, pr, 20); Ball(0, 1.48f, .26f, .18f, .14f, .17f, valge, 14); Ball(0, 1.55f, .42f, .06f, .045f, .04f, must, 8); for (int s = -1; s <= 1; s += 2) Ball(new Vector3(s * .37f, 1.54f, 0), new Vector3(.07f, .22f, .13f), H("#7a4a26"), 12, Quaternion.Euler(0, 0, s * 14));
                        Ball(.14f, 1.68f, .25f, .13f, .13f, .1f, H("#7a4a26"), 10); Silmad(new Vector3(0, 1.66f, .3f), .14f, .08f, 14); Suu(new Vector3(0, 1.47f, .25f), new Vector3(.17f, .14f, .17f), 28, 32, .012f, must); Varb(new Vector3(0, .6f, -.36f), new Vector3(0, .9f, -.6f), .05f, .03f, pr, 8); return 1.95f;
                    }
                case "mari":
                    {   // kassipoeg (laps): oranžikaskollane, roheline kleit, lips
                        var ka = H("#f3c27a"); Keha(ka, H("#49a86a"), H("#49a86a"), 1); Cyl(new Vector3(0, .34f, 0), .5f, .42f, H("#49a86a"), .36f, 18); for (int i = 0; i < 7; i++) { float a = i * .9f; Ball(Mathf.Cos(a) * .47f, .42f, Mathf.Sin(a) * .47f, .04f, .04f, .04f, valge, 6); }
                        Ball(0, 1.58f, 0, .38f, .34f, .34f, ka, 20); for (int s = -1; s <= 1; s += 2) { m.Cyl(new Vector3(s * .22f, 1.96f, 0), .13f, .24f, 10, Quaternion.Euler(0, 0, -s * 14), Pal.Uv(ka), 0, true, .01f); m.Cyl(new Vector3(s * .22f, 1.945f, .05f), .08f, .17f, 10, Quaternion.Euler(0, 0, -s * 14), Pal.Uv(H("#f0a8a0")), 0, true, .01f); Ball(s * .07f, 1.48f, .29f, .09f, .075f, .07f, valge, 10); for (int i = 0; i < 2; i++) Varb(new Vector3(s * .14f, 1.5f - i * .05f, .32f), new Vector3(s * .42f, 1.53f - i * .1f, .26f), .007f, .004f, valge, 5); }
                        Ball(0, 1.53f, .36f, .04f, .03f, .03f, H("#e2736f"), 8); Silmad(new Vector3(0, 1.64f, .3f), .14f, .08f, 14); Suu(new Vector3(0, 1.49f, .18f), new Vector3(.18f, .14f, .18f), 16, 28, .011f, must); Ball(.22f, 1.86f, .16f, .1f, .07f, .05f, H("#d8352f"), 8); Ball(.36f, 1.8f, .14f, .08f, .07f, .05f, H("#d8352f"), 8); Varb(new Vector3(0, .5f, -.4f), new Vector3(.12f, .95f, -.62f), .05f, .045f, ka, 8); return 2.05f;
                    }
                case "august":
                    {   // kormoran kalur: must, kollane nokk, meremüts, kollane vihmakuub
                        var mu = H("#2b3038"); Keha(mu, H("#f2c01e"), H("#f2c01e"), 1.02f); Cyl(new Vector3(0, .42f, 0), .5f, .5f, H("#f2c01e"), .4f, 18); for (int i = 0; i < 3; i++) Ball(0, .66f + i * .2f, .42f - i * .02f, .03f, .03f, .02f, must, 6); Varb(new Vector3(0, 1.25f, 0), new Vector3(0, 1.6f, .04f), .18f, .16f, mu, 14); Ball(0, 1.72f, .05f, .25f, .25f, .26f, mu, 18); Ball(0, 1.62f, .2f, .13f, .1f, .12f, valge, 10);
                        Varb(new Vector3(0, 1.7f, .28f), new Vector3(0, 1.66f, .66f), .075f, .03f, H("#f0a020"), 10); Ball(0, 1.635f, .68f, .03f, .05f, .03f, H("#d87f10"), 8); Silmad(new Vector3(0, 1.78f, .22f), .12f, .06f, 24); Cyl(new Vector3(0, 1.9f, .02f), .25f, .13f, valge, .29f, 18); Cyl(new Vector3(0, 1.88f, .02f), .255f, .05f, H("#28427c"), -1, 18); Ball(0, 1.9f, .2f, .18f, .02f, .16f, must, 10); return 2.05f;
                    }
                case "tonu2":
                    {   // kobras ehitaja: oranž kiiver, tööriistavöö, lai saba
                        var pr = H("#7a4a2a"); Keha(pr, H("#f08a24"), H("#f08a24"), 1.12f, true, H("#3d4f6b")); for (int s = -1; s <= 1; s += 2) Ball(s * .2f, .92f, .31f, .05f, .34f, .08f, H("#e8e8dc"), 8); Cyl(new Vector3(0, .56f, 0), .49f, .1f, H("#5a3a1e"), -1, 18); Ball(.4f, .5f, .24f, .09f, .13f, .07f, H("#8a5a2e"), 8); Ball(0, 1.56f, 0, .37f, .33f, .34f, pr, 20); Ball(0, 1.46f, .27f, .19f, .14f, .15f, H("#b98555"), 14); Ball(0, 1.53f, .42f, .07f, .05f, .04f, must, 8);
                        for (int s = -1; s <= 1; s += 2) { m.Box(new Vector3(s * .032f, 1.34f, .4f), new Vector3(.055f, .1f, .03f), Quaternion.identity, Pal.Uv(valge)); Ball(s * .34f, 1.72f, -.04f, .08f, .09f, .05f, pr, 8); } Silmad(new Vector3(0, 1.64f, .3f), .14f, .07f, 14); Ball(0, 1.76f, -.02f, .38f, .22f, .38f, H("#f06a1a"), 18); Cyl(new Vector3(0, 1.74f, .04f), .42f, .03f, H("#f06a1a"), -1, 18); Ball(new Vector3(0, .3f, -.62f), new Vector3(.24f, .05f, .38f), H("#3f2a1c"), 12, Quaternion.Euler(14, 0, 0)); return 2f;
                    }
                default:
                    {   // lotte: pardipoeg (laps)
                        var ko = H("#ffd84a"); Keha(ko, ko, ko, 1.05f); Ball(0, 1.5f, 0, .36f, .34f, .34f, ko, 20); Ball(0, 1.44f, .36f, .17f, .05f, .15f, H("#f08a24"), 12); Silmad(new Vector3(0, 1.58f, .29f), .14f, .08f, 14); for (int i = 0; i < 3; i++) Ball(new Vector3((i - 1) * .05f, 1.88f, -.02f), new Vector3(.03f, .1f, .03f), ko, 8, Quaternion.Euler(0, 0, -(i - 1) * 24)); for (int s = -1; s <= 1; s += 2) Cyl(new Vector3(s * .23f, 0, .02f), .17f, .26f, H("#f2c01e"), .15f, 12); return 1.95f;
                    }
            }
        }
    }
}
