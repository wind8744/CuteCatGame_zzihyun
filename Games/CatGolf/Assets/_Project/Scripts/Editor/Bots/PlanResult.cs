namespace CatGames.CatGolf.Bots
{
    /// <summary>계획하는 봇이 한 홀을 여러 판 친 결과.</summary>
    public sealed class PlanResult
    {
        /// <summary>평균 타수. 못 끝낸 판은 한도보다 하나 많은 것으로 센다.</summary>
        public double AverageStrokes { get; internal set; }

        /// <summary>한 타에 끝낸 비율 (0–1).</summary>
        public double OneStrokeShare { get; internal set; }

        /// <summary>두 타 안에 끝낸 비율 (0–1).</summary>
        public double TwoStrokeShare { get; internal set; }

        /// <summary>한도 안에 못 끝낸 판의 수.</summary>
        public int Unfinished { get; internal set; }

        /// <summary>덮치기의 좋은 때의 길이 (시뮬레이션 시간, 초): 고른 것과 값이 거의 같은 순간들.</summary>
        public double PounceWindow { get; internal set; }
    }
}
