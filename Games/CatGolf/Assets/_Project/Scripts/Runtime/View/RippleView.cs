using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>쉬는 물 하나에 이따금 번지는 물결. 자리는 차례로 정해져 있어 무작위가 없다. 물에 빠진 공의 물결은 EffectView 가 그린다.</summary>
    internal sealed class RippleView
    {
        private const float StepTime = 1f;
        private const float RestTime = 1.4f;
        private const float Alpha = 0.7f;

        // 물결의 그림이 물가를 넘지 않게 안쪽에만 놓는다
        private const float SideRoom = 0.6f;
        private const float EndRoom = 0.32f;

        // 이어지는 자리가 고르게 흩어지는 비율 (황금비와 그 제곱의 역수)
        private const float AcrossStep = 0.618034f;
        private const float AlongStep = 0.381966f;

        private readonly SpriteRenderer _ripple;
        private readonly IReadOnlyList<Sprite> _steps;
        private readonly Vector2 _min;
        private readonly Vector2 _max;
        private float _time;
        private int _round;

        /// <param name="index">몇째 물인가. 물마다 때와 자리가 어긋난다.</param>
        public RippleView(SpritePen pen, IReadOnlyList<Sprite> steps, ZoneData water, int index)
        {
            _steps = steps;
            var min = new Vector2((float)water.X1, (float)water.Y1);
            var max = new Vector2((float)water.X2, (float)water.Y2);
            Vector2 middle = (min + max) * 0.5f;
            var room = new Vector2(SideRoom, EndRoom);
            _min = Vector2.Min(min + room, middle);
            _max = Vector2.Max(max - room, middle);
            _ripple = pen.Add("Ripple", steps[0], ViewOrder.ZoneMark);
            SpritePen.Fade(_ripple, Alpha);
            _round = index;
            _time = index * AcrossStep * Period;
            Place();
        }

        private float Period => _steps.Count * StepTime + RestTime;

        public void Draw(float seconds)
        {
            _time += seconds;
            if (_time >= Period)
            {
                _time -= Period;
                _round++;
                Place();
            }

            int step = (int)(_time / StepTime);
            SpritePen.Show(_ripple, step < _steps.Count);
            if (step < _steps.Count) _ripple.sprite = _steps[step];
        }

        private void Place()
        {
            SpritePen.Put(_ripple.transform, new Vector2(Mathf.Lerp(_min.x, _max.x, (_round + 1) * AcrossStep % 1f), Mathf.Lerp(_min.y, _max.y, (_round + 1) * AlongStep % 1f)));
        }
    }
}
