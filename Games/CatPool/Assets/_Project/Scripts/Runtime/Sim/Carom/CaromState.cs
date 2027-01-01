namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 옆 당구대의 판 하나를 값으로 옮겨 담은 것 (M2 §7). 저장이 이것을 적고, 다시 켠 앱이 이것에서 판을 되살린다.
    /// 잡힌 공은 적지 않는다: 자리와 공에서 다시 셈해도 같다.
    /// </summary>
    public sealed class CaromState
    {
        // 맞닿아 멎은 두 공은 마지막 자리의 어림만큼 겹쳐 보일 수 있다
        private const double Close = 1e-6;

        public CaromState(int ballCount)
        {
            Xs = new double[ballCount];
            Ys = new double[ballCount];
        }

        public ulong Seed { get; set; }
        public CaromPhase Phase { get; set; }
        public int Shooter { get; set; }
        public int ShotCount { get; set; }

        /// <summary>지금 차례에 이어서 낸 점수.</summary>
        public int RunLength { get; set; }
        public int Winner { get; set; } = CaromMatch.NoSide;
        public int[] Seats { get; } = new int[CaromMatch.Sides];
        public int[] Scores { get; } = new int[CaromMatch.Sides];
        public double[] Xs { get; }
        public double[] Ys { get; }

        /// <summary>이 약속의 판에서 나올 수 있는 값인가. 손댄 저장이나 데이터가 바뀐 뒤의 저장을 가려낸다.</summary>
        public bool Fits(CaromSetup setup)
        {
            return Xs.Length == setup.BallCount && FitsTurn(setup) && FitsSeats(setup.Table) && FitsScores(setup) && FitsBalls(setup);
        }

        private bool FitsTurn(CaromSetup setup)
        {
            bool isOver = Phase == CaromPhase.Over;
            if (Phase < CaromPhase.Shot || Phase > CaromPhase.Over || !IsSide(Shooter)) return false;
            if (Winner != (isOver ? Shooter : CaromMatch.NoSide)) return false;
            if (Phase == CaromPhase.Seat && setup.Game != CaromGame.Four) return false;

            // 이어 낸 점수는 모두 지금 치는 쪽의 것이다. 놓친 샷은 점수보다 적어도 하나 많다.
            if (RunLength < 0 || RunLength > Scores[Shooter] || (isOver && RunLength == 0)) return false;
            bool hasMissed = Phase == CaromPhase.Seat || (Phase == CaromPhase.Shot && RunLength == 0 && ShotCount > 0);
            return ShotCount >= Scores[0] + Scores[1] + (hasMissed ? 1 : 0);
        }

        // 자리에 아무도 없는 판은 연습에만 있고 연습은 적지 않는다
        private bool FitsSeats(CaromTable table)
        {
            foreach (int seat in Seats)
            {
                if (seat < 0 || seat >= table.SeatCount) return false;
            }

            return Seats[0] != Seats[1];
        }

        // 목표에 닿은 쪽은 이긴 쪽 하나뿐이다
        private bool FitsScores(CaromSetup setup)
        {
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                int target = setup.TargetOf(side);
                if (Scores[side] < 0 || Scores[side] > target || Scores[side] == target != (side == Winner)) return false;
            }

            return true;
        }

        private bool FitsBalls(CaromSetup setup)
        {
            double radius = setup.Tuning.BallRadius;
            double low = radius - Close;
            double least = 2.0 * radius - Close;
            for (int i = 0; i < Xs.Length; i++)
            {
                if (!(Xs[i] >= low && Xs[i] <= setup.Table.Width - low && Ys[i] >= low && Ys[i] <= setup.Table.Length - low)) return false;
                for (int j = 0; j < i; j++)
                {
                    double dx = Xs[i] - Xs[j];
                    double dy = Ys[i] - Ys[j];
                    if (dx * dx + dy * dy < least * least) return false;
                }
            }

            return true;
        }

        private static bool IsSide(int side) => side >= 0 && side < CaromMatch.Sides;
    }
}
