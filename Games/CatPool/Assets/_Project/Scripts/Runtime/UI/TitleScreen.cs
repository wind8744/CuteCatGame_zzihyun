using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// Title 씬의 진입점. 시작 단추가 Game 을 열고, 하던 판이 있으면 그 단추가 그렇다고 말한다 (Game 이 그 판부터 연다). 꾸미기와 설정은 여기서만 들어간다:
    /// 옆 당구대의 단추는 Carom 을 연다 (M2 §5.1). 거기도 하던 판이 있으면 둘째 줄이 그렇다고 말한다.
    /// 판이 열려 있지 않으니 바꾼 것이 다음에 여는 판부터 통째로 먹는다.
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _home;
        [SerializeField] private TitleRoom _room;
        [SerializeField] private Button _start;
        [SerializeField] private GameObject _startText;
        [SerializeField] private GameObject _resumeText;
        [SerializeField] private TMP_Text _going;
        [SerializeField] private Button _carom;
        [SerializeField] private TMP_Text _caromLine;
        [SerializeField] private Button _openLooks;
        [SerializeField] private Button _openSettings;
        [SerializeField] private SaveNotice _notice;
        [SerializeField] private LooksPanel _looks;
        [SerializeField] private SettingsPanel _settings;
        [SerializeField] private CreditsPages _credits;

        private ISceneFlow _sceneFlow;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            GameAudio.EnsureStarted();
            _sceneFlow = Services.Get<ISceneFlow>();
        }

        private void OnEnable()
        {
            _start.onClick.AddListener(OnStartClicked);
            _carom.onClick.AddListener(OnCaromClicked);
            _openLooks.onClick.AddListener(OpenLooks);
            _openSettings.onClick.AddListener(OpenSettings);
            _looks.Left += ShowHome;
            _settings.Left += ShowHome;
            _settings.CreditsAsked += OpenCredits;
            _credits.Left += OpenSettings;
        }

        private void OnDisable()
        {
            _start.onClick.RemoveListener(OnStartClicked);
            _carom.onClick.RemoveListener(OnCaromClicked);
            _openLooks.onClick.RemoveListener(OpenLooks);
            _openSettings.onClick.RemoveListener(OpenSettings);
            _looks.Left -= ShowHome;
            _settings.Left -= ShowHome;
            _settings.CreditsAsked -= OpenCredits;
            _credits.Left -= OpenSettings;
        }

        private void Start()
        {
            ShowHome();
        }

        // iOS 는 뒤로 물러난 앱을 알리지 않고 끝낸다. 물러날 때 저장한다.
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Services.Get<SaveSystem>().Save();
            else _notice.Refresh();
        }

        private void OpenLooks() => Open(_looks.Open);

        private void OpenSettings() => Open(_settings.Open);

        private void OpenCredits() => Open(_credits.Open);

        private void Open(Action panel)
        {
            _home.SetActive(false);
            _looks.Close();
            _settings.Close();
            _credits.Close();
            panel();
        }

        private void ShowHome()
        {
            Open(() => _home.SetActive(true));
            _room.Refresh();
            _notice.Refresh();
            SayCarom(Services.Get<CaromBook>().Latest);
            var match = Services.Get<MatchBook>();
            var duo = Services.Get<DuoBook>();

            // 시작을 누르면 열리는 판을 말한다. 둘이서 치다 꺼졌으면 그것이 먼저다 (NightScreen). 끝난 판의 결과가 열릴 때는 이어 할 판이 있다고 말하지 않는다.
            bool isDuo = duo.IsOpen;
            bool isGoing = isDuo ? duo.IsUnfinished : match.IsUnfinished;
            _startText.SetActive(!isGoing);
            _resumeText.SetActive(isGoing);
            _going.gameObject.SetActive(isGoing);
            if (!isGoing) return;
            if (isDuo) SayGoing(GameText.DuoGoing, duo.Hour, duo.State);
            else SayGoing(GameText.TitleGoing, match.Hour, match.State);
        }

        private void SayGoing(string key, int hour, MatchState state)
        {
            _going.text = string.Format(GameText.Find(key), hour, state.Scores[MatchPlay.Me], state.Scores[MatchPlay.Rival]);
        }

        // 끝난 판의 결과가 열릴 때는 이어 할 판이 있다고 말하지 않는다
        private void SayCarom(CaromGoing going)
        {
            _caromLine.text = going == null || !going.IsUnfinished
                ? GameText.Find(GameText.CaromGames)
                : string.Format(GameText.Find(going.IsDuo ? GameText.CaromDuoGoing : GameText.CaromGoing), GameText.Find(GameText.NameOf(going.Deal.Game)), going.State.Scores[CaromPlay.Me], going.State.Scores[CaromPlay.Rival]);
        }

        private void OnStartClicked() => Go(SceneNames.Game);

        private void OnCaromClicked() => Go(SceneNames.Carom);

        private async void Go(string scene)
        {
            // 두 손가락으로 두드려도 한 번이다
            if (_sceneFlow.IsLoading) return;
            try
            {
                await _sceneFlow.LoadAsync(scene);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }
    }
}
