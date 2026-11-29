using System.Threading;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 레시피로 요리를 만들고 (재료를 빼고 넣는 것은 가방이 한 번에 한다), 요리 창의 내용을 밀어 넣는다.
    /// 창은 레시피도 가방도 모른다. 창에서 오는 것은 줄 번호 하나다.
    /// </summary>
    public sealed class CookingController : MonoBehaviour
    {
        [SerializeField] private CookingSettings _settings;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private KitchenPanel _kitchen;

        private EventBus _bus;

        /// <summary>레시피의 수.</summary>
        public int RecipeCount => _settings.RecipeCount;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<CookRequested>(OnCookRequested);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<CookRequested>(OnCookRequested);
        }

        /// <summary>그 레시피의 재료가 가방에 다 있으면 true (자리는 보지 않는다). 범위 밖의 번호는 false.</summary>
        public bool CanCook(int recipeIndex)
        {
            if (recipeIndex < 0 || recipeIndex >= RecipeCount)
            {
                return false;
            }

            RecipeDefinition recipe = _settings.GetRecipe(recipeIndex);
            if (recipe == null || recipe.Result == null || recipe.IngredientCount < 1)
            {
                return false;
            }

            int lineCount = recipe.IngredientCount;
            for (int i = 0; i < lineCount; i++)
            {
                ItemDefinition ingredient = recipe.GetIngredient(i);
                if (ingredient == null || _inventory.CountOf(ingredient.Id) < recipe.GetCount(i))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 그 레시피로 하나를 만든다: 재료가 빠지고 요리 하나가 들어온다 (전부 아니면 전무). 창이 닫혀 있어도 된다.
        /// 재료가 모자라면 아무것도 하지 않고 false. 재료는 있는데 조리 뒤의 가방에 자리가 없으면 InventoryFull 을 내고 false.
        /// 만들었으면 창의 줄을 다시 채우고 DishCooked 를 내고 true. 범위 밖의 번호는 false.
        /// </summary>
        public bool Cook(int recipeIndex)
        {
            // 버튼이 꺼져 있을 때다. 안내도 내지 않는다.
            if (!CanCook(recipeIndex))
            {
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 재료는 있으므로 실패는 자리가 없다는 뜻이다. 그때 가방은 그대로다.
            if (!_inventory.TryExchange(_settings.GetRecipe(recipeIndex)))
            {
                _bus.Publish(new InventoryFull());
                return false;
            }

            RefreshKitchen();
            _bus.Publish(new DishCooked());
            return true;
        }

        /// <summary>요리 창을 지금의 가방으로 채워 띄우고 닫힐 때까지 기다린다. DayCycle 의 부엌 흐름만 부른다 (잠근 뒤에).</summary>
        public async Awaitable ShowKitchenAsync(CancellationToken cancellationToken)
        {
            // 열 때마다 채운다. 닫힌 사이에 가방이 바뀐다.
            RefreshKitchen();
            await _kitchen.ShowAsync(cancellationToken);
        }

        // 창이 닫혀 있어도 채운다. 줄이나 재료 칸이 모자라면 창이 오류를 남기고, 여기서는 있는 칸까지만 채운다.
        private void RefreshKitchen()
        {
            int recipeCount = RecipeCount;
            int rows = Mathf.Min(recipeCount, _kitchen.RowCapacity);
            _kitchen.SetRowCount(recipeCount);
            for (int i = 0; i < rows; i++)
            {
                RecipeDefinition recipe = _settings.GetRecipe(i);
                if (recipe == null || recipe.Result == null)
                {
                    _kitchen.SetRow(i, null, 0, false);
                    continue;
                }

                int lineCount = recipe.IngredientCount;
                int slots = Mathf.Min(lineCount, _kitchen.IngredientSlotsPerRow);
                _kitchen.SetRow(i, recipe.Result.Icon, lineCount, CanCook(i));
                for (int k = 0; k < slots; k++)
                {
                    ItemDefinition ingredient = recipe.GetIngredient(k);
                    int need = recipe.GetCount(k);
                    if (ingredient == null)
                    {
                        _kitchen.SetIngredient(i, k, null, 0, need);
                    }
                    else
                    {
                        _kitchen.SetIngredient(i, k, ingredient.Icon, _inventory.CountOf(ingredient.Id), need);
                    }
                }
            }
        }

        private void OnCookRequested(CookRequested message)
        {
            Cook(message.RecipeIndex);
        }
    }
}
