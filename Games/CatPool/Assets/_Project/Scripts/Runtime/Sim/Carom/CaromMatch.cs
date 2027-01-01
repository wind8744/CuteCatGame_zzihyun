using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 옆 당구대 한 판의 진행 (M2 §3): 샷 → (사구에서 놓치면 자리 고르기) → (사구면) 앞발 둘 → 이어 치거나 상대의 차례.
    /// 사구의 자리는 놓친 쪽이 그때만 고르고, 삼구의 자리는 치는 쪽이 겨누는 동안 몇 번이든 옮긴다. 규칙을 어기는 입력은 받지 않고 false 를 준다.
    /// </summary>
    public sealed class CaromMatch
    {
        public const int Sides = 2;
        public const int NoSeat = -1;
        public const int NoSide = -1;

        // 씨앗 하나에서 쓰임새마다 수열을 뗀다
        private const ulong OpeningStream = 1;

        private readonly SpinRoller _roller;
        private readonly int[] _seats = new int[Sides];
        private readonly int[] _scores = new int[Sides];
        private readonly CaromPull[] _pulls = new CaromPull[Sides];

        public CaromMatch(CaromSetup setup)
        {
            Setup = setup;
            _roller = new SpinRoller(setup);
            Open(0, 0);
        }

        public CaromSetup Setup { get; }
        public CaromBalls Balls => _roller.Balls;
        public CaromPhase Phase { get; private set; }

        /// <summary>치거나 자리를 고를 쪽. 끝난 판에서는 이긴 쪽이다.</summary>
        public int Shooter { get; private set; }

        /// <summary>이 판에서 친 샷의 수.</summary>
        public int ShotCount { get; private set; }

        /// <summary>지금 차례에 이어서 낸 점수.</summary>
        public int RunLength { get; private set; }
        public ulong Seed { get; private set; }

        /// <summary>이긴 쪽. 아직이면 NoSide 다.</summary>
        public int Winner { get; private set; }

        /// <summary>마지막 샷의 셈.</summary>
        public CaromOutcome LastShot { get; private set; }

        /// <summary>앞발을 먼저 낸 쪽: 방금 친 편이고, 판이 열릴 때는 먼저 칠 편이다.</summary>
        public int FirstPaw { get; private set; }

        /// <summary>그 편의 고양이가 마지막으로 끌어온 공. 자리를 고르는 동안과 끝난 판에서는 아무것도 아니다.</summary>
        public CaromPull PullOf(int side) => _pulls[side];

        /// <summary>그 편의 고양이가 잡은 공 (사구). 다른 편이 칠 때 이 공을 둘째로 맞히면 점수가 아니다. 없으면 None 이다.</summary>
        public int HeldBy(int side) => Setup.Game == CaromGame.Four ? _pulls[side].Ball : CaromBalls.None;

        /// <summary>고양이가 앉은 자리. 고양이가 없는 연습이면 NoSeat 다.</summary>
        public int SeatOf(int side) => _seats[side];

        public int ScoreOf(int side) => _scores[side];

        /// <summary>지금 치는 쪽에게 난간의 그 점은 몇 쿠션인가.</summary>
        public int CushionWorthAt(double x, double y, bool isSide) => CaromJudge.WorthAt(Setup, _seats[Shooter], x, y, isSide);

        /// <summary>판을 새로 연다. 운은 이 씨앗에서만 나온다.</summary>
        public void Open(ulong seed, int firstShooter)
        {
            if (firstShooter < 0 || firstShooter >= Sides) throw new ArgumentOutOfRangeException(nameof(firstShooter));
            Begin(seed, firstShooter);
            for (int side = 0; side < Sides; side++) _seats[side] = Setup.Table.StartSeatOf(side);
            PoolRandom random = PoolRandom.Of(seed, OpeningStream);
            CaromOpening.Lay(Setup, Balls, firstShooter, ref random);
            PullBoth(firstShooter);
        }

        /// <summary>연습의 배치를 놓는다. 0번 편이 친다.</summary>
        public void Lay(CaromLesson lesson)
        {
            if (lesson.Game != Setup.Game) throw new ArgumentException("다른 놀이의 연습이다");
            Begin(0, 0);
            for (int ball = 0; ball < Balls.Count; ball++) Balls.Put(ball, lesson.X(ball), lesson.Y(ball));
            _seats[0] = lesson.Seat;
            _seats[1] = lesson.RivalSeat;
            PullBoth(0);
        }

        /// <summary>친다. 그 자리에서 다 멎은 뒤까지 셈한다. 샷을 기다리는 때가 아니면 false 다.</summary>
        public bool Shoot(in CaromShot shot, CaromRecord record = null)
        {
            if (Phase != CaromPhase.Shot) return false;
            int me = Shooter;
            _roller.Strike(me, shot, HeldBy(1 - me), _seats[me]);
            int ticks = _roller.Run(record);
            CaromJudge judge = _roller.Judge;
            ShotCount++;
            if (judge.IsPoint) RunLength++;
            LastShot = new CaromOutcome(me, judge.Miss, judge.First, judge.Second, judge.Cushions, RunLength, ticks, _roller.DecidedTick * Setup.TickTime);
            ClearPulls();
            if (judge.IsPoint)
            {
                _scores[me]++;
                if (_scores[me] < Setup.TargetOf(me))
                {
                    PullBoth(me);
                    return true;
                }

                Winner = me;
                Phase = CaromPhase.Over;
                return true;
            }

            if (Setup.Game == CaromGame.Four && _seats[me] != NoSeat) Phase = CaromPhase.Seat;
            else PassTurn();
            return true;
        }

        /// <summary>지금 Shooter 가 앉을 수 있는 자리인가. 지금 자리도 된다.</summary>
        public bool CanSit(int seat)
        {
            CaromPhase when = Setup.Game == CaromGame.Four ? CaromPhase.Seat : CaromPhase.Shot;
            return Phase == when && _seats[Shooter] != NoSeat && seat >= 0 && seat < Setup.Table.SeatCount && seat != _seats[1 - Shooter];
        }

        /// <summary>앉는다. 사구에서는 앞발이 나오고 차례가 넘어간다. 삼구에서는 자리만 바뀐다. 앉을 수 없는 때나 자리면 false 다.</summary>
        public bool Sit(int seat)
        {
            if (!CanSit(seat)) return false;
            _seats[Shooter] = seat;
            if (Setup.Game == CaromGame.Four) PassTurn();
            return true;
        }

        /// <summary>같은 약속으로 연 다른 판을 그대로 베낀다. 봇이 머릿속에서 굴려 볼 때 쓴다.</summary>
        public void CopyFrom(CaromMatch other)
        {
            Balls.CopyFrom(other.Balls);
            Phase = other.Phase;
            Shooter = other.Shooter;
            ShotCount = other.ShotCount;
            RunLength = other.RunLength;
            Seed = other.Seed;
            Winner = other.Winner;
            LastShot = other.LastShot;
            FirstPaw = other.FirstPaw;
            for (int side = 0; side < Sides; side++)
            {
                _seats[side] = other._seats[side];
                _scores[side] = other._scores[side];
                _pulls[side] = other._pulls[side];
            }
        }

        /// <summary>지금의 판을 값으로 적는다. 저장이 쓴다.</summary>
        public void WriteTo(CaromState state)
        {
            state.Seed = Seed;
            state.Phase = Phase;
            state.Shooter = Shooter;
            state.ShotCount = ShotCount;
            state.RunLength = RunLength;
            state.Winner = Winner;
            for (int side = 0; side < Sides; side++)
            {
                state.Seats[side] = _seats[side];
                state.Scores[side] = _scores[side];
            }

            for (int ball = 0; ball < Balls.Count; ball++)
            {
                state.Xs[ball] = Balls.X(ball);
                state.Ys[ball] = Balls.Y(ball);
            }
        }

        /// <summary>적어 둔 판을 그대로 되살린다. 잡힌 공은 다시 셈하고 공은 끌지 않는다. 나올 수 없는 값이면 아무것도 바꾸지 않고 false 다.</summary>
        public bool TryRestore(CaromState state)
        {
            if (!state.Fits(Setup)) return false;
            Seed = state.Seed;
            Phase = state.Phase;
            Shooter = state.Shooter;
            ShotCount = state.ShotCount;
            RunLength = state.RunLength;
            Winner = state.Winner;
            LastShot = default;
            for (int side = 0; side < Sides; side++)
            {
                _seats[side] = state.Seats[side];
                _scores[side] = state.Scores[side];
            }

            for (int ball = 0; ball < Balls.Count; ball++) Balls.Put(ball, state.Xs[ball], state.Ys[ball]);
            ClearPulls();

            // 이어 치는 중이거나 첫 샷이면 칠 쪽이, 아니면 방금 놓친 쪽이 앞발을 먼저 냈다
            FirstPaw = RunLength > 0 || ShotCount == 0 ? Shooter : 1 - Shooter;
            if (Phase == CaromPhase.Shot) HoldBoth();
            return true;
        }

        /// <summary>판의 모든 것 (공, 자리, 점수, 차례, 씨앗) 의 지문. 봇의 생각에 드는 운도 여기서 나온다.</summary>
        public ulong Fingerprint()
        {
            var hash = new StateHash();
            hash.Add((long)Seed);
            hash.Add((long)Phase | ((long)Shooter << 8) | ((long)ShotCount << 16) | ((long)RunLength << 32));
            hash.Add(Winner);
            for (int side = 0; side < Sides; side++)
            {
                hash.Add(_seats[side]);
                hash.Add(_scores[side]);
            }

            for (int i = 0; i < Balls.Count; i++)
            {
                hash.Add(Balls.X(i));
                hash.Add(Balls.Y(i));
            }

            return hash.Value;
        }

        // 시험이 판을 원하는 대로 놓는다. 공을 놓은 뒤에 부르고, 공은 끌지 않는다
        internal void Arrange(int shooter, int seat0, int seat1, int score0 = 0, int score1 = 0)
        {
            Begin(Seed, shooter);
            _seats[0] = seat0;
            _seats[1] = seat1;
            _scores[0] = score0;
            _scores[1] = score1;
            FirstPaw = 1 - shooter;
            HoldBoth();
        }

        private void Begin(ulong seed, int shooter)
        {
            Seed = seed;
            Shooter = shooter;
            Phase = CaromPhase.Shot;
            Winner = NoSide;
            ShotCount = 0;
            RunLength = 0;
            LastShot = default;
            _scores[0] = 0;
            _scores[1] = 0;
        }

        private void PassTurn()
        {
            int last = Shooter;
            Shooter = 1 - last;
            RunLength = 0;
            Phase = CaromPhase.Shot;
            PullBoth(last);
        }

        private void PullBoth(int first)
        {
            FirstPaw = first;
            ClearPulls();

            // 앞발은 사구의 것이다. 삼구에서 끌면 내 고양이가 상대의 공을 놓아 주는 것으로 읽혔다 (M2 §3.4).
            if (Setup.Game == CaromGame.Three) return;
            _pulls[first] = Pull(first, CaromBalls.None);
            _pulls[1 - first] = Pull(1 - first, HeldBy(first));
        }

        private CaromPull Pull(int side, int except)
        {
            return CaromPaw.Pull(Setup, Balls, _seats[side], CaromPaw.Pick(Setup, Balls, _seats[side], except));
        }

        private void HoldBoth()
        {
            _pulls[FirstPaw] = Hold(FirstPaw, CaromBalls.None);
            _pulls[1 - FirstPaw] = Hold(1 - FirstPaw, HeldBy(FirstPaw));
        }

        private CaromPull Hold(int side, int except)
        {
            int ball = CaromPaw.Pick(Setup, Balls, _seats[side], except);
            return ball == CaromBalls.None ? CaromPull.Nothing : new CaromPull(ball, Balls.X(ball), Balls.Y(ball), Balls.X(ball), Balls.Y(ball));
        }

        private void ClearPulls()
        {
            _pulls[0] = CaromPull.Nothing;
            _pulls[1] = CaromPull.Nothing;
        }
    }
}
