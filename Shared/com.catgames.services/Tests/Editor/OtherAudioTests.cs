using System.IO;
using NUnit.Framework;
using CatGames.OtherAudio;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>다른 앱 소리 알림의 인터페이스: 에디터에서는 늘 나지 않는다고 답하고, 가짜는 다시 볼 때 한 번만 바뀌었다고 한다.</summary>
    public sealed class OtherAudioTests
    {
        private const string NativePath = "Packages/com.catgames.services/Runtime/Plugins/iOS/CatGamesOtherAudio.mm";
        private const string BridgePath = "Packages/com.catgames.services/Runtime/OtherAudio/IosOtherAudio.cs";

        [Test]
        public void Factory_InEditor_NeverHearsOthers()
        {
            IOtherAudio other = OtherAudioFactory.Create();

            Assert.IsInstanceOf<NullOtherAudio>(other);
            Assert.IsFalse(other.IsSupported);
            Assert.IsFalse(other.IsPlaying);
            Assert.IsFalse(other.Refresh());
        }

        [Test]
        public void Fixed_WhenSet_ChangesOnceAtTheNextRefresh()
        {
            var other = new FixedOtherAudio(false);
            Assert.IsFalse(other.Refresh(), "바뀐 것이 없다");

            other.Set(true);
            Assert.IsFalse(other.IsPlaying, "다시 보기 전에는 앞의 값이다");
            Assert.IsTrue(other.Refresh());
            Assert.IsTrue(other.IsPlaying);
            Assert.IsFalse(other.Refresh(), "한 번만 알린다");

            other.Set(false);
            Assert.IsTrue(other.Refresh());
            Assert.IsFalse(other.IsPlaying);
        }

        [Test]
        public void Fixed_StartingOn_IsPlayingWithoutAChange()
        {
            var other = new FixedOtherAudio(true);

            Assert.IsTrue(other.IsPlaying);
            Assert.IsFalse(other.Refresh());
        }

        // 이름이 어긋나면 iOS 링크에서야 드러난다
        [TestCase("CatGamesOtherAudioWatch")]
        [TestCase("CatGamesOtherAudioIsPlaying")]
        public void NativeFunctions_HaveTheNamesTheBridgeCalls(string function)
        {
            StringAssert.Contains("extern \"C\"", File.ReadAllText(Path.GetFullPath(NativePath)));
            StringAssert.Contains(" " + function + "(void)", File.ReadAllText(Path.GetFullPath(NativePath)));
            StringAssert.Contains(" " + function + "();", File.ReadAllText(Path.GetFullPath(BridgePath)));
        }
    }
}
