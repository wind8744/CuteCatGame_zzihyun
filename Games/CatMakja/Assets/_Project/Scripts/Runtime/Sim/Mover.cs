namespace CatGames.CatMakja.Sim
{
    /// <summary>지나다니는 장치 하나 (장화, 순찰 청소기, 거대 털실). 밖에서는 읽기만 한다.</summary>
    public sealed class Mover
    {
        internal Mover(int index, MoverKind kind)
        {
            Index = index;
            Kind = kind;
        }

        public int Index { get; }
        public MoverKind Kind { get; }
        public HazardPhase Phase { get; internal set; }
        public float X { get; internal set; }
        public float Y { get; internal set; }

        /// <summary>가는 쪽 (길이 1). 멈춰 서 있으면 다음에 갈 쪽이다.</summary>
        public float DirX { get; internal set; }
        public float DirY { get; internal set; }

        /// <summary>지금 속도 (u/s). 예고하는 동안과 돌아서는 동안은 0 이다.</summary>
        public float Speed { get; internal set; }
        public float Radius { get; internal set; }

        /// <summary>움직이기 시작할 때까지 남은 시간 (예고).</summary>
        public float WarnLeft { get; internal set; }

        /// <summary>나타날 때마다, 순찰이면 돌아설 때마다 하나씩 는다. 두뇌가 한 번씩만 놓치게 한다.</summary>
        public int Serial { get; internal set; }

        internal float Power { get; set; }
        internal int PauseTicks { get; set; }

        /// <summary>순찰이 지금 향하는 길점.</summary>
        internal int Goal { get; set; }
        internal int Step { get; set; }

        /// <summary>상태 한 벌의 장치 몫 (M2 §3.1). 종류와 번호는 생성자가 정한다.</summary>
        internal void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            Phase = (HazardPhase)v.Int((int)Phase);
            X = v.Float(X);
            Y = v.Float(Y);
            DirX = v.Float(DirX);
            DirY = v.Float(DirY);
            Speed = v.Float(Speed);
            Radius = v.Float(Radius);
            WarnLeft = v.Float(WarnLeft);
            Serial = v.Int(Serial);
            Power = v.Float(Power);
            PauseTicks = v.Int(PauseTicks);
            Goal = v.Int(Goal);
            Step = v.Int(Step);
        }
    }
}
