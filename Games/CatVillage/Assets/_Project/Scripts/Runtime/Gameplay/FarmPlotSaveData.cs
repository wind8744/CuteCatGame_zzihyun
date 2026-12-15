using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "farm" 의 기록 하나 (버전 1 과 2 가 같다). 상태는 따로 적지 않는다 (작물 id 와 성장일에서 유도한다).
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class FarmPlotSaveData
    {
        [SerializeField] private string _regionId;
        [SerializeField] private int _cellX;
        [SerializeField] private int _cellY;

        // 빈 문자열이면 갈린 빈 흙이다.
        [SerializeField] private string _cropId;
        [SerializeField] private int _growthDays;

        // 오늘 물을 줬으면 1, 아니면 0.
        [SerializeField] private int _watered;

        public FarmPlotSaveData()
        {
        }

        public FarmPlotSaveData(string regionId, int cellX, int cellY, string cropId, int growthDays, int watered)
        {
            _regionId = regionId;
            _cellX = cellX;
            _cellY = cellY;
            _cropId = cropId;
            _growthDays = growthDays;
            _watered = watered;
        }

        public string RegionId => _regionId;

        public int CellX => _cellX;

        public int CellY => _cellY;

        public string CropId => _cropId;

        public int GrowthDays => _growthDays;

        public int Watered => _watered;
    }
}
