using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "work" 버전 1 의 일 하나. 일은 id 로 가리킨다 (번호가 아니다). 맡은 주민이 없으면 주민의 id 가 빈 글자다. 날짜는 1 부터고 0 은 없음이다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class WorkJobSaveData
    {
        [SerializeField] private string _jobId;
        [SerializeField] private string _residentId;

        // 마지막으로 일한 날.
        [SerializeField] private int _workedDay;

        // 마지막으로 재화가 모자라 쉰 날.
        [SerializeField] private int _unpaidDay;

        public WorkJobSaveData()
        {
        }

        public WorkJobSaveData(string jobId, string residentId, int workedDay, int unpaidDay)
        {
            _jobId = jobId;
            _residentId = residentId;
            _workedDay = workedDay;
            _unpaidDay = unpaidDay;
        }

        public string JobId => _jobId;

        public string ResidentId => _residentId;

        public int WorkedDay => _workedDay;

        public int UnpaidDay => _unpaidDay;
    }
}
