using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>탭한 칸에 대해 주인들에게 물은 답. TapRouter 가 이것만 보고 탭의 갈래를 정한다.</summary>
    [Flags]
    public enum TapFacts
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

        /// <summary>그 칸의 상호작용 대상이 창을 여는 대상이다 (Interactable.OpensOnTap). Interactable 과 함께 선다.</summary>
        OpensOnTap = 1 << 9,

        /// <summary>밭 끌기의 예약이 남아 있다 (손가락이 아직 칸을 더하는 중이거나 고양이가 하러 갈 칸이 있다).</summary>
        FarmQueued = 1 << 10,
    }
}
