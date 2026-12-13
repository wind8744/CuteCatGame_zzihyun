using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 지역에 알린 방문자(주민)를 지금 선 칸에서 찾아 주는지를 실제 Village 프리팹으로 확인한다.
    /// 방문자는 새 오브젝트에 Bed 를 붙인 것이다. EditMode 에서는 그 Awake 가 불리지 않는다.
    /// </summary>
    public sealed class RegionVisitorTests
    {
        private const string VillageAssetPath = "Assets/_Project/Data/SO_Region_Village.asset";
        private const string VisitorName = "TestVisitor";

        [Test]
        public void TryGetInteractableAt_VisitorOnWalkableCell_FindsVisitor()
        {
            RunWithVillage((region, created) =>
            {
                Interactable visitor = CreateVisitor(region, HomeFrontCell(), created);
                Assert.IsFalse(region.TryGetInteractableAt(HomeFrontCell(), out _), "알리기 전에는 찾아지지 않아야 한다");

                region.AddVisitor(visitor);

                Assert.IsTrue(region.TryGetInteractableAt(HomeFrontCell(), out Interactable found));
                Assert.AreSame(visitor, found);
            });
        }

        [Test]
        public void TryGetInteractableAt_VisitorMoved_FollowsItsPosition()
        {
            RunWithVillage((region, created) =>
            {
                Interactable visitor = CreateVisitor(region, HomeFrontCell(), created);
                region.AddVisitor(visitor);

                visitor.transform.position = region.CellToWorld(GrassCell());

                // 알린 순간의 칸이 아니라 지금 선 칸이다.
                Assert.IsTrue(region.TryGetInteractableAt(GrassCell(), out Interactable found));
                Assert.AreSame(visitor, found);
                Assert.IsFalse(region.TryGetInteractableAt(HomeFrontCell(), out _));
            });
        }

        [Test]
        public void TryGetInteractableAt_InactiveVisitor_IsNotFound()
        {
            RunWithVillage((region, created) =>
            {
                Interactable visitor = CreateVisitor(region, HomeFrontCell(), created);
                region.AddVisitor(visitor);

                visitor.gameObject.SetActive(false);
                Assert.IsFalse(region.TryGetInteractableAt(HomeFrontCell(), out _), "꺼진 방문자가 찾아졌다");

                visitor.gameObject.SetActive(true);
                Assert.IsTrue(region.TryGetInteractableAt(HomeFrontCell(), out Interactable found));
                Assert.AreSame(visitor, found);
            });
        }

        [Test]
        public void AddVisitor_OnWalkableCell_KeepsCellWalkableAndPrefabTargets()
        {
            RunWithVillage((region, created) =>
            {
                Interactable visitor = CreateVisitor(region, HomeFrontCell(), created);

                region.AddVisitor(visitor);

                Assert.IsTrue(region.WalkGrid.IsWalkable(HomeFrontCell()), "방문자가 선 칸을 걸을 수 없게 됐다");
                Assert.IsTrue(
                    region.TryGetInteractableAt(StallCell(), out Interactable stall), "좌판이 찾아지지 않는다");
                Assert.IsInstanceOf<SeedShop>(stall);
            });
        }

        [Test]
        public void AddVisitor_Null_Throws()
        {
            RunWithVillage((region, created) =>
            {
                Assert.Throws<ArgumentNullException>(() => region.AddVisitor(null));
            });
        }

        [Test]
        public void TryGetInteractableAt_TwoVisitorsOnOneCell_ReturnsFirstAdded()
        {
            RunWithVillage((region, created) =>
            {
                Interactable first = CreateVisitor(region, HomeFrontCell(), created);
                Interactable second = CreateVisitor(region, HomeFrontCell(), created);
                region.AddVisitor(first);
                region.AddVisitor(second);

                Assert.IsTrue(region.TryGetInteractableAt(HomeFrontCell(), out Interactable found));
                Assert.AreSame(first, found);

                // 같은 것을 다시 알려도 한 번만 든다.
                region.AddVisitor(second);
                region.AddVisitor(first);
                Assert.IsTrue(region.TryGetInteractableAt(HomeFrontCell(), out found));
                Assert.AreSame(first, found);

                first.gameObject.SetActive(false);
                Assert.IsTrue(region.TryGetInteractableAt(HomeFrontCell(), out found));
                Assert.AreSame(second, found, "먼저 알린 쪽이 꺼지면 다음 방문자다");
            });
        }

        // 왼쪽 집 앞의 걸을 수 있는 칸.
        private static Vector2Int HomeFrontCell()
        {
            return new Vector2Int(8, 16);
        }

        // 집 옆 풀밭의 걸을 수 있는 칸.
        private static Vector2Int GrassCell()
        {
            return new Vector2Int(10, 18);
        }

        // 가게 좌판이 놓인 막힌 칸.
        private static Vector2Int StallCell()
        {
            return new Vector2Int(5, 13);
        }

        // Village 프리팹을 띄워 본문을 돌리고, 만든 오브젝트를 전부 지운다.
        private static void RunWithVillage(Action<Region, List<GameObject>> body)
        {
            RegionDefinition definition = AssetDatabase.LoadAssetAtPath<RegionDefinition>(VillageAssetPath);
            Assert.IsNotNull(definition, "지역 정의가 없다: " + VillageAssetPath);
            Assert.IsNotNull(definition.Prefab, "Village 의 프리팹이 비어 있다");

            Region region = Object.Instantiate(definition.Prefab);
            var created = new List<GameObject>();
            try
            {
                body(region, created);
            }
            finally
            {
                foreach (GameObject visitor in created)
                {
                    Object.DestroyImmediate(visitor);
                }

                Object.DestroyImmediate(region.gameObject);
            }
        }

        private static Interactable CreateVisitor(Region region, Vector2Int cell, List<GameObject> created)
        {
            Assert.IsTrue(region.WalkGrid.IsWalkable(cell), "준비: 방문자를 놓을 칸을 걸을 수 있어야 한다: " + cell);
            var visitorObject = new GameObject(VisitorName);
            created.Add(visitorObject);
            visitorObject.transform.position = region.CellToWorld(cell);
            return visitorObject.AddComponent<Bed>();
        }
    }
}
