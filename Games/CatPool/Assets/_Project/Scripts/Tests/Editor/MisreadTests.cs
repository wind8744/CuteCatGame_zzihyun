using NUnit.Framework;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>처음 친 사람이 잘못 읽은 것 (M1 S6b): 흰 공에 붙던 뜻 없는 표시, 앞서지 않았는데 앞섰다던 말. 화면 없이 판을 여럿 돌려 하나도 없음을 본다.</summary>
    public sealed class MisreadTests
    {
        private static readonly int[] s_hours = { 9, 11, 12, 1 };
        private const ulong Games = 25;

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

        /// <summary>다음 샷은 누가 치든 흰 공부터 움직인다. 멎은 뒤 앞발이 나오기까지만 흰 공은 "떨어질 공" 이다.</summary>
        [Test]
        public void DropOf_BeforeAShot_IsNeverTheCueBall()
        {
            int inReach = 0;
            int resting = 0;
            foreach (int hour in s_hours)
            {
                for (ulong seed = 1; seed <= Games; seed++)
                {
                    _bed.OpenMatch(hour, seed);
                    MatchPlay play = _bed.Play;
                    while (play.Stage != PlayStage.Over)
                    {
                        bool isResting = play.Stage == PlayStage.Hush || play.Stage == PlayStage.Tap;
                        for (int side = 0; side < PoolMatch.Sides; side++)
                        {
                            bool isCue = play.DropOf(side) == BallSet.Cue;
                            if (isResting && isCue) resting++;
                            if (isResting || play.Stage == PlayStage.Roll) continue;
                            if (play.Match.InReachOf(side) == BallSet.Cue) inReach++;
                            Assert.IsFalse(isCue, hour + "시 " + play.Stage);
                        }

                        _bed.Step();
                    }
                }
            }

            Assert.Greater(inReach, 0, "흰 공이 앞발 안에 있는 때를 만나지 못했다");
            Assert.Greater(resting, 0, "멎은 뒤에는 그대로 말한다");
        }

        /// <summary>안 닿는 흰 공에 앞발을 뻗으면 그 고양이가 흰 공을 어쩌려는 것인지 읽히지 않는다. 색 공을 놓친 것만 보인다.</summary>
        [Test]
        public void Missed_IsOnlyEverAColourBall()
        {
            int misses = 0;
            foreach (int hour in s_hours)
            {
                for (ulong seed = 1; seed <= Games; seed++)
                {
                    _bed.OpenMatch(hour, seed);
                    _bed.Play.Happened += moment =>
                    {
                        if (moment.Kind != PlayMomentKind.Missed) return;
                        misses++;
                        Assert.Greater(moment.Ball, BallSet.Cue, hour + "시");
                    };
                    _bed.PlayToTheEnd();
                }
            }

            Assert.Greater(misses, 0, "안 닿는 공을 만나지 못했다");
        }

        /// <summary>"이기고 있었는데." 는 마지막 차례가 시작될 때 정말 앞서 있던 판에만 적힌다.</summary>
        [Test]
        public void WasAhead_IsSaidOnlyWhenTheLastTurnTurnedIt()
        {
            int said = 0;
            foreach (int hour in s_hours)
            {
                for (ulong seed = 1; seed <= Games * 3; seed++)
                {
                    var tale = new MatchTale();
                    tale.Begin(true);
                    _bed.OpenMatch(hour, seed);
                    MatchPlay play = _bed.Play;
                    int shooter = PoolMatch.NoSide;
                    int ahead = 0;
                    play.Happened += moment =>
                    {
                        if (moment.Kind == PlayMomentKind.Struck && moment.Side != shooter)
                        {
                            shooter = moment.Side;
                            ahead = play.ScoreOf(MatchPlay.Me) - play.ScoreOf(MatchPlay.Rival);
                        }

                        tale.Note(play, moment);
                    };
                    _bed.PlayToTheEnd();
                    if (tale.Choose(play, "Mochi", false) != GameText.TaleWasAhead) continue;
                    said++;
                    Assert.Greater(ahead, 0, hour + "시 씨앗 " + seed);
                }
            }

            Assert.Greater(said, 0, "그 말이 나온 판이 없다");
        }
    }
}
