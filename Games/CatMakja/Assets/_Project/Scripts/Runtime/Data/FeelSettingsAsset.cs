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
        [SerializeField] private float _shakeGrit = 0.3f;
        [SerializeField] private float _shakePushPerPower = 0.1f;

        // 기기 설정 '흔들림 줄이기' 를 켰을 때: 자리의 흔들림을 이만큼으로 줄이고 회전은 없앤다
        [SerializeField] private float _shakeReducedScale = 0.25f;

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
        [SerializeField] private float _lineupSeconds = 3f;

        // 소품을 고르는 대진 카드는 다섯을 읽을 만큼 기다린다. 고를 때마다 다시 잰다.
        [SerializeField] private float _itemLineupSeconds = 12f;
        [SerializeField] private float _sweepSeconds = 1.5f;
        [SerializeField] private float _matchEndSeconds = 1.8f;

        // 카드는 이만큼 본 뒤에 눌러 넘길 수 있다 (치던 손이 넘겨 버리지 않게)
        [SerializeField] private float _cardSkipAfter = 1f;

        // 구르거나 나는 동안 누른 소품 단추를 이만큼 기억한다
        [SerializeField] private float _itemPressBuffer = 0.2f;

        // 계속을 누른 뒤의 3·2·1
        [SerializeField] private float _resumeSeconds = 1.5f;

        // 남은 시간이 이만큼이면 막판이다 (음악이 바뀌고 시계가 붉어진다)
        [SerializeField] private float _rushSeconds = 10f;

        // 화면 밖의 장치가 이만큼 가까이 오면 가장자리에서 알린다 (u)
        [SerializeField] private float _hazardPointerRange = 18f;

        public float HazardPointerRange => _hazardPointerRange;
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

        /// <summary>근성이 켜지는 순간.</summary>
        public float ShakeGrit => _shakeGrit;

        /// <summary>맞은 쪽으로 카메라를 미는 거리 (u, 밀치기의 세기 1 마다).</summary>
        public float ShakePushPerPower => _shakePushPerPower;
        public float ShakeReducedScale => _shakeReducedScale;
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
        public float LineupSeconds => _lineupSeconds;

        /// <summary>소품을 고르는 대진 카드의 길이.</summary>
        public float ItemLineupSeconds => _itemLineupSeconds;
        public float SweepSeconds => _sweepSeconds;
        public float MatchEndSeconds => _matchEndSeconds;
        public float CardSkipAfter => _cardSkipAfter;

        /// <summary>소품 단추를 미리 누른 것을 기억하는 시간.</summary>
        public float ItemPressBuffer => _itemPressBuffer;
        public float ResumeSeconds => _resumeSeconds;
        public float RushSeconds => _rushSeconds;
    }
}
