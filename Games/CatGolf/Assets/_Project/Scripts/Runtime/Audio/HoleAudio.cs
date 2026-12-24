using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;
using CatGames.Cats;
using CatGames.Core.Audio;

namespace CatGames.CatGolf.Audio
{
    /// <summary>
    /// 한 홀의 소리 (허브 §12, §14): 일어난 일마다 하나씩, 구르는 바닥과 공의 고리, 고양이의 발, 느려진 동안의 가르릉, 코스마다의 두 층 곡.
    /// 어느 코스와 공이 무슨 소리인지, 섞는 수치는 SoundSetAsset 에 있다. 상태를 읽기만 한다.
    /// </summary>
    public sealed class HoleAudio : MonoBehaviour
    {
        private const float PanPerUnit = 0.08f;

        // 한 프레임에 이보다 멀리 갔으면 달린 것이 아니라 옮겨진 것이다 (상자, 다시 하기)
        private const float LongestStride = 1f;

        [SerializeField] private HoleRunner _runner;
        [SerializeField] private HoleView _view;
        [SerializeField] private SoundSetAsset _set;

        private SoundPlayer _player;
        private RollingBallSound _ball;
        private DelayedSounds _later;
        private CourseSounds _course;
        private RoomRim _rim;
        private SoundHandle _roll;
        private SoundHandle _purr;
        private bool _isRolling;
        private GolfSoundId _floor;
        private float _boxLeft;
        private bool _isDigging;
        private Vector2 _lastFeet;
        private float _walked;
        private float _stepQuietLeft;
        private bool _isSlow;
        private bool _isPurrHeld;
        private bool _isPaused;
        private int _pounces;
        private int _bellies;

        private void Awake()
        {
            // 서비스는 씬의 진입점(GameScreen)이 올린다. 순서를 믿지 않게 여기서도 확인한다.
            Core.GameServices.EnsureRegistered();
            _player = GameAudio.EnsureStarted();
            _set.Prepare(_player);
            _ball = new RollingBallSound(_player, _set);
            _later = new DelayedSounds(_player);
        }

        private void OnEnable()
        {
            _runner.Happened += OnHappened;
        }

        private void LateUpdate()
        {
            HolePlay play = _runner.Play;
            if (play == null || _rim == null || _isPaused) return;
            UpdateRoll(play);
            UpdateSlow(play);
            UpdateCat(play);
            _later.Step(Time.deltaTime);
        }

        private void OnDisable()
        {
            _runner.Happened -= OnHappened;
        }

        private void OnDestroy()
        {
            if (_player == null) return;
            _player.StopAllSounds();
            _player.SetMusicDuck(1f, _set.MusicReturnSeconds);
            _player.SetMusicLayer(1f, _set.MusicReturnSeconds);
        }

        /// <summary>막 연 홀의 코스에 맞춘다: 벽과 바닥과 발의 소리, 그리고 곡. 같은 코스의 다음 홀이면 곡은 그대로 이어진다.</summary>
        public void Open(int holeNumber)
        {
            _course = _set.GetCourse(HoleNumbers.CourseOf(holeNumber));
            _rim = new RoomRim(_runner.Play.Field.Hole);
            _later.Clear();
            _boxLeft = 0f;
            _walked = 0f;
            _player.PlayLayeredMusic(_course.Song.Low, _course.Song.Top, _set.MusicVolume, _set.MusicFadeSeconds);
            _player.SetMusicLayer(1f, _set.MusicFadeSeconds);
        }

        /// <summary>홀을 떠난다 (그림, 엔딩, 타이틀). 나던 고리를 끝내고 다음 홀이 열릴 때까지 아무 소리도 내지 않는다. 곡은 다음 화면의 것이다.</summary>
        public void Close()
        {
            if (_rim == null) return;
            _rim = null;
            _later.Clear();
            if (_isRolling) StopRoll();
            if (!_isSlow) return;
            _isSlow = false;
            _player.Stop(_purr, _set.PurrOutSeconds);
        }

        /// <summary>타이틀의 곡. 이미 나고 있으면 그대로 이어지고, 크레딧에서 왔으면 크레딧의 곡이 가 있는 자리에서 잇는다 (같은 가락의 편곡이다).</summary>
        public static void PlayTitleMusic(SoundPlayer player, SoundSetAsset set)
        {
            LayeredSong song = set.TitleSong;
            if (player.CurrentMusic == set.CreditsSong) player.ContinueLayeredMusic(song.Low, song.Top, set.MusicVolume, set.MusicFadeSeconds);
            else player.PlayLayeredMusic(song.Low, song.Top, set.MusicVolume, set.MusicFadeSeconds);
            player.SetMusicLayer(1f, set.MusicFadeSeconds);
        }

        /// <summary>일시정지: 나던 소리는 그 자리에 서고 곡은 물러난다. 단추의 소리도 여기서 낸다.</summary>
        public void SetPaused(bool isPaused)
        {
            if (_isPaused == isPaused) return;
            _isPaused = isPaused;
            if (isPaused)
            {
                // 멈춘 뒤에 튼 것만 난다. 단추에 ButtonSound 를 달면 둘의 차례에 따라 그 소리까지 멈춘다.
                _player.PauseSounds();
                Sound(GolfSoundId.UiTap);
            }
            else
            {
                _player.ResumeSounds();
            }

            _player.SetMusicDuck(isPaused ? _set.PausedMusicScale : 1f, _set.MusicReturnSeconds);
        }

        private void OnHappened(GolfMoment moment)
        {
            if (_rim == null) return;
            float pan = Mathf.Clamp(moment.Place.x * PanPerUnit, -1f, 1f);

            // 무슨 일이 났으면 발소리는 그 소리가 지나갈 때까지 비킨다
            if (moment.Kind != MomentKind.AimTicked) _stepQuietLeft = _set.StepQuietSeconds;
            switch (moment.Kind)
            {
                case MomentKind.AimTicked:
                    Sound(GolfSoundId.AimTick, 1f, _set.TickPitchOf(moment.Power));
                    break;
                case MomentKind.Tapped:
                    Sound(_set.TapOf(moment.Power), 1f, 1f, pan);
                    break;
                case MomentKind.PounceReady:
                    Sound(GolfSoundId.PounceReady);
                    break;
                case MomentKind.Leaped:
                    Sound(GolfSoundId.PounceLeap, 1f, 1f, pan);
                    if (_pounces++ % _set.VoiceEvery == 0) _player.Play(_set.HeroVoice.Get(CatVoiceId.Effort), _set.VoiceVolume, 1f, pan);
                    break;
                case MomentKind.BallHit:
                    Sound(GolfSoundId.PounceHit, 1f, 1f, pan);
                    break;
                case MomentKind.BellyHit:
                    Sound(GolfSoundId.BellyOut, 1f, 1f, pan);
                    Sound(GolfSoundId.PounceHit, _set.BellyHitVolume, 1f, pan);
                    break;
                case MomentKind.BallCaught:
                    Sound(GolfSoundId.PounceCatch, 1f, 1f, pan);
                    break;
                case MomentKind.Dunked:
                    Sound(GolfSoundId.PounceDunk);
                    break;
                case MomentKind.WallBounced:
                    Sound(_rim.IsRim(moment.Place) ? _course.Rim : _course.Wall, _set.BumpVolumeOf(moment.Power), 1f, pan);
                    break;
                case MomentKind.BooksBounced:
                    Sound(_course.Low, _set.BumpVolumeOf(moment.Power), 1f, pan);
                    break;
                case MomentKind.BellyEntered:
                    Sound(GolfSoundId.BellyIn, 1f, 1f, pan);
                    if (_bellies++ % _set.SleepTalkEvery == 0) _later.Add(_set.Get(GolfSoundId.MochiSleepTalk), _set.SleepTalkDelay);
                    break;
                case MomentKind.BellyLeft:
                    Sound(GolfSoundId.BellyOut, 1f, 1f, pan);
                    break;
                case MomentKind.LippedOut:
                    Sound(GolfSoundId.CupLip);
                    break;
                case MomentKind.Holed:
                    Sound(_set.GetBall(_view.BallKind).Cup);
                    break;
                case MomentKind.Splashed:
                    Sound(GolfSoundId.WaterIn, 1f, 1f, pan);
                    _later.Add(_set.Get(GolfSoundId.WaterBack), _set.WaterBackDelay, 1f, pan);
                    break;
                case MomentKind.SandEntered:
                    Sound(GolfSoundId.SandIn, _set.BumpVolumeOf(moment.Power), 1f, pan);
                    break;
                case MomentKind.BoxEntered:
                    Sound(GolfSoundId.BoxIn, 1f, 1f, pan);
                    _boxLeft = _set.BoxSeconds;
                    break;
                case MomentKind.BoxLeft:
                    // 규칙은 같은 틱에 내보내지만 귀에는 상자 속을 지나온 뒤다
                    _later.Add(_set.Get(GolfSoundId.BoxOut), _set.BoxSeconds, 1f, pan);
                    break;
                case MomentKind.CatBoxed:
                case MomentKind.CatUnboxed:
                    Sound(GolfSoundId.BoxCat, 1f, 1f, pan);
                    break;
                case MomentKind.NabiBatted:
                    Sound(GolfSoundId.NabiBat, 1f, 1f, pan);
                    break;
                case MomentKind.KkamiPushed:
                    Sound(GolfSoundId.KkamiPush, 1f, 1f, pan);
                    break;
                case MomentKind.CatnipStepped:
                    Sound(GolfSoundId.CatnipStep, 1f, 1f, pan);
                    _later.Add(_set.HeroVoice.Get(CatVoiceId.Happy), _set.CatnipVoiceDelay, _set.VoiceVolume, pan);
                    break;
                case MomentKind.SunNapped:
                    Sound(GolfSoundId.SunFlop, 1f, 1f, pan);
                    _later.Add(_set.HeroVoice.Get(CatVoiceId.Yawn), _set.YawnDelay, _set.VoiceVolume, pan);
                    break;
                case MomentKind.Stopped:
                    if (IsNapping(_runner.Play.Session.Stroke)) Sound(GolfSoundId.SunStretch);
                    break;
                case MomentKind.Restarted:
                    _later.Clear();
                    _boxLeft = 0f;
                    if (moment.Power > 0f) Sound(GolfSoundId.ShotRewind);
                    break;
            }
        }

        // 바닥 고리 하나에 공의 고리를 얹는다. 빠르기로 높이와 크기를 바꾼다.
        private void UpdateRoll(HolePlay play)
        {
            bool isRolling = play.Session.IsRolling && !play.IsSuspended;
            if (!isRolling)
            {
                if (_isRolling) StopRoll();
                return;
            }

            _boxLeft = Mathf.Max(0f, _boxLeft - Time.deltaTime);
            ref readonly BallState ball = ref play.Session.Stroke.Ball;
            GolfSoundId floor = FloorAt(play.Field, ball);
            if (!_isRolling || _floor != floor)
            {
                _player.Stop(_roll, _set.FloorChangeSeconds);
                _roll = _player.Play(_set.Get(floor), 0f);
                _floor = floor;
            }

            // 구르는 중에도 규칙서에서 공을 바꿀 수 있다
            if (!_ball.IsOn || _ball.Kind != _view.BallKind) _ball.Start(_view.BallKind);
            _isRolling = true;
            float speed = ball.HoldTicks > 0 || play.IsHitStopped ? 0f : new Vector2((float)ball.VelocityX, (float)ball.VelocityY).magnitude;
            if (play.TimeScale < 1f) speed *= _set.SlowRollScale;
            _player.Adjust(_roll, ball.AirTicks > 0 ? 0f : _set.RollVolumeOf(speed), _set.RollPitchOf(speed));
            _ball.Follow(speed);
        }

        private GolfSoundId FloorAt(Field field, in BallState ball)
        {
            if (_boxLeft > 0f) return GolfSoundId.RollBox;
            if (field.IsOn(ZoneKind.Foil, ball.X, ball.Y)) return GolfSoundId.RollFoil;
            return field.IsOn(ZoneKind.Sand, ball.X, ball.Y) ? GolfSoundId.RollSand : _course.Floor;
        }

        private void StopRoll()
        {
            _isRolling = false;
            _player.Stop(_roll, _set.RollStopSeconds);
            _ball.Stop();
        }

        // 달린 거리만큼 발소리, 모래를 파기 시작할 때 한 번. 겨누는 동안과 느려진 동안, 넣은 뒤에는 발소리가 없다.
        private void UpdateCat(HolePlay play)
        {
            bool isDigging = _view.IsHeroDigging;
            if (isDigging && !_isDigging) Sound(GolfSoundId.SandDig);
            _isDigging = isDigging;

            Vector2 feet = _view.HeroFeet;
            float moved = Vector2.Distance(feet, _lastFeet);
            _lastFeet = feet;
            _stepQuietLeft = Mathf.Max(0f, _stepQuietLeft - Time.deltaTime);
            if (play.TimeScale < 1f || play.IsHitStopped || play.IsHeld || play.Session.IsHoled || moved > LongestStride) return;
            _walked += moved;
            if (_walked < _set.StepLength) return;
            _walked = 0f;
            if (_stepQuietLeft > 0f) return;
            Sound(play.Field.IsOn(ZoneKind.Sand, feet.x, feet.y) ? GolfSoundId.StepSand : _course.Step, 1f, 1f, Mathf.Clamp(feet.x * PanPerUnit, -1f, 1f));
        }

        private static bool IsNapping(Stroke stroke)
        {
            return stroke.CatAt(stroke.LastTick).Mode == CatMode.Napping;
        }

        // 느려지면 곡은 낮은 층만 남고 가르릉이 깔린다. 누르면 가르릉이 커진다.
        private void UpdateSlow(HolePlay play)
        {
            bool isSlow = play.TimeScale < 1f && !play.IsSuspended;
            bool isHeld = play.IsPouncing;
            if (isSlow != _isSlow)
            {
                _isSlow = isSlow;
                _player.SetMusicLayer(isSlow ? 0f : 1f, isSlow ? _set.MusicSlowSeconds : _set.MusicReturnSeconds);
                if (!isSlow)
                {
                    _player.Stop(_purr, _set.PurrOutSeconds);
                    return;
                }

                _purr = _player.Play(_set.Get(GolfSoundId.PouncePurr), 0f);
                _isPurrHeld = !isHeld;
            }

            if (!isSlow || _isPurrHeld == isHeld) return;
            _isPurrHeld = isHeld;
            _player.SetSoundVolume(_purr, isHeld ? _set.PurrHeldVolume : _set.PurrRestVolume, _set.PurrInSeconds);
        }

        private void Sound(GolfSoundId id, float volume = 1f, float pitch = 1f, float pan = 0f)
        {
            _player.Play(_set.Get(id), volume, pitch, pan);
        }
    }
}
