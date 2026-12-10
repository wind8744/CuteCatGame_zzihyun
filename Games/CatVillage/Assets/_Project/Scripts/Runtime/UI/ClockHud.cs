using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 화면 위 가운데의 "Spring 3  06:00" (계절, 계절 안의 날, 시각). 표시 단위나 날짜가 바뀔 때만 글자를 다시 만든다.
    /// 언어가 바뀌면 마지막으로 받은 날과 분으로 같은 자리에서 다시 그린다 (멈춘 시계도 새 언어가 된다).
    /// </summary>
    public sealed class ClockHud : MonoBehaviour
    {
        private const int NothingShown = -1;

        [SerializeField] private TMP_Text _label;
        [SerializeField] private DaySettings _settings;
        [SerializeField] private SeasonSettings _seasons;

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
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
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
            Redraw();
        }

        // 아직 시각을 받은 적이 없으면 그릴 것이 없다 (씬의 견본 글자를 그대로 둔다).
        private void OnLocaleChanged(Locale locale)
        {
            if (_shownDay != NothingShown)
            {
                Redraw();
            }
        }

        private void Redraw()
        {
            _label.text = ClockTextFormatter.FormatClock(
                GameText.CurrentTable(), _seasons.GetSeason(_shownDay), _seasons.GetDayOfSeason(_shownDay), _shownMinute, _settings.ClockStepMinutes);
        }
    }
}
