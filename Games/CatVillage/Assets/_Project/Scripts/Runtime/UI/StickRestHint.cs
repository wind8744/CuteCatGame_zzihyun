using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using CatGames.UI;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 첫 만남의 조이스틱 안내 (M10d R2): 처음 한 번 걸을 때까지 조이스틱 구역의 쉬는 자리(아래 바깥 모서리, Safe Area 안)에 흐린 원판과 발바닥을 보인다.
    /// 그동안 조이스틱 구역 밖의 빈 월드(어느 UI 도 받지 않는 자리)를 누르면 그 원판이 한 번 튀어 "여기를 대고 끌어라"를 알린다.
    /// 월드를 누르면 (구역 밖은 누른 순간, 구역 안은 밀지 않고 짧게 뗀 순간) 버스에 알린다 (WorldTapped). 아직 버튼을 누른 적이 없고 할 일이 떠 있으면 안내가
    /// 동작 버튼을 튀게 하고 (GuideNudge Press), 그때 원판은 튀지 않는다 (M10f): 작물을 직접 누른 사람에게 스틱이 답하지 않는다. 걸은 뒤에도 이것은 계속 알린다.
    /// 안내가 걸을 때라고 알려도 (GuideNudge, 걷는 법의 GuideHint. M10f S4) 같은 원판이 튄다.
    /// 걷기(Move 액션이 0 이 아님: 화면 조이스틱, 키보드, 게임패드)가 한 번 되면 이 판에서는 다시 보이지 않는다. 저장하지 않는다 (판마다 첫 걸음 전 잠깐이다).
    /// 조이스틱을 쥔 동안(진짜 원판이 보임)과 조작이 잠긴 동안(창·대사·지도)은 숨는다. 게임플레이를 모른다: 입력 액션과 버스만 본다.
    /// 고양이가 원판 밑에 오면 원판을 더 흐리게 하고 발바닥을 숨긴다 (M10d R3: 좌우 반전 구석에서 고양이가 깔렸다).
    /// 누름은 IA_Gameplay 의 Tap(PassThrough) 사본으로 받는다 (월드를 덮는 누름 판을 더하지 않는다). 빈 자리인지 묻는 레이캐스트는 누른 순간에만 하고 목록을 다시 쓴다.
    /// </summary>
    public sealed class StickRestHint : MonoBehaviour
    {
        [SerializeField] private ControlSettings _settings;
        [SerializeField] private FloatingStick _stick;
        [SerializeField] private InputActionReference _moveAction;
        [SerializeField] private InputActionReference _pressAction;
        [Tooltip("The faint disc and paw. Its anchored position is the rest spot inside the stick zone.")]
        [SerializeField] private RectTransform _disc;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private GameObject _paw;
        [Tooltip("The player cat. The disc fades and hides its paw while it covers the cat.")]
        [SerializeField] private Transform _watched;
        [SerializeField] private Camera _worldCamera;

        private EventBus _bus;
        private InputAction _move;
        private InputAction _press;
        private RectTransform _zone;
        private SafeAreaFitter _safeArea;
        private Canvas _canvas;
        private PointerEventData _pointer;
        private List<RaycastResult> _hits;
        private bool _isDismissed;

        // 방금 알린 누름에 안내가 동작 버튼으로 답했다.
        private bool _isButtonNudged;
        private bool _isLocked;
        private DeviceSettings _device;
        private float _bounceStart = float.NegativeInfinity;

        /// <summary>안내 원판이 보이면 true.</summary>
        public bool IsShown => _group.alpha > 0f;

        /// <summary>한 번 걸어 이 판에서는 다시 보이지 않으면 true.</summary>
        public bool IsDismissed => _isDismissed;

        /// <summary>원판이 고양이를 덮어 더 흐리게 그리고 있으면 true.</summary>
        public bool IsCoveringWatched { get; private set; }

        /// <summary>빈 월드를 눌러 원판이 튄 횟수 (시험이 본다).</summary>
        public int BounceCount { get; private set; }

        /// <summary>원판의 쉬는 자리 (조이스틱 구역의 로컬, 튐을 뺀 것).</summary>
        public Vector2 RestPosition { get; private set; }

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _zone = (RectTransform)_stick.transform;
            _safeArea = GetComponentInParent<SafeAreaFitter>();
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
            _move = _moveAction.action.Clone();
            _press = _pressAction.action.Clone();
            _hits = new List<RaycastResult>();
            Services.TryGet(out _device);
        }

        private void OnEnable()
        {
            _stick.Tapped += OnStickTapped;
            _press.performed += OnPressPerformed;
            _press.Enable();
            _move.Enable();
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Subscribe<GuideNudge>(OnGuideNudge);
            _bus.Subscribe<GuideHint>(OnGuideHint);
        }

        private void OnDisable()
        {
            _stick.Tapped -= OnStickTapped;
            _press.performed -= OnPressPerformed;
            _press.Disable();
            _move.Disable();
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Unsubscribe<GuideNudge>(OnGuideNudge);
            _bus.Unsubscribe<GuideHint>(OnGuideHint);
        }

        private void OnDestroy()
        {
            _move.Dispose();
            _press.Dispose();
        }

        private void LateUpdate()
        {
            if (!_isDismissed && _move.ReadValue<Vector2>().sqrMagnitude > 0f)
            {
                _isDismissed = true;
            }

            bool isShown = !_isDismissed && !_isLocked && !_stick.IsHeld;
            if (!isShown)
            {
                _group.alpha = 0f;
                IsCoveringWatched = false;
                return;
            }

            RestPosition = RestSpot();
            float progress = (Time.unscaledTime - _bounceStart) / _settings.StickHintBounceSeconds;
            float bounce = progress >= 0f && progress < 1f ? Mathf.Sin(progress * Mathf.PI) * _settings.StickHintBounceDistance : 0f;
            _disc.anchoredPosition = RestPosition + Vector2.up * bounce;

            // 자리를 옮긴 뒤에 덮는지 본다.
            bool isCovering = StickCover.Covers(_disc, StickCover.EventCamera(_canvas), _watched, _worldCamera, _settings.StickCoverHeight);
            IsCoveringWatched = isCovering;
            _group.alpha = isCovering ? _settings.StickHintAlpha * _settings.StickCoverAlpha : _settings.StickHintAlpha;
            if (_paw != null && _paw.activeSelf == isCovering)
            {
                _paw.SetActive(!isCovering);
            }
        }

        /// <summary>원판을 한 번 튀게 한다 (빈 월드를 누른 것과 같다). 숨어 있으면 아무 일도 없다.</summary>
        public void Bounce()
        {
            if (_isDismissed || _isLocked)
            {
                return;
            }

            _bounceStart = Time.unscaledTime;
            BounceCount++;
        }

        // 쉬는 자리: 구역의 아래 바깥 모서리(구역이 화면 왼쪽이면 왼쪽 아래, 좌우 반전이면 오른쪽 아래)에서 Safe Area 여백 + StickHintInset + 반지름 안쪽.
        private Vector2 RestSpot()
        {
            Rect zone = _zone.rect;
            Vector4 insets = _safeArea != null ? _safeArea.AppliedInsets : Vector4.zero;
            float radius = _settings.StickRadius;
            bool isLeft = _zone.anchorMin.x < 0.5f;
            float edge = (isLeft ? insets.x : insets.z) + _settings.StickHintInset + radius;
            float x = isLeft ? edge : zone.width - edge;
            float y = insets.y + _settings.StickHintInset + radius;
            return new Vector2(x, y);
        }

        // 누른 순간: 조이스틱 구역 밖이고 어느 UI 도 받지 않는 자리면 월드를 누른 것이다. 동작 버튼이 답하지 않으면 원판이 튄다 (안내가 보이는 동안만).
        private void OnPressPerformed(InputAction.CallbackContext context)
        {
            if (_isLocked || !TryGetPressPosition(context, out Vector2 screenPosition))
            {
                return;
            }

            Camera eventCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (RectTransformUtility.RectangleContainsScreenPoint(_zone, screenPosition, eventCamera) || IsOverUi(screenPosition))
            {
                return;
            }

            if (!TellWorldTapped())
            {
                Bounce();
            }
        }

        // 구역 안에서는 손가락 밑에 진짜 원판이 떠 있었다. 안내 원판까지 튀지 않는다.
        private void OnStickTapped()
        {
            if (!_isLocked)
            {
                TellWorldTapped();
            }
        }

        // 월드를 눌렀다고 알린다. 안내가 같은 호출 안에서 동작 버튼을 튀게 했으면 true.
        private bool TellWorldTapped()
        {
            _isButtonNudged = false;
            _bus.Publish(new WorldTapped());
            return _isButtonNudged;
        }

        private bool IsOverUi(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            _pointer ??= new PointerEventData(eventSystem);
            _pointer.position = screenPosition;
            _hits.Clear();
            eventSystem.RaycastAll(_pointer, _hits);
            bool isOver = _hits.Count > 0;
            _hits.Clear();
            return isOver;
        }

        private static bool TryGetPressPosition(InputAction.CallbackContext context, out Vector2 screenPosition)
        {
            screenPosition = default;
            if (context.control.parent is TouchControl touch)
            {
                if (touch.phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.Began)
                {
                    return false;
                }

                screenPosition = touch.position.ReadValue();
                return true;
            }

            if (context.control.device is Pointer pointer && context.ReadValueAsButton())
            {
                screenPosition = pointer.position.ReadValue();
                return true;
            }

            return false;
        }

        // 안내가 알린다 (M10f S4): 걸어가야 하는데 아직 한 번도 걷지 않았다. 스스로 튀는 것이라 흔들림을 줄이는 설정이면 가만히 있는다.
        private void OnGuideNudge(GuideNudge nudge)
        {
            _isButtonNudged |= nudge.Kind == GuideNudgeKind.Press;
            if (nudge.Kind == GuideNudgeKind.Walk)
            {
                BounceUnasked();
            }
        }

        // "발바닥 원을 밀면" 이 뜰 때 그 원이 함께 튀어 어느 것인지 보인다.
        private void OnGuideHint(GuideHint hint)
        {
            if (hint.IsGiven && hint.Key == TextKeys.NoticeGuideWalk)
            {
                BounceUnasked();
            }
        }

        private void BounceUnasked()
        {
            if (_device == null || !_device.IsReduceShakeOn)
            {
                Bounce();
            }
        }

        private void OnControlsLockChanged(ControlsLockChanged changed)
        {
            _isLocked = changed.IsLocked;
        }
    }
}
