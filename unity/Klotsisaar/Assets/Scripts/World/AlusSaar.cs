// O-259 etapp 1: tühi alus-saar mõõtmiseks – tasane plats (muru + kiviplats), 4 maja, 10 puud, Klotsu.
// Kõik ühe materjali osad on üks võrk (kokku ~7 joonistuskutset + Klotsu + taevas/vesi). Majad ja puud ei heida reaalajas varju:
// all on pehme „küpsetatud“ varjulaik; reaalajas vari ainult Klotsul (≤ 30 m). -kluba alusvarjud = kõik heidavad varju (võrdlus).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klotsi
{
    public class AlusSaar
    {
        public const float HALF = 40, PLAZA = 12;
        public Vector3 Spawn = new Vector3(0, 0, -6);
        public readonly List<Vector3> Loop = new List<Vector3>();
        readonly List<Rect> block = new List<Rect>(); readonly List<Vector3> trunks = new List<Vector3>();
        public int Tris;

        public float Ground(Vector3 p) { return 0; }
        public bool Walk(Vector3 p)
        {
            if (Mathf.Abs(p.x) > HALF - .6f || Mathf.Abs(p.z) > HALF - .6f) return false;
            var q = new Vector2(p.x, p.z); foreach (var r in block) if (r.Contains(q)) return false;
            foreach (var t in trunks) if ((new Vector2(t.x, t.z) - q).sqrMagnitude < .55f * .55f) return false;
            return true;
        }

        public static AlusSaar Build(Transform parent)
        {
            var a = new AlusSaar(); a.Make(parent); return a;
        }
        void Make(Transform parent)
        {
            bool shadowAll = Env.On("alusvarjud"); var full = new Rect(0, 0, 1, 1);
            // maapind: muru ümber, kiviplats keskel (pealmine pind + küljed alla 3 m)
            var gm = new MeshB(2);
            gm.Box(new Vector3(0, -1.5f, 0), new Vector3(HALF * 2, 3, HALF * 2), Quaternion.identity, full, 0);
            gm.Box(new Vector3(0, .01f, 0), new Vector3(PLAZA * 2, .02f, PLAZA * 2), Quaternion.identity, full, 1);
            var g = gm.Go("alus_maa", parent, Mats.Lit(new Color(.42f, .66f, .3f), .05f), Mats.Lit(new Color(.72f, .7f, .66f), .1f)); Shadow(g, false, true);
            // 4 maja platsi nurkade taga: sein, katus (viil), uks + 2 akent
            var wm = new MeshB(); var rm = new MeshB(); var dm = new MeshB(); var bl = new MeshB();
            var houses = new[] { new Vector3(-20, 0, -20), new Vector3(20, 0, -20), new Vector3(-20, 0, 20), new Vector3(20, 0, 20) };
            for (int i = 0; i < houses.Length; i++)
            {
                var c = houses[i]; float w = 6, d = 5, h = i % 2 == 0 ? 4.5f : 6f; var face = c.z < 0 ? 1f : -1f; // uks platsi poole
                wm.Box(c + new Vector3(0, h / 2, 0), new Vector3(w, h, d), Quaternion.identity, full);
                Roof(rm, c + new Vector3(0, h, 0), w + .6f, d + .6f, 2.4f);
                var fz = c.z + face * (d / 2 + .02f);
                dm.Box(new Vector3(c.x, 1.05f, fz), new Vector3(1.1f, 2.1f, .06f), Quaternion.identity, full);
                dm.Box(new Vector3(c.x - 1.8f, h * .55f, fz), new Vector3(.9f, .9f, .06f), Quaternion.identity, full);
                dm.Box(new Vector3(c.x + 1.8f, h * .55f, fz), new Vector3(.9f, .9f, .06f), Quaternion.identity, full);
                block.Add(new Rect(c.x - w / 2 - .3f, c.z - d / 2 - .3f, w + .6f, d + .6f));
                Blob(bl, c, w * .75f + 1.2f, d * .75f + 1.2f);
            }
            Shadow(wm.Go("alus_majad", parent, Mats.Lit(new Color(.93f, .86f, .72f), .1f)), shadowAll, true);
            Shadow(rm.Go("alus_katused", parent, Mats.Lit(new Color(.75f, .3f, .22f), .15f)), shadowAll, true);
            Shadow(dm.Go("alus_uksed", parent, Mats.Lit(new Color(.35f, .24f, .16f), .2f)), false, true);
            // 10 puud ringis platsi ümber
            var tm = new MeshB(); var lm = new MeshB();
            for (int i = 0; i < 10; i++)
            {
                float an = (i + .5f) * Mathf.PI * 2 / 10, r = i % 2 == 0 ? 27 : 31; var p = new Vector3(Mathf.Cos(an) * r, 0, Mathf.Sin(an) * r); float s = .85f + U.Hash(i, 3, 17) * .4f;
                tm.Cyl(p + new Vector3(0, 1.3f * s, 0), .28f * s, 2.6f * s, 8, Quaternion.identity, full, 0, false);
                lm.Sphere(p + new Vector3(0, 3.6f * s, 0), new Vector3(1.9f, 1.7f, 1.9f) * s, 10, Quaternion.identity, full);
                trunks.Add(p); Blob(bl, p, 4f * s, 4f * s);
            }
            Shadow(tm.Go("alus_tyved", parent, Mats.Lit(new Color(.45f, .3f, .18f), .1f)), shadowAll, true);
            Shadow(lm.Go("alus_lehed", parent, Mats.Lit(new Color(.3f, .6f, .25f), .1f)), shadowAll, true);
            if (!shadowAll)
            {
                var bm = Mats.ParticleAlpha(new Color(0, 0, 0, .42f)); bm.SetTexture("_BaseMap", BlobTex()); var bg = bl.Go("alus_varjulaigud", parent, bm); Shadow(bg, false, false);
            }
            foreach (Transform ch in parent) { var mf = ch.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) Tris += (int)mf.sharedMesh.GetIndexCount(s) / 3; }
            // Klotsu ring: ümber platsi (majade ja puude vahel)
            for (int i = 0; i < 16; i++) { float an = i * Mathf.PI * 2 / 16; Loop.Add(new Vector3(Mathf.Cos(an) * 15, 0, Mathf.Sin(an) * 15)); }
            Debug.Log("[K] alus-saar: " + Tris + " kolmnurka (ilma Klotsu, taeva, veeta), varjud " + (shadowAll ? "kõigil" : "ainult Klotsul + varjulaigud"));
        }
        static void Shadow(GameObject g, bool cast, bool recv)
        {
            var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = recv; g.isStatic = true;
        }
        /// viilkatus: kaks kaldpinda + otsakolmnurgad
        static void Roof(MeshB m, Vector3 b, float w, float d, float h)
        {
            var full = new Rect(0, 0, 1, 1); Vector3 l0 = b + new Vector3(-w / 2, 0, -d / 2), l1 = b + new Vector3(-w / 2, 0, d / 2), r0 = b + new Vector3(w / 2, 0, -d / 2), r1 = b + new Vector3(w / 2, 0, d / 2), t0 = b + new Vector3(0, h, -d / 2), t1 = b + new Vector3(0, h, d / 2);
            m.Quad(l0, l1, t1, t0, Vector3.Cross(l1 - l0, t0 - l0).normalized, full, 0, true);
            m.Quad(r1, r0, t0, t1, Vector3.Cross(r0 - r1, t1 - r1).normalized, full, 0, true);
            m.Quad(l0, t0, r0, r0, Vector3.back, full, 0, true);
            m.Quad(r1, t1, l1, l1, Vector3.forward, full, 0, true);
        }
        static void Blob(MeshB m, Vector3 c, float w, float d)
        {
            float y = .03f; m.Quad(c + new Vector3(-w / 2, y, -d / 2), c + new Vector3(-w / 2, y, d / 2), c + new Vector3(w / 2, y, d / 2), c + new Vector3(w / 2, y, -d / 2), Vector3.up, new Rect(0, 0, 1, 1));
        }
        static Texture2D blobT;
        static Texture2D BlobTex()
        {
            if (blobT != null) return blobT; const int S = 64; var c = new Cv(S, S, new Color(1, 1, 1, 0));
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float dx = (x + .5f) / S * 2 - 1, dy = (y + .5f) / S * 2 - 1; float r = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * .55f + Mathf.Sqrt(dx * dx + dy * dy) * .45f; c.Set(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - Mathf.SmoothStep(.35f, 1f, r)))); }
            blobT = c.Tex(false, true); return blobT;
        }
    }
}
