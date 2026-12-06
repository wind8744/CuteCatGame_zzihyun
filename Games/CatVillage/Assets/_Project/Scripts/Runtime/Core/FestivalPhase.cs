namespace CatGames.CatVillage.Core
{
    /// <summary>축제의 단계. 축제 날이 아니면 None, 축제 날에는 열기 전·열림·닫힘의 순서다.</summary>
    public enum FestivalPhase
    {
        None = 0,
        Soon = 1,
        Open = 2,
        Over = 3,
    }
}
