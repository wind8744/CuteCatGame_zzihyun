using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>동작 버튼의 후보 칸 하나에 대해 주인들에게 물은 답 (PlayerController.FactsAt). ActionPicker 가 이것만 보고 할 일을 고른다.</summary>
    [Flags]
    public enum ActionFacts
    {
        None = 0,

        /// <summary>줄을 드리운 중이다.</summary>
        Fishing = 1 << 0,

        /// <summary>지금 고른 것으로 그 칸에 할 밭일이 있다.</summary>
        Farm = 1 << 1,

        /// <summary>낚싯대를 골랐고 그 칸이 물이다.</summary>
        Cast = 1 << 2,

        /// <summary>그 칸에 주울 것이 났다.</summary>
        Forage = 1 << 3,

        /// <summary>그 칸이 고양이가 선 칸이다.</summary>
        OwnCell = 1 << 4,

        /// <summary>요리를 골랐다.</summary>
        HoldsDish = 1 << 5,

        /// <summary>그 칸에 상호작용 대상(주민, 가게, 침대)이 있다.</summary>
        Interactable = 1 << 6,

        /// <summary>집의 꾸미기를 그 칸에 할 수 있다.</summary>
        Decor = 1 << 7,

        /// <summary>그 칸의 애완동물에게 할 일이 있다.</summary>
        Pet = 1 << 8,

        /// <summary>그 칸의 애완동물이 함께 다니는 것이다 (늘 고양이 곁에 있어 이웃 물러서기로는 고르지 않고, 멈춰 서서 다른 일이 없을 때만 맨 마지막으로 고른다).</summary>
        Companion = 1 << 9,

        /// <summary>그 칸의 대상이 공방의 설비다 (곁에 있는 동안은 멈춰 서 있어도 동반을 대상으로 올리지 않는다, S18).</summary>
        Station = 1 << 10,

        /// <summary>그 칸의 대상에 오늘 할 일이 남지 않았다 (Interactable.IsSettled: 오늘 손길을 받은 목장 동물). 다른 할 일이 먼저다.</summary>
        Settled = 1 << 11,

        /// <summary>그 칸이 갈린 빈 흙이고, 든 것으로는 심을 수 없지만 지금 계절에 자라는 씨앗이 가방에 있다 (씨앗 고르기, M10f S1). 앞 칸과 발밑에만 묻는다.</summary>
        SeedSpot = 1 << 12,

        /// <summary>그 칸이 물이고, 낚싯대를 들지 않았지만 가방에 있다 (낚싯대 들기, M10f). 앞 칸과 앞의 앞에만 묻는다.</summary>
        RodSpot = 1 << 13,
    }
}
