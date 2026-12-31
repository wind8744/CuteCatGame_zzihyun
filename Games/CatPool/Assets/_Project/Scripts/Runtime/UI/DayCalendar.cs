using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 오늘의 한 수의 달력 (허브 §9): 오늘이 든 주까지 넉 주, 월요일부터. 지난날과 오늘은 날짜가, 앞날은 작은 점이 있다. 푼 날에 발자국이 있고 오늘에 고리가 있다.
    /// 이어서 푼 날을 세지 않고 빈 날을 탓하지 않는다: 안 푼 날은 날짜뿐이고 아무 표시도 없다.
    /// </summary>
    public sealed class DayCalendar : MonoBehaviour
    {
        public const int Weeks = 4;
        public const int Count = Weeks * OneShotDays.DaysPerWeek;

        [SerializeField] private TMP_Text[] _weekdays;
        [SerializeField] private Image[] _dots;
        [SerializeField] private Image[] _prints;
        [SerializeField] private TMP_Text[] _numbers;
        [SerializeField] private RectTransform _today;

        /// <summary>맨 왼쪽 위의 날: 오늘이 든 주에서 세 주 앞의 월요일.</summary>
        public static int FirstOf(int today)
        {
            int weekday = OneShotDays.IndexOf(today) % OneShotDays.DaysPerWeek;
            return today - weekday - (Weeks - 1) * OneShotDays.DaysPerWeek;
        }

        /// <summary>그 번호의 날짜. 2000-01-01 이 0 이다.</summary>
        public static DateTime DateOf(int day) => new DateTime(2000, 1, 1).AddDays(day);

        public void Show(int today, OneShotBook book)
        {
            string names = GameText.Find(GameText.ShelfWeekdays);
            if (names.Length != _weekdays.Length) throw new InvalidOperationException("요일의 글자가 일곱이 아니다: " + names);
            for (int i = 0; i < _weekdays.Length; i++) _weekdays[i].text = names.Substring(i, 1);
            int first = FirstOf(today);
            for (int i = 0; i < Count; i++)
            {
                bool isSolved = book.MarkOfDay(first + i).IsSolved;
                _prints[i].enabled = isSolved;
                _dots[i].enabled = first + i > today && !isSolved;
                _numbers[i].text = first + i > today ? string.Empty : DateOf(first + i).Day.ToString();
            }

            _today.anchoredPosition = _dots[today - first].rectTransform.anchoredPosition;
        }
    }
}
