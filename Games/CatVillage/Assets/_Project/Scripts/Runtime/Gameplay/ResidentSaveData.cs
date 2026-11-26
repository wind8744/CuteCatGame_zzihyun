using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "residents" 버전 1 의 주민 하나. 위치와 시간대는 적지 않는다 (시각과 일과에서 정해진다).
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class ResidentSaveData
    {
        [SerializeField] private string _id;
        [SerializeField] private int _points;

        // 0 = 받은 적 없음. 날짜는 1 부터다.
        [SerializeField] private int _lastTalkDay;
        [SerializeField] private int _lastGiftDay;

        public ResidentSaveData()
        {
        }

        public ResidentSaveData(string id, int points, int lastTalkDay, int lastGiftDay)
        {
            _id = id;
            _points = points;
            _lastTalkDay = lastTalkDay;
            _lastGiftDay = lastGiftDay;
        }

        public string Id => _id;

        public int Points => _points;

        public int LastTalkDay => _lastTalkDay;

        public int LastGiftDay => _lastGiftDay;
    }
}
