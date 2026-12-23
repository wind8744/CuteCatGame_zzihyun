namespace CatGames.CatVillage.Core
{
    /// <summary>애완동물에게 한 동작이 낸 안내. 동작 한 번에 많아야 하나다.</summary>
    public readonly struct PetNotice
    {
        /// <summary>누구의 안내인지 싣지 않는다 (PetId 가 빈 글자). 안내의 글자만 보는 쪽이 쓴다.</summary>
        public PetNotice(PetNoticeKind kind, int value, int max)
            : this(kind, value, max, string.Empty)
        {
        }

        /// <summary>그 애완동물의 종 id 를 싣는다 (M10e S3: 목소리가 종을 고른다). null 은 빈 글자다.</summary>
        public PetNotice(PetNoticeKind kind, int value, int max, string petId)
        {
            Kind = kind;
            Value = value;
            Max = max;
            PetId = petId ?? string.Empty;
        }

        public PetNoticeKind Kind { get; }

        /// <summary>종류에 따라 진행이나 하트의 수. 쓰지 않는 종류에서는 0.</summary>
        public int Value { get; }

        /// <summary>Value 의 상한 (필요한 먹이의 수나 하트의 상한). 쓰지 않는 종류에서는 0.</summary>
        public int Max { get; }

        /// <summary>안내를 낸 애완동물의 종 id. 싣지 않은 안내는 빈 글자다.</summary>
        public string PetId { get; }
    }
}
