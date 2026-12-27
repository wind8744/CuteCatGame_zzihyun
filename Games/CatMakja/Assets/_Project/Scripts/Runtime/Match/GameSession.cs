using System;
using System.Threading;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Net;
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
    /// 방에서 온 경기면 (RoomDesk 가 올린 표) 방의 일을 잇는다 (M2 S6b): 모두가 열 때까지 기다리고, 방장은 결과나 접힘에서 방을 결과 단계로 넘기고,
    /// 결과 카드의 한 판 더와 방으로를 방에 내고, 방이 새 경기를 열면 이 씬을 다시 열고, 방이 고르는 단계로 돌아가면 방 화면으로 나간다.
    /// 방이 없는 온라인 경기 (시험, 자동 대전) 는 끝나거나 접히면 타이틀로 나간다.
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

        // 이 경기를 연 방. 방에서 온 경기가 아니면 null 이다.
        private RoomDesk _desk;

        // 방에서 온 경기의 시리즈 (M2 D5): 길이 (0 이면 방의 경기가 아니다), 몇째 판 (0 부터), 우리와 상대의 승수, 이 판으로 끝났는가
        private int _roomGames;
        private int _roomGame;
        private int _ourWins;
        private int _theirWins;
        private bool _isSeriesOver;
        private bool _hasBegun;
        private bool _isResultShown;

        // 접힌 경기의 창이 "방으로" 를 보이고 있는가 (방이 닫히면 "나가기" 로 고친다)
        private bool _foldGoesToRoom;
        private bool _foldCanRetry;
        private bool _foldIsWaiting;
        private bool _isFoldShown;

        // 이 판의 결과를 남들과 함께 보지 못했다 (손님이 방장을 잃고 혼자 끝냈다): 한 판 더를 고르지 않고 남들을 따른다
        private bool _isUnseen;

        // 방장이 끝까지 함께한 사람 없이 끝낸 시리즈의 판: 승수에 세지 않았다. 방장은 따르는 사람이 아니라 고르는 사람이다 (S7d):
        // 방에 친구가 남아 있으면 같은 판을 다시 하거나 방으로 돌아간다 (방장까지 따르면 방을 되돌릴 사람이 없다).
        private bool _isNotCounted;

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
                if (Services.TryGet(out RoomDesk desk) && desk.Owns(ticket)) _desk = desk;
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
            _bus.Subscribe<QuitRoomRequested>(OnQuitRoomRequested);
            if (_desk == null) return;
            _desk.Changed += OnDeskChanged;
            _desk.MatchReady += OnNextMatchReady;
        }

        private void Start()
        {
            if (_desk == null) return;

            // 방에서 온 경기는 모두가 열 때까지 시작하지 않는다. 오래 걸리면 화면이 알린다.
            // 이 씬이 열리는 사이 방이 닫혔거나 경기가 거둬졌으면 시작할 경기가 없다: 곧바로 나간다.
            // 거둔 뒤에 방장이 벌써 다시 시작했으면 (알림은 이 씬이 듣기 전에 지나갔다) 그 경기를 연다.
            if (_desk.HasPendingMatch) OnNextMatchReady();
            else if (_desk.IsHolding) _bus.Publish(new MatchHeld());
            else OnDeskChanged();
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
            _bus.Unsubscribe<QuitRoomRequested>(OnQuitRoomRequested);
            _people?.Forget();
            if (_desk == null) return;
            _desk.Changed -= OnDeskChanged;
            _desk.MatchReady -= OnNextMatchReady;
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
            _hasBegun = true;
            ApplySettings();
            if (IsOnline && _people == null)
            {
                _people = new OnlinePeople(_match.Online, _bus, _match.OnlineCast);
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
            if (IsOnline)
            {
                _match.DescribeHumans(ref lineup);
                DescribeSeries(ref lineup);
            }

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
            // 방장의 경기가 결과에 닿았다: 방이 결과 단계로 간다 (손님이 부르면 아무 일도 없다)
            _isResultShown = true;
            if (IsOnline)
            {
                // 방이 살아 있는데 혼자 끝낸 판 (M2 §3.8, S7c): 이 결과는 이 기기만의 것이다. 방장이면 시리즈의 승수에 세지 않고 (이긴 팀 없이 끝난 판)
                // 같은 판을 다시 할 수 있게 둔다. 함께한 사람이 있었는지는 마지막 턴이 끝난 순간의 것이다 (S7d): 그 뒤 카드가 뜨기 전에 나간 사람은 함께 끝낸 사람이다.
                // 방장을 잃고 혼자 끝낸 손님은 한 판 더를 고르지 않고 남들을 따른다.
                OnlineDirector online = _match.Online;
                _isNotCounted = IsRoomOpen && _desk.IsHost && _roomGames > RoomMatch.SingleGame && !online.EndedTogether;
                _isUnseen = IsRoomOpen && online.IsAlone;
                _desk?.EndMatch(_ticket, _isNotCounted ? RoomMatch.Voided : online.WinnerTeam);
                if (_isUnseen) _desk.Vote(_ticket, RoomVote.Follow);
                SettleSeries();
            }

            var ready = new ResultReady { Mode = Mode, Next = IsOnline ? RoomNext() : ResultNext.Again, News = _news };
            if (IsOnline)
            {
                ready.Note = RoomNote(ready.Next);
                if (_roomGames > RoomMatch.SingleGame)
                {
                    ready.IsSeries = true;
                    ready.OurWins = _ourWins;
                    ready.TheirWins = _theirWins;
                    ready.RoomGame = _roomGame + 1;
                    ready.IsSeriesOver = _isSeriesOver;
                }
            }

            _run?.Describe(ref ready);
            _bus.Publish(ready);
            _bus.Publish(MatchReadout.End(_match.State));
        }

        private void OnAdvanced()
        {
            ApplySettings();
            if (_desk != null) FollowWhileAlone();
            _bus.Publish(MatchReadout.Frame(_match));
        }

        // 방장을 잃고 혼자 끝내는 중인데 방은 벌써 결과 단계다 (방장의 판이 먼저 끝났다): 내 결과를 기다리지 않고 곧바로 남들을 따른다고 낸다 (S7d).
        // 내지 않으면 남들의 한 판 더가 내 혼자 하는 판이 끝날 때까지 서 있다. 남들이 다음 판을 열면 이 판을 끊고 함께 들어간다 (OnNextMatchReady).
        // 프레임마다 보지만 할당하지 않는다 (뜻이 같으면 방의 주인이 아무것도 하지 않는다).
        private void FollowWhileAlone()
        {
            if (_isResultShown || _isLeaving || !IsRoomOpen || !_match.Online.IsAlone || IsFolded) return;
            if (_desk.Room.State.Phase == RoomPhase.Result) _desk.Vote(_ticket, RoomVote.Follow);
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
                // 씬이 넘어가는 사이에 눌린 단추는 듣지 않는다 (다음 경기가 열리고 있거나 이미 나가는 중이다)
                if (_isLeaving) return;

                // 큰 단추가 하는 일 그대로다: 한 판 더를 방에 내거나 (모두가 내면 방이 새 경기를 연다), 방으로 가거나, 나간다
                if (_isResultShown && IsVote(RoomNext()))
                {
                    _desk.Vote(_ticket, RoomVote.Again);
                    PublishRoomResult();
                }
                else if (IsFolded && !_isResultShown)
                {
                    // 접힘 창의 "다시 하기": 이긴 팀 없이 끝난 판을 같은 번호로 다시 한다 (고른 사람이 모두 내면 방이 연다)
                    if (IsRoomOpen && _desk.IsVoided(_ticket))
                    {
                        _desk.Vote(_ticket, RoomVote.Again);
                        ShowFold();
                    }
                }
                else
                {
                    LeaveOnline();
                }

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
            if (IsOnline) LeaveOnline();
            else Leave();
        }

        // 결과 카드의 "나가기": 방에서 아예 나간다
        private void OnQuitRoomRequested(QuitRoomRequested request)
        {
            if (!_isLeaving) QuitRoom();
        }

        // 온라인 경기가 접혔다 (어긋남, 방장을 잃음, 내 자리를 넘겨받음). 화면이 까닭을 보인 뒤에 나가기를 청한다 (LeaveMatchRequested).
        // 방장의 접힌 경기는 방에서도 끝난 경기다.
        private void OnOnlineFolded()
        {
            // 이미 나가는 중이면 창을 띄우지 않는다 (씬이 내려가는 사이에 깜빡 뜬다)
            if (_isLeaving) return;
            _desk?.EndMatch(_ticket, RoomMatch.Voided);
            if (_people == null)
            {
                LeaveOnline();
                return;
            }

            ShowFold();
        }

        // 접힘 창을 지금의 방에 맞춘다 (접힌 때, 그 뒤 방의 사정이 바뀔 때마다). 단추가 하는 일:
        // 방이 살아 있으면 "방으로", 그 판이 방에서도 이긴 팀 없이 끝났으면 (방장 쪽이 접혔다) "다시 하기" 도.
        // 방장의 경기는 끝까지 갔으면 (이 기기에서만 접혔다) 결과를 보지 못한 사람이다: 남들을 따른다고 방에 낸다 (막지도 끌지도 않는다).
        private void ShowFold()
        {
            bool goesToRoom = IsRoomOpen;
            bool canRetry = goesToRoom && _desk.IsVoided(_ticket);
            if (goesToRoom && !canRetry && _desk.IsCurrent(_ticket) && _desk.Room.State.Phase == RoomPhase.Result) _desk.Vote(_ticket, RoomVote.Follow);
            bool isWaiting = canRetry && _desk.Wish == RoomVote.Again;
            if (_isFoldShown && goesToRoom == _foldGoesToRoom && canRetry == _foldCanRetry && isWaiting == _foldIsWaiting) return;
            _isFoldShown = true;
            _foldGoesToRoom = goesToRoom;
            _foldCanRetry = canRetry;
            _foldIsWaiting = isWaiting;
            _people.ShowFold(goesToRoom, canRetry, isWaiting);
        }

        // 끝났거나 접힌 경기에서 방으로 돌아가며 방에 내는 뜻. 결과를 본 사람의 "방으로" 는 모두를 방으로 부른다 (시리즈를 접는다).
        // 결과를 보지 못한 사람 (혼자 끝냈다, 이 기기에서만 접혔다) 이 먼저 방으로 가는 것은 남들을 따르겠다는 뜻이다: 남의 판을 접지 않는다.
        // 이긴 팀 없이 끝난 판의 접힘 창에서는 "다시 하기" 와 "방으로" 가운데 고른 것이다.
        private RoomVote ExitVote()
        {
            if (_isResultShown) return _isUnseen ? RoomVote.Follow : RoomVote.Lobby;
            return _desk.IsVoided(_ticket) ? RoomVote.Lobby : RoomVote.Follow;
        }

        // 온라인 경기에서 나가는 길. 경기가 끝났거나 접혔고 방이 살아 있으면 방으로 돌아간다 (방에 "방으로" 를 낸다).
        // 한창인 경기에서 나가는 것은 방에서 나가는 것이다: 남은 사람은 AI 와 끝까지 한다. 닫힌 방에서 나오면 들머리가 까닭과 다음 행동을 보인다.
        private void LeaveOnline()
        {
            // 씬이 넘어가는 사이에 눌린 단추는 듣지 않는다: 다음 경기가 열리는 중에 방에 "방으로" 를 내거나 방에서 나가지 않는다
            if (_isLeaving) return;
            if (_desk == null)
            {
                Leave();
                return;
            }

            bool isOver = _isResultShown || IsFolded;
            if (IsRoomOpen && isOver)
            {
                _desk.Vote(_ticket, ExitVote());
                _flow.Page = TitlePage.Room;
                Leave();
            }
            else if (_desk.Stage == DeskStage.Joined)
            {
                QuitRoom();
            }
            else
            {
                _flow.Page = _desk.Stage == DeskStage.Failed ? TitlePage.Online : TitlePage.Menu;
                Leave();
            }
        }

        // 방에 들어 있는가: 끝났거나 접힌 경기에서 나가면 방으로 돌아간다
        private bool IsRoomOpen => _desk != null && _desk.Stage == DeskStage.Joined;

        private bool IsFolded => _match.Online != null && _match.Online.IsFolded;

        // 방장을 잃고 혼자 끝내는 판이 아직 돌고 있는가
        private bool IsPlayingAlone => _hasBegun && !_isResultShown && !IsFolded && _match.Online != null && _match.Online.IsAlone;

        private void QuitRoom()
        {
            // 경기에서 나간다는 말이 먼저 가고 (감독), 방의 주인이 채널을 잠깐 더 돌린 뒤 닫는다
            _match.LeaveOnline();
            _desk?.Leave();
            _flow.Page = TitlePage.Menu;
            Leave();
        }

        // 결과 카드의 큰 단추가 지금 하는 일: 친구가 방에 있으면 한 판 더 (시리즈의 도중이면 다음 판), 방만 남았으면 방으로, 방이 없으면 나가기
        private ResultNext RoomNext()
        {
            if (_desk == null || _desk.Stage != DeskStage.Joined) return ResultNext.Leave;

            // 혼자 끝낸 판에는 한 판 더가 없다: 방으로 가서 남들을 따른다
            if (_isUnseen || !_desk.HasFriend) return ResultNext.Room;

            // 방장이 세지 않은 판: 방에 남은 친구와 같은 판을 다시 한다
            if (_isNotCounted) return ResultNext.OnlineRetry;
            return _roomGames > RoomMatch.SingleGame && !_isSeriesOver ? ResultNext.OnlineNext : ResultNext.OnlineAgain;
        }

        // 모두가 눌러야 열리는 일인가 (한 판 더, 다음 판, 세지 않은 판을 다시): 방에 뜻을 낸다
        private static bool IsVote(ResultNext next)
        {
            return next == ResultNext.OnlineAgain || next == ResultNext.OnlineNext || next == ResultNext.OnlineRetry;
        }

        // 방에서 온 경기가 시리즈의 몇째 판인가. 대진 카드가 뜰 때의 방을 적어 둔다: 결과 카드는 여기에 이 판의 승패를 더해 보인다
        // (방장의 결과가 손님에게 닿기 전에도 승수가 맞고, 그 뒤에 방이 다음 판으로 넘어가도 흔들리지 않는다).
        private void DescribeSeries(ref LineupReady lineup)
        {
            _roomGames = 0;
            _isSeriesOver = false;
            if (!IsRoomOpen || _desk.Room.State.Phase != RoomPhase.Match) return;
            RoomMatch match = _desk.Room.State.Match;
            if (match.Seed != _match.Online.Plan.Seed) return;
            int team = _match.Online.MyTeam;
            _roomGames = match.Games;
            _roomGame = match.Game;
            _ourWins = match.Wins(team);
            _theirWins = match.Wins(1 - team);
            lineup.RoomGames = _roomGames;
            if (_roomGames <= RoomMatch.SingleGame) return;
            lineup.Game = _roomGame;
            lineup.OurWins = _ourWins;
            lineup.TheirWins = _theirWins;
        }

        // 이 판의 승패를 시리즈에 더한다. 혼자 끝낸 경기 (방장을 잃었다, 방장인데 함께 끝낸 사람이 없다) 는 세지 않는다: 그 결과는 이 기기만의 것이다.
        private void SettleSeries()
        {
            if (_roomGames <= RoomMatch.SingleGame) return;
            if (!IsRoomOpen || _isUnseen || _isNotCounted || _match.Online.IsAlone)
            {
                _roomGames = 0;
                return;
            }

            if (_match.State.PlayerWon) _ourWins++;
            else _theirWins++;
            int need = (_roomGames / 2) + 1;
            _isSeriesOver = _ourWins >= need || _theirWins >= need;
        }

        // 한 판 더를 할 수 없는 까닭의 한마디. 경기가 어떻게 끝났는가 (혼자 끝냈다, AI 가 이어 뛰었다) 가 먼저다.
        private ResultNote RoomNote(ResultNext next)
        {
            ResultNote note = _people != null ? _people.Note : ResultNote.None;
            if (_isNotCounted) note = ResultNote.NotCounted;
            if (_desk == null || note != ResultNote.None || IsVote(next)) return note;
            return next == ResultNext.Room ? ResultNote.FriendLeft : ResultNote.RoomClosed;
        }

        private void PublishRoomResult()
        {
            ResultNext next = RoomNext();
            bool isFriendWaiting = false;
            if (IsVote(next))
            {
                Room room = _desk.Room;
                for (int seat = 0; seat < RoomState.SeatCount; seat++)
                {
                    if (seat != room.MySeat && room.State.IsHuman(seat) && room.State.Vote(seat) == RoomVote.Again) isFriendWaiting = true;
                }
            }

            _bus.Publish(new RoomResultChanged(next, RoomNote(next), _desk.Wish == RoomVote.Again, isFriendWaiting));
        }

        // 방의 사정이 바뀌었다
        private void OnDeskChanged()
        {
            if (_isLeaving) return;
            if (_desk.Stage != DeskStage.Joined)
            {
                // 방이 닫혔다. 시작도 못 한 경기는 더 볼 것이 없다. 한창인 경기는 감독이 스스로 안다 (혼자 끝내거나 접는다).
                // 접힌 경기의 창이 떠 있으면 단추의 글을 고친다: 이제 방으로 가지 못한다.
                if (!_hasBegun) LeaveOnline();
                else if (_isResultShown) PublishRoomResult();
                else if (IsFolded && _people != null) ShowFold();
                return;
            }

            // 방이 고르는 단계로 돌아갔다: 누군가 방으로를 냈거나, 열지 못한 경기를 방장이 거뒀다
            if (_desk.Room.State.Phase == RoomPhase.Lobby)
            {
                // 혼자 끝낸 판의 결과는 이 기기만 본다. 읽는 사이에 방이 고르는 단계로 돌아가도 (남은 사람이 모두 따르는 사람이었다) 카드를 거두지 않는다:
                // 큰 단추가 방으로 간다.
                if (_isUnseen && _isResultShown)
                {
                    PublishRoomResult();
                    return;
                }

                // 혼자 끝내는 중인 판도 끊지 않는다 (S7d): 남들은 방으로 갔다. 끝까지 하면 결과의 큰 단추가 방으로 간다.
                if (IsPlayingAlone) return;

                _flow.Page = TitlePage.Room;
                Leave();
                return;
            }

            if (_isResultShown) PublishRoomResult();
            else if (IsFolded && _people != null) ShowFold();
        }

        // 모두가 한 판 더를 냈다: 방이 새 경기를 열었다. 맵을 읽고 표를 올린 뒤 이 씬을 다시 연다.
        private async void OnNextMatchReady()
        {
            if (_isLeaving) return;
            _isLeaving = true;
            CancellationToken token = destroyCancellationToken;
            try
            {
                // 다음 경기의 맵은 여기서 미리 읽지 않는다 (S7c): 선반은 맵을 하나만 들어, 다른 맵을 청하면 지금 그리고 있는 맵의 그림을 놓는다
                // (이 씬이 내려가기 전에 코스가 사라진다). 새 씬이 경기를 차리며 읽는다.
                if (!_desk.OpenMatch())
                {
                    // 그 사이 방이 닫혔거나 경기가 거둬졌다
                    _isLeaving = false;
                    OnDeskChanged();
                    return;
                }

                while (_sceneFlow.IsLoading) await Awaitable.NextFrameAsync(token);
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (OperationCanceledException)
            {
                // 그 사이 이 씬이 내려갔다
            }
            catch (Exception exception)
            {
                _isLeaving = false;
                _desk.DropMatch();
                CatLog.Exception(exception);
            }
        }

        private void OnMapMissing()
        {
            _flow.IsMapMissing = true;
            _flow.Page = TitlePage.Menu;

            // 방에서 온 경기였으면 방에서도 나간다: 이 기기는 그 경기를 열 수 없고, 방에 남아 있으면 남들이 여는 기한까지 이 기기를 기다린다
            if (_desk != null && _desk.Stage == DeskStage.Joined) _desk.Leave();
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
