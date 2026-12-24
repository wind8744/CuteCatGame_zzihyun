using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>들여온 그림이 표(GolfArt.json)와 같은지, 뷰가 읽는 에셋이 다 찼는지 본다.</summary>
    public sealed class GolfArtTests
    {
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

                // 앱 아이콘과 실행 화면은 게임 안에서 그리지 않는다
                if (path == GolfPaths.AppIcon || path == GolfPaths.LaunchMark) continue;
                Assert.IsTrue(known.Contains(path), "표에 없는 그림이다: " + path);
            }
        }

        [Test]
        public void LookAssets_HaveNoEmptyField()
        {
            foreach (string path in new[] { GolfPaths.PlayArt, GolfPaths.GimmickArt, GolfPaths.HeroLook("CheeseTabby"), GolfPaths.HeroLook("GreyTabby"), GolfPaths.HeroLook("Tuxedo"), GolfPaths.SoundSet })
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
        public void Holes_All_HaveTheirOwnPicture()
        {
            foreach (HoleSource hole in HoleSource.ReadAll())
            {
                var asset = AssetDatabase.LoadAssetAtPath<HoleAsset>(hole.AssetPath);
                Assert.IsNotNull(asset.Picture, hole.FileName);
                Assert.AreEqual(GolfPaths.HolePicture(hole.Number), AssetDatabase.GetAssetPath(asset.Picture), hole.FileName);
            }
        }

        [Test]
        public void HolePictures_CoverTheFrameOfTheRoom()
        {
            // 홀의 글을 고치고 그림을 다시 굽지 않으면 여기서 걸린다: 카메라가 맞추는 테가 그림 밖으로 나간다
            const float Close = 0.02f;
            foreach (HoleSource hole in HoleSource.ReadAll())
            {
                Bounds picture = AssetDatabase.LoadAssetAtPath<HoleAsset>(hole.AssetPath).Picture.bounds;
                Rect frame = HoleFraming.FrameOf(HoleText.Parse(hole.Text));
                Assert.LessOrEqual(frame.yMax, picture.max.y + Close, hole.FileName);
                Assert.GreaterOrEqual(frame.yMin, picture.min.y - Close, hole.FileName);
                Assert.Less(picture.max.y - frame.yMax, 1f, hole.FileName);
                Assert.Less(frame.yMin - picture.min.y, 1f, hole.FileName);
                Assert.LessOrEqual(frame.xMax, picture.max.x + Close, hole.FileName);
                Assert.GreaterOrEqual(frame.xMin, picture.min.x - Close, hole.FileName);
            }
        }

        [Test]
        public void Balls_All_HaveFourPicturesOfTheirOwn()
        {
            var art = AssetDatabase.LoadAssetAtPath<PlayArtAsset>(GolfPaths.PlayArt);
            foreach (BallKind kind in Enum.GetValues(typeof(BallKind)))
            {
                for (int step = 0; step < 2 * PlayArtAsset.BallRollCount; step++)
                {
                    Assert.AreEqual("SPR_Ball" + kind + "_Roll" + step % PlayArtAsset.BallRollCount, art.GetBallRoll(kind, step).name);
                }
            }
        }

        [Test]
        public void Backdrops_OfEveryHole_BelongToItsCourse()
        {
            string[] courses = { "Living", "Backyard", "Alley", "Lawn" };
            var art = AssetDatabase.LoadAssetAtPath<GimmickArtAsset>(GolfPaths.GimmickArt);
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                string own = number < 28 ? string.Empty : number.ToString();
                Assert.AreEqual("SPR_" + courses[HoleNumbers.CourseOf(number)] + "_Backdrop" + own, art.GetBackdrop(number).name);
            }
        }

        /// <summary>한 묶음이 두 장으로 갈리면 홀 안에서 그림을 번갈아 묶느라 그리는 횟수가 는다.</summary>
        [Test]
        public void Atlases_AllFitOnOnePage()
        {
            string[] paths = AssetDatabase.FindAssets("t:SpriteAtlas", new[] { GolfPaths.AtlasFolder }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            SpriteAtlas[] atlases = paths.Select(AssetDatabase.LoadAssetAtPath<SpriteAtlas>).ToArray();
            Assert.Greater(atlases.Length, 0);
            SpriteAtlasUtility.PackAtlases(atlases, EditorUserBuildSettings.activeBuildTarget);
            foreach (SpriteAtlas atlas in atlases)
            {
                var sprites = new Sprite[atlas.spriteCount];
                atlas.GetSprites(sprites);
                Texture2D[] pages = sprites.Select(sprite => sprite.texture).Distinct().ToArray();
                string sizes = string.Join(", ", pages.Select(page => page.width + "x" + page.height));
                foreach (Sprite sprite in sprites) UnityEngine.Object.DestroyImmediate(sprite);
                TestContext.WriteLine(atlas.name + " " + sizes);
                Assert.AreEqual(1, pages.Length, atlas.name + ": " + sizes);
            }
        }

        [Test]
        public void Build_Twice_ReimportsNothing()
        {
            string[] paths = GolfArtManifest.Load().Sprites.Select(entry => entry.Path)
                .Append(GolfPaths.PlayArt).Append(GolfPaths.GimmickArt).Append(GolfPaths.SoundSet).Append(GolfPaths.HeroLook("CheeseTabby"))
                .Append(GolfArtBuilder.AtlasPath(GolfArtBuilder.PlayAtlas)).ToArray();
            Hash128[] before = paths.Select(path => AssetDatabase.GetAssetDependencyHash(path)).ToArray();
            GolfArtBuilder.Build();
            GolfAudioBuilder.Build();

            for (int i = 0; i < paths.Length; i++) Assert.AreEqual(before[i], AssetDatabase.GetAssetDependencyHash(paths[i]), paths[i]);
        }
    }
}
