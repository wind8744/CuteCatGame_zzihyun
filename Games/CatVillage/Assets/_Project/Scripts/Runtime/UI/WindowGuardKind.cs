namespace CatGames.CatVillage.UI
{
    /// <summary>막 열린 창이 누름과 키를 얼마나 막는가 (WindowTapGuard). 씬에 번호로 저장되니 차례를 바꾸지 않는다.</summary>
    public enum WindowGuardKind
    {
        /// <summary>보통의 창 (GameSettings.WindowTapGuardSeconds).</summary>
        Window,

        /// <summary>으뜸 버튼이 재화를 쓰는 확인 창 (SpendGuardSeconds).</summary>
        Spending,

        /// <summary>화면 전체가 닫는 버튼인 정산 판 (SummaryGuardSeconds).</summary>
        Summary,
    }
}
