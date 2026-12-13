using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 타일의 아틀라스를 빌더가 직접 붙인다 (M10b S2). Unity 의 Sprite Atlas 는 여백을 투명(알파 0)으로 두어
    /// Bilinear 가 칸의 가장자리에서 그 투명을 섞고, 바탕이 칸 사이로 비친다 (PaintedSeamTests 실측).
    /// 그래서 타일마다 가장자리 픽셀을 바깥으로 늘린 칸에 넣은 한 장(ATL_&lt;이름&gt;.png)을 만들고, 그 안의 100² 를 스프라이트로 자른다.
    /// </summary>
    internal static class PaintedTileSheet
    {
        /// <summary>
        /// 가장자리를 바깥으로 늘리는 픽셀 수. Bilinear 는 1 이면 되지만, ASTC 6×6 블록이 이웃 칸의 픽셀을 섞지 않도록
        /// 칸 한 변(100 + 2×4 = 108)을 블록 크기의 배수로 맞춘다.
        /// </summary>
        internal const int Extrude = 4;

        /// <summary>시트에서 타일 하나가 차지하는 칸의 한 변.</summary>
        internal const int Slot = PaintedArtRules.TileCanvas + 2 * Extrude;

        /// <summary>시트의 경로 (아틀라스 폴더 안의 ATL_&lt;이름&gt;.png).</summary>
        internal static string SheetPath(string atlasName)
        {
            return PaintedArtBuilder.AtlasFolder + "/" + atlasName + ".png";
        }

        /// <summary>타일 그림들을 한 장으로 붙이고 들여와, 그림의 이름으로 자른 스프라이트를 돌려준다.</summary>
        internal static Dictionary<string, Sprite> Build(string atlasName, List<PaintedArtBuilder.ResolvedEntry> tiles)
        {
            int columns = Math.Min(tiles.Count, PaintedArtRules.MaxAtlasSize / Slot);
            int rows = (tiles.Count + columns - 1) / columns;
            if (rows * Slot > PaintedArtRules.MaxAtlasSize)
            {
                throw new InvalidOperationException("타일이 너무 많아 " + atlasName + " 한 장(" + PaintedArtRules.MaxAtlasSize + ")에 들어가지 않는다: " + tiles.Count);
            }

            int width = columns * Slot;
            int height = rows * Slot;
            var sheet = new Color32[width * height];
            var rects = new Rect[tiles.Count];
            for (int i = 0; i < tiles.Count; i++)
            {
                // 목록의 순서대로 왼쪽 위부터 채운다 (같은 목록이면 같은 자리).
                int left = (i % columns) * Slot;
                int bottom = height - (i / columns + 1) * Slot;
                CopyExtruded(tiles[i].Path, sheet, width, left, bottom);
                rects[i] = new Rect(left + Extrude, bottom + Extrude, PaintedArtRules.TileCanvas, PaintedArtRules.TileCanvas);
            }

            string path = SheetPath(atlasName);
            WritePng(path, sheet, width, height);
            Import(path, tiles, rects);

            var sprites = new Dictionary<string, Sprite>();
            foreach (Object asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    sprites.Add(sprite.name, sprite);
                }
            }

            return sprites;
        }

        // 원본 100² 를 칸에 놓고, 바깥 Extrude 줄은 가장 가까운 가장자리 픽셀로 채운다.
        private static void CopyExtruded(string sourcePath, Color32[] sheet, int sheetWidth, int left, int bottom)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                texture.LoadImage(File.ReadAllBytes(sourcePath));
                Color32[] source = texture.GetPixels32();
                int size = PaintedArtRules.TileCanvas;
                for (int y = 0; y < Slot; y++)
                {
                    int sourceY = Mathf.Clamp(y - Extrude, 0, size - 1);
                    for (int x = 0; x < Slot; x++)
                    {
                        int sourceX = Mathf.Clamp(x - Extrude, 0, size - 1);
                        sheet[(bottom + y) * sheetWidth + left + x] = source[sourceY * size + sourceX];
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static void WritePng(string path, Color32[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static void Import(string path, List<PaintedArtBuilder.ResolvedEntry> tiles, Rect[] rects)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            PaintedArtRules.ApplyTileSheet(importer);
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var capability = provider.GetDataProvider<ISpriteFrameEditCapability>();
            if (capability != null && !capability.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite))
            {
                throw new InvalidOperationException("타일 시트의 스프라이트를 자를 수 없다: " + path);
            }

            var spriteRects = new SpriteRect[tiles.Count];
            var pairs = new List<SpriteNameFileIdPair>();
            for (int i = 0; i < tiles.Count; i++)
            {
                // 스프라이트의 id 를 이름에서 정한다. 다시 만들어도 같은 id 라 TILE_ 에셋의 참조가 그대로다.
                GUID id = StableId(tiles[i].Name);
                spriteRects[i] = new SpriteRect
                {
                    name = tiles[i].Name,
                    spriteID = id,
                    rect = rects[i],
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero,
                };
                pairs.Add(new SpriteNameFileIdPair(tiles[i].Name, id));
            }

            provider.SetSpriteRects(spriteRects);
            var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names?.SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();
        }

        private static GUID StableId(string name)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(name));
                var hex = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash)
                {
                    hex.Append(value.ToString("x2"));
                }

                return new GUID(hex.ToString());
            }
        }
    }
}
