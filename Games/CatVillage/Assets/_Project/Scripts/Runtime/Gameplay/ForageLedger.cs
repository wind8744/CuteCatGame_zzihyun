using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 채집 자리마다 마지막으로 주운 날짜. 오늘 주웠는가는 그 날짜가 오늘과 같은가다. 날이 바뀌어도 지우는 것이 없다.
    /// 자리가 실제로 있는지, 무엇이 났는지는 모른다. 엔진의 오브젝트나 에셋을 모른다.
    /// </summary>
    public sealed class ForageLedger
    {
        // 지금 지도의 자리는 여덟 곳이다. 그 안에서는 목록이 다시 자라지 않는다.
        private const int InitialCapacity = 16;
        private const int NotFound = -1;

        // 나란한 목록 셋. 처음 주운 순서다.
        private readonly List<string> _regionIds = new List<string>(InitialCapacity);
        private readonly List<Vector2Int> _cells = new List<Vector2Int>(InitialCapacity);
        private readonly List<int> _pickedDays = new List<int>(InitialCapacity);

        /// <summary>한 번이라도 주운 자리의 수.</summary>
        public int Count => _regionIds.Count;

        /// <summary>index 번째 기록의 지역 id. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetRegionId(int index)
        {
            RequireIndex(index);
            return _regionIds[index];
        }

        /// <summary>index 번째 기록의 칸. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Vector2Int GetCell(int index)
        {
            RequireIndex(index);
            return _cells[index];
        }

        /// <summary>index 번째 기록의 마지막으로 주운 날짜. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetPickedDay(int index)
        {
            RequireIndex(index);
            return _pickedDays[index];
        }

        /// <summary>그 자리의 기록이 (날짜와 상관없이) 있으면 true. 지역 id 가 없으면 false.</summary>
        public bool Contains(string regionId, Vector2Int cell)
        {
            return Find(regionId, cell) != NotFound;
        }

        /// <summary>그 자리를 그날 주웠으면 true. 지역 id 가 없으면 false.</summary>
        public bool IsPicked(string regionId, Vector2Int cell, int day)
        {
            int index = Find(regionId, cell);
            return index != NotFound && _pickedDays[index] == day;
        }

        /// <summary>
        /// 그 자리를 그날 주운 것으로 적는다. 이미 그날 주웠으면 false 를 돌려주고 그대로다.
        /// 지역 id 가 없으면 ArgumentException, day 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public bool MarkPicked(string regionId, Vector2Int cell, int day)
        {
            if (string.IsNullOrEmpty(regionId))
            {
                throw new ArgumentException("지역 id 가 없다", nameof(regionId));
            }

            if (day < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            int index = Find(regionId, cell);
            if (index == NotFound)
            {
                _regionIds.Add(regionId);
                _cells.Add(cell);
                _pickedDays.Add(day);
                return true;
            }

            if (_pickedDays[index] == day)
            {
                return false;
            }

            _pickedDays[index] = day;
            return true;
        }

        /// <summary>그날 주운 자리의 수.</summary>
        public int CountPickedOn(int day)
        {
            int count = 0;
            for (int i = 0; i < _pickedDays.Count; i++)
            {
                if (_pickedDays[i] == day)
                {
                    count++;
                }
            }

            return count;
        }

        // 선형 탐색이다. 자리가 여덟 곳이라 충분하고 할당이 없다.
        private int Find(string regionId, Vector2Int cell)
        {
            if (string.IsNullOrEmpty(regionId))
            {
                return NotFound;
            }

            for (int i = 0; i < _regionIds.Count; i++)
            {
                if (_cells[i] == cell && string.Equals(_regionIds[i], regionId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return NotFound;
        }

        private void RequireIndex(int index)
        {
            if (index < 0 || index >= _regionIds.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
