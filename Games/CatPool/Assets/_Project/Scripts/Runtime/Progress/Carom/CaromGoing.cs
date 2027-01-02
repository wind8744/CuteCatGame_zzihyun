using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 옆 당구대에서 하던 판 하나 (M2 §7): 무슨 판인지 (Deal, 혼자면 Cell 도) 와 어디까지 갔는지 (State). 목표와 쿠션은 판을 연 때의 것이다:
    /// 데이터의 목표가 바뀐 뒤에도 하던 판은 그 약속대로 끝난다.
    /// </summary>
    public sealed class CaromGoing
    {
        /// <summary>그 칸의 상대와 혼자 치는 판.</summary>
        public CaromGoing(CaromCell cell, CaromDeal deal, CaromState state)
        {
            Cell = cell;
            Deal = deal;
            State = state;
        }

        /// <summary>둘이서 치는 판.</summary>
        public CaromGoing(CaromDeal deal, CaromState state)
        {
            IsDuo = true;
            Deal = deal;
            State = state;
        }

        public bool IsDuo { get; }

        /// <summary>혼자 치는 판의 칸. 둘이서면 뜻이 없다.</summary>
        public CaromCell Cell { get; }
        public CaromDeal Deal { get; }

        /// <summary>마지막으로 적은 판.</summary>
        public CaromState State { get; }

        /// <summary>아직 끝나지 않았다. 아니면 결과를 아직 다 보지 않은 판이다.</summary>
        public bool IsUnfinished => State.Phase != CaromPhase.Over;

        /// <summary>이 판을 이겨 그 칸의 구슬을 처음 얻었다.</summary>
        public bool IsBeadNew { get; internal set; }
    }
}
