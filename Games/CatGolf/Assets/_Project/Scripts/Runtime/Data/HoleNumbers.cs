namespace CatGames.CatGolf.Data
{
    /// <summary>홀의 번호는 1 부터 이어진다. 넷째 코스의 끝이 마지막이다.</summary>
    public static class HoleNumbers
    {
        public const int First = 1;
        public const int Last = 36;

        /// <summary>그 번호에서 shift 만큼 간 홀. 끝에서 넘으면 처음으로 돈다.</summary>
        public static int Step(int number, int shift)
        {
            const int Count = Last - First + 1;
            return First + ((number - First + shift) % Count + Count) % Count;
        }
    }
}
