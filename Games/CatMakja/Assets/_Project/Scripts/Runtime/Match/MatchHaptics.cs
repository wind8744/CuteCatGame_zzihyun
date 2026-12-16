using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기의 진동 (허브 §13): 내 돌진은 가볍게, 내가 맞으면 중간, 내 모아 치기가 맞으면 세게, 이기면 성공. 모아 치기가 다 모였을 때도 가볍게 한 번 (손을 뗄 때를 화면을 보지 않고 안다).
    /// 내 고양이의 일에만 울리고 기기 설정(진동)을 따른다. 잇달아 오면 더 센 것만 울린다: 약한 떨림이 이어지면 무슨 일인지 알 수 없다.
    /// </summary>
    public sealed class MatchHaptics : MonoBehaviour
    {
        [SerializeField] private MatchRunner _match;

        // 이 안에 또 오면 앞의 것보다 센 것만 울린다 (초)
        [SerializeField] private float _minGap = 0.12f;

        private IHaptics _haptics;
        private DeviceSettings _settings;
        private EventBus _bus;
        private HapticKind _lastKind;
        private float _lastTime = float.NegativeInfinity;
        private bool _wasReady;

        private void OnEnable()
        {
            GameServices.EnsureRegistered();
            _haptics = Services.Get<IHaptics>();
            _settings = Services.Get<DeviceSettings>();
            _bus = Services.Get<EventBus>();
            _match.SimEventRaised += OnSimEventRaised;
            _match.Advanced += OnAdvanced;
            _bus.Subscribe<MatchEnded>(OnMatchEnded);
            _bus.Subscribe<RewardShown>(OnRewardShown);
        }

        private void OnDisable()
        {
            _match.SimEventRaised -= OnSimEventRaised;
            _match.Advanced -= OnAdvanced;
            _bus.Unsubscribe<MatchEnded>(OnMatchEnded);
            _bus.Unsubscribe<RewardShown>(OnRewardShown);
        }

        // HapticKind 의 번호가 세기의 순서다
        private void Play(HapticKind kind)
        {
            if (!_settings.IsVibrationOn) return;
            float now = Time.unscaledTime;
            if (now - _lastTime < _minGap && kind <= _lastKind) return;
            _lastTime = now;
            _lastKind = kind;
            _haptics.Play(kind);
        }

        private void OnSimEventRaised(SimEvent e)
        {
            int me = _match.Director.PlayerCat;
            switch (e.Type)
            {
                case SimEventType.LungeStart when e.Actor == me:
                case SimEventType.ItemUsed when e.Actor == me:
                    Play(HapticKind.Light);
                    break;
                case SimEventType.Hit when e.Actor == me:
                    Play((e.Flags & SimEvent.FlagCharged) != 0 ? HapticKind.Heavy : HapticKind.Medium);
                    break;
                case SimEventType.Hit when e.Target == me:
                case SimEventType.Clash when e.Actor == me || e.Target == me:
                case SimEventType.ArmorOn when e.Actor == me:
                case SimEventType.YarnHit when e.Actor == me || e.Target == me:
                case SimEventType.YarnReturned when e.Actor == me:
                case SimEventType.ItemBlocked when e.Actor == me || e.Target == me:
                case SimEventType.SpringLaunch when e.Target == me:
                case SimEventType.SpringBump when e.Target == me:
                case SimEventType.CucumberScare when e.Target == me:
                case SimEventType.VacuumBump when e.Actor == me || e.Target == me:
                case SimEventType.VacuumCrash when e.Actor == me:
                case SimEventType.HazardBump when e.Target == me:
                case SimEventType.Fall when e.Actor == me:
                    Play(HapticKind.Medium);
                    break;
            }
        }

        private void OnAdvanced()
        {
            CatBody me = _match.Director.World.GetCat(_match.Director.PlayerCat);
            bool isReady = me.State == CatState.Charge && me.HoldTime >= _match.Director.World.Tuning.ChargeMinHold;
            if (isReady && !_wasReady) Play(HapticKind.Light);
            _wasReady = isReady;
        }

        // 결과 카드가 승패를 보이는 순간이다
        private void OnMatchEnded(MatchEnded message)
        {
            if (message.PlayerWon) Play(HapticKind.Success);
        }

        private void OnRewardShown(RewardShown message)
        {
            Play(HapticKind.Success);
        }
    }
}
