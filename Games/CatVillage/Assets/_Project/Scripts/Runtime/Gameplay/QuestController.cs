using System;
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
    /// 세이브 섹션 "quest" 의 주인. 의뢰 묶음 하나의 진행을 갖고, 가방과 재화에서 낼 수 있는 만큼 받아 적고, 다 차면 완수한다.
    /// 아이템은 있는 만큼 받고, 재화는 아이템이 다 찬 뒤 남은 것을 한 번에 낼 수 있을 때만 받는다 (나눠 받지 않는다).
    /// 게시판 창의 내용은 여기서 밀어 넣는다. 규칙은 QuestProgress 가, 복원 검증은 QuestSaveCodec 이 갖는다.
    /// </summary>
    public sealed class QuestController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "quest";
        private const int SaveSectionVersion = 1;

        // 정산에서 Barn restored! 줄의 순서 값. Collected(8) 아래, Shipped·Earned(10) 위다.
        private const int CompletedLineOrder = 9;

        [SerializeField] private QuestDefinition _quest;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private EconomyController _economy;
        [SerializeField] private QuestBoardPanel _board;
        [SerializeField] private GuideController _guide;

        private EventBus _bus;
        private SaveSystem _saves;
        private QuestProgress _progress;

        // 마지막 ClockChanged 의 날짜. 완수한 날로 적히고, 상자가 줄마다 남기기 시작하는 날을 본다.
        private int _day = GameClock.FirstDay;

        // 게임을 연 뒤 게시판 창을 띄웠다. 저장하지 않는다: 껐다 켠 뒤에는 안내의 장부가 안다.
        private bool _hasShownBoard;

        /// <summary>
        /// 이 사람이 의뢰를 알면 true: 게시판을 열어 봤거나 무엇이든 냈다. 되돌아가지 않는다. 안내를 꺼 두어도 같다.
        /// 장부가 없는 저장 (안내가 생기기 전의 것) 은 게시판을 열어 봤는지 적지 않으므로 아는 것으로 친다.
        /// </summary>
        public bool IsKnown => _hasShownBoard || _guide.RemembersQuest || HasDelivered();

        /// <summary>의뢰를 완수했으면 true. 되돌아가지 않는다.</summary>
        public bool IsComplete => _progress.IsComplete;

        /// <summary>완수한 날짜. 아직이면 0.</summary>
        public int CompletedDay => _progress.CompletedDay;

        /// <summary>아이템 줄의 수.</summary>
        public int EntryCount => _progress.EntryCount;

        /// <summary>지금까지 낸 재화. 0 이거나 필요한 재화 전부다.</summary>
        public int DeliveredCoins => _progress.DeliveredCoins;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 섹션이 없으면(새 게임, 의뢰가 생기기 전의 저장) 이 빈 진행이 그대로 쓰인다.
            _progress = CreateProgress();

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 그래서 맨 끝이다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<QuestDeliverRequested>(OnQuestDeliverRequested);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<DayEnded>(OnDayEnded);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<QuestDeliverRequested>(OnQuestDeliverRequested);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<DayEnded>(OnDayEnded);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>index 번째 줄에 지금까지 낸 수. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public int GetDelivered(int index)
        {
            return _progress.GetDelivered(index);
        }

        /// <summary>
        /// 출하 상자가 index 번째 줄의 아이템을 남기면 true (결정 201): 무엇이든 냈거나, 의뢰를 알고 그 줄의 날 (QuestDefinition.GetKeepFromDay) 이 됐다.
        /// 게시판을 일찍 본 것만으로 첫 수입이 막히지 않게 작물은 며칠을 둔다. 안내는 이것이 true 인 줄만 모으고 내게 한다: 모으라 한 것을 상자가 가져가는 때가 없다.
        /// 안내가 생기기 전의 저장은 날을 보지 않고 남긴다. 되돌아가지 않는다. 할당이 없다. 범위 밖이면 ArgumentOutOfRangeException.
        /// </summary>
        public bool IsKeeping(int index)
        {
            return HasDelivered() || _guide.IsFromBeforeGuide || (IsKnown && _day >= _quest.GetKeepFromDay(index));
        }

        /// <summary>출하 상자가 남길 수: 의뢰가 그 아이템을 더 바라는 만큼 (결정 201). 아직 남기지 않거나 (IsKeeping) 의뢰의 것이 아니거나 완수했으면 0. 할당이 없다.</summary>
        public int CountWanted(string itemId)
        {
            int wanted = _progress.CountWanted(itemId);
            return wanted > 0 && IsKeeping(_progress.IndexOf(itemId)) ? wanted : 0;
        }

        /// <summary>게시판 창을 지금의 진행으로 채워 띄우고 닫힐 때까지 기다린다. DayCycle 의 게시판 흐름만 부른다 (잠근 뒤에).</summary>
        public async Awaitable ShowBoardAsync(CancellationToken cancellationToken)
        {
            _hasShownBoard = true;
            RefreshBoard();
            await _board.ShowAsync(cancellationToken);
        }

        /// <summary>
        /// 가방과 재화에서 낼 수 있는 만큼 낸다. 아이템은 줄마다 있는 만큼이다. 재화는 아이템 줄이 모두 찬 뒤에 (이 호출에서 차도 된다, 결정 202), 가진 것이 남은 필요 재화 이상일 때만 그 전부를 낸다 (모자라면 한 푼도 나가지 않는다).
        /// 창이 닫혀 있어도 된다. 낸 것이 있거나 이 호출로 완수됐으면 true. 완수한 뒤에는 아무것도 하지 않고 false.
        /// </summary>
        public bool Deliver()
        {
            // 버튼이 꺼져 있을 때다. 안내도 내지 않는다.
            if (_progress.IsComplete)
            {
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 가방·재화·진행이 반쯤 바뀐 채로 저장될 틈이 없다.
            int items = 0;
            int entryCount = _progress.EntryCount;
            int slotCount = _inventory.SlotCount;
            for (int i = 0; i < entryCount; i++)
            {
                int remaining = _progress.GetRemaining(i);
                if (remaining < 1)
                {
                    continue;
                }

                // 고른 칸과 무관하게 칸 번호 순서로 가져간다. 칸을 비워도 선택은 그대로다.
                string itemId = _progress.GetItemId(i);
                for (int slot = 0; slot < slotCount && remaining > 0; slot++)
                {
                    int count = _inventory.GetCount(slot);
                    if (count < 1 || !string.Equals(_inventory.GetItemId(slot), itemId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    // 가방에서 빠진 만큼만 적는다. 아이템이 생기지도 사라지지도 않는다.
                    int take = Mathf.Min(count, remaining);
                    if (!_inventory.TryRemoveAt(slot, take))
                    {
                        continue;
                    }

                    _progress.Deliver(i, take);
                    remaining -= take;
                    items += take;
                }
            }

            // 재화는 마지막이고, 남은 것을 한 번에 낼 수 있을 때만 낸다. 지갑에서 빠진 만큼만 적는다.
            int coins = 0;
            int remainingCoins = _progress.RemainingCoins;
            bool hasCoins = remainingCoins > 0 && _economy.Coins >= remainingCoins;
            if (hasCoins && _progress.AreItemsDelivered && _economy.TrySpend(remainingCoins))
            {
                coins = _progress.DeliverCoins(remainingCoins);
            }

            bool completed = _progress.TryComplete(_day);
            RefreshBoard();
            _bus.Publish(new QuestDelivered(items, coins, completed, hasCoins && !_progress.AreItemsDelivered));
            return items > 0 || coins > 0 || completed;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(QuestSaveCodec.Capture(_progress));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 진행은 빈 채로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 이 주인이 쓰지 않는 값이면 코덱이 던진다. 버전은 1 하나라 version 을 보지 않는다.
            QuestSaveData data = JsonUtility.FromJson<QuestSaveData>(json);

            // 새 진행에 읽은 뒤 끝에서 바꿔 끼운다. 코덱이 던져도 지금 진행은 건드려지지 않는다.
            QuestProgress restored = CreateProgress();
            int adjusted = QuestSaveCodec.Restore(data, restored);
            _progress = restored;

            // 의뢰의 표가 바뀌면 정상 저장도 벗어난다. 던지지 않고 고쳐 읽는다.
            if (adjusted > 0)
            {
                CatLog.Warn("[Quest] RestoreAdjusted: 저장된 의뢰 진행에서 쓸 수 없는 값을 고쳤다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        private bool HasDelivered()
        {
            bool hasDelivered = _progress.DeliveredCoins > 0;
            for (int i = 0; i < _progress.EntryCount; i++)
            {
                hasDelivered |= _progress.GetDelivered(i) > 0;
            }

            return hasDelivered;
        }

        // 의뢰 정의의 줄과 재화로 빈 진행을 만든다.
        private QuestProgress CreateProgress()
        {
            int entryCount = _quest.EntryCount;
            var itemIds = new string[entryCount];
            var counts = new int[entryCount];
            for (int i = 0; i < entryCount; i++)
            {
                itemIds[i] = _quest.GetItem(i).Id;
                counts[i] = _quest.GetCount(i);
            }

            return new QuestProgress(itemIds, counts, _quest.Coins);
        }

        // 창이 닫혀 있어도 채운다. 다음에 뜰 때 ShowBoardAsync 가 다시 채운다.
        private void RefreshBoard()
        {
            int entryCount = _progress.EntryCount;
            _board.SetRowCount(entryCount);
            for (int i = 0; i < entryCount; i++)
            {
                _board.SetRow(i, _quest.GetItem(i).Icon, _progress.GetDelivered(i), _progress.GetRequired(i));
            }

            // 재료가 다 차기 전의 재화 줄은 흐리다: 지금 모을 것이 아니다. 먼저 받던 때에 낸 저장의 것은 이미 찬 줄이라 또렷하다.
            _board.SetCoins(_progress.DeliveredCoins, _progress.RequiredCoins, _progress.AreItemsDelivered || _progress.RemainingCoins < 1);
            _board.SetCompleted(_progress.IsComplete);
        }

        private void OnQuestDeliverRequested(QuestDeliverRequested message)
        {
            Deliver();
        }

        // 분마다 오는 이벤트다. 대입 하나로 끝나고 할당이 없다.
        private void OnClockChanged(ClockChanged message)
        {
            _day = message.Day;
        }

        // DayCycle 이 하루를 넘기는 동기 구간 안, 저장 전에 불린다. 완수한 날의 하루 정산에만 한 줄을 넣는다.
        // 그동안 정산에는 넣지 않는다: 같은 정산으로 날 수만큼 불리므로 줄이 겹친다.
        private void OnDayEnded(DayEnded message)
        {
            DaySummary summary = message.Summary;
            if (summary == null || summary.IsAway)
            {
                return;
            }

            if (_progress.IsComplete && _progress.CompletedDay == summary.EndedDay)
            {
                summary.AddLine(GameText.Get(GameText.CurrentTable(), TextKeys.SummaryLineQuestCompleted), string.Empty, CompletedLineOrder);
            }
        }
    }
}
