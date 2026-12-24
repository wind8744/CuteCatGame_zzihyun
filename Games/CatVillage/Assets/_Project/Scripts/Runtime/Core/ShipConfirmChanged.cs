namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 출하 상자가 고른 씨앗이나 가구, 또는 의뢰에 낼 것을 팔지 묻는다 (M10f S1 나, 결정 201). 아직 아무것도 옮기지 않았고, GameSettings.ShipConfirmSeconds 안에 한 번 더 누르면 판다.
    /// 다른 칸을 고르거나 상자 앞을 떠나 물음이 풀리면 IsAsked 가 false 로 한 번 더 온다. 시간이 지나 풀릴 때는 오지 않는다 (글이 떠 있는 시간과 같다).
    /// </summary>
    public readonly struct ShipConfirmChanged
    {
        public ShipConfirmChanged(int count, bool isForQuest = false)
        {
            Count = count;
            IsForQuest = isForQuest;
        }

        /// <summary>풀린 물음.</summary>
        public static ShipConfirmChanged Withdrawn => default;

        /// <summary>묻는 것이면 true, 풀린 것이면 false.</summary>
        public bool IsAsked => Count > 0;

        /// <summary>한 번 더 누르면 팔릴 수. 무엇인지는 동작 버튼의 딱지와 든 것 칸이 그림으로 보인다.</summary>
        public int Count { get; }

        /// <summary>의뢰에 낼 것을 묻는 것이면 true.</summary>
        public bool IsForQuest { get; }
    }
}
