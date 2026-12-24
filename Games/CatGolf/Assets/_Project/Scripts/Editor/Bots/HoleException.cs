namespace CatGames.CatGolf.Bots
{
    /// <summary>기준에서 벗어난 채 싣는 홀 하나와 그 까닭.</summary>
    public sealed class HoleException
    {
        public HoleException(string name, HoleRule rule, string reason, string gimmick = null)
        {
            Name = name;
            Rule = rule;
            Reason = reason;
            Gimmick = gimmick;
        }

        /// <summary>홀의 이름 (도장의 이름).</summary>
        public string Name { get; }
        public HoleRule Rule { get; }
        public string Reason { get; }

        /// <summary>GimmickWorks 의 예외가 가리키는 장치 (HoleGimmicks 의 이름). 다른 기준이면 null 이다.</summary>
        public string Gimmick { get; }

        /// <summary>이 예외가 봐주는 어긋남인가.</summary>
        public bool Covers(HoleFault fault)
        {
            return fault.Rule == Rule && fault.Gimmick == Gimmick;
        }
    }
}
