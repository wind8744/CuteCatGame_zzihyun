using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// Title 씬의 진입점: 메뉴, 털 고르기, 대진표, 설정, 엔딩, 크레딧 가운데 하나를 보이고 경기로 보낸다.
    /// 큰 단추 하나가 이어지는 길이다: 털 → 연습 → 대진표, 우승했는데 시상식을 못 봤으면 시상식. 글자는 씬의 LocalizeStringEvent 가 표에서 채운다.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class TitleScreen : MonoBehaviour
    {
        // 라벨과 글꼴 컴포넌트(순서 0)보다 먼저 깨어나 서비스와 언어를 올린다.
        private const int ExecutionOrder = -100;

        [SerializeField] private CupAsset _cup;
        [SerializeField] private AudioSetAsset _audio;

        [Header("Menu")]
        [SerializeField] private GameObject _menu;
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _settingsButton;

        // 맵과 상대를 골라 보는 시험용 길 (BuildFeatures.HasMapPicker)
        [SerializeField] private Button _mapPickerButton;

        // 큰 단추의 글 둘: 처음이면 시작, 하던 대회가 있으면 이어 하기
        [SerializeField] private GameObject _startLabel;
        [SerializeField] private GameObject _continueLabel;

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
        [SerializeField] private SettingsPanel _settings;
        [SerializeField] private CutShow _ending;
        [SerializeField] private CutShow _credits;

        private ISceneFlow _sceneFlow;
        private GameFlow _flow;
        private PlayerProfile _profile;
        private CampaignProgress _campaign;
        private CupBoard _board;
        private TitlePage _page;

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
        }

        private void OnEnable()
        {
            _startButton.onClick.AddListener(GoOn);
            _settingsButton.onClick.AddListener(OnSettingsButtonClicked);
            _mapPickerButton.onClick.AddListener(OnMapPickerButtonClicked);
            _fur.Chosen += OnFurChosen;
            _bracket.StartRequested += OnRoundRequested;
            _bracket.Closed += OnBracketClosed;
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
            _startButton.onClick.RemoveListener(GoOn);
            _settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
            _mapPickerButton.onClick.RemoveListener(OnMapPickerButtonClicked);
            _fur.Chosen -= OnFurChosen;
            _bracket.StartRequested -= OnRoundRequested;
            _bracket.Closed -= OnBracketClosed;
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
            _page = page;
            _menu.SetActive(page == TitlePage.Menu);
            _fur.gameObject.SetActive(page == TitlePage.Fur);
            _bracket.gameObject.SetActive(page == TitlePage.Bracket);
            _ending.gameObject.SetActive(page == TitlePage.Ending);
            _credits.gameObject.SetActive(page == TitlePage.Credits);
            if (page == TitlePage.Settings) _settings.Open();
            else _settings.Close();

            bool isStarted = _board.Next > 0 || _profile.IsPracticeDone;
            _startLabel.SetActive(!isStarted);
            _continueLabel.SetActive(isStarted);
            _mapPickerButton.gameObject.SetActive(BuildFeatures.HasMapPicker);

            bool isCeremony = page == TitlePage.Ending;
            Services.Get<SoundPlayer>().PlayMusic(isCeremony ? _audio.WinMusic : _audio.TitleMusic, _audio.MusicVolume, !isCeremony, _audio.MusicFadeSeconds);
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
            else Show(TitlePage.Bracket);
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

        private void OnSettingsButtonClicked()
        {
            Show(TitlePage.Settings);
        }

        private void OnMapPickerButtonClicked()
        {
            if (_isStarting) return;
            _flow.ChooseFree();
            StartMatch();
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

        private void OnBracketClosed()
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
