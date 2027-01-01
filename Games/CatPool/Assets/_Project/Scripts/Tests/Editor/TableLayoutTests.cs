using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>두 놀이가 함께 쓰는 배치와 손의 셈. 포켓볼의 화면은 PlayMode 의 시험이 보고, 여기서는 띠의 먼 쪽을 비운 배치를 본다 (M2 §5.3).</summary>
    public sealed class TableLayoutTests
    {
        private const float FarRoom = 64f;

        private static TablePlan Plan => TablePlan.Of(AssetDatabase.LoadAssetAtPath<PoolTableAsset>(PoolPaths.TableAsset("TwoNaps")).ToTable());

        private static TableLayout LayoutOf(float width, float height, bool isLeftHanded, float farRoom)
        {
            const float Scale = 2f;
            var layout = new TableLayout { IsLeftHanded = isLeftHanded };
            layout.Arrange(new Vector2(width, height) * Scale, new Rect(0f, 0f, width * Scale, height * Scale), Scale, Plan, farRoom);
            return layout;
        }

        [TestCase(320f, 568f, 164f)]
        [TestCase(375f, 667f, 219f)]
        [TestCase(390f, 844f, 234f)]
        [TestCase(430f, 932f, 244f)]
        public void Band_WithRoomAtTheFarEnd_GetsShorterOnlyThere(float width, float height, float pull)
        {
            const float Tolerance = 0.01f;
            foreach (bool isLeftHanded in new[] { false, true })
            {
                TableLayout whole = LayoutOf(width, height, isLeftHanded, 0f);
                TableLayout cut = LayoutOf(width, height, isLeftHanded, FarRoom);
                Assert.AreEqual(pull, cut.FullPull, Tolerance);
                Assert.AreEqual(whole.FullPull - FarRoom, cut.FullPull, Tolerance);
                Assert.AreEqual(0f, (whole.KnobAt(0f) - cut.KnobAt(0f)).magnitude, Tolerance, "손잡이가 쉬는 데는 그대로다");
                Assert.AreEqual(FarRoom * cut.PixelsPerPoint * cut.PullSign, whole.KnobAt(1f).x - cut.KnobAt(1f).x, Tolerance);
                Assert.AreEqual(whole.PixelsPerUnit, cut.PixelsPerUnit, "당구대는 그대로다");
            }
        }

        [Test]
        public void Pull_ToTheEndOfAShortBand_IsTheHardestShot([Values] bool isLeftHanded)
        {
            TableLayout layout = LayoutOf(320f, 568f, isLeftHanded, FarRoom);
            var pull = new BandPull(AssetDatabase.LoadAssetAtPath<PoolFeelAsset>(PoolPaths.PoolFeel), layout);
            pull.Begin(layout.KnobAt(0f), 0.0);
            pull.Pull(layout.KnobAt(0.5f), 1.0);
            Assert.AreEqual(0.5, pull.Power, 1e-4);
            pull.Pull(layout.KnobAt(1f), 2.0);
            Assert.IsTrue(pull.TryLetGo(3.0, out double power));
            Assert.AreEqual(1.0, power, 1e-4);
            Assert.AreEqual(0.0, pull.Power, "놓으면 띠가 풀린다");
        }

        [Test]
        public void Plan_OfAPoolTable_HasItsHolesAndSleepers()
        {
            PoolTable table = AssetDatabase.LoadAssetAtPath<PoolTableAsset>(PoolPaths.TableAsset("TwoNaps")).ToTable();
            TablePlan plan = TablePlan.Of(table);
            Assert.AreEqual(table.Width, plan.Width);
            Assert.AreEqual(table.Length, plan.Length);
            Assert.AreEqual(table.PocketCount, plan.SeatCount);
            Assert.AreEqual(2, plan.SleeperCount);
            for (int i = 0; i < plan.SeatCount; i++)
            {
                Assert.AreEqual(new Vector2((float)table.PocketAt(i).X, (float)table.PocketAt(i).Y), plan.SeatAt(i));
                Assert.AreEqual((float)table.PocketAt(i).Radius, plan.SeatRadiusOf(i));
            }

            for (int i = 0; i < plan.SleeperCount; i++)
            {
                Assert.AreEqual(new Vector2((float)table.SleeperAt(i).X, (float)table.SleeperAt(i).Y), plan.SleeperAt(i));
                Assert.AreEqual((float)table.SleeperAt(i).Radius, plan.SleeperRadiusOf(i));
            }
        }
    }
}
