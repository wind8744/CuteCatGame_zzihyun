using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// Title 씬의 진입점: 메뉴와 다른 화면들 가운데 하나를 보이고 경기로 보낸다. 메뉴에 무엇이 보이는지는 TitleMenu 가 정한다.
    /// 큰 단추 하나가 이어지는 길이다: 털 → 연습 → 대진표 → 시상식, 그 뒤에는 매운맛 리그. 글자는 씬의 LocalizeStringEvent 가 표에서 채운다.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class TitleScreen : MonoBehaviour
    {
        // 라벨과 글꼴 컴포넌트(순서 0)보다 먼저 깨어나 서비스와 언어를 올린다.
        private const int ExecutionOrder = -100;

        [SerializeField] private CupAsset _cup;
        [SerializeField] private CupAsset _league;
        [SerializeField] private MatchMenuAsset _matches;
        [SerializeField] private PracticeAsset _practice;
        [SerializeField] private AudioSetAsset _audio;
        [SerializeField] private RestPacer _pacer;

        // 앞 화면의 단추를 두 번 두드린 둘째 손이, 같은 자리에 뜬 시작 단추를 누르지 않게 한다 (결과의 다음, 메뉴의 시작)
        [SerializeField] private float _settleSeconds = 0.3f;

        [Header("Menu")]
        [SerializeField] private TitleMenu _menu;

        // 이름은 로고 그림이다. 한국어가 아니면 모두 영어 로고다.
        [SerializeField] private GameObject _koreanLogo;
        [SerializeField] private GameObject _englishLogo;
        [SerializeField] private string _koreanLocaleCode = "ko";

        // 저장을 읽을 때 생긴 일의 한 줄. SaveLoadProblem 의 번호 − 1 이 자리다.
        [SerializeField] private GameObject _notice;
        [SerializeField] private GameObject[] _noticeLines = Array.Empty<GameObject>();
        [SerializeField] private GameObject _saveFailedLine;
        [SerializeField] private GameObject _mapMissingLine;

        [Header("Pages")]
        [SerializeField] private FurPage _fur;
        [SerializeField] private BracketPage _bracket;
        [SerializeField] private BracketPage _leaguePage;
        [SerializeField] private DailyPage _daily;
        [SerializeField] private FreePage _free;
        [SerializeField] private StickerPage _stickers;
        [SerializeField] private OnlinePage _online;
        [SerializeField] private RoomPage _room;
        [SerializeField] private OpeningCard _opening;
        [SerializeField] private SettingsPanel _settings;
        [SerializeField] private CutShow _ending;
        [SerializeField] private CutShow _credits;

        private ISceneFlow _sceneFlow;
        private GameFlow _flow;
        private PlayerProfile _profile;
        private CampaignProgress _campaign;
        private CupBoard _board;
        private StickerBook _book;

        // 방의 주인. 온라인으로 들어가는 문이 없는 빌드에서는 null 이다.
        private RoomDesk _desk;
        private TitlePage _page;
        private bool _isOpened;

        // 털 고르기와 크레딧은 여러 곳에서 온다. 온 곳으로 돌아간다.
        private bool _isFurFromSettings;
        private bool _isCreditsFromSettings;
        private bool _isStarting;
        private float _turnedAt;

        public TitlePage Page => _page;

        /// <summary>화면이 바뀌고 조금 지났다. 그 전의 시작은 듣지 않는다.</summary>
        public bool IsSettled => ScreenClock.Now - _turnedAt >= _settleSeconds;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _sceneFlow = Services.Get<ISceneFlow>();
            _flow = Services.Get<GameFlow>();
            _profile = Services.Get<PlayerProfile>();
            _campaign = Services.Get<CampaignProgress>();
            _board = new CupBoard(_cup, _campaign);
            _book = Services.Get<StickerBook>();
            var ledger = new MatchLedger(
                Services.Get<SaveSystem>(), Services.Get<CourseRecords>(), _book, Services.Get<DailyDiary>(), _board, new CupBoard(_league, _campaign), _matches);
            ledger.CatchUp();
            if (RoomDesk.IsAvailable) _desk = RoomDeskRunner.Ensure();
        }

        private void OnEnable()
        {
            _menu.StartRequested += GoOn;
            _menu.PageRequested += Show;
            _fur.Chosen += OnFurChosen;
            _bracket.StartRequested += OnRoundRequested;
            _bracket.Closed += ShowMenu;
            _bracket.OtherRequested += OnLeagueRequested;
            _leaguePage.StartRequested += OnLeagueRoundRequested;
            _leaguePage.Closed += ShowMenu;
            _leaguePage.OtherRequested += OnCupRequested;
            _daily.StartRequested += OnDayRequested;
            _daily.Closed += ShowMenu;
            _free.StartRequested += OnFreeRequested;
            _free.Closed += ShowMenu;
            _stickers.Closed += ShowMenu;
            _online.Closed += ShowMenu;
            _room.Closed += OnRoomLeft;
            if (_desk != null)
            {
                _desk.Changed += OnDeskChanged;
                _desk.MatchReady += OnOnlineMatchReady;
            }

            _opening.Closed += OnOpeningClosed;
            _settings.Closed += OnSettingsClosed;
            _settings.PracticeRequested += OnPracticeRequested;
            _settings.FurRequested += OnFurRequested;
            _settings.CreditsRequested += OnCreditsRequested;
            _ending.Finished += OnEndingFinished;
            _credits.Finished += OnCreditsFinished;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            OnLocaleChanged(LocalizationSettings.SelectedLocale);
        }

        private void Start()
        {
            GameAudio.EnsureStarted();
            ShowNotice();
            Show(Landing(_flow.Page));

            // 한 번 쓴 화면은 남기지 않는다: 다음에 그냥 열리면 메뉴다
            _flow.Page = TitlePage.Menu;

            // 이 씬이 열리는 사이 방장이 경기를 시작했으면 (알림은 듣기 전에 지나갔다) 그 경기를 연다
            if (_desk != null && _desk.HasPendingMatch) OnOnlineMatchReady();
        }

        private void OnDisable()
        {
            _menu.StartRequested -= GoOn;
            _menu.PageRequested -= Show;
            _fur.Chosen -= OnFurChosen;
            _bracket.StartRequested -= OnRoundRequested;
            _bracket.Closed -= ShowMenu;
            _bracket.OtherRequested -= OnLeagueRequested;
            _leaguePage.StartRequested -= OnLeagueRoundRequested;
            _leaguePage.Closed -= ShowMenu;
            _leaguePage.OtherRequested -= OnCupRequested;
            _daily.StartRequested -= OnDayRequested;
            _daily.Closed -= ShowMenu;
            _free.StartRequested -= OnFreeRequested;
            _free.Closed -= ShowMenu;
            _stickers.Closed -= ShowMenu;
            _online.Closed -= ShowMenu;
            _room.Closed -= OnRoomLeft;
            if (_desk != null)
            {
                _desk.Changed -= OnDeskChanged;
                _desk.MatchReady -= OnOnlineMatchReady;
            }

            _opening.Closed -= OnOpeningClosed;
            _settings.Closed -= OnSettingsClosed;
            _settings.PracticeRequested -= OnPracticeRequested;
            _settings.FurRequested -= OnFurRequested;
            _settings.CreditsRequested -= OnCreditsRequested;
            _ending.Finished -= OnEndingFinished;
            _credits.Finished -= OnCreditsFinished;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) SaveForLeaving();
        }

        /// <summary>
        /// 앱을 떠난다: 저장을 한 번 눌러 쓴다. 온라인의 화면에서는 쓰지 않는다 (M2 검토 8.5): 저장은 내용이 같아도 쓴 시각이 바뀌어,
        /// 코드를 보내러 나갔다 오는 것만으로 파일이 달라진다. 온라인은 저장에 적을 것이 없다. 시험도 이것을 부른다 (배치 모드에는 콜백이 없다).
        /// </summary>
        public void SaveForLeaving()
        {
            if (_page == TitlePage.Online || _page == TitlePage.Room) return;
            Services.Get<SaveSystem>().Save();
        }

        // 타이틀이 열릴 때의 화면. 방 화면은 방이 있어야 열린다: 방이 닫혔으면 들머리가 까닭을 보이고, 온라인이 없는 빌드면 메뉴다.
        private TitlePage Landing(TitlePage page)
        {
            if (page != TitlePage.Online && page != TitlePage.Room) return page;
            if (_desk == null) return TitlePage.Menu;
            if (_desk.Stage == DeskStage.Joined) return TitlePage.Room;
            return _desk.Stage == DeskStage.Idle && page == TitlePage.Room ? TitlePage.Menu : TitlePage.Online;
        }

        private void Show(TitlePage page)
        {
            bool hasTurned = _isOpened && _page != page;
            if (!_isOpened || hasTurned) _turnedAt = ScreenClock.Now;
            _isOpened = true;
            _page = page;
            bool isMenu = page == TitlePage.Menu;
            bool isOpening = isMenu && _campaign.IsEndingSeen && !_book.IsOpeningShown;
            _menu.gameObject.SetActive(isMenu);
            _menu.SetKeysOn(!isOpening);
            _opening.gameObject.SetActive(isOpening);
            _fur.gameObject.SetActive(page == TitlePage.Fur);
            _bracket.gameObject.SetActive(page == TitlePage.Bracket);
            _leaguePage.gameObject.SetActive(page == TitlePage.League);
            _daily.gameObject.SetActive(page == TitlePage.Daily);
            _free.gameObject.SetActive(page == TitlePage.Free);
            _stickers.gameObject.SetActive(page == TitlePage.Stickers);
            _online.gameObject.SetActive(page == TitlePage.Online);
            _room.gameObject.SetActive(page == TitlePage.Room);
            _ending.gameObject.SetActive(page == TitlePage.Ending);
            _credits.gameObject.SetActive(page == TitlePage.Credits);
            if (page == TitlePage.Settings) _settings.Open();
            else _settings.Close();

            // 시상식과 크레딧은 만지지 않고 보는 화면이다
            _pacer.enabled = page != TitlePage.Ending && page != TitlePage.Credits;
            PlaySounds(page, hasTurned, isOpening);
        }

        // 엔딩과 이어지는 크레딧은 한 곡이다. 시상식은 왕관의 나팔로 연다.
        private void PlaySounds(TitlePage page, bool hasTurned, bool isOpening)
        {
            var player = Services.Get<SoundPlayer>();
            bool isEpilogue = page == TitlePage.Ending || page == TitlePage.Credits;
            player.PlayMusic(isEpilogue ? _audio.EndingMusic : _audio.TitleMusic, _audio.MusicVolume, true, _audio.MusicFadeSeconds);
            if (page == TitlePage.Ending)
            {
                _audio.CallDip.Apply(player);
                player.Play(_audio.Get(SoundId.NewsCrown));
                player.Play(_audio.Get(SoundId.Confetti));
            }
            else if (isOpening) player.Play(_audio.Get(SoundId.UiCard));
            else if (hasTurned) player.Play(_audio.Get(SoundId.UiPage));
        }

        // 플레이어가 알아야 할 일의 한 줄 (M1 §4). 저장이 깨졌거나 더 새 버전의 것이면 켤 때 한 번, 지금도 쓸 수 없으면 (디스크가 찼다) 타이틀에 올 때마다 알린다.
        private void ShowNotice()
        {
            GameObject line = FindNotice();
            _notice.SetActive(line != null);
            if (line == null) return;
            foreach (GameObject other in _noticeLines) other.SetActive(other == line);
            _saveFailedLine.SetActive(_saveFailedLine == line);
            _mapMissingLine.SetActive(_mapMissingLine == line);
        }

        private GameObject FindNotice()
        {
            var saves = Services.Get<SaveSystem>();
            int problem = (int)saves.LoadProblem;
            if (problem > 0 && !_flow.IsSaveNoticeShown)
            {
                _flow.IsSaveNoticeShown = true;
                return _noticeLines[problem - 1];
            }

            if (_flow.IsMapMissing)
            {
                _flow.IsMapMissing = false;
                return _mapMissingLine;
            }

            // 그 사이 자리가 났을 수 있다. 다시 써 보고 그래도 안 될 때만 알린다.
            if (saves.IsFailing) saves.Save();
            return saves.IsFailing ? _saveFailedLine : null;
        }

        private void GoOn()
        {
            if (!_profile.HasFur) OpenFur(false);
            else if (!_profile.IsPracticeDone) StartPractice(TitlePage.Bracket);
            else if (_board.IsChampion && !_campaign.IsEndingSeen) Show(TitlePage.Ending);
            else Show(_campaign.IsEndingSeen ? TitlePage.League : TitlePage.Bracket);
        }

        private void OpenFur(bool isFromSettings)
        {
            _isFurFromSettings = isFromSettings;
            Show(TitlePage.Fur);
        }

        private void StartPractice(TitlePage after)
        {
            if (_isStarting || !IsSettled) return;
            _flow.ChoosePractice(after);
            StartMatch();
        }

        private async void StartMatch()
        {
            _isStarting = true;
            try
            {
                // 맵의 그림을 이 화면이 떠 있는 동안 읽는다. 읽지 못한 것은 경기가 알아채고 돌아온다 (GameSession).
                var maps = Services.Get<MapShelf>();
                maps.Request(FindMap());
                while (!maps.IsSettled) await Awaitable.NextFrameAsync(destroyCancellationToken);
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (OperationCanceledException)
            {
                // 그 사이 이 씬이 내려갔다
            }
            catch (Exception exception)
            {
                _isStarting = false;
                CatLog.Exception(exception);
            }
        }

        private MapKind FindMap()
        {
            switch (_flow.Mode)
            {
                case MatchMode.Practice:
                    return _practice.Course.Map;
                case MatchMode.Cup:
                    return _cup.GetRound(_flow.Round).Course.Map;
                case MatchMode.League:
                    return _league.GetRound(_flow.Round).Course.Map;
                case MatchMode.Daily:
                    return MatchPlan.ForDay(_matches, _flow.Day).Course.Map;
                default:
                    return _matches.GetCourse(_flow.Free.Value.Course).Map;
            }
        }

        private void OnLocaleChanged(Locale locale)
        {
            bool isKorean = locale != null && locale.Identifier.Code == _koreanLocaleCode;
            _koreanLogo.SetActive(isKorean);
            _englishLogo.SetActive(!isKorean);
        }

        private void OnLeagueRequested()
        {
            Show(TitlePage.League);
        }

        private void OnCupRequested()
        {
            Show(TitlePage.Bracket);
        }

        private void OnLeagueRoundRequested(int round, bool isGentle)
        {
            if (_isStarting || !IsSettled) return;
            _flow.ChooseLeague(round);
            StartMatch();
        }

        private void OnDayRequested(CalendarDay day)
        {
            if (_isStarting || !IsSettled) return;
            _flow.ChooseDay(day);
            StartMatch();
        }

        private void OnFreeRequested(FreeChoice choice)
        {
            if (_isStarting || !IsSettled) return;
            _flow.ChooseFree(choice);
            StartMatch();
        }

        private void OnOpeningClosed()
        {
            _book.FinishOpening();
            Show(TitlePage.Menu);
        }

        private void OnFurChosen()
        {
            if (_isFurFromSettings) Show(TitlePage.Settings);
            else GoOn();
        }

        private void OnRoundRequested(int round, bool isGentle)
        {
            if (_isStarting || !IsSettled) return;
            _flow.ChooseRound(round, isGentle);
            StartMatch();
        }

        private void OnPracticeRequested()
        {
            StartPractice(TitlePage.Menu);
        }

        private void OnFurRequested()
        {
            OpenFur(true);
        }

        private void OnCreditsRequested()
        {
            _isCreditsFromSettings = true;
            Show(TitlePage.Credits);
        }

        private void OnEndingFinished()
        {
            _campaign.FinishEnding();
            _isCreditsFromSettings = false;
            Show(TitlePage.Credits);
        }

        private void OnCreditsFinished()
        {
            Show(_isCreditsFromSettings ? TitlePage.Settings : TitlePage.Menu);
        }

        private void ShowMenu()
        {
            Show(TitlePage.Menu);
        }

        // 방에서 나왔다: 한 걸음 뒤인 들머리로 간다 (다른 방을 만들거나 들어갈 수 있다)
        private void OnRoomLeft()
        {
            Show(TitlePage.Online);
        }

        // 방에 들어섰으면 방 화면으로, 방이 닫혔으면 까닭을 보이는 들머리로
        private void OnDeskChanged()
        {
            if (_page == TitlePage.Online && _desk.Stage == DeskStage.Joined) Show(TitlePage.Room);
            else if (_page == TitlePage.Room && _desk.Stage != DeskStage.Joined) Show(_desk.Stage == DeskStage.Failed ? TitlePage.Online : TitlePage.Menu);
        }

        // 방장이 경기를 시작했다: 맵을 읽고, 방의 주인이 표를 올리게 한 뒤 경기 씬을 연다. 판이 차려지면 방이 모두를 기다렸다 함께 시작시킨다.
        private async void OnOnlineMatchReady()
        {
            if (_isStarting) return;
            _isStarting = true;
            CancellationToken token = destroyCancellationToken;
            try
            {
                var maps = Services.Get<MapShelf>();
                maps.Request(_desk.PendingMap);
                while (!maps.IsSettled) await Awaitable.NextFrameAsync(token);
                if (!_desk.OpenMatch())
                {
                    // 그 사이 방이 닫혔거나 경기가 거둬졌다
                    _isStarting = false;
                    return;
                }

                _flow.Page = TitlePage.Room;
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (OperationCanceledException)
            {
                // 그 사이 이 씬이 내려갔다
            }
            catch (Exception exception)
            {
                _isStarting = false;
                _desk.DropMatch();
                CatLog.Exception(exception);
            }
        }

        // 설정은 다른 화면으로 넘어갈 때도 닫힌다. 그때는 이미 그 화면이다.
        private void OnSettingsClosed()
        {
            if (_page == TitlePage.Settings) Show(TitlePage.Menu);
        }
    }
}
