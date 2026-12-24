using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.Cats.Editor;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>볼 때만 읽는 그림의 묶음: 털마다의 고양이, 이야기와 규칙서의 큰 그림. 씬이 직접 물면 늘 메모리에 있고 앱에 두 번 실린다.</summary>
    public sealed class PictureTests
    {
        [Test]
        public void EveryFur_IsItsOwnBundleAtItsAddress()
        {
            AssertGroup(PictureBuilder.LookGroup, HeroFurs.All.Select(HeroWardrobe.AddressOf).ToArray());
        }

        [Test]
        public void EveryBigPicture_IsItsOwnBundleAtItsAddress()
        {
            AssertGroup(PictureBuilder.PictureGroup, PictureBuilder.Pictures().Select(picture => picture.Address).ToArray());
            foreach ((string path, string address) in PictureBuilder.Pictures())
            {
                Assert.AreEqual(address, AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path)).address, path);
            }
        }

        [Test]
        public void Furs_AreTheOnesTheArtHas()
        {
            CollectionAssert.AreEquivalent(CatPoseSetBuilder.HeroFurIds(), HeroFurs.All);
            Assert.AreEqual(HeroFurs.Default, HeroFurs.Known(string.Empty));
            Assert.AreEqual(HeroFurs.Default, HeroFurs.Known("Calico"));
        }

        [Test]
        public void Scenes_DoNotReferenceFursOrBigPicturesDirectly()
        {
            string[] lazy = HeroFurs.All.Select(GolfPaths.HeroLook).Concat(PictureBuilder.Pictures().Select(picture => picture.Path)).ToArray();
            foreach (string scene in ProjectSetup.GameScenes())
            {
                CollectionAssert.IsEmpty(AssetDatabase.GetDependencies(scene, true).Intersect(lazy), scene);
            }
        }

        private static void AssertGroup(string name, string[] addresses)
        {
            AddressableAssetGroup group = AddressableAssetSettingsDefaultObject.Settings.FindGroup(name);
            Assert.IsNotNull(group, "묶음이 없다. 빌더를 돌린다: " + name);
            Assert.AreEqual(BundledAssetGroupSchema.BundlePackingMode.PackSeparately, group.GetSchema<BundledAssetGroupSchema>().BundleMode);
            CollectionAssert.AreEquivalent(addresses, group.entries.Select(entry => entry.address));
        }
    }
}
