using System;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>안내의 목표 표와 수치 (M10f). 줄을 빼면 그 목표가 없는 안내가 된다: 판정과 저장은 그대로다. 안내의 모양과 시간 값은 S4 가 더한다.</summary>
    [CreateAssetMenu(fileName = "SO_GuideSettings_New", menuName = "CatGames/CatVillage/Guide Settings")]
    public sealed class GuideSettings : ScriptableObject
    {
        [Tooltip("From the top, the first goal that can be done now and is not done yet is shown.")]
        [SerializeField] private GuideGoal[] _goals = Array.Empty<GuideGoal>();

        [Header("Pictures of the states that are not rows")]
        [SerializeField] private ActionKind _makeRoomPicture = ActionKind.Ship;
        [SerializeField] private ActionKind _findGoodsPicture = ActionKind.Forage;

        [Header("Pointer")]
        [Tooltip("A moving target is reported again once it moved this far (world units).")]
        [SerializeField, Min(0.01f)] private float _pointerStep = 0.25f;
        [Tooltip("Another cell takes over the pointer only when it is closer by this many cells.")]
        [SerializeField, Min(0f)] private float _pointerSwitchCells = 1f;

        /// <summary>목표의 수.</summary>
        public int GoalCount => _goals.Length;

        /// <summary>움직이는 대상의 자리를 다시 알리는 거리 (월드 단위).</summary>
        public float PointerStep => _pointerStep;

        /// <summary>가리키던 칸을 버리고 더 가까운 칸으로 옮기는 거리 차 (칸). 두 칸 사이에 서도 가리킴이 떨리지 않는다.</summary>
        public float PointerSwitchCells => _pointerSwitchCells;

        /// <summary>index 번째 목표. 보이는 차례다.</summary>
        public GuideGoal GetGoal(int index)
        {
            return _goals[index];
        }

        /// <summary>표의 줄이 아닌 상태(가방 비우기, 팔 것 모으기)의 그림. 그 밖에는 None 이다.</summary>
        public ActionKind GetStatePicture(GuideGoalKind kind)
        {
            switch (kind)
            {
                case GuideGoalKind.MakeRoom:
                    return _makeRoomPicture;
                case GuideGoalKind.FindGoods:
                    return _findGoodsPicture;
                default:
                    return ActionKind.None;
            }
        }
    }
}
