using System;

namespace CatGames.CatVillage.Core
{
    /// <summary>품평회의 셈. 상태가 없고 엔진을 모른다.</summary>
    public static class FestivalJudge
    {
        /// <summary>줄의 순서에서 플레이어를 뜻하는 값.</summary>
        public const int PlayerRow = -1;

        /// <summary>그 축제 날의 경쟁자 한 명의 점수. min 이상 max 이하. 같은 입력은 언제나 같은 값.</summary>
        public static int RivalScore(int festivalDay, int rival, int seed, int min, int max)
        {
            if (max < min)
            {
                throw new ArgumentOutOfRangeException(nameof(max));
            }

            return min + DailyRoll.Roll(festivalDay, rival, seed, max - min + 1);
        }

        /// <summary>등수 (1 부터). 1 + 나보다 점수가 엄밀히 높은 경쟁자의 수.</summary>
        public static int Rank(int score, int[] rivalScores)
        {
            if (rivalScores == null)
            {
                throw new ArgumentNullException(nameof(rivalScores));
            }

            int rank = 1;
            for (int i = 0; i < rivalScores.Length; i++)
            {
                // 동점은 플레이어의 편이다.
                if (rivalScores[i] > score)
                {
                    rank++;
                }
            }

            return rank;
        }

        /// <summary>
        /// 위에서 아래로 줄을 선 순서를 order 에 채운다 (길이는 경쟁자 수 + 1). 값은 PlayerRow 또는 경쟁자의 번호.
        /// 점수가 높은 쪽이 위, 같으면 플레이어가 위, 경쟁자끼리 같으면 번호가 작은 쪽이 위.
        /// </summary>
        public static void Order(int score, int[] rivalScores, int[] order)
        {
            if (rivalScores == null)
            {
                throw new ArgumentNullException(nameof(rivalScores));
            }

            if (order == null)
            {
                throw new ArgumentNullException(nameof(order));
            }

            if (order.Length != rivalScores.Length + 1)
            {
                throw new ArgumentException("order 의 길이는 경쟁자 수 + 1 이다", nameof(order));
            }

            // 플레이어를 맨 위에 놓고 경쟁자를 번호 순서로 끼워 넣는다 (삽입 정렬).
            // 엄밀히 높을 때만 위로 올리므로 동점인 플레이어와 먼저 넣은 경쟁자가 위에 남는다.
            order[0] = PlayerRow;
            for (int rival = 0; rival < rivalScores.Length; rival++)
            {
                int rivalScore = rivalScores[rival];
                int slot = rival + 1;
                while (slot > 0 && rivalScore > ScoreOf(order[slot - 1], score, rivalScores))
                {
                    order[slot] = order[slot - 1];
                    slot--;
                }

                order[slot] = rival;
            }
        }

        private static int ScoreOf(int row, int score, int[] rivalScores)
        {
            return row == PlayerRow ? score : rivalScores[row];
        }
    }
}
