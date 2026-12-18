using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 동작 버튼의 후보 칸 하나에 대해 주인들에게 물은 답 (M10d). PlayerController 가 칸마다 채우고 ActionPicker 가 이것만 보고 고른다.
    /// 값만 갖는 구조체라 배열에 담아 다시 써도 할당이 없다.
    /// </summary>
    public readonly struct ActionCell
    {
        public ActionCell(
            Vector2Int cell, ActionSlot slot, ActionFacts facts, FarmAction farm, Interactable target, ActionKind targetKind,
            bool decorTakes, float distanceSqr, int facingDot, bool reachedOnlyDiagonally = false, bool isBeside = false)
        {
            Cell = cell;
            Slot = slot;
            Facts = facts;
            Farm = farm;
            Target = target;
            TargetKind = targetKind;
            DecorTakes = decorTakes;
            DistanceSqr = distanceSqr;
            FacingDot = facingDot;
            ReachedOnlyDiagonally = reachedOnlyDiagonally;
            IsBeside = isBeside;
        }

        /// <summary>지역의 칸.</summary>
        public Vector2Int Cell { get; }

        /// <summary>고양이에게서 어디인가.</summary>
        public ActionSlot Slot { get; }

        /// <summary>그 칸에 대해 주인들에게 물은 답.</summary>
        public ActionFacts Facts { get; }

        /// <summary>그 칸의 밭일 (Facts 에 밭일이 없으면 None).</summary>
        public FarmAction Farm { get; }

        /// <summary>그 칸의 상호작용 대상. 없으면 null.</summary>
        public Interactable Target { get; }

        /// <summary>대상의 동작 종류 (Interactable.ActionKind). 대상이 없으면 None.</summary>
        public ActionKind TargetKind { get; }

        /// <summary>꾸미기의 할 일이 놓인 것을 거두기면 true, 고른 가구를 놓기면 false.</summary>
        public bool DecorTakes { get; }

        /// <summary>고양이 몸의 자리에서 칸 가운데까지의 거리의 제곱 (칸). 이웃 칸을 가까운 순으로 고른다.</summary>
        public float DistanceSqr { get; }

        /// <summary>선 칸에서 그 칸으로의 방향과 바라보는 방향의 내적. 거리와 종류가 같으면 바라보는 쪽을 먼저 고른다.</summary>
        public int FacingDot { get; }

        /// <summary>
        /// 대각선 이웃 칸의 대상이고 그 대상의 가로·세로 옆 칸이 모두 막혀(벽·시설·놓인 가구) 대각선에서만 닿으면 true (M10d S4b G5).
        /// 바라보는 쪽에 있으면 앞 칸처럼 친다 (ActionPicker).
        /// </summary>
        public bool ReachedOnlyDiagonally { get; }

        /// <summary>선 칸과 가로나 세로로 맞닿은 칸이면 true (대각선과 선 칸은 false). 곁의 설비로 돌아서기는 이런 칸에서만 고른다 (S18).</summary>
        public bool IsBeside { get; }
    }
}
