using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Core
{
    /// <summary>씬 사이에 건네는 것: 다음 경기가 무엇인지와 타이틀이 어느 화면부터 여는지. 저장하지 않는다 (꺼지면 그 경기는 없던 일이다).</summary>
    public sealed class GameFlow
    {
        private TitlePage _pageAfterPractice;

        public MatchMode Mode { get; private set; }

        /// <summary>대회나 리그의 몇째 판인가 (0 부터)와 순한 맛인가. Cup 과 League 일 때만 뜻이 있다.</summary>
        public int Round { get; private set; }
        public bool IsGentle { get; private set; }

        /// <summary>오늘의 골목의 날. 화면에 보이던 그날이고, 하는 사이 자정이 지나도 바뀌지 않는다.</summary>
        public CalendarDay Day { get; private set; }

        /// <summary>자유 대전에서 고른 것. 켜 둔 동안은 남는다. 아직 고르지 않았으면 null 이고 화면이 처음 것을 정한다.</summary>
        public FreeChoice? Free { get; set; }

        /// <summary>타이틀이 열릴 때의 화면.</summary>
        public TitlePage Page { get; set; }

        /// <summary>저장을 읽을 때 생긴 일을 이미 알렸는가. 켤 때마다 한 번만 알린다.</summary>
        public bool IsSaveNoticeShown { get; set; }

        /// <summary>맵의 그림을 읽지 못해 경기에서 돌아왔다. 타이틀이 한 번 알리고 지운다.</summary>
        public bool IsMapMissing { get; set; }

        /// <summary>자유 대전을 한다. 나오면 고르는 화면이다.</summary>
        public void ChooseFree(FreeChoice choice)
        {
            Mode = MatchMode.Free;
            Free = choice;
            Page = TitlePage.Free;
        }

        /// <summary>그날의 골목을 한다. 나오면 오늘의 골목이다.</summary>
        public void ChooseDay(CalendarDay day)
        {
            Mode = MatchMode.Daily;
            Day = day;
            Page = TitlePage.Daily;
        }

        /// <summary>매운맛 리그의 그 판을 한다. 나오면 리그의 표다.</summary>
        public void ChooseLeague(int round)
        {
            Mode = MatchMode.League;
            Round = round;
            IsGentle = false;
            Page = TitlePage.League;
        }

        /// <summary>대회의 그 판을 한다. 나오면 대진표다.</summary>
        public void ChooseRound(int round, bool isGentle)
        {
            Mode = MatchMode.Cup;
            Round = round;
            IsGentle = isGentle;
            Page = TitlePage.Bracket;
        }

        /// <summary>연습을 한다. 끝내거나 건너뛰면 after 화면으로, 그만두면 메뉴로 나온다.</summary>
        public void ChoosePractice(TitlePage after)
        {
            Mode = MatchMode.Practice;
            Page = TitlePage.Menu;
            _pageAfterPractice = after;
        }

        public void FinishPractice()
        {
            Page = _pageAfterPractice;
        }
    }
}
