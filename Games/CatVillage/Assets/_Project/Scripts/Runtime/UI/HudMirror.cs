using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core.Settings;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.UI;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 좌우 반전 (왼손 조작, M10d R2, 설계 2.10): 기기 설정(DeviceSettings.IsLeftHanded)이 켜져 있으면 조이스틱 구역과 오른쪽 아래 조작 뭉치(동작 버튼, 든 것 칸, 지도),
    /// 펼친 가방 판, 키 표시, 안내의 치우침을 좌우로 바꾼다. 요소마다 앵커·피벗·자리의 가로를 거울로 뒤집는다 (그 아래 자식은 함께 따라온다).
    /// Safe Area 를 따르는 요소는 SafeAreaFitter.Rebase 를 지나 바꾼다 (여백이 쌓이지 않는다). 설정 창이 바꾸면(HandednessChanged) 그 자리에서 다시 놓는다.
    /// 카메라는 조작 뭉치의 자리(HudCornerChanged)를 보고 구석의 고양이를 올리므로 따로 알리지 않는다.
    /// </summary>
    [RequireComponent(typeof(SafeAreaFitter))]
    public sealed class HudMirror : MonoBehaviour
    {
        [Tooltip("Elements mirrored left-right. Children follow their parent.")]
        [SerializeField] private RectTransform[] _targets = new RectTransform[0];

        private SafeAreaFitter _safeArea;
        private EventBus _bus;
        private bool _isMirrored;

        /// <summary>지금 좌우가 바뀌어 있으면 true (왼손 조작).</summary>
        public bool IsMirrored => _isMirrored;

        private void Awake()
        {
            _safeArea = GetComponent<SafeAreaFitter>();
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<HandednessChanged>(OnHandednessChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<HandednessChanged>(OnHandednessChanged);
        }

        private void Start()
        {
            if (Services.TryGet(out DeviceSettings settings))
            {
                SetMirrored(settings.IsLeftHanded);
            }
        }

        /// <summary>좌우를 바꾼 배치(왼손 조작)로 두거나 되돌린다. 이미 그 배치면 아무것도 하지 않는다. 시험이 양쪽 배치를 볼 때도 부른다.</summary>
        public void SetMirrored(bool isMirrored)
        {
            if (_isMirrored == isMirrored)
            {
                return;
            }

            _isMirrored = isMirrored;
            _safeArea.Rebase(FlipAll);
        }

        private void FlipAll()
        {
            for (int i = 0; i < _targets.Length; i++)
            {
                Flip(_targets[i]);
            }
        }

        // 부모 안에서 가로로 거울: 앵커 [a, b] 는 [1-b, 1-a], 피벗 p 는 1-p, 자리 x 는 -x. 크기는 그대로다.
        private static void Flip(RectTransform rect)
        {
            Vector2 anchorMin = rect.anchorMin;
            Vector2 anchorMax = rect.anchorMax;
            Vector2 pivot = rect.pivot;
            Vector2 position = rect.anchoredPosition;
            rect.anchorMin = new Vector2(1f - anchorMax.x, anchorMin.y);
            rect.anchorMax = new Vector2(1f - anchorMin.x, anchorMax.y);
            rect.pivot = new Vector2(1f - pivot.x, pivot.y);
            rect.anchoredPosition = new Vector2(-position.x, position.y);
        }

        private void OnHandednessChanged(HandednessChanged changed)
        {
            SetMirrored(changed.IsLeftHanded);
        }
    }
}
