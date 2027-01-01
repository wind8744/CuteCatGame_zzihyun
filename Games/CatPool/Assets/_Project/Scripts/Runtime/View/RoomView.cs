using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;

namespace CatGames.CatPool.View
{
    /// <summary>당구대의 뒤: 마루, 칠판 뒤의 창과 창살, 그 시각의 하늘, 창턱의 초크. 화면의 배치가 바뀔 때만 다시 놓는다.</summary>
    internal sealed class RoomView
    {
        // 창턱은 먼 난간의 바로 뒤다. 먼 구멍의 고양이가 그 앞에 앉는다.
        private const float SillGap = 0.092f;
        private const float SillHeight = 0.036f;
        private const float ChalkSize = 0.05f;
        private const float ChalkAt = 0.74f;

        // 창살의 자리 (하늘 그림의 폭에서, 한가운데부터) 와 그림의 1 이 월드의 얼마인가
        private const float MullionAt = 0.285f;
        private const float MullionUnit = 0.085f;

        private readonly SpriteRenderer _floor;
        private readonly SpriteRenderer _sky;
        private readonly SpriteRenderer _moon;
        private readonly SpriteRenderer _left;
        private readonly SpriteRenderer _right;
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
            _moon = pen.Add("Moon", style.Moon(sky), ViewOrder.Moon, Color.white);
            _left = pen.AddPanel("MullionLeft", style.Art.Mullion, ViewOrder.Mullion, Color.white);
            _right = pen.AddPanel("MullionRight", style.Art.Mullion, ViewOrder.Mullion, Color.white);
            _sill = pen.AddPanel("Sill", style.Art.Sill, ViewOrder.Sill, Color.white);
            _chalk = pen.Add("SillChalk", style.Chalk, ViewOrder.SillTop, Color.white);
        }

        /// <summary>창턱의 위. 여기부터가 창밖이다.</summary>
        public static float SillTop(float length) => length + SillGap + SillHeight * 0.5f;

        /// <summary>창턱의 초크의 한가운데 (당구대의 단위).</summary>
        public static Vector2 ChalkPlace(float width, float length) => new Vector2(width * ChalkAt, length + SillGap + (SillHeight + ChalkSize) * 0.4f);

        /// <summary>초크를 집어 갔나.</summary>
        public void ShowChalk(bool isThere) => SpritePen.Show(_chalk, isThere);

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
            PlaceMoon(layout, Rect.MinMaxRect(low.x, low.y, high.x, high.y), grown);
            var bar = new Vector2(_left.sprite.bounds.size.x * MullionUnit, Mathf.Max(MullionUnit, high.y - sill + SillHeight));
            Vector2 middle = new Vector2((low.x + high.x) * 0.5f, sill + bar.y * 0.5f);
            Vector2 apart = Vector2.right * (MullionAt * sky.x * grown);
            SpritePen.Resize(_left, middle - apart, bar, MullionUnit);
            SpritePen.Resize(_right, middle + apart, bar, MullionUnit);
            SpritePen.Resize(_sill, new Vector2((low.x + high.x) * 0.5f, sill), new Vector2(size.x + SillHeight * 2f, SillHeight), SillHeight);
            SpritePen.Put(_chalk, ChalkPlace(_width, _length), ChalkSize);
        }

        // 달은 다 보이거나 아예 안 보인다: 칠판의 가장자리로 조금만 나온 달은 고양이 머리 위의 조각으로 보인다
        private void PlaceMoon(TableLayout layout, Rect screen, float grown)
        {
            Sprite moon = _moon.sprite;
            SpritePen.Show(_moon, moon != null);
            if (moon == null) return;
            Vector2 foot = _sky.transform.localPosition;
            SpritePen.Put(_moon, foot, grown);
            Vector2 size = moon.rect.size / moon.pixelsPerUnit * grown;
            var area = new Rect(foot - moon.pivot / moon.pixelsPerUnit * grown, size);
            bool isWhole = area.xMin >= screen.xMin && area.xMax <= screen.xMax && area.yMin >= screen.yMin && area.yMax <= screen.yMax;
            SpritePen.Show(_moon, isWhole && !area.Overlaps(BoardView.AreaOn(layout)));
        }
    }
}
