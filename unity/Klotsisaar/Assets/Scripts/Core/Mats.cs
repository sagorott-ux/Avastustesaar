// Materjalid: mallid tehakse ehituse ajal (Editor/KBuild.cs → Resources/K), siin kloonitakse
using UnityEngine;

namespace Klotsi
{
    public static class Mats
    {
        static Material Tpl(string n)
        {
            var m = Resources.Load<Material>("K/" + n);
            if (m == null)
            {
                Debug.LogWarning("[K] mall puudub: " + n);
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(sh);
            }
            return m;
        }
        public static Material Lit(Texture tex, Color col, float smooth = .15f)
        {
            var m = new Material(Tpl("Lit"));
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth);
            return m;
        }
        public static Material Lit(Color col, float smooth = .15f) { return Lit(Texture2D.whiteTexture, col, smooth); }
        /// 28.11: tekstuur + pinnareljeef (normal map, lineaarne RGBA); malli puudumisel tavaline Lit
        public static Material LitNorm(Texture tex, Texture nrm, Color col, float smooth, float bump = 1f)
        {
            var tpl = Resources.Load<Material>("K/LitNorm"); if (tpl == null || nrm == null) return Lit(tex, col, smooth);
            var m = new Material(tpl); if (tex != null) m.SetTexture("_BaseMap", tex); m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP");
            m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth); return m;
        }
        public static Material Emit(Texture tex, Color col, Color emit)
        {
            var m = new Material(Tpl("LitEmit"));
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTexture("_EmissionMap", tex); }
            m.SetColor("_BaseColor", col); m.SetColor("_EmissionColor", emit); m.SetFloat("_Smoothness", .2f);
            return m;
        }
        public static Material Cutout(Texture tex, Color col)
        {
            var m = new Material(Tpl("Cutout"));
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", col); m.SetFloat("_Cutoff", .45f);
            return m;
        }
        public static Material Water(Color col)
        {
            var m = new Material(Tpl("Water"));
            m.SetColor("_BaseColor", col); m.SetTexture("_BumpMap", Misc.WaterNormal()); m.SetFloat("_BumpScale", .55f); m.SetFloat("_Smoothness", .93f);
            return m;
        }
        /// ilu 31: vesi kaldavärviga (põhitekstuur üle saare) + liikuv detailinormaal; null, kui mall puudub (vana ehitus)
        public static Material Water2()
        {
            var t = Resources.Load<Material>("K/Water2"); if (t == null || !t.HasProperty("_Surface") || t.GetFloat("_Surface") < .5f) return null;
            var m = new Material(t); m.SetTexture("_DetailNormalMap", Misc.WaterNormal2()); m.SetFloat("_DetailNormalMapScale", .36f); m.SetFloat("_Smoothness", .8f); m.SetFloat("_Metallic", 0); m.SetColor("_BaseColor", Color.white); return m;
        }
        public static Material Glass(Color col)
        {
            var m = new Material(Tpl("Water"));
            m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", .95f); m.SetTexture("_BumpMap", null);
            return m;
        }
        public static Material ParticleAdd(Color col)
        {
            var m = new Material(Tpl("PartAdd")); m.SetTexture("_BaseMap", Misc.SoftDot()); m.SetColor("_BaseColor", col); return m;
        }
        public static Material ParticleAlpha(Color col)
        {
            var m = new Material(Tpl("PartAlpha")); m.SetTexture("_BaseMap", Misc.SoftDot()); m.SetColor("_BaseColor", col); return m;
        }
        public static Material Sky() { return new Material(Tpl("Sky")); }
        /// maapind: põhitekstuur + rohu tera detailina (_DETAIL_MULX2 + _NORMALMAP variant mallist)
        public static Material Ground() { var m = new Material(Tpl("Ground")); m.EnableKeyword("_DETAIL_MULX2"); m.EnableKeyword("_NORMALMAP"); return m; }
        static Material atlas, atlasEmit, tuft;
        public static Material Atlas { get { if (atlas == null) atlas = Lit(Klotsi.Atlas.Tex, Color.white, .08f); return atlas; } }
        public static Material AtlasEmit { get { if (atlasEmit == null) atlasEmit = Emit(Klotsi.Atlas.Tex, Color.white, Color.black); return atlasEmit; } }
        public static Material Tuft { get { if (tuft == null) tuft = Cutout(Misc.Tuft(), Color.white); return tuft; } }
    }
}
