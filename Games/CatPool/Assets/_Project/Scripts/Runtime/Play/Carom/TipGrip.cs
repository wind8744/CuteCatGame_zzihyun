using UnityEngine;
using CatGames.CatPool.Data;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 당점을 끄는 손가락의 셈 (M2 §5.4): 누른 자리에서 움직인 만큼만 당점이 움직인다 (손가락 자리로 튀지 않는다). 가운데 가까이에서는 가운데에 붙고, 떼기 직전에 밀린 만큼은 버린다.
    /// 유리의 아래 끝이 가까우면 아래로 갈 길이가 모자란다 (홈 단추가 있는 폰의 띠는 화면 바닥에 붙어 있다). 그때는 남은 길이가 끝까지다.
    /// 당점은 원판 안의 두 수 (오른쪽과 위가 +, 끝이 1) 다. 자리는 화면 픽셀이고, 할당하지 않는다.
    /// </summary>
    public sealed class TipGrip
    {
        // 손가락의 한가운데는 유리의 끝에서 이만큼까지만 간다 (pt)
        private const float GlassEdge = 6f;

        private readonly CaromFeelAsset _feel;
        private readonly PoolFeelAsset _hand;
        private readonly TableLayout _layout;
        private readonly SlipGuard _slipX = new SlipGuard();
        private readonly SlipGuard _slipY = new SlipGuard();
        private Vector2 _start;
        private Vector2 _from;
        private Vector2 _raw;
        private float _down;
        private double _pressed;
        private bool _hasMoved;

        public TipGrip(CaromFeelAsset feel, PoolFeelAsset hand, TableLayout layout)
        {
            _feel = feel;
            _hand = hand;
            _layout = layout;
        }

        /// <summary>지금의 당점.</summary>
        public Vector2 Tip { get; private set; }

        /// <summary>지난 샷의 당점. 흐린 점으로 남는다.</summary>
        public Vector2 Last { get; private set; }

        /// <summary>한가운데를 친다.</summary>
        public bool IsCentre => Tip == Vector2.zero;

        /// <summary>당점을 한가운데로 돌린다. 친 샷의 것은 지난 당점으로 남는다.</summary>
        public void Reset(bool isShot)
        {
            if (isShot) Last = Tip;
            Tip = Vector2.zero;
        }

        /// <summary>새 판이다. 지난 당점도 없다.</summary>
        public void Clear()
        {
            Tip = Vector2.zero;
            Last = Vector2.zero;
        }

        /// <summary>지금의 당점에서 끌기 시작한다.</summary>
        public void Begin(Vector2 point, double time) => Begin(point, time, Tip);

        /// <summary>그 당점에서 끌기 시작한다: 열린 큰 공 위를 누르면 누른 자리가 당점이다.</summary>
        public void Begin(Vector2 point, double time, Vector2 from)
        {
            _start = point;
            _from = Vector2.ClampMagnitude(from, 1f);
            _raw = _from;
            _pressed = time;
            _hasMoved = false;
            _down = Mathf.Clamp(point.y / _layout.PixelsPerPoint - GlassEdge, _feel.LeastTipTravel, _feel.TipTravel);
            Tip = Snapped(_raw);
            _slipX.Clear();
            _slipY.Clear();
            Keep(time);
        }

        /// <summary>손가락을 따라간다. 이번에 가운데에 막 붙었으면 true 다.</summary>
        public bool Drag(Vector2 point, double time)
        {
            Vector2 gone = (point - _start) / _layout.PixelsPerPoint;
            if (gone.magnitude >= _hand.TapSlop) _hasMoved = true;
            bool wasCentre = IsCentre;
            _raw = Vector2.ClampMagnitude(_from + new Vector2(gone.x / _feel.TipTravel, gone.y / (gone.y < 0f ? _down : _feel.TipTravel)), 1f);
            Tip = Snapped(_raw);
            Keep(time);
            return IsCentre && !wasCentre;
        }

        /// <summary>손가락을 뗐다. 움직이지 않은 짧은 톡이면 당점은 누르기 전 그대로고 true 다.</summary>
        public bool LetGo(double time)
        {
            if (!_hasMoved && time - _pressed <= _feel.TipTap)
            {
                Tip = Snapped(_from);
                return true;
            }

            var kept = new Vector2((float)_slipX.ValueAt(time - _hand.SlipSeconds), (float)_slipY.ValueAt(time - _hand.SlipSeconds));
            if ((kept - _raw).magnitude * _feel.TipTravel <= _hand.SlipDistance) Tip = Snapped(kept);
            return false;
        }

        private Vector2 Snapped(Vector2 tip) => tip.magnitude < _feel.TipSnap ? Vector2.zero : tip;

        private void Keep(double time)
        {
            _slipX.Keep(_raw.x, time);
            _slipY.Keep(_raw.y, time);
        }
    }
}
