using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Progress
{
    /// <summary>
    /// 저장 섹션 `records`: 코스마다 가장 빨리 뚫은 기록과 가장 오래 막은 기록 (허브 §11.2).
    /// 어떤 경기의 기록을 받을지는 MatchLedger 가 정하고, 저장도 그쪽이 경기마다 한 번 한다.
    /// 이 빌드가 모르는 코스도 읽은 그대로 다시 적는다.
    /// </summary>
    public sealed class CourseRecords : ISaveable
    {
        public const string SectionId = "records";
        public const int Version = 1;

        private readonly List<Course> _courses = new List<Course>();

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public CourseRecords(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>그 코스를 가장 빨리 뚫은 시간 (1/60 s). 없으면 0.</summary>
        public int RunOf(string course)
        {
            Course found = Find(course);
            return found != null ? found.Run : 0;
        }

        /// <summary>그 코스에서 가장 오래 막은 기록. 없으면 Exists 가 거짓이다.</summary>
        public HoldRecord HoldOf(string course)
        {
            Course found = Find(course);
            return found != null ? found.Hold : default;
        }

        /// <summary>완주한 기록을 낸다. 더 빠르면 바꾼다 (저장은 부르는 쪽이 한다).</summary>
        public RecordNews OfferRun(string course, int ticks)
        {
            if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            Course entry = FindOrAdd(course);
            int before = entry.Run;
            if (before > 0 && before <= ticks) return RecordNews.None;
            entry.Run = ticks;
            return before > 0 ? RecordNews.Better : RecordNews.First;
        }

        /// <summary>막은 기록을 낸다. 더 나으면 바꾼다 (저장은 부르는 쪽이 한다).</summary>
        public RecordNews OfferHold(string course, HoldRecord hold)
        {
            if (!hold.Exists || hold.Reach < 0 || hold.Reach > HoldRecord.FullReach) throw new ArgumentOutOfRangeException(nameof(hold));
            Course entry = FindOrAdd(course);
            HoldRecord before = entry.Hold;
            if (before.Exists && !hold.IsBetterThan(before)) return RecordNews.None;
            entry.Hold = hold;
            return before.Exists ? RecordNews.Better : RecordNews.First;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_courses));
        }

        // 다 읽고 확인한 뒤에만 옮긴다
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json);
            if (data == null || data.Courses == null) throw new FormatException("records 섹션에 코스의 목록이 없다");
            for (int i = 0; i < data.Courses.Count; i++)
            {
                Course course = data.Courses[i];
                course.Check();
                for (int j = 0; j < i; j++)
                {
                    if (data.Courses[j].Id == course.Id) throw new FormatException("같은 코스가 두 번 있다: " + course.Id);
                }
            }

            _courses.Clear();
            _courses.AddRange(data.Courses);
        }

        private Course Find(string id)
        {
            foreach (Course course in _courses)
            {
                if (course.Id == id) return course;
            }

            return null;
        }

        private Course FindOrAdd(string id)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("코스의 이름이 비어 있다", nameof(id));
            Course found = Find(id);
            if (found != null) return found;
            var added = new Course(id);
            _courses.Add(added);
            return added;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다.
        // JsonUtility 는 빠진 목록을 빈 목록으로 채운다. 쓸 수 없는 항목 하나를 처음 값으로 두면 키가 빠졌을 때 그것이 남아 걸린다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<Course> _courses = new List<Course> { new Course() };

            public Data()
            {
            }

            public Data(List<Course> courses)
            {
                _courses = courses;
            }

            public List<Course> Courses => _courses;
        }

        [Serializable]
        private sealed class Course
        {
            [SerializeField] private string _id;
            [SerializeField] private int _run = SaveFlag.Missing;
            [SerializeField] private int _hold = SaveFlag.Missing;
            [SerializeField] private int _reach = SaveFlag.Missing;

            public Course()
            {
            }

            public Course(string id)
            {
                _id = id;
                _run = 0;
                _hold = 0;
                _reach = 0;
            }

            public string Id => _id;

            public int Run
            {
                get => _run;
                set => _run = value;
            }

            public HoldRecord Hold
            {
                get => new HoldRecord(_hold, _reach);
                set
                {
                    _hold = value.Ticks;
                    _reach = value.Reach;
                }
            }

            public void Check()
            {
                if (string.IsNullOrEmpty(_id)) throw new FormatException("코스의 이름이 비어 있다");
                if (_run < 0 || _hold < 0 || _reach < 0 || _reach > HoldRecord.FullReach)
                {
                    throw new FormatException("쓸 수 없는 기록이다: " + _id + " = " + _run + ", " + _hold + ", " + _reach);
                }
            }
        }
    }
}
