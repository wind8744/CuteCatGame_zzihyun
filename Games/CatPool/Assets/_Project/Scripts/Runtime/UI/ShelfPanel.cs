using System;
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
        [SerializeField] private TMP_Text[] _locks;
        [SerializeField] private TMP_Text _count;
        [SerializeField] private DayCalendar _calendar;
        [SerializeField] private TMP_Text _todayKind;
        [SerializeField] private Button _todayButton;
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
            for (int i = 0; i < _cells.Length; i++)
            {
                OneShotAsset problem = _shelf.Problems[i];
                _cells[i].Button.onClick.AddListener(() => Picked?.Invoke(problem));
            }

            _todayButton.onClick.AddListener(() => TodayPicked?.Invoke(_today));
            _back.onClick.AddListener(() => Left?.Invoke());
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

        public void Open()
        {
            gameObject.SetActive(true);
            _days.Refresh();
            ShowToday();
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
            _todayKind.text = GameText.Find(GameText.KindOf(OneShotDays.KindOf(OneShotDays.IndexOf(_today))));
        }

        // 넘긴 밤에서도 첫 문제를 푼 묶음은 열려 있다
        private void ShowKind(int kind)
        {
            int first = kind * OneShot.PerKind;
            int hour = _shelf.Problems[first].Hour;
            bool isOpen = _night.HasReached(hour) || _book.MarkOf(first + 1).IsSolved;
            for (int i = first; i < first + OneShot.PerKind; i++) _cells[i].Mark(isOpen, _book.MarkOf(i + 1).IsSolved);
            _locks[kind].gameObject.SetActive(!isOpen);
            if (!isOpen) _locks[kind].text = string.Format(GameText.Find(GameText.ShelfLocked), hour);
        }
    }
}
