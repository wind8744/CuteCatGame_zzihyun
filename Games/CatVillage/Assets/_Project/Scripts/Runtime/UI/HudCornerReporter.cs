using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.UI;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 오른쪽 아래 조작 뭉치(동작 버튼, 든 것 칸, 지도 버튼)가 차지한 화면의 사각형을 뷰포트 비율로 알린다 (HudCornerChanged, M10d S6a).
    /// 카메라가 이것을 보고 지역 구석에 선 고양이를 뭉치 위로 올린다. 화면 크기·캔버스 배율·Safe Area 가 바뀌면 사각형이 바뀌므로
    /// 프레임마다 모서리 셋을 다시 재고 달라졌을 때만 버스에 싣는다. 잴 때 할당하지 않는다.
    /// 같은 캔버스의 SafeAreaFitter 가 맞춘 Safe Area 도 같은 비율로 함께 알린다 (M10g): 카메라는 Screen.safeArea 를 직접 읽지 않는다 (시험이 넣은 노치가 닿지 않는다).
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(SafeAreaFitter))]
    public sealed class HudCornerReporter : MonoBehaviour
    {
        // 사각형이 이보다 덜 바뀌면 같은 것으로 본다 (뷰포트 비율).
        private const float ChangeEpsilon = 0.0001f;
        private const int CornerCount = 4;

        [Tooltip("The pieces of the bottom-right cluster. Their union is reported.")]
        [SerializeField] private RectTransform[] _pieces = new RectTransform[0];

        private Canvas _canvas;
        private SafeAreaFitter _fitter;
        private EventBus _bus;
        private Vector3[] _corners;
        private Rect _reported;
        private Rect _reportedSafeArea;
        private bool _hasReported;

        /// <summary>마지막으로 알린 사각형 (뷰포트 비율).</summary>
        public Rect Reported => _reported;

        /// <summary>마지막으로 알린 Safe Area (뷰포트 비율).</summary>
        public Rect ReportedSafeArea => _reportedSafeArea;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _fitter = GetComponent<SafeAreaFitter>();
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
            Rect safeArea = MeasureSafeArea();
            if (_hasReported && Approximately(now, _reported) && Approximately(safeArea, _reportedSafeArea))
            {
                return;
            }

            _reported = now;
            _reportedSafeArea = safeArea;
            _hasReported = true;
            _bus.Publish(new HudCornerChanged(now, safeArea));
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

        // SafeAreaFitter 가 마지막으로 맞춘 네 변의 여백 (캔버스 단위) 을 캔버스의 크기로 나눈다. 아직 맞춘 적이 없으면 여백이 0 이라 화면 전체다.
        private Rect MeasureSafeArea()
        {
            Rect area = ((RectTransform)_canvas.rootCanvas.transform).rect;
            Vector4 insets = _fitter.AppliedInsets;
            if (area.width <= 0f || area.height <= 0f)
            {
                return new Rect(0f, 0f, 1f, 1f);
            }

            return Rect.MinMaxRect(
                insets.x / area.width, insets.y / area.height, 1f - insets.z / area.width, 1f - insets.w / area.height);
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
