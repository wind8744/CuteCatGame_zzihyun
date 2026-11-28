using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "forage" 버전 1 의 기록 하나: 한 번이라도 주운 자리와 마지막으로 주운 날짜.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class ForageSpotSaveData
    {
        [SerializeField] private string _regionId;
        [SerializeField] private int _cellX;
        [SerializeField] private int _cellY;

        // 마지막으로 주운 날짜 (1 부터).
        [SerializeField] private int _pickedDay;

        public ForageSpotSaveData()
        {
        }

        public ForageSpotSaveData(string regionId, int cellX, int cellY, int pickedDay)
        {
            _regionId = regionId;
            _cellX = cellX;
            _cellY = cellY;
            _pickedDay = pickedDay;
        }

        public string RegionId => _regionId;

        public int CellX => _cellX;

        public int CellY => _cellY;

        public int PickedDay => _pickedDay;
    }
}
