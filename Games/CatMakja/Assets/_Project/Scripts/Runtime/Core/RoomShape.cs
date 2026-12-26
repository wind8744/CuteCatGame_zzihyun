namespace CatGames.CatMakja.Core
{
    /// <summary>방에 모인 사람들의 모양: 지금 시작하면 무엇으로 열리는가 (M2 D4). 방 화면이 한 줄로 보인다.</summary>
    public enum RoomShape
    {
        /// <summary>아직 혼자다.</summary>
        Alone,

        /// <summary>1:1. 한 판.</summary>
        Duel,

        /// <summary>둘이 한편으로 AI 둘에 맞선다. 3판 2선승.</summary>
        Coop,

        /// <summary>둘 대 하나와 AI. 3판 2선승.</summary>
        TwoOnOne,

        /// <summary>2:2. 3판 2선승.</summary>
        TwoOnTwo,
    }
}
