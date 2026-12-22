using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>낚싯대를 물 칸에 드리웠다 (M10e S3). 드리운 한 번에 한 번 온다. 가방이 가득 차 드리우지 않았으면 오지 않는다.</summary>
    public readonly struct FishingCast
    {
        public FishingCast(Vector3 position)
        {
            Position = position;
        }

        /// <summary>찌가 놓인 칸의 가운데 (월드).</summary>
        public Vector3 Position { get; }
    }
}
