using System;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 맵 에셋을 Addressables 의 묶음으로 올린다: 맵마다 하나, 맵이 함께 쓰는 아틀라스 하나. 이미 맞으면 쓰지 않는다.
    /// 맵의 아틀라스와 바닥은 맵 에셋을 따라 그 묶음에 든다. 씬이 맵 에셋을 직접 물면 앱에 두 번 실리므로 물지 않는다 (MapGroupTests).
    /// </summary>
    internal static class MapGroupBuilder
    {
        public const string GroupName = "Maps";

        public static void Build()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            AddressableAssetGroup group = settings.FindGroup(GroupName);
            if (group == null)
            {
                group = settings.CreateGroup(GroupName, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            }

            var schema = group.GetSchema<BundledAssetGroupSchema>();
            if (schema.BundleMode != BundledAssetGroupSchema.BundlePackingMode.PackSeparately)
            {
                schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
                EditorUtility.SetDirty(schema);
            }

            foreach (MapKind kind in Enum.GetValues(typeof(MapKind)))
            {
                Add(settings, group, MakjaPaths.Map(kind.ToString()), MapShelf.AddressOf(kind));
            }

            Add(settings, group, MakjaArtBuilder.AtlasPath(MakjaArtBuilder.MapSharedAtlas), MakjaArtBuilder.MapSharedAtlas);
        }

        private static void Add(AddressableAssetSettings settings, AddressableAssetGroup group, string path, string address)
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("묶을 에셋이 없다: " + path);
            AddressableAssetEntry entry = settings.FindAssetEntry(guid);
            if (entry != null && entry.parentGroup == group && entry.address == address) return;
            entry = settings.CreateOrMoveEntry(guid, group);
            entry.address = address;
        }
    }
}
