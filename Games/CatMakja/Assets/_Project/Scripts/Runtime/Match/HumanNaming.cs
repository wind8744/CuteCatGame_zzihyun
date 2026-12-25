namespace CatGames.CatMakja.Match
{
    /// <summary>사람이 모는 고양이를 부르는 법의 시안 둘 (M2 T1). 고르는 곳은 CastNames.Scheme 한 줄이다.</summary>
    public enum HumanNaming
    {
        /// <summary>A: 고른 털의 이름 ("턱시도 선수"). 같은 털이 둘이면 번호를 붙인다.</summary>
        Fur,

        /// <summary>B: 보는 쪽에서의 자리 (나 "주인공", 상대 "도전자", 같은 편 "동료").</summary>
        Seat,
    }
}
