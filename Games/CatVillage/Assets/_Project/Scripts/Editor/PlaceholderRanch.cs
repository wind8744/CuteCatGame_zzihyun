using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 의뢰와 축사의 표와 그 검증, 임시 그림. 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// 지금은 축사의 산출물(달걀, 우유)의 표와 아이콘 둘이다. 아이템 에셋과 아이콘 파일은 PlaceholderFarming 이 만든다.
    /// </summary>
    internal static class PlaceholderRanch
    {
        private const string EggId = "Egg";
        private const string MilkId = "Milk";
        private const int EggSellPrice = 30;
        private const int MilkSellPrice = 80;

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

        /// <summary>표가 서로, 그리고 농사와 낚시·채집의 표와 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] regions)
        {
            ProductSpec[] products = CreateProducts();

            ValidateProducts(products);
            ValidateArt(products);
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

        // 그림을 메모리에만 그려 본다. 같은 그림이 둘이면 화면에서 구분할 수 없다.
        private static void ValidateArt(ProductSpec[] products)
        {
            var names = new List<string>();
            var paintings = new List<Color32[]>();
            for (int i = 0; i < products.Length; i++)
            {
                names.Add("Icon_" + products[i].Id);
                paintings.Add(PaintIcon(products[i].Id));
            }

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
    }
}
