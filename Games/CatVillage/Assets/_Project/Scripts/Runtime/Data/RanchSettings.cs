using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>목장의 자리 표: 목장 지역의 id, 동물과 그 동물이 서는 칸, 산출물이 놓이는 칸. 동물의 순서가 번호이고 저장 순서다.</summary>
    [CreateAssetMenu(fileName = "SO_RanchSettings_New", menuName = "CatGames/CatVillage/Ranch Settings")]
    public sealed class RanchSettings : ScriptableObject
    {
        [SerializeField] private string _regionId;
        [Tooltip("Animals, the cell each one stands on and the cell its product lies on, same index in all three arrays.")]
        [SerializeField] private AnimalDefinition[] _animals = new AnimalDefinition[0];
        [SerializeField] private Vector2Int[] _animalCells = new Vector2Int[0];
        [SerializeField] private Vector2Int[] _productCells = new Vector2Int[0];

        /// <summary>목장 지역의 id. 이 지역으로 가는 포털이 막힌 길이다.</summary>
        public string RegionId => _regionId;

        /// <summary>동물의 수 (세 배열 가운데 가장 짧은 쪽).</summary>
        public int AnimalCount => Mathf.Min(_animals.Length, Mathf.Min(_animalCells.Length, _productCells.Length));

        /// <summary>index 번째 동물의 종. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public AnimalDefinition GetAnimal(int index)
        {
            RequireAnimal(index);
            return _animals[index];
        }

        /// <summary>index 번째 동물이 서는 칸. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Vector2Int GetAnimalCell(int index)
        {
            RequireAnimal(index);
            return _animalCells[index];
        }

        /// <summary>index 번째 동물의 산출물이 놓이는 칸. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Vector2Int GetProductCell(int index)
        {
            RequireAnimal(index);
            return _productCells[index];
        }

        private void RequireAnimal(int index)
        {
            if (index < 0 || index >= AnimalCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
