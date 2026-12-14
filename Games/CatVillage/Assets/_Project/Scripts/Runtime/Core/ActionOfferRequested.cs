namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 동작 버튼이 켜지면서 지금의 제안을 묻는다 (M10d). 플레이어가 ActionOfferChanged 로 지금 값을 다시 낸다.
    /// 버튼이 꺼진 동안 바뀐 제안을 놓치지 않게 한다 (버스는 지난 값을 들고 있지 않다).
    /// </summary>
    public readonly struct ActionOfferRequested
    {
    }
}
