using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 대상을 부드럽게 따라가되 지역 밖이 보이지 않도록 범위를 제한한다.
    /// 지역에 흙(밭)이 있고 대상이 그 가까이(위아래로 GameSettings.FarmCameraRange, 좌우로 FarmCameraSideRange)에 있으면 흙 전체가 HUD 띠 사이에 보이는 쪽으로 치우친다.
    /// 그 바깥(FarmCameraBlend, FarmCameraSideBlend)에서는 붙드는 테두리에서의 치우침을 거리에 따라 줄인다 (M11 R1). 대상은 언제나 보이고, 치우침 때문에 화면 좌우 끝(CameraSideKeep)으로 밀리지 않는다.
    /// 대상이 오른쪽 아래 조작 뭉치(HudCornerChanged) 밑으로 들어가면 지역의 아래 가장자리를 넘어서라도 카메라를 내려 대상을 뭉치 위에 둔다 (M10d S6a).
    /// 뭉치의 자리는 HUD 가 버스로 알린다 (화면비·Safe Area 마다 다르다, 좌우 반전이면 왼쪽 아래다). 멈춘 카메라가 고양이를 버튼 밑에 숨기지 않게 한다.
    /// 동작 버튼의 대상 꺾쇠(ActionTargetMark)가 화면 위 HUD 띠(ControlSettings.CameraTopBand)에 들어가면 지역 위 가장자리를 넘어서라도 카메라를 올린다 (M10d R2: 집 북쪽 시설 줄). 꺾쇠보다 높이 뜨는 먹이 말풍선(PetFoodBubble)도 같다 (M11c S22b).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        // 치우쳐도 대상(고양이)의 중심이 보이는 띠 안에서 이만큼(월드 단위, 반 칸) 안쪽에 남는다. 몸이 가장자리에 잘리지 않는다.
        private const float TargetMargin = 0.5f;

        [SerializeField] private Transform _target;
        [SerializeField, Min(0f)] private float _smoothTime = 0.15f;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private ControlSettings _controls;
        [Tooltip("The action target mark. The camera keeps its corners below the top HUD band.")]
        [SerializeField] private ActionTargetMark _mark;
        [Tooltip("The food bubble above a pet. The camera keeps it below the top HUD band too.")]
        [SerializeField] private PetFoodBubble _bubble;

        private Camera _camera;
        private Vector3 _velocity;
        private Bounds _bounds;
        private bool _hasBounds;
        private Bounds _focus;
        private bool _hasFocus;
        private EventBus _bus;
        private Rect _hudCorner;
        private bool _hasHudCorner;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<HudCornerChanged>(OnHudCornerChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<HudCornerChanged>(OnHudCornerChanged);
        }

        private void LateUpdate()
        {
            Vector3 desired = GetDesiredPosition();
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, _smoothTime);
        }

        /// <summary>카메라가 보일 수 있는 지역의 범위를 정한다.</summary>
        public void SetBounds(Bounds bounds)
        {
            _bounds = bounds;
            _hasBounds = true;
        }

        /// <summary>지역의 흙을 둘러싼 사각형(월드)을 정한다. 대상이 그 가까이에 있으면 그 사각형이 보이는 쪽으로 치우친다.</summary>
        public void SetFocus(Bounds focus)
        {
            _focus = focus;
            _hasFocus = true;
        }

        /// <summary>흙이 없는 지역이다. 치우치지 않는다.</summary>
        public void ClearFocus()
        {
            _hasFocus = false;
        }

        /// <summary>보간 없이 즉시 대상 위치로 옮긴다. 지역을 바꾼 직후에 쓴다.</summary>
        public void SnapToTarget()
        {
            _velocity = Vector3.zero;
            transform.position = GetDesiredPosition();
        }

        private Vector3 GetDesiredPosition()
        {
            Vector3 position = _target.position;
            position.z = transform.position.z;

            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            float lean = _hasFocus && _settings != null ? FocusWeight(position) : 0f;
            if (lean > 0f)
            {
                // 붙드는 테두리 안에서는 대상의 자리에서, 바깥에서는 테두리의 가장 가까운 점에서 치우침을 재고 그 몫만큼 옮긴다.
                // 바깥에서 치우침이 걸음에 비례해 고르게 줄어 카메라의 속도가 한결같다 (대상의 자리에서 재면 멀어질수록 치우침이 커졌다가 끝에서 몰아서 줄어 휙 돈다, M11 R1).
                Vector3 hold = HoldPoint(position);
                position += (LeanTowardFocus(hold, halfWidth, halfHeight) - hold) * lean;
            }

            if (!_hasBounds)
            {
                return position;
            }

            position.x = ClampAxis(position.x, _bounds.min.x, _bounds.max.x, halfWidth);
            position.y = ClampAxis(position.y, _bounds.min.y, _bounds.max.y, halfHeight);
            if (_mark != null && _mark.IsVisible && _controls != null)
            {
                position.y = KeepMarkBelowTopBand(position.y, halfHeight);
            }

            if (_hasHudCorner)
            {
                position.y = KeepTargetAboveCorner(position, _target.position, halfWidth, halfHeight);
            }

            return position;
        }

        // 꺾쇠와 먹이 말풍선의 윗변이 위 HUD 띠 아래에 오는 가장 낮은 카메라 높이. 올리기만 한다 (꺾쇠는 고양이 곁이라 고양이는 화면 안에 남는다).
        private float KeepMarkBelowTopBand(float cameraY, float halfHeight)
        {
            float top = _mark.Outline.yMax;
            if (_bubble != null && _bubble.IsVisible)
            {
                top = Mathf.Max(top, _bubble.Top);
            }

            float lowest = top - halfHeight + _controls.CameraTopBand * halfHeight * 2f;
            return Mathf.Max(cameraY, lowest);
        }

        // 대상이 뭉치의 안쪽 변(여백만큼 바깥)보다 구석 쪽이고 윗변(여백만큼 위)보다 아래면, 카메라를 내려 대상을 그 윗변 위에 둔다. 내리기만 한다.
        // 뭉치는 오른쪽 아래, 좌우 반전이면 왼쪽 아래다 (사각형의 가운데가 어느 쪽인지로 안다).
        // 안쪽 변의 CameraHudBlend 바깥부터 조금씩 내려 그 변에서 다 내린다 (M11 R1): 변을 넘는 순간에 한꺼번에 내리면,
        // 밭 쪽으로 치우쳐 화면의 아래쪽에 선 고양이가 뭉치 쪽으로 걸어 들어갈 때 카메라가 튄다 (19.5:9 의 큰길에서 0.2–0.7 칸).
        private float KeepTargetAboveCorner(Vector3 camera, Vector3 target, float halfWidth, float halfHeight)
        {
            float margin = _controls != null ? _controls.CameraHudMargin : 0f;
            float blend = _controls != null ? _controls.CameraHudBlend : 0f;
            float left = camera.x - halfWidth;
            float bottom = camera.y - halfHeight;
            bool isLeftCorner = _hudCorner.center.x < 0.5f;

            // 대상이 안쪽 변에서 구석 쪽으로 들어온 거리 (바깥이면 음수).
            float inside = isLeftCorner
                ? left + _hudCorner.xMax * halfWidth * 2f + margin - target.x
                : target.x - (left + _hudCorner.xMin * halfWidth * 2f - margin);
            if (inside < -blend)
            {
                return camera.y;
            }

            // 대상의 높이가 (아래변 + 뭉치 윗변 + 여백) 이상이 되는 가장 높은 아래변.
            float highestBottom = target.y - margin - _hudCorner.yMax * halfHeight * 2f;
            if (bottom <= highestBottom)
            {
                return camera.y;
            }

            float weight = inside >= 0f || blend <= 0f ? 1f : 1f + inside / blend;
            return camera.y - (bottom - highestBottom) * weight;
        }

        private void OnHudCornerChanged(HudCornerChanged changed)
        {
            _hudCorner = changed.Viewport;
            _hasHudCorner = true;
        }

        // 치우침의 세기: 흙의 사각형에서 위아래로 FarmCameraRange, 좌우로 FarmCameraSideRange 안이면 1 이고 (붙드는 테두리),
        // 그 바깥으로 FarmCameraBlend, FarmCameraSideBlend 에 걸쳐 0 으로 준다. 두 방향의 세기를 곱한다 (어느 한쪽으로 멀어져도 준다).
        // 세기가 거리에 이어져 있어 경계를 오가도 원하는 자리가 튀지 않는다 (M10d S7. 전에는 켜고 꺼서 SmoothDamp 가 0.15초 미끄러졌다).
        // 좌우를 따로 둔 까닭 (M11 R1): 끝 단계의 밭은 화면 너비에 가까워, 좌우로 멀리까지 붙들면 고양이가 화면 끝으로 밀리고 놓을 때 카메라가 휙 돈다.
        private float FocusWeight(Vector3 target)
        {
            float range = _settings.FarmCameraRange;
            if (range <= 0f)
            {
                return 0f;
            }

            float dx = Mathf.Max(0f, Mathf.Max(_focus.min.x - target.x, target.x - _focus.max.x));
            float dy = Mathf.Max(0f, Mathf.Max(_focus.min.y - target.y, target.y - _focus.max.y));
            return Fade(dx - _settings.FarmCameraSideRange, _settings.FarmCameraSideBlend) * Fade(dy - range, _settings.FarmCameraBlend);
        }

        // 테두리 바깥으로 beyond 만큼 나간 대상의 세기: 테두리 안이면 1, blend 에 걸쳐 0 으로 준다. blend 가 0 이면 경계에서 바로 0 이다.
        private static float Fade(float beyond, float blend)
        {
            if (beyond <= 0f)
            {
                return 1f;
            }

            return blend > 0f ? Mathf.Clamp01(1f - beyond / blend) : 0f;
        }

        // 붙드는 테두리(흙의 사각형을 좌우로 FarmCameraSideRange, 위아래로 FarmCameraRange 넓힌 것) 안에서 대상에 가장 가까운 점. 안이면 대상 그대로다.
        private Vector3 HoldPoint(Vector3 target)
        {
            float side = _settings.FarmCameraSideRange;
            float range = _settings.FarmCameraRange;
            return new Vector3(
                Mathf.Clamp(target.x, _focus.min.x - side, _focus.max.x + side),
                Mathf.Clamp(target.y, _focus.min.y - range, _focus.max.y + range),
                target.z);
        }

        // 흙 전체가 위·아래 HUD 띠 사이에 보이는 카메라 자리 가운데 대상에 가장 가까운 곳. 흙이 그 띠보다 크면 윗변을 맞춘다 (위가 HUD 밑으로 숨지 않게).
        // 그다음 대상이 보이는 띠 안에 남도록 다시 자른다 (대상이 언제나 먼저다). 좌우로는 화면 끝에서 CameraSideKeep (너비의 비율) 안쪽에 남긴다:
        // 흙이 화면만큼 넓어도 고양이가 엄지 밑 화면 끝으로 밀리지 않는다 (M11 R1).
        private Vector3 LeanTowardFocus(Vector3 target, float halfWidth, float halfHeight)
        {
            float topPad = halfHeight * 2f * _settings.CameraTopInset;
            float bottomPad = halfHeight * 2f * _settings.CameraBottomInset;

            // 보이는 띠: 위 = y + halfHeight - topPad, 아래 = y - halfHeight + bottomPad.
            float lowest = _focus.max.y - halfHeight + topPad;
            float highest = _focus.min.y + halfHeight - bottomPad;
            float y = lowest <= highest ? Mathf.Clamp(target.y, lowest, highest) : lowest;

            float left = _focus.max.x - halfWidth;
            float right = _focus.min.x + halfWidth;
            float x = left <= right ? Mathf.Clamp(target.x, left, right) : target.x;

            float targetLowest = target.y - halfHeight + topPad + TargetMargin;
            float targetHighest = target.y + halfHeight - bottomPad - TargetMargin;
            if (targetLowest <= targetHighest)
            {
                y = Mathf.Clamp(y, targetLowest, targetHighest);
            }

            float sideMargin = Mathf.Max(TargetMargin, halfWidth * 2f * _settings.CameraSideKeep);
            float targetLeft = target.x - halfWidth + sideMargin;
            float targetRight = target.x + halfWidth - sideMargin;
            if (targetLeft <= targetRight)
            {
                x = Mathf.Clamp(x, targetLeft, targetRight);
            }

            return new Vector3(x, y, target.z);
        }

        // 지역이 화면보다 작으면 가운데에 고정한다.
        private static float ClampAxis(float value, float min, float max, float halfExtent)
        {
            if (max - min <= halfExtent * 2f)
            {
                return (min + max) * 0.5f;
            }

            return Mathf.Clamp(value, min + halfExtent, max - halfExtent);
        }
    }
}
