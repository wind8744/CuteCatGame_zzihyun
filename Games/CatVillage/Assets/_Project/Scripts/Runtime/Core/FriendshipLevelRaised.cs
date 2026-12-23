namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 주민과의 우정 단계(하트)가 올랐다 (M10e S3). 점수가 바뀐 그 순간 (그날의 첫 대화나 선물) 에 한 번 온다.
    /// 한 번에 두 단계가 올라도 하나이고, Level 이 오른 뒤의 단계다. 점수만 늘고 단계가 그대로면 오지 않는다.
    /// </summary>
    public readonly struct FriendshipLevelRaised
    {
        public FriendshipLevelRaised(string residentId, int level, int maxLevel)
        {
            ResidentId = residentId;
            Level = level;
            MaxLevel = maxLevel;
        }

        /// <summary>그 주민의 id.</summary>
        public string ResidentId { get; }

        /// <summary>오른 뒤의 단계.</summary>
        public int Level { get; }

        /// <summary>단계의 상한.</summary>
        public int MaxLevel { get; }
    }
}
