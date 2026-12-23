using System;
using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatVillage.Audio
{
    /// <summary>마을에서 말하는 고양이 하나: 공통 목소리와 말수.</summary>
    [Serializable]
    public struct CatVoiceEntry
    {
        [SerializeField] private string _id;
        [SerializeField] private CatVoice _voice;
        [Tooltip("Chance to answer when talked to, and to greet when the player comes near. Kkami answers half the time.")]
        [SerializeField, Range(0f, 1f)] private float _talkChance;

        /// <summary>고양이의 코드 이름.</summary>
        public string Id => _id;

        public CatVoice Voice => _voice;

        /// <summary>말을 걸거나 가까이 왔을 때 소리를 낼 확률. 선물에는 늘 답한다.</summary>
        public float TalkChance => _talkChance;
    }
}
