using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>세이브 섹션 "world" 버전 1 의 내용. 필드 이름이 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.</summary>
    [Serializable]
    public sealed class WorldSaveData
    {
        [SerializeField] private string _regionId;
        [SerializeField] private int _cellX;
        [SerializeField] private int _cellY;

        public WorldSaveData()
        {
        }

        public WorldSaveData(string regionId, int cellX, int cellY)
        {
            _regionId = regionId;
            _cellX = cellX;
            _cellY = cellY;
        }

        public string RegionId => _regionId;

        public int CellX => _cellX;

        public int CellY => _cellY;
    }
}
