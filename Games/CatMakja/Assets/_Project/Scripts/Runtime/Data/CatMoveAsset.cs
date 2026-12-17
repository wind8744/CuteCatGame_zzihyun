using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 고양이 몸의 움직임의 느낌: 발 구르기, 쏠림, 밀치기의 내밂, 날아감, 깃발의 늦음. 에셋 `SO_CatMove_Main`.
    /// 그리는 쪽의 수치다. 판의 규칙과 빠르기는 바뀌지 않는다. WeightRange 는 (가벼운 고양이, 무거운 고양이) 순서다.
    /// </summary>
    [CreateAssetMenu(menuName = "CatMakja/CatMove", fileName = "SO_CatMove_Main")]
    public sealed class CatMoveAsset : ScriptableObject
    {
        // 이 몸무게가 '가벼움' 과 '무거움' 의 끝이다 (CatSpec.Weight)
        [Header("Weight")]
        [SerializeField] private float _lightWeight = 0.87f;
        [SerializeField] private float _heavyWeight = 1.3f;

        // 걷기가 켜지고 꺼지는 속도 (u/s). 사이를 벌려 AI 의 잔걸음에 자세가 깜빡이지 않게 한다.
        [Header("Walk or run")]
        [SerializeField] private float _walkOn = 1.2f;
        [SerializeField] private float _walkOff = 0.5f;
        [SerializeField] private float _runOn = 3.4f;
        [SerializeField] private float _speedSmoothing = 18f;

        // 발 구르기: 간 거리로 세므로 빠르면 빨리 구르고 서면 멈춘다. 한 바퀴에 두 발을 구른다.
        [Header("Steps")]
        [SerializeField] private WeightRange _stridesPerUnit = new WeightRange(0.6f, 0.44f);
        [SerializeField] private WeightRange _hopHeight = new WeightRange(0.17f, 0.09f);
        [SerializeField] private WeightRange _hopStretch = new WeightRange(0.07f, 0.03f);
        [SerializeField] private WeightRange _landSquash = new WeightRange(0.08f, 0.17f);
        [SerializeField] private float _landSharpness = 3f;

        // 위아래로 갈 때는 뒤뚱거리고(도), 옆으로 갈 때는 앞뒤로 까딱인다
        [SerializeField] private WeightRange _waddleDegrees = new WeightRange(5.5f, 9.5f);
        [SerializeField] private WeightRange _gallopDegrees = new WeightRange(7f, 4f);
        [SerializeField] private WeightRange _waddleShift = new WeightRange(0.02f, 0.05f);
        [SerializeField] private float _stepBlend = 14f;
        [SerializeField] private float _fullStepSpeed = 3f;

        // 위로 달릴 때의 뒷모습. 켜지고 꺼지는 방향(위로 간 몫, 1 이 똑바로 위)의 사이를 벌리고 최소 시간을 두어 대각선에서 깜빡이지 않는다.
        // 똑바로 위에서 30 도 안이면 켜지고 50 도를 넘으면 꺼진다.
        [Header("Run back (seen from behind)")]
        [SerializeField] private float _runBackOn = 0.866f;
        [SerializeField] private float _runBackOff = 0.643f;
        [SerializeField] private float _runBackMinSeconds = 0.2f;

        // 걸음마다 꼬리가 좌우로 바뀌므로 걸음을 늦춰 부산하지 않게 한다 (옆모습 걸음에 곱한다)
        [SerializeField] private float _runBackStrideScale = 0.8f;

        // 발과 몸의 쏠림이 이미 그림에 있어 조금만 흔든다. 음수인 까닭: 왼발을 든 그림은 몸이 오른쪽으로 기울어 있다.
        [SerializeField] private WeightRange _runBackWaddleDegrees = new WeightRange(-1.5f, -3f);

        // 두 걸음의 정수리는 좌우로 다르다. 깃대는 이 빠르기로 옮겨 간다.
        [SerializeField] private float _runBackCrownFollow = 9f;

        // 옆으로 달리는 두 장은 발 번갈이가 아니라 뻗음(떠 있다)과 모음(딛는다)이다. 걸음의 앞 절반에 한 번 뛰고 뒤 절반은 딛는다 (옆모습 걸음에 곱한다).
        [Header("Run side (two pictures: stretched in the air, gathered on the ground)")]
        [SerializeField] private float _runSideStrideScale = 1.1f;

        // 쏠림: 가는 쪽으로 기울고, 방향을 바꾸면 지나쳤다가 돌아온다 (스프링)
        [Header("Lean")]
        [SerializeField] private float _leanPerSpeed = 1.7f;
        [SerializeField] private float _leanMax = 11f;
        [SerializeField] private WeightRange _leanSpring = new WeightRange(17f, 11f);
        [SerializeField] private WeightRange _leanDamping = new WeightRange(0.42f, 0.34f);

        // 달리기 시작하면 늘어나고 멈추면 눌린다 (속도가 1 u/s 바뀔 때마다 더하는 빠르기)
        [SerializeField] private WeightRange _bouncePerSpeed = new WeightRange(0.35f, 0.5f);
        [SerializeField] private WeightRange _bounceSpring = new WeightRange(24f, 17f);
        [SerializeField] private float _bounceDamping = 0.4f;
        [SerializeField] private float _bounceMax = 0.22f;

        // 돌아볼 때 몸이 얇아졌다 펴진다
        [SerializeField] private WeightRange _turnSeconds = new WeightRange(0.1f, 0.16f);
        [SerializeField] private float _turnWidth = 0.55f;

        // 옆모습 그림이 위아래로 달릴 때 코끝을 그쪽으로 든다 (도)
        [Header("Shove")]
        [SerializeField] private float _walkPitch = 9f;
        [SerializeField] private float _lungePitch = 26f;
        [SerializeField] private float _windupPitch = -14f;
        [SerializeField] private float _pitchSmoothing = 26f;
        [SerializeField] private float _windupSquash = 0.2f;
        [SerializeField] private float _windupPullBack = 0.12f;
        [SerializeField] private float _stretchToWidth = 0.6f;

        // 돌진: 그림을 늘이지 않는다 (눈이 얼굴의 절반인 2등신은 늘이면 얼굴이 무너진다). 밀치는 그림이 치는 쪽으로 이만큼 더 나갔다가 돌아온다 (u).
        [SerializeField] private float _lungeReach = 0.2f;
        [SerializeField] private float _lungeReachCharged = 0.32f;
        [SerializeField] private float _lungeReachOut = 45f;
        [SerializeField] private float _lungeReachBack = 9f;

        // 아래로 칠 때는 옆모습이 머리부터 내리꽂힌다 (도). 위로 칠 때는 뒷모습이 치는 쪽으로 기운다 (옆으로 다 갔을 때의 도).
        [SerializeField] private float _lungeDivePitch = 38f;
        [SerializeField] private float _shoveBackTurn = 20f;

        // 서서 모을 때 이보다 아래를 보면(보는 쪽의 y) 앞을 보고 선 그림이다: 화면 아래가 나아갈 쪽이다
        [SerializeField] private float _chargeFrontBelow = -0.7f;

        // 모아 치기: 차오를수록 부풀고 떨고, 문턱을 넘는 순간 한 번 튄다
        [SerializeField] private float _chargeSwell = 0.26f;
        [SerializeField] private float _chargeShake = 0.05f;
        [SerializeField] private float _chargeShakeSpeed = 45f;
        [SerializeField] private float _chargeReadyPop = 2.6f;
        [SerializeField] private float _chargeOrbit = 0.95f;
        [SerializeField] private float _chargeOrbitTurnsPerSecond = 1.6f;

        // 맞는 순간: 히트스톱 동안 맞은 몸이 떨고, 풀리면 출렁인다
        [Header("Hit")]
        [SerializeField] private float _joltSize = 0.09f;
        [SerializeField] private float _joltSpeed = 75f;
        [SerializeField] private float _hitBounce = 3.4f;

        // 날아감: 낮은 포물선을 그리며 돌고, 느려지면 바로 누워 멈춘다
        [SerializeField] private WeightRange _arcHeight = new WeightRange(0.95f, 0.6f);
        [SerializeField] private float _arcFullSeconds = 0.4f;
        [SerializeField] private WeightRange _spinDegreesPerUnit = new WeightRange(112f, 78f);
        [SerializeField] private float _settleSpeed = 3.2f;
        [SerializeField] private float _settleDegreesPerSecond = 1080f;
        [SerializeField] private float _shadowShrink = 0.35f;

        // 깃발은 몸보다 늦게 따라온다
        [Header("Flag")]
        [SerializeField] private float _flagTiltPerSpeed = 3.2f;
        [SerializeField] private float _flagTiltMax = 22f;
        [SerializeField] private float _flagSpring = 13f;
        [SerializeField] private float _flagDamping = 0.28f;
        [SerializeField] private float _flagFollow = 20f;
        [SerializeField] private float _flagLagMax = 0.08f;

        // 깃발이 다른 고양이의 얼굴 앞에 오면 비쳐 보인다
        [SerializeField] private float _flagCoverAlpha = 0.35f;
        [SerializeField] private float _flagFadePerSecond = 8f;

        public float WalkOn => _walkOn;
        public float WalkOff => _walkOff;
        public float RunOn => _runOn;
        public float SpeedSmoothing => _speedSmoothing;
        public WeightRange StridesPerUnit => _stridesPerUnit;
        public WeightRange HopHeight => _hopHeight;
        public WeightRange HopStretch => _hopStretch;
        public WeightRange LandSquash => _landSquash;
        public float LandSharpness => _landSharpness;
        public WeightRange WaddleDegrees => _waddleDegrees;
        public WeightRange GallopDegrees => _gallopDegrees;
        public WeightRange WaddleShift => _waddleShift;
        public float StepBlend => _stepBlend;
        public float FullStepSpeed => _fullStepSpeed;
        public float RunBackOn => _runBackOn;
        public float RunBackOff => _runBackOff;
        public float RunBackMinSeconds => _runBackMinSeconds;
        public float RunBackStrideScale => _runBackStrideScale;
        public WeightRange RunBackWaddleDegrees => _runBackWaddleDegrees;
        public float RunBackCrownFollow => _runBackCrownFollow;
        public float RunSideStrideScale => _runSideStrideScale;
        public float LeanPerSpeed => _leanPerSpeed;
        public float LeanMax => _leanMax;
        public WeightRange LeanSpring => _leanSpring;
        public WeightRange LeanDamping => _leanDamping;
        public WeightRange BouncePerSpeed => _bouncePerSpeed;
        public WeightRange BounceSpring => _bounceSpring;
        public float BounceDamping => _bounceDamping;
        public float BounceMax => _bounceMax;
        public WeightRange TurnSeconds => _turnSeconds;
        public float TurnWidth => _turnWidth;
        public float WalkPitch => _walkPitch;
        public float LungePitch => _lungePitch;
        public float WindupPitch => _windupPitch;
        public float PitchSmoothing => _pitchSmoothing;
        public float WindupSquash => _windupSquash;
        public float WindupPullBack => _windupPullBack;
        public float StretchToWidth => _stretchToWidth;
        public float LungeReach => _lungeReach;
        public float LungeReachCharged => _lungeReachCharged;
        public float LungeReachOut => _lungeReachOut;
        public float LungeReachBack => _lungeReachBack;
        public float LungeDivePitch => _lungeDivePitch;
        public float ShoveBackTurn => _shoveBackTurn;
        public float ChargeFrontBelow => _chargeFrontBelow;
        public float ChargeSwell => _chargeSwell;
        public float ChargeShake => _chargeShake;
        public float ChargeShakeSpeed => _chargeShakeSpeed;
        public float ChargeReadyPop => _chargeReadyPop;
        public float ChargeOrbit => _chargeOrbit;
        public float ChargeOrbitTurnsPerSecond => _chargeOrbitTurnsPerSecond;
        public float JoltSize => _joltSize;
        public float JoltSpeed => _joltSpeed;
        public float HitBounce => _hitBounce;
        public WeightRange ArcHeight => _arcHeight;
        public float ArcFullSeconds => _arcFullSeconds;
        public WeightRange SpinDegreesPerUnit => _spinDegreesPerUnit;
        public float SettleSpeed => _settleSpeed;
        public float SettleDegreesPerSecond => _settleDegreesPerSecond;
        public float ShadowShrink => _shadowShrink;
        public float FlagTiltPerSpeed => _flagTiltPerSpeed;
        public float FlagTiltMax => _flagTiltMax;
        public float FlagSpring => _flagSpring;
        public float FlagDamping => _flagDamping;
        public float FlagFollow => _flagFollow;
        public float FlagLagMax => _flagLagMax;
        public float FlagCoverAlpha => _flagCoverAlpha;
        public float FlagFadePerSecond => _flagFadePerSecond;

        /// <summary>그 몸무게가 0(가벼움)..1(무거움)의 어디인가.</summary>
        public float Heaviness(float weight)
        {
            return Mathf.InverseLerp(_lightWeight, _heavyWeight, weight);
        }
    }
}
