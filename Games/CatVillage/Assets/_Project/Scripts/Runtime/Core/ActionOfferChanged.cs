namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 동작 버튼이 할 일이 바뀌었다 (M10d). 플레이어가 제안이 바뀔 때와 HUD 가 물을 때(ActionOfferRequested)만 낸다. HUD 는 이것으로 버튼 그림을 바꾼다.
    /// 종류가 같아도 그림이 달라지는 것 (S18): 애완동물의 하트가 하는 일 (Detail) 과 먹일 아이템 (ItemId), 멈춰서 뜬 제안의 옅음 (IsSoft).
    /// </summary>
    public readonly struct ActionOfferChanged
    {
        public ActionOfferChanged(ActionKind kind)
            : this(kind, ActionDetail.None, false, null)
        {
        }

        public ActionOfferChanged(ActionKind kind, ActionDetail detail, bool isSoft, string itemId)
        {
            Kind = kind;
            Detail = detail;
            IsSoft = isSoft;
            ItemId = itemId;
        }

        /// <summary>지금 누르면 할 일. 없으면 None.</summary>
        public ActionKind Kind { get; }

        /// <summary>그 종류 안에서 그림을 더 가르는 것. 없으면 None.</summary>
        public ActionDetail Detail { get; }

        /// <summary>눌러도 아무것도 쓰지 않는, 멈춰 서 있어 뜬 제안 (곁의 동반, 곁의 설비로 돌아서기, 씨앗 고르기) 이거나 오늘 손길을 받은 목장 동물이면 true. 버튼의 그림이 한 단계 옅다.</summary>
        public bool IsSoft { get; }

        /// <summary>그 누름이 쓰거나 들 아이템의 id (먹이 주기, 씨앗 고르기, 상자에 팔기). 없으면 null.</summary>
        public string ItemId { get; }
    }
}
