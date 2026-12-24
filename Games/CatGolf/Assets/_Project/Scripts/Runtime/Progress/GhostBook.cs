using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Progress
{
    /// <summary>
    /// 저장 섹션 `ghosts`: 홀마다 가장 좋았던 판의 입력과 그때 배치와 수치의 해시(HoleAsset.Stamp) (허브 §9.2 의 어제의 나, §16.3).
    /// 해시가 지금과 다른 기록은 없는 것으로 친다. 다시 굴린 결과가 다른 기록은 부르는 쪽이 Discard 로 버린다. 저장은 부르는 쪽이 한다.
    /// </summary>
    public sealed class GhostBook : ISaveable
    {
        public const string SectionId = "ghosts";
        public const int Version = 1;

        /// <summary>이보다 긴 판은 적지 않는다. 헤맨 판을 따라 굴리는 것은 재미가 없고 저장만 커진다.</summary>
        public const int MaxTaps = 64;

        private readonly Ghost[] _ghosts = new Ghost[ProgressRules.HoleCount];

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public GhostBook(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>그 홀의 가장 좋았던 판. 없거나 배치나 수치가 그때와 다르면 null 이다.</summary>
        public IReadOnlyList<StrokeRecord> Find(int number, string stamp)
        {
            Ghost ghost = _ghosts[IndexOf(number)];
            return ghost != null && ghost.Stamp == stamp ? ghost.Records : null;
        }

        /// <summary>넣은 판을 낸다. 쓸 기록이 없거나 타수가 더 적으면 적고 true 다.</summary>
        public bool Offer(int number, string stamp, IReadOnlyList<StrokeRecord> records)
        {
            if (string.IsNullOrEmpty(stamp)) throw new ArgumentException("홀의 해시가 비어 있다", nameof(stamp));
            if (records.Count == 0) throw new ArgumentException("친 것이 없는 판이다", nameof(records));
            if (records.Count > MaxTaps) return false;
            IReadOnlyList<StrokeRecord> before = Find(number, stamp);
            if (before != null && before.Count <= records.Count) return false;

            // 세션의 목록은 다시 하기가 비운다
            var kept = new StrokeRecord[records.Count];
            for (int i = 0; i < kept.Length; i++) kept[i] = records[i];
            _ghosts[IndexOf(number)] = new Ghost(stamp, kept);
            return true;
        }

        /// <summary>다시 굴릴 수 없는 기록을 버린다.</summary>
        public void Discard(int number)
        {
            _ghosts[IndexOf(number)] = null;
        }

        public string CaptureState()
        {
            var entries = new List<Entry>();
            for (int i = 0; i < _ghosts.Length; i++)
            {
                if (_ghosts[i] != null) entries.Add(new Entry(HoleNumbers.First + i, _ghosts[i]));
            }

            return JsonUtility.ToJson(new Data(entries));
        }

        // 다 읽고 확인한 뒤에만 옮긴다
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json);
            if (data == null || data.Holes == null) throw new FormatException("ghosts 섹션에 홀의 목록이 없다");
            var ghosts = new Ghost[_ghosts.Length];
            int before = 0;
            foreach (Entry entry in data.Holes)
            {
                if (!ProgressRules.IsValid(entry.Number) || entry.Number <= before) throw new FormatException("홀의 번호가 없거나 차례가 어긋났다: " + entry.Number);
                before = entry.Number;
                ghosts[IndexOf(entry.Number)] = entry.ToGhost();
            }

            Array.Copy(ghosts, _ghosts, ghosts.Length);
        }

        private static int IndexOf(int number)
        {
            if (!ProgressRules.IsValid(number)) throw new ArgumentOutOfRangeException(nameof(number), number, "없는 홀이다");
            return number - HoleNumbers.First;
        }

        private sealed class Ghost
        {
            public Ghost(string stamp, StrokeRecord[] records)
            {
                Stamp = stamp;
                Records = records;
            }

            public string Stamp { get; }
            public StrokeRecord[] Records { get; }
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다 (CourseProgress 와 같다).
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<Entry> _holes = new List<Entry> { new Entry() };

            public Data()
            {
            }

            public Data(List<Entry> holes)
            {
                _holes = holes;
            }

            public List<Entry> Holes => _holes;
        }

        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private int _hole = SaveFlag.Missing;
            [SerializeField] private string _stamp;
            [SerializeField] private List<Tap> _taps = new List<Tap> { new Tap() };

            public Entry()
            {
            }

            public Entry(int number, Ghost ghost)
            {
                _hole = number;
                _stamp = ghost.Stamp;
                _taps = new List<Tap>();
                foreach (StrokeRecord record in ghost.Records) _taps.Add(new Tap(record));
            }

            public int Number => _hole;

            public Ghost ToGhost()
            {
                if (string.IsNullOrEmpty(_stamp)) throw new FormatException("홀의 해시가 비어 있다: 홀 " + _hole);
                if (_taps == null || _taps.Count == 0 || _taps.Count > MaxTaps) throw new FormatException("쓸 수 없는 톡의 수다: 홀 " + _hole);
                return new Ghost(_stamp, _taps.ConvertAll(tap => tap.ToRecord()).ToArray());
            }
        }

        [Serializable]
        private sealed class Tap
        {
            [SerializeField] private int _direction = SaveFlag.Missing;
            [SerializeField] private int _range = SaveFlag.Missing;
            [SerializeField] private int _pounce = SaveFlag.Missing;
            [SerializeField] private int _tick = SaveFlag.Missing;
            [SerializeField] private int _toward = SaveFlag.Missing;

            public Tap()
            {
            }

            public Tap(StrokeRecord record)
            {
                _direction = record.Shot.DirectionStep;
                _range = record.Shot.RangeStep;
                _pounce = (int)record.Pounce.Kind;
                _tick = record.PounceTick;
                _toward = record.Pounce.DirectionStep;
            }

            public StrokeRecord ToRecord()
            {
                if (_tick < 0) throw new FormatException("쓸 수 없는 틱이다: " + _tick);
                return new StrokeRecord(new ShotInput(ToStep(_direction), ToStep(_range)), _tick, ToPounce());
            }

            private PounceInput ToPounce()
            {
                ushort toward = ToStep(_toward);
                switch ((PounceKind)_pounce)
                {
                    case PounceKind.None: return default;
                    case PounceKind.Catch: return PounceInput.Catch;
                    case PounceKind.Bat: return PounceInput.Bat(toward);
                    default: throw new FormatException("모르는 덮치기다: " + _pounce);
                }
            }

            private static ushort ToStep(int value)
            {
                if (value < ushort.MinValue || value > ushort.MaxValue) throw new FormatException("쓸 수 없는 눈금이다: " + value);
                return (ushort)value;
            }
        }
    }
}
