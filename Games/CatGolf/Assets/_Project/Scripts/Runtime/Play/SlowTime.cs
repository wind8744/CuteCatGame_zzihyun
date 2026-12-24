using System;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Play
{
    /// <summary>
    /// 덮칠 때의 느린 시간 (허브 §6.3 의 3, 7). 화면의 시간이 틱으로 바뀌는 빠르기만 정한다: 틱의 수와 결과는 그대로다.
    /// 누르고 있는 동안에는 한도가 없다. 저절로 느려지기만 실제 시간(초)으로 끝나고 한 타마다 새로 준다:
    /// 처음 닿을 때 한 번, 이웃 고양이나 상자가 공을 딴 데로 보낸 뒤 다시 닿을 때 한 번 더.
    /// </summary>
    public sealed class SlowTime
    {
        private const BallTouch Neighbours = BallTouch.Mochi | BallTouch.Nabi | BallTouch.Kkami | BallTouch.Box;

        private readonly FeelSettingsAsset _feel;
        private float _autoLeft;
        private bool _canAuto;
        private bool _canAutoAgain;
        private bool _hasMetNeighbour;
        private bool _hasLostReach;
        private bool _hasPulled;

        public SlowTime(FeelSettingsAsset feel)
        {
            _feel = feel;
        }

        /// <summary>저절로 느려지기를 켰는가 (설정).</summary>
        public bool IsAutoOn { get; set; } = true;

        /// <summary>더 느리게 (설정): 당기는 동안만 더 느리다. 듣는 것은 화면의 시간뿐이라 결과는 같다.</summary>
        public bool IsSlowerOn { get; set; }

        /// <summary>톡을 쳤다.</summary>
        public void Begin(double range)
        {
            _autoLeft = 0f;
            _canAuto = IsAutoOn && range >= _feel.AutoLeastRange;
            _canAutoAgain = _canAuto;
            _hasMetNeighbour = false;
        }

        /// <summary>덮치기를 새로 눌렀다. 아직 당기지 않았다.</summary>
        public void Hold()
        {
            _hasPulled = false;
        }

        /// <summary>
        /// 쥔 손가락이 당겼다. 뗄 때까지 더 느리다: 다시 가운데로 돌아와도 그대로라 당김의 문턱에서 빠르기가 떨리지 않는다.
        /// </summary>
        public void Pull()
        {
            _hasPulled = true;
        }

        /// <summary>
        /// 한 틱이 지났다. 이 타에서 처음 닿게 되는 순간이면 저절로 느려진다. 이웃 고양이나 상자를 지난 공은 처음의 느린 때가 이미 지나가 버려,
        /// 닿지 않던 공에 다시 닿게 되는 순간 한 번 더 느려진다. 그 뒤로는 이웃을 몇 번 더 거쳐도 이 타에서는 끝이다.
        /// </summary>
        public void Observe(Stroke stroke)
        {
            if (!_canAutoAgain) return;
            if ((stroke.BallAt(stroke.CurrentTick).Touch & Neighbours) != 0)
            {
                _hasMetNeighbour = true;
                _hasLostReach = false;
            }

            if (!stroke.CanPounce)
            {
                _hasLostReach = true;
                return;
            }

            if (_canAuto) _canAuto = false;
            else if (_hasMetNeighbour && _hasLostReach) _canAutoAgain = false;
            else return;
            _hasMetNeighbour = false;

            // 그대로 들어갈 공은 건드릴 까닭이 없으니 부추기지 않는다
            if (stroke.Outcome != BallEnd.Holed) _autoLeft = _feel.AutoTime;
        }

        /// <summary>지금 시간이 흐르는 배율. left 는 이 배율이 저절로 끝날 때까지의 실제 시간이다.</summary>
        public float GetScale(Stroke stroke, out float left)
        {
            if (IsAutoSlow(stroke))
            {
                left = _autoLeft;
                return _feel.AutoScale;
            }

            left = float.MaxValue;
            if (!stroke.IsAimingPounce) return 1f;
            if (!_hasPulled) return _feel.HoldScale;
            return IsSlowerOn ? _feel.SlowerPullScale : _feel.PullScale;
        }

        /// <summary>실제 시간이 흘렀다.</summary>
        public void Pass(Stroke stroke, float seconds)
        {
            if (IsAutoSlow(stroke)) _autoLeft = Math.Max(0f, _autoLeft - seconds);
        }

        private bool IsAutoSlow(Stroke stroke)
        {
            return !stroke.IsPounceHeld && stroke.CanPounce && _autoLeft > 0f;
        }
    }
}
