using System;
using UnityEngine;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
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

        [Header("What each course and each ball sounds like")]
        [Tooltip("Living room, backyard, alley, lawn.")]
        [SerializeField] private CourseSounds[] _courses =
        {
            new CourseSounds(GolfSoundId.WallBounce, GolfSoundId.WallBounce, GolfSoundId.BooksBounce, GolfSoundId.RollWood, GolfSoundId.StepWood),
            new CourseSounds(GolfSoundId.FenceBounce, GolfSoundId.HedgeBounce, GolfSoundId.BrickBounce, GolfSoundId.RollGrass, GolfSoundId.StepGrass),
            new CourseSounds(GolfSoundId.StoneBounce, GolfSoundId.StoneBounce, GolfSoundId.BrickBounce, GolfSoundId.RollAsphalt, GolfSoundId.StepStone),
            new CourseSounds(GolfSoundId.HedgeBounce, GolfSoundId.StoneBounce, GolfSoundId.LogBounce, GolfSoundId.RollGrass, GolfSoundId.StepGrass),
        };
        [Tooltip("In the order of BallKind.")]
        [SerializeField] private BallSounds[] _balls =
        {
            new BallSounds(GolfSoundId.BellMid, GolfSoundId.CupIn, true),
            new BallSounds(GolfSoundId.BallYarn, GolfSoundId.CupSoft),
            new BallSounds(GolfSoundId.BallPingPong, GolfSoundId.CupHard),
            new BallSounds(GolfSoundId.BallWalnut, GolfSoundId.CupHard),
            new BallSounds(GolfSoundId.BallTomato, GolfSoundId.CupSoft),
            new BallSounds(GolfSoundId.BallFoil, GolfSoundId.CupTin),
            new BallSounds(GolfSoundId.BallMouse, GolfSoundId.CupSoft),
            new BallSounds(GolfSoundId.BallBottleCap, GolfSoundId.CupTin),
            new BallSounds(GolfSoundId.BallAcorn, GolfSoundId.CupHard),
            new BallSounds(GolfSoundId.BallSnowball, GolfSoundId.CupSoft),
            new BallSounds(GolfSoundId.BallGolf, GolfSoundId.CupHard),
            new BallSounds(GolfSoundId.BallMoon, GolfSoundId.CupIn, true),
        };

        [Header("Music: two layers of one song")]
        [Tooltip("Waits as the low layer. The tune comes in when the player taps.")]
        [SerializeField] private LayeredSong _endingSong;
        [SerializeField] private AudioClip _creditsSong;
        [Tooltip("In the order of StoryPage.")]
        [SerializeField] private AudioClip[] _storySongs = Array.Empty<AudioClip>();
        [Range(0f, 1f)]
        [SerializeField] private float _musicVolume = 0.42f;
        [SerializeField] private float _musicFadeSeconds = 0.6f;
        [Tooltip("The tune leaves this fast when the pounce slows the screen, and comes back this slowly.")]
        [SerializeField] private float _musicSlowSeconds = 0.12f;
        [SerializeField] private float _musicReturnSeconds = 0.4f;
        [SerializeField] private float _pausedMusicScale = 0.35f;
        [SerializeField] private float _endingFadeSeconds = 1.5f;
        [SerializeField] private float _endingTuneSeconds = 0.5f;
        [SerializeField] private float _creditsFadeSeconds = 1.2f;

        [Header("Story pictures")]
        [SerializeField] private float _storyFadeSeconds = 0.3f;
        [SerializeField] private float _storySoundDelay = 0.15f;
        [SerializeField] private float _storyStopSeconds = 0.2f;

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
        [Tooltip("The other balls have one loop, made at this speed.")]
        [SerializeField] private float _ballPitchSpeed = 3.4f;
        [SerializeField] private float _ballLeastPitch = 0.75f;
        [SerializeField] private float _ballMostPitch = 1.25f;
        [Tooltip("Slower than this and the ball's own sound dies away.")]
        [SerializeField] private float _ballFullSpeed = 0.9f;

        [Header("The running cat")]
        [Tooltip("One step in this many units.")]
        [SerializeField] private float _stepLength = 1f;
        [Tooltip("No steps for this long after anything else happened.")]
        [SerializeField] private float _stepQuietSeconds = 0.2f;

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
        [SerializeField] private float _courseDipHold = 2.2f;

        [Header("News")]
        [SerializeField] private float _newsDip = 0.6f;
        [SerializeField] private float _newsDipHold = 0.8f;
        [SerializeField] private float _newsDipReturn = 0.5f;

        [Header("Mochi")]
        [SerializeField] private float _bellyHitVolume = 0.6f;
        [SerializeField] private float _sleepTalkDelay = 0.5f;
        [SerializeField] private int _sleepTalkEvery = 3;

        [Header("Things in the room")]
        [Tooltip("The ball leaves the water this long after the splash. The same as in BallView.")]
        [SerializeField] private float _waterBackDelay = 0.25f;
        [Tooltip("The rules carry the ball from box to box at once. It is heard inside for this long.")]
        [SerializeField] private float _boxSeconds = 0.16f;
        [SerializeField] private float _catnipVoiceDelay = 0.1f;
        [SerializeField] private float _yawnDelay = 0.35f;

        public CatVoice HeroVoice => _heroVoice;

        /// <summary>타이틀의 곡. 거실의 것이다.</summary>
        public LayeredSong TitleSong => _courses[0].Song;
        public LayeredSong EndingSong => _endingSong;
        public AudioClip CreditsSong => _creditsSong;
        public float MusicVolume => _musicVolume;
        public float MusicFadeSeconds => _musicFadeSeconds;
        public float MusicSlowSeconds => _musicSlowSeconds;
        public float MusicReturnSeconds => _musicReturnSeconds;
        public float PausedMusicScale => _pausedMusicScale;
        public float EndingFadeSeconds => _endingFadeSeconds;
        public float EndingTuneSeconds => _endingTuneSeconds;
        public float CreditsFadeSeconds => _creditsFadeSeconds;
        public float StoryFadeSeconds => _storyFadeSeconds;
        public float StorySoundDelay => _storySoundDelay;
        public float StoryStopSeconds => _storyStopSeconds;
        public float StepLength => _stepLength;
        public float StepQuietSeconds => _stepQuietSeconds;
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
        public float CourseDipHold => _courseDipHold;
        public float NewsDip => _newsDip;
        public float NewsDipHold => _newsDipHold;
        public float NewsDipReturn => _newsDipReturn;
        public float BellyHitVolume => _bellyHitVolume;
        public float SleepTalkDelay => _sleepTalkDelay;
        public int SleepTalkEvery => _sleepTalkEvery;
        public float WaterBackDelay => _waterBackDelay;
        public float BoxSeconds => _boxSeconds;
        public float CatnipVoiceDelay => _catnipVoiceDelay;
        public float YawnDelay => _yawnDelay;

        public SoundCue Get(GolfSoundId id)
        {
            return _cues[(int)id];
        }

        /// <summary>그 코스(0 거실 … 3 골프장)의 벽, 바닥, 발, 곡.</summary>
        public CourseSounds GetCourse(int course)
        {
            return _courses[course];
        }

        public BallSounds GetBall(BallKind kind)
        {
            return _balls[(int)kind];
        }

        /// <summary>이야기의 그림과 함께 한 번 나는 곡.</summary>
        public AudioClip GetStorySong(StoryPage page)
        {
            return _storySongs[(int)page];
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

        /// <summary>공마다의 고리의 높이. 음이 있는 고리는 그대로다.</summary>
        public float BallPitchOf(BallKind kind, float speed)
        {
            return GetBall(kind).KeepsPitch ? 1f : Mathf.Clamp(speed / _ballPitchSpeed, _ballLeastPitch, _ballMostPitch);
        }

        /// <summary>공이 스스로 내는 소리의 크기. 서기 직전에만 잦아든다.</summary>
        public float BallVolumeOf(float speed)
        {
            return Mathf.Sqrt(Mathf.Clamp01(speed / _ballFullSpeed));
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
