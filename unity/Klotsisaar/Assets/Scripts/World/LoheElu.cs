// 27.11 (Ott: „Kuidas veel paremaks saada?“ → elu): liblikad Klotsu ümber ja linnud taevas, instantsitud (5 joonistuskutset kokku)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public class LoheElu : MonoBehaviour
    {
        const int NB = 16, NL = 6; // liblikaid, linde
        static readonly Color[] LV = { new Color(1f, .86f, .25f), new Color(1f, 1f, .96f), new Color(1f, .55f, .78f), new Color(.45f, .7f, 1f) };
        Mesh tiib, lind; RenderParams[] rpL; RenderParams rpB;
        readonly Vector3[] bp = new Vector3[NB]; readonly Vector3[] bv = new Vector3[NB]; readonly float[] bf = new float[NB];
        readonly List<Matrix4x4>[] bm = new List<Matrix4x4>[4]; readonly List<Matrix4x4> lm = new List<Matrix4x4>();
        Vector3 ank; bool init;

        public static void Make(Transform root) { if (Env.Hide("elu")) return; var go = new GameObject("elu"); go.transform.SetParent(root, false); go.AddComponent<LoheElu>(); }
        /// 27.11 O-276: korstnasuits – üks osakeste süsteem, osakesed lastakse lähimatest korstnatest (≤ 70 m)
        public static readonly List<Vector3> Korstnad = new List<Vector3>(), Udu = new List<Vector3>(), Laternad = new List<Vector3>();
        /// 29.11 (Ott: TikToki klipp – lihtsad kujud, realistlik valgus): öösel 8 lähimat laternat süttivad (soe punktvalgus), päeval kustus
        Light[] latV; float latT, akenK = -1, pilvK = -1;
        void LaternaValgus(Vector3 cp)
        {
            if (Env.Hide("laternavalgus") || Env.I == null) return; float nk = Env.I.NightK;
            if (latV == null) { latV = new Light[12]; for (int i = 0; i < latV.Length; i++) { var g = new GameObject("laternavalgus"); g.transform.SetParent(transform, false); var L = g.AddComponent<Light>(); L.type = LightType.Point; L.color = new Color(1f, .78f, .48f); L.range = 12; L.shadows = LightShadows.None; L.enabled = false; latV[i] = L; } }
            if (LohePuud.AkenMat != null && Mathf.Abs(nk - akenK) > .02f) { akenK = nk; var am = LohePuud.AkenMat; am.EnableKeyword("_EMISSION"); am.SetColor("_EmissionColor", new Color(1f, .62f, .25f) * 1.1f * nk); am.SetColor("_BaseColor", Color.Lerp(new Color(.8f, .8f, .8f, .1f), new Color(1f, .8f, .5f, 1), nk)); }
            if (Look.I != null && !Env.Hide("oosaritus")) Look.I.Exposure = .7f * nk; // 29.11 öö heledamaks (sadam oli must)
            if (Env.PilvMat != null && Mathf.Abs(nk - pilvK) > .02f) { if (suits != null) suits.GetComponent<ParticleSystemRenderer>().sharedMaterial.SetColor("_BaseColor", Color.Lerp(new Color(1, 1, 1, .9f), new Color(.45f, .48f, .6f, .7f), nk)); pilvK = nk; Env.PilvMat.SetColor("_EmissionColor", Color.Lerp(new Color(.5f, .52f, .58f), new Color(.04f, .05f, .09f), nk)); Env.PilvMat.SetColor("_BaseColor", Color.Lerp(new Color(.97f, .97f, 1f), new Color(.35f, .38f, .5f), nk)); }
            if (Time.time < latT) { foreach (var L in latV) if (L.enabled) L.intensity = 3.6f * nk; return; } latT = Time.time + .5f;
            if (nk < .05f) { foreach (var L in latV) L.enabled = false; return; }
            var all = new List<Vector3>(Laternad);
            all.Sort((a, b) => (a - cp).sqrMagnitude.CompareTo((b - cp).sqrMagnitude));
            for (int i = 0; i < latV.Length; i++) { bool on = i < all.Count && (all[i] - cp).sqrMagnitude < 60 * 60; latV[i].enabled = on; if (on) { latV[i].transform.position = all[i]; latV[i].intensity = 3.6f * nk; } }
        } // Udu: kose veeudu kohad
        void VeeUdu()
        {
            if (Env.Hide("veeudu")) return;
            foreach (var u in Udu)
            {
                var go = new GameObject("veeudu"); go.transform.SetParent(transform, false); go.transform.position = u; var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mats.ParticleAlpha(new Color(1, 1, 1, .8f)); r.shadowCastingMode = ShadowCastingMode.Off;
                var m = ps.main; m.loop = true; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f); m.startSpeed = new ParticleSystem.MinMaxCurve(.3f, .8f); m.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.8f); m.maxParticles = 80;
                var em = ps.emission; em.rateOverTime = 22; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 1.8f; sh.rotation = new Vector3(-90, 0, 0);
                var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.85f, .93f, 1f), 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.8f, .2f), new GradientAlphaKey(0, 1) }); col.color = g;
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.8f));
                ps.Play();
            }
        }
        ParticleSystem suits; float suitsT;
        void Suits()
        {
            if (suits != null || Korstnad.Count == 0 || Env.Hide("suits")) return;
            var go = new GameObject("korstnasuits"); go.transform.SetParent(transform, false); suits = go.AddComponent<ParticleSystem>(); suits.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mats.ParticleAlpha(new Color(1, 1, 1, .9f)); r.shadowCastingMode = ShadowCastingMode.Off;
            var m = suits.main; m.playOnAwake = false; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 600; m.startLifetime = 4.5f; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2f);
            var em = suits.emission; em.rateOverTime = 0;
            var sz = suits.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 2.6f));
            var col = suits.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(.93f, .92f, .9f), 0), new GradientColorKey(new Color(.8f, .82f, .88f), 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.85f, .12f), new GradientAlphaKey(0, 1) }); col.color = g;
            var vel = suits.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(.35f, .6f); vel.y = new ParticleSystem.MinMaxCurve(.9f, 1.3f); vel.z = new ParticleSystem.MinMaxCurve(.1f, .25f);
            suits.Play(); Debug.Log("[K] korstnaid " + Korstnad.Count);
        }

        void Start()
        {
            tiib = Tiib(.5f, .42f); lind = Tiib(1.3f, .35f);
            rpL = new RenderParams[4];
            for (int c = 0; c < 4; c++) { var m = Mats.Emit(Texture2D.whiteTexture, LV[c], LV[c] * .45f); m.enableInstancing = true; m.SetFloat("_Cull", 0); rpL[c] = new RenderParams(m) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }; bm[c] = new List<Matrix4x4>(); }
            var mb = Mats.Lit(new Color(.18f, .17f, .2f)); mb.enableInstancing = true; mb.SetFloat("_Cull", 0); rpB = new RenderParams(mb) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            for (int i = 0; i < NB; i++) bf[i] = Random.value * 10;
            VeeUdu();
        }
        /// kaks tiiba keskjoonel (x = 0), ninaga +z; laperdus = x-skaala
        static Mesh Tiib(float w, float d)
        {
            var m = new Mesh(); var v = new[] { new Vector3(0, 0, d), new Vector3(-w, 0, d * .6f), new Vector3(-w * .8f, 0, -d * .7f), new Vector3(0, 0, -d * .4f), new Vector3(w, 0, d * .6f), new Vector3(w * .8f, 0, -d * .7f) };
            m.vertices = v; m.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 4, 5, 0, 5, 3, 0, 2, 1, 0, 3, 2, 0, 5, 4, 0, 3, 5 }; m.RecalculateNormals(); m.RecalculateBounds(); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4); return m;
        }

        void Update()
        {
            var cr = CamRig.I != null ? CamRig.I.Cam : null; if (cr == null || tiib == null) return;
            LaternaValgus(cr.transform.position); Suits(); if (suits != null && Time.time > suitsT) { suitsT = Time.time + .35f; var cpos = cr.transform.position; var ep = new ParticleSystem.EmitParams(); foreach (var k in Korstnad) { if ((k - cpos).sqrMagnitude > 70 * 70) continue; ep.position = k + Random.insideUnitSphere * .15f; suits.Emit(ep, 1); } }
            var cp = cr.transform.position; var f = cr.transform.forward; f.y = 0; if (f.sqrMagnitude < .01f) f = Vector3.forward; f.Normalize();
            ank = cp + f * 7f; ank.y = Lohesaar.H(ank.x, ank.z); float t = Time.time, dt = Mathf.Min(Time.deltaTime, .05f);
            bool high = cp.y - Lohesaar.H(cp.x, cp.z) > 25 || (Env.I != null && Env.I.NightK > .5f); /* öösel liblikaid pole */ // lennul ja ülevaates liblikaid ei näe
            for (int c = 0; c < 4; c++) bm[c].Clear();
            if (!high)
                for (int i = 0; i < NB; i++)
                {
                    var p = bp[i]; var d = p - ank; d.y = 0;
                    if (!init || d.sqrMagnitude > 14 * 14) { float a = Random.value * Mathf.PI * 2, r = 2 + Random.value * 9; p = ank + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); p.y = Lohesaar.H(p.x, p.z) + 1f + Random.value; bv[i] = Random.onUnitSphere; }
                    float n1 = Mathf.PerlinNoise(i * 7.3f, t * .35f) - .5f, n2 = Mathf.PerlinNoise(t * .35f, i * 3.1f) - .5f;
                    var v = bv[i] + new Vector3(n1, 0, n2) * 3f * dt * 10; v.y = 0; if (v.sqrMagnitude < .01f) v = Vector3.forward; v = v.normalized; bv[i] = v;
                    p += v * 1.3f * dt; float gy = Lohesaar.H(p.x, p.z); if (gy < .4f) { bv[i] = -v; continue; } // üle vee ei lenda
                    p.y = Mathf.Lerp(p.y, gy + 1.3f + Mathf.Sin(t * 1.7f + i) * .5f, dt * 3f); bp[i] = p;
                    float flap = .25f + .75f * Mathf.Abs(Mathf.Sin(t * 11f + bf[i]));
                    bm[i % 4].Add(Matrix4x4.TRS(p, Quaternion.LookRotation(v) * Quaternion.Euler(-15, 0, 0), new Vector3(flap, 1, 1) * .7f)); // pildil 1,3 oli nagu paberileht
                }
            init = true;
            lm.Clear();
            for (int i = 0; i < NL; i++)
            {   // linnud: suur ring saare kohal, kergelt lainetav kõrgus
                float a = t * (.06f + i * .007f) + i * 1.05f, r = 70 + 25 * Mathf.Sin(i * 2.3f); var p = new Vector3(Mathf.Cos(a) * r + (i % 2) * 6, 58 + 6 * Mathf.Sin(t * .3f + i), Mathf.Sin(a) * r - 40);
                var v = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)); float flap = .3f + .7f * Mathf.Abs(Mathf.Sin(t * 4f + i * 1.7f));
                lm.Add(Matrix4x4.TRS(p, Quaternion.LookRotation(v) * Quaternion.Euler(0, 0, 8), new Vector3(flap, 1, 1) * 1.6f));
            }
            for (int c = 0; c < 4; c++) if (bm[c].Count > 0) Graphics.RenderMeshInstanced(rpL[c], tiib, 0, bm[c]);
            Graphics.RenderMeshInstanced(rpB, lind, 0, lm);
        }
    }
    /// 28.11 tuuleveski tiivad: pöörleb ümber oma z-telje
    public class Poorleja : MonoBehaviour { public float Kiirus = 20; void Update() { transform.Rotate(0, 0, -Kiirus * Time.deltaTime, Space.Self); } }
}
