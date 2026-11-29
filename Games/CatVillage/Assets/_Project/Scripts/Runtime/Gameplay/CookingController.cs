using System.Globalization;
using System.IO;
using System.Threading;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "cooking" 의 주인. 레시피로 요리를 만들고 (재료를 빼고 넣는 것은 가방이 한 번에 한다), 요리 창의 내용을 밀어 넣고,
    /// 고른 요리를 먹어 그날의 걷기를 빠르게 한다. 먹은 날짜 하나만 저장한다: 오늘과 같으면 먹은 상태다.
    /// 창은 레시피도 가방도 모른다. 창에서 오는 것은 줄 번호 하나다.
    /// </summary>
    public sealed class CookingController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "cooking";
        private const int SaveSectionVersion = 1;

        // 먹은 날이 없다는 표시이자 아직 날짜를 듣지 못했다는 표시. 날짜는 1 부터 센다.
        private const int NoDay = 0;
        private const float NormalSpeedMultiplier = 1f;

        [SerializeField] private CookingSettings _settings;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private KitchenPanel _kitchen;
        [SerializeField] private CatMover _player;

        private EventBus _bus;
        private SaveSystem _saves;
        private int _fedDay = NoDay;

        // 마지막 ClockChanged 의 날짜. 아직 듣지 못했으면 NoDay.
        private int _day = NoDay;

        /// <summary>레시피의 수.</summary>
        public int RecipeCount => _settings.RecipeCount;

        /// <summary>마지막으로 요리를 먹은 날짜. 없으면 0.</summary>
        public int FedDay => _fedDay;

        /// <summary>오늘 요리를 먹었으면 true (먹은 날짜가 마지막으로 들은 날짜와 같다).</summary>
        public bool IsFed => _fedDay != NoDay && _fedDay == _day;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 맨 끝이다. Register 가 RestoreState 를 부른다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<CookRequested>(OnCookRequested);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<CookRequested>(OnCookRequested);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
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

        /// <summary>지금 고른 것이 요리면 true (오늘 이미 먹었어도 true 다). 아무것도 바꾸지 않고 할당이 없다.</summary>
        public bool CanEat()
        {
            ItemDefinition held = _inventory.SelectedItem;
            return held != null && _settings.IsDish(held.Id);
        }

        /// <summary>
        /// 고른 요리 하나를 먹는다: 고른 칸에서 하나가 줄고, 오늘이 먹은 날이 되고, 걷기가 빨라지고, DishEaten 을 낸다.
        /// 고른 것이 요리가 아니면 아무것도 하지 않고 false. 오늘 이미 먹었으면 AlreadyFed 를 내고 false (요리는 줄지 않는다).
        /// </summary>
        public bool EatSelected()
        {
            if (!CanEat())
            {
                return false;
            }

            // 첫 ClockChanged 전이다. 탭이 올 수 없는 때지만 날짜 0 을 먹은 날로 적지 않는다.
            if (_day == NoDay)
            {
                return false;
            }

            if (IsFed)
            {
                _bus.Publish(new AlreadyFed());
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 가방에서 빠졌을 때만 먹은 날을 적는다.
            if (!_inventory.TryConsumeSelected())
            {
                return false;
            }

            _fedDay = _day;
            ApplyFed();
            _bus.Publish(new DishEaten());
            return true;
        }

        public string CaptureState()
        {
            // 먹은 상태와 속도는 싣지 않는다. 먹은 날짜와 오늘에서 나온다.
            return JsonUtility.ToJson(new CookingSaveData(_fedDay));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 먹은 날은 없음으로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            CookingSaveData data = JsonUtility.FromJson<CookingSaveData>(json);
            if (data == null)
            {
                throw new InvalidDataException("cooking 섹션이 비어 있다");
            }

            if (data.FedDay < 0)
            {
                string value = data.FedDay.ToString(CultureInfo.InvariantCulture);
                throw new InvalidDataException("cooking 섹션의 먹은 날이 0 보다 작다: " + value);
            }

            // 오늘보다 뒤의 날짜도 그대로 둔다. 그날이 오면 하루 켜질 뿐이다.
            _fedDay = data.FedDay;
        }

        // 먹은 상태에서 속도와 표시를 다시 정한다. 먹었을 때와 날짜가 바뀌었을 때 부른다.
        private void ApplyFed()
        {
            bool isFed = IsFed;
            _player.SetSpeedMultiplier(isFed ? _settings.FedSpeedMultiplier : NormalSpeedMultiplier);
            _bus.Publish(new FedChanged(isFed));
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

        // 분마다 온다. 날짜가 같으면 정수 비교 하나로 끝난다. 첫 시각에는 반드시 한 번 적용된다: 불러온 먹은 날이 그날이면 여기서 켜진다.
        // 날이 넘어가는 어떤 길에서도 먹은 날짜는 지우지 않는다. 날짜가 달라지면 먹지 않은 상태가 될 뿐이다.
        private void OnClockChanged(ClockChanged message)
        {
            if (message.Day == _day)
            {
                return;
            }

            _day = message.Day;
            ApplyFed();
        }
    }
}
