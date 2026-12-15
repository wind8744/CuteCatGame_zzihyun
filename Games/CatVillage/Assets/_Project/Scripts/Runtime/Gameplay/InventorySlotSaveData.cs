using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "inventory" 의 칸 하나 (버전 1 부터 3 까지 모양이 같다). 목록 안의 위치가 곧 칸 번호다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class InventorySlotSaveData
    {
        // 빈 문자열이면 빈 칸이다. 그때 수량은 0 이다.
        [SerializeField] private string _itemId;
        [SerializeField] private int _count;

        public InventorySlotSaveData()
        {
        }

        public InventorySlotSaveData(string itemId, int count)
        {
            _itemId = itemId;
            _count = count;
        }

        public string ItemId => _itemId;

        public int Count => _count;
    }
}
