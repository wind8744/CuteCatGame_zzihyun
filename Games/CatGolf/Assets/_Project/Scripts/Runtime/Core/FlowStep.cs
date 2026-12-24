namespace CatGames.CatGolf.Core
{
    /// <summary>지금 보일 것 (허브 §9.1). GameFlow 가 정하고 화면이 따른다.</summary>
    public enum FlowStep
    {
        Title,

        /// <summary>홀 하나 (오늘의 홀이면 GameFlow.IsDaily).</summary>
        Hole,

        /// <summary>코스 사이의 그림 한 장 (GameFlow.Story).</summary>
        Story,
        Ending,
    }
}
