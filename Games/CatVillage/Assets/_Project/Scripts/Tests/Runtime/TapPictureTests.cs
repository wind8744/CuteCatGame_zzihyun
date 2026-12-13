using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 탭은 칸이 아니라 보이는 그림 위에 떨어져도 그 대상을 고르는지 본다 (M10c R3). 좌판의 차양(뒤 칸), 주민의 머리(위 칸),
    /// 빈 풀밭은 그대로 걷기, 앞뒤로 겹치면 앞에 그려진 것. 탭은 화면 탭과 같은 경로(RequestTapAt)로 월드 점에 준다.
    /// </summary>
    public sealed class TapPictureTests : SceneTestBase
    {
        // 바깥 지역의 키 큰 그림 층 (PaintedRegions.TallLayerName).
        private const string TallLayerName = "PaintedTall";

        // 그림의 윗변에서 이만큼 안쪽(유닛)을 탭한다. 외곽을 딴 그물의 가장자리를 피하고 그림 안에 든다.
        private const float TopInset = 0.05f;

        // 차양은 좌판 그림의 윗변에서 이만큼 아래(유닛)다. 차양이 뒤 칸에 있다.
        private const float AwningInset = 0.2f;

        // 할당을 재는 탭을 되풀이하는 수.
        private const int MeasuredPicks = 8;

        // 아무것도 없는 풀밭 (OpenOnTapTests 의 것).
        private readonly Vector2Int _grass = new Vector2Int(4, 14);

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator TapSeedShopAwning_InCellBehind_OpensShopThatFrame()
        {
            yield return LoadGameFrozen();
            Region region = World.CurrentRegion;
            FindShop(region, out Vector2Int shopCell);
            Vector3 awning = AwningPoint(region, shopCell);
            Assert.AreNotEqual(shopCell, region.WorldToCell(awning), "전제: 차양이 좌판 뒤 칸에 있지 않다");
            Assert.IsFalse(region.TryGetInteractableAt(region.WorldToCell(awning), out _), "전제: 차양 칸에 다른 대상이 있다");

            Assert.IsTrue(Player.RequestTapAt(awning), "차양 탭이 받아들여지지 않았다");

            Assert.IsTrue(Shop.IsOpen, "좌판의 차양을 탭했는데 그 프레임에 가게 창이 뜨지 않았다");
            Assert.AreEqual(shopCell, region.PickTapCell(awning), "차양 탭이 좌판의 칸을 고르지 않았다");
            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator TapResidentHead_InCellAbove_Talks()
        {
            yield return LoadGameFrozen();
            Region region = World.CurrentRegion;
            Vector2Int mochiCell = ResidentCell(MochiId);
            Vector3 head = HeadPoint(MochiId);
            Assert.AreEqual(mochiCell + Vector2Int.up, region.WorldToCell(head), "전제: 주민의 머리가 위 칸까지 솟지 않았다");
            Assert.IsFalse(region.TryGetInteractableAt(mochiCell + Vector2Int.up, out _), "전제: 머리 칸에 다른 대상이 있다");

            Assert.IsTrue(Player.RequestTapAt(head), "머리 탭이 받아들여지지 않았다");

            Assert.IsTrue(DialoguePanel.IsOpen, "주민의 머리를 탭했는데 그 프레임에 대사 창이 뜨지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.TalkPoints, Residents.GetPoints(MochiId), "머리 탭으로 대화가 일어나지 않았다");
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator TapEmptyGrass_StillWalksThere()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Region region = World.CurrentRegion;
            Vector3 point = region.CellToWorld(_grass);
            Assert.AreEqual(_grass, region.PickTapCell(point), "빈 풀밭의 탭이 다른 칸을 골랐다");

            Assert.IsTrue(Player.RequestTapAt(point), "풀밭 탭이 받아들여지지 않았다");

            Assert.IsFalse(Shop.IsOpen || DialoguePanel.IsOpen, "빈 풀밭 탭이 창을 열었다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving && PlayerCell == _grass, "탭한 풀밭으로 걸어감");
        }

        [UnityTest]
        public IEnumerator TapOverlap_ResidentInFrontOfShop_PicksResident()
        {
            yield return LoadGameFrozen();
            Region region = World.CurrentRegion;
            FindShop(region, out Vector2Int shopCell);

            // 좌판 앞(아래) 칸의 주민. 머리가 좌판의 칸까지 솟아 그 위를 가린다.
            ResidentOf(MochiId).Place(region.CellToWorld(shopCell + Vector2Int.down), true);
            Vector3 head = HeadPoint(MochiId);
            Assert.AreEqual(shopCell, region.WorldToCell(head), "전제: 앞의 주민 머리가 좌판의 칸에 있지 않다");

            Assert.IsTrue(Player.RequestTapAt(head), "겹친 곳의 탭이 받아들여지지 않았다");

            Assert.IsTrue(DialoguePanel.IsOpen, "앞에 그려진 주민이 아니라 뒤의 좌판을 골랐다");
            Assert.IsFalse(Shop.IsOpen, "앞의 주민을 탭했는데 뒤의 가게가 열렸다");
            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator TapOverlap_ResidentBehindShop_PicksShop()
        {
            yield return LoadGameFrozen();
            Region region = World.CurrentRegion;
            FindShop(region, out Vector2Int shopCell);

            // 좌판 뒤(위) 칸의 주민. 그 몸이 좌판의 차양에 가린다.
            Vector2Int behind = shopCell + Vector2Int.up;
            ResidentOf(MochiId).Place(region.CellToWorld(behind), true);
            Vector3 body = ResidentArea(MochiId).center;
            Assert.AreEqual(behind, region.WorldToCell(body), "전제: 뒤의 주민 몸이 자기 칸에 있지 않다");
            Assert.IsTrue(Covers(PictureArea(region, shopCell), body), "전제: 좌판 그림이 뒤의 주민 몸을 가리지 않는다");

            Assert.IsTrue(Player.RequestTapAt(body), "겹친 곳의 탭이 받아들여지지 않았다");

            Assert.IsTrue(Shop.IsOpen, "앞에 그려진 좌판이 아니라 가려진 주민을 골랐다");
            Assert.IsFalse(DialoguePanel.IsOpen, "좌판에 가린 주민과 대화가 열렸다");
            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator PickTapCell_DoesNotAllocate()
        {
            yield return LoadGameFrozen();
            Region region = World.CurrentRegion;
            FindShop(region, out Vector2Int shopCell);
            Vector3 awning = AwningPoint(region, shopCell);
            Vector3 head = HeadPoint(MochiId);
            Vector3 grass = region.CellToWorld(_grass);

            TestDelegate picks = () =>
            {
                for (int i = 0; i < MeasuredPicks; i++)
                {
                    region.PickTapCell(awning);
                    region.PickTapCell(head);
                    region.PickTapCell(grass);
                }
            };

            // 첫 호출에만 생기는 할당을 빼고 잰다 (testing.md).
            picks();
            Assert.That(picks, Is.Not.AllocatingGCMemory());
        }

        private static void FindShop(Region region, out Vector2Int cell)
        {
            SeedShop shop = region.GetComponentInChildren<SeedShop>();
            Assert.IsNotNull(shop, "시작 지역에 씨앗 가게가 없다");
            cell = region.WorldToCell(shop.transform.position);
        }

        // 좌판 그림의 가로 가운데, 윗변에서 차양만큼 아래.
        private static Vector3 AwningPoint(Region region, Vector2Int shopCell)
        {
            Rect area = PictureArea(region, shopCell);
            return new Vector3(area.center.x, area.yMax - AwningInset, 0f);
        }

        // 주민 그림의 가로 가운데, 윗변 바로 아래 (머리).
        private Vector3 HeadPoint(string residentId)
        {
            Rect area = ResidentArea(residentId);
            return new Vector3(area.center.x, area.yMax - TopInset, 0f);
        }

        // 주민 그림이 보이는 월드 범위: 외곽을 딴 그물의 꼭짓점 (Renderer.bounds 는 투명한 캔버스 전체다).
        private Rect ResidentArea(string residentId)
        {
            SpriteRenderer renderer = ResidentOf(residentId).Picture;
            Assert.IsNotNull(renderer, "주민에게 그림이 없다");
            OutlineOf(renderer.sprite, out Vector2 min, out Vector2 max);
            if (renderer.flipX)
            {
                (min.x, max.x) = (-max.x, -min.x);
            }

            Vector3 a = renderer.transform.TransformPoint(min);
            Vector3 b = renderer.transform.TransformPoint(max);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        // 키 큰 그림 층에서 그 칸에 놓인 타일 그림의 월드 범위 (그 칸의 가운데가 피벗이고 변환이 없는 타일).
        private static Rect PictureArea(Region region, Vector2Int cell)
        {
            Tilemap tall = null;
            foreach (Tilemap tilemap in region.GetComponentsInChildren<Tilemap>())
            {
                if (tilemap.name == TallLayerName)
                {
                    tall = tilemap;
                }
            }

            Assert.IsNotNull(tall, "지역에 키 큰 그림 층이 없다");
            Sprite sprite = tall.GetSprite(new Vector3Int(cell.x, cell.y, 0));
            Assert.IsNotNull(sprite, "그 칸에 키 큰 그림이 없다: " + cell);
            Vector3 pivot = tall.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
            OutlineOf(sprite, out Vector2 min, out Vector2 max);
            return Rect.MinMaxRect(pivot.x + min.x, pivot.y + min.y, pivot.x + max.x, pivot.y + max.y);
        }

        // 그물의 꼭짓점이 차지하는 범위 (피벗 기준).
        private static void OutlineOf(Sprite sprite, out Vector2 min, out Vector2 max)
        {
            Vector2[] vertices = sprite.vertices;
            Assert.IsNotEmpty(vertices, "그림의 그물이 비었다");
            min = vertices[0];
            max = vertices[0];
            foreach (Vector2 vertex in vertices)
            {
                min = Vector2.Min(min, vertex);
                max = Vector2.Max(max, vertex);
            }
        }

        private static bool Covers(Rect area, Vector3 point)
        {
            return area.Contains(new Vector2(point.x, point.y));
        }
    }
}
