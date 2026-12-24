namespace CatGames.CatGolf.Bots
{
    /// <summary>장치 하나를 뺀 홀을 잰 값 (%). 도장의 글에는 `nabi.Human=40` 처럼 적힌다. 안 잰 것은 NaN 이다.</summary>
    public sealed class GimmickScore
    {
        public GimmickScore(string gimmick)
        {
            Gimmick = gimmick;
        }

        /// <summary>뺀 장치의 이름 (HoleGimmicks).</summary>
        public string Gimmick { get; }

        /// <summary>뺀 홀의 한 수: 전문, 사람 오차.</summary>
        public double Expert { get; set; } = double.NaN;
        public double Human { get; set; } = double.NaN;

        /// <summary>뺀 홀에서 덮치기 없는 사람의 한 수.</summary>
        public double Plain { get; set; } = double.NaN;

        /// <summary>빼면 생기거나 사라지는 길: 두 판의 길 여덟씩을 서로의 판에서 쳐 본 확률의 차이 가운데 가장 큰 것.</summary>
        public double RouteChange { get; set; } = double.NaN;

        /// <summary>긴 홀: 뺀 홀에서 고르는 봇이 두 타 안에 끝낸 비율.</summary>
        public double Two { get; set; } = double.NaN;
    }
}
