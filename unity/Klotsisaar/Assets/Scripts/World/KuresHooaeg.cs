// Aastaajad (O-307, Oti 10. soov): aastaaeg tuleb päris kuupäevast (mängupäev = päris päev; -kkuu N ja robot võivad muuta).
// Talv (dets–veebr): lumi maas ja katustel (varjutaja _KHooaeg.y, normaali järgi; tänavad lükatud), härmas puud, mõnel päeval sajab lund, lumememmed parkides.
// Kevad (märts–mai): tulbid (KuresIlu), värske roheline. Suvi: lilled, liblikad. Sügis (sept–nov): kollased-oranžid-punased lehed (_KHooaeg.x),
// kollakam muru, langevad lehed, lehehunnikud parkides. Robot: -seq kureshooaeg (4 aastaaega samas kohas, pildid).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public partial class KuresLugu
    {
        static readonly string[] HOOAEG_NIMI = { "talv", "kevad", "suvi", "sügis" };
        public bool HooaegRobot; int hooaeg = -1; GameObject hooaegGo; ParticleSystem sadu; float saduK;

        /// aastaaja välimus: varjutaja globaalid, sadu, lumememmed / lehehunnikud
        void HooaegVali(int h)
        {
            hooaeg = h; var lu = KAtlas.Cell(KC.LehtKevad); Shader.SetGlobalVector("_KLehtUV", new Vector4(lu.xMin, lu.yMin, lu.xMax, lu.yMax));
            Shader.SetGlobalVector("_KHooaeg", new Vector4(h == 3 ? 1 : 0, h == 0 ? 1 : 0, h == 1 ? 1 : 0, 0));
            if (hooaegGo != null) Destroy(hooaegGo); hooaegGo = new GameObject("hooaeg"); hooaegGo.transform.SetParent(transform, false);
            if (sadu != null) { Destroy(sadu.gameObject); sadu = null; }
            bool sajab = h == 0 ? (Hash(Tana() + "lumi") & 7) < 5 || HooaegRobot : h == 3; // talvel sajab lund 5 päeval 8-st, sügisel langevad lehed
            if (sajab) sadu = TeeSadu(h == 0);
            var c0 = new Vector2(tahvelP.x, tahvelP.z); var kohad = new List<Vector3>(); var r = new System.Random(Hash("hooaeg" + h));
            for (int i = 0; i < 4000 && kohad.Count < (h == 0 ? 7 : h == 3 ? 16 : 0); i++)
            {
                var q = c0 + new Vector2((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1) * 330; int cl = S.Cls(q.x, q.y); if (cl != Kures.PARK && cl != Kures.MURU) continue;
                if (!S.Walk(new Vector3(q.x, 0, q.y))) continue; var v = S.Vaba(q, 1.2f, false); var p = On(new Vector3(v.x, 0, v.z)); if (kohad.Any(k => (k - p).sqrMagnitude < 30 * 30)) continue; kohad.Add(p);
            }
            if (h == 0) { var mq = On(S.Vaba(c0 + new Vector2(-9, -11), 1.2f, false)); if ((mq - tahvelP).sqrMagnitude > 7 * 7) kohad.Insert(0, mq); foreach (var p in kohad) Lumememm(p, Hash(p.ToString())); }
            if (h == 3) foreach (var p in kohad) Lehehunnik(p, Hash(p.ToString()));
            Debug.Log("[K] hooaeg " + HOOAEG_NIMI[h] + " sadu " + sajab + " kohti " + kohad.Count); MeriUuenda(h); // 05.12 mereäär (paadid kai ääres / kaldal)
        }

        ParticleSystem TeeSadu(bool lumi)
        {
            var go = new GameObject(lumi ? "lumesadu" : "lehesadu"); go.transform.SetParent(transform, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rr = go.GetComponent<ParticleSystemRenderer>(); rr.sharedMaterial = Mats.ParticleAlpha(Color.white);
            var m = ps.main; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = 0; m.maxParticles = lumi ? 1400 : 160;
            m.startLifetime = lumi ? 11 : 9; m.gravityModifier = lumi ? .045f : .03f; m.startSize = lumi ? new ParticleSystem.MinMaxCurve(.05f, .13f) : new ParticleSystem.MinMaxCurve(.12f, .22f);
            m.startColor = lumi ? new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, .95f)) : new ParticleSystem.MinMaxGradient(new Color(.95f, .55f, .12f), new Color(.85f, .28f, .1f));
            if (!lumi) { m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-2, 2); }
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44, 1, 44); sh.position = new Vector3(0, lumi ? 15 : 9, 0);
            var no = ps.noise; no.enabled = true; no.strength = lumi ? .35f : .9f; no.frequency = .25f; no.scrollSpeed = .2f;
            var em = ps.emission; em.rateOverTime = lumi ? 120 : 14; ps.Play(); return ps;
        }

        void Lumememm(Vector3 p, int s)
        {
            var kb = new KB { Solid = false }; float yaw = (s & 255) / 255f * 360; var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var sv = Vector3.Cross(Vector3.up, f);
            kb.Ball(p + Vector3.up * .5f, new Vector3(.62f, .55f, .62f), 9, KC.Vaht); kb.Ball(p + Vector3.up * 1.26f, new Vector3(.44f, .42f, .44f), 8, KC.Vaht); var pea = p + Vector3.up * 1.86f; kb.Ball(pea, Vector3.one * .3f, 8, KC.Vaht);
            foreach (var sg in new[] { -1f, 1f }) { kb.Ball(pea + f * .26f + sv * sg * .1f + Vector3.up * .07f, Vector3.one * .04f, 5, KC.Must); Lohesaar.Beam(kb, p + Vector3.up * 1.36f + sv * sg * .38f, p + Vector3.up * 1.75f + sv * sg * .85f + f * .1f, .03f, KC.PuitTume); }
            Lohesaar.Beam(kb, pea + f * .27f, pea + f * .52f - Vector3.up * .02f, .045f, KC.Kuld); // porgandinina
            for (int i = 0; i < 3; i++) kb.Ball(p + Vector3.up * (1.12f + i * .17f) + f * (.41f - Mathf.Abs(i - 1) * .02f), Vector3.one * .04f, 5, KC.Must); // söenööbid
            kb.Ball(p + Vector3.up * 1.6f, new Vector3(.34f, .07f, .34f), 8, (s & 1) == 0 ? KC.KlotsPun : KC.KlotsSin); // sall
            kb.Cyl(pea + Vector3.up * .2f, .2f, .26f, 9, (s & 2) == 0 ? KC.KlotsPun : KC.Must, (s & 2) == 0 ? KC.KlotsPun : KC.Must); // ämber/kübar
            foreach (var r in kb.Go("lumememm", hooaegGo.transform).GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
        }

        void Lehehunnik(Vector3 p, int s)
        {
            var kb = new KB { Solid = false }; var kk = new[] { KC.Kuld, KC.KlotsPun, KC.LillKollane, KC.KlotsKol };
            for (int i = 0; i < 9; i++) { float a = i * 2.4f + s, rr = i == 0 ? 0 : .35f + (i % 3) * .22f; var q = p + new Vector3(Mathf.Cos(a) * rr, .04f, Mathf.Sin(a) * rr); kb.Ball(q, new Vector3(.42f - rr * .2f, .2f - rr * .08f, .42f - rr * .2f), 6, kk[(i + s) & 3]); }
            kb.Go("lehehunnik", hooaegGo.transform);
        }

        void HooaegKaader()
        {
            if (sadu == null) return; var c = CamRig.I.Cam.transform.position; sadu.transform.position = new Vector3(c.x, H(c), c.z) + U.Flat(CamRig.I.Cam.transform.forward) * 8;
        }

        /// robot: sama koht (tahvel ja park) neljal aastaajal
        IEnumerator HooaegRobotKaik()
        {
            yield return new WaitForSeconds(7); var kp = K.transform.position; var dv = U.Flat(tahvelP - kp).normalized; if (dv.sqrMagnitude < .1f) dv = Vector3.forward;
            yield return Mine(tahvelP - dv * 6, 1.5f, null, null);
            for (int h = 0; h < 4; h++)
            {
                HooaegVali(h); yield return new WaitForSeconds(2.5f); kp = K.transform.position; Vaade(kp - dv * 10 + Vector3.up * 4.5f, kp + dv * 14 + Vector3.up * 2.5f, 60); yield return new WaitForSeconds(1.2f); yield return Pilt("hooaeg_" + h + "_" + (h == 3 ? "sygis" : HOOAEG_NIMI[h]));
                var mm = hooaegGo.transform.childCount > 0 ? hooaegGo.transform.GetChild(0).GetComponentInChildren<Renderer>() : null;
                if (mm != null) { var b = mm.bounds.center; var d = U.Flat(b - kp).normalized; if (d.sqrMagnitude < .1f) d = Vector3.forward; Vaade(b - d * 4.5f + Vector3.up * 1.4f, b + Vector3.up * .2f, 50); yield return new WaitForSeconds(1.2f); yield return Pilt("hooaeg_" + h + "_lahedalt"); }
                Tagasi(); Debug.Log("[K] hooaeg robot " + HOOAEG_NIMI[h] + " objekte " + hooaegGo.transform.childCount + " sadu " + (sadu != null));
                if (h == 0 && hooaegGo.transform.childCount < 3) Vigu.Add("lumememmi vähe: " + hooaegGo.transform.childCount); if (h == 0 && sadu == null) Vigu.Add("lund ei saja");
            }
            HooaegVali(Hooaeg(Kuu()));
        }
    }
}
