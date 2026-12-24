using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>
    /// 당기는 동안의 미리보기 (허브 §6.4). 본게임과 같은 Stroke 를 돌려 보이는 데까지만 읽게 한다.
    /// 거짓말은 하지 않고 다 말하지도 않는다: 첫 튕김 조금 뒤까지, 길어도 정한 길이까지다. 만든 뒤에는 할당하지 않는다.
    /// </summary>
    public sealed class ShotPreview
    {
        private const int None = -1;

        private readonly Stroke _stroke;
        private readonly double _length;
        private readonly double _afterBounce;

        public ShotPreview(Field field, WalkMap map)
        {
            _stroke = new Stroke(field, map);
            _length = field.Tuning.PreviewLength;
            _afterBounce = field.Tuning.PreviewAfterBounce;
        }

        /// <summary>보이는 마지막 틱.</summary>
        public int VisibleTicks { get; private set; }

        /// <summary>공이 끝나는 데까지 보이는가. 그때만 Outcome 을 그려도 된다.</summary>
        public bool ShowsEnd { get; private set; }
        public BallEnd Outcome => ShowsEnd ? _stroke.Outcome : BallEnd.Rolling;

        /// <summary>덮친 발이 닿을 수 있는 첫 틱. 보이는 데 없으면 -1.</summary>
        public int FirstPounceTick { get; private set; }

        /// <summary>보이는 동안 고양이가 볕에 눕는 틱. 없으면 -1.</summary>
        public int NapTick { get; private set; }

        /// <summary>보이는 동안 고양이가 캣닢을 밟는 틱. 없으면 -1.</summary>
        public int CatnipTick { get; private set; }

        /// <summary>그 자리에서 그렇게 치면 어떻게 되나. showAll 이면 끝까지 보인다 (가르치는 홀).</summary>
        public void Compute(double x, double y, ShotInput shot, bool showAll = false)
        {
            _stroke.Begin(x, y, shot);
            VisibleTicks = showAll ? _stroke.LastTick : MeasureVisible();
            ShowsEnd = VisibleTicks == _stroke.LastTick;
            _stroke.RunTo(VisibleTicks);
            FirstPounceTick = None;
            NapTick = None;
            CatnipTick = None;
            for (int tick = 0; tick <= VisibleTicks; tick++)
            {
                if (FirstPounceTick == None && CanContactAt(tick)) FirstPounceTick = tick;
                CatState cat = _stroke.CatAt(tick);
                if (NapTick == None && cat.Mode == CatMode.Napping) NapTick = tick;
                if (CatnipTick == None && cat.HasCatnip) CatnipTick = tick;
            }
        }

        /// <summary>흰 점: 그 틱의 공.</summary>
        public ref readonly BallState BallAt(int tick)
        {
            return ref _stroke.BallAt(tick);
        }

        /// <summary>발자국: 그 틱의 고양이.</summary>
        public CatState CatAt(int tick)
        {
            return _stroke.CatAt(tick);
        }

        /// <summary>길 위 분홍 발바닥을 놓을 자리: 덮친 발이 그 틱의 공에 닿을 수 있는가.</summary>
        public bool CanContactAt(int tick)
        {
            return tick >= _stroke.LeapTicks && _stroke.CanPounceAt(tick - _stroke.LeapTicks);
        }

        // 고양이나 상자에 닿는 것도 튕김으로 친다
        private int MeasureVisible()
        {
            double length = 0.0;
            double limit = _length;
            for (int tick = 1; tick <= _stroke.LastTick; tick++)
            {
                ref readonly BallState before = ref _stroke.BallAt(tick - 1);
                ref readonly BallState ball = ref _stroke.BallAt(tick);
                if ((ball.Touch & BallTouch.Box) == 0) length += Geometry.Distance(before.X, before.Y, ball.X, ball.Y);
                if (ball.Touch != BallTouch.None && limit == _length) limit = Math.Min(_length, length + _afterBounce);
                if (length >= limit) return tick;
            }

            return _stroke.LastTick;
        }
    }
}
