using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>소리 재생. 파일은 Assets/Dev/Audio에 있고 같은 이름으로 바꿔 넣으면 교체된다.</summary>
    public static class Sfx
    {
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>();
        static AudioSource[] pool; static int next; static AudioSource music; static GameObject host; static float musicVolume = .4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { clips.Clear(); loops.Clear(); pool = null; music = null; next = 0; }

        public static void Init(GameObject go, AudioClip[] list)
        {
            host = go; foreach (var c in list) if (c) clips[c.name] = c;
            pool = new AudioSource[14];
            for (int i = 0; i < pool.Length; i++) { pool[i] = go.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            music = go.AddComponent<AudioSource>(); music.loop = true; music.volume = 0;
        }
        public static void Play(string name, float pitch = 1f, float volume = .7f, float vary = .04f)
        {
            if (pool == null || !clips.TryGetValue(name, out var c)) return;
            var s = pool[next++ % pool.Length];
            s.Stop(); s.clip = c; s.volume = volume; s.pitch = pitch * Random.Range(1f - vary, 1f + vary); s.Play();
        }
        public static void Music(string name, float volume = .4f)
        {
            musicVolume = volume;
            if (music == null || !clips.TryGetValue(name, out var c) || music.clip == c) return;
            music.clip = c; music.volume = 0; music.Play();
        }
        /// <summary>매 프레임 원하는 크기를 넣으면 부드럽게 따라간다.</summary>
        public static void Loop(string name, float volume)
        {
            if (host == null || !clips.TryGetValue(name, out var c)) return;
            if (!loops.TryGetValue(name, out var s) || !s) { s = host.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; loops[name] = s; }
            s.volume = Mathf.MoveTowards(s.volume, volume, Time.unscaledDeltaTime * 1.5f);
            if (s.volume > .005f && !s.isPlaying) s.Play(); else if (s.volume <= .005f && s.isPlaying) s.Stop();
        }
        public static void Tick() { if (music) music.volume = Mathf.MoveTowards(music.volume, musicVolume, Time.unscaledDeltaTime * .4f); }
        public static void Duck(float to) { if (music) music.volume = Mathf.Min(music.volume, to); }
    }
}
