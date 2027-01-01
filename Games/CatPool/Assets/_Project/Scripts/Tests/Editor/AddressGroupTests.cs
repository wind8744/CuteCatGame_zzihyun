using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>묶음을 채우는 일. 프로젝트의 것이 아니라 디스크에 없는 설정으로 본다.</summary>
    public sealed class AddressGroupTests
    {
        private const string Group = "Things";
        private const string Address = "things/pipeline";

        [Test]
        public void Fill_Twice_KeepsOneEntryPackedSeparately()
        {
            AddressableAssetSettings settings = AddressableAssetSettings.Create("Assets/AddressableAssetsData", "Temporary", false, false);
            try
            {
                for (int i = 0; i < 2; i++) AddressGroup.Fill(settings, Group, new[] { (PoolPaths.RenderPipeline, Address) });

                AddressableAssetGroup group = settings.FindGroup(Group);
                Assert.AreEqual(1, group.entries.Count);
                Assert.AreEqual(Address, settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(PoolPaths.RenderPipeline)).address);
                Assert.AreEqual(BundledAssetGroupSchema.BundlePackingMode.PackSeparately, group.GetSchema<BundledAssetGroupSchema>().BundleMode);
            }
            finally
            {
                Object.DestroyImmediate(settings, true);
            }
        }
    }
}
