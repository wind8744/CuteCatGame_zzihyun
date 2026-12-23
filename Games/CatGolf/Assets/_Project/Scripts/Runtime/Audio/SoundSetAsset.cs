using System;
using UnityEngine;
using CatGames.Cats;
using CatGames.Core.Audio;

namespace CatGames.CatGolf.Audio
{
    /// <summary>
    /// 이 게임의 효과음과 곡, 내 고양이의 목소리, 그리고 무엇이 얼마나 크게 나는지의 수치 (`SO_SoundSet_Main`).
    /// 소리와 그 음량은 소리 표(sounds.json)에서 빌더가 채운다. 아래의 수치는 같은 폴더의 README 가 정한 섞는 법이다.
    /// </summary>
    public sealed class SoundSetAsset : ScriptableObject
    {
        // GolfSoundId 의 번호 순서
        [SerializeField] private SoundCue[] _cues = Array.Empty<SoundCue>();
        [SerializeField] private CatVoice _heroVoice;

        [Header("Music: two layers of one song")]
        [SerializeField] private AudioClip _musicLow;
        [SerializeField] private AudioClip _musicTop;
        [Range(0f, 1f)]
        [SerializeField] private float _musicVolume = 0.42f;
        [SerializeField] private float _musicFadeSeconds = 0.6f;
        [Tooltip("The tune leaves this fast when the pounce slows the screen, and comes back this slowly.")]
        [SerializeField] private float _musicSlowSeconds = 0.12f;
        [SerializeField] private float _musicReturnSeconds = 0.4f;
        [SerializeField] private float _pausedMusicScale = 0.35f;

        [Header("The rolling ball")]
        [SerializeField] private float _rollPitchSpeed = 4f;
        [SerializeField] private float _rollLeastPitch = 0.6f;
        [SerializeField] private float _rollMostPitch = 1.3f;
        [SerializeField] private float _rollFullSpeed = 7.4f;
        [SerializeField] private float _rollVolumePower = 0.7f;
        [Tooltip("In slow motion the ball sounds as if it rolled this many times as fast.")]
        [SerializeField] private float _slowRollScale = 0.45f;
        [SerializeField] private float _rollStopSeconds = 0.08f;
        [SerializeField] private float _floorChangeSeconds = 0.05f;
        [Tooltip("The speeds of the three bell loops.")]
        [SerializeField] private float _bellSlowSpeed = 1.4f;
        [SerializeField] private float _bellMidSpeed = 3.4f;
        [SerializeField] private float _bellFastSpeed = 6.2f;

        [Header("Taps")]
        [SerializeField] private float _midTapStrength = 0.34f;
        [SerializeField] private float _hardTapStrength = 0.72f;
        [SerializeField] private float _tickPitchRise = 0.35f;
        [Tooltip("A bump at this speed is as loud as it gets.")]
        [SerializeField] private float _fullBumpSpeed = 6f;
        [SerializeField] private float _leastBumpVolume = 0.25f;

        [Header("Pounce")]
        [SerializeField] private float _purrInSeconds = 0.15f;
        [SerializeField] private float _purrOutSeconds = 0.12f;
        [SerializeField] private float _purrRestVolume = 0.7f;
        [SerializeField] private float _purrHeldScale = 1.4f;
        [Tooltip("The cat calls out once in this many pounces.")]
        [SerializeField] private int _voiceEvery = 3;
        [SerializeField] private float _voiceVolume = 0.6f;

        [Header("Hole out")]
        [SerializeField] private float _jingleDelay = 0.25f;
        [SerializeField] private float _jingleDip = 0.35f;
        [SerializeField] private float _jingleDipHold = 1.6f;
        [SerializeField] private float _jingleDipReturn = 0.8f;

        [Header("Mochi")]
        [SerializeField] private float _bellyHitVolume = 0.6f;
        [SerializeField] private float _sleepTalkDelay = 0.5f;
        [SerializeField] private int _sleepTalkEvery = 3;

        public CatVoice HeroVoice => _heroVoice;
        public AudioClip MusicLow => _musicLow;
        public AudioClip MusicTop => _musicTop;
        public float MusicVolume => _musicVolume;
        public float MusicFadeSeconds => _musicFadeSeconds;
        public float MusicSlowSeconds => _musicSlowSeconds;
        public float MusicReturnSeconds => _musicReturnSeconds;
        public float PausedMusicScale => _pausedMusicScale;
        public float SlowRollScale => _slowRollScale;
        public float RollStopSeconds => _rollStopSeconds;
        public float FloorChangeSeconds => _floorChangeSeconds;
        public float PurrInSeconds => _purrInSeconds;
        public float PurrOutSeconds => _purrOutSeconds;
        public float PurrRestVolume => _purrRestVolume;
        public float PurrHeldVolume => _purrRestVolume * _purrHeldScale;
        public int VoiceEvery => _voiceEvery;
        public float VoiceVolume => _voiceVolume;
        public float JingleDelay => _jingleDelay;
        public float JingleDip => _jingleDip;
        public float JingleDipHold => _jingleDipHold;
        public float JingleDipReturn => _jingleDipReturn;
        public float BellyHitVolume => _bellyHitVolume;
        public float SleepTalkDelay => _sleepTalkDelay;
        public int SleepTalkEvery => _sleepTalkEvery;

        public SoundCue Get(GolfSoundId id)
        {
            return _cues[(int)id];
        }

        /// <summary>처음 트는 순간의 할당을 미리 치른다.</summary>
        public void Prepare(SoundPlayer player)
        {
            foreach (SoundCue cue in _cues) player.Prepare(cue);
            _heroVoice.Prepare(player);
        }

        /// <summary>톡의 세기(0..1)에 맞는 소리.</summary>
        public GolfSoundId TapOf(float strength)
        {
            if (strength < _midTapStrength) return GolfSoundId.TapSoft;
            return strength < _hardTapStrength ? GolfSoundId.TapMid : GolfSoundId.TapHard;
        }

        /// <summary>당기는 동안의 똑딱이 세질수록 높아진다.</summary>
        public float TickPitchOf(float strength)
        {
            return 1f + _tickPitchRise * strength;
        }

        /// <summary>바닥을 구르는 소리의 높이.</summary>
        public float RollPitchOf(float speed)
        {
            return Mathf.Clamp(speed / _rollPitchSpeed, _rollLeastPitch, _rollMostPitch);
        }

        /// <summary>바닥을 구르는 소리의 크기.</summary>
        public float RollVolumeOf(float speed)
        {
            return Mathf.Pow(Mathf.Clamp01(speed / _rollFullSpeed), _rollVolumePower);
        }

        /// <summary>방울 고리 셋의 크기. 이웃한 둘을 제곱근으로 섞어, 어느 빠르기에서나 전체가 같은 크기다.</summary>
        public Vector3 BellMixOf(float speed)
        {
            if (speed <= _bellSlowSpeed) return new Vector3(1f, 0f, 0f);
            if (speed >= _bellFastSpeed) return new Vector3(0f, 0f, 1f);
            bool isLow = speed < _bellMidSpeed;
            float t = isLow ? Mathf.InverseLerp(_bellSlowSpeed, _bellMidSpeed, speed) : Mathf.InverseLerp(_bellMidSpeed, _bellFastSpeed, speed);
            float from = Mathf.Sqrt(1f - t);
            float to = Mathf.Sqrt(t);
            return isLow ? new Vector3(from, to, 0f) : new Vector3(0f, from, to);
        }

        /// <summary>부딪친 빠르기에 맞는 크기.</summary>
        public float BumpVolumeOf(float speed)
        {
            return Mathf.Lerp(_leastBumpVolume, 1f, speed / _fullBumpSpeed);
        }
    }
}
