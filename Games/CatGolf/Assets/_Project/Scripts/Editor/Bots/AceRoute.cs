namespace CatGames.CatGolf.Bots
{
    /// <summary>한 타로 끝내는 길 하나: 톡의 방향과 세기, 들어가는 비율.</summary>
    public readonly struct AceRoute
    {
        public AceRoute(double angle, double range, double chance, double pounceShare)
        {
            Angle = angle;
            Range = range;
            Chance = chance;
            PounceShare = pounceShare;
        }

        /// <summary>톡의 방향 (라디안).</summary>
        public double Angle { get; }

        /// <summary>톡의 세기 (u).</summary>
        public double Range { get; }

        /// <summary>오차를 넣고 쳐서 들어간 비율 (0–1).</summary>
        public double Chance { get; }

        /// <summary>들어간 판 가운데 덮치기를 쓴 비율.</summary>
        public double PounceShare { get; }
    }
}
