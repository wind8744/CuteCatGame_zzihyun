#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 새 그림의 타일을 시트(ATL_Tiles, 가장자리를 늘려 붙인 한 장)에서 Bilinear 로 깔았을 때 칸 사이에 이음매가 없다 (M10b S2, S4).
    /// 마을의 바닥 타일(풀은 변형 셋을 섞어)을 넓게 깔고, 게임의 확대 비율과 반 픽셀 어긋난 카메라에서 바탕색만 바꿔 두 번 그린다.
    /// 칸 사이로 바탕이 비치면 두 그림이 다르다. 무늬가 칸 끝까지 닿는 그림이라 칸 안쪽 색과 견주지 않는다.
    /// 집 안의 마루(변형 셋)와 북쪽 벽면(변형 둘)도 같은 길로 보고 (M10g S4), 벽면의 줄이 마루 위에 얹힌 방의 모양도 본다.
    /// </summary>
    public sealed class PaintedSeamTests : SceneTestBase
    {
        private const string VillageFolder = "Assets/_Project/Art/Painted/Village/";
        private const string AtlasPrefix = "ATL_";
        private const int RigWidth = 400;
        private const int RigHeight = 300;
        private const int AreaWidth = 12;
        private const int AreaHeight = 10;

        // 풀과 마루는 변형 셋 (_B, _C), 집의 벽면은 둘 (_B) 을 칸마다 번갈아 깐다. 변형끼리 붙은 경계도 본다.
        private const string GrassPrefix = "Grass";
        private const string HomeFloorName = "HomeFloor";
        private const string HomeWallName = "HomeWall";
        private static readonly string[] ThreeVariants = { string.Empty, "_B", "_C" };
        private static readonly string[] TwoVariants = { string.Empty, "_B" };
        private static readonly string[] OneVariant = { string.Empty };

        // 방의 모양으로 깔 때 벽면이 놓이는 줄 (그 아래는 마루).
        private const int WallRow = AreaHeight / 2;

        // 집 프리팹의 방: 벽의 윗면 띠는 벽 칸의 안쪽 0.3 칸이고, 북쪽은 격자 밖의 줄의 반까지 (벽면의 윗장과 윗면) 올라간다 (Art/Pipeline/make_home.py 의 TOP, WALL_FACE).
        // 그 안은 층이 달라도 (마루와 벽면은 바닥 층, 띠와 윗장과 문턱은 가장자리 층) 빈틈없이 칠해져 있어야 한다. 바깥 변은 한 겹 (EdgeSkin) 을 빼고 본다.
        private const string PrefabFolder = "Assets/_Project/Prefabs/Environment/";
        private const string GroundLayerPath = "Grid/Ground";
        private const float RoomBand = 0.3f;
        private const float RoomTopAboveGrid = 0.5f;
        private const float EdgeSkin = 0.03f;

        // 방에서 층이 만나는 곳들 (칸의 좌표. x 가 음수면 동쪽 끝에서 센다): 북서 구석, 문턱, 북동 구석, 남동 구석.
        private static readonly Vector2[] RoomSpots = { new Vector2(1.2f, 6.4f), new Vector2(4.5f, 1.6f), new Vector2(-1.2f, 6.4f), new Vector2(-1.2f, 1.6f) };

        // 한 칸의 픽셀 수. 지금 카메라는 세로 7.5칸을 보인다 (M10d): SE 가로 750 px 은 100 (그림과 1:1), 1170 px 은 156, 1290 px 은 172, 4:3 의 1536 px 은 205 다.
        // 68 과 117 은 세로 11칸을 보이던 때의 값이다 (750–1290 px). 줄여 그리는 쪽의 이음은 그 둘이 본다 (지금 기기에는 없는 배율이다).
        private static readonly float[] PixelsPerUnit = { 68f, 100f, 117f, 156f, 172f, 205f };

        // 카메라가 픽셀 격자에 맞지 않게 놓이는 경우 (따라가는 카메라는 아무 데나 선다).
        private static readonly Vector2[] CameraOffsets = { Vector2.zero, new Vector2(0.13f, 0.29f), new Vector2(0.37f, 0.071f) };

        // 두 바탕. 어느 채널이든 크게 다르다.
        private static readonly Color FirstBackground = new Color(1f, 0f, 1f, 1f);
        private static readonly Color SecondBackground = new Color(0f, 1f, 0f, 1f);

        // 같은 색으로 보는 채널 차이. 같은 장면을 두 번 그린 것이라 0 이어야 하고, 여유만 둔다.
        private const int Tolerance = 2;

        private RenderRig _rig;

        [SetUp]
        public void SetUpRig()
        {
            RenderRig.Require();
            _rig = new RenderRig(RigWidth, RigHeight, 1f, Vector2.zero, FirstBackground);
        }

        [TearDown]
        public void TearDownRig()
        {
            _rig?.Dispose();
            _rig = null;
        }

        [UnityTest]
        public IEnumerator VillageTiles_AtGameZoomsAndOffsets_HaveNoSeams(
            [Values("GrassSpring", "GrassWinter", "Path", "Water", "Soil", "SoilTilled", HomeFloorName, HomeWallName)] string tileName)
        {
            Tile[] tiles = LoadVariants(tileName);
            Tilemap tilemap = CreateTilemap();
            for (int y = 0; y < AreaHeight; y++)
            {
                for (int x = 0; x < AreaWidth; x++)
                {
                    tilemap.SetTile(new Vector3Int(x, y, 0), tiles[(x + 2 * y) % tiles.Length]);
                }
            }

            yield return null;
            StringAssert.StartsWith(AtlasPrefix, tiles[0].sprite.texture.name, "타일은 시트(ATL_)에서 자른 스프라이트여야 한다: " + tileName);
            AssertNoSeams(tileName);
        }

        [UnityTest]
        public IEnumerator HomeRoom_WallRowOverFloor_HasNoSeams()
        {
            // 방의 모양: 마루 위에 벽면의 줄 하나. 걸레받이와 마루가 만나는 줄에서 바탕이 비치지 않는다. 벽면 위의 줄은 마루로 덮어 그 경계도 본다.
            Tile[] floors = LoadVariants(HomeFloorName);
            Tile[] walls = LoadVariants(HomeWallName);
            Tilemap tilemap = CreateTilemap();
            for (int y = 0; y < AreaHeight; y++)
            {
                for (int x = 0; x < AreaWidth; x++)
                {
                    Tile[] row = y == WallRow ? walls : floors;
                    tilemap.SetTile(new Vector3Int(x, y, 0), row[(x + 2 * y) % row.Length]);
                }
            }

            yield return null;
            AssertNoSeams("HomeRoom");
        }

        [UnityTest]
        public IEnumerator HomePrefabs_RoomInterior_HasNoGapsBetweenLayers([Values("P_Region_Home", "P_Region_HomeLarge")] string prefabName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + prefabName + ".prefab");
            Assert.IsNotNull(prefab, "프리팹이 없다: " + prefabName);
            GameObject home = _rig.Own(Object.Instantiate(prefab));
            Tilemap terrain = home.transform.Find(GroundLayerPath).GetComponent<Tilemap>();
            terrain.CompressBounds();
            BoundsInt grid = terrain.cellBounds;
            Rect room = Rect.MinMaxRect(
                grid.xMin + 1f - RoomBand + EdgeSkin,
                grid.yMin + 1f - RoomBand + EdgeSkin,
                grid.xMax - 1f + RoomBand - EdgeSkin,
                grid.yMax + RoomTopAboveGrid - EdgeSkin);
            yield return null;

            int compared = 0;
            foreach (Vector2 spot in RoomSpots)
            {
                var center = new Vector2(spot.x < 0f ? grid.xMax + spot.x : spot.x, spot.y);
                foreach (float pixelsPerUnit in PixelsPerUnit)
                {
                    foreach (Vector2 offset in CameraOffsets)
                    {
                        _rig.Zoom(RigHeight / (2f * pixelsPerUnit));
                        _rig.MoveTo(center + offset);
                        _rig.SetBackground(FirstBackground);
                        Color32[] first = _rig.Render();
                        _rig.SetBackground(SecondBackground);
                        Color32[] second = _rig.Render();
                        for (int i = 0; i < first.Length; i++)
                        {
                            int px = i % RigWidth;
                            int py = i / RigWidth;
                            Vector2 world = _rig.ToWorld(px, py);
                            if (!room.Contains(world))
                            {
                                continue;
                            }

                            compared++;
                            if (Differs(first[i], second[i]))
                            {
                                Assert.Fail(prefabName + " 의 방 안에서 바탕이 비친다 (@" + pixelsPerUnit + "px/unit, 가운데 " + (center + offset) + "): 월드 " + world + " 의 색 " + first[i] + " / " + second[i]);
                            }
                        }
                    }
                }
            }

            Assert.Greater(compared, RigWidth * RigHeight, "방 안의 픽셀을 거의 보지 못했다");
        }

        // 그 이름의 타일과 변형들. 없으면 실패한다.
        private static Tile[] LoadVariants(string tileName)
        {
            string[] suffixes = tileName.StartsWith(GrassPrefix, System.StringComparison.Ordinal) || tileName == HomeFloorName
                ? ThreeVariants
                : tileName == HomeWallName ? TwoVariants : OneVariant;
            var tiles = new Tile[suffixes.Length];
            for (int i = 0; i < suffixes.Length; i++)
            {
                string name = tileName + suffixes[i];
                tiles[i] = AssetDatabase.LoadAssetAtPath<Tile>(VillageFolder + "TILE_" + name + ".asset");
                Assert.IsNotNull(tiles[i], "타일이 없다. CatGames/Setup/Build Painted Art 를 돌렸는지 본다: " + name);
            }

            return tiles;
        }

        // 게임의 확대 비율과 어긋난 카메라마다 바탕색만 바꿔 두 번 그려 견준다.
        private void AssertNoSeams(string context)
        {
            foreach (float pixelsPerUnit in PixelsPerUnit)
            {
                foreach (Vector2 offset in CameraOffsets)
                {
                    _rig.Zoom(RigHeight / (2f * pixelsPerUnit));
                    _rig.MoveTo(new Vector2(AreaWidth * 0.5f, AreaHeight * 0.5f) + offset);
                    _rig.SetBackground(FirstBackground);
                    Color32[] first = _rig.Render();
                    _rig.SetBackground(SecondBackground);
                    Color32[] second = _rig.Render();
                    AssertSame(first, second, context + " @" + pixelsPerUnit + "px/unit, offset " + offset);
                }
            }
        }

        private Tilemap CreateTilemap()
        {
            var gridObject = _rig.Own(new GameObject("Grid"));
            gridObject.AddComponent<Grid>();
            var tilemapObject = new GameObject("Ground");
            tilemapObject.transform.SetParent(gridObject.transform, false);
            var tilemap = tilemapObject.AddComponent<Tilemap>();
            tilemapObject.AddComponent<TilemapRenderer>();
            return tilemap;
        }

        private void AssertSame(Color32[] first, Color32[] second, string context)
        {
            for (int i = 0; i < first.Length; i++)
            {
                if (Differs(first[i], second[i]))
                {
                    int px = i % RigWidth;
                    int py = i / RigWidth;
                    Assert.Fail("칸 사이로 바탕이 비친다 (" + context + "): 픽셀 (" + px + ", " + py + ") 월드 " + _rig.ToWorld(px, py) + " 의 색 " + first[i] + " / " + second[i]);
                }
            }
        }

        private static bool Differs(Color32 a, Color32 b)
        {
            return Mathf.Abs(a.r - b.r) > Tolerance || Mathf.Abs(a.g - b.g) > Tolerance || Mathf.Abs(a.b - b.b) > Tolerance;
        }
    }
}
#endif
