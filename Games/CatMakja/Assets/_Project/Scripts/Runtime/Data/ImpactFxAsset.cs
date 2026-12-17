using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 부딪친 자리의 효과의 느낌: 큰 별, 튀는 별, 먼지, 속도선, 글자 딱지, 색종이. 에셋 `SO_ImpactFx_Main`.
    /// 큰 별은 고양이의 뒤에 그려 얼굴을 가리지 않고, 앞에 그리는 것은 작고 짧다 (허브 §7.3: 화면의 10 % 이하).
    /// </summary>
    [CreateAssetMenu(menuName = "CatMakja/ImpactFx", fileName = "SO_ImpactFx_Main")]
    public sealed class ImpactFxAsset : ScriptableObject
    {
        // 부딪친 두 몸의 뒤에서 터지는 큰 별
        [Header("Burst behind the cats")]
        [SerializeField] private float _burstSeconds = 0.2f;
        [SerializeField] private float _burstSizeShove = 1.05f;
        [SerializeField] private float _burstSizeCharge = 1.75f;
        [SerializeField] private float _burstGrow = 1.25f;
        [SerializeField] private float _burstLift = 0.35f;

        // 미리 만들어 두는 수. 모자라면 가장 오래된 것을 다시 쓴다.
        [SerializeField] private int _burstPool = 6;

        // 밖으로 튀는 작은 별
        [Header("Sparks")]
        [SerializeField] private int _sparksShove = 3;
        [SerializeField] private int _sparksCharge = 6;
        [SerializeField] private float _sparkSeconds = 0.34f;
        [SerializeField] private float _sparkSpeed = 6.5f;
        [SerializeField] private float _sparkStart = 0.45f;
        [SerializeField] private float _sparkSize = 0.5f;
        [SerializeField] private float _sparkSpin = 420f;
        [SerializeField] private float _sparkDrag = 7f;

        // 빠르기가 위아래로 흩어지는 몫
        [SerializeField] private float _sparkSpeedJitter = 0.2f;

        // 사라질 때의 크기 (처음의 몫)
        [SerializeField] private float _sparkShrink = 0.5f;

        // 모아 치기와 무너지는 상자는 별이 더 멀리, 더 크게 튄다
        [SerializeField] private float _sparkPowerCharge = 1.5f;
        [SerializeField] private float _sparkPowerBox = 1.4f;
        [SerializeField] private int _sparkPool = 36;

        // 소품이 내는 조각: 찢긴 상자, 접힌 상자, 튕긴 털실, 풀린 털실과 튀어 오른 발판이 남는 시간
        [Header("Items")]
        [SerializeField] private int _scrapsTorn = 6;
        [SerializeField] private int _scrapsFold = 2;
        [SerializeField] private float _scrapPower = 1.7f;
        [SerializeField] private int _sparksBounce = 2;
        [SerializeField] private float _sparkPowerBounce = 0.8f;
        [SerializeField] private float _yarnEndSeconds = 0.6f;
        [SerializeField] private float _cucumberStaySeconds = 0.8f;
        [SerializeField] private float _poppedSeconds = 0.35f;

        [Header("Dust")]
        [SerializeField] private float _dustSeconds = 0.36f;
        [SerializeField] private WeightRange _dustSize = new WeightRange(0.26f, 0.5f);
        [SerializeField] private float _dustDrift = 0.16f;
        [SerializeField] private float _dustRise = 0.35f;
        [SerializeField] private float _rollDustEvery = 0.07f;
        [SerializeField] private float _rollDustMinSpeed = 2.5f;
        [SerializeField] private int _landDust = 4;
        [SerializeField] private float _landDustSpeed = 2.2f;

        // 비스듬히 본 바닥이라 먼지의 고리를 세로로 누른다
        [SerializeField] private float _landDustFlat = 0.5f;
        [SerializeField] private float _dustDrag = 5f;
        [SerializeField] private float _dustGrow = 1.5f;
        [SerializeField] private int _dustPool = 48;

        // 돌진하는 몸의 뒤에 남는 선
        [Header("Speed lines")]
        [SerializeField] private float _lineSeconds = 0.16f;
        [SerializeField] private float _lineSize = 0.75f;
        [SerializeField] private float _lineSizeCharge = 1.15f;
        [SerializeField] private float _lineBehind = 0.85f;
        [SerializeField] private int _linePool = 8;

        // 뒤쫓는 발(추격 본능)의 작은 선. 더 빨라진 까닭이 보인다. 흔들림을 줄이면 없다.
        [SerializeField] private float _chaseLineEvery = 0.14f;
        [SerializeField] private float _chaseLineSize = 0.55f;

        // 담장 위의 관중
        [Header("Sparrows")]
        [SerializeField] private float _sparrowSpacing = 2.6f;
        [SerializeField] private float _sparrowJitter = 0.6f;
        [SerializeField] private float _sparrowAside = 0.12f;
        [SerializeField] private float _sparrowHopHeight = 0.42f;
        [SerializeField] private float _sparrowHopSeconds = 0.3f;
        [SerializeField] private float _sparrowStagger = 0.05f;
        [SerializeField] private int _sparrowHops = 2;
        [SerializeField] private int _sparrowFinishHops = 6;

        [Header("Word stickers")]
        [SerializeField] private float _wordSeconds = 0.5f;
        [SerializeField] private float _wordPopSeconds = 0.09f;
        [SerializeField] private float _wordPopScale = 1.25f;
        [SerializeField] private float _wordOutSeconds = 0.1f;
        [SerializeField] private float _wordSizeShove = 0.5f;
        [SerializeField] private float _wordSizeCharge = 0.78f;
        [SerializeField] private float _wordLift = 2.1f;
        [SerializeField] private float _wordTilt = 9f;

        // 골목의 벽 밖으로 나가지 않게 (가운데에서, u)
        [SerializeField] private float _wordLimitX = 2.5f;
        [SerializeField] private int _wordPool = 4;

        // 우리가 이긴 순간
        [Header("Confetti")]
        [SerializeField] private int _confettiCount = 44;
        [SerializeField] private float _confettiSeconds = 1.9f;
        [SerializeField] private float _confettiFall = 3.4f;
        [SerializeField] private float _confettiSpread = 4.2f;
        [SerializeField] private float _confettiSpin = 260f;
        [SerializeField] private float _confettiSize = 0.9f;
        [SerializeField] private float _confettiAbove = 1.5f;
        [SerializeField] private float _confettiFallJitter = 0.3f;
        [SerializeField] private float _confettiSecondsJitter = 0.2f;

        public float BurstSeconds => _burstSeconds;
        public float BurstSizeShove => _burstSizeShove;
        public float BurstSizeCharge => _burstSizeCharge;
        public float BurstGrow => _burstGrow;
        public float BurstLift => _burstLift;
        public int BurstPool => _burstPool;
        public int SparksShove => _sparksShove;
        public int SparksCharge => _sparksCharge;
        public float SparkSeconds => _sparkSeconds;
        public float SparkSpeed => _sparkSpeed;
        public float SparkStart => _sparkStart;
        public float SparkSize => _sparkSize;
        public float SparkSpin => _sparkSpin;
        public float SparkDrag => _sparkDrag;
        public float SparkSpeedJitter => _sparkSpeedJitter;
        public float SparkShrink => _sparkShrink;
        public float SparkPowerCharge => _sparkPowerCharge;
        public float SparkPowerBox => _sparkPowerBox;
        public int SparkPool => _sparkPool;
        public int ScrapsTorn => _scrapsTorn;
        public int ScrapsFold => _scrapsFold;
        public float ScrapPower => _scrapPower;
        public int SparksBounce => _sparksBounce;
        public float SparkPowerBounce => _sparkPowerBounce;
        public float YarnEndSeconds => _yarnEndSeconds;
        public float CucumberStaySeconds => _cucumberStaySeconds;
        public float PoppedSeconds => _poppedSeconds;
        public float DustSeconds => _dustSeconds;
        public WeightRange DustSize => _dustSize;
        public float DustDrift => _dustDrift;
        public float DustRise => _dustRise;
        public float RollDustEvery => _rollDustEvery;
        public float RollDustMinSpeed => _rollDustMinSpeed;
        public int LandDust => _landDust;
        public float LandDustSpeed => _landDustSpeed;
        public float LandDustFlat => _landDustFlat;
        public float DustDrag => _dustDrag;
        public float DustGrow => _dustGrow;
        public int DustPool => _dustPool;
        public float LineSeconds => _lineSeconds;
        public float LineSize => _lineSize;
        public float LineSizeCharge => _lineSizeCharge;
        public float LineBehind => _lineBehind;
        public int LinePool => _linePool;
        public float ChaseLineEvery => _chaseLineEvery;
        public float ChaseLineSize => _chaseLineSize;
        public float SparrowSpacing => _sparrowSpacing;
        public float SparrowJitter => _sparrowJitter;

        /// <summary>골목의 가장자리에서 담장 위 자리까지 (u).</summary>
        public float SparrowAside => _sparrowAside;
        public float SparrowHopHeight => _sparrowHopHeight;
        public float SparrowHopSeconds => _sparrowHopSeconds;
        public float SparrowStagger => _sparrowStagger;

        /// <summary>큰 사건에 뛰는 번수와 턴이 끝났을 때 뛰는 번수.</summary>
        public int SparrowHops => _sparrowHops;
        public int SparrowFinishHops => _sparrowFinishHops;
        public float WordSeconds => _wordSeconds;
        public float WordPopSeconds => _wordPopSeconds;
        public float WordPopScale => _wordPopScale;
        public float WordOutSeconds => _wordOutSeconds;
        public float WordSizeShove => _wordSizeShove;
        public float WordSizeCharge => _wordSizeCharge;
        public float WordLift => _wordLift;
        public float WordTilt => _wordTilt;
        public float WordLimitX => _wordLimitX;
        public int WordPool => _wordPool;
        public int ConfettiCount => _confettiCount;
        public float ConfettiSeconds => _confettiSeconds;
        public float ConfettiFall => _confettiFall;
        public float ConfettiSpread => _confettiSpread;
        public float ConfettiSpin => _confettiSpin;
        public float ConfettiSize => _confettiSize;
        public float ConfettiAbove => _confettiAbove;
        public float ConfettiFallJitter => _confettiFallJitter;
        public float ConfettiSecondsJitter => _confettiSecondsJitter;
    }
}
