namespace CatGames.CatVillage.Gameplay
{
    /// <summary>탭한 칸으로 걸어갈 때의 길 모양. TapPathPlanner 가 이것대로 길을 찾는다.</summary>
    public enum TapPathGoal
    {
        /// <summary>평소의 이동: 탭한 칸(막혔으면 가장 가까운 걸을 수 있는 칸)까지 간다.</summary>
        Walk,

        /// <summary>Walk 와 같되, 걸을 수 있는 칸에 선 대상(주민)은 그 칸을 밟지 않고 닿는 칸에서 멈춘다.</summary>
        WalkToTarget,

        /// <summary>그 칸까지의 길에서 처음으로 닿는 칸에 선다 (밭, 채집 자리).</summary>
        Onto,

        /// <summary>그 칸에서 가장 가까운 걸을 수 있는 칸(물가)까지 간다. 길을 자르지 않는다.</summary>
        Shore,

        /// <summary>Onto 와 같되, 그 칸이 걸어서 닿지 않으면 길이 있는 이웃 칸으로 간다 (꾸미기, 애완동물).</summary>
        Beside,
    }
}
