namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>보고의 지표 하나가 목표 범위 안인지.</summary>
    public readonly struct ReportCheck
    {
        public ReportCheck(string name, float value, float min, float max)
        {
            Name = name;
            Value = value;
            Min = min;
            Max = max;
        }

        public string Name { get; }
        public float Value { get; }
        public float Min { get; }
        public float Max { get; }
        public bool Pass => Value >= Min && Value <= Max;
    }
}
