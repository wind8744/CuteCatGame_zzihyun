using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;
using CatGames.Cats;

namespace CatGames.CatGolf.View
{
    /// <summary>나비나 까미 (허브 §7): 보낼 쪽을 보고 서 있다가, 공이 오면 앞발로 치고 돌아선다. 어느 쪽의 일을 듣는지만 다르다.</summary>
    internal sealed class PusherView
    {
        private const float Scale = 0.72f;
        private const float HitTime = 0.32f;
        private const float HitReach = 0.4f;
        private const float HitDegrees = 10f;

        // 거의 위로 보내면 뒷모습으로 친다
        private const float UpEnter = 0.8f;
        private const float SideLeast = 0.1f;

        // 규칙의 동그라미 가운데에 몸의 가운데가 오게 발을 내린다
        private const float FeetBelow = 0.6f;

        private readonly MomentKind _hit;
        private readonly CatAnimator[] _cats;
        private readonly SpriteRenderer[] _bodies;
        private readonly Vector2[] _places;
        private readonly Vector2[] _towards;
        private int _hitting = -1;
        private float _hitLeft;
        private Vector2 _hitShift;

        public PusherView(CatAnimator template, CatActionSet actions, MomentKind hit, Transform parent, PusherData[] cats)
        {
            _hit = hit;
            _cats = new CatAnimator[cats.Length];
            _bodies = new SpriteRenderer[cats.Length];
            _places = new Vector2[cats.Length];
            _towards = new Vector2[cats.Length];
            for (int i = 0; i < cats.Length; i++)
            {
                CatAnimator cat = Object.Instantiate(template, parent);
                cat.name = template.name;
                cat.Renderer.sortingOrder = ViewOrder.OtherCat;
                cat.SetActions(actions);
                cat.SetState(CatAnimState.Idle);
                cat.gameObject.SetActive(true);
                _towards[i] = Quaternion.Euler(0f, 0f, (float)cats[i].DirectionDegrees) * Vector2.right;
                _places[i] = new Vector2((float)cats[i].X, (float)cats[i].Y - FeetBelow);

                // 위아래로 보내면 방의 안쪽을 본다
                cat.SetFacingLeft(Mathf.Abs(_towards[i].x) > SideLeast ? _towards[i].x < 0f : cats[i].X > 0.0);
                SpritePen.Put(cat.transform, _places[i], Scale);
                _cats[i] = cat;
                _bodies[i] = cat.Renderer;
            }
        }

        /// <summary>그려진 몸들.</summary>
        public IReadOnlyList<SpriteRenderer> Bodies => _bodies;

        public void Hear(in GolfMoment moment)
        {
            if (moment.Kind == MomentKind.Restarted) Rest();
            if (moment.Kind != _hit) return;
            Rest();
            _hitting = Nearest(moment.Place);
            if (_hitting < 0) return;
            _hitLeft = HitTime;
            Vector2 body = _places[_hitting] + Vector2.up * FeetBelow;
            _hitShift = Vector2.ClampMagnitude(moment.Place - _towards[_hitting] * HitReach - body, HitReach);
            _cats[_hitting].SetActionPose(_towards[_hitting].y > UpEnter ? CatActionPose.ShoveBack : CatActionPose.ShoveSide);
        }

        public void Draw(float seconds)
        {
            if (_hitting < 0) return;
            _hitLeft -= seconds;
            if (_hitLeft <= 0f)
            {
                Rest();
                return;
            }

            // 빨리 뻗고 천천히 돌아온다
            float part = _hitLeft / HitTime;
            Transform body = _cats[_hitting].transform;
            SpritePen.Put(body, _places[_hitting] + _hitShift * part, Scale);
            body.localRotation = Quaternion.Euler(0f, 0f, (_cats[_hitting].IsFacingLeft ? HitDegrees : -HitDegrees) * part);
        }

        private void Rest()
        {
            if (_hitting < 0) return;
            CatAnimator cat = _cats[_hitting];
            cat.SetActionPose(CatActionPose.None);
            SpritePen.Put(cat.transform, _places[_hitting], Scale);
            cat.transform.localRotation = Quaternion.identity;
            _hitting = -1;
        }

        private int Nearest(Vector2 place)
        {
            int nearest = -1;
            float least = float.MaxValue;
            for (int i = 0; i < _places.Length; i++)
            {
                float distance = (_places[i] - place).sqrMagnitude;
                if (distance >= least) continue;
                least = distance;
                nearest = i;
            }

            return nearest;
        }
    }
}
