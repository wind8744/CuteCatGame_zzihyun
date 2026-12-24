namespace CatGames.CatGolf.Bots
{
    /// <summary>홀이 못 넘은 기준 하나와 잰 값.</summary>
    public readonly struct HoleFault
    {
        /// <param name="gimmick">GimmickWorks 를 못 넘긴 장치. 다른 기준이면 null 이다.</param>
        public HoleFault(HoleRule rule, string message, string gimmick = null)
        {
            Rule = rule;
            Message = message;
            Gimmick = gimmick;
        }

        public HoleRule Rule { get; }

        /// <summary>노는 장치의 이름. 장치의 기준이 아니면 null 이다.</summary>
        public string Gimmick { get; }
        public string Message { get; }

        public override string ToString()
        {
            return Rule + ": " + Message;
        }
    }
}
