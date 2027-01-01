using System.IO;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>시험이 쓰는 옆 당구대. 수치와 당구대, 상대는 게임과 같은 글에서 읽고, 공은 시험이 놓는다.</summary>
    internal static class CaromBed
    {
        public const int Mine = 0;
        public const int Rival = 1;
        public const int Red = 2;
        public const int OtherRed = 3;

        // 자리의 번호 (왼아래부터 시계 방향)
        public const int LeftLow = 0;
        public const int LeftHigh = 1;
        public const int Top = 2;
        public const int RightHigh = 3;
        public const int RightLow = 4;
        public const int Bottom = 5;
        private const string Folder = "Assets/_Project/Scripts/Editor/Data/";

        /// <summary>사구에서 정말 점수가 나는 배치와 샷 (첫 연습의 것).</summary>
        public static double[] ScoringBalls => new[] { 0.22, 0.38, 0.78, 1.42, 0.54, 0.78, 0.46, 1.02 };

        public static CaromShot Scoring => CaromShot.Toward(0.594823, 0.803857, 0.6);

        public static CaromHand NormalHand => CaromHandText.Parse(Read("Carom/Hands/Normal"), HandText.Parse(Read("Hands/Normal")));

        public static CaromRival RivalOf(string name) => CaromRivalText.Parse(Read("Carom/Rivals/" + name));

        public static CaromSetup Setup(CaromGame game, int target = 5, int cushions = 3)
        {
            return new CaromSetup(CaromTuningText.Parse(Read("Carom/CaromTuning")), CaromTableText.Parse(Read("Carom/CaromTable")), game, target, target, cushions);
        }

        /// <summary>공을 차례대로 놓은 판. 0번 편이 칠 차례고 고양이는 그 자리에 앉아 공을 끌지 않았다.</summary>
        public static CaromMatch Lay(CaromGame game, int seat, int rivalSeat, params double[] at)
        {
            var match = new CaromMatch(Setup(game));
            for (int ball = 0; ball < match.Balls.Count; ball++) match.Balls.Put(ball, at[2 * ball], at[2 * ball + 1]);
            match.Arrange(Mine, seat, rivalSeat);
            return match;
        }

        /// <summary>두 공이 겹치지 않게 아무 데나 놓는다.</summary>
        public static void Scatter(CaromMatch match, ref PoolRandom random)
        {
            CaromTuning tuning = match.Setup.Tuning;
            double radius = tuning.BallRadius;
            for (int ball = 0; ball < match.Balls.Count; ball++)
            {
                bool isFree;
                do
                {
                    match.Balls.Put(ball, radius + (match.Setup.Table.Width - 2.0 * radius) * random.Next(), radius + (match.Setup.Table.Length - 2.0 * radius) * random.Next());
                    isFree = true;
                    for (int other = 0; other < ball; other++)
                    {
                        double x = match.Balls.X(ball) - match.Balls.X(other);
                        double y = match.Balls.Y(ball) - match.Balls.Y(other);
                        isFree &= x * x + y * y > 4.0 * radius * radius;
                    }
                }
                while (!isFree);
            }

            int seat = random.Next(match.Setup.Table.SeatCount);
            match.Arrange(random.Next(CaromMatch.Sides), seat, (seat + 1 + random.Next(match.Setup.Table.SeatCount - 1)) % match.Setup.Table.SeatCount);
        }

        /// <summary>아무 쪽, 아무 세기. hasTip 이 아니면 한가운데를 친다.</summary>
        public static CaromShot AnyShot(ref PoolRandom random, bool hasTip)
        {
            double x = random.NextSigned();
            double y = random.NextSigned();
            if (x == 0.0 && y == 0.0) x = 1.0;
            double power = 1.0 - random.Next();
            return hasTip ? CaromShot.Toward(x, y, power, random.NextSigned(), random.NextSigned()) : CaromShot.Toward(x, y, power);
        }

        private static string Read(string name) => File.ReadAllText(Folder + name + ".txt");
    }
}
