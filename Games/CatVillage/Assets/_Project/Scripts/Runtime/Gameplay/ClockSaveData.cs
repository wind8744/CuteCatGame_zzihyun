using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>세이브 섹션 "clock" 버전 1 의 내용. 필드 이름이 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.</summary>
    [Serializable]
    public sealed class ClockSaveData
    {
        [SerializeField] private int _day;
        [SerializeField] private int _minuteOfDay;

        public ClockSaveData()
        {
        }

        public ClockSaveData(int day, int minuteOfDay)
        {
            _day = day;
            _minuteOfDay = minuteOfDay;
        }

        public int Day => _day;

        public int MinuteOfDay => _minuteOfDay;
    }
}
