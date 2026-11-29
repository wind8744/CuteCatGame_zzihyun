using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "quest" 버전 1 의 내용. 줄을 아이템 id 로 가리킨다 (나란한 목록 둘: id 와 그 줄에 낸 수).
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class QuestSaveData
    {
        [SerializeField] private List<string> _itemIds = new List<string>();
        [SerializeField] private List<int> _counts = new List<int>();

        // 지금까지 낸 재화.
        [SerializeField] private int _coins;

        // 완수한 날짜 (1 부터). 아직이면 0.
        [SerializeField] private int _completedDay;

        public QuestSaveData()
        {
        }

        public QuestSaveData(List<string> itemIds, List<int> counts, int coins, int completedDay)
        {
            _itemIds = itemIds;
            _counts = counts;
            _coins = coins;
            _completedDay = completedDay;
        }

        public List<string> ItemIds => _itemIds;

        public List<int> Counts => _counts;

        public int Coins => _coins;

        public int CompletedDay => _completedDay;
    }
}
