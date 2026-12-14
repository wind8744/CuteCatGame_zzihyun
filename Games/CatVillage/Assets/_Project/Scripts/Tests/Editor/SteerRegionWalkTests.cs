using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 벽 뚫기 0 (M10d 끝났다는 기준 2): 실제 지역 프리팹(넓힌 것 포함)마다 조종 걸음 10,000 번을 무작위로 걸어도 몸이 막힌 칸에 걸치지 않는다.
    /// 걸음은 게임과 같은 길이다: 무작위 아날로그 입력 → SteerRules.ToEightWay → GridBody.Move, 수치는 SO_ControlSettings_Main.
    /// 한 방향을 잠깐씩 밀고(사람처럼), 걸음 길이는 1.5 배 속도의 느린 프레임까지 덮고, 이따금 걸을 수 있는 무작위 칸으로 옮겨 지역 전체를 다닌다.
    /// </summary>
    public sealed class SteerRegionWalkTests
    {
        private const string WorldAssetPath = "Assets/_Project/Data/SO_World_Main.asset";
        private const string ControlSettingsPath = "Assets/_Project/Data/SO_ControlSettings_Main.asset";
        private const int StepCount = 10000;
        private const int Seed = 20261214;

        // 한 방향을 미는 걸음 수의 범위.
        private const int MinHoldSteps = 3;
        private const int MaxHoldSteps = 60;

        // 이만큼 걸을 때마다 걸을 수 있는 무작위 칸에서 다시 시작한다 (지역의 구석구석 문과 좁은 길을 지나게).
        private const int RestartEvery = 400;

        // 걸음 길이의 상한 (칸): 4 칸/초 × 요리 1.5 배 × 20 fps 프레임.
        private const float MaxStepLength = 0.3f;

        // 걸어서 들른 칸이 이보다 적으면 걷기가 막혀 시험이 헛돈 것이다.
        private const int MinVisitedCells = 30;

        [Test]
        public void EveryRegionGrid_RandomSteeringTenThousandSteps_NeverOverlapsBlockedCell()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            var controls = AssetDatabase.LoadAssetAtPath<ControlSettings>(ControlSettingsPath);
            Assert.IsNotNull(world, "에셋이 없다: " + WorldAssetPath);
            Assert.IsNotNull(controls, "에셋이 없다: " + ControlSettingsPath);

            int checkedGrids = 0;
            for (int i = 0; i < world.RegionCount; i++)
            {
                RegionDefinition definition = world.GetRegion(i);
                WalkRandomly(definition.Prefab, definition.Id, controls);
                checkedGrids++;
                if (definition.ExpandedPrefab != null)
                {
                    WalkRandomly(definition.ExpandedPrefab, definition.Id + " (넓힌 것)", controls);
                    checkedGrids++;
                }
            }

            Assert.Greater(checkedGrids, world.RegionCount - 1, "지역 격자를 하나도 걷지 않았다");
        }

        private static void WalkRandomly(Region prefab, string label, ControlSettings controls)
        {
            Assert.IsNotNull(prefab, label + " 의 프리팹이 비어 있다");
            Region region = Object.Instantiate(prefab);
            try
            {
                WalkGrid grid = region.WalkGrid;
                List<Vector2Int> walkable = WalkableCells(grid);
                Assert.Greater(walkable.Count, 0, label + " 에 걸을 수 있는 칸이 없다");

                float radius = controls.BodyRadius;
                var random = new System.Random(Seed);
                var visited = new HashSet<Vector2Int>();
                Vector2 position = RandomPlace(random, walkable, radius);
                Vector2 input = Vector2.zero;
                int holdLeft = 0;
                for (int step = 0; step < StepCount; step++)
                {
                    if (step % RestartEvery == 0)
                    {
                        position = RandomPlace(random, walkable, radius);
                    }

                    if (holdLeft <= 0)
                    {
                        float angle = (float)(random.NextDouble() * Mathf.PI * 2.0);
                        input = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        holdLeft = random.Next(MinHoldSteps, MaxHoldSteps + 1);
                    }

                    holdLeft--;
                    float length = (float)(random.NextDouble() * MaxStepLength);
                    Vector2 direction = SteerRules.ToEightWay(input);
                    position = GridBody.Move(
                        grid, position, direction * length, radius, controls.CornerSlip, controls.LineAlign);

                    if (!GridBody.Fits(grid, position, radius))
                    {
                        Assert.Fail(label + " 의 걸음 " + step + " 에서 몸이 막힌 칸에 걸쳤다: " + position);
                    }

                    visited.Add(new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y)));
                }

                Assert.GreaterOrEqual(
                    visited.Count, Mathf.Min(MinVisitedCells, walkable.Count), label + " 에서 들른 칸이 너무 적다 (걷기가 막혔다)");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        private static List<Vector2Int> WalkableCells(WalkGrid grid)
        {
            var cells = new List<Vector2Int>();
            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    var cell = new Vector2Int(grid.Origin.x + x, grid.Origin.y + y);
                    if (grid.IsWalkable(cell))
                    {
                        cells.Add(cell);
                    }
                }
            }

            return cells;
        }

        // 걸을 수 있는 무작위 칸 안에서 몸이 칸 밖으로 나가지 않는 무작위 자리.
        private static Vector2 RandomPlace(System.Random random, List<Vector2Int> walkable, float radius)
        {
            Vector2Int cell = walkable[random.Next(walkable.Count)];
            float span = 1f - radius * 2f;
            return new Vector2(
                cell.x + radius + (float)random.NextDouble() * span,
                cell.y + radius + (float)random.NextDouble() * span);
        }
    }
}
