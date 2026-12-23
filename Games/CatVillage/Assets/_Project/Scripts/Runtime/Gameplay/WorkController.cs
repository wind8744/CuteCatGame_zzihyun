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
    /// 세이브 섹션 "work" 의 주인. 주민에게 일을 맡기고 그만두게 하고, 일꾼 창의 내용을 밀어 넣고, 새 날이 시작될 때마다 맡긴 일의 하루치를 치른다
    /// (할 일이 있고 일당을 낼 수 있을 때만 일하고 일당이 나간다). 일꾼이 가져온 것은 받는 상자에 쌓이고 창의 Take 가 가방으로 옮긴다. 깨어서 맞은 날과 자리를 비운 사이의 날을 가리지 않는다.
    /// 맡기는 것은 호감도가 문턱 이상인 주민에게만 된다. 맡긴 날에는 아무 일도 없다 (일은 다음 날 아침부터다).
    /// 창의 "빈 자리 채우기"는 비어 있는 일에 쉬는 주민을 한 번에 붙인다 (M11b). 그 뒤의 배정은 손으로 맡긴 것과 똑같고 저장에 "자동"이라는 상태가 없다.
    /// 한 번 일러 주는 말 둘을 낸다 (WorkHint, S18): 공방의 첫 가공품을 손으로 얻었는데 공방 일을 맡긴 적이 없으면 게시판을, 공방 일을 처음 맡기면 상자의 재료를 쓴다는 것을.
    /// "처음"은 저장된 기록에서 읽는다 (그 일이 한 번도 일한 적이 없다). 따로 저장하는 것이 없다.
    /// 규칙은 WorkRoster 와 WorkAutoFill 이, 복원 검증은 WorkSaveCodec 이 갖는다. 창은 일도 주민도 모른다. 창에서 오는 것은 줄과 열의 번호고,
    /// 줄이 어느 일인지는 여기가 안다: 창의 줄은 채우는 순서고, 하루치는 일의 번호의 순서다.
    /// </summary>
    public sealed class WorkController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "work";
        private const int SaveSectionVersion = 1;

        // 정산에서 세 줄의 순서 값. 출하·수입의 줄(10) 아래다.
        private const int BroughtLineOrder = 11;
        private const int WagesLineOrder = 12;
        private const int SkippedLineOrder = 13;

        // 아직 날짜를 듣지 못했다는 표시. 날짜는 1 부터 센다.
        private const int NoDay = 0;

        // 동물 하나에서 거두는 수와 채집 일꾼이 한 자리에서 가져오는 수.
        private const int TakenPerAnimal = 1;
        private const int GatheredPerSlot = 1;

        [SerializeField] private WorkSettings _settings;
        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private ResidentController _residents;
        [SerializeField] private WorkPanel _panel;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private FarmController _farm;
        [SerializeField] private EconomyController _economy;
        [SerializeField] private RanchController _ranch;
        [SerializeField] private InventoryController _inventory;
        [SerializeField] private AtelierController _atelier;

        private EventBus _bus;
        private SaveSystem _saves;
        private WorkRoster _roster;

        // 일과 주민의 id. 번호가 자리다. 에셋에서 한 번 채운다.
        private string[] _jobIds;
        private string[] _workerIds;
        private Func<string, int> _maxStackOf;

        // 창의 줄마다의 일의 번호 (WorkSettings 의 채우는 순서) 와 일마다 재료를 대는 일의 번호. 에셋에서 한 번 채운다.
        private int[] _rowJobs;
        private int[] _suppliers;

        // 채우기 규칙의 입력과 답을 담는 칸. 물을 때마다 다시 쓴다 (다음 물음까지 남는 뜻이 없다).
        private bool[] _openJobs;
        private bool[] _eligibleWorkers;
        private int[] _fillPlan;

        // 마지막 ClockChanged 의 날짜. 창의 상태만 쓴다.
        private int _day = NoDay;

        // 지금 채우는 정산과, 그 정산의 첫 아침 앞의 상자의 수 ("일꾼이 가져온 것" 의 바탕). 저장하지 않는다.
        private DaySummary _settledSummary;
        private int _crateBeforeSummary;

        // 공방 일꾼이 상자의 재료를 쓴다는 안내를 켠 동안에 이미 냈는가. 저장하지 않는다.
        private bool _toldAtelierUses;

        /// <summary>일의 수 (창의 줄 수와 같다. 줄의 순서는 다르다).</summary>
        public int JobCount => _roster.JobCount;

        /// <summary>일꾼이 될 수 있는 주민의 수 (창의 버튼 열 수).</summary>
        public int WorkerCount => _roster.WorkerCount;

        /// <summary>받는 상자에 든 아이템의 합.</summary>
        public int CrateCount => _roster.CrateCount;

        /// <summary>하루에 나갈 수 있는 가장 많은 일당: 주민이 맡은 일의 일당의 합. 쉬는 일은 일당이 없으므로 실제로는 이보다 적을 수 있다.</summary>
        public int MaxDailyWages
        {
            get
            {
                int wages = 0;
                for (int job = 0; job < _roster.JobCount; job++)
                {
                    wages += _roster.GetWorker(job) == WorkRoster.NoWorker ? 0 : _settings.GetWage(job);
                }

                return wages;
            }
        }

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            int jobCount = _settings.JobCount;
            _jobIds = new string[jobCount];
            for (int i = 0; i < jobCount; i++)
            {
                _jobIds[i] = _settings.GetJobId(i);
            }

            _rowJobs = new int[jobCount];
            _suppliers = new int[jobCount];
            _openJobs = new bool[jobCount];
            _fillPlan = new int[jobCount];
            for (int i = 0; i < jobCount; i++)
            {
                _rowJobs[i] = _settings.GetFillJob(i);
                _suppliers[i] = _settings.GetSupplierJob(i);
            }

            int workerCount = _settings.WorkerCount;
            _workerIds = new string[workerCount];
            for (int i = 0; i < workerCount; i++)
            {
                _workerIds[i] = _settings.GetWorkerId(i);
            }

            _eligibleWorkers = new bool[workerCount];
            _maxStackOf = _catalog.GetMaxStack;
            _roster = CreateRoster();

            // 맨 끝이다. Register 가 RestoreState 를 부른다. 여기까지 에셋만 읽었다 (다른 주인을 읽지 않는다).
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<WorkAssignRequested>(OnWorkAssignRequested);
            _bus.Subscribe<WorkAutoFillRequested>(OnWorkAutoFillRequested);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<DayStarted>(OnDayStarted);
            _bus.Subscribe<WorkTakeRequested>(OnWorkTakeRequested);
            _bus.Subscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
        }

        private void Start()
        {
            // 모든 Awake 와 복원이 끝난 뒤고 첫 날 넘김보다 앞이다. 호감도는 줄지 않으므로 정상 저장에서는 풀리는 배정이 없다.
            int jobCount = _roster.JobCount;
            for (int job = 0; job < jobCount; job++)
            {
                int worker = _roster.GetWorker(job);
                if (worker == WorkRoster.NoWorker || IsEligible(worker))
                {
                    continue;
                }

                _roster.Unassign(job);
                CatLog.Warn("[Work] WorkerDismissed: 호감도가 문턱보다 낮은 주민의 배정을 풀었다: " + _workerIds[worker], this);
            }
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<WorkAssignRequested>(OnWorkAssignRequested);
            _bus.Unsubscribe<WorkAutoFillRequested>(OnWorkAutoFillRequested);
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<DayStarted>(OnDayStarted);
            _bus.Unsubscribe<WorkTakeRequested>(OnWorkTakeRequested);
            _bus.Unsubscribe<AlmanacItemDiscovered>(OnAlmanacItemDiscovered);
            _settledSummary = null;
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>그 일을 맡은 주민의 id. 없거나 번호가 범위 밖이면 빈 글자.</summary>
        public string GetWorkerId(int job)
        {
            if (!IsJob(job))
            {
                return string.Empty;
            }

            int worker = _roster.GetWorker(job);
            return worker == WorkRoster.NoWorker ? string.Empty : _workerIds[worker];
        }

        /// <summary>그 일의 오늘의 상태 (창의 줄에 적는 것과 같다). 번호가 범위 밖이면 None.</summary>
        public WorkStatus GetStatus(int job)
        {
            if (!IsJob(job))
            {
                return WorkStatus.None;
            }

            if (!IsJobOpen(job))
            {
                return _settings.GetJob(job) == WorkJob.Atelier ? WorkStatus.NoAtelier : WorkStatus.NoBarn;
            }

            WorkStatus status = _roster.GetStatus(job, _day);
            if (status == WorkStatus.None)
            {
                // 열려 있는 빈 자리다. 맡길 수 있는 주민이 있는데도 채우기로 붙을 주민이 하나도 없으면 (채우기 버튼이 꺼져 있다: 다들 일이 있다)
                // 그 까닭을 이 줄에 적는다. 맡길 수 있는 주민이 아직 없을 때는 창의 호감도 줄이 까닭을 말한다.
                return HasEligibleWorker() && PlanFill() == 0 ? WorkStatus.NoOneFree : WorkStatus.None;
            }

            if (status == WorkStatus.DayOff && UsesCrate(job) && _roster.CrateRoom == 0)
            {
                return WorkStatus.BoxFull;
            }

            return status == WorkStatus.DayOff && _settings.GetJob(job) == WorkJob.Atelier ? GetAtelierRest(job) : status;
        }

        /// <summary>받는 상자에 든 그 아이템의 수.</summary>
        public int CountInCrate(string itemId)
        {
            return _roster.CountInCrate(itemId);
        }

        /// <summary>
        /// 그 주민이 그 일을 맡고 있으면 그만두게 하고, 아니면 맡긴다 (그 주민이 하던 다른 일은 비고, 그 일을 하던 다른 주민은 풀린다).
        /// 맡기는 것은 호감도가 문턱 이상인 주민과 열린 일에만 된다. 그만두게 하기는 언제나 된다. 창이 닫혀 있어도 된다.
        /// 배정이 바뀌었으면 true. 맡겼으면 WorkerHired 를 낸다. 재화·가방·밭은 바뀌지 않는다 (일은 다음 날 아침부터다). 번호가 범위 밖이면 false.
        /// </summary>
        public bool Toggle(int job, int worker)
        {
            if (!IsJob(job) || worker < 0 || worker >= _roster.WorkerCount)
            {
                return false;
            }

            // 여기부터 끝까지 await 가 없다. 그만두게 하기는 문턱도 열림도 보지 않는다.
            if (_roster.GetWorker(job) == worker)
            {
                _roster.Unassign(job);
                Refresh();
                return true;
            }

            // 버튼이 꺼져 있을 때다. 안내도 내지 않는다.
            if (!IsJobOpen(job) || !IsEligible(worker))
            {
                return false;
            }

            bool isFirstAtelier = IsUnworkedAtelier(job);
            _roster.Assign(job, worker);
            Refresh();
            _bus.Publish(new WorkerHired());
            PublishAtelierHint(isFirstAtelier);
            return true;
        }

        /// <summary>
        /// 열려 있고 비어 있는 일에, 일이 없고 호감도가 문턱 이상인 주민을 채우는 순서대로 붙인다 (WorkAutoFill). 이미 맡은 자리는 그대로다. 붙인 수를 돌려준다.
        /// 하나라도 붙였으면 WorkerHired 를 한 번 낸다. 채울 것이 없으면 아무것도 하지 않는다. 재화·가방·밭은 바뀌지 않는다 (일은 다음 날 아침부터다).
        /// </summary>
        public int FillOpenJobs()
        {
            // 여기부터 끝까지 await 가 없다.
            int added = PlanFill();
            if (added == 0)
            {
                return 0;
            }

            bool isFirstAtelier = false;
            for (int job = 0; job < _fillPlan.Length; job++)
            {
                if (_fillPlan[job] != WorkRoster.NoWorker)
                {
                    isFirstAtelier |= IsUnworkedAtelier(job);
                    _roster.Assign(job, _fillPlan[job]);
                }
            }

            Refresh();
            _bus.Publish(new WorkerHired());
            PublishAtelierHint(isFirstAtelier);
            return added;
        }

        /// <summary>일꾼 창을 지금의 배정으로 채워 띄우고 닫힐 때까지 기다린다. DayCycle 의 흐름만 부른다 (잠근 뒤에).</summary>
        public async Awaitable ShowBoardAsync(CancellationToken cancellationToken)
        {
            // 열 때마다 채운다. 닫힌 사이에 날과 호감도와 상자가 바뀐다.
            Refresh();
            await _panel.ShowAsync(cancellationToken);
        }

        /// <summary>
        /// 받는 상자의 것을 가방에 들어가는 만큼 옮긴다 (항목의 순서대로, 항목마다 들어가는 가장 큰 수). 옮긴 수를 돌려준다.
        /// 옮겼으면 WorkCrateTaken 을, 상자에 든 것이 있는데 하나도 못 옮겼으면 InventoryFull 을 낸다. 빈 상자면 아무것도 하지 않는다.
        /// </summary>
        public int TakeAll()
        {
            // 여기부터 끝까지 await 가 없다. 가방에 들어간 수만큼만 상자에서 뺀다 (아이템이 생기지도 사라지지도 않는다).
            int moved = 0;
            int i = 0;
            while (i < _roster.CrateEntryCount)
            {
                string id = _roster.GetCrateItemId(i);
                int count = _roster.GetCrateCount(i);

                // 복원이 모르는 아이템을 걸렀으므로 오지 않는 길이다.
                if (!_catalog.TryGetItem(id, out ItemDefinition item))
                {
                    i++;
                    continue;
                }

                // 들어가는 가장 큰 수. 가방은 "전부 들어가는가"만 답하므로 하나씩 줄여 가며 묻는다 (많아야 상자의 상한 번).
                int take = count;
                while (take > 0 && !_inventory.CanAdd(item, take))
                {
                    take--;
                }

                if (take == 0)
                {
                    i++;
                    continue;
                }

                _inventory.TryAdd(item, take);
                _roster.RemoveFromCrate(i, take);
                moved += take;

                // 항목이 남았으면 다음으로 간다. 통째로 빠졌으면 다음 항목이 같은 번호로 온다.
                if (take < count)
                {
                    i++;
                }
            }

            if (moved > 0)
            {
                _bus.Publish(new WorkCrateTaken(moved));
            }
            else if (_roster.CrateCount > 0)
            {
                _bus.Publish(new InventoryFull());
            }

            Refresh();
            return moved;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(WorkSaveCodec.Capture(_roster, _jobIds, _workerIds));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 빈 장부로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 호감도는 여기서 보지 않는다 (복원은 다른 주인을 읽지 않는다). Start 가 본다.
            WorkSaveData data = JsonUtility.FromJson<WorkSaveData>(json);
            WorkRoster restored = CreateRoster();
            int adjusted = WorkSaveCodec.Restore(data, restored, _jobIds, _workerIds, _maxStackOf);
            _roster = restored;
            if (adjusted > 0)
            {
                CatLog.Warn("[Work] RestoreAdjusted: 저장된 일꾼의 기록에서 쓸 수 없는 값을 건너뛰거나 고쳤다: " + adjusted.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        private WorkRoster CreateRoster()
        {
            return new WorkRoster(_settings.JobCount, _settings.WorkerCount, _settings.CrateCapacity);
        }

        private bool IsJob(int job)
        {
            return job >= 0 && job < _roster.JobCount;
        }

        // 그 주민의 호감도가 문턱 이상인가. 아무것도 바꾸지 않는다.
        private bool IsEligible(int worker)
        {
            return _residents.GetLevel(_workerIds[worker]) >= _settings.MinFriendshipLevel;
        }

        private bool HasEligibleWorker()
        {
            for (int worker = 0; worker < _roster.WorkerCount; worker++)
            {
                if (IsEligible(worker))
                {
                    return true;
                }
            }

            return false;
        }

        // 그 일을 지금 맡길 수 있는가. 동물 돌보기는 축사가 되살아난 뒤에만, 공방의 일은 공방을 지은 뒤에만 열린다.
        private bool IsJobOpen(int job)
        {
            switch (_settings.GetJob(job))
            {
                case WorkJob.Ranch:
                    return _ranch != null && _ranch.IsOpen;
                case WorkJob.Atelier:
                    return _atelier != null && _atelier.IsBuilt;
                default:
                    return true;
            }
        }

        // 그 일이 공방의 일이고 아직 하루도 일한 적이 없는가 (일한 날도 돈이 모자라 쉰 날도 없다). 맡긴 주민이 있는가는 보지 않는다.
        private bool IsUnworkedAtelier(int job)
        {
            return _settings.GetJob(job) == WorkJob.Atelier
                && _roster.GetWorkedDay(job) == WorkRoster.NoDay && _roster.GetUnpaidDay(job) == WorkRoster.NoDay;
        }

        // 공방 일을 처음 맡긴 때에 한 번: 공방 일꾼은 받는 상자의 재료를 전부 쓴다. 맡긴 안내 (WorkerHired) 뒤에 낸다.
        // 하루도 일하기 전에 풀었다 다시 맡겨도 되풀이하지 않게, 켠 동안에는 한 번만 낸다 (하루라도 일한 뒤에는 저장된 날짜가 막는다).
        private void PublishAtelierHint(bool isFirstAtelier)
        {
            if (isFirstAtelier && !_toldAtelierUses)
            {
                _toldAtelierUses = true;
                _bus.Publish(new WorkHint(WorkHintKind.AtelierUsesCrate));
            }
        }

        // 지금 채우면 붙을 주민을 _fillPlan 에 적고 그 수를 돌려준다. 배정은 바꾸지 않는다.
        private int PlanFill()
        {
            for (int job = 0; job < _openJobs.Length; job++)
            {
                _openJobs[job] = IsJobOpen(job);
            }

            for (int worker = 0; worker < _eligibleWorkers.Length; worker++)
            {
                _eligibleWorkers[worker] = IsEligible(worker);
            }

            return WorkAutoFill.Plan(_roster, _rowJobs, _suppliers, _openJobs, _eligibleWorkers, _fillPlan);
        }

        // 공방 일꾼이 오늘 일하지 않은 까닭. 저장에 남기지 않고 지금의 장부에서 읽는다. 재료가 까닭이 아니면 (할 일이 남아 있다 = 오늘 맡겼다,
        // 칸이 전부 만드는 중이다) 그냥 쉬는 날이다. 재료가 없을 때는 재료를 댈 목장 일꾼이 없는 것과, 있는데 오늘 가져온 것이 없는 것을 가른다.
        // 목장 일꾼도 오늘 아침에 일할 차례가 없었으면 (오늘 맡겼다) 아직 모자란 것이 아니므로 쉬는 날이다. 내일 가져온다.
        private WorkStatus GetAtelierRest(int job)
        {
            if (_atelier == null || !_atelier.LacksIngredients(_roster, _day))
            {
                return WorkStatus.DayOff;
            }

            int supplier = _suppliers[job];
            if (supplier == WorkAutoFill.NoSupplier || _roster.GetWorker(supplier) == WorkRoster.NoWorker)
            {
                return WorkStatus.NoRancher;
            }

            return _roster.GetStatus(supplier, _day) == WorkStatus.DayOff ? WorkStatus.DayOff : WorkStatus.NoIngredients;
        }

        // 그 일이 가져온 것을 받는 상자에 넣는 일인가.
        private bool UsesCrate(int job)
        {
            WorkJob kind = _settings.GetJob(job);
            return kind == WorkJob.Ranch || kind == WorkJob.Gather || kind == WorkJob.Atelier;
        }

        // 목록에 받는 상자를 쓰는 일이 있는가. 없으면 창이 상자를 숨긴다.
        private bool HasCrateJob()
        {
            return _settings.IndexOfJob(WorkJob.Ranch) >= 0
                || _settings.IndexOfJob(WorkJob.Gather) >= 0
                || _settings.IndexOfJob(WorkJob.Atelier) >= 0;
        }

        // 그 일에 그날 할 일이 있는가. 바꾸기 전에 묻고 아무것도 바꾸지 않는다. 참이면 DoWork 는 반드시 무엇인가를 바꾼다.
        // 날의 시작은 밭에 그대로 넘길 뿐이다. 깨어서 맞은 날과 비운 날을 여기서 가르지 않는다 (가르는 것은 밭의 정리 규칙이다).
        private bool HasWork(int job, DayStarted started)
        {
            int day = started.Day;
            switch (_settings.GetJob(job))
            {
                case WorkJob.Water:
                    // 비 오는 날인가는 날짜로 묻는다. 밭이 비로 이미 젖었는지에 기대면 같은 이벤트를 듣는 밭과의 순서가 결과를 바꾼다.
                    // 물을 주면 자랄 작물이 있을 때만 일한다 (M11). 빈 갈린 흙만 마른 날은 쉬고 일당도 없다. 일하는 날에는 DoWork 가 비처럼 빈 흙도 함께 적신다.
                    // 그날의 계절 정리에 지워질 작물은 밭의 주인이 빼고 센다 (같은 이벤트를 듣는 밭과의 순서가 결과를 바꾸지 않는다).
                    return _seasons.GetWeather(day) != Weather.Rain && _farm.CountCropsToWater(started) > 0;
                case WorkJob.Ranch:
                    // 상자가 가득 차면 거둘 수 없으니 통째로 쉰다 (돌보지도 않는다).
                    return _ranch.IsOpen && _ranch.AnimalCount > 0 && _roster.CrateRoom > 0;
                case WorkJob.Gather:
                    return _roster.CrateRoom > 0 && CountGather(day) > 0;
                case WorkJob.Atelier:
                    // 앞의 일들이 이 아침에 상자에 넣은 것까지 본다 (일의 순서에서 맨 뒤다). 목장 일꾼이 없으면 재료가 없어 거의 쉰다.
                    return _atelier != null && _atelier.HasShift(_roster, day);
                default:
                    return false;
            }
        }

        // 그날 채집 일꾼의 자리 가운데 무엇인가 나는 자리의 수. 계절은 그날의 것이다 (날짜에서 나온다).
        private int CountGather(int day)
        {
            Season season = _seasons.GetSeason(day);
            int slotCount = _settings.GatherSlotCount;
            int count = 0;
            for (int slot = 0; slot < slotCount; slot++)
            {
                if (_settings.GetGatherItem(slot, day, season) != null)
                {
                    count++;
                }
            }

            return count;
        }

        // 그 일을 한다. 가져온 것은 받는 상자에 든다 (정산은 상자가 늘어난 수를 본다).
        private void DoWork(int job, int day)
        {
            switch (_settings.GetJob(job))
            {
                case WorkJob.Water:
                    _farm.WaterAll();
                    break;
                case WorkJob.Ranch:
                    DoRanchWork(day);
                    break;
                case WorkJob.Gather:
                    DoGatherWork(day);
                    break;
                case WorkJob.Atelier:
                    _atelier.RunShift(_roster, day);
                    break;
            }
        }

        // 동물마다 번호 순서로: 어제의 돌봄이 낸 것을 상자로 옮기고 오늘 돌본 것으로 적는다. 날짜는 인자의 것이다 (목장의 주인이 아는 날짜는 옛것일 수 있다).
        private void DoRanchWork(int day)
        {
            int animalCount = _ranch.AnimalCount;
            for (int i = 0; i < animalCount; i++)
            {
                // 거두기 전에 자리를 본다 (거둔 것은 되돌릴 수 없다). 자리가 없어 못 거둔 것은 땅에 남는다.
                if (_roster.CrateRoom > 0 && _ranch.TakeProductOn(i, day, out ItemDefinition product))
                {
                    _roster.AddToCrate(product.Id, TakenPerAnimal);
                }

                _ranch.TendOn(i, day);
            }
        }

        // 자리의 순서대로 그날 난 것을 상자에 넣는다. 가득 차면 그만둔다 (앞의 자리부터 들어가는 만큼만).
        private void DoGatherWork(int day)
        {
            Season season = _seasons.GetSeason(day);
            int slotCount = _settings.GatherSlotCount;
            for (int slot = 0; slot < slotCount; slot++)
            {
                ItemDefinition item = _settings.GetGatherItem(slot, day, season);
                if (item == null)
                {
                    continue;
                }

                if (_roster.AddToCrate(item.Id, GatheredPerSlot) == 0)
                {
                    break;
                }
            }
        }

        // 새 날의 하루치. 일의 순서대로, 일마다 (맡은 주민이 있다, 할 일이 있다, 재화가 일당 이상이다) 일 때만 일하고 일당이 나간다.
        // 처음부터 끝까지 await 가 없다. DayCycle 이 같은 동기 구간의 끝에서 저장하므로 일한 것과 나간 일당이 같은 저장에 실린다.
        // 정산의 "일꾼이 가져온 것" 은 받는 상자에 실제로 늘어난 수다 (S18): 공방 일꾼이 상자의 재료를 설비에 넣은 만큼은 빠진다.
        // 여러 날을 한 정산에 모을 때는 그 첫 아침의 앞에서 지금까지 늘어난 수다 (날마다의 수를 더하지 않는다: 줄어든 날이 있어도 상자와 맞는다).
        // 공방의 "기다리는 것" 은 하루치가 다 끝난 뒤에 여기서 적게 한다: 공방의 주인이 같은 이벤트를 먼저 듣든 뒤에 듣든 같다.
        private void SettleDay(DayStarted started)
        {
            int day = started.Day;
            DaySummary summary = started.Summary;
            int wages = 0;
            int crateBefore = _roster.CrateCount;
            int skipped = 0;
            int jobCount = _roster.JobCount;
            for (int job = 0; job < jobCount; job++)
            {
                if (_roster.GetWorker(job) == WorkRoster.NoWorker)
                {
                    continue;
                }

                // 할 일이 없던 날은 일당도 기록도 없다. 재화보다 먼저 본다 (재화가 없어도 돈이 모자랐던 날로 적지 않는다).
                if (!HasWork(job, started))
                {
                    continue;
                }

                // 빚은 없다. 그 일만 쉬고 배정은 그대로다. 뒤의 일은 그때의 재화로 다시 본다.
                int wage = _settings.GetWage(job);
                if (_economy.Coins < wage)
                {
                    _roster.MarkUnpaid(job, day);
                    skipped++;
                    continue;
                }

                DoWork(job, day);

                // 위에서 확인했으므로 낼 수 있다. TrySpend 는 1 미만에 던지므로 일당이 0 이면 부르지 않는다.
                if (wage > 0)
                {
                    _economy.TrySpend(wage);
                }

                _roster.MarkWorked(job, day);
                wages += wage;
            }

            if (summary == null)
            {
                return;
            }

            // 이 정산의 첫 아침이면 그 앞의 상자를 기억한다 (정산은 잘 때마다, 비운 동안마다 새로 만들어진다).
            if (!ReferenceEquals(_settledSummary, summary))
            {
                _settledSummary = summary;
                _crateBeforeSummary = crateBefore;
            }

            // 0 이하면 그 줄을 내지 않는다. 일당과 쉰 수는 비운 날들의 것이 같은 정산에서 합쳐진다.
            StringTable table = GameText.CurrentTable();
            int brought = _roster.CrateCount - _crateBeforeSummary;
            summary.SetCount(GameText.Get(table, TextKeys.SummaryLineBrought), brought, BroughtLineOrder);
            summary.SetItemsBrought(brought);

            if (wages > 0)
            {
                summary.AddCount(GameText.Get(table, TextKeys.SummaryLineWages), wages, WagesLineOrder);
            }

            if (skipped > 0)
            {
                summary.AddCount(GameText.Get(table, TextKeys.SummaryLineSkipped), skipped, SkippedLineOrder);
            }

            if (_atelier != null)
            {
                _atelier.ReportWaiting(summary, day);
            }
        }

        // 창이 닫혀 있어도 채운다. 줄이나 버튼이 모자라면 창이 오류를 남기고, 여기서는 있는 데까지만 채운다.
        private void Refresh()
        {
            _panel.SetRequiredLevel(_settings.MinFriendshipLevel);

            _panel.SetRowCount(_roster.JobCount);
            int rows = Mathf.Min(_roster.JobCount, _panel.RowCapacity);
            int columns = Mathf.Min(_roster.WorkerCount, _panel.ColumnCount);
            StringTable table = GameText.CurrentTable();
            for (int c = 0; c < columns; c++)
            {
                _panel.SetColumn(c, GameText.Get(table, TextKeys.CatName(_workerIds[c])));
            }

            for (int r = 0; r < rows; r++)
            {
                int job = _rowJobs[r];
                _panel.SetRow(r, _settings.GetWage(job), GetStatus(job));
                for (int c = 0; c < columns; c++)
                {
                    // 맡은 주민의 버튼은 언제나 눌린다 (그만두게 하기는 문턱을 보지 않는다).
                    bool isAssigned = _roster.GetWorker(job) == c;
                    _panel.SetCell(r, c, isAssigned, isAssigned || (IsJobOpen(job) && IsEligible(c)));
                }
            }

            // 상한 0 이면 창이 상자를 숨긴다.
            _panel.SetCrate(_roster.CrateCount, HasCrateJob() ? _roster.CrateCapacity : 0);
            _panel.SetFooter(MaxDailyWages, PlanFill() > 0);
        }

        private void OnWorkAssignRequested(WorkAssignRequested message)
        {
            int row = message.RowIndex;
            if (row >= 0 && row < _rowJobs.Length)
            {
                Toggle(_rowJobs[row], message.WorkerIndex);
            }
        }

        private void OnWorkAutoFillRequested(WorkAutoFillRequested message)
        {
            FillOpenJobs();
        }

        private void OnWorkTakeRequested(WorkTakeRequested message)
        {
            TakeAll();
        }

        // 도감에 처음 적힌 아이템마다 한 번 온다 (아이템마다 평생 많아야 한 번). 공방의 첫 가공품이고 공방 일을 맡긴 적도 일한 적도 없으면
        // 그것은 손으로 꺼낸 것이다 (받는 상자에는 공방 일꾼만 가공품을 넣는다): 일꾼을 어디서 맡기는지 한 번 일러 준다.
        private void OnAlmanacItemDiscovered(AlmanacItemDiscovered message)
        {
            int job = _settings.IndexOfJob(WorkJob.Atelier);
            if (job < 0 || _atelier == null || !_atelier.IsBuilt || !_atelier.IsFirstProduct(message.ItemId))
            {
                return;
            }

            if (_roster.GetWorker(job) == WorkRoster.NoWorker && IsUnworkedAtelier(job))
            {
                _bus.Publish(new WorkHint(WorkHintKind.HireAtBoard));
            }
        }

        // DayCycle 이 날짜를 넘긴 직후, 저장 전에 부른다. 날짜는 이 메시지의 것을 쓴다 (비운 날들의 고리 안에서는 _day 가 옛 날짜다).
        private void OnDayStarted(DayStarted message)
        {
            SettleDay(message);
        }

        // 분마다 온다. 대입 하나고 할당이 없다.
        private void OnClockChanged(ClockChanged message)
        {
            _day = message.Day;
        }
    }
}
