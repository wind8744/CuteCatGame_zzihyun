namespace CatGames.CatMakja.Match
{
    /// <summary>세계의 고양이 번호 자리에 적는 "없음".</summary>
    public static class MatchSeat
    {
        /// <summary>
        /// 내가 이번 턴의 판에 없다 (IMatchScene.PlayerCat). 사건의 "없음" (−1) 과 겹치지 않는 값이라,
        /// 임자 없는 사건의 Actor·Target 과 견줘도 내 일이 되지 않는다. 세계에서 꺼내 읽기 전에는 0 이상인지 본다.
        /// </summary>
        public const int Absent = -2;
    }
}
