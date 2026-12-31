using System;
using System.Diagnostics;
using System.Threading;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>판을 트는 것(MatchPlay)과 상대의 머리(RivalMind): 화면이 말하는 것이 규칙과 같고, 어디서 생각해도 답이 같다.</summary>
    public sealed class MatchPlayTests
    {
        private readonly PoolData _data = new PoolData(PoolPaths.DataSources);

        [Test]
        public void RivalMind_OnItsOwnThread_GivesTheSameAnswers([Values("02_Ten", "04_Twelve", "10_Six")] string name)
        {
            Rival rival = _data.Rival(name);
            MatchSetup setup = _data.Setup(rival);
            Hand hand = _data.Hand(PoolData.NormalHand);
            var here = new RivalMind(setup, rival, hand, false);
            var there = new RivalMind(setup, rival, hand);
            var me = new PoolBot(setup, BotStyle.Sight(), hand);
            var match = new PoolMatch(setup);
            try
            {
                match.Open(3, 1);
                for (int i = 0; i < 24 && match.Phase != MatchPhase.Over; i++)
                {
                    bool isMine = match.Shooter == MatchPlay.Me;
                    if (match.Phase == MatchPhase.Shot && isMine)
                    {
                        match.Shoot(me.Tremble(match, me.ChooseShot(match)));
                    }
                    else if (match.Phase == MatchPhase.Shot)
                    {
                        here.AskShot(match);
                        there.AskShot(match);
                        Assert.IsTrue(here.TryGetShot(out BotShot chosen, out Shot shot));
                        Shot other = default;
                        BotShot otherChosen = default;
                        Wait(() => there.TryGetShot(out otherChosen, out other));
                        Assert.AreEqual(shot, other);
                        Assert.AreEqual(chosen.Ball, otherChosen.Ball);
                        match.Shoot(shot);
                    }
                    else if (isMine)
                    {
                        here.AskLooks(match);
                        there.AskLooks(match);
                        for (int pocket = 0; pocket < setup.Table.PocketCount; pocket++)
                        {
                            Assert.AreEqual(match.CanSit(pocket), here.TryGetLook(pocket, out BotShot look));
                            if (!match.CanSit(pocket)) continue;
                            BotShot otherLook = default;
                            int asked = pocket;
                            Wait(() => there.TryGetLook(asked, out otherLook));
                            Assert.AreEqual(look, otherLook);
                        }

                        match.Sit(me.ChooseSeat(match));
                    }
                    else
                    {
                        here.AskSeat(match);
                        there.AskSeat(match);
                        Assert.IsTrue(here.TryGetSeat(out int seat));
                        int otherSeat = -1;
                        Wait(() => there.TryGetSeat(out otherSeat));
                        Assert.AreEqual(seat, otherSeat);
                        match.Sit(seat);
                    }
                }
            }
            finally
            {
                there.Dispose();
            }
        }

        [Test]
        public void Look_ForTheSeatITake_IsTheShotTheRivalReallyAims([Values("02_Ten", "03_Eleven", "04_Twelve")] string name)
        {
            // 눈길은 거짓말하지 않는다 (허브 §6.4)
            int seen = 0;
            PlayThrough(name, 6, (play, me) =>
            {
                int seat = me.ChooseSeat(play.Match);
                play.HoldSeat(seat);
                Assert.IsTrue(play.TryGetLook(out int ball, out int pocket));
                play.Sit(seat);
                while (play.Stage != PlayStage.RivalAim) play.Tick(0.01);
                Assert.IsTrue(play.TryGetLook(out int aimed, out int aimedPocket));
                Assert.AreEqual(ball, aimed);
                Assert.AreEqual(pocket, aimedPocket);
                seen++;
            });
            Assert.Greater(seen, 10);
        }

        [Test]
        public void Screen_AfterEveryShot_SaysWhatTheRulesSay([Values("01_Nine", "04_Twelve", "10_Six")] string name)
        {
            int checks = 0;
            PlayThrough(name, 6, (play, me) =>
            {
                Agree(play);
                checks++;
                play.Sit(me.ChooseSeat(play.Match));
            }, Agree);
            Assert.Greater(checks, 6);
        }

        [Test]
        public void ShotsLeft_ThroughWholeMatches_CountsDownToTheEndOfTheTurn([Values("02_Ten", "04_Twelve")] string name)
        {
            int agains = 0;
            int shots = 0;
            int lefts = 0;
            PlayThrough(name, 8, (play, me) =>
            {
                Assert.AreEqual(0, play.ShotsLeft, "자리를 고를 때는 남은 샷이 없다");
                play.Sit(me.ChooseSeat(play.Match));
            }, open: play => play.Happened += moment =>
            {
                switch (moment.Kind)
                {
                    case PlayMomentKind.Struck:
                        lefts = play.ShotsLeft;
                        shots++;
                        Assert.AreEqual(play.MostShots + 1 - shots, lefts);
                        break;
                    case PlayMomentKind.Again:
                        agains++;
                        Assert.Greater(lefts, 1, "마지막이라던 샷 뒤에 한 번 더가 나온다");
                        Assert.IsTrue(play.Setup.Table.PocketAt(moment.Other).IsWithin(moment.X, moment.Y, play.Setup.Table.PocketAt(moment.Other).Radius + 1e-6));
                        break;
                    case PlayMomentKind.SeatAsked:
                    case PlayMomentKind.Seated:
                    case PlayMomentKind.Won:
                        shots = 0;
                        break;
                }
            });
            Assert.Greater(agains, 4);
        }

        [Test]
        public void IsWithin_AndNearestTo_AgreeOnEveryBall()
        {
            MatchSetup setup = _data.Setup(_data.Rival("04_Twelve"));
            var match = new PoolMatch(setup);
            var bot = new PoolBot(setup, BotStyle.Sight(), _data.Hand(PoolData.NormalHand));
            int inside = 0;
            for (ulong seed = 0; seed < 20; seed++)
            {
                match.Open(seed, 0);
                while (match.Phase != MatchPhase.Over)
                {
                    if (match.Phase == MatchPhase.Seat) match.Sit(bot.ChooseSeat(match));
                    else match.Shoot(bot.Tremble(match, bot.ChooseShot(match)));
                    for (int pocket = 0; pocket < setup.Table.PocketCount; pocket++)
                    {
                        Pocket hole = setup.Table.PocketAt(pocket);
                        bool IsWithin(int ball) => match.Balls.IsOn(ball) && hole.IsWithin(match.Balls.X(ball), match.Balls.Y(ball), setup.ReachOf(0));
                        int nearest = match.Balls.NearestTo(hole, setup.ReachOf(0));
                        bool isAny = false;
                        for (int ball = 0; ball < match.Balls.Count; ball++) isAny |= IsWithin(ball);
                        Assert.AreEqual(nearest != BallSet.None, isAny);
                        if (isAny) Assert.IsTrue(IsWithin(nearest));
                        if (isAny) inside++;
                    }
                }
            }

            Assert.Greater(inside, 20);
        }

        [Test]
        public void SlipGuard_GivesTheValueOfThatTime()
        {
            var guard = new SlipGuard();
            for (int i = 0; i < 200; i++) guard.Keep(i, i * 0.01);

            Assert.AreEqual(193.0, guard.ValueAt(1.935));
            Assert.AreEqual(199.0, guard.ValueAt(5.0));
            Assert.AreEqual(136.0, guard.ValueAt(0.0), "기억보다 앞이면 가장 오래된 값이다");
        }

        private static void Agree(MatchPlay play)
        {
            for (int side = 0; side < PoolMatch.Sides; side++) Assert.AreEqual(play.Match.ScoreOf(side), play.ScoreOf(side));
            for (int ball = 0; ball < play.Match.Balls.Count; ball++) Assert.AreEqual(play.Match.Balls.IsOn(ball), play.IsBallShown(ball));
        }

        private static void Wait(Func<bool> isDone)
        {
            var clock = Stopwatch.StartNew();
            while (!isDone())
            {
                if (clock.Elapsed.TotalSeconds > 10.0) Assert.Fail("답이 오지 않는다");
                Thread.Sleep(1);
            }
        }

        private void PlayThrough(string name, int matches, Action<MatchPlay, PoolBot> seat, Action<MatchPlay> aim = null, Action<MatchPlay> open = null)
        {
            Rival rival = _data.Rival(name);
            MatchSetup setup = _data.Setup(rival);
            Hand hand = _data.Hand(PoolData.NormalHand);
            var play = new MatchPlay(setup, new RivalMind(setup, rival, hand, false), AssetDatabase.LoadAssetAtPath<PoolFeelAsset>(PoolPaths.PoolFeel));
            var me = new PoolBot(setup, BotStyle.Sight(), hand);
            open?.Invoke(play);
            for (int i = 0; i < matches; i++)
            {
                play.Open((ulong)i, i % PoolMatch.Sides);
                while (play.Stage != PlayStage.Over)
                {
                    if (play.Stage == PlayStage.Seat)
                    {
                        seat(play, me);
                        continue;
                    }

                    if (play.Stage == PlayStage.Aim)
                    {
                        aim?.Invoke(play);
                        Shot shot = me.Tremble(play.Match, me.ChooseShot(play.Match));
                        play.Aim(shot.DirectionX, shot.DirectionY);
                        play.Shoot(shot.Speed / setup.Tuning.MaxSpeed);
                    }

                    play.Tick(0.02);
                }
            }
        }
    }
}
