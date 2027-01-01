namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 판 하나를 값으로 옮겨 담은 것. 저장이 이것을 적고, 다시 켠 앱이 이것에서 판을 되살린다.
    /// 공의 자리까지 비트 그대로면 되살린 판의 지문이 같아서 상대도 똑같이 생각한다.
    /// </summary>
    public sealed class MatchState
    {
        public MatchState(int ballCount)
        {
            IsOn = new bool[ballCount];
            Xs = new double[ballCount];
            Ys = new double[ballCount];
        }

        public ulong Seed { get; set; }
        public MatchPhase Phase { get; set; }
        public int Shooter { get; set; }
        public int ShotCount { get; set; }
        public int RunLength { get; set; }
        public int Winner { get; set; } = PoolMatch.NoSide;

        /// <summary>마지막에 점수를 낸 편. 샷의 한도에서 비긴 판을 가른다.</summary>
        public int LastScorer { get; set; } = PoolMatch.NoSide;
        public int[] Seats { get; } = new int[PoolMatch.Sides];
        public int[] Scores { get; } = new int[PoolMatch.Sides];

        /// <summary>흰 공까지 센 공마다 천 위에 있나. 떨어진 공의 자리는 0 이다.</summary>
        public bool[] IsOn { get; }
        public double[] Xs { get; }
        public double[] Ys { get; }

        /// <summary>이 약속의 판에서 나올 수 있는 값인가. 손댄 저장이나 데이터가 바뀐 뒤의 저장을 가려낸다.</summary>
        public bool Fits(MatchSetup setup)
        {
            return IsOn.Length == setup.BallCount && FitsTurn(setup.Tuning) && FitsSeats(setup) && FitsBalls(setup.Table) && FitsScores(setup);
        }

        private bool FitsTurn(PoolTuning tuning)
        {
            bool isOver = Phase == MatchPhase.Over;
            if (Phase < MatchPhase.Shot || Phase > MatchPhase.Over || !IsSide(Shooter) || isOver != IsSide(Winner)) return false;
            if (!isOver && Winner != PoolMatch.NoSide) return false;
            if (ShotCount < 0 || ShotCount > tuning.ShotLimit || (!isOver && ShotCount >= tuning.ShotLimit)) return false;

            // 샷을 기다리면 이 차례에 더 칠 수 있고, 아니면 방금 하나는 쳤다
            int least = Phase == MatchPhase.Shot ? 0 : 1;
            double most = Phase == MatchPhase.Shot ? tuning.TurnShotLimit - 1 : tuning.TurnShotLimit;
            return RunLength >= least && RunLength <= most && RunLength <= ShotCount;
        }

        private bool FitsSeats(MatchSetup setup)
        {
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                if (!setup.HasCats && Seats[side] != PoolMatch.NoSeat) return false;
                if (setup.HasCats && (Seats[side] < 0 || Seats[side] >= setup.Table.PocketCount)) return false;
            }

            return !setup.HasCats || Seats[0] != Seats[1];
        }

        // 흰 공은 끝난 판에서만 없을 수 있다
        private bool FitsBalls(PoolTable table)
        {
            if (!IsOn[BallSet.Cue] && Phase != MatchPhase.Over) return false;
            for (int ball = 0; ball < IsOn.Length; ball++)
            {
                if (IsOn[ball] && !(Xs[ball] >= 0.0 && Xs[ball] <= table.Width && Ys[ball] >= 0.0 && Ys[ball] <= table.Length)) return false;
            }

            return true;
        }

        // 떨어진 색 공 하나가 늘 누군가의 1점이다
        private bool FitsScores(MatchSetup setup)
        {
            int fallen = 0;
            for (int ball = 1; ball < IsOn.Length; ball++) fallen += IsOn[ball] ? 0 : 1;
            if (Scores[0] < 0 || Scores[1] < 0 || Scores[0] + Scores[1] != fallen) return false;
            if (fallen == 0 ? LastScorer != PoolMatch.NoSide : !IsSide(LastScorer) || Scores[LastScorer] == 0) return false;
            bool isReached = Scores[0] >= setup.Rack.Target || Scores[1] >= setup.Rack.Target;
            return Phase == MatchPhase.Over ? isReached || ShotCount >= setup.Tuning.ShotLimit : !isReached;
        }

        private static bool IsSide(int side) => side >= 0 && side < PoolMatch.Sides;
    }
}
