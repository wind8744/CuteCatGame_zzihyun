using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "atelier" 버전 1 의 내용: 공방의 단계 (0 은 아직 짓지 않은 것) 와 차 있는 칸을 넣은 순서로. 빈 칸은 적지 않는다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class AtelierSaveData
    {
        [SerializeField] private int _level;
        [SerializeField] private List<AtelierSlotSaveData> _slots = new List<AtelierSlotSaveData>();

        public AtelierSaveData()
        {
        }

        public AtelierSaveData(int level, List<AtelierSlotSaveData> slots)
        {
            _level = level;
            _slots = slots;
        }

        public int Level => _level;

        public List<AtelierSlotSaveData> Slots => _slots;
    }
}
