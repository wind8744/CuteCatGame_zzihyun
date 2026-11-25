using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "economy" 버전 1 의 내용. 재화와, 출하 상자의 항목을 처음 넣은 순서로 적는다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class EconomySaveData
    {
        [SerializeField] private int _coins;
        [SerializeField] private List<ShipmentEntrySaveData> _bin = new List<ShipmentEntrySaveData>();

        public EconomySaveData()
        {
        }

        public EconomySaveData(int coins, List<ShipmentEntrySaveData> bin)
        {
            _coins = coins;
            _bin = bin;
        }

        public int Coins => _coins;

        /// <summary>출하 상자에 든 것. 다음 하루의 끝에 팔린다.</summary>
        public List<ShipmentEntrySaveData> Bin => _bin;
    }
}
