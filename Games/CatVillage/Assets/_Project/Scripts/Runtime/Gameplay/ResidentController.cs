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
using CatGames.Cats;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "residents" 의 주인. 주민마다의 호감도를 갖고, 지금 지역과 시각에 맞춰 주민을 놓거나 걷게 하고,
    /// 대화와 선물을 실행해 대사 창을 띄운다. 주민의 위치는 저장하지 않는다: 시각과 일과에서 정해진다.
    /// 호감도가 오르면 그 주민의 머리에서 하트가 떠오른다 (M10e S10b). 머리가 대사 창에 가려지면 창의 윗변에서 떠오른다: 소리를 끈 사람에게도 보인다.
    /// 규칙은 Friendship 과 ResidentRules 가, 복원 검증은 ResidentSaveCodec 이 갖는다.
    /// </summary>
    public sealed class ResidentController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "residents";
        private const int SaveSectionVersion = 1;
        private const int NoSlot = -1;
        private const int NoDay = 0;
        private const int NoIndex = -1;

        [SerializeField] private FriendshipSettings _settings;
        [SerializeField] private WorldController _world;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private ModalPanel _dialogue;
        [SerializeField] private Resident[] _residents;

        [Header("Hearts when the friendship rises")]
        [SerializeField] private HeartPops _hearts;
        [SerializeField] private CreatureFeelSettings _feel;
        [Tooltip("The dialogue plate. Hearts never start below its top edge.")]
        [SerializeField] private RectTransform _dialogueWindow;
        [SerializeField] private Camera _view;

        private readonly GridPathfinder _pathfinder = new GridPathfinder();
        private readonly List<Vector2Int> _cellPath = new List<Vector2Int>();
        private readonly List<Vector3> _worldPath = new List<Vector3>();

        private EventBus _bus;
        private SaveSystem _saves;
        private Friendship _friendship;

        // 주민마다 지금 따르는 시간대 번호. 나와 있지 않으면 NoSlot.
        private int[] _slots;

        // 마지막 RegionEntered 의 지역.
        private string _regionId;

        // 마지막 ClockChanged 의 날짜와 분. 아직 받지 못했으면 날짜가 NoDay 다.
        private int _day = NoDay;
        private int _minute;

        public int ResidentCount => _residents.Length;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 섹션이 없으면(새 게임, 주민이 생기기 전의 저장) 이 0점들이 그대로 쓰인다.
            _friendship = CreateFriendship();
            _slots = new int[_residents.Length];
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = NoSlot;
            }

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 주민 오브젝트를 건드리지 않는다 (직렬화된 값만 읽는다).
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>그 id 의 주민 번호. 없으면 -1.</summary>
        public int IndexOf(string residentId)
        {
            return _friendship.IndexOf(residentId);
        }

        /// <summary>그 번호의 주민의 자세 그림 모음. 범위 밖이면 IndexOutOfRangeException.</summary>
        public CatPoseSet GetPoses(int index)
        {
            return _residents[index].Poses;
        }

        /// <summary>
        /// 그 번호의 주민이 그 분에 어느 지역에 있고 집 안인지. 일과에서 정해지므로 지금 떠 있지 않은 지역의 주민도 안다.
        /// 그 분에 나오지 않는 주민(일과가 비었다)이면 false. 할당이 없다.
        /// </summary>
        public bool TryGetWhereabouts(int index, int minuteOfDay, out string regionId, out bool isIndoors)
        {
            ResidentDefinition definition = _residents[index].Definition;
            int slot = definition.FindSlot(minuteOfDay);
            if (slot < 0)
            {
                regionId = string.Empty;
                isIndoors = false;
                return false;
            }

            regionId = definition.RegionId;
            isIndoors = definition.IsSlotIndoors(slot);
            return true;
        }

        /// <summary>그 번호의 주민이 지금 지역에 나와 있으면 true 이고 그 선 자리 (월드). 실내이거나 다른 지역이면 false. 할당이 없다.</summary>
        public bool TryGetPosition(int index, out Vector3 position)
        {
            Resident resident = _residents[index];
            position = resident.transform.position;
            return resident.gameObject.activeInHierarchy;
        }

        /// <summary>그 번호의 주민. 안내가 그림의 윗변을 잴 때 쓴다 (Region.TargetArea). 범위 밖이면 IndexOutOfRangeException.</summary>
        public Resident GetResident(int index)
        {
            return _residents[index];
        }

        /// <summary>주민 누구와든 말한 적이 있으면 true. 할당이 없다.</summary>
        public bool HasTalkedToAnyone()
        {
            for (int i = 0; i < _friendship.Count; i++)
            {
                if (_friendship.GetLastTalkDay(i) != Friendship.NeverDay)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>주민 누구에게든 선물한 적이 있으면 true. 할당이 없다.</summary>
        public bool HasGiftedAnyone()
        {
            for (int i = 0; i < _friendship.Count; i++)
            {
                if (_friendship.GetLastGiftDay(i) != Friendship.NeverDay)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 주민의 호감도 점수. 모르는 id 는 0.</summary>
        public int GetPoints(string residentId)
        {
            int index = IndexOf(residentId);
            return index == NoIndex ? 0 : _friendship.GetPoints(index);
        }

        /// <summary>그 주민의 호감도 단계. 모르는 id 는 0.</summary>
        public int GetLevel(string residentId)
        {
            int index = IndexOf(residentId);
            return index == NoIndex ? 0 : _friendship.GetLevel(index);
        }

        /// <summary>그 주민이 마지막으로 대화 점수를 받은 날. 받은 적이 없거나 모르는 id 는 0.</summary>
        public int GetLastTalkDay(string residentId)
        {
            int index = IndexOf(residentId);
            return index == NoIndex ? 0 : _friendship.GetLastTalkDay(index);
        }

        /// <summary>그 주민이 마지막으로 선물을 받은 날. 받은 적이 없거나 모르는 id 는 0.</summary>
        public int GetLastGiftDay(string residentId)
        {
            int index = IndexOf(residentId);
            return index == NoIndex ? 0 : _friendship.GetLastGiftDay(index);
        }

        /// <summary>
        /// 그 주민과 대화한다. 그날의 첫 대화면 점수를 주고 대사 창을 띄운다. 고른 것이 수확물이고 그날 선물을 받지 않았으면 창에 "주기" 버튼(든 것의 그림)이 보이고,
        /// 누르면 그때 선물이다: 하나가 가방에서 빠지고 취향만큼 점수가 오르고 같은 창에 고마움의 대사가 뜬다. 주지 않고 닫으면 선물은 없다.
        /// 대화의 점수는 첫 await 앞에서 바뀐다. 창이 닫힐 때까지 기다린다. 모르는 번호나 보이지 않는 주민이면 아무것도 하지 않고 곧바로 끝난다.
        /// DayCycle 의 대화 흐름만 부른다 (잠근 뒤에).
        /// </summary>
        public async Awaitable TalkAsync(int residentIndex, int day, CancellationToken cancellationToken)
        {
            if (residentIndex < 0 || residentIndex >= _residents.Length)
            {
                return;
            }

            // 다른 지역에 있거나 집 안이다.
            Resident resident = _residents[residentIndex];
            if (!resident.gameObject.activeInHierarchy)
            {
                return;
            }

            ResidentDefinition definition = resident.Definition;
            StringTable table = GameText.CurrentTable();

            // 평소의 대화. 그날 처음일 때만 점수가 늘고, 대사는 점수를 준 뒤의 단계로 고른다.
            int levelBefore = _friendship.GetLevel(residentIndex);
            _friendship.Talk(residentIndex, day, _settings.TalkPoints);
            PublishIfRaised(residentIndex, levelBefore);
            int lineIndex = definition.GetLineIndex(_friendship.GetLevel(residentIndex), day);
            string line = lineIndex < 0 ? string.Empty : GameText.Get(table, TextKeys.Dialogue(definition.Id, lineIndex));
            string title = GameText.Get(table, TextKeys.CatName(definition.Id));

            // 창을 띄우는 순간 든 것으로 "주기" 를 보일지 정한다. 주는 것은 누른 순간이고, 그때 다시 확인한다 (GiveSelected).
            ItemDefinition offered = _inventory.SelectedItem;
            bool canGive = IsGift(offered) && _friendship.CanGift(residentIndex, day);

            // 창이 떠 있는 동안 세 마리가 다 선다. 창이 어떻게 닫히든 다시 걷는다. 말을 건 주민은 잠깐 기뻐한다.
            // Cheer 도 try 안에 둔다. 거기서 던져도 세 마리가 선 채로 남지 않는다.
            SetAllPaused(true);
            try
            {
                resident.Cheer();
                _dialogue.SetSecondary(canGive, canGive ? offered.Icon : null);
                bool closed = await _dialogue.ShowAsync(title, FormatBody(table, line, residentIndex), cancellationToken);
                if (closed || !TryGive(residentIndex, day, definition, offered, table, out string giftLine))
                {
                    return;
                }

                // 같은 창에 고마움의 대사를 띄운다. 이번에는 "주기" 가 없다.
                resident.Cheer();
                _dialogue.SetSecondary(false, null);
                await _dialogue.ShowAsync(title, FormatBody(table, giftLine, residentIndex), cancellationToken);
            }
            finally
            {
                // 씬이 내려가는 중이면 풀 것이 없다.
                if (this != null)
                {
                    SetAllPaused(false);
                    _dialogue.SetSecondary(false, null);
                }
            }
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(ResidentSaveCodec.Capture(_friendship));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 모두 0점으로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 이 주인이 쓰지 않는 값이면 코덱이 던진다. 버전은 1 하나라 version 을 보지 않는다.
            ResidentsSaveData data = JsonUtility.FromJson<ResidentsSaveData>(json);

            // 새 모델에 읽은 뒤 끝에서 바꿔 끼운다. 도중에 던져도 지금 호감도는 건드려지지 않는다.
            Friendship restored = CreateFriendship();
            int adjusted = ResidentSaveCodec.Restore(data, restored);
            _friendship = restored;

            // 주민이 사라지거나 상한이 줄면 정상 저장도 벗어난다. 던지지 않고 고쳐 읽는다.
            if (adjusted > 0)
            {
                CatLog.Warn("[Residents] RestoreAdjusted: 저장된 호감도에서 쓸 수 없는 값을 건너뛰거나 고쳤다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 선물이 될 수 있는 것: 수확물(채집물·물고기·동물 산물 포함)만이다. 씨앗, 도구, 가구, 요리는 아니다.
        private static bool IsGift(ItemDefinition item)
        {
            return item != null && item.Kind == ItemKind.Produce;
        }

        // "주기" 를 누른 순간의 선물. 창을 띄운 뒤 든 것이 바뀌었거나(그 사이에 고를 수 없지만) 그날 이미 받았으면 주지 않는다.
        // 던질 수 있는 것을 전부 먼저 구한다. 가방에서 빠졌을 때만 점수와 받은 날이 바뀐다 (전부 아니면 전무).
        private bool TryGive(
            int residentIndex, int day, ResidentDefinition definition, ItemDefinition offered, StringTable table, out string giftLine)
        {
            giftLine = null;
            ItemDefinition held = _inventory.SelectedItem;
            if (held != offered || !IsGift(held) || !_friendship.CanGift(residentIndex, day))
            {
                return false;
            }

            GiftTaste taste = definition.GetTaste(held.Id);
            int points = _settings.GetGiftPoints(taste);
            string line = GameText.Get(table, TextKeys.GiftLine(definition.Id, (int)taste));
            if (!_inventory.TryConsumeSelected())
            {
                return false;
            }

            int levelBefore = _friendship.GetLevel(residentIndex);
            _friendship.Gift(residentIndex, day, points);
            _bus.Publish(new GiftGiven(definition.Id, held.Id));
            _bus.Publish(new GiftReacted(definition.Id, held.Id, taste));
            PublishIfRaised(residentIndex, levelBefore);
            giftLine = line;
            return true;
        }

        // 점수를 준 뒤에 부른다. 단계가 올랐으면 한 번 알리고 하트를 띄운다 (두 단계를 넘어도 한 번이다).
        private void PublishIfRaised(int residentIndex, int levelBefore)
        {
            int level = _friendship.GetLevel(residentIndex);
            if (level > levelBefore)
            {
                _bus.Publish(new FriendshipLevelRaised(_friendship.GetId(residentIndex), level, _friendship.MaxLevel));
                PopHearts(_residents[residentIndex]);
            }
        }

        // 말을 건 고양이보다 아래에 선 주민과 지역의 아랫변에 선 주민은 창에 가려진다. 창은 화면 위의 캔버스(Overlay)라 월드 좌표가 곧 화면 픽셀이다.
        private void PopHearts(Resident resident)
        {
            Vector3 at = resident.HeadTop;
            Vector3 edge = _dialogueWindow.TransformPoint(new Vector3(0f, _dialogueWindow.rect.yMax, 0f));
            at.y = Mathf.Max(at.y, _view.ScreenToWorldPoint(edge).y);
            _hearts.Pop(at, _feel.FavoriteHearts, _feel.HeartUpScale);
        }

        private string FormatBody(StringTable table, string line, int residentIndex)
        {
            return DialogueFormatter.FormatBody(table, line, _friendship.GetLevel(residentIndex), _friendship.MaxLevel);
        }

        // 이 빌드의 주민을 씬의 순서대로 전부 0점으로 등록한다. 그 순서가 번호이고 저장 순서다.
        private Friendship CreateFriendship()
        {
            var friendship = new Friendship(_settings.PointsPerLevel, _settings.MaxLevel);
            for (int i = 0; i < _residents.Length; i++)
            {
                friendship.Register(_residents[i].Id);
            }

            return friendship;
        }

        // 새 지역 인스턴스가 떠 있고 고양이가 놓인 뒤에 불린다.
        private void OnRegionEntered(RegionEntered message)
        {
            _regionId = message.RegionId;
            Region region = _world.CurrentRegion;
            for (int i = 0; i < _residents.Length; i++)
            {
                Resident resident = _residents[i];
                if (region == null || resident.Definition.RegionId != _regionId)
                {
                    // 이 지역의 주민이 아니다. 걷던 길을 버리고 끈다.
                    resident.Hide();
                    _slots[i] = NoSlot;
                    continue;
                }

                // 새 인스턴스마다 다시 알린다 (옛 인스턴스는 파괴된다).
                region.AddVisitor(resident);
                if (_day != NoDay)
                {
                    PlaceBySlot(i, region);
                }
                else
                {
                    // 시계를 아직 모른다. 첫 ClockChanged 가 놓는다.
                    _slots[i] = NoSlot;
                }
            }
        }

        // 분이 넘어갈 때, 시작할 때, 시각을 바로 바꿀 때, 날이 넘어갈 때 불린다. 길을 찾지 않는 호출에는 할당이 없다.
        private void OnClockChanged(ClockChanged message)
        {
            bool isNewDay = message.Day != _day;
            _day = message.Day;
            _minute = message.MinuteOfDay;

            Region region = _world.CurrentRegion;
            if (region == null)
            {
                return;
            }

            for (int i = 0; i < _residents.Length; i++)
            {
                ResidentDefinition definition = _residents[i].Definition;
                if (definition.RegionId != _regionId)
                {
                    // 이 지역의 주민이 아니다 (꺼져 있다).
                    continue;
                }

                int slot = definition.FindSlot(_minute);
                if (isNewDay || _slots[i] == NoSlot)
                {
                    // 날이 바뀌면 걷지 않고 그 분의 자리에 놓는다. 그 순간은 언제나 화면이 검다.
                    PlaceBySlot(i, region);
                }
                else if (slot != _slots[i])
                {
                    WalkToSlot(i, slot, region);
                }
            }
        }

        private void PlaceBySlot(int index, Region region)
        {
            Resident resident = _residents[index];
            ResidentDefinition definition = resident.Definition;
            int slot = definition.FindSlot(_minute);
            _slots[index] = slot;
            if (slot < 0)
            {
                // 일과가 없는 주민은 나오지 않는다.
                resident.Hide();
                return;
            }

            resident.Place(region.CellToWorld(definition.GetSlotCell(slot)), !definition.IsSlotIndoors(slot));
        }

        private void WalkToSlot(int index, int slot, Region region)
        {
            Resident resident = _residents[index];
            ResidentDefinition definition = resident.Definition;
            _slots[index] = slot;
            Vector2Int start = region.WorldToCell(resident.transform.position);
            Vector2Int goal = definition.GetSlotCell(slot);
            bool isIndoors = definition.IsSlotIndoors(slot);
            if (start == goal || !_pathfinder.TryFindPath(region.WalkGrid, start, goal, _cellPath))
            {
                // 이미 그 칸이거나 길이 없다.
                resident.Place(region.CellToWorld(goal), !isIndoors);
                return;
            }

            // 칸과 칸 사이를 걷던 중이면 먼저 지금 칸의 중심으로 돌아간다 (PlayerController 와 같다).
            _worldPath.Clear();
            _worldPath.Add(region.CellToWorld(start));
            for (int i = 0; i < _cellPath.Count; i++)
            {
                _worldPath.Add(region.CellToWorld(_cellPath[i]));
            }

            resident.Walk(_worldPath, isIndoors);
        }

        private void SetAllPaused(bool isPaused)
        {
            for (int i = 0; i < _residents.Length; i++)
            {
                // 파괴된 주민은 건너뛴다.
                if (_residents[i] != null)
                {
                    _residents[i].SetPaused(isPaused);
                }
            }
        }
    }
}
