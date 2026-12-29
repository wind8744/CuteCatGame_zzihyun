namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 월드를 짧게 눌렀다 (M10f). 월드는 누름을 받지 않으므로 아무 일도 하지 않지만, 처음 하는 사람은 작물을 직접 누른다.
    /// 아직 한 번도 동작 버튼을 누르지 않았고 할 일이 떠 있으면 안내의 주인이 같은 호출 안에서 GuideNudge (Press) 로 답한다.
    /// </summary>
    public readonly struct WorldTapped
    {
    }
}
