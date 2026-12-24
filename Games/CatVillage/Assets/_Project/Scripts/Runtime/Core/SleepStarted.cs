namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 잠이 시작됐다 (M10e S3): 확인을 받았거나 강제라 화면이 어두워지기 시작한다. 잠 한 번에 한 번 온다. 확인에서 "아니오" 면 오지 않는다.
    /// SleepRequested 는 확인 앞의 요청이고, DayEnded 는 어두워진 뒤다. 곡을 줄이고 자장가를 트는 쪽이 듣는다.
    /// </summary>
    public readonly struct SleepStarted
    {
        public SleepStarted(bool isForced)
        {
            IsForced = isForced;
        }

        /// <summary>하루의 끝에 닿아 확인 없이 잠들면 true.</summary>
        public bool IsForced { get; }
    }
}
