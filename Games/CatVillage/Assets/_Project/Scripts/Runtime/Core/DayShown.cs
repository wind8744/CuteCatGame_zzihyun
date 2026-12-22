namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 하루가 보이고 조작이 돌아왔다 (M10e S3). 잠이나 "그동안" 의 정산 창이 닫히고 밝아진 뒤, 또는 Game 씬에 들어와 처음 조작할 수 있게 된 때에 한 번 온다.
    /// 입력이 풀린 뒤에 나가므로 듣는 쪽이 이 자리에서 흐름(창)을 열 수 있다. 넘긴 날이 여럿이어도 하나다. 창을 띄운 채 자리를 비워 곧 "그동안"이 이어질 때는 오지 않고, 그 끝에 한 번 온다.
    /// 아침 징글과 그날의 곡, 튜토리얼의 아침 안내가 듣는다. DayStarted 는 날짜가 넘어가는 순간(정산 창보다 먼저)이라 다르다.
    /// </summary>
    public readonly struct DayShown
    {
        public DayShown(DayShownKind kind, int day, int minuteOfDay)
        {
            Kind = kind;
            Day = day;
            MinuteOfDay = minuteOfDay;
        }

        /// <summary>들어와서인가, 잠 뒤인가, 그동안 뒤인가.</summary>
        public DayShownKind Kind { get; }

        /// <summary>보이는 날짜 (1 부터).</summary>
        public int Day { get; }

        /// <summary>보이는 시각 (자정부터 센 분).</summary>
        public int MinuteOfDay { get; }
    }
}
