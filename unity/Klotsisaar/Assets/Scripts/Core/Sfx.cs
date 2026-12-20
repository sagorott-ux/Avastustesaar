// Heli: hääled (Otti PRO-kloon, Resources/Voice), protseduursed efektid ja taustad, rahulik muusika
// Salvestusrežiimis (Capture) logitakse iga heli aeg → tools/unity/mux.py paneb video heli kokku
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Klotsi
{
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        const int SR = 44100;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, string> voiceIdx = new Dictionary<string, string>();
        AudioSource voice, music, amb; readonly List<AudioSource> pool = new List<AudioSource>();
        public static readonly List<string> Log = new List<string>();
        public static bool Logging; public static float LogT0;
        public float MusicVol = .32f, AmbVol = .45f;

        public static Sfx Make(Transform parent)
        {
            var go = new GameObject("Heli"); go.transform.SetParent(parent, false);
            var s = go.AddComponent<Sfx>(); I = s; s.Init(); return s;
        }
        void Init()
        {
            voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.volume = 1;
            music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.playOnAwake = false; music.volume = 0;
            amb = gameObject.AddComponent<AudioSource>(); amb.loop = true; amb.playOnAwake = false; amb.volume = 0;
            for (int i = 0; i < 8; i++) { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; pool.Add(a); }
            foreach (var ix in new[] { "index", "index_kord1", "index_linn", "index_palved", "index_avastused", "index_saladus", "index_vabaaeg", "index_retked", "index_paev", "index_leiud", "index_seiklused", "index_oskused", "index_jatku", "index_jatku2", "index_seiklused2", "index_puhad" }) // 03.12 Kuressaare loo hääled (tools/kuressaare/lugu/haaled_unity.py)
            {
                var idx = Resources.Load<TextAsset>("Voice/" + ix); if (idx == null) continue;
                foreach (var line in idx.text.Split('\n')) { var p = line.Split('\t'); if (p.Length >= 2) voiceIdx[p[1].Trim()] = p[0].Trim(); }
            }
        }
        static float LogTime { get { return Time.time - LogT0; } }
        static void L(string kind, string name, float vol) { if (Logging) Log.Add(LogTime.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + "\t" + kind + "\t" + name + "\t" + vol.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)); }

        /// ütle lause (tekst = võti app/aud/dino.json-is, nt "@kiku:Oi! Ma jäin kinni!"); tagastab kestuse
        public float Say(string text)
        {
            string id; AudioClip c = null;
            if (voiceIdx.TryGetValue(text, out id)) c = Resources.Load<AudioClip>("Voice/" + id);
            if (c == null) { Debug.LogWarning("[K] hääl puudub: " + text); return 1.2f + text.Length * .055f; }
            voice.Stop(); voice.clip = c; voice.Play(); L("voice", text, 1); speakEnd = Time.time + c.length;
            return c.length;
        }
        float speakEnd;
        /// mänguaja järgi (salvestuses Time.captureFramerate – heliseade võib puududa)
        public bool Speaking { get { return Time.time < speakEnd; } }

        public void Play(string name, float vol = 1, float pitch = 1)
        {
            var c = Clip(name); if (c == null) return;
            foreach (var a in pool) if (!a.isPlaying) { a.clip = c; a.volume = vol; a.pitch = pitch; a.Play(); L("sfx", name + "@" + pitch.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), vol); return; }
        }
        public void Ambience(string name, float vol) { var c = Clip(name); if (c == null) return; if (amb.clip != c) { amb.clip = c; amb.Play(); L("amb", name, vol); } AmbVol = vol; }
        public void Music(bool on) { if (music.clip == null) { music.clip = Clip("music"); music.Play(); L("music", "music", MusicVol); } musicOn = on; L("musicvol", "music", on ? MusicVol : 0); }
        bool musicOn;
        void Update()
        {
            music.volume = Mathf.MoveTowards(music.volume, musicOn ? MusicVol : 0, Time.deltaTime * .3f);
            amb.volume = Mathf.MoveTowards(amb.volume, AmbVol, Time.deltaTime * .5f);
            // hääle ajal muusika vaiksemaks
            if (Speaking) music.volume = Mathf.Min(music.volume, MusicVol * .55f);
        }

        // ---------- protseduursed helid ----------
        public AudioClip Clip(string n)
        {
            AudioClip c; if (clips.TryGetValue(n, out c)) return c;
            float[] d = Gen(n); if (d == null) return null;
            c = AudioClip.Create(n, d.Length, 1, SR, false); c.SetData(d, 0); clips[n] = c; return c;
        }
        static float Noise(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xffff) / 32768f - 1; }

        static float[] Gen(string n)
        {
            uint s = 12345; float[] d;
            switch (n)
            {
                case "puhh": // aurulõhe: kahin, mis tõuseb ja vaibub
                    d = new float[(int)(SR * 1.1f)]; { float lp = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR, env = Mathf.Min(1, t * 12) * Mathf.Exp(-t * 3.2f); lp += (Noise(ref s) - lp) * (.08f + .2f * env); d[i] = lp * env * 2.2f; } }
                    return d;
                case "pahh": case "geiser": // geisri purse: tugev kahin + mullid
                    d = new float[(int)(SR * (n == "pahh" ? 1.6f : 2.4f))]; { float lp = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR, env = Mathf.Min(1, t * 20) * Mathf.Exp(-t * (n == "pahh" ? 1.8f : 1.1f)); lp += (Noise(ref s) - lp) * .35f; float bub = Mathf.Sin(t * 2 * Mathf.PI * (180 + 60 * Mathf.Sin(t * 31))) * .15f * Mathf.Max(0, Mathf.Sin(t * 47)); d[i] = (lp * .9f + bub) * env; } }
                    return d;
                case "plumps": // pehme kukkumine
                    d = new float[(int)(SR * .5f)]; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = (Mathf.Sin(t * 2 * Mathf.PI * (90 - t * 80)) * .9f + Noise(ref s) * .2f * Mathf.Exp(-t * 40)) * Mathf.Exp(-t * 9); }
                    return d;
                case "plarts": // muda
                    d = new float[(int)(SR * .6f)]; { float lp = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; lp += (Noise(ref s) - lp) * .12f; d[i] = (lp * 1.6f + Mathf.Sin(t * 2 * Mathf.PI * (140 - t * 120)) * .5f) * Mathf.Exp(-t * 7); } }
                    return d;
                case "bumm": // trampimine
                    d = new float[(int)(SR * .7f)]; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = Mathf.Sin(t * 2 * Mathf.PI * (60 - t * 30)) * Mathf.Exp(-t * 6) + Noise(ref s) * .15f * Mathf.Exp(-t * 30); }
                    return d;
                case "tip": d = new float[(int)(SR * .12f)]; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = Mathf.Sin(t * 2 * Mathf.PI * 1100) * Mathf.Exp(-t * 45) * .5f; } return d;
                case "boing": d = new float[(int)(SR * .35f)]; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = Mathf.Sin(2 * Mathf.PI * (220 * t + 600 * t * t)) * Mathf.Exp(-t * 7) * .5f; } return d;
                case "rumble": // kauge mürin
                    d = new float[SR * 3]; { float lp = 0, lp2 = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; lp += (Noise(ref s) - lp) * .01f; lp2 += (lp - lp2) * .02f; d[i] = lp2 * 18 * Mathf.Sin(Mathf.PI * t / 3); } }
                    return d;
                case "chime": d = new float[SR * 2]; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = (Mathf.Sin(t * 2 * Mathf.PI * 1318) + .6f * Mathf.Sin(t * 2 * Mathf.PI * 1976) + .3f * Mathf.Sin(t * 2 * Mathf.PI * 2637)) * Mathf.Exp(-t * 2.2f) * .22f; } return d;
                case "portal": d = new float[SR * 3]; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; float f = 220 + 40 * Mathf.Sin(t * 3); d[i] = (Mathf.Sin(t * 2 * Mathf.PI * f) * .3f + Mathf.Sin(t * 2 * Mathf.PI * f * 1.5f) * .2f + Mathf.Sin(t * 2 * Mathf.PI * f * 2.01f) * .1f) * Mathf.Sin(Mathf.PI * t / 3) * .5f; } return d;
                case "step": d = new float[(int)(SR * .08f)]; { float lp = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; lp += (Noise(ref s) - lp) * .25f; d[i] = lp * Mathf.Exp(-t * 60) * .6f; } } return d;
                case "amb_island": return Amb(18, true);
                case "amb_valley": return Amb(18, false);
                case "music": return Music();
            }
            return null;
        }
        /// taust: tuul/lained + linnud (saar) või ritsikad + kauged hüüded (org); sujuv kordus
        static float[] Amb(float sec, bool island)
        {
            int L = (int)(SR * sec); var d = new float[L]; uint s = 777; float lp = 0, lp2 = 0;
            for (int i = 0; i < L; i++)
            {
                float t = i / (float)SR; lp += (Noise(ref s) - lp) * (island ? .04f : .02f); lp2 += (lp - lp2) * .05f;
                float wave = island ? (.5f + .5f * Mathf.Sin(t * Mathf.PI * 2 / 6f)) : .4f;
                d[i] = lp2 * 3.5f * wave;
            }
            var rnd = new System.Random(5);
            int n = island ? 22 : 30;
            for (int k = 0; k < n; k++)
            {
                float t0 = (float)rnd.NextDouble() * (sec - 1.5f), f0 = island ? 2200 + (float)rnd.NextDouble() * 1800 : 4200 + (float)rnd.NextDouble() * 900;
                int len = (int)(SR * (island ? .5f : .9f));
                for (int j = 0; j < len; j++)
                {
                    float t = j / (float)SR; int i = (int)(t0 * SR) + j; if (i >= L) break;
                    float e = island ? Mathf.Max(0, Mathf.Sin(t * 26)) * Mathf.Exp(-t * 4) : Mathf.Max(0, Mathf.Sin(t * 60)) * Mathf.Sin(Mathf.PI * t / .9f);
                    float f = island ? f0 + 500 * Mathf.Sin(t * 40) : f0;
                    d[i] += Mathf.Sin(2 * Mathf.PI * f * t) * e * (island ? .06f : .025f);
                }
            }
            for (int i = 0; i < SR / 2; i++) { float k = i / (SR / 2f); d[i] = d[i] * k + d[L - SR / 2 + i] * (1 - k); }
            return d;
        }
        /// rahulik muusika: pentatooniline näpitsakord + pehme pad, 32 takti 84 lööki/min
        static float[] Music()
        {
            float bpm = 84, beat = 60 / bpm; int bars = 16; int L = (int)(SR * beat * 4 * bars); var d = new float[L];
            int[][] chords = { new[] { 0, 4, 7, 11 }, new[] { 9, 12, 16, 19 }, new[] { 5, 9, 12, 16 }, new[] { 7, 11, 14, 17 } };
            int[] pent = { 0, 2, 4, 7, 9, 12, 14, 16 };
            var rnd = new System.Random(3);
            for (int b = 0; b < bars; b++)
            {
                var ch = chords[b % 4];
                int b0 = (int)(b * 4 * beat * SR), bl = (int)(4 * beat * SR);
                for (int j = 0; j < bl && b0 + j < L; j++)
                {   // pad
                    float t = j / (float)SR, env = Mathf.Min(1, t * 2) * Mathf.Min(1, (4 * beat - t) * 2);
                    float v = 0; foreach (var nn in ch) { float f = 130.81f * Mathf.Pow(2, nn / 12f); v += Mathf.Sin(2 * Mathf.PI * f * t) * .5f + Mathf.Sin(2 * Mathf.PI * f * 1.002f * t) * .5f; }
                    d[b0 + j] += v * env * .028f;
                }
                for (int k = 0; k < 8; k++)
                {   // näpits
                    if (rnd.NextDouble() < .3) continue;
                    int nn = pent[rnd.Next(pent.Length)] + (k % 4 == 0 ? ch[0] % 12 : 0); float f = 523.25f * Mathf.Pow(2, nn / 12f);
                    int st = b0 + (int)(k * beat / 2 * SR); int len = (int)(SR * 1.2f);
                    for (int j = 0; j < len && st + j < L; j++) { float t = j / (float)SR; d[st + j] += (Mathf.Sin(2 * Mathf.PI * f * t) + .3f * Mathf.Sin(4 * Mathf.PI * f * t)) * Mathf.Exp(-t * 4.5f) * .07f; }
                }
            }
            return d;
        }

        /// salvestus: kirjuta kõik loodud helid WAV-ina (mux.py jaoks)
        public void DumpClips(string dir)
        {
            Directory.CreateDirectory(dir);
            foreach (var n in new[] { "puhh", "pahh", "geiser", "plumps", "plarts", "bumm", "tip", "boing", "rumble", "chime", "portal", "step", "amb_island", "amb_valley", "music" })
            {
                var d = Gen(n); if (d == null) continue;
                using (var f = new BinaryWriter(File.Create(Path.Combine(dir, n + ".wav"))))
                {
                    int bytes = d.Length * 2;
                    f.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); f.Write(36 + bytes); f.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); f.Write(16); f.Write((short)1); f.Write((short)1); f.Write(SR); f.Write(SR * 2); f.Write((short)2); f.Write((short)16);
                    f.Write(System.Text.Encoding.ASCII.GetBytes("data")); f.Write(bytes);
                    foreach (var v in d) f.Write((short)Mathf.Clamp(v * 32000, -32767, 32767));
                }
            }
        }
    }
}
