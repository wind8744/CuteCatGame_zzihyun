using UnityEngine;

namespace CatGames.CatGolf.Data
{
    /// <summary>손가락과 시간의 수치 (허브 §5, §6.3). 규칙이 아니라 느낌이라 시뮬레이션의 결과를 바꾸지 않는다. 에셋 `SO_FeelSettings_Main`.</summary>
    [CreateAssetMenu(menuName = "CatGolf/FeelSettings", fileName = "SO_FeelSettings_Main")]
    public sealed class FeelSettingsAsset : ScriptableObject
    {
        [Header("Pull (millimeters on the screen)")]
        [Tooltip("A pull shorter than this is no pull: a tap is canceled, a pounce becomes a catch.")]
        [SerializeField] private float _cancelDistance = 3f;
        [Tooltip("The pull that gives the strongest tap.")]
        [SerializeField] private float _fullDistance = 24f;
        [Tooltip("The finger's slip in this time before lifting is ignored, in seconds.")]
        [SerializeField] private float _slipTime = 0.07f;
        [Tooltip("A longer move than this is meant, not a slip. 4 pt on a phone.")]
        [SerializeField] private float _slipDistance = 0.62f;

        [Header("Slow time")]
        [Tooltip("Time scale while the pounce is only held (no pull yet) and in reach.")]
        [SerializeField] private float _holdScale = 0.4f;
        [Tooltip("Time scale once the held finger has pulled. It stays until the finger lifts.")]
        [SerializeField] private float _pullScale = 0.2f;
        [Tooltip("The same, when the player turned on the slower setting.")]
        [SerializeField] private float _slowerPullScale = 0.1f;
        [Tooltip("Time scale when the ball first comes in reach and nobody is pressing.")]
        [SerializeField] private float _autoScale = 0.35f;
        [SerializeField] private float _autoTime = 0.8f;
        [Tooltip("Taps weaker than this (units) do not slow down by themselves.")]
        [SerializeField] private float _autoLeastRange = 3f;

        [Header("Hit stop")]
        [Tooltip("The screen's time stands still this long when the paw bats the ball, in seconds.")]
        [SerializeField] private float _hitStopTime = 0.06f;

        public float CancelDistance => _cancelDistance;
        public float FullDistance => _fullDistance;
        public float SlipTime => _slipTime;
        public float SlipDistance => _slipDistance;
        public float HoldScale => _holdScale;
        public float PullScale => _pullScale;
        public float SlowerPullScale => _slowerPullScale;
        public float AutoScale => _autoScale;
        public float AutoTime => _autoTime;
        public float AutoLeastRange => _autoLeastRange;
        public float HitStopTime => _hitStopTime;
    }
}
