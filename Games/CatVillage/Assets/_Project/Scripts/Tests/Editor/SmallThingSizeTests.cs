using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 고양이가 줍거나 밟고 지나가는 작은 물건(산출물, 작물, 채집물, 찌)이 월드에서 0.6 칸의 고양이보다 작게 그려지는지 본다 (M10b S4f).
    /// 크기는 그림의 보이는 픽셀(알파가 0 이 아닌 줄)의 키 × 월드 배율이다. 16 px 임시 그림은 Tight 메시가 한 칸 그대로라 꼭짓점으로는 잴 수 없다.
    /// </summary>
    public sealed class SmallThingSizeTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string CropAssetPrefix = DataFolder + "/SO_Crop_";
        private const string AssetExtension = ".asset";
        private const string ChickenId = "Chicken";
        private const string CowId = "Cow";

        // 마을에서 고양이가 서는 키 (칸, M10b S4i).
        private const float CatHeightCells = 0.7f;

        // 종의 키와 그림의 보이는 키가 어긋나도 되는 만큼 (칸). 그림의 px 반올림이다.
        private const float HeightTolerance = 0.01f;

        // 땅에 난 채집물의 보이는 키의 위 한계 (칸). 가장 작은 동물 (펫, 0.42 칸) 보다 크지 않다 (M11c S22b).
        private const float MaxForageCells = 0.42f;

        // 땅에 놓인 산출물의 보이는 키의 아래 한계 (칸). 주울 것이 눈에 띄어야 한다.
        private const float MinProductCells = 0.2f;

        [Test]
        public void RanchProducts_OnTheGround_AreSmallerThanTheirAnimalAndTheCat()
        {
            foreach (string animalId in new[] { ChickenId, CowId })
            {
                string path = PlaceholderRanch.GetAnimalAssetPath(animalId);
                var animal = AssetDatabase.LoadAssetAtPath<AnimalDefinition>(path);
                Assert.IsNotNull(animal, "에셋이 없다: " + path);
                Assert.IsNotNull(animal.Product, "산출물이 없다: " + animalId);

                // 땅의 그림은 줄이지 않고 그대로 놓는다 (M11b S18): 가방 아이콘이 아니라 땅에 놓이는 크기로 따로 그린 화풍 그림이다.
                Assert.IsNotNull(animal.ProductSprite, "땅에 놓인 산출물의 그림이 없다: " + animalId);
                Assert.AreNotSame(animal.Product.Icon, animal.ProductSprite, "땅의 그림이 가방 아이콘이다 (줄이면 선이 끊긴다): " + animalId);
                Assert.AreEqual(PaintedArtRules.PixelsPerUnit, animal.ProductSprite.pixelsPerUnit, "땅의 그림이 화풍의 배율이 아니다: " + animalId);
                float product = VisibleHeight(animal.ProductSprite);
                Assert.Greater(product, MinProductCells, "땅에 놓인 산출물이 너무 작아 눈에 띄지 않는다: " + animalId);
                // 동물의 그림은 고양이의 몸과 같은 배율로 놓인다 (M11c S20). 종의 키는 그 보이는 키와 같다.
                float body = VisibleHeight(animal.Sprite) * PaintedCreatures.BodyScale;
                Assert.AreEqual(animal.Height, body, HeightTolerance, "종의 키가 그림의 보이는 키와 다르다: " + animalId);
                Assert.Less(product, body, "땅에 놓인 산출물이 그 동물보다 크다: " + animalId);
                Assert.Less(product, CatHeightCells, "땅에 놓인 산출물이 고양이보다 크다: " + animalId);
            }
        }

        [Test]
        public void CropTiles_EveryStage_IsDrawnAtFullSizeAndSmallerThanTheCat()
        {
            foreach (PlaceholderFarming.CropSpec spec in PlaceholderFarming.CreateCropSpecs())
            {
                foreach (CropStage stage in (CropStage[])Enum.GetValues(typeof(CropStage)))
                {
                    string label = spec.Id + " " + stage;
                    Tile tile = LoadCropTile(spec.Id, stage);

                    // 크기는 그림이 정한다: 타일은 줄이지도 밀지도 않는다 (줄이면 겉선이 가늘어진다, M10f).
                    Assert.AreEqual(Matrix4x4.identity, tile.transform, "타일의 변환: " + label);
                    Assert.Less(VisibleHeight(tile.sprite), CatHeightCells, "작물이 고양이보다 크다: " + label);
                }
            }
        }

        [Test]
        public void CropTiles_EachStage_StandsTallerFromTheSameGround()
        {
            // 색을 못 가려도 다 자란 것이 키로 갈리고, 단계가 바뀔 때 뿌리의 자리가 튀지 않는다. 이틀짜리 작물은 Growing 을 건너뛰므로 이웃한 단계를 모두 견준다.
            foreach (PlaceholderFarming.CropSpec spec in PlaceholderFarming.CreateCropSpecs())
            {
                int ground = VisibleRows(LoadCropTile(spec.Id, CropStage.Seed).sprite).x;
                float previous = 0f;
                foreach (CropStage stage in (CropStage[])Enum.GetValues(typeof(CropStage)))
                {
                    string label = spec.Id + " " + stage;
                    Sprite sprite = LoadCropTile(spec.Id, stage).sprite;
                    float height = VisibleHeight(sprite);
                    Assert.AreEqual(ground, VisibleRows(sprite).x, "뿌리의 자리가 다르다: " + label);
                    Assert.Greater(height, previous, "앞 단계보다 크지 않다: " + label);
                    previous = height;
                }
            }
        }

        [Test]
        public void ForageAndBobber_AreSmallerThanTheCat()
        {
            foreach (PlaceholderWilds.WildSpec spec in PlaceholderWilds.CreateSpecs())
            {
                if (spec.IsFish)
                {
                    continue;
                }

                string path = PlaceholderWilds.GetWildAssetPath(spec.Id);
                var wild = AssetDatabase.LoadAssetAtPath<WildItemDefinition>(path);
                Assert.IsNotNull(wild, "에셋이 없다: " + path);
                // 채집물은 모두 땅에 난 모습을 1 배로 따로 그렸다 (가방 아이콘을 줄이면 겉선이 끊기고 칸을 넘는다, M11c 병합 뒤).
                Assert.IsNotNull(wild.GroundSprite, "채집물의 땅 그림이 없다: " + spec.Id);
                float height = VisibleHeight(wild.GroundSprite);
                Assert.Less(height, CatHeightCells, "채집물이 고양이보다 크다: " + spec.Id);
                Assert.Less(height, MaxForageCells, "채집물이 가장 작은 동물보다 크다: " + spec.Id);
            }

            var bobber = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderWilds.BobberSpritePath);
            Assert.IsNotNull(bobber, "에셋이 없다: " + PlaceholderWilds.BobberSpritePath);
            Assert.Less(VisibleHeight(bobber) * PlaceholderWilds.BobberScale, CatHeightCells, "찌가 고양이보다 크다");
        }

        private static Tile LoadCropTile(string cropId, CropStage stage)
        {
            string path = CropAssetPrefix + cropId + AssetExtension;
            var crop = AssetDatabase.LoadAssetAtPath<CropDefinition>(path);
            Assert.IsNotNull(crop, "에셋이 없다: " + path);
            var tile = crop.GetTileForStage(stage) as Tile;
            Assert.IsNotNull(tile, "단계의 타일이 Tile 이 아니다: " + cropId + " " + stage);
            return tile;
        }

        // 그림의 보이는 줄(알파 > 0)의 맨 위에서 맨 아래까지 (칸).
        private static float VisibleHeight(Sprite sprite)
        {
            Vector2Int rows = VisibleRows(sprite);
            return (rows.y - rows.x + 1) / sprite.pixelsPerUnit;
        }

        // 그림에서 보이는 맨 아래 줄 (x) 과 맨 위 줄 (y). 그림의 아래에서 센 픽셀이다. 임포트한 텍스처는 읽을 수 없어 PNG 를 다시 읽는다.
        private static Vector2Int VisibleRows(Sprite sprite)
        {
            Assert.IsNotNull(sprite, "그림이 없다");
            string path = AssetDatabase.GetAssetPath(sprite);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), "PNG 를 읽지 못했다: " + path);
                Rect rect = sprite.rect;
                Color32[] pixels = texture.GetPixels32();
                int top = -1;
                int bottom = -1;
                for (int y = (int)rect.yMin; y < (int)rect.yMax; y++)
                {
                    for (int x = (int)rect.xMin; x < (int)rect.xMax; x++)
                    {
                        if (pixels[y * texture.width + x].a == 0)
                        {
                            continue;
                        }

                        if (bottom < 0)
                        {
                            bottom = y;
                        }

                        top = y;
                        break;
                    }
                }

                Assert.GreaterOrEqual(bottom, 0, "보이는 픽셀이 없다: " + path);
                return new Vector2Int(bottom - (int)rect.yMin, top - (int)rect.yMin);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
