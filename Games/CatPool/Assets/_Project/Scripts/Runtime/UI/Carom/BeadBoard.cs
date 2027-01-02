using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 구슬판 (M2 §5.2): 옆 당구대의 판을 고르는 화면. 놀이 둘, 고양이 셋, 고양이마다 구슬 셋. 밑의 카드가 고른 칸의 목표를 말한다.
    /// 여기서는 고르기만 한다: 무엇을 열지는 CaromScreen 이 듣고 정한다 (벽시계와 NightScreen 의 사이와 같다).
    /// </summary>
    public sealed class BeadBoard : MonoBehaviour
    {
        private const float ClosedSeconds = 2.6f;

        [SerializeField] private CaromHallAsset _hall;
        [SerializeField] private Button _back;

        [Tooltip("Four, then Three.")]
        [SerializeField] private ChoiceButton[] _games;

        [Tooltip("The three steps of the easiest rival, then of the next.")]
        [SerializeField] private BeadCell[] _cells;

        [Tooltip("One line for every rival.")]
        [SerializeField] private TMP_Text[] _habits;
        [SerializeField] private TMP_Text _terms;
        [SerializeField] private TMP_Text _step;
        [SerializeField] private TMP_Text _closed;
        [SerializeField] private Button _play;
        [SerializeField] private Button _resume;
        [SerializeField] private Button _duo;
        [SerializeField] private Button _lessons;
        [SerializeField] private CaromFold _fold;
        [SerializeField] private SaveNotice _notice;
        [SerializeField] private TapGuard _guard;

        private CaromBook _book;
        private CaromCell _picked;
        private float _untilTerms = float.PositiveInfinity;

        public event Action Left;

        /// <summary>그 칸의 판을 새로 치겠다. 하던 판이 있었으면 접겠다고 답한 뒤다.</summary>
        public event Action<CaromCell> Played;
        public event Action Resumed;

        /// <summary>둘이서 칠 판을 고르러 간다. 보고 있던 놀이를 함께 준다.</summary>
        public event Action<CaromGame> DuoAsked;
        public event Action<CaromGame> LessonsAsked;

        /// <summary>지금 고른 칸 (시험과 말로 치는 창구가 본다).</summary>
        internal CaromCell Picked => _picked;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            _book = Services.Get<CaromBook>();
        }

        private void OnEnable()
        {
            foreach (BeadCell cell in _cells) cell.Pressed += OnCellPressed;
            foreach (ChoiceButton game in _games) game.Pressed += OnGamePressed;
            _back.onClick.AddListener(OnBackClicked);
            _play.onClick.AddListener(OnPlayClicked);
            _resume.onClick.AddListener(OnResumeClicked);
            _duo.onClick.AddListener(OnDuoClicked);
            _lessons.onClick.AddListener(OnLessonsClicked);
            _fold.Folded += Begin;
        }

        private void OnDisable()
        {
            foreach (BeadCell cell in _cells) cell.Pressed -= OnCellPressed;
            foreach (ChoiceButton game in _games) game.Pressed -= OnGamePressed;
            _back.onClick.RemoveListener(OnBackClicked);
            _play.onClick.RemoveListener(OnPlayClicked);
            _resume.onClick.RemoveListener(OnResumeClicked);
            _duo.onClick.RemoveListener(OnDuoClicked);
            _lessons.onClick.RemoveListener(OnLessonsClicked);
            _fold.Folded -= Begin;
        }

        private void Update()
        {
            _untilTerms -= Time.deltaTime;
            if (_untilTerms <= 0f) SayClosed(false);
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (!isPaused) _notice.Refresh();
        }

        /// <summary>그 놀이의 구슬판을 연다. 하던 판이 있으면 그 칸이, 없으면 아직 못 얻은 첫 칸이 골라져 있다.</summary>
        public void Open(CaromGame game)
        {
            gameObject.SetActive(true);
            _picked = IsGoingIn(game) ? _book.Solo.Cell : _book.FirstUnwonIn(game);
            _fold.Close();
            Mark();
            _notice.Refresh();
            _guard.Hold();
        }

        /// <summary>나가는 동안 아무것도 눌리지 않게 잠그거나, 못 나갔으면 다시 푼다.</summary>
        public void Shut(bool isShut) => _guard.Shut(isShut);

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            _notice.Forget();
            gameObject.SetActive(false);
        }

        private bool IsUnfinished => _book.Solo != null && _book.Solo.IsUnfinished;

        private bool IsGoingIn(CaromGame game) => IsUnfinished && _book.Solo.Cell.Game == game;

        private void OnGamePressed(ChoiceButton pressed)
        {
            var game = (CaromGame)Array.IndexOf(_games, pressed);
            if (game == _picked.Game) return;
            _picked = IsGoingIn(game) ? _book.Solo.Cell : _book.FirstUnwonIn(game);
            _fold.Close();
            Mark();
        }

        private void OnCellPressed(BeadCell pressed)
        {
            CaromCell cell = CaromCell.At(_picked.Game, Array.IndexOf(_cells, pressed));
            _fold.Close();
            if (_book.IsOpen(cell)) _picked = cell;
            Mark();
            if (!_book.IsOpen(cell)) SayClosed(true);
        }

        private void OnPlayClicked()
        {
            if (IsUnfinished) _fold.Ask(_book.Solo.Cell.Game);
            else Begin();
        }

        private void Begin() => Played?.Invoke(_picked);

        private void OnResumeClicked() => Resumed?.Invoke();

        private void OnDuoClicked() => DuoAsked?.Invoke(_picked.Game);

        private void OnLessonsClicked() => LessonsAsked?.Invoke(_picked.Game);

        private void OnBackClicked() => Left?.Invoke();

        private void Mark()
        {
            for (int i = 0; i < _games.Length; i++) _games[i].Show(i == (int)_picked.Game);
            for (int i = 0; i < _cells.Length; i++)
            {
                CaromCell cell = CaromCell.At(_picked.Game, i);
                _cells[i].Mark(_book.HasBead(cell), _book.IsOpen(cell), cell == _picked, IsUnfinished && cell == _book.Solo.Cell);
            }

            for (int i = 0; i < _habits.Length; i++) _habits[i].text = GameText.Find(HabitOf(i, _picked.Game));
            bool isGoing = IsUnfinished && _picked == _book.Solo.Cell;
            _play.gameObject.SetActive(!isGoing);
            _resume.gameObject.SetActive(isGoing);
            SayTerms();
            SayClosed(false);
        }

        private void SayTerms()
        {
            CaromRival rival = _hall.Rivals[_picked.Rival].ToRival();
            CaromGame game = _picked.Game;

            // 사구의 줄에는 쿠션의 자리가 없다
            string terms = GameText.Find(game == CaromGame.Three ? GameText.CaromTermsCushions : GameText.CaromTerms);
            _terms.text = string.Format(terms, GameText.Find(GameText.CatOf(rival.Cat)), rival.TargetIn(game), rival.MyTargetIn(game, _picked.Step), GameText.Find(GameText.CushionsOf(rival.Cushions)));
            string step = GameText.Find(GameText.CaromStepOf(_picked.Step));
            int longest = _book.LongestIn(game);
            _step.text = longest > 0 ? string.Format(GameText.Find(GameText.CaromLongest), step, longest) : step;
        }

        // 카드의 줄 대신 아직 안 열린 칸의 까닭을 잠깐 말한다
        private void SayClosed(bool isClosed)
        {
            _untilTerms = isClosed ? ClosedSeconds : float.PositiveInfinity;
            _closed.gameObject.SetActive(isClosed);
            _terms.gameObject.SetActive(!isClosed);
            _step.gameObject.SetActive(!isClosed);
        }

        // 상대의 차례는 CaromHallAsset 의 것이다
        private static string HabitOf(int rival, CaromGame game)
        {
            switch (rival)
            {
                case 0: return GameText.CaromMochi;
                case 1: return GameText.CaromNabi;
                default: return game == CaromGame.Four ? GameText.CaromKkamiFour : GameText.CaromKkamiThree;
            }
        }
    }
}
