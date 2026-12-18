using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 목장의 동물, 하트, 산출물이 그려지는 순서와 자리를 화면을 보지 않고 잡는다: 산출물은 작물의 위, 동물은 고양이의 아래, 하트는 고양이의 위고,
    /// 큰 동물은 한 칸에 선 채 그림만 커져 발이 칸의 아랫변에 닿는다. 전부 [정지] 다.
    /// </summary>
    public sealed class RanchLayoutTests : SceneTestBase
    {
        private const string DefaultSortingLayerName = "Default";

        // 지역 프리팹의 Grid 아래에 있는 층의 경로 앞머리.
        private const string GridPathPrefix = "Grid/";

        // 동물 오브젝트의 자식.
        private const string AnimalSpriteChildName = "Sprite";
        private const string AnimalHeartChildName = "Heart";

        // 빌더가 넣는 수 (PlaceholderRanch): 동물·산출물·하트의 정렬 순서, 하트의 가운데가 동물 그림의 윗변에서 뜨는 높이와 하트의 배율.
        private const int AnimalSortingOrder = 9;
        private const int ProductSortingOrder = 4;
        private const int HeartSortingOrder = 11;
        private const float HeartLift = 0.2f;
        private const float HeartScale = 0.6f;
        private const float HalfCell = 0.5f;

        private const int AnimalCount = 3;
        private const int FirstChicken = 0;
        private const int Cow = 2;

        // 그림의 배율(고양이를 0.7 칸으로 맞춘 M10b S4i 의 비율 0.4375 로 줄였다)과, 발이 칸의 아랫변에 닿게 옮긴 높이 ((배율 − 1) × 0.5 칸).
        private const float ChickenScale = 0.4375f;
        private const float CowScale = 0.65625f;
        private const float ChickenLift = -0.28125f;
        private const float CowLift = -0.171875f;

        // 땅에 놓인 산출물의 그림 (M11b S18). 가방 아이콘을 줄인 것이 아니라 땅에 놓이는 크기로 따로 그린 것이라 줄이지 않고 놓는다.
        private const string EggGroundSpriteName = "SPR_Produce_Egg";
        private const string MilkGroundSpriteName = "SPR_Produce_Milk";

        private const int StartDay = 2;
        private const float PositionTolerance = 0.001f;

        // 목장의 스폰 FromFarm. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _ranchSpawn = new Vector2Int(1, 7);

        [UnityTest]
        public IEnumerator RanchSprites_SortBetweenGroundAndCat()
        {
            yield return LoadRanch(true, _ranchSpawn, StartDay, null, null);
            TilemapRenderer crops = LayerRenderer(FarmCropsLayerName);
            SpriteRenderer cat = Player.GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsNotNull(cat, "고양이에 SpriteRenderer 가 없다");
            Assert.AreEqual(DefaultSortingLayerName, cat.sortingLayerName, "전제: 고양이의 정렬 층");
            Assert.AreEqual(DefaultSortingLayerName, crops.sortingLayerName, "전제: 작물 층의 정렬 층");

            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsTrue(AnimalObject(i).gameObject.activeInHierarchy, "전제: 열린 목장에 동물이 켜져 있다: " + i);
                SpriteRenderer animal = ChildRenderer(AnimalObject(i).transform, AnimalSpriteChildName);
                SpriteRenderer heart = ChildRenderer(AnimalObject(i).transform, AnimalHeartChildName);
                SpriteRenderer product = ProductObject(i).GetComponent<SpriteRenderer>();
                Assert.IsNotNull(product, "산출물에 SpriteRenderer 가 없다: " + i);

                // 정렬 층이 같아야 순서의 수를 견줄 수 있다.
                Assert.AreEqual(DefaultSortingLayerName, animal.sortingLayerName, "동물의 정렬 층: " + i);
                Assert.AreEqual(DefaultSortingLayerName, heart.sortingLayerName, "하트의 정렬 층: " + i);
                Assert.AreEqual(DefaultSortingLayerName, product.sortingLayerName, "산출물의 정렬 층: " + i);

                Assert.AreEqual(AnimalSortingOrder, animal.sortingOrder, "동물의 정렬 순서: " + i);
                Assert.AreEqual(ProductSortingOrder, product.sortingOrder, "산출물의 정렬 순서: " + i);
                Assert.AreEqual(HeartSortingOrder, heart.sortingOrder, "하트의 정렬 순서: " + i);

                // 산출물은 작물 층의 위, 동물의 아래. 동물과 고양이는 한 순서에서 발바닥의 y 로 앞뒤를 정하고(M10b S3), 하트는 고양이의 위다.
                Assert.Greater(product.sortingOrder, crops.sortingOrder, "산출물이 작물 층에 가린다: " + i);
                Assert.Less(product.sortingOrder, animal.sortingOrder, "산출물이 동물을 가린다: " + i);
                Assert.AreEqual(cat.sortingOrder, animal.sortingOrder, "동물과 고양이는 한 정렬 순서다: " + i);
                Assert.AreEqual(SpriteSortPoint.Pivot, animal.spriteSortPoint, "동물은 발바닥(피벗)으로 앞뒤를 정한다: " + i);
                Assert.Greater(heart.sortingOrder, cat.sortingOrder, "하트가 고양이에 가린다: " + i);

                // 하트는 동물 그림의 윗변에서 위로 뜬다. 동물마다 키가 달라 높이도 다르다.
                Assert.IsNotNull(heart.sprite, "하트에 그림이 없다: " + i);
                Vector3 heartOffset = heart.transform.localPosition;
                float animalScale = ChildRenderer(AnimalObject(i).transform, AnimalSpriteChildName).transform.localScale.y;
                Assert.AreEqual(0f, heartOffset.x, PositionTolerance, "하트가 동물의 가운데 위에 있지 않다 (x): " + i);
                Assert.AreEqual(animalScale - HalfCell + HeartLift, heartOffset.y, PositionTolerance, "하트가 뜨는 높이: " + i);
                Assert.AreEqual(HeartScale, heart.transform.localScale.y, PositionTolerance, "하트의 배율: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Cow_IsDrawnLargerAndStandsOnTheCellBottom()
        {
            yield return LoadRanch(true, _ranchSpawn, StartDay, null, null);
            Region region = World.CurrentRegion;

            // 소는 한 칸짜리 대상이다. 오브젝트는 칸의 가운데에 있고 그림은 닭보다 크며, 배율만큼 줄어 발이 칸의 아랫변에 닿는다.
            AssertAnimalDrawn(region, Cow, CowScale, CowLift);
            AssertAnimalDrawn(region, FirstChicken, ChickenScale, ChickenLift);
        }

        [UnityTest]
        public IEnumerator Products_OnTheGround_AreDrawnSmallerThanTheirAnimals()
        {
            // 1일째에 셋 다 돌본 저장이라 2일째 아침에 알 둘과 우유가 놓여 있다.
            string tendedYesterday = PlayModeTestHelpers.RanchAnimalJson(StartDay - 1, 0, 0);
            yield return LoadRanch(
                true, _ranchSpawn, StartDay, null, PlayModeTestHelpers.RanchJson(tendedYesterday, tendedYesterday, tendedYesterday));
            Region region = World.CurrentRegion;
            for (int i = 0; i < AnimalCount; i++)
            {
                AnimalProduct product = ProductObject(i);
                Assert.IsTrue(product.gameObject.activeInHierarchy, "전제: 어제 돌본 동물의 산출물이 놓여 있다: " + i);

                // 산출물은 땅에 놓이는 제 그림으로, 줄이지 않고, 그림의 가운데가 제 칸의 가운데에 오게 놓인다. 제 동물보다 작게 그려진다 (알 < 닭, 우유 < 소).
                SpriteRenderer productSprite = product.GetComponent<SpriteRenderer>();
                Vector3 cellCenter = region.CellToWorld(RanchData.GetProductCell(i));
                Assert.AreEqual(i == Cow ? MilkGroundSpriteName : EggGroundSpriteName, productSprite.sprite.name, "산출물의 그림: " + i);
                Assert.AreEqual(cellCenter.x, productSprite.bounds.center.x, PositionTolerance, "산출물이 칸의 가운데에 있지 않다 (x): " + i);
                Assert.AreEqual(cellCenter.y, productSprite.bounds.center.y, PositionTolerance, "산출물이 칸의 가운데에 있지 않다 (y): " + i);
                Assert.AreEqual(Vector3.one, product.transform.lossyScale, "산출물의 그림을 줄이거나 늘렸다: " + i);

                SpriteRenderer animalSprite = ChildRenderer(AnimalObject(i).transform, AnimalSpriteChildName);
                Assert.Less(productSprite.bounds.size.y, animalSprite.bounds.size.y, "산출물이 동물보다 크다: " + i);
                Assert.Less(productSprite.bounds.size.x, animalSprite.bounds.size.x, "산출물이 동물보다 넓다: " + i);
            }
        }

        // 그 동물의 오브젝트가 제 칸의 가운데에 있고, 그림의 배율과 올린 높이가 기대와 같다.
        private void AssertAnimalDrawn(Region region, int index, float scale, float lift)
        {
            Animal animal = AnimalObject(index);
            Assert.IsTrue(animal.gameObject.activeInHierarchy, "전제: 열린 목장에 동물이 켜져 있다: " + index);
            Vector3 expected = region.CellToWorld(RanchData.GetAnimalCell(index));
            Assert.AreEqual(expected.x, animal.transform.position.x, PositionTolerance, "동물이 칸의 가운데에 있지 않다 (x): " + index);
            Assert.AreEqual(expected.y, animal.transform.position.y, PositionTolerance, "동물이 칸의 가운데에 있지 않다 (y): " + index);

            Transform sprite = ChildRenderer(animal.transform, AnimalSpriteChildName).transform;
            Assert.AreEqual(scale, sprite.localScale.x, PositionTolerance, "그림의 가로 배율: " + index);
            Assert.AreEqual(scale, sprite.localScale.y, PositionTolerance, "그림의 세로 배율: " + index);
            Assert.AreEqual(1f, sprite.localScale.z, PositionTolerance, "그림의 깊이 배율: " + index);
            Assert.AreEqual(0f, sprite.localPosition.x, PositionTolerance, "그림이 칸의 가운데에서 옆으로 밀렸다: " + index);
            Assert.AreEqual(lift, sprite.localPosition.y, PositionTolerance, "그림을 올린 높이: " + index);
        }

        // 지금 지역의 그 층을 그리는 것. 없으면 실패한다.
        private TilemapRenderer LayerRenderer(string layerName)
        {
            Transform layer = World.CurrentRegion.transform.Find(GridPathPrefix + layerName);
            Assert.IsNotNull(layer, "지역에 층이 없다: " + layerName);
            Assert.IsTrue(layer.TryGetComponent(out TilemapRenderer layerRenderer), layerName + " 에 TilemapRenderer 가 없다");
            return layerRenderer;
        }

        // 동물 오브젝트의 그 자식의 SpriteRenderer. 꺼져 있어도 찾는다. 없으면 실패한다.
        private static SpriteRenderer ChildRenderer(Transform animal, string childName)
        {
            Transform child = animal.Find(childName);
            Assert.IsNotNull(child, animal.name + " 아래에 없다: " + childName);
            Assert.IsTrue(child.TryGetComponent(out SpriteRenderer childRenderer), animal.name + "/" + childName + " 에 SpriteRenderer 가 없다");
            return childRenderer;
        }
    }
}
