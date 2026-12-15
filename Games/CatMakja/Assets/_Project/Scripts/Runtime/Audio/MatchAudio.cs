using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Audio
{
    /// <summary>
    /// 경기의 소리: 시뮬레이션의 사건과 구간을 듣고 효과음, 고양이 목소리, 음악을 튼다. 무엇이 언제 나는지는 전부 여기에 있고, 크기와 겹침의 수는 SO 에 있다.
    /// 경기 중에 할당하지 않는다 (소리의 자리는 OnEnable 이 미리 만든다).
    /// </summary>
    public sealed class MatchAudio : MonoBehaviour
    {
        private const float MaxPan = 0.5f;

        [SerializeField] private MatchRunner _match;
        [SerializeField] private AudioSetAsset _set;

        private readonly SoundHandle[] _rolls = new SoundHandle[World.MaxCats];
        private readonly SoundHandle[] _vacuums = new SoundHandle[World.MaxCats];
        private SoundPlayer _player;
        private EventBus _bus;
        private SoundHandle _charge;
        private SoundHandle _patrol;
        private float _nextBootStep;
        private bool _wasReady;
        private int _lastTick;

        private void OnEnable()
        {
            GameServices.EnsureRegistered();
            _player = GameAudio.EnsureStarted();
            _bus = Services.Get<EventBus>();
            _set.Prepare(_player);
            _match.MatchBegan += OnMatchBegan;
            _match.StageChanged += OnStageChanged;
            _match.SimEventRaised += OnSimEventRaised;
            _match.Advanced += OnAdvanced;
            _bus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            _match.MatchBegan -= OnMatchBegan;
            _match.StageChanged -= OnStageChanged;
            _match.SimEventRaised -= OnSimEventRaised;
            _match.Advanced -= OnAdvanced;
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
            if (_player == null) return;
            StopLoops();
            _player.ResumeSounds();
            _player.SetMusicDuck(1f, 0f);
        }

        private void StopLoops()
        {
            _player.Stop(_charge);
            _player.Stop(_patrol);
            for (int i = 0; i < _rolls.Length; i++)
            {
                _player.Stop(_rolls[i]);
                _player.Stop(_vacuums[i]);
            }
        }

        private void PlayMusic(AudioClip clip, bool isLoop, float fadeSeconds)
        {
            _player.PlayMusic(clip, _set.MusicVolume, isLoop, fadeSeconds);
        }

        private AudioClip MatchMusic()
        {
            return _set.GetMatchMusic(_match.Director.World.Course.Map);
        }

        private void Play(SoundId id)
        {
            _player.Play(_set.Get(id));
        }

        // 판 위의 소리: 왼쪽에서 난 것은 왼쪽에서, 내가 끼지 않은 것은 작게
        private void PlayAt(SoundId id, SimEvent e)
        {
            _player.Play(_set.Get(id), VolumeOf(e), 1f, Pan(e.X));
        }

        // 누구의 것도 아닌 장치의 소리: 내 고양이에게서 멀수록 작다
        private void PlayNear(SoundId id, float x, float y)
        {
            float volume = Hearing(y);
            if (volume > 0f) _player.Play(_set.Get(id), volume, 1f, Pan(x));
        }

        private float Hearing(float y)
        {
            float away = Mathf.Abs(y - _match.Director.World.GetCat(_match.Director.PlayerCat).Y);
            return Mathf.Clamp01(1f - away / _set.HazardHearing);
        }

        private void Say(int cat, CatVoiceId id)
        {
            _player.Play(_match.GetPersona(cat).Voice.Get(id), 1f, 1f, Pan(_match.Director.World.GetCat(cat).X));
        }

        private float VolumeOf(SimEvent e)
        {
            int me = _match.Director.PlayerCat;
            return e.Actor == me || e.Target == me ? 1f : _set.OthersVolume;
        }

        private float Pan(float x)
        {
            return Mathf.Clamp(x * _set.PanPerUnit, -MaxPan, MaxPan);
        }

        private void OnMatchBegan()
        {
            // 다시 하기는 멈춘 채로도, 앞 경기의 끝에서도 온다
            _player.StopAllSounds();
            _player.SetMusicDuck(1f, _set.MusicFadeSeconds);
            for (int cat = 0; cat < _match.Director.World.CatCount; cat++) _match.GetPersona(cat).Voice.Prepare(_player);
            PlayMusic(MatchMusic(), true, _set.MusicFadeSeconds);
        }

        private void OnStageChanged()
        {
            MatchDirector director = _match.Director;
            switch (director.Stage)
            {
                case MatchStage.Lineup:
                case MatchStage.Swap:
                    Play(SoundId.UiCard);
                    break;
                case MatchStage.Sweep:
                    PlayMusic(MatchMusic(), true, _set.MusicFadeSeconds);
                    Say(director.PlayerCat, CatVoiceId.Meow);
                    break;
                case MatchStage.Prep:
                    _lastTick = int.MaxValue;
                    _nextBootStep = 0f;
                    Play(SoundId.MatchReady);
                    break;
                case MatchStage.Run:
                    Play(SoundId.MatchGo);
                    break;
                case MatchStage.HalfEnd:
                    EndTurn();
                    bool isGood = director.FirstRecord.Finished == director.PlayerRuns;
                    Play(isGood ? SoundId.MatchWin : SoundId.MatchLose);
                    Say(director.PlayerCat, isGood ? CatVoiceId.Happy : CatVoiceId.Sad);
                    break;
                case MatchStage.MatchEnd:
                    EndTurn();
                    PlayMusic(director.PlayerWon ? _set.WinMusic : _set.LoseMusic, false, 0f);
                    if (director.PlayerWon) Play(SoundId.Confetti);
                    Say(director.PlayerCat, director.PlayerWon ? CatVoiceId.Happy : CatVoiceId.Sad);
                    break;
            }
        }

        private void EndTurn()
        {
            StopLoops();
            _player.StopMusic(_set.MusicFadeSeconds);
        }

        private void OnSimEventRaised(SimEvent e)
        {
            bool isMine = e.Actor == _match.Director.PlayerCat;
            bool isCharged = (e.Flags & SimEvent.FlagCharged) != 0;
            switch (e.Type)
            {
                case SimEventType.ShoveStart:
                    // 누른 순간부터 차오른다. 짧게 치면 곧 끊겨 시동 소리로 들린다.
                    if (isMine) _charge = _player.Play(_set.Get(SoundId.ChargeBuild));
                    break;
                case SimEventType.LungeStart:
                    if (isMine) _player.Stop(_charge, _set.ChargeCutSeconds);
                    PlayAt(SoundId.ShoveDash, e);
                    if (isCharged) Say(e.Actor, CatVoiceId.Effort);
                    break;
                case SimEventType.Whiff:
                    PlayAt(SoundId.ShoveWhiff, e);
                    break;
                case SimEventType.Hit:
                    bool isHeavy = (e.Flags & SimEvent.FlagCounter) != 0 || e.Value >= _set.HeavyHitPower;
                    PlayAt(isCharged ? SoundId.HitCharge : (isHeavy ? SoundId.HitHeavy : SoundId.HitLight), e);
                    Say(e.Target, isCharged ? CatVoiceId.Fling : CatVoiceId.Startle);
                    break;
                case SimEventType.Bowl:
                    PlayAt(SoundId.HitLight, e);
                    break;
                case SimEventType.Clash:
                    PlayAt(SoundId.Clash, e);
                    break;
                case SimEventType.WallBounce:
                    PlayAt(e.Value >= _set.SlamSpeed ? SoundId.WallSlam : SoundId.WallBounce, e);
                    break;
                case SimEventType.ArmorBounce:
                    PlayAt(SoundId.GritDeflect, e);
                    break;
                case SimEventType.GritGain:
                    PlayAt(SoundId.GritStep1 + Mathf.Clamp(Mathf.RoundToInt(e.Value) - 1, 0, 2), e);
                    break;
                case SimEventType.ArmorOn:
                    PlayAt(SoundId.GritBurst, e);
                    Say(e.Actor, CatVoiceId.Hiss);
                    break;
                case SimEventType.GetUp:
                    PlayAt(SoundId.CatGetUp, e);
                    break;
                case SimEventType.BoxTilt:
                    PlayAt(SoundId.BoxTilt, e);
                    break;
                case SimEventType.BoxCollapse:
                    PlayAt(SoundId.BoxCollapse, e);
                    break;
                case SimEventType.Watchdog:
                    Play(SoundId.CatReturn);
                    break;
                case SimEventType.Finish:
                    Play(SoundId.MatchFinish);
                    break;
                case SimEventType.TimeUp:
                case SimEventType.Decided:
                    Play(SoundId.MatchTimeUp);
                    break;
                default:
                    OnItemEvent(e);
                    OnHazardEvent(e);
                    break;
            }
        }

        private void OnHazardEvent(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.WindWarn:
                    PlayNear(SoundId.WindWarn, e.X, e.Y);
                    break;
                case SimEventType.WindBlow:
                    PlayNear(SoundId.WindBlow, e.X, e.Y);
                    break;
                case SimEventType.BootWarn:
                    PlayNear(SoundId.BootWarn, e.X, e.Y);
                    break;
                case SimEventType.PatrolTurn:
                case SimEventType.GiantYarnStart:
                    PlayNear(SoundId.PatrolWarn, e.X, e.Y);
                    break;
                case SimEventType.HazardBump:
                    PlayAt((MoverKind)e.Flags == MoverKind.Patrol ? SoundId.VacuumBump : SoundId.HitHeavy, e);
                    Say(e.Target, CatVoiceId.Startle);
                    break;
                case SimEventType.Fall:
                    PlayAt(SoundId.CatFall, e);
                    break;
                case SimEventType.FallReturn:
                    PlayAt(SoundId.CatReturn, e);
                    break;
            }
        }

        private void OnItemEvent(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.ItemUsed:
                    PlayUse((ItemKind)Mathf.RoundToInt(e.Value), e);
                    break;
                case SimEventType.YarnThrown:
                    PlayAt(SoundId.YarnThrow, e);
                    break;
                case SimEventType.YarnBounce:
                    PlayAt(SoundId.YarnBounce, e);
                    break;
                case SimEventType.YarnReturned:
                    PlayAt(SoundId.HitLight, e);
                    break;
                case SimEventType.YarnHit:
                    PlayAt(SoundId.YarnHit, e);
                    Say(e.Target, CatVoiceId.Startle);
                    break;
                case SimEventType.ItemBlocked:
                    PlayAt((ItemKind)Mathf.RoundToInt(e.Value) == ItemKind.Vacuum ? SoundId.VacuumBump : SoundId.BoxBlock, e);
                    break;
                case SimEventType.BoxOff:
                    PlayAt(SoundId.BoxBurst, e);
                    break;
                case SimEventType.SpringLaunch:
                    PlayAt(SoundId.SpringLaunch, e);
                    Say(e.Target, CatVoiceId.Fling);
                    break;
                case SimEventType.SpringLand:
                    PlayAt(SoundId.SpringLand, e);
                    break;
                case SimEventType.CucumberScare:
                    PlayAt(SoundId.CucumberScare, e);
                    Say(e.Target, CatVoiceId.Startle);
                    break;
                case SimEventType.VacuumBump:
                    PlayAt(SoundId.VacuumBump, e);
                    Say(e.Target, CatVoiceId.Startle);
                    break;
                case SimEventType.VacuumCrash:
                    PlayAt(SoundId.VacuumBump, e);
                    PlayAt(SoundId.VacuumStop, e);
                    break;
                case SimEventType.VacuumOff:
                    PlayAt(SoundId.VacuumStop, e);
                    break;
            }
        }

        // 털실은 손을 떠날 때 소리가 난다 (YarnThrown)
        private void PlayUse(ItemKind kind, SimEvent e)
        {
            switch (kind)
            {
                case ItemKind.Box:
                    PlayAt(SoundId.BoxPutOn, e);
                    break;
                case ItemKind.Spring:
                    PlayAt(SoundId.SpringPlace, e);
                    break;
                case ItemKind.Cucumber:
                    PlayAt(SoundId.CucumberPlace, e);
                    break;
                case ItemKind.Vacuum:
                    PlayAt(SoundId.VacuumStart, e);
                    break;
            }
        }

        private void OnAdvanced()
        {
            MatchDirector director = _match.Director;
            World world = director.World;
            if (director.Stage == MatchStage.Run)
            {
                FollowCharge(world, world.GetCat(director.PlayerCat));
                CountDown(MatchClock.SecondsLeft(world));
            }

            bool isRunning = director.Stage == MatchStage.Run;
            for (int i = 0; i < world.CatCount; i++)
            {
                FollowRoll(i, world.GetCat(i), isRunning);
                FollowVacuum(i, world.GetCat(i), isRunning);
            }

            FollowHazards(world, isRunning);

            // 결과의 짧은 곡이 끝나면 잔잔한 곡으로 이어, 화면을 오래 봐도 조용해지지 않는다
            if (director.Stage == MatchStage.Result && !_player.IsMusicPlaying) PlayMusic(_set.TitleMusic, true, _set.MusicFadeSeconds);
        }

        private void FollowCharge(World world, CatBody me)
        {
            bool isHolding = me.State == CatState.Windup || me.State == CatState.Charge;

            // 모으다 맞았다
            if (!isHolding) _player.Stop(_charge, _set.ChargeCutSeconds);
            bool isReady = me.State == CatState.Charge && me.HoldTime >= world.Tuning.ChargeMinHold;
            if (isReady && !_wasReady) Play(SoundId.ChargeReady);
            _wasReady = isReady;
        }

        private void CountDown(float left)
        {
            if (left <= _match.Feel.RushSeconds && left > 0f) PlayMusic(_set.RushMusic, true, _set.RushFadeSeconds);
            int second = Mathf.CeilToInt(left);
            if (second < _lastTick && second > 0 && second <= _set.TickSeconds) Play(SoundId.MatchTick);
            _lastTick = second;
        }

        private void FollowRoll(int index, CatBody cat, bool isRunning)
        {
            bool isRolling = isRunning && cat.State == CatState.Roll;
            if (!isRolling)
            {
                _player.Stop(_rolls[index], _set.RollStopSeconds);
                return;
            }

            float speed = Mathf.Sqrt(cat.Vx * cat.Vx + cat.Vy * cat.Vy);
            float power = Mathf.Clamp01(speed / _set.RollFullSpeed);
            float pitch = Mathf.Lerp(_set.RollMinPitch, _set.RollMaxPitch, power);
            if (_player.IsPlaying(_rolls[index])) _player.Adjust(_rolls[index], power, pitch);
            else _rolls[index] = _player.Play(_set.Get(SoundId.CatRoll), power, pitch, Pan(cat.X));
        }

        // 순찰 청소기는 다가올수록 크게 윙윙거리고, 장화는 걸음마다 쿵쿵거린다
        private void FollowHazards(World world, bool isRunning)
        {
            bool isPatrolling = false;
            for (int i = 0; i < world.MoverCount; i++)
            {
                Mover mover = world.GetMover(i);
                if (!isRunning || mover.Phase != HazardPhase.Active) continue;
                if (mover.Kind == MoverKind.Boot && world.ClockSeconds >= _nextBootStep)
                {
                    _nextBootStep = world.ClockSeconds + _set.BootStepSeconds;
                    PlayNear(SoundId.BootStep, mover.X, mover.Y);
                }

                float volume = Hearing(mover.Y) * _set.OthersVolume;
                if (mover.Kind != MoverKind.Patrol || volume <= 0f) continue;
                isPatrolling = true;
                if (_player.IsPlaying(_patrol)) _player.Adjust(_patrol, volume, 1f);
                else _patrol = _player.Play(_set.Get(SoundId.VacuumLoop), volume, 1f, Pan(mover.X));
            }

            if (!isPatrolling) _player.Stop(_patrol, _set.RollStopSeconds);
        }

        private void FollowVacuum(int index, CatBody cat, bool isRunning)
        {
            if (!isRunning || cat.State != CatState.Ride)
            {
                _player.Stop(_vacuums[index], _set.RollStopSeconds);
                return;
            }

            float volume = index == _match.Director.PlayerCat ? 1f : _set.OthersVolume;
            if (!_player.IsPlaying(_vacuums[index])) _vacuums[index] = _player.Play(_set.Get(SoundId.VacuumLoop), volume, 1f, Pan(cat.X));
        }

        private void OnPauseChanged(PauseChanged change)
        {
            if (change.IsPaused) _player.PauseSounds();
            else _player.ResumeSounds();
            _player.SetMusicDuck(change.IsPaused ? _set.PausedMusicScale : 1f, _set.MusicFadeSeconds);
        }
    }
}
