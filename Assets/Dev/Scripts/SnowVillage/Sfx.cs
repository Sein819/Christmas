using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>모든 소리를 코드로 합성한다. 배경음은 '고요한 밤'(1818, 퍼블릭 도메인) 오르골.</summary>
    public static class Sfx
    {
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource[] pool; static int next; static AudioSource music;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { clips.Clear(); pool = null; music = null; next = 0; }

        public static void Init(GameObject host)
        {
            pool = new AudioSource[10];
            for (int i = 0; i < pool.Length; i++) { pool[i] = host.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            music = host.AddComponent<AudioSource>(); music.loop = true; music.volume = .32f;
            var rnd = new System.Random(3);
            float N() => (float)rnd.NextDouble() * 2 - 1;
            float S(float f, float t) => Mathf.Sin(6.28318f * f * t);
            Add("pop", .13f, (t, k) => S(420 + 900 * k, t) * (1 - k) * .5f);
            Add("bonk", .22f, (t, k) => (S(150 - 70 * k, t) + N() * .25f) * (1 - k) * (1 - k) * .8f);
            Add("dash", .35f, (t, k) => N() * Mathf.Sin(k * 3.14f) * (1 - k) * .4f);
            Add("hit", .5f, (t, k) => (S(90 - 40 * k, t) + N() * .5f * (1 - k) + S(660, t) * .2f) * (1 - k) * (1 - k));
            Add("horn", .6f, (t, k) => (Mathf.Sign(S(196, t)) + Mathf.Sign(S(247, t))) * .13f * Mathf.Min(1, (1 - k) * 6));
            Add("crack", .4f, (t, k) => N() * (Mathf.Repeat(t * 23, 1) < .25f ? 1 : .1f) * (1 - k) * .7f);
            Add("splash", .7f, (t, k) => N() * (1 - k) * (1 - k) * .5f + S(200 + 300 * k, t) * (1 - k) * .15f);
            Add("click", .05f, (t, k) => S(900, t) * (1 - k) * .35f);
            float low = 0;
            Add("shake", 1.1f, (t, k) => { low = Mathf.Lerp(low, N(), .08f); return low * 2.2f * (.6f + .4f * S(9, t)) * (1 - k); });
            Add("sting", 1.5f, (t, k) => { float s = 0; int[] f = { 523, 659, 784, 1047 }; for (int i = 0; i < 4; i++) { float u = t - i * .13f; if (u > 0) s += S(f[i], u) * Mathf.Exp(-u * 3.5f) * .3f; } return s; });
            clips["music"] = Music();
            music.clip = clips["music"]; music.Play();
        }

        static void Add(string name, float len, System.Func<float, float, float> f)
        {
            int n = (int)(len * Rate); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float edge = Mathf.Min(1f, Mathf.Min(i, n - 1 - i) / (Rate * .005f));
                d[i] = Mathf.Clamp(f(i / (float)Rate, i / (float)n), -1, 1) * edge;
            }
            var c = AudioClip.Create(name, n, 1, Rate, false); c.SetData(d, 0); clips[name] = c;
        }

        static AudioClip Music()
        {
            // (MIDI 음, 8분음표 길이). 0은 쉼표.
            int[] m = {
                67,3,69,1,67,2,64,6, 67,3,69,1,67,2,64,6, 74,4,74,2,71,6, 72,4,72,2,67,6,
                69,4,69,2,72,3,71,1,69,2, 67,3,69,1,67,2,64,6, 69,4,69,2,72,3,71,1,69,2, 67,3,69,1,67,2,64,6,
                74,4,74,2,77,3,74,1,71,2, 72,6,76,6, 72,3,67,1,64,2,67,3,65,1,62,2, 60,12 };
            int[] bass = { 48, 48, 48, 48, 43, 43, 48, 48, 53, 53, 48, 48, 53, 53, 48, 48, 43, 43, 48, 48, 48, 43, 48, 48 };
            const float step = .3f;
            int total = 0; for (int i = 1; i < m.Length; i += 2) total += m[i];
            var d = new float[(int)(total * step * Rate)];
            int at = 0;
            for (int i = 0; i < m.Length; i += 2) { if (m[i] > 0) Pluck(d, at * step, m[i] + 12, .2f, 2.4f); at += m[i + 1]; }
            for (int i = 0; i < bass.Length && i * 6 < total; i++)
            {
                Pluck(d, i * 6 * step, bass[i] + 12, .12f, 1.6f);
                Pluck(d, (i * 6 + 2) * step, bass[i] + 19, .07f, 2f);
                Pluck(d, (i * 6 + 4) * step, bass[i] + 24, .07f, 2f);
            }
            var c = AudioClip.Create("music", d.Length, 1, Rate, false); c.SetData(d, 0); return c;
        }
        static void Pluck(float[] d, float start, int midi, float vol, float decay)
        {
            float f = 440f * Mathf.Pow(2, (midi - 69) / 12f); int s = (int)(start * Rate), n = (int)(2.2f * Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, a = Mathf.Min(1, i / 60f) * Mathf.Exp(-t * decay) * vol;
                d[(s + i) % d.Length] += (Mathf.Sin(6.28318f * f * t) + .25f * Mathf.Sin(6.28318f * f * 4 * t) * Mathf.Exp(-t * 6)) * a;
            }
        }

        public static void Play(string name, float pitch = 1f)
        {
            if (pool == null || !clips.TryGetValue(name, out var c)) return;
            var s = pool[next++ % pool.Length];
            s.pitch = pitch * Random.Range(.95f, 1.05f); s.PlayOneShot(c, .75f);
        }
        public static void MusicMood(float pitch, float volume) { if (music) { music.pitch = pitch; music.volume = volume; } }
    }
}
