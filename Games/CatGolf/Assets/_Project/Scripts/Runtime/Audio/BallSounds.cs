using System;
using UnityEngine;

namespace CatGames.CatGolf.Audio
{
    /// <summary>공 하나의 소리: 구르는 동안 바닥 위에 얹는 고리와 컵에 떨어지는 소리. 방울공의 고리는 셋이라 SoundSetAsset.BellMixOf 로 따로 섞는다.</summary>
    [Serializable]
    public struct BallSounds
    {
        [SerializeField] private GolfSoundId _loop;
        [SerializeField] private GolfSoundId _cup;
        [Tooltip("The loop has a tune, so it must not go up and down with the speed.")]
        [SerializeField] private bool _keepsPitch;

        public BallSounds(GolfSoundId loop, GolfSoundId cup, bool keepsPitch = false)
        {
            _loop = loop;
            _cup = cup;
            _keepsPitch = keepsPitch;
        }

        public GolfSoundId Loop => _loop;
        public GolfSoundId Cup => _cup;

        /// <summary>음이 있는 고리라 빠르기를 따라 높이를 바꾸지 않는다.</summary>
        public bool KeepsPitch => _keepsPitch;
    }
}
