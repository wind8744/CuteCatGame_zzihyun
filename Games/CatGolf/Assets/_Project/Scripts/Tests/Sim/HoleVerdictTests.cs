using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using CatGames.CatGolf.Bots;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>합격 기준 (허브 §17.2) 의 판정. 진짜 홀의 값은 HoleAssetTests 가 도장에서 읽어 본다.</summary>
    public sealed class HoleVerdictTests
    {
        // 거실의 셋째 홀쯤 되는, 모든 기준을 넘는 값
        private const string Good = "Par=3 Long=0 Expert=90 Human=60 Novice=30 Plain=0 Ways=2 Bounces=1 Filtered=40 SightPlain=2.7 Sight=1.9 FirstTry=20 Safe=98 Unfinished=0 Slow=0 Stranded=0";
        private const string Gimmick = " nabi.Expert=90 nabi.Human=10 nabi.Plain=0 nabi.RouteChange=0";
        private const string GoodLong = "Par=5 Long=1 Bounces=1 SightPlain=4.6 Safe=99 Unfinished=0 Stranded=0 Two=45 Plan=2.5 PlanPlain=3.4";
        private const int Plain = 3;
        private const int LongHole = 9;

        [Test]
        public void Judge_GoodHoles_HaveNoFault()
        {
            CollectionAssert.IsEmpty(HoleVerdict.Judge(Plain, Score(Good)));
            CollectionAssert.IsEmpty(HoleVerdict.Judge(Plain, Score(Good + Gimmick)));
            CollectionAssert.IsEmpty(HoleVerdict.Judge(LongHole, Score(GoodLong)));
        }

        [TestCase("Unfinished=0", "Unfinished=1", HoleRule.CanFinish)]
        [TestCase("Stranded=0", "Stranded=2", HoleRule.CanFinish)]
        [TestCase("Par=3", "Par=2", HoleRule.Par)]
        [TestCase("Safe=98", "Safe=84", HoleRule.SafeWay)]
        [TestCase("Expert=90", "Expert=54", HoleRule.BestStroke)]
        [TestCase("Human=60", "Human=49", HoleRule.BestStroke)]
        [TestCase("Human=60", "Human=96", HoleRule.BestStroke)]
        [TestCase("Bounces=1", "Bounces=3", HoleRule.FewBounces)]
        [TestCase("Plain=0", "Plain=16", HoleRule.PounceWorks)]
        [TestCase("nabi.Human=10", "nabi.Human=50", HoleRule.GimmickWorks)]
        public void Judge_OneValueOutside_NamesThatRule(string from, string to, HoleRule rule)
        {
            string text = (Good + Gimmick).Replace(" " + from + " ", " " + to + " ").Replace("Par=3 ", from == "Par=3" ? to + " " : "Par=3 ");

            CollectionAssert.AreEqual(new[] { rule }, HoleVerdict.Judge(Plain, Score(text)).Select(fault => fault.Rule));
        }

        [TestCase("Two=45", "Two=39", HoleRule.BestStroke)]
        [TestCase("PlanPlain=3.4", "PlanPlain=2.9", HoleRule.PounceWorks)]
        public void Judge_LongHoleOutside_NamesThatRule(string from, string to, HoleRule rule)
        {
            CollectionAssert.AreEqual(new[] { rule }, HoleVerdict.Judge(LongHole, Score(GoodLong.Replace(from, to))).Select(fault => fault.Rule));
        }

        [Test]
        public void Judge_GimmickThatOpensARoute_OrIsNeededForThePounce_Works()
        {
            CollectionAssert.IsEmpty(HoleVerdict.Judge(Plain, Score(Good + " sun.Expert=90 sun.Human=60 sun.Plain=0 sun.RouteChange=41")));
            CollectionAssert.IsEmpty(HoleVerdict.Judge(Plain, Score(Good + " sun.Expert=90 sun.Human=60 sun.Plain=40 sun.RouteChange=0")));

            // 홀 28: 비탈이 휘어 주던, 덮치지 않는 길이 사라진다
            CollectionAssert.IsEmpty(HoleVerdict.Judge(28, Score(Good.Replace("Plain=0", "Plain=55") + " slope.Expert=90 slope.Human=60 slope.Plain=0 slope.RouteChange=0")));
        }

        // 장치 둘을 함께 빼 보면 노는 하나가 다른 하나 뒤에 숨는다
        [Test]
        public void Judge_OneIdleGimmickBesideAWorkingOne_IsNamed()
        {
            const string Idle = " kkami.Expert=90 kkami.Human=58 kkami.Plain=0 kkami.RouteChange=3";
            HoleFault fault = HoleVerdict.Judge(Plain, Score(Good + Gimmick + Idle)).Single();

            Assert.AreEqual(HoleRule.GimmickWorks, fault.Rule);
            Assert.AreEqual("kkami", fault.Gimmick);
            Assert.IsTrue(new HoleException("03_Any", HoleRule.GimmickWorks, "까닭", "kkami").Covers(fault));
            Assert.IsFalse(new HoleException("03_Any", HoleRule.GimmickWorks, "까닭", "nabi").Covers(fault));
        }

        [TestCase(" OldTap=29", true)]
        [TestCase(" OldTap=30", false)]
        [TestCase("", false)]
        public void FindDailyFaults_WhenTheOldTapStillWorks_NamesIt(string tap, bool isNew)
        {
            const string Idle = " kkami.Expert=90 kkami.Human=58 kkami.Plain=0 kkami.RouteChange=3";

            CollectionAssert.AreEqual(isNew ? new HoleRule[0] : new[] { HoleRule.NewQuestion }, HoleVerdict.FindDailyFaults(Plain, Score(Good + tap + Gimmick + Idle)).Select(fault => fault.Rule));
            Assert.IsTrue(HoleVerdict.FindDailyFaults(Plain, Score(Good + " OldTap=0" + Idle)).Exists(fault => fault.Rule == HoleRule.GimmickWorks), "장치가 모두 놀면 안 된다");
            CollectionAssert.IsEmpty(HoleVerdict.FindDailyFaults(LongHole, Score(GoodLong)), "긴 홀에는 외울 한 타가 없다");
        }

        // 재지 않은 값이 조용히 합격하면 안 된다
        [Test]
        public void Judge_NothingMeasured_Fails()
        {
            Assert.GreaterOrEqual(HoleVerdict.Judge(Plain, new HoleScore()).Count, 5);
        }

        [Test]
        public void SetFaults_WhenTheCatFiltersTooFewHoles_AreReported()
        {
            var scores = new List<HoleScore>();
            for (int i = 0; i < HoleVerdict.HoleCount; i++) scores.Add(Score(Good));
            CollectionAssert.IsEmpty(HoleVerdict.FindSetFaults(scores));

            for (int i = 0; i < HoleVerdict.CourseLength - 1; i++) scores[i] = Score(Good.Replace("Filtered=40", "Filtered=5"));
            for (int i = 0; i < HoleVerdict.HoleCount; i += 3) scores[i] = Score(Good.Replace("Filtered=40", "Filtered=5"));
            Assert.AreEqual(1, HoleVerdict.FindSetFaults(scores).Count);

            scores = scores.ConvertAll(_ => Score(Good.Replace("Ways=2", "Ways=1")));
            Assert.AreEqual(1, HoleVerdict.FindSetFaults(scores).Count);
        }

        [Test]
        public void Score_WrittenAndRead_IsTheSame()
        {
            Assert.AreEqual(Good + Gimmick, Score(Good + Gimmick).Format());
            Assert.Throws<FormatException>(() => Score("nabi.Nothing=1"));
            Assert.Throws<FormatException>(() => Score("Nothing=1"));
            Assert.Throws<FormatException>(() => Score("Par=two"));
        }

        [Test]
        public void Exceptions_HaveAReason_AndNoneIsTwice()
        {
            foreach (HoleException exception in HoleExceptions.All) Assert.Greater(exception.Reason.Length, 20, exception.Name + " " + exception.Rule);
            CollectionAssert.AllItemsAreUnique(HoleExceptions.All.Select(exception => exception.Name + exception.Rule + exception.Gimmick));
        }

        private static HoleScore Score(string text)
        {
            return HoleScore.Parse(text.Split(' '));
        }
    }
}
