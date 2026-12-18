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

        // 젖은 바닥의 반짝임: 가장자리에서의 거리, 사이, 가운데에서 옆으로 벗어난 몫
        private const float ShineInset = 1.2f;
        private const float ShineGap = 1.6f;
        private const float ShineAside = 0.2f;

        private const float StallInset = 0.2f;

        // 장식이 길목의 벽에 붙은 것으로 보는 거리
        private const float NearWall = 0.6f;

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
            BuildSides(world, course.Width * 0.5f, bottom, top);
            BuildHazardFloors(course);
            BuildChokes(world);
            BuildEnds(world);
            BuildPlacements(world);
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
                if (i > 0 && _map.GroundSeam != null) Tiled("Seam", _map.GroundSeam, 0f, from, width, SpriteKit.Height(_map.GroundSeam), DrawOrder.Seam);
            }
        }

        private void BuildSides(World world, float halfWidth, float bottom, float top)
        {
            float width = SpriteKit.Width(_map.GetSide(0));
            float height = SpriteKit.Height(_map.GetSide(0));
            float x = halfWidth + width * 0.5f;
            int row = 0;
            for (float y = bottom; y < top; y += height)
            {
                // 난간 없는 곳은 옆 그림 한 장의 높이와 맞아떨어진다 (코스 데이터가 6 u 씩 나눈다. CourseViewTests)
                float middle = y + height * 0.5f;
                Place("SideLeft", world.IsOpenEdge(-1, middle) ? _map.OpenSide : _map.GetSide(row), -x, middle, DrawOrder.Side);

                // 좌우가 같은 높이에서 같은 풍경이면 거울처럼 보여 한 칸 어긋나게 둔다
                Place("SideRight", world.IsOpenEdge(1, middle) ? _map.OpenSide : _map.GetSide(row + 1), x, middle, DrawOrder.Side).flipX = true;
                row++;
            }

            float outer = halfWidth + width + OuterWidth * 0.5f;
            float length = row * height;
            Tiled("OutsideLeft", _map.GetSide(0), -outer, bottom + length * 0.5f, OuterWidth, length, DrawOrder.Outside);
            Tiled("OutsideRight", _map.GetSide(0), outer, bottom + length * 0.5f, OuterWidth, length, DrawOrder.Outside);
        }

        // 장치가 있는 바닥: 젖은 자리와 순찰 청소기가 다니는 길. 예고가 아니라 언제나 보이는 자국이다.
        private void BuildHazardFloors(CourseData course)
        {
            foreach (AreaData area in course.Wet)
            {
                var center = new Vector2((area.X0 + area.X1) * 0.5f, (area.Y0 + area.Y1) * 0.5f);
                SpriteRenderer floor = Tiled("Wet", _map.WetFloor, center.x, center.y, area.X1 - area.X0, area.Y1 - area.Y0, DrawOrder.Decal);
                floor.drawMode = SpriteDrawMode.Sliced;
                int side = 1;
                for (float y = area.Y0 + ShineInset; y < area.Y1 - ShineInset * 0.5f; y += ShineGap)
                {
                    Place("WetShine", _map.WetShine, center.x + side * (area.X1 - area.X0) * ShineAside, y, DrawOrder.Trail);
                    side = -side;
                }
            }

            // 좌판은 담에 붙인다. 충돌이 없어 통로로 나오면 막은 것처럼 보인다.
            foreach (PointData stall in course.Stalls)
            {
                Place("Stall", _map.Stall, Mathf.Sign(stall.X) * (course.Width * 0.5f + StallInset), stall.Y, DrawOrder.Depth(stall.Y));
            }

            for (int i = 0; i + 1 < course.Patrol.Length; i++)
            {
                var from = new Vector2(course.Patrol[i].X, course.Patrol[i].Y);
                var to = new Vector2(course.Patrol[i + 1].X, course.Patrol[i + 1].Y);
                Vector2 along = to - from;
                SpriteRenderer trail = Tiled(
                    "Trail", _map.Trail, (from.x + to.x) * 0.5f, (from.y + to.y) * 0.5f, SpriteKit.Width(_map.Trail), along.magnitude, DrawOrder.Trail);
                trail.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-along.x, along.y) * Mathf.Rad2Deg);
            }
        }

        private static int ChokeAt(CourseData course, float y)
        {
            for (int i = 0; i < course.Chokes.Length; i++)
            {
                if (Mathf.Abs(course.Chokes[i].Y - y) < course.ChokeThickness) return i;
            }

            return 0;
        }

        private void BuildChokes(World world)
        {
            float halfWidth = world.Course.Width * 0.5f;
            float markHeight = SpriteKit.Height(_art.GapMark);
            bool isOpen = world.Course.OpenChokes;
            for (int i = 0; i < world.SegmentCount && !isOpen; i++)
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

                Sprite wall = _map.GetWall(ChokeAt(world.Course, (y0 + y1) * 0.5f), x1 - x0);
                Tiled("ChokeWall", wall, (x0 + x1) * 0.5f, y0, Mathf.Max(x1 - x0, MinWallWidth), SpriteKit.Height(wall), DrawOrder.Depth(y0));
            }

            // 열린 틈은 코스에서 읽는다. World.GapCount 는 턴이 시작돼야 차고, 뷰는 그 전에 만든다.
            ChokeData[] chokes = world.Course.Chokes;
            for (int choke = 0; choke < chokes.Length; choke++)
            {
                float y = chokes[choke].Y;
                float baseY = y - world.Course.ChokeThickness * 0.5f;
                if (isOpen) Tiled("GapVoid", _map.GapVoid, 0f, y, world.Course.Width, SpriteKit.Height(_map.GapVoid), DrawOrder.Decal);
                foreach (GapData gap in chokes[choke].Gaps)
                {
                    if (isOpen) Tiled("Bridge", _map.Bridge, gap.Center, y, gap.Width, SpriteKit.Height(_map.Bridge), DrawOrder.Line);
                    else Tiled("GapMark", _art.GapMark, gap.Center, y, gap.Width, markHeight, DrawOrder.Line);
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

            // 벽이 없으면 빈 곳 앞의 바닥에 적는다
            if (world.Course.OpenChokes) Place("ChokeNumber", _art.GetChokeNumber(choke), x, baseY - NumberHeight, DrawOrder.Line);
            else Place("ChokeNumber", _art.GetChokeNumber(choke), x, baseY + NumberHeight, DrawOrder.Depth(baseY) + DrawOrder.Front);
        }

        private void BuildEnds(World world)
        {
            CourseData course = world.Course;
            float wallHeight = SpriteKit.Height(_map.EndWall);
            float wallTop = wallHeight * (1f - _map.EndWall.pivot.y / _map.EndWall.rect.height);
            float backY = BackWallTop - wallTop;
            Tiled("BackWall", _map.EndWall, 0f, backY, course.Width, wallHeight, DrawOrder.Depth(backY));
            float endY = course.Length + world.Tuning.EndWallMargin;
            Tiled("EndWall", _map.EndWall, 0f, endY, course.Width, wallHeight, DrawOrder.Depth(endY));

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

        private void BuildPlacements(World world)
        {
            for (int i = 0; i < _map.PlacementCount; i++)
            {
                MapPlacement p = _map.GetPlacement(i);
                if (!IsBacked(world, p)) continue;
                int order = DrawOrder.Decal;
                if (p.Layer == PlacementLayer.Standing) order = DrawOrder.Depth(p.Position.y);
                else if (p.Layer == PlacementLayer.OnWall) order = DrawOrder.Depth(p.WallY) + DrawOrder.Body;
                Place("Decor", p.Sprite, p.Position.x, p.Position.y, order);
            }
        }

        // 길목의 벽에 붙거나 그 앞에 세운 장식은 코스마다 벽이 있는 자리가 달라, 뒤에 벽이 있을 때만 놓는다
        private static bool IsBacked(World world, MapPlacement p)
        {
            float half = world.Course.Width * 0.5f;
            if (p.Layer == PlacementLayer.Ground || Mathf.Abs(p.Position.x) > half) return true;
            float y = p.Layer == PlacementLayer.OnWall ? p.WallY : p.Position.y;
            bool isNearChoke = false;
            foreach (ChokeData choke in world.Course.Chokes)
            {
                isNearChoke |= Mathf.Abs(choke.Y - world.Course.ChokeThickness * 0.5f - y) < NearWall;
            }

            if (!isNearChoke) return true;
            float width = SpriteKit.Width(p.Sprite) * 0.5f;
            for (int i = 0; i < world.SegmentCount; i++)
            {
                world.GetSegment(i, out float x0, out float x1, out float y0, out float _, out int box, out bool _);
                if (box >= 0 || Mathf.Abs(y0 - y) >= NearWall) continue;
                if ((x0 <= -half || p.Position.x - width >= x0) && (x1 >= half || p.Position.x + width <= x1)) return true;
            }

            return false;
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
