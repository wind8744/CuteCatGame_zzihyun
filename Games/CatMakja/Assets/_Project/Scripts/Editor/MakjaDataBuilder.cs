using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 수치 SO 를 시작값 글(`MakjaStartValues.ini`)에서 만든다. 몇 번을 돌려도 같은 에셋이 나온다.
    /// 수치는 Unity 밖의 묶음 실행으로 조율하고 그 글을 여기로 옮긴다. SO 를 직접 고치면 에디터 테스트가 글과 다르다고 알린다.
    /// 느낌 수치(`SO_FeelSettings_Main`)는 글에 없다: 없을 때만 코드의 시작값으로 만들고, 있으면 두어 사람이 고친 값을 지킨다.
    /// </summary>
    public static class MakjaDataBuilder
    {
        private const string NameProperty = "Name";

        [MenuItem("CatGames/Makja/Build Data (overwrites)")]
        public static void Build()
        {
            SimConfig config = ReadStartValues();
            EnsureFolder(MakjaPaths.DataFolder);

            CopyProperties(config.Tuning, LoadOrCreate<SimTuningAsset>(MakjaPaths.SimTuning), null);
            CopyProperties(config.Items, LoadOrCreate<ItemTuningAsset>(MakjaPaths.ItemTuning), null);
            CopyProperties(config.Ai, LoadOrCreate<AiTuningAsset>(MakjaPaths.AiTuning), null);
            LoadOrCreate<FeelSettingsAsset>(MakjaPaths.FeelSettings);

            foreach (AiPersona persona in config.Personas)
            {
                CatSpec spec = persona.Spec;
                CopyProperties(spec, LoadOrCreate<CatClassAsset>(MakjaPaths.CatClass(spec.Name)), "_className");
            }

            foreach (AiPersona persona in config.Personas)
            {
                PersonaAsset asset = LoadOrCreate<PersonaAsset>(MakjaPaths.Persona(persona.Name));
                CopyProperties(persona, asset, "_personaName");
                var serialized = new SerializedObject(asset);
                Find(serialized, "_catClass").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<CatClassAsset>(MakjaPaths.CatClass(persona.Spec.Name));
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (AiLevel level in config.Levels)
            {
                CopyProperties(level, LoadOrCreate<AiLevelAsset>(MakjaPaths.AiLevel(level.Name)), "_levelName");
            }

            WriteCourse(config.Course, LoadOrCreate<CourseAsset>(MakjaPaths.CourseAlleyA));
            AssetDatabase.SaveAssets();
        }

        /// <summary>시작값 글을 읽는다 (에디터 테스트가 SO 와 견준다).</summary>
        internal static SimConfig ReadStartValues()
        {
            return SimConfigText.Parse(File.ReadAllText(MakjaPaths.StartValues));
        }

        /// <summary>지금 있는 SO 에서 경기 데이터 한 벌을 만든다. 성격과 난이도는 시작값 글에 적힌 이름 순서대로다.</summary>
        internal static SimConfig LoadFromAssets()
        {
            SimConfig names = ReadStartValues();
            var personas = new PersonaAsset[names.Personas.Length];
            for (int i = 0; i < personas.Length; i++)
            {
                personas[i] = LoadRequired<PersonaAsset>(MakjaPaths.Persona(names.Personas[i].Name));
            }

            var levels = new AiLevelAsset[names.Levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = LoadRequired<AiLevelAsset>(MakjaPaths.AiLevel(names.Levels[i].Name));
            }

            return SimConfigFactory.Build(
                LoadRequired<SimTuningAsset>(MakjaPaths.SimTuning),
                LoadRequired<ItemTuningAsset>(MakjaPaths.ItemTuning),
                LoadRequired<AiTuningAsset>(MakjaPaths.AiTuning),
                LoadRequired<CourseAsset>(MakjaPaths.CourseAlleyA),
                personas,
                levels);
        }

        internal static T LoadRequired<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("에셋을 불러올 수 없다: " + path);
            return asset;
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        internal static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            // 넣는 값이 코드의 기본값과 같으면 변경으로 보지 않아 파일에 쓰이지 않는다. 언제나 저장 대상으로 둔다.
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // Sim 의 수치 한 벌을 같은 이름의 직렬화 필드(_camelCase)로 옮긴다. 짝이 없는 수치는 예외로 멈춘다:
        // Sim 에 수치를 더하고 SO 에 빠뜨리는 일을 빌더가 잡는다.
        private static void CopyProperties(object source, ScriptableObject target, string nameField)
        {
            var serialized = new SerializedObject(target);
            foreach (PropertyInfo info in source.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!info.CanWrite) continue;
                Type type = info.PropertyType;
                object value = info.GetValue(source);
                if (type == typeof(string))
                {
                    if (info.Name != NameProperty || nameField == null)
                    {
                        throw new InvalidOperationException("옮길 줄 모르는 글 수치: " + source.GetType().Name + "." + info.Name);
                    }

                    Find(serialized, nameField).stringValue = (string)value;
                }
                else if (type == typeof(float))
                {
                    Find(serialized, FieldName(info.Name)).floatValue = (float)value;
                }
                else if (type == typeof(int))
                {
                    Find(serialized, FieldName(info.Name)).intValue = (int)value;
                }
                else if (type == typeof(bool))
                {
                    Find(serialized, FieldName(info.Name)).boolValue = (bool)value;
                }
                else if (type.IsEnum)
                {
                    Find(serialized, FieldName(info.Name)).intValue = Convert.ToInt32(value);
                }
                else if (type != typeof(CatSpec))
                {
                    // 체급은 에셋 참조라 부르는 쪽이 잇는다
                    throw new InvalidOperationException("옮길 줄 모르는 수치: " + source.GetType().Name + "." + info.Name);
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteCourse(CourseData course, CourseAsset asset)
        {
            var serialized = new SerializedObject(asset);
            Find(serialized, "_width").floatValue = course.Width;
            Find(serialized, "_length").floatValue = course.Length;
            Find(serialized, "_chokeThickness").floatValue = course.ChokeThickness;

            // 배열을 줄일 때는 비우고 적용한 뒤 다시 채운다 (앞 값이 같으면 길이만 줄인 것이 저장되지 않는다)
            SerializedProperty chokes = Find(serialized, "_chokes");
            chokes.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            chokes.arraySize = course.Chokes.Length;
            for (int i = 0; i < course.Chokes.Length; i++)
            {
                SerializedProperty choke = chokes.GetArrayElementAtIndex(i);
                choke.FindPropertyRelative("_y").floatValue = course.Chokes[i].Y;
                WriteSpans(choke.FindPropertyRelative("_gaps"), course.Chokes[i].Gaps);
                WriteSpans(choke.FindPropertyRelative("_boxes"), course.Chokes[i].Boxes);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteSpans(SerializedProperty array, GapData[] spans)
        {
            array.arraySize = spans.Length;
            for (int i = 0; i < spans.Length; i++)
            {
                SerializedProperty span = array.GetArrayElementAtIndex(i);
                span.FindPropertyRelative("_center").floatValue = spans[i].Center;
                span.FindPropertyRelative("_width").floatValue = spans[i].Width;
            }
        }

        private static string FieldName(string propertyName)
        {
            return "_" + char.ToLowerInvariant(propertyName[0]) + propertyName.Substring(1);
        }

        private static SerializedProperty Find(SerializedObject serialized, string name)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null)
            {
                throw new InvalidOperationException(serialized.targetObject.GetType().Name + " 에 직렬화 필드가 없다: " + name);
            }

            return property;
        }
    }
}
