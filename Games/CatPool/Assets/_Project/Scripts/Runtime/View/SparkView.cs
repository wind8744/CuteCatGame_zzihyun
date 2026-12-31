using UnityEngine;

namespace CatGames.CatPool.View
{
    /// <summary>짧게 번쩍이는 표시: 공이 닿은 점의 별, 공을 삼킨 구멍의 고리.</summary>
    internal sealed class SparkView
    {
        private const int Room = 8;
        private const float StarSeconds = 0.16f;
        private const float RingSeconds = 0.35f;
        private const float CrossSeconds = 0.7f;
        private const float CrossSize = 0.11f;

        private readonly SpriteRenderer[] _stars;
        private readonly SpriteRenderer[] _rings;
        private readonly SpriteRenderer _cross;
        private readonly float[] _starTime = new float[Room];
        private readonly float[] _ringTime = new float[Room];
        private readonly float[] _starSize = new float[Room];
        private float _crossTime;
        private int _nextStar;
        private int _nextRing;

        public SparkView(SpritePen pen, PoolShapesAsset shapes)
        {
            _stars = pen.AddMany("Star", shapes.Star, ViewOrder.Spark, PoolPalette.Chalk, Room);
            _rings = pen.AddMany("PotRing", shapes.Ring, ViewOrder.Spark, PoolPalette.Chalk, Room);
            _cross = pen.Add("PotCross", shapes.Cross, ViewOrder.Loss, PoolPalette.Loss);
            SpritePen.Show(_cross, false);
        }

        /// <summary>흰 공을 삼킨 구멍에 가위표가 잠깐 뜬다.</summary>
        public void Cross(Vector2 place)
        {
            _crossTime = 0f;
            SpritePen.Put(_cross, place, 0f);
            SpritePen.Show(_cross, true);
        }

        /// <param name="strength">0–1. 셀수록 크다.</param>
        public void Star(Vector2 place, float strength)
        {
            const float Least = 0.03f;
            const float More = 0.09f;
            int i = _nextStar;
            _nextStar = (_nextStar + 1) % Room;
            _starTime[i] = 0f;
            _starSize[i] = Least + More * strength;
            SpritePen.Put(_stars[i], place, 0f);
            SpritePen.Show(_stars[i], true);
        }

        public void Ring(Vector2 place, Color color)
        {
            int i = _nextRing;
            _nextRing = (_nextRing + 1) % Room;
            _ringTime[i] = 0f;
            _rings[i].color = color;
            SpritePen.Put(_rings[i], place, 0f);
            SpritePen.Show(_rings[i], true);
        }

        public void Draw(float seconds)
        {
            const float RingLeast = 0.15f;
            const float RingMore = 0.2f;
            if (_cross.gameObject.activeSelf)
            {
                const float GrowShare = 0.2f;
                _crossTime += seconds;
                float share = _crossTime / CrossSeconds;
                if (share >= 1f) SpritePen.Show(_cross, false);
                else _cross.transform.localScale = Vector3.one * (CrossSize * Mathf.Min(1f, share / GrowShare));
            }

            for (int i = 0; i < Room; i++)
            {
                if (_stars[i].gameObject.activeSelf)
                {
                    _starTime[i] += seconds;
                    float share = _starTime[i] / StarSeconds;
                    if (share >= 1f) SpritePen.Show(_stars[i], false);
                    else _stars[i].transform.localScale = Vector3.one * (_starSize[i] * Mathf.Sin(share * Mathf.PI));
                }

                if (!_rings[i].gameObject.activeSelf) continue;
                _ringTime[i] += seconds;
                float grown = _ringTime[i] / RingSeconds;
                if (grown >= 1f)
                {
                    SpritePen.Show(_rings[i], false);
                    continue;
                }

                _rings[i].transform.localScale = Vector3.one * (RingLeast + RingMore * grown);
                SpritePen.Fade(_rings[i], 1f - grown);
            }
        }
    }
}
