using CatGames.Core.Editor;

namespace CatGames.CatGolf.Editor
{
    /// <summary>
    /// 게임의 이름이 있는 유일한 곳 (지금은 추천 이름이다. 허브 머리말). 문구 표의 title.name, 앱의 이름, 홈 화면의 이름이 여기서 나온다.
    /// 바꾸는 법: 여기를 고치고 GolfWorldBuilder.Build 를 돌린다.
    /// </summary>
    internal static class GameName
    {
        public const string Korean = "홀인냥";
        public const string English = "Paw in One";

        // 홈 화면의 아이콘 밑. 길어서 잘리면 여기만 줄인다.
        public const string EnglishHome = English;

        public static IosAppName[] ForIos()
        {
            return new[]
            {
                new IosAppName(GolfStrings.KoreanCode, Korean, Korean),
                new IosAppName(GolfStrings.EnglishCode, EnglishHome, English),
            };
        }
    }
}
