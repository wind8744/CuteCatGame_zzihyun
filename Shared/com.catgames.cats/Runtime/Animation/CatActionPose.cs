namespace CatGames.Cats
{
    /// <summary>몸싸움 자세 그림 (CatActionSet): 옆으로 달리는 두 장, 옆과 위로 밀치기, 눈물 고인 시무룩. None 이면 표준 자세 그림이다.</summary>
    public enum CatActionPose
    {
        /// <summary>몸싸움 자세를 쓰지 않는다 (표준 자세 그림).</summary>
        None = 0,

        /// <summary>옆으로 달리기: 네 발을 뻗고 떠 있는 장면.</summary>
        RunSideA = 1,

        /// <summary>옆으로 달리기: 네 발을 모아 땅을 딛는 장면.</summary>
        RunSideB = 2,

        /// <summary>옆으로 밀치기: 앞발을 내밀고 뛰어든다.</summary>
        ShoveSide = 3,

        /// <summary>위로 밀치기 (뒷모습): 한 발을 치켜든다. 뒷모습이라 뒤집지 않는다.</summary>
        ShoveBack = 4,

        /// <summary>눈물 고인 시무룩: 귀를 접고 앉아 있다.</summary>
        Tearful = 5,
    }
}
