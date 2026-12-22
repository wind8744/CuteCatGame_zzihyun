using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using CatGames.Haptics;
using CatGames.UI;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 진동 (M10e S8): 실제로 난 소리의 층을 따르는 것과 설정 창의 진동 줄. 실제 씬에 가짜 진동을 끼워 본다.
    /// 틈과 세기의 규칙만 따로 보는 시험은 패키지의 PacedHapticsTests 에 있다.
    /// </summary>
    public sealed class VibrationTests : SoundTestBase
    {
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string GearName = "Settings";
        private const string SettingsName = "UI_Settings";
        private const string WindowPath = "Content/Window";
        private const string VibrationName = "Vibration";
        private const string AnyId = "Carrot";
        private const int Noon = 720;

        // 진동의 틈(0.12초)보다 넉넉한 시간
        private const float GapSeconds = 0.2f;

        private RecordingHaptics _haptics;
        private EventBus _bus;

        [SetUp]
        public void SetUp()
        {
            _haptics = new RecordingHaptics();
            UseHaptics(_haptics);
        }

        [TearDown]
        public void TearDown()
        {
            StopListening();
        }

        [UnityTest]
        public IEnumerator EverySound_VibratesByTheTable()
        {
            yield return OpenAudioOnly();
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                Sounds.StopAllSounds();
                yield return PlayModeTestHelpers.WaitForRealSeconds(GapSeconds);
                _haptics.Kinds.Clear();
                ClearPlayed();
                Board.Request(id);
                yield return Settle();

                Assert.AreEqual(1, PlayedClips.Count, "전제: 소리가 하나 났다: " + id);
                CollectionAssert.AreEqual(ExpectedFor(id), _haptics.Kinds, id.ToString());
            }
        }

        [UnityTest]
        public IEnumerator Rewards_InOneFrame_VibrateOnceForTheSoundThatPlayed()
        {
            yield return OpenAudioOnly();

            // 아주 좋아하는 선물이 하트 단계를 올렸다: 친구 징글 하나만 나고, 진동도 하나다. 앞뒤를 바꿔도 같다
            _bus.Publish(new GiftReacted(MochiId, AnyId, GiftTaste.Loved));
            _bus.Publish(new FriendshipLevelRaised(MochiId, 1, 5));
            yield return PlayModeTestHelpers.WaitForRealSeconds(GapSeconds);
            CollectionAssert.AreEqual(new[] { HapticKind.Success }, _haptics.Kinds);

            _haptics.Kinds.Clear();
            _bus.Publish(new FriendshipLevelRaised(MochiId, 1, 5));
            _bus.Publish(new GiftReacted(MochiId, AnyId, GiftTaste.Loved));
            yield return PlayModeTestHelpers.WaitForRealSeconds(GapSeconds);
            CollectionAssert.AreEqual(new[] { HapticKind.Success }, _haptics.Kinds);
        }

        [UnityTest]
        public IEnumerator Rewards_InsideTheGap_OnlyTheStrongerFollows()
        {
            yield return OpenAudioOnly();
            Assert.AreEqual(0.12f, Board.Audio.HapticGapSeconds, 0.0001f, "진동의 틈");

            // 프레임의 길이에 기대지 않게 한 순간에 고르기를 세 번 돌린다
            var pickAndPlay = (Action)Delegate.CreateDelegate(typeof(Action), Board, "LateUpdate");
            _bus.Publish(new DishCooked());
            pickAndPlay();
            _bus.Publish(new FurnitureCrafted());
            pickAndPlay();
            _bus.Publish(new HomeExpanded());
            pickAndPlay();
            _bus.Publish(new FishCaught());
            pickAndPlay();
            Assert.AreEqual(4, PlayedClips.Count, "전제: 소리는 넷 다 났다");
            CollectionAssert.AreEqual(new[] { HapticKind.Light, HapticKind.Success }, _haptics.Kinds);

            yield return PlayModeTestHelpers.WaitForRealSeconds(GapSeconds);
            _bus.Publish(new FurnitureCrafted());
            pickAndPlay();
            Assert.AreEqual(3, _haptics.Kinds.Count, "틈이 지났는데 울리지 않았다");
        }

        [UnityTest]
        public IEnumerator EffectVolume_AtZero_StillVibrates_AndVibrationOffIsSilent()
        {
            yield return OpenAudioOnly();
            DeviceSettings settings = Services.Get<DeviceSettings>();
            settings.SetSfxVolume(0f);
            _bus.Publish(new HomeExpanded());
            yield return PlayModeTestHelpers.WaitForRealSeconds(GapSeconds);
            Assert.AreEqual(0f, PlayedVolumes[0], 0.0001f, "전제: 효과음은 조용하다");
            CollectionAssert.AreEqual(new[] { HapticKind.Success }, _haptics.Kinds);

            settings.SetSfxVolume(1f);
            settings.SetVibration(false);
            _haptics.Kinds.Clear();
            ClearPlayed();
            _bus.Publish(new DishCooked());
            yield return PlayModeTestHelpers.WaitForRealSeconds(GapSeconds);
            Assert.AreEqual(1, PlayedClips.Count, "진동을 껐는데 소리가 없어졌다");
            CollectionAssert.IsEmpty(_haptics.Kinds, "진동을 껐는데 울렸다");
        }

        [UnityTest]
        public IEnumerator VibrationPath_WhenWarm_DoesNotAllocate()
        {
            yield return OpenAudioOnly();
            StopListening();
            var pickAndPlay = (Action)Delegate.CreateDelegate(typeof(Action), Board, "LateUpdate");
            TestDelegate rewards = () =>
            {
                _bus.Publish(new DishCooked());
                pickAndPlay();
                _bus.Publish(new HomeExpanded());
                pickAndPlay();
            };

            rewards();
            yield return PlayModeTestHelpers.WaitForRealSeconds(GapSeconds);
            _haptics.Kinds.Clear();
            Assert.That(rewards, Is.Not.AllocatingGCMemory());
            CollectionAssert.AreEqual(new[] { HapticKind.Light, HapticKind.Success }, _haptics.Kinds, "전제: 잰 길이 진동까지 갔다");
        }

        [UnityTest]
        public IEnumerator VibrationRow_Pressed_IsSavedAndFeltWhenTurnedOn()
        {
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, "clock", PlayModeTestHelpers.ClockJson(2, Noon));
            RestartSaveSystem();
            yield return LoadGameFrozen();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            Transform window = hud.Find(SettingsName).Find(WindowPath);
            PlayModeTestHelpers.Click(hud, GearName);
            yield return null;
            var row = window.Find(VibrationName).GetComponent<SettingToggle>();
            Assert.IsTrue(row.IsOn, "처음에는 켜져 있다");
            CollectionAssert.IsEmpty(_haptics.Kinds, "창을 열었을 뿐인데 울렸다");

            PlayModeTestHelpers.Click(window, VibrationName);
            Assert.IsFalse(Services.Get<DeviceSettings>().IsVibrationOn);
            Assert.IsFalse(row.IsOn);
            CollectionAssert.IsEmpty(_haptics.Kinds, "끄는데 울렸다");

            // 껐다 켜도 꺼진 채이고, 타이틀의 창도 그렇게 보인다
            yield return Relaunch(SceneNames.Title);
            Assert.IsFalse(Services.Get<DeviceSettings>().IsVibrationOn, "다시 켠 뒤의 진동");
            Transform title = GameObject.Find(TitleCanvasName).transform;
            window = title.Find(SettingsName).Find(WindowPath);
            PlayModeTestHelpers.Click(title, GearName);
            yield return null;
            row = window.Find(VibrationName).GetComponent<SettingToggle>();
            Assert.IsFalse(row.IsOn, "타이틀의 진동 줄");

            // 켜는 순간 한 번 울려 어떤 것인지 알린다 (이 게임이 실제로 쓰는 진동이다)
            PlayModeTestHelpers.Click(window, VibrationName);
            Assert.IsTrue(Services.Get<DeviceSettings>().IsVibrationOn);
            CollectionAssert.AreEqual(new[] { HapticKind.Success }, _haptics.Kinds);
        }

        private IEnumerator OpenAudioOnly()
        {
            yield return OpenAudioRoot();
            _bus = Services.Get<EventBus>();
            Sounds.StopAllSounds();
            yield return PlayModeTestHelpers.WaitForRealSeconds(GapSeconds);
            ClearPlayed();
            _haptics.Kinds.Clear();
        }

        private IEnumerable<HapticKind> ExpectedFor(SoundId id)
        {
            // 작은 소리지만 손이 알아야 하는 둘
            if (id == SoundId.FishBite || id == SoundId.AlmanacNew)
            {
                return new[] { HapticKind.Light };
            }

            switch (Board.Audio.Get(id).Tier)
            {
                case SoundTier.Mid:
                    return new[] { HapticKind.Light };
                case SoundTier.Big:
                    return new[] { HapticKind.Success };
                default:
                    return Array.Empty<HapticKind>();
            }
        }
    }
}
