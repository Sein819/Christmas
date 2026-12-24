using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>소리 재생. 파일은 Assets/Dev/Audio에 있고 같은 이름으로 바꿔 넣으면 교체된다.</summary>
    public static class Sfx
    {
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>();
        static AudioSource[] pool; static int next; static AudioSource music; static GameObject host; static float musicVolume = .4f, musicNow; static readonly Dictionary<string, float> loopNow = new Dictionary<string, float>();
        const string MusicKey = "SnowVillage.Music", SfxKey = "SnowVillage.Sfx";
        /// <summary>설정에서 고른 크기(0~1). 게임을 꺼도 남는다.</summary>
        public static float MusicLevel { get; private set; } = 1f;
        public static float SfxLevel { get; private set; } = 1f;
        public static void SetMusicLevel(float v) { MusicLevel = v; PlayerPrefs.SetFloat(MusicKey, v); if (music) music.volume = musicNow * v; }
        public static void SetSfxLevel(float v) { SfxLevel = v; PlayerPrefs.SetFloat(SfxKey, v); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { clips.Clear(); loops.Clear(); loopNow.Clear(); pool = null; music = null; next = 0; }

        public static void Init(GameObject go, AudioClip[] list)
        {
            host = go; loops.Clear(); loopNow.Clear(); musicNow = 0; MusicLevel = PlayerPrefs.GetFloat(MusicKey, 1f); SfxLevel = PlayerPrefs.GetFloat(SfxKey, 1f); foreach (var c in list) if (c) clips[c.name] = c;
            pool = new AudioSource[14];
            for (int i = 0; i < pool.Length; i++) { pool[i] = go.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            music = go.AddComponent<AudioSource>(); music.loop = true; music.volume = 0;
        }
        public static void Play(string name, float pitch = 1f, float volume = .7f, float vary = .04f)
        {
            if (pool == null || !clips.TryGetValue(name, out var c)) return;
            var s = pool[next++ % pool.Length];
            s.Stop(); s.clip = c; s.volume = volume * SfxLevel; s.pitch = pitch * Random.Range(1f - vary, 1f + vary); s.Play();
        }
        public static void Music(string name, float volume = .4f)
        {
            musicVolume = volume;
            if (music == null || !clips.TryGetValue(name, out var c) || music.clip == c) return;
            music.clip = c; music.volume = musicNow = 0; music.Play();
        }
        /// <summary>매 프레임 원하는 크기를 넣으면 부드럽게 따라간다.</summary>
        public static void Loop(string name, float volume)
        {
            if (host == null || !clips.TryGetValue(name, out var c)) return;
            if (!loops.TryGetValue(name, out var s) || !s) { s = host.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; loops[name] = s; }
            loopNow.TryGetValue(name, out var now); loopNow[name] = now = Mathf.MoveTowards(now, volume, Time.unscaledDeltaTime * 1.5f); s.volume = now * SfxLevel;
            if (s.volume > .005f && !s.isPlaying) s.Play(); else if (s.volume <= .005f && s.isPlaying) s.Stop();
        }
        public static void Tick() { if (!music) return; musicNow = Mathf.MoveTowards(musicNow, musicVolume, Time.unscaledDeltaTime * .4f); music.volume = musicNow * MusicLevel; }
        public static void Duck(float to) { musicNow = Mathf.Min(musicNow, to); }
    }
}
