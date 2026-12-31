using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;

namespace CatGames.CatPool.View
{
    /// <summary>당구대의 뒤: 마루, 칠판 뒤의 창과 그 시각의 하늘, 창턱의 초크. 화면의 배치가 바뀔 때만 다시 놓는다.</summary>
    internal sealed class RoomView
    {
        // 창턱은 먼 난간의 바로 뒤다. 먼 구멍의 고양이가 그 앞에 앉는다.
        private const float SillGap = 0.092f;
        private const float SillHeight = 0.036f;
        private const float ChalkSize = 0.05f;

        private readonly SpriteRenderer _floor;
        private readonly SpriteRenderer _sky;
        private readonly SpriteRenderer _sill;
        private readonly SpriteRenderer _chalk;
        private readonly float _length;
        private readonly float _width;
        private Vector2 _screen;
        private float _scale;
        private Vector2 _low;

        public RoomView(SpritePen pen, TableStyle style, NightSky sky, float width, float length)
        {
            _width = width;
            _length = length;
            _floor = pen.Add("Floor", style.Art.Floor, ViewOrder.Floor, Color.white);
            _floor.drawMode = SpriteDrawMode.Tiled;
            _sky = pen.Add("Sky", style.Sky(sky), ViewOrder.Sky, Color.white);
            _sill = pen.AddPanel("Sill", style.Art.Sill, ViewOrder.Sill, Color.white);
            _chalk = pen.Add("SillChalk", style.Chalk, ViewOrder.SillTop, Color.white);
        }

        /// <summary>창턱의 위. 여기부터가 창밖이다.</summary>
        public static float SillTop(float length) => length + SillGap + SillHeight * 0.5f;

        public void Draw(TableLayout layout)
        {
            Vector2 low = layout.ToTable(Vector2.zero);
            if (layout.Screen == _screen && layout.PixelsPerUnit == _scale && low == _low) return;
            _screen = layout.Screen;
            _scale = layout.PixelsPerUnit;
            _low = low;
            Vector2 high = layout.ToTable(layout.Screen);
            Vector2 size = high - low;
            _floor.transform.localPosition = (low + high) * 0.5f;
            _floor.size = size;

            float sill = _length + SillGap;
            Vector2 sky = _sky.sprite.bounds.size;
            float grown = Mathf.Max(size.x / sky.x, Mathf.Max(0f, high.y - sill) / sky.y);
            SpritePen.Put(_sky, new Vector2((low.x + high.x) * 0.5f, sill), grown);
            SpritePen.Resize(_sill, new Vector2((low.x + high.x) * 0.5f, sill), new Vector2(size.x + SillHeight * 2f, SillHeight), SillHeight);
            const float ChalkAt = 0.74f;
            SpritePen.Put(_chalk, new Vector2(_width * ChalkAt, sill + (SillHeight + ChalkSize) * 0.4f), ChalkSize);
        }
    }
}
