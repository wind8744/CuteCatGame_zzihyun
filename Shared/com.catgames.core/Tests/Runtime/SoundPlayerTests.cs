using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Core.Audio;
using CatGames.Core.Settings;

namespace CatGames.Core.Tests
{
    /// <summary>소리 재생기: 같은 소리의 수와 틈, 변형 고르기, 자리 뺏기, 멈춤과 이어 틀기, 앱이 뒤로 갔다 오기, 곡 바꾸기, 곡의 층·높이·물러나기, 설정 음량. 환경음은 SoundPlayerAmbientTests 가 본다.</summary>
    public sealed class SoundPlayerTests
    {
        private const int Rate = 44100;
        private const float Long = 5f;
        private const float Tolerance = 0.001f;

        // 두 자리를 읽는 사이에 소리 장치가 한 토막(1024 표본)을 더 갈 수 있다
        private const int StepTolerance = 1200;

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
                Assert.AreEqual(0.1f, volume, Tolerance, "소리 × 부른 값 × 설정의 제곱");
                Assert.That(pitch, Is.InRange(0.959f, 1.041f));
            };
            for (int i = 0; i < 30; i++) _player.Play(cue, 0.8f);
        }

        [Test]
        public void SettingVolume_StepByStep_IsHeardAsItsSquare()
        {
            var cue = new SoundCue(new[] { Clip(Long) });
            var heard = new List<float>();
            _player.Played += (played, clip, volume, pitch) => heard.Add(volume);
            foreach (float setting in new[] { 1f, 0.8f, 0.6f, 0.4f, 0.2f, 0f })
            {
                _settings.SetSfxVolume(setting);
                _player.Play(cue);
            }

            Assert.That(heard, Is.EqualTo(new[] { 1f, 0.64f, 0.36f, 0.16f, 0.04f, 0f }).Within(Tolerance), "끝(1)은 예전과 같은 크기다");
            Assert.AreEqual(0f, _settings.SfxVolume, "저장되는 값은 칸 그대로다");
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
            Assert.AreEqual(0.075f, LoudestSource(), Tolerance, "곡 × 설정의 제곱 × 낮춤");

            _player.StopMusic(0.05f);
            yield return Wait(0.2f);
            Assert.IsNull(_player.CurrentMusic);
            Assert.AreEqual(0, PlayingSources());
        }

        [UnityTest]
        public IEnumerator LayeredMusic_PlaysBothInStepFromTheStartPoint()
        {
            AudioClip song = Clip(Long);
            AudioClip layer = Clip(Long);
            _player.PlayLayeredMusic(song, layer, 0.6f, 0f, 2f);
            Assert.AreSame(song, _player.CurrentMusic);
            Assert.IsTrue(_player.IsMusicPlaying, "읽는 동안에도 나고 있는 것으로 친다");
            yield return Wait(0.5f);

            AudioSource main = SourceOf(song);
            AudioSource above = SourceOf(layer);
            Assert.Greater(main.time, 2f);
            Assert.Less(main.time, 3.5f);
            Assert.Less(Mathf.Abs(main.timeSamples - above.timeSamples), StepTolerance, "곡과 층이 같은 자리를 지난다");
            Assert.AreEqual(0f, above.volume, "올리기 전에는 들리지 않는다");

            _player.SetMusicPitch(1.06f, 0.1f);
            _player.SetMusicLayer(1f, 0.1f);
            yield return Wait(0.5f);
            Assert.AreEqual(1f, _player.MusicLayerLevel);
            Assert.AreEqual(main.volume, above.volume, Tolerance);
            Assert.AreEqual(1.06f, main.pitch, Tolerance);
            Assert.AreEqual(1.06f, above.pitch, Tolerance);
            Assert.Less(Mathf.Abs(main.timeSamples - above.timeSamples), StepTolerance, "빨라져도 함께 간다");
        }

        [UnityTest]
        public IEnumerator LayeredMusic_Replaced_StartsTheNextSongPlain()
        {
            _player.PlayLayeredMusic(Clip(Long), Clip(Long), 0.6f, 0f);
            _player.SetMusicLayer(1f, 0f);
            _player.SetMusicPitch(1.06f, 0f);
            AudioClip next = Clip(Long);
            _player.PlayMusic(next, 0.6f, true, 0.05f);
            Assert.AreEqual(1f, _player.MusicPitch);
            Assert.AreEqual(0f, _player.MusicLayerLevel);
            yield return Wait(0.3f);
            Assert.AreEqual(1, PlayingSources(), "앞 곡은 층까지 끝났다");
            Assert.IsNotNull(SourceOf(next));
        }

        [UnityTest]
        public IEnumerator ContinueLayeredMusic_WhileTheLastSongFades_StartsWhereItIs()
        {
            AudioClip last = Clip(Long);
            _player.PlayMusic(last, 0.6f, true, 0f);
            SourceOf(last).time = 2f;
            yield return null;

            // 새 곡이 짧으면 그 안에서 돈다
            AudioClip song = Clip(3f);
            _player.ContinueLayeredMusic(song, Clip(3f), 0.6f, 1f);
            yield return Wait(0.4f);
            AudioSource from = SourceOf(last);
            AudioSource to = SourceOf(song);
            Assert.AreSame(song, _player.CurrentMusic);
            Assert.Greater(from.time, 2f);
            Assert.Less(Mathf.Abs(from.timeSamples - to.timeSamples), 2 * StepTolerance, "앞 곡과 같은 자리를 지난다");
        }

        [UnityTest]
        public IEnumerator ContinueLayeredMusic_WithNothingPlaying_StartsAtTheBeginning()
        {
            AudioClip song = Clip(Long);
            _player.ContinueLayeredMusic(song, Clip(Long), 0.6f, 0f);
            yield return Wait(0.3f);
            Assert.Less(SourceOf(song).time, 1f);
            Assert.IsTrue(_player.IsMusicPlaying);
        }

        [UnityTest]
        public IEnumerator Music_StoppedFastThenChangedSlowly_EndsAsFastAsItWasStopped()
        {
            AudioClip first = Clip(Long);
            _player.PlayMusic(first, 0.6f, true, 0f);
            yield return null;
            _player.StopMusic(0.1f);
            _player.PlayMusic(Clip(Long), 0.6f, true, 3f);
            yield return Wait(0.4f);
            Assert.AreEqual(1, PlayingSources(), "먼저 끝내라고 한 곡은 새 곡이 천천히 커져도 제때 끝난다");
        }

        [Test]
        public void LayeredMusic_LengthsDiffer_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => _player.PlayLayeredMusic(Clip(1f), Clip(2f), 0.6f, 0f));
        }

        [UnityTest]
        public IEnumerator DipMusic_LowersAtOnceAndComesBackByItself()
        {
            AudioClip song = Clip(Long);
            _player.PlayMusic(song, 0.6f, true, 0f);
            _player.SetMusicDuck(0.5f, 0f);
            _player.DipMusic(0.25f, 0.2f, 0.2f);
            yield return Wait(0.12f);
            Assert.AreEqual(0.6f * 0.5f * 0.25f, SourceOf(song).volume, Tolerance, "일시정지의 낮춤과 곱한다");

            _player.DipMusic(0.8f, 0.1f, 0.2f);
            yield return null;
            Assert.AreEqual(0.25f, _player.MusicDip, Tolerance, "겹치면 더 낮은 쪽을 따른다");
            yield return Wait(0.7f);
            Assert.AreEqual(1f, _player.MusicDip);
            Assert.AreEqual(0.3f, SourceOf(song).volume, Tolerance);
        }

        [UnityTest]
        public IEnumerator SetSoundVolume_GlidesOnlyThatSound()
        {
            AudioClip lullaby = Clip(Long);
            AudioClip other = Clip(Long);
            SoundHandle handle = _player.Play(new SoundCue(new[] { lullaby }, 0.8f), 1f, 1.5f);
            _player.Play(new SoundCue(new[] { other }, 0.8f));
            _player.SetSoundVolume(handle, 0.25f, 0.2f);
            yield return null;
            Assert.Greater(SourceOf(lullaby).volume, 0.3f, "바로 뛰지 않는다");
            yield return Wait(0.4f);
            Assert.AreEqual(0.2f, SourceOf(lullaby).volume, Tolerance, "소리의 음량 × 부른 크기");
            Assert.AreEqual(1.5f, SourceOf(lullaby).pitch, Tolerance, "높이는 그대로다");
            Assert.AreEqual(0.8f, SourceOf(other).volume, Tolerance);

            _player.Stop(handle);
            _player.SetSoundVolume(handle, 1f, 0f);
            Assert.IsFalse(_player.IsPlaying(handle), "끝난 소리에 불러도 아무 일이 없다");
        }

        [UnityTest]
        public IEnumerator SetMusicVolume_MovesOnlyTheSongAndNextSongStartsAtItsOwn()
        {
            AudioClip song = Clip(Long);
            AudioClip bed = Clip(Long);
            _player.PlayMusic(song, 0.6f, true, 0f);
            _player.PlayAmbient(0, bed, 0.4f, 0f);
            _player.SetMusicVolume(0.3f, 0.2f);
            yield return null;
            Assert.Greater(SourceOf(song).volume, 0.3f, "바로 뛰지 않는다");
            yield return Wait(0.4f);
            Assert.AreEqual(0.3f, SourceOf(song).volume, Tolerance);
            Assert.AreEqual(0.4f, SourceOf(bed).volume, Tolerance, "환경음은 그대로다");

            AudioClip next = Clip(Long);
            _player.PlayMusic(next, 0.6f, true, 0f);
            yield return null;
            Assert.AreEqual(0.6f, SourceOf(next).volume, Tolerance);
        }

        [UnityTest]
        public IEnumerator DeviceChanged_ContinuesTheSongWhereItWasAndLeavesAFinishedOne()
        {
            AudioClip song = Clip(Long);
            _player.PlayMusic(song, 0.6f, false, 0f);
            yield return Wait(0.6f);
            int at = SourceOf(song).timeSamples;
            Assert.Greater(at, 0, "전제: 곡이 흘렀다");
            ChangeDevice();
            yield return Wait(0.1f);
            Assert.IsTrue(_player.IsMusicPlaying, "이어폰을 빼자 고리가 아닌 곡이 끝났다");
            Assert.GreaterOrEqual(SourceOf(song).timeSamples, at, "처음부터 다시 났다");

            AudioClip brief = Clip(0.05f);
            _player.PlayMusic(brief, 0.6f, false, 0f);
            yield return Wait(0.4f);
            Assert.IsFalse(_player.IsMusicPlaying, "전제: 짧은 곡이 끝났다");
            ChangeDevice();
            yield return Wait(0.1f);
            Assert.IsFalse(_player.IsMusicPlaying, "끝난 곡이 다시 났다");
        }

        // 장치가 바뀌면 엔진이 모든 소스를 멈추고 알린다. AudioSettings.Reset 은 코드로 만든 클립의 내용까지 지워 여기서는 흉내만 낸다
        private void ChangeDevice()
        {
            foreach (AudioSource source in _player.GetComponents<AudioSource>()) source.Stop();
            _player.SendMessage("OnAudioConfigurationChanged", true);
        }

        [UnityTest]
        public IEnumerator Suspend_StopsEverythingAndUnsuspendContinues()
        {
            AudioClip song = Clip(Long);
            _player.PlayMusic(song, 0.6f, true, 0f);
            SoundHandle held = _player.Play(new SoundCue(new[] { Clip(0.3f) }));
            _player.PauseSounds();
            SoundHandle tap = _player.Play(new SoundCue(new[] { Clip(0.3f) }));
            yield return Wait(0.1f);

            _player.Suspend();
            Assert.AreEqual(0, PlayingSources(), "아무것도 나지 않는다");
            int at = SourceOf(song).timeSamples;
            yield return Wait(0.5f);
            Assert.AreEqual(at, SourceOf(song).timeSamples, "음악도 그 자리다");
            Assert.IsTrue(_player.IsPlaying(tap), "끝난 것으로 치지 않는다");

            _player.Unsuspend();
            yield return Wait(0.6f);
            Assert.IsTrue(_player.IsMusicPlaying);
            Assert.Greater(SourceOf(song).timeSamples, at);
            Assert.IsFalse(_player.IsPlaying(tap), "이어져 끝났다");
            Assert.IsTrue(_player.IsPlaying(held), "일시정지로 멈춘 것은 아직 멈춰 있다");
        }

        private AudioSource SourceOf(AudioClip clip)
        {
            foreach (AudioSource source in _player.GetComponents<AudioSource>())
            {
                if (source.clip == clip) return source;
            }

            return null;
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
