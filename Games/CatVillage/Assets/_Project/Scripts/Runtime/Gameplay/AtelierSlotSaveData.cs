using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "atelier" 버전 1 의 차 있는 칸 하나: 설비의 id, 만드는 아이템의 id, 다 되는 날 (1 부터).
    /// 다 됐는가는 적지 않는다 (그 날이 오늘 이하인가로 계산한다). 필드 이름에 "_id" 를 쓰지 않는다 (섹션의 수를 세는 테스트가 그 글자를 센다).
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class AtelierSlotSaveData
    {
        [SerializeField] private string _stationId;
        [SerializeField] private string _itemId;
        [SerializeField] private int _readyDay;

        public AtelierSlotSaveData()
        {
        }

        public AtelierSlotSaveData(string stationId, string itemId, int readyDay)
        {
            _stationId = stationId;
            _itemId = itemId;
            _readyDay = readyDay;
        }

        public string StationId => _stationId;

        public string ItemId => _itemId;

        public int ReadyDay => _readyDay;
    }
}
