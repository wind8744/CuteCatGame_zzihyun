using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 낚시의 안내 둘이 안내의 판에 들어가는지와, 찌·느낌표·채집물의 그림이 그려지는 순서와 자리를 화면을 보지 않고 잡는다. 전부 [정지] 다.
    /// 글자는 EconomyLayoutTests 와 같은 방식으로 그 자리에서 다시 그려 잰다.
    /// </summary>
    public sealed class WildLayoutTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";

        // Notice 아래의 글자.
        private const string NoticeLabelPath = "Plate/Label";

        // 지역 프리팹의 Grid 아래에 있는 층의 경로 앞머리.
        private const string GridPathPrefix = "Grid/";

        // 빌더가 넣는 수 (PlaceholderWilds): 찌와 채집물의 정렬 순서, 느낌표가 찌 위로 뜨는 높이 (칸),
        // 0.6 칸의 고양이에 맞춘 작은 물건의 월드 배율 (M10b S4f).
        private const int WildSortingOrder = 4;
        private const float AlertOffsetY = 0.5f;
        private const float BobberScale = 0.6f;
        private const float AlertScale = 0.6f;
        private const float ForageScale = 0.5f;

        // 씬의 채집물 그림의 수 (Foraging/Spot0 ~ Spot3). 날 1 의 Village 에는 네 자리에 전부 난다 (명세 6.4절).
        private const int SpotRendererCount = 4;

        // 글자의 폭과 위치를 비교할 때 봐주는 오차.
        private const float LayoutTolerance = 0.5f;
        private const float PositionTolerance = 0.001f;

        // Farm: 물가(풀)와 물의 가장자리. Village: 자리 0 의 옆.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);
        private readonly Vector2Int _besideSpotZero = new Vector2Int(3, 19);

        [UnityTest]
        public IEnumerator Notice_CaughtText_FitsThePlate()
        {
            yield return LoadGameFrozen();

            Services.Get<EventBus>().Publish(new FishCaught());

            Assert.IsTrue(Notice.IsVisible, "물고기를 잡았는데 안내가 뜨지 않았다");
            Assert.AreEqual(CaughtText, Notice.Text);
            AssertNoticeTextFits();
        }

        [UnityTest]
        public IEnumerator Notice_EscapedText_FitsThePlate()
        {
            yield return LoadGameFrozen();

            Services.Get<EventBus>().Publish(new FishEscaped());

            Assert.IsTrue(Notice.IsVisible, "물고기를 놓쳤는데 안내가 뜨지 않았다");
            Assert.AreEqual(EscapedText, Notice.Text);
            AssertNoticeTextFits();
        }

        [UnityTest]
        public IEnumerator Bobber_AndAlert_SortBelowStandingThingsAndAboveCat()
        {
            yield return LoadWild(
                true, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            TilemapRenderer crops = LayerRenderer(FarmCropsLayerName);
            SpriteRenderer bobber = Bobber.GetComponent<SpriteRenderer>();
            SpriteRenderer alert = Alert.GetComponent<SpriteRenderer>();
            SpriteRenderer cat = CatSprite();
            SpriteRenderer resident = ResidentOf(MochiId).GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsNotNull(bobber, "찌에 SpriteRenderer 가 없다");
            Assert.IsNotNull(alert, "느낌표에 SpriteRenderer 가 없다");
            Assert.IsNotNull(resident, "주민에 SpriteRenderer 가 없다");

            // 정렬 층이 같아야 순서의 수를 견줄 수 있다.
            Assert.AreEqual(crops.sortingLayerID, bobber.sortingLayerID, "찌의 정렬 층이 작물 층과 다르다");
            Assert.AreEqual(crops.sortingLayerID, alert.sortingLayerID, "느낌표의 정렬 층이 작물 층과 다르다");
            Assert.AreEqual(crops.sortingLayerID, cat.sortingLayerID, "고양이의 정렬 층이 작물 층과 다르다");

            // 찌는 바닥에 놓인 것의 층이라 서 있는 것(작물, 주민)의 아래다. 느낌표는 고양이의 위다.
            Assert.AreEqual(WildSortingOrder, bobber.sortingOrder, "찌의 정렬 순서");
            Assert.AreEqual(cat.sortingOrder, crops.sortingOrder, "작물은 고양이와 한 정렬 순서다");
            Assert.Less(bobber.sortingOrder, resident.sortingOrder, "찌가 주민을 가린다");
            Assert.Greater(alert.sortingOrder, cat.sortingOrder, "느낌표가 고양이에 가린다");

            // 드리우고 입질이 오면 찌는 그 물 칸의 가운데, 느낌표는 그 위에 뜬다.
            Assert.IsTrue(UseCell(_waterEdge), "물 칸의 동작이 받아들여지지 않았다");
            StartBite();
            Assert.IsTrue(Bobber.activeInHierarchy, "입질 중인데 찌가 꺼져 있다");
            Assert.IsTrue(Alert.activeInHierarchy, "입질 중인데 느낌표가 꺼져 있다");
            Assert.IsNotNull(bobber.sprite, "찌에 그림이 없다");
            Assert.IsNotNull(alert.sprite, "느낌표에 그림이 없다");
            AssertSamePosition(World.CurrentRegion.CellToWorld(_waterEdge), Bobber.transform.position, "찌가 물 칸의 가운데에 있지 않다");
            AssertSamePosition(
                Bobber.transform.position + new Vector3(0f, AlertOffsetY, 0f), Alert.transform.position, "느낌표가 찌 위의 제자리에 있지 않다");
            AssertWorldScale(BobberScale, Bobber.transform, "찌");
            AssertWorldScale(AlertScale, Alert.transform, "느낌표");
        }

        [UnityTest]
        public IEnumerator ForageSprites_WhenShown_SortBelowCatsAndSitOnCellCenters()
        {
            yield return LoadWild(true, VillageRegionId, _besideSpotZero, SeededDay, SeededMinute, null);
            Region region = World.CurrentRegion;
            TilemapRenderer crops = LayerRenderer(FarmCropsLayerName);
            SpriteRenderer cat = CatSprite();
            SpriteRenderer resident = ResidentOf(MochiId).GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsNotNull(resident, "주민에 SpriteRenderer 가 없다");

            int shown = 0;
            for (int i = 0; i < SpotRendererCount; i++)
            {
                SpriteRenderer spot = SpotRenderer(i);
                Assert.IsNotNull(spot, "채집물의 그림에 SpriteRenderer 가 없다: " + i);
                Assert.AreEqual(WildSortingOrder, spot.sortingOrder, "채집물의 정렬 순서: " + i);
                Assert.AreEqual(crops.sortingLayerID, spot.sortingLayerID, "채집물의 정렬 층이 작물 층과 다르다: " + i);
                Assert.Less(spot.sortingOrder, crops.sortingOrder, "채집물이 아랫줄의 작물을 가린다: " + i);
                Assert.Less(spot.sortingOrder, resident.sortingOrder, "채집물이 주민을 가린다: " + i);
                Assert.Less(spot.sortingOrder, cat.sortingOrder, "채집물이 고양이를 가린다: " + i);
                if (!spot.gameObject.activeInHierarchy)
                {
                    continue;
                }

                // 켜진 그림은 채집 자리인 칸의 가운데에 있고 그 칸에 오늘 난 것을 그린다.
                shown++;
                Vector3 position = spot.transform.position;
                Vector2Int cell = region.WorldToCell(spot.bounds.center);

                // 땅에 난 모습을 따로 그린 것 (발이 피벗) 은 줄이지 않고 보이는 가운데를 칸의 가운데에 놓고, 나머지는 가방 아이콘을 줄여 놓는다.
                bool isGround = spot.sprite.pivot != spot.sprite.rect.size * 0.5f;
                if (isGround)
                {
                    position = spot.bounds.center;
                }

                AssertSamePosition(region.CellToWorld(cell), position, "채집물의 그림이 칸의 가운데에 있지 않다: " + cell);
                Assert.IsTrue(Wilds.TryFindForageSpot(region.Id, cell, out int _), "채집물의 그림이 채집 자리가 아닌 칸에 있다: " + cell);
                Assert.IsNotNull(Forage.GetItemAt(cell), "그림이 켜진 칸에 오늘 난 것이 없다: " + cell);
                Assert.IsNotNull(spot.sprite, "켜진 채집물에 그림이 없다: " + cell);
                AssertWorldScale(isGround ? 1f : ForageScale, spot.transform, "채집물 " + cell);
            }

            Assert.AreEqual(SpotRendererCount, shown, "전제: 날 1 의 Village 에는 네 자리에 전부 난다 (명세 6.4절)");
        }

        // 지금 지역의 그 층을 그리는 것. 없으면 실패한다.
        private TilemapRenderer LayerRenderer(string layerName)
        {
            Transform layer = World.CurrentRegion.transform.Find(GridPathPrefix + layerName);
            Assert.IsNotNull(layer, "지역에 층이 없다: " + layerName);
            Assert.IsTrue(layer.TryGetComponent(out TilemapRenderer layerRenderer), layerName + " 에 TilemapRenderer 가 없다");
            return layerRenderer;
        }

        private SpriteRenderer CatSprite()
        {
            SpriteRenderer cat = Player.GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsNotNull(cat, "고양이에 SpriteRenderer 가 없다");
            return cat;
        }

        // 떠 있는 안내의 글자가 한 줄로, 세로로 넘치지 않고 판의 폭 안에 들어가는지 본다.
        private void AssertNoticeTextFits()
        {
            Transform labelTransform = Notice.transform.Find(NoticeLabelPath);
            Assert.IsNotNull(labelTransform, NoticeName + " 아래에 없다: " + NoticeLabelPath);
            Assert.IsTrue(labelTransform.TryGetComponent(out TMP_Text label), NoticeName + "/" + NoticeLabelPath + " 에 글자가 없다");
            Assert.AreEqual(Notice.Text, label.text, "전제: 안내가 보이는 글자가 이 글자다");

            Canvas.ForceUpdateCanvases();
            label.ForceMeshUpdate();
            Assert.IsFalse(label.isTextOverflowing, NoticeName + " 의 글자가 세로로 넘친다: " + label.text);
            Assert.AreEqual(1, label.textInfo.lineCount, NoticeName + " 의 글자가 접혔다: " + label.text);
            Assert.LessOrEqual(
                label.GetPreferredValues().x, label.rectTransform.rect.width + LayoutTolerance, NoticeName + " 의 글자가 가로로 넘친다: " + label.text);
        }

        private static void AssertWorldScale(float expected, Transform target, string label)
        {
            Vector3 scale = target.lossyScale;
            Assert.AreEqual(expected, scale.x, PositionTolerance, label + "의 가로 배율");
            Assert.AreEqual(expected, scale.y, PositionTolerance, label + "의 세로 배율");
        }

        private static void AssertSamePosition(Vector3 expected, Vector3 actual, string message)
        {
            Assert.AreEqual(expected.x, actual.x, PositionTolerance, message + " (x)");
            Assert.AreEqual(expected.y, actual.y, PositionTolerance, message + " (y)");
        }
    }
}
