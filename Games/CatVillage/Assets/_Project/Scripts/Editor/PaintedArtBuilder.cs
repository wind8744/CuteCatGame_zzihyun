using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.Core;
using CatGames.Cats.Editor;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 새 그림(Art/Pipeline 이 다듬은 PNG)을 목록(PaintedArt.json)에서 읽어 에셋으로 만든다 (M10b S2).
    /// 그림마다 들여오기 설정을 정하고(PaintedArtRules), 타일이면 TILE_ 에셋을 만들고, 목록의 아틀라스(ATL_)를 다시 만든다.
    /// 키 큰 그림의 앞뒤를 정하는 2D 렌더러의 정렬 축도 여기서 맞춘다. 다시 실행하면 같은 에셋이 나온다.
    /// 임시 그림(Placeholder*)은 건드리지 않는다. 둘은 새 그림이 없는 곳에서 함께 쓰인다.
    /// 고양이 자세 그림은 목록 밖, 공통 패키지(com.catgames.cats)에 있다: 들여오기는 패키지 빌더(CatPoseSetBuilder)가 하고 여기서는 CharactersAtlas 에 묶기만 한다.
    /// </summary>
    public static class PaintedArtBuilder
    {
        internal const string PaintedFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Painted";
        internal const string ManifestPath = PaintedFolder + "/PaintedArt.json";
        internal const string AtlasFolder = PaintedFolder + "/Atlases";
        internal const string AtlasExtension = ".spriteatlasv2";
        internal const string Renderer2DPath = PlaceholderWorldBuilder.ProjectRoot + "/Settings/Renderer2D.asset";

        /// <summary>공통 패키지의 고양이 자세 그림을 묶는 아틀라스. 압축은 캐릭터(ASTC 4×4)다. 목록의 그림은 이 아틀라스에 넣지 않는다.</summary>
        internal const string CharactersAtlas = "ATL_Characters";

        /// <summary>키 큰 그림의 앞뒤: 화면 위(y 가 큰) 것이 멀다. 같은 정렬 순서 안에서는 y 가 작은 것이 앞에 그려진다.</summary>
        internal static readonly Vector3 SortAxis = new Vector3(0f, 1f, 0f);

        private const string SpritePrefix = "SPR_";
        private const string TileSpritePrefix = "SPR_Tile_";
        private const string TilePrefix = "TILE_";
        private const string AtlasPrefix = "ATL_";
        private const string PngExtension = ".png";

        // TransparencySortMode.CustomAxis. Renderer2DData 의 필드는 공개 setter 가 없어 직렬화 필드로 쓴다.
        private const int CustomAxisSortMode = 3;
        private const string SortModeProperty = "m_TransparencySortMode";
        private const string SortAxisProperty = "m_TransparencySortAxis";

        // 알파가 이 값(0..255) 이상인 픽셀을 그림으로 본다. postprocess.py 는 그림 상자 밖을 완전히 투명(0)하게 두고,
        // 상자의 맨 아래 줄에는 옅은 가장자리라도 남으므로 0 이 아니면 그림이다.
        private const byte VisibleAlpha = 1;

        [MenuItem("CatGames/Setup/Build Painted Art")]
        public static void Build()
        {
            PaintedArtManifest manifest = PaintedArtManifest.Load(ManifestPath);
            List<ResolvedEntry> entries = Resolve(manifest);
            DeleteRetiredFiles();

            // 고양이 자세 그림은 패키지 빌더가 패키지의 규격대로 들여온다. 아틀라스에는 목록의 그림보다 먼저 넣는다 (옮기기 전 목록의 순서).
            CatPoseSetBuilder.ImportSprites();
            foreach (ResolvedEntry entry in entries)
            {
                ImportSprite(entry);
            }

            var atlasEntries = new List<ResolvedEntry>(PackageEntries());
            atlasEntries.AddRange(entries);
            BuildAtlases(atlasEntries);
            ApplySorting();
            AssetDatabase.SaveAssets();
            CatLog.Info("새 그림 " + entries.Count + "장을 들여오고 패키지의 고양이 그림 " + (atlasEntries.Count - entries.Count) + "장을 묶었다");
        }

        /// <summary>공통 패키지의 고양이 자세 그림을 CharactersAtlas 의 캐릭터로 푼 것. 패키지 빌더의 순서다.</summary>
        internal static List<ResolvedEntry> PackageEntries()
        {
            var entries = new List<ResolvedEntry>();
            foreach (string path in CatPoseSetBuilder.AllSpritePaths())
            {
                entries.Add(new ResolvedEntry(path, Path.GetFileNameWithoutExtension(path), PaintedArtKind.Character, CharactersAtlas));
            }

            return entries;
        }

        /// <summary>
        /// 지운 그림 (M11 R2, §9 178): 아이템이 없어진 호미·물뿌리개의 아이콘과, 판에 그림이 없는 표지판, 작은 하트로 바뀐 먹은 표시 (M11c S22b). PaintedFolder 아래의 경로다.
        /// 목록(PaintedArt.json)에 다시 넣지 못하고 (Resolve 가 막는다), 파일이 남아 있으면 Build 가 그림과 그 그림에서 만든 TILE_ 를 지운다.
        /// 만드는 쪽(Art/Pipeline 의 make_icons.py, spec.json 의 sign.signs)에서도 뺐다.
        /// </summary>
        internal static string[] CreateRetiredFiles()
        {
            return new[] { "Icons/SPR_Icon_Hoe.png", "Icons/SPR_Icon_WateringCan.png", "Village/SPR_ExpansionSign_Default.png", "Village/SPR_Mark_Fed.png" };
        }

        /// <summary>목록의 줄을 검사하고 경로·종류를 푼다. 규격에 맞지 않는 그림이 하나라도 있으면 아무것도 만들지 않고 멈춘다.</summary>
        internal static List<ResolvedEntry> Resolve(PaintedArtManifest manifest)
        {
            var entries = new List<ResolvedEntry>();
            var names = new HashSet<string>();
            string[] retired = CreateRetiredFiles();
            foreach (PaintedArtEntry raw in manifest.Sprites)
            {
                if (Array.IndexOf(retired, raw.File) >= 0)
                {
                    throw Invalid(raw.File, "지운 그림이다 (CreateRetiredFiles). 다시 쓰려면 그 표에서 먼저 뺀다");
                }

                if (!Enum.TryParse(raw.Kind, false, out PaintedArtKind kind) || !Enum.IsDefined(typeof(PaintedArtKind), kind))
                {
                    throw Invalid(raw.File, "모르는 종류: " + raw.Kind);
                }

                string path = PaintedFolder + "/" + raw.File;
                string name = Path.GetFileNameWithoutExtension(path);
                if (!path.EndsWith(PngExtension, StringComparison.Ordinal) || !name.StartsWith(SpritePrefix, StringComparison.Ordinal))
                {
                    throw Invalid(raw.File, "그림은 SPR_<대상>_<상태>.png 여야 한다");
                }

                if (kind == PaintedArtKind.Tile && !name.StartsWith(TileSpritePrefix, StringComparison.Ordinal))
                {
                    throw Invalid(raw.File, "타일 그림은 SPR_Tile_<이름>.png 여야 한다 (TILE_<이름> 을 만든다)");
                }

                if (string.IsNullOrEmpty(raw.Atlas) || !raw.Atlas.StartsWith(AtlasPrefix, StringComparison.Ordinal))
                {
                    throw Invalid(raw.File, "아틀라스 이름은 ATL_ 로 시작해야 한다: " + raw.Atlas);
                }

                if (raw.Atlas == CharactersAtlas)
                {
                    throw Invalid(raw.File, CharactersAtlas + " 는 공통 패키지의 고양이 그림만 묶는다 (PackageEntries)");
                }

                if (!names.Add(name))
                {
                    throw Invalid(raw.File, "같은 이름의 그림이 둘이다");
                }

                CheckPixels(path, kind);
                entries.Add(new ResolvedEntry(path, name, kind, raw.Atlas));
            }

            return entries;
        }

        /// <summary>그 아틀라스의 경로.</summary>
        internal static string AtlasPath(string atlasName)
        {
            return AtlasFolder + "/" + atlasName + AtlasExtension;
        }

        /// <summary>
        /// 그림에서 만드는 TILE_ 에셋의 경로. 그림과 같은 폴더다. 바닥 타일 SPR_Tile_&lt;이름&gt; 은 TILE_&lt;이름&gt;,
        /// 타일맵에 서는 소품 SPR_&lt;대상&gt;_&lt;상태&gt; 는 TILE_&lt;대상&gt;_&lt;상태&gt; 다.
        /// </summary>
        internal static string TilePath(string spritePath)
        {
            string fileName = Path.GetFileNameWithoutExtension(spritePath);
            string prefix = fileName.StartsWith(TileSpritePrefix, StringComparison.Ordinal) ? TileSpritePrefix : SpritePrefix;
            string name = fileName.Substring(prefix.Length);
            return Path.GetDirectoryName(spritePath).Replace('\\', '/') + "/" + TilePrefix + name + ".asset";
        }

        /// <summary>타일맵에 칸마다 세우는 소품인가 (나무, 집, 좌판, 울타리). 이런 그림에는 TILE_ 에셋을 함께 만든다.</summary>
        internal static bool StandsOnTilemap(PaintedArtKind kind)
        {
            return kind == PaintedArtKind.TallProp || kind == PaintedArtKind.Fence;
        }

        // 캔버스 크기와, 서는 그림이면 맨 아래 줄이 발바닥 줄인지 본다. Art/Pipeline 의 규격이 바뀌면 여기서 잡힌다.
        private static void CheckPixels(string path, PaintedArtKind kind)
        {
            if (!File.Exists(path))
            {
                throw Invalid(path, "파일이 없다");
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path)))
                {
                    throw Invalid(path, "PNG 로 읽을 수 없다");
                }

                if (!PaintedArtRules.CanvasFits(kind, texture.width, texture.height, out string expected))
                {
                    throw Invalid(path, kind + " 은 " + expected + " 이어야 한다 (지금 " + texture.width + "×" + texture.height + ")");
                }

                if (PaintedArtRules.StandsOnFeet(kind))
                {
                    int lowest = LowestVisibleRow(texture.GetPixels32(), texture.width);
                    if (!PaintedArtRules.FeetRowFits(kind, lowest))
                    {
                        throw Invalid(path, "발바닥이 아래에서 " + PaintedArtRules.FeetMarginPixels + " px 줄에 있어야 한다 (지금 " + lowest + "). postprocess.py 로 다듬었는지 본다");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        /// <summary>보이는 픽셀이 있는 가장 아래 줄 (아래에서 센 번호). 없으면 -1.</summary>
        internal static int LowestVisibleRow(Color32[] pixels, int width)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a >= VisibleAlpha)
                {
                    return i / width;
                }
            }

            return -1;
        }

        private static void ImportSprite(ResolvedEntry entry)
        {
            AssetDatabase.ImportAsset(entry.Path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(entry.Path) as TextureImporter;
            if (importer == null)
            {
                throw Invalid(entry.Path, "텍스처로 들여올 수 없다");
            }

            PaintedArtRules.ApplyImport(importer, entry.Kind);
            importer.SaveAndReimport();
        }

        // 타일 에셋은 원본 PNG 가 아니라 시트에서 자른 스프라이트를 가리킨다.
        private static void BuildTile(ResolvedEntry entry, Sprite sprite)
        {
            var tile = LoadOrCreateAsset<Tile>(TilePath(entry.Path));
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
        }

        // 목록에 나온 아틀라스를 처음 나온 순서로, 그림은 목록 순서로 넣어 다시 만든다. 타일의 아틀라스는 시트(ATL_….png), 나머지는 Sprite Atlas(.spriteatlasv2)다.
        // 목록에 없는 아틀라스는 지운다 (이 폴더는 빌더의 것이다).
        private static void BuildAtlases(List<ResolvedEntry> entries)
        {
            EnsureFolder(AtlasFolder);
            var order = new List<string>();
            var members = new Dictionary<string, List<ResolvedEntry>>();
            foreach (ResolvedEntry entry in entries)
            {
                if (!members.TryGetValue(entry.Atlas, out List<ResolvedEntry> list))
                {
                    list = new List<ResolvedEntry>();
                    members.Add(entry.Atlas, list);
                    order.Add(entry.Atlas);
                }
                else if (!ShareAtlas(list[0].Kind, entry.Kind))
                {
                    throw Invalid(entry.Path, "한 아틀라스에는 압축이 같은 종류만 넣고, 타일은 타일끼리 넣는다: " + entry.Atlas + " 에 " + list[0].Kind + " 와 " + entry.Kind);
                }

                list.Add(entry);
            }

            var built = new List<string>();
            foreach (string atlasName in order)
            {
                List<ResolvedEntry> list = members[atlasName];
                if (list[0].Kind == PaintedArtKind.Tile)
                {
                    BuildTileSheet(atlasName, list);
                    built.Add(PaintedTileSheet.SheetPath(atlasName));
                }
                else
                {
                    BuildAtlas(atlasName, list);
                    built.Add(AtlasPath(atlasName));
                    BuildStandingTiles(list);
                }
            }

            DeleteStaleAtlases(built);
        }

        // 아틀라스 하나는 압축 설정 하나다 (PaintedArtRules.ApplyAtlas). 타일은 Sprite Atlas 가 아니라 시트에 들어간다.
        private static bool ShareAtlas(PaintedArtKind first, PaintedArtKind other)
        {
            bool firstIsTile = first == PaintedArtKind.Tile;
            bool otherIsTile = other == PaintedArtKind.Tile;
            return firstIsTile == otherIsTile && PaintedArtRules.IosFormat(first) == PaintedArtRules.IosFormat(other);
        }

        // 타일맵에 서는 소품은 원본 스프라이트를 가리키는 TILE_ 를 함께 만든다. 아틀라스가 그 스프라이트를 묶어 그린다.
        private static void BuildStandingTiles(List<ResolvedEntry> list)
        {
            foreach (ResolvedEntry entry in list)
            {
                if (StandsOnTilemap(entry.Kind))
                {
                    BuildTile(entry, LoadRequiredAsset<Sprite>(entry.Path));
                }
            }
        }

        // 타일은 Sprite Atlas 대신 가장자리를 늘린 시트에 넣는다 (PaintedTileSheet). 시트의 스프라이트로 TILE_ 에셋을 만든다.
        private static void BuildTileSheet(string atlasName, List<ResolvedEntry> list)
        {
            Dictionary<string, Sprite> sprites = PaintedTileSheet.Build(atlasName, list);
            foreach (ResolvedEntry entry in list)
            {
                if (!sprites.TryGetValue(entry.Name, out Sprite sprite))
                {
                    throw Invalid(entry.Path, "타일 시트 " + atlasName + " 에 이 그림의 스프라이트가 없다");
                }

                BuildTile(entry, sprite);
            }
        }

        private static void BuildAtlas(string atlasName, List<ResolvedEntry> list)
        {
            var sprites = new Object[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                sprites[i] = LoadRequiredAsset<Sprite>(list[i].Path);
            }

            string path = AtlasPath(atlasName);
            var atlas = new SpriteAtlasAsset();
            atlas.Add(sprites);
            SpriteAtlasAsset.Save(atlas, path);
            Object.DestroyImmediate(atlas);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            if (importer == null)
            {
                throw Invalid(path, "아틀라스로 들여올 수 없다");
            }

            PaintedArtRules.ApplyAtlas(importer, list[0].Kind);
            importer.SaveAndReimport();
        }

        // 지운 그림의 파일이 남아 있으면 지운다 (.meta 는 AssetDatabase 가 함께 지운다). 그 그림에서 만든 TILE_ 가 있으면 그것도.
        // 아틀라스는 이 뒤에 목록대로 다시 만들어지므로 지운 그림이 빠진다.
        private static void DeleteRetiredFiles()
        {
            foreach (string file in CreateRetiredFiles())
            {
                string path = PaintedFolder + "/" + file;
                DeleteIfPresent(TilePath(path));
                DeleteIfPresent(path);
            }
        }

        private static void DeleteIfPresent(string path)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) == null && !File.Exists(path))
            {
                return;
            }

            if (!AssetDatabase.DeleteAsset(path))
            {
                throw Invalid(path, "지운 그림의 파일을 지우지 못했다");
            }
        }

        private static void DeleteStaleAtlases(List<string> keep)
        {
            foreach (string guid in AssetDatabase.FindAssets(string.Empty, new[] { AtlasFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                bool isAtlas = path.EndsWith(AtlasExtension, StringComparison.Ordinal) || path.EndsWith(PngExtension, StringComparison.Ordinal);
                if (isAtlas && !keep.Contains(path))
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }
        }

        // 같은 정렬 순서(order in layer) 안의 앞뒤를 y 로 정한다. 스프라이트는 피벗(발바닥)이, Individual 모드 타일맵은 칸의 자리가 기준이다.
        private static void ApplySorting()
        {
            var renderer = LoadRequiredAsset<ScriptableObject>(Renderer2DPath);
            var serialized = new SerializedObject(renderer);
            SerializedProperty mode = serialized.FindProperty(SortModeProperty);
            SerializedProperty axis = serialized.FindProperty(SortAxisProperty);
            if (mode == null || axis == null)
            {
                throw Invalid(Renderer2DPath, "2D 렌더러의 정렬 필드를 찾을 수 없다");
            }

            mode.intValue = CustomAxisSortMode;
            axis.vector3Value = SortAxis;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
        }

        private static InvalidOperationException Invalid(string path, string message)
        {
            return new InvalidOperationException("새 그림 " + path + ": " + message);
        }

        /// <summary>검사를 마친 목록의 한 줄.</summary>
        internal readonly struct ResolvedEntry
        {
            public ResolvedEntry(string path, string name, PaintedArtKind kind, string atlas)
            {
                Path = path;
                Name = name;
                Kind = kind;
                Atlas = atlas;
            }

            public string Path { get; }

            public string Name { get; }

            public PaintedArtKind Kind { get; }

            public string Atlas { get; }
        }
    }
}
