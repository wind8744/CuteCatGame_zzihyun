using UnityEngine;

namespace CatGames.CatPool.Data
{
    /// <summary>
    /// 옆 당구대만의 연출의 때와 당점의 손 (M2 §5.4, §5.7). 에셋 `SO_CaromFeel_Main`. 규칙이 아니라서 바꿔도 결과는 그대로다. 때는 초, 손의 거리는 pt 다.
    /// 겨눔과 세기의 손, 빨리 감기의 배율은 두 당구대가 PoolFeelAsset 하나를 같이 쓴다. 값은 아래의 기본값이고, 에셋에서 고친 값은 빌더가 지킨다.
    /// </summary>
    [CreateAssetMenu(menuName = "CatPool/CaromFeel", fileName = "SO_CaromFeel_Main")]
    public sealed class CaromFeelAsset : ScriptableObject
    {
        [Header("Beats of a shot (seconds)")]
        [SerializeField] private float _opening = 0.9f;
        [SerializeField] private float _hush = 0.25f;
        [Tooltip("After my miss in Three: nothing else waits for me to read why.")]
        [SerializeField] private float _reasonHush = 0.8f;
        [Tooltip("The rival moves after a miss.")]
        [SerializeField] private float _rivalSeat = 0.6f;
        [Tooltip("Both paws together.")]
        [SerializeField] private float _paws = 0.35f;
        [Tooltip("The second paw starts this much later.")]
        [SerializeField] private float _pawLag = 0.12f;
        [SerializeField] private float _rivalAim = 0.9f;
        [Tooltip("The rest of a rival's shot runs this fast once nothing can change any more.")]
        [SerializeField] private float _decidedFast = 2f;

        [Header("The board")]
        [Tooltip("A miss was a bit soft when up to this much more power (share) would have scored.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float _softMore = 0.15f;

        [Header("The tip (pt)")]
        [Tooltip("The white ball at the far end of the band.")]
        [SerializeField] private float _tipButton = 56f;
        [Tooltip("Room the band leaves for it.")]
        [SerializeField] private float _tipRoom = 64f;
        [Tooltip("The big ball that stands where the band was.")]
        [SerializeField] private float _bigBall = 72f;
        [Tooltip("The finger goes this far from the middle to the edge.")]
        [SerializeField] private float _tipTravel = 40f;
        [Tooltip("...or to the edge of the glass, but never less than this.")]
        [SerializeField] private float _leastTipTravel = 26f;
        [Tooltip("Inside this share of the radius the tip sticks to the middle.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float _tipSnap = 0.12f;
        [Tooltip("A press shorter than this that goes nowhere leaves the big ball open (seconds).")]
        [SerializeField] private float _tipTap = 0.3f;

        public float Opening => _opening;
        public float Hush => _hush;
        public float ReasonHush => _reasonHush;
        public float RivalSeat => _rivalSeat;
        public float Paws => _paws;
        public float PawLag => _pawLag;
        public float RivalAim => _rivalAim;
        public float DecidedFast => _decidedFast;
        public float SoftMore => _softMore;
        public float TipButton => _tipButton;
        public float TipRoom => _tipRoom;
        public float BigBall => _bigBall;
        public float TipTravel => _tipTravel;
        public float LeastTipTravel => _leastTipTravel;
        public float TipSnap => _tipSnap;
        public float TipTap => _tipTap;
    }
}
