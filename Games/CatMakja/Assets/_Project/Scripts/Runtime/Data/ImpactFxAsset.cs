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

        // 밖으로 튀는 작은 별
        [Header("Sparks")]
        [SerializeField] private int _sparksShove = 4;
        [SerializeField] private int _sparksCharge = 9;
        [SerializeField] private float _sparkSeconds = 0.34f;
        [SerializeField] private float _sparkSpeed = 6.5f;
        [SerializeField] private float _sparkStart = 0.45f;
        [SerializeField] private float _sparkSize = 0.5f;
        [SerializeField] private float _sparkSpin = 420f;

        [Header("Dust")]
        [SerializeField] private float _dustSeconds = 0.36f;
        [SerializeField] private WeightRange _dustSize = new WeightRange(0.26f, 0.5f);
        [SerializeField] private float _dustDrift = 0.16f;
        [SerializeField] private float _dustRise = 0.35f;
        [SerializeField] private float _rollDustEvery = 0.07f;
        [SerializeField] private float _rollDustMinSpeed = 2.5f;
        [SerializeField] private int _landDust = 4;
        [SerializeField] private float _landDustSpeed = 2.2f;

        // 돌진하는 몸의 뒤에 남는 선
        [Header("Speed lines")]
        [SerializeField] private float _lineSeconds = 0.16f;
        [SerializeField] private float _lineSize = 0.75f;
        [SerializeField] private float _lineSizeCharge = 1.15f;
        [SerializeField] private float _lineBehind = 0.85f;

        [Header("Word stickers")]
        [SerializeField] private float _wordSeconds = 0.5f;
        [SerializeField] private float _wordPopSeconds = 0.09f;
        [SerializeField] private float _wordPopScale = 1.25f;
        [SerializeField] private float _wordOutSeconds = 0.1f;
        [SerializeField] private float _wordSizeShove = 0.5f;
        [SerializeField] private float _wordSizeCharge = 0.78f;
        [SerializeField] private float _wordLift = 2.1f;
        [SerializeField] private float _wordTilt = 9f;

        // 우리가 이긴 순간
        [Header("Confetti")]
        [SerializeField] private int _confettiCount = 44;
        [SerializeField] private float _confettiSeconds = 1.9f;
        [SerializeField] private float _confettiFall = 3.4f;
        [SerializeField] private float _confettiSpread = 4.2f;
        [SerializeField] private float _confettiSpin = 260f;

        public float BurstSeconds => _burstSeconds;
        public float BurstSizeShove => _burstSizeShove;
        public float BurstSizeCharge => _burstSizeCharge;
        public float BurstGrow => _burstGrow;
        public float BurstLift => _burstLift;
        public int SparksShove => _sparksShove;
        public int SparksCharge => _sparksCharge;
        public float SparkSeconds => _sparkSeconds;
        public float SparkSpeed => _sparkSpeed;
        public float SparkStart => _sparkStart;
        public float SparkSize => _sparkSize;
        public float SparkSpin => _sparkSpin;
        public float DustSeconds => _dustSeconds;
        public WeightRange DustSize => _dustSize;
        public float DustDrift => _dustDrift;
        public float DustRise => _dustRise;
        public float RollDustEvery => _rollDustEvery;
        public float RollDustMinSpeed => _rollDustMinSpeed;
        public int LandDust => _landDust;
        public float LandDustSpeed => _landDustSpeed;
        public float LineSeconds => _lineSeconds;
        public float LineSize => _lineSize;
        public float LineSizeCharge => _lineSizeCharge;
        public float LineBehind => _lineBehind;
        public float WordSeconds => _wordSeconds;
        public float WordPopSeconds => _wordPopSeconds;
        public float WordPopScale => _wordPopScale;
        public float WordOutSeconds => _wordOutSeconds;
        public float WordSizeShove => _wordSizeShove;
        public float WordSizeCharge => _wordSizeCharge;
        public float WordLift => _wordLift;
        public float WordTilt => _wordTilt;
        public int ConfettiCount => _confettiCount;
        public float ConfettiSeconds => _confettiSeconds;
        public float ConfettiFall => _confettiFall;
        public float ConfettiSpread => _confettiSpread;
        public float ConfettiSpin => _confettiSpin;
    }
}
