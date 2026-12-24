using CatGames.CatGolf.Progress;

namespace CatGames.CatGolf.Core
{
    /// <summary>타이틀에 어떻게 왔나: 그냥, 오늘의 홀을 넣고, 엔딩의 공을 따라. 저장하지 않는다.</summary>
    public readonly struct TitleArrival
    {
        private TitleArrival(bool isFromDaily, int day, HoleNews endingNews)
        {
            IsFromDaily = isFromDaily;
            Day = day;
            EndingNews = endingNews;
        }

        /// <summary>오늘의 홀을 넣고 왔다: 달력에 Day 의 발자국이 막 찍힌다.</summary>
        public bool IsFromDaily { get; }

        /// <summary>그 판을 시작한 날.</summary>
        public int Day { get; }

        /// <summary>엔딩에서 새로 얻은 것. 엔딩에서 온 것이 아니면 null 이다.</summary>
        public HoleNews EndingNews { get; }

        public static TitleArrival FromDaily(int day)
        {
            return new TitleArrival(true, day, null);
        }

        public static TitleArrival FromEnding(HoleNews news)
        {
            return new TitleArrival(false, 0, news);
        }
    }
}
