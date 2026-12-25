using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// Game 씬의 진입점. 서비스를 준비하고, 경기의 모습과 시작·끝을 EventBus 로 옮기고, 화면의 청(멈춤, 다시 하기, 타이틀로)을 받는다.
    /// 화면은 경기를 직접 참조하지 않는다. 기기 설정(조준 보정, 흔들림 줄이기)도 여기서 경기에 건넨다.
    /// 혼자 하는 경기의 진행과 저장을 쥔다. 화면이 받는 모습 (MatchFrame, MatchEnded) 은 MatchReadout 이 읽어 준다: 저장 없는 경기도 같은 것을 쓴다.
    /// 타이틀에서 고른 것(GameFlow)으로 경기의 조건을 만들고, 승패가 정해진 순간 그 결과를 적는다 (MatchLedger).
    /// 온라인 경기의 표 (OnlineTicket) 가 올라와 있으면 그 경기를 차린다 (M2 S4b). 그때는 저장에 아무것도 쓰지 않는다: 장부도 대회도 소품 고르기도 없고,
    /// 멈춤과 다시 하기도 없다. 멈춤 단추는 경기를 세우지 않는 나가기 창을 열고, 사람 일 (이모트, 접힌 까닭) 은 OnlinePeople 이 맡는다.
    /// 끝나거나 접히면 타이틀로 나간다 (방으로 돌아가는 길은 S6 이 만든다).
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class GameSession : MonoBehaviour
    {
        // 화면과 경기(순서 0)보다 먼저 깨어나 서비스와 언어를 올리고, 첫 경기의 시작을 놓치지 않게 먼저 구독한다.
        private const int ExecutionOrder = -100;

        [SerializeField] private MatchRunner _match;
        [SerializeField] private CupAsset _cup;
        [SerializeField] private CupAsset _league;
        [SerializeField] private MatchMenuAsset _menu;
        [SerializeField] private HeroFursAsset _furs;
        [SerializeField] private PracticeAsset _practiceData;

        // 연습일 때만 켠다
        [SerializeField] private PracticeSession _practice;

        private EventBus _bus;
        private ISceneFlow _sceneFlow;
        private DeviceSettings _settings;
        private GameFlow _flow;
        private PlayerProfile _profile;
        private ItemLoadout _loadout;

        private MatchLedger _ledger;

        // 대회나 매운맛 리그의 판일 때만 있다
        private CupRun _run;

        // 방금 끝난 경기로 새로 생긴 것. 결과 카드가 뜰 때 건넨다.
        private MatchNews _news;
        private bool _isLeaving;

        // 온라인 경기의 표. 이 씬이 한 번 쓴다 (꺼내면서 서비스에서 내린다). 없으면 혼자 하는 경기다.
        private OnlineTicket _ticket;

        // 온라인 경기의 사람 일. 경기가 차려진 뒤에 생긴다.
        private OnlinePeople _people;

        private bool IsOnline => _ticket != null;

        // 온라인 경기는 타이틀에서 고른 것과 상관없다: 화면에는 고른 그대로 한 판 (자유 대전) 으로 보인다
        private MatchMode Mode => IsOnline ? MatchMode.Free : _flow.Mode;
        private bool IsPractice => Mode == MatchMode.Practice;

        // 엔딩 전의 자유 대전은 맵을 미리 보는 시험용 길이다 (BuildFeatures.HasMapPicker): 소품이 다 열려 있고 아무것도 적지 않는다
        private bool IsTrial => !IsOnline && _flow.Mode == MatchMode.Free && !Services.Get<CampaignProgress>().IsEndingSeen;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _bus = Services.Get<EventBus>();
            _sceneFlow = Services.Get<ISceneFlow>();
            _settings = Services.Get<DeviceSettings>();
            _flow = Services.Get<GameFlow>();
            _profile = Services.Get<PlayerProfile>();
            _loadout = Services.Get<ItemLoadout>();
            if (BuildFeatures.HasOnlineMatch && Services.TryGet(out OnlineTicket ticket))
            {
                _ticket = ticket;
                Services.Unregister<OnlineTicket>();
            }

            SetUpMatch();
        }

        private void OnEnable()
        {
            _match.MapMissing += OnMapMissing;
            _match.MatchBegan += OnMatchBegan;
            _match.MatchEnded += OnMatchEnded;
            _match.Advanced += OnAdvanced;
            _match.PausePressed += OnPausePressed;
            _match.RestartPressed += OnRestartPressed;
            _match.StageChanged += OnStageChanged;
            _match.ItemChosen += OnItemChosen;
            _match.OnlineFolded += OnOnlineFolded;
            _practice.Finished += OnPracticeFinished;
            _bus.Subscribe<GentleRematchRequested>(OnGentleRematchRequested);
            _bus.Subscribe<RewardTaken>(OnRewardTaken);
            _bus.Subscribe<PracticeSkipRequested>(OnPracticeSkipRequested);
            _bus.Subscribe<RematchRequested>(OnRematchRequested);
            _bus.Subscribe<LeaveMatchRequested>(OnLeaveMatchRequested);
            _bus.Subscribe<PauseRequested>(OnPauseRequested);
            _bus.Subscribe<ResumeRequested>(OnResumeRequested);
            _bus.Subscribe<SkipRequested>(OnSkipRequested);
            _bus.Subscribe<ShoveTouched>(OnShoveTouched);
            _bus.Subscribe<ItemTouched>(OnItemTouched);
            _bus.Subscribe<ItemPicked>(OnItemPicked);
        }

        private void OnDisable()
        {
            _match.MapMissing -= OnMapMissing;
            _match.MatchBegan -= OnMatchBegan;
            _match.MatchEnded -= OnMatchEnded;
            _match.Advanced -= OnAdvanced;
            _match.PausePressed -= OnPausePressed;
            _match.RestartPressed -= OnRestartPressed;
            _match.StageChanged -= OnStageChanged;
            _match.ItemChosen -= OnItemChosen;
            _match.OnlineFolded -= OnOnlineFolded;
            _practice.Finished -= OnPracticeFinished;
            _bus.Unsubscribe<GentleRematchRequested>(OnGentleRematchRequested);
            _bus.Unsubscribe<RewardTaken>(OnRewardTaken);
            _bus.Unsubscribe<PracticeSkipRequested>(OnPracticeSkipRequested);
            _bus.Unsubscribe<RematchRequested>(OnRematchRequested);
            _bus.Unsubscribe<LeaveMatchRequested>(OnLeaveMatchRequested);
            _bus.Unsubscribe<PauseRequested>(OnPauseRequested);
            _bus.Unsubscribe<ResumeRequested>(OnResumeRequested);
            _bus.Unsubscribe<SkipRequested>(OnSkipRequested);
            _bus.Unsubscribe<ShoveTouched>(OnShoveTouched);
            _bus.Unsubscribe<ItemTouched>(OnItemTouched);
            _bus.Unsubscribe<ItemPicked>(OnItemPicked);
            _people?.Forget();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) PauseForLeaving();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) PauseForLeaving();
        }

        /// <summary>앱을 떠났다: 경기를 멈추고 진행을 저장한다. 돌아와도 계속을 누를 때까지 멈춰 있다. 시험도 이것을 부른다 (배치 모드에는 포커스의 콜백이 없다).</summary>
        public void PauseForLeaving()
        {
            // 온라인 경기는 멈추지 않고 적을 것도 없다. 유예를 넘겨 떠나 있으면 방장이 내 자리를 두뇌에 넘긴다 (M2 §3.8).
            if (IsOnline) return;
            Pause();

            // 하던 경기는 적지 않는다: 이대로 꺼지면 없던 일이 된다 (허브 §14.2)
            Services.Get<SaveSystem>().Save();
        }

        // 경기(순서 0)가 깨어나기 전에 무엇을 할지 건넨다
        private void SetUpMatch()
        {
            if (IsOnline)
            {
                // 털과 소품과 짝꿍은 표에 있다 (방이 정했다). 진행과 기록의 저장은 읽지도 쓰지도 않는다.
                _match.PlayOnline(_ticket, _menu, _furs);
                return;
            }

            _match.PlayerLook = _furs.GetLook(_profile.Fur);
            var campaign = Services.Get<CampaignProgress>();
            var cup = new CupBoard(_cup, campaign);
            var league = new CupBoard(_league, campaign);
            _ledger = new MatchLedger(
                Services.Get<SaveSystem>(), Services.Get<CourseRecords>(), Services.Get<StickerBook>(), Services.Get<DailyDiary>(), cup, league, _menu);
            if (!IsPractice && !IsTrial)
            {
                _match.LockedItems = cup.LockedItems;
                _match.Item = cup.Allowed(_loadout.Item);
            }

            switch (_flow.Mode)
            {
                case MatchMode.Practice:
                    _match.Play(MatchPlan.ForPractice(_practiceData), true);
                    _practice.gameObject.SetActive(true);
                    break;
                case MatchMode.Cup:
                    _run = new CupRun(cup, campaign, _flow.Round, _flow.IsGentle);
                    _match.Play(_run.Plan());
                    break;
                case MatchMode.League:
                    _run = new CupRun(league, campaign, _flow.Round, false);
                    _match.Play(_run.Plan());
                    break;
                case MatchMode.Daily:
                    _match.Play(MatchPlan.ForDay(_menu, _flow.Day));
                    break;
                default:
                    _match.Play(MatchPlan.ForFree(_menu, _flow.Free ?? new FreeChoice { Level = _menu.NormalLevel }));
                    break;
            }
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

        private void OnMatchBegan()
        {
            ApplySettings();
            if (IsOnline && _people == null)
            {
                _people = new OnlinePeople(_match.Online, _bus, _match.PlayerLook, _match.RivalLook);
                _people.Listen();
            }

            var lineup = new LineupReady
            {
                Mode = Mode,
                HeroLook = _match.PlayerLook,
                Partner = _match.Partner,
                EnemyRunner = _match.EnemyRunner,
                EnemyMate = _match.EnemyMate,
                PlayerRunsFirst = _match.State.PlayerRunsFirst,
                EnemiesHaveItems = _run == null || _run.Round.EnemiesBringItems,
                LockedItems = _match.LockedItems,
                Mutator = IsOnline ? null : _match.Plan.Mutator,
            };
            _run?.Describe(ref lineup);
            if (IsOnline) _match.DescribeHumans(ref lineup);
            _bus.Publish(lineup);
            _people?.ShowPicks();
            _bus.Publish(new MatchBegan());
        }

        // 승패가 정해진 순간에 적는다: 결과 카드를 기다리지 않으므로 그 사이에 꺼져도 이긴 것은 이긴 것이다
        private void OnStageChanged()
        {
            if (_match.State.Stage != MatchStage.MatchEnd) return;
            _news = default;
            if (IsOnline || IsPractice || IsTrial) return;
            MatchDirector director = _match.Director;
            _news = _ledger.Record(new MatchReport
            {
                Plan = _match.Plan,
                Ours = director.PlayerRecord,
                Theirs = director.EnemyRecord,
                PlayerWon = director.PlayerWon,
                Item = director.PlayerItem,
                Stickers = director.Stickers,
                Day = _flow.Mode == MatchMode.Daily ? _flow.Day : default,
            }, _run);

            // 왕관을 쓴 모습부터 보인다
            if (_news.IsCrowned) _flow.Page = TitlePage.Menu;
        }

        private void OnMatchEnded()
        {
            // 온라인의 한 판 더는 방의 일이다 (S6): 큰 단추는 하는 일 그대로 "나가기" 다
            var ready = new ResultReady { Mode = Mode, Next = IsOnline ? ResultNext.Leave : ResultNext.Again, News = _news };
            if (IsOnline) ready.Note = _people.Note;
            _run?.Describe(ref ready);
            _bus.Publish(ready);
            _bus.Publish(MatchReadout.End(_match.State));
        }

        private void OnAdvanced()
        {
            ApplySettings();
            _bus.Publish(MatchReadout.Frame(_match));
        }

        private void OnPausePressed()
        {
            if (IsOnline) ToggleOnlineMenu();
            else if (_match.IsPaused) Resume();
            else Pause();
        }

        private void OnPauseRequested(PauseRequested request)
        {
            if (IsOnline) ToggleOnlineMenu();
            else Pause();
        }

        private void OnResumeRequested(ResumeRequested request)
        {
            if (IsOnline) _people?.CloseMenu();
            else Resume();
        }

        // 온라인의 멈춤 단추와 Esc: 경기를 세우지 않는 나가기 창을 열고 닫는다
        private void ToggleOnlineMenu()
        {
            if (!_isLeaving) _people?.ToggleMenu();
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

        private void OnItemChosen(ItemKind item)
        {
            if (!IsTrial) _loadout.Choose(item);
        }

        // R 은 실수로 닿기 쉽다: 하던 경기면 멈추고 묻는다. 승패가 난 뒤면 버릴 것이 없다.
        private void OnRestartPressed()
        {
            if (_isLeaving || IsOnline || _match.Director == null) return;
            if (MatchReadout.Verdict(_match.Director) != RecordVerdict.None)
            {
                Restart();
                return;
            }

            Pause();
            if (_match.IsPaused) _bus.Publish(new RestartAsked());
        }

        private void OnRematchRequested(RematchRequested request)
        {
            Restart();
        }

        // 하던 경기면 처음부터 (패배로 세지 않고, 대회라면 도움을 권할 셈에만 넣는다), 승패가 났으면 결과 카드의 큰 단추와 같다
        private void Restart()
        {
            if (IsOnline)
            {
                // 온라인의 한 판 더는 방의 일이다 (S6). 결과 카드의 큰 단추는 "나가기" 다.
                Leave();
                return;
            }

            if (_isLeaving || _match.Director == null) return;
            if (IsPractice)
            {
                _practice.Retry();
            }
            else if (_run != null && _run.IsRecorded)
            {
                GoOn();
            }
            else
            {
                _run?.RestartGame();
                _match.Restart();
            }
        }

        private void GoOn()
        {
            switch (_run.Next)
            {
                case ResultNext.Again:
                    bool isSameLineup = !_run.IsSeries;
                    _run.StartOver(_run.IsGentle);

                    // 방금 본 상대면 카드 없이 바로 다시 (허브 §11.1). 결승은 첫 경기로 돌아가 상대가 바뀐다.
                    if (isSameLineup) _match.Restart();
                    else _match.Play(_run.Plan());
                    break;
                case ResultNext.NextGame:
                    _run.NextGame();
                    _match.Play(_run.Plan());
                    break;
                case ResultNext.Advance when _run.TakeReward(out ItemKind reward):
                    _bus.Publish(new RewardShown(reward));
                    break;
                case ResultNext.Advance:
                    Leave();
                    break;
                case ResultNext.Ending:
                    _flow.Page = TitlePage.Ending;
                    Leave();
                    break;
            }
        }

        private void OnGentleRematchRequested(GentleRematchRequested request)
        {
            if (_isLeaving || _run == null || !_run.OffersGentle) return;
            _run.StartOver(true);
            _match.Play(_run.Plan());
        }

        private void OnRewardTaken(RewardTaken taken)
        {
            Leave();
        }

        private void OnPracticeSkipRequested(PracticeSkipRequested request)
        {
            FinishPractice();
        }

        private void OnPracticeFinished()
        {
            FinishPractice();
        }

        private void FinishPractice()
        {
            if (_isLeaving || !IsPractice) return;
            _profile.FinishPractice();
            _flow.FinishPractice();
            Leave();
        }

        private void OnLeaveMatchRequested(LeaveMatchRequested request)
        {
            Leave();
        }

        // 온라인 경기가 접혔다 (어긋남, 방장을 잃음, 내 자리를 넘겨받음). 화면이 까닭을 보인 뒤에 나가기를 청한다 (LeaveMatchRequested).
        private void OnOnlineFolded()
        {
            if (_people == null) Leave();
            else _people.ShowFold();
        }

        private void OnMapMissing()
        {
            _flow.IsMapMissing = true;
            _flow.Page = TitlePage.Menu;
            Leave();
        }

        private async void Leave()
        {
            if (_isLeaving) return;
            _isLeaving = true;
            _match.LeaveOnline();
            try
            {
                // 이 씬이 열린 바로 그 프레임에 나가면 (맵을 못 읽었을 때) 앞의 전환이 아직 끝나지 않았다
                while (_sceneFlow.IsLoading) await Awaitable.NextFrameAsync();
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
