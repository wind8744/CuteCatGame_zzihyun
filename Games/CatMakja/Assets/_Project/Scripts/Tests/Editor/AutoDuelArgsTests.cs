using System;
using NUnit.Framework;
using CatGames.CatMakja.AutoDuel;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>자동 대전 (M2 S5a) 의 실행 인자와 결과 글.</summary>
    public sealed class AutoDuelArgsTests
    {
        [Test]
        public void Parse_WithoutTheFlag_IsNotADuel()
        {
            Assert.IsNull(DuelArgs.Parse(new[] { "Makja", "-batchmode", "-logFile", "x.log" }, null));
            Assert.IsNull(DuelArgs.Parse(null, null));
            Assert.IsNull(DuelArgs.Parse(new string[0], "  "));
        }

        [Test]
        public void Parse_ReadsTheRoleAndEveryValue_UntilTheNextFlag()
        {
            DuelArgs args = DuelArgs.Parse(
                new[] { "Makja", "-batchmode", DuelArgs.Flag, "host", "port=47001", "matches=20", "seed=4000000000", "delay=40", "jitter=10", "loss=2", "out=/tmp/duel", "tag=h1", "deadline=900", "meet=45", "hashEvery=10", "-logFile", "x.log" },
                null);

            Assert.AreEqual(DuelRole.Host, args.Role);
            Assert.AreEqual(47001, args.Port);
            Assert.AreEqual(20, args.Matches);
            Assert.AreEqual(4000000000u, args.Seed);
            Assert.AreEqual(40, args.DelayMs);
            Assert.AreEqual(10, args.JitterMs);
            Assert.AreEqual(2, args.LossPercent);
            Assert.AreEqual("/tmp/duel", args.OutDir);
            Assert.AreEqual("h1", args.Tag);
            Assert.AreEqual(900.0, args.DeadlineSeconds);
            Assert.AreEqual(45.0, args.MeetSeconds);
            Assert.AreEqual(10, args.HashEvery);
        }

        [Test]
        public void Parse_ReadsThePeopleAndTheSeat_AndDefaultsToTwoWhereTheHostSeatsThem()
        {
            DuelArgs plain = DuelArgs.Parse(new[] { "app", DuelArgs.Flag, "host" }, null);
            Assert.AreEqual(2, plain.People);
            Assert.AreEqual(-1, plain.Seat, "자리를 주지 않으면 방장이 앉혀 준 대로다");

            DuelArgs coop = DuelArgs.Parse(new[] { "app", DuelArgs.Flag, "guest", "port=47001", "people=2", "seat=1" }, null);
            Assert.AreEqual(2, coop.People);
            Assert.AreEqual(1, coop.Seat);
            Assert.AreEqual(4, DuelArgs.Parse(null, "host people=4").People);
            foreach (string bad in new[] { "host people=1", "host people=5", "guest port=1 seat=4", "guest port=1 seat=-1" })
            {
                Assert.Throws<System.ArgumentException>(() => DuelArgs.Parse(null, bad), bad);
            }
        }

        [Test]
        public void Parse_FromTheEnvironment_WhenNoFlagIsGiven()
        {
            DuelArgs args = DuelArgs.Parse(new[] { "Makja" }, "guest port=47002  matches=3");

            Assert.AreEqual(DuelRole.Guest, args.Role);
            Assert.AreEqual(47002, args.Port);
            Assert.AreEqual(3, args.Matches);
            Assert.AreEqual("guest", args.Tag, "이름이 없으면 역할이다");
            Assert.AreEqual(1, args.HashEvery, "어긋난 첫 프레임이 나오게 프레임마다 견준다");
            Assert.Greater(args.DeadlineSeconds, 3 * 60.0, "기한은 판 수에서 나온다");
        }

        [Test]
        public void Parse_WithAnOddShape_Throws([Values("", "referee", "host port", "host port=x", "host port=70000", "host loss=101", "host matches=0", "host speed=2", "guest", "guest matches=2")] string words)
        {
            string[] line = (DuelArgs.Flag + " " + words).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Throws<ArgumentException>(() => DuelArgs.Parse(line, null), words);
        }

        [Test]
        public void Report_WritesOneThingPerLine_AndTheVerdictOnce()
        {
            var report = new DuelReport();
            report.Begin("result").Add("match", 3).AddHex("hash0", 0x8a11fcf2u).Add("won", true).Add("stepMsAvg", 0.12345).Add("note", "two words").Add("none", (string)null).End();
            report.Close(DuelVerdict.PeerLost, "guest gone", 12.5);
            report.Close(DuelVerdict.Pass, "late", 13.0);

            Assert.AreEqual(DuelVerdict.PeerLost, report.Verdict, "먼저 온 판정이 남는다");
            string result = report.LinesOf("result")[0];
            Assert.AreEqual("result match 3 hash0 8a11fcf2 won 1 stepMsAvg 0.123 note two_words none -", result);
            Assert.AreEqual("8a11fcf2", DuelReport.ValueOf(result, "hash0"));
            Assert.IsNull(DuelReport.ValueOf(result, "hash1"));
            Assert.AreEqual(1, report.LinesOf("verdict").Count);
            Assert.AreEqual("12", DuelReport.ValueOf(report.LinesOf("verdict")[0], "code"));
            Assert.AreEqual("duel version " + DuelReport.Version, report.Lines[0]);
            Assert.Throws<ArgumentException>(() => new DuelReport().Close(DuelVerdict.Running, "x", 0.0));
        }

        [Test]
        public void Verdict_CodesAreTheExitCodes_AndOnlyPassIsZero()
        {
            foreach (DuelVerdict verdict in Enum.GetValues(typeof(DuelVerdict)))
            {
                Assert.AreEqual(verdict == DuelVerdict.Pass, (int)verdict == 0, verdict.ToString());
                Assert.Less((int)verdict, 126, "셸이 쓰는 종료 코드와 겹친다");
            }
        }
    }
}
