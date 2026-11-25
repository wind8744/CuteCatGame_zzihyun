using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "inventory" 버전 1 의 내용. 칸은 빈 칸까지 전부 번호 순서로 적는다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class InventorySaveData
    {
        [SerializeField] private List<InventorySlotSaveData> _slots = new List<InventorySlotSaveData>();

        // -1 = 고른 칸 없음.
        [SerializeField] private int _selectedIndex = -1;

        public InventorySaveData()
        {
        }

        public InventorySaveData(List<InventorySlotSaveData> slots, int selectedIndex)
        {
            _slots = slots;
            _selectedIndex = selectedIndex;
        }

        public List<InventorySlotSaveData> Slots => _slots;

        public int SelectedIndex => _selectedIndex;
    }
}
