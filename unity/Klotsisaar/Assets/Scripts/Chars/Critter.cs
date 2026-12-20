// GLB-tegelane (dinosaurus jt): liigub punktist punkti, animatsioon kiiruse järgi, pöörab sujuvalt, vaatab
using System;
using UnityEngine;

namespace Klotsi
{
    public class Critter : MonoBehaviour
    {
        public GlbAnim A; public float H = 1.2f;
        public Vector3 Pos; public float Yaw; float faceYaw = float.NaN;
        public Func<Vector3, float> Ground = p => 0;
        Vector3 goal; bool going; float spd; Action done; public float Spin, SpinV; public float Hop;
        public float WalkNat = 1, RunNat = 3; // klipi loomulik kiirus (m/s) – jalg ei libise
        public string IdleClip = "Idle"; string oneShot; float oneT;

        /// klipi loomulik kiirus mudeli päris kõrgusel (kiirused.json) → skaleeri meie kõrgusele
        public Critter Nat(float walk, float run, float srcH) { float k = H / srcH; WalkNat = walk * k; RunNat = run * k; return this; }
        public static Critter Make(Glb g, Transform parent, string name, float h, System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Vector2Int, Color>> tint, Vector3 p, float yaw, bool facesMinusZ = false)
        {
            var go = g.Spawn(parent, name, h, tint, null, facesMinusZ);
            var c = go.AddComponent<Critter>(); c.A = go.GetComponent<GlbAnim>(); c.H = h; c.Pos = p; c.Yaw = yaw;
            c.WalkNat = .62f * h; c.RunNat = 1.7f * h;
            c.A.Play(c.IdleClip, 0); c.Place(); return c;
        }
        public void GoTo(Vector3 p, float speed, Action d = null) { goal = p; going = true; spd = speed; done = d; faceYaw = float.NaN; oneShot = null; }
        public void Face(Vector3 p) { var d = p - Pos; d.y = 0; if (d.sqrMagnitude > .001f) faceYaw = U.Yaw(d); }
        public void Teleport(Vector3 p, float yaw) { Pos = p; Yaw = yaw; going = false; faceYaw = float.NaN; Place(); }
        /// üks animatsioon (nt "Jump", "Yes", "HitReact"), siis tagasi puhkusesse
        public void Do(string clip, float speed = 1, bool loop = false, float fade = .15f) { oneShot = loop ? null : clip; oneT = 0; A.Play(clip, fade, loop, speed); if (loop) IdleClip = clip; }
        public void Idle(string clip = "Idle") { IdleClip = clip; oneShot = null; A.Play(clip, .25f); }
        public bool Busy { get { return going || oneShot != null; } }

        void Update()
        {
            float dt = Time.deltaTime;
            if (going)
            {
                var d = goal - Pos; d.y = 0; float L = d.magnitude;
                if (L < .08f) { going = false; A.Play(IdleClip, .25f); var cb = done; done = null; if (cb != null) cb(); }
                else
                {
                    float s = Mathf.Min(spd, L * 3 + .3f); Pos += d / L * s * dt; Yaw = U.DampAngle(Yaw, U.Yaw(d), 8, dt);
                    bool run = spd > WalkNat * 1.6f;
                    A.Play(run ? "Run" : "Walk", .2f, true, s / (run ? RunNat : WalkNat));
                }
            }
            else if (!float.IsNaN(faceYaw)) Yaw = U.DampAngle(Yaw, faceYaw, 6, dt);
            if (oneShot != null) { oneT += dt; if (A.Done || oneT > A.Len(oneShot) / Mathf.Max(.1f, A.Speed) + .05f) { oneShot = null; A.Play(IdleClip, .25f); } }
            if (SpinV != 0) { Spin += SpinV * dt; if (Mathf.Abs(Spin) >= 360) { Spin = 0; SpinV = 0; } }
            Pos.y = U.Damp(Pos.y, Ground(Pos), 14, dt);
            Place();
        }
        void Place() { transform.position = Pos + Vector3.up * Hop; transform.rotation = Quaternion.Euler(0, Yaw + Spin, 0); }
    }
}
