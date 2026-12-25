namespace CatGames.CatMakja.Match
{
    /// <summary>방의 탈 뒤에 권하는 다음 행동. 화면의 큰 단추가 이것을 한다 (돌아가기는 늘 따로 있다).</summary>
    public enum TroubleNext
    {
        /// <summary>권할 것이 없다: 돌아가기만 있다.</summary>
        None,

        /// <summary>하던 일을 다시 해 본다: 만들던 사람은 만들고, 들어가던 사람은 같은 코드로 들어간다.</summary>
        Retry,

        /// <summary>코드를 다시 적는다.</summary>
        EditCode,

        /// <summary>방을 (다시) 만든다.</summary>
        Create,
    }
}
