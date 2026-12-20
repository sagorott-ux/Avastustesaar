// 05.12 (Ott: „4.“ — uus linnaosa sama detailsena kui Keskväljak): mereäär = jahisadam + linnarand. Asukohad OSM-ist, kuju Maa-ameti ortofotolt.
// Jahisadam: 3 ujuvkaid näppkaidega (OSM man_made=pier floating), mööda saab kõndida (S.Sillad); kevadest sügiseni paadid kai ääres,
// talvel paadid alustel ja presendi all kaldal; kaks kivimuuli, sissesõidu tuled (vasakul punane, paremal roheline), kailaternad.
// Rand: 4 rannavõrkpalliplatsi (OSM) võrkudega, 2 vetelpäästetorni, riietuskabiinid, pingid, prügikastid; suvel päikesevarjud,
// lamamistoolid ja ujumisala poid; lahe läänekaldal väike ujuvkai. Luiged ja pardid ujuvad sadamas ja rannas. Robot: -seq kuresmeri.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public partial class KuresLugu
    {
        public bool MeriRobot; GameObject meriGo; bool meriSillad; int meriHooaeg = -9; float meriT;
        readonly List<Material> meriTuled = new List<Material>(); readonly List<Material> meriVilkur = new List<Material>(); readonly List<GameObject> meriTykid = new List<GameObject>(); readonly List<Bounds> meriB = new List<Bounds>();
        readonly List<Vector3> paadiKohad = new List<Vector3>(); readonly List<Vector3> meriKohad = new List<Vector3>();
        class Ujuja { public Transform T; public Vector3 C; public float R, A, Kiirus, Faas; }
        readonly List<Ujuja> ujujad = new List<Ujuja>(); int meriPaate, meriAlusel, meriVorke;
        // OSM: ujuvkaide teljed kalda kõnniteest kai otsani; 4. on lahe läänekalda väike kai
        static readonly Vector2[] KAI_A = { new Vector2(-853.6f, -794.6f), new Vector2(-867.1f, -827.7f), new Vector2(-886.4f, -874.7f), new Vector2(-692f, -988.6f) };
        static readonly Vector2[] KAI_B = { new Vector2(-773.4f, -825.9f), new Vector2(-791.7f, -857.8f), new Vector2(-811.6f, -905.6f), new Vector2(-671.8f, -996.4f) };
        // ortofoto: kivimuulid (lääne muul ja lõuna muul, mis algab poolsaarelt)
        static readonly Vector2[][] MUULID = { new[] { new Vector2(-890, -910), new Vector2(-888, -942), new Vector2(-872, -967) }, new[] { new Vector2(-768, -1000), new Vector2(-780, -996), new Vector2(-800, -990), new Vector2(-814, -990), new Vector2(-840, -999), new Vector2(-864, -1007) } };
        static readonly Vector2 TULI_PUN = new Vector2(-872, -967), TULI_ROH = new Vector2(-864, -1007);
        static readonly Vector2[][] VORKPALL = { // OSM leisure=pitch sport=beachvolleyball
            new[] { new Vector2(-527.1f, -796.9f), new Vector2(-534.7f, -808.2f), new Vector2(-517.1f, -819.9f), new Vector2(-509.5f, -808.5f) },
            new[] { new Vector2(-504.8f, -811.6f), new Vector2(-512.4f, -822.9f), new Vector2(-494.8f, -834.5f), new Vector2(-487.2f, -823.2f) },
            new[] { new Vector2(-481.2f, -826.2f), new Vector2(-488.8f, -837.6f), new Vector2(-471.2f, -849.2f), new Vector2(-463.6f, -837.9f) },
            new[] { new Vector2(-455.5f, -842.8f), new Vector2(-463.1f, -854.1f), new Vector2(-445.5f, -865.7f), new Vector2(-437.9f, -854.4f) } };
        static readonly Vector2[][] KAI_JALG = { new[] { new Vector2(-826.2f, -727.7f), new Vector2(-836.6f, -753.2f), new Vector2(-853.6f, -794.6f), new Vector2(-867.1f, -827.7f), new Vector2(-886.4f, -874.7f), new Vector2(-895.1f, -895.7f) }, new[] { new Vector2(-853.6f, -794.6f), new Vector2(-856.9f, -793.3f) }, new[] { new Vector2(-867.1f, -827.7f), new Vector2(-870.4f, -826.4f) }, new[] { new Vector2(-886.4f, -874.7f), new Vector2(-889.5f, -873.5f) } };
        static float LoiguKaugus(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); return (a + ab * t - p).magnitude; }
        static readonly Vector2 SADAM_C = new Vector2(-835, -860), RAND_C = new Vector2(-545, -870);
        static readonly KC[] PAAT_V = { KC.KlotsSin, KC.Must, KC.KlotsPun, KC.KatusTurk, KC.Vaht, KC.KlotsSin };

        /// aastaaja järgi uuesti (HooaegVali kutsub): sillad lisatakse üks kord, paadid / varjud / poid vastavalt aastaajale
        void MeriUuenda(int h)
        {
            if (Env.Hide("meri") || h == meriHooaeg) return; meriHooaeg = h; var sw = System.Diagnostics.Stopwatch.StartNew();
            S.TakistusedMaha(2); if (meriGo != null) Destroy(meriGo); meriGo = new GameObject("meri"); meriGo.transform.SetParent(transform, false);
            meriTuled.Clear(); meriVilkur.Clear(); meriTykid.Clear(); meriB.Clear(); paadiKohad.Clear(); meriKohad.Clear(); ujujad.Clear(); meriPaate = 0; meriAlusel = 0; meriVorke = 0;
            var kb = new KB { Solid = false }; var tuli = new KB { Solid = false }; var rnd = new System.Random(5 + h);
            for (int i = 0; i < KAI_A.Length; i++) Ujuvkai(kb, tuli, KAI_A[i], KAI_B[i], i < 3, h != 0, rnd);
            foreach (var m in MUULID) Muul(kb, m, rnd);
            Majakas(kb, TULI_PUN, KC.KlotsPun, new Color(1, .15f, .1f)); Majakas(kb, TULI_ROH, KC.KlotsRoh, new Color(.2f, 1, .3f));
            if (h == 0) TalvePaadid(kb, rnd);
            meriSillad = true; MeriTykk(kb, "meri_sadam"); TuliTykk(tuli, "meri_kailaternad", new Color(1, .86f, .6f), meriTuled);
            var rk = new KB { Solid = false }; Rand(rk, h, rnd); MeriTykk(rk, "meri_rand");
            Linnud(rnd);
            Debug.Log("[K] meri: hooaeg " + h + ", paate kai ääres " + meriPaate + ", alustel " + meriAlusel + ", võrke " + meriVorke + ", linde " + ujujad.Count + ", silda " + S.Sillad.Count + ", " + sw.ElapsedMilliseconds + " ms");
        }
        void MeriTykk(KB kb, string nm) { var g = kb.Go(nm, meriGo.transform); var r = g.GetComponent<Renderer>(); meriTykid.Add(g); meriB.Add(r != null ? r.bounds : new Bounds(new Vector3(-700, 0, -900), new Vector3(500, 60, 400))); }
        void TuliTykk(KB kb, string nm, Color c, List<Material> L)
        {
            var g = kb.Go(nm, meriGo.transform); var r = g.GetComponent<Renderer>(); if (r == null) return; var m = new Material(Mats.Emit(Texture2D.whiteTexture, c, c * 2)) { name = nm }; m.SetColor("_BaseColor", c); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; L.Add(m); meriTykid.Add(g); meriB.Add(r.bounds);
        }
        static void Q2(KB k, Vector3 a, Vector3 b, Vector3 c, Vector3 d, KC kc) { k.Quad(a, b, c, d, kc, -1); k.Quad(d, c, b, a, kc, -1); }
        static Matrix4x4 Raam(Vector3 p, Vector3 fwd) { return Matrix4x4.TRS(p, Quaternion.LookRotation(new Vector3(fwd.x, 0, fwd.z).normalized), Vector3.one); }

        /// ujuvkai: betoonponton puitlaudisega, kalda poolt sild, näppkaid mõlemal pool, elektri-/valguspostid, paadid näppude vahel
        void Ujuvkai(KB kb, KB tuli, Vector2 a, Vector2 b, bool sormed, bool paadid, System.Random rnd)
        {
            var d2 = b - a; float L = d2.magnitude; var d = new Vector3(d2.x, 0, d2.y) / L; var w = new Vector3(-d.z, 0, d.x); var A = new Vector3(a.x, 0, a.y);
            float s0 = 0; for (float s = 0; s < L; s += .5f) { var p = A + d * s; if (Kures.H(p.x, p.z) < 1.05f) { s0 = Mathf.Max(0, s - 1.5f); break; } }
            if (!meriSillad) S.Sillad.Add(new Kures.Sild { p = new Vector2(a.x, a.y) + d2 / L * s0, d = d2 / L, L = L - s0 });
            var m0 = kb.M; kb.M = Raam(A + d * s0, d); float Lk = L - s0;
            kb.Box(new Vector3(-1.2f, .55f, 0), new Vector3(1.2f, 1.25f, Lk), KC.Puit, KC.Kai, false); // ponton: laudis peal, betoon küljel
            kb.Box(new Vector3(-1.32f, .95f, 0), new Vector3(-1.2f, 1.18f, Lk), KC.PuitTume, KC.PuitTume, false); kb.Box(new Vector3(1.2f, .95f, 0), new Vector3(1.32f, 1.18f, Lk), KC.PuitTume, KC.PuitTume, false); // vöörlauad
            for (float s = 9; s < Lk - 1; s += 12) { float x = ((int)(s / 12) % 2 == 0 ? -1 : 1) * .95f; kb.Box(new Vector3(x - .16f, 1.25f, s - .16f), new Vector3(x + .16f, 2.2f, s + .16f), KC.Vaht, KC.Vaht, false); kb.Box(new Vector3(x - .17f, 1.9f, s - .17f), new Vector3(x + .17f, 1.96f, s + .17f), KC.KlotsSin, KC.KlotsSin, false); tuli.M = kb.M; tuli.Ball(new Vector3(x, 2.36f, s), new Vector3(.22f, .19f, .22f), 6, KC.Vaht); }
            if (s0 > 0 || Lk > 25) for (int k = 0; k < 2; k++) { float s = Lk - .5f; kb.Cyl(new Vector3(k == 0 ? -.9f : .9f, 1.25f, s), .14f, .45f, 6, KC.PuitTume, KC.PuitTume); } // pollarid otsas
            if (sormed)
                for (float s = 10; s < Lk - 2.5f; s += 4.6f) foreach (var sg in new[] { -1f, 1f })
                    {
                        kb.Box(new Vector3(sg > 0 ? 1.2f : -8.2f, .78f, s - .32f), new Vector3(sg > 0 ? 8.2f : -1.2f, 1.12f, s + .32f), KC.Puit, KC.Kai, false); // näppkai 7 m
                        kb.Cyl(new Vector3(sg * 8.05f, -.6f, s), .12f, 2.4f, 5, KC.Metall, KC.Metall); // poi-/vaiaots
                        if (!paadid || s + 4.6f >= Lk - 2.5f) continue; var r = (float)rnd.NextDouble(); if (r > .72f) continue;
                        float pl = 6.4f + (float)rnd.NextDouble() * 2.6f; var pc = new Vector3(sg * (1.6f + pl * .5f), 0, s + 2.3f); var wp = kb.M.MultiplyPoint3x4(pc);
                        if (Kures.H(wp.x, wp.z) > -.3f) continue; Paat(kb, Matrix4x4.TRS(pc, Quaternion.LookRotation(new Vector3(-sg, 0, 0)), Vector3.one), pl, rnd.NextDouble() < .62 ? 0 : 1, rnd.Next(PAAT_V.Length), false); paadiKohad.Add(wp); meriPaate++;
                    }
            kb.M = m0; tuli.M = Matrix4x4.identity; meriKohad.Add(A + d * (s0 + Lk * .5f));
        }

        /// paat kohalikus raamis (z = vöör, y = 0 veepiir); tyyp 0 purjekas, 1 mootorpaat; kate = talvine present (mast maas)
        static void Paat(KB kb, Matrix4x4 m, float L, int tyyp, int varv, bool kate, bool mast = true)
        {
            var m0 = kb.M; kb.M = m0 * m; float B = L * (tyyp == 0 ? .32f : .36f), F = tyyp == 0 ? .75f : .9f, ch = .08f, ke = tyyp == 0 ? -.55f : -.35f; var alus = PAAT_V[varv % PAAT_V.Length]; var kylg = alus == KC.Must && varv % 2 == 1 ? KC.Must : KC.Vaht;
            float[] zs = { -.5f, -.32f, -.05f, .2f, .38f, .5f }, hw = { .8f, .94f, 1f, .88f, .55f, .02f }, yd = { 1f, 1f, 1.02f, 1.08f, 1.16f, 1.26f };
            System.Func<int, float, Vector3> D = (i, s) => new Vector3(s * hw[i] * B * .5f, yd[i] * F, zs[i] * L), C = (i, s) => new Vector3(s * hw[i] * B * .43f, ch, zs[i] * L * .985f);
            System.Func<int, Vector3> Kl = i => new Vector3(0, ke * (i == 0 || i == 5 ? .45f : 1), zs[i] * L * .96f);
            for (int i = 0; i < 5; i++)
            {
                foreach (var s in new[] { -1f, 1f })
                {
                    Q2(kb, D(i, s), D(i + 1, s), C(i + 1, s), C(i, s), kylg); Q2(kb, C(i, s), C(i + 1, s), Kl(i + 1), Kl(i), alus);
                    var o = new Vector3(s * .012f, 0, 0); Q2(kb, Vector3.Lerp(C(i, s), D(i, s), .1f) + o, Vector3.Lerp(C(i + 1, s), D(i + 1, s), .1f) + o, Vector3.Lerp(C(i + 1, s), D(i + 1, s), .2f) + o, Vector3.Lerp(C(i, s), D(i, s), .2f) + o, alus); // veepiiri triip
                }
                Q2(kb, D(i, -1), D(i, 1), D(i + 1, 1), D(i + 1, -1), tyyp == 0 ? KC.Puit : KC.Vaht);
            }
            Q2(kb, D(0, -1), D(0, 1), C(0, 1), C(0, -1), kylg); kb.Tri(C(0, -1), C(0, 1), Kl(0), alus); kb.Tri(Kl(0), C(0, 1), C(0, -1), alus); // ahter
            if (tyyp == 0)
            {
                kb.Box(new Vector3(-B * .27f, F, -L * .22f), new Vector3(B * .27f, F + .5f, L * .12f), KC.Vaht, KC.Vaht, false); kb.Box(new Vector3(-B * .275f, F + .2f, -L * .16f), new Vector3(B * .275f, F + .33f, L * .06f), KC.Must, KC.Must, false);
                kb.Box(new Vector3(-.06f, ke - .55f, -L * .1f), new Vector3(.06f, ke, L * .08f), KC.Must, KC.Must, false); // kiil
                if (mast)
                {
                    float mh = F + .5f + L * 1.25f; var mt = new Vector3(0, mh, L * .14f); kb.Cyl(new Vector3(0, F + .5f, L * .14f), .07f, L * 1.25f, 6, KC.Metall, KC.Metall);
                    Lohesaar.Beam(kb, new Vector3(0, F + 1.55f, L * .14f), new Vector3(0, F + 1.45f, -L * .36f), .09f, KC.Metall); Lohesaar.Beam(kb, new Vector3(0, F + 1.7f, L * .12f), new Vector3(0, F + 1.6f, -L * .3f), .26f, varv % 3 == 0 ? KC.KlotsPun : KC.KlotsSin); // poom, purjekate
                    Lohesaar.Beam(kb, mt, D(5, 0), .025f, KC.Metall); Lohesaar.Beam(kb, mt, new Vector3(0, F, -L * .48f), .025f, KC.Metall); foreach (var s in new[] { -1f, 1f }) Lohesaar.Beam(kb, mt + Vector3.down * .3f, D(2, s), .02f, KC.Metall); // vantid
                }
            }
            else
            {
                kb.Box(new Vector3(-B * .36f, F, -L * .05f), new Vector3(B * .36f, F + .85f, L * .22f), KC.Vaht, KC.Vaht, false); kb.Box(new Vector3(-B * .365f, F + .4f, -L * .02f), new Vector3(B * .365f, F + .72f, L * .225f), KC.Must, KC.Must, false);
                kb.Box(new Vector3(-B * .3f, F + .85f, -L * .02f), new Vector3(B * .3f, F + .92f, L * .2f), alus == KC.Vaht ? KC.KlotsSin : alus, alus == KC.Vaht ? KC.KlotsSin : alus, false); // katuseserv
                kb.Box(new Vector3(-.22f, F - .35f, -L * .5f - .32f), new Vector3(.22f, F + .45f, -L * .5f), KC.Must, KC.Must, false); // päramootor
                for (int i = 1; i < 4; i++) foreach (var s in new[] { -1f, 1f }) Lohesaar.Beam(kb, D(i, s) * .96f + Vector3.up * .45f, D(i + 1, s) * .96f + Vector3.up * .45f, .03f, KC.Metall); // reeling
            }
            if (kate) kb.Box(new Vector3(-B * .46f, F, -L * .46f), new Vector3(B * .46f, F + .62f, L * .34f), KC.KlotsSin, KC.KlotsSin, false);
            kb.M = m0;
        }

        /// talvel paadid kaldal alustel (ortofoto: sadamaplats kontori juures), presendi all
        void TalvePaadid(KB kb, System.Random rnd)
        {
            var d = new Vector3(KAI_B[1].x - KAI_A[1].x, 0, KAI_B[1].y - KAI_A[1].y).normalized; var w = new Vector3(-d.z, 0, d.x);
            for (float z = -878; z < -796 && meriAlusel < 26; z += 6.5f) for (float x = -918; x < -846 && meriAlusel < 26; x += 3.6f)
                {
                    var c = new Vector3(x, 0, z); float L = 7 + (float)rnd.NextDouble() * 2; bool ok = true;
                    foreach (var o in new[] { Vector3.zero, d * (L * .5f), -d * (L * .5f), w * 1.6f, -w * 1.6f }) { var p = c + o; if (!S.Walk(p) || S.OnVesi(p) || Kures.H(p.x, p.z) < .7f || S.HouseAt(p.x, p.z, 1.2f) != null || S.AutoTeel(new Vector2(p.x, p.z))) { ok = false; break; } }
                    if (ok) foreach (var f in KAI_JALG) for (int k = 0; k + 1 < f.Length && ok; k++) if (LoiguKaugus(new Vector2(c.x, c.z), f[k], f[k + 1]) < 3.2f) ok = false; // kõnnitee kaide juurde jääb vabaks
                    if (!ok || paadiKohad.Any(q => (q - c).sqrMagnitude < 3.4f * 3.4f)) continue;
                    float g = Kures.H(c.x, c.z); var pc = new Vector3(c.x, g + 1.05f, c.z); int t = rnd.NextDouble() < .6 ? 0 : 1;
                    Paat(kb, Raam(pc, d), L, t, rnd.Next(PAAT_V.Length), rnd.NextDouble() < .75, false); /* talvel mastid maas */ paadiKohad.Add(c); meriAlusel++;
                    for (int k = 0; k < 4; k++) { var o = d * ((k < 2 ? -1 : 1) * L * .22f) + w * ((k % 2 == 0 ? -1 : 1) * L * .14f); var q = c + o; Lohesaar.Beam(kb, new Vector3(q.x, Kures.H(q.x, q.z), q.z), pc + o * .6f + Vector3.up * .15f, .07f, KC.Metall); } // tugijalad
                    kb.M = Raam(c, d); kb.Box(new Vector3(-.3f, g - .1f, -L * .2f), new Vector3(.3f, g + .3f, L * .2f), KC.PuitTume, KC.PuitTume, false); kb.M = Matrix4x4.identity; // kiilupakk
                    S.Takistus(c.x, c.z, 1.7f, 2); S.Takistus(c.x + d.x * L * .3f, c.z + d.z * L * .3f, 1.5f, 2); S.Takistus(c.x - d.x * L * .3f, c.z - d.z * L * .3f, 1.5f, 2);
                }
        }

        /// kivimuul: rahnud mõlemal küljel, pealt betoonrada (käidav nagu sild)
        void Muul(KB kb, Vector2[] pts, System.Random rnd)
        {
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                var a = pts[i]; var b = pts[i + 1]; var d2 = b - a; float L = d2.magnitude; var u = d2 / L; var d = new Vector3(u.x, 0, u.y); var w = new Vector3(-d.z, 0, d.x); var A = new Vector3(a.x, 0, a.y);
                if (!meriSillad) S.Sillad.Add(new Kures.Sild { p = a - u * 1.2f, d = u, L = L + 2.4f });
                var m0 = kb.M; kb.M = Raam(A, d); kb.Box(new Vector3(-1.3f, -.8f, -1.2f), new Vector3(1.3f, 1.25f, L + 1.2f), KC.Kai, KC.Kalju2, false); kb.M = m0;
                for (float s = 0; s < L; s += 1.5f) foreach (var sg in new[] { -1f, 1f })
                    {
                        var p = A + d * (s + (float)rnd.NextDouble()) + w * sg * (1.7f + (float)rnd.NextDouble() * .9f); if (Kures.H(p.x, p.z) > 1.0f) continue; float r = .65f + (float)rnd.NextDouble() * .5f;
                        kb.Ball(new Vector3(p.x, .35f + (float)rnd.NextDouble() * .3f, p.z), new Vector3(r * 1.2f, r * .85f, r), 6, rnd.NextDouble() < .5 ? KC.Kalju : KC.Kalju2);
                        if (rnd.NextDouble() < .5) { var p2 = p + w * sg * 1.3f; kb.Ball(new Vector3(p2.x, -.1f, p2.z), new Vector3(r, r * .8f, r * 1.1f), 5, KC.Kalju2); }
                    }
            }
        }
        /// sissesõidutuli muuli otsas: valge torn värvilise vööga, öösel vilkuv tuli
        void Majakas(KB kb, Vector2 q, KC vari, Color c)
        {
            float g = Mathf.Max(1.25f, Kures.H(q.x, q.y)); var p = new Vector3(q.x, g, q.y); kb.Cyl(p, .55f, .4f, 10, KC.Kai, KC.Kai); kb.Cyl(p + Vector3.up * .4f, .38f, 3.2f, 10, KC.Vaht, KC.Vaht);
            kb.Cyl(p + Vector3.up * 2.2f, .39f, .9f, 10, vari, vari); kb.Cyl(p + Vector3.up * 3.6f, .5f, .08f, 10, KC.Metall, KC.Metall); kb.Cyl(p + Vector3.up * 4.25f, .3f, .12f, 8, vari, vari);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Lohesaar.Beam(kb, p + new Vector3(Mathf.Cos(a) * .48f, 3.68f, Mathf.Sin(a) * .48f), p + new Vector3(Mathf.Cos(a) * .48f, 4.1f, Mathf.Sin(a) * .48f), .04f, KC.Metall); }
            var t = new KB { Solid = false }; t.Cyl(p + Vector3.up * 3.68f, .22f, .58f, 8, KC.Vaht, KC.Vaht); TuliTykk(t, "meri_tuli_" + (vari == KC.KlotsPun ? "pun" : "roh"), c, meriVilkur);
            meriKohad.Add(p);
        }

        /// linnarand: võrkpall, päästetornid, kabiinid, pingid; suvel varjud, lamamistoolid ja poid
        void Rand(KB kb, int h, System.Random rnd)
        {
            foreach (var pc in VORKPALL)
            {
                var c2 = (pc[0] + pc[1] + pc[2] + pc[3]) * .25f; var u2 = (pc[2] - pc[1]).normalized; var c = On(new Vector3(c2.x, 0, c2.y)); var u = new Vector3(u2.x, 0, u2.y); var v = new Vector3(-u.z, 0, u.x);
                var m0 = kb.M; kb.M = Matrix4x4.TRS(new Vector3(c.x, 0, c.z), Quaternion.LookRotation(u), Vector3.one); System.Func<float, float, float> G = (x, z) => { var q = kb.M.MultiplyPoint3x4(new Vector3(x, 0, z)); return Kures.H(q.x, q.z); };
                foreach (var x in new[] { -4f, 4f }) Lohesaar.Beam(kb, new Vector3(x, G(x, -8) + .01f, -8), new Vector3(x, G(x, 8) + .01f, 8), .06f, KC.KlotsSin); // külgjooned
                foreach (var z in new[] { -8f, 8f }) Lohesaar.Beam(kb, new Vector3(-4, G(-4, z) + .01f, z), new Vector3(4, G(4, z) + .01f, z), .06f, KC.KlotsSin);
                float gy = G(0, 0);
                foreach (var x in new[] { -5f, 5f }) kb.Cyl(new Vector3(x, gy - .2f, 0), .065f, 2.75f, 6, KC.Metall, KC.Metall);
                if (h != 0)
                {
                    meriVorke++; float y0 = gy + 1.47f, y1 = gy + 2.43f; kb.Box(new Vector3(-4.75f, y1 - .07f, -.02f), new Vector3(4.75f, y1, .02f), KC.Vaht, KC.Vaht, false); kb.Box(new Vector3(-4.75f, y0, -.015f), new Vector3(4.75f, y0 + .05f, .015f), KC.Vaht, KC.Vaht, false);
                    for (float y = y0 + .12f; y < y1 - .08f; y += .12f) Lohesaar.Beam(kb, new Vector3(-4.75f, y, 0), new Vector3(4.75f, y, 0), .012f, KC.Must);
                    for (float x = -4.75f; x <= 4.76f; x += .2f) Lohesaar.Beam(kb, new Vector3(x, y0, 0), new Vector3(x, y1, 0), .012f, KC.Must);
                    foreach (var x in new[] { -4.05f, 4.05f }) Lohesaar.Beam(kb, new Vector3(x, y1, 0), new Vector3(x, y1 + .8f, 0), .02f, KC.KlotsPun); // antennid
                }
                kb.M = m0; foreach (var x in new[] { -5f, 5f }) { var q = c + v * x; S.Takistus(q.x, q.z, .35f, 2); }
            }
            Torn(kb, new Vector2(-560, -849)); Torn(kb, new Vector2(-494, -905));
            int ki = 0; foreach (var q in new[] { new Vector2(-596, -842), new Vector2(-592, -840.5f), new Vector2(-541, -834), new Vector2(-486, -880) }) Kabiin(kb, q, ki++);
            foreach (var q in new[] { new Vector2(-600, -833), new Vector2(-585, -826), new Vector2(-568, -806), new Vector2(-545, -790), new Vector2(-482, -862), new Vector2(-470, -890), new Vector2(-660, -880) }) Pink(kb, q);
            if (h == 2)
            {
                for (int i = 0; i < 9; i++) { var q = i < 5 ? new Vector2(-585 + i * 13, -846 + (i % 2) * 2.5f) : new Vector2(-497 + (i % 2) * 3, -888 - (i - 5) * 12); Vari(kb, q, i); }
                var poi = new[] { new Vector2(-640, -878), new Vector2(-560, -876), new Vector2(-522, -874), new Vector2(-516, -900), new Vector2(-512, -960) }; float acc = 0; int pn = 0;
                for (int i = 0; i + 1 < poi.Length; i++) { var a = poi[i]; var b = poi[i + 1]; float L = (b - a).magnitude; for (float s = 0; s < L; s += 2.6f) { var q = Vector2.Lerp(a, b, s / L); acc++; var p = new Vector3(q.x, 0, q.y); if (!S.OnVesi(p) || Kures.H(q.x, q.y) > -.25f) continue; kb.Ball(new Vector3(q.x, .02f, q.y), new Vector3(.22f, .2f, .22f), 6, (pn++ % 2 == 0) ? KC.KlotsPun : KC.Vaht); } }
            }
            meriKohad.Add(On(new Vector3(RAND_C.x, 0, RAND_C.y)));
        }
        Vector3 VeeSuund(Vector3 p)
        {
            for (float r = 4; r < 60; r += 3) for (int a = 0; a < 24; a++) { var d = new Vector3(Mathf.Cos(a * .2618f), 0, Mathf.Sin(a * .2618f)); var q = p + d * r; if (S.OnVesi(q)) return d; }
            return Vector3.back;
        }
        /// vetelpäästetorn: neli jalga, platvorm, punane putka valge ristiga, redel, lipp
        void Torn(KB kb, Vector2 q)
        {
            var p = On(S.Vaba(q, 1.8f)); var f = VeeSuund(p); var m0 = kb.M; kb.M = Raam(p, f);
            foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -1f, 1f }) Lohesaar.Beam(kb, new Vector3(x * 1.25f, -.3f, z * 1.25f), new Vector3(x * .9f, 2.6f, z * .9f), .14f, KC.Vaht);
            kb.Box(new Vector3(-1.2f, 2.5f, -1.2f), new Vector3(1.2f, 2.7f, 1.2f), KC.Puit, KC.Vaht, false, true); kb.Box(new Vector3(-.85f, 2.7f, -.85f), new Vector3(.85f, 4.3f, .5f), KC.KlotsPun, KC.KlotsPun, false);
            kb.Box(new Vector3(-.7f, 3.35f, .5f), new Vector3(.7f, 4.0f, .52f), KC.Must, KC.Must, false); // aken mere poole
            kb.Box(new Vector3(-.25f, 3.5f, -.87f), new Vector3(.25f, 3.65f, -.85f), KC.Vaht, KC.Vaht, false); kb.Box(new Vector3(-.075f, 3.3f, -.87f), new Vector3(.075f, 3.85f, -.85f), KC.Vaht, KC.Vaht, false); // rist
            kb.Box(new Vector3(-1.05f, 4.3f, -1.05f), new Vector3(1.05f, 4.45f, .9f), KC.Vaht, KC.Vaht, false, true);
            foreach (var x in new[] { -1.15f, 1.15f }) Lohesaar.Beam(kb, new Vector3(x, 2.7f, 1.15f), new Vector3(x, 3.6f, 1.15f), .05f, KC.Vaht); Lohesaar.Beam(kb, new Vector3(-1.15f, 3.6f, 1.15f), new Vector3(1.15f, 3.6f, 1.15f), .05f, KC.Vaht); // reeling
            foreach (var x in new[] { -.4f, .4f }) Lohesaar.Beam(kb, new Vector3(x, -.2f, -2.6f), new Vector3(x, 2.6f, -1.2f), .07f, KC.PuitTume); for (int i = 1; i < 7; i++) { float t = i / 7f; Lohesaar.Beam(kb, new Vector3(-.4f, -.2f + 2.8f * t, -2.6f + 1.4f * t), new Vector3(.4f, -.2f + 2.8f * t, -2.6f + 1.4f * t), .05f, KC.PuitTume); } // redel
            kb.Cyl(new Vector3(.95f, 4.45f, -.9f), .035f, 2.2f, 4, KC.Metall, KC.Metall); kb.Box(new Vector3(.98f, 6.1f, -.92f), new Vector3(1.9f, 6.6f, -.9f), KC.KlotsPun, KC.KlotsPun, false, true);
            kb.M = m0; S.Takistus(p.x, p.z, 1.9f, 2); meriKohad.Add(p);
        }
        void Kabiin(KB kb, Vector2 q, int i)
        {
            var p = On(S.Vaba(q, 1.2f)); var f = VeeSuund(p); var m0 = kb.M; kb.M = Raam(p, f); var kc = new[] { KC.KlotsSin, KC.KlotsKol, KC.KlotsPun, KC.KlotsRoh }[i % 4];
            kb.Box(new Vector3(-.65f, -.2f, -.65f), new Vector3(.65f, 2.1f, .65f), KC.Vaht, kc, false); kb.Box(new Vector3(-.75f, 2.1f, -.75f), new Vector3(.75f, 2.22f, .75f), KC.Vaht, KC.Vaht, false, true);
            kb.Box(new Vector3(-.45f, .25f, .65f), new Vector3(.45f, 1.85f, .67f), KC.Vaht, KC.Vaht, false); kb.M = m0; S.Takistus(p.x, p.z, 1.0f, 2);
        }
        void Pink(KB kb, Vector2 q)
        {
            var p = On(S.Vaba(q, .9f)); var f = VeeSuund(p); var m0 = kb.M; kb.M = Raam(p, f);
            kb.Box(new Vector3(-.9f, .42f, -.22f), new Vector3(.9f, .48f, .22f), KC.Puit, KC.PuitTume, false, true); kb.Box(new Vector3(-.9f, .55f, -.3f), new Vector3(.9f, .9f, -.25f), KC.Puit, KC.PuitTume, false, true);
            foreach (var x in new[] { -.75f, .75f }) kb.Box(new Vector3(x - .04f, -.1f, -.25f), new Vector3(x + .04f, .45f, .2f), KC.Metall, KC.Metall, false);
            kb.Cyl(new Vector3(1.4f, -.1f, 0), .22f, .85f, 8, KC.KlotsRoh, KC.Must); // prügikast
            kb.M = m0; S.Takistus(p.x, p.z, .8f, 2);
        }
        /// päikesevari (triibuline) ja kaks lamamistooli
        void Vari(KB kb, Vector2 q, int i)
        {
            var p = On(S.Vaba(q, 1.4f)); if (S.OnVesi(p)) return; var f = VeeSuund(p); var m0 = kb.M; kb.M = Raam(p, f);
            kb.Cyl(new Vector3(0, -.2f, 0), .04f, 2.4f, 5, KC.Vaht, KC.Vaht); KuresLugu.Koonus(kb, new Vector3(0, 1.95f, 0), 1.25f, .42f, 10, i % 3 == 0 ? KC.Triip : i % 3 == 1 ? KC.KlotsSin : KC.KlotsKol);
            foreach (var x in new[] { -.7f, .7f }) { kb.Box(new Vector3(x - .3f, .2f, -.9f), new Vector3(x + .3f, .3f, .6f), KC.Vaht, KC.Vaht, false, true); Lohesaar.Beam(kb, new Vector3(x - .28f, .3f, -.9f), new Vector3(x - .28f, .75f, -1.25f), .03f, KC.Vaht); Lohesaar.Beam(kb, new Vector3(x + .28f, .3f, -.9f), new Vector3(x + .28f, .75f, -1.25f), .03f, KC.Vaht); Q2(kb, new Vector3(x - .3f, .3f, -.9f), new Vector3(x + .3f, .3f, -.9f), new Vector3(x + .3f, .75f, -1.25f), new Vector3(x - .3f, .75f, -1.25f), i % 2 == 0 ? KC.KlotsSin : KC.Vaht); }
            kb.M = m0; S.Takistus(p.x, p.z, .4f, 2);
        }

        /// luiged ja pardid: ujuvad oma ringil (ring kontrollitud: kõik vesi, mitte kai ega paat)
        void Linnud(System.Random rnd)
        {
            var juur = new GameObject("meri_linnud"); juur.transform.SetParent(meriGo.transform, false); meriTykid.Add(juur); meriB.Add(new Bounds(new Vector3(-720, 0, -930), new Vector3(360, 40, 260)));
            var alad = new[] { new Vector3(-830, 0, -935), new Vector3(-800, 0, -880), new Vector3(-845, 0, -955), new Vector3(-600, 0, -930), new Vector3(-560, 0, -960), new Vector3(-620, 0, -1000) };
            for (int i = 0; i < alad.Length; i++)
            {
                bool luik = i % 2 == 0; int n = luik ? 2 : 4;
                for (int j = 0; j < n; j++)
                {
                    var c = alad[i] + new Vector3((float)rnd.NextDouble() * 10 - 5, 0, (float)rnd.NextDouble() * 10 - 5); float R = luik ? 9 : 5;
                    while (R > 1.5f && !RingVees(c, R)) R *= .75f; if (R <= 1.5f) continue;
                    var kb = new KB { Solid = false };
                    if (luik) { kb.Ball(new Vector3(0, .22f, 0), new Vector3(.42f, .3f, .72f), 8, KC.Vaht); kb.Ball(new Vector3(0, .38f, -.45f), new Vector3(.25f, .2f, .3f), 6, KC.Vaht); Lohesaar.Beam(kb, new Vector3(0, .35f, .45f), new Vector3(0, .95f, .55f), .13f, KC.Vaht); Lohesaar.Beam(kb, new Vector3(0, .95f, .55f), new Vector3(0, 1.08f, .68f), .11f, KC.Vaht); kb.Ball(new Vector3(0, 1.08f, .7f), new Vector3(.09f, .09f, .14f), 6, KC.Vaht); Lohesaar.Beam(kb, new Vector3(0, 1.06f, .8f), new Vector3(0, 1.02f, .95f), .06f, KC.KlotsPun); kb.Ball(new Vector3(0, 1.1f, .82f), Vector3.one * .04f, 4, KC.Must); }
                    else { bool isane = j % 2 == 0; kb.Ball(new Vector3(0, .12f, 0), new Vector3(.17f, .12f, .27f), 6, isane ? KC.Vaht : KC.PuitTume); kb.Ball(new Vector3(0, .16f, -.24f), new Vector3(.1f, .08f, .1f), 5, KC.Must); kb.Ball(new Vector3(0, .3f, .2f), new Vector3(.09f, .09f, .1f), 6, isane ? KC.KlotsRoh : KC.PuitTume); Lohesaar.Beam(kb, new Vector3(0, .29f, .28f), new Vector3(0, .27f, .37f), .05f, KC.KlotsKol); }
                    var g = kb.Go(luik ? "luik" : "part", juur.transform); g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    var u = new Ujuja { T = g.transform, C = c, R = R, A = (float)rnd.NextDouble() * 6.28f, Kiirus = (luik ? .35f : .55f) * (rnd.NextDouble() < .5 ? -1 : 1), Faas = (float)rnd.NextDouble() * 6 }; ujujad.Add(u); UjujaKoht(u, 0);
                }
            }
        }
        bool RingVees(Vector3 c, float R)
        {
            for (int k = 0; k < 16; k++) { float a = k * Mathf.PI / 8; var q = c + new Vector3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R * .6f); if (!S.OnVesi(q) || S.Walk(q) || Kures.H(q.x, q.z) > -.15f || paadiKohad.Any(b => (b - q).sqrMagnitude < 25)) return false; }
            return true;
        }
        void UjujaKoht(Ujuja u, float dt)
        {
            u.A += dt * u.Kiirus / u.R; float ca = Mathf.Cos(u.A), sa = Mathf.Sin(u.A); var p = u.C + new Vector3(ca * u.R, .02f * Mathf.Sin(Time.time * 1.7f + u.Faas), sa * u.R * .6f); var t = new Vector3(-sa * u.R, 0, ca * u.R * .6f) * Mathf.Sign(u.Kiirus);
            u.T.position = p; u.T.rotation = Quaternion.LookRotation(t.normalized) * Quaternion.Euler(Mathf.Sin(Time.time * 1.3f + u.Faas) * 2.5f, 0, 0);
        }

        void MeriKaader(Vector3 kp)
        {
            if (meriGo == null) return; float dt = Mathf.Min(Time.deltaTime, .05f);
            if (Time.time > meriT) { meriT = Time.time + .5f; var cp = CamRig.I != null && CamRig.I.Cam != null ? CamRig.I.Cam.transform.position : kp; for (int i = 0; i < meriTykid.Count; i++) { var g = meriTykid[i]; if (g == null) continue; bool on = meriB[i].SqrDistance(cp) < 280 * 280; if (g.activeSelf != on) g.SetActive(on); } } // kaamera järgi (roboti vaated)
            if (ujujad.Count > 0 && ujujad[0].T.parent.gameObject.activeSelf) foreach (var u in ujujad) UjujaKoht(u, dt);
            if (Env.I == null) return; float n = Env.I.NightK;
            foreach (var m in meriTuled) if (m != null) m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * (.1f + n * 1.5f));
            bool vilk = (Time.time % 3f) < .7f; foreach (var m in meriVilkur) if (m != null) m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * (vilk ? .4f + n * 2.6f : .05f));
        }

        /// robot: suvine sadam ülevalt, Klotsu kõnnib kai otsa, paadid, muul ja tuled, rand, linnud, öö, talv (paadid kaldal)
        IEnumerator MeriRobotKaik()
        {
            yield return new WaitForSeconds(7); hud.Sub(""); K.Teleport(On(S.Vaba(new Vector2(-862, -812), 1f)), 120); meriHooaeg = -9; HooaegVali(2); yield return new WaitForSeconds(3f); // Klotsu sadamasse (linna LOD tema järgi)
            if (meriPaate < 25) Vigu.Add("sadamas paate vähe: " + meriPaate); if (meriVorke < 4) Vigu.Add("võrkpallivõrke " + meriVorke); if (ujujad.Count < 8) Vigu.Add("luiki ja parte vähe: " + ujujad.Count);
            for (int i = 0; i < KAI_A.Length; i++)
            {
                var m = Vector2.Lerp(KAI_A[i], KAI_B[i], .6f); var mp = new Vector3(m.x, 0, m.y); var e = Vector2.Lerp(KAI_A[i], KAI_B[i], .97f);
                Debug.Log("[K] meri kai " + i + ": maa " + Kures.H(m.x, m.y).ToString("0.00") + " → " + S.Ground(mp).ToString("0.00") + ", otsas maa " + Kures.H(e.x, e.y).ToString("0.00"));
                if (!S.Walk(mp) || Mathf.Abs(S.Ground(mp) - 1.25f) > .05f) Vigu.Add("kai " + i + " ei kanna"); if (i < 3 && !S.OnVesi(new Vector3(e.x, 0, e.y))) Vigu.Add("kai " + i + " otsas pole vett");
            }
            foreach (var t in new[] { TULI_PUN, TULI_ROH }) if (!S.Walk(new Vector3(t.x, 0, t.y))) Vigu.Add("muuli otsa ei saa " + t);
            var sc = new Vector3(SADAM_C.x, 0, SADAM_C.y); Vaade(sc + new Vector3(-75, 32, -95), sc + new Vector3(8, 0, 10), 58); yield return new WaitForSeconds(1.5f); yield return Pilt("meri_sadam_suvi");
            Tagasi(); var ka = KAI_A[1]; var kd = (KAI_B[1] - KAI_A[1]).normalized; var alg = On(S.Vaba(ka - kd * 6, 1f)); K.Teleport(alg, U.Yaw(new Vector3(kd.x, 0, kd.y))); yield return new WaitForSeconds(.5f);
            var ots = new Vector3(KAI_B[1].x - kd.x * 3, 0, KAI_B[1].y - kd.y * 3); float t0 = Time.time; yield return Mine(ots, 2f, null, null); Debug.Log("[K] meri: kai otsa " + (Time.time - t0).ToString("0") + " s, Klotsu y " + K.transform.position.y.ToString("0.00"));
            if (K.transform.position.y < 1.1f) Vigu.Add("Klotsu kai otsas liiga madalal " + K.transform.position.y.ToString("0.00"));
            var kp = K.transform.position; var kdv = new Vector3(kd.x, 0, kd.y); Vaade(kp - kdv * 9 + Vector3.Cross(Vector3.up, kdv) * 3 + Vector3.up * 3.2f, kp + kdv * 4 + Vector3.up * 1, 58); yield return new WaitForSeconds(1); yield return Pilt("meri_kai_otsas");
            Vaade(kp + Vector3.Cross(Vector3.up, kdv) * 12 + Vector3.up * 2.2f - kdv * 6, kp - kdv * 16 + Vector3.up * 1.5f, 55); yield return new WaitForSeconds(1); yield return Pilt("meri_paadid");
            var tr = new Vector3(TULI_ROH.x, 1.25f, TULI_ROH.y); var tp = new Vector3(TULI_PUN.x, 1.25f, TULI_PUN.y); Vaade((tr + tp) * .5f + new Vector3(30, 9, 4), (tr + tp) * .5f + Vector3.up * 2, 55); yield return new WaitForSeconds(1); yield return Pilt("meri_muul");
            K.Teleport(On(S.Vaba(new Vector2(-575, -830), 1f)), 180); yield return new WaitForSeconds(2.5f); var rc = On(new Vector3(RAND_C.x, 0, RAND_C.y)); Vaade(rc + new Vector3(-40, 22, -70), rc + new Vector3(15, 0, 30), 60); yield return new WaitForSeconds(1.5f); yield return Pilt("meri_rand");
            var vp = (VORKPALL[1][0] + VORKPALL[1][2]) * .5f; var vq = On(new Vector3(vp.x, 0, vp.y)); Vaade(vq + new Vector3(-16, 5, -12), vq + Vector3.up * 1.2f, 55); yield return new WaitForSeconds(1); yield return Pilt("meri_vorkpall");
            var to = meriKohad.Count > 0 ? meriKohad.OrderBy(q => (q - On(new Vector3(-560, 0, -849))).sqrMagnitude).First() : rc; var vf = VeeSuund(to); Vaade(to + vf * 12 + Vector3.Cross(Vector3.up, vf) * 6 + Vector3.up * 3, to + Vector3.up * 2.5f, 55); yield return new WaitForSeconds(1); yield return Pilt("meri_torn");
            if (ujujad.Count > 0) { var u = ujujad[0]; var up = u.T.position; Vaade(up + new Vector3(4, 2.2f, 4), up + Vector3.up * .5f, 50); yield return new WaitForSeconds(.5f); up = u.T.position; Vaade(up + new Vector3(4, 2.2f, 4), up + Vector3.up * .5f, 50); yield return new WaitForSeconds(.3f); yield return Pilt("meri_luiged"); }
            K.Teleport(On(S.Vaba(new Vector2(-862, -812), 1f)), 120); aegRobotFaas = 4; yield return new WaitForSeconds(4); Vaade(sc + new Vector3(-75, 32, -95), sc + new Vector3(8, 0, 10), 58); yield return new WaitForSeconds(1.2f); yield return Pilt("meri_sadam_oo");
            aegRobotFaas = 1; HooaegVali(0); yield return new WaitForSeconds(4); if (meriAlusel < 10) Vigu.Add("talvel paate kaldal vähe: " + meriAlusel); if (meriPaate > 0) Vigu.Add("talvel paadid vees");
            Vaade(sc + new Vector3(-75, 32, -95), sc + new Vector3(8, 0, 10), 58); yield return new WaitForSeconds(1.2f); yield return Pilt("meri_sadam_talv");
            if (paadiKohad.Count > 0) { var b = paadiKohad.Aggregate(Vector3.zero, (x, y) => x + y) / paadiKohad.Count; b = On(b); var bw = U.Flat(new Vector3(SADAM_C.x, 0, SADAM_C.y) - b).normalized; Vaade(b + bw * 26 + Vector3.up * 11, b + Vector3.up * 1.5f, 55); yield return new WaitForSeconds(1); yield return Pilt("meri_talvepaadid"); }
            Tagasi(); aegRobotFaas = -1; HooaegVali(Hooaeg(Kuu()));
        }
    }
}
