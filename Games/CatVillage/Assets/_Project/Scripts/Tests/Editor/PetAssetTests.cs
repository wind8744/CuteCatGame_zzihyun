using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 애완동물의 에셋이 제품 결정의 표와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class PetAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string SettingsAssetPath = DataFolder + "/SO_PetSettings_Main.asset";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string WildSettingsAssetPath = DataFolder + "/SO_WildSettings_Main.asset";
        private const string RanchSettingsAssetPath = DataFolder + "/SO_RanchSettings_Main.asset";
        private const string CookingSettingsAssetPath = DataFolder + "/SO_CookingSettings_Main.asset";
        private const string DecorSettingsAssetPath = DataFolder + "/SO_DecorSettings_Main.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Gameplay/P_CatPlayer.prefab";
        private const string RegionPrefabPrefix = "Assets/_Project/Prefabs/Environment/P_Region_";
        private const string PrefabExtension = ".prefab";
        private const string SpeedFieldName = "_speed";

        // 종 셋. 이 순서가 번호이고 나타남의 주사위의 입력이다.
        private const string SparrowId = "Sparrow";
        private const string SquirrelId = "Squirrel";
        private const string OtterId = "Otter";
        private const string UnknownId = "Hamster";
        private const int PetCount = 3;
        private const string PetSpriteNamePrefix = "SPR_Pet";
        private const string PetSpriteNameSuffix = "_Stand";

        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string HomeId = "Home";

        // 빌더의 수치.
        private const int Seed = 9003;
        private const int TameFeeds = 3;
        private const int StartBond = 4;
        private const int MaxBond = 20;
        private const int BondPerHeart = 4;
        private const int FeedBond = 1;
        private const int FavoriteBond = 2;
        private const int MissCap = 2;
        private const int MaxHearts = 5;
        private const float FollowSpeed = 4.4f;
        // 보이는 키 (칸. §9 181: 0.7 칸의 고양이의 0.6 배).
        private const float PetHeight = 0.42f;

        // 먹는 것은 종마다 다섯이고, 요리를 먹기 전에 되묻는 문턱(파는 값 100)보다 싸다. 가장 비싼 것은 Carrot 60 이다.
        private const int FoodCount = 5;
        private const int EatConfirmSellPrice = 100;
        private const string MostExpensiveFoodId = "Carrot";
        private const int MostExpensiveFoodPrice = 60;
        private const string DishId = "CarrotCake";
        private const string ToolId = "FishingRod";
        private const string EggId = "Egg";
        private const string MilkId = "Milk";

        // 애완동물은 아이템이 아니다. 카탈로그의 수는 그대로다.
        private const int ItemCount = 62;

        // 야생의 칸은 핫바의 판에 가리지 않는 줄이다 (채집 자리와 같은 규칙).
        private const int MinWildCellY = 2;

        // 집의 후보 칸은 열둘이고 문 바로 안의 스폰 (4, 1) 의 좌우가 아니다.
        private const int HomeSpotCount = 12;
        private const int StackFreeSpotCount = 6;

        // 빈 집에 먼저 앉는 친구의 수 (조작 손의 반대쪽에 모인다).
        private const int FirstFriendCount = 3;
        private const int DoorSpawnX = 4;
        private const int DoorSpawnY = 1;

        // 가구를 놓지 않고 비워 두는 칸 여섯: 문, 문 앞, 깨는 자리, 작업대·일꾼 게시판·화덕의 앞.
        private const int KeepClearCellCount = 6;

        // 첫 주: 날 1 에는 아무도 없고 날 2~7 에 종마다 이틀이다.
        private const int FirstDay = 1;
        private const int LastDayOfFirstWeek = 7;
        private const int VisitsPerWeek = 2;

        private const string FedSpriteName = "SPR_Mark_Heart";
        private const string SulkSpriteName = "SPR_Mark_Sulk";

        // 지역 프리팹의 컴포넌트 이름이 이 글자로 시작하면 애완동물의 것이다.
        private const string PetTypePrefix = "Pet";

        [Test]
        public void Settings_Pets_AreSparrowSquirrelOtterInOrder()
        {
            PetSettings settings = LoadSettings();
            string[] ids = PetIds();

            Assert.AreEqual(PetCount, settings.PetCount);
            for (int i = 0; i < ids.Length; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                Assert.IsTrue(pet != null, "종의 자리가 비어 있다: " + i);
                Assert.AreEqual(ids[i], pet.Id, "종의 순서나 id 가 다르다");
                Assert.AreEqual(i, settings.IndexOf(ids[i]), ids[i]);
            }

            Assert.AreEqual(-1, settings.IndexOf(UnknownId));
            Assert.AreEqual(-1, settings.IndexOf(null));
            Assert.AreEqual(-1, settings.IndexOf(string.Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetPet(PetCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetPet(-1));
        }

        [Test]
        public void Settings_Numbers_MatchTheBuilder()
        {
            PetSettings settings = LoadSettings();

            Assert.AreEqual(Seed, new SerializedObject(settings).FindProperty("_seed").intValue, "씨앗");
            Assert.AreEqual(TameFeeds, settings.TameFeeds);
            Assert.AreEqual(StartBond, settings.StartBond);
            Assert.AreEqual(MaxBond, settings.MaxBond);
            Assert.AreEqual(BondPerHeart, settings.BondPerHeart);
            Assert.AreEqual(FeedBond, settings.GetFeedBond(false));
            Assert.AreEqual(FavoriteBond, settings.GetFeedBond(true));
            Assert.AreEqual(MissCap, settings.MissCap);
            Assert.AreEqual(FollowSpeed, settings.FollowSpeed);
        }

        [Test]
        public void Settings_MaxBond_IsWholeHeartsAndStartFits()
        {
            PetSettings settings = LoadSettings();

            Assert.AreEqual(0, settings.MaxBond % settings.BondPerHeart, "친밀도의 상한이 하트로 나누어떨어지지 않는다");
            Assert.LessOrEqual(settings.StartBond, settings.MaxBond);
            Assert.GreaterOrEqual(settings.StartBond, 0);
            Assert.AreEqual(MaxHearts, settings.MaxBond / settings.BondPerHeart);

            // 좋아하는 것이 더 많이 올리고, 보통의 먹이도 오른다.
            Assert.GreaterOrEqual(settings.GetFeedBond(true), settings.GetFeedBond(false));
            Assert.GreaterOrEqual(settings.GetFeedBond(false), 1);
        }

        [Test]
        public void Settings_FollowSpeed_IsFasterThanTheCat()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsTrue(player != null, "에셋이 없다: " + PlayerPrefabPath);
            CatMover mover = player.GetComponent<CatMover>();
            Assert.IsTrue(mover != null, "고양이 프리팹에 CatMover 가 없다");
            SerializedProperty speed = new SerializedObject(mover).FindProperty(SpeedFieldName);
            Assert.IsTrue(speed != null, "CatMover 에 직렬화 필드가 없다: " + SpeedFieldName);

            // 따라가는 쪽이 느리면 걸을수록 뒤처진다.
            Assert.Greater(LoadSettings().FollowSpeed, speed.floatValue);
        }

        [Test]
        public void Pets_Ids_AreUniqueAsciiAndSafeForSaves()
        {
            PetSettings settings = LoadSettings();
            var seen = new HashSet<string>();

            for (int i = 0; i < settings.PetCount; i++)
            {
                string id = settings.GetPet(i).Id;
                Assert.IsFalse(string.IsNullOrEmpty(id), "종 " + i + " 에 id 가 없다");
                Assert.IsTrue(seen.Add(id), "종의 id 가 겹친다: " + id);
                foreach (char c in id)
                {
                    bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                    Assert.IsTrue(isLetter, "종의 id 에 영문자가 아닌 글자가 있다: " + id);
                }

                // 저장의 글자를 세는 기존 테스트가 이 토막을 계절·날씨로 읽는다.
                StringAssert.DoesNotContain("eason", id);
                StringAssert.DoesNotContain("eather", id);
            }
        }

        [Test]
        public void Pets_Sprites_AreAssignedAndDistinct()
        {
            PetSettings settings = LoadSettings();
            var seen = new HashSet<Sprite>();

            for (int i = 0; i < settings.PetCount; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                Assert.IsTrue(pet.Sprite != null, pet.Id + " 에 그림이 없다");
                Assert.AreEqual(PetSpriteNamePrefix + pet.Id + PetSpriteNameSuffix, pet.Sprite.name);
                Assert.IsTrue(seen.Add(pet.Sprite), pet.Id + " 의 그림이 다른 종과 같다");
                Assert.AreEqual(PetHeight, pet.Height, pet.Id + " 의 키");
            }
        }

        [Test]
        public void Pets_WildCells_AreWalkableOutdoors()
        {
            PetSettings settings = LoadSettings();
            WorldDefinition world = LoadWorld();
            string[] regionIds = { VillageId, FarmId, VillageId };
            Vector2Int[] cells = { new Vector2Int(29, 15), new Vector2Int(15, 11), new Vector2Int(16, 17) };

            Assert.AreEqual(regionIds.Length, settings.PetCount);
            for (int i = 0; i < settings.PetCount; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                Assert.AreEqual(regionIds[i], pet.RegionId, pet.Id + " 의 야생의 지역");
                Assert.AreEqual(cells[i], pet.WildCell, pet.Id + " 의 야생의 칸");

                Assert.IsTrue(world.TryGetRegion(pet.RegionId, out RegionDefinition definition), "지역이 없다: " + pet.RegionId);
                Assert.IsFalse(definition.IsIndoor, pet.Id + " 의 야생의 지역이 실내다");

                Region region = InstantiateRegion(definition);
                try
                {
                    Assert.IsTrue(region.WalkGrid.IsWalkable(pet.WildCell), pet.Id + " 의 야생의 칸을 걸을 수 없다: " + pet.WildCell);
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Pets_WildCells_AvoidEveryOtherThing()
        {
            PetSettings settings = LoadSettings();
            WorldDefinition world = LoadWorld();
            WildSettings wilds = LoadAsset<WildSettings>(WildSettingsAssetPath);
            RanchSettings ranch = LoadAsset<RanchSettings>(RanchSettingsAssetPath);
            List<ResidentDefinition> residents = LoadAll<ResidentDefinition>();
            Assert.IsNotEmpty(residents, "주민 정의가 없다");
            var used = new HashSet<string>();

            for (int i = 0; i < settings.PetCount; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                Vector2Int cell = pet.WildCell;
                Assert.IsTrue(used.Add(pet.RegionId + cell), pet.Id + " 의 야생의 칸이 다른 종과 겹친다: " + cell);

                Assert.IsFalse(wilds.TryFindForageSpot(pet.RegionId, cell, out _), pet.Id + " 의 야생의 칸이 채집 자리다: " + cell);

                foreach (ResidentDefinition resident in residents)
                {
                    for (int slot = 0; slot < resident.SlotCount; slot++)
                    {
                        bool isSame = resident.RegionId == pet.RegionId && resident.GetSlotCell(slot) == cell;
                        Assert.IsFalse(isSame, pet.Id + " 의 야생의 칸이 " + resident.Id + " 의 일과 칸이다: " + cell);
                    }
                }

                for (int animal = 0; animal < ranch.AnimalCount; animal++)
                {
                    bool isSame = ranch.RegionId == pet.RegionId
                        && (ranch.GetAnimalCell(animal) == cell || ranch.GetProductCell(animal) == cell);
                    Assert.IsFalse(isSame, pet.Id + " 의 야생의 칸이 목장의 자리 " + animal + " 다: " + cell);
                }

                Assert.IsTrue(world.TryGetRegion(pet.RegionId, out RegionDefinition definition), "지역이 없다: " + pet.RegionId);
                Assert.IsFalse(definition.IsSoil(cell, definition.MaxSoilLevel), pet.Id + " 의 야생의 칸이 흙이다: " + cell);
                Assert.IsFalse(definition.IsWater(cell), pet.Id + " 의 야생의 칸이 물이다: " + cell);

                Region region = InstantiateRegion(definition);
                try
                {
                    // 포털, 스폰, 시설의 칸과 그 아래 칸 (시설을 탭하면 고양이가 서는 자리).
                    AssertAwayFrom(region, region.GetComponentsInChildren<RegionPortal>(true), pet, "포털");
                    AssertAwayFrom(region, region.GetComponentsInChildren<SpawnPoint>(true), pet, "스폰");
                    AssertAwayFrom(region, region.GetComponentsInChildren<Interactable>(true), pet, "상호작용 대상");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Pets_WildCells_AreAboveTheHotbarRows()
        {
            PetSettings settings = LoadSettings();

            for (int i = 0; i < settings.PetCount; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                Assert.GreaterOrEqual(pet.WildCell.y, MinWildCellY, pet.Id + " 의 야생의 칸이 핫바에 가리는 줄에 있다");
            }
        }

        [Test]
        public void Pets_Foods_AreFiveCheapProduceAndNeverDishesOrFurniture()
        {
            PetSettings settings = LoadSettings();
            ItemCatalog catalog = LoadAsset<ItemCatalog>(CatalogAssetPath);
            CookingSettings cooking = LoadAsset<CookingSettings>(CookingSettingsAssetPath);
            DecorSettings decor = LoadAsset<DecorSettings>(DecorSettingsAssetPath);
            string[][] foodIds = FoodIds();
            int highestPrice = 0;
            string highestId = null;

            Assert.AreEqual(EatConfirmSellPrice, cooking.EatConfirmSellPrice, "요리의 확인 문턱");
            for (int i = 0; i < settings.PetCount; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                Assert.AreEqual(FoodCount, pet.FoodCount, pet.Id + " 의 먹는 것의 수");
                var seen = new HashSet<string>();
                for (int food = 0; food < pet.FoodCount; food++)
                {
                    ItemDefinition item = pet.GetFood(food);
                    Assert.IsTrue(item != null, pet.Id + " 의 먹는 것의 자리가 비어 있다: " + food);
                    Assert.AreEqual(foodIds[i][food], item.Id, pet.Id + " 의 먹는 것의 순서");
                    Assert.IsTrue(seen.Add(item.Id), pet.Id + " 의 먹는 것이 겹친다: " + item.Id);
                    Assert.IsTrue(catalog.TryGetItem(item.Id, out ItemDefinition found), "카탈로그에 없는 아이템이다: " + item.Id);
                    Assert.AreSame(found, item, item.Id);
                    Assert.AreEqual(ItemKind.Produce, item.Kind, item.Id + " 의 종류");
                    Assert.IsFalse(cooking.IsDish(item.Id), pet.Id + " 가 요리를 먹는다: " + item.Id);
                    Assert.AreEqual(-1, decor.IndexOf(item.Id), pet.Id + " 가 가구를 먹는다: " + item.Id);
                    Assert.AreNotEqual(EggId, item.Id, pet.Id + " 가 축사의 산출물을 먹는다");
                    Assert.AreNotEqual(MilkId, item.Id, pet.Id + " 가 축사의 산출물을 먹는다");
                    Assert.Less(item.SellPrice, EatConfirmSellPrice, item.Id + " 의 파는 값");
                    Assert.IsTrue(pet.Eats(item.Id), pet.Id + " 가 " + item.Id + " 를 먹지 않는다");
                    if (item.SellPrice > highestPrice)
                    {
                        highestPrice = item.SellPrice;
                        highestId = item.Id;
                    }
                }

                Assert.IsFalse(pet.Eats(DishId), pet.Id + " 가 " + DishId + " 를 먹는다");
                Assert.IsFalse(pet.Eats(ToolId), pet.Id + " 가 " + ToolId + " 를 먹는다");
                Assert.IsFalse(pet.Eats(null), pet.Id + " 가 null 을 먹는다");
                Assert.IsFalse(pet.Eats(string.Empty), pet.Id + " 가 빈 글자를 먹는다");
                Assert.Throws<ArgumentOutOfRangeException>(() => pet.GetFood(FoodCount));
            }

            Assert.AreEqual(MostExpensiveFoodId, highestId, "가장 비싼 먹이");
            Assert.AreEqual(MostExpensiveFoodPrice, highestPrice, "가장 비싼 먹이의 값");
        }

        [Test]
        public void Pets_Favorite_IsOneOfTheFoods()
        {
            PetSettings settings = LoadSettings();
            string[] favoriteIds = { "Berry", "Acorn", "Minnow" };

            Assert.AreEqual(favoriteIds.Length, settings.PetCount);
            for (int i = 0; i < settings.PetCount; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                int favorites = 0;
                for (int food = 0; food < pet.FoodCount; food++)
                {
                    string foodId = pet.GetFood(food).Id;
                    Assert.AreEqual(foodId == favoriteIds[i], pet.IsFavorite(foodId), pet.Id + " 에게 " + foodId);
                    if (pet.IsFavorite(foodId))
                    {
                        favorites++;
                    }
                }

                Assert.AreEqual(1, favorites, pet.Id + " 의 좋아하는 것이 먹는 것 가운데 하나가 아니다");
                Assert.IsTrue(pet.IsFavorite(favoriteIds[i]), pet.Id + " 의 좋아하는 것");
                Assert.IsFalse(pet.IsFavorite(null), pet.Id);
                Assert.IsFalse(pet.IsFavorite(string.Empty), pet.Id);
            }
        }

        [Test]
        public void Pets_Foods_CoverEverySeason()
        {
            PetSettings settings = LoadSettings();
            List<WildItemDefinition> wilds = LoadAll<WildItemDefinition>();
            List<CropDefinition> crops = LoadAll<CropDefinition>();
            Assert.IsNotEmpty(wilds, "물고기와 채집물의 정의가 없다");
            Assert.IsNotEmpty(crops, "작물의 정의가 없다");

            for (int i = 0; i < settings.PetCount; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                for (int season = 0; season < GameCalendar.SeasonCount; season++)
                {
                    bool isFound = false;
                    for (int food = 0; food < pet.FoodCount && !isFound; food++)
                    {
                        isFound = IsFoundInSeason(pet.GetFood(food).Id, (Season)season, wilds, crops);
                    }

                    Assert.IsTrue(isFound, pet.Id + " 의 먹는 것 가운데 그 계절에 얻을 수 있는 것이 없다: " + (Season)season);
                }
            }
        }

        [Test]
        public void Pets_AreNotItems()
        {
            PetSettings settings = LoadSettings();
            ItemCatalog catalog = LoadAsset<ItemCatalog>(CatalogAssetPath);

            Assert.AreEqual(ItemCount, catalog.ItemCount);
            for (int i = 0; i < settings.PetCount; i++)
            {
                string id = settings.GetPet(i).Id;
                Assert.IsFalse(catalog.TryGetItem(id, out _), "종의 id 가 아이템이기도 하다: " + id);
            }
        }

        [Test]
        public void Settings_HomeSpots_AreTwelveFreeBaseFloorCells()
        {
            PetSettings settings = LoadSettings();
            Vector2Int[] expected =
            {
                new Vector2Int(7, 1), new Vector2Int(6, 1), new Vector2Int(7, 3), new Vector2Int(1, 1),
                new Vector2Int(2, 1), new Vector2Int(1, 3), new Vector2Int(7, 2), new Vector2Int(6, 2),
                new Vector2Int(2, 2), new Vector2Int(1, 2), new Vector2Int(7, 4), new Vector2Int(6, 3),
            };
            var doorSpawn = new Vector2Int(DoorSpawnX, DoorSpawnY);
            var seen = new HashSet<Vector2Int>();

            Assert.AreEqual(HomeSpotCount, settings.HomeSpotCount);
            Assert.AreEqual(HomeSpotCount, expected.Length);
            Region home = Object.Instantiate(LoadRegionPrefab(HomeId));
            try
            {
                for (int i = 0; i < settings.HomeSpotCount; i++)
                {
                    Vector2Int spot = settings.GetHomeSpot(i);
                    Assert.AreEqual(expected[i], spot, "후보 칸 " + i);
                    Assert.IsTrue(seen.Add(spot), "후보 칸이 겹친다: " + spot);
                    Assert.IsTrue(home.WalkGrid.IsWalkable(spot), "후보 칸을 걸을 수 없다: " + spot);
                    Assert.IsFalse(settings.IsHomeAvoidCell(spot), "후보 칸이 비워 두는 칸이다: " + spot);
                    Assert.AreNotEqual(doorSpawn + Vector2Int.left, spot, "문 바로 안의 스폰의 왼쪽");
                    Assert.AreNotEqual(doorSpawn + Vector2Int.right, spot, "문 바로 안의 스폰의 오른쪽");
                }
            }
            finally
            {
                Object.DestroyImmediate(home.gameObject);
            }

            // 앞의 여섯은 어느 둘도 위아래로 붙지 않는다: 아랫칸 친구의 머리 위 표시와 말풍선이 윗칸 친구의 발에 닿는다 (M11c S22b).
            for (int i = 0; i < StackFreeSpotCount; i++)
            {
                for (int other = 0; other < StackFreeSpotCount; other++)
                {
                    Assert.AreNotEqual(
                        settings.GetHomeSpot(i) + Vector2Int.up, settings.GetHomeSpot(other), "앞의 후보 둘이 위아래로 붙었다: " + i + ", " + other);
                }
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetHomeSpot(HomeSpotCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetHomeSpot(-1));
        }

        [Test]
        public void Settings_HomeSpotsForTheLeftHand_AreTheSameCellsWestSideFirst()
        {
            // 왼손 조작의 차례 (M10g 고침): 같은 열두 칸이고 서쪽의 셋이 먼저다. 오른손의 차례 (위의 시험) 는 그대로다.
            PetSettings settings = LoadSettings();
            Vector2Int[] expected =
            {
                new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 3), new Vector2Int(7, 1),
                new Vector2Int(6, 1), new Vector2Int(7, 3), new Vector2Int(1, 2), new Vector2Int(2, 2),
                new Vector2Int(6, 2), new Vector2Int(7, 2), new Vector2Int(7, 4), new Vector2Int(6, 3),
            };
            var right = new HashSet<Vector2Int>();
            var left = new HashSet<Vector2Int>();
            for (int i = 0; i < HomeSpotCount; i++)
            {
                Assert.AreEqual(expected[i], settings.GetHomeSpot(i, true), "왼손의 후보 칸 " + i);
                Assert.AreEqual(settings.GetHomeSpot(i), settings.GetHomeSpot(i, false), "오른손의 후보 칸 " + i);
                right.Add(settings.GetHomeSpot(i, false));
                left.Add(settings.GetHomeSpot(i, true));
            }

            Assert.IsTrue(left.SetEquals(right), "왼손의 후보가 오른손과 같은 칸들이 아니다");

            // 처음 집의 가운데 열 (문의 열, x = 4) 의 서쪽이 먼저다.
            for (int i = 0; i < FirstFriendCount; i++)
            {
                Assert.Less(settings.GetHomeSpot(i, true).x, DoorSpawnX, "왼손의 첫 자리가 서쪽이 아니다: " + i);
                Assert.Greater(settings.GetHomeSpot(i, false).x, DoorSpawnX, "오른손의 첫 자리가 동쪽이 아니다: " + i);
            }

            for (int i = 0; i < StackFreeSpotCount; i++)
            {
                for (int other = 0; other < StackFreeSpotCount; other++)
                {
                    Assert.AreNotEqual(
                        settings.GetHomeSpot(i, true) + Vector2Int.up, settings.GetHomeSpot(other, true), "왼손의 앞의 후보 둘이 위아래로 붙었다: " + i + ", " + other);
                }
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.GetHomeSpot(HomeSpotCount, true));

            // 왼손의 차례는 처음 집에서만 쓴다: 그 폭이 처음 집의 격자의 폭이다 (넓힌 집은 더 넓다).
            Region home = Object.Instantiate(LoadRegionPrefab(HomeId));
            try
            {
                Assert.AreEqual(home.WalkGrid.Width, settings.HomeSpotsLeftWidth, "왼손의 차례를 쓰는 폭이 처음 집의 폭이 아니다");
            }
            finally
            {
                Object.DestroyImmediate(home.gameObject);
            }
        }

        [Test]
        public void Settings_HomeAvoidCells_EqualTheDecorKeepClearCells()
        {
            PetSettings settings = LoadSettings();
            DecorSettings decor = LoadAsset<DecorSettings>(DecorSettingsAssetPath);

            Assert.AreEqual(KeepClearCellCount, decor.KeepClearCellCount);
            for (int i = 0; i < decor.KeepClearCellCount; i++)
            {
                Vector2Int cell = decor.GetKeepClearCell(i);
                Assert.IsTrue(settings.IsHomeAvoidCell(cell), "비워 두는 칸에 애완동물이 앉을 수 있다: " + cell);
            }

            Assert.IsFalse(settings.IsHomeAvoidCell(new Vector2Int(3, 3)), "바닥의 다른 칸");
        }

        [Test]
        public void Settings_AppearsOn_FirstWeekHasTwoPerPetAndNoneOnDayOne()
        {
            PetSettings settings = LoadSettings();

            for (int i = 0; i < settings.PetCount; i++)
            {
                Assert.IsFalse(settings.AppearsOn(i, FirstDay), settings.GetPet(i).Id + " 가 날 1 에 온다");

                int visits = 0;
                for (int day = FirstDay + 1; day <= LastDayOfFirstWeek; day++)
                {
                    if (settings.AppearsOn(i, day))
                    {
                        visits++;
                    }
                }

                Assert.AreEqual(VisitsPerWeek, visits, settings.GetPet(i).Id + " 가 첫 주에 오는 날의 수");
            }

            // 범위 밖의 번호는 던지지 않는다. 어느 날에도 오지 않는다.
            for (int day = FirstDay; day <= LastDayOfFirstWeek; day++)
            {
                Assert.IsFalse(settings.AppearsOn(-1, day), "번호 -1, 날 " + day);
                Assert.IsFalse(settings.AppearsOn(PetCount, day), "번호 " + PetCount + ", 날 " + day);
            }
        }

        [Test]
        public void RegionPrefabs_HoldNoPetObjects()
        {
            // 애완동물 오브젝트는 지역 프리팹이 아니라 Game 씬에 있다. 타입을 이름으로만 본다 (그 타입들은 다음 단계에서 생긴다).
            string[] prefabNames = { VillageId, FarmId, HomeId, "HomeLarge", "Ranch" };

            foreach (string prefabName in prefabNames)
            {
                Region prefab = LoadRegionPrefab(prefabName);
                MonoBehaviour[] behaviours = prefab.GetComponentsInChildren<MonoBehaviour>(true);
                Assert.IsNotEmpty(behaviours, prefabName + " 에 컴포넌트가 없다");
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    // 스크립트를 잃은 컴포넌트는 null 로 온다.
                    if (behaviour == null)
                    {
                        continue;
                    }

                    string typeName = behaviour.GetType().Name;
                    Assert.IsFalse(
                        typeName.StartsWith(PetTypePrefix, StringComparison.Ordinal),
                        prefabName + " 의 프리팹에 애완동물의 것이 있다: " + behaviour.name + " (" + typeName + ")");
                }
            }
        }

        [Test]
        public void Settings_Badges_AreTheSmallHeartAndTheEmptyBowl()
        {
            PetSettings settings = LoadSettings();

            Assert.IsTrue(settings.FedBadge != null, "먹은 표시가 없다");
            Assert.IsTrue(settings.SulkBadge != null, "시무룩 표시가 없다");
            Assert.AreEqual(FedSpriteName, settings.FedBadge.name);
            Assert.AreEqual(SulkSpriteName, settings.SulkBadge.name);
            Assert.IsTrue(settings.FedBadge != settings.SulkBadge, "두 표시가 같다");
        }

        private static string[] PetIds()
        {
            return new[] { SparrowId, SquirrelId, OtterId };
        }

        // 종마다 먹는 것 다섯. 빌더의 표의 순서 그대로다.
        private static string[][] FoodIds()
        {
            return new[]
            {
                new[] { "Dandelion", "Clover", "Berry", "Acorn", "Pinecone" },
                new[] { "Acorn", "Mushroom", "Pinecone", "Clover", "Carrot" },
                new[] { "Minnow", "Carp", "Catfish", "Trout", "Smelt" },
            };
        }

        // 그 아이템이 그 계절에 나는 채집물·물고기이거나, 그 계절에 심을 수 있는 작물의 수확물이면 true.
        private static bool IsFoundInSeason(
            string itemId, Season season, List<WildItemDefinition> wilds, List<CropDefinition> crops)
        {
            foreach (WildItemDefinition wild in wilds)
            {
                if (wild.Item != null && wild.Item.Id == itemId && wild.IsInSeason(season))
                {
                    return true;
                }
            }

            foreach (CropDefinition crop in crops)
            {
                if (crop.Produce != null && crop.Produce.Id == itemId && crop.CanGrowIn(season))
                {
                    return true;
                }
            }

            return false;
        }

        // 종의 야생의 칸이 그 컴포넌트들의 칸도, 그 바로 아래 칸도 아니다.
        private static void AssertAwayFrom<T>(Region region, T[] components, PetDefinition pet, string label)
            where T : Component
        {
            foreach (T component in components)
            {
                Vector2Int cell = region.WorldToCell(component.transform.position);
                Assert.AreNotEqual(cell, pet.WildCell, pet.Id + " 의 야생의 칸이 " + label + " " + component.name + " 의 칸이다");
                Assert.AreNotEqual(
                    cell + Vector2Int.down, pet.WildCell, pet.Id + " 의 야생의 칸이 " + label + " " + component.name + " 의 아래 칸이다");
            }
        }

        // 돌려준 지역은 부른 쪽이 finally 에서 지운다.
        private static Region InstantiateRegion(RegionDefinition definition)
        {
            Assert.IsTrue(definition.Prefab != null, definition.Id + " 에 프리팹이 없다");
            return Object.Instantiate(definition.Prefab);
        }

        private static Region LoadRegionPrefab(string name)
        {
            string path = RegionPrefabPrefix + name + PrefabExtension;
            var prefab = AssetDatabase.LoadAssetAtPath<Region>(path);
            Assert.IsTrue(prefab != null, "에셋이 없다: " + path);
            return prefab;
        }

        // 데이터 폴더의 그 타입의 에셋 전부.
        private static List<T> LoadAll<T>()
            where T : ScriptableObject
        {
            var assets = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { DataFolder }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                {
                    assets.Add(asset);
                }
            }

            return assets;
        }

        private static T LoadAsset<T>(string path)
            where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsTrue(asset != null, "에셋이 없다: " + path);
            return asset;
        }

        private static WorldDefinition LoadWorld()
        {
            return LoadAsset<WorldDefinition>(WorldAssetPath);
        }

        private static PetSettings LoadSettings()
        {
            return LoadAsset<PetSettings>(SettingsAssetPath);
        }
    }
}
