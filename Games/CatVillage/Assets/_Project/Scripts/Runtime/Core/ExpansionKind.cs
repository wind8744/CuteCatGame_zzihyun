namespace CatGames.CatVillage.Core
{
    /// <summary>재화로 넓히는 줄 (M11). 표지판과 요청과 알림이 이것으로 어느 줄인지 말한다. 뒤의 단계가 공방을 끝에 붙인다.</summary>
    public enum ExpansionKind
    {
        /// <summary>밭. 주인은 FarmController 다.</summary>
        Farm = 0,

        /// <summary>축사. 주인은 RanchController 다.</summary>
        Ranch = 1,
    }
}
