// Päris 3D Klotsu õppelehel (kujundusstandard: tegelane suur ja elus, ≥ 25 % laiusest, reageerib vastustele).
// Klotsu (Chars/Klotsu.cs) seisab eraldi „stuudios“ maailma all, oma kaamera renderdab ta läbipaistvale pildile (RenderTexture),
// leht näitab seda pilti. Klotsu klass leitakse nime järgi, nii et õppemoodul kompileerub ka ilma saare koodita;
// kui Klotsut pole (test, vana ehitus), joonistatakse lihtne klotsipea (OppeUi.Klotsu).
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Klotsi.Oppe
{
    public class KlotsuPilt : MonoBehaviour
    {
        /// kiht, mida peakaamera tunni ajal ei näita (stuudio kaamera näeb ainult seda)
        public const int KIHT = 31;
        /// Klotsu pööre kaamera poole (0 = otse, + = näoga paremale, kus on küsimus)
        public static float Poore = 18;
        static readonly Vector3 KOHT = new Vector3(0, -1000, 0);

        Component k; MethodInfo act, mood; Camera cam; RenderTexture rt; Camera peaKaamera; int peaMask; float kihiAeg;
        public bool Olemas { get { return k != null; } }
        public Texture Tekstuur { get { return rt; } }

        public static KlotsuPilt Tee()
        {
            var go = new GameObject("KlotsuStuudio"); var kp = go.AddComponent<KlotsuPilt>();
            try { kp.Ehita(); } catch (Exception e) { Debug.LogWarning("Klotsu stuudio: " + e.Message); kp.k = null; }
            return kp;
        }

        void Ehita()
        {
            Type t = null;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) { t = a.GetType("Klotsi.Klotsu"); if (t != null) break; }
            if (t == null) return;
            transform.position = KOHT;
            var make = t.GetMethod("Make", BindingFlags.Public | BindingFlags.Static);
            if (make == null) return;
            k = (Component)make.Invoke(null, new object[] { transform, KOHT, Poore });
            if (k == null) return;
            // stuudio põrand on Klotsu jalge all (muidu kukuks ta saare kõrgusele)
            var g = t.GetField("Ground"); if (g != null) g.SetValue(k, (Func<Vector3, float>)(p => KOHT.y));
            act = t.GetMethod("Act", new[] { typeof(string), typeof(float), typeof(Action), typeof(bool) });
            mood = t.GetMethod("Mood", new[] { typeof(int), typeof(float) });
            Kiht(transform);

            rt = new RenderTexture(512, 640, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "KlotsuPilt" };
            var cg = new GameObject("KlotsuKaamera"); cg.transform.SetParent(transform, false);
            cam = cg.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.cullingMask = 1 << KIHT; cam.fieldOfView = 21; cam.nearClipPlane = .3f; cam.farClipPlane = 30;
            cam.targetTexture = rt; cam.allowHDR = false; cam.depth = -50;
            cg.transform.position = KOHT + new Vector3(0, 1.22f, 7.2f);
            cg.transform.LookAt(KOHT + new Vector3(0, 1.12f, 0));

            // peakaamera ei näe stuudiot (taastatakse Lopeta()-s)
            peaKaamera = Camera.main;
            if (peaKaamera != null) { peaMask = peaKaamera.cullingMask; peaKaamera.cullingMask &= ~(1 << KIHT); }
        }

        static void Kiht(Transform t) { t.gameObject.layer = KIHT; foreach (Transform c in t) Kiht(c); }

        void Update()
        {
            // Klotsu võib käes hoitavaid asju juurde teha: kiht üle iga poole sekundi järel
            kihiAeg -= Time.unscaledDeltaTime;
            if (k != null && kihiAeg <= 0) { kihiAeg = .5f; Kiht(transform); }
        }

        /// Klotsu liigutus: wave, cheer, dance, look, point, show, surprised …
        public void Tee(string a, float kestus = 0)
        {
            if (k == null || act == null) return;
            try { act.Invoke(k, new object[] { a, kestus, null, false }); } catch (Exception) { }
        }
        public void Tuju(int m, float kestus) { if (k != null && mood != null) try { mood.Invoke(k, new object[] { m, kestus }); } catch (Exception) { } }

        /// Klotsu pilt kasti w×h sisse (alt keskel); Klotsut pole → klotsipea
        public RectTransform Naita(RectTransform parent, float w, float h)
        {
            if (k == null || rt == null)
            {
                float s = Mathf.Min(w, h / 1.1f) * .9f;
                var kl = OppeUi.Klotsu(parent, s); OppeUi.At(kl, new Vector2(.5f, .5f), Vector2.zero, kl.sizeDelta); return kl;
            }
            float a = rt.width / (float)rt.height, iw = Mathf.Min(w, h * a), ih = iw / a;
            var ri = OppeUi.Raw(parent, rt, new Vector2(iw, ih));
            var r = ri.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, 0); r.pivot = new Vector2(.5f, 0); r.anchoredPosition = Vector2.zero;
            ri.name = "Klotsu";
            return r;
        }

        public void Lopeta()
        {
            if (peaKaamera != null) peaKaamera.cullingMask = peaMask;
            if (cam != null) cam.targetTexture = null;
            if (rt != null) { rt.Release(); Destroy(rt); }
            Destroy(gameObject);
        }
    }
}
