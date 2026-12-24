using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>안내 손이 보일 것: 어디에 대고 어느 쪽으로 당기나 (u). 당길 길이 없으면 누르고 그대로 떼는 것이다.</summary>
    internal readonly struct PullGuide
    {
        public PullGuide(Vector2 from, Vector2 pull)
        {
            IsShown = true;
            From = from;
            Pull = pull;
        }

        public bool IsShown { get; }
        public Vector2 From { get; }
        public Vector2 Pull { get; }

        /// <summary>당기지 않고 그 자리에서 뗀다 (잡기).</summary>
        public bool IsStill => Pull == Vector2.zero;
    }
}
