using System.Collections.Generic;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 흰 공까지 뛰어나온 초크 발자국. 편마다 마지막 한 번의 길만 남고, 내가 겨누거나 자리를 고르는 동안에는 거의 안 보이게 물러난다: 조준선과 상대의 눈길이 그 위에 선다.
    /// 두 편의 색이 다르다.
    /// </summary>
    internal sealed class PrintView
    {
        /// <summary>한 길에 남는 걸음의 수. 당구대의 끝에서 끝까지다.</summary>
        public const int Most = 26;
        public const float Loud = 0.7f;
        public const float Quiet = 0.1f;
        private const float Size = 0.036f;
        private const float Aside = 0.014f;
        private const float FadePerSecond = 1.5f;

        private readonly TablePlan _plan;
        private readonly SpriteRenderer[][] _prints = new SpriteRenderer[PoolMatch.Sides][];
        private readonly List<Footprint>[] _runs = new List<Footprint>[PoolMatch.Sides];
        private readonly int[] _steps = new int[PoolMatch.Sides];
        private float _alpha = Loud;

        public PrintView(SpritePen pen, PoolShapesAsset shapes, TableStyle style, TablePlan plan)
        {
            _plan = plan;
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _prints[side] = pen.AddMany("Print" + side + "_", shapes.PawPrint, ViewOrder.Print, style.ChalkOf(side), Most);
                _runs[side] = new List<Footprint>(Most);
            }
        }

        /// <summary>그 편이 마지막으로 뛰어나온 길. 화면에 남은 발자국 그대로다.</summary>
        public IReadOnlyList<Footprint> RunOf(int side) => _runs[side];

        /// <summary>새로 뛰어나온다. 그 편의 앞의 길은 지워진다.</summary>
        public void Begin(int side)
        {
            _steps[side] = 0;
            _runs[side].Clear();
            for (int i = 0; i < Most; i++) SpritePen.Show(_prints[side][i], false);
        }

        /// <summary>한 걸음. 천 밖이면 남지 않는다.</summary>
        public void Step(int side, Vector2 place, Vector2 toward)
        {
            const float Edge = 0.02f;
            const float SpriteTurn = -90f;
            int step = _steps[side]++;
            place += Vector2.Perpendicular(toward.normalized) * (step % 2 == 0 ? Aside : -Aside);
            if (place.x < Edge || place.y < Edge || place.x > _plan.Width - Edge || place.y > _plan.Length - Edge) return;
            SpriteRenderer print = _prints[side][step % Most];
            if (_runs[side].Count >= Most) _runs[side].RemoveAt(0);
            _runs[side].Add(Footprint.Of(place, toward));
            SpritePen.Show(print, true);
            SpritePen.Put(print, place, Size);
            SpritePen.Turn(print, toward, SpriteTurn);
            SpritePen.Fade(print, _alpha);
        }

        /// <param name="isQuiet">내가 정할 것이 있다.</param>
        public void Draw(bool isQuiet, float seconds)
        {
            float alpha = Mathf.MoveTowards(_alpha, isQuiet ? Quiet : Loud, FadePerSecond * seconds);
            if (alpha == _alpha) return;
            _alpha = alpha;
            foreach (SpriteRenderer[] prints in _prints)
            {
                foreach (SpriteRenderer print in prints) SpritePen.Fade(print, alpha);
            }
        }
    }
}
