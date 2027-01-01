using System;
using UnityEngine;
using CatGames.CatPool.Data;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 띠를 당기는 손가락의 셈 (허브 §5): 당긴 길이가 세기고, 떼기 직전에 밀린 만큼은 버리고, 거의 안 당겼거나 띠에서 벗어나 있으면 치지 않는다.
    /// 어느 놀이의 손이든 이것을 쓴다. 자리는 화면 픽셀이고, 할당하지 않는다.
    /// </summary>
    public sealed class BandPull
    {
        private readonly PoolFeelAsset _feel;
        private readonly TableLayout _layout;
        private readonly SlipGuard _slip = new SlipGuard();
        private float _start;
        private bool _isAstray;

        public BandPull(PoolFeelAsset feel, TableLayout layout)
        {
            _feel = feel;
            _layout = layout;
        }

        /// <summary>당긴 세기 0–1.</summary>
        public double Power { get; private set; }

        /// <summary>지금 떼면 쳐지나. 벗어난 손가락이 돌아오면 다시 살아난다.</summary>
        public bool WouldShoot => Power >= _feel.CancelShare && !_isAstray;

        public void Begin(Vector2 point, double time)
        {
            Drop();
            _start = point.x;
            _slip.Clear();
            _slip.Keep(0.0, time);
        }

        public void Pull(Vector2 point, double time)
        {
            float pulled = (point.x - _start) * _layout.PullSign / _layout.PixelsPerPoint;
            Power = Mathf.Clamp01(pulled / _layout.FullPull);
            _slip.Keep(Power, time);
            _isAstray = point.y > _layout.StrayTop(_feel.StrayDistance) || point.y < _layout.StrayBottom(_feel.StrayDistance);
        }

        /// <summary>손가락을 뗐다. 쳐지면 그 세기를 준다. 어느 쪽이든 띠는 풀린다.</summary>
        public bool TryLetGo(double time, out double power)
        {
            double pulled = _slip.ValueAt(time - _feel.SlipSeconds);
            if (Math.Abs(pulled - Power) * _layout.FullPull <= _feel.SlipDistance) Power = pulled;
            power = Power;
            bool isShot = WouldShoot;
            Drop();
            return isShot;
        }

        /// <summary>당기던 것을 없던 일로 한다.</summary>
        public void Drop()
        {
            Power = 0.0;
            _isAstray = false;
        }
    }
}
