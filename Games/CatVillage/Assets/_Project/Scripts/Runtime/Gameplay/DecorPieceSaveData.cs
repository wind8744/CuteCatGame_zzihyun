using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "decor" 버전 1 의 조각 하나. 길을 막는가는 적지 않는다 (아이템에서 나온다).
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class DecorPieceSaveData
    {
        [SerializeField] private string _itemId;
        [SerializeField] private int _cellX;
        [SerializeField] private int _cellY;

        public DecorPieceSaveData()
        {
        }

        public DecorPieceSaveData(string itemId, int cellX, int cellY)
        {
            _itemId = itemId;
            _cellX = cellX;
            _cellY = cellY;
        }

        public string ItemId => _itemId;

        public int CellX => _cellX;

        public int CellY => _cellY;
    }
}
