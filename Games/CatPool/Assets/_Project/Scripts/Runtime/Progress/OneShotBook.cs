using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 저장 섹션 `oneshot`: 한 수 서른여섯과 오늘의 한 수에서 한 것 (허브 §9, §17). 날은 2000-01-01 이 0 인 번호이고 부르는 쪽이 준다:
    /// 여기서는 시계를 보지 않으므로 시계를 돌려도 적어 둔 날을 지우지 않는다. 저장도 부르는 쪽이 한다.
    /// </summary>
    public sealed class OneShotBook : ISaveable
    {
        public const string SectionId = "oneshot";
        public const int Version = 1;
        public const int ProblemCount = OneShot.BookCount;

        /// <summary>적어 두는 날 수 (달력에 보이는 넉 주의 세 배).</summary>
        public const int MostDays = 84;

        // 문제는 1번부터, 날은 그 번호로 찾는다. 날의 차례로 늘어서 있다.
        private readonly SortedDictionary<int, OneShotMark> _problems = new SortedDictionary<int, OneShotMark>();
        private readonly SortedDictionary<int, OneShotMark> _days = new SortedDictionary<int, OneShotMark>();

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 되찾는다.</summary>
        public OneShotBook(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>푼 문제의 수. 오늘의 한 수는 들지 않는다.</summary>
        public int SolvedCount
        {
            get
            {
                int count = 0;
                foreach (OneShotMark mark in _problems.Values)
                {
                    if (mark.IsSolved) count++;
                }

                return count;
            }
        }

        /// <summary>1–36 번 문제에서 한 것.</summary>
        public OneShotMark MarkOf(int problem) => Find(_problems, CheckProblem(problem));

        public OneShotMark MarkOfDay(int day) => Find(_days, day);

        public void Try(int problem) => _problems[CheckProblem(problem)] = MarkOf(problem).Tried();

        public void Solve(int problem) => _problems[CheckProblem(problem)] = MarkOf(problem).Solved();

        public void TryDay(int day) => PutDay(day, MarkOfDay(day).Tried());

        public void SolveDay(int day) => PutDay(day, MarkOfDay(day).Solved());

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_problems, _days));
        }

        // 다 읽고 확인한 뒤에만 옮긴다
        public void RestoreState(int version, string json)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data == null) throw new FormatException("oneshot 섹션이 비었다");
            List<KeyValuePair<int, OneShotMark>> problems = data.ReadProblems();
            List<KeyValuePair<int, OneShotMark>> days = data.ReadDays();
            Fill(_problems, problems);
            Fill(_days, days);
        }

        // 넘치면 방금 적은 날에서 가장 먼 날을 버린다: 앞날로 잘못 적힌 날들이 지금의 기록을 밀어내지 못한다
        private void PutDay(int day, OneShotMark mark)
        {
            _days[day] = mark;
            if (_days.Count <= MostDays) return;
            int farthest = day;
            foreach (int kept in _days.Keys)
            {
                if (Math.Abs((long)kept - day) > Math.Abs((long)farthest - day)) farthest = kept;
            }

            _days.Remove(farthest);
        }

        private static OneShotMark Find(SortedDictionary<int, OneShotMark> marks, int number)
        {
            return marks.TryGetValue(number, out OneShotMark mark) ? mark : default;
        }

        private static void Fill(SortedDictionary<int, OneShotMark> marks, List<KeyValuePair<int, OneShotMark>> read)
        {
            marks.Clear();
            foreach (KeyValuePair<int, OneShotMark> pair in read) marks.Add(pair.Key, pair.Value);
        }

        private static int CheckProblem(int problem)
        {
            return IsProblem(problem) ? problem : throw new ArgumentOutOfRangeException(nameof(problem), problem, "없는 문제다");
        }

        private static bool IsProblem(int number) => number >= 1 && number <= ProblemCount;

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 빠진 키를 알아보게 한다 (NightBook 과 같다).
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<Entry> _problems = new List<Entry> { new Entry() };
            [SerializeField] private List<Entry> _days = new List<Entry> { new Entry() };

            public Data()
            {
            }

            public Data(SortedDictionary<int, OneShotMark> problems, SortedDictionary<int, OneShotMark> days)
            {
                _problems = Write(problems);
                _days = Write(days);
            }

            public List<KeyValuePair<int, OneShotMark>> ReadProblems()
            {
                List<KeyValuePair<int, OneShotMark>> read = Read(_problems);
                if (read.Exists(pair => !IsProblem(pair.Key))) throw new FormatException("없는 문제가 적혀 있다");
                return read;
            }

            public List<KeyValuePair<int, OneShotMark>> ReadDays()
            {
                List<KeyValuePair<int, OneShotMark>> read = Read(_days);
                if (read.Count > MostDays) throw new FormatException("날이 너무 많다: " + read.Count);
                return read;
            }

            private static List<Entry> Write(SortedDictionary<int, OneShotMark> marks)
            {
                var entries = new List<Entry>(marks.Count);
                foreach (KeyValuePair<int, OneShotMark> pair in marks) entries.Add(new Entry(pair.Key, pair.Value));
                return entries;
            }

            private static List<KeyValuePair<int, OneShotMark>> Read(List<Entry> entries)
            {
                if (entries == null) throw new FormatException("oneshot 섹션에 목록이 없다");
                var read = new List<KeyValuePair<int, OneShotMark>>(entries.Count);
                foreach (Entry entry in entries)
                {
                    if (read.Count > 0 && entry.Number <= read[read.Count - 1].Key) throw new FormatException("번호의 차례가 어긋났다: " + entry.Number);
                    read.Add(new KeyValuePair<int, OneShotMark>(entry.Number, entry.Read()));
                }

                return read;
            }
        }

        [Serializable]
        private sealed class Entry
        {
            // 2000년 앞의 날은 음수라 -1 도 있는 날이다. 달력에 없는 수를 빠진 키의 표시로 쓴다.
            private const int MissingNumber = int.MinValue;

            [SerializeField] private int _number = MissingNumber;
            [SerializeField] private int _solved = SaveFlag.Missing;
            [SerializeField] private int _tries = SaveFlag.Missing;

            public Entry()
            {
            }

            public Entry(int number, OneShotMark mark)
            {
                _number = number;
                _solved = SaveFlag.Write(mark.IsSolved);
                _tries = mark.Tries;
            }

            public int Number => _number;

            public OneShotMark Read()
            {
                if (_number == MissingNumber || _tries < 1 || _tries > OneShotMark.MostTries) throw new FormatException("쓸 수 없는 문제의 기록이다: " + _number);
                return new OneShotMark(SaveFlag.Read(_solved, nameof(_solved)), _tries);
            }
        }
    }
}
