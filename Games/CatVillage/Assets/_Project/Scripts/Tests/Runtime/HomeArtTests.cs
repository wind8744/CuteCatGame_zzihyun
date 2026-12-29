using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 집 안의 그림 층 (M10g S4) 을 실제 Game 씬에서 본다: 떠 있는 집이 그림 층과 가구만 그리고 칸의 뜻은 그대로인가,
    /// 꺾쇠가 시설 넷과 침대의 칸이 아니라 그림을 감싸는가, 한 시설을 감싼 꺾쇠가 이웃 시설의 그림에 걸치지 않는가.
    /// 프리팹의 배치 규칙은 PaintedRegionAssetTests, 칸의 뜻은 RegionCellMeaningTests 가 본다.
    /// </summary>
    public sealed class HomeArtTests : SceneTestBase
    {
        private const string PaintedGroundLayerName = "PaintedGround";
        private const string PaintedEdgesLayerName = "PaintedEdges";
        private const string GridPath = "Grid/";

        // 새 그림은 시트나 아틀라스 (ATL_) 에서 온다. 임시 타일의 텍스처는 제 이름 (SPR_Tile_…) 이다.
        private const string AtlasMarker = "ATL_";
        private const string FloorTileName = "TILE_Floor";
        private const string InnerWallTileName = "TILE_InnerWall";
        private const string EastEdgeTileName = "TILE_HomeEdge_E";
        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;

        // 북쪽 벽의 줄의 아랫변 (시설의 발) 과, 시설 그림의 키의 한도 (설계 §4.3: 꺾쇠의 윗변이 위 띠 아래에 든다).
        private const float StationFeet = 6f;
        private const float StationMaxHeight = 0.75f;
        private const float BedFeet = 5f;
        private const float Tolerance = 0.02f;

        private readonly Vector2Int _entry = new Vector2Int(4, 1);
        private readonly Vector2Int _chairCell = new Vector2Int(3, 3);
        private readonly Vector2Int _wallCell = new Vector2Int(5, 6);

        // 겨누는 자리: 서는 칸과 보는 쪽. 순서는 침대, 작업대, 책장, 일꾼 게시판, 화덕 (Targets 와 같다).
        private readonly Vector2Int[] _stands =
        {
            new Vector2Int(2, 5), new Vector2Int(2, 5), new Vector2Int(3, 5), new Vector2Int(4, 5), new Vector2Int(6, 5),
        };

        private readonly Vector2Int[] _facings = { Vector2Int.left, Vector2Int.up, Vector2Int.up, Vector2Int.up, Vector2Int.up };

        [UnityTest]
        public IEnumerator Home_Entered_DrawsPaintedRoomAndFurnitureOnly([Values(BaseLevel, ExpandedLevel)] int level)
        {
            yield return LoadHome(
                true,
                _entry,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(level, PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _chairCell.x, _chairCell.y)));
            Region home = World.CurrentRegion;
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, home.Id, "전제: 집에 있다");
            Assert.AreEqual(level, Decor.HomeLevel, "전제: 집의 단계");

            int painted = 0;
            foreach (TilemapRenderer renderer in home.GetComponentsInChildren<TilemapRenderer>(true))
            {
                if (!renderer.enabled)
                {
                    continue;
                }

                var tilemap = renderer.GetComponent<Tilemap>();
                if (renderer.name == DecorLayerName)
                {
                    // 가구만 예외다: 놓은 의자 하나가 임시 그림으로 그려진다.
                    Assert.IsNotNull(tilemap.GetTile(ToCell(_chairCell)), "놓은 가구가 가구의 층에 없다");
                    continue;
                }

                tilemap.CompressBounds();
                foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
                {
                    Sprite sprite = tilemap.GetSprite(cell);
                    if (sprite == null)
                    {
                        Assert.IsFalse(tilemap.HasTile(cell), renderer.name + " 의 타일에 그림이 없다 " + cell);
                        continue;
                    }

                    painted++;
                    StringAssert.Contains(AtlasMarker, sprite.texture.name, renderer.name + " 이 임시 그림을 그린다 " + cell + ": " + sprite.name);
                }
            }

            Assert.Greater(painted, home.WalkGrid.Width * home.WalkGrid.Height, "방의 그림이 격자보다 적다");

            // 칸의 뜻은 숨은 층에 그대로다: 마루, 안벽, 걸음.
            Assert.AreEqual(FloorTileName, TerrainTileNameAt(GroundLayerName, _entry), "문 앞의 바닥");
            Assert.AreEqual(InnerWallTileName, TerrainTileNameAt(ObstaclesLayerName, _wallCell), "북쪽 벽의 칸");
            Assert.IsTrue(home.WalkGrid.IsWalkable(_entry), "문 앞을 걸을 수 없다");
            Assert.IsFalse(home.WalkGrid.IsWalkable(_chairCell), "의자가 길을 막지 않는다");

            // 동쪽 벽의 띠는 그 집의 동쪽 끝 열에 있다 (넓힌 집은 네 칸 동쪽).
            int east = home.WalkGrid.Width - 1;
            TileBase eastEdge = Layer(home, PaintedEdgesLayerName).GetTile(new Vector3Int(east, _chairCell.y, 0));
            Assert.AreEqual(EastEdgeTileName, eastEdge != null ? eastEdge.name : null, "동쪽 벽의 띠");
            Assert.IsNotNull(Layer(home, PaintedGroundLayerName).GetTile(new Vector3Int(east - 1, _chairCell.y, 0)), "동쪽 끝의 마루");
        }

        [UnityTest]
        public IEnumerator HomeTargets_TargetArea_WrapsThePictureStandingOnTheRowLine()
        {
            yield return LoadHome(true, _entry, null);
            Region home = World.CurrentRegion;
            Interactable[] targets = Targets(home);
            for (int i = 0; i < targets.Length; i++)
            {
                Interactable target = targets[i];
                Vector2Int cell = home.WorldToCell(target.transform.position);
                Rect area = home.TargetArea(target);
                Rect cellArea = home.CellArea(cell);
                string name = target.name;
                Assert.Less(area.width, cellArea.width, name + " 의 꺾쇠가 그림이 아니라 칸을 감싼다 (폭)");
                Assert.GreaterOrEqual(area.xMin, cellArea.xMin, name + " 의 그림이 왼쪽 칸으로 넘어간다");
                Assert.LessOrEqual(area.xMax, cellArea.xMax, name + " 의 그림이 오른쪽 칸으로 넘어간다");
                if (target is Bed)
                {
                    // 침대는 제 칸의 아랫변에 서고 머리판이 북쪽 벽에 닿는다.
                    Assert.AreEqual(BedFeet, area.yMin, Tolerance, "침대의 발");
                    Assert.Greater(area.yMax, StationFeet, "침대의 머리판이 벽에 닿지 않는다");
                }
                else
                {
                    Assert.AreEqual(StationFeet, area.yMin, Tolerance, name + " 의 발이 벽 밑이 아니다");
                    Assert.LessOrEqual(area.yMax, StationFeet + StationMaxHeight + Tolerance, name + " 의 그림이 한도보다 높다");
                }
            }
        }

        [UnityTest]
        public IEnumerator HomeTargets_Bracket_StaysOffTheNeighbourPictures()
        {
            // S1 의 걱정: 붙어 선 시설 (작업대·책장·일꾼 게시판) 과 침대는 꺾쇠가 이웃 그림에 걸치면 어느 것을 겨눴는지 헷갈린다.
            // 가만히 숨 쉬는 꺾쇠 (튀는 0.18 초는 뺀다) 의 획이 다른 대상의 그림에 닿지 않는다.
            yield return LoadHome(true, _entry, null);
            Region home = World.CurrentRegion;
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>(FindObjectsInactive.Include);
            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            Sprite corner = mark.GetComponentInChildren<SpriteRenderer>(true).sprite;

            // 꺾쇠의 획은 감싼 사각형의 모서리에서 바깥으로 피벗만큼 나가고, 숨쉬기로 조금 더 벌어진다.
            float reach = corner.pivot.x / corner.pixelsPerUnit + controls.MarkPulseDistance;
            Interactable[] targets = Targets(home);
            for (int i = 0; i < targets.Length; i++)
            {
                StandFacing(_stands[i], _facings[i]);
                yield return null;
                yield return null;
                Assert.IsTrue(mark.IsVisible, "전제: 꺾쇠가 떴다 " + targets[i].name);
                Rect own = home.TargetArea(targets[i]);
                Assert.AreEqual(own.center.x, mark.Area.center.x, Tolerance, "전제: 꺾쇠가 그 대상을 감쌌다 " + targets[i].name);
                Assert.AreEqual(own.center.y, mark.Area.center.y, Tolerance, "전제: 꺾쇠가 그 대상을 감쌌다 " + targets[i].name);
                Rect outline = mark.Outline;
                Rect strokes = Rect.MinMaxRect(outline.xMin - reach, outline.yMin - reach, outline.xMax + reach, outline.yMax + reach);
                for (int other = 0; other < targets.Length; other++)
                {
                    if (other == i)
                    {
                        continue;
                    }

                    Rect neighbour = home.TargetArea(targets[other]);
                    Assert.IsFalse(
                        strokes.Overlaps(neighbour),
                        targets[i].name + " 의 꺾쇠 " + Describe(strokes) + " 가 " + targets[other].name + " 의 그림 " + Describe(neighbour) + " 에 걸친다");
                }
            }
        }

        // 침대, 작업대, 책장, 일꾼 게시판, 화덕.
        private static Interactable[] Targets(Region home)
        {
            Assert.IsTrue(home.TryFindInteractable(out Bed bed), "침대가 없다");
            Assert.IsTrue(home.TryFindInteractable(out CraftTable table), "작업대가 없다");
            Assert.IsTrue(home.TryFindInteractable(out Bookshelf shelf), "책장이 없다");
            Assert.IsTrue(home.TryFindInteractable(out WorkBoard board), "일꾼 게시판이 없다");
            Assert.IsTrue(home.TryFindInteractable(out Stove stove), "화덕이 없다");
            return new Interactable[] { bed, table, shelf, board, stove };
        }

        private static Tilemap Layer(Region region, string name)
        {
            Transform layer = region.transform.Find(GridPath + name);
            Assert.IsNotNull(layer, "층이 없다: " + name);
            return layer.GetComponent<Tilemap>();
        }

        private static Vector3Int ToCell(Vector2Int cell)
        {
            return new Vector3Int(cell.x, cell.y, 0);
        }

        private static string Describe(Rect rect)
        {
            return "(x " + rect.xMin.ToString("0.000") + "–" + rect.xMax.ToString("0.000") + ", y " + rect.yMin.ToString("0.000") + "–" + rect.yMax.ToString("0.000") + ")";
        }
    }
}
