using UnityEngine;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 대상을 부드럽게 따라가되 지역 밖이 보이지 않도록 범위를 제한한다.
    /// 지역에 흙(밭)이 있고 대상이 그 가까이(GameSettings.FarmCameraRange)에 있으면 흙 전체가 HUD 띠 사이에 보이는 쪽으로 치우친다. 대상은 언제나 보인다.
    /// 밭 끌기처럼 손가락이 화면의 칸을 짚는 동안은 Hold 로 멈추고, 풀면 다시 따라간다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        // 치우쳐도 대상(고양이)의 중심이 보이는 띠 안에서 이만큼(월드 단위, 반 칸) 안쪽에 남는다. 몸이 가장자리에 잘리지 않는다.
        private const float TargetMargin = 0.5f;

        [SerializeField] private Transform _target;
        [SerializeField, Min(0f)] private float _smoothTime = 0.15f;
        [SerializeField] private GameSettings _settings;

        private Camera _camera;
        private Vector3 _velocity;
        private Bounds _bounds;
        private bool _hasBounds;
        private Bounds _focus;
        private bool _hasFocus;

        /// <summary>true 인 동안 카메라가 움직이지 않는다 (밭 끌기). 지역을 바꾼 직후의 SnapToTarget 은 그대로 옮긴다.</summary>
        public bool IsHeld { get; private set; }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (IsHeld)
            {
                return;
            }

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

        /// <summary>카메라를 멈추거나(true) 다시 따라가게 한다(false). 멈춘 동안의 속도는 버린다 (풀 때 튀지 않는다).</summary>
        public void Hold(bool isHeld)
        {
            IsHeld = isHeld;
            _velocity = Vector3.zero;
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
            if (_hasFocus && _settings != null && IsNearFocus(position))
            {
                position = LeanTowardFocus(position, halfWidth, halfHeight);
            }

            if (!_hasBounds)
            {
                return position;
            }

            position.x = ClampAxis(position.x, _bounds.min.x, _bounds.max.x, halfWidth);
            position.y = ClampAxis(position.y, _bounds.min.y, _bounds.max.y, halfHeight);
            return position;
        }

        // 대상이 흙의 사각형에서 FarmCameraRange 안이면 true (사각형 안이면 거리 0).
        private bool IsNearFocus(Vector3 target)
        {
            float dx = Mathf.Max(0f, Mathf.Max(_focus.min.x - target.x, target.x - _focus.max.x));
            float dy = Mathf.Max(0f, Mathf.Max(_focus.min.y - target.y, target.y - _focus.max.y));
            float range = _settings.FarmCameraRange;
            return range > 0f && dx <= range && dy <= range;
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
