using System.Collections.Generic;
using UnityEngine;

namespace IBOfTwo
{
    /// Audio: pooled 3D one-shots, 2D UI sounds, crossfading music and an ambient loop.
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        readonly List<AudioSource> pool = new List<AudioSource>();
        AudioSource ui, ambient;
        AudioSource[] music = new AudioSource[2];
        int musicIdx;
        string currentMusic;
        float musicFade = 1f;

        public static void Ensure()
        {
            if (I != null) return;
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Sfx>();
            I.Init();
        }

        void Init()
        {
            ui = gameObject.AddComponent<AudioSource>(); ui.spatialBlend = 0; ui.ignoreListenerPause = true;
            ambient = gameObject.AddComponent<AudioSource>(); ambient.loop = true; ambient.spatialBlend = 0;
            for (int i = 0; i < 2; i++) { music[i] = gameObject.AddComponent<AudioSource>(); music[i].loop = true; music[i].spatialBlend = 0; music[i].ignoreListenerPause = true; }
            for (int i = 0; i < 24; i++) pool.Add(NewSource());
        }

        AudioSource NewSource()
        {
            var go = new GameObject("snd"); go.transform.SetParent(transform);
            var s = go.AddComponent<AudioSource>();
            s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 3f; s.maxDistance = 90f; s.dopplerLevel = 0;
            s.playOnAwake = false;
            return s;
        }

        static Settings S => SaveData.Current != null ? SaveData.Current.settings : new Settings();
        public static float SfxVol => S.master * S.sfx;

        public static void At(string prefix, Vector3 pos, float vol = 1f, float pitchVar = 0.08f, float maxDist = 90f)
        {
            if (I == null) return;
            var c = Res.Clip("sfx", prefix);
            if (c == null) return;
            I.PlayAt(c, pos, vol, pitchVar, maxDist);
        }

        void PlayAt(AudioClip c, Vector3 pos, float vol, float pitchVar, float maxDist)
        {
            AudioSource src = null;
            foreach (var s in pool) if (!s.isPlaying) { src = s; break; }
            if (src == null) { if (pool.Count < 48) { src = NewSource(); pool.Add(src); } else src = pool[Random.Range(0, pool.Count)]; }
            src.transform.position = pos;
            src.clip = c; src.maxDistance = maxDist;
            src.volume = vol * SfxVol;
            src.pitch = (1f + Random.Range(-pitchVar, pitchVar)) * (Time.timeScale < 0.9f ? 0.8f : 1f);
            src.Play();
        }

        public static void UI(string name, float vol = 0.7f)
        {
            if (I == null) return;
            var c = Res.Clip("ui", name);
            if (c != null) I.ui.PlayOneShot(c, vol * S.master * S.sfx);
        }

        public static void Music(string name, float fade = 1.5f)
        {
            if (I == null || I.currentMusic == name) return;
            I.currentMusic = name;
            I.musicIdx = 1 - I.musicIdx;
            var src = I.music[I.musicIdx];
            src.clip = string.IsNullOrEmpty(name) ? null : Res.Clip("music", name);
            src.volume = 0;
            if (src.clip != null) src.Play();
            I.musicFade = Mathf.Max(0.05f, fade);
        }

        public static void Ambient(string name)
        {
            if (I == null) return;
            var c = string.IsNullOrEmpty(name) ? null : Res.Clip("amb", name);
            if (I.ambient.clip == c) return;
            I.ambient.clip = c;
            if (c != null) I.ambient.Play(); else I.ambient.Stop();
        }

        void Update()
        {
            float mv = S.master * S.music;
            for (int i = 0; i < 2; i++)
            {
                float target = i == musicIdx ? mv : 0f;
                music[i].volume = Mathf.MoveTowards(music[i].volume, target, Time.unscaledDeltaTime / musicFade * Mathf.Max(0.01f, mv));
                if (i != musicIdx && music[i].volume <= 0.001f && music[i].isPlaying) music[i].Stop();
                music[i].pitch = Time.timeScale < 0.9f && Time.timeScale > 0.01f ? 0.85f : 1f;
            }
            ambient.volume = 0.35f * S.master * S.sfx;
        }
    }
}
