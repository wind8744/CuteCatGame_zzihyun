using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;
using CatGames.CatVillage.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 첫날 아이콘(M10b S5b)이 새 그림으로 바뀌었는지 본다: 아이템의 아이콘, 재화의 동전, 설정 톱니가 ATL_Icons 의 128² 그림을 가리키고,
    /// 나머지 아이템은 임시 아이콘(Point, 16 px)을 그대로 쓴다. 축사의 산출물과 요리와 가공품은 임시 그림이 아예 없고,
    /// M11b 가 더한 그림 (가공품, 공방의 건물과 설비와 칸의 점) 에는 16 × 16 이 없다 (S16). 섞여 쓰여도 두 들여오기 규칙이 서로를 바꾸지 않는다.
    /// 여기가 깨지면 Build Painted Art 와 Rebuild Placeholder World 를 차례로 다시 돌린다.
    /// </summary>
    public sealed class PaintedIconAssetTests
    {
        private const string CatalogAssetPath = "Assets/_Project/Data/SO_ItemCatalog_Main.asset";
        private const string DecorSettingsPath = "Assets/_Project/Data/SO_DecorSettings_Main.asset";
        private const string PlaceholderIconsFolder = "Assets/_Project/Art/Sprites/Items/";
        private const string TitleScenePath = "Assets/_Project/Scenes/Title.unity";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string AtelierSettingsPath = "Assets/_Project/Data/SO_AtelierSettings_Main.asset";
        private const int PlaceholderPixelsPerUnit = 16;

        // 산출물 둘, 가공품 셋, 요리 여덟.
        private const int FoodItemCount = 13;

        // 점의 모양을 재는 자리 (가운데에서 위아래로, px. 고리의 구멍 안이다) 와 체크가 바탕보다 밝은 정도, 체크의 픽셀의 하한.
        private const int DotProbe = 3;
        private const int ReadyFillProbe = 8;
        private const int CheckContrast = 60;
        private const int MinCheckPixels = 20;

        // 새 아이콘을 쓰는 아이템: 첫날의 여덟 (씨앗 넷, 무, 당근, 캣닢, 낚싯대) 과 산출물 둘, 가공품 셋, 요리 여덟 (M11b S16). 동전과 톱니는 아이템이 아니다.
        // M11 S7: 괭이와 물뿌리개는 아이템이 없어져 열에서 여덟이 됐다. 그 두 그림도 지웠다 (R2, §9 178).
        private const int PaintedItemCount = 21;

        [Test]
        public void PaintedIcons_EveryName_IsIconInIconAtlas()
        {
            var listed = new Dictionary<string, PaintedArtBuilder.ResolvedEntry>();
            foreach (PaintedArtBuilder.ResolvedEntry entry in PaintedArtBuilder.Resolve(PaintedArtManifest.Load(PaintedArtBuilder.ManifestPath)))
            {
                listed[entry.Path] = entry;
            }

            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(PaintedArtBuilder.AtlasPath(PaintedIcons.AtlasName));
            Assert.IsTrue(atlas != null, "아이콘 아틀라스가 없다: " + PaintedIcons.AtlasName);
            foreach (string name in PaintedIcons.Names())
            {
                string path = PaintedIcons.SpritePath(name);
                Assert.IsTrue(listed.TryGetValue(path, out PaintedArtBuilder.ResolvedEntry entry), "새 그림 목록에 없다: " + path);
                Assert.AreEqual(PaintedArtKind.Icon, entry.Kind, path);
                Assert.AreEqual(PaintedIcons.AtlasName, entry.Atlas, path);
                AssertPainted(AssetDatabase.LoadAssetAtPath<Sprite>(path), path, atlas);
            }
        }

        [Test]
        public void Catalog_FirstDayItems_UsePaintedIcons()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogAssetPath);
            Assert.IsTrue(catalog != null, "에셋이 없다: " + CatalogAssetPath);
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(PaintedArtBuilder.AtlasPath(PaintedIcons.AtlasName));

            int painted = 0;
            for (int i = 0; i < catalog.ItemCount; i++)
            {
                ItemDefinition item = catalog.GetItem(i);
                string path = AssetDatabase.GetAssetPath(item.Icon);
                if (PaintedIcons.IsPainted(item.Id))
                {
                    Assert.AreEqual(PaintedIcons.SpritePath(item.Id), path, item.Id + " 의 아이콘");
                    AssertPainted(item.Icon, item.Id, atlas);
                    painted++;
                }
                else
                {
                    // 나머지는 임시 아이콘이다. 새 규칙(Bilinear, 100 px)이 섞여 들지 않아야 한다.
                    StringAssert.StartsWith(PlaceholderIconsFolder, path, item.Id + " 의 아이콘");
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    Assert.AreEqual(FilterMode.Point, importer.filterMode, path);
                    Assert.AreEqual(PlaceholderPixelsPerUnit, importer.spritePixelsPerUnit, path);
                }
            }

            Assert.AreEqual(PaintedItemCount, painted, "새 아이콘을 쓰는 아이템의 수");
        }

        [Test]
        public void FoodItems_HaveOnlyPaintedIcons_AndEachLooksDifferent()
        {
            var contents = new Dictionary<string, string>();
            int count = 0;
            foreach (PlaceholderFarming.ItemSpec item in PlaceholderFarming.CreateItemSpecs())
            {
                if (!PlaceholderFarming.IsPaintedOnly(item.Id))
                {
                    continue;
                }

                count++;
                Assert.IsTrue(PaintedIcons.IsPainted(item.Id), "화풍 그림의 목록에 없다: " + item.Id);
                string placeholder = PlaceholderFarming.RetiredIconPath(item.Id);
                Assert.IsFalse(File.Exists(placeholder), "안 쓰는 임시 그림이 남았다: " + placeholder);
                Assert.IsFalse(File.Exists(placeholder + ".meta"), "안 쓰는 임시 그림의 .meta 가 남았다: " + placeholder);

                string content = Convert.ToBase64String(File.ReadAllBytes(PaintedIcons.SpritePath(item.Id)));
                Assert.IsFalse(contents.ContainsKey(content), "그림 둘이 같다: " + item.Id);
                contents.Add(content, item.Id);
            }

            Assert.AreEqual(FoodItemCount, count, "산출물, 요리, 가공품의 수");
        }

        [Test]
        public void AtelierArt_HasNoSixteenPixelPicture()
        {
            var pictures = new List<Sprite>();
            var settings = AssetDatabase.LoadAssetAtPath<AtelierSettings>(AtelierSettingsPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + AtelierSettingsPath);
            for (int level = 1; level <= settings.HutLevelCount; level++)
            {
                pictures.Add(settings.GetHutSprite(level));
            }

            for (int i = 0; i < settings.StationCount; i++)
            {
                StationDefinition station = settings.GetStation(i);
                pictures.Add(station.Sprite);
                pictures.Add(station.Product.Icon);
            }

            foreach (string path in new[]
            {
                PlaceholderAtelier.DotEmptySpritePath, PlaceholderAtelier.DotBusySpritePath, PlaceholderAtelier.DotReadySpritePath,
                PlaceholderAtelier.DotPlateSpritePath, PlaceholderAtelier.DotPlateReadySpritePath,
            })
            {
                pictures.Add(AssetDatabase.LoadAssetAtPath<Sprite>(path));
            }

            foreach (Sprite picture in pictures)
            {
                Assert.IsTrue(picture != null, "공방의 그림이 비어 있다");
                Assert.Greater(Mathf.Max(picture.rect.width, picture.rect.height), PlaceholderPixelsPerUnit, "16 × 16 그림이다: " + picture.name);
                Assert.AreEqual(PaintedArtRules.PixelsPerUnit, picture.pixelsPerUnit, "화풍의 배율이 아니다: " + picture.name);
            }
        }

        [Test]
        public void AtelierDots_DifferInShapeNotOnlyInColour()
        {
            // 색을 못 가려도 갈려야 한다: 빔은 속이 비었고, 익는 중은 아래만 찼고, 다 됨은 꽉 찼고 가장 크다. 알파 (모양) 만 본다.
            Texture2D empty = ReadPicture(PlaceholderAtelier.DotEmptySpritePath);
            Texture2D busy = ReadPicture(PlaceholderAtelier.DotBusySpritePath);
            Texture2D ready = ReadPicture(PlaceholderAtelier.DotReadySpritePath);
            try
            {
                Assert.IsFalse(IsSolidAt(empty, 0), "빈 칸의 가운데가 찼다");
                Assert.IsFalse(IsSolidAt(empty, -DotProbe), "빈 칸의 아래가 찼다");
                Assert.IsFalse(IsSolidAt(busy, DotProbe), "익는 칸의 위가 찼다");
                Assert.IsTrue(IsSolidAt(busy, -DotProbe), "익는 칸의 아래가 비었다");
                Assert.IsTrue(IsSolidAt(ready, DotProbe), "다 된 칸의 위가 비었다");
                Assert.IsTrue(IsSolidAt(ready, -DotProbe), "다 된 칸의 아래가 비었다");
                Assert.Greater(CountSolid(ready), CountSolid(busy) * 2, "다 된 칸이 익는 칸보다 뚜렷이 크지 않다");

                // 다 된 점의 안에는 체크가 있다 (바탕과 뚜렷이 다른 밝기).
                Color32 fill = ready.GetPixel(ready.width / 2, ready.height / 2 + ReadyFillProbe);
                int bright = 0;
                foreach (Color32 pixel in ready.GetPixels32())
                {
                    bright += pixel.a == byte.MaxValue && pixel.r - fill.r > CheckContrast ? 1 : 0;
                }

                Assert.Greater(bright, MinCheckPixels, "다 된 점에 체크가 없다");
            }
            finally
            {
                Object.DestroyImmediate(empty);
                Object.DestroyImmediate(busy);
                Object.DestroyImmediate(ready);
            }
        }

        [Test]
        public void Coin_DecorSettingsAndScenes_UsePaintedIcon()
        {
            string coinPath = PaintedIcons.SpritePath(PaintedIcons.CoinName);
            var decor = AssetDatabase.LoadAssetAtPath<DecorSettings>(DecorSettingsPath);
            Assert.IsTrue(decor != null, "에셋이 없다: " + DecorSettingsPath);
            Assert.AreEqual(coinPath, AssetDatabase.GetAssetPath(decor.CoinIcon), "가구 가게의 동전");

            CollectionAssert.Contains(AssetDatabase.GetDependencies(GameScenePath, false), coinPath, "Game 씬이 새 동전을 쓰지 않는다");
            CollectionAssert.DoesNotContain(
                AssetDatabase.GetDependencies(GameScenePath, false), PlaceholderIconsFolder + "SPR_Icon_Coin.png", "Game 씬에 임시 동전이 남았다");
        }

        [Test]
        public void Gear_TitleAndGameScenes_UsePaintedIcon()
        {
            string gearPath = PaintedIcons.SpritePath(PaintedIcons.GearName);
            foreach (string scene in new[] { TitleScenePath, GameScenePath })
            {
                string[] dependencies = AssetDatabase.GetDependencies(scene, false);
                CollectionAssert.Contains(dependencies, gearPath, scene + " 이 새 톱니를 쓰지 않는다");
                CollectionAssert.DoesNotContain(dependencies, PlaceholderIconsFolder + "SPR_Icon_Gear.png", scene + " 에 임시 톱니가 남았다");
            }
        }

        // 임포트한 텍스처는 읽을 수 없어 PNG 를 다시 읽는다.
        private static Texture2D ReadPicture(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), "PNG 를 읽지 못했다: " + path);
            return texture;
        }

        // 가운데 줄에서 가운데보다 offset px 위의 자리가 칠해졌는가.
        private static bool IsSolidAt(Texture2D texture, int offset)
        {
            return ((Color32)texture.GetPixel(texture.width / 2, texture.height / 2 + offset)).a > byte.MaxValue / 2;
        }

        private static int CountSolid(Texture2D texture)
        {
            int count = 0;
            foreach (Color32 pixel in texture.GetPixels32())
            {
                count += pixel.a > byte.MaxValue / 2 ? 1 : 0;
            }

            return count;
        }

        private static void AssertPainted(Sprite sprite, string label, SpriteAtlas atlas)
        {
            Assert.IsTrue(sprite != null, label + " 의 그림이 없다");
            Assert.AreEqual(PaintedArtRules.IconCanvas, sprite.rect.width, label + " 의 폭");
            Assert.AreEqual(PaintedArtRules.IconCanvas, sprite.rect.height, label + " 의 높이");
            Assert.AreEqual(PaintedArtRules.PixelsPerUnit, sprite.pixelsPerUnit, label + " 의 유닛당 픽셀");
            Assert.IsTrue(atlas.CanBindTo(sprite), label + " 이 " + PaintedIcons.AtlasName + " 에 들어가야 한다");
        }
    }
}
