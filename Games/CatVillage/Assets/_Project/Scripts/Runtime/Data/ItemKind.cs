namespace CatGames.CatVillage.Data
{
    /// <summary>아이템의 종류. 번호가 에셋에 저장되므로 순서와 값을 바꾸지 않는다. 밭일(갈기·물·거두기)은 손에 든 것과 무관하고, 씨앗만 심기를 더한다.</summary>
    public enum ItemKind
    {
        /// <summary>아무것도 고르지 않았다.</summary>
        None = 0,

        // 1 과 2 는 괭이와 물뿌리개의 번호였다 (M11 에서 아이템을 없앴다. §9 171). 다른 종류에 다시 쓰지 않는다.

        /// <summary>갈린 빈 흙에 심는다.</summary>
        Seed = 3,

        /// <summary>수확물, 물고기, 채집물. 출하하고 선물할 수 있다. 밭에서는 아무 일도 하지 않는다.</summary>
        Produce = 4,

        /// <summary>낚싯대. 물 칸에 드리운다. 밭에서는 아무 일도 하지 않는다.</summary>
        FishingRod = 5,

        /// <summary>집에 놓는 가구. 밭·낚시·선물의 어느 것도 아니다. 고른 칸의 묶음만 출하된다 (씨앗과 같다).</summary>
        Furniture = 6,
    }
}
