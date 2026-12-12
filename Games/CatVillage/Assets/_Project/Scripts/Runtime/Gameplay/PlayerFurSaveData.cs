using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>세이브 섹션 "fur" 버전 1 의 내용. 필드 이름이 곧 파일 형식이다. 바꾸려면 섹션 버전을 올린다.</summary>
    [Serializable]
    public sealed class PlayerFurSaveData
    {
        [SerializeField] private string _furId;

        public PlayerFurSaveData()
        {
        }

        public PlayerFurSaveData(string furId)
        {
            _furId = furId;
        }

        /// <summary>고른 털의 id (PlayerFurSettings 의 id).</summary>
        public string FurId => _furId;
    }
}
