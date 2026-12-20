// Sõidukid (O-305, Oti 8. soov): nupp vasakul üleval näitab praegust sõidukit; vajutus avab rea 🚶 jalgsi, 🛴 tõukeratas, 🛹 rula, 🚲 jalgratas.
// Sõiduk on Klotsu all (KB-võrk Klotsu küljes), poosid Klotsu.SoitPose, kiirus Klotsu.SoitK (tõuks 1,5×, rula 1,7×, ratas 2,2×). Sõiduk jääb alla ka
// palvete teekonnal (Mine kasutab sama kiirust). Kahanemisel ja lohelennul tullakse maha. Robot: -seq kuressoit.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Klotsi.Oppe;

namespace Klotsi
{
    public partial class KuresLugu
    {
        static readonly string[] SOIDU_ID = { null, "touk", "rula", "ratas" }; static readonly string[] SOIDU_E = { "🚶", "🛴", "🛹", "🚲" }; static readonly float[] SOIDU_K = { 1, 1.5f, 1.7f, 2.2f };
        Plaat soitNupp; RawImage soitIkoon; RectTransform soitRida; GameObject soitGo; readonly List<Transform> soitRattad = new List<Transform>(); int soitNr; public bool SoitRobot;

        public void SoitVali(int nr)
        {
            soitNr = Mathf.Clamp(nr, 0, SOIDU_ID.Length - 1); if (soitGo != null) Destroy(soitGo); soitGo = null; soitRattad.Clear(); K.Soit = SOIDU_ID[soitNr]; K.SoitK = SOIDU_K[soitNr];
            if (soitIkoon != null) soitIkoon.texture = OppeUi.Emoji(SOIDU_E[soitNr]); if (soitRida != null) soitRida.gameObject.SetActive(false);
            if (soitNr == 0) return; Sfx.I.Play("chime", .6f, 1.1f + soitNr * .1f);
            soitGo = new GameObject("soiduk"); soitGo.transform.SetParent(K.transform, false);
            System.Action<string, System.Action<KB>> osa = (nm, f) => { var kb = new KB { Solid = false }; f(kb); var g = kb.Go(nm, soitGo.transform); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; };
            System.Func<Vector3, float, Transform> ratas = (c, r) => { var kb = new KB { Solid = false }; for (int i = 0; i < 14; i++) { float a0 = i * Mathf.PI * 2 / 14, a1 = (i + 1) * Mathf.PI * 2 / 14; Lohesaar.Beam(kb, new Vector3(0, Mathf.Sin(a0) * r, Mathf.Cos(a0) * r), new Vector3(0, Mathf.Sin(a1) * r, Mathf.Cos(a1) * r), r * .1f, KC.Must); } for (int i = 0; i < 3; i++) { float a = i * Mathf.PI / 3; Lohesaar.Beam(kb, new Vector3(0, Mathf.Sin(a) * r, Mathf.Cos(a) * r), new Vector3(0, -Mathf.Sin(a) * r, -Mathf.Cos(a) * r), r * .025f + .005f, KC.Vaht); } kb.Ball(Vector3.zero, Vector3.one * r * .14f, 6, KC.Vaht); var g = kb.Go("ratas", soitGo.transform); g.transform.localPosition = c; soitRattad.Add(g.transform); return g.transform; };
            if (soitNr == 3)
            {   // jalgratas: punane raam, must sadul ja juhtraud
                osa("raam", b => { var tagT = new Vector3(0, .36f, -.62f); var vand = new Vector3(0, .32f, .02f); var sadul = new Vector3(0, .6f, -.14f); var pea = new Vector3(0, .86f, .48f); var esi = new Vector3(0, .36f, .62f); var ruul = new Vector3(0, 1.06f, .4f);
                    foreach (var q in new[] { new[] { tagT, vand }, new[] { vand, sadul }, new[] { sadul, pea }, new[] { vand, pea }, new[] { tagT, sadul }, new[] { pea, esi }, new[] { pea, ruul } }) Lohesaar.Beam(b, q[0], q[1], .035f, KC.KlotsPun);
                    Lohesaar.Beam(b, ruul + new Vector3(-.3f, 0, 0), ruul + new Vector3(.3f, 0, 0), .025f, KC.Must); b.Ball(sadul + Vector3.up * .04f, new Vector3(.1f, .04f, .16f), 6, KC.Must); b.Ball(vand, Vector3.one * .07f, 6, KC.Must);
                    foreach (var sg in new[] { -1f, 1f }) { b.Ball(ruul + new Vector3(sg * .3f, 0, 0), new Vector3(.04f, .04f, .06f), 5, KC.Must); b.Box(vand + new Vector3(sg * .14f - .04f, -.02f, -.05f), vand + new Vector3(sg * .14f + .04f, .02f, .05f), KC.Must, KC.Must, false); } });
                ratas(new Vector3(0, .36f, -.62f), .36f); ratas(new Vector3(0, .36f, .62f), .36f);
            }
            else if (soitNr == 1)
            {   // tõukeratas: sinine laud, kõrge sammas
                osa("laud", b => { b.Box(new Vector3(-.11f, .08f, -.42f), new Vector3(.11f, .13f, .36f), KC.KlotsSin, KC.KlotsSin, false, true); Lohesaar.Beam(b, new Vector3(0, .1f, .4f), new Vector3(0, 1.02f, .36f), .03f, KC.KlotsSin); Lohesaar.Beam(b, new Vector3(-.26f, 1.02f, .36f), new Vector3(.26f, 1.02f, .36f), .025f, KC.Must); });
                ratas(new Vector3(0, .09f, -.45f), .09f); ratas(new Vector3(0, .09f, .45f), .09f);
            }
            else
            {   // rula: kollane laud, neli ratast
                osa("laud", b => { b.Box(new Vector3(-.14f, .09f, -.44f), new Vector3(.14f, .13f, .44f), KC.LillKollane, KC.LillKollane, false, true); foreach (var x in new[] { -.11f, .11f }) foreach (var z in new[] { -.3f, .3f }) b.Ball(new Vector3(x, .045f, z), new Vector3(.03f, .045f, .045f), 6, KC.Must); });
            }
            foreach (var r in soitGo.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        void SoitKaader()
        {
            bool naha = G("samm") >= 2 && !CamRig.I.Film && K.Mastaap > .9f && K.enabled;
            if (soitNupp == null && naha)
            {
                soitNupp = OppeUi.TeePlaat(hud.Play, "soiduk", OppeUi.KuldHele, OppeUi.Kuld, OppeUi.KuldTume, 10, false, () => { if (soitRida != null) soitRida.gameObject.SetActive(!soitRida.gameObject.activeSelf); }); OppeUi.At(soitNupp.Root, new Vector2(0, 1), new Vector2(100, -170), new Vector2(118, 118));
                soitIkoon = OppeUi.Raw(soitNupp.Sisu, OppeUi.Emoji(SOIDU_E[soitNr]), new Vector2(88, 88)); OppeUi.At(soitIkoon.rectTransform, MID, Vector2.zero, new Vector2(88, 88));
                soitRida = OppeUi.Rt(hud.Play, "soidurida"); OppeUi.At(soitRida, new Vector2(0, 1), new Vector2(430, -170), new Vector2(560, 130));
                for (int i = 0; i < SOIDU_E.Length; i++) { int q = i; var p = OppeUi.TeePlaat(soitRida, "soit" + i, OppeUi.Kivi, OppeUi.KiviServ, OppeUi.KiviAlus, 10, false, () => SoitVali(q)); OppeUi.At(p.Root, MID, new Vector2((i - 1.5f) * 136, 0), new Vector2(122, 122)); var im = OppeUi.Raw(p.Sisu, OppeUi.Emoji(SOIDU_E[i]), new Vector2(90, 90)); OppeUi.At(im.rectTransform, MID, Vector2.zero, new Vector2(90, 90)); }
                soitRida.gameObject.SetActive(false);
            }
            if (soitNupp != null && soitNupp.Root.gameObject.activeSelf != naha) { soitNupp.Root.gameObject.SetActive(naha); if (!naha) soitRida.gameObject.SetActive(false); }
            if (soitNr != 0 && (K.Mastaap < .9f || !K.enabled)) SoitVali(0); // kahanemine, lohelend
            float w = K.Speed * Time.deltaTime; foreach (var r in soitRattad) if (r != null) { float rad = Mathf.Max(.05f, r.localPosition.y); r.Rotate(Vector3.right, w / rad * Mathf.Rad2Deg, Space.Self); }
        }

        /// robot: iga sõidukiga 25 m sirget, pilt küljelt, kiirus logisse
        IEnumerator SoitRobotKaik()
        {
            yield return new WaitForSeconds(7);
            for (int nr = 1; nr < SOIDU_ID.Length; nr++)
            {
                SoitVali(nr); var kp = K.transform.position; var f = U.Flat(K.transform.forward).normalized; Vector3 siht = kp;
                for (int a = 0; a < 16; a++) { var u = Quaternion.Euler(0, a * 22.5f, 0) * f; bool ok = true; for (float d = 2; d <= 26 && ok; d += 2) { var q = kp + u * d; ok = S.Walk(q) && (U.Flat(S.Vaba(new Vector2(q.x, q.z), 1.1f, false) - q)).sqrMagnitude < .04f; } /* 05.12: ka puud ja pingid ees */ if (ok) { siht = On(kp + u * 26); break; } }
                float t0 = Time.time; bool kohal = false; K.GoTo(siht, K.WalkSpeed * 1.6f, () => kohal = true); float pt = 0;
                while (!kohal && Time.time - t0 < 25) { pt += Time.deltaTime; var p = K.transform.position; var s = Vector3.Cross(Vector3.up, U.Flat(K.transform.forward).normalized); Vaade(p + Kylg(p, s) * 3.6f + Vector3.up * 1.3f, p + Vector3.up * .8f, 50); if (pt > 1.5f) { pt = -99; yield return Pilt("soit_" + SOIDU_ID[nr]); } yield return null; }
                { var p = K.transform.position; var fw = U.Flat(K.transform.forward).normalized; var sd = Vector3.Cross(Vector3.up, fw); Vaade(p + fw * 2.6f + sd * 2f + Vector3.up * 1.4f, p + Vector3.up * .9f, 50); yield return new WaitForSeconds(.8f); yield return Pilt("soit_" + SOIDU_ID[nr] + "_ees"); } /* 05.12: seisab, eest-küljelt */
                Debug.Log("[K] sõit " + SOIDU_ID[nr] + " " + (Time.time - t0).ToString("0.0") + " s, kohal " + kohal); if (!kohal) Vigu.Add("sõit " + SOIDU_ID[nr] + " ei jõudnud kohale"); Tagasi();
            }
            SoitVali(0); if (K.Soit != null) Vigu.Add("sõidukist ei tuldud maha");
        }
    }
}
