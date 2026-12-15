namespace CatGames.CatVillage.Core
{
    /// <summary>일꾼 창의 버튼 하나가 눌렸다. 그 주민에게 그 일을 맡기거나, 이미 맡고 있으면 그만두게 해 달라는 요청이다.</summary>
    public readonly struct WorkAssignRequested
    {
        public WorkAssignRequested(int rowIndex, int workerIndex)
        {
            RowIndex = rowIndex;
            WorkerIndex = workerIndex;
        }

        /// <summary>0 부터 세는 창의 줄 번호. 어느 일인지는 주인이 안다 (WorkSettings 의 채우는 순서다. 일의 번호가 아니다).</summary>
        public int RowIndex { get; }

        /// <summary>0 부터 세는 주민의 번호 (창의 버튼 열과 같다. WorkSettings 의 순서).</summary>
        public int WorkerIndex { get; }
    }
}
