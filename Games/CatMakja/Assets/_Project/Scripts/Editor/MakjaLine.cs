namespace CatGames.CatMakja.Editor
{
    /// <summary>화면 문구 하나의 키와 두 언어의 시작 글.</summary>
    internal readonly struct MakjaLine
    {
        public MakjaLine(string key, string korean, string english)
        {
            Key = key;
            Korean = korean;
            English = english;
        }

        public string Key { get; }
        public string Korean { get; }
        public string English { get; }

        /// <summary>그 언어의 글. 모르는 언어면 영어다.</summary>
        public string Get(string localeCode)
        {
            return localeCode == MakjaStrings.KoreanCode ? Korean : English;
        }
    }
}
