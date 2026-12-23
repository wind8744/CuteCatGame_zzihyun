namespace CatGames.CatGolf.Sim
{
    /// <summary>고양이가 하고 있는 일.</summary>
    public enum CatMode
    {
        /// <summary>톡을 치고 출발하기 앞, 또는 덮친 뒤 숨을 고른다.</summary>
        Waiting,
        Running,

        /// <summary>볕에 누웠다. 누워서도 공이 닿는 거리에 오면 덮친다.</summary>
        Napping,

        /// <summary>상자 속을 지난다.</summary>
        InBox,

        /// <summary>덮치려고 뛰었다.</summary>
        Leaping,
    }
}
