namespace CatGames.Cats
{
    /// <summary>고양이마다 그리는 자세 그림. 상태 열 10개는 이 다섯 장 위에 트윈을 얹어 그린다 (CatMotion).</summary>
    public enum CatPose
    {
        /// <summary>앞을 보고 앉음.</summary>
        Stand,

        /// <summary>옆모습으로 걷기. 오른쪽을 본다 (왼쪽은 SpriteRenderer.flipX).</summary>
        Walk,

        /// <summary>뛰어오름.</summary>
        Happy,

        /// <summary>시무룩함.</summary>
        Sad,

        /// <summary>몸을 말고 잠.</summary>
        Sleep,
    }
}
