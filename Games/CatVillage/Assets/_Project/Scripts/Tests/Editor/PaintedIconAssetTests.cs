using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 첫날 아이콘(M10b S5b)이 새 그림으로 바뀌었는지 본다: 아이템의 아이콘, 재화의 동전, 설정 톱니가 ATL_Icons 의 128² 그림을 가리키고,
    /// 나머지 아이템은 임시 아이콘(Point, 16 px)을 그대로 쓴다. 섞여 쓰여도 두 들여오기 규칙이 서로를 바꾸지 않는다.
    /// 여기가 깨지면 Build Painted Art 와 Rebuild Placeholder World 를 차례로 다시 돌린다.
    /// </summary>
    public sealed class PaintedIconAssetTests
    {
        private const string CatalogAssetPath = "Assets/_Project/Data/SO_ItemCatalog_Main.asset";
        private const string DecorSettingsPath = "Assets/_Project/Data/SO_DecorSettings_Main.asset";
        private const string PlaceholderIconsFolder = "Assets/_Project/Art/Sprites/Items/";
        private const string TitleScenePath = "Assets/_Project/Scenes/Title.unity";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const int PlaceholderPixelsPerUnit = 16;

        // 새 아이콘을 쓰는 아이템 (씨앗 넷, 무, 당근, 캣닢, 낚싯대). 동전과 톱니는 아이템이 아니다.
        // M11 S7: 괭이와 물뿌리개는 아이템이 없어져 열에서 여덟이 됐다. 그 두 그림도 지웠다 (R2, §9 178).
        private const int PaintedItemCount = 8;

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
                    // 나머지는 M10d 까지 임시 아이콘이다. 새 규칙(Bilinear, 100 px)이 섞여 들지 않아야 한다.
                    StringAssert.StartsWith(PlaceholderIconsFolder, path, item.Id + " 의 아이콘");
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    Assert.AreEqual(FilterMode.Point, importer.filterMode, path);
                    Assert.AreEqual(PlaceholderPixelsPerUnit, importer.spritePixelsPerUnit, path);
                }
            }

            Assert.AreEqual(PaintedItemCount, painted, "새 아이콘을 쓰는 아이템의 수");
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
