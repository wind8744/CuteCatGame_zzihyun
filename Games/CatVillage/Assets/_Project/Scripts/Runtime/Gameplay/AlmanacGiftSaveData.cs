using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "almanac" 버전 1 의 알아낸 선물 하나: 주민과 아이템의 id.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class AlmanacGiftSaveData
    {
        [SerializeField] private string _residentId = "";
        [SerializeField] private string _itemId = "";

        public AlmanacGiftSaveData()
        {
        }

        /// <summary>받은 그대로 넣는다. 검증은 코덱이 한다.</summary>
        public AlmanacGiftSaveData(string residentId, string itemId)
        {
            _residentId = residentId;
            _itemId = itemId;
        }

        public string ResidentId => _residentId;

        public string ItemId => _itemId;
    }
}
