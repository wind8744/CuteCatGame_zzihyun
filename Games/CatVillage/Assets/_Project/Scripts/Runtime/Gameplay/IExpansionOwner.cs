namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 넓히기 줄의 주인 (밭은 FarmController, 축사는 RanchController). 표지판(ExpansionSign)이 딱지를 고를 때 다음 단계를 지금 살 수 있는지 묻는다.
    /// 재화만이 아니라 그 줄이 사는 데 따지는 것 전부 (밭은 덤 씨앗이 가방에 다 들어가는지) 를 주인이 판정한다.
    /// </summary>
    public interface IExpansionOwner
    {
        /// <summary>지금 BuyExpansion 을 부르면 살 수 있을 때 true. 아무것도 바꾸지 않고 할당하지 않는다.</summary>
        bool CanBuyExpansion();
    }
}
