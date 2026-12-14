using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>자유 이동의 격자 충돌 (M10d S0). 벽 앞에서 서기, 벽 따라 미끄러지기, 한 칸 폭 길, 모서리 넘기기, 줄 맞춤, 무작위 걷기의 벽 뚫기 0, 할당 0.</summary>
    public sealed class GridBodyTests
    {
        private const float Radius = 0.3f;
        private const float Slip = 0.35f;
        private const float NoSlip = 0f;
        private const float NoAlign = 0f;
        private const float Align = 0.5f;
        private const float Tolerance = 0.001f;

        // 그림 (위가 +y): '.' 은 걸을 수 있는 칸, '#' 는 막힌 칸. 첫 줄이 가장 위다.
        private static WalkGrid Parse(params string[] rows)
        {
            int height = rows.Length;
            int width = rows[0].Length;
            var grid = new WalkGrid(Vector2Int.zero, width, height);
            for (int row = 0; row < height; row++)
            {
                int y = height - 1 - row;
                for (int x = 0; x < width; x++)
                {
                    grid.SetWalkable(new Vector2Int(x, y), rows[row][x] == '.');
                }
            }

            return grid;
        }

        [Test]
        public void Move_IntoWall_StopsBodyRadiusBeforeIt()
        {
            WalkGrid grid = Parse(
                "...#");

            Vector2 end = GridBody.Move(grid, new Vector2(0.5f, 0.5f), new Vector2(5f, 0f), Radius, NoSlip, NoAlign);

            Assert.AreEqual(3f - Radius, end.x, Tolerance, "벽(x=3) 앞에서 몸 반지름만큼 떨어져 선다");
            Assert.AreEqual(0.5f, end.y, Tolerance);
        }

        [Test]
        public void Move_DiagonalAlongWall_SlidesOnFreeAxis()
        {
            WalkGrid grid = Parse(
                "####",
                "....",
                "....");

            Vector2 end = GridBody.Move(grid, new Vector2(0.5f, 1.5f), new Vector2(2f, 2f), Radius, NoSlip, NoAlign);

            Assert.AreEqual(2.5f, end.x, Tolerance, "막히지 않은 가로는 그대로 간다");
            Assert.AreEqual(2f - Radius, end.y, Tolerance, "막힌 세로는 벽 앞에서 선다");
        }

        [Test]
        public void Move_OneCellCorridor_PassesWhenCentered()
        {
            WalkGrid grid = Parse(
                "#####",
                ".....",
                "#####");

            Vector2 end = GridBody.Move(grid, new Vector2(0.5f, 1.5f), new Vector2(4f, 0f), Radius, NoSlip, NoAlign);

            Assert.AreEqual(4.5f, end.x, Tolerance, "한 칸 폭 길을 끝까지 지난다");
        }

        [Test]
        public void Move_ClippingCornerWithinSlip_IsPushedIntoDoorway()
        {
            // 문(1, 1)으로 위로 가는데 몸이 오른쪽으로 0.3 칸 치우쳐 (몸이 문틀에 0.1 칸 걸침) 문틀 모서리에 걸린다.
            WalkGrid grid = Parse(
                "#.##",
                "#.##",
                "....");
            var start = new Vector2(1.8f, 0.5f);

            Vector2 blocked = GridBody.Move(grid, start, new Vector2(0f, 2f), Radius, NoSlip, NoAlign);
            Vector2 slipped = start;
            for (int i = 0; i < 60; i++)
            {
                slipped = GridBody.Move(grid, slipped, new Vector2(0f, 0.05f), Radius, Slip, NoAlign);
            }

            Assert.Less(blocked.y, 1f, "모서리 넘기기가 없으면 문틀에 걸린다");
            Assert.Greater(slipped.y, 2.5f, "모서리 넘기기가 있으면 문을 지난다");
            Assert.IsTrue(GridBody.Fits(grid, slipped, Radius), "벽에 걸치지 않는다");
        }

        [Test]
        public void Move_ClippingCornerBeyondSlip_StaysBlocked()
        {
            WalkGrid grid = Parse(
                "#.##",
                "....");
            var start = new Vector2(2.6f, 0.5f);

            Vector2 end = start;
            for (int i = 0; i < 40; i++)
            {
                end = GridBody.Move(grid, end, new Vector2(0f, 0.05f), Radius, Slip, NoAlign);
            }

            Assert.Less(end.y, 1f, "몸 가운데가 막힌 칸 앞이면 밀지 않는다");
        }

        [Test]
        public void Move_StraightWithAlign_PullsTowardRowCenter()
        {
            WalkGrid grid = Parse(
                "..........",
                "..........");
            var start = new Vector2(0.5f, 0.8f);

            Vector2 end = start;
            for (int i = 0; i < 20; i++)
            {
                end = GridBody.Move(grid, end, new Vector2(0.1f, 0f), Radius, Slip, Align);
            }

            Assert.AreEqual(0.5f, end.y, Tolerance, "두 칸을 걷는 동안 칸 가운데 줄로 온다");
        }

        [Test]
        public void Move_StartingInsideBlockedCell_CanLeave()
        {
            // 몸 위에 가구가 놓였다 (1, 0). 앞쪽 변만 보므로 빠져나간다.
            WalkGrid grid = Parse(
                ".#..");

            Vector2 end = GridBody.Move(grid, new Vector2(1.5f, 0.5f), new Vector2(2f, 0f), Radius, NoSlip, NoAlign);

            Assert.AreEqual(3.5f, end.x, Tolerance);
        }

        [Test]
        public void Move_RandomWalkTenThousandSteps_NeverOverlapsBlockedCell()
        {
            WalkGrid grid = Parse(
                "##########",
                "#....#...#",
                "#.##.#.#.#",
                "#....#.#.#",
                "###.##.#.#",
                "#........#",
                "##########");
            var random = new System.Random(7);
            var position = new Vector2(1.5f, 5.5f);
            for (int i = 0; i < 10000; i++)
            {
                double angle = random.Next(8) * Mathf.PI / 4.0;
                float length = (float)(random.NextDouble() * 0.2);
                var step = new Vector2((float)System.Math.Cos(angle) * length, (float)System.Math.Sin(angle) * length);
                if (Mathf.Abs(step.x) < 0.0001f)
                {
                    step.x = 0f;
                }

                if (Mathf.Abs(step.y) < 0.0001f)
                {
                    step.y = 0f;
                }

                position = GridBody.Move(grid, position, step, Radius, Slip, Align);
                Assert.IsTrue(GridBody.Fits(grid, position, Radius), "걸음 " + i + " 에서 벽에 걸쳤다: " + position);
            }
        }

        [Test]
        public void PushOut_BodyOverlapsNewlyBlockedSideCell_MovesIntoOwnCell()
        {
            // 몸 (1.8, 0.5) 가 오른쪽 칸 (2, 0) 에 0.1 걸쳐 있는데 그 칸이 막혔다 (가구를 놓았다).
            WalkGrid grid = Parse(
                "..#.");

            Vector2 end = GridBody.PushOut(grid, new Vector2(1.8f, 0.5f), Radius);

            Assert.AreEqual(2f - Radius, end.x, Tolerance, "막힌 칸의 변에서 몸 반지름만큼 떨어진다");
            Assert.AreEqual(0.5f, end.y, Tolerance, "다른 축은 그대로다");
            Assert.IsTrue(GridBody.Fits(grid, end, Radius));
        }

        [Test]
        public void PushOut_BodyOverlapsBlockedDiagonalCell_MovesAlongShallowerAxis()
        {
            // 몸 (1.75, 1.9) 가 오른쪽 위 대각선 칸 (2, 2) 에 가로 0.05, 세로 0.2 걸쳤다. 덜 걸친 가로로 민다.
            WalkGrid grid = Parse(
                "..#",
                "...",
                "...");

            Vector2 end = GridBody.PushOut(grid, new Vector2(1.75f, 1.9f), Radius);

            Assert.AreEqual(2f - Radius, end.x, Tolerance);
            Assert.AreEqual(1.9f, end.y, Tolerance);
            Assert.IsTrue(GridBody.Fits(grid, end, Radius));
        }

        [Test]
        public void PushOut_BodyClearOfBlockedCells_StaysPut()
        {
            WalkGrid grid = Parse(
                "#..#");
            var start = new Vector2(1.6f, 0.5f);

            Assert.AreEqual(start, GridBody.PushOut(grid, start, Radius));
        }

        [Test]
        public void PushOut_CenterCellBlocked_StaysPut()
        {
            WalkGrid grid = Parse(
                ".#.");
            var start = new Vector2(1.5f, 0.5f);

            Assert.AreEqual(start, GridBody.PushOut(grid, start, Radius), "몸 가운데의 칸이 막혔으면 밀 곳을 모른다 (걸어 나갈 수 있다)");
        }

        [Test]
        public void Move_AfterWarmUp_DoesNotAllocate()
        {
            WalkGrid grid = Parse(
                "....",
                "....");
            var position = new Vector2(0.5f, 0.5f);
            TestDelegate measured = () => position = GridBody.Move(grid, position, new Vector2(0.05f, 0.03f), Radius, Slip, Align);
            measured();

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }
    }
}
