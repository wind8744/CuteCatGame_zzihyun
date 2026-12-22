using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.Core.Settings;
using CatGames.Haptics;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>설정과 틈을 지키는 진동. 파일 없는 설정과 가짜 진동으로 본다.</summary>
    public sealed class PacedHapticsTests
    {
        private const float Gap = 0.12f;

        private FakeHaptics _played;
        private DeviceSettings _settings;
        private PacedHaptics _haptics;

        [SetUp]
        public void SetUp()
        {
            _played = new FakeHaptics();
            _settings = DeviceSettings.CreateVolatile();
            _haptics = new PacedHaptics(_played, _settings, Gap);
        }

        [Test]
        public void Play_InsideTheGap_OnlyStrongerComesThrough()
        {
            Assert.IsTrue(_haptics.Play(HapticKind.Light, 10d));
            Assert.IsFalse(_haptics.Play(HapticKind.Light, 10.05d), "같은 세기");
            Assert.IsTrue(_haptics.Play(HapticKind.Success, 10.1d), "더 센 것");
            Assert.IsFalse(_haptics.Play(HapticKind.Heavy, 10.2d), "틈은 마지막에 낸 것부터 잰다");
            CollectionAssert.AreEqual(new[] { HapticKind.Light, HapticKind.Success }, _played.Kinds);
        }

        [Test]
        public void Play_AfterTheGap_PlaysAnyKind()
        {
            _haptics.Play(HapticKind.Success, 10d);
            Assert.IsTrue(_haptics.Play(HapticKind.Light, 10.13d));
        }

        [Test]
        public void Play_WhenTurnedOff_IsSilentAndLeavesNoGap()
        {
            _settings.SetVibration(false);
            Assert.IsFalse(_haptics.Play(HapticKind.Success, 10d));
            CollectionAssert.IsEmpty(_played.Kinds);

            _settings.SetVibration(true);
            Assert.IsTrue(_haptics.Play(HapticKind.Light, 10.01d), "내지 않은 것이 다음 것을 막았다");
        }

        [Test]
        public void Play_AtZeroVolume_StillPlays()
        {
            _settings.SetSfxVolume(0f);
            Assert.IsTrue(_haptics.Play(HapticKind.Light, 10d));
        }

        [Test]
        public void Play_DoesNotAllocate()
        {
            var haptics = new PacedHaptics(HapticsFactory.Create(), _settings, Gap);
            double now = 10d;
            TestDelegate play = () =>
            {
                haptics.Play(HapticKind.Light, now);
                haptics.Play(HapticKind.Success, now);
                now += 1d;
            };
            play();
            Assert.That(play, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Constructor_WithoutParts_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new PacedHaptics(null, _settings, Gap));
            Assert.Throws<ArgumentNullException>(() => new PacedHaptics(_played, null, Gap));
        }

        private sealed class FakeHaptics : IHaptics
        {
            public List<HapticKind> Kinds { get; } = new List<HapticKind>();
            public bool IsSupported => true;

            public void Play(HapticKind kind)
            {
                Kinds.Add(kind);
            }
        }
    }
}
