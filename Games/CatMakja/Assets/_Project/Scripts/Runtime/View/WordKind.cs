namespace CatGames.CatMakja.View
{
    /// <summary>글자 딱지의 낱말. 번호가 프리팹의 라벨 순서다.</summary>
    public enum WordKind
    {
        /// <summary>밀치기가 맞았다.</summary>
        Hit,

        /// <summary>모아 치기가 맞았다.</summary>
        Charge,

        /// <summary>헛쳤다.</summary>
        Whiff,

        /// <summary>둘이 함께 돌진해 부딪쳤다.</summary>
        Clash,

        /// <summary>근성이 켜졌다.</summary>
        Grit,

        /// <summary>근성이 튕겨 냈다.</summary>
        Bounce,

        /// <summary>오이에 놀랐다.</summary>
        Scare,

        /// <summary>발판이 튀었다.</summary>
        Spring,

        /// <summary>청소기로 벽에 박았다.</summary>
        Dizzy,
    }
}
