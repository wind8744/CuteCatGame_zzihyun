using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 주민이 받은 선물에 반응했다 (M10e S3). 선물 한 번에 한 번, GiftGiven 바로 뒤에 온다. 취향으로 목소리와 반짝임을 고른다.
    /// GiftGiven 은 도감이 듣는 "건네졌다" 는 사실이고, 이것은 그 순간의 반응이다.
    /// </summary>
    public readonly struct GiftReacted
    {
        public GiftReacted(string residentId, string itemId, GiftTaste taste)
        {
            ResidentId = residentId;
            ItemId = itemId;
            Taste = taste;
        }

        /// <summary>선물을 받은 주민의 id.</summary>
        public string ResidentId { get; }

        /// <summary>건넨 아이템의 id.</summary>
        public string ItemId { get; }

        /// <summary>그 주민이 그 아이템을 얼마나 좋아하는가.</summary>
        public GiftTaste Taste { get; }
    }
}
