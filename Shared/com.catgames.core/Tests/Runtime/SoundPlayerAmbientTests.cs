using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.Core.Tests
{
    /// <summary>재생기의 환경음과 배경 비켜 주기: 자리마다의 교차와 크기, 줄던 소리로 돌아가기, 셋째와 짧은 멈춤, 시작 자리, 효과음 음량, 물러남 셋의 곱, 효과음과 나뉜 자리, 앱이 뒤로 갔다 오기, 할당 없음.</summary>
    public sealed class SoundPlayerAmbientTests
    {
        private const int Rate = 44100;
        private const float Long = 5f;
        private const float Tolerance = 0.001f;
        private const int Voices = 2;
        private const int Base = 0;
        private const int Water = 1;

        private readonly List<Object> _made = new List<Object>();
        private SoundPlayer _player;
        private DeviceSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = DeviceSettings.CreateVolatile();
            _player = SoundPlayer.Create(_settings, Voices, 2);
            _made.Add(new GameObject("Listener", typeof(AudioListener)));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player.gameObject);
            foreach (Object made in _made) Object.DestroyImmediate(made);
            _made.Clear();
        }

        [UnityTest]
        public IEnumerator Ambient_LoopsAndFollowsTheEffectVolume()
        {
            AudioClip meadow = Clip(0.1f);
            _settings.SetMusicVolume(0f);
            _settings.SetSfxVolume(0.5f);
            _player.PlayAmbient(Base, meadow, 0.4f, 0f);
            yield return Wait(0.4f);

            Assert.AreSame(meadow, _player.GetAmbient(Base));
            Assert.IsTrue(SourceOf(meadow).isPlaying, "파일보다 오래 이어진다");
            Assert.AreEqual(0.1f, SourceOf(meadow).volume, Tolerance, "부른 크기 × 효과음 설정의 제곱. 음악을 꺼도 남는다");
            Assert.IsNull(_player.GetAmbient(Water), "다른 자리는 비어 있다");
        }

        [UnityTest]
        public IEnumerator Ambient_Replaced_CrossfadesOnlyThatSlot()
        {
            AudioClip meadow = Clip(Long);
            AudioClip room = Clip(Long);
            AudioClip river = Clip(Long);
            _player.PlayAmbient(Base, meadow, 0.4f, 0f);
            _player.PlayAmbient(Water, river, 0.3f, 0f);
            yield return null;

            _player.PlayAmbient(Base, room, 0.4f, 0.4f);
            Assert.AreSame(room, _player.GetAmbient(Base));
            yield return Wait(0.15f);
            Assert.IsTrue(SourceOf(meadow).isPlaying, "겹쳐 넘어간다");
            Assert.IsTrue(SourceOf(room).isPlaying);
            Assert.Less(SourceOf(meadow).volume, 0.4f);

            yield return Wait(0.5f);
            Assert.IsNull(SourceOf(meadow), "다 줄면 놓아 준다");
            Assert.AreEqual(0.4f, SourceOf(room).volume, Tolerance);
            Assert.AreEqual(0.3f, SourceOf(river).volume, Tolerance, "옆자리는 그대로다");
        }

        [UnityTest]
        public IEnumerator Ambient_ReturnedToMidFade_ContinuesInsteadOfRestarting()
        {
            AudioClip meadow = Clip(Long);
            AudioClip room = Clip(Long);
            _player.PlayAmbient(Base, meadow, 0.4f, 0f);
            yield return null;
            Rewind(meadow);
            yield return Wait(0.3f);
            _player.PlayAmbient(Base, room, 0.4f, 1f);
            yield return Wait(0.1f);
            AudioSource source = SourceOf(meadow);
            int at = source.timeSamples;
            float quiet = source.volume;
            Assert.Greater(at, 0, "전제: 흐르고 있었다");

            _player.PlayAmbient(Base, meadow, 0.4f, 0.1f);
            yield return Wait(0.3f);

            Assert.AreSame(source, SourceOf(meadow));
            Assert.GreaterOrEqual(source.timeSamples, at, "처음부터 다시 틀지 않는다");
            Assert.GreaterOrEqual(source.volume, quiet);
            Assert.AreEqual(0.4f, source.volume, Tolerance);
            Assert.IsNull(SourceOf(room));
        }

        [UnityTest]
        public IEnumerator Ambient_VolumeMoved_GlidesWithoutRestarting()
        {
            AudioClip river = Clip(Long);
            _player.PlayAmbient(Water, river, 0f, 0f);
            yield return Wait(0.1f);
            Assert.AreSame(river, _player.GetAmbient(Water), "들리지 않아도 깔려 있다");

            _player.SetAmbientVolume(Water, 0.5f, 0.2f);
            yield return Wait(0.4f);
            Assert.AreEqual(0.5f, _player.GetAmbientVolume(Water), Tolerance);

            Rewind(river);
            AudioSource source = SourceOf(river);
            int at = source.timeSamples;
            _player.PlayAmbient(Water, river, 0.2f, 0f);
            yield return null;
            Assert.AreEqual(0.2f, source.volume, Tolerance, "같은 소리를 다시 부르면 크기만 옮긴다");
            Assert.GreaterOrEqual(source.timeSamples, at);
        }

        [UnityTest]
        public IEnumerator Ambient_Stopped_FadesOutAndLeavesTheSlotEmpty()
        {
            AudioClip meadow = Clip(Long);
            _player.PlayAmbient(Base, meadow, 0.4f, 0f);
            yield return null;
            _player.StopAmbient(Base, 0.1f);
            Assert.IsNull(_player.GetAmbient(Base));
            yield return Wait(0.3f);
            Assert.IsNull(SourceOf(meadow));

            _player.SetAmbientVolume(Base, 1f, 0f);
            Assert.AreEqual(0f, _player.GetAmbientVolume(Base), "빈 자리의 크기를 바꿔도 아무 일이 없다");
        }

        // 느린 교차 (밤으로 넘어가는 바탕) 가운데에 집으로 들어간 때다. 고리가 둘뿐이면 첫째가 그 프레임에 끊긴다
        [UnityTest]
        public IEnumerator Ambient_ThirdMidCrossfade_FadesBothWithoutCutting()
        {
            AudioClip day = Clip(Long);
            AudioClip night = Clip(Long);
            AudioClip home = Clip(Long);
            _player.PlayAmbient(Base, day, 0.4f, 0f);
            yield return null;
            _player.PlayAmbient(Base, night, 0.4f, 4f);
            yield return Wait(0.5f);
            float loud = SourceOf(day).volume;
            float rising = SourceOf(night).volume;
            Assert.Greater(loud, 0.3f, "전제: 첫째가 아직 크다");

            _player.PlayAmbient(Base, home, 0.4f, 0.6f);
            yield return null;
            Assert.AreSame(home, _player.GetAmbient(Base));
            Assert.IsTrue(SourceOf(day) != null && SourceOf(day).isPlaying, "첫째가 뚝 끊겼다");
            Assert.AreEqual(loud, SourceOf(day).volume, 0.12f, "첫째가 뛰었다");
            Assert.AreEqual(rising, SourceOf(night).volume, 0.12f, "둘째가 뛰었다");

            yield return Wait(0.8f);
            Assert.IsNull(SourceOf(day), "첫째도 셋째의 시간 안에 끝난다");
            Assert.IsNull(SourceOf(night));
            Assert.AreEqual(0.4f, SourceOf(home).volume, Tolerance);
        }

        [UnityTest]
        public IEnumerator Ambient_StoppedMidCrossfade_EndsBothInThatTime([Values(0f, 0.2f)] float seconds)
        {
            AudioClip day = Clip(Long);
            AudioClip night = Clip(Long);
            _player.PlayAmbient(Base, day, 0.4f, 0f);
            yield return null;
            _player.PlayAmbient(Base, night, 0.4f, 4f);
            yield return Wait(0.3f);
            Assert.IsNotNull(SourceOf(day), "전제: 앞의 것이 아직 난다");

            _player.StopAmbient(Base, seconds);
            Assert.IsNull(_player.GetAmbient(Base));
            yield return Wait(seconds + 0.15f);
            Assert.IsNull(SourceOf(day), "앞의 것이 제 느린 시간으로 남았다");
            Assert.IsNull(SourceOf(night));
        }

        [UnityTest]
        public IEnumerator Ambient_StartedAgain_DoesNotAlwaysBeginAtTheTop()
        {
            const int Starts = 8;
            AudioClip meadow = Clip(Long);
            int latest = 0;
            for (int i = 0; i < Starts; i++)
            {
                _player.PlayAmbient(Base, meadow, 0.4f, 0f);
                yield return null;
                latest = Mathf.Max(latest, SourceOf(meadow).timeSamples);
                _player.StopAmbient(Base, 0f);
            }

            // 여덟 번 모두 첫 1초 안일 확률은 백만분의 셋이 안 된다
            Assert.Greater(latest, Rate, "늘 처음부터 난다");
        }

        [UnityTest]
        public IEnumerator Backdrop_AllThreeScales_MultiplyAndLeaveSoundsAlone()
        {
            AudioClip song = Clip(Long);
            AudioClip meadow = Clip(Long);
            AudioClip tap = Clip(Long);
            _player.PlayMusic(song, 0.6f, true, 0f);
            _player.PlayAmbient(Base, meadow, 0.4f, 0f);
            _player.Play(new SoundCue(new[] { tap }, 0.5f));
            _player.SetBackdropScale(0.5f, 0f);
            _player.SetMusicDuck(0.5f, 0f);
            _player.DipMusic(0.5f, 0.3f, 0f);
            yield return Wait(0.15f);
            Assert.AreEqual(0.6f * 0.125f, SourceOf(song).volume, Tolerance);
            Assert.AreEqual(0.4f * 0.125f, SourceOf(meadow).volume, Tolerance, "환경음도 함께 물러난다");
            Assert.AreEqual(0.5f, SourceOf(tap).volume, Tolerance, "효과음은 그대로다");

            // 창이 닫혀 일시정지의 낮춤이 풀려도 다른 앱 쪽의 줄임은 남는다
            _player.SetMusicDuck(1f, 0f);
            yield return Wait(0.4f);
            Assert.AreEqual(0.5f, _player.BackdropScale, Tolerance);
            Assert.AreEqual(0.3f, SourceOf(song).volume, Tolerance);
            Assert.AreEqual(0.2f, SourceOf(meadow).volume, Tolerance);
        }

        [UnityTest]
        public IEnumerator Backdrop_FadedToZeroAndBack_KeepsEverythingRunning()
        {
            AudioClip song = Clip(Long);
            AudioClip meadow = Clip(Long);
            _player.PlayMusic(song, 0.6f, true, 0f);
            _player.PlayAmbient(Base, meadow, 0.4f, 0f);
            yield return null;
            _player.SetBackdropScale(0f, 0.1f);
            yield return Wait(0.3f);
            Assert.AreEqual(0f, SourceOf(song).volume);
            Assert.AreEqual(0f, SourceOf(meadow).volume);
            Assert.AreSame(song, _player.CurrentMusic, "끝난 것이 아니다");
            Assert.AreSame(meadow, _player.GetAmbient(Base));

            _player.SetBackdropScale(1f, 0.1f);
            yield return Wait(0.3f);
            Assert.AreEqual(0.6f, SourceOf(song).volume, Tolerance);
            Assert.AreEqual(0.4f, SourceOf(meadow).volume, Tolerance);
        }

        [UnityTest]
        public IEnumerator Ambient_WhenVoicesAreFull_IsNotTaken()
        {
            AudioClip meadow = Clip(Long);
            _player.PlayAmbient(Base, meadow, 0.4f, 0f);
            yield return null;
            for (int i = 0; i < Voices * 3; i++) _player.Play(new SoundCue(new[] { Clip(Long) }, priority: i));

            Assert.AreEqual(Voices, _player.ActiveVoices, "환경음은 효과음의 수에 들지 않는다");
            Assert.IsTrue(SourceOf(meadow).isPlaying);
            _player.StopAllSounds();
            Assert.IsTrue(SourceOf(meadow).isPlaying, "효과음을 다 끝내도 남는다");
        }

        [UnityTest]
        public IEnumerator Suspend_HoldsAmbientInPlace()
        {
            AudioClip meadow = Clip(Long);
            AudioClip river = Clip(Long);
            _player.PlayAmbient(Base, meadow, 0.4f, 0f);
            yield return null;
            Rewind(meadow);
            yield return Wait(0.2f);
            _player.Suspend();
            _player.PlayAmbient(Water, river, 0.4f, 0f);
            AudioSource source = SourceOf(meadow);
            int at = source.timeSamples;
            yield return Wait(0.3f);
            Assert.IsFalse(source.isPlaying);
            Assert.IsFalse(SourceOf(river).isPlaying, "뒤에 있는 동안 부른 것도 나지 않는다");
            Assert.AreEqual(at, source.timeSamples);

            _player.Unsuspend();
            yield return Wait(0.2f);
            Assert.IsTrue(source.isPlaying);
            Assert.Greater(source.timeSamples, at, "그 자리에서 잇는다");
            Assert.IsTrue(SourceOf(river).isPlaying);
        }

        // 이어폰을 꽂거나 빼면 소스가 멈춘 채 남는다
        [UnityTest]
        public IEnumerator Ambient_StoppedByTheDevice_StartsAgain()
        {
            AudioClip meadow = Clip(Long);
            _player.PlayAmbient(Base, meadow, 0.4f, 0f);
            yield return null;
            SourceOf(meadow).Stop();
            yield return null;
            yield return null;

            Assert.IsTrue(SourceOf(meadow).isPlaying);
        }

        [Test]
        public void Ambient_UnknownSlotOrNoClip_Throws()
        {
            Assert.AreEqual(2, _player.AmbientSlots);
            Assert.Throws<ArgumentOutOfRangeException>(() => _player.PlayAmbient(2, Clip(Long), 1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _player.StopAmbient(-1, 0f));
            Assert.Throws<ArgumentNullException>(() => _player.PlayAmbient(Base, null, 1f, 0f));
        }

        [UnityTest]
        public IEnumerator Ambient_ChangingEveryFrame_DoesNotAllocate()
        {
            AudioClip meadow = Clip(Long);
            AudioClip room = Clip(Long);
            var update = (Action)Delegate.CreateDelegate(typeof(Action), _player, "Update");
            _player.PlayMusic(Clip(Long), 0.6f, true, 0f);
            Action change = () =>
            {
                _player.PlayAmbient(Base, meadow, 0.4f, 0.1f);
                update();
                _player.PlayAmbient(Base, room, 0.4f, 0.1f);
                _player.SetAmbientVolume(Water, 0.3f, 0.1f);
                _player.SetBackdropScale(0.5f, 0.1f);
                update();
                _player.StopAmbient(Base, 0f);
                update();
            };
            change();
            yield return null;

            Assert.That(() => change(), Is.Not.AllocatingGCMemory());
        }

        private AudioSource SourceOf(AudioClip clip)
        {
            foreach (AudioSource source in _player.GetComponents<AudioSource>())
            {
                if (source.clip == clip) return source;
            }

            return null;
        }

        // 고리는 아무 데서나 시작한다. 흐른 자리를 견주는 시험은 끝을 넘지 않게 처음으로 돌려 놓는다
        private void Rewind(AudioClip clip)
        {
            SourceOf(clip).timeSamples = 0;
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
