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
    /// 실내에서는 글을 잠깐만 편다 (M10g): 들어선 뒤, 아침, 목표가 바뀐 뒤, 판을 누른 뒤에 글이 보인 시간이 GuideSettings.RoomGoalSeconds 가 되면 그림과 수만 남게 접힌다.
    /// 방의 틀에서는 판의 자리가 북쪽 줄의 시설 위라, 펴진 글이 작업대·책장·게시판과 꺾쇠를 덮을 수 있다. 펴진 판이 꺾쇠의 사각형 (ActionMarkChanged) 을 실제로 덮을 때만
    /// 접어 두고 (M10g 재리뷰. 동작 버튼이 할 일을 내는 것만으로는 접지 않는다: 곁의 친구, 든 음식, 판 밑이 아닌 침대), 접힌 동안은 글을 보일 시간이 닳지 않는다.
    /// 더는 덮지 않게 되면 GoalUnfoldSeconds 뒤에 다시 편다 (걸음마다 깜박이지 않는다). 판을 누르면 겨누는 중에도 그 시간만큼 글을 편다.
    /// 도장과 끝의 인사는 펴서 보인다. 누르는 자리는 접혀도 펴진 폭 그대로다. 바깥 지역은 늘 펴져 있다.
    /// 글은 글자 칸에만 있다 (표에서 온 글을 필드에 담지 않는다): 펴진 글과 꼬리, 접혔을 때의 수가 저마다의 칸이고 접힘은 그 칸을 보이거나 숨길 뿐이다.
    /// 이 컴포넌트는 늘 켜져 있고 판만 켰다 끈다. 안내가 꺼진 저장과 게임 씬을 바로 연 때에는 사건이 오지 않아 끝까지 보이지 않는다.
    /// </summary>
    public sealed class GuideGoalPlate : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private GameObject _plate;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _label;
        [Tooltip("The count alone (\"0/4\"), shown instead of the label while the plate is folded. It starts where the label starts.")]
        [SerializeField] private TMP_Text _countLabel;
        [Tooltip("The small count of finished quest rows at the right end. Its anchored x is the gap to the plate's edge.")]
        [SerializeField] private TMP_Text _questLabel;
        [SerializeField, Min(0f)] private float _questGap = 20f;
        [Tooltip("The widest the plate gets. It shrinks to the text so that it covers no more of the world than it needs.")]
        [SerializeField, Min(1f)] private float _maxWidth = 480f;
        [Tooltip("Groups on the label, the count and the quest tail. Folding fades them in and out instead of switching the objects (no allocation).")]
        [SerializeField] private CanvasGroup _labelGroup;
        [SerializeField] private CanvasGroup _countGroup;
        [SerializeField] private CanvasGroup _questGroup;
        [Tooltip("The invisible press area inside the plate. It keeps the unfolded width while the plate is folded.")]
        [SerializeField] private RectTransform _tap;
        [Tooltip("The camera that draws the world. The plate uses it to see whether it covers the aimed thing.")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("The same icons as the action button, indexed by the ActionKind value.")]
        [SerializeField] private Sprite[] _kindIcons = new Sprite[0];
        [SerializeField] private Sprite _stamp;
        [SerializeField] private GuideSettings _settings;

        private EventBus _bus;
        private DeviceSettings _device;
        private RectTransform _plateRect;
        private GuideGoalChanged _shown;
        private float _labelRight;

        // 수를 세는 목표인가 (접히면 수가 남는다), 의뢰의 꼬리가 있는가.
        private bool _hasCount;
        private bool _hasQuest;

        // 실내인가, 실내에서 글을 더 보일 시간, 판을 눌러 편 글인가 (그 시간 동안은 겨눈 것을 덮어도 펴 둔다).
        private bool _isRoom;
        private float _roomRemaining;
        private bool _isHeldOpen;

        // 동작 버튼의 대상 표시 (꺾쇠) 가 떠 있는가와 그 획이 닿는 월드 사각형.
        private bool _hasMark;
        private Rect _mark;

        // 접혔는가와 판의 폭: 펴진 폭, 접힌 폭, 지금 폭, 접히는 중이면 떠난 폭과 흐른 시간 (접힐 때만 미끄러진다. 펼 때는 바로다: 글이 좁은 판 밖으로 삐져나오지 않는다).
        // _clearSeconds 는 접힌 판이 접혀 있을 까닭이 없어진 뒤로 흐른 시간이다.
        private bool _isFolded;
        private float _fullWidth;
        private float _foldedWidth;
        private float _width;
        private float _foldFrom;
        private float _foldTo;
        private float _foldElapsed;
        private bool _isFolding;
        private float _clearSeconds;
        private RectTransform _root;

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

        /// <summary>판의 글자 (펴졌을 때의 글. 접혀 있어도 같다).</summary>
        public string Text => _label.text;

        /// <summary>판의 꼬리의 글자. 꼬리가 없으면 빈 문자열이다 (접혀 있어도 같다).</summary>
        public string QuestText => _hasQuest ? _questLabel.text : string.Empty;

        /// <summary>실내에서 글을 접어 그림과 수만 보이면 true (접히는 중도 든다).</summary>
        public bool IsFolded => _isFolded;

        /// <summary>지금 판에 그려진 글자: 펴졌으면 Text, 접혔으면 수 (없으면 빈 문자열).</summary>
        public string ShownText => !_isFolded ? _label.text : _hasCount ? _countLabel.text : string.Empty;

        /// <summary>새 목표가 판에 오른 횟수. 가리킴이 이것이 늘 때마다 잠깐 보인다.</summary>
        public int GoalCount { get; private set; }

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            Services.TryGet(out _device);
            _plateRect = (RectTransform)_plate.transform;
            _labelRight = _label.rectTransform.offsetMax.x;
            _root = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        }

        private void OnEnable()
        {
            _bus.Subscribe<GuideGoalChanged>(OnGuideGoalChanged);
            _bus.Subscribe<DayShown>(OnDayShown);
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<ActionMarkChanged>(OnActionMarkChanged);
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
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<ActionMarkChanged>(OnActionMarkChanged);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        /// <summary>판을 눌렀다. 그림이 한 번 튀고 가리킴이 다시 보인다. 실내에서 접혀 있었으면 글을 편다 (무언가를 겨누는 중에도).</summary>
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

            Unfold(true);
            _bus.Publish(new GuideGoalPressed());
            _bus.Publish(new ButtonPressed(ButtonKind.Tap));
        }

        /// <summary>실제 시간을 흘린다: 도장, 끝의 인사, 그림의 튐, 실내에서 글을 펴 두는 시간과 접힘. 조작이 잠긴 동안에는 흐르지 않는다. Update 와 같은 경로이고 시험이 시간을 넘길 때도 쓴다. 판이 바뀌는 때 말고는 할당이 없다.</summary>
        public void Advance(float realSeconds)
        {
            if (_isLocked)
            {
                return;
            }

            Pop(realSeconds);
            Fold(realSeconds);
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
        // 아침과 돌아온 때에는 실내의 판도 글을 다시 편다 (침대 곁에서 깨면 무엇을 할 날인지 읽는다).
        private void OnDayShown(DayShown message)
        {
            if (message.Kind == DayShownKind.Away && _plate.activeSelf && !IsStamping)
            {
                StartPop(_settings.CountScale);
            }

            Unfold(false);
        }

        // 실내에 들어서면 글을 잠깐 펴고, 바깥이면 늘 펴 둔다.
        private void OnRegionEntered(RegionEntered message)
        {
            _isRoom = message.IsIndoor;
            Unfold(false);
        }

        // 꺾쇠가 뜨거나 옮겨 갔다. 펴진 판이 그것을 덮는지는 프레임마다 지금 카메라로 잰다 (Fold).
        private void OnActionMarkChanged(ActionMarkChanged message)
        {
            _hasMark = message.IsVisible;
            _mark = message.Area;
        }

        private void OnControlsLockChanged(ControlsLockChanged message)
        {
            _isLocked = message.IsLocked;
        }

        private void OnLocaleChanged(Locale locale)
        {
            if (_plate.activeSelf)
            {
                Write(_shown, IsStamping ? _shown.Total : _shown.Count, true);
            }
        }

        private void Stamp()
        {
            _stampRemaining = _settings.StampSeconds;
            _icon.sprite = _stamp;
            Write(_shown, _shown.Total, false);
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

            // 새 목표는 실내에서도 글을 펴서 보인다.
            _roomRemaining = isNew ? _settings.RoomGoalSeconds : _roomRemaining;
            _icon.sprite = PictureOf(message);
            Write(message, message.Count, !isNew);
            if (isNew)
            {
                GoalCount++;
            }

            if (isNew || isCountUp)
            {
                StartPop(_settings.CountScale);
            }
        }

        // 글자는 목표나 수나 언어가 바뀔 때만 만들어 글자 칸에 쓴다. 수가 없는 목표의 문장에는 자리표시가 없다.
        // keepsFold: 같은 목표의 수나 언어만 바뀌었다. 접혀 있었으면 접힌 채 둔다 (창을 닫는 프레임처럼 꺾쇠가 잠깐 없는 사이에 펴졌다 접히며 튀지 않는다).
        private void Write(GuideGoalChanged goal, int count, bool keepsFold)
        {
            StringTable table = GameText.CurrentTable();
            string key = TextKeys.GuideGoal(goal.Goal);
            _hasCount = goal.Total >= 1;
            if (_hasCount)
            {
                string counted = count.ToString(CultureInfo.InvariantCulture) + "/" + goal.Total.ToString(CultureInfo.InvariantCulture);
                _countLabel.text = counted;
                _label.text = string.IsNullOrEmpty(goal.ItemId)
                    ? GameText.Format(table, key, counted)
                    : GameText.Format(table, key, GameText.Get(table, TextKeys.ItemName(goal.ItemId)), counted);
            }
            else
            {
                _label.text = GameText.Get(table, key);
            }

            _hasQuest = goal.QuestTotal > 0;
            if (_hasQuest)
            {
                _questLabel.text = GameText.Format(
                    table, TextKeys.GuideQuest,
                    goal.QuestDone.ToString(CultureInfo.InvariantCulture) + "/" + goal.QuestTotal.ToString(CultureInfo.InvariantCulture));
            }

            Measure();
            _isFolded = WantsFold() || (keepsFold && _isFolded && CanFold());
            _isFolding = false;
            _clearSeconds = 0f;
            _width = _isFolded ? _foldedWidth : _fullWidth;
            Apply();
        }

        // 펴진 폭과 접힌 폭을 잰다. 수와 꼬리의 칸은 그 목표에 있을 때만 켜 둔다. 접힌 폭: 그림과 수. 수를 세지 않는 목표면 그림만 남고 좌우 여백이 같다.
        private void Measure()
        {
            _countLabel.gameObject.SetActive(_hasCount);
            _questLabel.gameObject.SetActive(_hasQuest);
            FitWidth();
            _foldedWidth = _hasCount
                ? _countLabel.rectTransform.offsetMin.x - _labelRight + Mathf.Ceil(_countLabel.preferredWidth)
                : _icon.rectTransform.anchoredPosition.x * 2f;
        }

        // 판을 글의 폭에 맞춘다 (펴진 모양). 글자 칸의 좌우 여백은 빌더가 정한 그대로고, 꼬리가 켜져 있으면 그만큼 오른쪽을 비운다.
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
            _fullWidth = Mathf.Min(label.offsetMin.x - label.offsetMax.x + Mathf.Ceil(_label.preferredWidth), _maxWidth);
            _width = _fullWidth;
            ApplyWidth();
        }

        // 판을 지금 모양 (펴짐, 접힘) 과 지금 폭으로 놓는다. 글자는 다시 쓰지 않고 칸의 묶음만 보이거나 숨긴다 (오브젝트를 켜고 끄면 할당이 있다, 실측).
        private void Apply()
        {
            _labelGroup.alpha = _isFolded ? 0f : 1f;
            _questGroup.alpha = _isFolded ? 0f : 1f;
            _countGroup.alpha = _isFolded ? 1f : 0f;
            ApplyWidth();
        }

        // 누르는 자리는 판의 자식이라 판을 따라 줄어든다: 접힌 만큼 오른쪽으로 다시 늘려 펴진 폭을 지킨다.
        private void ApplyWidth()
        {
            _plateRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _width);
            if (_tap != null)
            {
                _tap.offsetMax = new Vector2(Mathf.Max(0f, _fullWidth - _width), _tap.offsetMax.y);
            }
        }

        // 접을 수 있는 판인가: 실내이고, 도장이 찍혀 있지 않고, 끝의 인사가 아니다.
        private bool CanFold()
        {
            return _isRoom && !IsStamping && _shown.Goal != GuideGoalKind.Farewell;
        }

        // 실내에서 글을 보일 시간이 다했거나, 펴진 판이 겨눈 것을 덮으면 접는다. 판을 눌러 편 글은 그 시간 동안 덮어도 펴 둔다.
        private bool WantsFold()
        {
            return CanFold() && (_roomRemaining <= 0f || (!_isHeldOpen && IsCovering()));
        }

        // 펴진 판의 사각형이 꺾쇠의 획이 닿는 사각형과 겹치는가. 둘 다 뷰포트 비율로 옮겨 견준다 (HudCornerReporter 와 같은 셈). 할당하지 않는다.
        private bool IsCovering()
        {
            if (!_hasMark || _worldCamera == null)
            {
                return false;
            }

            Rect area = _root.rect;
            Rect local = _plateRect.rect;
            float left = -_plateRect.pivot.x * _fullWidth;
            Vector2 first = ToViewport(area, _plateRect.TransformPoint(new Vector3(left, local.yMin, 0f)));
            Vector2 second = ToViewport(area, _plateRect.TransformPoint(new Vector3(left + _fullWidth, local.yMax, 0f)));
            Vector3 markMin = _worldCamera.WorldToViewportPoint(new Vector3(_mark.xMin, _mark.yMin, 0f));
            Vector3 markMax = _worldCamera.WorldToViewportPoint(new Vector3(_mark.xMax, _mark.yMax, 0f));
            return Mathf.Min(first.x, second.x) < markMax.x && markMin.x < Mathf.Max(first.x, second.x)
                && Mathf.Min(first.y, second.y) < markMax.y && markMin.y < Mathf.Max(first.y, second.y);
        }

        // 루트 캔버스는 화면 전체를 덮으므로 그 안의 비율이 곧 뷰포트다.
        private Vector2 ToViewport(Rect area, Vector3 world)
        {
            Vector3 local = _root.InverseTransformPoint(world);
            return new Vector2((local.x - area.xMin) / area.width, (local.y - area.yMin) / area.height);
        }

        // 글을 보일 시간을 다시 채우고, 펴도 되면 그 자리에서 편다 (목표가 바뀌었다, 판을 눌렀다, 지역에 들어섰다, 아침이다).
        // isPress: 판을 눌렀다. 겨눈 것을 덮더라도 그 시간 동안은 글을 편다.
        private void Unfold(bool isPress)
        {
            _roomRemaining = _settings.RoomGoalSeconds;
            _isHeldOpen = isPress;
            if (_plate.activeSelf && _isFolded && !WantsFold())
            {
                SetFolded(false);
            }
        }

        // 접을 때는 폭이 지금 폭에서 접힌 폭으로 미끄러지고, 펼 때는 바로 편다 (글이 좁은 판 밖으로 삐져나오지 않는다).
        private void SetFolded(bool isFolded)
        {
            float from = _width;
            _isFolded = isFolded;
            _clearSeconds = 0f;
            _width = isFolded ? _foldedWidth : _fullWidth;
            _isFolding = isFolded && _width < from;
            if (_isFolding)
            {
                _foldFrom = from;
                _foldTo = _width;
                _foldElapsed = 0f;
                _width = from;
            }

            Apply();
        }

        // 실내에서 글이 보인 시간을 흘리고 (접혀 있거나 도장이 찍힌 동안에는 닳지 않는다) 접힘을 맞춘다. 접힐 때만 폭이 미끄러진다.
        // 접힌 판은 접혀 있을 까닭이 GoalUnfoldSeconds 동안 내내 없어야 다시 편다: 시설 사이를 걷는 한두 걸음, 창을 닫는 프레임에는 펴지 않는다.
        private void Fold(float realSeconds)
        {
            if (_isRoom && !_isFolded && !IsStamping && _roomRemaining > 0f)
            {
                _roomRemaining = Mathf.Max(0f, _roomRemaining - realSeconds);
                _isHeldOpen = _isHeldOpen && _roomRemaining > 0f;
            }

            bool wantsFold = WantsFold();
            if (wantsFold && !_isFolded)
            {
                SetFolded(true);
            }
            else if (!wantsFold && _isFolded)
            {
                _clearSeconds += realSeconds;
                if (_clearSeconds >= _settings.GoalUnfoldSeconds)
                {
                    // 겨누다가 물러섰고 시간이 남았다. 판이 다시 펴질 때 그림이 한 번 튄다 (어디가 바뀌었는지 눈이 간다).
                    SetFolded(false);
                    if (!IsStamping)
                    {
                        StartPop(_settings.CountScale);
                    }
                }
            }
            else
            {
                _clearSeconds = 0f;
            }

            if (!_isFolding)
            {
                return;
            }

            _foldElapsed += realSeconds;
            float progress = Mathf.Clamp01(_foldElapsed / _settings.GoalFoldSeconds);
            _width = Mathf.Lerp(_foldFrom, _foldTo, Mathf.SmoothStep(0f, 1f, progress));
            _isFolding = progress < 1f;
            Apply();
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
