namespace CatGames.CatVillage.Gameplay
{
    /// <summary>씨앗이나 가구를 팔려고 상자를 누른 한 번의 뜻 (ShipConfirm).</summary>
    public enum ShipConfirmResult
    {
        /// <summary>앞의 누름과 너무 가깝다 (연타). 아무 일도 하지 않는다.</summary>
        Ignored = 0,

        /// <summary>처음 누른 것이다. 묻기만 한다.</summary>
        Asked = 1,

        /// <summary>물은 묶음에 답했다. 판다.</summary>
        Confirmed = 2,
    }
}
