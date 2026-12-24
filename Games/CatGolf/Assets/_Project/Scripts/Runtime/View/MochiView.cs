using UnityEngine;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.Cats;

namespace CatGames.CatGolf.View
{
    /// <summary>자는 모찌 (허브 §12): 배에 공이 폭 들어오면 눌렸다가 통 내보낸다. 깨지 않는다.</summary>
    internal sealed class MochiView
    {
        private const float Scale = 0.72f;

        // 규칙의 자리에서 그림의 발바닥까지. 배가 규칙의 동그라미 가운데에 온다.
        private const float BellyAside = 0.16f;
        private const float BellyUp = 0.5f;
        private const float SinkScale = 0.07f;
        private const float SinkSpeed = 0.7f;
        private const float NudgeLift = 0.12f;
        private const float NudgeDegrees = 4f;
        private const float NudgeTime = 0.3f;

        private readonly CatAnimator[] _cats;
        private readonly Vector2[] _places;
        private float _sink;
        private bool _isHolding;

        public MochiView(CatAnimator template, Transform parent, HoleData hole)
        {
            Transform root = new GameObject("Mochi").transform;
            root.SetParent(parent, false);
            _cats = new CatAnimator[hole.Mochis.Length];
            _places = new Vector2[_cats.Length];
            for (int i = 0; i < _cats.Length; i++)
            {
                CatAnimator cat = Object.Instantiate(template, root);
                cat.Renderer.sortingOrder = ViewOrder.OtherCat;
                cat.SetState(CatAnimState.Sleep);
                cat.gameObject.SetActive(true);

                // 얼굴은 방 안쪽이다: 구석에 자는 모찌의 얼굴이 벽에 붙지 않는다.
                bool isLeft = hole.Mochis[i].X > 0.0;
                float aside = isLeft ? -BellyAside : BellyAside;
                _places[i] = new Vector2((float)hole.Mochis[i].X + aside, (float)hole.Mochis[i].Y - BellyUp);
                cat.SetFacingLeft(isLeft);
                SpritePen.Put(cat.transform, _places[i], Scale);
                _cats[i] = cat;
            }
        }

        public void Hear(in GolfMoment moment)
        {
            switch (moment.Kind)
            {
                case MomentKind.BellyEntered:
                    _isHolding = true;
                    break;
                case MomentKind.BellyHit:
                case MomentKind.BellyLeft:
                    _isHolding = false;
                    CatAnimator cat = Nearest(moment.Place);
                    if (cat != null) cat.Nudge(NudgeLift, NudgeDegrees, NudgeTime);
                    break;
                case MomentKind.Restarted:
                    _isHolding = false;
                    break;
            }
        }

        public void Draw(float seconds)
        {
            if (_cats.Length == 0) return;
            _sink = Mathf.MoveTowards(_sink, _isHolding ? SinkScale : 0f, SinkSpeed * seconds);
            for (int i = 0; i < _cats.Length; i++) SpritePen.Put(_cats[i].transform, _places[i], Scale * (1f - _sink));
        }

        private CatAnimator Nearest(Vector2 place)
        {
            CatAnimator nearest = null;
            float least = float.MaxValue;
            for (int i = 0; i < _cats.Length; i++)
            {
                float distance = (_places[i] - place).sqrMagnitude;
                if (distance >= least) continue;
                least = distance;
                nearest = _cats[i];
            }

            return nearest;
        }
    }
}
