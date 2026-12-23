using System;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Play
{
    /// <summary>
    /// 덮칠 때의 느린 시간 (허브 §6.3 의 3, 7). 화면의 시간이 틱으로 바뀌는 빠르기만 정한다: 틱의 수와 결과는 그대로다.
    /// 남은 시간은 모두 실제 시간(초)이고 한 타마다 새로 준다.
    /// </summary>
    public sealed class SlowTime
    {
        private readonly FeelSettingsAsset _feel;
        private float _holdLeft;
        private float _autoLeft;
        private bool _canAuto;

        public SlowTime(FeelSettingsAsset feel)
        {
            _feel = feel;
        }

        /// <summary>저절로 느려지기를 켰는가 (설정).</summary>
        public bool IsAutoOn { get; set; } = true;

        /// <summary>톡을 쳤다.</summary>
        public void Begin(double range)
        {
            _holdLeft = _feel.HoldTime;
            _autoLeft = 0f;
            _canAuto = IsAutoOn && range >= _feel.AutoLeastRange;
        }

        /// <summary>한 틱이 지났다. 이 타에서 처음 닿게 되는 순간이면 저절로 느려진다.</summary>
        public void Observe(Stroke stroke)
        {
            if (!_canAuto || !stroke.CanPounce) return;
            _canAuto = false;

            // 그대로 들어갈 공은 건드릴 까닭이 없으니 부추기지 않는다
            if (stroke.Outcome != BallEnd.Holed) _autoLeft = _feel.AutoTime;
        }

        /// <summary>지금 시간이 흐르는 배율. left 는 이 배율이 저절로 끝날 때까지의 실제 시간이다.</summary>
        public float GetScale(Stroke stroke, out float left)
        {
            if (IsHoldSlow(stroke))
            {
                left = _holdLeft;
                return _feel.HoldScale;
            }

            if (IsAutoSlow(stroke))
            {
                left = _autoLeft;
                return _feel.AutoScale;
            }

            left = float.MaxValue;
            return 1f;
        }

        /// <summary>실제 시간이 흘렀다.</summary>
        public void Pass(Stroke stroke, float seconds)
        {
            if (IsHoldSlow(stroke)) _holdLeft = Math.Max(0f, _holdLeft - seconds);
            else if (IsAutoSlow(stroke)) _autoLeft = Math.Max(0f, _autoLeft - seconds);
        }

        private bool IsHoldSlow(Stroke stroke)
        {
            return stroke.IsAimingPounce && _holdLeft > 0f;
        }

        private bool IsAutoSlow(Stroke stroke)
        {
            return !stroke.IsPounceHeld && stroke.CanPounce && _autoLeft > 0f;
        }
    }
}
