using UnityEngine;

namespace CatGames.CatPool.View
{
    /// <summary>짧게 번쩍이는 표시: 공이 닿은 점의 별, 공을 삼킨 구멍의 초크 고리, 칠 때의 초크 가루.</summary>
    internal sealed class SparkView
    {
        private const int Room = 8;
        private const float StarSeconds = 0.16f;
        private const float RingSeconds = 0.35f;

        private readonly SpriteRenderer[] _stars;
        private readonly SpriteRenderer[] _rings;
        private readonly SpriteRenderer[] _dusts;
        private readonly Vector2[] _dustFrom = new Vector2[Room];
        private readonly Vector2[] _dustWay = new Vector2[Room];
        private readonly float[] _dustTime = new float[Room];
        private readonly float[] _starTime = new float[Room];
        private readonly float[] _ringTime = new float[Room];
        private readonly float[] _starSize = new float[Room];
        private int _nextStar;
        private int _nextRing;
        private int _nextDust;

        public SparkView(SpritePen pen, PoolShapesAsset shapes)
        {
            _stars = pen.AddMany("Star", shapes.Star, ViewOrder.Spark, PoolPalette.Chalk, Room);
            _rings = pen.AddMany("PotRing", shapes.ChalkRing, ViewOrder.Spark, PoolPalette.Chalk, Room);
            _dusts = pen.AddMany("Dust", shapes.Dust, ViewOrder.CueCuff, PoolPalette.Chalk, Room);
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

        /// <summary>흰 공을 친 앞발에서 초크 가루가 날린다. 셀수록 멀리 간다.</summary>
        public void Puff(Vector2 place, Vector2 toward, Color color, float strength)
        {
            const int Clouds = 4;
            const float SpreadDegrees = 38f;
            const float Near = 0.05f;
            const float Far = 0.08f;
            for (int k = 0; k < Clouds; k++)
            {
                int i = _nextDust;
                _nextDust = (_nextDust + 1) % Room;
                float angle = SpreadDegrees * (k - (Clouds - 1) * 0.5f);
                _dustFrom[i] = place;
                _dustWay[i] = (Vector2)(Quaternion.Euler(0f, 0f, angle) * -toward) * (Near + Far * strength);
                _dustTime[i] = 0f;
                _dusts[i].color = color;
                SpritePen.Turn(_dusts[i], _dustWay[i]);
                SpritePen.Put(_dusts[i], place, 0f);
                SpritePen.Show(_dusts[i], true);
            }
        }

        public void Draw(float seconds)
        {
            for (int i = 0; i < Room; i++) DrawDust(i, seconds);
            const float RingLeast = 0.15f;
            const float RingMore = 0.2f;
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

        private void DrawDust(int i, float seconds)
        {
            const float Seconds = 0.45f;
            const float Least = 0.025f;
            const float More = 0.045f;
            const float Alpha = 0.85f;
            if (!_dusts[i].gameObject.activeSelf) return;
            _dustTime[i] += seconds;
            float share = _dustTime[i] / Seconds;
            if (share >= 1f)
            {
                SpritePen.Show(_dusts[i], false);
                return;
            }

            float gone = 1f - (1f - share) * (1f - share);
            SpritePen.Put(_dusts[i], _dustFrom[i] + _dustWay[i] * gone, Least + More * gone);
            SpritePen.Fade(_dusts[i], Alpha * (1f - share));
        }
    }
}
