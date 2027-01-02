using UnityEngine;
using CatGames.CatPool.Play;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 옆 당구대의 공 (M2 §5.4): 공마다 겉에 무늬 점 여섯이 붙어 공의 도는 대로 돈다. 옆회전이면 제자리에서 돌고, 끌면 뒤로 돌면서 앞으로 간다.
    /// 도는 빠르기는 규칙의 기록에서 오고, 점은 보는 쪽으로 넘어온 것만 그린다. 그림만의 일이라 결과와 상관없다.
    /// </summary>
    internal sealed class SpinBallsView
    {
        private const int DotsPerBall = 6;

        // 무늬 그림의 크기 (공의 지름의 몫). 점은 그 그림의 3/4 이라 가장 작은 폰의 공 15.5 pt 에서 5 pt 다.
        private const float DotSize = 0.43f;

        // 먹선 안쪽의 반지름의 몫: 가장자리의 점이 테를 넘지 않는다
        private const float Inside = 0.8f;

        // 보는 쪽으로 이만큼은 넘어와야 보인다. 그 밑은 선 하나로 눌려 지저분하다.
        private const float LeastFacing = 0.2f;

        private readonly SpriteRenderer[] _balls;
        private readonly SpriteRenderer[] _shadows;
        private readonly SpriteRenderer[][] _dots;
        private readonly Quaternion[] _turned;
        private readonly Quaternion[] _faces = new Quaternion[DotsPerBall];
        private readonly Vector3[] _axes = { Vector3.back, Vector3.forward, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
        private readonly float _size;

        public SpinBallsView(SpritePen pen, PoolShapesAsset shapes, CaromArtAsset art, int count, float radius)
        {
            const float ShadowAlpha = 0.25f;
            Color shadow = PoolPalette.Ink;
            shadow.a = ShadowAlpha;
            _size = radius * 2f;
            _balls = new SpriteRenderer[count];
            _dots = new SpriteRenderer[count][];
            _turned = new Quaternion[count];
            _shadows = pen.AddMany("BallShadow", shapes.Disc, ViewOrder.BallShadow, shadow, count);
            for (int i = 0; i < DotsPerBall; i++) _faces[i] = Quaternion.FromToRotation(Vector3.back, _axes[i]);
            for (int ball = 0; ball < count; ball++)
            {
                SpritePen.Show(_shadows[ball], true);
                _balls[ball] = pen.Add("Ball" + ball, art.Ball(ball), ViewOrder.Ball, Color.white);
                _dots[ball] = pen.AddMany("BallDot" + ball + "_", art.Dot(ball), ViewOrder.BallDot, Color.white, DotsPerBall);
            }

            Settle();
        }

        /// <summary>처음의 방향: 점 셋이 비스듬히 보인다.</summary>
        public void Settle()
        {
            const float Tilt = 32f;
            const float Turn = 25f;
            for (int ball = 0; ball < _turned.Length; ball++) _turned[ball] = Quaternion.Euler(Tilt, Tilt, Turn * ball);
        }

        /// <summary>그 공의 지금 방향 (시험이 본다).</summary>
        internal Quaternion TurnedOf(int ball) => _turned[ball];

        public void Draw(CaromPlay play)
        {
            // 빨리 감으면 도는 것도 빨라진다
            var rolled = (float)play.Rolled;
            for (int ball = 0; ball < _balls.Length; ball++)
            {
                play.BallAt(ball, out double x, out double y);
                var place = new Vector2((float)x, (float)y);
                SpritePen.Put(_balls[ball], place, _size);
                SpritePen.Put(_shadows[ball], place + BallsView.ShadowOffset, _size);
                Turn(play, ball, rolled);
                DrawDots(ball, place);
            }
        }

        private void Turn(CaromPlay play, int ball, float rolled)
        {
            play.SpinOf(ball, out double x, out double y, out double z);

            // 규칙의 축은 위(보는 쪽)가 z 고 화면의 z 는 반대쪽이다. 거울에 비친 도는 축은 x 와 y 가 뒤집힌다.
            var axis = new Vector3(-(float)x, -(float)y, (float)z);
            float speed = axis.magnitude;
            if (speed <= 0f || rolled <= 0f) return;
            _turned[ball] = Quaternion.Normalize(Quaternion.AngleAxis(speed * rolled * Mathf.Rad2Deg, axis / speed) * _turned[ball]);
        }

        private void DrawDots(int ball, Vector2 place)
        {
            for (int i = 0; i < DotsPerBall; i++)
            {
                Vector3 way = _turned[ball] * _axes[i];
                SpriteRenderer dot = _dots[ball][i];
                bool isShown = -way.z >= LeastFacing;
                SpritePen.Show(dot, isShown);
                if (!isShown) continue;
                SpritePen.Put(dot, place + new Vector2(way.x, way.y) * (_size * 0.5f * Inside * (1f - DotSize * 0.5f)), _size * DotSize);

                // 그림을 공의 겉에 눕힌다: 옆으로 갈수록 저절로 눌린다
                dot.transform.localRotation = _turned[ball] * _faces[i];
            }
        }
    }
}
