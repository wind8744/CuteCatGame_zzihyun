namespace CatGames.CatVillage.Data
{
    /// <summary>주민이 선물로 받은 아이템을 얼마나 좋아하는가. 번호가 에셋의 배열 자리로 쓰이므로 순서와 값을 바꾸지 않는다.</summary>
    public enum GiftTaste
    {
        /// <summary>보통.</summary>
        Neutral = 0,

        /// <summary>좋아함.</summary>
        Liked = 1,

        /// <summary>아주 좋아함.</summary>
        Loved = 2,
    }
}
