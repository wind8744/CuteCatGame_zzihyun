using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>대회의 판 하나: 결과 카드가 내놓는 것, 순한 맛, 3판 2선승의 차례, 소품을 얻는 때 (허브 §11.1).</summary>
    public sealed class CupRunTests
    {
        private const int FinalRound = 3;

        private string _folder;
        private CampaignProgress _campaign;
        private CupBoard _board;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CatMakjaTests", Guid.NewGuid().ToString("N"));
            _campaign = new CampaignProgress(new SaveSystem(_folder));
            _board = new CupBoard(MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.Cup), _campaign);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void Lose_TwiceInARow_OffersGentleAndGentleWinPasses()
        {
            CupRun run = Run(0);
            run.Record(false);
            Assert.AreEqual(ResultNext.Again, run.Next);
            Assert.IsFalse(run.OffersGentle);

            run.StartOver(false);
            run.Record(false);
            Assert.IsTrue(run.OffersGentle);

            run.StartOver(true);
            Assert.AreSame(_board.Cup.GetRound(0).GentleLevel, run.Plan().EnemyLevel);
            Assert.AreSame(_board.Cup.GetRound(0).Level, run.Plan().PartnerLevel, "짝꿍은 서툴러지지 않는다");
            run.Record(true);
            Assert.AreEqual(ResultNext.Advance, run.Next);
            Assert.IsTrue(_campaign.IsGentleWin("Qualifier"));
            Assert.AreEqual(1, _board.Next);
        }

        [Test]
        public void OffersGentle_AfterRelaunch_IsStillThere()
        {
            _campaign.Lose("Qualifier");
            _campaign.Lose("Qualifier");
            var reopened = new CupBoard(_board.Cup, new CampaignProgress(new SaveSystem(_folder)));
            Assert.IsTrue(reopened.OffersGentle(0));
            Assert.IsFalse(reopened.OffersGentle(1));
        }

        [Test]
        public void Win_FirstTime_GivesTheItemOnce()
        {
            CupRun run = Run(0);
            run.Record(true);
            run.Record(false);
            Assert.IsTrue(_campaign.IsWon("Qualifier"), "같은 경기를 두 번 적지 않는다");
            Assert.IsTrue(run.TakeReward(out ItemKind item));
            Assert.AreEqual(ItemKind.Box, item);
            Assert.IsFalse(run.TakeReward(out _));

            CupRun again = Run(0);
            again.Record(true);
            Assert.IsFalse(again.TakeReward(out _), "다시 이겨도 같은 소품을 또 얻지 않는다");
        }

        [Test]
        public void Final_BestOfThree_SwapsRunnersAndEndsWithADecider()
        {
            WinUntil(FinalRound);
            CupRun run = Run(FinalRound);
            MatchPlan first = run.Plan();
            Assert.IsTrue(first.PlayerRunsFirst);
            Assert.AreEqual("Nabi", first.EnemyRunner.PersonaName);

            run.Record(true);
            Assert.AreEqual(ResultNext.NextGame, run.Next);
            Assert.AreEqual(FinalRound, _board.Next, "판이 갈리기 전에는 적지 않는다");
            run.NextGame();
            MatchPlan second = run.Plan();
            Assert.IsFalse(second.PlayerRunsFirst);
            Assert.AreEqual("Mochi", second.EnemyRunner.PersonaName);
            Assert.IsFalse(Describe(run).IsDecider);

            run.Record(false);
            run.NextGame();
            Assert.IsFalse(run.Plan().PlayerRunsFirst, "마지막 달리기가 N초 안에 뚫어라가 된다");
            Assert.AreEqual("Nabi", run.Plan().EnemyRunner.PersonaName);
            Assert.IsTrue(Describe(run).IsDecider);

            run.Record(true);
            Assert.AreEqual(ResultNext.Ending, run.Next);
            Assert.IsFalse(run.TakeReward(out _), "우승 상품은 시상식에서 준다");
            Assert.IsTrue(_board.IsChampion);
        }

        [Test]
        public void Final_LostTwoGames_StartsOverFromTheFirst()
        {
            WinUntil(FinalRound);
            CupRun run = Run(FinalRound);
            run.Record(false);
            run.NextGame();
            run.Record(false);
            Assert.AreEqual(ResultNext.Again, run.Next);
            Assert.AreEqual(1, _campaign.LossesIn("Final"));
            Assert.IsTrue(run.OffersGentle, "두 경기를 졌으면 시리즈를 한 번만 잃어도 순한 맛을 권한다");
            run.StartOver(false);
            Assert.AreEqual(0, run.OurWins + run.TheirWins + run.Game);
        }

        [Test]
        public void Final_WonAfterLosingAGame_ClearsTheHelpCount()
        {
            WinUntil(FinalRound);
            CupRun run = Run(FinalRound);
            run.Record(false);
            Assert.AreEqual(1, _campaign.StumblesIn("Final"), "진 경기는 판이 갈리기 전에도 센다");
            Assert.AreEqual(0, _campaign.LossesIn("Final"), "패배 기록은 판이 갈려야 는다");
            run.NextGame();
            run.Record(true);
            run.NextGame();
            run.Record(true);

            Assert.AreEqual(0, _campaign.StumblesIn("Final"));
            Assert.IsFalse(_board.OffersGentle(FinalRound));
        }

        [Test]
        public void RestartGame_CountsTowardHelp_NotAsALoss()
        {
            CupRun run = Run(0);
            run.RestartGame();
            Assert.AreEqual(0, _campaign.LossesIn("Qualifier"), "하던 경기를 다시 한 것은 패배가 아니다");
            Assert.AreEqual(1, _campaign.StumblesIn("Qualifier"));

            run.Record(false);
            Assert.AreEqual(1, _campaign.LossesIn("Qualifier"));
            Assert.IsTrue(run.OffersGentle, "다시 한 번과 진 한 번이면 권한다");

            run.RestartGame();
            Assert.AreEqual(2, _campaign.StumblesIn("Qualifier"), "승패가 난 뒤의 다시 하기는 세지 않는다");
        }

        [Test]
        public void EndingSeen_OtherRoundsWonAgain_GoBackToTheBracket()
        {
            WinUntil(FinalRound + 1);
            CupRun beforeCeremony = Run(0);
            beforeCeremony.Record(true);
            Assert.AreEqual(ResultNext.Advance, beforeCeremony.Next);

            _campaign.FinishEnding();
            CupRun run = Run(FinalRound);
            run.Record(true);
            run.NextGame();
            run.Record(true);
            Assert.AreEqual(ResultNext.Advance, run.Next);
        }

        [Test]
        public void Run_OnALockedRound_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(1));
        }

        [Test]
        public void Plan_EveryRoundAndGame_MatchesTheMeasuredConditions()
        {
            // 승률을 잰 조건(MapReport)과 게임이 차리는 조건이 같은 데이터에서 온다
            SimConfig config = MakjaDataBuilder.ReadStartValues();
            for (int i = 0; i < _board.Cup.RoundCount; i++)
            {
                CupRoundAsset asset = _board.Cup.GetRound(i);
                CupRoundData data = config.Rounds[i];
                for (int game = 0; game < data.Games; game++)
                {
                    MatchPlan plan = MatchPlan.ForRound(asset, game, false);
                    bool swaps = CupRoundData.SwapsEnemiesIn(game);
                    Assert.AreEqual(data.Name, asset.RoundName);
                    Assert.AreEqual(data.Course, plan.Course.ToSim().Name);
                    Assert.AreEqual(data.Partner, plan.Partner.PersonaName);
                    Assert.AreEqual(swaps ? data.EnemyMate : data.EnemyRunner, plan.EnemyRunner.PersonaName);
                    Assert.AreEqual(swaps ? data.EnemyRunner : data.EnemyMate, plan.EnemyMate.PersonaName);
                    Assert.AreEqual(data.Level, plan.EnemyLevel.LevelName);
                    Assert.AreEqual(data.RunsFirstIn(game), plan.PlayerRunsFirst);
                    Assert.AreEqual(data.EnemiesBringItems, plan.EnemiesBringItems);
                    Assert.AreEqual(data.EnemyItemUses, plan.EnemyItemUses);
                }
            }
        }

        private static LineupReady Describe(CupRun run)
        {
            var lineup = new LineupReady();
            run.Describe(ref lineup);
            return lineup;
        }

        private void WinUntil(int round)
        {
            for (int i = 0; i < round; i++) _campaign.Win(_board.Cup.GetRound(i).RoundName, false);
        }

        private CupRun Run(int round)
        {
            return new CupRun(_board, _campaign, round, false);
        }
    }
}
