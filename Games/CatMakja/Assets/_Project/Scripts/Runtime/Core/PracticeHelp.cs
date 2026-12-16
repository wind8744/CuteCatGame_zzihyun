namespace CatGames.CatMakja.Core
{
    /// <summary>막는 장면을 한 번 놓친 사람에게 때를 짚어 주는 말. 처음에는 없다.</summary>
    public enum PracticeHelp
    {
        None,

        /// <summary>아직 멀다. 기다린다.</summary>
        Wait,

        /// <summary>앞발이 닿는 거리까지 왔다. 지금 누른다.</summary>
        Now,
    }
}
