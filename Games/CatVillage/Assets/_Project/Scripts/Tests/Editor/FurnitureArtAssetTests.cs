using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 기본 가구 여덟과 집들이 깔개의 그림 (M10h) 을 지킨다: 화풍 그림을 쓰고, 물러난 임시 그림은 남지 않고,
    /// 기념 가구와 축제 가구의 임시 그림은 그대로다 (도감 보상의 금의자만 아이콘이 화풍 그림이다, S8c). 집들이 깔개는 아직 어느 길로도 얻지 못한다.
    /// </summary>
    public sealed class FurnitureArtAssetTests
    {
        private const string ProjectFolder = "Assets/_Project";
        private const string DataFolder = ProjectFolder + "/Data";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string SettingsAssetPath = DataFolder + "/SO_DecorSettings_Main.asset";
        private const string WelcomeRugAssetPath = DataFolder + "/SO_Item_WelcomeRug.asset";
        private const string TileSheetPath = ProjectFolder + "/Art/Painted/Atlases/ATL_Tiles.png";
        private const string PaintedTilesFolder = ProjectFolder + "/Art/Painted/Village/";
        private const string PaintedIconsFolder = ProjectFolder + "/Art/Painted/Icons/";
        private const string PlaceholderTilesFolder = ProjectFolder + "/Art/Tiles/";
        private const string PlaceholderTileSpritesFolder = ProjectFolder + "/Art/Sprites/Tiles/";
        private const string PlaceholderIconsFolder = ProjectFolder + "/Art/Sprites/Items/";
        private const string ExpansionIconFile = "SPR_Icon_HomeExpansion.png";
        private const string MetaExtension = ".meta";

        private const int PaintedPixelsPerUnit = 100;
        private const int PlaceholderPixelsPerUnit = 16;
        private const int IconSize = 128;
        private const int PlaceholderCount = 16;

        private static readonly string[] s_paintedIds =
        {
            "Chair", "Table", "Rug", "PlantPot", "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree", "WelcomeRug",
        };

        // 놓인 타일은 임시 그림 그대로이고 아이콘만 화풍 그림으로 바꾼 가구 (M10h S8c): 도감 보상의 금의자.
        private static readonly string[] s_paintedIconOnlyIds = { "TrophyFurniture" };

        [Test]
        public void PaintedFurniture_UseOneCellPaintedTileAndIcon()
        {
            DecorSettings settings = Load<DecorSettings>(SettingsAssetPath);
            foreach (string id in s_paintedIds)
            {
                int index = settings.IndexOf(id);
                Assert.GreaterOrEqual(index, 0, "꾸미기의 수치에 없다: " + id);

                Sprite tile = RequireTile(settings, index).sprite;
                Assert.AreEqual(PaintedTilesFolder + "TILE_Furniture" + id + ".asset", AssetDatabase.GetAssetPath(settings.GetTile(index)), id);
                // 화풍 타일은 모두 시트 한 장의 조각이다. 그래서 방의 바닥과 한 텍스처로 그려진다.
                Assert.AreEqual(TileSheetPath, AssetDatabase.GetAssetPath(tile), id);
                Assert.AreEqual("SPR_Tile_Furniture" + id, tile.name, id + " 의 타일의 그림");
                Assert.AreEqual(PaintedPixelsPerUnit, tile.pixelsPerUnit, id + " 의 타일의 1칸");

                // 가구의 층은 칸마다 한 칸만 그린다: 칸을 넘는 그림은 아래 칸의 가구와 순서가 뒤바뀐다 (M10h §3).
                Assert.LessOrEqual(tile.bounds.size.x, 1f, id + " 의 타일이 칸보다 넓다");
                Assert.LessOrEqual(tile.bounds.size.y, 1f, id + " 의 타일이 칸보다 높다");

                Sprite icon = settings.GetFurniture(index).Icon;
                Assert.AreEqual(PaintedIconsFolder + "SPR_Icon_" + id + ".png", AssetDatabase.GetAssetPath(icon), id);
                Assert.AreEqual(IconSize, Mathf.RoundToInt(icon.rect.width), id + " 의 아이콘의 너비");
            }

            Assert.AreEqual(PaintedIconsFolder + ExpansionIconFile, AssetDatabase.GetAssetPath(settings.ExpansionIcon), "집 넓히기의 그림");
        }

        [Test]
        public void TrophyAndFestivalFurniture_KeepPlaceholderPictures()
        {
            // 열여섯의 놓인 그림은 이번에 바꾸지 않는다 (M10h §9). 임시 그림을 지우는 빌더가 이것까지 지우면 놓인 가구가 보이지 않는다.
            DecorSettings settings = Load<DecorSettings>(SettingsAssetPath);
            int seen = 0;
            int paintedIcons = 0;
            for (int i = 0; i < settings.FurnitureCount; i++)
            {
                string id = settings.GetFurniture(i).Id;
                if (Array.IndexOf(s_paintedIds, id) >= 0)
                {
                    continue;
                }

                seen++;
                Sprite tile = RequireTile(settings, i).sprite;
                Assert.IsTrue(tile != null, id + " 의 타일에 그림이 없다");
                Assert.AreEqual(PlaceholderTileSpritesFolder + "SPR_Tile_Furniture" + id + ".png", AssetDatabase.GetAssetPath(tile), id);
                Assert.AreEqual(PlaceholderPixelsPerUnit, tile.pixelsPerUnit, id + " 의 타일의 1칸");

                // 아이콘은 금의자만 화풍 그림이다. 그 임시 아이콘도 남아 있다 (임시 그림끼리 겹치지 않는지 보는 검증이 전부를 견준다).
                Sprite icon = settings.GetFurniture(i).Icon;
                bool hasPaintedIcon = Array.IndexOf(s_paintedIconOnlyIds, id) >= 0;
                paintedIcons += hasPaintedIcon ? 1 : 0;
                string iconFolder = hasPaintedIcon ? PaintedIconsFolder : PlaceholderIconsFolder;
                Assert.AreEqual(iconFolder + "SPR_Icon_" + id + ".png", AssetDatabase.GetAssetPath(icon), id + " 의 아이콘");
                Assert.AreEqual(hasPaintedIcon ? IconSize : PlaceholderPixelsPerUnit, Mathf.RoundToInt(icon.rect.width), id + " 의 아이콘의 너비");
                Assert.IsTrue(File.Exists(PlaceholderIconsFolder + "SPR_Icon_" + id + ".png"), id + " 의 임시 아이콘이 없다");
            }

            Assert.AreEqual(PlaceholderCount, seen, "임시 그림을 쓰는 가구의 수");
            Assert.AreEqual(s_paintedIconOnlyIds.Length, paintedIcons, "아이콘만 화풍 그림인 가구의 수");
        }

        [Test]
        public void RetiredPlaceholderPictures_AreGoneWithTheirMeta()
        {
            var retired = new List<string> { PlaceholderIconsFolder + ExpansionIconFile };
            foreach (string id in s_paintedIds)
            {
                retired.Add(PlaceholderTilesFolder + "TILE_Furniture" + id + ".asset");
                retired.Add(PlaceholderTileSpritesFolder + "SPR_Tile_Furniture" + id + ".png");
                retired.Add(PlaceholderIconsFolder + "SPR_Icon_" + id + ".png");
            }

            foreach (string path in retired)
            {
                Assert.IsFalse(File.Exists(path), "안 쓰는 임시 그림이 남았다: " + path);
                Assert.IsFalse(File.Exists(path + MetaExtension), "안 쓰는 임시 그림의 .meta 가 남았다: " + path);
            }
        }

        [Test]
        public void WelcomeRug_IsReferencedOnlyByCatalogAndDecorSettings()
        {
            // 첫 아침의 선물로만 온다: 가게, 작업대, 도감, 축제, 취향, 의뢰의 에셋 가운데 어느 것도 이 아이템을 가리키지 않는다.
            // 선물의 값도 꾸미기의 수치 (SettingsAssetPath) 안에 있다.
            Assert.IsTrue(File.Exists(WelcomeRugAssetPath), "에셋이 없다: " + WelcomeRugAssetPath);
            string guid = AssetDatabase.AssetPathToGUID(WelcomeRugAssetPath);
            var users = new List<string>();
            int looked = 0;

            // 파일의 글자에서 guid 를 찾는다. 씬과 프리팹을 메모리에 올리지 않는다.
            foreach (string file in Directory.GetFiles(ProjectFolder, "*", SearchOption.AllDirectories))
            {
                string extension = Path.GetExtension(file);
                if (extension != ".asset" && extension != ".prefab" && extension != ".unity")
                {
                    continue;
                }

                looked++;
                if (File.ReadAllText(file).Contains(guid, StringComparison.Ordinal))
                {
                    users.Add(file.Replace('\\', '/'));
                }
            }

            Assert.Greater(looked, 0, "본 에셋이 없다");
            CollectionAssert.AreEquivalent(new[] { CatalogAssetPath, SettingsAssetPath }, users, "집들이 깔개를 가리키는 에셋");

            // 꾸미기의 수치에서도 파는 줄과 만드는 줄에는 없다.
            DecorSettings settings = Load<DecorSettings>(SettingsAssetPath);
            int index = settings.IndexOf("WelcomeRug");
            Assert.AreEqual(0, settings.GetPrice(index), "가게 값");
            Assert.AreEqual("WelcomeRug", settings.Gift.Id, "첫 아침의 선물");
            for (int i = 0; i < settings.RecipeCount; i++)
            {
                Assert.AreNotEqual("WelcomeRug", settings.GetRecipe(i).Result.Id, "작업대의 줄에 있다");
            }
        }

        /// <summary>타일의 그림의 낱장 PNG 의 경로. 화풍 타일의 그림은 시트의 조각이라, 시트에 넣기 전의 낱장을 돌려준다 (그림끼리 견줄 때 쓴다).</summary>
        internal static string TilePicturePath(Sprite sprite)
        {
            string path = AssetDatabase.GetAssetPath(sprite);
            if (path == TileSheetPath)
            {
                path = PaintedTilesFolder + sprite.name + ".png";
            }

            Assert.IsTrue(File.Exists(path), "그림 파일이 없다: " + path);
            return path;
        }

        private static Tile RequireTile(DecorSettings settings, int index)
        {
            var tile = settings.GetTile(index) as Tile;
            Assert.IsTrue(tile != null, settings.GetFurniture(index).Id + " 에 타일이 없다");
            return tile;
        }

        private static T Load<T>(string path)
            where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsTrue(asset != null, "에셋이 없다: " + path);
            return asset;
        }
    }
}
