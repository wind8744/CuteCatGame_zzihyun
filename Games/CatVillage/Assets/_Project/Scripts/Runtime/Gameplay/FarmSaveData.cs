using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "farm" 버전 2 의 내용. 기록이 있는 칸을 만들어진 순서로 적고, 밭의 단계를 적는다.
    /// 버전 1 에는 단계가 없었다 (읽으면 0 이고, 0 은 넓히지 않은 처음의 밭이다).
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class FarmSaveData
    {
        [SerializeField] private List<FarmPlotSaveData> _plots = new List<FarmPlotSaveData>();
        [SerializeField] private int _harvestedToday;

        // 밭의 단계 (버전 2 부터). 0 은 넓히지 않은 밭이다.
        [SerializeField] private int _level;

        public FarmSaveData()
        {
        }

        public FarmSaveData(List<FarmPlotSaveData> plots, int harvestedToday)
            : this(plots, harvestedToday, 0)
        {
        }

        public FarmSaveData(List<FarmPlotSaveData> plots, int harvestedToday, int level)
        {
            _plots = plots;
            _harvestedToday = harvestedToday;
            _level = level;
        }

        public List<FarmPlotSaveData> Plots => _plots;

        /// <summary>그날 수확한 아이템 수.</summary>
        public int HarvestedToday => _harvestedToday;

        /// <summary>밭의 단계. 넓히지 않았으면 0 이다.</summary>
        public int Level => _level;
    }
}
