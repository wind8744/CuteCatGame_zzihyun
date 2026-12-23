using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 고양이가 땅에 난 것 하나를 주웠다 (M10e S3). 주운 한 번에 한 번 온다. 가방이 가득 차 줍지 못했으면 오지 않는다.
    /// ItemAdded 는 가게·수확 등 여러 곳에서 나므로 채집의 소리는 이것을 듣는다.
    /// </summary>
    public readonly struct ForagePicked
    {
        public ForagePicked(string itemId, Vector3 position)
        {
            ItemId = itemId;
            Position = position;
        }

        /// <summary>주운 아이템의 id.</summary>
        public string ItemId { get; }

        /// <summary>그 칸의 가운데 (월드).</summary>
        public Vector3 Position { get; }
    }
}
