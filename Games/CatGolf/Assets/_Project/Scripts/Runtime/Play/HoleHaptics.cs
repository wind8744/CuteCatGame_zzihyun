using UnityEngine;
using CatGames.Core;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatGolf.Play
{
    /// <summary>한 홀의 진동 (허브 §12): 당김의 눈금과 잡기, 다른 고양이의 앞발, 물은 가볍게, 치기는 중간, 넣으면 성공. 설정이 끄면 나지 않는다.</summary>
    public sealed class HoleHaptics : MonoBehaviour
    {
        private const float LeastGap = 0.04f;

        [SerializeField] private HoleRunner _runner;

        private PacedHaptics _haptics;

        private void OnEnable()
        {
            _runner.Happened += OnHappened;
        }

        private void Start()
        {
            _haptics = new PacedHaptics(Services.Get<IHaptics>(), Services.Get<DeviceSettings>(), LeastGap);
        }

        private void OnDisable()
        {
            _runner.Happened -= OnHappened;
        }

        private void OnHappened(GolfMoment moment)
        {
            if (_haptics == null) return;
            switch (moment.Kind)
            {
                case MomentKind.AimTicked:
                case MomentKind.Tapped:
                case MomentKind.BallCaught:
                case MomentKind.NabiBatted:
                case MomentKind.KkamiPushed:
                case MomentKind.Splashed:
                    Vibrate(HapticKind.Light);
                    break;
                case MomentKind.BallHit:
                case MomentKind.BellyHit:
                    Vibrate(HapticKind.Medium);
                    break;
                case MomentKind.Holed:
                case MomentKind.Dunked:
                    Vibrate(HapticKind.Success);
                    break;
            }
        }

        private void Vibrate(HapticKind kind)
        {
            _haptics.Play(kind, Time.realtimeSinceStartupAsDouble);
        }
    }
}
