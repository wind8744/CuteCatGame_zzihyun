using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 옆 당구대의 겨눔선 (M2 §5.5). CaromPreview 가 준 점만 잇는다: 첫 공까지의 길 (쿠션을 거쳐도), 유령 공, 맞은 공의 화살, 첫 공 뒤 내 공의 길.
    /// 회전의 까닭은 첫 공 뒤에서 드러나므로 그 길도 첫 길만큼 또렷하다. 옅은 것은 굵기와 몫으로만 가른다.
    /// </summary>
    internal sealed class CaromAimView
    {
        private const float LineWidth = 0.011f;
        private const float AfterWidth = 0.009f;
        private const float AfterAlpha = 0.8f;
        private const float ObjectWidth = 0.014f;
        private const float ArrowSize = 0.045f;

        // 점은 PreviewStep 마다 하나다. 가장 긴 길 (쿠션 셋) 에도 남는다.
        private const int MostSteps = 768;

        private readonly PathLine _before;
        private readonly PathLine _after;
        private readonly SpriteRenderer _ghost;
        private readonly SpriteRenderer _objectLine;
        private readonly SpriteRenderer _arrow;
        private readonly float _radius;

        public CaromAimView(SpritePen pen, PoolShapesAsset shapes, float radius)
        {
            _radius = radius;
            _before = new PathLine(pen.Root, shapes.Material, "AimLine", ViewOrder.Line, MostSteps);
            _after = new PathLine(pen.Root, shapes.Material, "AimAfter", ViewOrder.Line, MostSteps);
            _objectLine = pen.Add("ObjectLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _arrow = pen.Add("ObjectArrow", shapes.Chevron, ViewOrder.Arrow, PoolPalette.Line);
            _ghost = pen.Add("Ghost", shapes.GhostRing, ViewOrder.Ghost, PoolPalette.Line);
        }

        public void Draw(CaromPlay play)
        {
            CaromPreview preview = play.Preview;
            bool isShown = play.HasLine && preview.PointCount > 1;
            bool isHit = isShown && preview.Hit != CaromBalls.None;
            _before.Show(isShown);
            _after.Show(isHit);
            SpritePen.Show(_ghost, isShown);
            SpritePen.Show(_objectLine, isHit);
            SpritePen.Show(_arrow, isHit);
            if (!isShown) return;
            Color color = play.Stage == CaromStage.Aim ? PoolPalette.Line : PoolPalette.Of(CaromPlay.Rival);
            Lay(_before, preview, 0, preview.GhostIndex, LineWidth, color);
            SpritePen.Put(_ghost, PointAt(preview, preview.GhostIndex), _radius * 2f);
            SpritePen.Tint(_ghost, color, 1f);
            if (!isHit) return;
            Color after = color;
            after.a = AfterAlpha;
            Lay(_after, preview, preview.GhostIndex, preview.PointCount - 1, AfterWidth, after);
            CaromBalls balls = play.Match.Balls;
            var from = new Vector2((float)balls.X(preview.Hit), (float)balls.Y(preview.Hit));
            Vector2 way = new Vector2((float)preview.ArrowX, (float)preview.ArrowY) - from;
            Vector2 front = way.normalized * _radius;
            SpritePen.Stretch(_objectLine, from + front, from + front + way, ObjectWidth);
            SpritePen.Tint(_objectLine, color, 1f);
            SpritePen.Put(_arrow, from + front + way, ArrowSize);
            SpritePen.Turn(_arrow, way);
            SpritePen.Tint(_arrow, color, 1f);
        }

        public void Release()
        {
            _before.Release();
            _after.Release();
        }

        private static void Lay(PathLine line, CaromPreview preview, int from, int to, float width, Color color)
        {
            line.Begin();
            for (int i = from; i < to; i++) line.Add(PointAt(preview, i), PointAt(preview, i + 1), width);
            line.End(color);
        }

        private static Vector2 PointAt(CaromPreview preview, int index) => new Vector2((float)preview.PointX(index), (float)preview.PointY(index));
    }
}
