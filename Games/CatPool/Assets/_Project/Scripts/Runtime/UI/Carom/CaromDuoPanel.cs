using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Core;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 둘이서 칠 판을 고르는 쪽 (M2 §5.11): 놀이, 편마다의 목표, 삼구면 쿠션 수. 편은 표시 (주황 점, 파란 세모) 와 고양이로 보인다.
    /// 하던 판과 같은 것을 고르면 시작 대신 이어 하기가 선다. 여기서는 고르기만 한다 (BeadBoard 와 같다).
    /// </summary>
    public sealed class CaromDuoPanel : MonoBehaviour
    {
        [SerializeField] private CatLooksAsset _looks;
        [SerializeField] private Image _mine;
        [SerializeField] private Button _back;

        [Tooltip("Four, then Three.")]
        [SerializeField] private ChoiceButton[] _games;

        [Tooltip("The orange dot's, then the blue triangle's. So are the next two.")]
        [SerializeField] private Button[] _less;
        [SerializeField] private Button[] _more;
        [SerializeField] private TMP_Text[] _targets;
        [SerializeField] private GameObject _cushionRow;

        [Tooltip("Two, then three.")]
        [SerializeField] private ChoiceButton[] _cushions;
        [SerializeField] private Button _play;
        [SerializeField] private Button _resume;
        [SerializeField] private CaromFold _fold;
        [SerializeField] private TapGuard _guard;

        private CaromBook _book;
        private CaromDeal _deal;

        /// <summary>구슬판으로 돌아간다.</summary>
        public event Action<CaromGame> Left;

        /// <summary>이 판을 새로 치겠다. 하던 판이 있었으면 접겠다고 답한 뒤다.</summary>
        public event Action<CaromDeal> Played;
        public event Action Resumed;

        /// <summary>지금 고른 것 (시험이 본다).</summary>
        internal CaromDeal Deal => _deal;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            _book = Services.Get<CaromBook>();
        }

        private void OnEnable()
        {
            foreach (ChoiceButton game in _games) game.Pressed += OnGamePressed;
            foreach (ChoiceButton cushions in _cushions) cushions.Pressed += OnCushionsPressed;
            _less[0].onClick.AddListener(OnFirstLessClicked);
            _more[0].onClick.AddListener(OnFirstMoreClicked);
            _less[1].onClick.AddListener(OnSecondLessClicked);
            _more[1].onClick.AddListener(OnSecondMoreClicked);
            _back.onClick.AddListener(OnBackClicked);
            _play.onClick.AddListener(OnPlayClicked);
            _resume.onClick.AddListener(OnResumeClicked);
            _fold.Folded += Begin;
        }

        private void OnDisable()
        {
            foreach (ChoiceButton game in _games) game.Pressed -= OnGamePressed;
            foreach (ChoiceButton cushions in _cushions) cushions.Pressed -= OnCushionsPressed;
            _less[0].onClick.RemoveListener(OnFirstLessClicked);
            _more[0].onClick.RemoveListener(OnFirstMoreClicked);
            _less[1].onClick.RemoveListener(OnSecondLessClicked);
            _more[1].onClick.RemoveListener(OnSecondMoreClicked);
            _back.onClick.RemoveListener(OnBackClicked);
            _play.onClick.RemoveListener(OnPlayClicked);
            _resume.onClick.RemoveListener(OnResumeClicked);
            _fold.Folded -= Begin;
        }

        /// <summary>하던 판이 있으면 그것을, 없으면 그 놀이에서 마지막으로 고른 것을 보이며 연다.</summary>
        public void Open(CaromGame game)
        {
            gameObject.SetActive(true);
            CatLooksAsset.Look look = _looks.Mine(WornLooks.Now().Fur);
            _mine.sprite = look.Bust;
            _mine.color = look.Tint;
            Choose(IsUnfinished ? _book.Duo.Deal : _book.DuoDealIn(game));
            _guard.Hold();
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private bool IsUnfinished => _book.Duo != null && _book.Duo.IsUnfinished;

        private void OnGamePressed(ChoiceButton pressed) => Choose(new CaromDeal((CaromGame)Array.IndexOf(_games, pressed), _deal.Target0, _deal.Target1, _deal.Cushions));

        private void OnCushionsPressed(ChoiceButton pressed) => Choose(new CaromDeal(_deal.Game, _deal.Target0, _deal.Target1, CaromDeal.LeastCushions + Array.IndexOf(_cushions, pressed)));

        private void OnFirstLessClicked() => Step(0, -1);

        private void OnFirstMoreClicked() => Step(0, 1);

        private void OnSecondLessClicked() => Step(1, -1);

        private void OnSecondMoreClicked() => Step(1, 1);

        private void Step(int side, int more)
        {
            int target = _deal.TargetOf(side) + more;
            if (!CaromDeal.IsTarget(target)) return;
            Choose(side == CaromPlay.Me ? new CaromDeal(_deal.Game, target, _deal.Target1, _deal.Cushions) : new CaromDeal(_deal.Game, _deal.Target0, target, _deal.Cushions));
        }

        private void OnPlayClicked()
        {
            if (IsUnfinished) _fold.Ask(_book.Duo.Deal.Game);
            else Begin();
        }

        private void Begin() => Played?.Invoke(_deal);

        private void OnResumeClicked() => Resumed?.Invoke();

        private void OnBackClicked() => Left?.Invoke(_deal.Game);

        private void Choose(CaromDeal deal)
        {
            _deal = deal;
            _fold.Close();
            for (int i = 0; i < _games.Length; i++) _games[i].Show(i == (int)deal.Game);
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                _targets[side].text = deal.TargetOf(side).ToString();
                _less[side].interactable = CaromDeal.IsTarget(deal.TargetOf(side) - 1);
                _more[side].interactable = CaromDeal.IsTarget(deal.TargetOf(side) + 1);
            }

            _cushionRow.SetActive(deal.Game == CaromGame.Three);
            for (int i = 0; i < _cushions.Length; i++) _cushions[i].Show(CaromDeal.LeastCushions + i == deal.Cushions);
            bool isGoing = IsUnfinished && _book.Duo.Deal.Equals(deal);
            _play.gameObject.SetActive(!isGoing);
            _resume.gameObject.SetActive(isGoing);
        }
    }
}
