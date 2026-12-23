using UnityEngine;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.Cats;
using CatGames.Core.Audio;

namespace CatGames.CatGolf.Audio
{
    /// <summary>
    /// 한 홀의 소리 (허브 §12, §14): 일어난 일마다 하나씩, 구르는 바닥과 방울의 고리, 느려진 동안의 가르릉, 두 층의 곡.
    /// 섞는 수치는 SoundSetAsset 에 있다. 상태를 읽기만 한다.
    /// </summary>
    public sealed class HoleAudio : MonoBehaviour
    {
        private const int BellCount = 3;
        private const float PanPerUnit = 0.08f;

        // 이보다 느리면 방울이 잦아든다 (u/s)
        private const float BellFullSpeed = 0.9f;

        [SerializeField] private HoleRunner _runner;
        [SerializeField] private SoundSetAsset _set;

        private readonly SoundHandle[] _bells = new SoundHandle[BellCount];
        private SoundPlayer _player;
        private SoundHandle _roll;
        private SoundHandle _purr;
        private bool _isRolling;
        private bool _isOnFoil;
        private bool _isSlow;
        private bool _isPurrHeld;
        private bool _isPaused;
        private float _sleepTalkLeft;
        private int _pounces;
        private int _bellies;

        private void Awake()
        {
            // 서비스는 씬의 진입점(GameScreen)이 올린다. 순서를 믿지 않게 여기서도 확인한다.
            Core.GameServices.EnsureRegistered();
            _player = GameAudio.EnsureStarted();
            _set.Prepare(_player);
        }

        private void OnEnable()
        {
            _runner.Happened += OnHappened;
        }

        private void Start()
        {
            PlayMusic(_player, _set);
        }

        private void LateUpdate()
        {
            HolePlay play = _runner.Play;
            if (play == null || _isPaused) return;
            UpdateRoll(play);
            UpdateSlow(play);
            if (_sleepTalkLeft <= 0f) return;
            _sleepTalkLeft -= Time.deltaTime;
            if (_sleepTalkLeft <= 0f) Sound(GolfSoundId.MochiSleepTalk);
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

        /// <summary>거실의 곡을 두 층으로 튼다. 이미 나고 있으면 그대로 이어진다 (타이틀에서 홀로 넘어갈 때).</summary>
        public static void PlayMusic(SoundPlayer player, SoundSetAsset set)
        {
            player.PlayLayeredMusic(set.MusicLow, set.MusicTop, set.MusicVolume, set.MusicFadeSeconds);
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
            float pan = Mathf.Clamp(moment.Place.x * PanPerUnit, -1f, 1f);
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
                    Sound(GolfSoundId.WallBounce, _set.BumpVolumeOf(moment.Power), 1f, pan);
                    break;
                case MomentKind.BooksBounced:
                    Sound(GolfSoundId.BooksBounce, _set.BumpVolumeOf(moment.Power), 1f, pan);
                    break;
                case MomentKind.BellyEntered:
                    Sound(GolfSoundId.BellyIn, 1f, 1f, pan);
                    if (_bellies++ % _set.SleepTalkEvery == 0) _sleepTalkLeft = _set.SleepTalkDelay;
                    break;
                case MomentKind.BellyLeft:
                    Sound(GolfSoundId.BellyOut, 1f, 1f, pan);
                    break;
                case MomentKind.LippedOut:
                    Sound(GolfSoundId.CupLip);
                    break;
                case MomentKind.Holed:
                    Sound(GolfSoundId.CupIn);
                    break;
                case MomentKind.Restarted:
                    _sleepTalkLeft = 0f;
                    if (moment.Power > 0f) Sound(GolfSoundId.ShotRewind);
                    break;
            }
        }

        // 바닥 고리 하나에 방울 고리 셋을 얹는다. 빠르기로 높이와 크기를 바꾼다.
        private void UpdateRoll(HolePlay play)
        {
            bool isRolling = play.Session.IsRolling && !play.IsSuspended;
            if (!isRolling)
            {
                if (_isRolling) StopRoll();
                return;
            }

            ref readonly BallState ball = ref play.Session.Stroke.Ball;
            bool isOnFoil = play.Field.IsOn(ZoneKind.Foil, ball.X, ball.Y);
            if (!_isRolling)
            {
                _isRolling = true;
                _bells[0] = _player.Play(_set.Get(GolfSoundId.BellSlow), 0f);
                _bells[1] = _player.Play(_set.Get(GolfSoundId.BellMid), 0f);
                _bells[2] = _player.Play(_set.Get(GolfSoundId.BellFast), 0f);
                _isOnFoil = !isOnFoil;
            }

            if (_isOnFoil != isOnFoil)
            {
                _isOnFoil = isOnFoil;
                _player.Stop(_roll, _set.FloorChangeSeconds);
                _roll = _player.Play(_set.Get(isOnFoil ? GolfSoundId.RollFoil : GolfSoundId.RollWood), 0f);
            }

            float speed = ball.HoldTicks > 0 || play.IsHitStopped ? 0f : new Vector2((float)ball.VelocityX, (float)ball.VelocityY).magnitude;
            if (play.TimeScale < 1f) speed *= _set.SlowRollScale;
            _player.Adjust(_roll, ball.AirTicks > 0 ? 0f : _set.RollVolumeOf(speed), _set.RollPitchOf(speed));
            Vector3 mix = _set.BellMixOf(speed) * Mathf.Sqrt(Mathf.Clamp01(speed / BellFullSpeed));
            for (int i = 0; i < BellCount; i++) _player.Adjust(_bells[i], mix[i], 1f);
        }

        private void StopRoll()
        {
            _isRolling = false;
            _player.Stop(_roll, _set.RollStopSeconds);
            for (int i = 0; i < BellCount; i++) _player.Stop(_bells[i], _set.RollStopSeconds);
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
