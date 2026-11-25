using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "farm" 버전 1 의 내용. 기록이 있는 칸을 만들어진 순서로 적는다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class FarmSaveData
    {
        [SerializeField] private List<FarmPlotSaveData> _plots = new List<FarmPlotSaveData>();
        [SerializeField] private int _harvestedToday;

        public FarmSaveData()
        {
        }

        public FarmSaveData(List<FarmPlotSaveData> plots, int harvestedToday)
        {
            _plots = plots;
            _harvestedToday = harvestedToday;
        }

        public List<FarmPlotSaveData> Plots => _plots;

        /// <summary>그날 수확한 아이템 수.</summary>
        public int HarvestedToday => _harvestedToday;
    }
}
