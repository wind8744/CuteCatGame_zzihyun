namespace CatGames.CatVillage.Core
{
    /// <summary>동작 버튼이 할 일이 바뀌었다 (M10d). 플레이어가 제안이 바뀔 때와 HUD 가 물을 때(ActionOfferRequested)만 낸다. HUD 는 이것으로 버튼 그림을 바꾼다.</summary>
    public readonly struct ActionOfferChanged
    {
        public ActionOfferChanged(ActionKind kind)
        {
            Kind = kind;
        }

        /// <summary>지금 누르면 할 일. 없으면 None.</summary>
        public ActionKind Kind { get; }
    }
}
