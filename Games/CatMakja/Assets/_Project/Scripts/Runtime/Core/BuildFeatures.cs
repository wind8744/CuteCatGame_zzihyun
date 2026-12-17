namespace CatGames.CatMakja.Core
{
    /// <summary>빌드마다 켜고 끄는 것. 출시 빌드에 들어가지 않는 시험용 길을 한 곳에서 가른다.</summary>
    public static class BuildFeatures
    {
        /// <summary>
        /// 엔딩을 보기 전에도 타이틀에 자유 대전을 "맵 골라 보기" 로 여는가 (시험용 길). 엔딩을 본 뒤의 자유 대전은 이것과 상관없이 열린다. 에디터와 Development 빌드에서는 언제나 보인다.
        /// 그 밖의 빌드는 스크립트 정의 `MAKJA_MAP_PICKER` 를 넣으면 보인다 (맥에서 해 보는 앱). iOS 에서는 그 정의를 보지 않는다: 출시 빌드에 섞여 들어갈 길이 없다.
        /// </summary>
#if UNITY_EDITOR || DEVELOPMENT_BUILD || (MAKJA_MAP_PICKER && !UNITY_IOS)
        public const bool HasMapPicker = true;
#else
        public const bool HasMapPicker = false;
#endif

        /// <summary>
        /// 견줄 값을 바꾸는 시험용 단추가 있는가 (DevOptions: 타이틀의 "헛치기 짧게/길게"). 맵 골라 보기와 같은 빌드에서만 보인다.
        /// 거짓인 빌드에서는 단추가 꺼져 있고 경기도 그 값을 읽지 않는다.
        /// </summary>
        public const bool HasDevOptions = HasMapPicker;
    }
}
