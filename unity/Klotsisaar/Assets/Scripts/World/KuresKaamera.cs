// O-311 (Ott 06.12: „kaamera lõikab pidevalt objekte … ei näe kuhu minna“): tegelased kaamera juures või kaamera ja Klotsu vahel
// muutuvad nähtamatuks (renderer välja, loogika käib edasi) – kaamera ei lõika tegelast ega kata Klotsut. Robotile: tegelane = takistus kaamera mõõdikus.
using System.Collections.Generic;
using UnityEngine;

namespace Klotsi
{
    public partial class KuresLugu
    {
        class KamObj { public GameObject Go; public Renderer[] R; public float H; public bool Peidus; }
        readonly Dictionary<GameObject, KamObj> kamObj = new Dictionary<GameObject, KamObj>(); readonly List<GameObject> kamList = new List<GameObject>(); float kamListT;
        bool kamLisatud;

        KamObj KamGet(GameObject g)
        {
            KamObj o; if (!kamObj.TryGetValue(g, out o)) { var id = KamId(g); o = new KamObj { Go = g, R = g.GetComponentsInChildren<Renderer>(true), H = id != null ? Loomake.TripoH(id) : 2.4f }; kamObj[g] = o; }
            return o;
        }
        void KamNimekiri()
        {
            kamList.Clear();
            foreach (var e in rahvas) if (e.L != null) kamList.Add(e.L.gameObject);
            foreach (var h in hahmud.Values) if (h != null && (h.C != null || h.L != null) && h.Id != "lohe") kamList.Add(h.gameObject);
            if (Ber != null) kamList.Add(Ber.gameObject);
            if (puhadGo != null) foreach (var l in puhadGo.GetComponentsInChildren<Loomake>()) kamList.Add(l.gameObject);
        }
        string KamId(GameObject g) { foreach (var h in hahmud.Values) if (h != null && (h.C != null || h.L != null) && h.gameObject == g) return h.Id; foreach (var e in rahvas) if (e.L != null && e.L.gameObject == g) return e.Id.TrimStart('_'); return null; }

        /// kas tegelane on kaamera joonel (kaamera → Klotsu pea) või kaamera juures
        static bool KamEes(Vector3 cam, Vector3 tp, Vector3 p, float h)
        {
            if ((new Vector2(cam.x - p.x, cam.z - p.z)).sqrMagnitude < 1.3f * 1.3f && cam.y < p.y + h + .4f) return true; // kaamera tegelase sees / vastu
            var ab = tp - cam; var a2 = new Vector2(ab.x, ab.z); float L2 = a2.sqrMagnitude; if (L2 < 1e-3f) return false;
            float t = Mathf.Clamp01(Vector2.Dot(new Vector2(p.x - cam.x, p.z - cam.z), a2) / L2); if (t > .88f) return false;
            var q = cam + ab * t; if (q.y > p.y + h + .15f) return false; // joon käib üle pea
            return (new Vector2(q.x - p.x, q.z - p.z)).sqrMagnitude < .8f * .8f;
        }
        void KamKaader()
        {
            var c = CamRig.I; if (c == null || K == null || Env.Hide("kaamlinn")) return;
            if (!kamLisatud) { kamLisatud = true; var s0 = c.SeesLisa; c.SeesLisa = q => (s0 != null && s0(q)) || TegelaneSees(q); }
            if (Time.time > kamListT) { kamListT = Time.time + 1.5f; KamNimekiri(); }
            var cam = c.Cam.transform.position; var tp = K.transform.position + Vector3.up * 1.5f; bool jalg = !c.Film && c.View != 1;
            foreach (var g in kamList)
            {
                if (g == null) continue; var o = KamGet(g); bool p = jalg && g.activeInHierarchy && KamEes(cam, tp, g.transform.position, o.H);
                if (p != o.Peidus) { o.Peidus = p; foreach (var r in o.R) if (r != null) r.enabled = !p; }
            }
        }
        /// punkt nähtava tegelase kehas (robot: kaamera tegelase sees / vaade varjatud)
        bool TegelaneSees(Vector3 q)
        {
            foreach (var g in kamList)
            {
                if (g == null || !g.activeInHierarchy) continue; KamObj o; if (!kamObj.TryGetValue(g, out o) || o.Peidus) continue; var p = g.transform.position;
                if (q.y > p.y && q.y < p.y + o.H && (new Vector2(q.x - p.x, q.z - p.z)).sqrMagnitude < (o.H * .17f) * (o.H * .17f)) return true;
            }
            return false;
        }
    }
}
