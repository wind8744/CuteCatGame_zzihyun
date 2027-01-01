using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 키 큰 그림의 앞뒤 (M10b S2). 같은 정렬 순서 안에서는 발바닥(피벗)의 y 가 작은 것이 앞에 그려진다.
    /// 프로젝트의 2D 렌더러(정렬 축 0,1,0)로 실제로 그려 겹친 곳의 색을 본다.
    /// 스프라이트는 Sort Point 를 Pivot 으로, 키 큰 그림을 담는 타일맵은 Individual 모드로 둔다.
    /// </summary>
    public sealed class PaintedSortTests : SceneTestBase
    {
        private const int PixelsPerUnit = 100;
        private const int RigSize = 200;
        private const float RigOrthographicSize = 2f;
        private const int SortingOrder = 9;

        // 고양이는 몸이 약 1.5칸, 나무는 2.5칸이다. 둘 다 발바닥(아래 가운데)이 피벗이다.
        private const int CatWidthPixels = 100;
        private const int CatHeightPixels = 150;
        private const int TreeWidthPixels = 100;
        private const int TreeHeightPixels = 250;

        // 발바닥이 나무보다 조금 위(뒤)거나 조금 아래(앞)인 거리. 고양이의 가운데는 나무의 가운데보다 낮아서
        // 가운데(Center)로 정렬하면 이 경우에 고양이가 앞에 나온다. 피벗으로 정렬해야 뒤로 간다.
        private const float NearOffset = 0.3f;

        // 뿌리의 발이 나무의 발보다 아래(앞)인 거리와, 그림이 튀어 오른 높이 (기쁨의 한 번 높이 0.22 보다 크다).
        private const float HopProbeFeet = 0.1f;
        private const float HopProbeHeight = 0.3f;

        // 빛이 없는 장면에서 그 색이 칠해졌는지 가르는 기준 (0..255).
        private const byte Threshold = 128;

        private static readonly Color32 CatColor = new Color32(255, 0, 0, 255);
        private static readonly Color32 TreeColor = new Color32(0, 255, 0, 255);

        // 침대의 자는 자리 (M10h): 집 안의 키 큰 타일은 발을 칸의 아랫변에 두고 (0.5 칸 내린다), 자는 자리의 묶음은 그 발보다 0.1 칸 앞에 선다.
        // 침대 앞 칸에 바짝 선 것의 발은 그 변에서 몸의 반지름 0.3 칸 아래다. 앞 칸에 선 것은 빨강도 초록도 아닌 노랑으로 가른다.
        private const float IndoorFeetDrop = -0.5f;
        private const float SleepSpotGap = 0.1f;
        private const float BodyRadius = 0.3f;
        private static readonly Color32 FrontColor = new Color32(255, 255, 0, 255);
        private static readonly Color Background = new Color(0f, 0f, 1f, 1f);
        private static readonly Vector2 FeetPivot = new Vector2(0.5f, 0f);

        private RenderRig _rig;

        [SetUp]
        public void SetUpRig()
        {
            RenderRig.Require();
            _rig = new RenderRig(RigSize, RigSize, RigOrthographicSize, new Vector2(0f, 1f), Background);
        }

        [TearDown]
        public void TearDownRig()
        {
            _rig?.Dispose();
            _rig = null;
        }

        [UnityTest]
        public IEnumerator Sprites_CatFeetJustAboveTree_TreeDrawnInFront()
        {
            CreateSprite("Tree", TreeWidthPixels, TreeHeightPixels, TreeColor, Vector2.zero);
            CreateSprite("Cat", CatWidthPixels, CatHeightPixels, CatColor, new Vector2(0f, NearOffset));
            yield return null;

            Color32[] pixels = _rig.Render();
            AssertColor(TreeColor, _rig.At(pixels, new Vector2(0f, 1f)), "고양이의 발이 나무의 발보다 위(뒤)면 나무가 고양이를 가린다");
        }

        [UnityTest]
        public IEnumerator Sprites_CatFeetJustBelowTree_CatDrawnInFront()
        {
            CreateSprite("Tree", TreeWidthPixels, TreeHeightPixels, TreeColor, Vector2.zero);
            CreateSprite("Cat", CatWidthPixels, CatHeightPixels, CatColor, new Vector2(0f, -NearOffset));
            yield return null;

            Color32[] pixels = _rig.Render();
            AssertColor(CatColor, _rig.At(pixels, new Vector2(0f, 0.5f)), "고양이의 발이 나무의 발보다 아래(앞)면 고양이가 나무를 가린다");
        }

        [UnityTest]
        public IEnumerator SortingGroupCat_HoppingAboveTreeFeet_StaysInFrontByRootFeet()
        {
            // 고양이(M10b S3)는 뿌리에 Sorting Group 을 두고 그림(자식)만 통통 튄다. 뿌리의 발은 나무보다 앞(아래)이고,
            // 튄 그림의 피벗은 나무의 발보다 위다. 그림의 피벗으로 정렬하면 뒤로 숨지만, 뿌리로 정렬하므로 앞에 남아야 한다.
            CreateSprite("Tree", TreeWidthPixels, TreeHeightPixels, TreeColor, Vector2.zero);
            var root = _rig.Own(new GameObject("Cat"));
            root.transform.position = new Vector2(0f, -HopProbeFeet);
            var group = root.AddComponent<SortingGroup>();
            group.sortingOrder = SortingOrder;
            var body = new GameObject("Sprite");
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, HopProbeHeight, 0f);
            var renderer = body.AddComponent<SpriteRenderer>();
            renderer.sprite = _rig.SolidSprite(CatWidthPixels, CatHeightPixels, CatColor, FeetPivot, PixelsPerUnit);
            renderer.sortingOrder = SortingOrder;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            yield return null;

            Color32[] pixels = _rig.Render();
            AssertColor(CatColor, _rig.At(pixels, new Vector2(0f, 1f)), "튄 고양이가 나무 뒤로 숨었다 (정렬이 뿌리가 아니라 튄 그림을 따랐다)");
        }

        [UnityTest]
        public IEnumerator IndividualTilemap_CatInRowAboveTree_TreeDrawnInFront()
        {
            // 칸 (0,0) 의 가운데는 (0.5, 0.5) 다. 고양이는 칸의 가운데에 서므로 윗줄이면 (0.5, 1.5).
            CreateTreeTilemap();
            CreateSprite("Cat", CatWidthPixels, CatHeightPixels, CatColor, new Vector2(0.5f, 1.5f));
            _rig.MoveTo(new Vector2(0.5f, 1.5f));
            yield return null;

            Color32[] pixels = _rig.Render();
            AssertColor(TreeColor, _rig.At(pixels, new Vector2(0.5f, 2f)), "윗줄의 고양이는 아랫줄의 키 큰 타일 뒤에 선다");
        }

        [UnityTest]
        public IEnumerator IndividualTilemap_CatInRowBelowTree_CatDrawnInFront()
        {
            CreateTreeTilemap();
            CreateSprite("Cat", CatWidthPixels, CatHeightPixels, CatColor, new Vector2(0.5f, -0.5f));
            _rig.MoveTo(new Vector2(0.5f, 0.5f));
            yield return null;

            Color32[] pixels = _rig.Render();
            AssertColor(CatColor, _rig.At(pixels, new Vector2(0.5f, 0.75f)), "아랫줄의 고양이는 윗줄의 키 큰 타일 앞에 선다");
        }

        [UnityTest]
        public IEnumerator SortingGroup_JustInFrontOfDroppedTileFeet_DrawnOverTileAndUnderFrontCell()
        {
            // 침대의 타일: 칸 (0,0) 에서 발을 칸의 아랫변 (0.5, 0) 으로 내렸다. 자는 자리의 묶음은 발이 (0.5, -0.1) 이고,
            // 그 안의 그림은 침대와 같은 자리 (0.5, 0) 에 놓인다: 그림의 피벗이 아니라 묶음의 발로 앞뒤가 정해져야 침대 위에 그려진다.
            Tilemap bed = CreateTreeTilemap();
            bed.SetTransformMatrix(Vector3Int.zero, Matrix4x4.Translate(new Vector3(0f, IndoorFeetDrop, 0f)));
            var spot = _rig.Own(new GameObject("SleepSpot"));
            spot.transform.position = new Vector2(0.5f, -SleepSpotGap);
            var group = spot.AddComponent<SortingGroup>();
            group.sortingOrder = SortingOrder;
            var picture = new GameObject("Cat");
            picture.transform.SetParent(spot.transform, false);
            picture.transform.localPosition = new Vector3(0f, SleepSpotGap, 0f);
            var renderer = picture.AddComponent<SpriteRenderer>();
            renderer.sprite = _rig.SolidSprite(CatWidthPixels, CatHeightPixels, CatColor, FeetPivot, PixelsPerUnit);
            renderer.sortingOrder = SortingOrder;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            _rig.MoveTo(new Vector2(0.5f, 0.5f));
            yield return null;

            Color32[] pixels = _rig.Render();
            AssertColor(CatColor, _rig.At(pixels, new Vector2(0.5f, 1f)), "자는 자리의 묶음이 침대의 타일 뒤에 그려졌다");

            // 침대 앞 칸의 윗변에 바짝 선 것 (발이 변에서 몸의 반지름 아래) 은 자는 자리보다 앞이다.
            CreateSprite("Front", CatWidthPixels, CatHeightPixels, FrontColor, new Vector2(0.5f, -BodyRadius));
            yield return null;

            pixels = _rig.Render();
            AssertColor(FrontColor, _rig.At(pixels, new Vector2(0.5f, 0.5f)), "침대 앞 칸에 선 것이 자는 자리 뒤로 갔다");
            AssertColor(CatColor, _rig.At(pixels, new Vector2(0.5f, 1.35f)), "앞 칸에 선 것의 키 위로는 자는 자리가 보여야 한다");
        }

        private void CreateSprite(string name, int width, int height, Color32 color, Vector2 position)
        {
            var spriteObject = _rig.Own(new GameObject(name));
            spriteObject.transform.position = position;
            var renderer = spriteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = _rig.SolidSprite(width, height, color, FeetPivot, PixelsPerUnit);
            renderer.sortingOrder = SortingOrder;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        // 나무 하나를 칸 (0,0) 에 둔 Individual 모드 타일맵. 타일의 그림은 칸 가운데에 발을 딛는다.
        private Tilemap CreateTreeTilemap()
        {
            var gridObject = _rig.Own(new GameObject("Grid"));
            gridObject.AddComponent<Grid>();
            var tilemapObject = new GameObject("Obstacles");
            tilemapObject.transform.SetParent(gridObject.transform, false);
            var tilemap = tilemapObject.AddComponent<Tilemap>();
            var renderer = tilemapObject.AddComponent<TilemapRenderer>();
            renderer.mode = TilemapRenderer.Mode.Individual;
            renderer.sortingOrder = SortingOrder;

            var tile = _rig.Own(ScriptableObject.CreateInstance<Tile>());
            tile.sprite = _rig.SolidSprite(TreeWidthPixels, TreeHeightPixels, TreeColor, FeetPivot, PixelsPerUnit);
            tilemap.SetTile(Vector3Int.zero, tile);
            return tilemap;
        }

        private static void AssertColor(Color32 expected, Color32 actual, string message)
        {
            Assert.AreEqual(expected.r > 0, actual.r > Threshold, message + " (색 " + actual + ")");
            Assert.AreEqual(expected.g > 0, actual.g > Threshold, message + " (색 " + actual + ")");
        }
    }
}
