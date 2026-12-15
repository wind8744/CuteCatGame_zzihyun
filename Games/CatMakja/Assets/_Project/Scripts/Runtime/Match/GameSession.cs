using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// Game 씬의 진입점. 서비스를 준비하고, 경기의 모습과 시작·끝을 EventBus 로 옮기고, 화면의 청(멈춤, 다시 하기, 타이틀로)을 받는다.
    /// 화면은 경기를 직접 참조하지 않는다. 기기 설정(조준 보정, 흔들림 줄이기)도 여기서 경기에 건넨다.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class GameSession : MonoBehaviour
    {
        // 화면과 경기(순서 0)보다 먼저 깨어나 서비스와 언어를 올리고, 첫 경기의 시작을 놓치지 않게 먼저 구독한다.
        private const int ExecutionOrder = -100;

        // 장치의 가운데가 화면 밖으로 이만큼 나가기 전에는 몸과 제 느낌표가 보인다 (화면 높이에 대한 비율)
        private const float HazardSeenMargin = 0.05f;

        [SerializeField] private MatchRunner _match;

        private EventBus _bus;
        private ISceneFlow _sceneFlow;
        private DeviceSettings _settings;
        private bool _isLeaving;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _bus = Services.Get<EventBus>();
            _sceneFlow = Services.Get<ISceneFlow>();
            _settings = Services.Get<DeviceSettings>();
        }

        private void OnEnable()
        {
            _match.MatchBegan += OnMatchBegan;
            _match.MatchEnded += OnMatchEnded;
            _match.Advanced += OnAdvanced;
            _match.PausePressed += OnPausePressed;
            _bus.Subscribe<RematchRequested>(OnRematchRequested);
            _bus.Subscribe<LeaveMatchRequested>(OnLeaveMatchRequested);
            _bus.Subscribe<PauseRequested>(OnPauseRequested);
            _bus.Subscribe<ResumeRequested>(OnResumeRequested);
            _bus.Subscribe<SkipRequested>(OnSkipRequested);
            _bus.Subscribe<ShoveTouched>(OnShoveTouched);
            _bus.Subscribe<ItemTouched>(OnItemTouched);
            _bus.Subscribe<ItemPicked>(OnItemPicked);
            _bus.Subscribe<MatchChoiceRequested>(OnMatchChoiceRequested);
        }

        private void OnDisable()
        {
            _match.MatchBegan -= OnMatchBegan;
            _match.MatchEnded -= OnMatchEnded;
            _match.Advanced -= OnAdvanced;
            _match.PausePressed -= OnPausePressed;
            _bus.Unsubscribe<RematchRequested>(OnRematchRequested);
            _bus.Unsubscribe<LeaveMatchRequested>(OnLeaveMatchRequested);
            _bus.Unsubscribe<PauseRequested>(OnPauseRequested);
            _bus.Unsubscribe<ResumeRequested>(OnResumeRequested);
            _bus.Unsubscribe<SkipRequested>(OnSkipRequested);
            _bus.Unsubscribe<ShoveTouched>(OnShoveTouched);
            _bus.Unsubscribe<ItemTouched>(OnItemTouched);
            _bus.Unsubscribe<ItemPicked>(OnItemPicked);
            _bus.Unsubscribe<MatchChoiceRequested>(OnMatchChoiceRequested);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) PauseForLeaving();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) PauseForLeaving();
        }

        /// <summary>앱을 떠났다: 경기를 멈춘다. 돌아와도 계속을 누를 때까지 멈춰 있다. 시험도 이것을 부른다 (배치 모드에는 포커스의 콜백이 없다).</summary>
        public void PauseForLeaving()
        {
            Pause();
        }

        private void Pause()
        {
            if (!_isLeaving && _match.Pause()) _bus.Publish(new PauseChanged(true));
        }

        private void Resume()
        {
            if (_isLeaving || !_match.IsPaused) return;
            _match.Resume();
            _bus.Publish(new PauseChanged(false));
        }

        private void ApplySettings()
        {
            _match.IsAimAssistOn = _settings.IsAimAssistOn;
            _match.SetShakeReduced(_settings.IsReduceShakeOn);
        }

        private MatchFrame ReadFrame()
        {
            MatchDirector director = _match.Director;
            World world = director.World;
            float left = MatchClock.SecondsLeft(world);
            bool runs = director.PlayerRuns;
            CatBody me = world.GetCat(director.PlayerCat);
            float maxCooldown = me.LungeCharged ? world.Tuning.ChargeCooldown : world.Tuning.ShoveCooldown;
            bool countsDown = world.HasChallenge && world.Challenge.Finished;
            bool hasHazard = FindHazard(world, me, out Vector2 hazardView);
            return new MatchFrame
            {
                Stage = director.Stage,
                StageTime = director.StageTime,
                CanSkip = director.CanSkip,
                Half = director.Half,
                PlayerRuns = runs,
                PrepSecondsLeft = world.PrepSecondsLeft,
                ClockSeconds = countsDown ? left : world.ClockSeconds,
                SecondsLeft = left,
                IsRush = director.Stage == MatchStage.Run && left <= _match.Feel.RushSeconds,
                Progress = world.Progress,
                RunnerPlace = Place(world, World.RunnerIndex),
                BlockerPlaceA = Place(world, 1),
                BlockerPlaceB = Place(world, 2),
                HasGhost = director.Half == 1,
                GhostPlace = director.GhostProgress,
                HasRecordPlace = director.Half == 1 && !director.FirstRecord.Finished,
                RecordPlace = director.FirstRecord.Progress,
                Verdict = Verdict(director),
                RunnerView = _match.ViewOf(World.RunnerIndex),
                RunnerAway = new Vector2(world.Runner.X - me.X, world.Runner.Y - me.Y),
                Ours = Score(director, director.PlayerRunsFirst),
                Theirs = Score(director, !director.PlayerRunsFirst),
                Charge = me.State == CatState.Charge || me.State == CatState.Windup ? Mathf.Clamp01(me.HoldTime / world.Tuning.ChargeMaxHold) : 0f,
                ChargeReadyAt = world.Tuning.ChargeMinHold / world.Tuning.ChargeMaxHold,
                Cooldown = maxCooldown > 0f ? Mathf.Clamp01(me.Cooldown / maxCooldown) : 0f,
                Item = director.PlayerItem,
                ItemUses = me.ItemUses,
                ItemUsesFull = me.ItemUsesFull,
                Map = world.Course.Map,
                CourseNumber = _match.CourseNumber,
                Rivals = _match.Rivals,
                HasHazard = hasHazard,
                HazardView = hazardView,
                IsItemReady = director.Stage == MatchStage.Run && me.ItemReady && !me.Boxed && me.State == CatState.Free,
                CardLeft = director.CardLeft,
                ResumeSecondsLeft = _match.ResumeSecondsLeft,
                ResumeSeconds = _match.Feel.ResumeSeconds,
            };
        }

        // 화면 밖에 있고 내 쪽으로 오며 가까운 장치. 화면 안의 것은 바닥의 길 표시가 알린다.
        private bool FindHazard(World world, CatBody me, out Vector2 view)
        {
            view = default;
            float nearest = _match.Feel.HazardPointerRange;
            bool isFound = false;
            for (int i = 0; i < world.MoverCount; i++)
            {
                Mover mover = world.GetMover(i);
                float away = mover.Y - me.Y;
                if (mover.Phase != HazardPhase.Active || Mathf.Abs(away) >= nearest || mover.DirY * away >= 0f) continue;
                Vector2 at = _match.ToView(new Vector2(mover.X, mover.Y));
                if (at.y > -HazardSeenMargin && at.y < 1f + HazardSeenMargin) continue;
                nearest = Mathf.Abs(away);
                view = at;
                isFound = true;
            }

            return isFound;
        }

        private static float Place(World world, int cat)
        {
            return cat < world.CatCount ? Mathf.Clamp01(world.GetCat(cat).Y / world.Course.Length) : 0f;
        }

        // 먼저 달린 팀의 기록은 전반의 것, 나중 팀은 후반의 것이다. 달리는 동안에는 지금까지 간 거리다.
        private static TeamScore Score(MatchDirector director, bool ranFirst)
        {
            if (ranFirst ? director.HasFirstRecord : director.Stage >= MatchStage.MatchEnd)
            {
                TurnRecord record = ranFirst ? director.FirstRecord : director.SecondRecord;
                return new TeamScore(record.Finished, record.Seconds, record.Progress);
            }

            bool isRunning = director.Half == (ranFirst ? 0 : 1);
            return isRunning ? new TeamScore(false, 0f, director.World.Progress) : default;
        }

        private static RecordVerdict Verdict(MatchDirector director)
        {
            if (director.Half == 0 || director.World.Phase != TurnPhase.Done) return RecordVerdict.None;
            if (MatchRules.IsTie(director.FirstRecord, director.SecondRecord)) return RecordVerdict.Tied;
            return director.PlayerWon == director.PlayerRuns ? RecordVerdict.Broken : RecordVerdict.Held;
        }

        private void OnMatchBegan()
        {
            ApplySettings();
            _bus.Publish(new MatchBegan());
        }

        private void OnMatchEnded()
        {
            MatchDirector director = _match.Director;
            _bus.Publish(new MatchEnded(
                director.PlayerWon, MatchRules.IsTie(director.FirstRecord, director.SecondRecord),
                Score(director, director.PlayerRunsFirst), Score(director, !director.PlayerRunsFirst)));
        }

        private void OnAdvanced()
        {
            ApplySettings();
            _bus.Publish(ReadFrame());
        }

        private void OnPausePressed()
        {
            if (_match.IsPaused) Resume();
            else Pause();
        }

        private void OnPauseRequested(PauseRequested request)
        {
            Pause();
        }

        private void OnResumeRequested(ResumeRequested request)
        {
            Resume();
        }

        private void OnSkipRequested(SkipRequested request)
        {
            _match.Skip();
        }

        private void OnShoveTouched(ShoveTouched touch)
        {
            _match.TouchShove();
        }

        private void OnItemTouched(ItemTouched touch)
        {
            _match.TouchItem();
        }

        private void OnItemPicked(ItemPicked pick)
        {
            _match.ChooseItem(pick.Kind);
        }

        private void OnMatchChoiceRequested(MatchChoiceRequested request)
        {
            if (!_isLeaving) _match.ChooseNext(request.Choice);
        }

        private void OnRematchRequested(RematchRequested request)
        {
            if (_isLeaving) return;
            _match.Restart();
        }

        private async void OnLeaveMatchRequested(LeaveMatchRequested request)
        {
            if (_isLeaving) return;
            _isLeaving = true;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Title);
            }
            catch (Exception exception)
            {
                _isLeaving = false;
                CatLog.Exception(exception);
            }
        }
    }
}
