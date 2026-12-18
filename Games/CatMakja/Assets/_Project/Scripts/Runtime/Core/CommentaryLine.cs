namespace CatGames.CatMakja.Core
{
    /// <summary>중계 한 줄: 무슨 일에 대한 몇째 글인지, 누구의 일인지(세계의 고양이 번호), 함께 적을 시간.</summary>
    public readonly struct CommentaryLine
    {
        public CommentaryLine(CommentaryKind kind, int variant, int cat, int hundredths)
        {
            Kind = kind;
            Variant = variant;
            Cat = cat;
            Hundredths = hundredths;
        }

        public CommentaryKind Kind { get; }

        /// <summary>0 부터 센다.</summary>
        public int Variant { get; }
        public int Cat { get; }
        
        /// <summary>기록이나 차이 (1/100 초). 시간과 상관없는 사건이면 0 이다.</summary>
        public int Hundredths { get; }
    }
}
