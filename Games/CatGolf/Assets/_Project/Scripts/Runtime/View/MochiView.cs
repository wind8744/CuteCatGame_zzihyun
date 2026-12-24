using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.Cats;

namespace CatGames.CatGolf.View
{
    /// <summary>자는 모찌 (허브 §12): 배에 공이 폭 들어오면 눌렸다가 통 내보낸다. 깨지 않는다. 코에서는 숨방울이 오르내린다.</summary>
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
        private const float BreathGap = 0.7f;

        // 잠 자세의 발바닥에서 코끝까지 (u, 줄이기 전, 그려진 그대로일 때)
        private static Vector2 Nose => new Vector2(-0.7f, 0.64f);

        private readonly CatAnimator[] _cats;
        private readonly SpriteRenderer[] _bodies;
        private readonly Vector2[] _places;
        private readonly BreathMark[] _breaths;
        private float _sink;
        private bool _isHolding;

        public MochiView(PlayArtAsset art, CatAnimator template, Transform parent, HoleData hole)
        {
            var pen = new SpritePen(parent, art.SpriteMaterial, "Mochi");
            Transform root = pen.Root;
            _cats = new CatAnimator[hole.Mochis.Length];
            _bodies = new SpriteRenderer[_cats.Length];
            _places = new Vector2[_cats.Length];
            _breaths = new BreathMark[_cats.Length];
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
                _bodies[i] = cat.Renderer;
                _breaths[i] = new BreathMark(pen, art.Breaths, Nose, i * BreathGap);
            }
        }

        /// <summary>그려진 몸들.</summary>
        public IReadOnlyList<SpriteRenderer> Bodies => _bodies;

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
            float scale = Scale * (1f - _sink);
            for (int i = 0; i < _cats.Length; i++)
            {
                SpritePen.Put(_cats[i].transform, _places[i], scale);

                // 배에 공이 든 동안은 숨을 참는다
                _breaths[i].Draw(_places[i], _cats[i].Renderer.flipX, scale, !_isHolding, seconds);
            }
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
