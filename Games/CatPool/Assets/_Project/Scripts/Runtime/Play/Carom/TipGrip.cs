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

        // 멎은 손가락도 떤다. 뗄 때는 이만큼 (초) 의 자리를 고루 본다. 그 사이에 이보다 멀리 (pt) 온 자리는 아직 옮기던 중이라 뺀다.
        private const int Glances = 7;
        private const double GlanceSeconds = 1.0 / 60.0;
        private const float StillRadius = 5f;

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

        /// <summary>손가락 없이 당점을 그리로 옮긴다 (말로 치는 창구).</summary>
        internal void Put(Vector2 tip)
        {
            Tip = Snapped(Vector2.ClampMagnitude(tip, 1f));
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

            // 위로 옮겨 둔 당점에서는 아래 끝이 더 멀다: 유리까지 남은 길이가 그 전부를 덮어야 한 번에 간다
            float room = Mathf.Max(point.y / _layout.PixelsPerPoint - GlassEdge, _feel.LeastTipTravel);
            _down = Mathf.Min(room / (1f + Mathf.Max(0f, _from.y)), _feel.TipTravel);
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

            Vector2 kept = Settled(time - _hand.SlipSeconds);
            if ((kept - _raw).magnitude * _feel.TipTravel <= _hand.SlipDistance) Tip = Snapped(kept);
            return false;
        }

        // 그때까지 머물던 자리의 한가운데. 떨림 하나가 당점이 되지 않는다.
        private Vector2 Settled(double time)
        {
            Vector2 last = At(time);
            Vector2 sum = last;
            int count = 1;
            for (int i = 1; i < Glances; i++)
            {
                Vector2 before = At(time - i * GlanceSeconds);
                Vector2 apart = before - last;
                if (new Vector2(apart.x * _feel.TipTravel, apart.y * _down).magnitude > StillRadius) break;
                sum += before;
                count++;
            }

            return sum / count;
        }

        private Vector2 At(double time) => new Vector2((float)_slipX.ValueAt(time), (float)_slipY.ValueAt(time));

        private Vector2 Snapped(Vector2 tip) => tip.magnitude < _feel.TipSnap ? Vector2.zero : tip;

        private void Keep(double time)
        {
            _slipX.Keep(_raw.x, time);
            _slipY.Keep(_raw.y, time);
        }
    }
}
