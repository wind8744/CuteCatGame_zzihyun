using System;
using System.IO;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>시험판 (Tools/CaromProto/sim.js) 이 굴린 샷과 같은 샷을 굴려 견준다. 줄은 CaromProto/shots.js 가 낸 것이다.</summary>
    internal static class CaromProto
    {
        private const double LeastSame = 98.0;
        private const double Near = 0.05;

        // 시험판에는 찜도 앞 난간도 없으므로 고양이를 빼고 견준다
        public static bool Compare(CaromData data, string game, string file)
        {
            CaromGame which = game == "Four" ? CaromGame.Four : CaromGame.Three;
            var setup = new CaromSetup(data.Tuning, data.Table, which, int.MaxValue, int.MaxValue, 3);
            var match = new CaromMatch(setup);
            int all = 0;
            int points = 0;
            int both = 0;
            int either = 0;
            int same = 0;
            int close = 0;
            foreach (string line in File.ReadLines(file))
            {
                string[] words = line.Split(' ');
                double At(int index) => double.Parse(words[index]);
                int balls = setup.BallCount;
                for (int i = 0; i < balls; i++) match.Balls.Put(i, At(2 * i), At(2 * i + 1));
                match.Arrange(0, CaromMatch.NoSeat, CaromMatch.NoSeat);
                double angle = At(2 * balls);
                match.Shoot(CaromShot.Toward(Math.Cos(angle), Math.Sin(angle), At(2 * balls + 1), At(2 * balls + 2), At(2 * balls + 3)));
                bool isPoint = At(2 * balls + 4) > 0.5;
                all++;
                if (isPoint) points++;
                if (match.LastShot.IsPoint == isPoint) same++;
                if (match.LastShot.IsPoint && isPoint) both++;
                if (match.LastShot.IsPoint || isPoint) either++;
                double dx = match.Balls.X(0) - At(2 * balls + 5);
                double dy = match.Balls.Y(0) - At(2 * balls + 6);
                if (dx * dx + dy * dy < Near * Near) close++;
            }

            double share = 100.0 * same / all;
            Console.WriteLine($"{which} {all} 샷: 득점 {100.0 * points / all:0.0} %, 판정 같음 {share:0.00} %, 어느 쪽이든 득점인 {either} 샷 가운데 둘 다 {100.0 * both / either:0.0} %, 멎은 자리 {Near} 안 {100.0 * close / all:0.0} %");
            return share > LeastSame;
        }
    }
}
