using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using CatGames.CatGolf.Data;
using CatGames.Cats;
using CatGames.Cats.Editor;
using CatGames.UI.SceneBuilding;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Editor
{
    /// <summary>
    /// 그림을 표(`GolfArt.json`)대로 들여오고 아틀라스로 묶고, 뷰가 읽는 에셋(SO_PlayArt_Main, SO_HeroLook_…)을 채운다. 설정이 이미 같은 그림은 다시 들여오지 않는다.
    /// 홀의 바닥은 홀의 묶음에만 있어야 하고 되풀이하는 그림은 제 텍스처라야 하고 규칙집과 이야기의 큰 그림은 볼 때만 읽어야 해서 아틀라스에 넣지 않는다. 고양이는 한 마리가 아틀라스 하나다: 쓰는 털만 메모리에 오른다.
    /// </summary>
    internal static class GolfArtBuilder
    {
        public const string PlayAtlas = "ATL_Play";
        public const string UiAtlas = "ATL_Ui";
        public const string DailyAtlas = "ATL_Daily";
        public const string CatAtlasPrefix = "ATL_Cat_";
        public const string IosPlatform = "iPhone";

        /// <summary>홀에 사는 고양이들.</summary>
        public const string Mochi = "Mochi";
        public const string Nabi = "Nabi";
        public const string Kkami = "Kkami";

        public const int MaxTextureSize = 2048;

        // ASTC 6×6 블록이 이웃 그림의 픽셀을 함께 담지 않게 블록보다 넓게 벌린다 (첫 게임에서 확인한 값)
        private const int AtlasPadding = 8;
        private const string AtlasExtension = ".spriteatlasv2";
        private const string DefaultPlatform = "DefaultTexturePlatform";
        private const string UiGroup = "UI";
        private const string DailyMapPrefix = "SPR_DailyMini_";
        private const string PlayGroup = "Play";
        private const string CourseGroup = "Course";
        private const string TrailTile = "SPR_Trail_Chalk";
        private const string UnlitShader = "Universal Render Pipeline/2D/Sprite-Unlit-Default";
        private const float LogoPixelsPerUnit = 100f;
        private const int StepCount = 3;

        public static void Build()
        {
            GolfArtManifest manifest = GolfArtManifest.Load();
            foreach (GolfArtEntry entry in manifest.Sprites) Import(entry);
            foreach (string code in new[] { GolfStrings.KoreanCode, GolfStrings.EnglishCode }) ImportLogo(GolfPaths.Logo(code));

            EnsureFolder(GolfPaths.AtlasFolder);
            BuildAtlas(PlayAtlas, manifest.Sprites.Where(entry => entry.Group == PlayGroup && !entry.IsTiled && !IsHeroPrint(entry.Path)).Select(entry => entry.Path), TextureImporterFormat.ASTC_6x6);
            BuildAtlas(UiAtlas, manifest.Sprites.Where(entry => entry.Group == UiGroup && !IsDailyMap(entry.Path)).Select(entry => entry.Path), TextureImporterFormat.ASTC_4x4);
            BuildAtlas(DailyAtlas, manifest.Sprites.Where(entry => IsDailyMap(entry.Path)).Select(entry => entry.Path), TextureImporterFormat.ASTC_4x4);
            foreach (string fur in CatPoseSetBuilder.HeroFurIds()) BuildAtlas(CatAtlasPrefix + CatPoseSetBuilder.HeroName + fur, HeroSprites(fur), TextureImporterFormat.ASTC_4x4);
            BuildAtlas(CatAtlasPrefix + Mochi, ResidentSprites(Mochi), TextureImporterFormat.ASTC_4x4);
            foreach (string cat in new[] { Nabi, Kkami }) BuildAtlas(CatAtlasPrefix + cat, ResidentSprites(cat).Concat(ResidentActions(cat)), TextureImporterFormat.ASTC_4x4);

            FillPlayArt();
            FillGimmickArt();
            foreach (string fur in CatPoseSetBuilder.HeroFurIds()) FillHeroLook(fur);
            AssetDatabase.SaveAssets();
        }

        internal static string AtlasPath(string atlas)
        {
            return GolfPaths.AtlasFolder + "/" + atlas + AtlasExtension;
        }

        private static IEnumerable<string> ResidentSprites(string cat)
        {
            return CatPoseSetBuilder.Poses().Select(pose => CatPoseSetBuilder.ResidentSpritePath(cat, pose));
        }

        private static IEnumerable<string> ResidentActions(string cat)
        {
            return CatPoseSetBuilder.ActionPoses().Select(pose => CatPoseSetBuilder.ResidentActionPath(cat, pose));
        }

        private static IEnumerable<string> HeroSprites(string fur)
        {
            return CatPoseSetBuilder.Poses().Select(pose => CatPoseSetBuilder.HeroSpritePath(fur, pose))
                .Append(CatPoseSetBuilder.HeroRunBackPath(fur, CatRunBackStep.Left))
                .Append(CatPoseSetBuilder.HeroRunBackPath(fur, CatRunBackStep.Right))
                .Concat(CatPoseSetBuilder.ActionPoses().Select(pose => CatPoseSetBuilder.HeroActionPath(fur, pose)))
                .Append(HeroPrintPath(fur));
        }

        // 발자국은 그 털의 아틀라스에 함께 든다: 털의 묶음이 놀이의 아틀라스를 끌고 들어가지 않는다
        private static string HeroPrintPath(string fur)
        {
            return GolfPaths.ArtFolder + "/" + PlayGroup + "/SPR_PawPrint_" + fur + ".png";
        }

        // 타이틀의 창 하나만 쓰는 56장이다. UI 의 아틀라스에 넣으면 두 장으로 갈린다.
        private static bool IsDailyMap(string path)
        {
            return Path.GetFileName(path).StartsWith(DailyMapPrefix, StringComparison.Ordinal);
        }

        private static bool IsHeroPrint(string path)
        {
            return CatPoseSetBuilder.HeroFurIds().Any(fur => HeroPrintPath(fur) == path);
        }

        private static void Import(GolfArtEntry entry)
        {
            TextureImporter importer = ImporterOf(entry.Path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (entry.Size != new Vector2Int(width, height))
            {
                throw new InvalidDataException(entry.Path + " 의 크기가 표와 다르다: " + width + "×" + height + ", 표 " + entry.Size);
            }

            bool standsAlone = entry.IsTiled || (entry.Group != PlayGroup && entry.Group != UiGroup);

            // 늘이거나 되풀이하는 그림은 사각형이어야 조각이 맞는다. 나머지는 투명한 곳을 덜 그리게 외곽을 딴다.
            SpriteMeshType mesh = entry.IsTiled || entry.HasBorder || entry.Group == UiGroup ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            Apply(importer, entry.PixelsPerUnit, entry.Pivot, entry.Border, mesh, entry.IsTiled, standsAlone ? TextureImporterFormat.ASTC_6x6 : (TextureImporterFormat?)null);
        }

        private static void ImportLogo(string path)
        {
            Apply(ImporterOf(path), LogoPixelsPerUnit, new Vector2(0.5f, 0.5f), Vector4.zero, SpriteMeshType.FullRect, false, TextureImporterFormat.ASTC_4x4);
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

        private static void BuildAtlas(string name, IEnumerable<string> sprites, TextureImporterFormat iosFormat)
        {
            string path = AtlasPath(name);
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

        private static void FillPlayArt()
        {
            PlayArtAsset art = GolfDataBuilder.LoadOrCreate<PlayArtAsset>(GolfPaths.PlayArt);
            SceneFields.Fill(
                art,
                ("_spriteMaterial", Load<Material>(GolfPaths.UnlitMaterial)),
                ("_trailMaterial", TileMaterial(GolfPaths.TrailMaterial, TrailTile)),
                ("_teeMat", Play("SPR_Tee_Mat")),
                ("_cupHole", Play("SPR_Cup_Hole")),
                ("_cupWand", Play("SPR_Cup_Wand")),
                ("_mochiCushion", Play("SPR_Mochi_Cushion")),
                ("_ballShadow", Play("SPR_Ball_Shadow")),
                ("_catShadow", Play("SPR_Cat_Shadow")),
                ("_ballGhost", Play("SPR_Fx_BallGhost")),
                ("_aimDot", Play("SPR_Aim_Dot")),
                ("_pouncePaw", Play("SPR_Pounce_Paw")),
                ("_pounceRing", Play("SPR_Pounce_Ring")),
                ("_pounceReach", Play("SPR_Pounce_Reach")),
                ("_arrowShaft", Play("SPR_Arrow_Shaft")),
                ("_arrowHead", Play("SPR_Arrow_Head")),
                ("_arrowLanding", Play("SPR_Arrow_Landing")),
                ("_pullOrigin", Play("SPR_Pull_Origin")),
                ("_pullKnob", Play("SPR_Pull_Knob")),
                ("_pullLine", Play("SPR_Pull_Line")),
                ("_guideHand", Play("SPR_Guide_Hand")),
                ("_sparkle", Play("SPR_Fx_Sparkle")),
                ("_ring", Play("SPR_Fx_Ring")),
                ("_feather", Play("SPR_Fx_Feather")),
                ("_impact", Play("SPR_Fx_Impact")),
                ("_groom", Play("SPR_Fx_Groom")));
            SceneFields.FillArray(art, "_breaths", Steps("SPR_Fx_Breath", StepCount));
            SceneFields.FillArray(art, "_ballRolls", Enum.GetNames(typeof(BallKind)).SelectMany(ball => Steps("SPR_Ball" + ball + "_Roll", PlayArtAsset.BallRollCount)).ToArray());
            SceneFields.FillArray(art, "_dust", Steps("SPR_Fx_Dust", StepCount));
        }

        private static void FillGimmickArt()
        {
            GimmickArtAsset art = GolfDataBuilder.LoadOrCreate<GimmickArtAsset>(GolfPaths.GimmickArt);
            SceneFields.Fill(
                art,
                ("_boxArrow", Play("SPR_Box_Arrow")),
                ("_catnip", Play("SPR_Catnip_Patch")),
                ("_catnipTrampled", Play("SPR_Catnip_Trampled")),
                ("_catnipPrint", Play("SPR_PawPrint_Nip")),
                ("_catnipLeaf", Play("SPR_Fx_Leaf")),
                ("_waterDrop", Play("SPR_Fx_Drop")),
                ("_sandGrain", Play("SPR_Fx_Grain")),
                ("_pushRing", Play("SPR_Push_Ring")),
                ("_pushPrint", Play("SPR_Push_Print")),
                ("_mote", Play("SPR_Fx_Mote")),
                ("_catGlow", Play("SPR_Cat_Glow")));
            FillBox(art, "_boxIn", "SPR_Box_In");
            FillBox(art, "_boxOut", "SPR_Box_Out");
            FillBox(art, "_wheeledIn", "SPR_Box_In_Wheels");
            FillBox(art, "_wheeledOut", "SPR_Box_Out_Wheels");
            FillPusher(art, "_nabi", Nabi);
            FillPusher(art, "_kkami", Kkami);
            SceneFields.FillArray(art, "_ripples", Steps("SPR_Water_Ripple", StepCount));
            SceneFields.FillArray(art, "_splashes", Steps("SPR_Fx_Splash", StepCount));
            SceneFields.FillArray(art, "_sandBursts", Steps("SPR_Fx_Sand", StepCount));
            SceneFields.FillArray(art, "_backdrops", Enumerable.Range(HoleNumbers.First, HoleNumbers.Last).Select(number => (Object)Load<Sprite>(BackdropPath(number))).ToArray());

            // 값이 그대로여도 다시 쓴다: 코드에서 지운 칸이 파일에 남아 없는 그림을 가리키지 않게
            EditorUtility.SetDirty(art);
        }

        private static void FillBox(GimmickArtAsset art, string field, string picture)
        {
            SceneFields.Fill(art, (field + "._still", Play(picture)), (field + "._bump", Play(picture + "_Bump")), (field + "._front", Play(picture + "_Front")));
        }

        private static void FillPusher(GimmickArtAsset art, string field, string cat)
        {
            SceneFields.Fill(
                art,
                (field + "._print", Play("SPR_" + cat + "_Print")),
                (field + "._ring", Play("SPR_" + cat + "_Ring")),
                (field + "._cushion", Play("SPR_" + cat + "_Cushion")));
        }

        // 홀마다의 배경이 있으면 그것을 (새벽 골프장은 홀마다 밝기가 다르다), 없으면 코스의 것을 쓴다
        private static string BackdropPath(int holeNumber)
        {
            string[] courses = { "Living", "Backyard", "Alley", "Lawn" };
            string path = GolfPaths.ArtFolder + "/" + CourseGroup + "/SPR_" + courses[HoleNumbers.CourseOf(holeNumber)] + "_Backdrop";
            string own = path + holeNumber + ".png";
            return File.Exists(own) ? own : path + ".png";
        }

        // 이름 뒤에 0 부터 번호가 붙는 그림
        private static Object[] Steps(string name, int count)
        {
            return Enumerable.Range(0, count).Select(i => (Object)Play(name + i)).ToArray();
        }

        private static void FillHeroLook(string fur)
        {
            HeroLookAsset look = GolfDataBuilder.LoadOrCreate<HeroLookAsset>(GolfPaths.HeroLook(fur));
            SceneFields.Fill(
                look,
                ("_poses", Load<CatPoseSet>(CatPoseSetBuilder.HeroPoseSetPath(fur))),
                ("_runBack", Load<CatRunBackSet>(CatPoseSetBuilder.HeroRunBackSetPath(fur))),
                ("_actions", Load<CatActionSet>(CatPoseSetBuilder.HeroActionSetPath(fur))),
                ("_pawPrint", Load<Sprite>(HeroPrintPath(fur))));

            // 값이 그대로여도 다시 쓴다: 코드에서 지운 칸이 파일에 남아 없는 그림을 가리키지 않게
            EditorUtility.SetDirty(look);
        }

        // 선(LineRenderer)을 따라 되풀이하는 그림의 재질. 텍스처가 아틀라스에 들면 되풀이할 수 없어 제 것을 가리킨다.
        private static Material TileMaterial(string path, string tile)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(UnlitShader));
                AssetDatabase.CreateAsset(material, path);
            }

            var texture = Load<Texture2D>(GolfPaths.ArtFolder + "/" + PlayGroup + "/" + tile + ".png");
            if (material.mainTexture != texture)
            {
                material.mainTexture = texture;
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        private static Sprite Play(string name)
        {
            return Load<Sprite>(GolfPaths.ArtFolder + "/" + PlayGroup + "/" + name + ".png");
        }

        internal static Sprite Ui(string name)
        {
            return Load<Sprite>(GolfPaths.ArtFolder + "/" + UiGroup + "/" + name + ".png");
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
