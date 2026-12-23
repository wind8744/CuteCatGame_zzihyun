namespace CatGames.CatGolf.Bots
{
    /// <summary>기준에서 벗어난 채 싣는 홀 하나와 그 까닭.</summary>
    public sealed class HoleException
    {
        public HoleException(string name, HoleRule rule, string reason)
        {
            Name = name;
            Rule = rule;
            Reason = reason;
        }

        /// <summary>홀이나 변형의 이름 (도장의 이름).</summary>
        public string Name { get; }
        public HoleRule Rule { get; }
        public string Reason { get; }
    }
}
