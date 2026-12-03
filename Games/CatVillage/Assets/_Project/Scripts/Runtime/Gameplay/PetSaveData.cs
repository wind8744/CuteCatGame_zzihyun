using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "pets" 버전 1 의 종 하나. 위치는 적지 않는다 (들어설 때마다 정한다).
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class PetSaveData
    {
        [SerializeField] private string _petId = "";
        [SerializeField] private int _tameCount;

        // 0 = 없음 (친구가 아니다, 먹인 적이 없다). 날짜는 1 부터다.
        [SerializeField] private int _friendDay;
        [SerializeField] private int _bond;
        [SerializeField] private int _lastFedDay;

        public PetSaveData()
        {
        }

        public PetSaveData(string petId, int tameCount, int friendDay, int bond, int lastFedDay)
        {
            _petId = petId;
            _tameCount = tameCount;
            _friendDay = friendDay;
            _bond = bond;
            _lastFedDay = lastFedDay;
        }

        public string PetId => _petId;

        public int TameCount => _tameCount;

        public int FriendDay => _friendDay;

        public int Bond => _bond;

        public int LastFedDay => _lastFedDay;
    }
}
