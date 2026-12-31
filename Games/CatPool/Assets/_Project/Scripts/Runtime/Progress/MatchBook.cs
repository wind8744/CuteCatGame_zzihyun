using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 저장 섹션 `match`: 하던 판 하나 (허브 §17). 언제나 판 전체를 새로 적어서 앞의 판이 섞일 데가 없다. 공의 자리는 비트 그대로 적는다:
    /// 되살린 판의 지문이 같아야 상대가 똑같이 생각한다. 저장은 부르는 쪽이 한다.
    /// </summary>
    public sealed class MatchBook : ISaveable
    {
        public const string SectionId = "match";
        public const int Version = 1;

        private readonly List<Footprint> _prints = new List<Footprint>();

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 판을 되찾는다.</summary>
        public MatchBook(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>하던 판이 있다. 끝났지만 아직 결과를 다 보지 않은 판도 그렇다.</summary>
        public bool HasMatch => State != null;

        /// <summary>하던 판의 시각. 없으면 NightHours.None 이다.</summary>
        public int Hour { get; private set; }

        /// <summary>하던 판. 없으면 null 이다. 고치지 않는다.</summary>
        public MatchState State { get; private set; }

        /// <summary>이 판에서 내가 흰 공까지 뛰어나가며 남긴 발자국. 남긴 차례다.</summary>
        public IReadOnlyList<Footprint> Prints => _prints;

        /// <summary>상대가 진심인 판이다 (허브 §8.3).</summary>
        public bool IsHard { get; private set; }

        /// <summary>이 판에서 내가 한 샷이라도 쳤다.</summary>
        public bool HasShot { get; private set; }

        /// <summary>아직 끝나지 않은 판을 하고 있다.</summary>
        public bool IsUnfinished => HasMatch && State.Phase != MatchPhase.Over;

        /// <summary>새 판을 적는다. 앞의 판은 남지 않는다.</summary>
        public void Begin(int hour, PoolMatch match, bool isHard = false)
        {
            if (NightHours.IndexOf(hour) < 0) throw new ArgumentOutOfRangeException(nameof(hour), hour, "이 밤에 없는 시각이다");
            Clear();
            Hour = hour;
            IsHard = isHard;
            State = new MatchState(match.Balls.Count);
            match.WriteTo(State);
        }

        /// <summary>적고 있는 판이 나아갔다.</summary>
        public void Write(PoolMatch match)
        {
            if (State == null) throw new InvalidOperationException("적고 있는 판이 없다");
            match.WriteTo(State);
        }

        /// <summary>내가 한 번 쳤다. 그때 뛰어나간 길을 보탠다.</summary>
        public void AddPrints(IReadOnlyList<Footprint> prints)
        {
            HasShot = true;
            _prints.AddRange(prints);
            if (_prints.Count > FootprintCode.Most) _prints.RemoveRange(0, _prints.Count - FootprintCode.Most);
        }

        public void Clear()
        {
            Hour = NightHours.None;
            State = null;
            IsHard = false;
            HasShot = false;
            _prints.Clear();
        }

        // null 을 주면 앞의 섹션이 그대로 남는다. 판이 없는 것도 적는다.
        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(Hour, State, IsHard, HasShot, _prints));
        }

        public void RestoreState(int version, string json)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data == null) throw new FormatException("match 섹션이 비었다");
            int hour = data.ReadHour();
            MatchState state = hour == NightHours.None ? null : data.ReadState();
            List<Footprint> prints = data.ReadPrints();
            bool isHard = data.ReadHard();
            bool hasShot = data.ReadShot(prints.Count > 0);
            Hour = hour;
            State = state;
            IsHard = isHard;
            HasShot = hasShot;
            _prints.Clear();
            _prints.AddRange(prints);
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 빠진 키를 알아보게 한다 (NightBook 과 같다).
        [Serializable]
        private sealed class Data
        {
            private const int MissingNumber = int.MinValue;

            [SerializeField] private int _hour = MissingNumber;
            [SerializeField] private string _seed = string.Empty;
            [SerializeField] private int _phase = MissingNumber;
            [SerializeField] private int _shooter = MissingNumber;
            [SerializeField] private int _shots = MissingNumber;
            [SerializeField] private int _run = MissingNumber;
            [SerializeField] private int _winner = MissingNumber;
            [SerializeField] private int _lastScorer = MissingNumber;
            [SerializeField] private int[] _seats = Array.Empty<int>();
            [SerializeField] private int[] _scores = Array.Empty<int>();
            [SerializeField] private BallEntry[] _balls = Array.Empty<BallEntry>();
            [SerializeField] private int[] _prints = FootprintCode.Missing();

            // S5b 에 더한 키. 없는 저장은 진심이 아닌 판이고, 내가 쳤는지는 발자국으로 안다.
            [SerializeField] private int _hard = SaveFlag.Missing;
            [SerializeField] private int _struck = SaveFlag.Missing;

            public Data()
            {
            }

            public Data(int hour, MatchState state, bool isHard, bool hasShot, IReadOnlyList<Footprint> prints)
            {
                _hour = hour;
                _prints = FootprintCode.Write(prints);
                _hard = SaveFlag.Write(isHard);
                _struck = SaveFlag.Write(hasShot);
                if (state == null) return;
                _seed = state.Seed.ToString(CultureInfo.InvariantCulture);
                _phase = (int)state.Phase;
                _shooter = state.Shooter;
                _shots = state.ShotCount;
                _run = state.RunLength;
                _winner = state.Winner;
                _lastScorer = state.LastScorer;
                _seats = state.Seats;
                _scores = state.Scores;
                _balls = new BallEntry[state.IsOn.Length];
                for (int i = 0; i < _balls.Length; i++) _balls[i] = new BallEntry(state.IsOn[i], state.Xs[i], state.Ys[i]);
            }

            public int ReadHour()
            {
                return _hour == NightHours.None || NightHours.IndexOf(_hour) >= 0 ? _hour : throw new FormatException("이 밤에 없는 시각이다: " + _hour);
            }

            // 여기서는 글의 꼴만 본다. 그 시각의 당구대에서 나올 수 있는 판인가는 되살리는 쪽이 안다 (MatchState.Fits).
            public MatchState ReadState()
            {
                if (!ulong.TryParse(_seed, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed)) throw new FormatException("씨앗이 아니다: " + _seed);
                if (_phase == MissingNumber || _shooter == MissingNumber || _shots == MissingNumber || _run == MissingNumber || _winner == MissingNumber || _lastScorer == MissingNumber) throw new FormatException("match 섹션에 빠진 키가 있다");
                if (_seats?.Length != PoolMatch.Sides || _scores?.Length != PoolMatch.Sides || _balls == null || _balls.Length == 0) throw new FormatException("match 섹션의 자리, 점수, 공의 수가 맞지 않는다");
                var state = new MatchState(_balls.Length)
                {
                    Seed = seed,
                    Phase = (MatchPhase)_phase,
                    Shooter = _shooter,
                    ShotCount = _shots,
                    RunLength = _run,
                    Winner = _winner,
                    LastScorer = _lastScorer,
                };
                _seats.CopyTo(state.Seats, 0);
                _scores.CopyTo(state.Scores, 0);
                for (int i = 0; i < _balls.Length; i++) _balls[i].Read(out state.IsOn[i], out state.Xs[i], out state.Ys[i]);
                return state;
            }

            public List<Footprint> ReadPrints() => FootprintCode.ReadOrEmpty(_prints);

            public bool ReadHard() => _hard != SaveFlag.Missing && SaveFlag.Read(_hard, nameof(_hard));

            public bool ReadShot(bool usual) => _struck == SaveFlag.Missing ? usual : SaveFlag.Read(_struck, nameof(_struck));
        }

        // 자리는 double 의 비트다. 글로 적은 소수는 마지막 자리가 달라질 수 있다.
        [Serializable]
        private sealed class BallEntry
        {
            // −0 의 비트다. 공의 자리로는 나오지 않는다.
            private const long MissingBits = long.MinValue;

            [SerializeField] private int _on = SaveFlag.Missing;
            [SerializeField] private long _x = MissingBits;
            [SerializeField] private long _y = MissingBits;

            public BallEntry()
            {
            }

            public BallEntry(bool isOn, double x, double y)
            {
                _on = SaveFlag.Write(isOn);
                _x = BitConverter.DoubleToInt64Bits(x);
                _y = BitConverter.DoubleToInt64Bits(y);
            }

            public void Read(out bool isOn, out double x, out double y)
            {
                if (_x == MissingBits || _y == MissingBits) throw new FormatException("공의 자리가 없다");
                isOn = SaveFlag.Read(_on, nameof(_on));
                x = BitConverter.Int64BitsToDouble(_x);
                y = BitConverter.Int64BitsToDouble(_y);
            }
        }
    }
}
