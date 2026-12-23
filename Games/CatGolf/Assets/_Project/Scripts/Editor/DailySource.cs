using System.Collections.Generic;
using System.IO;
using UnityEditor;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;
using CatGames.UI.SceneBuilding;

namespace CatGames.CatGolf.Editor
{
    /// <summary>오늘의 홀의 글(Editor/Data/DailyHoles.txt)을 에셋으로 옮긴다. 도장이 없거나 합격 기준을 못 넘은 변형이 있으면 던진다.</summary>
    internal static class DailySource
    {
        public static void Build(List<HoleSource> rooms, string tuningText)
        {
            List<DailyHole> holes = DailyHole.Parse(File.ReadAllText(GolfPaths.DailyHoles));
            List<string> faults = FindFaults(holes, rooms, StampBook.Parse(File.ReadAllText(GolfPaths.DailyStamps)), tuningText);
            if (faults.Count > 0) throw new InvalidDataException("오늘의 홀을 다시 풀거나 만든다. Tools/HoleRunner/run.sh stamp: " + string.Join("; ", faults));

            var serialized = new SerializedObject(GolfDataBuilder.LoadOrCreate<DailySetAsset>(GolfPaths.DailySet));
            SerializedProperty entries = SceneFields.Find(serialized, "_entries");
            entries.arraySize = holes.Count;
            for (int i = 0; i < holes.Count; i++)
            {
                HoleVariant variant = holes[i].Variant;
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_number").intValue = variant.Number;
                entry.FindPropertyRelative("_isFlipped").boolValue = variant.IsFlipped;
                entry.FindPropertyRelative("_teeX").doubleValue = variant.TeeX;
                entry.FindPropertyRelative("_teeY").doubleValue = variant.TeeY;
                entry.FindPropertyRelative("_cupX").doubleValue = variant.CupX;
                entry.FindPropertyRelative("_cupY").doubleValue = variant.CupY;
                entry.FindPropertyRelative("_par").intValue = variant.Par;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>바탕 방이나 수치가 바뀐 뒤 다시 풀지 않은 변형과, 합격 기준을 못 넘은 변형.</summary>
        public static List<string> FindFaults(IReadOnlyList<DailyHole> holes, IReadOnlyList<HoleSource> rooms, StampBook stamps, string tuningText)
        {
            var faults = new List<string>();
            foreach (DailyHole hole in holes)
            {
                HoleSource room = rooms[hole.Variant.Number - HoleNumbers.First];
                if (!stamps.Has(hole.Name, hole.StampOf(room.Text, tuningText)))
                {
                    faults.Add(hole.Name + " 도장이 맞지 않는다");
                    continue;
                }

                foreach (HoleFault fault in HoleVerdict.FindFaults(hole.Name, hole.Variant.Number, stamps.ScoreOf(hole.Name))) faults.Add(hole.Name + " " + fault);
            }

            return faults;
        }
    }
}
