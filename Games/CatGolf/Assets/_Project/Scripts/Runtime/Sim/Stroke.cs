using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>
    /// 한 타: 톡에서 공이 끝날 때까지. 게임은 Begin 뒤에 Tick 을 부르고, 미리보기와 봇은 같은 것을 RunTo 로 끝까지 돌린다.
    /// 공의 길은 톡을 친 순간 끝까지 정해지고 (무작위가 없다) 덮친 순간 다시 정해진다. 만든 뒤에는 할당하지 않는다.
    /// </summary>
    public sealed class Stroke
    {
        private const int NotYet = -1;

        // 공 뒤가 막혔을 때 고양이가 공 쪽으로 다가서는 간격 수
        private const int StanceTries = 11;

        // 덮친 뒤 다시 쫓기까지의 숨
        private const double RecoverTime = 0.25;

        private readonly Field _field;
        private readonly CatChaser _chaser;
        private readonly BallTrack _track = new BallTrack();
        private readonly CatState[] _cats = new CatState[BallTrack.Capacity];
        private readonly bool[] _canPounce = new bool[BallTrack.Capacity];
        private readonly int _startTicks;
        private readonly int _readyTicks;
        private readonly int _leapTicks;
        private readonly int _recoverTicks;

        private int _contactTick;
        private PounceInput _pounce;

        public Stroke(Field field, WalkMap map)
        {
            _field = field;
            _chaser = new CatChaser(field, map);
            _startTicks = SimClock.ToTicks(field.Tuning.CatStartDelay);
            _readyTicks = SimClock.ToTicks(field.Tuning.PounceReadyTime);
            _leapTicks = SimClock.ToTicks(field.Tuning.PounceLeapTime);
            _recoverTicks = SimClock.ToTicks(RecoverTime);
        }

        /// <summary>톡 뒤로 지난 틱.</summary>
        public int CurrentTick { get; private set; }

        /// <summary>공이 끝나는 틱. 덮치면 바뀐다.</summary>
        public int LastTick => _track.LastTick;
        public bool IsOver => CurrentTick >= _track.LastTick;

        /// <summary>이대로 두면 (이미 덮쳤으면 그대로) 공이 어떻게 끝나는가.</summary>
        public BallEnd Outcome => _track.End;

        /// <summary>지금의 공의 끝. 아직 구르면 Rolling 이다.</summary>
        public BallEnd End => IsOver ? _track.End : BallEnd.Rolling;
        public ref readonly BallState Ball => ref _track[CurrentTick];
        public CatState Cat => _cats[CurrentTick];

        /// <summary>지금 덮치기를 시작할 수 있는가. 한 타에 한 번이다.</summary>
        public bool CanPounce => _canPounce[CurrentTick];
        public bool HasPounced => _pounce.Kind != PounceKind.None;

        /// <summary>덮친 발이 공에 닿는 틱. 안 덮쳤으면 -1.</summary>
        public int ContactTick => _contactTick;

        /// <summary>손가락이 덮치기를 누르고 있는가. 닿기 앞에 미리 눌러도 된다.</summary>
        public bool IsPounceHeld { get; private set; }

        /// <summary>누르고 있고 지금 덮칠 수 있다. 이 동안 게임이 시간을 늦춘다.</summary>
        public bool IsAimingPounce => IsPounceHeld && CanPounce;

        /// <summary>누르고 덮칠 때까지 걸리는 틱 (뛰는 시간).</summary>
        public int LeapTicks => _leapTicks;

        /// <summary>공이 선 자리에서 톡을 친다.</summary>
        public void Begin(double x, double y, ShotInput shot, IRollDisturbance disturbance = null)
        {
            CurrentTick = 0;
            _contactTick = NotYet;
            _pounce = default;
            IsPounceHeld = false;
            _track.Roll(_field, _field.Tap(x, y, shot), 0, disturbance);
            shot.GetDirection(out double dx, out double dy);
            PlaceBehind(x, y, dx, dy);
            Record();
        }

        /// <summary>한 틱 나아간다. 공이 끝났으면 아무 일도 없고 false 다.</summary>
        public bool Tick()
        {
            if (IsOver) return false;
            if (CurrentTick >= _contactTick) _chaser.Step(CurrentTick, _track);
            CurrentTick++;
            if (CurrentTick == _contactTick) Land();
            Record();
            return true;
        }

        /// <summary>그 틱까지 (공이 먼저 끝나면 거기까지) 돌린다.</summary>
        public void RunTo(int tick)
        {
            while (CurrentTick < tick && Tick())
            {
            }
        }

        /// <summary>지나온 틱의 고양이.</summary>
        public CatState CatAt(int tick)
        {
            return _cats[tick];
        }

        /// <summary>그 틱의 공. 앞으로의 틱은 이대로 두었을 때의 길이다.</summary>
        public ref readonly BallState BallAt(int tick)
        {
            return ref _track[tick];
        }

        /// <summary>지나온 틱에 덮치기를 시작할 수 있었는가.</summary>
        public bool CanPounceAt(int tick)
        {
            return _canPounce[tick];
        }

        /// <summary>덮치기를 누른다. 고양이가 닿기 앞이면 닿는 순간부터 IsAimingPounce 가 된다.</summary>
        public void PressPounce()
        {
            IsPounceHeld = true;
        }

        /// <summary>누르던 것을 없던 일로 한다. 기회는 남는다.</summary>
        public void CancelPounce()
        {
            IsPounceHeld = false;
        }

        /// <summary>놓는다. 지금 덮칠 수 있으면 덮치고, 아니면 아무 일도 없이 기회가 남는다.</summary>
        public bool ReleasePounce(PounceInput input)
        {
            bool wasHeld = IsPounceHeld;
            IsPounceHeld = false;
            return wasHeld && TryPounce(input);
        }

        /// <summary>지금 뛴다. 공에는 LeapTicks 뒤에 닿는다. 못 덮치는 때면 false 다.</summary>
        public bool TryPounce(PounceInput input)
        {
            if (!CanPounce || input.Kind == PounceKind.None) return false;
            _pounce = input;
            _contactTick = CurrentTick + _leapTicks;
            _canPounce[CurrentTick] = false;
            _cats[CurrentTick].Mode = CatMode.Leaping;
            return true;
        }

        /// <summary>지금 이렇게 덮치면 공이 갈 길. 화살과 내려앉을 점을 그릴 때 쓴다. 못 덮치는 때면 false 다.</summary>
        public bool TryPreviewPounce(PounceInput input, BallTrack into)
        {
            if (!CanPounce || input.Kind == PounceKind.None) return false;
            Resolve(_field, _track[CurrentTick + _leapTicks], input, into, 0);
            return true;
        }

        /// <summary>그 공을 덮친 뒤의 길을 from 틱부터 굴려 담는다. 본게임, 미리보기, 봇이 모두 이것을 쓴다.</summary>
        public static void Resolve(Field field, in BallState ball, PounceInput input, BallTrack into, int from, IRollDisturbance disturbance = null)
        {
            if (input.Kind == PounceKind.Catch)
            {
                BallState caught = field.Catch(ball);
                if (field.IsOverCup(ball.X, ball.Y)) into.FinishInCup(caught, from);
                else into.Roll(field, caught, from, disturbance);
                return;
            }

            input.GetDirection(out double dx, out double dy);
            into.Roll(field, field.Bat(ball, dx, dy), from, disturbance);
        }

        // 고양이는 나갈 쪽의 반대편에 선다. 벽이나 물, 은박지가 바로 뒤에 있으면 그 앞까지 다가선다.
        // 공이 은박지 위에 서 있으면 발끝으로 살금살금 들어가 친다 (허브 §7).
        private void PlaceBehind(double x, double y, double dx, double dy)
        {
            bool isOnFoil = _field.IsForbiddenToCat(x, y);
            double distance = _field.Tuning.CatStanceDistance;
            for (int i = 0; i < StanceTries; i++)
            {
                double back = distance * (StanceTries - i) / StanceTries;
                double catX = x - dx * back;
                double catY = y - dy * back;
                bool isClear = isOnFoil ? !_field.IsBlockedByHigh(x, y, catX, catY) && !_field.IsOn(ZoneKind.Water, catX, catY) : _field.CanWalk(x, y, catX, catY);
                if (!isClear) continue;
                _chaser.Place(catX, catY, _startTicks, false);
                return;
            }

            _chaser.Place(x, y, _startTicks, false);
        }

        // 발이 닿았다. 공의 남은 길을 다시 굴리고, 고양이는 공 앞에 내려선다.
        private void Land()
        {
            int leapTick = _contactTick - _leapTicks;
            CatState from = _cats[leapTick];
            BallState ball = _track[_contactTick];
            Resolve(_field, ball, _pounce, _track, _contactTick);
            GetLanding(from, ball, out double x, out double y);
            _chaser.Place(x, y, _contactTick + _recoverTicks, from.HasCatnip);
        }

        private void GetLanding(in CatState from, in BallState ball, out double x, out double y)
        {
            x = from.X;
            y = from.Y;
            double length = Geometry.Distance(from.X, from.Y, ball.X, ball.Y);
            double stop = _field.Tuning.CatStopDistance;
            if (length <= stop) return;
            double part = (length - stop) / length;
            x += (ball.X - from.X) * part;
            y += (ball.Y - from.Y) * part;
            if (!_field.IsForbiddenToCat(x, y)) return;

            // 물 앞에서 멈출 자리가 물이면 공이 있던 마른 자리에 선다
            x = ball.X;
            y = ball.Y;
        }

        private void Record()
        {
            if (HasPounced && CurrentTick < _contactTick)
            {
                _cats[CurrentTick] = LeapingCat();
                _canPounce[CurrentTick] = false;
                return;
            }

            CatState cat = _chaser.Cat;
            _cats[CurrentTick] = cat;
            _canPounce[CurrentTick] = CanPounceFrom(cat);
        }

        private bool CanPounceFrom(in CatState cat)
        {
            int contact = CurrentTick + _leapTicks;
            if (HasPounced || CurrentTick < _readyTicks || contact >= _track.LastTick || cat.Mode == CatMode.InBox) return false;
            ref readonly BallState ball = ref _track[contact];
            return _field.CanLeap(cat.X, cat.Y, ball.X, ball.Y);
        }

        private CatState LeapingCat()
        {
            int leapTick = _contactTick - _leapTicks;
            CatState cat = _cats[leapTick];
            GetLanding(cat, _track[_contactTick], out double x, out double y);
            double part = (CurrentTick - leapTick) / (double)_leapTicks;
            cat.X += (x - cat.X) * part;
            cat.Y += (y - cat.Y) * part;
            cat.Mode = CatMode.Leaping;
            return cat;
        }
    }
}
