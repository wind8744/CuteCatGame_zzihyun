using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "forage" 버전 1 의 내용. 한 번이라도 주운 자리를 처음 주운 순서로 적는다.
    /// 오늘 무엇이 났는지는 적지 않는다 (날짜에서 나온다). 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class ForageSaveData
    {
        [SerializeField] private List<ForageSpotSaveData> _spots = new List<ForageSpotSaveData>();

        public ForageSaveData()
        {
        }

        public ForageSaveData(List<ForageSpotSaveData> spots)
        {
            _spots = spots;
        }

        public List<ForageSpotSaveData> Spots => _spots;
    }
}
