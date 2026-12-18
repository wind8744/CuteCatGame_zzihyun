using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 목장 동물과 애완동물이 살아 있는 것처럼 보이게 하는 값 (M11c S21): 혼자 꼼지락거리는 틈과 크기, 동작 버튼의 대상이 됐을 때의 반응,
    /// 고개 젓기, 집에서의 반김, 떠오르는 하트, 새 친구가 떠나는 길, 먹이 말풍선의 자리.
    /// 숨·걸음·시무룩과 쓰다듬기·먹이·큰 기쁨의 트윈은 여기가 아니라 동물용 움직임 표 (CatMotion, SO_CatMotion_Creature) 에 있다.
    /// 크기의 순서: 꼼지락 < 고개 들기 < 쓰다듬기 < 먹이 < 좋아하는 먹이·하트 오름 < 친구가 됨 (M11c S22).
    /// 높이는 그림의 단위다 (CatMotion 과 같다: 고양이의 몸과 같은 배율의 부모 아래라 1 이 0.4375 칸). 말풍선과 떠오르는 하트와 떠나는 길의 값만 칸이다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_CreatureFeelSettings_New", menuName = "CatGames/CatVillage/Creature Feel Settings")]
    public sealed class CreatureFeelSettings : ScriptableObject
    {
        [Header("Idle fidgets")]
        [Tooltip("Longest start offset of the looping tween in seconds. Each creature starts somewhere in this span so they do not breathe in step.")]
        [SerializeField, Min(0f)] private float _phaseSpanSeconds = 4f;
        [Tooltip("Shortest and longest pause between two idle fidgets in seconds.")]
        [SerializeField, Min(0.1f)] private float _fidgetMinSeconds = 2.5f;
        [SerializeField, Min(0.1f)] private float _fidgetMaxSeconds = 6.5f;
        [Tooltip("Nod (peck): how far the body tips toward the side it faces, in degrees, and for how long.")]
        [SerializeField, Min(0f)] private float _nodDegrees = 9f;
        [SerializeField, Min(0.05f)] private float _nodSeconds = 0.45f;
        [Tooltip("Little hop: lift in picture units and length in seconds. Also the answer of a ranch animal to every press after its first one of the day.")]
        [SerializeField, Min(0f)] private float _hopLift = 0.1f;
        [SerializeField, Min(0.05f)] private float _hopSeconds = 0.3f;
        [Tooltip("Chance that a fidget is a look the other way, for creatures that may turn on their own (ranch animals).")]
        [SerializeField, Range(0f, 1f)] private float _turnChance = 0.3f;

        [Header("Becoming the action target")]
        [Tooltip("Perk: lift in picture units, head-up tilt in degrees and length in seconds.")]
        [SerializeField, Min(0f)] private float _perkLift = 0.14f;
        [SerializeField, Min(0f)] private float _perkDegrees = 8f;
        [SerializeField, Min(0.05f)] private float _perkSeconds = 0.4f;
        [Tooltip("Seconds before the same creature perks again. It still turns to the cat in between.")]
        [SerializeField, Min(0f)] private float _perkCooldownSeconds = 4f;

        [Header("Answers of a pet")]
        [Tooltip("Head shake (the food it does not eat): tilt to each side in degrees, seconds of one side, and how many sides.")]
        [SerializeField, Min(0f)] private float _shakeDegrees = 12f;
        [SerializeField, Min(0.02f)] private float _shakeSeconds = 0.13f;
        [SerializeField, Min(1)] private int _shakeSwings = 4;
        [Tooltip("Seconds after the companion was fed or taken along during which a press at home pats it instead of leaving it home.")]
        [SerializeField, Min(0f)] private float _keepHomeGuardSeconds = 1f;
        [Tooltip("A following pet keeps its walk for this long after it caught up, while the cat still walks.")]
        [SerializeField, Min(0f)] private float _walkGraceSeconds = 0.2f;

        [Header("Greeting at home")]
        [Tooltip("Hearts from which a friend greets the cat that comes home.")]
        [SerializeField, Min(1)] private int _greetMinHearts = 3;
        [Tooltip("Seconds before the first friend hops, and between one friend and the next.")]
        [SerializeField, Min(0f)] private float _greetDelaySeconds = 0.2f;
        [SerializeField, Min(0f)] private float _greetStaggerSeconds = 0.15f;
        [Tooltip("The greeting hop: lift in picture units and length in seconds. A friend with full hearts cheers instead.")]
        [SerializeField, Min(0f)] private float _greetLift = 0.18f;
        [SerializeField, Min(0.05f)] private float _greetSeconds = 0.36f;

        [Header("Floating hearts (cells)")]
        [Tooltip("How high a heart floats and for how long.")]
        [SerializeField, Min(0f)] private float _heartRise = 0.5f;
        [SerializeField, Min(0.05f)] private float _heartSeconds = 0.9f;
        [Tooltip("Seconds between one heart and the next, and how wide several hearts spread.")]
        [SerializeField, Min(0f)] private float _heartStaggerSeconds = 0.16f;
        [SerializeField, Min(0f)] private float _heartSpread = 0.55f;
        [Tooltip("Size of the one heart that pops up when the bond gained a heart.")]
        [SerializeField, Min(0.1f)] private float _heartUpScale = 1.4f;
        [Tooltip("How many hearts float up for a favorite food and for a new friend.")]
        [SerializeField, Min(1)] private int _favoriteHearts = 3;
        [SerializeField, Min(1)] private int _befriendHearts = 5;

        [Header("A new friend leaves for home (cells)")]
        [Tooltip("Seconds it cheers before it runs. Keep it at the length of the befriend cheer in the motion table.")]
        [SerializeField, Min(0f)] private float _leaveCheerSeconds = 1.2f;
        [Tooltip("How far it runs away from the cat and for how long. It fades out on the way.")]
        [SerializeField, Min(0f)] private float _leaveDistance = 2.5f;
        [SerializeField, Min(0.05f)] private float _leaveRunSeconds = 0.75f;

        [Header("Food bubble (cells)")]
        [Tooltip("Gap between the bubble's tail and what it floats over: the target mark above the head, or the badge when one is shown.")]
        [SerializeField, Min(0f)] private float _bubbleGap = 0.03f;
        [Tooltip("How far above the head the target mark's top edge reaches (its padding, pulse and arm). The bubble stays above it.")]
        [SerializeField, Min(0f)] private float _bubbleMarkClearance = 0.24f;
        [Tooltip("Longest side of the food icon inside the bubble.")]
        [SerializeField, Min(0.05f)] private float _bubbleIconSize = 0.22f;
        [Tooltip("Where the icon's middle sits above the bubble's tail tip.")]
        [SerializeField, Min(0f)] private float _bubbleIconLift = 0.25f;
        [Tooltip("Seconds the bubble takes to pop in.")]
        [SerializeField, Min(0.01f)] private float _bubblePopSeconds = 0.18f;

        /// <summary>되풀이하는 트윈을 처음에 어긋나게 하는 폭 (초). 동물마다 이 안의 다른 때에서 시작해 같은 박자로 숨 쉬지 않는다.</summary>
        public float PhaseSpanSeconds => _phaseSpanSeconds;

        /// <summary>혼자 꼼지락거리는 틈의 가장 짧은 길이 (초).</summary>
        public float FidgetMinSeconds => _fidgetMinSeconds;

        /// <summary>혼자 꼼지락거리는 틈의 가장 긴 길이 (초).</summary>
        public float FidgetMaxSeconds => Mathf.Max(_fidgetMinSeconds, _fidgetMaxSeconds);

        /// <summary>끄덕임(쪼기)에서 보는 쪽으로 숙이는 각 (도).</summary>
        public float NodDegrees => _nodDegrees;

        /// <summary>끄덕임의 길이 (초).</summary>
        public float NodSeconds => _nodSeconds;

        /// <summary>작은 통 튐의 높이 (그림의 단위). 오늘 이미 손길을 받은 목장 동물을 또 눌렀을 때도 이만큼 튄다.</summary>
        public float HopLift => _hopLift;

        /// <summary>작은 통 튐의 길이 (초).</summary>
        public float HopSeconds => _hopSeconds;

        /// <summary>혼자 돌아볼 수 있는 동물(목장)의 꼼지락이 돌아보기일 확률.</summary>
        public float TurnChance => _turnChance;

        /// <summary>동작 버튼의 대상이 된 순간 튀는 높이 (그림의 단위).</summary>
        public float PerkLift => _perkLift;

        /// <summary>대상이 된 순간 고개를 드는 각 (도).</summary>
        public float PerkDegrees => _perkDegrees;

        /// <summary>대상이 된 순간의 반응의 길이 (초).</summary>
        public float PerkSeconds => _perkSeconds;

        /// <summary>같은 동물이 다시 반응하기까지의 시간 (초). 그 사이에는 고양이 쪽을 보기만 한다.</summary>
        public float PerkCooldownSeconds => _perkCooldownSeconds;

        /// <summary>고개 젓기에서 한쪽으로 기우는 각 (도).</summary>
        public float ShakeDegrees => _shakeDegrees;

        /// <summary>고개 젓기에서 한쪽으로 기울었다 돌아오는 시간 (초).</summary>
        public float ShakeSeconds => _shakeSeconds;

        /// <summary>고개 젓기에서 기우는 횟수 (양쪽을 번갈아).</summary>
        public int ShakeSwings => _shakeSwings;

        /// <summary>동반에게 먹이를 줬거나 데려가기로 한 뒤 "집에 두기" 를 받지 않는 시간 (초). 그동안의 누름은 쓰다듬기다.</summary>
        public float KeepHomeGuardSeconds => _keepHomeGuardSeconds;

        /// <summary>따라온 동반이 쉴 칸에 먼저 닿아도, 고양이가 걷는 동안 걷는 모습을 이어 가는 시간 (초).</summary>
        public float WalkGraceSeconds => _walkGraceSeconds;

        /// <summary>집에 들어온 고양이를 반기는 친구의 하트의 수 (이 이상).</summary>
        public int GreetMinHearts => _greetMinHearts;

        /// <summary>화면이 걷힌 뒤 첫 친구가 뛰기까지의 시간 (초).</summary>
        public float GreetDelaySeconds => _greetDelaySeconds;

        /// <summary>반기는 친구와 다음 친구 사이의 시간 (초).</summary>
        public float GreetStaggerSeconds => _greetStaggerSeconds;

        /// <summary>반기는 통 튐의 높이 (그림의 단위).</summary>
        public float GreetLift => _greetLift;

        /// <summary>반기는 통 튐의 길이 (초).</summary>
        public float GreetSeconds => _greetSeconds;

        /// <summary>하트가 떠오르는 높이 (칸).</summary>
        public float HeartRise => _heartRise;

        /// <summary>하트 하나가 떠 있는 시간 (초).</summary>
        public float HeartSeconds => _heartSeconds;

        /// <summary>여럿일 때 하트와 다음 하트 사이의 시간 (초).</summary>
        public float HeartStaggerSeconds => _heartStaggerSeconds;

        /// <summary>여럿일 때 하트가 벌어지는 폭 (칸).</summary>
        public float HeartSpread => _heartSpread;

        /// <summary>친밀도의 하트가 하나 오른 순간에 톡 떠오르는 하트의 배율.</summary>
        public float HeartUpScale => _heartUpScale;

        /// <summary>좋아하는 먹이에 떠오르는 하트의 수.</summary>
        public int FavoriteHearts => _favoriteHearts;

        /// <summary>친구가 된 순간에 떠오르는 하트의 수.</summary>
        public int BefriendHearts => _befriendHearts;

        /// <summary>집으로 가는 새 친구가 달리기 전에 기뻐하는 시간 (초). 움직임 표의 친구가 된 기쁨의 길이와 같게 둔다.</summary>
        public float LeaveCheerSeconds => _leaveCheerSeconds;

        /// <summary>집으로 가는 새 친구가 고양이의 반대쪽으로 달리는 거리 (칸).</summary>
        public float LeaveDistance => _leaveDistance;

        /// <summary>집으로 가는 새 친구가 달리며 옅어지는 시간 (초).</summary>
        public float LeaveRunSeconds => _leaveRunSeconds;

        /// <summary>말풍선의 꼬리 끝이 그 아래의 것(대상 표시의 윗변, 떠 있는 표시)에서 뜨는 틈 (칸).</summary>
        public float BubbleGap => _bubbleGap;

        /// <summary>대상 표시의 윗변이 머리 끝에서 올라오는 높이 (칸: 여백·숨쉬기·팔의 굵기). 말풍선이 이 위에 뜬다.</summary>
        public float BubbleMarkClearance => _bubbleMarkClearance;

        /// <summary>말풍선 속 먹이 그림의 긴 변 (칸).</summary>
        public float BubbleIconSize => _bubbleIconSize;

        /// <summary>먹이 그림의 가운데가 말풍선의 꼬리 끝에서 올라간 높이 (칸).</summary>
        public float BubbleIconLift => _bubbleIconLift;

        /// <summary>말풍선이 튀어나오는 시간 (초).</summary>
        public float BubblePopSeconds => _bubblePopSeconds;
    }
}
