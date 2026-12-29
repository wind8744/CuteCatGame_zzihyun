using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using CatGames.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 두 엄지의 조작 (허브 §6.1): 떠 있는 스틱, 밀치기 단추(짧게·길게), 모으기 고리와 쿨다운, 소품 단추와 남은 횟수, 왼손 배치.
    /// 값은 공통 패키지의 TouchStick·TouchButton 이 가상 게임패드로 넣는다. 여기서는 그림과 배치, 잠금만 맡는다.
    /// 구역은 카드와 훑기의 누름 판보다 앞이라, 그때부터 쥔 손가락도 시작하는 순간 먹는다.
    /// 누르는 구역은 화면 끝까지이고(세이프에어리어를 따르지 않는다), 그림만 세이프에어리어 안에 선다.
    /// 카드(대진, 교대, 결과, 다시 보기, 일시정지)가 떠 있는 동안에는 그림을 감춘다: 쓸 수 없는 단추가 카드의 단추 곁에 서 있지 않는다. 구역은 그대로 받는다.
    /// </summary>
    public sealed class MatchControls : MonoBehaviour
    {
        [SerializeField] private SafeAreaFitter _fitter;
        [SerializeField] private TouchStick _stick;
        [SerializeField] private TouchButton _shove;

        // 스틱을 한 번 써 볼 때까지 그 자리를 알리는 옅은 고리 (허브 §6.3)
        [SerializeField] private CanvasGroup _hint;
        [SerializeField] private RectTransform _shoveArt;
        [SerializeField] private CanvasGroup _shoveGroup;
        [SerializeField] private RectTransform _shoveFace;
        [SerializeField] private CanvasGroup _pressed;
        [SerializeField] private Image _cooldown;
        [SerializeField] private CanvasGroup _chargeGroup;
        [SerializeField] private Image _charge;

        // 소품 단추. 그림과 누르는 자리가 같고 밀치기 구역의 위에 얹힌다. 아이콘의 자리는 ItemKind 의 번호 − 1 이다.
        [SerializeField] private TouchButton _item;
        [SerializeField] private CanvasGroup _itemGroup;
        [SerializeField] private RectTransform _itemFace;
        [SerializeField] private CanvasGroup _itemPressed;
        [SerializeField] private CanvasGroup _itemEmpty;
        [SerializeField] private CanvasGroup _itemIconGroup;
        [SerializeField] private Image _itemIcon;
        [SerializeField] private Sprite[] _itemIcons = Array.Empty<Sprite>();
        [SerializeField] private CanvasGroup[] _itemDots = Array.Empty<CanvasGroup>();

        // 빈 점. 한 번만 쓰는 소품은 하나만 보인다.
        [SerializeField] private CanvasGroup[] _itemDotPlates = Array.Empty<CanvasGroup>();

        [Header("Feel")]
        [SerializeField] private float _showPerSecond = 7f;
        [SerializeField] private float _itemBusyAlpha = 0.55f;
        [SerializeField] private float _itemEmptyAlpha = 0.35f;
        [SerializeField] private float _hintPulse = 3.5f;
        [SerializeField] private float _hintMinAlpha = 0.25f;
        [SerializeField] private float _pressedScale = 0.94f;
        [SerializeField] private float _readyPulse = 0.05f;
        [SerializeField] private float _readyPulseSpeed = 22f;
        [SerializeField] private Color _chargingColor = Color.white;
        [SerializeField] private Color _readyColor = Color.yellow;

        private EventBus _bus;
        private DeviceSettings _settings;
        private bool _isMirrored;
        private bool _hasUsedStick;
        private ItemKind _shownItem;
        private bool _isPaused;

        // 이번 턴을 쉰다 (같은 편의 다른 사람이 달린다): 누를 수 없는 조작은 보이지도 잡히지도 않는다
        private bool _isResting;

        // 그림이 보이는 만큼 (0..1). 카드가 뜨면 0 으로 간다.
        private float _shown;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _settings = Services.Get<DeviceSettings>();
            ShowArt(0f, false);
        }

        private void OnEnable()
        {
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _bus.Subscribe<MatchBegan>(OnMatchBegan);
            _bus.Subscribe<PauseChanged>(OnPauseChanged);
            _bus.Subscribe<OnlineMenuChanged>(OnOnlineMenuChanged);
            _shove.Pressed += OnShovePressed;
            _item.Pressed += OnItemPressed;
            _stick.Tapped += OnStickTapped;
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _bus.Unsubscribe<MatchBegan>(OnMatchBegan);
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
            _bus.Unsubscribe<OnlineMenuChanged>(OnOnlineMenuChanged);
            _shove.Pressed -= OnShovePressed;
            _item.Pressed -= OnItemPressed;
            _stick.Tapped -= OnStickTapped;
        }

        private void SetLocked(bool isLocked)
        {
            _stick.SetLocked(isLocked);
            _shove.SetLocked(isLocked);
            _item.SetLocked(isLocked);
        }

        // 왼손 배치: 스틱과 밀치기, 소품만 좌우를 바꾼다. 위의 HUD 는 그대로다 (읽는 것이지 누르는 것이 아니다).
        private void FollowHand()
        {
            if (_settings.IsLeftHanded == _isMirrored) return;
            _isMirrored = _settings.IsLeftHanded;
            _stick.ReleaseHeld();
            _shove.ReleaseHeld();
            _item.ReleaseHeld();
            Mirror((RectTransform)_stick.transform);
            Mirror((RectTransform)_shove.transform);
            _fitter.Rebase(OnRebasing);
        }

        private void OnRebasing()
        {
            Mirror((RectTransform)_hint.transform);
            Mirror(_shoveArt);
            Mirror((RectTransform)_item.transform);
        }

        /// <summary>화면의 세로 가운데를 축으로 자리를 뒤집는다.</summary>
        internal static void Mirror(RectTransform rect)
        {
            Vector2 min = rect.anchorMin;
            Vector2 max = rect.anchorMax;
            Vector2 position = rect.anchoredPosition;
            rect.anchorMin = new Vector2(1f - max.x, min.y);
            rect.anchorMax = new Vector2(1f - min.x, max.y);
            rect.anchoredPosition = new Vector2(-position.x, position.y);
        }

        /// <summary>그 단계에 조작의 그림이 보이는가: 카드가 판을 덮는 동안에는 감춘다.</summary>
        public static bool ShowsControls(MatchStage stage)
        {
            return stage == MatchStage.Sweep || stage == MatchStage.Prep || stage == MatchStage.Run || stage == MatchStage.HalfEnd || stage == MatchStage.MatchEnd;
        }

        /// <summary>
        /// 그 순간에 이 사람의 조작 그림이 보이는가. 온라인 경기의 끝에서는 거둔다: 가운데 아래에 승패의 글이 서므로,
        /// 이모트 줄이 조작의 위가 아니라 카드 때의 아래 자리에 서야 글을 가리지 않는다 (곧 뜨는 결과 카드의 줄과 같은 자리다).
        /// </summary>
        public static bool ShowsControls(in MatchFrame frame)
        {
            bool isYielding = frame.Stage == MatchStage.MatchEnd && frame.CanEmote;
            return ShowsControls(frame.Stage) && !frame.IsResting && !isYielding;
        }

        private void ShowArt(float shown, bool hasItem)
        {
            _shown = shown;
            _shoveGroup.alpha = shown;
            _itemGroup.alpha = hasItem ? shown : 0f;
            if (shown <= 0f) _hint.alpha = 0f;
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            float time = ScreenClock.Now;
            if (frame.IsResting != _isResting)
            {
                _isResting = frame.IsResting;
                SetLocked(_isPaused || _isResting);
            }

            bool isShown = !_isPaused && ShowsControls(frame);

            // 카드가 덮을 때는 곧바로 감춘다 (카드 위에 남은 단추가 눌릴 것처럼 보인다). 돌아올 때만 스르르 나타난다.
            float shown = isShown ? Mathf.MoveTowards(_shown, 1f, _showPerSecond * ScreenClock.Delta) : 0f;
            bool hasItem = frame.Item != ItemKind.None;
            if (shown != _shown || _itemGroup.alpha != (hasItem ? shown : 0f)) ShowArt(shown, hasItem);
            _itemGroup.blocksRaycasts = hasItem && isShown;

            _hasUsedStick |= _stick.IsHeld;
            _hint.alpha = _hasUsedStick ? 0f : _shown * Mathf.Lerp(_hintMinAlpha, 1f, (Mathf.Sin(time * _hintPulse) + 1f) * 0.5f);

            bool isPressed = _shove.IsPressed;
            _pressed.alpha = isPressed ? 1f : 0f;
            _cooldown.fillAmount = frame.Cooldown;

            bool isCharging = frame.Charge > 0f;
            bool isReady = frame.Charge >= frame.ChargeReadyAt;
            _chargeGroup.alpha = isCharging ? 1f : 0f;
            _charge.fillAmount = frame.Charge;
            _charge.color = isReady ? _readyColor : _chargingColor;
            float pulse = isCharging && isReady ? _readyPulse * Mathf.Sin(time * _readyPulseSpeed) : 0f;
            _shoveFace.localScale = Vector3.one * ((isPressed ? _pressedScale : 1f) + pulse);
            ShowItem(frame);
        }

        private void ShowItem(MatchFrame frame)
        {
            if (frame.Item == ItemKind.None) return;
            if (frame.Item != _shownItem)
            {
                _shownItem = frame.Item;
                _itemIcon.sprite = _itemIcons[(int)frame.Item - 1];
            }

            bool isLeft = frame.ItemUses > 0;
            bool isPressed = isLeft && _item.IsPressed;
            _itemPressed.alpha = isPressed ? 1f : 0f;
            _itemEmpty.alpha = isLeft ? 0f : 1f;
            bool isBusy = frame.Stage == MatchStage.Run && !frame.IsItemReady;
            _itemIconGroup.alpha = !isLeft ? _itemEmptyAlpha : (isBusy ? _itemBusyAlpha : 1f);
            _itemFace.localScale = Vector3.one * (isPressed ? _pressedScale : 1f);
            for (int i = 0; i < _itemDots.Length; i++) _itemDots[i].alpha = i < frame.ItemUses ? 1f : 0f;
            for (int i = 0; i < _itemDotPlates.Length; i++) _itemDotPlates[i].alpha = i < frame.ItemUsesFull ? 1f : 0f;
        }

        private void OnMatchBegan(MatchBegan message)
        {
            FollowHand();
            _isResting = false;
            SetLocked(false);
        }

        // 멈춘 동안에는 프레임이 오지 않는다: 그 자리에서 감춘다. 이어 하면 숫자를 세는 동안 돌아온다.
        private void OnPauseChanged(PauseChanged change)
        {
            FollowHand();
            SetLocked(change.IsPaused || _isResting);
            _isPaused = change.IsPaused;
            if (_isPaused)
            {
                ShowArt(0f, false);
                _itemGroup.blocksRaycasts = false;
            }
        }

        // 온라인의 나가기 창: 경기는 돌지만 내 손은 쉰다. 멈춤과 같이 잠그고 그림을 거둔다.
        private void OnOnlineMenuChanged(OnlineMenuChanged change)
        {
            OnPauseChanged(new PauseChanged(change.IsOpen));
        }

        private void OnShovePressed()
        {
            _bus.Publish(new ShoveTouched());
        }

        private void OnItemPressed()
        {
            _bus.Publish(new ItemTouched());
        }

        // 카드가 떠 있을 때도 스틱이 손가락을 먼저 받는다 (그대로 쥐고 있으면 시작하는 순간 먹는다). 톡 누른 것이면 화면을 누른 것으로 넘긴다.
        private void OnStickTapped()
        {
            _bus.Publish(new SkipRequested());
        }
    }
}
