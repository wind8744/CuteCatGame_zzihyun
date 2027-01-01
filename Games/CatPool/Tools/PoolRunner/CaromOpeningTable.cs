using System;
using System.Linq;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 연습에서 바로 이어지는 첫 판의 씨앗을 고른다 (M2 §5.8). 씨앗마다 첫 샷에서 당점 없이 한가운데를 치는 샷을 빠짐없이 훑고, 초보의 손이 가장 잘 넣는 것의 비율을 잰다.
    /// 길을 얼마나 많은 쪽으로 겨눠도 되나 (되는 겨눔의 폭) 도 잰다: 하나뿐인 좁은 길은 눈이 못 찾는다.
    /// </summary>
    internal static class CaromOpeningTable
    {
        private const int Aims = 720;
        private const int FewShots = 50;
        private const int Shots = 400;
        private const int Finalists = 24;

        // 처음 선에서 이보다 많이 돌려야 나오는 길은 처음 온 사람이 떠올리지 못한다 (도)
        private const double MostTurn = 60.0;
        private const double ToDegrees = 180.0 / Math.PI;
        private static readonly double[] s_powers = { 0.3, 0.4, 0.5, 0.6, 0.7, 0.8 };

        public static void Print(CaromData data, int seeds)
        {
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                Opening[] all = Enumerable.Range(1, seeds).AsParallel().Select(seed => Sweep(data, game, (ulong)seed)).ToArray();
                Console.WriteLine($"{game} 씨앗 {seeds}개: 초보의 손으로 가장 좋은 첫 샷 가운데값 {Middle(all, one => one.Made):0.0} %, 되는 겨눔의 폭 가운데값 {Middle(all, one => one.Wide):0.0} 도");
                foreach (Opening one in all.Where(one => Math.Abs(one.Turn) <= MostTurn).OrderByDescending(one => one.Made).Take(Finalists))
                {
                    var first = new CaromFirstShot(data, game, one.Seed);
                    Console.WriteLine($"  씨앗 {one.Seed}: {one.Made:0.0} %, 폭 {one.Wide:0.0} 도, 겨눔 {one.Degrees:0.0} 도 세기 {one.Power:0.0}, 처음 선에서 {one.Turn:0} 도, 선에 둘째 공까지 {(one.IsSeen ? "보인다" : "안 보인다")}. 처음 선 그대로 {first.Untouched(Shots):0} %, 초보 대역이 스스로 골라 {first.ByNovice(Shots):0} %");
                }
            }
        }

        private static double Middle(Opening[] all, Func<Opening, double> of) => all.Select(of).OrderBy(value => value).ElementAt(all.Length / 2);

        private static Opening Sweep(CaromData data, CaromGame game, ulong seed)
        {
            var first = new CaromFirstShot(data, game, seed);
            var best = new Opening { Seed = seed };
            CaromShot shot = default;
            int wide = 0;
            for (int i = 0; i < Aims; i++)
            {
                double angle = i * 2.0 * Math.PI / Aims;
                int goods = 0;
                foreach (double power in s_powers)
                {
                    CaromShot one = CaromShot.Toward(Math.Sin(angle), Math.Cos(angle), power);
                    if (!first.Trial.Scores(first.Match, one)) continue;
                    goods++;
                    double made = first.Rate(one, FewShots);
                    if (made <= best.Made) continue;
                    best.Made = made;
                    best.Degrees = angle * ToDegrees;
                    best.Power = power;
                    shot = one;
                }

                if (goods * 2 >= s_powers.Length) wide++;
            }

            best.Wide = wide * 360.0 / Aims;
            if (best.Made <= 0.0) return best;

            // 훑으며 적게 쳐 본 것은 운이 좋은 쪽이 뽑힌다. 고른 하나를 다시 많이 친다.
            best.Made = first.Rate(shot, Shots);
            first.Preview.Compute(first.Match, shot);
            best.IsSeen = first.Preview.NextHit != CaromBalls.None;
            (double x, double y) = first.Start();
            best.Turn = Math.Atan2(x * shot.DirectionY - y * shot.DirectionX, x * shot.DirectionX + y * shot.DirectionY) * ToDegrees;
            return best;
        }

        private sealed class Opening
        {
            public ulong Seed { get; set; }
            public double Made { get; set; }
            public double Wide { get; set; }
            public double Degrees { get; set; }
            public double Power { get; set; }
            public double Turn { get; set; }
            public bool IsSeen { get; set; }
        }
    }
}
