using System;
using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 요리 창. 줄마다 요리의 아이콘, 재료의 아이콘과 "가진 수/필요 수", Cook 버튼과 Eat 버튼을 두고 Close 를 둔다. 내용은 주인이 넣어 준다 (이 창은 레시피도 가방도 모른다).
    /// 이 컴포넌트는 늘 켜져 있고 창의 내용만 켰다 끈다. Cook 과 Eat 은 요청만 낸다. Eat 의 요청에는 주인이 그 줄에 넣어 준 요리의 아이템을 그대로 싣는다.
    /// </summary>
    public sealed class KitchenPanel : MonoBehaviour
    {
        private const string CountSeparator = "/";
        private const int MaxShownCount = 99;

        [SerializeField] private GameObject _content;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject[] _rows;
        [SerializeField] private Image[] _rowIcons;
        [SerializeField] private Button[] _rowCookButtons;
        [SerializeField] private Button[] _rowEatButtons;
        [Tooltip("Ingredient slots of every row in one list: row * slotsPerRow + slot.")]
        [SerializeField] private GameObject[] _ingredientSlots;
        [SerializeField] private Image[] _ingredientIcons;
        [SerializeField] private TMP_Text[] _ingredientCounts;
        [SerializeField] private Color _enoughColor = Color.black;
        [SerializeField] private Color _lackingColor = Color.red;

        private EventBus _bus;
        private UnityAction[] _cookActions;
        private UnityAction[] _eatActions;

        // 줄마다 주인이 넣어 준 요리. Eat 의 요청에 싣는 것 말고는 들여다보지 않는다.
        private ItemDefinition[] _rowDishes;
        private int _rowCount;
        private bool _isOpen;
        private bool _isCloseRequested;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>켜져 있는 줄의 수.</summary>
        public int RowCount => _rowCount;

        /// <summary>창이 가진 줄의 수 (켜져 있든 아니든).</summary>
        public int RowCapacity => _rows.Length;

        /// <summary>한 줄의 재료 칸 수 (재료 칸의 수 / 줄의 수). 줄이 없으면 0.</summary>
        public int IngredientSlotsPerRow => _rows.Length == 0 ? 0 : _ingredientSlots.Length / _rows.Length;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();

            int capacity = _rowCookButtons.Length;
            _cookActions = new UnityAction[capacity];
            for (int i = 0; i < capacity; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 줄의 번호를 잡게 지역 변수에 담는다.
                int row = i;
                _cookActions[i] = () => OnCookButtonClicked(row);
            }

            int eatCapacity = _rowEatButtons.Length;
            _eatActions = new UnityAction[eatCapacity];
            _rowDishes = new ItemDefinition[eatCapacity];
            for (int i = 0; i < eatCapacity; i++)
            {
                int row = i;
                _eatActions[i] = () => OnEatButtonClicked(row);
            }
        }

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            for (int i = 0; i < _rowCookButtons.Length; i++)
            {
                _rowCookButtons[i].onClick.AddListener(_cookActions[i]);
            }

            for (int i = 0; i < _rowEatButtons.Length; i++)
            {
                _rowEatButtons[i].onClick.AddListener(_eatActions[i]);
            }
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            for (int i = 0; i < _rowCookButtons.Length; i++)
            {
                _rowCookButtons[i].onClick.RemoveListener(_cookActions[i]);
            }

            for (int i = 0; i < _rowEatButtons.Length; i++)
            {
                _rowEatButtons[i].onClick.RemoveListener(_eatActions[i]);
            }
        }

        /// <summary>"2/3". 가진 수는 0 과 99 사이로 잘라 적는다. 숫자는 불변 문화권의 아라비아 숫자다.</summary>
        public static string FormatCount(int have, int need)
        {
            return Mathf.Clamp(have, 0, MaxShownCount).ToString(CultureInfo.InvariantCulture)
                + CountSeparator
                + need.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>그 줄에서 켜져 있는 재료 칸의 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetIngredientCount(int row)
        {
            RequireRow(row);
            int slotsPerRow = IngredientSlotsPerRow;
            int count = 0;
            for (int k = 0; k < slotsPerRow; k++)
            {
                if (_ingredientSlots[row * slotsPerRow + k].activeSelf)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>그 줄의 그 재료 칸에 보이는 글자 ("2/3"). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetIngredientText(int row, int slot)
        {
            return _ingredientCounts[RequireSlot(row, slot)].text;
        }

        /// <summary>그 재료 칸의 글자가 모자람의 색이면 true. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsIngredientLacking(int row, int slot)
        {
            return _ingredientCounts[RequireSlot(row, slot)].color == _lackingColor;
        }

        /// <summary>그 줄의 Cook 버튼이 켜져 있으면 true. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsRowCookable(int row)
        {
            RequireRow(row);
            return _rowCookButtons[row].interactable;
        }

        /// <summary>그 줄의 Eat 버튼이 켜져 있으면 true. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsRowEatable(int row)
        {
            RequireRow(row);
            return _rowEatButtons[row].interactable;
        }

        /// <summary>앞의 count 줄을 켜고 나머지를 끈다 (꺼진 줄의 Cook 은 누를 수 없다). 줄보다 많으면 줄 수까지만 켜고 오류를 남긴다.</summary>
        public void SetRowCount(int count)
        {
            int capacity = RowCapacity;
            _rowCount = Mathf.Clamp(count, 0, capacity);
            for (int i = 0; i < capacity; i++)
            {
                _rows[i].SetActive(i < _rowCount);
            }

            if (count > capacity)
            {
                CatLog.Error("[Kitchen] RowsMissing: 요리 창의 줄이 레시피보다 적다: " + (count - capacity).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>그 줄의 요리 아이콘, 켤 재료 칸의 수, Cook 을 누를 수 있는가를 넣는다. 재료 칸보다 많으면 칸 수까지만 켜고 오류를 남긴다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetRow(int row, Sprite dishIcon, int ingredientCount, bool canCook)
        {
            RequireRow(row);
            _rowIcons[row].sprite = dishIcon;

            int slotsPerRow = IngredientSlotsPerRow;
            int shown = Mathf.Clamp(ingredientCount, 0, slotsPerRow);
            for (int k = 0; k < slotsPerRow; k++)
            {
                _ingredientSlots[row * slotsPerRow + k].SetActive(k < shown);
            }

            _rowCookButtons[row].interactable = canCook;
            if (ingredientCount > slotsPerRow)
            {
                CatLog.Error("[Kitchen] SlotsMissing: 요리 창의 재료 칸이 레시피의 재료보다 적다: " + (ingredientCount - slotsPerRow).ToString(CultureInfo.InvariantCulture), this);
            }
        }

        /// <summary>그 줄의 Eat 이 먹을 요리와 Eat 을 누를 수 있는가를 넣는다. 요리가 없는 줄은 null 이다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetRowEat(int row, ItemDefinition dish, bool canEat)
        {
            RequireRow(row);
            _rowDishes[row] = dish;
            _rowEatButtons[row].interactable = canEat;
        }

        /// <summary>그 재료 칸의 아이콘과 "가진 수/필요 수"를 넣는다. 가진 수가 모자라면 글자가 모자람의 색이다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetIngredient(int row, int slot, Sprite icon, int have, int need)
        {
            int index = RequireSlot(row, slot);
            _ingredientIcons[index].sprite = icon;
            _ingredientCounts[index].text = FormatCount(have, need);
            _ingredientCounts[index].color = have >= need ? _enoughColor : _lackingColor;
        }

        /// <summary>창을 띄우고 Close 가 눌릴 때까지 기다린다. 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.</summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("요리 창이 이미 떠 있다: " + name);
            }

            _isOpen = true;

            // 앞번의 Close 가 남아 있으면 다시 연 창이 열자마자 닫힌다.
            _isCloseRequested = false;
            _content.SetActive(true);
            WindowAnnouncer.Opened();
            try
            {
                while (!_isCloseRequested)
                {
                    await Awaitable.NextFrameAsync(cancellationToken);
                }
            }
            finally
            {
                _isOpen = false;
                if (this != null)
                {
                    _content.SetActive(false);
                    WindowAnnouncer.Closed();
                }
            }
        }

        private void RequireRow(int row)
        {
            if (row < 0 || row >= _rows.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(row));
            }
        }

        // 줄과 칸의 번호를 확인하고 한 목록 안의 번호(줄 * 한 줄의 칸 수 + 칸)를 돌려준다. 켜져 있는가는 보지 않는다.
        private int RequireSlot(int row, int slot)
        {
            RequireRow(row);
            int slotsPerRow = IngredientSlotsPerRow;
            if (slot < 0 || slot >= slotsPerRow)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            return row * slotsPerRow + slot;
        }

        // 닫혀 있거나 꺼진 줄이면 아무 일도 없다. 재료가 다 있는지는 버스 건너편의 주인이 다시 본다 (꺼진 버튼도 코드로는 눌릴 수 있다).
        private void OnCookButtonClicked(int row)
        {
            if (_isOpen && row < _rowCount)
            {
                _bus.Publish(new CookRequested(row));
            }
        }

        // 닫혀 있거나 꺼진 줄이거나 요리가 없는 줄이면 아무 일도 없다. 가방에 있는지와 오늘 먹었는지는 버스 건너편의 주인이 다시 본다.
        private void OnEatButtonClicked(int row)
        {
            if (_isOpen && row < _rowCount && _rowDishes[row] != null)
            {
                _bus.Publish(new EatRequested(_rowDishes[row]));
            }
        }

        private void OnCloseButtonClicked()
        {
            if (_isOpen)
            {
                _isCloseRequested = true;
            }
        }
    }
}
