using System;
using UnityEngine;
using CatGames.Core.Audio;

namespace CatGames.CatVillage.Audio
{
    /// <summary>효과음 하나의 값: 층과 진동과 소리. 소리가 여럿이면 이어 하기의 칸이다 (첫 칸부터 한 칸씩 오른다. 칸마다 파일이 다르다).</summary>
    [Serializable]
    public sealed class SoundEntry
    {
        [SerializeField] private SoundTier _tier = SoundTier.Small;
        [Tooltip("Plays on top of whatever else sounds in the same frame (a small sparkle).")]
        [SerializeField] private bool _isExtra;
        [Tooltip("Fades out the day jingles that are still playing (the morning).")]
        [SerializeField] private bool _endsDayJingles;
        [Tooltip("Independent of the tier: a quiet sound can still be felt (a fish biting).")]
        [SerializeField] private SoundVibration _vibration;
        [SerializeField] private SoundCue[] _cues = Array.Empty<SoundCue>();

        /// <summary>크기 층. 같은 프레임에 겹치면 높은 층 하나만 난다.</summary>
        public SoundTier Tier => _tier;

        /// <summary>true 면 겹침에서 빠져 다른 소리에 덧붙는다 (도감의 반짝).</summary>
        public bool IsExtra => _isExtra;

        /// <summary>true 면 아직 나고 있는 하루 징글을 줄여 끊는다 (아침). 정산은 자장가 위에 얹힌다: 둘 다 C 5음이고, 기다리면 창과 어긋난다.</summary>
        public bool EndsDayJingles => _endsDayJingles;

        /// <summary>함께 오는 진동. 층과 따로다: 크기는 얼마나 자주 나는가를, 진동은 손이 알아야 하는가를 따른다.</summary>
        public SoundVibration Vibration => _vibration;

        /// <summary>칸의 수. 1 이면 이어 하기가 아니다.</summary>
        public int CueCount => _cues.Length;

        public SoundCue GetCue(int index)
        {
            return _cues[index];
        }
    }
}
