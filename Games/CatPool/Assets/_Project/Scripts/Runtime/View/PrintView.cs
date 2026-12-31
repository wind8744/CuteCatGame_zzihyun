using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>흰 공까지 뛰어다닌 초크 발자국. 한 판 동안 천에 남고, 스물네 걸음이 넘으면 오래된 것부터 옅어진다. 두 편의 색이 다르다.</summary>
    internal sealed class PrintView
    {
        /// <summary>또렷한 걸음의 수와, 그 뒤로 옅어지며 남는 걸음의 수.</summary>
        public const int Fresh = 24;
        public const int Fading = 8;
        private const float Size = 0.036f;
        private const float Aside = 0.014f;
        private const float Alpha = 0.6f;

        private readonly PoolTable _table;
        private readonly SpriteRenderer[] _prints;
        private int _steps;

        public PrintView(SpritePen pen, PoolShapesAsset shapes, PoolTable table)
        {
            _table = table;
            _prints = pen.AddMany("Print", shapes.PawPrint, ViewOrder.Print, Color.white, Fresh + Fading);
        }

        /// <summary>한 걸음. 천 밖이면 남지 않는다.</summary>
        public void Step(int side, Vector2 place, Vector2 toward)
        {
            const float Edge = 0.02f;
            const float SpriteTurn = -90f;
            Vector2 aside = Vector2.Perpendicular(toward.normalized) * (_steps % 2 == 0 ? Aside : -Aside);
            place += aside;
            if (place.x < Edge || place.y < Edge || place.x > _table.Width - Edge || place.y > _table.Length - Edge) return;
            SpriteRenderer print = _prints[_steps % _prints.Length];
            _steps++;
            SpritePen.Show(print, true);
            SpritePen.Put(print, place, Size);
            SpritePen.Turn(print, toward, SpriteTurn);
            print.color = PoolPalette.ChalkOf(side);
            for (int i = 0; i < _prints.Length; i++)
            {
                int age = (_steps - 1 - i + _prints.Length * 2) % _prints.Length;
                SpritePen.Fade(_prints[i], Alpha * Mathf.Clamp01(1f - (age - Fresh + 1f) / (Fading + 1f)));
            }
        }
    }
}
