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
    /// 새 그림의 타일을 시트(ATL_Tiles, 가장자리를 늘려 붙인 한 장)에서 Bilinear 로 깔았을 때 칸 사이에 이음매가 없다 (M10b S2).
    /// 시안 타일(납작한 색, 가장자리 근처에 무늬가 없다)을 넓게 깔고, 게임의 확대 비율과 반 픽셀 어긋난 카메라에서 칸의 경계 픽셀이
    /// 칸 안쪽의 색과 같은지 본다. 이음매가 있으면 바탕색(자홍)이나 이웃 그림의 색이 경계에 섞인다.
    /// </summary>
    public sealed class PaintedSeamTests : SceneTestBase
    {
        private const string TrialFolder = "Assets/_Project/Art/Painted/Trial/";
        private const string AtlasPrefix = "ATL_";
        private const int RigWidth = 400;
        private const int RigHeight = 300;
        private const int AreaWidth = 12;
        private const int AreaHeight = 10;

        // 가로로 든 iPhone 에서 카메라가 세로 11칸을 보일 때 한 칸의 픽셀 수 (750–1290 px). 100 은 그림과 1:1 이다.
        private static readonly float[] PixelsPerUnit = { 68f, 100f, 117f };

        // 카메라가 픽셀 격자에 맞지 않게 놓이는 경우 (따라가는 카메라는 아무 데나 선다).
        private static readonly Vector2[] CameraOffsets = { Vector2.zero, new Vector2(0.13f, 0.29f), new Vector2(0.37f, 0.071f) };

        // 경계에서 이만큼(유닛) 안의 픽셀을 본다. 시안 타일의 무늬는 가장자리에서 0.2 유닛 넘게 떨어져 있다.
        private const float EdgeBand = 0.04f;

        // 칸 안쪽 기준 픽셀의 자리 (칸의 왼쪽 아래에서).
        private const float ReferenceInset = 0.1f;

        // 같은 색으로 보는 채널 차이. 압축(BC/ASTC)의 블록 오차는 납작한 색에서 이보다 작다.
        private const int Tolerance = 8;

        private static readonly Color Background = new Color(1f, 0f, 1f, 1f);

        private RenderRig _rig;

        [SetUp]
        public void SetUpRig()
        {
            RenderRig.Require();
            _rig = new RenderRig(RigWidth, RigHeight, 1f, Vector2.zero, Background);
        }

        [TearDown]
        public void TearDownRig()
        {
            _rig?.Dispose();
            _rig = null;
        }

        [UnityTest]
        public IEnumerator TrialTiles_AtGameZoomsAndOffsets_HaveNoSeams([Values("TILE_TrialMeadow", "TILE_TrialSand", "TILE_TrialPond")] string tileName)
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(TrialFolder + tileName + ".asset");
            Assert.IsNotNull(tile, "시안 타일이 없다. CatGames/Setup/Build Painted Art 를 돌렸는지 본다: " + tileName);
            Tilemap tilemap = CreateTilemap();
            for (int y = 0; y < AreaHeight; y++)
            {
                for (int x = 0; x < AreaWidth; x++)
                {
                    tilemap.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }

            yield return null;
            StringAssert.StartsWith(AtlasPrefix, tile.sprite.texture.name, "타일은 시트(ATL_)에서 자른 스프라이트여야 한다: " + tileName);

            foreach (float pixelsPerUnit in PixelsPerUnit)
            {
                foreach (Vector2 offset in CameraOffsets)
                {
                    _rig.Zoom(RigHeight / (2f * pixelsPerUnit));
                    _rig.MoveTo(new Vector2(AreaWidth * 0.5f, AreaHeight * 0.5f) + offset);
                    Color32[] pixels = _rig.Render();
                    AssertNoSeam(pixels, tileName + " @" + pixelsPerUnit + "px/unit, offset " + offset);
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

        private void AssertNoSeam(Color32[] pixels, string context)
        {
            for (int py = 0; py < RigHeight; py++)
            {
                for (int px = 0; px < RigWidth; px++)
                {
                    Vector2 world = _rig.ToWorld(px, py);
                    if (!IsNearEdge(world.x) && !IsNearEdge(world.y))
                    {
                        continue;
                    }

                    // 기준 픽셀이 화면 밖이면(화면 가장자리의 칸) 그 픽셀은 건너뛴다.
                    Vector2Int reference = _rig.ToPixel(new Vector2(Mathf.Floor(world.x) + ReferenceInset, Mathf.Floor(world.y) + ReferenceInset));
                    if (reference.x < 0 || reference.y < 0 || reference.x >= RigWidth || reference.y >= RigHeight)
                    {
                        continue;
                    }

                    Color32 expected = pixels[reference.y * RigWidth + reference.x];
                    Color32 actual = pixels[py * RigWidth + px];
                    if (Differs(expected, actual))
                    {
                        Assert.Fail("칸 경계에 이음매가 있다 (" + context + "): 픽셀 (" + px + ", " + py + ") 월드 " + world + " 의 색 " + actual + ", 칸 안쪽 " + expected);
                    }
                }
            }
        }

        private static bool IsNearEdge(float coordinate)
        {
            float fraction = coordinate - Mathf.Floor(coordinate);
            return fraction < EdgeBand || fraction > 1f - EdgeBand;
        }

        private static bool Differs(Color32 a, Color32 b)
        {
            return Mathf.Abs(a.r - b.r) > Tolerance || Mathf.Abs(a.g - b.g) > Tolerance || Mathf.Abs(a.b - b.b) > Tolerance;
        }
    }
}
#endif
