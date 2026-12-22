using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// Plays one-shot clips through a small pool of sources, loops one music clip, and mutes everything by
    /// silencing the listener. The mute choice is saved in <see cref="PlayerPrefs"/> under <see cref="MuteKey"/>.
    /// Add one to a long-lived object; it adds an <see cref="AudioListener"/> when the scene has none.
    /// </summary>
    public class SoundPlayer : MonoBehaviour
    {
        private const int PoolSize = 8;

        private readonly List<AudioSource> _sources = new List<AudioSource>();
        private int _next;

        public static SoundPlayer? Instance { get; private set; }

        /// <summary>Raised for every <see cref="Play"/> call, with or without a player or clip.</summary>
        public static event Action<AudioClip?, float, float>? Played;

        /// <summary>
        /// The <see cref="PlayerPrefs"/> key for the mute choice. Set it before <c>Awake</c> (add the
        /// component to an inactive object) or call <see cref="LoadMute"/> after changing it.
        /// </summary>
        public string MuteKey { get; set; } = "Arman.PrototypeKit.Muted";

        public IReadOnlyList<AudioSource> Sources => _sources;

        public AudioSource Music { get; private set; } = null!;

        public bool Muted { get; private set; }

        /// <summary>Raised when <see cref="Muted"/> changes, so a mute button's label can follow.</summary>
        public event Action<bool>? MuteChanged;

        /// <summary>
        /// Plays <paramref name="clip"/> once on the current player. Safe with no player or no clip: then the
        /// call is only reported through <see cref="Played"/>.
        /// </summary>
        public static void Play(AudioClip? clip, float pitch = 1, float volume = 1)
        {
            Played?.Invoke(clip, pitch, volume);
            if (Instance != null && clip != null)
            {
                Instance.PlayOne(clip, pitch, volume);
            }
        }

        public void PlayMusic(AudioClip clip, float volume = 0.35f)
        {
            Music.clip = clip;
            Music.loop = true;
            Music.volume = volume;
            Music.Play();
        }

        public void ToggleMute()
        {
            SetMuted(!Muted);
            PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
        }

        /// <summary>Reads the saved mute choice under <see cref="MuteKey"/> and applies it.</summary>
        public void LoadMute() => SetMuted(PlayerPrefs.GetInt(MuteKey, 0) == 1);

        private void Awake()
        {
            Instance = this;
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>();
            }

            for (var i = 0; i < PoolSize; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                _sources.Add(source);
            }

            Music = gameObject.AddComponent<AudioSource>();
            Music.playOnAwake = false;
            Music.loop = true;
            LoadMute();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void PlayOne(AudioClip clip, float pitch, float volume)
        {
            var source = _sources[_next];
            _next = (_next + 1) % _sources.Count;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        private void SetMuted(bool muted)
        {
            Muted = muted;
            AudioListener.volume = muted ? 0f : 1f;
            MuteChanged?.Invoke(muted);
        }
    }
}
