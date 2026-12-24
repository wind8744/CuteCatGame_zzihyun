using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 집 안의 가구 하나를 놓았거나 거뒀다 (M10e S3). 동작 한 번에 한 번 온다.
    /// 길이 막혀 놓지 못했거나 (PlacementBlocked) 가방이 가득 차 거두지 못했으면 (InventoryFull) 오지 않는다.
    /// </summary>
    public readonly struct DecorMoved
    {
        public DecorMoved(string itemId, Vector3 position, bool isPlaced)
        {
            ItemId = itemId;
            Position = position;
            IsPlaced = isPlaced;
        }

        /// <summary>그 가구의 아이템 id.</summary>
        public string ItemId { get; }

        /// <summary>그 칸의 가운데 (월드).</summary>
        public Vector3 Position { get; }

        /// <summary>놓았으면 true, 거뒀으면 false.</summary>
        public bool IsPlaced { get; }
    }
}
