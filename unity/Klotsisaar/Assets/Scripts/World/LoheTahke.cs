// Tahke kaart (26.11, Ott: „Klotsu läheb asjadest läbi“): iga lähivõrgu kolmnurk, mis on maapinnast 0,3–2,0 m kõrgusel (Klotsu keha kõrgus),
// märgib 0,5 m ruudu tahkeks. Nii takistavad ka laternad, pingid, juured, kivid, aiad, letid, sillarinnatised jms – mitte ainult majade ristkülikud.
// Katused, võrad ja sillad kõrgemal ning teed ja lilled madalamal jäävad läbitavaks. Kaart laieneb 1 ruudu võrra (Klotsu keha raadius).
// -kpeida tahke = vana (ainult ristkülikud ja tüved)
using UnityEngine;

namespace Klotsi
{
    public partial class Lohesaar
    {
        const float SD = .5f; const int SN = (int)(2 * HALF / SD); byte[] solid; float[] gCache; public int SolidCells;
        static int Si(float v) { return Mathf.FloorToInt((v + HALF) / SD); }
        float Gc(int i, int j)
        {
            int k = j * SN + i; float g = gCache[k];
            if (float.IsNaN(g)) { g = H(-HALF + (i + .5f) * SD, -HALF + (j + .5f) * SD); gCache[k] = g; }
            return g;
        }
        void SolidMap()
        {
            if (Env.Hide("tahke")) return;
            float t0 = Time.realtimeSinceStartup; solid = new byte[SN * SN]; gCache = new float[SN * SN]; for (int k = 0; k < gCache.Length; k++) gCache[k] = float.NaN;
            System.Action<Vector3, Vector3, Vector3> tri = (a, b, c) =>
            {
                int ia = Si(a.x), ja = Si(a.z), ib = Si(b.x), jb = Si(b.z), ic = Si(c.x), jc = Si(c.z);
                if (ia < 0 || ja < 0 || ib < 0 || jb < 0 || ic < 0 || jc < 0 || ia >= SN || ja >= SN || ib >= SN || jb >= SN || ic >= SN || jc >= SN) return;
                float ha = a.y - Gc(ia, ja), hb = b.y - Gc(ib, jb), hc = c.y - Gc(ic, jc);
                if (Mathf.Max(ha, Mathf.Max(hb, hc)) < .3f || Mathf.Min(ha, Mathf.Min(hb, hc)) > 2f) return; // maapind/tee või katus/võra
                float L = Mathf.Max((b - a).magnitude, Mathf.Max((c - b).magnitude, (a - c).magnitude)); int n = Mathf.Clamp(Mathf.CeilToInt(L / .3f), 1, 200);
                for (int i = 0; i <= n; i++) for (int j = 0; i + j <= n; j++)
                    {
                        var p = a + (b - a) * (i / (float)n) + (c - a) * (j / (float)n); int pi = Si(p.x), pj = Si(p.z); if (pi < 0 || pj < 0 || pi >= SN || pj >= SN) continue;
                        float hh = p.y - Gc(pi, pj); if (hh > .3f && hh < 2f) solid[pj * SN + pi] = 1;
                    }
            };
            for (int i = 0; i < NC; i++) for (int j = 0; j < NC; j++) if (nb[i, j] != null) nb[i, j].ForTris(tri);
            // 28.11 (Ott: „Klotsu läheb läbi asjade“): komplekti asjad (tünnid, kastid, korvid, kivid, vanker) tahkeks – ring jalajälje järgi
            if (!Env.Hide("kittahke")) foreach (var kv in Kit)
                {
                    string k = kv.Key; float rr = 0, sc = new Vector3(kv.Value.m00, kv.Value.m10, kv.Value.m20).magnitude;
                    if (k.StartsWith("rock_")) rr = 1.35f * sc; /* 28.11 telefonipilt: Klotsu kivi sees (mudel ~1,5 m raadiusega) */ else if (k.StartsWith("barrel") || k.StartsWith("Barrel_") || k.StartsWith("wine_barrel") || k.StartsWith("wooden_crate") || k.StartsWith("FarmCrate") || k.StartsWith("compost") || k.StartsWith("Prop_Crate")) rr = .42f * sc; else if (k.StartsWith("Prop_Wagon")) rr = 1.4f * sc; else if (k.StartsWith("boulder") || k.StartsWith("namaqualand")) rr = 1f * sc;
                    if (rr <= 0) continue; float cx = kv.Value.m03, cz = kv.Value.m23; int r = Mathf.CeilToInt(rr / SD);
                    for (int dj = -r; dj <= r; dj++) for (int di = -r; di <= r; di++) { if ((di * di + dj * dj) * SD * SD > rr * rr) continue; int pi = Si(cx) + di, pj = Si(cz) + dj; if (pi >= 0 && pj >= 0 && pi < SN && pj < SN) solid[pj * SN + pi] = 1; }
                }
            // 28.11 (Ott: „trepp teel – ei pääse edasi“): linna alleed ja nende trepid läbitavaks (trepiastmed olid 0,3–2 m kõrgused → tahked, kalle > 1,1 → keelatud)
            lane = new bool[SN * SN];
            foreach (var L in LANES) { var pts = new System.Collections.Generic.List<Vector2>(); Smooth(L, pts); for (int i = 0; i + 1 < pts.Count; i++) { var a = pts[i]; var b = pts[i + 1]; int n = Mathf.CeilToInt((b - a).magnitude / .4f); for (int t = 0; t <= n; t++) { var p = Vector2.Lerp(a, b, t / (float)n); int ci = Si(p.x), cj = Si(p.y); for (int dj = -3; dj <= 3; dj++) for (int di = -3; di <= 3; di++) { int pi = ci + di, pj = cj + dj; if (pi >= 0 && pj >= 0 && pi < SN && pj < SN && (di * di + dj * dj) <= 9) lane[pj * SN + pi] = true; } } } }
            // laienda 1 ruut (keha raadius ~0,35 m)
            var d = new byte[SN * SN];
            for (int j = 1; j < SN - 1; j++) for (int i = 1; i < SN - 1; i++) { int k = j * SN + i; if (solid[k] == 1 || solid[k - 1] == 1 || solid[k + 1] == 1 || solid[k - SN] == 1 || solid[k + SN] == 1) { d[k] = 1; SolidCells++; } }
            // teed, sillad ja rööpad jäävad läbitavaks (robot 26.11: 12 ringtee punkti sillal/rööbastel kinni); Vanapuu juured läbitavad (muna ja lugemisnurk juurte vahel, tüvel oma ristkülik)
            for (int j = 0; j < SN; j++) for (int i = 0; i < SN; i++)
                {
                    int k = j * SN + i; if (d[k] == 0) continue; float x = -HALF + (i + .5f) * SD, z = -HALF + (j + .5f) * SD;
                    if (RoadDist(x, z) < 1.7f || lane[k] || (new Vector2(x, z) - RegPos[2]).sqrMagnitude < 16 * 16) { d[k] = 0; SolidCells--; }
                }
            solid = d; gCache = null;
            Debug.Log("[K] tahke kaart: " + SolidCells + " ruutu (" + (SolidCells * SD * SD).ToString("0") + " m²), " + ((Time.realtimeSinceStartup - t0) * 1000).ToString("0") + " ms");
        }
        bool[] lane; bool OnLane(float x, float z) { if (lane == null) return false; int i = Si(x), j = Si(z); return i >= 0 && j >= 0 && i < SN && j < SN && lane[j * SN + i]; }
        bool SolidAt(float x, float z) { if (solid == null) return false; int i = Si(x), j = Si(z); return i >= 0 && j >= 0 && i < SN && j < SN && solid[j * SN + i] == 1; }
    }
}
