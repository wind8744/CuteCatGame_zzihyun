using System;
using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>판을 값으로 옮겼다 되살리기: 정말 나온 판은 모두 되살아나 지문이 같고, 나올 수 없는 판은 받지 않는다.</summary>
    public sealed class MatchStateTests
    {
        private readonly PoolData _data = new PoolData(PoolPaths.DataSources);

        [Test]
        public void Restore_EveryStateOfRealMatches_IsTheSameMatch([ValueSource(nameof(Rivals))] string name)
        {
            const int Matches = 30;
            Rival rival = _data.Rival(name);
            MatchSetup setup = _data.Setup(rival);
            Hand hand = _data.Hand("Novice");
            var bots = new[] { new PoolBot(setup, BotStyle.Sight(), hand), new PoolBot(setup, rival.Style, hand) };
            var match = new PoolMatch(setup);
            var restored = new PoolMatch(setup);
            var state = new MatchState(setup.BallCount);
            var phases = new HashSet<MatchPhase>();
            for (int i = 0; i < Matches; i++)
            {
                match.Open((ulong)i + 40UL, i % PoolMatch.Sides);
                while (true)
                {
                    match.WriteTo(state);
                    Assert.IsTrue(restored.TryRestore(state), "정말 나온 판을 받지 않는다: 씨앗 " + i + ", 샷 " + match.ShotCount + ", " + match.Phase);
                    Assert.AreEqual(match.Fingerprint(), restored.Fingerprint());
                    phases.Add(match.Phase);
                    if (match.Phase == MatchPhase.Over) break;
                    if (match.Phase == MatchPhase.Seat) match.Sit(bots[match.Shooter].ChooseSeat(match));
                    else match.Shoot(bots[match.Shooter].Tremble(match, bots[match.Shooter].ChooseShot(match)));
                }
            }

            Assert.AreEqual(3, phases.Count);
        }

        [Test]
        public void Restore_AStateThatCannotBe_IsRefusedAndChangesNothing()
        {
            var changes = new Dictionary<string, Action<MatchState>>
            {
                ["때"] = state => state.Phase = (MatchPhase)3,
                ["없는 편"] = state => state.Shooter = 2,
                ["이긴 쪽이 있는데 안 끝남"] = state => state.Winner = 0,
                ["없는 편이 이김"] = state => state.Winner = 7,
                ["샷의 수"] = state => state.ShotCount = -1,
                ["한도를 넘은 샷"] = state => state.ShotCount = 100000,
                ["차례의 샷을 다 씀"] = state => state.RunLength = (int)_data.Tuning.TurnShotLimit,
                ["없는 구멍"] = state => state.Seats[0] = 40,
                ["앉지 않은 고양이"] = state => state.Seats[1] = PoolMatch.NoSeat,
                ["같은 구멍"] = state => state.Seats[0] = state.Seats[1],
                ["점수가 떨어진 공보다 많음"] = state => state.Scores[0]++,
                ["음수 점수"] = state => (state.Scores[0], state.Scores[1]) = (-1, 1),
                ["점수 없이 떨어진 공"] = state => state.IsOn[3] = false,
                ["마지막에 넣은 쪽"] = state => state.LastScorer = 1,
                ["흰 공이 없음"] = state => state.IsOn[BallSet.Cue] = false,
                ["천 밖의 공"] = state => state.Xs[2] = 1.2,
                ["수가 아닌 자리"] = state => state.Ys[2] = double.NaN,
            };
            MatchSetup setup = _data.Setup(_data.Rival("02_Ten"));
            var source = new PoolMatch(setup);
            source.Open(3, 0);
            var match = new PoolMatch(setup);
            match.Open(9, 1);
            ulong before = match.Fingerprint();
            foreach (KeyValuePair<string, Action<MatchState>> change in changes)
            {
                var state = new MatchState(setup.BallCount);
                source.WriteTo(state);
                Assert.IsTrue(state.Fits(setup), "전제");
                change.Value(state);
                Assert.IsFalse(match.TryRestore(state), change.Key);
                Assert.AreEqual(before, match.Fingerprint(), change.Key);
            }

            Assert.IsFalse(match.TryRestore(new MatchState(setup.BallCount - 1)), "공의 수가 다른 판");
        }

        private static string[] Rivals() => new PoolData(PoolPaths.DataSources).NamesOf(PoolDataKind.Rivals);
    }
}
