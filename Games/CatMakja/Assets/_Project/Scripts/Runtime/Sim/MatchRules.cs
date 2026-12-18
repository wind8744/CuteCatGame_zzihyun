namespace CatGames.CatMakja.Sim
{
    /// <summary>두 기록의 승패 (허브 §4.3). 완주가 미완주를 이기고, 빠른 쪽, 멀리 간 쪽, 그래도 같으면 도전자다.</summary>
    public static class MatchRules
    {
        /// <summary>a 가 낫면 양수, b 가 낫면 음수, 완전히 같으면 0.</summary>
        public static int Compare(TurnRecord a, TurnRecord b)
        {
            if (a.Finished != b.Finished) return a.Finished ? 1 : -1;
            if (a.Finished)
            {
                if (a.Ticks == b.Ticks) return 0;
                return a.Ticks < b.Ticks ? 1 : -1;
            }

            if (a.Progress == b.Progress) return 0;
            return a.Progress > b.Progress ? 1 : -1;
        }

        /// <summary>전반 팀이 이겼는가. 동률이면 도전자(플레이어) 쪽이 이긴다.</summary>
        public static bool FirstTeamWins(TurnRecord first, TurnRecord second, bool challengerRanFirst)
        {
            int order = Compare(first, second);
            if (order == 0) return challengerRanFirst;
            return order > 0;
        }

        /// <summary>동률 판정이었는가 (결과 카드에 적는다).</summary>
        public static bool IsTie(TurnRecord first, TurnRecord second)
        {
            return Compare(first, second) == 0;
        }
    }
}
