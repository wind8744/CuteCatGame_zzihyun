using System;
using UnityEngine;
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
        [SerializeField] private AudioClip _matchMusic;
        [SerializeField] private AudioClip _rushMusic;
        [SerializeField] private AudioClip _winMusic;
        [SerializeField] private AudioClip _loseMusic;

        // 효과음은 파일의 크기를 맞춰 두었고 음량은 전부 0.58 이다 (겹칠 때의 여유). 음악은 그보다 4 dB 아래다 (Art/Pipeline/makja/sound/README.md).
        [SerializeField] private float _musicVolume = 0.37f;
        [SerializeField] private float _musicFadeSeconds = 0.4f;
        [SerializeField] private float _rushFadeSeconds = 0.15f;
        [SerializeField] private float _pausedMusicScale = 0.35f;

        [Header("Match")]
        // 내가 끼지 않은 부딪침은 조금 작게
        [SerializeField] private float _othersVolume = 0.7f;
        [SerializeField] private float _panPerUnit = 0.1f;
        [SerializeField] private float _heavyHitPower = 1.2f;
        [SerializeField] private float _slamSpeed = 7f;

        // 구르는 소리: 이 속도에서 가장 크고 높다
        [SerializeField] private float _rollFullSpeed = 9f;
        [SerializeField] private float _rollMinPitch = 0.8f;
        [SerializeField] private float _rollMaxPitch = 1.2f;
        [SerializeField] private float _rollStopSeconds = 0.08f;

        // 떼는 순간 차오르던 소리를 끊는 길이
        [SerializeField] private float _chargeCutSeconds = 0.02f;
        [SerializeField] private int _tickSeconds = 5;

        public AudioClip TitleMusic => _titleMusic;
        public AudioClip MatchMusic => _matchMusic;
        public AudioClip RushMusic => _rushMusic;
        public AudioClip WinMusic => _winMusic;
        public AudioClip LoseMusic => _loseMusic;
        public float MusicVolume => _musicVolume;
        public float MusicFadeSeconds => _musicFadeSeconds;
        public float RushFadeSeconds => _rushFadeSeconds;
        public float PausedMusicScale => _pausedMusicScale;
        public float OthersVolume => _othersVolume;
        public float PanPerUnit => _panPerUnit;
        public float HeavyHitPower => _heavyHitPower;
        public float SlamSpeed => _slamSpeed;
        public float RollFullSpeed => _rollFullSpeed;
        public float RollMinPitch => _rollMinPitch;
        public float RollMaxPitch => _rollMaxPitch;
        public float RollStopSeconds => _rollStopSeconds;
        public float ChargeCutSeconds => _chargeCutSeconds;
        public int TickSeconds => _tickSeconds;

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
