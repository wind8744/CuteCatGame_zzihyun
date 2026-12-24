using System;
using UnityEngine;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Audio
{
    /// <summary>곡과 환경음, 하루 시간표와 넘어가는 길이의 수치 (M10e §3.5). AudioSetAsset 안에 들고 값의 원본은 VillageAudioBuilder 다. 시간은 실제 초, 시각은 자정부터 센 분이다.</summary>
    [Serializable]
    public sealed class MusicSettings
    {
        [Tooltip("In SongId order, starting after None.")]
        [SerializeField] private AudioClip[] _songs = Array.Empty<AudioClip>();
        [Tooltip("In AmbienceId order, starting after None.")]
        [SerializeField] private AudioClip[] _ambiences = Array.Empty<AudioClip>();

        [Header("Loudness")]
        [SerializeField, Range(0f, 1f)] private float _songVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float _ambienceVolume = 0.55f;
        [Tooltip("Ambience scale while no song plays (+5 dB).")]
        [SerializeField, Min(1f)] private float _aloneScale = 1.8f;
        [SerializeField, Min(0f)] private float _aloneSeconds = 3f;
        [Tooltip("Song scale indoors (-4 dB).")]
        [SerializeField, Range(0f, 1f)] private float _indoorSongScale = 0.631f;

        [Header("Schedule")]
        [Tooltip("The day song can start before this minute of the day.")]
        [SerializeField] private int _dayLastMinute = 660;
        [Tooltip("Optional second song: the other arrangement in the early afternoon.")]
        [SerializeField] private bool _hasAfternoon;
        [SerializeField] private int _afternoonMinute = 780;
        [SerializeField] private int _afternoonLastMinute = 900;
        [SerializeField] private int _eveningMinute = 1020;
        [Tooltip("The evening song can start before this minute of the day.")]
        [SerializeField] private int _eveningLastMinute = 1200;
        [Tooltip("The bed changes to the night from this minute of the day.")]
        [SerializeField] private int _nightMinute = 1260;
        [Tooltip("Chance of a morning without a song. Never two in a row, never on the first day of a season.")]
        [SerializeField, Range(0, 100)] private int _restMorningPercent = 15;
        [Tooltip("Chance of an evening without its song. Never on a day whose morning had none, never on the first day of a season.")]
        [SerializeField, Range(0, 100)] private int _restEveningPercent = 30;
        [Tooltip("A morning also rests when the last day song started less than this many real seconds ago (short days). The first day of a season ignores it.")]
        [SerializeField, Min(0f)] private float _daySongGapSeconds = 300f;
        [Tooltip("Changing the seed changes the rests and arrangements of every day.")]
        [SerializeField] private int _seed;
        [Tooltip("The festival song plays in this region while the festival is open.")]
        [SerializeField] private RegionDefinition _festivalRegion;
        [Tooltip("A song the festival cut off before this many seconds gets its turn back.")]
        [SerializeField, Min(0f)] private float _heardSeconds = 20f;

        [Header("Transitions (real seconds)")]
        [SerializeField, Min(0f)] private float _crossSeconds = 3f;
        [SerializeField, Min(0f)] private float _songInSeconds = 1.5f;
        [Tooltip("From the end of the morning jingle to the day song.")]
        [SerializeField, Min(0f)] private float _afterJingleSeconds = 1f;
        [Tooltip("Picking a music volume while no song plays: the opening of the song of the hour is heard this long...")]
        [SerializeField, Min(0f)] private float _previewSeconds = 4f;
        [Tooltip("...and comes in this fast.")]
        [SerializeField, Min(0f)] private float _previewInSeconds = 0.3f;
        [SerializeField, Min(0f)] private float _sleepSeconds = 1.5f;
        [Tooltip("Leaving the title or the game.")]
        [SerializeField, Min(0f)] private float _leaveSeconds = 1.5f;
        [SerializeField, Min(0f)] private float _festivalLeaveSeconds = 2f;
        [SerializeField, Min(0f)] private float _indoorSongSeconds = 0.8f;
        [SerializeField, Min(0f)] private float _indoorBedSeconds = 1.5f;
        [Tooltip("The bed when the hour changes it (night).")]
        [SerializeField, Min(0f)] private float _hourBedSeconds = 8f;
        [Tooltip("The bed when a day or a place begins, and the water between regions.")]
        [SerializeField, Min(0f)] private float _regionBedSeconds = 2.5f;
        [Tooltip("Songs and ambience make room for another app over this many seconds.")]
        [SerializeField, Min(0f)] private float _otherAudioSeconds = 1f;

        [Header("Water (cells to the nearest water)")]
        [Tooltip("Full loudness up to this distance...")]
        [SerializeField, Min(0f)] private float _waterNear = 1.5f;
        [Tooltip("...silent from this one.")]
        [SerializeField, Min(0f)] private float _waterFar = 8f;

        public int SongCount => _songs.Length;
        public int AmbienceCount => _ambiences.Length;
        public float SongVolume => _songVolume;
        public float AmbienceVolume => _ambienceVolume;
        public float AloneScale => _aloneScale;
        public float AloneSeconds => _aloneSeconds;
        public float IndoorSongScale => _indoorSongScale;
        public int DayLastMinute => _dayLastMinute;
        public bool HasAfternoon => _hasAfternoon;
        public int AfternoonMinute => _afternoonMinute;
        public int AfternoonLastMinute => _afternoonLastMinute;
        public int EveningMinute => _eveningMinute;
        public int EveningLastMinute => _eveningLastMinute;
        public int NightMinute => _nightMinute;
        public int RestMorningPercent => _restMorningPercent;
        public int RestEveningPercent => _restEveningPercent;
        public float DaySongGapSeconds => _daySongGapSeconds;
        public int Seed => _seed;
        public RegionDefinition FestivalRegion => _festivalRegion;
        public float HeardSeconds => _heardSeconds;
        public float CrossSeconds => _crossSeconds;
        public float SongInSeconds => _songInSeconds;
        public float AfterJingleSeconds => _afterJingleSeconds;
        public float PreviewSeconds => _previewSeconds;
        public float PreviewInSeconds => _previewInSeconds;
        public float SleepSeconds => _sleepSeconds;
        public float LeaveSeconds => _leaveSeconds;
        public float FestivalLeaveSeconds => _festivalLeaveSeconds;
        public float IndoorSongSeconds => _indoorSongSeconds;
        public float IndoorBedSeconds => _indoorBedSeconds;
        public float HourBedSeconds => _hourBedSeconds;
        public float RegionBedSeconds => _regionBedSeconds;
        public float OtherAudioSeconds => _otherAudioSeconds;
        public float WaterNear => _waterNear;
        public float WaterFar => _waterFar;

        /// <summary>그 곡. None 이면 null.</summary>
        public AudioClip GetSong(SongId id)
        {
            return id == SongId.None ? null : _songs[(int)id - 1];
        }

        /// <summary>그 환경음. None 이면 null.</summary>
        public AudioClip GetAmbience(AmbienceId id)
        {
            return id == AmbienceId.None ? null : _ambiences[(int)id - 1];
        }

        /// <summary>물까지의 거리 (칸) 에서 물소리의 크기 (0..1). 멀수록 빨리 잦아들게 제곱으로 준다.</summary>
        public float GetWaterLevel(float distance)
        {
            float level = 1f - Mathf.InverseLerp(_waterNear, _waterFar, distance);
            return level * level;
        }
    }
}
