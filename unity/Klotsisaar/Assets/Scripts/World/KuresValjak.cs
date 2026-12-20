// O-321: Raekoja platsi ja Tallinna tn detailid Mapillary fotode järgi (kohvikute päikesevarjud, lillekorvid latern postidel, suunaviit)
using UnityEngine;

namespace Klotsi
{
    public partial class Kures
    {
        /// 0 talv, 1 kevad, 2 suvi, 3 sügis; -kluba suvi = suvine vaade võrdluspiltideks
        static int AastaAeg { get { return Env.On("suvi") ? 2 : KuresLugu.Hooaeg(System.DateTime.Today.Month); } }
        static bool Kohvikuhooaeg { get { return AastaAeg == 1 || AastaAeg == 2; } }

        void Paikesevari(MB mb, Vector3 c, float an)
        {
            var u = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)); var w = new Vector3(-u.z, 0, u.x); float g = c.y;
            Color32 riie = Lin(new Color32(238, 232, 216, 255)), vari = Lin(new Color32(196, 188, 170, 255)), punutis = Lin(new Color32(92, 72, 54, 255)), jalg = new Color32(52, 56, 58, 255);
            mb.Cyl(c, .045f, 2.55f, 5, KC.Krohv6, jalg);
            var tipp = c + Vector3.up * 2.85f; const float R = 1.45f;
            var n = new[] { c + (-u - w) * R, c + (u - w) * R, c + (u + w) * R, c + (-u + w) * R };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = n[i] + Vector3.up * 2.3f, b = n[(i + 1) % 4] + Vector3.up * 2.3f, valja = ((a + b) * .5f - c - Vector3.up * 2.3f).normalized;
                var nr = (valja * .55f + Vector3.up * R).normalized;
                mb.Tri(a, b, tipp, nr, KC.Krohv6, riie); mb.Tri(a, b, tipp, -nr, KC.Krohv6, vari);
                var al = Vector3.down * .2f; mb.Quad(a + al, b + al, b, a, valja, KC.Krohv6, riie); mb.Quad(b + al, a + al, a, b, -valja, KC.Krohv6, vari);
            }
            mb.Cyl(c, .035f, .72f, 5, KC.Krohv6, jalg); mb.OBox(c, u, .36f, .36f, g + .72f, g + .75f, KC.Krohv6, riie);
            foreach (var d in new[] { u, -u, w, -w })
            {   // neli punutud tooli laua ümber
                var t = c + d * .78f;
                mb.OBox(t, d, .2f, .2f, g, g + .42f, KC.Krohv6, punutis); mb.OBox(t, d, .24f, .24f, g + .42f, g + .47f, KC.Krohv6, punutis);
                mb.OBox(t + d * .21f, d, .04f, .24f, g + .47f, g + .9f, KC.Krohv6, punutis);
            }
        }

        void Lillekorv(MB mb, Vector3 p)
        {
            mb.Ball(p, new Vector3(.34f, .2f, .34f), 7, KC.Krohv6, Lin(new Color32(86, 62, 44, 255)));
            mb.Lump(p + Vector3.up * .16f, new Vector3(.46f, .26f, .46f), 7, KC.LehtTume, new Color32(190, 226, 170, 255), 11);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.4f, r = .2f + .26f * ((i * 7 % 10) / 10f), y = .12f + .3f * (1 - r * 1.9f);
                mb.Ball(p + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(.09f, .08f, .09f), 5, KC.Krohv6, Lin(i % 3 == 0 ? new Color32(236, 130, 190, 255) : new Color32(208, 56, 140, 255)));
            }
        }

        /// O-346: purskkaevu veejoad soojal ajal (kevad, suvi); talvel ovaal jääb kuivaks
        void PurskkaevuVesi(MB mb, Vector3 c)
        {
            var vesi = Lin(new Color32(176, 216, 236, 255));
            mb.Cyl(c + Vector3.up * .16f, .05f, 1.9f, 6, KC.Krohv6, vesi);
            mb.Ball(c + Vector3.up * 2.1f, new Vector3(.22f, .16f, .22f), 6, KC.Krohv6, vesi);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mb.Ball(c + u * .55f + Vector3.up * 1.7f, new Vector3(.09f, .09f, .09f), 5, KC.Krohv6, vesi);
                mb.Ball(c + u * 1.05f + Vector3.up * 1.2f, new Vector3(.09f, .09f, .09f), 5, KC.Krohv6, vesi);
                mb.Ball(c + u * 1.5f + Vector3.up * .55f, new Vector3(.08f, .08f, .08f), 5, KC.Krohv6, vesi);
            }
        }

        void Suunaviit(MB mb, Vector3 c, float an)
        {
            var must = new Color32(52, 56, 58, 255); mb.Cyl(c, .06f, 3.25f, 6, KC.Krohv6, must);
            for (int i = 0; i < 3; i++)
            {
                float a = an + i * 1.75f, y = c.y + 2.45f + i * .26f; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var k = c + u * .6f;
                mb.OBox(k, u, .55f, .025f, y, y + .22f, KC.Krohv6, Lin(new Color32(22, 76, 168, 255)));
                mb.OBox(k, u, .42f, .032f, y + .085f, y + .135f, KC.Krohv6, Lin(new Color32(232, 236, 240, 255)));
            }
        }
    }
}
