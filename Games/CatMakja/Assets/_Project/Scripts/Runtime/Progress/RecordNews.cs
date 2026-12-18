namespace CatGames.CatMakja.Progress
{
    /// <summary>방금 낸 기록이 무엇을 바꿨는가.</summary>
    public enum RecordNews
    {
        None,

        /// <summary>그 코스의 첫 기록. 견줄 것이 없어 결과 카드에서 떠들지 않는다.</summary>
        First,

        /// <summary>앞의 기록보다 낫다.</summary>
        Better,
    }
}
