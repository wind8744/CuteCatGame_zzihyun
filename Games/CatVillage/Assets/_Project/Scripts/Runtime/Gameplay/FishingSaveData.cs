using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "fishing" 버전 1 의 내용. 하루의 끝에 지우지 않는다: 날짜가 오늘과 다르면 오늘 잡은 수는 0 이다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class FishingSaveData
    {
        // 마지막으로 잡은 날짜 (1 부터). 0 은 없음.
        [SerializeField] private int _day;

        // 그날 잡은 수.
        [SerializeField] private int _count;

        public FishingSaveData()
        {
        }

        public FishingSaveData(int day, int count)
        {
            _day = day;
            _count = count;
        }

        public int Day => _day;

        public int Count => _count;
    }
}
