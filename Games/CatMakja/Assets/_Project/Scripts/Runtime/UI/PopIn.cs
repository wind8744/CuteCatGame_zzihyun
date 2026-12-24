using UnityEngine;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>켜질 때 작은 크기에서 살짝 지나쳤다가 제 크기로 붙는다. 배속을 따르지 않는다 (멈춘 동안에도 창이 뜬다).</summary>
    public sealed class PopIn : MonoBehaviour
    {
        [SerializeField] private float _seconds = 0.22f;
        [SerializeField] private float _delay;
        [SerializeField] private float _from = 0.7f;
        [SerializeField] private float _overshoot = 1.9f;

        private float _age;

        private void OnEnable()
        {
            Restart();
        }

        private void Update()
        {
            if (_age >= _delay + _seconds) return;
            _age += ScreenClock.Delta;
            Draw();
        }

        /// <summary>처음부터 다시 튄다.</summary>
        public void Restart()
        {
            _age = 0f;
            Draw();
        }

        // 뒤로 지나쳤다 돌아오는 곡선 (ease-out back)
        private void Draw()
        {
            float k = Mathf.Clamp01((_age - _delay) / _seconds) - 1f;
            float eased = 1f + (_overshoot + 1f) * k * k * k + _overshoot * k * k;
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(_from, 1f, eased);
        }
    }
}
