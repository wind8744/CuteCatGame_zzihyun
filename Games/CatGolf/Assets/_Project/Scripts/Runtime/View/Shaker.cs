using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>눌렸다 늘어나며 잦아드는 그림 하나.</summary>
    internal sealed class Shaker
    {
        private const float Duration = 0.35f;
        private const float Turns = 2.5f;

        private readonly Transform _target;
        private readonly float _scale;
        private readonly float _stretch;
        private float _left;

        public Shaker(Transform target, float stretch)
        {
            _target = target;
            _scale = target.localScale.x;
            _stretch = stretch;
        }

        public void Start()
        {
            _left = Duration;
        }

        public void Stop()
        {
            _left = 0f;
            _target.localScale = new Vector3(_scale, _scale, 1f);
        }

        public void Draw(float seconds)
        {
            if (_left <= 0f) return;
            _left = Mathf.Max(0f, _left - seconds);
            float part = _left / Duration;
            float swing = _stretch * part * Mathf.Sin((1f - part) * Turns * 2f * Mathf.PI);
            _target.localScale = new Vector3(_scale * (1f + swing), _scale * (1f - swing), 1f);
        }
    }
}
