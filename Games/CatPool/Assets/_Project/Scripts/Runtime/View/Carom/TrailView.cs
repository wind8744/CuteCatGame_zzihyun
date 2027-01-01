using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>못 맞힌 연습에서 내 공이 지나간 길 (M2 §5.8). 같은 배치가 다시 놓인 위에 초크로 남아, 이번에는 무엇을 바꿔야 하는지 견줄 수 있다.</summary>
    internal sealed class TrailView
    {
        private const int MostSteps = 900;
        private const float Width = 0.012f;
        private const float Alpha = 0.4f;
        private const float Step = 0.014f;

        private readonly PathLine _line;
        private bool _hasPath;
        private Vector2 _last;

        public TrailView(SpritePen pen, PoolShapesAsset shapes)
        {
            _line = new PathLine(pen.Root, shapes.Material, "Trail", ViewOrder.Print, MostSteps);
            _line.Show(false);
        }

        public bool IsShown { get; private set; }

        /// <summary>방금 굴린 길을 그어 둔다.</summary>
        public void Keep(CaromRecord record, double tickTime)
        {
            _hasPath = true;
            _line.Begin();
            record.PositionAt(record.Cue, 0.0, out double x, out double y);
            _last = new Vector2((float)x, (float)y);
            int next = 0;
            for (int i = 1; i <= record.Ticks; i++)
            {
                double time = i * tickTime;

                // 부딪힌 자리는 꺾이는 점이다. 건너뛰면 모서리가 잘린다.
                for (; next < record.EventCount && record.EventAt(next).Time <= time; next++)
                {
                    ref readonly CaromEvent happened = ref record.EventAt(next);
                    if (happened.Ball == record.Cue) Go(happened.X, happened.Y, 0f);
                    else if (happened.Other == record.Cue) Go(happened.OtherX, happened.OtherY, 0f);
                }

                record.PositionAt(record.Cue, time, out x, out y);
                Go(x, y, Step);
            }

            Color color = PoolPalette.Chalk;
            color.a = Alpha;
            _line.End(color);
        }

        public void Draw(CaromPlay play)
        {
            bool isWaiting = play.Stage == CaromStage.Opening || play.Stage == CaromStage.Paws || play.Stage == CaromStage.Aim;
            IsShown = _hasPath && isWaiting;
            _line.Show(IsShown);
        }

        public void Release()
        {
            _line.Release();
        }

        private void Go(double x, double y, float least)
        {
            var place = new Vector2((float)x, (float)y);
            float length = (place - _last).magnitude;
            if (length <= 0f || length < least) return;
            _line.Add(_last, place, Width);
            _last = place;
        }
    }
}
