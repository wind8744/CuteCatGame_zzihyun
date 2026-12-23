namespace CatGames.CatGolf.Bots
{
    /// <summary>홀이 못 넘은 기준 하나와 잰 값.</summary>
    public readonly struct HoleFault
    {
        public HoleFault(HoleRule rule, string message)
        {
            Rule = rule;
            Message = message;
        }

        public HoleRule Rule { get; }
        public string Message { get; }

        public override string ToString()
        {
            return Rule + ": " + Message;
        }
    }
}
