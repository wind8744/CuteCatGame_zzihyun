using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 목장 동물과 애완동물이 살아 있는 것처럼 보이게 하는 값 (M11c S21): 혼자 꼼지락거리는 틈과 크기, 동작 버튼의 대상이 됐을 때의 반응, 먹이 말풍선의 자리.
    /// 되풀이하는 숨·걸음·기쁨·시무룩의 트윈은 여기가 아니라 동물용 움직임 표 (CatMotion, SO_CatMotion_Creature) 에 있다.
    /// 높이는 그림의 단위다 (CatMotion 과 같다: 고양이의 몸과 같은 배율의 부모 아래라 1 이 0.4375 칸). 말풍선의 값만 칸이다.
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
        [Tooltip("Little hop: lift in picture units and length in seconds. Also the answer to being patted.")]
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

        /// <summary>작은 통 튐의 높이 (그림의 단위). 쓰다듬을 받았을 때도 이만큼 튄다.</summary>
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
