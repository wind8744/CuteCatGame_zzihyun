using System.Globalization;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 세이브 섹션 "atelier" 의 주인 (M11b). 공방의 단계와 설비의 칸에 든 것을 들고 있다 (AtelierLedger).
    /// 칸이 다 됐는가는 날짜에서 나온다. 날이 바뀌어도 장부를 건드리지 않으므로 잠, 꺼 둔 날, 날 건너뛰기가 같은 결과다.
    /// 지금은 장부와 저장뿐이다: 공방을 사는 길, 월드의 설비, 손으로 넣고 꺼내기, 일꾼은 뒤의 단계가 붙인다 (지금 게임에서는 0 단계로 남는다).
    /// 프레임마다 도는 메시지가 없다.
    /// </summary>
    public sealed class AtelierController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "atelier";
        private const int SaveSectionVersion = AtelierSaveCodec.CurrentVersion;

        // 공방을 짓지 않은 단계.
        private const int BaseLevel = 0;

        [SerializeField] private AtelierSettings _settings;
        [SerializeField] private ExpansionSettings _expansion;

        private EventBus _bus;
        private SaveSystem _saves;
        private AtelierLedger _ledger;

        // 마지막 ClockChanged 의 날짜. 칸이 다 됐는가가 쓴다.
        private int _day = GameClock.FirstDay;

        // 복원한 기록의 너무 먼 "다 되는 날"을 이미 당겼는가. 복원된 날짜를 처음 들은 때에 한 번 한다.
        private bool _hasPulledReadyDays;

        /// <summary>공방의 단계 (0 이 아직 짓지 않은 것).</summary>
        public int Level => _ledger.Level;

        /// <summary>공방의 끝 단계.</summary>
        public int MaxLevel => _ledger.MaxLevel;

        /// <summary>공방을 지었으면 true (1 단계 이상).</summary>
        public bool IsBuilt => _ledger.Level > BaseLevel;

        /// <summary>다음 단계로 올리는 값 (0 단계에서는 짓는 값). 이미 끝 단계면 0.</summary>
        public int NextExpansionPrice => _ledger.Level < _ledger.MaxLevel ? _expansion.GetAtelierPrice(_ledger.Level + 1) : 0;

        /// <summary>설비의 수 (아직 열리지 않은 설비도 센다).</summary>
        public int StationCount => _ledger.StationCount;

        /// <summary>차 있는 칸의 수 (모든 설비, 만드는 중과 다 됨을 합쳐).</summary>
        public int FilledCount => _ledger.SlotCount;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            _ledger = CreateLedger();

            // 등록하는 이 호출 안에서 RestoreState 가 불려 장부를 바꿔 끼운다. 그래서 맨 끝이다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<ClockChanged>(OnClockChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>지금 단계에서 그 설비의 칸의 수. 공방이 없거나 그 단계에 아직 없는 설비거나 번호가 범위 밖이면 0.</summary>
        public int GetCapacity(int station)
        {
            return IsStation(station) ? _ledger.GetCapacity(station) : 0;
        }

        /// <summary>그 설비의 차 있는 칸의 수 (만드는 중과 다 됨). 범위 밖이면 0.</summary>
        public int CountFilled(int station)
        {
            return IsStation(station) ? _ledger.CountFilled(station) : 0;
        }

        /// <summary>그 설비에 오늘 다 되어 있는 칸의 수. 범위 밖이면 0.</summary>
        public int CountReady(int station)
        {
            return IsStation(station) ? _ledger.CountReady(station, _day) : 0;
        }

        /// <summary>그 설비의 빈 칸의 수. 범위 밖이면 0.</summary>
        public int CountFree(int station)
        {
            return IsStation(station) ? _ledger.CountFree(station) : 0;
        }

        /// <summary>
        /// 공방을 한 단계 올린다 (0 단계에서는 짓는다). 그 단계의 칸이 그 자리에서 열린다. 이미 끝 단계면 아무것도 바꾸지 않고 false.
        /// 값을 치르지 않고, 알리지 않고, 저장하지 않는다 (단계는 다음 저장에 실린다). 값을 치르는 길은 뒤의 단계가 붙인다.
        /// </summary>
        public bool Expand()
        {
            return _ledger.Expand();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(AtelierSaveCodec.Capture(_ledger));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 장부는 빈 채 (0 단계) 로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던지고, 빈 섹션이나 음수 단계면 코덱이 던진다. 기록 하나가 잘못된 것은 던지지 않고 그 기록만 버린다.
            AtelierSaveData data = JsonUtility.FromJson<AtelierSaveData>(json);

            // 새 장부에 읽은 뒤 끝에서 바꿔 끼운다. 코덱이 던져도 지금 장부는 건드려지지 않는다.
            AtelierLedger restored = CreateLedger();
            int dropped = AtelierSaveCodec.Restore(data, restored);
            _ledger = restored;
            _hasPulledReadyDays = false;

            // 끝 단계를 넘는 값은 잘라 읽는다 (수치를 줄인 빌드에서는 정상 저장도 넘는다).
            if (restored.Level != data.Level)
            {
                CatLog.Warn(
                    "[Atelier] LevelAdjusted: 저장된 공방의 단계를 고쳐 읽었다: " + data.Level.ToString(CultureInfo.InvariantCulture)
                    + " -> " + restored.Level.ToString(CultureInfo.InvariantCulture),
                    this);
            }

            // 설비나 가공품이 줄면 정상 저장도 남는다. 값이 잘못된 기록도 그것만 버린다 (던지면 지은 단계와 나머지 칸까지 잃는다).
            if (dropped > 0)
            {
                CatLog.Warn(
                    "[Atelier] RestoreAdjusted: 저장된 공방의 칸에서 쓸 수 없는 기록을 버렸다: " + dropped.ToString(CultureInfo.InvariantCulture), this);
            }
        }

        // 설비의 규칙과 끝 단계를 에셋에 묻는 빈 장부 (0 단계). 다른 MonoBehaviour 를 읽지 않는다 (Awake 순서에 기대지 않는다).
        private AtelierLedger CreateLedger()
        {
            int maxLevel = _expansion.AtelierLevelCount;
            var stations = new AtelierStation[_settings.StationCount];
            for (int i = 0; i < stations.Length; i++)
            {
                StationDefinition definition = _settings.GetStation(i);
                var slotCounts = new int[maxLevel];
                for (int level = 1; level <= maxLevel; level++)
                {
                    slotCounts[level - 1] = definition.GetSlotCount(level);
                }

                stations[i] = new AtelierStation(definition.Id, definition.Product.Id, definition.Nights, slotCounts);
            }

            return new AtelierLedger(stations, maxLevel);
        }

        private bool IsStation(int station)
        {
            return station >= 0 && station < _ledger.StationCount;
        }

        // 분마다 온다 (할당 없음). 처음 듣는 것은 DayCycle.Start 가 복원된 날짜로 낸 것이다: 씬의 모든 복원이 끝난 뒤고 첫 날 넘김보다 앞이다.
        // 복원은 시계의 주인을 읽지 않으므로 오늘이 며칠인지는 여기서 처음 안다. 그때 한 번, 오늘 넣은 것보다 늦게 되는 기록을 당긴다.
        private void OnClockChanged(ClockChanged message)
        {
            _day = message.Day;
            if (_hasPulledReadyDays)
            {
                return;
            }

            _hasPulledReadyDays = true;
            int pulled = _ledger.PullReadyDays(_day);
            if (pulled > 0)
            {
                CatLog.Warn(
                    "[Atelier] ReadyDayPulled: 오늘 넣은 것보다 늦게 되는 칸을 당겨 읽었다: " + pulled.ToString(CultureInfo.InvariantCulture), this);
            }
        }
    }
}
