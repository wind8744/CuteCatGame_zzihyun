using UnityEngine;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.View
{
    /// <summary>느려진 동안 공과 고양이가 남기는 잔상 (허브 §12). 흔들림 줄이기를 켜면 쓰지 않는다. 다 차면 가장 오래된 것을 다시 쓴다.</summary>
    internal sealed class GhostView
    {
        private const int Count = 6;
        private const float Gap = 0.07f;
        private const float LifeTime = 0.34f;
        private const float StartAlpha = 0.3f;

        private readonly SpriteRenderer[] _cats;
        private readonly SpriteRenderer[] _balls;
        private readonly float[] _left = new float[Count];
        private float _untilNext;
        private int _next;

        public GhostView(PlayArtAsset art, Transform parent)
        {
            var pen = new SpritePen(parent, art.SpriteMaterial, "Ghosts");
            _cats = pen.AddMany("CatGhost", null, ViewOrder.Ghost, Count);
            _balls = pen.AddMany("BallGhost", null, ViewOrder.BallGhost, Count);
        }

        public void Draw(bool isOn, SpriteRenderer cat, SpriteRenderer ball, float seconds)
        {
            _untilNext -= seconds;
            if (isOn && _untilNext <= 0f)
            {
                _untilNext = Gap;
                Copy(cat, _cats[_next]);
                Copy(ball, _balls[_next]);
                _left[_next] = LifeTime;
                _next = (_next + 1) % Count;
            }

            for (int i = 0; i < Count; i++)
            {
                if (_left[i] <= 0f) continue;
                _left[i] -= seconds;
                float alpha = StartAlpha * Mathf.Max(0f, _left[i] / LifeTime);
                SpritePen.Fade(_cats[i], alpha);
                SpritePen.Fade(_balls[i], alpha);
                if (_left[i] > 0f) continue;
                SpritePen.Show(_cats[i], false);
                SpritePen.Show(_balls[i], false);
            }
        }

        private static void Copy(SpriteRenderer from, SpriteRenderer to)
        {
            to.sprite = from.sprite;
            to.flipX = from.flipX;
            Transform source = from.transform;
            to.transform.SetPositionAndRotation(source.position, source.rotation);
            to.transform.localScale = source.lossyScale;
            SpritePen.Show(to, true);
        }
    }
}
