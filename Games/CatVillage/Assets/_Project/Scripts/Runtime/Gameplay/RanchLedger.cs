using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 동물마다 날짜 셋: 마지막으로 돌본 날(아직 산출물로 쓰이지 않은 것), 놓여 있는 산출물이 생긴 날, 마지막으로 주운 날. 없으면 0 이다.
    /// 날이 바뀌어도 지우거나 옮기는 것이 없다. 동물이 무엇인지, 어디 있는지는 모른다.
    /// 축사의 단계도 여기 있다 (M11): 동물마다 오는 단계가 있고, 지금 단계까지 온 동물만 "있는" 동물이다 (ActiveCount).
    /// 기록의 자리는 모든 단계의 동물만큼 처음부터 있다. 아직 오지 않은 동물의 기록을 막는 것은 이 장부를 쓰는 쪽이다.
    /// </summary>
    public sealed class RanchLedger
    {
        /// <summary>날짜가 없다는 표시.</summary>
        public const int NoDay = 0;

        // 넓히지 않은 축사의 단계.
        private const int BaseLevel = 0;

        // 나란한 배열 셋. 동물의 번호가 자리다.
        private readonly int[] _tendedDays;
        private readonly int[] _readyDays;
        private readonly int[] _collectedDays;

        // 동물마다 오는 단계 (처음부터 있으면 0). 생성자가 베껴 둔다.
        private readonly int[] _animalLevels;
        private readonly int _maxLevel;

        private int _level = BaseLevel;

        /// <summary>넓힐 수 없는 축사: 모든 동물이 처음부터 있다. animalCount 가 음수면 ArgumentOutOfRangeException.</summary>
        public RanchLedger(int animalCount)
        {
            if (animalCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(animalCount));
            }

            _tendedDays = new int[animalCount];
            _readyDays = new int[animalCount];
            _collectedDays = new int[animalCount];
            _animalLevels = new int[animalCount];
            _maxLevel = BaseLevel;
        }

        /// <summary>
        /// 넓힐 수 있는 축사. animalLevels: 동물마다 오는 단계 (번호 순서, 처음부터 있으면 0). maxLevel: 끝 단계 (0 이상). 축사는 0 단계에서 시작한다.
        /// animalLevels 가 null 이면 ArgumentNullException, 음수인 단계가 있거나 maxLevel 이 음수면 ArgumentOutOfRangeException.
        /// </summary>
        public RanchLedger(int[] animalLevels, int maxLevel)
        {
            if (animalLevels == null)
            {
                throw new ArgumentNullException(nameof(animalLevels));
            }

            if (maxLevel < BaseLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLevel));
            }

            for (int i = 0; i < animalLevels.Length; i++)
            {
                if (animalLevels[i] < BaseLevel)
                {
                    throw new ArgumentOutOfRangeException(nameof(animalLevels));
                }
            }

            int animalCount = animalLevels.Length;
            _tendedDays = new int[animalCount];
            _readyDays = new int[animalCount];
            _collectedDays = new int[animalCount];
            _animalLevels = (int[])animalLevels.Clone();
            _maxLevel = maxLevel;
        }

        /// <summary>모든 단계의 동물을 합친 수. 기록의 자리의 수이고 저장되는 기록의 수다.</summary>
        public int AnimalCount => _tendedDays.Length;

        /// <summary>축사의 단계 (0 이 넓히지 않은 축사).</summary>
        public int Level => _level;

        /// <summary>끝 단계.</summary>
        public int MaxLevel => _maxLevel;

        /// <summary>지금 있는 동물의 수: 그 번호 아래가 있는 동물이다 (CountAt(Level)).</summary>
        public int ActiveCount => CountAt(_level);

        /// <summary>그 동물이 오는 단계. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetAnimalLevel(int index)
        {
            RequireIndex(index);
            return _animalLevels[index];
        }

        /// <summary>축사가 그 단계일 때 있는 동물의 수: 앞에서부터, 그 단계까지 온 동물이 이어지는 만큼.</summary>
        public int CountAt(int level)
        {
            for (int i = 0; i < _animalLevels.Length; i++)
            {
                if (_animalLevels[i] > level)
                {
                    return i;
                }
            }

            return _animalLevels.Length;
        }

        /// <summary>한 단계 넓힌다. 그 단계에 오는 동물이 그 자리에서 있는 동물이 된다 (기록은 빈 채다). 이미 끝 단계면 false 이고 그대로다.</summary>
        public bool Expand()
        {
            if (_level >= _maxLevel)
            {
                return false;
            }

            _level++;
            return true;
        }

        /// <summary>복원용. 단계는 내려가지 않는다: 지금 단계보다 낮거나 끝 단계를 넘으면 ArgumentOutOfRangeException.</summary>
        public void SetLevel(int level)
        {
            if (level < _level || level > _maxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            _level = level;
        }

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
