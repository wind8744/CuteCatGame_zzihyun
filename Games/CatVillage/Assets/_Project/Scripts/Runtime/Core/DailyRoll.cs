using System;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 날짜, 자리, 씨앗에서 주사위 하나를 내는 순수 함수. 상태가 없고 엔진을 모른다.
    /// 채집 자리의 오늘 것과 낚시의 기다림·물고기가 전부 여기서 나온다. 저장되는 것은 날짜뿐이다.
    /// </summary>
    public static class DailyRoll
    {
        // 주사위를 섞는 수 (32비트 정수 섞기). 값과 연산의 순서가 모든 날의 채집물과 물고기를 정한다. 바꾸지 않는다.
        private const uint DayMultiplier = 2654435761u;
        private const uint SeedMultiplier = 2246822519u;
        private const uint SlotMultiplier = 3266489917u;
        private const uint FirstMixMultiplier = 2246822507u;
        private const uint SecondMixMultiplier = 3266489909u;
        private const int OuterMixShift = 16;
        private const int InnerMixShift = 13;

        /// <summary>0 이상 range 미만의 주사위. 같은 입력은 어느 기기에서나 같은 값이다. range 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public static int Roll(int day, int slot, int seed, int range)
        {
            if (range < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(range));
            }

            // 부호 없는 정수만 쓴다. 넘치면 잘린다. 음수인 입력은 부호 없는 정수로 바뀐다.
            unchecked
            {
                uint hash = (uint)day * DayMultiplier + (uint)slot * SlotMultiplier + (uint)seed * SeedMultiplier;
                hash ^= hash >> OuterMixShift;
                hash *= FirstMixMultiplier;
                hash ^= hash >> InnerMixShift;
                hash *= SecondMixMultiplier;
                hash ^= hash >> OuterMixShift;
                return (int)(hash % (uint)range);
            }
        }
    }
}
