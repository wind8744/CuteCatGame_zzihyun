namespace CatGames.CatVillage.Core
{
    /// <summary>맡긴 한 줄 (GuideLineGiven) 이 안내 판에 떴다 (IsRead 가 false), 또는 읽을 만큼 떠 있었다 (true). 다른 안내에 일찍 덮이면 다시 뜰 때 false 가 또 온다.</summary>
    public readonly struct GuideLineShown
    {
        public GuideLineShown(string id, bool isRead)
        {
            Id = id;
            IsRead = isRead;
        }

        /// <summary>그 줄의 id.</summary>
        public string Id { get; }

        /// <summary>읽을 만큼 (GuideSettings.LineReadSeconds) 떠 있었으면 true. 한 번 뜬 줄에 한 번만 온다.</summary>
        public bool IsRead { get; }
    }
}
