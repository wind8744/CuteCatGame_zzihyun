using CatGames.Core.Editor;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 게임의 이름이 있는 유일한 곳 (지금은 임시 이름이다). 타이틀의 로고, 앱의 이름, 홈 화면의 이름이 여기서 나온다.
    /// 바꾸는 법: 여기를 고치고 Art/Pipeline/pool/pool_build.py (로고를 다시 굽는다) 와 PoolWorldBuilder.Build 를 차례로 돌린다.
    /// </summary>
    internal static class GameName
    {
        public const string Korean = "고양이 당구";
        public const string English = "Cat Pool";

        // 홈 화면의 아이콘 밑. 길어서 잘리면 여기만 줄인다.
        public const string EnglishHome = English;

        // 맥의 저장 폴더 이름이기도 하다 (~/Library/Application Support/CatGames/<Product>)
        public const string Product = English;

        public static IosAppName[] ForIos()
        {
            return new[]
            {
                new IosAppName(PoolStrings.KoreanCode, Korean, Korean),
                new IosAppName(PoolStrings.EnglishCode, EnglishHome, English),
            };
        }
    }
}
