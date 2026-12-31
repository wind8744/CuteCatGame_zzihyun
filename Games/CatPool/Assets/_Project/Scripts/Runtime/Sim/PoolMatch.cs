using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 한 판의 진행 (허브 §6): 샷 → 앞발 둘 → 한 번 더, 또는 자리 고르기 → 상대의 차례. 규칙을 어기는 입력은 받지 않고 false 를 준다.
    /// 자리는 차례가 끝난 쪽이 그때만 고른다. 치기 전에는 화면도 봇도 옮길 길이 없다.
    /// </summary>
    public sealed class PoolMatch
    {
        public const int Sides = 2;
        public const int NoSeat = BallSet.None;
        public const int NoSide = -1;

        // 씨앗 하나에서 쓰임새마다 수열을 뗀다
        private const ulong RackStream = 1;

        // 시작 점에 놓을 때 다른 공과 맞닿지 않게 두는 틈 (지름의 배)
        private const double SpotGap = 1.0125;

        private readonly Roller _roller;
        private readonly int[] _seats = new int[Sides];
        private readonly int[] _scores = new int[Sides];
        private int _lastScorer;

        public PoolMatch(MatchSetup setup)
        {
            Setup = setup;
            _roller = new Roller(setup);
            Open(0, 0);
        }

        public MatchSetup Setup { get; }
        public BallSet Balls => _roller.Balls;
        public MatchPhase Phase { get; private set; }

        /// <summary>치거나 자리를 고를 쪽. 끝난 판에서는 마지막에 친 쪽이다.</summary>
        public int Shooter { get; private set; }

        /// <summary>이 판에서 친 샷의 수.</summary>
        public int ShotCount { get; private set; }

        /// <summary>지금 차례에 이어서 친 샷의 수.</summary>
        public int RunLength { get; private set; }

        /// <summary>지금 칠 샷이 이 차례의 마지막인가: 바로 넣어도 한 번 더가 없다.</summary>
        public bool IsLastOfTurn => RunLength + 1 >= Setup.Tuning.TurnShotLimit;
        public ulong Seed { get; private set; }

        /// <summary>이긴 쪽. 아직이면 NoSide 다.</summary>
        public int Winner { get; private set; }

        /// <summary>마지막 샷의 셈.</summary>
        public ShotOutcome LastShot { get; private set; }

        /// <summary>고양이가 앉은 구멍. 고양이가 없는 판이면 NoSeat 다.</summary>
        public int SeatOf(int side) => _seats[side];

        public int ScoreOf(int side) => _scores[side];

        /// <summary>지금 이대로면 그 편의 앞발이 떨어뜨릴 공. 없으면 None 이다.</summary>
        public int InReachOf(int side)
        {
            return _seats[side] == NoSeat ? BallSet.None : InReachFrom(side, _seats[side]);
        }

        /// <summary>그 편의 고양이가 그 구멍에 앉으면 떨어뜨릴 공.</summary>
        public int InReachFrom(int side, int pocket)
        {
            return Balls.NearestTo(Setup.Table.PocketAt(pocket), Setup.ReachOf(side));
        }

        /// <summary>판을 새로 연다. 운은 이 씨앗에서만 나온다.</summary>
        public void Open(ulong seed, int firstShooter)
        {
            if (firstShooter < 0 || firstShooter >= Sides) throw new ArgumentOutOfRangeException(nameof(firstShooter));
            Seed = seed;
            Shooter = firstShooter;
            Phase = MatchPhase.Shot;
            Winner = NoSide;
            ShotCount = 0;
            RunLength = 0;
            LastShot = default;
            _lastScorer = NoSide;
            for (int side = 0; side < Sides; side++)
            {
                _scores[side] = 0;
                _seats[side] = Setup.HasCats ? Setup.Table.StartSeatOf(side) : NoSeat;
            }

            LayRack();
        }

        /// <summary>친다. 그 자리에서 다 멎고 두 앞발이 뻗은 뒤까지 셈한다. 샷을 기다리는 때가 아니면 false 다.</summary>
        public bool Shoot(in Shot shot, ShotRecord record = null)
        {
            if (Phase != MatchPhase.Shot) return false;
            double speed = Math.Max(Setup.Tuning.MinSpeed, Math.Min(Setup.Tuning.MaxSpeed, shot.Speed));
            _roller.Strike(Shot.Toward(shot.DirectionX, shot.DirectionY, speed), _seats[0], _seats[1]);
            int ticks = _roller.Run(record);
            ShotCount++;
            RunLength++;
            Settle(ticks, record);
            return true;
        }

        /// <summary>차례가 끝난 쪽이 지금 앉을 수 있는 구멍인가. 지금 자리도 된다.</summary>
        public bool CanSit(int pocket)
        {
            return Phase == MatchPhase.Seat && pocket >= 0 && pocket < Setup.Table.PocketCount && pocket != _seats[1 - Shooter];
        }

        /// <summary>자리를 고르고 차례를 넘긴다. 겹친 공은 밀지 않는다. 고를 수 없는 때나 구멍이면 false 다.</summary>
        public bool Sit(int pocket)
        {
            if (!CanSit(pocket)) return false;
            _seats[Shooter] = pocket;
            PassTurn();
            return true;
        }

        /// <summary>같은 약속으로 연 다른 판을 그대로 베낀다. 봇이 머릿속에서 굴려 볼 때 쓴다.</summary>
        public void CopyFrom(PoolMatch other)
        {
            Balls.CopyFrom(other.Balls);
            Phase = other.Phase;
            Shooter = other.Shooter;
            ShotCount = other.ShotCount;
            RunLength = other.RunLength;
            Seed = other.Seed;
            Winner = other.Winner;
            LastShot = other.LastShot;
            _lastScorer = other._lastScorer;
            for (int side = 0; side < Sides; side++)
            {
                _seats[side] = other._seats[side];
                _scores[side] = other._scores[side];
            }
        }

        /// <summary>베끼되 한 편의 고양이를 없는 것으로 친다. 상대의 고양이를 모르는 봇을 재는 데만 쓴다.</summary>
        public void CopyWithoutCat(PoolMatch other, int side)
        {
            CopyFrom(other);
            _seats[side] = NoSeat;
        }

        /// <summary>지금의 판을 값으로 적는다. 저장이 쓴다. 마지막 샷의 셈(LastShot)은 넣지 않는다: 다음 규칙에도 봇의 생각에도 들지 않는다.</summary>
        public void WriteTo(MatchState state)
        {
            state.Seed = Seed;
            state.Phase = Phase;
            state.Shooter = Shooter;
            state.ShotCount = ShotCount;
            state.RunLength = RunLength;
            state.Winner = Winner;
            state.LastScorer = _lastScorer;
            for (int side = 0; side < Sides; side++)
            {
                state.Seats[side] = _seats[side];
                state.Scores[side] = _scores[side];
            }

            for (int ball = 0; ball < Balls.Count; ball++)
            {
                bool isOn = Balls.IsOn(ball);
                state.IsOn[ball] = isOn;
                state.Xs[ball] = isOn ? Balls.X(ball) : 0.0;
                state.Ys[ball] = isOn ? Balls.Y(ball) : 0.0;
            }
        }

        /// <summary>적어 둔 판을 그대로 되살린다. 이 약속의 판에서 나올 수 없는 값이면 아무것도 바꾸지 않고 false 다.</summary>
        public bool TryRestore(MatchState state)
        {
            if (!state.Fits(Setup)) return false;
            Seed = state.Seed;
            Phase = state.Phase;
            Shooter = state.Shooter;
            ShotCount = state.ShotCount;
            RunLength = state.RunLength;
            Winner = state.Winner;
            LastShot = default;
            _lastScorer = state.LastScorer;
            for (int side = 0; side < Sides; side++)
            {
                _seats[side] = state.Seats[side];
                _scores[side] = state.Scores[side];
            }

            for (int ball = 0; ball < Balls.Count; ball++)
            {
                Balls.Put(ball, state.Xs[ball], state.Ys[ball]);
                if (!state.IsOn[ball]) Balls.Remove(ball);
            }

            return true;
        }

        /// <summary>판의 모든 것 (공, 자리, 점수, 차례, 씨앗) 의 지문. 봇의 생각에 드는 운도 여기서 나온다.</summary>
        public ulong Fingerprint()
        {
            var hash = new StateHash();
            hash.Add((long)Seed);
            hash.Add((long)Phase | ((long)Shooter << 8) | ((long)ShotCount << 16) | ((long)RunLength << 32));
            hash.Add(Winner);
            hash.Add(_lastScorer);
            for (int side = 0; side < Sides; side++)
            {
                hash.Add(_seats[side]);
                hash.Add(_scores[side]);
            }

            for (int i = 0; i < Balls.Count; i++)
            {
                hash.Add(Balls.IsOn(i) ? 1L : 0L);
                if (!Balls.IsOn(i)) continue;
                hash.Add(Balls.X(i));
                hash.Add(Balls.Y(i));
            }

            return hash.Value;
        }

        // 시험과 실행기가 판을 원하는 대로 놓는다
        internal void Arrange(int shooter, int seat0, int seat1, int score0 = 0, int score1 = 0)
        {
            Shooter = shooter;
            _seats[0] = seat0;
            _seats[1] = seat1;
            _scores[0] = score0;
            _scores[1] = score1;
        }

        private void LayRack()
        {
            PoolRandom random = PoolRandom.Of(Seed, RackStream);
            PoolTable table = Setup.Table;
            Rack rack = Setup.Rack;
            double jitter = Setup.Tuning.RackJitter;
            Balls.Put(BallSet.Cue, table.CueX, table.CueY);
            for (int ball = 1; ball < Balls.Count; ball++)
            {
                double x = table.Width * 0.5 + rack.OffsetX(ball) + random.NextSigned() * jitter;
                double y = table.Length * rack.Height + rack.OffsetY(ball) + random.NextSigned() * jitter;
                Balls.Put(ball, x, y);
            }
        }

        // 멎은 뒤의 셈 (허브 §6.3). 친 쪽을 먼저 다 세고, 거기서 끝났으면 상대 고양이는 뻗지 않는다.
        private void Settle(int ticks, ShotRecord record)
        {
            int me = Shooter;
            int rival = 1 - me;
            int direct = _roller.PottedColours;
            CueLoss loss = Balls.IsOn(BallSet.Cue) ? CueLoss.None : CueLoss.Pocket;

            int own = Tap(me, ticks, record);
            if (own == BallSet.Cue) loss = CueLoss.OwnPaw;
            AddPoints(me, direct + (own > BallSet.Cue ? 1 : 0));
            bool isWon = _scores[me] >= Setup.Rack.Target;

            int rivals = isWon ? BallSet.None : Tap(rival, ticks, record);
            if (rivals == BallSet.Cue) loss = CueLoss.RivalPaw;
            AddPoints(rival, rivals > BallSet.Cue ? 1 : 0);

            Winner = FindWinner();
            bool hasEarned = direct > 0 && Winner == NoSide && RunLength < Setup.Tuning.TurnShotLimit;
            bool isAgain = hasEarned && loss == CueLoss.None;
            LastShot = new ShotOutcome(me, direct, own, rivals, loss, _roller.FirstHit, isAgain, hasEarned && !isAgain, ticks);
            if (Winner != NoSide)
            {
                Phase = MatchPhase.Over;
                return;
            }

            // 흰 공은 자리를 고르기 전에 돌아와 있다
            if (loss != CueLoss.None) ReturnCue(ticks, record);
            if (isAgain) return;
            if (Setup.HasCats) Phase = MatchPhase.Seat;
            else PassTurn();
        }

        private int Tap(int side, int ticks, ShotRecord record)
        {
            int ball = InReachOf(side);
            if (ball == BallSet.None) return ball;
            Balls.Remove(ball);
            record?.Add(new ShotEvent(ShotEventKind.Tapped, ticks * Setup.TickTime, ball, _seats[side], Balls.X(ball), Balls.Y(ball), 0.0));
            return ball;
        }

        private void AddPoints(int side, int points)
        {
            if (points == 0) return;
            _scores[side] += points;
            _lastScorer = side;
        }

        private int FindWinner()
        {
            for (int i = 0; i < Sides; i++)
            {
                int side = i == 0 ? Shooter : 1 - Shooter;
                if (_scores[side] >= Setup.Rack.Target) return side;
            }

            if (ShotCount < Setup.Tuning.ShotLimit) return NoSide;
            if (_scores[0] != _scores[1]) return _scores[0] > _scores[1] ? 0 : 1;

            // 한도까지 아무도 못 넣은 판은 규칙에 없다. 마지막에 치지 않은 쪽에게 준다.
            return _lastScorer != NoSide ? _lastScorer : 1 - Shooter;
        }

        private void PassTurn()
        {
            Shooter = 1 - Shooter;
            RunLength = 0;
            Phase = MatchPhase.Shot;
        }

        // 시작 점이 막혀 있으면 위로 올라가며 빈 데를 찾고, 끝까지 없으면 아래로 내려간다
        private void ReturnCue(int ticks, ShotRecord record)
        {
            PoolTable table = Setup.Table;
            double step = Setup.Tuning.CueSpotStep;
            double y = table.CueY;
            while (!IsFree(table.CueX, y) && y <= table.Length) y += step;
            if (y > table.Length)
            {
                y = table.CueY;
                while (!IsFree(table.CueX, y) && y > 0.0) y -= step;
            }

            Balls.Put(BallSet.Cue, table.CueX, y);
            record?.Add(new ShotEvent(ShotEventKind.CueReturned, ticks * Setup.TickTime, BallSet.Cue, BallSet.None, table.CueX, y, 0.0));
        }

        // 천 안이고, 다른 공과 자는 고양이, 구멍에서 떨어져 있나
        private bool IsFree(double x, double y)
        {
            double radius = Setup.Tuning.BallRadius;
            PoolTable table = Setup.Table;
            if (y < radius || y > table.Length - radius) return false;
            for (int i = 1; i < Balls.Count; i++)
            {
                if (Balls.IsOn(i) && IsWithin(Balls.X(i) - x, Balls.Y(i) - y, 2.0 * radius * SpotGap)) return false;
            }

            for (int i = 0; i < table.SleeperCount; i++)
            {
                ref readonly SoftBody sleeper = ref table.SleeperAt(i);
                if (IsWithin(sleeper.X - x, sleeper.Y - y, sleeper.Radius + radius * SpotGap)) return false;
            }

            for (int i = 0; i < table.PocketCount; i++)
            {
                ref readonly Pocket pocket = ref table.PocketAt(i);
                if (IsWithin(pocket.X - x, pocket.Y - y, pocket.Radius + radius)) return false;
            }

            return true;
        }

        private static bool IsWithin(double dx, double dy, double distance)
        {
            return dx * dx + dy * dy < distance * distance;
        }
    }
}
