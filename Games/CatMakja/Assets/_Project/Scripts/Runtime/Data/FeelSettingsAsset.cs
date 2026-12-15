using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 느낌 연출의 수치: 히트스톱, 흔들림, 카메라 (허브 §7.3, §6.4). 에셋 `SO_FeelSettings_Main`.
    /// 시뮬레이션 시계를 멈출 뿐이라 기록은 바뀌지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "CatMakja/FeelSettings", fileName = "SO_FeelSettings_Main")]
    public sealed class FeelSettingsAsset : ScriptableObject
    {
        // 히트스톱 (초, 실시간)
        [SerializeField] private float _hitStopShove = 0.05f;
        [SerializeField] private float _hitStopChargeMin = 0.08f;
        [SerializeField] private float _hitStopChargeMax = 0.12f;
        [SerializeField] private float _hitStopCap = 0.12f;
        [SerializeField] private float _hitStopRepeatWindow = 0.25f;
        [SerializeField] private float _hitStopRepeatScale = 0.5f;

        // 흔들림 (누적식)
        [SerializeField] private float _shakeShove = 0.25f;
        [SerializeField] private float _shakeWall = 0.35f;
        [SerializeField] private float _shakeCharge = 0.5f;
        [SerializeField] private float _shakeDecayPerSecond = 1.6f;
        [SerializeField] private float _shakeMaxOffset = 0.35f;
        [SerializeField] private float _shakeMaxDegrees = 1.5f;
        [SerializeField] private float _shakeFrequency = 28f;

        // 카메라
        [SerializeField] private float _cameraDamping = 0.15f;
        [SerializeField] private float _cameraMaxSpeed = 14f;
        [SerializeField] private float _cameraMinHeight = 15f;
        [SerializeField] private float _cameraWidthUnits = 8f;
        [SerializeField] private float _cameraOwnerHeight = 0.36f;
        [SerializeField] private float _cameraEndMargin = 6f;
        [SerializeField] private float _cameraBlockLeadMax = 4.5f;
        [SerializeField] private float _cameraOwnerMargin = 0.15f;

        // 구간의 길이 (초)
        [SerializeField] private float _halfEndSeconds = 1.5f;
        [SerializeField] private float _swapSeconds = 2.5f;

        public float HitStopShove => _hitStopShove;
        public float HitStopChargeMin => _hitStopChargeMin;
        public float HitStopChargeMax => _hitStopChargeMax;
        public float HitStopCap => _hitStopCap;
        public float HitStopRepeatWindow => _hitStopRepeatWindow;
        public float HitStopRepeatScale => _hitStopRepeatScale;
        public float ShakeShove => _shakeShove;
        public float ShakeWall => _shakeWall;
        public float ShakeCharge => _shakeCharge;
        public float ShakeDecayPerSecond => _shakeDecayPerSecond;
        public float ShakeMaxOffset => _shakeMaxOffset;
        public float ShakeMaxDegrees => _shakeMaxDegrees;
        public float ShakeFrequency => _shakeFrequency;
        public float CameraDamping => _cameraDamping;
        public float CameraMaxSpeed => _cameraMaxSpeed;
        public float CameraMinHeight => _cameraMinHeight;
        public float CameraWidthUnits => _cameraWidthUnits;

        /// <summary>달리는 턴에 따라가는 고양이를 두는 높이 (화면 아래에서의 몫). 엄지가 덮는 아래쪽에는 지나온 길만 보이게 한다 (허브 §6.2).</summary>
        public float CameraOwnerHeight => _cameraOwnerHeight;

        /// <summary>결승선 위로 더 보이는 거리 (u). 결승 아치(꼭대기 3.7 u)가 화면 위의 HUD 줄 아래로 다 들어오는 길이다.</summary>
        public float CameraEndMargin => _cameraEndMargin;
        public float CameraBlockLeadMax => _cameraBlockLeadMax;
        public float CameraOwnerMargin => _cameraOwnerMargin;
        public float HalfEndSeconds => _halfEndSeconds;
        public float SwapSeconds => _swapSeconds;
    }
}
