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
        private const int GentleAfterLosses = 2;

        // 자유 대전이 내놓는 고양이와 난이도. 차례가 오늘의 골목의 뽑기를 정한다 (MatchMenuAsset).
        private static readonly string[] s_menuCats = { BalanceReport.Mochi, BalanceReport.Nabi, BalanceReport.Kkami };
        private static readonly string[] s_menuLevels = { "Gentle", BalanceReport.Normal, BalanceReport.Hard };

        private static readonly string[] s_hazardArrays = { "_edges", "_winds", "_wet", "_boots", "_patrol", "_stalls" };

        [MenuItem("CatGames/Makja/Build Data (overwrites)")]
        public static void Build()
        {
            SimConfig config = ReadStartValues();
            EnsureFolder(MakjaPaths.DataFolder);

            CopyProperties(config.Tuning, LoadOrCreate<SimTuningAsset>(MakjaPaths.SimTuning), null);
            CopyProperties(config.Items, LoadOrCreate<ItemTuningAsset>(MakjaPaths.ItemTuning), null);
            CopyProperties(config.Hazards, LoadOrCreate<HazardTuningAsset>(MakjaPaths.HazardTuning), null);
            CopyProperties(config.Ai, LoadOrCreate<AiTuningAsset>(MakjaPaths.AiTuning), null);

            // 수치만 있다. 사람이 고친 값을 지키고 파일의 모양만 지금의 필드에 맞춘다.
            EditorUtility.SetDirty(LoadOrCreate<FeelSettingsAsset>(MakjaPaths.FeelSettings));
            CommentarySetBuilder.Build();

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

            foreach (MutatorData mutator in config.Mutators)
            {
                CopyProperties(mutator, LoadOrCreate<MutatorAsset>(MakjaPaths.Mutator(mutator.Name)), "_mutatorName");
            }

            foreach (CourseData course in config.Courses)
            {
                WriteCourse(course, LoadOrCreate<CourseAsset>(MakjaPaths.Course(course.Name)));
            }

            BuildCup(config.Rounds, MakjaPaths.Cup, GentleAfterLosses, false, true);

            // 매운맛 리그: 순한 맛이 없고, 어느 판부터든 하고, 시상식 대신 왕관이다
            BuildCup(config.League, MakjaPaths.League, 0, true, false);
            BuildMatchMenu(config);
            PracticeDataBuilder.Build();

            AssetDatabase.SaveAssets();
        }

        /// <summary>시작값 글을 읽는다 (에디터 테스트가 SO 와 견준다).</summary>
        internal static SimConfig ReadStartValues()
        {
            return SimConfigText.Parse(File.ReadAllText(MakjaPaths.StartValues));
        }

        /// <summary>지금 있는 SO 에서 경기 데이터 한 벌을 만든다. 성격·난이도·코스·변형 규칙은 시작값 글에 적힌 이름 순서대로다.</summary>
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
                LoadRequired<HazardTuningAsset>(MakjaPaths.HazardTuning),
                LoadRequired<AiTuningAsset>(MakjaPaths.AiTuning),
                Array.ConvertAll(names.Courses, c => LoadRequired<CourseAsset>(MakjaPaths.Course(c.Name))),
                Array.ConvertAll(names.Mutators, m => LoadRequired<MutatorAsset>(MakjaPaths.Mutator(m.Name))),
                personas,
                levels,
                Array.ConvertAll(names.Rounds, r => LoadRequired<CupRoundAsset>(MakjaPaths.CupRound(r.Name))),
                Array.ConvertAll(names.League, r => LoadRequired<CupRoundAsset>(MakjaPaths.CupRound(r.Name))));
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

        // 판은 고양이와 코스와 난이도를 이름이 아니라 에셋으로 가리킨다
        private static void BuildCup(CupRoundData[] rounds, string path, int lossesBeforeGentle, bool isFreeOrder, bool hasCeremony)
        {
            var assets = new UnityEngine.Object[rounds.Length];
            for (int i = 0; i < rounds.Length; i++)
            {
                CupRoundData round = rounds[i];
                var asset = LoadOrCreate<CupRoundAsset>(MakjaPaths.CupRound(round.Name));
                var serialized = new SerializedObject(asset);
                Find(serialized, "_roundName").stringValue = round.Name;
                SceneKit.SetObject(serialized, "_course", LoadRequired<CourseAsset>(MakjaPaths.Course(round.Course)));
                SceneKit.SetObject(serialized, "_partner", LoadRequired<PersonaAsset>(MakjaPaths.Persona(round.Partner)));
                SceneKit.SetObject(serialized, "_enemyRunner", LoadRequired<PersonaAsset>(MakjaPaths.Persona(round.EnemyRunner)));
                SceneKit.SetObject(serialized, "_enemyMate", LoadRequired<PersonaAsset>(MakjaPaths.Persona(round.EnemyMate)));
                SceneKit.SetObject(serialized, "_level", LoadRequired<AiLevelAsset>(MakjaPaths.AiLevel(round.Level)));
                SceneKit.SetObject(serialized, "_gentleLevel", LoadRequired<AiLevelAsset>(MakjaPaths.AiLevel(round.GentleLevel)));
                Find(serialized, "_mutator").objectReferenceValue =
                    string.IsNullOrEmpty(round.Mutator) ? null : LoadRequired<MutatorAsset>(MakjaPaths.Mutator(round.Mutator));
                Find(serialized, "_playerRunsFirst").boolValue = round.PlayerRunsFirst;
                Find(serialized, "_enemiesBringItems").boolValue = round.EnemiesBringItems;
                Find(serialized, "_enemyItemUses").intValue = round.EnemyItemUses;
                Find(serialized, "_games").intValue = round.Games;
                Find(serialized, "_reward").intValue = (int)round.Reward;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                assets[i] = asset;
            }

            var cup = new SerializedObject(LoadOrCreate<CupAsset>(path));
            SceneKit.SetObjects(cup, "_rounds", assets);
            Find(cup, "_lossesBeforeGentle").intValue = lossesBeforeGentle;
            Find(cup, "_isFreeOrder").boolValue = isFreeOrder;
            Find(cup, "_hasCeremony").boolValue = hasCeremony;
            cup.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildMatchMenu(SimConfig config)
        {
            var menu = new SerializedObject(LoadOrCreate<MatchMenuAsset>(MakjaPaths.MatchMenu));
            SceneKit.SetObjects(menu, "_courses", Array.ConvertAll(config.Courses, c => (UnityEngine.Object)LoadRequired<CourseAsset>(MakjaPaths.Course(c.Name))));
            SceneKit.SetObjects(menu, "_cats", Array.ConvertAll(s_menuCats, c => (UnityEngine.Object)LoadRequired<PersonaAsset>(MakjaPaths.Persona(c))));
            SceneKit.SetObjects(menu, "_levels", Array.ConvertAll(s_menuLevels, l => (UnityEngine.Object)LoadRequired<AiLevelAsset>(MakjaPaths.AiLevel(l))));
            SceneKit.SetObjects(menu, "_mutators", Array.ConvertAll(config.Mutators, m => (UnityEngine.Object)LoadRequired<MutatorAsset>(MakjaPaths.Mutator(m.Name))));
            Find(menu, "_normalLevel").intValue = Array.IndexOf(s_menuLevels, BalanceReport.Normal);
            Find(menu, "_gentleLevel").intValue = 0;
            menu.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void WriteCourse(CourseData course, CourseAsset asset)
        {
            var serialized = new SerializedObject(asset);
            Find(serialized, "_courseName").stringValue = course.Name;
            Find(serialized, "_map").intValue = (int)course.Map;
            Find(serialized, "_openChokes").boolValue = course.OpenChokes;
            Find(serialized, "_width").floatValue = course.Width;
            Find(serialized, "_length").floatValue = course.Length;
            Find(serialized, "_chokeThickness").floatValue = course.ChokeThickness;

            // 배열을 줄일 때는 비우고 적용한 뒤 다시 채운다 (앞 값이 같으면 길이만 줄인 것이 저장되지 않는다)
            SerializedProperty chokes = Find(serialized, "_chokes");
            chokes.ClearArray();
            foreach (string hazards in s_hazardArrays) Find(serialized, hazards).ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            chokes.arraySize = course.Chokes.Length;
            for (int i = 0; i < course.Chokes.Length; i++)
            {
                SerializedProperty choke = chokes.GetArrayElementAtIndex(i);
                choke.FindPropertyRelative("_y").floatValue = course.Chokes[i].Y;
                WriteSpans(choke.FindPropertyRelative("_gaps"), course.Chokes[i].Gaps);
                WriteSpans(choke.FindPropertyRelative("_boxes"), course.Chokes[i].Boxes);
            }

            WriteEach(serialized, "_edges", course.Edges, (p, e) =>
            {
                p.FindPropertyRelative("_side").intValue = e.Side;
                p.FindPropertyRelative("_y0").floatValue = e.Y0;
                p.FindPropertyRelative("_y1").floatValue = e.Y1;
            });
            WriteEach(serialized, "_winds", course.Winds, (p, w) =>
            {
                p.FindPropertyRelative("_y0").floatValue = w.Y0;
                p.FindPropertyRelative("_y1").floatValue = w.Y1;
                p.FindPropertyRelative("_dir").intValue = w.Dir;
                p.FindPropertyRelative("_offset").floatValue = w.Offset;
            });
            WriteEach(serialized, "_boots", course.Boots, (p, b) =>
            {
                p.FindPropertyRelative("_y").floatValue = b.Y;
                p.FindPropertyRelative("_dir").intValue = b.Dir;
                p.FindPropertyRelative("_offset").floatValue = b.Offset;
            });
            WriteEach(serialized, "_wet", course.Wet, (p, a) => p.rectValue = Rect.MinMaxRect(a.X0, a.Y0, a.X1, a.Y1));
            WriteEach(serialized, "_patrol", course.Patrol, (p, v) => p.vector2Value = new Vector2(v.X, v.Y));
            WriteEach(serialized, "_stalls", course.Stalls, (p, v) => p.vector2Value = new Vector2(v.X, v.Y));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteEach<T>(SerializedObject serialized, string name, T[] values, Action<SerializedProperty, T> write)
        {
            SerializedProperty array = Find(serialized, name);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) write(array.GetArrayElementAtIndex(i), values[i]);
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
