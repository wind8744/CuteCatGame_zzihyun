using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 의뢰와 축사의 표와 그 검증, 임시 그림. 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// 지금은 축사의 산출물(달걀, 우유)의 표와 아이콘 둘, 의뢰 묶음의 표와 그 에셋(SO_Quest_Barn)이다. 아이템 에셋과 아이콘 파일은 PlaceholderFarming 이 만든다.
    /// </summary>
    internal static class PlaceholderRanch
    {
        internal const string QuestAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_Quest_Barn.asset";

        /// <summary>게시판 창의 아이템 줄 수. 의뢰의 줄은 이보다 많을 수 없다.</summary>
        internal const int QuestRowCount = 4;

        private const string EggId = "Egg";
        private const string MilkId = "Milk";
        private const int EggSellPrice = 30;
        private const int MilkSellPrice = 80;
        private const string QuestId = "Barn";
        private const int QuestCoins = 500;
        private const string ItemAssetPrefix = "/SO_Item_";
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

        /// <summary>표가 서로, 그리고 농사와 낚시·채집의 표와 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] regions)
        {
            ProductSpec[] products = CreateProducts();

            ValidateProducts(products);
            ValidateQuest(CreateQuest(), products);
            ValidateArt(products);
        }

        /// <summary>의뢰 묶음의 에셋을 표의 값으로 다시 쓴다. 아이템 에셋이 먼저 있어야 한다.</summary>
        internal static void BuildDataAssets()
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

        // 그림을 메모리에만 그려 본다. 같은 그림이 둘이면 화면에서 구분할 수 없다.
        // 게시판은 그것이 놓이는 벽, 그리고 같은 모양의 다른 대상(좌판, 출하 상자)과 달라야 한다.
        private static void ValidateArt(ProductSpec[] products)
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
    }
}
