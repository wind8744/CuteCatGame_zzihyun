using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>맵마다 묶음 하나이고, 쓰지 않는 맵의 그림이 씬이나 다른 맵을 따라 실리지 않는지 본다.</summary>
    public sealed class MapGroupTests
    {
        private static readonly MapKind[] Maps = (MapKind[])Enum.GetValues(typeof(MapKind));

        [Test]
        public void Group_EveryMap_HasItsOwnBundle()
        {
            AddressableAssetGroup group = AddressableAssetSettingsDefaultObject.Settings.FindGroup(MapGroupBuilder.GroupName);

            Assert.IsNotNull(group);
            Assert.AreEqual(BundledAssetGroupSchema.BundlePackingMode.PackSeparately, group.GetSchema<BundledAssetGroupSchema>().BundleMode);
            foreach (MapKind map in Maps)
            {
                AddressableAssetEntry entry = group.entries.SingleOrDefault(e => e.address == MapShelf.AddressOf(map));
                Assert.IsNotNull(entry, map + ": 빌더를 돌린다");
                Assert.AreEqual(MakjaPaths.Map(map.ToString()), entry.AssetPath);
            }

            Assert.IsTrue(group.entries.Any(e => e.address == MakjaArtBuilder.MapSharedAtlas), "함께 쓰는 그림이 맵마다 되풀이해 실린다");
        }

        [Test]
        public void Scenes_InTheBuild_PullNoMapAtlas()
        {
            var atlasOf = AtlasOfEverySprite();
            foreach (string scene in ProjectSetup.GameScenes())
            {
                foreach (string path in AssetDatabase.GetDependencies(scene, true))
                {
                    Assert.IsFalse(path.StartsWith(MakjaPaths.MapPrefix, StringComparison.Ordinal), scene + " 이 " + path + " 를 문다");
                    if (!atlasOf.TryGetValue(path, out string atlas)) continue;
                    Assert.IsFalse(Maps.Any(map => atlas == MapAtlas(map)), scene + " 의 " + path + " 를 따라 " + atlas + " 가 실린다. MakjaArtBuilder 의 함께 쓰는 그림에 적는다");
                }
            }
        }

        [Test]
        public void Maps_EachOne_UsesOnlyItsOwnAndSharedAtlases()
        {
            var atlasOf = AtlasOfEverySprite();
            foreach (MapKind map in Maps)
            {
                foreach (string path in AssetDatabase.GetDependencies(MakjaPaths.Map(map.ToString()), true))
                {
                    if (!atlasOf.TryGetValue(path, out string atlas)) continue;
                    Assert.IsTrue(atlas == MapAtlas(map) || atlas == MakjaArtBuilder.MapSharedAtlas, map + " 의 " + path + " 가 " + atlas + " 에 있다");
                }
            }
        }

        [Test]
        public void Courses_EveryHazardTheyHave_HasAPictureInTheirMap()
        {
            foreach (string course in MakjaPaths.Courses)
            {
                CourseData data = AssetDatabase.LoadAssetAtPath<CourseAsset>(MakjaPaths.Course(course)).ToSim();
                var map = AssetDatabase.LoadAssetAtPath<MapAsset>(MakjaPaths.Map(data.Map.ToString()));
                if (data.Winds.Length > 0)
                {
                    Assert.IsTrue(map.AcUnit != null && map.AcFan != null && map.Wind != null && map.LaundryPole != null, course);
                    for (int strength = 0; strength < 3; strength++) Assert.IsNotNull(map.GetLaundry(strength), course);
                }

                if (data.Boots.Length > 0) Assert.IsTrue(map.Boot != null && map.BootShadow != null && map.Bell != null, course);
                if (data.Patrol.Length > 0) Assert.IsTrue(map.Patrol != null && map.Dock != null, course);
            }
        }

        private static string MapAtlas(MapKind map)
        {
            return "ATL_" + map;
        }

        private static Dictionary<string, string> AtlasOfEverySprite()
        {
            return MakjaArtManifest.Load().Sprites.Where(entry => !entry.StandsAlone).ToDictionary(entry => entry.Path, MakjaArtBuilder.AtlasOf);
        }
    }
}
