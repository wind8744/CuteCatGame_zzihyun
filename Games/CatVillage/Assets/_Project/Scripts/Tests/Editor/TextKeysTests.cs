using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>TextKeys 의 키 만드는 메서드가 표에 있는 키를 돌려주는지 본다 (에셋의 id·색인 기준).</summary>
    public sealed class TextKeysTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string FestivalSettingsAssetPath = DataFolder + "/SO_FestivalSettings_Main.asset";
        private const string WorkSettingsAssetPath = DataFolder + "/SO_WorkSettings_Main.asset";
        private const string AtelierSettingsAssetPath = DataFolder + "/SO_AtelierSettings_Main.asset";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string AssetExtension = ".asset";

        [Test]
        public void SeasonName_ForEverySeason_IsInTable()
        {
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                AssertInTable(TextKeys.SeasonName(season));
            }
        }

        [Test]
        public void FestivalTitle_ForEverySeason_IsInTable()
        {
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                AssertInTable(TextKeys.FestivalTitle(season));
            }
        }

        [Test]
        public void WorkStatusText_ForEveryStatusButNone_IsInTable()
        {
            foreach (WorkStatus status in Enum.GetValues(typeof(WorkStatus)))
            {
                if (status != WorkStatus.None)
                {
                    AssertInTable(TextKeys.WorkStatusText(status));
                }
            }
        }

        [Test]
        public void WorkStatusText_ForNone_IsNull()
        {
            Assert.IsNull(TextKeys.WorkStatusText(WorkStatus.None));
        }

        [Test]
        public void Dialogue_ForEveryResident_IsInTable()
        {
            foreach (string id in ResidentIds())
            {
                SerializedProperty lines = LoadResident(id).FindProperty("_lines");
                Assert.Greater(lines.arraySize, 0, id + " 의 대사가 없다");
                for (int i = 0; i < lines.arraySize; i++)
                {
                    AssertInTable(TextKeys.Dialogue(id, i));
                }
            }
        }

        [Test]
        public void GiftLine_ForEveryResident_IsInTable()
        {
            foreach (string id in ResidentIds())
            {
                SerializedProperty gifts = LoadResident(id).FindProperty("_giftLines");
                Assert.Greater(gifts.arraySize, 0, id + " 의 선물 대사가 없다");
                for (int i = 0; i < gifts.arraySize; i++)
                {
                    AssertInTable(TextKeys.GiftLine(id, i));
                }
            }
        }

        [Test]
        public void GuideLine_ForEveryLine_IsInTable()
        {
            foreach (GuideLine line in PlaceholderGuide.CreateLines())
            {
                AssertInTable(TextKeys.GuideLine(line.Id));
            }
        }

        [Test]
        public void WorkJob_ForEveryJob_IsInTable()
        {
            var work = AssetDatabase.LoadAssetAtPath<WorkSettings>(WorkSettingsAssetPath);
            Assert.IsNotNull(work, "일꾼 설정이 없다");
            Assert.Greater(work.JobCount, 0);
            for (int i = 0; i < work.JobCount; i++)
            {
                AssertInTable(TextKeys.WorkJob(work.GetJobId(i)));
            }
        }

        [Test]
        public void AtelierNeeds_ForEveryStation_IsInTable()
        {
            var atelier = AssetDatabase.LoadAssetAtPath<AtelierSettings>(AtelierSettingsAssetPath);
            Assert.IsNotNull(atelier, "공방 설정이 없다");
            Assert.Greater(atelier.StationCount, 0);
            for (int i = 0; i < atelier.StationCount; i++)
            {
                AssertInTable(TextKeys.AtelierNeeds(atelier.GetStation(i).Id));
            }

            Assert.Throws<ArgumentException>(() => TextKeys.AtelierNeeds(string.Empty));
        }

        [Test]
        public void CatName_ForEveryRivalAndWorker_IsInTable()
        {
            var festival = AssetDatabase.LoadAssetAtPath<FestivalSettings>(FestivalSettingsAssetPath);
            var work = AssetDatabase.LoadAssetAtPath<WorkSettings>(WorkSettingsAssetPath);
            Assert.IsNotNull(festival, "축제 설정이 없다");
            Assert.IsNotNull(work, "일꾼 설정이 없다");
            for (int i = 0; i < festival.RivalCount; i++)
            {
                AssertInTable(TextKeys.CatName(festival.GetRivalName(i)));
            }

            for (int i = 0; i < work.WorkerCount; i++)
            {
                AssertInTable(TextKeys.CatName(work.GetWorkerId(i)));
            }
        }

        [Test]
        public void Constants_InTextKeys_AreUnique()
        {
            var seen = new HashSet<string>();
            foreach (FieldInfo field in typeof(TextKeys).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.IsLiteral && field.FieldType == typeof(string))
                {
                    var value = (string)field.GetRawConstantValue();
                    Assert.IsTrue(seen.Add(value), "같은 키가 두 상수에 있다: " + value + " (" + field.Name + ")");
                }
            }
        }

        // 주민의 id 는 로스터의 순서다 (Docs/cat-roster.md). 호출마다 새 배열.
        private static string[] ResidentIds()
        {
            return new[] { "Mochi", "Nabi", "Kkami" };
        }

        private static SerializedObject LoadResident(string id)
        {
            var resident = AssetDatabase.LoadAssetAtPath<ResidentDefinition>(ResidentAssetPrefix + id + AssetExtension);
            Assert.IsNotNull(resident, "주민 에셋이 없다: " + id);
            return new SerializedObject(resident);
        }

        private static void AssertInTable(string key)
        {
            Assert.IsFalse(string.IsNullOrEmpty(key), "키가 비었다");
            Assert.IsNotNull(TestStrings.English().GetEntry(key), "표에 없는 키다: " + key);
        }
    }
}
