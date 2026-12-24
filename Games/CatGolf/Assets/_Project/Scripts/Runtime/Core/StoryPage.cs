namespace CatGames.CatGolf.Core
{
    /// <summary>이야기의 그림 넷 (허브 §9.1 의 표). 차례가 그 뒤에 할 코스의 번호다. 엔딩은 따로 FlowStep.Ending 이다.</summary>
    public enum StoryPage
    {
        /// <summary>처음: 현관.</summary>
        Start,
        AfterLiving,
        AfterBackyard,
        AfterAlley,
    }
}
