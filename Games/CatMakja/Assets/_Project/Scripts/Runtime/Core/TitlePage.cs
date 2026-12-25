namespace CatGames.CatMakja.Core
{
    /// <summary>Title 씬의 화면들. 하나만 보인다.</summary>
    public enum TitlePage
    {
        Menu,
        Fur,
        Bracket,
        Settings,
        Ending,
        Credits,
        League,
        Daily,
        Free,
        Stickers,

        /// <summary>친구와 온라인의 들머리: 방 만들기, 코드로 들어가기, 들어가지 못한 까닭.</summary>
        Online,

        /// <summary>방 안. 방이 없으면 열리지 않는다 (들머리나 메뉴로 간다).</summary>
        Room,
    }
}
