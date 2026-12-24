using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

namespace CatGames.CatGolf.Editor
{
    /// <summary>Addressables 의 묶음 하나를 채운다. 항목마다 묶음 파일이 따로라 (PackSeparately) 읽은 것만 메모리에 오른다. 이미 맞으면 쓰지 않는다.</summary>
    internal static class AddressGroup
    {
        public static void Fill(string name, IEnumerable<(string Path, string Address)> assets)
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            AddressableAssetGroup group = settings.FindGroup(name);
            if (group == null)
            {
                group = settings.CreateGroup(name, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            }

            var schema = group.GetSchema<BundledAssetGroupSchema>();
            if (schema.BundleMode != BundledAssetGroupSchema.BundlePackingMode.PackSeparately)
            {
                schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
                EditorUtility.SetDirty(schema);
            }

            foreach ((string path, string address) in assets)
            {
                string guid = AssetDatabase.AssetPathToGUID(path);
                AddressableAssetEntry entry = settings.FindAssetEntry(guid);
                if (entry != null && entry.parentGroup == group && entry.address == address) continue;
                settings.CreateOrMoveEntry(guid, group).address = address;
            }

            AssetDatabase.SaveAssets();
        }
    }
}
