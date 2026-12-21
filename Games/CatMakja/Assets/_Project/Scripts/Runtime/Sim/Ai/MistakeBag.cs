namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>성격마다 가중치가 다른 실수 주머니. 같은 실수가 세 번 이어지지 않는다 (허브 §10.3).</summary>
    public sealed class MistakeBag
    {
        private const int KindCount = 7;
        private const int MaxRepeat = 2;

        private readonly float[] _weights = new float[KindCount];
        private MistakeKind _last;
        private int _repeats;

        public MistakeBag(AiPersona persona)
        {
            _weights[(int)MistakeKind.Late] = persona.LateWeight;
            _weights[(int)MistakeKind.Whiff] = persona.WhiffWeight;
            _weights[(int)MistakeKind.Fooled] = persona.FooledWeight;
            _weights[(int)MistakeKind.OwnItem] = persona.OwnItemWeight;
            _weights[(int)MistakeKind.OwnGoal] = persona.OwnGoalWeight;
            _weights[(int)MistakeKind.Habit] = persona.HabitWeight;
        }

        public void Reset()
        {
            _last = MistakeKind.None;
            _repeats = 0;
        }

        /// <summary>상태 한 벌의 실수 주머니 몫. 무게는 성격이 정한다.</summary>
        internal void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            _last = (MistakeKind)v.Int((int)_last);
            _repeats = v.Int(_repeats);
        }

        /// <summary>roll (0..1) 로 하나를 뽑는다. 지금 할 수 없는 실수(놓은 소품이 없다, 달리는 쪽이다)는 빼고 뽑는다.</summary>
        public MistakeKind Draw(float roll, bool hasOwnItem, bool canOwnGoal)
        {
            float total = 0f;
            for (int i = 1; i < KindCount; i++) total += Weight((MistakeKind)i, hasOwnItem, canOwnGoal);

            // 남은 것이 없으면 (한 가지만 하는 성격) 쉬어 간다
            MistakeKind pick = MistakeKind.None;
            float left = roll * total;
            for (int i = 1; i < KindCount && total > 0f; i++)
            {
                float w = Weight((MistakeKind)i, hasOwnItem, canOwnGoal);
                if (w <= 0f) continue;
                pick = (MistakeKind)i;
                left -= w;
                if (left < 0f) break;
            }

            _repeats = pick == _last ? _repeats + 1 : 1;
            _last = pick;
            return pick;
        }

        private float Weight(MistakeKind kind, bool hasOwnItem, bool canOwnGoal)
        {
            if (kind == _last && _repeats >= MaxRepeat) return 0f;
            if (kind == MistakeKind.OwnItem && !hasOwnItem) return 0f;
            if (kind == MistakeKind.OwnGoal && !canOwnGoal) return 0f;
            return _weights[(int)kind];
        }
    }
}
