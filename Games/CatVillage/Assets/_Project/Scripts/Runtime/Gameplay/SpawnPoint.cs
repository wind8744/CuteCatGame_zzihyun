using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>지역에 들어올 때 고양이가 놓이는 자리.</summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        [SerializeField] private string _id;

        public string Id => _id;
    }
}
