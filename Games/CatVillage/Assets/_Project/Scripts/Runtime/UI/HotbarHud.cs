using System.Globalization;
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
    /// 화면 아래 가운데의 핫바. 칸마다 아이콘, 수량, 선택 표시를 그리고, 칸이 눌리면 HotbarSlotTapped 를 낸다.
    /// 가방의 값은 버스 이벤트로만 받는다 (가방을 직접 알지 못한다). 수량 글자는 값이 바뀔 때만 다시 만든다.
    /// </summary>
    public sealed class HotbarHud : MonoBehaviour
    {
        // 수량 글자가 없는 칸(빈 칸, 쌓이지 않는 도구)의 기억해 둔 수.
        private const int NoCountShown = -1;

        // 아직 한 번도 그리지 않은 칸의 기억해 둔 수. 첫 이벤트가 씬에 들어 있던 글자를 반드시 덮어쓴다.
        private const int NothingDrawn = -2;

        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private Button[] _slotButtons;
        [SerializeField] private Image[] _slotIcons;
        [SerializeField] private TMP_Text[] _slotCounts;
        [SerializeField] private Image[] _slotSelections;

        private EventBus _bus;
        private UnityAction[] _slotClickActions;
        private string[] _shownItemIds;
        private int[] _shownCounts;

        /// <summary>핫바의 칸 수.</summary>
        public int SlotCount => _slotButtons.Length;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();

            int slotCount = _slotButtons.Length;
            _slotClickActions = new UnityAction[slotCount];
            _shownItemIds = new string[slotCount];
            _shownCounts = new int[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 칸의 번호를 잡게 지역 변수에 담는다.
                int index = i;
                _slotClickActions[i] = () => _bus.Publish(new HotbarSlotTapped(index));
                _shownItemIds[i] = string.Empty;
                _shownCounts[i] = NothingDrawn;
            }
        }

        private void OnEnable()
        {
            for (int i = 0; i < _slotButtons.Length; i++)
            {
                _slotButtons[i].onClick.AddListener(_slotClickActions[i]);
            }

            _bus.Subscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Subscribe<HotbarSelectionChanged>(OnHotbarSelectionChanged);
        }

        private void OnDisable()
        {
            for (int i = 0; i < _slotButtons.Length; i++)
            {
                _slotButtons[i].onClick.RemoveListener(_slotClickActions[i]);
            }

            _bus.Unsubscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Unsubscribe<HotbarSelectionChanged>(OnHotbarSelectionChanged);
        }

        /// <summary>지금 그 칸에 보이는 아이템 id. 빈 칸은 빈 문자열.</summary>
        public string GetItemId(int index)
        {
            return _shownItemIds[index];
        }

        /// <summary>그 칸의 아이콘이 보이면 true.</summary>
        public bool HasIcon(int index)
        {
            return _slotIcons[index].enabled;
        }

        /// <summary>그 칸의 수량 글자. 빈 칸과 도구는 빈 문자열.</summary>
        public string GetCountText(int index)
        {
            return _slotCounts[index].text;
        }

        /// <summary>그 칸에 선택 표시가 보이면 true.</summary>
        public bool IsSelected(int index)
        {
            return _slotSelections[index].enabled;
        }

        private void OnHotbarSlotChanged(HotbarSlotChanged message)
        {
            int index = message.Index;
            if (index < 0 || index >= _slotButtons.Length)
            {
                return;
            }

            // 가방이 바뀔 때마다 모든 칸의 값이 다시 온다. 같은 그림과 같은 켜짐을 다시 넣는 것은 아무 일도 하지 않는다.
            Image icon = _slotIcons[index];
            int count = NoCountShown;
            if (_catalog.TryGetItem(message.ItemId, out ItemDefinition item))
            {
                _shownItemIds[index] = item.Id;
                icon.sprite = item.Icon;
                icon.enabled = true;

                // 쌓이는 아이템만 수량을 보인다 (1개여도). 도구는 글자가 없다.
                if (item.MaxStack > 1)
                {
                    count = message.Count;
                }
            }
            else
            {
                // 빈 칸이거나 목록에 없는 아이템이다. 빈 칸으로 그린다.
                _shownItemIds[index] = string.Empty;
                icon.sprite = null;
                icon.enabled = false;
            }

            if (count == _shownCounts[index])
            {
                return;
            }

            _shownCounts[index] = count;
            _slotCounts[index].text = count == NoCountShown ? string.Empty : count.ToString(CultureInfo.InvariantCulture);
        }

        private void OnHotbarSelectionChanged(HotbarSelectionChanged message)
        {
            for (int i = 0; i < _slotSelections.Length; i++)
            {
                _slotSelections[i].enabled = i == message.SelectedIndex;
            }
        }
    }
}
