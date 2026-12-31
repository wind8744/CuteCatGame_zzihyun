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
    /// 하던 판 하나가 저장 파일에 적히는 꼴 (MatchBook 과 DuoBook). 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 빠진 키를 알아보게 한다 (NightBook 과 같다).
    /// </summary>
    [Serializable]
    internal sealed class MatchData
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

        // S10 뒤에 더한 키. 없는 저장의 끝난 판은 밤을 옮기지 않은 것으로 본다: 결과에 "다음 시각" 대신 "다시" 와 "시계" 가 설 뿐이다.
        [SerializeField] private int _moved = SaveFlag.Missing;

        public MatchData()
        {
        }

        public MatchData(int hour, MatchState state, bool isHard, bool hasShot, bool hasMoved, IReadOnlyList<Footprint> prints)
        {
            _hour = hour;
            _prints = FootprintCode.Write(prints);
            _hard = SaveFlag.Write(isHard);
            _struck = SaveFlag.Write(hasShot);
            _moved = SaveFlag.Write(hasMoved);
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

        /// <summary>이 판으로 밤이 나아갔나. 적혀 있지 않은 저장이면 false 다.</summary>
        public bool ReadMoved() => _moved != SaveFlag.Missing && SaveFlag.Read(_moved, nameof(_moved));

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
