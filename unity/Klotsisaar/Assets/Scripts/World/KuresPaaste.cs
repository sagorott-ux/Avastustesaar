// KuresPaaste.cs – 03.12 (O-295): Transvaali tänava pääste- ja politseimaja Commonsi foto 070 järgi (telliskivipunane pääste punaste väravatega, sinine politsei)
// ja joontest kokku pandud plokktähed majade siltidele (Kiri).
using UnityEngine;
using System.Collections.Generic;

namespace Klotsi
{
    public partial class Kures
    {
        const long PAASTE = 237027986;
        // täht = lõigud ruudustikul 4 × 6, iga lõik neli numbrit x0 y0 x1 y1
        static readonly Dictionary<char, string> TAHT = new Dictionary<char, string> {
            {'A',"0026 2640 1232"}, {'Ä',"0026 2640 1232 0717 3747"}, {'B',"0006 0636 3645 4544 4433 0333 3342 4241 4130 3000"}, {'D',"0006 0626 2644 4442 4220 2000"}, {'E',"0006 0646 0333 0040"}, {'G',"4536 3616 1605 0501 0110 1030 3041 4143 4323"},
            {'H',"0006 4046 0343"}, {'I',"0006"}, {'J',"4641 4130 3010 1001"}, {'K',"0006 0346 1340"}, {'L',"0006 0040"}, {'M',"0006 0623 2346 4640"}, {'N',"0006 0640 4046"}, {'O',"1636 3645 4541 4130 3010 1001 0105 0516"}, {'P',"0006 0636 3645 4544 4433 3303"},
            {'R',"0006 0636 3645 4544 4433 3303 2340"}, {'S',"4536 3616 1605 0504 0413 1333 3342 4241 4130 3010 1001"}, {'T',"0646 2026"}, {'U',"0601 0110 1030 3041 4146"}, {'V',"0620 2046"}, {'Ü',"0601 0110 1030 3041 4146 0717 3747"}, {'Y',"0623 4623 2320"}, {'Ö',"1636 3645 4541 4130 3010 1001 0105 0516 0717 3747"},
        };
        /// plokktähed seinal: p = teksti keskpunkt alumisel joonel, h = tähe kõrgus
        static void Kiri(MB mb, string t, Vector3 p, Vector3 n, float h, Color32 c, float paks = .085f)
        {
            var d = Vector3.Cross(n, Vector3.up).normalized; float s = h / 6, w = 0; foreach (var ch in t) w += ch == ' ' ? 3 : ch == 'I' ? 2 : 6; float x = -(w - 2) * .5f; // d = vaataja paremale (n vaataja poole)
            foreach (var ch in t)
            {
                if (ch != ' ' && TAHT.TryGetValue(ch, out var q)) foreach (var l in q.Split(' '))
                    { var a = p + d * ((x + l[0] - '0') * s) + Vector3.up * ((l[1] - '0') * s); var b = p + d * ((x + l[2] - '0') * s) + Vector3.up * ((l[3] - '0') * s); var e = (b - a).normalized * h * paks * .8f; a -= e; b += e; var k = Vector3.Cross(n, (b - a).normalized) * h * paks; mb.Quad(a - k, a + k, b + k, b - k, n, KC.Krohv6, c); }
                x += ch == ' ' ? 3 : ch == 'I' ? 2 : 6;
            }
        }
        static Color32 PaasteVarv(Vector3 m, float y, float g, Color32 tellis) { return m.x > 624.5f ? Lin(new Color32(44, 92, 158, 255)) : y > g + 4.6f ? Lin(new Color32(98, 94, 84, 255)) : tellis; }
        /// seinad: lõunaküljel punased tõstuksed ja klaasist osa, politseil kitsad aknaribad
        void PaasteSein(MB mb, Vector3 A, Vector3 d, Vector3 n, float L, float y0, float eave, int seed)
        {
            var pun = Lin(new Color32(206, 36, 30, 255)); var kl = new Color32(26, 34, 42, 255); var ra = new Color32(186, 190, 192, 255); var m = A + d * L * .5f;
            if (L > 25 && n.z < -.6f && m.x < 612)
            {
                var lx = d; var P0 = A; if (d.x < 0) { P0 = A + d * L; lx = -d; } P0.y = 0; // u kasvab itta
                foreach (float u in new[] { 3.2f, 7.7f, 12.2f, 22.4f, 26.6f })
                {
                    var p = P0 + lx * u; MKast(mb, p, lx, n, 3.9f, y0, y0 + 4.3f, .03f, new Color32(60, 20, 18, 255)); for (int i = 0; i < 7; i++) MKast(mb, p, lx, n, 3.6f, y0 + .05f + i * .59f, y0 + .05f + i * .59f + .55f, .07f, pun);
                    MKast(mb, p, lx, n, 2.6f, y0 + 1.95f, y0 + 2.3f, .09f, kl); foreach (var sg in new[] { -1f, 1f }) MKast(mb, p + lx * sg * 2.05f, lx, n, .18f, y0, y0 + .9f, .22f, new Color32(232, 196, 40, 255));
                }
                var q = P0 + lx * 17.3f; MKast(mb, q, lx, n, 5f, y0 + .1f, y0 + 4.2f, .05f, kl); for (int i = 0; i < 6; i++) MKast(mb, q + lx * (i - 2.5f) * .98f, lx, n, .07f, y0 + .1f, y0 + 4.2f, .09f, ra); foreach (var y in new[] { .1f, 2.2f, 4.15f }) MKast(mb, q, lx, n, 5f, y0 + y, y0 + y + .07f, .09f, ra);
                mb.OBox(P0 + lx * 22f + n * 1.8f, lx, 7.6f, 1.9f, y0 + 4.75f, y0 + 5.1f, KC.Krohv6, Lin(new Color32(150, 60, 46, 255))); for (int i = 0; i < 4; i++) mb.Cyl(P0 + lx * (15f + i * 4.7f) + n * 3.4f + Vector3.up * (y0 - .2f), .09f, 5f, 6, KC.Krohv6, pun);
                Kiri(mb, "PÄÄSTE", P0 + lx * 7.7f + n * .12f + Vector3.up * (y0 + 4.95f), n, .85f, pun); return;
            }
            if (m.x > 624.5f)
            {   // politsei: kitsad horisontaalsed aknad eri kohtades
                for (int r = 0; r < 3; r++) { float y = y0 + 1.5f + r * 3.3f; if (y + 1.2f > eave) break; for (float u = 1.4f; u + 1.2f < L; u += 3.3f) if (Hs(seed, r * 17 + (int)(u * 3)) < .72f) { var p = A + d * (u + .9f); p.y = 0; MKast(mb, p, d, n, 2.1f, y, y + .95f, .05f, ra); MKast(mb, p, d, n, 1.94f, y + .08f, y + .87f, .07f, kl); } }
                if (n.z < -.6f && L > 12) Kiri(mb, "POLITSEI", m + n * .12f - Vector3.up * m.y + Vector3.up * (y0 + 8.9f), n, 1.1f, new Color32(236, 238, 240, 255)); return;
            }
            if (L > 5) for (float u = 2; u + 1 < L; u += 4.2f) { var p = A + d * (u + .6f); p.y = 0; MKast(mb, p, d, n, 1.5f, y0 + 2.4f, y0 + 3.5f, .05f, ra); MKast(mb, p, d, n, 1.34f, y0 + 2.48f, y0 + 3.42f, .07f, kl); if (eave - y0 > 8) { MKast(mb, p, d, n, 1.5f, y0 + 6.4f, y0 + 7.5f, .05f, ra); MKast(mb, p, d, n, 1.34f, y0 + 6.48f, y0 + 7.42f, .07f, kl); } }
        }
    }
}
