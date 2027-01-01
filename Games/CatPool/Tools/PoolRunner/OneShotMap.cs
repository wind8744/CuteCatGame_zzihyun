using System;
using System.Collections.Generic;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 답의 지도 (허브 §9): 한 배치에서 자리마다 각도 0.4도와 세기 14칸을 굴려 손으로 되는 답을 찾는다. 손으로 되는 답은 이웃한 세 각도가 모두 풀리므로
    /// 각도를 셋에 하나만 먼저 굴리고 풀린 칸의 둘레만 마저 굴려도 빠뜨리는 것이 없다.
    /// </summary>
    internal sealed class OneShotMap
    {
        public const int Turns = 900;
        public const int Pushes = 14;
        private const int Stride = 3;

        /// <summary>자리 하나에서 먼저 굴리는 성긴 칸의 수.</summary>
        public const int Coarse = Turns / Stride * Pushes;
        private const double ToRadians = Math.PI / 180.0;
        private const double DegreesPerTurn = 360.0 / Turns;

        private readonly OneShot _problem;
        private readonly PoolTuning _tuning;
        private readonly PoolMatch _match;
        private readonly sbyte[] _known = new sbyte[Turns * (Pushes + 1)];
        private MatchState _laid;
        private bool _hasMyCat;

        public OneShotMap(OneShot problem, PoolTuning tuning, PoolTable table)
        {
            _problem = problem;
            _tuning = tuning;
            _match = new PoolMatch(problem.ToSetup(tuning, table));
        }

        /// <summary>성긴 칸에서 풀린 수. 본 자리를 모두 더한 것이다.</summary>
        public int Solved { get; private set; }

        /// <summary>글에 적는 자릿수로 자른 방향. 사인과 코사인이 달라도 문제는 같다.</summary>
        public static double DirectionX(int turn) => Math.Round(Math.Cos(turn * DegreesPerTurn * ToRadians), 5);

        public static double DirectionY(int turn) => Math.Round(Math.Sin(turn * DegreesPerTurn * ToRadians), 5);

        public static double Power(int push) => Math.Round(push / (double)Pushes, 3);

        /// <summary>그 자리에서 손으로 되는 답을 found 에 더한다. seat 가 NoSeat 면 내 고양이가 없는 판이다.</summary>
        public void Search(int seat, List<OneShotRobust> found)
        {
            Array.Clear(_known, 0, _known.Length);
            _hasMyCat = seat != PoolMatch.NoSeat;
            _laid = _problem.Lay(_hasMyCat ? seat : _problem.Seat, false);
            var isSeen = new bool[_known.Length];
            for (int turn = 1; turn < Turns; turn += Stride)
            {
                for (int push = 1; push <= Pushes; push++)
                {
                    if (!IsSolved(turn, push)) continue;
                    Solved++;
                    for (int middle = turn - 1; middle <= turn + 1; middle++)
                    {
                        int cell = middle * (Pushes + 1) + push;
                        if (isSeen[cell]) continue;
                        isSeen[cell] = true;
                        if (IsRobust(middle, push)) found.Add(new OneShotRobust(seat, middle, push, Play(middle, push)));
                    }
                }
            }
        }

        private bool IsRobust(int turn, int push)
        {
            if (!IsSolved(Wrap(turn - 1), push) || !IsSolved(turn, push) || !IsSolved(Wrap(turn + 1), push)) return false;
            Shot shot = ShotOf(turn, push);
            for (int aside = -1; aside <= 1; aside++)
            {
                for (int harder = -1; harder <= 1; harder++)
                {
                    if (!IsSolvedBy(shot.Trembled(Math.Tan(aside * OneShotCheck.NearDegrees * ToRadians), harder * OneShotCheck.NearPower, _tuning))) return false;
                }
            }

            return true;
        }

        private bool IsSolved(int turn, int push)
        {
            ref sbyte known = ref _known[turn * (Pushes + 1) + push];
            if (known == 0) known = IsSolvedBy(ShotOf(turn, push)) ? (sbyte)1 : (sbyte)-1;
            return known > 0;
        }

        private ShotOutcome Play(int turn, int push)
        {
            IsSolvedBy(ShotOf(turn, push));
            return _match.LastShot;
        }

        private bool IsSolvedBy(in Shot shot)
        {
            if (!_match.TryRestore(_laid)) throw new ArgumentException("놓을 수 없는 문제다");
            if (!_hasMyCat) _match.Arrange(0, PoolMatch.NoSeat, _problem.RivalSeat);
            _match.Shoot(shot);
            return _problem.IsSolvedBy(_match.LastShot);
        }

        private Shot ShotOf(int turn, int push) => Shot.Toward(DirectionX(turn), DirectionY(turn), Power(push) * _tuning.MaxSpeed);

        private static int Wrap(int turn) => (turn + Turns) % Turns;
    }
}
