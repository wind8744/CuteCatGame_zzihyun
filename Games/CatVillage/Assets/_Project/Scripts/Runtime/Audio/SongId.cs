namespace CatGames.CatVillage.Audio
{
    /// <summary>곡의 번호 (M10e §2.2). MusicSettings 의 칸이 이 순서라 가운데에 넣지 않고 끝에 더한다. 저장하지 않는다.</summary>
    public enum SongId
    {
        None = 0,
        Title,
        DaySpringFull,
        DaySpringLight,
        DaySummerFull,
        DaySummerLight,
        DayAutumnFull,
        DayAutumnLight,
        DayWinterFull,
        DayWinterLight,
        DayRain,
        Evening,
        Festival,
    }
}
