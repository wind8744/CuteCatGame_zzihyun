namespace CatGames.Cats
{
    /// <summary>뒷모습 달리기의 걸음: 어느 발을 구르는 그림인가. None 이면 뒷모습이 아니다.</summary>
    public enum CatRunBackStep
    {
        /// <summary>뒷모습을 쓰지 않는다 (표준 자세 그림).</summary>
        None = 0,

        /// <summary>왼발 (꼬리가 왼쪽으로 돈다).</summary>
        Left = 1,

        /// <summary>오른발 (꼬리가 오른쪽으로 돈다).</summary>
        Right = 2,
    }
}
