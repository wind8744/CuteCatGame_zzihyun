using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using CatGames.Cats.Editor;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 그림을 표(`PoolArt.json`)대로 들여오고 묶음(폴더)마다 아틀라스 하나(ATL_<묶음>)로 묶는다. 설정이 이미 같은 그림은 다시 들여오지 않는다.
    /// 되풀이하는 그림(tiled)과 언어마다 하나만 읽는 로고는 제 텍스처로 두고 아틀라스에 넣지 않는다. 앱 아이콘은 ProjectSetup 이 들여온다.
    /// </summary>
    internal static class PoolArtBuilder
    {
        public const string UiGroup = "UI";
        public const string BustGroup = "Busts";
        public const string ShapeGroup = "Shapes";
        public const string AtlasPrefix = "ATL_";
        public const string IosPlatform = "iPhone";
        public const int MaxTextureSize = 2048;

        // ASTC 6×6 블록이 이웃 그림의 픽셀을 함께 담지 않게 블록보다 넓게 벌린다 (첫 게임에서 확인한 값)
        private const int AtlasPadding = 8;
        private const string AtlasExtension = ".spriteatlasv2";
        private const string DefaultPlatform = "DefaultTexturePlatform";

        public static void Build()
        {
            PoolArtManifest manifest = PoolArtManifest.Load();
            foreach (PoolArtEntry entry in manifest.Sprites.Where(entry => !entry.IsApp)) Import(entry);

            EnsureFolder(PoolPaths.AtlasFolder);
            foreach (IGrouping<string, PoolArtEntry> group in manifest.Sprites.Where(entry => !entry.IsAlone && !entry.IsApp).GroupBy(entry => entry.Group))
            {
                // 가는 선이 많은 화면 그림과 작은 얼굴만 덜 누른다
                TextureImporterFormat format = group.Key == UiGroup || group.Key == BustGroup ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
                BuildAtlas(AtlasPath(group.Key), group.Select(entry => entry.Path), format);
            }

            // 고양이마다 한 장: 세 마리만 나오는 판에 여섯 마리를 싣지 않게 한다. 얼굴의 선이 가늘어 덜 누른다.
            foreach (IGrouping<string, string> cat in CatSprites().GroupBy(CatOf))
            {
                BuildAtlas(AtlasPath(cat.Key), cat, TextureImporterFormat.ASTC_4x4);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>이 게임이 쓰는 공통 고양이 그림 전부. 걷기와 시무룩은 쓰지 않지만 자세 모음이 물고 있어 함께 실리므로 같이 묶는다.</summary>
        internal static IEnumerable<string> CatSprites()
        {
            return CatPoseSetBuilder.AllSpritePaths().Concat(CatPoseSetBuilder.RunBackSpritePaths()).Concat(CatPoseSetBuilder.ActionSpritePaths());
        }

        /// <summary>그 그림이 드는 묶음. SPR_CatMochi_Stand 는 CatMochi, SPR_CatHero_Tuxedo_Stand 는 CatHeroTuxedo 다.</summary>
        internal static string CatOf(string path)
        {
            const string Hero = "CatHero";
            string[] parts = Path.GetFileNameWithoutExtension(path).Split('_');
            return parts[1] == Hero ? Hero + parts[2] : parts[1];
        }

        internal static string AtlasPath(string group)
        {
            return PoolPaths.AtlasFolder + "/" + AtlasPrefix + group + AtlasExtension;
        }

        internal static Sprite Ui(string name) => Load<Sprite>(PoolPaths.ArtFolder + "/" + UiGroup + "/" + name + ".png");

        internal static Sprite Art(string group, string name) => Load<Sprite>(PoolPaths.ArtFolder + "/" + group + "/SPR_" + name + ".png");

        internal static Sprite Shape(string name) => Load<Sprite>(PoolPaths.ArtFolder + "/" + ShapeGroup + "/SPR_Shape_" + name + ".png");

        private static void Import(PoolArtEntry entry)
        {
            TextureImporter importer = ImporterOf(entry.Path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (entry.Size != new Vector2Int(width, height))
            {
                throw new InvalidDataException(entry.Path + " 의 크기가 표와 다르다: " + width + "×" + height + ", 표 " + entry.Size);
            }

            // 늘이거나 되풀이하는 그림은 사각형이어야 조각이 맞는다. 나머지는 투명한 곳을 덜 그리게 외곽을 딴다.
            SpriteMeshType mesh = entry.IsAlone || entry.HasBorder || entry.Group == UiGroup ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            Apply(importer, entry.PixelsPerUnit, entry.Pivot, entry.Border, mesh, entry.IsTiled, !entry.IsAlone ? (TextureImporterFormat?)null : entry.IsTiled ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4);
        }

        // ios 가 있으면 제 텍스처로 쓰는 그림이라 여기서 압축한다. 없으면 아틀라스가 한 번만 압축한다 (두 번 하면 선이 뭉개진다).
        private static void Apply(TextureImporter importer, float pixelsPerUnit, Vector2 pivot, Vector4 border, SpriteMeshType mesh, bool isTiled, TextureImporterFormat? ios)
        {
            string before = EditorJsonUtility.ToJson(importer);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.isReadable = false;
            importer.maxTextureSize = MaxTextureSize;
            importer.wrapMode = isTiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.textureCompression = ios.HasValue ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteBorder = border;
            settings.spriteMeshType = mesh;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            if (ios.HasValue)
            {
                TextureImporterPlatformSettings platform = importer.GetPlatformTextureSettings(IosPlatform);
                ApplyIos(platform, ios.Value);
                importer.SetPlatformTextureSettings(platform);
            }

            if (EditorJsonUtility.ToJson(importer) != before) importer.SaveAndReimport();
        }

        private static TextureImporter ImporterOf(string path)
        {
            return AssetImporter.GetAtPath(path) as TextureImporter ?? throw new InvalidOperationException("텍스처로 들여올 수 없다: " + path);
        }

        private static void BuildAtlas(string path, IEnumerable<string> sprites, TextureImporterFormat iosFormat)
        {
            var atlas = new SpriteAtlasAsset();
            atlas.Add(sprites.Select(sprite => (Object)Load<Sprite>(sprite)).ToArray());
            SpriteAtlasAsset.Save(atlas, path);
            Object.DestroyImmediate(atlas);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            if (importer == null) throw new InvalidOperationException("아틀라스로 들여올 수 없다: " + path);
            string before = EditorJsonUtility.ToJson(importer);
            importer.includeInBuild = true;

            SpriteAtlasTextureSettings texture = importer.textureSettings;
            texture.filterMode = FilterMode.Bilinear;
            texture.generateMipMaps = false;
            texture.sRGB = true;
            texture.readable = false;
            importer.textureSettings = texture;

            // 회전과 외곽 맞춤은 끈다: UI 와 늘이는 그림이 사각형을 그대로 쓴다. 알파 늘리기는 가장자리에 검은 테가 섞이지 않게 한다.
            SpriteAtlasPackingSettings packing = importer.packingSettings;
            packing.padding = AtlasPadding;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.enableAlphaDilation = true;
            importer.packingSettings = packing;

            TextureImporterPlatformSettings defaults = importer.GetPlatformSettings(DefaultPlatform);
            defaults.maxTextureSize = MaxTextureSize;
            defaults.textureCompression = TextureImporterCompression.CompressedHQ;
            defaults.crunchedCompression = false;
            importer.SetPlatformSettings(defaults);

            TextureImporterPlatformSettings ios = importer.GetPlatformSettings(IosPlatform);
            ApplyIos(ios, iosFormat);
            importer.SetPlatformSettings(ios);
            if (EditorJsonUtility.ToJson(importer) != before) importer.SaveAndReimport();
        }

        private static void ApplyIos(TextureImporterPlatformSettings ios, TextureImporterFormat format)
        {
            ios.overridden = true;
            ios.maxTextureSize = MaxTextureSize;
            ios.format = format;
            ios.textureCompression = TextureImporterCompression.Compressed;
            ios.crunchedCompression = false;
        }

        internal static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException("에셋이 없다: " + path);
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }
    }
}
