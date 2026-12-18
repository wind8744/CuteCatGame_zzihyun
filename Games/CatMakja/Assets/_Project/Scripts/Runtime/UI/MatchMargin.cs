using UnityEngine;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 두 기록의 차이. 결과 카드의 말과 차이, 두 기록의 달리기, 중계의 마감 줄이 모두 이것 하나로 잰다.
    /// 후반은 완주하지 못한 기록을 넘는 순간 끝나므로 (허브 §4.3) 그때 두 거리는 언제나 거의 같다.
    /// 그 판의 차이는 거리가 아니라 넘고도 남은 시간이다: 7 초 만에 넘은 것과 끝나기 직전에 넘은 것은 다르다.
    /// </summary>
    internal readonly struct MatchMargin
    {
        private MatchMargin(MarginKind kind, int hundredths, int percent, float share)
        {
            Kind = kind;
            Hundredths = hundredths;
            Percent = percent;
            Share = share;
        }

        public MarginKind Kind { get; }

        /// <summary>시간으로 잰 차이인가. 아니면 거리다.</summary>
        public bool IsTimed => Kind == MarginKind.FinishTime || Kind == MarginKind.TimeLeft;

        /// <summary>시간의 차이 (1/100 초). 화면에 적힌 두 기록을 뺀 값과 같다.</summary>
        public int Hundredths { get; }

        /// <summary>거리의 차이 (%). 화면에 적힌 두 기록을 뺀 값과 같다.</summary>
        public int Percent { get; }

        /// <summary>거리의 차이 (코스의 몫).</summary>
        public float Share { get; }

        public float Seconds => (float)Hundredths / NumberText.PerSecond;

        /// <summary>두 기록을 견준다. 순서는 상관없다.</summary>
        public static MatchMargin Between(in TeamScore a, in TeamScore b, bool isTie)
        {
            if (isTie) return default;
            int hundredths = Mathf.Abs(NumberText.ToHundredths(a.Seconds) - NumberText.ToHundredths(b.Seconds));
            int percent = Mathf.Abs(NumberText.ToPercent(a.Progress) - NumberText.ToPercent(b.Progress));
            return new MatchMargin(KindOf(a, b, hundredths), hundredths, percent, Mathf.Abs(a.Progress - b.Progress));
        }

        private static MarginKind KindOf(in TeamScore a, in TeamScore b, int hundredths)
        {
            if (a.IsFinished && b.IsFinished) return MarginKind.FinishTime;
            if (a.IsFinished != b.IsFinished) return MarginKind.ShortOfLine;

            // 완주하지 못한 기록은 제한 시간을 다 쓴다. 더 일찍 끝났으면 앞의 기록을 넘은 것이다.
            return hundredths > 0 ? MarginKind.TimeLeft : MarginKind.Distance;
        }
    }
}
