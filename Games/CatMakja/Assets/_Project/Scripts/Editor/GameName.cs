namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 게임의 이름이 있는 유일한 곳. 표(title.name), 홈 화면의 이름, 영어 로고(Art/Pipeline/makja/art_title.py), 스토어 문구의 검사(Docs/CatMakja/store/check_store.py)가 여기서 읽는다.
    /// 영어 이름을 바꾸는 법: English 를 고치고 → python art_build.py Logo → MakjaWorldBuilder.Build → python check_store.py --fix.
    /// </summary>
    internal static class GameName
    {
        public const string Korean = "뚫냥막냥";
        public const string English = "None Shall Paws";

        // 홈 화면의 아이콘 밑. 길어서 잘리면 여기만 줄인다.
        public const string EnglishHome = English;
    }
}
