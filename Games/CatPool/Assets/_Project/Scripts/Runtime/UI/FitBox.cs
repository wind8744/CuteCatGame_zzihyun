using UnityEngine;

namespace CatGames.CatPool.UI
{
    /// <summary>정해진 크기로 짠 화면 하나를 부모 안에 다 들어오게 통째로 키우거나 줄인다. 이 화면의 캔버스는 pt 라서 (GameTable) 태블릿에서 저절로 커지지 않는다.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FitBox : MonoBehaviour
    {
        [SerializeField] private float _largest = 1.8f;

        private RectTransform _rect;
        private RectTransform _parent;
        private Vector2 _fitted;

        private void OnEnable()
        {
            _rect = (RectTransform)transform;
            _parent = (RectTransform)_rect.parent;
            Fit();
        }

        private void LateUpdate()
        {
            if (_parent.rect.size != _fitted) Fit();
        }

        private void Fit()
        {
            _fitted = _parent.rect.size;
            Vector2 size = _rect.sizeDelta;
            float scale = Mathf.Min(_largest, _fitted.x / size.x, _fitted.y / size.y);
            _rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
