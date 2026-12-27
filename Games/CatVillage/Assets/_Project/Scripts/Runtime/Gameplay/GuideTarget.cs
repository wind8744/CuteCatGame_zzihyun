namespace CatGames.CatVillage.Gameplay
{
    /// <summary>안내가 가리킬 대상의 종류. 규칙(GuideRules)이 고르고, 어느 지역의 어느 칸인지는 GuideController 가 찾는다.</summary>
    public enum GuideTarget
    {
        /// <summary>가리키지 않는다.</summary>
        None,

        /// <summary>새 게임에 남은 다 자란 작물.</summary>
        LeftoverCrop,

        /// <summary>심을 흙: 갈린 빈 흙, 없으면 맨흙.</summary>
        FreeSoil,

        /// <summary>물 줄 작물.</summary>
        DryCrop,

        /// <summary>출하 상자.</summary>
        ShippingBox,

        /// <summary>침대.</summary>
        Bed,

        /// <summary>씨앗 가게.</summary>
        SeedShop,

        /// <summary>밖에 나와 있는 이웃.</summary>
        Neighbor,

        /// <summary>마을 게시판.</summary>
        Board,

        /// <summary>모으는 아이템의 다 자란 작물.</summary>
        RipeCrop,

        /// <summary>모으는 아이템이 난 채집 자리.</summary>
        ForageSpot,

        /// <summary>모으는 물고기가 사는 물가.</summary>
        FishingWater,

        /// <summary>팔 것이 나는 곳: 채집 자리, 없으면 물가.</summary>
        Goods,

        /// <summary>목장으로 가는 문.</summary>
        Ranch,

        /// <summary>오늘 돌보지 않은 동물.</summary>
        Animal,
    }
}
