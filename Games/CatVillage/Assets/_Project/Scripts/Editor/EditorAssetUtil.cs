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

        public static void SetGradient(Object target, string propertyName, Gradient value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).gradientValue = value;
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
