using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>들여온 그림이 표(GolfArt.json)와 같은지, 뷰가 읽는 에셋이 다 찼는지 본다.</summary>
    public sealed class GolfArtTests
    {
        // 거실은 그림이 있어야 한다. 다른 코스는 그려지는 대로 붙는다.
        private const int LivingRoomHoles = 9;

        [Test]
        public void Sprites_AreImportedAsTheTableSays()
        {
            foreach (GolfArtEntry entry in GolfArtManifest.Load().Sprites)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(entry.Path);
                Assert.IsNotNull(sprite, entry.Path);
                Assert.AreEqual(entry.PixelsPerUnit, sprite.pixelsPerUnit, entry.Path);
                Assert.AreEqual((Vector2)entry.Size, sprite.rect.size, entry.Path);
                Assert.Less(Vector2.Distance(entry.Pivot * entry.Size, sprite.pivot), 0.01f, entry.Path);
                Assert.AreEqual(entry.Border, sprite.border, entry.Path);
                Assert.LessOrEqual(Mathf.Max(sprite.texture.width, sprite.texture.height), GolfArtBuilder.MaxTextureSize, entry.Path);
            }
        }

        [Test]
        public void EveryPicture_IsInTheTable()
        {
            var known = GolfArtManifest.Load().Sprites.Select(entry => entry.Path).ToHashSet();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { GolfPaths.ArtFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                // 로고는 고르기 전의 임시 그림이라 표 밖에 있다
                if (path == GolfPaths.Logo(GolfStrings.KoreanCode) || path == GolfPaths.Logo(GolfStrings.EnglishCode)) continue;
                if (path.StartsWith(GolfPaths.AtlasFolder)) continue;
                Assert.IsTrue(known.Contains(path), "표에 없는 그림이다: " + path);
            }
        }

        [Test]
        public void LookAssets_HaveNoEmptyField()
        {
            foreach (string path in new[] { GolfPaths.PlayArt, GolfPaths.HeroLook("CheeseTabby"), GolfPaths.HeroLook("GreyTabby"), GolfPaths.HeroLook("Tuxedo"), GolfPaths.SoundSet })
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                Assert.IsNotNull(asset, path);
                SerializedProperty property = new SerializedObject(asset).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    Assert.IsNotNull(property.objectReferenceValue, path + " 의 빈 칸: " + property.propertyPath);
                }
            }
        }

        [Test]
        public void Holes_HaveThePictureThatIsPainted()
        {
            foreach (HoleSource hole in HoleSource.ReadAll())
            {
                var asset = AssetDatabase.LoadAssetAtPath<HoleAsset>(hole.AssetPath);
                bool isPainted = System.IO.File.Exists(GolfPaths.HolePicture(hole.Number));
                Assert.AreEqual(isPainted, asset.Picture != null, hole.FileName);
                if (hole.Number <= LivingRoomHoles) Assert.IsTrue(isPainted, hole.FileName);
            }
        }

        [Test]
        public void Build_Twice_ReimportsNothing()
        {
            string[] paths = GolfArtManifest.Load().Sprites.Select(entry => entry.Path)
                .Append(GolfPaths.PlayArt).Append(GolfPaths.SoundSet).Append(GolfPaths.HeroLook("CheeseTabby"))
                .Append(GolfArtBuilder.AtlasPath(GolfArtBuilder.PlayAtlas)).ToArray();
            Hash128[] before = paths.Select(path => AssetDatabase.GetAssetDependencyHash(path)).ToArray();
            GolfArtBuilder.Build();
            GolfAudioBuilder.Build();

            for (int i = 0; i < paths.Length; i++) Assert.AreEqual(before[i], AssetDatabase.GetAssetDependencyHash(paths[i]), paths[i]);
        }
    }
}
