namespace CatGames.CatVillage.Core
{
    /// <summary>그 줄의 넓히기 확인 창을 열어 달라고 요청한다. 그 자리의 표지판이 낸다.</summary>
    public readonly struct ExpansionRequested
    {
        public ExpansionRequested(ExpansionKind kind)
        {
            Kind = kind;
        }

        /// <summary>넓히려는 줄.</summary>
        public ExpansionKind Kind { get; }
    }
}
