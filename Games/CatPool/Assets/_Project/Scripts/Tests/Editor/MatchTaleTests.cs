using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>판이 끝난 뒤의 한 줄은 그 판에서 정말 일어난 일이다 (허브 §11).</summary>
    public sealed class MatchTaleTests
    {
        private SaveBed _bed;

        // 마지막 판에서, 자리를 고를 때 눈길이 가리킨 구멍에 앉지 않아 저쪽의 바로 다음 샷이 거기로 넣은 수. 시험이 따로 센다.
        private int _leftOpen;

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
                Assert.AreEqual(_leftOpen >= 2 ? GameText.TaleLeftOpen : GameText.TaleStayed, tale.Choose(_bed.Play, "Mochi", false));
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

        /// <summary>"저쪽이 노린 구멍을 비워 뒀다" 는 그 일이 두 번 이상일 때만, 졌을 때 맨 먼저 말한다. 눈길을 숨기는 6시에는 하지 않는다.</summary>
        [Test]
        public void Choose_LostToTheHoleTheyLookedAt_SaysSoFirstOfAll()
        {
            int said = 0;
            int unsaid = 0;
            foreach (int hour in new[] { 10, 12, 4, 6 })
            {
                for (ulong seed = 1; seed <= 14; seed++)
                {
                    MatchTale tale = Play(hour, seed, true, out _);
                    if (hour == NightHours.Last) Assert.AreEqual(0, _leftOpen, "전제: 6시는 어디로 넣을지 보이지 않는다");
                    bool isDue = _bed.Play.Match.Winner == MatchPlay.Rival && _leftOpen >= 2;
                    Assert.AreEqual(isDue, tale.Choose(_bed.Play, "Nabi", false) == GameText.TaleLeftOpen, hour + "시 씨앗 " + seed + ", " + _leftOpen + "번");
                    if (isDue) said++;
                    else if (_leftOpen > 0) unsaid++;
                    tale.Begin(false);
                    Assert.AreNotEqual(GameText.TaleLeftOpen, tale.Choose(_bed.Play, "Nabi", false), "이어 한 판은 앞을 모른다");
                }
            }

            TestContext.WriteLine("말한 판 " + said + ", 비워 뒀지만 말하지 않은 판 " + unsaid);
            Assert.Greater(said, 0);
            Assert.Greater(unsaid, 0);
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
            int looked = PoolMatch.NoSeat;
            int aimed = PoolMatch.NoSeat;
            _leftOpen = 0;
            play.Happened += moment =>
            {
                tale.Note(play, moment);
                if (moment.Kind == PlayMomentKind.Struck)
                {
                    aimed = looked;
                    looked = PoolMatch.NoSeat;
                }

                if (moment.Kind == PlayMomentKind.Pocketed && moment.Ball != BallSet.Cue && moment.Other == aimed)
                {
                    _leftOpen++;
                    aimed = PoolMatch.NoSeat;
                }

                if (moment.Kind == PlayMomentKind.Tapped && moment.Ball == BallSet.Cue && play.Match.LastShot.Shooter == MatchPlay.Me) fallen++;
            };
            while (play.Stage != PlayStage.Over)
            {
                bool isSeating = play.Stage == PlayStage.Seat;
                if (isSeating && play.TryGetLook(out int ball, out int pocket) && ball != BallSet.None && pocket != BallSet.None && pocket != play.Match.SeatOf(MatchPlay.Rival)) looked = pocket;
                if (isStaying && play.Stage == PlayStage.Seat) Assert.IsTrue(play.Sit(play.Match.SeatOf(MatchPlay.Me)));
                else _bed.Step();
                if (isSeating && looked == play.Match.SeatOf(MatchPlay.Me)) looked = PoolMatch.NoSeat;
            }

            cueByCats = fallen;
            return tale;
        }
    }
}
