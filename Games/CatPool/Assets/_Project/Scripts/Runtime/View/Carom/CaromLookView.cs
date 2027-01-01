using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 옆 당구대의 상대의 눈길 (M2 §5.6): 먼저 맞힐 공과 둘째로 맞힐 공에 네 토막 고리가 붙고, 상대의 공에서부터 흐르는 점선이 차례대로 잇는다. 숫자는 HoldView 가 붙인다.
    /// 정말 치려는 샷이다. 겨눈 선이 나오면 점선은 물러나고 고리만 남는다.
    /// </summary>
    internal sealed class CaromLookView
    {
        private const int Dots = 64;
        private const float DotSize = 0.019f;
        private const float DotStep = 0.045f;
        private const float DotsPerSecond = 1.5f;
        private const float RingShare = 1.75f;
        private const float Swell = 0.1f;

        private readonly SpriteRenderer[] _dots;
        private readonly SpriteRenderer _first;
        private readonly SpriteRenderer _second;
        private readonly float _ball;
        private float _clock;
        private int _shown;

        public CaromLookView(SpritePen pen, PoolShapesAsset shapes, float radius)
        {
            _ball = radius * 2f;
            Color color = PoolPalette.Of(CaromPlay.Rival);
            _dots = pen.AddMany("LookDot", shapes.MarkOf(CaromPlay.Me), ViewOrder.Look, color, Dots);
            _first = pen.Add("LookFirst", shapes.AimRing, ViewOrder.Look, color);
            _second = pen.Add("LookSecond", shapes.AimRing, ViewOrder.Look, color);
        }

        public void Draw(CaromPlay play, float pulse, float seconds)
        {
            _clock += seconds;
            _shown = 0;
            bool isShown = play.TryGetLook(out CaromBotShot look) && look.First != CaromBalls.None;
            bool hasSecond = isShown && look.Second != CaromBalls.None;

            // 상대는 내가 잡은 공부터 맞혀야 한다. 그 공에는 이미 내 색의 고리가 있다: 여기서 또 두르면 저쪽이 잡은 공으로 보였다 (M2 §8 S3).
            bool isHeldByMe = isShown && look.First == (play.Stage == CaromStage.Seat ? play.HeldIfSeated : play.HeldBall);
            SpritePen.Show(_first, isShown && !isHeldByMe);
            SpritePen.Show(_second, hasSecond);
            if (isShown)
            {
                float ring = _ball * (RingShare + Swell * pulse);
                Vector2 first = BallAt(play, look.First);
                SpritePen.Put(_first, first, ring);
                bool isDotted = play.Stage == CaromStage.Seat;
                if (isDotted) Connect(BallAt(play, CaromBalls.OwnOf(CaromPlay.Rival)), first, _ball * 0.5f, ring * 0.5f);
                if (hasSecond)
                {
                    Vector2 second = BallAt(play, look.Second);
                    SpritePen.Put(_second, second, ring);
                    if (isDotted) Connect(first, second, ring * 0.5f, ring * 0.5f);
                }
            }

            for (int i = _shown; i < Dots; i++) SpritePen.Show(_dots[i], false);
        }

        // 점들이 to 쪽으로 흐른다. 앞뒤의 공과 고리만큼 비운다.
        private void Connect(Vector2 from, Vector2 to, float leave, float stop)
        {
            Vector2 way = to - from;
            float length = way.magnitude;
            if (length <= 0f) return;
            Vector2 along = way / length;
            for (float at = leave + DotStep * Mathf.Repeat(_clock * DotsPerSecond, 1f); at < length - stop && _shown < Dots; at += DotStep)
            {
                SpriteRenderer dot = _dots[_shown++];
                SpritePen.Show(dot, true);
                SpritePen.Put(dot, from + along * at, DotSize);
            }
        }

        private static Vector2 BallAt(CaromPlay play, int ball)
        {
            play.BallAt(ball, out double x, out double y);
            return new Vector2((float)x, (float)y);
        }
    }
}
