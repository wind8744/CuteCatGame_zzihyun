using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "almanac" 버전 1 의 내용. 얻은 아이템의 id 와 알아낸 선물의 쌍을 기록한 순서로 적는다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class AlmanacSaveData
    {
        [SerializeField] private List<string> _items = new List<string>();
        [SerializeField] private List<AlmanacGiftSaveData> _gifts = new List<AlmanacGiftSaveData>();

        public AlmanacSaveData()
        {
        }

        /// <summary>받은 그대로 넣는다. 검증은 코덱이 한다.</summary>
        public AlmanacSaveData(List<string> items, List<AlmanacGiftSaveData> gifts)
        {
            _items = items;
            _gifts = gifts;
        }

        public List<string> Items => _items;

        public List<AlmanacGiftSaveData> Gifts => _gifts;
    }
}
