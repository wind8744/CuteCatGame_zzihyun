using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.Cats;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 애완동물의 표(종, 야생의 칸, 먹는 것), 수치, 그림을 만든다. 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// 종의 임시 그림 셋과 물방울, 종의 에셋(SO_Pet_*)과 수치의 에셋(SO_PetSettings_Main)이다.
    /// 게임이 쓰는 종의 그림과 머리 위 표시 둘은 화풍 그림이다 (PaintedCreatures, M11c S20). 여기서 그리는 16 px 그림은 남아 있을 뿐 아무도 가리키지 않는다.
    /// 씬의 오브젝트는 PlaceholderScenes 가 만든다.
    /// </summary>
    internal static class PlaceholderPets
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_PetSettings_Main.asset";
        internal const string SpritesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Sprites/Pets";
        internal const string SulkSpritePath = SpritesFolder + "/SPR_Pet_Sulk.png";

        // 정렬 순서: 애완동물은 주민·목장 동물과 같고(9) 고양이(10) 아래, 가구 층(4) 위다. 표시는 하트·느낌표와 같다(11).
        internal const int PetSortingOrder = PaintedArtRules.CharacterSortingOrder;
        internal const int BadgeSortingOrder = 11;

        // 나타남의 씨앗. 첫 주의 이틀이 종마다 날 2~7 에 든다 (Validate 가 본다). 바꾸면 모든 날의 나타남이 바뀐다.
        internal const int Seed = 9003;

        // 친밀도의 수치. 빌더를 쓰는 동안은 에셋이 아니라 이 상수가 원본이다.
        internal const int TameFeeds = 3;
        internal const int StartBond = 4;
        internal const int MaxBond = 20;
        internal const int BondPerHeart = 4;
        internal const int FeedBond = 1;
        internal const int FavoriteBond = 2;
        internal const int MissCap = 2;

        /// <summary>함께 다니는 것의 걸음 (칸/초). 고양이보다 빨라야 뒤처지지 않는다.</summary>
        internal const float FollowSpeed = 4.4f;

        /// <summary>
        /// 보이는 키 (칸, 사용자 결정 §9 181): 0.7 칸의 고양이의 0.6 배다. 그림의 캔버스 안의 몸 크기와 같아야 한다 (make_creatures.py 의 height).
        /// </summary>
        internal const float PetHeight = 0.42f;

        internal const string SparrowId = "Sparrow";
        internal const string SquirrelId = "Squirrel";
        internal const string OtterId = "Otter";

        // 고양이의 속도 (CatMover 의 기본값). 빌더가 쓰지 않는 값이라 상수로 둔다. 에셋 테스트가 프리팹의 값과 견준다.
        private const float CatSpeed = 4f;

        // 먹는 것의 파는 값의 상한. 요리를 먹기 전에 되묻는 문턱(100) 아래여야 실수로 비싼 것을 잃지 않는다.
        private const int MaxFoodSellPrice = 99;

        private const int FoodCount = 5;
        private const int HomeSpotCount = 12;

        // 앞의 이만큼은 어느 둘도 위아래로 붙지 않는다 (CreateHomeSpots).
        private const int StackFreeSpotCount = 6;

        // 야생의 칸의 줄. 그 아래는 핫바의 판에 가린다 (채집 자리와 같은 규칙).
        private const int MinWildCellY = 2;

        // 첫 주의 날. 날 1 에는 아무도 오지 않고 날 2~7 에 종마다 정확히 이틀이 든다.
        private const int FirstDay = 1;

        // 지도에 직접 적힌 풀의 글자.
        private const char GrassSymbol = 'g';

        // 저장의 글자에 들어가면 안 되는 토막 (계절과 날씨를 저장하지 않는다는 기존 테스트가 글자로 센다).
        private const string SeasonFragment = "eason";
        private const string WeatherFragment = "eather";

        private const string ItemAssetPrefix = "/SO_Item_";
        private const string PetAssetPrefix = "/SO_Pet_";
        private const string PetSpritePrefix = "/SPR_Pet_";
        private const string AssetExtension = ".asset";
        private const string PngExtension = ".png";
        private const string PaintNamePrefix = "Pet_";
        private const string SulkPaintName = "Pet_Sulk";

        /// <summary>
        /// 종의 표: id, 야생으로 나타나는 지역과 칸, 먹는 것 다섯, 좋아하는 것, 머리의 가운데가 몸의 가운데에서 보는 쪽으로 나간 거리 (칸), 임시 그림의 색 둘 (몸, 곁들임).
        /// 이 순서가 번호이고 오브젝트의 순서이고 나타남의 주사위의 입력이다. 새 종은 끝에 붙인다 (앞의 순서가 바뀌면 모든 날의 나타남이 바뀐다).
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다.
        /// </summary>
        internal static PetSpec[] CreateSpecs()
        {
            return new[]
            {
                new PetSpec(
                    SparrowId, PlaceholderRegions.VillageId, new Vector2Int(29, 15),
                    new[] { "Dandelion", "Clover", "Berry", "Acorn", "Pinecone" }, "Berry", 0f,
                    new Color32(190, 150, 110, 255), new Color32(250, 240, 225, 255)),
                new PetSpec(
                    SquirrelId, PlaceholderRegions.FarmId, new Vector2Int(15, 11),
                    new[] { "Acorn", "Mushroom", "Pinecone", "Clover", "Carrot" }, "Acorn", 0.1f,
                    new Color32(215, 140, 80, 255), new Color32(250, 225, 190, 255)),
                new PetSpec(
                    OtterId, PlaceholderRegions.VillageId, new Vector2Int(16, 17),
                    new[] { "Minnow", "Carp", "Catfish", "Trout", "Smelt" }, "Minnow", 0.04f,
                    new Color32(140, 110, 90, 255), new Color32(235, 220, 200, 255)),
            };
        }

        /// <summary>
        /// 집에 머무는 친구가 앉는 후보 칸 열둘. 이 순서로 빈 첫 칸에 앉는다 (빈 집에서 셋은 남동쪽 구석에 모인다).
        /// 앞의 여섯은 어느 둘도 위아래로 붙지 않는다 (M11c S22b): 바로 아래 친구의 머리 위 표시와 말풍선이 윗칸 친구의 발에 닿았다.
        /// 전부 처음 집의 바닥이고 문·스폰·시설 앞이 아니다.
        /// </summary>
        internal static Vector2Int[] CreateHomeSpots()
        {
            return new[]
            {
                new Vector2Int(7, 1), new Vector2Int(6, 1), new Vector2Int(7, 3), new Vector2Int(1, 1),
                new Vector2Int(2, 1), new Vector2Int(1, 3), new Vector2Int(7, 2), new Vector2Int(6, 2),
                new Vector2Int(2, 2), new Vector2Int(1, 2), new Vector2Int(7, 4), new Vector2Int(6, 3),
            };
        }

        /// <summary>
        /// 왼손 조작일 때의 차례 (M10g 고침). 같은 열두 칸이고 서쪽 칸이 먼저다: 왼손 조작의 방은 화면의 오른쪽으로 붙고 스틱을 쥐는 엄지가 그 동쪽 위에 온다.
        /// 처음 집에서만 쓴다 (넓힌 집은 화면을 채워 서쪽 아래가 버튼 밑이라 오른손의 차례 그대로다). 오른손의 차례에서 동쪽과 서쪽의 짝을 맞바꿨다. 끝의 둘 (7, 4) (6, 3) 은 서쪽에 짝이 없어 (침대 앞) 그대로다. 앞의 여섯은 오른손과 같은 여섯이다.
        /// </summary>
        internal static Vector2Int[] CreateHomeSpotsLeft()
        {
            return new[]
            {
                new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 3), new Vector2Int(7, 1),
                new Vector2Int(6, 1), new Vector2Int(7, 3), new Vector2Int(1, 2), new Vector2Int(2, 2),
                new Vector2Int(6, 2), new Vector2Int(7, 2), new Vector2Int(7, 4), new Vector2Int(6, 3),
            };
        }

        internal static string GetPetAssetPath(string petId)
        {
            return PlaceholderWorldBuilder.DataFolder + PetAssetPrefix + petId + AssetExtension;
        }

        internal static string GetPetSpritePath(string petId)
        {
            return SpritesFolder + PetSpritePrefix + petId + PngExtension;
        }

        /// <summary>
        /// 표가 서로, 그리고 지도와 아이템·채집·주민·목장·요리·꾸미기의 표와 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다.
        /// 에셋을 건드리지 않는다.
        /// </summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] regions)
        {
            PetSpec[] specs = CreateSpecs();
            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();

            ValidateIds(specs, items);
            ValidateWildCells(specs, regions);
            ValidateWildCellsAwayFromOthers(specs, regions);
            ValidateFoods(specs, items);
            ValidateSeasons(specs);
            ValidateNumbers(TameFeeds, StartBond, MaxBond, BondPerHeart, FeedBond, FavoriteBond, MissCap, FollowSpeed);
            ValidateFoodPrices(specs, items);
            ValidateVisits(specs, Seed);
            ValidateHomeSpots(CreateHomeSpots(), regions);
            ValidateHomeSpots(CreateHomeSpotsLeft(), regions);
            ValidateSameSpots(CreateHomeSpots(), CreateHomeSpotsLeft());
            ValidateArt(specs);
        }

        /// <summary>그 종의 그림. 오른쪽을 본다. 모르는 id 면 InvalidOperationException.</summary>
        internal static Color32[] PaintPet(string petId)
        {
            PetSpec spec = FindSpec(CreateSpecs(), petId);
            if (spec == null)
            {
                throw Invalid("그림이 없는 애완동물이다: " + petId);
            }

            switch (petId)
            {
                case SparrowId:
                    return PaintSparrow(spec);
                case SquirrelId:
                    return PaintSquirrel(spec);
                case OtterId:
                    return PaintOtter(spec);
                default:
                    throw Invalid("그림이 없는 애완동물이다: " + petId);
            }
        }

        /// <summary>시무룩한 것의 머리 위에 뜨는 물방울.</summary>
        internal static Color32[] PaintSulk()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                ".......oo.......",
                "......oddo......",
                "......oddo......",
                ".....oddddo.....",
                ".....oldddo.....",
                "....oldddddo....",
                "....oddddddo....",
                "....oddddddo....",
                ".....oddddo.....",
                "......oooo......",
                "................",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                SulkPaintName, rows, "odl",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(110, 170, 235, 255),
                    new Color32(230, 240, 255, 255),
                });
        }

        /// <summary>종 셋과 물방울의 16 px 임시 스프라이트를 만든다 (게임은 화풍 그림을 쓴다. 클래스의 설명).</summary>
        internal static void BuildArt()
        {
            PetSpec[] specs = CreateSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                PlaceholderArt.CreateSprite(GetPetSpritePath(specs[i].Id), PaintPet(specs[i].Id));
            }

            PlaceholderArt.CreateSprite(SulkSpritePath, PaintSulk());
        }

        /// <summary>
        /// 종의 에셋(SO_Pet_*)과 수치의 에셋(SO_PetSettings_Main)을 표의 값으로 다시 쓴다.
        /// 아이템 에셋과 종의 화풍 그림·자세 모음 (PaintedCreatures.Build), 머리 위 표시가 먼저 있어야 한다.
        /// </summary>
        internal static void BuildDataAssets()
        {
            PetSpec[] specs = CreateSpecs();
            var definitions = new List<Object>();
            for (int i = 0; i < specs.Length; i++)
            {
                PetSpec spec = specs[i];
                var foods = new List<Object>();
                var foodPictures = new List<Object>();
                for (int food = 0; food < spec.FoodIds.Length; food++)
                {
                    foods.Add(LoadItem(spec.FoodIds[food]));
                    foodPictures.Add(LoadRequiredAsset<Sprite>(PaintedCreatures.FoodPicturePath(spec.FoodIds[food])));
                }

                var pet = LoadOrCreateAsset<PetDefinition>(GetPetAssetPath(spec.Id));
                SetString(pet, "_id", spec.Id);
                SetObject(pet, "_sprite", LoadRequiredAsset<Sprite>(PaintedCreatures.PetSpritePath(spec.Id, CatPose.Stand)));
                SetFloat(pet, "_height", PetHeight);
                SetFloat(pet, "_headOffset", spec.HeadOffset);
                SetObject(pet, "_poses", LoadRequiredAsset<CatPoseSet>(PaintedCreatures.PetPoseSetPath(spec.Id)));
                SetObject(pet, "_portrait", LoadRequiredAsset<Sprite>(PaintedCreatures.PetPortraitPath(spec.Id)));
                SetString(pet, "_regionId", spec.RegionId);
                SetVector2Int(pet, "_wildCell", spec.WildCell);
                SetObjectArray(pet, "_foods", foods);
                SetObjectArray(pet, "_foodPictures", foodPictures);
                SetObject(pet, "_favorite", LoadItem(spec.FavoriteId));
                definitions.Add(pet);
            }

            PlaceholderRegions.RegionSpec home = RequireRegion(PlaceholderRegions.CreateSpecs(), PlaceholderRegions.HomeId);

            var settings = LoadOrCreateAsset<PetSettings>(SettingsAssetPath);
            SetInt(settings, "_seed", Seed);
            SetObjectArray(settings, "_pets", definitions);
            SetInt(settings, "_tameFeeds", TameFeeds);
            SetInt(settings, "_startBond", StartBond);
            SetInt(settings, "_maxBond", MaxBond);
            SetInt(settings, "_bondPerHeart", BondPerHeart);
            SetInt(settings, "_feedBond", FeedBond);
            SetInt(settings, "_favoriteBond", FavoriteBond);
            SetInt(settings, "_missCap", MissCap);
            SetFloat(settings, "_followSpeed", FollowSpeed);
            SetVector2IntArray(settings, "_homeSpots", new List<Vector2Int>(CreateHomeSpots()));
            SetVector2IntArray(settings, "_homeSpotsLeft", new List<Vector2Int>(CreateHomeSpotsLeft()));

            // 왼손의 차례는 처음 집 (이 지도의 폭) 에서만 쓴다. 넓힌 집은 화면을 채워 서쪽 아래가 버튼 밑이다.
            SetInt(settings, "_homeSpotsLeftWidth", home.Rows[0].Length);

            // 가구를 놓지 않고 비워 두는 칸과 같다: 문, 스폰, 시설 앞.
            SetVector2IntArray(settings, "_homeAvoidCells", PlaceholderRegions.FindKeepClearCells(home));
            SetObject(settings, "_fedBadge", LoadRequiredAsset<Sprite>(PaintedCreatures.HeartMarkPath));
            SetObject(settings, "_sulkBadge", LoadRequiredAsset<Sprite>(PaintedCreatures.SulkMarkPath));
        }

        // ------------------------------------------------------------------ 검증

        // 1. 종이 하나 이상이고 id 가 비지 않고 겹치지 않는다. id 는 저장의 글자와 에셋 이름에 들어가고, 아이템의 id 와 겹치지 않는다.
        private static void ValidateIds(PetSpec[] specs, PlaceholderFarming.ItemSpec[] items)
        {
            if (specs.Length < 1)
            {
                throw Invalid("종이 하나도 없다");
            }

            var ids = new HashSet<string>();
            for (int i = 0; i < specs.Length; i++)
            {
                string id = specs[i].Id;
                RequireAsciiId(id, i);
                if (!ids.Add(id))
                {
                    throw Invalid("애완동물 id 가 겹친다: " + id);
                }

                if (id.Contains(SeasonFragment) || id.Contains(WeatherFragment))
                {
                    throw Invalid("애완동물 id 에 저장의 글자로 쓸 수 없는 토막이 있다: " + id);
                }

                if (FindItem(items, id) != null)
                {
                    throw Invalid("애완동물 id 가 아이템의 id 와 겹친다: " + id);
                }
            }
        }

        // 2. 야생의 칸은 바깥 지역의 지도에 직접 적힌 풀이고 (길·흙·마커가 아니다) 핫바가 가리지 않는 줄이다.
        private static void ValidateWildCells(PetSpec[] specs, PlaceholderRegions.RegionSpec[] regions)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                PetSpec spec = specs[i];
                PlaceholderRegions.RegionSpec region = FindRegion(regions, spec.RegionId);
                if (region == null)
                {
                    throw Invalid("애완동물 " + spec.Id + " 의 야생의 지역이 없다: " + spec.RegionId);
                }

                if (region.IsIndoor)
                {
                    throw Invalid("애완동물 " + spec.Id + " 의 야생의 지역이 실내다: " + spec.RegionId);
                }

                if (!IsGrass(region, spec.WildCell))
                {
                    throw Invalid("애완동물 " + spec.Id + " 의 야생의 칸이 풀이 아니다: " + spec.WildCell);
                }

                if (spec.WildCell.y < MinWildCellY)
                {
                    throw Invalid("애완동물 " + spec.Id + " 의 야생의 칸이 핫바에 가리는 줄에 있다: " + spec.WildCell);
                }
            }
        }

        // 3. 야생의 칸은 다른 것이 쓰는 칸이 아니다: 채집 자리, 주민의 일과 칸, 목장의 동물·산출물의 칸, 포털·스폰·시설 앞, 다른 종의 칸.
        private static void ValidateWildCellsAwayFromOthers(PetSpec[] specs, PlaceholderRegions.RegionSpec[] regions)
        {
            PlaceholderWilds.SpotSpec[] forageSpots = PlaceholderWilds.CreateSpots();
            PlaceholderResidents.ResidentSpec[] residents = PlaceholderResidents.CreateSpecs();
            PlaceholderRanch.SpotSpec[] ranchSpots = PlaceholderRanch.CreateSpots();
            for (int i = 0; i < specs.Length; i++)
            {
                PetSpec spec = specs[i];
                Vector2Int cell = spec.WildCell;
                for (int spot = 0; spot < forageSpots.Length; spot++)
                {
                    if (forageSpots[spot].RegionId == spec.RegionId && forageSpots[spot].Cell == cell)
                    {
                        throw Invalid("애완동물 " + spec.Id + " 의 야생의 칸이 채집 자리 " + spot + " 와 겹친다: " + cell);
                    }
                }

                for (int resident = 0; resident < residents.Length; resident++)
                {
                    if (residents[resident].RegionId == spec.RegionId && residents[resident].SlotCells.Contains(cell))
                    {
                        throw Invalid(
                            "애완동물 " + spec.Id + " 의 야생의 칸이 주민 " + residents[resident].Id + " 의 일과 칸과 겹친다: " + cell);
                    }
                }

                if (spec.RegionId == PlaceholderRegions.RanchId)
                {
                    for (int spot = 0; spot < ranchSpots.Length; spot++)
                    {
                        if (ranchSpots[spot].AnimalCell == cell || ranchSpots[spot].ProductCell == cell)
                        {
                            throw Invalid("애완동물 " + spec.Id + " 의 야생의 칸이 목장의 자리 " + spot + " 와 겹친다: " + cell);
                        }
                    }
                }

                PlaceholderRegions.RegionSpec region = RequireRegion(regions, spec.RegionId);
                if (PlaceholderRegions.FindKeepClearCells(region).Contains(cell))
                {
                    throw Invalid("애완동물 " + spec.Id + " 의 야생의 칸이 포털·스폰·시설 앞이다: " + cell);
                }

                for (int other = 0; other < i; other++)
                {
                    if (specs[other].RegionId == spec.RegionId && specs[other].WildCell == cell)
                    {
                        throw Invalid(
                            "애완동물 " + spec.Id + " 의 야생의 칸이 " + specs[other].Id + " 의 칸과 겹친다: " + cell);
                    }
                }
            }
        }

        // 4. 먹는 것은 다섯이고 겹치지 않고 전부 아이템 표의 수확물이다. 요리·가구·축사의 산출물은 먹지 않는다. 좋아하는 것은 그 가운데 하나다.
        private static void ValidateFoods(PetSpec[] specs, PlaceholderFarming.ItemSpec[] items)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                PetSpec spec = specs[i];
                if (spec.FoodIds == null || spec.FoodIds.Length != FoodCount)
                {
                    throw Invalid("애완동물 " + spec.Id + " 의 먹는 것이 " + FoodCount + "가지가 아니다");
                }

                var foods = new HashSet<string>();
                for (int food = 0; food < spec.FoodIds.Length; food++)
                {
                    string foodId = spec.FoodIds[food];
                    if (!foods.Add(foodId))
                    {
                        throw Invalid("애완동물 " + spec.Id + " 의 먹는 것이 겹친다: " + foodId);
                    }

                    PlaceholderFarming.ItemSpec item = FindItem(items, foodId);
                    if (item == null)
                    {
                        throw Invalid("애완동물 " + spec.Id + " 의 먹는 것이 아이템 표에 없다: " + foodId);
                    }

                    if (item.Kind != ItemKind.Produce)
                    {
                        throw Invalid("애완동물 " + spec.Id + " 의 먹는 것이 수확물이 아니다: " + foodId + " (" + item.Kind + ")");
                    }

                    if (PlaceholderCooking.IsDish(foodId))
                    {
                        throw Invalid("애완동물 " + spec.Id + " 의 먹는 것이 요리다: " + foodId);
                    }

                    if (PlaceholderDecor.IsFurniture(foodId))
                    {
                        throw Invalid("애완동물 " + spec.Id + " 의 먹는 것이 가구다: " + foodId);
                    }

                    if (PlaceholderRanch.IsProduct(foodId))
                    {
                        throw Invalid("애완동물 " + spec.Id + " 의 먹는 것이 축사의 산출물이다: " + foodId);
                    }
                }

                if (!foods.Contains(spec.FavoriteId))
                {
                    throw Invalid("애완동물 " + spec.Id + " 의 좋아하는 것이 먹는 것에 없다: " + spec.FavoriteId);
                }
            }
        }

        // 5. 계절마다 먹는 것 가운데 그 계절에 얻을 수 있는 것이 하나 이상이다 (채집물·물고기는 나는 계절, 작물은 심을 수 있는 계절).
        private static void ValidateSeasons(PetSpec[] specs)
        {
            PlaceholderFarming.CropSpec[] crops = PlaceholderFarming.CreateCropSpecs();
            PlaceholderWilds.WildSpec[] wilds = PlaceholderWilds.CreateSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                PetSpec spec = specs[i];
                for (int season = 0; season < GameCalendar.SeasonCount; season++)
                {
                    bool isFound = false;
                    for (int food = 0; food < spec.FoodIds.Length && !isFound; food++)
                    {
                        isFound = PlaceholderCooking.IsFoundInSeason(spec.FoodIds[food], season, crops, wilds);
                    }

                    if (!isFound)
                    {
                        throw Invalid("애완동물 " + spec.Id + " 의 먹는 것 가운데 그 계절에 얻을 수 있는 것이 없다: " + (Season)season);
                    }
                }
            }
        }

        // 6. 수치. 상수를 매개변수로 받는다 (상수끼리의 비교는 컴파일러가 닿지 않는 코드로 본다).
        private static void ValidateNumbers(
            int tameFeeds, int startBond, int maxBond, int bondPerHeart, int feedBond, int favoriteBond, int missCap,
            float followSpeed)
        {
            if (tameFeeds < 1)
            {
                throw Invalid("친구가 되는 먹이의 수가 1 보다 작다: " + tameFeeds);
            }

            if (startBond < 0 || startBond > maxBond)
            {
                throw Invalid("처음 친밀도가 0 이상 " + maxBond + " 이하가 아니다: " + startBond);
            }

            if (bondPerHeart < 1 || maxBond % bondPerHeart != 0)
            {
                throw Invalid("친밀도의 상한이 하트의 크기로 나누어떨어지지 않는다: " + maxBond + " / " + bondPerHeart);
            }

            if (feedBond < 1 || favoriteBond < feedBond)
            {
                throw Invalid("먹이의 친밀도가 1 이상이고 좋아하는 것이 그 이상이어야 한다: " + feedBond + ", " + favoriteBond);
            }

            if (missCap < 0)
            {
                throw Invalid("굶음의 내림 상한이 음수다: " + missCap);
            }

            if (followSpeed <= CatSpeed)
            {
                throw Invalid("따라가는 걸음이 고양이의 속도 " + CatSpeed + " 보다 크지 않다: " + followSpeed);
            }
        }

        // 6 (이어서). 먹는 것의 파는 값은 전부 요리의 확인 문턱 아래다.
        private static void ValidateFoodPrices(PetSpec[] specs, PlaceholderFarming.ItemSpec[] items)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                PetSpec spec = specs[i];
                for (int food = 0; food < spec.FoodIds.Length; food++)
                {
                    PlaceholderFarming.ItemSpec item = FindItem(items, spec.FoodIds[food]);
                    if (item.SellPrice > MaxFoodSellPrice)
                    {
                        throw Invalid(
                            "애완동물 " + spec.Id + " 의 먹는 것의 파는 값이 " + MaxFoodSellPrice + " 보다 크다: " + item.Id + " = "
                            + item.SellPrice);
                    }
                }
            }
        }

        // 7. 나타남: 종마다 날 1 에는 오지 않고 날 2~7 가운데 정확히 이틀을 온다 (씨앗이 첫 주의 이틀을 날 1 에 두지 않는다).
        private static void ValidateVisits(PetSpec[] specs, int seed)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                if (PetVisits.IsVisitDay(FirstDay, i, seed))
                {
                    throw Invalid("애완동물 " + specs[i].Id + " 가 날 " + FirstDay + " 에 온다 (씨앗 " + seed + ")");
                }

                int visits = 0;
                for (int day = PetVisits.FirstVisitDay; day <= PetVisits.DaysPerWeek; day++)
                {
                    if (PetVisits.IsVisitDay(day, i, seed))
                    {
                        visits++;
                    }
                }

                if (visits != PetVisits.VisitsPerWeek)
                {
                    throw Invalid(
                        "애완동물 " + specs[i].Id + " 가 첫 주에 오는 날이 " + PetVisits.VisitsPerWeek + "일이 아니다 (씨앗 " + seed
                        + "): " + visits);
                }
            }
        }

        // 8. 집의 후보 칸은 열둘이고 겹치지 않고, 전부 처음 집의 바닥이고, 비워 두는 칸(문·스폰·시설 앞)과 문 바로 안의 스폰의 좌우가 아니다.
        private static void ValidateHomeSpots(Vector2Int[] spots, PlaceholderRegions.RegionSpec[] regions)
        {
            if (spots.Length != HomeSpotCount)
            {
                throw Invalid("집의 후보 칸이 " + HomeSpotCount + "칸이 아니다: " + spots.Length);
            }

            PlaceholderRegions.RegionSpec home = RequireRegion(regions, PlaceholderRegions.HomeId);
            List<Vector2Int> floor = PlaceholderRegions.FindFloorCells(home);
            List<Vector2Int> keepClear = PlaceholderRegions.FindKeepClearCells(home);
            Vector2Int doorSpawn = FindDefaultSpawnCell(home);
            var used = new HashSet<Vector2Int>();
            for (int i = 0; i < spots.Length; i++)
            {
                Vector2Int spot = spots[i];
                if (!used.Add(spot))
                {
                    throw Invalid("집의 후보 칸이 겹친다: " + spot);
                }

                if (!floor.Contains(spot))
                {
                    throw Invalid("집의 후보 칸이 처음 집의 바닥이 아니다: " + spot);
                }

                if (keepClear.Contains(spot))
                {
                    throw Invalid("집의 후보 칸이 비워 두는 칸이다: " + spot);
                }

                if (spot == doorSpawn + Vector2Int.left || spot == doorSpawn + Vector2Int.right)
                {
                    throw Invalid("집의 후보 칸이 문 바로 안의 스폰 " + doorSpawn + " 의 옆이다: " + spot);
                }
            }
        }

        // 8b. 왼손의 차례는 오른손과 같은 칸들이고, 위아래로 붙지 않는 앞의 여섯도 같은 여섯이다 (차례만 다르다).
        private static void ValidateSameSpots(Vector2Int[] spots, Vector2Int[] leftSpots)
        {
            var all = new HashSet<Vector2Int>(spots);
            var front = new HashSet<Vector2Int>();
            for (int i = 0; i < StackFreeSpotCount && i < spots.Length; i++)
            {
                front.Add(spots[i]);
            }

            for (int i = 0; i < leftSpots.Length; i++)
            {
                if (!all.Contains(leftSpots[i]))
                {
                    throw Invalid("왼손의 후보 칸이 오른손의 후보에 없다: " + leftSpots[i]);
                }

                if (i < StackFreeSpotCount && !front.Contains(leftSpots[i]))
                {
                    throw Invalid("왼손의 앞 " + StackFreeSpotCount + "칸이 오른손의 앞 칸이 아니다: " + leftSpots[i]);
                }
            }
        }

        // 9. 그림을 메모리에만 그려 본다. 같은 그림이 둘이면 화면에서 구분할 수 없다.
        private static void ValidateArt(PetSpec[] specs)
        {
            int pixelCount = PlaceholderArt.TileSize * PlaceholderArt.TileSize;
            var paintings = new List<Color32[]>();
            for (int i = 0; i < specs.Length; i++)
            {
                Color32[] pixels = PaintPet(specs[i].Id);
                if (pixels.Length != pixelCount)
                {
                    throw Invalid("애완동물 " + specs[i].Id + " 의 그림이 " + pixelCount + " 픽셀이 아니다: " + pixels.Length);
                }

                for (int other = 0; other < paintings.Count; other++)
                {
                    if (PlaceholderFarming.AreSamePixels(paintings[other], pixels))
                    {
                        throw Invalid("애완동물의 그림 둘이 같다: " + specs[other].Id + ", " + specs[i].Id);
                    }
                }

                paintings.Add(pixels);
            }

            int sulkPixels = PaintSulk().Length;
            if (sulkPixels != pixelCount)
            {
                throw Invalid("물방울의 그림이 " + pixelCount + " 픽셀이 아니다: " + sulkPixels);
            }
        }

        // id 는 저장 파일과 에셋 이름에 들어간다. 영어 글자와 숫자만 쓴다.
        private static void RequireAsciiId(string id, int index)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw Invalid(index + "번째 종에 id 가 없다");
            }

            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                bool isDigit = c >= '0' && c <= '9';
                if (!isLetter && !isDigit)
                {
                    throw Invalid("애완동물 id 에 영어 글자와 숫자가 아닌 글자가 있다: " + id);
                }
            }
        }

        private static PetSpec FindSpec(PetSpec[] specs, string petId)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                if (specs[i].Id == petId)
                {
                    return specs[i];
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

        private static PlaceholderRegions.RegionSpec RequireRegion(PlaceholderRegions.RegionSpec[] regions, string regionId)
        {
            PlaceholderRegions.RegionSpec region = FindRegion(regions, regionId);
            if (region == null)
            {
                throw Invalid("지역이 없다: " + regionId);
            }

            return region;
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

        // 지역의 기본 스폰의 칸. 집의 기본 스폰은 문 바로 안의 자리다.
        private static Vector2Int FindDefaultSpawnCell(PlaceholderRegions.RegionSpec region)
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
            return new InvalidOperationException("[PlaceholderPets] " + problem);
        }

        // ------------------------------------------------------------------ 에셋 도우미

        private static ItemDefinition LoadItem(string itemId)
        {
            return LoadRequiredAsset<ItemDefinition>(
                PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + itemId + AssetExtension);
        }

        // Vector2Int 하나를 쓴다 (EditorAssetUtil 에는 배열의 것만 있다).
        private static void SetVector2Int(Object target, string propertyName, Vector2Int value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(target.GetType().Name + " 에 직렬화 필드가 없다: " + propertyName);
            }

            property.vector2IntValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ 그림

        // 작고 둥근 갈색 참새. 밝은 배, 작은 부리, 가는 다리 둘.
        private static Color32[] PaintSparrow(PetSpec spec)
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                ".....oooo.......",
                "....obbbbo......",
                "...obbbbebo.....",
                "...obbbbbbkk....",
                "..obbbbaabo.....",
                ".obbbbaaaao.....",
                ".oobbbaaaao.....",
                "...obbbaaao.....",
                "....oooooo......",
                ".....o..o.......",
                "................",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                PaintNamePrefix + spec.Id, rows, "obaek",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), spec.BodyColor, spec.AccentColor, CreateEyeColor(),
                    new Color32(240, 170, 60, 255),
                });
        }

        // 왼쪽에 세운 큰 꼬리, 오른쪽에 귀 둘과 머리. 밝은 배.
        private static Color32[] PaintSquirrel(PetSpec spec)
        {
            string[] rows =
            {
                "................",
                "..ooo...........",
                ".obbbo..........",
                ".obabo.....o.o..",
                ".obabo....obobo.",
                ".obabo...obbbbo.",
                ".obbabo..obbebo.",
                "..obaboooobbbbo.",
                "...obbbbbbaabo..",
                "...obbbbbaaabo..",
                "....obbbbaaabo..",
                ".....obbbbaao...",
                ".....oooooooo...",
                "................",
                "................",
                "................",
            };

            return PaintFourColors(spec, rows);
        }

        // 길게 엎드린 수달. 왼쪽에 꼬리, 오른쪽에 둥근 귀 둘과 얼굴. 밝은 주둥이와 배.
        private static Color32[] PaintOtter(PetSpec spec)
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "................",
                "......oo....oo..",
                ".....obboooobbo.",
                ".....obbbbbbbbo.",
                ".....obebbbbebo.",
                "..oooobbaaaabbo.",
                ".obbbbbbaaaabo..",
                "obbbbbbbbaabbo..",
                ".obbbbbbbbbbbo..",
                ".oooooooooooo...",
                "................",
                "................",
                "................",
            };

            return PaintFourColors(spec, rows);
        }

        // 외곽선, 몸, 곁들임, 눈의 네 색으로 그린다.
        private static Color32[] PaintFourColors(PetSpec spec, string[] rows)
        {
            return PlaceholderFarming.PaintRows(
                PaintNamePrefix + spec.Id, rows, "obae",
                new[] { PlaceholderFarming.CreateOutlineColor(), spec.BodyColor, spec.AccentColor, CreateEyeColor() });
        }

        private static Color32 CreateEyeColor()
        {
            return new Color32(40, 35, 35, 255);
        }

        /// <summary>종의 표의 한 줄. 칸은 그 지역의 칸이다.</summary>
        internal sealed class PetSpec
        {
            public PetSpec(
                string id, string regionId, Vector2Int wildCell, string[] foodIds, string favoriteId, float headOffset,
                Color32 bodyColor, Color32 accentColor)
            {
                Id = id;
                RegionId = regionId;
                WildCell = wildCell;
                FoodIds = foodIds;
                FavoriteId = favoriteId;
                HeadOffset = headOffset;
                BodyColor = bodyColor;
                AccentColor = accentColor;
            }

            public string Id { get; }
            public string RegionId { get; }
            public Vector2Int WildCell { get; }

            /// <summary>먹는 것 다섯. 이 순서가 에셋의 배열 순서다.</summary>
            public string[] FoodIds { get; }

            /// <summary>먹는 것 가운데 하나. 친밀도가 더 오른다.</summary>
            public string FavoriteId { get; }

            /// <summary>머리의 가운데가 몸의 가운데에서 보는 쪽으로 나간 거리 (칸). 머리 위의 표시와 말풍선이 그 위에 뜬다.</summary>
            public float HeadOffset { get; }

            /// <summary>그림의 몸 색.</summary>
            public Color32 BodyColor { get; }

            /// <summary>그림의 곁들임 색 (배, 주둥이).</summary>
            public Color32 AccentColor { get; }
        }
    }
}
