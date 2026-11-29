using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>레시피 하나: 재료와 수, 결과 아이템. 결과는 언제나 하나다. 해금도 진행도 없다.</summary>
    [CreateAssetMenu(fileName = "SO_Recipe_New", menuName = "CatGames/CatVillage/Recipe Definition")]
    public sealed class RecipeDefinition : ScriptableObject
    {
        [SerializeField] private ItemDefinition _result;
        [Tooltip("Ingredients and how many of each, same index in both arrays.")]
        [SerializeField] private ItemDefinition[] _ingredients = new ItemDefinition[0];
        [SerializeField] private int[] _counts = new int[0];

        /// <summary>만들어지는 아이템 (요리).</summary>
        public ItemDefinition Result => _result;

        /// <summary>재료 줄의 수 (두 배열 가운데 짧은 쪽).</summary>
        public int IngredientCount => Mathf.Min(_ingredients.Length, _counts.Length);

        /// <summary>index 번째 재료. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public ItemDefinition GetIngredient(int index)
        {
            RequireIngredient(index);
            return _ingredients[index];
        }

        /// <summary>index 번째 재료의 필요 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetCount(int index)
        {
            RequireIngredient(index);
            return _counts[index];
        }

        private void RequireIngredient(int index)
        {
            if (index < 0 || index >= IngredientCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}
