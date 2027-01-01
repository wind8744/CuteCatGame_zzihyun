namespace CatGames.CatPool.Sim
{
    /// <summary>첫 안내의 배치 하나 (M2 §5.8): 공과 고양이, 잠근 것, 답. 바뀌지 않는다.</summary>
    public sealed class CaromLesson
    {
        // 연습에는 목표 점수가 없다. 한 번 넣으면 끝나므로 닿지 않을 만큼만 둔다
        private const int Target = 9;

        private readonly double[] _xs;
        private readonly double[] _ys;

        internal CaromLesson(CaromGame game, int cushions, double[] xs, double[] ys, int seat, int rivalSeat, CaromControl controls, CaromShot start, CaromShot answer, int answerSeat, double mostPower)
        {
            Game = game;
            Cushions = cushions;
            _xs = xs;
            _ys = ys;
            Seat = seat;
            RivalSeat = rivalSeat;
            Controls = controls;
            Start = start;
            Answer = answer;
            AnswerSeat = answerSeat;
            MostPower = mostPower;
        }

        public CaromGame Game { get; }
        public int Cushions { get; }

        /// <summary>내 고양이와 상대 고양이의 처음 자리. 없으면 CaromMatch.NoSeat 다.</summary>
        public int Seat { get; }
        public int RivalSeat { get; }

        /// <summary>손대는 것. 세기는 당겨서 치므로 언제나 손에 있지만, 배우는 것이 세기일 때만 여기 든다.</summary>
        public CaromControl Controls { get; }

        /// <summary>처음 겨눔. 겨눔이 잠겼으면 그대로 친다.</summary>
        public CaromShot Start { get; }

        /// <summary>되는 샷. 세기는 이것부터 MostPower 까지, 당점은 그쪽으로 반 넘게면 된다.</summary>
        public CaromShot Answer { get; }
        public double MostPower { get; }

        /// <summary>되는 자리. 자리를 배우는 연습이 아니면 처음 자리다.</summary>
        public int AnswerSeat { get; }

        public double X(int ball) => _xs[ball];

        public double Y(int ball) => _ys[ball];

        /// <summary>이 연습을 놓을 판의 약속.</summary>
        public CaromSetup ToSetup(CaromTuning tuning, CaromTable table) => new CaromSetup(tuning, table, Game, Target, Target, Cushions);
    }
}
