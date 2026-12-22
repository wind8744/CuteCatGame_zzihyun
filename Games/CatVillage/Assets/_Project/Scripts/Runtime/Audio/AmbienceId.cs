namespace CatGames.CatVillage.Audio
{
    /// <summary>환경음의 번호 (M10e §2.4). MusicSettings 의 칸이 이 순서라 가운데에 넣지 않고 끝에 더한다. 저장하지 않는다.</summary>
    public enum AmbienceId
    {
        None = 0,
        DaySpring,
        DaySummer,
        DayAutumn,
        DayWinter,
        NightWarm,
        NightWinter,
        Rain,
        Snow,
        Home,
        HomeRain,
        Festival,
        Water,
    }
}
