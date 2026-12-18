using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Progress
{
    /// <summary>
    /// 저장 섹션 `daily`: 오늘의 골목을 한 날과 그날의 가장 좋은 결과 (허브 §11.2).
    /// 날짜는 부르는 쪽이 준다. 여기서는 시계를 보지 않으므로 시계를 어떻게 돌려도 적어 둔 날을 지우지 않는다.
    /// </summary>
    public sealed class DailyDiary : ISaveable
    {
        public const string SectionId = "daily";
        public const int Version = 1;

        /// <summary>달력이 보이는 날 수.</summary>
        public const int CalendarDays = 28;

        /// <summary>적어 두는 날 수. 달력보다 넉넉해서 시계를 앞으로 돌렸다 되돌려도 달력이 비지 않는다.</summary>
        public const int MaxDays = CalendarDays * 3;

        private readonly List<Entry> _days = new List<Entry>();

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public DailyDiary(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>이긴 날이 하루라도 적혀 있는가.</summary>
        public bool HasWin => _days.Exists(entry => entry.Result.IsWon);

        public bool TryGet(CalendarDay day, out DailyResult result)
        {
            int index = Find(day.Key);
            result = index >= 0 ? _days[index].Result : default;
            return index >= 0;
        }

        /// <summary>그날의 결과를 낸다. 처음이거나 더 나으면 적고 참이다 (저장은 부르는 쪽이 한다).</summary>
        public bool Offer(CalendarDay day, DailyResult result)
        {
            if (day.IsNone) throw new ArgumentException("날짜가 없다", nameof(day));
            if (string.IsNullOrEmpty(result.Course)) throw new ArgumentException("코스가 없다", nameof(result));
            int index = Find(day.Key);
            if (index >= 0)
            {
                if (!result.IsBetterThan(_days[index].Result)) return false;
                _days[index] = new Entry(day.Key, result);
                return true;
            }

            // 날짜 차례로 끼워 넣는다
            int at = _days.Count;
            while (at > 0 && _days[at - 1].Day > day.Key) at--;
            _days.Insert(at, new Entry(day.Key, result));
            Trim(day.Key);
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
            int last = 0;
            foreach (Entry entry in data.Days)
            {
                entry.Check();
                if (entry.Day <= last) throw new FormatException("날짜의 차례가 어긋났다: " + entry.Day);
                last = entry.Day;
            }

            _days.Clear();
            _days.AddRange(data.Days);
        }

        // 넘치면 방금 적은 날에서 가장 먼 날을 버린다: 앞날로 잘못 적힌 날들이 지금의 달력을 밀어내지 못한다
        private void Trim(int kept)
        {
            CalendarDay.TryParse(kept, out CalendarDay now);
            while (_days.Count > MaxDays)
            {
                int first = Distance(_days[0].Day, now);
                int last = Distance(_days[_days.Count - 1].Day, now);
                _days.RemoveAt(first >= last ? 0 : _days.Count - 1);
            }
        }

        private static int Distance(int key, CalendarDay from)
        {
            CalendarDay.TryParse(key, out CalendarDay day);
            return Math.Abs(day.Number - from.Number);
        }

        private int Find(int key)
        {
            return _days.FindIndex(entry => entry.Day == key);
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다.
        // JsonUtility 는 빠진 목록을 빈 목록으로 채운다. 쓸 수 없는 항목 하나를 처음 값으로 두면 키가 빠졌을 때 그것이 남아 걸린다.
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
            [SerializeField] private int _day;
            [SerializeField] private string _course;
            [SerializeField] private int _won = SaveFlag.Missing;
            [SerializeField] private int _run = SaveFlag.Missing;
            [SerializeField] private int _reach = SaveFlag.Missing;

            public Entry()
            {
            }

            public Entry(int day, DailyResult result)
            {
                _day = day;
                _course = result.Course;
                _won = SaveFlag.Write(result.IsWon);
                _run = result.Ticks;
                _reach = result.Reach;
            }

            public int Day => _day;
            public DailyResult Result => new DailyResult(_course, SaveFlag.Read(_won, nameof(_won)), _run, _reach);

            public void Check()
            {
                if (!CalendarDay.TryParse(_day, out _)) throw new FormatException("달력에 없는 날이다: " + _day);
                if (string.IsNullOrEmpty(_course)) throw new FormatException("코스의 이름이 비어 있다: " + _day);
                SaveFlag.Read(_won, nameof(_won));
                if (_run < 0 || _reach < 0 || _reach > HoldRecord.FullReach) throw new FormatException("쓸 수 없는 기록이다: " + _day + " = " + _run + ", " + _reach);
            }
        }
    }
}
