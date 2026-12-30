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
            foreach (PoolArtEntry entry in PoolArtManifest.Load().Sprites)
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
            foreach (PoolArtEntry entry in PoolArtManifest.Load().Sprites.Where(entry => !entry.IsTiled))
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
