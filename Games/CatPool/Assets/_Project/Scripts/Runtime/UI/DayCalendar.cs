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
    /// 오늘의 한 수의 달력 (허브 §9): 오늘이 든 주까지 넉 주, 월요일부터. 푼 날에 발자국이 있고 오늘에 고리가 있다.
    /// 이어서 푼 날을 세지 않고 빈 날을 탓하지 않는다: 안 푼 날과 아직인 날은 똑같은 점이다.
    /// </summary>
    public sealed class DayCalendar : MonoBehaviour
    {
        public const int Weeks = 4;
        public const int Count = Weeks * OneShotDays.DaysPerWeek;

        [SerializeField] private TMP_Text[] _weekdays;
        [SerializeField] private Image[] _dots;
        [SerializeField] private Image[] _prints;
        [SerializeField] private RectTransform _today;

        /// <summary>맨 왼쪽 위의 날: 오늘이 든 주에서 세 주 앞의 월요일.</summary>
        public static int FirstOf(int today)
        {
            int weekday = OneShotDays.IndexOf(today) % OneShotDays.DaysPerWeek;
            return today - weekday - (Weeks - 1) * OneShotDays.DaysPerWeek;
        }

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
                _dots[i].enabled = !isSolved;
            }

            _today.anchoredPosition = _dots[today - first].rectTransform.anchoredPosition;
        }
    }
}
