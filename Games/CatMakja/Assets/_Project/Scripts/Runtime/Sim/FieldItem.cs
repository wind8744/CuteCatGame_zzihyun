namespace CatGames.CatMakja.Sim
{
    /// <summary>골목에 놓였거나 구르는 소품 하나 (털실, 발판, 오이). 밖에서는 읽기만 한다. 상자와 청소기는 고양이의 몸에 붙는다.</summary>
    public sealed class FieldItem
    {
        internal FieldItem(int slot)
        {
            Slot = slot;
        }

        public int Slot { get; }

        /// <summary>이 자리에 새 소품이 들어올 때마다 바뀌는 번호. 같은 자리의 앞 소품과 가른다.</summary>
        public int Serial { get; internal set; }
        public bool Active { get; internal set; }
        public ItemKind Kind { get; internal set; }

        /// <summary>놓거나 던진 고양이. 되돌려 보낸 털실은 되돌린 고양이의 것이다.</summary>
        public int Owner { get; internal set; }
        public float X { get; internal set; }
        public float Y { get; internal set; }

        /// <summary>털실과 오이가 구르는 쪽, 발판의 화살이 가리키는 쪽 (길이 1).</summary>
        public float DirX { get; internal set; }
        public float DirY { get; internal set; }

        /// <summary>털실이 벽에 튕긴 횟수.</summary>
        public int Bounces { get; internal set; }

        /// <summary>발판이 더 쓰일 수 있는 횟수.</summary>
        public int UsesLeft { get; internal set; }

        /// <summary>닿으면 듣는 상태인가 (오이는 굴러가서 선 뒤부터, 발판은 튀어 오른 뒤 다시 눌릴 때까지 쉰다).</summary>
        public bool Armed { get; internal set; }

        /// <summary>털실이 주인도 맞히는가 (한 번 튕긴 뒤부터).</summary>
        public bool Loose { get; internal set; }

        /// <summary>털실을 누군가 쳐서 되돌려 보냈는가. 규칙은 보지 않고 사건에 적힌다.</summary>
        public bool IsReturned { get; internal set; }

        /// <summary>놓거나 던진 뒤의 시간. 되돌려 보낸 털실은 다시 0 부터다.</summary>
        public float Age => AgeTicks * SimTuning.Dt;
        public float LifeLeft => LifeTicks * SimTuning.Dt;

        internal int AgeTicks { get; set; }
        internal int LifeTicks { get; set; }
        internal int ArmTicks { get; set; }

        /// <summary>상태 한 벌의 소품 자리 몫 (M2 §3.1). 빈 자리도 지난다 (Serial 이 자리마다 이어진다).</summary>
        internal void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            Serial = v.Int(Serial);
            Active = v.Bool(Active);
            Kind = (ItemKind)v.Int((int)Kind);
            Owner = v.Int(Owner);
            X = v.Float(X);
            Y = v.Float(Y);
            DirX = v.Float(DirX);
            DirY = v.Float(DirY);
            Bounces = v.Int(Bounces);
            UsesLeft = v.Int(UsesLeft);
            Armed = v.Bool(Armed);
            Loose = v.Bool(Loose);
            IsReturned = v.Bool(IsReturned);
            AgeTicks = v.Int(AgeTicks);
            LifeTicks = v.Int(LifeTicks);
            ArmTicks = v.Int(ArmTicks);
        }
    }
}
