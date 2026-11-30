using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "work" 버전 1 의 받는 상자 항목 하나. 아이템 id 마다 하나이고 수는 1 이상이다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class WorkCrateEntrySaveData
    {
        [SerializeField] private string _itemId;
        [SerializeField] private int _count;

        public WorkCrateEntrySaveData()
        {
        }

        public WorkCrateEntrySaveData(string itemId, int count)
        {
            _itemId = itemId;
            _count = count;
        }

        public string ItemId => _itemId;

        public int Count => _count;
    }
}
