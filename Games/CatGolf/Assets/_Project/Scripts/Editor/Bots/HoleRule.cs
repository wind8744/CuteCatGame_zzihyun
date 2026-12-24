namespace CatGames.CatGolf.Bots
{
    /// <summary>홀의 합격 기준 (허브 §17.2 의 줄). 예외 표(HoleExceptions)가 이 이름으로 가리킨다.</summary>
    public enum HoleRule
    {
        /// <summary>봇이 못 끝낸 판이 없고, 공이 서는 모든 곳에 고양이가 간다.</summary>
        CanFinish,

        /// <summary>파가 보이는 봇의 평균에서 나온 것과 같다.</summary>
        Par,

        /// <summary>보이는 봇이 덮치기를 써서 파 + 1 안에 끝내는 판이 넉넉하다.</summary>
        SafeWay,

        /// <summary>한 수(긴 홀은 두 타)가 코스의 띠 안이다.</summary>
        BestStroke,

        /// <summary>길 셋 가운데 하나는 튕김이 두 번 이하다.</summary>
        FewBounces,

        /// <summary>덮치기가 하는 일이 있다.</summary>
        PounceWorks,

        /// <summary>장치마다 하는 일이 있다.</summary>
        GimmickWorks,

        /// <summary>오늘의 홀: 바탕 홀의 첫 톡이 통하지 않는다.</summary>
        NewQuestion,
    }
}
