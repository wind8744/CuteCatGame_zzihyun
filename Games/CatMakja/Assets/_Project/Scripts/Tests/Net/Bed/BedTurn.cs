using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>기기 하나가 턴 하나에서 쓴 것: 세션, 기록, 누름의 셈. 링크는 기기의 것이고 턴을 넘어 산다.</summary>
    internal sealed class BedTurn
    {
        public BedTurn(int number, TurnSetup setup, RollbackSession session, Recorder sink)
        {
            Number = number;
            Setup = setup;
            Session = session;
            Sink = sink;
        }

        /// <summary>판의 몇 번째 턴인가 (0 부터).</summary>
        public int Number { get; }

        /// <summary>방장이 연 차림 (판이 만든 것. 세션이 받은 것은 Session.Setup).</summary>
        public TurnSetup Setup { get; }
        public RollbackSession Session { get; }
        public Recorder Sink { get; }
        public bool HasStarted { get; set; }

        /// <summary>세션이 끝난 것을 판이 처음 본 가상 시각 (아직이면 음수).</summary>
        public double EndedAt { get; set; } = -1.0;

        /// <summary>예측 세계의 검산에 쓰는 시뮬.</summary>
        public INetSim Scratch { get; set; }

        // 누름이 사라지지 않는가: 낸 누름, 기록에 찍힌 누름, 아직 찍히지 않은 누름
        public int PressesIssued { get; set; }
        public int PressesStamped { get; set; }
        public bool HasPendingPress { get; set; }

        /// <summary>판이 따로 센 "아직 찍히지 않은 누름" (세션의 기록을 믿지 않는 검산).</summary>
        public int CarryBits { get; set; }

        /// <summary>이 턴의 앞 갱신에서 손이 밀치기를 쥐고 있었는가.</summary>
        public bool WasShoving { get; set; }

        /// <summary>판이 손의 값과 견준 찍힌 프레임의 수.</summary>
        public int StampsChecked { get; set; }
    }
}
