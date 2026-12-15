namespace CatGames.CatMakja.Core
{
    /// <summary>씬 사이에 건네는 것: 다음 경기가 무엇인지와 타이틀이 어느 화면부터 여는지. 저장하지 않는다 (꺼지면 그 경기는 없던 일이다).</summary>
    public sealed class GameFlow
    {
        private TitlePage _pageAfterPractice;

        public MatchMode Mode { get; private set; }

        /// <summary>대회의 몇째 판인가 (0 부터)와 순한 맛인가. Cup 일 때만 뜻이 있다.</summary>
        public int Round { get; private set; }
        public bool IsGentle { get; private set; }

        /// <summary>타이틀이 열릴 때의 화면.</summary>
        public TitlePage Page { get; set; }

        /// <summary>저장을 읽을 때 생긴 일을 이미 알렸는가. 켤 때마다 한 번만 알린다.</summary>
        public bool IsSaveNoticeShown { get; set; }

        public void ChooseFree()
        {
            Mode = MatchMode.Free;
            Page = TitlePage.Menu;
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
