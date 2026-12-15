using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기의 진동 (허브 §13): 내 돌진은 가볍게, 내가 맞으면 중간, 내 모아 치기가 맞으면 세게, 이기면 성공.
    /// 내 고양이의 일에만 울리고 기기 설정(진동)을 따른다.
    /// </summary>
    public sealed class MatchHaptics : MonoBehaviour
    {
        [SerializeField] private MatchRunner _match;

        private IHaptics _haptics;
        private DeviceSettings _settings;

        private void OnEnable()
        {
            GameServices.EnsureRegistered();
            _haptics = Services.Get<IHaptics>();
            _settings = Services.Get<DeviceSettings>();
            _match.SimEventRaised += OnSimEventRaised;
            _match.MatchEnded += OnMatchEnded;
        }

        private void OnDisable()
        {
            _match.SimEventRaised -= OnSimEventRaised;
            _match.MatchEnded -= OnMatchEnded;
        }

        private void Play(HapticKind kind)
        {
            if (_settings.IsVibrationOn) _haptics.Play(kind);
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
                case SimEventType.ItemBlocked when e.Actor == me || e.Target == me:
                case SimEventType.SpringLaunch when e.Target == me:
                case SimEventType.CucumberScare when e.Target == me:
                case SimEventType.VacuumBump when e.Actor == me || e.Target == me:
                case SimEventType.VacuumCrash when e.Actor == me:
                case SimEventType.HazardBump when e.Target == me:
                case SimEventType.Fall when e.Actor == me:
                    Play(HapticKind.Medium);
                    break;
            }
        }

        private void OnMatchEnded()
        {
            if (_match.Director.PlayerWon) Play(HapticKind.Success);
        }
    }
}
