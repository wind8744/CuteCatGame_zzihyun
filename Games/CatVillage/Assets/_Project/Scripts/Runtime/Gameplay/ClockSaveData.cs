using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "clock" 버전 2 의 내용. 필드 이름이 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// 버전 1 에는 _awayAnchorUnix 가 없어 0 으로 읽힌다. 0 은 "없음"이고 그때 틈의 기준은 엔벨로프의 저장 시각이다 (버전 1 의 뜻 그대로).
    /// </summary>
    [Serializable]
    public sealed class ClockSaveData
    {
        [SerializeField] private int _day;
        [SerializeField] private int _minuteOfDay;

        // 틈("그동안")의 기준 시각 (UTC 유닉스 초) = 마지막으로 본 시각 − 아직 넘기지 않은 날 × 하루. AwayTracker.AnchorUnix 가 만든다.
        [SerializeField] private long _awayAnchorUnix;

        public ClockSaveData()
        {
        }

        public ClockSaveData(int day, int minuteOfDay, long awayAnchorUnix)
        {
            _day = day;
            _minuteOfDay = minuteOfDay;
            _awayAnchorUnix = awayAnchorUnix;
        }

        public int Day => _day;

        public int MinuteOfDay => _minuteOfDay;

        public long AwayAnchorUnix => _awayAnchorUnix;
    }
}
