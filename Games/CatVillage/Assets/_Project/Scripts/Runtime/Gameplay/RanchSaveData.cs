using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "ranch" 버전 1 의 내용. 동물의 순서는 목장 설정의 순서다 (내보낸 뒤에는 끝에만 붙인다).
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class RanchSaveData
    {
        [SerializeField] private List<RanchAnimalSaveData> _animals = new List<RanchAnimalSaveData>();

        public RanchSaveData()
        {
        }

        public RanchSaveData(List<RanchAnimalSaveData> animals)
        {
            _animals = animals;
        }

        public List<RanchAnimalSaveData> Animals => _animals;
    }
}
