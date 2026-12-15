using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 맵의 장치를 그리는 그림과 느낌의 수치 (허브 §9): 바람, 장화, 순찰 청소기, 거대 털실. 에셋 `SO_HazardFx_Main`.
    /// 언제 어디서 움직이는지는 시뮬레이션이 정하고, 여기에는 어떻게 보이는지만 있다. 그림은 빌더가 잇고 수치는 사람이 고친 값을 지킨다.
    /// </summary>
    public sealed class HazardFxAsset : ScriptableObject
    {
        [Header("Wind")]
        [SerializeField] private Sprite _acUnit;
        [SerializeField] private Sprite _acFan;
        [SerializeField] private Sprite _wind;
        [SerializeField] private Sprite _laundryPole;

        // 축 처짐, 펄럭임 (예고), 날림 (부는 동안)
        [SerializeField] private Sprite[] _laundry = Array.Empty<Sprite>();

        [Header("Boots")]
        [SerializeField] private Sprite _boot;
        [SerializeField] private Sprite _bootShadow;
        [SerializeField] private Sprite _bell;

        [Header("Patrol")]
        [SerializeField] private Sprite _patrol;
        [SerializeField] private Sprite _dock;

        [Header("Wind feel")]
        // 실외기 날개의 빠르기 (도/초): 쉴 때, 예고, 부는 동안
        [SerializeField] private float _fanIdleSpeed = 90f;
        [SerializeField] private float _fanWarnSpeed = 720f;
        [SerializeField] private float _fanBlowSpeed = 1440f;
        [SerializeField] private float _streakSpeed = 7f;
        [SerializeField] private float _streakAlpha = 0.85f;
        [SerializeField] private float _laundrySway = 3f;
        [SerializeField] private float _laundrySwaySpeed = 11f;

        // 바람이 부는 구간에서 빨랫줄이 서는 곳 (아래에서 위로, 0..1)
        [SerializeField] private float _laundryPlace = 0.7f;

        [Header("Boot feel")]
        // 한 걸음의 길이와 두 발의 벌어짐 (u)
        [SerializeField] private float _stride = 1.5f;
        [SerializeField] private float _bootLift = 0.45f;
        [SerializeField] private float _bootSize = 0.9f;
        [SerializeField] private float _bellDegrees = 22f;
        [SerializeField] private float _bellSpeed = 22f;

        [Header("Patrol feel")]
        [SerializeField] private float _patrolShake = 0.02f;
        [SerializeField] private float _patrolShakeSpeed = 40f;

        [Header("Shared")]
        // 고양이의 얼굴을 가리면 이만큼 비친다
        [SerializeField] private float _coverAlpha = 0.35f;
        [SerializeField] private float _fadePerSecond = 5f;
        [SerializeField] private float _warningSize = 1f;
        [SerializeField] private float _warningPulseSpeed = 9f;
        [SerializeField] private float _pathGap = 0.8f;
        [SerializeField] private float _pathFlow = 6f;

        public Sprite AcUnit => _acUnit;
        public Sprite AcFan => _acFan;
        public Sprite Wind => _wind;
        public Sprite LaundryPole => _laundryPole;
        public Sprite Boot => _boot;
        public Sprite BootShadow => _bootShadow;
        public Sprite Bell => _bell;
        public Sprite Patrol => _patrol;
        public Sprite Dock => _dock;
        public float FanIdleSpeed => _fanIdleSpeed;
        public float FanWarnSpeed => _fanWarnSpeed;
        public float FanBlowSpeed => _fanBlowSpeed;
        public float StreakSpeed => _streakSpeed;
        public float StreakAlpha => _streakAlpha;
        public float LaundrySway => _laundrySway;
        public float LaundrySwaySpeed => _laundrySwaySpeed;
        public float LaundryPlace => _laundryPlace;
        public float Stride => _stride;
        public float BootLift => _bootLift;
        public float BootSize => _bootSize;
        public float BellDegrees => _bellDegrees;
        public float BellSpeed => _bellSpeed;
        public float PatrolShake => _patrolShake;
        public float PatrolShakeSpeed => _patrolShakeSpeed;
        public float CoverAlpha => _coverAlpha;
        public float FadePerSecond => _fadePerSecond;
        public float WarningSize => _warningSize;
        public float WarningPulseSpeed => _warningPulseSpeed;
        public float PathGap => _pathGap;
        public float PathFlow => _pathFlow;

        /// <summary>빨래의 모습: 0 처짐, 1 펄럭임, 2 날림.</summary>
        public Sprite GetLaundry(int strength)
        {
            return _laundry[strength];
        }
    }
}
