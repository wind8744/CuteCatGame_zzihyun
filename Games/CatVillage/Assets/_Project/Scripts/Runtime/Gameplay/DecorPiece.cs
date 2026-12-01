using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>집에 놓인 가구 하나: 아이템 id 와 칸, 밟을 수 있는가.</summary>
    public readonly struct DecorPiece
    {
        public DecorPiece(string itemId, Vector2Int cell, bool isWalkable)
        {
            ItemId = itemId;
            Cell = cell;
            IsWalkable = isWalkable;
        }

        public string ItemId { get; }

        public Vector2Int Cell { get; }

        /// <summary>밟을 수 있으면 길을 막지 않는다.</summary>
        public bool IsWalkable { get; }
    }
}
