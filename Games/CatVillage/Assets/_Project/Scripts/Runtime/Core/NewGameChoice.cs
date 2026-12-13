namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 새 게임에서 타이틀이 고른 것 (M10b S5: 주인공의 털). TitleScreen 이 Game 을 부르기 직전에 Services 에 올리고,
    /// Game 의 주인(PlayerFurController)이 깨어날 때 한 번 읽고 내린다. 저장이 이어지는 게임(Continue)에는 올라오지 않는다.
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
