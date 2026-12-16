using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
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
        [SerializeField] private AudioSetAsset _audio;

        [Header("Menu")]
        [SerializeField] private TitleMenu _menu;

        // 로고 그림은 한국어 이름이다. 다른 언어는 이름을 글자로 적는다.
        [SerializeField] private GameObject _logo;
        [SerializeField] private GameObject _nameLabel;
        [SerializeField] private string _logoLocaleCode = "ko";

        // 저장을 읽을 때 생긴 일의 한 줄. SaveLoadProblem 의 번호 − 1 이 자리다.
        [SerializeField] private GameObject _notice;
        [SerializeField] private GameObject[] _noticeLines = Array.Empty<GameObject>();

        [Header("Pages")]
        [SerializeField] private FurPage _fur;
        [SerializeField] private BracketPage _bracket;
        [SerializeField] private BracketPage _leaguePage;
        [SerializeField] private DailyPage _daily;
        [SerializeField] private FreePage _free;
        [SerializeField] private StickerPage _stickers;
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
        private TitlePage _page;
        private bool _isOpened;

        // 털 고르기와 크레딧은 여러 곳에서 온다. 온 곳으로 돌아간다.
        private bool _isFurFromSettings;
        private bool _isCreditsFromSettings;
        private bool _isStarting;

        public TitlePage Page => _page;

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
            Show(_flow.Page);

            // 한 번 쓴 화면은 남기지 않는다: 다음에 그냥 열리면 메뉴다
            _flow.Page = TitlePage.Menu;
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
            if (isPaused) Services.Get<SaveSystem>().Save();
        }

        private void Show(TitlePage page)
        {
            bool hasTurned = _isOpened && _page != page;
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
            _ending.gameObject.SetActive(page == TitlePage.Ending);
            _credits.gameObject.SetActive(page == TitlePage.Credits);
            if (page == TitlePage.Settings) _settings.Open();
            else _settings.Close();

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

        // 저장이 깨졌거나 더 새 버전의 것이면 한 줄로 알린다 (M1 §4). 원본은 SaveSystem 이 남겨 두었다.
        private void ShowNotice()
        {
            int problem = (int)Services.Get<SaveSystem>().LoadProblem;
            bool isShown = problem > 0 && !_flow.IsSaveNoticeShown;
            _notice.SetActive(isShown);
            if (!isShown) return;
            _flow.IsSaveNoticeShown = true;
            for (int i = 0; i < _noticeLines.Length; i++) _noticeLines[i].SetActive(i == problem - 1);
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
            if (_isStarting) return;
            _flow.ChoosePractice(after);
            StartMatch();
        }

        private async void StartMatch()
        {
            _isStarting = true;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                _isStarting = false;
                CatLog.Exception(exception);
            }
        }

        private void OnLocaleChanged(Locale locale)
        {
            bool hasLogo = locale != null && locale.Identifier.Code == _logoLocaleCode;
            _logo.SetActive(hasLogo);
            _nameLabel.SetActive(!hasLogo);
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
            if (_isStarting) return;
            _flow.ChooseLeague(round);
            StartMatch();
        }

        private void OnDayRequested(CalendarDay day)
        {
            if (_isStarting) return;
            _flow.ChooseDay(day);
            StartMatch();
        }

        private void OnFreeRequested(FreeChoice choice)
        {
            if (_isStarting) return;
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
            if (_isStarting) return;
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

        // 설정은 다른 화면으로 넘어갈 때도 닫힌다. 그때는 이미 그 화면이다.
        private void OnSettingsClosed()
        {
            if (_page == TitlePage.Settings) Show(TitlePage.Menu);
        }
    }
}
