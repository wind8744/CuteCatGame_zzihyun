namespace CatGames.CatVillage.Core
{
    /// <summary>재화로 넓히는 줄 (M11). 표지판과 요청과 알림이 이것으로 어느 줄인지 말한다. 새 줄은 끝에 붙인다 (번호가 씬에 저장된다).</summary>
    public enum ExpansionKind
    {
        /// <summary>밭. 주인은 FarmController 다.</summary>
        Farm = 0,

        /// <summary>축사. 주인은 RanchController 다.</summary>
        Ranch = 1,

        /// <summary>공방 (M11b). 주인은 AtelierController 다. 이 줄만 0 단계가 "아직 짓지 않음"이다.</summary>
        Atelier = 2,
    }
}
