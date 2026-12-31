using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Calendar;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 한 수의 목록 (허브 §9): 위에 오늘의 한 수와 달력, 밑에 묶음 여섯의 서른여섯. 묶음은 밤이 그 수업의 시각에 닿으면 열리고, 안 열린 묶음은 언제 열리는지 말한다.
    /// 여기서는 고르기만 한다: 무엇을 열지는 NightScreen 이 듣고 정한다.
    /// </summary>
    public sealed class ShelfPanel : MonoBehaviour
    {
        [SerializeField] private OneShotShelfAsset _shelf;
        [SerializeField] private ShelfCell[] _cells;
        [SerializeField] private TMP_Text[] _kinds;
        [SerializeField] private TMP_Text[] _locks;

        [Tooltip("Takes the place of a locked row's name when one of its problems is tapped.")]
        [SerializeField] private TMP_Text _why;
        [SerializeField] private TMP_Text _count;
        [SerializeField] private DayCalendar _calendar;
        [SerializeField] private TMP_Text _todayTitle;
        [SerializeField] private TMP_Text _todayDate;
        [SerializeField] private TMP_Text _todayKind;
        [SerializeField] private Button _todayButton;
        [SerializeField] private GameObject _todayPlay;
        [SerializeField] private GameObject _todayAgain;
        [SerializeField] private Button _back;

        private NightBook _night;
        private OneShotBook _book;
        private DayClock _days;
        private int _today;

        public event Action<OneShotAsset> Picked;

        /// <summary>오늘의 한 수를 치겠다. 화면에 보인 그날이다.</summary>
        public event Action<int> TodayPicked;
        public event Action Left;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            _night = Services.Get<NightBook>();
            _book = Services.Get<OneShotBook>();
            _days = Services.Get<DayClock>();
        }

        private void OnEnable()
        {
            foreach (ShelfCell cell in _cells) cell.Pressed += OnCellPressed;
            _todayButton.onClick.AddListener(OnTodayClicked);
            _back.onClick.AddListener(OnBackClicked);
        }

        private void OnDisable()
        {
            foreach (ShelfCell cell in _cells) cell.Pressed -= OnCellPressed;
            _todayButton.onClick.RemoveListener(OnTodayClicked);
            _back.onClick.RemoveListener(OnBackClicked);
        }

        // 목록을 펴 둔 채 자정이 지나면 오늘이 바뀐다
        private void Update()
        {
            if (_days.Today != _today) ShowToday();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) return;
            _days.Refresh();
            ShowToday();
        }

        private void OnCellPressed(ShelfCell cell)
        {
            int index = Array.IndexOf(_cells, cell);
            if (cell.IsOpen) Picked?.Invoke(_shelf.Problems[index]);
            else SayWhy(index / OneShot.PerKind);
        }

        private void OnTodayClicked() => TodayPicked?.Invoke(_today);

        private void OnBackClicked() => Left?.Invoke();

        public void Open()
        {
            gameObject.SetActive(true);
            _days.Refresh();
            ShowToday();
            _why.gameObject.SetActive(false);
            for (int kind = 0; kind < _locks.Length; kind++) ShowKind(kind);
            _count.text = _book.SolvedCount + "/" + _cells.Length;
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        /// <summary>그것을 묻는 문제의 칠판 줄 (GameText 표의 키). 묶음의 첫 문제와 같은 말이다.</summary>
        public string LineOf(OneShotKind kind)
        {
            return kind == OneShotKind.MouseHole ? GameText.LessonMouseHole : _shelf.Problems[(int)kind * OneShot.PerKind].LineKey;
        }

        private void ShowToday()
        {
            _today = _days.Today;
            _calendar.Show(_today, _book);

            // 푼 뒤에도 다시 칠 수 있다. 끝난 것은 글과 단추가 함께 말한다.
            bool isSolved = _book.MarkOfDay(_today).IsSolved;
            _todayTitle.text = GameText.Find(isSolved ? GameText.ShelfTodaySolved : GameText.ShelfToday);
            _todayDate.text = string.Format(CultureInfo.InvariantCulture, GameText.Find(GameText.ShelfOpened), DayCalendar.DateOf(_today));
            _todayPlay.SetActive(!isSolved);
            _todayAgain.SetActive(isSolved);
            _todayKind.text = GameText.Find(GameText.KindOf(OneShotDays.KindOf(OneShotDays.IndexOf(_today))));
        }

        private void ShowKind(int kind)
        {
            int first = kind * OneShot.PerKind;
            bool isOpen = ShelfPath.IsOpen(_shelf, kind, _night, _book);
            for (int i = first; i < first + OneShot.PerKind; i++) _cells[i].Mark(isOpen, _book.MarkOf(i + 1).IsSolved);
            _kinds[kind].gameObject.SetActive(true);
            _locks[kind].gameObject.SetActive(!isOpen);
            if (!isOpen) _locks[kind].text = string.Format(GameText.Find(GameText.ShelfLocked), ShelfPath.HourOf(_shelf, kind));
        }

        // 누른 줄의 이름 자리에서 바로 답한다. 한 번에 한 줄이다.
        private void SayWhy(int kind)
        {
            for (int i = 0; i < _locks.Length; i++) ShowKind(i);
            _kinds[kind].gameObject.SetActive(false);
            _locks[kind].gameObject.SetActive(false);
            _why.gameObject.SetActive(true);
            _why.rectTransform.anchoredPosition = new Vector2(0f, _kinds[kind].rectTransform.anchoredPosition.y);
            _why.text = string.Format(GameText.Find(GameText.ShelfClosed), ShelfPath.HourOf(_shelf, kind), _night.Now);
        }
    }
}
