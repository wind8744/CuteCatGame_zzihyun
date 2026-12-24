using CatGames.CatVillage.Audio;
using CatGames.Cats;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>말을 걸었을 때 무슨 소리를 내는지의 규칙 (M10e §2.6).</summary>
    public sealed class TalkVoiceTests
    {
        private const float MeowShare = 0.3f;

        [TestCase(0.0, CatVoiceId.Meow)]
        [TestCase(0.29, CatVoiceId.Meow)]
        [TestCase(0.31, CatVoiceId.Trill)]
        [TestCase(0.99, CatVoiceId.Trill)]
        public void TryPick_ByDay_IsMostlyTrill(double kindRoll, CatVoiceId expected)
        {
            Assert.IsTrue(TalkVoice.TryPick(1f, MeowShare, false, 0.99, kindRoll, out CatVoiceId voice));
            Assert.AreEqual(expected, voice);
        }

        [TestCase(0.0)]
        [TestCase(0.99)]
        public void TryPick_AtNight_IsYawn(double kindRoll)
        {
            Assert.IsTrue(TalkVoice.TryPick(1f, MeowShare, true, 0.0, kindRoll, out CatVoiceId voice));
            Assert.AreEqual(CatVoiceId.Yawn, voice);
        }

        [TestCase(0.49, true)]
        [TestCase(0.5, false)]
        public void TryPick_ShyCat_AnswersHalfTheTime(double chanceRoll, bool expected)
        {
            Assert.AreEqual(expected, TalkVoice.TryPick(0.5f, MeowShare, false, chanceRoll, 0.9, out CatVoiceId _));
        }
    }
}
