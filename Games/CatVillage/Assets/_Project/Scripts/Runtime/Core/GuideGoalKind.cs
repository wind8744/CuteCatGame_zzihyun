namespace CatGames.CatVillage.Core
{
    /// <summary>안내의 목표 판에 뜨는 것의 종류 (M10f §3.3). 번호가 SO_GuideSettings_Main 에 저장되므로 순서와 값을 바꾸지 않는다 (저장 파일에는 번호가 아니라 줄의 문자열 id 가 남는다).</summary>
    public enum GuideGoalKind
    {
        /// <summary>보일 목표가 없다. 목표 판을 숨긴다.</summary>
        None = 0,

        /// <summary>새 게임에 남은 다 자란 작물을 거둔다.</summary>
        Harvest = 1,

        /// <summary>씨앗을 심는다.</summary>
        Plant = 2,

        /// <summary>심은 칸에 물을 준다.</summary>
        Water = 3,

        /// <summary>출하 상자에 넣는다.</summary>
        Ship = 4,

        /// <summary>침대에서 잔다.</summary>
        Sleep = 5,

        /// <summary>다음 날에도 물을 준다.</summary>
        WaterAgain = 6,

        /// <summary>씨앗을 산다.</summary>
        BuySeeds = 7,

        /// <summary>이웃에게 인사한다.</summary>
        Greet = 8,

        /// <summary>마을 게시판을 본다.</summary>
        SeeBoard = 9,

        /// <summary>게시판에 낸다.</summary>
        Deliver = 10,

        // 11 과 12 는 합계만 말하던 두 목표 (모자란 아이템, 모자란 재화)의 번호였다. 다시 쓰지 않는다.

        /// <summary>목장에 가 본다.</summary>
        VisitRanch = 13,

        /// <summary>동물을 돌본다.</summary>
        TendAnimal = 14,

        /// <summary>표의 줄이 아니다: 다음 일이 가방의 빈 자리를 기다린다.</summary>
        MakeRoom = 15,

        /// <summary>표의 줄이 아니다: 재화도 씨앗도 자라는 작물도 없다. 팔 것을 모은다.</summary>
        FindGoods = 16,

        /// <summary>표의 줄이 아니다: 표가 다 끝난 뒤 한 번 보이는 인사.</summary>
        Farewell = 17,

        /// <summary>날마다의 일: 다 자란 작물을 거둔다.</summary>
        PickCrops = 18,

        /// <summary>날마다의 일: 거둔 것을 출하 상자에 넣는다.</summary>
        SellGoods = 19,

        /// <summary>날마다의 일: 가방의 씨앗을 심는다.</summary>
        PlantSeeds = 20,

        /// <summary>날마다의 일: 마른 작물에 물을 준다.</summary>
        WaterCrops = 21,

        /// <summary>날마다의 일: 의뢰의 채집물을 줍는다.</summary>
        Forage = 22,

        /// <summary>날마다의 일: 의뢰의 물고기를 낚는다.</summary>
        Fish = 23,

        /// <summary>날마다의 일: 심을 만큼 씨앗을 산다.</summary>
        BuyMore = 24,

        /// <summary>날마다의 일: 오늘 할 일이 끝났다. 잔다.</summary>
        Rest = 25,

        /// <summary>이웃에게 선물한다. 처음 며칠에 한 번이다.</summary>
        Gift = 26,

        /// <summary>집에 가구를 놓는다. 선물이 온 아침부터 이틀에 한 번이다 (M10h).</summary>
        Furnish = 27,
    }
}
