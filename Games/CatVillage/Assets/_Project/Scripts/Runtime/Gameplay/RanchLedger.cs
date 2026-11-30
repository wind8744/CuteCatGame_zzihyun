using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 동물마다 날짜 셋: 마지막으로 돌본 날(아직 산출물로 쓰이지 않은 것), 놓여 있는 산출물이 생긴 날, 마지막으로 주운 날. 없으면 0 이다.
    /// 날이 바뀌어도 지우거나 옮기는 것이 없다. 동물이 무엇인지, 어디 있는지는 모른다.
    /// </summary>
    public sealed class RanchLedger
    {
        /// <summary>날짜가 없다는 표시.</summary>
        public const int NoDay = 0;

        // 나란한 배열 셋. 동물의 번호가 자리다.
        private readonly int[] _tendedDays;
        private readonly int[] _readyDays;
        private readonly int[] _collectedDays;

        /// <summary>animalCount 가 음수면 ArgumentOutOfRangeException.</summary>
        public RanchLedger(int animalCount)
        {
            if (animalCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(animalCount));
            }

            _tendedDays = new int[animalCount];
            _readyDays = new int[animalCount];
            _collectedDays = new int[animalCount];
        }

        /// <summary>동물의 수.</summary>
        public int AnimalCount => _tendedDays.Length;

        /// <summary>마지막으로 돌본 날 (아직 산출물로 쓰이지 않은 것). 없으면 NoDay. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetTendedDay(int index)
        {
            RequireIndex(index);
            return _tendedDays[index];
        }

        /// <summary>놓여 있는 산출물이 생긴 날. 없으면 NoDay. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetReadyDay(int index)
        {
            RequireIndex(index);
            return _readyDays[index];
        }

        /// <summary>마지막으로 주운 날. 없으면 NoDay. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetCollectedDay(int index)
        {
            RequireIndex(index);
            return _collectedDays[index];
        }

        /// <summary>그날 돌봤으면 true.</summary>
        public bool IsTendedOn(int index, int day)
        {
            RequireIndex(index);
            return _tendedDays[index] == day;
        }

        /// <summary>그날 산출물이 놓여 있으면 true.</summary>
        public bool HasProduct(int index, int day)
        {
            RequireIndex(index);
            int tended = _tendedDays[index];
            return _readyDays[index] != NoDay || (tended != NoDay && tended < day);
        }

        /// <summary>그날 돌본 것으로 적는다. 이미 그날 돌봤으면 false 이고 그대로다. day 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public bool Tend(int index, int day)
        {
            RequireIndex(index);
            RequireDay(day);

            int tended = _tendedDays[index];
            if (tended == day)
            {
                return false;
            }

            // 어제까지의 돌봄이 낸 것을 줍기 전에 또 돌봤다. 덮이기 전에 옮겨 적는다.
            if (tended != NoDay && tended < day && _readyDays[index] == NoDay)
            {
                _readyDays[index] = tended + 1;
            }

            _tendedDays[index] = day;
            return true;
        }

        /// <summary>놓여 있는 산출물을 주운 것으로 적는다. 없으면 false 이고 그대로다. day 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public bool Collect(int index, int day)
        {
            if (!TakeProduct(index, day))
            {
                return false;
            }

            _collectedDays[index] = day;
            return true;
        }

        /// <summary>
        /// 놓여 있는 산출물을 거둔 것으로 적는다: Collect 와 같되 주운 날은 그대로 둔다 (플레이어가 주운 것이 아니다).
        /// 없으면 false 이고 그대로다. day 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public bool TakeProduct(int index, int day)
        {
            RequireIndex(index);
            RequireDay(day);

            if (!HasProduct(index, day))
            {
                return false;
            }

            _readyDays[index] = NoDay;

            // 오늘의 돌봄은 내일의 것으로 남는다.
            if (_tendedDays[index] < day)
            {
                _tendedDays[index] = NoDay;
            }

            return true;
        }

        /// <summary>그날 주운 동물의 수.</summary>
        public int CountCollectedOn(int day)
        {
            int count = 0;
            for (int i = 0; i < _collectedDays.Length; i++)
            {
                if (_collectedDays[i] == day)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>복원용. 셋 가운데 하나라도 음수면 ArgumentOutOfRangeException.</summary>
        public void Set(int index, int tendedDay, int readyDay, int collectedDay)
        {
            RequireIndex(index);
            if (tendedDay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tendedDay));
            }

            if (readyDay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(readyDay));
            }

            if (collectedDay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(collectedDay));
            }

            _tendedDays[index] = tendedDay;
            _readyDays[index] = readyDay;
            _collectedDays[index] = collectedDay;
        }

        private void RequireIndex(int index)
        {
            if (index < 0 || index >= _tendedDays.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        private static void RequireDay(int day)
        {
            if (day < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }
        }
    }
}
