namespace CatGames.CatVillage.Core
{
    /// <summary>잠자기를 요청한다. 침대는 IsForced 가 false 인 요청을, 하루의 끝(24:00)은 true 인 요청을 낸다.</summary>
    public readonly struct SleepRequested
    {
        public SleepRequested(bool isForced)
        {
            IsForced = isForced;
        }

        /// <summary>true 면 확인 없이 그 자리에서 잠들고 집에서 깨어난다.</summary>
        public bool IsForced { get; }
    }
}
