using System.Collections.Generic;
using UnityEngine;

namespace Krakatuk
{
    public enum Sfx { Click, Crack, Partial, Under, Crush, Timeout, Wave, Win, Lose }
    public enum Music { Menu, Game, Boss, Win }

    /// <summary>
    /// Clips come from Resources/Audio by name (sfx_crack, music_game, …).
    /// A missing file is simply silent, so the game runs before audio is added.
    /// Browsers unlock audio only after a user gesture: start music from a button click.
    /// </summary>
    public sealed class AudioService
    {
        const string MuteKey = "mute";

        readonly AudioSource music, sfx;
        readonly Dictionary<string, AudioClip> cache = new();
        Music? current;

        public AudioService(Transform parent)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);
            music = go.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = 0.5f;
            music.playOnAwake = false;
            sfx = go.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            AudioListener.volume = Muted ? 0f : 1f;
        }

        public bool Muted => PlayerPrefs.GetInt(MuteKey, 0) == 1;

        public void ToggleMute()
        {
            PlayerPrefs.SetInt(MuteKey, Muted ? 0 : 1);
            PlayerPrefs.Save();
            AudioListener.volume = Muted ? 0f : 1f;
        }

        public void Play(Sfx id, float pitchJitter = 0.06f)
        {
            var clip = Load("sfx_" + Snake(id.ToString()));
            if (clip == null) return;
            sfx.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            sfx.PlayOneShot(clip);
        }

        public void PlayMusic(Music id)
        {
            if (current == id && music.isPlaying) return;
            current = id;
            var clip = Load("music_" + Snake(id.ToString()));
            music.Stop();
            if (clip == null) return;
            music.clip = clip;
            music.Play();
        }

        /// <summary>Silence the music (cutscenes have their own sound); the next PlayMusic starts it again.</summary>
        public void StopMusic()
        {
            music.Stop();
            current = null;
        }

        AudioClip Load(string name)
        {
            if (!cache.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + name);
                cache[name] = clip;
            }
            return clip;
        }

        static string Snake(string s) => s.ToLowerInvariant();
    }
}
