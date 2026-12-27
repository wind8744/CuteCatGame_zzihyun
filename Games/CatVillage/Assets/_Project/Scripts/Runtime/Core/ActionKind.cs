namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 동작 버튼 한 번이 할 일의 종류 (M10d). 대상 고르기(ActionPicker)가 정하고, 대상 표시·버튼 그림·실행이 같은 값을 쓴다.
    /// 버튼 그림은 HUD 가 이 값으로 고른다 (종류마다 그림 하나, 몇 종류는 같은 그림을 나눈다). 값의 순서는 그림 표의 칸 번호다.
    /// </summary>
    public enum ActionKind
    {
        /// <summary>할 일이 없다. 버튼은 흐린 발바닥이다.</summary>
        None = 0,

        /// <summary>주민에게 말을 건다 (선물은 대사 창의 주기 버튼).</summary>
        Talk = 1,

        /// <summary>시설을 연다 (가게, 게시판, 책장, 화덕, 작업대, 축제 부스, 가구 좌판, 일거리 판).</summary>
        Open = 2,

        /// <summary>침대에서 잔다.</summary>
        Sleep = 3,

        /// <summary>출하 상자를 쓴다.</summary>
        Ship = 4,

        /// <summary>목장의 동물을 돌본다.</summary>
        Animal = 5,

        /// <summary>동물이 낸 산출물을 줍는다.</summary>
        Collect = 6,

        /// <summary>흙을 간다.</summary>
        Till = 7,

        /// <summary>씨앗을 심는다.</summary>
        Plant = 8,

        /// <summary>물을 준다.</summary>
        Water = 9,

        /// <summary>다 자란 작물을 거둔다.</summary>
        Harvest = 10,

        /// <summary>낚싯대를 드리운다.</summary>
        Cast = 11,

        /// <summary>드리운 줄을 당긴다 (아직 입질이 없다: 조용히 거둔다).</summary>
        Reel = 12,

        /// <summary>입질 중인 줄을 당긴다 (물고기가 걸린다).</summary>
        ReelBite = 13,

        /// <summary>채집물을 줍는다.</summary>
        Forage = 14,

        /// <summary>고른 요리를 먹는다 (자기 자신).</summary>
        Eat = 15,

        /// <summary>애완동물에게 먹이를 주거나 쓰다듬는다.</summary>
        Pet = 16,

        /// <summary>고른 가구를 놓는다.</summary>
        Place = 17,

        /// <summary>놓인 가구를 거둔다.</summary>
        Take = 18,

        /// <summary>공방의 설비에 재료 하나를 넣는다 (M11b). 가방의 것을 확인 없이 쓰므로 설비를 마주 볼 때만이다.</summary>
        Load = 19,

        /// <summary>
        /// 곁(가로·세로 이웃 칸)의 공방 설비 쪽으로 돌아선다 (M11b S18). 아무것도 쓰지 않는다. 돌아서면 그 설비가 앞 칸이 되어 다음 누름이 넣기다.
        /// 다른 할 일이 없을 때만 뜨고, 그림은 넣기의 것을 옅게 쓴다.
        /// </summary>
        Turn = 20,

        /// <summary>
        /// 갈린 빈 흙 앞에서 심을 씨앗을 고른다 (M10f S1). 아무것도 쓰지 않는다. 심을 수 있는 씨앗이 한 종류면 바로 들고, 둘 이상이면 가방 판이 펼쳐진다.
        /// 다른 할 일이 없을 때만 뜨고, 그림은 그 씨앗의 것이다. 첫 농사가 멈추는 자리라 옅게 그리지 않는다 (꺼진 버튼으로 읽힌다).
        /// </summary>
        PickSeed = 21,

        /// <summary>
        /// 낚싯대가 가방에 있는데 다른 것을 들고 (또는 빈손으로) 물을 보고 섰다: 낚싯대를 든다 (M10f). 아무것도 쓰지 않고, 들면 같은 자리의 다음 누름이 드리우기다.
        /// 멈춰 서 있고 다른 할 일이 없을 때만 옅게 뜬다 (물가를 지나가는 사람에게 말을 걸지 않는다). 그림은 낚싯대다.
        /// </summary>
        HoldRod = 22,
    }
}
