namespace CatGames.CatVillage.Core
{
    /// <summary>하루 정산의 줄 하나. 화면 문장은 UI 가 만든다.</summary>
    public readonly struct DaySummaryLine
    {
        public DaySummaryLine(string label, string value)
        {
            Label = label;
            Value = value;
        }

        public string Label { get; }

        public string Value { get; }
    }
}
