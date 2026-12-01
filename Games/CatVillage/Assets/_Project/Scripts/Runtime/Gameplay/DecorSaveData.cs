using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "decor" 버전 1 의 내용. 집의 단계와, 놓인 조각을 놓은 순서로 적는다.
    /// 필드 이름과 선언 순서가 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.
    /// </summary>
    [Serializable]
    public sealed class DecorSaveData
    {
        [SerializeField] private int _homeLevel;
        [SerializeField] private List<DecorPieceSaveData> _pieces = new List<DecorPieceSaveData>();

        public DecorSaveData()
        {
        }

        public DecorSaveData(int homeLevel, List<DecorPieceSaveData> pieces)
        {
            _homeLevel = homeLevel;
            _pieces = pieces;
        }

        /// <summary>집의 단계. 0 이 처음 집, 1 이 넓힌 집이다.</summary>
        public int HomeLevel => _homeLevel;

        public List<DecorPieceSaveData> Pieces => _pieces;
    }
}
