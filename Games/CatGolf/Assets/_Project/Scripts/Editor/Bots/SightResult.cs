namespace CatGames.CatGolf.Bots
{
    /// <summary>보이는 것만 아는 봇이 한 홀을 여러 판 친 결과. 파와 첫 판의 홀인원이 여기서 나온다.</summary>
    public sealed class SightResult
    {
        /// <summary>평균 타수. 못 끝낸 판은 한도보다 하나 많은 것으로 센다.</summary>
        public double AverageStrokes { get; internal set; }

        /// <summary>한 타에 끝낸 비율 (0–1).</summary>
        public double OneStrokeShare { get; internal set; }

        /// <summary>파 + 1 안에 끝낸 비율 (0–1).</summary>
        public double SafeShare { get; internal set; }

        /// <summary>한도 안에 못 끝낸 판의 수.</summary>
        public int Unfinished { get; internal set; }

        /// <summary>끝냈거나 못 끝냈거나, 아홉 타를 넘긴 판의 수. 물에 거듭 빠진 운 나쁜 판이다.</summary>
        public int Slow { get; internal set; }
    }
}
