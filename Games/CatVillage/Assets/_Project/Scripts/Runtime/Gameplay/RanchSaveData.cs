using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "ranch" 버전 2 의 내용. 동물의 순서는 목장 설정의 순서다 (내보낸 뒤에는 끝에만 붙인다).
    /// 모든 단계의 동물을 적는다: 아직 오지 않은 동물의 기록은 빈 기록이다. 버전 1 은 _level 이 없고 동물이 셋이다 (넓히기가 없던 때).
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class RanchSaveData
    {
        [SerializeField] private List<RanchAnimalSaveData> _animals = new List<RanchAnimalSaveData>();

        // 축사의 단계 (0 이 넓히지 않은 축사). 버전 2 부터 적는다. 없으면 0 으로 읽힌다.
        [SerializeField] private int _level;

        public RanchSaveData()
        {
        }

        public RanchSaveData(List<RanchAnimalSaveData> animals, int level)
        {
            _animals = animals;
            _level = level;
        }

        public List<RanchAnimalSaveData> Animals => _animals;

        public int Level => _level;
    }
}
