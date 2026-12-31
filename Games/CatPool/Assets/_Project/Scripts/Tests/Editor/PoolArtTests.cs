using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>들여온 그림이 표(PoolArt.json)와 같고 빠짐없이 아틀라스에 들었는지 본다.</summary>
    public sealed class PoolArtTests
    {
        [Test]
        public void Sprites_AreImportedAsTheTableSays()
        {
            foreach (PoolArtEntry entry in PoolArtManifest.Load().Sprites.Where(entry => !entry.IsApp))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(entry.Path);
                Assert.IsNotNull(sprite, entry.Path);
                Assert.AreEqual(entry.PixelsPerUnit, sprite.pixelsPerUnit, entry.Path);
                Assert.AreEqual((Vector2)entry.Size, sprite.rect.size, entry.Path);
                Assert.Less(Vector2.Distance(entry.Pivot * entry.Size, sprite.pivot), 0.01f, entry.Path);
                Assert.AreEqual(entry.Border, sprite.border, entry.Path);
                Assert.LessOrEqual(Mathf.Max(sprite.texture.width, sprite.texture.height), PoolArtBuilder.MaxTextureSize, entry.Path);
            }
        }

        [Test]
        public void EveryPicture_IsInTheTable()
        {
            string[] known = PoolArtManifest.Load().Sprites.Select(entry => entry.Path).ToArray();
            string[] pictures = AssetDatabase.FindAssets("t:Texture2D", new[] { PoolPaths.ArtFolder }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => !path.StartsWith(PoolPaths.AtlasFolder)).ToArray();

            CollectionAssert.AreEquivalent(known, pictures);
        }

        [Test]
        public void Sprites_AreInTheAtlasOfTheirGroup()
        {
            foreach (PoolArtEntry entry in PoolArtManifest.Load().Sprites.Where(entry => !entry.IsAlone && !entry.IsApp))
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(PoolArtBuilder.AtlasPath(entry.Group));
                Assert.IsNotNull(atlas, entry.Group);
                Assert.IsTrue(atlas.CanBindTo(AssetDatabase.LoadAssetAtPath<Sprite>(entry.Path)), entry.Path);
            }
        }

        /// <summary>한 묶음이 두 장으로 갈리면 한 화면에서 그림을 번갈아 묶느라 그리는 횟수가 는다.</summary>
        [Test]
        public void Atlases_AllFitOnOnePage()
        {
            string[] paths = AssetDatabase.FindAssets("t:SpriteAtlas", new[] { PoolPaths.AtlasFolder }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            SpriteAtlas[] atlases = paths.Select(AssetDatabase.LoadAssetAtPath<SpriteAtlas>).ToArray();
            Assert.Greater(atlases.Length, 0);
            SpriteAtlasUtility.PackAtlases(atlases, EditorUserBuildSettings.activeBuildTarget);
            foreach (SpriteAtlas atlas in atlases)
            {
                var sprites = new Sprite[atlas.spriteCount];
                atlas.GetSprites(sprites);
                Texture2D[] pages = sprites.Select(sprite => sprite.texture).Distinct().ToArray();
                string sizes = string.Join(", ", pages.Select(page => page.width + "x" + page.height));
                foreach (Sprite sprite in sprites) Object.DestroyImmediate(sprite);
                TestContext.WriteLine(atlas.name + " " + sizes);
                Assert.AreEqual(1, pages.Length, atlas.name + ": " + sizes);
            }
        }

        /// <summary>사장님의 손 셋은 손목의 자리가 같아야 소매가 어긋나지 않는다: 크기가 같고 그림의 아래 끝이 소매에 닿아 있다.</summary>
        [Test]
        public void Hands_ShareTheSizeAndTheWrist()
        {
            var wrists = new List<Vector2Int>();
            foreach (string name in new[] { "Hand_Pull", "Hand_Rest", "Hand_Write" })
            {
                var picture = new Texture2D(2, 2);
                Assert.IsTrue(picture.LoadImage(File.ReadAllBytes(PoolPaths.ArtFolder + "/Hand/SPR_" + name + ".png")));
                Assert.AreEqual(new Vector2Int(252, 312), new Vector2Int(picture.width, picture.height), name);
                int[] solid = Enumerable.Range(0, picture.width).Where(x => picture.GetPixel(x, 0).a > 0.9f).ToArray();
                Assert.IsNotEmpty(solid, name);
                wrists.Add(new Vector2Int(solid.First(), solid.Last()));
                for (int y = 0; y < picture.height; y++) Assert.AreEqual(0f, picture.GetPixel(0, y).a + picture.GetPixel(picture.width - 1, y).a, name + " 의 옆이 잘렸다");
                for (int x = 0; x < picture.width; x++) Assert.AreEqual(0f, picture.GetPixel(x, picture.height - 1).a, name + " 의 위가 잘렸다");
                Object.DestroyImmediate(picture);
            }

            Assert.AreEqual(1, wrists.Distinct().Count(), string.Join(" ", wrists));
        }

        /// <summary>저장소는 공개다: 그림에 만든 곳의 자취(글 조각)를 싣지 않는다.</summary>
        [Test]
        public void Pictures_CarryNoText()
        {
            string[] files = Directory.GetFiles(PoolPaths.ArtFolder, "*.png", SearchOption.AllDirectories).Concat(Directory.GetFiles("../../Art/Pipeline/pool", "*.png", SearchOption.AllDirectories)).ToArray();
            Assert.IsNotEmpty(files);
            foreach (string file in files)
            {
                byte[] bytes = File.ReadAllBytes(file);
                for (int at = 8; at < bytes.Length;)
                {
                    int length = bytes[at] << 24 | bytes[at + 1] << 16 | bytes[at + 2] << 8 | bytes[at + 3];
                    string kind = System.Text.Encoding.ASCII.GetString(bytes, at + 4, 4);
                    CollectionAssert.Contains(new[] { "IHDR", "PLTE", "tRNS", "IDAT", "IEND" }, kind, file);
                    at += length + 12;
                }
            }
        }

        [Test]
        public void Build_Twice_ReimportsNothing()
        {
            string[] paths = PoolArtManifest.Load().Sprites.Select(entry => entry.Path).Append(PoolArtBuilder.AtlasPath(PoolArtBuilder.UiGroup)).ToArray();
            Hash128[] before = paths.Select(path => AssetDatabase.GetAssetDependencyHash(path)).ToArray();
            PoolArtBuilder.Build();

            for (int i = 0; i < paths.Length; i++) Assert.AreEqual(before[i], AssetDatabase.GetAssetDependencyHash(paths[i]), paths[i]);
        }
    }
}
