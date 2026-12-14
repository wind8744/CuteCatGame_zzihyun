using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 대상을 부드럽게 따라가되 지역 밖이 보이지 않도록 범위를 제한한다.
    /// 지역에 흙(밭)이 있고 대상이 그 가까이(GameSettings.FarmCameraRange)에 있으면 흙 전체가 HUD 띠 사이에 보이는 쪽으로 치우친다. 그 바깥(FarmCameraBlend)에서는 치우침이 거리에 따라 줄어든다. 대상은 언제나 보인다.
    /// 대상이 오른쪽 아래 조작 뭉치(HudCornerChanged) 밑으로 들어가면 지역의 아래 가장자리를 넘어서라도 카메라를 내려 대상을 뭉치 위에 둔다 (M10d S6a).
    /// 뭉치의 자리는 HUD 가 버스로 알린다 (화면비·Safe Area 마다 다르다, 좌우 반전이면 왼쪽 아래다). 멈춘 카메라가 고양이를 버튼 밑에 숨기지 않게 한다.
    /// 동작 버튼의 대상 꺾쇠(ActionTargetMark)가 화면 위 HUD 띠(ControlSettings.CameraTopBand)에 들어가면 지역 위 가장자리를 넘어서라도 카메라를 올린다 (M10d R2: 집 북쪽 시설 줄).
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
                position = Vector3.Lerp(position, LeanTowardFocus(position, halfWidth, halfHeight), lean);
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

        // 꺾쇠의 윗변이 위 HUD 띠 아래에 오는 가장 낮은 카메라 높이. 올리기만 한다 (꺾쇠는 고양이 곁이라 고양이는 화면 안에 남는다).
        private float KeepMarkBelowTopBand(float cameraY, float halfHeight)
        {
            float lowest = _mark.Outline.yMax - halfHeight + _controls.CameraTopBand * halfHeight * 2f;
            return Mathf.Max(cameraY, lowest);
        }

        // 대상이 뭉치의 안쪽 변(여백만큼 바깥)보다 구석 쪽이고 윗변(여백만큼 위)보다 아래면, 카메라를 내려 대상을 그 윗변 위에 둔다. 내리기만 한다.
        // 뭉치는 오른쪽 아래, 좌우 반전이면 왼쪽 아래다 (사각형의 가운데가 어느 쪽인지로 안다).
        private float KeepTargetAboveCorner(Vector3 camera, Vector3 target, float halfWidth, float halfHeight)
        {
            float margin = _controls != null ? _controls.CameraHudMargin : 0f;
            float left = camera.x - halfWidth;
            float bottom = camera.y - halfHeight;
            bool isLeftCorner = _hudCorner.center.x < 0.5f;
            if (isLeftCorner)
            {
                float cornerRight = left + _hudCorner.xMax * halfWidth * 2f + margin;
                if (target.x > cornerRight)
                {
                    return camera.y;
                }
            }
            else if (target.x < left + _hudCorner.xMin * halfWidth * 2f - margin)
            {
                return camera.y;
            }

            // 대상의 높이가 (아래변 + 뭉치 윗변 + 여백) 이상이 되는 가장 높은 아래변.
            float highestBottom = target.y - margin - _hudCorner.yMax * halfHeight * 2f;
            return bottom <= highestBottom ? camera.y : highestBottom + halfHeight;
        }

        private void OnHudCornerChanged(HudCornerChanged changed)
        {
            _hudCorner = changed.Viewport;
            _hasHudCorner = true;
        }

        // 치우침의 세기: 흙의 사각형에서 FarmCameraRange 안이면 1, 그 바깥 FarmCameraBlend 에 걸쳐 0 으로 준다 (가로·세로 중 먼 쪽의 거리).
        // 세기가 거리에 이어져 있어 경계를 오가도 원하는 자리가 튀지 않는다 (M10d S7. 전에는 켜고 꺼서 SmoothDamp 가 0.15초 미끄러졌다).
        private float FocusWeight(Vector3 target)
        {
            float range = _settings.FarmCameraRange;
            if (range <= 0f)
            {
                return 0f;
            }

            float dx = Mathf.Max(0f, Mathf.Max(_focus.min.x - target.x, target.x - _focus.max.x));
            float dy = Mathf.Max(0f, Mathf.Max(_focus.min.y - target.y, target.y - _focus.max.y));
            float beyond = Mathf.Max(dx, dy) - range;
            if (beyond <= 0f)
            {
                return 1f;
            }

            float blend = _settings.FarmCameraBlend;
            return blend > 0f ? Mathf.Clamp01(1f - beyond / blend) : 0f;
        }

        // 흙 전체가 위·아래 HUD 띠 사이에 보이는 카메라 자리 가운데 대상에 가장 가까운 곳. 흙이 그 띠보다 크면 윗변을 맞춘다 (위가 HUD 밑으로 숨지 않게).
        // 그다음 대상이 보이는 띠 안에 남도록 다시 자른다 (대상이 언제나 먼저다).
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

            float targetLeft = target.x - halfWidth + TargetMargin;
            float targetRight = target.x + halfWidth - TargetMargin;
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
