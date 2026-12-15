using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 의뢰와 축사의 표와 그 검증, 임시 그림. 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// 축사의 산출물(달걀, 우유)의 표와 아이콘 둘, 의뢰 묶음의 표와 그 에셋(SO_Quest_Barn),
    /// 동물의 종과 자리의 표, 그 그림(동물 둘, 하트)과 에셋(SO_Animal_*, SO_RanchSettings_Main)이다. 아이템 에셋과 아이콘 파일은 PlaceholderFarming 이 만든다.
    /// </summary>
    internal static class PlaceholderRanch
    {
        internal const string SpritesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Sprites/Ranch";
        internal const string QuestAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_Quest_Barn.asset";
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_RanchSettings_Main.asset";
        internal const string HeartSpritePath = SpritesFolder + "/SPR_Ranch_Heart.png";

        /// <summary>게시판 창의 아이템 줄 수. 의뢰의 줄은 이보다 많을 수 없다.</summary>
        internal const int QuestRowCount = 4;

        /// <summary>Game 씬의 Ranch 아래에 두는 동물·산출물 오브젝트의 수. 자리의 표의 줄 수와 같아야 한다 (모든 단계의 동물을 합친 수).</summary>
        internal const int AnimalPoolSize = 8;

        /// <summary>넓히지 않은 축사의 단계. 이 단계의 동물은 처음부터 있다.</summary>
        internal const int BaseLevel = 0;

        // 정렬 순서: 동물은 주민과 같고(9), 산출물은 채집물과 같고(4), 하트는 고양이(10) 위다.
        internal const int AnimalSortingOrder = PaintedArtRules.CharacterSortingOrder;
        internal const int ProductSortingOrder = 4;
        internal const int HeartSortingOrder = 11;

        /// <summary>하트의 가운데가 동물 그림의 윗변(칸의 아랫변에서 배율만큼)에서 위로 뜨는 높이 (칸). Animal.Show 가 동물마다 놓는다.</summary>
        internal const float HeartLift = 0.2f;

        /// <summary>하트의 배율 (그림 한 장이 한 칸). 0.7 칸의 고양이 머리 위에 얹혀 보이는 크기다.</summary>
        internal const float HeartScale = 0.6f;

        private const string EggId = "Egg";
        private const string MilkId = "Milk";
        private const int EggSellPrice = 30;
        private const int MilkSellPrice = 80;
        private const string QuestId = "Barn";
        private const int QuestCoins = 500;
        private const string ItemAssetPrefix = "/SO_Item_";
        private const string ChickenId = "Chicken";
        private const string CowId = "Cow";

        // 축사를 넓힌 단계 (M11). 값은 PlaceholderExpansion 의 표에 있다.
        private const int FirstLevel = 1;
        private const int SecondLevel = 2;
        // 고양이를 줄이며(M10b S4e, S4i 에서 0.7 칸) 동물도 같은 비율(PaintedCats.BodyScale)로 줄였다. 전에는 닭 1, 소 1.5 칸이었다.
        // 소의 키는 고양이와 비슷하고 닭은 그 반쯤이다. 동물은 한 칸짜리 대상이라 한 칸을 넘지 않는다.
        private const float ChickenScale = 1f * PaintedCats.BodyScale;
        private const float CowScale = 1.5f * PaintedCats.BodyScale;
        private const float MinAnimalScale = 0.25f;
        private const float MaxAnimalScale = 1f;

        // 땅에 놓인 산출물의 배율 (M10b S4f). 그림은 가방 아이콘(16 px 한 칸)이라 그대로면 알이 닭보다 컸다.
        // 보이는 키는 알 약 0.2 칸(닭 0.28 칸보다 작다), 우유 약 0.35 칸(소 0.56 칸보다 작다). 주울 것이 눈에 띄게 너무 줄이지는 않는다.
        private const float EggScale = 0.25f;
        private const float MilkScale = 0.4f;
        private const float MinProductScale = 0.2f;

        // 다가가 동작해야 하는 칸의 줄. 카메라는 지도 끝에서 멈추므로 지도의 아래 끝 세 줄은 핫바의 판에, 위 끝 두 줄은 시계의 판에 가린다.
        // 지도가 화면보다 커서(M10b S4g) 가운데의 줄은 카메라가 따라와 가리지 않는다.
        internal const int MinRanchCellY = 3;
        internal const int TopCoveredRows = 2;

        // 동물과 산출물의 칸이 포털에서 떨어져 있어야 하는 칸 수 (가로·세로 칸 차이 가운데 큰 쪽). 주민의 것과 같다.
        private const int MinPortalDistance = 2;

        // 지도에 직접 적힌 풀의 글자.
        private const char GrassSymbol = 'g';
        private const string AssetExtension = ".asset";

        /// <summary>
        /// 축사의 산출물의 표: id, 출하해서 파는 값. 이 순서로 카탈로그의 끝에 붙는다.
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다.
        /// </summary>
        internal static ProductSpec[] CreateProducts()
        {
            return new[]
            {
                new ProductSpec(EggId, EggSellPrice),
                new ProductSpec(MilkId, MilkSellPrice),
            };
        }

        /// <summary>그 아이템이 축사의 산출물이면 true. id 가 없거나 모르는 id 면 false.</summary>
        internal static bool IsProduct(string itemId)
        {
            return FindProduct(CreateProducts(), itemId) != null;
        }

        /// <summary>그 산출물의 아이콘. 모르는 id 면 InvalidOperationException.</summary>
        internal static Color32[] PaintIcon(string itemId)
        {
            switch (itemId)
            {
                case EggId:
                    return PaintEggIcon();
                case MilkId:
                    return PaintMilkIcon();
                default:
                    throw Invalid("축사의 산출물이 아닌 아이템의 그림을 그릴 수 없다: " + itemId);
            }
        }

        /// <summary>
        /// 의뢰 묶음의 표: 달라는 아이템과 수량, 재화. 줄의 순서가 게시판 창의 줄 순서다.
        /// 아이템 id 는 저장 파일에 들어가므로 바꾸지 않는다.
        /// </summary>
        internal static QuestSpec CreateQuest()
        {
            return new QuestSpec(
                QuestId,
                new[] { "Catnip", "Carrot", "Minnow", "Clover" },
                new[] { 10, 10, 5, 5 },
                QuestCoins);
        }

        /// <summary>동물의 종의 표: id, 산출물, 그림의 배율, 산출물의 배율. id 는 에셋 이름에 들어간다.</summary>
        internal static AnimalSpec[] CreateAnimals()
        {
            return new[]
            {
                new AnimalSpec(ChickenId, EggId, ChickenScale, EggScale),
                new AnimalSpec(CowId, MilkId, CowScale, MilkScale),
            };
        }

        /// <summary>
        /// 자리의 표: 동물, 동물이 서는 칸, 산출물이 놓이는 칸 (목장 지역의 칸), 그 동물이 오는 축사의 단계 (0 은 처음부터).
        /// 이 순서가 동물의 번호이고 저장 순서다. 내보낸 뒤에는 순서를 바꾸지 않고 끝에만 붙인다. 단계는 번호를 따라 줄지 않는다.
        /// 축사 1 (M11): 닭 +1, 소 +1 (다섯 마리). 축사 2: 닭 +1, 소 +2 (여덟 마리). 닭은 축사 왼쪽 마당에 두 줄로 (x 5·8), 소는 오른쪽 풀밭에 모인다 (x 17·20).
        /// 뒷줄 닭의 달걀은 앞줄 닭의 머리 위 칸에 놓인다 (제 닭의 바로 아래다).
        /// </summary>
        internal static SpotSpec[] CreateSpots()
        {
            return new[]
            {
                new SpotSpec(ChickenId, new Vector2Int(5, 10), new Vector2Int(5, 9), BaseLevel),
                new SpotSpec(ChickenId, new Vector2Int(8, 10), new Vector2Int(8, 9), BaseLevel),
                new SpotSpec(CowId, new Vector2Int(17, 9), new Vector2Int(17, 8), BaseLevel),
                new SpotSpec(ChickenId, new Vector2Int(5, 12), new Vector2Int(5, 11), FirstLevel),
                new SpotSpec(CowId, new Vector2Int(20, 7), new Vector2Int(20, 6), FirstLevel),
                new SpotSpec(ChickenId, new Vector2Int(8, 12), new Vector2Int(8, 11), SecondLevel),
                new SpotSpec(CowId, new Vector2Int(17, 5), new Vector2Int(17, 4), SecondLevel),
                new SpotSpec(CowId, new Vector2Int(20, 5), new Vector2Int(20, 4), SecondLevel),
            };
        }

        /// <summary>자리의 표에서 가장 높은 단계. 축사를 넓히는 값의 수와 같아야 한다 (PlaceholderExpansion 이 견준다).</summary>
        internal static int FindMaxLevel()
        {
            SpotSpec[] spots = CreateSpots();
            int max = BaseLevel;
            for (int i = 0; i < spots.Length; i++)
            {
                max = Mathf.Max(max, spots[i].Level);
            }

            return max;
        }

        /// <summary>축사가 그 단계일 때 있는 동물의 수 (그 단계까지 온 자리의 수).</summary>
        internal static int CountSpotsAt(int level)
        {
            SpotSpec[] spots = CreateSpots();
            int count = 0;
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].Level <= level)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>축사가 그 단계일 때 그 산출물을 내는 동물의 수.</summary>
        internal static int CountSpotsAt(int level, string productId)
        {
            AnimalSpec[] animals = CreateAnimals();
            SpotSpec[] spots = CreateSpots();
            int count = 0;
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].Level <= level && animals[IndexOfAnimal(animals, spots[i].AnimalId)].ProductId == productId)
                {
                    count++;
                }
            }

            return count;
        }

        internal static string GetAnimalAssetPath(string animalId)
        {
            return PlaceholderWorldBuilder.DataFolder + "/SO_Animal_" + animalId + AssetExtension;
        }

        internal static string GetAnimalSpritePath(string animalId)
        {
            return SpritesFolder + "/SPR_Animal_" + animalId + ".png";
        }

        /// <summary>표가 서로, 그리고 농사와 낚시·채집의 표와 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] regions)
        {
            ProductSpec[] products = CreateProducts();
            AnimalSpec[] animals = CreateAnimals();

            ValidateProducts(products);
            ValidateQuest(CreateQuest(), products);
            ValidateAnimals(animals, products);
            ValidateSpots(CreateSpots(), animals, regions);
            ValidateMaps(regions);
            ValidateArt(products, animals);
        }

        /// <summary>그 종의 그림. 모르는 id 면 InvalidOperationException.</summary>
        internal static Color32[] PaintAnimal(string animalId)
        {
            switch (animalId)
            {
                case ChickenId:
                    return PaintChicken();
                case CowId:
                    return PaintCow();
                default:
                    throw Invalid("그림이 없는 동물이다: " + animalId);
            }
        }

        /// <summary>오늘 돌본 동물의 머리 위에 뜨는 하트.</summary>
        internal static Color32[] PaintHeart()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "................",
                "....ooo..ooo....",
                "...ohhhoohhho...",
                "...ohhhhhhhho...",
                "...ohhhhhhhho...",
                "....ohhhhhho....",
                ".....ohhhho.....",
                "......ohho......",
                ".......oo.......",
                "................",
                "................",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Ranch_Heart", rows, "oh",
                new[] { PlaceholderFarming.CreateOutlineColor(), new Color32(255, 130, 160, 255) });
        }

        /// <summary>동물 둘과 하트의 스프라이트를 만든다. 산출물의 아이콘 둘은 PlaceholderFarming.BuildArt 가 아이템의 아이콘으로 만든다.</summary>
        internal static void BuildArt()
        {
            AnimalSpec[] animals = CreateAnimals();
            for (int i = 0; i < animals.Length; i++)
            {
                PlaceholderArt.CreateSprite(GetAnimalSpritePath(animals[i].Id), PaintAnimal(animals[i].Id));
            }

            PlaceholderArt.CreateSprite(HeartSpritePath, PaintHeart());
        }

        /// <summary>
        /// 의뢰 묶음(SO_Quest_Barn), 동물의 종(SO_Animal_*), 목장의 자리(SO_RanchSettings_Main)의 에셋을 표의 값으로 다시 쓴다.
        /// 아이템 에셋과 동물의 그림이 먼저 있어야 한다.
        /// </summary>
        internal static void BuildDataAssets()
        {
            BuildQuestAsset();
            BuildRanchAssets();
        }

        private static void BuildQuestAsset()
        {
            QuestSpec spec = CreateQuest();
            var items = new List<Object>();
            for (int i = 0; i < spec.ItemIds.Length; i++)
            {
                items.Add(LoadRequiredAsset<ItemDefinition>(
                    PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + spec.ItemIds[i] + AssetExtension));
            }

            var quest = LoadOrCreateAsset<QuestDefinition>(QuestAssetPath);
            SetString(quest, "_id", spec.Id);
            SetObjectArray(quest, "_items", items);
            SetIntArray(quest, "_counts", spec.Counts);
            SetInt(quest, "_coins", spec.Coins);
        }

        private static void BuildRanchAssets()
        {
            AnimalSpec[] animals = CreateAnimals();
            var definitions = new AnimalDefinition[animals.Length];
            for (int i = 0; i < animals.Length; i++)
            {
                AnimalSpec spec = animals[i];
                var animal = LoadOrCreateAsset<AnimalDefinition>(GetAnimalAssetPath(spec.Id));
                SetString(animal, "_id", spec.Id);
                SetObject(animal, "_sprite", LoadRequiredAsset<Sprite>(GetAnimalSpritePath(spec.Id)));
                SetObject(
                    animal, "_product",
                    LoadRequiredAsset<ItemDefinition>(
                        PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + spec.ProductId + AssetExtension));
                SetFloat(animal, "_scale", spec.Scale);
                SetFloat(animal, "_productScale", spec.ProductScale);
                definitions[i] = animal;
            }

            SpotSpec[] spots = CreateSpots();
            var spotAnimals = new List<Object>();
            var animalCells = new List<Vector2Int>();
            var productCells = new List<Vector2Int>();
            var animalLevels = new int[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                spotAnimals.Add(definitions[IndexOfAnimal(animals, spots[i].AnimalId)]);
                animalCells.Add(spots[i].AnimalCell);
                productCells.Add(spots[i].ProductCell);
                animalLevels[i] = spots[i].Level;
            }

            var settings = LoadOrCreateAsset<RanchSettings>(SettingsAssetPath);
            SetString(settings, "_regionId", PlaceholderRegions.RanchId);
            SetObjectArray(settings, "_animals", spotAnimals);
            SetVector2IntArray(settings, "_animalCells", animalCells);
            SetVector2IntArray(settings, "_productCells", productCells);
            SetIntArray(settings, "_animalLevels", animalLevels);
        }

        // ------------------------------------------------------------------ 검증

        private static void ValidateProducts(ProductSpec[] products)
        {
            PlaceholderFarming.CropSpec[] crops = PlaceholderFarming.CreateCropSpecs();
            var ids = new HashSet<string>();
            for (int i = 0; i < products.Length; i++)
            {
                ProductSpec product = products[i];
                RequireAsciiId(product.Id, i);
                if (!ids.Add(product.Id))
                {
                    throw Invalid("산출물 id 가 겹친다: " + product.Id);
                }

                if (product.SellPrice < 1)
                {
                    throw Invalid("산출물의 파는 값이 1 보다 작다: " + product.Id + " = " + product.SellPrice);
                }

                // 아이콘을 그리는 갈래가 하나여야 한다: 작물의 색 표도, 물고기·채집물의 표도 아닌 여기의 그림이다.
                for (int cropIndex = 0; cropIndex < crops.Length; cropIndex++)
                {
                    if (crops[cropIndex].ProduceId == product.Id)
                    {
                        throw Invalid("산출물이 작물의 수확물이기도 하다: " + product.Id + " ← " + crops[cropIndex].Id);
                    }
                }

                if (PlaceholderWilds.IsWild(product.Id))
                {
                    throw Invalid("산출물이 물고기나 채집물이기도 하다: " + product.Id);
                }
            }
        }

        // 의뢰의 것은 완수 전에 얻을 수 있어야 한다: 아이템 표의 수확물이고 축사의 산출물이 아니다.
        private static void ValidateQuest(QuestSpec quest, ProductSpec[] products)
        {
            RequireAsciiId(quest.Id, 0);
            if (quest.ItemIds.Length != quest.Counts.Length)
            {
                throw Invalid("의뢰의 아이템과 수의 길이가 다르다: " + quest.ItemIds.Length + ", " + quest.Counts.Length);
            }

            if (quest.ItemIds.Length < 1 || quest.ItemIds.Length > QuestRowCount)
            {
                throw Invalid("의뢰의 줄이 1개 이상 " + QuestRowCount + "개 이하가 아니다: " + quest.ItemIds.Length);
            }

            if (quest.Coins < 0 || quest.Coins > PlaceholderFarming.MaxCoins)
            {
                throw Invalid("의뢰의 재화가 0 이상 " + PlaceholderFarming.MaxCoins + " 이하가 아니다: " + quest.Coins);
            }

            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();
            var ids = new HashSet<string>();
            for (int i = 0; i < quest.ItemIds.Length; i++)
            {
                string itemId = quest.ItemIds[i];
                PlaceholderFarming.ItemSpec item = FindItem(items, itemId);
                if (item == null)
                {
                    throw Invalid("의뢰의 아이템이 아이템 표에 없다: " + itemId);
                }

                if (item.Kind != ItemKind.Produce)
                {
                    throw Invalid("의뢰의 아이템이 수확물이 아니다: " + itemId + " (" + item.Kind + ")");
                }

                if (!ids.Add(itemId))
                {
                    throw Invalid("의뢰의 아이템이 겹친다: " + itemId);
                }

                if (quest.Counts[i] < 1)
                {
                    throw Invalid("의뢰의 수가 1 보다 작다: " + itemId + " = " + quest.Counts[i]);
                }

                if (FindProduct(products, itemId) != null)
                {
                    throw Invalid("의뢰의 아이템이 축사의 산출물이다 (완수 전에 얻을 수 없다): " + itemId);
                }
            }
        }

        // 동물의 종: 산출물은 축사의 산출물 표의 것이고, 그림은 한 칸에서 두 칸 사이의 크기다.
        private static void ValidateAnimals(AnimalSpec[] animals, ProductSpec[] products)
        {
            var ids = new HashSet<string>();
            for (int i = 0; i < animals.Length; i++)
            {
                AnimalSpec animal = animals[i];
                RequireAsciiId(animal.Id, i);
                if (!ids.Add(animal.Id))
                {
                    throw Invalid("동물 id 가 겹친다: " + animal.Id);
                }

                if (FindProduct(products, animal.ProductId) == null)
                {
                    throw Invalid("동물의 산출물이 산출물 표에 없다: " + animal.Id + " → " + animal.ProductId);
                }

                if (animal.Scale < MinAnimalScale || animal.Scale > MaxAnimalScale)
                {
                    throw Invalid(
                        "동물의 크기가 " + MinAnimalScale + " 이상 " + MaxAnimalScale + " 이하가 아니다: " + animal.Id + " = "
                        + animal.Scale);
                }

                // 산출물은 그 동물보다 작아야 한다 (같은 16 px 한 칸 그림이라 배율로 견준다).
                if (animal.ProductScale < MinProductScale || animal.ProductScale >= animal.Scale)
                {
                    throw Invalid(
                        "산출물의 크기가 " + MinProductScale + " 이상, 동물의 크기 미만이 아니다: " + animal.Id + " = "
                        + animal.ProductScale);
                }
            }
        }

        // 자리: 동물과 산출물은 목장의 지도에 직접 적힌 풀에 놓인다 (걸을 수 있는 칸이고 마커·길이 아니다).
        // 다가가 동작해야 하므로 UI 의 판에 가리지 않는 줄이어야 하고, 다가가다 지역이 바뀌지 않게 포털에서 떨어져 있어야 한다.
        internal static void ValidateSpots(SpotSpec[] spots, AnimalSpec[] animals, PlaceholderRegions.RegionSpec[] regions)
        {
            if (spots.Length != AnimalPoolSize)
            {
                throw Invalid("자리의 수가 동물 오브젝트의 수와 다르다: " + spots.Length + " != " + AnimalPoolSize);
            }

            PlaceholderRegions.RegionSpec ranch = FindRegion(regions, PlaceholderRegions.RanchId);
            if (ranch == null)
            {
                throw Invalid("목장 지역이 없다: " + PlaceholderRegions.RanchId);
            }

            if (ranch.IsIndoor)
            {
                throw Invalid("목장 지역이 실내다: " + ranch.Id);
            }

            List<Vector2Int> portals = FindPortalCells(ranch);
            WalkGrid grid = PlaceholderRegions.CreateWalkGrid(ranch);
            Vector2Int spawn = FindDefaultSpawnCell(ranch);
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();
            var used = new HashSet<Vector2Int>();
            for (int i = 0; i < spots.Length; i++)
            {
                SpotSpec spot = spots[i];
                if (IndexOfAnimal(animals, spot.AnimalId) < 0)
                {
                    throw Invalid("자리의 동물이 동물 표에 없다: 자리 " + i + " → " + spot.AnimalId);
                }

                // 단계: 첫 자리는 처음부터 있고, 번호를 따라 줄지 않고, 한 번에 한 단계만 오른다.
                // 줄면 있는 동물의 번호가 앞에서부터 이어지지 않고 (일꾼과 저장이 번호의 앞쪽만 센다), 건너뛰면 값을 치르고도 아무도 오지 않는 단계가 생긴다.
                int previousLevel = i == 0 ? BaseLevel : spots[i - 1].Level;
                if (spot.Level < previousLevel || spot.Level > previousLevel + 1)
                {
                    throw Invalid(
                        "자리의 단계가 앞 자리에서 줄거나 한 단계를 건너뛴다: 자리 " + i + " = " + spot.Level + ", 앞은 " + previousLevel);
                }

                int distance = Mathf.Max(
                    Mathf.Abs(spot.ProductCell.x - spot.AnimalCell.x), Mathf.Abs(spot.ProductCell.y - spot.AnimalCell.y));
                if (distance > 1)
                {
                    throw Invalid(
                        "산출물의 칸이 동물의 칸에서 1칸 안이 아니다: 자리 " + i + " = " + spot.AnimalCell + ", " + spot.ProductCell);
                }

                ValidateSpotCell(ranch, spot.AnimalCell, "동물의 칸 (자리 " + i + ")", portals, used);
                ValidateSpotCell(ranch, spot.ProductCell, "산출물의 칸 (자리 " + i + ")", portals, used);
                RequireReachable(pathfinder, grid, spawn, spot.AnimalCell, path);
                RequireReachable(pathfinder, grid, spawn, spot.ProductCell, path);
            }
        }

        private static void ValidateSpotCell(
            PlaceholderRegions.RegionSpec ranch, Vector2Int cell, string label, List<Vector2Int> portals,
            HashSet<Vector2Int> used)
        {
            if (!IsGrass(ranch, cell))
            {
                throw Invalid(label + "이 지도의 풀이 아니다: " + cell);
            }

            if (!used.Add(cell))
            {
                throw Invalid(label + "이 다른 자리의 칸과 겹친다: " + cell);
            }

            int maxCellY = ranch.Rows.Length - 1 - TopCoveredRows;
            if (cell.y < MinRanchCellY || cell.y > maxCellY)
            {
                throw Invalid(
                    label + "이 UI 에 가리는 줄에 있다 (y 는 " + MinRanchCellY + " 이상 " + maxCellY + " 이하): " + cell);
            }

            for (int i = 0; i < portals.Count; i++)
            {
                int distance = Mathf.Max(Mathf.Abs(cell.x - portals[i].x), Mathf.Abs(cell.y - portals[i].y));
                if (distance < MinPortalDistance)
                {
                    throw Invalid(label + "이 포털 " + portals[i] + " 에 너무 가깝다: " + cell);
                }
            }
        }

        private static void RequireReachable(
            GridPathfinder pathfinder, WalkGrid grid, Vector2Int from, Vector2Int to, List<Vector2Int> path)
        {
            if (from != to && !pathfinder.TryFindPath(grid, from, to, path))
            {
                throw Invalid("목장의 자리까지 기본 스폰에서 길이 없다: " + from + " -> " + to);
            }
        }

        // 지도: 목장에는 밭일·낚시·채집이 걸릴 것이 없다 (그래서 동물과 산출물 둘레의 동작은 언제나 그 대상이다).
        // 농장의 막힌 길 하나가 목장으로 가고, 목장의 포털 하나가 농장으로 돌아온다.
        private static void ValidateMaps(PlaceholderRegions.RegionSpec[] regions)
        {
            PlaceholderRegions.RegionSpec ranch = FindRegion(regions, PlaceholderRegions.RanchId);
            PlaceholderRegions.RegionSpec farm = FindRegion(regions, PlaceholderRegions.FarmId);
            if (ranch == null || farm == null)
            {
                throw Invalid("목장이나 농장 지역이 없다");
            }

            if (PlaceholderRegions.FindAllSoilCells(ranch).Count > 0)
            {
                throw Invalid("목장에 흙 칸이 있다: " + PlaceholderRegions.FindAllSoilCells(ranch)[0]);
            }

            if (PlaceholderRegions.FindWaterCells(ranch).Count > 0)
            {
                throw Invalid("목장에 물 칸이 있다: " + PlaceholderRegions.FindWaterCells(ranch)[0]);
            }

            PlaceholderWilds.SpotSpec[] forageSpots = PlaceholderWilds.CreateSpots();
            for (int i = 0; i < forageSpots.Length; i++)
            {
                if (forageSpots[i].RegionId == ranch.Id)
                {
                    throw Invalid("목장에 채집 자리가 있다: 자리 " + i + " = " + forageSpots[i].Cell);
                }
            }

            int gates = CountMarkersTo(farm, PlaceholderRegions.MarkerKind.Gate, ranch.Id);
            if (gates != 1)
            {
                throw Invalid("농장에서 목장으로 가는 막힌 길이 정확히 하나가 아니다: " + gates);
            }

            int portals = CountMarkersTo(ranch, PlaceholderRegions.MarkerKind.Portal, farm.Id);
            if (portals != 1)
            {
                throw Invalid("목장에서 농장으로 가는 포털이 정확히 하나가 아니다: " + portals);
            }
        }

        // 그림을 메모리에만 그려 본다. 같은 그림이 둘이면 화면에서 구분할 수 없다.
        // 게시판은 그것이 놓이는 벽, 그리고 같은 모양의 다른 대상(좌판, 출하 상자)과 달라야 한다.
        // 닫힌 문은 그 둘레의 풀, 나무, 울타리와 달라야 막힌 길로 보인다.
        private static void ValidateArt(ProductSpec[] products, AnimalSpec[] animals)
        {
            var names = new List<string>();
            var paintings = new List<Color32[]>();
            for (int i = 0; i < products.Length; i++)
            {
                names.Add("Icon_" + products[i].Id);
                paintings.Add(PaintIcon(products[i].Id));
            }

            names.Add("Tile_QuestBoard");
            paintings.Add(PlaceholderArt.PaintQuestBoard());
            names.Add("Tile_Wall");
            paintings.Add(PlaceholderArt.PaintWall());
            names.Add("Tile_ShopStall");
            paintings.Add(PlaceholderArt.PaintShopStall());
            names.Add("Tile_ShippingBin");
            paintings.Add(PlaceholderArt.PaintShippingBin());
            names.Add("Tile_GateClosed");
            paintings.Add(PlaceholderArt.PaintGateClosed());
            names.Add("Tile_Grass");
            paintings.Add(PlaceholderArt.PaintSpringGrass());
            names.Add("Tile_Tree");
            paintings.Add(PlaceholderArt.PaintSpringTree());
            names.Add("Tile_Fence");
            paintings.Add(PlaceholderArt.PaintFence());
            for (int i = 0; i < animals.Length; i++)
            {
                names.Add("Animal_" + animals[i].Id);
                paintings.Add(PaintAnimal(animals[i].Id));
            }

            names.Add("Ranch_Heart");
            paintings.Add(PaintHeart());

            for (int i = 0; i < paintings.Count; i++)
            {
                for (int other = i + 1; other < paintings.Count; other++)
                {
                    if (PlaceholderFarming.AreSamePixels(paintings[i], paintings[other]))
                    {
                        throw Invalid("임시 그림 둘이 같다: " + names[i] + ", " + names[other]);
                    }
                }
            }
        }

        // id 는 저장 파일과 에셋 이름에 들어간다. 영어 글자와 숫자만 쓴다.
        private static void RequireAsciiId(string id, int index)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw Invalid(index + "번째 줄에 id 가 없다");
            }

            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                bool isDigit = c >= '0' && c <= '9';
                if (!isLetter && !isDigit)
                {
                    throw Invalid("id 에 영어 글자와 숫자가 아닌 글자가 있다: " + id);
                }
            }
        }

        private static ProductSpec FindProduct(ProductSpec[] products, string itemId)
        {
            for (int i = 0; i < products.Length; i++)
            {
                if (products[i].Id == itemId)
                {
                    return products[i];
                }
            }

            return null;
        }

        private static PlaceholderFarming.ItemSpec FindItem(PlaceholderFarming.ItemSpec[] items, string itemId)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].Id == itemId)
                {
                    return items[i];
                }
            }

            return null;
        }

        private static int IndexOfAnimal(AnimalSpec[] animals, string animalId)
        {
            for (int i = 0; i < animals.Length; i++)
            {
                if (animals[i].Id == animalId)
                {
                    return i;
                }
            }

            return -1;
        }

        private static PlaceholderRegions.RegionSpec FindRegion(PlaceholderRegions.RegionSpec[] regions, string regionId)
        {
            for (int i = 0; i < regions.Length; i++)
            {
                if (regions[i].Id == regionId)
                {
                    return regions[i];
                }
            }

            return null;
        }

        private static bool IsGrass(PlaceholderRegions.RegionSpec region, Vector2Int cell)
        {
            int row = region.Rows.Length - 1 - cell.y;
            if (row < 0 || row >= region.Rows.Length || cell.x < 0 || cell.x >= region.Rows[row].Length)
            {
                return false;
            }

            return region.Rows[row][cell.x] == GrassSymbol;
        }

        // 포털과, 열리면 포털이 되는 막힌 길의 칸.
        private static List<Vector2Int> FindPortalCells(PlaceholderRegions.RegionSpec region)
        {
            List<Vector2Int> cells = PlaceholderRegions.FindMarkerCells(region, PlaceholderRegions.MarkerKind.Portal);
            cells.AddRange(PlaceholderRegions.FindMarkerCells(region, PlaceholderRegions.MarkerKind.Gate));
            return cells;
        }

        private static int CountMarkersTo(
            PlaceholderRegions.RegionSpec region, PlaceholderRegions.MarkerKind kind, string targetRegionId)
        {
            int count = 0;
            for (int i = 0; i < region.Markers.Length; i++)
            {
                if (region.Markers[i].Kind == kind && region.Markers[i].TargetRegionId == targetRegionId)
                {
                    count++;
                }
            }

            return count;
        }

        internal static Vector2Int FindDefaultSpawnCell(PlaceholderRegions.RegionSpec region)
        {
            for (int i = 0; i < region.Markers.Length; i++)
            {
                PlaceholderRegions.MarkerSpec marker = region.Markers[i];
                if (marker.Kind != PlaceholderRegions.MarkerKind.Spawn || marker.SpawnId != region.DefaultSpawnId)
                {
                    continue;
                }

                for (int row = 0; row < region.Rows.Length; row++)
                {
                    int x = region.Rows[row].IndexOf(marker.Symbol);
                    if (x >= 0)
                    {
                        return new Vector2Int(x, region.Rows.Length - 1 - row);
                    }
                }
            }

            throw Invalid(region.Id + " 지역의 기본 스폰을 지도에서 찾지 못했다: " + region.DefaultSpawnId);
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[PlaceholderRanch] " + problem);
        }

        // ------------------------------------------------------------------ 그림

        // 크림색 달걀 하나. 왼쪽 위에 밝은 점.
        private static Color32[] PaintEggIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "......oooo......",
                ".....oeeeeo.....",
                "....oeeeeeeo....",
                "....oehheeeo....",
                "...oeehheeeeo...",
                "...oeeeeeeeeo...",
                "...oeeeeeeeeo...",
                "...oeeeeeeeeo...",
                "...oeeeeeeeeo...",
                "....oeeeeeeo....",
                "....oeeeeeeo....",
                ".....oeeeeo.....",
                "......oooo......",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + EggId, rows, "oeh",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(250, 238, 210, 255),
                    new Color32(255, 252, 240, 255),
                });
        }

        // 흰 병과 파란 뚜껑.
        private static Color32[] PaintMilkIcon()
        {
            string[] rows =
            {
                "................",
                "......oooo......",
                "......obbo......",
                "......obbo......",
                ".....oooooo.....",
                ".....owwwwo.....",
                "....owwwwwwo....",
                "....owwwwwwo....",
                "....owhwwwwo....",
                "....owhwwwwo....",
                "....owwwwwwo....",
                "....owwwwwwo....",
                "....owwwwwwo....",
                "....owwwwwwo....",
                "....oooooooo....",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + MilkId, rows, "owbh",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(250, 250, 250, 255),
                    new Color32(90, 150, 220, 255), new Color32(214, 230, 246, 255),
                });
        }

        // 작고 둥근 흰 닭. 그림의 아래쪽에 붙여 그려 발이 칸의 아랫변에 닿는다. 빨간 볏, 노란 부리, 큰 눈.
        private static Color32[] PaintChicken()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "................",
                "......rrrr......",
                ".....orrrro.....",
                "....owwwwwwo....",
                "...owwwwwwwwo...",
                "..owwwwwwwwwwo..",
                "..owweewweewwo..",
                "..owweewweewwo..",
                "..owwwwyywwwwo..",
                "..owwwwyywwwwo..",
                "...owwwwwwwwo...",
                "....owwwwwwo....",
                ".....oyooyo.....",
            };

            return PlaceholderFarming.PaintRows(
                "Animal_" + ChickenId, rows, "owrye",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(252, 250, 244, 255),
                    new Color32(226, 70, 70, 255), new Color32(246, 196, 64, 255), new Color32(60, 45, 40, 255),
                });
        }

        // 그림을 가득 채우는 둥근 흰 소. 갈색 얼룩 둘(왼쪽 귀와 머리, 오른쪽 아래), 분홍 코, 큰 눈.
        private static Color32[] PaintCow()
        {
            string[] rows =
            {
                "..oo........oo..",
                ".obbo......owwo.",
                ".obbboooooowwwo.",
                "obbbbwwwwwwwwwwo",
                "obbbwwwwwwwwwwwo",
                "owwwwwwwwwwwwwwo",
                "owweewwwwwweewwo",
                "owweewwwwwweewwo",
                "owwwwwwwwwwwwwwo",
                "owwwppppppppwwwo",
                "owwppnppppnppbbo",
                "owwppppppppppbbo",
                "owwwppppppppbbbo",
                ".owwwwwwwwwbbbo.",
                "..owwwwwwwwwwo..",
                "...oooooooooo...",
            };

            return PlaceholderFarming.PaintRows(
                "Animal_" + CowId, rows, "owbpen",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(252, 250, 244, 255),
                    new Color32(150, 104, 72, 255), new Color32(255, 170, 180, 255), new Color32(60, 45, 40, 255),
                    new Color32(200, 110, 130, 255),
                });
        }

        /// <summary>산출물의 표의 한 줄.</summary>
        internal sealed class ProductSpec
        {
            public ProductSpec(string id, int sellPrice)
            {
                Id = id;
                SellPrice = sellPrice;
            }

            public string Id { get; }
            public int SellPrice { get; }
        }

        /// <summary>의뢰 묶음의 표. 아이템과 수는 같은 번호끼리 한 줄이다.</summary>
        internal sealed class QuestSpec
        {
            public QuestSpec(string id, string[] itemIds, int[] counts, int coins)
            {
                Id = id;
                ItemIds = itemIds;
                Counts = counts;
                Coins = coins;
            }

            public string Id { get; }
            public string[] ItemIds { get; }
            public int[] Counts { get; }
            public int Coins { get; }
        }

        /// <summary>동물의 종의 표의 한 줄.</summary>
        internal sealed class AnimalSpec
        {
            public AnimalSpec(string id, string productId, float scale, float productScale)
            {
                Id = id;
                ProductId = productId;
                Scale = scale;
                ProductScale = productScale;
            }

            public string Id { get; }
            public string ProductId { get; }
            public float Scale { get; }
            public float ProductScale { get; }
        }

        /// <summary>자리의 표의 한 줄. 칸은 목장 지역의 칸이다.</summary>
        internal sealed class SpotSpec
        {
            public SpotSpec(string animalId, Vector2Int animalCell, Vector2Int productCell, int level)
            {
                AnimalId = animalId;
                AnimalCell = animalCell;
                ProductCell = productCell;
                Level = level;
            }

            public string AnimalId { get; }
            public Vector2Int AnimalCell { get; }
            public Vector2Int ProductCell { get; }

            /// <summary>그 동물이 오는 축사의 단계 (처음부터 있으면 0).</summary>
            public int Level { get; }
        }
    }
}
