namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 푼 결과로 도장을 줄지 정한다. 지금은 답이 없는 홀만 막는다. 나머지 기준(허브 §17.2: 못 끝낸 판 0, 코스마다의 확률 띠)은 아직 못 넘는 홀이 있어
    /// 도장 옆에 잰 값으로만 적고, 홀을 마감하는 S4 에서 여기에 더한다. 그때 HoleStamp 의 Version 을 올린다.
    /// </summary>
    public static class HoleVerdict
    {
        /// <summary>도장을 못 줄 까닭. 줄 수 있으면 null 이다.</summary>
        public static string FindFault(HoleReport report)
        {
            if (!report.IsLong) return null;
            PlanResult full = report.Plan(PlanPolicy.Full);
            return full != null && full.TwoStrokeShare > 0.0 ? null : "한 타로도 두 타로도 못 끝낸다";
        }
    }
}
