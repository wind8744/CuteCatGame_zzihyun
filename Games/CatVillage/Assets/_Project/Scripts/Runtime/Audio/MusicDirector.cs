using System;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// Game 씬의 곡과 환경음을 튼다 (M10e §3). 무엇이 나야 하는지는 MusicPlan 이 정하고, 여기서는 이미 튼 차례와 넘어가는 길이를 지킨다.
    /// - 곡은 차례마다 한 번 시작해 제 끝까지 난다. 지역을 옮기거나 창이 떠도 이어진다. 축제가 일찍 끊은 곡만 차례를 돌려받는다.
    /// - 잠이 정해지거나 자리를 비운 날들이 넘어가면 모두 줄고, 하루가 보이면 (DayShown) 환경음이 먼저, 아침 징글이 끝난 뒤에 곡이 온다.
    /// - 낮 곡을 언제 틀었는지는 이 씬만 기억한다: 타이틀을 다녀와 다시 들어온 사람은 곡으로 맞는다.
    /// - 곡이 쉬는 동안 설정에서 음악의 음량을 고르면 그 시각의 곡의 첫머리를 잠깐 들려준다 (S10b). 차례를 쓰지 않으므로 시간표는 그대로다.
    /// - 환경음의 자리 셋: 바탕, 곳 (축제), 물. 곡이 없는 동안 조금 커진다.
    /// 재생기는 씬을 넘어 살므로 이 씬이 내려갈 때 모두 줄여 둔다. 월드를 읽기만 하고 아무것도 바꾸지 않는다. 할당이 없다.
    /// </summary>
    public sealed class MusicDirector : MonoBehaviour
    {
        /// <summary>환경음의 자리.</summary>
        public const int BedSlot = 0;
        public const int PlaceSlot = 1;
        public const int WaterSlot = 2;

        // 칸의 한가운데
        private const float HalfCell = 0.5f;

        [SerializeField] private SoundBoard _board;
        [SerializeField] private WorldController _world;
        [SerializeField] private WorldDefinition _worldDefinition;
        [SerializeField] private Transform _player;
        [SerializeField] private SeasonSettings _seasons;

        private EventBus _bus;
        private SoundPlayer _sounds;
        private MusicSettings _music;
        private RegionDefinition _region;
        private Season _season;
        private Weather _weather;
        private int _day;
        private int _dayOfSeason;
        private int _minute;
        private bool _isIndoor;
        private bool _isFestivalOpen;

        // 하루가 보이고 잠들기까지. 그 밖에서는 조용하다
        private bool _isAwake;

        // 오늘 이미 튼 마지막 차례와, 지금 곡이 어느 차례인가
        private SongTurn _spent;
        private SongTurn _playing;
        private double _songTime;

        // 지난 낮 곡이 시작된 때와, 오늘이 보인 때에 그것이 방금이었는가. 하루에 한 번만 정한다: 아침 한가운데에 5분이 지나 곡이 튀어나오지 않는다
        private double _daySongTime = double.NegativeInfinity;
        private bool _isDaySongRecent;
        private double _nextSongTime;

        // 들려주기만 하는 곡이 줄기 시작할 때. 들려주는 중이 아니면 쓰지 않는다
        private double _previewEnd;
        private bool _isPreviewing;
        private bool _wantsPreview;
        private float _songGain;

        private AmbienceId _bed;
        private AmbienceId _place;
        private bool _isBedIndoor;
        private bool _hasWater;
        private float _alone;
        private float _waterLevel;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _sounds = Services.Get<SoundPlayer>();
            _music = _board.Audio.Music;
        }

        private void OnEnable()
        {
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<FestivalPhaseChanged>(OnFestivalPhaseChanged);
            _bus.Subscribe<SleepStarted>(OnSleepStarted);
            _bus.Subscribe<DayEnded>(OnDayEnded);
            _bus.Subscribe<DayShown>(OnDayShown);
            _bus.Subscribe<VolumeChanged>(OnVolumeChanged);
        }

        // 이 프레임의 사건이 다 온 뒤에 본다
        private void LateUpdate()
        {
            Follow(Time.realtimeSinceStartupAsDouble, Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<FestivalPhaseChanged>(OnFestivalPhaseChanged);
            _bus.Unsubscribe<SleepStarted>(OnSleepStarted);
            _bus.Unsubscribe<DayEnded>(OnDayEnded);
            _bus.Unsubscribe<DayShown>(OnDayShown);
            _bus.Unsubscribe<VolumeChanged>(OnVolumeChanged);

            // 앱이 꺼지거나 시험이 치우는 중이면 재생기가 먼저 사라졌을 수 있다
            if (_sounds == null)
            {
                return;
            }

            _sounds.StopMusic(_music.LeaveSeconds);
            for (int slot = BedSlot; slot <= WaterSlot; slot++)
            {
                _sounds.StopAmbient(slot, _music.LeaveSeconds);
            }
        }

        /// <summary>now(실제 시간, 초)의 시간표를 한 번 따른다. LateUpdate 와 같은 길이고 시험이 할당을 잴 때도 쓴다.</summary>
        public void Follow(double now, float deltaTime)
        {
            // 앱이 뒤로 간 동안에는 곡이 멈춰 있을 뿐 끝난 것이 아니다
            if (_sounds.IsSuspended)
            {
                return;
            }

            MusicRequest request = _isAwake ? MusicPlan.Decide(Observe(), _music) : default;
            bool hasSong = Conduct(request, now);
            Preview(now);
            Lay(request, hasSong, deltaTime);
            Flow(deltaTime);
        }

        private MusicMoment Observe()
        {
            bool isAtFestival = _isFestivalOpen && _region == _music.FestivalRegion;
            return new MusicMoment(_day, _dayOfSeason, _minute, _season, _weather, _isIndoor, isAtFestival, _isDaySongRecent);
        }

        // 곡이 나고 있거나 곧 나올 것이면 true
        private bool Conduct(in MusicRequest request, double now)
        {
            bool isFestival = request.Turn == SongTurn.Festival;
            if (_playing == SongTurn.Festival && !isFestival)
            {
                // 축제가 다 줄어든 뒤에 시간표로 돌아간다
                _playing = SongTurn.None;
                _nextSongTime = now + _music.FestivalLeaveSeconds;
                _sounds.StopMusic(_music.FestivalLeaveSeconds);
            }

            float gain = _isIndoor ? _music.SongVolume * _music.IndoorSongScale : _music.SongVolume;
            if (!Mathf.Approximately(gain, _songGain))
            {
                _songGain = gain;
                _sounds.SetMusicVolume(gain, _music.IndoorSongSeconds);
            }

            bool isDue = isFestival ? _playing != SongTurn.Festival : request.Turn > _spent;
            if (isDue && now >= _nextSongTime)
            {
                StartSong(request, now);
            }

            return isDue || _sounds.IsMusicPlaying;
        }

        // 곡이 나고 있으면 그 곡이 고른 크기를 들려준다. 쉬는 동안에만 첫머리를 틀고, 더 고르면 그만큼 더 들려준다
        private void Preview(double now)
        {
            bool isWanted = _wantsPreview && _isAwake;
            _wantsPreview = false;
            if (isWanted && !_isPreviewing && !_sounds.IsMusicPlaying)
            {
                _isPreviewing = true;
                _sounds.PlayMusic(_music.GetSong(MusicPlan.PickPreview(Observe(), _music)), _songGain, false, _music.PreviewInSeconds);
            }

            if (!_isPreviewing)
            {
                return;
            }

            if (isWanted)
            {
                _previewEnd = now + _music.PreviewSeconds;
            }
            else if (now >= _previewEnd)
            {
                _isPreviewing = false;
                _nextSongTime = Math.Max(_nextSongTime, now + _music.LeaveSeconds);
                _sounds.StopMusic(_music.LeaveSeconds);
            }
        }

        private void StartSong(in MusicRequest request, double now)
        {
            // 들려주던 곡의 차례가 왔다. 같은 곡이면 재생기가 끊지 않고 잇는다
            _isPreviewing = false;
            bool isFestival = request.Turn == SongTurn.Festival;
            bool isCrossing = _sounds.IsMusicPlaying;
            if (!isFestival)
            {
                _spent = request.Turn;
            }
            else if (isCrossing && now - _songTime < _music.HeardSeconds)
            {
                // 첫머리만 들은 곡이다. 시작할 수 있는 시각이 남아 있으면 마을을 떠난 뒤에 다시 튼다
                _spent = SongTurn.None;
                if (_playing == SongTurn.Day || _playing == SongTurn.Afternoon)
                {
                    _daySongTime = double.NegativeInfinity;
                }
            }

            if (request.Turn == SongTurn.Day || request.Turn == SongTurn.Afternoon)
            {
                _daySongTime = now;
            }

            // 재생기의 곡 자리는 둘이다. 앞 곡이 다 줄기 전에 셋째 곡을 부르면 줄던 곡이 뚝 끊긴다
            float fade = isCrossing ? _music.CrossSeconds : _music.SongInSeconds;
            _nextSongTime = now + fade;
            _songTime = now;
            _playing = request.Turn;
            _sounds.PlayMusic(_music.GetSong(request.Song), _songGain, isFestival, fade);
        }

        // 바탕과 곳. 크기는 자리 셋이 함께 움직인다: 곡이 없으면 조금 커진다
        private void Lay(in MusicRequest request, bool hasSong, float deltaTime)
        {
            float alone = hasSong ? 0f : 1f;
            bool isBeginning = _bed == AmbienceId.None;
            _alone = isBeginning || _music.AloneSeconds <= 0f ? alone : Mathf.MoveTowards(_alone, alone, deltaTime / _music.AloneSeconds);
            float gain = _music.AmbienceVolume * Mathf.Lerp(1f, _music.AloneScale, _alone);

            if (request.Bed != _bed)
            {
                Change(BedSlot, request.Bed, gain, BedSeconds(request.Bed));
                _bed = request.Bed;
                _isBedIndoor = _isIndoor;
            }

            if (request.Place != _place)
            {
                float seconds = request.Place == AmbienceId.None ? _music.FestivalLeaveSeconds : _music.CrossSeconds;
                Change(PlaceSlot, request.Place, gain, _isAwake ? seconds : _music.SleepSeconds);
                _place = request.Place;
            }

            if (_bed != AmbienceId.None)
            {
                _sounds.SetAmbientVolume(BedSlot, gain, 0f);
            }

            if (_place != AmbienceId.None)
            {
                _sounds.SetAmbientVolume(PlaceSlot, gain, 0f);
            }

            if (_hasWater)
            {
                _sounds.SetAmbientVolume(WaterSlot, gain * _waterLevel, 0f);
            }
        }

        private void Change(int slot, AmbienceId id, float gain, float seconds)
        {
            if (id == AmbienceId.None)
            {
                _sounds.StopAmbient(slot, seconds);
                return;
            }

            _sounds.PlayAmbient(slot, _music.GetAmbience(id), gain, seconds);
        }

        private float BedSeconds(AmbienceId next)
        {
            if (next == AmbienceId.None)
            {
                return _music.SleepSeconds;
            }

            if (_bed == AmbienceId.None)
            {
                return _music.RegionBedSeconds;
            }

            return _isIndoor != _isBedIndoor ? _music.IndoorBedSeconds : _music.HourBedSeconds;
        }

        // 물. 지역이 바뀌면 거리가 뛰므로 크기는 천천히 따라간다
        private void Flow(float deltaTime)
        {
            bool isNearWater = _isAwake && _region != null && _region.WaterCellCount > 0 && _world.CurrentRegion != null;
            if (isNearWater != _hasWater)
            {
                _hasWater = isNearWater;
                _waterLevel = 0f;
                if (isNearWater)
                {
                    _sounds.PlayAmbient(WaterSlot, _music.GetAmbience(AmbienceId.Water), 0f, 0f);
                }
                else
                {
                    _sounds.StopAmbient(WaterSlot, _isAwake ? _music.RegionBedSeconds : _music.SleepSeconds);
                }
            }

            if (_hasWater)
            {
                float target = _music.GetWaterLevel(DistanceToWater());
                _waterLevel = _music.RegionBedSeconds > 0f
                    ? Mathf.MoveTowards(_waterLevel, target, deltaTime / _music.RegionBedSeconds)
                    : target;
            }
        }

        private float DistanceToWater()
        {
            Vector2 place = _world.CurrentRegion.WorldToGrid(_player.position);
            float nearest = float.MaxValue;
            for (int i = 0; i < _region.WaterCellCount; i++)
            {
                Vector2Int cell = _region.GetWaterCell(i);
                var offset = new Vector2(cell.x + HalfCell - place.x, cell.y + HalfCell - place.y);
                nearest = Mathf.Min(nearest, offset.sqrMagnitude);
            }

            return Mathf.Sqrt(nearest);
        }

        private void SetDay(int day, int minuteOfDay)
        {
            _minute = minuteOfDay;
            if (day == _day)
            {
                return;
            }

            _day = day;
            _dayOfSeason = _seasons.GetDayOfSeason(day);
            _season = _seasons.GetSeason(day);
            _weather = _seasons.GetWeather(day);
            _spent = SongTurn.None;
        }

        private void OnClockChanged(ClockChanged message)
        {
            SetDay(message.Day, message.MinuteOfDay);
        }

        private void OnRegionEntered(RegionEntered message)
        {
            _isIndoor = message.IsIndoor;
            _worldDefinition.TryGetRegion(message.RegionId, out _region);
        }

        private void OnFestivalPhaseChanged(FestivalPhaseChanged message)
        {
            _isFestivalOpen = message.Phase == FestivalPhase.Open;
        }

        private void OnSleepStarted(SleepStarted message)
        {
            Quiet();
        }

        // 자리를 비운 날들은 잠 없이 하루가 끝난다. 창이 뜨기 전에 온다 (잠에서는 이미 조용하다)
        private void OnDayEnded(DayEnded message)
        {
            Quiet();
        }

        // 환경음은 다음 Follow 가 줄인다
        private void Quiet()
        {
            if (!_isAwake)
            {
                return;
            }

            _isAwake = false;
            _isPreviewing = false;
            _playing = SongTurn.None;
            _sounds.StopMusic(_music.SleepSeconds);
        }

        private void OnVolumeChanged(VolumeChanged message)
        {
            // 0 으로 내린 것은 들려줄 것이 없다
            _wantsPreview |= message.Kind == VolumeKind.Music && message.Volume > 0f;
        }

        private void OnDayShown(DayShown message)
        {
            SetDay(message.Day, message.MinuteOfDay);
            _isAwake = true;
            _spent = SongTurn.None;
            double now = Time.realtimeSinceStartupAsDouble;
            _isDaySongRecent = now - _daySongTime < _music.DaySongGapSeconds;

            // 아침 징글은 EventSounds 가 이 프레임의 끝에 튼다
            AudioSetAsset audio = _board.Audio;
            if (audio.IsMorning(message))
            {
                float jingle = audio.Get(EventSounds.MorningOf(_season)).GetCue(0).GetClip(0).length;
                _nextSongTime = now + jingle + _music.AfterJingleSeconds;
            }
        }
    }
}
