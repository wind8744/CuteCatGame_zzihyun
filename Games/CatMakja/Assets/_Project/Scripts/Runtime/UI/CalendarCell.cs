using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>달력의 하루: 날짜, 이긴 날의 발도장, 해 본 날의 발자국. 안 한 날은 비어 있을 뿐이다.</summary>
    public sealed class CalendarCell : MonoBehaviour
    {
        [SerializeField] private Image _plate;
        [SerializeField] private TMP_Text _number;
        [SerializeField] private GameObject _won;
        [SerializeField] private GameObject _tried;
        [SerializeField] private Color _plainColor = Color.white;
        [SerializeField] private Color _todayColor = Color.yellow;

        public void Show(CalendarDay day, bool isToday, bool isTried, bool isWon)
        {
            _number.text = NumberText.Whole(day.DayOfMonth);
            _plate.color = isToday ? _todayColor : _plainColor;
            _won.SetActive(isWon);
            _tried.SetActive(isTried && !isWon);
        }
    }
}
