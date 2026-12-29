using System;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 새 그림의 들여오기와 아틀라스 규칙을 정하는 유일한 곳 (CatVillage 문서 §8.15, M10b S2).
    /// 임시 그림(PlaceholderArt: Point, 16 px)의 규칙은 여기와 상관없다.
    /// </summary>
    internal static class PaintedArtRules
    {
        /// <summary>1 유닛 = 100 px (CLAUDE.md §6).</summary>
        internal const int PixelsPerUnit = 100;

        /// <summary>캐릭터·키 큰 소품의 캔버스 한 변 (§6).</summary>
        internal const int CharacterCanvas = 256;

        /// <summary>타일 한 칸의 한 변. 한 칸이 한 유닛이다.</summary>
        internal const int TileCanvas = 100;

        /// <summary>아이콘의 한 변.</summary>
        internal const int IconCanvas = 128;

        /// <summary>
        /// 발바닥이 놓이는 줄 (캔버스 아래에서 센 픽셀). Art/Pipeline/spec.json 의 post.margin 과 같아야 한다:
        /// postprocess.py 가 그림의 맨 아래를 이 줄에, 발의 가운데를 캔버스 가로 가운데에 둔다. 빌더가 PNG 로 확인한다.
        /// </summary>
        internal const int FeetMarginPixels = 4;

        /// <summary>키 큰 소품의 캔버스 폭의 상한. 집 한 채(칸 넷 + 처마)가 들어간다.</summary>
        internal const int TallPropMaxWidth = 512;

        /// <summary>키 큰 소품의 캔버스 높이의 상한. 집 한 채(고양이 키의 두 배쯤)가 들어간다.</summary>
        internal const int TallPropMaxHeight = 384;

        /// <summary>아틀라스 한 장의 최대 한 변 (§6).</summary>
        internal const int MaxAtlasSize = 2048;

        /// <summary>
        /// 아틀라스에서 그림 사이의 여백. ASTC 6×6 블록이 이웃 그림의 픽셀을 함께 담지 않으려면 6 보다 커야 하고,
        /// Bilinear 가 이웃을 읽지 않으려면 1 이상이면 된다. 4(기본값)는 블록 하나가 두 그림에 걸칠 수 있다.
        /// </summary>
        internal const int AtlasPadding = 8;

        /// <summary>
        /// 서 있는 것(고양이, 주민, 애완동물, 목장 동물, 시설, 밭의 작물)의 정렬 순서. 이 순서 안에서는 발바닥(피벗, 작물은 타일의 앵커)의 y 가 작은 것이 앞이다 (2D 렌더러의 정렬 축).
        /// 그 위에 뜨는 표시(하트, 느낌표)는 11, 바닥에 놓인 것(흙, 가구, 채집물)은 이보다 작다.
        /// </summary>
        internal const int CharacterSortingOrder = 9;

        /// <summary>모든 플랫폼에 쓰는 기본 설정의 이름.</summary>
        internal const string DefaultPlatformName = "DefaultTexturePlatform";

        /// <summary>iOS 플랫폼 설정의 이름.</summary>
        internal const string IosPlatformName = "iPhone";

        /// <summary>
        /// iOS 의 압축. 6×6 이 기본이고, 확대 비교에서 선이 뭉개진 캐릭터·UI 만 4×4 로 둔다 (S2 결정. 근거는 게임 문서 §8.15).
        /// </summary>
        internal static TextureImporterFormat IosFormat(PaintedArtKind kind)
        {
            switch (kind)
            {
                case PaintedArtKind.Character:
                case PaintedArtKind.Icon:
                    return TextureImporterFormat.ASTC_4x4;
                case PaintedArtKind.TallProp:
                case PaintedArtKind.Fence:
                case PaintedArtKind.Tile:
                    return TextureImporterFormat.ASTC_6x6;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        /// <summary>서 있는 것의 SpriteRenderer 를 한 정렬 순서와 피벗 기준 앞뒤로 둔다.</summary>
        internal static void ApplyCharacterSorting(SpriteRenderer renderer)
        {
            renderer.sortingOrder = CharacterSortingOrder;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        /// <summary>
        /// 그 종류에 맞는 캔버스인가. 캐릭터 256², 타일 100², 아이콘 128² 는 크기가 정해져 있고, 키 큰 소품은 높이 384·폭 512 이하의 짝수,
        /// 울타리 조각은 폭 100·높이 256 이하다. 맞지 않으면 expected 에 규칙을 적는다.
        /// </summary>
        internal static bool CanvasFits(PaintedArtKind kind, int width, int height, out string expected)
        {
            switch (kind)
            {
                case PaintedArtKind.Character:
                    expected = CharacterCanvas + "×" + CharacterCanvas;
                    return width == CharacterCanvas && height == CharacterCanvas;
                case PaintedArtKind.TallProp:
                    // 짝수여야 발바닥 가운데가 픽셀 경계에 와서 피벗이 정확히 0.5 다.
                    expected = "폭 " + TallPropMaxWidth + "·높이 " + TallPropMaxHeight + " 이하의 짝수";
                    return width <= TallPropMaxWidth && height <= TallPropMaxHeight && width % 2 == 0 && height % 2 == 0;
                case PaintedArtKind.Fence:
                    expected = "폭 " + TileCanvas + ", 높이 " + CharacterCanvas + " 이하";
                    return width == TileCanvas && height <= CharacterCanvas;
                case PaintedArtKind.Tile:
                    expected = TileCanvas + "×" + TileCanvas;
                    return width == TileCanvas && height == TileCanvas;
                case PaintedArtKind.Icon:
                    expected = IconCanvas + "×" + IconCanvas;
                    return width == IconCanvas && height == IconCanvas;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        /// <summary>발바닥으로 서는 그림인가 (캐릭터, 키 큰 소품, 울타리). 아니면 가운데가 피벗이다.</summary>
        internal static bool StandsOnFeet(PaintedArtKind kind)
        {
            return kind == PaintedArtKind.Character || kind == PaintedArtKind.TallProp || kind == PaintedArtKind.Fence;
        }

        /// <summary>
        /// 보이는 가장 아래 줄(아래에서 센 픽셀)이 그 종류의 규칙에 맞는가. 캐릭터와 키 큰 소품은 정확히 발바닥 줄이고,
        /// 울타리는 기둥이 땅에 박혀 그 줄 아래까지 내려가도 된다. 서지 않는 그림은 늘 맞다.
        /// </summary>
        internal static bool FeetRowFits(PaintedArtKind kind, int lowestVisibleRow)
        {
            switch (kind)
            {
                case PaintedArtKind.Character:
                case PaintedArtKind.TallProp:
                    return lowestVisibleRow == FeetMarginPixels;
                case PaintedArtKind.Fence:
                    return lowestVisibleRow >= 0 && lowestVisibleRow <= FeetMarginPixels;
                default:
                    return true;
            }
        }

        /// <summary>정규화한 피벗 (0..1). 서는 그림은 발바닥 줄의 가로 가운데, 아니면 가운데다. height 는 그림의 세로 픽셀.</summary>
        internal static Vector2 Pivot(PaintedArtKind kind, int height)
        {
            if (!StandsOnFeet(kind))
            {
                return new Vector2(0.5f, 0.5f);
            }

            return new Vector2(0.5f, (float)FeetMarginPixels / height);
        }

        /// <summary>그림 한 장의 들여오기 설정을 정한다. 호출한 쪽이 SaveAndReimport 한다.</summary>
        internal static void ApplyImport(TextureImporter importer, PaintedArtKind kind)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;

            // 원본은 아틀라스에 들어가 빌드에 따로 실리지 않는다. 압축은 아틀라스가 한 번만 한다 (두 번 압축하면 선이 더 뭉개진다).
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            importer.GetSourceTextureWidthAndHeight(out int _, out int height);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = Pivot(kind, height);

            // 타일은 칸을 빈틈없이 덮어야 하므로 사각형 그대로 그린다. 나머지는 투명한 곳을 덜 그리게 외곽을 딴다.
            settings.spriteMeshType = kind == PaintedArtKind.Tile ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
        }

        /// <summary>
        /// 빌더가 붙인 타일 시트(ATL_Tiles.png)의 설정. 그림 한 장과 같은 들여오기에 여러 스프라이트로 자르고, 시트 자체가 아틀라스이므로
        /// 아틀라스와 같은 압축을 건다. 스프라이트의 자리는 PaintedTileSheet 가 정한다. 호출한 쪽이 SaveAndReimport 한다.
        /// </summary>
        internal static void ApplyTileSheet(TextureImporter importer)
        {
            ApplyImport(importer, PaintedArtKind.Tile);
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.maxTextureSize = MaxAtlasSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = false;

            TextureImporterPlatformSettings ios = importer.GetPlatformTextureSettings(IosPlatformName);
            ios.overridden = true;
            ios.maxTextureSize = MaxAtlasSize;
            ios.format = IosFormat(PaintedArtKind.Tile);
            ios.textureCompression = TextureImporterCompression.Compressed;
            ios.crunchedCompression = false;
            importer.SetPlatformTextureSettings(ios);
        }

        /// <summary>아틀라스 한 장의 설정을 정한다. 한 아틀라스에는 한 종류만 들어간다. 호출한 쪽이 SaveAndReimport 한다.</summary>
        internal static void ApplyAtlas(SpriteAtlasImporter importer, PaintedArtKind kind)
        {
            importer.includeInBuild = true;

            SpriteAtlasTextureSettings texture = importer.textureSettings;
            texture.filterMode = FilterMode.Bilinear;
            texture.generateMipMaps = false;
            texture.sRGB = true;
            texture.readable = false;
            importer.textureSettings = texture;

            // 회전과 외곽 맞춤 포장은 끈다: UI Image 와 타일이 사각형을 그대로 쓰고, 같은 입력이면 같은 배치가 나와야 한다.
            // 알파 늘리기는 여백에 가장자리 색을 채워 Bilinear 가 투명한 가장자리에서 검은 테를 섞지 않게 한다.
            SpriteAtlasPackingSettings packing = importer.packingSettings;
            packing.padding = AtlasPadding;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.enableAlphaDilation = true;
            importer.packingSettings = packing;

            TextureImporterPlatformSettings defaults = importer.GetPlatformSettings(DefaultPlatformName);
            defaults.maxTextureSize = MaxAtlasSize;
            defaults.textureCompression = TextureImporterCompression.Compressed;
            defaults.crunchedCompression = false;
            importer.SetPlatformSettings(defaults);

            TextureImporterPlatformSettings ios = importer.GetPlatformSettings(IosPlatformName);
            ios.overridden = true;
            ios.maxTextureSize = MaxAtlasSize;
            ios.format = IosFormat(kind);
            ios.textureCompression = TextureImporterCompression.Compressed;
            ios.crunchedCompression = false;
            importer.SetPlatformSettings(ios);
        }
    }
}
