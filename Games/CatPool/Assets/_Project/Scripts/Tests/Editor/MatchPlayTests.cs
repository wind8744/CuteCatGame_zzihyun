using System;
using System.Collections.Generic;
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

        /// <summary>둘이서: 친 쪽이 앉고, 차례가 넘어갈 때만 폰을 넘기고, 받기 전에는 겨눌 수도 칠 수도 없다. 눈길은 없다.</summary>
        [Test]
        public void Duo_ThroughWholeMatches_PassesThePhoneOnlyWhenTheTurnMoves()
        {
            const int Seeds = 6;
            int passes = 0;
            int agains = 0;
            for (ulong seed = 1; seed <= Seeds; seed++)
            {
                AssetDatabase.LoadAssetAtPath<NightAsset>(PoolPaths.Night).TryGet(NightHours.At((int)seed), out RivalAsset asset);
                MatchSetup setup = asset.ToDuoSetup(_data.Tuning);
                Assert.AreEqual(setup.ReachOf(MatchPlay.Me), setup.ReachOf(MatchPlay.Rival));
                var play = new MatchPlay(setup, null, AssetDatabase.LoadAssetAtPath<PoolFeelAsset>(PoolPaths.PoolFeel));
                var bot = new PoolBot(setup, BotStyle.Sight(), _data.Hand(PoolData.NormalHand));
                Assert.IsTrue(play.IsDuo);
                int holder = -1;
                play.Open(seed, (int)seed % 2);
                for (int step = 0; step < 100000 && play.Stage != PlayStage.Over; step++)
                {
                    Assert.IsFalse(play.TryGetLook(out _, out _));
                    Assert.IsFalse(play.Stage == PlayStage.RivalThink || play.Stage == PlayStage.RivalAim || play.Stage == PlayStage.RivalSeat, play.Stage.ToString());
                    if (play.Stage == PlayStage.Pass)
                    {
                        Assert.AreNotEqual(holder, play.Turn, "같은 사람에게 폰을 넘기라 한다");
                        Assert.IsFalse(play.Shoot(0.5), "받기 전에 쳤다");
                        Assert.IsTrue(play.TakeOver());
                        Assert.IsFalse(play.TakeOver());
                        holder = play.Turn;
                        passes++;
                    }
                    else if (play.Stage == PlayStage.Aim)
                    {
                        Assert.AreEqual(holder, play.Turn, "넘기지 않고 차례가 바뀌었다");
                        if (play.Match.RunLength > 0) agains++;
                        Shot shot = bot.Tremble(play.Match, bot.ChooseShot(play.Match));
                        play.Aim(shot.DirectionX, shot.DirectionY);
                        Assert.IsTrue(play.Shoot(shot.Speed / setup.Tuning.MaxSpeed));
                    }
                    else if (play.Stage == PlayStage.Seat)
                    {
                        Assert.AreEqual(holder, play.Turn, "친 쪽이 앉는다");
                        Assert.IsTrue(play.Sit(bot.ChooseSeat(play.Match)));
                    }

                    play.Tick(1.0 / 30.0);
                }

                Assert.AreEqual(PlayStage.Over, play.Stage);
            }

            Assert.Greater(passes, Seeds * 3);
            Assert.Greater(agains, 0, "전제: 한 번 더 친 일이 있다");
        }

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
        public void RivalAim_DrawsTheShotItForetold_NotTheTremblingHand([ValueSource(nameof(Rivals))] string name)
        {
            int aims = 0;
            int trembled = 0;
            double aimX = 0.0;
            double aimY = 0.0;
            PlayThrough(name, 6, (play, me) => play.Sit(me.ChooseSeat(play.Match)), open: play => play.Happened += moment =>
            {
                if (moment.Kind != PlayMomentKind.Struck || moment.Side != MatchPlay.Rival) return;
                play.Record.PositionAt(BallSet.Cue, 0.05, out double x, out double y);
                if (Math.Abs((x - moment.X) * aimY - (y - moment.Y) * aimX) > 1e-9) trembled++;
            }, tick: play =>
            {
                if (play.Stage != PlayStage.RivalAim) return;
                aimX = play.AimX;
                aimY = play.AimY;
                Assert.IsTrue(play.Mind.TryGetShot(out BotShot chosen, out _));
                Assert.AreEqual(chosen.Shot.DirectionX, play.AimX);
                Assert.AreEqual(chosen.Shot.DirectionY, play.AimY);
                Assert.IsTrue(play.TryGetLook(out int ball, out _));

                // 쿠션을 돌아 맞히는 길이면 선의 첫 충돌은 공이 아니다
                if (play.Preview.Hit != ShotEventKind.Ball) return;
                Assert.AreEqual(ball, play.Preview.HitIndex, "예고한 공과 선이 닿는 공");
                aims++;
            });
            Assert.Greater(aims, 6);
            Assert.Greater(trembled, 0, "손은 그래도 떨린다");
        }

        [Test]
        public void Look_OfTheReflection_TellsTheBallButNotThePocket()
        {
            int seen = 0;
            PlayThrough("10_Six", 2, (play, me) =>
            {
                int seat = me.ChooseSeat(play.Match);
                play.HoldSeat(seat);
                Assert.IsFalse(play.Mind.ShowsPocket);
                Assert.IsTrue(play.TryGetLook(out int ball, out int pocket));
                Assert.AreEqual(BallSet.None, pocket);
                play.Sit(seat);
                while (play.Stage != PlayStage.RivalAim) play.Tick(0.01);
                Assert.IsTrue(play.Mind.TryGetShot(out BotShot chosen, out _));
                Assert.AreEqual(chosen.Ball, ball);
                seen++;
            });
            Assert.Greater(seen, 4);
        }

        [Test]
        public void HasShot_ThroughWholeMatches_IsOnlyTheShotNotYetStruck([Values("02_Ten", "04_Twelve")] string name)
        {
            int agains = 0;
            int losses = 0;
            int spent = 0;
            int spared = 0;
            bool isAgainLost = false;
            PlayThrough(name, 24, (play, me) =>
            {
                Assert.IsFalse(play.HasShot, "자리를 고를 때는 칠 샷이 없다");
                play.Sit(me.ChooseSeat(play.Match));
            }, play => Assert.IsTrue(play.HasShot), play => play.Happened += moment =>
            {
                switch (moment.Kind)
                {
                    case PlayMomentKind.Struck:
                        Assert.IsFalse(play.HasShot, "친 샷은 없어진다");
                        isAgainLost = false;
                        break;
                    case PlayMomentKind.Again:
                        agains++;
                        Pocket hole = play.Setup.Table.PocketAt(moment.Other);
                        Assert.IsTrue(hole.IsWithin(moment.X, moment.Y, hole.Mouth + 1e-6));
                        break;
                    case PlayMomentKind.AgainLost:
                        losses++;
                        isAgainLost = true;
                        break;
                    case PlayMomentKind.TurnSpent:
                        spent++;
                        Assert.Greater(play.Match.LastShot.Direct, 0);
                        Assert.AreEqual(play.Setup.Tuning.TurnShotLimit, play.Match.RunLength, "두 샷을 다 썼을 때만 말한다");
                        break;
                    case PlayMomentKind.CueSpared:
                        spared++;
                        Assert.AreNotEqual(CueLoss.None, play.Match.LastShot.CueLoss);
                        Assert.IsFalse(play.Match.LastShot.IsAgainLost, "잃은 것이 있으면 가위표의 말이 따로 있다");
                        break;
                    case PlayMomentKind.CueReturned:
                        ShotOutcome outcome = play.Match.LastShot;
                        Assert.AreEqual(outcome.Direct > 0 && play.Match.RunLength < play.Setup.Tuning.TurnShotLimit, isAgainLost, "정말 잃은 것이 있을 때만 말한다");
                        break;
                }
            });
            Assert.Greater(agains, 4);
            Assert.Greater(losses, 0);
            Assert.Greater(spent, 0);
            Assert.Greater(spared, 0);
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

        /// <summary>두 고양이가 함께 뻗을 때는 친 쪽의 앞발이 먼저 보인다. 규칙이 먹는 차례와 같다.</summary>
        [Test]
        public void Tap_WhenBothCatsReach_IsTheShootersFirst()
        {
            var firsts = new HashSet<int>();
            for (ulong seed = 1; seed <= 40 && firsts.Count < PoolMatch.Sides; seed++)
            {
                AssetDatabase.LoadAssetAtPath<NightAsset>(PoolPaths.Night).TryGet(9, out RivalAsset asset);
                MatchSetup setup = asset.ToDuoSetup(_data.Tuning);
                var play = new MatchPlay(setup, null, AssetDatabase.LoadAssetAtPath<PoolFeelAsset>(PoolPaths.PoolFeel));
                var bot = new PoolBot(setup, BotStyle.Sight(), _data.Hand(PoolData.NormalHand));
                var paws = new List<int>();
                play.Happened += moment =>
                {
                    if (moment.Kind == PlayMomentKind.Struck) paws.Clear();
                };
                play.Open(seed, 0);
                PlayStage stage = play.Stage;
                int side = -1;
                while (play.Stage != PlayStage.Over)
                {
                    play.TakeOver();
                    if (play.Stage == PlayStage.Seat) play.Sit(bot.ChooseSeat(play.Match));
                    if (play.Stage == PlayStage.Aim)
                    {
                        Shot shot = bot.Tremble(play.Match, bot.ChooseShot(play.Match));
                        play.Aim(shot.DirectionX, shot.DirectionY);
                        play.Shoot(shot.Speed / setup.Tuning.MaxSpeed);
                    }

                    play.Tick(1.0 / 60.0);
                    bool isNew = play.Stage == PlayStage.Tap && (stage != PlayStage.Tap || play.TapSide != side);
                    stage = play.Stage;
                    side = play.TapSide;
                    if (!isNew) continue;
                    paws.Add(side);
                    if (paws.Count < PoolMatch.Sides) continue;
                    int shooter = play.Match.LastShot.Shooter;
                    CollectionAssert.AreEqual(new[] { shooter, 1 - shooter }, paws, "씨앗 " + seed);
                    firsts.Add(shooter);
                }
            }

            Assert.AreEqual(PoolMatch.Sides, firsts.Count, "전제: 두 편 모두 함께 뻗은 샷을 쳤다");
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

        private static string[] Rivals() => new PoolData(PoolPaths.DataSources).NamesOf(PoolDataKind.Rivals);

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

        private void PlayThrough(string name, int matches, Action<MatchPlay, PoolBot> seat, Action<MatchPlay> aim = null, Action<MatchPlay> open = null, Action<MatchPlay> tick = null)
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
                    tick?.Invoke(play);
                }
            }
        }
    }
}
