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
    /// </summary>
    public sealed class PaintedSeamTests : SceneTestBase
    {
        private const string VillageFolder = "Assets/_Project/Art/Painted/Village/";
        private const string AtlasPrefix = "ATL_";
        private const int RigWidth = 400;
        private const int RigHeight = 300;
        private const int AreaWidth = 12;
        private const int AreaHeight = 10;

        // 가로로 든 iPhone 에서 카메라가 세로 11칸을 보일 때 한 칸의 픽셀 수 (750–1290 px). 100 은 그림과 1:1 이다.
        private static readonly float[] PixelsPerUnit = { 68f, 100f, 117f };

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
            [Values("GrassSpring", "GrassWinter", "Path", "Water", "Soil", "SoilTilled")] string tileName)
        {
            // 풀은 변형 셋(_B, _C)을 칸마다 번갈아 깐다. 변형끼리 붙은 경계도 본다.
            string[] names = tileName.StartsWith("Grass", System.StringComparison.Ordinal)
                ? new[] { tileName, tileName + "_B", tileName + "_C" }
                : new[] { tileName };
            var tiles = new Tile[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                tiles[i] = AssetDatabase.LoadAssetAtPath<Tile>(VillageFolder + "TILE_" + names[i] + ".asset");
                Assert.IsNotNull(tiles[i], "타일이 없다. CatGames/Setup/Build Painted Art 를 돌렸는지 본다: " + names[i]);
            }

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
                    AssertSame(first, second, tileName + " @" + pixelsPerUnit + "px/unit, offset " + offset);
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
