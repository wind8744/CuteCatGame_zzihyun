using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>대사의 색인(GetLineIndex)이 GetLine 과 같은 계산이고, 표의 대사 키가 목록의 색인으로 닿는지 본다. 메모리에 만든 정의로 한다.</summary>
    public sealed class ResidentLineIndexTests
    {
        private const string LinesField = "_lines";
        private const string LinesPerLevelField = "_linesPerLevel";
        private const int NoLine = -1;
        private const int Levels = 4;
        private const int LinesPerLevel = 2;
        private const int MaxDay = 12;
        private const int LevelBeyondRange = 99;
        private const int FirstDay = 1;
        private const int SecondDay = 2;

        private ResidentDefinition _definition;

        [TearDown]
        public void TearDown()
        {
            if (_definition != null)
            {
                Object.DestroyImmediate(_definition);
                _definition = null;
            }
        }

        [Test]
        public void GetLineIndex_ForEveryLevelAndDay_MatchesGetLine()
        {
            string[] lines = MakeLines(Levels * LinesPerLevel);
            _definition = CreateDefinition(lines, LinesPerLevel);

            for (int level = 0; level <= Levels; level++)
            {
                for (int day = FirstDay; day <= MaxDay; day++)
                {
                    int index = _definition.GetLineIndex(level, day);
                    Assert.GreaterOrEqual(index, 0, "대사가 있는데 색인이 음수다: " + level + ", " + day);
                    Assert.Less(index, lines.Length, "색인이 목록 밖이다: " + level + ", " + day);
                    Assert.AreEqual(_definition.GetLine(level, day), lines[index], "GetLine 과 다른 대사다: " + level + ", " + day);
                }
            }

            // 단계가 범위 밖이면 마지막 단계에 붙는다 (GetLine 과 같다).
            Assert.AreEqual(_definition.GetLineIndex(Levels - 1, FirstDay), _definition.GetLineIndex(LevelBeyondRange, FirstDay));
        }

        [Test]
        public void GetLineIndex_WithNoLines_ReturnsMinusOne()
        {
            _definition = CreateDefinition(new string[0], LinesPerLevel);

            Assert.AreEqual(NoLine, _definition.GetLineIndex(0, FirstDay));
            Assert.AreEqual(string.Empty, _definition.GetLine(0, FirstDay));

            // 한 단계에도 못 미치는 목록도 대사가 없는 것이다.
            Object.DestroyImmediate(_definition);
            _definition = CreateDefinition(MakeLines(1), LinesPerLevel);
            Assert.AreEqual(NoLine, _definition.GetLineIndex(0, FirstDay));
            Assert.AreEqual(string.Empty, _definition.GetLine(0, FirstDay));
        }

        [Test]
        public void GetLineIndex_SameLevelAndDay_IsStable()
        {
            _definition = CreateDefinition(MakeLines(Levels * LinesPerLevel), LinesPerLevel);

            Assert.AreEqual(_definition.GetLineIndex(1, FirstDay), _definition.GetLineIndex(1, FirstDay));
            Assert.AreEqual(_definition.GetLineIndex(1, SecondDay), _definition.GetLineIndex(1, SecondDay));

            // 하루 걸러 같은 줄이 돌아온다 (한 단계에 줄이 둘).
            Assert.AreEqual(_definition.GetLineIndex(1, FirstDay), _definition.GetLineIndex(1, FirstDay + LinesPerLevel));
            Assert.AreNotEqual(_definition.GetLineIndex(1, FirstDay), _definition.GetLineIndex(1, SecondDay));
        }

        private static string[] MakeLines(int count)
        {
            var lines = new string[count];
            for (int i = 0; i < count; i++)
            {
                lines[i] = "Line " + i;
            }

            return lines;
        }

        private static ResidentDefinition CreateDefinition(string[] lines, int linesPerLevel)
        {
            ResidentDefinition definition = ScriptableObject.CreateInstance<ResidentDefinition>();
            var serialized = new SerializedObject(definition);
            SerializedProperty array = serialized.FindProperty(LinesField);
            array.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                array.GetArrayElementAtIndex(i).stringValue = lines[i];
            }

            serialized.FindProperty(LinesPerLevelField).intValue = linesPerLevel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }
    }
}
