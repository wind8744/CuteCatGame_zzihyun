namespace CatGames.CatVillage.Gameplay
{
    /// <summary>탭 한 번이 하는 일의 갈래. TapRouter 가 정하고 PlayerController 가 한다.</summary>
    public enum TapIntent
    {
        /// <summary>평소의 이동 (대상이 있으면 걸어가서 실행).</summary>
        Move,

        /// <summary>낚시 중의 당기기.</summary>
        Pull,
        Farm,
        Cast,
        Forage,

        /// <summary>제자리에서 고른 요리를 먹는다.</summary>
        Eat,
        Decor,
        Pet,

        /// <summary>창을 여는 대상: 그 프레임에 창을 열고, 고양이는 창 뒤에서 옆 칸까지 걸어가 대상을 본다.</summary>
        Open,

        /// <summary>밭 끌기의 예약이 있을 때 고양이 자신을 탭했다: 남은 예약을 비우고 향하던 칸에 선다.</summary>
        CancelFarm,
    }
}
