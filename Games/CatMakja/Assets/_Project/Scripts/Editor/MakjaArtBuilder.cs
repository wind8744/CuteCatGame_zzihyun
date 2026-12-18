using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using CatGames.Cats.Editor;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 그림을 목록(`MakjaArt.json`)대로 들여오고 아틀라스로 묶는다. 설정이 이미 같은 그림은 다시 들여오지 않는다.
    /// 아틀라스는 맵마다 하나(판에 쓰는 맵 하나만 메모리에 오른다), 맵의 그림 가운데 여러 곳이 쓰는 것 하나, 판 어디서나 쓰는 것 하나, UI 하나, 공통 패키지의 고양이 하나다.
    /// </summary>
    public static class MakjaArtBuilder
    {
        internal const string CharactersAtlas = "ATL_Characters";
        internal const string MatchAtlas = "ATL_Match";
        internal const string MapSharedAtlas = "ATL_MapShared";
        internal const string IosPlatform = "iPhone";

        // ASTC 6×6 블록이 이웃 그림의 픽셀을 함께 담지 않게 블록보다 넓게 벌린다 (CatVillage 에서 확인한 값)
        internal const int AtlasPadding = 8;
        internal const int MaxTextureSize = 2048;

        private const string AtlasPrefix = "ATL_";
        private const string HeroBackingPrefix = "SPR_HeroBacking_";
        private const string AtlasExtension = ".spriteatlasv2";
        private const string DefaultPlatform = "DefaultTexturePlatform";
        private const string UiGroup = "UI";

        // 맵의 그림이면서 다른 맵이나 타이틀, 스티커북도 쓰는 것. 제 맵의 아틀라스에 두면 그 맵이 통째로 따라온다 (MapGroupTests 가 지킨다).
        private static readonly HashSet<string> s_sharedMapSprites = new HashSet<string>
        {
            "SPR_Alley_StartLine", "SPR_Alley_FinishLine", "SPR_AlleyDecal_ChalkArrow", "SPR_AlleyDecal_ChalkFish", "SPR_AlleyDecal_Drain",
            "SPR_AlleyDecal_PawPrints", "SPR_AlleyDecal_Puddle", "SPR_AlleyChoke_Wall", "SPR_AlleyBoxPile_3", "SPR_Alley_FlowerPot_B",
            "SPR_Alley_TrashCan", "SPR_Boot_Stand", "SPR_Living_Rug",

            // 타이틀의 리그 보상(§11.2)과 메타 화면의 머리 장식
            "SPR_AlleyBoxPile_2", "SPR_Rooftop_PepperPot", "SPR_Market_FishBox", "SPR_Living_YarnBasket", "SPR_Living_ToyMouse",
            "SPR_Rooftop_Laundry_Still", "SPR_Market_Bulbs",

            // 엔딩 컷의 거실 벽 (CutBuilder)
            "SPR_Living_CatTower", "SPR_Living_Plant", "SPR_LivingChoke_Shelf",
        };

        [MenuItem("CatGames/Makja/Build Art Imports")]
        public static void Build()
        {
            MakjaArtManifest manifest = MakjaArtManifest.Load();
            var order = new List<string>();
            var members = new Dictionary<string, List<Object>>();
            foreach (MakjaArtEntry entry in manifest.Sprites)
            {
                Import(entry);
                if (!entry.StandsAlone) Add(order, members, AtlasOf(entry), entry.Path);
            }

            // 고양이 자세 그림의 들여오기는 공통 패키지의 것이다. 묶기만 한다.
            foreach (string path in CatPoseSetBuilder.AllSpritePaths())
            {
                Add(order, members, CharactersAtlas, path);
            }

            // 위로 달리는 뒷모습은 이 게임만 쓴다
            foreach (string path in CatPoseSetBuilder.RunBackSpritePaths())
            {
                Add(order, members, CharactersAtlas, path);
            }

            // 옆 달리기·밀치기·눈물 고인 시무룩도 이 게임만 쓴다
            foreach (string path in CatPoseSetBuilder.ActionSpritePaths())
            {
                Add(order, members, CharactersAtlas, path);
            }

            MakjaDataBuilder.EnsureFolder(MakjaPaths.AtlasFolder);
            foreach (string atlas in order)
            {
                BuildAtlas(atlas, members[atlas]);
            }
        }

        internal static string AtlasPath(string atlas)
        {
            return MakjaPaths.AtlasFolder + "/" + atlas + AtlasExtension;
        }

        /// <summary>그 그림이 들어가는 아틀라스. 판 어디서나 쓰는 작은 묶음 셋은 한 장에 모은다.</summary>
        internal static string AtlasOf(MakjaArtEntry entry)
        {
            if (s_sharedMapSprites.Contains(entry.Name)) return MapSharedAtlas;

            // 내 고양이의 받침은 몸 바로 밑에 그려진다. 몸과 같은 장에 들어야 한 번에 그려지고, 경기 아틀라스가 한 단계 커지지 않는다.
            if (entry.Name.StartsWith(HeroBackingPrefix, StringComparison.Ordinal)) return CharactersAtlas;
            switch (entry.Group)
            {
                case "Common":
                case "Props":
                case "Fx":
                    return MatchAtlas;
                default:
                    return AtlasPrefix + entry.Group;
            }
        }

        /// <summary>iOS 의 압축: 선이 가는 고양이와 UI 는 4×4, 나머지는 6×6 (CatVillage 의 확대 비교로 정한 기준).</summary>
        internal static TextureImporterFormat IosFormat(string atlas)
        {
            return atlas == CharactersAtlas || atlas == AtlasPrefix + UiGroup ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
        }

        private static void Add(List<string> order, Dictionary<string, List<Object>> members, string atlas, string path)
        {
            if (!members.TryGetValue(atlas, out List<Object> list))
            {
                list = new List<Object>();
                members.Add(atlas, list);
                order.Add(atlas);
            }

            list.Add(MakjaDataBuilder.LoadRequired<Sprite>(path));
        }

        private static void Import(MakjaArtEntry entry)
        {
            var importer = AssetImporter.GetAtPath(entry.Path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("텍스처로 들여올 수 없다: " + entry.Path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (entry.Size != new Vector2Int(width, height))
            {
                throw new InvalidOperationException(entry.Path + " 의 크기가 목록과 다르다: " + width + "×" + height + ", 목록 " + entry.Size);
            }

            string before = EditorJsonUtility.ToJson(importer);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = entry.PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.isReadable = false;
            importer.maxTextureSize = MaxTextureSize;
            importer.wrapMode = entry.StandsAlone ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            // 아틀라스에 드는 그림은 압축하지 않고 둔다. 압축은 아틀라스가 한 번만 한다 (두 번 하면 선이 뭉개진다).
            importer.textureCompression = entry.StandsAlone ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = entry.Pivot;
            settings.spriteBorder = entry.Border;

            // 늘이거나 되풀이하는 그림은 사각형이어야 조각이 맞는다. 나머지는 투명한 곳을 덜 그리게 외곽을 딴다.
            settings.spriteMeshType = entry.Tiled || entry.HasBorder ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);

            if (entry.StandsAlone)
            {
                TextureImporterPlatformSettings ios = importer.GetPlatformTextureSettings(IosPlatform);
                ApplyIos(ios, TextureImporterFormat.ASTC_6x6);
                importer.SetPlatformTextureSettings(ios);
            }

            if (EditorJsonUtility.ToJson(importer) != before) importer.SaveAndReimport();
        }

        private static void BuildAtlas(string name, List<Object> sprites)
        {
            string path = AtlasPath(name);
            var atlas = new SpriteAtlasAsset();
            atlas.Add(sprites.ToArray());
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
            defaults.textureCompression = TextureImporterCompression.Compressed;
            defaults.crunchedCompression = false;
            importer.SetPlatformSettings(defaults);

            TextureImporterPlatformSettings ios = importer.GetPlatformSettings(IosPlatform);
            ApplyIos(ios, IosFormat(name));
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
    }
}
