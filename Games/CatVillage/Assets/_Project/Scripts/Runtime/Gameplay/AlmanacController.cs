using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// 세이브 섹션 "almanac" 의 주인. 가방에 한 번이라도 들어온 아이템을 기록하고 (가방의 칸이 바뀌는 이벤트 하나만 듣는다), 켤 때 가방·집·출하 상자를 훑어 빠진 것을 채우고,
    /// 살아 있는 동안 처음 기록한 것을 버스로 알리고, 도감 창의 내용을 넣는다. 기록의 규칙은 AlmanacLedger 가, 복원 검증은 AlmanacSaveCodec 이 갖는다.
    /// 가방·재화·집의 장부를 바꾸지 않는다 (읽기만 한다).
    /// </summary>
    public sealed class AlmanacController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "almanac";
        private const int SaveSectionVersion = 1;
        private const int FirstTab = 0;

        [SerializeField] private AlmanacSettings _settings;
        [SerializeField] private DecorSettings _decorSettings;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private EconomyController _economy;
        [SerializeField] private DecorController _decor;
        [SerializeField] private AlmanacPanel _panel;

        private EventBus _bus;
        private SaveSystem _saves;
        private AlmanacLedger _ledger;
        private int _tab;

        // Start 의 끝(훑기 뒤)에서 선다. 그 전의 기록(저장 복원, 켤 때의 가방 발행, 훑기)은 알리지 않는다.
        private bool _isLive;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        /// <summary>분류(탭)의 수.</summary>
        public int CategoryCount => _settings.CategoryCount;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 섹션이 없으면(새 게임, 도감이 생기기 전의 저장) 이 빈 장부가 그대로 쓰이고 Start 의 훑기가 지금 가진 것을 채운다.
            _ledger = CreateLedger();

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 다른 MonoBehaviour 를 읽지 않는다 (Awake 순서에 기대지 않는다).
            _saves.Register(this);
        }

        private void OnEnable()
        {
            // 가방의 Start 가 내는 첫 발행을 Start 의 순서와 무관하게 받는다 (모든 OnEnable 이 어느 Start 보다 먼저다).
            _bus.Subscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Subscribe<AlmanacTabRequested>(OnAlmanacTabRequested);
        }

        private void Start()
        {
            Sweep();
            _isLive = true;
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Unsubscribe<AlmanacTabRequested>(OnAlmanacTabRequested);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>그 아이템을 얻은 적이 있으면 true. null, 빈 글자, 칸이 없는 id 는 false.</summary>
        public bool IsItemKnown(string itemId)
        {
            return _ledger.HasItem(itemId);
        }

        /// <summary>그 주민이 그 선물을 좋아한다는 것을 알아냈으면 true. null, 빈 글자, 칸이 없는 쌍은 false.</summary>
        public bool IsGiftKnown(string residentId, string itemId)
        {
            return _ledger.HasGift(residentId, itemId);
        }

        /// <summary>그 분류에서 채워진 칸의 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetProgress(int category)
        {
            AlmanacCategory entry = RequireCategory(category);
            if (entry.Kind != AlmanacCategoryKind.Items)
            {
                return 0;
            }

            int known = 0;
            for (int k = 0; k < entry.ItemCount; k++)
            {
                if (_ledger.HasItem(entry.GetItem(k).Id))
                {
                    known++;
                }
            }

            return known;
        }

        /// <summary>그 분류에서 채울 칸의 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetTotal(int category)
        {
            AlmanacCategory entry = RequireCategory(category);
            return entry.Kind == AlmanacCategoryKind.Items ? entry.ItemCount : 0;
        }

        /// <summary>그 분류의 칸이 전부 채워졌으면 true (칸이 없는 분류는 false). 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public bool IsComplete(int category)
        {
            int total = GetTotal(category);
            return total > 0 && GetProgress(category) == total;
        }

        /// <summary>그 분류의 기념 가구를 받을 수 있는가. 기념 가구가 없는 분류는 Hidden 이다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public AlmanacClaimState GetClaimState(int category)
        {
            AlmanacCategory entry = RequireCategory(category);
            return entry.Trophy == null ? AlmanacClaimState.Hidden : AlmanacClaimState.Locked;
        }

        /// <summary>도감 창을 첫 탭으로 채워 띄우고 닫힐 때까지 기다린다. DayCycle 의 흐름만 부른다 (잠근 뒤에).</summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            // 열 때마다 채운다. 닫힌 사이에 기록이 늘어난다. 마지막 탭을 기억하지 않는다.
            _tab = FirstTab;
            Refresh();
            await _panel.ShowAsync(cancellationToken);
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(AlmanacSaveCodec.Capture(_ledger));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 빈 장부로 남고, 원본 파일은 덮어쓰기 전에 보존된다. 그래도 Start 의 훑기는 돈다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 읽을 수 없는 줄이면 코덱이 던진다. 버전은 1 하나라 version 을 보지 않는다.
            AlmanacSaveData data = JsonUtility.FromJson<AlmanacSaveData>(json);

            // 새 장부에 읽은 뒤 끝에서 바꿔 끼운다. 코덱은 한 번 훑으며 넣으므로 도중에 던지면 앞의 줄이 그 장부에 남는다.
            AlmanacLedger ledger = CreateLedger();
            int skipped = AlmanacSaveCodec.Restore(data, ledger);
            _ledger = ledger;

            // 아이템이나 주민이 사라지면 정상 저장에도 칸이 없는 줄이 남는다. 던지지 않고 건너뛴다.
            if (skipped > 0)
            {
                CatLog.Warn("[Almanac] RestoreAdjusted: 저장된 도감에서 칸이 없는 줄을 건너뛰었다: " + skipped.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 표에서 칸이 있는 아이템과 선물의 쌍을 모아 빈 장부를 만든다.
        private AlmanacLedger CreateLedger()
        {
            var itemIds = new List<string>();
            for (int c = 0; c < _settings.CategoryCount; c++)
            {
                AlmanacCategory category = _settings.GetCategory(c);
                if (category.Kind != AlmanacCategoryKind.Items)
                {
                    continue;
                }

                for (int k = 0; k < category.ItemCount; k++)
                {
                    itemIds.Add(category.GetItem(k).Id);
                }
            }

            var giftResidentIds = new List<string>();
            var giftItemIds = new List<string>();
            for (int r = 0; r < _settings.ResidentCount; r++)
            {
                AlmanacResident resident = _settings.GetResident(r);
                for (int g = 0; g < resident.GiftCount; g++)
                {
                    giftResidentIds.Add(resident.Id);
                    giftItemIds.Add(resident.GetGift(g).Id);
                }
            }

            return new AlmanacLedger(itemIds.ToArray(), giftResidentIds.ToArray(), giftItemIds.ToArray());
        }

        // 지금 가방, 집에 놓인 가구, 출하 상자에 있는 것을 기록한다. 도감이 생기기 전의 저장을 채운다. 몇 번을 불러도 결과가 같다.
        // 장부에 직접 적고 알리지 않는다 (켤 때 이미 가진 것은 새로 얻은 것이 아니다).
        private void Sweep()
        {
            // 가방의 Start 가 내는 발행과 겹치지만 두 Start 의 순서에 기대지 않으려고 둔다.
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                if (_inventory.GetCount(i) > 0)
                {
                    _ledger.MarkItem(_inventory.GetItemId(i));
                }
            }

            // 넓힌 집의 바닥은 처음 집의 바닥을 품는다. 처음 집에서 넓힌 칸을 물어도 조각이 없을 뿐이다.
            int floorCount = _decorSettings.GetFloorCellCount(DecorSettings.ExpandedLevel);
            for (int i = 0; i < floorCount; i++)
            {
                Vector2Int cell = _decorSettings.GetFloorCell(DecorSettings.ExpandedLevel, i);
                if (_decor.TryGetPieceAt(cell, out DecorPiece piece))
                {
                    _ledger.MarkItem(piece.ItemId);
                }
            }

            for (int c = 0; c < _settings.CategoryCount; c++)
            {
                AlmanacCategory category = _settings.GetCategory(c);
                if (category.Kind != AlmanacCategoryKind.Items)
                {
                    continue;
                }

                for (int k = 0; k < category.ItemCount; k++)
                {
                    string itemId = category.GetItem(k).Id;
                    if (_economy.CountShipped(itemId) > 0)
                    {
                        _ledger.MarkItem(itemId);
                    }
                }
            }
        }

        // 창을 지금 탭의 내용으로 채운다. 글자를 만드는 일은 여기서만 일어난다 (창이 열릴 때와 탭을 바꿀 때).
        private void Refresh()
        {
            int categoryCount = CategoryCount;
            _panel.SetTabCount(categoryCount);
            int shownTabs = Mathf.Min(categoryCount, _panel.TabCapacity);
            for (int i = 0; i < shownTabs; i++)
            {
                _panel.SetTab(i, _settings.GetCategory(i).Title);
            }

            if (_tab < 0 || _tab >= shownTabs)
            {
                // 분류가 하나도 없는 표다. 칸도 진행도 없다.
                _panel.SetProgress(0, 0);
                _panel.SetClaim(null, AlmanacClaimState.Hidden);
                _panel.SetCellCount(0);
                return;
            }

            AlmanacCategory category = _settings.GetCategory(_tab);
            _panel.SetSelectedTab(_tab);
            _panel.SetProgress(GetProgress(_tab), GetTotal(_tab));
            _panel.SetClaim(category.Trophy != null ? category.Trophy.Icon : null, GetClaimState(_tab));

            // 물건이 아닌 분류의 칸은 아직 채우지 않는다.
            if (category.Kind != AlmanacCategoryKind.Items)
            {
                _panel.SetCellCount(0);
                return;
            }

            int cellCount = _settings.GetCellCount(_tab);
            _panel.SetCellCount(cellCount);
            int shownCells = Mathf.Min(cellCount, _panel.CellCapacity);
            for (int k = 0; k < shownCells; k++)
            {
                ItemDefinition item = category.GetItem(k);
                _panel.SetCell(k, item.Icon, item.Id, string.Empty, _ledger.HasItem(item.Id), 0);
            }
        }

        private AlmanacCategory RequireCategory(int category)
        {
            if (category < 0 || category >= _settings.CategoryCount)
            {
                throw new ArgumentOutOfRangeException(nameof(category));
            }

            return _settings.GetCategory(category);
        }

        // 가방이 바뀔 때마다 칸의 수만큼 온다. 이미 알거나 칸이 없는 아이템이면 사전 조회 하나로 끝나고 할당도 발행도 없다.
        // 처음 기록한 그 한 번만 알린다 (아이템마다 평생 많아야 한 번). 저장도 창의 갱신도 하지 않는다.
        private void OnHotbarSlotChanged(HotbarSlotChanged message)
        {
            if (message.Count <= 0)
            {
                return;
            }

            if (!_ledger.MarkItem(message.ItemId))
            {
                return;
            }

            if (_isLive)
            {
                _bus.Publish(new AlmanacItemDiscovered(message.ItemId));
            }
        }

        // 닫혀 있거나 없는 탭이면 아무 일도 없다 (닫힌 창을 다시 채우지 않는다).
        private void OnAlmanacTabRequested(AlmanacTabRequested message)
        {
            if (!_panel.IsOpen || message.Index < 0 || message.Index >= CategoryCount)
            {
                return;
            }

            _tab = message.Index;
            Refresh();
        }
    }
}
