using NUnit.Framework;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>
    /// 사람 자리의 잣대 셋 (허브 §14.4): 때를 재는 손, 쿨마다 연타, 걷기만. 연타가 답이 되지 않고, 소극적인 손도 순한 맛으로는 끝을 본다.
    /// 정확한 띠는 밸런스 보고가 판 수를 늘려 잰다. 여기는 적은 판으로 띠 밖으로 크게 나간 것만 잡는다.
    /// </summary>
    public sealed class YardstickTests
    {
        private const uint Seed = 1000u;
        private const int Matches = 100;
        private const int Turns = 40;

        // 적은 판의 흔들림만큼 띠에 더하는 여유 (%p)
        private const float Slack = 8f;

        [Test]
        public void Tournament_ThreeYardsticks_StayNearTheirBands()
        {
            MapReport report = MapReport.RunTournament(SimBed.LoadConfig(), Matches, Seed, false);

            int seen = 0;
            foreach (ReportCheck check in report.Checks)
            {
                // 소품 사이의 차이는 이 판 수로는 흔들림에 묻힌다. 보고가 잰다.
                if (check.Name.Contains("cucumber")) continue;
                seen++;
                Assert.That(check.Value, Is.InRange(check.Min - Slack, check.Max + Slack), check.Name);
            }

            Assert.GreaterOrEqual(seen, 28, "판마다 일곱 가지를 본다");
        }

        [Test]
        public void Hands_DoWhatTheirNamesSay()
        {
            SimConfig config = SimBed.LoadConfig();
            var batch = new BatchRunner(config);
            AiPersonaSeats(config, out Seat a, out Seat b);

            BatchResult walk = batch.Turns(Hand(config, Yardstick.Walk), a, b, Turns, Seed);
            BatchResult mash = batch.Turns(Hand(config, Yardstick.Mash), a, b, Turns, Seed);
            BatchResult still = batch.Turns(a, Hand(config, Yardstick.Still), null, Turns, Seed);
            BatchResult guard = batch.Turns(a, Hand(config, Yardstick.Walk), null, Turns, Seed);

            Assert.AreEqual(0f, walk.RunnerHitsPerTurn, "걷기만 하는 손은 달릴 때 밀치지 않는다");
            Assert.Greater(mash.RunnerHitsPerTurn, 0f, "연타는 달릴 때도 누른다");
            Assert.AreEqual(0f, still.StopsPerTurn, "막지 않는 손은 한 번도 막지 않는다");
            Assert.Greater(guard.StopsPerTurn, 0f, "걷기만 하는 손도 막을 때는 틈을 지킨다");
            Assert.Greater(walk.FinishRate, 0.5f, "걷기만 해도 대개는 들어온다");
        }

        private static Seat Hand(SimConfig config, Yardstick hand)
        {
            return Seat.Player(config.Persona(BalanceReport.Human), hand, ItemKind.None);
        }

        private static void AiPersonaSeats(SimConfig config, out Seat a, out Seat b)
        {
            a = new Seat(config.Persona(BalanceReport.Nabi), config.Level(BalanceReport.Normal), false);
            b = new Seat(config.Persona(BalanceReport.Kkami), config.Level(BalanceReport.Normal), false);
        }
    }
}
