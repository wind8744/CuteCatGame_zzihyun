using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Progress
{
    /// <summary>
    /// 저장 섹션 `daily`: 오늘의 홀을 한 날, 그날의 가장 적은 타수, 몇 번 만에 처음 넣었는지 (허브 §9.2, §16.4). 날은 DailyCalendar 의 번호다.
    /// 날은 부르는 쪽이 준다 (시작한 날). 여기서는 시계를 보지 않으므로 시계를 어떻게 돌려도 적어 둔 날을 지우지 않는다. 저장도 부르는 쪽이 한다.
    /// </summary>
    public sealed class DailyDiary : ISaveable
    {
        public const string SectionId = "daily";
        public const int Version = 1;

        /// <summary>발자국으로 보이는 날 수.</summary>
        public const int CalendarDays = 28;

        /// <summary>적어 두는 날 수. 보이는 것보다 넉넉해서 시계를 앞으로 돌렸다 되돌려도 발자국이 비지 않는다.</summary>
        public const int MaxDays = CalendarDays * 3;

        /// <summary>적어 두는 가장 큰 판의 수.</summary>
        public const int MaxTries = 999;

        private readonly List<Entry> _days = new List<Entry>();

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public DailyDiary(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>그날 한 것. 하지 않은 날이면 false 다.</summary>
        public bool TryGet(int day, out DailyMark mark)
        {
            int index = Find(day);
            mark = index >= 0 ? _days[index].Mark : default;
            return index >= 0;
        }

        /// <summary>그날의 판을 하나 시작했다 (첫 톡). 이미 넣은 날이면 세지 않는다.</summary>
        public void CountTry(int day)
        {
            TryGet(day, out DailyMark mark);
            if (!mark.IsHoled) Put(day, new DailyMark(0, Math.Min(mark.Tries + 1, MaxTries)));
        }

        /// <summary>그날의 홀을 넣었다. 처음이거나 타수가 더 적으면 적고 true 다.</summary>
        public bool Offer(int day, int strokes)
        {
            if (strokes <= 0) throw new ArgumentOutOfRangeException(nameof(strokes), strokes, "친 것이 없다");
            TryGet(day, out DailyMark mark);
            int kept = Math.Min(strokes, HoleMark.MaxStrokes);
            if (mark.IsHoled && mark.BestStrokes <= kept) return false;
            Put(day, new DailyMark(kept, Math.Max(mark.Tries, 1)));
            return true;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_days));
        }

        // 다 읽고 확인한 뒤에만 옮긴다
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json);
            if (data == null || data.Days == null) throw new FormatException("daily 섹션에 날의 목록이 없다");
            int last = int.MinValue;
            foreach (Entry entry in data.Days)
            {
                entry.Check();
                if (entry.Day <= last) throw new FormatException("날짜의 차례가 어긋났다: " + entry.Day);
                last = entry.Day;
            }

            _days.Clear();
            _days.AddRange(data.Days);
        }

        private void Put(int day, DailyMark mark)
        {
            var entry = new Entry(day, mark);
            int index = Find(day);
            if (index >= 0)
            {
                _days[index] = entry;
                return;
            }

            // 날짜 차례로 끼워 넣는다
            int at = _days.Count;
            while (at > 0 && _days[at - 1].Day > day) at--;
            _days.Insert(at, entry);

            // 넘치면 방금 적은 날에서 가장 먼 날을 버린다: 앞날로 잘못 적힌 날들이 지금의 발자국을 밀어내지 못한다
            while (_days.Count > MaxDays)
            {
                bool isFirstFarther = day - _days[0].Day >= _days[_days.Count - 1].Day - day;
                _days.RemoveAt(isFirstFarther ? 0 : _days.Count - 1);
            }
        }

        private int Find(int day)
        {
            return _days.FindIndex(entry => entry.Day == day);
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다 (CourseProgress 와 같다).
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<Entry> _days = new List<Entry> { new Entry() };

            public Data()
            {
            }

            public Data(List<Entry> days)
            {
                _days = days;
            }

            public List<Entry> Days => _days;
        }

        [Serializable]
        private sealed class Entry
        {
            // 2000년 앞의 날은 음수라 -1 도 있는 날이다. 달력에 없는 수를 빠진 키의 표시로 쓴다.
            [SerializeField] private int _day = int.MinValue;
            [SerializeField] private int _strokes = SaveFlag.Missing;
            [SerializeField] private int _tries = SaveFlag.Missing;

            public Entry()
            {
            }

            public Entry(int day, DailyMark mark)
            {
                _day = day;
                _strokes = mark.BestStrokes;
                _tries = mark.Tries;
            }

            public int Day => _day;
            public DailyMark Mark => new DailyMark(_strokes, _tries);

            public void Check()
            {
                if (_day < DailyCalendar.DayOf(DateTime.MinValue) || _day > DailyCalendar.DayOf(DateTime.MaxValue)) throw new FormatException("달력에 없는 날이다: " + _day);
                if (_strokes < 0 || _strokes > HoleMark.MaxStrokes || _tries < 1 || _tries > MaxTries)
                {
                    throw new FormatException("쓸 수 없는 기록이다: " + _day + " = " + _strokes + ", " + _tries);
                }
            }
        }
    }
}
