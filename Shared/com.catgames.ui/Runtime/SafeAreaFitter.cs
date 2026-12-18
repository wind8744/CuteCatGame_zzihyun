using System;
using UnityEngine;

namespace CatGames.UI
{
    /// <summary>
    /// 루트 캔버스에 붙어 정해진 UI 요소들을 Safe Area(노치, 홈 막대를 뺀 곳) 안으로 옮긴다.
    /// 요소를 Safe Area 크기의 부모 아래로 옮긴 것과 같은 자리가 되게 앵커마다 앞뒤 여백을 더한다: 왼쪽에 붙은 것은 왼쪽 여백만큼,
    /// 가운데에 붙은 것은 두 여백의 차의 반만큼 옮긴다. 화면 전체를 덮는 것(막는 판, 페이더)과 화면 끝까지 받아야 하는 누르는 판(조이스틱 구역)은 목록에 넣지 않는다 (빈 틈으로 탭이 새지 않게, 가장자리에서도 잡히게).
    /// 목록은 게임의 빌더가 직렬화 필드 _targets 로 넣거나, 코드로 만드는 UI 는 SetTargets 로 넣는다.
    /// 화면의 크기가 바뀔 때만 다시 맞춘다. 프레임마다 돌지 않는다.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform[] _targets;

        private Canvas _canvas;
        private Vector2[] _baseOffsetMin;
        private Vector2[] _baseOffsetMax;
        private bool _isReady;

        /// <summary>마지막으로 맞춘 Safe Area (화면 픽셀).</summary>
        public Rect AppliedSafeArea { get; private set; }

        /// <summary>마지막으로 맞춘 Safe Area 의 네 변 여백 (캔버스 단위): x 왼쪽, y 아래, z 오른쪽, w 위. 목록 밖의 요소(조이스틱의 그림 등)가 스스로 죌 때 쓴다.</summary>
        public Vector4 AppliedInsets { get; private set; }

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            CaptureBaseOffsets();
            _isReady = true;
        }

        private void Start()
        {
            Apply(Screen.safeArea);
        }

        private void OnRectTransformDimensionsChange()
        {
            // 화면 크기나 캔버스 배율이 바뀌었다 (회전, 창 크기). Awake 전에도 불리므로 준비된 뒤에만 맞춘다.
            if (!_isReady)
            {
                return;
            }

            Apply(Screen.safeArea);
        }

        /// <summary>
        /// 요소들의 자리를 바꾼다 (좌우 반전처럼 배치를 고칠 때): 여백 0 의 자리로 되돌린 뒤 change 가 고치고, 그 자리를 새 여백 0 의 자리로 삼아 마지막 Safe Area 로 다시 맞춘다.
        /// 아직 맞춘 적이 없으면(Start 전) 다시 맞추기는 Start 가 한다.
        /// </summary>
        public void Rebase(Action change)
        {
            for (int i = 0; i < _targets.Length; i++)
            {
                _targets[i].offsetMin = _baseOffsetMin[i];
                _targets[i].offsetMax = _baseOffsetMax[i];
            }

            change();
            for (int i = 0; i < _targets.Length; i++)
            {
                _baseOffsetMin[i] = _targets[i].offsetMin;
                _baseOffsetMax[i] = _targets[i].offsetMax;
            }

            if (AppliedSafeArea.width > 0f && AppliedSafeArea.height > 0f)
            {
                Apply(AppliedSafeArea);
            }
        }

        /// <summary>
        /// 따를 요소를 바꾼다 (코드로 만드는 UI). 지금 자리를 여백 0 의 자리로 삼고, 이미 맞춘 적이 있으면 마지막 Safe Area 로 곧바로 다시 맞춘다.
        /// 앞 목록에도 있던 요소는 앞서 기록한 여백 0 의 자리를 이어 쓴다 (겹치는 목록으로 다시 불러도 여백이 쌓이지 않는다. 자리를 고치려면 Rebase).
        /// 새 목록에서 빠진 요소는 맞춘 자리에 그대로 남는다. 배열은 복사해 둔다. targets 가 null 이면 ArgumentNullException.
        /// </summary>
        public void SetTargets(RectTransform[] targets)
        {
            if (targets == null)
            {
                throw new ArgumentNullException(nameof(targets));
            }

            RectTransform[] previous = _targets;
            Vector2[] previousMin = _baseOffsetMin;
            Vector2[] previousMax = _baseOffsetMax;
            _targets = (RectTransform[])targets.Clone();
            CaptureBaseOffsets();

            // Awake 전이면 기록한 자리가 없다 (아직 맞춘 적이 없으니 지금 자리가 여백 0 의 자리다).
            if (previousMin != null)
            {
                for (int i = 0; i < _targets.Length; i++)
                {
                    int known = Array.IndexOf(previous, _targets[i]);
                    if (known >= 0)
                    {
                        _baseOffsetMin[i] = previousMin[known];
                        _baseOffsetMax[i] = previousMax[known];
                    }
                }
            }

            if (AppliedSafeArea.width > 0f && AppliedSafeArea.height > 0f)
            {
                Apply(AppliedSafeArea);
            }
        }

        /// <summary>
        /// 화면 픽셀의 safeArea 로 요소들을 옮긴다. 기기는 Screen.safeArea 를 쓰고, 테스트는 노치 기기의 값을 넣어 본다.
        /// </summary>
        public void Apply(Rect safeArea)
        {
            AppliedSafeArea = safeArea;
            float scale = _canvas.scaleFactor;
            if (scale <= 0f)
            {
                return;
            }

            // 네 변의 여백 (캔버스 단위).
            float left = safeArea.xMin / scale;
            float right = (Screen.width - safeArea.xMax) / scale;
            float bottom = safeArea.yMin / scale;
            float top = (Screen.height - safeArea.yMax) / scale;
            AppliedInsets = new Vector4(left, bottom, right, top);

            for (int i = 0; i < _targets.Length; i++)
            {
                RectTransform target = _targets[i];
                target.offsetMin = _baseOffsetMin[i] + Shift(target.anchorMin, left, right, bottom, top);
                target.offsetMax = _baseOffsetMax[i] + Shift(target.anchorMax, left, right, bottom, top);
            }
        }

        // 씬에 저장된(또는 막 받은) 자리가 여백 0 의 자리다. 다시 맞출 때마다 여기서 시작해 여백이 쌓이지 않는다.
        private void CaptureBaseOffsets()
        {
            if (_targets == null)
            {
                _targets = Array.Empty<RectTransform>();
            }

            _baseOffsetMin = new Vector2[_targets.Length];
            _baseOffsetMax = new Vector2[_targets.Length];
            for (int i = 0; i < _targets.Length; i++)
            {
                _baseOffsetMin[i] = _targets[i].offsetMin;
                _baseOffsetMax[i] = _targets[i].offsetMax;
            }
        }

        // 캔버스의 anchor 지점이 Safe Area 의 같은 지점으로 옮겨 갈 때의 거리. anchor 0 은 left 만큼, 1 은 -right 만큼이다.
        private static Vector2 Shift(Vector2 anchor, float left, float right, float bottom, float top)
        {
            return new Vector2(
                left * (1f - anchor.x) - right * anchor.x,
                bottom * (1f - anchor.y) - top * anchor.y);
        }
    }
}
