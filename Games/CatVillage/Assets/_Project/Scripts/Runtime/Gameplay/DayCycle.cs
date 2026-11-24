using System;
using System.IO;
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
    /// <summary>하루를 맡는다. 시계를 돌리고, 하루의 끝에 닿으면 재우고, 잠자기 흐름을 실행한다.</summary>
    public sealed class DayCycle : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "clock";
        private const int SaveSectionVersion = 1;

        [SerializeField] private DaySettings _settings;
        [SerializeField] private WorldController _world;
        [SerializeField] private PlayerController _player;
        [SerializeField] private ScreenFader _fader;
        [SerializeField] private ModalPanel _sleepConfirm;
        [SerializeField] private ModalPanel _daySummary;

        private EventBus _bus;
        private SaveSystem _saves;
        private GameClock _clock;
        private bool _isBusy;

        /// <summary>1 부터 세는 날짜.</summary>
        public int Day => _clock.Day;

        /// <summary>자정부터 센 분.</summary>
        public int MinuteOfDay => _clock.MinuteOfDay;

        /// <summary>잠자기 확인이 뜬 순간부터 아침에 화면이 다 밝아질 때까지 true. 이 동안 시계가 멈추고 입력이 잠긴다.</summary>
        public bool IsBusy => _isBusy;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();
            _clock = new GameClock(_settings.WakeMinute, _settings.BedtimeMinute, _settings.SecondsPerGameMinute);

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 그 전에 시계가 만들어져 있어야 한다.
            _saves.Register(this);
        }

        private void OnEnable()
        {
            _bus.Subscribe<SleepRequested>(OnSleepRequested);
        }

        private void Start()
        {
            PublishClock();
        }

        private void Update()
        {
            Advance(Time.deltaTime);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<SleepRequested>(OnSleepRequested);
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>
        /// 실제 시간을 흘린다. Update 가 매 프레임 Time.deltaTime 으로 부르는 것과 같은 경로이고 테스트가 시간을 넘길 때도 쓴다.
        /// 잠자기 흐름이나 지역 전환 중에는 아무 일도 하지 않는다. 하루의 끝에 닿아 있으면 강제 취침을 요청한다.
        /// </summary>
        public void Advance(float seconds)
        {
            if (_isBusy || _world.IsTransitioning)
            {
                return;
            }

            if (_clock.Tick(seconds))
            {
                PublishClock();
            }

            // 이벤트 한 번이 아니라 상태를 매번 확인한다. 흐름이 실패로 끝나도 다음 호출에서 다시 요청된다.
            if (_clock.IsDayOver)
            {
                _bus.Publish(new SleepRequested(true));
            }
        }

        /// <summary>날짜와 분을 바로 바꾸고 ClockChanged 를 발행한다. 범위를 벗어난 값은 잘라 넣는다. 테스트와 디버그용이다.</summary>
        public void SetTime(int day, int minuteOfDay)
        {
            _clock.Set(day, minuteOfDay);
            PublishClock();
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(new ClockSaveData(_clock.Day, _clock.MinuteOfDay));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 시계는 기본값으로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던진다.
            ClockSaveData data = JsonUtility.FromJson<ClockSaveData>(json);
            if (data == null)
            {
                throw new InvalidDataException("clock 섹션이 비어 있다");
            }

            // 이 게임은 1 보다 작은 날짜를 쓰지 않는다. JsonUtility 는 타입이 어긋난 값을 조용히 0 으로 만들므로 여기서 걸러 낸다.
            if (data.Day < GameClock.FirstDay)
            {
                throw new InvalidDataException("clock 섹션의 날짜가 1 보다 작다: " + data.Day);
            }

            // 분과 날짜의 상한은 에셋 수치가 바뀌면 정상 저장도 벗어날 수 있다. 던지지 않고 잘라 넣는다.
            _clock.Set(data.Day, data.MinuteOfDay);
            if (_clock.Day != data.Day || _clock.MinuteOfDay != data.MinuteOfDay)
            {
                CatLog.Warn("[DayCycle] ClockClamped: 저장된 시각이 범위를 벗어나 잘라 넣었다", this);
            }
        }

        private async void OnSleepRequested(SleepRequested message)
        {
            if (_isBusy || _world.IsTransitioning)
            {
                return;
            }

            // 파괴된 뒤에는 읽을 수 없으므로 첫 await 전에 지역 변수에 담는다.
            CancellationToken token = destroyCancellationToken;
            _isBusy = true;
            _player.enabled = false;
            try
            {
                await SleepAsync(message.IsForced, token);
            }
            catch (OperationCanceledException)
            {
                // 흐름 도중 씬이 내려갔다. 할 일이 없다.
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception, this);
                if (_fader != null)
                {
                    // 검은 화면에 갇히지 않게 바로 걷는다. 길이가 0 이면 그 자리에서 끝난다.
                    await _fader.FadeAsync(0f, 0f);
                }
            }
            finally
            {
                if (this != null)
                {
                    _isBusy = false;
                    if (_player != null)
                    {
                        _player.enabled = true;
                    }
                }
            }
        }

        // 확인 -> 어두워짐 -> 하루 넘김과 저장 -> 정산 -> 밝아짐. 위에서 아래로 한 번 읽으면 하루의 끝이다.
        private async Awaitable SleepAsync(bool isForced, CancellationToken token)
        {
            if (!isForced && !await _sleepConfirm.ShowAsync(token))
            {
                return;
            }

            await _fader.FadeAsync(1f, _settings.SleepFadeSeconds, token);
            DaySummary summary = EndDay(isForced);
            await _daySummary.ShowAsync(
                DaySummaryFormatter.FormatTitle(summary),
                DaySummaryFormatter.FormatBody(summary, _settings.ClockStepMinutes),
                token);
            await _fader.FadeAsync(0f, _settings.SleepFadeSeconds, token);
        }

        // await 가 없는 동기 구간이다. 상태가 반쯤 바뀐 채로 저장될 틈이 없다.
        private DaySummary EndDay(bool isForced)
        {
            var summary = new DaySummary(_clock.Day, _clock.MinuteOfDay, isForced);
            _bus.Publish(new DayEnded(summary));
            if (isForced)
            {
                // 실패하면 WorldController 가 오류를 남긴다. 그 자리에서 다음 날을 맞는 쪽이 24:00 에 갇히는 것보다 낫다.
                _world.PlaceAtWakeSpot();
            }

            _clock.StartNextDay();
            PublishClock();
            _saves.Save();
            return summary;
        }

        private void PublishClock()
        {
            _bus.Publish(new ClockChanged(_clock.Day, _clock.MinuteOfDay));
        }
    }
}
