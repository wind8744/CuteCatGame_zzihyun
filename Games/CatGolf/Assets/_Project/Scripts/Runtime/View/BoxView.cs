using UnityEngine;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 상자 하나. 드나들면 들썩인다. 고양이가 안에 서 있거나 공이 막 들어온 동안에는 앞면이 그 앞을 가려 안에 든 것으로 보인다.
    /// 규칙의 공은 상자의 가장자리에서 바로 다른 상자로 옮겨 가므로, 안으로 떨어지는 공은 여기서 따로 그린다.
    /// </summary>
    internal sealed class BoxView
    {
        private const float Stretch = 0.1f;
        private const float BumpTime = 0.16f;
        private const float DropTime = 0.16f;
        private const float DropScale = 0.7f;

        // 공이 사라지는 자리: 앞면의 뒤, 상자의 가운데보다 조금 아래
        private const float DropBelow = 0.12f;

        // 고양이의 발이 이 안에 있으면 상자 안에 선 것이다. 앞을 지나가는 고양이는 가리지 않는다.
        private const float InsideHalfWidth = 0.45f;
        private const float InsideBelow = 0.12f;
        private const float InsideAbove = 0.45f;

        private readonly BoxArt _art;
        private readonly SpriteRenderer _body;
        private readonly SpriteRenderer _front;
        private readonly SpriteRenderer _ball;
        private readonly Shaker _shaker;
        private Vector2 _dropFrom;
        private float _dropLeft;
        private float _bumpLeft;

        public BoxView(string name, SpritePen pen, BoxArt art, Vector2 place)
        {
            _art = art;
            Place = place;
            _body = pen.Stamp(name, art.Still, ViewOrder.Box, place);
            _front = pen.Add("Front", art.Front, ViewOrder.BoxFront, _body.transform);
            _ball = pen.Add("BoxedBall", null, ViewOrder.BoxedBall);
            _shaker = new Shaker(_body.transform, Stretch);
            Stop();
        }

        /// <summary>상자의 가운데 (u).</summary>
        public Vector2 Place { get; }

        public void Bump()
        {
            _bumpLeft = BumpTime;
            _body.sprite = _art.Bump;
            _shaker.Start();
        }

        /// <summary>공이 from 에서 안으로 떨어진다.</summary>
        public void Swallow(Vector2 from, Sprite ball)
        {
            Bump();
            _dropFrom = from;
            _dropLeft = DropTime;
            _ball.sprite = ball;
        }

        public void Stop()
        {
            _bumpLeft = 0f;
            _dropLeft = 0f;
            _body.sprite = _art.Still;
            _shaker.Stop();
            SpritePen.Show(_front, false);
            SpritePen.Show(_ball, false);
        }

        /// <summary>feet 는 고양이의 발.</summary>
        public void Draw(Vector2 feet, float seconds)
        {
            _shaker.Draw(seconds);
            _dropLeft = Mathf.Max(0f, _dropLeft - seconds);
            if (_bumpLeft > 0f)
            {
                _bumpLeft -= seconds;
                if (_bumpLeft <= 0f) _body.sprite = _art.Still;
            }

            Vector2 inside = feet - Place;
            bool hasCat = Mathf.Abs(inside.x) < InsideHalfWidth && inside.y > -InsideBelow && inside.y < InsideAbove;
            SpritePen.Show(_front, hasCat || _dropLeft > 0f);
            SpritePen.Show(_ball, _dropLeft > 0f);
            if (_dropLeft <= 0f) return;
            float part = 1f - _dropLeft / DropTime;
            SpritePen.Put(_ball.transform, Vector2.Lerp(_dropFrom, Place + Vector2.down * DropBelow, part), Mathf.Lerp(1f, DropScale, part));
        }
    }
}
