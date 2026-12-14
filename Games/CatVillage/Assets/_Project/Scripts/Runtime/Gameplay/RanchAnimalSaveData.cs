using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "ranch" 의 동물 하나: 날짜 셋 (1 부터. 없으면 0). 버전 1 과 2 가 같다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class RanchAnimalSaveData
    {
        // 마지막으로 돌본 날 (아직 산출물로 쓰이지 않은 것).
        [SerializeField] private int _tendedDay;

        // 놓여 있는 산출물이 생긴 날.
        [SerializeField] private int _readyDay;

        // 마지막으로 주운 날.
        [SerializeField] private int _collectedDay;

        public RanchAnimalSaveData()
        {
        }

        public RanchAnimalSaveData(int tendedDay, int readyDay, int collectedDay)
        {
            _tendedDay = tendedDay;
            _readyDay = readyDay;
            _collectedDay = collectedDay;
        }

        public int TendedDay => _tendedDay;

        public int ReadyDay => _readyDay;

        public int CollectedDay => _collectedDay;
    }
}
