using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using CatGames.CatPool.Core;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>판이 끝난 뒤의 한 줄은 그 판에서 정말 일어난 일이다 (허브 §11).</summary>
    public sealed class MatchTaleTests
    {
        private SaveBed _bed;

        [SetUp]
        public void SetUp()
        {
            _bed = new SaveBed();
        }

        [TearDown]
        public void TearDown()
        {
            _bed.Dispose();
        }

        [Test]
        public void Choose_LostWithoutEverMoving_SaysSo()
        {
            int lost = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                MatchTale tale = Play(9, seed, true, out _);
                if (_bed.Play.Match.Winner == MatchPlay.Me) continue;
                lost++;
                Assert.AreEqual(GameText.TaleStayed, tale.Choose(_bed.Play, "Mochi", false));
            }

            Assert.Greater(lost, 0, "진 판이 없다");
        }

        [Test]
        public void Choose_OverManyMatches_IsTrueEveryTime()
        {
            var said = new Dictionary<string, int>();
            foreach (int hour in new[] { 9, 11, 3 })
            {
                for (ulong seed = 1; seed <= 25; seed++)
                {
                    MatchTale tale = Play(hour, seed, false, out int cueByCats);
                    string key = tale.Choose(_bed.Play, "Nabi", false);
                    said[key] = said.TryGetValue(key, out int count) ? count + 1 : 1;
                    int mine = _bed.Play.Match.ScoreOf(MatchPlay.Me);
                    int theirs = _bed.Play.Match.ScoreOf(MatchPlay.Rival);
                    if (key == GameText.TaleCueFell) Assert.GreaterOrEqual(cueByCats, 3);
                    if (key == GameText.TaleNothing) Assert.AreEqual(0, mine);
                    if (key == GameText.TaleShutOut) Assert.AreEqual(0, theirs);
                    if (key == GameText.TaleByOne) Assert.AreEqual(1, mine - theirs);
                    if (key == GameText.TaleOneShort) Assert.AreEqual(_bed.Play.Setup.Rack.Target - 1, mine);
                    if (key.StartsWith(GameText.TalePrefix + "nabi")) StringAssert.Contains(mine > theirs ? ".won" : ".lost", key);
                }
            }

            TestContext.WriteLine(string.Join(", ", said.OrderByDescending(pair => pair.Value).Select(pair => pair.Key + " " + pair.Value)));
            Assert.GreaterOrEqual(said.Count, 6, "늘 같은 말만 한다");
        }

        [Test]
        public void Choose_AMatchThatWasResumed_OnlyTalksAboutTheCat()
        {
            MatchTale tale = Play(9, 3, true, out _);
            tale.Begin(false);
            StringAssert.StartsWith(GameText.TalePrefix + "mochi", tale.Choose(_bed.Play, "Mochi", false));
        }

        [Test]
        public void EveryLine_IsInTheTable()
        {
            var keys = new HashSet<string>(PoolStrings.Lines().Select(line => line.Key));
            foreach (string cat in new[] { "Mochi", "Nabi", "Kkami", "Reflection" })
            {
                CollectionAssert.Contains(keys, GameText.CatOf(cat));
                foreach (bool isWon in new[] { true, false })
                {
                    for (int number = 1; number <= 2; number++) CollectionAssert.Contains(keys, GameText.TaleOf(cat, isWon, number));
                }
            }
        }

        private MatchTale Play(int hour, ulong seed, bool isStaying, out int cueByCats)
        {
            var tale = new MatchTale();
            tale.Begin(true);
            _bed.OpenMatch(hour, seed);
            MatchPlay play = _bed.Play;
            int fallen = 0;
            play.Happened += moment =>
            {
                tale.Note(play, moment);
                if (moment.Kind == PlayMomentKind.Tapped && moment.Ball == BallSet.Cue && play.Match.LastShot.Shooter == MatchPlay.Me) fallen++;
            };
            while (play.Stage != PlayStage.Over)
            {
                if (isStaying && play.Stage == PlayStage.Seat) Assert.IsTrue(play.Sit(play.Match.SeatOf(MatchPlay.Me)));
                else _bed.Step();
            }

            cueByCats = fallen;
            return tale;
        }
    }
}
