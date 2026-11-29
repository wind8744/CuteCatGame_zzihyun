using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "cooking" 버전 1 의 내용. 하루의 끝에 지우지 않는다: 날짜가 오늘과 다르면 먹지 않은 것이다.
    /// 필드 이름이 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class CookingSaveData
    {
        // 마지막으로 요리를 먹은 날짜 (1 부터). 0 은 없음.
        [SerializeField] private int _fedDay;

        public CookingSaveData()
        {
        }

        public CookingSaveData(int fedDay)
        {
            _fedDay = fedDay;
        }

        public int FedDay => _fedDay;
    }
}
