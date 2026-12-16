using System;
using UnityEngine;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.Data
{
    /// <summary>연습 장면 하나의 배치와 목표.</summary>
    [Serializable]
    public struct PracticeScene
    {
        [SerializeField] private PracticeGoal _goal;
        [SerializeField] private Vector2 _player;

        // 함께 나오는 고양이. 막는 장면에서는 이 고양이가 달린다.
        [SerializeField] private PersonaAsset _other;
        [SerializeField] private Vector2 _otherAt;
        [SerializeField] private bool _isOtherAsleep;

        // 그 고양이가 이만큼 서 있다가 움직인다 (초): 글을 읽고 자리를 잡을 틈
        [SerializeField] private float _otherWaits;

        // 걷는 장면의 표시, 그리고 깃발 고양이가 여기를 넘으면 장면이 끝난다
        [SerializeField] private float _goalY;

        public PracticeGoal Goal => _goal;
        public Vector2 Player => _player;
        public PersonaAsset Other => _other;
        public Vector2 OtherAt => _otherAt;
        public bool IsOtherAsleep => _isOtherAsleep;
        public float OtherWaits => _otherWaits;
        public float GoalY => _goalY;
        public bool PlayerRuns => _goal != PracticeGoal.Block;
    }
}
