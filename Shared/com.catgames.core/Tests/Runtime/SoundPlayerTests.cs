using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Core.Audio;
using CatGames.Core.Settings;

namespace CatGames.Core.Tests
{
    /// <summary>소리 재생기: 같은 소리의 수와 틈, 변형 고르기, 자리 뺏기, 멈춤과 이어 틀기, 곡 바꾸기, 설정 음량.</summary>
    public sealed class SoundPlayerTests
    {
        private const int Rate = 44100;
        private const float Long = 5f;
        private const float Tolerance = 0.001f;

        private readonly List<Object> _made = new List<Object>();
        private SoundPlayer _player;
        private DeviceSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = DeviceSettings.CreateVolatile();
            _player = SoundPlayer.Create(_settings, 4);
            _made.Add(new GameObject("Listener", typeof(AudioListener)));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player.gameObject);
            foreach (Object made in _made) Object.DestroyImmediate(made);
            _made.Clear();
        }

        [Test]
        public void Play_MoreThanMaxVoices_ReplacesTheOldest()
        {
            var cue = new SoundCue(new[] { Clip(Long) }, maxVoices: 2);
            SoundHandle first = _player.Play(cue);
            SoundHandle second = _player.Play(cue);
            SoundHandle third = _player.Play(cue);

            Assert.IsFalse(_player.IsPlaying(first), "가장 오래된 것이 자리를 내준다");
            Assert.IsTrue(_player.IsPlaying(second));
            Assert.IsTrue(_player.IsPlaying(third));
            Assert.AreEqual(2, _player.ActiveVoices);
        }

        [Test]
        public void Play_SoonerThanMinInterval_IsDropped()
        {
            var cue = new SoundCue(new[] { Clip(Long) }, maxVoices: 4, minInterval: 10f);

            Assert.IsTrue(_player.Play(cue).IsValid);
            Assert.IsFalse(_player.Play(cue).IsValid);
            Assert.AreEqual(1, _player.ActiveVoices);
        }

        [Test]
        public void Play_WithVariations_NeverRepeatsTheLastOne()
        {
            var cue = new SoundCue(new[] { Clip(Long), Clip(Long), Clip(Long) });
            AudioClip last = null;
            var heard = new HashSet<AudioClip>();
            _player.Played += (played, clip, volume, pitch) =>
            {
                Assert.AreNotSame(last, clip, "바로 앞의 변형이 또 났다");
                last = clip;
                heard.Add(clip);
            };

            for (int i = 0; i < 60; i++) _player.Play(cue);

            Assert.AreEqual(3, heard.Count);
        }

        [Test]
        public void Play_WhenFull_TakesOnlyFromEqualOrLowerPriority()
        {
            var loud = new SoundCue(new[] { Clip(Long) }, maxVoices: 4, priority: 5);
            for (int i = 0; i < 4; i++) _player.Play(loud);

            Assert.IsFalse(_player.Play(new SoundCue(new[] { Clip(Long) }, priority: 1)).IsValid, "낮은 소리는 높은 소리를 끊지 못한다");
            Assert.IsTrue(_player.Play(new SoundCue(new[] { Clip(Long) }, priority: 6)).IsValid);
        }

        [Test]
        public void Play_PitchAndVolume_StayInTheCuesRange()
        {
            var cue = new SoundCue(new[] { Clip(Long) }, volume: 0.5f, pitchJitter: 0.04f);
            _settings.SetSfxVolume(0.5f);
            _player.Played += (played, clip, volume, pitch) =>
            {
                Assert.AreEqual(0.2f, volume, Tolerance, "소리 × 부른 값 × 설정");
                Assert.That(pitch, Is.InRange(0.959f, 1.041f));
            };
            for (int i = 0; i < 30; i++) _player.Play(cue, 0.8f);
        }

        [UnityTest]
        public IEnumerator Voices_WhenClipEnds_AreFreedButLoopsStayUntilStopped()
        {
            SoundHandle brief = _player.Play(new SoundCue(new[] { Clip(0.05f) }));
            SoundHandle loop = _player.Play(new SoundCue(new[] { Clip(0.05f) }, loop: true));
            yield return Wait(0.4f);

            Assert.IsFalse(_player.IsPlaying(brief));
            Assert.IsTrue(_player.IsPlaying(loop));

            _player.Stop(loop, 0.02f);
            yield return Wait(0.2f);
            Assert.IsFalse(_player.IsPlaying(loop));
        }

        [UnityTest]
        public IEnumerator Pause_HoldsSoundsButLetsNewOnesPlay()
        {
            SoundHandle held = _player.Play(new SoundCue(new[] { Clip(0.15f) }));
            _player.PauseSounds();
            SoundHandle tap = _player.Play(new SoundCue(new[] { Clip(0.05f) }));
            Assert.IsTrue(_player.IsPlaying(tap), "멈춘 동안에도 단추 소리는 난다");
            yield return Wait(0.5f);
            Assert.IsTrue(_player.IsPlaying(held), "멈춘 소리는 흐르지 않는다");
            Assert.IsFalse(_player.IsPlaying(tap));

            _player.ResumeSounds();
            yield return Wait(0.5f);
            Assert.IsFalse(_player.IsPlaying(held));
        }

        [UnityTest]
        public IEnumerator Music_Changed_FadesOverAndKeepsOneSong()
        {
            AudioClip first = Clip(Long);
            AudioClip second = Clip(Long);
            _player.PlayMusic(first, 0.6f, true, 0f);
            Assert.AreSame(first, _player.CurrentMusic);
            yield return null;
            Assert.IsTrue(_player.IsMusicPlaying);

            _player.PlayMusic(second, 0.6f, true, 0.1f);
            yield return Wait(0.4f);
            Assert.AreSame(second, _player.CurrentMusic);
            Assert.AreEqual(1, PlayingSources(), "앞 곡은 끝났다");

            _settings.SetMusicVolume(0.5f);
            _player.SetMusicDuck(0.5f, 0f);
            yield return null;
            Assert.AreEqual(0.15f, LoudestSource(), Tolerance, "곡 × 설정 × 낮춤");

            _player.StopMusic(0.05f);
            yield return Wait(0.2f);
            Assert.IsNull(_player.CurrentMusic);
            Assert.AreEqual(0, PlayingSources());
        }

        private int PlayingSources()
        {
            int count = 0;
            foreach (AudioSource source in _player.GetComponents<AudioSource>())
            {
                if (source.isPlaying) count++;
            }

            return count;
        }

        private float LoudestSource()
        {
            float loudest = 0f;
            foreach (AudioSource source in _player.GetComponents<AudioSource>())
            {
                if (source.isPlaying) loudest = Mathf.Max(loudest, source.volume);
            }

            return loudest;
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        private AudioClip Clip(float seconds)
        {
            AudioClip clip = AudioClip.Create("Test", Mathf.CeilToInt(Rate * seconds), 1, Rate, false);
            _made.Add(clip);
            return clip;
        }
    }
}
