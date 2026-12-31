using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 저장 섹션 `night`: 하룻밤이 어디까지 갔나 (허브 §8.2, §17). 지금 시각은 적지 않는다: 이기지도 두고 가지도 않은 첫 시각이다.
    /// 저장은 부르는 쪽이 한다.
    /// </summary>
    public sealed class NightBook : ISaveable
    {
        public const string SectionId = "night";
        public const int Version = 1;

        /// <summary>같은 시각에서 이만큼 이어 지면 두고 갈 수 있다.</summary>
        public const int LossesToSkip = 3;

        private readonly HourMark[] _marks = new HourMark[NightHours.Count];
        private readonly List<Footprint> _prints = new List<Footprint>();

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 되찾는다.</summary>
        public NightBook(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>벽시계가 가리키는 시각. 열 판이 다 지나갔으면 NightHours.None 이고 그때가 7시다.</summary>
        public int Now
        {
            get
            {
                int index = Array.FindIndex(_marks, mark => !mark.IsPassed);
                return index >= 0 ? NightHours.At(index) : NightHours.None;
            }
        }

        /// <summary>다음 판을 먼저 칠 편: 지난 판을 진 쪽 (허브 §6). 첫 판은 나다.</summary>
        public int First { get; private set; }

        /// <summary>그 판을 먼저 칠 편. 진심의 9시는 늘 나다: 칸이 넷뿐이라 먼저 치는 쪽이 크게 유리하다 (허브 §8.3).</summary>
        public int FirstOf(int hour, bool isHard) => isHard && hour == NightHours.First ? 0 : First;

        public bool IsEndingSeen { get; private set; }

        /// <summary>마지막으로 끝낸 6시 판에서 내가 남긴 발자국. 남긴 차례다. 엔딩의 천에 그린다 (허브 §10.2).</summary>
        public IReadOnlyList<Footprint> Prints => _prints;

        /// <summary>지금 시각을 두고 갈 수 있나.</summary>
        public bool CanSkip => Now != NightHours.None && MarkOf(Now).Losses >= LossesToSkip;

        /// <summary>밤이 그 시각에 닿았나: 지금이거나 이미 지났다.</summary>
        public bool HasReached(int hour) => hour == Now || MarkOf(hour).IsPassed;

        public HourMark MarkOf(int hour) => _marks[IndexOf(hour)];

        /// <summary>그 시각의 판이 끝났다.</summary>
        /// <param name="prints">그 판에서 내가 남긴 발자국.</param>
        public void Finish(int hour, bool isWon, IReadOnlyList<Footprint> prints)
        {
            int index = IndexOf(hour);
            if (isWon) _marks[index] = new HourMark(true, false, _marks[index].IsHardWon, 0);
            else AddLoss(index);
            First = isWon ? 1 : 0;
            if (hour != NightHours.Last) return;
            _prints.Clear();
            _prints.AddRange(prints);
        }

        /// <summary>
        /// 내가 한 샷이라도 친 그 시각의 판을 끝내지 않고 접었다. 진 것으로 세어 두고 갈 길이 열린다. 진 판이 아니니 다음에 누가 먼저 치는지는 그대로다.
        /// </summary>
        /// <param name="prints">그 판에서 내가 남긴 발자국. 끝낸 6시 판이 하나도 없는 사람의 엔딩에 쓴다.</param>
        public void Abandon(int hour, IReadOnlyList<Footprint> prints)
        {
            AddLoss(IndexOf(hour));
            if (hour == NightHours.Last && _prints.Count == 0) _prints.AddRange(prints);
        }

        /// <summary>진심인 상대와의 판이 끝났다. 밤의 이김과 연패는 그대로고, 다음에 먼저 칠 편은 여느 판과 같이 정한다.</summary>
        public void FinishHard(int hour, bool isWon)
        {
            int index = IndexOf(hour);
            HourMark mark = _marks[index];
            _marks[index] = new HourMark(mark.IsWon, mark.IsSkipped, mark.IsHardWon || isWon, mark.Losses);
            First = isWon ? 1 : 0;
        }

        /// <summary>지금 시각을 빈 동그라미로 두고 다음 시간으로 간다. 아직 그럴 수 없으면 false 다.</summary>
        public bool Skip()
        {
            if (!CanSkip) return false;
            int index = IndexOf(Now);
            _marks[index] = new HourMark(false, true, _marks[index].IsHardWon, _marks[index].Losses);
            return true;
        }

        public void SeeEnding()
        {
            IsEndingSeen = true;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(_marks, First, IsEndingSeen, _prints));
        }

        // 다 읽고 확인한 뒤에만 옮긴다. 발자국은 엔딩의 그림일 뿐이라 못 쓸 값이면 그것만 비우고 밤은 살린다.
        public void RestoreState(int version, string json)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data == null) throw new FormatException("night 섹션이 비었다");
            HourMark[] marks = data.ReadMarks();
            bool isEndingSeen = data.ReadEnding();
            int first = data.ReadFirst();
            List<Footprint> prints = data.ReadPrints();
            marks.CopyTo(_marks, 0);
            First = first;
            IsEndingSeen = isEndingSeen;
            _prints.Clear();
            _prints.AddRange(prints);
        }

        private void AddLoss(int index)
        {
            HourMark mark = _marks[index];
            _marks[index] = new HourMark(mark.IsWon, mark.IsSkipped, mark.IsHardWon, Math.Min(mark.Losses + 1, HourMark.MostLosses));
        }

        private static int IndexOf(int hour)
        {
            int index = NightHours.IndexOf(hour);
            return index >= 0 ? index : throw new ArgumentOutOfRangeException(nameof(hour), hour, "이 밤에 없는 시각이다");
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 빠진 키를 알아보게 한다: JsonUtility 는 빠진 키를 알리지 않는다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<Entry> _hours = new List<Entry> { new Entry() };
            [SerializeField] private int _first = SaveFlag.Missing;
            [SerializeField] private int _ending = SaveFlag.Missing;
            [SerializeField] private int[] _prints = FootprintCode.Missing();

            public Data()
            {
            }

            public Data(HourMark[] marks, int first, bool isEndingSeen, IReadOnlyList<Footprint> prints)
            {
                _hours = new List<Entry>();
                for (int i = 0; i < marks.Length; i++)
                {
                    if (!marks[i].Equals(default)) _hours.Add(new Entry(NightHours.At(i), marks[i]));
                }

                _first = first;
                _ending = SaveFlag.Write(isEndingSeen);
                _prints = FootprintCode.Write(prints);
            }

            public HourMark[] ReadMarks()
            {
                if (_hours == null) throw new FormatException("night 섹션에 시각의 목록이 없다");
                var marks = new HourMark[NightHours.Count];
                foreach (Entry entry in _hours)
                {
                    int index = NightHours.IndexOf(entry.Hour);
                    if (index < 0 || !marks[index].Equals(default)) throw new FormatException("이 밤에 없거나 두 번 적힌 시각이다: " + entry.Hour);
                    marks[index] = entry.Read();
                }

                return marks;
            }

            public int ReadFirst()
            {
                return _first >= 0 && _first < PoolMatch.Sides ? _first : throw new FormatException("먼저 칠 편이 아니다: " + _first);
            }

            public bool ReadEnding() => SaveFlag.Read(_ending, nameof(_ending));

            public List<Footprint> ReadPrints() => FootprintCode.ReadOrEmpty(_prints);
        }

        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private int _hour = SaveFlag.Missing;
            [SerializeField] private int _won = SaveFlag.Missing;
            [SerializeField] private int _skipped = SaveFlag.Missing;
            [SerializeField] private int _hard = SaveFlag.Missing;
            [SerializeField] private int _losses = SaveFlag.Missing;

            public Entry()
            {
            }

            public Entry(int hour, HourMark mark)
            {
                _hour = hour;
                _won = SaveFlag.Write(mark.IsWon);
                _skipped = SaveFlag.Write(mark.IsSkipped);
                _hard = SaveFlag.Write(mark.IsHardWon);
                _losses = mark.Losses;
            }

            public int Hour => _hour;

            public HourMark Read()
            {
                var mark = new HourMark(SaveFlag.Read(_won, nameof(_won)), SaveFlag.Read(_skipped, nameof(_skipped)), SaveFlag.Read(_hard, nameof(_hard)), _losses);
                if (_losses < 0 || _losses > HourMark.MostLosses || (mark.IsWon && mark.IsSkipped)) throw new FormatException("쓸 수 없는 시각의 기록이다: " + _hour);
                return mark;
            }
        }
    }
}
