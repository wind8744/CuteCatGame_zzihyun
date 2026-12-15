namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 그 줄이 한 단계 넓어졌다. 주인의 단계는 이미 올랐고, 그림을 맡은 쪽과 알림이 이 메시지 안에서 따라 바뀐다.
    /// 값을 치르고 넓힌 때에는 재화가 줄어든 뒤, 저장 전에 온다.
    /// </summary>
    public readonly struct ExpansionLevelRaised
    {
        public ExpansionLevelRaised(ExpansionKind kind, int level)
        {
            Kind = kind;
            Level = level;
        }

        /// <summary>넓어진 줄.</summary>
        public ExpansionKind Kind { get; }

        /// <summary>넓어진 뒤의 단계 (1 부터).</summary>
        public int Level { get; }
    }
}
