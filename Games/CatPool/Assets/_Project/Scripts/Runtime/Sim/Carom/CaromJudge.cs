namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 샷 하나의 판정 (M2 §3.3, §3.4): 친 공이 닿은 것을 차례대로 듣고 점수인지, 아니면 왜 아닌지를 정한다.
    /// 사구의 찜과 삼구의 앞 난간은 치는 순간의 것으로 센다.
    /// </summary>
    internal sealed class CaromJudge
    {
        private readonly CaromSetup _setup;
        private int _rivalBall;
        private int _heldBall;
        private int _seat;

        public CaromJudge(CaromSetup setup)
        {
            _setup = setup;
        }

        /// <summary>친 공이 처음 맞힌 공. 사구에서는 빨간 공만 센다.</summary>
        public int First { get; private set; }

        /// <summary>둘째로 맞힌 다른 공.</summary>
        public int Second { get; private set; }

        /// <summary>둘째 공에 닿기 전에 센 쿠션.</summary>
        public int Cushions { get; private set; }
        public bool HasTouchedRival { get; private set; }

        /// <summary>둘째 공이 찜한 공이었다.</summary>
        public bool IsHeldLate { get; private set; }

        /// <summary>남은 구름이 무엇을 하든 판정이 그대로인가. 사구의 득점은 상대 공을 나중에 건드릴 수 있어 공이 멎어야 정해진다.</summary>
        public bool IsDecided => HasTouchedRival || IsHeldLate || (_setup.Game == CaromGame.Three && Second != CaromBalls.None);

        /// <summary>지금까지로는 점수인가.</summary>
        public bool IsPoint => Miss == CaromMiss.None;

        public CaromMiss Miss
        {
            get
            {
                if (HasTouchedRival) return CaromMiss.RivalBall;
                if (First == CaromBalls.None) return CaromMiss.NoBall;
                if (Second == CaromBalls.None) return CaromMiss.OneBall;
                if (IsHeldLate) return CaromMiss.HeldBall;
                return Cushions < _setup.Cushions ? CaromMiss.FewCushions : CaromMiss.None;
            }
        }

        /// <param name="side">치는 편.</param>
        /// <param name="heldBall">기다리는 고양이가 잡은 공. 없으면 None.</param>
        /// <param name="seat">치는 쪽 고양이의 자리. 없으면 NoSeat.</param>
        public void Begin(int side, int heldBall, int seat)
        {
            _rivalBall = _setup.Game == CaromGame.Four ? CaromBalls.OwnOf(1 - side) : CaromBalls.None;
            _heldBall = heldBall;
            _seat = seat;
            First = CaromBalls.None;
            Second = CaromBalls.None;
            Cushions = 0;
            HasTouchedRival = false;
            IsHeldLate = false;
        }

        /// <summary>친 공이 난간에 닿았다. 몇으로 셌는지를 준다.</summary>
        public int TouchCushion(double x, double y, bool isSide)
        {
            if (Second != CaromBalls.None) return 0;
            int worth = WorthAt(_setup, _seat, x, y, isSide);
            Cushions += worth;
            return worth;
        }

        /// <summary>친 공이 다른 공에 닿았다.</summary>
        public void TouchBall(int ball)
        {
            if (ball == _rivalBall)
            {
                // 까닭은 먼저 일어난 것 하나만 말한다
                if (!IsHeldLate) HasTouchedRival = true;
            }
            else if (First == CaromBalls.None) First = ball;
            else if (Second == CaromBalls.None && ball != First)
            {
                Second = ball;
                IsHeldLate = ball == _heldBall;
            }
        }

        /// <summary>seat 에 고양이를 앉히고 치는 쪽에게 그 난간의 그 점이 몇 쿠션인가.</summary>
        public static int WorthAt(CaromSetup setup, int seat, double x, double y, bool isSide)
        {
            bool isFront = setup.Game == CaromGame.Three && seat != CaromMatch.NoSeat && setup.Table.IsInFront(seat, x, y, isSide, setup.Tuning.FrontReach);
            return isFront ? (int)setup.Tuning.FrontWorth : 1;
        }
    }
}
