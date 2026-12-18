using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.Cats.Editor.Tests
{
    /// <summary>
    /// CatPoseSetBuilder 가 들여온 자세 그림과 만든 자세 모음이 표와 규격대로인지 본다 (캔버스, PPU, 발바닥 피벗, 압축 없음, 보는 쪽, 머리의 자리).
    /// 에셋이 없거나 다르면 메뉴 CatGames/Cats/Rebuild Pose Sets 를 실행한다. 그림의 픽셀 내용은 보지 않는다 (같은 이름으로 다시 그려 바꿔 끼운다).
    /// </summary>
    public sealed class CatPoseSetAssetTests
    {
        private const int HeroFurCount = 3;
        private const int ResidentCount = 3;
        private const int PoseCount = 5;
        private const int StepCount = 2;
        private const int ActionCount = 5;
        private const float PivotTolerance = 0.0001f;
        private const string DefaultFurId = "CheeseTabby";

        [Test]
        public void AllSpritePaths_EveryFurAndResident_HasFivePosesEach()
        {
            List<string> paths = CatPoseSetBuilder.AllSpritePaths();

            Assert.AreEqual((HeroFurCount + ResidentCount) * PoseCount, paths.Count);
            Assert.AreEqual(paths.Count, new HashSet<string>(paths).Count, "같은 그림이 두 번 나온다");
            Assert.AreEqual(DefaultFurId, CatPoseSetBuilder.HeroFurIds()[0], "첫 털이 기본 털이다");
        }

        [Test]
        public void Sprites_EveryPose_IsImportedToTheSharedSpec()
        {
            List<string> paths = CatPoseSetBuilder.AllSpritePaths();
            paths.AddRange(CatPoseSetBuilder.RunBackSpritePaths());
            paths.AddRange(CatPoseSetBuilder.ActionSpritePaths());
            foreach (string path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, "그림이 없다: " + path);
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, path);
                Assert.AreEqual(CatPoseSetBuilder.PixelsPerUnit, importer.spritePixelsPerUnit, path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path + " 의 원본은 압축하지 않는다 (아틀라스가 한 번만 한다)");
                Assert.IsFalse(importer.mipmapEnabled, path);

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sprite, "스프라이트로 들여오지 않았다: " + path);
                Assert.AreEqual(CatPoseSetBuilder.CanvasPixels, sprite.rect.width, path);
                Assert.AreEqual(CatPoseSetBuilder.CanvasPixels, sprite.rect.height, path);
                Assert.AreEqual(CatPoseSetBuilder.CanvasPixels * 0.5f, sprite.pivot.x, PivotTolerance, path);
                Assert.AreEqual(CatPoseSetBuilder.FeetMarginPixels, sprite.pivot.y, PivotTolerance, path + " 의 피벗은 발바닥 줄이다");
            }
        }

        [Test]
        public void PoseSets_EveryFur_UsesItsOwnSpritesAndTheHeroTable()
        {
            foreach (string furId in CatPoseSetBuilder.HeroFurIds())
            {
                CatPoseSet poses = LoadPoseSet(CatPoseSetBuilder.HeroPoseSetPath(furId));
                Assert.AreEqual(CatPoseSetBuilder.HeroFace(), poses.Face, furId);
                foreach (CatPose pose in CatPoseSetBuilder.Poses())
                {
                    Assert.AreEqual(CatPoseSetBuilder.HeroSpritePath(furId, pose), AssetDatabase.GetAssetPath(poses.GetSprite(pose)), furId + " " + pose);
                    Assert.AreEqual(CatPoseSetBuilder.HeroFacing(pose), poses.GetFacing(pose), furId + " " + pose);
                }
            }
        }

        [Test]
        public void PoseSets_EveryResident_UsesItsOwnSpritesAndTable()
        {
            foreach (string id in CatPoseSetBuilder.ResidentIds())
            {
                CatPoseSet poses = LoadPoseSet(CatPoseSetBuilder.ResidentPoseSetPath(id));
                Assert.AreEqual(CatPoseSetBuilder.ResidentFace(id), poses.Face, id);
                foreach (CatPose pose in CatPoseSetBuilder.Poses())
                {
                    Assert.AreEqual(CatPoseSetBuilder.ResidentSpritePath(id, pose), AssetDatabase.GetAssetPath(poses.GetSprite(pose)), id + " " + pose);
                    Assert.AreEqual(CatPoseSetBuilder.ResidentFacing(id, pose), poses.GetFacing(pose), id + " " + pose);
                }
            }
        }

        [Test]
        public void RunBackSpritePaths_EveryFurAndResident_HasTwoStepsAndStaysOutOfAllSpritePaths()
        {
            List<string> paths = CatPoseSetBuilder.RunBackSpritePaths();
            Assert.AreEqual((HeroFurCount + ResidentCount) * StepCount, new HashSet<string>(paths).Count);

            // 뒷모습을 쓰지 않는 게임의 아틀라스와 빌드는 그대로다
            foreach (string path in paths)
            {
                CollectionAssert.DoesNotContain(CatPoseSetBuilder.AllSpritePaths(), path);
            }
        }

        [Test]
        public void PoseSets_DoNotPullRunBackSprites()
        {
            List<string> backs = CatPoseSetBuilder.RunBackSpritePaths();
            foreach (string furId in CatPoseSetBuilder.HeroFurIds())
            {
                foreach (string dependency in AssetDatabase.GetDependencies(CatPoseSetBuilder.HeroPoseSetPath(furId)))
                {
                    CollectionAssert.DoesNotContain(backs, dependency, furId + " 의 자세 모음이 뒷모습을 끌고 들어간다");
                }
            }
        }

        [Test]
        public void RunBackSets_EveryCat_UsesItsOwnSpritesAndCrownTable()
        {
            foreach (string furId in CatPoseSetBuilder.HeroFurIds())
            {
                CheckRunBack(CatPoseSetBuilder.HeroRunBackSetPath(furId), step => CatPoseSetBuilder.HeroRunBackPath(furId, step), CatPoseSetBuilder.HeroRunBackCrown);
            }

            foreach (string id in CatPoseSetBuilder.ResidentIds())
            {
                CheckRunBack(CatPoseSetBuilder.ResidentRunBackSetPath(id), step => CatPoseSetBuilder.ResidentRunBackPath(id, step), step => CatPoseSetBuilder.ResidentRunBackCrown(id, step));
            }
        }

        [Test]
        public void RunBackCrown_IsOnTheHeadAndLeansWithTheStep()
        {
            Vector2 left = CatPoseSetBuilder.HeroRunBackCrown(CatRunBackStep.Left);
            Vector2 right = CatPoseSetBuilder.HeroRunBackCrown(CatRunBackStep.Right);
            Assert.AreEqual(0.06f, left.x, 1e-4f);
            Assert.AreEqual(-0.06f, right.x, 1e-4f);
            Assert.AreEqual(1.6f, left.y, 1e-4f);
            Assert.AreEqual(left.y, right.y, 1e-6f);
            Assert.Throws<System.InvalidOperationException>(() => CatPoseSetBuilder.ResidentRunBackCrown("Nobody", CatRunBackStep.Left));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CatPoseSetBuilder.HeroRunBackPath(DefaultFurId, CatRunBackStep.None));
        }

        [Test]
        public void ActionSpritePaths_EveryFurAndResident_HasFivePosesAndStaysOutOfOtherLists()
        {
            List<string> paths = CatPoseSetBuilder.ActionSpritePaths();
            Assert.AreEqual((HeroFurCount + ResidentCount) * ActionCount, new HashSet<string>(paths).Count);
            Assert.AreEqual(ActionCount, CatPoseSetBuilder.ActionPoses().Length);

            // 몸싸움 자세를 쓰지 않는 게임의 아틀라스와 빌드는 그대로다
            foreach (string path in paths)
            {
                CollectionAssert.DoesNotContain(CatPoseSetBuilder.AllSpritePaths(), path);
                CollectionAssert.DoesNotContain(CatPoseSetBuilder.RunBackSpritePaths(), path);
            }
        }

        [Test]
        public void PoseSetsAndRunBackSets_DoNotPullActionSprites()
        {
            List<string> actions = CatPoseSetBuilder.ActionSpritePaths();
            var sets = new List<string>();
            foreach (string furId in CatPoseSetBuilder.HeroFurIds())
            {
                sets.Add(CatPoseSetBuilder.HeroPoseSetPath(furId));
                sets.Add(CatPoseSetBuilder.HeroRunBackSetPath(furId));
            }

            foreach (string id in CatPoseSetBuilder.ResidentIds())
            {
                sets.Add(CatPoseSetBuilder.ResidentPoseSetPath(id));
                sets.Add(CatPoseSetBuilder.ResidentRunBackSetPath(id));
            }

            foreach (string set in sets)
            {
                foreach (string dependency in AssetDatabase.GetDependencies(set))
                {
                    CollectionAssert.DoesNotContain(actions, dependency, set + " 이 몸싸움 자세 그림을 끌고 들어간다");
                }
            }
        }

        [Test]
        public void ActionSets_EveryCat_UsesItsOwnSpritesCrownTableAndStandFacing()
        {
            foreach (string furId in CatPoseSetBuilder.HeroFurIds())
            {
                CheckActions(
                    CatPoseSetBuilder.HeroActionSetPath(furId), pose => CatPoseSetBuilder.HeroActionPath(furId, pose), CatPoseSetBuilder.HeroActionCrown,
                    CatPoseSetBuilder.HeroFacing(CatPose.Stand));
            }

            foreach (string id in CatPoseSetBuilder.ResidentIds())
            {
                CheckActions(
                    CatPoseSetBuilder.ResidentActionSetPath(id), pose => CatPoseSetBuilder.ResidentActionPath(id, pose),
                    pose => CatPoseSetBuilder.ResidentActionCrown(id, pose), CatPoseSetBuilder.ResidentFacing(id, CatPose.Stand));
            }
        }

        [Test]
        public void ActionCrown_IsInsideTheDrawingAboveTheFeet()
        {
            // 주인공의 옆 달리기: 그림의 (148, 88) px 은 피벗 (128, 252) 에서 오른쪽 0.2 u, 위 1.64 u 다
            Vector2 run = CatPoseSetBuilder.HeroActionCrown(CatActionPose.RunSideA);
            Assert.AreEqual(0.2f, run.x, 1e-4f);
            Assert.AreEqual(1.64f, run.y, 1e-4f);

            float half = CatPoseSetBuilder.CanvasPixels * 0.5f / CatPoseSetBuilder.PixelsPerUnit;
            var crowns = new List<Vector2>();
            foreach (CatActionPose pose in CatPoseSetBuilder.ActionPoses())
            {
                crowns.Add(CatPoseSetBuilder.HeroActionCrown(pose));
                foreach (string id in CatPoseSetBuilder.ResidentIds())
                {
                    crowns.Add(CatPoseSetBuilder.ResidentActionCrown(id, pose));
                }
            }

            foreach (Vector2 crown in crowns)
            {
                Assert.Less(Mathf.Abs(crown.x), half);
                Assert.Greater(crown.y, half * 0.5f, "정수리는 발보다 한참 위다");
                Assert.Less(crown.y, half * 2f);
            }

            Assert.Throws<System.InvalidOperationException>(() => CatPoseSetBuilder.ResidentActionCrown("Nobody", CatActionPose.Tearful));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CatPoseSetBuilder.HeroActionCrown(CatActionPose.None));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CatPoseSetBuilder.HeroActionPath(DefaultFurId, CatActionPose.None));
        }

        [Test]
        public void Facing_WalkFacesRightForEveryCat()
        {
            // 걷기 그림은 모두 오른쪽을 본다 (그림의 규격, art.md).
            Assert.AreEqual(CatFacing.Right, CatPoseSetBuilder.HeroFacing(CatPose.Walk));
            foreach (string id in CatPoseSetBuilder.ResidentIds())
            {
                Assert.AreEqual(CatFacing.Right, CatPoseSetBuilder.ResidentFacing(id, CatPose.Walk), id);
            }
        }

        [Test]
        public void Face_EveryCat_IsASquareInsideTheDrawing()
        {
            var faces = new List<Rect> { CatPoseSetBuilder.HeroFace() };
            foreach (string id in CatPoseSetBuilder.ResidentIds())
            {
                faces.Add(CatPoseSetBuilder.ResidentFace(id));
            }

            foreach (Rect face in faces)
            {
                Assert.AreEqual(face.width, face.height, 1e-6f, "머리의 칸은 정사각형이다");
                Assert.GreaterOrEqual(face.xMin, 0f);
                Assert.GreaterOrEqual(face.yMin, 0f);
                Assert.LessOrEqual(face.xMax, 1f);
                Assert.LessOrEqual(face.yMax, 1f);
            }
        }

        [Test]
        public void Tables_UnknownCat_Throw()
        {
            Assert.Throws<System.InvalidOperationException>(() => CatPoseSetBuilder.ResidentFacing("Nobody", CatPose.Stand));
            Assert.Throws<System.InvalidOperationException>(() => CatPoseSetBuilder.ResidentFace("Nobody"));
        }

        [Test]
        public void LowestVisibleRow_FindsFirstOpaqueRowFromBottom()
        {
            const int width = 2;
            var pixels = new Color32[width * 3];
            pixels[width * 2 + 1] = new Color32(0, 0, 0, 255);

            Assert.AreEqual(2, CatPoseSetBuilder.LowestVisibleRow(pixels, width));
            Assert.AreEqual(-1, CatPoseSetBuilder.LowestVisibleRow(new Color32[width], width));
        }

        private static void CheckRunBack(string setPath, System.Func<CatRunBackStep, string> spritePath, System.Func<CatRunBackStep, Vector2> crown)
        {
            var back = AssetDatabase.LoadAssetAtPath<CatRunBackSet>(setPath);
            Assert.IsNotNull(back, "뒷모습 모음이 없다: " + setPath + ". CatGames/Cats/Rebuild Pose Sets 를 돌린다");
            Assert.IsTrue(back.IsComplete, setPath);
            foreach (CatRunBackStep step in new[] { CatRunBackStep.Left, CatRunBackStep.Right })
            {
                Assert.AreEqual(spritePath(step), AssetDatabase.GetAssetPath(back.GetSprite(step)), setPath + " " + step);
                Assert.AreEqual(crown(step), back.GetCrown(step), setPath + " " + step);
            }
        }

        private static void CheckActions(
            string setPath, System.Func<CatActionPose, string> spritePath, System.Func<CatActionPose, Vector2> crown, CatFacing standFacing)
        {
            var actions = AssetDatabase.LoadAssetAtPath<CatActionSet>(setPath);
            Assert.IsNotNull(actions, "몸싸움 자세 모음이 없다: " + setPath + ". CatGames/Cats/Rebuild Pose Sets 를 돌린다");
            Assert.IsTrue(actions.IsComplete, setPath);
            foreach (CatActionPose pose in CatPoseSetBuilder.ActionPoses())
            {
                Assert.AreEqual(spritePath(pose), AssetDatabase.GetAssetPath(actions.GetSprite(pose)), setPath + " " + pose);
                Assert.AreEqual(crown(pose), actions.GetCrown(pose), setPath + " " + pose);
            }

            Assert.AreEqual(CatFacing.Right, actions.GetFacing(CatActionPose.ShoveSide), setPath);
            Assert.AreEqual(standFacing, actions.GetFacing(CatActionPose.Tearful), setPath + " 의 시무룩은 선 자세와 같은 쪽을 본다");
        }

        private static CatPoseSet LoadPoseSet(string path)
        {
            var poses = AssetDatabase.LoadAssetAtPath<CatPoseSet>(path);
            Assert.IsNotNull(poses, "자세 모음이 없다: " + path + ". CatGames/Cats/Rebuild Pose Sets 를 돌린다");
            Assert.IsTrue(poses.IsComplete, path + " 에 빈 자세가 있다");
            return poses;
        }
    }
}
