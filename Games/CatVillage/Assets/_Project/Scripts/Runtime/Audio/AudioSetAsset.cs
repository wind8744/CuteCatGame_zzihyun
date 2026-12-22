using System;
using UnityEngine;
using CatGames.Core.Audio;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 이 게임의 효과음과, 무엇이 어떻게 겹치는지의 수치 (M10e §3.5). 에셋 SO_AudioSet_Main 은 VillageAudioBuilder 가 만든다. 값의 원본은 그 빌더의 표다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_AudioSet_New", menuName = "CatGames/CatVillage/Audio Set")]
    public sealed class AudioSetAsset : ScriptableObject
    {
        [Tooltip("Indexed by SoundId.")]
        [SerializeField] private SoundEntry[] _sounds = Array.Empty<SoundEntry>();
        [SerializeField] private ProductSound[] _products = Array.Empty<ProductSound>();

        [Header("Chain (harvest, forage, animal products)")]
        [Tooltip("The next pick within this many real seconds climbs one step.")]
        [SerializeField, Min(0f)] private float _chainSeconds = 1f;

        [Header("Music makes room")]
        [Tooltip("Music scale under a Mid sound (-3 dB).")]
        [SerializeField, Range(0f, 1f)] private float _midDipScale = 0.708f;
        [SerializeField, Min(0f)] private float _midDipSeconds = 0.4f;
        [Tooltip("Music scale under a Big jingle (-8 dB). Holds for the length of the jingle.")]
        [SerializeField, Range(0f, 1f)] private float _bigDipScale = 0.398f;
        [SerializeField, Min(0f)] private float _dipReturnSeconds = 1f;

        [Header("Day")]
        [Tooltip("Entering the game plays the morning jingle only from this minute of the day...")]
        [SerializeField] private int _morningFirstMinute = 360;
        [Tooltip("...to this one.")]
        [SerializeField] private int _morningLastMinute = 390;
        [Tooltip("The morning fades out the lullaby and the summary over this many seconds.")]
        [SerializeField, Min(0f)] private float _jingleCutSeconds = 0.5f;

        public int SoundCount => _sounds.Length;
        public int ProductCount => _products.Length;
        public float ChainSeconds => _chainSeconds;
        public float MidDipScale => _midDipScale;
        public float MidDipSeconds => _midDipSeconds;
        public float BigDipScale => _bigDipScale;
        public float DipReturnSeconds => _dipReturnSeconds;
        public int MorningFirstMinute => _morningFirstMinute;
        public int MorningLastMinute => _morningLastMinute;
        public float JingleCutSeconds => _jingleCutSeconds;

        public SoundEntry Get(SoundId id)
        {
            return _sounds[(int)id];
        }

        public ProductSound GetProduct(int index)
        {
            return _products[index];
        }

        /// <summary>그 산출물을 주울 때의 소리. 표에 없는 산출물이면 false.</summary>
        public bool TryGetProductSound(string itemId, out SoundId sound)
        {
            for (int i = 0; i < _products.Length; i++)
            {
                if (_products[i].Item.Id == itemId)
                {
                    sound = _products[i].Sound;
                    return true;
                }
            }

            sound = default;
            return false;
        }

        /// <summary>처음 트는 순간의 할당을 미리 치른다.</summary>
        public void Prepare(SoundPlayer player)
        {
            for (int i = 0; i < _sounds.Length; i++)
            {
                for (int step = 0; step < _sounds[i].CueCount; step++)
                {
                    player.Prepare(_sounds[i].GetCue(step));
                }
            }
        }
    }
}
