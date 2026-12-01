namespace CatGames.CatVillage.Core
{
    /// <summary>가구 창의 줄 하나에서 버튼이 눌렸다. 그 줄의 것을 사거나 만들어 달라는 요청이다.</summary>
    public readonly struct FurnitureOrderRequested
    {
        public FurnitureOrderRequested(int row)
        {
            Row = row;
        }

        /// <summary>0 부터 세는 창의 줄 번호.</summary>
        public int Row { get; }
    }
}
