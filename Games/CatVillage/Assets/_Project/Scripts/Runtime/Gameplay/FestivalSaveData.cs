using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "festival" 버전 1 의 내용. 가진 표와 마지막 출품의 날·점수다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class FestivalSaveData
    {
        [SerializeField] private int _tickets;

        // 마지막으로 출품한 날 (1 부터). 없으면 0.
        [SerializeField] private int _entryDay;

        [SerializeField] private int _entryScore;

        public FestivalSaveData()
        {
        }

        /// <summary>받은 그대로 넣는다. 검증은 코덱이 한다.</summary>
        public FestivalSaveData(int tickets, int entryDay, int entryScore)
        {
            _tickets = tickets;
            _entryDay = entryDay;
            _entryScore = entryScore;
        }

        public int Tickets => _tickets;

        public int EntryDay => _entryDay;

        public int EntryScore => _entryScore;
    }
}
