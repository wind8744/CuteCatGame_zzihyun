using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>도감의 표: 분류(탭)들과 주민·애완동물의 칸. 분류의 순서가 탭의 순서다. 런타임에 고치지 않는다.</summary>
    [CreateAssetMenu(fileName = "SO_AlmanacSettings_New", menuName = "CatGames/CatVillage/Almanac Settings")]
    public sealed class AlmanacSettings : ScriptableObject
    {
        [SerializeField] private AlmanacCategory[] _categories;
        [SerializeField] private AlmanacResident[] _residents;
        [SerializeField] private PetDefinition[] _pets;

        /// <summary>분류의 수. 표가 없으면 0.</summary>
        public int CategoryCount => _categories == null ? 0 : _categories.Length;

        /// <summary>주민의 칸의 수. 표가 없으면 0.</summary>
        public int ResidentCount => _residents == null ? 0 : _residents.Length;

        /// <summary>애완동물의 칸의 수. 표가 없으면 0.</summary>
        public int PetCount => _pets == null ? 0 : _pets.Length;

        /// <summary>index 번째 분류. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public AlmanacCategory GetCategory(int index)
        {
            if (index < 0 || index >= CategoryCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _categories[index];
        }

        /// <summary>index 번째 주민. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public AlmanacResident GetResident(int index)
        {
            if (index < 0 || index >= ResidentCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _residents[index];
        }

        /// <summary>index 번째 애완동물의 종. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public PetDefinition GetPet(int index)
        {
            if (index < 0 || index >= PetCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _pets[index];
        }

        /// <summary>그 분류의 칸의 수: 아이템의 분류는 아이템의 수, 애완동물은 종의 수, 주민은 주민의 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetCellCount(int category)
        {
            AlmanacCategory entry = GetCategory(category);
            switch (entry.Kind)
            {
                case AlmanacCategoryKind.Pets:
                    return PetCount;
                case AlmanacCategoryKind.Residents:
                    return ResidentCount;
                default:
                    return entry.ItemCount;
            }
        }
    }
}
