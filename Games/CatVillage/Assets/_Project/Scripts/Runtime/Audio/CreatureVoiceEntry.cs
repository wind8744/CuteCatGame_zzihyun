using System;
using UnityEngine;

namespace CatGames.CatVillage.Audio
{
    /// <summary>동물이나 펫 한 종의 목소리. 동물은 기분을 가르지 않아 네 칸이 같은 소리다.</summary>
    [Serializable]
    public struct CreatureVoiceEntry
    {
        [SerializeField] private string _id;
        [SerializeField] private SoundId _happy;
        [Tooltip("Wants food.")]
        [SerializeField] private SoundId _beg;
        [SerializeField] private SoundId _sulk;
        [Tooltip("Hmph: will not eat that.")]
        [SerializeField] private SoundId _huff;

        /// <summary>종의 id.</summary>
        public string Id => _id;

        public SoundId Happy => _happy;

        /// <summary>먹이를 조른다.</summary>
        public SoundId Beg => _beg;

        /// <summary>삐쳤다.</summary>
        public SoundId Sulk => _sulk;

        /// <summary>"흥". 그건 안 먹는다.</summary>
        public SoundId Huff => _huff;
    }
}
