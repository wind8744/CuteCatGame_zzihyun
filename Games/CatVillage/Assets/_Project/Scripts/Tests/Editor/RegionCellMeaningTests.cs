using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 그림을 바꾸는 동안 칸의 뜻이 그대로인지 본다 (M10g §2 의 2). 지역 프리팹마다 걷는 칸, 머물면 안 되는 칸(문과 시설의 앞), 스폰, 포털, 시설의 칸을
    /// 그림을 바꾸기 전의 값으로 여기에 적어 두었다. 지도(PlaceholderRegions)에서 셈하지 않는다: 지도와 프리팹이 함께 바뀌어도 잡혀야 한다.
    /// 지도를 일부러 고친 때에만 여기를 고친다. 저장에 칸이 남는 것(가구, 밭, 고양이의 자리)을 함께 본다.
    /// </summary>
    public sealed class RegionCellMeaningTests
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/Environment/";
        private const string DecorSettingsPath = "Assets/_Project/Data/SO_DecorSettings_Main.asset";
        private const char Walkable = '.';
        private const char Blocked = '#';
        private const char WalkableNoStay = '!';
        private const char BlockedNoStay = '%';

        // 칸의 그림: '.' 걷는다, '#' 막혔다, '!' 걷지만 머물지 않는다, '%' 막혔고 머물지 않는 칸에 든다 (문의 이웃). 맨 윗줄이 가장 큰 y 다.
        // 대상의 줄: 종류, 이름, 칸.
        private static readonly TestCaseData[] s_regions =
        {
            new TestCaseData(
                "P_Region_Village",
                new[]
                {
                    "########################################",
                    "#.........#####.........#####..........#",
                    "#.........####...........##............#",
                    "#....####...#..............#...####....#",
                    "#....####.#......######.....#..####....#",
                    "#...#.!!.........######..........!..#..#",
                    "#................######.............#..#",
                    "#...........#.....####.....#...........#",
                    "#....#..........#......................#",
                    "#....!.........#..#..#..#...........#..#",
                    "#..#..................................!%",
                    "#.....................................!!",
                    "#...............................#.....!%",
                    "#.#............#........#..............#",
                    "#........#...............#.##......##..#",
                    "####...........######......###...#.....#",
                    "####.........#.#....#.#...#####...#....#",
                    "####...........#....#.....#####......#.#",
                    "####......................####.....#...#",
                    "#..##.....#..........#.................#",
                    "#......................................#",
                    "########################################",
                },
                new[]
                {
                    "FestivalBooth (33, 17)",
                    "FurnitureStall (7, 17)",
                    "Portal Farm/FromVillage (39, 10)",
                    "QuestBoard (6, 17)",
                    "SeedShop (5, 13)",
                    "Spawn FromFarm (38, 10)",
                    "Spawn Start (7, 12)",
                }).SetName("Region_CellMeanings_Village_StayAsBeforeTheArtChange"),
            new TestCaseData(
                "P_Region_Farm",
                new[]
                {
                    "##############################",
                    "#............####.....###....#",
                    "#.###......#.###.......####..#",
                    "#.#.........#.....####.#..#..#",
                    "#.................####.......#",
                    "#.................####..#..#.#",
                    "#..#.........................#",
                    "%!..........................!%",
                    "!!..........................!%",
                    "%!..........................!%",
                    "#.......#.......#........#...#",
                    "#............................#",
                    "#....######..###...#.%%%#..###",
                    "#........#.....#.....%!%!.####",
                    "#####............#...!!!...###",
                    "#####........................#",
                    "##############################",
                },
                new[]
                {
                    "Portal Home/FromFarm (22, 3)",
                    "Portal Ranch/FromFarm (29, 8)",
                    "Portal Village/FromFarm (0, 8)",
                    "ShippingBin (24, 4)",
                    "Spawn FromHome (22, 2)",
                    "Spawn FromRanch (28, 8)",
                    "Spawn FromVillage (1, 8)",
                }).SetName("Region_CellMeanings_Farm_StayAsBeforeTheArtChange"),
            new TestCaseData(
                "P_Region_Home",
                new[]
                {
                    "#########",
                    "##!!!.!.#",
                    "#!......#",
                    "#.......#",
                    "#.......#",
                    "#..!!!..#",
                    "###%!%###",
                },
                HomeTargets()).SetName("Region_CellMeanings_Home_StayAsBeforeTheArtChange"),
            new TestCaseData(
                "P_Region_HomeLarge",
                new[]
                {
                    "#############",
                    "##!!!.!.....#",
                    "#!..........#",
                    "#...........#",
                    "#...........#",
                    "#..!!!......#",
                    "###%!%#######",
                },
                HomeTargets()).SetName("Region_CellMeanings_HomeLarge_StayAsBeforeTheArtChange"),
            new TestCaseData(
                "P_Region_Ranch",
                new[]
                {
                    "########################",
                    "#####..#...........#####",
                    "#####....#..####.#.#####",
                    "#.#.........####....#.##",
                    "#......................#",
                    "#....................#.#",
                    "%!.#......#.....#....#.#",
                    "!!.....................#",
                    "%!.................#...#",
                    "#....................#.#",
                    "#.#....................#",
                    "#.####################.#",
                    "#......#......####.....#",
                    "#...##.....#..#####....#",
                    "########################",
                },
                new[]
                {
                    "Portal Farm/FromRanch (0, 7)",
                    "Spawn FromFarm (1, 7)",
                }).SetName("Region_CellMeanings_Ranch_StayAsBeforeTheArtChange"),
        };

        [TestCaseSource(nameof(s_regions))]
        public void Region_CellMeanings_StayAsTheyWereBeforeTheArtChange(string prefabName, string[] rows, string[] targets)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + prefabName + ".prefab");
            Assert.IsTrue(prefab != null, "프리팹이 없다: " + prefabName);
            Region region = Object.Instantiate(prefab).GetComponent<Region>();
            try
            {
                Assert.AreEqual(Vector2Int.zero, region.WalkGrid.Origin, prefabName + " 의 원점");
                Assert.AreEqual(string.Join("\n", rows), string.Join("\n", DrawCells(region)), prefabName + " 의 칸의 뜻이 바뀌었다");
                Assert.AreEqual(string.Join("\n", targets), string.Join("\n", ListTargets(region)), prefabName + " 의 스폰·포털·시설의 칸이 바뀌었다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void Home_KeepClearCells_StayAsTheyWereBeforeTheArtChange()
        {
            // 가구를 놓지 못하는 칸이 바뀌면 이미 놓은 가구가 자리를 잃는다. 책장의 앞 칸 (3, 5) 은 비워 두는 칸이 아니다.
            var settings = AssetDatabase.LoadAssetAtPath<DecorSettings>(DecorSettingsPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + DecorSettingsPath);
            var cells = new List<Vector2Int>();
            for (int i = 0; i < settings.KeepClearCellCount; i++)
            {
                cells.Add(settings.GetKeepClearCell(i));
            }

            CollectionAssert.AreEqual(
                new[]
                {
                    new Vector2Int(4, 0), new Vector2Int(4, 1), new Vector2Int(1, 4), new Vector2Int(2, 5), new Vector2Int(4, 5), new Vector2Int(6, 5),
                },
                cells);
        }

        // 두 집의 스폰·포털·시설의 칸은 같다 (넓혀도 가구와 저장한 자리가 그대로다).
        private static string[] HomeTargets()
        {
            return new[]
            {
                "Bed (1, 5)",
                "Bookshelf (3, 6)",
                "CraftTable (2, 6)",
                "Portal Farm/FromHome (4, 0)",
                "Spawn BedSide (1, 4)",
                "Spawn FromFarm (4, 1)",
                "Stove (6, 6)",
                "WorkBoard (4, 6)",
            };
        }

        private static List<string> DrawCells(Region region)
        {
            WalkGrid grid = region.WalkGrid;
            NoStayCells noStay = region.NoStayCells;
            var rows = new List<string>();
            for (int y = grid.Height - 1; y >= 0; y--)
            {
                var row = new StringBuilder(grid.Width);
                for (int x = 0; x < grid.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    bool isNoStay = noStay.Contains(cell);
                    row.Append(grid.IsWalkable(cell) ? (isNoStay ? WalkableNoStay : Walkable) : (isNoStay ? BlockedNoStay : Blocked));
                }

                rows.Add(row.ToString());
            }

            return rows;
        }

        private static List<string> ListTargets(Region region)
        {
            var lines = new List<string>();
            foreach (SpawnPoint spawn in region.GetComponentsInChildren<SpawnPoint>(true))
            {
                lines.Add("Spawn " + spawn.Id + At(region, spawn));
            }

            foreach (RegionPortal portal in region.GetComponentsInChildren<RegionPortal>(true))
            {
                lines.Add("Portal " + portal.TargetRegionId + "/" + portal.TargetSpawnId + At(region, portal));
            }

            foreach (Interactable target in region.GetComponentsInChildren<Interactable>(true))
            {
                lines.Add(target.GetType().Name + At(region, target));
            }

            lines.Sort(string.CompareOrdinal);
            return lines;
        }

        private static string At(Region region, Component target)
        {
            Vector2Int cell = region.WorldToCell(target.transform.position);
            return " (" + cell.x + ", " + cell.y + ")";
        }
    }
}
