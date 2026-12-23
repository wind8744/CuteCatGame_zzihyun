using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>홀의 글과 에셋, 검증 도장 (허브 §16.2, §17). 글이나 수치를 고쳤으면 `Tools/HoleRunner/run.sh stamp` 로 다시 풀고 GolfWorldBuilder 를 돌린다.</summary>
    public sealed class HoleAssetTests
    {
        private static string Tuning => File.ReadAllText(GolfPaths.ShotTuningText);

        [Test]
        public void Holes_AreAllSolvedAsTheyAreNow()
        {
            List<string> stale = HoleSource.FindStale(HoleSource.ReadAll(), Stamps(), Tuning);

            CollectionAssert.IsEmpty(stale, "글이나 수치가 바뀌었는데 다시 풀지 않은 홀. Tools/HoleRunner/run.sh stamp 를 돌린다");
        }

        [Test]
        public void Holes_AreAllInsideTheCriteria()
        {
            CollectionAssert.IsEmpty(HoleSource.FindFaults(HoleSource.ReadAll(), Stamps()), "허브 §17.2 를 못 넘은 홀. 까닭이 있으면 HoleExceptions 에 적는다");
        }

        [Test]
        public void Exceptions_AreStillNeeded()
        {
            StampBook daily = StampBook.Parse(File.ReadAllText(GolfPaths.DailyStamps));
            foreach (HoleException exception in HoleExceptions.All)
            {
                HoleSource hole = HoleSource.ReadAll().Find(source => source.FileName == exception.Name);
                HoleScore score = hole != null ? Stamps().ScoreOf(hole.FileName) : daily.ScoreOf(exception.Name);
                Assert.IsNotNull(score, "없는 홀의 예외다: " + exception.Name);
                if (hole == null) continue;
                Assert.IsTrue(HoleVerdict.Judge(hole.Number, score).Exists(fault => fault.Rule == exception.Rule), "이제 기준 안이다. 예외 표에서 지운다: " + exception.Name + " " + exception.Rule);
            }
        }

        [Test]
        public void MovingOneWall_BreaksTheStamp()
        {
            HoleSource hole = HoleSource.ReadAll()[2];
            string moved = hole.Text.Replace("wall high ", "wall high 0 0 0.1 0.1\nwall high ");
            var changed = HoleSource.Parse(hole.FileName, moved);

            CollectionAssert.AreEqual(new[] { hole.FileName }, HoleSource.FindStale(new[] { changed }, Stamps(), Tuning));
        }

        [Test]
        public void Stamps_BelongToHolesThatExist()
        {
            CollectionAssert.AreEquivalent(HoleSource.ReadAll().Select(hole => hole.FileName), Stamps().Names);
        }

        [Test]
        public void Assets_HaveTheTextsAndStampsOfTheFiles()
        {
            string tuning = Tuning;
            foreach (HoleSource hole in HoleSource.ReadAll())
            {
                var asset = AssetDatabase.LoadAssetAtPath<HoleAsset>(hole.AssetPath);
                Assert.IsNotNull(asset, "에셋이 없다. 빌더를 돌린다: " + hole.AssetPath);
                Assert.AreEqual(hole.Number, asset.Number);
                Assert.AreEqual(hole.Text, asset.Text, "빌더를 다시 돌린다: " + hole.FileName);
                Assert.AreEqual(HoleStamp.Of(hole.Text, tuning), asset.Stamp, "빌더를 다시 돌린다: " + hole.FileName);
                Assert.Greater(asset.ToHole().Par, 0);
            }
        }

        [Test]
        public void NeighbouringHoles_AskForDifferentDecisions()
        {
            Assert.IsNull(HoleSource.FindRepeatedDecision(HoleSource.ReadAll()));
        }

        [Test]
        public void RepeatedDecision_IsReported()
        {
            HoleSource first = HoleSource.Parse("01_A", WithDecision("꺾을 곳"));
            HoleSource second = HoleSource.Parse("02_B", WithDecision("꺾을 곳"));
            HoleSource third = HoleSource.Parse("03_C", WithDecision("세울 곳"));

            StringAssert.Contains("02_B", HoleSource.FindRepeatedDecision(new[] { first, second, third }));
            Assert.IsNull(HoleSource.FindRepeatedDecision(new[] { first, third, second }));
            Assert.Throws<InvalidDataException>(() => HoleSource.Parse("04_D", WithDecision("아무거나")));
        }

        [Test]
        public void EveryHole_IsItsOwnBundleAtItsAddress()
        {
            AddressableAssetGroup group = AddressableAssetSettingsDefaultObject.Settings.FindGroup(HoleBuilder.GroupName);
            Assert.IsNotNull(group, "묶음이 없다. 빌더를 돌린다");
            Assert.AreEqual(BundledAssetGroupSchema.BundlePackingMode.PackSeparately, group.GetSchema<BundledAssetGroupSchema>().BundleMode);
            CollectionAssert.AreEquivalent(HoleSource.ReadAll().Select(hole => HoleShelf.AddressOf(hole.Number)), group.entries.Select(entry => entry.address));
        }

        // 씬이 홀을 직접 물면 앱에 두 번 실린다
        [Test]
        public void Scenes_DoNotReferenceHolesDirectly()
        {
            foreach (string scene in ProjectSetup.GameScenes())
            {
                Assert.IsFalse(AssetDatabase.GetDependencies(scene, true).Any(path => path.StartsWith(GolfPaths.HoleAssetsFolder)), scene);
            }
        }

        [Test]
        public void HoleNumbers_StepOverTheEnds()
        {
            Assert.AreEqual(HoleNumbers.First, HoleNumbers.Step(HoleNumbers.Last, 1));
            Assert.AreEqual(HoleNumbers.Last, HoleNumbers.Step(HoleNumbers.First, -1));
            Assert.AreEqual(8, HoleNumbers.Step(7, 1));
        }

        private static StampBook Stamps()
        {
            return StampBook.Parse(File.ReadAllText(GolfPaths.HoleStamps));
        }

        private static string WithDecision(string decision)
        {
            string[] lines = HoleSource.ReadAll()[0].Text.Split('\n');
            lines[1] = "# 정하는 것: " + decision;
            return string.Join("\n", lines);
        }
    }
}
