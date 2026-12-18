using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 도감의 표(분류와 그 칸)를 만든다. 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// 주민과 애완동물의 칸은 그 표(PlaceholderResidents, PlaceholderPets)의 순서를 그대로 따르고, 주민의 표시는 좋아하는 선물 전부다.
    /// 에셋은 SO_AlmanacSettings_Main 하나다. 아이템·주민·애완동물의 에셋이 먼저 있어야 한다. 창과 씬의 오브젝트는 PlaceholderScenes 가 만든다.
    /// </summary>
    internal static class PlaceholderAlmanac
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_AlmanacSettings_Main.asset";

        /// <summary>창의 탭 수.</summary>
        internal const int MaxCategories = 8;

        /// <summary>창의 칸 수 (5 × 2).</summary>
        internal const int MaxCells = 10;

        /// <summary>칸 하나의 표시 수.</summary>
        internal const int MaxMarks = 10;

        /// <summary>주민 셋이 좋아하는 선물의 쌍의 수 (10 + 8 + 8). 주민의 분류를 다 채우려면 전부 알아내야 한다.</summary>
        internal const int FavoriteGiftTotal = 26;

        private const string ItemAssetPrefix = "/SO_Item_";
        private const string AssetExtension = ".asset";

        // 기념 가구가 없는 분류의 값. 표의 분류는 전부 기념 가구가 있다 (검증 V6 이 본다).
        private const string NoTrophy = null;

        // 물건이 아닌 분류의 칸은 다른 표에서 온다.
        private const string[] NoItems = null;

        // 화면 글자는 영어와 숫자만이다 (폰트에 한글이 없다). 보이는 ASCII 의 범위.
        private const char FirstPrintableAscii = ' ';
        private const char LastPrintableAscii = '~';

        /// <summary>
        /// 분류의 표: 제목, 종류, 칸의 아이템 id 들, 기념 가구. 이 순서가 탭의 순서이고 칸의 순서다.
        /// 칸의 순서는 카탈로그의 순서와 같다. 기념 가구는 PlaceholderDecor 의 가구의 표에 있는 것이고 어느 분류의 칸도 아니다.
        /// </summary>
        internal static CategorySpec[] CreateCategories()
        {
            return new[]
            {
                new CategorySpec(
                    "Crops", AlmanacCategoryKind.Items,
                    new[] { "Catnip", "Carrot", "Pumpkin", "Tomato", "Radish", "Cabbage" }, "TrophyCrops"),
                new CategorySpec(
                    "Fish", AlmanacCategoryKind.Items,
                    new[] { "Minnow", "Carp", "Catfish", "Trout", "Smelt" }, "TrophyFish"),
                new CategorySpec(
                    "Forage", AlmanacCategoryKind.Items,
                    new[] { "Dandelion", "Clover", "Berry", "Acorn", "Mushroom", "Pinecone" }, "TrophyForage"),
                new CategorySpec(
                    "Ranch", AlmanacCategoryKind.Items,
                    new[] { "Egg", "Milk", "Cheese", "PickledEgg", "AgedCheese" }, "TrophyRanch"),
                new CategorySpec(
                    "Dishes", AlmanacCategoryKind.Items,
                    new[]
                    {
                        "FishSkewer", "Salad", "HotPot", "Pudding", "CatnipCookie", "CarrotCake", "CheeseOmelet", "EggSalad",
                    },
                    "TrophyDishes"),
                new CategorySpec(
                    "Furniture", AlmanacCategoryKind.Items,
                    new[]
                    {
                        "Chair", "Table", "Rug", "PlantPot", "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree",
                    },
                    "TrophyFurniture"),
                new CategorySpec("Pets", AlmanacCategoryKind.Pets, NoItems, "TrophyPets"),
                new CategorySpec("Neighbors", AlmanacCategoryKind.Residents, NoItems, "TrophyResidents"),
            };
        }

        /// <summary>그 주민의 칸에 놓이는 선물의 표시: 아주 좋아하는 것이 앞, 좋아하는 것이 뒤. 표의 순서 그대로다 (호출마다 새 배열).</summary>
        internal static string[] CreateGiftIds(PlaceholderResidents.ResidentSpec resident)
        {
            var giftIds = new List<string>(resident.LovedGiftIds);
            giftIds.AddRange(resident.LikedGiftIds);
            return giftIds.ToArray();
        }

        /// <summary>
        /// 분류의 표가 아이템·주민·애완동물의 표와 맞고 창에 들어가는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다. 에셋을 건드리지 않는다.
        /// 필요한 표는 안에서 읽는다. 아이템, 가구, 주민, 애완동물의 표가 맞은 뒤에 부른다.
        /// </summary>
        internal static void Validate()
        {
            CategorySpec[] categories = CreateCategories();
            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();
            PlaceholderResidents.ResidentSpec[] residents = PlaceholderResidents.CreateSpecs();
            PlaceholderPets.PetSpec[] pets = PlaceholderPets.CreateSpecs();

            ValidateTitles(categories);
            ValidateCells(categories, items, residents.Length, pets.Length);
            ValidateCoverage(categories, items);
            ValidateGifts(categories, items, residents);
            ValidateTrophies(categories);
        }

        /// <summary>도감의 에셋(SO_AlmanacSettings_Main)을 표의 값으로 다시 쓴다. 아이템·주민·애완동물의 에셋이 먼저 있어야 한다.</summary>
        internal static void BuildDataAssets()
        {
            CategorySpec[] specs = CreateCategories();
            PlaceholderResidents.ResidentSpec[] residentSpecs = PlaceholderResidents.CreateSpecs();
            PlaceholderPets.PetSpec[] petSpecs = PlaceholderPets.CreateSpecs();
            var settings = LoadOrCreateAsset<AlmanacSettings>(SettingsAssetPath);
            var serialized = new SerializedObject(settings);
            SerializedProperty categories = RequireProperty(serialized, "_categories");
            SerializedProperty residents = RequireProperty(serialized, "_residents");
            SerializedProperty pets = RequireProperty(serialized, "_pets");

            // 앞부분의 값이 같은 채로 길이만 줄이면 Unity 6.6 이 적용하지 않는다 (실측). 먼저 비우고 한 번 적용한다.
            categories.ClearArray();
            residents.ClearArray();
            pets.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            categories.arraySize = specs.Length;
            for (int i = 0; i < specs.Length; i++)
            {
                CategorySpec spec = specs[i];
                SerializedProperty category = categories.GetArrayElementAtIndex(i);
                RequireRelative(category, "_title").stringValue = spec.Title;

                // 값이 0 부터 빈 곳 없이 이어지는 enum 이라 번호가 곧 값이다.
                RequireRelative(category, "_kind").enumValueIndex = (int)spec.Kind;

                // 늘어난 원소는 앞 원소의 값을 베껴 온다. 목록을 비우고 다시 채운다.
                SerializedProperty cells = RequireRelative(category, "_items");
                cells.ClearArray();
                cells.arraySize = spec.ItemIds.Length;
                for (int cell = 0; cell < spec.ItemIds.Length; cell++)
                {
                    SetReference(cells.GetArrayElementAtIndex(cell), LoadItem(spec.ItemIds[cell]), spec.Title);
                }

                SerializedProperty trophy = RequireRelative(category, "_trophy");
                if (spec.TrophyId == NoTrophy)
                {
                    trophy.objectReferenceValue = null;
                }
                else
                {
                    SetReference(trophy, LoadItem(spec.TrophyId), spec.Title);
                }
            }

            // 주민의 칸: 정의, 그림, 좋아하는 선물의 표시. 주민의 표의 순서다.
            residents.arraySize = residentSpecs.Length;
            for (int i = 0; i < residentSpecs.Length; i++)
            {
                PlaceholderResidents.ResidentSpec spec = residentSpecs[i];
                SerializedProperty resident = residents.GetArrayElementAtIndex(i);
                SetReference(
                    RequireRelative(resident, "_resident"),
                    LoadRequiredAsset<ResidentDefinition>(PlaceholderResidents.GetResidentAssetPath(spec.Id)), spec.Id);
                SetReference(
                    RequireRelative(resident, "_sprite"),
                    LoadRequiredAsset<Sprite>(PlaceholderResidents.GetSpritePath(spec.Id)), spec.Id);

                string[] giftIds = CreateGiftIds(spec);
                SerializedProperty gifts = RequireRelative(resident, "_gifts");
                gifts.ClearArray();
                gifts.arraySize = giftIds.Length;
                for (int gift = 0; gift < giftIds.Length; gift++)
                {
                    SetReference(gifts.GetArrayElementAtIndex(gift), LoadItem(giftIds[gift]), spec.Id);
                }
            }

            // 애완동물의 칸: 종의 표의 순서다.
            pets.arraySize = petSpecs.Length;
            for (int i = 0; i < petSpecs.Length; i++)
            {
                string petId = petSpecs[i].Id;
                SetReference(
                    pets.GetArrayElementAtIndex(i),
                    LoadRequiredAsset<PetDefinition>(PlaceholderPets.GetPetAssetPath(petId)), petId);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ 검증

        // V4. 제목은 비어 있지 않고 ASCII 이고 서로 다르다. 분류의 수가 창의 탭 수를 넘지 않는다.
        private static void ValidateTitles(CategorySpec[] categories)
        {
            if (categories.Length > MaxCategories)
            {
                throw Invalid("분류가 창의 탭 " + MaxCategories + "개보다 많다: " + categories.Length);
            }

            var titles = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < categories.Length; i++)
            {
                string title = categories[i].Title;
                if (string.IsNullOrEmpty(title))
                {
                    throw Invalid(i + "번째 분류에 제목이 없다");
                }

                for (int c = 0; c < title.Length; c++)
                {
                    if (title[c] < FirstPrintableAscii || title[c] > LastPrintableAscii)
                    {
                        throw Invalid("분류의 제목에 영어 글자가 아닌 글자가 있다: " + title);
                    }
                }

                if (!titles.Add(title))
                {
                    throw Invalid("분류의 제목이 겹친다: " + title);
                }
            }
        }

        // V2·V3·V5. 분류마다 칸이 하나 이상이고 창의 칸 수를 넘지 않는다. 칸의 아이템은 전부 아이템 표에 있고 분류 안에서 겹치지 않는다.
        // 주민과 애완동물의 분류는 많아야 하나씩이고, 칸은 그 표의 줄의 수다 (아이템을 따로 적지 않는다).
        private static void ValidateCells(
            CategorySpec[] categories, PlaceholderFarming.ItemSpec[] items, int residentCount, int petCount)
        {
            int petCategories = 0;
            int residentCategories = 0;
            for (int i = 0; i < categories.Length; i++)
            {
                CategorySpec category = categories[i];
                int cellCount = category.ItemIds.Length;
                if (category.Kind != AlmanacCategoryKind.Items)
                {
                    if (cellCount != 0)
                    {
                        throw Invalid("분류 " + category.Title + " 는 물건의 분류가 아닌데 아이템이 적혀 있다: " + cellCount);
                    }

                    if (category.Kind == AlmanacCategoryKind.Pets)
                    {
                        petCategories++;
                        cellCount = petCount;
                    }
                    else
                    {
                        residentCategories++;
                        cellCount = residentCount;
                    }
                }

                if (petCategories > 1 || residentCategories > 1)
                {
                    throw Invalid("분류 " + category.Title + " 와 같은 종류의 분류가 이미 있다: " + category.Kind);
                }

                if (cellCount < 1 || cellCount > MaxCells)
                {
                    throw Invalid("분류 " + category.Title + " 의 칸이 1 이상 " + MaxCells + " 이하가 아니다: " + cellCount);
                }

                // 물건이 아닌 분류는 적힌 아이템이 없다.
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int cell = 0; cell < category.ItemIds.Length; cell++)
                {
                    string itemId = category.ItemIds[cell];
                    if (string.IsNullOrEmpty(itemId))
                    {
                        throw Invalid("분류 " + category.Title + " 의 " + cell + "번째 칸에 id 가 없다");
                    }

                    if (FindItem(items, itemId) == null)
                    {
                        throw Invalid("분류 " + category.Title + " 의 칸이 아이템 표에 없다: " + itemId);
                    }

                    if (!seen.Add(itemId))
                    {
                        throw Invalid("분류 " + category.Title + " 안에서 칸이 겹친다: " + itemId);
                    }
                }
            }
        }

        // V1. 수확물(작물, 물고기, 채집물, 축사의 산출물, 요리)과 기념 가구가 아닌 가구는 전부 정확히 한 분류에 있다.
        // 도구, 씨앗, 기념 가구는 어느 분류에도 없다.
        private static void ValidateCoverage(CategorySpec[] categories, PlaceholderFarming.ItemSpec[] items)
        {
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < categories.Length; i++)
            {
                CategorySpec category = categories[i];
                for (int cell = 0; cell < category.ItemIds.Length; cell++)
                {
                    string itemId = category.ItemIds[cell];
                    PlaceholderFarming.ItemSpec item = FindItem(items, itemId);
                    if (!IsCollectible(item))
                    {
                        throw Invalid("분류 " + category.Title + " 에 수집물이 아닌 아이템이 있다: " + itemId + " (" + item.Kind + ")");
                    }

                    if (owners.TryGetValue(itemId, out string owner))
                    {
                        throw Invalid("아이템 " + itemId + " 이 두 분류에 있다: " + owner + ", " + category.Title);
                    }

                    owners.Add(itemId, category.Title);
                }
            }

            for (int i = 0; i < items.Length; i++)
            {
                if (IsCollectible(items[i]) && !owners.ContainsKey(items[i].Id))
                {
                    throw Invalid("아이템 " + items[i].Id + " (" + items[i].Kind + ") 이 어느 분류에도 없다");
                }
            }
        }

        // V5. 주민마다 표시는 아주 좋아하는 것과 좋아하는 것 전부이고 (CreateGiftIds 가 그 둘만 잇는다) 칸의 표시 수를 넘지 않는다.
        // 표시의 아이템은 겹치지 않고, 도감의 물건의 칸에 있는 수확물이다 (선물이 되는 것은 수확물뿐이다). 쌍의 합은 정해진 수다.
        private static void ValidateGifts(
            CategorySpec[] categories, PlaceholderFarming.ItemSpec[] items, PlaceholderResidents.ResidentSpec[] residents)
        {
            var cells = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < categories.Length; i++)
            {
                cells.UnionWith(categories[i].ItemIds);
            }

            var residentIds = new HashSet<string>(StringComparer.Ordinal);
            int total = 0;
            for (int i = 0; i < residents.Length; i++)
            {
                PlaceholderResidents.ResidentSpec resident = residents[i];
                if (string.IsNullOrEmpty(resident.Id) || !residentIds.Add(resident.Id))
                {
                    throw Invalid(i + "번째 주민의 id 가 없거나 겹친다: " + resident.Id);
                }

                string[] giftIds = CreateGiftIds(resident);
                if (giftIds.Length > MaxMarks)
                {
                    throw Invalid("주민 " + resident.Id + " 의 좋아하는 선물이 칸의 표시 " + MaxMarks + "개보다 많다: " + giftIds.Length);
                }

                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int gift = 0; gift < giftIds.Length; gift++)
                {
                    string itemId = giftIds[gift];
                    PlaceholderFarming.ItemSpec item = string.IsNullOrEmpty(itemId) ? null : FindItem(items, itemId);
                    if (item == null)
                    {
                        throw Invalid("주민 " + resident.Id + " 의 선물이 아이템 표에 없다: " + itemId);
                    }

                    if (item.Kind != ItemKind.Produce)
                    {
                        throw Invalid("주민 " + resident.Id + " 의 선물이 수확물이 아니다 (선물할 수 없다): " + itemId + " (" + item.Kind + ")");
                    }

                    if (!cells.Contains(itemId))
                    {
                        throw Invalid("주민 " + resident.Id + " 의 선물이 도감의 물건의 칸에 없다: " + itemId);
                    }

                    if (!seen.Add(itemId))
                    {
                        throw Invalid("주민 " + resident.Id + " 의 선물이 겹친다 (아주 좋아하는 것과 좋아하는 것에 함께 있다): " + itemId);
                    }
                }

                total += giftIds.Length;
            }

            if (total != FavoriteGiftTotal)
            {
                throw Invalid("좋아하는 선물의 쌍이 " + FavoriteGiftTotal + "개가 아니다: " + total);
            }
        }

        // V6. 분류마다 기념 가구가 있고 서로 다르다. 전부 가구의 표의 기념 가구이고, 그 표의 기념 가구가 전부 쓰인다.
        private static void ValidateTrophies(CategorySpec[] categories)
        {
            var used = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < categories.Length; i++)
            {
                CategorySpec category = categories[i];
                if (string.IsNullOrEmpty(category.TrophyId))
                {
                    throw Invalid("분류 " + category.Title + " 에 기념 가구가 없다");
                }

                if (!PlaceholderDecor.IsTrophy(category.TrophyId))
                {
                    throw Invalid("분류 " + category.Title + " 의 기념 가구가 가구의 표의 기념 가구가 아니다: " + category.TrophyId);
                }

                if (!used.Add(category.TrophyId))
                {
                    throw Invalid("기념 가구가 두 분류에 있다: " + category.TrophyId);
                }
            }

            PlaceholderDecor.FurnitureSpec[] furniture = PlaceholderDecor.CreateFurniture();
            for (int i = 0; i < furniture.Length; i++)
            {
                if (furniture[i].IsTrophy && !used.Contains(furniture[i].Id))
                {
                    throw Invalid("기념 가구 " + furniture[i].Id + " 를 주는 분류가 없다");
                }
            }
        }

        // 도감의 칸이 되는 아이템: 수확물과 가구. 기념 가구는 칸이 아니다 (받는 것이지 모으는 것이 아니다).
        // 축제 가구도 칸이 아니다 (축제를 놓쳐도 도감을 채울 수 있다).
        private static bool IsCollectible(PlaceholderFarming.ItemSpec item)
        {
            if (item.Kind == ItemKind.Produce)
            {
                return true;
            }

            return item.Kind == ItemKind.Furniture && !PlaceholderDecor.IsTrophy(item.Id)
                && !PlaceholderDecor.IsFestival(item.Id);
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

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("도감의 표가 틀렸다: " + problem);
        }

        // ------------------------------------------------------------------ 에셋

        private static ItemDefinition LoadItem(string itemId)
        {
            return LoadRequiredAsset<ItemDefinition>(PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + itemId + AssetExtension);
        }

        private static SerializedProperty RequireProperty(SerializedObject serialized, string propertyName)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(
                    serialized.targetObject.GetType().Name + " 에 직렬화 필드가 없다: " + propertyName);
            }

            return property;
        }

        private static SerializedProperty RequireRelative(SerializedProperty parent, string propertyName)
        {
            SerializedProperty property = parent.FindPropertyRelative(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(parent.propertyPath + " 에 직렬화 필드가 없다: " + propertyName);
            }

            return property;
        }

        // 필드 타입과 맞지 않는 값은 예외 없이 비워진다. 들어갔는지 바로 확인한다.
        private static void SetReference(SerializedProperty property, Object value, string owner)
        {
            property.objectReferenceValue = value;
            if (property.objectReferenceValue != value)
            {
                throw new InvalidOperationException(
                    owner + " 의 " + property.propertyPath + " 에 값을 넣을 수 없다: " + value.name);
            }
        }

        // ------------------------------------------------------------------ 표의 타입

        /// <summary>분류 표의 한 줄.</summary>
        internal sealed class CategorySpec
        {
            internal CategorySpec(string title, AlmanacCategoryKind kind, string[] itemIds, string trophyId)
            {
                Title = title;
                Kind = kind;
                ItemIds = itemIds ?? new string[0];
                TrophyId = trophyId;
            }

            /// <summary>탭에 적히는 제목.</summary>
            public string Title { get; }

            public AlmanacCategoryKind Kind { get; }

            /// <summary>칸의 아이템 id 들. 물건의 분류가 아니면 빈 배열 (칸은 주민이나 애완동물의 표에서 온다).</summary>
            public string[] ItemIds { get; }

            /// <summary>다 채우면 받는 기념 가구의 id. 없으면 null.</summary>
            public string TrophyId { get; }
        }
    }
}
