namespace CatGames.CatMakja.Core
{
    /// <summary>온라인 경기의 결과에 붙는 한마디: 이 결과가 어떻게 난 것인가.</summary>
    public enum ResultNote
    {
        None,

        /// <summary>방장과 끊겨 이 기기에서 혼자 끝냈다. 결과는 이 기기만의 것이다.</summary>
        FinishedAlone,

        /// <summary>상대가 나가 AI 가 이어 뛰었다.</summary>
        RivalGone,
    }
}
