namespace CatGames.Cats
{
    /// <summary>
    /// 그림 속 고양이가 보는 옆쪽 (머리 쪽, 꼬리의 반대쪽). 앞을 보고 앉은 그림도 꼬리가 한쪽으로 나와 있으면 그 반대쪽을 보는 것으로 읽힌다.
    /// 자세 그림마다 다르므로 CatPoseSet 이 자세마다 들고, CatAnimator 가 바라볼 쪽과 견주어 그림을 뒤집는다 (SpriteRenderer.flipX).
    /// </summary>
    public enum CatFacing
    {
        /// <summary>오른쪽을 본다 (꼬리가 왼쪽). 기본값이다.</summary>
        Right,

        /// <summary>왼쪽을 본다 (꼬리가 오른쪽).</summary>
        Left,
    }
}
