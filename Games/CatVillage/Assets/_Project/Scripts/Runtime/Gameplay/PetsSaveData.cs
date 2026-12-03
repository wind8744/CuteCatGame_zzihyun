using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "pets" 버전 1 의 내용. 함께 다니는 종의 id (없으면 빈 글자)와, 진행이 있거나 친구인 종만 번호 순서로 적는다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class PetsSaveData
    {
        [SerializeField] private string _companionId = "";
        [SerializeField] private List<PetSaveData> _pets = new List<PetSaveData>();

        public PetsSaveData()
        {
        }

        public PetsSaveData(string companionId, List<PetSaveData> pets)
        {
            _companionId = companionId;
            _pets = pets;
        }

        public string CompanionId => _companionId;

        public List<PetSaveData> Pets => _pets;
    }
}
