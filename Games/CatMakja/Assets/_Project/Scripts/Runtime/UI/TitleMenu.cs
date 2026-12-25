using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.Core;
using CatGames.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 타이틀의 메뉴. 엔딩 전에는 큰 단추와 설정뿐이고, 스티커북은 첫 장을 얻은 뒤, 오늘의 골목과 자유 대전은 엔딩을 본 뒤 나타난다.
    /// 잠긴 단추를 보여 주지 않는다. 매운맛 리그는 한 판을 이길 때마다 골목에 그 맵의 소품이 하나 놓이고, 다 이기면 주인공이 왕관을 쓴다.
    /// </summary>
    public sealed class TitleMenu : MonoBehaviour
    {
        [SerializeField] private SafeAreaFitter _fitter;
        [SerializeField] private KeyMenu _keys;
        [SerializeField] private CupAsset _league;

        [Header("Buttons")]
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _stickersButton;
        [SerializeField] private Button _dailyButton;
        [SerializeField] private Button _freeButton;

        // 엔딩 전에 맵을 골라 보는 시험용 길 (BuildFeatures.HasMapPicker)
        [SerializeField] private Button _mapPickerButton;

        // 친구와 온라인. 쓸 수 있는 방 서비스가 있을 때만 보인다 (RoomDesk.IsAvailable): 배포 빌드에는 방 서비스가 없어 문도 없다.
        // 보일 때는 시작 단추가 왼쪽으로 비켜 둘이 나란히 선다 (아래 Places 의 _pairStart*).
        [SerializeField] private Button _onlineButton;

        // 헛친 뒤의 굳음을 긴 쪽과 짧은 쪽으로 바꿔 견주는 시험용 단추 (BuildFeatures.HasDevOptions). 글 둘 가운데 지금 값을 보인다.
        [SerializeField] private Button _whiffButton;
        [SerializeField] private GameObject _whiffLongLabel;
        [SerializeField] private GameObject _whiffShortLabel;

        // 큰 단추의 글 둘: 처음이면 시작, 하던 대회가 있으면 이어 하기
        [SerializeField] private GameObject _startLabel;
        [SerializeField] private GameObject _continueLabel;

        // 오늘의 골목에서 오늘 이겼으면 단추에 발도장이 있다
        [SerializeField] private GameObject _todayStamp;

        // 주인공의 왕관
        [SerializeField] private GameObject _crown;

        // 매운맛 리그의 판마다 하나: 이긴 판의 소품이 골목의 담 밑에 놓인다. 새 저장 없이 이긴 기록에서 센다.
        [SerializeField] private GameObject[] _trophies;

        [Header("Places")]
        [SerializeField] private float _asideX = 225f;
        [SerializeField] private float _upperY = 216f;
        [SerializeField] private float _lowerY = 72f;

        // 시작 단추의 폭과 자리: 혼자 설 때 (가운데) 와 친구와 온라인의 곁에 설 때
        [SerializeField] private float _soloStartWidth = 640f;
        [SerializeField] private float _pairStartWidth = 550f;
        [SerializeField] private float _pairStartX = -225f;

        public event Action StartRequested;
        public event Action<TitlePage> PageRequested;

        private void OnEnable()
        {
            _startButton.onClick.AddListener(OnStartButtonClicked);
            _settingsButton.onClick.AddListener(OnSettingsButtonClicked);
            _stickersButton.onClick.AddListener(OnStickersButtonClicked);
            _dailyButton.onClick.AddListener(OnDailyButtonClicked);
            _freeButton.onClick.AddListener(OnFreeButtonClicked);
            _mapPickerButton.onClick.AddListener(OnFreeButtonClicked);
            _whiffButton.onClick.AddListener(OnWhiffButtonClicked);
            _onlineButton.onClick.AddListener(OnOnlineButtonClicked);
            Refresh();
        }

        private void OnDisable()
        {
            _startButton.onClick.RemoveListener(OnStartButtonClicked);
            _settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
            _stickersButton.onClick.RemoveListener(OnStickersButtonClicked);
            _dailyButton.onClick.RemoveListener(OnDailyButtonClicked);
            _freeButton.onClick.RemoveListener(OnFreeButtonClicked);
            _mapPickerButton.onClick.RemoveListener(OnFreeButtonClicked);
            _whiffButton.onClick.RemoveListener(OnWhiffButtonClicked);
            _onlineButton.onClick.RemoveListener(OnOnlineButtonClicked);
        }

        /// <summary>키보드를 듣는가. 메뉴 위에 카드가 떠 있으면 카드가 듣는다.</summary>
        public void SetKeysOn(bool isOn)
        {
            _keys.enabled = isOn;
        }

        private void Refresh()
        {
            var campaign = Services.Get<CampaignProgress>();
            bool isStarted = Services.Get<PlayerProfile>().IsPracticeDone;
            _startLabel.SetActive(!isStarted);
            _continueLabel.SetActive(isStarted);

            bool isOpen = campaign.IsEndingSeen;
            bool hasStickers = isOpen || !Services.Get<StickerBook>().Owned.IsEmpty;
            _dailyButton.gameObject.SetActive(isOpen);
            _freeButton.gameObject.SetActive(isOpen);
            _stickersButton.gameObject.SetActive(hasStickers);
            _mapPickerButton.gameObject.SetActive(!isOpen && BuildFeatures.HasMapPicker);
            _whiffButton.gameObject.SetActive(BuildFeatures.HasDevOptions);
            _onlineButton.gameObject.SetActive(RoomDesk.IsAvailable);
            ShowWhiff();
            var league = new CupBoard(_league, campaign);
            _crown.SetActive(league.IsChampion);
            for (int i = 0; i < _trophies.Length; i++) _trophies[i].SetActive(league.IsWon(i));
            _todayStamp.SetActive(Services.Get<DailyDiary>().TryGet(Services.Get<ITodaySource>().Today, out DailyResult today) && today.IsWon);

            float y = isOpen ? _lowerY : _upperY;
            bool hasDoor = _onlineButton.gameObject.activeSelf;
            _fitter.Rebase(() =>
            {
                Place(_stickersButton, -_asideX, y);
                Place(_settingsButton, hasStickers ? _asideX : 0f, y);
                var start = (RectTransform)_startButton.transform;
                start.anchoredPosition = new Vector2(hasDoor ? _pairStartX : 0f, start.anchoredPosition.y);
                start.sizeDelta = new Vector2(hasDoor ? _pairStartWidth : _soloStartWidth, start.sizeDelta.y);
            });
        }

        private static void Place(Button button, float x, float y)
        {
            ((RectTransform)button.transform).anchoredPosition = new Vector2(x, y);
        }

        private void ShowWhiff()
        {
            bool isShort = Services.Get<DevOptions>().IsWhiffShort;
            _whiffLongLabel.SetActive(!isShort);
            _whiffShortLabel.SetActive(isShort);
        }

        private void OnWhiffButtonClicked()
        {
            var options = Services.Get<DevOptions>();
            options.IsWhiffShort = !options.IsWhiffShort;
            ShowWhiff();
        }

        private void OnStartButtonClicked()
        {
            StartRequested?.Invoke();
        }

        private void OnSettingsButtonClicked()
        {
            PageRequested?.Invoke(TitlePage.Settings);
        }

        private void OnStickersButtonClicked()
        {
            PageRequested?.Invoke(TitlePage.Stickers);
        }

        private void OnDailyButtonClicked()
        {
            PageRequested?.Invoke(TitlePage.Daily);
        }

        private void OnFreeButtonClicked()
        {
            PageRequested?.Invoke(TitlePage.Free);
        }

        private void OnOnlineButtonClicked()
        {
            PageRequested?.Invoke(TitlePage.Online);
        }
    }
}
