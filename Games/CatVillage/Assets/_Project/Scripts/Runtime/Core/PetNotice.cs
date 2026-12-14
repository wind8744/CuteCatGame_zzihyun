namespace CatGames.CatVillage.Core
{
    /// <summary>애완동물에게 한 동작이 낸 안내. 동작 한 번에 많아야 하나다.</summary>
    public readonly struct PetNotice
    {
        public PetNotice(PetNoticeKind kind, int value, int max)
        {
            Kind = kind;
            Value = value;
            Max = max;
        }

        public PetNoticeKind Kind { get; }

        /// <summary>종류에 따라 진행이나 하트의 수. 쓰지 않는 종류에서는 0.</summary>
        public int Value { get; }

        /// <summary>Value 의 상한 (필요한 먹이의 수나 하트의 상한). 쓰지 않는 종류에서는 0.</summary>
        public int Max { get; }
    }
}
