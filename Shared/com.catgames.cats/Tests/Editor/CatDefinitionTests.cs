using System;
using UnityEditor;
using UnityEngine;
using NUnit.Framework;

namespace CatGames.Cats.Editor.Tests
{
    /// <summary>CatDefinition 의 읽기 멤버를 에셋 없이 확인한다. 값은 새 인스턴스에 직렬화 필드로 넣고, 만든 인스턴스는 테스트가 끝날 때 없앤다.</summary>
    public sealed class CatDefinitionTests
    {
        [Test]
        public void CreateInstance_WithoutData_HasNoPatchesAndNoTags()
        {
            CatDefinition definition = ScriptableObject.CreateInstance<CatDefinition>();
            try
            {
                Assert.AreEqual(0, definition.PatchColorCount);
                Assert.AreEqual(0, definition.PersonalityTagCount);
                Assert.IsFalse(definition.HasPersonalityTag("x"));
                Assert.IsTrue(string.IsNullOrEmpty(definition.Id), "값을 넣지 않은 정의의 id 는 비어 있어야 한다");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void Properties_SerializedValues_ReturnStoredValues()
        {
            Color coat = new Color32(10, 20, 30, 255);
            Color firstPatch = new Color32(200, 100, 50, 255);
            Color secondPatch = new Color32(40, 50, 60, 255);
            CatDefinition definition = CreateDefinition(
                "Test", "테스트", coat, new[] { firstPatch, secondPatch }, new[] { "Calm", "Playful" });
            try
            {
                Assert.AreEqual("Test", definition.Id);
                Assert.AreEqual("테스트", definition.DisplayName);
                AssertSameColor(coat, definition.CoatColor, "털 색");

                Assert.AreEqual(2, definition.PatchColorCount);
                AssertSameColor(firstPatch, definition.GetPatchColor(0), "첫째 무늬 색");
                AssertSameColor(secondPatch, definition.GetPatchColor(1), "둘째 무늬 색");

                Assert.AreEqual(2, definition.PersonalityTagCount);
                Assert.AreEqual("Calm", definition.GetPersonalityTag(0));
                Assert.AreEqual("Playful", definition.GetPersonalityTag(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void GetPatchColor_IndexOutOfRange_Throws(int index)
        {
            CatDefinition definition = CreateDefinition(
                "Test", "테스트", Color.white, new[] { Color.red, Color.blue }, new[] { "Calm", "Playful" });
            try
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => definition.GetPatchColor(index));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void GetPersonalityTag_IndexOutOfRange_Throws(int index)
        {
            CatDefinition definition = CreateDefinition(
                "Test", "테스트", Color.white, new[] { Color.red, Color.blue }, new[] { "Calm", "Playful" });
            try
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => definition.GetPersonalityTag(index));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void HasPersonalityTag_ExactAndOtherText_ComparesOrdinally()
        {
            CatDefinition definition = CreateDefinition("Test", "테스트", Color.white, new Color[0], new[] { "Calm" });
            try
            {
                Assert.IsTrue(definition.HasPersonalityTag("Calm"));
                Assert.IsFalse(definition.HasPersonalityTag("calm"), "대소문자가 다르면 다른 태그다");
                Assert.IsFalse(definition.HasPersonalityTag(""));
                Assert.IsFalse(definition.HasPersonalityTag(null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }

        private static CatDefinition CreateDefinition(
            string id, string displayName, Color coatColor, Color[] patchColors, string[] personalityTags)
        {
            CatDefinition definition = ScriptableObject.CreateInstance<CatDefinition>();
            try
            {
                var serialized = new SerializedObject(definition);
                FindProperty(serialized, "_id").stringValue = id;
                FindProperty(serialized, "_displayName").stringValue = displayName;
                FindProperty(serialized, "_coatColor").colorValue = coatColor;

                SerializedProperty patches = FindProperty(serialized, "_patchColors");
                patches.arraySize = patchColors.Length;
                for (int i = 0; i < patchColors.Length; i++)
                {
                    patches.GetArrayElementAtIndex(i).colorValue = patchColors[i];
                }

                SerializedProperty tags = FindProperty(serialized, "_personalityTags");
                tags.arraySize = personalityTags.Length;
                for (int i = 0; i < personalityTags.Length; i++)
                {
                    tags.GetArrayElementAtIndex(i).stringValue = personalityTags[i];
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
                return definition;
            }
            catch (Exception)
            {
                // 값을 넣다 실패하면 돌려주지 못한 인스턴스가 남는다. 없앤 뒤 그대로 다시 던진다.
                UnityEngine.Object.DestroyImmediate(definition);
                throw;
            }
        }

        private static SerializedProperty FindProperty(SerializedObject serialized, string propertyName)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            Assert.IsNotNull(property, "CatDefinition 에 직렬화 필드가 없다: " + propertyName);
            return property;
        }

        private static void AssertSameColor(Color expected, Color actual, string what)
        {
            // Color 의 == 는 성분마다 아주 작은 오차를 허용한다. 직렬화를 거친 값이라 그 비교를 쓴다.
            Assert.IsTrue(expected == actual, what + " 이 넣은 값과 다르다: " + actual + " (기대 " + expected + ")");
        }
    }
}
