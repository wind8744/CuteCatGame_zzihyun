using System;
using UnityEditor;
using Object = UnityEngine.Object;

namespace CatGames.UI.SceneBuilding
{
    /// <summary>빌더가 컴포넌트의 직렬화 필드를 이름으로 채운다. 이름이 틀리거나 값이 비면 조용히 넘어가지 않고 던진다.</summary>
    public static class SceneFields
    {
        /// <summary>참조 여럿을 한 번에 넣는다: (필드, 값).</summary>
        public static void Fill(Object target, params (string Field, Object Value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, Object value) in fields)
            {
                if (value == null) throw new ArgumentNullException(field, target.GetType().Name + " 에 넣을 것이 없다");
                Find(serialized, field).objectReferenceValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>참조의 배열을 통째로 바꾼다.</summary>
        public static void FillArray(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty array = Find(serialized, field);

            // 앞의 값이 같으면 길이만 줄인 것이 저장되지 않는다 (실측). 비운 뒤에 채운다.
            array.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>이름의 필드. 없으면 InvalidOperationException.</summary>
        public static SerializedProperty Find(SerializedObject serialized, string field)
        {
            return serialized.FindProperty(field)
                ?? throw new InvalidOperationException(serialized.targetObject.GetType().Name + " 에 직렬화 필드가 없다: " + field);
        }
    }
}
