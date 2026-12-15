namespace CatGames.CatVillage.Gameplay
{
    /// <summary>동작 버튼의 후보 칸이 고양이에게서 어디인가 (M10d). 대상 고르기는 이 순서로 본다: 앞, 앞의 앞(낚시), 발밑, 이웃, 고양이 자신(먹기), 곁의 동반(멈춰 섰을 때만).</summary>
    public enum ActionSlot
    {
        /// <summary>바라보는 앞 칸. 무엇이든 고른다.</summary>
        Front = 0,

        /// <summary>앞 칸 너머 한 칸 (바라보는 쪽 두 칸째). 낚싯대를 드리울 물만 고른다.</summary>
        Ahead = 1,

        /// <summary>선 칸 (발밑). 주민·애완동물·채집물·밭일만 고른다 (가구는 앞 칸만).</summary>
        Own = 2,

        /// <summary>나머지 이웃 칸 (일곱). 주민·시설·애완동물·채집물만 고른다 (밭일과 가구는 옆 줄에 손이 가지 않게 고르지 않는다).</summary>
        Neighbor = 3,

        /// <summary>칸이 아닌 고양이 자신 (줄 당기기, 먹기).</summary>
        Self = 4,

        /// <summary>멈춰 선 고양이의 이웃 칸에 있는 함께 다니는 애완동물 (M11b S15 "멈추면 대상"). 그 애완동물만 고른다. 다른 제안이 하나도 없을 때의 맨 마지막이다.</summary>
        Companion = 5,
    }
}
