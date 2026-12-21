namespace CatGames.CatMakja.Sim
{
    /// <summary>세계 안의 고양이 하나. 밖에서는 읽기만 한다.</summary>
    public sealed class CatBody
    {
        internal CatBody(int index)
        {
            Index = index;
        }

        public int Index { get; }
        public int Team { get; internal set; }
        public bool IsRunner { get; internal set; }
        public CatSpec Spec { get; internal set; }
        public float X { get; internal set; }
        public float Y { get; internal set; }
        public float Vx { get; internal set; }
        public float Vy { get; internal set; }
        public CatState State { get; internal set; }

        /// <summary>지금 상태가 끝날 때까지 남은 시간 (시동, 돌진, 회복, 공중, 일어남).</summary>
        public float StateTime => StateTicks * SimTuning.Dt;
        public float Cooldown => CooldownTicks * SimTuning.Dt;
        public float Immune => ImmuneTicks * SimTuning.Dt;
        public float FaceX { get; internal set; }
        public float FaceY { get; internal set; }
        public float LungeX { get; internal set; }
        public float LungeY { get; internal set; }
        public float LungePower { get; internal set; }
        public bool LungeCharged { get; internal set; }
        public bool HitDone { get; internal set; }

        /// <summary>버튼을 누르고 있던 시간 (시동부터). 모으는 동안 뷰가 부풀림에 쓴다.</summary>
        public float HoldTime => HoldTicks * SimTuning.Dt;

        /// <summary>추격 본능이 걸려 있는가 (뷰의 속도선).</summary>
        public bool Chasing { get; internal set; }

        /// <summary>이 경기에 가져온 소품과 이번 턴에 남은 횟수.</summary>
        public ItemKind Item { get; internal set; }
        public int ItemUses { get; internal set; }
        public bool ItemReady => Item != ItemKind.None && ItemUses > 0 && ItemCooldownTicks <= 0;

        /// <summary>상자를 쓰고 있는가, 남은 시간, 정면에서 막은 횟수.</summary>
        public bool Boxed => BoxTicks > 0;
        public float BoxTime => BoxTicks * SimTuning.Dt;
        public int BoxHits { get; internal set; }

        public int ItemUsesFull { get; internal set; }
        internal int BoxTicks { get; set; }
        internal int ItemCooldownTicks { get; set; }
        internal bool ItemConsumed { get; set; }

        /// <summary>사람이 누른 소품 단추를 앞으로 몇 틱 더 기억하나 (ItemTuning.PressBufferSeconds).</summary>
        internal int ItemAskTicks { get; set; }
        internal int StateTicks { get; set; }
        internal int CooldownTicks { get; set; }
        internal int ImmuneTicks { get; set; }
        internal int HoldTicks { get; set; }
        internal bool ShoveConsumed { get; set; }
        internal int LaunchedBy { get; set; }
        internal float PrevX { get; set; }
        internal float PrevY { get; set; }

        /// <summary>땅에 서 있어 몸으로 길을 막는 상태인가.</summary>
        public bool Grounded =>
            State == CatState.Free || State == CatState.Windup || State == CatState.Charge
            || State == CatState.Recover || State == CatState.GetUp
            || State == CatState.Use || State == CatState.Startle || State == CatState.Dizzy;

        /// <summary>날아가거나 구르거나 떨어지거나 일어나는 중인가 (조작 불가).</summary>
        public bool Tumbling => State == CatState.Air || State == CatState.Roll || State == CatState.GetUp || State == CatState.Fall;

        /// <summary>상태 한 벌의 고양이 몫 (M2 §3.1). 몸의 값 (Spec) 은 차림이라 견주기만 한다.</summary>
        internal void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            v.Check(SimState.Print(Spec));
            Team = v.Int(Team);
            IsRunner = v.Bool(IsRunner);
            X = v.Float(X);
            Y = v.Float(Y);
            Vx = v.Float(Vx);
            Vy = v.Float(Vy);
            PrevX = v.Float(PrevX);
            PrevY = v.Float(PrevY);
            State = (CatState)v.Int((int)State);
            StateTicks = v.Int(StateTicks);
            CooldownTicks = v.Int(CooldownTicks);
            ImmuneTicks = v.Int(ImmuneTicks);
            HoldTicks = v.Int(HoldTicks);
            FaceX = v.Float(FaceX);
            FaceY = v.Float(FaceY);
            LungeX = v.Float(LungeX);
            LungeY = v.Float(LungeY);
            LungePower = v.Float(LungePower);
            LungeCharged = v.Bool(LungeCharged);
            HitDone = v.Bool(HitDone);
            Chasing = v.Bool(Chasing);
            ShoveConsumed = v.Bool(ShoveConsumed);
            LaunchedBy = v.Int(LaunchedBy);
            Item = (ItemKind)v.Int((int)Item);
            ItemUses = v.Int(ItemUses);
            ItemUsesFull = v.Int(ItemUsesFull);
            ItemCooldownTicks = v.Int(ItemCooldownTicks);
            ItemConsumed = v.Bool(ItemConsumed);
            ItemAskTicks = v.Int(ItemAskTicks);
            BoxTicks = v.Int(BoxTicks);
            BoxHits = v.Int(BoxHits);
        }
    }
}
