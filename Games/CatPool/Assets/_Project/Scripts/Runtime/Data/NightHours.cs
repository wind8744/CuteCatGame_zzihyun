namespace CatGames.CatPool.Data
{
    /// <summary>하룻밤의 시각 (허브 §10.1): 9시부터 12시를 지나 6시까지 열이다. 판을 부르는 이름이고 저장에 적히는 수다.</summary>
    public static class NightHours
    {
        public const int Count = 10;
        public const int First = 9;
        public const int Last = 6;

        /// <summary>시각이 아님을 뜻하는 수.</summary>
        public const int None = 0;

        private const int OnTheClock = 12;

        /// <summary>몇 번째 (0부터) 판의 시각.</summary>
        public static int At(int index) => (First - 1 + index) % OnTheClock + 1;

        /// <summary>그 시각이 몇 번째 (0부터) 인가. 이 밤에 없는 시각이면 -1 이다.</summary>
        public static int IndexOf(int hour)
        {
            if (hour < 1 || hour > OnTheClock) return -1;
            int index = (hour - First + OnTheClock) % OnTheClock;
            return index < Count ? index : -1;
        }
    }
}
