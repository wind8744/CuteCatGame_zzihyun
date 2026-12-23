using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 가리킬 후보 가운데 하나를 고르는 순수한 계산. 지금 지역의 후보가 있으면 가장 가까운 것이고, 없으면 먼저 알린 다른 지역의 것이다.
    /// 지난번에 고른 것은 switchDistance 만큼 가깝게 쳐서, 두 후보의 가운데에 서 있어도 가리킴이 오가지 않는다. 할당이 없다.
    /// </summary>
    public struct GuideTargetSearch
    {
        private readonly string _regionId;
        private readonly Vector2 _from;
        private readonly Vector2Int _previous;
        private readonly bool _hasPrevious;
        private readonly float _switchDistance;
        private float _bestDistance;

        /// <summary>regionId, from: 고양이가 있는 지역과 자리 (칸 단위). previous: 지난번에 이 지역에서 고른 칸 (hasPrevious 가 false 면 없다).</summary>
        public GuideTargetSearch(string regionId, Vector2 from, bool hasPrevious, Vector2Int previous, float switchDistance)
        {
            _regionId = regionId;
            _from = from;
            _hasPrevious = hasPrevious;
            _previous = previous;
            _switchDistance = switchDistance;
            _bestDistance = float.MaxValue;
            IsHere = false;
            RegionId = null;
            Cell = default;
        }

        /// <summary>후보가 하나라도 있었으면 true.</summary>
        public bool IsFound => RegionId != null;

        /// <summary>고른 것이 지금 지역에 있으면 true.</summary>
        public bool IsHere { get; private set; }

        /// <summary>고른 것의 지역. 후보가 없었으면 null.</summary>
        public string RegionId { get; private set; }

        /// <summary>고른 것의 칸. 다른 지역의 것이면 그 지역의 칸이다.</summary>
        public Vector2Int Cell { get; private set; }

        /// <summary>후보 하나를 알린다.</summary>
        public void Add(string regionId, Vector2Int cell)
        {
            if (!string.Equals(regionId, _regionId, StringComparison.Ordinal))
            {
                if (RegionId == null)
                {
                    RegionId = regionId;
                    Cell = cell;
                }

                return;
            }

            float distance = Vector2.Distance(_from, cell);
            if (_hasPrevious && cell == _previous)
            {
                distance -= _switchDistance;
            }

            if (IsHere && distance >= _bestDistance)
            {
                return;
            }

            IsHere = true;
            _bestDistance = distance;
            RegionId = regionId;
            Cell = cell;
        }
    }
}
