using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>옆 당구대의 상대 (M2 §4): 적힌 버릇대로 하고, 같은 판이면 같은 답이고, 생각하며 할당하지 않는다.</summary>
    public sealed class CaromBotTests
    {
        private const int Boards = 40;

        [Test]
        public void Mochi_NeverMoves_AndHitsTheCentre([Values] CaromGame game)
        {
            CaromBot bot = BotOf("Mochi", game, out CaromMatch match);
            var random = new PoolRandom(1);
            for (int i = 0; i < Boards; i++)
            {
                ToSeat(match, ref random);
                Assert.AreEqual(match.SeatOf(match.Shooter), bot.ChooseSeat(match));
                match.Open((ulong)i, 1);
                Assert.IsTrue(bot.Tremble(match, bot.ChooseShot(match)).IsCentre);
            }
        }

        [Test]
        public void Nabi_StepsClockwise_OverTheRival([Values] CaromGame game)
        {
            CaromBot bot = BotOf("Nabi", game, out CaromMatch match);
            var random = new PoolRandom(2);
            for (int i = 0; i < Boards; i++)
            {
                ToSeat(match, ref random);
                int next = (match.SeatOf(match.Shooter) + 1) % match.Setup.Table.SeatCount;
                if (next == match.SeatOf(1 - match.Shooter)) next = (next + 1) % match.Setup.Table.SeatCount;
                Assert.AreEqual(next, bot.ChooseSeat(match));
            }
        }

        [Test]
        public void Kkami_WhenItMoves_HoldsARed()
        {
            CaromBot bot = BotOf("Kkami", CaromGame.Four, out CaromMatch match);
            var random = new PoolRandom(3);
            int moves = 0;
            for (int i = 0; i < Boards; i++)
            {
                ToSeat(match, ref random);
                int me = match.Shooter;
                int seat = bot.ChooseSeat(match);
                if (seat == match.SeatOf(me)) continue;
                moves++;
                Assert.IsTrue(match.Sit(seat));
                Assert.AreNotEqual(CaromBalls.None, match.HeldBy(me));
            }

            Assert.Greater(moves, 0);
        }

        [Test]
        public void Look_IsTheShotItWillReallyPlay()
        {
            CaromBot bot = BotOf("Nabi", CaromGame.Four, out CaromMatch match);
            var random = new PoolRandom(4);
            for (int i = 0; i < Boards; i++)
            {
                ToSeat(match, ref random);
                int seat = random.Next(match.Setup.Table.SeatCount);
                if (!match.CanSit(seat)) continue;
                CaromBotShot look = bot.LookIfSeated(match, seat);
                match.Sit(seat);
                CaromBotShot real = bot.ChooseShot(match);

                Assert.AreEqual(look.Shot.DirectionX, real.Shot.DirectionX);
                Assert.AreEqual(look.Shot.Power, real.Shot.Power);
                Assert.AreEqual(look.Second, real.Second);
                if (!real.IsFound) continue;
                match.Shoot(real.Shot);
                Assert.IsTrue(match.LastShot.IsPoint, "떨지 않으면 되는 길이다");
                Assert.AreEqual(real.First, match.LastShot.First);
                Assert.AreEqual(real.Second, match.LastShot.Second);
            }
        }

        [Test]
        public void Thinking_DoesNotAllocate([Values("Mochi", "Nabi", "Kkami")] string name, [Values] CaromGame game)
        {
            CaromBot bot = BotOf(name, game, out CaromMatch match);
            var record = new CaromRecord(match.Setup);
            var preview = new CaromPreview(match.Setup);
            TestDelegate play = () =>
            {
                match.Open(4, 0);
                for (int i = 0; i < 6 && match.Phase != CaromPhase.Over; i++)
                {
                    if (match.CanSit(match.SeatOf(match.Shooter))) match.Sit(bot.ChooseSeat(match));
                    if (match.Phase != CaromPhase.Shot) continue;
                    CaromShot shot = bot.Tremble(match, bot.ChooseShot(match));
                    preview.Compute(match, shot);
                    match.Shoot(shot, record);
                }
            };
            play();

            Assert.That(play, Is.Not.AllocatingGCMemory());
        }

        private static CaromBot BotOf(string name, CaromGame game, out CaromMatch match)
        {
            CaromSetup setup = CaromBed.Setup(game);
            match = new CaromMatch(setup);
            return CaromBot.Of(CaromBed.RivalOf(name), setup, CaromBed.NormalHand);
        }

        // 자리를 고를 때까지 아무렇게나 친다
        private static void ToSeat(CaromMatch match, ref PoolRandom random)
        {
            CaromBed.Scatter(match, ref random);
            if (match.Setup.Game == CaromGame.Three) return;
            match.Open((ulong)random.Next(1000), random.Next(CaromMatch.Sides));
            while (match.Phase != CaromPhase.Seat)
            {
                if (match.Phase == CaromPhase.Over) match.Open((ulong)random.Next(1000), 0);
                match.Shoot(CaromBed.AnyShot(ref random, true));
            }
        }
    }
}
