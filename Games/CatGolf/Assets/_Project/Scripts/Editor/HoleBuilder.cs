using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Data;
using CatGames.UI.SceneBuilding;

namespace CatGames.CatGolf.Editor
{
    /// <summary>
    /// 홀의 글에서 홀 에셋과 오늘의 홀의 목록을 만들고 홀마다 묶음 하나로 Addressables 에 올린다. 이미 맞으면 쓰지 않는다.
    /// 이웃한 두 홀이 같은 것을 정하거나, 봇이 풀지 않은 배치나 합격 기준을 못 넘은 홀이 있으면 아무것도 만들지 않고 던진다.
    /// </summary>
    internal static class HoleBuilder
    {
        public const string GroupName = "Holes";

        // 흰 점을 끝까지 보이는, 가르치는 홀 (허브 §6.4)
        private static int[] TeachingHoles => new[] { 1, 2, 5, 28 };

        public static void Build()
        {
            List<HoleSource> holes = HoleSource.ReadAll();
            string repeated = HoleSource.FindRepeatedDecision(holes);
            if (repeated != null) throw new InvalidDataException("이웃한 홀이 같은 것을 정한다: " + repeated);
            string tuning = File.ReadAllText(GolfPaths.ShotTuningText);
            StampBook stamps = StampBook.Parse(File.ReadAllText(GolfPaths.HoleStamps));
            List<string> stale = HoleSource.FindStale(holes, stamps, tuning);
            if (stale.Count > 0) throw new InvalidDataException("봇이 다시 풀어야 한다. Tools/HoleRunner/run.sh stamp 를 돌린다: " + string.Join(", ", stale));
            List<string> faults = HoleSource.FindFaults(holes, stamps);
            if (faults.Count > 0) throw new InvalidDataException("합격 기준을 못 넘은 홀 (허브 §17.2): " + string.Join("; ", faults));

            if (!AssetDatabase.IsValidFolder(GolfPaths.HoleAssetsFolder)) AssetDatabase.CreateFolder(GolfPaths.DataFolder, Path.GetFileName(GolfPaths.HoleAssetsFolder));
            RemoveOrphans(holes);
            foreach (HoleSource hole in holes) Write(hole, HoleStamp.Of(hole.Text, tuning));
            DailySource.Build(holes, tuning);
            AssetDatabase.SaveAssets();
            Register(holes);
        }

        // 글이 없어지거나 이름이 바뀐 홀의 에셋을 지운다. 이 폴더에는 빌더가 만든 것만 있다.
        private static void RemoveOrphans(List<HoleSource> holes)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(HoleAsset), new[] { GolfPaths.HoleAssetsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!holes.Exists(hole => hole.AssetPath == path)) AssetDatabase.DeleteAsset(path);
            }
        }

        private static void Write(HoleSource hole, string stamp)
        {
            var serialized = new SerializedObject(GolfDataBuilder.LoadOrCreate<HoleAsset>(hole.AssetPath));
            SceneFields.Find(serialized, "_number").intValue = hole.Number;
            SceneFields.Find(serialized, "_showsWholePath").boolValue = Array.IndexOf(TeachingHoles, hole.Number) >= 0;
            SceneFields.Find(serialized, "_stamp").stringValue = stamp;
            SceneFields.Find(serialized, "_text").stringValue = hole.Text;

            // 아직 그리지 않은 홀은 비워 둔다: 도형으로 그린다
            SceneFields.Find(serialized, "_picture").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(GolfPaths.HolePicture(hole.Number));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Register(List<HoleSource> holes)
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            AddressableAssetGroup group = settings.FindGroup(GroupName);
            if (group == null)
            {
                group = settings.CreateGroup(GroupName, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            }

            // 홀마다 묶음이 하나라야 그 홀만 읽는다
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            if (schema.BundleMode != BundledAssetGroupSchema.BundlePackingMode.PackSeparately)
            {
                schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
                EditorUtility.SetDirty(schema);
            }

            foreach (HoleSource hole in holes)
            {
                string guid = AssetDatabase.AssetPathToGUID(hole.AssetPath);
                string address = HoleShelf.AddressOf(hole.Number);
                AddressableAssetEntry entry = settings.FindAssetEntry(guid);
                if (entry != null && entry.parentGroup == group && entry.address == address) continue;
                settings.CreateOrMoveEntry(guid, group).address = address;
            }

            AssetDatabase.SaveAssets();
        }
    }
}
