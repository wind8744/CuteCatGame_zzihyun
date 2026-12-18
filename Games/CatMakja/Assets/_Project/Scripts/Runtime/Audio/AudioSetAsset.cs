using System;
using UnityEngine;
using CatGames.CatMakja.Sim;
using CatGames.Core.Audio;

namespace CatGames.CatMakja.Audio
{
    /// <summary>이 게임의 효과음과 음악, 그리고 무엇이 얼마나 크게 나는지의 수치. 에셋 `SO_AudioSet_Main` 은 빌더가 만들고, 느낌의 수치는 이미 있으면 지킨다.</summary>
    public sealed class AudioSetAsset : ScriptableObject
    {
        // SoundId 의 번호 순서
        [SerializeField] private SoundCue[] _cues = Array.Empty<SoundCue>();

        [Header("Music")]
        [SerializeField] private AudioClip _titleMusic;
        [SerializeField] private AudioClip _endingMusic;

        // 맵마다 하나씩 (MapKind 의 순서). 막판의 층은 곡과 길이가 같다.
        [SerializeField] private AudioClip[] _matchMusic = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] _rushLayers = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] _winMusic = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] _loseMusic = Array.Empty<AudioClip>();

        // 맵의 곡은 같은 길이의 구절이 이만큼 이어진 것이다. 전반과 후반, 다시 하기가 다른 구절에서 시작한다.
        [SerializeField] private int _musicSections = 4;

        // 효과음은 파일의 크기를 맞춰 두었고 음량은 전부 0.58 이다 (겹칠 때의 여유). 음악은 그보다 4 dB 아래다 (Art/Pipeline/makja/sound/README.md).
        [SerializeField] private float _musicVolume = 0.37f;
        [SerializeField] private float _musicFadeSeconds = 0.4f;
        [SerializeField] private float _pausedMusicScale = 0.35f;

        [Header("Last seconds")]
        // 층이 올라오며 곡 전체가 반음 올라가고 그만큼 빨라진다
        [SerializeField] private float _rushFadeSeconds = 0.5f;
        [SerializeField] private float _rushPitch = 1.0595f;
        [SerializeField] private int _tickSeconds = 5;

        [Header("Making room for big moments")]
        // 큰 한 방: 짧게 물러난다
        [SerializeField] private MusicDip _hitDip = new MusicDip(0.6f, 0.15f, 0.35f);

        // 완주, 시간 끝, 왕관, 새 소품: 나팔이 끝까지 들리게
        [SerializeField] private MusicDip _callDip = new MusicDip(0.3f, 0.9f, 0.6f);

        // 느린 순간: 음악도 가라앉았다가 돌아온다
        [SerializeField] private MusicDip _slowDip = new MusicDip(0.35f, 0.5f, 0.4f);
        [SerializeField] private float _slowPitch = 0.85f;
        [SerializeField] private float _slowPitchInSeconds = 0.1f;
        [SerializeField] private float _slowPitchOutSeconds = 0.35f;

        [Header("Match")]
        // 내가 끼지 않은 부딪침은 조금 작게, 멀수록 더 작게
        [SerializeField] private float _othersVolume = 0.7f;
        [SerializeField] private float _farVolume = 0.35f;
        [SerializeField] private float _panPerUnit = 0.1f;
        [SerializeField] private float _heavyHitPower = 1.2f;
        [SerializeField] private float _slamSpeed = 7f;

        // 구르는 소리: 이 속도에서 가장 크고 높다
        [SerializeField] private float _rollFullSpeed = 9f;
        [SerializeField] private float _rollMinPitch = 0.8f;
        [SerializeField] private float _rollMaxPitch = 1.2f;
        [SerializeField] private float _rollStopSeconds = 0.08f;

        // 장치의 소리는 이만큼 떨어지면 들리지 않는다 (u). 가까울수록 크다.
        [SerializeField] private float _hazardHearing = 12f;
        [SerializeField] private float _bootStepSeconds = 0.42f;

        // 떼는 순간 차오르던 소리를 끊는 길이
        [SerializeField] private float _chargeCutSeconds = 0.02f;

        // 다시 보기의 한 방은 소리가 차오르는 만큼 먼저 튼다
        [SerializeField] private float _replayHitLead = 0.2f;

        // 이어 하기의 마지막 셈은 조금 높다
        [SerializeField] private float _lastCountPitch = 1.3f;

        [Header("Result card")]
        // 이긴 나팔의 앞머리를 지나서 소식을 하나씩. 왕관의 나팔은 이긴 곡이 끝날 즈음이다.
        [SerializeField] private float _newsDelay = 0.6f;
        [SerializeField] private float _newsGap = 0.32f;
        [SerializeField] private float _crownDelay = 2.9f;

        public AudioClip TitleMusic => _titleMusic;
        public AudioClip EndingMusic => _endingMusic;
        public int MusicSections => _musicSections;
        public float MusicVolume => _musicVolume;
        public float MusicFadeSeconds => _musicFadeSeconds;
        public float PausedMusicScale => _pausedMusicScale;
        public float RushFadeSeconds => _rushFadeSeconds;
        public float RushPitch => _rushPitch;
        public int TickSeconds => _tickSeconds;
        public MusicDip HitDip => _hitDip;
        public MusicDip CallDip => _callDip;
        public MusicDip SlowDip => _slowDip;
        public float SlowPitch => _slowPitch;
        public float SlowPitchInSeconds => _slowPitchInSeconds;
        public float SlowPitchOutSeconds => _slowPitchOutSeconds;
        public float OthersVolume => _othersVolume;
        public float FarVolume => _farVolume;
        public float PanPerUnit => _panPerUnit;
        public float HeavyHitPower => _heavyHitPower;
        public float SlamSpeed => _slamSpeed;
        public float RollFullSpeed => _rollFullSpeed;
        public float RollMinPitch => _rollMinPitch;
        public float RollMaxPitch => _rollMaxPitch;
        public float RollStopSeconds => _rollStopSeconds;
        public float HazardHearing => _hazardHearing;
        public float BootStepSeconds => _bootStepSeconds;
        public float ChargeCutSeconds => _chargeCutSeconds;
        public float ReplayHitLead => _replayHitLead;
        public float LastCountPitch => _lastCountPitch;
        public float NewsDelay => _newsDelay;
        public float NewsGap => _newsGap;
        public float CrownDelay => _crownDelay;

        /// <summary>그 맵의 경기 음악.</summary>
        public AudioClip GetMatchMusic(MapKind map)
        {
            return _matchMusic[(int)map];
        }

        /// <summary>그 맵의 경기 음악 위에 막판에 올라오는 층.</summary>
        public AudioClip GetRushLayer(MapKind map)
        {
            return _rushLayers[(int)map];
        }

        /// <summary>이기거나 진 뒤의 짧은 곡. turn 이 하나 늘 때마다 다른 벌이 나온다.</summary>
        public AudioClip GetResultMusic(bool isWon, int turn)
        {
            AudioClip[] music = isWon ? _winMusic : _loseMusic;
            return music[turn % music.Length];
        }

        public SoundCue Get(SoundId id)
        {
            return _cues[(int)id];
        }

        /// <summary>처음 트는 순간의 할당을 미리 치른다.</summary>
        public void Prepare(SoundPlayer player)
        {
            foreach (SoundCue cue in _cues) player.Prepare(cue);
        }
    }
}
