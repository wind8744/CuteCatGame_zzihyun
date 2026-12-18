using NUnit.Framework;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>실수 주머니 (허브 §10.3): 성격마다 다른 가중치로 뽑고, 같은 실수가 세 번 이어지지 않는다.</summary>
    public sealed class MistakeBagTests
    {
        private const int Draws = 2000;

        [TestCase(BalanceReport.Mochi)]
        [TestCase(BalanceReport.Nabi)]
        [TestCase(BalanceReport.Kkami)]
        public void Draw_ManyTimes_NeverTheSameThreeInARow(string cat)
        {
            var bag = new MistakeBag(SimBed.LoadConfig().Persona(cat));
            var random = new SimRandom(11u);
            MistakeKind before = MistakeKind.None;
            MistakeKind last = MistakeKind.None;
            for (int i = 0; i < Draws; i++)
            {
                MistakeKind kind = bag.Draw(random.Next(), true, true);
                Assert.IsFalse(kind != MistakeKind.None && kind == last && kind == before, "같은 실수가 세 번 이어졌다: " + kind);
                before = last;
                last = kind;
            }
        }

        [Test]
        public void Draw_NothingOfItsOwnOut_NeverForgetsAnItem()
        {
            var bag = new MistakeBag(SimBed.LoadConfig().Persona(BalanceReport.Mochi));
            var random = new SimRandom(11u);
            for (int i = 0; i < Draws; i++)
            {
                MistakeKind kind = bag.Draw(random.Next(), false, false);
                Assert.AreNotEqual(MistakeKind.OwnItem, kind, "놓은 소품이 없으면 깜빡할 것도 없다");
                Assert.AreNotEqual(MistakeKind.OwnGoal, kind, "깃발 고양이는 제 편을 밀 일이 없다");
            }
        }

        [Test]
        public void Draw_EachCat_HasItsOwnFavouriteMistake()
        {
            // 모찌는 늦고, 나비는 헛치고, 까미는 버릇에 진다
            Assert.AreEqual(MistakeKind.Late, Favourite(BalanceReport.Mochi));
            Assert.AreEqual(MistakeKind.Whiff, Favourite(BalanceReport.Nabi));
            Assert.AreEqual(MistakeKind.Habit, Favourite(BalanceReport.Kkami));
        }

        private static MistakeKind Favourite(string cat)
        {
            var bag = new MistakeBag(SimBed.LoadConfig().Persona(cat));
            var random = new SimRandom(3u);
            var counts = new int[8];
            for (int i = 0; i < Draws; i++) counts[(int)bag.Draw(random.Next(), true, true)]++;
            int best = 1;
            for (int i = 1; i < counts.Length; i++)
            {
                if (counts[i] > counts[best]) best = i;
            }

            return (MistakeKind)best;
        }
    }
}
