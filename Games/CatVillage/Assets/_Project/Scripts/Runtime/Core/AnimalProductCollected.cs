using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>고양이가 동물의 산출물 하나를 주웠다 (M10e S3). 주운 한 번에 한 번 온다. 가방이 가득 차 줍지 못했거나 일꾼이 거둔 것은 오지 않는다.</summary>
    public readonly struct AnimalProductCollected
    {
        public AnimalProductCollected(string animalId, string itemId, Vector3 position)
        {
            AnimalId = animalId;
            ItemId = itemId;
            Position = position;
        }

        /// <summary>그 산출물을 낸 동물의 종 id.</summary>
        public string AnimalId { get; }

        /// <summary>주운 산출물의 아이템 id.</summary>
        public string ItemId { get; }

        /// <summary>산출물이 놓였던 칸의 가운데 (월드).</summary>
        public Vector3 Position { get; }
    }
}
