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
    }
}
