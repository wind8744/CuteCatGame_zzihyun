using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>여는 배치 (M2 §3.5): 씨앗에서 뽑는다. 1번 편이 먼저 치면 당구대를 반 바퀴 돌려, 먼저 치는 쪽이 보는 것은 늘 같은 꼴이다.</summary>
    internal static class CaromOpening
    {
        private const int Sides = 2;

        public static void Lay(CaromSetup setup, CaromBalls balls, int first, ref PoolRandom random)
        {
            do
            {
                if (setup.Game == CaromGame.Four) LayFour(setup, balls, first, ref random);
                else LayThree(setup, balls, first, ref random);
            }
            while (!AreApart(balls, setup.Tuning.OpenApart));
        }

        private static void LayFour(CaromSetup setup, CaromBalls balls, int first, ref PoolRandom random)
        {
            CaromTuning tuning = setup.Tuning;
            double middle = setup.Table.Width * 0.5;
            double half = setup.Table.Length * 0.5;
            double aside = Draw(0.0, tuning.FourRedAside, tuning, ref random);
            double along = Draw(0.0, tuning.FourRedAlong, tuning, ref random);
            double cueAside = Draw(0.0, tuning.OpenAside, tuning, ref random);
            double cueAlong = Draw(tuning.FourCueLeast, tuning.FourCueMost, tuning, ref random);
            if (random.Next(Sides) == 0) aside = -aside;
            Put(setup, balls, first, CaromBalls.OwnOf(first), middle - cueAside, half - cueAlong);
            Put(setup, balls, first, CaromBalls.OwnOf(1 - first), middle + cueAside, half + cueAlong);
            Put(setup, balls, first, CaromBalls.FirstRed, middle + aside, half - along);
            Put(setup, balls, first, CaromBalls.FirstRed + 1, middle - aside, half + along);
        }

        private static void LayThree(CaromSetup setup, CaromBalls balls, int first, ref PoolRandom random)
        {
            CaromTuning tuning = setup.Tuning;
            double middle = setup.Table.Width * 0.5;
            double aside = Draw(0.0, tuning.OpenAside, tuning, ref random);
            double own = Draw(tuning.ThreeCueLeast, tuning.ThreeCueMost, tuning, ref random);
            double rival = Draw(tuning.ThreeRestLeast, tuning.ThreeRestMost, tuning, ref random);
            double red = Draw(tuning.ThreeRestLeast, tuning.ThreeRestMost, tuning, ref random);
            double other = random.Next(Sides) == 0 ? aside : -aside;
            Put(setup, balls, first, CaromBalls.OwnOf(first), middle - aside, own);
            Put(setup, balls, first, CaromBalls.OwnOf(1 - first), middle + other, rival);
            Put(setup, balls, first, CaromBalls.FirstRed, middle, red);
        }

        private static double Draw(double least, double most, CaromTuning tuning, ref PoolRandom random)
        {
            return Math.Floor((least + (most - least) * random.Next()) / tuning.OpenGrid + 0.5) * tuning.OpenGrid;
        }

        private static void Put(CaromSetup setup, CaromBalls balls, int first, int ball, double x, double y)
        {
            if (first == 0) balls.Put(ball, x, y);
            else balls.Put(ball, setup.Table.Width - x, setup.Table.Length - y);
        }

        private static bool AreApart(CaromBalls balls, double least)
        {
            for (int i = 0; i < balls.Count; i++)
            {
                for (int j = i + 1; j < balls.Count; j++)
                {
                    double dx = balls.Xs[i] - balls.Xs[j];
                    double dy = balls.Ys[i] - balls.Ys[j];
                    if (dx * dx + dy * dy < least * least) return false;
                }
            }

            return true;
        }
    }
}
