using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 목장의 자리 표: 목장 지역의 id, 동물과 그 동물이 서는 칸, 산출물이 놓이는 칸, 그 동물이 오는 축사의 단계. 동물의 순서가 번호이고 저장 순서다.
    /// 단계는 번호를 따라 줄지 않는다 (뒤의 단계에 오는 동물은 끝에 붙는다). 그래서 어느 단계에서든 있는 동물은 앞에서부터 이어진 번호다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_RanchSettings_New", menuName = "CatGames/CatVillage/Ranch Settings")]
    public sealed class RanchSettings : ScriptableObject
    {
        [SerializeField] private string _regionId;
        [Tooltip("Animals, the cell each one stands on, the cell its product lies on and the barn level it arrives at, same index in all four arrays.")]
        [SerializeField] private AnimalDefinition[] _animals = new AnimalDefinition[0];
        [SerializeField] private Vector2Int[] _animalCells = new Vector2Int[0];
        [SerializeField] private Vector2Int[] _productCells = new Vector2Int[0];
        [Tooltip("Barn level each animal arrives at: 0 is there from the start. Never decreases along the array.")]
        [SerializeField] private int[] _animalLevels = new int[0];

        /// <summary>목장 지역의 id. 이 지역으로 가는 포털이 막힌 길이다.</summary>
        public string RegionId => _regionId;

        /// <summary>모든 단계의 동물을 합친 수 (네 배열 가운데 가장 짧은 쪽). 저장되는 기록의 수다. 지금 있는 동물의 수는 축사의 단계에 달렸다 (GetAnimalCount).</summary>
        public int AnimalCount =>
            Mathf.Min(Mathf.Min(_animals.Length, _animalLevels.Length), Mathf.Min(_animalCells.Length, _productCells.Length));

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

        /// <summary>index 번째 동물이 오는 축사의 단계 (처음부터 있으면 0). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetAnimalLevel(int index)
        {
            RequireAnimal(index);
            return _animalLevels[index];
        }

        /// <summary>축사가 그 단계일 때 있는 동물의 수: 앞에서부터, 그 단계까지 온 동물이 이어지는 만큼. 그 번호 아래가 있는 동물이다.</summary>
        public int GetAnimalCount(int level)
        {
            int count = AnimalCount;
            for (int i = 0; i < count; i++)
            {
                if (_animalLevels[i] > level)
                {
                    return i;
                }
            }

            return count;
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
