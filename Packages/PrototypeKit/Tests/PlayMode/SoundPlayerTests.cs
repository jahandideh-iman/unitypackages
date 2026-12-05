using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arman.PrototypeKit.Tests.PlayMode
{
    public class SoundPlayerTests
    {
        private const string TestMuteKey = "Arman.PrototypeKit.Tests.Muted";
        private readonly List<(AudioClip? Clip, float Pitch, float Volume)> _played =
            new List<(AudioClip?, float, float)>();
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _played.Clear();
            SoundPlayer.Played += Record;
            PlayerPrefs.DeleteKey(TestMuteKey);
        }

        [TearDown]
        public void TearDown()
        {
            SoundPlayer.Played -= Record;
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            PlayerPrefs.DeleteKey(TestMuteKey);
            AudioListener.volume = 1;
            UiKit.Theme = null;
        }

        private void Record(AudioClip? clip, float pitch, float volume) =>
            _played.Add((clip, pitch, volume));

        private SoundPlayer CreatePlayer()
        {
            var go = new GameObject("SoundPlayer");
            go.SetActive(false);
            _created.Add(go);
            var player = go.AddComponent<SoundPlayer>();
            player.MuteKey = TestMuteKey;
            go.SetActive(true);
            return player;
        }

        private AudioClip Tone()
        {
            var clip = AudioClip.Create("Tone", 4410, 1, 44100, false);
            _created.Add(clip);
            return clip;
        }

        [Test]
        public void Play_WithNoPlayerOrClip_IsSafe_AndReported()
        {
            Assert.That(SoundPlayer.Instance, Is.Null);
            var tone = Tone();

            Assert.DoesNotThrow(() => SoundPlayer.Play(tone, 1.2f, 0.5f));
            CreatePlayer();
            Assert.DoesNotThrow(() => SoundPlayer.Play(null));

            Assert.That(_played.Count, Is.EqualTo(2));
            Assert.That(_played[0], Is.EqualTo(((AudioClip?)tone, 1.2f, 0.5f)));
            Assert.That(_played[1].Clip, Is.Null);
        }

        [Test]
        public void Play_UsesTheSourcesInTurn()
        {
            var player = CreatePlayer();
            var tone = Tone();
            Assert.That(player.Sources.Count, Is.EqualTo(8));

            for (var i = 1; i <= 9; i++)
            {
                SoundPlayer.Play(tone, i);
            }

            Assert.That(player.Sources[0].pitch, Is.EqualTo(9));
            Assert.That(player.Sources[1].pitch, Is.EqualTo(2));
            Assert.That(player.Sources[7].pitch, Is.EqualTo(8));
        }

        [Test]
        public void ToggleMute_SilencesTheListener_RemembersIt_AndRaisesMuteChanged()
        {
            var player = CreatePlayer();
            var changes = new List<bool>();
            player.MuteChanged += changes.Add;
            Assert.That(player.Muted, Is.False);

            player.ToggleMute();

            Assert.That(player.Muted, Is.True);
            Assert.That(AudioListener.volume, Is.EqualTo(0));
            Assert.That(PlayerPrefs.GetInt(TestMuteKey, 0), Is.EqualTo(1));
            Assert.That(changes, Is.EqualTo(new[] { true }));

            Object.DestroyImmediate(player.gameObject);
            var next = CreatePlayer();
            Assert.That(next.Muted, Is.True, "the choice carries over to the next launch");

            next.ToggleMute();
            Assert.That(AudioListener.volume, Is.EqualTo(1));
            Assert.That(PlayerPrefs.GetInt(TestMuteKey, 1), Is.EqualTo(0));
        }

        [Test]
        public void Awake_AddsAListener_WhenTheSceneHasNone()
        {
            Assume.That(Object.FindAnyObjectByType<AudioListener>(), Is.Null);

            var player = CreatePlayer();

            Assert.That(player.GetComponent<AudioListener>(), Is.Not.Null);
        }

        [Test]
        public void Awake_AddsNoListener_WhenTheSceneHasOne()
        {
            var ears = new GameObject("Ears", typeof(AudioListener));
            _created.Add(ears);

            var player = CreatePlayer();

            Assert.That(player.GetComponent<AudioListener>(), Is.Null);
        }

        [Test]
        public void PlayMusic_LoopsTheClip_AtTheVolume()
        {
            var player = CreatePlayer();
            var tone = Tone();

            player.PlayMusic(tone, 0.25f);

            Assert.That(player.Music.clip, Is.SameAs(tone));
            Assert.That(player.Music.loop, Is.True);
            Assert.That(player.Music.volume, Is.EqualTo(0.25f));
        }

        [UnityTest]
        public IEnumerator Destroy_ClearsTheInstance()
        {
            var player = CreatePlayer();
            Assert.That(SoundPlayer.Instance, Is.SameAs(player));

            Object.Destroy(player.gameObject);
            yield return null;

            Assert.That(SoundPlayer.Instance, Is.Null);
        }

        [Test]
        public void UiKitButton_PlaysTheThemeClickSound()
        {
            var theme = ScriptableObject.CreateInstance<UiTheme>();
            _created.Add(theme);
            theme.ClickSound = Tone();
            theme.ClickVolume = 0.5f;
            UiKit.Theme = theme;
            var root = new GameObject("Root", typeof(RectTransform));
            _created.Add(root);
            var button = UiKit.Button(
                root.transform,
                "Go",
                Vector2.zero,
                new Vector2(100, 50),
                Color.white,
                () => { }
            );
            var quiet = UiKit.Button(
                root.transform,
                "Quiet",
                Vector2.zero,
                new Vector2(100, 50),
                Color.white,
                () => { },
                fx: false
            );

            button.onClick.Invoke();
            quiet.onClick.Invoke();

            Assert.That(_played.Count, Is.EqualTo(1));
            Assert.That(_played[0], Is.EqualTo(((AudioClip?)theme.ClickSound, 1f, 0.5f)));
        }
    }
}
