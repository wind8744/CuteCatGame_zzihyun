using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "residents" 버전 1 의 내용. 씬의 주민을 0점인 주민까지 전부 번호 순서로 적는다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class ResidentsSaveData
    {
        [SerializeField] private List<ResidentSaveData> _residents = new List<ResidentSaveData>();

        public ResidentsSaveData()
        {
        }

        public ResidentsSaveData(List<ResidentSaveData> residents)
        {
            _residents = residents;
        }

        public List<ResidentSaveData> Residents => _residents;
    }
}
