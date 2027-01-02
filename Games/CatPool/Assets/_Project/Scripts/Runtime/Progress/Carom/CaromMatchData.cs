using System;
using System.Globalization;
using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 옆 당구대에서 하던 판 하나가 저장 파일에 적히는 꼴. 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 빠진 키를 알아보게 한다 (MatchData 와 같다).
    /// 잡힌 공은 적지 않는다: 자리와 공에서 다시 셈한다.
    /// </summary>
    [Serializable]
    internal sealed class CaromMatchData
    {
        private const int MissingNumber = int.MinValue;

        // 하던 판이 없다, 또는 둘이서라 상대의 칸이 없다
        private const int None = -1;

        // −0 의 비트다. 공의 자리로는 나오지 않는다.
        private const long MissingBits = long.MinValue;

        [SerializeField] private int _game = MissingNumber;
        [SerializeField] private int _rival = MissingNumber;
        [SerializeField] private int _step = MissingNumber;
        [SerializeField] private int[] _targets = Array.Empty<int>();
        [SerializeField] private int _cushions = MissingNumber;
        [SerializeField] private int _newBead = SaveFlag.Missing;
        [SerializeField] private string _seed = string.Empty;
        [SerializeField] private int _phase = MissingNumber;
        [SerializeField] private int _shooter = MissingNumber;
        [SerializeField] private int _shots = MissingNumber;
        [SerializeField] private int _run = MissingNumber;
        [SerializeField] private int _winner = MissingNumber;
        [SerializeField] private int[] _seats = Array.Empty<int>();
        [SerializeField] private int[] _scores = Array.Empty<int>();

        // 자리는 double 의 비트다. 글로 적은 소수는 마지막 자리가 달라질 수 있다.
        [SerializeField] private long[] _xs = Array.Empty<long>();
        [SerializeField] private long[] _ys = Array.Empty<long>();

        public CaromMatchData()
        {
        }

        /// <param name="going">하던 판. 없으면 null 이고, 없다는 것도 적는다.</param>
        public CaromMatchData(CaromGoing going)
        {
            if (going == null)
            {
                _game = None;
                return;
            }

            _game = (int)going.Deal.Game;
            _rival = going.IsDuo ? None : going.Cell.Rival;
            _step = going.IsDuo ? None : going.Cell.Step;
            _targets = new[] { going.Deal.Target0, going.Deal.Target1 };
            _cushions = going.Deal.Cushions;
            _newBead = SaveFlag.Write(going.IsBeadNew);
            CaromState state = going.State;
            _seed = state.Seed.ToString(CultureInfo.InvariantCulture);
            _phase = (int)state.Phase;
            _shooter = state.Shooter;
            _shots = state.ShotCount;
            _run = state.RunLength;
            _winner = state.Winner;
            _seats = state.Seats;
            _scores = state.Scores;
            _xs = Array.ConvertAll(state.Xs, BitConverter.DoubleToInt64Bits);
            _ys = Array.ConvertAll(state.Ys, BitConverter.DoubleToInt64Bits);
        }

        /// <summary>적힌 판. 없다고 적혀 있으면 null 이다. 글의 꼴과 칸만 본다: 그 당구대에서 나올 수 있는 판인가는 되살리는 쪽이 안다 (CaromState.Fits).</summary>
        /// <param name="isDuo">둘이서 하던 판의 자리인가.</param>
        public CaromGoing Read(bool isDuo)
        {
            if (_game == None) return null;
            if (_game != (int)CaromGame.Four && _game != (int)CaromGame.Three) throw new FormatException("없는 놀이다: " + _game);
            var game = (CaromGame)_game;
            if (_targets?.Length != CaromMatch.Sides || !CaromDeal.IsTarget(_targets[0]) || !CaromDeal.IsTarget(_targets[1])) throw new FormatException("없는 목표다");
            if (!CaromDeal.IsCushions(_cushions)) throw new FormatException("없는 쿠션 수다: " + _cushions);
            var deal = new CaromDeal(game, _targets[0], _targets[1], _cushions);
            CaromState state = ReadState();
            if (isDuo) return _rival == None && _step == None ? new CaromGoing(deal, state) : throw new FormatException("둘이서 하던 판에 상대의 칸이 있다");
            if (_rival < 0 || _rival >= CaromCell.Rivals || _step < 0 || _step >= CaromRival.Steps) throw new FormatException("없는 칸이다: " + _rival + ", " + _step);
            return new CaromGoing(new CaromCell(game, _rival, _step), deal, state) { IsBeadNew = SaveFlag.Read(_newBead, nameof(_newBead)) };
        }

        private CaromState ReadState()
        {
            if (!ulong.TryParse(_seed, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed)) throw new FormatException("씨앗이 아니다: " + _seed);
            if (_phase == MissingNumber || _shooter == MissingNumber || _shots == MissingNumber || _run == MissingNumber || _winner == MissingNumber) throw new FormatException("하던 판에 빠진 키가 있다");
            if (_seats?.Length != CaromMatch.Sides || _scores?.Length != CaromMatch.Sides || _xs == null || _xs.Length == 0 || _ys?.Length != _xs.Length) throw new FormatException("하던 판의 자리, 점수, 공의 수가 맞지 않는다");
            if (Array.IndexOf(_xs, MissingBits) >= 0 || Array.IndexOf(_ys, MissingBits) >= 0) throw new FormatException("공의 자리가 없다");
            var state = new CaromState(_xs.Length)
            {
                Seed = seed,
                Phase = (CaromPhase)_phase,
                Shooter = _shooter,
                ShotCount = _shots,
                RunLength = _run,
                Winner = _winner,
            };
            _seats.CopyTo(state.Seats, 0);
            _scores.CopyTo(state.Scores, 0);
            for (int i = 0; i < _xs.Length; i++)
            {
                state.Xs[i] = BitConverter.Int64BitsToDouble(_xs[i]);
                state.Ys[i] = BitConverter.Int64BitsToDouble(_ys[i]);
            }

            return state;
        }
    }
}
