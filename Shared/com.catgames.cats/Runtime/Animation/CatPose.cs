namespace CatGames.Cats
{
    /// <summary>고양이마다 그리는 자세 그림. 상태 열 10개는 이 다섯 장 위에 트윈을 얹어 그린다 (CatMotion).</summary>
    public enum CatPose
    {
        /// <summary>앞을 보고 앉음. 그림이 보는 옆쪽(꼬리의 반대)은 CatPoseSet.GetFacing 이 고양이마다 알려 준다.</summary>
        Stand,

        /// <summary>옆모습으로 걷기. 그림이 보는 쪽은 CatPoseSet.GetFacing 이고, 반대쪽은 CatAnimator 가 뒤집어 그린다.</summary>
        Walk,

        /// <summary>뛰어오름.</summary>
        Happy,

        /// <summary>시무룩함.</summary>
        Sad,

        /// <summary>몸을 말고 잠.</summary>
        Sleep,
    }
}
