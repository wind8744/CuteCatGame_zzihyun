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
    /// 동물은 고양이와 같은 배율의 화풍 그림이고 (M11c S20) 한 칸에 선 채 발이 칸의 아랫변에서 조금 위에 온다. 전부 [정지] 다.
    /// </summary>
    public sealed class RanchLayoutTests : SceneTestBase
    {
        private const string DefaultSortingLayerName = "Default";

        // 지역 프리팹의 Grid 아래에 있는 층의 경로 앞머리.
        private const string GridPathPrefix = "Grid/";

        // 동물 오브젝트의 자식.
        // 몸은 뿌리 → 틀(Body: 크기와 발의 자리) → 그림(Sprite: 숨·기쁨의 트윈이 걸린다) → 하트다 (M11c S21).
        // 크기와 자리는 트윈이 걸리지 않는 틀에서 잰다: 숨 쉬는 중에도 값이 흔들리지 않는다.
        private const string AnimalFrameChildName = "Body";
        private const string AnimalSpriteChildName = "Body/Sprite";
        private const string AnimalHeartChildName = "Body/Sprite/Heart";

        // 빌더가 넣는 수 (PlaceholderRanch): 동물·산출물·하트의 정렬 순서, 하트의 발이 동물의 머리 끝에서 뜨는 높이. 하트는 줄이지 않는다.
        private const int AnimalSortingOrder = 9;
        private const int ProductSortingOrder = 4;
        private const int HeartSortingOrder = 11;
        private const float HeartLift = 0.04f;
        private const float HalfCell = 0.5f;
        private const string HeartSpriteName = "SPR_Mark_Heart";

        private const int AnimalCount = 3;
        private const int FirstChicken = 0;
        private const int Cow = 2;

        // 그림의 배율 (고양이의 몸과 같다. 0.7 칸의 고양이를 맞춘 M10b S4i 의 0.4375), 발이 칸의 아랫변에서 올라온 높이, 종의 보이는 키 (칸. §9 181).
        private const float BodyScale = 0.4375f;
        private const float FeetLift = 0.25f;
        private const float ChickenHeight = 0.5f;
        private const float CowHeight = 0.95f;

        // 보이는 키의 허용 오차 (칸): 그림의 둘레 여백 (Tight 메시) 과 반올림.
        private const float HeightTolerance = 0.03f;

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

                // 산출물은 땅에 놓인 것이라 작물·동물의 아래. 동물과 고양이는 한 순서에서 발바닥의 y 로 앞뒤를 정하고(M10b S3), 하트는 고양이의 위다.
                Assert.Less(product.sortingOrder, crops.sortingOrder, "산출물이 아랫줄의 작물을 가린다: " + i);
                Assert.Less(product.sortingOrder, animal.sortingOrder, "산출물이 동물을 가린다: " + i);
                Assert.AreEqual(cat.sortingOrder, animal.sortingOrder, "동물과 고양이는 한 정렬 순서다: " + i);
                Assert.AreEqual(SpriteSortPoint.Pivot, animal.spriteSortPoint, "동물은 발바닥(피벗)으로 앞뒤를 정한다: " + i);
                Assert.Greater(heart.sortingOrder, cat.sortingOrder, "하트가 고양이에 가린다: " + i);

                // 하트는 동물의 머리 끝에서 조금 위에 발(피벗)을 둔다. 동물마다 키가 달라 높이도 다르다.
                // 키 큰 소의 하트는 칸의 윗변에서 멈춘다: 위 칸에 놓인 것(다른 소의 우유)을 덮지 않는다.
                Assert.IsNotNull(heart.sprite, "하트에 그림이 없다: " + i);
                Assert.AreEqual(HeartSpriteName, heart.sprite.name, "하트의 그림: " + i);
                // 하트는 그림의 자식이라 몸이 튀면 함께 튄다. 쉬는 자세의 자리 (그림이 틀과 겹칠 때) 로 잰다.
                Transform frame = AnimalObject(i).PictureFrame;
                Assert.AreSame(AnimalObject(i).transform.Find(AnimalFrameChildName), frame, "그림의 틀: " + i);
                Vector3 heartOffset = frame.TransformPoint(heart.transform.localPosition) - AnimalObject(i).transform.position;
                float height = i == Cow ? CowHeight : ChickenHeight;
                float head = RanchData.GetAnimal(i).HeadOffset * (AnimalObject(i).Body.Animator.IsFacingLeft ? -1f : 1f);
                Assert.AreEqual(head, heartOffset.x, PositionTolerance, "하트가 동물의 머리 위에 있지 않다 (x): " + i);
                Assert.AreEqual(
                    Mathf.Min(FeetLift - HalfCell + height + HeartLift, HalfCell), heartOffset.y, PositionTolerance, "하트가 뜨는 높이: " + i);
                Vector3 heartScale = Vector3.Scale(frame.lossyScale, heart.transform.localScale);
                Assert.AreEqual(1f, heartScale.x, PositionTolerance, "하트를 줄이거나 늘렸다 (가로): " + i);
                Assert.AreEqual(1f, heartScale.y, PositionTolerance, "하트를 줄이거나 늘렸다 (세로): " + i);
            }
        }

        [UnityTest]
        public IEnumerator Cow_IsDrawnLargerAndStandsOnTheCellBottom()
        {
            yield return LoadRanch(true, _ranchSpawn, StartDay, null, null);
            Region region = World.CurrentRegion;

            // 소는 한 칸짜리 대상이다. 오브젝트는 칸의 가운데에 있고 그림은 닭보다 크며, 둘 다 고양이와 같은 배율로 발이 칸의 아랫변에서 조금 위에 선다.
            AssertAnimalDrawn(region, Cow, CowHeight);
            AssertAnimalDrawn(region, FirstChicken, ChickenHeight);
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
                VisibleSpan(animalSprite, AnimalObject(i).PictureFrame, out float animalBottom, out float animalTop);
                VisibleSpan(productSprite, product.transform, out float productBottom, out float productTop);
                Assert.Less(productTop - productBottom, animalTop - animalBottom, "산출물이 동물보다 크다: " + i);
            }
        }

        // 그 동물의 오브젝트가 제 칸의 가운데에 있고, 그림이 고양이의 배율로 발을 제 높이에 두고, 보이는 키가 기대와 같다.
        private void AssertAnimalDrawn(Region region, int index, float height)
        {
            Animal animal = AnimalObject(index);
            Assert.IsTrue(animal.gameObject.activeInHierarchy, "전제: 열린 목장에 동물이 켜져 있다: " + index);
            Vector3 expected = region.CellToWorld(RanchData.GetAnimalCell(index));
            Assert.AreEqual(expected.x, animal.transform.position.x, PositionTolerance, "동물이 칸의 가운데에 있지 않다 (x): " + index);
            Assert.AreEqual(expected.y, animal.transform.position.y, PositionTolerance, "동물이 칸의 가운데에 있지 않다 (y): " + index);

            SpriteRenderer picture = ChildRenderer(animal.transform, AnimalSpriteChildName);
            Assert.AreSame(picture, animal.Picture, "동물의 그림: " + index);

            // 크기와 발의 자리는 틀이 갖는다 (그림에는 숨의 트윈이 걸려 있다).
            Transform sprite = animal.PictureFrame;
            Assert.AreSame(picture.transform.parent, sprite, "그림의 틀이 그림의 부모가 아니다: " + index);
            Assert.AreEqual(BodyScale, sprite.localScale.x, PositionTolerance, "그림의 가로 배율: " + index);
            Assert.AreEqual(BodyScale, sprite.localScale.y, PositionTolerance, "그림의 세로 배율: " + index);
            Assert.AreEqual(1f, sprite.localScale.z, PositionTolerance, "그림의 깊이 배율: " + index);
            Assert.AreEqual(0f, sprite.localPosition.x, PositionTolerance, "그림이 칸의 가운데에서 옆으로 밀렸다: " + index);
            Assert.AreEqual(FeetLift - HalfCell, sprite.localPosition.y, PositionTolerance, "발의 높이: " + index);

            // 볼 쪽은 애니메이터가 정한다 (그림은 모두 오른쪽을 보게 그렸다). 다른 누가 그림을 뒤집지 않는다.
            Assert.AreEqual(animal.Body.Animator.IsFacingLeft, picture.flipX, "그림의 뒤집기가 애니메이터의 보는 쪽과 다르다: " + index);

            // 그림의 발(피벗)에서 머리 끝까지가 종의 키다. 16 px 임시 그림이 아니다 (화풍의 배율).
            Assert.AreEqual(100f, picture.sprite.pixelsPerUnit, "화풍 그림의 배율이 아니다: " + index);
            VisibleSpan(picture, sprite, out float bottom, out float top);
            Assert.AreEqual(expected.y + FeetLift - HalfCell, bottom, HeightTolerance, "발이 제 높이에 있지 않다: " + index);
            Assert.AreEqual(height, top - bottom, HeightTolerance, "보이는 키: " + index);
        }

        // 그림의 보이는 범위의 아래와 위 (월드). 그림의 캔버스 (256²) 는 몸보다 훨씬 커서 bounds 로는 잴 수 없다. 몸을 감싼 메시 (Tight) 의 꼭짓점으로 잰다.
        // 동물은 쉬는 자세로 잰다: 꼭짓점을 그림이 아니라 틀의 자리·크기로 옮긴다 (그림은 숨 쉬며 늘었다 줄었다 한다).
        private static void VisibleSpan(SpriteRenderer picture, Transform frame, out float bottom, out float top)
        {
            Vector2[] vertices = picture.sprite.vertices;
            bottom = float.MaxValue;
            top = float.MinValue;
            for (int i = 0; i < vertices.Length; i++)
            {
                float y = frame.TransformPoint(vertices[i]).y;
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }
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
