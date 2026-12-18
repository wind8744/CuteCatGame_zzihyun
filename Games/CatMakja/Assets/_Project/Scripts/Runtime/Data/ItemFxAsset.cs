using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 소품의 느낌: 위험한 자리의 표시, 발판의 화살, 털실이 굴러갈 길, 쓰고 당하는 고양이의 몸짓. 에셋 `SO_ItemFx_Main`.
    /// 규칙의 수치(거리, 시간)는 ItemTuningAsset 이고, 여기에는 보이는 것만 있다.
    /// </summary>
    [CreateAssetMenu(menuName = "CatMakja/ItemFx", fileName = "SO_ItemFx_Main")]
    public sealed class ItemFxAsset : ScriptableObject
    {
        // 놓인 소품: 톡 튀어나오고, 사라지기 전에 깜빡인다
        [Header("On the ground")]
        [SerializeField] private float _popSeconds = 0.16f;
        [SerializeField] private float _popScale = 1.25f;
        [SerializeField] private float _expireSeconds = 1.8f;
        [SerializeField] private float _expireBlinkSpeed = 16f;

        // 오이: 듣기 전에는 자리가 자라고, 듣기 시작하면 고동친다
        [Header("Cucumber")]
        [SerializeField] private float _zoneStart = 0.35f;
        [SerializeField] private float _zoneArmingAlpha = 0.45f;
        [SerializeField] private float _zonePulse = 0.04f;
        [SerializeField] private float _zonePulseSpeed = 5f;
        [SerializeField] private float _warningLift = 0.95f;
        [SerializeField] private float _warningSize = 0.62f;
        [SerializeField] private float _wiggleDegrees = 7f;

        // 털실의 길과 발판의 나는 길에 까는 토막
        [Header("Path marks")]
        [SerializeField] private float _pathStart = 0.8f;
        [SerializeField] private float _pathGap = 0.75f;
        [SerializeField] private float _pathFlow = 4f;
        [SerializeField] private float _pathSize = 1.6f;
        [SerializeField] private float _springArrowSize = 1.5f;

        // 쓰는 고양이
        [Header("Cats")]
        [SerializeField] private float _heldLift = 0.35f;
        [SerializeField] private float _useSquash = 0.14f;
        [SerializeField] private float _useHop = 0.16f;
        [SerializeField] private float _heldChest = 0.35f;
        [SerializeField] private float _guardSize = 1.35f;
        [SerializeField] private float _guardLift = 0.35f;
        [SerializeField] private float _guardPulseSpeed = 7f;
        [SerializeField] private float _guardMinAlpha = 0.65f;
        [SerializeField] private float _rideLift = 0.42f;
        [SerializeField] private float _rideShake = 0.025f;
        [SerializeField] private float _rideShakeSpeed = 55f;
        [SerializeField] private float _flyHeight = 1.7f;
        [SerializeField] private float _flyStretch = 0.16f;
        [SerializeField] private float _startleHeight = 1.15f;
        [SerializeField] private float _startleStretch = 0.28f;
        [SerializeField] private float _startleShake = 0.05f;
        [SerializeField] private float _dizzySway = 12f;
        [SerializeField] private float _dizzySpeed = 9f;
        [SerializeField] private float _dizzyStarLift = 0.15f;

        public float PopSeconds => _popSeconds;
        public float PopScale => _popScale;
        public float ExpireSeconds => _expireSeconds;
        public float ExpireBlinkSpeed => _expireBlinkSpeed;
        public float ZoneStart => _zoneStart;
        public float ZoneArmingAlpha => _zoneArmingAlpha;
        public float ZonePulse => _zonePulse;
        public float ZonePulseSpeed => _zonePulseSpeed;
        public float WarningLift => _warningLift;
        public float WarningSize => _warningSize;
        public float WiggleDegrees => _wiggleDegrees;

        /// <summary>길의 첫 토막이 소품에서 떨어진 거리와 토막 사이의 거리 (u).</summary>
        public float PathStart => _pathStart;
        public float PathGap => _pathGap;

        /// <summary>토막이 앞으로 차례로 밝아지는 빠르기.</summary>
        public float PathFlow => _pathFlow;
        public float PathSize => _pathSize;
        public float SpringArrowSize => _springArrowSize;
        public float HeldLift => _heldLift;
        /// <summary>깃발 고양이가 소품을 안는 높이 (발에서). 머리 위에는 깃발이 있다.</summary>
        public float HeldChest => _heldChest;
        public float UseSquash => _useSquash;
        public float UseHop => _useHop;

        /// <summary>튕겨 내는 정면의 활: 크기와, 가운데가 발에서 떨어진 높이. 상자보다 커야 어느 쪽을 봐도 보인다.</summary>
        public float GuardSize => _guardSize;
        public float GuardLift => _guardLift;
        public float GuardPulseSpeed => _guardPulseSpeed;
        public float GuardMinAlpha => _guardMinAlpha;

        /// <summary>청소기 위에 앉는 높이.</summary>
        public float RideLift => _rideLift;
        public float RideShake => _rideShake;
        public float RideShakeSpeed => _rideShakeSpeed;
        public float FlyHeight => _flyHeight;
        public float FlyStretch => _flyStretch;
        public float StartleHeight => _startleHeight;
        public float StartleStretch => _startleStretch;
        public float StartleShake => _startleShake;

        /// <summary>어질할 때 좌우로 흔들리는 각 (도).</summary>
        public float DizzySway => _dizzySway;
        public float DizzySpeed => _dizzySpeed;
        public float DizzyStarLift => _dizzyStarLift;
    }
}
