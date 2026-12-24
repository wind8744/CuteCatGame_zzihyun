using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Audio
{
    /// <summary>
    /// 경기의 소리: 느낌의 사건 (MatchFeed.FeelRaised) 과 구간을 듣고 효과음, 고양이 목소리, 음악을 튼다. 무엇이 언제 나는지는 여기에(이어지는 소리는 MatchLoops, 결과 카드부터는 CardAudio),
    /// 크기와 겹침의 수는 SO 에 있다. 다시 보기는 본 경기의 소리를 다시 내지 않고 제 소리 셋(되감기, 영사기, 느린 한 방)만 낸다.
    /// 자리와 자세를 따르는 소리는 보이는 세계를 읽고, 시계의 소리 (막판, 초읽기) 와 판정은 확정된 세계를 읽는다: 되돌아간 예측이 초의 금을 두 번 넘어도 한 번만 난다.
    /// 경기 중에 할당하지 않는다 (소리의 자리는 OnEnable 이 미리 만든다).
    /// </summary>
    public sealed class MatchAudio : MonoBehaviour
    {
        // 화면의 숫자가 3 부터 센다
        private const int CountFrom = 3;

        [SerializeField] private MatchFeed _match;
        [SerializeField] private AudioSetAsset _set;

        private SoundPlayer _player;
        private EventBus _bus;
        private MatchEar _ear;
        private MatchLoops _loops;
        private CatTalk _talk;
        private readonly bool[] _wasGazing = new bool[World.MaxCats];
        private SoundHandle _charge;
        private SoundHandle _replay;
        private bool _wasReady;
        private bool _wasSlow;
        private bool _isRush;
        private bool _isReplayHitDone;
        private bool _isCountingIn;
        private int _lastCount;
        private int _lastTick;

        // 음악을 새로 시작한 횟수: 매번 다른 구절에서 시작한다
        private int _songStarts;

        private void OnEnable()
        {
            GameServices.EnsureRegistered();
            _player = GameAudio.EnsureStarted();
            _bus = Services.Get<EventBus>();
            _set.Prepare(_player);
            _ear = new MatchEar(_match, _set);
            _loops = new MatchLoops(_match, _set, _ear, _player);
            _talk = new CatTalk(_match, _ear, _player);
            _match.MatchBegan += OnMatchBegan;
            _match.StageChanged += OnStageChanged;
            _match.FeelRaised += OnFeelRaised;
            _match.RecordRaised += OnRecordRaised;
            _match.Advanced += OnAdvanced;
            _match.ItemRefused += OnItemRefused;
            _bus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            _match.MatchBegan -= OnMatchBegan;
            _match.StageChanged -= OnStageChanged;
            _match.FeelRaised -= OnFeelRaised;
            _match.RecordRaised -= OnRecordRaised;
            _match.Advanced -= OnAdvanced;
            _match.ItemRefused -= OnItemRefused;
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
            if (_player == null) return;
            _loops.Stop();
            _player.Stop(_charge);
            _player.Stop(_replay);
            _player.ResumeSounds();
            _player.SetMusicDuck(1f, 0f);
        }

        private void PlayMatchMusic()
        {
            MapKind map = _match.State.World.Course.Map;
            AudioClip song = _set.GetMatchMusic(map);
            float start = 0f;
            if (_player.CurrentMusic != song) start = song.length / _set.MusicSections * (_songStarts++ % _set.MusicSections);
            _player.PlayLayeredMusic(song, _set.GetRushLayer(map), _set.MusicVolume, _set.MusicFadeSeconds, start);
            CalmMusic();
        }

        // 막판의 층과 높이를 거둔다
        private void CalmMusic()
        {
            _isRush = false;
            _player.SetMusicLayer(0f, _set.MusicFadeSeconds);
            _player.SetMusicPitch(1f, _set.MusicFadeSeconds);
        }

        private void Play(SoundId id, float volume = 1f, float pitch = 1f)
        {
            _player.Play(_set.Get(id), volume, pitch);
        }

        // 판 위의 소리: 왼쪽에서 난 것은 왼쪽에서, 내가 끼지 않은 것은 작게
        private void PlayAt(SoundId id, in SimEvent e)
        {
            _player.Play(_set.Get(id), _ear.OfEvent(e), 1f, _ear.Pan(e.X));
        }

        // 누구의 것도 아닌 장치의 소리: 내 고양이에게서 멀수록 작다
        private void PlayNear(SoundId id, in SimEvent e)
        {
            float volume = _ear.Near(e.Y);
            if (volume > 0f) _player.Play(_set.Get(id), volume, 1f, _ear.Pan(e.X));
        }

        private bool IsMine(in SimEvent e)
        {
            int me = _match.State.PlayerCat;
            return e.Actor == me || e.Target == me;
        }

        private void OnMatchBegan()
        {
            // 다시 하기는 멈춘 채로도, 앞 경기의 끝에서도 온다
            _player.StopAllSounds();
            _isCountingIn = false;
            _player.SetMusicDuck(1f, _set.MusicFadeSeconds);
            for (int cat = 0; cat < _match.State.World.CatCount; cat++) _match.Cast.PersonaOf(cat).Voice.Prepare(_player);
            BeginTurn();
            PlayMatchMusic();
        }

        private void BeginTurn()
        {
            _lastTick = int.MaxValue;
            _wasReady = false;
            _wasSlow = false;
            for (int i = 0; i < _wasGazing.Length; i++) _wasGazing[i] = false;
            _loops.Begin();
            _talk.Begin();
        }

        private void OnStageChanged()
        {
            IMatchState state = _match.State;
            if (_player.IsPlaying(_replay)) EndReplay();
            switch (state.Stage)
            {
                case MatchStage.Lineup:
                case MatchStage.Swap:
                    Play(SoundId.UiCard);
                    break;
                case MatchStage.Sweep:
                    PlayMatchMusic();
                    _talk.Say(state.FocusCat, CatVoiceId.Meow);
                    break;
                case MatchStage.Prep:
                    BeginTurn();
                    Play(SoundId.MatchReady);
                    break;
                case MatchStage.Run when !_match.IsPractice:
                    Play(SoundId.MatchGo);
                    break;
                case MatchStage.HalfEnd:
                    EndTurn(state.FirstRecord.Finished == state.PlayerRuns);
                    break;
                case MatchStage.MatchEnd:
                    EndTurn(state.PlayerWon);
                    if (state.PlayerWon) Play(SoundId.Confetti);
                    break;
                case MatchStage.Replay:
                    _isReplayHitDone = false;
                    Play(SoundId.ReplayIn);
                    _replay = _player.Play(_set.Get(SoundId.ReplayLoop));
                    break;
            }
        }

        // 승패의 곡은 결과 카드가 뜨는 순간에 나온다 (CardAudio)
        private void EndTurn(bool isGood)
        {
            _loops.Stop();
            _player.Stop(_charge);
            _player.StopMusic(_set.MusicFadeSeconds);
            Play(isGood ? SoundId.MatchWin : SoundId.MatchLose);
            _talk.Say(_match.State.FocusCat, isGood ? CatVoiceId.Happy : CatVoiceId.Sad);
            Play(SoundId.Sparrow);
        }

        private void EndReplay()
        {
            _player.Stop(_replay, _set.RollStopSeconds);
            Play(SoundId.ReplayOut);
        }

        private void OnFeelRaised(SimEvent e)
        {
            bool isCharged = (e.Flags & SimEvent.FlagCharged) != 0;
            if (CrowdMoment.IsBig(e)) Play(SoundId.Sparrow, _ear.OfEvent(e));
            switch (e.Type)
            {
                case SimEventType.ShoveStart:
                    // 누른 순간부터 차오른다. 짧게 치면 곧 끊겨 시동 소리로 들린다.
                    if (e.Actor == _match.State.PlayerCat) _charge = _player.Play(_set.Get(SoundId.ChargeBuild));
                    break;
                case SimEventType.LungeStart:
                    if (e.Actor == _match.State.PlayerCat) _player.Stop(_charge, _set.ChargeCutSeconds);
                    PlayAt(SoundId.ShoveDash, e);
                    if (isCharged) _talk.Say(e.Actor, CatVoiceId.Effort);
                    break;
                case SimEventType.Whiff:
                    PlayAt(SoundId.ShoveWhiff, e);
                    break;
                case SimEventType.Hit:
                    OnHit(e, isCharged);
                    break;
                case SimEventType.Bowl:
                    PlayAt(SoundId.Bowl, e);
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
                    _set.HitDip.Apply(_player);
                    PlayAt(SoundId.GritBurst, e);
                    _talk.Say(e.Actor, CatVoiceId.Hiss);
                    break;
                case SimEventType.ArmorOff:
                    PlayAt(SoundId.GritOff, e);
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
                // 판정의 소리는 기록의 흐름에서 부른다 (OnRecordRaised)
                case SimEventType.Finish:
                case SimEventType.TimeUp:
                case SimEventType.Decided:
                    break;
                default:
                    OnItemEvent(e);
                    OnHazardEvent(e);
                    break;
            }
        }

        // 판정은 확정된 것만 부른다: 예측이 먼저 끝났다가 되돌아와도 한 번이다
        private void OnRecordRaised(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Finish:
                    Call(SoundId.MatchFinish);
                    break;
                case SimEventType.TimeUp:
                    Call(SoundId.MatchTimeUp);
                    break;
                case SimEventType.Decided:
                    // 앞 팀이 완주했으면 그 시간이 다 된 것이고, 아니면 그 자리를 넘은 것이다
                    Call(_match.State.Confirmed.Challenge.Finished ? SoundId.MatchTimeUp : SoundId.RecordBroken);
                    break;
            }
        }

        private void Call(SoundId id)
        {
            _set.CallDip.Apply(_player);
            Play(id);
        }

        private void OnHit(in SimEvent e, bool isCharged)
        {
            bool isHeavy = (e.Flags & SimEvent.FlagCounter) != 0 || e.Value >= _set.HeavyHitPower;
            if (isCharged && IsMine(e)) _set.HitDip.Apply(_player);
            PlayAt(isCharged ? SoundId.HitCharge : (isHeavy ? SoundId.HitHeavy : SoundId.HitLight), e);
            _talk.Say(e.Target, isCharged ? CatVoiceId.Fling : CatVoiceId.Startle);

            // 풍선 날에는 세게 맞은 고양이가 삐이익 날아간다
            if ((isCharged || isHeavy) && _match.IsBouncy) PlayAt(SoundId.BalloonFly, e);
        }

        private void OnHazardEvent(in SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.WindWarn:
                    PlayNear(SoundId.WindWarn, e);
                    break;
                case SimEventType.WindBlow:
                    PlayNear(SoundId.WindBlow, e);
                    break;
                case SimEventType.BootWarn:
                    PlayNear(SoundId.BootWarn, e);
                    break;
                case SimEventType.PatrolTurn:
                    PlayNear(SoundId.PatrolWarn, e);
                    break;
                case SimEventType.GiantYarnStart:
                    // 결승선에서 한 번 나오고 마는 예고라 멀어도 들려야 한다
                    _player.Play(_set.Get(SoundId.GiantYarnWarn), _ear.Others(e.Y), 1f, _ear.Pan(e.X));
                    break;
                case SimEventType.HazardBump:
                    PlayAt(BumpOf((MoverKind)e.Flags), e);
                    _talk.Say(e.Target, CatVoiceId.Startle);
                    break;
                case SimEventType.Fall:
                    PlayAt(SoundId.CatFall, e);
                    break;
                case SimEventType.FallReturn:
                    PlayAt(SoundId.CatReturn, e);
                    break;
            }
        }

        private static SoundId BumpOf(MoverKind kind)
        {
            switch (kind)
            {
                case MoverKind.Patrol: return SoundId.VacuumBump;
                case MoverKind.GiantYarn: return SoundId.GiantYarnBump;
                default: return SoundId.BootBump;
            }
        }

        private void OnItemEvent(in SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.ItemUsed:
                    PlayUse((ItemKind)Mathf.RoundToInt(e.Value), e);
                    break;
                case SimEventType.ItemGone:
                    PlayAt((e.Flags & SimEvent.FlagCleared) != 0 ? SoundId.PropSucked : SoundId.PropGone, e);
                    break;
                case SimEventType.ItemRefill:
                    // 넷이 한꺼번에 찬다: 내 것만 알린다
                    if (e.Actor == _match.State.PlayerCat) Play(SoundId.ItemRefill);
                    break;
                case SimEventType.YarnThrown:
                    PlayAt(SoundId.YarnThrow, e);
                    break;
                case SimEventType.YarnBounce:
                    PlayAt(SoundId.YarnBounce, e);
                    break;
                case SimEventType.YarnReturned:
                    PlayAt(SoundId.YarnReturn, e);
                    break;
                case SimEventType.YarnHit:
                    PlayAt(SoundId.YarnHit, e);
                    _talk.Say(e.Target, CatVoiceId.Startle);
                    break;
                case SimEventType.ItemBlocked:
                    PlayAt((ItemKind)Mathf.RoundToInt(e.Value) == ItemKind.Vacuum ? SoundId.VacuumBump : SoundId.BoxBlock, e);
                    break;
                case SimEventType.BoxOff:
                    PlayAt(SoundId.BoxBurst, e);
                    break;
                case SimEventType.SpringLaunch:
                    PlayAt(SoundId.SpringLaunch, e);
                    _talk.Say(e.Target, CatVoiceId.Fling);
                    break;
                case SimEventType.SpringLand:
                    PlayAt(SoundId.SpringLand, e);
                    break;
                case SimEventType.SpringBump:
                    PlayAt(SoundId.HitLight, e);
                    _talk.Say(e.Target, CatVoiceId.Startle);
                    break;
                case SimEventType.CucumberScare:
                    PlayAt(SoundId.CucumberScare, e);
                    _talk.Say(e.Target, CatVoiceId.Startle);
                    break;
                case SimEventType.VacuumBump:
                    PlayAt(SoundId.VacuumBump, e);
                    _talk.Say(e.Target, CatVoiceId.Startle);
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
        private void PlayUse(ItemKind kind, in SimEvent e)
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
            if (_match.ResumeSecondsLeft > 0f)
            {
                CountIn();
                return;
            }

            if (_isCountingIn)
            {
                _isCountingIn = false;
                _player.ResumeSounds();
            }

            IMatchState state = _match.State;
            World world = state.World;
            if (state.Stage == MatchStage.Run)
            {
                FollowCharge(state, world, state.PlayerCat);
                FollowClock(MatchClock.SecondsLeft(state.Confirmed));
                FollowSlow(state.IsSlow);
                FollowGaze(state, world);
            }

            if (state.Stage == MatchStage.Replay && !_isReplayHitDone && state.Replay.SecondsToMoment <= _set.ReplayHitLead)
            {
                _isReplayHitDone = true;
                Play(SoundId.ReplayHit);
            }

            _loops.Follow();
        }

        // 이어 하기의 3·2·1. 멈춰 둔 효과음은 다 센 뒤에 이어진다.
        private void CountIn()
        {
            int count = Mathf.CeilToInt(_match.ResumeSecondsLeft / _match.Feel.ResumeSeconds * CountFrom);
            if (count == _lastCount) return;
            _lastCount = count;
            Play(SoundId.UiCount, 1f, count == 1 ? _set.LastCountPitch : 1f);
        }

        private void FollowCharge(IMatchState state, World world, int cat)
        {
            // 내가 판에 없는 턴에는 모을 손이 없다. 미리 보이는 시동 (온라인) 도 쥐고 있는 것이다: 세계가 따라올 때까지 끊지 않는다.
            CatBody me = cat >= 0 ? world.GetCat(cat) : null;
            bool isHolding = me != null && (me.State == CatState.Windup || me.State == CatState.Charge || state.IsStarting(cat));

            // 모으다 맞았다
            if (!isHolding) _player.Stop(_charge, _set.ChargeCutSeconds);
            bool isReady = me != null && state.IsChargeReady;
            if (isReady && !_wasReady) Play(SoundId.ChargeReady);
            _wasReady = isReady;
        }

        private void FollowClock(float left)
        {
            if (left <= _match.Feel.RushSeconds && left > 0f && !_isRush)
            {
                _isRush = true;
                Play(SoundId.RushStart);
                _player.SetMusicLayer(1f, _set.RushFadeSeconds);
                _player.SetMusicPitch(_set.RushPitch, _set.RushFadeSeconds);
            }

            int second = Mathf.CeilToInt(left);
            if (second < _lastTick && second > 0 && second <= _set.TickSeconds) Play(SoundId.MatchTick);
            _lastTick = second;
        }

        private void FollowSlow(bool isSlow)
        {
            if (isSlow == _wasSlow) return;
            _wasSlow = isSlow;
            float pitch = _isRush ? _set.RushPitch : 1f;
            if (!isSlow)
            {
                _player.SetMusicPitch(pitch, _set.SlowPitchOutSeconds);
                return;
            }

            Play(SoundId.SlowIn);
            Play(SoundId.Sparrow);
            _set.SlowDip.Apply(_player);
            _player.SetMusicPitch(pitch * _set.SlowPitch, _set.SlowPitchInSeconds);
        }

        // 좌판 앞에서 한눈을 팔기 시작하면 생선에게 말을 건다
        private void FollowGaze(IMatchState state, World world)
        {
            for (int i = 0; i < world.CatCount; i++)
            {
                bool isGazing = state.IsGazing(i);
                if (isGazing && !_wasGazing[i]) _talk.Say(i, CatVoiceId.Meow);
                _wasGazing[i] = isGazing;
            }
        }

        private void OnItemRefused()
        {
            Play(SoundId.UiDeny);
        }

        private void OnPauseChanged(PauseChanged change)
        {
            _isCountingIn = !change.IsPaused && _match.ResumeSecondsLeft > 0f;
            _lastCount = 0;
            if (change.IsPaused) _player.PauseSounds();
            else if (!_isCountingIn) _player.ResumeSounds();
            _player.SetMusicDuck(change.IsPaused ? _set.PausedMusicScale : 1f, _set.MusicFadeSeconds);
        }
    }
}
