// KuresLiiklus.cs – 23.12 (Ott: „autosid peaks linnas oluliselt rohkem olema ja nad peaksid ringi sõitma nagu päris linnas“).
// Sõiduteede graafik (OSM-i sõiduteed, ühised tipud = ristmikud), ~26 sõitvat autot mängija ümber (spawn 70–190 m, kaugemal taaskasutatakse),
// parempoolne liiklus, hoiavad pikivahet, aeglustavad käänakutes, peatuvad mängija ees. Autod = KuresAuto mallid (sama välimus kui parkivatel).
// Mudelite vahetus hiljem: määra `Kures.AutoMudel` (liik 0..4 → GameObject, ees = +X, maapind y = 0). Lüliti: -khide liiklus.
// KONTROLLIMATA ehitusega (litsents puudub, 23.12): kompileerimata, pildiga kontrollimata.
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class Kures
    {
        struct LgKant { public int n; public float w; }
        class LgAuto
        {
            public GameObject go, peen, kauge; public int a, b, liik; public float u, L, v, vMax, lane, w, seisT, vaim; public Vector2 dir, edir, xz; public bool aktiivne;
        }
        bool lgOn; readonly List<Vector2> lgN = new List<Vector2>(); readonly List<List<LgKant>> lgK = new List<List<LgKant>>(); readonly List<LgAuto> lgA = new List<LgAuto>();
        Transform lgRoot; readonly System.Random lgR = new System.Random(2312); float lgT; int lgKaader;
        const int LG_N = 26;
        /// mängija koht (KuresLugu.LateUpdate); autod peatuvad tema ees
        public Vector3 LiiklusMangija = new Vector3(0, -1e5f, 0);
        /// hilisemad Tripo sõidukimudelid: (liik, värv) → mudel, ees = +X, jalamil y = 0; null → oma mall
        public static System.Func<int, Color32, GameObject> AutoMudel;

        void LiiklusAlgus()
        {
            if (Env.Hide("liiklus") || KuresAuto.Mat() == null) return;
            var key = new Dictionary<long, int>();
            System.Func<Vector2, int> node = q =>
            {
                long k = (long)Mathf.RoundToInt(q.x * 5) * 4000037L + Mathf.RoundToInt(q.y * 5); int id;
                if (!key.TryGetValue(k, out id)) { id = lgN.Count; key[k] = id; lgN.Add(q); lgK.Add(new List<LgKant>()); }
                return id;
            };
            foreach (var t in Teed)
            {
                if (!Soidutee(t)) continue; int ka = Kate(t); if (ka != K_ASFALT && ka != K_PLAAT && ka != K_MUNAKIVI) continue;
                for (int s = 0; s + 1 < t.p.Length; s++)
                {
                    Vector2 a = t.p[s], b = t.p[s + 1]; if ((b - a).sqrMagnitude < .09f) continue;
                    var m = (a + b) * .5f; if (InPoly(PLATS, m.x, m.y)) continue; // jalakäijate plats
                    int ia = node(a), ib = node(b); if (ia == ib) continue;
                    lgK[ia].Add(new LgKant { n = ib, w = t.w }); lgK[ib].Add(new LgKant { n = ia, w = t.w });
                }
            }
            if (lgN.Count < 10) return;
            lgRoot = new GameObject("liiklus").transform; lgRoot.SetParent(transform, false); lgOn = true;
            Debug.Log("[K] liiklus: sõiduteede tippe " + lgN.Count);
        }

        LgAuto LgLoo()
        {
            double r = lgR.NextDouble(); int liik = r < .34 ? 0 : r < .58 ? 2 : r < .78 ? 3 : r < .92 ? 1 : 4;
            var col = Toon(Lin(AUTOD[lgR.Next(AUTOD.Length)]), .74f);
            var c = new LgAuto { liik = liik, go = new GameObject("auto") };
            c.go.transform.SetParent(lgRoot, false);
            GameObject mud = AutoMudel != null ? AutoMudel(liik, col) : null;
            if (mud != null) { mud.transform.SetParent(c.go.transform, false); c.peen = mud; }
            else
            {
                var l = new List<KuresAuto.Koht> { new KuresAuto.Koht { p = Vector3.zero, a = 0, liik = liik, col = col } }; int t1;
                c.peen = KuresAuto.Vork("peen", c.go.transform, l, 0, out t1); c.kauge = KuresAuto.Vork("kauge", c.go.transform, l, 1, out t1);
            }
            c.go.SetActive(false); return c;
        }

        void LgServ(LgAuto c)
        {
            Vector2 A = lgN[c.a], B = lgN[c.b]; var d = B - A; c.L = Mathf.Max(.1f, d.magnitude); c.edir = d / c.L; c.lane = Mathf.Clamp(c.w * .25f, .9f, 1.7f);
            c.vMax = c.w < 5.5f ? 6f : c.w < 7f ? 8f : 10.5f;
        }

        bool LgPane(LgAuto c, Vector2 cam)
        {
            for (int k = 0; k < 40; k++)
            {
                int ia = lgR.Next(lgN.Count); var q = lgN[ia]; float d = (q - cam).magnitude; if (d < 70 || d > 190 || lgK[ia].Count == 0) continue;
                var ks = lgK[ia][lgR.Next(lgK[ia].Count)]; bool vaba = true; foreach (var o in lgA) if (o != c && o.aktiivne && (o.xz - q).sqrMagnitude < 64) { vaba = false; break; }
                if (!vaba) continue;
                c.a = ia; c.b = ks.n; c.w = ks.w; LgServ(c); c.u = Mathf.Min(3f, c.L * .4f); c.v = c.vMax * .6f; c.dir = c.edir; c.seisT = 0; c.vaim = 0; c.aktiivne = true;
                var right = new Vector2(c.edir.y, -c.edir.x); c.xz = lgN[c.a] + c.edir * c.u + right * c.lane; return true;
            }
            return false;
        }

        void LgJargmine(LgAuto c)
        {
            var ks = lgK[c.b]; var eelmine = c.edir; int valik = -1; float sum = 0; var wts = new float[ks.Count];
            for (int i = 0; i < ks.Count; i++) { if (ks[i].n == c.a) continue; var nd = (lgN[ks[i].n] - lgN[c.b]).normalized; wts[i] = Mathf.Max(.2f, Vector2.Dot(eelmine, nd) + 1.2f); sum += wts[i]; }
            if (sum <= 0) { for (int i = 0; i < ks.Count; i++) if (ks[i].n == c.a) valik = i; }
            else { float x = (float)lgR.NextDouble() * sum; for (int i = 0; i < ks.Count; i++) { x -= wts[i]; if (wts[i] > 0 && x <= 0) { valik = i; break; } } if (valik < 0) for (int i = ks.Count - 1; i >= 0; i--) if (wts[i] > 0) { valik = i; break; } }
            if (valik < 0) { c.aktiivne = false; return; }
            int a0 = c.b; c.a = a0; c.b = ks[valik].n; c.w = ks[valik].w; LgServ(c);
            float turn = Vector2.Angle(eelmine, c.edir); if (turn > 35) c.vMax *= .5f; else if (turn > 15) c.vMax *= .8f;
        }

        void LiiklusKaader()
        {
            if (!lgOn) return; float dt = Mathf.Min(Time.deltaTime, .1f); lgKaader++;
            Vector3 cam3 = CamRig.I != null && CamRig.I.Cam != null ? CamRig.I.Cam.transform.position : Spawn; var cam = new Vector2(cam3.x, cam3.z);
            if (lgA.Count < LG_N && lgKaader % 4 == 0) lgA.Add(LgLoo()); // ühe auto kaupa, et käivitus ei hangi
            lgT -= dt; bool taasta = lgT <= 0; if (taasta) lgT = 1f;
            var pl = new Vector2(LiiklusMangija.x, LiiklusMangija.z); bool plOn = LiiklusMangija.y > -1e4f; int peeneid = 0;
            foreach (var c in lgA)
            {
                if (!c.aktiivne || (taasta && (c.xz - cam).sqrMagnitude > 230 * 230)) { if (taasta && !LgPane(c, cam)) { c.go.SetActive(false); c.aktiivne = false; } if (!c.aktiivne) continue; }
                // takistus ees
                float vaba = 99; var h = c.dir;
                foreach (var o in lgA)
                {
                    if (o == c || !o.aktiivne) continue; var d = o.xz - c.xz; float ees = Vector2.Dot(d, h); if (ees < .3f || ees > 14) continue;
                    if (c.vaim > 0 && ees > 3) continue; if (Mathf.Abs(d.x * h.y - d.y * h.x) < 1.9f) vaba = Mathf.Min(vaba, ees - 4.6f);
                }
                if (plOn) { var d = pl - c.xz; float ees = Vector2.Dot(d, h); if (ees > 0 && ees < 18 && Mathf.Abs(d.x * h.y - d.y * h.x) < 1.8f) vaba = Mathf.Min(vaba, ees - 3.2f); }
                float siht = c.vMax * Mathf.Clamp01((vaba - 1.2f) / 9f); if (vaba < 1.5f) siht = 0;
                c.v = Mathf.MoveTowards(c.v, siht, (siht > c.v ? 2.6f : 9f) * dt);
                if (c.v < .2f) { c.seisT += dt; if (c.seisT > 4) { c.vaim = 3; c.seisT = 0; } } else c.seisT = 0; if (c.vaim > 0) c.vaim -= dt;
                c.u += c.v * dt; int kaitseks = 0; while (c.u >= c.L && kaitseks++ < 4) { c.u -= c.L; LgJargmine(c); if (!c.aktiivne) break; }
                if (!c.aktiivne) { c.go.SetActive(false); continue; }
                var right = new Vector2(c.edir.y, -c.edir.x); var tgt = lgN[c.a] + c.edir * Mathf.Min(c.u, c.L) + right * c.lane;
                float k = 1 - Mathf.Exp(-10f * dt); c.xz = Vector2.Lerp(c.xz, tgt, k); c.dir = Vector2.Lerp(c.dir, c.edir, 1 - Mathf.Exp(-7f * dt)).normalized;
                float y = Ground(new Vector3(c.xz.x, 0, c.xz.y)) + .05f; var tr = c.go.transform; tr.position = new Vector3(c.xz.x, y, c.xz.y);
                tr.rotation = Quaternion.LookRotation(new Vector3(-c.dir.y, 0, c.dir.x), Vector3.up); // KuresAuto: kohalik +X = sõidusuund
                float dist = (c.xz - cam).magnitude; bool nah = dist < 230; if (c.go.activeSelf != nah) c.go.SetActive(nah);
                bool peen = dist < 50 && peeneid < 10; if (peen) peeneid++;
                if (c.kauge != null) { if (c.peen.activeSelf != peen) c.peen.SetActive(peen); if (c.kauge.activeSelf == peen) c.kauge.SetActive(!peen); }
            }
        }
    }
}
