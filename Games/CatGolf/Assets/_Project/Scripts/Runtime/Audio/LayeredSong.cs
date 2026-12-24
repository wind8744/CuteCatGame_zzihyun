using System;
using UnityEngine;

namespace CatGames.CatGolf.Audio
{
    /// <summary>층이 둘인 곡: 저음과 화음의 바탕, 그 위의 가락. 두 파일의 표본 수가 같다.</summary>
    [Serializable]
    public struct LayeredSong
    {
        [SerializeField] private AudioClip _low;
        [SerializeField] private AudioClip _top;

        public AudioClip Low => _low;
        public AudioClip Top => _top;
    }
}
