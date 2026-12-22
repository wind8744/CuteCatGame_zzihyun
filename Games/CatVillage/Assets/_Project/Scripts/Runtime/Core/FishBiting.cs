using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>입질이 시작됐다 (M10e S3). 찌 위의 느낌표가 켜지는 그 프레임에 한 번 온다.</summary>
    public readonly struct FishBiting
    {
        public FishBiting(Vector3 position)
        {
            Position = position;
        }

        /// <summary>찌가 놓인 칸의 가운데 (월드).</summary>
        public Vector3 Position { get; }
    }
}
