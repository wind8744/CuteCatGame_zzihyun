namespace CatGames.CatVillage.Data
{
    /// <summary>첫 만남의 한 줄이 언제 뜨는가 (M10f §3.4). 번호는 SO_GuideSettings 에 남는다. 저장에는 번호가 아니라 GuideLine.Id 가 남는다.</summary>
    public enum GuideLineKind
    {
        None = 0,

        /// <summary>같은 밭일을 한 칸씩 따로 여러 번 눌렀다.</summary>
        Repeat = 1,

        /// <summary>목표가 다른 지역을 가리킨다.</summary>
        Map = 2,

        /// <summary>둘째 날부터, 자라는 작물에 물을 다 줬다.</summary>
        Offline = 3,

        /// <summary>대사 창이 닫혔다.</summary>
        Neighbor = 4,

        /// <summary>이웃의 줄을 본 뒤, 선물할 것이 가방에 있는데 들지 않고 말했다.</summary>
        Gift = 5,

        /// <summary>마을 게시판이 닫혔다.</summary>
        Board = 6,

        /// <summary>들에 난 것을 주웠다.</summary>
        Forage = 7,

        /// <summary>낚싯줄이 물에 있고 아직 입질이 없다.</summary>
        Fishing = 8,

        /// <summary>야생 애완동물이 동작 버튼의 대상이다.</summary>
        Pet = 9,

        /// <summary>책장이 닫혔다.</summary>
        Almanac = 10,

        /// <summary>부엌이 닫혔다.</summary>
        Kitchen = 11,

        /// <summary>가구를 샀다.</summary>
        Furniture = 12,

        /// <summary>작업대가 닫혔다.</summary>
        Craft = 13,

        /// <summary>목장의 동물을 돌봤다.</summary>
        Ranch = 14,

        /// <summary>일을 맡길 수 있게 된 이웃이 있다.</summary>
        Worker = 15,

        /// <summary>내일이 축제다.</summary>
        Festival = 16,

        /// <summary>비 오는 날이다.</summary>
        Rain = 17,

        /// <summary>심으려는 씨앗이 철이 가기 전에 못 자란다.</summary>
        SeasonEnd = 18,

        /// <summary>침대에서 자라는 첫 목표가 떠 있다. 첫날의 흐름 가운데 하는 말은 이것 하나다.</summary>
        Sleep = 19,

        /// <summary>집에 가구를 놓았다 (M10h).</summary>
        Rearrange = 20,
    }
}
