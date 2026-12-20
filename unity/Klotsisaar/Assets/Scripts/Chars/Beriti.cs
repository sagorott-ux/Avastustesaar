// Beriti: suur sile kollane kera, 2 musta ovaalset silma, lai naeratus; hüppab Klotsu järel (rõõmus kuju)
using UnityEngine;

namespace Klotsi
{
    public class Beriti : MonoBehaviour
    {
        public Transform Follow; public float Dist = 2.2f; bool hidden; Renderer[] rends;
        public System.Func<Vector3, float> Ground = p => 0;
        public System.Func<Vector3, bool> Walkable = p => true;
        Transform body; Vector3 pos; float yaw, hopT, t, squash, giggle; float nextHop;
        public float R = .5f;

        public static Beriti Make(Transform parent, Vector3 p)
        {
            var go = new GameObject("Beriti"); go.transform.SetParent(parent, false);
            var b = go.AddComponent<Beriti>(); b.pos = p; b.Build(); return b;
        }
        GameObject kera, pikk;
        /// O-310: pahur Beriti = Tripo pikk koll (false: mudelit pole → kutsuja venitab kera)
        public bool Pahur(bool on)
        {
            if (kera == null || pikk == null) return false; body.gameObject.SetActive(!on); pikk.SetActive(on); if (on) pikk.GetComponent<GlbAnim>().Play("Idle", 0); return true;
        }
        void Build()
        {
            body = U.Child(transform, "keha", Vector3.zero);
            var tk = KuresElanik.Sees ? Glb.Load("beriti_kera_tripo", true) : null;
            if (tk != null)
            {   // O-310 Tripo mudelid (Kuressaares): rõõmus kera ja pahur pikk koll
                kera = tk.Spawn(body, "kera_tripo", R * 2); var an = kera.GetComponent<GlbAnim>(); if (an != null) an.Play("Idle", 0);
                var tp = Glb.Load("beriti_pikk_tripo", true); if (tp != null) { pikk = tp.Spawn(transform, "pikk_tripo", Loomake.TripoH("beriti_pikk")); pikk.SetActive(false); }
                return;
            }
            var yel = Mats.Lit(U.Hex("#ffd23f"), .55f); var blk = Mats.Lit(U.Hex("#1a1410"), .8f); var pink = Mats.Lit(U.Hex("#ff8a7a"), .3f);
            var mb = new MeshB(); mb.Sphere(new Vector3(0, R, 0), Vector3.one * R, 28, Quaternion.identity, new Rect(.5f, .5f, 0, 0)); mb.Go("kera", body, yel);
            var e = new MeshB();
            for (int s = -1; s <= 1; s += 2)
            {
                var dir = Quaternion.Euler(-14, s * 20, 0) * Vector3.forward; var c = new Vector3(0, R, 0) + dir * R * .97f;
                e.Sphere(c, new Vector3(.065f, .11f, .04f), 12, Quaternion.LookRotation(dir), new Rect(.5f, .5f, 0, 0));
            }
            // naeratus: toru kaarena
            Vector3 prev = Vector3.zero;
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.Lerp(-38, 38, i / 12f), el = 9 + Mathf.Sin(i / 12f * Mathf.PI) * 9; // keskel madalam = naeratus
                var dir = Quaternion.Euler(el, a, 0) * Vector3.forward; var p = new Vector3(0, R, 0) + dir * R * .985f;
                if (i > 0) { var d = p - prev; e.Cyl((p + prev) / 2, .022f, d.magnitude, 8, Quaternion.FromToRotation(Vector3.up, d), new Rect(.5f, .5f, 0, 0), 0, false); }
                e.Sphere(p, Vector3.one * .022f, 8, Quaternion.identity, new Rect(.5f, .5f, 0, 0));
                prev = p;
            }
            e.Go("nägu", body, blk);
            var c2 = new MeshB();
            for (int s = -1; s <= 1; s += 2) { var dir = Quaternion.Euler(4, s * 40, 0) * Vector3.forward; c2.Sphere(new Vector3(0, R, 0) + dir * R * .96f, new Vector3(.07f, .045f, .02f), 10, Quaternion.LookRotation(dir), new Rect(.5f, .5f, 0, 0)); }
            c2.Go("põsed", body, pink);
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        public void Giggle() { giggle = 1.2f; }
        public void Teleport(Vector3 p) { pos = p; }
        public void Face(Vector3 p) { var d = U.Flat(p - pos); if (d.sqrMagnitude > .01f) yaw = U.Yaw(d); }
        public Vector3 Pos { get { return pos; } }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); t += dt;
            Vector3 goal = pos;
            if (Follow != null)
            {
                var f = Follow.position; var d = U.Flat(pos - f); float L = d.magnitude;
                // käib Klotsu kõrval (1,5 m paremal, veidi taga), mitte kaamera ja Klotsu vahel (robot 2: kollane pall iga kaadri all keskel)
                // kaamera parema käe poole, Klotsuga samal kaugusel kaamerast (robot 3: kaldal ikka kaadri all keskel)
                var cmR = Camera.main != null ? U.Flat(Camera.main.transform.right).normalized : Follow.right; if (cmR.sqrMagnitude < .01f) cmR = Follow.right;
                var side = f + cmR * 1.5f; side.y = pos.y;
                if (!Walkable(side)) { side = f - cmR * 1.5f; side.y = pos.y; }
                if (U.Flat(side - pos).magnitude > .7f && Walkable(side)) goal = side;
                else if (L > Dist) { goal = f + d / Mathf.Max(L, .001f) * Dist; }
                var look = U.Flat(f - pos); if (look.sqrMagnitude > .01f) yaw = U.DampAngle(yaw, U.Yaw(look), 5, dt);
            }
            var mv = U.Flat(goal - pos); bool moving = mv.magnitude > .2f;
            // hüpped: liikudes iga 0,45 s, paigal vahel väike põrge
            hopT += dt;
            float period = moving ? .45f : 1.6f;
            if (hopT > period) { hopT = 0; }
            float ph = hopT / period, hop = moving ? Mathf.Sin(ph * Mathf.PI) * .55f : (ph < .3f ? Mathf.Sin(ph / .3f * Mathf.PI) * .12f : 0);
            if (giggle > 0) { giggle -= dt; hop = Mathf.Abs(Mathf.Sin(giggle * 14)) * .25f; }
            if (moving)
            {
                var step = mv.normalized * Mathf.Min(mv.magnitude, 3.2f * dt);
                if (Walkable(pos + step) || !Walkable(pos)) pos += step;
            }
            pos.y = U.Damp(pos.y, Ground(pos), 12, dt);
            transform.position = pos + Vector3.up * hop; transform.rotation = Quaternion.Euler(0, yaw, 0);
            // kaamerale lähemal kui 2 m või kaamera–Klotsu joonel → peidus
            var cm = Camera.main; bool hide = false;
            if (cm != null)
            {
                var cp = cm.transform.position; var bc = pos + Vector3.up * .5f; hide = (bc - cp).sqrMagnitude < 4;
                if (!hide && Follow != null) { var ab = Follow.position + Vector3.up * .9f - cp; float tt = Vector3.Dot(bc - cp, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f); hide = tt > 0 && tt < .85f && (bc - cp - ab * tt).sqrMagnitude < .64f; }
            }
            if (hide != hidden) { hidden = hide; if (rends == null) rends = GetComponentsInChildren<Renderer>(true); foreach (var r in rends) if (r != null) r.enabled = !hide; }
            // lömastus maandumisel / venitus hüppes
            float sq = moving ? (ph < .08f || ph > .92f ? .18f : -.08f * Mathf.Sin(ph * Mathf.PI)) : Mathf.Sin(t * 2.2f) * .025f;
            squash = U.Damp(squash, sq, 18, dt);
            body.localScale = new Vector3(1 + squash * .6f, 1 - squash, 1 + squash * .6f);
        }
    }
}
