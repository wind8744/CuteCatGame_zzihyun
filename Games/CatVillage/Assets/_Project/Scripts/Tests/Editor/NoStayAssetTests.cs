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
    /// 오래 머무는 자리의 데이터(주민의 일과 칸, 애완동물의 야생 칸, 집 친구의 자리)가 실제 지역 프리팹의 머물기 금지 칸
    /// (포털과 그 이웃, 시설의 정면)에 걸리지 않는지 본다. 걸리면 빌더(PlaceholderResidents, PlaceholderPets)의 표를 고친다.
    /// </summary>
    public sealed class NoStayAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string PetSettingsAssetPath = DataFolder + "/SO_PetSettings_Main.asset";
        private const string ResidentSearch = "t:ResidentDefinition";

        [Test]
        public void Regions_NoStayCells_CoverEveryPortalAndFacilityFront()
        {
            // 데이터 검사가 빈 표로 통과하지 않게: 지역마다 포털이 있고 그 칸이 금지 칸이다.
            WorldDefinition world = LoadAsset<WorldDefinition>(WorldAssetPath);
            Assert.Greater(world.RegionCount, 0, "지역이 없다");
            foreach (RegionDefinition definition in Regions(world))
            {
                RunWithRegion(definition.Prefab, region =>
                {
                    RegionPortal[] portals = region.GetComponentsInChildren<RegionPortal>(true);
                    Assert.IsNotEmpty(portals, definition.Id + " 에 포털이 없다");
                    foreach (RegionPortal portal in portals)
                    {
                        Vector2Int cell = region.WorldToCell(portal.transform.position);
                        Assert.IsTrue(region.NoStayCells.Contains(cell), definition.Id + " 의 포털 칸이 금지 칸이 아니다: " + cell);
                    }
                });
            }
        }

        [Test]
        public void Residents_ScheduleCells_AreNotNoStayCells()
        {
            WorldDefinition world = LoadAsset<WorldDefinition>(WorldAssetPath);
            List<ResidentDefinition> residents = LoadResidents();
            Assert.IsNotEmpty(residents, "주민 정의가 없다");
            var offenders = new List<string>();

            foreach (ResidentDefinition resident in residents)
            {
                Assert.IsTrue(world.TryGetRegion(resident.RegionId, out RegionDefinition definition), "지역이 없다: " + resident.RegionId);
                RunWithRegion(definition.Prefab, region =>
                {
                    for (int slot = 0; slot < resident.SlotCount; slot++)
                    {
                        Vector2Int cell = resident.GetSlotCell(slot);
                        if (region.NoStayCells.Contains(cell))
                        {
                            offenders.Add(resident.Id + " 의 일과 " + slot + " 의 칸 " + cell);
                        }
                    }
                });
            }

            Assert.IsEmpty(offenders, "주민이 머무는 칸이 머물기 금지 칸이다: " + string.Join(", ", offenders));
        }

        [Test]
        public void Pets_WildCells_AreNotNoStayCells()
        {
            WorldDefinition world = LoadAsset<WorldDefinition>(WorldAssetPath);
            PetSettings settings = LoadAsset<PetSettings>(PetSettingsAssetPath);
            Assert.Greater(settings.PetCount, 0, "애완동물이 없다");
            var offenders = new List<string>();

            for (int i = 0; i < settings.PetCount; i++)
            {
                PetDefinition pet = settings.GetPet(i);
                Assert.IsTrue(world.TryGetRegion(pet.RegionId, out RegionDefinition definition), "지역이 없다: " + pet.RegionId);
                RunWithRegion(definition.Prefab, region =>
                {
                    if (region.NoStayCells.Contains(pet.WildCell))
                    {
                        offenders.Add(pet.Id + " 의 야생 칸 " + pet.WildCell);
                    }
                });
            }

            Assert.IsEmpty(offenders, "애완동물이 머무는 칸이 머물기 금지 칸이다: " + string.Join(", ", offenders));
        }

        [Test]
        public void Pets_HomeSpots_AreNotNoStayCellsInBothHomes()
        {
            WorldDefinition world = LoadAsset<WorldDefinition>(WorldAssetPath);
            PetSettings settings = LoadAsset<PetSettings>(PetSettingsAssetPath);
            Assert.Greater(settings.HomeSpotCount, 0, "집 친구의 자리가 없다");
            RegionDefinition home = world.HomeRegion;
            Assert.IsNotNull(home, "집 지역이 없다");
            var offenders = new List<string>();

            // 넓힌 집도 칸의 좌표가 같다. 두 프리팹 모두에서 본다.
            foreach (Region prefab in new[] { home.Prefab, home.ExpandedPrefab })
            {
                if (prefab == null)
                {
                    continue;
                }

                RunWithRegion(prefab, region =>
                {
                    for (int i = 0; i < settings.HomeSpotCount; i++)
                    {
                        Vector2Int spot = settings.GetHomeSpot(i);
                        if (region.NoStayCells.Contains(spot))
                        {
                            offenders.Add(prefab.name + " 의 자리 " + i + " " + spot);
                        }
                    }
                });
            }

            Assert.IsEmpty(offenders, "집 친구의 자리가 머물기 금지 칸이다: " + string.Join(", ", offenders));
        }

        private static IEnumerable<RegionDefinition> Regions(WorldDefinition world)
        {
            var seen = new HashSet<string>();
            string[] guids = AssetDatabase.FindAssets("t:RegionDefinition", new[] { DataFolder });
            foreach (string guid in guids)
            {
                var definition = AssetDatabase.LoadAssetAtPath<RegionDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (definition != null && seen.Add(definition.Id) && world.TryGetRegion(definition.Id, out RegionDefinition inWorld))
                {
                    yield return inWorld;
                }
            }
        }

        private static List<ResidentDefinition> LoadResidents()
        {
            var residents = new List<ResidentDefinition>();
            foreach (string guid in AssetDatabase.FindAssets(ResidentSearch, new[] { DataFolder }))
            {
                residents.Add(AssetDatabase.LoadAssetAtPath<ResidentDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            return residents;
        }

        private static T LoadAsset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, "에셋이 없다: " + path);
            return asset;
        }

        // 프리팹을 띄워 본문을 돌리고 지운다.
        private static void RunWithRegion(Region prefab, Action<Region> body)
        {
            Assert.IsNotNull(prefab, "지역 프리팹이 비어 있다");
            Region region = Object.Instantiate(prefab);
            try
            {
                body(region);
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }
    }
}
