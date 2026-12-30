using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>빌더가 함께 쓰는 폴더·에셋·직렬화 필드 도우미. 필드 이름이 틀리거나 값이 들어가지 않으면 예외로 멈춘다.</summary>
    internal static class EditorAssetUtil
    {
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static T LoadRequiredAsset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new InvalidOperationException("에셋을 불러올 수 없다: " + path);
            }

            return asset;
        }

        public static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            // 넣는 값이 코드의 기본값과 같으면 SerializedObject 가 변경으로 보지 않아 새 필드가 파일에 쓰이지 않는다. 언제나 저장 대상으로 둔다.
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static void SetObject(Object target, string propertyName, Object value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value), target.GetType().Name + "." + propertyName);
            }

            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            property.objectReferenceValue = value;

            // 필드 타입과 맞지 않는 값은 예외 없이 비워진다. 들어갔는지 바로 확인한다.
            if (property.objectReferenceValue != value)
            {
                throw new InvalidOperationException(
                    target.GetType().Name + "." + propertyName + " 에 넣을 수 없는 타입이다: " + value.GetType().Name);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>참조 필드를 비운다. 표에서 참조가 빠진 에셋에 예전 값이 남지 않게 매번 부른다.</summary>
        public static void ClearObject(Object target, string propertyName)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            if (property.propertyType != SerializedPropertyType.ObjectReference)
            {
                throw new InvalidOperationException(
                    target.GetType().Name + "." + propertyName + " 은 참조 필드가 아니다: " + property.propertyType);
            }

            property.objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetObjectArray(Object target, string propertyName, List<Object> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                SerializedProperty element = property.GetArrayElementAtIndex(i);
                element.objectReferenceValue = values[i];
                if (values[i] == null || element.objectReferenceValue != values[i])
                {
                    throw new InvalidOperationException(
                        target.GetType().Name + "." + propertyName + "[" + i + "] 에 값을 넣을 수 없다");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // SetObjectArray 와 같고 빈 칸(null)을 허락한다. 값이 있는 칸은 들어갔는지 본다.
        public static void SetObjectArrayWithEmpty(Object target, string propertyName, List<Object> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                SerializedProperty element = property.GetArrayElementAtIndex(i);
                element.objectReferenceValue = values[i];
                if (values[i] != null && element.objectReferenceValue != values[i])
                {
                    throw new InvalidOperationException(
                        target.GetType().Name + "." + propertyName + "[" + i + "] 에 값을 넣을 수 없다");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetString(Object target, string propertyName, string value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBool(Object target, string propertyName, bool value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetInt(Object target, string propertyName, int value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string propertyName, float value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetColor(Object target, string propertyName, Color value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetVector2(Object target, string propertyName, Vector2 value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).vector2Value = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetVector2Int(Object target, string propertyName, Vector2Int value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).vector2IntValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRect(Object target, string propertyName, Rect value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).rectValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetGradient(Object target, string propertyName, Gradient value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).gradientValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetVector2IntArray(Object target, string propertyName, List<Vector2Int> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                SerializedProperty element = property.GetArrayElementAtIndex(i);
                element.vector2IntValue = values[i];
                if (element.vector2IntValue != values[i])
                {
                    throw new InvalidOperationException(
                        target.GetType().Name + "." + propertyName + "[" + i + "] 에 값을 넣을 수 없다");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetIntArray(Object target, string propertyName, int[] values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values), target.GetType().Name + "." + propertyName);
            }

            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty element = property.GetArrayElementAtIndex(i);
                element.intValue = values[i];
                if (element.intValue != values[i])
                {
                    throw new InvalidOperationException(
                        target.GetType().Name + "." + propertyName + "[" + i + "] 에 값을 넣을 수 없다");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloatArray(Object target, string propertyName, float[] values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values), target.GetType().Name + "." + propertyName);
            }

            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).floatValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBoolArray(Object target, string propertyName, bool[] values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values), target.GetType().Name + "." + propertyName);
            }

            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            if (values.Length < property.arraySize)
            {
                // 앞부분의 값이 같은 채로 길이만 줄이면 Unity 6.6 이 적용하지 않는다 (실측). 먼저 비우고 한 번 적용한다.
                property.ClearArray();
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty element = property.GetArrayElementAtIndex(i);
                element.boolValue = values[i];
                if (element.boolValue != values[i])
                {
                    throw new InvalidOperationException(
                        target.GetType().Name + "." + propertyName + "[" + i + "] 에 값을 넣을 수 없다");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetStringArray(Object target, string propertyName, string[] values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values), target.GetType().Name + "." + propertyName);
            }

            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty element = property.GetArrayElementAtIndex(i);
                element.stringValue = values[i];
                if (element.stringValue != values[i])
                {
                    throw new InvalidOperationException(
                        target.GetType().Name + "." + propertyName + "[" + i + "] 에 값을 넣을 수 없다");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>enum 필드를 선언 순서의 번호로 쓴다. 값이 0 부터 빈 곳 없이 이어지는 enum 은 번호가 곧 값이다.</summary>
        public static void SetEnumIndex(Object target, string propertyName, int index)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            if (property.propertyType != SerializedPropertyType.Enum)
            {
                throw new InvalidOperationException(
                    target.GetType().Name + "." + propertyName + " 은 enum 필드가 아니다: " + property.propertyType);
            }

            if (index < 0 || index >= property.enumNames.Length)
            {
                throw new InvalidOperationException(
                    target.GetType().Name + "." + propertyName + " 에 없는 enum 번호다: " + index);
            }

            property.enumValueIndex = index;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// enum 필드를 값으로 쓴다. 번호가 비어 있는 enum (없앤 값의 번호를 다시 쓰지 않는 ItemKind) 은 선언 순서의 번호와 값이 달라서 이쪽을 쓴다.
        /// 선언되지 않은 값은 던진다.
        /// </summary>
        public static void SetEnumValue(Object target, string propertyName, int value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            if (property.propertyType != SerializedPropertyType.Enum)
            {
                throw new InvalidOperationException(
                    target.GetType().Name + "." + propertyName + " 은 enum 필드가 아니다: " + property.propertyType);
            }

            property.intValue = value;
            if (property.enumValueIndex < 0)
            {
                throw new InvalidOperationException(
                    target.GetType().Name + "." + propertyName + " 에 없는 enum 값이다: " + value);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty FindProperty(SerializedObject serialized, string propertyName)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(
                    serialized.targetObject.GetType().Name + " 에 직렬화 필드가 없다: " + propertyName);
            }

            return property;
        }
    }
}
