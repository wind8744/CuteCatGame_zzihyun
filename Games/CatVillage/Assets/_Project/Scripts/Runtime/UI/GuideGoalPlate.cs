using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 왼쪽 위의 목표 판 (M10f S4): 그림 하나, 짧은 글, 수. 그림은 그 일을 할 때 동작 버튼에 뜨는 바로 그 그림이라 글을 읽지 않아도 "이 그림이 버튼에 뜨는 곳" 을 찾는다.
    /// 게시판을 안 뒤에는 오른쪽 끝에 의뢰의 끝난 줄의 수가 작게 붙는다 ("축사 1/5"): 지금 할 일과 그 일이 향하는 곳이 한 판에 있다.
    /// 이루면 수가 다 차고 그림이 발바닥 도장으로 바뀌며 튄 뒤, 잠시 있다가 다음 목표가 온다. 건너뛰었거나 할 수 없게 된 목표는 도장 없이 바뀐다.
    /// 끝의 인사는 스스로 내리고, 다 떠 있었으면 알린다 (GuideFarewellSeen). 조작이 잠긴 동안 (창, 대사, 정산) 에는 시간이 흐르지 않는다: 가려진 사이에 지나가지 않는다.
    /// 판을 누르면 사라진 가리킴이 다시 보인다 (GuideGoalPressed). 누르는 자리는 위로 키운 빈 판이다. 게임플레이를 모른다: 버스의 값만 듣는다.
    /// 이 컴포넌트는 늘 켜져 있고 판만 켰다 끈다. 안내가 꺼진 저장과 게임 씬을 바로 연 때에는 사건이 오지 않아 끝까지 보이지 않는다.
    /// </summary>
    public sealed class GuideGoalPlate : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private GameObject _plate;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _label;
        [Tooltip("The small count of finished quest rows at the right end. Its anchored x is the gap to the plate's edge.")]
        [SerializeField] private TMP_Text _questLabel;
        [SerializeField, Min(0f)] private float _questGap = 20f;
        [Tooltip("The widest the plate gets. It shrinks to the text so that it covers no more of the world than it needs.")]
        [SerializeField, Min(1f)] private float _maxWidth = 480f;
        [Tooltip("The same icons as the action button, indexed by the ActionKind value.")]
        [SerializeField] private Sprite[] _kindIcons = new Sprite[0];
        [SerializeField] private Sprite _stamp;
        [SerializeField] private GuideSettings _settings;

        private EventBus _bus;
        private DeviceSettings _device;
        private RectTransform _plateRect;
        private GuideGoalChanged _shown;
        private float _labelRight;

        // 도장이 찍혀 있는 동안 온 것. 도장이 끝나면 보인다.
        private GuideGoalChanged _next;
        private float _stampRemaining;
        private float _farewellRemaining;
        private bool _isLocked;

        // 그림이 커졌다 돌아오는 중이면 흐른 시간과 배율. 배율이 1 이면 가만히 있다.
        private float _popElapsed;
        private float _popScale = 1f;

        /// <summary>판이 보이면 true.</summary>
        public bool IsVisible => _plate.activeSelf;

        /// <summary>도장이 찍혀 있어 다음 목표를 아직 보이지 않았으면 true.</summary>
        public bool IsStamping => _stampRemaining > 0f;

        /// <summary>판에 보이는 목표. 도장이 찍혀 있는 동안에는 방금 이룬 것이고, 판이 없으면 None 이다.</summary>
        public GuideGoalKind Goal => _shown.Goal;

        /// <summary>판의 그림 (도장이면 발바닥).</summary>
        public Sprite Picture => _icon.sprite;

        /// <summary>판의 글자.</summary>
        public string Text => _label.text;

        /// <summary>판의 꼬리의 글자. 꼬리가 없으면 빈 문자열이다.</summary>
        public string QuestText => _questLabel.gameObject.activeSelf ? _questLabel.text : string.Empty;

        /// <summary>새 목표가 판에 오른 횟수. 가리킴이 이것이 늘 때마다 잠깐 보인다.</summary>
        public int GoalCount { get; private set; }

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            Services.TryGet(out _device);
            _plateRect = (RectTransform)_plate.transform;
            _labelRight = _label.rectTransform.offsetMax.x;
        }

        private void OnEnable()
        {
            _bus.Subscribe<GuideGoalChanged>(OnGuideGoalChanged);
            _bus.Subscribe<DayShown>(OnDayShown);
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void Update()
        {
            // 긴 프레임은 한 번에 도장을 지나치지 않게 자른다. 보일 것이 없으면 아무 일도 하지 않는다.
            if (_plate.activeSelf)
            {
                Advance(Mathf.Min(Time.unscaledDeltaTime, _settings.LongFrameSeconds));
            }
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<GuideGoalChanged>(OnGuideGoalChanged);
            _bus.Unsubscribe<DayShown>(OnDayShown);
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        /// <summary>판을 눌렀다. 그림이 한 번 튀고 가리킴이 다시 보인다.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_plate.activeSelf || _isLocked)
            {
                return;
            }

            if (!IsStamping)
            {
                StartPop(_settings.CountScale);
            }

            _bus.Publish(new GuideGoalPressed());
            _bus.Publish(new ButtonPressed(ButtonKind.Tap));
        }

        /// <summary>실제 시간을 흘린다: 도장, 끝의 인사, 그림의 튐. 조작이 잠긴 동안에는 흐르지 않는다. Update 와 같은 경로이고 시험이 시간을 넘길 때도 쓴다. 판이 바뀌는 때 말고는 할당이 없다.</summary>
        public void Advance(float realSeconds)
        {
            if (_isLocked)
            {
                return;
            }

            Pop(realSeconds);
            if (_stampRemaining > 0f)
            {
                _stampRemaining -= realSeconds;
                if (_stampRemaining <= 0f)
                {
                    _stampRemaining = 0f;
                    Show(_next);
                }

                return;
            }

            if (_farewellRemaining > 0f)
            {
                _farewellRemaining -= realSeconds;
                if (_farewellRemaining <= 0f)
                {
                    Show(default);
                    _bus.Publish(new GuideFarewellSeen());
                }
            }
        }

        private void OnGuideGoalChanged(GuideGoalChanged message)
        {
            if (IsStamping)
            {
                // 껐으면 도장도 거둔다. 그 밖에는 마지막에 온 것만 남는다.
                _next = message;
                if (message.Goal == GuideGoalKind.None && !message.IsPreviousReached)
                {
                    _stampRemaining = 0f;
                    Show(message);
                }

                return;
            }

            if (message.IsPreviousReached && _plate.activeSelf)
            {
                _next = message;
                Stamp();
                return;
            }

            Show(message);
        }

        // 자리를 비웠다 돌아왔다. 하던 일이 무엇이었는지 눈이 가게 그림이 한 번 튄다. 가리킴도 이때 다시 보인다.
        private void OnDayShown(DayShown message)
        {
            if (message.Kind == DayShownKind.Away && _plate.activeSelf && !IsStamping)
            {
                StartPop(_settings.CountScale);
            }
        }

        private void OnControlsLockChanged(ControlsLockChanged message)
        {
            _isLocked = message.IsLocked;
        }

        private void OnLocaleChanged(Locale locale)
        {
            if (_plate.activeSelf)
            {
                Write(_shown, IsStamping ? _shown.Total : _shown.Count);
            }
        }

        private void Stamp()
        {
            _stampRemaining = _settings.StampSeconds;
            _icon.sprite = _stamp;
            Write(_shown, _shown.Total);
            StartPop(_settings.StampScale);
        }

        private void Show(GuideGoalChanged message)
        {
            bool isNew = message.Goal != _shown.Goal || message.ItemId != _shown.ItemId || !_plate.activeSelf;
            bool isCountUp = !isNew && message.Count > _shown.Count;
            _shown = message;
            _farewellRemaining = message.Goal == GuideGoalKind.Farewell ? _settings.FarewellSeconds : 0f;
            _plate.SetActive(message.Goal != GuideGoalKind.None);
            if (message.Goal == GuideGoalKind.None)
            {
                return;
            }

            _icon.sprite = PictureOf(message);
            Write(message, message.Count);
            if (isNew)
            {
                GoalCount++;
            }

            if (isNew || isCountUp)
            {
                StartPop(_settings.CountScale);
            }
        }

        // 글자는 목표나 수나 언어가 바뀔 때만 만든다. 수가 없는 목표의 문장에는 자리표시가 없다.
        private void Write(GuideGoalChanged goal, int count)
        {
            StringTable table = GameText.CurrentTable();
            string key = TextKeys.GuideGoal(goal.Goal);
            if (goal.Total < 1)
            {
                _label.text = GameText.Get(table, key);
            }
            else
            {
                string amount = count.ToString(CultureInfo.InvariantCulture) + "/" + goal.Total.ToString(CultureInfo.InvariantCulture);
                _label.text = string.IsNullOrEmpty(goal.ItemId)
                    ? GameText.Format(table, key, amount)
                    : GameText.Format(table, key, GameText.Get(table, TextKeys.ItemName(goal.ItemId)), amount);
            }

            _questLabel.gameObject.SetActive(goal.QuestTotal > 0);
            if (goal.QuestTotal > 0)
            {
                _questLabel.text = GameText.Format(
                    table, TextKeys.GuideQuest,
                    goal.QuestDone.ToString(CultureInfo.InvariantCulture) + "/" + goal.QuestTotal.ToString(CultureInfo.InvariantCulture));
            }

            FitWidth();
        }

        // 판을 글의 폭에 맞춘다. 글자 칸의 좌우 여백은 빌더가 정한 그대로고, 꼬리가 있으면 그만큼 오른쪽을 비운다.
        private void FitWidth()
        {
            float tail = 0f;
            if (_questLabel.gameObject.activeSelf)
            {
                tail = Mathf.Ceil(_questLabel.preferredWidth);
                _questLabel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, tail);
                tail += _questGap;
            }

            RectTransform label = _label.rectTransform;
            label.offsetMax = new Vector2(_labelRight - tail, label.offsetMax.y);
            float width = label.offsetMin.x - label.offsetMax.x + Mathf.Ceil(_label.preferredWidth);
            _plateRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(width, _maxWidth));
        }

        // 언제나 그 일의 그림이다: 버튼에 뜰 그림과 같아야 찾는다. 무엇을 줍고 살지는 글이 말한다. 끝의 인사처럼 그림이 없으면 발바닥이다.
        private Sprite PictureOf(GuideGoalChanged goal)
        {
            int index = (int)goal.Picture;
            return goal.Picture != ActionKind.None && index < _kindIcons.Length ? _kindIcons[index] : _stamp;
        }

        // 흔들림을 줄이는 설정이면 그림만 바뀌고 튀지 않는다.
        private void StartPop(float scale)
        {
            _popElapsed = 0f;
            _popScale = _device != null && _device.IsReduceShakeOn ? 1f : scale;
            _icon.rectTransform.localScale = Vector3.one;
        }

        private void Pop(float realSeconds)
        {
            if (_popScale <= 1f)
            {
                return;
            }

            _popElapsed += realSeconds;
            float progress = _popElapsed / _settings.PopSeconds;
            if (progress >= 1f)
            {
                _popScale = 1f;
                _icon.rectTransform.localScale = Vector3.one;
                return;
            }

            _icon.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, _popScale, Mathf.Sin(progress * Mathf.PI));
        }
    }
}
