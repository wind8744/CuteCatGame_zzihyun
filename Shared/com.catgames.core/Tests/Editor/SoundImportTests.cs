using System.IO;
using NUnit.Framework;
using CatGames.Core.Editor;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>들여오기 전의 WAV 길이를 머리말로 재는 셈. 설정을 넣는 쪽은 실제 소리를 가진 패키지와 게임의 테스트가 본다.</summary>
    public sealed class SoundImportTests
    {
        private const int HeaderBytes = 44;
        private const int ByteRateOffset = 28;
        private const float Tolerance = 0.0001f;

        private string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(_path);
        }

        [TestCase(88200, TestName = "WavSeconds_Mono_CountsOneChannel")]
        [TestCase(176400, TestName = "WavSeconds_Stereo_CountsBothChannels")]
        public void WavSeconds_ReadsTheByteRate(int bytesPerSecond)
        {
            var file = new byte[HeaderBytes + bytesPerSecond / 2];
            System.BitConverter.GetBytes(bytesPerSecond).CopyTo(file, ByteRateOffset);
            File.WriteAllBytes(_path, file);

            Assert.AreEqual(0.5f, SoundImport.WavSeconds(_path), Tolerance);
        }
    }
}
