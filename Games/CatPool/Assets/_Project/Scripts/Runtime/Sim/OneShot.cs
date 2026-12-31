using System;
using System.Collections.Generic;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 한 수 (허브 §9): 공 몇 개와 상대의 자리를 놓아 두고, 자리 하나와 샷 하나로 색 공을 모두 내 것으로 만들고 흰 공을 남긴다. 규칙은 판과 같고 치기 전에 앉는다는 하나만 다르다.
    /// 바뀌지 않는다. 화면, 시험, Unity 밖의 실행기가 같은 것을 쓴다.
    /// </summary>
    public sealed class OneShot
    {
        private const int Me = 0;
        private const int Rival = 1;

        private readonly double[] _x;
        private readonly double[] _y;

        /// <param name="x">흰 공부터의 가로 자리.</param>
        internal OneShot(int number, int hour, string cat, double reach, string table, int seat, bool asksSeat, int rivalSeat, List<double> x, List<double> y, int answerSeat, double answerX, double answerY, double answerPower)
        {
            Number = number;
            Hour = hour;
            Cat = cat;
            Reach = reach;
            Table = table;
            Seat = seat;
            AsksSeat = asksSeat;
            RivalSeat = rivalSeat;
            _x = x.ToArray();
            _y = y.ToArray();
            AnswerSeat = answerSeat;
            AnswerX = answerX;
            AnswerY = answerY;
            AnswerPower = answerPower;
        }

        /// <summary>문제의 번호 (1–36). 저장에 적히는 수다.</summary>
        public int Number { get; }

        /// <summary>이 문제가 수업으로 나오는 판의 시각.</summary>
        public int Hour { get; }

        /// <summary>앉아 있는 상대와 그 앞발.</summary>
        public string Cat { get; }
        public double Reach { get; }

        /// <summary>당구대의 이름.</summary>
        public string Table { get; }

        /// <summary>내 고양이가 처음 앉아 있는 구멍.</summary>
        public int Seat { get; }

        /// <summary>자리부터 고르는 문제인가. 아니면 앉은 채로 친다.</summary>
        public bool AsksSeat { get; }
        public int RivalSeat { get; }

        /// <summary>색 공의 수. 모두 내 것이 되어야 한다.</summary>
        public int ColourCount => _x.Length - 1;

        /// <summary>답 하나: 앉을 구멍, 방향의 단위 벡터, 가장 센 샷의 몫.</summary>
        public int AnswerSeat { get; }
        public double AnswerX { get; }
        public double AnswerY { get; }
        public double AnswerPower { get; }

        public Shot ToAnswer(PoolTuning tuning) => Shot.Toward(AnswerX, AnswerY, AnswerPower * tuning.MaxSpeed);

        /// <summary>내가 0번 편인 약속. 이기는 점수는 닿을 수 없는 수라 판이 저절로 끝나지 않는다.</summary>
        public MatchSetup ToSetup(PoolTuning tuning, PoolTable table)
        {
            var none = new List<double>(new double[ColourCount]);
            return new MatchSetup(tuning, table, new Rack(1.0, ColourCount + 1, none, none), tuning.PawReach, Reach);
        }

        /// <summary>놓아 둔 판. isSeating 이면 자리를 고를 때고, 아니면 seat 에 앉아 칠 때다.</summary>
        public MatchState Lay(int seat, bool isSeating)
        {
            var state = new MatchState(_x.Length)
            {
                Phase = isSeating ? MatchPhase.Seat : MatchPhase.Shot,
                Shooter = Me,

                // 자리는 샷 하나를 친 쪽이 고른다. 여기서는 치기 전이라 친 셈만 친다.
                ShotCount = isSeating ? 1 : 0,
                RunLength = isSeating ? 1 : 0,
            };
            state.Seats[Me] = seat;
            state.Seats[Rival] = RivalSeat;
            for (int ball = 0; ball < _x.Length; ball++)
            {
                state.IsOn[ball] = true;
                state.Xs[ball] = _x[ball];
                state.Ys[ball] = _y[ball];
            }

            return state;
        }

        /// <summary>그 샷으로 풀렸나: 색 공이 모두 내 것이고 흰 공이 남았다.</summary>
        public bool IsSolvedBy(in ShotOutcome outcome)
        {
            return outcome.OwnPoints == ColourCount && outcome.CueLoss == CueLoss.None;
        }

        /// <summary>그 자리에 앉아 그렇게 치면 풀리나. match 는 ToSetup 의 약속으로 만든 것이다.</summary>
        public bool IsSolvedBy(PoolMatch match, MatchState laid, in Shot shot)
        {
            if (!match.TryRestore(laid) || !match.Shoot(shot)) throw new ArgumentException("놓을 수 없는 문제다: " + Number, nameof(laid));
            return IsSolvedBy(match.LastShot);
        }
    }
}
