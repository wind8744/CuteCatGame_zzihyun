using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 넣은 뒤 아래에서 올라오는 결과 띠 (허브 §11): 타수의 이름, 도장 셋, 다시, 다음. 새로 받은 도장만 손잡이가 내려와 하나씩 꾹 찍고, 전에 받은 것은 처음부터 찍혀 있다.
    /// 오늘의 홀은 도장 대신 발자국 하나와 "내일도 한다." 다. 찍는 동안에도 다시와 다음이 눌리고, 띠의 바탕은 누름을 받지 않는다: 아무 데나 눌러 남은 것을 한꺼번에 찍고, 다시 눌러 다음 홀로 간다.
    /// </summary>
    public sealed class ResultBand : MonoBehaviour
    {
        private const int StampCount = ProgressRules.StampsPerHole;
        private const float RiseTime = 0.25f;
        private const float FirstStamp = 0.42f;
        private const float StampGap = 0.36f;
        private const float DropTime = 0.14f;
        private const float LiftTime = 0.16f;
        private const float DropHeight = 58f;
        private const float PressedSize = 1.3f;
        private const float SettleTime = 0.12f;
        private const float NewsGap = 0.2f;

        // 마무리 가락의 첫 소절이 지나간 뒤에 소식을 말한다
        private const float JingleNewsGap = 1.2f;
        private const float LeastHapticGap = 0.04f;
        private const float PulseSpeed = 5f;
        private const float PulseSize = 0.05f;
        private const float NotYet = -1f;

        [SerializeField] private RectTransform _plate;
        [SerializeField] private LocalizeStringEvent _score;
        [SerializeField] private RectTransform _ribbon;
        [Tooltip("In the cup, par, the cat's best: in this order.")]
        [SerializeField] private StampSlot[] _stamps = Array.Empty<StampSlot>();
        [Tooltip("Holds the three stamps and the handle.")]
        [SerializeField] private RectTransform _stampRow;
        [Tooltip("Comes down and presses each new stamp. Its pivot is the bottom.")]
        [SerializeField] private RectTransform _handle;

        [Header("The hole of the day")]
        [SerializeField] private RectTransform _dailyRow;
        [SerializeField] private StampSlot _dailyPaw;

        [SerializeField] private NewsTag _newsTag;
        [SerializeField] private Button _restart;
        [SerializeField] private Button _next;
        [SerializeField] private SoundSetAsset _sounds;

        // 새로 찍을 도장의 차례. 앞에서부터 _pressCount 개다.
        private readonly StampSlot[] _presses = new StampSlot[StampCount];
        private readonly GolfSoundId[] _pressSounds = new GolfSoundId[StampCount];
        private SoundPlayer _player;
        private DeviceSettings _settings;
        private PacedHaptics _haptics;
        private int _pressCount;
        private int _pressed;
        private bool _isMirrored;
        private float _time;
        private float _jingleAt = NotYet;
        private GolfSoundId _jingle;
        private float _newsAt = NotYet;
        private HoleNews _news;
        private int _strokes;
        private bool _canGoOn;

        public event Action RestartPressed;
        public event Action NextPressed;

        /// <summary>띠가 올라와 있다.</summary>
        public bool IsShown => _plate.gameObject.activeSelf;

        /// <summary>찍을 도장을 다 찍었다.</summary>
        public bool IsStamped => _pressed >= _pressCount;

        /// <summary>다 올라왔고 찍을 도장도 다 찍었다. 이제 누르면 다음 홀이다.</summary>
        public bool IsSettled => IsShown && _time >= RiseTime && IsStamped;

        private float StampsEnd => FirstStamp + _pressCount * StampGap;

        private static GolfSoundId SoundOf(StampKind stamp)
        {
            return stamp == StampKind.In ? GolfSoundId.StampIn : stamp == StampKind.Par ? GolfSoundId.StampPar : GolfSoundId.StampBest;
        }

        private void Awake()
        {
            _plate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            _restart.onClick.AddListener(OnRestartClicked);
            _next.onClick.AddListener(OnNextClicked);
        }

        private void Start()
        {
            _player = Services.Get<SoundPlayer>();
            _settings = Services.Get<DeviceSettings>();
            _haptics = new PacedHaptics(Services.Get<IHaptics>(), _settings, LeastHapticGap);
        }

        private void Update()
        {
            if (!IsShown) return;
            FollowHand();
            _time += Time.deltaTime;
            Rise();
            Press();
            if (_jingleAt >= 0f && _time >= _jingleAt)
            {
                _jingleAt = NotYet;
                _player.Play(_sounds.Get(_jingle));
                _player.DipMusic(_sounds.JingleDip, _jingle == GolfSoundId.JingleAce ? _sounds.JingleDipHold : _sounds.CourseDipHold, _sounds.JingleDipReturn);
            }

            if (_newsAt >= 0f && _time >= _newsAt)
            {
                _newsAt = NotYet;
                _newsTag.Show(_news, _strokes, 0f);
            }

            float pulse = _canGoOn ? 1f + PulseSize * (1f + Mathf.Sin(Time.unscaledTime * PulseSpeed)) : 1f;
            _next.transform.localScale = new Vector3(pulse, pulse, 1f);
        }

        private void OnDisable()
        {
            _restart.onClick.RemoveListener(OnRestartClicked);
            _next.onClick.RemoveListener(OnNextClicked);
        }

        /// <summary>띠를 올린다.</summary>
        /// <param name="mark">이 판까지 더한 그 홀의 기록.</param>
        /// <param name="news">이 판에서 새로 얻은 것.</param>
        /// <param name="bestStrokes">고양이의 한 수가 되는 타수.</param>
        /// <param name="isDaily">오늘의 홀이다. mark 와 bestStrokes 는 쓰지 않는다.</param>
        /// <param name="isCourseEnd">코스의 마지막 홀이다. 한 번에 넣었으면 그 가락만 난다.</param>
        public void Show(in HoleResult result, HoleMark mark, HoleNews news, int bestStrokes, bool isDaily, bool isCourseEnd)
        {
            _time = 0f;
            _pressed = 0;
            _pressCount = 0;
            _stampRow.gameObject.SetActive(!isDaily);
            _dailyRow.gameObject.SetActive(isDaily);
            _handle.gameObject.SetActive(false);
            if (isDaily) Queue(_dailyPaw, GolfSoundId.DailyPaw);
            else ShowStamps(mark, news, bestStrokes);
            _handle.SetParent(isDaily ? _dailyRow : _stampRow, false);
            _jingle = result.Strokes == 1 ? GolfSoundId.JingleAce : GolfSoundId.JingleCourse;
            bool hasJingle = result.Strokes == 1 || isCourseEnd;
            _jingleAt = hasJingle ? StampsEnd + _sounds.JingleDelay : NotYet;
            _news = news;
            _strokes = result.Strokes;
            _newsAt = StampsEnd + (hasJingle ? JingleNewsGap : NewsGap);
            _score.SetEntry(GameText.Score(result.Name));
            _plate.gameObject.SetActive(true);
            Rise();
        }

        /// <summary>기다리지 않는다: 남은 도장을 지금 한꺼번에 찍는다. 소리는 마지막 것 하나다.</summary>
        public void Hurry()
        {
            if (!IsShown || IsSettled) return;
            _time = Mathf.Max(_time, StampsEnd);
            Rise();
            if (IsStamped) return;
            for (int i = _pressed; i < _pressCount; i++) _presses[i].Show(true);
            _pressed = _pressCount;
            StampFeel(_pressCount - 1);
        }

        public void Hide()
        {
            if (!IsShown) return;
            _newsTag.Clear();
            _plate.gameObject.SetActive(false);
        }

        /// <summary>누르면 넘어갈 수 있게 되면 다음 단추가 숨쉰다.</summary>
        public void SetCanGoOn(bool canGoOn)
        {
            _canGoOn = canGoOn;
        }

        private void ShowStamps(HoleMark mark, HoleNews news, int bestStrokes)
        {
            _stamps[(int)StampKind.Trick].SetTarget(bestStrokes);
            for (int i = 0; i < _stamps.Length; i++)
            {
                var kind = (StampKind)i;
                bool isNew = false;
                for (int j = 0; j < news.Stamps.Count; j++) isNew |= news.Stamps[j] == kind;
                if (isNew) Queue(_stamps[i], SoundOf(kind));
                else _stamps[i].Show(mark.Has(kind));
                _stamps[i].SetSize(1f);
            }
        }

        private void Queue(StampSlot slot, GolfSoundId sound)
        {
            slot.Show(false);
            slot.SetSize(1f);
            _presses[_pressCount] = slot;
            _pressSounds[_pressCount++] = sound;
        }

        // 도장은 줄째로 옮겨 차례가 왼쪽부터 그대로다
        private void FollowHand()
        {
            if (_settings.IsLeftHanded == _isMirrored) return;
            _isMirrored = _settings.IsLeftHanded;
            HoleHud.Mirror((RectTransform)_restart.transform);
            HoleHud.Mirror((RectTransform)_next.transform);
            HoleHud.Mirror(_ribbon);
            HoleHud.Mirror(_stampRow);
            HoleHud.Mirror(_dailyRow);
        }

        private void Rise()
        {
            float left = 1f - Mathf.Clamp01(_time / RiseTime);
            _plate.anchoredPosition = new Vector2(0f, -_plate.rect.height * left * left);
        }

        // 손잡이가 내려와 누르는 순간에 도장이 나타나고, 손잡이가 올라가며 제 크기로 돌아온다
        private void Press()
        {
            if (_pressed < _pressCount && _time >= PressTime(_pressed))
            {
                _presses[_pressed].Show(true);
                StampFeel(_pressed);
                _pressed++;
            }

            for (int i = 0; i < _pressed; i++) _presses[i].SetSize(Mathf.Lerp(PressedSize, 1f, (_time - PressTime(i)) / SettleTime));

            if (_pressed > 0 && _time < PressTime(_pressed - 1) + LiftTime) PlaceHandle(_pressed - 1, (_time - PressTime(_pressed - 1)) / LiftTime);
            else if (_pressed < _pressCount && _time > PressTime(_pressed) - DropTime) PlaceHandle(_pressed, (PressTime(_pressed) - _time) / DropTime);
            else if (_handle.gameObject.activeSelf) _handle.gameObject.SetActive(false);
        }

        private void StampFeel(int index)
        {
            _player.Play(_sounds.Get(_pressSounds[index]));
            _haptics.Play(_pressSounds[index] == GolfSoundId.StampBest ? HapticKind.Medium : HapticKind.Light, Time.realtimeSinceStartupAsDouble);
        }

        private static float PressTime(int index)
        {
            return FirstStamp + index * StampGap;
        }

        /// <param name="away">0 이면 도장에 닿았고 1 이면 다 올라갔다.</param>
        private void PlaceHandle(int index, float away)
        {
            if (!_handle.gameObject.activeSelf) _handle.gameObject.SetActive(true);
            _handle.anchoredPosition = ((RectTransform)_presses[index].transform).anchoredPosition + new Vector2(0f, DropHeight * away * away);
        }

        private void OnRestartClicked()
        {
            RestartPressed?.Invoke();
        }

        private void OnNextClicked()
        {
            NextPressed?.Invoke();
        }
    }
}
