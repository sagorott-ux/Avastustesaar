// O-322: Saaremaa Apteegi maja (Kalevi maja põhjaots) ja Ferrum Kaubamaja tänavafassaad Mapillary fotode järgi
// O-323: Tallinna tn loodekülg – portikusega puitmaja ja Lokaali valge maja (panoraamfotod 2024-08)
// O-324: väljaku lääneserv – roosa pilastritega maja ja vaekoja võlvuksed
// O-325: Lossi tn algus – kollane maakonnamaja, kreemikas poodide maja, valge nurgamaja (panoraamfotod 2024-08)
// O-326: Lossi tn park – lillepeenrad, puitkujud, valge müür
// O-332: Lossi tn ristmik – hall puitmaja rõdu ja viiluga, kollane puitmaja, pargi ristiaed (Mapillary 2024-08, 2026-06)
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Klotsi
{
    public partial class Kures
    {
        const long FERRUM = 50806193, PUITMAJA = 51079008, LOKAAL = 51079007, VAEKODA = 80339880, POEMAJA = 80254902, HALLMAJA = 51493724, KOLLMAJA = 51493728, OKKERMAJA = 53836040, PIKKMAJA = 715060603, BEEZMAJA = 715060600, PRUUNMAJA = 53836039, KOHUS = 1155380181, APRIKOOS = 55083839, KUNSTIMAJA = 80254903, SAMBAMAJA = 55084231, VINOMAJA = 55084230;
        static readonly Color32 VINOVALGE = Lin(new Color32(232, 230, 222, 255));
        static readonly Color32 HELEROOSA = Lin(new Color32(222, 188, 176, 255));
        static readonly Color32 APRI = Lin(new Color32(232, 180, 112, 255));
        static readonly Color32 LOHE = Lin(new Color32(212, 160, 140, 255));
        static readonly Color32 ROOSTE = Lin(new Color32(112, 68, 58, 255));
        static readonly Color32 BEEZ = Lin(new Color32(178, 166, 130, 255));
        static readonly Color32 OLIIV = Lin(new Color32(178, 158, 96, 255));
        static readonly Color32 OKKER = Lin(new Color32(218, 178, 108, 255));
        static readonly Color32 HALLPUIT = Lin(new Color32(166, 160, 146, 255)), KOLLPUIT = Lin(new Color32(212, 186, 118, 255));
        static readonly Color32 KOLLANE = Lin(new Color32(228, 202, 124, 255)), KREEM = Lin(new Color32(226, 208, 168, 255));
        static readonly Color32 ROOSASEIN = Lin(new Color32(226, 196, 188, 255));

        /// fotode järgi joonistatud seinapind (asendab LOD2 pinna tavalised aknad); false = pole selline pind
        bool FotoFassaad(MB mb, Hoone h, List<Vector3> pts, Vector3 mid, Vector3 nr, float baseY, bool far)
        {
            var m = new Vector2(mid.x, mid.z);
            bool kalev = h.id == KALEV && (m - new Vector2(-19.8f, -38.3f)).sqrMagnitude < 4;
            if (kalev) ApteegiViil(mb, baseY, far); // pika läänesseina esimese 9 m ette valge maja viil
            bool graveer = h.id == POEMAJA && (m - new Vector2(-35.7f, -67.1f)).sqrMagnitude < 4, lille = h.id == POEMAJA && (m - new Vector2(-44.9f, -84.9f)).sqrMagnitude < 4, nurk = h.id == LUMINOR && (m - new Vector2(-53.3f, -40.1f)).sqrMagnitude < 4;
            bool apt = h.id == KALEV && (m - new Vector2(-1.2f, -26.5f)).sqrMagnitude < 4;
            bool fer = h.id == FERRUM && mid.y < baseY + 8 && ((m - new Vector2(42.6f, 41.5f)).sqrMagnitude < 4 || (m - new Vector2(59.8f, 56.4f)).sqrMagnitude < 4 || (m - new Vector2(43.2f, 26.4f)).sqrMagnitude < 4);
            bool puitm = h.id == PUITMAJA && (m - new Vector2(11.6f, 53.8f)).sqrMagnitude < 4, lok = h.id == LOKAAL && (m - new Vector2(42.8f, 71.6f)).sqrMagnitude < 4;
            bool roosa = h.id == ROOSA && (m - new Vector2(-39.3f, 31.2f)).sqrMagnitude < 4, vaek = h.id == VAEKODA && (m - new Vector2(-20.4f, 38.75f)).sqrMagnitude < 1 && Vector3.Dot(nr, new Vector3(.36f, 0, -.93f)) > .7f; /* O-349: ainult platsi poole vaatav pind (muidu joonistus püsti küljele, 90° valesti) */
            bool hall = h.id == HALLMAJA && (m - new Vector2(-211.5f, -356f)).sqrMagnitude < 4, kollm = h.id == KOLLMAJA && (m - new Vector2(-229.2f, -379f)).sqrMagnitude < 4;
            bool okk = h.id == OKKERMAJA && (m - new Vector2(-195.2f, -336.2f)).sqrMagnitude < 4, okv = h.id == OKKERMAJA && (m - new Vector2(-193.7f, -344.1f)).sqrMagnitude < 4;
            bool pikk = h.id == PIKKMAJA && (m - new Vector2(-297.6f, -307.6f)).sqrMagnitude < 4, pikv = h.id == PIKKMAJA && (m - new Vector2(-284.1f, -299.3f)).sqrMagnitude < 4;
            bool beez = h.id == BEEZMAJA && (m - new Vector2(-271.5f, -323.1f)).sqrMagnitude < 4, beev = h.id == BEEZMAJA && (m - new Vector2(-275f, -316.4f)).sqrMagnitude < 4, beer = h.id == BEEZMAJA && (m - new Vector2(-262.9f, -324.8f)).sqrMagnitude < 4;
            if (h.id == KOHUS && (m - new Vector2(-67.9f, -126f)).sqrMagnitude < 4)
            {   // O-339: Lossi tn roosa klassitsistlik maja viiluga (foto)
                PolyTiled(mb, pts, nr, KC.Krohv6, LOHE, far ? 0 : 4); if (far) return true;
                var r9 = -Vector3.Cross(Vector3.up, nr).normalized; float a0 = 1e9f, a1 = -1e9f; foreach (var q in pts) { float u = Vector3.Dot(q - mid, r9); a0 = Mathf.Min(a0, u); a1 = Mathf.Max(a1, u); }
                var A9 = mid + r9 * a0; A9.y = Y; KohusSein(mb, (s, y, off) => A9 + r9 * s + Vector3.up * y + nr * off, nr, a1 - a0, baseY - Y); return true;
            }
            if (h.id == APRIKOOS && ((m - new Vector2(-71.5f, -105.1f)).sqrMagnitude < 4 || (m - new Vector2(-72.3f, -89.1f)).sqrMagnitude < 4))
            {   // O-340: Lossi tn aprikoosikarva kahekorruseline maja (foto)
                PolyTiled(mb, pts, nr, KC.Krohv6, APRI, far ? 0 : 4); if (far) return true;
                var r9 = -Vector3.Cross(Vector3.up, nr).normalized; float a0 = 1e9f, a1 = -1e9f; foreach (var q in pts) { float u = Vector3.Dot(q - mid, r9); a0 = Mathf.Min(a0, u); a1 = Mathf.Max(a1, u); }
                var A9 = mid + r9 * a0; A9.y = Y; AprikoosSein(mb, (s, y, off) => A9 + r9 * s + Vector3.up * y + nr * off, nr, a1 - a0, baseY - Y, m.y < -100); return true;
            }
            if (h.id == KUNSTIMAJA && Vector3.Dot(nr, new Vector3(-.88f, 0, .475f)) > .95f)
            {   // O-342: Lossi tn valge galeriimaja: vaateaknad, silt ja klaasveranda (foto)
                PolyTiled(mb, pts, nr, KC.Krohv6, Lin(new Color32(226, 222, 212, 255)), far ? 0 : 4); if (far) return true;
                var r9 = -Vector3.Cross(Vector3.up, nr).normalized; float a0 = 1e9f, a1 = -1e9f, ya = 1e9f, yb = -1e9f; foreach (var q in pts) { float u = Vector3.Dot(q - mid, r9); a0 = Mathf.Min(a0, u); a1 = Mathf.Max(a1, u); ya = Mathf.Min(ya, q.y); yb = Mathf.Max(yb, q.y); }
                var A9 = mid + r9 * a0; A9.y = Y; if (a1 - a0 > 3 && ya < baseY + .8f) GaleriiSein(mb, (s, y, off) => A9 + r9 * s + Vector3.up * y + nr * off, nr, a1 - a0, baseY - Y, yb - baseY); return true;
            }
            if (h.id == SAMBAMAJA)
            {   // O-343: Lossi tn sammastega roosa maja (foto): tänavakülg portikusega, lõunakülg akendega
                bool tanav = Vector3.Dot(nr, new Vector3(.871f, 0, -.491f)) > .98f && (m - new Vector2(-107.22f, -169.72f)).sqrMagnitude < 4;
                var r9 = -Vector3.Cross(Vector3.up, nr).normalized; float a0 = 1e9f, a1 = -1e9f, ya = 1e9f; foreach (var q in pts) { float u = Vector3.Dot(q - mid, r9); a0 = Mathf.Min(a0, u); a1 = Mathf.Max(a1, u); ya = Mathf.Min(ya, q.y); }
                if (tanav || (Vector3.Dot(nr, new Vector3(-.486f, 0, -.874f)) > .98f && a1 - a0 > 4 && ya < baseY + .8f))
                {
                    PolyTiled(mb, pts, nr, KC.Krohv6, HELEROOSA, far ? 0 : 4); if (far) return true;
                    var A9 = mid + r9 * a0; A9.y = Y; SambaSein(mb, (s, y, off) => A9 + r9 * s + Vector3.up * y + nr * off, nr, a1 - a0, baseY - Y, tanav); return true;
                }
            }
            if (h.id == VINOMAJA && Vector3.Dot(nr, new Vector3(.885f, 0, -.466f)) > .97f)
            {   // O-344: Lossi tn valge veinirestorani maja viiluga (foto)
                var r9 = -Vector3.Cross(Vector3.up, nr).normalized; float a0 = 1e9f, a1 = -1e9f, ya = 1e9f, yb = -1e9f; foreach (var q in pts) { float u = Vector3.Dot(q - mid, r9); a0 = Mathf.Min(a0, u); a1 = Mathf.Max(a1, u); ya = Mathf.Min(ya, q.y); yb = Mathf.Max(yb, q.y); }
                if (a1 - a0 > 5 && ya < baseY + .8f)
                {
                    PolyTiled(mb, pts, nr, KC.Krohv6, VINOVALGE, far ? 0 : 4); if (far) return true;
                    var A9 = mid + r9 * a0; A9.y = Y; VinoSein(mb, (s, y, off) => A9 + r9 * s + Vector3.up * y + nr * off, nr, a1 - a0, baseY - Y); return true;
                }
            }
            if (!apt && !fer && !puitm && !lok && !roosa && !vaek && !kalev && !graveer && !lille && !nurk && !hall && !kollm && !okk && !okv && !pikk && !pikv && !beez && !beev && !beer && !(h.id == PRUUNMAJA && ((m - new Vector2(-180.1f, -327.7f)).sqrMagnitude < 4 || (m - new Vector2(-180.4f, -317.9f)).sqrMagnitude < 4))) return false;
            var sein = h.id == PRUUNMAJA ? ROOSTE : beez || beev || beer ? BEEZ : pikk || pikv ? OLIIV : okk || okv ? OKKER : hall ? HALLPUIT : kollm ? KOLLPUIT : apt || lok || vaek || nurk ? new Color32(168, 165, 156, 255) : kalev ? KOLLANE : graveer || lille ? KREEM : roosa ? ROOSASEIN : puitm ? PUITPRUUN : Lin(new Color32(116, 82, 68, 255)); // valge krohv / pruun laudis / roostepruun püstlaudis
            PolyTiled(mb, pts, nr, KC.Krohv6, sein, far ? 0 : 4);
            if (far) return true;
            var r = -Vector3.Cross(Vector3.up, nr).normalized; float u0 = 1e9f, u1 = -1e9f; // r = vaataja paremale
            foreach (var q in pts) { float u = Vector3.Dot(q - mid, r); u0 = Mathf.Min(u0, u); u1 = Mathf.Max(u1, u); }
            var A = mid + r * u0; A.y = Y; float L = u1 - u0;
            Vector3 P(float s, float y, float off) { return A + r * s + Vector3.up * y + nr * off; }
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) { mb.Quad(P(s0, y0, off), P(s1, y0, off), P(s1, y1, off), P(s0, y1, off), nr, KC.Krohv6, c); }
            var klaas = new Color32(60, 74, 86, 255); var tume = new Color32(52, 56, 58, 255);
            if (apt)
            {   // idapoolne külg (tänavasse taanduv): räästaga pikk valge sein, kaks korrust aknaid, uks nurga juures
                K(0, L, -.1f, .5f, .02f, Lin(new Color32(128, 124, 118, 255)));                        // sokkel
                for (float s = 1.6f; s < L - 1.2f; s += 3.2f) { AknaRuut(mb, P, nr, s, 5.3f, 1.1f, 1.45f, 2, 0); if (s < L - 3.5f) AknaRuut(mb, P, nr, s, 1.3f, 1.1f, 1.45f, 2, 0); }
                float u = L - 1.7f; K(u - .75f, u + .75f, 0, 3.0f, .05f, tume); K(u - .6f, u + .6f, 0, 2.85f, .07f, Lin(new Color32(122, 92, 62, 255))); K(u - .25f, u + .25f, 1.5f, 2.4f, .08f, klaas);
                return true;
            }
            if (h.id == PRUUNMAJA) { PruunSein(mb, P, nr, L, baseY - Y, m.y < -322); return true; }
            if (beer) { BeezVeranda(mb, P, nr, L, baseY - Y, pts.Max(q => q.y) - baseY); return true; }
            if (beez || beev) { BeezSein(mb, P, nr, L, baseY - Y, pts.Max(q => q.y) - baseY, beez); return true; }
            if (pikk || pikv) { PikkSein(mb, P, nr, L, baseY - Y, pikv); return true; }
            if (okk) { OkkerTanav(mb, P, nr, L, baseY - Y); return true; }
            if (okv) { OkkerViil(mb, P, nr, L, baseY - Y); return true; }
            if (hall) { HallSein(mb, P, nr, r, L, baseY - Y); return true; }
            if (kollm) { KollSein(mb, P, nr, L, baseY - Y); return true; }
            if (puitm) { PuitmajaSein(mb, P, nr, r, L, baseY - Y); return true; }
            if (kalev) { KalevSein(mb, P, nr, L); return true; }
            if (graveer) { GraveerSein(mb, P, nr, L); return true; }
            if (lille) { LilleSein(mb, P, nr, L); return true; }
            if (nurk) { NurgaSein(mb, P, nr, L); return true; }
            if (roosa) { RoosaSein(mb, P, nr, L, baseY - Y); return true; }
            if (vaek) { if (m.y < 38.75f) VaekojaUksed(mb, P, nr); return true; } // ainult eesmine (astmikviilu) pind
            if (lok) { LokaaliSein(mb, P, nr, r, L, baseY - Y); return true; }
            // Ferrum: all klaasfassaad, üleval roostepruunid püstribid, kitsad kõrged aknad; kirdeosa edelaotsas hele paekivi
            bool kirde = (m - new Vector2(59.8f, 56.4f)).sqrMagnitude < 4; bool sw = (m - new Vector2(43.2f, 26.4f)).sqrMagnitude < 4;
            float lagi = 7.55f; var rib = Lin(new Color32(88, 60, 50, 255)); var mull = new Color32(128, 130, 132, 255);
            float kivi0 = kirde ? L - 6.5f : L + 1; // kirdeosa parem (edela) ots: paekivisein
            float Ulal(float s) { return kirde && s > L - 3.2f ? 4.55f : lagi; }
            for (float s = .25f; s < L - .15f; s += .5f) if (Ulal(s + .09f) > 3.8f) K(s, s + .09f, 3.55f, Ulal(s + .09f), .035f, rib);
            K(0, L, 3.35f, 3.55f, .06f, tume);
            float g1 = Mathf.Min(L - .5f, kivi0);
            K(.5f, g1, .2f, 3.3f, .04f, klaas); K(.5f, g1, .12f, .24f, .07f, mull); K(.5f, g1, 2.55f, 2.62f, .06f, mull);
            for (float s = .5f; s <= g1 + .01f; s += 1.7f) K(s - .035f, s + .035f, .2f, 3.3f, .065f, mull);
            if (kirde)
            {
                K(kivi0, L - .1f, 0, 4.5f, .05f, Lin(new Color32(190, 182, 166, 255)));
                foreach (var s in new[] { L - 5.2f, L - 3.2f, L - 1.4f }) { K(s - .45f, s + .45f, 1.5f, 2.7f, .07f, tume); K(s - .38f, s + .38f, 1.57f, 2.63f, .08f, klaas); }
            }
            foreach (var s in sw ? new[] { 3.0f, 6.0f, 11.0f, 14.0f } : kirde ? new[] { 1.8f, 4.4f, 7.0f, 16.0f } : new[] { 2.5f, 5.2f, 12.0f, 14.6f, 19.5f })
                if (s < L - 3.5f) { K(s - .34f, s + .34f, 4.25f, 6.75f, .06f, mull); K(s - .28f, s + .28f, 4.32f, 6.68f, .075f, klaas); }
            return true;
        }

        /// aken seinal: P = seina koordinaat (piki seina, kõrgus, väljaulatus), lisa = kui palju esiküljest eespool
        void AknaRuut(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s, float y, float w, float hh, int jaotus, float lisa, Color32? raam = null)
        {
            var vark = raam ?? new Color32(176, 173, 164, 255);
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) { mb.Quad(P(s0, y0, off + lisa), P(s1, y0, off + lisa), P(s1, y1, off + lisa), P(s0, y1, off + lisa), nr, KC.Krohv6, c); }
            K(s - w * .5f - .09f, s + w * .5f + .09f, y - .09f, y + hh + .09f, .05f, vark);
            K(s - w * .5f, s + w * .5f, y, y + hh, .07f, new Color32(60, 74, 86, 255));
            for (int i = 1; i < jaotus; i++) { float x = s - w * .5f + w * i / jaotus; K(x - .025f, x + .025f, y, y + hh, .08f, vark); }
            K(s - w * .5f - .12f, s + w * .5f + .12f, y - .14f, y - .09f, .12f, new Color32(150, 150, 146, 255));
        }

        /// Saaremaa Apteegi maja viiluga esikülg (foto): LOD2 läänesseina esimesed 9,1 m nurgast lõunasse, 28 cm eenduv valge sein
        void ApteegiViil(MB mb, float baseY, bool far)
        {
            var c = new Vector3(-10.5f, Y, -21.5f); var r = new Vector3(-.485f, 0, -.8745f); var n = new Vector3(-.8745f, 0, .485f);
            Vector3 P(float s, float y, float off) { return c + r * s + Vector3.up * y + n * off; }
            var sein = new Color32(168, 165, 156, 255); float dy = baseY - Y; const float E = .28f, W = 9.15f;
            float e0 = 8.75f + dy, e1 = 7.45f + dy, hari = 12.75f + dy, sm = 4.4f;
            void K(float s0, float s1, float y0, float y1, float off, Color32 col) { mb.Quad(P(s0, y0, off), P(s1, y0, off), P(s1, y1, off), P(s0, y1, off), n, KC.Krohv6, col); }
            K(0, W, -.1f, e1, E, sein);
            foreach (var (a, b, d) in new[] { (P(0, e1, E), P(W, e1, E), P(sm, hari, E)), (P(0, e1, E), P(sm, hari, E), P(0, e0, E)) }) { mb.Tri(a, b, d, n, KC.Krohv6, sein); mb.Tri(a, d, b, n, KC.Krohv6, sein); } // mõlemad keerdumissuunad
            // külgribad eendi ja vana seina vahel
            mb.Quad(P(0, -.1f, 0), P(0, -.1f, E), P(0, e0, E), P(0, e0, 0), -r, KC.Krohv6, sein);
            mb.Quad(P(W, -.1f, E), P(W, -.1f, 0), P(W, e1, 0), P(W, e1, E), r, KC.Krohv6, sein);
            var katus = Lin(new Color32(104, 70, 58, 255)); var vark = new Color32(176, 173, 164, 255);
            foreach (var (s0, y0, s1, y1) in new[] { (-.15f, e0 - .1f, sm, hari + .06f), (sm, hari + .06f, W + .2f, e1 - .2f) })
            {
                var t = new Vector2(s1 - s0, y1 - y0).normalized; var yles = (r * -t.y + Vector3.up * t.x).normalized;
                mb.Quad(P(s0, y0, E + .2f), P(s1, y1, E + .2f), P(s1, y1, -.1f), P(s0, y0, -.1f), yles, KC.Krohv6, katus);
                mb.Quad(P(s0, y0 - .16f, E + .2f), P(s1, y1 - .16f, E + .2f), P(s1, y1, E + .2f), P(s0, y0, E + .2f), n, KC.Krohv6, vark); // viilu äärelaud
            }
            if (far) return;
            var tume = new Color32(52, 56, 58, 255); var klaas = new Color32(60, 74, 86, 255);
            K(0, W, -.1f, .5f, E + .02f, Lin(new Color32(128, 124, 118, 255)));                                   // sokkel
            foreach (var s in new[] { 2.5f, 6.5f }) { K(s - 1.35f, s + 1.35f, .7f, 3.0f, E + .05f, tume); K(s - 1.25f, s + 1.25f, .8f, 2.9f, E + .07f, klaas); K(s - 1.25f, s + 1.25f, 2.3f, 2.37f, E + .08f, tume); }
            foreach (var s in new[] { 2.5f, 6.5f }) AknaRuut(mb, P, n, s, 5.2f, 1.7f, 1.5f, 3, E);
            AknaRuut(mb, P, n, sm, 9.2f, 1.4f, 1.05f, 3, E);
        }

        /// laudvoodri vaod: horisontaalsed tumedamad triibud kuni kõrguseni ylal(s)
        void Vood(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s0, float s1, float y0, float y1, Color32 c)
        { for (float y = y0; y < y1; y += .27f) Plaat(mb, P, nr, s0, s1, y, y + .025f, .012f, c); }
        /// puitmaja aken: valge piirdelaud, klaas, pruunid/valged raamipulgad ja aknalaud
        void PuitAken(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s, float y, float w, float hh, Color32 raam)
        {
            var valge = new Color32(176, 173, 164, 255); var klaas = new Color32(60, 74, 86, 255);
            Plaat(mb, P, nr, s - w * .5f - .12f, s + w * .5f + .12f, y - .12f, y + hh + .14f, .04f, valge);
            Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y, y + hh, .05f, raam);
            foreach (var x in new[] { s - w * .25f, s + w * .25f }) { Plaat(mb, P, nr, x - w * .19f, x + w * .19f, y + .07f, y + hh * .66f - .04f, .06f, klaas); Plaat(mb, P, nr, x - w * .19f, x + w * .19f, y + hh * .66f + .03f, y + hh - .07f, .06f, klaas); }
            Plaat(mb, P, nr, s - w * .5f - .18f, s + w * .5f + .18f, y - .17f, y - .12f, .1f, valge);
        }
        /// O-338 halli maja aken: tumepruun raam, kolme reaga ruudud (foto)
        void HallAken(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s, float y, float w, float hh, Color32 raam)
        {
            PuitAken(mb, P, nr, s, y, w, hh, raam);
            foreach (var f in new[] { .25f, .46f }) Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y + hh * f, y + hh * f + .035f, .07f, raam);
        }
        /// Lossi tn ristmiku hall puitmaja: kaks korrust aknaid, keskel uks, rõdu ja viiluga katuseärkel (LOD2 viil s = 8,0…13,8, hari 11,7)
        void HallSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, Vector3 r, float L, float dy)
        {
            var valge = new Color32(176, 173, 164, 255); var vagu = Lin(new Color32(134, 128, 114, 255)); var pruun = Lin(new Color32(92, 52, 42, 255)); var must = new Color32(46, 48, 50, 255);
            Vood(mb, P, nr, 0, L, 1f, 7.1f + dy, vagu); Vood(mb, P, nr, 8.1f, 13.7f, 7.6f + dy, 9.7f + dy, vagu);
            Plaat(mb, P, nr, 0, L, -.1f, .9f, .03f, Lin(new Color32(150, 164, 172, 255)));                  // sinakashall sokkel
            Plaat(mb, P, nr, 0, L, 3.75f, 3.88f, .05f, valge); Plaat(mb, P, nr, 0, 8f, 7.1f + dy, 7.32f + dy, .1f, valge); Plaat(mb, P, nr, 13.8f, L, 7.1f + dy, 7.32f + dy, .1f, valge);
            foreach (var p in new[] { .1f, 8.05f, 13.75f, L - .1f }) Plaat(mb, P, nr, p - .09f, p + .09f, .9f, 7.2f + dy, .045f, valge);
            Kaldlaud(mb, P, nr, 7.75f, 9.66f + dy, 11.1f, 11.72f + dy, .2f, .12f, valge); Kaldlaud(mb, P, nr, 11.1f, 11.72f + dy, 14.05f, 9.95f + dy, .2f, .12f, valge);
            Plaat(mb, P, nr, 8.6f, 13.3f, 10.05f + dy, 10.13f + dy, .1f, valge); Plaat(mb, P, nr, 11.04f, 11.16f, 10.1f + dy, 11.6f + dy, .09f, valge);
            foreach (var s in new[] { 2.3f, 4.9f, 7.0f, 15.2f, 17.6f, 20.2f }) { HallAken(mb, P, nr, s, 1.45f, 1.1f, 1.6f, pruun); HallAken(mb, P, nr, s, 4.6f, 1.1f, 1.6f, pruun); }
            HallAken(mb, P, nr, 11.1f, 8.2f + dy, .95f, 1.35f, pruun);
            for (float t = .06f; t < 1; t += .11f) { float a = 7.75f + 3.35f * t, b = 14.05f - 2.95f * t; Plaat(mb, P, nr, a, a + .14f, 9.66f + dy + 2.06f * t - .42f, 9.66f + dy + 2.06f * t - .26f, .11f, valge); Plaat(mb, P, nr, b - .14f, b, 9.95f + dy + 1.77f * t - .42f, 9.95f + dy + 1.77f * t - .26f, .11f, valge); }   // O-338: viilukaunistus
            foreach (var s in new[] { .3f, 7.85f, 13.95f, L - .3f }) Plaat(mb, P, nr, s - .05f, s + .05f, .25f, 7.1f + dy, .16f, Lin(new Color32(104, 108, 112, 255)));   // vihmaveetorud
            foreach (var s in new[] { 9.6f, 12.6f }) { var rauda = new Color32(46, 48, 50, 255); Kaldlaud(mb, P, nr, s - .03f, 3.0f, s + .03f, 3.0f, .9f, .08f, rauda); for (int i = 0; i < 4; i++) { var q = P(s, 0, .12f + i * .18f); mb.OBox(q, nr, .11f, .03f, q.y + 3.05f + i * .2f, q.y + 3.14f + i * .2f, KC.Krohv6, rauda); } }   // rõdu konsoolid
            // uks valgmikuga, selle kohal rõdu ja rõduuks
            Plaat(mb, P, nr, 10.15f, 12.05f, 0, 3.45f, .05f, valge); Plaat(mb, P, nr, 10.3f, 11.9f, 0, 2.6f, .07f, Lin(new Color32(150, 152, 140, 255))); Plaat(mb, P, nr, 11.07f, 11.13f, 0, 2.6f, .08f, must);
            Plaat(mb, P, nr, 10.3f, 11.9f, 2.7f, 3.3f, .07f, new Color32(60, 74, 86, 255)); for (float s = 10.7f; s < 11.8f; s += .4f) Plaat(mb, P, nr, s - .02f, s + .02f, 2.7f, 3.3f, .08f, valge);
            Plaat(mb, P, nr, 10.45f, 11.75f, 3.95f, 6.45f, .05f, valge); Plaat(mb, P, nr, 10.6f, 11.6f, 4.05f, 6.32f, .07f, pruun); Plaat(mb, P, nr, 10.75f, 11.45f, 5.0f, 6.1f, .08f, new Color32(60, 74, 86, 255));
            var mid = P(11.1f, 0, .4f); mb.OBox(mid, r, 1.7f, .4f, mid.y + 3.82f, mid.y + 3.98f, KC.Krohv6, valge);
            for (float s = 9.45f; s <= 12.8f; s += .22f) { var q = P(s, 0, .76f); mb.OBox(q, r, .016f, .016f, q.y + 3.98f, q.y + 4.95f, KC.Krohv6, must); }
            var ku = P(11.1f, 0, .76f); mb.OBox(ku, r, 1.7f, .035f, ku.y + 4.95f, ku.y + 5.01f, KC.Krohv6, must);
            foreach (var s in new[] { 9.42f, 12.78f }) { var q = P(s, 0, .4f); mb.OBox(q, nr, .4f, .03f, q.y + 4.95f, q.y + 5.01f, KC.Krohv6, must); }
        }
        /// kollane puitmaja: madalad tiivad (4,5 m), keskel kahekorruseline viiluga osa (s = 6,8…15,9, hari 9,2)
        void KollSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy)
        {
            var valge = new Color32(176, 173, 164, 255); var vagu = Lin(new Color32(176, 150, 92, 255)); var punane = Lin(new Color32(130, 72, 58, 255)); var kivi = Lin(new Color32(146, 142, 132, 255));
            Vood(mb, P, nr, 0, L, .7f, 4.2f + dy, vagu); Vood(mb, P, nr, 6.9f, 15.8f, 4.5f + dy, 7.3f + dy, vagu);
            Plaat(mb, P, nr, 0, L, -.1f, .65f, .03f, kivi);
            Plaat(mb, P, nr, 0, L, 3.9f + dy, 4.05f + dy, .06f, punane); Plaat(mb, P, nr, 0, 6.8f, 4.45f + dy, 4.62f + dy, .09f, valge); Plaat(mb, P, nr, 15.9f, L, 4.4f + dy, 4.55f + dy, .09f, valge);
            foreach (var p in new[] { .1f, 6.85f, 15.85f, L - .1f }) Plaat(mb, P, nr, p - .09f, p + .09f, .65f, p > 6 && p < 16 ? 7.4f + dy : 4.45f + dy, .045f, valge);
            Kaldlaud(mb, P, nr, 6.55f, 7.35f + dy, 11.6f, 9.24f + dy, .18f, .12f, valge); Kaldlaud(mb, P, nr, 11.6f, 9.24f + dy, 16.15f, 7.45f + dy, .18f, .12f, valge);
            foreach (var s in new[] { 1.9f, 4.7f, 8.6f, 11.35f, 14.1f, 17.8f, 20.5f }) PuitAken(mb, P, nr, s, 1.15f, 1.15f, 1.55f, valge);
            foreach (var s in new[] { 8.6f, 11.35f, 14.1f }) PuitAken(mb, P, nr, s, 5.0f + dy, 1.05f, 1.5f, valge);
        }

        /// O-333 kollane puitmaja (Lossi tn, foto 2025-05): tänava pool madal korrus ja kolme aknaga viiluärkel
        void OkkerTanav(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy)
        {
            var vagu = Lin(new Color32(180, 142, 84, 255)); var tume = Lin(new Color32(78, 84, 90, 255)); var valge = new Color32(176, 173, 164, 255);
            Vood(mb, P, nr, 0, L, .65f, 3.2f + dy, vagu); Vood(mb, P, nr, 2.4f, 8.5f, 3.5f + dy, 6.0f + dy, vagu);
            Plaat(mb, P, nr, 0, L, -.1f, .6f, .03f, Lin(new Color32(146, 142, 132, 255)));
            Plaat(mb, P, nr, 0, 2.3f, 3.2f + dy, 3.42f + dy, .12f, tume); Plaat(mb, P, nr, 8.6f, L, 3.3f + dy, 3.52f + dy, .12f, tume); Plaat(mb, P, nr, 2.3f, 8.6f, 3.35f + dy, 3.55f + dy, .1f, tume);
            foreach (var p in new[] { .1f, 2.38f, 8.52f, L - .1f }) Plaat(mb, P, nr, p - .09f, p + .09f, .6f, p > 1 && p < 10 ? 6.15f + dy : 3.35f + dy, .045f, tume);
            Plaat(mb, P, nr, 2.3f, 8.6f, 6.0f + dy, 6.18f + dy, .11f, tume);
            Kaldlaud(mb, P, nr, 2.05f, 6.22f + dy, 5.45f, 7.95f + dy, .2f, .13f, tume); Kaldlaud(mb, P, nr, 5.45f, 7.95f + dy, 8.85f, 6.22f + dy, .2f, .13f, tume);
            foreach (var s in new[] { 3.6f, 5.45f, 7.3f }) OkkerAken(mb, P, nr, s, 4.1f + dy, .95f, 1.55f);
            foreach (var s in new[] { 3.5f, 5.6f, 7.7f, 9.8f }) if (s < L - .7f) OkkerAken(mb, P, nr, s, 1.0f, 1.0f, 1.75f);
            var pruun = Lin(new Color32(84, 66, 74, 255)); var uks = Lin(new Color32(188, 184, 172, 255));   // O-337: uks ja valgusaken (foto)
            Plaat(mb, P, nr, .55f, 2.15f, .05f + dy, 3.05f + dy, .05f, pruun); Plaat(mb, P, nr, .7f, 2.0f, .12f + dy, 2.3f + dy, .065f, uks); Plaat(mb, P, nr, 1.33f, 1.37f, .12f + dy, 2.3f + dy, .075f, pruun);
            foreach (var x in new[] { .85f, 1.5f }) { Plaat(mb, P, nr, x, x + .34f, .35f + dy, 1.0f + dy, .075f, Lin(new Color32(196, 150, 100, 255))); Plaat(mb, P, nr, x, x + .34f, 1.15f + dy, 2.1f + dy, .075f, Lin(new Color32(196, 150, 100, 255))); }
            Plaat(mb, P, nr, .7f, 2.0f, 2.42f + dy, 2.95f + dy, .065f, new Color32(60, 74, 86, 255)); foreach (var x in new[] { 1.02f, 1.35f, 1.68f }) Plaat(mb, P, nr, x - .02f, x + .02f, 2.42f + dy, 2.95f + dy, .075f, uks);
            var k = P(5.45f, 6.75f + dy, .06f); for (int i = 0; i < 10; i++) { float a0 = i * .628f, a1 = a0 + .628f; var t = (P(6.45f, 0, .06f) - P(5.45f, 0, .06f)); Vector3 R(float a, float r_) => k + t * (Mathf.Cos(a) * r_) + Vector3.up * (Mathf.Sin(a) * r_); mb.Tri(k + nr * .01f, R(a0, .34f) + nr * .01f, R(a1, .34f) + nr * .01f, nr, KC.Krohv6, valge); mb.Tri(k + nr * .03f, R(a0, .24f) + nr * .03f, R(a1, .24f) + nr * .03f, nr, KC.Krohv6, new Color32(60, 74, 86, 255)); }
        }
        /// sama maja edelaviil: üks aken, ruudukujuline nurgaga aken, väike varikatus; harjal kaks valget korstnat
        void OkkerViil(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy)
        {
            var vagu = Lin(new Color32(180, 142, 84, 255)); var tume = Lin(new Color32(78, 84, 90, 255)); var valge = new Color32(176, 173, 164, 255);
            Vood(mb, P, nr, 0, L, .65f, 3.4f + dy, vagu); Vood(mb, P, nr, 3.0f, 8.6f, 3.4f + dy, 6.0f + dy, vagu);
            Plaat(mb, P, nr, 0, L, -.1f, .6f, .03f, Lin(new Color32(146, 142, 132, 255)));
            Kaldlaud(mb, P, nr, 0, 3.55f + dy, 5.8f, 8.0f + dy, .2f, .12f, tume); Kaldlaud(mb, P, nr, 5.8f, 8.0f + dy, L, 6.05f + dy, .2f, .12f, tume);
            Plaat(mb, P, nr, 4.6f, L, 3.15f + dy, 3.3f + dy, .28f, tume); Plaat(mb, P, nr, 4.6f, L, 3.3f + dy, 3.36f + dy, .32f, Lin(new Color32(128, 138, 146, 255)));
            foreach (var p in new[] { .1f, L - .1f }) Plaat(mb, P, nr, p - .09f, p + .09f, .6f, p < 1 ? 3.45f + dy : 5.95f + dy, .045f, tume);
            OkkerAken(mb, P, nr, 7.6f, 4.15f + dy, .9f, 1.35f);
            var c = P(4.0f, 4.75f + dy, .05f); var tt = P(5.0f, 0, .05f) - P(4.0f, 0, .05f);
            foreach (var (r_, off, col) in new[] { (.42f, .02f, tume), (.27f, .035f, valge), (.16f, .05f, new Color32(60, 74, 86, 255)) })
            { var o = nr * off; mb.Quad(c - tt * r_ + o, c - Vector3.up * r_ + o, c + tt * r_ + o, c + Vector3.up * r_ + o, nr, KC.Krohv6, col); }
            foreach (var s in new[] { 2.3f, 8.4f }) OkkerAken(mb, P, nr, s, 1.05f, 1.05f, 1.45f);
            foreach (var sisse in new[] { 2.2f, 5.8f })
            {
                var q = P(5.8f, 0, -sisse); mb.OBox(new Vector3(q.x, 0, q.z), nr, .26f, .26f, q.y + 7.4f + dy, q.y + 8.9f + dy, KC.Krohv6, valge);
                mb.OBox(new Vector3(q.x, 0, q.z), nr, .36f, .36f, q.y + 9.0f + dy, q.y + 9.1f + dy, KC.Krohv6, new Color32(44, 46, 50, 255));
            }
        }
        void OkkerAken(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s, float y, float w, float hh)
        {
            var valge = new Color32(176, 173, 164, 255); var tume = Lin(new Color32(88, 70, 78, 255)); var klaas = new Color32(60, 74, 86, 255);
            Plaat(mb, P, nr, s - w * .5f - .13f, s + w * .5f + .13f, y - .13f, y + hh + .15f, .045f, tume);
            Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y, y + hh, .06f, valge);
            foreach (var x in new[] { s - w * .235f, s + w * .235f }) Plaat(mb, P, nr, x - w * .19f, x + w * .19f, y + .08f, y + hh - .08f, .07f, klaas);
            Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y + hh * .66f, y + hh * .66f + .07f, .08f, valge);
        }
        /// O-335 pikk oliivkollane kahekorruseline puitmaja (Lossi tn 2, foto): laudvooder, vöölauad, tumedate piiretega aknad, lai räästas; idaotsal viil hammaslauaga
        void PikkSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy, bool ots)
        {
            var vagu = Lin(new Color32(140, 122, 72, 255)); var tume = Lin(new Color32(82, 78, 66, 255)); var kivi = Lin(new Color32(122, 120, 112, 255));
            float H(float s) => ots ? (s < 9.7f ? 8.9f : Mathf.Lerp(8.9f, 8.3f, (s - 9.7f) / (L - 9.7f))) : Mathf.Lerp(8.1f, 8.9f, s / L);
            Plaat(mb, P, nr, 0, L, -.1f, 1.1f + dy, .03f, kivi);                                    // paekivisokkel
            for (float s = .25f; s < L; s += .28f) Plaat(mb, P, nr, s, s + .025f, 1.1f + dy, 1.9f + dy, .012f, vagu);   // püstlaudis sokli kohal
            Vood(mb, P, nr, 0, L, 2.1f + dy, 4.8f + dy, vagu); Vood(mb, P, nr, 0, L, 5.1f + dy, 8.0f + dy, vagu);
            foreach (var y in new[] { 1.9f, 4.85f }) Plaat(mb, P, nr, 0, L, y + dy, y + .17f + dy, .09f, tume);
            foreach (var p in new[] { .1f, L - .1f }) Plaat(mb, P, nr, p - .1f, p + .1f, 1.1f + dy, H(p) + dy, .05f, tume);
            Kaldlaud(mb, P, nr, 0, H(0) + dy, ots ? 9.7f : L, H(ots ? 9.7f : L) + dy, .3f, .1f, tume); if (ots) Kaldlaud(mb, P, nr, 9.7f, H(9.8f) + dy, L, H(L) + dy, .3f, .1f, tume);
            if (ots)
            {   // viil: hammaslaud, püstlaudis ja katuse servalauad
                for (float s = .2f; s < 9.6f; s += .24f) Plaat(mb, P, nr, s, s + .13f, 8.4f + dy, 8.58f + dy, .06f, tume);
                for (float s = .35f; s < 9.5f; s += .28f) Plaat(mb, P, nr, s, s + .025f, 8.95f + dy, 8.9f + 1.85f * (1 - Mathf.Abs(s - 4.85f) / 4.85f) + dy, .012f, vagu);
                Kaldlaud(mb, P, nr, -.2f, 8.95f + dy, 4.9f, 11.0f + dy, .22f, .14f, tume); Kaldlaud(mb, P, nr, 4.9f, 11.0f + dy, 9.9f, 8.95f + dy, .22f, .14f, tume);
            }
            var u = (P(1, 0, 0) - P(0, 0, 0)).normalized;
            for (float s = ots ? 10.2f : .5f; s < L - .2f; s += .9f) { var q = P(s, 0, .24f); mb.OBox(new Vector3(q.x, 0, q.z), u, .05f, .24f, q.y + H(s) + dy - .24f, q.y + H(s) + dy - .1f, KC.Krohv6, tume); }   // sarikaotsad
            if (!ots)
                for (int i = 0; i < 8; i++)
                {
                    float s = 1.25f + i * (L - 2.5f) / 7;
                    PikkAken(mb, P, nr, s, 5.6f + dy);
                    if (i == 4) { Plaat(mb, P, nr, s - .8f, s + .8f, .25f + dy, 3.75f + dy, .06f, tume); Plaat(mb, P, nr, s - .65f, s + .65f, .35f + dy, 3.55f + dy, .08f, new Color32(150, 160, 150, 255)); Plaat(mb, P, nr, s - .02f, s + .02f, .35f + dy, 3.55f + dy, .09f, tume); var q = P(s, 0, .4f); mb.OBox(new Vector3(q.x, 0, q.z), u, 1.05f, .4f, q.y + 3.95f + dy, q.y + 4.08f + dy, KC.Krohv6, tume); }
                    else if (i > 0) PikkAken(mb, P, nr, s, 2.4f + dy);
                }
            else
            {
                foreach (var s in new[] { 2.2f, 4.9f, 7.6f }) { PikkAken(mb, P, nr, s, 2.4f + dy); PikkAken(mb, P, nr, s, 5.6f + dy); }
                for (float s = 11.6f; s < L - 1; s += 2.7f) { PikkAken(mb, P, nr, s, 2.4f + dy); PikkAken(mb, P, nr, s, 5.6f + dy); }
            }
        }
        /// kõrge valge T-raamiga aken tumedas piirdes
        void PikkAken(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s, float y)
        {
            var valge = new Color32(176, 173, 164, 255); var tume = Lin(new Color32(74, 70, 60, 255)); var klaas = new Color32(60, 74, 86, 255); const float w = 1.1f, h = 1.9f;
            Plaat(mb, P, nr, s - w * .5f - .12f, s + w * .5f + .12f, y - .14f, y + h + .14f, .045f, tume);
            Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y, y + h, .06f, valge);
            foreach (var x in new[] { s - w * .235f, s + w * .235f }) { Plaat(mb, P, nr, x - w * .18f, x + w * .18f, y + .09f, y + h * .66f, .07f, klaas); Plaat(mb, P, nr, x - w * .18f, x + w * .18f, y + h * .71f, y + h - .09f, .07f, klaas); }
        }
        /// O-335: must terava tipuga raudaed madalal betoonalusel (a → b)
        void Rauaaed(MB mb, Vector2 a, Vector2 b, float y0)
        {
            var betoon = new Color32(150, 148, 140, 255); var must = new Color32(34, 36, 40, 255);
            var A = new Vector3(a.x, y0, a.y); var u = new Vector3(b.x - a.x, 0, b.y - a.y); float L = u.magnitude; u /= L;
            var m = A + u * (L * .5f); var mm = new Vector3(m.x, 0, m.z);
            mb.OBox(mm, u, L * .5f, .12f, y0 - .1f, y0 + .35f, KC.Kai, betoon, 1.2f);
            foreach (var y in new[] { .5f, 1.35f }) mb.OBox(mm, u, L * .5f, .018f, y0 + y, y0 + y + .04f, KC.Krohv6, must);
            for (float t = .1f; t < L; t += .18f) { var p = A + u * t; mb.OBox(new Vector3(p.x, 0, p.z), u, .012f, .012f, y0 + .35f, y0 + 1.55f, KC.Krohv6, must); }
            for (float t = .1f; t < L; t += 2.5f) { var p = A + u * t; mb.OBox(new Vector3(p.x, 0, p.z), u, .035f, .035f, y0 + .35f, y0 + 1.65f, KC.Krohv6, must); }
        }

        /// O-336 beežikashall puitmaja (Lossi tn, foto): laudvooder, kolme ruuduga laiad aknad, varikatusega uks trepiga, lai räästas
        void BeezSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy, float E, bool tanav)
        {
            var vagu = Lin(new Color32(140, 130, 100, 255)); var piire = Lin(new Color32(150, 138, 104, 255)); var tume = Lin(new Color32(86, 80, 66, 255));
            Plaat(mb, P, nr, 0, L, -.1f, .55f + dy, .03f, Lin(new Color32(120, 116, 104, 255)));
            Vood(mb, P, nr, 0, L, .65f + dy, E - .3f + dy, vagu);
            foreach (var p in new[] { .08f, L - .08f }) Plaat(mb, P, nr, p - .08f, p + .08f, .55f + dy, E - .2f + dy, .045f, piire);
            Plaat(mb, P, nr, 0, L, E - .28f + dy, E - .12f + dy, .14f, piire); Plaat(mb, P, nr, 0, L, E - .12f + dy, E + dy, .2f, tume);   // räästalaud ja renn
            float y2 = E - 2.25f + dy, y1 = 1.15f + dy;
            void Aken(float s, float y, float w)
            {
                var valge = new Color32(176, 173, 164, 255); var klaas = new Color32(56, 68, 74, 255); const float h = 1.45f;
                Plaat(mb, P, nr, s - w * .5f - .14f, s + w * .5f + .14f, y - .14f, y + h + .14f, .045f, piire);
                Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y, y + h, .06f, valge);
                for (int i = 0; i < 3; i++) Plaat(mb, P, nr, s - w * .5f + w * i / 3 + .06f, s - w * .5f + w * (i + 1) / 3 - .06f, y + .07f, y + h - .07f, .07f, klaas);
            }
            if (tanav)
            {
                foreach (var s in new[] { 2.3f, 6.2f, 10.0f }) Aken(s, y2, 2.2f);
                Aken(8.8f, y1, 2.2f); Aken(1.2f, y1, 1.6f);
                const float u0 = 4.2f;   // uks
                Plaat(mb, P, nr, u0 - .85f, u0 + .85f, .1f + dy, 3.0f + dy, .05f, tume); Plaat(mb, P, nr, u0 - .5f, u0 + .5f, .5f + dy, 2.75f + dy, .07f, piire);
                Plaat(mb, P, nr, u0 - .3f, u0 + .3f, 1.85f + dy, 2.55f + dy, .08f, new Color32(56, 68, 74, 255)); Plaat(mb, P, nr, u0 - .34f, u0 + .34f, .75f + dy, 1.7f + dy, .08f, Lin(new Color32(140, 140, 132, 255)));
                var t = (P(1, 0, 0) - P(0, 0, 0)).normalized;
                var q = P(u0, 0, .5f); mb.OBox(new Vector3(q.x, 0, q.z), t, 1.15f, .5f, q.y + 3.05f + dy, q.y + 3.17f + dy, KC.Krohv6, tume);
                for (int i = 0; i < 3; i++) { var p = P(u0, 0, .18f + i * .14f); mb.OBox(new Vector3(p.x, 0, p.z), t, .95f, .16f, p.y - .1f + dy, p.y + .48f - i * .17f + dy, KC.Kai, new Color32(140, 136, 126, 255), 1.2f); }
            }
            else foreach (var s in new[] { L * .28f, L * .72f }) { Aken(s, y2, 1.7f); Aken(s, y1, 1.7f); }
        }
        /// O-336 taandega tiib: all aknad varjus, üleval väikeste ruutudega klaasveranda laudrinnatise kohal
        void BeezVeranda(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy, float E)
        {
            var piire = Lin(new Color32(150, 138, 104, 255)); var rinn = Lin(new Color32(132, 120, 100, 255)); var valge = new Color32(176, 173, 164, 255); var klaas = new Color32(56, 68, 74, 255);
            float a = E - 2.0f + dy, b = E - .35f + dy;
            Plaat(mb, P, nr, 0, L, a - 1.0f, a - .05f, .1f, rinn); for (float s = .2f; s < L; s += .24f) Plaat(mb, P, nr, s, s + .025f, a - 1.0f, a - .05f, .112f, piire);
            Plaat(mb, P, nr, 0, L, a - .05f, b + .12f, .09f, piire); Plaat(mb, P, nr, .12f, L - .12f, a + .05f, b, .1f, klaas);
            for (float s = .12f; s <= L - .1f; s += .42f) Plaat(mb, P, nr, s - .025f, s + .025f, a + .05f, b, .11f, valge);
            Plaat(mb, P, nr, .12f, L - .12f, b - .5f, b - .44f, .112f, valge);
            Plaat(mb, P, nr, 0, L, E - .12f + dy, E + dy, .24f, Lin(new Color32(86, 80, 66, 255)));
            Plaat(mb, P, nr, 0, L, .1f + dy, a - 1.0f, .02f, Lin(new Color32(92, 86, 68, 255)));   // varjus alakorrus
            foreach (var s in new[] { L * .3f, L * .72f })
            {
                Plaat(mb, P, nr, s - .6f, s + .6f, 1.05f + dy, 2.45f + dy, .04f, valge); Plaat(mb, P, nr, s - .52f, s + .52f, 1.13f + dy, 2.37f + dy, .05f, klaas);
                Plaat(mb, P, nr, s - .025f, s + .025f, 1.13f + dy, 2.37f + dy, .06f, valge); Plaat(mb, P, nr, s - .52f, s + .52f, 1.95f + dy, 2.0f + dy, .06f, valge);
            }
        }
        /// O-336: püstlippidega puitaed postidega (a → b)
        void Lippaed(MB mb, Vector2 a, Vector2 b, float y0)
        {
            var puit = Lin(new Color32(128, 122, 92, 255));
            var A = new Vector3(a.x, y0, a.y); var u = new Vector3(b.x - a.x, 0, b.y - a.y); float L = u.magnitude; u /= L;
            var m = A + u * (L * .5f); var mm = new Vector3(m.x, 0, m.z);
            foreach (var y in new[] { .28f, .98f }) mb.OBox(mm, u, L * .5f, .025f, y0 + y, y0 + y + .08f, KC.Krohv6, puit);
            for (float t = .08f; t < L; t += .16f) { var p = A + u * t; mb.OBox(new Vector3(p.x, 0, p.z), u, .035f, .015f, y0 + .12f, y0 + 1.18f, KC.Krohv6, puit); }
            for (float t = 0; t <= L + .01f; t += L / Mathf.Max(1, Mathf.Round(L / 2.4f))) { var p = A + u * Mathf.Min(t, L); mb.OBox(new Vector3(p.x, 0, p.z), u, .08f, .08f, y0 - .1f, y0 + 1.34f, KC.Krohv6, puit); }
        }

        /// O-337 pruun puitmaja (Lossi tn, foto): püstliistud, heledad piirded, edelaviilul rombaken, sildiga aken; tänavaküljel uks ja aknad
        void PruunSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy, bool viil)
        {
            var liist = Lin(new Color32(92, 54, 46, 255)); var piire = Lin(new Color32(150, 128, 112, 255)); var valge = new Color32(176, 173, 164, 255); var klaas = new Color32(60, 74, 86, 255); var silt = Lin(new Color32(214, 208, 190, 255));
            Plaat(mb, P, nr, 0, L, -.1f, .45f + dy, .03f, Lin(new Color32(130, 124, 112, 255)));
            void Aken(float s, float y, float w, float h) { Plaat(mb, P, nr, s - w * .5f - .1f, s + w * .5f + .1f, y - .1f, y + h + .1f, .045f, piire); Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y, y + h, .06f, valge); foreach (var x in new[] { s - w * .24f, s + w * .24f }) Plaat(mb, P, nr, x - w * .19f, x + w * .19f, y + .07f, y + h - .07f, .07f, klaas); Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y + h * .62f, y + h * .62f + .06f, .08f, valge); }
            void Uks(float s) { Plaat(mb, P, nr, s - .62f, s + .62f, .1f + dy, 2.65f + dy, .045f, piire); Plaat(mb, P, nr, s - .5f, s + .5f, .15f + dy, 2.5f + dy, .06f, Lin(new Color32(130, 70, 48, 255))); Plaat(mb, P, nr, s - .015f, s + .015f, .15f + dy, 2.5f + dy, .07f, liist); }
            if (viil)
            {
                for (float s = .25f; s < L; s += .3f) Plaat(mb, P, nr, s, s + .03f, .45f + dy, 3.1f + dy, .012f, liist);
                Plaat(mb, P, nr, 0, L, 3.1f + dy, 3.28f + dy, .09f, liist);
                foreach (var p in new[] { .1f, 9.6f, L - .1f }) Plaat(mb, P, nr, p - .09f, p + .09f, .45f + dy, 3.1f + dy, .05f, liist);
                Kaldlaud(mb, P, nr, -.15f, 3.9f + dy, 4.7f, 8.15f + dy, .2f, .14f, piire); Kaldlaud(mb, P, nr, 4.7f, 8.15f + dy, 9.85f, 3.3f + dy, .2f, .14f, piire);
                var c = P(3.9f, 4.95f + dy, .05f); var t = (P(1, 0, 0) - P(0, 0, 0)).normalized;
                foreach (var (r_, off, col) in new[] { (.46f, .0f, piire), (.3f, .02f, klaas) }) { var o = nr * off; mb.Quad(c - t * r_ + o, c - Vector3.up * r_ + o, c + t * r_ + o, c + Vector3.up * r_ + o, nr, KC.Krohv6, col); }
                Aken(5.9f, 4.35f + dy, .95f, 1.25f); Aken(5.0f, 1.0f + dy, 1.1f, 1.45f);
                Plaat(mb, P, nr, 4.1f, 5.9f, 2.6f + dy, 3.02f + dy, .1f, silt);
                Aken(10.8f, 1.1f + dy, .8f, 1.1f);
            }
            else
            {
                for (float s = .15f; s < L; s += 2.45f) Plaat(mb, P, nr, s - .1f, s + .1f, .45f + dy, 3.6f + dy, .05f, liist);
                for (float y = .6f; y < 3.5f; y += .24f) Plaat(mb, P, nr, 0, L, y + dy, y + .022f + dy, .012f, liist);
                Plaat(mb, P, nr, 0, L, 3.6f + dy, 3.82f + dy, .16f, piire);
                foreach (var s in new[] { 1.6f, 4.1f, 6.6f, 9.1f }) Aken(s, 1.15f + dy, 1.0f, 1.5f);
                Uks(L - 2.0f); Plaat(mb, P, nr, L - 2.55f, L - 1.45f, 2.75f + dy, 3.3f + dy, .1f, silt);
            }
        }
        /// O-337: paekivist väravapostid ja tume puitvärav (a → b)
        void Kivivarav(MB mb, Vector2 a, Vector2 b, float y0)
        {
            var kivi = new Color32(160, 156, 144, 255); var puit = Lin(new Color32(84, 52, 42, 255));
            var A = new Vector3(a.x, y0, a.y); var u = new Vector3(b.x - a.x, 0, b.y - a.y); float L = u.magnitude; u /= L;
            foreach (var t in new[] { .35f, L * .45f, L * .66f, L - .35f }) { var p = A + u * t; var p0 = new Vector3(p.x, 0, p.z); mb.OBox(p0, u, .3f, .3f, y0 - .1f, y0 + 2.1f, KC.Kai, kivi, 1.2f); mb.OBox(p0, u, .37f, .37f, y0 + 2.1f, y0 + 2.22f, KC.Kai, kivi, 1.2f); }
            foreach (var (t0, t1) in new[] { (.65f, L * .45f - .3f), (L * .45f + .3f, L * .66f - .3f), (L * .66f + .3f, L - .65f) })
            {
                var m = A + u * ((t0 + t1) * .5f); if (t1 - t0 < .2f) continue; mb.OBox(new Vector3(m.x, 0, m.z), u, (t1 - t0) * .5f, .03f, y0 + .1f, y0 + 1.75f, KC.Puit, puit, 2);
            }
        }

        /// O-339 roosa klassitsistlik maja: kaks korrust, keskel pilastrite ja viiluga osa, ümaraken, pruun uks ja rõduuks, sepislaternahoidjad
        void KohusSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy)
        {
            var kivi = Lin(new Color32(176, 168, 148, 255)); var tume = Lin(new Color32(140, 134, 120, 255)); var valge = new Color32(176, 173, 164, 255); var klaas = new Color32(56, 68, 74, 255);
            var uks = Lin(new Color32(128, 72, 46, 255)); var must = new Color32(36, 36, 40, 255); var toru = Lin(new Color32(120, 126, 130, 255));
            Plaat(mb, P, nr, 0, L, -.1f, .6f + dy, .06f, tume);                                                    // sokkel
            Plaat(mb, P, nr, 0, L, 6.25f + dy, 6.45f + dy, .1f, kivi); Plaat(mb, P, nr, 0, L, 6.45f + dy, 6.72f + dy, .2f, kivi);   // karniis
            void Aken(float s, float y)
            {
                const float w = 1.15f, h = 1.75f;
                Plaat(mb, P, nr, s - w * .5f - .18f, s + w * .5f + .18f, y - .18f, y + h + .2f, .05f, kivi);
                Plaat(mb, P, nr, s - w * .5f - .26f, s + w * .5f + .26f, y - .26f, y - .18f, .14f, kivi);
                Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y, y + h, .065f, valge);
                foreach (var x in new[] { s - w * .235f, s + w * .235f }) for (int i = 0; i < 3; i++) Plaat(mb, P, nr, x - w * .19f, x + w * .19f, y + .07f + i * h * .32f, y + .02f + (i + 1) * h * .32f, .075f, klaas);
            }
            foreach (var s in new[] { 2.6f, 5.0f, 7.4f, 22.9f, 26.0f, 29.1f }) if (s < L - .8f) { Aken(s, 1.3f + dy); Aken(s, 4.0f + dy); }
            const float K0 = 9.1f, K1 = 20.6f, C = 14.85f;
            foreach (var p in new[] { K0 + .35f, K0 + 1.05f, C - 1.8f, C + 1.8f, K1 - 1.05f, K1 - .35f })
            {
                Plaat(mb, P, nr, p - .27f, p + .27f, .6f + dy, 6.25f + dy, .11f, kivi);
                Plaat(mb, P, nr, p - .34f, p + .34f, 5.95f + dy, 6.25f + dy, .15f, kivi); Plaat(mb, P, nr, p - .34f, p + .34f, .6f + dy, 1.15f + dy, .15f, tume);
            }
            foreach (var s in new[] { C - 3.55f, C + 3.55f }) { Aken(s, 1.3f + dy); Aken(s, 4.0f + dy); }
            // uks ja rõduuks
            Plaat(mb, P, nr, C - 1.0f, C + 1.0f, 0, 3.15f + dy, .12f, kivi); Plaat(mb, P, nr, C - .72f, C + .72f, .15f + dy, 2.9f + dy, .14f, uks); Plaat(mb, P, nr, C - .02f, C + .02f, .15f + dy, 2.9f + dy, .15f, must);
            foreach (var x in new[] { C - .6f, C + .12f }) foreach (var y in new[] { .35f, 1.2f, 2.05f }) Plaat(mb, P, nr, x, x + .48f, y + dy, y + .65f + dy, .15f, Lin(new Color32(108, 60, 38, 255)));
            Plaat(mb, P, nr, C - .82f, C + .82f, 3.35f + dy, 6.15f + dy, .12f, kivi); Plaat(mb, P, nr, C - .62f, C + .62f, 3.5f + dy, 6.0f + dy, .13f, uks);
            foreach (var x in new[] { C - .5f, C + .06f }) { Plaat(mb, P, nr, x, x + .44f, 4.3f + dy, 5.2f + dy, .14f, klaas); Plaat(mb, P, nr, x, x + .44f, 5.35f + dy, 5.92f + dy, .14f, klaas); }
            foreach (var s in new[] { C - 1.25f, C + 1.25f }) { var q = P(s, 0, .4f); var t = (P(1, 0, 0) - P(0, 0, 0)).normalized; mb.OBox(q, nr, .28f, .025f, q.y + 3.55f + dy, q.y + 3.61f + dy, KC.Krohv6, must); mb.OBox(q, t, .03f, .03f, q.y + 3.0f + dy, q.y + 3.6f + dy, KC.Krohv6, must); Kaldlaud(mb, P, nr, s - .02f, 3.0f + dy, s + .02f, 3.02f + dy, .06f, .16f, must); }
            // viil: servakarniisid ja ümaraken
            Kaldlaud(mb, P, nr, K0 - .2f, 6.95f + dy, 15.5f, 10.5f + dy, .28f, .16f, kivi); Kaldlaud(mb, P, nr, 15.5f, 10.5f + dy, K1 + .2f, 7.3f + dy, .28f, .16f, kivi);
            var c = P(15.2f, 8.4f + dy, .05f); var tt = (P(1, 0, 0) - P(0, 0, 0)).normalized;
            void Ketas(float r_, float off, Color32 col) { var o = nr * off; for (int i = 0; i < 16; i++) { float a0 = i * Mathf.PI / 8, a1 = a0 + Mathf.PI / 8; mb.Tri(c + o, c + o + tt * (Mathf.Cos(a0) * r_) + Vector3.up * (Mathf.Sin(a0) * r_), c + o + tt * (Mathf.Cos(a1) * r_) + Vector3.up * (Mathf.Sin(a1) * r_), nr, KC.Krohv6, col); } }
            Ketas(.82f, 0, kivi); Ketas(.66f, .012f, valge); Ketas(.56f, .024f, klaas);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 8; var d = tt * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a); var n2 = Vector3.Cross(d, nr).normalized * .022f; var o = c + nr * .036f; mb.Quad(o - d * .56f - n2, o + d * .56f - n2, o + d * .56f + n2, o - d * .56f + n2, nr, KC.Krohv6, valge); }
            Ketas(.13f, .048f, valge);
            // väike uks vasakus otsas ja vihmaveetorud
            Plaat(mb, P, nr, .45f, 1.55f, 0, 2.55f + dy, .07f, kivi); Plaat(mb, P, nr, .58f, 1.42f, .15f + dy, 2.4f + dy, .085f, uks);
            foreach (var s in new[] { .15f, K0 - .15f, L - .15f }) Plaat(mb, P, nr, s - .055f, s + .055f, .3f, 6.5f + dy, .24f, toru);
        }

        /// O-340 aprikoosikarva maja: valgete piiretega aknad lukukiviga, paekivisokkel, valge räästakarniis; tänavaküljel uks lipuga
        void AprikoosSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy, bool uksega)
        {
            var valge = new Color32(184, 182, 174, 255); var raam = Lin(new Color32(150, 146, 136, 255)); var klaas = new Color32(56, 68, 74, 255); var kivi = Lin(new Color32(158, 154, 142, 255)); var vuuk = Lin(new Color32(120, 116, 106, 255));
            Plaat(mb, P, nr, 0, L, -.1f, 1.0f + dy, .05f, kivi); Plaat(mb, P, nr, 0, L, .48f + dy, .5f + dy, .056f, vuuk); Plaat(mb, P, nr, 0, L, .98f + dy, 1.06f + dy, .09f, kivi);
            for (float s = .8f; s < L; s += 1.6f) Plaat(mb, P, nr, s, s + .02f, -.1f, .48f + dy, .056f, vuuk);
            Plaat(mb, P, nr, 0, L, 7.95f + dy, 8.2f + dy, .1f, valge); Plaat(mb, P, nr, 0, L, 8.2f + dy, 8.55f + dy, .24f, valge);
            int n = Mathf.Max(1, Mathf.RoundToInt((L - 3.0f) / 3.05f)) + 1; float samm = (L - 3.0f) / (n - 1);
            for (int i = 0; i < n; i++)
            {
                float s = 1.5f + i * samm;
                foreach (var y in new[] { 1.9f + dy, 5.2f + dy })
                {
                    if (uksega && i == 0 && y < 4) continue; const float w = 1.2f, h = 1.95f;
                    Plaat(mb, P, nr, s - w * .5f - .17f, s + w * .5f + .17f, y - .14f, y + h + .17f, .05f, valge);
                    Plaat(mb, P, nr, s - .13f, s + .13f, y + h + .1f, y + h + .34f, .09f, valge);
                    Plaat(mb, P, nr, s - w * .5f - .26f, s + w * .5f + .26f, y - .23f, y - .13f, .14f, valge);
                    Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y, y + h, .065f, raam);
                    foreach (var x in new[] { s - w * .235f, s + w * .235f }) { Plaat(mb, P, nr, x - w * .19f, x + w * .19f, y + .08f, y + h * .34f, .075f, klaas); Plaat(mb, P, nr, x - w * .19f, x + w * .19f, y + h * .38f, y + h * .66f, .075f, klaas); Plaat(mb, P, nr, x - w * .19f, x + w * .19f, y + h * .72f, y + h - .08f, .075f, klaas); }
                }
            }
            if (!uksega) return;
            var uks = Lin(new Color32(92, 76, 58, 255));
            Plaat(mb, P, nr, .7f, 2.3f, 0, 3.95f + dy, .1f, valge); Plaat(mb, P, nr, .55f, 2.45f, 3.95f + dy, 4.12f + dy, .2f, valge);
            Plaat(mb, P, nr, .92f, 2.08f, .2f + dy, 3.75f + dy, .12f, uks); Plaat(mb, P, nr, 1.49f, 1.51f, .2f + dy, 2.85f + dy, .13f, vuuk); Plaat(mb, P, nr, 1.05f, 1.95f, 3.0f + dy, 3.62f + dy, .13f, klaas);
            // lipp vardal ukse kõrval
            var t = (P(1, 0, 0) - P(0, 0, 0)).normalized; var a = P(2.9f, 4.3f + dy, .06f); var tip = a + nr * 1.25f + Vector3.up * .95f; var varb = (tip - a).normalized;
            var sd = Vector3.Cross(varb, t).normalized * .022f; mb.Quad(a - sd, tip - sd, tip + sd, a + sd, t, KC.Krohv6, valge); mb.Quad(a + sd, tip + sd, tip - sd, a - sd, -t, KC.Krohv6, valge);
            var v0 = tip - varb * .06f; var v1 = a + (tip - a) * .42f; int k = 0;
            foreach (var col in new[] { new Color32(0, 92, 170, 255), new Color32(16, 16, 18, 255), new Color32(190, 190, 186, 255) })
            {
                Vector3 d0 = Vector3.down * (.24f * k), d1 = Vector3.down * (.24f * (k + 1));
                mb.Quad(v1 + d1, v0 + d1, v0 + d0, v1 + d0, t, KC.Krohv6, col); mb.Quad(v1 + d0, v0 + d0, v0 + d1, v1 + d1, -t, KC.Krohv6, col); k++;
            }
        }

        /// O-341 Nikolai kiriku paemüür (a → b): neli rida ebaühtlasi paekive ja katteplaat
        void Paemuur(MB mb, Vector2 a, Vector2 b, float y0)
        {
            var A = new Vector3(a.x, 0, a.y); var u = new Vector3(b.x - a.x, 0, b.y - a.y); float L = u.magnitude; u /= L; var m = A + u * (L * .5f);
            mb.OBox(m, u, L * .5f, .24f, y0 - .15f, y0 + 1.33f, KC.Krohv6, Lin(new Color32(124, 118, 106, 255)));
            mb.OBox(m, u, L * .5f, .32f, y0 + 1.33f, y0 + 1.45f, KC.Krohv6, Lin(new Color32(170, 166, 152, 255)));
            var kivid = new[] { Lin(new Color32(160, 154, 140, 255)), Lin(new Color32(143, 138, 126, 255)), Lin(new Color32(174, 167, 150, 255)), Lin(new Color32(150, 147, 138, 255)) };
            var side = Vector3.Cross(Vector3.up, u).normalized;
            foreach (var nr in new[] { side, -side })
            {
                var r = -Vector3.Cross(Vector3.up, nr).normalized; var O = Vector3.Dot(u, r) > 0 ? A : A + u * L;
                System.Func<float, float, float, Vector3> P = (s, y, off) => O + r * s + Vector3.up * y + nr * off;
                for (int rida = 0; rida < 4; rida++)
                {
                    float s = .02f; int k = rida * 3;
                    while (s < L - .1f)
                    {
                        float w = .24f + (k * 37 + rida * 11) % 7 * .065f, t = Mathf.Min(L - .02f, s + w); float yy = y0 + .02f + rida * .325f + (k * 5 % 3) * .014f;
                        Plaat(mb, P, nr, s, t, yy, yy + .29f - (k * 3 % 4) * .022f, .25f, kivid[(k * 7 + rida) % 4]); s = t + .035f; k++;
                    }
                }
            }
        }
        /// O-341 kirikuaia värav: sile kiviportaal (8 m) kaarava, jalgvärava, niši, karniisi ja madala viiluga
        void KaarVarav(MB mb, Vector2 a, Vector2 b, float y0)
        {
            var kivi = Lin(new Color32(182, 176, 160, 255)); var serv = Lin(new Color32(204, 198, 182, 255)); var vari = Lin(new Color32(120, 114, 102, 255)); var must = new Color32(36, 38, 42, 255);
            var A = new Vector3(a.x, 0, a.y); var u = new Vector3(b.x - a.x, 0, b.y - a.y).normalized;   // a = lõunaots (tänavalt vasakul)
            var tanav = new Vector3(.902f, 0, -.432f); var sisse = -tanav;
            void Kast(float s0, float s1, float ya, float yb, float hw, Color32 c) { mb.OBox(A + u * ((s0 + s1) * .5f), u, (s1 - s0) * .5f, hw, y0 + ya, y0 + yb, KC.Krohv6, c); }
            Kast(0, 2.25f, -.15f, 3.2f, .4f, kivi); Kast(4.95f, 5.9f, -.15f, 3.2f, .4f, kivi); Kast(7.0f, 8.0f, -.15f, 3.2f, .4f, kivi); Kast(5.9f, 7.0f, 2.25f, 3.2f, .4f, kivi); Kast(5.85f, 7.05f, 2.25f, 2.4f, .45f, serv);
            const int N = 12; const float kesk = 3.6f, pool = 1.35f;
            for (int i = 0; i < N; i++) { float s0 = kesk - pool + 2 * pool * i / N, s1 = kesk - pool + 2 * pool * (i + 1) / N, x = ((s0 + s1) * .5f - kesk) / pool; float y = 2.05f + Mathf.Sqrt(Mathf.Max(0, 1 - x * x)) * .9f; Kast(s0, s1, y, 3.2f, .4f, kivi); Kast(s0, s1, y, y + .14f, .44f, serv); }
            foreach (var s in new[] { 0f, 1.8f, 4.98f, 7.55f }) { Kast(s, s + .45f, -.15f, 3.2f, .47f, serv); Kast(s - .03f, s + .48f, -.15f, .4f, .52f, vari); Kast(s - .03f, s + .48f, 2.95f, 3.2f, .52f, serv); }
            Kast(-.15f, 8.15f, 3.2f, 3.3f, .52f, vari); Kast(-.25f, 8.25f, 3.3f, 3.45f, .62f, serv);
            Kast(1.6f, 5.6f, 3.45f, 3.9f, .42f, kivi); for (int i = 0; i < 4; i++) { float h = 1.85f - i * .45f; Kast(kesk - h, kesk + h, 3.9f + i * .11f, 4.01f + i * .11f, .46f, i == 3 ? serv : kivi); }
            var r = -Vector3.Cross(Vector3.up, tanav).normalized; System.Func<float, float, float, Vector3> P = (s, y, off) => A + r * s + Vector3.up * (y0 + y) + tanav * off;
            Plaat(mb, P, tanav, .7f, 1.55f, .95f, 2.15f, .412f, vari); Plaat(mb, P, tanav, .85f, 1.4f, 2.15f, 2.4f, .412f, vari);
            foreach (var t in new[] { kesk - pool + .04f, kesk + pool - .04f })
            {
                for (float s = .45f; s < pool + .4f; s += .2f) mb.OBox(A + u * t + sisse * s, sisse, .015f, .015f, y0 + .08f, y0 + 2.1f, KC.Krohv6, must);
                foreach (var y in new[] { .28f, 1.85f }) mb.OBox(A + u * t + sisse * (.45f + pool * .5f), sisse, pool * .5f, .018f, y0 + y, y0 + y + .05f, KC.Krohv6, must);
            }
        }

        /// O-342 kohviku valge terrassiaed: postid, kaks latti, ristid ja punaste õitega lillekastid
        void TerrassiAed(MB mb, Vector2 a, Vector2 b, float y0)
        {
            var valge = Lin(new Color32(226, 224, 214, 255)); var leht = Lin(new Color32(86, 132, 62, 255)); var puna = Lin(new Color32(196, 46, 58, 255)); var roosa = Lin(new Color32(214, 104, 140, 255));
            var A = new Vector3(a.x, 0, a.y); var u = new Vector3(b.x - a.x, 0, b.y - a.y); float L = u.magnitude; u /= L; int n = Mathf.Max(1, Mathf.RoundToInt(L / 1.3f)); float samm = L / n;
            for (int i = 0; i <= n; i++) mb.OBox(A + u * (i * samm), u, .045f, .045f, y0, y0 + .98f, KC.Krohv6, valge);
            var m = A + u * (L * .5f);
            foreach (var y in new[] { .14f, .72f }) mb.OBox(m, u, L * .5f, .022f, y0 + y, y0 + y + .06f, KC.Krohv6, valge);
            var nr = Vector3.Cross(Vector3.up, u).normalized;
            for (int i = 0; i < n; i++)
            {
                var p = A + u * (i * samm) + Vector3.up * y0; var q = p + u * samm;
                foreach (var s in new[] { nr * .012f, -nr * .012f })
                {
                    var t = u * .035f; var v = s.sqrMagnitude > 0 ? s.normalized : nr; bool e = Vector3.Dot(v, nr) > 0;
                    void Latt(Vector3 x, Vector3 y) { if (e) mb.Quad(x - t + s, x + t + s, y + t + s, y - t + s, v, KC.Krohv6, valge); else mb.Quad(x + t + s, x - t + s, y - t + s, y + t + s, v, KC.Krohv6, valge); }
                    Latt(p + Vector3.up * .2f, q + Vector3.up * .72f); Latt(q + Vector3.up * .2f, p + Vector3.up * .72f);
                }
                var c = A + u * ((i + .5f) * samm);
                mb.OBox(c, u, samm * .42f, .11f, y0 + .78f, y0 + .98f, KC.Krohv6, valge);
                for (int j = 0; j < 5; j++) { var o = c + u * ((j - 2) * samm * .16f) + Vector3.up * (y0 + 1.02f + (j % 2) * .04f); mb.Lump(o, new Vector3(.12f, .08f, .12f), 5, KC.Krohv6, j % 2 == 0 ? (i % 3 == 0 ? roosa : puna) : leht, i * 7 + j); }
            }
        }

        /// O-342 galeriimaja tänavakülg: vaateaknad ja uks all, karniis, silt, üleval klaasveranda piirdega
        void GaleriiSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy, float H)
        {
            var valge = new Color32(186, 186, 180, 255); var raam = Lin(new Color32(120, 128, 128, 255)); var klaas = new Color32(56, 70, 78, 255); var sokkel = Lin(new Color32(150, 146, 136, 255)); var uks = Lin(new Color32(110, 62, 52, 255));
            Plaat(mb, P, nr, 0, L, -.1f, .45f + dy, .04f, sokkel);
            int n = Mathf.Max(1, Mathf.RoundToInt(L / 3.1f)); float samm = L / n;
            for (int i = 0; i < n; i++)
            {
                float s = (i + .5f) * samm; bool u = i == n / 2; float w = u ? .7f : Mathf.Min(1.15f, samm * .4f), y0 = u ? .05f : .75f;
                Plaat(mb, P, nr, s - w - .1f, s + w + .1f, y0 - .1f + dy, 2.85f + dy, .05f, raam);
                Plaat(mb, P, nr, s - w, s + w, y0 + dy, 2.75f + dy, .065f, u ? uks : klaas);
                if (u) Plaat(mb, P, nr, s - w * .6f, s + w * .6f, 1.4f + dy, 2.5f + dy, .075f, klaas);
                else { foreach (var x in new[] { s - w / 3, s + w / 3 }) Plaat(mb, P, nr, x - .03f, x + .03f, y0 + dy, 2.75f + dy, .075f, valge); Plaat(mb, P, nr, s - w, s + w, 2.2f + dy, 2.27f + dy, .075f, valge); }
            }
            if (H < 5.2f) return;
            Plaat(mb, P, nr, 0, L, 3.55f + dy, 3.75f + dy, .2f, valge);
            float top = Mathf.Min(H - .25f, 6.1f) + dy;
            Plaat(mb, P, nr, .25f, L - .25f, 3.95f + dy, top, .05f, klaas);
            for (float s = .25f; s <= L - .2f; s += (L - .5f) / Mathf.Max(1, Mathf.RoundToInt((L - .5f) / 1.15f))) Plaat(mb, P, nr, s - .04f, s + .04f, 3.95f + dy, top, .065f, valge);
            Plaat(mb, P, nr, 0, L, top, top + .18f, .22f, valge);
            Plaat(mb, P, nr, 0, L, 4.62f + dy, 4.69f + dy, .2f, raam); for (float s = .1f; s < L; s += .32f) Plaat(mb, P, nr, s, s + .035f, 3.75f + dy, 4.64f + dy, .19f, raam);
        }

        /// O-343 sammastega roosa maja: nurgakvaadrid, valge karniis, aknad; tänaval portaaluks, portikus nelja sambaga, rõdu lillekastidega ja viil
        void SambaSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy, bool tanav)
        {
            var valge = new Color32(186, 184, 176, 255); var hall = Lin(new Color32(176, 172, 160, 255)); var sokkel = Lin(new Color32(142, 138, 128, 255)); var klaas = new Color32(56, 68, 74, 255);
            var uks = Lin(new Color32(214, 210, 200, 255)); var must = new Color32(36, 38, 42, 255); var t = (P(1, 0, 0) - P(0, 0, 0)).normalized;
            Plaat(mb, P, nr, 0, L, -.1f, .5f + dy, .04f, sokkel);
            Plaat(mb, P, nr, 0, L, 6.55f + dy, 6.75f + dy, .1f, valge); Plaat(mb, P, nr, 0, L, 6.75f + dy, 7.05f + dy, .22f, valge);
            for (int i = 0; i < 12; i++) { float y = .5f + i * .5f + dy, w = i % 2 == 0 ? .62f : .42f; Plaat(mb, P, nr, 0, w, y + .03f, y + .47f, .06f, hall); Plaat(mb, P, nr, L - w, L, y + .03f, y + .47f, .06f, hall); }
            void Aken(float s, float y, float h)
            {
                const float w = 1.05f;
                Plaat(mb, P, nr, s - w * .5f - .15f, s + w * .5f + .15f, y - .14f, y + h + .16f, .05f, hall); Plaat(mb, P, nr, s - w * .5f - .2f, s + w * .5f + .2f, y - .22f, y - .14f, .13f, valge);
                Plaat(mb, P, nr, s - w * .5f, s + w * .5f, y, y + h, .065f, valge);
                foreach (var x in new[] { s - w * .235f, s + w * .235f }) for (int i = 0; i < 3; i++) Plaat(mb, P, nr, x - w * .19f, x + w * .19f, y + .07f + i * h * .32f, y + .02f + (i + 1) * h * .32f, .075f, klaas);
            }
            if (!tanav)
            {
                int n = Mathf.Max(2, Mathf.RoundToInt(L / 2.6f)); for (int i = 0; i < n; i++) { float s = (i + .5f) * L / n; Aken(s, 4.2f + dy, 1.7f); Aken(s, 1.3f + dy, 1.6f); }
                return;
            }
            const float K0 = 7.0f, K1 = 14.3f, C = 10.65f;
            foreach (var s in new[] { 2.2f, 4.9f }) Aken(s, 4.2f + dy, 1.7f); Aken(4.9f, 1.3f + dy, 1.6f);
            for (float s = 16.0f; s < L - 1.1f; s += 2.35f) { Aken(s, 4.2f + dy, 1.7f); Aken(s, 1.3f + dy, 1.6f); }
            // portaaluks lõunaotsas
            Plaat(mb, P, nr, 1.35f, 3.05f, 0, 3.35f + dy, .09f, valge); Plaat(mb, P, nr, 1.2f, 3.2f, 3.35f + dy, 3.6f + dy, .28f, valge); Plaat(mb, P, nr, 1.6f, 2.8f, .15f + dy, 3.0f + dy, .11f, uks); Plaat(mb, P, nr, 2.19f, 2.21f, .15f + dy, 3.0f + dy, .12f, sokkel);
            // portikus
            Plaat(mb, P, nr, C - .75f, C + .75f, 0, 3.0f + dy, .07f, valge); Plaat(mb, P, nr, C - .55f, C + .55f, .15f + dy, 2.8f + dy, .085f, uks); Plaat(mb, P, nr, C - .01f, C + .01f, .15f + dy, 2.8f + dy, .095f, sokkel);
            Aken(C, 3.75f + dy, 2.2f);
            foreach (var s in new[] { C - 2.35f, C + 2.35f }) { Aken(s, 4.2f + dy, 1.7f); Aken(s, 1.3f + dy, 1.6f); }
            foreach (var s in new[] { K0 + .3f, C - 1.35f, C + 1.35f, K1 - .3f })
            {
                var p = P(s, 0, .34f); float g = p.y;
                mb.OBox(new Vector3(p.x, 0, p.z), t, .3f, .3f, g - .1f, g + .55f + dy, KC.Krohv6, sokkel);
                mb.Cyl(new Vector3(p.x, g + .55f + dy, p.z), .2f, 5.7f, 8, KC.Krohv6, valge);
                mb.OBox(new Vector3(p.x, 0, p.z), t, .29f, .29f, g + 6.25f + dy, g + 6.55f + dy, KC.Krohv6, valge);
            }
            Plaat(mb, P, nr, K0, K1, 6.3f + dy, 6.75f + dy, .6f, valge);
            // rõdu keskel
            { var m = P(C, 0, .45f); float g = m.y; mb.OBox(new Vector3(m.x, 0, m.z), t, 1.2f, .45f, g + 3.45f + dy, g + 3.62f + dy, KC.Krohv6, valge);
              for (float s = C - 1.15f; s <= C + 1.16f; s += .18f) { var q = P(s, 0, .87f); mb.OBox(new Vector3(q.x, 0, q.z), t, .012f, .012f, q.y + 3.62f + dy, q.y + 4.55f + dy, KC.Krohv6, must); }
              var r = P(C, 0, .87f); mb.OBox(new Vector3(r.x, 0, r.z), t, 1.2f, .022f, r.y + 4.55f + dy, r.y + 4.6f + dy, KC.Krohv6, must);
              for (int i = 0; i < 9; i++) mb.Lump(P(C - 1.0f + i * .25f, 4.66f + dy, .93f), new Vector3(.14f, .11f, .14f), 5, KC.Krohv6, i % 3 == 1 ? Lin(new Color32(86, 132, 62, 255)) : Lin(new Color32(200, 52, 70, 255)), i + 3); }
            // viil poolringaknaga
            mb.Tri(P(K0, 7.05f + dy, .05f), P(K1, 7.05f + dy, .05f), P(C, 9.55f + dy, .05f), nr, KC.Krohv6, HELEROOSA);
            Kaldlaud(mb, P, nr, K0 - .15f, 7.0f + dy, C, 9.6f + dy, .24f, .22f, valge); Kaldlaud(mb, P, nr, C, 9.6f + dy, K1 + .15f, 7.0f + dy, .24f, .22f, valge);
            var c = P(C, 7.55f + dy, .06f);
            void Poolketas(float r_, float off, Color32 col) { var o = nr * off; for (int i = 0; i < 8; i++) { float a0 = i * Mathf.PI / 8, a1 = a0 + Mathf.PI / 8; mb.Tri(c + o, c + o + t * (Mathf.Cos(a0) * r_) + Vector3.up * (Mathf.Sin(a0) * r_), c + o + t * (Mathf.Cos(a1) * r_) + Vector3.up * (Mathf.Sin(a1) * r_), nr, KC.Krohv6, col); } }
            Poolketas(.85f, 0, valge); Poolketas(.66f, .012f, klaas);
            for (int i = 1; i < 4; i++) { float a = i * Mathf.PI / 4; var d = t * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a); var n2 = Vector3.Cross(d, nr).normalized * .022f; var o = c + nr * .024f; mb.Quad(o - n2, o + d * .66f - n2, o + d * .66f + n2, o + n2, nr, KC.Krohv6, valge); }
        }

        /// O-344 valge viiluga maja: sinakasroheline uks, kaks akent varikatusega, poolringaken, sepissilt viinamarjadega, kaks kohvilauda
        void VinoSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy)
        {
            var valge = new Color32(186, 184, 176, 255); var sokkel = Lin(new Color32(168, 164, 154, 255)); var klaas = new Color32(56, 68, 74, 255); var uks = Lin(new Color32(92, 138, 138, 255)); var tume = Lin(new Color32(70, 104, 106, 255));
            var riie = Lin(new Color32(150, 160, 170, 255)); var must = new Color32(36, 36, 40, 255); var t = (P(1, 0, 0) - P(0, 0, 0)).normalized; float C = L * .5f;
            Plaat(mb, P, nr, 0, L, -.1f, .35f + dy, .04f, sokkel);
            Plaat(mb, P, nr, C - .72f, C + .72f, 0, 2.65f + dy, .06f, valge); Plaat(mb, P, nr, C - .55f, C + .55f, .1f + dy, 2.45f + dy, .075f, uks);
            foreach (var y in new[] { .25f, 1.05f, 1.85f }) foreach (var x in new[] { C - .46f, C + .06f }) Plaat(mb, P, nr, x, x + .4f, y + dy, y + .55f + dy, .085f, tume);
            foreach (var s in new[] { C - 2.25f, C + 2.25f })
            {
                Plaat(mb, P, nr, s - .66f, s + .66f, .9f + dy, 2.4f + dy, .05f, valge); Plaat(mb, P, nr, s - .54f, s + .54f, 1.0f + dy, 2.3f + dy, .065f, klaas);
                Plaat(mb, P, nr, s - .025f, s + .025f, 1.0f + dy, 2.3f + dy, .075f, valge); Plaat(mb, P, nr, s - .54f, s + .54f, 1.8f + dy, 1.86f + dy, .075f, valge);
                Plaat(mb, P, nr, s - .72f, s + .72f, .8f + dy, .9f + dy, .14f, sokkel);
                var a = P(s - .85f, 2.75f + dy, .05f); var b = P(s + .85f, 2.75f + dy, .05f); var c = P(s + .85f, 2.45f + dy, .6f); var d = P(s - .85f, 2.45f + dy, .6f);
                var up = (nr * .3f + Vector3.up * .55f).normalized; mb.Tri(a, b, c, up, KC.Krohv6, riie); mb.Tri(a, c, d, up, KC.Krohv6, riie); mb.Tri(a, c, b, -up, KC.Krohv6, riie); mb.Tri(a, d, c, -up, KC.Krohv6, riie);
            }
            var k = P(C, 3.75f + dy, .06f);
            void Poolketas(float r_, float off, Color32 col) { var o = nr * off; for (int i = 0; i < 8; i++) { float a0 = i * Mathf.PI / 8, a1 = a0 + Mathf.PI / 8; mb.Tri(k + o, k + o + t * (Mathf.Cos(a0) * r_) + Vector3.up * (Mathf.Sin(a0) * r_ * .8f), k + o + t * (Mathf.Cos(a1) * r_) + Vector3.up * (Mathf.Sin(a1) * r_ * .8f), nr, KC.Krohv6, col); } }
            Poolketas(.92f, 0, valge); Poolketas(.76f, .012f, klaas);
            for (int i = 1; i < 4; i++) { float a = i * Mathf.PI / 4; var d = t * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a) * .8f; var n2 = Vector3.Cross(d, nr).normalized * .022f; var o = k + nr * .024f; mb.Quad(o - n2, o + d * .76f - n2, o + d * .76f + n2, o + n2, nr, KC.Krohv6, valge); }
            // sepissilt: käpp seinast välja ja viinamarjakobar
            { var p = P(C + 1.15f, 3.0f + dy, .45f); mb.OBox(new Vector3(p.x, 0, p.z), nr, .42f, .018f, p.y, p.y + .04f, KC.Krohv6, must);
              var q = p + nr * .34f; for (int i = 0; i < 9; i++) mb.Lump(q + new Vector3(0, -.14f - .085f * (i / 3), 0) + t * ((i % 3 - 1) * .09f * (1 - i / 14f)), new Vector3(.065f, .065f, .065f), 5, KC.Krohv6, Lin(new Color32(96, 56, 110, 255)), i + 11);
              mb.Lump(q + Vector3.down * .05f, new Vector3(.17f, .07f, .12f), 5, KC.Krohv6, Lin(new Color32(78, 122, 58, 255)), 7); }
            foreach (var s in new[] { C - 2.25f, C + 2.25f })
            {
                var p = P(s, 0, 1.05f); float g = p.y; var m = new Vector3(p.x, 0, p.z);
                mb.Cyl(p, .03f, .72f, 5, KC.Krohv6, must); mb.Cyl(p + Vector3.up * .72f, .34f, .04f, 8, KC.Krohv6, sokkel);
                foreach (var d in new[] { t, -t }) { var st = m + d * .62f; mb.OBox(st, d, .18f, .18f, g + .4f, g + .45f, KC.Krohv6, must); mb.OBox(st + d * .17f, d, .018f, .18f, g + .45f, g + .92f, KC.Krohv6, must); mb.OBox(st, d, .015f, .015f, g, g + .4f, KC.Krohv6, must); }
            }
        }

        /// O-333: kiviväravapostid vaasidega ja must sepisaed (a → b)
        void Sepiaed(MB mb, Vector2 a, Vector2 b, float y0)
        {
            var kivi = new Color32(182, 176, 164, 255); var must = new Color32(38, 40, 44, 255);
            var A = new Vector3(a.x, y0, a.y); var u = new Vector3(b.x - a.x, 0, b.y - a.y); float L = u.magnitude; u /= L;
            foreach (var t in new[] { .25f, L * .42f, L - .25f })
            {
                var p = A + u * t; var p0 = new Vector3(p.x, 0, p.z);
                mb.OBox(p0, u, .24f, .24f, y0 - .1f, y0 + 1.75f, KC.Kai, kivi, 1.2f); mb.OBox(p0, u, .31f, .31f, y0 + 1.75f, y0 + 1.87f, KC.Kai, kivi, 1.2f);
                mb.Cyl(p + Vector3.up * 1.87f, .1f, .14f, 8, KC.Krohv6, kivi); mb.Lump(p + Vector3.up * 2.16f, new Vector3(.2f, .15f, .2f), 8, KC.Krohv6, kivi, 3);
            }
            var m = A + u * (L * .5f); var mm = new Vector3(m.x, 0, m.z);
            foreach (var y in new[] { .22f, 1.22f }) mb.OBox(mm, u, L * .5f, .02f, y0 + y, y0 + y + .045f, KC.Krohv6, must);
            for (float t = .6f; t < L - .5f; t += .17f) { var p = A + u * t; mb.OBox(new Vector3(p.x, 0, p.z), u, .013f, .013f, y0 + .06f, y0 + 1.42f, KC.Krohv6, must); }
        }

        static readonly Color32 PUITPRUUN = Lin(new Color32(112, 76, 60, 255));

        /// seinariba kahe punkti vahel (viilu äärelaud)
        static void Kaldlaud(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s0, float y0, float s1, float y1, float paks, float off, Color32 c)
        { mb.Quad(P(s0, y0 - paks, off), P(s1, y1 - paks, off), P(s1, y1, off), P(s0, y0, off), nr, KC.Krohv6, c); }

        /// Tallinna tn pruun puitmaja: valged aknad ja uksed, portikus (sambad = Det k 35), rõdu, viiluaknad. s = vaataja vasakult, kõrgused LOD2 järgi (räästas 4,9)
        void PuitmajaSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, Vector3 r, float L, float dy)
        {
            var valge = new Color32(176, 173, 164, 255); var laud = Lin(new Color32(86, 58, 46, 255)); var klaas = new Color32(60, 74, 86, 255); var must = new Color32(52, 56, 58, 255);
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) { mb.Quad(P(s0, y0, off), P(s1, y0, off), P(s1, y1, off), P(s0, y1, off), nr, KC.Krohv6, c); }
            for (float s = .3f; s < L - .1f; s += .42f) K(s, s + .06f, .35f, 4.6f + dy, .02f, laud);   // püstlaudis
            K(0, L, -.1f, .4f, .03f, Lin(new Color32(150, 146, 138, 255)));                        // sokkel
            K(0, L, 4.6f + dy, 4.9f + dy, .09f, valge);                                           // räästakarniis
            foreach (var p in new[] { .12f, 5.5f, 21.6f, 27.3f, L - .12f }) K(p - .09f, p + .09f, .4f, 4.6f + dy, .06f, valge);
            foreach (var s in new[] { 1.8f, 7.0f, 9.5f, 12.2f, 15.5f, 20.0f, 23.5f, 25.9f, 28.9f, 33.2f })
                if (s < L - .7f) { AknaRuut(mb, P, nr, s, 1.15f, 1.2f, 2.3f, 2, 0, valge); K(s - .6f, s + .6f, 2.65f, 2.71f, .085f, valge); K(s - .75f, s + .75f, 3.62f, 3.78f, .1f, valge); }
            foreach (var s in new[] { 4.1f, 17.6f, 31.2f })
            {   // valge tahveluks valgmikuga
                K(s - .72f, s + .72f, 0, 3.95f, .05f, valge); K(s - .58f, s + .58f, 0, 3.15f, .07f, new Color32(160, 158, 150, 255)); K(s - .03f, s + .03f, 0, 3.15f, .08f, must);
                K(s - .58f, s + .58f, 3.25f, 3.82f, .07f, klaas); K(s - .03f, s + .03f, 3.25f, 3.82f, .08f, valge);
            }
            // portikuse rõdu: plaat, käsipuu, pulgad
            var mid = P(16.4f, 0, .88f); var plaat = Lin(new Color32(196, 194, 186, 255));
            mb.OBox(mid, r, 3.1f, .9f, mid.y + 4.9f + dy, mid.y + 5.2f + dy, KC.Krohv6, plaat);
            for (float s = 13.4f; s <= 19.45f; s += .3f) { var q = P(s, 0, 1.7f); mb.OBox(q, r, .022f, .022f, q.y + 5.2f + dy, q.y + 6.08f + dy, KC.Krohv6, must); }
            var ku = P(16.4f, 0, 1.7f); mb.OBox(ku, r, 3.08f, .04f, ku.y + 6.08f + dy, ku.y + 6.16f + dy, KC.Krohv6, must);
            foreach (var s in new[] { 13.36f, 19.44f }) { var q = P(s, 0, .88f); mb.OBox(q, nr, .85f, .03f, q.y + 6.08f + dy, q.y + 6.16f + dy, KC.Krohv6, must); }
            // viiluosa: kolm akent ja valged äärelauad
            foreach (var s in new[] { 15.6f, 17.4f, 19.2f }) AknaRuut(mb, P, nr, s, 6.3f + dy, 1.05f, 1.5f, 2, 0, valge);
            K(14.15f, 20.65f, 8.25f + dy, 8.5f + dy, .09f, valge);
            Kaldlaud(mb, P, nr, 14.1f, 8.5f + dy, 17.4f, 11.55f + dy, .26f, .11f, valge); Kaldlaud(mb, P, nr, 17.4f, 11.55f + dy, 20.7f, 8.5f + dy, .26f, .11f, valge);
        }

        /// ristkülik seinal (s = vaataja vasakult)
        static void Plaat(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s0, float s1, float y0, float y1, float off, Color32 c)
        { mb.Quad(P(s0, y0, off), P(s1, y0, off), P(s1, y1, off), P(s0, y1, off), nr, KC.Krohv6, c); }
        /// kaarega ava: ristkülik kannani + pool-ellips (kõrgus kk)
        static void Kaarava(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s, float pool, float y0, float kand, float kk, float off, Color32 c)
        {
            Plaat(mb, P, nr, s - pool, s + pool, y0, kand, off, c); var kesk = P(s, kand, off);
            for (int i = 0; i < 12; i++)
            {
                float a0 = Mathf.PI * i / 12f, a1 = Mathf.PI * (i + 1) / 12f; var p0 = P(s + pool * Mathf.Cos(a0), kand + kk * Mathf.Sin(a0), off); var p1 = P(s + pool * Mathf.Cos(a1), kand + kk * Mathf.Sin(a1), off);
                mb.Tri(kesk, p0, p1, nr, KC.Krohv6, c); mb.Tri(kesk, p1, p0, nr, KC.Krohv6, c);
            }
        }

        /// kollane maakonnamaja Lossi tn ääres: kaks aknarida, kaarviil ümaraknaga, kaarjad rõduuksed, lõunaotsas kolmnurkfrontoon ja kivikvaadritega alakorrus
        void KalevSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L)
        {
            var valge = new Color32(180, 177, 168, 255); var hall = Lin(new Color32(188, 185, 176, 255)); var vuuk = Lin(new Color32(140, 137, 130, 255)); var klaas = new Color32(60, 74, 86, 255); var puit = Lin(new Color32(152, 148, 138, 255));
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) => Plaat(mb, P, nr, s0, s1, y0, y1, off, c);
            K(9.2f, L, -.1f, .35f, .04f, vuuk); K(9.2f, L, 6.0f, 6.18f, .08f, valge); K(9.2f, L, 6.35f, 6.85f, .13f, valge);
            foreach (var s in new[] { 11.3f, 13.8f, 16.3f, 18.8f, 21.0f, 31.6f, 34.1f, 36.4f, 38.4f }) { AknaRuut(mb, P, nr, s, 3.6f, 1.05f, 1.85f, 2, 0, valge); AknaRuut(mb, P, nr, s, 1.15f, .95f, 1.05f, 2, 0, valge); }
            foreach (var s in new[] { 9.6f, 22.7f, 29.9f, 39.6f, 44.6f }) { K(s - .24f, s + .24f, 2.8f, 6.0f, .09f, valge); K(s - .32f, s + .32f, 5.75f, 6.0f, .11f, valge); }
            foreach (var s in new[] { 22.2f, 30.4f }) K(s, s + .12f, .1f, 6.4f, .14f, hall);       // vihmaveetorud
            // rõduuksed ja portikuse alune peauks
            foreach (var s in new[] { 24.2f, 26.2f, 28.2f }) { Kaarava(mb, P, nr, s, .74f, 2.95f, 4.75f, .7f, .06f, valge); Kaarava(mb, P, nr, s, .6f, 2.95f, 4.75f, .57f, .08f, klaas); K(s - .03f, s + .03f, 2.95f, 5.3f, .09f, valge); K(s - .6f, s + .6f, 4.7f, 4.77f, .09f, valge); }
            K(25.1f, 26.9f, 0, 2.35f, .06f, valge); K(25.2f, 26.8f, 0, 2.2f, .08f, Lin(new Color32(104, 82, 60, 255))); K(25.97f, 26.03f, 0, 2.2f, .09f, vuuk); foreach (var s in new[] { 25.6f, 26.4f }) K(s - .22f, s + .22f, 1.2f, 1.95f, .09f, klaas);
            // kaarviil: valge serv, kollane sisu, ümaraken ja maakonna vapiga lipp
            Kaarava(mb, P, nr, 26.2f, 3.75f, 6.85f, 6.9f, 3.55f, .14f, valge); Kaarava(mb, P, nr, 26.2f, 3.45f, 6.85f, 6.9f, 3.25f, .16f, KOLLANE); K(22.3f, 30.1f, 6.8f, 7.0f, .17f, valge);
            Kaarava(mb, P, nr, 26.9f, .62f, 8.3f, 8.3f, .62f, .18f, valge); Kaarava(mb, P, nr, 26.9f, .44f, 8.3f, 8.3f, .44f, .2f, klaas);
            void Alumine(float s, float y, float r_, float off, Color32 c) { var kesk = P(s, y, off); for (int i = 0; i < 12; i++) { float a0 = Mathf.PI * (1 + i / 12f), a1 = Mathf.PI * (1 + (i + 1) / 12f); var p0 = P(s + r_ * Mathf.Cos(a0), y + r_ * Mathf.Sin(a0), off); var p1 = P(s + r_ * Mathf.Cos(a1), y + r_ * Mathf.Sin(a1), off); mb.Tri(kesk, p0, p1, nr, KC.Krohv6, c); mb.Tri(kesk, p1, p0, nr, KC.Krohv6, c); } }
            Alumine(26.9f, 8.3f, .62f, .18f, valge); Alumine(26.9f, 8.3f, .44f, .2f, klaas); K(26.88f, 26.92f, 7.86f, 8.74f, .21f, valge); K(26.46f, 27.34f, 8.28f, 8.32f, .21f, valge);
            K(23.7f, 24.25f, 7.25f, 8.85f, .19f, Lin(new Color32(70, 112, 170, 255))); K(25.35f, 25.9f, 7.25f, 8.85f, .19f, Lin(new Color32(70, 112, 170, 255))); K(24.25f, 25.35f, 7.25f, 8.85f, .19f, Lin(new Color32(222, 184, 84, 255)));
            Kaarava(mb, P, nr, 24.8f, .46f, 8.05f, 8.55f, 0, .2f, valge); Alumine(24.8f, 8.05f, .46f, .2f, valge); K(24.62f, 24.98f, 7.9f, 8.4f, .21f, Lin(new Color32(70, 112, 170, 255)));
            // lõunaots: hallid kivikvaadrid, kaaruks, kaaraken ja frontoon
            K(39.6f, 44.6f, 0, 2.75f, .06f, hall); for (int i = 0; i < 6; i++) { float y = .1f + i * .45f; K(39.6f, 44.6f, y, y + .035f, .07f, vuuk); for (float s = 40.1f + (i % 2) * .4f; s < 44.5f; s += .8f) K(s, s + .03f, y, y + .45f, .07f, vuuk); }
            K(39.6f, 44.6f, 2.75f, 2.95f, .1f, valge);
            Kaarava(mb, P, nr, 42.1f, .9f, 0, 1.75f, .65f, .09f, hall); Kaarava(mb, P, nr, 42.1f, .72f, 0, 1.75f, .5f, .11f, puit); K(42.08f, 42.12f, 0, 2.25f, .12f, vuuk); foreach (var s in new[] { 41.75f, 42.45f }) K(s - .2f, s + .2f, 1.1f, 1.75f, .12f, klaas);
            Kaarava(mb, P, nr, 42.1f, .78f, 3.55f, 5.1f, .55f, .06f, valge); Kaarava(mb, P, nr, 42.1f, .62f, 3.62f, 5.1f, .42f, .08f, klaas); K(42.08f, 42.12f, 3.62f, 5.5f, .09f, valge); K(41.48f, 42.72f, 5.05f, 5.11f, .09f, valge);
            mb.Tri(P(39.1f, 6.85f, .15f), P(45.2f, 6.85f, .15f), P(42.1f, 8.9f, .15f), nr, KC.Krohv6, KOLLANE); mb.Tri(P(39.1f, 6.85f, .15f), P(42.1f, 8.9f, .15f), P(45.2f, 6.85f, .15f), nr, KC.Krohv6, KOLLANE);
            Kaldlaud(mb, P, nr, 39.0f, 6.95f, 42.1f, 9.05f, .24f, .17f, valge); Kaldlaud(mb, P, nr, 42.1f, 9.05f, 45.3f, 6.95f, .24f, .17f, valge); K(39.0f, 45.3f, 6.8f, 7.0f, .17f, valge);
            // värav majade vahel
            K(45.1f, L, 0, 3.0f, .05f, Lin(new Color32(48, 44, 40, 255))); for (float s = 45.2f; s < L - .03f; s += .16f) K(s, s + .03f, 0, 2.3f, .09f, MUST_METALL); K(45.1f, L, 2.3f, 2.36f, .09f, MUST_METALL);
        }

        /// poeaken: valge raam, tume klaas, ülaosas risttoed
        void Poeaken(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s0, float s1, float y0, float y1, Color32 raam)
        {
            Plaat(mb, P, nr, s0 - .09f, s1 + .09f, y0 - .09f, y1 + .09f, .05f, raam); Plaat(mb, P, nr, s0, s1, y0, y1, .07f, new Color32(52, 66, 78, 255));
            float yv = y1 - (y1 - y0) * .24f; Plaat(mb, P, nr, s0, s1, yv - .03f, yv + .03f, .08f, raam); float w = s1 - s0;
            for (int i = 1; i < 3; i++) { float x = s0 + w * i / 3f; Plaat(mb, P, nr, x - .025f, x + .025f, i == 2 ? y0 : yv, y1, .08f, raam); }
        }
        void Poeuks(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float s0, float s1, float y1, Color32 leht)
        {
            Plaat(mb, P, nr, s0 - .12f, s1 + .12f, 0, y1 + .14f, .05f, new Color32(150, 146, 134, 255)); Plaat(mb, P, nr, s0, s1, 0, y1, .07f, leht);
            float m = (s0 + s1) * .5f; Plaat(mb, P, nr, m - .12f, m + .12f, .9f, y1 - .3f, .08f, new Color32(60, 74, 86, 255));
        }

        /// ühekorruseline kreemikas pood (GraVeer): kaks vaateakent, uks, räästakarniis ja punane katus
        void GraveerSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L)
        {
            var valge = new Color32(180, 177, 168, 255); var katus = Lin(new Color32(186, 112, 88, 255));
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) => Plaat(mb, P, nr, s0, s1, y0, y1, off, c);
            K(0, L, -.1f, .3f, .04f, Lin(new Color32(170, 164, 150, 255)));
            K(0, 7.4f, 4.05f, 5.45f, .06f, katus); for (float y = 4.35f; y < 5.4f; y += .28f) K(0, 7.4f, y, y + .025f, .065f, Lin(new Color32(170, 98, 76, 255)));
            K(0, 7.4f, 3.6f, 4.1f, .12f, valge);
            Poeaken(mb, P, nr, 1.7f, 3.35f, .55f, 2.6f, valge); Poeuks(mb, P, nr, 3.8f, 4.45f, 2.45f, new Color32(176, 172, 160, 255)); Poeaken(mb, P, nr, 5.1f, 6.7f, .55f, 2.55f, valge);
            K(5.3f, 7.2f, 4.45f, 5.6f, .1f, KREEM); AknaRuut(mb, P, nr, 6.25f, 4.6f, 1.5f, .75f, 3, .06f, valge); K(5.2f, 7.3f, 5.6f, 5.75f, .14f, katus);
            K(.1f, .22f, .1f, 3.6f, .14f, valge); K(7.3f, 7.45f, .1f, L > 7.45f ? 3.9f : 3.6f, .14f, valge);
            Poeuks(mb, P, nr, 7.9f, 8.6f, 2.4f, new Color32(176, 172, 160, 255)); K(7.4f, L, 7.0f, 7.45f, .12f, valge);
        }

        /// kahekorruseline kreemikas maja (lillepood, rõivapood) ja selle lõunapoolne kohvikutiib
        void LilleSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L)
        {
            var valge = new Color32(180, 177, 168, 255); var uks = new Color32(176, 172, 160, 255); var tume = Lin(new Color32(70, 52, 40, 255)); var oranz = Lin(new Color32(206, 134, 62, 255)); var katus = Lin(new Color32(186, 112, 88, 255));
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) => Plaat(mb, P, nr, s0, s1, y0, y1, off, c);
            K(0, L, -.1f, .3f, .04f, Lin(new Color32(170, 164, 150, 255)));
            K(0, 17.5f, 7.0f, 7.5f, .12f, valge);
            foreach (var s in new[] { 1.8f, 5.05f, 7.55f, 10.1f, 14.2f }) AknaRuut(mb, P, nr, s, 4.9f, 1.15f, 1.7f, 2, 0, valge);
            Poeaken(mb, P, nr, .2f, 1.9f, .55f, 2.75f, valge); Poeuks(mb, P, nr, 2.4f, 3.15f, 2.5f, uks); Poeaken(mb, P, nr, 4.2f, 6.3f, .5f, 2.8f, valge);
            Poeuks(mb, P, nr, 7.0f, 7.8f, 2.6f, uks); Poeaken(mb, P, nr, 8.5f, 10.7f, .5f, 2.8f, valge); AknaRuut(mb, P, nr, 11.85f, 1.2f, .7f, 1.85f, 2, 0, valge);
            K(13.0f, 13.05f, 2.4f, 3.7f, .2f, MUST_METALL); K(12.75f, 13.3f, 2.4f, 3.1f, .22f, tume);
            K(14.6f, 15.9f, 0, 3.4f, .05f, valge); K(14.75f, 15.75f, 0, 2.55f, .07f, tume); K(14.75f, 15.75f, 2.65f, 3.25f, .07f, oranz);
            K(17.45f, 17.6f, .1f, 7.0f, .14f, valge);
            // kohvikutiib
            K(17.6f, L, 4.8f, 5.45f, .06f, katus); K(17.6f, L, 4.25f, 4.8f, .12f, valge);
            K(18.0f, 20.2f, 4.95f, 6.35f, .1f, KREEM); AknaRuut(mb, P, nr, 19.1f, 5.15f, 1.6f, .95f, 3, .06f, valge); K(17.85f, 20.35f, 6.35f, 6.5f, .14f, katus);
            foreach (var (s, w) in new[] { (18.6f, .65f), (20.85f, 1.1f), (24.75f, 1.5f), (27.6f, 1.2f) })
                if (s < L - 1) { AknaRuut(mb, P, nr, s, 1.3f, w, 2.1f, 2, 0, valge); K(s - w * .5f, s + w * .5f, 2.75f, 3.3f, .09f, oranz); }
        }

        /// valge nurgamaja Lossi tn alguses: kaks aknarida, rohelised markiisid, punane uks, vaateaknad; läänes madal poetiib
        void NurgaSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L)
        {
            var valge = new Color32(180, 177, 168, 255); var sokkel = Lin(new Color32(140, 84, 72, 255)); var punane = Lin(new Color32(150, 66, 56, 255)); var roheline = Lin(new Color32(134, 170, 122, 255)); var rohtne = Lin(new Color32(58, 150, 86, 255));
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) => Plaat(mb, P, nr, s0, s1, y0, y1, off, c);
            // madal poetiib
            K(0, 6.4f, 0, 3.5f, .04f, Lin(new Color32(222, 210, 180, 255))); K(0, 6.4f, 3.45f, 4.45f, .05f, Lin(new Color32(186, 112, 88, 255))); K(0, 6.4f, 2.75f, 3.15f, .07f, punane);
            Poeaken(mb, P, nr, .7f, 2.4f, .5f, 2.4f, valge); Poeuks(mb, P, nr, 2.8f, 3.5f, 2.4f, punane); Poeaken(mb, P, nr, 4.3f, 5.9f, .5f, 2.4f, valge);
            // kahekorruseline osa
            K(6.5f, L, -.1f, .3f, .05f, sokkel); K(6.5f, L, 6.85f, 7.25f, .12f, punane); K(6.5f, 6.62f, .1f, 6.9f, .1f, valge);
            foreach (var s in new[] { 7.5f, 9.6f, 12.0f, 14.4f }) AknaRuut(mb, P, nr, s, 4.15f, 1.05f, 1.95f, 2, 0, valge);
            foreach (var s in new[] { 19.0f, 21.9f }) AknaRuut(mb, P, nr, s, 4.25f, 1.35f, 2.1f, 2, 0, valge);
            K(16.05f, 16.18f, .1f, 6.9f, .14f, Lin(new Color32(170, 170, 170, 255)));
            foreach (var (s0, s1) in new[] { (6.8f, 8.65f), (10.55f, 12.4f) }) Poeaken(mb, P, nr, s0, s1, .45f, 2.2f, valge);
            Poeuks(mb, P, nr, 9.15f, 9.95f, 2.3f, punane);
            foreach (var (s0, s1) in new[] { (6.6f, 8.75f), (8.85f, 10.2f), (10.4f, 12.55f) })
            {
                Vector3 a = P(s0, 2.95f, .08f), b = P(s1, 2.95f, .08f), c = P(s1, 2.3f, .9f), d = P(s0, 2.3f, .9f); var n_ = (nr + Vector3.up).normalized;
                mb.Quad(a, b, c, d, n_, KC.Krohv6, roheline); mb.Quad(d, c, b, a, n_, KC.Krohv6, roheline); K(s0, s1, 2.12f, 2.3f, .9f, roheline);
            }
            Kaarava(mb, P, nr, 9.65f, .42f, 3.35f, 3.35f, .3f, .09f, rohtne);
            Poeuks(mb, P, nr, 13.85f, 15.05f, 2.75f, punane);
            Poeaken(mb, P, nr, 17.45f, 19.4f, .35f, 2.7f, valge); Poeaken(mb, P, nr, 20.35f, 22.35f, .35f, 2.7f, valge);
        }

        /// roosa maja väljaku läänes: kaks korrust valgete pilastrite vahel, kolmnurkfrontoon; paremal madal vaheosa vaekojani
        void RoosaSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, float L, float dy)
        {
            var valge = new Color32(176, 173, 164, 255); var hall = Lin(new Color32(150, 146, 138, 255)); var klaas = new Color32(60, 74, 86, 255);
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) { mb.Quad(P(s0, y0, off), P(s1, y0, off), P(s1, y1, off), P(s0, y1, off), nr, KC.Krohv6, c); }
            const float P1 = 21f; float e = 10.15f + dy;
            K(0, L, -.1f, .7f, .04f, hall);                                                        // sokkel
            K(0, P1, 4.35f, 4.65f, .09f, valge); K(0, P1, e - .55f, e, .11f, valge);                // korruste vöö ja räästakarniis
            foreach (var p in new[] { .35f, 2.8f, 5.2f, 7.6f, 10f, 12.4f, 15.1f, 20.7f }) { K(p - .25f, p + .25f, .7f, e - .55f, .06f, valge); K(p - .34f, p + .34f, e - .95f, e - .75f, .09f, valge); }
            foreach (var s in new[] { 1.6f, 4.0f, 6.4f, 8.8f, 11.2f, 13.7f }) { AknaRuut(mb, P, nr, s, 1.35f, 1.15f, 2.2f, 2, 0, valge); AknaRuut(mb, P, nr, s, 5.55f, 1.15f, 2.5f, 2, 0, valge); K(s - .72f, s + .72f, 8.3f, 8.48f, .1f, valge); }
            foreach (var s in new[] { 16.3f, 17.9f, 19.5f }) { AknaRuut(mb, P, nr, s, 1.35f, .95f, 2.2f, 2, 0, valge); AknaRuut(mb, P, nr, s, 5.55f, .95f, 2.5f, 2, 0, valge); }
            // frontoon
            mb.Tri(P(14.8f, e, .12f), P(21f, e, .12f), P(17.9f, e + 2.1f, .12f), nr, KC.Krohv6, ROOSASEIN); mb.Tri(P(14.8f, e, .12f), P(17.9f, e + 2.1f, .12f), P(21f, e, .12f), nr, KC.Krohv6, ROOSASEIN);
            Kaldlaud(mb, P, nr, 14.7f, e + .12f, 17.9f, e + 2.3f, .26f, .18f, valge); Kaldlaud(mb, P, nr, 17.9f, e + 2.3f, 21.1f, e + .12f, .26f, .18f, valge);
            // madal vaheosa vaekojani
            K(P1 + .9f, L - 1.4f, 4.75f + dy, 5.1f + dy, .09f, valge);
            K(22.1f, 23.5f, 0, 3.2f, .06f, valge); K(22.25f, 23.35f, 0, 3.0f, .08f, Lin(new Color32(112, 76, 56, 255))); K(22.6f, 23f, 1.7f, 2.6f, .09f, klaas);
            foreach (var s in new[] { 25.6f, 28.4f, 31.2f }) if (s < L - 1.6f) AknaRuut(mb, P, nr, s, 1.35f, 1.15f, 2.0f, 2, 0, valge);
        }

        /// vaekoja viiluga esikülg fotolt: kolm kaarust, kaks akent, väikesed viiluaknad (kohvikumööblit siia ette ei pane – varjaks Klotsu alguskaamerat)
        void VaekojaUksed(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr)
        {
            var kivi = Lin(new Color32(150, 144, 132, 255)); var tume = Lin(new Color32(58, 46, 40, 255)); var puit = Lin(new Color32(96, 66, 46, 255)); var valge = new Color32(176, 173, 164, 255);
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) { mb.Quad(P(s0, y0, off), P(s1, y0, off), P(s1, y1, off), P(s0, y1, off), nr, KC.Krohv6, c); }
            void Kaar(float s, float pool, float kand, float off, Color32 c)
            {   // ümarkaarega ava: ristkülik kannani + poolring
                K(s - pool, s + pool, 0, kand, off, c); var kesk = P(s, kand, off);
                for (int i = 0; i < 10; i++) { float a0 = Mathf.PI * i / 10f, a1 = Mathf.PI * (i + 1) / 10f; var p0 = P(s + pool * Mathf.Cos(a0), kand + pool * Mathf.Sin(a0), off); var p1 = P(s + pool * Mathf.Cos(a1), kand + pool * Mathf.Sin(a1), off); mb.Tri(kesk, p0, p1, nr, KC.Krohv6, c); mb.Tri(kesk, p1, p0, nr, KC.Krohv6, c); }
            }
            foreach (var s in new[] { 1.9f, 4.55f, 7.2f }) { Kaar(s, 1.05f, 1.95f, .06f, kivi); Kaar(s, .82f, 1.95f, .08f, tume); }
            foreach (var s in new[] { 1.9f, 7.2f }) { K(s - .72f, s - .06f, 0, 1.9f, .1f, puit); K(s + .06f, s + .72f, 0, 1.9f, .1f, puit); }
            K(4.0f, 5.1f, 0, 2.2f, .1f, puit); K(4.53f, 4.57f, 0, 2.2f, .11f, tume);
            foreach (var s in new[] { 3.2f, 5.9f }) AknaRuut(mb, P, nr, s, 3.75f, 1.2f, 1.25f, 3, 0, valge);
            foreach (var s in new[] { 3.9f, 5.2f }) AknaRuut(mb, P, nr, s, 6.2f, .5f, .75f, 1, 0, kivi);
            AknaRuut(mb, P, nr, 4.55f, 8.0f, .45f, .65f, 1, 0, kivi);
        }

        /// Lokaali valge ühekorruseline maja: kivisokkel, tumedate raamidega aknad, suur puituks, luuderohi, terrassisilt
        void LokaaliSein(MB mb, System.Func<float, float, float, Vector3> P, Vector3 nr, Vector3 r, float L, float dy)
        {
            var kivi = Lin(new Color32(160, 156, 148, 255)); var vuuk = Lin(new Color32(120, 116, 110, 255)); var raam = Lin(new Color32(104, 86, 74, 255)); var piir = new Color32(140, 138, 130, 255); var klaas = new Color32(60, 74, 86, 255); var puit = Lin(new Color32(112, 76, 56, 255));
            void K(float s0, float s1, float y0, float y1, float off, Color32 c) { mb.Quad(P(s0, y0, off), P(s1, y0, off), P(s1, y1, off), P(s0, y1, off), nr, KC.Krohv6, c); }
            K(0, L, -.1f, 1.0f, .04f, kivi); K(0, L, .5f, .54f, .045f, vuuk); K(0, L, 1.0f, 1.08f, .09f, piir); // paekivisokkel
            K(0, L, 5.95f + dy, 6.35f + dy, .1f, piir); K(0, L, 5.75f + dy, 5.85f + dy, .07f, piir);             // räästakarniis
            foreach (var s in new[] { 6.2f, 8.8f, 11.4f, 14.0f, 16.6f, 19.3f, 21.9f, 24.5f, 27.1f })
                if (s < L - .8f) { K(s - .78f, s + .78f, 1.55f, 4.25f, .03f, piir); AknaRuut(mb, P, nr, s, 1.7f, 1.2f, 2.35f, 2, 0, raam); K(s - .6f, s + .6f, 3.2f, 3.27f, .085f, raam); }
            K(2.6f, 4.6f, 0, 4.6f, .05f, piir); K(2.8f, 4.4f, 0, 3.6f, .07f, puit); K(3.57f, 3.63f, 0, 3.6f, .08f, raam); K(2.8f, 4.4f, 3.7f, 4.4f, .07f, klaas); K(3.57f, 3.63f, 3.7f, 4.4f, .08f, raam); // uks
            foreach (var s in new[] { 10.1f, 17.9f }) K(s - .06f, s + .06f, 0, 5.8f + dy, .13f, new Color32(96, 100, 104, 255)); // vihmaveetorud
            for (int i = 0; i < 90; i++)
            {   // luuderohi: tihe ebakorrapärane lehemass ukse kõrval, ülalt kitsam
                float a = Hs(i, 91), y = .9f + 3.7f * Hs(i, 92), s = 1.45f + (a - .5f) * (2.3f - y * .25f) + .25f * Mathf.Sin(y * 2.3f), rr = .2f + .18f * Hs(i, 93);
                if (s > 2.3f) continue; // uks jääb vabaks
                mb.Lump(P(s, y, .06f), new Vector3(rr, rr * .85f, .14f), 5, KC.LehtTume, i % 3 == 0 ? new Color32(196, 224, 168, 255) : new Color32(160, 196, 140, 255), i);
            }
            // terrassi ees seisev silt
            var t = P(5.6f, 0, 3.4f); mb.OBox(t, r, .72f, .04f, t.y + .62f, t.y + 1.3f, KC.Krohv6, Lin(new Color32(62, 40, 32, 255)));
            foreach (var sg in new[] { -1f, 1f }) { var q = t + r * (sg * .62f); mb.OBox(q, r, .035f, .035f, q.y, q.y + .65f, KC.Krohv6, new Color32(52, 56, 58, 255)); }
        }

        /// valge lamamispink puitmaja ees (a = seina suund)
        /// madal lillepeenar: muld, rohelised puhmad ja õied (kevadel ja suvel)
        /// O-332: Lossipargi aed (foto) – valged postid, käsipuu ja ristatud põiklauad, iga neljanda vahe kohal paekivipost
        void Ristiaed(MB mb, Vector2 a, Vector2 b, float y0, bool lopp)
        {
            var valge = new Color32(214, 210, 200, 255); var kivi = new Color32(176, 170, 156, 255);
            var A = new Vector3(a.x, y0, a.y); var u = new Vector3(b.x - a.x, 0, b.y - a.y); float L = u.magnitude; u /= L; var w = new Vector3(-u.z, 0, u.x);
            int n = Mathf.Max(1, Mathf.RoundToInt(L / 2.1f)); float v = L / n;
            for (int q = 0; q <= n; q++)
            {
                if (q == n && !lopp) break; var p = A + u * (v * q);
                if (q % 4 == 0) mb.OBox(new Vector3(p.x, 0, p.z), u, .19f, .19f, y0 - .1f, y0 + 1.22f, KC.Kai, kivi, 1.6f);
                else mb.OBox(new Vector3(p.x, 0, p.z), u, .065f, .065f, y0, y0 + 1.08f, KC.Krohv6, valge);
            }
            var m = A + u * (L * .5f); var mm = new Vector3(m.x, 0, m.z); mb.OBox(mm, u, L * .5f, .05f, y0 + .98f, y0 + 1.07f, KC.Krohv6, valge); mb.OBox(mm, u, L * .5f, .03f, y0 + .16f, y0 + .24f, KC.Krohv6, valge);
            for (int q = 0; q < n; q++)
                for (int t = 0; t < 2; t++)
                {
                    var p0 = A + u * (v * q) + Vector3.up * (t == 0 ? .2f : .98f); var p1 = A + u * (v * (q + 1)) + Vector3.up * (t == 0 ? .98f : .2f);
                    var h = Vector3.up * .042f;
                    foreach (var sg in new[] { -1f, 1f }) { var o = w * (.02f * sg); mb.Quad(p0 - h + o, p1 - h + o, p1 + h + o, p0 + h + o, w * sg, KC.Krohv6, valge); }
                }
        }

        void Lillepeenar(MB mb, Vector3 c, float r)
        {
            mb.Cyl(c + Vector3.down * .05f, r, .11f, 16, KC.Krohv6, Lin(new Color32(92, 70, 54, 255)));
            var oied = new[] { Lin(new Color32(240, 238, 232, 255)), Lin(new Color32(224, 122, 154, 255)), Lin(new Color32(146, 104, 186, 255)), Lin(new Color32(236, 198, 72, 255)) };
            int n = Mathf.RoundToInt(r * r * 13); int sd = Mathf.Abs(Mathf.RoundToInt(c.x * 7 + c.z * 13)); // negatiivsete koordinaatidega peab seeme jääma positiivseks
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f, rr = r * .9f * Mathf.Sqrt((i + .5f) / n); var p = c + new Vector3(Mathf.Cos(a) * rr, .08f, Mathf.Sin(a) * rr); float s = .7f + .6f * Hs(sd + i, 5);
                mb.Lump(p + Vector3.up * .08f * s, new Vector3(.22f, .15f, .22f) * s, 5, KC.LehtTume, Lin(new Color32(150, 190, 120, 255)), sd + i);
                if (Hs(sd + i, 7) < .65f) { var col = oied[(sd / 3 + i / 6 + 8) % 4]; for (int k = 0; k < 3; k++) mb.Ball(p + new Vector3((Hs(i, 11 + k) - .5f) * .24f, .25f * s + .03f * k, (Hs(i, 21 + k) - .5f) * .24f), Vector3.one * .05f, 4, KC.Krohv6, col); }
            }
        }
        /// pargi puitkujud (tahutud tüved)
        void PuuKuju(MB mb, Vector3 c, int v)
        {
            var p1 = Lin(new Color32(204, 170, 128, 255)); var p2 = Lin(new Color32(180, 146, 110, 255)); // Puit-tekstuur tumendab, toon hele
            if (v == 0) { mb.Cyl(c, .3f, 1.1f, 7, KC.Puit, p1); mb.Cyl(c + new Vector3(.08f, 1.05f, 0), .21f, .9f, 7, KC.Puit, p2); mb.Lump(c + new Vector3(.14f, 2.15f, 0), new Vector3(.3f, .34f, .26f), 7, KC.Puit, p1, 41); mb.Lump(c + new Vector3(.34f, 2.36f, .05f), new Vector3(.14f, .2f, .1f), 6, KC.Puit, p2, 43); }
            else if (v == 1) { foreach (var x in new[] { -.55f, .5f }) mb.Cyl(c + new Vector3(x, 0, 0), .13f, .75f, 6, KC.Puit, p2); mb.Lump(c + Vector3.up * .95f, new Vector3(.85f, .36f, .34f), 8, KC.Puit, p1, 47); mb.Lump(c + new Vector3(.85f, 1.4f, 0), new Vector3(.3f, .3f, .24f), 7, KC.Puit, p1, 53); mb.Cyl(c + new Vector3(.7f, .95f, 0), .11f, .45f, 6, KC.Puit, p2); }
            else { for (int i = 0; i < 6; i++) mb.Lump(c + new Vector3(i * .2f - .4f, .25f + i * .24f, 0), new Vector3(.24f - i * .015f, .26f, .22f - i * .015f), 6, KC.Puit, i % 2 == 0 ? p1 : p2, 60 + i); }
        }
        /// valge krohvitud müür postidega (pargi taga)
        void ValgeMyyr(MB mb, Vector3 c, float an, float L)
        {
            var d = new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an)); var v = Lin(new Color32(226, 224, 218, 255)); var hall = Lin(new Color32(170, 166, 158, 255));
            mb.OBox(c, d, L * .5f, .16f, c.y - .25f, c.y + 1.35f, KC.Krohv6, v); mb.OBox(c, d, L * .5f, .22f, c.y + 1.35f, c.y + 1.45f, KC.Krohv6, hall);
            foreach (var e in new[] { -.5f, 0f, .5f }) { var q = c + d * (e * (L - .4f)); mb.OBox(q, d, .24f, .26f, c.y - .25f, c.y + 1.7f, KC.Krohv6, v); mb.OBox(q, d, .3f, .32f, c.y + 1.7f, c.y + 1.82f, KC.Krohv6, hall); }
        }
        void ValgePink(MB mb, Vector3 c, float an)
        {
            var u = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)); var w = new Vector3(-u.z, 0, u.x); var v = Lin(new Color32(228, 228, 224, 255)); var v2 = Lin(new Color32(196, 196, 192, 255));
            mb.OBox(c, u, 1.15f, .42f, c.y, c.y + .28f, KC.Krohv6, v2); mb.OBox(c, u, 1.22f, .5f, c.y + .28f, c.y + .42f, KC.Krohv6, v);
            mb.OBox(c + w * .38f, u, 1.22f, .09f, c.y + .42f, c.y + .9f, KC.Krohv6, v);
        }

        /// bussipeatuse märk postil
        void PeatuseMark(MB mb, Vector3 c)
        {
            mb.Cyl(c, .045f, 2.5f, 6, KC.Krohv6, new Color32(120, 124, 128, 255));
            var t = c + Vector3.up * 0; var u = new Vector3(.88f, 0, .475f);
            mb.OBox(t, u, .3f, .025f, c.y + 2.2f, c.y + 2.82f, KC.Krohv6, Lin(new Color32(28, 90, 180, 255)));
            mb.OBox(t, u, .2f, .032f, c.y + 2.36f, c.y + 2.66f, KC.Krohv6, new Color32(206, 208, 210, 255)); mb.OBox(t, u, .15f, .038f, c.y + 2.45f, c.y + 2.58f, KC.Krohv6, new Color32(40, 44, 50, 255));
        }

        /// portikuse valge sammas (a = kõrgus)
        void Sammas(MB mb, Vector3 c, float hh)
        {
            var v = Lin(new Color32(214, 212, 204, 255));
            mb.OBox(c, Vector3.right, .24f, .24f, c.y, c.y + .28f, KC.Krohv6, v); mb.Cyl(c + Vector3.up * .28f, .17f, hh - .46f, 10, KC.Krohv6, v); mb.OBox(c, Vector3.right, .25f, .25f, c.y + hh - .18f, c.y + hh, KC.Krohv6, v);
        }

        /// suurtähtedega kiri seinal (Det k = 33: a = kõrgus maapinnast, L = tähe suurus, liik "tume" = tume kiri)
        void KiriSeinal(Transform parent, Det d)
        {
            if (silt == null) silt = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (silt == null) return;
            var n = new Vector3(d.n.x, 0, d.n.y); var go = new GameObject("silt"); go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(d.p.x, Y + d.a, d.p.y) + n * .14f; go.transform.rotation = Quaternion.LookRotation(-n, Vector3.up);
            var tm = go.AddComponent<TextMesh>(); tm.font = silt; tm.text = d.nimi; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = d.L; tm.fontStyle = FontStyle.Bold;
            tm.color = d.liik == "tume" ? new Color(.17f, .17f, .18f) : new Color(.95f, .95f, .93f);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = SiltMat(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void FassaadiKirjad()
        {
            void Kiri(float x, float z, float nx, float nz, float y, float suurus, string t, string toon) { Detailid.Add(new Det { k = 33, p = new Vector2(x, z), n = new Vector2(nx, nz), a = y, L = suurus, nimi = t, liik = toon }); }
            Kiri(-12.86f, -25.34f, -.8745f, .485f, 3.95f, .09f, "SAAREMAA APTEEK", "tume");
            Kiri(61.5f, 57.6f, -.573f, .819f, 6.3f, .1f, "RAHVA RAAMAT", "hele");
            Kiri(61.5f, 57.6f, -.573f, .819f, 5.05f, .14f, "SPORTLAND", "hele");
            Kiri(55.3f, 53.3f, -.573f, .819f, 5.4f, .13f, "sinsay", "hele");
            Kiri(36.65f, 64.45f, .474f, -.882f, .97f, .065f, "LOKAAL", "hele");
            // O-326: Lossi tn park fotode järgi
            foreach (var v in new[] { new Vector3(-55.0f, -66.6f, 1.9f), new Vector3(-55.2f, -59.0f, 1.3f), new Vector3(-48.3f, -60.0f, 1.1f), new Vector3(-63.8f, -60.0f, 1.0f), new Vector3(-57.5f, -71.0f, 1.2f) }) Detailid.Add(new Det { k = 37, p = new Vector2(v.x, v.y), a = v.z });
            foreach (var v in new[] { new Vector3(-61.6f, -74.2f, 0), new Vector3(-60.3f, -72.3f, 1), new Vector3(-62.6f, -76.0f, 2) }) Detailid.Add(new Det { k = 38, p = new Vector2(v.x, v.y), a = v.z });
            {   // valge müür Kauba tänava taga, vahe jalgraja kohal
                var A = new Vector2(-69.8f, -86f); var d = new Vector2(-.325f, .946f);
                foreach (var (t0, t1) in new[] { (0f, 5.6f), (5.6f, 11.2f), (11.2f, 16.8f), (21.2f, 27.4f), (27.4f, 33.6f) }) Detailid.Add(new Det { k = 39, p = A + d * ((t0 + t1) * .5f), a = Mathf.Atan2(d.x, d.y), L = t1 - t0 });
            }
            Detailid.Add(new Det { k = 5, a = 8, line = new[] { new Vector2(-198.7f, -340.9f), new Vector2(-204.7f, -346.2f) } });   // O-333: kollase maja värav
            Detailid.Add(new Det { k = 5, a = 9, line = new[] { new Vector2(-307.6f, -305.9f), new Vector2(-297.7f, -309.2f) } });   // O-335: pika maja raudaed
            Detailid.Add(new Det { k = 5, a = 9, line = new[] { new Vector2(-296.1f, -309.8f), new Vector2(-288.6f, -312.3f) } });
            Detailid.Add(new Det { k = 5, a = 10, line = new[] { new Vector2(-277.4f, -321.2f), new Vector2(-274.7f, -322.6f) } });   // O-336: beeži maja lippaed, vahe ukse kohal
            Detailid.Add(new Det { k = 5, a = 10, line = new[] { new Vector2(-272.7f, -323.6f), new Vector2(-260.3f, -330f) } });
            Detailid.Add(new Det { k = 5, a = 11, line = new[] { new Vector2(-185.5f, -324.2f), new Vector2(-191.3f, -330.9f) } });   // O-337: pruuni maja kiviväravad
            Detailid.Add(new Det { k = 5, a = 12, line = new[] { new Vector2(-113f, -183f), new Vector2(-117.1f, -191.6f) } });    // O-341: Nikolai kirikuaia müür, vahe värava kohal
            Detailid.Add(new Det { k = 5, a = 12, line = new[] { new Vector2(-120.6f, -198.8f), new Vector2(-135.35f, -229.7f) } });
            Detailid.Add(new Det { k = 5, a = 12, line = new[] { new Vector2(-113.8f, -181.5f), new Vector2(-113f, -183f) } });    // O-343: müür algab maja nurgast, mitte fassaadi eest
            {   // O-342: Castello kohviku terrass (valge aed lillekastidega, suvel päikesevarjud)
                Vector2 a = new Vector2(-91.8f, -175.7f), u = new Vector2(-.397f, -.918f), n = new Vector2(-.918f, .397f);
                Vector2 Q(float s, float off) => a + u * s + n * off;
                Detailid.Add(new Det { k = 5, a = 13, line = new[] { Q(3, .4f), Q(3, 3f), Q(11, 3f) } }); Detailid.Add(new Det { k = 5, a = 13, line = new[] { Q(13, 3f), Q(22, 3f), Q(22, .4f) } });
                foreach (var s in new[] { 5.3f, 9.4f, 15.2f, 19.6f }) { var p = Q(s, 1.55f); Detailid.Add(new Det { k = 31, p = p, a = Mathf.Atan2(u.y, u.x) }); }
            }
            Kiri(-56.45f, -104.27f, -.847f, .532f, 3.17f, .075f, "SAAREMAA KUNSTISTUUDIO", "tume");   // O-342
            Kiri(-86.3f, -133.81f, .863f, -.505f, 3.05f, .11f, "Vinoteek", "tume");   // O-344
            // O-325: Lossi tn alguse poesildid
            Kiri(-34.4f, -64.41f, -.877f, .48f, 3.15f, .085f, "GraVeer", "tume");
            Kiri(-37.93f, -72.08f, -.8745f, .485f, 3.35f, .085f, "Lillekoda", "tume");
            Kiri(-48.79f, -38.35f, .372f, -.928f, 3.42f, .075f, "Saarte Hääl", "tume");
            Kiri(-43.0f, -36.03f, .372f, -.928f, 3.4f, .12f, "elisa FIX", "tume");
            foreach (var s in new[] { 21.6f, 25.2f, 28.0f }) Detailid.Add(new Det { k = 31, p = new Vector2(-37.2f - .485f * s - 1.75f, -71.0f - .8745f * s + .97f), a = 2.08f }); // kohvikuvarjud lillemaja lõunatiiva ees
            foreach (var p in new[] { new Vector2(-49.5f, 22.8f), new Vector2(-45.9f, 24.5f), new Vector2(-42.3f, 26.3f) }) Detailid.Add(new Det { k = 31, p = p, a = .462f }); // O-324: roosa maja ees kohvikuvarjud (kevad, suvi)
            void Asi(byte k, float x, float z, float a) { Detailid.Add(new Det { k = k, p = new Vector2(x, z), a = a }); }
            foreach (var p in new[] { new Vector2(37.85f, 66.24f), new Vector2(40.58f, 67.71f), new Vector2(43.32f, 69.18f) }) Asi(31, p.x, p.y, .494f); // Lokaali terrass (kevad, suvi)
            foreach (var d in Detailid) if (d.k == 3 && ((d.p - new Vector2(19f, 52.2f)).sqrMagnitude < 1 || (d.p - new Vector2(-194.2f, -332.8f)).sqrMagnitude < 1)) d.k = 36; // O-333: ainult silt // O-323: puitmaja portikuse ees on fotol ainult peatuse märk, mitte paviljon
            Asi(34, 7.66f, 48.24f, .495f); Asi(34, 19.53f, 54.66f, .495f);                                                   // valged pingid
            foreach (var p in new[] { new Vector2(9.14f, 50.75f), new Vector2(9.93f, 51.18f), new Vector2(12.92f, 52.80f), new Vector2(13.71f, 53.22f) }) Asi(35, p.x, p.y, 4.95f); // portikuse sambad
        }
    }
}
