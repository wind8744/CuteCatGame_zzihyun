namespace CatGames.CatVillage.Core
{
    /// <summary>도감 창의 탭 버튼이 눌렸다. 그 분류를 보여 달라는 요청이다.</summary>
    public readonly struct AlmanacTabRequested
    {
        public AlmanacTabRequested(int index)
        {
            Index = index;
        }

        /// <summary>0 부터 세는 창의 탭 번호.</summary>
        public int Index { get; }
    }
}
