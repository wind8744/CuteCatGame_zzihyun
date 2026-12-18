using System;
using NUnit.Framework;
using CatGames.Haptics;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>진동의 인터페이스: 에디터에서는 아무것도 하지 않는 구현이 나오고, 어떤 종류를 불러도 던지지 않는다.</summary>
    public sealed class HapticsTests
    {
        [Test]
        public void Factory_InEditor_GivesSilentHaptics()
        {
            IHaptics haptics = HapticsFactory.Create();

            Assert.IsInstanceOf<NullHaptics>(haptics);
            Assert.IsFalse(haptics.IsSupported);
        }

        [Test]
        public void Play_EveryKind_DoesNotThrow()
        {
            IHaptics haptics = HapticsFactory.Create();
            foreach (HapticKind kind in Enum.GetValues(typeof(HapticKind)))
            {
                Assert.DoesNotThrow(() => haptics.Play(kind), kind.ToString());
            }
        }

        // 네이티브 쪽(CatGamesHaptics.mm)이 번호로 받는다
        [Test]
        public void Kinds_KeepTheNumbersTheNativeSideUses()
        {
            Assert.AreEqual(0, (int)HapticKind.Light);
            Assert.AreEqual(1, (int)HapticKind.Medium);
            Assert.AreEqual(2, (int)HapticKind.Heavy);
            Assert.AreEqual(3, (int)HapticKind.Success);
        }
    }
}
