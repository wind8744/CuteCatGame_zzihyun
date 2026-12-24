using UnityEngine;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>켜질 때 옆이나 아래에서 미끄러져 들어와 제자리에 붙는다. 배속을 따르지 않는다.</summary>
    public sealed class SlideIn : MonoBehaviour
    {
        [SerializeField] private Vector2 _from;
        [SerializeField] private float _seconds = 0.28f;
        [SerializeField] private float _delay;

        private Vector2 _rest;
        private bool _hasRest;
        private float _age;

        private void OnEnable()
        {
            if (!_hasRest)
            {
                _hasRest = true;
                _rest = ((RectTransform)transform).anchoredPosition;
            }

            _age = 0f;
            Draw();
        }

        private void Update()
        {
            if (_age >= _delay + _seconds) return;
            _age += ScreenClock.Delta;
            Draw();
        }

        private void Draw()
        {
            float left = 1f - Mathf.Clamp01((_age - _delay) / _seconds);
            ((RectTransform)transform).anchoredPosition = _rest + _from * (left * left * left);
        }
    }
}
