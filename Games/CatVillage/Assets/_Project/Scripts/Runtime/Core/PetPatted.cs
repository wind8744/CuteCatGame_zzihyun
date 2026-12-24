using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>함께 다니는 애완동물을 쓰다듬었다 (M10e S3). 쓰다듬은 한 번에 한 번 온다 (같은 순간의 PetNotice(Hearts) 는 안내다).</summary>
    public readonly struct PetPatted
    {
        public PetPatted(string petId, Vector3 position)
        {
            PetId = petId;
            Position = position;
        }

        /// <summary>그 애완동물의 종 id.</summary>
        public string PetId { get; }

        /// <summary>그 애완동물이 있는 자리 (월드).</summary>
        public Vector3 Position { get; }
    }
}
