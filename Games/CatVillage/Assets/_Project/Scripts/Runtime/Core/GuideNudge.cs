namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 아직 한 번도 해 보지 않은 조작을 글 없이 알릴 때다 (M10f S4). 그 조작의 그림이 한 번 튄다. 한 번 해 보면 그 저장에서는 다시 오지 않는다.
    /// </summary>
    public readonly struct GuideNudge
    {
        public GuideNudge(GuideNudgeKind kind)
        {
            Kind = kind;
        }

        /// <summary>알릴 조작.</summary>
        public GuideNudgeKind Kind { get; }
    }
}
