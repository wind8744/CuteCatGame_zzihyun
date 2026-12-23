using System.Collections.Generic;

namespace CatGames.CatGolf.Sim
{
    /// <summary>한 홀의 진행: 어디에 공이 서 있고 몇 타째인가. 물에 빠지면 친 자리로 돌아온다. 입력을 기록한다.</summary>
    public sealed class HoleSession
    {
        private const int UsualStrokes = 32;

        private readonly List<StrokeRecord> _records = new List<StrokeRecord>(UsualStrokes);
        private readonly HoleData _hole;
        private ShotInput _shot;
        private int _pounceTick;
        private PounceInput _pounce;
        private StateHash _hash;

        public HoleSession(Field field, WalkMap map)
        {
            _hole = field.Hole;
            Stroke = new Stroke(field, map);
            Restart();
        }

        /// <summary>지금의 (또는 마지막) 한 타. 뷰는 여기서 공과 고양이를 읽기만 한다.</summary>
        public Stroke Stroke { get; }

        /// <summary>다음 톡을 칠 자리.</summary>
        public double BallX { get; private set; }
        public double BallY { get; private set; }

        /// <summary>톡의 수. 덮치기는 세지 않는다.</summary>
        public int Strokes { get; private set; }
        public bool IsRolling { get; private set; }
        public bool IsHoled { get; private set; }
        public bool CanTap => !IsRolling && !IsHoled;

        /// <summary>끝난 타들의 입력.</summary>
        public IReadOnlyList<StrokeRecord> Records => _records;

        /// <summary>처음부터 지금까지 모든 틱의 지문.</summary>
        public ulong Hash => _hash.Value;

        /// <summary>첫 타로 되돌린다.</summary>
        public void Restart()
        {
            _records.Clear();
            _hash = default;
            BallX = _hole.TeeX;
            BallY = _hole.TeeY;
            Strokes = 0;
            IsRolling = false;
            IsHoled = false;
        }

        /// <summary>톡. 공이 서 있을 때만 된다.</summary>
        public bool Tap(ShotInput shot)
        {
            if (!CanTap) return false;
            _shot = shot;
            _pounceTick = 0;
            _pounce = default;
            Strokes++;
            IsRolling = true;
            Stroke.Begin(BallX, BallY, shot);
            _hash.Add(Stroke.Ball, Stroke.Cat);
            return true;
        }

        /// <summary>한 틱 나아간다. 공이 끝난 틱에 다음 자리와 결과가 정해진다. 구르는 공이 없으면 false 다.</summary>
        public bool Tick()
        {
            if (!IsRolling) return false;
            Stroke.Tick();
            _hash.Add(Stroke.Ball, Stroke.Cat);
            if (Stroke.IsOver) Settle();
            return true;
        }

        /// <summary>지금 덮친다. 미리 누르기는 Stroke 의 PressPounce 로 하고, 놓을 때 ReleasePounce 를 부른다.</summary>
        public bool TryPounce(PounceInput input)
        {
            return IsRolling && Keep(input, Stroke.TryPounce(input));
        }

        /// <summary>누르던 덮치기를 놓는다. 못 덮치는 때였으면 false 이고 기회가 남는다.</summary>
        public bool ReleasePounce(PounceInput input)
        {
            return IsRolling && Keep(input, Stroke.ReleasePounce(input));
        }

        private bool Keep(PounceInput input, bool hasPounced)
        {
            if (!hasPounced) return false;
            _pounceTick = Stroke.CurrentTick;
            _pounce = input;
            return true;
        }

        private void Settle()
        {
            IsRolling = false;
            IsHoled = Stroke.End == BallEnd.Holed;
            _records.Add(new StrokeRecord(_shot, _pounceTick, _pounce));
            if (Stroke.End == BallEnd.Water) return;
            BallX = Stroke.Ball.X;
            BallY = Stroke.Ball.Y;
        }
    }
}
