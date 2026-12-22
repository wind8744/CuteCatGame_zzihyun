using System;
using UnityEngine;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Audio
{
    /// <summary>동물의 산출물 하나를 주울 때의 소리.</summary>
    [Serializable]
    public struct ProductSound
    {
        [SerializeField] private ItemDefinition _item;
        [SerializeField] private SoundId _sound;

        public ItemDefinition Item => _item;

        public SoundId Sound => _sound;
    }
}
