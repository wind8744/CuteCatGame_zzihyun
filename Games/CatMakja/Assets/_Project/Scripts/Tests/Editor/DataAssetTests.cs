using System.IO;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>수치 SO: 시작값 글과 같은 값인지, 이름 규칙, 코스가 끝까지 이어지는지 (허브 §14.3).</summary>
    public sealed class DataAssetTests
    {
        private const string AssetPrefix = "SO_";

        [Test]
        public void DataAssets_BuiltFromStartValues_HoldTheSameNumbers()
        {
            string fromAssets = SimConfigText.Format(MakjaDataBuilder.LoadFromAssets());
            string fromText = SimConfigText.Format(MakjaDataBuilder.ReadStartValues());

            // 헤드리스 보고가 잰 값과 게임이 쓰는 값이 같아야 한다. 다르면 SO 를 직접 고쳤거나 빌더를 안 돌린 것이다.
            Assert.AreEqual(fromText, fromAssets, "SO 와 MakjaStartValues.ini 가 다르다. 글을 고치고 CatGames > Makja > Build Data 를 돌린다");
        }

        [Test]
        public void DataFolder_EveryAsset_FollowsSoNaming()
        {
            string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { MakjaPaths.DataFolder });
            Assert.IsNotEmpty(guids, "Data 폴더가 비었다. 빌더를 돌린다");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path)) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                Assert.That(name, Does.StartWith(AssetPrefix), path);
                Assert.That(name, Does.Not.Contain(" "), path);
            }
        }

        [Test]
        public void Courses_EveryMap_HasTwoWithTheSameChokeHeights()
        {
            SimConfig config = MakjaDataBuilder.LoadFromAssets();
            CollectionAssert.AreEqual(MakjaPaths.Courses, System.Array.ConvertAll(config.Courses, course => course.Name));
            foreach (MapKind map in System.Enum.GetValues(typeof(MapKind)))
            {
                Assert.AreEqual(2, System.Array.FindAll(config.Courses, course => course.Map == map).Length, map.ToString());
            }

            // 진행 막대의 눈금은 하나뿐이다
            float[] heights = System.Array.ConvertAll(config.Courses[0].Chokes, choke => choke.Y);
            foreach (CourseData course in config.Courses)
            {
                CollectionAssert.AreEqual(heights, System.Array.ConvertAll(course.Chokes, choke => choke.Y), course.Name);
            }
        }

        [TestCaseSource(typeof(MakjaPaths), nameof(MakjaPaths.Courses))]
        public void Course_EveryChoke_HasAGapACatFitsThrough(string name)
        {
            SimConfig config = MakjaDataBuilder.LoadFromAssets();
            CourseData course = config.FindCourse(name);
            float half = course.Width * 0.5f;
            float diameter = config.Tuning.CatRadius * 2f;
            float previous = config.Tuning.BlockerStartY;

            Assert.IsNotEmpty(course.Chokes);
            foreach (ChokeData choke in course.Chokes)
            {
                Assert.Greater(choke.Y, previous, "길목은 출발선에서 결승선 쪽으로 차례로 놓인다");
                Assert.Less(choke.Y + course.ChokeThickness, course.Length, "길목은 결승선 앞에 있다");
                previous = choke.Y;

                Assert.IsNotEmpty(choke.Gaps, "틈이 없는 길목은 지날 수 없다");
                foreach (GapData gap in choke.Gaps)
                {
                    Assert.Greater(gap.Width, diameter, "틈은 고양이보다 넓다");
                    Assert.GreaterOrEqual(gap.Left, -half);
                    Assert.LessOrEqual(gap.Right, half);
                }

                foreach (GapData box in choke.Boxes)
                {
                    Assert.Greater(box.Width, diameter, "무너진 상자 더미 자리도 고양이가 지난다");
                    Assert.GreaterOrEqual(box.Left, -half);
                    Assert.LessOrEqual(box.Right, half);
                    foreach (GapData gap in choke.Gaps)
                    {
                        Assert.IsTrue(box.Right <= gap.Left || box.Left >= gap.Right, "상자 더미는 틈과 겹치지 않는다");
                    }
                }
            }
        }

        [Test]
        public void SimTuning_Values_AreInSaneRanges()
        {
            SimTuning t = MakjaDataBuilder.LoadFromAssets().Tuning;

            Assert.Greater(t.CatRadius, 0f);
            Assert.Greater(t.WalkSpeed, 0f);
            Assert.Greater(t.ShoveCooldown, t.ShoveLungeTime + t.ShoveRecover, "쿨다운은 한 번의 밀치기보다 길다");
            Assert.Less(t.ChargeMinHold, t.ChargeMaxHold);
            Assert.LessOrEqual(t.ChargePowerMin, t.ChargePowerMax);
            Assert.That(t.WallBounce, Is.InRange(0f, 1f));
            Assert.Greater(t.GritMax, 0);
            Assert.Less(t.GritAfterArmor, t.GritMax, "털이 가라앉은 뒤에는 한 번 더 막혀야 다시 선다");
            Assert.Greater(t.TimeLimit, 0f);
            Assert.Greater(t.WatchdogSeconds, t.StuckSeconds, "근성이 먼저 돕고 손은 그 뒤다");
        }
    }
}
