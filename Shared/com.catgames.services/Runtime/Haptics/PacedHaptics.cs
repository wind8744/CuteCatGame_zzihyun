using System;
using CatGames.Core.Settings;

namespace CatGames.Haptics
{
    /// <summary>
    /// 게임이 쓰는 진동의 앞문: 기기 설정(진동)이 꺼져 있으면 조용하고, 짧은 틈 안에 잇달아 오면 앞의 것보다 센 것만 낸다.
    /// 약한 떨림이 이어지면 무슨 일인지 알 수 없다. 시각은 부르는 쪽이 준다 (멈춘 시계에서도 흐르는 실제 시간). 할당이 없다.
    /// </summary>
    public sealed class PacedHaptics
    {
        private readonly IHaptics _haptics;
        private readonly DeviceSettings _settings;
        private readonly double _minGap;

        private HapticKind _lastKind;
        private double _lastTime = double.NegativeInfinity;

        /// <summary>minGap 초 안에 또 오면 앞의 것보다 센 것만 낸다.</summary>
        public PacedHaptics(IHaptics haptics, DeviceSettings settings, float minGap)
        {
            _haptics = haptics ?? throw new ArgumentNullException(nameof(haptics));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _minGap = minGap;
        }

        /// <summary>진동 하나를 청한다. now 는 지금의 실제 시각 (초). 냈으면 true.</summary>
        public bool Play(HapticKind kind, double now)
        {
            if (!_settings.IsVibrationOn) return false;

            // HapticKind 의 번호가 세기의 순서다
            if (now - _lastTime < _minGap && kind <= _lastKind) return false;
            _lastTime = now;
            _lastKind = kind;
            _haptics.Play(kind);
            return true;
        }
    }
}
