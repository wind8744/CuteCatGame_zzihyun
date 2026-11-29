namespace CatGames.CatVillage.Core
{
    /// <summary>일꾼 창의 버튼 하나가 눌렸다. 그 주민에게 그 일을 맡기거나, 이미 맡고 있으면 그만두게 해 달라는 요청이다.</summary>
    public readonly struct WorkAssignRequested
    {
        public WorkAssignRequested(int jobIndex, int workerIndex)
        {
            JobIndex = jobIndex;
            WorkerIndex = workerIndex;
        }

        /// <summary>0 부터 세는 일의 번호 (창의 줄 번호와 같다).</summary>
        public int JobIndex { get; }

        /// <summary>0 부터 세는 주민의 번호 (창의 버튼 열과 같다. WorkSettings 의 순서).</summary>
        public int WorkerIndex { get; }
    }
}
