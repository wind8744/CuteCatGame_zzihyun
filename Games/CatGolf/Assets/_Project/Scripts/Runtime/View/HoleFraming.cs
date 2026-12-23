using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 홀 전체가 늘 보이게 카메라를 맞춘다 (허브 §11). 위아래에는 단추의 띠를 남긴다. 화면비가 바뀔 때와 다가갈 때(Push)만 움직인다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class HoleFraming : MonoBehaviour
    {
        // 가장 큰 홀의 테두리와 위아래 띠 (u). 홀마다 같은 크기로 보여야 거리를 눈으로 익힌다.
        private const float BoardWidth = 9f;
        private const float BoardHeight = 15f;
        private const float BandHeight = 1.3f;

        private Camera _camera;
        private float _aspect;
        private Vector2 _center;
        private float _zoom = 1f;
        private Vector2 _focus;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (!Mathf.Approximately(_camera.aspect, _aspect)) Apply();
        }

        /// <summary>홀의 방을 화면의 가운데에 둔다.</summary>
        public void LookAt(HoleData hole)
        {
            _center = BoundsOf(hole).center;
            _zoom = 1f;
            Apply();
        }

        /// <summary>focus 를 화면의 같은 자리에 둔 채 zoom 배로 다가간다. 1 이면 제자리다.</summary>
        public void Push(float zoom, Vector2 focus)
        {
            if (zoom == _zoom && (zoom == 1f || focus == _focus)) return;
            _zoom = zoom;
            _focus = focus;
            Apply();
        }

        /// <summary>가장 큰 홀의 위나 아래에 남는 띠가 화면 높이에서 차지하는 몫. aspect 는 폭 나누기 높이다.</summary>
        public static float BandShareOf(float aspect)
        {
            return (1f - BoardHeight / ViewHeightOf(aspect)) * 0.5f;
        }

        /// <summary>벽이 둘러싼 네모 (u).</summary>
        public static Rect BoundsOf(HoleData hole)
        {
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            foreach (WallSegment wall in hole.Walls)
            {
                var from = new Vector2((float)wall.X1, (float)wall.Y1);
                var to = new Vector2((float)wall.X2, (float)wall.Y2);
                min = Vector2.Min(min, Vector2.Min(from, to));
                max = Vector2.Max(max, Vector2.Max(from, to));
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void Apply()
        {
            _aspect = _camera.aspect;
            _camera.orthographicSize = ViewHeightOf(_aspect) * 0.5f / _zoom;
            Vector2 center = _focus + (_center - _focus) / _zoom;
            if (_zoom == 1f) center = _center;
            transform.position = new Vector3(center.x, center.y, transform.position.z);
        }

        private static float ViewHeightOf(float aspect)
        {
            return Mathf.Max(BoardWidth / aspect, BoardHeight + 2f * BandHeight);
        }
    }
}
