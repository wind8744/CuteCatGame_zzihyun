using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.U2D;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 새 그림(PaintedArt.json 의 목록)이 들여오기·아틀라스 규칙(PaintedArtRules)대로 에셋이 됐는지 본다 (M10b S2).
    /// 그림의 내용이 아니라 규격(캔버스, 유닛당 픽셀, 피벗, 필터, 아틀라스 크기와 압축)을 본다.
    /// 여기가 깨지면 에셋이 아니라 목록이나 빌더를 고치고 CatGames/Setup/Build Painted Art 를 다시 돌린다.
    /// </summary>
    public sealed class PaintedArtAssetTests
    {
        private const string PlaceholderTilePath = "Assets/_Project/Art/Sprites/Tiles/SPR_Tile_Grass.png";
        private const int PlaceholderPixelsPerUnit = 16;
        private const float PivotTolerance = 0.0001f;

        // TransparencySortMode.CustomAxis 와 Renderer2DData 의 직렬화 필드 이름.
        private const int CustomAxisSortMode = 3;
        private const string SortModeProperty = "m_TransparencySortMode";
        private const string SortAxisProperty = "m_TransparencySortAxis";

        // LoadImage 가 PNG 의 크기로 바꾼다. 처음 크기는 의미가 없다.
        private const int ScratchTextureSize = 2;

        private static List<PaintedArtBuilder.ResolvedEntry> Entries()
        {
            return PaintedArtBuilder.Resolve(PaintedArtManifest.Load(PaintedArtBuilder.ManifestPath));
        }

        [Test]
        public void Manifest_EveryEntry_MeetsCanvasAndFeetRules()
        {
            // Resolve 가 캔버스 크기, 발바닥 줄, 이름 규칙을 검사하고 어긋나면 예외를 낸다.
            List<PaintedArtBuilder.ResolvedEntry> entries = Entries();
            Assert.Greater(entries.Count, 0, "새 그림 목록이 비었다");
        }

        [Test]
        public void RetiredFiles_AreGoneWithTheirTilesAndCannotBeListedAgain()
        {
            // M11 R2 (§9 178): 호미·물뿌리개 아이콘과 그림 없는 표지판. 파일과 .meta, 그 그림의 TILE_ 가 없고, 아틀라스도 그 이름을 모른다.
            var listed = new HashSet<string>();
            foreach (PaintedArtBuilder.ResolvedEntry entry in Entries())
            {
                listed.Add(entry.Path);
            }

            string[] retired = PaintedArtBuilder.CreateRetiredFiles();
            Assert.IsNotEmpty(retired);
            foreach (string file in retired)
            {
                string path = PaintedArtBuilder.PaintedFolder + "/" + file;
                foreach (string gone in new[] { path, PaintedArtBuilder.TilePath(path) })
                {
                    Assert.IsTrue(AssetDatabase.LoadMainAssetAtPath(gone) == null, "지운 그림의 에셋이 남았다: " + gone);
                    Assert.IsFalse(File.Exists(gone), "지운 그림의 파일이 남았다: " + gone);
                    Assert.IsFalse(File.Exists(gone + ".meta"), "지운 그림의 .meta 가 남았다: " + gone);
                }

                CollectionAssert.DoesNotContain(listed, path, "지운 그림이 목록에 있다");

                // 목록에 다시 넣으면 빌더가 아무것도 만들기 전에 멈춘다.
                var manifest = JsonUtility.FromJson<PaintedArtManifest>(
                    "{\"_sprites\":[{\"_file\":\"" + file + "\",\"_kind\":\"Icon\",\"_atlas\":\"ATL_Icons\"}]}");
                Assert.Throws<System.InvalidOperationException>(() => PaintedArtBuilder.Resolve(manifest), file);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { PaintedArtBuilder.PaintedFolder }))
            {
                string name = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                foreach (string file in retired)
                {
                    Assert.AreNotEqual(Path.GetFileNameWithoutExtension(file), name, "지운 그림과 같은 이름의 스프라이트가 남았다");
                }
            }
        }

        [Test]
        public void Sprites_EveryEntry_UsesPaintedImportSettings()
        {
            foreach (PaintedArtBuilder.ResolvedEntry entry in Entries())
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(entry.Path);
                Assert.IsNotNull(importer, entry.Path);
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, entry.Path);
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode, entry.Path);
                Assert.AreEqual(PaintedArtRules.PixelsPerUnit, importer.spritePixelsPerUnit, entry.Path);
                Assert.AreEqual(FilterMode.Bilinear, importer.filterMode, entry.Path);
                Assert.IsFalse(importer.mipmapEnabled, entry.Path);
                Assert.IsTrue(importer.alphaIsTransparency, entry.Path);

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(entry.Path);
                Vector2 pivot = PaintedArtRules.Pivot(entry.Kind, (int)sprite.rect.height);
                Vector2 actual = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
                Assert.AreEqual(pivot.x, actual.x, PivotTolerance, entry.Path + " 피벗 x");
                Assert.AreEqual(pivot.y, actual.y, PivotTolerance, entry.Path + " 피벗 y");
            }
        }

        [Test]
        public void StandingSprites_FeetPivot_IsBottomCenterOfFeetRow()
        {
            foreach (PaintedArtBuilder.ResolvedEntry entry in Entries())
            {
                if (!PaintedArtRules.StandsOnFeet(entry.Kind))
                {
                    continue;
                }

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(entry.Path);
                Assert.AreEqual(sprite.rect.width * 0.5f, sprite.pivot.x, PivotTolerance, entry.Path);
                Assert.AreEqual(PaintedArtRules.FeetMarginPixels, sprite.pivot.y, PivotTolerance, entry.Path);
            }
        }

        [Test]
        public void Atlases_NonTileEntries_ArePackedWithKindSettings()
        {
            foreach (PaintedArtBuilder.ResolvedEntry entry in Entries())
            {
                if (entry.Kind == PaintedArtKind.Tile)
                {
                    continue;
                }

                string path = PaintedArtBuilder.AtlasPath(entry.Atlas);
                var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
                Assert.IsNotNull(importer, "아틀라스가 없다: " + path);
                Assert.IsTrue(importer.includeInBuild, path);
                Assert.AreEqual(FilterMode.Bilinear, importer.textureSettings.filterMode, path);
                Assert.IsFalse(importer.textureSettings.generateMipMaps, path);
                Assert.AreEqual(PaintedArtRules.AtlasPadding, importer.packingSettings.padding, path);
                Assert.IsFalse(importer.packingSettings.enableRotation, path);

                TextureImporterPlatformSettings ios = importer.GetPlatformSettings(PaintedArtRules.IosPlatformName);
                Assert.IsTrue(ios.overridden, path + " iOS 설정");
                Assert.AreEqual(PaintedArtRules.IosFormat(entry.Kind), ios.format, path + " iOS 압축");
                Assert.LessOrEqual(ios.maxTextureSize, PaintedArtRules.MaxAtlasSize, path);
                Assert.LessOrEqual(importer.GetPlatformSettings(PaintedArtRules.DefaultPlatformName).maxTextureSize, PaintedArtRules.MaxAtlasSize, path);

                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(entry.Path);
                Assert.IsTrue(atlas.CanBindTo(sprite), entry.Path + " 이 " + entry.Atlas + " 에 들어가야 한다");
            }
        }

        [Test]
        public void TileSheet_EveryTile_IsSlicedFromExtrudedSheet()
        {
            foreach (PaintedArtBuilder.ResolvedEntry entry in Entries())
            {
                if (entry.Kind != PaintedArtKind.Tile)
                {
                    continue;
                }

                string sheetPath = PaintedTileSheet.SheetPath(entry.Atlas);
                var importer = (TextureImporter)AssetImporter.GetAtPath(sheetPath);
                Assert.IsNotNull(importer, "타일 시트가 없다: " + sheetPath);
                Assert.AreEqual(SpriteImportMode.Multiple, importer.spriteImportMode, sheetPath);
                Assert.AreEqual(FilterMode.Bilinear, importer.filterMode, sheetPath);
                Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode, sheetPath);
                Assert.IsFalse(importer.mipmapEnabled, sheetPath);
                TextureImporterPlatformSettings ios = importer.GetPlatformTextureSettings(PaintedArtRules.IosPlatformName);
                Assert.IsTrue(ios.overridden, sheetPath + " iOS 설정");
                Assert.AreEqual(PaintedArtRules.IosFormat(PaintedArtKind.Tile), ios.format, sheetPath + " iOS 압축");

                var tile = AssetDatabase.LoadAssetAtPath<Tile>(PaintedArtBuilder.TilePath(entry.Path));
                Assert.IsNotNull(tile, "타일 에셋이 없다: " + entry.Path);
                Assert.AreEqual(sheetPath, AssetDatabase.GetAssetPath(tile.sprite), entry.Path + " 의 타일은 시트의 스프라이트를 가리켜야 한다");
                Assert.AreEqual(entry.Name, tile.sprite.name, entry.Path);
                Assert.AreEqual(PaintedArtRules.TileCanvas, tile.sprite.rect.width, entry.Path);
                Assert.AreEqual(PaintedArtRules.TileCanvas, tile.sprite.rect.height, entry.Path);
                Assert.AreEqual(PaintedArtRules.PixelsPerUnit, tile.sprite.pixelsPerUnit, entry.Path);
                AssertExtruded(sheetPath, tile.sprite.rect);
            }
        }

        [Test]
        public void TileSheet_EverySlice_HasThePixelsOfItsSourcePng()
        {
            // 게임이 그리는 것은 시트의 조각이고 파이프라인이 굽는 것은 낱장이다. 낱장만 다시 굽고 빌더를 돌리지 않으면 (또는 그 반대면) 둘이 어긋난다.
            var sheets = new Dictionary<string, Color32[]>();
            var widths = new Dictionary<string, int>();
            int size = PaintedArtRules.TileCanvas;
            int tiles = 0;
            var stale = new List<string>();
            foreach (PaintedArtBuilder.ResolvedEntry entry in Entries())
            {
                if (entry.Kind != PaintedArtKind.Tile)
                {
                    continue;
                }

                string sheetPath = PaintedTileSheet.SheetPath(entry.Atlas);
                if (!sheets.TryGetValue(sheetPath, out Color32[] sheet))
                {
                    Texture2D sheetTexture = ReadPng(sheetPath);
                    sheet = sheetTexture.GetPixels32();
                    sheets.Add(sheetPath, sheet);
                    widths.Add(sheetPath, sheetTexture.width);
                    Object.DestroyImmediate(sheetTexture);
                }

                var tile = AssetDatabase.LoadAssetAtPath<Tile>(PaintedArtBuilder.TilePath(entry.Path));
                Assert.IsNotNull(tile, "타일 에셋이 없다: " + entry.Path);
                Assert.AreEqual(sheetPath, AssetDatabase.GetAssetPath(tile.sprite), entry.Path + " 의 타일은 시트의 스프라이트를 가리켜야 한다");
                Rect rect = tile.sprite.rect;
                Assert.AreEqual(size, (int)rect.width, entry.Path);
                Assert.AreEqual(size, (int)rect.height, entry.Path);

                Texture2D sourceTexture = ReadPng(entry.Path);
                Assert.AreEqual(size, sourceTexture.width, entry.Path);
                Assert.AreEqual(size, sourceTexture.height, entry.Path);
                Color32[] source = sourceTexture.GetPixels32();
                Object.DestroyImmediate(sourceTexture);

                int different = CountDifferentPixels(source, sheet, widths[sheetPath], (int)rect.x, (int)rect.y, size);
                if (different > 0)
                {
                    stale.Add(entry.Name + " (" + different + " px)");
                }

                tiles++;
            }

            Assert.Greater(tiles, 0, "타일이 없다");
            Assert.IsEmpty(stale, "시트의 조각이 낱장 PNG 와 다르다. CatGames/Setup/Build Painted Art 를 다시 돌린다: " + string.Join(", ", stale));
        }

        [Test]
        public void CountDifferentPixels_OneChannelOfOnePixelChanged_ReturnsOne()
        {
            const int size = 2;
            const int sheetWidth = 5;
            const int left = 2;
            const int bottom = 1;
            var source = new[] { new Color32(1, 2, 3, 4), new Color32(5, 6, 7, 8), new Color32(9, 10, 11, 12), new Color32(13, 14, 15, 0) };
            var sheet = new Color32[sheetWidth * (bottom + size)];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    sheet[(bottom + y) * sheetWidth + left + x] = source[y * size + x];
                }
            }

            Assert.AreEqual(0, CountDifferentPixels(source, sheet, sheetWidth, left, bottom, size));

            // 투명한 px 의 색도 본다: Bilinear 가 가장자리에서 그 색을 섞는다.
            sheet[(bottom + 1) * sheetWidth + left + 1].b++;
            Assert.AreEqual(1, CountDifferentPixels(source, sheet, sheetWidth, left, bottom, size));
        }

        [Test]
        public void TileSheet_Size_FitsMaxAtlas()
        {
            foreach (PaintedArtBuilder.ResolvedEntry entry in Entries())
            {
                if (entry.Kind != PaintedArtKind.Tile)
                {
                    continue;
                }

                Texture2D sheet = ReadPng(PaintedTileSheet.SheetPath(entry.Atlas));
                Assert.LessOrEqual(sheet.width, PaintedArtRules.MaxAtlasSize);
                Assert.LessOrEqual(sheet.height, PaintedArtRules.MaxAtlasSize);
                Object.DestroyImmediate(sheet);
            }
        }

        [Test]
        public void Renderer2D_SortsTransparentAlongVerticalAxis()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PaintedArtBuilder.Renderer2DPath);
            var serialized = new SerializedObject(renderer);
            Assert.AreEqual(CustomAxisSortMode, serialized.FindProperty(SortModeProperty).intValue, "정렬 방식이 Custom Axis 여야 한다");
            Assert.AreEqual(PaintedArtBuilder.SortAxis, serialized.FindProperty(SortAxisProperty).vector3Value);
        }

        [Test]
        public void PlaceholderArt_AfterPaintedBuild_KeepsPointFilter()
        {
            // 임시 그림은 새 그림이 오기 전까지 함께 쓰인다. 새 규칙이 임시 그림을 바꾸지 않는다.
            var importer = (TextureImporter)AssetImporter.GetAtPath(PlaceholderTilePath);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.AreEqual(PlaceholderPixelsPerUnit, importer.spritePixelsPerUnit);
        }

        [Test]
        public void LowestVisibleRow_FeetOnFourthRow_ReturnsFour()
        {
            const int width = 3;
            const int height = 8;
            const int feetRow = 4;
            var pixels = new Color32[width * height];
            pixels[feetRow * width + 1] = new Color32(0, 0, 0, 1);
            pixels[(height - 1) * width] = new Color32(0, 0, 0, byte.MaxValue);
            Assert.AreEqual(feetRow, PaintedArtBuilder.LowestVisibleRow(pixels, width));
        }

        [Test]
        public void LowestVisibleRow_AllTransparent_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, PaintedArtBuilder.LowestVisibleRow(new Color32[4], 2));
        }

        // 스프라이트 사각형 바로 바깥의 픽셀(늘린 가장자리)이 사각형의 가장자리 픽셀과 같아야 한다.
        private static void AssertExtruded(string sheetPath, Rect rect)
        {
            Texture2D sheet = ReadPng(sheetPath);
            int left = (int)rect.x;
            int bottom = (int)rect.y;
            int right = left + (int)rect.width - 1;
            int top = bottom + (int)rect.height - 1;
            int middle = (int)(rect.height * 0.5f);
            for (int i = 1; i <= PaintedTileSheet.Extrude; i++)
            {
                Assert.AreEqual(sheet.GetPixel(left, bottom), sheet.GetPixel(left - i, bottom - i), sheetPath + " 왼쪽 아래 모서리");
                Assert.AreEqual(sheet.GetPixel(right, top), sheet.GetPixel(right + i, top + i), sheetPath + " 오른쪽 위 모서리");
                Assert.AreEqual(sheet.GetPixel(left, bottom + middle), sheet.GetPixel(left - i, bottom + middle), sheetPath + " 왼쪽 변");
                Assert.AreEqual(sheet.GetPixel(left + middle, top), sheet.GetPixel(left + middle, top + i), sheetPath + " 위 변");
            }

            Object.DestroyImmediate(sheet);
        }

        // 낱장 (size², 아래 줄부터) 과 시트의 (left, bottom) 에서 시작하는 같은 크기의 조각에서 네 채널 가운데 하나라도 다른 px 의 수.
        private static int CountDifferentPixels(Color32[] source, Color32[] sheet, int sheetWidth, int left, int bottom, int size)
        {
            int different = 0;
            for (int y = 0; y < size; y++)
            {
                int row = (bottom + y) * sheetWidth + left;
                for (int x = 0; x < size; x++)
                {
                    Color32 a = source[y * size + x];
                    Color32 b = sheet[row + x];
                    if (a.r != b.r || a.g != b.g || a.b != b.b || a.a != b.a)
                    {
                        different++;
                    }
                }
            }

            return different;
        }

        private static Texture2D ReadPng(string assetPath)
        {
            var texture = new Texture2D(ScratchTextureSize, ScratchTextureSize, TextureFormat.RGBA32, false);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(assetPath)), assetPath);
            return texture;
        }
    }
}
