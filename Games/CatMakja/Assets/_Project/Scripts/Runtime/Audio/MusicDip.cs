using System;
using UnityEngine;
using CatGames.Core.Audio;

namespace CatGames.CatMakja.Audio
{
    /// <summary>큰 소리에 음악이 물러나는 모양: 얼마나 낮게, 얼마나 머물고, 얼마 만에 돌아오는가.</summary>
    [Serializable]
    public struct MusicDip
    {
        [SerializeField] private float _scale;
        [SerializeField] private float _holdSeconds;
        [SerializeField] private float _returnSeconds;

        public MusicDip(float scale, float holdSeconds, float returnSeconds)
        {
            _scale = scale;
            _holdSeconds = holdSeconds;
            _returnSeconds = returnSeconds;
        }

        public void Apply(SoundPlayer player)
        {
            player.DipMusic(_scale, _holdSeconds, _returnSeconds);
        }
    }
}
