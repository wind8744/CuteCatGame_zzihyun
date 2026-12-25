using UnityEngine;
using CatGames.CatMakja.Sim;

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
        [SerializeField] private float _cameraOwnerMargin = 0.3f;

        // 달리는 턴의 준비: 길목으로 물러서는 상대 (출발선에서 13 u 쯤) 의 머리 끝 (발에서 Head u) 이 화면의 이 높이(0..1)를 넘지 않게 물러서서 올려다본다.
        // 위쪽 점수판의 줄 (기기에 따라 84.7–86 %) 의 바로 밑이다. 내 고양이의 발은 Min (조작 단추의 바로 위) 보다 내려가지 않는다.
        // 모자라는 만큼은 ZoomMax 배까지 물러서고 (옆으로는 MaxWidth u 까지만: 그려 둔 옆 풍경의 폭), 달리기가 시작되면 Return 초에 걸쳐 돌아온다.
        [SerializeField] private float _cameraPrepRivalHeight = 0.84f;
        [SerializeField] private float _cameraPrepRivalHead = 1.5f;
        [SerializeField] private float _cameraPrepOwnerMin = 0.24f;
        [SerializeField] private float _cameraPrepReturnSeconds = 0.6f;
        [SerializeField] private float _cameraPrepZoomMax = 1.7f;
        [SerializeField] private float _cameraPrepMaxWidth = 26f;

        // 구간의 길이 (초)
        [SerializeField] private float _halfEndSeconds = 1.5f;
        [SerializeField] private float _swapSeconds = 2.5f;
        [SerializeField] private float _lineupSeconds = 3f;

        // 소품을 고르는 대진 카드는 다섯을 읽을 만큼 기다린다. 고를 때마다 다시 잰다.
        [SerializeField] private float _itemLineupSeconds = 12f;

        // 온라인의 소품 고르기: 시간이 다 된 뒤 방장이 손님의 마지막 말을 기다리는 틈, 모두 고른 뒤 서로의 소품을 보는 박자
        [SerializeField] private float _pickGraceSeconds = 0.4f;
        [SerializeField] private float _pickRevealSeconds = 1f;
        [SerializeField] private float _sweepSeconds = 1.5f;
        [SerializeField] private float _matchEndSeconds = 1.8f;

        // 다시 보기가 없으면 끝난 순간에 이만큼 더 머문다: 마지막 중계를 읽는다
        [SerializeField] private float _endLineSeconds = 0.5f;

        // 카드는 이만큼 본 뒤에 눌러 넘길 수 있다 (치던 손이 넘겨 버리지 않게)
        [SerializeField] private float _cardSkipAfter = 1f;

        // 계속을 누른 뒤의 3·2·1
        [SerializeField] private float _resumeSeconds = 1.5f;

        // 남은 시간이 이만큼이면 막판이다 (음악이 바뀌고 시계가 붉어진다)
        [SerializeField] private float _rushSeconds = 10f;

        // 화면 밖의 장치가 이만큼 가까이 오면 가장자리에서 알린다 (u)
        [SerializeField] private float _hazardPointerRange = 18f;

        // 슬로모션 (허브 §7.3): 판의 시간이 흐르는 배율, 길이(실시간 초), 한 턴에 몇 번까지, 다시 걸리기까지 쉬는 시간
        [SerializeField] private float _slowScale = 0.35f;
        [SerializeField] private float _slowSeconds = 0.6f;
        [SerializeField] private int _slowPerTurn = 2;
        [SerializeField] private float _slowRestSeconds = 1.5f;

        // 선이 이만큼 앞이고(u) 남은 시간이 이만큼이거나 막는 고양이가 이 안에 있으면 간발의 완주다
        [SerializeField] private float _slowFinishRange = 1.1f;
        [SerializeField] private float _slowClockSeconds = 1.5f;
        [SerializeField] private float _slowRivalRange = 1.6f;

        // 선을 이만큼 남기고 막혔으면 마지막 순간의 막기다 (u)
        [SerializeField] private float _slowBlockRange = 2f;

        // 슬로모션 동안 카메라가 다가가는 정도와, 다가가고 물러나는 빠르기 (초당)
        [SerializeField] private float _slowZoom = 0.92f;
        [SerializeField] private float _zoomRate = 7f;

        // 다시 보기 (허브 §12.3): 배속, 길이(화면의 초), 장면 앞의 여유(판의 초), 눌러 넘기기까지, 보여 줄 만한 점수, 카메라
        [SerializeField] private float _replaySpeed = 0.5f;
        [SerializeField] private float _replaySeconds = 3f;
        [SerializeField] private float _replayLeadSeconds = 0.4f;
        [SerializeField] private float _replaySkipAfter = 0.3f;
        [SerializeField] private float _replayMinScore = 7f;
        [SerializeField] private float _replayPlayerScale = 1.2f;
        [SerializeField] private float _replayZoom = 0.78f;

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
        public float CameraPrepRivalHeight => _cameraPrepRivalHeight;
        public float CameraPrepRivalHead => _cameraPrepRivalHead;
        public float CameraPrepOwnerMin => _cameraPrepOwnerMin;
        public float CameraPrepReturnSeconds => _cameraPrepReturnSeconds;
        public float CameraPrepZoomMax => _cameraPrepZoomMax;
        public float CameraPrepMaxWidth => _cameraPrepMaxWidth;
        public float HalfEndSeconds => _halfEndSeconds;
        public float SwapSeconds => _swapSeconds;
        public float LineupSeconds => _lineupSeconds;

        /// <summary>소품을 고르는 대진 카드의 길이.</summary>
        public float ItemLineupSeconds => _itemLineupSeconds;

        /// <summary>온라인: 고르는 시간이 다 된 뒤 방장이 손님의 마지막 말을 기다리는 틈.</summary>
        public float PickGraceSeconds => _pickGraceSeconds;

        /// <summary>온라인: 모두 고른 뒤 턴을 열기까지, 서로의 소품을 보는 박자.</summary>
        public float PickRevealSeconds => _pickRevealSeconds;
        public float SweepSeconds => _sweepSeconds;
        public float MatchEndSeconds => _matchEndSeconds;
        public float EndLineSeconds => _endLineSeconds;
        public float CardSkipAfter => _cardSkipAfter;
        public float ResumeSeconds => _resumeSeconds;
        public float RushSeconds => _rushSeconds;

        /// <summary>슬로모션 동안 판의 시간이 흐르는 배율.</summary>
        public float SlowScale => _slowScale;
        public float SlowSeconds => _slowSeconds;
        public int SlowPerTurn => _slowPerTurn;
        public float SlowRestSeconds => _slowRestSeconds;
        public float SlowFinishRange => _slowFinishRange;
        public float SlowClockSeconds => _slowClockSeconds;
        public float SlowRivalRange => _slowRivalRange;
        public float SlowBlockRange => _slowBlockRange;

        /// <summary>
        /// 판의 시간을 만지는 값 (히트스톱, 슬로모션) 을 엔진 없는 묶음에 옮겨 적는다. 오프라인의 감독과 온라인의 넷 스텝이 같은 규칙 (FeelRules) 에 넘긴다.
        /// </summary>
        public void CopyTo(FeelTuning into)
        {
            into.HitStopShove = _hitStopShove;
            into.HitStopChargeMin = _hitStopChargeMin;
            into.HitStopChargeMax = _hitStopChargeMax;
            into.HitStopCap = _hitStopCap;
            into.HitStopRepeatWindow = _hitStopRepeatWindow;
            into.HitStopRepeatScale = _hitStopRepeatScale;
            into.SlowScale = _slowScale;
            into.SlowSeconds = _slowSeconds;
            into.SlowPerTurn = _slowPerTurn;
            into.SlowRestSeconds = _slowRestSeconds;
            into.SlowFinishRange = _slowFinishRange;
            into.SlowClockSeconds = _slowClockSeconds;
            into.SlowRivalRange = _slowRivalRange;
            into.SlowBlockRange = _slowBlockRange;
        }

        /// <summary>슬로모션 동안 비추는 높이의 몫 (1 보다 작으면 다가간다).</summary>
        public float SlowZoom => _slowZoom;
        public float ZoomRate => _zoomRate;
        public float ReplaySpeed => _replaySpeed;

        /// <summary>다시 보기의 길이 (화면의 초).</summary>
        public float ReplaySeconds => _replaySeconds;
        public float ReplayLeadSeconds => _replayLeadSeconds;
        public float ReplaySkipAfter => _replaySkipAfter;

        /// <summary>이 점수에 못 미치는 턴에는 다시 보기가 없다 (HighlightWatch).</summary>
        public float ReplayMinScore => _replayMinScore;
        public float ReplayPlayerScale => _replayPlayerScale;
        public float ReplayZoom => _replayZoom;
    }
}
