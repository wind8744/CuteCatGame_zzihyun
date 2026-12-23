namespace CatGames.CatVillage.Core
{
    /// <summary>하루가 어떻게 보이게 됐는가 (DayShown). 번호를 저장하지 않는다.</summary>
    public enum DayShownKind
    {
        /// <summary>Game 씬에 들어와 처음 조작할 수 있게 됐다 (새 게임, 이어하기). 시각은 들어온 그대로다.</summary>
        Entered = 0,

        /// <summary>잠의 정산 창이 닫히고 밝아졌다. 일어나는 시각이다.</summary>
        Slept = 1,

        /// <summary>자리를 비운 사이의 날들을 넘긴 "그동안" 창이 닫히고 밝아졌다. 일어나는 시각이다.</summary>
        Away = 2,
    }
}
