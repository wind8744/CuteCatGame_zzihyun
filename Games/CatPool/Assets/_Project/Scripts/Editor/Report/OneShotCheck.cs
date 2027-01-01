using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>한 수 하나가 정말 풀리는지 굴려 본다 (허브 §9 의 합격 기준). 시험과 실행기가 같은 것을 부른다.</summary>
    internal sealed class OneShotCheck
    {
        /// <summary>손으로 되는 답인지 볼 때 답에서 벗어나 보는 각도 (도) 와 세기 (비율).</summary>
        public const double NearDegrees = 0.4;
        public const double NearPower = 0.06;
        private const int Draws = 4000;
        private const double ToRadians = Math.PI / 180.0;

        private readonly OneShot _problem;
        private readonly PoolTuning _tuning;
        private readonly PoolMatch _match;

        public OneShotCheck(OneShot problem, PoolTuning tuning, PoolTable table)
        {
            _problem = problem;
            _tuning = tuning;
            _match = new PoolMatch(problem.ToSetup(tuning, table));
        }

        /// <summary>답과 그 이웃 여덟 (각도 ±0.4°, 세기 ±6 %) 이 모두 풀린다.</summary>
        public bool IsAnswerRobust()
        {
            for (int turn = -1; turn <= 1; turn++)
            {
                for (int push = -1; push <= 1; push++)
                {
                    if (!Solves(_problem.AnswerSeat, _problem.ToAnswer(_tuning).Trembled(Math.Tan(turn * NearDegrees * ToRadians), push * NearPower, _tuning))) return false;
                }
            }

            return true;
        }

        /// <summary>답을 아는 손이 떨며 칠 때 되는 %.</summary>
        public double HandRate(int draws = Draws)
        {
            var random = new PoolRandom((ulong)_problem.Number);
            Shot answer = _problem.ToAnswer(_tuning);
            int solved = 0;
            for (int i = 0; i < draws; i++)
            {
                if (Solves(_problem.AnswerSeat, answer.Trembled(random.NextGauss() * NearDegrees * ToRadians, random.NextGauss() * NearPower, _tuning))) solved++;
            }

            return 100.0 * solved / draws;
        }

        /// <summary>자리, 각도, 세기를 아무렇게나 골라 되는 %.</summary>
        public double BlindRate()
        {
            var random = new PoolRandom((ulong)_problem.Number);
            int solved = 0;
            int tried = 0;
            while (tried < Draws * 5)
            {
                int seat = _problem.AsksSeat ? random.Next(_match.Setup.Table.PocketCount) : _problem.Seat;
                double angle = random.Next() * 2.0 * Math.PI;
                double power = random.Next();
                if (seat == _problem.RivalSeat || power <= 0.0) continue;
                tried++;
                if (Solves(seat, Shot.Toward(Math.Cos(angle), Math.Sin(angle), power * _tuning.MaxSpeed))) solved++;
            }

            return 100.0 * solved / tried;
        }

        /// <summary>답을 친 셈. 어느 길로 풀렸는지 본다.</summary>
        public ShotOutcome PlayAnswer(ShotRecord record = null)
        {
            _match.TryRestore(_problem.Lay(_problem.AnswerSeat, false));
            _match.Shoot(_problem.ToAnswer(_tuning), record);
            return _match.LastShot;
        }

        private bool Solves(int seat, in Shot shot) => _problem.IsSolvedBy(_match, _problem.Lay(seat, false), shot);
    }
}
