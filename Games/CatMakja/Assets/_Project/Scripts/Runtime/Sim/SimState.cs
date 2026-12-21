using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 상태 한 벌 (M2 §3.1): ISimState.Visit 의 목록 하나로 쓰기, 읽기, 해시를 한다. 셋 다 할당하지 않는다 (버퍼가 한 번 커진 뒤).
    /// 읽어 들이는 쪽은 같은 설정으로 만들고 같은 자리로 Begin 한 것이어야 한다 (자리의 고양이, 변형 규칙, 배열의 길이는 Check 로 견준다).
    /// 사건 (World.Events) 은 상태가 아니다: 한 걸음의 결과이고 다음 걸음이 비운다.
    /// </summary>
    public static class SimState
    {
        /// <summary>지금 상태를 버퍼에 쓴다.</summary>
        public static void Save(ISimState source, StateBuffer into)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var writer = new StateWriter(into);
            source.Visit(ref writer);
            writer.Finish();
        }

        /// <summary>버퍼의 상태로 되돌린다. 목록이나 차림이 다르면 멈춘다.</summary>
        public static void Load(ISimState target, StateBuffer from)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            var reader = new StateReader(from);
            target.Visit(ref reader);
            reader.Finish();
        }

        /// <summary>source 의 상태를 target 에 옮긴다 (확정 세계 → 예측 세계). scratch 는 둘 사이의 바이트다.</summary>
        public static void Copy(ISimState source, ISimState target, StateBuffer scratch)
        {
            Save(source, scratch);
            Load(target, scratch);
        }

        /// <summary>모든 상태를 한 수로 접는다 (온라인의 어긋남 감시, 골든 트레이스).</summary>
        public static uint Hash(ISimState source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var hasher = new StateHasher();
            source.Visit(ref hasher);
            return hasher.Finish();
        }

        /// <summary>입력 하나 (두뇌가 마지막으로 낸 것).</summary>
        internal static SimInput Visit<TV>(ref TV v, SimInput input) where TV : struct, IStateVisitor
        {
            input.MoveX = v.Float(input.MoveX);
            input.MoveY = v.Float(input.MoveY);
            input.Shove = v.Bool(input.Shove);
            input.Item = v.Bool(input.Item);
            input.ItemPress = v.Bool(input.ItemPress);
            input.AimAssist = v.Bool(input.AimAssist);
            return input;
        }

        /// <summary>틈 하나 (무너진 상자 더미가 틈이 되는 차례가 상태다).</summary>
        internal static GapData Visit<TV>(ref TV v, GapData gap) where TV : struct, IStateVisitor
        {
            float center = v.Float(gap.Center);
            float width = v.Float(gap.Width);
            return new GapData(center, width);
        }

        /// <summary>턴 기록 하나 (후반이 넘어야 할 전반 기록).</summary>
        internal static TurnRecord Visit<TV>(ref TV v, TurnRecord record) where TV : struct, IStateVisitor
        {
            bool finished = v.Bool(record.Finished);
            int ticks = v.Int(record.Ticks);
            float progress = v.Float(record.Progress);
            return new TurnRecord(finished, ticks, progress);
        }

        /// <summary>자리의 고양이를 가르는 수 (차림 견주기). 이름이 아니라 몸의 값이다.</summary>
        internal static uint Print(CatSpec spec)
        {
            if (spec == null) return 0u;
            return Mix(Mix(1u, Bits(spec.Weight)), Bits(spec.SpeedScale));
        }

        /// <summary>변형 규칙을 가르는 수 (차림 견주기). 없으면 0.</summary>
        internal static uint Print(MutatorData m)
        {
            if (m == null) return 0u;
            uint h = Mix(1u, Bits(m.LaunchScale));
            h = Mix(h, (uint)m.CucumbersPerSection);
            h = Mix(h, Bits(m.CucumberAside));
            h = Mix(h, Bits(m.ItemRefillSeconds));
            h = Mix(h, Bits(m.YarnEverySeconds));
            h = Mix(h, Bits(m.YarnRadius));
            h = Mix(h, Bits(m.YarnSpeed));
            h = Mix(h, Bits(m.YarnPower));
            return Mix(h, Bits(m.YarnLane));
        }

        private static uint Bits(float value)
        {
            return (uint)BitConverter.SingleToInt32Bits(value);
        }

        private static uint Mix(uint h, uint value)
        {
            return (h ^ value) * 16777619u;
        }
    }
}
