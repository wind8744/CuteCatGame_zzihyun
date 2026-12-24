using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using TMPro;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// Title 씬의 진입점 (허브 §11): 공을 톡 치면 시작하거나 마지막 홀에서 잇는다. 고양이는 털 고르기, 아래에는 설정과 규칙서와 오늘의 홀이다.
    /// 오늘의 홀을 넣고 왔으면 달력을 펴서 발자국을 찍고, 엔딩에서 왔으면 공이 굴러 들어온다.
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        // 굴러 들어온 공이 선 뒤에 소식을 말한다
        private const float NewsDelay = 1.5f;
        private const float FadeTime = 0.15f;
        private const float DailyDelay = 0.6f;
        private const float DailyPopTime = 0.35f;
        private const float DailyPopGrow = 0.12f;
        private const float NotYet = -1f;

        [SerializeField] private TitleRoom _room;
        [SerializeField] private BallTouch _start;
        [SerializeField] private Button _cat;
        [SerializeField] private SoundSetAsset _sounds;

        [Header("Under the ball")]
        [SerializeField] private LocalizeStringEvent _label;
        [Tooltip("The number of the hole to go on with. Hidden on the first run.")]
        [SerializeField] private GameObject _badge;
        [SerializeField] private TMP_Text _number;

        [Header("Bottom row")]
        [SerializeField] private Button _settings;
        [SerializeField] private Button _book;
        [SerializeField] private GameObject _bookMark;
        [SerializeField] private Button _daily;
        [SerializeField] private GameObject _dailyMark;
        [SerializeField] private NewsTag _news;
        [SerializeField] private SaveNotice _notice;

        [Header("Windows")]
        [SerializeField] private SettingsPanel _settingsPanel;
        [SerializeField] private RulebookPanel _bookPanel;
        [SerializeField] private DailyPanel _dailyPanel;
        [SerializeField] private FurPanel _furPanel;
        [Tooltip("Faded out while a window is open.")]
        [SerializeField] private CanvasGroup[] _underWindows = Array.Empty<CanvasGroup>();

        private ISceneFlow _sceneFlow;
        private GameFlow _flow;
        private Rulebook _rules;
        private SeenNews _seen;
        private SoundPlayer _player;
        private float _leaveLeft;
        private bool _isLeaving;
        private float _dailyTime = NotYet;
        private bool _isDailyTold;

        /// <summary>창이 하나라도 떠 있다.</summary>
        public bool IsWindowOpen => _settingsPanel.Window.IsOpen || _bookPanel.Window.IsOpen || _dailyPanel.Window.IsOpen || _furPanel.Window.IsOpen;

        // 창이 떠 있거나 이미 떠나는 중이면 밑의 것은 듣지 않는다
        private bool IsListening => !_isLeaving && !IsWindowOpen && !_sceneFlow.IsLoading;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _sceneFlow = Services.Get<ISceneFlow>();
            _flow = Services.Get<GameFlow>();
            _rules = Services.Get<Rulebook>();
            _seen = Services.Get<SeenNews>();
            _player = GameAudio.EnsureStarted();
            _sounds.Prepare(_player);
            HoleAudio.PlayTitleMusic(_player, _sounds);
        }

        private void OnEnable()
        {
            _start.Held += OnBallHeld;
            _start.Released += OnBallReleased;
            _cat.onClick.AddListener(OnCatClicked);
            _settings.onClick.AddListener(OnSettingsClicked);
            _book.onClick.AddListener(OnBookClicked);
            _daily.onClick.AddListener(OnDailyClicked);
            _settingsPanel.Closed += _settingsPanel.Window.Close;
            _bookPanel.Closed += _bookPanel.Window.Close;
            _bookPanel.HolePicked += OnHolePicked;
            _bookPanel.EndingPicked += OnEndingPicked;
            _bookPanel.BallChosen += _room.ShowBall;
            _dailyPanel.Closed += _dailyPanel.Window.Close;
            _dailyPanel.PlayPressed += OnDailyPlayPressed;
            _furPanel.Closed += _furPanel.Window.Close;
            _furPanel.Chosen += OnFurChosen;
        }

        private void Start()
        {
            _room.Dress();
            _room.ShowBall();
            bool isFirst = Services.Get<CourseProgress>().LastHole == CourseProgress.NoHole;
            _badge.SetActive(!isFirst);
            _number.text = _flow.ResumeHole.ToString();
            LabelText.Show(_label, isFirst ? GameText.TitleStart : GameText.HoleName(_flow.ResumeHole));
            _daily.gameObject.SetActive(_flow.IsDailyOpen);
            if (_flow.IsDailyOpen && _seen.TryTellDaily()) _dailyTime = 0f;
            _notice.Refresh();
            ShowArrival(_flow.TakeArrival());
        }

        private void Update()
        {
            ShowMark(_bookMark, _rules.HasNew || _seen.HasNewBall);
            ShowMark(_dailyMark, _seen.IsDailyNew);
            FadeUnderWindows();
            TellDaily(Time.deltaTime);
            if (!_isLeaving || _leaveLeft <= 0f) return;
            _leaveLeft -= Time.deltaTime;
            if (_leaveLeft <= 0f) LoadGame();
        }

        private void OnDisable()
        {
            _start.Held -= OnBallHeld;
            _start.Released -= OnBallReleased;
            _cat.onClick.RemoveListener(OnCatClicked);
            _settings.onClick.RemoveListener(OnSettingsClicked);
            _book.onClick.RemoveListener(OnBookClicked);
            _daily.onClick.RemoveListener(OnDailyClicked);
            _settingsPanel.Closed -= _settingsPanel.Window.Close;
            _bookPanel.Closed -= _bookPanel.Window.Close;
            _bookPanel.HolePicked -= OnHolePicked;
            _bookPanel.EndingPicked -= OnEndingPicked;
            _bookPanel.BallChosen -= _room.ShowBall;
            _dailyPanel.Closed -= _dailyPanel.Window.Close;
            _dailyPanel.PlayPressed -= OnDailyPlayPressed;
            _furPanel.Closed -= _furPanel.Window.Close;
            _furPanel.Chosen -= OnFurChosen;
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Services.Get<SaveSystem>().Save();
            else _notice.Refresh();
        }

        private static void ShowMark(GameObject mark, bool isNew)
        {
            if (mark.activeSelf != isNew) mark.SetActive(isNew);
        }

        // 창에 반쯤 가린 이름표와 닫기 단추 밑의 단추들은 창이 떠 있는 동안 물러난다
        private void FadeUnderWindows()
        {
            float target = IsWindowOpen ? 0f : 1f;
            foreach (CanvasGroup group in _underWindows)
            {
                if (group.alpha != target) group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / FadeTime);
            }
        }

        // 오늘의 홀이 처음 열렸다: 단추가 한 번 부푼다
        private void TellDaily(float seconds)
        {
            if (_dailyTime < 0f) return;
            _dailyTime += seconds;
            if (_dailyTime < DailyDelay) return;
            if (!_isDailyTold)
            {
                _isDailyTold = true;
                _player.Play(_sounds.Get(GolfSoundId.NewsDaily));
                _player.DipMusic(_sounds.NewsDip, _sounds.NewsDipHold, _sounds.NewsDipReturn);
            }

            float part = Mathf.Clamp01((_dailyTime - DailyDelay) / DailyPopTime);
            float size = 1f + DailyPopGrow * 4f * part * (1f - part);
            if (!Services.Get<DeviceSettings>().IsReduceShakeOn) _daily.transform.localScale = new Vector3(size, size, 1f);
            if (part >= 1f) _dailyTime = NotYet;
        }

        private void ShowArrival(TitleArrival arrival)
        {
            if (arrival.IsFromDaily) _dailyPanel.Open(arrival);
            if (arrival.EndingNews == null) return;
            _room.RollIn();

            // 같은 자리다. 저장이 안 된다는 말이 먼저이고, 새 공은 규칙서 단추의 새 표시로 남는다.
            if (!_notice.isActiveAndEnabled) _news.Show(arrival.EndingNews, 0, NewsDelay);
        }

        private void OnBallHeld()
        {
            if (IsListening) _room.Hold(true);
        }

        // 공이 굴러 나간 뒤에 씬을 부른다. 두 손가락으로 두드려도 한 번이다.
        private void OnBallReleased()
        {
            _room.Hold(false);
            if (!IsListening) return;
            _isLeaving = true;
            _leaveLeft = TitleRoom.LeaveTime;
            _player.Play(_sounds.Get(GolfSoundId.TapMid));
            _room.RollOut();
            _flow.Continue();
        }

        private void OnCatClicked()
        {
            if (!IsListening) return;
            _room.Cheer();
            _furPanel.Window.Open();
        }

        private void OnFurChosen()
        {
            _room.Dress();
            _room.Cheer();
        }

        private void OnSettingsClicked()
        {
            if (IsListening) _settingsPanel.Window.Open();
        }

        private void OnBookClicked()
        {
            if (IsListening) _bookPanel.Open(_flow.ResumeHole);
        }

        private void OnDailyClicked()
        {
            if (IsListening) _dailyPanel.Open(default);
        }

        private void OnHolePicked(int number)
        {
            if (!_isLeaving && _flow.TryPick(number)) LoadGame();
        }

        private void OnEndingPicked()
        {
            if (!_isLeaving && _flow.TryReplayEnding()) LoadGame();
        }

        private void OnDailyPlayPressed()
        {
            if (!_isLeaving && _flow.TryStartDaily()) LoadGame();
        }

        private async void LoadGame()
        {
            _isLeaving = true;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);

                // 아무것도 눌리지 않는 타이틀에 가두지 않는다
                _isLeaving = false;
                _flow.GoToTitle();
                _room.PutBack();
            }
        }
    }
}
