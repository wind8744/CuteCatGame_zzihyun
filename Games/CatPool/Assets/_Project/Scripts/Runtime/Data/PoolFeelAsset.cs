using UnityEngine;

namespace CatGames.CatPool.Data
{
    /// <summary>
    /// 연출의 때와 손의 수치 (허브 §4.1, §5). 에셋 `SO_PoolFeel_Main`. 규칙이 아니라서 바꿔도 결과는 그대로다. 때는 초, 손의 거리는 pt 다.
    /// 값은 아래의 기본값이고, 에셋에서 고친 값은 빌더가 지킨다.
    /// </summary>
    public sealed class PoolFeelAsset : ScriptableObject
    {
        [Header("Beats of a match (seconds)")]
        [SerializeField] private float _opening = 1.5f;
        [Tooltip("Everything has stopped. Only the clock ticks.")]
        [SerializeField] private float _hush = 0.25f;
        [SerializeField] private float _tap = 0.5f;
        [Tooltip("The paw touches the ball at this share of the tap.")]
        [Range(0f, 1f)]
        [SerializeField] private float _tapTouch = 0.55f;
        [Tooltip("A ball that stopped this share of the reach too far is pawed at in vain.")]
        [SerializeField] private float _missShare = 0.05f;
        [SerializeField] private float _rivalThink = 0.6f;
        [SerializeField] private float _rivalAim = 0.6f;
        [SerializeField] private float _rivalSeat = 0.6f;
        [Tooltip("Down one hole and up another. Runs on top of whatever comes next.")]
        [SerializeField] private float _hop = 0.4f;

        [Header("One shot (허브 9)")]
        [Tooltip("A missed problem is laid out again after this.")]
        [SerializeField] private float _layAgain = 0.3f;

        [Header("Holding the screen to hurry")]
        [SerializeField] private float _fast = 3f;
        [Tooltip("The hush and the taps get shorter but never vanish.")]
        [SerializeField] private float _fastRest = 2f;

        [Header("Aiming")]
        [Tooltip("The line turns by this share of the finger's turn around the cue ball.")]
        [SerializeField] private float _turnShare = 0.5f;
        [Tooltip("...and by less the closer the finger is, below this distance from the cue ball (pt). A shaking finger then shakes the line no more.")]
        [SerializeField] private float _fullTurnRadius = 170f;
        [Tooltip("A press that moves less than this is a tap (pt).")]
        [SerializeField] private float _tapSlop = 8f;
        [Tooltip("Closer to the cue ball than this the finger's angle means nothing (pt).")]
        [SerializeField] private float _leastTurnRadius = 24f;
        [Tooltip("Half of the smallest thing one can press (pt).")]
        [SerializeField] private float _touchRadius = 22f;
        [Tooltip("Half of the place one presses to sit down (table widths).")]
        [SerializeField] private float _seatRadius = 0.14f;
        [SerializeField] private float _peekSeconds = 1.5f;

        [Header("Power")]
        [Tooltip("Letting go below this share of the full pull calls the shot off.")]
        [SerializeField] private float _cancelShare = 0.05f;
        [Tooltip("What the finger did in this last moment before letting go is thrown away (seconds).")]
        [SerializeField] private float _slipSeconds = 0.06f;
        [Tooltip("...unless it moved more than this, which nobody does by accident (pt).")]
        [SerializeField] private float _slipDistance = 8f;
        [Tooltip("A pulling finger this far above or below the band calls the shot off until it comes back (pt).")]
        [SerializeField] private float _strayDistance = 60f;

        public float Opening => _opening;
        public float Hush => _hush;
        public float Tap => _tap;
        public float TapTouch => _tapTouch;
        public float MissShare => _missShare;
        public float RivalThink => _rivalThink;
        public float RivalAim => _rivalAim;
        public float RivalSeat => _rivalSeat;
        public float Hop => _hop;
        public float LayAgain => _layAgain;
        public float Fast => _fast;
        public float FastRest => _fastRest;
        public float TurnShare => _turnShare;
        public float FullTurnRadius => _fullTurnRadius;
        public float TapSlop => _tapSlop;
        public float LeastTurnRadius => _leastTurnRadius;
        public float TouchRadius => _touchRadius;
        public float SeatRadius => _seatRadius;
        public float PeekSeconds => _peekSeconds;
        public float CancelShare => _cancelShare;
        public float SlipSeconds => _slipSeconds;
        public float SlipDistance => _slipDistance;
        public float StrayDistance => _strayDistance;
    }
}
