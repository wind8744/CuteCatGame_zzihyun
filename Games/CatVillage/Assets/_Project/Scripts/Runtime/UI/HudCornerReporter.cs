using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 오른쪽 아래 조작 뭉치(동작 버튼, 든 것 칸, 지도 버튼)가 차지한 화면의 사각형을 뷰포트 비율로 알린다 (HudCornerChanged, M10d S6a).
    /// 카메라가 이것을 보고 지역 구석에 선 고양이를 뭉치 위로 올린다. 화면 크기·캔버스 배율·Safe Area 가 바뀌면 사각형이 바뀌므로
    /// 프레임마다 모서리 셋을 다시 재고 달라졌을 때만 버스에 싣는다. 잴 때 할당하지 않는다.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class HudCornerReporter : MonoBehaviour
    {
        // 사각형이 이보다 덜 바뀌면 같은 것으로 본다 (뷰포트 비율).
        private const float ChangeEpsilon = 0.0001f;
        private const int CornerCount = 4;

        [Tooltip("The pieces of the bottom-right cluster. Their union is reported.")]
        [SerializeField] private RectTransform[] _pieces = new RectTransform[0];

        private Canvas _canvas;
        private EventBus _bus;
        private Vector3[] _corners;
        private Rect _reported;
        private bool _hasReported;

        /// <summary>마지막으로 알린 사각형 (뷰포트 비율).</summary>
        public Rect Reported => _reported;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _bus = Services.Get<EventBus>();
            _corners = new Vector3[CornerCount];
        }

        private void OnDisable()
        {
            _hasReported = false;
        }

        private void LateUpdate()
        {
            Rect now = Measure();
            if (_hasReported && Approximately(now, _reported))
            {
                return;
            }

            _reported = now;
            _hasReported = true;
            _bus.Publish(new HudCornerChanged(now));
        }

        /// <summary>지금 사각형을 재어 바로 알린다 (화면을 바꾼 테스트가 프레임을 기다리지 않게).</summary>
        public void ReportNow()
        {
            _hasReported = false;
            LateUpdate();
        }

        private Rect Measure()
        {
            float xMin = 1f;
            float yMin = 1f;
            float xMax = 0f;
            float yMax = 0f;
            var root = (RectTransform)_canvas.rootCanvas.transform;
            Rect area = root.rect;
            for (int i = 0; i < _pieces.Length; i++)
            {
                _pieces[i].GetWorldCorners(_corners);
                for (int c = 0; c < CornerCount; c++)
                {
                    Vector2 point = ToViewport(root, area, _corners[c]);
                    xMin = Mathf.Min(xMin, point.x);
                    yMin = Mathf.Min(yMin, point.y);
                    xMax = Mathf.Max(xMax, point.x);
                    yMax = Mathf.Max(yMax, point.y);
                }
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        // 루트 캔버스는 화면 전체를 덮으므로 그 안의 비율이 곧 뷰포트다. 캔버스의 월드 자리(카메라 캔버스면 카메라를 따라 움직인다)와 무관하다.
        private static Vector2 ToViewport(RectTransform root, Rect area, Vector3 world)
        {
            Vector3 local = root.InverseTransformPoint(world);
            return new Vector2((local.x - area.xMin) / area.width, (local.y - area.yMin) / area.height);
        }

        private static bool Approximately(Rect a, Rect b)
        {
            return Mathf.Abs(a.xMin - b.xMin) < ChangeEpsilon && Mathf.Abs(a.yMin - b.yMin) < ChangeEpsilon
                && Mathf.Abs(a.xMax - b.xMax) < ChangeEpsilon && Mathf.Abs(a.yMax - b.yMax) < ChangeEpsilon;
        }
    }
}
