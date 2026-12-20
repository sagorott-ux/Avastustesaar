// Öö ja päev (O-306, Oti 9. soov): mängupäeva kellaaeg liigub koos päeva tegemistega. Hommik (leht) → päev (1 palve) → pärastlõuna (2 palvet)
// → õhtu (lohe haigutab, HOMME...) → öö (pärast HEAD ÖÖD kuni järgmise päeva hommikulehe­ni). Õhtul ja öösel põlevad laternad, osa aknaid helendab,
// öösel on taevas tähed ja kuu, tuvid magavad, liblikaid ja kajakaid pole. Kaotust ega kella pole: öösel võib edasi ringi käia.
// Ainult tavapäeval (PaevOn, K9 õhtu nähtud); muud vaated (retk, kelder, K9) juhivad valgust ise. Robot: -seq kuresoo (5 faasi, pildid).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public partial class KuresLugu
    {
        static readonly float[] AEG_TUND = { 9f, 12f, 15.8f, 18f, 21.5f }; static readonly string[] AEG_NIMI = { "hommik", "päev", "pärastlõuna", "õhtu", "öö" };
        public bool AegRobot; int aegRobotFaas = -1, aegFaas = -2; bool aegLamp; Vector3 aegLampC; float aegOoK, aegT; GameObject aknaGo; Vector3 aknaC; int aknaid; bool kuuOn;
        Material aknaM1, aknaM2;

        /// 0 hommik … 4 öö; -1 = ei juhi (muu vaade või päev pole veel alanud)
        int AegFaas()
        {
            if (aegRobotFaas >= 0) return aegRobotFaas; if (!PaevOn || G("ohtu") == 0 || PS("paev") != Tana()) return -1;
            int v = G("tana_vihje"); if (v >= 2) return 4; if (v == 1) return 3; return Mathf.Clamp(G("tana"), 0, 2);
        }

        void AegKaader()
        {
            if (Env.I == null || K == null) return; int f = AegFaas();
            if (f != aegFaas)
            {
                bool esimene = aegFaas < 0; aegFaas = f; if (f < 0) { AegLambid(false); ohtuS = 0; Env.I.HourSpeed = 0; return; }
                Env.I.HourTarget = AEG_TUND[f]; if (esimene) { Env.I.Hour = AEG_TUND[f]; Env.I.HourSpeed = 0; aegOoK = f >= 4 ? 1 : 0; ohtuK = f >= 4 ? 1 : f == 3 ? .55f : 0; } else Env.I.HourSpeed = aegRobotFaas >= 0 ? 3 : .35f; // tunnis 0,35 h/s → loojang ~8 s
                Debug.Log("[K] aeg " + AEG_NIMI[f] + " " + AEG_TUND[f]);
            }
            if (f < 0) return;
            ohtuS = f >= 4 ? 1 : f == 3 ? .55f : 0; aegOoK = Mathf.MoveTowards(aegOoK, f >= 4 ? 1 : 0, Time.deltaTime * (aegRobotFaas >= 0 ? 1 : .3f));
            AegLambid(f >= 3);
            float k = U.Smooth(aegOoK);
            if (k > 0)
            {   // öö: kuuvalgus, tumedam õhk (aga kõik on näha)
                var sun = Env.I.Sun; sun.intensity = Mathf.Lerp(sun.intensity, .5f, k); sun.color = Color.Lerp(sun.color, new Color(.6f, .68f, 1f), k);
                float a = Mathf.Lerp(1, .74f, k); RenderSettings.ambientSkyColor *= a; RenderSettings.ambientEquatorColor *= a; RenderSettings.ambientGroundColor *= Mathf.Lerp(1, .8f, k);
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, new Color(.15f, .18f, .33f), k); if (Camera.main != null) Camera.main.backgroundColor = RenderSettings.fogColor;
                var sk = RenderSettings.skybox; if (sk != null && sk.HasProperty("_Exposure")) { sk.SetFloat("_Exposure", Mathf.Lerp(sk.GetFloat("_Exposure"), .34f, k)); sk.SetColor("_GroundColor", Color.Lerp(sk.GetColor("_GroundColor"), new Color(.15f, .18f, .33f), k)); }
                if (!kuuOn) { kuuOn = true; Env.I.Kuu(new Vector3(-.55f, .42f, .72f), 24); }
            }
            float ak = Mathf.Clamp01(Env.I.NightK * 1.3f + (f >= 3 ? .35f : 0)); // aknad süttivad hämaras
            if (aknaM1 != null) { aknaM1.SetColor("_EmissionColor", new Color(1.6f, 1f, .38f) * ak); aknaM2.SetColor("_EmissionColor", new Color(1.45f, .72f, .26f) * ak); aknaM1.SetColor("_BaseColor", Color.Lerp(new Color(.2f, .22f, .26f), new Color(1, .78f, .42f), ak)); aknaM2.SetColor("_BaseColor", Color.Lerp(new Color(.2f, .22f, .26f), new Color(1, .66f, .34f), ak)); }
            if (Env.PilvMat != null) { float nk = Env.I.NightK; Env.PilvMat.SetColor("_EmissionColor", Color.Lerp(new Color(.5f, .52f, .58f), new Color(.04f, .05f, .09f), nk)); Env.PilvMat.SetColor("_BaseColor", Color.Lerp(new Color(.97f, .97f, 1f), new Color(.3f, .33f, .45f), nk)); } // öösel pilved tumedaks
            bool oo = Env.I.NightK > .6f; foreach (var l in kajakad) if (l.T != null && l.T.gameObject.activeSelf == oo) l.T.gameObject.SetActive(!oo); // kajakad lähevad öösel ära
        }

        /// laternad ja aknad kaamera ümber; kui kaamera liigub kaugele, ehitatakse uuesti
        void AegLambid(bool on)
        {
            if (!on) { if (aegLamp) { S.Laternad(false); aegLamp = false; } if (aknaGo != null) { Destroy(aknaGo); aknaGo = null; } return; }
            var c = CamRig.I.Cam.transform.position; if (Time.time < aegT) return; aegT = Time.time + .5f;
            if (!aegLamp || (aegLampC - c).sqrMagnitude > 80 * 80) { S.Laternad(false); S.Laternad(true); aegLamp = true; aegLampC = c; }
            S.LaternaKoht();
            if (aknaGo == null || (aknaC - c).sqrMagnitude > 70 * 70) Aknad(c);
        }

        void Aknad(Vector3 c)
        {
            if (aknaGo != null) Destroy(aknaGo); aknaGo = new GameObject("oo_aknad"); aknaGo.transform.SetParent(S.transform, false); aknaC = c; aknaid = 0;
            if (aknaM1 == null) { aknaM1 = new Material(Mats.Emit(Texture2D.whiteTexture, new Color(1, .84f, .55f), new Color(2f, 1.35f, .55f))) { name = "oo_aken1" }; aknaM2 = new Material(Mats.Emit(Texture2D.whiteTexture, new Color(1, .74f, .45f), new Color(1.7f, .95f, .4f))) { name = "oo_aken2" }; }
            var m1 = new MeshB(); var m2 = new MeshB(); var uv = new Rect(.5f, .5f, 0, 0);
            foreach (var kv in S.AknaKohad)
            {
                var w = kv.Value; if ((w.b - c).sqrMagnitude > 160 * 160) continue; uint hh = (uint)(kv.Key.x * 73856093 ^ kv.Key.y * 19349663 ^ kv.Key.z * 83492791); float r = (hh % 1000) / 1000f; if (r > .46f) continue; // umbes pooltes akendes on tuli
                var hx = w.d * (w.w * .47f); var up = Vector3.up * (w.h * .94f); var b = w.b + w.n * .008f + Vector3.up * (w.h * .03f); var mb = r < .3f ? m1 : m2;
                mb.Quad(b - hx, b + hx, b + hx + up, b - hx + up, w.n, uv, 0, true); aknaid++;
            }
            if (m1.Count > 0) m1.Go("aknad1", aknaGo.transform, aknaM1).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (m2.Count > 0) m2.Go("aknad2", aknaGo.transform, aknaM2).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// robot: tuvide plats viies faasis (hommik → öö), pildid; kontroll: öösel tähed, laternad ja aknad, tuvid magavad
        IEnumerator AegRobotKaik()
        {
            yield return new WaitForSeconds(7); var t0 = tuvid.Count > 0 ? tuvid[0].Kodu : tahvelP; var kp = K.transform.position; var dv = U.Flat(t0 - kp).normalized; if (dv.sqrMagnitude < .1f) dv = Vector3.forward;
            yield return Mine(t0 - dv * 4, 1.5f, null, null);
            for (int f = 0; f < 5; f++)
            {
                aegRobotFaas = f; yield return new WaitForSeconds(5); kp = K.transform.position; Vaade(kp - dv * 13 + Vector3.up * 3.5f, kp + dv * 12 + Vector3.up * 3.5f, 58); yield return new WaitForSeconds(1.2f); yield return Pilt("oo_" + f + "_" + AEG_NIMI[f].Replace("ä", "a").Replace("õ", "o").Replace("ö", "o"));
                Vaade(kp + Vector3.Cross(Vector3.up, dv) * 9 + Vector3.up * 2.4f, kp + Vector3.up * 1.6f - Vector3.Cross(Vector3.up, dv) * 6, 60); yield return new WaitForSeconds(1); yield return Pilt("oo_" + f + "_kylg"); Tagasi();
                Debug.Log("[K] aeg robot " + AEG_NIMI[f] + ": tund " + Env.I.Hour.ToString("0.0") + " öö " + Env.I.NightK.ToString("0.00") + " aknaid " + aknaid + " laternaid " + (aegLamp ? "jah" : "ei"));
                if (f == 0 && Env.I.NightK > .1f) Vigu.Add("hommikul on pime"); if (f == 4 && Env.I.NightK < .9f) Vigu.Add("öösel pole pime"); if (f >= 3 && (!aegLamp || aknaid < 10)) Vigu.Add("õhtul ei põle tuled (aknaid " + aknaid + ")"); if (f < 3 && aknaGo != null) Vigu.Add("päeval aknad helendavad");
            }
            if (S.AknaKohad.Count > 0) { var kp2 = K.transform.position; var wq = S.AknaKohad.Values.OrderBy(q => (q.b - kp2).sqrMagnitude).First(); Debug.Log("[K] aeg robot lähim aken " + wq.b + " n " + wq.n + " kaugus " + (wq.b - kp2).magnitude.ToString("0.0") + " aknaGo " + (aknaGo != null ? aknaGo.transform.position + " lapsi " + aknaGo.transform.childCount : "-")); Vaade(wq.b + wq.n * 5 + Vector3.up * 1.5f, wq.b + Vector3.up * wq.h * .5f, 50); yield return new WaitForSeconds(1); yield return Pilt("oo_aken"); Tagasi(); }
            { var kp3 = K.transform.position; var fa = S.AknaKohad.Values.Where(q => q.foto).OrderBy(q => (q.b - kp3).sqrMagnitude).ToList(); Debug.Log("[K] aeg robot fotoaknaid " + fa.Count + " (kõiki " + S.AknaKohad.Count + ")"); if (fa.Count < 50) Vigu.Add("fotofassaadidel aknaid vähe: " + fa.Count);
              if (fa.Count > 0) { var wq = fa[0]; if (aknaGo == null || (aknaC - wq.b).sqrMagnitude > 60 * 60) Aknad(wq.b); Vaade(wq.b + wq.n * 9 + Vector3.up * 2.5f, wq.b + Vector3.up * wq.h * .5f, 60); yield return new WaitForSeconds(1); yield return Pilt("oo_fotoaken"); Tagasi(); } } // 05.12
            aegRobotFaas = -1;
        }
    }
}
