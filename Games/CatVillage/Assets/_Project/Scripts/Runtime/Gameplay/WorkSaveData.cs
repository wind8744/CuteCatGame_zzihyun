using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "work" 버전 1 의 내용. 일마다의 기록과 받는 상자의 항목.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class WorkSaveData
    {
        [SerializeField] private List<WorkJobSaveData> _jobs = new List<WorkJobSaveData>();
        [SerializeField] private List<WorkCrateEntrySaveData> _crate = new List<WorkCrateEntrySaveData>();

        public WorkSaveData()
        {
        }

        public WorkSaveData(List<WorkJobSaveData> jobs, List<WorkCrateEntrySaveData> crate)
        {
            _jobs = jobs;
            _crate = crate;
        }

        /// <summary>일마다의 기록. 일의 번호 순서다.</summary>
        public List<WorkJobSaveData> Jobs => _jobs;

        /// <summary>받는 상자에 든 것. 처음 넣은 순서다.</summary>
        public List<WorkCrateEntrySaveData> Crate => _crate;
    }
}
