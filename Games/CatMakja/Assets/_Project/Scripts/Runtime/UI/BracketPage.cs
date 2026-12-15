using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 대진표 (허브 §11.1): 네 판의 줄, 고른 판의 이야기 한 토막, 출전. 열면 다음에 할 판이 골라져 있다.
    /// 이긴 판도 다시 할 수 있다 (순한 맛 표시를 지우러 온다). 골목대장배와 매운맛 리그가 같은 화면이고, 엔딩을 본 뒤에는 서로 오간다.
    /// </summary>
    public sealed class BracketPage : MonoBehaviour
    {
        [SerializeField] private CupAsset _cup;

        // 판의 순서
        [SerializeField] private BracketRow[] _rows = Array.Empty<BracketRow>();
        [SerializeField] private GameObject[] _stories = Array.Empty<GameObject>();
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _gentleButton;
        [SerializeField] private Button _backButton;

        // 다른 대회의 표로. 엔딩을 본 뒤에만 보인다.
        [SerializeField] private Button _otherButton;

        // 우승한 뒤에만 보인다
        [SerializeField] private GameObject _champion;

        // 순한 맛 단추가 옆에 서면 출전 단추가 비켜선다
        [SerializeField] private float _asideX = 215f;

        private CupBoard _board;
        private UnityAction[] _picks;
        private int _picked;

        /// <summary>그 판에 나간다. 둘째 값은 순한 맛인가다.</summary>
        public event Action<int, bool> StartRequested;
        public event Action Closed;
        public event Action OtherRequested;

        private void Awake()
        {
            _board = new CupBoard(_cup, Services.Get<CampaignProgress>());
            _picks = new UnityAction[_rows.Length];
            for (int i = 0; i < _picks.Length; i++)
            {
                int index = i;
                _picks[i] = () => Pick(index);
            }
        }

        private void OnEnable()
        {
            for (int i = 0; i < _rows.Length; i++) _rows[i].Button.onClick.AddListener(_picks[i]);
            _startButton.onClick.AddListener(OnStartButtonClicked);
            _gentleButton.onClick.AddListener(OnGentleButtonClicked);
            _backButton.onClick.AddListener(OnBackButtonClicked);
            _otherButton.onClick.AddListener(OnOtherButtonClicked);
            bool hasOther = Services.Get<CampaignProgress>().IsEndingSeen;
            _otherButton.gameObject.SetActive(hasOther);
            var back = (RectTransform)_backButton.transform;
            back.anchoredPosition = new Vector2(hasOther ? -_asideX : 0f, back.anchoredPosition.y);
            _champion.SetActive(_board.IsChampion);
            Pick(Mathf.Min(_board.Next, _rows.Length - 1));
        }

        private void OnDisable()
        {
            for (int i = 0; i < _rows.Length; i++) _rows[i].Button.onClick.RemoveListener(_picks[i]);
            _startButton.onClick.RemoveListener(OnStartButtonClicked);
            _gentleButton.onClick.RemoveListener(OnGentleButtonClicked);
            _backButton.onClick.RemoveListener(OnBackButtonClicked);
            _otherButton.onClick.RemoveListener(OnOtherButtonClicked);
        }

        private void Pick(int index)
        {
            _picked = index;
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i].Show(_board.IsOpen(i), _board.IsWon(i), _board.IsGentleWin(i), i == index);
                _stories[i].SetActive(i == index);
            }

            bool offersGentle = _board.OffersGentle(index);
            _gentleButton.gameObject.SetActive(offersGentle);
            var start = (RectTransform)_startButton.transform;
            start.anchoredPosition = new Vector2(offersGentle ? _asideX : 0f, start.anchoredPosition.y);
        }

        private void OnStartButtonClicked()
        {
            StartRequested?.Invoke(_picked, false);
        }

        private void OnGentleButtonClicked()
        {
            StartRequested?.Invoke(_picked, true);
        }

        private void OnOtherButtonClicked()
        {
            OtherRequested?.Invoke();
        }

        private void OnBackButtonClicked()
        {
            Closed?.Invoke();
        }
    }
}
