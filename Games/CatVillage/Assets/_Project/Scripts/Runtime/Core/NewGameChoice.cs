namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 새 게임에서 타이틀이 고른 것 (M10b S5: 주인공의 털). 이것이 올라와 있는 것이 곧 "타이틀에서 시작한 새 게임"이다 (M10f S2).
    /// TitleScreen 이 Game 을 부르기 직전에 Services 에 올린다. 저장이 이어지는 게임(Continue)과 게임 씬을 바로 여는 길에는 올라오지 않는다.
    /// 읽는 쪽(털, 밭, 자리)은 저마다 자기 Awake 에서, 자기 섹션이 복원되지 않았을 때만 읽는다. 내리는 것은 GameSession 하나가 Start 에서 한다.
    /// 그래서 읽는 쪽끼리는 순서가 없고, Start 나 그 뒤에 읽으면 이미 없다.
    /// </summary>
    public sealed class NewGameChoice
    {
        /// <summary>고른 털의 id.</summary>
        public NewGameChoice(string furId)
        {
            FurId = furId;
        }

        /// <summary>고른 털의 id.</summary>
        public string FurId { get; }
    }
}
