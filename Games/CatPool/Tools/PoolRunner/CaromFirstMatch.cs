using System;
using System.Threading.Tasks;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 고른 씨앗으로 여는 첫 판이 거저 이기는 판인가 (M2 §5.8). 같은 사람 대역이 먼저 치는 모찌의 첫 칸을, 그 배치와 아무 배치에서 친다.
    /// 봇의 떨림은 판에서만 나와 배치가 하나면 판도 하나다. 내 손만 판마다 다르게 떤다.
    /// </summary>
    internal static class CaromFirstMatch
    {
        private const int MostShots = 400;

        public static void Print(CaromData data, int games)
        {
            CaromRival mochi = data.Rival("Mochi");
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                CaromSetup setup = data.Setup(mochi, game, 0);
                foreach (CaromPerson person in new[] { CaromPerson.First(data), CaromPerson.Novice(data) })
                {
                    ulong chosen = (ulong)data.FirstSeedIn(game);
                    Console.WriteLine($"{game} {person.Name}: 고른 배치 {Wins(data, setup, mochi, person, games, _ => chosen):0.0} %, 아무 배치 {Wins(data, setup, mochi, person, games, i => (ulong)i + 1):0.0} %");
                }
            }
        }

        private static double Wins(CaromData data, CaromSetup setup, CaromRival rival, CaromPerson person, int games, Func<int, ulong> seedOf)
        {
            int wins = 0;
            object gate = new object();
            Parallel.For(0, games, i =>
            {
                var me = new CaromBot(setup, person.StyleIn(setup.Game), person.Hand, data.Normal);
                CaromBot other = CaromBot.Of(rival, setup, data.Normal);
                var match = new CaromMatch(setup);
                var preview = new CaromPreview(setup);
                var random = new PoolRandom((ulong)i * 7919UL + 13UL);
                match.Open(seedOf(i), 0);
                while (match.Phase != CaromPhase.Over && match.ShotCount < MostShots)
                {
                    bool isMine = match.Shooter == 0;
                    CaromBot bot = isMine ? me : other;
                    if (match.Phase == CaromPhase.Seat || setup.Game == CaromGame.Three)
                    {
                        int seat = bot.ChooseSeat(match);
                        bool isSeating = match.Phase == CaromPhase.Seat;
                        match.Sit(seat);
                        if (isSeating) continue;
                    }

                    CaromBotShot shot = bot.ChooseShot(match);
                    match.Shoot(isMine ? Tremble(match, preview, person.Hand, shot.Shot, ref random) : bot.Tremble(match, shot));
                }

                if (match.Winner != 0) return;
                lock (gate) wins++;
            });
            return 100.0 * wins / games;
        }

        private static CaromShot Tremble(CaromMatch match, CaromPreview preview, CaromHand hand, in CaromShot shot, ref PoolRandom random)
        {
            preview.Compute(match, shot);
            double x = preview.PointX(preview.GhostIndex) - preview.PointX(0);
            double y = preview.PointY(preview.GhostIndex) - preview.PointY(0);
            return hand.Tremble(shot, Math.Sqrt(x * x + y * y), match.Setup.Tuning, ref random);
        }
    }
}
