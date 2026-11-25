using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 밭 기록 하나. 값만 담는다. 상태(갈린 흙, 심김, 다 자람)는 필드가 아니라 작물 id 와 성장일에서 유도한다.
    /// </summary>
    public readonly struct FarmPlot
    {
        // default 값에서는 두 문자열이 null 이다. 그래서 프로퍼티가 빈 문자열로 바꿔 내보낸다.
        private readonly string _regionId;
        private readonly string _cropId;

        public FarmPlot(string regionId, Vector2Int cell, string cropId, int growthDays, bool isWatered)
        {
            _regionId = regionId ?? string.Empty;
            Cell = cell;
            _cropId = cropId ?? string.Empty;
            GrowthDays = growthDays;
            IsWatered = isWatered;
        }

        /// <summary>이 칸이 있는 지역의 id. null 을 돌려주지 않는다.</summary>
        public string RegionId => _regionId ?? string.Empty;

        public Vector2Int Cell { get; }

        /// <summary>심긴 작물의 id. 빈 문자열이면 갈린 빈 흙이다. null 을 돌려주지 않는다.</summary>
        public string CropId => _cropId ?? string.Empty;

        /// <summary>물을 준 날의 수.</summary>
        public int GrowthDays { get; }

        /// <summary>오늘 물을 줬으면 true. 하루가 끝나면 지워진다.</summary>
        public bool IsWatered { get; }

        public bool HasCrop => CropId.Length > 0;
    }
}
