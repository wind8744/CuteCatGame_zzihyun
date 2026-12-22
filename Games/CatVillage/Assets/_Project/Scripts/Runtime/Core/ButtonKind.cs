namespace CatGames.CatVillage.Core
{
    /// <summary>누른 단추의 갈래 (ButtonPressed). 소리가 이것으로 갈린다. 씬에 번호로 저장되므로 순서를 바꾸지 않고 끝에 더한다.</summary>
    public enum ButtonKind
    {
        /// <summary>보통 단추.</summary>
        Tap = 0,

        /// <summary>창 안의 탭 (쪽을 넘긴다).</summary>
        Page = 1,
    }
}
