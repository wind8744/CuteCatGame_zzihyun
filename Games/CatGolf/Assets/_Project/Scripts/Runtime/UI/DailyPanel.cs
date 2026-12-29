using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 오늘의 홀 창 (허브 §9.2): 날짜, 어느 방, 오늘의 기록, 최근 28일. 넣은 날은 컵이고, 빠진 날은 옅은 점이고 아무 말도 하지 않는다. 이어서 한 날수도 세지 않는다.
    /// 막 넣고 돌아왔으면 시작한 날의 자리에 컵이 찍힌다. 발바닥은 고양이의 한 수라 달력에는 쓰지 않는다.
    /// </summary>
    public sealed class DailyPanel : MonoBehaviour
    {
        private const float StampDelay = 0.4f;
        private const float StampTime = 0.18f;
        private const float StampFrom = 2.4f;
        private const int NoStamp = -1;

        // 창을 연 채 자정이 지나는지 보는 사이 (초)
        private const float DayCheckTime = 0.5f;

        [SerializeField] private WindowMotion _window;
        [SerializeField] private Button _close;
        [SerializeField] private Button _play;
        [SerializeField] private SoundSetAsset _sounds;
        [SerializeField] private DailySetAsset _set;

        [Header("Today")]
        [SerializeField] private LocalizeStringEvent _date;
        [SerializeField] private LocalizeStringEvent _room;
        [SerializeField] private LocalizeStringEvent _record;
        [SerializeField] private Image _map;
        [Tooltip("The cat's best of today. Shows how many strokes it takes until it is done.")]
        [SerializeField] private StampSlot _trick;
        [Tooltip("The small map of every daily hole, in the order of the set. Drawn before flipping.")]
        [SerializeField] private Sprite[] _maps = Array.Empty<Sprite>();

        [Header("The last 28 days, today last")]
        [SerializeField] private Image[] _days = Array.Empty<Image>();
        [SerializeField] private Sprite _holed;
        [SerializeField] private Sprite _none;

        private int _today;
        private int? _stampDay;
        private int _stamped = NoStamp;
        private float _stampTime;
        private float _dayTime;

        /// <summary>하러 가기를 눌렀다.</summary>
        public event Action PlayPressed;
        public event Action Closed;

        public WindowMotion Window => _window;

        private void OnEnable()
        {
            _play.onClick.AddListener(OnPlayClicked);
            _close.onClick.AddListener(OnCloseClicked);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void Update()
        {
            WatchDay();
            if (_stamped == NoStamp) return;
            _stampTime += Time.unscaledDeltaTime;
            float part = Mathf.Clamp01((_stampTime - StampDelay) / StampTime);
            float size = Mathf.Lerp(StampFrom, 1f, part * part);
            _days[_stamped].enabled = _stampTime >= StampDelay;
            _days[_stamped].transform.localScale = new Vector3(size, size, 1f);
            if (part < 1f) return;
            _stamped = NoStamp;
            _stampDay = null;
            Services.Get<SoundPlayer>().Play(_sounds.Get(GolfSoundId.DailyPaw));
        }

        private void OnDisable()
        {
            _play.onClick.RemoveListener(OnPlayClicked);
            _close.onClick.RemoveListener(OnCloseClicked);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        // 창을 연 채 뒤로 보냈다가 다른 날 돌아왔을 수 있다
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) return;
            Services.Get<DayClock>().Refresh();
            TryRenew();
        }

        // 보는 앞에서 새 날로 바뀌어야 "하러 가기" 를 한 번만 눌러도 보이던 홀로 간다. 시간대는 다시 읽지 않는다 (DayClock).
        private void WatchDay()
        {
            _dayTime += Time.unscaledDeltaTime;
            if (_dayTime < DayCheckTime) return;
            _dayTime = 0f;
            TryRenew();
        }

        /// <summary>창을 연다. 연 채로 날이 바뀌면 바로 새 날로 다시 채운다.</summary>
        /// <param name="arrival">막 넣고 돌아온 길이면 그날의 자리에 컵이 찍힌다.</param>
        public void Open(TitleArrival arrival)
        {
            Services.Get<SeenNews>().SeeDaily();
            _stampDay = arrival.IsFromDaily ? arrival.Day : (int?)null;
            _stampTime = 0f;
            Services.Get<DayClock>().Refresh();
            Fill();
            _window.Open();
        }

        private bool TryRenew()
        {
            if (_today == Services.Get<DayClock>().Today) return false;
            Fill();
            return true;
        }

        private void Fill()
        {
            _today = Services.Get<DayClock>().Today;
            var diary = Services.Get<DailyDiary>();
            HoleVariant variant = _set.VariantOf(_today);
            ShowDate(LocalizationSettings.SelectedLocale);
            LabelText.Show(_room, GameText.HoleName(variant.Number));
            _map.sprite = _maps[DailyCalendar.IndexOf(_today, _set.Count)];
            _map.transform.localScale = new Vector3(variant.IsFlipped ? -1f : 1f, 1f, 1f);
            ShowRecord(diary, variant.Number);
            ShowDays(diary);
            _stamped = _stampDay.HasValue ? IndexOf(_stampDay.Value) : NoStamp;
            if (_stamped != NoStamp) _days[_stamped].enabled = false;
        }

        private int IndexOf(int day)
        {
            int index = _days.Length - 1 - (_today - day);
            return index >= 0 && index < _days.Length ? index : NoStamp;
        }

        // 달의 이름은 언어의 것이고, 적는 차례는 표의 글이 정한다 ("M월 d일", "MMMM d")
        private void ShowDate(Locale locale)
        {
            CultureInfo culture = locale.Identifier.CultureInfo;
            string pattern = LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, GameText.DateForm, locale);
            string date = DailyCalendar.DateOf(_today).ToString(pattern, culture);
            LabelText.Show(_date, GameText.DateLine, date);
        }

        private void ShowRecord(DailyDiary diary, int number)
        {
            diary.TryGet(_today, out DailyMark mark);
            _trick.SetTarget(HoleNumbers.BestStrokesOf(number));
            _trick.Show(HoleNumbers.IsBest(number, mark.BestStrokes));
            if (mark.IsHoled) LabelText.Show(_record, GameText.DailyDone, mark.BestStrokes, mark.Tries);
            else if (mark.Tries > 0) LabelText.Show(_record, GameText.DailyTried, mark.Tries);
            else LabelText.Show(_record, GameText.DailyFresh);
        }

        private void ShowDays(DailyDiary diary)
        {
            for (int i = 0; i < _days.Length; i++)
            {
                bool isDone = diary.TryGet(_today - (_days.Length - 1 - i), out DailyMark mark) && mark.IsHoled;
                _days[i].sprite = isDone ? _holed : _none;
                _days[i].enabled = true;
                _days[i].transform.localScale = Vector3.one;
            }
        }

        private void OnLocaleChanged(Locale locale)
        {
            ShowDate(locale);
        }

        // 보이던 홀과 다른 홀로 데려가지 않는다: 자정이 지났으면 새 날을 보이고, 한 번 더 눌러야 간다
        private void OnPlayClicked()
        {
            Services.Get<DayClock>().Refresh();
            if (!TryRenew()) PlayPressed?.Invoke();
        }

        private void OnCloseClicked()
        {
            Closed?.Invoke();
        }
    }
}
