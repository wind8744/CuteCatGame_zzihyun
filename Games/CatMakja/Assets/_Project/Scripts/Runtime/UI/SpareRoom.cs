using UnityEngine;
using CatGames.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 카드의 위나 아래 가장자리 밖에 놓는 장식. 키가 큰 화면에서만 생기는 빈 자리를 채운다:
    /// 세이프에어리어 안에 다 들어갈 때만 보이고, 모자라면 통째로 숨는다 (반쯤 잘린 그림을 두지 않는다).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class SpareRoom : MonoBehaviour
    {
        [SerializeField] private SafeAreaFitter _fitter;
        [SerializeField] private RectTransform _canvas;
        [SerializeField] private RectTransform _card;

        // 카드의 가장자리에서 장식의 끝까지 (캔버스 단위). 카드가 튀어 오르는 동안의 크기는 세지 않는다.
        [SerializeField] private float _reach = 200f;
        [SerializeField] private bool _isBelow;

        private CanvasGroup _group;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            Refresh();
        }

        // 화면 크기와 여백은 드물게 바뀌지만 알려 주는 곳이 없다. 셈이 가벼워 프레임마다 본다 (할당 없음).
        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>지금의 화면과 여백으로 보일지를 다시 정한다.</summary>
        public void Refresh()
        {
            float middle = _canvas.InverseTransformPoint(_card.position).y;
            Rect screen = _canvas.rect;
            Vector4 insets = _fitter.AppliedInsets;
            bool fits = _isBelow
                ? middle + _card.rect.yMin - _reach >= screen.yMin + insets.y
                : middle + _card.rect.yMax + _reach <= screen.yMax - insets.w;
            _group.alpha = fits ? 1f : 0f;
        }
    }
}
