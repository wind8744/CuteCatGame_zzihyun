namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 같은 종류 (ActionKind) 의 일 안에서 버튼 그림을 더 가르는 것 (M11b S18). 애완동물의 하트가 무엇을 하는지: 먹이를 주는가, 집에 두는가, 데려가는가,
    /// 아니면 먹이가 없거나 (배고픔, 삐침) 안 먹는 것을 들었는가. 씨앗 고르기와 출하 상자가 가방을 펼치는가, 상자가 고른 것을 파는가 (M10f S1).
    /// </summary>
    public enum ActionDetail
    {
        /// <summary>더 가를 것이 없다 (그 종류의 그림 그대로).</summary>
        None = 0,

        /// <summary>고른 수확물을 먹인다 (하나가 준다). 버튼에 그 아이템의 그림이 붙는다.</summary>
        Feed = 1,

        /// <summary>함께 다니는 것을 집에 둔다.</summary>
        KeepHome = 2,

        /// <summary>집의 친구를 데리고 나간다.</summary>
        TakeAlong = 3,

        /// <summary>배고프거나 삐쳤다: 먹이를 들고 와야 한다 (M11c S22b). 버튼에 빈 밥그릇이 붙는다.</summary>
        WantsFood = 4,

        /// <summary>든 것을 이 종이 먹지 않는다. 버튼의 하트가 옅다.</summary>
        NotFood = 5,

        /// <summary>누르면 바로 하지 않고 가방 판이 펼쳐진다 (심을 수 있는 씨앗이 둘 이상이거나, 가득 찬 가방에서 상자에 팔 것을 고른다. M10f S1). 버튼에 가방이 붙는다.</summary>
        OpensBag = 6,

        /// <summary>한 번 더 누르면 고른 씨앗이나 가구를 출하 상자에 판다 (M10f S1 나). 버튼에 그 아이템의 그림이 붙는다. 묻기 전과 물음이 풀린 뒤에는 붙지 않는다.</summary>
        Sell = 7,
    }
}
