using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>요리의 수치: 레시피의 목록(이 순서가 요리 창의 줄 순서다), 먹은 날의 걷기 속도 배율, 먹기 전에 한 번 더 묻는 값의 문턱과 그 확인이 살아 있는 시간.</summary>
    [CreateAssetMenu(fileName = "SO_CookingSettings_New", menuName = "CatGames/CatVillage/Cooking Settings")]
    public sealed class CookingSettings : ScriptableObject
    {
        [SerializeField] private RecipeDefinition[] _recipes = new RecipeDefinition[0];
        [SerializeField, Min(1f)] private float _fedSpeedMultiplier = 1.5f;
        [Tooltip("Dishes that ship for this much or more ask for a second tap before they are eaten.")]
        [SerializeField, Min(0)] private int _eatConfirmSellPrice = 100;
        [Tooltip("Real seconds the second tap is waited for.")]
        [SerializeField, Min(0f)] private float _eatConfirmSeconds = 3f;
        [Tooltip("Real seconds after the first tap during which a second tap is not taken as the confirmation (a double tap is not a yes).")]
        [SerializeField, Min(0f)] private float _eatConfirmMinGapSeconds = 0.4f;

        public int RecipeCount => _recipes.Length;

        /// <summary>요리를 먹은 날의 걷기 속도 배율 (1 이상).</summary>
        public float FedSpeedMultiplier => _fedSpeedMultiplier;

        /// <summary>출하 값이 이 값 이상인 요리는 먹기 전에 한 번 더 묻는다.</summary>
        public int EatConfirmSellPrice => _eatConfirmSellPrice;

        /// <summary>먹기의 확인이 살아 있는 실제 시간 (초).</summary>
        public float EatConfirmSeconds => _eatConfirmSeconds;

        /// <summary>첫 요청 뒤 이 실제 시간(초) 안의 다시 누름은 확인으로 받지 않는다. 버튼 연타의 둘째 누름이 "먹는다"가 되지 않게 한다.</summary>
        public float EatConfirmMinGapSeconds => _eatConfirmMinGapSeconds;

        /// <summary>index 번째 레시피. 범위 밖이면 ArgumentOutOfRangeException. 비어 있는 자리면 null.</summary>
        public RecipeDefinition GetRecipe(int index)
        {
            if (index < 0 || index >= _recipes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _recipes[index];
        }

        /// <summary>그 아이템이 어떤 레시피의 결과면 true (먹을 수 있다). id 가 null 이거나 비었거나 모르는 id 면 false. 선형 탐색이고 할당이 없다.</summary>
        public bool IsDish(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            for (int i = 0; i < _recipes.Length; i++)
            {
                RecipeDefinition recipe = _recipes[i];

                // 비어 있는 자리와 결과가 없는 레시피는 건너뛴다.
                if (recipe == null || recipe.Result == null)
                {
                    continue;
                }

                if (recipe.Result.Id == itemId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
