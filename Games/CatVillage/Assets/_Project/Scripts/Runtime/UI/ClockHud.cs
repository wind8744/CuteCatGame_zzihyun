using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>화면 위 가운데의 "Day N  HH:MM". 표시 단위나 날짜가 바뀔 때만 글자를 다시 만든다.</summary>
    public sealed class ClockHud : MonoBehaviour
    {
        private const int NothingShown = -1;

        [SerializeField] private TMP_Text _label;
        [SerializeField] private DaySettings _settings;

        private EventBus _bus;
        private int _shownDay = NothingShown;
        private int _shownMinute = NothingShown;

        /// <summary>지금 보이는 글자.</summary>
        public string Text => _label.text;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<ClockChanged>(OnClockChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
        }

        private void OnClockChanged(ClockChanged message)
        {
            int minute = ClockTextFormatter.FloorToStep(message.MinuteOfDay, _settings.ClockStepMinutes);
            if (message.Day == _shownDay && minute == _shownMinute)
            {
                return;
            }

            _shownDay = message.Day;
            _shownMinute = minute;
            _label.text = ClockTextFormatter.FormatClock(message.Day, minute, _settings.ClockStepMinutes);
        }
    }
}
