using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>판이 진짜 시뮬에 주는 느낌 값이 게임의 에셋과 같은지 본다 (이 시험 묶음은 게임 어셈블리를 모른다: 에셋의 글을 읽는다).</summary>
    public sealed class RealBedTests
    {
        private const string FeelAssetPath = "Assets/_Project/Data/SO_FeelSettings_Main.asset";

        [Test]
        public void Feel_MatchesTheGameAsset()
        {
            string text = File.ReadAllText(FeelAssetPath);
            FeelTuning feel = RealBed.Feel();

            Assert.AreEqual(Read(text, "_hitStopShove"), feel.HitStopShove);
            Assert.AreEqual(Read(text, "_hitStopChargeMin"), feel.HitStopChargeMin);
            Assert.AreEqual(Read(text, "_hitStopChargeMax"), feel.HitStopChargeMax);
            Assert.AreEqual(Read(text, "_hitStopCap"), feel.HitStopCap);
            Assert.AreEqual(Read(text, "_hitStopRepeatWindow"), feel.HitStopRepeatWindow);
            Assert.AreEqual(Read(text, "_hitStopRepeatScale"), feel.HitStopRepeatScale);
            Assert.AreEqual(Read(text, "_slowScale"), feel.SlowScale);
            Assert.AreEqual(Read(text, "_slowSeconds"), feel.SlowSeconds);
            Assert.AreEqual(Read(text, "_slowPerTurn"), (float)feel.SlowPerTurn);
            Assert.AreEqual(Read(text, "_slowRestSeconds"), feel.SlowRestSeconds);
            Assert.AreEqual(Read(text, "_slowFinishRange"), feel.SlowFinishRange);
            Assert.AreEqual(Read(text, "_slowClockSeconds"), feel.SlowClockSeconds);
            Assert.AreEqual(Read(text, "_slowRivalRange"), feel.SlowRivalRange);
            Assert.AreEqual(Read(text, "_slowBlockRange"), feel.SlowBlockRange);
        }

        private static float Read(string text, string name)
        {
            Match match = Regex.Match(text, @"^\s*" + name + @":\s*(\S+)\s*$", RegexOptions.Multiline);
            Assert.IsTrue(match.Success, "에셋에 " + name + " 이 없다");
            return float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        }
    }
}
