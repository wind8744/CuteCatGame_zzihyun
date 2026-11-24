using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>대상을 부드럽게 따라가되 지역 밖이 보이지 않도록 범위를 제한한다.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField, Min(0f)] private float _smoothTime = 0.15f;

        private Camera _camera;
        private Vector3 _velocity;
        private Bounds _bounds;
        private bool _hasBounds;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            Vector3 desired = GetDesiredPosition();
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, _smoothTime);
        }

        public void SetBounds(Bounds bounds)
        {
            _bounds = bounds;
            _hasBounds = true;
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

            if (!_hasBounds)
            {
                return position;
            }

            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            position.x = ClampAxis(position.x, _bounds.min.x, _bounds.max.x, halfWidth);
            position.y = ClampAxis(position.y, _bounds.min.y, _bounds.max.y, halfHeight);
            return position;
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
