using System;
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
    /// 축제의 주인. 날과 시간에서 단계를 내고, 부스의 그림을 바꾸고, 창을 채우고, 출품과 구매를 처리한다.
    /// 세이브 섹션 "festival" 에 표와 마지막 출품을 저장한다. 표와 출품의 규칙은 FestivalLedger 가, 복원 검증은 FestivalSaveCodec 이 갖는다.
    /// 축제의 전날에는 그날 시계가 처음 움직일 때 안내 하나를 낸다 (낸 날은 저장하지 않는다. 켤 때마다 한 번이다).
    /// </summary>
    public sealed class FestivalController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "festival";
        private const int SaveSectionVersion = 1;
        private const int NoPick = -1;
        private const int NoEveDay = 0;

        [SerializeField] private FestivalSettings _settings;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private WorldController _world;
        [SerializeField] private FestivalPanel _panel;

        private EventBus _bus;
        private SaveSystem _saves;
        private FestivalLedger _ledger;
        private int _day = GameCalendar.FirstDay;
        private int _minute;
        private FestivalPhase _phase = FestivalPhase.None;

        // 첫 발행을 했는가. 씬이 뜬 뒤의 첫 시계에는 단계가 None 이어도 한 번 알린다.
        private bool _hasPhase;

        // 지금 지역 인스턴스의 부스가 열린 그림인가. 지역에 들어올 때마다 닫힌 그림에서 다시 시작한다.
        private bool _isBoothOpen;

        // 전날 안내를 낸 날. 저장하지 않는다 (씬을 다시 띄우면 처음 값이다).
        private int _eveNoticeDay = NoEveDay;

        // 창에서 고른 출품 칸. 창을 띄울 때마다 처음 값이다.
        private int _pick = NoPick;

        // 경쟁자의 점수와 줄의 순서. Awake 에서 한 번 만들어 다시 쓴다.
        private int[] _rivalScores;
        private int[] _order;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        /// <summary>가진 표.</summary>
        public int Tickets => _ledger.Tickets;

        /// <summary>지금의 단계 (마지막 ClockChanged 기준).</summary>
        public FestivalPhase Phase => _phase;

        /// <summary>오늘 이미 출품했으면 true.</summary>
        public bool HasEnteredToday => _ledger.HasEntered(_day);

        /// <summary>한 번이라도 출품했으면 true.</summary>
        public bool HasEverEntered => _ledger.EntryDay != FestivalLedger.NoEntryDay;

        /// <summary>오늘이 축제의 전날이고 "내일은 …" 을 이미 알렸으면 true.</summary>
        public bool HasAnnouncedEve => _eveNoticeDay != NoEveDay && _eveNoticeDay == _day;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 섹션이 없으면(새 게임, 축제가 생기기 전의 저장) 이 빈 장부가 그대로 쓰인다.
            _ledger = new FestivalLedger(_settings.MaxTickets);
            _rivalScores = new int[_settings.RivalCount];
            _order = new int[_settings.RivalCount + 1];

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 다른 MonoBehaviour 를 읽지 않는다 (Awake 순서에 기대지 않는다).
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
            _bus.Subscribe<FestivalPickRequested>(OnFestivalPickRequested);
            _bus.Subscribe<FestivalEnterRequested>(OnFestivalEnterRequested);
            _bus.Subscribe<FestivalBuyRequested>(OnFestivalBuyRequested);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            _bus.Unsubscribe<FestivalPickRequested>(OnFestivalPickRequested);
            _bus.Unsubscribe<FestivalEnterRequested>(OnFestivalEnterRequested);
            _bus.Unsubscribe<FestivalBuyRequested>(OnFestivalBuyRequested);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>
        /// 축제가 열려 있으면 창을 채워 띄우고 닫힐 때까지 기다린다.
        /// 아니면 안내 하나(FestivalNotice)를 내고 기다리지 않고 끝난다. DayCycle 의 흐름만 부른다 (잠근 뒤에).
        /// </summary>
        public async Awaitable ShowAsync(CancellationToken cancellationToken)
        {
            // 열려 있지 않은 세 갈래는 첫 await 전에 끝난다. 그래서 흐름의 잠금이 부른 그 호출 안에서 풀린다.
            switch (_phase)
            {
                case FestivalPhase.None:
                    int next = FestivalCalendar.GetNextFestivalDay(_day, _seasons.DaysPerSeason, _settings.DayOfSeason);
                    _bus.Publish(new FestivalNotice(
                        FestivalNoticeKind.Next,
                        GameCalendar.GetSeason(next, _seasons.DaysPerSeason),
                        _settings.DayOfSeason));
                    return;
                case FestivalPhase.Soon:
                    _bus.Publish(new FestivalNotice(FestivalNoticeKind.OpensAt, Today(), _settings.OpenMinute));
                    return;
                case FestivalPhase.Over:
                    _bus.Publish(new FestivalNotice(FestivalNoticeKind.Over, Today(), 0));
                    return;
            }

            if (TodayFestival() == null)
            {
                CatLog.Warn("[Festival] NoFestival: 이 계절의 축제가 설정에 없다: " + Today(), this);
                return;
            }

            // 열 때마다 채운다. 고른 칸을 기억하지 않는다.
            _pick = NoPick;
            Refresh();
            await _panel.ShowAsync(cancellationToken);
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(FestivalSaveCodec.Capture(_ledger));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 빈 장부로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 읽을 수 없는 값이면 코덱이 던진다. 버전은 1 하나라 version 을 보지 않는다.
            FestivalSaveData data = JsonUtility.FromJson<FestivalSaveData>(json);

            // 새 장부에 읽은 뒤 끝에서 바꿔 끼운다.
            var ledger = new FestivalLedger(_settings.MaxTickets);
            int adjusted = FestivalSaveCodec.Restore(data, ledger);
            _ledger = ledger;

            // 상한이 내려가면 정상 저장도 벗어날 수 있다. 던지지 않고 잘라 넣는다.
            if (adjusted > 0)
            {
                CatLog.Warn("[Festival] RestoreAdjusted: 저장된 표가 상한을 넘어 잘라 넣었다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 게임 1분마다 온다. 단계가 그대로면 정수 비교 뒤 돌아간다 (할당 없음).
        private void OnClockChanged(ClockChanged message)
        {
            // 같은 날의 발행이 한 번 더 왔다 = 시계가 그날 안에서 움직였다.
            // 켠 뒤의 첫 발행(_hasPhase 가 false)과 날이 넘어온 발행(날이 다르다)은 false 다.
            // 날짜 상한에서 잔 발행만은 같은 날이라 true 다 (전날인가의 검사가 거른다).
            bool moved = _hasPhase && message.Day == _day;
            _day = message.Day;
            _minute = message.MinuteOfDay;

            // 아래의 "단계가 그대로면 돌아간다"보다 앞이다 (전날의 단계는 내내 None 이다).
            if (moved)
            {
                AnnounceEve();
            }

            FestivalPhase phase = FestivalCalendar.GetPhase(
                _day, _minute, _seasons.DaysPerSeason, _settings.DayOfSeason, _settings.OpenMinute, _settings.CloseMinute);
            if (_hasPhase && phase == _phase)
            {
                return;
            }

            _phase = phase;
            _hasPhase = true;
            _bus.Publish(new FestivalPhaseChanged(phase));
            ApplyBooth();
        }

        // 새 지역 인스턴스는 닫힌 그림이다. 지금 단계에 맞게 다시 바꾼다.
        private void OnRegionEntered(RegionEntered message)
        {
            _isBoothOpen = false;
            ApplyBooth();
        }

        // 창의 출품 칸이 눌렸다. 같은 칸을 다시 누르면 고름을 푼다.
        private void OnFestivalPickRequested(FestivalPickRequested message)
        {
            // 창 밖에서 온 요청은 버린다 (흐름 밖에서 고름이 바뀌지 않는다).
            if (!_panel.IsOpen)
            {
                return;
            }

            // 실제 플레이에서는 닿지 않는다 (창이 뜬 동안 시계가 멎는다). 테스트와 디버그가 시계를 닫는 시간 뒤로 넘겼을 때다.
            if (_phase != FestivalPhase.Open)
            {
                _bus.Publish(new FestivalNotice(FestivalNoticeKind.Over, Today(), 0));
                return;
            }

            FestivalDefinition festival = TodayFestival();
            if (festival == null)
            {
                return;
            }

            // 결과가 보이는 동안에는 고르지 못한다.
            if (_ledger.HasEntered(_day))
            {
                return;
            }

            int index = message.Entry;
            if (index < 0 || index >= EntryLimit(festival))
            {
                return;
            }

            if (_inventory.CountOf(festival.GetEntry(index).Id) == 0)
            {
                return;
            }

            _pick = index == _pick ? NoPick : index;
            Refresh();
        }

        // 창의 Enter 가 눌렸다. 고른 것 하나를 가방에서 빼고, 등수를 내고, 표를 넣는다. 하루에 한 번이다.
        private void OnFestivalEnterRequested(FestivalEnterRequested message)
        {
            // 창 밖에서 온 요청은 버린다 (흐름 밖에서 가방과 표가 바뀌지 않는다).
            if (!_panel.IsOpen)
            {
                return;
            }

            // 실제 플레이에서는 닿지 않는다 (창이 뜬 동안 시계가 멎는다). 테스트와 디버그가 시계를 닫는 시간 뒤로 넘겼을 때다.
            if (_phase != FestivalPhase.Open)
            {
                _bus.Publish(new FestivalNotice(FestivalNoticeKind.Over, Today(), 0));
                return;
            }

            FestivalDefinition festival = TodayFestival();
            if (festival == null)
            {
                return;
            }

            // 물건을 빼기 전에 막는다 (뺀 뒤에 장부가 던지면 물건만 사라진다). 같은 프레임의 둘째 요청은 아래의 고름 검사에서도 걸린다.
            if (_ledger.HasEntered(_day))
            {
                return;
            }

            // 창이 뜬 채 날이 바뀌었으면 고른 번호가 새 목록의 밖일 수 있다.
            DropStalePick(festival);
            if (_pick == NoPick)
            {
                return;
            }

            ItemDefinition item = festival.GetEntry(_pick);
            int slot = FindSlot(item.Id);
            if (slot < 0)
            {
                return;
            }

            // 고른 칸(핫바의 선택)은 그대로 둔다. 빈 칸에 남아도 된다.
            if (!_inventory.TryRemoveAt(slot, 1))
            {
                return;
            }

            // 점수는 그 물건의 파는 값이다.
            int score = item.SellPrice;
            FillRivals(_day, festival);
            int rank = FestivalJudge.Rank(score, _rivalScores);
            int tickets = _settings.GetRankTickets(rank);
            _ledger.Enter(_day, score, tickets);
            _pick = NoPick;
            Refresh();

            // 창이 결과를 보인 뒤에 한 번 낸다. 다시 열어 그리는 결과(Refresh)는 내지 않는다.
            _bus.Publish(new FestivalJudged(rank, _rivalScores.Length + 1, tickets));
        }

        // 가게의 Buy 가 눌렸다. 순서: 값 → 자리 → 빼기 → 빈 선택 풀기 → 넣기 → 새로 그리기 → 알림.
        private void OnFestivalBuyRequested(FestivalBuyRequested message)
        {
            // 창 밖에서 온 요청은 버린다 (흐름 밖에서 가방과 표가 바뀌지 않는다).
            if (!_panel.IsOpen)
            {
                return;
            }

            // 실제 플레이에서는 닿지 않는다 (창이 뜬 동안 시계가 멎는다). 테스트와 디버그가 시계를 닫는 시간 뒤로 넘겼을 때다.
            if (_phase != FestivalPhase.Open)
            {
                _bus.Publish(new FestivalNotice(FestivalNoticeKind.Over, Today(), 0));
                return;
            }

            FestivalDefinition festival = TodayFestival();
            if (festival == null)
            {
                return;
            }

            int row = message.Row;
            if (row < 0 || row >= Math.Min(festival.PrizeCount, _panel.PrizeCapacity))
            {
                return;
            }

            ItemDefinition item = festival.GetPrize(row);
            int cost = festival.GetPrizeCost(row);
            if (_ledger.Tickets < cost)
            {
                _bus.Publish(new FestivalNotice(FestivalNoticeKind.NoTickets, Today(), cost));
                return;
            }

            if (!_inventory.CanAdd(item, 1))
            {
                _bus.Publish(new InventoryFull());
                return;
            }

            _ledger.TrySpend(cost);

            // 고른 빈 칸에 가구가 들어와 다음 동작이 그것을 놓지 않게 한다.
            DropEmptySelection();
            _inventory.TryAdd(item, 1);
            Refresh();
            _bus.Publish(new FestivalNotice(FestivalNoticeKind.Bought, Today(), cost));
        }

        private Season Today()
        {
            return GameCalendar.GetSeason(_day, _seasons.DaysPerSeason);
        }

        private FestivalDefinition TodayFestival()
        {
            return _settings.GetFestival(Today());
        }

        // 창의 칸 수와 설정의 줄 수 가운데 작은 쪽.
        private int EntryLimit(FestivalDefinition festival)
        {
            return Math.Min(festival.EntryCount, _panel.EntryCapacity);
        }

        // 그 축제 날의 경쟁자 점수를 날짜에서 다시 낸다 (저장하지 않는다).
        private void FillRivals(int day, FestivalDefinition festival)
        {
            for (int i = 0; i < _rivalScores.Length; i++)
            {
                _rivalScores[i] = FestivalJudge.RivalScore(day, i, _settings.Seed, festival.GetRivalMin(i), festival.GetRivalMax(i));
            }
        }

        // 가방에서 그 물건이 든 첫 칸. 없으면 -1. 같은 물건이 두 칸에 나뉘어 있으면 앞의 칸에서 뺀다.
        private int FindSlot(string itemId)
        {
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                if (_inventory.GetItemId(i) == itemId && _inventory.GetCount(i) > 0)
                {
                    return i;
                }
            }

            return -1;
        }

        // 창이 뜬 채 날이 바뀌어 고른 번호가 새 목록의 밖이 되거나 가방에 없는 것을 가리키면 버린다.
        private void DropStalePick(FestivalDefinition festival)
        {
            if (_pick != NoPick && (_pick >= EntryLimit(festival) || _inventory.CountOf(festival.GetEntry(_pick).Id) == 0))
            {
                _pick = NoPick;
            }
        }

        // 빈 칸의 선택만 푼다. 무엇이 든 칸의 선택은 그대로다. 가구를 가방에 넣기 직전에, 넣을 수 있음을 확인한 뒤에 부른다.
        private void DropEmptySelection()
        {
            int selected = _inventory.SelectedIndex;
            if (selected != Inventory.NoSelection && _inventory.GetCount(selected) == 0)
            {
                _inventory.ToggleSelection(selected);
            }
        }

        // 지금 지역의 부스를 단계에 맞는 그림으로 바꾼다. 부스가 없는 지역에서는 바꿀 타일이 없어 아무 일도 없다.
        private void ApplyBooth()
        {
            Region region = _world.CurrentRegion;
            if (region == null)
            {
                return;
            }

            bool want = _phase == FestivalPhase.Open;
            if (want == _isBoothOpen)
            {
                return;
            }

            if (_settings.ClosedTile == null || _settings.OpenTile == null)
            {
                return;
            }

            region.SwapTerrainTile(
                want ? _settings.ClosedTile : _settings.OpenTile,
                want ? _settings.OpenTile : _settings.ClosedTile);
            _isBoothOpen = want;
        }

        // 창을 채운다. 창이 닫혀 있어도 채운다 (띄우기 전에 부른다). 그 밖에서는 창이 떠 있을 때만 부른다.
        // 결과의 표 수는 저장하지 않고 등수에서 다시 낸다.
        private void Refresh()
        {
            FestivalDefinition festival = TodayFestival();
            if (festival == null)
            {
                return;
            }

            StringTable table = GameText.CurrentTable();
            _panel.SetTitle(GameText.Get(table, TextKeys.FestivalTitle(Today())));
            _panel.SetTickets(_ledger.Tickets);

            // 왼쪽: 오늘 출품했으면 결과의 줄, 아니면 출품 칸.
            if (_ledger.HasEntered(_day))
            {
                FillRivals(_day, festival);
                FestivalJudge.Order(_ledger.EntryScore, _rivalScores, _order);
                int rank = FestivalJudge.Rank(_ledger.EntryScore, _rivalScores);
                for (int row = 0; row < _order.Length; row++)
                {
                    int who = _order[row];
                    if (who == FestivalJudge.PlayerRow)
                    {
                        _panel.SetResult(row, GameText.Get(table, TextKeys.FestivalYou), _ledger.EntryScore, true, _settings.GetRankTickets(rank));
                    }
                    else
                    {
                        _panel.SetResult(
                            row, GameText.Get(table, TextKeys.CatName(_settings.GetRivalName(who))), _rivalScores[who], false, 0);
                    }
                }

                _panel.ShowResults();
            }
            else
            {
                DropStalePick(festival);
                int count = EntryLimit(festival);
                _panel.SetEntryCount(count);
                bool any = false;
                for (int i = 0; i < count; i++)
                {
                    ItemDefinition item = festival.GetEntry(i);
                    int have = _inventory.CountOf(item.Id);
                    any |= have > 0;
                    _panel.SetEntry(i, item.Icon, item.SellPrice, have);
                }

                _panel.SetSelectedEntry(_pick);
                _panel.SetHint(_pick != NoPick ? string.Empty : (any ? GameText.Get(table, TextKeys.FestivalHintPick) : GameText.Get(table, TextKeys.FestivalHintEmpty)));
                _panel.SetEnterEnabled(_pick != NoPick);
                _panel.ShowEntries();
            }

            // 오른쪽: 그 축제의 가게.
            int rows = Math.Min(festival.PrizeCount, _panel.PrizeCapacity);
            _panel.SetPrizeCount(rows);
            for (int r = 0; r < rows; r++)
            {
                int cost = festival.GetPrizeCost(r);
                ItemDefinition prize = festival.GetPrize(r);

                // 이름은 표에서 꺼낸다. 창을 채울 때만 불린다 (프레임마다가 아니다).
                _panel.SetPrize(r, prize.Icon, GameText.Get(table, TextKeys.ItemName(prize.Id)), cost, _ledger.Tickets >= cost);
            }
        }

        // 축제 전날의 안내. 분마다 불리므로 정수 비교 하나로 끝낸다 (할당 없음). 그 계절의 축제가 설정에 있는가는 글자를 만드는 쪽이 본다.
        private void AnnounceEve()
        {
            if (_eveNoticeDay == _day)
            {
                return;
            }

            if (!FestivalCalendar.IsFestivalEve(_day, _seasons.DaysPerSeason, _settings.DayOfSeason))
            {
                return;
            }

            _eveNoticeDay = _day;

            // 안내에 싣는 계절은 오늘이 아니라 내일의 계절이다.
            _bus.Publish(new FestivalNotice(
                FestivalNoticeKind.Eve,
                GameCalendar.GetSeason(_day + 1, _seasons.DaysPerSeason),
                _settings.DayOfSeason));
        }
    }
}
