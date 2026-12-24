using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>자는 고양이의 코에서 부풀었다 줄어드는 숨방울. 모찌와 볕에서 낮잠 자는 내 고양이가 같이 쓴다.</summary>
    internal sealed class BreathMark
    {
        private const float StepTime = 0.5f;

        // 0-1-2-1
        private const int Steps = 4;

        // 방울은 코끝에 매달린 채 커지므로 커질수록 가운데가 내려간다
        private const float GrowDown = 0.07f;

        private readonly SpriteRenderer _bubble;
        private readonly IReadOnlyList<Sprite> _frames;
        private readonly Vector2 _nose;
        private float _time;

        /// <param name="nose">잠 자세의 발바닥에서 코끝까지 (u, 줄이기 전, 그려진 그대로일 때).</param>
        /// <param name="phase">여럿이 함께 자도 숨이 어긋나게 하는 때 (초).</param>
        public BreathMark(SpritePen pen, IReadOnlyList<Sprite> frames, Vector2 nose, float phase)
        {
            _nose = nose;
            _frames = frames;
            _bubble = pen.Add("Breath", frames[0], ViewOrder.CatMark);
            SpritePen.Show(_bubble, false);
            _time = phase;
        }

        /// <param name="feet">그림의 발바닥.</param>
        /// <param name="isFlipped">그림이 좌우로 뒤집혔다.</param>
        public void Draw(Vector2 feet, bool isFlipped, float scale, bool isAsleep, float seconds)
        {
            SpritePen.Show(_bubble, isAsleep);
            if (!isAsleep) return;
            _time = (_time + seconds) % (Steps * StepTime);
            int step = Mathf.Min((int)(_time / StepTime), Steps - 1);
            int size = step < _frames.Count ? step : Steps - step;
            _bubble.sprite = _frames[size];
            var place = new Vector2(isFlipped ? -_nose.x : _nose.x, _nose.y - GrowDown * size);
            SpritePen.Put(_bubble.transform, feet + place * scale, scale);
        }
    }
}
