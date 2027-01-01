using System;
using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>나올 수 없는 옆 당구대의 판은 되살리지 않는다 (M2 §7). 정말 나온 판이 모두 되살아나는 것은 CaromMatchTests 가 본다.</summary>
    public sealed class CaromStateTests
    {
        private readonly CaromData _data = new CaromData(new PoolData(PoolPaths.DataSources), PoolPaths.DataSources);

        [Test]
        public void Restore_AStateThatCannotBe_IsRefusedAndChangesNothing([Values] CaromGame game)
        {
            var changes = new Dictionary<string, Action<CaromState>>
            {
                ["때"] = state => state.Phase = (CaromPhase)3,
                ["놓치지 않고 고르는 자리"] = state => state.Phase = CaromPhase.Seat,
                ["이기지 않고 끝남"] = state => state.Phase = CaromPhase.Over,
                ["없는 편"] = state => state.Shooter = 2,
                ["이긴 쪽이 있는데 안 끝남"] = state => state.Winner = 0,
                ["샷의 수"] = state => state.ShotCount = -1,
                ["샷보다 많은 점수"] = state => state.Scores[1] = 1,
                ["점수보다 긴 이어 치기"] = state => state.RunLength = 1,
                ["음수 이어 치기"] = state => state.RunLength = -1,
                ["없는 자리"] = state => state.Seats[0] = 6,
                ["앉지 않은 고양이"] = state => state.Seats[1] = CaromMatch.NoSeat,
                ["같은 자리"] = state => state.Seats[0] = state.Seats[1],
                ["음수 점수"] = state => state.Scores[0] = -1,
                ["목표를 넘은 점수"] = state => (state.Scores[0], state.ShotCount) = (100, 200),
                ["안 끝났는데 목표에 닿음"] = state => (state.Scores[0], state.ShotCount) = (3, 20),
                ["천 밖의 공"] = state => state.Xs[2] = 1.2,
                ["수가 아닌 자리"] = state => state.Ys[2] = double.NaN,
                ["겹친 공"] = state => (state.Xs[1], state.Ys[1]) = (state.Xs[0] + 0.03, state.Ys[0]),
            };
            CaromSetup setup = _data.Setup(_data.Rival("Mochi"), game, 1);
            var source = new CaromMatch(setup);
            source.Open(3, 0);
            var match = new CaromMatch(setup);
            match.Open(9, 1);
            ulong before = match.Fingerprint();
            foreach (KeyValuePair<string, Action<CaromState>> change in changes)
            {
                var state = new CaromState(setup.BallCount);
                source.WriteTo(state);
                Assert.IsTrue(state.Fits(setup), "전제");
                change.Value(state);
                Assert.IsFalse(match.TryRestore(state), change.Key);
                Assert.AreEqual(before, match.Fingerprint(), change.Key);
            }

            Assert.IsFalse(match.TryRestore(new CaromState(setup.BallCount - 1)), "공의 수가 다른 판");
        }
    }
}
