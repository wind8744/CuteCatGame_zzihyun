using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 입질 전에 줄을 거뒀다 (M10e S3). 기다리는 중의 당기기 한 번에 한 번 온다. 실패가 아니다.
    /// 입질 중의 당기기는 FishCaught 이고, 지역을 옮기거나 흐름이 시작돼 저절로 거둔 것은 오지 않는다.
    /// </summary>
    public readonly struct FishingReeled
    {
        public FishingReeled(Vector3 position)
        {
            Position = position;
        }

        /// <summary>찌가 놓였던 칸의 가운데 (월드).</summary>
        public Vector3 Position { get; }
    }
}
