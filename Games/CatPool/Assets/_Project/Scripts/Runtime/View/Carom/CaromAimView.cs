using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 옆 당구대의 겨눔선 (M2 §5.5). CaromPreview 가 준 점만 잇는다: 첫 공까지의 길 (쿠션을 거쳐도), 유령 공, 맞은 공의 화살, 첫 공 뒤 내 공의 길.
    /// 회전의 까닭은 첫 공 뒤에서 드러나므로 그 길이 으뜸이다: 편의 색이고 가장 굵고 끝에 화살이 있다. 끌려 오는 길은 온 길을 그대로 되밟을 때가 많아, 같은 색으로 그으면 겹쳐 안 보였다 (M2 §8 S3).
    /// </summary>
    internal sealed class CaromAimView
    {
        private const float LineWidth = 0.011f;
        private const float RivalAlpha = 0.5f;
        private const float AfterWidth = 0.015f;
        private const float AfterArrow = 0.05f;
        private const float ObjectWidth = 0.008f;
        private const float ObjectAlpha = 0.65f;
        private const float ObjectArrow = 0.032f;

        // 끝의 화살은 마지막 이만큼이 가는 쪽을 가리킨다. 마지막 점 둘은 너무 가까워 떨린다.
        private const float EndStretch = 0.03f;

        // 점은 PreviewStep 마다 하나다. 가장 긴 길 (쿠션 셋) 에도 남는다.
        private const int MostSteps = 768;

        private readonly PathLine _before;
        private readonly PathLine _after;
        private readonly SpriteRenderer _afterArrow;
        private readonly SpriteRenderer _ghost;
        private readonly SpriteRenderer _objectLine;
        private readonly SpriteRenderer _arrow;
        private readonly float _radius;
        private readonly Vector2 _cloth;

        public CaromAimView(SpritePen pen, PoolShapesAsset shapes, CaromSetup setup)
        {
            _radius = (float)setup.Tuning.BallRadius;
            _cloth = new Vector2((float)setup.Table.Width, (float)setup.Table.Length);
            _before = new PathLine(pen.Root, shapes.Material, "AimLine", ViewOrder.Line, MostSteps);
            _objectLine = pen.Add("ObjectLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _arrow = pen.Add("ObjectArrow", shapes.Chevron, ViewOrder.Arrow, PoolPalette.Line);
            _after = new PathLine(pen.Root, shapes.Material, "AimAfter", ViewOrder.LineTop, MostSteps);
            _afterArrow = pen.Add("AimAfterArrow", shapes.Chevron, ViewOrder.Arrow, PoolPalette.Line);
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
            SpritePen.Show(_afterArrow, isHit);
            if (!isHit)
            {
                SpritePen.Show(_objectLine, false);
                SpritePen.Show(_arrow, false);
            }

            if (!isShown) return;
            bool isMine = play.Stage == CaromStage.Aim;
            Color own = PoolPalette.Of(isMine ? CaromPlay.Me : CaromPlay.Rival);
            Color before = isMine ? PoolPalette.Line : own;
            SpritePen.Put(_ghost, PointAt(preview, preview.GhostIndex), _radius * 2f);
            SpritePen.Tint(_ghost, before, 1f);
            if (isHit && !isMine) before.a = RivalAlpha;
            Lay(_before, preview, 0, preview.GhostIndex, LineWidth, before);
            if (!isHit) return;
            Lay(_after, preview, preview.GhostIndex, preview.PointCount - 1, AfterWidth, own);
            PutEnd(preview, own);
            PutObject(play, preview, isMine ? PoolPalette.Line : own);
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

        private void PutEnd(CaromPreview preview, Color color)
        {
            Vector2 end = PointAt(preview, preview.PointCount - 1);
            int from = preview.PointCount - 2;
            while (from > preview.GhostIndex && (end - PointAt(preview, from)).magnitude < EndStretch) from--;
            Vector2 way = end - PointAt(preview, from);

            // 거기서 멎는 공이면 가리킬 쪽이 없다
            bool isGoing = way.magnitude > _radius * 0.5f;
            SpritePen.Show(_afterArrow, isGoing);
            if (!isGoing) return;
            SpritePen.Put(_afterArrow, end, AfterArrow);
            SpritePen.Turn(_afterArrow, way);
            SpritePen.Tint(_afterArrow, color, 1f);
        }

        // 맞은 공이 가는 쪽. 내 길보다 여리고, 천 밖으로 나갈 만큼은 자른다.
        private void PutObject(CaromPlay play, CaromPreview preview, Color color)
        {
            CaromBalls balls = play.Match.Balls;
            var from = new Vector2((float)balls.X(preview.Hit), (float)balls.Y(preview.Hit));
            Vector2 way = new Vector2((float)preview.ArrowX, (float)preview.ArrowY) - from;
            Vector2 front = from + way.normalized * _radius;
            way *= ShareInside(front, way);
            bool isLong = way.magnitude > ObjectArrow * 0.5f;
            SpritePen.Show(_objectLine, isLong);
            SpritePen.Show(_arrow, isLong);
            if (!isLong) return;
            SpritePen.Stretch(_objectLine, front, front + way, ObjectWidth);
            SpritePen.Tint(_objectLine, color, ObjectAlpha);
            SpritePen.Put(_arrow, front + way, ObjectArrow);
            SpritePen.Turn(_arrow, way);
            SpritePen.Tint(_arrow, color, ObjectAlpha);
        }

        // from 에서 way 로 가며 화살까지 천 안에 드는 몫
        private float ShareInside(Vector2 from, Vector2 way)
        {
            float share = 1f;
            for (int axis = 0; axis < 2; axis++)
            {
                const float Edge = ObjectArrow * 0.5f;
                float room = way[axis] > 0f ? _cloth[axis] - Edge - from[axis] : from[axis] - Edge;
                float length = Mathf.Abs(way[axis]);
                if (length > 0f) share = Mathf.Min(share, Mathf.Max(0f, room / length));
            }

            return share;
        }

        private static Vector2 PointAt(CaromPreview preview, int index) => new Vector2((float)preview.PointX(index), (float)preview.PointY(index));
    }
}
