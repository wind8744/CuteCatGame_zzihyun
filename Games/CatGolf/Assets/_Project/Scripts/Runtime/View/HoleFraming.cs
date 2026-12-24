using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 홀 전체가 늘 보이게 카메라를 맞춘다 (허브 §11): 방의 테가 단추와 이름표를 뺀 자리(_room)의 가운데에 온다.
    /// 화면이나 안전 영역이 바뀔 때와 다가갈 때(Push)만 움직인다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class HoleFraming : MonoBehaviour
    {
        // 가장 큰 홀의 그림의 폭과 테의 높이 (u). 홀마다 같은 크기로 보여야 거리를 눈으로 익힌다.
        private const float BoardWidth = 9f;
        private const float BoardHeight = 15.25f;

        // 벽의 가운데 선에서 테의 바깥까지 (u). 가장 긴 방의 값이다 (hole_bake.py). 짧은 방은 위의 벽이 조금 더 높지만 자리가 남는다.
        private const float FrameTop = 0.85f;
        private const float FrameBottom = 0.4f;
        private const float FrameSide = 0.45f;
        private const float LeastChange = 0.0001f;

        [Tooltip("Stretched over the canvas. Its insets keep the room clear of the plates and the buttons.")]
        [SerializeField] private RectTransform _room;

        private Camera _camera;
        private float _aspect;
        private Vector2 _bands;
        private Rect _frame;
        private float _zoom = 1f;
        private Vector2 _focus;

        /// <summary>방의 옆이 잘리지 않고 다가갈 수 있는 가장 큰 배율.</summary>
        public float MostZoom => Mathf.Max(1f, ViewHeight * _aspect / _frame.width);

        private float ViewHeight => Mathf.Max(BoardWidth / _aspect, BoardHeight / (1f - _bands.x - _bands.y));

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (!Mathf.Approximately(_camera.aspect, _aspect) || (ReadBands() - _bands).sqrMagnitude > LeastChange * LeastChange) Apply();
        }

        /// <summary>홀의 방을 단추 사이의 가운데에 둔다.</summary>
        public void LookAt(HoleData hole)
        {
            _frame = FrameOf(hole);
            _zoom = 1f;
            Apply();
        }

        /// <summary>focus 를 화면의 같은 자리에 둔 채 zoom 배로 다가간다. 1 이면 제자리다. 옆이 잘릴 만큼은 다가가지 않는다.</summary>
        public void Push(float zoom, Vector2 focus)
        {
            if (zoom == _zoom && (zoom == 1f || focus == _focus)) return;
            _zoom = zoom;
            _focus = focus;
            Apply();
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

        /// <summary>방의 테까지 두른 네모 (u).</summary>
        public static Rect FrameOf(HoleData hole)
        {
            Rect walls = BoundsOf(hole);
            return Rect.MinMaxRect(walls.xMin - FrameSide, walls.yMin - FrameBottom, walls.xMax + FrameSide, walls.yMax + FrameTop);
        }

        private void Apply()
        {
            _aspect = _camera.aspect;
            _bands = ReadBands();
            float zoom = Mathf.Min(_zoom, MostZoom);
            float height = ViewHeight;
            var still = new Vector2(_frame.center.x, _frame.center.y + (_bands.y - _bands.x) * 0.5f * height);
            Vector2 center = zoom > 1f ? _focus + (still - _focus) / zoom : still;
            float halfWidth = height * _aspect * 0.5f / zoom;
            center.x = Mathf.Clamp(center.x, _frame.xMax - halfWidth, _frame.xMin + halfWidth);
            _camera.orthographicSize = height * 0.5f / zoom;
            transform.position = new Vector3(center.x, center.y, transform.position.z);
        }

        // 화면의 아래(x)와 위(y)에서 비워 둘 몫 (0–1)
        private Vector2 ReadBands()
        {
            float height = ((RectTransform)_room.parent).rect.height;
            return new Vector2(_room.offsetMin.y, -_room.offsetMax.y) / height;
        }
    }
}
