using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 코스의 그림: 바닥, 담, 길목, 상자 더미, 출발선과 결승 아치. 벽과 상자의 자리를 시뮬레이션의 벽 조각에서 그대로 받아
    /// 보이는 벽과 부딪치는 벽이 어긋나지 않는다. 만든 뒤에는 상자 더미의 단계만 바뀐다.
    /// </summary>
    internal sealed class CourseView
    {
        // 코스의 앞뒤로 더 그리는 길이. 가장 긴 폰(9:21)에서도 카메라가 닿지 않는다.
        private const float MarginBelow = 18f;
        private const float MarginAbove = 16f;

        // 세로 화면(iPad 까지)이 보는 풍경 밖. 에디터의 가로 창에서만 보인다.
        private const float OuterWidth = 8.8f;

        // 시뮬레이션은 y = 0 아래로 내려가지 못한다. 벽의 윗변이 그 줄에 오게 막다른 벽을 세운다.
        private const float BackWallTop = 0f;

        // 출발선은 묶여 있는 깃발 고양이의 바로 앞이다
        private const float StartLineAhead = 0.85f;

        // 기둥을 벽 쪽으로 조금 물려 틈의 폭을 가리지 않는다
        private const float PostInset = 0.12f;
        private const float NumberHeight = 0.46f;

        // 벽 그림의 양끝(고정 조각)을 더한 폭. 이보다 좁은 벽은 이 폭으로 그려 담 쪽으로 물린다.
        private const float MinWallWidth = 0.4f;
        private const float ArchPostDrop = 0.2f;
        private const float ArchBannerRise = 2.5f;

        private readonly MapAsset _map;
        private readonly MatchArtAsset _art;
        private readonly Transform _root;
        private readonly SpriteRenderer[] _boxes;
        private readonly SpriteRenderer[] _boxGapMarks;
        private readonly float[] _boxBaseY;
        private readonly int[] _shownStage;

        public CourseView(Transform root, World world, MapAsset map, MatchArtAsset art)
        {
            _root = root;
            _map = map;
            _art = art;
            _boxes = new SpriteRenderer[world.BoxCount];
            _boxGapMarks = new SpriteRenderer[world.BoxCount];
            _boxBaseY = new float[world.BoxCount];
            _shownStage = new int[world.BoxCount];

            CourseData course = world.Course;
            float bottom = -MarginBelow;
            float top = course.Length + MarginAbove;
            BuildGround(course.Width, bottom, top);
            BuildSides(course.Width * 0.5f, bottom, top);
            BuildChokes(world);
            BuildEnds(world);
            BuildPlacements();
            Render(world);
        }

        /// <summary>상자 더미의 단계가 바뀐 것만 다시 그린다.</summary>
        public void Render(World world)
        {
            for (int i = 0; i < _boxes.Length; i++)
            {
                int last = _map.BoxStageCount - 1;
                bool collapsed = world.BoxCollapsed(i);
                int stage = collapsed ? last : Mathf.Min(world.BoxHits(i), last - 1);
                if (stage == _shownStage[i]) continue;
                _shownStage[i] = stage;

                // 무너지면 밟고 지나는 바닥이 되고, 다른 틈과 같은 빗금이 깔린다
                GapData span = world.BoxSpan(i);
                _boxes[i].sprite = _map.GetBoxStage(stage);
                _boxes[i].transform.localPosition = new Vector3(span.Center, collapsed ? world.ChokeY(world.BoxChoke(i)) : _boxBaseY[i], 0f);
                _boxes[i].sortingOrder = collapsed ? DrawOrder.Flat : DrawOrder.Depth(_boxBaseY[i]) + DrawOrder.Front;
                _boxGapMarks[i].enabled = collapsed;
            }
        }

        private void BuildGround(float width, float bottom, float top)
        {
            for (int i = 0; i < _map.GroundCount; i++)
            {
                GroundBand band = _map.GetGround(i);
                float from = i == 0 ? bottom : band.FromY;
                float to = i + 1 < _map.GroundCount ? _map.GetGround(i + 1).FromY : top;
                Tiled("Ground", band.Sprite, 0f, (from + to) * 0.5f, width, to - from, DrawOrder.Ground);
                if (i > 0) Tiled("Seam", _map.GroundSeam, 0f, from, width, SpriteKit.Height(_map.GroundSeam), DrawOrder.Seam);
            }
        }

        private void BuildSides(float halfWidth, float bottom, float top)
        {
            float width = SpriteKit.Width(_map.GetSide(0));
            float height = SpriteKit.Height(_map.GetSide(0));
            float x = halfWidth + width * 0.5f;
            int row = 0;
            for (float y = bottom; y < top; y += height)
            {
                Place("SideLeft", _map.GetSide(row), -x, y + height * 0.5f, DrawOrder.Side);

                // 좌우가 같은 높이에서 같은 풍경이면 거울처럼 보여 한 칸 어긋나게 둔다
                Place("SideRight", _map.GetSide(row + 1), x, y + height * 0.5f, DrawOrder.Side).flipX = true;
                row++;
            }

            float outer = halfWidth + width + OuterWidth * 0.5f;
            float length = row * height;
            Tiled("OutsideLeft", _map.GetSide(0), -outer, bottom + length * 0.5f, OuterWidth, length, DrawOrder.Outside);
            Tiled("OutsideRight", _map.GetSide(0), outer, bottom + length * 0.5f, OuterWidth, length, DrawOrder.Outside);
        }

        private void BuildChokes(World world)
        {
            float halfWidth = world.Course.Width * 0.5f;
            float markHeight = SpriteKit.Height(_art.GapMark);
            for (int i = 0; i < world.SegmentCount; i++)
            {
                world.GetSegment(i, out float x0, out float x1, out float y0, out float y1, out int box, out bool _);
                if (box >= 0)
                {
                    float x = (x0 + x1) * 0.5f;
                    _boxBaseY[box] = y0;
                    _shownStage[box] = -1;
                    _boxes[box] = Place("BoxPile", _map.GetBoxStage(0), x, y0, DrawOrder.Depth(y0));
                    _boxGapMarks[box] = Tiled("GapMark", _art.GapMark, x, (y0 + y1) * 0.5f, x1 - x0, markHeight, DrawOrder.Line);
                    continue;
                }

                if (x1 - x0 < MinWallWidth)
                {
                    if (x0 <= -halfWidth) x0 = x1 - MinWallWidth;
                    else if (x1 >= halfWidth) x1 = x0 + MinWallWidth;
                }

                Tiled("ChokeWall", _map.Wall, (x0 + x1) * 0.5f, y0, Mathf.Max(x1 - x0, MinWallWidth), SpriteKit.Height(_map.Wall), DrawOrder.Depth(y0));
            }

            // 열린 틈은 코스에서 읽는다. World.GapCount 는 턴이 시작돼야 차고, 뷰는 그 전에 만든다.
            ChokeData[] chokes = world.Course.Chokes;
            for (int choke = 0; choke < chokes.Length; choke++)
            {
                float y = chokes[choke].Y;
                float baseY = y - world.Course.ChokeThickness * 0.5f;
                foreach (GapData gap in chokes[choke].Gaps)
                {
                    Tiled("GapMark", _art.GapMark, gap.Center, y, gap.Width, markHeight, DrawOrder.Line);
                    Place("GapPost", _art.GapPost, gap.Left - PostInset, baseY, DrawOrder.Depth(baseY) + DrawOrder.Front);
                    Place("GapPost", _art.GapPost, gap.Right + PostInset, baseY, DrawOrder.Depth(baseY) + DrawOrder.Front);
                }

                if (choke < _art.ChokeNumberCount) PlaceNumber(world, choke, baseY);
            }
        }

        // 번호판은 그 길목에서 가장 넓은 벽의 가운데에 붙인다
        private void PlaceNumber(World world, int choke, float baseY)
        {
            float best = 0f;
            float x = 0f;
            for (int i = 0; i < world.SegmentCount; i++)
            {
                world.GetSegment(i, out float x0, out float x1, out float y0, out float _, out int box, out bool _);
                if (box >= 0 || !Mathf.Approximately(y0, baseY) || x1 - x0 <= best) continue;
                best = x1 - x0;
                x = (x0 + x1) * 0.5f;
            }

            Place("ChokeNumber", _art.GetChokeNumber(choke), x, baseY + NumberHeight, DrawOrder.Depth(baseY) + DrawOrder.Front);
        }

        private void BuildEnds(World world)
        {
            CourseData course = world.Course;
            float wallHeight = SpriteKit.Height(_map.Wall);
            float wallTop = wallHeight * (1f - _map.Wall.pivot.y / _map.Wall.rect.height);
            float backY = BackWallTop - wallTop;
            Tiled("BackWall", _map.Wall, 0f, backY, course.Width, wallHeight, DrawOrder.Depth(backY));
            float endY = course.Length + world.Tuning.EndWallMargin;
            Tiled("EndWall", _map.Wall, 0f, endY, course.Width, wallHeight, DrawOrder.Depth(endY));

            float startY = world.Tuning.RunnerStartY + StartLineAhead;
            Tiled("StartLine", _map.StartLine, 0f, startY, course.Width, SpriteKit.Height(_map.StartLine), DrawOrder.Line);
            Tiled("FinishLine", _map.FinishLine, 0f, course.Length, course.Width, SpriteKit.Height(_map.FinishLine), DrawOrder.Line);

            float half = course.Width * 0.5f;
            float postY = course.Length - ArchPostDrop;
            int order = DrawOrder.Depth(postY);
            Place("ArchPost", _art.ArchPost, -half, postY, order);
            Place("ArchPost", _art.ArchPost, half, postY, order);
            Place("ArchBanner", _art.ArchBanner, 0f, course.Length + ArchBannerRise, order + DrawOrder.Front);
        }

        private void BuildPlacements()
        {
            for (int i = 0; i < _map.PlacementCount; i++)
            {
                MapPlacement p = _map.GetPlacement(i);
                int order = DrawOrder.Decal;
                if (p.Layer == PlacementLayer.Standing) order = DrawOrder.Depth(p.Position.y);
                else if (p.Layer == PlacementLayer.OnWall) order = DrawOrder.Depth(p.WallY) + DrawOrder.Body;
                Place("Decor", p.Sprite, p.Position.x, p.Position.y, order);
            }
        }

        private SpriteRenderer Place(string name, Sprite sprite, float x, float y, int order)
        {
            return SpriteKit.Place(_root, name, sprite, _art.SpriteMaterial, new Vector2(x, y), order);
        }

        private SpriteRenderer Tiled(string name, Sprite sprite, float x, float y, float width, float height, int order)
        {
            return SpriteKit.PlaceTiled(_root, name, sprite, _art.SpriteMaterial, new Vector2(x, y), new Vector2(width, height), order);
        }
    }
}
