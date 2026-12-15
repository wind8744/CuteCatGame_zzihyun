using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>
    /// SimConfig 를 글로 적고 읽는다. Unity 밖의 묶음 실행이 SO 와 같은 값을 쓰게 하는 다리다:
    /// 에디터가 SO 에서 만든 SimConfig 를 이 글로 내보내고, 밖에서는 그 글을 읽는다.
    /// </summary>
    public static class SimConfigText
    {
        private const string TuningSection = "Tuning";
        private const string ItemsSection = "Items";
        private const string AiSection = "Ai";
        private const string HazardsSection = "Hazards";
        private const string CoursePrefix = "Course.";
        private const string MutatorPrefix = "Mutator.";
        private const string ClassPrefix = "Class.";
        private const string PersonaPrefix = "Persona.";
        private const string LevelPrefix = "Level.";
        private const string RoundPrefix = "Round.";
        private const string LeaguePrefix = "League.";
        private const string NameProperty = "Name";
        private const string ChokeKey = "Choke";
        private const string ClassKey = "Class";
        private const string EdgeKey = "Edge";
        private const string WindKey = "Wind";
        private const string WetKey = "Wet";
        private const string BootKey = "Boot";
        private const string PatrolKey = "Patrol";
        private const string StallKey = "Stall";

        public static string Format(SimConfig config)
        {
            var sb = new StringBuilder();
            WriteSection(sb, TuningSection, config.Tuning);
            WriteSection(sb, ItemsSection, config.Items);
            WriteSection(sb, HazardsSection, config.Hazards);
            WriteSection(sb, AiSection, config.Ai);
            var classes = new List<CatSpec>();
            foreach (AiPersona p in config.Personas)
            {
                // 이름으로 가린다: SO 에서 온 성격들은 같은 체급이라도 복사본이 따로다
                bool known = false;
                foreach (CatSpec c in classes)
                {
                    if (c.Name == p.Spec.Name) known = true;
                }

                if (!known) classes.Add(p.Spec);
            }

            foreach (CatSpec spec in classes)
            {
                WriteSection(sb, ClassPrefix + spec.Name, spec);
            }

            foreach (AiPersona p in config.Personas)
            {
                sb.Append('[').Append(PersonaPrefix).Append(p.Name).Append("]\n");
                sb.Append(ClassKey).Append(" = ").Append(p.Spec.Name).Append('\n');
                WriteProperties(sb, p);
            }

            foreach (AiLevel l in config.Levels)
            {
                WriteSection(sb, LevelPrefix + l.Name, l);
            }

            foreach (CupRoundData r in config.Rounds)
            {
                WriteSection(sb, RoundPrefix + r.Name, r);
            }

            foreach (CupRoundData r in config.League)
            {
                WriteSection(sb, LeaguePrefix + r.Name, r);
            }

            foreach (MutatorData m in config.Mutators)
            {
                WriteSection(sb, MutatorPrefix + m.Name, m);
            }

            foreach (CourseData course in config.Courses)
            {
                WriteCourse(sb, course);
            }

            return sb.ToString();
        }

        public static SimConfig Parse(string text)
        {
            var config = new SimConfig { Tuning = new SimTuning(), Items = new ItemTuning(), Hazards = new HazardTuning(), Ai = new AiTuning() };
            var classes = new Dictionary<string, CatSpec>();
            var personas = new List<AiPersona>();
            var personaClass = new List<string>();
            var levels = new List<AiLevel>();
            var courses = new List<CourseData>();
            var mutators = new List<MutatorData>();
            var rounds = new List<CupRoundData>();
            var league = new List<CupRoundData>();
            object target = null;
            string section = string.Empty;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                if (line[0] == '[')
                {
                    section = line.Substring(1, line.Length - 2);
                    if (section == TuningSection) target = config.Tuning;
                    else if (section == ItemsSection) target = config.Items;
                    else if (section == AiSection) target = config.Ai;
                    else if (section == HazardsSection) target = config.Hazards;
                    else if (section.StartsWith(CoursePrefix, StringComparison.Ordinal))
                    {
                        var course = new CourseData { Name = section.Substring(CoursePrefix.Length), Chokes = Array.Empty<ChokeData>() };
                        courses.Add(course);
                        target = course;
                    }
                    else if (section.StartsWith(MutatorPrefix, StringComparison.Ordinal))
                    {
                        var mutator = new MutatorData { Name = section.Substring(MutatorPrefix.Length) };
                        mutators.Add(mutator);
                        target = mutator;
                    }
                    else if (section.StartsWith(ClassPrefix, StringComparison.Ordinal))
                    {
                        var spec = new CatSpec { Name = section.Substring(ClassPrefix.Length) };
                        classes[spec.Name] = spec;
                        target = spec;
                    }
                    else if (section.StartsWith(PersonaPrefix, StringComparison.Ordinal))
                    {
                        var persona = new AiPersona { Name = section.Substring(PersonaPrefix.Length) };
                        personas.Add(persona);
                        personaClass.Add(null);
                        target = persona;
                    }
                    else if (section.StartsWith(LevelPrefix, StringComparison.Ordinal))
                    {
                        var level = new AiLevel { Name = section.Substring(LevelPrefix.Length) };
                        levels.Add(level);
                        target = level;
                    }
                    else if (section.StartsWith(RoundPrefix, StringComparison.Ordinal))
                    {
                        var round = new CupRoundData { Name = section.Substring(RoundPrefix.Length) };
                        rounds.Add(round);
                        target = round;
                    }
                    else if (section.StartsWith(LeaguePrefix, StringComparison.Ordinal))
                    {
                        var round = new CupRoundData { Name = section.Substring(LeaguePrefix.Length) };
                        league.Add(round);
                        target = round;
                    }
                    else throw new FormatException("unknown section: " + section);
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq < 0) throw new FormatException("bad line: " + line);
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                if (target is CourseData current && ParsePlace(current, key, value))
                {
                    continue;
                }

                if (target is AiPersona && key == ClassKey)
                {
                    personaClass[personaClass.Count - 1] = value;
                }
                else
                {
                    SetProperty(target, key, value);
                }
            }

            for (int i = 0; i < personas.Count; i++)
            {
                personas[i].Spec = classes[personaClass[i]];
            }

            config.Personas = personas.ToArray();
            config.Levels = levels.ToArray();
            config.Courses = courses.ToArray();
            config.Mutators = mutators.ToArray();
            config.Rounds = rounds.ToArray();
            config.League = league.ToArray();
            config.Course = courses[0];
            return config;
        }

        /// <summary>"Tuning.WalkSpeed", "Persona.Nabi.Eager" 같은 길로 값 하나를 바꾼다 (수치 조율용).</summary>
        public static void Set(SimConfig config, string path, string value)
        {
            int dot = path.LastIndexOf('.');
            string section = path.Substring(0, dot);
            string key = path.Substring(dot + 1);
            object target;
            if (section == TuningSection) target = config.Tuning;
            else if (section == ItemsSection) target = config.Items;
            else if (section == AiSection) target = config.Ai;
            else if (section == HazardsSection) target = config.Hazards;
            else if (section.StartsWith(CoursePrefix, StringComparison.Ordinal))
            {
                // 자리를 바꾸면 그 종류를 통째로 바꾼다 (; 로 여럿)
                CourseData course = config.FindCourse(section.Substring(CoursePrefix.Length));
                ClearPlaces(course, key);
                bool isPlace = false;
                foreach (string item in value.Split(';')) isPlace |= ParsePlace(course, key, item);
                if (isPlace) return;
                target = course;
            }
            else if (section.StartsWith(MutatorPrefix, StringComparison.Ordinal)) target = config.FindMutator(section.Substring(MutatorPrefix.Length));
            else if (section.StartsWith(PersonaPrefix, StringComparison.Ordinal)) target = config.Persona(section.Substring(PersonaPrefix.Length));
            else if (section.StartsWith(LevelPrefix, StringComparison.Ordinal)) target = config.Level(section.Substring(LevelPrefix.Length));
            else if (section.StartsWith(ClassPrefix, StringComparison.Ordinal)) target = FindClass(config, section.Substring(ClassPrefix.Length));
            else throw new FormatException("unknown section: " + section);
            SetProperty(target, key, value);
        }

        private static CatSpec FindClass(SimConfig config, string name)
        {
            foreach (AiPersona p in config.Personas)
            {
                if (p.Spec.Name == name) return p.Spec;
            }

            throw new FormatException("class not found: " + name);
        }

        private static void WriteSection(StringBuilder sb, string name, object target)
        {
            sb.Append('[').Append(name).Append("]\n");
            WriteProperties(sb, target);
        }

        private static void WriteProperties(StringBuilder sb, object target)
        {
            foreach (PropertyInfo p in target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!p.CanWrite || p.GetIndexParameters().Length > 0) continue;
                Type t = p.PropertyType;
                object v = p.GetValue(target);
                string text;
                if (t == typeof(float)) text = Num((float)v);
                else if (t == typeof(int)) text = ((int)v).ToString(CultureInfo.InvariantCulture);
                else if (t == typeof(bool)) text = (bool)v ? "true" : "false";
                else if (t.IsEnum) text = v.ToString();
                else if (t == typeof(string) && p.Name != NameProperty) text = (string)v;
                else continue;
                sb.Append(p.Name).Append(" = ").Append(text).Append('\n');
            }
        }

        private static void SetProperty(object target, string key, string value)
        {
            PropertyInfo p = target.GetType().GetProperty(key, BindingFlags.Public | BindingFlags.Instance);
            if (p == null || !p.CanWrite) throw new FormatException("unknown key: " + target.GetType().Name + "." + key);
            Type t = p.PropertyType;
            if (t == typeof(float)) p.SetValue(target, float.Parse(value, CultureInfo.InvariantCulture));
            else if (t == typeof(int)) p.SetValue(target, int.Parse(value, CultureInfo.InvariantCulture));
            else if (t == typeof(bool)) p.SetValue(target, value == "true" || value == "1");
            else if (t.IsEnum) p.SetValue(target, Enum.Parse(t, value));
            else if (t == typeof(string)) p.SetValue(target, value);
            else throw new FormatException("unsupported type: " + key);
        }

        private static void WriteCourse(StringBuilder sb, CourseData course)
        {
            WriteSection(sb, CoursePrefix + course.Name, course);
            foreach (ChokeData choke in course.Chokes)
            {
                sb.Append(ChokeKey).Append(" = ").Append(Num(choke.Y)).Append(" |");
                AppendSpans(sb, choke.Gaps);
                sb.Append(" |");
                AppendSpans(sb, choke.Boxes);
                sb.Append('\n');
            }

            foreach (EdgeData e in course.Edges) WritePlace(sb, EdgeKey, e.Side, e.Y0, e.Y1);
            foreach (WindData w in course.Winds) WritePlace(sb, WindKey, w.Y0, w.Y1, w.Dir, w.Offset);
            foreach (AreaData a in course.Wet) WritePlace(sb, WetKey, a.X0, a.X1, a.Y0, a.Y1);
            foreach (BootData b in course.Boots) WritePlace(sb, BootKey, b.Y, b.Dir, b.Offset);
            foreach (PointData p in course.Patrol) WritePlace(sb, PatrolKey, p.X, p.Y);
            foreach (PointData p in course.Stalls) WritePlace(sb, StallKey, p.X, p.Y);
        }

        private static void WritePlace(StringBuilder sb, string key, params float[] values)
        {
            sb.Append(key).Append(" =");
            foreach (float v in values) sb.Append(' ').Append(Num(v));
            sb.Append('\n');
        }

        // 코스의 자리 한 줄 (길목, 가장자리, 바람, 젖은 바닥, 장화, 순찰, 좌판). 그런 줄이 아니면 거짓이다.
        private static bool ParsePlace(CourseData course, string key, string value)
        {
            if (key == ChokeKey)
            {
                course.Chokes = Append(course.Chokes, ParseChoke(value));
                return true;
            }

            if (key != EdgeKey && key != WindKey && key != WetKey && key != BootKey && key != PatrolKey && key != StallKey) return false;
            string[] parts = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            float[] v = Array.ConvertAll(parts, p => float.Parse(p, CultureInfo.InvariantCulture));
            switch (key)
            {
                case EdgeKey:
                    course.Edges = Append(course.Edges, new EdgeData((int)v[0], v[1], v[2]));
                    break;
                case WindKey:
                    course.Winds = Append(course.Winds, new WindData(v[0], v[1], (int)v[2], v[3]));
                    break;
                case WetKey:
                    course.Wet = Append(course.Wet, new AreaData(v[0], v[1], v[2], v[3]));
                    break;
                case BootKey:
                    course.Boots = Append(course.Boots, new BootData(v[0], (int)v[1], v[2]));
                    break;
                case PatrolKey:
                    course.Patrol = Append(course.Patrol, new PointData(v[0], v[1]));
                    break;
                default:
                    course.Stalls = Append(course.Stalls, new PointData(v[0], v[1]));
                    break;
            }

            return true;
        }

        private static void ClearPlaces(CourseData course, string key)
        {
            if (key == ChokeKey) course.Chokes = Array.Empty<ChokeData>();
            else if (key == EdgeKey) course.Edges = Array.Empty<EdgeData>();
            else if (key == WindKey) course.Winds = Array.Empty<WindData>();
            else if (key == WetKey) course.Wet = Array.Empty<AreaData>();
            else if (key == BootKey) course.Boots = Array.Empty<BootData>();
            else if (key == PatrolKey) course.Patrol = Array.Empty<PointData>();
            else if (key == StallKey) course.Stalls = Array.Empty<PointData>();
        }

        private static T[] Append<T>(T[] items, T item)
        {
            var result = new T[items.Length + 1];
            Array.Copy(items, result, items.Length);
            result[items.Length] = item;
            return result;
        }

        private static ChokeData ParseChoke(string value)
        {
            string[] parts = value.Split('|');
            return new ChokeData
            {
                Y = float.Parse(parts[0].Trim(), CultureInfo.InvariantCulture),
                Gaps = ParseSpans(parts.Length > 1 ? parts[1] : string.Empty),
                Boxes = ParseSpans(parts.Length > 2 ? parts[2] : string.Empty),
            };
        }

        private static GapData[] ParseSpans(string text)
        {
            var spans = new List<GapData>();
            foreach (string item in text.Split(' '))
            {
                if (item.Length == 0) continue;
                int colon = item.IndexOf(':');
                spans.Add(new GapData(
                    float.Parse(item.Substring(0, colon), CultureInfo.InvariantCulture),
                    float.Parse(item.Substring(colon + 1), CultureInfo.InvariantCulture)));
            }

            return spans.ToArray();
        }

        private static void AppendSpans(StringBuilder sb, GapData[] spans)
        {
            if (spans == null) return;
            foreach (GapData g in spans)
            {
                sb.Append(' ').Append(Num(g.Center)).Append(':').Append(Num(g.Width));
            }
        }

        private static string Num(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }
    }
}
