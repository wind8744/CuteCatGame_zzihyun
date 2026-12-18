using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.Localization.Tables;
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
    /// 주민에게 건넨 선물 가운데 좋아하는 것만 기록한다. 주민의 만남·호감도와 애완동물의 친구·하트는 저장하지 않고 그 주인에게서 읽는다.
    /// 분류를 다 채우면 그 기념 가구를 가방에 넣어 준다 (받았다는 것은 저장하지 않고, 지금 갖고 있는가로 판정한다).
    /// 다 채워 얻은 자격은 장부에 적어 저장한다 (S18, 섹션 버전 2): 뒤의 빌드가 그 분류에 칸을 더해도 받을 수 있던 기념 가구가 잠기지 않는다.
    /// 자격의 목록이 없던 저장 (버전 1, M11a 까지) 은 켤 때 한 번, 그때의 칸으로 다 찼던 분류의 자격을 채운다. 그 버전의 섹션을 읽었을 때만이다
    /// (섹션이 없거나, 더 새 버전이라 읽지 않았거나, 자격의 목록이 있는 버전을 읽다가 던졌으면 채우지 않는다). 채우기 전의 캡처는 섹션을 쓰지 않는다.
    /// 가방에 쓰는 곳은 그 한 곳뿐이다. 재화·집·호감도·애완동물의 장부는 바꾸지 않는다 (읽기만 한다).
    /// </summary>
    public sealed class AlmanacController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "almanac";
        private const int SaveSectionVersion = AlmanacSaveCodec.CurrentVersion;
        private const int FirstTab = 0;
        private const int NoDay = 0;
        private const int NoMarks = 0;
        private const int TrophyCount = 1;

        [SerializeField] private AlmanacSettings _settings;
        [SerializeField] private DecorSettings _decorSettings;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private EconomyController _economy;
        [SerializeField] private DecorController _decor;
        [SerializeField] private AlmanacPanel _panel;
        [SerializeField] private ResidentController _residents;
        [SerializeField] private PetController _pets;
        [SerializeField] private FriendshipSettings _friendship;
        [SerializeField] private PetSettings _petSettings;

        private EventBus _bus;
        private SaveSystem _saves;
        private AlmanacLedger _ledger;
        private int _tab;

        // Start 의 끝(훑기 뒤)에서 선다. 그 전의 기록(저장 복원, 켤 때의 가방 발행, 훑기)은 알리지 않는다.
        private bool _isLive;

        // 읽은 섹션이 자격의 목록이 없던 버전 (1) 이고, 그때의 칸으로 다 찼던 분류의 자격을 아직 채우지 않았다. Start 가 한 번 채우고 끈다.
        // 그 버전을 받은 RestoreState 만 켠다 (읽다가 던져도 버전은 안다). 버전을 모르는 때에는 꺼져 있다: 섹션이 없거나 (새 게임, 도감 앞의 저장:
        // 그때의 칸으로 "다 찼다"를 본 적이 없다), 더 새 버전이라 SaveSystem 이 복원을 부르지 않았다. 옛 칸의 규칙으로 자격을 잘못 주는 것보다 안 주는 쪽이 안전하다.
        private bool _migratesFirstVersion;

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
            _bus.Subscribe<GiftGiven>(OnGiftGiven);
            _bus.Subscribe<AlmanacClaimRequested>(OnAlmanacClaimRequested);
        }

        private void Start()
        {
            Sweep();

            // 훑은 뒤다: 옛 빌드도 켤 때 훑은 뒤의 기록으로 "다 찼다"를 보였다.
            MarkEarned(_migratesFirstVersion);
            _migratesFirstVersion = false;
            _isLive = true;
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<HotbarSlotChanged>(OnHotbarSlotChanged);
            _bus.Unsubscribe<AlmanacTabRequested>(OnAlmanacTabRequested);
            _bus.Unsubscribe<GiftGiven>(OnGiftGiven);
            _bus.Unsubscribe<AlmanacClaimRequested>(OnAlmanacClaimRequested);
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
            int known = 0;
            switch (entry.Kind)
            {
                case AlmanacCategoryKind.Pets:
                    for (int k = 0; k < _settings.PetCount; k++)
                    {
                        if (_pets.IsFriend(_settings.GetPet(k).Id))
                        {
                            known++;
                        }
                    }

                    return known;

                case AlmanacCategoryKind.Residents:
                    for (int k = 0; k < _settings.ResidentCount; k++)
                    {
                        if (IsMet(_settings.GetResident(k).Id))
                        {
                            known++;
                        }
                    }

                    // 알아낸 선물은 표시 하나하나가 진행이다.
                    return known + _ledger.GiftCount;

                default:
                    for (int k = 0; k < entry.ItemCount; k++)
                    {
                        if (_ledger.HasItem(entry.GetItem(k).Id))
                        {
                            known++;
                        }
                    }

                    return known;
            }
        }

        /// <summary>그 분류에서 채울 칸의 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetTotal(int category)
        {
            AlmanacCategory entry = RequireCategory(category);
            switch (entry.Kind)
            {
                case AlmanacCategoryKind.Pets:
                    return _settings.PetCount;

                case AlmanacCategoryKind.Residents:
                    // 주민을 만나는 것과, 좋아하는 선물을 하나씩 알아내는 것.
                    return _settings.ResidentCount + _ledger.TrackedGiftCount;

                default:
                    return entry.ItemCount;
            }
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
            if (entry.Trophy == null)
            {
                return AlmanacClaimState.Hidden;
            }

            // 가졌는가를 다 찼는가보다 먼저 본다: 갖고 있는 기념 가구가 잠긴 것으로 보이지 않는다.
            if (IsOwned(entry.Trophy.Id))
            {
                return AlmanacClaimState.Owned;
            }

            // 얻은 자격은 그 분류에 칸이 늘어도 남는다.
            return IsComplete(category) || _ledger.HasEarned(entry.Trophy.Id) ? AlmanacClaimState.Ready : AlmanacClaimState.Locked;
        }

        /// <summary>그 아이템이 가방, 출하 상자, 집의 어디든 하나라도 있으면 true. null, 빈 글자, 모르는 id 는 false.</summary>
        public bool IsOwned(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            if (_inventory.CountOf(itemId) > 0 || _economy.CountShipped(itemId) > 0)
            {
                return true;
            }

            // 훑기와 같은 고리다: 넓힌 집의 바닥 전부를 본다 (넓힌 칸에 놓은 것을 놓치면 한 번 더 받아진다).
            int floorCount = _decorSettings.GetFloorCellCount(DecorSettings.ExpandedLevel);
            for (int i = 0; i < floorCount; i++)
            {
                Vector2Int cell = _decorSettings.GetFloorCell(DecorSettings.ExpandedLevel, i);
                if (_decor.TryGetPieceAt(cell, out DecorPiece piece) && piece.ItemId == itemId)
                {
                    return true;
                }
            }

            return false;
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
            // 버전 1 의 섹션을 읽고 그때의 자격을 아직 채우지 않았으면 (Start 앞) 쓰지 않는다: 빈 글자면 SaveSystem 이 직전 섹션 (버전 1) 을 그대로 둔다.
            // 여기서 쓰면 자격이 빈 버전 2 가 되어, 그 파일을 다시 읽을 때 그때의 칸으로 보지 않는다 (받을 수 있던 기념 가구가 잠긴다).
            if (_migratesFirstVersion)
            {
                return string.Empty;
            }

            // 쓰기 직전에 지금 다 찬 분류의 자격을 적는다 (애완동물과 주민의 분류는 그 주인에게서 읽으므로 찬 순간의 이벤트가 없다).
            // Start 앞의 저장에서는 다른 주인이 아직 복원 중일 수 있어 읽지 않는다.
            if (_isLive)
            {
                MarkEarned(false);
            }

            return JsonUtility.ToJson(AlmanacSaveCodec.Capture(_ledger));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 빈 장부로 남고, 원본 파일은 덮어쓰기 전에 보존된다. 그래도 Start 의 훑기는 돈다.
            // 버전부터 정한다 (던지기 전에): 자격의 목록이 없던 버전이면 Start 가 그때의 칸으로 채운다 (다른 주인을 읽어야 해서 여기서 하지 않는다).
            // 자격의 목록이 있는 버전은 읽다가 던져도 그때의 칸으로 보지 않는다.
            _migratesFirstVersion = version <= AlmanacSaveCodec.LastVersionWithoutEarned;

            // 잘못된 JSON 이면 FromJson 이 던지고, 읽을 수 없는 줄이면 코덱이 던진다. 버전 1 의 글자는 자격의 목록이 빈 채로 읽힌다.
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

            var trophyIds = new List<string>();
            for (int c = 0; c < _settings.CategoryCount; c++)
            {
                ItemDefinition trophy = _settings.GetCategory(c).Trophy;
                if (trophy != null)
                {
                    trophyIds.Add(trophy.Id);
                }
            }

            return new AlmanacLedger(itemIds.ToArray(), giftResidentIds.ToArray(), giftItemIds.ToArray(), trophyIds.ToArray());
        }

        // 지금 다 찬 분류의 기념 가구를 받을 자격을 장부에 적는다. 자격은 늘기만 한다 (이미 적힌 것에는 할당이 없다).
        // asFirstVersion 이면 자격의 목록이 없던 저장을 읽은 것이다: 아이템의 분류는 그 저장이 적힌 때의 칸만으로 다 찼는가도 본다.
        private void MarkEarned(bool asFirstVersion)
        {
            for (int c = 0; c < _settings.CategoryCount; c++)
            {
                AlmanacCategory category = _settings.GetCategory(c);
                if (category.Trophy == null)
                {
                    continue;
                }

                if (IsComplete(c) || (asFirstVersion && WasCompleteAtFirstVersion(category)))
                {
                    _ledger.MarkEarned(category.Trophy.Id);
                }
            }
        }

        // 버전 1 의 저장이 적힌 때의 칸 (코덱의 포함 목록에 있고 지금도 그 분류에 있는 칸) 이 하나 이상이고 전부 채워져 있는가.
        // 아이템의 분류만 본다 (다른 분류는 칸이 그대로다). 부르는 쪽이 기념 가구가 있는 분류만 넘긴다.
        private bool WasCompleteAtFirstVersion(AlmanacCategory category)
        {
            if (category.Kind != AlmanacCategoryKind.Items)
            {
                return false;
            }

            int firstCells = 0;
            for (int k = 0; k < category.ItemCount; k++)
            {
                string itemId = category.GetItem(k).Id;
                if (!AlmanacSaveCodec.IsFirstVersionCell(category.Trophy.Id, itemId))
                {
                    continue;
                }

                if (!_ledger.HasItem(itemId))
                {
                    return false;
                }

                firstCells++;
            }

            return firstCells > 0;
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
            StringTable table = GameText.CurrentTable();
            for (int i = 0; i < shownTabs; i++)
            {
                _panel.SetTab(i, GameText.Get(table, TextKeys.AlmanacTab(i)));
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

            int cellCount = _settings.GetCellCount(_tab);
            _panel.SetCellCount(cellCount);
            int shownCells = Mathf.Min(cellCount, _panel.CellCapacity);
            for (int k = 0; k < shownCells; k++)
            {
                switch (category.Kind)
                {
                    case AlmanacCategoryKind.Pets:
                        RefreshPetCell(k);
                        break;

                    case AlmanacCategoryKind.Residents:
                        RefreshResidentCell(k);
                        break;

                    default:
                        ItemDefinition item = category.GetItem(k);
                        _panel.SetCell(k, item.Icon, TextKeys.ItemName(item.Id), string.Empty, _ledger.HasItem(item.Id), NoMarks);
                        break;
                }
            }
        }

        // 친구가 된 동물만 드러난다. 친해지는 중인 것도 실루엣이다.
        private void RefreshPetCell(int cell)
        {
            PetDefinition pet = _settings.GetPet(cell);
            string detail = AlmanacPanel.FormatLevel(
                GameText.CurrentTable(), TextKeys.AlmanacHearts, _pets.GetHearts(pet.Id), GetMaxHearts());
            _panel.SetCell(cell, pet.Portrait, TextKeys.PetName(pet.Id), detail, _pets.IsFriend(pet.Id), NoMarks);
        }

        // 만난 주민만 드러난다. 좋아하는 선물은 표시로 놓이고 알아낸 것만 제 색이다.
        private void RefreshResidentCell(int cell)
        {
            AlmanacResident resident = _settings.GetResident(cell);
            string detail = AlmanacPanel.FormatLevel(
                GameText.CurrentTable(), TextKeys.AlmanacFriendship, _residents.GetLevel(resident.Id), _friendship.MaxLevel);
            _panel.SetCell(cell, resident.Sprite, TextKeys.CatName(resident.Id), detail, IsMet(resident.Id), resident.GiftCount);

            int shownMarks = Mathf.Min(resident.GiftCount, _panel.MarksPerCell);
            for (int g = 0; g < shownMarks; g++)
            {
                ItemDefinition gift = resident.GetGift(g);
                _panel.SetMark(cell, g, gift.Icon, _ledger.HasGift(resident.Id, gift.Id));
            }
        }

        // 말을 걸었거나 선물한 주민이다. 받은 적이 없으면 두 날은 0 이다.
        // 알아낸 선물이 있으면 만난 것이다: 호감도의 복원이 실패해도 선물을 알아낸 주민이 모르는 주민으로 돌아가지 않는다.
        private bool IsMet(string residentId)
        {
            return _residents.GetLastTalkDay(residentId) > NoDay
                || _residents.GetLastGiftDay(residentId) > NoDay
                || _ledger.CountGifts(residentId) > 0;
        }

        // 애완동물의 순수 모델과 같은 식이다 (최대 친밀도를 하트 하나의 친밀도로 나눈다). 나눌 수 없는 값이면 0 이다.
        private int GetMaxHearts()
        {
            int bondPerHeart = _petSettings.BondPerHeart;
            return bondPerHeart > 0 ? _petSettings.MaxBond / bondPerHeart : 0;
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

        // 맛과 무관하게 온다. 좋아하는 선물의 쌍만 기록되고 나머지는 장부가 거른다. 대화 창이 떠 있는 동안이라 도감 창은 닫혀 있다.
        private void OnGiftGiven(GiftGiven message)
        {
            _ledger.MarkGift(message.ResidentId, message.ItemId);
        }

        // 지금 탭의 기념 가구를 가방에 넣는다. 꺼진 버튼도 코드로는 눌릴 수 있으므로 받을 수 있는가를 여기서 다시 본다.
        // 받고 나면 가진 것이 되어, 같은 프레임에 요청이 둘 와도 하나만 받는다. 받았다는 것은 저장하지 않는다.
        private void OnAlmanacClaimRequested(AlmanacClaimRequested message)
        {
            if (!_panel.IsOpen || _tab < 0 || _tab >= CategoryCount)
            {
                return;
            }

            if (GetClaimState(_tab) != AlmanacClaimState.Ready)
            {
                return;
            }

            ItemDefinition trophy = _settings.GetCategory(_tab).Trophy;
            if (!_inventory.CanAdd(trophy, TrophyCount))
            {
                // 받을 수 있는 채로 남는다. 가방을 비우고 다시 누르면 된다.
                _bus.Publish(new InventoryFull());
                return;
            }

            DropEmptySelection();
            _inventory.TryAdd(trophy, TrophyCount);
            _bus.Publish(new AlmanacRewardClaimed());
            Refresh();
        }

        // 빈 칸의 선택만 푼다 (가구를 얻는 다른 길과 같다). 고른 빈 칸에 기념 가구가 들어가 곧바로 놓는 것으로 고른 채가 되지 않는다.
        private void DropEmptySelection()
        {
            int selected = _inventory.SelectedIndex;
            if (selected != Inventory.NoSelection && _inventory.GetCount(selected) == 0)
            {
                _inventory.ToggleSelection(selected);
            }
        }
    }
}
