using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>주민의 일과와 대사를 고르는 순수 함수.</summary>
    public static class ResidentRules
    {
        private const int NoSlot = -1;
        private const int FirstDay = 1;

        /// <summary>
        /// 그 분의 시간대 번호: 오름차순인 startMinutes 가운데 minuteOfDay 이하인 마지막 것.
        /// 첫 시작보다 이르면 마지막 시간대다 (전날 밤에서 이어진다). 비었거나 null 이면 -1. 할당이 없다.
        /// </summary>
        public static int FindSlot(int[] startMinutes, int minuteOfDay)
        {
            return FindSlot(startMinutes, startMinutes != null ? startMinutes.Length : 0, minuteOfDay);
        }

        /// <summary>
        /// 앞의 count 개만 보는 FindSlot. 결과는 언제나 count 보다 작다.
        /// count 가 배열보다 길면 배열 길이로 줄인다. 볼 것이 없으면 -1. 할당이 없다.
        /// </summary>
        public static int FindSlot(int[] startMinutes, int count, int minuteOfDay)
        {
            if (startMinutes == null)
            {
                return NoSlot;
            }

            if (count > startMinutes.Length)
            {
                count = startMinutes.Length;
            }

            if (count <= 0)
            {
                return NoSlot;
            }

            // 첫 시작보다 이르면 고리가 한 번도 대입하지 않아 이 값(마지막 시간대)이 남는다.
            int slot = count - 1;
            for (int i = 0; i < count; i++)
            {
                if (startMinutes[i] > minuteOfDay)
                {
                    break;
                }

                slot = i;
            }

            return slot;
        }

        /// <summary>
        /// 대사의 번호: 단계(0..tierCount-1 로 잘라 넣는다) × linesPerTier + ((day - 1) % linesPerTier).
        /// 같은 단계와 날짜면 같은 번호다. tierCount, linesPerTier, day 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public static int PickLineIndex(int level, int day, int tierCount, int linesPerTier)
        {
            if (tierCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(tierCount));
            }

            if (linesPerTier < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(linesPerTier));
            }

            if (day < FirstDay)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            int tier = Math.Max(0, Math.Min(level, tierCount - 1));
            return tier * linesPerTier + (day - FirstDay) % linesPerTier;
        }
    }
}
