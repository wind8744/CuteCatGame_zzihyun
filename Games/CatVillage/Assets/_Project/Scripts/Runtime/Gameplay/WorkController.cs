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
    /// 세이브 섹션 "work" 의 주인. 주민에게 일을 맡기고 그만두게 하고, 일꾼 창의 내용을 밀어 넣고, 새 날이 시작될 때마다 맡긴 일의 하루치를 치른다
    /// (할 일이 있고 일당을 낼 수 있을 때만 일하고 일당이 나간다). 깨어서 맞은 날과 자리를 비운 사이의 날을 가리지 않는다.
    /// 맡기는 것은 호감도가 문턱 이상인 주민에게만 된다. 맡긴 날에는 아무 일도 없다 (일은 다음 날 아침부터다).
    /// 규칙은 WorkRoster 가, 복원 검증은 WorkSaveCodec 이 갖는다. 창은 일도 주민도 모른다. 창에서 오는 것은 줄과 열의 번호다.
    /// </summary>
    public sealed class WorkController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "work";
        private const int SaveSectionVersion = 1;
        private const string WagesLabel = "Wages";
        private const string SkippedLabel = "Skipped (no coins)";

        // 정산에서 두 줄의 순서 값. 출하·수입의 줄(10) 아래다. 사이의 11 은 일꾼이 가져온 것의 줄 자리다.
        private const int WagesLineOrder = 12;
        private const int SkippedLineOrder = 13;

        // 아직 날짜를 듣지 못했다는 표시. 날짜는 1 부터 센다.
        private const int NoDay = 0;

        [SerializeField] private WorkSettings _settings;
        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private ResidentController _residents;
        [SerializeField] private WorkPanel _panel;
        [SerializeField] private SeasonSettings _seasons;
        [SerializeField] private FarmController _farm;
        [SerializeField] private EconomyController _economy;

        private EventBus _bus;
        private SaveSystem _saves;
        private WorkRoster _roster;

        // 일과 주민의 id. 번호가 자리다. 에셋에서 한 번 채운다.
        private string[] _jobIds;
        private string[] _workerIds;
        private Func<string, int> _maxStackOf;

        // 마지막 ClockChanged 의 날짜. 창의 상태만 쓴다.
        private int _day = NoDay;

        /// <summary>일의 수 (창의 줄 수).</summary>
        public int JobCount => _roster.JobCount;

        /// <summary>일꾼이 될 수 있는 주민의 수 (창의 버튼 열 수).</summary>
        public int WorkerCount => _roster.WorkerCount;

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

            int workerCount = _settings.WorkerCount;
            _workerIds = new string[workerCount];
            for (int i = 0; i < workerCount; i++)
            {
                _workerIds[i] = _settings.GetWorkerId(i);
            }

            _maxStackOf = _catalog.GetMaxStack;
            _roster = CreateRoster();

            // 맨 끝이다. Register 가 RestoreState 를 부른다. 여기까지 에셋만 읽었다 (다른 주인을 읽지 않는다).
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<WorkAssignRequested>(OnWorkAssignRequested);
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<DayStarted>(OnDayStarted);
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
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<DayStarted>(OnDayStarted);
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
                return WorkStatus.NoBarn;
            }

            WorkStatus status = _roster.GetStatus(job, _day);
            if (status == WorkStatus.DayOff && UsesCrate(job) && _roster.CrateRoom == 0)
            {
                return WorkStatus.BoxFull;
            }

            return status;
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

            _roster.Assign(job, worker);
            Refresh();
            _bus.Publish(new WorkerHired());
            return true;
        }

        /// <summary>일꾼 창을 지금의 배정으로 채워 띄우고 닫힐 때까지 기다린다. DayCycle 의 흐름만 부른다 (잠근 뒤에).</summary>
        public async Awaitable ShowBoardAsync(CancellationToken cancellationToken)
        {
            // 열 때마다 채운다. 닫힌 사이에 날과 호감도가 바뀐다.
            Refresh();
            await _panel.ShowAsync(cancellationToken);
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

        // 그 일을 지금 맡길 수 있는가. 지금의 일은 전부 언제나 열려 있다.
        private bool IsJobOpen(int job)
        {
            return true;
        }

        // 그 일이 가져온 것을 받는 상자에 넣는 일인가.
        private bool UsesCrate(int job)
        {
            WorkJob kind = _settings.GetJob(job);
            return kind == WorkJob.Ranch || kind == WorkJob.Gather;
        }

        // 목록에 받는 상자를 쓰는 일이 있는가. 없으면 창이 상자를 숨긴다.
        private bool HasCrateJob()
        {
            return _settings.IndexOfJob(WorkJob.Ranch) >= 0 || _settings.IndexOfJob(WorkJob.Gather) >= 0;
        }

        // 그 일에 그날 할 일이 있는가. 바꾸기 전에 묻고 아무것도 바꾸지 않는다. 참이면 DoWork 는 반드시 무엇인가를 바꾼다.
        private bool HasWork(int job, int day)
        {
            switch (_settings.GetJob(job))
            {
                case WorkJob.Water:
                    // 비 오는 날인가는 날짜로 묻는다. 밭이 비로 이미 젖었는지에 기대면 같은 이벤트를 듣는 밭과의 순서가 결과를 바꾼다.
                    return _seasons.GetWeather(day) != Weather.Rain && _farm.DryPlotCount > 0;
                default:
                    return false;
            }
        }

        // 그 일을 한다. 받는 상자로 가져온 아이템의 수를 돌려준다.
        private int DoWork(int job, int day)
        {
            switch (_settings.GetJob(job))
            {
                case WorkJob.Water:
                    _farm.WaterAll();
                    return 0;
                default:
                    return 0;
            }
        }

        // 새 날의 하루치. 일의 순서대로, 일마다 (맡은 주민이 있다, 할 일이 있다, 재화가 일당 이상이다) 일 때만 일하고 일당이 나간다.
        // 처음부터 끝까지 await 가 없다. DayCycle 이 같은 동기 구간의 끝에서 저장하므로 일한 것과 나간 일당이 같은 저장에 실린다.
        private void SettleDay(int day, DaySummary summary)
        {
            int wages = 0;
            int brought = 0;
            int skipped = 0;
            int jobCount = _roster.JobCount;
            for (int job = 0; job < jobCount; job++)
            {
                if (_roster.GetWorker(job) == WorkRoster.NoWorker)
                {
                    continue;
                }

                // 할 일이 없던 날은 일당도 기록도 없다. 재화보다 먼저 본다 (재화가 없어도 돈이 모자랐던 날로 적지 않는다).
                if (!HasWork(job, day))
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

                brought += DoWork(job, day);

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

            // 0 이면 그 줄을 내지 않는다. 비운 날들의 것은 같은 정산에서 합쳐진다.
            if (wages > 0)
            {
                summary.AddCount(WagesLabel, wages, WagesLineOrder);
            }

            if (skipped > 0)
            {
                summary.AddCount(SkippedLabel, skipped, SkippedLineOrder);
            }
        }

        // 창이 닫혀 있어도 채운다. 줄이나 버튼이 모자라면 창이 오류를 남기고, 여기서는 있는 데까지만 채운다.
        private void Refresh()
        {
            _panel.SetRequiredLevel(_settings.MinFriendshipLevel);
            _panel.SetRowCount(_roster.JobCount);

            int rows = Mathf.Min(_roster.JobCount, _panel.RowCapacity);
            int columns = Mathf.Min(_roster.WorkerCount, _panel.ColumnCount);
            for (int c = 0; c < columns; c++)
            {
                _panel.SetColumn(c, _workerIds[c]);
            }

            for (int r = 0; r < rows; r++)
            {
                _panel.SetRow(r, _settings.GetWage(r), GetStatus(r));
                for (int c = 0; c < columns; c++)
                {
                    // 맡은 주민의 버튼은 언제나 눌린다 (그만두게 하기는 문턱을 보지 않는다).
                    bool isAssigned = _roster.GetWorker(r) == c;
                    _panel.SetCell(r, c, isAssigned, isAssigned || (IsJobOpen(r) && IsEligible(c)));
                }
            }

            // 상한 0 이면 창이 상자를 숨긴다.
            _panel.SetCrate(_roster.CrateCount, HasCrateJob() ? _roster.CrateCapacity : 0);
        }

        private void OnWorkAssignRequested(WorkAssignRequested message)
        {
            Toggle(message.JobIndex, message.WorkerIndex);
        }

        // DayCycle 이 날짜를 넘긴 직후, 저장 전에 부른다. 날짜는 이 메시지의 것을 쓴다 (비운 날들의 고리 안에서는 _day 가 옛 날짜다).
        private void OnDayStarted(DayStarted message)
        {
            SettleDay(message.Day, message.Summary);
        }

        // 분마다 온다. 대입 하나고 할당이 없다.
        private void OnClockChanged(ClockChanged message)
        {
            _day = message.Day;
        }
    }
}
