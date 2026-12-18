namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 일꾼에 대해 한 번 일러 줄 때가 됐다 (M11b S18). 일꾼의 주인이 저장된 기록으로 "처음"을 판정해 낸다. 안내가 듣고, 떠 있는 안내가 내려간 뒤에 띄운다.
    /// </summary>
    public readonly struct WorkHint
    {
        public WorkHint(WorkHintKind kind)
        {
            Kind = kind;
        }

        /// <summary>일러 줄 말.</summary>
        public WorkHintKind Kind { get; }
    }
}
